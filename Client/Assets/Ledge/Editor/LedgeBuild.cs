using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.Ledge
{
    // Puts the coffee house on the ledge together from the models of Art/Ledge, lights it and bakes it.
    // -executeMethod StorybookFarm.Ledge.LedgeBuild.Make
    public static partial class LedgeBuild
    {
        public const string Root = "Assets/Ledge/", Folder = Root + "Scene/", ScenePath = Folder + "Ledge.unity";
        private const float Gorge = 34f, Unseen = 92f;

        [Serializable] private sealed class Thing { public string model, parts, id, group; public float[] at, turn, size, middle; }
        [Serializable] private sealed class House { public int home; public string kind; public float[] at; public float turn, size; }
        [Serializable] private sealed class Bulb { public float x, y, z; }
        [Serializable] private sealed class Layout { public Thing[] things; public House[] houses; public Bulb[] bulbs; }

        private static Transform near, opposite, town, moving; private static Layout layout; private static readonly Dictionary<string, Transform> named = new Dictionary<string, Transform>();

        // Blender metres (x right, y away from the gorge, z up) to Unity.
        public static Vector3 At(float x, float y, float z) => new Vector3(-x, z, -y);
        private static Quaternion Turn(float[] q) => new Quaternion(q[1], -q[3], q[2], q[0]);

        [MenuItem("Storybook Farm/Coffee house on the ledge/Make")]
        public static void Make()
        {
            var quick = Environment.GetCommandLineArgs().Contains("-ledgeQuick");
            foreach (var f in new[] { "Scene", "Scene/Materials" }) Directory.CreateDirectory(Root + f);
            Import(); LedgeMaterials.Clear(); named.Clear(); layout = JsonUtility.FromJson<Layout>(File.ReadAllText(Root + "Made/layout.json"));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            near = new GameObject("Coffee house").transform; opposite = new GameObject("Coffee house opposite").transform; town = new GameObject("Town").transform; moving = new GameObject("Moving").transform;
            foreach (var part in new[] { "shell", "terrace", "washing", "rug" }) Fixed(Put(part, near, Vector3.zero, Quaternion.identity), part == "shell" ? 1.3f : part == "terrace" ? .8f : 0f); foreach (var r in Put("bulbs", near, Vector3.zero, Quaternion.identity).GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var thing in layout.things) Stand(thing);
            Across(); Hang(); var air = Sky(); Lights(air); Life(); Player(air); if (!quick) Probes();
            foreach (var m in LedgeMaterials.Missing) Debug.LogWarning("[Ledge] missing " + m);
            AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene, ScenePath); var before = Swap();
            try { if (!quick) Bake(); Reflections(); Pictures(); Holds(); } finally { Restore(before); }
            EditorSceneManager.SaveScene(scene, ScenePath); AssetDatabase.SaveAssets(); Debug.Log("[Ledge] made");
        }

        private static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Made/" + name + ".fbx") ?? AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Models/" + name + ".fbx") ?? throw new FileNotFoundException(name);

        public static Transform Put(string model, Transform parent, Vector3 at, Quaternion turn)
        {
            var holder = new GameObject(model).transform; holder.SetParent(parent, false); holder.localPosition = at; holder.localRotation = turn; var made = UnityEngine.Object.Instantiate(Model(model), holder, false); made.name = Model(model).name;
            foreach (var r in made.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => LedgeMaterials.Named(m == null ? "none" : m.name)).ToArray();
            return holder;
        }

        private static Transform Loose(string model, string name, Vector3 at, Quaternion turn, Transform parent = null)
        {
            var made = Put(model, parent == null ? moving : parent, at, turn); made.name = name; named[name] = made; return made;
        }

        // Detail 0 takes its bounced light from the probes instead of a lightmap.
        private static void Fixed(Transform t, float detail)
        {
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
            {
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
                r.receiveGI = detail > 0f ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes; r.scaleInLightmap = Mathf.Max(.01f, detail);
            }
        }

        private static readonly HashSet<string> held = new HashSet<string> { "water", "coffee", "sugar", "cup", "lantern", "binoculars", "basket", "lamp", "radio", "phone", "switch", "tray", "stove", "bucket", "pan", "chess", "chair", "kettle" };

        private static void Stand(Thing thing)
        {
            var root = new GameObject(thing.id.Length > 0 ? thing.id : thing.model).transform; root.SetParent(near, false); root.localPosition = At(thing.at[0], thing.at[1], thing.at[2]); root.localRotation = Turn(thing.turn); root.localScale = new Vector3(thing.size[0], thing.size[2], thing.size[1]);
            var body = Put(thing.model, root, -At(thing.middle[0], thing.middle[1], thing.middle[2]), Quaternion.identity);
            if (thing.parts.Length > 0)
            {
                var wanted = thing.parts.Split(','); var parts = body.GetComponentsInChildren<MeshRenderer>();
                if (parts.Length > 1) foreach (var r in parts) if (!wanted.Contains(r.name)) UnityEngine.Object.DestroyImmediate(r.gameObject.transform.childCount == 0 ? (UnityEngine.Object)r.gameObject : r);
            }
            if (thing.id.Length > 0) named[thing.id] = root;
            var all = root.GetComponentsInChildren<MeshRenderer>(); if (all.Length == 0) throw new Exception("nothing left of " + thing.model + " " + thing.parts);
            if (held.Contains(thing.id)) { root.SetParent(moving, true); return; }
            var box = all[0].bounds; foreach (var r in all) box.Encapsulate(r.bounds); var size = Mathf.Max(box.size.x, box.size.y, box.size.z);
            Fixed(root, size > 2.5f ? .25f : size > .75f ? .6f : 0f);
        }

        // The house on the other side is this one, seen in a mirror.
        private static void Across()
        {
            opposite.position = new Vector3(0f, 0f, Gorge); opposite.localScale = new Vector3(1f, 1f, -1f);
            foreach (Transform t in near) UnityEngine.Object.Instantiate(t.gameObject, opposite, false).name = t.name;
            foreach (var id in new[] { "stove", "tray", "phone", "lamp", "water", "coffee", "radio", "chess", "chair" }) { var copy = UnityEngine.Object.Instantiate(named[id].gameObject, opposite, false); copy.name = id; copy.transform.localPosition = named[id].position; copy.transform.localRotation = named[id].rotation; }
            foreach (var r in opposite.GetComponentsInChildren<MeshRenderer>()) { GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic); r.receiveGI = ReceiveGI.LightProbes; r.lightProbeUsage = LightProbeUsage.Off; }
        }

        private sealed class Heap { public readonly List<CombineInstance> Parts = new List<CombineInstance>(); public int Points; }

        // Hundreds of houses become a few meshes for each stretch of the gorge and each material.
        private static void Hang()
        {
            var heaps = new Dictionary<string, Heap>(); var shifted = new Dictionary<int, Mesh>(); var number = 0; var houses = 0;
            foreach (var h in layout.houses)
            {
                var at = At(h.at[0], h.at[1], h.at[2]); if ((at - new Vector3(0f, 1.5f, 1f)).magnitude > Unseen) continue;
                houses++; var full = Mathf.Abs(at.x) < 34f && Mathf.Abs(at.y) < 26f; var name = "home" + h.home + (h.kind.Length > 0 ? "_" + h.kind : full ? string.Empty : "_far"); var to = Matrix4x4.TRS(at, Quaternion.Euler(0f, -h.turn, 0f), Vector3.one * h.size);
                foreach (var f in Model(name).GetComponentsInChildren<MeshFilter>())
                {
                    var mats = f.GetComponent<MeshRenderer>().sharedMaterials; var m = to * f.transform.localToWorldMatrix;
                    for (var i = 0; i < f.sharedMesh.subMeshCount; i++)
                    {
                        var mat = Regex.Replace(mats[i].name, @"\.\d{3}$", string.Empty); var cell = (at.z > Gorge * .5f ? "far" : "near") + Mathf.FloorToInt((at.x + 96f) / 32f) + (at.y > 3f ? "up" : "down"); var key = cell + "|" + mat;
                        if (!heaps.TryGetValue(key, out var heap)) heaps[key] = heap = new Heap();
                        var mesh = f.sharedMesh; if (mat == "room") { mesh = UnityEngine.Object.Instantiate(mesh); var uv = mesh.uv; for (var k = 0; k < uv.Length; k++) uv[k].x += 31f * (number % 60); mesh.uv = uv; }
                        heap.Parts.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = m }); heap.Points += mesh.vertexCount;
                    }
                }
                number++;
            }
            var asset = Folder + "town.asset"; AssetDatabase.DeleteAsset(asset); var holder = ScriptableObject.CreateInstance<LedgeMeshes>(); AssetDatabase.CreateAsset(holder, asset); var triangles = 0L;
            foreach (var pair in heaps)
            {
                var parts = pair.Key.Split('|'); var mesh = new Mesh { name = pair.Key.Replace('|', ' '), indexFormat = IndexFormat.UInt32 }; mesh.CombineMeshes(pair.Value.Parts.ToArray(), true, true); mesh.Optimize(); mesh.UploadMeshData(false); triangles += mesh.GetIndexCount(0) / 3;
                AssetDatabase.AddObjectToAsset(mesh, holder); var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(town, false); go.GetComponent<MeshFilter>().sharedMesh = mesh; var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = LedgeMaterials.Named(parts[1]); Town(r);
            }
            foreach (var rock in new[] { "cliff_near", "cliff_far", "bridges" }) foreach (var r in Put(rock, town, Vector3.zero, Quaternion.identity).GetComponentsInChildren<MeshRenderer>()) { Town(r); if (rock == "cliff_near") { GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ContributeGI); } }
            AssetDatabase.SaveAssets(); Debug.Log($"[Ledge] town: {houses} houses, {heaps.Count} meshes, {triangles} triangles");
        }

        private static void Town(MeshRenderer r) { r.lightProbeUsage = LightProbeUsage.Off; r.receiveGI = ReceiveGI.LightProbes; }

        private static LedgeAir Sky()
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Materials/sky.mat"); if (sky == null) { sky = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(sky, Folder + "Materials/sky.mat"); }
            sky.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Sky/overcast_soil_puresky_2k.hdr")); sky.SetFloat("_Exposure", .42f); sky.SetFloat("_Rotation", 95f); sky.SetColor("_Tint", new Color(.47f, .49f, .515f));
            RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.ambientIntensity = 1f; RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.reflectionIntensity = 1f; DynamicGI.UpdateEnvironment();
            var sun = new GameObject("Daylight").AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(.80f, .88f, 1f); sun.intensity = .30f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .85f; sun.shadowBias = .03f; sun.shadowNormalBias = .3f; sun.lightmapBakeType = LightmapBakeType.Mixed; sun.transform.rotation = Quaternion.LookRotation(new Vector3(-.45f, -1f, -.42f)); RenderSettings.sun = sun;
            return new GameObject("Air").AddComponent<LedgeAir>();
        }

        private static Light Lamp(string name, Transform parent, Vector3 at, float range, float power, LightmapBakeType bake, bool shadow, Color? colour = null)
        {
            var light = new GameObject(name).AddComponent<Light>(); light.transform.SetParent(parent, false); light.transform.position = at; light.type = LightType.Point; light.range = range; light.intensity = power; light.color = colour ?? new Color(1f, .64f, .34f); light.shadows = shadow ? LightShadows.Soft : LightShadows.None; light.shadowBias = .03f; light.shadowNormalBias = .2f; light.shadowNearPlane = .05f; light.lightmapBakeType = bake; named[name] = light.transform; return light;
        }

        private static void Lights(LedgeAir air)
        {
            var halos = new List<(Transform, Color)>(); var lights = new GameObject("Lights").transform; var warm = new Color(1f, .58f, .26f);
            foreach (var b in layout.bulbs) { var l = Lamp("Bulb light", lights, At(b.x, b.y, b.z - .03f), 5.5f, .62f, LightmapBakeType.Baked, true); halos.Add((l.transform, warm * .0021f)); }
            var wall = Lamp("Wall lamp light", lights, At(2.52f, -.24f, 1.98f), 7f, 2.2f, LightmapBakeType.Mixed, true); halos.Add((wall.transform, warm * .0030f));
            var street = Lamp("Street lamp light", lights, At(4.15f, -.72f, 2.0f), 9f, 3.4f, LightmapBakeType.Mixed, true); halos.Add((street.transform, warm * .0040f));
            var lamp = Lamp("Room lamp light", lights, At(.25f, 1.75f, 1.93f), 7f, 3.0f, LightmapBakeType.Mixed, true, new Color(1f, .70f, .42f)); halos.Add((lamp.transform, warm * .0012f));
            Lamp("Room fill", lights, At(-.5f, 1.9f, 1.7f), 5f, .62f, LightmapBakeType.Realtime, false, new Color(1f, .74f, .50f)); var stove = Lamp("Stove light", lights, At(-1.74f, 2.14f, 1.02f), 4.5f, 2.4f, LightmapBakeType.Realtime, true, new Color(1f, .46f, .18f)); var coals = Lamp("Coal light", lights, At(-.55f, .62f, 1.22f), 1.7f, .55f, LightmapBakeType.Realtime, false, new Color(1f, .47f, .20f));
            foreach (var b in new[] { new Vector3(-1.5f, 2.35f, Gorge - 1.6f), new Vector3(1.6f, 2.35f, Gorge - 1.6f), new Vector3(0f, 1.9f, Gorge + 1.5f) }) { var l = Lamp("Opposite light", lights, b, 6f, 3.2f, LightmapBakeType.Realtime, false); halos.Add((l.transform, warm * .021f)); }
            air.Halos = halos.Select(h => h.Item1).ToArray(); air.HaloColours = halos.Select(h => h.Item2).ToArray();
        }

        private static void Probes()
        {
            var points = new List<Vector3>();
            for (var x = -4.5f; x <= 4.5f; x += .9f) for (var y = -2.6f; y <= 2.9f; y += .78f) foreach (var z in new[] { .15f, .9f, 1.6f, 2.35f }) if (y < -.1f || y > .45f && Mathf.Abs(x) < 2.3f) points.Add(At(x, y, z));
            foreach (var x in new[] { -9f, -5f, 0f, 5f, 9f }) foreach (var y in new[] { -5f, -9f }) foreach (var z in new[] { -3f, 1.5f, 6f }) points.Add(At(x, y, z));
            var group = new GameObject("Light probes").AddComponent<LightProbeGroup>(); group.probePositions = points.ToArray();
        }

        private static void Bake()
        {
            var path = Folder + "bake.lighting"; var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path); if (s == null) { s = new LightingSettings(); AssetDatabase.CreateAsset(s, path); }
            s.bakedGI = true; s.realtimeGI = false; s.mixedBakeMode = MixedLightingMode.IndirectOnly; s.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU; s.lightmapResolution = 34f; s.lightmapMaxSize = 2048; s.lightmapPadding = 3; s.directSampleCount = 64; s.indirectSampleCount = 512; s.environmentSampleCount = 512; s.maxBounces = 4;
            s.ao = false; s.directionalityMode = LightmapsMode.NonDirectional; s.lightmapCompression = LightmapCompression.HighQuality; s.filteringMode = LightingSettings.FilterMode.Auto; s.albedoBoost = 1.2f; s.indirectScale = 1.25f; Lightmapping.lightingSettings = s;
            var t = DateTime.Now; var ok = Lightmapping.Bake(); Debug.Log($"[Ledge] baked {ok} in {(DateTime.Now - t).TotalSeconds:0} s, {LightmapSettings.lightmaps.Length} lightmaps, {(LightmapSettings.lightProbes == null ? 0 : LightmapSettings.lightProbes.count)} probes");
        }

        private static void Reflections()
        {
            foreach (var old in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(old.gameObject);
            void One(string name, Vector3 at, Vector3 centre, Vector3 size, int importance)
            {
                var p = new GameObject("Reflections " + name).AddComponent<ReflectionProbe>(); p.transform.position = at; p.mode = ReflectionProbeMode.Custom; p.size = size; p.center = centre - at; p.boxProjection = true; p.resolution = 256; p.hdr = true; p.nearClipPlane = .05f; p.farClipPlane = 200f; p.importance = importance; p.blendDistance = .3f;
                var path = Folder + "reflections-" + name + ".exr"; if (!Lightmapping.BakeReflectionProbe(p, path)) { Debug.LogWarning("[Ledge] no reflections " + name); return; } AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); p.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
            }
            One("room", At(0f, 1.6f, 1.45f), At(0f, 1.7f, 1.27f), new Vector3(4.9f, 2.65f, 3.5f), 2); One("terrace", At(.6f, -1.5f, 1.6f), At(0f, -1.5f, 1.4f), new Vector3(9.6f, 4f, 3.2f), 1);
        }

        private static readonly (string, Vector3, Vector3, float)[] shots =
        {
            ("view", At(-.45f, 1.55f, 1.64f), At(-.75f, -20f, .2f), 62f), ("room", At(.95f, 1.15f, 1.64f), At(-1.6f, 3.2f, .95f), 70f), ("room2", At(-1.35f, 1.35f, 1.64f), At(2.0f, 2.3f, 1.0f), 70f), ("counter", At(-.5f, 1.25f, 1.64f), At(-.5f, .25f, .82f), 62f),
            ("deck", At(3.9f, -2.3f, 1.65f), At(-3f, -.7f, 1.35f), 64f), ("gorge", At(-1f, -2.3f, 1.65f), At(26f, -19f, 3.5f), 66f), ("down", At(0f, -2.75f, 1.7f), At(5f, -24f, -14f), 70f), ("front", At(1.2f, -9.5f, 2.2f), At(0f, 0f, 1f), 58f), ("across", At(-1.6f, -2.45f, 1.65f), At(-1f, -31f, 1.6f), 40f), ("lift", At(-2f, -.9f, 1.62f), At(-4.2f, -4.2f, 1.4f), 66f)
        };

        private static void Pictures()
        {
            var args = Environment.GetCommandLineArgs(); var at = Array.IndexOf(args, "-ledgeShots"); if (at < 0) return; var folder = args[at + 1]; Directory.CreateDirectory(folder);
            var camera = Camera.main; var air = UnityEngine.Object.FindAnyObjectByType<LedgeAir>(); air.Apply(); var target = new RenderTexture(1920, 1080, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var home = (camera.transform.position, camera.transform.rotation, camera.fieldOfView);
            foreach (var (name, from, to, field) in shots)
            {
                camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from)); camera.fieldOfView = field;
                for (var i = 0; i < 2; i++) RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
                var previous = RenderTexture.active; RenderTexture.active = target; var picture = new Texture2D(1920, 1080, TextureFormat.RGB24, false); picture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); picture.Apply(); RenderTexture.active = previous; File.WriteAllBytes(Path.Combine(folder, "in-" + name + ".jpg"), picture.EncodeToJPG(93)); UnityEngine.Object.DestroyImmediate(picture);
            }
            camera.transform.SetPositionAndRotation(home.position, home.rotation); camera.fieldOfView = home.fieldOfView;
        }

        // -executeMethod StorybookFarm.Ledge.LedgeBuild.Look: pictures of the saved scene, without making it again.
        public static void Look()
        {
            EditorSceneManager.OpenScene(ScenePath); var before = Swap(); try { Pictures(); Holds(); } finally { Restore(before); }
        }

        private static void Import()
        {
            AssetDatabase.Refresh(); AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "Textures", Root + "Sky" }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid); if (!(AssetImporter.GetAtPath(path) is TextureImporter t) || t.userData == "ledge") continue; t.userData = "ledge"; t.anisoLevel = 8;
                    if (path.Contains("_normal")) t.textureType = TextureImporterType.NormalMap; if (path.Contains("_mask")) { t.sRGBTexture = false; t.alphaIsTransparency = false; }
                    if (path.EndsWith(".png", StringComparison.Ordinal) && path.Contains("_diff")) { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .42f; }
                    if (path.EndsWith(".hdr", StringComparison.Ordinal)) { t.wrapModeU = TextureWrapMode.Repeat; t.wrapModeV = TextureWrapMode.Clamp; t.mipmapEnabled = false; }
                    AssetDatabase.WriteImportSettingsIfDirty(path); t.SaveAndReimport();
                }
                foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Root + "Models", Root + "Made" }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid); var m = (ModelImporter)AssetImporter.GetAtPath(path); var name = Path.GetFileNameWithoutExtension(path); if (m.userData == "ledge2") continue; m.userData = "ledge2"; m.importAnimation = false; m.animationType = ModelImporterAnimationType.None; m.importCameras = m.importLights = false; m.isReadable = true;
                    var own = Regex.IsMatch(name, "^(home|cliff|bridges|person|walk|hand|washing|bulbs)"); m.generateSecondaryUV = !own; m.importBlendShapes = false; m.secondaryUVMarginMethod = ModelImporterSecondaryUVMarginMethod.Calculate; m.secondaryUVMinLightmapResolution = 34; m.indexFormat = ModelImporterIndexFormat.Auto; m.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
        }
    }
}
