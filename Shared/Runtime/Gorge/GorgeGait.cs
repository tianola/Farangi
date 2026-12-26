using System;

namespace StorybookFarm.Gorge
{
    public enum GorgeFootSide { Left, Right }

    public enum GorgeFootKind { Land, Push, Drop, Skid }

    public readonly struct GorgeFootSurface
    {
        public readonly P3 At;
        public readonly string Ground;
        public readonly float Wet, Slope;

        public GorgeFootSurface(P3 at, string ground, float wet = 0f, float slope = 0f)
        {
            At = at;
            Ground = ground;
            Wet = wet;
            Slope = slope;
        }
    }

    public readonly struct GorgeGaitMotion
    {
        public readonly string Who;
        public readonly P3 Before, After;
        public readonly float Seconds, Load, Loudness;
        public readonly bool Skids;

        public GorgeGaitMotion(string who, P3 before, P3 after, float seconds, float load = 0f, float loudness = 1f, bool skids = false)
        {
            Skids = skids;
            Who = who;
            Before = before;
            After = after;
            Seconds = seconds;
            Load = load;
            Loudness = loudness;
        }
    }

    public readonly struct GorgeFootEvent
    {
        public readonly string Who;
        public readonly GorgeFootKind Kind;
        public readonly GorgeFootSide Side;
        public readonly GorgeFootSurface Surface;
        public readonly float Speed, Force, Load, Loud;
        public readonly float Fall;

        internal GorgeFootEvent(string who, GorgeFootKind kind, GorgeFootSide side, GorgeFootSurface surface,
            float speed, float force, float load, float loud, float fall = 0f)
        {
            Fall = fall;
            Who = who;
            Kind = kind;
            Side = side;
            Surface = surface;
            Speed = speed;
            Force = force;
            Load = load;
            Loud = loud;
        }
    }

    public struct GorgeGaitState
    {
        internal double distance, stepLength, pushAt;
        internal GorgeFootSide next;
        internal GorgeFootSurface anchor;
        internal bool pushed, skids;

        public bool Active => stepLength > 0;
        public float Phase => Active ? (float)(distance / stepLength) : 0f;
        /// <summary>The feet are on the ground and drag along with the body.</summary>
        public bool Skids => skids;
        public bool InFlight => Active && pushed;
        public GorgeFootSide Foot => next == GorgeFootSide.Left ? GorgeFootSide.Right : GorgeFootSide.Left;
        public P3 Anchor => anchor.At;
        public float Length => (float)stepLength;
        public float Stance => (float)pushAt;
        public float Left => (float)(stepLength - distance);
    }

    public static class GorgeGait
    {
        public const float WalkFlightSpeed = 1.3f;
        private const float HalfFootSpacing = .1f;
        private const float FullLoad = 18f;
        private const float SlideHeard = 1.3f; // metres of one long slide between two sounds

        // Advance with post-collision positions, and reset the state when a jump, ride or teleport takes over.
        // The sampler can project the proposed foot onto the supporting deck or fall back to the body position at an edge.
        public static void Advance(ref GorgeGaitState state, in GorgeGaitMotion motion,
            Func<P3, P3, GorgeFootSurface> sample, Action<GorgeFootEvent> emit)
        {
            if (!(motion.Seconds > 0f) || float.IsInfinity(motion.Seconds)) return;

            var delta = motion.After - motion.Before;
            var moved = (double)P3.Flat(motion.Before, motion.After);
            if (!(moved > 0d) || double.IsInfinity(moved))
            {
                state.stepLength = state.distance = state.pushAt = 0d;
                state.pushed = false;
                state.skids &= motion.Skids;
                return;
            }

            var speed = (float)(moved / motion.Seconds);
            if (float.IsInfinity(speed)) return;

            var burden = Math.Clamp(motion.Load / FullLoad, 0f, 1f);
            var loudness = Math.Clamp(motion.Loudness, 0f, 1f);
            if (motion.Skids)
            {
                if (state.skids && (state.distance += moved) < SlideHeard) return;
                state.stepLength = state.distance = state.pushAt = 0d;
                state.pushed = false;
                state.skids = true;
                state.anchor = sample(motion.After, motion.After);
                Emit(state, motion, GorgeFootKind.Skid, speed, burden, loudness, emit);
                return;
            }

            state.skids = false;
            var traveled = 0d;
            if (!state.Active)
                Plant(ref state, motion, delta, 0d, moved, speed, burden, loudness, sample, emit);

            while (traveled < moved)
            {
                var boundary = state.pushed ? state.stepLength : state.pushAt;
                var toBoundary = boundary - state.distance;
                if (toBoundary > moved - traveled)
                {
                    state.distance += moved - traveled;
                    break;
                }

                traveled += toBoundary;
                state.distance = boundary;
                if (!state.pushed)
                {
                    state.pushed = true;
                    Emit(state, motion, GorgeFootKind.Push, speed, burden, loudness, emit);
                }

                if (state.distance == state.stepLength)
                    Plant(ref state, motion, delta, traveled, moved, speed, burden, loudness, sample, emit);
            }
        }

        private static void Plant(ref GorgeGaitState state, in GorgeGaitMotion motion, P3 delta,
            double traveled, double moved, float speed, float burden, float loudness,
            Func<P3, P3, GorgeFootSurface> sample, Action<GorgeFootEvent> emit)
        {
            // Keep each step's contact and release points fixed while speed changes.
            var run = Math.Clamp((speed - GorgeWalk.Pace) / (GorgeWalk.Run - GorgeWalk.Pace), 0f, 1f);
            var walk = Math.Clamp(speed / GorgeWalk.Pace, 0f, 1f);
            var flight = .25f * Math.Clamp((speed - WalkFlightSpeed) / (GorgeWalk.Pace - WalkFlightSpeed), 0f, 1f)
                + .25f * run;
            var steep = Math.Min(1f, Math.Abs(delta.y) / (float)moved / .7f);
            state.stepLength = (.28f + .34f * walk + .43f * run) * (1f - .18f * burden) * (1f - .22f * steep);
            state.pushAt = state.stepLength * (1f - flight * (1f - .4f * burden));
            state.distance = 0d;
            state.pushed = false;

            var body = P3.Between(motion.Before, motion.After, (float)(traveled / moved));
            var offset = (float)(HalfFootSpacing / moved) * (state.next == GorgeFootSide.Left ? -1f : 1f);
            var foot = new P3(body.x + delta.z * offset, body.y, body.z - delta.x * offset);
            state.anchor = sample(body, foot);
            state.next = state.next == GorgeFootSide.Left ? GorgeFootSide.Right : GorgeFootSide.Left;
            Emit(state, motion, GorgeFootKind.Land, speed, burden, loudness, emit);
        }

        private static void Emit(in GorgeGaitState state, in GorgeGaitMotion motion, GorgeFootKind kind,
            float speed, float burden, float loudness, Action<GorgeFootEvent> emit)
        {
            var force = .18f + .5f * Math.Clamp(speed / GorgeWalk.Run, 0f, 1f) + .32f * burden;
            if (kind == GorgeFootKind.Push) force *= .55f;
            if (kind == GorgeFootKind.Skid) force = Math.Min(1f, force * 1.25f);
            emit(new GorgeFootEvent(motion.Who, kind, state.Foot, state.anchor, speed, force, motion.Load, force * loudness));
        }
    }
}
