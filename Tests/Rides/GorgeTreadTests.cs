using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Rides;

public sealed class GorgeTreadTests
{
    private const float T = GorgeGame.Tick;
    private static GorgePlace Made(float high)
    {
        var place = new GorgePlace(); place.Flat("field", -40f, -40f, 40f, 40f, 0f, "moss"); place.Put("bed", "bed", 0f, 0f, -20f);
        if (high > 0f) place.Flat("shelf", -3f, -10f, 3f, 0f, high, "plank"); return place;
    }

    private static (GorgeGame, PlayerState) Plays(float high = 0f)
    {
        var g = new GorgeGame(GorgeGame.Fresh(3), Made(high)); g.Join("a", "a"); var p = g.Find("a"); p!.body.At = new P3(0f, high, high > 0f ? -8f : 0f); p.body.mode = Mode.Walk; p.body.breath = 100f; return (g, p);
    }

    // Runs off the shelf with a leap and returns what the landing was called.
    private static string? Falls(float high, bool steers, out Body body, out float breath)
    {
        var (g, p) = Plays(high); string? how = null; for (var t = 0; t < 60 && p.body.z < -.4f; t++) { g.Input("a", new GorgeInput { mz = 1f, run = true }); g.Step(); }
        g.Input("a", new GorgeInput { mz = 1f, run = true, jump = true }); g.Step(); Assert.Equal(Mode.Air, p.body.mode); g.Events.Clear(); breath = p.body.breath;
        for (var t = 0; t < 90 && p.body.mode == Mode.Air; t++) { var on = steers || p.body.z < 1f; g.Input("a", new GorgeInput { mz = on ? 1f : 0f, run = on }); g.Step(); }
        foreach (var e in g.Events) if (e.kind is "land" or "touch") how = e.kind + ":" + e.key; body = p.body; breath -= p.body.breath; return how;
    }

    [Fact]
    public void Three_landings_by_height_and_direction()
    {
        Assert.Equal("touch:", Falls(2f, true, out var b, out _)); Assert.True(b.vz > 2f); Assert.Equal(0f, b.dazed);
        Assert.Equal("land:roll", Falls(5f, true, out b, out var rolled)); Assert.True(b.vz > 2f, $"{b.vz}"); Assert.Equal(0f, b.dazed);
        Assert.Equal("land:hand", Falls(5f, false, out b, out var caught)); Assert.Equal(0f, b.vz); Assert.True(b.dazed > .2f); Assert.True(rolled < caught * .6f, $"{rolled} {caught}");
    }

    [Theory]
    [InlineData(3, true)]
    [InlineData(8, false)]
    public void A_leap_asked_for_just_before_the_floor_still_happens(int ticksBefore, bool leaps)
    {
        int Air(int press) { var (g, p) = Plays(); g.Input("a", new GorgeInput { jump = true }); g.Step(); var n = 1; for (; n < 80 && (p.body.mode == Mode.Air || n < 2); n++) { g.Input("a", new GorgeInput { jump = n == press }); g.Step(); if (press > 0 && n > press + 12) break; } return n; }
        var whole = Air(-1); Assert.Equal(leaps, Air(whole - ticksBefore) > whole);
    }

    [Fact]
    public void The_host_counts_every_step_with_its_ground_and_remembers_it()
    {
        var (g, p) = Plays(); var lands = 0; var pushes = 0; var last = GorgeFootSide.Right; g.Trod += e => { if (e.Kind == GorgeFootKind.Land) { Assert.True(lands == 0 || e.Side != last); last = e.Side; lands++; Assert.Equal("moss", e.Surface.Ground); } else if (e.Kind == GorgeFootKind.Push) pushes++; };
        for (var t = 0; t < 90; t++) { g.Input("a", new GorgeInput { mz = 1f, run = true }); g.Step(); }
        Assert.InRange(lands, 9, 13); Assert.InRange(pushes, lands - 1, lands); Assert.Equal(lands, g.TraceOf("a").Count); Assert.True(g.TraceOf("a")[1].At.z > g.TraceOf("a")[0].At.z);
    }

    // Runs or walks for a second, then does something else for another.
    private static (int, float, float) Drags(bool run, GorgeInput then)
    {
        var (g, p) = Plays(); var skids = 0; var loud = 0f; for (var t = 0; t < 30; t++) { g.Input("a", new GorgeInput { mz = 1f, run = run }); g.Step(); }
        var from = p.body.z; var far = from; g.Trod += e => { if (e.Kind == GorgeFootKind.Skid) { skids++; loud = e.Loud; } }; for (var t = 0; t < 30; t++) { g.Input("a", then); g.Step(); far = MathF.Max(far, p.body.z); }
        Assert.False(p.body.skids); return (skids, far - from, loud);
    }

    [Fact]
    public void Whoever_stops_or_turns_back_from_a_run_drags_the_feet_once()
    {
        var (skids, far, loud) = Drags(true, default); Assert.Equal(1, skids); Assert.InRange(far, .3f, .65f); Assert.True(loud > GorgeGame.SoftStep);
        (skids, far, _) = Drags(true, new GorgeInput { mz = -1f, run = true }); Assert.Equal(1, skids); Assert.InRange(far, .1f, .4f);
        Assert.Equal(0, Drags(false, default).Item1); Assert.Equal(0, Drags(true, new GorgeInput { mz = 1f }).Item1); Assert.Equal(0, Drags(true, new GorgeInput { mx = 1f, run = true }).Item1);
    }

    [Fact]
    public void The_trace_forgets_the_oldest_step_first()
    {
        var trace = new GorgeTrace(); for (var i = 0; i < GorgeTrace.Most + 10; i++) trace.Add(new GorgeTread(default, i, 0f, GorgeFootSide.Left, GorgeFootKind.Land));
        Assert.Equal(GorgeTrace.Most, trace.Count); Assert.Equal(10f, trace[0].Clock); Assert.Equal(GorgeTrace.Most + 9f, trace[trace.Count - 1].Clock);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void A_foe_hears_a_run_behind_its_back_and_not_a_walk(bool run, bool heard)
    {
        var g = new GorgeGame(GorgeGame.Fresh(3)); g.Join("a", "a"); var p = g.Find("a")!; p.body.At = g.Place.Spot("phone1").At; g.Rouse(GorgeGame.Thief, p.body.At + new P3(3f, 0f, 0f), null, 99);
        var loud = 0; var f = g.State.foes[0]; var was = 0f; for (var t = 0; t < 60; t++) { g.Input("a", new GorgeInput { mz = t / 10 % 2 == 0 ? 1f : -1f, run = run }); f.sure = 0f; f.act = "stand"; g.HoldBreath(p); g.Step(); if (f.sure > was) loud++; }
        Assert.Equal(heard, loud > 0);
    }
}
