using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

[Collection(GorgeHeavy.Name)]
public class GorgeBoatTests
{
    const float Dt = GorgeGame.Tick;

    [Fact]
    public void Random_hands_and_abrupt_changes_of_current_keep_the_hull_finite()
    {
        var rng = new Random(224);
        float Input() => rng.Next(-100, 101) * .1f;
        float? Stroke() => rng.Next(4) == 0 ? null : Input();
        for (int run = 0; run < 1000; run++)
        {
            var boat = new GorgeBoat { people = run % 5, yaw = Input() };
            for (int i = 0; i < 120; i++)
            {
                boat.Step(Dt, Stroke(), Stroke(), new P3(Input(), 0, Input()), Input());
                Assert.True(float.IsFinite(boat.at.Length + boat.velocity.Length + boat.turn + boat.roll));
            }
        }
    }

    [Fact]
    public void Drag_resists_side_slip_more_than_forward_motion()
    {
        var boat = new GorgeBoat { velocity = new P3(1f, 0f, 1f) };
        boat.Step(Dt / 4f, null, null);
        Assert.Equal(1f / (1f + 40f * Dt / 4f / boat.Mass), boat.velocity.z, 6);
        Assert.Equal(1f / (1f + 240f * Dt / 4f / boat.Mass), boat.velocity.x, 6);
    }

    [Theory]
    [InlineData(18.3f, 12, 16)]
    [InlineData(14.1f, 10, 13)]
    [InlineData(27.8f, 18, 24)]
    public void Paired_strokes_cross_in_the_planned_time(float metres, int min, int max)
    {
        var boat = new GorgeBoat { people = 1 };
        int tick = 0;
        while (boat.at.z < metres && tick < 900)
        {
            const float bladeSpeed = 2f * Grip.Stroke / .5f; // 2:1 oar, half a second on the pull
            float? blade = tick % 30 < 15 ? bladeSpeed : null;
            boat.Step(Dt, blade, blade);
            tick++;
        }
        Assert.InRange(tick * Dt, min, max);
        Assert.Equal(0f, boat.at.x);
    }

    [Fact]
    public void Port_and_starboard_mirror_each_other()
    {
        var a = new GorgeBoat();
        var b = new GorgeBoat();
        for (int i = 0; i < 30; i++)
        {
            a.Step(Dt, 2f, null);
            b.Step(Dt, null, 2f);
            Assert.True(a.turn > 0);
            Assert.Equal(a.at.x, -b.at.x);
            Assert.Equal(a.at.z, b.at.z);
            Assert.Equal(a.yaw, -b.yaw);
        }
        Assert.True(a.at.x > 0);
    }

    [Fact]
    public void Blades_can_brake_or_back_up_and_more_mass_delays_acceleration()
    {
        var light = new GorgeBoat { people = 1 };
        var heavy = new GorgeBoat { people = 4, water = 10f };
        Assert.Equal(340f, heavy.Mass);
        heavy.Step(Dt, -2f, -2f);
        light.Step(Dt, -2f, -2f);
        Assert.True(light.velocity.z < heavy.velocity.z && heavy.velocity.z < 0);
        var coast = new GorgeBoat { people = 1, velocity = light.velocity };
        light.Step(Dt, 0, 0);
        coast.Step(Dt, null, null);
        Assert.True(light.velocity.z > coast.velocity.z && light.velocity.z < 0);
    }

    [Fact]
    public void Free_motion_dissipates_energy()
    {
        var rng = new Random(710);
        float Sample() => (float)rng.NextDouble() * 20f - 10f;
        for (int i = 0; i < 10000; i++)
        {
            var boat = new GorgeBoat
            {
                people = i % 5, yaw = Sample(), turn = Sample(),
                velocity = new P3(Sample(), 0, Sample())
            };
            var before = Energy(boat);
            boat.Step(Dt, null, null);
            Assert.InRange(Energy(boat), 0, before);
        }
        static float Energy(GorgeBoat a) => a.Mass * (a.velocity.Length * a.velocity.Length + a.turn * a.turn) / 2f;
    }

    [Fact]
    public void Current_moves_a_drifting_hull_and_blocks_upstream_rowing()
    {
        var flow = GorgeWater.Current(new P3(-16, -168, 31), 10, 2);
        Assert.Equal(flow, GorgeWater.Current(new P3(-16, -168, 31), 10, 2));
        Assert.True(flow.Length > 0);
        var boat = new GorgeBoat { velocity = flow };
        boat.Step(Dt, 0, 0, flow);
        Assert.Equal(flow, boat.velocity);
        Assert.Equal(Dt * flow.z, boat.at.z, 6);
        var upstream = new GorgeBoat();
        for (int i = 0; i < 300; i++)
            upstream.Step(Dt, 100, 100, new P3(0, 0, -2.21f));
        Assert.True(upstream.at.z < 0f);
    }

    [Fact]
    public void Rolling_takes_on_water_and_recentres_when_people_let_go()
    {
        var boat = new GorgeBoat { people = 2 };
        for (int i = 0; i < 90; i++) boat.Step(Dt, null, null, lean: 1f);
        Assert.True(boat.water > 0);
        for (int i = 0; i < 120; i++) boat.Step(Dt, null, null);
        Assert.InRange(MathF.Abs(boat.roll), 0, .001f);
    }

    [Fact]
    public void One_tick_matches_four_substeps_and_invalid_input_cannot_poison_the_next_tick()
    {
        var a = new GorgeBoat();
        var b = new GorgeBoat();
        a.Step(float.NaN, 1, 1);
        a.Step(Dt, float.NaN, float.PositiveInfinity, new P3(float.NaN, 0, 0), float.NaN);
        a.Step(Dt, 3f, 1f);
        for (int i = 0; i < 4; i++) b.Step(Dt / 4f, 3f, 1f);
        Assert.Equal(b.at, a.at);
        Assert.Equal(b.turn, a.turn);
        Assert.Equal(b.roll, a.roll);
    }
}
