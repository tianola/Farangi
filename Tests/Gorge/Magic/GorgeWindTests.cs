using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests;

public class GorgeWindTests
{
    private static readonly GorgeWindDay Calm = GorgeWindDay.From(7, false);

    [Fact]
    public void The_same_farm_has_the_same_wind()
    {
        var p = new P3(12f, -30f, 4f);
        var a = GorgeWind.At(p, 700f, GorgeWindDay.From(99, true));
        var b = GorgeWind.At(p, 700f, GorgeWindDay.From(99, true));
        Assert.Equal((a.x, a.y, a.z), (b.x, b.y, b.z));
        var other = GorgeWind.At(p, 700f, GorgeWindDay.From(100, true));
        Assert.NotEqual((a.x, a.z), (other.x, other.z));
    }

    [Fact]
    public void A_windy_day_blows_harder_and_the_deep_is_calmer()
    {
        var windy = GorgeWindDay.From(7, true); var high = new P3(0f, 0f, 0f); var low = new P3(0f, -240f, 0f);
        float Mean(P3 at, GorgeWindDay day) { var sum = 0f; for (var t = 360f; t < 660f; t += .5f) sum += new P3(GorgeWind.At(at, t, day).x, 0f, GorgeWind.At(at, t, day).z).Length; return sum / 600f; }
        Assert.True(Mean(high, windy) > Mean(high, Calm) * 1.8f);
        Assert.True(Mean(low, Calm) < Mean(high, Calm) * .7f);
    }

    [Fact]
    public void The_gorge_breathes_out_and_in()
    {
        var p = new P3(3f, -10f, 3f); var up = false; var down = false;
        for (var t = 360f; t < 360f + GorgeWind.Breath; t += .5f) { var y = GorgeWind.At(p, t, Calm).y; up |= y > .15f; down |= y < -.15f; }
        Assert.True(up && down);
    }

    [Fact]
    public void A_gust_arrives_later_further_down_the_wind()
    {
        const float far = 12f; var later = far / GorgeWind.GustPace;
        var near = new P3(0f, 0f, 0f); var away = new P3(GorgeWind.DirX * far, 0f, GorgeWind.DirZ * far);
        for (var t = 400f; t < 430f; t += 1.3f) Assert.Equal(GorgeWind.Gust(near, t, Calm), GorgeWind.Gust(away, t + later, Calm), 2);
    }

    [Fact]
    public void The_air_never_stands_still_and_never_tears()
    {
        for (var t = 360f; t < 1560f; t += 7.3f)
        {
            var w = GorgeWind.At(new P3(t % 40f, -(t % 200f), 2f), t, GorgeWindDay.From(5, true));
            var flat = new P3(w.x, 0f, w.z).Length;
            Assert.InRange(flat, .25f, GorgeWind.Windy * 1.7f);
        }
    }

    [Fact]
    public void A_shelter_calms_the_air_with_a_soft_side()
    {
        var zones = new[] { new GorgeAirZone { Low = new P3(-5f, -5f, -5f), High = new P3(5f, 5f, 5f), Mul = .2f, Lift = 0f, Edge = 2f } };
        float Flat(P3 at, GorgeAirZone[] z) { var w = GorgeWind.At(at, 500f, Calm, z); return new P3(w.x, 0f, w.z).Length; }
        var middle = new P3(0f, 0f, 0f); var side = new P3(4f, 0f, 0f); var outside = new P3(8f, 0f, 0f);
        Assert.Equal(Flat(middle, null) * .2f, Flat(middle, zones), 3);
        Assert.InRange(Flat(side, zones), Flat(side, null) * .25f, Flat(side, null) * .95f);
        Assert.Equal(Flat(outside, null), Flat(outside, zones), 4);
    }
}
