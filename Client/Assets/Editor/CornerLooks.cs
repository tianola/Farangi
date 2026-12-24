using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.EditorBuild
{
    // Other realistic moods for the same corner, so the owner compares the look and not the subject.
    public static partial class CornerReview
    {
        private static Look look;

        private sealed class Look
        {
            public string Name; public Hour Hour; public Action<Material, string, string> Paint = (m, set, tint) => { }; public Action Add; public Action<VolumeProfile> Grade; public bool Wet; public float FarmEye;

            public GameObject Volume()
            {
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.Add<ScreenSpaceReflectionVolumeSettings>().mode.Override(Wet ? ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesOnly : ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled);
                Grade?.Invoke(profile);
                var volume = new GameObject("Look").AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 110f; volume.sharedProfile = profile;
                return volume.gameObject;
            }
        }

        private static void Mirror(UniversalRenderPipelineAsset pipeline)
        {
            var asset = new SerializedObject(pipeline); var slot = asset.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0);
            var data = UnityEngine.Object.Instantiate((UniversalRendererData)slot.objectReferenceValue);
            var mirror = ScriptableObject.CreateInstance<ScreenSpaceReflectionRendererFeature>(); mirror.name = "Wet street";
            data.rendererFeatures.Add(mirror); slot.objectReferenceValue = data; asset.ApplyModifiedPropertiesWithoutUndo();
        }

        private static readonly HashSet<string> Walls = new HashSet<string> { "rough_plaster_broken", "yellow_plaster", "red_plaster_weathered", "worn_mossy_plasterwall" };

        private static void Tint(Material m, float r, float g, float b) => m.SetColor("_BaseColor", new Color(r, g, b));

        private static void Hide(Material m) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", .9f); m.EnableKeyword("_ALPHATEST_ON"); m.SetColor("_BaseColor", Color.clear); m.renderQueue = (int)RenderQueue.AlphaTest; }

        private static void Swap(Material m, string set, float scale, float r, float g, float b)
        {
            m.SetTexture("_BaseMap", Map(set + "_diff")); m.SetTexture("_BumpMap", Map(set + "_normal")); m.SetTexture("_MetallicGlossMap", Map(set + "_mask")); m.SetTexture("_OcclusionMap", Map(set + "_mask"));
            m.SetTextureScale("_BaseMap", Vector2.one * scale); Tint(m, r, g, b);
        }

        private static Texture2D Recolour(string name, Color colour, float keep)
        {
            var source = Map(name); var copy = new RenderTexture(1024, 1024, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, copy); var previous = RenderTexture.active; RenderTexture.active = copy;
            var made = new Texture2D(1024, 1024, TextureFormat.RGBA32, true); made.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0); RenderTexture.active = previous;
            var pixels = made.GetPixels();
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i]; var c = Color.Lerp(colour * (p.grayscale * 2f), p, keep); c.a = p.a; pixels[i] = c;
            }
            made.SetPixels(pixels); made.Apply(true); made.wrapMode = TextureWrapMode.Repeat; made.anisoLevel = 8; copy.Release();
            return made;
        }

        // Smooth where water stands, rougher where the road has drained. Repeats without a seam.
        private static Texture2D Puddles(float dry)
        {
            const int n = 512; var made = new Texture2D(n, n, TextureFormat.RGBA32, true, true); var pixels = new Color[n * n];
            float Noise(float u, float v, float f)
            {
                float N(float a, float b) => Mathf.PerlinNoise(a * f + 31f, b * f + 7f);
                return Mathf.Lerp(Mathf.Lerp(N(u, v), N(u - 1f, v), u), Mathf.Lerp(N(u, v - 1f), N(u - 1f, v - 1f), u), v);
            }
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n, h = Noise(u, v, 3f) * .7f + Noise(u, v, 11f) * .3f;
                    pixels[y * n + x] = new Color(0f, 1f, 0f, Mathf.Lerp(dry, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.44f, .54f, h))));
                }
            made.SetPixels(pixels); made.Apply(true); return made;
        }

        private static void Soak(Material m, string set)
        {
            var road = set == "asphalt_02"; var flat = road || set == "concrete_pavement" || set == "cobblestone_floor_04" || set.StartsWith("paint_");
            var c = m.GetColor("_BaseColor");
            if (flat)
            {
                m.SetTexture("_MetallicGlossMap", Puddles(road ? .74f : .66f)); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", .95f);
                m.SetFloat("_BumpScale", road ? .28f : .35f); m.SetColor("_BaseColor", new Color(c.r * .42f, c.g * .43f, c.b * .46f, c.a));
            }
            else if (Walls.Contains(set) || set == "clay_roof_tiles_02" || set == "painted_plaster_wall" || set == "rustic_stone_wall_02") m.SetColor("_BaseColor", new Color(c.r * .74f, c.g * .75f, c.b * .78f, c.a));
            else if (set == "dry_ground_rocks" || set == "brown_mud_02") { m.SetFloat("_Smoothness", 1.4f); m.SetColor("_BaseColor", new Color(c.r * .5f, c.g * .48f, c.b * .47f, c.a)); }
        }

        private static readonly Dictionary<char, float[][]> Strokes = new Dictionary<char, float[][]>
        {
            ['H'] = new[] { new[] { 0f, 0f, 0f, 1f }, new[] { .6f, 0f, .6f, 1f }, new[] { 0f, .5f, .6f, .5f } },
            ['O'] = new[] { new[] { .15f, 0f, .45f, 0f, .6f, .2f, .6f, .8f, .45f, 1f, .15f, 1f, 0f, .8f, 0f, .2f, .15f, 0f } },
            ['T'] = new[] { new[] { 0f, 1f, .6f, 1f }, new[] { .3f, 0f, .3f, 1f } }, ['E'] = new[] { new[] { .6f, 0f, 0f, 0f, 0f, 1f, .6f, 1f }, new[] { 0f, .5f, .45f, .5f } },
            ['L'] = new[] { new[] { 0f, 1f, 0f, 0f, .55f, 0f } }, ['A'] = new[] { new[] { 0f, 0f, .3f, 1f, .6f, 0f }, new[] { .12f, .38f, .48f, .38f } },
            ['B'] = new[] { new[] { 0f, 0f, 0f, 1f, .4f, 1f, .52f, .88f, .52f, .64f, .4f, .52f, 0f, .52f }, new[] { .4f, .52f, .6f, .38f, .6f, .14f, .44f, 0f, 0f, 0f } },
            ['P'] = new[] { new[] { 0f, 0f, 0f, 1f, .42f, 1f, .58f, .86f, .58f, .6f, .42f, .46f, 0f, .46f } }, ['N'] = new[] { new[] { 0f, 0f, 0f, 1f, .6f, 0f, .6f, 1f } },
            ['M'] = new[] { new[] { 0f, 0f, 0f, 1f, .32f, .4f, .64f, 1f, .64f, 0f } }, ['П'] = new[] { new[] { 0f, 0f, 0f, 1f, .6f, 1f, .6f, 0f } }
        };

        private static Material Tube(Color colour)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", colour * .4f); m.SetColor("_EmissionColor", colour * 3.2f); m.EnableKeyword("_EMISSION"); return m;
        }

        private static void Sign(string text, Vector3 at, float size, bool down, Color colour)
        {
            var sign = new GameObject("Sign " + text).transform; sign.SetParent(street, false); var glow = Tube(colour); var iron = Named("iron");
            GameObject Part(PrimitiveType kind, Vector3 where, Vector3 scale, Material m) { var part = GameObject.CreatePrimitive(kind); UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>()); part.transform.SetParent(sign, false); part.transform.localPosition = where; part.transform.localScale = scale; part.GetComponent<Renderer>().sharedMaterial = m; return part; }
            void Rod(Vector3 a, Vector3 b, float thick, Material m) { Part(PrimitiveType.Cylinder, (a + b) * .5f, new Vector3(thick, (a - b).magnitude * .5f, thick), m).transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a); Part(PrimitiveType.Sphere, b, Vector3.one * thick, m); Part(PrimitiveType.Sphere, a, Vector3.one * thick, m); }
            float step = down ? 1.25f : .84f, wide = down ? .6f : text.Length * step - .24f, tall = down ? text.Length * step - .25f : 1f;
            for (var i = 0; i < text.Length; i++)
                foreach (var line in Strokes[text[i]])
                    for (var k = 0; k + 3 < line.Length; k += 2)
                    {
                        Vector3 Spot(int n) => new Vector3((line[n] + (down ? 0f : i * step) - wide * .5f) * size, (line[n + 1] + (down ? tall - 1f - i * step : 0f) - tall * .5f) * size, 0f);
                        Rod(Spot(k), Spot(k + 2), .035f, glow);
                    }
            float w = (wide * .5f + .24f) * size, h = (tall * .5f + .24f) * size;
            var back = new Material(iron); Tint(back, .006f, .006f, .008f); back.SetFloat("_Smoothness", .2f); Part(PrimitiveType.Cube, new Vector3(0f, 0f, .12f), new Vector3(w * 2f, h * 2f, .12f), back);
            Vector3[] corner = { new Vector3(-w, -h, .02f), new Vector3(w, -h, .02f), new Vector3(w, h, .02f), new Vector3(-w, h, .02f) };
            for (var i = 0; i < 4; i++) Rod(corner[i], corner[(i + 1) % 4], .022f, glow);
            foreach (var y in new[] { -.6f, .6f }) Rod(new Vector3(0f, y * h, .12f), new Vector3((at.x > 0f ? 1f : -1f) * 1.3f, y * h, .12f), .05f, iron);
            sign.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.back)); 
            Lamp(street, at + Vector3.forward * .7f, 15f, 42f); lamps[lamps.Count - 1].GetComponent<Light>().color = colour;
            Lamp(street, at + Vector3.back * .8f, 11f, 22f); lamps[lamps.Count - 1].GetComponent<Light>().color = colour;
        }

        private static void Blossom(Vector3 at, float turn, float size) => Put("island_tree_02", street, at, turn).localScale = Vector3.one * size;

        private static Look[] looks;

        private static Look[] Looks()
        {
            if (looks != null) return looks;
            var pink = new Color(1f, .10f, .42f); var cyan = new Color(.05f, .72f, 1f); var amber = new Color(1f, .42f, .06f);
            Texture2D flowers = null, autumn = null, slate = null;
            looks = new[]
            {
                new Look
                {
                    Name = "island",
                    Hour = new Hour { Name = "island", Sky = "qwantani_noon_puresky_2k", SkyLight = 1.45f, SkyLongitude = -36f, SunFrom = 32f, FarmSun = 52f, SunHeight = 50f, Sun = 4.4f, SunColour = new Color(1f, .96f, .90f), Fog = .0010f, Exposure = -.05f, Warmth = 2f },
                    Paint = (m, set, tint) =>
                    {
                        if (Walls.Contains(set) || set == "rustic_stone_wall_02") Swap(m, "painted_plaster_wall", 1f, 1.34f, 1.33f, 1.31f);
                        else if (set == "painted_plaster_wall") Tint(m, 1.25f, 1.24f, 1.22f);
                        else if (set == "wood_shutter" && tint != "crate" && tint != "grey" || set == "rough_pine_door" || set == "painted_metal_shutter") { m.SetTexture("_BaseMap", null); Tint(m, .10f, .27f, .44f); }
                        else if (set == "asphalt_02") Swap(m, "cobblestone_floor_04", 1.6f, 1.0f, 1.0f, 1.02f);
                        else if (set == "concrete_pavement") Tint(m, 1.25f, 1.22f, 1.16f);
                        else if (set.StartsWith("paint_")) Hide(m);
                        else if (set == "rough_linen") Tint(m, .86f, .85f, .80f);
                        else if (set == "sea") Tint(m, .01f, .13f, .25f);
                        else if (set == "island_tree_02_leaves") m.SetTexture("_BaseMap", flowers != null ? flowers : flowers = Recolour("island_tree_02_leaves_diff", new Color(1f, .10f, .50f), .12f));
                    },
                    Add = () => { Blossom(Down(-7.0f, 4.9f, 0f), 200f, .95f); Blossom(Down(7.1f, 8.6f, 0f), 20f, 1.05f); },
                    Grade = p => { var c = p.Add<ColorAdjustments>(); c.saturation.Override(16f); c.contrast.Override(8f); }
                },
                new Look
                {
                    Name = "rain", Wet = true, FarmEye = .55f,
                    Hour = new Hour { Name = "rain", Sky = "kloofendal_misty_morning_puresky_2k", SkyLight = .48f, SkyLongitude = -42.8f, SunFrom = -80f, FarmSun = 40f, SunHeight = 25f, Sun = .25f, SunColour = new Color(.75f, .84f, 1f), Fog = .0075f, Haze = .30f, Exposure = .85f, Warmth = -16f, Lamps = true },
                    Paint = (m, set, tint) => Soak(m, set),
                    Grade = p => { var c = p.Add<ColorAdjustments>(); c.saturation.Override(-6f); c.contrast.Override(10f); }
                },
                new Look
                {
                    Name = "neon", Wet = true, FarmEye = .55f,
                    Hour = new Hour { Name = "neon", Sky = "rogland_clear_night_2k", SkyLight = .30f, SkyLongitude = 10.4f, SunFrom = -120f, FarmSun = 60f, SunHeight = 42f, Sun = .35f, SunColour = new Color(.45f, .55f, 1f), Fog = .004f, Haze = .16f, Exposure = 1.15f, Warmth = -8f, Lamps = true },
                    Paint = (m, set, tint) => Soak(m, set),
                    Add = () =>
                    {
                        Sign("HOTEL", Down(-5.55f, 5.0f, 5.6f), .72f, true, pink); Sign("TABEPNA", Down(4.75f, 6.6f, 4.75f), .40f, false, cyan); Sign("MПAP", Down(-4.75f, 10.4f, 5.0f), .42f, false, amber);
                    },
                    Grade = p => { var c = p.Add<ColorAdjustments>(); c.saturation.Override(14f); c.contrast.Override(10f); var b = p.Add<Bloom>(); b.intensity.Override(.6f); }
                },
                new Look
                {
                    Name = "film",
                    Hour = new Hour { Name = "film", Sky = "kloofendal_misty_morning_puresky_2k", SkyLight = 1.15f, SkyLongitude = -42.8f, SunFrom = 20f, FarmSun = 40f, SunHeight = 34f, Sun = 4.2f, SunColour = new Color(1f, .82f, .58f), Fog = .0062f, Haze = .62f, Exposure = .32f, Warmth = 18f },
                    Paint = (m, set, tint) => { if (set.StartsWith("paint_")) Hide(m); else if (set == "asphalt_02") Swap(m, "cobblestone_floor_04", 1.6f, .72f, .68f, .62f); },
                    Grade = p =>
                    {
                        var c = p.Add<ColorAdjustments>(); c.saturation.Override(-30f); c.contrast.Override(14f);
                        var split = p.Add<SplitToning>(); split.shadows.Override(new Color(.36f, .47f, .50f)); split.highlights.Override(new Color(.62f, .52f, .36f)); split.balance.Override(10f);
                        p.Add<LiftGammaGain>().lift.Override(new Vector4(1f, 1f, 1f, .025f));
                        var grain = p.Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Medium2); grain.intensity.Override(.22f); grain.response.Override(.6f);
                        p.Add<Vignette>().intensity.Override(.26f);
                    }
                },
                new Look
                {
                    Name = "mountain",
                    Hour = new Hour { Name = "mountain", Sky = "kloofendal_misty_morning_puresky_2k", SkyLight = .95f, SkyLongitude = -42.8f, SunFrom = 38f, FarmSun = 38f, SunHeight = 24f, Sun = 2.5f, SunColour = new Color(1f, .87f, .72f), Fog = .0062f, Haze = .72f, Exposure = .15f, Warmth = -6f },
                    Paint = (m, set, tint) =>
                    {
                        if (Walls.Contains(set)) { var warm = set == "red_plaster_weathered" ? 1.05f : .92f; Swap(m, "rustic_stone_wall_02", 1f, .86f * warm, .87f, .88f); }
                        else if (set == "asphalt_02") Swap(m, "cobblestone_floor_04", 1.6f, .74f, .75f, .76f);
                        else if (set.StartsWith("paint_")) Hide(m);
                        else if (set == "clay_roof_tiles_02") { m.SetTexture("_BaseMap", slate != null ? slate : slate = Recolour("clay_roof_tiles_02_diff", new Color(.44f, .46f, .50f), .08f)); Tint(m, 1f, 1f, 1f); }
                        else if (set == "island_tree_02_leaves") { m.SetTexture("_BaseMap", autumn != null ? autumn : autumn = Recolour("island_tree_02_leaves_diff", new Color(.95f, .42f, .07f), .2f)); }
                        else if (set == "dry_ground_rocks") Swap(m, "leafy_grass", 1f, .62f, .62f, .46f);
                        else if (set == "hill") Tint(m, .075f, .12f, .07f);
                        else if (set == "sea") Tint(m, .05f, .075f, .035f);
                    },
                    Add = () =>
                    {
                        foreach (var home in new[] { street, farm }) foreach (Transform part in home) if (part.name == "Hills") { part.localScale = new Vector3(1f, 2.6f, 1f); part.position += home == street ? Vector3.forward * 380f : Vector3.zero; }
                        Blossom(Down(-7.2f, 4.9f, 0f), 200f, 1.3f); Blossom(Down(7.4f, 9.2f, 0f), 20f, 1.5f);
                    },
                    Grade = p => { var c = p.Add<ColorAdjustments>(); c.saturation.Override(6f); c.contrast.Override(12f); }
                }
            };
            return looks;
        }
    }
}
