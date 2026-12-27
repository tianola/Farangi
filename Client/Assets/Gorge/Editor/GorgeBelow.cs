using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>What the four deeper layers are made of: woven roots, the back of a stage, a drowned town, and the farm once more.</summary>
    internal sealed partial class GorgeTimber
    {
        private static readonly Color Pod = new Color(.36f, 1f, .80f), Pale = new Color(.86f, .93f, 1f); public readonly List<Vector3> Limbs = new List<Vector3>();
        public static readonly Vector3 Down = new Vector3(0f, -205f, 34f);

        private bool Clear(Vector3 a, Vector3 b, float wide) { var n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / .8f)); for (var i = 0; i <= n; i++) { var q = Vector3.Lerp(a, b, i / (float)n); if (!_rock.Free(q.x - wide, q.x + wide, q.y - wide, q.y + wide, q.z - wide, q.z + wide)) return false; } return true; }
        private static Vector3 Around(float a, float r) => new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);

        // ---- floors ----

        private bool Lower(Pile p, Deck d, Quaternion turn, Func<float, float, float, Vector3> w)
        {
            switch (d.Look) { case "home": return true; case "nest": Nest(p, d, w); return true; case "bough": Bough(p, d, w); return true; case "grid": case "catwalk": Grating(p, d, turn, w); return true; case "jetty": Jetty(p, d, turn, w); return true; default: return false; }
        }

        private void Fence(Pile p, Deck d, Func<float, float, float, Vector3> w) { foreach (var s in new[] { -1f, 1f }) { Rail(p, d, s * (d.HalfX - .06f), -d.HalfZ, s * (d.HalfX - .06f), d.HalfZ, w, false); if (d.Slope == 0f) Rail(p, d, -d.HalfX + .06f, s * (d.HalfZ - .06f), d.HalfX - .06f, s * (d.HalfZ - .06f), w, false); } }

        // Roots that grew into each other until they held people.
        private void Nest(Pile p, Deck d, Func<float, float, float, Vector3> w)
        {
            float hx = d.HalfX, hz = d.HalfZ; p.Box("root", w(0f, -.22f, 0f), Quaternion.identity, new Vector3(hx * 2f - .5f, .3f, hz * 2f - .5f), .7f, .05f);
            void Weave(bool along, float at, float half, float thick) { var x = R(0f, 9f); var n = Mathf.Max(4, Mathf.RoundToInt(half * 1.6f)); var way = new List<Vector3>(); for (var i = 0; i <= n; i++) { var t = -half + half * 2f * i / n; var off = Mathf.Clamp(at + .38f * Mathf.Sin(t * .8f + x) + .12f * Mathf.Sin(t * 2.3f + x * 3f), along ? -hx : -hz, along ? hx : hz); var y = -thick + .035f + .03f * Mathf.Sin(t * 2.1f + x * 2f); way.Add(along ? w(off, y, t) : w(t, y, off)); } p.Tube("root", way, t => thick * (.85f + .3f * Mathf.Sin(t * 9f + x)), 6, 0f, .75f); }
            for (var x = -hx + .15f; x < hx; x += .36f) Weave(true, x, hz, R(.11f, .17f)); for (var z = -hz + .2f; z < hz; z += .62f) Weave(false, z, hx, R(.09f, .15f));
            foreach (var s in new[] { -1f, 1f }) for (var k = 0; k < 3; k++) { Weave(true, s * (hx - .02f - k * .1f), hz + .2f, R(.16f, .24f)); Weave(false, s * (hz - .02f - k * .1f), hx + .2f, R(.16f, .24f)); }
            for (var k = 0; k < hx * hz * .5f; k++) p.Lump("soil", w(R(-.95f, .95f) * hx, -.10f, R(-.95f, .95f) * hz), new Vector3(R(.7f, 1.9f), .28f, R(.7f, 1.9f)), .3f, 1f, 12);
            Thorns(p, d, w); for (var k = 0; k < (hx + hz) * 2.6f; k++) { var side = Pile.Dice.Next(4); var t = R(-1f, 1f); var at = side < 2 ? w((side * 2 - 1) * (hx + .1f), -.15f, t * hz) : w(t * hx, -.15f, (side * 2 - 5) * (hz + .1f)); var long_ = R(.8f, 3.4f); if (!_rock.Free(at.x - .2f, at.x + .2f, at.y - long_ - .8f, at.y - .8f, at.z - .2f, at.z + .2f)) continue; if (k % 3 == 0) Drip(p, at, long_, k % 9 == 0); else GorgeRock.Hanging(p, at, long_, Around(k, 1f)); }
            for (var k = 0; k < 9; k++) { var side = Pile.Dice.Next(4); var t = R(-.95f, .95f); var at = side < 2 ? w((side * 2 - 1) * (hx - .12f), .02f, t * hz) : w(t * hx, .02f, (side * 2 - 5) * (hz - .12f)); if (Open(d, at, 1.1f)) GorgeRock.Fern(p, at, Vector3.zero, R(.3f, .55f)); }
        }

        // A thin root with a glowing pod at its end.
        private void Drip(Pile p, Vector3 at, float long_, bool lamp)
        {
            var n = Mathf.Max(3, Mathf.RoundToInt(long_ * 1.3f)); var x = R(0f, 9f); var way = new Vector3[n + 1]; for (var i = 0; i <= n; i++) { var t = i / (float)n; way[i] = at + Vector3.down * (long_ * t) + new Vector3(.13f * Mathf.Sin(t * 5f + x) * t, 0f, .13f * Mathf.Cos(t * 4f + x) * t); }
            p.Tube("root", way, t => .035f * (1f - .7f * t) + .008f, 4, .3f, .4f); var end = way[n]; p.Lump("pod", end + Vector3.down * .09f, new Vector3(.12f, .22f, .12f), .05f, 0f, 8); for (var k = 0; k < 4; k++) p.Leaf("creeper", end, Around(k * 1.571f + x, 1f) + Vector3.down * .7f, Vector3.up, .16f, .06f, .3f, .4f); if (lamp) Lamps.Add((end + Vector3.down * .1f, 6f, 1.9f, Pod));
        }

        private void Bough(Pile p, Deck d, Func<float, float, float, Vector3> w)
        {
            var n = Mathf.Max(6, Mathf.RoundToInt(d.HalfZ * 4f)); const int m = 17; var x0 = R(0f, 9f); var turn = Quaternion.Euler(0f, d.Yaw, 0f); p.Grid("root", n + 1, m, (i, j) =>
            {
                var z = -d.HalfZ + d.HalfZ * 2f * i / n; var a = (j % (m - 1)) * 6.28318f / (m - 1); var lump = 1f + .10f * GorgeRock.Noise(z * .7f + x0, a * 1.3f); float cx = Mathf.Cos(a), sy = Mathf.Sin(a); var up = sy > 0f ? -.2f + .2f * Mathf.Sqrt(sy) : -.2f + sy * d.HalfX * 1.05f * lump; return (w(cx * (d.HalfX + .16f) * lump, up, z), turn * new Vector3(cx * .8f, sy > 0f ? 1f : sy, 0f).normalized, sy < 0f ? .7f : .95f, .5f + .25f * GorgeRock.Noise(z * 2f, a * 3f), sy > 0f ? .75f : .2f);
            });
            for (var z = -d.HalfZ + 1f; z < d.HalfZ - 1f; z += R(1.2f, 2f)) { var s = Pile.Dice.Next(2) * 2 - 1; var from = w(s * d.HalfX, -.5f, z); var out_ = turn * new Vector3(s, R(-.9f, -.2f), R(-.5f, .5f)).normalized; var long_ = R(1f, 2.4f); if (!_rock.Free(from.x + out_.x * long_ - .2f, from.x + out_.x * long_ + .2f, from.y - long_, from.y - .9f, from.z + out_.z * long_ - .2f, from.z + out_.z * long_ + .2f)) continue; p.Tube("root", new[] { from, from + out_ * long_ * .5f + Vector3.down * .15f, from + out_ * long_ + Vector3.down * .5f }, t => .11f * (1f - .8f * t), 6, 0f, .5f); for (var k = 0; k < 16; k++) p.Leaf("crown", from + out_ * (long_ * R(.35f, 1.05f)) + Vector3.down * (.4f * R(.3f, 1f)), Around(R(0f, 6.28f), 1f) + Vector3.down * R(.2f, 1f), Vector3.up, R(.18f, .34f), R(.09f, .15f), .3f, .5f); if (Pile.Dice.Next(3) == 0) Drip(p, from + out_ * long_ + Vector3.down * .5f, R(.5f, 1.8f), Pile.Dice.Next(2) == 0); }
            for (var k = 0; k < 9; k++) { var at = -d.HalfX + d.HalfX * 2f * (k + .5f) / 9f; var x = R(0f, 9f); var thick = R(.10f, .16f); var way = new List<Vector3>(); for (var i = 0; i <= n; i++) { var t = -d.HalfZ + d.HalfZ * 2f * i / n; way.Add(w(at + .13f * Mathf.Sin(t * .8f + x), -thick + .03f + .02f * Mathf.Sin(t * 1.9f + x), t)); } p.Tube("root", way, t => thick * (.85f + .25f * Mathf.Sin(t * 11f + x)), 6, 0f, .95f); }
            for (var k = 0; k < 2; k++) { var x = k * 3.1f; var way = new List<Vector3>(); for (var i = 0; i <= n * 2; i++) { var t = i / (n * 2f); var a = t * d.HalfZ * 1.7f + x; var up = Mathf.Sin(a); way.Add(w(Mathf.Cos(a) * (d.HalfX + .22f), up > 0f ? -.05f : -.2f + up * d.HalfX * 1.1f, -d.HalfZ + d.HalfZ * 2f * t)); } p.Tube("root", way, t => .09f + .03f * Mathf.Sin(t * 20f), 6, 0f, .8f); }
            for (var z = -d.HalfZ + .5f; z < d.HalfZ; z += .55f) { var s = Pile.Dice.Next(2) * 2 - 1; GorgeRock.Fern(p, w(s * (d.HalfX - R(.0f, .16f)), -.03f, z), Vector3.zero, R(.2f, .45f)); }
            Thorns(p, d, w);
        }

        // In the forest nobody built a rail: young shoots stand along the edge and a vine runs from one to the next.
        private void Thorns(Pile p, Deck d, Func<float, float, float, Vector3> w)
        {
            void Side(float x0, float z0, float x1, float z1)
            {
                var a = w(x0, 0f, z0); var b = w(x1, 0f, z1); var n = Mathf.Max(2, Mathf.RoundToInt((b - a).magnitude / 1.15f)); Vector3? was = null; for (var i = 0; i <= n; i++)
                {
                    var foot = Vector3.Lerp(a, b, i / (float)n); if (!Open(d, foot, .7f)) { was = null; continue; } var top = foot + new Vector3(R(-.12f, .12f), R(.85f, 1.15f), R(-.12f, .12f)); p.Tube("root", new[] { foot + Vector3.down * .3f, Vector3.Lerp(foot, top, .5f) + new Vector3(R(-.07f, .07f), 0f, R(-.07f, .07f)), top, top + new Vector3(R(-.2f, .2f), R(.1f, .5f), R(-.2f, .2f)) }, t => .06f * (1f - .75f * t) + .012f, 6, 0f, .7f);
                    for (var k = 0; k < 5; k++) p.Leaf("creeper", Vector3.Lerp(foot, top, R(.4f, 1.1f)), Around(R(0f, 6.28f), 1f) + Vector3.up * R(-.4f, .5f), Vector3.up, R(.12f, .2f), R(.07f, .11f), .3f, .4f); if (was is { } q) foreach (var h in new[] { .92f, .52f }) { var u = Vector3.Lerp(new Vector3(q.x, foot.y, q.z), q, h); u.y = q.y - (1f - h) * .95f; var v = top + Vector3.down * ((1f - h) * .95f); p.Tube("root", new[] { u, Vector3.Lerp(u, v, .33f) + Vector3.down * R(.02f, .12f), Vector3.Lerp(u, v, .66f) + Vector3.down * R(.02f, .12f), v }, _ => .024f, 5, .1f, .6f); } was = top;
                }
            }
            float hx = d.HalfX - .04f, hz = d.HalfZ - .04f; foreach (var s in new[] { -1f, 1f }) { Side(s * hx, -d.HalfZ, s * hx, d.HalfZ); if (d.Slope == 0f) Side(-hx, s * hz, hx, s * hz); }
        }

        // What a crew leaves along the edges of its floors, and crosses of tape where somebody is meant to stand.
        private void Props(Pile p, Deck d)
        {
            var stage = d.Look == "grid"; bool Room(Vector3 at, float reach) { if (!Open(d, at, .9f)) return false; if (GorgeWeightView.Gap(_place, d) is { } gap && new Vector2(gap.x - at.x, gap.z - at.z).magnitude < reach + GorgeWeightView.Half) return false; foreach (var s in _place.Spots) if (Mathf.Abs(s.At.y - at.y) < 1f && new Vector2(s.At.x - at.x, s.At.z - at.z).magnitude < reach) return false; foreach (var b in _place.Blocks) if (Mathf.Abs(b.Y - at.y) < 1f && new Vector2(b.X - at.x, b.Z - at.z).magnitude < reach + Mathf.Max(b.HalfX, b.HalfZ)) return false; return true; }
            void At(float x, float z, float yaw)
            {
                var q = d.World(x, z); var at = GorgeRock.V(q); if (!Room(at, 1.1f)) return; var turn = Quaternion.Euler(0f, yaw + d.Yaw, 0f); Vector3 L(float a, float b, float c) => at + turn * new Vector3(a, b, c); switch (d.Look == "jetty" ? new[] { 0, 0, 4, 5 }[Pile.Dice.Next(4)] : Pile.Dice.Next(stage ? 9 : 7))
                {
                    case 0: for (var k = 0; k < 5; k++) p.Tube("rope", Enumerable.Range(0, 15).Select(i => L(0f, .03f + k * .045f, 0f) + Around(i * .4488f + k, .3f - .025f * (k % 3))).ToArray(), _ => .028f, 5); break;
                    case 1: case 2: { var many = Pile.Dice.Next(2, 5); for (var k = 0; k < many; k++) { var tall = R(1.2f, 2.3f); var wide = R(.8f, 1.5f); p.Box(new[] { "front#a", "front#b", "front#c", "canvas" }[Pile.Dice.Next(4)], L(R(-.15f, .15f), tall * .49f, -.1f + k * .09f), turn * Quaternion.Euler(-9f, R(-3f, 3f), 0f), new Vector3(wide, tall, .03f), .1f, .004f); if (k == many - 1) { foreach (var s in new[] { -1f, 1f }) p.Box("wood#trim", L(s * wide * .42f, tall * .49f, -.06f + k * .09f), turn * Quaternion.Euler(-9f, 0f, 0f), new Vector3(.06f, tall, .035f), 0f); p.Box("wood#trim", L(0f, tall * .6f, -.06f + k * .09f), turn * Quaternion.Euler(-9f, 0f, 0f), new Vector3(wide * .9f, .06f, .035f), 0f); } } break; }
                    case 3: for (var k = 0; k < 4; k++) { var c = L(R(-.4f, .4f), 0f, R(-.15f, .2f)); var r = R(.09f, .15f); p.Tube("iron", new[] { c, c + Vector3.up * r * 2f }, _ => r, 12); p.Lump(new[] { "front#a", "stage#sun", "velvet", "front#b" }[k], c + Vector3.up * r * 2f, new Vector3(r * 1.8f, .03f, r * 1.8f), 0f, 0f, 12); } p.Beam("wood", L(.3f, .28f, 0f), L(-.1f, .5f, .1f), .02f, .02f, 0f); break;
                    case 4: for (var k = 0; k < 6; k++) p.Lump("sack", L((k % 3 - 1) * .36f + R(-.05f, .05f), .13f + k / 3 * .2f, R(-.08f, .08f)), new Vector3(.48f, .26f, .34f), .2f, 0f); break;
                    case 5: for (var k = 0; k < 4; k++) p.Beam("wood#trim", L(-.4f + k * .12f, .02f, .2f), L(-.5f + k * .2f, R(1.9f, 2.6f), -.25f), .045f, .06f, 0f); p.Lump("rope", L(-.2f, 1.1f, 0f), new Vector3(.6f, .1f, .16f), .1f, 0f); break;
                    case 6: p.Pane("eyecard", L(0f, .62f, .02f), turn * Quaternion.Euler(-12f, 0f, R(-14f, 14f)), .8f, .8f); p.Box("wood#trim", L(0f, .4f, -.06f), turn * Quaternion.Euler(-12f, 0f, 0f), new Vector3(.08f, .9f, .04f), 0f); break;
                    default: p.Beam("iron", at, at + Vector3.up * 1.5f, .05f, .05f, 0f); p.Beam("iron", L(-.3f, .03f, 0f), L(.3f, .03f, 0f), .05f, .05f, 0f); Can(p, at + Vector3.up * 1.55f, turn * new Vector3(R(-.6f, .6f), .1f, 1f), true); break;
                }
            }
            foreach (var s in new[] { -1f, 1f }) { for (var z = -d.HalfZ + 1f; z < d.HalfZ - .6f; z += R(1.3f, 2.3f)) At(s * (d.HalfX - .45f), z, s < 0f ? 90f : -90f); for (var x = -d.HalfX + 1.2f; x < d.HalfX - .8f; x += R(1.3f, 2.3f)) At(x, s * (d.HalfZ - .45f), s < 0f ? 0f : 180f); }
            if (d.Look == "jetty") return; for (var k = 0; k < d.HalfX * d.HalfZ * .22f; k++) { var at = GorgeRock.V(d.World(R(-.75f, .75f) * d.HalfX, R(-.75f, .75f) * d.HalfZ)) + Vector3.up * .012f; if (!Room(at, .7f)) continue; var a = R(0f, 180f); foreach (var s in new[] { 45f, -45f }) p.Box(k % 4 == 0 ? "red" : "paper", at, Quaternion.Euler(0f, a + s, 0f), new Vector3(.42f, .008f, .055f), 0f, 0f); } if (stage) for (var k = 0; k < 7; k++) p.Pane("letter", GorgeRock.V(d.World(R(-.8f, .8f) * d.HalfX, R(-.8f, .8f) * d.HalfZ)) + Vector3.up * .014f, Quaternion.Euler(-90f, R(0f, 360f), 0f), .21f, .29f);
        }

        // Narrow boards with light between them, in an iron frame that hangs from above.
        private void Grating(Pile p, Deck d, Quaternion turn, Func<float, float, float, Vector3> w)
        {
            float hx = d.HalfX, hz = d.HalfZ; var lean = turn * Quaternion.Euler(-Mathf.Atan(d.Slope) * Mathf.Rad2Deg, 0f, 0f); var long_ = hz * 2f * Mathf.Sqrt(1f + d.Slope * d.Slope); var n = Mathf.RoundToInt(long_ / .2f); var gap = d.Slope == 0f && d.Yaw == 0f ? GorgeWeightView.Gap(_place, d) : null; var half = GorgeWeightView.Half; float gx = gap?.x - d.X ?? 99f, gz = gap?.z - d.Z ?? 99f;
            void Boards(float x0, float x1, int i) { if (x1 - x0 > .1f) p.Box("stage", w((x0 + x1) * .5f, -.03f, -hz + hz * 2f * (i + .5f) / n), lean, new Vector3(x1 - x0, .05f, long_ / n - .035f), 0f, .007f); }
            for (var i = 0; i < n; i++) if (Mathf.Abs(-hz + hz * 2f * (i + .5f) / n - gz) < half) { Boards(-hx + .04f, gx - half, i); Boards(gx + half, hx - .04f, i); } else Boards(-hx + .04f, hx - .04f, i);
            void Under(float x0, float z0, float x1, float z1, float down, float wide, float high)
            {
                var a = w(x0, down, z0); var b = w(x1, down, z1); var along = x0 == x1; if (gap == null || Mathf.Abs(along ? x0 - gx : z0 - gz) > half) { p.Beam("iron", a, b, wide, high, 0f); return; }
                if (along) { if (gz - half > z0 + .05f) p.Beam("iron", a, w(x0, down, gz - half), wide, high, 0f); if (gz + half < z1 - .05f) p.Beam("iron", w(x0, down, gz + half), b, wide, high, 0f); } else { if (gx - half > x0 + .05f) p.Beam("iron", a, w(gx - half, down, z0), wide, high, 0f); if (gx + half < x1 - .05f) p.Beam("iron", w(gx + half, down, z0), b, wide, high, 0f); }
            }
            if (gap != null) { float back = Mathf.Max(-hz, gz - half), front = Mathf.Min(hz, gz + half); foreach (var s in new[] { -1f, 1f }) p.Beam("iron", w(gx + s * half, -.12f, back), w(gx + s * half, -.12f, front), .07f, .16f, 0f); foreach (var z in new[] { back, front }) if (Mathf.Abs(z) < hz - .05f) p.Beam("iron", w(gx - half, -.12f, z), w(gx + half, -.12f, z), .07f, .16f, 0f); }
            foreach (var s in new[] { -1f, 1f }) { Under(s * hx, -hz, s * hx, hz, -.12f, .09f, .2f); if (d.Slope == 0f) Under(-hx, s * hz, hx, s * hz, -.12f, .09f, .2f); } for (var x = -hx + 1f; x < hx; x += 1.6f) Under(x, -hz, x, hz, -.13f, .07f, .12f); Fence(p, d, w);
            foreach (var sx in new[] { -1f, 1f }) for (var z = -hz; z <= hz + .1f; z += Mathf.Max(3f, hz)) { var a = w(sx * hx, 0f, z); var b = a + new Vector3(0f, R(9f, 15f), 0f); if (Clear(a + Vector3.up * 3.4f, b, .15f)) p.Rope(a, b, 0f, .02f, "iron", 2); }
            if (d.Slope == 0f) foreach (var s in new[] { -1f, 1f }) { var a = w(s * (hx - .3f), 0f, -hz + .3f); if (!Open(d, a, 1f)) continue; p.Beam("iron", a, a + Vector3.up * 2.5f, .06f, .06f, 0f); Can(p, a + Vector3.up * 2.5f, (w(0f, .4f, 0f) - a).normalized, true); }
        }

        // A stage light: a can with a warm glass, looking at something.
        private void Can(Pile p, Vector3 at, Vector3 way, bool lit)
        {
            way = (way + Vector3.down * .5f).normalized; p.Tube("iron", new[] { at - way * .22f, at, at + way * .3f }, t => .12f + .07f * t, 9, 0f, 0f); p.Lump("bulb", at + way * .29f, Vector3.one * .22f, 0f, 0f, 9); if (lit) Lamps.Add((at + way * .9f, 11f, 3.4f, Stage));
        }

        private void Jetty(Pile p, Deck d, Quaternion turn, Func<float, float, float, Vector3> w)
        {
            float hx = d.HalfX, hz = d.HalfZ; var rows = Mathf.RoundToInt(hx * 2f / .27f); for (var i = 0; i < rows; i++) { var x = -hx + hx * 2f * (i + .5f) / rows; var from = -hz + R(-.25f, .1f); while (from < hz) { var to = Mathf.Min(hz + R(-.1f, .25f), from + R(1.6f, 3.2f)); if (Pile.Dice.Next(26) > 0) p.Box("silver", w(x, -.035f + R(-.012f, .012f), (from + to) * .5f), turn * Quaternion.Euler(R(-.4f, .4f), R(-.5f, .5f), R(-1f, 1f)), new Vector3(.245f, .06f, to - from - .02f), 0f, .009f); from = to; } }
            for (var z = -hz + .3f; z < hz; z += 1.5f) p.Beam("silver", w(-hx, -.16f, z), w(hx, -.16f, z), .13f, .18f, 0f); for (var x = -hx; x <= hx + .1f; x += hx * 2f / Mathf.Max(2, Mathf.RoundToInt(hx * 2f / 2.6f))) foreach (var s in new[] { -1f, 1f }) { var a = w(x, 0f, s * hz); p.Beam("silver", a + Vector3.down * 5f, a + new Vector3(R(-.1f, .1f), Open(d, a, 1.2f) ? R(.4f, 1.3f) : -.05f, R(-.1f, .1f)), .17f, .17f, 0f); }
            var lamp = w(-hx + .3f, 0f, hz - .3f); if (Open(d, lamp, 1f)) { p.Beam("silver", lamp, lamp + Vector3.up * 2.3f, .1f, .1f, 0f); Lantern(p, lamp + Vector3.up * 2.2f, Vector3.right, true, 1.2f); }
        }

        // ---- what stands on them ----

        /// <summary>The solid things of the deep, one drawing for each word the map uses.</summary>
        public void Things(Pile p, int layer)
        {
            foreach (var b in _shown.Blocks.Where(b => GorgePlace.LayerAt(b.Y) == layer))
            {
                var at = new Vector3(b.X, b.Y, b.Z); var q = Quaternion.Euler(0f, b.Yaw, 0f); if (b.Look == "trunk") Trunk(p, at, b.HalfX);
                else if (b.Look == "crate") { p.Box("wood", at + Vector3.up * b.Tall * .5f, q, new Vector3(b.HalfX * 2f - .06f, b.Tall - .06f, b.HalfZ * 2f - .06f), 0f); foreach (var y in new[] { .06f, b.Tall - .06f }) foreach (var s in new[] { -1f, 1f }) { p.Box("wood#trim", at + Vector3.up * y + q * new Vector3(0f, 0f, s * (b.HalfZ - .03f)), q, new Vector3(b.HalfX * 2f, .12f, .08f), 0f); p.Box("wood#trim", at + Vector3.up * y + q * new Vector3(s * (b.HalfX - .03f), 0f, 0f), q, new Vector3(.08f, .12f, b.HalfZ * 2f), 0f); } if (b.HalfX > 1f) for (var i = 0; i < 4; i++) p.Lump("sack", at + q * new Vector3(R(-.7f, .7f) * b.HalfX, b.Tall + .14f, R(-.2f, .2f)), new Vector3(.6f, .34f, .42f), .2f, 0f); }
                else if (b.Look == "bench")
                {
                    p.Box("wood", at + Vector3.up * .97f, q, new Vector3(b.HalfX * 2f, .08f, b.HalfZ * 2f), 0f); foreach (var x in new[] { -1f, 1f }) foreach (var z in new[] { -1f, 1f }) p.Beam("wood#trim", at + new Vector3(x * (b.HalfX - .12f), 0f, z * (b.HalfZ - .12f)), at + new Vector3(x * (b.HalfX - .12f), .94f, z * (b.HalfZ - .12f)), .1f, .1f, 0f);
                    for (var i = 0; i < 9; i++) p.Pane("letter", at + new Vector3(R(-1f, .4f), 1.016f + i * .003f, R(-.45f, .45f)), Quaternion.Euler(-90f, R(0f, 360f), 0f), .22f, .3f); var m = at + new Vector3(1f, 1.02f, 0f); for (var i = 0; i < 5; i++) p.Box(new[] { "front#a", "front#b", "front#c" }[i % 3], m + new Vector3(i * .1f - .2f, .12f + i % 2 * .05f, (i % 2 - .5f) * .3f), Quaternion.identity, new Vector3(.09f, .24f + i % 2 * .1f, .12f), 0f, .004f); Lantern(p, at + new Vector3(-1.3f, 1.55f, 0f), Vector3.zero, true, 1.1f); p.Beam("iron", at + new Vector3(-1.3f, 1f, 0f), at + new Vector3(-1.3f, 1.56f, 0f), .03f, .03f, 0f);
                }
                else if (b.Look == "roof") House(p, at + Vector3.down * 2.55f, b.Yaw, b.HalfX * 2f - .2f, b.HalfZ * 2f - .1f, 2.7f, 4.7f, false, false, 2);
                else if (b.Look == "post") { p.Beam("silver", at, at + Vector3.up * 2.6f, .2f, .2f, 0f); Lantern(p, at + Vector3.up * 2.4f, Vector3.right, true, 1.2f); }
            }
            foreach (var s in _shown.Spots.Where(s => s.Layer == layer))
            {
                var at = GorgeRock.V(s.At); if (s.Kind == "lever") { if (s.Id == "bell") { foreach (var x in new[] { -.55f, .55f }) p.Beam("silver", at + new Vector3(x, 0f, .3f), at + new Vector3(x * .8f, 2.3f, .3f), .13f, .13f, 0f); p.Beam("silver", at + new Vector3(-.65f, 2.25f, .3f), at + new Vector3(.65f, 2.25f, .3f), .13f, .15f, 0f); } else { p.Box("iron", at + new Vector3(0f, .16f, .25f), Quaternion.identity, new Vector3(.5f, .32f, .6f), 0f); p.Lump("iron", at + new Vector3(0f, .38f, .25f), new Vector3(.12f, .46f, .46f), 0f, 0f, 12); } }
                else if (s.Id == "bottle") { p.Lump("glass", at + Vector3.up * .16f, new Vector3(.18f, .32f, .18f), 0f, 0f, 10); p.Tube("glass", new[] { at + Vector3.up * .28f, at + Vector3.up * .42f }, _ => .035f, 8); p.Pane("letter", at + Vector3.up * .15f, Quaternion.Euler(0f, 30f, 8f), .08f, .2f); }
            }
        }

        // A tree that hangs: its roots hold the rock above, its crown looks for light below.
        private void Trunk(Pile p, Vector3 at, float r)
        {
            var top = at + new Vector3(R(-1f, 1f), R(8f, 11f), R(-1f, 1f)); var end = at + new Vector3(R(-1f, 1f), -R(6f, 8f), R(-1f, 1f)); if (!Clear(at + Vector3.down * 1.2f, end, .4f)) end = at + Vector3.down * 1.4f; var way = new List<Vector3>(); for (var i = 0; i <= 10; i++) { var t = i / 10f; way.Add(at + Vector3.up * 4f * (1f - t)); } way.Insert(0, Vector3.Lerp(at + Vector3.up * 4f, top, .5f)); way.Insert(0, top); way.Add(Vector3.Lerp(at, end, .5f)); way.Add(end); p.Tube("root", way, t => r * (t < .2f ? 1.5f - 2.5f * t : t > .8f ? 1f - 3.6f * (t - .8f) : 1f), 14, 0f, .6f);
            for (var k = 0; k < 7; k++) { var a = k * .8976f + R(-.3f, .3f); var o = Around(a, 1f); var far = R(2.4f, 5f); var tip = top + o * far + Vector3.up * R(1f, 3f); if (Clear(top + o, tip, .3f)) p.Tube("root", new[] { top + Vector3.down * 1.2f, top + o * far * .4f + Vector3.up * .3f, tip }, t => r * .55f * (1f - .75f * t), 7, 0f, .5f); }
            var twist = R(0f, 6f); for (var k = 0; k < 9; k++) { var strand = new List<Vector3>(); var a0 = k * .698f + twist; var thick = R(.07f, .15f); for (var i = 0; i <= 16; i++) { var t = i / 16f; var a = a0 + t * (k % 3 == 0 ? 2.6f : 1.1f) + .2f * Mathf.Sin(t * 7f + k); var out_ = r * (1.02f + .05f * Mathf.Sin(t * 9f + k)) + (t < .12f ? (.12f - t) * 9f : 0f); strand.Add(at + Vector3.up * (t < .12f ? .02f + t * 1.2f : .16f + (t - .12f) * 7.4f) + Around(a, out_)); } p.Tube("root", strand, t => thick * (1.15f - .3f * t), 7, 0f, .75f); }
            for (var k = 0; k < 7; k++) { var a = R(0f, 6.28f); var y = R(.5f, 3.4f); p.Lump("cap", at + Around(a, r * 1.05f) + Vector3.up * y, new Vector3(.34f, .09f, .34f) * R(.7f, 1.4f), .15f, .1f, 10); } for (var k = 0; k < 26; k++) { var a = R(0f, 6.28f); p.Leaf("creeper", at + Around(a, r * 1.08f) + Vector3.up * R(.2f, 4f), Around(a, .6f) + Vector3.down, Vector3.up, R(.16f, .26f), R(.09f, .14f), .3f, .3f); } { var knot = at + Around(1f, r + .1f) + Vector3.up * 3.6f; var arm = knot + Around(1f, .8f) + Vector3.up * .25f; p.Tube("root", new[] { knot, Vector3.Lerp(knot, arm, .5f) + Vector3.up * .15f, arm }, t => .06f - .03f * t, 6, 0f, .5f); Drip(p, arm, .9f, true); }
            if (end.y > at.y - 3f) return; for (var k = 0; k < 9; k++) { var o = (Around(k * .698f, 1f) + Vector3.down * R(.4f, 1f)).normalized; var from = Vector3.Lerp(at + Vector3.down * 2.5f, end, R(.1f, 1f)); var far = R(1.8f, 3.4f); var tip = from + o * far; if (!Clear(from + o, tip, .3f)) continue; p.Tube("root", new[] { from, from + o * far * .5f + Vector3.up * .2f, tip }, t => r * .3f * (1f - .8f * t), 6, 0f, .4f); for (var l = 0; l < 55; l++) p.Leaf("crown", from + o * (far * R(.4f, 1.1f)) + UnityEngine.Random.insideUnitSphere * .7f, UnityEngine.Random.onUnitSphere + Vector3.down * .6f, Vector3.up, R(.2f, .38f), R(.1f, .17f), .3f, .5f, .8f, 1); if (k % 3 == 0) Drip(p, tip, R(.4f, 1.4f), true); }
        }

        // ---- what fills the air between the cliffs ----

        public IEnumerable<(string name, Pile pile)> Fill(int layer)
        {
            Pile.Dice = new System.Random(300 + layer); UnityEngine.Random.InitState(300 + layer); var p = new Pile(); foreach (var d in _shown.Decks) if (d.Layer == layer && d.Slope == 0f && d.Shift == null && (d.Look == "grid" || d.Look == "jetty" || d.Y < -58f && (d.Look == "rock" || d.Look == "stage"))) Props(p, d); if (layer == 2) { yield return ("Left behind", p); yield break; } Things(p, layer); yield return ("Things " + layer, p); if (layer == 3) foreach (var x in Ceiling()) yield return x; if (layer == 4) foreach (var x in Loft()) yield return x; if (layer == 5) yield return ("Drowned town", Drowned()); if (layer == 6) yield return ("The other ground", Ground());
        }

        // Boughs as thick as houses, from one cliff to the other. Everything in the forest hangs from them.
        private IEnumerable<(string, Pile)> Ceiling()
        {
            for (var k = 0; k < 19; k++)
            {
                var p = new Pile(); var x = -54f + k * 5.6f + R(-1.4f, 1.4f); var bend = R(-7f, 7f); var y = -81f + R(-2f, 2.5f); var thick = R(.45f, 1.1f); Vector3[] way = null; for (var tries = 0; tries < 8 && way == null; tries++) { var w = new Vector3[15]; for (var i = 0; i < 15; i++) { var t = i / 14f; var q = new Vector3(x + bend * Mathf.Sin(t * 3.14f), y + 2.6f * Mathf.Sin(t * 3.14f) + .5f * Mathf.Sin(t * 11f + k), 0f); var near = _rock.Front(q.x, q.y, false) - .8f; var far = _rock.Front(q.x, q.y, true) + .8f; q.z = Mathf.Lerp(near, far, t); w[i] = q; } var ok = true; for (var i = 1; i < 14; i++) if (!Clear(w[i - 1], w[i], thick + .1f)) ok = false; if (ok) way = w; else { y += R(-1.2f, 1.2f); x += R(-1.5f, 1.5f); } } if (way == null) continue;
                p.Tube("root", way, t => thick * (1.35f - .7f * Mathf.Sin(t * 3.14f)), 12, 0f, .8f); for (var i = 1; i < 14; i++) { Limbs.Add(way[i] + Vector3.down * thick * .4f); if (Pile.Dice.Next(3) > 0) { var long_ = R(3f, 13f); var at = way[i] + new Vector3(R(-.4f, .4f), -thick * .6f, 0f); while (long_ > 1f && !Clear(at, at + Vector3.down * long_, .4f)) long_ -= 1.5f; if (long_ > 1f) Drip(p, at, long_, i % 2 == 0); } if (Pile.Dice.Next(2) == 0) { var a = way[i] + Vector3.down * thick * .5f; if (Clear(a, a + Vector3.down * 3f, .4f)) GorgeRock.Hanging(p, a, R(1.2f, 3.4f), Vector3.right); } }
                yield return ("Bough " + k, p);
            }
        }

        // Curtains, painted weather, wheels and sandbags: what a picture needs so that nobody sees them.
        private IEnumerable<(string, Pile)> Loft()
        {
            Pile p = null; var piles = new Dictionary<(int, int), Pile>(); Pile At(Vector3 q) { var k = (Mathf.FloorToInt(q.x / 26f), Mathf.FloorToInt(q.y / 20f)); if (!piles.TryGetValue(k, out var v)) piles[k] = v = new Pile(); return v; } bool Room(Vector3 c, Vector3 half) => _rock.Free(c.x - half.x, c.x + half.x, c.y - half.y, c.y + half.y, c.z - half.z, c.z + half.z);
            for (int k = 0, done = 0; k < 900 && done < 26; k++) { var wide = R(4f, 9f); var tall = R(9f, 18f); var far = k % 2 == 0; var c = new Vector3(R(-46f, 42f), R(-152f, -128f), far ? R(38f, 41f) : R(3f, 7f)); if (!Room(c, new Vector3(wide * .5f, tall * .5f, .5f))) continue; p = At(c); Drape(p, c, wide, tall, far, new[] { "velvet", "velvet", "canvas" }[Pile.Dice.Next(3)]); Lamps.Add((c + new Vector3(0f, -tall * .3f, far ? -2.4f : 2.4f), 11f, 3.8f, k % 3 == 0 ? new Color(.72f, .62f, 1f) : Stage)); done++; }
            for (int k = 0, done = 0; k < 900 && done < 24; k++) { var size = R(1.2f, 2.6f); var c = new Vector3(R(-44f, 40f), R(-150f, -118f), R(6f, 38f)); if (!Room(c, new Vector3(size * 2f, size * 1.4f, .3f))) continue; p = At(c); Painted(p, c, size, k % 4); done++; }
            for (int k = 0, done = 0; k < 900 && done < 16; k++) { var r = R(1f, 2.3f); var c = new Vector3(R(-40f, 36f), R(-134f, -117f), R(5f, 40f)); if (!Room(c, new Vector3(r, r, .4f))) continue; p = At(c); Wheel(p, c, r); foreach (var s in new[] { -1f, 1f }) { var a = c + Vector3.right * (s * r); var down = R(4f, 17f); while (down > 2f && !Clear(a, a + Vector3.down * down, .3f)) down -= 2f; if (down <= 2f) continue; p.Rope(a, a + Vector3.down * down, 0f, .025f, "rope", 3); if (s > 0f) for (var i = 0; i < 4; i++) p.Box("iron", a + Vector3.down * (down + .1f + i * .17f), Quaternion.Euler(0f, R(-3f, 3f), 0f), new Vector3(.5f, .15f, .3f), 0f); else p.Lump("sack", a + Vector3.down * (down + .3f), new Vector3(.42f, .7f, .42f), .15f, 0f); } done++; }
            for (int k = 0, done = 0; k < 900 && done < 60; k++) { var c = new Vector3(R(-42f, 38f), R(-158f, -122f), R(4f, 40f)); var up = R(4f, 11f); if (!Clear(c, c + Vector3.up * up, .3f)) continue; p = At(c); p.Rope(c, c + Vector3.up * up, 0f, .018f, "rope", 2); p.Lump("sack", c + Vector3.down * .3f, new Vector3(.4f, .68f, .4f), .15f, 0f); p.Rope(c + Vector3.down * .02f, c + Vector3.down * .1f, 0f, .06f, "rope", 2); done++; }
            for (int k = 0, done = 0; k < 600 && done < 12; k++) { var c = new Vector3(R(-34f, 30f), R(-146f, -119f), R(7f, 37f)); if (!Room(c, new Vector3(3f, .8f, .5f))) continue; p = At(c); p.Beam("iron", c + Vector3.left * 2.8f, c + Vector3.right * 2.8f, .08f, .08f, 0f); foreach (var s in new[] { -2.4f, 2.4f }) p.Rope(c + Vector3.right * s, c + Vector3.right * s + Vector3.up * 6f, 0f, .015f, "iron", 2); for (var i = 0; i < 4; i++) Can(p, c + new Vector3(-2.1f + i * 1.4f, -.25f, 0f), new Vector3(R(-.4f, .4f), -.4f, Pile.Dice.Next(2) * 2 - 1), i == 1 || i == 3 && done % 2 == 0); done++; }
            foreach (var k in piles) yield return ("Loft " + k.Key.Item1 + " " + k.Key.Item2, k.Value);
        }

        private void Drape(Pile p, Vector3 c, float wide, float tall, bool far, string mat)
        {
            var n = Mathf.RoundToInt(wide * 5f); var x0 = R(0f, 9f); const int rows = 9; float Fold(float x, float t) => (.16f + .10f * t) * Mathf.Sin(x * 5.2f + x0 + .7f * Mathf.Sin(x * 1.3f)); p.Grid(mat, n + 1, rows, (i, j) => { var x = -wide * .5f + wide * i / n; var t = j / (rows - 1f); var pull = 1f - .06f * Mathf.Sin(t * 3.14f); var z = Fold(x, t); var slope = (Fold(x + .02f, t) - z) / .02f; return (c + new Vector3(x * pull, tall * (.5f - t) + .12f * t * Mathf.Sin(x * 3f + x0), z), new Vector3(-slope, 0f, 1f).normalized * (far ? -1f : 1f), Mathf.Clamp01(.55f + z * (far ? -2f : 2f)), .5f + z * (far ? -1f : 1f), 0f); }, null, far);
            var a = c + Vector3.up * tall * .5f; p.Beam("wood#trim", a + Vector3.left * (wide * .53f), a + Vector3.right * (wide * .53f), .14f, .14f, 0f); foreach (var s in new[] { -.45f, 0f, .45f }) p.Rope(a + Vector3.right * (s * wide), a + Vector3.right * (s * wide) + Vector3.up * 7f, 0f, .02f, "rope", 2);
        }

        // Clouds, waves, a hill and a sun, cut from board. Seen from behind they are frames and laths.
        private void Painted(Pile p, Vector3 c, float s, int kind)
        {
            var paint = new[] { "front#a", "front#c", "front#b", "stage#sun" }[kind]; void Disc(Vector3 at, float r, string m, float deep = .05f) => p.Lump(m, at, new Vector3(r * 2f, r * 2f, deep), 0f, 0f, 20);
            if (kind == 0) foreach (var (x, y, r) in new[] { (-1.1f, -.1f, .6f), (-.4f, .25f, .8f), (.5f, .15f, .7f), (1.2f, -.15f, .5f), (0f, -.3f, .7f) }) { Disc(c + new Vector3(x, y, 0f) * s, r * s, paint); Disc(c + new Vector3(x, y, .012f) * s, r * s * .86f, "canvas", .06f); }
            else if (kind == 1) for (var row = 0; row < 3; row++) for (var i = 0; i < 6; i++) Disc(c + new Vector3((i - 2.5f + row * .5f) * .62f, -.7f + row * .1f, row * -.09f) * s, .46f * s, row % 2 == 0 ? paint : "front#a");
            else if (kind == 2) { for (var i = 0; i < 9; i++) { var h = .3f + 1f * Mathf.Sin((i + .5f) / 9f * 3.14f); p.Box(paint, c + new Vector3((i - 4f) * .42f, h * .5f - .8f, 0f) * s, Quaternion.identity, new Vector3(.43f * s, h * s, .04f), 0f, .004f); } p.Box("front#c", c + new Vector3(.2f, .45f, .03f) * s, Quaternion.identity, new Vector3(.4f, .4f, .03f) * s, 0f, .004f); }
            else { Disc(c, .8f * s, paint); for (var i = 0; i < 12; i++) { var a = i * .5236f; p.Box(paint, c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (1.15f * s), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg), new Vector3(.5f * s, .12f * s, .04f), 0f, .004f); } }
            p.Beam("wood#trim", c + new Vector3(-1.3f * s, 0f, -.12f), c + new Vector3(1.3f * s, 0f, -.12f), .06f, .08f, 0f); foreach (var x in new[] { -.8f, .8f }) { p.Beam("wood#trim", c + new Vector3(x * s, -.7f * s, -.1f), c + new Vector3(x * s, .7f * s, -.1f), .06f, .06f, 0f); p.Rope(c + new Vector3(x * s, .6f * s, -.1f), c + new Vector3(x * s, .6f * s + 6f, -.1f), 0f, .015f, "rope", 2); }
        }

        private void Wheel(Pile p, Vector3 c, float r)
        {
            const int n = 18; for (var i = 0; i < n; i++) { float a = i * 6.28318f / n, b = (i + 1) * 6.28318f / n; Vector3 u = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r, v = c + new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f) * r; foreach (var z in new[] { -.11f, .11f }) p.Beam("wood#trim", u + Vector3.forward * z, v + Vector3.forward * z, .07f, .16f, 0f); p.Beam("rope", u * 1f, v * 1f, .06f, .06f, 0f, .9f, 0f); if (i % 3 == 0) p.Beam("wood", c, u, .09f, .11f, 0f); } p.Lump("iron", c, new Vector3(.3f, .3f, .42f), 0f, 0f, 10); foreach (var s in new[] { -.25f, .25f }) p.Beam("wood#trim", c + Vector3.forward * s, c + new Vector3(0f, r + 1.6f, s), .12f, .14f, 0f);
        }

        // Roofs, chimneys and masts that are still above the fog.
        private Pile Drowned()
        {
            var p = new Pile(); for (int k = 0, done = 0; k < 900 && done < 42; k++) { float x = R(-60f, 56f), z = R(3f, 42f), wide = R(2.8f, 5f), deep = R(2.4f, 3.6f), out_ = R(.4f, 2.4f); if (!_rock.Free(x - wide * .6f, x + wide * .6f, -171f, -165f, z - deep * .7f, z + deep * .7f) || z - deep * .5f < _rock.Front(x, -168f, false) || z + deep * .5f > _rock.Front(x, -168f, true)) continue; var tall = R(4f, 6f); House(p, new Vector3(x, -168.3f + out_ - tall, z), R(0f, 360f), wide, deep, tall * .62f, tall, k % 4 == 0, false, 2 + k % 2); done++; }
            for (int k = 0, done = 0; k < 400 && done < 34; k++) { float x = R(-48f, 44f), z = R(3f, 42f); if (!_rock.Free(x - .3f, x + .3f, -171f, -163f, z - .3f, z + .3f)) continue; var a = new Vector3(x, -172f, z); var b = a + new Vector3(R(-.9f, .9f), R(5f, 9f), R(-.9f, .9f)); p.Beam("silver", a, b, .13f, .13f, 0f); p.Beam("silver", Vector3.Lerp(a, b, .86f) + Vector3.left * .7f, Vector3.Lerp(a, b, .86f) + Vector3.right * .7f, .07f, .08f, 0f); if (done % 5 == 0) Lantern(p, b, Vector3.right, true, 1f); done++; }
            for (int k = 0, done = 0; k < 500 && done < 46; k++) { var c = new Vector3(R(-34f, 34f), -168.28f, R(4f, 41f)); if (!_rock.Free(c.x - .5f, c.x + .5f, -168.6f, -167.6f, c.z - .5f, c.z + .5f)) continue; var q = Quaternion.Euler(0f, R(0f, 360f), 0f); foreach (var s in new[] { -1f, 1f }) { p.Pane("letter", c + q * new Vector3(s * .07f, .08f, 0f), q * Quaternion.Euler(0f, 90f, s * 24f), .5f, .17f); p.Pane("letter", c + q * new Vector3(0f, .17f, s * .02f), q * Quaternion.Euler(s * 14f, 0f, 45f), .19f, .19f); } done++; }
            return p;
        }

        // ---- the bottom ----

        /// <summary>Where the ground of the other farm ends. Past it there is only dark.</summary>
        public static float Edge(float x) => Down.z + .5f + .35f * GorgeRock.Noise(x * .4f, 7f) + 3.1f * Mathf.Clamp01((6.4f - Mathf.Abs(x)) / 1.6f);

        private Pile Ground()
        {
            var p = new Pile(); const int nx = 200, nz = 74; Vector3 G(int i, int j) { var x = -60f + 120f * i / (nx - 1f); var near = _rock.Front(x, Down.y, false) - .6f; var edge = Edge(x); if (j > nz - 13) { var t = (j - (nz - 13)) / 12f; return new Vector3(x, Down.y - .02f - 15f * t * t, edge + .5f * Mathf.Sin(t * 5f) + .35f * GorgeRock.Noise(x * .5f, t * 6f) - 2.4f * t); } var z = Mathf.Lerp(near, edge, j / (nz - 13f)); return new Vector3(x, Down.y + GorgeRock.Hill(x, Mathf.Min(0f, z - Down.z)) - .01f, z); }
            p.Grid("soil", nx, nz, (i, j) => { var q = G(i, j); var n = Vector3.Cross(G(i, Mathf.Min(nz - 1, j + 1)) - G(i, Mathf.Max(0, j - 1)), G(Mathf.Min(nx - 1, i + 1), j) - G(Mathf.Max(0, i - 1), j)).normalized; if (j <= nz - 13 && n.y < 0f || j > nz - 13 && n.z < 0f) n = -n; var worn = GorgeRock.Worn(q.x, q.z - Down.z); return (q, n, .95f, .5f - .12f * worn, Mathf.Clamp01(.8f * (1f - worn))); });
            // the rope: it comes out of the dark above and is tied to a stake, where somebody has worn the ground bare
            var stake = GorgeRock.V(_place.Spot("theRope").At) + new Vector3(0f, 0f, .35f); p.Beam("wood#trim", stake + Vector3.down * .4f, stake + Vector3.up * 1.15f, .2f, .2f, .2f); p.Beam("wood#trim", stake + new Vector3(-.3f, .85f, 0f), stake + new Vector3(.3f, .85f, 0f), .1f, .1f, 0f); for (var k = 0; k < 5; k++) p.Tube("rope", Enumerable.Range(0, 13).Select(i => stake + Vector3.up * (.62f + k * .05f) + Around(i * .5236f, .14f)).ToArray(), _ => .027f, 5); return p;
        }

        /// <summary>The rope that goes all the way up, and what is left of it once it is cut.</summary>
        public Pile TheRope(bool cut)
        {
            var p = new Pile(); var a = GorgeRock.V(_place.Spot("theRope").At) + new Vector3(0f, .8f, .35f); if (!cut) { p.Rope(a, a + new Vector3(0f, 74f, 0f), 0f, .035f, "rope", 24); return p; } p.Rope(a, a + new Vector3(.1f, -.7f, .3f), 0f, .035f, "rope", 3); for (var k = 0; k < 7; k++) p.Tube("rope", Enumerable.Range(0, 15).Select(i => a + new Vector3(.3f, -.74f + k * .045f, -.5f) + Around(i * .4488f + k, .42f - .03f * k)).ToArray(), _ => .033f, 5); return p;
        }

        // ---- what carries people ----

        private void Lines(Pile p, Car c)
        {
            Vector3 a = GorgeRock.V(c.Stops[0]), b = GorgeRock.V(c.Stops[1]); if (c.Look == "boat") return; var moon = c.Look == "moon"; var over = a + Vector3.up * (moon ? 15f : 9f); foreach (var s in new[] { -1f, 1f }) { var side = Vector3.right * (s * (moon ? 1.35f : .85f)); p.Rope(over + side, a + side, 0f, .02f, "iron", 2); p.Rope(a + side, b + side, 0f, .02f, "iron", 3); } if (!moon) { Wheel(p, over, .8f); for (var i = 0; i < 5; i++) p.Box("iron", over + new Vector3(1.1f, -5f - i * .2f, .3f), Quaternion.identity, new Vector3(.6f, .18f, .36f), 0f); }
        }

        public static Pile Carrier(string look)
        {
            if (look == "cabin") return Cabin(); var p = new Pile(); var no = Quaternion.identity;
            if (look == "lift") { for (var i = 0; i < 7; i++) p.Box("stage", new Vector3(-.78f + i * .26f, -.03f, 0f), no, new Vector3(.24f, .06f, 1.5f), 0f); foreach (var x in new[] { -.85f, .85f }) { foreach (var z in new[] { -.7f, .7f }) p.Beam("iron", new Vector3(x, -.1f, z), new Vector3(x, 2.3f, z), .06f, .06f, 0f); p.Beam("iron", new Vector3(x, 1f, -.7f), new Vector3(x, 1f, .7f), .04f, .04f, 0f); p.Beam("iron", new Vector3(x, 2.3f, -.7f), new Vector3(x, 2.3f, .7f), .07f, .07f, 0f); } p.Beam("iron", new Vector3(-.85f, 2.3f, 0f), new Vector3(.85f, 2.3f, 0f), .09f, .09f, 0f); p.Lump("bulb", new Vector3(0f, 2.12f, 0f), Vector3.one * .12f, 0f, 0f, 9); return p; }
            if (look == "moon") { p.Disc("moon", new Vector3(0f, 1.9f, .62f), no, 1.52f, .43f, 1f); p.Disc("moon", new Vector3(0f, 1.9f, .58f), Quaternion.Euler(0f, 180f, 0f), 1.52f, .43f, 1f); for (var i = 0; i < 24; i++) { float a = i * .2618f, b = a + .2618f; p.Beam("wood#trim", new Vector3(Mathf.Cos(a) * 1.55f, 1.9f + Mathf.Sin(a) * 1.55f, .6f), new Vector3(Mathf.Cos(b) * 1.55f, 1.9f + Mathf.Sin(b) * 1.55f, .6f), .1f, .06f, 0f); } for (var i = 0; i < 6; i++) p.Box("stage", new Vector3(-.65f + i * .26f, -.03f, 0f), no, new Vector3(.24f, .06f, 1.1f), 0f); foreach (var x in new[] { -.7f, .7f }) p.Rope(new Vector3(x, 0f, -.5f), new Vector3(x * .8f, 3.2f, .5f), 0f, .02f, "iron", 2); return p; }
            // a boat: planks bent round a keel, its bow along +z
            for (var row = 0; row < 5; row++) foreach (var s in new[] { -1f, 1f }) { var way = new List<Vector3>(); for (var i = 0; i <= 10; i++) { var t = i / 5f - 1f; var w = (.34f + .11f * row) * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t * t * t)); way.Add(new Vector3(s * w, -.22f + row * .15f + .16f * t * t, t * (1.55f + .05f * row))); } for (var i = 0; i < 10; i++) p.Beam("silver", way[i], way[i + 1], .045f, .17f, 0f, .9f, .006f); }
            for (var i = 0; i < 4; i++) p.Box("silver", new Vector3(-.36f + i * .24f, -.05f, 0f), no, new Vector3(.23f, .05f, 2f), 0f); p.Box("silver", new Vector3(0f, .28f, -1f), no, new Vector3(1.1f, .05f, .3f), 0f); p.Beam("silver", new Vector3(0f, .3f, 1.45f), new Vector3(0f, 1.7f, 1.6f), .06f, .06f, 0f); p.Box("iron", new Vector3(0f, 1.62f, 1.42f), no, new Vector3(.2f, .03f, .2f), 0f); p.Lump("bulb", new Vector3(0f, 1.48f, 1.42f), new Vector3(.12f, .2f, .12f), 0f, 0f, 9); return p;
        }

        /// <summary>The part of a lever that moves; its hinge is at zero.</summary>
        public static Pile Handle(bool bell) { var p = new Pile(); if (bell) { p.Tube("brass", new[] { Vector3.zero, Vector3.down * .1f, Vector3.down * .3f, Vector3.down * .52f, Vector3.down * .6f }, t => .06f + .24f * t * t + .06f * t, 14, 0f, 0f); p.Rope(Vector3.down * .5f, Vector3.down * 1.2f, 0f, .015f, "rope", 3); return p; } p.Beam("iron", Vector3.zero, Vector3.up * 1.05f, .06f, .06f, 0f); p.Lump("red", Vector3.up * 1.1f, Vector3.one * .16f, 0f, 0f, 10); return p; }
    }
}
