using StorybookFarm.Gorge;
using StorybookFarm.Server.Gorge;
using Xunit;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Leaping, falling, gliding, whistling, and the six whose names hang on nails.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeAirTests
{
    private static GorgeInput Way(P3 from, P3 to, bool run = true, bool jump = false) { float dx = to.x - from.x, dz = to.z - from.z, l = MathF.Sqrt(dx * dx + dz * dz); if (l < .05f) return new GorgeInput { run = run, jump = jump }; return new GorgeInput { mx = dx / l, mz = dz / l, run = run, jump = jump }; }

    /// <summary>Leaps towards a point and steers there until the feet are on something. True when that is the floor asked for.</summary>
    private static bool Fly(GorgeGround ground, Body b, P3 to, bool cloth, out string on, out float hit)
    {
        on = ""; hit = 0f; GorgeWalk.Step(ground, b, Way(b.At, to, true, true), 0f, false, GorgeGame.Tick); if (b.mode != Mode.Air) return false; if (cloth) GorgeWalk.Step(ground, b, Way(b.At, to, true, true), 0f, false, GorgeGame.Tick, out hit);
        for (var t = 0; t < 3000 && (b.mode == Mode.Air || b.mode == Mode.Hang); t++) GorgeWalk.Step(ground, b, Way(b.At, to), 0f, false, GorgeGame.Tick, out hit); Assert.Equal(Mode.Walk, b.mode); on = ground.Under(b.x, b.y, b.z, out _)?.Id ?? "nothing"; Assert.NotEqual("nothing", on); return hit > 0f;
    }

    private static GorgeGame Winged(int people = 1) { var g = Alone(); if (people > 1) g.Join("b", "Νίκος"); g.State.Flag("name.tailor"); g.State.Flag("back.tailor"); g.State.Flag("met.tailor"); return g; }

    [Fact]
    public void A_leap_goes_up_comes_down_and_costs_a_little_breath()
    {
        var g = Alone(); var b = Me(g).body; b.At = new P3(0f, 0f, -8f); var top = 0f; Run(g, GorgeGame.Tick, new GorgeInput { jump = true }); Assert.Equal(Mode.Air, b.mode); for (var i = 0; i < 60; i++) { Run(g, GorgeGame.Tick, default); top = MathF.Max(top, b.y); }
        Assert.Equal(Mode.Walk, b.mode); Assert.Equal(0f, b.y, 3); Assert.InRange(top, .6f, 1.1f); Assert.Contains(g.Events, e => e.kind == "touch"); b.breath = 3f; g.Input("a", new GorgeInput { jump = true }); g.Step(); Assert.Equal(Mode.Walk, b.mode);
    }

    [Fact]
    public void Walking_never_becomes_a_fall()
    {
        var g = Alone(); var b = Me(g).body; b.At = new P3(-10f, -16f, 9f); Run(g, 4f, new GorgeInput { mz = 1f, run = true }); Assert.Equal(Mode.Walk, b.mode); Assert.Equal(-16f, b.y, 3);
    }

    [Fact]
    public void Who_leaps_into_nothing_is_brought_back_and_loses_the_dearest_find()
    {
        var g = Alone(); var p = Me(g); GorgeItems.Add(p.basket, "button"); GorgeItems.Add(p.basket, "doorknob"); p.body.At = new P3(0f, 0f, 2.8f); var from = p.body.At; Run(g, GorgeGame.Tick, new GorgeInput { mz = 1f, run = true, jump = true }); for (var i = 0; i < 400 && p.body.mode == Mode.Air; i++) Run(g, GorgeGame.Tick, new GorgeInput { mz = 1f, run = true });
        Assert.Equal(Mode.Walk, p.body.mode); Assert.True((p.body.At - from).Length < .01f, "at " + p.body.At); Assert.Contains(g.Events, e => e.kind == "fetched"); Assert.Equal(1, GorgeItems.Count(p.basket, "button")); Assert.Equal(0, GorgeItems.Count(p.basket, "doorknob"));
    }

    [Fact]
    public void A_cloth_crosses_the_gorge_and_nobody_has_one_before_the_tailor_is_back()
    {
        var g = Alone(); var b = Me(g).body; b.At = new P3(-14f, -16f, 10.8f); Assert.False(Fly(g.Ground, b, new P3(-14f, -30f, 42f), true, out _, out var hit) && hit > 0f && b.z > 38f);
        g = Winged(); b = Me(g).body; b.At = new P3(-14f, -16f, 10.8f); Assert.True(Fly(g.Ground, b, new P3(-14f, -30f, 42f), true, out var on, out hit)); Assert.Equal("far3", on); Assert.True(hit < GorgeAir.Hard, "a glide ends softly, not after " + hit);
    }

    [Fact]
    public void The_moon_and_the_fog_let_nobody_fall_past()
    {
        var g = Winged(); var b = Me(g).body; b.At = new P3(-15f, -150f, 20f); var from = b.At; Fly(g.Ground, b, new P3(-4f, -168f, 22f), true, out _, out var hit); Assert.True(hit < 0f); Assert.True((b.At - from).Length < .01f);
        g.State.Flag("on.moon"); b.breath = 100f; Assert.True(Fly(g.Ground, b, new P3(5f, -168f, 21f), true, out var on, out _), "with the moon down a cloth reaches a jetty"); Assert.Equal("jetty2", on); b.At = new P3(9.8f, -168f, 25f); b.breath = 100f; Fly(g.Ground, b, new P3(15f, -168f, 25f), true, out _, out hit); Assert.True(hit < 0f, "the fog holds nobody");
    }

    [Theory]
    [InlineData("tailor", false)] [InlineData("roper", true)] [InlineData("postman", true)] [InlineData("cook", true)] [InlineData("singer", true)] [InlineData("lamper", true)]
    public void Every_nail_can_be_reached_and_left(string who, bool cloth)
    {
        var g = Winged(); foreach (var c in g.Place.Cars) g.State.Flag("on." + c.Id); var ground = g.Ground; var nail = g.Place.Decks.First(d => d.Id == "nail." + who); var spot = g.Place.Spot("name." + who).At; Assert.True(ground.Stand(spot.x, spot.y, spot.z, out _)); var walked = new GorgeRoute(g.Place, _ => 0).All(g.Place.Spot("bed").At);
        Assert.DoesNotContain(walked, at => nail.Holds(at.x, at.z, out var h) && MathF.Abs(h - at.y) < .1f); // no path goes there
        bool Lands(P3 from, P3 to, string want, bool open) { var b = new Body { At = from }; return Fly(ground, b, to, open, out var on, out var hit) && (want == null ? !on.StartsWith("nail.") : on == want); }
        var ways = walked.Where(at => at.y > nail.Y - .3f && at.y < nail.Y + 34f && P3.Flat(at, spot) < 34f).ToList(); Assert.Contains(ways, at => Lands(at, spot, nail.Id, cloth)); if (cloth) Assert.DoesNotContain(ways.Where((_, i) => i % 7 == 0), at => at.y - nail.Y < 9f && Lands(at, spot, nail.Id, false));
        var edges = new List<P3>(); for (var i = 0; i < 36; i++) { var a = i * MathF.PI / 18f; edges.Add(new P3(nail.X + nail.HalfX * .9f * Math.Clamp(MathF.Sin(a) * 1.4f, -1f, 1f), nail.Y, nail.Z + nail.HalfZ * .9f * Math.Clamp(MathF.Cos(a) * 1.4f, -1f, 1f))); }
        Assert.Contains(edges, at => Lands(at, at + new P3((at.x - nail.X) * 12f, 0f, (at.z - nail.Z) * 12f), null, cloth));
    }

    /// <summary>The streets turn while nobody looks. Whoever went out to a nail the day before must still find it and still get away.</summary>
    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void No_nail_becomes_a_trap_when_the_streets_turn(int a)
    {
        for (var b = 0; b < 2; b++) for (var c = 0; c < 2; c++)
        {
            int Turned(string id) => id switch { "turnA" => a, "turnB" => b, "turnC" => c, "turnD" => c, _ => 0 }; var g = Winged(); foreach (var x in g.Place.Cars) g.State.Flag("on." + x.Id); var ground = new GorgeGround(g.Place, Turned) { Flying = () => true, Bottom = () => GorgeGame.FogTop }; var walked = new GorgeRoute(g.Place, Turned).All(g.Place.Spot("bed").At);
            foreach (var who in GorgeGame.Forgotten)
            {
                var nail = g.Place.Decks.First(d => d.Id == "nail." + who); var spot = g.Place.Spot("name." + who).At; bool Lands(P3 from, P3 to, bool there) { var body = new Body { At = from }; return Fly(ground, body, to, true, out var on, out _) && (there ? on == nail.Id : !on.StartsWith("nail.")); }
                Assert.True(walked.Any(at => at.y > nail.Y - .3f && at.y < nail.Y + 34f && P3.Flat(at, spot) < 34f && Lands(at, spot, true)), $"nobody gets to {who} with {a}{b}{c}");
                var away = false; for (var i = 0; i < 36 && !away; i++) { var k = i * MathF.PI / 18f; var at = new P3(nail.X + nail.HalfX * .9f * Math.Clamp(MathF.Sin(k) * 1.4f, -1f, 1f), nail.Y, nail.Z + nail.HalfZ * .9f * Math.Clamp(MathF.Cos(k) * 1.4f, -1f, 1f)); away = Lands(at, at + new P3((at.x - nail.X) * 12f, 0f, (at.z - nail.Z) * 12f), false); } Assert.True(away, $"nobody leaves {who} with {a}{b}{c}");
            }
        }
    }

    [Fact]
    public void A_rope_can_be_caught_in_the_air()
    {
        var g = Alone(); var p = Me(g); var rope = g.Place.Climb("ropeDown"); p.body.At = new P3(-5.6f, -34f, 7.6f); g.Input("a", new GorgeInput { mz = 1f, jump = true }); g.Step(); for (var i = 0; i < 40 && p.body.y > -35.5f; i++) g.Step(); Assert.Equal(Mode.Air, p.body.mode); Assert.Equal("catch", g.Offer("a")?.Verb); Assert.True(Do(g, "climb", "ropeDown").Ok); Assert.Equal(Mode.Climb, p.body.mode); Assert.InRange(p.body.along, 0f, rope.Tall);
    }

    [Fact]
    public void Leaving_or_saving_in_the_air_puts_the_feet_back_on_the_ground()
    {
        var g = Alone(); g.Join("b", "Νίκος"); var b = Me(g, "b").body; b.At = new P3(0f, 0f, 2.8f); var from = b.At; for (var i = 0; i < 12; i++) { g.Input("b", new GorgeInput { mz = 1f, run = true, jump = i == 0 }); g.Step(); } Assert.Equal(Mode.Air, b.mode); var saved = GorgeJson.One.Read<GorgeState>(GorgeJson.One.Write(g.State)); var again = new GorgeGame(saved).Find("b").body; Assert.Equal(Mode.Walk, again.mode); Assert.True((again.At - from).Length < .01f); g.Leave("b"); Assert.Equal(Mode.Walk, b.mode); Assert.True((b.At - from).Length < .01f);
    }

    [Fact]
    public void A_name_brings_its_owner_back_the_next_morning_and_they_help()
    {
        var g = Alone(); foreach (var who in GorgeGame.Forgotten)
        {
            Assert.False(g.Back(who)); Stand(g, "n." + who); Assert.False(Do(g, "talk", "n." + who).Ok); Stand(g, "name." + who); Assert.Equal("name", g.Offer("a")?.Verb); Assert.True(Do(g, "name", "name." + who).Ok); Assert.False(Do(g, "name", "name." + who).Ok); Assert.False(g.Back(who)); g.Events.Clear(); Stand(g, "bed"); Assert.True(Do(g, "sleep", "bed").Ok); Assert.True(g.Back(who)); Assert.Contains(g.Events, e => e.kind == "back" && e.key == who);
            Stand(g, "n." + who); Assert.False(g.Met(who)); Assert.Equal("say." + who + ".0", Do(g, "talk", "n." + who).Key); Assert.True(g.Met(who)); Assert.StartsWith("say." + who + ".", Do(g, "talk", "n." + who).Key); for (var i = 0; i < GorgeGame.Sayings; i++) Assert.True(GorgeText.Has("say." + who + "." + i));
        }
        Assert.True(Me(g).body.knots); Assert.Equal(5, g.State.parcels.Count == 5 ? 5 : new GorgeGame(g.State).State.parcels.Count + 1); GorgeItems.Add(Me(g).basket, GorgeItems.Coffee); Do(g, "drink"); Assert.Equal(GorgeGame.CoffeeWarm * 2f, Me(g).body.warm);
    }

    [Fact]
    public void The_last_name_is_the_players_and_waits_for_the_other_six()
    {
        var g = Alone(); Stand(g, "name.own"); Assert.False(Do(g, "name", "name.own").Ok); foreach (var who in GorgeGame.Forgotten) { g.State.Flag("name." + who); g.State.Flag("back." + who); } Me(g).body.loss[Sense.Names] = .8f; Assert.True(Do(g, "name", "name.own").Ok); Assert.Equal(0f, Me(g).body.loss[Sense.Names]); Me(g).body.loss[Sense.Names] = .5f; Run(g, .1f, default); Assert.Equal(0f, Me(g).body.loss[Sense.Names]);
    }

    [Fact]
    public void The_song_gives_back_what_the_climb_took_in_the_evening_only()
    {
        var g = Alone(); g.State.Flag("met.singer"); Stand(g, "n.singer"); var l = Me(g).body.loss; l[Sense.Sound] = l[Sense.Colour] = .5f; g.State.clock = 12 * 60f; Run(g, 5f, default); Assert.Equal(.5f, l[Sense.Sound]); g.State.clock = 20 * 60f; Run(g, 10f, default); Assert.InRange(l[Sense.Sound], .3f, .45f); Assert.InRange(l[Sense.Colour], .3f, .45f);
    }

    [Fact]
    public void A_whistle_is_answered_by_the_nearest_hidden_thing()
    {
        var g = Alone(); g.State.finds.Clear(); g.State.finds.Add(new FindState { spot = "find1_0", item = "button" }); g.State.finds.Add(new FindState { spot = "find1_1", item = "button" }); Me(g).body.At = new P3(16f, -6f, 3f); Assert.True(Do(g, "whistle").Ok); var echo = Assert.Single(g.Events, e => e.kind == "echo"); Assert.Equal("find", echo.key); Assert.Equal(g.Place.Spot("find1_0").At.x, echo.at.x); Assert.False(Do(g, "whistle").Ok); Run(g, GorgeGame.WhistleEvery + .1f, default); g.State.finds.Clear(); g.Events.Clear(); Assert.True(Do(g, "whistle").Ok); Assert.Equal("name", Assert.Single(g.Events, e => e.kind == "echo").key);
    }

    [Fact]
    public void One_thing_a_day_is_worth_half_as_much_again_and_the_dice_do_not_know()
    {
        var g = Alone(); Assert.Null(g.Wanted); var windy = 0; for (var day = 2; day < 40; day++) { Stand(g, "bed"); Do(g, "sleep", "bed"); Assert.NotNull(g.Wanted); var d = GorgeItems.Of(g.Wanted); Assert.Equal(1, d.Layer); if (g.State.debt.missed < 2) Assert.Equal(d.Price * 3 / 2, g.Price(d.Id)); if (g.State.wind) windy++; } Assert.InRange(windy, 3, 18);
    }

    [Fact]
    public void Every_new_sentence_is_there()
    {
        foreach (var who in GorgeGame.Forgotten.Append("own")) Assert.True(GorgeText.Has("yes.name." + who)); foreach (var k in new[] { "do.name", "do.talk", "do.catch", "no.air", "no.whistle", "yes.whistle.none", "is.back", "is.fetched", "is.wind", "is.windCloth", "shop.wanted", "note.names", "note.names2", "note.names6" }) Assert.True(GorgeText.Has(k), k);
    }
}
