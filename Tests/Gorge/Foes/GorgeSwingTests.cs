using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;

namespace StorybookFarm.Tests.Gorge;

/// <summary>A tool with weight: when it lands, from where, and what a lazy hand gets for it.</summary>
public class GorgeSwingTests
{
    private readonly ITestOutputHelper _out; public GorgeSwingTests(ITestOutputHelper o) => _out = o;

    // The hand goes from one place to another in so many seconds and stays there. Says every blow and when it landed.
    private static List<(GorgeBlow blow, float at)> Swing(GorgeTool tool, float x0, float y0, float x1, float y1, float seconds, float tick = GorgeGame.Tick)
    {
        var s = new GorgeSwing(); s.Rest(x0, y0); var hits = new List<(GorgeBlow, float)>(); for (var t = tick; t < seconds + .6f; t += tick) { var k = Math.Min(1f, t / seconds); if (s.Step(tool, x0 + (x1 - x0) * k, y0 + (y1 - y0) * k, tick, out var b)) hits.Add((b, t - b.Ago)); } return hits;
    }

    [Theory, InlineData(-.9f, 0f, .9f, 0f, Swung.Right), InlineData(.9f, .1f, -.9f, -.1f, Swung.Left), InlineData(0f, .9f, 0f, -.9f, Swung.Over), InlineData(0f, -.9f, 0f, .9f, Swung.Under), InlineData(0f, -.32f, 0f, 1f, Swung.Thrust), InlineData(.7f, .7f, -.7f, -.6f, Swung.Left)]
    public void Every_way_the_hand_goes_is_one_blow_of_that_way(float x0, float y0, float x1, float y1, string way)
    {
        foreach (var tool in new[] { GorgeTool.Hoe, GorgeTool.Hook, GorgeTool.Hands }) { var hits = Swing(tool, x0, y0, x1, y1, .16f); var one = Assert.Single(hits); Assert.Equal(way, one.blow.Way); Assert.InRange(one.at, .02f, .4f); _out.WriteLine($"{tool.Id} {way}: {one.at:0.000} s, push {one.blow.Push:0.00}"); }
    }

    [Fact]
    public void A_slow_hand_a_resting_hand_and_a_trembling_one_strike_nobody()
    {
        Assert.Empty(Swing(GorgeTool.Hoe, -.9f, 0f, .9f, 0f, 1.2f)); Assert.Empty(Swing(GorgeTool.Hoe, .3f, .3f, .3f, .3f, .1f)); var s = new GorgeSwing(); s.Rest(0f, 0f); var rng = new Random(4); for (var t = 0; t < 3000; t++) Assert.False(s.Step(GorgeTool.Hoe, (float)rng.NextDouble() * .2f, (float)rng.NextDouble() * .2f, GorgeGame.Tick, out _));
    }

    [Fact]
    public void Lifting_the_tool_from_the_middle_strikes_nobody_but_a_quick_jab_forward_does()
    {
        foreach (var tool in new[] { GorgeTool.Hoe, GorgeTool.Hook, GorgeTool.Hands }) foreach (var seconds in new[] { .08f, .12f, .2f, .3f }) { Assert.Empty(Swing(tool, 0f, 0f, 1f, 0f, seconds)); Assert.Empty(Swing(tool, 0f, 0f, -1f, 0f, seconds)); Assert.Empty(Swing(tool, 0f, 0f, 0f, -1f, seconds)); if (seconds >= .2f) Assert.Empty(Swing(tool, 0f, 0f, 0f, 1f, seconds)); else Assert.Equal(Swung.Thrust, Assert.Single(Swing(tool, 0f, 0f, 0f, 1f, seconds)).blow.Way); }
        var s = new GorgeSwing(); s.Rest(0f, 0f); var ways = new List<string>(); for (var t = 1; t <= 30; t++) { var x = t <= 6 ? -t / 6f : t <= 12 ? -1f : Math.Min(1f, -1f + (t - 12) / 2.5f); if (s.Step(GorgeTool.Hoe, x, 0f, GorgeGame.Tick, out var b)) ways.Add(b.Way); } Assert.Equal(new[] { Swung.Right }, ways);
    }

    [Fact]
    public void A_heavier_head_comes_later_and_hits_harder()
    {
        var hoe = Swing(GorgeTool.Hoe, -.9f, 0f, .9f, 0f, .16f)[0]; var hands = Swing(GorgeTool.Hands, -.9f, 0f, .9f, 0f, .16f)[0]; Assert.True(hoe.at > hands.at + .01f); Assert.True(hoe.blow.Push > hands.blow.Push * 1.6f);
        Assert.True(Swing(GorgeTool.Hoe, -.9f, 0f, .9f, 0f, .12f)[0].blow.Push > Swing(GorgeTool.Hoe, -.9f, 0f, .9f, 0f, .35f)[0].blow.Push);
    }

    [Fact]
    public void The_moment_is_known_far_better_than_a_tick()
    {
        foreach (var seconds in new[] { .1f, .16f, .24f }) { var fine = Swing(GorgeTool.Hoe, -.9f, 0f, .9f, 0f, seconds, 1f / 960f)[0].at; var coarse = Swing(GorgeTool.Hoe, -.9f, 0f, .9f, 0f, seconds)[0].at; _out.WriteLine($"{seconds}: {fine:0.000} against {coarse:0.000}"); Assert.True(MathF.Abs(fine - coarse) < .008f); }
    }

    [Fact]
    public void Back_and_forth_is_a_blow_each_way_and_any_hand_stays_finite()
    {
        var s = new GorgeSwing(); s.Rest(-.9f, 0f); var ways = new List<string>(); for (var t = 0; t < 120; t++) if (s.Step(GorgeTool.Hoe, t / 12 % 2 == 0 ? .9f : -.9f, 0f, GorgeGame.Tick, out var b)) ways.Add(b.Way); Assert.Equal(10, ways.Count); for (var i = 0; i < ways.Count; i++) Assert.Equal(i % 2 == 0 ? Swung.Right : Swung.Left, ways[i]);
        var rng = new Random(9); s.Rest(0f, 0f); foreach (var bad in new[] { float.NaN, float.PositiveInfinity, 1e30f, -5f }) s.Step(GorgeTool.Hook, bad, bad, GorgeGame.Tick, out _); for (var t = 0; t < 5000; t++) { s.Step(GorgeTool.Hands, (float)rng.NextDouble() * 4f - 2f, (float)rng.NextDouble() * 4f - 2f, GorgeGame.Tick, out _); Assert.True(MathF.Abs(s.x) < 2.5f && MathF.Abs(s.y) < 2.5f && float.IsFinite(s.vx + s.vy)); }
    }
}
