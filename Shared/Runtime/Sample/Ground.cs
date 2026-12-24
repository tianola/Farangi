using System;

namespace StorybookFarm.Protocol.Sample
{
    // The height of the sample's land, the C# twin of `ground` in Docs/Design/tools/layout.py.
    // Both sides build the same 2 m grid once and read between its points.
    public sealed class Ground
    {
        public const float Step = 2f;
        private const float RoadReach = 32f;
        private const float RiverHalf = 6.5f;
        private static readonly Lazy<Ground> Shared = new Lazy<Ground>(() => new Ground());

        private readonly int columns, rows;
        private readonly float[] heights;
        private readonly bool[] steep;

        public static float At(float x, float z) => Shared.Value.Read(x, z);
        // Too steep for feet and wheels. Roads are always free.
        public static bool TooSteep(float x, float z) => Shared.Value.Steep(x, z);
        public static void Load() => _ = Shared.Value;

        // Land nobody walks or drives into: the river outside bridge and ford, and the sea.
        public static bool Water(float x, float z)
        {
            var wet = x < -560f ? Layout.InSea(x, z)
                : x > -345f && x < -285f && Layout.RiverDistance(x, z) <= RiverHalf;
            return wet && Layout.RoadGap(x, z) > 0f;
        }

        private Ground()
        {
            columns = (int)((LayoutData.MaxX - LayoutData.MinX) / Step) + 1;
            rows = (int)((LayoutData.MaxZ - LayoutData.MinZ) / Step) + 1;
            var count = columns * rows;
            var near = new double[count];
            var level = new double[count];
            var half = new double[count];
            Array.Fill(near, 1e9);
            Array.Fill(half, 5.0);
            // Road by road over the cells it can reach, in the authored order, so ties fall the same way.
            foreach (var road in LayoutData.Roads)
            {
                var a = LayoutData.Nodes[road.A];
                var b = LayoutData.Nodes[road.B];
                double dx = (double)b.X - a.X, dz = (double)b.Z - a.Z, square = dx * dx + dz * dz;
                int firstColumn = Column(Math.Min(a.X, b.X) - RoadReach), lastColumn = Column(Math.Max(a.X, b.X) + RoadReach) + 1;
                int firstRow = Row(Math.Min(a.Z, b.Z) - RoadReach), lastRow = Row(Math.Max(a.Z, b.Z) + RoadReach) + 1;
                for (var row = Math.Max(0, firstRow); row <= Math.Min(rows - 1, lastRow); row++)
                    for (var column = Math.Max(0, firstColumn); column <= Math.Min(columns - 1, lastColumn); column++)
                    {
                        double ox = LayoutData.MinX + column * Step - a.X, oz = LayoutData.MinZ + row * Step - a.Z;
                        var t = Math.Clamp((ox * dx + oz * dz) / square, 0, 1);
                        var distance = Math.Sqrt((ox - t * dx) * (ox - t * dx) + (oz - t * dz) * (oz - t * dz));
                        var cell = row * columns + column;
                        if (distance >= near[cell]) continue;
                        near[cell] = distance;
                        level[cell] = a.Y + t * (b.Y - a.Y);
                        half[cell] = LayoutData.RoadKinds[road.Kind].Width / 2.0;
                    }
            }

            heights = new float[count];
            for (var row = 0; row < rows; row++)
                for (var column = 0; column < columns; column++)
                {
                    var cell = row * columns + column;
                    var land = Land(LayoutData.MinX + column * Step, LayoutData.MinZ + row * Step);
                    var away = Math.Clamp((near[cell] - half[cell] - 1.5) / 16, 0, 1);
                    heights[cell] = (float)(level[cell] + (land - level[cell]) * away * away * (3 - 2 * away));
                }

            steep = new bool[count];
            var limit = Math.Tan(LayoutData.TooSteepDegrees * Math.PI / 180);
            for (var row = 0; row < rows; row++)
                for (var column = 0; column < columns; column++)
                {
                    var cell = row * columns + column;
                    int west = Math.Max(0, column - 1), east = Math.Min(columns - 1, column + 1);
                    int south = Math.Max(0, row - 1), north = Math.Min(rows - 1, row + 1);
                    double gx = (heights[row * columns + east] - heights[row * columns + west]) / ((east - west) * Step);
                    double gz = (heights[north * columns + column] - heights[south * columns + column]) / ((north - south) * Step);
                    steep[cell] = near[cell] > half[cell] && Math.Sqrt(gx * gx + gz * gz) >= limit;
                }
        }

        // Hills, faded out over the valley and the city, with the river cut through them.
        private static double Land(double x, double z)
        {
            var hills = 0.0;
            foreach (var hill in LayoutData.Hills)
            {
                double dx = x - hill.X, dz = z - hill.Z;
                hills += hill.Height * Math.Exp(-(dx * dx + dz * dz) / ((double)hill.Reach * hill.Reach));
            }
            double outX = Math.Max(0, Math.Abs(x + 695) - 115), outZ = Math.Max(0, Math.Abs(z - 20) - 98);
            hills *= Math.Clamp(Math.Sqrt(outX * outX + outZ * outZ) / 40, 0, 1) * Math.Clamp((-110 - x) / 60, 0, 1);

            var river = 1e9;
            for (var i = 1; i < LayoutData.River.Length; i++)
            {
                var a = LayoutData.River[i - 1];
                var b = LayoutData.River[i];
                double dx = (double)b.X - a.X, dz = (double)b.Z - a.Z;
                var t = Math.Clamp(((x - a.X) * dx + (z - a.Z) * dz) / (dx * dx + dz * dz), 0, 1);
                double ox = x - a.X - t * dx, oz = z - a.Z - t * dz;
                river = Math.Min(river, Math.Sqrt(ox * ox + oz * oz));
            }
            var bed = z > 188 ? 12.0 : LayoutData.SeaLevel;
            var cut = Math.Clamp((river - 7) / 12, 0, 1);
            return bed + (hills - bed) * cut * cut * (3 - 2 * cut);
        }

        private static int Column(double x) => (int)Math.Floor((x - LayoutData.MinX) / Step);
        private static int Row(double z) => (int)Math.Floor((z - LayoutData.MinZ) / Step);

        private float Read(float x, float z)
        {
            var fx = Math.Clamp((x - LayoutData.MinX) / Step, 0f, columns - 1.001f);
            var fz = Math.Clamp((z - LayoutData.MinZ) / Step, 0f, rows - 1.001f);
            int column = (int)fx, row = (int)fz;
            float tx = fx - column, tz = fz - row;
            var cell = row * columns + column;
            var south = heights[cell] + (heights[cell + 1] - heights[cell]) * tx;
            var north = heights[cell + columns] + (heights[cell + columns + 1] - heights[cell + columns]) * tx;
            return south + (north - south) * tz;
        }

        private bool Steep(float x, float z)
        {
            var column = Math.Clamp((int)MathF.Round((x - LayoutData.MinX) / Step), 0, columns - 1);
            var row = Math.Clamp((int)MathF.Round((z - LayoutData.MinZ) / Step), 0, rows - 1);
            return steep[row * columns + column];
        }
    }
}
