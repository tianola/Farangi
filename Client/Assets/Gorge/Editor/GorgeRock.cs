using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>The two cliffs and the ground of the farm. Rock grows wherever the map leaves room and stays out of every way people use.</summary>
    internal sealed class GorgeRock
    {
        private struct Room { public float X0, X1, Y0, Y1, Z0, Z1; }
        private readonly List<Room> _rooms = new List<Room>(); private readonly GorgePlace _place;
        public readonly float[] Xs, Ys; private readonly List<Hollow> _open = new List<Hollow>(); /* mouths of caves that a level draws itself */ private readonly float[,] _near, _far; private readonly float[] _farTop, _nearTop;

        /// <summary>Whether open air lies behind one of the cliffs and not between them.</summary>
        public static bool Behind(Hollow h) => h.Low.z < -.5f || h.High.z > 45.5f;

        /// <summary>Own says which levels draw their caves themselves. The cliff only opens where such a cave comes out.</summary>
        public GorgeRock(GorgePlace place, Func<string, bool> own = null)
        {
            own ??= _ => false; _open.AddRange(place.Hollows.Where(h => own(h.Level) && Behind(h) && h.Shift == null).Select(GorgeHollow.Toward)); void Add(Room r, string level) { if (own(level)) { if (r.Z0 > 45f || r.Z1 < 0f) return; r.Z1 = Mathf.Min(r.Z1, 44.9f); r.Z0 = Mathf.Max(r.Z0, .1f); } _rooms.Add(r); }
            _place = place; const float head = 3.3f;
            foreach (var d in place.Decks)
            {
                if (d.Look == "earth" || d.Look == "moss") continue; if (d is Land l)
                {
                    const int step = 4; for (var i = 0; i < l.Across; i += step) for (var j = 0; j < l.Along; j += step) { float low = 1e9f, high = -1e9f; for (var a = i; a <= Mathf.Min(l.Across, i + step); a++) for (var b = j; b <= Mathf.Min(l.Along, j + step); b++) { var h = l.Knot(a, b); if (float.IsNaN(h)) continue; low = Mathf.Min(low, h); high = Mathf.Max(high, h); } if (low <= high) Add(new Room { X0 = l.X0 + i * l.Cell - .25f, X1 = l.X0 + Mathf.Min(l.Across, i + step) * l.Cell + .25f, Y0 = low - .02f, Y1 = high + head, Z0 = l.Z0 + j * l.Cell, Z1 = l.Z0 + Mathf.Min(l.Along, j + step) * l.Cell }, d.Level); } continue;
                }
                var under = d.Look == "rock" ? .02f : .75f; // the farm is the rock's own top
                // Sloped decks are cut in short pieces, each with its own height.
                var parts = d.Slope == 0f ? 1 : Mathf.CeilToInt(d.HalfZ * 2f / 1.2f); for (var i = 0; i < parts; i++)
                {
                    float a = -d.HalfZ + d.HalfZ * 2f * i / parts, b = -d.HalfZ + d.HalfZ * 2f * (i + 1) / parts; var c = new[] { d.World(-d.HalfX, a), d.World(d.HalfX, a), d.World(-d.HalfX, b), d.World(d.HalfX, b) };
                    Add(new Room { X0 = c.Min(p => p.x) - .25f, X1 = c.Max(p => p.x) + .25f, Y0 = c.Min(p => p.y) - under, Y1 = c.Max(p => p.y) + head, Z0 = c.Min(p => p.z), Z1 = c.Max(p => p.z) }, d.Level);
                }
            }
            foreach (var c in place.Climbs) if (!own(c.Level) || c.Foot.z > 0f && c.Head.z < 45f) Way(new Vector3(c.Foot.x, c.Foot.y, c.Foot.z), new Vector3(c.Head.x, c.Head.y + 2f, c.Head.z), .9f, 1f);
            foreach (var c in place.Cars) for (var i = 0; i + 1 < c.Stops.Length; i++) Way(V(c.Stops[i]), V(c.Stops[i + 1]), 1.5f, 3.4f);
            foreach (var h in place.Kind("hoist")) { var w = GorgeLook.HoistWay(place, h.Id); for (var i = 0; i + 1 < w.Length; i++) Way(w[i], w[i + 1], .9f, 1.6f); }

            float west = -42f, east = 38f; foreach (var r in _rooms) { west = Mathf.Min(west, r.X0 - 3f); east = Mathf.Max(east, r.X1 + 3f); } Xs = Steps(west, east, .55f, Mathf.Max(105f, Mathf.Max(-west, east) + 40f)); // as fine as the widest level needs it
            Ys = Down(); _near = new float[Xs.Length, Ys.Length]; _far = new float[Xs.Length, Ys.Length]; _nearTop = Xs.Select(x => Hill(x, 0f)).ToArray(); _farTop = Xs.Select(x => 25f + 7f * Noise(x * .06f, 3.3f)).ToArray();
            for (var i = 0; i < Xs.Length; i++) for (var j = 0; j < Ys.Length; j++) { float x = Xs[i], y = Y(i, j, false); _near[i, j] = Mathf.Min(Bulk(x, y, 0f) + Rim(x, y), Limit(x, y, false)); y = Y(i, j, true); _far[i, j] = Mathf.Min(Bulk(x, y, 60f), Limit(x, y, true)); }
        }

        public static Vector3 V(P3 p) => new Vector3(p.x, p.y, p.z);
        private void Way(Vector3 a, Vector3 b, float wide, float tall) { var n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 1.5f)); for (var i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); _rooms.Add(new Room { X0 = p.x - wide, X1 = p.x + wide, Y0 = p.y - 1f, Y1 = p.y + tall, Z0 = p.z - wide, Z1 = p.z + wide }); } }
        private static float[] Steps(float from, float to, float step, float end) { var r = new List<float>(); for (var x = from; x <= to + .01f; x += step) r.Add(x); var s = step; for (var x = to; x < end;) { s *= 1.16f; x += s; r.Add(x); } s = step; for (var x = from; x > -end;) { s *= 1.16f; x -= s; r.Insert(0, x); } return r.ToArray(); }
        private static float[] Down() { var r = new List<float> { 0f, .12f, .35f, .7f }; for (var y = 1.2f; y < 88f; y += .55f) r.Add(y); for (var y = 88f; y < 212f; y += .8f) r.Add(y); var s = .8f; for (var y = 212f; y < 260f; y += s) { r.Add(y); s *= 1.2f; } return r.ToArray(); }
        // The far wall starts higher, so its rows are stretched over the part above the farm.
        private float Y(int i, int j, bool far) { var d = Ys[j]; var top = far ? _farTop[i] : _nearTop[i]; return far ? top - d * (1f + (top / 88f) * Mathf.Clamp01(1f - d / 200f)) : top * Mathf.Clamp01(1f - d / 6f) - d; }

        /// <summary>How much grows on the rock at a height: a lot at the top, little by the fronts, a lot again in the forest.</summary>
        public static float Damp(float y) => Mathf.Max(Mathf.InverseLerp(-78f, -8f, y), .85f * Smooth(-77f, -84f, y) * Smooth(-124f, -114f, y), .5f * Smooth(-196f, -203f, y));
        public static float Noise(float x, float y) => Mathf.PerlinNoise(x + 131.7f, y + 217.3f) * 2f - 1f;
        private static float Ridge(float x, float y) => 1f - Mathf.Abs(Noise(x, y)) * 2f;
        private static float Smooth(float a, float b, float v) { var t = Mathf.Clamp01((v - a) / (b - a)); return t * t * (3f - 2f * t); }

        // Broad swells, upright ribs and ledges that lie almost level.
        private static float Bulk(float x, float y, float seed)
        {
            float bent = y + 3.4f * Noise(x * .06f + seed, y * .05f) + .8f * Noise(x * .21f + seed, y * .11f), big = 1.5f * Noise(x * .055f + seed, y * .045f), ribs = .75f * Ridge(x * .16f + seed, y * .05f + 5f) - .3f, ledge = Mathf.Repeat(bent / 3.1f, 1f); ledge = .7f * Mathf.Clamp01(.5f + 1.2f * Noise(x * .09f + seed, y * .12f)) * Smooth(0f, .82f, ledge) * (1f - Smooth(.86f, 1f, ledge));
            return big + ribs - ledge - .2f + .34f * Noise(x * .42f + seed, y * .48f) + .15f * Ridge(x * 1.1f + seed, y * .9f) + .07f * Noise(x * 2.3f, y * 2.6f + seed);
        }
        // The tongue of rock under the rim, where the telephone hangs.
        private static float Rim(float x, float y) => y > .5f ? 0f : 4.3f * (1f - Smooth(4.6f, 7.6f, Mathf.Abs(x))) * (1f - Smooth(.8f, 9f, -y));

        // How far out the rock may come at this place. Away from the way it may come out again, slowly.
        private float Limit(float x, float y, bool far)
        {
            var most = 9f; foreach (var r in _rooms) { var out_ = Mathf.Max(0f, Mathf.Max(r.X0 - x, x - r.X1), r.Y0 - y, y - r.Y1); if (out_ > 8f) continue; if (far ? r.Z1 < 30f : r.Z0 > 20f) continue; var edge = far ? 45f - r.Z1 : r.Z0; var v = edge - .06f + .85f * out_; if (v < most) most = v; } return most;
        }

        private static float At(float[] line, float v, out int i) { i = Array.BinarySearch(line, v); if (i < 0) i = Mathf.Clamp(~i - 1, 0, line.Length - 2); else i = Mathf.Min(i, line.Length - 2); return Mathf.Clamp01((v - line[i]) / (line[i + 1] - line[i])); }
        /// <summary>Where the rock stands at a height, as a world z.</summary>
        public float Front(float x, float y, bool far)
        {
            var u = At(Xs, x, out var i); var best = 0; var gap = 1e9f; for (var j = 0; j < Ys.Length; j++) { var g = Mathf.Abs(Y(i, j, far) - y); if (g < gap) { gap = g; best = j; } } var t = far ? _far : _near; var d = Mathf.Lerp(t[i, best], t[i + 1, best], u); return far ? 45f - d : d;
        }
        /// <summary>How high the top of the other side stands.</summary>
        public float Top(float x) { var u = At(Xs, x, out var i); return Mathf.Lerp(_farTop[i], _farTop[i + 1], u); }
        /// <summary>Whether a box stays out of every way, and has rock behind it if it leans on a cliff.</summary>
        public bool Free(float x0, float x1, float y0, float y1, float z0, float z1) { foreach (var r in _rooms) if (x1 > r.X0 && x0 < r.X1 && y1 > r.Y0 && y0 < r.Y1 && z1 > r.Z0 && z0 < r.Z1) return false; return !Mouth(x0, x1, y0, y1, z0, z1); }
        // Where the cliff is cut out for a cave there is nothing to stand on or hang from.
        private bool Mouth(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            if (_open.Count == 0) return false; for (var i = 0; i < 3; i++) for (var j = 0; j < 3; j++) { float x = Mathf.Lerp(x0, x1, i * .5f), y = Mathf.Lerp(y0, y1, j * .5f); foreach (var far in new[] { false, true }) { var z = Front(x, y, far); if (z0 - 3f < z && z1 + 3f > z && GorgeHollow.Inside(_open, new Vector3(x, y, z))) return true; } } return false;
        }

        // ---- the farm's ground ----

        public static float Hill(float x, float z)
        {
            var out_ = Mathf.Max(Smooth(21f, 46f, Mathf.Abs(x + 0f)), Smooth(25.5f, 48f, -z)); var h = out_ * (6f + 5f * Noise(x * .05f, z * .05f)); return h + (1f - out_) * .035f * Noise(x * .8f, z * .8f);
        }
        public static float Worn(float x, float z)
        {
            // Bare earth: around the beds, and the paths feet have made between door, well, beds, rim and cable car.
            var v = 1f - Smooth(.2f, 1.6f, Mathf.Max(Mathf.Abs(x + 11.9f) - 5f, Mathf.Abs(z + 14.9f) - 3.9f)); foreach (var (a, b) in new[] { (new Vector2(13f, -14f), new Vector2(3f, -9f)), (new Vector2(3f, -9f), new Vector2(-4.5f, -14.8f)), (new Vector2(3f, -9f), new Vector2(2.5f, 1.6f)), (new Vector2(-4.5f, -14.8f), new Vector2(-8f, -13f)), (new Vector2(3f, -9f), new Vector2(-8f, -1.2f)), (new Vector2(-8f, -1.2f), new Vector2(-16.5f, -.2f)) }) { var p = new Vector2(x, z); var t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude); var bend = .5f * Noise(x * .3f, z * .3f); v = Mathf.Max(v, 1f - Smooth(.45f, 1.25f, (p - Vector2.Lerp(a, b, t)).magnitude + bend)); }
            return v;
        }

        public IEnumerable<(string name, Pile pile)> Build()
        {
            for (var side = 0; side < 2; side++)
            {
                var far = side == 1; const int wide = 40, tall = 44; Vector3 P(int i, int j) { i = Mathf.Clamp(i, 0, Xs.Length - 1); j = Mathf.Clamp(j, 0, Ys.Length - 1); var d = (far ? _far : _near)[i, j]; return new Vector3(Xs[i], Y(i, j, far), far ? 45f - d : d); }
                for (var a = 0; a < Xs.Length - 1; a += wide) for (var b = 0; b < Ys.Length - 1; b += tall)
                {
                    int i0 = a, j0 = b, nx = Mathf.Min(wide, Xs.Length - 1 - a) + 1, ny = Mathf.Min(tall, Ys.Length - 1 - b) + 1; var pile = new Pile(); pile.Grid("wall", nx, ny, (u, v) =>
                    {
                        int i = i0 + u, j = j0 + v; var p = P(i, j); var n = Vector3.Cross(P(i, j + 1) - P(i, j - 1), P(i + 1, j) - P(i - 1, j)).normalized; if (n.z < 0f != far) n = -n; var mid = (P(i - 2, j).z + P(i + 2, j).z + P(i, j - 2).z + P(i, j + 2).z) * .25f; var stands = (p.z - mid) * (far ? -1f : 1f);
                        var wet = Mathf.Max(Smooth(-70f, 6f, p.y), Damp(p.y)); return (p, n, Mathf.Clamp01(.82f + stands * .9f + n.y * .25f), Mathf.Clamp01(.5f + stands * .55f), Mathf.Clamp01((.02f + n.y * 1.5f + .38f * Noise(p.x * .25f, p.y * .2f)) * (.35f + .65f * wet)));
                    }, _open.Count == 0 ? (Func<int, int, bool>)null : (u, v) => GorgeHollow.Inside(_open, P(i0 + u, j0 + v)) && GorgeHollow.Inside(_open, P(i0 + u + 1, j0 + v)) && GorgeHollow.Inside(_open, P(i0 + u, j0 + v + 1)) && GorgeHollow.Inside(_open, P(i0 + u + 1, j0 + v + 1)), far); yield return ((far ? "Far cliff " : "Near cliff ") + a + " " + b, pile);
                }
            }
            // ground: the last row lies on the edge of the cliff
            for (var far = 0; far < 2; far++)
            {
                const int rows = 60; Vector3 G(int i, int j) { i = Mathf.Clamp(i, 0, Xs.Length - 1); j = Mathf.Clamp(j, 0, rows - 1); var t = 1f - j / (rows - 1f); if (far == 1) { var d = 60f * t * t; return new Vector3(Xs[i], _farTop[i] + d * .12f + t * 3f * Noise(Xs[i] * .08f, d * .1f), 45f - _far[i, 0] + d); } var edge = _near[i, 0]; var z = edge - 72f * Mathf.Pow(t, 1.35f); return new Vector3(Xs[i], j == rows - 1 ? _nearTop[i] : Hill(Xs[i], Mathf.Min(0f, z)), z); }
                const int wide = 40; for (var a = 0; a < Xs.Length - 1; a += wide) { var i0 = a; var nx = Mathf.Min(wide, Xs.Length - 1 - a) + 1; var f = far == 1; var pile = new Pile(); pile.Grid("soil", nx, rows, (u, j) => { var i = i0 + u; var p = G(i, j); var n = Vector3.Cross(G(i, j + 1) - G(i, j - 1), G(i + 1, j) - G(i - 1, j)).normalized; if (n.y < 0f) n = -n; var worn = f ? 0f : Worn(p.x, p.z); return (p, n, .95f, .5f - .12f * worn, Mathf.Clamp01((.86f + .2f * Noise(p.x * .3f, p.z * .3f)) * (1f - worn))); }, null, f); yield return ((f ? "Far ground " : "Ground ") + a, pile); }
            }
        }

        // ---- what grows on the houses ----

        private static Vector3 Any(float up = .2f) { var v = UnityEngine.Random.onUnitSphere; v.y = Mathf.Abs(v.y) + up; return v.normalized; }
        public static void Fern(Pile p, Vector3 at, Vector3 out_, float size, string mat = "fern")
        {
            var n = 6 + Pile.Dice.Next(4); for (var k = 0; k < n; k++)
            {
                var a = k * 6.283f / n + Pile.R(-.3f, .3f); var way = (new Vector3(Mathf.Cos(a), .75f, Mathf.Sin(a)) + out_ * .8f).normalized; var side = Vector3.Cross(way, Vector3.up).normalized; var long_ = size * Pile.R(.7f, 1.2f); Vector3 S(float t) => at + way * (long_ * t) + Vector3.down * (long_ * .55f * t * t);
                for (var i = 1; i < 9; i++) { var t = i / 9f; var w = long_ * .30f * Mathf.Sin(Mathf.Lerp(.5f, 3f, t)); var c = S(t); foreach (var s in new[] { -1f, 1f }) p.Leaf(mat, c, side * s + way * .45f, Vector3.up, w, w * .34f, .25f, .35f + .3f * t, .9f, 1); }
            }
        }
        public static void Hanging(Pile p, Vector3 at, float long_, Vector3 out_)
        {
            var n = Mathf.Max(3, (int)(long_ * 2.2f)); var way = new Vector3[n + 1]; var x = Pile.R(0f, 9f); for (var i = 0; i <= n; i++) { var t = i / (float)n; way[i] = at + Vector3.down * (long_ * t) + out_ * (.10f + .12f * Mathf.Sin(t * 5f + x)) + Vector3.right * (.12f * Mathf.Sin(t * 7f + x)); } p.Tube("stem", way, t => .012f * (1f - .6f * t), 3, .5f, .6f); foreach (var c in way) for (var k = 0; k < 3; k++) p.Leaf("creeper", c, Any() + Vector3.down * .9f + out_ * .4f, out_, Pile.R(.09f, .18f), Pile.R(.07f, .11f), .2f, .6f, .9f, 1);
        }
    }
}
