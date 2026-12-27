using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StorybookFarm.Rim;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.Star
{
    /// <summary>The lamplighter at home: puts together what Art/Star/make.sh hands over, and takes its pictures.</summary>
    public static class StarBuild
    {
        private const string Folder = "Assets/Star/", Made = Folder + "Made/", ScenePath = Made + "Star.unity";
        // Blender has z up, Unity y up: the two swap places, and he looks towards -z.
        private static Vector3 From(float x, float y, float z) => new Vector3(x, z, y);

        private static Texture2D Sheet(string name, bool relief, bool colour)
        {
            var path = Made + name + ".png"; var import = AssetImporter.GetAtPath(path) as TextureImporter; if (import == null) throw new Exception("missing " + path);
            var type = relief ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (import.textureType != type || import.sRGBTexture != (colour || relief && import.sRGBTexture) || import.anisoLevel != 8 || import.maxTextureSize != 4096) { import.textureType = type; if (!relief) import.sRGBTexture = colour; import.anisoLevel = 8; import.maxTextureSize = 4096; import.mipmapEnabled = true; import.streamingMipmaps = true; import.textureCompression = TextureImporterCompression.CompressedHQ; import.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material Stuff(string name, string shader, Action<Material> set)
        {
            Directory.CreateDirectory(Made + "Materials"); var path = Made + "Materials/" + name + ".mat"; var found = Shader.Find("Star/" + shader); if (found == null) throw new Exception("no shader " + shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(found); AssetDatabase.CreateAsset(m, path); } m.shader = found; set(m); EditorUtility.SetDirty(m); return m;
        }

        private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        private static Material Mat(string n)
        {
            if (Mats.TryGetValue(n, out var m) && m != null) return m;
            if (n.StartsWith("Star")) { var s = n.Substring(4); m = Stuff(s, "Body", x => { x.SetTexture("_Map", Sheet(s + "_colour", false, true)); x.SetTexture("_Relief", Sheet(s + "_normal", true, false)); x.SetTexture("_Mask", Sheet(s + "_mask", false, false)); x.SetFloat("_Thin", s == "Skin" ? .32f : s == "Hair" ? .35f : s == "Cloth" ? .06f : s == "NookThings" ? .10f : 0f); x.SetFloat("_Ink", s == "Skin" ? .8f : s == "Hair" ? .7f : s == "NookRock" ? 0f : s == "NookWood" ? .75f : 1f); }); }
            else if (n == "EyeWhite" || n == "Iris" || n == "Pupil") m = Stuff("Eye", "Eye", x => { });
            else if (n == "Glass" || n == "Bulb") m = Stuff(n, "Glow", x => { });
            else if (n == "GlassOut") m = Stuff(n, "Glow", x => x.SetFloat("_Lit", 0f));
            else if (n == "Pot") m = Stuff(n, "Glow", x => { x.SetColor("_Hot", new Color(.9f, 2.6f, 1.5f)); x.SetColor("_Warm", new Color(.10f, .55f, .36f)); x.SetFloat("_Core", 3f); });
            else if (n == "Pane" || n == "FarPane") m = Stuff(n, "Glow", x => { x.SetColor("_Hot", new Color(1.9f, .92f, .30f)); x.SetColor("_Warm", new Color(1.2f, .46f, .10f)); x.SetFloat("_Core", 2f); });
            else m = Stuff(n, "Body", x => { x.SetColor("_Tint", n == "Far" ? new Color(.16f, .18f, .20f) : new Color(.12f, .09f, .08f)); x.SetTexture("_Mask", Texture2D.whiteTexture); x.SetFloat("_Ink", .7f); });
            return Mats[n] = m;
        }

        private static GameObject Bring(string name, Transform parent)
        {
            var path = Made + name + ".fbx"; var import = (ModelImporter)AssetImporter.GetAtPath(path);
            import.bakeAxisConversion = true; import.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; import.importNormals = ModelImporterNormals.Import; import.importTangents = ModelImporterTangents.CalculateMikk; import.importBlendShapes = true; import.importBlendShapeNormals = ModelImporterNormals.Calculate; import.isReadable = true; import.animationType = ModelImporterAnimationType.Generic; import.optimizeGameObjects = false; import.importCameras = import.importLights = false; import.skinWeights = ModelImporterSkinWeights.Standard; import.SaveAndReimport();
            var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)); o.transform.SetParent(parent, false); o.name = name; var tris = 0L;
            foreach (var r in o.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterials = r.sharedMaterials.Select(m => Mat(m == null ? "none" : m.name)).ToArray(); var glows = r.sharedMaterials[0].shader.name == "Star/Glow"; r.shadowCastingMode = glows ? ShadowCastingMode.Off : ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                if (r is SkinnedMeshRenderer s) { s.updateWhenOffscreen = true; s.quality = SkinQuality.Bone4; } var mesh = r is SkinnedMeshRenderer k ? k.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh; tris += mesh.triangles.Length / 3;
            }
            Debug.Log($"[Star] {name}: {tris} triangles, {o.GetComponentsInChildren<Renderer>().Length} parts, facing check {o.GetComponentsInChildren<Renderer>()[0].bounds}"); return o;
        }

        private static VolumeProfile Grade()
        {
            var path = Made + "Grade.asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(RimBuild.Grade()), path); var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p.TryGet<ColorAdjustments>(out var c)) { c.postExposure.Override(.50f); c.contrast.Override(16f); c.saturation.Override(4f); } if (p.TryGet<Bloom>(out var b)) { b.threshold.Override(1.15f); b.intensity.Override(.50f); } if (p.TryGet<Vignette>(out var v)) v.intensity.Override(.36f); EditorUtility.SetDirty(p); return p;
        }

        private static readonly HashSet<string> Out = new HashSet<string> { "11", "13", "16", "17", "20" };

        // -executeMethod StorybookFarm.Star.StarBuild.Make -starShots <folder>
        public static void Make()
        {
            Directory.CreateDirectory("Assets/Rim/Made"); AssetDatabase.Refresh(); Mats.Clear(); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var world = new GameObject("Star").transform; var nook = Bring("Nook", world); var ilias = Bring("Ilias", world);
            var air = world.gameObject.AddComponent<RimAir>(); var moon = new GameObject("Moonlight").AddComponent<Light>(); moon.type = LightType.Directional; moon.color = RimBuild.Hex("A9D6DC"); moon.intensity = .80f; moon.shadows = LightShadows.Soft; moon.shadowBias = .5f; moon.shadowNormalBias = .4f; moon.transform.rotation = Quaternion.LookRotation(From(.62f, .95f, -.80f)); air.Moon = moon;
            var lamps = new List<Light>(); Light Lamp(Vector3 at, string colour, float power, float range, bool shadow = false) { var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(world, false); l.transform.position = at; l.type = LightType.Point; l.color = RimBuild.Hex(colour); l.intensity = power; l.range = range; l.shadows = shadow ? LightShadows.Soft : LightShadows.None; l.shadowBias = .3f; l.shadowNormalBias = .3f; l.shadowNearPlane = .08f; lamps.Add(l); return l; }
            foreach (var r in world.GetComponentsInChildren<Renderer>())
            {
                if (!r.name.StartsWith("Light ")) continue; var id = r.name.Substring(6); if (r.transform.IsChildOf(nook.transform) && Out.Contains(id)) { r.sharedMaterials = r.sharedMaterials.Select(_ => Mat("GlassOut")).ToArray(); continue; }
                var his = r.transform.IsChildOf(ilias.transform); Lamp(r.bounds.center, "FFB061", his ? .34f : id == "Run" ? .50f : .26f, his ? 1.9f : 1.6f);
            }
            Lamp(From(-.62f, 1.55f, 1.25f), "FF9A44", 1.7f, 4.2f, true); Lamp(From(1.2f, .35f, 1.75f), "FFA24E", .55f, 3f, true); Lamp(From(1.2f, .95f, .55f), "7DF0C0", .30f, 1.6f); Lamp(From(-1.2f, -1.9f, 2.3f), "FFC890", .55f, 3.6f);
            air.Lamps = lamps.ToArray(); air.Sky = RimBuild.Bright("4C7480", .62f); air.Side = RimBuild.Bright("34525C", .52f); air.Deep = RimBuild.Bright("2E2A4C", .50f); air.Back = RimBuild.Bright("9CE0E4", .80f); air.AirMoon = RimBuild.Bright("6FB4B8", .24f); air.AirSky = RimBuild.Bright("2A4A54", .34f); air.AirDeep = RimBuild.Bright("16303C", .34f); air.AirViolet = RimBuild.Bright("3C2A72", .42f); air.Shape = new Vector4(.045f, .050f, -1.2f, .35f); air.LampAir = .011f;
            var random = new System.Random(11); var noise = new byte[32 * 32 * 32]; random.NextBytes(noise); var lattice = new Texture3D(32, 32, 32, TextureFormat.R8, false) { name = "Lattice", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; lattice.SetPixelData(noise, 0); lattice.Apply(false, false); AssetDatabase.DeleteAsset(Made + "Lattice.asset"); AssetDatabase.CreateAsset(lattice, Made + "Lattice.asset"); air.Lattice = lattice;
            RenderSettings.skybox = RimBuild.Mat("sky", "Sky"); RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            var volume = new GameObject("Grade").AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = Grade();
            var cam = new GameObject("View").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.nearClipPlane = .1f; cam.farClipPlane = 200f; cam.allowHDR = true; var more = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); more.renderPostProcessing = true; more.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; air.Near = cam.transform;
            EditorSceneManager.SaveScene(scene, ScenePath); AssetDatabase.SaveAssets(); if (RimBuild.Arg("-starShots") != null) Look();
        }

        /// <summary>The same places, once in every style.</summary>
        public static void Look()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath); var folder = RimBuild.Arg("-starShots"); Directory.CreateDirectory(folder); var before = RimBuild.Swap();
            try
            {
                ((UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline).renderScale = 1f;
                var air = UnityEngine.Object.FindAnyObjectByType<RimAir>(); var cam = Camera.main; foreach (var s in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) s.forceMatrixRecalculationPerRender = true; Shader.SetGlobalFloat("_RimGrey", 0f); air.Push(3f); air.Push(0f);
                foreach (var style in (RimBuild.Arg("-starStyles") ?? "0,1,2").Split(',')) { Shader.SetGlobalFloat("_StarStyle", int.Parse(style)); Photo(cam, From(-.42f, -5.7f, 1.50f), From(.10f, .1f, 1.24f), 31.5f, 1920, 1080, $"{folder}/all-{style}.png"); Photo(cam, From(-.55f, -2.05f, 1.72f), From(.0f, -.05f, 1.56f), 30f, 1080, 1080, $"{folder}/face-{style}.png"); }
            }
            finally { Shader.SetGlobalFloat("_StarStyle", 0f); RimBuild.Restore(before); }
        }

        private static void Photo(Camera cam, Vector3 eye, Vector3 at, float tall, int w, int h, string path)
        {
            var o = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); cam.fieldOfView = tall; cam.aspect = w / (float)h; for (var i = 0; i < 3; i++) RenderPipeline.SubmitRenderRequest(cam, new RenderPipeline.StandardRequest { destination = o });
            RenderTexture.active = o; var p = new Texture2D(w, h, TextureFormat.RGB24, false); p.ReadPixels(new Rect(0, 0, w, h), 0, 0); p.Apply(); File.WriteAllBytes(path, p.EncodeToPNG()); RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(p); o.Release();
        }
    }
}
