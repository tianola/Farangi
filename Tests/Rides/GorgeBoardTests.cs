using System.Linq;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Rides;

public sealed class GorgeBoardTests
{
    public static readonly string[] Boats = ["boat1", "boat2", "boat4"];

    [Theory, InlineData("boat1"), InlineData("boat2"), InlineData("boat4")]
    public void One_boards_unties_and_takes_the_oars_each_by_an_act_of_its_own(string id)
    {
        var (g, dock) = AtDock(id); Assert.Equal(("board", id), Offer(g)); Assert.True(Do(g, "a", "board", id).Ok); Assert.Equal(Mode.Ride, g.Find("a").body.mode);
        Assert.Equal("no.tied", Do(g, "a", "grip", id + ".oarR").Key); Assert.Equal(("castOff", id), Offer(g)); Assert.True(Do(g, "a", "leave", id).Ok); Assert.Equal(dock, g.Find("a").body.At);
        Assert.True(Do(g, "a", "board", id).Ok); Assert.True(Do(g, "a", "castOff", id).Ok); Assert.Equal(("grip", id + ".oarR"), Offer(g)); Assert.True(Do(g, "a", "grip", id + ".oarR").Ok);
        for (var i = 0; i < 300; i++) g.Step(); Assert.Equal(Mode.Grip, g.Find("a").body.mode); Assert.Equal(-1, g.RideOf(id).dock); // open hands row nobody anywhere
        Assert.True(P3.Flat(g.RideOf(id).boat.at, GorgeRides.Dock(g.Place.Car(id), 0)) < 4f);
    }

    [Theory, InlineData("boat1", 0), InlineData("boat1", 1), InlineData("boat2", 0), InlineData("boat2", 1), InlineData("boat4", 0), InlineData("boat4", 1)]
    public void The_automatic_player_crosses_with_the_same_hands_wherever_the_boat_lies(string id, int from)
    {
        foreach (var lies in new[] { 0, 1 })
        {
            var (g, _) = AtDock(id, from); var car = g.Place.Car(id); var ride = g.RideOf(id); ride.dock = lies; ride.boat.at = GorgeRides.Dock(car, lies); ride.boat.yaw = GorgeRides.Outward(car, lies);
            var bot = new GorgeBot(g, "a"); var ticks = 0; foreach (var i in bot.Cross(id, 1 - from)) { g.Input("a", i); g.Step(); ticks++; }
            Assert.Equal(car.Stops[1 - from], g.Find("a").body.At); Assert.Equal(1 - from, ride.dock); Assert.InRange(ticks * GorgeGame.Tick, 8f, lies == from ? 32f : 75f); Assert.True(g.Find("a").body.breath > 10f);
        }
    }

    [Fact]
    public void From_any_place_on_the_water_every_jetty_hauls_its_boat_in()
    {
        var rng = new Random(77);
        for (var run = 0; run < 90; run++)
        {
            var id = Boats[run % 3]; var stop = run / 3 % 2; var (g, _) = AtDock(id, stop); var ride = g.RideOf(id); ride.dock = -1; ride.boat.at = new P3(rng.Next(-34, 35), -168f, rng.Next(2, 44)); ride.boat.yaw = rng.Next(0, 6); ride.boat.velocity = new P3(rng.Next(-2, 3), 0f, rng.Next(-2, 3)); var from = ride.boat.at;
            var bot = new GorgeBot(g, "a"); var steps = bot.Cross(id, 1 - stop).GetEnumerator(); for (var t = 0; t < 30 * 150 && ride.dock != stop && steps.MoveNext(); t++) { g.Input("a", steps.Current); g.Step(); }
            Assert.True(ride.dock == stop, $"{id} from {from} to {stop} hangs at {ride.boat.at}");
        }
    }

    [Fact]
    public void Two_friends_hold_one_oar_each_and_one_oar_alone_turns_the_boat()
    {
        var (g, dock) = AtDock("boat1"); g.Join("b", "B"); g.Find("b").body.At = dock; foreach (var k in new[] { "a", "b" }) Assert.True(Do(g, k, "board", "boat1").Ok); Do(g, "a", "castOff", "boat1"); Assert.True(Do(g, "a", "grip", "boat1.oarR").Ok); Assert.Equal(("grip", "boat1.oarL"), Offer(g, "b")); Assert.True(Do(g, "b", "grip", "boat1.oarL").Ok);
        var hull = g.RideOf("boat1").boat; var yaw = hull.yaw; Row(g, 90, "a", "b"); Assert.InRange(GorgeTurn(hull.yaw - yaw), -.1f, .1f); Assert.True(hull.velocity.Length > .6f); Assert.NotEqual(g.Find("a").body.At, g.Find("b").body.At);
        yaw = hull.yaw; Row(g, 45, "b"); var left = GorgeTurn(hull.yaw - yaw); Assert.True(left < -.15f, "the left hand turned the bow by " + left);
    }

    [Fact]
    public void Every_closing_of_a_hand_gives_one_entry_and_one_exit_and_a_careful_one_is_four_times_quieter()
    {
        float Loudest(bool careful)
        {
            var (g, _) = AtDock("boat1"); Do(g, "a", "board", "boat1"); Do(g, "a", "castOff", "boat1"); Do(g, "a", "grip", "boat1.oarR"); g.Events.Clear(); var sum = 0f; var n = 0;
            for (var stroke = 0; stroke < 8; stroke++) for (var i = 0; i < 30; i++)
            {
                // Careful: the hand already moves back when it closes. Careless: it slaps the blade in while it still goes forward.
                var y = i < 15 ? .8f - i * .1f : -.7f + (i - 15) * .1f; var shut = careful ? i is > 2 and < 13 : i is < 13 or > 26; g.Input("a", new GorgeInput { hy = y, ly = y, loosed = !shut, left = shut }); g.Step();
                foreach (var e in g.Events) if (e.kind is "oarIn" or "oarOut") { sum += e.loud; n += e.kind == "oarIn" ? 1 : -1; } g.Events.Clear(); if (careful && i == 20) Assert.Equal(0, n);
            }
            Assert.InRange(n, 0, 2); return sum;
        }
        float quiet = Loudest(true), loud = Loudest(false); Assert.True(loud > 4f * quiet, $"careless {loud}, careful {quiet}");
    }

    [Fact]
    public void Random_hands_never_put_a_boat_into_the_planks_and_never_lose_anybody()
    {
        for (var run = 0; run < 60; run++)
        {
            var rng = new Random(run); var id = Boats[run % 3]; var (g, _) = AtDock(id, run / 3 % 2); Do(g, "a", "board", id); Do(g, "a", "castOff", id); Do(g, "a", "grip", id + ".oarR"); var hull = g.RideOf(id).boat; float a = 0f, c = 0f;
            for (var i = 0; i < 900; i++)
            {
                a = Math.Clamp(a + rng.Next(-30, 31) * .01f, -1f, 1f); c = Math.Clamp(c + rng.Next(-30, 31) * .01f, -1f, 1f); g.Input("a", new GorgeInput { hy = a, ly = c, loosed = rng.Next(3) == 0, left = rng.Next(3) > 0 }); g.Step(); if (rng.Next(200) == 0) Do(g, "a", new[] { "letGo", "moor", "bail", "castOff", "leave" }[rng.Next(5)], id); if (rng.Next(60) == 0) Do(g, "a", "grip", id + ".oarR");
                Assert.True(float.IsFinite(hull.at.Length + hull.velocity.Length + hull.yaw + hull.roll)); Assert.InRange(hull.at.x, -35.01f, 35.01f); Assert.InRange(hull.at.z, .99f, 44.01f); if (g.RideOf(id).dock < 0) foreach (var d in g.Place.Decks.Where(d => d.Look == "jetty")) Assert.False(d.Holds(hull.at.x, hull.at.z, out _));
            }
            var b = g.Find("a").body; if (b.mode == Mode.Walk) Assert.True(g.Ground.Stand(b.x, b.y, b.z, out _));
        }
    }

    [Fact]
    public void The_sinking_boat_keeps_its_own_rules()
    {
        var (g, _) = AtDock("boat1"); g.Find("a").body.At = g.Place.Car("boat3").Stops[0]; g.State.Flag("on.boat3"); Assert.Null(g.RideOf("boat3")); Assert.Equal(("ride", "boat3"), Offer(g)); Assert.False(Do(g, "a", "board", "boat3").Ok); Assert.True(Do(g, "a", "ride", "boat3").Ok);
    }

    private static float GorgeTurn(float a) => a - 2f * MathF.PI * MathF.Round(a / (2f * MathF.PI));
    private static void Row(GorgeGame g, int ticks, params string[] who) { for (var i = 0; i < ticks; i++) { var down = i % 30 < 15; var y = down ? .8f - i % 15 * .1f : -.7f + i % 15 * .1f; foreach (var p in g.Here.ToArray()) g.Input(p.key, new GorgeInput { hy = y, loosed = !down || !who.Contains(p.key) }); g.Step(); } }
    internal static (GorgeGame game, P3 dock) AtDock(string id, int stop = 0) { var g = new GorgeGame(GorgeGame.Fresh(5)); g.Join("a", "A"); g.State.Flag("on.moon"); var dock = g.Place.Car(id).Stops[stop]; g.Find("a").body.At = dock; return (g, dock); }
    private static (string, string) Offer(GorgeGame g, string who = "a") { var o = g.Offer(who); return (o?.Verb, o?.Target); }
    private static GorgeReply Do(GorgeGame g, string who, string verb, string id) => g.Do(who, new GorgeAct { verb = verb, target = id });
}
