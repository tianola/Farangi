using System;
using System.Linq;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Rides;

public sealed class GorgeCabinTests
{
    private const float T = GorgeGame.Tick;
    private static GorgeGame Farm(int people = 1) { var g = new GorgeGame(GorgeGame.Fresh(3)); for (var i = 0; i < people; i++) g.Join("abcd"[i].ToString(), "P" + i); g.State.Flag("on.moon"); g.State.Flag("on.car5"); return g; }
    private static void Aboard(GorgeGame g, string id, int stop, int people = 1)
    {
        var car = g.Place.Car(id); g.GripOf(car.Grip).at = stop * g.Place.Grip(car.Grip).High; g.Step(); for (var i = 0; i < people; i++) { var b = g.Find("abcd"[i].ToString()).body; b.mode = Mode.Walk; b.on = null; b.At = car.Stops[stop]; b.even = b.y; b.breath = 100f; Assert.True(g.Do("abcd"[i].ToString(), new GorgeAct { verb = "ride", target = id }).Ok); }
        Assert.True(g.Do("a", new GorgeAct { verb = "grip", target = GorgeCabin.Crank(id) }).Ok);
    }
    private static float At(GorgeGame g, string id) => g.State.cars.First(c => c.id == id).at;
    private static float Drive(GorgeGame g, string id, int stop, Func<GorgeInput, GorgeInput>? hands = null, float most = 240f)
    {
        var a = g.Find("a").body; var rests = false; var t = 0f; for (; t < most && At(g, id) != stop && a.mode == Mode.Grip; t += T) { g.State.foes.Clear(); g.State.clock = 500f; if (a.breath < 18f) rests = true; else if (a.breath > 60f) rests = false; var i = new GorgeInput { seq = (int)MathF.Round(t / T) + 1 }; if (hands != null) i = hands(i); else GorgeCabin.Drive(g, a, rests ? 0 : stop == 0 ? -1 : 1, ref i); g.Input("a", i); g.Step(); } return t;
    }

    [Theory]
    [InlineData("car1")]
    [InlineData("car2")]
    [InlineData("moon")]
    [InlineData("car5")]
    public void A_quiet_hand_takes_the_cabin_both_ways_and_nobody_is_thrown(string id)
    {
        foreach (var stop in new[] { 1, 0 }) { var g = Farm(); Aboard(g, id, 1 - stop); var a = g.Find("a").body; var thrown = false; var t = Drive(g, id, stop); thrown |= g.Events.Any(e => e.kind == "thrown"); Assert.True(At(g, id) == stop, $"{id} to {stop}: at {At(g, id)} after {t} s, {a.mode}, breath {a.breath}"); Assert.False(thrown); Assert.InRange(t, 8f, id == "car5" ? 70f : 26f); Assert.True(a.breath > 10f); Console.WriteLine($"P {id} to {stop}: {t:0.0} s, breath {a.breath:0}"); }
    }

    [Fact]
    public void The_brake_holds_as_soon_as_nobody_lifts_it()
    {
        var g = Farm(4); Aboard(g, "car1", 0, 4); Drive(g, "car1", 1, i => { i.loosed = true; i.left = true; i.ly = -1f; return i; }, 1.6f); var line = g.GripOf("car1.line"); var fast = line.speed; Assert.True(MathF.Abs(fast) > 1.5f || line.at > 17f, $"four people run {fast}"); g.Do("a", new GorgeAct { verb = "letGo" }); for (var i = 0; i < 60; i++) g.Step(); Assert.Equal(0f, line.speed); var at = line.at; Assert.InRange(at, 1f, 17f); for (var i = 0; i < 90; i++) g.Step(); Assert.Equal(at, line.at); Assert.Equal(Mode.Ride, g.Find("a").body.mode);
    }

    [Fact]
    public void Whoever_never_brakes_is_thrown_at_the_stop_and_whoever_brakes_late_is_quicker_than_a_calm_hand()
    {
        var g = Farm(); Aboard(g, "car1", 0); var a = g.Find("a").body; var thrown = 0f; var t = 0f; for (; t < 30f && At(g, "car1") != 1f; t += T) { g.State.foes.Clear(); g.Input("a", new GorgeInput { seq = (int)MathF.Round(t / T) + 1, loosed = true, left = true, ly = -1f }); g.Step(); foreach (var e in g.Events) if (e.kind == "thrown") thrown = 1f; } Assert.Equal(1f, thrown); Assert.InRange(t, 5f, 11f); Assert.True(a.breath < 80f); Console.WriteLine($"P never brakes: {t:0.0} s, breath {a.breath:0}");
        g = Farm(); Aboard(g, "car1", 0); var line = g.GripOf("car1.line"); var late = Drive(g, "car1", 1, i => { i.loosed = true; i.left = true; var want = MathF.Min(3.4f, MathF.Sqrt(2f * 2.5f * MathF.Max(0f, 18.7f - line.at)) + .15f); i.ly = line.speed > want ? .4f : -1f; return i; }); Console.WriteLine($"P brakes late: {late:0.0} s"); Assert.InRange(late, 5f, 12f); Assert.DoesNotContain(g.Events, e => e.kind == "thrown");
    }

    [Fact]
    public void Any_company_reaches_both_stops_with_any_basket()
    {
        foreach (var id in new[] { "car1", "car2", "moon", "car5" }) for (var people = 1; people <= 4; people++) foreach (var full in new[] { false, true }) foreach (var stop in new[] { 0, 1 })
        {
            var g = Farm(people); if (full) for (var i = 0; i < people; i++) GorgeItems.Add(g.Find("abcd"[i].ToString()).basket, "onion", 6); Aboard(g, id, 1 - stop, people); var line = g.Place.Grip(id + ".line"); if (g.Hangs(line) * (stop == 0 ? 1 : -1) > .3f) { var r = g.Do("a", new GorgeAct { verb = "gear" }); Assert.True(r.Ok, $"{r.Key} {people} {g.Find("a").body.mode} {g.Find("a").body.on} {g.Find("a").body.breath}"); } var t = Drive(g, id, stop, null, 1200f); Assert.True(At(g, id) == stop, $"{people} people, full {full}, {id} to {stop}: at {At(g, id)} after {t} s, breath {g.Find("a").body.breath}"); if (full && people is 1 or 4) Console.WriteLine($"P {id} {people} people to {stop}: {t:0} s");
        }
    }

    [Theory]
    [InlineData("car1", 0)]
    [InlineData("car1", 1)]
    [InlineData("car2", 0)]
    [InlineData("car2", 1)]
    [InlineData("moon", 0)]
    [InlineData("moon", 1)]
    public void A_cabin_that_is_elsewhere_comes_with_the_winch_of_the_stop(string id, int stop)
    {
        var g = Farm(); var car = g.Place.Car(id); g.GripOf(car.Grip).at = (1 - stop) * g.Place.Grip(car.Grip).High; g.Step(); var b = g.Find("a").body; b.At = car.Stops[stop]; b.breath = 100f; var o = g.Offer("a"); Assert.Equal("grip", o.Verb); Assert.True(g.Do("a", new GorgeAct { verb = o.Verb, target = o.Target }).Ok); var t = Drive(g, id, stop); Assert.True(At(g, id) == stop, $"at {At(g, id)} after {t} s, breath {b.breath}"); Assert.InRange(t, 8f, 40f); g.Do("a", new GorgeAct { verb = "letGo" }); Assert.Equal("ride", g.Offer("a").Verb); Console.WriteLine($"P winch {id} {stop}: {t:0.0} s, breath {b.breath:0}");
    }

    [Fact]
    public void One_cranks_and_a_friend_lifts_the_brake()
    {
        var g = Farm(2); Aboard(g, "car1", 1, 2); Assert.True(g.Do("b", new GorgeAct { verb = "grip", target = "car1.brake" }).Ok); g.Do("a", new GorgeAct { verb = "gear" }); var a = g.Find("a").body; var b = g.Find("b").body;
        for (var n = 1; n < 30 * 200 && At(g, "car1") != 0f && a.mode == Mode.Grip; n++) { g.State.foes.Clear(); g.State.clock = 500f; a.breath = b.breath = 100f; var i = new GorgeInput { seq = n }; GorgeCabin.Drive(g, a, -1, ref i); i.left = false; g.Input("a", i); var j = new GorgeInput { seq = n }; GorgeCabin.Drive(g, b, -1, ref j); g.Input("b", j); g.Step(); } Assert.Equal(0f, At(g, "car1"));
    }

    [Fact]
    public void An_automatic_player_goes_down_and_comes_back_and_fetches_the_cabin()
    {
        foreach (var id in new[] { "car1", "car2", "moon", "car5" }) foreach (var away in new[] { false, true })
        {
            var g = Farm(); var car = g.Place.Car(id); g.GripOf(car.Grip).at = away ? g.Place.Grip(car.Grip).High : 0f; g.Step(); var b = g.Find("a").body; b.At = car.Stops[0]; b.even = b.y; var bot = new GorgeBot(g, "a"); foreach (var to in new[] { car.Stops[1], car.Stops[0] }) { b.breath = 100f; var n = 0; foreach (var i in bot.Go(to, null)) { g.State.foes.Clear(); g.State.clock = 500f; g.Input("a", i); g.Step(); if (++n > 30 * 400) break; } Assert.True((b.At - to).Length < 1.6f, $"{id} away {away}: wants {to}, stands at {b.At} {b.mode}, after {n / 30} s; {string.Join(", ", bot.Trouble)}"); }
        }
    }

    [Theory]
    [InlineData("car1")]
    [InlineData("moon")]
    [InlineData("car3")]
    public void Whoever_lets_go_a_hand_short_of_a_stop_can_step_out_there(string id)
    {
        foreach (var stop in new[] { 0, 1 })
        {
            var g = new GorgeGame(GorgeGame.Fresh(7)); Assert.True(g.Join("a", "a").Ok); g.State.Flag("on." + id); var car = g.Place.Car(id); var line = g.Place.Grip(car.Grip); var s = g.GripOf(line.Id); s.at = stop == 0 ? .1f : line.High - .1f; g.Step(); var p = g.Find("a"); p.body.mode = Mode.Ride; p.body.on = id;
            for (var n = 0; n < 45 && p.body.mode == Mode.Ride; n++) g.Step(); if (p.body.mode == Mode.Ride) Assert.True(g.Do("a", new GorgeAct { verb = "stepOff" }).Ok); Assert.Equal(car.Stops[stop].y, p.body.y, 2); for (var n = 0; n < 30; n++) g.Step(); Assert.Equal(stop, g.Turned(line.Id));
        }
    }
}
