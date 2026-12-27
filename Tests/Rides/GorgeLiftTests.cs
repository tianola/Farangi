using System.Linq;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Rides;

public sealed class GorgeLiftTests
{
    private static (GorgeGame game, PlayerState p, CarState lift) Start(uint seed = 3) { var g = new GorgeGame(GorgeGame.Fresh(seed)); g.Join("a", "A"); var p = g.Find("a"); p.body.At = g.Place.Spot("bed").At; for (var i = 0; i < 900; i++) g.Step(); return (g, p, g.State.cars.First(c => c.id == StageLevel.Lift)); }
    private static void Put(GorgeGame g, PlayerState p, P3 at) { g.State.foes.Clear(); p.body.mode = Mode.Walk; p.body.on = null; p.body.At = at; p.body.even = at.y; p.body.breath = 100f; }
    private static float Ride(GorgeGame g, PlayerState p, System.Func<GripState, GorgeInput> hand, CarState lift, int to, float most = 90f)
    {
        var s = g.GripOf(StageLevel.Line); var t = 0f; for (; t < most && (lift.at != to || p.body.mode == Mode.Air); t += GorgeGame.Tick) { g.State.foes.Clear(); g.Input("a", hand(s)); g.Step(); } return t;
    }

    [Fact]
    public void An_empty_lift_with_a_bag_on_its_weight_waits_above_and_without_it_below()
    {
        var (g, p, lift) = Start(); Assert.Equal(1f, lift.at); Put(g, p, g.Place.Spot("bagLine").At); Assert.Equal("unbag", g.Offer("a").Verb); Assert.True(g.Do("a", new GorgeAct { verb = "unbag", target = "bagLine" }).Ok);
        for (var i = 0; i < 900; i++) g.Step(); Assert.Equal(0f, lift.at); Put(g, p, g.Place.Spot("bags").At); Assert.Equal("bag", g.Offer("a").Verb); Assert.True(g.Do("a", new GorgeAct { verb = "bag", target = "bags" }).Ok); for (var i = 0; i < 900; i++) g.Step(); Assert.Equal(1f, lift.at);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Down_by_letting_the_rope_run_and_up_by_pulling_all_of_it(bool bag)
    {
        var (g, p, lift) = Start(); var car = g.Place.Car(StageLevel.Lift); var line = g.Place.Grip(StageLevel.Line); Put(g, p, car.Stops[1]); Assert.True(g.Do("a", new GorgeAct { verb = "ride", target = car.Id }).Ok); Assert.True(g.Do("a", new GorgeAct { verb = "grip", target = line.Id }).Ok); if (!bag) g.State.Flag(StageLevel.Bare);
        var bot = 0; GorgeInput Hand(GripState s, int way) { var (x, y) = GorgeHand.Steady(line, s, way, p.body.hy, GorgeGame.Tick); return new GorgeInput { seq = ++bot, hx = x, hy = y, loosed = GorgeHand.Opens(line, s, way) }; }
        var down = Ride(g, p, s => Hand(s, -1), lift, 0); Assert.Equal(0f, lift.at); Assert.InRange(down, 4f, 20f); Assert.True(p.body.breath > 40f, $"down costs {100f - p.body.breath}"); p.body.breath = 100f;
        var up = Ride(g, p, s => Hand(s, 1), lift, 1); Assert.True(lift.at == 1f, $"up to {lift.at} after {up} s, breath {p.body.breath}, {p.body.mode}"); Assert.InRange(up, 6f, 45f); System.Console.WriteLine($"P bag {bag}: down {down:0.0} s, up {up:0.0} s, breath left {p.body.breath:0}");
    }

    [Fact]
    public void A_rope_that_nobody_holds_lets_the_lift_fall_and_it_hurts_only_without_the_bag()
    {
        foreach (var bag in new[] { true, false })
        {
            var (g, p, lift) = Start(); var car = g.Place.Car(StageLevel.Lift); Put(g, p, car.Stops[1]); g.Do("a", new GorgeAct { verb = "ride", target = car.Id }); if (!bag) g.State.Flag(StageLevel.Bare); var thrown = false;
            for (var i = 0; i < 1200 && lift.at != 0f; i++) { g.Input("a", new GorgeInput { seq = i + 1 }); g.Step(); thrown |= g.Events.Any(e => e.kind == "thrown"); } Assert.Equal(0f, lift.at); Assert.Equal(!bag, thrown);
        }
    }

    [Fact]
    public void An_automatic_player_goes_down_and_up_again_wherever_the_lift_stands()
    {
        foreach (var bare in new[] { false, true })
        {
            var (g, p, lift) = Start(); if (bare) g.State.Flag(StageLevel.Bare); for (var i = 0; i < 900; i++) g.Step(); var car = g.Place.Car(StageLevel.Lift); var bot = new GorgeBot(g, "a");
            foreach (var to in new[] { car.Stops[0], car.Stops[1] }) { if (to.y == car.Stops[0].y) Put(g, p, car.Stops[1]); p.body.breath = 100f; var n = 0; foreach (var i in bot.Go(to, null)) { g.State.foes.Clear(); g.State.clock = 500f; g.Input("a", i); g.Step(); if (++n > 30 * 240) break; } Assert.True((p.body.At - to).Length < 1.6f, $"bare {bare}: wants {to}, stands at {p.body.At} {p.body.mode}, lift {lift.at}, after {n / 30} s; {string.Join(", ", bot.Trouble)}"); }
        }
    }
}
