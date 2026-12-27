using System.Diagnostics;
using System.Text.Json;
using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>What is taken, how it is pulled back by hand, and where it lies when it got away.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeTheftTests
{
    private readonly ITestOutputHelper _out; public GorgeTheftTests(ITestOutputHelper o) => _out = o; private const float T = GorgeGame.Tick; private static readonly JsonSerializerOptions Fields = new() { IncludeFields = true };
    private static GorgeGame In(string spot, uint seed = 7) { var g = Alone(seed); Stand(g, spot); Run(g, .1f); g.State.foes.Clear(); g.Events.Clear(); return g; }
    private static FoeState Robbed(GorgeGame g) { var p = Me(g); var f = g.Rouse(GorgeGame.Thief, p.body.At + new P3(1f, 0f, 0f), "a", 40); for (var t = 0; t < 30 * 40 && f.act != "flee"; t++) g.Step(); Assert.Equal("flee", f.act); return f; }
    private static GorgeGame Again(GorgeGame g) { var n = new GorgeGame(JsonSerializer.Deserialize<GorgeState>(Text(g.State), Fields)!); Assert.True(n.Join("a", "Άννα").Ok); return n; }

    // Two hands, one after the other, as slowly or as quickly as asked. With beat every pull waits for it.
    private sealed class Arms
    {
        private float _right = 1f, _left = 0f; private bool _down = true; public GorgeInput Next(float speed) { var d = speed * T; if (_down) { _right = MathF.Max(-1f, _right - d); _left = MathF.Min(1f, _left + d * 2f); if (_right <= -1f) _down = false; } else { _left = MathF.Max(-1f, _left - d); _right = MathF.Min(1f, _right + d * 2f); if (_left <= -1f) _down = true; } return new GorgeInput { hy = _right, ly = _left, left = !_down, loosed = !_down }; }
    }

    [Theory, InlineData("phone1", Sense.Breath, "town"), InlineData("phone2", Sense.Colour, "fronts"), InlineData("phone3", Sense.Sound, "forest"), InlineData("phone4", Sense.Names, "stage"), InlineData("phone5", Sense.Faces, "sea")]
    public void Each_level_takes_its_own_thing_and_what_gets_away_lies_where_its_kind_is_kept(string spot, int sense, string keeps)
    {
        var g = In(spot); var p = Me(g); var f = Robbed(g); Assert.Equal(sense.ToString(), f.has); Assert.Equal(sense, GorgeGame.SenseOf(f.part)); Assert.Equal(new[] { f.part }, g.Missing(p)); Assert.True(GorgeText.Has(GorgeGame.PartName(f.part)));
        f.time = 60f; g.Step(); var lies = Assert.Single(g.Fallen()); Assert.Equal(keeps, lies.Level); Assert.Equal(keeps, g.Place.LevelAt(lies.At).Id); Assert.True(g.Ground.Stand(lies.At.x, lies.At.y, lies.At.z, out _)); Assert.NotNull(new GorgeRoute(g.Place, _ => 0).Find(g.Place.Spot("bed").At, lies.At));
        g = Again(g); p = Me(g); lies = Assert.Single(g.Fallen()); Assert.True(g.Lacks(p, lies.Part)); Assert.False(Do(g, "reclaim").Ok); p.body.At = lies.At; Assert.Equal("reclaim", g.FightOffer("a").Verb); var before = p.body.loss[sense]; Assert.True(Do(g, "reclaim").Ok); Assert.True(p.body.loss[sense] < before - .25f); Assert.Empty(g.Missing(p)); Assert.Empty(g.Fallen());
    }

    [Fact]
    public void Nothing_is_ever_taken_whole_and_at_most_six_things_lie_about()
    {
        var g = In("phone2"); var p = Me(g); for (var i = 0; i < 9; i++) { p.body.At = g.Place.Spot("phone2").At; p.body.mode = Mode.Walk; p.body.breath = 100f; p.safe = 0f; if (i % 3 == 0) p.body.loss[Sense.Colour] = 0.02f; var f = Robbed(g); Assert.True(p.body.loss.Max() <= GorgeGame.MostLost + 1e-4f); f.time = 60f; g.Step(); Assert.True(g.Fallen().Count() <= GorgeGame.MostFallen); }
        Assert.Equal(GorgeGame.MostFallen, g.Fallen().Count()); p.body.loss[Sense.Colour] = 0f; Run(g, 1.2f); Assert.Empty(g.Missing(p)); Assert.Empty(g.Fallen());
    }

    [Fact]
    public void A_letter_is_one_letter_of_the_own_name()
    {
        var g = In("phone4"); var f = Robbed(g); var i = int.Parse(f.part.Split('.')[1]); Assert.InRange(i, 0, 3); Assert.Contains(f.part, g.Missing(Me(g)));
    }

    [Theory, InlineData("phone1"), InlineData("phone2"), InlineData("phone5")]
    public void For_a_moment_it_can_be_snatched_out_of_the_air(string spot)
    {
        var g = In(spot); var p = Me(g); var f = Robbed(g); for (var t = 0; t < 60 && p.body.mode != Mode.Walk; t++) g.Step(); Assert.Equal("snatch", g.FightOffer("a").Verb); Assert.True(Do(g, "snatch").Ok); Assert.All(p.body.loss, l => Assert.InRange(l, 0f, .001f)); Assert.Empty(g.Missing(p)); Assert.Equal("miss", f.act);
        g = In(spot); f = Robbed(g); Run(g, 4.2f); Assert.Equal("no.thread", Do(g, "snatch").Key);
    }

    private static (float seconds, FoeState foe, GorgeGame g) Pull(Func<GorgeGame, float, float> speed, int hands = 1, float most = 15f)
    {
        var g = In("phone1"); var p = Me(g); if (hands > 1) { g.Join("b", "B"); Stand(g, "phone1", "b"); } var f = Robbed(g); foreach (var q in g.State.players) { q.body.breath = 100f; q.body.mode = Mode.Walk; q.body.dazed = 0f; } f.at = p.body.At + new P3(1f, 0f, 0f); if (hands > 1) Me(g, "b").body.At = p.body.At + new P3(1f, 0f, 1f); f.act = "open"; f.time = 0f; g.Events.Clear();
        Assert.Equal("pull", g.FightOffer("a").Verb); Assert.True(Do(g, "pull").Ok); if (hands > 1) Assert.True(Do(g, "pull", key: "b").Ok); var arms = g.State.players.ToDictionary(q => q.key, _ => new Arms()); var t = 0f; for (; t < most && f.act == "tug"; t += T) { foreach (var q in g.State.players) g.Input(q.key, arms[q.key].Next(speed(g, t))); g.Step(); } return (t, f, g);
    }

    [Fact]
    public void Hand_over_hand_brings_it_back_without_a_sound()
    {
        var (seconds, foe, g) = Pull((_, _) => 1.6f); var p = Me(g); _out.WriteLine($"one alone: {seconds:0.0} s, breath left {p.body.breath:0}"); Assert.Null(foe.has); Assert.Equal("miss", foe.act); Assert.InRange(p.body.loss[Sense.Breath], 0f, .001f); Assert.Empty(g.Missing(p)); Assert.Equal(Mode.Walk, p.body.mode); Assert.InRange(seconds, 1f, 8f);
        Assert.DoesNotContain(g.Events, e => e.kind == "loud"); Assert.Contains(g.Events, e => e.kind == "pulled"); var (two, _, h) = Pull((_, _) => 1.6f, 2); _out.WriteLine($"two together: {two:0.0} s"); Assert.True(two < seconds); Assert.All(h.State.players, q => Assert.Equal(Mode.Walk, q.body.mode));
    }

    [Fact]
    public void Whoever_stops_loses_a_little_more()
    {
        var (seconds, foe, g) = Pull((_, t) => t < .8f ? 1.6f : 0f); _out.WriteLine($"torn loose after {seconds:0.0} s"); Assert.Equal("flee", foe.act); Assert.NotNull(foe.has); Assert.InRange(Me(g).body.loss[Sense.Breath], .31f, .37f); Assert.Contains(g.Events, e => e.kind == "tugLost"); Assert.NotEqual(Mode.Led, Me(g).body.mode); Assert.Equal("no.thread", Do(g, "snatch").Key);
    }

    [Fact]
    public void A_pull_that_begins_on_the_beat_is_worth_half_as_much_again()
    {
        float Far(double off) { var g = In("phone5"); var p = Me(g); var f = g.Rouse(GorgeGame.Thief, p.body.At + new P3(1f, 0f, 0f), "a", 40); f.act = "open"; while (Math.Abs(g.PulseOf(p).Off(g.Now) - off) > .03) { f.time = 0f; f.act = "open"; g.Step(); } f.at = p.body.At + new P3(1f, 0f, 0f); Assert.True(Do(g, "pull").Ok); var hand = 1f; for (var t = 0; t < 25; t++) { hand -= 1.6f * T; g.Input("a", new GorgeInput { hy = hand }); g.Step(); } return f.pull; }
        var on = Far(-.03); var off = Far(-1.0); _out.WriteLine($"on the beat {on:0.00} m, beside it {off:0.00} m"); Assert.True(on > off * 1.08f);
    }

    [Fact]
    public void Somebody_else_can_break_the_pull_and_nobody_stays_tied_to_a_foe_that_is_gone()
    {
        var g = In("phone1"); var p = Me(g); var f = g.Rouse(GorgeGame.Thief, p.body.At + new P3(1f, 0f, 0f), "a", 40); f.act = "open"; Assert.True(Do(g, "pull").Ok); var other = g.Rouse(GorgeGame.Thief, p.body.At + new P3(-1f, 0f, 0f), "a", 40); var arms = new Arms(); var got = false; for (var t = 0; t < 30 * 20 && !got; t++) { f.pull = 1f; p.body.breath = 100f; g.Input("a", arms.Next(1.6f)); g.Step(); got = other.has != null; } Assert.True(got); Assert.NotEqual(Mode.Led, p.body.mode);
        g = In("phone1"); p = Me(g); f = g.Rouse(GorgeGame.Thief, p.body.At + new P3(1f, 0f, 0f), "a", 40); f.act = "open"; Assert.True(Do(g, "pull").Ok); g.State.foes.Clear(); Run(g, .1f); Assert.Equal(Mode.Walk, p.body.mode); f = g.Rouse(GorgeGame.Giant, p.body.At + new P3(1f, 0f, 0f)); f.act = "dizzy"; Assert.Equal("no.pull", Do(g, "pull").Key);
        g = In("phone1"); p = Me(g); f = g.Rouse(GorgeGame.Thief, p.body.At + new P3(1f, 0f, 0f), "a", 40); f.act = "open"; Do(g, "pull"); var stood = p.body.At; g = Again(g); Assert.Equal(Mode.Walk, Me(g).body.mode); Assert.True((Me(g).body.At - stood).Length < 1f);
    }

    [Theory, InlineData(1), InlineData(2), InlineData(3)]
    public void Whatever_four_people_do_to_twelve_foes_the_farm_stays_whole(int seed)
    {
        var dice = new Random(seed); var g = new GorgeGame(GorgeGame.Fresh((uint)seed)); var keys = new[] { "a", "b", "c", "d" }; foreach (var k in keys) g.Join(k, "Νίκος " + k); var spots = new[] { "phone0", "phone1", "phone2", "phone3", "phone4", "phone5", "phone6", "desk" }; var kinds = new[] { GorgeGame.Thief, GorgeGame.Thief, GorgeGame.Horn }; var verbs = new[] { "pull", "pull", "snatch", "reclaim", "whistle", "face", "lift" }; var ways = keys.ToDictionary(k => k, _ => default(GorgeInput)); var arms = keys.ToDictionary(k => k, _ => new Arms()); var done = new Dictionary<string, int>();
        for (var t = 0; t < 12000; t++)
        {
            foreach (var k in keys)
            {
                var p = g.Find(k); if (dice.Next(900) == 0 && p.body.mode == Mode.Walk) p.body.At = g.Place.Spot(spots[dice.Next(spots.Length)]).At; if (dice.Next(700) == 0 && p.body.mode == Mode.Walk && g.Fallen().FirstOrDefault() is { Id: not null } x) p.body.At = x.At; if (dice.Next(400) == 0) g.HoldBreath(p); if (dice.Next(400) == 0) g.WearFace(p);
                if (dice.Next(5) == 0) { var v = verbs[dice.Next(verbs.Length)]; if (g.Do(k, new GorgeAct { verb = v }).Ok) done[v] = done.GetValueOrDefault(v) + 1; } if (dice.Next(15) == 0) ways[k] = new GorgeInput { mx = dice.Next(3) - 1, mz = dice.Next(3) - 1, run = dice.Next(2) == 0, jump = dice.Next(9) == 0, strike = dice.Next(2) == 0, raise = dice.Next(4) == 0, yaw = dice.Next(360) }; g.Input(k, p.body.mode == Mode.Led && dice.Next(300) > 0 ? arms[k].Next(1.6f) : ways[k]);
                if (g.State.foes.Count < 12 && dice.Next(60) == 0 && p.body.mode == Mode.Walk && g.Ground.Stand(p.body.x, p.body.y, p.body.z, out _)) g.Rouse(kinds[dice.Next(3)], p.body.At, k);
            }
            g.Step(); g.Events.Clear(); foreach (var p in g.State.players) { Assert.All(p.body.loss, l => Assert.InRange(l, 0f, 1f)); Assert.True(float.IsFinite(p.body.x + p.body.y + p.body.z + p.body.breath) && p.body.breath >= 0f); if (p.body.mode == Mode.Led && p.body.on == "foes/face") Assert.Contains(g.State.foes, f => f.act == GorgeGame.HeldAct && f.of == p.key); else if (p.body.mode == Mode.Led && !GorgeGame.OnKnee(p.body)) Assert.Contains(g.State.foes, f => f.id == GorgeGame.TugOf(p.body)); Assert.True(g.Fallen().Count(x => x.Who == p.key) <= GorgeGame.MostFallen); } foreach (var f in g.State.foes) if (f.act != "gone") Assert.True(g.Ground.Stand(f.at.x, f.at.y, f.at.z, out _), $"{f.kind} {f.act} at {f.at}, tick {t}");
            if (dice.Next(3000) == 0) { var lost = g.State.players.Select(p => string.Join(",", g.Missing(p)) + p.twin).ToArray(); g = new GorgeGame(JsonSerializer.Deserialize<GorgeState>(Text(g.State), Fields)!); foreach (var k in keys) Assert.True(g.Join(k, "Νίκος " + k).Ok); Assert.Empty(g.State.foes); Assert.Equal(lost, g.State.players.Select(p => string.Join(",", g.Missing(p)) + p.twin)); }
        }
        _out.WriteLine(string.Join(" ", done.Select(d => d.Key + ":" + d.Value)) + $", lying about {g.Fallen().Count()}"); Assert.True(done.GetValueOrDefault("pull") > 5 && done.GetValueOrDefault("snatch") > 0 && done.GetValueOrDefault("reclaim") > 0);
    }

    [Fact]
    public void Twelve_foes_and_four_people_cost_little_and_leave_no_garbage()
    {
        double Cost(int foes, out double bytes) { var g = In("phone1"); foreach (var k in "bcd") { g.Join(k.ToString(), k.ToString()); Stand(g, "phone1", k.ToString()); } g.State.marks.Add(new MarkState { id = "road.loaded", n = 99 }); /* no porter passes while it is measured */ for (var i = 0; i < foes; i++) g.Rouse(i % 3 == 0 ? GorgeGame.Horn : GorgeGame.Thief, Me(g).body.At + new P3(MathF.Sin(i) * 2f, 0f, MathF.Cos(i) * 2f), null, 99); void Go(int n) { for (var t = 0; t < n; t++) { foreach (var p in g.State.players) { p.body.breath = 100f; p.safe = 0f; Array.Clear(p.body.loss); if ((p.body.At - g.Place.Spot("phone1").At).Length > 3f) Stand(g, "phone1", p.key); /* a push over the edge would end the fight */ } foreach (var f in g.State.foes) if (f.act == "flee") { f.act = "come"; f.has = f.part = null; } g.Step(); g.Events.Clear(); } Assert.Equal(foes, g.State.foes.Count(f => f.kind != GorgeGame.Twin)); } Go(600); var before = GC.GetAllocatedBytesForCurrentThread(); var clock = Stopwatch.StartNew(); Go(3000); clock.Stop(); bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / 3000.0; return clock.Elapsed.TotalMilliseconds / 3000; }
        var none = Cost(0, out var quiet); var all = Cost(12, out var loud); _out.WriteLine($"{none:0.000} ms without foes, {all:0.000} ms with twelve; {quiet:0} and {loud:0} bytes a step"); Assert.True(all - none < .5, $"{all - none} ms"); Assert.True(loud - quiet < 900, $"{loud - quiet} bytes");
    }
}
