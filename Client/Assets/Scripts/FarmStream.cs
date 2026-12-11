using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace StorybookFarm.Client
{
    public enum StreamPhase { Idle, Connecting, Open, Closed }

    // What the push channel decides, with no socket and no Unity in it, so a test can pin the
    // behaviour that matters without a server: when a move still has to be posted, how long to
    // wait before reopening, and which close means "join again" rather than "try again".
    public static class StreamPolicy
    {
        // While the stream carries state, the only reason to post is input. A player standing
        // still used to spend ten requests a second saying nothing. Presence is already covered:
        // the stream reads the session through FarmService.GetFarm, which touches LastActivity.
        // The slow post that remains is worth its cost — it keeps a round-trip latency sample
        // coming for ServerClock, and it proves the command wire still works before the player
        // needs it.
        public const double KeepAliveSeconds = 20;
        public const float ReopenGapMax = 15f;

        public static bool ShouldSendMove(bool streamOpen, bool moving, double secondsSinceLastSend) =>
            !streamOpen || moving || secondsSinceLastSend >= KeepAliveSeconds;

        // 1, 2, 4, 8, 15, 15… seconds. The same shape as the session's rejoin loop, because a
        // stream that cannot be reopened is usually a server that is restarting.
        public static float ReopenDelay(int attempt) =>
            Math.Min((float)Math.Pow(2, Math.Max(0, attempt - 1)), ReopenGapMax);

        // 4401 is the server saying this session is gone (SnapshotStream.SessionExpired). Every
        // other close is transient as far as the client can tell, and reopening is cheaper than
        // throwing away a live session. Polling keeps the game playable meanwhile either way.
        public static bool MustRejoin(int closeCode) => closeCode == FarmStream.SessionExpiredCode;
    }

    // One /api/stream socket. The server pushes the whole FarmSnapshot — the same JSON
    // GET /api/farm returns — so the client gains a state channel without a second parser.
    //
    // Receiving runs on a task, not a coroutine: UnityWebRequest cannot speak WebSocket, and
    // ClientWebSocket wants async. Nothing here touches a Unity API, and the only state the two
    // threads share is the newest frame and the phase, both behind one lock. The main thread
    // takes frames with TryTake, so a dropped frame costs nothing: the next one is a full world.
    public sealed class FarmStream
    {
        public const int SessionExpiredCode = 4401;
        private const int ReceiveBufferBytes = 16 * 1024;
        private const int ConnectTimeoutSeconds = 5;
        // A full snapshot is tens of kilobytes; a megabyte of frame means something is wrong with
        // the sender, and growing a buffer on its word is how a client gets killed from outside.
        private const int MessageLimitBytes = 4 * 1024 * 1024;

        private readonly object gate = new object();
        private string latest;
        private long framesSeen;
        private StreamPhase phase = StreamPhase.Idle;
        private int closeCode;
        private string closeReason = string.Empty;
        private int generation;
        private CancellationTokenSource cancel;

        public StreamPhase Phase { get { lock (gate) return phase; } }
        public int CloseCode { get { lock (gate) return closeCode; } }
        public string CloseReason { get { lock (gate) return closeReason; } }
        public long FramesSeen { get { lock (gate) return framesSeen; } }

        // http://host:port -> ws://host:port/api/stream. Returns null for anything this client
        // refuses to open, which is the same rule Connect applies to the HTTP endpoint: no
        // scheme it does not speak, and no credentials in the URL.
        public static Uri StreamUri(string endpoint)
        {
            if (!Uri.TryCreate((endpoint ?? string.Empty).Trim(), UriKind.Absolute, out var http)) return null;
            if (!string.IsNullOrEmpty(http.UserInfo)) return null;
            string scheme = http.Scheme == "https" ? "wss" : http.Scheme == "http" ? "ws" : null;
            if (scheme == null) return null;
            return new UriBuilder(http) { Scheme = scheme, Path = "/api/stream", Query = string.Empty }.Uri;
        }

        public void Start(string endpoint, string token)
        {
            Stop();
            var uri = StreamUri(endpoint);
            if (uri == null || string.IsNullOrEmpty(token))
            {
                Closed(0, "The stream endpoint is not usable.", generation);
                return;
            }
            int mine;
            var source = new CancellationTokenSource();
            lock (gate)
            {
                mine = ++generation;
                cancel = source;
                phase = StreamPhase.Connecting;
                closeCode = 0;
                closeReason = string.Empty;
                latest = null;
            }
            Task.Run(() => RunAsync(uri, token, mine, source.Token));
        }

        // The newest frame, once. A frame the main thread did not take is deliberately dropped:
        // applying yesterday's world after today's would be worse than missing it.
        public bool TryTake(out string json)
        {
            lock (gate)
            {
                json = latest;
                latest = null;
            }
            return json != null;
        }

        // The receive loop's way in, and a test's: a frame arrived. Public on purpose — the
        // alternative is a socket in every test of frame handling.
        public void Deliver(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            lock (gate)
            {
                latest = json;
                framesSeen++;
                if (phase == StreamPhase.Connecting) phase = StreamPhase.Open;
            }
        }

        public void Stop()
        {
            CancellationTokenSource source;
            lock (gate)
            {
                generation++;
                source = cancel;
                cancel = null;
                phase = StreamPhase.Idle;
                latest = null;
                closeCode = 0;
                closeReason = string.Empty;
            }
            if (source == null) return;
            try { source.Cancel(); } catch (ObjectDisposedException) { }
        }

        private void Closed(int code, string reason, int mine)
        {
            lock (gate)
            {
                if (mine != generation) return; // A later Start already owns the channel.
                phase = StreamPhase.Closed;
                closeCode = code;
                closeReason = reason ?? string.Empty;
            }
        }

        private async Task RunAsync(Uri uri, string token, int mine, CancellationToken stop)
        {
            var socket = new ClientWebSocket();
            socket.Options.SetRequestHeader("Authorization", "Bearer " + token);
            string reason = "Bye.";
            int code = 0;
            try
            {
                using (var connect = CancellationTokenSource.CreateLinkedTokenSource(stop))
                {
                    connect.CancelAfter(TimeSpan.FromSeconds(ConnectTimeoutSeconds));
                    await socket.ConnectAsync(uri, connect.Token);
                }
                lock (gate)
                {
                    if (mine == generation && phase == StreamPhase.Connecting) phase = StreamPhase.Open;
                }
                var buffer = new byte[ReceiveBufferBytes];
                using (var message = new MemoryStream())
                {
                    while (socket.State == WebSocketState.Open && !stop.IsCancellationRequested)
                    {
                        var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), stop);
                        if (result.MessageType == WebSocketMessageType.Close) break;
                        if (message.Length + result.Count > MessageLimitBytes)
                        {
                            reason = "A stream frame was too large to be a snapshot.";
                            break;
                        }
                        message.Write(buffer, 0, result.Count);
                        if (!result.EndOfMessage) continue;
                        Deliver(Encoding.UTF8.GetString(message.ToArray()));
                        message.SetLength(0);
                    }
                }
                code = (int)(socket.CloseStatus ?? 0);
                if (!string.IsNullOrEmpty(socket.CloseStatusDescription)) reason = socket.CloseStatusDescription;
            }
            catch (OperationCanceledException)
            {
                reason = stop.IsCancellationRequested ? "Stream stopped." : "The stream did not answer in time.";
            }
            catch (WebSocketException error)
            {
                code = (int)(socket.CloseStatus ?? 0);
                reason = error.Message;
            }
            catch (Exception error)
            {
                reason = error.Message;
            }
            finally
            {
                try { socket.Dispose(); } catch (Exception) { }
                Closed(code, reason, mine);
            }
        }
    }
}
