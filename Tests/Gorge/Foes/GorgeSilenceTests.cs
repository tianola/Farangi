using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>The minute without music: sliders that go up one by one, feet that remember, and hands that are led away by the wrist.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeSilenceTests
{
    private readonly ITestOutputHelper _out; public GorgeSilenceTests(ITestOutputHelper o) => _out = o; private const float T = GorgeGame.Tick; private static readonly P3 Corner = new(-44f, -72f, 60f);
    private static GorgeGame Hushed(uint seed = 7) { var g = Alone(seed); Stand(g, "desk"); Run(g, .1f); g.State.foes.Clear(); g.Events.Clear(); Assert.True(Do(g, "mix", "desk", "hush").Ok); return g; }
    private static int Bits(int b) => System.Numerics.BitOperations.PopCount((uint)b);
    private static FoeState Hand(GorgeGame g, P3 at) { var f = g.Rouse(GorgeGame.Hand, at, null, 3); f.act = "come"; return f; }

    // Hand over hand at a chosen pace: one arm draws in while the other reaches out again.
    private sealed class Arms
    {
        private float _right = 1f, _left = 0f; private bool _down = true;
        public GorgeInput Next(float speed) { var d = speed * T; if (_down) { _right = MathF.Max(-1f, _right - d); _left = MathF.Min(1f, _left + d * 2f); if (_right <= -1f) _down = false; } else { _left = MathF.Max(-1f, _left - d); _right = MathF.Min(1f, _right + d * 2f); if (_left <= -1f) _down = true; } return new GorgeInput { hy = _right, ly = _left, left = !_down, loosed = !_down }; }
    }

    [Fact]
    public void Left_alone_the_hands_push_the_sliders_up_one_by_one_until_the_music_is_back()
    {
        var g = Hushed(); Me(g).body.At = Corner; var up = 0; var order = new List<string>(); for (var t = 0; t < 30 * 60 && g.State.rave.hush > 0f; t++) { g.Events.Clear(); g.Step(); foreach (var e in g.Events) if (e.kind == "sliderUp") order.Add(e.key); Assert.InRange(Bits(g.State.rave.up) - up, -GorgeGame.Sliders, 2); up = Bits(g.State.rave.up); }
        Assert.Equal(Enumerable.Range(0, GorgeGame.SlidersLost).Select(i => i.ToString()), order); Assert.Contains(g.Events, e => e.kind == "pressed"); Assert.False(g.Heard); Assert.Equal(0, g.State.rave.up); Assert.Equal(0, g.State.rave.taps);
    }

    [Fact]
    public void Quiet_feet_stay_quiet_and_noise_brings_them_back_until_somebody_calms_them()
    {
        var g = Hushed(); for (var t = 0; t < 30 * 20; t++) { g.State.foes.Clear(); g.Step(); } Assert.Equal(0, g.State.rave.taps); Assert.Equal("no.soothe", Do(g, "soothe").Key);
        for (var n = 0; n < 40 && g.State.rave.taps == 0; n++) { g.Sounds(GorgeMap.Crowd[0], .7f); g.State.foes.Clear(); g.Step(); } Assert.InRange(Bits(g.State.rave.taps), 1, 2); Assert.True(g.State.rave.hush > 0f); var group = System.Numerics.BitOperations.TrailingZeroCount((uint)g.State.rave.taps); Me(g).body.At = GorgeMap.Crowd[group]; Assert.Equal("soothe", g.FightOffer("a").Verb); Assert.True(Do(g, "soothe").Ok); Assert.Equal(0, g.State.rave.taps & 1 << group); Assert.Equal(0f, g.Restless(group));
        for (var n = 0; n < 200 && g.State.rave.hush > 0f; n++) { g.Sounds(GorgeMap.Crowd[2], .8f); g.State.foes.Clear(); g.Step(); } Assert.Contains(g.Events, e => e.kind == "stamped"); Assert.Equal(0f, g.State.rave.hush); Assert.False(g.Heard);
    }

    [Fact]
    public void The_heart_covers_a_blow_that_falls_together_with_it()
    {
        float After(bool on)
        {
            var g = Hushed(); var p = Me(g); p.body.At = GorgeMap.Crowd[0]; for (var t = 0; t < 200; t++) { g.State.foes.Clear(); g.Step(); var off = Math.Abs(g.PulseOf(p).Off(g.Now + T)); if (on ? off < T * .6 : off > g.PulseOf(p).Every * .4) break; }
            var f = Hand(g, p.body.At + new P3(0f, 0f, 1.2f)); f.life = 40; g.Input("a", new GorgeInput { yaw = 0f, strike = true }); g.Step(); Assert.Contains(g.Events, e => e.kind == (on ? "strong" : "weak")); return g.Restless(0);
        }
        float covered = After(true), bare = After(false); _out.WriteLine($"a blow with the heart {covered:0.00}, beside it {bare:0.00}"); Assert.True(bare > .3f); Assert.True(covered < bare * .35f);
    }

    [Fact]
    public void Led_slowly_by_the_wrist_they_grow_calm_and_a_quick_pull_makes_them_rap_on_the_floor()
    {
        (bool calm, bool rapped, float took) Lead(float speed)
        {
            var g = Hushed(); var p = Me(g); p.body.At = Corner; var f = Hand(g, Corner + new P3(1f, 0f, 0f)); Assert.Equal("wrist", g.FightOffer("a").Verb); Assert.True(Do(g, "wrist").Ok); Assert.Equal("tug", f.act); g.Events.Clear(); var arms = new Arms(); var t = 0f; for (; t < 20f && f.act == "tug"; t += T) { g.State.foes.RemoveAll(x => x != f); g.Input("a", arms.Next(speed)); g.Step(); }
            var calm = g.Events.Any(e => e.kind == "calmed"); if (calm) { Assert.Equal(3, f.life); Assert.Equal("leave", f.act); Assert.Equal(Mode.Walk, p.body.mode); } return (calm, g.Events.Any(e => e.kind == "loud"), t);
        }
        var all = new[] { .5f, .8f, 1.1f, 1.5f, 2f, 3f, 5f }.Select(v => (v, r: Lead(v))).ToArray(); foreach (var (v, r) in all) _out.WriteLine($"{v:0.0} m/s: calm {r.calm}, noise {r.rapped}, {r.took:0.0} s");
        Assert.Contains(all, x => x.r.calm && !x.r.rapped); Assert.All(all.Where(x => x.r.calm), x => Assert.False(x.r.rapped)); Assert.True(all[^1].r.rapped); Assert.False(all[^1].r.calm);
    }

    [Fact]
    public void One_slider_at_a_time_goes_down_again_and_only_at_the_desk()
    {
        var g = Hushed(); Assert.Equal("no.sliders", Do(g, "fader").Key); g.State.rave.up = 0b111; Assert.Equal("fader", g.FightOffer("a").Verb); Assert.True(Do(g, "fader").Ok); Assert.Equal(0b11, g.State.rave.up); Do(g, "fader"); Assert.Equal(0b11, g.State.rave.up); Run(g, .9f); Assert.True(Do(g, "mix", "desk", "hush").Ok); Assert.Equal(0b1, g.State.rave.up); Assert.True(g.State.rave.hush > 0f);
        Me(g).body.At = Corner; Run(g, .6f); Assert.Equal("no.far", Do(g, "fader").Key); g.State.rave.taps = 1; g = new GorgeGame(g.State); Assert.Equal(0, g.State.rave.up); Assert.Equal(0, g.State.rave.taps);
    }

    [Fact]
    public void One_of_them_always_waits_before_the_third_slider()
    {
        float Third(bool waits) { var g = Hushed(); Me(g).body.At = Corner; g.State.rave.up = 0b11; var f = Hand(g, g.Place.Spot("desk").At); f.act = "press"; f.step = waits ? 3 : 0; var t = 0f; for (; t < 20f && g.State.rave.up == 0b11; t += T) { g.State.foes.RemoveAll(x => x != f); g.Step(); } return t; }
        Assert.InRange(Third(true) / Third(false), 2.5f, 3.5f);
    }

    // Nobody is struck: whoever comes is taken by the wrist, what went up is pushed down, who taps is calmed.
    [Fact]
    public void The_silence_can_be_kept_without_a_single_blow()
    {
        var kept = 0; for (uint seed = 1; seed <= 8; seed++)
        {
            var g = Hushed(seed); var p = Me(g); var desk = g.Place.Spot("desk").At; var arms = new Arms(); var tap = 0; for (var t = 0; t < 30 * 66 && g.State.rave.hush > 0f; t++)
            {
                var i = new GorgeInput(); if (p.body.mode == Mode.Led) i = arms.Next(.8f); else if (p.body.mode == Mode.Walk)
                {
                    if (g.FightOffer("a") is { } o && o.Why == null && o.Verb is "wrist" or "soothe" or "fader" && ++tap % 6 == 0) { var verb = g.FightOffer("a").Verb; if (Do(g, verb).Ok && verb == "wrist") arms = new Arms(); }
                    var foe = g.State.foes.Where(f => f.act is "come" or "press" or "wind").OrderBy(f => P3.Flat(f.at, desk)).FirstOrDefault(); var to = foe != null && P3.Flat(foe.at, desk) < 5f ? foe.at : desk; var d = to - p.body.At; var l = MathF.Sqrt(d.x * d.x + d.z * d.z); if (l > .8f) { i.mx = d.x / l; i.mz = d.z / l; }
                }
                g.Input("a", i); g.Step(); Assert.DoesNotContain(g.Events, e => e.kind is "strong" or "weak");
            }
            if (g.Heard) kept++; else _out.WriteLine($"seed {seed}: lost after {string.Join(",", g.Events.TakeLast(3).Select(e => e.kind))}");
        }
        _out.WriteLine($"kept without a blow: {kept} of 8"); Assert.InRange(kept, 5, 8);
    }
}
