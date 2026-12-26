using System.Collections.Generic;
using static StorybookFarm.Gorge.GorgeMap;

namespace StorybookFarm.Gorge
{
    /// <summary>The farm once more, at the lower end of the rope.</summary>
    public sealed class BottomLevel : GorgeLevel
    {
        public override string Id => "bottom";
        public override int Layer => 6;

        // The farm again, step for step, thirty-four metres further out and two hundred and five further down.
        public override void Map(GorgePlace p)
        {
            const float y = -205f, z = 34f; p.Flat("farm6", -20f, z - 24f, 20f, z, y, "home"); p.Flat("rim6", -5f, z - .4f, 5f, z + 3f, y, "home"); p.Flat("station6", -18.5f, z - .4f, -14.5f, z + 2f, y);
            p.Solid(-4.5f, y, z - 16.9f, .7f, 0f, 0f, "well", 1.2f); foreach (var (a, b) in new[] { (-7.6f, -6.2f), (19.2f, -11f), (-19.2f, -21f) }) p.Solid(a, y, z + b, .5f, 0f, 0f, "tree", 4f);
            p.Solid(13f, y, z - 22f, 5f, .12f, 0f, "wall", 3f); p.Solid(8f, y, z - 18f, .12f, 4f, 0f, "wall", 3f); p.Solid(18f, y, z - 18f, .12f, 4f, 0f, "wall", 3f); p.Solid(9.9f, y, z - 14f, 1.9f, .12f, 0f, "wall", 3f); p.Solid(16.1f, y, z - 14f, 1.9f, .12f, 0f, "wall", 3f);
            p.Solid(9.2f, y, z - 20.6f, .8f, 1f, 0f, "bed", .6f); p.Solid(17.2f, y, z - 20.4f, .5f, .6f, 0f, "stove", 1.2f); p.Solid(17.3f, y, z - 16.4f, .4f, .6f, 0f, "chest", .7f); p.Solid(7.35f, y, z - 18f, .42f, 1.1f, 0f, "bench", .9f); p.Solid(-6.4f, y, z - 18.8f, .42f, 0f, 0f, "stone", .2f);
            p.Put("find6_0", "find", 13f, y, z - 20.4f); p.Put("table", "notes", 16.4f, y, z - 16.4f); p.Put("phone6", "phone", 3.8f, y, z + 2.2f); p.Put("theRope", "rope", -1.4f, y, z + 2f);
        }

        public override IEnumerable<StoryBeat> Beats => new[]
        {
            new StoryBeat { Id = "table", At = "table", Layer = 6 },
            new StoryBeat { Id = "bottom", At = "phone6", Layer = 6 }
        };
    }
}
