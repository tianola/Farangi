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
        private const float Slide = 3f, Skid = 4.5f;
        public const float Early = .12f, Stunned = .25f; // seconds before the floor in which a leap is remembered; seconds with a hand on the ground after a hard landing

        public static bool Rise(Body b, GorgeInput input, float load)
        {
            if (b.mode != Mode.Walk || b.breath < Cost) return false; var (wx, wz) = Wish(input); var speed = (input.run ? GorgeWalk.Run : GorgeWalk.Pace) * Slower(load);
            b.mode = Mode.Air; b.on = null; b.open = false; b.leap = b.At; b.top = b.y; b.rise = Leap; b.vx = wx * speed; b.vz = wz * speed; b.breath -= Cost; return true; // the map counts on a full leap from a stand: some nails have no room for a run
        }

        private static float Slower(float load) => 1f - MathF.Min(.3f, load / 60f);
        private static (float x, float z) Wish(GorgeInput i) { var l = MathF.Sqrt(i.mx * i.mx + i.mz * i.mz); if (l <= .05f) return (0f, 0f); var k = MathF.Min(1f, l) / l; return (i.mx * k, i.mz * k); }

        /// <summary>One step through the air. Returns the metres won upwards. Hit is above zero after a landing, the metres fallen, and below zero for somebody who had to be caught.</summary>
        public static float Step(GorgeGround ground, Body b, GorgeInput input, float load, float seconds, out float hit)
        {
            hit = 0f; if (input.jump) { if (Near(ground, b)) b.again = true; else if (ground.Cloth) b.open = !b.open; } var (wx, wz) = Wish(input); if (GorgeCrag.Catch(ground, b) || GorgeLedge.Catch(ground, b, wx, wz)) return 0f; if (wx != 0f || wz != 0f) b.yaw = MathF.Atan2(wx, wz) * 180f / MathF.PI; var wind = ground.Wind ? Windy : 1f;
            var speed = b.open ? Glide * wind : (input.run ? GorgeWalk.Run : GorgeWalk.Pace) * Slower(load); var turn = MathF.Min(1f, (b.open ? 1.6f : 2.4f) * seconds); b.vx += (wx * speed - b.vx) * turn; b.vz += (wz * speed - b.vz) * turn; var onward = wx * b.vx + wz * b.vz > 0f;
            if (b.open) { var sink = -Sink / wind * (1f + load / 40f); b.rise += (sink - b.rise) * MathF.Min(1f, 6f * seconds); if (b.rise > sink * 1.4f) b.top = b.y; } else { b.rise = MathF.Max(-Fastest, b.rise - Pull * seconds); if (b.rise > 0f) b.top = b.y; }

            float x = b.x + b.vx * seconds, z = b.z + b.vz * seconds; if (b.y < -.3f && !Free(ground, b, x, z)) { if (!ground.Air(b.x, b.y, b.z) && !ground.Stand(b.x, b.leap.y, b.z, out _)) (x, z) = ground.Out(b.x, b.y, b.z); else if (Free(ground, b, x, b.z)) { z = b.z; b.vz = 0f; } else if (Free(ground, b, b.x, z)) { x = b.x; b.vx = 0f; } else { x = b.x; z = b.z; b.vx = b.vz = 0f; } }
            if (ground.Wall(b.x, b.y, b.z, x, z, out var up) is { } hill)
            {
                if (b.rise <= 0f && up - b.y <= GorgeGround.StepUp && !hill.Sheer(x, z) && ground.Into(x, up, z) == null) { b.x = x; b.z = z; return Down(b, input, load, up, onward, out hit); }
                if (ground.Wall(b.x, b.y, b.z, x, b.z, out _) == null) { z = b.z; b.vz = 0f; } else if (ground.Wall(b.x, b.y, b.z, b.x, z, out _) == null) { x = b.x; b.vx = 0f; } else { x = b.x; z = b.z; b.vx = b.vz = 0f; }
            }
            if (ground.Into(b.x, b.y, b.z) != null || ground.Into(x, b.y, z) == null) { b.x = x; b.z = z; } else if (ground.Into(x, b.y, b.z) == null) { b.x = x; b.vz = 0f; } else if (ground.Into(b.x, b.y, z) == null) { b.z = z; b.vx = 0f; } else b.vx = b.vz = 0f;

            var y = b.y + b.rise * seconds; if (b.rise > 0f && ground.Roof(b.x, b.y, y, b.z)) { b.rise = 0f; y = b.y; } var solid = ground.Into(b.x, y, b.z);
            if (b.rise <= 0f && ground.Land(b.x, b.y, y, b.z, out var h, out var floor)) { if (floor.Sheer(b.x, b.z)) { hit = Scree(b, (Land)floor, h, seconds); return 0f; } solid = ground.Into(b.x, h, b.z); if (solid == null) return Down(b, input, load, h, onward, out hit); }
            if (solid != null && b.rise <= 0f) { Off(ground, b, solid, seconds); return 0f; } // a roof: one slides off it, towards the open side
            var shut = y < -.3f && ground.Air(b.x, b.y, b.z) && !ground.Air(b.x, y, b.z); b.y = y; if (b.top - y > TooFar || shut || y < ground.Deep && b.leap.y >= ground.Deep) { b.At = b.leap; b.breath = 0f; Rest(b); hit = -1f; } return 0f;
        }

        // Too steep to stand on: one slides towards the foot of it, faster and faster, and gets up where it is flat. Whoever is still stuck after a while is brought back.
        private static float Scree(Body b, Land land, float h, float seconds)
        {
            var (gx, gz) = land.Rise(b.x, b.z); var g = MathF.Sqrt(gx * gx + gz * gz); var pull = MathF.Min(1f, 3f * seconds); b.vx += (-gx / g * Skid - b.vx) * pull; b.vz += (-gz / g * Skid - b.vz) * pull; b.y = h + .004f; b.top = b.y; b.open = false; b.rise = -(g * Skid + 1f); b.slid += seconds;
            if (b.slid < 8f) return 0f; b.At = b.leap; b.breath = 0f; b.slid = 0f; Rest(b); return -1f;
        }

        // Rock on every side of the open air. Some floors reach a hand's breadth into it, and over those one may leap.
        private static bool Free(GorgeGround ground, Body b, float x, float z) => ground.Air(x, b.y, z) || !ground.Air(b.x, b.y, b.z) && ground.Stand(x, b.leap.y, z, out _);

        private static bool Near(GorgeGround ground, Body b) => b.rise < 0f && !b.open && ground.Land(b.x, b.y, b.y + (b.rise - Pull * Early * .5f) * Early, b.z, out _);

        /// <summary>Whether somebody who fell this far rolled over the shoulder. Without a direction they catch themselves with a hand and stand still for a moment.</summary>
        public static bool Rolled(Body b, float fell) => fell > Hard && b.vx * b.vx + b.vz * b.vz > .01f;

        // A soft landing runs on, if that is where one wants to go. A roll keeps the speed too and costs half the breath.
        private static float Down(Body b, GorgeInput input, float load, float h, bool onward, out float hit)
        {
            b.y = h; var fell = MathF.Max(0f, b.top - h); hit = MathF.Max(.01f, fell); var won = MathF.Max(0f, h - b.leap.y); var runs = onward && !b.open; var hard = fell > Hard; var again = b.again && !hard;
            if (hard) { b.breath = MathF.Max(0f, b.breath - (fell - Hard) * (runs ? 4f : 8f)); if (!runs) b.dazed = MathF.Max(b.dazed, Stunned); }
            float x = runs ? b.vx * .8f : 0f, z = runs ? b.vz * .8f : 0f; b.slid = 0f; Rest(b); b.vx = x; b.vz = z; if (again) Rise(b, input, load); return won;
        }
        public static void Rest(Body b) { b.mode = Mode.Walk; b.on = null; b.open = b.again = b.skids = false; b.rise = b.vx = b.vz = b.lreach = 0f; b.gr = b.gl = b.seek = 0; b.rope = Array.Empty<float>(); }

        private static void Off(GorgeGround ground, Body b, Block s, float seconds)
        {
            float dx = b.x - s.X, dz = b.z - s.Z; if (s.HalfZ > 0f && (s.Look == "house" || s.Look == "facade")) { dx = 0f; dz = s.Z < 22.5f ? 1f : -1f; } var l = MathF.Sqrt(dx * dx + dz * dz); if (l < .01f) { dx = 0f; dz = 1f; l = 1f; }
            float x = b.x + dx / l * Slide * seconds, z = b.z + dz / l * Slide * seconds; if (b.y < -.3f && ground.Air(b.x, b.y, b.z) && !ground.Air(x, b.y, z)) { x = b.x; z = b.z + (dz < 0f ? -1f : 1f) * Slide * seconds; if (!ground.Air(x, b.y, z)) z = b.z - (z - b.z); } // a roof that leans on the rock is left along it
            b.x = x; b.z = z; b.rise = 0f; b.top = b.y;
        }

        /// <summary>A rope within arm's reach stops a fall.</summary>
        public static bool Catch(GorgeGround ground, Body b, Climb c)
        {
            if (b.mode != Mode.Air || !ground.There(c.Shift, c.Variant) || b.y < c.Foot.y || b.y > c.Head.y) return false; var along = b.y - c.Foot.y; var at = P3.Between(c.Foot, c.Head, along / c.Tall); if (P3.Flat(at, b.At) > GorgeWalk.Reach) return false;
            Rest(b); GorgeHaul.Take(b); b.mode = Mode.Climb; b.on = c.Id; b.along = Math.Clamp(along, .02f, c.Tall - .02f); b.slipping = false; b.slid = 0f; b.At = P3.Between(c.Foot, c.Head, b.along / c.Tall); return true;
        }
    }
}
