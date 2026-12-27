using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

[Collection(GorgeHeavy.Name)]
public class TownWorksTests
{
    private static GorgeGame New()
    {
        var g = new GorgeGame(GorgeGame.Fresh(7), GorgeMap.Build()); g.Join("a", "P"); g.State.clock = 12 * 60f; g.Step(); return g;
    }
    private static void Beside(GorgeGame g, string spot) { var b = g.Find("a").body; b.At = g.Place.Spot(spot).At; b.mode = Mode.Walk; }
    private static GorgeReply Do(GorgeGame g, string verb, string spot) { Beside(g, spot); return g.Do("a", new GorgeAct { verb = verb, target = spot }); }
    private static void Run(GorgeGame g, float seconds) { for (var t = 0; t < seconds * 30; t++) g.Step(); }
    private static void Pull(GorgeGame g, string grip, float to) { var rope = g.GripOf(grip); rope.at = to; rope.speed = 0f; g.Step(); }

    [Fact]
    public void Three_planks_carried_one_at_a_time_and_two_pulls_make_a_bridge_that_owes_nothing()
    {
        var g = New();
        for (var i = 0; i < TownWorks.Planks; i++)
        {
            Assert.True(Do(g, "takePlank", TownWorks.Stack).Ok);
            Assert.False(Do(g, "takePlank", TownWorks.Stack).Ok);
            Assert.True(Do(g, "layPlank", TownWorks.End).Ok);
        }
        Assert.False(g.State.Has(TownWorks.Bridge));
        Pull(g, TownWorks.Knot, 1f);
        Assert.True(g.State.Has(TownWorks.Bridge)); Assert.True(g.State.Has(TownWorks.Owed));
        Pull(g, TownWorks.Knot, 0f); Pull(g, TownWorks.Knot, 1f);
        Assert.False(g.State.Has(TownWorks.Owed));
    }

    [Fact]
    public void A_full_bucket_holds_the_brake_for_about_twenty_four_seconds()
    {
        var g = New();
        Assert.True(Do(g, "fillBucket", "town.barrel").Ok);
        Assert.True(Do(g, "hangBucket", "town.brake").Ok);
        Run(g, 22f); Assert.True(TownWorks.Holds(g));
        Run(g, 4f); Assert.False(TownWorks.Holds(g));
    }

    [Fact]
    public void Running_with_the_bucket_slops_it_over()
    {
        var walking = New(); var running = New();
        foreach (var (g, step) in new[] { (walking, .05f), (running, .2f) })
        {
            Do(g, "fillBucket", "town.barrel");
            for (var t = 0; t < 90; t++) { var b = g.Find("a").body; b.At = g.Place.Spot("town.barrel").At + new P3(t % 2 * step, 0f, 0f); b.mode = Mode.Walk; g.Step(); }
        }
        Assert.True(TownWorks.Litres(walking) > 9f);
        Assert.True(TownWorks.Litres(running) < 7f);
    }

    [Fact]
    public void The_plank_pushed_all_the_way_lies_across_to_the_cafe_roof()
    {
        var g = New(); Pull(g, TownWorks.Slide, 1f);
        Assert.True(g.State.Has(TownWorks.Plank));
    }
}
