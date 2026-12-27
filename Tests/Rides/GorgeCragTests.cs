using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;

namespace StorybookFarm.Tests.Rides;

/// <summary>Rock under two hands: a thousand random ones up and down, what each kind of hold does, and what the hands may not do.</summary>
public sealed class GorgeCragTests
{
    private const float T = GorgeGame.Tick, X = 900f;
    private readonly ITestOutputHelper _out; public GorgeCragTests(ITestOutputHelper o) => _out = o;

    // A floor at 10, a wall that rises from its middle and a floor on top of it, far from the real gorge.
    private static (GorgeGame g, Body b, Crag c) Wall(float tall, int seed, Hold[] holds = null, float yaw = 0f, float wide = 3f)
    {
        var place = GorgeMap.Build(); var a = yaw * MathF.PI / 180f; P3 At(float far, float y) => new(X + MathF.Sin(a) * far, y, MathF.Cos(a) * far); place.Run("low", At(-6f, 10f), At(-.4f, 10f), 9f, "rock"); place.Run("high", At(.35f, 10f + tall), At(6f, 10f + tall), 9f, "rock");
        var c = place.Rock("wall", new P3(X, 10f, 0f), yaw, wide, tall, seed, holds); var g = new GorgeGame(GorgeGame.Fresh(3), place); g.Join("a", "A"); var b = g.Find("a").body; GorgeAir.Rest(b); b.breath = 100f; b.yaw = yaw; b.At = At(-.7f, 10f); return (g, b, c);
    }
    private static GorgeInput To(float yaw, float side, float up, bool jump = false) { var a = yaw * MathF.PI / 180f; return new GorgeInput { mx = MathF.Cos(a) * side + MathF.Sin(a) * up, mz = -MathF.Sin(a) * side + MathF.Cos(a) * up, up = up, jump = jump }; }
    private static void Go(GorgeGame g, Body b, float seconds, Func<int, GorgeInput> input, Func<bool> until = null) { for (var i = 0; i < seconds / T; i++) { GorgeWalk.Step(g.Ground, b, input(i), 0f, false, T); if (until != null && until()) return; } }
    private static float Apart(Hold a, Hold b) => MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    [Fact]
    public void A_thousand_seeds_all_have_a_way_without_leaps_or_loose_stone()
    {
        for (var seed = 0; seed < 1000; seed++)
        {
            float tall = 3f + seed % 13, wide = 2f + seed % 4; var holds = Crag.Seeded(seed, wide, tall); Assert.InRange(holds.Length, 2, GorgeCrag.Most); Assert.All(holds, h => { Assert.InRange(h.X, -wide * .5f, wide * .5f); Assert.InRange(h.Y, .9f, tall); });
            var reached = new HashSet<int>(Enumerable.Range(0, holds.Length).Where(i => holds[i].Kind != Hold.Loose && holds[i].Y < 1.8f)); var next = new Queue<int>(reached); while (next.Count > 0) { var at = next.Dequeue(); for (var i = 0; i < holds.Length; i++) if (holds[i].Kind != Hold.Loose && Apart(holds[at], holds[i]) <= GorgeCrag.Reach && reached.Add(i)) next.Enqueue(i); }
            Assert.True(reached.Any(i => holds[i].Y > tall - .06f), $"seed {seed}: no way up {tall} m");
        }
    }

    [Fact]
    public void The_automatic_hands_climb_a_thousand_rocks_and_come_down_again()
    {
        var bad = new List<string>(); float slowest = 0f, least = 100f;
        for (var seed = 0; seed < 1000; seed++)
        {
            float tall = 3f + seed % 8, yaw = seed * 37 % 360; var (g, b, c) = Wall(tall, seed, yaw: yaw); Assert.Equal("crag", g.Offer("a")?.Verb); Assert.True(g.Do("a", new GorgeAct { verb = "crag" }).Ok);
            var t = 0f; var low = 100f; Go(g, b, 90f, _ => To(yaw, 0f, 1f), () => { t += T; low = MathF.Min(low, b.breath); return b.mode == Mode.Walk || b.mode == Mode.Air; }); if (b.mode != Mode.Walk || MathF.Abs(b.y - 10f - tall) > .05f) { bad.Add($"seed {seed} up {tall}: {b.mode} at {b.y - 10f:0.0} r{b.gr} l{b.gl} seek {b.seek} breath {b.breath:0}"); continue; }
            slowest = MathF.Max(slowest, t / tall); least = MathF.Min(least, low); b.breath = 100f; var a = yaw * MathF.PI / 180f; b.At = new P3(X + MathF.Sin(a) * .3f, 10f + tall, MathF.Cos(a) * .3f); b.yaw = yaw + 180f; if (!g.Do("a", new GorgeAct { verb = "lower" }).Ok) { bad.Add($"seed {seed}: cannot lower"); continue; }
            Go(g, b, 90f, _ => To(yaw, 0f, -1f), () => b.mode == Mode.Walk || b.mode == Mode.Air); if (b.mode != Mode.Walk || MathF.Abs(b.y - 10f) > .1f) bad.Add($"seed {seed} down {tall}: {b.mode} at {b.y - 10f:0.0} r{b.gr} l{b.gl} seek {b.seek} breath {b.breath:0}");
        }
        _out.WriteLine($"slowest {slowest:0.0} s a metre, least breath {least:0}, bad {bad.Count}"); foreach (var line in bad.Take(20)) _out.WriteLine(line); Assert.Empty(bad);
    }

    // Straight up, half a metre apart, so that the hands can be led by hand.
    private static Hold[] Rungs(string kind, int n = 6) { var h = new Hold[n]; for (var i = 0; i < n; i++) h[i] = new Hold { X = i % 2 == 0 ? -.2f : .2f, Y = 1.3f + i * .4f, Kind = kind }; return h; }

    // One hand holds and the other goes where the player points it, then closes: what a person does with the mouse.
    private static bool Lead(GorgeGame g, Body b, Crag c, bool right, int to, float seconds = 2f)
    {
        var closed = false; for (var i = 0; i < seconds / T; i++)
        {
            var (x, y, _) = c.Of(b.At); y += GorgeCrag.Chest; float ax = (c.Holds[to].X - x) / GorgeCrag.Span, ay = (c.Holds[to].Y - y) / GorgeCrag.Span; var l = MathF.Sqrt(ax * ax + ay * ay); if (l > 1f) { ax /= l; ay /= l; } float hx = right ? b.hx : b.lx, hy = right ? b.hy : b.ly; closed = MathF.Abs(hx - ax) + MathF.Abs(hy - ay) < .12f && l <= 1.05f;
            GorgeWalk.Step(g.Ground, b, new GorgeInput { own = true, hx = right ? ax : b.hx, hy = right ? ay : b.hy, lx = right ? b.lx : ax, ly = right ? b.ly : ay, loosed = right && !closed, left = !right ? closed : true }, 0f, false, T); if ((right ? b.gr : b.gl) == to + 1) return true;
        }
        return false;
    }

    [Fact]
    public void A_person_can_climb_hand_by_hand()
    {
        var (g, b, c) = Wall(3.3f, 0, Rungs(Hold.Firm)); Assert.True(GorgeCrag.Take(g.Ground, b)); var start = b.y; for (var i = 1; i < 6; i++) Assert.True(Lead(g, b, c, i % 2 == 1, i), $"hold {i}: {b.mode} r{b.gr} l{b.gl} at {b.y - 10f:0.00}"); Assert.Equal(Mode.Crag, b.mode); Assert.True(b.y - start > 1.2f, $"{b.y - start}");
        Go(g, b, 1f, _ => new GorgeInput { own = true, loosed = true }); Assert.NotEqual(Mode.Crag, b.mode);
    }

    [Fact]
    public void Loose_stone_goes_after_a_second_and_a_half_and_wet_stone_slips()
    {
        foreach (var kind in new[] { Hold.Loose, Hold.Wet, Hold.Firm })
        {
            var (g, b, _) = Wall(3.3f, 0, Rungs(kind)); Assert.True(GorgeCrag.Take(g.Ground, b)); var t = 0f; Go(g, b, 8f, _ => new GorgeInput { own = true, left = true }, () => { t += T; return b.gr == 0; }); _out.WriteLine($"{kind}: {t:0.0} s");
            if (kind == Hold.Firm) Assert.True(t > 7.9f); else Assert.Equal(kind == Hold.Loose ? GorgeCrag.Crumbles : GorgeCrag.Slips, t, 1); Assert.Equal(kind == Hold.Loose, b.gone != 0);
        }
    }

    [Fact]
    public void An_edge_rests_a_crack_tires_and_straight_arms_cost_less()
    {
        float After(string kind) { var (g, b, _) = Wall(3.3f, 0, new[] { new Hold { X = -.2f, Y = 1.6f, Kind = kind }, new Hold { X = .2f, Y = 1.6f, Kind = kind } }); Assert.True(GorgeCrag.Take(g.Ground, b)); b.breath = 50f; Go(g, b, 5f, _ => new GorgeInput { own = true, left = true }); Assert.Equal(Mode.Crag, b.mode); return b.breath; }
        float firm = After(Hold.Firm), crack = After(Hold.Crack), edge = After(Hold.Edge); _out.WriteLine($"after 5 s: firm {firm:0.0}, crack {crack:0.0}, edge {edge:0.0}"); Assert.True(edge > 60f); Assert.True(firm < 50f && crack < firm); Assert.InRange((50f - crack) / (50f - firm), 1.8f, 2.2f);
    }

    [Fact]
    public void A_throw_reaches_a_hold_that_the_arm_does_not_and_misses_one_too_far()
    {
        foreach (var (far, caught) in new[] { (1.5f, true), (1.8f, true), (2.6f, false) })
        {
            var (g, b, _) = Wall(6f, 0, new[] { new Hold { X = 0f, Y = 1.6f, Kind = Hold.Edge }, new Hold { X = 0f, Y = 1.6f + far } }); Assert.True(GorgeCrag.Take(g.Ground, b)); Go(g, b, 1f, _ => To(0f, 0f, 1f)); Assert.Equal(1, b.gr); GorgeWalk.Step(g.Ground, b, To(0f, 0f, 1f, true), 0f, false, T); Assert.Equal(Mode.Air, b.mode); Go(g, b, 2.5f, _ => default, () => b.mode != Mode.Air); _out.WriteLine($"{far} m: {b.mode} r{b.gr} at {b.y - 10f:0.0}"); Assert.Equal(caught, b.mode == Mode.Crag && b.gr == 2);
        }
    }

    [Fact]
    public void The_throw_is_forgotten_on_the_floor()
    {
        var (g, b, _) = Wall(6f, 0, Rungs(Hold.Firm)); Assert.True(GorgeCrag.Take(g.Ground, b)); GorgeWalk.Step(g.Ground, b, To(0f, 0f, 1f, true), 0f, false, T); b.At = b.At + new P3(0f, 0f, -3f); Go(g, b, 3f, _ => default, () => b.mode == Mode.Walk); Assert.Equal(Mode.Walk, b.mode); b.At = new P3(X, 10f, -.5f); GorgeWalk.Step(g.Ground, b, new GorgeInput { jump = true }, 0f, false, T); Go(g, b, 1f, _ => default, () => b.mode != Mode.Air); Assert.Equal(Mode.Walk, b.mode);
    }

    [Fact]
    public void A_free_hand_rubs_a_wet_hold_dry_and_then_it_holds()
    {
        var (g, b, c) = Wall(3.3f, 0, new[] { new Hold { X = -.2f, Y = 1.6f }, new Hold { X = .3f, Y = 1.7f, Kind = Hold.Wet } }); Assert.True(GorgeCrag.Take(g.Ground, b)); Go(g, b, .5f, _ => new GorgeInput { own = true, left = true }); GorgeInput Rub(int i) { var (x, y, _) = c.Of(b.At); return new GorgeInput { own = true, left = true, loosed = true, hx = (.3f - x) / GorgeCrag.Span + (i % 8 < 4 ? .1f : -.1f), hy = (1.7f - y - GorgeCrag.Chest) / GorgeCrag.Span }; }
        if (b.gl != 1) Assert.True(Lead(g, b, c, false, 0)); var t = 0f; Go(g, b, 4f, Rub, () => { t += T; return b.dry != 0; }); _out.WriteLine($"dry after {t:0.0} s"); Assert.NotEqual(0, b.dry); Assert.True(t < 2.5f); Assert.True(Lead(g, b, c, true, 1)); Go(g, b, 5f, _ => new GorgeInput { own = true, left = true }); Assert.Equal(2, b.gr);
    }

    [Fact]
    public void Whoever_reaches_the_top_leaves_a_rope_for_everybody()
    {
        var (g, b, c) = Wall(5f, 7); Assert.DoesNotContain(g.Place.Climbs, x => x.Id == "wall.rope" && g.Ground.There(x.Shift, x.Variant)); Assert.Equal("crag", g.Offer("a")?.Verb); Assert.True(GorgeCrag.Take(g.Ground, b)); Go(g, b, 30f, _ => To(0f, 0f, 1f), () => b.mode == Mode.Walk); Assert.Equal(15f, b.y, 1);
        Assert.Equal("tie", g.Offer("a")?.Verb); Assert.True(g.Do("a", new GorgeAct { verb = "tie", target = "wall" }).Ok); Assert.False(g.Do("a", new GorgeAct { verb = "tie", target = "wall" }).Ok); var rope = g.Place.Climb("wall.rope"); Assert.True(g.Ground.There(rope.Shift, rope.Variant));
        g.Join("b", "B"); var other = g.Find("b").body; GorgeAir.Rest(other); other.breath = 100f; other.At = rope.Foot; Assert.Equal("climb", g.Offer("b")?.Verb); Assert.True(g.Do("b", new GorgeAct { verb = "climb", target = "wall.rope" }).Ok); Go(g, other, 30f, _ => new GorgeInput { up = 1f }, () => other.mode == Mode.Walk); Assert.Equal(15f, other.y, 1);
        var again = new GorgeGame(g.State, g.Place); Assert.True(again.Ground.There(rope.Shift, rope.Variant));
    }

    [Fact]
    public void A_touched_hold_is_taken_by_the_hand_that_reaches_it_and_one_out_of_reach_is_not()
    {
        var (g, b, c) = Wall(6f, 0, new[] { new Hold { X = -.2f, Y = 1.4f }, new Hold { X = .2f, Y = 1.5f }, new Hold { X = .5f, Y = 2.1f }, new Hold { X = -.4f, Y = 2f }, new Hold { X = 0f, Y = 5f } }); Assert.True(GorgeCrag.Take(g.Ground, b)); Go(g, b, .5f, _ => new GorgeInput()); Assert.Equal((2, 1), (b.gr, b.gl));
        Go(g, b, 1.5f, _ => new GorgeInput { hold = 5 }); Assert.Equal((2, 1), (b.gr, b.gl)); Go(g, b, 1.5f, _ => new GorgeInput { hold = 99 }); Assert.Equal((2, 1), (b.gr, b.gl)); Go(g, b, 1.5f, _ => new GorgeInput { hold = 3 }, () => b.gr == 3); Assert.Equal((3, 1), (b.gr, b.gl)); Go(g, b, 1.5f, _ => new GorgeInput { hold = 4 }, () => b.gl == 4); Assert.Equal((3, 4), (b.gr, b.gl)); Assert.Equal(Mode.Crag, b.mode);
    }

    [Fact]
    public void A_guest_who_repeats_the_same_steps_stands_at_the_same_hold()
    {
        var (g, b, _) = Wall(8f, 12); Assert.True(GorgeCrag.Take(g.Ground, b)); Go(g, b, 3f, _ => To(0f, 0f, 1f)); var other = new Body(); other.Set(b); for (var i = 0; i < 90; i++) { var input = To(0f, i % 30 < 10 ? 1f : 0f, 1f); GorgeWalk.Step(g.Ground, b, input, 3f, false, T); GorgeWalk.Step(g.Ground, other, input, 3f, false, T); } Assert.Equal(b.At, other.At); Assert.Equal((b.gr, b.gl, b.seek, b.gone), (other.gr, other.gl, other.seek, other.gone)); Assert.Equal(b.breath, other.breath);
    }

    [Fact]
    public void Wild_hands_never_break_anything()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var r = new Random(seed); var (g, b, c) = Wall(4f + seed % 6, seed); Assert.True(GorgeCrag.Take(g.Ground, b)); float R() => (float)r.NextDouble() * 2f - 1f;
            for (var i = 0; i < 600; i++) { var was = b.At; var mode = b.mode; GorgeWalk.Step(g.Ground, b, new GorgeInput { own = r.Next(3) > 0, hx = R(), hy = R(), lx = R(), ly = R(), loosed = r.Next(2) == 0, left = r.Next(2) == 0, mx = R(), mz = R(), up = R(), jump = r.Next(60) == 0 }, 0f, false, T); Assert.True(float.IsFinite(b.x + b.y + b.z + b.breath + b.hx + b.ly), $"seed {seed} step {i}"); Assert.InRange(b.breath, 0f, 130f); if (mode == Mode.Crag && b.mode == Mode.Crag) Assert.True((b.At - was).Length < .15f, $"seed {seed} step {i}: jumped {(b.At - was).Length}"); if (b.mode == Mode.Walk) GorgeCrag.Take(g.Ground, b); }
        }
    }
}
