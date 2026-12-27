using System.Text.Json;
using StorybookFarm.Gorge;
using Xunit;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Her rope holds whoever falls, pulls them out of fights, always comes undone, and is gone for good once it is cut.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeTiedTests
{
    private const float T = GorgeGame.Tick; private static readonly P3 Nest = new(-12f, -104f, 28f);
    private static GorgeGame In(uint seed = 7) { var g = Alone(seed); Me(g).body.At = Nest; Run(g, .1f); g.State.foes.Clear(); g.Events.Clear(); Me(g).safe = 0f; return g; }
    private static FoeState Bound(GorgeGame g) { var p = Me(g); var f = g.Rouse(GorgeGame.Tied, p.body.At + new P3(1.5f, 0f, 0f), "a"); for (var t = 0; t < 30 * 8 && !g.Roped(p); t++) g.Step(); Assert.True(g.Roped(p)); g.Events.Clear(); return f; }
    private static void Undo(GorgeGame g) { Assert.True(Do(g, "unknot").Ok); for (var t = 0; t < 30; t++) { g.Input("a", new GorgeInput { hy = 1f - t * .05f }); g.Step(); } Assert.Contains(g.Events, e => e.kind == "loop"); Assert.True(g.Roped(Me(g))); for (var t = 0; t < 30; t++) { g.Input("a", new GorgeInput { hy = -.5f, loosed = true, left = true, ly = 1f - t * .05f }); g.Step(); } }

    [Fact]
    public void She_comes_after_a_quiet_while_and_whoever_walks_away_is_not_tied()
    {
        var g = In(); var p = Me(g); Run(g, GorgeGame.QuietTied + 3f); var f = Assert.Single(g.State.foes, x => x.kind == GorgeGame.Tied); for (var t = 0; t < 30 * 60 && f.act != "leave" && f.act != "gone"; t++) { if ((f.at - p.body.At).Length < 2f) p.body.At = (p.body.At - Nest).Length < 2f ? Nest + new P3(6f, 0f, 2f) : Nest; g.Step(); } Assert.False(g.Roped(p)); Assert.True(f.act is "leave" or "gone"); Assert.DoesNotContain(g.Events, e => e.kind == "robbed");
    }

    [Fact]
    public void No_edge_is_the_end_while_the_knot_holds()
    {
        foreach (var roped in new[] { true, false })
        {
            var g = In(); var p = Me(g); if (roped) Bound(g); var edge = new P3(-12f, -104f, 33.5f); p.body.At = edge; Run(g, .3f); var breath = p.body.breath; for (var t = 0; t < 40 && p.body.mode == Mode.Walk; t++) { g.Input("a", new GorgeInput { mz = 1f, run = true, jump = t == 3 }); g.Step(); } var least = 0f; for (var t = 0; t < 30 * 6 && !(p.body.mode == Mode.Walk); t++) { g.Input("a", new GorgeInput { mz = p.body.mode == Mode.Air ? 1f : 0f, run = true }); g.Step(); least = MathF.Min(least, p.body.y + 104f); }
            Assert.Equal(roped, g.Events.Any(e => e.kind == "tiedHeld")); if (roped) { Assert.Equal(-104f, p.body.y, 1); Assert.InRange(least, -4.5f, -2f); Assert.Equal(Mode.Walk, p.body.mode); Assert.DoesNotContain(g.Events, e => e.kind == "fetched"); } else Assert.True(least < -5f, $"{least}");
        }
    }

    [Fact]
    public void She_pulls_at_the_worst_time_and_a_taut_rope_reaches_farther()
    {
        var g = In(); var p = Me(g); var f = Bound(g); f.took = 0f; f.at = p.body.At + new P3(4f, 0f, 0f); var thief = g.Rouse(GorgeGame.Thief, p.body.At + new P3(-1.4f, 0f, 0f), "a"); for (var t = 0; t < 30 * 8 && !g.Events.Any(e => e.kind == "tiedPull"); t++) { p.safe = 0f; g.Step(); } Assert.Contains(g.Events, e => e.kind == "tiedPull"); Assert.Equal(Mode.Air, p.body.mode); Assert.True(p.body.vx > 0f);
        foreach (var taut in new[] { true, false }) { g = In(); p = Me(g); f = Bound(g); p.body.At = Nest; f.at = Nest + new P3(taut ? 6.5f : 3f, 0f, 0f); thief = g.Rouse(GorgeGame.Thief, Nest + new P3(-2.95f, 0f, 0f), "a", 30); thief.act = "listen"; g.Events.Clear(); g.Input("a", new GorgeInput { strike = true, yaw = -90f }); g.Step(); Assert.Equal(taut, thief.life < 30); }
    }

    [Fact]
    public void Two_hands_undo_it_in_front_of_her_and_she_leaves_the_rope()
    {
        var g = In(); var p = Me(g); var f = Bound(g); f.at = p.body.At + new P3(2f, 0f, 0f); Assert.Equal("unknot", g.FightOffer("a").Verb); Undo(g); Assert.False(g.Roped(p)); Assert.True(g.HasHerRope); Assert.Equal(Mode.Walk, p.body.mode); Assert.Equal("leave", f.act);
        g = In(); p = Me(g); f = Bound(g); g.State.foes.Clear(); f = null; Undo(g); Assert.False(g.Roped(p)); Assert.False(g.HasHerRope);
    }

    [Fact]
    public void Cut_she_never_comes_again_and_the_knot_outlives_a_night()
    {
        var g = In(); var p = Me(g); var f = Bound(g); var again = new GorgeGame(JsonSerializer.Deserialize<GorgeState>(Text(g.State), new JsonSerializerOptions { IncludeFields = true })!); again.Join("a", "Άννα"); Me(again).body.At = Nest; Me(again).body.mode = Mode.Walk; Me(again).safe = 0f; Assert.True(again.Roped(Me(again))); Run(again, 3f); Assert.Single(again.State.foes, x => x.kind == GorgeGame.Tied);
        f.at = p.body.At + new P3(0f, 0f, 1.2f); g.Input("a", new GorgeInput { strike = true }); g.Step(); Assert.False(g.Roped(p)); Assert.True(g.State.Has("tied.never")); Run(g, 100f); Assert.DoesNotContain(g.State.foes, x => x.kind == GorgeGame.Tied);
    }
}
