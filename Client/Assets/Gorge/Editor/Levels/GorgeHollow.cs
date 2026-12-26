using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The rock around open air that lies behind a cliff. The map says where there is room, as boxes; this puts one rough skin around all of them,
    /// so that boxes that touch become one cave. The rock only ever gives way: nothing of it stands where the rules let somebody walk.
    /// </summary>
    internal static class GorgeHollow
    {
        private static float N(float a, float b) => Mathf.PerlinNoise(a + 91.3f, b + 47.9f);
        private static float Rough(Vector3 p) => .1f + .95f * (N(p.x * .19f, p.y * .17f) + N(p.y * .21f + 9f, p.z * .19f) + N(p.z * .18f + 31f, p.x * .2f + 5f)) / 3f + .5f * (N(p.x * .63f + 3f, p.y * .71f) + N(p.z * .66f, p.y * .6f + 11f)) * .5f;

        // Metres from the nearest skin: below zero is air. Under a floor the rock gives way eight times less, so that it stays level.
        private static float Field(List<Hollow> air, Vector3 p)
        {
            var best = 1e6f; foreach (var h in air) { float x = Mathf.Max(h.Low.x - p.x, p.x - h.High.x), y = Mathf.Max((h.Low.y - p.y) * 8f, p.y - h.High.y), z = Mathf.Max(h.Low.z - p.z, p.z - h.High.z); best = Mathf.Min(best, new Vector3(Mathf.Max(x, 0f), Mathf.Max(y, 0f), Mathf.Max(z, 0f)).magnitude + Mathf.Min(Mathf.Max(x, Mathf.Max(y, z)), 0f)); } return best > 3f ? best : best - Rough(p);
        }

        /// <summary>Whether a point lies in the air, with everything the rock gives way around it.</summary>
        public static bool Inside(List<Hollow> air, Vector3 p) => Field(air, p) < 0f;

        /// <summary>A cave behind a cliff, drawn out to the middle of the gorge where it comes out, so that no skin closes its mouth.</summary>
        public static Hollow Toward(Hollow h) { var far = h.High.z > 45.5f && h.Low.z < 45.5f; var near = h.Low.z < -.5f && h.High.z > -.5f; return !far && !near ? h : new Hollow { Low = new P3(h.Low.x, h.Low.y, far ? 22.5f : h.Low.z), High = new P3(h.High.x, h.High.y, far ? h.High.z : 22.5f), Shift = h.Shift, Variant = h.Variant, Level = h.Level }; }

        private const float Around = 3f; private static bool Close(Hollow h, Vector3 p) => p.x > h.Low.x - Around && p.x < h.High.x + Around && p.y > h.Low.y - Around && p.y < h.High.y + Around && p.z > h.Low.z - Around && p.z < h.High.z + Around;

        /// <summary>
        /// The skins of a level: one that always stands, and around every part that opens or turns one for each way it can stand.
        /// Keep says which points belong to it, so that it ends where the cliff begins.
        /// </summary>
        public static IEnumerable<(string name, string shift, int variant, Pile pile)> Skins(IEnumerable<Hollow> all, Func<Vector3, bool> keep, float cell = 1f, string mat = "wall")
        {
            var still = all.Where(h => h.Shift == null).ToList(); var turning = all.Where(h => h.Shift != null).ToList(); foreach (var s in Skin(still, still, cell, mat, p => keep(p) && !turning.Any(h => Close(h, p)))) yield return ("Rock " + s.name, null, 0, s.pile);
            foreach (var g in turning.GroupBy(h => h.Shift)) { var region = g.ToList(); foreach (var v in g.Select(h => h.Variant).Concat(new[] { 0 }).Distinct().OrderBy(v => v)) { var air = still.Concat(g.Where(h => h.Variant == v)).ToList(); foreach (var s in Skin(air, region, cell, mat, p => keep(p) && region.Any(h => Close(h, p)))) yield return ("Rock " + g.Key + " " + v + " " + s.name, g.Key, v, s.pile); } }
        }

        // One point in every cell the skin runs through, and a square around every edge it crosses. The net lies on whole cells of the world, so two pieces of it meet exactly.
        private static IEnumerable<(string name, Pile pile)> Skin(List<Hollow> air, List<Hollow> where, float cell, string mat, Func<Vector3, bool> keep)
        {
            if (where.Count == 0) yield break; Vector3Int At(P3 p, bool up) { int C(float v) => up ? Mathf.CeilToInt(v / cell) + 4 : Mathf.FloorToInt(v / cell) - 4; return new Vector3Int(C(p.x), C(p.y), C(p.z)); } var lo = At(where[0].Low, false); var hi = At(where[0].High, true); foreach (var h in where) { lo = Vector3Int.Min(lo, At(h.Low, false)); hi = Vector3Int.Max(hi, At(h.High, true)); }
            int nx = hi.x - lo.x, ny = hi.y - lo.y, nz = hi.z - lo.z; Vector3 W(int i, int j, int k) => new Vector3(lo.x + i, lo.y + j, lo.z + k) * cell; var v = new float[nx + 1, ny + 1, nz + 1]; for (var i = 0; i <= nx; i++) for (var j = 0; j <= ny; j++) for (var k = 0; k <= nz; k++) v[i, j, k] = Field(air, W(i, j, k));
            var point = new Vector3[nx, ny, nz]; var has = new bool[nx, ny, nz]; for (var i = 0; i < nx; i++) for (var j = 0; j < ny; j++) for (var k = 0; k < nz; k++)
            {
                var sum = Vector3.zero; var n = 0; for (var e = 0; e < 12; e++) { int axis = e / 4, a = e & 1, b = (e >> 1) & 1; int i0 = i, j0 = j, k0 = k, i1, j1, k1; if (axis == 0) { j0 += a; k0 += b; i1 = i0 + 1; j1 = j0; k1 = k0; } else if (axis == 1) { i0 += a; k0 += b; i1 = i0; j1 = j0 + 1; k1 = k0; } else { i0 += a; j0 += b; i1 = i0; j1 = j0; k1 = k0 + 1; } float p = v[i0, j0, k0], q = v[i1, j1, k1]; if (p < 0f == q < 0f) continue; sum += Vector3.Lerp(W(i0, j0, k0), W(i1, j1, k1), p / (p - q)); n++; }
                if (n > 0) { point[i, j, k] = sum / n; has[i, j, k] = true; }
            }
            var parts = new Dictionary<Vector3Int, (List<(Vector3, Vector3, float, float, float)> v, List<int> t, Dictionary<Vector3Int, int> at)>(); var step = Mathf.Max(4, Mathf.RoundToInt(20f / cell));
            Vector3 Out(Vector3 p) { const float d = .4f; return -new Vector3(Field(air, p + Vector3.right * d) - Field(air, p - Vector3.right * d), Field(air, p + Vector3.up * d) - Field(air, p - Vector3.up * d), Field(air, p + Vector3.forward * d) - Field(air, p - Vector3.forward * d)).normalized; }
            for (var i = 1; i < nx; i++) for (var j = 1; j < ny; j++) for (var k = 1; k < nz; k++) for (var axis = 0; axis < 3; axis++)
            {
                float p = v[i, j, k], q = axis == 0 ? v[i + 1, j, k] : axis == 1 ? v[i, j + 1, k] : v[i, j, k + 1]; if (p < 0f == q < 0f) continue; Vector3Int A(int a, int b) => axis == 0 ? new Vector3Int(i, j - a, k - b) : axis == 1 ? new Vector3Int(i - a, j, k - b) : new Vector3Int(i - a, j - b, k); var c = new[] { A(0, 0), A(1, 0), A(1, 1), A(0, 1) }; if (c.Any(o => o.x >= nx || o.y >= ny || o.z >= nz || !has[o.x, o.y, o.z])) continue; var mid = Vector3.zero; foreach (var o in c) mid += point[o.x, o.y, o.z] * .25f; if (!keep(mid)) continue;
                var key = new Vector3Int(i / step, j / step, k / step); if (!parts.TryGetValue(key, out var s)) parts[key] = s = (new List<(Vector3, Vector3, float, float, float)>(), new List<int>(), new Dictionary<Vector3Int, int>()); var ids = new int[4]; for (var n = 0; n < 4; n++) { if (!s.at.TryGetValue(c[n], out var id)) { var w = point[c[n].x, c[n].y, c[n].z]; var o = Out(w); s.at[c[n]] = id = s.v.Count; s.v.Add((w, o, Mathf.Clamp01(.66f + o.y * .2f - .25f * Rough(w)), .5f, Mathf.Clamp01(o.y * .25f))); } ids[n] = id; }
                Vector3 a0 = s.v[ids[0]].Item1, a1 = s.v[ids[1]].Item1, a2 = s.v[ids[2]].Item1, a3 = s.v[ids[3]].Item1; var flip = Vector3.Dot(Vector3.Cross(a2 - a0, a3 - a1), s.v[ids[0]].Item2 + s.v[ids[2]].Item2) < 0f; void Tri(int a, int b, int d) { s.t.Add(ids[a]); s.t.Add(ids[flip ? d : b]); s.t.Add(ids[flip ? b : d]); } Tri(0, 1, 2); Tri(0, 2, 3);
            }
            foreach (var s in parts) { var pile = new Pile(); pile.Skin(mat, s.Value.v, s.Value.t); yield return ($"{s.Key.x} {s.Key.y} {s.Key.z}", pile); }
        }
    }
}
