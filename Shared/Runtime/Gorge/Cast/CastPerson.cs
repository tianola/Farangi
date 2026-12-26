using System;
using System.Numerics;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// How the six who come back and Argyro stand and move. No meter and no message: the stance is in the shoulders, the hands
    /// and where they look. The six love the player, Argyro was waiting.
    /// </summary>
    public static class CastPerson
    {
        public static readonly string[] Who = { "lamper", "singer", "cook", "postman", "tailor", "roper", "argyro" };
        public const float NoticeFrom = 7f, TouchFrom = 1.9f, TenFrom = 22f * 60f, TenTo = 22f * 60f + 3f;

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static float Smooth(float t) { t = Math.Clamp(t, 0f, 1f); return t * t * (3f - 2f * t); }
        private static float Pulse(float t, float from, float to, float ease) => Smooth((t - from) / ease) * (1f - Smooth((t - to + ease) / ease));

        /// <summary>Whether the clock, in minutes of the day, is at the hour when the hands close.</summary>
        public static bool TenOClock(float clock) { var m = clock % 1440f; return m >= TenFrom && m < TenTo; }

        /// <param name="player">Where the player stands, as seen from the figure: x right, y up, z forward.</param>
        /// <param name="near">Seconds the player has been within reach, 0 when they are not.</param>
        /// <param name="grip">0 to 1: how far the ten o'clock hands have closed.</param>
        public static void Pose(CastPose pose, string who, float time, Vector3 player, float near, float grip)
        {
            var rig = pose.Rig; int B(string name) => rig[name];
            var flat = MathF.Sqrt(player.X * player.X + player.Z * player.Z);
            var waited = who == "argyro";
            var aware = Smooth((NoticeFrom + (waited ? 6f : 0f) - flat) / 2.5f);
            var close = Smooth((TouchFrom - flat) / .5f);
            var angle = flat > .05f ? MathF.Atan2(player.X, player.Z) * 180f / MathF.PI : 0f;
            var turn = Math.Clamp(angle, -75f, 75f) * aware;

            var breath = MathF.Sin(time * 1.6f + who.Length);
            var hips = V(0f, .004f * breath, 0f); float lean = 0f, sway = 0f, yaw = turn * .65f, nod = 0f, tilt = 0f, claw = 6f, heel = 0f;
            var arm = Vector3.Distance(rig.Heads[B("shoulderL")], rig.Heads[B("elbowL")]) + Vector3.Distance(rig.Heads[B("elbowL")], rig.Heads[B("wristL")]);
            Vector3 Hang(float side, float outward, float up, float ahead) => rig.Heads[B(side < 0 ? "shoulderL" : "shoulderR")] + V(side * outward, up, ahead) * arm;
            var left = Hang(-1f, .22f, -.95f, .06f); var right = Hang(1f, .22f, -.95f, .06f);
            var holdR = false; // whether the right hand keeps what it carries upright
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
            var reach = waited ? 0f : close * Smooth((near - (who == "cook" ? 1.6f : .6f)) / .5f);
            if (reach > 0f)
            {
                lean += 9f * reach; tilt += 11f * reach;
                var height = who == "tailor" ? 1.38f : 1.05f; // the tailor measures the shoulder while talking
                var away = V(player.X, 0f, player.Z); if (away.LengthSquared() > 1e-4f) away = Vector3.Normalize(away);
                var at = player + V(0f, height, 0f) - away * .22f;
                if (at.X < 0f) left = Vector3.Lerp(left, at, reach); else { right = Vector3.Lerp(right, at, reach); holdR = false; }
            }
            // the roper looks at your hands and never at your face
            if (who == "roper") nod = 22f * aware;

            if (grip > 0f && !waited)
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
                pose.Reach(B("shoulder" + side), B("elbow" + side), B("wrist" + side), hand, V(sign, -.3f, -.8f));
                if (side == "R" && holdR) pose.Hold(B("wristR"), Quaternion.Identity);
                pose.Local[B("fingers" + side)] = CastPose.About(Vector3.UnitX, -claw);
                pose.Solve(B("wrist" + side));
            }
        }
    }
}
