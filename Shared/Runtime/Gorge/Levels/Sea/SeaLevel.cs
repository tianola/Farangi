using System.Collections.Generic;
using static StorybookFarm.Gorge.GorgeMap;

namespace StorybookFarm.Gorge
{
    /// <summary>A sea of fog without a sound. What nobody remembers is kept here.</summary>
    public sealed class SeaLevel : GorgeLevel
    {
        public override string Id => "sea";
        public override int Layer => 5;

        // The moon is brought down in the night after somebody has seen how it hangs. Fog as flat as water at -168. Boats cross it by themselves and nothing makes a sound.
        public override void Map(GorgePlace p)
        {
            p.Carry("moon", "moon", 2.2f, true, new P3(-21f, -150f, 23.2f), new P3(-21f, -168f, 26.4f)); p.Flat("jetty1", -30f, 25f, -16f, 34f, -168f, "jetty"); p.Carry("boat1", "boat", 1.8f, false, new P3(-16.8f, -168f, 31f), new P3(.8f, -168f, 26f));
            p.Flat("jetty2", 0f, 19f, 10f, 30f, -168f, "jetty"); p.Carry("boat2", "boat", 1.8f, false, new P3(9.2f, -168f, 21f), new P3(20.8f, -168f, 13f)); p.Flat("jetty3", 20f, 6f, 32f, 17f, -168f, "jetty"); p.Carry("boat4", "boat", 1.8f, false, new P3(20.8f, -168f, 8f), new P3(-7f, -168f, 7f)); p.Flat("jetty4", -20f, 3f, -6f, 12f, -168f, "jetty");
            Oars(p, "boat1");
            Oars(p, "boat2");
            Oars(p, "boat4");
            p.Solid(5f, -168f, 25f, 1.8f, 1.4f, 0f, "roof", 2.4f); p.Solid(28.6f, -168f, 8.6f, 1.4f, 1.4f, 0f, "roof", 2.4f); p.Solid(-13f, -168f, 5f, 2f, 1.2f, 0f, "roof", 2.4f); p.Solid(-28f, -168f, 32.4f, .3f, 0f, 0f, "post", 2f);
            p.Put("bell", "lever", 26f, -168f, 15.4f, null, "boat3"); p.Put("bottle", "notes", -18.6f, -168f, 10.8f); p.Put("hoist6", "hoist", -18f, -168f, 26.4f); p.Put("phone5", "phone", 1.4f, -168f, 20.4f);
            Finds(p, 5, new P3(-29f, -168f, 26f), new P3(-24f, -168f, 33f), new P3(9f, -168f, 29f), new P3(1.2f, -168f, 29f), new P3(31f, -168f, 16f), new P3(31f, -168f, 7f), new P3(-19f, -168f, 4f), new P3(-7f, -168f, 11f), new P3(-15.6f, -168f, 11f));
            // The last boat does not cross. It sinks. It comes in the night after the bell was pulled.
            p.Carry("boat3", "boat", 2f, true, new P3(-16.5f, -168f, 11.2f), new P3(-16.5f, -205f, 35.4f));
        }

        private static void Oars(GorgePlace place, string boat)
        {
            place.Work(new Grip { Id = boat + ".oarR", Twin = boat + ".oarL", Kind = Grip.Oar, On = boat, Hands = 1 });
            place.Work(new Grip { Id = boat + ".oarL", Kind = Grip.Oar, On = boat, Hands = 1 });
        }

        public override IEnumerable<StoryBeat> Beats => new[]
        {
            new StoryBeat { Id = "bottle", At = "bottle", Layer = 5 },
            new StoryBeat { Id = "sea", At = "phone5", Layer = 5 }
        };
    }
}
