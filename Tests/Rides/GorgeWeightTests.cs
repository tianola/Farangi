using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Rides;

public sealed class GorgeWeightTests
{
    private const float T = GorgeGame.Tick;
    private static readonly GorgePlace Field = Made();
    private static GorgePlace Made() { var place = new GorgePlace(); place.Flat("field", -20f, -20f, 20f, 20f, 0f, "moss"); return place; }

    private static (GorgeGround, Body) Stands() { var state = GorgeGame.Fresh(3); return (new GorgeGame(state, Field).Ground, new Body()); }
    private static float Speed(Body b) => MathF.Sqrt(b.vx * b.vx + b.vz * b.vz);
    private static void Walk(GorgeGround g, Body b, float mz, bool run, int ticks) { for (var t = 0; t < ticks; t++) GorgeWalk.Step(g, b, new GorgeInput { mz = mz, run = run }, 0f, false, T); }

    [Fact]
    public void A_run_begins_on_the_first_tick_and_is_whole_after_a_few_steps()
    {
        var (g, b) = Stands(); Walk(g, b, 1f, true, 1); Assert.True(b.z > 0f); Assert.InRange(Speed(b), .2f, .5f);
        Walk(g, b, 1f, true, 14); Assert.Equal(GorgeWalk.Run, Speed(b), 2); Assert.InRange(b.z, .7f, 1.4f);
    }

    [Fact]
    public void A_runner_needs_half_a_metre_to_stand_and_a_walker_almost_nothing()
    {
        var (g, b) = Stands(); Walk(g, b, 1f, true, 30); var from = b.z; Walk(g, b, 0f, false, 15); Assert.Equal(0f, Speed(b)); Assert.InRange(b.z - from, .35f, .6f);
        (g, b) = Stands(); Walk(g, b, 1f, false, 30); from = b.z; Walk(g, b, 0f, false, 15); Assert.Equal(0f, Speed(b)); Assert.InRange(b.z - from, .05f, .2f);
    }

    [Fact]
    public void Turning_back_plants_a_foot_and_is_quick()
    {
        var (g, b) = Stands(); Walk(g, b, 1f, true, 30); var t = 0; while (b.vz > -GorgeWalk.Run + .05f && t++ < 60) Walk(g, b, -1f, true, 1); Assert.InRange(t * T, .2f, .5f);
    }

    [Fact]
    public void Speed_never_carries_a_body_over_an_edge_and_a_wall_takes_it_away()
    {
        var (g, b) = Stands(); b.z = 19f; Walk(g, b, 1f, true, 30); Assert.InRange(b.z, 19.5f, 20f); Assert.Equal(Mode.Walk, b.mode); Assert.Equal(0f, b.y); Assert.True(Speed(b) < .7f, $"{Speed(b)}");
    }

    [Fact]
    public void A_soft_landing_runs_on()
    {
        var (g, b) = Stands(); Walk(g, b, 1f, true, 20); GorgeWalk.Step(g, b, new GorgeInput { mz = 1f, run = true, jump = true }, 0f, false, T); Assert.Equal(Mode.Air, b.mode);
        for (var t = 0; t < 60 && b.mode == Mode.Air; t++) Walk(g, b, 1f, true, 1); Assert.Equal(Mode.Walk, b.mode); Assert.True(Speed(b) > 2.5f, $"{Speed(b)}");
    }
}
