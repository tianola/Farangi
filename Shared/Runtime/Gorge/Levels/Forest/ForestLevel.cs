using System.Collections.Generic;
using static StorybookFarm.Gorge.GorgeMap;

namespace StorybookFarm.Gorge
{
    /// <summary>Trees that hang upside down and speak with voices that are not theirs.</summary>
    public sealed class ForestLevel : GorgeLevel
    {
        public override string Id => "forest";
        public override int Layer => 3;

        // Trees that grow downwards out of the rock above, to -110. The floors are woven roots and the bridges are boughs. A bough that comes in at an angle ends a little inside the floor, or feet catch in the notch.
        public override void Map(GorgePlace p)
        {
            p.Rope("ropeF1", new P3(-26f, -86f, 11.2f), new P3(-26f, -76f, 10.4f)); p.Flat("nest1", -32f, 6f, -19f, 17f, -86f, "nest"); p.Run("bough1", new P3(-19.3f, -86f, 12.8f), new P3(-5.7f, -90f, 21.2f), 1.6f, "bough"); p.Flat("nest2", -6f, 18f, 4f, 27f, -90f, "nest");
            p.Turning("turnD", new P3(2f, -92f, 24f), 2); p.Run("boughD0", new P3(3.7f, -90f, 21.2f), new P3(15.3f, -95f, 13.8f), 1.6f, "bough", "turnD", 0); p.Run("boughD1", new P3(-2.3f, -90f, 26.5f), new P3(-10.7f, -95f, 32.5f), 1.6f, "bough", "turnD", 1);
            p.Flat("nest3", 15f, 8f, 26f, 18f, -95f, "nest"); p.Flat("nest4", -18f, 32f, -8f, 42f, -95f, "nest"); p.Run("bough3", new P3(17.6f, -95f, 17.5f), new P3(-8.3f, -95f, 38.3f), 1.6f, "bough");
            p.Rope("ropeF2", new P3(-15f, -104f, 31.8f), new P3(-15f, -95f, 32.6f)); p.Flat("nest5", -20f, 22f, -4f, 34f, -104f, "nest"); p.Run("bough4", new P3(-4.5f, -104f, 26.6f), new P3(3.5f, -110f, 16.4f), 1.6f, "bough"); p.Flat("nest6", 3f, 10f, 14f, 20f, -110f, "nest");
            p.Solid(-29f, -86f, 9f, .7f, 0f, 0f, "trunk", 9f); p.Solid(22f, -95f, 12f, .8f, 0f, 0f, "trunk", 9f); p.Solid(-9f, -104f, 29.5f, .7f, 0f, 0f, "trunk", 8f); p.Solid(11f, -110f, 16f, .6f, 0f, 0f, "trunk", 9f);
            // The first way back up in one go. It stands still until somebody has been here.
            p.Carry("car3", "cabin", 4f, true, new P3(-17f, -16f, 10.3f), new P3(-21f, -86f, 16.2f)); p.Drum("car3", .45f, 2.6f); p.Water("car3", new P3(-18.6f, -16f, 10.1f), 0f, new P3(-22.8f, -86f, 16.1f), 0f); p.Put("lever3", "lever", -23.4f, -86f, 14.6f, null, "car3");
            p.Put("mimic1", "mimic", -1f, -90f, 19.4f); p.Put("mimic2", "mimic", 24f, -95f, 16f); p.Put("mimic3", "mimic", -17.6f, -104f, 24f); p.Put("hoist4", "hoist", -13.4f, -104f, 23.4f); p.Put("phone3", "phone", -6f, -104f, 32.6f);
            Finds(p, 3, new P3(-31f, -86f, 15.6f), new P3(-20.4f, -86f, 8f), new P3(-5f, -90f, 26f), new P3(25f, -95f, 9.4f), new P3(17f, -95f, 9f), new P3(-17f, -95f, 41f), new P3(-9.4f, -95f, 40.6f), new P3(-19f, -104f, 33f), new P3(13f, -110f, 11f), new P3(4.4f, -110f, 11.4f));
            p.Paper("paper5", new P3(16.4f, -95f, 12f), new P3(19f, -95f, 15f), new P3(24.8f, -95f, 11.4f));
        }

        public override IEnumerable<StoryBeat> Beats => new[]
        {
            new StoryBeat { Id = "forest", At = "phone3", Layer = 3 }
        };
    }
}
