using System;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// A bench, a barrel or a crate in the way of a run is passed with one hand on top, without losing speed. The way over is known before the feet leave
    /// the floor: leap is where they come down, top the height they left, rise how much higher the feet go, slid the seconds it takes, along how much is done.
    /// </summary>
    public static class GorgeVault
    {
        public const float Lowest = .15f, Highest = 1.15f, Longest = 3f; // metres of the thing above the floor, and from the first foot to the last
        private const float Fast = 2.1f, Before = .45f, After = .3f, Needs = 3f, Tucked = .3f;

        /// <summary>Whether whoever runs this way meets something low with a floor behind it. Starts the vault if so.</summary>
        internal static bool Start(GorgeGround ground, Body b, float wx, float wz)
        {
            var speed = MathF.Sqrt(b.vx * b.vx + b.vz * b.vz); if (speed < Fast || b.breath < Needs || b.skids) return false; var wish = MathF.Sqrt(wx * wx + wz * wz); if (wish < .1f || (wx * b.vx + wz * b.vz) / (wish * speed) < .8f) return false;
            float dx = b.vx / speed, dz = b.vz / speed; var thing = ground.Into(b.x + dx * Before, b.y, b.z + dz * Before); if (thing == null) return false; var high = thing.Y + thing.Tall - b.y; if (high < Lowest || high > Highest) return false;
            float fx = thing.X - b.x, fz = thing.Z - b.z; if (thing.HalfZ <= 0f && MathF.Abs(fx * dz - fz * dx) > thing.HalfX + .1f) return false; // only brushed by a shoulder

            var past = false; for (var far = Before; far <= Longest; far += .1f)
            {
                float x = b.x + dx * far, z = b.z + dz * far; var in_ = ground.Into(x, b.y, z); if (in_ != null) { if (past || in_.Y + in_.Tall - b.y > high + .05f) return false; continue; }
                if (!past) { past = true; far += After; x = b.x + dx * far; z = b.z + dz * far; }
                if (!ground.Stand(x, b.y, z, out var y) || MathF.Abs(y - b.y) > .4f || ground.Under(x, b.y, z, out _) is Land land && land.Sheer(x, z) || ground.Roof(b.x, b.y, b.y + high, b.z)) return false;
                b.breath -= Needs; b.mode = Mode.Over; b.on = null; b.open = b.again = false; b.leap = new P3(x, y, z); b.top = b.y; b.rise = MathF.Max(.12f, high - Tucked); b.slid = far / speed; b.along = 0f; b.vx = dx * speed; b.vz = dz * speed; return true;
            }
            return false;
        }

        internal static void Step(GorgeGround ground, Body b, float seconds)
        {
            if (b.slid <= 0f || !ground.Stand(b.leap.x, b.leap.y, b.leap.z, out _)) { b.At = b.leap; End(b); return; }
            var spare = seconds - b.slid * (1f - b.along); b.along = MathF.Min(1f, b.along + seconds / b.slid); var left = b.slid * (1f - b.along); var t = b.along; b.x = b.leap.x - b.vx * left; b.z = b.leap.z - b.vz * left; b.y = b.top + (b.leap.y - b.top) * t + b.rise * 4f * t * (1f - t); if (t < 1f) return; b.At = b.leap; End(b); if (spare > 0f) GorgeWalk.Feet(ground, b, b.vx * spare, b.vz * spare);
        }

        private static void End(Body b) { float x = b.vx, z = b.vz; GorgeAir.Rest(b); b.slid = b.along = 0f; b.vx = x; b.vz = z; }
    }
}
