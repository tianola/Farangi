using System;

namespace StorybookFarm.Gorge
{
    public static class GorgeWater
    {
        // The level can substitute its own current at the same sample point.
        public static P3 Current(P3 at, float seconds, int day)
        {
            var phase = seconds * .04f + day * 1.7f;
            var west = Eddy(at.x + 14f, at.z - 18f, .22f + .06f * MathF.Sin(phase));
            var east = Eddy(at.x - 12f, at.z - 21f, -.26f + .05f * MathF.Cos(phase));
            return west + east;
        }

        static P3 Eddy(float x, float z, float speed)
        {
            const float radius = 8f;
            var scale = 2f * radius * speed / (radius * radius + x * x + z * z);
            return new P3(-z * scale, 0f, x * scale);
        }
    }
}
