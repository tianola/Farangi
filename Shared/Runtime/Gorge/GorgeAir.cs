using System;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// A body in the air: a leap, a fall, and a cloth held over the head. Feet leave a floor only when somebody wants them to.
    /// Whoever finds no floor is brought back to where they leapt, so the way down is never the end of anything.
    /// </summary>
    public static class GorgeAir
    {
        public const float Leap = 4.4f, Pull = 11f, Fastest = 14f, Cost = 8f, Sink = 1.6f, Glide = 5f, Windy = 1.3f; // metres and seconds
        public const float Hard = 4f, Spill = 7f, TooFar = 14f; // metres fallen: takes breath, tips the basket, somebody has to catch you
        private const float West = -40f, East = 36f, Near = .35f, Far = 44.65f, Slide = 3f;

        public static bool Rise(Body b, GorgeInput input, float load)
        {
            if (b.mode != Mode.Walk || b.breath < Cost) return false; var (wx, wz) = Wish(input); var speed = (input.run ? GorgeWalk.Run : GorgeWalk.Pace) * Slower(load);
            b.mode = Mode.Air; b.on = null; b.open = false; b.leap = b.At; b.top = b.y; b.rise = Leap; b.vx = wx * speed; b.vz = wz * speed; b.breath -= Cost; return true;
        }

        private static float Slower(float load) => 1f - MathF.Min(.3f, load / 60f);
        private static (float x, float z) Wish(GorgeInput i) { var l = MathF.Sqrt(i.mx * i.mx + i.mz * i.mz); if (l <= .05f) return (0f, 0f); var k = MathF.Min(1f, l) / l; return (i.mx * k, i.mz * k); }

        /// <summary>One step through the air. Returns the metres won upwards. Hit is above zero after a landing, the metres fallen, and below zero for somebody who had to be caught.</summary>
        public static float Step(GorgeGround ground, Body b, GorgeInput input, float load, float seconds, out float hit)
        {
            hit = 0f; if (input.jump && ground.Cloth) b.open = !b.open; var (wx, wz) = Wish(input); if (wx != 0f || wz != 0f) b.yaw = MathF.Atan2(wx, wz) * 180f / MathF.PI; var wind = ground.Wind ? Windy : 1f;
            var speed = b.open ? Glide * wind : (input.run ? GorgeWalk.Run : GorgeWalk.Pace) * Slower(load); var turn = MathF.Min(1f, (b.open ? 1.6f : 2.4f) * seconds); b.vx += (wx * speed - b.vx) * turn; b.vz += (wz * speed - b.vz) * turn;
            if (b.open) { var sink = -Sink / wind * (1f + load / 40f); b.rise += (sink - b.rise) * MathF.Min(1f, 6f * seconds); if (b.rise > sink * 1.4f) b.top = b.y; } else { b.rise = MathF.Max(-Fastest, b.rise - Pull * seconds); if (b.rise > 0f) b.top = b.y; }

            float x = b.x + b.vx * seconds, z = b.z + b.vz * seconds; if (b.y < -.3f) { x = Math.Clamp(x, West, East); z = Math.Clamp(z, Near, Far); }
            if (ground.Into(b.x, b.y, b.z) != null || ground.Into(x, b.y, z) == null) { b.x = x; b.z = z; } else if (ground.Into(x, b.y, b.z) == null) { b.x = x; b.vz = 0f; } else if (ground.Into(b.x, b.y, z) == null) { b.z = z; b.vx = 0f; } else b.vx = b.vz = 0f;

            var y = b.y + b.rise * seconds; var solid = ground.Into(b.x, y, b.z);
            if (b.rise <= 0f && ground.Land(b.x, b.y, y, b.z, out var h)) { solid = ground.Into(b.x, h, b.z); if (solid == null) return Down(b, h, out hit); }
            if (solid != null && b.rise <= 0f) { Off(b, solid, seconds); return 0f; } // a roof: one slides off it, towards the open side
            b.y = y; if (b.top - y > TooFar || y < ground.Deep && b.leap.y >= ground.Deep) { b.At = b.leap; b.breath = 0f; Rest(b); hit = -1f; } return 0f;
        }

        private static float Down(Body b, float h, out float hit) { b.y = h; var fell = MathF.Max(0f, b.top - h); hit = MathF.Max(.01f, fell); if (fell > Hard) b.breath = MathF.Max(0f, b.breath - (fell - Hard) * 8f); var won = MathF.Max(0f, h - b.leap.y); Rest(b); return won; }
        public static void Rest(Body b) { b.mode = Mode.Walk; b.on = null; b.open = false; b.rise = b.vx = b.vz = 0f; }

        private static void Off(Body b, Block s, float seconds)
        {
            float dx = b.x - s.X, dz = b.z - s.Z; if (s.HalfZ > 0f && (s.Look == "house" || s.Look == "facade")) { dx = 0f; dz = s.Z < 22.5f ? 1f : -1f; } var l = MathF.Sqrt(dx * dx + dz * dz); if (l < .01f) { dx = 0f; dz = 1f; l = 1f; }
            b.x += dx / l * Slide * seconds; b.z += dz / l * Slide * seconds; b.rise = 0f; b.top = b.y;
        }

        /// <summary>A rope within arm's reach stops a fall.</summary>
        public static bool Catch(GorgeGround ground, Body b, Climb c)
        {
            if (b.mode != Mode.Air || !ground.There(c.Shift, c.Variant) || b.y < c.Foot.y || b.y > c.Head.y) return false; var along = b.y - c.Foot.y; var at = P3.Between(c.Foot, c.Head, along / c.Tall); if (P3.Flat(at, b.At) > GorgeWalk.Reach) return false;
            Rest(b); b.mode = Mode.Climb; b.on = c.Id; b.along = Math.Clamp(along, .02f, c.Tall - .02f); b.slipping = false; b.slid = 0f; b.At = P3.Between(c.Foot, c.Head, b.along / c.Tall); return true;
        }
    }
}
