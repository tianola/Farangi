using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Boards, beams, ropes and leaves, collected by surface and written as one mesh.
    /// Point colour: sway, open air, worn edge (half is flat), moss. The second uv carries a random number and the kind.
    /// </summary>
    internal sealed class Pile
    {
        private sealed class Sheet { public List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(); public List<Color32> C = new List<Color32>(); public List<Vector2> U = new List<Vector2>(), E = new List<Vector2>(); public List<int> T = new List<int>(); }
        private readonly Dictionary<string, Sheet> _sheets = new Dictionary<string, Sheet>(); public static System.Random Dice = new System.Random(3); public Vector3 Origin; public bool Empty => _sheets.Count == 0;
        public static float R(float a, float b) => a + (b - a) * (float)Dice.NextDouble();
        private Sheet S(string m) { if (!_sheets.TryGetValue(m, out var s)) _sheets[m] = s = new Sheet(); return s; }
        private static byte B(float v) => (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);
        private int Add(Sheet s, Vector3 p, Vector3 n, Vector2 u, float seed, float kind, float sway, float air, float edge, float moss) { s.P.Add(p - Origin); s.N.Add(n); s.U.Add(u); s.E.Add(new Vector2(seed, kind)); s.C.Add(new Color32(B(sway), B(air), B(edge), B(moss))); return s.P.Count - 1; }

        /// <summary>A board with softly broken edges. The grain runs along its longest side.</summary>
        public void Box(string mat, Vector3 at, Quaternion turn, Vector3 size, float moss = .3f, float bevel = .012f, float air = 1f)
        {
            var s = S(mat); var h = size * .5f; var long_ = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2; var seed = R(0f, 1f); var off = new Vector2(R(0f, 9f), R(0f, 9f)); var tone = .5f + R(-.07f, .07f); bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .45f); var ids = new int[6, 4];
            for (var f = 0; f < 6; f++)
            {
                var a = f / 2; var sign = f % 2 == 0 ? 1f : -1f; int b = (a + 1) % 3, c = (a + 2) % 3; if (c == long_) { } else if (b == long_) (b, c) = (c, b); // c runs along the grain
                for (var k = 0; k < 4; k++)
                {
                    var p = Vector3.zero; p[a] = sign * h[a]; p[b] = (k == 0 || k == 3 ? -1f : 1f) * (h[b] - bevel); p[c] = (k < 2 ? -1f : 1f) * (h[c] - bevel); var n = Vector3.zero; n[a] = sign; var w = at + turn * p; var up = (turn * n).y; var far = Mathf.Clamp01(.5f + p[long_] / size[long_]);
                    ids[f, k] = Add(s, w, turn * n, new Vector2(p[b], p[c]) + off, seed, 0f, 0f, air * (up < -.5f ? .55f : .92f), tone, Mathf.Clamp01(moss * (up > .5f ? 1f : up < -.5f ? .3f : .62f) + .18f * Mathf.Sin(seed * 40f + far * 5f)));
                }
                var out_ = Vector3.Cross(s.P[ids[f, 1]] - s.P[ids[f, 0]], s.P[ids[f, 2]] - s.P[ids[f, 0]]); var flip = Vector3.Dot(out_, turn * Axis(a, sign)) < 0f; Tri(s, ids[f, 0], ids[f, 1], ids[f, 2], flip); Tri(s, ids[f, 0], ids[f, 2], ids[f, 3], flip);
            }
            if (bevel < .004f) return; // small things keep sharp corners
            var centre = at - Origin;
            for (var f = 0; f < 6; f++) for (var g = f + 1; g < 6; g++)
            {
                if (f / 2 == g / 2) continue; var near = new List<(int, int)>(); for (var i = 0; i < 4; i++) for (var j = 0; j < 4; j++) if ((s.P[ids[f, i]] - s.P[ids[g, j]]).sqrMagnitude < bevel * bevel * 2.05f) near.Add((ids[f, i], ids[g, j])); if (near.Count != 2) continue;
                var (a0, b0) = near[0]; var (a1, b1) = near[1]; var mid = (s.P[a0] + s.P[b1]) * .5f - centre; var q = Vector3.Cross(s.P[a1] - s.P[a0], s.P[b1] - s.P[a0]); var flip = Vector3.Dot(q, s.N[a0] + s.N[b0]) < 0f; Tri(s, a0, a1, b1, flip); Tri(s, a0, b1, b0, flip);
            }
        }
        private static Vector3 Axis(int a, float s) { var v = Vector3.zero; v[a] = s; return v; }
        private static void Tri(Sheet s, int a, int b, int c, bool flip) { s.T.Add(a); s.T.Add(flip ? c : b); s.T.Add(flip ? b : c); }

        /// <summary>A beam from one point to another.</summary>
        public void Beam(string mat, Vector3 a, Vector3 b, float wide, float tall, float moss = .3f, float air = .9f, float bevel = .012f) { var d = b - a; if (d.sqrMagnitude < 1e-6f) return; Box(mat, (a + b) * .5f, Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > .98f ? Vector3.forward : Vector3.up), new Vector3(wide, tall, d.magnitude), moss, bevel, air); }

        /// <summary>A rope or a branch through many points, thinner or thicker along the way.</summary>
        public void Tube(string mat, IList<Vector3> way, Func<float, float> thick, int sides = 6, float sway = 0f, float moss = .25f, float air = .95f)
        {
            var s = S(mat); var seed = R(0f, 1f); var gone = 0f; var first = s.P.Count; var side = Vector3.zero;
            for (var i = 0; i < way.Count; i++)
            {
                var d = (way[Mathf.Min(i + 1, way.Count - 1)] - way[Mathf.Max(0, i - 1)]).normalized; if (i > 0) gone += (way[i] - way[i - 1]).magnitude; if (side == Vector3.zero) side = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized; side = Vector3.ProjectOnPlane(side, d).normalized; var up = Vector3.Cross(d, side); var t = i / (float)(way.Count - 1); var r = thick(t);
                for (var k = 0; k <= sides; k++) { var a = k * Mathf.PI * 2f / sides; var n = side * Mathf.Cos(a) + up * Mathf.Sin(a); Add(s, way[i] + n * r, n, new Vector2(k / (float)sides, gone), seed, 0f, sway * Mathf.Sin(t * Mathf.PI), air, .55f, Mathf.Clamp01(moss + n.y * .3f)); }
            }
            for (var i = 0; i + 1 < way.Count; i++) for (var k = 0; k < sides; k++) { int a = first + i * (sides + 1) + k, b = a + 1, c = a + sides + 1, d = c + 1; Tri(s, a, b, d, false); Tri(s, a, d, c, false); }
        }
        public void Rope(Vector3 a, Vector3 b, float sag, float thick = .018f, string mat = "rope", int parts = 0) { if (parts == 0) parts = Mathf.Clamp((int)((b - a).magnitude * 1.2f), 2, 26); var w = new Vector3[parts + 1]; for (var i = 0; i <= parts; i++) { var t = i / (float)parts; w[i] = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4f * t * (1f - t)); } Tube(mat, w, _ => thick, 5, sag > .2f ? .25f : 0f); }

        /// <summary>A lump: stones, bulbs, pumpkins.</summary>
        public void Lump(string mat, Vector3 at, Vector3 size, float rough = .12f, float moss = .4f, int round = 10, int ribs = 0, float seed = -1f)
        {
            var s = S(mat); if (seed < 0f) seed = R(0f, 1f); var first = s.P.Count; var high = round / 2 + 1; var pts = new Vector3[(high + 1) * (round + 1)];
            for (var i = 0; i <= high; i++) for (var k = 0; k <= round; k++) { float u = (k % round) * Mathf.PI * 2f / round, v = i * Mathf.PI / high; var n = new Vector3(Mathf.Sin(v) * Mathf.Cos(u), Mathf.Cos(v), Mathf.Sin(v) * Mathf.Sin(u)); var r = 1f + rough * (Mathf.PerlinNoise(n.x * 1.7f + seed * 50f, n.y * 1.7f + n.z * 1.3f + 7f) - .5f) * 2f; if (ribs > 0) r *= .86f + .14f * Mathf.Abs(Mathf.Sin(u * ribs * .5f)); pts[i * (round + 1) + k] = Vector3.Scale(n * r, size * .5f); }
            for (var i = 0; i <= high; i++) for (var k = 0; k <= round; k++) { var p = pts[i * (round + 1) + k]; var n = new Vector3(p.x / (size.x * size.x), p.y / (size.y * size.y), p.z / (size.z * size.z)).normalized; Add(s, at + p, n, new Vector2(k / (float)round, i / (float)high), seed, 1f, 0f, Mathf.Lerp(.5f, 1f, n.y * .5f + .5f), .5f, Mathf.Clamp01(moss * (.6f + n.y * .6f))); }
            for (var i = 0; i < high; i++) for (var k = 0; k < round; k++) { int a = first + i * (round + 1) + k, b = a + 1, c = a + round + 1, d = c + 1; Tri(s, a, b, d, false); Tri(s, a, d, c, false); }
        }

        /// <summary>A leaf or a blade: it starts at a point, goes one way and bends down.</summary>
        public void Leaf(string mat, Vector3 at, Vector3 way, Vector3 flat, float long_, float wide, float bend = .2f, float sway = .5f, float air = .9f, int parts = 2)
        {
            var s = S(mat); var seed = R(0f, 1f); way.Normalize(); var side = Vector3.Cross(way, flat).normalized; var first = s.P.Count;
            for (var i = 0; i <= parts; i++) { var t = i / (float)parts; var w = wide * .5f * Mathf.Sin(Mathf.Lerp(.35f, 3.05f, t)); var c = at + way * (long_ * t) + Vector3.down * (bend * long_ * t * t); var n = Vector3.Cross(side, way + Vector3.down * (2f * bend * t)).normalized; if (n.y < 0f) n = -n; for (var k = -1; k <= 1; k += 2) Add(s, c + side * (w * k), (n + side * (.25f * k)).normalized, new Vector2(k * .5f + .5f, t), seed, 0f, sway * t, Mathf.Lerp(air * .6f, air, t), t, .85f); }
            for (var i = 0; i < parts; i++) { var a = first + i * 2; Tri(s, a, a + 2, a + 1, false); Tri(s, a + 1, a + 2, a + 3, false); }
        }

        /// <summary>A flat piece with its picture from corner to corner: a lit window, a painted one, a sheet of paper.</summary>
        public void Pane(string mat, Vector3 at, Quaternion turn, float wide, float tall, float kind = 0f, float seed = -1f) { var s = S(mat); if (seed < 0f) seed = R(0f, 1f); var first = s.P.Count; for (var k = 0; k < 4; k++) { float x = k == 0 || k == 3 ? -.5f : .5f, y = k < 2 ? -.5f : .5f; Add(s, at + turn * new Vector3(x * wide, y * tall, 0f), turn * Vector3.forward, new Vector2(x + .5f, y + .5f), seed, kind, 0f, 1f, .5f, 0f); } Tri(s, first, first + 1, first + 2, false); Tri(s, first, first + 2, first + 3, false); }

        /// <summary>A round piece cut out of the middle of a picture.</summary>
        public void Disc(string mat, Vector3 at, Quaternion turn, float radius, float share = .43f, float kind = 0f) { const int n = 40; var s = S(mat); var first = Add(s, at, turn * Vector3.forward, new Vector2(.5f, .5f), .5f, kind, 0f, 1f, .5f, 0f); for (var i = 0; i < n; i++) { var a = i * 6.28318f / n; float x = Mathf.Cos(a), y = Mathf.Sin(a); Add(s, at + turn * new Vector3(x * radius, y * radius, 0f), turn * Vector3.forward, new Vector2(.5f + x * share, .5f + y * share), .5f, kind, 0f, 1f, .5f, 0f); } for (var i = 0; i < n; i++) Tri(s, first, first + 1 + i, first + 1 + (i + 1) % n, false); }

        /// <summary>A free grid of points, for rock and ground.</summary>
        public void Grid(string mat, int nx, int ny, Func<int, int, (Vector3 p, Vector3 n, float air, float edge, float moss)> at, Func<int, int, bool> hole = null, bool flip = false)
        {
            var s = S(mat); var first = s.P.Count; for (var i = 0; i < nx; i++) for (var j = 0; j < ny; j++) { var (p, n, air, edge, moss) = at(i, j); Add(s, p, n, new Vector2(p.x, p.z), .5f, 0f, 0f, air, edge, moss); }
            for (var i = 0; i + 1 < nx; i++) for (var j = 0; j + 1 < ny; j++) { if (hole != null && hole(i, j)) continue; int a = first + i * ny + j, b = a + 1, c = a + ny, d = c + 1; Tri(s, a, b, d, flip); Tri(s, a, d, c, flip); }
        }

        /// <summary>Points and triangles that somebody else has worked out.</summary>
        public void Skin(string mat, IList<(Vector3 p, Vector3 n, float air, float edge, float moss)> points, IList<int> triangles) { var s = S(mat); var first = s.P.Count; foreach (var (p, n, air, edge, moss) in points) Add(s, p, n, new Vector2(p.x, p.z), .5f, 0f, 0f, air, edge, moss); foreach (var t in triangles) s.T.Add(first + t); }

        public (Mesh mesh, string[] mats, int tris) Mesh(string name)
        {
            var m = new Mesh { name = name }; var keys = _sheets.Keys.OrderBy(k => k).ToArray(); int n = _sheets.Values.Sum(s => s.P.Count); m.indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(keys.SelectMany(k => _sheets[k].P).ToList()); m.SetNormals(keys.SelectMany(k => _sheets[k].N).ToList()); m.SetColors(keys.SelectMany(k => _sheets[k].C).ToList()); m.SetUVs(0, keys.SelectMany(k => _sheets[k].U).ToList()); m.SetUVs(1, keys.SelectMany(k => _sheets[k].E).ToList()); m.subMeshCount = keys.Length; int from = 0, tris = 0; for (var i = 0; i < keys.Length; i++) { m.SetTriangles(_sheets[keys[i]].T, i, false, from); from += _sheets[keys[i]].P.Count; tris += _sheets[keys[i]].T.Count / 3; }
            m.RecalculateBounds(); var b = m.bounds; b.Expand(.3f); m.bounds = b; return (m, keys, tris);
        }
    }
}
