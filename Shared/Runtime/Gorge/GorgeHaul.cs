using System;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Hand over hand on a rope or a wall ladder. The closed hand pulls the body past itself while the open one reaches for the next place. Whoever moves the
    /// hands themselves finds a rhythm that is quicker and costs less than haste; with a direction alone the hands take turns by themselves. A rope also hangs:
    /// the weight of the body swings it, and whoever lets go flies on with the swing.
    /// gr and gl are 1 while the right and the left hand are closed, hy and ly their heights over the chest, tr and tl how tired they are. seek is the hand
    /// that pulls when nobody leads them, sx and sz how far the rope hangs out of its line at the body.
    /// </summary>
    public static class GorgeHaul
    {
        public const float Stroke = .62f, Rung = .3f, First = .22f, Hurry = .24f, Most = 2.6f, Fly = 4.6f; // metres of one pull, between two rungs, and up to the lowest; seconds between two grips that are too few for the fingers; metres of swing; metres a second off a rope
        private const float Middle = .30f, Low = -.2f, High = .74f, Hand = 3.4f, Quick = .95f, Quicker = .25f, Feet = 3.2f, Burn = 3f; // hands over the chest in metres; metres a second: an open hand, the pull without and with a rhythm, sliding down a ladder with the feet outside, and a rope through the hands
        private const float Lone = 24f, Pair = 70f, Eased = 3.2f, Gravity = 9.8f, Weight = 2.6f; // seconds until one hand, or both, are tired and until an open one is fresh; the push of a body that leans

        /// <summary>Both hands on the rope, one ready to pull.</summary>
        internal static void Take(Body b)
        {
            b.gr = b.gl = 1; b.seek = 1; b.hx = .06f; b.lx = -.06f; b.hy = (Middle + Stroke * .5f) / GorgeCrag.Span; b.ly = (Middle - Stroke * .5f) / GorgeCrag.Span; b.tr = b.tl = b.sx = b.sz = b.vx = b.vz = b.tact = b.beat = b.last = 0f; b.loosed = false; b.left = true;
        }

        internal static void Let(Body b) { b.gr = b.gl = b.seek = 0; b.hx = b.hy = b.lx = b.ly = b.vx = b.vz = 0f; b.rope = Array.Empty<float>(); b.loosed = b.left = false; }

        /// <summary>One step on a rope or a ladder. Returns the metres won.</summary>
        internal static float Step(GorgeGround ground, Body b, GorgeInput input, float load, bool held, float seconds)
        {
            var c = ground.Place.Climb(b.on); if (c == null) { Let(b); b.mode = Mode.Walk; return 0f; } if (b.gr == 0 && b.gl == 0 && b.seek == 0) Take(b);
            var ladder = c.Kind != "rope"; var before = b.along; if (input.jump && Off(ground, b, c, input)) return 0f; b.beat += seconds;

            if (b.slipping) Slip(b, input, held, seconds); else if (input.own) Own(b, input, ladder, load, held, seconds); else Alone(b, input, ladder, load, held, seconds);
            if (!ladder) Swing(ground, b, c, input, seconds); if (input.own && b.last == 0f && !b.slipping && !input.run) b.along = Math.Clamp(b.along, .02f, c.Tall - .02f); // the first reach for the rope is no way off it
            b.along = Math.Clamp(b.along, 0f, c.Tall);
            if (b.along >= c.Tall || b.along <= 0f) { b.At = b.along <= 0f ? c.Foot : c.Head; Let(b); b.mode = Mode.Walk; b.on = null; return MathF.Max(0f, b.along - before); }
            b.At = Line(c, b.along) + new P3(b.sx, 0f, b.sz); return MathF.Max(0f, b.along - before);
        }

        public static P3 Line(Climb c, float along) => P3.Between(c.Foot, c.Head, Math.Clamp(along / c.Tall, 0f, 1f));

        // The fingers burn on the rope. A friend above stops it after two metres, and an own hand that still has breath at once, for a price.
        private static void Slip(Body b, GorgeInput input, bool held, float seconds)
        {
            b.along -= GorgeWalk.Slide * seconds; b.slid += GorgeWalk.Slide * seconds; if (held && b.slid >= 2f) { b.slipping = false; b.slid = 0f; b.breath = MathF.Max(b.breath, 30f); Take(b); return; }
            if (!input.own) return; var price = 5f + 2f * MathF.Min(6f, b.slid); bool right = !input.loosed && b.tr < 1f, left = input.left && b.tl < 1f; if (b.breath <= price || !right && !left || b.slid < .3f) return;
            b.breath -= price; b.slipping = false; b.slid = 0f; b.gr = right ? 1 : 0; b.gl = left ? 1 : 0; b.tact = 0f; b.beat = 0f; b.loosed = !right; b.left = left;
        }

        // The hands take turns. The body is quickest in the middle of a pull and nearly rests while they change over, and is as fast as ever over a whole one.
        private static void Alone(Body b, GorgeInput input, bool ladder, float load, bool held, float seconds)
        {
            var way = input.up > .1f ? 1 : input.up < -.1f ? -1 : 0; var slides = way < 0 && input.run; b.tr = MathF.Max(0f, b.tr - seconds / Eased); b.tl = MathF.Max(0f, b.tl - seconds / Eased);
            if (b.seek == 0) b.seek = b.gl == 1 && b.gr == 0 ? -1 : 1; var h = (b.seek > 0 ? b.hy : b.ly) * GorgeCrag.Span; var part = Math.Clamp((h - Middle) / (Stroke * .5f), -1f, 1f);
            var speed = slides ? ladder ? Feet : Burn : (way > 0 ? ladder ? GorgeWalk.LadderUp : GorgeWalk.RopeUp : way < 0 ? ladder ? GorgeWalk.LadderDown : GorgeWalk.RopeDown : 0f) * (.7f + .47f * MathF.Cos(part * MathF.PI * .5f)) / .976f;
            var cost = (way > 0 ? ladder ? 4.2f : 5f : way < 0 ? slides && !ladder ? 5f : 1.2f : ladder ? -3f : 1.5f) * (way > 0 ? 1f + load / 24f : 1f) * (held ? .5f : 1f) * (b.knots && way > 0 ? .75f : 1f); b.breath = Math.Clamp(b.breath - cost * seconds, 0f, GorgeWalk.MostBreath(b));
            if (b.breath <= 0f && (way >= 0 || slides && !ladder)) { if (!ladder) Lose(b); return; } b.along += way * speed * seconds;

            if (way == 0) { b.gr = b.gl = 1; b.loosed = false; b.left = true; return; } if (slides) { b.gr = b.gl = 1; b.hy = b.ly = Middle / GorgeCrag.Span; return; }
            h -= way * speed * seconds; if ((h - Middle) * way <= -Stroke * .5f) { h = Middle + way * Stroke * .5f; b.seek = -b.seek; b.beat = 0f; } var other = (Middle * 2f - h) / GorgeCrag.Span; h /= GorgeCrag.Span;
            if (b.seek > 0) { b.hy = h; b.ly = other; } else { b.ly = h; b.hy = other; } b.gr = b.seek > 0 ? 1 : 0; b.gl = 1 - b.gr; b.loosed = b.gr == 0; b.left = b.gl == 1;
        }

        // Every hand goes where its owner leads it. A closed one stays on the rope, so the body goes instead.
        private static void Own(Body b, GorgeInput input, bool ladder, float load, bool held, float seconds)
        {
            b.seek = 0; var right = Close(b, true, !input.loosed, input.hy, ladder, seconds); var left = Close(b, false, input.left, input.ly, ladder, seconds); b.loosed = !right; b.left = left;
            if (!right && !left) { if (ladder) { b.breath = MathF.Min(GorgeWalk.MostBreath(b), b.breath + 2f * seconds); if (input.run) b.along -= Feet * seconds; } else Lose(b); return; } // on a ladder the feet stand

            float want = 0f, room = float.MaxValue, deep = float.MaxValue; void Ask(float at, float aim) { want += (at - Math.Clamp(aim * GorgeCrag.Span, Low, High)) / (right && left ? 2f : 1f); room = MathF.Min(room, at - Low); deep = MathF.Min(deep, High - at); }
            if (right) Ask(b.hy * GorgeCrag.Span, input.hy); if (left) Ask(b.ly * GorgeCrag.Span, input.ly);
            var up = (ladder ? GorgeWalk.LadderUp / GorgeWalk.RopeUp : 1f) * (Quick + Quicker * b.tact) / (1f + load / 60f) * seconds; var down = (ladder ? GorgeWalk.LadderDown : GorgeWalk.RopeDown) * 1.45f * seconds; var move = Math.Clamp(want, -MathF.Min(down, MathF.Max(0f, deep)), MathF.Min(up, MathF.Max(0f, room)));
            if (b.breath <= 0f && move > 0f) move = 0f; b.along += move; if (right) b.hy -= move / GorgeCrag.Span; if (left) b.ly -= move / GorgeCrag.Span;

            var won = MathF.Max(0f, move); var cost = won * (ladder ? 3.4f : 5.9f) * (1f + load / 24f) * (b.knots ? .75f : 1f) * (1f - .2f * b.tact) + (ladder ? right && left ? -3f : .4f : right && left ? 1f : 1.9f) * seconds; b.breath = Math.Clamp(b.breath - cost * (cost > 0f && held ? .5f : 1f), 0f, GorgeWalk.MostBreath(b));
            if (!ladder) { b.tr = Tire(b.tr, right, left, load, seconds); b.tl = Tire(b.tl, left, right, load, seconds); if (b.breath <= 0f) Lose(b); }
        }

        // An open hand moves. One that closes too soon after the other finds nothing, and one that is worn out opens.
        private static bool Close(Body b, bool right, bool closed, float aim, bool ladder, float seconds)
        {
            var was = (right ? b.gr : b.gl) == 1; var tired = right ? b.tr : b.tl; if (was && closed && tired < 1f) return true; if (was) { if (right) b.gr = 0; else b.gl = 0; }
            var h = (right ? b.hy : b.ly) * GorgeCrag.Span; h += Math.Clamp(Math.Clamp(aim * GorgeCrag.Span, Low, High) - h, -Hand * seconds, Hand * seconds);
            var takes = closed && !was && tired < .55f && (b.beat >= Hurry || (right ? b.gl : b.gr) == 0 && b.beat >= Hurry * .5f);
            if (takes)
            {
                if (ladder) { var at = b.along + GorgeCrag.Chest + h; h += First + MathF.Round((at - First) / Rung) * Rung - at; }
                var even = b.last > 0f && b.beat < 1.3f && b.beat > b.last * .72f && b.beat < b.last * 1.4f; b.tact = even ? MathF.Min(1f, b.tact + .25f) : b.tact * .5f; b.last = b.beat; b.beat = 0f; if (right) b.gr = 1; else b.gl = 1;
            }
            if (right) b.hy = h / GorgeCrag.Span; else b.ly = h / GorgeCrag.Span; return takes;
        }

        private static float Tire(float tired, bool closed, bool other, float load, float seconds) => Math.Clamp(tired + (closed ? (1f + load / 40f) / (other ? Pair : Lone) : -1f / Eased) * seconds, 0f, 1f);
        private static void Lose(Body b) { b.slipping = true; b.slid = 0f; b.gr = b.gl = 0; b.seek = 1; b.tact = 0f; b.loosed = true; b.left = false; }

        /// <summary>How far a rope lets somebody swing out where they hang. At both ends it does not.</summary>
        public static float Wide(Climb c, float along) => MathF.Max(0f, MathF.Min(Most, MathF.Min((c.Tall - along) * .5f, along * 1.1f)));

        // A pendulum as long as the rope above. Whoever leans with it goes further every time, and whoever does nothing comes to rest.
        private static void Swing(GorgeGround ground, Body b, Climb c, GorgeInput input, float seconds)
        {
            var wish = MathF.Sqrt(input.mx * input.mx + input.mz * input.mz); var leans = wish > .1f && b.gr + b.gl > 0; if (!leans && b.sx == 0f && b.sz == 0f && b.vx == 0f && b.vz == 0f) return;
            var pull = Gravity / MathF.Max(1f, c.Tall - b.along); var drag = leans ? .12f : .55f; float ax = -pull * b.sx - drag * b.vx, az = -pull * b.sz - drag * b.vz; if (leans) { var k = Weight * MathF.Min(1f, wish) / wish; ax += input.mx * k; az += input.mz * k; }
            b.vx += ax * seconds; b.vz += az * seconds; float x = b.sx + b.vx * seconds, z = b.sz + b.vz * seconds; var far = MathF.Sqrt(x * x + z * z); var most = Wide(c, b.along); if (far > most) { var k = far > 0f ? most / far : 0f; float nx = far > 0f ? x / far : 0f, nz = far > 0f ? z / far : 0f; x *= k; z *= k; var o = b.vx * nx + b.vz * nz; if (o > 0f) { b.vx -= nx * o; b.vz -= nz * o; } }
            if (!Open(ground, c, b.along, x, z)) { b.vx *= -.3f; b.vz *= -.3f; for (var i = 0; i < 8 && !Open(ground, c, b.along, b.sx, b.sz); i++) { b.sx *= .7f; b.sz *= .7f; if (i == 7) b.sx = b.sz = 0f; } return; }
            b.sx = x; b.sz = z; if (!leans && b.sx * b.sx + b.sz * b.sz < 1e-4f && b.vx * b.vx + b.vz * b.vz < 1e-3f) b.sx = b.sz = b.vx = b.vz = 0f;
        }

        // Air from the feet to the head, without a wall on the way out from the line of the rope.
        private static bool Open(GorgeGround ground, Climb c, float along, float sx, float sz)
        {
            if (sx == 0f && sz == 0f) return true; var at = Line(c, along); var free = ground.Air(at.x, at.y, at.z);
            for (var part = .34f; part < 1.01f; part += .33f)
            {
                float x = at.x + sx * part, z = at.z + sz * part; if (free && !ground.Air(x, at.y, z)) return false; if (ground.Into(x, at.y + .1f, z) != null || ground.Into(x, at.y + .9f, z) != null || ground.Into(x, at.y + 1.6f, z) != null || ground.Wall(at.x, at.y, at.z, x, z, out _) != null) return false;
                if (ground.Under(x, at.y + 1.7f, z, out var h) is { } floor && h > at.y - .05f && !(ground.Under(at.x, at.y + 1.7f, at.z, out _) == floor)) return false;
            }
            return true;
        }

        // Off the rope with whatever speed it has, and a push of the legs where one wants to go.
        private static bool Off(GorgeGround ground, Body b, Climb c, GorgeInput input)
        {
            if (b.slipping) return false; var l = MathF.Sqrt(input.mx * input.mx + input.mz * input.mz); float vx = b.vx, vz = b.vz; var strong = b.breath >= GorgeAir.Cost; float px = input.mx, pz = input.mz; if (c.Kind != "rope") { float fx = c.Head.x - c.Foot.x, fz = c.Head.z - c.Foot.z, f = MathF.Sqrt(fx * fx + fz * fz); if (f > .01f && l > .1f && px * fx + pz * fz > -.3f * l * f) { px = -fx / f * l; pz = -fz / f * l; } } // from a ladder only away from the wall
            if (strong && l > .1f) { vx += px / l * 2.2f; vz += pz / l * 2.2f; } var v = MathF.Sqrt(vx * vx + vz * vz); if (v > Fly) { vx *= Fly / v; vz *= Fly / v; }
            var back = b.leap; Let(b); GorgeAir.Rest(b); b.mode = Mode.Air; b.leap = back; b.top = b.y; b.vx = vx; b.vz = vz; b.rise = strong && l > .1f ? 2.6f : 0f; if (b.rise > 0f) b.breath -= GorgeAir.Cost; return true;
        }
    }
}
