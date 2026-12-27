using StorybookFarm.Gorge;
using Xunit;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Blows do nothing to him. A beam does, and so do ten beats at his side.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeUnpaidTests
{
    private const float T = GorgeGame.Tick;
    private static GorgeGame In(uint seed = 7) { var g = Alone(seed); Stand(g, "phone4"); Run(g, .1f); g.State.foes.Clear(); g.Events.Clear(); Me(g).safe = 0f; return g; }
    private static FoeState Noosed(GorgeGame g) { var p = Me(g); var f = g.Rouse(GorgeGame.Unpaid, p.body.At + Room(g), "a"); for (var t = 0; t < 30 * 12 && f.act != "noose"; t++) { p.safe = 0f; g.Step(); } Assert.Equal("noose", f.act); return f; }
    private static P3 Room(GorgeGame g) { var at = Me(g).body.At; for (var a = 0; a < 16; a++) { var d = new P3(MathF.Sin(a * .39f) * 3.5f, 0f, MathF.Cos(a * .39f) * 3.5f); if (g.Ground.Stand(at.x + d.x, at.y, at.z + d.z, out _) && g.Ground.Stand(at.x + d.x * .5f, at.y, at.z + d.z * .5f, out _)) return d; } throw new InvalidOperationException("no room"); }

    [Fact]
    public void His_noose_warns_misses_a_leap_and_drags_to_the_beat()
    {
        var g = In(); var p = Me(g); var f = Noosed(g); var wind = g.Events.First(e => e.kind == "wind"); Assert.NotNull(wind); var life = f.life; g.Input("a", new GorgeInput { strike = true, yaw = MathF.Atan2(f.at.x - p.body.x, f.at.z - p.body.z) * 180f / MathF.PI }); g.Step(); Assert.Equal(life, f.life);
        var beats = new List<double>(); for (var t = 0; t < 30 * 10 && f.act == "noose"; t++) { g.Events.Clear(); p.safe = 0f; g.Step(); if (g.Events.Any(e => e.kind == "nooseBeat")) beats.Add(g.Now); } Assert.True(beats.Count >= 2); for (var i = 1; i < beats.Count; i++) Assert.Equal(GorgeGame.ShiftBeat, beats[i] - beats[i - 1], 1); Assert.Equal("flee", f.act); Assert.NotNull(f.part);
        g = In(); p = Me(g); f = g.Rouse(GorgeGame.Unpaid, p.body.At + Room(g), "a"); for (var t = 0; t < 30 * 12 && f.act != "noose" && f.act != "miss"; t++) { p.safe = 0f; if (f.act == "wind") { p.body.mode = Mode.Air; p.body.rise = 2f; } g.Step(); } Assert.Equal("miss", f.act);
    }

    [Fact]
    public void Tied_to_something_that_stands_he_brings_it_down_himself()
    {
        var g = In(); var p = Me(g); var w = g.Place.Blocks.First(b => b.Level == "stage" && Enumerable.Range(0, 16).Any(a => g.Ground.Stand(b.X + MathF.Sin(a * .39f) * (MathF.Max(b.HalfX, b.HalfZ) + 1f), b.Y, b.Z + MathF.Cos(a * .39f) * (MathF.Max(b.HalfX, b.HalfZ) + 1f), out _))); for (var a = 0; a < 16; a++) { var x = new P3(w.X + MathF.Sin(a * .39f) * (MathF.Max(w.HalfX, w.HalfZ) + 1f), w.Y, w.Z + MathF.Cos(a * .39f) * (MathF.Max(w.HalfX, w.HalfZ) + 1f)); if (g.Ground.Stand(x.x, x.y, x.z, out _)) { p.body.At = x; break; } }
        var f = g.Rouse(GorgeGame.Unpaid, p.body.At + Room(g), "a"); f.act = "noose"; Assert.Equal("hitch", g.FightOffer("a").Verb); Assert.True(Do(g, "hitch").Ok); var held = p.body.breath; Run(g, GorgeGame.ShiftBeat * 3f + .2f); Assert.Contains(g.Events, e => e.kind == "beamDown"); Assert.Equal("leave", f.act); Assert.False(g.State.Has("unpaid.paid")); Assert.False(p.twin);
    }

    [Theory, InlineData(true), InlineData(false)]
    public void Ten_beats_beside_him_and_he_sits_down(bool together)
    {
        var g = In(); var p = Me(g); var f = Noosed(g); f.at = p.body.At + Room(g) .Half(); Assert.Equal("shift", g.FightOffer("a").Verb); Assert.True(Do(g, "shift").Ok); var hand = 1f; for (var t = 0; t < 30 * 24 && f.act != "sits"; t++) { p.body.breath = MathF.Max(p.body.breath, 40f); var off = GorgeGame.Off(g.Now + T, GorgeGame.ShiftBeat) - (together ? 0f : .7f); hand = off is > -.05f and < .4f ? hand - .06f : MathF.Min(1f, hand + .08f); g.Input("a", new GorgeInput { hy = hand }); g.Step(); }
        if (together) { Assert.Equal("sits", f.act); Assert.True(g.State.Has("unpaid.paid")); Assert.True(p.body.knots); Assert.Equal(Mode.Walk, p.body.mode); Run(g, 14f); Assert.DoesNotContain(g.State.foes, x => x.kind == GorgeGame.Unpaid); } else { Assert.True(f.step < 2, $"{f.step}"); Assert.DoesNotContain(g.Events, e => e.kind == "robbed"); }
    }
}

internal static class HalfWay { public static P3 Half(this P3 d) => new(d.x * .45f, d.y * .45f, d.z * .45f); }
