using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;

namespace StorybookFarm.Tests.Gorge;

[Collection(GorgeHeavy.Name)]
public class GorgeDeepTests(ITestOutputHelper output)
{
    private static GorgeGame Fresh(params string[] names) { var g = new GorgeGame(GorgeGame.Fresh(7)); foreach (var n in names) Assert.True(g.Join(n, n).Ok); return g; }
    private static void Stand(GorgeGame g, string who, string spot) => g.Find(who).body.At = g.Place.Spot(spot).At;
    private static GorgeReply Do(GorgeGame g, string who, string verb, string? target = null, string? item = null) => g.Do(who, new GorgeAct { verb = verb, target = target, item = item });
    private static void Run(GorgeGame g, float seconds, Action? each = null) { for (var t = 0; t < seconds / GorgeGame.Tick; t++) { each?.Invoke(); g.Step(); } }

    [Fact]
    public void The_stage_needs_no_lever_the_sea_needs_the_moon_and_the_bottom_needs_the_bell()
    {
        var p = GorgeMap.Place; P3[] All(params string[] open) => [.. new GorgeRoute(p, _ => 0, c => open.Contains(c)).All(p.Spot("bed").At)]; P3[] first = All(), second = All("moon"), third = All("moon", "boat3");
        foreach (var s in p.Spots.Where(s => !Nailed(s) && s.Kind != "heart")) { bool In(P3[] all) => all.Any(q => (q - s.At).Length < 1.2f); Assert.Equal(s.Layer < 5 || s.Layer == GorgeGame.Raver, In(first)); Assert.Equal(s.Layer < 6 || s.Layer == GorgeGame.Raver, In(second)); Assert.True(In(third), s.Id); }
    }

    // Six names hang where no path goes. GorgeAirTests shows that each can be reached and left through the air.
    internal static bool Nailed(Spot s) => s.Kind == "name" && s.Data != GorgeGame.Own;

    [Fact]
    public void The_moon_comes_down_by_hand_and_the_boat_only_the_morning_after_the_bell()
    {
        var g = Fresh("a"); void Sleep() { Stand(g, "a", "bed"); Assert.True(Do(g, "a", "sleep", "bed").Ok); } Sleep(); Assert.False(g.Open("moon")); Stand(g, "a", "script"); Run(g, .2f); g.Find("a").body.At = g.Place.Car("moon").Stops[0]; Assert.Equal("no.still.moon", g.Offer("a").Why); Sleep(); Assert.False(g.Open("moon")); Stand(g, "a", "leverMoon"); Assert.Equal("yes.on.moon", Do(g, "a", "lever", "leverMoon").Key); Assert.True(g.Open("moon"));
        Stand(g, "a", "bell"); Assert.Equal("yes.rung", Do(g, "a", "lever", "bell").Key); Assert.Equal("no.leverDone", Do(g, "a", "lever", "bell").Key); Assert.False(g.Open("boat3")); Sleep(); Assert.True(g.Open("boat3")); Assert.False(g.Open("car3"));
    }

    [Fact]
    public void Nobody_is_caught_in_the_deep_when_the_boughs_turn()
    {
        var p = GorgeMap.Place; foreach (var turned in new[] { 0, 1 }) foreach (var from in p.Spots.Where(s => s.Layer >= 3 && s.Layer != GorgeGame.Raver && !Nailed(s))) Assert.True(new GorgeRoute(p, _ => turned, c => c is "moon" or "boat3").Find(from.At, p.Spot("bed").At) != null, from.Id);
    }

    [Theory, InlineData("cut"), InlineData("tug"), InlineData(null)]
    public void A_diver_reaches_the_bottom_and_wakes_at_home(string? wish)
    {
        var g = Fresh("a"); var bot = new GorgeBot(g, "a") { Style = GorgeBot.Diver, Wish = wish }; var ends = new List<string>(); var lines = new List<string>(); for (var day = 1; day <= 4; day++) { var low = 0f; var clock = 0f; float[] loss = []; foreach (var i in bot.Day()) { clock = g.State.clock; g.Input("a", i); g.Step(); low = MathF.Min(low, g.Find("a").body.y); if (g.State.clock > 400f) loss = [.. g.Find("a").body.loss]; foreach (var e in g.Events) { if (e.kind == "end") { Assert.True(day >= 2); ends.Add(e.key); } if (e.kind is "collapse" or "metTook" or "met" or "mimicked" or "lost") lines.Add(day + " " + e.kind); } g.Events.Clear(); } output.WriteLine($"{wish} day {day}: to bed {clock / 60:0.0}h, lowest {low:0}, deepest layer {bot.Deepest}, finds {bot.Finds}, coins {g.State.coins}, loss {string.Join(" ", loss.Select(x => x.ToString("0.00")))}"); }
        output.WriteLine(string.Join("; ", lines.Concat(bot.Trouble))); Assert.Empty(bot.Trouble); Assert.Equal(6, bot.Deepest); Assert.DoesNotContain(lines, l => l.EndsWith("collapse")); Assert.Equal(5, g.State.day); Assert.Equal(wish, g.Ending); if (wish != null) Assert.Contains(wish, ends);
    }

    [Fact]
    public void A_voice_is_quiet_after_food_from_home_and_takes_hearing_from_empty_hands()
    {
        var g = Fresh("a"); Stand(g, "a", "mimic1"); Run(g, 1f); var said = Assert.Single(g.Events, e => e.kind == "voice"); Assert.True(GorgeText.Has(said.key)); Assert.Equal("no.foodForIt", g.Offer("a").Why);
        GorgeItems.Add(g.Find("a").basket, "onion"); Assert.Equal("feed", g.Offer("a").Verb); Assert.True(Do(g, "a", "feed", "mimic1", "onion").Ok); Assert.Equal(1, GorgeItems.Count(g.Find("a").basket, "echoPod")); Assert.False(Do(g, "a", "feed", "mimic1", "onion").Ok); g.Events.Clear(); Run(g, 20f); Assert.DoesNotContain(g.Events, e => e.kind == "voice"); Assert.Equal(0f, g.Find("a").body.loss[Sense.Sound]);
        Stand(g, "a", "mimic2"); Run(g, GorgeGame.VoicePatience + 1f); Assert.Contains(g.Events, e => e.kind == "mimicked"); Assert.Equal(.2f, g.Find("a").body.loss[Sense.Sound], 3);
    }

    [Fact]
    public void Whoever_walks_in_your_steps_takes_the_dearest_thing_home()
    {
        var g = Fresh("a"); var p = g.Find("a"); p.body.At = new P3(-29f, -168f, 26f); p.body.even = p.body.y; GorgeItems.Add(p.basket, "fogPearl"); GorgeItems.Add(p.basket, "button"); var seq = 0; float Walk(float seconds, float mx) { Run(g, seconds, () => g.Input("a", new GorgeInput { seq = ++seq, mx = mx })); return p.body.x; }
        Walk(6f, 1f); Assert.True(g.State.other.on); Assert.Equal("a", g.State.other.of); Assert.True((g.State.other.at - p.body.At).Length > 2f); Run(g, 12f); Assert.Contains(g.Events, e => e.kind == "metTook" && e.key == "fogPearl"); Assert.False(g.State.other.on); Assert.Equal(0, GorgeItems.Count(p.basket, "fogPearl")); Assert.Equal(1, GorgeItems.Count(p.basket, "button"));
        Walk(5f, -1f); Assert.False(g.State.other.on); Stand(g, "a", "bed"); Do(g, "a", "sleep", "bed"); Assert.Equal(1, GorgeItems.Count(g.State.chest, "fogPearl")); Assert.True(g.State.Has("doubled"));
    }

    [Fact]
    public void Walking_on_keeps_a_distance()
    {
        var g = Fresh("a"); var p = g.Find("a"); p.body.At = new P3(-29f, -168f, 26f); var seq = 0; for (var turn = 0; turn < 6; turn++) { var way = turn % 2 == 0 ? 1f : -1f; Run(g, 5.5f, () => g.Input("a", new GorgeInput { seq = ++seq, mx = way, mz = turn < 3 ? .3f : -.3f })); } Assert.DoesNotContain(g.Events, e => e.kind == "metTook");
    }

    [Fact]
    public void Friends_at_the_bottom_have_to_want_the_same()
    {
        var g = Fresh("a", "b"); Stand(g, "a", "theRope"); Stand(g, "b", "theRope"); Assert.Equal("yes.waitChoice", Do(g, "a", "cut", "theRope").Key); Assert.Null(g.Ending); Assert.Equal("yes.waitChoice", Do(g, "b", "tug", "theRope").Key); Assert.Null(g.Ending);
        Assert.Equal("", Do(g, "b", "cut", "theRope").Key); Assert.Equal("cut", g.Ending); Assert.Equal(2, g.State.day); Assert.All(g.Here, p => Assert.True(p.body.y > -1f && p.body.loose)); Stand(g, "a", "theRope"); Assert.Equal("no.ended", Do(g, "a", "tug", "theRope").Key);
    }

    [Fact]
    public void The_lamp_comes_home_only_if_somebody_carries_it()
    {
        var g = Fresh("a"); Stand(g, "a", "find6_0"); Assert.True(Do(g, "a", "grab", "find6_0").Ok); g.State.clock = GorgeGame.Night; g.Step(); Assert.False(g.State.Has("lamp")); Assert.Contains(g.State.finds, f => f.item == GorgeGame.Lamp);
        Stand(g, "a", "find6_0"); Assert.True(Do(g, "a", "grab", "find6_0").Ok); Stand(g, "a", "bed"); g.Find("a").body.loss[Sense.Colour] = .8f; Do(g, "a", "sleep", "bed"); Assert.True(g.State.Has("lamp")); Assert.DoesNotContain(g.State.finds, f => f.item == GorgeGame.Lamp); Assert.Equal(0, GorgeItems.Count(g.Find("a").basket, GorgeGame.Lamp)); Assert.Equal(0f, g.Find("a").body.loss[Sense.Colour]);
    }

    [Fact]
    public void Every_line_of_the_deep_is_written()
    {
        foreach (var b in GorgeStory.Beats) Assert.True(GorgeText.Has((GorgeMap.Place.Spot(b.At).Kind == "phone" ? "call." : "note.") + b.Id), b.Id); foreach (var c in GorgeMap.Place.Cars.Where(c => c.Opened)) Assert.True(GorgeText.Has("yes.on." + c.Id) || GorgeText.Has("no.still." + c.Id), c.Id); for (var i = 0; i < GorgeGame.Lines; i++) Assert.True(GorgeText.Has("voice." + i)); foreach (var e in new[] { "cut", "tug", "lamp" }) Assert.True(GorgeText.Has("end." + e)); foreach (var i in GorgeItems.All) Assert.True(GorgeText.Has(i.Id), i.Id);
    }

    [Fact]
    public void An_older_farm_opens_with_the_deep_in_it()
    {
        var text = Server.Gorge.GorgeJson.One.Write(GorgeGame.Fresh(3)); var old = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject(); old.Remove("voices"); old.Remove("other"); var g = new GorgeGame(Server.Gorge.GorgeJson.One.Read<GorgeState>(old.ToJsonString())); Assert.Equal(3, g.State.voices.Count); Assert.NotNull(g.State.other.kept);
    }
}
