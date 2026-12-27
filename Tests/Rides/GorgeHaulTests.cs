using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;

namespace StorybookFarm.Tests.Rides;

/// <summary>Hand over hand: every rope and ladder of the map up and down, with the hands taking turns by themselves and with hands that somebody leads.</summary>
public sealed class GorgeHaulTests
{
    private const float T = GorgeGame.Tick;
    private readonly ITestOutputHelper _out; public GorgeHaulTests(ITestOutputHelper o) => _out = o;

    private static GorgeGame Alone(GorgePlace place = null) { var g = new GorgeGame(GorgeGame.Fresh(3), place ?? GorgeMap.Build()); g.Join("a", "A"); return g; }
    private static Body On(GorgeGame g, Climb c, bool low) { var b = g.Find("a").body; GorgeAir.Rest(b); b.breath = 100f; b.At = low ? c.Foot : c.Head; Assert.True(GorgeWalk.Hold(g.Ground, b, c)); return b; }
    // A rope of its own far from the gorge, with a floor under it and nothing around.
    private static (GorgeGame g, Climb c) Rope(float tall, string kind = "rope") { var place = GorgeMap.Build(); place.Flat("under", 890f, -10f, 910f, 10f, 10f, "rock"); place.Rope("own", new P3(900f, 10f, 0f), new P3(900f, 10f + tall, 0f), kind); return (Alone(place), place.Climb("own")); }

    /// <summary>What a person does with the mouse: it goes down and up without a pause, and the buttons change over at both ends.</summary>
    private sealed class Hands
    {
        private float _at = 1f; private int _way = -1; private readonly float _pace; private readonly int _climbs;
        public Hands(int climbs, float pace) { _climbs = climbs; _pace = pace; }
        public GorgeInput Next()
        {
            _at += _way * _pace * T; if (_at <= -.62f && _way < 0) _way = 1; else if (_at >= .62f && _way > 0) _way = -1; var right = _way < 0 == _climbs > 0; float middle = .28f; return new GorgeInput { own = true, loosed = !right, left = !right, hy = middle + _at * .55f, ly = middle - _at * .55f };
        }
    }

    [Fact]
    public void Every_rope_and_ladder_is_climbed_as_fast_as_ever_and_by_led_hands_nearly_so()
    {
        var g = Alone(); var worst = 0f; foreach (var c in g.Place.Climbs)
        {
            var ground = new GorgeGround(g.Place, _ => c.Variant); var ladder = c.Kind != "rope";
            foreach (var way in new[] { 1, -1 })
            {
                var speed = way > 0 ? ladder ? GorgeWalk.LadderUp : GorgeWalk.RopeUp : ladder ? GorgeWalk.LadderDown : GorgeWalk.RopeDown; var usual = c.Tall / speed; float By(Func<GorgeInput> next)
                {
                    var b = new Body { breath = 100f, At = way > 0 ? c.Foot : c.Head }; Assert.True(GorgeWalk.Hold(ground, b, c)); var t = 0f; while (b.mode == Mode.Climb && t < 200f) { b.breath = 100f; GorgeWalk.Step(ground, b, next(), 0f, false, T); Assert.False(b.slipping, $"{c.Id} {way} slips at {b.along:0.0} of {c.Tall:0.0}"); t += T; } Assert.Equal(Mode.Walk, b.mode); Assert.True((b.At - (way > 0 ? c.Head : c.Foot)).Length < .01f, c.Id); return t;
                }
                var alone = By(() => new GorgeInput { up = way }); var hands = new Hands(way, ladder && way < 0 ? 3.6f : 2.8f); var led = By(hands.Next); Assert.InRange(alone, usual * .9f - .2f, usual * 1.06f + .2f); worst = MathF.Max(worst, led / usual); Assert.True(led < usual * 1.2f + .8f, $"{c.Id} {way}: {led:0.0} s by led hands, {usual:0.0} s before");
            }
        }
        _out.WriteLine($"{g.Place.Climbs.Count} ropes and ladders, led hands need at most {worst:0.00} of the time");
    }

    [Fact]
    public void An_even_rhythm_is_quicker_than_an_uneven_one_and_haste_finds_nothing()
    {
        float Won(Func<int, float> pace) { var (g, c) = Rope(40f); var b = On(g, c, true); var hands = 1f; var way = -1; var n = 0; for (var i = 0; i < 20 / T; i++) { b.breath = 100f; hands += way * pace(n) * T; if (hands <= -.62f && way < 0 || hands >= .62f && way > 0) { way = -way; n++; } var right = way < 0; GorgeWalk.Step(g.Ground, b, new GorgeInput { own = true, loosed = !right, left = !right, hy = .28f + hands * .55f, ly = .28f - hands * .55f }, 0f, false, T); if (b.slipping) return -b.slid; } return b.along; }
        var even = Won(_ => 2.7f); var uneven = Won(n => n % 2 == 0 ? 4.2f : 1.7f); var hurried = Won(_ => 9f); _out.WriteLine($"in 20 s: even {even:0.0} m, uneven {uneven:0.0} m, hurried {hurried:0.0} m"); Assert.True(even > uneven * 1.1f); Assert.True(hurried < uneven);
    }

    [Fact]
    public void Each_hand_tires_on_its_own_and_rests_while_it_is_open()
    {
        var (g, c) = Rope(20f); var b = On(g, c, true); b.along = 10f; var one = new GorgeInput { own = true, hy = .6f, ly = 0f }; for (var i = 0; i < 12 / T; i++) { b.breath = 100f; GorgeWalk.Step(g.Ground, b, one, 0f, false, T); } Assert.InRange(b.tr, .4f, .6f); Assert.Equal(0f, b.tl); Assert.Equal((1, 0), (b.gr, b.gl));
        for (var i = 0; i < 4 / T; i++) { b.breath = 100f; GorgeWalk.Step(g.Ground, b, new GorgeInput { own = true, loosed = true, left = true, ly = 0f }, 0f, false, T); } Assert.Equal(0f, b.tr); Assert.InRange(b.tl, .1f, .25f); Assert.False(b.slipping);
        for (var i = 0; i < 30 / T && !b.slipping; i++) { b.breath = 100f; GorgeWalk.Step(g.Ground, b, one, 0f, false, T); } Assert.True(b.slipping);
    }

    [Fact]
    public void Two_open_hands_slide_and_one_that_closes_stops_it_for_a_price()
    {
        var (g, c) = Rope(20f); var b = On(g, c, true); b.along = 15f; var open = new GorgeInput { own = true, loosed = true }; for (var i = 0; i < 20; i++) GorgeWalk.Step(g.Ground, b, open, 0f, false, T); Assert.True(b.slipping); Assert.InRange(b.along, 11.5f, 14f); var breath = b.breath; var at = b.along;
        for (var i = 0; i < 6; i++) GorgeWalk.Step(g.Ground, b, new GorgeInput { own = true, hy = .4f }, 0f, false, T); Assert.False(b.slipping); Assert.Equal(at, b.along, 0); Assert.True(b.breath < breath - 5f);
        var (l, d) = Rope(20f, "ladder"); var feet = On(l, d, true); feet.along = 10f; for (var i = 0; i < 60; i++) GorgeWalk.Step(l.Ground, feet, open, 0f, false, T); Assert.Equal(10f, feet.along, 2); Assert.False(feet.slipping);
        for (var i = 0; i < 30; i++) GorgeWalk.Step(l.Ground, feet, new GorgeInput { up = -1f, run = true }, 0f, false, T); Assert.InRange(feet.along, 6.5f, 7.1f);
    }

    [Fact]
    public void A_swing_grows_with_the_weight_and_carries_three_metres_off_the_rope()
    {
        var (g, c) = Rope(12f); var b = On(g, c, true); b.along = 5f; var most = 0f; for (var i = 0; i < 16 / T; i++) { b.breath = 100f; var way = b.vx >= 0f ? 1f : -1f; GorgeWalk.Step(g.Ground, b, new GorgeInput { mx = way }, 0f, false, T); most = MathF.Max(most, MathF.Abs(b.sx)); } _out.WriteLine($"swings {most:0.0} m out"); Assert.InRange(most, 1.6f, GorgeHaul.Most + .01f);
        for (var i = 0; i < 200 && !(b.vx > 2f && b.sx > -.2f && b.sx < .6f); i++) GorgeWalk.Step(g.Ground, b, new GorgeInput { mx = b.vx >= 0f ? 1f : -1f }, 0f, false, T); var from = b.At; GorgeWalk.Step(g.Ground, b, new GorgeInput { mx = 1f, jump = true }, 0f, false, T); Assert.Equal(Mode.Air, b.mode); for (var i = 0; i < 200 && b.mode == Mode.Air; i++) GorgeWalk.Step(g.Ground, b, new GorgeInput { mx = 1f }, 0f, false, T); Assert.Equal(Mode.Walk, b.mode); _out.WriteLine($"flies {b.x - from.x:0.0} m, falls {from.y - b.y:0.0} m"); Assert.True(b.x - from.x > 3f);
        var still = On(g, c, true); still.along = 5f; still.sx = 1.5f; for (var i = 0; i < 40 / T; i++) { still.breath = 100f; GorgeWalk.Step(g.Ground, still, default, 0f, false, T); } Assert.Equal(0f, still.sx);
    }

    [Fact]
    public void Nobody_swings_or_leaps_from_a_rope_into_something_solid()
    {
        var g = Alone(); var r = new Random(5); foreach (var c in g.Place.Climbs.Where(c => c.Kind == "rope" && g.Ground.There(c.Shift, c.Variant))) for (var n = 0; n < 40; n++)
        {
            var b = On(g, c, true); b.along = .5f + (float)r.NextDouble() * (c.Tall - 1f); var a = r.NextDouble() * 6.283; float dx = (float)Math.Sin(a), dz = (float)Math.Cos(a); var inside = false; for (var i = 0; i < 6 / T && b.mode == Mode.Climb; i++) { b.breath = 100f; var s = b.vx * dx + b.vz * dz >= 0f ? 1f : -1f; GorgeWalk.Step(g.Ground, b, new GorgeInput { mx = dx * s, mz = dz * s, up = i % 60 < 20 ? 1f : 0f }, 0f, false, T); if (b.sx != 0f || b.sz != 0f) inside |= g.Ground.Into(b.x, b.y + .9f, b.z) != null; } Assert.False(inside, c.Id);
            if (b.mode != Mode.Climb) continue; GorgeWalk.Step(g.Ground, b, new GorgeInput { mx = dx, mz = dz, jump = true }, 0f, false, T); for (var i = 0; i < 20 / T && b.mode != Mode.Walk; i++) GorgeWalk.Step(g.Ground, b, new GorgeInput { mx = dx, mz = dz }, 0f, false, T); Assert.Equal(Mode.Walk, b.mode); Assert.True(g.Ground.Stand(b.x, b.y, b.z, out _), $"{c.Id} ends at {b.At}");
        }
    }

    [Fact]
    public void A_guest_who_repeats_the_same_steps_hangs_at_the_same_place()
    {
        var (g, c) = Rope(12f); var b = On(g, c, true); b.along = 5f; var hands = new Hands(1, 2.6f); GorgeInput Next(int i) { var n = hands.Next(); n.mx = i % 50 < 25 ? 1f : -1f; return n; } for (var i = 0; i < 40; i++) GorgeWalk.Step(g.Ground, b, Next(i), 3f, false, T); var other = new Body(); other.Set(b); for (var i = 0; i < 90; i++) { var n = Next(i); GorgeWalk.Step(g.Ground, b, n, 3f, false, T); GorgeWalk.Step(g.Ground, other, n, 3f, false, T); } Assert.Equal(b.At, other.At); Assert.Equal((b.gr, b.gl, b.tr, b.tact), (other.gr, other.gl, other.tr, other.tact));
    }

    [Fact]
    public void A_friend_who_pulls_the_rope_taut_carries_more_than_one_who_only_holds_it_and_stops_a_fall_at_once()
    {
        (float left, float fell, float friend) Climb(bool holds, bool taut)
        {
            var g = new GorgeGame(GorgeGame.Fresh(3)); g.Join("a", "A"); g.Join("b", "B"); var c = g.Place.Climb("rope1"); var a = g.Find("a"); var b = g.Find("b"); a.body.At = c.Foot; b.body.At = c.Head; a.body.breath = b.body.breath = 100f; Assert.True(GorgeWalk.Hold(g.Ground, a.body, c)); if (holds) Assert.True(g.Do("b", new GorgeAct { verb = "holdRope", target = c.Id }).Ok);
            var n = 0; void Go(float up) { g.State.foes.Clear(); n++; g.Input("a", new GorgeInput { seq = n, up = up }); g.Input("b", new GorgeInput { seq = n, own = taut }); g.Step(); } for (var i = 0; i < 90; i++) Go(1f); var left = a.body.breath; a.body.along = 6f; a.body.breath = 0f; Go(1f); Go(0f); var from = a.body.along; var low = from; for (var i = 0; i < 45 && a.body.mode == Mode.Climb && a.body.slipping; i++) { Go(0f); low = a.body.along; } return (left, from - low, b.body.breath);
        }
        var alone = Climb(false, false); var slack = Climb(true, false); var pulled = Climb(true, true); Assert.True(alone.left < slack.left && slack.left < pulled.left, $"{alone} {slack} {pulled}"); Assert.True(pulled.fell < .6f && pulled.fell < slack.fell && slack.fell < alone.fell, $"{alone} {slack} {pulled}"); Assert.True(pulled.friend < 95f && slack.friend > 99f, $"{slack} {pulled}");
    }
}
