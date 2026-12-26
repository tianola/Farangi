using System;
using System.Numerics;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// How the people of the hanging town stand and move. No meter and no message: the stance is in the shoulders, the hands
    /// and where they look. The six who come back love the player and so does the man of the coffee house, Argyro was waiting,
    /// the lender keeps count, the man from the landing stage hates them and his daughter does not care.
    /// </summary>
    public static class CastPerson
    {
        public static readonly string[] Who = { "lamper", "singer", "cook", "postman", "tailor", "roper", "argyro", "keeper", "lender", "carrier", "daughter" };
        public static bool Returns(string who) => Array.IndexOf(Who, who) < 6;
        public static bool Loves(string who) => Returns(who) || who == "keeper";
        /// <summary>The town breathes together, in and out every four seconds. -1 to 1. Whoever is troubled has lost the time.</summary>
        public static float Breath(float seconds, string who = null) => who == "carrier" ? MathF.Sin(seconds * 2.6f) * (.6f + .4f * MathF.Sin(seconds * .9f)) : MathF.Sin(seconds * MathF.PI * .5f);
        public const float NoticeFrom = 7f, TouchFrom = 1.9f, TenFrom = 22f * 60f, TenTo = 22f * 60f + 3f;

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static float Smooth(float t) { t = Math.Clamp(t, 0f, 1f); return t * t * (3f - 2f * t); }
        private static float Pulse(float t, float from, float to, float ease) => Smooth((t - from) / ease) * (1f - Smooth((t - to + ease) / ease));

        /// <summary>Whether the clock, in minutes of the day, is at the hour when the hands close.</summary>
        public static bool TenOClock(float clock) { var m = clock % 1440f; return m >= TenFrom && m < TenTo; }

        /// <param name="player">Where the player stands, as seen from the figure: x right, y up, z forward.</param>
        /// <param name="near">Seconds the player has been within reach, 0 when they are not.</param>
        /// <param name="grip">0 to 1: how far the ten o'clock hands have closed.</param>
        /// <param name="air">Seconds on the town's clock, the same for everybody; the figure's own time when not given.</param>
        public static void Pose(CastPose pose, string who, float time, Vector3 player, float near, float grip, float air = float.NaN)
        {
            var rig = pose.Rig; int B(string name) => rig[name];
            var flat = MathF.Sqrt(player.X * player.X + player.Z * player.Z);
            var waited = who == "argyro"; var indifferent = who == "daughter";
            var aware = Smooth((NoticeFrom + (waited ? 6f : 0f) - flat) / 2.5f);
            var close = Smooth((TouchFrom - flat) / .5f);
            var angle = flat > .05f ? MathF.Atan2(player.X, player.Z) * 180f / MathF.PI : 0f;
            var turn = Math.Clamp(angle, -75f, 75f) * (indifferent ? 0f : aware);

            var breath = Breath(float.IsNaN(air) ? time : air, who);
            var hips = V(0f, .004f * breath, 0f); float lean = 0f, sway = 0f, yaw = turn * .65f, nod = 0f, tilt = 0f, claw = 6f, heel = 0f;
            var arm = Vector3.Distance(rig.Heads[B("shoulderL")], rig.Heads[B("elbowL")]) + Vector3.Distance(rig.Heads[B("elbowL")], rig.Heads[B("wristL")]);
            Vector3 Hang(float side, float outward, float up, float ahead) => rig.Heads[B(side < 0 ? "shoulderL" : "shoulderR")] + V(side * outward, up, ahead) * arm;
            var left = Hang(-1f, .22f, -.95f, .06f); var right = Hang(1f, .22f, -.95f, .06f);
            var holdR = false; // whether the right hand keeps what it carries upright
            var tuck = 0f; // the right elbow goes down under the hand, not out to the side
            var belly = rig.Heads[B("hips")].Y;

            switch (who)
            {
                case "lamper":
                {
                    right = Hang(1f, .30f, -.60f, .50f); holdR = true;
                    var t = time % 7f; var counting = Pulse(t, .5f, 4.6f, .4f) * (1f - close); var jab = MathF.Max(0f, MathF.Sin((t - .5f) * MathF.PI * 2f / 1.1f));
                    left = Vector3.Lerp(left, Hang(-1f, .25f + .12f * MathF.Floor(t / 1.1f) % .5f, -.05f, .72f + .16f * jab), counting);
                    nod = -10f * counting; claw = 6f + 30f * counting; break;
                }
                case "singer":
                    lean = -7f; nod = -13f; sway = 3.2f * MathF.Sin(time * .7f); tilt = 5f * MathF.Sin(time * .7f + 1f);
                    left = Hang(-1f, .62f, -.45f + .12f * MathF.Sin(time * 1.4f), -.45f); claw = -18f; break;
                case "cook":
                {
                    right = Hang(1f, .20f, -.66f, .52f); right += V(.04f * MathF.Cos(time * 1.3f), 0f, .04f * MathF.Sin(time * 1.3f)); holdR = true;
                    // wipes both hands on the apron before touching anyone
                    var wipe = close * (1f - Smooth((near - 1.3f) / .25f));
                    var rub = .05f * MathF.Sin(time * 11f);
                    left = Vector3.Lerp(left, V(-.07f, belly + .05f + rub, .34f), wipe); right = Vector3.Lerp(right, V(.07f, belly + .05f - rub, .34f), wipe);
                    if (wipe > .5f) holdR = false; break;
                }
                case "postman":
                {
                    // on the toes, never still, reading the numbers over the doors
                    var step = MathF.Sin(time * 5.2f) * (1f - .7f * close);
                    heel = .045f; hips += V(.014f * step, .035f + .010f * MathF.Abs(step), 0f);
                    var door = MathF.Floor(time / 1.7f) % 3f - 1f;
                    yaw = turn * .65f + 45f * door * (1f - aware); nod = -16f * (1f - aware);
                    right = Hang(1f, .12f, -.72f, .28f); break;
                }
                case "tailor":
                    lean = 7f; nod = 10f * (1f - close); claw = 34f;
                    left = Hang(-1f, -.10f, -.52f, .46f); right = Hang(1f, -.10f, -.56f + .03f * MathF.Sin(time * 2.3f), .48f); break;
                case "roper":
                    lean = -4f; claw = -8f;
                    var work = MathF.Sin(time * 1.1f);
                    left = Hang(-1f, .02f, -.62f + .05f * work, .52f); right = Hang(1f, .02f, -.62f - .05f * work, .52f); break;
                case "keeper":
                {
                    // two cups in one hand; the other draws a chair out before you get there
                    left = Hang(-1f, .10f, -.55f, .50f);
                    var chair = aware * (1f - close);
                    right = Vector3.Lerp(Hang(1f, .22f, -.95f, .06f), Hang(1f, .55f, -.70f, .55f - .25f * aware), chair);
                    lean = 5f * chair; claw = 6f + 40f * chair; nod = 6f * aware; break;
                }
                case "lender":
                {
                    lean = -3f; nod = 8f;
                    left = Hang(-1f, .06f, -.56f, .34f);
                    // the thumb goes over the other fingers, one a beat
                    var count = MathF.Max(0f, MathF.Sin(time * 4.2f));
                    right = Hang(1f, -.08f, -.55f, .42f) + V(-.02f * count, .012f * count, 0f); claw = 14f + 30f * count; break;
                }
                case "carrier":
                {
                    // still walks as if she were on his shoulders: the free hand goes up for an ankle that is not there
                    sway = 3f + 2f * MathF.Sin(time * 1.3f); lean = 5f;
                    left = Hang(-1f, .08f, -.66f, .16f);
                    var up = Pulse(time % 6f, 1f, 4.5f, .7f);
                    right = Vector3.Lerp(right, rig.Heads[B("shoulderR")] + V(-.04f, -.02f, .22f), up); tuck = up; claw = 6f + 55f * up;
                    nod = 5f; break;
                }
                case "daughter":
                {
                    // half a second on "good morning", then the eyes are elsewhere
                    left = Hang(-1f, .24f, -.94f, .04f); right = Hang(1f, .24f, -.94f, .04f); claw = 62f;
                    yaw = Math.Clamp(angle, -60f, 60f) * close * (1f - Smooth((near - .5f) / .2f)) - 20f * aware * Smooth((near - .5f) / .2f); break;
                }
                default: // argyro: one bad knee, and it is worse when she worries about you
                {
                    var worry = 1f + 1.3f * close; var shift = Smooth(MathF.Sin(time * .9f) * 1.6f + .5f);
                    hips += V(.045f * shift, -.028f * shift * worry, 0f); sway = -3.5f * shift * worry;
                    lean = 6f + 5f * close; left = Hang(-1f, .30f, -.86f, .22f); right = Hang(1f, .25f, -.70f, .44f); holdR = true;
                    // she was waiting: the basket goes out before anyone asks, and she watches how you step
                    left = Vector3.Lerp(left, Hang(-1f, .05f, -.42f, .80f), close);
                    nod = 30f * aware; break;
                }
            }

            // somebody who loves you leans in and takes you by the elbow
            var reach = !Loves(who) ? 0f : close * Smooth((near - (who == "cook" ? 1.6f : .6f)) / .5f);
            if (reach > 0f)
            {
                lean += 9f * reach; tilt += 11f * reach;
                var height = who == "tailor" ? 1.38f : 1.05f; // the tailor measures the shoulder while talking
                var away = V(player.X, 0f, player.Z); if (away.LengthSquared() > 1e-4f) away = Vector3.Normalize(away);
                var at = player + V(0f, height, 0f) - away * .22f;
                if (at.X < 0f && who != "keeper") left = Vector3.Lerp(left, at, reach); else { right = Vector3.Lerp(right, at, reach); holdR = false; }
            }
            // the roper looks at your hands and never at your face
            if (who == "roper") nod = 22f * aware;

            if (grip > 0f && Returns(who))
            {
                left = Vector3.Lerp(left, Hang(-1f, -.14f, -.30f, .55f), grip); right = Vector3.Lerp(right, Hang(1f, -.14f, -.52f, .55f), grip);
                claw = claw + (80f - claw) * grip; if (grip > .3f) holdR = false;
            }

            pose.Rest(hips);
            pose.Local[B("hips")] = CastPose.About(Vector3.UnitX, lean * .3f) * CastPose.About(Vector3.UnitZ, sway);
            pose.Local[B("spine")] = CastPose.About(Vector3.UnitX, lean * .35f) * CastPose.About(Vector3.UnitY, turn * .15f) * CastPose.About(Vector3.UnitZ, -sway * .6f);
            pose.Local[B("chest")] = CastPose.About(Vector3.UnitX, lean * .35f + .8f * breath) * CastPose.About(Vector3.UnitY, turn * .2f) * CastPose.About(Vector3.UnitZ, -sway * .3f);
            pose.Solve();
            pose.Hold(B("head"), CastPose.About(Vector3.UnitY, yaw + turn * .35f) * CastPose.About(Vector3.UnitX, nod) * CastPose.About(Vector3.UnitZ, tilt));

            foreach (var (side, sign, hand) in new[] { ("L", -1f, left), ("R", 1f, right) })
            {
                pose.Reach(B("thigh" + side), B("knee" + side), B("ankle" + side), rig.Heads[B("ankle" + side)] + V(0f, heel, 0f), V(sign * .1f, 0f, 1f));
                pose.Hold(B("ankle" + side), CastPose.About(Vector3.UnitX, heel * 620f));
                if (heel > 0f) pose.Hold(B("toe" + side), Quaternion.Identity);
                pose.Reach(B("shoulder" + side), B("elbow" + side), B("wrist" + side), hand, Vector3.Lerp(V(sign, -.3f, -.8f), V(.15f, -1f, .2f), side == "R" ? tuck : 0f));
                if (side == "R" && holdR) pose.Hold(B("wristR"), Quaternion.Identity);
                pose.Local[B("fingers" + side)] = CastPose.About(Vector3.UnitX, -claw);
                pose.Solve(B("wrist" + side));
            }
        }
    }
}
