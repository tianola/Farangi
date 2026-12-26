using System;

namespace StorybookFarm.Gorge
{
    [Serializable]
    public sealed class GorgeBoat
    {
        public GorgeBoat Copy() => (GorgeBoat)MemberwiseClone();
        public P3 at, velocity;
        public float yaw, turn, roll, rollSpeed; // radians, positive yaw takes +z towards +x
        public int people;
        public float water;
        public float Mass => 90f + 60f * Math.Clamp(people, 0, GorgeGame.Most) + water;

        public const float MostWater = 150f;
        const float LockArm = .85f;
        const float MaxBladeSpeed = 3.5f;

        // A raised blade is null. A still blade (zero) brakes against the water.
        // Positive speed sweeps the blade towards the stern, in metres per second.
        public void Step(float dt, float? left, float? right, P3 current = default, float lean = 0f)
        {
            if (!(dt > 0f) || float.IsInfinity(dt)) return;
            dt = MathF.Min(dt, .25f);
            var steps = (int)MathF.Ceiling(dt / (GorgeGame.Tick / 4f));
            var h = dt / steps;
            var flowX = Limit(current.x, 20f);
            var flowZ = Limit(current.z, 20f);
            var heel = Math.Clamp(people, 0, GorgeGame.Most) * Limit(lean, 1f) * .32f;
            for (int i = 0; i < steps; i++)
            {
                var sin = MathF.Sin(yaw);
                var cos = MathF.Cos(yaw);
                var vx = velocity.x - flowX;
                var vz = velocity.z - flowZ;
                var forward = sin * vx + cos * vz;
                var side = cos * vx - sin * vz;
                var port = Thrust(left, forward + LockArm * turn);
                var starboard = Thrust(right, forward - LockArm * turn);
                var impulse = h / Mass;

                forward = (forward + impulse * (port + starboard)) / (1f + impulse * Drag(forward));
                side /= 1f + 6f * impulse * Drag(side);
                turn += 2f * impulse * (LockArm * (port - starboard) - 65f * turn);
                yaw = (yaw + h * turn) % (2f * MathF.PI);
                velocity.x = flowX + sin * forward + cos * side;
                velocity.z = flowZ + cos * forward - sin * side;
                at.x += velocity.x * h;
                at.z += velocity.z * h;

                rollSpeed += h * (16f * (heel - roll) - 5f * rollSpeed);
                roll += h * rollSpeed;
                if (MathF.Abs(roll) > 28f * MathF.PI / 180f)
                    water = MathF.Min(MostWater, water + h * 12f);
            }
        }

        static float Thrust(float? blade, float speed)
        {
            if (!blade.HasValue || float.IsNaN(blade.Value) || float.IsInfinity(blade.Value)) return 0f;
            var slip = Limit(blade.Value, MaxBladeSpeed) - speed;
            return 43f * slip * MathF.Abs(slip);
        }

        static float Drag(float v) => 12f + 28f * MathF.Abs(v);
        static float Limit(float v, float max) => float.IsNaN(v) || float.IsInfinity(v) ? 0f : Math.Clamp(v, -max, max);
    }
}
