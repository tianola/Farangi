using System;
using System.Numerics;

namespace StorybookFarm.Gorge
{
    /// <summary>What the Hands are trying to look like. Numbers only, so that one look can flow into the next.</summary>
    public struct HandsStance
    {
        public Vector3 Core, Front, Up; // the knot, the two leading hands and the raised one: each moved from where it rests
        public float Curl, Flat, Drum, Limp; // Curl: degrees every walking finger closes; Flat: the leading fingers laid out; Drum: how much the raised hand taps
        public float Loose; // how many of the walking fingers, from 0 to 1, have let go

        public static HandsStance Mix(in HandsStance a, in HandsStance b, float t) => new HandsStance
        {
            Core = Vector3.Lerp(a.Core, b.Core, t), Front = Vector3.Lerp(a.Front, b.Front, t), Up = Vector3.Lerp(a.Up, b.Up, t),
            Curl = a.Curl + (b.Curl - a.Curl) * t, Flat = a.Flat + (b.Flat - a.Flat) * t, Drum = a.Drum + (b.Drum - a.Drum) * t,
            Limp = a.Limp + (b.Limp - a.Limp) * t, Loose = a.Loose + (b.Loose - a.Loose) * t
        };
    }

    /// <summary>
    /// The Hands' moves. Five walk on their fingertips and the sixth feels the air over them. Before they strike the two leading ones
    /// come up off the floor, at the desk they lie on it and push, and while somebody holds them by the wrist the fingers give up one at a time.
    /// </summary>
    public static class CastHands
    {
        public const int Legs = 5, Raised = 5; public const float Cycle = .62f;
        private static readonly float[] Step = { 0f, .4f, .8f, .2f, .6f }; // the order the five come down in: never two neighbours at once

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static float Smooth(float t) { t = Math.Clamp(t, 0f, 1f); return t * t * (3f - 2f * t); }

        /// <summary>The look that belongs to what they are doing. time: seconds since that began; drawn: 0 to 1, how far a pull has got.</summary>
        public static HandsStance Of(string act, float time, bool moving, float drawn = 0f)
        {
            var s = new HandsStance { Drum = moving ? .25f : 1f };
            switch (act)
            {
                case "wind":
                    var up = new HandsStance { Core = V(0f, .14f, -.10f), Front = V(0f, .72f, .06f), Up = V(0f, .12f, -.22f), Curl = -18f };
                    return HandsStance.Mix(s, up, Smooth(time / .22f));
                case "press": // both leading hands flat on the desk, leaning their weight into it
                    s.Core = V(0f, .10f, .10f); s.Front = V(0f, .70f, .08f); s.Up = V(0f, -.34f, .30f); s.Flat = 1f; s.Drum = 0f; return s;
                case "flee": s.Core = V(0f, -.13f, 0f); s.Up = V(0f, -.62f, -.46f); s.Curl = 14f; s.Drum = 0f; return s;
                case "hurt":
                case "dizzy": s.Core = V(0f, -.26f, -.08f); s.Up = V(.34f, -.96f, -.30f); s.Curl = 34f; s.Drum = 0f; s.Limp = 1f; return s;
                case "open": s.Core = V(0f, -.20f, -.16f); s.Front = V(0f, .42f, .10f); s.Up = V(0f, -.16f, -.56f); s.Curl = -26f; s.Drum = 0f; return s;
                case "miss": s.Core = V(0f, -.24f, .22f); s.Front = V(0f, .02f, .24f); s.Up = V(0f, -.90f, .52f); s.Flat = 1f; s.Drum = 0f; s.Limp = .6f; return s;
                case "tug": // hauled along on the other three, the raised arm going with whatever is being pulled
                    var t = Smooth(drawn);
                    s.Core = V(0f, -.10f + .06f * t, -.14f + .34f * t); s.Front = V(0f, .06f, .20f * t); s.Up = V(0f, -.30f * t, -.12f + .66f * t); s.Curl = 22f; s.Drum = 0f; s.Loose = Math.Clamp(drawn, 0f, 1f); return s;
                default: return s;
            }
        }

        /// <summary>Blows have it off its balance. much: 0 to 1, at 1 it goes over. The knot swings back, the leading hands leave the floor and the raised one flails.</summary>
        public static HandsStance Reeling(HandsStance s, float much, float time)
        {
            var t = Math.Clamp(much, 0f, 1f); var wobble = MathF.Sin(time * 9f) * t;
            s.Core += V(.12f * wobble, -.09f * t, -.17f * t); s.Front += V(0f, .30f * t, -.05f * t); s.Up += V(.34f * wobble, -.14f * t, -.30f * t); s.Curl -= 24f * t; s.Drum *= 1f - t; return s;
        }

        /// <summary>
        /// Puts the body into a look. walked: metres covered so far; speed: metres a second; beat: 0 to 1 within the pulse of the fight.
        /// Returns which of the five walking hands carry weight, one bit each.
        /// </summary>
        public static int Pose(CastPose pose, in HandsStance s, float walked, float speed, float beat, float time)
        {
            var rig = pose.Rig; var moving = speed > .12f; var down = 0;
            var core = rig["core"]; var rest = rig.Heads[core];
            var bob = moving ? .022f * MathF.Sin(walked / Cycle * MathF.PI * 10f) : .014f * MathF.Sin(time * 1.7f);
            pose.Rest(s.Core + V(0f, bob, 0f));
            pose.Local[core] = CastPose.About(Vector3.UnitY, moving ? 5f * MathF.Sin(walked / Cycle * MathF.PI * 2f) : 4f * MathF.Sin(time * .6f));
            var kick = MathF.Max(0f, 1f - beat * 4f);
            pose.Solve();

            var finger = 0;
            for (var i = 0; i < Legs; i++)
            {
                int arm = rig["arm" + i], mid = rig["mid" + i], wrist = rig["wrist" + i];
                var out_ = rig.Heads[wrist] - rest; out_.Y = 0f; out_ = Vector3.Normalize(out_);
                var (ahead, lifted, planted) = moving ? CastGait.Foot(walked, Cycle, Step[i], .66f, .15f) : (0f, 0f, true);
                var lead = i < 2; var target = rig.Heads[wrist] + V(0f, lifted, ahead);
                if (lead) target += s.Front + (s.Flat > 0f ? V(-out_.X * .28f * s.Flat, 0f, 0f) : Vector3.Zero);
                if (s.Limp > 0f) target += out_ * .14f * s.Limp;
                if (lead && s.Front.Y > .2f) planted = false;
                if (planted) down |= 1 << i;
                pose.Reach(arm, mid, wrist, target, Vector3.UnitY + out_ * .35f);
                var side = Vector3.Normalize(Vector3.Cross(out_, Vector3.UnitY));
                pose.Hold(wrist, CastPose.About(side, lifted > 0f ? -34f * MathF.Min(1f, lifted / .15f) : 0f));
                foreach (var letter in "abcd")
                {
                    var bone = rig[letter.ToString() + i];
                    // one after another, going round: a finger that has let go points out and up
                    var loose = Smooth((s.Loose - finger / 24f) * 7f); finger++;
                    var degrees = -s.Curl * (1f - loose) + 38f * loose + (lead ? 30f * s.Flat * (1f + .5f * kick) : 0f) - (lifted > 0f ? 25f : 0f);
                    pose.Local[bone] = CastPose.About(side, degrees);
                    pose.Solve(bone);
                }
            }

            int armUp = rig["arm" + Raised], midUp = rig["mid" + Raised], wristUp = rig["wrist" + Raised];
            var sway = V(.05f * MathF.Sin(time * .9f), .025f * MathF.Sin(time * 1.6f), .05f * MathF.Sin(time * .7f)) * (1f - s.Limp);
            pose.Reach(armUp, midUp, wristUp, rig.Heads[wristUp] + s.Core + s.Up + sway, V(0f, .2f, -1f));
            pose.Hold(wristUp, CastPose.About(Vector3.UnitX, 16f * s.Drum * MathF.Sin(time * 1.6f) + 70f * s.Limp) * CastPose.About(Vector3.UnitY, 22f * s.Drum * MathF.Sin(time * .9f)));
            var n = 0;
            foreach (var letter in "abcd")
            {
                var bone = rig[letter.ToString() + Raised];
                var tap = MathF.Max(0f, MathF.Sin((beat * 2f - n * .22f) * MathF.PI * 2f)); n++;
                pose.Local[bone] = CastPose.About(Vector3.UnitX, 62f * s.Drum * tap + 40f * s.Limp - s.Curl * .4f);
                pose.Solve(bone);
            }
            return down;
        }
    }
}
