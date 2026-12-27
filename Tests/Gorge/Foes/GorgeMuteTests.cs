using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>They find people by noise, fall to one good blow, multiply with every bad one, and lose their face to whoever holds their breath.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeMuteTests
{
    private readonly ITestOutputHelper _out; public GorgeMuteTests(ITestOutputHelper o) => _out = o; private const float T = GorgeGame.Tick; private static readonly P3 Pier = new(5f, -168f, 21.4f);
    private static GorgeGame In(uint seed = 7) { var g = Alone(seed); Me(g).body.At = Pier; Run(g, .1f); g.State.foes.Clear(); g.Events.Clear(); Me(g).safe = 0f; return g; }
    private static void ToTop(GorgeGame g, float off = 0f) { for (var t = 0; t < 90 && MathF.Abs(g.PulseOf(Me(g)).Off(g.Now + T) - off) > T * .6f; t++) g.Step(); }
    private static FoeState Up(GorgeGame g, P3 at) { var f = g.Lay(at); f.act = "listen"; f.step = 3; return f; }

    [Fact]
    public void Noise_wakes_a_sleeper_step_by_step_and_silence_lets_it_sleep()
    {
        var g = In(); var f = g.Lay(Pier + new P3(0f, 0f, 6f)); Run(g, 2f); Assert.Equal(("sleep", 0), (f.act, f.step)); g.Sounds(Pier, .5f, Me(g)); Run(g, .1f); Assert.Equal(("sleep", 1), (f.act, f.step)); g.Sounds(Pier, .5f, Me(g)); Run(g, .1f); Assert.Equal(("sleep", 2), (f.act, f.step)); Run(g, 28f); Assert.Equal(("sleep", 0), (f.act, f.step));
        g.Sounds(Pier, 1f, Me(g)); g.Sounds(Pier, 1f, Me(g)); Run(g, .1f); Assert.Equal("rise", f.act); Me(g).body.At = Pier + new P3(-4f, 0f, 0f); Run(g, 3f); Assert.Equal("come", f.act); Run(g, 40f); Assert.Equal("sleep", f.act); Assert.Contains(g.Events, e => e.kind == "muteSleeps");
    }

    [Fact]
    public void A_lamp_wakes_only_whose_lids_already_tremble()
    {
        foreach (var half in new[] { false, true }) { var g = In(); var f = g.Lay(Pier + new P3(0f, 0f, 3f), half ? .5f : 0f); for (var t = 0; t < 30 * 3; t++) { g.Input("a", new GorgeInput { raise = true }); g.Step(); } Assert.Equal(half, f.act != "sleep"); }
    }

    [Fact]
    public void One_good_blow_fells_it_and_a_bad_one_wakes_another()
    {
        foreach (var good in new[] { true, false })
        {
            var g = In(); var p = Me(g); var f = Up(g, Pier + new P3(0f, 0f, 1.9f)); var other = g.Lay(Pier + new P3(-4f, 0f, 3f)); ToTop(g, good ? 0f : -1f); g.Input("a", new GorgeInput { strike = true }); g.Step();
            if (good) { Assert.True(f.act == "gone" || !g.State.foes.Contains(f)); Assert.Equal("sleep", other.act); } else { Assert.Contains(f, g.State.foes); Assert.Contains(g.Events, e => e.kind == "muteStands"); Run(g, .1f); Assert.Equal("rise", other.act); }
        }
    }

    [Fact]
    public void Blows_at_random_never_raise_more_than_six_and_alone_nobody_rises()
    {
        var g = In(); var p = Me(g); void Flail(int n) { for (var t = 0; t < n; t++) { p.safe = 1f; p.body.breath = 90f; g.Input("a", new GorgeInput { strike = t % 13 == 0 }); g.Step(); Assert.True(g.State.foes.Count(f => f.act != "sleep" && f.act != "gone") <= GorgeGame.MutesMost); } } Flail(300); Assert.Empty(g.State.foes); Up(g, Pier + new P3(4f, 0f, 3f)); Flail(1500); _out.WriteLine(string.Join(" ", g.State.foes.Select(f => f.act + f.at))); Assert.True(g.State.foes.Count > 2); foreach (var f in g.State.foes) Assert.True(g.Ground.Stand(f.at.x, f.at.y, f.at.z, out _));
    }

    [Fact]
    public void A_held_breath_a_slow_hand_and_its_face_is_yours()
    {
        var g = In(); var p = Me(g); var f = Up(g, Pier + new P3(0f, 0f, 1.6f)); Assert.True(g.HoldBreath(p)); Run(g, 2.6f); Assert.NotEqual("wind", f.act); Assert.Equal("face", g.FightOffer("a").Verb); Assert.True(Do(g, "face").Ok); Assert.False(g.Holding(p)); var hand = new Slow();
        for (var t = 0; t < 30 * 20 && p.body.mode == Mode.Led; t++) { g.Input("a", hand.Next()); g.Step(); } Assert.Contains(g.Events, e => e.kind == "unfaced"); Assert.Equal("sleep", f.act); Assert.True(g.Masked(p)); Assert.DoesNotContain(g.Events, e => e.kind == "robbed");
        var other = Up(g, p.body.At + new P3(1f, 0f, 0f)); Run(g, 6f); Assert.NotEqual("wind", other.act); Assert.DoesNotContain(g.Events, e => e.kind == "robbed"); // they take whoever wears it for one of them
    }

    [Fact]
    public void Whoever_only_stands_there_and_breathes_loses_a_face()
    {
        var g = In(); var p = Me(g); Up(g, Pier + new P3(0f, 0f, 1.4f)); for (var t = 0; t < 30 * 10 && !g.Events.Any(e => e.kind == "robbed"); t++) { p.safe = 0f; g.Step(); } Assert.True(g.Lacks(p, "face")); Assert.True(p.body.loss[Sense.Faces] > .2f); Assert.False(GorgeGame.Faceless(p)); p.body.loss[Sense.Faces] = .6f; Assert.True(GorgeGame.Faceless(p));
    }

    // One hand after the other, without haste.
    private sealed class Slow { private float _r = 1f, _l; private bool _down = true; public GorgeInput Next() { const float d = .8f * T; if (_down) { _r -= d; _l = MathF.Min(1f, _l + d * 2f); if (_r <= -.8f) _down = false; } else { _l -= d; _r = MathF.Min(1f, _r + d * 2f); if (_l <= -.8f) _down = true; } return new GorgeInput { hy = _r, ly = _l, left = !_down, loosed = !_down }; } }
}
