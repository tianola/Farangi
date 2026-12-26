using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

[Collection(GorgeHeavy.Name)]
public class TownPlaceTests
{
    private static readonly P3 Bed = GorgeMap.Place.Spot("bed").At;

    // planks and hatch: what the player has mended. The streets of the fronts keep their own turns.
    private static GorgeRoute Route(int planks, int hatch) => new GorgeRoute(GorgeMap.Place, id => id == "gate.town.bridge" ? planks : id == "gate.town.hatch" ? hatch : id == GorgeMap.Gate || id == "gate.town.plank" ? 1 : 0);

    [Fact]
    public void One_can_walk_from_the_farm_down_to_the_fronts_once_the_hatch_is_open()
    {
        var front = GorgeMap.Place.Spot("find2_0").At;
        var place = GorgeMap.Build(); place.Climbs.RemoveAll(c => c.Id == "ropeDown"); // without the old rope
        var way = new GorgeRoute(place, id => id is "gate.town.hatch" or GorgeMap.Gate ? 1 : 0).Find(Bed, front);
        Assert.NotNull(way);
        Assert.All(way!, leg => Assert.Equal("walk", leg.Verb));
    }

    [Fact]
    public void Shut_hatch_leaves_only_the_old_rope()
    {
        var way = Route(0, 0).Find(Bed, GorgeMap.Place.Spot("find2_0").At);
        Assert.NotNull(way);
        Assert.Contains(way!, leg => leg.Verb == "climb" && leg.Target == "ropeDown");
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    public void Everything_the_town_asks_for_is_reachable_from_the_square(int planks, int hatch)
    {
        var all = Route(planks, hatch).All(GorgeMap.Place.Spot("basket").At);
        var wanted = new[] { "town.table", "town.barrel", "town.brake", "town.mast", "town.roof" }
            .Concat(Enumerable.Range(0, 7).Select(i => "town.chair" + i))
            .Concat(Enumerable.Range(0, 6).Select(i => "town.window" + i));
        foreach (var id in wanted)
        {
            var spot = GorgeMap.Place.Spot(id);
            Assert.True(spot != null, id);
            Assert.True(all.Any(p => (p - spot!.At).Length < 1.2f), $"{id} at {spot!.At}");
        }
    }

    [Fact]
    public void Planks_shorten_the_way_to_the_dark_houses_across_the_gap()
    {
        var to = GorgeMap.Place.Spot("town.window0").At; var from = GorgeMap.Place.Spot("basket").At;
        Assert.DoesNotContain(Route(1, 0).Find(from, to)!, leg => leg.Verb == "climb");
        Assert.Contains(Route(0, 0).Find(from, to)!, leg => leg.Verb == "climb");
    }

    [Fact]
    public void Town_is_wide_and_stays_in_its_own_layer()
    {
        var town = GorgeMap.Place.Only(l => l == "town");
        Assert.True(town.Decks.Min(d => d.X - d.HalfX) <= -55f && town.Decks.Max(d => d.X + d.HalfX) >= 55f);
        foreach (var s in town.Spots.Where(s => s.Kind != "find")) Assert.True(s.Layer == 1, s.Id);
    }
}
