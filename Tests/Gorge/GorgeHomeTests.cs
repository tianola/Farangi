using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;

namespace StorybookFarm.Tests.Gorge;

[Collection(GorgeHeavy.Name)]
public class GorgeHomeTests(ITestOutputHelper output)
{
    private static GorgeGame Fresh(params string[] names) { var g = new GorgeGame(GorgeGame.Fresh(11)); foreach (var n in names) Assert.True(g.Join(n, n).Ok); return g; }
    private static void Stand(GorgeGame g, string who, string spot) => g.Find(who).body.At = g.Place.Spot(spot).At;
    private static GorgeReply Do(GorgeGame g, string who, string verb, string? target = null, string? item = null) => g.Do(who, new GorgeAct { verb = verb, target = target, item = item });
    private static void Night(GorgeGame g) { foreach (var p in g.Here.ToArray()) { Stand(g, p.key, "bed"); Assert.True(Do(g, p.key, "sleep", "bed").Ok); } Assert.All(g.Here, p => Assert.Equal(Mode.Walk, p.body.mode)); }
    private static void Built(GorgeGame g, string who, string work) { Stand(g, who, "bench"); var w = GorgeGame.Works.First(x => x.Id == work); g.State.coins += w.Cost; if (w.Needs != null) GorgeItems.Add(g.State.chest, w.Needs); var before = g.State.coins; Assert.True(Do(g, who, "build", "bench", work).Ok); Assert.Equal(before - w.Cost, g.State.coins); }

    [Fact]
    public void A_work_costs_its_price_and_its_find_and_is_built_once()
    {
        var g = Fresh("a"); Assert.Equal("no.far", Do(g, "a", "build", "bench", "coat").Key); Stand(g, "a", "bench"); Assert.Equal("bench", g.Offer("a").Verb); g.State.coins = 999; Assert.Equal("no.needs", Do(g, "a", "build", "bench", "coat").Key); Assert.Equal("no.what", Do(g, "a", "build", "bench", "castle").Key);
        GorgeItems.Add(g.State.chest, "featherLeaf"); g.State.coins = 10; Assert.Equal("no.coins", Do(g, "a", "build", "bench", "coat").Key); Assert.Equal(1, GorgeItems.Count(g.State.chest, "featherLeaf")); g.State.coins = 240; Assert.True(Do(g, "a", "build", "bench", "coat").Ok);
        Assert.Equal(0, g.State.coins); Assert.Equal(0, GorgeItems.Count(g.State.chest, "featherLeaf")); Assert.Equal("no.built", Do(g, "a", "build", "bench", "coat").Key); Assert.True(g.Find("a").body.coat); Assert.True(g.Join("b", "b").Ok); Assert.True(g.Find("b").body.coat);
    }

    [Fact]
    public void Every_work_does_what_it_says()
    {
        var g = Fresh("a"); var a = g.Find("a"); foreach (var w in GorgeGame.Works) { foreach (var key in new[] { "home.", "why.", "yes.home." }) Assert.True(GorgeText.Has(key + w.Id), key + w.Id); if (w.Needs != null) Assert.Equal("find", GorgeItems.Of(w.Needs).Kind); }
        var risk = g.Risk("hoist3"); Built(g, "a", "window"); Assert.Equal(risk / 2f, g.Risk("hoist3"), 3);
        a.basket.Clear(); GorgeItems.Add(a.basket, "onion", GorgeItems.Room); Assert.False(g.Fits(a.basket, "onion")); Built(g, "a", "frame"); Assert.True(g.Fits(a.basket, "onion", GorgeGame.Frame)); Assert.False(g.Fits(a.basket, "onion", GorgeGame.Frame + 1)); a.basket.Clear();
        a.body.loss[Sense.Colour] = .8f; Night(g); Assert.Equal(.4f, a.body.loss[Sense.Colour], 3); Built(g, "a", "quilt"); a.body.loss[Sense.Colour] = .8f; Night(g); Assert.Equal(.2f, a.body.loss[Sense.Colour], 3);
        Built(g, "a", "pot"); Built(g, "a", "barrel"); Night(g); Assert.Equal(1, GorgeItems.Count(g.State.chest, GorgeItems.Coffee)); Night(g); Assert.Equal(1, GorgeItems.Count(g.State.chest, GorgeItems.Coffee)); Assert.True(g.State.beds.Count(b => b.wet) >= GorgeGame.Barrels);
        var bare = new Body { y = -50f }; var worn = new Body { y = -50f, coat = true }; for (var i = 0; i < 100; i++) { GorgeToll.Step(bare, -50f, .1f, false, GorgeGame.Tick); GorgeToll.Step(worn, -50f, .1f, false, GorgeGame.Tick); } Assert.Equal(GorgeToll.Coat, worn.loss[Sense.Colour] / bare.loss[Sense.Colour], 2);
    }

    private static GorgeGame WithBox(out PlayerState a) { var g = Fresh("a"); Assert.Null(g.State.hunt.to); Stand(g, "a", "fixer"); Assert.NotEqual("job", g.Offer("a")?.Verb); Night(g); a = g.Find("a"); Stand(g, "a", "fixer"); Assert.Equal("job", g.Offer("a").Verb); Assert.Equal("yes.job", Do(g, "a", "job", "fixer").Key); Assert.Equal(1, GorgeItems.Count(a.basket, GorgeItems.Box)); return g; }

    [Fact]
    public void The_box_pays_like_an_instalment_and_comes_once_a_day()
    {
        var g = WithBox(out var a); Assert.Equal("no.job", Do(g, "a", "job", "fixer").Key); Stand(g, "a", "chest"); Assert.Equal("no.parcel", Do(g, "a", "put", "chest", GorgeItems.Box).Key); var pay = g.State.hunt.pay; Assert.InRange(pay, 75, 150); var coins = g.State.coins; var to = g.State.hunt.to;
        var wrong = g.Place.Kind("house").First(h => h.Id != to).Id; Stand(g, "a", wrong); Assert.Equal("no.address", Do(g, "a", "deliver", wrong).Key); Stand(g, "a", to); Assert.Equal("deliver", g.Offer("a").Verb); Assert.Equal("yes.box", Do(g, "a", "deliver", to).Key); Assert.Equal(coins + pay, g.State.coins); Assert.Empty(a.basket); Stand(g, "a", "fixer"); Assert.Equal("no.job", Do(g, "a", "job", "fixer").Key); Night(g); Assert.NotNull(g.State.hunt.to);
    }

    [Fact]
    public void He_walks_only_while_nobody_looks()
    {
        var g = WithBox(out var a); var h = g.State.hunt; var seq = 0; void Wait(float seconds, float yaw, float mx = 0f) { for (var t = 0; t < seconds / GorgeGame.Tick; t++) { g.Input("a", new GorgeInput { seq = ++seq, yaw = yaw, mx = mx }); g.Step(); } }
        a.body.At = new P3(-5f, -34f, 4f); Wait(GorgeGame.HuntLead + 5f, -90f); Assert.False(h.on); for (var t = 0; t < 300 && !h.on; t++) Wait(GorgeGame.Tick, -90f, -1f); Assert.True(h.on); Assert.Contains(g.Events, e => e.kind == "hunted"); Assert.True((h.at - a.body.At).Length >= GorgeGame.HuntFar - .2f);
        void Faces() { var to = a.body.At - h.at; var turn = MathF.Atan2(to.x, to.z) * 180f / MathF.PI - h.yaw; Assert.True(MathF.Cos(turn * MathF.PI / 180f) > .99f, $"turned {turn} away"); } Faces();
        Wait(1f, -90f); Faces(); var stood = h.at; Wait(3f, 90f); Assert.Equal(stood.x, h.at.x, 3); Assert.Equal(GorgeItems.Box, a.basket[0].id); g.State.coins = 100; Wait(5f, -90f); Assert.Contains(g.Events, e => e.kind == "caught"); Assert.Equal(100 - GorgeGame.Fine, g.State.coins); Assert.Empty(a.basket); Assert.False(h.on); Assert.Null(h.by); Assert.Equal("no.address", Do2(g, "houseA"));
    }
    private static string Do2(GorgeGame g, string house) { Stand(g, "a", house); return Do(g, "a", "deliver", house).Key; }

    [Fact]
    public void A_friend_who_looks_holds_him()
    {
        var g = WithBox(out var a); Assert.True(g.Join("b", "b").Ok); var h = g.State.hunt; a.body.At = new P3(-5f, -34f, 4f); g.Find("b").body.At = new P3(-14f, -34f, 4f); var seq = 0; void Wait(float seconds, float b, float mx = 0f) { for (var t = 0; t < seconds / GorgeGame.Tick; t++) { g.Input("a", new GorgeInput { seq = ++seq, yaw = -90f, mx = mx }); g.Input("b", new GorgeInput { seq = seq, yaw = b }); g.Step(); } }
        Wait(GorgeGame.HuntLead + 1f, -90f); for (var t = 0; t < 300 && !h.on; t++) Wait(GorgeGame.Tick, -90f, -1f); Assert.True(h.on); var stood = h.at.x; Wait(4f, 90f); Assert.Equal(stood, h.at.x, 3); Wait(5f, -90f); Assert.Contains(g.Events, e => e.kind == "caught");
    }

    [Fact]
    public void After_a_ride_he_comes_late()
    {
        var g = WithBox(out var a); var h = g.State.hunt; var seq = 0; void Wait(float seconds, float mx = 0f) { for (var t = 0; t < seconds / GorgeGame.Tick; t++) { g.Input("a", new GorgeInput { seq = ++seq, yaw = -90f, mx = mx }); g.Step(); } }
        a.body.At = new P3(-5f, -34f, 4f); Wait(GorgeGame.HuntLead + 1f); for (var t = 0; t < 300 && !h.on; t++) Wait(GorgeGame.Tick, -1f); Assert.True(h.on); a.body.At = g.Place.Spot("bench").At; Wait(.5f); Wait(8f); Assert.False(h.on); Assert.Equal("a", h.by); Wait(GorgeGame.HuntLate + 3f); Assert.False(h.on); Assert.Single(a.basket);
    }

    [Fact]
    public void The_box_does_not_outlive_the_day_or_its_carrier()
    {
        var g = WithBox(out var a); Night(g); Assert.Empty(a.basket); Assert.Contains(g.Events, e => e.kind == "boxGone"); Assert.Null(g.State.hunt.by); Stand(g, "a", "fixer"); Assert.True(Do(g, "a", "job", "fixer").Ok); g.Leave("a"); Assert.Null(g.State.hunt.by); Assert.Equal(0, GorgeItems.Count(a.basket, GorgeItems.Box));
    }

    [Fact]
    public void An_older_farm_opens_without_a_box()
    {
        var old = System.Text.Json.Nodes.JsonNode.Parse(Server.Gorge.GorgeJson.One.Write(GorgeGame.Fresh(3)))!.AsObject(); old.Remove("hunt"); var g = new GorgeGame(Server.Gorge.GorgeJson.One.Read<GorgeState>(old.ToJsonString())); Assert.Null(g.State.hunt.to); Assert.True(g.Join("a", "a").Ok); Night(g); Assert.NotNull(g.State.hunt.to);
    }

    [Theory, InlineData(5u), InlineData(23u), InlineData(71u)]
    public void Somebody_who_runs_brings_the_box_there(uint seed)
    {
        var g = new GorgeGame(GorgeGame.Fresh(seed)); Assert.True(g.Join("a", "a").Ok); var bot = new GorgeBot(g, "a") { Style = GorgeBot.Runner }; var caught = 0; for (var day = 1; day <= 6; day++) { foreach (var i in bot.Day()) { g.Input("a", i); g.Step(); caught += g.Events.Count(e => e.kind == "caught"); g.Events.Clear(); } output.WriteLine($"seed {seed} day {day}: {g.State.coins} coins, debt {g.State.debt.left}, boxes {bot.Boxes}, built {string.Join(" ", GorgeGame.Works.Where(w => g.Built(w.Id)).Select(w => w.Id))}"); }
        output.WriteLine(caught + " caught; " + string.Join("; ", bot.Trouble)); Assert.Empty(bot.Trouble); Assert.Equal(5, bot.Boxes); Assert.Contains(GorgeGame.Works, w => g.Built(w.Id));
    }
}
