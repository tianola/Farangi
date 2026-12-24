using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Cliff
{
    // One road that winds down the inside of the gorge: a flat street on the left cliff, a bridge,
    // a slope on the right cliff, a bridge back, one level lower. Cars live in its coordinates.
    public static class CliffRoad
    {
        public const float SideX = 18f, FrontZ = 0f, BackZ = 190f, Corner = 7f, Drop = 26f, BridgeDrop = 4f;
        public const float LeftEdge = 4.1f, RightEdge = 3.9f;
        public const float TunnelLength = 70f, TunnelBend = 22f, TunnelDepth = 12f, TunnelHalf = 3f;
        public const int Levels = 4;
        private const float Step = 1f;

        private static readonly List<Vector3> points = new List<Vector3>();
        private static readonly List<float> along = new List<float>();
        public static readonly List<float> TunnelStarts = new List<float>();
        private static readonly float[] streetStart = new float[Levels];
        public static float Length => along[along.Count - 1];
        public static float GateAt { get; private set; }
        public static int Count => points.Count;

        static CliffRoad()
        {
            for (var level = 0; level < Levels; level++)
            {
                var y = -Drop * level;
                streetStart[level] = Total();
                Line(new Vector3(-SideX, y, FrontZ + Corner), new Vector3(-SideX, y, BackZ - Corner));
                if (level < Levels - 1) TunnelStarts.Add(streetStart[level] + 69f);
                if (level == Levels - 1) break;
                Arc(new Vector3(-SideX + Corner, y, BackZ - Corner), 180f, 90f);
                if (level == Levels - 2) GateAt = Total() + 6f;
                Line(new Vector3(-SideX + Corner, y, BackZ), new Vector3(SideX - Corner, y - BridgeDrop, BackZ));
                Arc(new Vector3(SideX - Corner, y - BridgeDrop, BackZ - Corner), 90f, 0f);
                TunnelStarts.Add(Total() + 52f);
                Line(new Vector3(SideX, y - BridgeDrop, BackZ - Corner), new Vector3(SideX, y - Drop + BridgeDrop, FrontZ + Corner));
                Arc(new Vector3(SideX - Corner, y - Drop + BridgeDrop, FrontZ + Corner), 0f, -90f);
                Line(new Vector3(SideX - Corner, y - Drop + BridgeDrop, FrontZ), new Vector3(-SideX + Corner, y - Drop, FrontZ));
                Arc(new Vector3(-SideX + Corner, y - Drop, FrontZ + Corner), -90f, -180f);
            }
        }

        private static float Total() => along.Count == 0 ? 0f : along[along.Count - 1];

        private static void Add(Vector3 point)
        {
            if (points.Count > 0)
            {
                var gap = Vector3.Distance(points[points.Count - 1], point);
                if (gap < .01f) return;
                along.Add(Total() + gap);
            }
            else along.Add(0f);
            points.Add(point);
        }

        private static void Line(Vector3 from, Vector3 to)
        {
            var steps = Mathf.CeilToInt(Vector3.Distance(from, to) / Step);
            for (var i = 0; i <= steps; i++) Add(Vector3.Lerp(from, to, i / (float)steps));
        }

        private static void Arc(Vector3 centre, float from, float to)
        {
            for (var i = 0; i <= 11; i++)
            {
                var angle = Mathf.Lerp(from, to, i / 11f) * Mathf.Deg2Rad;
                Add(centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Corner);
            }
        }

        public static float Street(int level, float z) => streetStart[level] + z - (FrontZ + Corner);
        public static Vector3 Point(int index) => points[index];
        public static float Along(int index) => along[index];

        public static Vector3 At(float s, float side = 0f)
        {
            var i = Index(s);
            var t = Mathf.InverseLerp(along[i], along[i + 1], s);
            var place = Vector3.Lerp(points[i], points[i + 1], t);
            return side == 0f ? place : place + Right(s) * side;
        }

        private static int Index(float s)
        {
            int low = 0, high = along.Count - 2;
            while (low < high) { var middle = (low + high + 1) / 2; if (along[middle] <= s) low = middle; else high = middle - 1; }
            return low;
        }

        public static Vector3 Forward(float s)
        {
            var a = points[Index(Mathf.Clamp(s - 1f, 0f, Length))];
            var b = points[Mathf.Min(points.Count - 1, Index(Mathf.Clamp(s + 1f, 0f, Length)) + 1)];
            return (b - a).normalized;
        }

        public static Vector3 Right(float s) { var f = Forward(s); return new Vector3(f.z, 0f, -f.x).normalized; }

        // Nearest place on the road and how far to its right. The hint keeps a car on its own level.
        public static float Nearest(Vector3 place, out float side, float hint = -1f, float reach = 14f)
        {
            int from = 0, to = points.Count - 2;
            if (hint >= 0f) { from = Index(Mathf.Clamp(hint - reach, 0f, Length)); to = Index(Mathf.Clamp(hint + reach, 0f, Length)); }
            var best = float.MaxValue; var found = 0f; side = 0f;
            for (var i = from; i <= to; i++)
            {
                Vector3 a = points[i], b = points[i + 1], d = b - a, f = new Vector3(d.x, 0f, d.z);
                var t = Mathf.Clamp01(Vector3.Dot(new Vector3(place.x - a.x, 0f, place.z - a.z), f) / f.sqrMagnitude);
                var p = a + d * t; var off = place - p;
                var distance = off.x * off.x + off.z * off.z + off.y * off.y * 4f;
                if (distance >= best) continue;
                best = distance; found = Mathf.Lerp(along[i], along[i + 1], t);
                var right = new Vector3(f.z, 0f, -f.x).normalized;
                side = off.x * right.x + off.z * right.z;
            }
            return found;
        }

        // How far the side tunnel has moved into the rock at this place, 0 where there is none.
        public static float Tunnel(float s)
        {
            foreach (var start in TunnelStarts)
            {
                var t = s - start;
                if (t <= 0f || t >= TunnelLength) continue;
                return -TunnelDepth * Mathf.SmoothStep(0f, 1f, Mathf.Min(t, TunnelLength - t) / TunnelBend);
            }
            return 0f;
        }

        private static readonly List<(float at, float half, float edge, bool right)> stands = new List<(float, float, float, bool)>();
        public static void ClearStands() => stands.Clear();
        public static void Stand(int level, float z, float half, float edge, bool right) => stands.Add((Street(level, z), half, edge, right));

        // Where a car of this half width may be, sideways.
        public static void Room(float s, float side, float half, out float least, out float most)
        {
            least = -LeftEdge + half; most = RightEdge - half;
            foreach (var stand in stands)
            {
                var near = Mathf.Clamp01((Mathf.Abs(s - stand.at) - stand.half) / 6f); // narrows over six metres, so nothing jumps
                if (near >= 1f) continue;
                if (stand.right) most = Mathf.Min(most, Mathf.Lerp(stand.edge - half, RightEdge - half, near));
                else least = Mathf.Max(least, Mathf.Lerp(stand.edge + half, -LeftEdge + half, near));
            }
            var tunnel = Tunnel(s);
            if (tunnel >= 0f) return;
            if (tunnel + TunnelHalf > -LeftEdge) { least = Mathf.Min(least, tunnel - TunnelHalf + half); return; }
            var wall = (tunnel + TunnelHalf - LeftEdge) * .5f;
            if (side < wall) { least = tunnel - TunnelHalf + half; most = tunnel + TunnelHalf - half; }
        }

        public static bool InTunnel(float s, float side) => Tunnel(s) + TunnelHalf < -LeftEdge && side < -LeftEdge;
        public static int LevelOf(float y) => Mathf.Clamp(Mathf.RoundToInt(-y / Drop), 0, Levels - 1);
        public static float Depth(float y) => Mathf.Clamp01(-y / (Drop * (Levels - 1)));
    }
}
