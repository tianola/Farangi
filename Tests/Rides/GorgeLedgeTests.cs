using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;

namespace StorybookFarm.Tests.Rides;

/// <summary>Edges in both hands: caught out of a leap, climbed onto, followed sideways and let go of.</summary>
public sealed class GorgeLedgeTests
{
    private const float T = GorgeGame.Tick;
    private readonly ITestOutputHelper _out; public GorgeLedgeTests(ITestOutputHelper o) => _out = o;

    // A floor at 10, far from the real gorge, and beside it one that lies higher by so much, turned by so much.
    private const float X = 900f;
    private static GorgeGame Two(float higher, float yaw = 0f)
    {
        var place = GorgeMap.Build(); place.Flat("low", X - 6f, -6f, X + 6f, 6f, 10f); var a = yaw * MathF.PI / 180f; P3 At(float far, float y) => new(X + MathF.Sin(a) * far, y, MathF.Cos(a) * far); place.Run("high", At(6.35f, 10f + higher), At(11.65f, 10f + higher), 6f, "planks");
        var g = new GorgeGame(GorgeGame.Fresh(3), place); g.Join("a", "A"); var b = g.Find("a").body; GorgeAir.Rest(b); b.breath = 100f; b.yaw = yaw; b.At = At(5.2f, 10f); return g;
    }
    private static GorgeInput To(float yaw, float push = 1f, bool jump = false) => new() { mx = MathF.Sin(yaw * MathF.PI / 180f) * push, mz = MathF.Cos(yaw * MathF.PI / 180f) * push, jump = jump };
    private static string Go(GorgeGame g, Body b, float seconds, Func<int, GorgeInput> input) { var seen = ""; for (var i = 0; i < seconds / T; i++) { GorgeWalk.Step(g.Ground, b, input(i), 0f, false, T); if (!seen.EndsWith(b.mode)) seen += (seen == "" ? "" : ",") + b.mode; } return seen; }

    [Theory]
    [InlineData(.7f)] [InlineData(.95f)] [InlineData(1.08f)]
    public void An_edge_a_little_too_high_is_caught_and_climbed(float higher)
    {
        foreach (var yaw in new[] { 0f, 90f, 180f }) { var g = Two(higher, yaw); var b = g.Find("a").body; var seen = Go(g, b, 3f, i => To(yaw, 1f, i == 0)); _out.WriteLine($"{higher} at {yaw}: {seen} {b.At.x:0.0} {b.At.y:0.00} {b.At.z:0.0}, breath {b.breath:0}"); Assert.Equal(10f + higher, b.y, 2); Assert.Equal(Mode.Walk, b.mode); if (higher > .9f) Assert.Contains(Mode.Hang, seen); }
    }

    [Fact]
    public void One_that_is_far_too_high_is_not()
    {
        var g = Two(1.3f); var b = g.Find("a").body; var seen = Go(g, b, 3f, i => To(0f, 1f, i % 40 == 0)); Assert.DoesNotContain(Mode.Hang, seen); Assert.True(b.y < 10.95f);
    }

    [Fact]
    public void Whoever_hangs_waits_gets_tired_and_lets_go()
    {
        // From above: turn round, hang, let go, and land softly although the floor is 3 metres below.
        var g = Two(3f); var b = g.Find("a").body; b.At = new P3(X, 13f, 6.2f); b.yaw = 180f; Assert.True(GorgeLedge.MayLower(g.Ground, b)); Assert.Equal("lower", g.Offer("a")?.Verb); Assert.True(g.Do("a", new GorgeAct { verb = "lower" }).Ok); Assert.Equal(Mode.Hang, b.mode); Assert.Equal(0f, b.yaw, 1); Assert.Equal(13f - GorgeLedge.Long, b.y, 2);
        Go(g, b, 1f, _ => default); Assert.Equal(Mode.Hang, b.mode); var tired = b.breath; Go(g, b, 1f, _ => default); Assert.True(b.breath < tired); var fell = 0f; for (var i = 0; i < 60; i++) { GorgeWalk.Step(g.Ground, b, To(180f, i < 3 ? 1f : 0f), 0f, false, T, out var hit); fell = MathF.Max(fell, hit); } Assert.Equal(10f, b.y, 2); Assert.InRange(fell, 1.6f, 1.9f);
        // The breath ends, and so does the grip.
        b.At = new P3(X, 13f, 6.2f); b.yaw = 180f; b.breath = 20f; Assert.True(GorgeLedge.Lower(g.Ground, b)); Go(g, b, 15f, _ => default); Assert.Equal(10f, b.y, 2); Assert.Equal(Mode.Walk, b.mode);
    }

    [Fact]
    public void Hands_follow_an_edge_and_stop_at_its_end()
    {
        var g = Two(3f); var b = g.Find("a").body; b.At = new P3(X, 13f, 6.2f); b.yaw = 180f; Assert.True(GorgeLedge.Lower(g.Ground, b)); Go(g, b, 2f, _ => To(90f)); Assert.InRange(b.x - X, .9f, 1.2f); Assert.Equal(Mode.Hang, b.mode); b.breath = 100f; Go(g, b, 8f, _ => { b.breath = 100f; return To(90f); }); Assert.InRange(b.x - X, 2.6f, 3f); Assert.Equal(Mode.Hang, b.mode);
        Go(g, b, 2f, _ => To(0f)); Assert.Equal(13f, b.y, 2); Assert.Equal(Mode.Walk, b.mode); Assert.True(g.Ground.Stand(b.x, b.y, b.z, out var _));
    }

    [Fact]
    public void Nobody_hangs_in_front_of_the_same_height()
    {
        var place = new GorgePlace(); place.Flat("a", -3f, -3f, 3f, 3f, 5f); place.Flat("b", -3f, 3f, 3f, 9f, 5f); var g = new GorgeGame(GorgeGame.Fresh(3), place); var b = new Body { mode = Mode.Walk, x = 0f, y = 5f, z = 2.7f }; Assert.False(GorgeLedge.MayLower(g.Ground, b));
    }
}
