using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;

namespace StorybookFarm.Tests.Rides;

/// <summary>Low things in the way of a run are passed with a hand on top; high ones, long ones and those without a floor behind them stay in the way.</summary>
public sealed class GorgeVaultTests
{
    private const float T = GorgeGame.Tick, X = 900f;
    private readonly ITestOutputHelper _out; public GorgeVaultTests(ITestOutputHelper o) => _out = o;

    private static (GorgeGround ground, Body b) Before(float tall, float halfZ, bool round = false, float floor = 12f)
    {
        var place = new GorgePlace(); place.Flat("floor", X - 6f, -6f, X + 6f, floor, 10f); place.Solid(X, 10f, 0f, round ? .4f : .9f, round ? 0f : halfZ, 0f, "bench", tall);
        return (new GorgeGame(GorgeGame.Fresh(3), place).Ground, new Body { mode = Mode.Walk, x = X, y = 10f, z = -4f, breath = 100f });
    }
    private static (string seen, float slowest, float top) Go(GorgeGround ground, Body b, float seconds, float yaw = 0f, bool run = true)
    {
        var seen = ""; var slowest = 99f; var top = 0f; var a = yaw * MathF.PI / 180f; for (var i = 0; i < seconds / T; i++) { var was = b.At; GorgeWalk.Step(ground, b, new GorgeInput { mx = MathF.Sin(a), mz = MathF.Cos(a), run = run }, 0f, false, T); if (!seen.EndsWith(b.mode + ",")) seen += b.mode + ","; if (i > 25) slowest = MathF.Min(slowest, P3.Flat(b.At, was) / T); top = MathF.Max(top, b.y); } return (seen, slowest, top);
    }

    [Theory]
    [InlineData(.3f, .3f, false)] [InlineData(.6f, .5f, false)] [InlineData(.9f, .4f, false)] [InlineData(1.1f, .35f, false)] [InlineData(1f, 0f, true)]
    public void A_run_goes_over_low_things_without_losing_speed(float tall, float half, bool round)
    {
        var (ground, b) = Before(tall, half, round); var (seen, slowest, top) = Go(ground, b, 2.4f); _out.WriteLine($"{tall}: {seen} slowest {slowest:0.00}, feet {top - 10f:0.00} up, at {b.z:0.0}"); Assert.Equal("walk,over,walk,", seen); Assert.True(slowest > 3.2f, "slows to " + slowest); Assert.True(b.z > 1.5f); Assert.Equal(10f, b.y, 3); Assert.True(top - 10f > tall - .35f);
    }

    [Fact]
    public void A_walk_a_high_thing_a_long_one_and_a_missing_floor_do_not()
    {
        var (ground, b) = Before(.9f, .4f); Assert.DoesNotContain("over", Go(ground, b, 3f, 0f, false).seen);
        (ground, b) = Before(1.3f, .4f); Assert.DoesNotContain("over", Go(ground, b, 3f).seen); (ground, b) = Before(.9f, 1.6f); Assert.DoesNotContain("over", Go(ground, b, 3f).seen);
        (ground, b) = Before(.9f, .4f, false, .75f); Assert.DoesNotContain("over", Go(ground, b, 3f).seen); (ground, b) = Before(.9f, .4f); b.breath = 1f; Assert.DoesNotContain("over", Go(ground, b, 1.05f).seen);
    }

    [Fact]
    public void Nobody_ever_ends_inside_something()
    {
        var g = new GorgeGame(GorgeGame.Fresh(3)); var random = new Random(5); var over = 0; foreach (var thing in g.Place.Blocks.Where(x => x.Tall is > .15f and < 1.3f)) for (var k = 0; k < 24; k++)
        {
            var a = k * MathF.PI / 12f; var far = 2.6f; var b = new Body { mode = Mode.Walk, breath = 100f }; if (!g.Ground.Stand(thing.X - MathF.Sin(a) * far, thing.Y + .1f, thing.Z - MathF.Cos(a) * far, out var h)) continue; b.At = new P3(thing.X - MathF.Sin(a) * far, h, thing.Z - MathF.Cos(a) * far); a += (float)random.NextDouble() * .3f - .15f;
            for (var i = 0; i < 90; i++) { var was = b.mode; GorgeWalk.Step(g.Ground, b, new GorgeInput { mx = MathF.Sin(a), mz = MathF.Cos(a), run = true }, 0f, false, T); if (b.mode == Mode.Over && was != Mode.Over) over++; if (b.mode == Mode.Walk) Assert.True(g.Ground.Stand(b.x, b.y, b.z, out _), $"{thing.Look} at {b.At}"); }
        }
        _out.WriteLine(over + " vaults"); Assert.True(over > 25);
    }
}
