using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>The hall of the music, still plain: its room, its floors and what the rules put there.</summary>
    internal sealed class RaveBuild : GorgeLevelBuild
    {
        public override string Id => "rave";
        public override float Near => 48f; // the mouth is seen from the fronts across the gorge, and from the farm nobody sees it
        public override GorgeMood? Mood => GorgeBuild.Mood(-60f, "3A3040", .55f, "2C2432", .5f, "34202A", .6f, "B890B0", .3f, "6A5A70", .05f, "1C1824", .26f, "181018", .30f, "5A2440", .24f, .0062f, .010f, "B4A8C4", .06f);
        public override IEnumerable<(string, Vector3, Vector3)> Shots => new[]
        {
            ("70-rave", new Vector3(-7f, -64.2f, 53.4f), new Vector3(-15f, -68f, 96f)), ("71-rave-floor", new Vector3(2f, -70.4f, 86f), new Vector3(-14f, -68f, 101f)),
            ("72-rave-mouth", new Vector3(-19f, -64f, 24f), new Vector3(-18f, -69f, 60f)), ("73-rave-camp", new Vector3(3f, -70.3f, 70f), new Vector3(14f, -71.4f, 60f))
        };
    }
}
