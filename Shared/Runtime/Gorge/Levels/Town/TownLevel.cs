using System.Collections.Generic;
using static StorybookFarm.Gorge.GorgeMap;

namespace StorybookFarm.Gorge
{
    /// <summary>The hanging town. It keeps the breath of everybody who no longer dares to climb.</summary>
    public sealed class TownLevel : GorgeLevel
    {
        public override string Id => "town";
        public override int Layer => 1;

        // The hanging town, down to -34.
        public override void Map(GorgePlace p)
        {
            p.Run("stairs1", new P3(5f, 0f, 1.5f), new P3(14f, -6f, 1.5f), 2f); p.Flat("landing1", 14f, .2f, 18f, 5.6f, -6f); p.Run("stairs2", new P3(14f, -6f, 4.4f), new P3(5f, -12f, 4.4f), 2f);
            p.Flat("landing2", 0f, .2f, 5f, 5.6f, -12f); p.Run("stairs3", new P3(0f, -12f, 1.5f), new P3(-6f, -16f, 1.5f), 2f);
            p.Flat("square", -23f, .2f, -6f, 11f, -16f); House(p, -20f, -16f, 1.6f); House(p, -13f, -16f, 1.6f);
            p.Put("shop", "shop", -20f, -16f, 3.7f); p.Put("cafe", "cafe", -13f, -16f, 3.7f); p.Put("basket", "notes", -10.4f, -16f, 3.6f); p.Put("depot", "depot", -8f, -16f, 9.6f); p.Put("lender", "lender", -21.6f, -16f, 7.4f);
            p.Run("bridge1", new P3(-12f, -16f, 11f), new P3(-12f, -12f, 40f), 2f, "bridge"); p.Flat("far1", -18f, 40f, 3f, 45f, -12f); Door(p, "houseA", -16f, -12f); Door(p, "houseB", -1f, -12f);
            p.Run("stairs4", new P3(3f, -12f, 41.5f), new P3(17f, -22f, 41.5f), 2f); p.Flat("far2", 17f, 40f, 29f, 45f, -22f); Door(p, "houseC", 26f, -22f);
            p.Run("bridge2", new P3(20f, -22f, 40f), new P3(20f, -26f, 5.4f), 2f, "bridge"); p.Flat("lane", 8f, .2f, 26f, 5.4f, -26f); House(p, 24f, -26f, 1.2f, 1.4f, 1f); p.Put("houseD", "house", 23.6f, -26f, 3f);
            p.Run("stairs5", new P3(-6f, -16f, 4.2f), new P3(8f, -26f, 4.2f), 2f); p.Run("stairs6", new P3(8f, -26f, 1.7f), new P3(-4f, -34f, 1.7f), 2f);
            p.Flat("pier", -16f, .2f, -4f, 8f, -34f); p.Put("hoist1", "hoist", -14.4f, -34f, 6.8f); p.Put("phone1", "phone", -6f, -34f, 5f); p.Put("fixer", "fixer", -8.6f, -34f, 1.9f); p.Paper("fixer", new P3(-8.6f, -34f, .9f));
            p.Cable("car2", new P3(-11f, -34f, 7.6f), new P3(-11f, -30f, 40.6f)); p.Drum("car2", .3f, .9f); p.Flat("far3", -20f, 40f, -6f, 45f, -30f); Door(p, "houseE", -18f, -30f);
            p.Flat("nook", 27f, 40f, 32f, 45f, -30f, "rock"); p.Rope("rope1", new P3(29.6f, -30f, 42.5f), new P3(28.7f, -22f, 42.5f));
            Finds(p, 1, new P3(16.8f, -6f, 4.8f), new P3(1f, -12f, .9f), new P3(-22.2f, -16f, 1f), new P3(2.2f, -12f, 40.8f), new P3(28f, -22f, 44.4f), new P3(25.2f, -26f, 4.6f), new P3(-15.2f, -34f, 1f), new P3(-7f, -30f, 44.2f), new P3(31f, -30f, 43.8f));
            p.Rope("ropeDown", new P3(-5.6f, -44f, 8.2f), new P3(-5.6f, -34f, 7.4f));
        }

        public override IEnumerable<StoryBeat> Beats => new[]
        {
            new StoryBeat { Id = "fronts", At = "phone1", Layer = 1 }
        };
    }
}
