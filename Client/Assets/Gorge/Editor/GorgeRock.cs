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
        public readonly float[] Xs, Ys; private readonly float[,] _near, _far; private readonly float[] _farTop, _nearTop;

        public GorgeRock(GorgePlace place)
        {
            _place = place; const float head = 3.3f;
            foreach (var d in place.Decks)
            {
                if (d.Look == "earth" || d.Look == "moss") continue; var under = d.Look == "rock" ? .02f : .75f; // the farm is the rock's own top
                // Sloped decks are cut in short pieces, each with its own height.
                var parts = d.Slope == 0f ? 1 : Mathf.CeilToInt(d.HalfZ * 2f / 1.2f); for (var i = 0; i < parts; i++)
                {
                    float a = -d.HalfZ + d.HalfZ * 2f * i / parts, b = -d.HalfZ + d.HalfZ * 2f * (i + 1) / parts; var c = new[] { d.World(-d.HalfX, a), d.World(d.HalfX, a), d.World(-d.HalfX, b), d.World(d.HalfX, b) };
                    _rooms.Add(new Room { X0 = c.Min(p => p.x) - .25f, X1 = c.Max(p => p.x) + .25f, Y0 = c.Min(p => p.y) - under, Y1 = c.Max(p => p.y) + head, Z0 = c.Min(p => p.z), Z1 = c.Max(p => p.z) });
                }
            }
            foreach (var c in place.Climbs) Way(new Vector3(c.Foot.x, c.Foot.y, c.Foot.z), new Vector3(c.Head.x, c.Head.y + 2f, c.Head.z), .9f, 1f);
            foreach (var c in place.Cars) for (var i = 0; i + 1 < c.Stops.Length; i++) Way(V(c.Stops[i]), V(c.Stops[i + 1]), 1.5f, 3.4f);
            foreach (var h in place.Kind("hoist")) { var w = GorgeLook.HoistWay(place, h.Id); for (var i = 0; i + 1 < w.Length; i++) Way(w[i], w[i + 1], .9f, 1.6f); }

            Xs = Steps(-42f, 38f, .55f, 105f); Ys = Down(); _near = new float[Xs.Length, Ys.Length]; _far = new float[Xs.Length, Ys.Length]; _nearTop = Xs.Select(x => Hill(x, 0f)).ToArray(); _farTop = Xs.Select(x => 25f + 7f * Noise(x * .06f, 3.3f)).ToArray();
            for (var i = 0; i < Xs.Length; i++) for (var j = 0; j < Ys.Length; j++) { float x = Xs[i], y = Y(i, j, false); _near[i, j] = Mathf.Min(Bulk(x, y, 0f) + Rim(x, y), Limit(x, y, false)); y = Y(i, j, true); _far[i, j] = Mathf.Min(Bulk(x, y, 60f), Limit(x, y, true)); }
        }

        public static Vector3 V(P3 p) => new Vector3(p.x, p.y, p.z);
        private void Way(Vector3 a, Vector3 b, float wide, float tall) { var n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 1.5f)); for (var i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); _rooms.Add(new Room { X0 = p.x - wide, X1 = p.x + wide, Y0 = p.y - 1f, Y1 = p.y + tall, Z0 = p.z - wide, Z1 = p.z + wide }); } }
        private static float[] Steps(float from, float to, float step, float end) { var r = new List<float>(); for (var x = from; x <= to + .01f; x += step) r.Add(x); var s = step; for (var x = to; x < end;) { s *= 1.16f; x += s; r.Add(x); } s = step; for (var x = from; x > -end;) { s *= 1.16f; x -= s; r.Insert(0, x); } return r.ToArray(); }
        private static float[] Down() { var r = new List<float> { 0f, .12f, .35f, .7f }; for (var y = 1.2f; y < 88f; y += .55f) r.Add(y); var s = .55f; for (var y = 88f; y < 170f; y += s) { r.Add(y); s *= 1.2f; } return r.ToArray(); }
        // The far wall starts higher, so its rows are stretched over the part above the farm.
        private float Y(int i, int j, bool far) { var d = Ys[j]; var top = far ? _farTop[i] : _nearTop[i]; return far ? top - d * (1f + (top / 88f) * Mathf.Clamp01(1f - d / 200f)) : top * Mathf.Clamp01(1f - d / 6f) - d; }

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
        /// <summary>Whether a box stays out of every way.</summary>
        public bool Free(float x0, float x1, float y0, float y1, float z0, float z1) { foreach (var r in _rooms) if (x1 > r.X0 && x0 < r.X1 && y1 > r.Y0 && y0 < r.Y1 && z1 > r.Z0 && z0 < r.Z1) return false; return true; }

        // ---- the farm's ground ----

        public static float Hill(float x, float z)
        {
            var out_ = Mathf.Max(Smooth(21f, 46f, Mathf.Abs(x + 0f)), Smooth(25.5f, 48f, -z)); var h = out_ * (6f + 5f * Noise(x * .05f, z * .05f)); return h + (1f - out_) * .035f * Noise(x * .8f, z * .8f);
        }
        private static float Worn(float x, float z)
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
                        var wet = Smooth(-70f, 6f, p.y); return (p, n, Mathf.Clamp01(.82f + stands * .9f + n.y * .25f), Mathf.Clamp01(.5f + stands * .55f), Mathf.Clamp01((.02f + n.y * 1.5f + .38f * Noise(p.x * .25f, p.y * .2f)) * (.35f + .65f * wet)));
                    }, null, far); yield return ((far ? "Far cliff " : "Near cliff ") + a + " " + b, pile);
                }
            }
            // ground: the last row lies on the edge of the cliff
            for (var far = 0; far < 2; far++)
            {
                const int rows = 60; Vector3 G(int i, int j) { i = Mathf.Clamp(i, 0, Xs.Length - 1); j = Mathf.Clamp(j, 0, rows - 1); var t = 1f - j / (rows - 1f); if (far == 1) { var d = 60f * t * t; return new Vector3(Xs[i], _farTop[i] + d * .12f + t * 3f * Noise(Xs[i] * .08f, d * .1f), 45f - _far[i, 0] + d); } var edge = _near[i, 0]; var z = edge - 72f * Mathf.Pow(t, 1.35f); return new Vector3(Xs[i], j == rows - 1 ? _nearTop[i] : Hill(Xs[i], Mathf.Min(0f, z)), z); }
                const int wide = 40; for (var a = 0; a < Xs.Length - 1; a += wide) { var i0 = a; var nx = Mathf.Min(wide, Xs.Length - 1 - a) + 1; var f = far == 1; var pile = new Pile(); pile.Grid("soil", nx, rows, (u, j) => { var i = i0 + u; var p = G(i, j); var n = Vector3.Cross(G(i, j + 1) - G(i, j - 1), G(i + 1, j) - G(i - 1, j)).normalized; if (n.y < 0f) n = -n; var worn = f ? 0f : Worn(p.x, p.z); return (p, n, .95f, .5f - .12f * worn, Mathf.Clamp01((.86f + .2f * Noise(p.x * .3f, p.z * .3f)) * (1f - worn))); }, null, f); yield return ((f ? "Far ground " : "Ground ") + a, pile); }
            }
        }

        // ---- what grows ----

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
        public static void Tree(Pile p, Vector3 at, float tall, float lean, int leaves)
        {
            var tips = new List<Vector3>(); void Grow(Vector3 from, Vector3 way, float long_, float thick, int deep)
            {
                const int n = 6; var w = new Vector3[n + 1]; w[0] = from; var d = way.normalized; for (var i = 1; i <= n; i++) { d = (d + new Vector3(Pile.R(-.26f, .26f), Pile.R(-.08f, .16f), Pile.R(-.26f, .26f))).normalized; w[i] = w[i - 1] + d * (long_ / n); } p.Tube("bark", w, t => thick * Mathf.Lerp(1f, .55f, t) * (deep == 0 ? 1f + .8f * Mathf.Pow(1f - t, 6f) : 1f), deep == 0 ? 10 : 6, 0f, .55f);
                if (deep >= 3) { tips.Add(w[n]); tips.Add(w[n / 2]); return; } var c = deep == 0 ? 4 : 3; for (var k = 0; k < c; k++) { var a = k * 6.283f / c + Pile.R(-.5f, .5f); Grow(w[n - (k % 2)], d * .7f + new Vector3(Mathf.Cos(a), Pile.R(.05f, .5f), Mathf.Sin(a)), long_ * Pile.R(.5f, .7f), thick * .52f, deep + 1); }
            }
            Grow(at, new Vector3(lean, 1f, Pile.R(-.2f, .2f)), tall * .45f, tall * .032f, 0); foreach (var t in tips) for (var k = 0; k < leaves / tips.Count; k++) p.Leaf("crown", t + UnityEngine.Random.insideUnitSphere * tall * .13f, Any(-.2f), Vector3.up, Pile.R(.26f, .46f), Pile.R(.16f, .26f), .3f, .7f, Pile.R(.5f, 1f), 2);
        }

        public IEnumerable<(string name, Pile pile)> Grow()
        {
            UnityEngine.Random.InitState(5); Pile.Dice = new System.Random(5);
            // grass on the farm, in squares so that what is behind the eye costs nothing
            for (var x = -40; x < 40; x += 8) for (var z = -48; z < 8; z += 8)
            {
                var p = new Pile(); for (var k = 0; k < 420; k++)
                {
                    float gx = x + Pile.R(0f, 8f), gz = z + Pile.R(0f, 8f); if (gz > Front(gx, 0f, false) - .15f || gx > 7.6f && gx < 18.4f && gz > -22.4f && gz < -13.6f) continue; if (gz > .1f && Mathf.Abs(gx) > 5f) continue; var worn = Worn(gx, gz); if (Pile.R(0f, 1f) < worn * 1.15f || Pile.R(-.7f, 1f) > Noise(gx * .2f, gz * .2f) + .75f) continue; var at = new Vector3(gx, Hill(gx, Mathf.Min(0f, gz)) - .02f, gz); var high = Pile.R(.10f, .24f) * (1f + .9f * Smooth(17f, 26f, Mathf.Max(Mathf.Abs(gx), -gz)));
                    for (var b = 0; b < 7; b++) p.Leaf("grass", at + new Vector3(Pile.R(-.09f, .09f), 0f, Pile.R(-.09f, .09f)), new Vector3(Pile.R(-.5f, .5f), 1f, Pile.R(-.5f, .5f)), UnityEngine.Random.onUnitSphere, high * Pile.R(.7f, 1.3f), .016f, .22f, .9f, .95f, 2); if (k % 9 == 0) p.Leaf("broad", at, Any(.1f), Vector3.up, Pile.R(.12f, .24f), .10f, .2f, .3f, .8f, 2); if (k % 46 == 0) Fern(p, at, Vector3.zero, Pile.R(.35f, .7f));
                }
                if (!p.Empty) yield return ("Grass " + x + " " + z, p);
            }
            // ferns on ledges and creepers over the rock, thick above, gone by the backs of the houses
            for (var side = 0; side < 2; side++) for (var x = -48; x < 48; x += 16) for (var y = 16; y > -84; y -= 16)
            {
                var far = side == 1; if (!far && y > 4) continue; var p = new Pile(); var many = (int)(80 * Mathf.Lerp(.25f, 1f, Smooth(-60f, -12f, y))); for (var k = 0; k < many; k++)
                {
                    float gx = x + Pile.R(0f, 16f), gy = y - Pile.R(0f, 16f); if (!far && gy > -.4f || far && gy > 20f) continue; var out_ = far ? Vector3.back : Vector3.forward; var z = Front(gx, gy, far); var at = new Vector3(gx, gy, z) - out_ * .04f; if (!Free(gx - .4f, gx + .4f, gy - .3f, gy + .5f, z - .5f, z + .5f)) continue;
                    if (k % 5 < 2) Fern(p, at, out_ * .7f, Pile.R(.4f, 1.1f), k % 3 == 0 ? "broad" : "fern"); else { var l = Pile.R(1f, 4.5f); if (Free(gx - .4f, gx + .4f, gy - l, gy, z - .4f, z + .4f)) Hanging(p, at + out_ * .15f, l, out_); }
                }
                if (!p.Empty) yield return ("Wall plants " + side + " " + x + " " + y, p);
            }
            var edge = new Pile(); for (var x = -44f; x < 44f; x += .7f) if (Mathf.Abs(x - 9.5f) > 5.2f && Mathf.Abs(x + 16.5f) > 2.6f && Mathf.Abs(x + 8f) > 1.6f) { var z = Front(x, -.4f, false); Hanging(edge, new Vector3(x, Hill(x, 0f) - .1f, z + .02f), Pile.R(.5f, 2.2f), Vector3.forward); } yield return ("Edge plants", edge);
            var trees = new (float x, float z, float tall, float lean)[] { (-5.4f, -3.2f, 7.5f, .35f), (19.6f, -11f, 8f, -.2f), (-19.8f, -21f, 9f, .2f), (6f, -24.5f, 9f, 0f), (-13f, -27f, 10f, .1f), (22f, -25f, 11f, -.1f), (-25f, -9f, 9f, .1f), (26f, -5f, 9f, .1f), (-1f, -29f, 11f, 0f), (13f, -29f, 10f, .1f), (-30f, -20f, 11f, 0f), (31f, -17f, 10f, 0f) };
            foreach (var t in trees) { var p = new Pile(); Tree(p, new Vector3(t.x, Hill(t.x, t.z) - .1f, t.z), t.tall, t.lean, 4200); yield return ("Tree " + t.x, p); } for (var k = 0; k < 14; k++) { var x = -62f + k * 9f + Pile.R(-3f, 3f); var p = new Pile(); At(Xs, x, out var i); Tree(p, new Vector3(x, _farTop[i] + .3f, 47.5f - _far[i, 0]), Pile.R(6f, 11f), Pile.R(-.4f, .4f), 1500); yield return ("Far tree " + k, p); }
        }
    }
}
