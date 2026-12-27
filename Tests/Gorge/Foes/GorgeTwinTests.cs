using System.Text.Json;
using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>What was lost walks its owner's steps, knows their habits, climbs home, and is decided by a hand. And a friend who comes in time.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeTwinTests
{
    private readonly ITestOutputHelper _out; public GorgeTwinTests(ITestOutputHelper o) => _out = o; private const float T = GorgeGame.Tick; private static readonly JsonSerializerOptions Fields = new() { IncludeFields = true };
    private static GorgeGame In(string spot, uint seed = 7) { var g = Alone(seed); Stand(g, spot); Run(g, .1f); g.State.foes.Clear(); g.Events.Clear(); return g; }
    private static void Lose(GorgeGame g, string key = "a") { var p = Me(g, key); for (var t = 0; t < 30 * 30 && !p.twin && !GorgeGame.OnKnee(p.body); t++) { p.body.breath = 1f; p.safe = 0f; if (g.State.foes.Count == 0) g.Rouse(GorgeGame.Thief, p.body.At + new P3(.6f, 0f, 0f), key); g.Step(); } }
    private static FoeState Twin(GorgeGame g, string key = "a") => g.State.foes.Single(f => f.kind == GorgeGame.Twin && f.of == key);
    private static FoeState Kneeling(GorgeGame g) { var p = Me(g); Run(g, .1f); g.State.foes.RemoveAll(f => f.kind != GorgeGame.Twin); var f = Twin(g); p.safe = 0f; p.body.mode = Mode.Walk; p.body.dazed = 0f; f.act = GorgeGame.Kneels; f.time = 0f; f.life = 1; p.body.At = f.at; g.Events.Clear(); return f; }

    [Fact]
    public void The_last_forty_seconds_are_kept_step_by_step()
    {
        var g = In("phone1"); var p = Me(g); var at = new List<P3>(); for (var t = 0; t < 30 * 50; t++) { g.State.foes.Clear(); g.Input("a", new GorgeInput { mx = MathF.Sin(t * .02f), mz = MathF.Cos(t * .02f) }); g.Step(); at.Add(p.body.At); }
        var past = g.PastOf("a")!; Assert.Equal(GorgePast.Most, past.Count); foreach (var ago in new[] { 0f, 1f, 20f, 39f }) { Assert.True(past.Ago(ago, out var m)); Assert.True((m.At - at[at.Count - 1 - (int)MathF.Round(ago * 30f)]).Length < .001f); } Assert.False(past.Ago(41f, out _));
        var tape = new GorgeTape(); past.Fill(tape); Assert.InRange(tape.Lasts, 38f, 40.1f); Assert.True(tape.At(tape.Lasts, out var end, out _, out _, out _)); Assert.True((end - p.body.At).Length < .03f);
    }

    [Fact]
    public void Habits_are_read_from_what_somebody_did_and_survive_as_text()
    {
        var past = new GorgePast(); for (var i = 0; i < 600; i++) past.Add(new GorgeMoment { At = new P3(i * .02f, 0f, 0f), Holds = i % 100 < 20, Struck = i % 100 == 10 && i < 400, Way = i % 100 == 10 && i < 400 ? Swung.Under : null }); var h = past.Habits(); Assert.Equal(Swung.Under, h.Way); Assert.Equal(1, h.Side); Assert.True(h.Feints);
        var back = GorgeHabits.Read(h.Text()); Assert.Equal((h.Way, h.Side, h.Feints), (back.Way, back.Side, back.Feints)); Assert.Equal((null, 0, false), (GorgeHabits.Read(null).Way, GorgeHabits.Read("x").Side, GorgeHabits.Read("").Feints)); Assert.Null(new GorgePast().Habits().Way);
    }

    [Fact]
    public void It_walks_the_last_steps_of_its_owner_where_they_were_walked()
    {
        var g = In("phone1"); var p = Me(g); var way = new List<P3>(); for (var t = 0; t < 30 * 14; t++) { g.State.foes.Clear(); g.Input("a", new GorgeInput { mx = t / 60 % 2 == 0 ? 1f : -1f, mz = t / 30 % 2 == 0 ? .5f : -.5f }); g.Step(); way.Add(p.body.At); }
        Lose(g); Assert.True(p.twin); var there = p.body.At; Run(g, .1f); g.State.foes.RemoveAll(f => f.kind != GorgeGame.Twin); var f = Twin(g); var walked = 0f; var off = 0f; var n = 0; var phone = p.body.At;
        for (var t = 0; t < 30 * 12; t++) { var was = f.at; p.safe = 5f; g.Step(); walked += P3.Flat(was, f.at); off += way.Min(w => P3.Flat(w, f.at)); n++; Assert.Equal("dance", f.act); } _out.WriteLine($"walked {walked:0.0} m, {off / n:0.00} m from the old steps"); Assert.True(walked > 5f); Assert.True(off / n < .6f);
    }

    [Fact]
    public void It_knows_the_stroke_its_owner_trusted_and_falls_to_another()
    {
        string Meets(string way)
        {
            var g = In("phone1"); var p = Me(g); Lose(g); g.State.Mark_(p, way); Run(g, .1f); var f = Twin(g); g.State.foes.RemoveAll(x => x != f); p.safe = 0f; p.body.dazed = 0f; p.body.mode = Mode.Walk; p.body.breath = 100f; p.body.At = f.at + new P3(0f, 0f, -1.2f); f.act = "listen"; g.Events.Clear();
            for (var t = 0; t < 300 && MathF.Abs(g.PulseOf(p).Off(g.Now + T)) > T * .6f; t++) { f.act = "listen"; f.at = p.body.At + new P3(0f, 0f, 1.2f); g.Step(); } var at = g.State.clock + T; for (var s = 0f; GorgeStroke.Hand(Swung.Under, s, out var x, out var y); s += T) { f.at = p.body.At + new P3(0f, 0f, 1.2f); if (f.life == 7) f.act = "listen"; g.Input("a", new GorgeInput { holds = true, hx = x, hy = y, at = at }); g.Step(); } return string.Join(",", g.Events.Where(e => e.kind is "mirrorHabit" or "hurt").Select(e => e.kind));
        }
        Assert.Equal("mirrorHabit", Meets(Swung.Under)); Assert.Equal("hurt", Meets(Swung.Over));
    }

    [Theory, InlineData(true), InlineData(false)]
    public void A_hand_takes_the_face_back_or_lets_it_go(bool pull)
    {
        var g = In("phone1"); var p = Me(g); GorgeItems.Add(p.basket, "doorknob"); Lose(g); Assert.Equal(1, GorgeItems.Count(p.kept, "doorknob")); var f = Kneeling(g); Assert.Equal("face", g.FightOffer("a").Verb); Assert.True(Do(g, "face").Ok); Assert.Equal(GorgeGame.HeldAct, f.act);
        Run(g, 3f, new GorgeInput { hy = 1f, loosed = true }); Assert.Equal(GorgeGame.HeldAct, f.act); Assert.True(p.twin); // a hand that has not closed yet decides nothing
        if (pull) for (var t = 0; t < 90 && p.twin; t++) { g.Input("a", new GorgeInput { hy = MathF.Max(-1f, 1f - t * .05f) }); g.Step(); } else { Run(g, .7f, new GorgeInput { hy = 1f }); Assert.True(p.twin); Run(g, 1f, new GorgeInput { hy = 1f, loosed = true }); Assert.True(p.twin); Run(g, .8f, new GorgeInput { hy = 1f, loosed = true }); }
        Assert.False(p.twin); Assert.Equal(Mode.Walk, p.body.mode); Assert.Equal(!pull, g.Freed); Assert.Contains(g.Events, e => e.kind == (pull ? "untwinned" : "twinFreed")); Assert.Equal(pull ? 1 : 0, GorgeItems.Count(p.basket, "doorknob")); Assert.Equal(pull ? 0 : 1, GorgeItems.Count(g.State.chest, "doorknob")); Assert.DoesNotContain(g.State.marks, m => m.id.Contains("twin.")); Assert.Empty(g.State.tapes); if (pull) Assert.Equal(0f, p.body.loss[Sense.Names]);
        Run(g, 7f); Assert.DoesNotContain(g.State.foes, x => x.kind == GorgeGame.Twin);
    }

    [Fact]
    public void Stepping_back_leaves_it_kneeling_and_waiting_too_long_brings_it_up_again()
    {
        var g = In("phone1"); var p = Me(g); Lose(g); var f = Kneeling(g); Assert.True(Do(g, "face").Ok); Run(g, .3f, new GorgeInput { hy = 1f }); g.Input("a", new GorgeInput { jump = true }); g.Step(); g.Step(); Assert.Equal(GorgeGame.Kneels, f.act); Assert.Equal(Mode.Walk, p.body.mode); Assert.True(p.twin);
        p.safe = 60f; for (var t = 0; t < 30 * 21 && f.act == GorgeGame.Kneels; t++) g.Step(); Assert.Contains(g.Events, e => e.kind == "twinRises"); Assert.True(f.life > 1); Assert.True(p.twin);
    }

    [Fact]
    public void Night_by_night_it_climbs_until_it_sits_in_the_house()
    {
        var g = In("phone4"); var p = Me(g); Lose(g); var seen = new List<string> { g.TwinLevel(p) }; for (var n = 0; n < 6; n++) { p.body.mode = Mode.Walk; p.body.on = null; Stand(g, "bed"); Assert.True(Do(g, "sleep", "bed").Ok); if (g.TwinLevel(p) != seen[^1]) seen.Add(g.TwinLevel(p)); }
        Assert.Equal(new[] { "stage", "forest", "fronts", "town", "farm" }, seen); var again = new GorgeGame(JsonSerializer.Deserialize<GorgeState>(Text(g.State), Fields)!); again.Join("a", "Άννα"); Stand(again, "bed"); Run(again, .2f); var f = Twin(again); Assert.Equal("farm", f.level); Assert.True((f.at - again.Place.Spot("stove").At).Length < 4f);
        var t = Me(again); t.body.mode = Mode.Walk; Stand(again, "shop"); again.Events.Clear(); Run(again, .5f); Assert.Single(again.Events, e => e.kind == "justHere");
    }

    [Theory, InlineData(true), InlineData(false)]
    public void A_friend_nearby_has_three_seconds_and_alone_one_falls_at_once(bool comes)
    {
        var g = In("phone1"); g.Join("b", "Βασίλης"); var p = Me(g); var o = Me(g, "b"); o.body.At = p.body.At + new P3(1.2f, 0f, 0f); Lose(g); Assert.True(GorgeGame.OnKnee(p.body)); Assert.False(p.twin); Assert.Contains(g.Events, e => e.kind == "kneel"); g.State.foes.Clear(); o.body.breath = 80f; o.body.mode = Mode.Walk; o.body.At = p.body.At + new P3(1.2f, 0f, 0f); Run(g, 1f); Assert.True(GorgeGame.OnKnee(p.body)); Assert.Equal("lift", g.FightOffer("b").Verb);
        if (comes) { Assert.True(Do(g, "lift", key: "b").Ok); Assert.Equal(Mode.Walk, p.body.mode); Assert.InRange(p.body.breath, 30f, 40f); Assert.InRange(o.body.breath, 60f, 95f); Run(g, 3f); Assert.False(p.twin); Assert.Equal("no.lift", Do(g, "lift", key: "b").Key); }
        else { Run(g, 1.5f); Assert.True(GorgeGame.OnKnee(p.body)); Run(g, .8f); Assert.True(p.twin); Assert.Equal(Mode.Walk, p.body.mode); }
        g = In("phone1"); g.Join("b", "Βασίλης"); Me(g, "b").body.At = g.Place.Spot("bed").At; Lose(g); Assert.True(Me(g).twin); // a friend far away changes nothing
    }

    [Fact]
    public void Beaten_with_blows_it_kneels_instead_of_ending()
    {
        var g = In("phone5"); var p = Me(g); Lose(g); Run(g, .1f); g.State.foes.RemoveAll(f => f.kind != GorgeGame.Twin); var f = Twin(g); var fight = new GorgeFighter(g, "a"); for (var t = 0; t < 30 * 120 && f.act != GorgeGame.Kneels; t++) { p.safe = 0f; p.body.breath = 90f; g.Input("a", fight.Next()); g.Step(); g.State.foes.RemoveAll(x => x.kind != GorgeGame.Twin); f = Twin(g); } Assert.Equal(GorgeGame.Kneels, f.act); Assert.True(p.twin);
    }
}

internal static class TwinMarks
{
    /// <summary>Holds the face of a twin that kneels and pulls it off, as a player would.</summary>
    public static void TakeFace(this GorgeGame g, string key = "a") { var p = Me(g, key); p.body.mode = Mode.Walk; p.body.dazed = 0f; p.body.At = g.State.foes.Single(f => f.kind == GorgeGame.Twin && f.of == key).at; Assert.True(Do(g, "face", key: key).Ok); for (var t = 0; t < 90 && p.twin; t++) { g.Input(key, new GorgeInput { hy = MathF.Max(-1f, 1f - t * .05f) }); g.Step(); } }
    public static void Mark_(this GorgeState s, PlayerState p, string way) { s.marks.RemoveAll(m => m.id == "twin.habit." + p.key); s.marks.Add(new MarkState { id = "twin.habit." + p.key, text = new GorgeHabits { Way = way }.Text() }); }
}
