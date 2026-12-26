using System.Text.Json;
using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Whoever goes over an edge comes to an end below: in the next level, once somebody is there. And the two choices for hands and ears that need more time.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgePlungeTests
{
    private readonly ITestOutputHelper _out; public GorgePlungeTests(ITestOutputHelper o) => _out = o; private const float T = GorgeGame.Tick; private static readonly JsonSerializerOptions Fields = new() { IncludeFields = true };
    private static readonly (string spot, string level, string below)[] Ways = { ("phone1", "town", "fronts"), ("phone2", "fronts", "forest"), ("phone3", "forest", "stage"), ("phone4", "stage", "sea"), ("phone5", "sea", "bottom") };

    // On an edge, looking north over it, with the foe between. Null where a level has no such place near its telephone.
    private static (GorgeGame g, PlayerState p, FoeState f, P3 edge)? Edge(string spot, string? open, string kind = GorgeGame.Thief)
    {
        var g = Alone(7); Stand(g, spot); Run(g, .1f); var p = Me(g); var c = p.body.At; g.State.flags.RemoveAll(s => s.StartsWith("seen.")); if (open != null) g.State.Flag("seen." + open);
        for (var x = -14f; x <= 14f; x += .5f) for (var z = -14f; z <= 14f; z += .5f)
        {
            if (!g.Ground.Stand(c.x + x, c.y, c.z + z, out var y) || !g.Ground.Stand(c.x + x, y, c.z + z - 1.3f, out var py) || MathF.Abs(py - y) > .3f) continue; var open_ = true; for (var a = .6f; a < 1.6f; a += .2f) open_ &= !g.Ground.Stand(c.x + x, y, c.z + z + a, out _) && g.Ground.Air(c.x + x, y, c.z + z + a) && !g.Ground.Blocked(c.x + x, y, c.z + z + a) && !g.Ground.Land(c.x + x, y, y - 2.5f, c.z + z + a, out _); if (!open_) continue;
            g.State.foes.Clear(); g.Events.Clear(); p.body.mode = Mode.Walk; p.body.At = new P3(c.x + x, py, c.z + z - 1.3f); p.body.breath = 100f; p.body.dazed = p.body.swing = 0f; p.safe = 0f; var edge = new P3(c.x + x, y, c.z + z); var f = g.Rouse(kind, edge, "a", 40); f.act = "listen"; if (Push(g, f, edge)) return (g, p, f, edge);
        }
        return null;
    }
    // The whole stroke that one press makes, straight ahead, pressed on the beat.
    private static bool Push(GorgeGame g, FoeState f, P3 edge)
    {
        var p = Me(g); for (var t = 0; t < 400 && MathF.Abs(g.PulseOf(p).Off(g.Now + T)) > T * .6f; t++) { f.act = "listen"; f.time = 0f; f.at = edge; g.Input("a", new GorgeInput()); g.Step(); }
        var at = g.State.clock + T; for (var s = 0f; GorgeStroke.Hand(Swung.Thrust, s, out var x, out var y); s += T) { if (f.life == 40 && f.act != "clings" && f.act != "gone") { f.act = "listen"; f.time = 0f; f.at = edge; } g.Input("a", new GorgeInput { holds = true, hx = x, hy = y, at = at }); g.Step(); if (g.Events.Any(e => e.kind is "foeOver" or "foeClings")) return true; }
        return false;
    }

    [Fact]
    public void Where_nobody_has_been_it_hangs_on_and_a_second_blow_sends_it_there()
    {
        var found = 0; foreach (var (spot, level, below) in Ways)
        {
            if (Edge(spot, null) is not var (g, p, f, edge)) { _out.WriteLine(spot + " has no edge"); continue; } found++; Assert.Equal("clings", f.act); Assert.Equal(level, f.level); Assert.DoesNotContain(g.State.marks, m => m.id.StartsWith("below."));
            p.body.swing = 0f; p.body.breath = 90f; for (var t = 0; t < 200 && f.act == "clings"; t++) { p.body.dazed = 0f; var on = MathF.Abs(g.PulseOf(p).Off(g.Now + T)) < .08f; g.Input("a", new GorgeInput { strike = on, at = g.State.clock + T }); g.Step(); }
            Assert.True("gone" == f.act, $"{spot}: {f.act}, {f.level}, {string.Join(",", g.Events.Select(e => e.kind))}"); var mark = Assert.Single(g.State.marks, m => m.id.StartsWith("below.")); Assert.Equal($"thief|{below}|a", mark.text); Assert.False(g.State.Has("seen." + below));
        }
        Assert.True(found >= 2, $"only {found} edges");
    }

    [Fact]
    public void In_a_level_that_is_open_it_waits_and_knows_who_it_was()
    {
        var found = 0; foreach (var (spot, _, below) in Ways)
        {
            if (Edge(spot, below) is not var (g, p, f, _)) continue; found++; Assert.True("gone" == f.act, $"{spot}: {f.act}, {f.level}, {string.Join(",", g.State.flags)}"); Assert.Single(g.State.marks, m => m.id.StartsWith("below."));
            g = new GorgeGame(JsonSerializer.Deserialize<GorgeState>(Text(g.State), Fields)!); Assert.True(g.Join("a", "Άννα").Ok); p = Me(g); // it waits through a night outside the game too
            var there = g.Place.Spots.First(s => g.Place.LevelAt(s.At)?.Id == below && !GorgeMap.Party(s.At) && g.Ground.Stand(s.At.x, s.At.y, s.At.z, out _)); Run(g, 4f); p.body.mode = Mode.Walk; p.body.At = there.At; p.body.even = there.At.y; for (var t = 0; t < 30 * 10; t++) { p.body.At = there.At; g.Step(); } Assert.DoesNotContain(g.State.foes, x => x.kind == GorgeGame.Thief && !x.ghost);
            FoeState? came = null; for (var t = 0; t < 30 * 40 && came == null; t++) { p.body.At = there.At; g.Step(); came = g.State.foes.Find(x => x.kind == GorgeGame.Thief && !x.ghost); } Assert.NotNull(came); Assert.Equal("a", came!.of); Assert.Equal(below, came.level); Assert.Equal(3, came.life); Assert.Contains(g.Events, e => e.kind == "foeBelow" && e.who == "a"); Assert.DoesNotContain(g.State.marks, m => m.id.StartsWith("below."));
        }
        Assert.True(found >= 2, $"only {found} edges");
    }

    [Fact]
    public void Three_wait_below_at_the_most_and_what_lives_by_the_desk_does_not()
    {
        {
            var on = Ways.Select(w => Edge(w.spot, w.below)).FirstOrDefault(e => e != null); Assert.NotNull(on); var (g, p, _, edge) = on!.Value; for (var i = 0; i < 5; i++) { p.body.swing = p.body.dazed = 0f; p.body.breath = 90f; var f = g.Rouse(GorgeGame.Thief, edge, "a", 40); g.Events.Clear(); Assert.True(Push(g, f, edge)); } Assert.Equal(GorgeGame.MostBelow, g.State.marks.Count(m => m.id.StartsWith("below.")));
            g.State.marks.RemoveAll(m => m.id.StartsWith("below.")); p.body.swing = p.body.dazed = 0f; p.body.breath = 90f; var hand = g.Rouse(GorgeGame.Hand, edge, "a", 40); g.Events.Clear(); Assert.True(Push(g, hand, edge)); Assert.DoesNotContain(g.State.marks, m => m.id.StartsWith("below."));
        }
    }

    [Fact]
    public void One_press_makes_a_whole_stroke_towards_where_one_looks()
    {
        foreach (var (aside, pitch, way) in new[] { (30f, 8f, Swung.Right), (-30f, 8f, Swung.Left), (0f, 8f, Swung.Thrust), (3f, 40f, Swung.Over), (-3f, -20f, Swung.Under), (160f, 8f, Swung.Thrust) })
        {
            Assert.Equal(way, GorgeStroke.Toward(aside, pitch)); var arm = new GorgeSwing(); var blows = new List<GorgeBlow>(); var first = true; var landed = 0f; for (var s = 0f; GorgeStroke.Hand(way, s, out var x, out var y); s += T) { if (first) { arm.Rest(x, y); first = false; continue; } if (arm.Step(GorgeTool.Hoe, x, y, T, out var b)) { blows.Add(b); landed = s; } }
            var blow = Assert.Single(blows); Assert.Equal(way, blow.Way); Assert.InRange(blow.Push, .6f, 1.5f); Assert.InRange(landed, .06f, .3f);
        }
    }

    [Fact]
    public void Whoever_asks_gets_more_time_and_nobody_else_does()
    {
        foreach (var every in new[] { GorgeGame.PartyBeat, .8f, 1f, 1.2f, 1.5f, 2.4f, 4f }) foreach (var tuned in new[] { false, true }) { var pulse = new GorgePulse(every); Assert.True(pulse.Eased(tuned) >= pulse.Window(tuned) + .02f, $"{every} {tuned}"); Assert.True(pulse.Eased(tuned) < every * .4f, $"{every}: every blow would be right"); }
        var g = Alone(3); Assert.True(g.Join("b", "Βάσω").Ok); Stand(g, "phone1"); var a = Me(g); var other = g.Find("b"); other.body.At = a.body.At; other.body.mode = Mode.Walk; g.Input("a", new GorgeInput { wide = true }); g.Input("b", new GorgeInput()); g.Step(); g.Step(); var pulseHere = g.PulseOf(a); int mine = 0, theirs = 0; for (var n = 0; n < 4000; n++) { var at = 5000.0 + n * .013; if (g.OnBeat(a, at)) mine++; if (g.OnBeat(other, at)) theirs++; } _out.WriteLine($"{mine} and {theirs} of 4000"); Assert.True(mine > theirs * 1.3f); Assert.True(mine < 3200);
    }

    [Fact]
    public void A_guest_with_more_time_judges_like_the_host()
    {
        var host = Alone(); Stand(host, "phone2"); var guest = new GorgeGame(GorgeGame.Fresh(99)); guest.Join("a", "Άννα"); Stand(guest, "phone2"); guest.State.day = host.State.day; var i = new GorgeInput { wide = true }; host.Input("a", i); host.Step(); guest.Foresee(Me(guest), i); for (var n = 0; n < 500; n++) { var at = 3000.0 + n * .031; Assert.Equal(host.OnBeat(Me(host), at), guest.OnBeat(Me(guest), at)); }
    }
}
