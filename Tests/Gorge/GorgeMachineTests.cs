using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Mechanisms that hands turn, and the gates of the levels, on a farm with a few of them bolted to its yard.</summary>
public class GorgeMachineTests
{
    private const float T = GorgeGame.Tick;
    private static class Json
    {
        private static readonly JsonSerializerOptions How = new() { IncludeFields = true, IgnoreReadOnlyProperties = true };
        public static string Write<X>(X x) => JsonSerializer.Serialize(x, How); public static X Read<X>(string s) => JsonSerializer.Deserialize<X>(s, How)!;
    }

    private sealed class Yard : GorgeLevel
    {
        public override string Id => "yard"; public static readonly string[] Order = { "c", "a", "b" };
        public override void Map(GorgePlace p)
        {
            p.Work(new Grip { Id = "crank", At = new P3(0f, 0f, -8f), High = 8f, Load = .45f }); p.Work(new Grip { Id = "pawl", At = new P3(2f, 0f, -8f), High = 8f, Load = .45f, Catches = true });
            p.Work(new Grip { Id = "heavy", At = new P3(4f, 0f, -8f), High = 3f, Load = 1.7f }); p.Work(new Grip { Id = "rope", Kind = Grip.Rope, At = new P3(-2f, 0f, -8f), High = 6f, Load = .4f }); p.Work(new Grip { Id = "lever", Kind = Grip.Lever, At = new P3(-4f, 0f, -8f), High = .9f, Load = .2f });
            p.Work(new Grip { Id = "stone", At = new P3(0f, 0f, -10f), High = 10f, Load = .9f, Mass = 3f }); p.Work(new Grip { Id = "winch", At = new P3(2f, 0f, -10f), High = 20f }); p.Couple("winch", "stone", .5f, unless: "loose");
            p.Carry("trolley", "lift", 1f, false, new P3(-10f, 0f, -4f), new P3(-10f, -8f, 14f)); p.Car("trolley").Grip = "wheel"; p.Work(new Grip { Id = "wheel", On = "trolley", At = new P3(.4f, 0f, 0f), High = 12f, Load = -.1f });
            p.Flat("cellar", -14f, 12f, -6f, 16f, -8f); p.Put("treasure", "notes", -8f, -8f, 14f); p.Rope("way", new P3(3f, -8f, 14f), new P3(3f, 0f, 2.6f)); p.Bar("way", "cellar");
        }
        public override IEnumerable<Trial> Trials => new[] { new Trial { Id = "yard", Gate = "cellar", Gift = "hook", Below = -300f, Steps = new[] { new TrialStep { Id = "pawl", Done = g => g.Turned("pawl") > .99f }, new TrialStep { Id = "both", After = new[] { "pawl" }, Lapses = true, Done = g => g.Turned("crank") > .9f }, new TrialStep { Id = "lever", After = new[] { "pawl" }, Lapses = true, Done = g => g.Turned("lever") > .9f } } } };
        public override int Layer => 0; public override bool Apart => true;
        public override GorgeReply? Act(GorgeGame g, PlayerState p, GorgeAct a) => a.verb != "ring" ? null : g.Next("bells", a.item, Order) ? GorgeReply.Yes("whole") : GorgeReply.Yes();
        public override void Step(GorgeGame g) { var m = g.Mover("bird", "bird"); m.f += T; m.at = new P3(m.f, 1f, 0f); }
        public override void Noise(GorgeGame g, P3 at, float loud, PlayerState who) => g.Mark("noise").f += loud;
    }

    private static GorgePlace Map() { var p = GorgeMap.Build(); p.Add(new Yard()); return p; }
    private static GorgeGame Farm(int people = 1) { var g = new GorgeGame(GorgeGame.Fresh(5), Map()); for (var i = 0; i < people; i++) g.Join("abcd"[i].ToString(), "P" + i); return g; }
    private static void Hold(GorgeGame g, string who, string grip) { var b = g.Find(who).body; b.At = g.Place.Grip(grip).At; b.breath = 100f; var r = g.Do(who, new GorgeAct { verb = "grip", target = grip }); Assert.True(r.Ok, r.Key); }
    private static void Turn(GorgeGame g, float seconds, int way, params string[] who)
    {
        for (var t = 0f; t < seconds; t += T) { foreach (var w in who) { var b = g.Find(w).body; if (b.mode != Mode.Grip) continue; var m = g.Place.Grip(b.on); var (x, y) = GorgeHand.Steady(m, g.GripOf(m.Id), way, b.hy, T); g.Input(w, new GorgeInput { hx = x, hy = y }); } g.Step(); }
    }

    [Fact]
    public void A_render_preview_moves_the_copy_without_advancing_the_farm()
    {
        var game = Farm();
        var player = game.Find("a");
        var before = player.body.At;
        var clock = game.State.clock;
        var copy = new Body();
        var input = new GorgeInput { mx = 1f };

        Assert.True(game.Preview(player, input, T / 2f, copy));
        Assert.InRange(P3.Flat(before, copy.At), .001f, GorgeWalk.Pace * T);
        Assert.Equal(before, player.body.At);
        Assert.Equal(clock, game.State.clock);
        Assert.False(game.Preview(player, input, T, player.body));
    }

    [Fact]
    public void A_crank_follows_the_hand_costs_breath_and_runs_back_when_it_is_left()
    {
        var g = Farm(); Hold(g, "a", "crank"); Turn(g, 6f, 1, "a"); var at = g.GripOf("crank").at; Assert.InRange(at, 2f, 8f); Assert.InRange(g.Find("a").body.breath, 20f, 95f); Assert.Equal(Mode.Grip, g.Find("a").body.mode);
        g.Do("a", new GorgeAct { verb = "letGo" }); Turn(g, 1f, 0); Assert.True(g.GripOf("crank").at < at - .3f); Turn(g, 12f, 0); Assert.Equal(0f, g.GripOf("crank").at); Assert.True(g.Mark("noise").f > 0f); Assert.Equal(Mode.Walk, g.Find("a").body.mode);
        Hold(g, "a", "pawl"); Turn(g, 5f, 1, "a"); at = g.GripOf("pawl").at; g.Do("a", new GorgeAct { verb = "letGo" }); Turn(g, 5f, 0); Assert.InRange(g.GripOf("pawl").at, at, at + .3f);
    }

    [Fact]
    public void Shaking_the_hand_or_circling_the_wrong_way_does_not_lift_anything()
    {
        var g = Farm(); Hold(g, "a", "crank"); var dice = new Random(3); for (var t = 0; t < 30 * 8; t++) { g.Input("a", new GorgeInput { hx = (float)dice.NextDouble() * 2f - 1f, hy = (float)dice.NextDouble() * 2f - 1f }); g.Step(); } Assert.True(g.GripOf("crank").at < 1.5f, g.GripOf("crank").at + "");
        g = Farm(); Hold(g, "a", "crank"); Turn(g, 5f, -1, "a"); Assert.Equal(0f, g.GripOf("crank").at);
        g = Farm(); Hold(g, "a", "rope"); for (var t = 0; t < 30 * 5; t++) { g.Input("a", new GorgeInput { hy = 1f }); g.Step(); } Assert.True(g.GripOf("rope").at < .05f);
    }

    [Fact]
    public void Two_people_lift_what_one_cannot_and_a_third_finds_no_room()
    {
        var g = Farm(3); Hold(g, "a", "heavy"); Turn(g, 5f, 1, "a"); Assert.True(g.GripOf("heavy").at < .1f); g.Do("a", new GorgeAct { verb = "letGo" }); Hold(g, "a", "heavy"); Hold(g, "b", "heavy"); g.Find("c").body.At = g.Place.Grip("heavy").At; Assert.Equal("no.gripFull", g.Do("c", new GorgeAct { verb = "grip", target = "heavy" }).Key);
        Turn(g, 6f, 1, "a", "b"); Assert.True(g.GripOf("heavy").at > 1f, g.GripOf("heavy").at + "");
    }

    [Fact]
    public void A_rope_is_pulled_hand_over_hand_and_a_lever_goes_down_with_the_hand()
    {
        var g = Farm(); Hold(g, "a", "rope"); Turn(g, 10f, 1, "a"); Assert.InRange(g.GripOf("rope").at, 2f, 6f); g.Do("a", new GorgeAct { verb = "letGo" }); Hold(g, "a", "lever"); Turn(g, 3f, 1, "a"); Assert.True(g.Turned("lever") > .9f, g.Turned("lever") + "");
    }

    [Fact]
    public void Coupled_mechanisms_move_as_one_until_something_uncouples_them()
    {
        var g = Farm(); Hold(g, "a", "winch"); Turn(g, 12f, 1, "a"); float w = g.GripOf("winch").at, s = g.GripOf("stone").at; Assert.True(w > 2f, w + ""); Assert.Equal(w * .5f, s, 2); g.State.Flag("loose"); g.Do("a", new GorgeAct { verb = "letGo" }); Turn(g, 12f, 0); Assert.Equal(0f, g.GripOf("stone").at); Assert.True(g.GripOf("winch").at >= w - .1f); foreach (var x in g.State.grips) Assert.False(float.IsNaN(x.at + x.speed));
    }

    [Fact]
    public void An_empty_breath_opens_the_hands()
    {
        var g = Farm(); Hold(g, "a", "crank"); g.Find("a").body.breath = 12f; Turn(g, 12f, 1, "a"); Assert.Equal(Mode.Walk, g.Find("a").body.mode); Assert.Contains(g.Events, e => e.kind == "slip");
    }

    [Fact]
    public void A_gate_opens_when_everything_holds_at_once_and_stays_open()
    {
        var g = Farm(2); var a = g.Find("a").body; void AtRope() { a.At = g.Place.Climb("way").Head; a.breath = 100f; } AtRope(); Assert.Equal("no.gate", g.Do("a", new GorgeAct { verb = "climb", target = "way" }).Key); Assert.Equal("no.gate", g.Offer("a").Why); Assert.False(g.Usable("way"));
        g.GripOf("crank").at = 8f; g.GripOf("lever").at = .9f; g.Step(); var trial = g.Trials.Single(t => t.Id == "yard"); Assert.False(g.Did(trial, "both")); g.GripOf("pawl").at = 8f; g.GripOf("lever").at = 0f; g.GripOf("crank").at = 8f; g.Step(); Assert.True(g.Did(trial, "pawl"));
        g.GripOf("crank").at = 8f; g.Step(); Assert.True(g.Did(trial, "both")); g.GripOf("crank").at = 1f; g.Step(); Assert.False(g.Did(trial, "both")); Assert.Contains(g.Events, e => e.kind == "unstep");
        // In the middle the farm is saved and loaded, and then two people hold both ends.
        var saved = Json.Read<GorgeState>(Json.Write(g.State)); g = new GorgeGame(saved, Map()); g.Join("a", "A"); g.Join("b", "B"); a = g.Find("a").body; Assert.True(g.Did(trial, "pawl")); Assert.True(g.GripOf("pawl").at > 7.9f);
        Hold(g, "a", "crank"); Hold(g, "b", "lever"); Turn(g, 25f, 1, "a", "b"); Assert.True(g.Passed(trial), string.Join(" ", g.State.grips.Select(x => x.id + x.at)) + " " + string.Join(" ", g.State.flags)); Assert.True(g.Owns("hook")); g.Do("a", new GorgeAct { verb = "letGo" }); Turn(g, 8f, 0); Assert.True(g.Unlocked("cellar")); AtRope(); Assert.True(g.Do("a", new GorgeAct { verb = "climb", target = "way" }).Ok);
    }

    [Fact]
    public void Whoever_was_deeper_in_an_older_save_finds_the_gate_open()
    {
        var s = GorgeGame.Fresh(3); var g = new GorgeGame(s, Map()); g.Join("a", "A"); Assert.False(g.Unlocked("cellar")); s.players[0].deepest = -400f; s.grips = null; s.marks = null; g = new GorgeGame(s, Map()); Assert.True(g.Unlocked("cellar")); Assert.True(g.Owns("hook")); Assert.True(g.Unlocked("a gate nobody owns"));
    }

    [Fact]
    public void An_order_begins_again_after_a_wrong_key()
    {
        var g = Farm(); string Ring(string k) => g.Do("a", new GorgeAct { verb = "ring", item = k }).Key; foreach (var k in new[] { "c", "b", "c", "c", "a" }) Assert.Equal("", Ring(k)); Assert.Equal("whole", Ring("b")); Assert.Equal(2f, g.Mark("bells").f);
    }

    [Fact]
    public void A_trolley_is_driven_by_whoever_stands_on_it_and_the_way_up_still_costs()
    {
        var g = Farm(); var bot = new GorgeBot(g, "a"); g.Find("a").body.At = new P3(-9f, 0f, -4.5f); foreach (var i in bot.Go("treasure")) { g.Input("a", i); g.Step(); } Assert.Empty(bot.Trouble); Assert.Equal(-8f, g.Find("a").body.y, 1); Assert.Equal(0f, g.Find("a").body.loss[0]);
        foreach (var i in bot.Go("well")) { g.Input("a", i); g.Step(); } Assert.Empty(bot.Trouble); Assert.Equal(0f, g.Find("a").body.y, 1); Assert.True(g.Find("a").body.loss[0] > .05f);
    }

    [Fact]
    public void Leaving_or_sleeping_never_leaves_anybody_on_a_mechanism()
    {
        var g = Farm(2); Hold(g, "a", "crank"); Turn(g, 1f, 1, "a"); g.Leave("a"); Assert.Equal(Mode.Walk, g.Find("a").body.mode); Assert.Equal(0, g.HandsOn("crank")); Assert.True(g.Join("a", "A").Ok); Hold(g, "a", "crank"); g.State.clock = GorgeGame.Night - .1f; Turn(g, 1f, 1, "a"); Assert.Equal(2, g.State.day); Assert.Equal(Mode.Walk, g.Find("a").body.mode); Assert.Equal(0, g.HandsOn("crank"));
    }

    [Fact]
    public void What_a_level_moves_and_what_hands_turn_travels_to_every_guest()
    {
        var g = Farm(); Hold(g, "a", "crank"); Turn(g, 2f, 1, "a"); var m = Json.Read<GorgeMoves>(Json.Write(GorgeMoves.Of(g, 1))); Assert.Equal(g.State.grips.Select(x => x.at), m.grips); Assert.Equal("bird", Assert.Single(m.movers).id); Assert.Equal(g.Mover("bird").at.x, m.movers[0].at.x, 3); Assert.Equal(g.Find("a").body.hx, m.players[0].body.hx, 3);
    }

    [Fact]
    public void Every_gate_belongs_to_a_trial_and_every_part_is_where_it_says()
    {
        var p = GorgeMap.Place; var gates = p.Climbs.Select(c => c.Gate).Concat(p.Cars.Select(c => c.Gate)).Concat(p.Grips.Select(c => c.Gate)).Where(x => x != null).Distinct(); foreach (var gate in gates) Assert.Contains(p.Trials, t => t.Gate == gate); Assert.Equal(p.Trials.Count, p.Trials.Select(t => t.Id).Distinct().Count());
        foreach (var t in p.Trials) { Assert.NotEmpty(t.Steps); foreach (var s in t.Steps) foreach (var a in s.After) Assert.Contains(t.Steps, x => x.Id == a); } foreach (var c in p.Cars) if (c.Grip != null) Assert.NotNull(p.Grip(c.Grip)); foreach (var j in p.Joints) { Assert.NotNull(p.Grip(j.A)); Assert.NotNull(p.Grip(j.B)); Assert.NotEqual(0f, j.Ratio); }
        foreach (var g in p.Grips) { Assert.True(g.High > g.Low && g.Mass > 0f, g.Id); if (g.On == null) Assert.True(new GorgeGround(p).Stand(g.At.x, g.At.y, g.At.z, out _), g.Id); else Assert.NotNull(p.Car(g.On)); } Assert.Equal(GorgeItems.All.Length, GorgeItems.All.Select(i => i.Id).Distinct().Count()); Assert.Equal(GorgeStory.Beats.Length, GorgeStory.Beats.Select(b => b.Id).Distinct().Count());
    }
}
