using System.Collections.Generic;
using static StorybookFarm.Gorge.GorgeMap;

namespace StorybookFarm.Gorge
{
    public static partial class GorgeMap
    {
        // ---- the hole in the rock ----

        public const string Gate = "gate.heart"; internal const float F = -72f;
        /// <summary>Whether a point is where the music is. The hole lies behind the far cliff, at the height of the fronts.</summary>
        public static bool Party(P3 at) => at.z > 45.5f && at.y < -55f && at.y > -80f;
        /// <summary>The fires at the edge, where nobody bothers anybody.</summary>
        public static bool Camp(P3 at) => at.x > 3f && at.z > 57f && at.z < 72f && at.y < -70f;
        public static readonly P3 Giant = new P3(6f, F, 95f); public static readonly P3[] Crowd = { new P3(-14f, F, 88f), new P3(-22f, F, 82f), new P3(-6f, F, 84f), new P3(-26f, F, 90f), new P3(-18f, F, 68f), new P3(-8f, F, 92f) };
    }

    /// <summary>The hall in the rock where the drum beats that the rope is pulled by.</summary>
    public sealed class RaveLevel : GorgeLevel
    {
        public override string Id => "rave";
        public override int Layer => 2;
        public override bool Apart => true;
        public override IEnumerable<Realm> Realms => new[] { new Realm { Low = new P3(-58f, -73f, 45.5f), High = new P3(20f, -45f, 127f), Soft = 10f } };

        // A cave as long as the town is wide. A wall of boxes at its far end, a floor in front of it, trucks and tents around, and behind the wall what drives it.
        public override void Map(GorgePlace p)
        {
            const string rig = "scaffold"; p.Hole(new P3(-25.6f, -72.05f, 44f), new P3(-12.4f, -60.5f, 53f)); p.Hole(new P3(5.45f, -65.2f, 44f), new P3(7.55f, -60.5f, 47.5f)); p.Hole(new P3(5.45f, -66.2f, 47.4f), new P3(7.55f, -62f, 50.5f)); p.Hole(new P3(-45.6f, -72.05f, 49.9f), new P3(17.6f, -46f, 107.6f)); p.Hole(new P3(-56.6f, -72.05f, 83.4f), new P3(-45f, -66f, 92.6f)); p.Hole(new P3(-15f, -72.05f, 107f), new P3(-13f, -66f, 114.5f), Gate, 1); p.Hole(new P3(-19.6f, -72.05f, 113.9f), new P3(-8.4f, -60f, 125.6f), Gate, 1);
            // Down through a crack between two fronts, out on a gallery above everybody's heads.
            p.Run("hole1", new P3(6.5f, -64f, 44.8f), new P3(6.5f, -66f, 50f), 2.2f, "hole"); p.Flat("balcony", 1f, 49.8f, 12f, 56f, -66f, rig); p.Run("stairs9", new P3(1.2f, -66f, 54.4f), new P3(-9f, F, 54.4f), 2f, rig);
            // The mouth is open to the gorge: one glides in, and a lift hangs there for whoever finds its lever from the inside.
            p.Flat("mouth", -26f, 37f, -12f, 52.2f, F, "rock"); p.Carry("car5", "lift", 4f, true, new P3(-19f, -30f, 40.8f), new P3(-19f, F, 38.4f)); p.Drum("car5", .45f, 2.6f); p.Put("lever5", "lever", -24.6f, F, 41f, null, "car5"); p.Put("phone7", "phone", -13.4f, F, 47f);
            p.Flat("hall", -46f, 52f, 18f, 108f, F, "hall"); p.Flat("gallery", -46f, 62f, -40f, 96f, -67f, rig); p.Run("stairs10", new P3(-43f, F, 54f), new P3(-43f, -67f, 62.2f), 2f, rig); p.Flat("riser", -17f, 70f, -11f, 76f, F + .35f, rig);
            p.Put("desk", "desk", -14f, F + .35f, 74.4f); p.Solid(-14f, F + .35f, 75.3f, 1.7f, .35f, 0f, "desk", 1.1f);
            p.Solid(-14f, F, 102f, 13f, 2.4f, 0f, "speakers", 8.9f); p.Flat("crown", -27f, 99.8f, -1f, 104.4f, -63f, rig); p.Rope("ladderS", new P3(-22f, F, 105.6f), new P3(-22f, -63f, 104.1f), "ladder");
            p.Solid(8f, F, 98.5f, 2.4f, 2.2f, 0f, "throne", 3f); p.Put("gong", "gong", 3.6f, F, 98f);
            p.Solid(13.6f, F, 88f, 1.4f, 3.8f, 14f, "truck", 3.4f); p.Solid(14.6f, F, 76.4f, 1.3f, 3.4f, 0f, "truck", 3.2f); p.Solid(-34f, F, 97f, 1.4f, 3.8f, -24f, "truck", 3.4f); p.Solid(-31f, F, 58f, 3.8f, 1.4f, 8f, "truck", 3.4f); p.Solid(-2f, F, 61f, 3.4f, 1.3f, -12f, "truck", 3.2f);
            p.Put("canteen", "canteen", 12.2f, F, 76.4f, null, null, 90f); p.Put("milkman", "milkman", -42.6f, F, 82f, null, null, 90f);
            foreach (var (x, z, r) in new[] { (-31f, 74f, 1.2f), (3f, 81f, 1.1f), (-24f, 60f, 1f), (-36f, 88f, .9f), (11f, 104f, 1.3f) }) p.Solid(x, F, z, r, 0f, 0f, "column", 24f); foreach (var (x, z) in new[] { (7.6f, 66f), (13.4f, 69.4f), (-27f, 67f), (-34f, 80f), (0f, 73f), (-52f, 86.4f) }) p.Solid(x, F, z, .4f, 0f, 0f, "drum", 1f);
            p.Put("tent1", "tent", 9.4f, F, 61.4f, null, null, 180f); p.Solid(9.4f, F, 59.2f, 1.5f, 1.3f, 0f, "tent", 1.6f); p.Put("tent2", "tent", 14.6f, F, 63.2f, null, null, 250f); p.Solid(16.4f, F, 62.4f, 1.2f, 1.4f, 0f, "tent", 1.6f);
            // Behind the wall there is a door that opens when nobody plays.
            p.Flat("throat", -15.2f, 107.8f, -12.8f, 114f, F, "flesh", Gate, 1); p.Flat("chamber", -20f, 113.8f, -8f, 126f, F, "flesh", Gate, 1); p.Put("heart", "heart", -14f, F, 118.2f); p.Solid(-14f, F, 121.4f, 2.5f, 0f, 0f, "heart", 7f); p.Flat("quiet", -57f, 83f, -45.8f, 93f, F, "rock");
            Raver(p, "arm", 9.6f, -66f, 54.6f, 200f); Raver(p, "fire", 5.4f, F, 65.2f, 70f); Raver(p, "net", -44.6f, -67f, 79f, 90f); Raver(p, "crown", -9f, -63f, 102.8f, 180f); Raver(p, "still", -53.6f, F, 88.4f, 90f);
            var at = new[] { new P3(-44.6f, F, 60f), new P3(16.6f, F, 92.6f), new P3(-25.4f, -63f, 101f), new P3(-3f, -63f, 103.6f), new P3(-41f, -67f, 95f), new P3(-55.6f, F, 91.6f), new P3(-28.8f, F, 106.8f), new P3(5f, F, 106.6f), new P3(16.8f, F, 58f), new P3(2.2f, -66f, 50.8f) }; for (var i = 0; i < at.Length; i++) p.Put("find7_" + i, "find", at[i].x, at[i].y, at[i].z).Layer = GorgeGame.Raver;
            foreach (var (x, z) in new[] { (-44f, 56f), (-44f, 104f), (16f, 100f), (15f, 54f), (-31f, 106f), (3f, 106f), (-38f, 68f), (9f, 84f), (-12f, 58f), (-38f, 92f) }) p.Put("shade" + (int)(x * 100f + z), "shade", x, F, z);
        }

        private static void Raver(GorgePlace p, string who, float x, float y, float z, float yaw) => p.Put("rave." + who, "raver", x, y, z, null, who, yaw);

        public override IEnumerable<StoryBeat> Beats => new[]
        {
            new StoryBeat { Id = "mouth", At = "phone7" },
            new StoryBeat { Id = "heard", At = "phone7", After = "mouth", If = s => s.Has("heart.heard") }
        };
    }
}
