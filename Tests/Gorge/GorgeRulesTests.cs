using System.Text.Json;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

[Collection(GorgeHeavy.Name)]
public class GorgeRulesTests
{
    internal static GorgeGame Alone(uint seed = 7) { var g = new GorgeGame(GorgeGame.Fresh(seed)); Assert.True(g.Join("a", "Άννα").Ok); return g; }
    internal static PlayerState Me(GorgeGame g, string key = "a") => g.Find(key);
    internal static void Stand(GorgeGame g, string spot, string key = "a") { var b = Me(g, key).body; b.mode = Mode.Walk; b.on = null; b.At = g.Place.Spot(spot).At; }
    internal static GorgeReply Do(GorgeGame g, string verb, string? target = null, string? item = null, int n = 1, string key = "a") => g.Do(key, new GorgeAct { verb = verb, target = target!, item = item!, n = n });
    internal static string Text(GorgeState s) => JsonSerializer.Serialize(s, new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true });
    internal static void Run(GorgeGame g, float seconds, GorgeInput input = default) { for (var t = 0f; t < seconds; t += GorgeGame.Tick) { g.Input("a", input); g.Step(); } }

    [Fact]
    public void Walking_stops_at_the_edge_of_the_world()
    {
        var g = Alone(); Stand(g, "phone0"); Run(g, 5f, new GorgeInput { mz = 1f, run = true }); Assert.InRange(Me(g).body.z, 2.8f, 3f); Assert.Equal(0f, Me(g).body.y);
    }

    [Fact]
    public void Walls_hold_and_the_door_lets_through()
    {
        var g = Alone(); Run(g, 6f, new GorgeInput { mx = -1f }); Assert.True(Me(g).body.x > 8.2f); Me(g).body.At = new P3(13f, 0f, -17f); Run(g, 4f, new GorgeInput { mz = 1f }); Assert.True(Me(g).body.z > -12f);
    }

    [Fact]
    public void Stairs_carry_down_and_only_the_way_up_costs()
    {
        var g = Alone(); var b = Me(g).body; b.At = new P3(4.8f, 0f, 1.5f); Run(g, 7f, new GorgeInput { mx = 1f }); Assert.Equal(-6f, b.y, 2); Assert.Equal(0f, b.loss[Sense.Breath]);
        b.At = new P3(14.2f, -6f, 1.5f); Run(g, 5f, new GorgeInput { mx = -1f }); Assert.True(b.loss[Sense.Breath] > .02f);
    }

    [Fact]
    public void A_rope_is_climbed_with_breath_and_the_fronts_take_colour()
    {
        var g = Alone(); var b = Me(g).body; b.At = g.Place.Climb("ladderA0").Foot; Assert.True(Do(g, "climb", "ladderA0").Ok); Run(g, 8f, new GorgeInput { up = 1f });
        Assert.Equal(Mode.Walk, b.mode); Assert.Equal(-44f, b.y, 1); Assert.True(b.breath < 100f); Assert.InRange(b.loss[Sense.Colour], .05f, .3f);
    }

    [Fact]
    public void An_empty_breath_slides_down_and_the_dearest_find_is_lost()
    {
        var g = Alone(); var p = Me(g); var rope = g.Place.Climb("ropeDown"); p.body.At = rope.Foot; Assert.True(Do(g, "climb", "ropeDown").Ok); GorgeItems.Add(p.basket, "button"); GorgeItems.Add(p.basket, "doorknob"); Run(g, 7f, new GorgeInput { up = 1f }); Assert.Equal(Mode.Climb, p.body.mode); p.body.breath = 0f;
        Run(g, 4f, new GorgeInput { up = 1f }); Assert.Equal(Mode.Walk, p.body.mode); Assert.Equal(-44f, p.body.y, 1); Assert.Equal(0, GorgeItems.Count(p.basket, "doorknob")); Assert.Equal(1, GorgeItems.Count(p.basket, "button")); Assert.Contains(g.Events, e => e.kind == "lost");
    }

    [Fact]
    public void A_friend_on_the_rope_stops_the_slide()
    {
        var g = Alone(); Assert.True(g.Join("b", "Νίκος").Ok); var rope = g.Place.Climb("ropeDown"); Me(g).body.At = rope.Foot; Me(g, "b").body.At = rope.Head; Assert.True(Do(g, "climb", "ropeDown").Ok); Assert.True(Do(g, "holdRope", "ropeDown", key: "b").Ok);
        Run(g, 6f, new GorgeInput { up = 1f }); Me(g).body.breath = 0f; Run(g, 1.2f, new GorgeInput { up = 1f }); Assert.Equal(Mode.Climb, Me(g).body.mode); Assert.False(Me(g).body.slipping); Assert.True(Me(g).body.y > -43f);
    }

    [Fact]
    public void Coffee_and_rest_make_the_same_height_cheaper()
    {
        float Up(bool warm, float rest) { var b = new Body { warm = warm ? 500f : 0f }; for (var m = 0; m < 36; m++) { GorgeToll.Step(b, -44f - m, 1f, false, .5f); if (rest > 0f && m % 6 == 5) GorgeToll.Step(b, -44f, 0f, true, rest); } return b.loss[Sense.Colour]; }
        var hurry = Up(false, 0f); var calm = Up(false, 8f); var best = Up(true, 8f); Assert.InRange(hurry, .85f, 1f); Assert.InRange(calm, .4f, .65f); Assert.InRange(best, .15f, .35f);
    }

    [Fact]
    public void Home_grown_food_and_sleep_bring_everything_back()
    {
        var g = Alone(); var p = Me(g); p.body.loss[Sense.Colour] = .8f; p.body.loss[Sense.Sound] = .4f; Stand(g, "bed"); Assert.True(Do(g, "sleep", "bed").Ok); Assert.Equal(2, g.State.day); Assert.Equal(.4f, p.body.loss[Sense.Colour], 3);
        Stand(g, "chest"); Assert.True(Do(g, "take", "chest", "onion").Ok); Assert.True(Do(g, "eat", item: "onion").Ok); Stand(g, "bed"); Do(g, "sleep", "bed"); Assert.All(p.body.loss, l => Assert.Equal(0f, l));
    }

    [Fact]
    public void A_bed_grows_only_on_wet_days()
    {
        var g = Alone(); Stand(g, "soil1"); Assert.True(Do(g, "sow", "soil1", "seedOnion").Ok); Assert.Equal("no.canEmpty", Do(g, "water", "soil1").Key); g.State.rain = false; Stand(g, "bed"); var bed = g.State.beds.First(b => b.id == "soil1"); Do(g, "sleep", "bed"); Assert.Equal(0, bed.days);
        for (var i = 0; i < 2; i++) { bed.wet = false; Me(g).water = 0; Stand(g, "well"); Assert.True(Do(g, "fill", "well").Ok); Stand(g, "soil1"); Assert.True(Do(g, "water", "soil1").Ok); Stand(g, "bed"); Do(g, "sleep", "bed"); }
        Stand(g, "soil1"); Assert.True(Do(g, "pick", "soil1").Ok); Assert.Equal(2, GorgeItems.Count(Me(g).basket, "onion")); Assert.Null(bed.crop);
    }

    [Fact]
    public void Two_in_the_morning_brings_you_home_without_your_things_but_with_the_farm()
    {
        var g = Alone(); var p = Me(g); Stand(g, "find2_8"); GorgeItems.Add(p.basket, "paintedWindow"); g.State.coins = 77; var beds = g.State.beds.Count; g.State.clock = GorgeGame.Night - .01f; g.Step();
        Assert.Equal(2, g.State.day); Assert.Equal(0f, p.body.y); Assert.Empty(p.basket); Assert.Equal(77, g.State.coins); Assert.Equal(beds, g.State.beds.Count);
    }

    [Fact]
    public void A_missed_instalment_costs_a_tenth_and_stays()
    {
        var g = Alone(); var d = g.State.debt; var due = d.due; for (var i = 0; i < 3; i++) { Stand(g, "bed"); Do(g, "sleep", "bed"); }
        Assert.Equal(1, d.missed); Assert.Equal(6, d.day); Assert.Equal(due + (due + 9) / 10 + GorgeGame.Instalment(2), d.due); g.State.coins = 5000; Stand(g, "lender"); Assert.Equal("yes.paid", Do(g, "pay", "lender", n: d.due).Key); Assert.Equal(0, d.missed); Assert.Equal("yes.free", Do(g, "pay", "lender", n: 999).Key == "yes.free" ? "yes.free" : PayAll(g)); Assert.True(g.State.Has("free"));
    }
    private static string PayAll(GorgeGame g) { var key = ""; while (g.State.debt.left > 0) key = Do(g, "pay", "lender", n: 999).Key; return key; }

    [Fact]
    public void Parcels_pay_more_on_time()
    {
        var g = Alone(); Stand(g, "depot"); var one = g.State.parcels[0]; Assert.True(Do(g, "takeParcel", "depot", one.id).Ok); Stand(g, one.to); var coins = g.State.coins; Assert.Equal("yes.onTime", Do(g, "deliver", one.to).Key); Assert.Equal(coins + one.pay * 14 / 10, g.State.coins);
        Stand(g, "depot"); var two = g.State.parcels[0]; Assert.True(Do(g, "takeParcel", "depot", two.id).Ok); two.left = .01f; g.Step(); Stand(g, two.to); coins = g.State.coins; Assert.Equal("yes.late", Do(g, "deliver", two.to).Key); Assert.Equal(coins + two.pay * 6 / 10, g.State.coins); Assert.Empty(Me(g).basket);
    }

    [Fact]
    public void The_hoist_carries_finds_home_without_a_toll()
    {
        var g = Alone(3); g.Join("b", "Νίκος"); Me(g, "b").body.At = g.Place.Spot("hoist0").At; var p = Me(g); Stand(g, "hoist2"); GorgeItems.Add(p.basket, "paintedWindow"); Assert.True(Do(g, "load", "hoist2", "paintedWindow").Ok); Assert.Equal(0f, g.Risk("hoist2")); g.GripOf("hoist2.rope").at = GorgeHoist.Way; Assert.True(Do(g, "send", "hoist2").Ok); Assert.Equal("no.hoistAway", Do(g, "send", "hoist2").Key);
        Run(g, 70f); Assert.Equal(1, GorgeItems.Count(g.State.chest, "paintedWindow")); Assert.Equal(0f, p.body.loss[Sense.Colour]);
    }

    [Fact]
    public void Paper_people_and_streets_wait_until_nobody_looks()
    {
        var g = Alone(); var b = Me(g).body; b.At = new P3(-8f, -44f, 6f); var paper = g.State.people.First(p => p.id == "paper1"); Run(g, 12f, new GorgeInput { yaw = 110f }); Assert.Equal(0, paper.place); Run(g, 6f, new GorgeInput { yaw = 290f }); Assert.Equal(1, paper.place);
        var turn = g.State.shifts.First(s => s.id == "turnA"); turn.now = 0; turn.unseen = 0f; b.At = new P3(-3f, -44f, 7f); Run(g, 15f, new GorgeInput { yaw = 290f }); Assert.Equal(0, turn.now); // eyes on the ladder: it stays
        b.At = new P3(-9f, -44f, 2f); Run(g, 5f, new GorgeInput { yaw = 200f }); Assert.Equal(0, turn.now); Run(g, 2f, new GorgeInput { yaw = 200f }); Assert.NotEqual(0, turn.now);
    }

    [Fact]
    public void Nothing_turns_under_a_foot()
    {
        var g = Alone(); var b = Me(g).body; b.At = g.Place.Climb("ladderA0").Foot; g.State.shifts.First(s => s.id == "turnA").now = 0; Do(g, "climb", "ladderA0"); Run(g, 2f, new GorgeInput { up = 1f, yaw = 180f, pitch = 60f }); Run(g, 20f, new GorgeInput { yaw = 0f, pitch = 80f }); Assert.Equal(0, g.State.shifts.First(s => s.id == "turnA").now); Assert.Equal(Mode.Climb, b.mode);
    }

    [Fact]
    public void A_car_that_is_elsewhere_has_to_be_fetched_and_the_one_at_the_crank_carries_everybody()
    {
        var g = Alone(); g.Join("b", "Νίκος"); var car = g.Place.Car("car5"); g.State.Flag("on.car5"); Me(g).body.At = car.Stops[1]; Me(g, "b").body.At = car.Stops[1]; Assert.Equal("no.carAway", Do(g, "ride", "car5").Key); g.GripOf(car.Grip).at = g.Place.Grip(car.Grip).High; g.Step();
        Assert.True(Do(g, "ride", "car5").Ok); Assert.True(Do(g, "ride", "car5", key: "b").Ok); Assert.True(Do(g, "grip", GorgeCabin.Crank("car5")).Ok); Assert.True(g.Heavy("car5")); Assert.True(Do(g, "gear", null).Ok); for (var n = 1; n < 30 * 300 && g.Turned(car.Grip) > 0f; n++) { g.State.foes.Clear(); g.State.clock = 500f; Me(g).body.breath = 60f; var i = new GorgeInput { seq = n }; GorgeCabin.Drive(g, Me(g).body, -1, ref i); g.Input("a", i); g.Step(); }
        Assert.Equal(car.Stops[0].y, Me(g).body.y, 2); Assert.Equal(car.Stops[0].y, Me(g, "b").body.y, 2); Assert.True(Me(g, "b").body.loss[Sense.Breath] > .1f);
    }

    [Fact]
    public void Everybody_must_lie_down_before_the_night_passes()
    {
        var g = Alone(); g.Join("b", "Νίκος"); Stand(g, "bed"); Assert.Equal("yes.wait", Do(g, "sleep", "bed").Key); Assert.Equal(1, g.State.day); Stand(g, "bed", "b"); Do(g, "sleep", "bed", key: "b"); Assert.Equal(2, g.State.day); Assert.Equal(Mode.Walk, Me(g).body.mode);
    }

    [Fact]
    public void A_basket_never_carries_more_than_its_room()
    {
        var g = Alone(); GorgeItems.Add(g.State.chest, "pumpkin", 9); Stand(g, "chest"); Assert.True(Do(g, "take", "chest", "pumpkin", 4).Ok); Assert.Equal("no.heavy", Do(g, "take", "chest", "onion").Key);
    }

    [Fact]
    public void The_same_seed_and_the_same_inputs_give_the_same_game()
    {
        string Play() { var g = Alone(42); for (var i = 0; i < 4000; i++) { g.Input("a", new GorgeInput { mx = MathF.Sin(i * .01f), mz = MathF.Cos(i * .013f), yaw = i }); g.Step(); if (i % 500 == 0) { Stand(g, "bed"); Do(g, "sleep", "bed"); } } return Text(g.State); }
        Assert.Equal(Play(), Play());
    }

    [Fact]
    public void A_save_comes_back_as_it_was_and_mends_what_a_new_map_changed()
    {
        var g = Alone(); Stand(g, "chest"); Do(g, "take", "chest", "onion"); var json = Server.Gorge.GorgeJson.One; var text = json.Write(g.State); var back = json.Read<GorgeState>(text); var loaded = new GorgeGame(back); Assert.Equal(text, json.Write(loaded.State)); Assert.Empty(loaded.Here); // who is playing is never part of a save
        back.beds.RemoveAt(0); back.finds.Add(new FindState { spot = "gone", item = "button" }); back.players[0].body.loss = new float[2]; back.players[0].body.At = new P3(0f, -300f, 0f); var mended = new GorgeGame(back).State; Assert.Equal(12, mended.beds.Count); Assert.DoesNotContain(mended.finds, f => f.spot == "gone"); Assert.Equal(Sense.Count, mended.players[0].body.loss.Length); Assert.Equal(0f, mended.players[0].body.y);
    }

    [Fact]
    public void A_refusal_changes_nothing()
    {
        var dice = new Random(5); var g = Alone(11); string Any(IEnumerable<string> of) { var l = of.ToList(); return l[dice.Next(l.Count)]; }
        var verbs = new[] { "sow", "water", "pick", "fill", "cook", "eat", "drink", "put", "take", "sleep", "buy", "sell", "pay", "grab", "load", "unload", "send", "climb", "holdRope", "ride", "pass", "takeParcel", "deliver", "read", "answer", "wake", "nonsense" };
        var targets = g.Place.Spots.Select(s => s.Id).Concat(g.Place.Climbs.Select(c => c.Id)).Concat(g.Place.Cars.Select(c => c.Id)).Append(null!).ToList(); var items = GorgeItems.All.Select(i => i.Id).Append(null!).Append("junk").ToList(); int yes = 0, no = 0;
        for (var i = 0; i < 20000; i++)
        {
            if (dice.Next(3) == 0) Stand(g, Any(g.Place.Spots.Select(s => s.Id))); var near = g.Offer("a"); var act = near != null && dice.Next(2) == 0 ? new GorgeAct { verb = near.Verb, target = near.Target, item = near.Item ?? Any(items), n = dice.Next(1, 4) } : new GorgeAct { verb = Any(verbs), target = Any(targets), item = Any(items), n = dice.Next(-1, 5) };
            var before = Text(g.State); var reply = g.Do("a", act); if (reply.Ok) yes++; else { no++; Assert.Equal(before, Text(g.State)); }
            Assert.True(g.State.coins >= 0 && g.State.debt.left >= 0 && GorgeItems.Weight(Me(g).basket) <= GorgeItems.Room); Assert.All(Me(g).basket.Concat(g.State.chest), s => Assert.True(s.n > 0)); g.Step();
        }
        Assert.True(yes > 1000 && no > 3000, $"{yes} {no}");
    }
}
