using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The recorded sounds under Resources/GorgeSound (made by Art/Sound). Every method returns null when a file is missing,
    /// so whoever calls keeps the sound it worked out itself.
    /// </summary>
    public static class GorgeSounds
    {
        private const string Root = "GorgeSound/";
        private static readonly Dictionary<string, AudioClip[]> Sets = new Dictionary<string, AudioClip[]>();
        private static readonly Dictionary<string, int> Last = new Dictionary<string, int>();

        /// <summary>One file by its path under GorgeSound, without extension: "Levels/farm_air", "Things/sizzle_loop", "Music/town".</summary>
        public static AudioClip One(string path) => Resources.Load<AudioClip>(Root + path);

        /// <summary>One of the variants path_0, path_1, ... and never the same one twice in a row.</summary>
        public static AudioClip Any(string path)
        {
            if (!Sets.TryGetValue(path, out var set))
            {
                var found = new List<AudioClip>(); for (var i = 0; ; i++) { var clip = One(path + "_" + i); if (clip == null) break; found.Add(clip); }
                Sets[path] = set = found.ToArray();
            }
            if (set.Length == 0) return null; if (set.Length == 1) return set[0];
            if (!Last.TryGetValue(path, out var before)) before = -1;
            var next = Random.Range(0, before < 0 ? set.Length : set.Length - 1); if (before >= 0 && next >= before) next++;
            Last[path] = next; return set[next];
        }

        /// <summary>The foot event of the rules: kind is land, push, skid or drop. Scuff and hand have no files yet.</summary>
        public static AudioClip Foot(string material, string kind, bool running)
        {
            var file = kind == "land" || kind == "push" ? kind + (running ? "_run" : "_walk") : kind;
            return Any("Footsteps/" + material + "/" + file) ?? Any("Footsteps/dirt/" + file);
        }

        /// <summary>Level names as in Levels/: farm, town, fronts, forest, stage, sea, bottom.</summary>
        public static AudioClip Air(string level) => One("Levels/" + level + "_air");
        public static AudioClip Music(string level) => One("Music/" + level);

        /// <summary>A layer of the freetekno hall, in the order of GorgeMusic.</summary>
        public static AudioClip Stem(int layer) => layer >= 0 && layer < Stems.Length ? One("Levels/rave/" + layer + "_" + Stems[layer]) : null;
        private static readonly string[] Stems = { "kick", "broken", "bass", "metal", "acid", "mental", "voices", "heart" };
    }
}
