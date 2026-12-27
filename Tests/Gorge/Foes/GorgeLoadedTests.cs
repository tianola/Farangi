using System.Text.Json;
using StorybookFarm.Gorge;
using Xunit;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>He carries lost things to where they belong, feels a crooked cage, and leaves the roads cluttered but open while he is down.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeLoadedTests
{
    private static GorgeGame In(uint seed = 7) { var g = Alone(seed); Stand(g, "phone3"); Run(g, .1f); g.State.foes.Clear(); g.Events.Clear(); Me(g).safe = 0f; return g; }
    private static FoeState Porter(GorgeGame g) { var f = g.Rouse(GorgeGame.Loaded, Me(g).body.At + new P3(.8f, 0f, 0f)); f.level = g.Place.LevelAt(Me(g).body.At).Id; f.to = f.at; return f; }
    private static void Put(GorgeGame g, int n, string part, string level, float took = .2f) => g.State.marks.Add(new MarkState { id = "cage." + n, n = n, f = took, text = $"{part}|{level}|0|0|0|a" });
    private static string Part(GorgeGame g, int sense) => sense == 0 ? "sound.steps" : "colour.red";

    [Fact]
    public void Lets_go_of_a_thing_in_the_level_that_keeps_it()
    {
        var g = In(); var f = Porter(g); Put(g, 1, Part(g, 0), f.level); Put(g, 2, Part(g, 1), "sea"); for (var t = 0; t < 30 * 200 && g.Cage().Count() > 1; t++) g.Step(); Assert.Equal("sea", Assert.Single(g.Cage()).Level); Assert.Contains(g.Fallen(), x => x.Level == f.level); Assert.Contains(g.Events, e => e.kind == "cageLays");
    }

    [Theory, InlineData(true), InlineData(false)]
    public void Taking_something_tilts_the_cage_until_something_else_is_in_its_place(bool stows)
    {
        var g = In(); var p = Me(g); var f = Porter(g); Put(g, 1, Part(g, 0), "sea"); GorgeItems.Add(p.basket, GorgeItems.Coffee); Assert.Equal("mount", g.FightOffer("a").Verb); Assert.True(Do(g, "mount").Ok); Run(g, .2f); Assert.Equal(Mode.Led, p.body.mode); Assert.True(p.body.y > f.at.y + 1.5f); Assert.Equal("rummage", g.FightOffer("a").Verb); Assert.True(Do(g, "rummage").Ok); Assert.Empty(g.Cage()); Assert.Equal("stow", g.FightOffer("a").Verb);
        if (stows) { Assert.True(Do(g, "stow").Ok); Run(g, GorgeGame.TiltsFor + 1f); Assert.Equal(Mode.Led, p.body.mode); Assert.DoesNotContain(g.Events, e => e.kind == "cageFeels"); Assert.True(g.Temper(GorgeGame.Loaded) > 0f); }
        else { Run(g, GorgeGame.TiltsFor + 2f); Assert.Contains(g.Events, e => e.kind == "cageFeels"); Assert.True(p.body.mode != Mode.Led, $"{p.body.on} {p.body.breath} {f.act} {p.body.At.y - f.at.y} {string.Join(",", g.Events.Select(e => e.kind))}"); Assert.True(g.Temper(GorgeGame.Loaded) < 0f); Assert.Equal("leave", f.act); }
    }

    [Fact]
    public void Felled_he_spills_everything_and_the_roads_are_slow_but_open_until_he_rises()
    {
        var g = In(); var p = Me(g); var f = Porter(g); Put(g, 1, Part(g, 0), "forest"); Put(g, 2, Part(g, 1), "sea"); f.life = 1; f.at = p.body.At + new P3(0f, 0f, 1.2f); g.Input("a", new GorgeInput { strike = true }); g.Step(); Assert.Equal("gone", f.act); Assert.Empty(g.Cage()); Assert.Equal(2, g.Fallen().Count()); Assert.True(g.Cluttered);
        var climb = g.Place.Climbs.First(c => g.Place.LevelAt(c.Foot)?.Id != g.Place.LevelAt(c.Head)?.Id && g.Ground.Stand(c.Foot.x, c.Foot.y, c.Foot.z, out _)); float Walked(bool cluttered) { var x = In(); if (cluttered) { x.State.Flag("loaded.down"); x.State.marks.Add(new MarkState { id = "road.loaded", n = x.State.day + 2 }); } Me(x).body.At = climb.Foot; Run(x, .2f); var b = Me(x).body; Assert.Equal(cluttered ? GorgeGame.Clutter : 1f, b.pace, 2); Assert.True(Do(x, "climb", climb.Id).Ok); return b.pace; } Walked(true); Walked(false);
        g.State.day += GorgeGame.DownFor; Assert.False(g.Cluttered);
    }

    [Fact]
    public void A_kind_remembers_through_a_save_and_forgets_slowly()
    {
        var g = In(); g.State.marks.Add(new MarkState { id = "temper.thief", f = -.5f }); var again = new GorgeGame(JsonSerializer.Deserialize<GorgeState>(Text(g.State), new JsonSerializerOptions { IncludeFields = true })!); Assert.Equal(-.5f, again.Temper(GorgeGame.Thief), 3); Assert.Equal(0f, again.Temper(GorgeGame.Horn));
        var p = Me(g); g.State.marks.Clear(); var f = g.Rouse(GorgeGame.Thief, p.body.At + new P3(0f, 0f, 1.2f), "a", 1); f.act = "listen"; g.Input("a", new GorgeInput { strike = true }); g.Step(); Assert.True(g.Temper(GorgeGame.Thief) < 0f);
    }

    [Fact]
    public void Whoever_is_liked_gets_a_thing_back_once_in_every_level_and_the_roper_knows_the_knot()
    {
        var g = In(); var p = Me(g); g.State.marks.Add(new MarkState { id = "temper.thief", f = .8f }); foreach (var again in new[] { false, true }) { g.State.foes.Clear(); g.Events.Clear(); p.body.loss[Sense.Colour] = .3f; var f = g.Rouse(GorgeGame.Thief, p.body.At + new P3(1f, 0f, 0f), "a"); f.has = Sense.Colour.ToString(); f.part = "colour.red"; f.took = .3f; f.act = "flee"; f.to = f.at; Run(g, .2f); Assert.Equal(!again, g.Events.Any(e => e.kind == "kindly")); Assert.Equal(again, g.Events.Any(e => e.kind == "tookAway")); }
        g.State.flags.Add("back.roper"); g.State.flags.Add("met.roper"); Stand(g, "n.roper"); Assert.StartsWith("say.roper.", Do(g, "talk", "n.roper").Key); g.State.flags.Add("tied.rope"); Assert.Equal("say.roper.rope", Do(g, "talk", "n.roper").Key); Assert.Equal("say.roper.still", Do(g, "talk", "n.roper").Key); Assert.NotEqual("say.roper.still", Do(g, "talk", "n.roper").Key);
    }
}
