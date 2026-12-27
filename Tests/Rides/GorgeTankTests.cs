using System;
using System.Linq;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Rides;

public sealed class GorgeTankTests
{
    private const float T = GorgeGame.Tick;
    private static float Down(GorgeGame g, string id) => g.GripOf(GorgeCabin.Line(id)).at;
    private static GorgeGame Farm(string id, int stop, int people)
    {
        var g = new GorgeGame(GorgeGame.Fresh(3)); g.State.Flag("on." + id); for (var i = 0; i < people; i++) { g.Join("abcd"[i].ToString(), "P" + i); var b = g.Find("abcd"[i].ToString()).body; b.At = g.Place.Car(id).Stops[stop]; b.even = b.y; b.breath = 100f; }
        g.GripOf(GorgeCabin.Line(id)).at = stop * g.Place.Grip(GorgeCabin.Line(id)).High; g.Step(); return g;
    }
    // Opens the water until the tank above holds this much. The hands are on the lever, as a player has them.
    private static float Pour(GorgeGame g, string id, int stop, float much)
    {
        var a = g.Find("a").body; var valve = GorgeTank.Valve(id, stop); a.At = g.Place.Grip(valve).At; a.even = a.y; Assert.Equal(valve, g.Offer("a")?.Target); Assert.True(g.Do("a", new GorgeAct { verb = "grip", target = valve }).Ok); var tank = g.GripOf(Down(g, id) < 1f ? GorgeTank.Own(id) : GorgeTank.Far(id)); var t = 0f;
        for (; t < 20f && tank.at < much; t += T) { g.State.foes.Clear(); g.Input("a", new GorgeInput { seq = 1 + (int)(t / T), hx = 0f, hy = -1f }); g.Step(); } g.Do("a", new GorgeAct { verb = "letGo" }); a.At = g.Place.Car(id).Stops[stop]; a.even = a.y; return t;
    }
    private static (float t, bool thrown, float fast) Travel(GorgeGame g, string id, int stop, int people, bool wild = false)
    {
        for (var i = 0; i < people; i++) Assert.True(g.Do("abcd"[i].ToString(), new GorgeAct { verb = "ride", target = id }).Ok); Assert.True(g.Do("a", new GorgeAct { verb = "grip", target = GorgeCabin.Crank(id) }).Ok); var line = g.Place.Grip(GorgeCabin.Line(id)); var way = stop == 0 ? -1 : 1; if (g.Hangs(line) * way < 0f && g.Heavy(id)) g.Do("a", new GorgeAct { verb = "gear" });
        var a = g.Find("a").body; var rests = false; var t = 0f; var fast = 0f; var thrown = false; var goal = stop * line.High; for (; t < 900f && MathF.Abs(Down(g, id) - goal) > .01f && a.mode == Mode.Grip; t += T) { g.State.foes.Clear(); g.State.clock = 500f; if (a.breath < 18f) rests = true; else if (a.breath > 60f) rests = false; var i = new GorgeInput { seq = 1 + (int)(t / T) }; GorgeCabin.Drive(g, a, rests ? 0 : way, ref i, wild); g.Input("a", i); g.Step(); fast = MathF.Max(fast, MathF.Abs(g.GripOf(line.Id).speed)); thrown |= g.Events.Any(e => e.kind == "thrown"); Assert.InRange(Down(g, id), 0f, line.High); } return (t, thrown, fast);
    }

    [Theory]
    [InlineData("car3")]
    [InlineData("car4")]
    public void Water_carries_one_person_both_ways_and_nobody_is_thrown(string id)
    {
        foreach (var stop in new[] { 1, 0 }) { var g = Farm(id, 1 - stop, 1); var want = GorgeTank.Wants(g, id, stop == 1 ? 1 : -1, GorgeCabin.Person); var filled = Pour(g, id, 1 - stop, want); var (t, thrown, fast) = Travel(g, id, stop, 1); Console.WriteLine($"P {id} to {stop}: water {want:0.00} in {filled:0.0} s, {t:0.0} s, fastest {fast:0.0}, breath {g.Find("a").body.breath:0}"); Assert.InRange(MathF.Abs(Down(g, id) - stop * g.Place.Grip(GorgeCabin.Line(id)).High), 0f, .01f); Assert.False(thrown); Assert.InRange(t, 28f, 50f); }
    }

    [Theory]
    [InlineData("car3")]
    [InlineData("car4")]
    public void Every_load_and_every_filling_has_a_way_to_both_stations(string id)
    {
        foreach (var people in new[] { 1, 2, 3, 4 }) foreach (var stop in new[] { 0, 1 }) foreach (var water in new[] { 0f, .5f, 1f }) { var g = Farm(id, 1 - stop, people); g.GripOf(stop == 1 ? GorgeTank.Own(id) : GorgeTank.Far(id)).at = water * GorgeTank.Full; var (t, thrown, fast) = Travel(g, id, stop, people); var at = Down(g, id); Console.WriteLine($"P {id} {people} people to {stop} with {water:0.0}: {t:0} s, fastest {fast:0.0}{(thrown ? ", thrown" : "")}"); Assert.True(MathF.Abs(at - stop * g.Place.Grip(GorgeCabin.Line(id)).High) < .02f, $"{id}, {people} to {stop} with {water}: at {at} after {t} s"); }
    }

    [Theory]
    [InlineData("car3", 0, 1)]
    [InlineData("car3", 1, 0)]
    [InlineData("car3", 1, 1)]
    [InlineData("car4", 0, 0)]
    [InlineData("car4", 1, 1)]
    public void The_automatic_player_pours_and_rides_wherever_the_lift_stands(string id, int from, int stands)
    {
        var g = Farm(id, from, 1); g.GripOf(GorgeCabin.Line(id)).at = stands * g.Place.Grip(GorgeCabin.Line(id)).High; g.Step(); var bot = new GorgeBot(g, "a"); var to = g.Place.Car(id).Stops[1 - from]; var t = 0f;
        foreach (var i in bot.Go(to, id)) { g.State.foes.Clear(); g.State.clock = 500f; g.Input("a", i); g.Step(); t += T; if (t > 300f) break; } Console.WriteLine($"P {id} from {from}, it stands at {stands}: {t:0} s, trouble {string.Join("; ", bot.Trouble)}"); Assert.True((g.Find("a").body.At - to).Length < 1.2f, $"at {g.Find("a").body.At} after {t} s"); Assert.Empty(bot.Trouble); Assert.InRange(t, 30f, 170f);
    }

    [Fact]
    public void Nobody_opens_the_water_of_a_lift_that_still_stands()
    {
        var g = new GorgeGame(GorgeGame.Fresh(3)); g.Join("a", "A"); var b = g.Find("a").body; b.At = g.Place.Grip(GorgeTank.Valve("car3", 1)).At; b.even = b.y; Assert.NotNull(g.Offer("a")?.Why); Assert.False(g.Do("a", new GorgeAct { verb = "grip", target = GorgeTank.Valve("car3", 1) }).Ok);
    }
}
