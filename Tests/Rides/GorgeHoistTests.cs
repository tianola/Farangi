using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Rides;

public sealed class GorgeHoistTests
{
    private const float T = GorgeGame.Tick;
    private static GorgeGame Farm(string hoist) { var g = new GorgeGame(GorgeGame.Fresh(3)); g.Join("a", "Άννα"); g.Find("a").body.At = g.Place.Spot(hoist).At; GorgeItems.Add(g.Find("a").basket, "onion", 2); g.Step(); return g; }
    private static GorgeReply Do(GorgeGame g, string verb, string target, string? item = null) => g.Do("a", new GorgeAct { verb = verb, target = target, item = item, n = 1 });

    // Pulls hand under hand until the weight hangs this high. Gives back the seconds.
    private static float Pull(GorgeGame g, string hoist, float share)
    {
        var rope = g.Place.Grip(GorgeHoist.Rope(hoist)); var b = g.Find("a").body; b.At = rope.At; b.breath = 100f; g.Step(); var r = Do(g, "grip", rope.Id); Assert.True(r.Ok, r.Key); var t = 0f; for (; t < 60f && g.Turned(rope.Id) < share && b.mode == Mode.Grip; t += T) { g.State.foes.Clear(); g.State.clock = 500f; var (x, y) = GorgeHand.Steady(rope, g.GripOf(rope.Id), 1, b.hy, T); g.Input("a", new GorgeInput { seq = (int)MathF.Round(t / T) + 1, hx = x, hy = y }); g.Step(); } Do(g, "letGo", rope.Id); return t;
    }

    public static TheoryData<string> Hoists() { var d = new TheoryData<string>(); foreach (var s in GorgeMap.Place.Kind("hoist")) d.Add(s.Id); return d; }

    [Theory, MemberData(nameof(Hoists))]
    public void The_rope_stands_where_one_can_walk_to_and_both_are_offered(string id)
    {
        var g = Farm(id); var rope = g.Place.Grip(GorgeHoist.Rope(id)); var spot = g.Place.Spot(id).At; for (var i = 0; i <= 10; i++) { var way = rope.At - spot; var k = i / 10f; var at = spot + new P3(way.x * k, way.y * k, way.z * k); Assert.True(g.Ground.Stand(at.x, at.y + .1f, at.z, out var y) && MathF.Abs(y - spot.y) < .1f, $"{id} at {i}: {at.x}, {at.z}"); }
        g.Find("a").body.At = rope.At; g.Step(); Assert.Equal(rope.Id, g.Offer("a").Target); g.Find("a").body.At = spot; g.Step(); Assert.Equal(id, g.Offer("a").Target);
    }

    [Fact]
    public void Nothing_goes_up_before_the_weight_does_and_a_higher_weight_is_quicker()
    {
        var times = new List<float>(); foreach (var share in new[] { .35f, .64f, 1f })
        {
            var g = Farm("hoist2"); Assert.True(Do(g, "load", "hoist2", "onion").Ok); Assert.Equal("no.hoistWeight", Do(g, "send", "hoist2").Key); var pull = Pull(g, "hoist2", share); var b = g.Find("a").body; Assert.True(g.Turned("hoist2.rope") >= share, $"{g.Turned("hoist2.rope")} after {pull} s, breath {b.breath}"); for (var i = 0; i < 60; i++) g.Step(); Assert.True(g.Turned("hoist2.rope") >= share); Console.WriteLine($"P pulled to {share} in {pull:0.0} s, breath {b.breath:0}");
            b.At = g.Place.Spot("hoist2").At; g.Step(); var had = g.State.chest.Count == 0 ? 0 : GorgeItems.Count(g.State.chest, "onion"); g.State.other.on = false; Assert.Equal("yes.sent", Do(g, "send", "hoist2").Key); b.At = g.Place.Grip("hoist2.rope").At; Assert.Equal("no.hoistAway", Do(g, "grip", "hoist2.rope").Key); var h = g.State.hoists.Find(x => x.id == "hoist2")!; var t = 0f; for (; t < 200f && h.left > 0f; t += T) { var was = g.Turned("hoist2.rope"); g.State.foes.Clear(); g.Step(); Assert.True(g.Turned("hoist2.rope") <= was); } Assert.Equal(0f, g.Turned("hoist2.rope")); Assert.Empty(h.load); times.Add(t); Console.WriteLine($"P arrives after {t:0.0} s");
        }
        Assert.True(times[0] > times[1] && times[1] > times[2]); Assert.InRange(times[1], 50f, 57f);
    }

    [Fact]
    public void A_basket_of_an_older_farm_that_was_on_its_way_still_arrives()
    {
        var g = Farm("hoist1"); var h = g.State.hoists.Find(x => x.id == "hoist1")!; GorgeItems.Add(h.load, "pulley"); h.left = 2f; for (var i = 0; i < 90; i++) g.Step(); Assert.Equal(0f, h.left); Assert.Empty(h.load);
    }
}
