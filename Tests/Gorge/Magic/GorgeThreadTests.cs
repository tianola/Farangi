using System.Collections.Generic;
using System.Linq;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests;

public class GorgeThreadTests
{
    private static GorgeGame Alone() { var g = new GorgeGame(GorgeGame.Fresh(7)); g.Join("a", "Άννα"); return g; }
    private static List<GorgeThread> Around(GorgeThreads threads, GorgeGame g, P3 eye, float now) { var list = new List<GorgeThread>(); threads.Collect(g, eye, now, list); return list; }
    private static Spot Name(GorgeGame g) => g.Place.Spots.First(s => s.Kind == "name" && s.Data == GorgeGame.Tailor);

    [Fact]
    public void A_name_on_its_nail_has_a_thread_until_it_is_taken()
    {
        var g = Alone(); var nail = Name(g); var from = nail.At + new P3(0f, GorgeThreads.Above, 0f);
        var thread = Around(new GorgeThreads(), g, nail.At, 0f).Single(t => (t.From - from).Length < .01f);
        Assert.Equal(1f, thread.Seen); Assert.Equal(0f, thread.Echo);
        Assert.Equal(GorgeThreads.Long, (thread.To - thread.From).Length, 2);
        g.State.Flag("name." + GorgeGame.Tailor);
        Assert.DoesNotContain(Around(new GorgeThreads(), g, nail.At, 0f), t => (t.From - from).Length < .01f);
    }

    [Fact]
    public void Far_threads_are_unseen_until_the_echo_reaches_them()
    {
        var g = Alone(); var nail = Name(g); var eye = nail.At + new P3(30f, 0f, 0f);
        var threads = new GorgeThreads(); bool Lit(float now) => Around(threads, g, eye, now).Any(t => (t.From - nail.At).Length < 1f && t.Echo > .9f);
        Assert.DoesNotContain(Around(threads, g, eye, 100f), t => (t.From - nail.At).Length < 1f);
        threads.Answered(nail.At, 102f);
        Assert.False(Lit(101f));
        Assert.True(Lit(102f + GorgeThreads.Rise + .1f));
        Assert.False(Lit(102f + GorgeThreads.Peak + GorgeThreads.Fade + GorgeThreads.Trace + .1f));
    }

    [Fact]
    public void The_echo_of_a_whistle_lights_its_thread_when_the_sound_gets_there()
    {
        var magic = new GorgeMagic();
        var g = Alone(); var nail = Name(g); var from = nail.At + new P3(GorgeMagic.SoundPace, 0f, 0f);
        magic.Hear(new GorgeEvent { kind = "whistle", who = "a", at = from }, 50f);
        magic.Hear(new GorgeEvent { kind = "echo", who = "a", at = nail.At, key = "name" }, 50f);
        var arrives = 50f + 1f + GorgeMagic.Held;
        Assert.True(Around(magic.Threads, g, from, arrives - .5f).All(t => t.Echo == 0f));
        Assert.Contains(Around(magic.Threads, g, from, arrives + .2f), t => t.Echo > .9f);
    }

    [Fact]
    public void The_five_beats_rise_hold_and_fade()
    {
        Assert.Equal(0f, GorgeThreads.Envelope(-1f));
        Assert.True(GorgeThreads.Envelope(-.1f) > 0f && GorgeThreads.Envelope(-.1f) < .2f);
        Assert.Equal(1f, GorgeThreads.Envelope(.3f));
        Assert.True(GorgeThreads.Envelope(1f) > GorgeThreads.Envelope(2f));
        Assert.True(GorgeThreads.Envelope(5f) > 0f && GorgeThreads.Envelope(5f) <= GorgeThreads.TraceStrength);
        Assert.Equal(0f, GorgeThreads.Envelope(20f));
    }

    [Fact]
    public void Never_more_threads_than_there_is_room_for()
    {
        var g = Alone();
        foreach (var s in g.Place.Spots.Where(s => s.Kind == "name")) Assert.True(Around(new GorgeThreads(), g, s.At, 0f).Count <= GorgeThreads.Room);
    }
}
