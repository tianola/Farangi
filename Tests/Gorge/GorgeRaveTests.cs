using StorybookFarm.Gorge;
using StorybookFarm.Server.Gorge;
using Xunit;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>The hole in the rock: who can get there, what it gives and takes, and whether its fights are fair.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeRaveTests
{
    private static readonly P3 Floor = new(-14f, -72f, 86f);
    private static GorgeGame There(uint seed = 7, bool calm = true) { var g = Alone(seed); Me(g).body.At = Floor; Run(g, .1f); if (calm) g.State.foes.Clear(); g.Events.Clear(); return g; }
    private static FoeState Foe(GorgeGame g, string kind, P3 at, int life = 4) { var f = new FoeState { id = 3, kind = kind, at = at, to = at, of = "a", life = life }; g.State.foes.Add(f); return f; }
    private static void ToBeat(GorgeGame g, float off = 0f) { for (var i = 0; i < 60 && MathF.Abs(GorgeGame.Off(g.Now + GorgeGame.Tick, GorgeGame.PartyBeat) - off) > .018f; i++) g.Step(); }
    private static void Hit(GorgeGame g, float yaw) { g.Input("a", new GorgeInput { strike = true, yaw = yaw }); g.Step(); }

    [Fact]
    public void One_walks_in_and_out_and_the_heart_waits_behind_a_closed_door()
    {
        var bed = GorgeMap.Place.Spot("bed").At; var shut = new GorgeRoute(GorgeMap.Place, _ => 0); var all = shut.All(bed); bool Reached(P3 at) => all.Any(p => (p - at).Length < 1.2f); Assert.True(Reached(GorgeMap.Place.Spot("desk").At)); Assert.False(Reached(GorgeMap.Place.Spot("heart").At));
        foreach (var at in GorgeMap.Crowd.Append(GorgeMap.Giant).Concat(GorgeMap.Place.Kind("shade").Select(s => s.At))) { Assert.True(new GorgeGround(GorgeMap.Place).Stand(at.x, at.y, at.z, out _), at.ToString()); Assert.True(Reached(at), at.ToString()); Assert.True(GorgeMap.Party(at)); }
        var stairs = new GorgeRoute(GorgeMap.Place, _ => 0, c => c != "car5"); foreach (var (from, to) in new[] { (Floor, new P3(-9f, -72f, 54.4f)), (new P3(-9f, -72f, 54.4f), new P3(4f, -66f, 54f)), (new P3(4f, -66f, 54f), new P3(6.5f, -66f, 50f)), (new P3(6.5f, -66f, 50f), new P3(6.5f, -64f, 44.8f)), (new P3(6.5f, -64f, 44.8f), bed) }) Assert.True(stairs.Find(from, to) != null, $"{from} to {to}");
        Assert.NotNull(stairs.Find(Floor, bed)); foreach (var d in GorgeMap.Place.Decks.Where(d => !GorgeMap.Party(d.World(0f, 0f)))) Assert.False(GorgeMap.Party(d.World(0f, 0f)), d.Id);
    }

    [Fact]
    public void Nobody_flies_through_the_rock()
    {
        var g = There(); g.State.Flag("met.tailor"); var dice = new Random(4); var landed = 0; var inside = 0; foreach (var d in g.Place.Decks.Where(d => d.Y < -50f && d.Y > -80f && d.Z > 36f)) for (var n = 0; n < 60; n++)
        {
            var b = Me(g).body; var at = d.World(((float)dice.NextDouble() * 2f - 1f) * d.HalfX, ((float)dice.NextDouble() * 2f - 1f) * d.HalfZ); if (d.Shift != null || !g.Ground.Stand(at.x, at.y, at.z, out _)) continue; GorgeAir.Rest(b); b.At = at; b.breath = 100f; var a = dice.NextDouble() * 6.283; g.State.foes.Clear(); g.Input("a", new GorgeInput { jump = true, mx = (float)Math.Sin(a), mz = (float)Math.Cos(a), run = true }); g.Step();
            for (var t = 0; t < 30 * 90 && (b.mode == Mode.Air || b.mode == Mode.Hang); t++) { g.State.foes.Clear(); g.Input("a", new GorgeInput { mx = (float)Math.Sin(a), mz = (float)Math.Cos(a), run = true, jump = t == 8 }); var w = b.At; g.Step(); Assert.True(g.Ground.Air(b.x, b.y, b.z) || g.Ground.Stand(b.x, b.y, b.z, out _) || g.Ground.Stand(b.x, at.y, b.z, out _) || GorgeMap.Party(b.At) && b.z < 53f, $"{b.At} from {at} exact {b.x:R} {b.y:R} {b.z:R} v {b.vx} {b.rise} {b.vz} was {w} leap {b.leap.x:R} {b.leap.y:R} {b.leap.z:R}"); }
            Assert.Equal(Mode.Walk, b.mode); Assert.True(g.Ground.Stand(b.x, b.y, b.z, out _)); landed++; if (GorgeMap.Party(b.At)) inside++;
        }
        Assert.True(landed > 300 && inside > 100 && inside < landed, landed + " " + inside);
    }

    [Fact]
    public void A_blow_on_the_beat_is_worth_twice_and_gives_breath()
    {
        var g = There(); var b = Me(g).body; var f = Foe(g, GorgeGame.Horn, Floor + new P3(0f, 0f, 1.4f), 20); ToBeat(g); b.breath = 50f; Hit(g, 0f); Assert.Contains(g.Events, e => e.kind == "strong"); Assert.Equal(18, f.life); Assert.Equal(1, b.flow); Assert.True(b.breath > 53f);
        Run(g, .5f); f.at = b.At + new P3(0f, 0f, 1.4f); f.act = "come"; ToBeat(g, .25f); b.breath = 50f; var life = f.life; Hit(g, 0f); Assert.Contains(g.Events, e => e.kind == "weak"); Assert.Equal(life - 1, f.life); Assert.Equal(0, b.flow); Assert.True(b.breath < 50f); Run(g, .5f); f.at = b.At + new P3(0f, 0f, 1.4f); life = f.life; ToBeat(g); Hit(g, 180f); Assert.Equal(life, f.life);
        // A guest whose blow arrives late is judged by the moment of the press.
        f.at = b.At + new P3(0f, 0f, 1.4f); Run(g, .4f); ToBeat(g); g.Step(); var pressed = g.State.clock; for (var i = 0; i < 6; i++) g.Step(); f.at = b.At + new P3(0f, 0f, 1.4f); g.Events.Clear(); g.Input("a", new GorgeInput { strike = true, at = pressed }); g.Step(); Assert.Contains(g.Events, e => e.kind == "strong");
    }

    [Fact]
    public void A_thief_takes_a_sense_and_a_blow_brings_it_back()
    {
        var g = There(); var p = Me(g); var f = Foe(g, GorgeGame.Thief, Floor + new P3(0f, 0f, 3f)); for (var t = 0; t < 200 && f.act != "flee"; t++) g.Step(); Assert.Equal("flee", f.act); var sense = int.Parse(f.has); Assert.Equal(.3f, p.body.loss[sense], 2); Assert.Contains(g.Events, e => e.kind == "robbed" && GorgeText.Has(e.key));
        Run(g, 1f); f.at = p.body.At + new P3(0f, 0f, 1f); f.life = 1; ToBeat(g); f.at = p.body.At + new P3(0f, 0f, 1f); Hit(g, 0f); Assert.InRange(p.body.loss[sense], 0f, .01f); Assert.Contains(g.Events, e => e.kind == "backAgain"); g.Step(); Assert.DoesNotContain(f, g.State.foes);
    }

    [Fact]
    public void The_lamp_lifted_in_time_makes_it_stumble_and_a_leap_makes_it_miss()
    {
        var g = There(); var p = Me(g); var f = Foe(g, GorgeGame.Thief, Floor + new P3(0f, 0f, 1.6f)); for (var t = 0; t < 200 && f.act != "miss"; t++) { g.Input("a", new GorgeInput { yaw = 0f, raise = f.act == "wind" && f.time > .3f }); g.Step(); } Assert.Equal("miss", f.act); Assert.Contains(g.Events, e => e.kind == "parry"); Assert.All(p.body.loss, l => Assert.Equal(0f, l)); Assert.Equal(2, p.body.flow);
        g.State.foes.Clear(); f = Foe(g, GorgeGame.Thief, p.body.At + new P3(0f, 0f, 1.6f)); g.Events.Clear(); for (var t = 0; t < 200 && f.act != "miss" && f.act != "flee"; t++) { g.Input("a", new GorgeInput { yaw = 0f, jump = p.body.mode == Mode.Walk && f.act == "wind" && f.time > .3f && GorgeGame.Off(g.Now, GorgeGame.PartyBeat) is > -.3f and < 0f }); g.Step(); } Assert.Equal("miss", f.act); Assert.All(p.body.loss.Skip(1), l => Assert.Equal(0f, l));
    }

    [Fact]
    public void Whoever_falls_wakes_in_the_crowd_and_has_to_find_their_own_face()
    {
        var g = There(); var p = Me(g); GorgeItems.Add(p.basket, "doorknob"); GorgeItems.Add(p.basket, "onion"); p.body.breath = 1f; Foe(g, GorgeGame.Thief, Floor + new P3(0f, 0f, 1.6f)); for (var t = 0; t < 300 && !p.twin; t++) { p.body.breath = MathF.Min(p.body.breath, 5f); g.Step(); }
        Assert.True(p.twin); Assert.Contains(GorgeMap.Crowd, c => (c - p.body.At).Length < .5f); Assert.Equal(0, GorgeItems.Count(p.basket, "doorknob")); Assert.Equal(1, GorgeItems.Count(p.basket, "onion")); Assert.Equal(1, GorgeItems.Count(p.kept, "doorknob")); Run(g, 15f); Assert.True(p.body.loss[Sense.Names] >= .9f); var twin = Assert.Single(g.State.foes, f => f.kind == GorgeGame.Twin); Assert.Equal("dance", twin.act);
        var was = g.State.coins; g.State.beds[0].crop = "onion"; g.State.rain = false; Stand(g, "bed"); Do(g, "sleep", "bed"); Assert.Equal(1, g.State.beds[0].days); Assert.Equal(Math.Max(0, was - 20), g.State.coins); Assert.True(p.twin); // it works at night, and wants its wages
        Assert.Equal("town", g.TwinLevel(p)); p.body.mode = Mode.Walk; Stand(g, "phone1"); p.safe = 0f; Run(g, .1f); twin = g.State.foes.Single(f => f.kind == GorgeGame.Twin); var fight = new GorgeFighter(g, "a"); for (var t = 0; t < 30 * 90 && twin.act != GorgeGame.Kneels; t++) { g.Input("a", fight.Next()); g.Step(); g.State.foes.RemoveAll(f => f.kind != GorgeGame.Twin); if (p.body.breath < 20f) p.body.breath = 60f; twin = g.State.foes.FirstOrDefault(f => f.kind == GorgeGame.Twin) ?? twin; } Assert.Equal(GorgeGame.Kneels, twin.act); g.TakeFace(); Assert.False(p.twin); Assert.Equal(1, GorgeItems.Count(p.basket, "doorknob")); Assert.True(p.body.loss[Sense.Names] < .3f);
    }

    [Fact]
    public void Silence_brings_the_crew_and_a_minute_of_it_opens_the_rock()
    {
        var g = There(); Stand(g, "desk"); Assert.True(Do(g, "mix", "desk", "hush").Ok); Assert.Equal("hush", g.MixNow); Me(g).body.At = new P3(-44f, -72f, 60f); for (var t = 0; t < 30 * 60 && g.State.rave.hush > 0f; t++) g.Step(); Assert.Equal(0f, g.State.rave.hush); Assert.False(g.Heard); Assert.Contains(g.Events, e => e.kind == "pressed");
        g = There(); Stand(g, "desk"); Do(g, "mix", "desk", "hush"); var most = 0; for (var t = 0; t < 30 * 66 && !g.Heard; t++) { g.Step(); most = Math.Max(most, g.State.foes.Count); g.State.foes.RemoveAll(f => (f.at - Me(g).body.At).Length < 6f); } Assert.True(g.Heard); Assert.True(most >= 2); Assert.NotNull(new GorgeRoute(g.Place, id => id == GorgeMap.Gate ? 1 : 0).Find(Floor, g.Place.Spot("heart").At)); Me(g).body.At = new P3(-14f, -72f, 107f); Run(g, 6f, new GorgeInput { mz = 1f }); Assert.True(Me(g).body.z > 114f);
    }

    [Fact]
    public void Somebody_who_keeps_the_beat_can_hold_the_desk_and_somebody_who_does_not_cannot()
    {
        int Held(float sloppy) { var won = 0; for (uint seed = 1; seed <= 8; seed++) { var g = There(seed); Stand(g, "desk"); Do(g, "mix", "desk", "hush"); var fight = new GorgeFighter(g, "a", sloppy, (int)seed); for (var t = 0; t < 30 * 70 && g.State.rave.hush > 0f; t++) { g.Input("a", fight.Next(g.Place.Spot("desk").At)); g.Step(); } if (g.Heard) won++; } return won; }
        int good = Held(.05f), poor = Held(.6f); Console.WriteLine($"the desk held: on the beat {good} of 8, anyhow {poor} of 8"); Assert.InRange(good, 3, 7); Assert.True(poor < good); // blows alone are the hard way since nobody pushes the sliders down again: GorgeSilenceTests leads the hands away instead
    }

    [Fact]
    public void The_giant_can_be_beaten_once_and_only_while_his_fist_is_stuck()
    {
        var times = new List<float>(); var falls = 0; for (uint seed = 1; seed <= 6; seed++)
        {
            var g = There(seed); Stand(g, "gong"); Assert.True(Do(g, "gong", "gong").Ok); Assert.Equal("no.giantUp", Do(g, "gong", "gong").Key); var giant = g.State.foes.Single(f => f.kind == GorgeGame.Giant); var fight = new GorgeFighter(g, "a", .05f, (int)seed); var t = 0; for (; t < 30 * 300 && !g.State.Has("giant"); t++) { g.Input("a", fight.Next()); var life = giant.life; var act = giant.act; g.Step(); if (giant.life < life) Assert.True(act is "stuck" or "dizzy"); }
            falls += g.Events.Count(e => e.kind == "fell"); Assert.True(g.State.Has("giant"), "seed " + seed); times.Add(t * GorgeGame.Tick); Assert.Equal(1, GorgeItems.Count(Me(g).basket, "cog") + GorgeItems.Count(g.State.chest, "cog")); Stand(g, "gong"); Assert.Equal("no.giantDone", Do(g, "gong", "gong").Key);
        }
        Console.WriteLine("the giant fell after " + string.Join(" ", times.Select(t => t.ToString("0"))) + $" seconds, {falls} falls"); Assert.InRange(times.Average(), 30f, 200f);
    }

    [Fact]
    public void Nothing_is_ever_forced_on_anybody_and_everything_has_its_price()
    {
        var g = There(); var p = Me(g); Stand(g, "milkman"); Assert.Equal("no.milkFood", Do(g, "swap", "milkman", GorgeGame.Moon).Key); Run(g, 5f); Assert.Null(p.high); GorgeItems.Add(p.basket, "tomato", 4); foreach (var d in GorgeGame.Doses) Assert.True(Do(g, "swap", "milkman", d).Ok); Assert.Equal(1, GorgeItems.Count(p.basket, "tomato"));
        p.body.At = new P3(14f, -72f, 60f); foreach (var (dose, sense) in new[] { (GorgeGame.Moon, Sense.Colour), (GorgeGame.Stone, Sense.Breath), (GorgeGame.Backwards, Sense.Names) }) { GorgeItems.Add(p.basket, dose); Assert.True(Do(g, "dose", null, dose).Ok); Assert.Equal(dose, p.high); for (var i = 0; i < p.body.loss.Length; i++) p.body.loss[i] = 0f; var before = p.body.loss[sense]; for (var t = 0; t < 30 * 160 && p.high != null; t++) { p.safe = 5f; g.Step(); } Assert.Null(p.high); Assert.True(p.body.loss[sense] >= before + .39f, dose); Assert.True(p.after); }
        Assert.Contains(g.Events, e => e.kind == "episode"); Do(g, "dose", null, GorgeGame.Moon); Assert.Equal("yes.tooMuch", Do(g, "dose", null, GorgeGame.Stone).Key); Assert.Null(p.high); foreach (var e in g.Events.Where(e => e.kind == "episode")) Assert.Contains(e.key, GorgeGame.Episodes);
    }

    [Fact]
    public void Dancing_warms_and_forgets_and_the_wall_deafens_whoever_has_no_wax()
    {
        var g = There(); var p = Me(g); p.body.At = new P3(-14f, -72f, 80f); Assert.True(Do(g, "dance").Ok); for (var t = 0; t < 900; t++) { p.safe = 9f; g.Step(); } Assert.True(p.body.warm > 100f); Assert.InRange(p.body.loss[Sense.Names], .03f, .08f); Assert.Equal(0f, p.body.loss[Sense.Sound]); Run(g, .2f, new GorgeInput { mz = 1f }); Assert.Equal(0, p.body.pose);
        void Near(bool wax) { p.body.At = new P3(-14f, -72f, 97f); p.body.loss[Sense.Sound] = 0f; p.basket.Clear(); if (wax) GorgeItems.Add(p.basket, GorgeGame.Wax); for (var t = 0; t < 600; t++) { p.safe = 9f; g.Step(); } } Near(false); Assert.InRange(p.body.loss[Sense.Sound], .1f, .15f); Near(true); Assert.Equal(0f, p.body.loss[Sense.Sound]);
        GorgeItems.Add(p.basket, "tomato"); Stand(g, "canteen"); var was = g.State.coins; Assert.True(Do(g, "sell", "canteen", "tomato").Ok); Assert.Equal(was + 24, g.State.coins); Assert.Equal("no.onlyFood", Do(g, "sell", "canteen", "doorknob").Key); Assert.True(Do(g, "buy", "canteen", GorgeGame.Wax).Ok);
    }

    [Fact]
    public void Whoever_stays_all_night_wakes_in_a_tent_with_their_things()
    {
        var g = There(); var p = Me(g); GorgeItems.Add(p.basket, "doorknob"); g.State.clock = GorgeGame.Night - .5f; Run(g, 1f); Assert.Equal(2, g.State.day); Assert.True((p.body.At - g.Place.Spot("tent1").At).Length < .5f); Assert.Equal(1, GorgeItems.Count(p.basket, "doorknob")); Assert.True(p.body.loss[Sense.Names] >= .25f);
        Stand(g, "tent2"); g.State.foes.Clear(); Assert.True(Do(g, "sleep", "tent2").Ok); Assert.Equal(3, g.State.day); Assert.True((p.body.At - g.Place.Spot("tent2").At).Length < .5f);
    }

    [Theory]
    [InlineData(GorgeGame.Pull)] [InlineData(GorgeGame.Tune)]
    public void The_heart_is_decided_once_and_the_world_keeps_it(string how)
    {
        var g = There(); var p = Me(g); g.State.Flag("heart.heard"); Foe(g, GorgeGame.Thief, Floor); Stand(g, "heart"); Assert.Equal("heart", g.Offer("a").Verb); Assert.True(Do(g, "heart", "heart", how).Ok); Assert.Equal("no.heartDone", Do(g, "heart", "heart", GorgeGame.Pull).Key); Assert.Contains(g.Events, e => e.kind == "end" && GorgeText.Has("end." + e.key)); Assert.Equal(how == GorgeGame.Pull, g.Quiet);
        g = new GorgeGame(GorgeJson.One.Read<GorgeState>(GorgeJson.One.Write(g.State))); Assert.True(g.Join("a", "a").Ok); p = Me(g); p.body.At = Floor; Run(g, 120f); if (how == GorgeGame.Pull) { Assert.Empty(g.State.foes); Stand(g, "desk"); Assert.Null(g.Offer("a")); Stand(g, "rave.arm"); Assert.Equal("rave.arm.quiet", Do(g, "chat", "rave.arm").Key); } Stand(g, "bed"); Do(g, "sleep", "bed"); Assert.Equal(how == GorgeGame.Pull, p.body.loose); if (how == GorgeGame.Tune) Assert.True(p.body.loss[Sense.Names] >= .2f);
    }

    [Fact]
    public void An_older_farm_opens_with_the_hole_in_it_and_every_line_is_written()
    {
        var old = System.Text.Json.Nodes.JsonNode.Parse(GorgeJson.One.Write(GorgeGame.Fresh(3)))!.AsObject(); old.Remove("foes"); old.Remove("rave"); var g = new GorgeGame(GorgeJson.One.Read<GorgeState>(old.ToJsonString())); Assert.NotNull(g.State.foes); Assert.NotNull(g.State.rave);
        foreach (var who in new[] { "arm", "fire", "net", "crown", "still" }) { Assert.NotNull(GorgeMap.Place.Spot("rave." + who)); foreach (var n in new[] { "0", "1", "2", "quiet" }) Assert.True(GorgeText.Has($"rave.{who}.{n}")); } foreach (var m in GorgeGame.Mixes) { Assert.True(GorgeText.Has("mix." + m)); Assert.True(GorgeText.Has("why.mix." + m)); Assert.True(GorgeText.Has("yes.mix." + m)); }
        foreach (var d in GorgeGame.Doses) { Assert.True(GorgeText.Has("why." + d)); Assert.True(GorgeText.Has("yes.high." + d)); } for (var i = 0; i < Sense.Count; i++) Assert.True(GorgeText.Has("sense." + i)); foreach (var e in new[] { "party", "robbed", "backAgain", "tookAway", "fell", "twin", "untwinned", "giantUp", "giantDown", "wave", "pressed", "heard", "allNight", "after" }) Assert.True(GorgeText.Has("is." + e), e); foreach (var k in GorgeMap.Place.Spots.Select(s => s.Kind).Distinct()) if (k is "desk" or "canteen" or "milkman" or "gong" or "heart") Assert.True(GorgeText.Has("do." + k));
    }

    [Fact]
    public void Everybody_hears_the_same_bar_and_the_desk_is_obeyed_for_sixteen_of_them()
    {
        var g = There(); Stand(g, "desk"); Assert.True(Do(g, "mix", "desk", "drums").Ok); Assert.Null(g.MixNow); Run(g, 2f); Assert.Equal("drums", g.MixNow); for (var t = 0; t < 30 * 23; t++) { Me(g).safe = 9f; g.Step(); } Assert.Null(g.MixNow); var l = new float[GorgeMusic.Count]; foreach (var m in GorgeGame.Mixes) { GorgeMusic.Levels(12, l); GorgeMusic.Mixed(m, l); Assert.All(l, v => Assert.InRange(v, 0f, 1f)); if (m == GorgeGame.Hush) Assert.Equal(1f, l.Sum()); }
    }
}
