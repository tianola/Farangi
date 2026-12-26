using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Ground as wide as a level: whether one walks, slides, leaps and is found on it, on a slope of 120 by 90 metres that goes down 40.</summary>
public class GorgeLandTests
{
    private readonly ITestOutputHelper _out; public GorgeLandTests(ITestOutputHelper o) => _out = o; private const float T = GorgeGame.Tick; private static readonly JsonSerializerOptions Fields = new() { IncludeFields = true };

    // Far away from the real gorge, so that it can grow without breaking this. A wild slope, one trail that winds down it, a rock with a way under it, and a hut at the foot.
    private sealed class Slope : GorgeLevel
    {
        public const float X = 300f, Top = -20f; public static readonly Trail Way = new(3f, 5f, new P3(X + 10f, Top, 6f), new P3(X + 100f, Top - 10f, 14f), new P3(X + 108f, Top - 11f, 26f), new P3(X + 20f, Top - 22f, 40f), new P3(X + 14f, Top - 23f, 52f), new P3(X + 104f, Top - 34f, 64f), new P3(X + 104f, Top - 36f, 78f), new P3(X + 60f, Top - 40f, 84f));
        public override string Id => "slope"; public override int Layer => 3; public override bool Apart => true;
        public override IEnumerable<Realm> Realms => new[] { new Realm { Low = new P3(X - 2f, Top - 60f, -2f), High = new P3(X + 122f, Top + 30f, 92f) } };
        public static float Height(float x, float z) { var wild = Top - z * .45f + 7f * GorgeShape.Rough(x * .06f, z * .06f, 4, 5) + 5f * GorgeShape.Crest(x * .05f, z * .09f, 9); return Way.Carve(x, z, wild); }
        public override void Map(GorgePlace p)
        {
            p.Hole(new P3(X, Top - 60f, 0f), new P3(X + 120f, Top + 40f, 90f)); p.Ground("slope", "meadow", X, 0f, X + 120f, 90f, Height); p.Ground("arch", "rock", X + 40f, 70f, X + 56f, 88f, (x, z) => Top - 30f + 2f * GorgeShape.Noise(x * .2f, z * .2f, 3));
            p.Put("slope.top", "notes", X + 10f, Top, 6f); p.Put("slope.foot", "refuge", X + 60f, Top - 40f, 84f); p.Solid(X + 63f, Top - 40f, 84f, 1.4f, 1.4f, 0f, "house", 3f);
            p.Work(new Grip { Id = "oarL", Kind = Grip.Lever, At = new P3(X + 12f, Top, 6.4f), High = 1f, Load = .1f }); p.Work(new Grip { Id = "oarR", Kind = Grip.Lever, At = new P3(X + 12f, Top, 6.4f), High = 1f, Load = .1f, Twin = "oarL" }); p.Work(new Grip { Id = "fader", Kind = Grip.Slide, At = new P3(X + 9f, Top, 6.4f) }); p.Carry("drop", "cabin", 5f, false, new P3(X + 14f, Top, 6.4f), new P3(X + 14f, Top - 60f, 6.4f));
        }
        public override float Pace(GorgeGame g, PlayerState p) => g.State.Has("mud") ? .5f : 1f;
        public override bool Lead(GorgeGame g, Body b, GorgeInput input, float seconds) { b.along += seconds; b.y += seconds; return b.along < 2f; }
        public override GorgeReply? Act(GorgeGame g, PlayerState p, GorgeAct a) { if (a.verb != "swing") return null; g.Led(p, this, "beam"); return GorgeReply.Yes(); }
        public override LevelStory Story => new() { Piece = "test", Clues = new[] { new Clue { Id = "slope.a", Kind = "spot" } }, Hides = new[] { new Hide { Id = "slope.h", Spot = "slope.top" } } };
    }

    private static GorgePlace Map() { var p = GorgeMap.Build(); p.Add(new Slope()); return p; }
    private static readonly GorgePlace One = Map();
    private static GorgeGame Farm(out Body b) { var g = new GorgeGame(GorgeGame.Fresh(5), One); g.Join("a", "A"); b = g.Find("a").body; b.At = One.Spot("slope.top").At; b.even = b.y; return g; }

    [Fact]
    public void One_walks_from_the_top_to_the_foot_and_back_on_the_trail_without_any_machine()
    {
        Assert.InRange(Slope.Way.Worst, .05f, .6f); var g = Farm(out var b); var bot = new GorgeBot(g, "a"); var steps = 0; var worst = 0f; foreach (var i in bot.Go("slope.foot")) { g.Input("a", i); g.Step(); steps++; worst = MathF.Max(worst, GorgeToll.Press(b)); Assert.True(g.Ground.Stand(b.x, b.y, b.z, out _)); }
        Assert.Empty(bot.Trouble); Assert.Equal(-60f, b.y, 1); _out.WriteLine($"down in {steps * T:0} s, pressure {worst:0.00}"); Assert.True(steps * T > 30f); Assert.True(worst < .05f); Assert.True(b.loss.Sum() < .08f); Assert.Equal("slope", g.Find("a").level); Assert.Equal(3, g.Find("a").far); Assert.Contains(g.Events, e => e.kind == "found" && e.key == "slope");
        var route = new GorgeRoute(One, _ => 0); Assert.All(route.Find(b.At, One.Spot("slope.top").At), l => Assert.Equal("walk", l.Verb));
    }

    [Fact]
    public void Feet_never_climb_what_is_too_steep_and_never_sink()
    {
        var g = Farm(out var b); var dice = new Random(2); var land = (Land)One.Decks.First(d => d.Id == "slope"); var sheer = 0; for (var n = 0; n < 400; n++)
        {
            float x = Slope.X + 1f + (float)dice.NextDouble() * 118f, z = 1f + (float)dice.NextDouble() * 88f; Assert.True(land.Holds(x, z, out var h)); if (land.Sheer(x, z)) { sheer++; Assert.False(g.Ground.Stand(x, h, z, out _)); continue; } if (!g.Ground.Stand(x, h, z, out _)) continue;
            GorgeAir.Rest(b); b.At = new P3(x, h, z); var a = dice.NextDouble() * 6.283; for (var t = 0; t < 45; t++) { g.Input("a", new GorgeInput { mx = (float)Math.Sin(a), mz = (float)Math.Cos(a), run = true }); g.Step(); Assert.True(g.Ground.Stand(b.x, b.y, b.z, out _), b.At.ToString()); }
        }
        Assert.InRange(sheer, 5, 250);
    }

    [Fact]
    public void Whoever_leaps_lands_slides_or_is_brought_back_but_never_ends_in_the_ground()
    {
        var g = Farm(out var b); g.State.Flag("met.tailor"); var dice = new Random(7); int landed = 0, slid = 0, back = 0; var land = (Land)One.Decks.First(d => d.Id == "slope"); for (var n = 0; n < 400; n++)
        {
            float x = Slope.X + 1f + (float)dice.NextDouble() * 118f, z = 1f + (float)dice.NextDouble() * 88f; land.Holds(x, z, out var h); if (!g.Ground.Stand(x, h, z, out _)) continue; GorgeAir.Rest(b); b.At = new P3(x, h, z); b.breath = 100f; b.slid = 0f; g.Events.Clear(); var a = dice.NextDouble() * 6.283; var skid = false; var cloth = n % 2 == 0;
            g.Input("a", new GorgeInput { jump = true, mx = (float)Math.Sin(a), mz = (float)Math.Cos(a), run = true }); g.Step();
            for (var t = 0; t < 30 * 40 && b.mode == Mode.Air; t++) { g.Input("a", new GorgeInput { mx = (float)Math.Sin(a), mz = (float)Math.Cos(a), run = true, jump = cloth && t == 8 }); g.Step(); skid |= b.slid > 0f; if (land.Holds(b.x, b.z, out var at)) Assert.True(b.y > at - .06f, $"{b.At} under {at}, step {t} of {n}"); }
            Assert.Equal(Mode.Walk, b.mode); Assert.True(g.Ground.Stand(b.x, b.y, b.z, out _)); landed++; if (skid) slid++; if (g.Events.Any(e => e.kind == "fetched")) back++;
        }
        _out.WriteLine($"{landed} leaps, {slid} slid, {back} brought back"); Assert.True(landed > 150 && slid > 3 && back < landed / 5);
    }

    [Fact]
    public void A_step_on_wide_ground_and_a_way_across_it_are_quick()
    {
        var g = Farm(out var b); for (var i = 0; i < 3; i++) { g.Join("bcd"[i].ToString(), "P" + i); g.Find("bcd"[i].ToString()).body.At = b.At; } var clock = Stopwatch.StartNew(); const int n = 3000; for (var t = 0; t < n; t++) { foreach (var k in new[] { "a", "b", "c", "d" }) g.Input(k, new GorgeInput { mx = MathF.Sin(t * .01f), mz = .4f, run = true }); g.Step(); } var step = clock.Elapsed.TotalMilliseconds / n;
        clock.Restart(); var all = new GorgeRoute(One, _ => 0).All(One.Spot("slope.top").At).Count; _out.WriteLine($"{step:0.000} ms a step with four people, {all} places in {clock.ElapsedMilliseconds} ms"); Assert.True(step < 2f); Assert.True(all > 5000);
    }

    [Fact]
    public void Whoever_goes_down_too_fast_pays_until_they_have_rested_and_on_foot_one_never_does()
    {
        var g = Farm(out var b); var car = One.Car("drop"); b.At = car.Stops[0]; Assert.Equal(0f, GorgeToll.Press(b)); Assert.True(g.Do("a", new GorgeAct { verb = "ride", target = "drop", n = 2 }).Ok || g.Do("a", new GorgeAct { verb = "ride", target = "drop" }).Ok); for (var t = 0; t < 30 * 20 && (t < 3 || b.mode == Mode.Ride); t++) g.Step();
        Assert.Equal(car.Stops[1].y, b.y, 1); var press = GorgeToll.Press(b); Assert.InRange(press, .5f, 1f); Assert.True(GorgeWalk.MostBreath(b) < 85f); for (var t = 0; t < 30 * 8; t++) g.Step(); Assert.True(GorgeToll.Press(b) < press - .3f); for (var t = 0; t < 30 * 12; t++) g.Step(); Assert.Equal(0f, GorgeToll.Press(b));
        float Lost(float speed) { var x = new Body { loose = true }; for (var y = 0f; y < 40f; y += speed * T) { x.y = y; GorgeToll.Step(x, 2, speed * T, false, T); } return x.loss[Sense.Colour]; } Assert.True(Lost(5f) > Lost(1.2f) * 1.1f, Lost(5f) + " " + Lost(1.2f));
    }

    [Fact]
    public void A_refuge_is_slept_in_once_it_is_made_and_one_wakes_there_until_the_bed_at_home_takes_them_back()
    {
        var g = Farm(out var b); b.At = One.Spot("slope.foot").At; Assert.Equal("no.refuge", g.Do("a", new GorgeAct { verb = "sleep", target = "slope.foot" }).Key); g.Set("refuge.slope.foot"); Assert.Equal("sleep", g.Offer("a").Verb); Assert.True(g.Do("a", new GorgeAct { verb = "sleep", target = "slope.foot" }).Ok); Assert.Equal(2, g.State.day); Assert.Equal(-60f, b.y, 1); Assert.Equal(0f, GorgeToll.Press(b));
        g = new GorgeGame(JsonSerializer.Deserialize<GorgeState>(JsonSerializer.Serialize(g.State, Fields), Fields), One); g.Join("a", "A"); b = g.Find("a").body; Assert.Equal("slope.foot", g.Find("a").rest); b.At = One.Spot("slope.top").At; g.State.clock = GorgeGame.Night - .05f; for (var t = 0; t < 9; t++) g.Step(); Assert.Equal(3, g.State.day); Assert.Equal(-60f, b.y, 1);
        b.At = One.Spot("bed").At; Assert.True(g.Do("a", new GorgeAct { verb = "sleep", target = "bed" }).Ok); Assert.Null(g.Find("a").rest); g.State.clock = GorgeGame.Night - .05f; b.At = One.Spot("slope.top").At; for (var t = 0; t < 9; t++) g.Step(); Assert.True(b.y > -1f);
    }

    [Fact]
    public void Two_hands_hold_two_things_and_together_they_are_stronger()
    {
        float Pull(string grip, bool right, bool left) { var g = Farm(out var b); b.At = One.Grip(grip).At; Assert.True(g.Do("a", new GorgeAct { verb = "grip", target = grip }).Ok); for (var t = 0; t < 12; t++) { g.Input("a", new GorgeInput { hy = -.6f, ly = -.6f, loosed = !right, left = left }); g.Step(); } Assert.Equal(g.GripOf("oarL").at > .01f, left); return g.GripOf("oarR").at; }
        Assert.True(Pull("oarR", true, false) > .05f); Assert.True(Pull("oarR", true, true) > .05f); Assert.Equal(0f, Pull("oarR", false, true)); var f = Farm(out var c); c.At = One.Grip("fader").At; f.Do("a", new GorgeAct { verb = "grip", target = "fader" }); foreach (var both in new[] { false, true }) Assert.True(GorgeHand.Hands(One.Grip("fader"), new Body { hx = .8f, lx = .8f, left = true, loosed = !both }, One.Grip("fader"), f.GripOf("fader"), T) > 1f);
        for (var t = 0; t < 60; t++) { f.Input("a", new GorgeInput { hx = .8f }); f.Step(); } Assert.True(f.Turned("fader") > .9f);
    }

    [Fact]
    public void A_recording_works_a_mechanism_by_itself_also_after_the_farm_was_saved()
    {
        var g = Farm(out var b); b.At = One.Grip("fader").At; g.Do("a", new GorgeAct { verb = "grip", target = "fader" }); var tape = g.Record("yesterday", "fader"); for (var t = 0; t < 90; t++) { g.Input("a", new GorgeInput { hx = t < 45 ? .7f : -.2f }); g.Step(); if (t % 3 == 0) Assert.True(tape.Keep(b)); } tape.Close(); var end = g.Turned("fader"); Assert.InRange(end, .2f, .6f);
        g = new GorgeGame(JsonSerializer.Deserialize<GorgeState>(JsonSerializer.Serialize(g.State, Fields), Fields), One); g.Join("a", "A"); g.GripOf("fader").at = 0f; tape = g.Tape("yesterday"); Assert.InRange(tape.Lasts, 2.8f, 3f); for (var t = 0f; g.Play(tape, t); t += T) g.Step(); Assert.InRange(g.Turned("fader"), end - .12f, end + .12f); Assert.True(tape.At(1f, out var at, out _, out _, out _)); Assert.True((at - One.Grip("fader").At).Length < .05f); Assert.Contains(g.State.deeds, d => d.verb == "grip");
    }

    [Fact]
    public void A_level_can_lead_a_body_slow_its_feet_and_hide_things()
    {
        var g = Farm(out var b); var p = g.Find("a"); var from = b.At; for (var t = 0; t < 40; t++) g.Step(); Assert.Equal("slope", p.level); float Walk() { b.At = from; b.vx = b.vz = 0f; var gone = 0f; for (var t = 0; t < 30; t++) { var was = b.x; g.Input("a", new GorgeInput { mx = 1f }); g.Step(); if (t >= 10) gone += b.x - was; } return gone; } var dry = Walk(); g.Set("mud"); Assert.Equal(dry / 2f, Walk(), 1); b.At = from;
        Assert.True(g.Do("a", new GorgeAct { verb = "swing" }).Ok); Assert.Equal(Mode.Led, b.mode); Assert.Equal("no.hands", g.Do("a", new GorgeAct { verb = "fill", target = "well" }).Key); for (var t = 0; t < 30 * 6; t++) g.Step(); Assert.Equal(Mode.Walk, b.mode); Assert.True(g.Ground.Stand(b.x, b.y, b.z, out _)); g.Do("a", new GorgeAct { verb = "swing" }); g.Leave("a"); Assert.Equal(Mode.Walk, b.mode); Assert.True(g.Join("a", "A").Ok);
        Assert.True(g.Learn(p, "slope.a")); Assert.False(g.Learn(p, "slope.a")); g.Events.Clear(); g.State.finds.Clear(); Assert.True(g.Do("a", new GorgeAct { verb = "whistle" }).Ok); Assert.Contains(g.Events, e => e.kind == "echo" && e.key == "hide"); Assert.True(g.Uncover(p, "slope.h")); g.Events.Clear(); p.hush = 0f; g.Do("a", new GorgeAct { verb = "whistle" }); Assert.DoesNotContain(g.Events, e => e.kind == "echo");
    }

    [Theory, InlineData(GorgeBot.Courier), InlineData(GorgeBot.Farmer)]
    public void What_the_first_day_earns_is_measured_against_the_first_payment(string style)
    {
        for (var seed = 1u; seed <= 6; seed++) { var g = new GorgeGame(GorgeGame.Fresh(seed)); g.Join("a", "A"); var due = g.State.debt.due; var most = 0; foreach (var i in new GorgeBot(g, "a") { Style = style }.Day()) { g.Input("a", i); g.Step(); if (g.State.day == 1) most = Math.Max(most, g.State.coins + (GorgeGame.DebtWhole - g.State.debt.left)); } _out.WriteLine($"{style} {seed}: {most} of {due}"); Assert.True(most >= (style == "courier" ? due : 30)); } // whoever carries parcels pays on the first evening, whoever only sows pays later
    }

    [Fact]
    public void Whoever_stands_on_the_floor_of_a_level_is_deep_inside_it()
    {
        var p = GorgeMap.Place;
        foreach (var r in p.Realms)
        {
            var on = new List<float>();
            foreach (var d in p.Decks) for (var a = .5f - d.HalfX; a < d.HalfX; a++) for (var b = .5f - d.HalfZ; b < d.HalfZ; b++) { var at = d.World(a, b); if (r.Holds(at)) on.Add(r.Weight(at)); }
            Assert.NotEmpty(on); Assert.True(on.Count(w => w > .8f) > on.Count * .75f, $"{r.Level.Id}: only {on.Count(w => w > .8f)} of {on.Count} floor points are deep inside");
        }
        foreach (var at in GorgeMap.Crowd.Append(GorgeMap.Giant)) Assert.True(p.Realms.Max(r => r.Weight(at)) > .95f, at.ToString());
    }

    [Fact]
    public void A_border_from_below_fades_only_where_the_level_asks_for_it()
    {
        Realm Of(float under) => new Realm { Low = new P3(0f, 0f, 0f), High = new P3(40f, 40f, 40f), Soft = 8f, Under = under }; P3 At(float y) => new P3(20f, y, 20f);
        Assert.Equal(1f, Of(0f).Weight(At(.1f))); Assert.Equal(0f, Of(0f).Weight(At(-.1f))); Assert.Equal(0f, Of(0f).Weight(At(40f)));
        Assert.Equal(0f, Of(6f).Weight(At(0f))); Assert.InRange(Of(6f).Weight(At(3f)), .4f, .6f); Assert.Equal(1f, Of(6f).Weight(At(6f)));
    }

    [Fact]
    public void Every_level_of_the_game_has_a_sign_and_the_festival_is_a_place_of_its_own()
    {
        var p = GorgeMap.Place; Assert.Equal("rave", p.LevelAt(GorgeMap.Giant).Id); Assert.Equal(2, p.LayerAt(GorgeMap.Giant)); Assert.Equal("farm", p.LevelAt(p.Spot("bed").At).Id); Assert.Equal("fronts", p.LevelAt(new P3(0f, -60f, 10f)).Id); foreach (var l in GorgeLevels.All.Where(l => l is not FoesLevel)) { Assert.True(GorgeText.Has("level." + l.Id), l.Id); Assert.Equal(l.Id, p.Decks.First(d => d.Level == l.Id).Level); foreach (var r in l.Realms) { Assert.Equal(0f, r.Away(P3.Between(r.Low, r.High, .5f))); Assert.Equal(1f, r.Weight(P3.Between(r.Low, r.High, .5f))); Assert.Equal(0f, r.Weight(r.Low)); } }
        foreach (var d in p.Decks) Assert.False(string.IsNullOrEmpty(d.Level) && !d.Id.StartsWith("nail"), d.Id);
    }
}
