using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>The party's own: rings that spare nobody, a horn that hates to be drowned, and a stolen rhythm the others gather around.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeCrewTests
{
    private readonly ITestOutputHelper _out; public GorgeCrewTests(ITestOutputHelper o) => _out = o; private const float T = GorgeGame.Tick; private static readonly P3 Floor = new(-14f, -72f, 86f);
    private static GorgeGame There(uint seed = 7) { var g = Alone(seed); Me(g).body.At = Floor; Run(g, .1f); g.State.foes.Clear(); g.Events.Clear(); return g; }
    private static FoeState Foe(GorgeGame g, string kind, P3 at, int life = 40) { var f = g.Rouse(kind, at, "a", life); f.act = "come"; return f; }
    private static void Only(GorgeGame g, params FoeState[] stay) => g.State.foes.RemoveAll(f => !stay.Contains(f));
    private static FoeState Robbed(GorgeGame g) { var p = Me(g); var f = Foe(g, GorgeGame.Thief, p.body.At + new P3(1f, 0f, 0f)); while (f.id % 3 != 1) { g.State.foes.Remove(f); f = Foe(g, GorgeGame.Thief, p.body.At + new P3(1f, 0f, 0f)); } for (var t = 0; t < 30 * 20 && f.act != "flee"; t++) { Only(g, f); g.Step(); } Assert.Equal("flee", f.act); Assert.Equal("sound.rhythm", f.part); return f; }

    [Fact]
    public void The_ring_of_a_horn_knocks_over_its_own_and_whoever_leaps_can_pull_at_them()
    {
        var g = There(); var p = Me(g); var horn = Foe(g, GorgeGame.Horn, Floor + new P3(0f, 0f, 5f)); var thief = Foe(g, GorgeGame.Thief, Floor + new P3(0f, 0f, 1.6f)); var leapt = false;
        for (var t = 0; t < 30 * 12 && !g.Events.Any(e => e.kind == "rungFoe"); t++) { Only(g, horn, thief); if (thief.act != "open") { thief.act = "listen"; thief.at = p.body.At + new P3(0f, 0f, 1.6f); } var near = g.Waves.Any(r => P3.Flat(r.At, p.body.At) - r.Wide is > 0f and < 1.1f); leapt |= near; g.Input("a", new GorgeInput { jump = near && p.body.mode == Mode.Walk }); g.Step(); }
        Assert.Contains(g.Events, e => e.kind == "rungFoe" && e.key == GorgeGame.Thief); Assert.Equal("open", thief.act); Assert.NotEqual("open", horn.act);
        for (var t = 0; t < 12; t++) { var near = g.Waves.Any(r => P3.Flat(r.At, p.body.At) - r.Wide is > 0f and < 1.1f); leapt |= near; g.Input("a", new GorgeInput { jump = near && p.body.mode == Mode.Walk }); g.Step(); } Assert.True(leapt); Assert.DoesNotContain(g.Events, e => e.kind == "rung");
        for (var t = 0; t < 30 && p.body.mode != Mode.Walk; t++) g.Step(); if ((thief.at - p.body.At).Length > 1.8f) thief.at = p.body.At + new P3(0f, 0f, 1.2f); Assert.Equal("pull", g.FightOffer("a").Verb); Assert.True(Do(g, "pull").Ok);
    }

    [Fact]
    public void Speaking_drowns_a_breath_already_drawn_and_the_next_ring_comes_sooner()
    {
        float Next(bool speaks)
        {
            var g = There(); var p = Me(g); var horn = Foe(g, GorgeGame.Horn, Floor + new P3(0f, 0f, 5f)); for (var t = 0; t < 300 && horn.act != "wind"; t++) { Only(g, horn); g.Step(); } Assert.Equal("wind", horn.act); g.Events.Clear();
            if (speaks) { Do(g, "whistle"); g.Step(); g.Step(); Assert.Contains(g.Events, e => e.kind == "drowned"); Assert.Equal("come", horn.act); Assert.Equal(1, horn.step); } else { for (var t = 0; t < 300 && horn.act == "wind"; t++) g.Step(); Assert.Contains(g.Events, e => e.kind == "ring"); g.Events.Clear(); }
            var s = 0f; for (; s < 12f && !g.Events.Any(e => e.kind == "ring"); s += T) { Only(g, horn); g.Step(); } Assert.Equal(0, horn.step); return s;
        }
        float calm = Next(false), angry = Next(true); _out.WriteLine($"next ring after {calm:0.0} s, after being drowned {angry:0.0} s"); Assert.True(angry < calm - .3f);
    }

    [Fact]
    public void Without_a_rhythm_a_beat_is_hard_to_hit_except_beside_the_one_that_carries_it()
    {
        var g = There(); var p = Me(g); float Room() { var pulse = g.PulseOf(p); var beat = pulse.Next(g.Now + 2.0); var w = 0f; while (w < .33f && g.OnBeat(p, beat + w)) w += .005f; return w; }
        var whole = Room(); var f = Robbed(g); f.at = p.body.At + new P3(20f, 0f, 0f); var far = Room(); f.at = p.body.At + new P3(3f, 0f, 0f); var beside = Room(); _out.WriteLine($"room around a beat: whole {whole:0.000}, robbed {far:0.000}, beside it {beside:0.000}"); Assert.True(far < whole * .7f); Assert.True(beside > whole * 1.2f);
        for (var t = 0; t < 60 && p.body.mode != Mode.Walk; t++) g.Step(); f.time = 0f; f.at = p.body.At + new P3(1f, 0f, 0f); Assert.True(Do(g, "snatch").Ok); Assert.Equal(whole, Room(), 2);
    }

    [Fact]
    public void The_others_gather_around_a_stolen_rhythm_until_it_is_carried_away_to_the_forest()
    {
        var g = There(); var p = Me(g); var f = Robbed(g); p.body.At = new P3(-44f, -72f, 60f); var others = Enumerable.Range(0, 3).Select(i => Foe(g, GorgeGame.Thief, Floor + new P3(6f + i * 2f, 0f, -4f))).ToArray(); var all = others.Append(f).ToArray(); var close = 0; var ticks = 0;
        for (var t = 0; t < 30 * 23; t++) { Only(g, all); p.body.At = new P3(-44f, -72f, 60f); g.Step(); if (t > 30 * 10) { ticks++; if (others.All(o => (o.at - f.at).Length < 4f)) close++; } } Assert.Contains(GorgeMap.Crowd, c => (c - f.at).Length < 2f); _out.WriteLine($"all three beside it {100f * close / ticks:0}% of the time"); Assert.True(close > ticks * .8f);
        p.body.At = others[0].at + new P3(1.5f, 0f, 0f); for (var t = 0; t < 60; t++) { Only(g, all); g.Step(); } Assert.Contains(others, o => o.act is "wind" or "miss" or "flee"); // whoever comes near has to deal with them
        p.body.At = new P3(-44f, -72f, 60f); for (var t = 0; t < 30 * 20 && g.State.foes.Contains(f); t++) { Only(g, all); p.body.At = new P3(-44f, -72f, 60f); p.body.breath = 100f; g.Step(); } Assert.Contains(g.Fallen(), x => x.Part == "sound.rhythm" && x.Level == "forest");
    }
}
