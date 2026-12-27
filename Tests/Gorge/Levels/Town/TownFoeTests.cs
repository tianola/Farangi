using System.Linq;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

[Collection(GorgeHeavy.Name)]
public class TownFoeTests
{
    private static GorgeGame In(float clock)
    {
        var g = new GorgeGame(GorgeGame.Fresh(7), GorgeMap.Build()); g.Join("a", "P");
        var b = g.Find("a").body; b.At = g.Place.Spot("town.window2").At; g.State.clock = clock;
        for (var t = 0; t < 4; t++) g.Step();
        g.State.foes.Clear(); return g;
    }
    private static int Wheezers(GorgeGame g) => g.State.foes.Count(f => f.kind == TownWheezer.Id);
    private static FoeState Beside(GorgeGame g, float far) => g.Rouse(TownWheezer.Id, g.Find("a").body.At + new P3(far, 0f, 0f), "a");
    private static void Keep(GorgeGame g) { var p = g.Find("a"); p.safe = 0f; p.body.breath = 100f; }

    [Fact]
    public void Noise_fills_one_only_at_night_and_not_again_at_once()
    {
        var g = In(12 * 60f); var at = g.Find("a").body.At;
        g.Sounds(at, 1f); Assert.Equal(0, Wheezers(g));
        g.State.clock = 23 * 60f;
        g.Sounds(at, 1f); g.Sounds(at, 1f);
        Assert.Equal(1, Wheezers(g));
    }

    [Fact]
    public void A_tap_only_billows_the_cloth_and_a_blow_on_the_beat_lets_breath_out()
    {
        var g = In(23 * 60f); var f = Beside(g, 1.5f); var kind = new TownWheezer();
        Assert.True(kind.Struck(g, f, g.Find("a"), 1, false));
        Assert.False(kind.Struck(g, f, g.Find("a"), 2, true));
    }

    [Fact]
    public void Its_gust_takes_breath_from_feet_on_the_ground_and_a_leap_throws_it_off_balance()
    {
        foreach (var leaping in new[] { false, true })
        {
            var g = In(23 * 60f); var f = Beside(g, 4f); f.act = "gust"; f.time = 1f;
            var b = g.Find("a").body; var breath = 100f; var happened = false;
            for (var t = 0; t < 30 * 5 && !happened; t++)
            {
                Keep(g); if (leaping) { b.mode = Mode.Air; b.rise = 0f; b.leap = g.Place.Spot("town.window2").At; b.y = g.Place.Spot("town.window2").At.y + 2f; b.top = b.y; }
                g.Step(); breath = b.breath; happened = f.act != "gust";
            }
            Assert.True(happened);
            if (leaping) Assert.Equal("open", f.act); else Assert.True(breath < 75f);
        }
    }

    [Fact]
    public void By_day_it_goes_home()
    {
        var g = In(12 * 60f); var f = Beside(g, 3f); g.Step();
        Assert.Equal("leave", f.act);
    }
}
