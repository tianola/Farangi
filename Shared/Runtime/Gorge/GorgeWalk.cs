using System;

namespace StorybookFarm.Gorge
{
    /// <summary>Moves a body: on foot, on ropes and ladders. Feet never leave a deck by accident; only an empty breath lets go of a rope.</summary>
    public static class GorgeWalk
    {
        public const float Pace = 1.9f, Run = 3.6f, RopeUp = .85f, RopeDown = 1.5f, LadderUp = 1.25f, LadderDown = 1.7f, Slide = 4f;
        public const float Skid = 2.4f; // from this speed on, whoever stops or turns back drags the feet
        public const float Push = 9f, Brake = 12f, Plant = 26f; // metres per second, every second
        public const float Slopes = .36f, Loose = .7f, Fastest = 6f; // metres down for a metre along: from here on a run gathers speed, and from here on the feet slide
        public const float FullBreath = 100f, Reach = 1.3f;
        private static readonly float[] Aside = { 0f, 15f, -15f, 30f, -30f, 45f, -45f, 60f, -60f, 75f, -75f };

        /// <summary>The most breath a body can hold. What the town took comes back with rest.</summary>
        public static float MostBreath(Body b) => FullBreath * (1f - .5f * b.loss[Sense.Breath]) * (1f - GorgeToll.Short * GorgeToll.Press(b));

        /// <summary>Returns the metres won upwards by own strength.</summary>
        public static float Step(GorgeGround ground, Body body, GorgeInput input, float load, bool held, float seconds) => Step(ground, body, input, load, held, seconds, out _);
        public static float Step(GorgeGround ground, Body body, GorgeInput input, float load, bool held, float seconds, out float hit)
        {
            hit = 0f; if (body.mode == Mode.Air) return GorgeAir.Step(ground, body, input, load, seconds, out hit); if (body.mode == Mode.Hang) return GorgeLedge.Step(ground, body, input, load, seconds); if (body.mode == Mode.Crag) return GorgeCrag.Step(ground, body, input, load, seconds); if (body.mode == Mode.Over) { GorgeVault.Step(ground, body, seconds); return 0f; } if (input.jump && GorgeAir.Rise(body, input, load)) return 0f;
            if (body.mode == Mode.Climb) return Climb(ground, body, input, load, held, seconds);
            if (body.mode != Mode.Walk) return 0f;
            var wish = MathF.Sqrt(input.mx * input.mx + input.mz * input.mz); var before = body.y; float wx = 0f, wz = 0f;
            if (wish > .05f)
            {
                var k = MathF.Min(1f, wish) / wish; float dx = input.mx * k, dz = input.mz * k; body.yaw = MathF.Atan2(dx, dz) * 180f / MathF.PI;
                var speed = (input.run ? Run : Pace) * (1f - MathF.Min(.3f, load / 60f)) * Pull(ground, body, dx, dz); wx = dx * speed; wz = dz * speed;
            }
            if (input.run && GorgeVault.Start(ground, body, wx, wz)) { GorgeVault.Step(ground, body, seconds); return 0f; }
            var hold = Downhill(ground, body, input.run, ref wx, ref wz, seconds); Gather(body, wx, wz, seconds, hold); if (body.vx != 0f || body.vz != 0f) { float x = body.x, z = body.z; Feet(ground, body, body.vx * seconds, body.vz * seconds); Keep(body, (body.x - x) / seconds, (body.z - z) / seconds); }
            var rest = wish > .05f ? input.run ? 0f : 7f : 14f; body.breath = MathF.Min(MostBreath(body), body.breath + rest * seconds);
            return MathF.Max(0f, body.y - before);
        }

        // A body has weight: it takes a few steps to be fast and one or two to stand. Turning back plants a foot and pushes off, so that is quicker than either.
        private static void Gather(Body b, float wx, float wz, float seconds, float hold)
        {
            if (hold <= 0f) return;
            float ex = wx - b.vx, ez = wz - b.vz; var left = MathF.Sqrt(ex * ex + ez * ez); if (left < 1e-4f) { b.vx = wx; b.vz = wz; b.skids = false; return; }
            float now = MathF.Sqrt(b.vx * b.vx + b.vz * b.vz), want = MathF.Sqrt(wx * wx + wz * wz); var turned = now < .05f || want < .05f ? 1f : (b.vx * wx + b.vz * wz) / (now * want);
            b.skids = now > (b.skids ? .4f : Skid) && (want < .05f || turned < -.2f);
            var k = MathF.Min(1f, (want < .05f ? Brake : Push + (Plant - Push) * (1f - turned) * .5f) * hold * seconds / left); b.vx += ex * k; b.vz += ez * k;
        }

        /// <summary>
        /// A slope pulls at whoever runs down it, so they need room to stop. Where it is as steep as loose stones lie, the feet slide: one steers with the
        /// weight, leans back against the hill to brake, and whoever stands still or climbs stays where they are. Returns how well the feet hold.
        /// </summary>
        private static float Downhill(GorgeGround ground, Body b, bool run, ref float wx, ref float wz, float seconds)
        {
            var speed = MathF.Sqrt(b.vx * b.vx + b.vz * b.vz); if (speed < Pace * .5f || !(ground.Under(b.x, b.y, b.z, out _) is Land land)) return 1f;
            var (gx, gz) = land.Rise(b.x, b.z); var g = MathF.Sqrt(gx * gx + gz * gz); if (g < Slopes) return 1f; gx /= g; gz /= g; var down = -(b.vx * gx + b.vz * gz); if (down <= .3f) return 1f;
            var want = MathF.Sqrt(wx * wx + wz * wz); var back = want > .05f ? Math.Max(0f, (wx * gx + wz * gz) / want) : 0f;
            if (g < Loose) { if (!run || want < .05f || back > .2f) return 1f - .5f * (g - Slopes) / (Loose - Slopes); var k = MathF.Max(want, MathF.Min(MathF.Min(Fastest, Run + 8f * (g - Slopes)), speed + 3f * seconds)) / want; wx *= k; wz *= k; return 1f; }

            var pull = 9.8f * (g - (want < .05f ? .85f : .5f) - .9f * back) / MathF.Sqrt(1f + g * g) * seconds; b.vx -= gx * pull; b.vz -= gz * pull;
            if (want > .05f) { var side = (wx * -gz + wz * gx) / want * 5f * seconds; b.vx += -gz * side; b.vz += gx * side; }
            var rest = MathF.Sqrt(b.vx * b.vx + b.vz * b.vz); if (rest > Fastest) { b.vx *= Fastest / rest; b.vz *= Fastest / rest; } b.skids = rest > 1f; return rest > 1f ? 0f : 1f;
        }

        // What a wall or an edge took from the feet is gone. They never leave faster than they came.
        private static void Keep(Body b, float x, float z)
        {
            var had = MathF.Sqrt(b.vx * b.vx + b.vz * b.vz); var has = MathF.Sqrt(x * x + z * z); if (has < .02f) { b.vx = b.vz = 0f; return; }
            var k = MathF.Min(1f, had / has); b.vx = x * k; b.vz = z * k;
        }

        /// <summary>What slows feet down: a slope, blood that has not caught up yet, and whatever a level does with its ground.</summary>
        private static float Pull(GorgeGround ground, Body b, float dx, float dz)
        {
            var k = b.pace * (1f - GorgeToll.Heavy * GorgeToll.Press(b)); if (!(ground.Under(b.x, b.y, b.z, out _) is Land land)) return k; var (gx, gz) = land.Rise(b.x, b.z); var l = MathF.Sqrt(dx * dx + dz * dz); if (l < 1e-5f) return k;
            var up = (gx * dx + gz * dz) / l; return k * (up > 0f ? 1f / (1f + .9f * up) : 1f / (1f + .35f * -up));
        }

        internal static void Feet(GorgeGround ground, Body body, float dx, float dz)
        {
            var left = MathF.Sqrt(dx * dx + dz * dz);
            while (left > 1e-5f)
            {
                var part = MathF.Min(.12f, left); left -= part; var way = MathF.Atan2(dx, dz); var moved = false;
                foreach (var turn in Aside)
                {
                    var a = way + turn * MathF.PI / 180f; var step = part * MathF.Cos(turn * MathF.PI / 180f); float x = body.x + MathF.Sin(a) * step, z = body.z + MathF.Cos(a) * step;
                    if (!ground.Stand(x, body.y, z, out var h)) continue;
                    body.x = x; body.z = z; body.y = h; moved = true; break;
                }
                if (!moved) return;
            }
        }

        private static float Climb(GorgeGround ground, Body body, GorgeInput input, float load, bool held, float seconds)
        {
            var climb = ground.Place.Climb(body.on); if (climb == null) { body.mode = Mode.Walk; return 0f; }
            var ladder = climb.Kind != "rope"; var before = body.along;
            if (body.slipping)
            {
                body.along -= Slide * seconds; body.slid += Slide * seconds;
                if (held && body.slid >= 2f) { body.slipping = false; body.slid = 0f; body.breath = MathF.Max(body.breath, 30f); } // whoever holds the rope stops the fall
            }
            else
            {
                var way = input.up > .1f ? 1 : input.up < -.1f ? -1 : 0;
                body.along += way > 0 ? (ladder ? LadderUp : RopeUp) * seconds : way < 0 ? -(ladder ? LadderDown : RopeDown) * seconds : 0f;
                var cost = (way > 0 ? ladder ? 4.2f : 5f : way < 0 ? 1.2f : ladder ? -3f : 1.5f) * (way > 0 ? 1f + load / 24f : 1f) * (held ? .5f : 1f) * (body.knots && way > 0 ? .75f : 1f);
                body.breath = Math.Clamp(body.breath - cost * seconds, 0f, MostBreath(body));
                if (body.breath <= 0f && way >= 0) { if (ladder) body.along = MathF.Min(body.along, before); else { body.slipping = true; body.slid = 0f; } }
            }
            var t = Math.Clamp(body.along / climb.Tall, 0f, 1f); body.At = P3.Between(climb.Foot, climb.Head, t);
            if (body.along >= climb.Tall || body.along <= 0f) { body.along = Math.Clamp(body.along, 0f, climb.Tall); body.mode = Mode.Walk; body.on = null; body.vx = body.vz = 0f; }
            return MathF.Max(0f, MathF.Min(body.along, climb.Tall) - before);
        }

        public static bool Hold(GorgeGround ground, Body body, Climb climb)
        {
            var low = P3.Flat(body.At, climb.Foot) < Reach && MathF.Abs(body.y - climb.Foot.y) < .8f; var high = P3.Flat(body.At, climb.Head) < Reach && MathF.Abs(body.y - climb.Head.y) < .8f;
            if (body.mode != Mode.Walk || !low && !high || !ground.There(climb.Shift, climb.Variant)) return false;
            body.mode = Mode.Climb; body.on = climb.Id; body.along = low ? .02f : climb.Tall - .02f; body.slipping = false; body.slid = 0f; body.At = P3.Between(climb.Foot, climb.Head, body.along / climb.Tall); return true;
        }
    }

    /// <summary>
    /// The price of height. Every metre won upwards takes a little of what that layer takes. And a body needs time for depth, both ways: whoever lets a
    /// machine carry them faster than they get used to it arrives with closed ears, short breath and heavy feet. On foot one never notices.
    /// </summary>
    public static class GorgeToll
    {
        // One layer climbed in a hurry takes everything. Calm, about half. Calm and warm, about a quarter.
        public const float Calm = .42f, Hurry = .85f, Warm = .5f, Coat = .75f;

        public const float Used = 1.3f, Resting = 2.8f, Easy = 14f, Worst = 54f, Short = .4f, Heavy = .3f; // metres of height a second that a body follows, moving and still; the gap that nobody feels, and the one that takes the most
        /// <summary>0 for somebody who is used to where they are, 1 for somebody who came far too fast.</summary>
        public static float Press(Body b) => Math.Clamp((MathF.Abs(b.y - b.even) - Easy) / (Worst - Easy), 0f, 1f);

        public static int SenseOf(int layer) => layer >= 1 && layer <= Sense.Count ? layer - 1 : -1;

        public static void Step(Body body, float height, float metresUp, bool still, float seconds) => Step(body, GorgePlace.LayerAt(height), metresUp, still, seconds);
        /// <summary>Tiredness follows how fast the height was won, by legs or by cable.</summary>
        public static void Step(Body body, int layer, float metresUp, bool still, float seconds)
        {
            var most = (still ? Resting : Used) * (body.warm > 0f ? 1.5f : 1f) * seconds; body.even += Math.Clamp(body.y - body.even, -most, most);
            if (metresUp > 0f)
            {
                var sense = SenseOf(layer);
                if (sense >= 0) body.loss[sense] = Math.Clamp(body.loss[sense] + metresUp / GorgePlace.LayerTall * (Calm + Hurry * body.strain) * (1f + Press(body)) * (body.warm > 0f ? Warm : 1f) * (body.loose ? .5f : 1f) * (body.coat ? Coat : 1f), 0f, 1f);
                body.strain = MathF.Min(1f, body.strain + metresUp * .06f);
            }
            else body.strain = MathF.Max(0f, body.strain - (still ? .09f : .02f) * seconds);
            body.warm = MathF.Max(0f, body.warm - seconds);
            if (still && metresUp <= 0f) body.loss[Sense.Breath] = MathF.Max(0f, body.loss[Sense.Breath] - .03f * seconds); // only the breath comes back by itself
        }

        /// <summary>A night at home. With something home-grown in the stomach everything returns, without it half, or three quarters under a good quilt.</summary>
        public static void Sleep(Body body, bool fed, bool quilt = false)
        {
            for (var i = 0; i < body.loss.Length; i++) body.loss[i] = fed ? 0f : body.loss[i] * (quilt ? .25f : .5f);
            body.strain = 0f; body.warm = 0f; body.even = body.y; body.breath = GorgeWalk.MostBreath(body);
        }
    }

    /// <summary>Whether somebody looks at a point. Turning parts and paper people only move when nobody does.</summary>
    public static class GorgeSight
    {
        public const float Far = 45f, HalfWide = 62f, HalfTall = 48f, Close = 3f;
        public static bool Sees(P3 eye, float yaw, float pitch, P3 at, float close = Close)
        {
            float dx = at.x - eye.x, dy = at.y - eye.y, dz = at.z - eye.z, flat = MathF.Sqrt(dx * dx + dz * dz), far = MathF.Sqrt(flat * flat + dy * dy);
            if (far > Far) return false; if (far < close) return true;
            var side = MathF.Atan2(dx, dz) * 180f / MathF.PI - yaw; side -= 360f * MathF.Round(side / 360f); var tall = -MathF.Atan2(dy, flat) * 180f / MathF.PI - pitch;
            return MathF.Abs(side) < HalfWide && MathF.Abs(tall) < HalfTall;
        }

        /// <summary>Whether nothing solid and no ground lies between two points.</summary>
        public static bool Clear(GorgeGround ground, P3 eye, P3 at)
        {
            var way = at - eye; var n = Math.Max(1, (int)(way.Length / .4f)); for (var i = 1; i < n; i++) { var p = P3.Between(eye, at, i / (float)n); var b = ground.Into(p.x, p.y, p.z); if (b != null && p.y > b.Y) return false; if (ground.Hidden(eye, p)) return false; } return true;
        }
    }
}
