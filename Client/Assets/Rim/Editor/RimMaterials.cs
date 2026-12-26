using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace StorybookFarm.Rim
{
    // Every surface by the name it was sculpted with.
    public static partial class RimBuild
    {
        internal static Dictionary<string, Color> _means;
        // Too small for their shadow to be seen, and there are millions of them.
        private static readonly string[] Shadowless = { "stem", "coil", "grass", "clover", "foot", "gill", "fur#moss", "moon", "rope" };
        internal static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        internal static Color Bright(string h, float k) { var c = Hex(h).linear * k; c.a = 1f; return c; }

        private static string Kept => Application.dataPath + "/../../Art/Gorge/textures/";

        private static Texture2D Tex(string name, bool relief = false)
        {
            var path = TexturesFolder + name + (relief ? "_n.png" : "_c.png");
            // Pictures that are kept in git come into a project that has never painted them.
            var kept = Kept + Path.GetFileName(path); if (!File.Exists(path) && File.Exists(kept)) { Directory.CreateDirectory(TexturesFolder); File.Copy(kept, path); AssetDatabase.ImportAsset(path); }
            var import = (TextureImporter)AssetImporter.GetAtPath(path); if (import == null) { Debug.LogError("[Rim] missing " + path); return null; }
            var type = relief ? TextureImporterType.NormalMap : TextureImporterType.Default; if (import.textureType != type || import.anisoLevel != 6) { import.textureType = type; import.anisoLevel = 6; import.wrapMode = TextureWrapMode.Repeat; import.mipmapEnabled = true; import.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        internal static Material Mat(string name, string shader, Action<Material> set = null)
        {
            var path = Made + "Materials/" + name.Replace('#', '-') + ".mat"; Directory.CreateDirectory(Made + "Materials"); var found = Shader.Find("Rim/" + shader); if (found == null) throw new Exception("no shader " + shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(found); AssetDatabase.CreateAsset(m, path); } else m.shader = found; set?.Invoke(m); m.SetShaderPassEnabled("ShadowCaster", Array.IndexOf(Shadowless, name) < 0); EditorUtility.SetDirty(m); return m;
        }

        internal static Material Solid(string name, string map, string light, string dark, string edge, float scale, bool uv, float moss = 0f, float paint = .35f, float relief = 1f, float spec = .04f, float gloss = 20f, float wrap = .25f, float line = 1f, float twist = 0f, bool two = false, bool direct = false) => Mat(name, "Solid", m =>
        {
            m.SetTexture("_Map", Tex(map)); m.SetTexture("_Relief", Tex(map.StartsWith("person") ? "card" : map, true)); m.SetFloat("_Direct", direct ? 1 : 0); m.SetTexture("_MossMap", Tex("moss_wood")); m.SetColor("_Mean", Mean(map)); m.SetColor("_MossMean", Mean("moss_wood")); m.SetColor("_Light", Hex(light)); m.SetColor("_Dark", Hex(dark)); m.SetColor("_Edge", Hex(edge)); m.SetColor("_Moss", Hex("7A8A38")); m.SetColor("_MossDark", Hex("172E22"));
            m.SetFloat("_Scale", scale); m.SetFloat("_Depth", relief); m.SetFloat("_Paint", paint); m.SetFloat("_MossOn", moss); m.SetFloat("_Wrap", wrap); m.SetFloat("_Spec", spec); m.SetFloat("_Gloss", gloss); m.SetFloat("_Line", line); m.SetFloat("_Twist", twist); m.SetFloat("_Cull", two ? 0 : 2); m.SetFloat("_UvMap", uv ? 1 : 0); if (uv) m.EnableKeyword("_UVMAP"); else m.DisableKeyword("_UVMAP");
        });

        private static Color Mean(string map)
        {
            if (_means == null) { _means = new Dictionary<string, Color>(); foreach (System.Text.RegularExpressions.Match q in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(Kept + "means.json") + File.ReadAllText(TexturesFolder + "means.json"), "\"(\\w+)\": \\[\\s*([\\d.e-]+),\\s*([\\d.e-]+),\\s*([\\d.e-]+)")) { float V(int i) => float.Parse(q.Groups[i].Value, System.Globalization.CultureInfo.InvariantCulture); _means[q.Groups[1].Value] = new Color(V(2), V(3), V(4), 1f).gamma; } }
            return _means.TryGetValue(map, out var mean) ? mean : Color.grey;
        }

        internal static Material Leaf(string name, string light, string dark, string other, float through = .8f, float vein = .5f, float dry = .06f, float spec = .10f, float sway = 1f, string dried = "8A5A22") => Mat(name, "Leaf", m => { m.SetColor("_Light", Hex(light)); m.SetColor("_Dark", Hex(dark)); m.SetColor("_Other", Hex(other)); m.SetColor("_Dry", Hex(dried)); m.SetFloat("_Through", through); m.SetFloat("_Vein", vein); m.SetFloat("_DryOn", dry); m.SetFloat("_Spec", spec); m.SetFloat("_Sway", sway); m.SetFloat("_Cull", 0); });
        private static Material Glow(string name, Color core, Color rim, Color second, float kinds = 0f, bool pane = false, float flicker = .1f, string map = null) => Mat(name, "Glow", m => { m.SetColor("_Core", core); m.SetColor("_Rim", rim); m.SetColor("_Second", second); m.SetFloat("_Kinds", kinds); m.SetFloat("_Pane", pane ? 1 : 0); m.SetFloat("_Flicker", flicker); if (map != null) m.SetTexture("_Map", Tex(map)); });

        private static Material Surface(string name)
        {
            switch (name)
            {
                case "rock": return Solid(name, "rock_face_03", "64777B", "141E27", "A3B4AC", .55f, false, 1f, .10f, 1.4f);
                case "wall": return Solid(name, "rock_face_03", "5C7A80", "101D26", "93ADA8", .20f, false, .95f, .12f, 1.3f);
                case "stone": return Solid(name, "rock_face_03", "7C8987", "1D272C", "B9C3B6", .8f, false, 1f, .35f, 1.1f);
                case "bark": return Solid(name, "bark_willow", "7A6353", "1C1514", "A58C72", 1f, true, .85f, .25f, 1.5f);
                case "wood": return Solid(name, "worn_planks", "8A6647", "26170F", "C09A6C", 1f, true, .8f, .30f, 1.3f);
                case "wood#trim": return Solid(name, "old_planks_02", "7A5538", "20130D", "B98E5E", 1f, true, .85f, .30f, 1.3f);
                case "wood#dark": return Solid(name, "weathered_planks", "20150F", "080506", "2A1C14", 1f, true, 0f, .2f, 1f, two: true);
                case "wood#shutter": return Solid(name, "old_planks_02", "47706A", "12211F", "A88C66", 1f, true, .5f, .15f, 1.4f);
                case "shingle": return Solid(name, "wood_planks_grey", "5D6E68", "141C1D", "95A294", 1f, true, .95f, .2f, 1.4f);
                case "rope": return Solid(name, "old_planks_02", "A98656", "3A2716", "D0B07C", 1f, true, .25f, .2f, .4f, twist: 1f);
                case "wicker": return Solid(name, "old_planks_02", "B98445", "3B2110", "E0B26E", 1f, true, 0f, .2f, .5f, spec: .10f, twist: .6f);
                case "iron": return Solid(name, "leather", "3A4448", "0B0E10", "75807F", 5f, false, 0f, .1f, .6f, .30f, 36f);
                case "brass": return Solid(name, "leather", "B98A35", "3A220C", "F0CF80", 6f, false, 0f, .1f, .4f, .8f, 40f);
                case "coat": return Solid(name, "cloth", "46605F", "111D22", "8A9E96", 5f, false, 0f, .1f, .9f, .03f, 12f, .40f, 1.5f);
                case "trousers": return Solid(name, "cloth", "4A4540", "151212", "7C746A", 6f, false, 0f, .1f, .9f, .03f, 12f, .35f, 1.3f);
                case "patch": return Solid(name, "cloth", "8C6E45", "2C1E12", "BC9C6A", 7f, false, 0f, .1f, .9f, two: true);
                case "blanket": return Solid(name, "knit", "8A4A3C", "2A1212", "B97C62", 1f, true, 0f, .1f, 1.1f);
                case "scarf": return Solid(name, "knit", "8E6236", "33200F", "B78C56", 1f, true, 0f, .1f, 1.2f, .02f, 10f, .45f, 1.4f, two: true);
                case "leather": return Solid(name, "leather", "7A4C2C", "23110A", "B07D4E", 4f, false, 0f, .2f, 1f, .16f, 22f);
                case "glove": return Solid(name, "leather", "6B4A30", "20120A", "9C7549", 7f, false, 0f, .2f, 1f, .10f, 18f);
                case "sole": return Solid(name, "leather", "2D2421", "0C0909", "4E423A", 5f, false);
                case "skin": return Solid(name, "leather", "D99E78", "8A4B3A", "EDBE9A", 2.4f, false, 0f, .05f, .12f, .06f, 14f, .55f);
                case "eye": return Solid(name, "leather", "EDE8DA", "BDB6A6", "FFFFFF", 3f, false, 0f, 0f, 0f, .5f, 60f, .6f);
                case "pupil": return Solid(name, "leather", "1A1210", "0A0707", "2A1C18", 3f, false, 0f, 0f, 0f, 1.6f, 90f);
                case "ink": return Solid(name, "leather", "0B0909", "070606", "141010", 3f, false, 0f, 0f, 0f);
                case "hair": return Solid(name, "bark_willow", "3E2A20", "120B09", "6E4C36", 1f, true, 0f, .1f, .8f, .2f, 26f);
                case "letter": return Solid(name, "letter", "E6D6B0", "4A3C2C", "F4E9C8", 1f, true, 0f, .8f, .4f, two: true, direct: true);
                case "dark": return Solid(name, "leather", "1A1C1E", "070809", "3A3E40", 6f, false, 0f, 0f, .5f, .25f, 30f);
                case "red": return Solid(name, "leather", "D01418", "4C0306", "FF5A46", 3f, false, 0f, 0f, .12f, .9f, 46f, .3f, .6f);
                case "hide": return Solid(name, "leather", "8C8A4A", "2C2E16", "B8B06A", 5f, false, 0f, .1f, .6f, wrap: .5f);
                case "paper": return Solid(name, "card", "D9CDA8", "8C7C58", "F0E6C6", 5f, false, 0f, .05f, .4f);
                case "eyecard": return Solid(name, "eyecard", "F2E8CC", "191512", "FFF6DC", 1f, true, 0f, .7f, .3f, wrap: .6f, two: true, direct: true);
                case "card": return Solid(name, "card", "A97E4E", "3E2915", "CBA473", 1f, true, 0f, .4f, 1f, wrap: .4f);
                case "edge": return Solid(name, "card", "C49B66", "4E351C", "E0BC86", 1f, true, 0f, .4f, 1.4f, wrap: .4f, two: true);
                case "fern": return Leaf(name, "8A9E40", "0C2422", "3C7466", 1.0f, .85f, .12f);
                case "broad": return Leaf(name, "4A7E6C", "0A2028", "5E4A86", .7f, 1f, .08f, .22f);
                case "creeper": return Leaf(name, "829A40", "10261E", "4A7A60", .9f, .5f, .06f);
                case "crown": return Leaf(name, "5A7E46", "081E20", "2C6260", .9f, .5f, .05f);
                case "grass": return Leaf(name, "A3AA4C", "122820", "5C8450", 1.1f, .25f, .10f, .08f);
                case "clover": return Leaf(name, "76984E", "0D2622", "4A7E70", .7f, .6f, .02f);
                case "stem": return Leaf(name, "6B6A34", "1C1D14", "5A4A2E", .1f, 0f, 0f);
                case "coil": return Leaf(name, "B4BE4E", "2C4418", "8FA83C", .4f, .3f, 0f);
                case "cap": return Leaf(name, "C98A5A", "5E2E22", "A8566A", .25f, 0f, 0f, .25f, 1f);
                case "foot": return Leaf(name, "D8CBA8", "6E5C46", "BFB59A", .4f, 0f, 0f);
                case "gill": return Leaf(name, "D4B48C", "5C4032", "C89A84", .8f, 0f, 0f);
                case "fur": return Mat(name, "Fur", m => { m.SetColor("_Light", Hex("A9B04A")); m.SetColor("_Dark", Hex("1A2412")); m.SetColor("_Other", Hex("D8CC96")); m.SetFloat("_Hairs", 9f); m.SetFloat("_Thin", .8f); });
                case "fur#moss": return Mat(name, "Fur", m => { m.SetColor("_Light", Hex("98A244")); m.SetColor("_Dark", Hex("10221A")); m.SetColor("_Other", Hex("4A7450")); m.SetFloat("_Hairs", 26f); m.SetFloat("_Thin", .75f); });
                case "warm": return Glow(name, Bright("FFB257", 5.5f), Bright("F0701C", 2.6f), Color.black, 0f, true, .14f);
                case "pane": return Glow(name, Bright("20343A", 1f), Bright("0B1518", 1f), Color.black, 0f, true, 0f);
                case "glow": return Glow(name, Bright("58F2D2", 2.6f), Bright("0E8C84", .9f), Bright("A884FF", 2.4f), .28f, false, .35f);
                case "moon": return Glow(name, Bright("EEF5E6", 3.0f), Bright("EEF5E6", 2.6f), Color.black, 0f, false, .02f, "moon");
            }
            if (name.StartsWith("person")) return Solid(name, name, "FFFFFF", "FFFFFF", "FFFFFF", 1f, true, 0f, 1f, 0f, .02f, 10f, .5f, .5f, direct: true);
            Debug.LogWarning("[Rim] no surface " + name); return Solid(name, "card", "FF00FF", "FF00FF", "FF00FF", 1f, false);
        }
    }
}
