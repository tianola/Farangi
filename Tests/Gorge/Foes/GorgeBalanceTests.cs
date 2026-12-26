using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>What a stroke of the hand does to a foe: where it goes, when it opens, what it drops, and what the one who struck pays.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeBalanceTests
{
    private readonly ITestOutputHelper _out; public GorgeBalanceTests(ITestOutputHelper o) => _out = o; private const float T = GorgeGame.Tick;
    private static (GorgeGame g, PlayerState p, FoeState f) Face(string spot = "phone1", float gap = 1.4f)
    {
        var g = Alone(7); Stand(g, spot); Run(g, .1f); g.State.foes.Clear(); g.Events.Clear(); var p = Me(g); p.body.mode = Mode.Walk; p.body.breath = 100f; var f = g.Rouse(GorgeGame.Thief, p.body.At + new P3(0f, 0f, gap), "a", 40); f.act = "listen"; return (g, p, f);
    }
    // Carries the hand from one side to the other so that the head passes on the beat, looking north. The foe stands still meanwhile.
    private static (float x, float z) Stroke(GorgeGame g, FoeState f, float x0, float y0, float x1, float y1, bool good = true)
    {
        var p = Me(g); var at = f.at; var act = f.act; var lean = f.lean; const float early = .135f; for (var t = 0; t < 400; t++) { var off = g.PulseOf(p).Off(g.Now + early); if (MathF.Abs(good ? off : MathF.Abs(off) - g.PulseOf(p).Turn / 2f) <= T * .6f && p.body.swing <= 0f) break; Step(new GorgeInput { holds = true, hx = x0, hy = y0 }); }
        var began = g.Events.Count; for (var t = 1; t <= 12 && !g.Events.Skip(began).Any(e => e.kind is "strong" or "weak" or "swing" or "beat"); t++) { var k = MathF.Min(1f, t * T / .16f); Step(new GorgeInput { holds = true, hx = x0 + (x1 - x0) * k, hy = y0 + (y1 - y0) * k, at = g.State.clock }); }
        return (f.at.x - at.x, f.at.z - at.z);
        void Step(GorgeInput i) { i.yaw = 0f; var struck = f.act == "hurt" || f.act == "open" || f.act == "gone" || f.life < 40; if (!struck) { f.act = act; f.time = 0f; f.at = at; f.lean = lean; } g.Input("a", i); g.Step(); if (!struck && f.life == 40 && f.act != "gone") { f.act = act; f.at = at; } }
    }

    [Fact]
    public void A_foe_goes_where_the_hand_went()
    {
        var (g, _, f) = Face(); var right = Stroke(g, f, -.9f, 0f, .9f, 0f); (g, _, f) = Face(); var left = Stroke(g, f, .9f, 0f, -.9f, 0f); (g, _, f) = Face(); var thrust = Stroke(g, f, 0f, 0f, 0f, 1f); (g, _, f) = Face(); var over = Stroke(g, f, 0f, .9f, 0f, -.9f);
        _out.WriteLine($"right {right}, left {left}, thrust {thrust}, over {over}"); Assert.True(right.x > .3f); Assert.True(left.x < -.3f); Assert.True(thrust.z > .4f && MathF.Abs(thrust.x) < .1f); Assert.True(over.z < thrust.z);
    }

    [Fact]
    public void Good_blows_tip_it_until_it_opens_and_it_steadies_when_left_alone()
    {
        var (g, _, f) = Face(); Stroke(g, f, -.9f, 0f, .9f, 0f); Assert.InRange(f.lean, .4f, .99f); Assert.Equal("hurt", f.act); var before = f.lean; Run(g, 1f); Assert.True(f.lean < before - .2f);
        (g, _, f) = Face(); Stroke(g, f, -.9f, 0f, .9f, 0f, false); Assert.True(f.lean < .4f); (g, var p, f) = Face(); f.lean = .6f; Stroke(g, f, 0f, .9f, 0f, -.9f); Assert.Equal("open", f.act); Assert.Equal("pull", g.FightOffer("a").Verb);
    }

    [Fact]
    public void A_blow_from_below_knocks_out_what_it_carries_and_it_lies_there()
    {
        var (g, p, f) = Face(); p.body.loss[Sense.Breath] = .3f; f.has = "0"; f.took = .3f; f.part = "breath"; Stroke(g, f, 0f, -.9f, 0f, .9f); Assert.Null(f.has); var lies = Assert.Single(g.Fallen()); Assert.Equal("breath", lies.Part); Assert.True(P3.Flat(lies.At, p.body.At) < 4f); Assert.True(p.body.swing > .5f);
        p.body.At = lies.At; Assert.True(Do(g, "reclaim").Ok); Assert.Empty(g.Fallen()); Assert.True(p.body.loss[Sense.Breath] < .05f);
    }

    [Fact]
    public void A_miss_from_above_sticks_in_the_floor()
    {
        var (g, p, f) = Face(gap: 6f); Stroke(g, f, 0f, .9f, 0f, -.9f); Assert.Contains(g.Events, e => e.kind == "stuckIn"); Assert.True(p.body.swing > .7f); (g, p, f) = Face(gap: 6f); Stroke(g, f, -.9f, 0f, .9f, 0f); Assert.DoesNotContain(g.Events, e => e.kind == "stuckIn"); Assert.True(p.body.swing < .4f);
    }

    [Fact]
    public void Over_an_edge_it_catches_hold_and_what_it_held_is_lost_to_the_deep()
    {
        var tried = 0; var fell = 0; foreach (var spot in new[] { "phone1", "phone2", "phone3", "phone4", "phone5" })
        {
            var (g, p, f) = Face(spot); var c = p.body.At; for (var x = -14f; x <= 14f; x += .5f) for (var z = -14f; z <= 14f && fell < 8; z += .5f)
            {
                if (!g.Ground.Stand(c.x + x, c.y, c.z + z, out var y) || !g.Ground.Stand(c.x + x, y, c.z + z - 1.3f, out var py) || MathF.Abs(py - y) > .3f || g.Ground.Stand(c.x + x, y, c.z + z + .7f, out _) || g.Ground.Stand(c.x + x, y, c.z + z + 1.2f, out _) || !g.Ground.Air(c.x + x, y, c.z + z + .7f)) continue;
                tried++; (g, p, f) = Face(spot); p.body.At = new P3(c.x + x, py, c.z + z - 1.3f); f.at = new P3(c.x + x, y, c.z + z); f.level = null; f.has = "0"; f.took = .2f; f.part = "breath"; p.body.loss[0] = .2f; Stroke(g, f, 0f, 0f, 0f, 1f); if (!g.Events.Any(e => e.kind == "foeClings")) continue; fell++; Assert.Equal("clings", f.act); Assert.True(f.at.y < y - .8f); Assert.Equal("town", Assert.Single(g.Fallen()).Level); Run(g, 5f); Assert.NotEqual("clings", f.act); Assert.True(MathF.Abs(f.at.y - y) < .6f, $"came back at {f.at.y - y}");
            }
        }
        _out.WriteLine($"{fell} of {tried}"); Assert.True(fell > 0);
    }

    [Fact]
    public void A_friend_hears_where_the_head_is_and_guesses_the_same_blow()
    {
        var s = new GorgeSwing(); s.Rest(-.9f, .1f); for (var t = 1; t < 4; t++) s.Step(GorgeTool.Hoe, -.9f + t * .4f, 0f, T, out _); Assert.True(GorgeSwing.Read(s.Text(), out var r)); Assert.True(s.Text().Length < 70, s.Text()); Assert.Equal(s.x, r.x, 2); Assert.Equal(s.vx, r.vx, 1);
        for (var t = 4; t < 10; t++) Assert.Equal(s.Step(GorgeTool.Hoe, .9f, 0f, T, out var a), r.Step(GorgeTool.Hoe, .9f, 0f, T, out var b) && a.Way == b.Way);
        foreach (var bad in new[] { null, "", "1 2", "a b c d e f g h i", "NaN 0 0 0 0 0 0 0 0", "1e30 0 0 0 0 0 0 0 0", new string('1', 200) }) Assert.False(GorgeSwing.Read(bad!, out _));
    }
}
