using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace StorybookFarm.Ledge
{
    // Turns a material name from the models ("texture#tint") into a material the game keeps.
    public static class LedgeMaterials
    {
        private static readonly Dictionary<string, Color> tints = new Dictionary<string, Color>
        {
            ["bone"] = new Color(.92f, .90f, .86f), ["ash"] = new Color(.55f, .54f, .53f), ["cool"] = new Color(.74f, .78f, .82f), ["light"] = new Color(1.7f, 1.7f, 1.72f), ["dim"] = new Color(.58f, .58f, .60f),
            ["dull"] = new Color(.72f, .70f, .69f), ["slate"] = new Color(.42f, .47f, .53f), ["moss"] = new Color(.44f, .49f, .44f), ["floor"] = new Color(1.25f, 1.16f, 1.05f), ["smoke"] = new Color(.95f, .84f, .74f),
            ["dark"] = new Color(.55f, .50f, .46f), ["deck"] = new Color(1.3f, 1.28f, 1.25f), ["dry"] = new Color(.80f, .76f, .72f), ["cliff"] = new Color(.80f, .82f, .86f), ["rusty"] = Color.white, ["pale"] = new Color(1.05f, 1.05f, 1.07f),
            ["warm"] = new Color(.96f, .92f, .86f), ["stone"] = new Color(.62f, .61f, .59f), ["grey"] = new Color(.80f, .80f, .82f), ["rust"] = new Color(.95f, .62f, .46f), ["sleeve"] = new Color(.42f, .43f, .47f)
        };
        private static readonly Dictionary<string, Color> cloths = new Dictionary<string, Color>
        {
            ["white"] = new Color(.40f, .40f, .39f), ["bone"] = new Color(.27f, .25f, .215f), ["grey"] = new Color(.24f, .245f, .25f), ["dark"] = new Color(.050f, .052f, .060f), ["check"] = new Color(.20f, .075f, .06f), ["rust"] = new Color(.30f, .15f, .09f), ["blue"] = new Color(.12f, .16f, .21f)
        };
        private static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        public static readonly HashSet<string> Missing = new HashSet<string>();

        public static void Clear() { made.Clear(); Missing.Clear(); }

        private static Texture2D Map(string name)
        {
            foreach (var end in new[] { ".jpg", ".png" }) { var map = AssetDatabase.LoadAssetAtPath<Texture2D>(LedgeBuild.Root + "Textures/" + name + end); if (map != null) return map; }
            return null;
        }

        public static Material Named(string raw)
        {
            var name = Regex.Replace(raw, @"\.\d{3}$", string.Empty);
            if (made.TryGetValue(name, out var m)) return m;
            var path = LedgeBuild.Folder + "Materials/" + name.Replace('#', '-') + ".mat"; m = AssetDatabase.LoadAssetAtPath<Material>(path); var fresh = m == null;
            var parts = name.Split('#'); var set = parts[0]; var tint = parts.Length > 1 ? parts[1] : string.Empty;
            var shader = set == "room" ? "Ledge/Room" : set == "embers" ? "Ledge/Embers" : set == "surface" ? "Ledge/Coffee" : set == "cloth" || set == "canvas" ? "Ledge/Cloth" : "Universal Render Pipeline/Lit";
            if (fresh) m = new Material(Shader.Find(shader)); else m.shader = Shader.Find(shader);
            m.name = Path.GetFileNameWithoutExtension(path); made[name] = m;
            if (shader.EndsWith("Lit") || shader.EndsWith("Cloth")) Dress(m, set, tint);
            m.enableInstancing = true;
            if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        private static void Dress(Material m, string set, string tint)
        {
            Texture2D diff = Map(set + "_diff"), normal = Map(set + "_normal"), mask = Map(set + "_mask");
            void Normal(Texture2D map, float strength, float tile = 1f) { if (map == null) return; m.SetTexture("_BumpMap", map); m.SetTextureScale("_BumpMap", Vector2.one * tile); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", strength); }
            void Plain(float r, float g, float b, float smooth, float metal = 0f) { m.SetColor("_BaseColor", new Color(r, g, b)); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); }
            void Two() { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }
            void Cut() { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", .42f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)RenderQueue.AlphaTest; Two(); }
            void Clear(float a, float smooth = .95f)
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_ZWrite", 0f); m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", 10f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); m.renderQueue = (int)RenderQueue.Transparent; m.SetOverrideTag("RenderType", "Transparent");
                m.SetTexture("_BaseMap", null); m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.SetColor("_BaseColor", new Color(.55f, .58f, .58f, a)); m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", smooth);
            }
            void Glow(Color c, bool map = false) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c); if (map) m.SetTexture("_EmissionMap", diff); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            m.SetFloat("_Smoothness", .25f); m.SetColor("_BaseColor", Color.white);
            if (diff != null) m.SetTexture("_BaseMap", diff);
            Normal(normal, 1f);
            if (mask != null) { m.SetTexture("_MetallicGlossMap", mask); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", .85f); m.SetTexture("_OcclusionMap", mask); m.EnableKeyword("_OCCLUSIONMAP"); m.SetFloat("_OcclusionStrength", 1f); }
            if (tint.Length > 0 && set != "cloth") { if (tints.TryGetValue(tint, out var colour)) m.SetColor("_BaseColor", colour); else Missing.Add("tint " + tint); }
            var plain = true;
            switch (set)
            {
                case "cloth": Plain(1f, 1f, 1f, .06f); m.SetColor("_BaseColor", cloths[tint]); Normal(Map("denim_fabric_normal"), .7f, 7f); break;
                case "canvas": m.SetColor("_BaseColor", new Color(.56f, .55f, .52f)); m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LedgeBuild.Folder + "canvas.png")); m.SetFloat("_Smoothness", .05f); Normal(Map("denim_fabric_normal"), .5f, 9f); break;
                case "iron": Plain(.045f, .046f, .048f, .42f, .55f); if (tint == "rusty") { m.SetTexture("_BaseMap", Map("rust_coarse_01_diff")); m.SetColor("_BaseColor", new Color(.42f, .38f, .36f)); m.SetFloat("_Metallic", .35f); Normal(Map("rust_coarse_01_normal"), .5f); } break;
                case "zinc": Plain(.27f, .28f, .285f, .42f, .7f); break;
                case "frame": m.SetTexture("_BaseMap", Map("painted_plaster_wall_diff")); Plain(.50f, .49f, .46f, .3f); if (tint == "ash") m.SetColor("_BaseColor", new Color(.24f, .24f, .24f)); break;
                case "rope": Plain(.27f, .24f, .19f, .08f); break;
                case "cable": Plain(.018f, .018f, .019f, .45f); break;
                case "copper": Plain(.80f, .42f, .27f, .74f, 1f); Normal(Map("brass_pot_01_normal"), .35f); break;
                case "tin": Plain(.62f, .61f, .59f, .72f, 1f); break;
                case "bark": m.SetTexture("_BaseMap", Map("bark_debris_01_diff")); m.SetColor("_BaseColor", new Color(.52f, .50f, .48f)); Normal(Map("bark_debris_01_normal"), 1f); break;
                case "wood_ends": m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LedgeBuild.Folder + "ends.png")); m.SetFloat("_Smoothness", .1f); break;
                case "note": m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LedgeBuild.Folder + "paper.png")); m.SetFloat("_Smoothness", .08f); break;
                case "bulb": Plain(1f, .8f, .5f, .8f); Glow(new Color(1f, .60f, .26f) * 9f); break;
                case "lamp": Plain(1f, .8f, .5f, .5f); Glow(new Color(1f, .60f, .27f) * 5f); break;
                case "skin": m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LedgeBuild.Folder + "skin.png")); m.SetColor("_BaseColor", new Color(.62f, .56f, .53f)); m.SetFloat("_Smoothness", .30f); break;
                case "knit": m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LedgeBuild.Folder + "knit.png")); m.SetFloat("_Smoothness", .04f); Normal(AssetDatabase.LoadAssetAtPath<Texture2D>(LedgeBuild.Folder + "knit_normal.png"), 1f); break;
                case "hair": Plain(.035f, .028f, .023f, .35f); break;
                case "leather": Plain(.035f, .028f, .024f, .4f); break;
                case "eye": Plain(.35f, .33f, .30f, .85f); break;
                case "concrete_pavement": m.SetTexture("_BaseMap", Map("grey_plaster_02_diff")); Normal(Map("grey_plaster_02_normal"), 1f); m.SetColor("_BaseColor", new Color(.6f, .6f, .6f)); break;
                default: plain = false; break;
            }
            if (!plain)
            {
                if (set.EndsWith("_glass") || set == "exterior_aircon_unit_02") Clear(set.StartsWith("industrial_wall") || set.StartsWith("street_lamp") ? .30f : .10f);
                if (set.Contains("glass_") && set.StartsWith("wine")) { m.SetFloat("_Smoothness", .95f); m.SetFloat("_Metallic", 0f); }
                if (set.Contains("_wine_")) Plain(.10f, .015f, .012f, .9f);
                if (set.EndsWith("lamp_glass") && !set.StartsWith("street")) Glow(new Color(1f, .66f, .34f) * 4f);
                if (set == "street_lamp_02_bulb" || set == "brass_candleholders_flame") { Plain(1f, .8f, .5f, .5f); Glow(new Color(1f, .62f, .28f) * 9f); }
                if (Regex.IsMatch(set, "^(fern_02|nettle_plant|periwinkle_plant|potted_plant_01_leaves|weed_plant_02|wooden_broom_bristles|wine_bottles_01_(seal_cork|ftero|clearwater|intertwine).*)")) Cut();
                if (set == "hanging_picture_frame_02_artwork") { m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LedgeBuild.Folder + "picture.png")); m.SetColor("_BaseColor", new Color(.9f, .9f, .9f)); m.SetFloat("_Smoothness", .3f); }
                if (set == "standing_chalkboard_01_board") { m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LedgeBuild.Folder + "board.png")); }
                if (set == "worn_corrugated_iron" || set.StartsWith("grey_roof") || set.StartsWith("roof_slates")) Two();
                if (set == "vintage_telephone_wall_clock") m.SetColor("_BaseColor", new Color(1.15f, 1f, 1f));
                if (diff == null && !set.EndsWith("_glass") && !set.Contains("wine") && !set.EndsWith("bulb") && !set.EndsWith("flame")) Missing.Add("texture " + set);
            }
        }
    }
}
