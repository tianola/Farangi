using System.Diagnostics;
using System.Text.Json;
using StorybookFarm.Protocol;
using StorybookFarm.Protocol.Sample;
using Xunit;

namespace StorybookFarm.Tests.Sample;

/// <summary>A hundred whole valleys on every core take the threads that the test servers answer with, so this runs when nothing else does.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class WholeValleys { public const string Name = "Whole valleys"; }

[Collection(WholeValleys.Name)]
public sealed class ContractLayoutTests
{
    [Fact]
    public void The_ground_matches_every_height_the_layout_was_drawn_with()
    {
        using var layout = Layout();
        var samples = layout.RootElement.GetProperty("groundSamples").EnumerateArray().ToArray();
        Assert.True(samples.Length >= 50);
        foreach (var sample in samples)
        {
            float x = sample.GetProperty("x").GetSingle(), z = sample.GetProperty("z").GetSingle();
            Assert.True(Math.Abs(Ground.At(x, z) - sample.GetProperty("y").GetSingle()) < .05f,
                $"({x}, {z}) is {Ground.At(x, z)} m high");
        }
    }

    [Fact]
    public void The_generated_layout_is_the_file_it_came_from()
    {
        using var layout = Layout();
        var root = layout.RootElement;
        Assert.Equal(root.GetProperty("buildings").GetArrayLength(), LayoutData.Buildings.Length);
        foreach (var (building, index) in root.GetProperty("buildings").EnumerateArray().Select((b, i) => (b, i)))
        {
            Assert.Equal(building.GetProperty("id").GetString(), LayoutData.Buildings[index].Id);
            Assert.Equal(building.GetProperty("x").GetSingle(), LayoutData.Buildings[index].X);
            Assert.Equal(building.GetProperty("z").GetSingle(), LayoutData.Buildings[index].Z);
        }
    }

    // Counts and hashes of the valley's scenery taken from the client's generator before it moved here.
    [Theory]
    [InlineData(20261023, 16157, 11544918343421071054UL)]
    [InlineData(1, 16116, 7294627465076625091UL)]
    [InlineData(424242, 16139, 17235177513560717504UL)]
    public void The_valley_without_the_sample_keeps_every_tree_where_it_was(int seed, int count, ulong print)
    {
        var hash = 14695981039346656037UL;
        var seen = 0;
        foreach (var item in Everything(seed, -25, false))
        {
            seen++;
            foreach (var part in new[] { (int)item.Kind, Bits(item.X), Bits(item.Z), Bits(item.Scale) })
                for (var shift = 0; shift < 32; shift += 8)
                    hash = unchecked((hash ^ (byte)(part >> shift)) * 1099511628211UL);
        }
        Assert.Equal(count, seen);
        Assert.Equal(print, hash);
        static int Bits(float value) => BitConverter.SingleToInt32Bits(value);
    }

    [Fact]
    public void No_seed_puts_a_tree_on_a_road_in_a_house_or_in_the_water()
    {
        Parallel.For(1, 101, seed =>
        {
            foreach (var item in Everything(seed, -75, true))
            {
                Assert.True(StorybookFarm.Protocol.Sample.Layout.RoadGap(item.X, item.Z) >= Scenery.RoadMargin,
                    $"seed {seed}: {item.Kind} at ({item.X}, {item.Z}) is on a road");
                Assert.False(Ground.Water(item.X, item.Z), $"seed {seed}: {item.Kind} at ({item.X}, {item.Z}) is in the water");
                Assert.DoesNotContain(LayoutData.Buildings, b =>
                    Math.Abs(item.X - b.X) < b.HalfX && Math.Abs(item.Z - b.Z) < b.HalfZ);
            }
        });
    }

    [Fact]
    public void Every_place_a_player_must_reach_is_free_to_stand_on()
    {
        var solid = new BoxWorld();
        foreach (var spot in LayoutData.Points.Concat(LayoutData.Hides))
            Assert.False(solid.Blocked(spot.X, spot.Z, WorldCollision.PlayerClearance), spot.Id + " is blocked");
    }

    [Fact]
    public void Every_road_is_open_from_end_to_end()
    {
        var solid = new BoxWorld();
        foreach (var road in LayoutData.Roads)
        {
            var a = LayoutData.Nodes[road.A];
            var b = LayoutData.Nodes[road.B];
            for (var t = 0f; t <= 1f; t += .02f)
                Assert.False(solid.Blocked(a.X + (b.X - a.X) * t, a.Z + (b.Z - a.Z) * t, 1.2f), $"{a.Id} to {b.Id} at {t:P0}");
        }
    }

    private static IEnumerable<SceneryItem> Everything(int seed, int west, bool sample)
    {
        for (var z = -25; z < 25; z++)
            for (var x = west; x < 25; x++)
                foreach (var item in Scenery.Props(seed, x, z, sample)) yield return item;
    }

    private static JsonDocument Layout()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Docs", "Design", "sample-layout.json")))
            folder = folder.Parent;
        Assert.NotNull(folder);
        return JsonDocument.Parse(File.ReadAllText(Path.Combine(folder!.FullName, "Docs", "Design", "sample-layout.json")));
    }
}
