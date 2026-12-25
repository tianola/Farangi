using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

[Collection(GorgeHeavy.Name)]
public class GorgeMapTests
{
    private static readonly P3 Bed = GorgeMap.Place.Spot("bed").At;

    public static IEnumerable<object[]> Turns()
    {
        for (var a = 0; a < 3; a++) for (var b = 0; b < 2; b++) for (var c = 0; c < 2; c++) for (var d = 0; d < 3; d++) yield return new object[] { a, b, c, d };
    }

    private static Func<string, int> Turned(int a, int b, int c, int d) => id => id switch { "turnA" => a, "turnB" => b, "turnC" => c, "doors" => d, _ => 0 };

    [Theory, MemberData(nameof(Turns))]
    public void Every_spot_can_be_reached_however_the_streets_have_turned(int a, int b, int c, int d)
    {
        var all = new GorgeRoute(GorgeMap.Place, Turned(a, b, c, d)).All(Bed);
        foreach (var s in GorgeMap.Place.Spots) Assert.True(all.Any(p => (p - s.At).Length < 1.2f), $"{s.Id} at {s.At}");
        foreach (var w in GorgeMap.Place.People) foreach (var p in w.Places) Assert.True(all.Any(q => (p - q).Length < 1.2f), $"{w.Id} at {p}");
    }

    [Theory, MemberData(nameof(Turns))]
    public void There_is_a_way_home_from_everywhere_without_a_door(int a, int b, int c, int d)
    {
        var place = GorgeMap.Build(); place.Spots.RemoveAll(s => s.Kind == "door"); var route = new GorgeRoute(place, Turned(a, b, c, d));
        foreach (var from in new[] { "find2_8", "phone2", "find2_6", "find2_3", "hoist1", "houseE", "find1_8" }) Assert.NotNull(route.Find(place.Spot(from).At, Bed));
    }

    [Fact]
    public void Ropes_and_cars_begin_and_end_on_firm_ground()
    {
        var place = GorgeMap.Place;
        foreach (var c in place.Climbs) { var ground = new GorgeGround(place, _ => c.Variant); Assert.True(ground.Stand(c.Foot.x, c.Foot.y, c.Foot.z, out _), c.Id + " foot"); Assert.True(ground.Stand(c.Head.x, c.Head.y, c.Head.z, out _), c.Id + " head"); }
        foreach (var c in place.Cars) foreach (var s in c.Stops) Assert.True(new GorgeGround(place).Stand(s.x, s.y, s.z, out _), c.Id);
    }

    [Fact]
    public void Layers_begin_where_the_plan_says() { Assert.Equal(0, GorgePlace.LayerAt(0f)); Assert.Equal(1, GorgePlace.LayerAt(-16f)); Assert.Equal(1, GorgePlace.LayerAt(-34f)); Assert.Equal(2, GorgePlace.LayerAt(-44f)); Assert.Equal(2, GorgePlace.LayerAt(-76f)); Assert.Equal(6, GorgePlace.LayerAt(-900f)); }
}
