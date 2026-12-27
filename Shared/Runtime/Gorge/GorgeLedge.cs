using System;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The edge of a floor in both hands. Whoever leaps at one that is a little too high catches it, hangs, and pulls themselves up. From above one turns round,
    /// hangs by the fingers and lets go, and has the length of the own body less to fall. The body keeps the point on top in leap and how far up it is in along.
    /// </summary>
    public static class GorgeLedge
    {
        public const float Grab = 1.1f, Long = 1.25f; // metres above where one leapt from that hands still reach; from the edge down to the feet of whoever hangs
        private const float Off = .24f, In = .34f, Ahead = .5f, Along = .55f, Up = 1.35f; // the body before the edge, the feet behind it, how far ahead hands look for one; along it and up in metres and parts per second
        private const float Needs = 6f, Catching = 4f, Hanging = 2.2f, Pulling = 11f, Hop = 2.2f;

        /// <summary>The edge that somebody at this point in the air has right before them. Top is where they would stand, out is where they hang, nx and nz point away from the floor.</summary>
        private static bool Edge(GorgeGround ground, float x, float y, float z, float dx, float dz, float low, float high, out P3 top, out P3 from, out float nx, out float nz)
        {
            top = from = default; nx = nz = 0f; float ax = x + dx * Ahead, az = z + dz * Ahead; Deck best = null; var at = 0f;
            for (var k = 0; k < 2; k++) foreach (var d in ground.Place.Near(ax, y + (k == 0 ? .5f : Long), az).decks)
            {
                if (d is Land || MathF.Abs(d.Slope) > .05f || d == best || !ground.There(d.Shift, d.Variant) || !d.Holds(ax, az, out var h) || d.Holds(x, z, out _) || h < y + low || h > y + high || best != null && h <= at) continue; best = d; at = h;
            }
            if (best == null) return false;

            var (lx, lz) = best.Local(x, z); float overX = MathF.Abs(lx) - best.HalfX, overZ = MathF.Abs(lz) - best.HalfZ, sx = 0f, sz = 0f; if (overX > overZ) sx = lx < 0f ? -1f : 1f; else sz = lz < 0f ? -1f : 1f;
            P3 On(float a, float b) => best.World(a, b); float Keep(float v, float half) => half < .2f ? 0f : Math.Clamp(v, .2f - half, half - .2f); // not on the very corner
            float ex = sx != 0f ? sx * best.HalfX : Keep(lx, best.HalfX), ez = sz != 0f ? sz * best.HalfZ : Keep(lz, best.HalfZ); var edge = On(ex, ez); top = On(ex - sx * In, ez - sz * In); from = On(ex + sx * Off, ez + sz * Off); nx = (from.x - edge.x) / Off; nz = (from.z - edge.z) / Off;
            if (dx * nx + dz * nz > -.5f || !ground.Stand(top.x, at, top.z, out var stands) || MathF.Abs(stands - at) > .02f || ground.Under(from.x, at, from.z, out _) != null) return false;
            return ground.Into(from.x, MathF.Max(y, at - Long), from.z) == null && (ground.Air(from.x, y, from.z) || !ground.Air(x, y, z));
        }

        /// <summary>In the air, steering towards an edge that a leap alone does not clear.</summary>
        internal static bool Catch(GorgeGround ground, Body b, float wx, float wz)
        {
            var l = MathF.Sqrt(wx * wx + wz * wz); if (l < .3f || b.open || b.breath < Needs || b.rise > 2.5f) return false; var apex = b.rise > 0f ? b.rise * b.rise / (2f * GorgeAir.Pull) : 0f;
            if (!Edge(ground, b.x, b.y, b.z, wx / l, wz / l, MathF.Max(.03f, apex), Long, out var top, out var from, out var nx, out var nz) || top.y > b.leap.y + Grab || b.top - top.y > GorgeAir.Spill) return false;
            Take(b, top, from, nx, nz, Math.Clamp(1f - (top.y - b.y) / Long, 0f, .9f)); b.breath = MathF.Max(0f, b.breath - Catching); return true;
        }

        /// <summary>From the topmost holds of a rock to the floor behind them.</summary>
        internal static bool Top(GorgeGround ground, Body b, P3 at)
        {
            var a = b.yaw * MathF.PI / 180f; if (!Edge(ground, at.x, at.y - Long, at.z, MathF.Sin(a), MathF.Cos(a), Long - .3f, Long + .3f, out var top, out var from, out var nx, out var nz)) return false; Take(b, top, from, nx, nz, Math.Clamp(1f - (top.y - b.y) / Long, 0f, .9f)); return true;
        }

        private static void Take(Body b, P3 top, P3 from, float nx, float nz, float along) { GorgeAir.Rest(b); b.mode = Mode.Hang; b.leap = top; b.along = along; b.yaw = MathF.Atan2(-nx, -nz) * 180f / MathF.PI; b.At = new P3(from.x, top.y - Long * (1f - along), from.z); }

        /// <summary>The edge that somebody on a floor faces, if there is another floor below that one may drop to from the fingers.</summary>
        private static bool Below(GorgeGround ground, Body b, out P3 top, out P3 from, out float nx, out float nz)
        {
            top = from = default; nx = nz = 0f; if (b.mode != Mode.Walk || !(ground.Under(b.x, b.y, b.z, out _) is { } floor) || floor is Land || MathF.Abs(floor.Slope) > .05f) return false; var a = b.yaw * MathF.PI / 180f; float dx = MathF.Sin(a), dz = MathF.Cos(a);
            for (var far = .1f; far < .75f; far += .1f)
            {
                float x = b.x + dx * far, z = b.z + dz * far; if (ground.Under(x, b.y, z, out _) != null) continue; if (!Edge(ground, x, b.y - Long, z, -dx, -dz, Long - .1f, Long + .1f, out top, out from, out nx, out nz)) return false; if (GorgeCrag.Beneath(ground, from, top.y)) return true;
                for (var deep = Long + .3f; deep < Long + GorgeAir.Hard; deep += .4f) if (ground.Under(from.x, top.y - deep, from.z, out var y) != null) return top.y - y > Long + .1f && !ground.Blocked(from.x, y, from.z); return false;
            }
            return false;
        }

        public static bool MayLower(GorgeGround ground, Body b) => Below(ground, b, out _, out _, out _, out _);
        /// <summary>Turns round and hangs from the edge.</summary>
        public static bool Lower(GorgeGround ground, Body b) { if (b.breath < Needs || !Below(ground, b, out var top, out var from, out var nx, out var nz)) return false; Take(b, top, from, nx, nz, 0f); return true; }

        /// <summary>One step at an edge. Towards it or a leap: up. Sideways: hand beside hand. Away from it: down. Returns the metres won.</summary>
        internal static float Step(GorgeGround ground, Body b, GorgeInput input, float load, float seconds)
        {
            var a = b.yaw * MathF.PI / 180f; float ix = MathF.Sin(a), iz = MathF.Cos(a); if (!ground.Stand(b.leap.x, b.leap.y, b.leap.z, out _)) { Go(b, 0f, 0f, 0f); return 0f; } var toward = input.mx * ix + input.mz * iz; var beside = input.mx * iz - input.mz * ix;
            if (!b.again)
            {
                var aside = 0f; if (toward < -.5f && !input.jump) { if (GorgeCrag.Under(ground, b, out aside)) return 0f; if (aside != 0f) { beside = aside; toward = 0f; } }
                if (toward < -.5f) { if (input.jump) Go(b, -ix * GorgeWalk.Pace, -iz * GorgeWalk.Pace, Hop); else Go(b, 0f, 0f, 0f); return 0f; }
                if (toward > .5f || input.jump) b.again = true;
                else if (MathF.Abs(beside) > .5f && b.along < .3f)
                {
                    var way = MathF.Sign(beside) * Along * seconds; float x = b.x + iz * way, z = b.z - ix * way;
                    if (Edge(ground, x, b.leap.y - Long, z, ix, iz, Long - .1f, Long + .1f, out var top, out var from, out var nx, out var nz) && P3.Flat(from, b.At) < .1f && -nx * ix - nz * iz > .9f) { b.leap = top; b.x = from.x; b.z = from.z; }
                }
                if (b.along > 0f && !b.again) b.along = MathF.Max(0f, b.along - 2f * seconds);
                b.breath -= Hanging * (1f + load / 24f) * (beside * beside > .25f ? 1.6f : 1f) * seconds; if (b.breath <= 0f) { b.breath = 0f; Go(b, 0f, 0f, 0f); return 0f; }
            }
            var was = b.y; if (b.again) { b.along += Up / (1f + load / 40f) * seconds; b.breath = MathF.Max(0f, b.breath - Pulling * (1f + load / 24f) * seconds); if (b.along >= 1f) { var top = b.leap; GorgeAir.Rest(b); b.along = 0f; b.At = top; return MathF.Max(0f, b.y - was); } }
            var over = Math.Clamp((b.along - .6f) / .4f, 0f, 1f); var back = (In + Off) * (1f - over * over * (3f - 2f * over)); b.At = new P3(b.leap.x - ix * back, b.leap.y - Long * (1f - b.along), b.leap.z - iz * back); return MathF.Max(0f, b.y - was);
        }

        // What is fallen counts from the feet of whoever hangs, not from the floor above.
        private static void Go(Body b, float vx, float vz, float rise) { GorgeAir.Rest(b); b.mode = Mode.Air; b.along = 0f; b.top = b.y; b.vx = vx; b.vz = vz; b.rise = rise; }
    }
}
