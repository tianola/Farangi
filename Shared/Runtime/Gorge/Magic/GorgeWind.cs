using System;

namespace StorybookFarm.Gorge
{
    /// <summary>A box of air that is calmer, wilder or rising, with soft sides: a shelter behind a rock, the warm breath over a town.</summary>
    public struct GorgeAirZone
    {
        public P3 Low, High; public float Mul, Lift, Edge;

        public float Weight(P3 p)
        {
            var inside = MathF.Min(MathF.Min(MathF.Min(p.x - Low.x, High.x - p.x), MathF.Min(p.y - Low.y, High.y - p.y)), MathF.Min(p.z - Low.z, High.z - p.z));
            return GorgeWind.Saturate(inside / MathF.Max(Edge, .001f));
        }
    }

    /// <summary>What the wind of one day is made of. The same farm gives the same wind to every player.</summary>
    public struct GorgeWindDay
    {
        public float Strength, A, B, C, D; // strength, then the phases of veer, the two gust waves and the breath

        public static GorgeWindDay From(uint seed, bool windy)
        {
            float Phase(uint k) { var h = unchecked(seed * 2654435761u + k * 2246822519u); h ^= h >> 15; h = unchecked(h * 3266489917u); h ^= h >> 13; return (h % 6283u) * .001f; }
            return new GorgeWindDay { Strength = windy ? GorgeWind.Windy : 1f, A = Phase(1), B = Phase(2), C = Phase(3), D = Phase(4) };
        }
    }

    /// <summary>
    /// The one wind of the gorge. Plants, cloth, smoke, small creatures and ropes all ask here, so they move with the same air.
    /// Gusts travel: one sees them arrive across the grass. And the gorge breathes: it pushes out of itself, then draws back in.
    /// Only sines, so that GorgeWind.hlsl can say exactly the same.
    /// </summary>
    public static class GorgeWind
    {
        public const float Windy = 2.1f, DirX = .8f, DirZ = .6f;
        public const float Veer = .35f, VeerPace = .021f, GustPace = 6f, Long = .17f, Short = .41f;
        public const float Breath = 23f, BreathDrop = .025f, BreathLift = .22f, DeepCalm = .45f, Deep = 240f;

        public static float Saturate(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// <summary>How strong the gust is that passes this point, 0 to 1. Calm most of the time.</summary>
        public static float Gust(P3 p, float time, in GorgeWindDay day)
        {
            var s = p.x * DirX + p.z * DirZ - time * GustPace;
            var g = Saturate(.62f * MathF.Sin(s * Long + day.B) + .38f * MathF.Sin(s * Short + day.C + p.y * .05f));
            return g * g;
        }

        /// <summary>-1 drawing in, 1 breathing out. The breath travels down the gorge.</summary>
        public static float BreathAt(P3 p, float time, in GorgeWindDay day) => MathF.Sin(time * (MathF.PI * 2f / Breath) + day.D + p.y * BreathDrop);

        /// <summary>Which way the air goes and how hard, at one point and one second of the day. 1 is an ordinary breeze.</summary>
        public static P3 At(P3 p, float time, in GorgeWindDay day, GorgeAirZone[] zones = null)
        {
            var angle = MathF.Atan2(DirZ, DirX) + Veer * MathF.Sin(time * VeerPace + day.A);
            var gust = Gust(p, time, day); var breath = BreathAt(p, time, day);
            var depth = 1f + (DeepCalm - 1f) * Saturate(-p.y / Deep);
            var speed = day.Strength * depth * (.55f + .9f * gust + .2f * breath);
            var lift = breath * BreathLift * day.Strength * depth;
            if (zones != null)
                foreach (var z in zones) { var w = z.Weight(p); if (w <= 0f) continue; speed *= 1f + (z.Mul - 1f) * w; lift += z.Lift * w; }
            return new P3(MathF.Cos(angle) * speed, lift, MathF.Sin(angle) * speed);
        }
    }
}
