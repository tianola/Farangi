using System;
using System.Collections.Generic;
using StorybookFarm.Protocol;
using StorybookFarm.Protocol.Sample;
using UnityEngine;

namespace StorybookFarm.Client.World
{
    public enum BiomeId { Homestead, Village, Meadow, Wood, Grotto, Coast, Highlands, Ruins, Pinewood, Marsh, Badlands }

    public enum RoleId
    {
        Farmer, Villager, Wanderer, Ranger, Delver, Angler, Shepherd, Archaeologist,
        // One region, one role: a test holds every BiomeId to its own RoleId, since two regions
        // sharing a role would hand the player the same silhouette and tool in both.
        Woodcutter, Trapper, Prospector
    }

    public enum PropKind { Tree, Rock, Flower, Crystal, Reed, Mushroom, Stump }

    // A generated biome region: one seeded centre, one radius, one play mode.
    public readonly struct BiomeSite
    {
        public readonly BiomeId Biome;
        public readonly Vector2 Center;
        public readonly float Radius;
        public BiomeSite(BiomeId biome, Vector2 center, float radius)
        {
            Biome = biome; Center = center; Radius = radius;
        }
    }

    public readonly struct ChunkKey : IEquatable<ChunkKey>
    {
        public readonly int X, Z;
        public ChunkKey(int x, int z) { X = x; Z = z; }
        public bool Equals(ChunkKey other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is ChunkKey other && Equals(other);
        public override int GetHashCode() => unchecked(X * 73856093 ^ Z * 19349663);
        public override string ToString() => X + ":" + Z;
    }

    public readonly struct PropSpec
    {
        public readonly PropKind Kind;
        public readonly Vector2 Position;
        public readonly float Scale;
        public PropSpec(PropKind kind, Vector2 position, float scale)
        {
            Kind = kind; Position = position; Scale = scale;
        }
    }

    // Everything the open world is made of is a pure function of the seed and a position,
    // so the same world comes back on every machine and can be tested without a scene.
    public static class WorldGen
    {
        // On after joining a server that runs the sample: its land has heights, and its roads and
        // places stay clear of scenery.
        public static bool Sample { get; set; }
        public static float HeightAt(float x, float z) => Sample ? Ground.At(x, z) : 0f;

        public const float ChunkSize = 12f;
        public const int StreamRadius = 2;
        // Matches the authoritative server bounds in PlayerSession.
        public const float WorldHalf = WorldBounds.Half;
        public static readonly Vector2 VillageCenter = new Vector2(0, 34);
        public const float VillageRadius = 15f;
        // The hillside cabin stands behind the server's cabin door, between the farm and the
        // village. Its lot (the cabin, its terrace and the slope behind) is hand-built, so seeded
        // scenery keeps off it the way it keeps off the pond.
        public static readonly Vector2 CabinDoor = new Vector2(-14f, 24f);
        public static readonly Vector2 CabinLot = new Vector2(-14f, 28.5f);
        public const float CabinLotRadius = 7.5f;
        public const float HubHalfX = 17f, HubHalfZ = 16f;
        // The authored pond sits east of the homestead near the village bounds; seeded
        // scenery keeps off the water (PondRadius) and off the bank sand ring (PondRadius + 2).
        public static readonly Vector2 PondCenter = new Vector2(WorldCollision.PondX, WorldCollision.PondZ);
        public const float PondRadius = WorldCollision.PondRadius;

        public static uint Hash(int seed, int x, int y) => Scenery.Hash(seed, x, y);
        public static float Unit(int seed, int x, int y, int salt) => Scenery.Unit(seed, x, y, salt);

        // Wild regions always exist; only their placement and size follow the seed.
        public static BiomeSite[] Sites(int seed)
        {
            var regions = Scenery.Regions(seed);
            var sites = new BiomeSite[regions.Count];
            for (int i = 0; i < sites.Length; i++) sites[i] = SiteOf(regions[i]);
            return sites;
        }

        private static BiomeSite SiteOf(Region region) =>
            new BiomeSite((BiomeId)region.Id, new Vector2(region.X, region.Z), region.Radius);

        public static BiomeId BiomeAt(int seed, Vector2 point) => (BiomeId)Scenery.RegionAt(seed, point.x, point.y);

        public static BiomeSite Site(int seed, BiomeId biome)
        {
            foreach (var region in Scenery.Regions(seed))
                if ((BiomeId)region.Id == biome) return SiteOf(region);
            throw new ArgumentOutOfRangeException(nameof(biome), biome, "No generated site for this biome.");
        }

        public static ChunkKey ChunkOf(Vector2 point) =>
            new ChunkKey(Mathf.FloorToInt(point.x / ChunkSize), Mathf.FloorToInt(point.y / ChunkSize));

        public static Vector2 ChunkCenter(ChunkKey key) =>
            new Vector2((key.X + .5f) * ChunkSize, (key.Z + .5f) * ChunkSize);

        public static void Window(Vector2 point, int radius, List<ChunkKey> into)
        {
            into.Clear();
            var center = ChunkOf(point);
            for (int z = -radius; z <= radius; z++)
                for (int x = -radius; x <= radius; x++)
                    into.Add(new ChunkKey(center.X + x, center.Z + z));
        }

        public static List<PropSpec> Props(int seed, ChunkKey key)
        {
            var items = Scenery.Props(seed, key.X, key.Z, Sample);
            var props = new List<PropSpec>(items.Count);
            foreach (var item in items)
                props.Add(new PropSpec((PropKind)item.Kind, new Vector2(item.X, item.Z), item.Scale));
            return props;
        }
    }
}
