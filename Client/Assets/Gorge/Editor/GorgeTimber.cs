using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>Everything people built: decks, stairs, bridges, ladders, cable cars, houses and painted fronts.</summary>
    internal sealed partial class GorgeTimber
    {
        public readonly List<(Vector3 at, float reach, float power, Color colour)> Lamps = new List<(Vector3, float, float, Color)>(); private static readonly Color Warm = new Color(1f, .66f, .34f), Stage = new Color(.92f, .80f, .62f); public readonly List<Bounds> Homes = new List<Bounds>();
        private readonly GorgePlace _place, _shown; /* everything there is, for what must stay clear, and what is drawn here */ private readonly GorgeRock _rock; private static float R(float a, float b) => Pile.R(a, b);
        public GorgeTimber(GorgePlace place, GorgeRock rock, GorgePlace shown = null) { _place = place; _rock = rock; _shown = shown ?? place; }

        // ---- decks ----

        public void Deck(Pile p, Deck d)
        {
            var turn = Quaternion.Euler(0f, d.Yaw, 0f); Vector3 W(float x, float up, float z) { var v = d.World(x, z); return new Vector3(v.x, v.y + up, v.z); } float wide = d.HalfX * 2f, long_ = d.HalfZ * 2f; var far = d.Z > 25f; var stage = d.Look == "stage";
            if (d.Look == "earth" || d.Look == "moss") return; if (d.Look == "rock") { Ledge(p, d); return; } if (Lower(p, d, turn, W)) return;
            if (d.Look == "stairs")
            {
                var n = Mathf.Max(2, Mathf.RoundToInt(Mathf.Abs(d.Slope) * long_ / .2f)); for (var i = 0; i < n; i++) { var z = -d.HalfZ + long_ * (i + .5f) / n; p.Box("wood", W(R(-.02f, .02f), -.035f, z), turn * Quaternion.Euler(R(-1f, 1f), R(-1f, 1f), R(-1.2f, 1.2f)), new Vector3(wide + R(-.05f, .08f), .065f, long_ / n + .05f), .14f); }
                foreach (var s in new[] { -1f, 1f }) { p.Beam("wood#trim", W(s * (d.HalfX - .12f), -.19f, -d.HalfZ), W(s * (d.HalfX - .12f), -.19f, d.HalfZ), .11f, .24f, .4f); Rail(p, d, s * (d.HalfX - .05f), -d.HalfZ, s * (d.HalfX - .05f), d.HalfZ, W, stage); } Braces(p, d, W, far); return;
            }
            if (d.Look == "bridge")
            {
                var n = Mathf.RoundToInt(long_ / .31f); for (var i = 0; i < n; i++) { if (Pile.Dice.Next(40) == 0 && i > 3 && i < n - 4) continue; p.Box("wood", W(R(-.05f, .05f), -.03f, -d.HalfZ + long_ * (i + .5f) / n), turn * Quaternion.Euler(-Mathf.Atan(d.Slope) * Mathf.Rad2Deg, R(-2.5f, 2.5f), R(-1.5f, 1.5f)), new Vector3(wide + R(-.12f, .12f), .055f, long_ / n - .035f), .12f); }
                foreach (var s in new[] { -1f, 1f })
                {
                    var x = s * (d.HalfX - .02f); p.Rope(W(x * .82f, -.09f, -d.HalfZ), W(x * .82f, -.09f, d.HalfZ), .06f, .035f, "rope", 24); const float bay = 2.4f; var m = Mathf.Max(2, Mathf.RoundToInt(long_ / bay)); float Sag(float z) { var t = Mathf.Repeat((z + d.HalfZ) / 9.6f, 1f); return 1.02f - .22f * 4f * t * (1f - t); }
                    var hand = new List<Vector3>(); for (var i = 0; i <= m * 3; i++) { var z = -d.HalfZ + long_ * i / (m * 3f); hand.Add(W(x, Sag(z), z)); } p.Tube("rope", hand, _ => .024f, 5); for (var i = 0; i <= m; i++) { var z = -d.HalfZ + long_ * i / m; p.Rope(W(x, Sag(z), z), W(x, -.05f, z), 0f, .012f, "rope", 2); if (i < m && Pile.Dice.Next(3) == 0) p.Rope(W(x, Sag(z), z), W(x, -.05f, z + long_ / m), .02f, .010f, "rope", 3); }
                    foreach (var e in new[] { -1f, 1f }) { var z = e * (d.HalfZ - .15f); p.Beam("wood#trim", W(x, -.5f, z), W(x, 1.55f, z), .14f, .14f, .4f); Lantern(p, W(x, 1.5f, z), turn * Vector3.right * -s, s > 0f == (e > 0f)); }
                }
                for (var z = -d.HalfZ + 5f; z < d.HalfZ - 4f; z += 7.5f) { var s = Pile.Dice.Next(2) * 2 - 1; var a = W(s * (d.HalfX - .02f), .95f, z); Lantern(p, a, Vector3.zero, true, .75f); } return;
            }
            // flat boards on joists; on a stage they are painted, narrow and end in a row of small lights
            var board = stage ? .19f : .27f; var span = 2.9f; var rows = Mathf.RoundToInt(wide / board); for (var i = 0; i < rows; i++) { var x = -d.HalfX + wide * (i + .5f) / rows; var from = -d.HalfZ; var first = R(1.2f, span); while (from < d.HalfZ - .05f) { var to = Mathf.Min(d.HalfZ, from + first); if (d.HalfZ - to < .5f) to = d.HalfZ; p.Box(stage ? "stage" : "wood", W(x, -.035f + R(-.006f, .006f), (from + to) * .5f), turn, new Vector3(wide / rows - (stage ? .006f : .014f), .07f, to - from - .012f), stage ? .0f : .12f, .009f); from = to; first = span; } }
            for (var z = -d.HalfZ + .25f; z < d.HalfZ; z += 1.35f) p.Beam("wood#trim", W(-d.HalfX, -.17f, z), W(d.HalfX, -.17f, z), .13f, .2f, .35f, .7f); var lip = far ? -1f : 1f; p.Beam("wood#trim", W(-d.HalfX - .05f, -.13f, lip * (d.HalfZ - .03f)), W(d.HalfX + .05f, -.13f, lip * (d.HalfZ - .03f)), .09f, .26f, .4f); foreach (var s in new[] { -1f, 1f }) p.Beam("wood#trim", W(s * (d.HalfX + .01f), -.13f, -d.HalfZ), W(s * (d.HalfX + .01f), -.13f, d.HalfZ), .09f, .26f, .4f);
            Rail(p, d, -d.HalfX + .06f, lip * (d.HalfZ - .06f), d.HalfX - .06f, lip * (d.HalfZ - .06f), W, stage); foreach (var s in new[] { -1f, 1f }) Rail(p, d, s * (d.HalfX - .06f), -d.HalfZ, s * (d.HalfX - .06f), d.HalfZ, W, stage); Braces(p, d, W, far);
            var lit = 0; if (stage) for (var x = -d.HalfX + .5f; x < d.HalfX; x += .95f) { var a = W(x, .05f, lip * (d.HalfZ - .28f)); if (!Open(d, a, 1f)) continue; p.Box("iron", a - Vector3.up * .02f, turn, new Vector3(.16f, .07f, .11f), 0f); p.Lump("bulb", a + Vector3.up * .05f, Vector3.one * .07f, 0f, 0f, 8); if (++lit % 4 == 2) Lamps.Add((a + new Vector3(0f, .7f, lip * -1.1f), 13f, 3.6f, Stage)); }
        }

        // A post line is broken wherever the way goes on: another deck, a ladder, a cable car.
        internal bool Open(Deck own, Vector3 at, float reach = .55f)
        {
            foreach (var d in _place.Decks) { if (d == own) continue; foreach (var (dx, dz) in new[] { (0f, 0f), (reach, 0f), (-reach, 0f), (0f, reach), (0f, -reach) }) if (d.Holds(at.x + dx, at.z + dz, out var h) && Mathf.Abs(h - at.y) < .85f) return false; }
            foreach (var c in _place.Climbs) foreach (var e in new[] { c.Foot, c.Head }) if (Mathf.Abs(e.y - at.y) < 1.2f && new Vector2(e.x - at.x, e.z - at.z).magnitude < 1.25f) return false; foreach (var c in _place.Cars) foreach (var e in c.Stops) if (Mathf.Abs(e.y - at.y) < 1.2f && new Vector2(e.x - at.x, e.z - at.z).magnitude < 1.9f) return false;
            foreach (var h in _place.Kind("hoist").Concat(_place.Kind("hoistTop"))) if (Mathf.Abs(h.At.y - at.y) < 1.2f && Mathf.Abs(h.At.x - at.x) < .8f && Mathf.Abs(h.At.z - at.z) < 3.4f) return false; return true;
        }

        private void Rail(Pile p, Deck d, float x0, float z0, float x1, float z1, Func<float, float, float, Vector3> w, bool stage)
        {
            var long_ = new Vector2(x1 - x0, z1 - z0).magnitude; var n = Mathf.Max(1, Mathf.RoundToInt(long_ / 1.45f)); var was = false; var last = Vector3.zero; for (var i = 0; i <= n; i++)
            {
                var t = i / (float)n; var a = w(Mathf.Lerp(x0, x1, t), 0f, Mathf.Lerp(z0, z1, t)); var ok = Open(d, a); var clear = _place.Blocks.All(b => b.Y > a.y + 2f || b.Y < a.y - 2f || Mathf.Abs(b.X - a.x) > b.HalfX + .1f || Mathf.Abs(b.Z - a.z) > Mathf.Max(b.HalfZ, b.HalfX * (b.HalfZ > 0f ? 0f : 1f)) + .1f); if (d.Slope == 0f && (d.Z > 25f ? 45f - a.z : a.z) < .5f) ok = false; // the last post would stand in the rock
                if (ok && clear) { var top = a + Vector3.up * (1.02f + R(-.04f, .05f)) + new Vector3(R(-.03f, .03f), 0f, R(-.03f, .03f)); p.Beam("wood#trim", a + Vector3.down * .3f, top, .085f, .085f, .45f); if (was) { p.Rope(last, top - Vector3.up * .06f, .05f, .02f); p.Rope(last + Vector3.down * .45f, top - Vector3.up * .51f, .07f, .016f); } last = top - Vector3.up * .06f; }
                was = ok && clear;
            }
        }

        // Slanted struts from the outer edge back to the rock, and chains where there is nothing to lean on.
        private void Braces(Pile p, Deck d, Func<float, float, float, Vector3> w, bool far)
        {
            var steps = d.Slope != 0f; var along = steps ? d.HalfZ * 2f : d.HalfX * 2f; var n = Mathf.Max(2, Mathf.RoundToInt(along / 2.7f) + 1); for (var i = 0; i < n; i++)
            {
                var t = Mathf.Lerp(-1f, 1f, (i + .06f) / (n - 1f + .12f)); var side = far ? -1f : 1f; Vector3 a; if (steps) { a = w(0f, -.3f, t * (d.HalfZ - .4f)); a.z += side * (d.HalfX - .25f); } else a = w(t * (d.HalfX - .2f), -.26f, side * (d.HalfZ - .35f));
                var reach = far ? 45f - a.z : a.z; var drop = Mathf.Min(4.2f, reach * .62f + .5f); var foot = new Vector3(a.x + R(-.15f, .15f), a.y - drop, 0f); foot.z = _rock.Front(foot.x, foot.y, far) + (far ? .3f : -.3f); if (Mathf.Abs(foot.z - a.z) > 12f || !_rock.Free(foot.x - .15f, foot.x + .15f, foot.y - .1f, a.y - .5f, Mathf.Min(foot.z, a.z) + .3f, Mathf.Max(foot.z, a.z) - .3f)) { p.Beam("wood#trim", a, new Vector3(a.x, a.y, _rock.Front(a.x, a.y, far)), .13f, .16f, .4f); continue; }
                p.Beam("wood#trim", foot, a, .15f, .17f, .45f, .75f); var mid = Vector3.Lerp(foot, a, .55f); p.Beam("wood#trim", mid, new Vector3(mid.x, a.y, mid.z + (a.z - foot.z) * -.12f), .10f, .10f, .45f, .7f);
            }
        }

        private void Ledge(Pile p, Deck d)
        {
            const int n = 34; float Out(float u) => .22f * GorgeRock.Noise(u * 1.3f + d.X, d.Y); Vector3 Edge(int i) { var t = i / (float)n * 4f; var s = (int)t % 4; var f = t - (int)t; var (x, z) = s == 0 ? (-1f + 2f * f, 1f) : s == 1 ? (1f, 1f - 2f * f) : s == 2 ? (1f - 2f * f, -1f) : (-1f, -1f + 2f * f); return new Vector3(x * (d.HalfX + .25f), 0f, z * (d.HalfZ + .25f)); }
            p.Grid("rock", n + 1, 12, (i, j) => { i %= n; var e = Edge(i); var c = new Vector3(d.X, d.Y, d.Z); if (j < 5) return (c + e * (j / 4f) + Vector3.down * .01f, Vector3.up, .95f, .5f, .5f + .4f * GorgeRock.Noise(e.x * j, e.z * j)); var k = (j - 4) / 7f; var q = c + e * (1f - .55f * k * k + .12f * Mathf.Sin(k * 9f + i)) + e.normalized * Out(i + j * .7f) * Mathf.Sin(k * 3f) + Vector3.down * (3.2f * k + .02f); return (q, (e.normalized + Vector3.down * k * .8f + Vector3.up * (.4f * (1f - k))).normalized, .8f - .3f * k, .6f - .2f * k, .5f - .4f * k); }, null, false);
        }

        // ---- small things ----

        public void Lantern(Pile p, Vector3 at, Vector3 arm, bool lit = true, float size = 1f)
        {
            if (!lit) return; var hang = at + arm * .34f; if (arm != Vector3.zero) p.Beam("iron", at, hang + arm * .04f, .025f, .03f, 0f); p.Rope(hang, hang + Vector3.down * .12f * size, 0f, .008f, "iron", 2); var c = hang + Vector3.down * .27f * size; p.Box("iron", c + Vector3.up * .13f * size, Quaternion.identity, new Vector3(.17f, .03f, .17f) * size, 0f); p.Box("iron", c - Vector3.up * .12f * size, Quaternion.identity, new Vector3(.15f, .025f, .15f) * size, 0f); foreach (var (x, z) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) }) p.Beam("iron", c + new Vector3(x * .065f, -.12f, z * .065f) * size, c + new Vector3(x * .065f, .13f, z * .065f) * size, .012f, .012f, 0f, 1f, 0f);
            p.Lump("bulb", c, new Vector3(.08f, .15f, .08f) * size, 0f, 0f, 8); Lamps.Add((c + arm * .1f, 6.5f * size, 2.6f * size, Warm));
        }

        public void Climb(Pile p, Climb c)
        {
            Vector3 foot = GorgeRock.V(c.Foot), head = GorgeRock.V(c.Head); var way = head - foot; way.y = 0f; way.Normalize(); var side = Vector3.Cross(Vector3.up, way); var a = foot + way * .27f; var b = new Vector3(a.x, head.y, a.z);
            if (c.Kind == "ladder") { foreach (var s in new[] { -.24f, .24f }) p.Beam("wood#trim", a + side * s, b + side * s + Vector3.up * .95f, .065f, .08f, .2f); for (var y = .22f; y < c.Tall + .5f; y += .3f) p.Beam("wood", a + side * -.27f + Vector3.up * y, a + side * .27f + Vector3.up * (y + R(-.012f, .012f)), .045f, .05f, .1f); return; }
            var post = b + way * .75f; foreach (var s in new[] { -.42f, .42f }) p.Beam("wood#trim", post + side * s + Vector3.down * .3f, post + side * s + Vector3.up * 1.35f, .12f, .12f, .4f); p.Beam("wood#trim", post + side * -.6f + Vector3.up * 1.2f, post + side * .6f + Vector3.up * 1.2f, .13f, .13f, .3f); p.Rope(post + Vector3.up * 1.2f, b + Vector3.up * .02f, .03f, .03f, "rope", 6);
        }
        /// <summary>What hangs of a rope. It is not part of the still things, because it swings with whoever is on it.</summary>
        public Pile Hanging(Climb c)
        {
            var p = new Pile(); Vector3 foot = GorgeRock.V(c.Foot), head = GorgeRock.V(c.Head); var way = head - foot; way.y = 0f; way.Normalize(); var side = Vector3.Cross(Vector3.up, way); var a = foot + way * .27f; var b = new Vector3(a.x, head.y, a.z); var w = new List<Vector3>(); const int turns = 30; for (var i = 0; i <= turns; i++) { var t = i / (float)turns; w.Add(Vector3.Lerp(b, a, t) + side * (.03f * Mathf.Sin(t * 9f))); } p.Tube("rope", w, _ => .03f, 6); for (var y = .5f; y < c.Tall; y += .62f) p.Lump("rope", a + Vector3.up * y + side * (.03f * Mathf.Sin((1f - y / c.Tall) * 9f)), new Vector3(.12f, .09f, .12f), .1f, .1f, 7); p.Lump("rope", a + Vector3.up * .08f, new Vector3(.5f, .16f, .45f), .2f, .1f, 10); return p;
        }

        public void Cable(Pile p, Car c)
        {
            if (c.Look != "cabin") { Lines(p, c); return; }
            for (var i = 0; i + 1 < c.Stops.Length; i++) { Vector3 a = GorgeRock.V(c.Stops[i]) + Vector3.up * 2.75f, b = GorgeRock.V(c.Stops[i + 1]) + Vector3.up * 2.75f; var d = (b - a).normalized; var side = Vector3.Cross(Vector3.up, d).normalized; p.Rope(a - d * 1.6f, b + d * 1.6f, 0f, .03f, "iron", 2); if (c.Grip != null) { p.Rope(a - d * 1.6f + side * GorgeWeightView.Track, b + d * 1.6f + side * GorgeWeightView.Track, 0f, .024f, "iron", 2); foreach (var end in new[] { a - d * 1.5f, b + d * 1.5f }) { p.Beam("wood#trim", end + side * .5f + Vector3.up * .15f, end + side * (GorgeWeightView.Track + .2f) + Vector3.up * .15f, .13f, .13f, .3f); p.Lump("iron", end + side * GorgeWeightView.Track, new Vector3(.24f, .24f, .24f), 0f, 0f, 10); } } foreach (var (at, out_) in new[] { (a - d * 1.5f, -1f), (b + d * 1.5f, 1f) }) { foreach (var s in new[] { -.75f, .75f }) p.Beam("wood#trim", at + side * s + Vector3.down * 3.1f, at + side * s * .5f + Vector3.up * .3f, .15f, .15f, .4f); p.Beam("wood#trim", at + side * -.6f + Vector3.up * .15f, at + side * .6f + Vector3.up * .15f, .15f, .17f, .3f); p.Lump("iron", at, new Vector3(.36f, .36f, .36f), 0f, 0f, 12); Lantern(p, at + side * .5f + Vector3.up * .1f, side); } }
        }
        // The moving part of a cable car. Its floor is at zero.
        public static Pile Cabin()
        {
            var p = new Pile(); for (var i = 0; i < 6; i++) p.Box("wood", new Vector3(-.65f + i * .26f, -.03f, 0f), Quaternion.identity, new Vector3(.25f, .06f, 1.3f), .2f); foreach (var x in new[] { -.75f, .75f }) foreach (var z in new[] { -.6f, .6f }) p.Beam("wood#trim", new Vector3(x, -.1f, z), new Vector3(x * .9f, 2.05f, z * .9f), .07f, .07f, .3f); foreach (var z in new[] { -.6f, .6f }) for (var k = 0; k < 3; k++) p.Beam("wood", new Vector3(-.75f, .22f + k * .3f, z), new Vector3(.75f, .22f + k * .3f, z), .03f, .16f, .25f);
            foreach (var s in new[] { -1f, 1f }) for (var k = 0; k < 4; k++) p.Box("shingle", new Vector3(0f, 2.36f - k * .09f, s * (.12f + k * .2f)), Quaternion.Euler(s * 24f, 0f, 0f), new Vector3(1.75f, .04f, .26f), .6f); p.Beam("iron", new Vector3(0f, 2.3f, 0f), new Vector3(0f, 2.78f, 0f), .06f, .06f, 0f); p.Lump("iron", new Vector3(0f, 2.8f, 0f), new Vector3(.12f, .26f, .26f), 0f, 0f, 10); p.Rope(new Vector3(.4f, 2.1f, 0f), new Vector3(.4f, 1.95f, 0f), 0f, .008f, "iron", 2); p.Lump("bulb", new Vector3(.4f, 1.87f, 0f), new Vector3(.09f, .14f, .09f), 0f, 0f, 8); return p;
        }
        public void Hoist(Pile p, Spot h)
        {
            var w = GorgeLook.HoistWay(_place, h.Id); var up = Vector3.up * 1.25f; for (var i = 0; i + 1 < w.Length; i++) p.Rope(w[i] + up, w[i + 1] + up, 0f, .02f, "rope", 3); var a = w[0]; foreach (var s in new[] { -.7f, .7f }) { p.Beam("wood#trim", a + new Vector3(s, -.1f, .5f), a + new Vector3(s * .8f, 2.5f, .9f), .12f, .12f, .35f); p.Beam("wood#trim", a + new Vector3(s, .1f, -.4f), a + new Vector3(s * .85f, 1.7f, .75f), .08f, .08f, .35f); } p.Beam("wood#trim", a + new Vector3(-.7f, 2.45f, .9f), a + new Vector3(.7f, 2.45f, .9f), .13f, .15f, .3f); p.Lump("iron", a + new Vector3(0f, 2.3f, .9f), new Vector3(.12f, .32f, .32f), 0f, 0f, 12); p.Rope(a + new Vector3(0f, 2.3f, .9f), a + up, 0f, .02f); Lantern(p, a + new Vector3(.62f, 2.3f, .9f), Vector3.right);
        }
        public static Pile Basket() { var p = new Pile(); for (var i = 0; i < 9; i++) for (var k = 0; k < 12; k++) { var a = k * 6.283f / 12f; var b = (k + 1) * 6.283f / 12f; var r = .30f + .010f * i; p.Beam("wicker", new Vector3(Mathf.Cos(a) * r, .04f + i * .055f, Mathf.Sin(a) * r), new Vector3(Mathf.Cos(b) * r, .04f + i * .055f, Mathf.Sin(b) * r), .035f, .05f, 0f, .9f, 0f); } p.Lump("dark", new Vector3(0f, .1f, 0f), new Vector3(.58f, .1f, .58f), 0f, 0f); for (var k = 0; k < 4; k++) { var a = k * 1.571f + .4f; p.Rope(new Vector3(Mathf.Cos(a) * .37f, .5f, Mathf.Sin(a) * .37f), new Vector3(0f, 1.25f, 0f), 0f, .012f, "rope", 2); } return p; }

        // ---- houses ----

        /// <summary>A crooked timber house. Its front looks along +z before it is turned.</summary>
        public void House(Pile p, Vector3 at, float yaw, float wide, float deep, float walls, float top, bool lived, bool door = true, int kind = -1, bool sign = false)
        {
            if (kind < 0) kind = Pile.Dice.Next(4); var turn = Quaternion.Euler(R(-.8f, .8f), yaw + R(-1.5f, 1.5f), R(-1.4f, 1.4f)); Vector3 W(float x, float y, float z) => at + turn * new Vector3(x, y, z); void Box(string m, float x, float y, float z, float sx, float sy, float sz, float moss = .3f, float tilt = 0f) => p.Box(m, W(x, y, z), turn * Quaternion.Euler(0f, 0f, tilt), new Vector3(sx, sy, sz), moss); float hw = wide * .5f, hd = deep * .5f;
            Box("stone", 0f, .1f, 0f, wide + .12f, .34f, deep + .1f, .5f); Box("wood#dark", 0f, walls * .5f + .1f, 0f, wide - .24f, walls, deep - .24f, 0f); var boards = Mathf.Max(3, Mathf.RoundToInt(wide / .3f)); var body = kind == 1 ? "wood#shutter" : kind == 2 ? "shingle" : "wood";
            for (var i = 0; i < boards; i++) Box(body, -hw + wide * (i + .5f) / boards, walls * .5f + .1f, hd - .05f, wide / boards - .012f, walls, .07f, .35f); foreach (var s in new[] { -1f, 1f }) { var m = Mathf.Max(2, Mathf.RoundToInt(deep / .34f)); for (var i = 0; i < m; i++) Box(body, s * (hw - .05f), walls * .5f + .1f, -hd + deep * (i + .5f) / m, .07f, walls, deep / m - .012f, .35f); } Box(body, 0f, walls * .5f + .1f, -hd + .05f, wide, walls, .07f, .3f);
            foreach (var s in new[] { -1f, 1f }) { Box("wood#trim", s * hw, walls * .5f + .08f, hd, .13f, walls + .1f, .13f, .45f); Box("wood#trim", s * hw, walls * .5f + .08f, -hd, .13f, walls + .1f, .13f, .45f); } Box("wood#trim", 0f, walls + .08f, hd + .02f, wide + .2f, .14f, .12f, .4f); if (walls > 3.2f) Box("wood#trim", 0f, walls * .52f, hd + .02f, wide + .1f, .11f, .10f, .4f);
            // roof: the ridge runs along the front, rows of shingles hang over the edge
            var rise = Mathf.Max(.5f, top - walls - .1f); var run = hd + .34f; var slope = Mathf.Atan2(rise, run) * Mathf.Rad2Deg; var length = Mathf.Sqrt(rise * rise + run * run); foreach (var s in new[] { -1f, 1f }) p.Box("wood#trim", W(0f, walls + .13f + rise * .5f - .02f, s * run * .5f), turn * Quaternion.Euler(s * slope, 0f, 0f), new Vector3(wide + .36f, .05f, length), .3f); var rows = Mathf.Max(3, Mathf.RoundToInt(length / .32f)); foreach (var s in new[] { -1f, 1f }) for (var i = 0; i < rows; i++) { var t = (i + .5f) / rows; var tiles = Mathf.Max(2, Mathf.RoundToInt(wide / .62f)); for (var k = 0; k < tiles; k++) { var c = W(-hw - .22f + (wide + .44f) * (k + .5f) / tiles, walls + .13f + rise * (1f - t) + .05f, s * run * t); p.Box("shingle", c, turn * Quaternion.Euler(s * (slope - 4f) + R(-1.5f, 1.5f), 0f, R(-1.4f, 1.4f)), new Vector3((wide + .44f) / tiles - .012f, .045f, length / rows + .09f), .5f, .008f); } }
            foreach (var s in new[] { -1f, 1f }) for (var i = 0; i < 5; i++) { var y = (i + .5f) / 5f; Box(body, s * (hw - .06f), walls + .1f + rise * y, 0f, .06f, rise / 5f + .01f, 2f * run * (1f - y) * .86f, .3f); } Box("wood#trim", 0f, walls + rise + .18f, 0f, wide + .5f, .09f, .12f, .7f);
            // front
            var doors = door ? (kind % 2 == 0 ? -1f : 1f) * wide * .22f : 0f; if (door) { Box("wood#dark", doors, .95f + .14f, hd + .0f, .82f, 1.72f, .05f, 0f); Box("wood#shutter", doors, .95f + .14f, hd + .035f, .70f, 1.62f, .05f, .15f); foreach (var s in new[] { -1f, 1f }) Box("wood#trim", doors + s * .43f, 1.05f, hd + .05f, .10f, 1.9f, .10f, .3f); Box("wood#trim", doors, 2.02f, hd + .06f, 1.05f, .12f, .13f, .4f); p.Lump("brass", W(doors + .25f, 1.0f, hd + .08f), Vector3.one * .06f, 0f, 0f, 7); if (lived) Lantern(p, W(doors + .62f, 2.2f, hd + .04f), turn * Vector3.forward, true, .85f); }
            void Window(float x, float y, float z, float w, float h, Quaternion q, bool lit) { var c = W(x, y, z); var f = turn * q; p.Pane(lit ? "warm" : "pane", c + f * Vector3.forward * .015f, f, w, h); void B(float a, float b, float sx, float sy, string m = "wood#trim", float o = .05f) => p.Box(m, c + f * new Vector3(a, b, o), f, new Vector3(sx, sy, .07f), .3f, .008f); B(-w * .5f, 0f, .07f, h + .12f); B(w * .5f, 0f, .07f, h + .12f); B(0f, h * .5f, w + .16f, .07f); B(0f, -h * .5f, w + .24f, .08f, "wood#trim", .08f); B(0f, 0f, .035f, h); B(0f, h * .08f, w, .035f); if (Pile.Dice.Next(3) > 0) foreach (var s in new[] { -1f, 1f }) p.Box("wood#shutter", c + f * new Vector3(s * (w * .5f + .17f), 0f, .05f + .05f * s), f * Quaternion.Euler(0f, s * R(4f, 24f), R(-2f, 2f)), new Vector3(.26f, h + .04f, .03f), .2f, .006f); }
            var windows = wide > 3.4f ? 2 : 1; for (var i = 0; i < windows; i++) { var x = door ? -Mathf.Sign(doors) * wide * (windows == 1 ? .2f : i == 0 ? .10f : .34f) : wide * (windows == 1 ? 0f : i == 0 ? -.23f : .23f); Window(x, 1.35f, hd, windows == 2 ? .62f : .74f, .82f, Quaternion.identity, lived && (i == 0 || Pile.Dice.Next(2) == 0)); } if (walls > 3.2f) for (var i = 0; i < windows + 1; i++) Window(-wide * .3f + wide * .6f * i / Mathf.Max(1, windows), walls * .76f, hd, .52f, .62f, Quaternion.identity, lived && Pile.Dice.Next(2) == 0); if (deep > 1.6f) foreach (var s in new[] { -1f, 1f }) Window(s * hw, 1.4f, 0f, .55f, .7f, Quaternion.Euler(0f, s * 90f, 0f), lived && Pile.Dice.Next(2) == 0);
            var cx = -Mathf.Sign(doors + .01f) * wide * .3f; p.Tube("iron", new[] { W(cx, walls + rise * .3f, -.1f), W(cx, top + .55f, -.1f), W(cx + .04f, top + .75f, -.06f) }, _ => .075f, 8, 0f, 0f); p.Lump("iron", W(cx + .04f, top + .88f, -.05f), new Vector3(.3f, .09f, .3f), 0f, 0f, 8); if (Pile.Dice.Next(2) == 0) for (var k = 0; k < 3; k++) GorgeRock.Fern(p, W(R(-hw, hw), walls + .2f, run - .1f), turn * Vector3.forward, .3f, "fern"); if (Pile.Dice.Next(2) == 0) GorgeRock.Hanging(p, W(-Mathf.Sign(doors + .01f) * hw, walls + .1f, run - .05f), R(.6f, 1.8f), turn * Vector3.forward);
            if (sign) { Box("wood#trim", doors, 2.5f, hd + .16f, 1.5f, .42f, .06f, .1f); Box("card", doors, 2.5f, hd + .2f, 1.34f, .28f, .02f, 0f); }
        }

        /// <summary>A front without a house: painted card on a frame, held up from behind.</summary>
        public void Front(Pile p, Vector3 at, float yaw, float wide, float tall, bool lit)
        {
            var turn = Quaternion.Euler(R(-1.6f, .4f), yaw + R(-2f, 2f), R(-.8f, .8f)); Vector3 W(float x, float y, float z) => at + turn * new Vector3(x, y, z); void Box(string m, float x, float y, float z, float sx, float sy, float sz, float tilt = 0f) => p.Box(m, W(x, y, z), turn * Quaternion.Euler(0f, 0f, tilt), new Vector3(sx, sy, sz), .05f, .006f); var wall = tall * .72f; var paint = new[] { "front#a", "front#b", "front#c" }[Pile.Dice.Next(3)];
            for (var i = 0; i < 3; i++) Box(paint, -wide * .5f + wide * (i + .5f) / 3f, wall * .5f, 0f, wide / 3f - .01f, wall, .04f); for (var i = 0; i < 5; i++) { var t = (i + .5f) / 5f; Box("front#roof", 0f, wall + (tall - wall) * t, .02f, (wide + .35f) * (1f - t * .92f), (tall - wall) / 5f + .01f, .05f); }
            Box("edge", 0f, wall, .05f, wide + .3f, .08f, .05f); foreach (var s in new[] { -1f, 1f }) Box("edge", s * wide * .5f, wall * .5f, .03f, .06f, wall, .06f);
            var floors = wall > 3f ? 2 : 1; for (var f = 0; f < floors; f++) for (var i = 0; i < 3; i++) { if (f == 0 && i == 1) continue; var x = (i - 1) * wide * .31f; var y = f == 0 ? 1.3f : wall * .74f; var on = lit && Pile.Dice.Next(4) == 0; p.Pane(on ? "warm" : "front#dark", W(x, y, .03f), turn, .5f, .72f); Box("edge", x, y, .04f, .035f, .72f, .02f); Box("edge", x, y, .04f, .5f, .035f, .02f); foreach (var s in new[] { -1f, 1f }) { Box("edge", x + s * .27f, y, .04f, .05f, .8f, .03f); Box("edge", x, y + s * .38f, .04f, .6f, .05f, .03f); } }
            Box("front#dark", 0f, .95f, .03f, .78f, 1.75f, .02f); Box("front#door", 0f, .93f, .045f, .68f, 1.66f, .02f); p.Lump("brass", W(.24f, .92f, .08f), Vector3.one * .06f, 0f, 0f, 7);
            // behind
            foreach (var s in new[] { -1f, 1f }) { p.Beam("wood#trim", W(s * wide * .36f, 0f, -.06f), W(s * wide * .36f, tall * .82f, -.06f), .07f, .07f, .05f); p.Beam("wood#trim", W(s * wide * .36f, .05f, -.85f), W(s * wide * .36f, tall * .55f, -.08f), .06f, .07f, .05f); p.Beam("wood#trim", W(s * wide * .36f, .05f, -.9f), W(s * wide * .36f, .05f, 0f), .07f, .07f, .05f); p.Lump("sack", W(s * wide * .36f, .16f, -.75f), new Vector3(.5f, .26f, .36f), .2f, 0f); } p.Beam("wood#trim", W(-wide * .45f, wall * .55f, -.06f), W(wide * .45f, wall * .55f, -.06f), .06f, .08f, .05f);
        }

        // Houses that nobody can reach yet: they fill both cliffs wherever no way runs.
        public IEnumerable<(string name, Pile pile)> Fill()
        {
            Pile.Dice = new System.Random(21); var piles = new Dictionary<(int, int, int), Pile>(); for (var side = 0; side < 2; side++) for (var row = 0; row < 24; row++) for (var col = 0; col < 24; col++)
            {
                var far = side == 1; var y = (far ? 15f : -3.4f) - row * 4.5f + R(-1.5f, 1.3f); var x = -62f + col * 5.1f + R(-1.5f, 1.5f) + row % 2 * 2.4f; if (y < -88f || !far && y > -3f) continue; if (Mathf.Abs(x) > 40f && Pile.Dice.Next(2) == 0) continue; var fronts = y < -41f; var tall = R(2.9f, 5f) + (Pile.Dice.Next(5) == 0 ? 1.7f : 0f); var wide = R(2.4f, 4f); var deep = R(1.7f, 2.7f); if (fronts && Pile.Dice.Next(3) == 0 || !far && y + tall > -1.4f) continue;
                var z = 0f; foreach (var (dx, dy) in new[] { (0f, 0f), (-wide * .5f, 0f), (wide * .5f, 0f), (0f, tall) }) z += _rock.Front(x + dx, y + dy, far) / 4f; var out_ = far ? -1f : 1f; var back = z - out_ * .55f; var front = back + out_ * (fronts ? 1.3f : deep + .7f); if (!_rock.Free(x - wide * .5f - .5f, x + wide * .5f + .5f, y - 2f, y + tall + .8f, Mathf.Min(back, front), Mathf.Max(back, front) + 0f)) continue; var room = new Bounds(); room.SetMinMax(new Vector3(x - wide * .5f - .3f, y - .3f, Mathf.Min(back, front) - .2f), new Vector3(x + wide * .5f + .3f, y + tall + .5f, Mathf.Max(back, front) + .3f)); Homes.Add(room);
                var key = (side, Mathf.FloorToInt(x / 20f), Mathf.FloorToInt(y / 16f)); if (!piles.TryGetValue(key, out var p)) piles[key] = p = new Pile(); var yaw = far ? 180f : 0f;
                if (fronts) { Front(p, new Vector3(x, y, z + out_ * .75f), yaw, wide, tall, true); p.Box("wood#trim", new Vector3(x, y - .08f, z + out_ * .3f), Quaternion.identity, new Vector3(wide + .3f, .1f, 1.9f), .2f); }
                else
                {
                    var c = new Vector3(x, y, z + out_ * (deep * .5f - .5f)); House(p, c, yaw, wide, deep, tall * .74f, tall, Pile.Dice.Next(5) > 0, Pile.Dice.Next(2) == 0); var edge = z + out_ * (deep + .15f); p.Box("wood#trim", new Vector3(x, y - .12f, z + out_ * (deep * .5f - .2f)), Quaternion.identity, new Vector3(wide + .5f, .14f, deep + 1f), .4f);
                    foreach (var s in new[] { -1f, 1f }) { var a = new Vector3(x + s * wide * .42f, y - .2f, edge); var f = new Vector3(a.x, y - deep * .95f - .3f, 0f); f.z = _rock.Front(f.x, f.y, far) - out_ * .3f; p.Beam("wood#trim", f, a, .13f, .15f, .4f); } if (Pile.Dice.Next(4) == 0) Lamps.Add((new Vector3(x, y + 1.4f, edge + out_ * .6f), 5.5f, 1.7f, Warm));
                    if (Pile.Dice.Next(3) == 0) { p.Rope(new Vector3(x - wide * .5f, y + tall * .7f, edge), new Vector3(x - wide * .5f - R(2f, 5f), y + tall * R(.4f, .9f), edge), R(.3f, .7f), .012f); }
                }
            }
            foreach (var k in piles) yield return ($"Homes {k.Key.Item1} {k.Key.Item2} {k.Key.Item3}", k.Value);
            // washing lines and lantern strings between the walls, high above the ways
            var lines = new Pile(); for (var i = 0; i < 16; i++) { float x = -36f + i * 4.9f + R(-1f, 1f), y = R(-9f, 13f) - i % 3 * 9f; var a = new Vector3(x, Mathf.Min(y, -2.5f), _rock.Front(x, Mathf.Min(y, -2.5f), false)); var bx = x + R(-7f, 7f); var b = new Vector3(bx, y + R(-3f, 3f), _rock.Front(bx, y, true)); var ok = true; for (var k = 0; k <= 20; k++) { var q = Vector3.Lerp(a, b, k / 20f) + Vector3.down * (2.4f * 4f * k / 20f * (1f - k / 20f)); if (!_rock.Free(q.x - .3f, q.x + .3f, q.y - 1f, q.y + .3f, q.z - .3f, q.z + .3f)) ok = false; } if (!ok) continue; lines.Rope(a, b, 2.4f, .02f, "rope", 24); for (var k = 1; k < 20; k++) { var t = k / 20f; var q = Vector3.Lerp(a, b, t) + Vector3.down * (2.4f * 4f * t * (1f - t)); if (i % 2 == 0) { if (k % 2 == 0) { lines.Lump("bulb", q + Vector3.down * .12f, Vector3.one * .13f, 0f, 0f, 7); if (k % 6 == 0) Lamps.Add((q + Vector3.down * .3f, 6f, 1.6f, Warm)); } } else if (Pile.Dice.Next(3) > 0) lines.Pane(new[] { "cloth#a", "cloth#b", "sack" }[Pile.Dice.Next(3)], q + Vector3.down * .38f, Quaternion.Euler(0f, 90f + R(-8f, 8f), R(-4f, 4f)), R(.4f, .8f), .72f); } } yield return ("Lines", lines);
        }
    }
}
