using System.Collections.Generic;
using static StorybookFarm.Gorge.GorgeMap;

namespace StorybookFarm.Gorge
{
    /// <summary>Houses without rooms. They are painted with the colours the climb took.</summary>
    public sealed class FrontsLevel : GorgeLevel
    {
        public override string Id => "fronts";
        public override int Layer => 2;

        // Houses without rooms, down to -76. Three parts of the way turn while nobody looks.
        public override void Map(GorgePlace p)
        {
            p.Flat("front1", -10f, .2f, 10f, 9f, -44f, "stage"); Facade(p, -7f, -44f, 1.2f); Facade(p, 2f, -44f, 1.2f); Facade(p, 7.6f, -44f, 1.2f);
            p.Flat("front2", -12f, .2f, 12f, 10f, -52f, "stage"); Facade(p, -8f, -52f, 1.2f); Facade(p, 0f, -52f, 1.2f); Facade(p, 9f, -52f, 1.2f);
            p.Flat("far4", -13f, 38f, 8f, 45f, -50f, "stage"); Facade(p, -9f, -50f, 43.8f); Facade(p, 3f, -50f, 43.8f);
            p.Turning("turnA", new P3(0f, -47f, 9f), 3);
            p.Rope("ladderA0", new P3(-7f, -52f, 9.4f), new P3(-7f, -44f, 8.5f), "ladder", "turnA", 0); p.Rope("ladderA1", new P3(7f, -52f, 9.4f), new P3(7f, -44f, 8.5f), "ladder", "turnA", 1);
            p.Run("bridgeA2", new P3(3f, -44f, 9f), new P3(3f, -50f, 38f), 1.6f, "bridge", "turnA", 2); p.Run("bridge3", new P3(-10f, -50f, 38f), new P3(-10f, -52f, 10f), 1.6f, "bridge");
            p.Flat("front3", -10f, .2f, 15f, 11f, -60f, "stage"); Facade(p, -5f, -60f, 1.2f); Facade(p, 5f, -60f, 1.2f); Facade(p, 12f, -60f, 1.2f);
            p.Turning("turnB", new P3(0f, -56f, 10f), 2);
            p.Rope("ladderB0", new P3(9f, -60f, 10.4f), new P3(9f, -52f, 9.5f), "ladder", "turnB", 0); p.Rope("ladderB1", new P3(-7.6f, -60f, 10.4f), new P3(-7.6f, -52f, 9.5f), "ladder", "turnB", 1);
            p.Run("bridge4", new P3(12f, -60f, 11f), new P3(12f, -64f, 38f), 1.6f, "bridge"); p.Flat("far5", -4f, 38f, 16f, 45f, -64f, "stage"); Facade(p, 1f, -64f, 43.8f); Facade(p, 12f, -64f, 43.8f);
            p.Run("stairs7", new P3(-10f, -60f, 3f), new P3(-22f, -68f, 3f), 1.8f); p.Flat("front4", -34f, .2f, -22f, 9f, -68f, "stage"); Facade(p, -30f, -68f, 1.2f); Facade(p, -25f, -68f, 1.2f);
            p.Turning("turnC", new P3(-28f, -72f, 9f), 2);
            p.Rope("ropeC0", new P3(-24f, -76f, 9.2f), new P3(-24f, -68f, 8.4f), "rope", "turnC", 0); p.Rope("ropeC1", new P3(-32f, -76f, 9.2f), new P3(-32f, -68f, 8.4f), "rope", "turnC", 1);
            p.Flat("low", -36f, .2f, -20f, 11f, -76f, "rock");
            // Doors stand alone. Which one leads to which is the fourth thing that turns.
            p.Turning("doors", new P3(9f, -43f, 3f), 3, 20f);
            p.Put("door0", "door", 9f, -44f, 6f, null, "0"); p.Put("door1", "door", -11f, -50f, 40.4f, null, "1"); p.Put("door2", "door", 14f, -60f, 6f, null, "2"); p.Put("door3", "door", -33f, -68f, 6f, null, "3");
            p.Put("hoist2", "hoist", 11f, -52f, 5f); p.Put("hoist3", "hoist", -34.4f, -76f, 4f); p.Put("phone2", "phone", 0f, -60f, 9.6f);
            Finds(p, 2, new P3(-9.2f, -44f, 7.8f), new P3(-11f, -52f, 4f), new P3(6f, -50f, 39f), new P3(-12f, -50f, 43f), new P3(14f, -60f, 9.8f), new P3(-3f, -64f, 40f), new P3(15f, -64f, 42f), new P3(-23f, -68f, 5f), new P3(-35f, -76f, 10f), new P3(-28f, -76f, 2f), new P3(-21f, -76f, 6f));
            p.Paper("paper1", new P3(-3f, -44f, 3f), new P3(0f, -44f, 5f), new P3(-4f, -44f, 6.4f), new P3(5f, -44f, 7f)); p.Paper("paper2", new P3(4.6f, -52f, 3f), new P3(-4f, -52f, 3f), new P3(-9f, -52f, 6f), new P3(4f, -52f, 7f));
            p.Paper("paper3", new P3(8f, -64f, 42.6f), new P3(5f, -64f, 41f), new P3(9f, -64f, 40f), new P3(13f, -64f, 40.4f)); p.Paper("paper4", new P3(-27.6f, -68f, 3f), new P3(-31f, -68f, 5f), new P3(-26f, -68f, 6.6f), new P3(-29f, -68f, 7.4f));
        }

        public override IEnumerable<StoryBeat> Beats => new[]
        {
            new StoryBeat { Id = "count", At = "phone2", Layer = 2 }
        };
    }
}
