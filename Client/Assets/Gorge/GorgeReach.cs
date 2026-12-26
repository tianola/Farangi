using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>Where hands are in the world while they work a mechanism. The handle, the arm and the rules all take it from here.</summary>
    public static class GorgeReach
    {
        public static readonly Vector3 Centre = new Vector3(0f, 1.08f, .46f); public const float Arm = .34f, Knot = .35f; // the middle of an arm's reach in front of the feet, metres of one reach, and between two knots of a rope

        public static Vector3 V(P3 p) => new Vector3(p.x, p.y, p.z);
        public static Quaternion Turn(Grip g) => Quaternion.Euler(0f, g.Yaw, 0f);

        /// <summary>The right or left hand of a body in Mode.Grip, or null when that hand holds nothing.</summary>
        public static Vector3? Hand(GorgeGame game, Body b, bool left)
        {
            var oar = game.Place.Grip(b.on);
            if (oar?.Kind == Grip.Oar)
            {
                var aim = Quaternion.Euler(0f, game.GripYaw(oar), 0f);
                var hand = new Vector3((left ? -.24f : .24f) + (left ? b.lx : b.hx) * .14f,
                    Centre.y + (left ? b.ly : b.hy) * Arm, Centre.z);
                return V(game.GripAt(oar)) + aim * hand;
            }
            var held = game.Place.Grip(b.on); if (held == null || left && !b.left) return null; var twin = left && held.Twin != null; var g = twin ? game.Place.Grip(held.Twin) : held; var s = game.GripOf(g.Id); if (s == null) return null;
            float x = left ? b.lx : b.hx, y = left ? b.ly : b.hy; if (g.Kind == Grip.Rope) x = 0f; else if (left || !b.loosed) (x, y) = GorgeHand.Handle(g, s.at); return V(game.GripAt(g)) + Turn(g) * (Centre + new Vector3(x * Arm + (left && !twin ? -.07f : 0f), y * Arm, -.03f));
        }

        /// <summary>Puts the moving piece of a handle where the state says it is.</summary>
        public static void Set(Transform moves, Grip g, float at)
        {
            var (x, y) = GorgeHand.Handle(g, at); if (g.Kind == Grip.Crank) { moves.localPosition = Centre; moves.localRotation = Quaternion.Euler(0f, 0f, -at / Grip.Round * 360f); } else moves.localPosition = Centre + (g.Kind == Grip.Rope ? Vector3.down * Mathf.Repeat(at, Knot * 2f) : new Vector3(x * Arm, y * Arm, 0f));
        }
    }
}
