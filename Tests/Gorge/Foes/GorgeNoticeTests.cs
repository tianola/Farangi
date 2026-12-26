using StorybookFarm.Gorge;
using Xunit;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Who sees and hears whom, what hides somebody, and that foes take turns.</summary>
public class GorgeNoticeTests
{
    // A wide empty floor with one wall, far from the gorge. Its watcher works until it makes somebody out.
    private sealed class Watcher : GorgeFoe { public override string Kind => "watcher"; public override void Step(GorgeGame g, FoeState f) { if (f.act != "found" && Notice(g, f) is { } p) { f.of = p.key; Do(g, f, "found"); } } }
    private sealed class Hall : GorgeLevel, IGorgeFights
    {
        public sealed class Own : GorgeArena { public float Lamp = 1f; public Own() { Beat = new GorgePulse(1f); Together = 1; Warn = .5f; } public override float Light(GorgeGame g, P3 at) => Lamp; public override IEnumerable<GorgeFoe> Foes => new[] { new Watcher() }; }
        public readonly Own Mine = new(); public GorgeArena Arena => Mine; public override string Id => "hall"; public override int Layer => 1; public override bool Apart => true; public override IEnumerable<Realm> Realms => new[] { new Realm { Low = new P3(299f, -2f, -1f), High = new P3(341f, 9f, 41f) } };
        public override void Map(GorgePlace p) { p.Flat("hall", 300f, 0f, 340f, 40f, 0f); p.Solid(310f, 0f, 30f, 6f, .4f, 0f, "house", 4f); }
    }
    private static GorgeGame In(P3 at, float lamp = 1f) { var hall = new Hall(); hall.Mine.Lamp = lamp; var place = GorgeMap.Build(); place.Add(hall); var g = new GorgeGame(GorgeGame.Fresh(3), place); g.Join("a", "A"); Me(g).body.At = at; g.Step(); g.Events.Clear(); return g; }
    private static FoeState Watch(GorgeGame g, P3 at, float yaw = 0f) { var f = g.Rouse("watcher", at); f.yaw = yaw; return f; }
    private static float Found(GorgeGame g, FoeState f, GorgeInput input = default, float most = 20f) { for (var t = 0f; t < most; t += GorgeGame.Tick) { g.Input("a", input); g.Step(); if (f.act == "found") return t; } return most; }
    private static readonly P3 Middle = new(330f, 0f, 20f);

    [Fact]
    public void Near_light_and_movement_are_seen_first_and_nobody_sees_through_a_wall_or_behind()
    {
        var g = In(Middle); var p = Me(g); float S(P3 at, float yaw = 0f) { var f = Watch(g, at, yaw); var s = g.Seen(f, p); g.State.foes.Remove(f); return s; }
        Assert.True(S(Middle - new P3(0f, 0f, 4f)) > S(Middle - new P3(0f, 0f, 12f))); Assert.True(S(Middle - new P3(0f, 0f, 6f)) > 2f * S(Middle - new P3(0f, 0f, 6f), 180f)); Assert.Equal(0f, S(Middle - new P3(28f, 0f, 0f), 90f));
        p.body.At = new P3(310f, 0f, 34f); Assert.Equal(0f, S(new P3(310f, 0f, 26f))); p.body.At = new P3(320f, 0f, 34f); Assert.True(S(new P3(320f, 0f, 26f)) > .2f);
        var dark = In(Middle, 0f); var w = Watch(dark, Middle - new P3(0f, 0f, 6f)); var hidden = dark.Seen(w, Me(dark)); Me(dark).body.raised = true; Assert.True(dark.Seen(w, Me(dark)) > 3f * hidden);
    }

    [Fact]
    public void A_foe_with_work_of_its_own_needs_a_moment_and_forgets_again()
    {
        var g = In(Middle); var f = Watch(g, Middle - new P3(0f, 0f, 6f)); Assert.InRange(Found(g, f), .3f, 4f); Assert.Equal("a", f.of);
        g = In(Middle); f = Watch(g, Middle - new P3(0f, 0f, 14f)); for (var t = 0; t < 300 && f.sure < .4f; t++) g.Step(); Assert.NotEqual("found", f.act); Me(g).body.At = new P3(310f, 0f, 36f); f.at = new P3(310f, 0f, 24f); Run(g, 6f); Assert.NotEqual("found", f.act); Assert.Equal(0f, f.sure);
    }

    [Fact]
    public void Nobody_is_seen_while_they_hold_their_breath_and_the_first_blow_after_it_is_weak()
    {
        var g = In(Middle); var p = Me(g); Assert.True(g.HoldBreath(p)); Assert.False(g.HoldBreath(p)); var f = Watch(g, Middle - new P3(0f, 0f, 3f)); var held = 0f; while (g.Holding(p)) { g.Step(); held += GorgeGame.Tick; Assert.NotEqual("found", f.act); } Assert.InRange(held, 5f, 8f); Assert.True(p.body.breath < 8f); Assert.True(Found(g, f) < 4f);
        g = In(Middle); p = Me(g); g.HoldBreath(p); f = g.Rouse(GorgeGame.Horn, Middle + new P3(0f, 0f, 1.3f), null, 20); void Hit() { while (MathF.Abs(g.PulseOf(p).Off(g.Now + GorgeGame.Tick)) > .03f) g.Step(); f.at = p.body.At + new P3(0f, 0f, 1.3f); f.act = "come"; g.Events.Clear(); g.Input("a", new GorgeInput { strike = true }); g.Step(); }
        Hit(); Assert.False(g.Holding(p)); Assert.Contains(g.Events, e => e.kind == "weak"); Assert.Equal(19, f.life); Run(g, .5f); Hit(); Assert.Contains(g.Events, e => e.kind == "strong");
    }

    [Fact]
    public void Nobody_attacks_a_paper_face_until_it_runs_or_strikes()
    {
        var g = In(Middle); var p = Me(g); Assert.True(g.WearFace(p)); for (var i = 0; i < 4; i++) g.Rouse(GorgeGame.Thief, Middle + new P3(2f + i, 0f, 0f)); for (var t = 0; t < 30 * 5; t++) { g.Input("a", new GorgeInput { mx = t % 60 < 30 ? 1f : -1f }); g.Step(); Assert.DoesNotContain(g.State.foes, f => f.act == "wind"); } Assert.True(g.Masked(p)); Assert.All(p.body.loss, l => Assert.Equal(0f, l));
        Run(g, 1f, new GorgeInput { mx = 1f, run = true }); Assert.False(g.Masked(p)); Assert.Contains(g.Events, e => e.kind == "torn"); g.State.foes.Clear(); Run(g, 2f); g.WearFace(p); Run(g, .1f, new GorgeInput { strike = true }); Assert.False(g.Masked(p));
    }

    [Fact]
    public void A_blow_is_heard_and_a_good_one_on_something_hard_further_away()
    {
        var g = In(Middle); var far = Watch(g, Middle - new P3(0f, 0f, 16f), 180f); var near = Watch(g, Middle - new P3(0f, 0f, 5f), 180f); g.Input("a", new GorgeInput { strike = true, yaw = 90f }); g.Step(); Assert.True(near.sure > 0f); Assert.Equal(0f, far.sure); Assert.True((near.heard - Middle).Length < .5f);
        g.Sounds(Middle, 1f, Me(g)); Assert.True(far.sure > .3f); g.Join("b", "B"); Me(g, "b").body.At = g.Place.Spot("phone3").At; var other = g.Rouse("watcher", g.Place.Spot("phone3").At); g.Sounds(Middle, 1.5f); Assert.Equal(0f, other.sure);
    }

    [Fact]
    public void A_gatherer_sent_after_nobody_works_hears_a_whistle_and_forgets_again()
    {
        var g = In(Middle); var p = Me(g); p.body.At = new P3(310f, 0f, 36f); var f = g.Rouse(GorgeGame.Thief, new P3(310f, 0f, 24f)); Run(g, 12f); Assert.Equal("work", f.act); Assert.Null(f.of); Assert.True(P3.Flat(f.at, new P3(310f, 0f, 24f)) < 4f); // a wall stands between
        g.Events.Clear(); Assert.True(Do(g, "whistle").Ok); Run(g, .2f); Assert.Equal("listen", f.act); Assert.True((f.heard - p.body.At).Length < .1f); Assert.Contains(g.Events, e => e.kind == "listens"); p.safe = 60f; Run(g, 8f); Assert.Equal("work", f.act); Assert.Null(f.of);
    }

    [Fact]
    public void A_whistle_ends_a_held_breath_and_whoever_breaks_off_is_looked_for_where_they_were()
    {
        var g = In(Middle); var p = Me(g); Assert.True(g.HoldBreath(p)); Assert.True(Do(g, "whistle").Ok); Run(g, .1f); Assert.False(g.Holding(p));
        g = In(Middle); p = Me(g); var f = g.Rouse(GorgeGame.Thief, Middle - new P3(0f, 0f, 9f)); f.yaw = 0f; for (var t = 0; t < 300 && f.of == null; t++) g.Step(); Assert.Equal("a", f.of); Assert.True(g.HoldBreath(p)); Run(g, .2f); Assert.Equal("listen", f.act); var was = p.body.At; Run(g, 4f, new GorgeInput { mx = 1f }); Assert.True(g.Holding(p)); Assert.True(P3.Flat(f.at, was) < 6f); Assert.NotEqual("wind", f.act);
    }

    [Theory, InlineData(1.6f, true), InlineData(.25f, false)]
    public void A_hull_that_runs_into_the_jetty_makes_a_gatherer_listen_and_a_soft_one_does_not(float pace, bool heard)
    {
        var g = Alone(); var car = g.Place.Car("boat1"); var stop = car.Stops[0]; Me(g).body.At = stop; Me(g).safe = 60f; Run(g, .1f); g.State.foes.Clear(); var f = g.Rouse(GorgeGame.Thief, stop); Run(g, .2f); Assert.Equal("work", f.act); Assert.True(g.HoldBreath(Me(g)));
        var ride = g.RideOf("boat1"); var dock = GorgeRides.Dock(car, 0); var far = P3.Flat(stop, dock); var push = new P3((stop.x - dock.x) / far * pace, 0f, (stop.z - dock.z) / far * pace); ride.dock = -1; ride.boat.at = dock; g.Events.Clear(); float loud = 0f; for (var t = 0; t < 90 && loud == 0f; t++) { ride.boat.velocity = push; g.Step(); foreach (var e in g.Events) if (e.kind == "hull") loud = e.loud; }
        Assert.Equal(heard, loud > 0f); Run(g, .1f); Assert.Equal(heard ? "listen" : "work", f.act);
    }

    [Fact]
    public void A_foe_finds_its_way_around_a_long_wall()
    {
        var g = In(Middle); var p = Me(g); foreach (var x in new[] { 302f, 310f, 317f }) { p.body.At = new P3(x, 0f, 32f); g.State.foes.Clear(); var f = g.Rouse(GorgeGame.Thief, new P3(x, 0f, 28f), "a", 99); var t = 0; for (; t < 30 * 12 && f.act != "wind"; t++) { p.body.breath = 100f; g.Step(); } Assert.Equal("wind", f.act); }
    }

    [Theory, InlineData(1), InlineData(2)]
    public void Foes_take_turns_and_everybody_gets_one(int players)
    {
        var g = In(Middle); if (players > 1) { g.Join("b", "B"); Me(g, "b").body.At = Middle + new P3(8f, 0f, 0f); } var p = Me(g); var foes = Enumerable.Range(0, 4).Select(i => g.Rouse(GorgeGame.Thief, Middle + new P3(MathF.Sin(i * 1.57f) * 4f, 0f, MathF.Cos(i * 1.57f) * 4f), "a", 99)).ToArray(); var went = new HashSet<int>(); var together = 0;
        for (var t = 0; t < 30 * 40; t++) { foreach (var q in g.State.players) { q.body.breath = 100f; q.body.loss = new float[Sense.Count]; q.safe = 0f; q.body.mode = Mode.Walk; q.body.At = q.key == "a" ? Middle : Middle + new P3(8f, 0f, 0f); } foreach (var f in foes) if (f.act == "flee") { f.act = "come"; f.has = null; } g.Step(); var now = foes.Count(f => f.act == "wind" && f.aim == "a"); together = Math.Max(together, now); foreach (var f in foes) if (f.act == "wind" && f.aim == "a") went.Add(f.id); }
        Assert.Equal(players, g.AtOnce("hall")); Assert.InRange(together, 1, players); Assert.True(went.Count >= (players == 1 ? 4 : 2), went.Count.ToString());
    }
}
