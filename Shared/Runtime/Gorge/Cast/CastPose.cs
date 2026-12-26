using System;
using System.Numerics;

namespace StorybookFarm.Gorge
{
    /// <summary>How a figure stands at one moment: a turn for every bone and where that leaves them.</summary>
    public sealed class CastPose
    {
        public readonly CastRig Rig; public readonly Quaternion[] Local, Turn; public readonly Vector3[] At; public readonly float[] Size;

        public CastPose(CastRig rig)
        {
            Rig = rig; Local = new Quaternion[rig.Count]; Turn = new Quaternion[rig.Count]; At = new Vector3[rig.Count]; Size = new float[rig.Count];
            Rest(Vector3.Zero);
        }

        public void Rest(Vector3 rootMoved)
        {
            for (var i = 0; i < Rig.Count; i++) { Local[i] = Quaternion.Identity; Size[i] = 1f; }
            At[0] = Rig.Heads[0] + rootMoved; Solve();
        }

        /// <summary>Carries the local turns down the tree. Parents come before their children.</summary>
        public void Solve(int from = 0)
        {
            for (var i = from; i < Rig.Count; i++)
            {
                var p = Rig.Parents[i];
                if (p < 0) { Turn[i] = Local[i]; continue; }
                Turn[i] = Quaternion.Normalize(Turn[p] * Local[i]);
                At[i] = At[p] + Vector3.Transform((Rig.Heads[i] - Rig.Heads[p]) * Size[p], Turn[p]);
            }
        }

        public static Quaternion About(Vector3 axis, float degrees) => Quaternion.CreateFromAxisAngle(axis, degrees * MathF.PI / 180f);

        /// <summary>The shortest turn that takes one direction to another.</summary>
        public static Quaternion Between(Vector3 from, Vector3 to)
        {
            from = Vector3.Normalize(from); to = Vector3.Normalize(to); var d = Vector3.Dot(from, to);
            if (d > .99999f) return Quaternion.Identity;
            if (d < -.99999f) return Quaternion.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(from, MathF.Abs(from.X) < .9f ? Vector3.UnitX : Vector3.UnitY)), MathF.PI);
            var c = Vector3.Cross(from, to);
            return Quaternion.Normalize(new Quaternion(c.X, c.Y, c.Z, 1f + d));
        }

        /// <summary>
        /// Bends an arm or a leg so that its end comes to the target. The joint points towards the pole.
        /// A target out of reach leaves the limb stretched towards it.
        /// </summary>
        public void Reach(int upper, int lower, int end, Vector3 target, Vector3 pole)
        {
            var root = At[upper]; var first = Rig.Heads[lower] - Rig.Heads[upper]; var second = Rig.Heads[end] - Rig.Heads[lower];
            float a = first.Length(), b = second.Length();
            var line = target - root; var far = Math.Clamp(line.Length(), MathF.Abs(a - b) + .001f, a + b - .001f);
            var along = line.LengthSquared() > 1e-8f ? Vector3.Normalize(line) : -Vector3.UnitY;
            var side = pole - along * Vector3.Dot(pole, along);
            side = side.LengthSquared() > 1e-8f ? Vector3.Normalize(side) : Vector3.UnitZ;
            var near = (a * a - b * b + far * far) / (2f * far);
            var joint = root + along * near + side * MathF.Sqrt(MathF.Max(0f, a * a - near * near));

            var above = Turn[Rig.Parents[upper]];
            var turnUpper = Quaternion.Normalize(Between(Vector3.Transform(first, above), joint - root) * above);
            var turnLower = Quaternion.Normalize(Between(Vector3.Transform(second, turnUpper), root + along * far - joint) * turnUpper);
            Local[upper] = Quaternion.Normalize(Quaternion.Inverse(above) * turnUpper);
            Local[lower] = Quaternion.Normalize(Quaternion.Inverse(turnUpper) * turnLower);
            Solve(upper);
        }

        /// <summary>Sets a bone's turn as seen from the figure, whatever its parents do.</summary>
        public void Hold(int bone, Quaternion turn)
        {
            Local[bone] = Quaternion.Normalize(Quaternion.Inverse(Turn[Rig.Parents[bone]]) * turn);
            Solve(bone);
        }

        /// <summary>The twelve numbers, row by row, that carry a resting point of this bone to where it is now.</summary>
        public void Matrix(int bone, float[] into, int at)
        {
            var m = Matrix4x4.CreateTranslation(-Rig.Heads[bone]) * Matrix4x4.CreateScale(Size[bone]) * Matrix4x4.CreateFromQuaternion(Turn[bone]) * Matrix4x4.CreateTranslation(At[bone]);
            into[at] = m.M11; into[at + 1] = m.M21; into[at + 2] = m.M31; into[at + 3] = m.M41;
            into[at + 4] = m.M12; into[at + 5] = m.M22; into[at + 6] = m.M32; into[at + 7] = m.M42;
            into[at + 8] = m.M13; into[at + 9] = m.M23; into[at + 10] = m.M33; into[at + 11] = m.M43;
        }
    }

    /// <summary>One foot's share of a walk, told by the distance walked and not by the clock, so that a planted foot stays where it is.</summary>
    public static class CastGait
    {
        /// <param name="cycle">Metres the body travels between two landings of the same foot.</param>
        /// <param name="planted">The part of the cycle the foot is on the ground.</param>
        /// <returns>How far ahead of its resting place the foot is, how high, and whether it carries weight.</returns>
        public static (float ahead, float up, bool down) Foot(float walked, float cycle, float offset, float planted, float lift)
        {
            var q = walked / cycle + offset; q -= MathF.Floor(q);
            var stride = planted * cycle;
            if (q < planted) return (stride * (.5f - q / planted), 0f, true);
            var s = (q - planted) / (1f - planted); var eased = s * s * (3f - 2f * s);
            // the swing starts and ends at the speed of the ground, so the foot neither snaps off nor slaps down
            var carry = -(1f - planted) * cycle * s * (1f - s) * (1f - 2f * s);
            return (stride * (eased - .5f) + carry, lift * MathF.Sin(MathF.PI * s), false);
        }
    }
}
