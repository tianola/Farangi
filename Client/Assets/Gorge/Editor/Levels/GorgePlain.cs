using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>A plain drawing for every word of a map, so that a level can be walked before it has a look of its own.</summary>
    internal static class GorgePlain
    {
        private static float R(float a, float b) => Pile.R(a, b); private static readonly HashSet<string> Bare = new HashSet<string> { "hall", "rock", "flesh", "hole", "earth", "moss", "ground" };
        public static string Skin(string look) => look == "flesh" ? "velvet" : look == "hall" || look == "earth" || look == "path" ? "earth" : look == "rock" || look == "hole" ? "wall" : look == "sand" || look == "salt" ? "silver" : "soil";

        /// <summary>Wide ground, cut into the same triangles the feet use, in pieces the eye can leave out. Its edge hangs down a little, so that nobody sees under it.</summary>
        public static IEnumerable<(string name, Pile pile)> Ground(Land l, string mat = null, float skirt = 2.5f)
        {
            mat ??= Skin(l.Look); const int wide = 40; Vector3 P(int i, int j) => new Vector3(l.X0 + i * l.Cell, l.Knot(i, j), l.Z0 + j * l.Cell); float H(int i, int j, float other) { var h = l.Knot(Mathf.Clamp(i, 0, l.Across), Mathf.Clamp(j, 0, l.Along)); return float.IsNaN(h) ? other : h; }
            Vector3 Up(int i, int j) { var h = l.Knot(i, j); return new Vector3(H(i - 1, j, h) - H(i + 1, j, h), l.Cell * 2f, H(i, j - 1, h) - H(i, j + 1, h)).normalized; }
            for (var a = 0; a < l.Across; a += wide) for (var b = 0; b < l.Along; b += wide)
            {
                var v = new List<(Vector3, Vector3, float, float, float)>(); var t = new List<int>(); var at = new Dictionary<(int, int), int>(); int I(int i, int j) { if (!at.TryGetValue((i, j), out var id)) { var n = Up(i, j); var p = P(i, j); at[(i, j)] = id = v.Count; v.Add((p, n, Mathf.Clamp01(.7f + n.y * .3f), .5f, Mathf.Clamp01((n.y - .55f) * 1.4f * GorgeRock.Damp(p.y)))); } return id; }
                void Tri((int, int) x, (int, int) y, (int, int) z) { foreach (var (i, j) in new[] { x, y, z }) if (float.IsNaN(l.Knot(i, j))) return; t.Add(I(x.Item1, x.Item2)); t.Add(I(y.Item1, y.Item2)); t.Add(I(z.Item1, z.Item2)); }
                int c = Mathf.Min(l.Across, a + wide), d = Mathf.Min(l.Along, b + wide); for (var i = a; i < c; i++) for (var j = b; j < d; j++) { Tri((i, j), (i, j + 1), (i + 1, j + 1)); Tri((i, j), (i + 1, j + 1), (i + 1, j)); }
                void Hang(int i0, int j0, int i1, int j1, Vector3 out_) { if (float.IsNaN(l.Knot(i0, j0)) || float.IsNaN(l.Knot(i1, j1))) return; var k = v.Count; foreach (var p in new[] { P(i0, j0), P(i1, j1) }) { v.Add((p, out_, .7f, .5f, .1f)); v.Add((p + Vector3.down * skirt, out_, .3f, .5f, 0f)); } var flip = Vector3.Dot(Vector3.Cross(v[k + 2].Item1 - v[k].Item1, v[k + 3].Item1 - v[k].Item1), out_) < 0f; t.AddRange(flip ? new[] { k, k + 3, k + 2, k, k + 1, k + 3 } : new[] { k, k + 2, k + 3, k, k + 3, k + 1 }); }
                for (var i = a; i < c; i++) { if (b == 0) Hang(i, 0, i + 1, 0, Vector3.back); if (d == l.Along) Hang(i, l.Along, i + 1, l.Along, Vector3.forward); } for (var j = b; j < d; j++) { if (a == 0) Hang(0, j, 0, j + 1, Vector3.left); if (c == l.Across) Hang(l.Across, j, l.Across, j + 1, Vector3.right); }
                if (t.Count == 0) continue; var pile = new Pile(); pile.Skin(mat, v, t); yield return ($"{l.Id} {a} {b}", pile);
            }
        }

        /// <summary>A floor: packed ground where the map says so, boards and a rope to hold on to everywhere else.</summary>
        public static void Deck(Pile p, Deck d, GorgeTimber timber)
        {
            var turn = Quaternion.Euler(0f, d.Yaw, 0f); Vector3 W(float x, float up, float z) { var w = d.World(x, z); return new Vector3(w.x, w.y + up, w.z); } var tilt = turn * Quaternion.Euler(-Mathf.Atan(d.Slope) * Mathf.Rad2Deg, 0f, 0f);
            if (Bare.Contains(d.Look))
            {
                int nx = Mathf.Max(2, Mathf.CeilToInt(d.HalfX / .8f) + 1), nz = Mathf.Max(2, Mathf.CeilToInt(d.HalfZ / .8f) + 1); var up = tilt * Vector3.up; p.Grid(Skin(d.Look), nx, nz, (i, j) => { float x = Mathf.Lerp(-d.HalfX, d.HalfX, i / (nx - 1f)), z = Mathf.Lerp(-d.HalfZ, d.HalfZ, j / (nz - 1f)); var at = W(x, 0f, z); var worn = GorgeRock.Noise(at.x * .23f, at.z * .23f); return (at + Vector3.down * (.012f + .012f * worn), up, .86f + .1f * worn, .5f - .12f * worn, 0f); });
                foreach (var s in new[] { -1f, 1f }) { p.Beam(Skin(d.Look), W(s * d.HalfX, -.32f, -d.HalfZ), W(s * d.HalfX, -.32f, d.HalfZ), .3f, .56f, 0f, .6f); p.Beam(Skin(d.Look), W(-d.HalfX, -.32f, s * d.HalfZ), W(d.HalfX, -.32f, s * d.HalfZ), .3f, .56f, 0f, .6f); } return;
            }
            if (d.Slope != 0f) { var n = Mathf.Max(2, Mathf.RoundToInt(Mathf.Abs(d.Slope) * d.HalfZ * 2f / .2f)); for (var i = 0; i < n; i++) p.Box("wood", W(0f, -.035f, -d.HalfZ + d.HalfZ * 2f * (i + .5f) / n), turn, new Vector3(d.HalfX * 2f, .065f, d.HalfZ * 2f / n + .05f), 0f); foreach (var s in new[] { -1f, 1f }) p.Beam("iron", W(s * (d.HalfX - .1f), -.2f, -d.HalfZ), W(s * (d.HalfX - .1f), -.2f, d.HalfZ), .09f, .16f, 0f); }
            else { var n = Mathf.Max(1, Mathf.RoundToInt(d.HalfX * 2f / .3f)); for (var i = 0; i < n; i++) for (var z = -d.HalfZ; z < d.HalfZ - .01f; z += 4f) { var to = Mathf.Min(d.HalfZ, z + 4f); p.Box("wood", W(-d.HalfX + d.HalfX * 2f * (i + .5f) / n, -.035f + R(-.005f, .005f), (z + to) * .5f), turn, new Vector3(d.HalfX * 2f / n - .012f, .07f, to - z - .012f), 0f, .008f); } for (var z = -d.HalfZ + .2f; z < d.HalfZ; z += 2f) p.Beam("iron", W(-d.HalfX, -.14f, z), W(d.HalfX, -.14f, z), .08f, .12f, 0f); }
            void Rail(float x0, float z0, float x1, float z1) { var n = Mathf.Max(1, Mathf.RoundToInt(new Vector2(x1 - x0, z1 - z0).magnitude / 1.5f)); Vector3? last = null; for (var i = 0; i <= n; i++) { var a = W(Mathf.Lerp(x0, x1, i / (float)n), 0f, Mathf.Lerp(z0, z1, i / (float)n)); if (!timber.Open(d, a)) { last = null; continue; } var top = a + Vector3.up * 1.02f; p.Beam("iron", a + Vector3.down * .2f, top, .05f, .05f, 0f); if (last is { } l) { p.Rope(l, top, .04f, .018f); p.Rope(l + Vector3.down * .5f, top + Vector3.down * .5f, .05f, .014f); } last = top; } }
            foreach (var s in new[] { -1f, 1f }) { Rail(s * (d.HalfX - .06f), -d.HalfZ, s * (d.HalfX - .06f), d.HalfZ); if (d.Slope == 0f) Rail(-d.HalfX, s * (d.HalfZ - .06f), d.HalfX, s * (d.HalfZ - .06f)); }
        }

        /// <summary>Whatever stands in the way, in the shape the rules give it.</summary>
        public static void Solid(Pile p, Block b)
        {
            var at = new Vector3(b.X, b.Y, b.Z); var turn = Quaternion.Euler(0f, b.Yaw, 0f); var size = new Vector3(b.HalfX * 2f, b.Tall, b.HalfZ * 2f);
            if (b.HalfZ <= 0f) { var n = Mathf.Max(3, Mathf.CeilToInt(b.Tall / 1.6f) + 1); var way = Enumerable.Range(0, n).Select(i => at + Vector3.up * (b.Tall * i / (n - 1f))).ToList(); var iron = b.Look == "drum" || b.Look == "post"; if (b.Look == "heart") p.Lump("velvet", at + Vector3.up * b.Tall * .5f, new Vector3(b.HalfX * 2f, b.Tall, b.HalfX * 2f), .2f, 0f, 22); else p.Tube(iron ? "iron" : "wall", way, t => b.HalfX * (iron ? 1f : 1f + .12f * GorgeRock.Noise(b.X + t * 5f, b.Z)), 14, 0f, 0f); if (iron) p.Lump("iron", at + Vector3.up * b.Tall, new Vector3(b.HalfX * 2f, .06f, b.HalfX * 2f), 0f, 0f, 14); return; }
            if (b.Look == "speakers") { const float box = 1.1f; int nx = Mathf.Max(1, Mathf.RoundToInt(size.x / box)), ny = Mathf.Max(1, Mathf.RoundToInt(size.y / box)); float sx = size.x / nx, sy = size.y / ny; for (var i = 0; i < nx; i++) for (var j = 0; j < ny; j++) { var c = at + turn * new Vector3(-b.HalfX + sx * (i + .5f), sy * (j + .5f), 0f); var out_ = R(-.12f, 0f); p.Box("front#dark", c + turn * new Vector3(0f, 0f, out_), turn, new Vector3(sx - .03f, sy - .03f, size.z - .3f), 0f, .02f); var r = Mathf.Min(sx, sy) * .36f; p.Lump("iron", c + turn * new Vector3(0f, 0f, out_ - size.z * .5f + .15f), new Vector3(r * 2f, r * 2f, .12f), 0f, 0f, 14); } return; }
            if (b.Look == "tent") { var top = at + Vector3.up * b.Tall; Vector3 C(float x, float z) => at + turn * new Vector3(x * b.HalfX, 0f, z * b.HalfZ); foreach (var s in new[] { -1f, 1f }) { var side = C(s, 0f); p.Box("canvas", (side + top) * .5f, Quaternion.LookRotation(turn * Vector3.forward, Vector3.Cross(turn * Vector3.forward, top - side) * -s), new Vector3((top - side).magnitude, .03f, size.z), 0f, .005f); } return; }
            p.Box(b.Look == "truck" ? "front#roof" : b.Look == "throne" ? "iron" : b.Look == "desk" ? "wood#dark" : "wood", at + Vector3.up * b.Tall * .5f, turn, size, 0f, .03f); if (b.Look == "truck") foreach (var x in new[] { -1f, 1f }) foreach (var z in new[] { -.6f, .6f }) { var alongX = b.HalfX > b.HalfZ; p.Lump("front#dark", at + turn * (alongX ? new Vector3(z * b.HalfX, .5f, x * b.HalfZ) : new Vector3(x * b.HalfX, .5f, z * b.HalfZ)), alongX ? new Vector3(1f, 1f, .3f) : new Vector3(.3f, 1f, 1f), 0f, 0f, 14); }
        }

        /// <summary>Somebody dark, for whoever has no body yet.</summary>
        public static Pile Figure() { var p = new Pile(); p.Lump("front#dark", new Vector3(0f, .95f, 0f), new Vector3(.52f, 1.15f, .36f), .1f, 0f, 12); p.Lump("front#dark", new Vector3(0f, 1.66f, .02f), new Vector3(.3f, .36f, .3f), .06f, 0f, 12); foreach (var s in new[] { -1f, 1f }) { p.Tube("front#dark", new[] { new Vector3(s * .13f, .75f, 0f), new Vector3(s * .15f, .38f, .03f), new Vector3(s * .15f, .02f, 0f) }, t => .1f - .03f * t, 8, 0f, 0f); p.Tube("front#dark", new[] { new Vector3(s * .25f, 1.38f, 0f), new Vector3(s * .36f, 1.02f, .05f), new Vector3(s * .34f, .68f, .16f) }, t => .075f - .025f * t, 8, 0f, 0f); p.Lump("bulb", new Vector3(s * .065f, 1.7f, .15f), Vector3.one * .035f, 0f, 0f, 6); } return p; }

        /// <summary>The handle of a mechanism, lying where the hand of the rules lies. The first child is what the hand moves.</summary>
        public static (Pile still, Pile moves) Handle(string kind)
        {
            var still = new Pile(); var moves = new Pile(); var c = GorgeReach.Centre; const float r = GorgeReach.Arm;
            if (kind == Grip.Crank) { still.Beam("wood#trim", new Vector3(0f, 0f, c.z + .16f), new Vector3(0f, c.y + .2f, c.z + .16f), .2f, .2f, .2f); moves.Tube("iron", new[] { new Vector3(0f, 0f, -.02f), new Vector3(0f, 0f, .2f) }, _ => .05f, 9, 0f, 0f); moves.Beam("wood", Vector3.zero, new Vector3(0f, r * .8f, 0f), .07f, .05f, 0f); moves.Tube("wood#trim", new[] { new Vector3(0f, r * .8f, .03f), new Vector3(0f, r * .8f, -.13f) }, _ => .032f, 9, 0f, 0f); }
            else if (kind == Grip.Lever) { still.Beam("iron", new Vector3(0f, 0f, c.z + .1f), new Vector3(0f, c.y + .5f, c.z + .1f), .16f, .08f, 0f); moves.Beam("wood", new Vector3(0f, 0f, .1f), new Vector3(0f, 0f, -.06f), .05f, .05f, 0f); moves.Tube("wood#trim", new[] { new Vector3(-.12f, 0f, -.06f), new Vector3(.12f, 0f, -.06f) }, _ => .03f, 9, 0f, 0f); }
            else if (kind == Grip.Slide) { still.Box("iron", new Vector3(0f, c.y - .04f, c.z + .06f), Quaternion.identity, new Vector3(r * 2f, .07f, .1f), 0f); still.Beam("wood#trim", new Vector3(0f, 0f, c.z + .1f), new Vector3(0f, c.y - .06f, c.z + .1f), .16f, .16f, .1f); moves.Box("wood#trim", Vector3.zero, Quaternion.identity, new Vector3(.07f, .12f, .09f), 0f); }
            else { for (var i = -12; i <= 12; i++) { var y = i * GorgeReach.Knot; moves.Tube("rope", new[] { new Vector3(0f, y, 0f), new Vector3(0f, y + GorgeReach.Knot, 0f) }, _ => .022f, 6, 0f, 0f); if (i % 2 == 0) moves.Lump("rope", new Vector3(0f, y, 0f), Vector3.one * .075f, 0f, 0f, 8); } still.Beam("wood#trim", new Vector3(-.4f, c.y + 1.5f, c.z), new Vector3(.4f, c.y + 1.5f, c.z), .1f, .1f, .1f); }
            return (still, moves);
        }
    }
}
