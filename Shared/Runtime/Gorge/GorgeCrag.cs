using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>A place for fingers on a rock. X is to the right for whoever faces the rock, Y is up from its foot.</summary>
    public sealed class Hold
    {
        public const string Firm = "firm", Edge = "edge", Crack = "crack", Loose = "loose", Wet = "wet";
        public float X, Y; public string Kind = Firm;
    }

    /// <summary>Something that is climbed by the hands: rock, a trunk, a drainpipe, a scaffold. Yaw is where whoever hangs on it looks.</summary>
    public sealed class Crag
    {
        public string Id, Level, Look = "rock", Shift, Gate; public P3 Foot; public float Yaw, Wide, Tall; public Hold[] Holds; public int Variant;

        public P3 On(float x, float y, float off) { var a = Yaw * MathF.PI / 180f; float s = MathF.Sin(a), c = MathF.Cos(a); return new P3(Foot.x + x * c - off * s, Foot.y + y, Foot.z - x * s - off * c); }
        /// <summary>Where a rope hangs once somebody reached the top and tied one: past the holds, from the floor above to the foot.</summary>
        internal P3 Tied(bool top) => On(Wide * .5f + .1f, top ? Tall : 0f, top ? -.25f : .5f);
        public const string Rope = ".rope", Ties = "gate.tied.";
        /// <summary>Beside and above the foot, and how far in front of the rock.</summary>
        public (float x, float y, float off) Of(P3 at) { var a = Yaw * MathF.PI / 180f; float s = MathF.Sin(a), c = MathF.Cos(a), dx = at.x - Foot.x, dz = at.z - Foot.z; return (dx * c - dz * s, at.y - Foot.y, -(dx * s + dz * c)); }

        /// <summary>
        /// Holds out of a number, always with a way from the foot to the top that needs no leap and nothing loose. Every few metres there is an edge to rest on.
        /// What crumbles is only ever a shortcut.
        /// </summary>
        public static Hold[] Seeded(int seed, float wide, float tall)
        {
            var r = new Random(seed); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); var side = wide * .5f - .25f; var holds = new List<Hold>(); float x = R(-side, side) * .4f, y = R(1.1f, 1.35f), rested = 0f;
            holds.Add(new Hold { X = x, Y = y }); while (y < tall - .05f)
            {
                var up = R(.38f, .68f); if (y + up > tall - .3f) up = tall - y; var most = MathF.Sqrt(MathF.Max(0f, .82f * .82f - up * up)); if (up > .8f) { up *= .5f; most = .6f; } x = Math.Clamp(x + R(-most, most), -side, side); y += up; rested += up;
                var top = y > tall - .05f; var kind = top || rested > R(2.6f, 3.8f) ? Hold.Edge : r.NextDouble() < .16 ? Hold.Crack : r.NextDouble() < .08 ? Hold.Wet : Hold.Firm; if (kind == Hold.Edge) rested = 0f; holds.Add(new Hold { X = x, Y = top ? tall : y, Kind = kind });
            }
            for (var i = (int)(tall * wide * .35f); i > 0 && holds.Count < GorgeCrag.Most; i--)
            {
                float hx = R(-side, side), hy = R(1f, tall - .4f); bool near = false, joins = false; foreach (var h in holds) { var d = (h.X - hx) * (h.X - hx) + (h.Y - hy) * (h.Y - hy); near |= d < .3f * .3f; joins |= d < .8f * .8f && h.Kind != Hold.Loose; } if (near || !joins) continue;
                holds.Add(new Hold { X = hx, Y = hy, Kind = r.NextDouble() < .4 ? Hold.Loose : r.NextDouble() < .3 ? Hold.Crack : Hold.Firm });
            }
            return holds.ToArray();
        }
    }

    /// <summary>
    /// Two hands on a rock. One holds, the other looks for the next place, and the legs push the body to where both can reach. Whoever moves the hands
    /// themselves closes one, aims with the other and closes it; with a direction alone the hands find their own way, by the same rules and at the same price.
    /// gr and gl are the holds in the right and the left hand, from one, zero for an open hand. seek is the hold a hand is on its way to, below zero for the left one.
    /// </summary>
    public static class GorgeCrag
    {
        public const int Most = 60; // holds of one rock: what crumbled is remembered in the bits of a number
        public const float Span = .95f, Chest = .85f, Off = .32f, Grasp = .24f, Reach = 1f; // from the chest to a hand; the chest above the feet; the body before the rock; how near a hand must be to a hold; between two holds, without a leap
        public const float Crumbles = 1.5f, Slips = 2.6f, Rubs = .5f; // seconds until loose stone goes and until fingers slide off wet stone; metres of rubbing that dry it
        private const float Straight = .62f, Deep = .93f, Locked = .1f, Hand = 3.4f, Rise = 1.15f, Sink = 1.7f, Aside = 1.2f, Needs = 10f, Flung = 8f, Grace = .5f;

        private static bool Has(Body b, int i) => (b.gone & 1L << i) == 0;
        /// <summary>What a hold is by now for these hands: a wet one that was rubbed is as good as any.</summary>
        public static string Kind(Body b, Crag c, int i) => c.Holds[i].Kind == Hold.Wet && (b.dry & 1L << i) != 0 ? Hold.Firm : c.Holds[i].Kind;
        private static float Far(Hold a, Hold b) => MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
        private static float Far(float ax, float ay, Hold b) => MathF.Sqrt((ax - b.X) * (ax - b.X) + (ay - b.Y) * (ay - b.Y));
        private static int Nearest(Crag c, Body b, float x, float y, float within) { var best = -1; for (var i = 0; i < c.Holds.Length; i++) { var d = Far(x, y, c.Holds[i]); if (d <= within && Has(b, i)) { within = d; best = i; } } return best; }

        /// <summary>The rock that somebody on a floor could take hold of.</summary>
        public static Crag Before(GorgeGround ground, Body b)
        {
            if (b.mode != Mode.Walk) return null; foreach (var c in ground.Place.Crags) { if (P3.Flat(c.Foot, b.At) > c.Wide * .5f + 2f || !ground.There(c.Shift, c.Variant)) continue; var (x, y, off) = c.Of(b.At); if (off < -.3f || off > 1.25f || MathF.Abs(x) > c.Wide * .5f + .3f || y < -.6f || y > c.Tall - .5f) continue; if (Nearest(c, b, x, y + Chest, 1.15f) >= 0) return c; }
            return null;
        }

        public static bool Take(GorgeGround ground, Body b)
        {
            var c = Before(ground, b); if (c == null || b.breath < Needs) return false; b.gone = b.dry = 0; var (x, y, _) = c.Of(b.At); var right = Nearest(c, b, x + .2f, y + Chest + .4f, 1.3f); var left = Nearest(c, b, x - .2f, y + Chest + .4f, 1.3f); if (right < 0 || Far(x, y + Chest, c.Holds[right]) > 1.15f) right = Nearest(c, b, x, y + Chest, 1.15f); if (left < 0 || Far(c.Holds[left], c.Holds[right]) > Reach) left = right;
            On(b, c, b.At, right, left); return true;
        }

        private static void On(Body b, Crag c, P3 back, int right, int left)
        {
            var (x, y, _) = c.Of(b.At); GorgeAir.Rest(b); b.mode = Mode.Crag; b.on = c.Id; b.leap = back; b.gr = right + 1; b.gl = left + 1; b.seek = 0; b.slid = b.along = b.top = 0f; b.yaw = c.Yaw; x = Math.Clamp(x, -c.Wide * .5f, c.Wide * .5f); b.At = c.On(x, y, Off); Mirror(c, b, x, y + Chest);
        }

        // Where the hands are, seen from the chest. A held one is where its hold is.
        private static void Mirror(Crag c, Body b, float x, float y) { if (b.gr > 0) { b.hx = (c.Holds[b.gr - 1].X - x) / Span; b.hy = (c.Holds[b.gr - 1].Y - y) / Span; } if (b.gl > 0) { b.lx = (c.Holds[b.gl - 1].X - x) / Span; b.ly = (c.Holds[b.gl - 1].Y - y) / Span; } b.loosed = b.gr == 0; b.left = b.gl > 0; }

        /// <summary>One step on a rock. Returns the metres won.</summary>
        internal static float Step(GorgeGround ground, Body b, GorgeInput input, float load, float seconds)
        {
            var c = ground.Place.Crag(b.on); if (c == null || !ground.There(c.Shift, c.Variant)) { Fall(b, 0f, 0f, 0f); return 0f; } var was = b.y; var (x, y, _) = c.Of(b.At); y += Chest; var a = c.Yaw * MathF.PI / 180f; float s = MathF.Sin(a), k = MathF.Cos(a); var side = input.own ? 0f : input.mx * k - input.mz * s; var up = input.own ? 0f : input.up;

            if (input.jump) { float dx = side, dy = up; if (input.own && b.gr == 0) (dx, dy) = (input.hx, input.hy); else if (input.own && b.gl == 0) (dx, dy) = (input.lx, input.ly); Leap(b, s, k, dx, dy); return 0f; }
            if (input.own) { b.seek = 0; Own(c, b, true, !input.loosed, input.hx, input.hy, x, y, seconds); Own(c, b, false, input.left, input.lx, input.ly, x, y, seconds); }
            else { if (b.seek == 0 && !Point(c, b, input.hold - 1)) Choose(c, b, side, up, x, y); if (b.seek != 0) { var right = b.seek > 0; var i = Math.Abs(b.seek) - 1; if (!Has(b, i)) b.seek = 0; else if (Go(b, right, c.Holds[i].X, c.Holds[i].Y, x, y, seconds) < .03f) { Close(b, right, i); b.seek = 0; } } }
            if (b.gr == 0 && b.gl == 0) { b.top += seconds; if (b.top > Grace || b.breath <= 0f) { Fall(b, 0f, 0f, 0f); return 0f; } } else b.top = 0f;

            Tire(c, b, true, ref b.slid, seconds); Tire(c, b, false, ref b.along, seconds); if (b.breath <= 0f) { Fall(b, 0f, 0f, 0f); return 0f; }
            var (wx, wy) = Wish(c, b, x, y); var slow = 1f / (1f + load / 40f); x += Math.Clamp(wx - x, -Aside * slow * seconds, Aside * slow * seconds); y += Math.Clamp(wy - y, -Sink * seconds, Rise * slow * seconds); y = MathF.Max(y, Chest); var won = MathF.Max(0f, c.Foot.y + y - Chest - was); Breath(c, b, x, y, won, load, seconds);
            b.yaw = c.Yaw; b.At = c.On(x, y - Chest, Off); Mirror(c, b, x, y);

            if (b.gr > 0 && b.gl > 0 && c.Holds[b.gr - 1].Y > c.Tall - .06f && c.Holds[b.gl - 1].Y > c.Tall - .06f && b.seek == 0 && (input.own || up > .3f) && GorgeLedge.Top(ground, b, c.On(x, c.Tall, Off))) { Open(b); return won; }
            if (up < -.3f && b.seek == 0 && y - Chest < .9f) { var at = c.On(x, y - Chest, Off + .15f); if (ground.Stand(at.x, at.y, at.z, out var h) && at.y - h < .45f) { Open(b); GorgeAir.Rest(b); b.At = new P3(at.x, h, at.z); } }
            return won;
        }

        private static void Open(Body b) { b.gr = b.gl = b.seek = 0; b.slid = b.along = 0f; b.hx = b.hy = b.lx = b.ly = 0f; b.loosed = b.left = false; }
        private static void Close(Body b, bool right, int i) { if (right) { b.gr = i + 1; b.slid = 0f; } else { b.gl = i + 1; b.along = 0f; } }

        // Moves an open hand towards a point, and says how far it still is.
        private static float Go(Body b, bool right, float tx, float ty, float x, float y, float seconds)
        {
            if (right) b.gr = 0; else b.gl = 0; float hx = x + (right ? b.hx : b.lx) * Span, hy = y + (right ? b.hy : b.ly) * Span, dx = tx - hx, dy = ty - hy; var far = MathF.Sqrt(dx * dx + dy * dy); var part = far < 1e-4f ? 1f : MathF.Min(1f, Hand * seconds / far); hx += dx * part; hy += dy * part;
            float ox = (hx - x) / Span, oy = (hy - y) / Span; var l = MathF.Sqrt(ox * ox + oy * oy); if (l > 1f) { ox /= l; oy /= l; } if (right) { b.hx = ox; b.hy = oy; } else { b.lx = ox; b.ly = oy; } return Far(x + ox * Span, y + oy * Span, new Hold { X = tx, Y = ty });
        }

        // A closed hand that holds something keeps it. One that closes takes what is under it.
        private static void Own(Crag c, Body b, bool right, bool closed, float ax, float ay, float x, float y, float seconds)
        {
            var held = right ? b.gr : b.gl; if (closed && held > 0) return; float wx = right ? b.hx : b.lx, wy = right ? b.hy : b.ly; Go(b, right, x + ax * Span, y + ay * Span, x, y, seconds); if (!closed) { Rub(c, b, x + (right ? b.hx : b.lx) * Span, y + (right ? b.hy : b.ly) * Span, right ? b.hx - wx : b.lx - wx, right ? b.hy - wy : b.ly - wy); return; } var i = Nearest(c, b, x + (right ? b.hx : b.lx) * Span, y + (right ? b.hy : b.ly) * Span, Grasp); if (i >= 0) Close(b, right, i);
        }

        // An open hand that moves over a wet hold dries it.
        private static void Rub(Crag c, Body b, float x, float y, float dx, float dy)
        {
            var i = Nearest(c, b, x, y, Grasp); if (i < 0 || Kind(b, c, i) != Hold.Wet) { if (b.gr > 0 || b.gl > 0) b.wipe = MathF.Max(0f, b.wipe - .01f); return; } b.wipe += MathF.Sqrt(dx * dx + dy * dy) * Span; if (b.wipe < Rubs) return; b.wipe = 0f; b.dry |= 1L << i;
        }

        // Loose stone shakes and goes, wet stone lets the fingers slide out.
        private static void Tire(Crag c, Body b, bool right, ref float since, float seconds)
        {
            var held = right ? b.gr : b.gl; if (held == 0) return; var kind = Kind(b, c, held - 1); if (kind != Hold.Loose && kind != Hold.Wet) { since = 0f; return; } since += seconds; if (since < (kind == Hold.Loose ? Crumbles : Slips)) return;
            since = 0f; if (kind == Hold.Loose) b.gone |= 1L << held - 1; if (right) b.gr = 0; else b.gl = 0;
        }

        // The chest hangs under the hands with straight arms, and goes only as high as the free hand needs it.
        private static (float x, float y) Wish(Crag c, Body b, float x, float y)
        {
            if (b.gr == 0 && b.gl == 0) return (x, y - .1f); if (b.gr > 0 && b.gl > 0) { Hold p = c.Holds[b.gr - 1], q = c.Holds[b.gl - 1]; return ((p.X + q.X) * .5f, MathF.Max(MathF.Min(p.Y, q.Y) - Straight, MathF.Max(p.Y, q.Y) - Deep)); }
            var h = c.Holds[(b.gr > 0 ? b.gr : b.gl) - 1]; float tx, ty; if (b.seek != 0) { var t = c.Holds[Math.Abs(b.seek) - 1]; tx = t.X; ty = t.Y; } else { tx = x + (b.gr > 0 ? b.lx : b.hx) * Span; ty = y + (b.gr > 0 ? b.ly : b.hy) * Span; }
            return (h.X + Math.Clamp((tx - h.X) * .5f, -.45f, .45f), Math.Clamp(Math.Clamp(h.Y - Straight, ty - .8f, ty + .35f), h.Y - Deep, h.Y + Locked));
        }

        // Straight arms cost half of what bent ones do. An edge under both hands gives breath back.
        private static void Breath(Crag c, Body b, float x, float y, float won, float load, float seconds)
        {
            var hands = 0; var cost = 0f; var rest = true; for (var k = 0; k < 2; k++) { var g = k == 0 ? b.gr : b.gl; if (g == 0) { rest = false; continue; } hands++; var h = c.Holds[g - 1]; var kind = Kind(b, c, g - 1); if (kind != Hold.Edge) rest = false; var bent = Math.Clamp(1f - (Far(x, y, h) - .25f) / .4f, 0f, 1f); cost += (kind == Hold.Crack ? 2.6f : kind == Hold.Wet ? 2f : kind == Hold.Edge ? .8f : 1.3f) * (1f + bent); }
            if (rest && b.seek == 0) { b.breath = MathF.Min(GorgeWalk.MostBreath(b), b.breath + 6f * seconds); return; } cost = hands == 0 ? 3f : hands == 1 ? cost * 1.5f : cost * .5f; b.breath = MathF.Max(0f, b.breath - (cost * seconds + 4.2f * won) * (1f + load / 24f));
        }

        // The hand that is further behind moves, over the shortest way to the furthest hold in that direction.
        private static void Choose(Crag c, Body b, float side, float up, float x, float y)
        {
            if (b.gr == 0 && b.gl == 0) { var i = Nearest(c, b, x, y + .3f, Span); if (i >= 0) b.seek = i + 1; return; }
            var one = (b.gr > 0 ? b.gr : b.gl) - 1; var l = MathF.Sqrt(side * side + up * up); if (l < .3f) { if (b.gr == 0 || b.gl == 0) Join(c, b, one, x, y); return; } side /= l; up /= l;
            var n = c.Holds.Length; var from = new float[n]; Spread(c, b, one, from); var goal = -1; var best = float.MinValue; for (var i = 0; i < n; i++) if (from[i] < float.MaxValue && c.Holds[i].X * side + c.Holds[i].Y * up is var v && v > best) { best = v; goal = i; }
            var left = new float[n]; Spread(c, b, goal, left); int r = b.gr - 1, q = b.gl - 1; var stay = r < 0 ? q : q < 0 ? r : left[r] <= left[q] ? r : q; var moves = r < 0 || q >= 0 && stay == q && r != q || r == q && c.Holds[r].X > x; // both on one hold: the outer arm goes first
            if (r == q && r >= 0) moves = side > .2f || side > -.2f && Turn(c, left, r).x >= c.Holds[r].X; var next = left[stay] <= 0f ? stay : Turn(c, left, stay).i; if (next < 0 || (moves ? r : q) == next) return; b.seek = moves ? next + 1 : -next - 1;
        }

        // Somebody pointed at a hold: the hand goes that is nearer to it, if the other one can stay where it is.
        private static bool Point(Crag c, Body b, int to)
        {
            if (to < 0 || to >= c.Holds.Length || !Has(b, to) || b.gr == to + 1 || b.gl == to + 1) return false; int r = b.gr - 1, q = b.gl - 1; bool rights = q >= 0 && Far(c.Holds[q], c.Holds[to]) <= Reach, lefts = r >= 0 && Far(c.Holds[r], c.Holds[to]) <= Reach; if (!rights && !lefts) return false;
            var right = rights && (!lefts || r == q ? !lefts || c.Holds[to].X >= c.Holds[r].X : Far(c.Holds[r], c.Holds[to]) <= Far(c.Holds[q], c.Holds[to])); b.seek = right ? to + 1 : -to - 1; return true;
        }

        private static (int i, float x) Turn(Crag c, float[] left, int at) { var best = -1; var least = float.MaxValue; for (var i = 0; i < c.Holds.Length; i++) { if (i == at || left[i] == float.MaxValue) continue; var d = Far(c.Holds[at], c.Holds[i]); if (d > Reach) continue; var v = left[i] + Price(c.Holds[at], d); if (v < least) { least = v; best = i; } } return (best, best < 0 ? 0f : c.Holds[best].X); }
        private static void Join(Crag c, Body b, int one, float x, float y) { var h = c.Holds[one]; var right = b.gr == 0; var best = one; var near = float.MaxValue; for (var i = 0; i < c.Holds.Length; i++) { if (!Has(b, i) || c.Holds[i].Kind == Hold.Loose || Far(h, c.Holds[i]) > Reach * .8f) continue; var d = Far(h.X + (right ? .4f : -.4f), h.Y, c.Holds[i]); if (d < near) { near = d; best = i; } } b.seek = right ? best + 1 : -best - 1; }
        private static float Price(Hold to, float far) => far + .35f + (to.Kind == Hold.Loose ? 6f : to.Kind == Hold.Wet ? .5f : to.Kind == Hold.Crack ? .25f : 0f);

        // How far every hold is from one of them, hand after hand.
        private static void Spread(Crag c, Body b, int from, float[] far)
        {
            var n = far.Length; var done = new bool[n]; for (var i = 0; i < n; i++) far[i] = float.MaxValue; far[from] = 0f;
            while (true) { var at = -1; var least = float.MaxValue; for (var i = 0; i < n; i++) if (!done[i] && far[i] < least) { least = far[i]; at = i; } if (at < 0) return; done[at] = true; for (var i = 0; i < n; i++) { if (done[i] || !Has(b, i)) continue; var d = Far(c.Holds[at], c.Holds[i]); if (d <= Reach && least + Price(c.Holds[at], d) < far[i]) far[i] = least + Price(c.Holds[at], d); } }
        }

        // With a direction a throw for a hold out of reach, without one a push away from the rock.
        private static void Leap(Body b, float s, float k, float dx, float dy)
        {
            var l = MathF.Sqrt(dx * dx + dy * dy); if (l < .3f || b.breath < Flung) { Fall(b, -s * 1.4f, -k * 1.4f, 1f); return; } dx /= l; dy /= l; b.breath -= Flung; Fall(b, dx * k * 3.2f, -dx * s * 3.2f, 2.3f + 3.8f * MathF.Max(0f, dy)); b.lreach = 1f;
        }
        private static void Fall(Body b, float vx, float vz, float rise) { Open(b); GorgeAir.Rest(b); b.mode = Mode.Air; b.top = b.y; b.vx = vx; b.vz = vz; b.rise = rise; }

        /// <summary>Whoever threw themselves at a hold takes the highest one that a hand meets.</summary>
        internal static bool Catch(GorgeGround ground, Body b)
        {
            if (b.lreach != 1f || b.open || b.rise > .5f || b.rise < -7f || b.breath <= 4f) return false; foreach (var c in ground.Place.Crags)
            {
                if (P3.Flat(c.Foot, b.At) > c.Wide * .5f + 2f || !ground.There(c.Shift, c.Variant)) continue; var (x, y, off) = c.Of(b.At); if (off < -.2f || off > .8f || y < -1f || y > c.Tall) continue; var best = -1; for (var i = 0; i < c.Holds.Length; i++) if (Has(b, i) && c.Holds[i].Y > y + Chest && Far(x, y + Chest, c.Holds[i]) < Span && (best < 0 || c.Holds[i].Y > c.Holds[best].Y)) best = i;
                if (best < 0) continue; b.breath -= 4f; On(b, c, b.leap, best, -1); return true;
            }
            return false;
        }

        /// <summary>The rock right below an edge that somebody hangs from here.</summary>
        internal static bool Beneath(GorgeGround ground, P3 at, float top)
        {
            foreach (var c in ground.Place.Crags) { if (P3.Flat(c.Foot, at) > c.Wide * .5f + 1f || !ground.There(c.Shift, c.Variant)) continue; var (x, _, off) = c.Of(at); if (MathF.Abs(x) < c.Wide * .5f && MathF.Abs(off - Off) < .5f && MathF.Abs(c.Foot.y + c.Tall - top) < .5f) return true; }
            return false;
        }

        /// <summary>Somebody who hangs from the edge above a rock goes on down with the hands. When its topmost hold is too far to the side, way says where: 1 right, -1 left.</summary>
        internal static bool Under(GorgeGround ground, Body b, out float way)
        {
            way = 0f;
            foreach (var c in ground.Place.Crags)
            {
                if (P3.Flat(c.Foot, b.At) > c.Wide * .5f + 1f || !ground.There(c.Shift, c.Variant)) continue; var (x, y, off) = c.Of(b.At); if (MathF.Abs(off - Off) > .5f || MathF.Abs(y + GorgeLedge.Long - c.Tall) > .5f) continue; b.gone = b.dry = 0; var i = Nearest(c, b, x, c.Tall, .8f); if (i < 0) { var top = c.Holds[0]; foreach (var h in c.Holds) if (h.Y > top.Y) top = h; way = top.X > x ? 1f : -1f; continue; }
                On(b, c, b.leap, i, i); return true;
            }
            return false;
        }
    }
}
