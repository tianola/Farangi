using System;

namespace StorybookFarm.Protocol.Sample
{
    public readonly struct RoadKind
    {
        public readonly string Id; public readonly float Width, PickupSpeed;
        public RoadKind(string id, float width, float pickupSpeed) { Id = id; Width = width; PickupSpeed = pickupSpeed; }
    }

    public readonly struct RoadNode
    {
        public readonly string Id; public readonly float X, Y, Z;
        public RoadNode(string id, float x, float y, float z) { Id = id; X = x; Y = y; Z = z; }
    }

    // A and B index LayoutData.Nodes, Kind indexes LayoutData.RoadKinds.
    public readonly struct Road
    {
        public readonly int A, B, Kind;
        public Road(int a, int b, int kind) { A = a; B = b; Kind = kind; }
    }

    public readonly struct Building
    {
        public readonly string Id, Use, Roof; public readonly float X, Z, HalfX, HalfZ, Height;
        public Building(string id, string use, float x, float z, float halfX, float halfZ, float height, string roof)
        {
            Id = id; Use = use; X = x; Z = z; HalfX = halfX; HalfZ = halfZ; Height = height; Roof = roof;
        }
    }

    public readonly struct Spot
    {
        public readonly string Id, Label; public readonly float X, Z, Radius;
        public Spot(string id, string label, float x, float z, float radius) { Id = id; Label = label; X = x; Z = z; Radius = radius; }
    }

    public readonly struct Activity
    {
        public readonly string Id, Kit; public readonly float X, Z, Radius; public readonly bool InSample, MotorcyclePart;
        public Activity(string id, string kit, float x, float z, float radius, bool inSample, bool motorcyclePart)
        {
            Id = id; Kit = kit; X = x; Z = z; Radius = radius; InSample = inSample; MotorcyclePart = motorcyclePart;
        }
    }

    public readonly struct FlatPoint
    {
        public readonly float X, Z;
        public FlatPoint(float x, float z) { X = x; Z = z; }
    }

    public readonly struct Hill
    {
        public readonly float X, Z, Reach, Height;
        public Hill(float x, float z, float reach, float height) { X = x; Z = z; Reach = reach; Height = height; }
    }

    // Questions both sides ask about the layout.
    public static class Layout
    {
        public static bool TryPoint(string id, out Spot spot)
        {
            foreach (var point in LayoutData.Points)
                if (point.Id == id) { spot = point; return true; }
            spot = default;
            return false;
        }

        // The district and the pavements around it. The land here is level.
        public static bool InCity(float x, float z) => Math.Abs(x + 695f) <= 115f && Math.Abs(z - 20f) <= 98f;

        // Distance from a point to the edge of the nearest road; negative on the road.
        public static float RoadGap(float x, float z)
        {
            var best = float.MaxValue;
            foreach (var road in LayoutData.Roads)
            {
                var a = LayoutData.Nodes[road.A];
                var b = LayoutData.Nodes[road.B];
                var gap = SegmentDistance(x, z, a.X, a.Z, b.X, b.Z, out _) - LayoutData.RoadKinds[road.Kind].Width / 2f;
                if (gap < best) best = gap;
            }
            return best;
        }

        public static float RiverDistance(float x, float z)
        {
            var best = float.MaxValue;
            for (var i = 1; i < LayoutData.River.Length; i++)
            {
                var a = LayoutData.River[i - 1];
                var b = LayoutData.River[i];
                best = MathF.Min(best, SegmentDistance(x, z, a.X, a.Z, b.X, b.Z, out _));
            }
            return best;
        }

        // The sea is everything west and south of the coast line.
        public static bool InSea(float x, float z)
        {
            var inside = false;
            var count = LayoutData.Coast.Length + 2;
            for (var i = 0; i < count; i++)
            {
                var a = Shore(i);
                var b = Shore((i + 1) % count);
                if (a.Z > z != b.Z > z && x < (b.X - a.X) * (z - a.Z) / (b.Z - a.Z) + a.X) inside = !inside;
            }
            return inside;
        }

        private static FlatPoint Shore(int i) =>
            i < LayoutData.Coast.Length ? LayoutData.Coast[i]
            : i == LayoutData.Coast.Length ? new FlatPoint(-1000f, -300f) : new FlatPoint(-1000f, 300f);

        public static float SegmentDistance(float x, float z, float ax, float az, float bx, float bz, out float t)
        {
            var dx = bx - ax;
            var dz = bz - az;
            t = Math.Clamp(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz), 0f, 1f);
            var ox = x - ax - t * dx;
            var oz = z - az - t * dz;
            return MathF.Sqrt(ox * ox + oz * oz);
        }
    }
}
