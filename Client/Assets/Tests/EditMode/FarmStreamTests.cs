using NUnit.Framework;

namespace StorybookFarm.Client.Tests
{
    // The push channel's decisions, without a socket: which URL it opens, what it does with the
    // frames it is handed, and when a post is still owed to the server.
    public sealed class FarmStreamTests
    {
        [Test] public void StreamUriKeepsTheHostAndPortAndSwapsTheSchemeForWebSocket()
        {
            Assert.That(FarmStream.StreamUri("http://127.0.0.1:5274").ToString(),
                Is.EqualTo("ws://127.0.0.1:5274/api/stream"));
            Assert.That(FarmStream.StreamUri("https://valley.example:8443/").ToString(),
                Is.EqualTo("wss://valley.example:8443/api/stream"));
            // A trailing path or query on the endpoint is not part of the stream address.
            Assert.That(FarmStream.StreamUri("http://127.0.0.1:5274/api/farm?x=1").ToString(),
                Is.EqualTo("ws://127.0.0.1:5274/api/stream"));
        }

        [Test] public void StreamUriRefusesWhatConnectAlsoRefuses()
        {
            // The same rule the HTTP endpoint is held to: a scheme this client speaks, and no
            // credentials in the URL. A token belongs in a header, never in a server address.
            Assert.That(FarmStream.StreamUri("ftp://127.0.0.1/"), Is.Null);
            Assert.That(FarmStream.StreamUri("http://user:secret@127.0.0.1:5274"), Is.Null);
            Assert.That(FarmStream.StreamUri("127.0.0.1:5274"), Is.Null);
            Assert.That(FarmStream.StreamUri(""), Is.Null);
            Assert.That(FarmStream.StreamUri(null), Is.Null);
        }

        [Test] public void TheNewestFrameIsTakenOnceAndAnOlderOneIsDropped()
        {
            var stream = new FarmStream();
            Assert.That(stream.TryTake(out _), Is.False, "an untouched stream has nothing to give.");

            stream.Deliver("{\"revision\":1}");
            stream.Deliver("{\"revision\":2}");
            // Only the newest world is worth applying: a frame the main thread missed is a world
            // that has already been replaced, and every frame is complete on its own.
            Assert.That(stream.TryTake(out var json), Is.True);
            Assert.That(json, Is.EqualTo("{\"revision\":2}"));
            Assert.That(stream.TryTake(out _), Is.False);
            Assert.That(stream.FramesSeen, Is.EqualTo(2), "both frames still count as received.");
        }

        [Test] public void AnEmptyFrameIsNotAFrame()
        {
            var stream = new FarmStream();
            stream.Deliver(null);
            stream.Deliver("");
            Assert.That(stream.TryTake(out _), Is.False);
            Assert.That(stream.FramesSeen, Is.EqualTo(0));
        }

        [Test] public void StoppingDropsThePendingFrameAndReturnsToIdle()
        {
            var stream = new FarmStream();
            stream.Deliver("{\"revision\":3}");
            stream.Stop();
            // After a stop the next frame must come from the next socket. Applying a world that
            // arrived before a reconnect is how a client ends up acting on a dead session.
            Assert.That(stream.TryTake(out _), Is.False);
            Assert.That(stream.Phase, Is.EqualTo(StreamPhase.Idle));
            Assert.That(stream.CloseCode, Is.EqualTo(0));
        }

        [Test] public void AMovePostIsOwedForInputOrWhenThereIsNoStream()
        {
            // The whole point of the change: standing still with the stream open costs nothing,
            // where it used to cost ten requests a second.
            Assert.That(StreamPolicy.ShouldSendMove(true, false, 0), Is.False);
            Assert.That(StreamPolicy.ShouldSendMove(true, true, 0), Is.True, "input must always reach the server.");
            Assert.That(StreamPolicy.ShouldSendMove(false, false, 0), Is.True,
                "without the stream the move reply is the only world state this client gets.");
            // A slow keep-alive stays: it keeps a round-trip sample coming for the server clock
            // and proves the command wire works before the player needs it.
            Assert.That(StreamPolicy.ShouldSendMove(true, false, StreamPolicy.KeepAliveSeconds - 0.1), Is.False);
            Assert.That(StreamPolicy.ShouldSendMove(true, false, StreamPolicy.KeepAliveSeconds), Is.True);
        }

        [Test] public void ReopeningBacksOffAndThenSettles()
        {
            Assert.That(StreamPolicy.ReopenDelay(1), Is.EqualTo(1f));
            Assert.That(StreamPolicy.ReopenDelay(2), Is.EqualTo(2f));
            Assert.That(StreamPolicy.ReopenDelay(3), Is.EqualTo(4f));
            Assert.That(StreamPolicy.ReopenDelay(4), Is.EqualTo(8f));
            Assert.That(StreamPolicy.ReopenDelay(5), Is.EqualTo(StreamPolicy.ReopenGapMax));
            Assert.That(StreamPolicy.ReopenDelay(40), Is.EqualTo(StreamPolicy.ReopenGapMax),
                "a long outage must not schedule a reopen past the end of the universe.");
            Assert.That(StreamPolicy.ReopenDelay(0), Is.EqualTo(1f));
        }

        [Test] public void OnlyTheSessionExpiredCloseMeansJoinAgain()
        {
            Assert.That(StreamPolicy.MustRejoin(FarmStream.SessionExpiredCode), Is.True);
            Assert.That(FarmStream.SessionExpiredCode, Is.EqualTo(4401),
                "the code the server closes an expired session with (SnapshotStream.SessionExpired).");
            // Everything else is the socket, not the session: a normal close on server shutdown,
            // an abnormal close on a dropped link, no code at all on a failed connect. Throwing
            // away a live session for one of those would turn a blip into a rejoin storm.
            Assert.That(StreamPolicy.MustRejoin(1000), Is.False);
            Assert.That(StreamPolicy.MustRejoin(1001), Is.False);
            Assert.That(StreamPolicy.MustRejoin(1006), Is.False);
            Assert.That(StreamPolicy.MustRejoin(0), Is.False);
        }
    }
}
