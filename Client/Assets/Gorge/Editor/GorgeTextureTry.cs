using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StorybookFarm.Rim;

namespace StorybookFarm.Gorge
{
    // Pictures of the whole gorge with its textures as they are and again with others, without changing what the game is built from.
    public static partial class GorgeBuild
    {
        // -gorgeTry "wall=scan_name,iron=scan_name@1.5": a material, the scan it tries on and, after @, another size.
        public static void Try()
        {
            var folder = RimBuild.Arg("-gorgeShots"); var asked = RimBuild.Arg("-gorgeTry"); Make(); Keep(folder, "before");
            foreach (var pair in asked.Split(','))
            {
                var name = pair.Split('=')[0]; var want = pair.Split('=')[1].Split('@'); var m = AssetDatabase.LoadAssetAtPath<Material>(RimBuild.Made + "Materials/" + name.Replace('#', '-') + ".mat");
                if (m == null) throw new System.Exception("no material " + name);
                var other = RimBuild.Solid("try-" + want[0], want[0], "FFFFFF", "000000", "FFFFFF", 1f, false);
                foreach (var map in new[] { "_Map", "_Relief" }) m.SetTexture(map, other.GetTexture(map));
                m.SetColor("_Mean", other.GetColor("_Mean")); if (want.Length > 1) m.SetFloat("_Scale", float.Parse(want[1], System.Globalization.CultureInfo.InvariantCulture)); EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets(); EditorSceneManager.OpenScene(ScenePath); Shots(); Keep(folder, "after");
        }

        private static void Keep(string folder, string into)
        {
            var to = Directory.CreateDirectory(Path.Combine(folder, into)).FullName;
            foreach (var png in Directory.GetFiles(folder, "*.png").ToArray()) { var end = Path.Combine(to, Path.GetFileName(png)); File.Delete(end); File.Move(png, end); }
        }
    }
}
