using System;
using System.Collections.Generic;

namespace StorybookFarm.Protocol.Sample
{
    // Same names and order as the client's BiomeId and PropKind, which are cast from these.
    public enum RegionId { Homestead, Village, Meadow, Wood, Grotto, Coast, Highlands, Ruins, Pinewood, Marsh, Badlands }

    public enum SceneryKind { Tree, Rock, Flower, Crystal, Reed, Mushroom, Stump }

    public readonly struct Region
    {
        public readonly RegionId Id;
        public readonly float X, Z, Radius;
        public Region(RegionId id, float x, float z, float radius) { Id = id; X = x; Z = z; Radius = radius; }
    }

    public readonly struct SceneryItem
    {
        public readonly SceneryKind Kind;
        public readonly float X, Z, Scale;
        public SceneryItem(SceneryKind kind, float x, float z, float scale) { Kind = kind; X = x; Z = z; Scale = scale; }
    }

    // Where every tree and stone stands: a pure function of the seed and a position, so the server
    // can collide with what each client draws without sending it.
    public static class Scenery
    {
        public const float ChunkSize = 12f;
        public const float VillageX = 0f, VillageZ = 34f, VillageRadius = 15f;
        public const float CabinLotX = -14f, CabinLotZ = 28.5f, CabinLotRadius = 7.5f;
        public const float HubHalfX = 17f, HubHalfZ = 16f;
        public const float RoadMargin = 3f;

        private static readonly (RegionId Id, WorldRegionAnchor Anchor)[] Anchors =
        {
            (RegionId.Wood, WorldRegionAnchors.Wood), (RegionId.Grotto, WorldRegionAnchors.Grotto),
            (RegionId.Coast, WorldRegionAnchors.Coast), (RegionId.Meadow, WorldRegionAnchors.Meadow),
            (RegionId.Highlands, WorldRegionAnchors.Highlands), (RegionId.Ruins, WorldRegionAnchors.Ruins),
            (RegionId.Pinewood, WorldRegionAnchors.Pinewood), (RegionId.Marsh, WorldRegionAnchors.Marsh),
            (RegionId.Badlands, WorldRegionAnchors.Badlands)
        };

        // One entry, replaced as a whole: the server's tick and a client's view may ask at once.
        private static volatile Tuple<int, Region[]> cached;

        public static uint Hash(int seed, int x, int y)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u;
                h ^= (uint)x * 0x85EBCA6Bu;
                h = (h << 13) | (h >> 19);
                h ^= (uint)y * 0xC2B2AE35u;
                h = (h << 17) | (h >> 15);
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                h *= 0x846CA68Bu;
                h ^= h >> 16;
                return h;
            }
        }

        public static float Unit(int seed, int x, int y, int salt) =>
            (Hash(seed, x + salt * 7919, y - salt * 104729) & 0xFFFFFF) / 16777216f;

        // Wild regions always exist; only their placement and size follow the seed.
        public static IReadOnlyList<Region> Regions(int seed)
        {
            var entry = cached;
            if (entry != null && entry.Item1 == seed) return entry.Item2;
            var regions = new Region[Anchors.Length];
            for (var i = 0; i < regions.Length; i++) regions[i] = Place(Anchors[i].Id, seed, Anchors[i].Anchor);
            cached = Tuple.Create(seed, regions);
            return regions;
        }

        // Centres stay by the server's encounter anchors. Tight neighbours give up radius rather than
        // moving their scenery away from the people and resources they contain.
        private static Region Place(RegionId id, int seed, WorldRegionAnchor anchor)
        {
            var code = (int)id;
            var x = anchor.X + (Unit(seed, code, 7, 3) - .5f) * 4f;
            var z = anchor.Z + (Unit(seed, code, 11, 5) - .5f) * 4f;
            var radius = anchor.Radius + (Unit(seed, code, 13, 9) - .5f) * anchor.Spread * .25f;
            foreach (var other in WorldRegionAnchors.All)
                if (other.Id != anchor.Id)
                    radius = Math.Min(radius, Distance(anchor.X, anchor.Z, other.X, other.Z) * .5f - 7f);
            radius = Math.Min(radius, Math.Min(WorldBounds.Half - Math.Abs(x) - 1f, WorldBounds.Half - Math.Abs(z) - 1f));
            radius = Math.Min(radius, Distance(x, z, VillageX, VillageZ) - VillageRadius - 1f);
            if (radius <= 18f)
                throw new InvalidOperationException("Region " + id + " cannot fit its encounters inside the playable world.");
            return new Region(id, x, z, radius);
        }

        public static RegionId RegionAt(int seed, float x, float z)
        {
            if (Math.Abs(x) <= HubHalfX && Math.Abs(z) <= HubHalfZ) return RegionId.Homestead;
            if (Within(x, z, VillageX, VillageZ, VillageRadius)) return RegionId.Village;
            Region nearest = default;
            var best = float.MaxValue;
            foreach (var region in Regions(seed))
            {
                float dx = x - region.X, dz = z - region.Z;
                var distance = dx * dx + dz * dz;
                if (distance < best) { best = distance; nearest = region; }
            }
            return best <= nearest.Radius * nearest.Radius ? nearest.Id : RegionId.Meadow;
        }

        // The authored farm and village are hand-built; every wild chunk is seeded scenery. With the
        // sample on, its roads, town and places are kept clear as well.
        public static List<SceneryItem> Props(int seed, int chunkX, int chunkZ, bool sample = false)
        {
            var props = new List<SceneryItem>();
            var centerX = (chunkX + .5f) * ChunkSize;
            var centerZ = (chunkZ + .5f) * ChunkSize;
            var region = RegionAt(seed, centerX, centerZ);
            if (region == RegionId.Homestead || region == RegionId.Village) return props;
            var count = 4 + (int)(Unit(seed, chunkX, chunkZ, 1) * 6f);
            for (var i = 0; i < count; i++)
            {
                var x = centerX + (Unit(seed, chunkX * 31 + i, chunkZ, 2) - .5f) * (ChunkSize - 2.5f);
                var z = centerZ + (Unit(seed, chunkX, chunkZ * 31 + i, 4) - .5f) * (ChunkSize - 2.5f);
                // A chunk whose centre is outside the farm can still reach into the hand-built parts.
                if (Math.Abs(x) <= HubHalfX && Math.Abs(z) <= HubHalfZ) continue;
                if (Within(x, z, VillageX, VillageZ, VillageRadius)) continue;
                if (Within(x, z, WorldCollision.PondX, WorldCollision.PondZ, WorldCollision.PondRadius + 2f)) continue;
                if (Within(x, z, CabinLotX, CabinLotZ, CabinLotRadius)) continue;
                if (sample && KeptClear(x, z)) continue;
                props.Add(new SceneryItem(KindFor(region, Unit(seed, chunkX + i * 13, chunkZ - i * 7, 3)), x, z,
                    .8f + Unit(seed, chunkX + i, chunkZ, 9) * .7f));
            }
            return props;
        }

        public static bool KeptClear(float x, float z)
        {
            if (x < LayoutData.MinX || Layout.InCity(x, z)) return true;
            foreach (var spot in LayoutData.Points) if (Within(x, z, spot.X, spot.Z, spot.Radius)) return true;
            foreach (var spot in LayoutData.Hides) if (Within(x, z, spot.X, spot.Z, spot.Radius)) return true;
            foreach (var spot in LayoutData.Activities) if (Within(x, z, spot.X, spot.Z, spot.Radius)) return true;
            return Ground.TooSteep(x, z) || Layout.RoadGap(x, z) <= RoadMargin || Ground.Water(x, z);
        }

        private static float Distance(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx, dz = az - bz;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        private static bool Within(float x, float z, float centerX, float centerZ, float radius)
        {
            float dx = x - centerX, dz = z - centerZ;
            return dx * dx + dz * dz <= radius * radius;
        }

        private static SceneryKind KindFor(RegionId region, float pick)
        {
            switch (region)
            {
                case RegionId.Wood: return pick < .58f ? SceneryKind.Tree : pick < .8f ? SceneryKind.Mushroom : SceneryKind.Rock;
                case RegionId.Grotto: return pick < .55f ? SceneryKind.Crystal : SceneryKind.Rock;
                case RegionId.Coast: return pick < .6f ? SceneryKind.Reed : pick < .85f ? SceneryKind.Rock : SceneryKind.Flower;
                case RegionId.Meadow: return pick < .45f ? SceneryKind.Flower : pick < .75f ? SceneryKind.Tree : SceneryKind.Stump;
                case RegionId.Highlands: return pick < .5f ? SceneryKind.Rock : pick < .75f ? SceneryKind.Tree : SceneryKind.Stump;
                case RegionId.Ruins: return pick < .4f ? SceneryKind.Rock : pick < .7f ? SceneryKind.Flower : SceneryKind.Stump;
                case RegionId.Pinewood: return pick < .72f ? SceneryKind.Tree : pick < .88f ? SceneryKind.Stump : SceneryKind.Mushroom;
                case RegionId.Marsh: return pick < .55f ? SceneryKind.Reed : pick < .78f ? SceneryKind.Mushroom : SceneryKind.Flower;
                case RegionId.Badlands: return pick < .62f ? SceneryKind.Rock : pick < .85f ? SceneryKind.Stump : SceneryKind.Crystal;
                default: return pick < .62f ? SceneryKind.Flower : pick < .86f ? SceneryKind.Tree : SceneryKind.Stump;
            }
        }
    }
}
