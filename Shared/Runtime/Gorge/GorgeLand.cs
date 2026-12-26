using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Ground with a length, a width and slopes: a net of heights. Everything that asks for a deck finds it like any other floor.
    /// Where it is steeper than Steep nobody walks: feet stop, and whoever falls there slides on until it is flat enough.
    /// </summary>
    public sealed class Land : Deck
    {
        public const float Steep = 1f; // metres up for a metre along
        public readonly int Across, Along; public readonly float Cell, X0, Z0; private readonly float[] _h; private readonly float _low = float.MaxValue, _high = float.MinValue;

        public Land(string id, string look, float x0, float z0, float x1, float z1, float cell, Func<float, float, float> height)
        {
            Id = id; Look = look; Cell = cell; X0 = x0; Z0 = z0; Across = Math.Max(1, (int)MathF.Round((x1 - x0) / cell)); Along = Math.Max(1, (int)MathF.Round((z1 - z0) / cell)); HalfX = Across * cell / 2f; HalfZ = Along * cell / 2f; X = x0 + HalfX; Z = z0 + HalfZ; _h = new float[(Across + 1) * (Along + 1)];
            for (var j = 0; j <= Along; j++) for (var i = 0; i <= Across; i++) { var h = height(x0 + i * cell, z0 + j * cell); _h[j * (Across + 1) + i] = h; if (float.IsNaN(h)) continue; _low = MathF.Min(_low, h); _high = MathF.Max(_high, h); } Y = (_low + _high) / 2f;
        }

        /// <summary>The height of a knot of the net. NaN is a hole.</summary>
        public float Knot(int i, int j) => _h[j * (Across + 1) + i];
        public override float Low => _low;
        public override float High => _high;
        public override P3 World(float lx, float lz) { Holds(X + lx, Z + lz, out var h); return new P3(X + lx, h, Z + lz); }

        // Every square is two triangles, cut from the knot (i, j) to the knot (i + 1, j + 1), so that feet and picture never disagree.
        private bool Slab(float x, float z, out float h, out float gx, out float gz)
        {
            h = gx = gz = 0f; float u = (x - X0) / Cell, v = (z - Z0) / Cell; if (!(u >= 0f && v >= 0f && u <= Across && v <= Along)) return false; int i = Math.Min((int)u, Across - 1), j = Math.Min((int)v, Along - 1); u -= i; v -= j;
            float a = Knot(i, j), d = Knot(i + 1, j + 1), side = u >= v ? Knot(i + 1, j) : Knot(i, j + 1); if (float.IsNaN(a + d + side)) return false; if (u >= v) { gx = side - a; gz = d - side; } else { gx = d - side; gz = side - a; } h = a + gx * u + gz * v; gx /= Cell; gz /= Cell; return true;
        }

        public override bool Holds(float x, float z, out float height) => Slab(x, z, out height, out _, out _);
        /// <summary>Which way is up, and by how much for each metre.</summary>
        public (float x, float z) Rise(float x, float z) { Slab(x, z, out _, out var gx, out var gz); return (gx, gz); }
        public override bool Sheer(float x, float z) => Slab(x, z, out _, out var gx, out var gz) && gx * gx + gz * gz > Steep * Steep;

        /// <summary>The lowest and highest point over a piece of the map, for finding it again quickly.</summary>
        internal bool Span(float x0, float z0, float x1, float z1, out float low, out float high)
        {
            low = float.MaxValue; high = float.MinValue; int i0 = Math.Max(0, (int)MathF.Floor((x0 - X0) / Cell)), i1 = Math.Min(Across, (int)MathF.Ceiling((x1 - X0) / Cell)), j0 = Math.Max(0, (int)MathF.Floor((z0 - Z0) / Cell)), j1 = Math.Min(Along, (int)MathF.Ceiling((z1 - Z0) / Cell));
            for (var j = j0; j <= j1; j++) for (var i = i0; i <= i1; i++) { var h = Knot(i, j); if (float.IsNaN(h)) continue; low = MathF.Min(low, h); high = MathF.Max(high, h); } return low <= high;
        }
    }

    /// <summary>
    /// Tools to shape a land with. They only add, multiply and compare, so every machine gets the same ground.
    /// </summary>
    public static class GorgeShape
    {
        private static float Dice(int x, int z, int seed) { unchecked { var h = (uint)(x * 374761393 + z * 668265263 + seed * 974634777); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFFFF) / 8388607.5f - 1f; } }
        public static float Smooth(float a, float b, float v) { var t = Math.Clamp((v - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }
        public static float Mix(float a, float b, float t) => a + (b - a) * t;

        /// <summary>Rolling between -1 and 1. One hill is about as wide as one unit.</summary>
        public static float Noise(float x, float z, int seed = 0)
        {
            int i = (int)MathF.Floor(x), j = (int)MathF.Floor(z); float u = x - i, v = z - j; u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v); return Mix(Mix(Dice(i, j, seed), Dice(i + 1, j, seed), u), Mix(Dice(i, j + 1, seed), Dice(i + 1, j + 1, seed), u), v);
        }
        /// <summary>The same with smaller and smaller hills on top of it.</summary>
        public static float Rough(float x, float z, int octaves, int seed = 0) { float sum = 0f, part = 1f, all = 0f; for (var k = 0; k < octaves; k++) { sum += Noise(x, z, seed + k) * part; all += part; part *= .5f; x = x * 2f + 17f; z = z * 2f + 31f; } return sum / all; }
        /// <summary>Sharp crests between round valleys, 0 to 1.</summary>
        public static float Crest(float x, float z, int seed = 0) => 1f - MathF.Abs(Noise(x, z, seed));
    }

    /// <summary>
    /// A way that feet have made. It cuts itself into whatever lies there: level with its points in the middle, back to the wild ground after Soft metres.
    /// </summary>
    public sealed class Trail
    {
        public readonly P3[] Points; public readonly float Half, Soft; public Trail(float wide, float soft, params P3[] points) { Half = wide / 2f; Soft = soft; Points = points; }

        /// <summary>How far away the middle of the way is, and how high the way lies there.</summary>
        public float Off(float x, float z, out float height)
        {
            var best = float.MaxValue; height = 0f; for (var i = 0; i + 1 < Points.Length; i++)
            {
                P3 a = Points[i], b = Points[i + 1]; float dx = b.x - a.x, dz = b.z - a.z, t = Math.Clamp(((x - a.x) * dx + (z - a.z) * dz) / MathF.Max(1e-6f, dx * dx + dz * dz), 0f, 1f), ox = a.x + dx * t - x, oz = a.z + dz * t - z, off = ox * ox + oz * oz; if (off >= best) continue; best = off; height = a.y + (b.y - a.y) * t;
            }
            return MathF.Sqrt(best);
        }
        public float Carve(float x, float z, float ground) { var off = Off(x, z, out var h); return off >= Half + Soft ? ground : GorgeShape.Mix(h, ground, GorgeShape.Smooth(Half, Half + Soft, off)); }
        /// <summary>The steepest piece, metres up for a metre along. Below .6 it is an easy walk.</summary>
        public float Worst { get { var worst = 0f; for (var i = 0; i + 1 < Points.Length; i++) worst = MathF.Max(worst, MathF.Abs(Points[i + 1].y - Points[i].y) / MathF.Max(.01f, P3.Flat(Points[i], Points[i + 1]))); return worst; } }
    }

    /// <summary>
    /// Where a level is. Without one a level is a slice of the gorge by height. Over Soft metres from its border inwards the light and the sound of the level come in.
    /// </summary>
    public sealed class Realm
    {
        public GorgeLevel Level; public P3 Low, High; public float Soft = 8f, Under; // Under: metres of the border from below, only where people come up or leave through the bottom
        public bool Holds(P3 p) => p.x >= Low.x && p.x <= High.x && p.y >= Low.y && p.y <= High.y && p.z >= Low.z && p.z <= High.z;
        /// <summary>0 outside and at the border, 1 when Soft metres deep inside. The bottom is rock unless Under says otherwise: everybody stands close to it, and would never be deep inside.</summary>
        public float Weight(P3 p)
        {
            if (!Holds(p)) return 0f; var deep = MathF.Min(MathF.Min(MathF.Min(p.x - Low.x, High.x - p.x), High.y - p.y), MathF.Min(p.z - Low.z, High.z - p.z));
            var w = GorgeShape.Smooth(0f, Soft, deep); return Under > 0f ? MathF.Min(w, GorgeShape.Smooth(0f, Under, p.y - Low.y)) : w;
        }
        /// <summary>Metres from the nearest point of it, 0 inside. The screen loads a level before anybody sees it.</summary>
        public float Away(P3 p) { float x = MathF.Max(0f, MathF.Max(Low.x - p.x, p.x - High.x)), y = MathF.Max(0f, MathF.Max(Low.y - p.y, p.y - High.y)), z = MathF.Max(0f, MathF.Max(Low.z - p.z, p.z - High.z)); return MathF.Sqrt(x * x + y * y + z * z); }
        internal float Size => (High.x - Low.x) * (High.y - Low.y) * (High.z - Low.z);
    }

    public sealed partial class GorgeGround
    {
        /// <summary>The land that rises between two points beside each other in the air, or null. Up is its height at the second one.</summary>
        public Land Wall(float x, float y, float z, float toX, float toZ, out float up)
        {
            up = 0f; foreach (var d in Place.Near(toX, y, toZ).decks) if (d is Land l && There(l.Shift, l.Variant) && l.Holds(toX, toZ, out up) && up > y + .001f && (!l.Holds(x, z, out var was) || was <= y + .03f) && up < y + 6f) return l; return null;
        }
        /// <summary>Whether a land lies between an eye and a point close under or over it.</summary>
        public bool Hidden(P3 eye, P3 at) { foreach (var d in Place.Near(at.x, at.y, at.z).decks) if (d is Land l && There(l.Shift, l.Variant) && l.Holds(at.x, at.z, out var h)) { if (!l.Holds(eye.x, eye.z, out var under)) under = l.Low - 1f; if (eye.y > under == at.y < h - .05f) return true; } return false; }
        /// <summary>The land over somebody's head that they would hit on the way up.</summary>
        public bool Roof(float x, float from, float to, float z) { foreach (var d in Place.Near(x, to, z).decks) if (d is Land l && There(l.Shift, l.Variant) && l.Holds(x, z, out var h) && h > from + Head * .5f && h <= to + Head) return true; return false; }
        public const float Head = 1.7f;
    }
}
