using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

[Collection(GorgeHeavy.Name)]
public class TownTableTests
{
    private static GorgeGame At(float clock)
    {
        var g = new GorgeGame(GorgeGame.Fresh(7), GorgeMap.Build()); g.Join("a", "P");
        g.State.clock = clock; g.Step(); g.State.foes.Clear(); return g;
    }
    private static void Beside(GorgeGame g, string spot) { var b = g.Find("a").body; b.At = g.Place.Spot(spot).At; b.mode = Mode.Walk; }
    private static GorgeReply Do(GorgeGame g, string verb, string spot) { Beside(g, spot); return g.Do("a", new GorgeAct { verb = verb, target = spot }); }
    private static void Run(GorgeGame g, float seconds) { for (var t = 0; t < seconds * 30; t++) g.Step(); }
    private static void Cooked(GorgeGame g) => GorgeItems.Add(g.Find("a").basket, "tomatoSoup", 1);

    [Fact]
    public void Food_laid_before_ten_and_sitting_at_ten_fogs_the_glass_which_the_hand_takes()
    {
        var g = At(22 * 60f - 40f); Cooked(g);
        Assert.True(Do(g, "layPlate", TownTable.Plate).Ok);
        Assert.Equal(0, GorgeItems.Count(g.Find("a").basket, "tomatoSoup"));
        Assert.True(Do(g, "sitTable", TownTable.Seventh).Ok);
        Assert.False(TownTable.Foggy(g));
        g.State.clock = 22 * 60f; Run(g, 1f);
        Assert.True(TownTable.Foggy(g));
        Assert.True(Do(g, "takeGlass", TownTable.Glass).Ok);
        Assert.True(g.State.Has(TownTable.Done));
    }

    [Fact]
    public void The_other_six_chairs_are_politely_taken()
    {
        var g = At(21 * 60f);
        Assert.False(Do(g, "sitTable", "town.chair2").Ok);
    }

    [Fact]
    public void Too_late_or_too_slow_closes_nothing_and_the_table_is_laid_again()
    {
        var g = At(22 * 60f + 5f); Cooked(g);
        Assert.False(Do(g, "layPlate", TownTable.Plate).Ok);
        g.State.clock = 21 * 60f;
        Assert.True(Do(g, "layPlate", TownTable.Plate).Ok);
        Do(g, "sitTable", TownTable.Seventh); g.State.clock = 22 * 60f; Run(g, 1f);
        g.State.clock += 40f; Run(g, 1f);
        Assert.False(TownTable.Foggy(g));
        g.State.clock = 21 * 60f; Cooked(g);
        Assert.True(Do(g, "layPlate", TownTable.Plate).Ok);
    }
}
