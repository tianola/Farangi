using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;

namespace StorybookFarm.Tests.Rides;

/// <summary>Walking and running down ground that slopes.</summary>
public sealed class GorgeDescentTests
{
    private const float T = GorgeGame.Tick;
    private readonly ITestOutputHelper _out; public GorgeDescentTests(ITestOutputHelper o) => _out = o;

    // Forty metres down towards +z between two flat pieces.
    private static GorgeGround Hill(float steep, int seed = 0, float rough = 0f)
    {
        var place = new GorgePlace(); place.Ground("hill", "dirt", -20f, -10f, 20f, 70f, (x, z) => -steep * Math.Clamp(z, 0f, 40f) + rough * GorgeShape.Noise(x * .2f, z * .2f, seed)); return new GorgeGame(GorgeGame.Fresh(3), place).Ground;
    }

    private static Body Runs(GorgeGround ground, float seconds, Func<float, Body, GorgeInput> steer, Action<Body>? watch = null)
    {
        var b = new Body { mode = Mode.Walk, breath = 100f, x = 0f, z = 5f }; var y = 2f; for (var from = 2f; from > -8f && ground.Under(b.x, from, b.z, out y) == null; from -= .2f) { } b.y = y;
        for (var t = 0f; t < seconds; t += T) { GorgeWalk.Step(ground, b, steer(t, b), 0f, false, T); watch?.Invoke(b); } return b;
    }
    private static float Speed(Body b) => MathF.Sqrt(b.vx * b.vx + b.vz * b.vz);

    [Fact]
    public void A_run_down_a_slope_gathers_speed_and_needs_room_to_stop()
    {
        float Stops(float steep, out float top) { var most = 0f; var from = 0f; var b = Runs(Hill(steep), 4f, (t, b) => { if (t < 2.5f) from = b.z; return new GorgeInput { mz = t < 2.5f ? 1f : 0f, run = true }; }, b => most = MathF.Max(most, Speed(b))); top = most; Assert.True(Speed(b) < .1f); return b.z - from; }
        var flat = Stops(0f, out var plain); var hill = Stops(.6f, out var fast); _out.WriteLine($"flat {plain:0.0} m/s, {flat:0.00} m to stop; slope {fast:0.0} m/s, {hill:0.00} m"); Assert.InRange(plain, 3.5f, 3.65f); Assert.True(fast > 4.2f); Assert.True(hill > flat * 1.8f);
    }

    [Fact]
    public void A_walk_down_the_same_slope_stays_a_walk()
    {
        var most = 0f; Runs(Hill(.6f), 3f, (_, _) => new GorgeInput { mz = 1f }, b => most = MathF.Max(most, Speed(b))); Assert.True(most <= GorgeWalk.Pace + .01f, $"{most}");
    }

    [Fact]
    public void Loose_stones_carry_one_down_and_leaning_back_brakes()
    {
        var on = Runs(Hill(.9f), 1.6f, (_, _) => new GorgeInput { mz = 1f }); Assert.True(on.skids); Assert.True(Speed(on) > 3f, $"{Speed(on)}");
        var aside = Runs(Hill(.9f), 1.6f, (t, _) => new GorgeInput { mz = t < .5f ? 1f : 0f, mx = t < .5f ? 0f : 1f }); Assert.True(aside.x > .7f, $"{aside.x}"); Assert.True(aside.z > 6f);
        var held = Runs(Hill(.9f), 2.2f, (t, _) => new GorgeInput { mz = t < 1f ? 1f : -1f }); Assert.True(held.vz < .1f, $"{held.vz}");
        var still = Runs(Hill(.9f), 2f, (_, _) => default); Assert.Equal(5f, still.z, 2); var up = Runs(Hill(.9f), 2f, (_, _) => new GorgeInput { mz = -1f }); Assert.True(up.z < 4f);
    }

    [Fact]
    public void A_long_slide_is_heard_again_and_again()
    {
        var gait = default(GorgeGaitState); var heard = 0; for (var i = 0; i < 60; i++) GorgeGait.Advance(ref gait, new GorgeGaitMotion(null, new P3(0f, 0f, i * .1f), new P3(0f, 0f, i * .1f + .1f), T, 0f, 1f, true), (at, _) => new GorgeFootSurface(at, "dirt"), e => { if (e.Kind == GorgeFootKind.Skid) heard++; }); Assert.InRange(heard, 4, 6);
    }

    [Fact]
    public void A_thousand_random_descents_leave_nobody_in_the_ground_or_stuck_unless_before_a_drop()
    {
        var stopped = 0; var dice = new Random(5); for (var n = 0; n < 1000; n++)
        {
            var ground = Hill(.2f + .75f * (float)dice.NextDouble(), n, .6f * (float)dice.NextDouble()); if (((Land)ground.Place.Decks.First(x => x.Id == "hill")).Sheer(0f, 5f)) continue; var way = (float)dice.NextDouble() * .8f - .4f; var run = dice.Next(2) == 0;
            var b = Runs(ground, 34f, (t, b) => b.z > 45f ? default : new GorgeInput { mz = 1f, mx = way * MathF.Sin(t), run = run }, b => { Assert.True(ground.Under(b.x, b.y, b.z, out var y) != null && MathF.Abs(y - b.y) < .02f, $"{n}: {b.x} {b.y} {b.z}"); Assert.True(Speed(b) < GorgeWalk.Fastest + .5f); });
            var cliff = false; for (var d = 0f; d < 1.5f; d += .05f) cliff |= ((Land)ground.Place.Decks.First(x => x.Id == "hill")).Sheer(b.x, b.z + d); if (b.z <= 40f) { Assert.True(cliff, $"{n}: stuck at {b.z}"); stopped++; continue; } Assert.True(Speed(b) < .1f);
        }
        _out.WriteLine($"{stopped} of 1000 stood before a drop"); Assert.True(stopped < 100);
    }
}
