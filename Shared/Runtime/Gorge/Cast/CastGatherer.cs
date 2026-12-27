using System;
using System.Numerics;

namespace StorybookFarm.Gorge
{
    /// <summary>What the Gatherer is trying to look like. Numbers only, so that one look can flow into the next.</summary>
    public struct GathererStance
    {
        public Vector3 Hips, HandL, HandR, FootL, FootR; // hips: moved from where they rest. hands and feet: wrists and ankles in the figure's own space
        public float Lean, Neck, Nod, Tilt, Ribs, Claw, Swell; // degrees; Swell: the size of the heart

        public static GathererStance Mix(in GathererStance a, in GathererStance b, float t) => new GathererStance
        {
            Hips = Vector3.Lerp(a.Hips, b.Hips, t), HandL = Vector3.Lerp(a.HandL, b.HandL, t), HandR = Vector3.Lerp(a.HandR, b.HandR, t),
            FootL = Vector3.Lerp(a.FootL, b.FootL, t), FootR = Vector3.Lerp(a.FootR, b.FootR, t),
            Lean = a.Lean + (b.Lean - a.Lean) * t, Neck = a.Neck + (b.Neck - a.Neck) * t, Nod = a.Nod + (b.Nod - a.Nod) * t, Tilt = a.Tilt + (b.Tilt - a.Tilt) * t,
            Ribs = a.Ribs + (b.Ribs - a.Ribs) * t, Claw = a.Claw + (b.Claw - a.Claw) * t, Swell = a.Swell + (b.Swell - a.Swell) * t
        };
    }

    /// <summary>
    /// The Gatherer's moves. It shows what the rules say in the outline of the body alone: at work it is a low heap,
    /// listening it stops with one hand off the ground, before it reaches out it is twice as tall and twice as wide.
    /// </summary>
    public static class CastGatherer
    {
        public const float RunFrom = 2.2f, Walk = 1.1f, Run = 2.1f; // speed where the gallop starts, and the length of one cycle of each gait
        private static readonly Vector3 FootL = new Vector3(-.19f, .15f, -.09f), FootR = new Vector3(.19f, .15f, -.09f);

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static float Smooth(float t) { t = Math.Clamp(t, 0f, 1f); return t * t * (3f - 2f * t); }

        /// <summary>The look that belongs to what it is doing. time: seconds since that began.</summary>
        public static GathererStance Of(string act, float time, bool moving)
        {
            var low = new GathererStance { Hips = V(0f, -.12f, -.04f), Lean = 44f, Neck = -14f, Nod = -18f, HandL = V(-.34f, .25f, .50f), HandR = V(.34f, .25f, .50f), FootL = FootL, FootR = FootR, Claw = 8f, Swell = 1f };
            switch (act)
            {
                case "listen": // everything stops; one hand stays in the air and the head lies over on its side
                    low.Lean = 24f; low.Hips = V(0f, -.06f, -.06f); low.Tilt = 34f; low.Nod = -4f; low.Neck = -2f; low.HandR = V(.42f, .98f, .40f); low.Claw = -20f; return low;
                case "wind": // the warning: up on its legs, arms as high and as wide as they go
                    var up = new GathererStance { Hips = V(0f, .10f, -.06f), Lean = -12f, Neck = 6f, Nod = 16f, HandL = V(-.98f, 2.08f, .22f), HandR = V(.98f, 2.08f, .22f), FootL = FootL + V(-.08f, 0f, .08f), FootR = FootR + V(.08f, 0f, .08f), Ribs = 22f, Claw = -34f, Swell = 1.12f };
                    return GathererStance.Mix(low, up, Smooth(time / .22f));
                case "tug": // leans against whoever pulls: hips far back, heels dug in
                    low.Hips = V(0f, -.16f, -.26f); low.Lean = -4f; low.Neck = 24f; low.Nod = -10f; low.HandL = V(-.17f, .98f, .66f); low.HandR = V(.17f, .90f, .70f); low.FootL = FootL + V(-.05f, 0f, .30f); low.FootR = FootR + V(.05f, 0f, .12f); low.Ribs = 30f; low.Claw = 46f; return low;
                case "open": // thrown back with the shutters wide: the heart is there to be taken
                    var open = new GathererStance { Hips = V(0f, -.22f, -.02f), Lean = -30f, Neck = -26f, Nod = -34f, Tilt = 12f, HandL = V(-.80f, .46f, -.30f), HandR = V(.80f, .46f, -.30f), FootL = FootL + V(-.10f, 0f, .14f), FootR = FootR + V(.10f, 0f, .02f), Ribs = 108f, Claw = -10f, Swell = 1.38f };
                    return GathererStance.Mix(low, open, Smooth(time / .18f));
                case "hurt":
                    low.Hips = V(0f, -.05f, -.22f); low.Lean = 4f; low.Neck = -16f; low.Nod = -22f; low.Tilt = -26f; low.HandL = V(-.22f, 1.22f, .34f); low.HandR = V(.40f, .80f, .20f); low.Ribs = 34f; low.Claw = 40f; return low;
                case "miss": // reached for somebody who was not there, and went on its face
                    low.Hips = V(0f, -.26f, .14f); low.Lean = 74f; low.Neck = -30f; low.Nod = -30f; low.HandL = V(-.42f, .24f, 1.08f); low.HandR = V(.28f, .24f, .98f); low.Claw = -18f; return low;
                default: // at work, coming, fleeing: low on all four
                    if (!moving && time > 0f)
                    {
                        var turn = time % 4.8f; var hand = Smooth((turn % 2.4f - .5f) / .4f) * (1f - Smooth((turn % 2.4f - 1.5f) / .4f));
                        var held = V(.13f, .80f, .52f); // something small, held up to the eyes
                        if (turn < 2.4f) low.HandL = Vector3.Lerp(low.HandL, held * V(-1f, 1f, 1f), hand); else low.HandR = Vector3.Lerp(low.HandR, held, hand);
                        low.Nod += 14f * hand; low.Tilt = 9f * hand * (turn < 2.4f ? -1f : 1f); low.Claw += 40f * hand;
                    }
                    return low;
            }
        }

        /// <summary>
        /// Somebody has hold of the thread in its chest. drawn: 0 when they have just taken hold, 1 when the thing is all but out;
        /// speed: metres a second it is coming out, below zero while the Gatherer wins it back.
        /// </summary>
        public static GathererStance Tugged(float drawn, float speed, float time)
        {
            var dug = Of("tug", 0f, false);
            // hauled along: chest first, ribs prised open, one heel skidding and both hands on what is leaving it
            var hauled = dug; hauled.Hips = V(0f, -.24f, -.12f); hauled.Lean = 32f; hauled.Neck = 6f; hauled.Nod = -30f; hauled.Tilt = 10f;
            hauled.HandL = V(-.12f, .84f, .56f); hauled.HandR = V(.12f, .76f, .60f); hauled.FootL = FootL + V(-.06f, 0f, .46f); hauled.FootR = FootR + V(.07f, 0f, -.08f); hauled.Ribs = 76f; hauled.Claw = 62f; hauled.Swell = 1.3f;
            var s = GathererStance.Mix(dug, hauled, Smooth(drawn));
            var winning = Math.Clamp(-speed * 2f, 0f, 1f); s.Lean -= 12f * winning; s.Hips.Z -= .06f * winning; s.Ribs -= 14f * winning;
            var strain = .35f + Math.Clamp(drawn, 0f, 1f); s.Hips.X += .016f * strain * MathF.Sin(time * 23f); s.Tilt += 6f * strain * MathF.Sin(time * 7.3f);
            return s;
        }

        /// <summary>The thing has come out. It is thrown back, then folds over the place where it was. time: seconds since.</summary>
        public static GathererStance Lost(float time)
        {
            var flung = Of("tug", 0f, false); flung.Hips = V(0f, -.04f, -.32f); flung.Lean = -26f; flung.Neck = -10f; flung.Nod = 22f; flung.HandL = V(-.76f, 1.34f, .02f); flung.HandR = V(.70f, 1.12f, -.10f); flung.FootL = FootL + V(-.08f, 0f, .24f); flung.Ribs = 96f; flung.Claw = -30f; flung.Swell = .8f;
            var empty = flung; empty.Hips = V(0f, -.28f, -.14f); empty.Lean = 46f; empty.Neck = -24f; empty.Nod = -36f; empty.Tilt = -14f; empty.HandL = V(-.06f, .58f, .34f); empty.HandR = V(.07f, .54f, .36f); empty.FootL = FootL; empty.Ribs = 2f; empty.Claw = 54f; empty.Swell = .62f;
            return GathererStance.Mix(flung, empty, Smooth((time - .3f) / .45f));
        }

        /// <summary>Blows have it off its balance. much: 0 to 1, at 1 it goes over. It rears back, catches itself on one heel and throws its arms out.</summary>
        public static GathererStance Reeling(GathererStance s, float much, float time)
        {
            var t = Math.Clamp(much, 0f, 1f); var wobble = MathF.Sin(time * 8.5f) * t;
            s.Hips += V(.09f * wobble, -.10f * t, -.20f * t); s.Lean -= 30f * t; s.Nod -= 14f * t; s.Tilt += 15f * wobble;
            s.HandL = Vector3.Lerp(s.HandL, V(-.82f, 1.05f + .20f * wobble, .12f), t); s.HandR = Vector3.Lerp(s.HandR, V(.82f, 1.05f - .20f * wobble, .02f), t);
            s.FootR += V(.06f * t, 0f, -.26f * t); s.Claw -= 34f * t; return s;
        }

        /// <summary>
        /// Puts the body into a look. walked: metres covered so far; speed: metres a second; beat: 0 to 1 within the pulse of the fight.
        /// Returns which of the four limbs carry weight, one bit each: left foot, left hand, right foot, right hand.
        /// </summary>
        public static int Pose(CastPose pose, in GathererStance s, float walked, float speed, float beat, float time)
        {
            var rig = pose.Rig; var moving = speed > .12f; var run = Smooth((speed - RunFrom + .4f) / .8f); var cycle = Walk + (Run - Walk) * run;
            var planted = .66f - .28f * run; var lift = .13f + .12f * run;
            (float ahead, float up, bool down) Limb(float walkAt, float runAt) => moving ? CastGait.Foot(walked, cycle, walkAt + (runAt - walkAt) * run, planted, lift) : (0f, 0f, true);
            var fl = Limb(0f, 0f); var hl = Limb(.25f, .48f); var fr = Limb(.5f, .88f); var hr = Limb(.75f, .36f);

            // a gallop throws the back up and down once each cycle, a walk rocks it from side to side
            var phase = walked / cycle * MathF.PI * 2f;
            var bob = moving ? (1f - run) * .018f * MathF.Sin(phase * 2f) + run * .075f * MathF.Sin(phase - .6f) : .008f * MathF.Sin(time * 1.9f);
            var sway = moving ? (1f - run) * 4.5f * MathF.Sin(phase) : 0f;
            var arch = moving ? run * 13f * MathF.Sin(phase + .9f) : 1.6f * MathF.Sin(time * 1.9f);

            pose.Rest(s.Hips + V(0f, bob - run * .04f, 0f));
            int B(string name) => rig[name];
            var hips = B("hips"); var lean = s.Lean + run * 9f;
            pose.Local[hips] = CastPose.About(Vector3.UnitX, lean * .42f) * CastPose.About(Vector3.UnitZ, sway);
            pose.Local[B("spine")] = CastPose.About(Vector3.UnitX, lean * .28f + arch * .5f) * CastPose.About(Vector3.UnitZ, -sway * .6f);
            pose.Local[B("chest")] = CastPose.About(Vector3.UnitX, lean * .30f - arch) * CastPose.About(Vector3.UnitY, -sway);
            pose.Local[B("neck")] = CastPose.About(Vector3.UnitX, -s.Neck);
            var kick = MathF.Max(0f, 1f - beat * 4f) + .6f * MathF.Max(0f, 1f - MathF.Abs(beat - .3f) * 7f); // two knocks, like a heart
            pose.Size[B("heart")] = s.Swell * (1f + .16f * kick);
            pose.Local[B("ribL")] = CastPose.About(Vector3.UnitY, -(s.Ribs + kick * 3f));
            pose.Local[B("ribR")] = CastPose.About(Vector3.UnitY, s.Ribs + kick * 3f);
            pose.Solve();
            // the head keeps looking where the figure looks, however the back is bent
            pose.Hold(B("head"), CastPose.About(Vector3.UnitZ, s.Tilt) * CastPose.About(Vector3.UnitX, -s.Nod + (moving ? run * 4f * MathF.Sin(phase) : 0f)));

            // galloping, the hands land far ahead and the feet come in under the body
            var reach = run * .16f;
            foreach (var (side, foot, hand, footAt, handAt, out_) in new[] { ("L", fl, hl, s.FootL, s.HandL, -1f), ("R", fr, hr, s.FootR, s.HandR, 1f) })
            {
                pose.Reach(B("thigh" + side), B("knee" + side), B("ankle" + side), footAt + V(0f, foot.up, foot.ahead + run * .05f), V(out_ * .25f, 0f, 1f));
                pose.Hold(B("ankle" + side), CastPose.About(Vector3.UnitX, foot.down ? 0f : 38f * MathF.Min(1f, foot.up / lift)));
                pose.Reach(B("shoulder" + side), B("elbow" + side), B("wrist" + side), handAt + V(0f, hand.up, hand.ahead + reach), V(out_ * 1f, -.1f, -.55f));
                var flat = handAt.Y < .3f ? 1f : 0f; // on the ground the hand lies flat, in the air it follows the arm
                if (flat > 0f) pose.Hold(B("wrist" + side), CastPose.About(Vector3.UnitX, hand.down ? 0f : -30f * MathF.Min(1f, hand.up / lift)));
                pose.Local[B("fingers" + side)] = CastPose.About(Vector3.UnitX, s.Claw + (hand.down ? 0f : 34f * MathF.Min(1f, hand.up / lift)));
                pose.Solve(B("wrist" + side));
            }
            return (fl.down ? 1 : 0) | (hl.down ? 2 : 0) | (fr.down ? 4 : 0) | (hr.down ? 8 : 0);
        }
    }
}
