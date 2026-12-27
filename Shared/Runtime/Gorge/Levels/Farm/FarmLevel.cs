using static StorybookFarm.Gorge.GorgeMap;

namespace StorybookFarm.Gorge
{
    /// <summary>The farm on the rim: the upper end of the rope, and the only place where something grows by itself.</summary>
    public sealed class FarmLevel : GorgeLevel
    {
        public override string Id => "farm";
        public override int Layer => 0;

        public override void Map(GorgePlace p)
        {
            p.Flat("farm", -20f, -24f, 20f, 0f, 0f, "earth"); p.Flat("rim", -5f, -.4f, 5f, 3f, 0f, "moss"); p.Flat("station", -18.5f, -.4f, -14.5f, 2f, 0f);
            for (var i = 0; i < 12; i++) p.Put("soil" + (i + 1), "soil", -15.5f + i % 4 * 2.4f, 0f, -17.5f + i / 4 * 2.6f);
            p.Put("well", "well", -4.5f, 0f, -16f); p.Solid(-4.5f, 0f, -16.9f, .7f, 0f, 0f, "well", 1.2f); foreach (var (x, z) in new[] { (-7.6f, -6.2f), (19.2f, -11f), (-19.2f, -21f) }) p.Solid(x, 0f, z, .5f, 0f, 0f, "tree", 4f);
            // the house: four walls with a door gap to the south
            p.Solid(13f, 0f, -22f, 5f, .12f, 0f, "wall", 3f); p.Solid(8f, 0f, -18f, .12f, 4f, 0f, "wall", 3f); p.Solid(18f, 0f, -18f, .12f, 4f, 0f, "wall", 3f); p.Solid(9.9f, 0f, -14f, 1.9f, .12f, 0f, "wall", 3f); p.Solid(16.1f, 0f, -14f, 1.9f, .12f, 0f, "wall", 3f);
            p.Put("bed", "bed", 10.6f, 0f, -20f); p.Solid(9.2f, 0f, -20.6f, .8f, 1f, 0f, "bed", .6f); p.Put("stove", "stove", 16.2f, 0f, -20.2f); p.Solid(17.2f, 0f, -20.4f, .5f, .6f, 0f, "stove", 1.2f); p.Put("chest", "chest", 16.4f, 0f, -16.4f); p.Solid(17.3f, 0f, -16.4f, .4f, .6f, 0f, "chest", .7f);
            p.Put("bench", "bench", 6.2f, 0f, -18f); p.Solid(7.35f, 0f, -18f, .42f, 1.1f, 0f, "bench", .9f); p.Solid(-6.4f, 0f, -18.8f, .42f, 0f, 0f, "stone", .2f);
            p.Put("phone0", "phone", 3.8f, 0f, 2.2f); p.Put("hoist0", "hoistTop", -8f, 0f, -1f); p.Cable("car1", new P3(-16.5f, 0f, 1.5f), new P3(-21f, -16f, 10.2f)); p.Drum("car1", .45f, 2.6f);
        }
    }
}
