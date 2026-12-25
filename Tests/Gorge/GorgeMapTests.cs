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
        foreach (var s in GorgeMap.Place.Spots) if (!GorgeDeepTests.Nailed(s)) Assert.True(all.Any(p => (p - s.At).Length < 1.2f), $"{s.Id} at {s.At}");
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
    public void Looking_only_nearby_finds_the_same_ground_as_looking_everywhere()
    {
        var place = GorgeMap.Place; var ground = new GorgeGround(place); var dice = new Random(5); float R(float a, float b) => a + (b - a) * (float)dice.NextDouble(); var hits = 0; var stopped = 0;
        for (var n = 0; n < 60000; n++)
        {
            var d = place.Decks[dice.Next(place.Decks.Count)]; var p = d.World(R(-1.2f, 1.2f) * d.HalfX, R(-1.2f, 1.2f) * d.HalfZ); if (n % 3 == 0) { var c = place.Blocks[dice.Next(place.Blocks.Count)]; p = new P3(c.X + R(-1.5f, 1.5f) * (c.HalfX + c.HalfZ), c.Y, c.Z + R(-1.5f, 1.5f) * (c.HalfX + c.HalfZ)); } p.y += R(-.9f, .9f);
            Deck? best = null; float height = 0f, near = GorgeGround.StepUp; foreach (var x in place.Decks) { if (p.y < x.Low - GorgeGround.StepUp || p.y > x.High + GorgeGround.StepUp || !ground.There(x.Shift, x.Variant) || !x.Holds(p.x, p.z, out var h)) continue; var off = MathF.Abs(h - p.y); if (off > near || best != null && off == near && h <= height) continue; near = off; best = x; height = h; }
            Assert.Same(best, ground.Under(p.x, p.y, p.z, out var found)); Assert.Equal(height, found); if (best != null) hits++;
            var blocked = place.Blocks.Any(b => { if (p.y < b.Y - .6f || p.y > b.Y + b.Tall) return false; float dx = p.x - b.X, dz = p.z - b.Z; if (b.HalfZ <= 0f) { var r = b.HalfX + GorgeGround.Shoulder; return dx * dx + dz * dz < r * r; } var a = b.Yaw * MathF.PI / 180f; float s = MathF.Sin(a), c = MathF.Cos(a); return MathF.Abs(dx * c - dz * s) < b.HalfX + GorgeGround.Shoulder && MathF.Abs(dx * s + dz * c) < b.HalfZ + GorgeGround.Shoulder; });
            Assert.Equal(blocked, ground.Blocked(p.x, p.y, p.z)); if (blocked) stopped++;
        }
        Assert.True(hits > 20000 && stopped > 2000, hits + " " + stopped);
    }

    [Fact]
    public void Stairs_and_bridges_leave_no_notch_where_they_end()
    {
        var place = GorgeMap.Place; var gaps = new List<string>(); foreach (var d in place.Decks.Where(d => d.Slope != 0f || d.Look is "bridge" or "bough" or "catwalk"))
        {
            var ground = new GorgeGround(place, _ => d.Variant); foreach (var end in new[] { -1f, 1f }) { var open = 0; for (var k = -4; k <= 4; k++) { var p = d.World(k / 4f * (d.HalfX - .15f), end * (d.HalfZ + .08f)); if (ground.Under(p.x, p.y, p.z, out _) == null) open++; } if (open > 0) gaps.Add($"{d.Id} {(end < 0f ? "start" : "end")} {open}/9"); }
        }
        Assert.True(gaps.Count == 0, string.Join("; ", gaps));
    }

    [Fact]
    public void Layers_begin_where_the_plan_says() { Assert.Equal(0, GorgePlace.LayerAt(0f)); Assert.Equal(1, GorgePlace.LayerAt(-16f)); Assert.Equal(1, GorgePlace.LayerAt(-34f)); Assert.Equal(2, GorgePlace.LayerAt(-44f)); Assert.Equal(2, GorgePlace.LayerAt(-76f)); Assert.Equal(6, GorgePlace.LayerAt(-900f)); }
}
