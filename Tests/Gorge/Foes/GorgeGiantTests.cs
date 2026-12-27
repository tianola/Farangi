using StorybookFarm.Gorge;
using Xunit;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Up his arm, still when he jerks, and three screws by hand. Each takes a movement from him, and the last one says which way he falls.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeGiantTests
{
    private const float T = GorgeGame.Tick;
    private static (GorgeGame g, FoeState f) Up(uint seed = 7) { var g = Alone(seed); g.State.clock = 20 * 60f; Stand(g, "gong"); Assert.True(Do(g, "gong", "gong").Ok); var f = g.State.foes.Single(x => x.kind == GorgeGame.Giant); return (g, f); }
    // The fist lands beside whoever leaps aside, and stays in the floor.
    private static void Stuck(GorgeGame g, FoeState f) { var p = Me(g); p.safe = 0f; f.act = "stuck"; f.time = 0f; f.to = f.at + new P3(-4f, 0f, 0f); Assert.True(g.Ground.Stand(f.to.x, f.to.y, f.to.z, out _)); p.body.At = f.to + new P3(-1f, 0f, 0f); p.body.mode = Mode.Walk; p.body.on = null; Assert.Equal("scale", g.FightOffer("a").Verb); Assert.True(Do(g, "scale").Ok); }
    // Climbs to a joint and works there, still around every jerk if careful.
    private static GorgeInput Works(GorgeGame g, float to, ref float t, bool careful) { var b = Me(g).body; var off = GorgeGame.Off(g.Now + T, GorgeGame.JerkEvery); if (careful && MathF.Abs(off) < .3f) return new GorgeInput { hx = b.hx, hy = b.hy, lx = b.lx, ly = b.ly, left = b.left }; var up = to - b.along; if (MathF.Abs(up) > .03f) return new GorgeInput { up = MathF.Sign(up), hy = 1f }; t += T; if (to < 1.5f) return new GorgeInput { hx = MathF.Sin(t * 6f), hy = MathF.Cos(t * 6f) }; var s = t * 1.6f % 1f; return new GorgeInput { hy = s < .7f ? 1f - s * 2.4f : -.68f + (s - .7f) * 5.6f }; }
    private static bool Unscrew(GorgeGame g, FoeState f, int screw, bool careful = true) { var t = 0f; for (var n = 0; n < 30 * 40 && !GorgeGame.Unscrewed(f, screw) && Me(g).body.mode == Mode.Led; n++) { Me(g).body.breath = 100f; g.Input("a", Works(g, screw + 1f, ref t, careful)); g.Step(); } return GorgeGame.Unscrewed(f, screw); }

    [Theory, InlineData(0, 1, 2, "chest"), InlineData(2, 0, 1, "shoulder"), InlineData(1, 2, 0, "elbow")]
    public void Three_screws_in_any_order_bring_him_down_towards_the_last(int a, int b, int c, string side)
    {
        var (g, f) = Up(); Stuck(g, f); foreach (var n in new[] { a, b, c }) Assert.True(Unscrew(g, f, n), $"{n} {Me(g).body.mode} {Me(g).body.along} {string.Join(",", g.Events.Select(e => e.kind).Distinct())}"); Run(g, .2f); Assert.True(g.State.Has("giant")); Assert.Equal(side, g.GiantFell); Assert.Equal("fall", f.act); Assert.NotEqual(Mode.Led, Me(g).body.mode); Assert.Equal(1, GorgeItems.Count(Me(g).basket, "cog") + GorgeItems.Count(g.State.chest, "cog"));
    }

    [Fact]
    public void Whoever_moves_when_he_jerks_is_thrown_off_and_lives()
    {
        var (g, f) = Up(); Stuck(g, f); Assert.False(Unscrew(g, f, 2, false)); Assert.Contains(g.Events, e => e.kind == "shaken"); Run(g, 3f); Assert.False(Me(g).twin); Assert.True(g.Events.Any(e => e.kind == "twitch"));
    }

    [Fact]
    public void Every_screw_takes_a_movement_from_him()
    {
        foreach (var n in new[] { 1, 2 }) { var (g, f) = Up(); var p = Me(g); f.part = n.ToString(); f.act = "come"; var acts = new HashSet<string>(); for (var t = 0; t < 30 * 60; t++) { p.safe = 0f; p.body.breath = 100f; Array.Clear(p.body.loss); p.body.mode = Mode.Walk; p.body.on = null; p.body.At = f.at + new P3(-7f, 0f, 0f); g.Step(); acts.Add(f.act); } Assert.DoesNotContain(n == 1 ? "slam" : "stamp", acts); Assert.Contains(n == 1 ? "stamp" : "slam", acts); }
    }

    [Fact]
    public void His_joints_move_without_a_leap_and_stay_joined()
    {
        var at = new P3(1f, 2f, 3f); var to = at + new P3(6f, 0f, 2f); GorgeGiant? was = null; for (var t = 0f; t < 2.7f; t += T) { var x = GorgeGiant.Pose(at, 70f, "slam", t, to, 2.7f, false); if (was is { } w) { Assert.True((x.Fist - w.Fist).Length < 1.6f, $"{t} {(x.Fist - w.Fist).Length}"); Assert.True((x.Chest - w.Chest).Length < .4f); } Assert.True((x.Shoulder - x.Chest).Length < 1.8f); was = x; }
        var end = GorgeGiant.Pose(at, 70f, "slam", 2.7f, to, 2.7f, false); var stuck = GorgeGiant.Pose(at, 70f, "stuck", 0f, to, 2.7f, false); Assert.True((end.Fist - stuck.Fist).Length < .1f); Assert.True((end.Shoulder - stuck.Shoulder).Length < .1f); Assert.Equal(stuck.Fist, stuck.Along(0f)); Assert.Equal(stuck.Shoulder, stuck.Along(2f));
    }
}
