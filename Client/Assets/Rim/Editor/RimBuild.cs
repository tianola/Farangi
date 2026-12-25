using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("StorybookFarm.Gorge.Editor")]
namespace StorybookFarm.Rim
{
    /// <summary>Puts the corner together from the meshes Blender wrote. Nothing in the scene is placed by hand.</summary>
    public static partial class RimBuild
    {
        public const string Folder = "Assets/Rim/", Made = Folder + "Made/", TexturesFolder = Folder + "Textures/", ScenePath = Folder + "Scene/Rim.unity";
        internal static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        [StructLayout(LayoutKind.Sequential)] private struct Point { public Vector3 P; public uint N, C; public ushort U, V, S, T; }
        [Serializable] private class Lamp { public float[] p, c; public float r, i; public int plant; }
        internal static string Arg(string name, string other = null) { var a = Environment.GetCommandLineArgs(); var i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : other; }
        internal static string Raw => Arg("-rimRaw");
        internal static Material M(string n) { if (!Mats.TryGetValue(n, out var m) || m == null) Mats[n] = m = Surface(n); return m; }

        internal static (Mesh, Material[]) Load(string name, string folder = null)
        {
            using var f = new BinaryReader(File.OpenRead(Path.Combine(folder ?? Raw, name + ".msh"))); var parts = f.ReadInt32(); var points = new List<Point>(); var index = new List<int[]>(); var mats = new List<Material>();
            uint Snorm(Vector3 v) { uint B(float x) => (byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(x, -1f, 1f) * 127f); return B(v.x) | B(v.y) << 8 | B(v.z) << 16; }
            for (var k = 0; k < parts; k++)
            {
                int l = f.ReadInt32(), nv = f.ReadInt32(), nt = f.ReadInt32(); var mat = System.Text.Encoding.UTF8.GetString(f.ReadBytes(l)); float[] R(int n) { var b = f.ReadBytes(n * 4); var r = new float[n]; Buffer.BlockCopy(b, 0, r, 0, b.Length); return r; }
                float[] p = R(nv * 3), n = R(nv * 3), uv = R(nv * 2), e = R(nv * 2); var c = f.ReadBytes(nv * 4); var t = new int[nt * 3]; Buffer.BlockCopy(f.ReadBytes(nt * 12), 0, t, 0, nt * 12); var start = points.Count;
                for (var i = 0; i < nv; i++) points.Add(new Point { P = new Vector3(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]), N = Snorm(new Vector3(n[i * 3], n[i * 3 + 1], n[i * 3 + 2])), C = BitConverter.ToUInt32(c, i * 4), U = Mathf.FloatToHalf(uv[i * 2]), V = Mathf.FloatToHalf(uv[i * 2 + 1]), S = Mathf.FloatToHalf(e[i * 2]), T = Mathf.FloatToHalf(e[i * 2 + 1]) });
                for (var i = 0; i < t.Length; i++) t[i] += start; index.Add(t); mats.Add(M(mat));
            }
            var mesh = new Mesh { name = name, indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; var data = points.ToArray();
            mesh.SetVertexBufferParams(data.Length, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 2)); mesh.SetVertexBufferData(data, 0, 0, data.Length);
            mesh.subMeshCount = index.Count; for (var i = 0; i < index.Count; i++) mesh.SetTriangles(index[i], i, false); mesh.RecalculateBounds(); var b2 = mesh.bounds; b2.Expand(.3f); mesh.bounds = b2; mesh.UploadMeshData(true); AssetDatabase.AddObjectToAsset(mesh, _store); return (mesh, mats.ToArray());
        }
        internal static UnityEngine.Object _store;

        internal static GameObject Put(string mesh, Transform parent, Vector3 at, bool shadow = true, string name = null)
        {
            var (m, mats) = Load(mesh); var o = new GameObject(name ?? mesh); o.transform.SetParent(parent, false); o.transform.localPosition = at; o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = mats; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; return o;
        }
        private static Vector3 At(JsonNode n) => new Vector3(n[0].F, n[2].F, n[1].F);

        // -executeMethod StorybookFarm.Rim.RimBuild.Make -rimRaw <meshes> [-rimShots <folder>]
        public static void Make()
        {
            Mats.Clear(); _means = null; Directory.CreateDirectory(Made); Directory.CreateDirectory(Folder + "Scene"); AssetDatabase.Refresh(); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); AssetDatabase.DeleteAsset(Made + "Meshes.asset"); _store = ScriptableObject.CreateInstance<RimStore>(); AssetDatabase.CreateAsset(_store, Made + "Meshes.asset");
            var info = JsonNode.Read(File.ReadAllText(Path.Combine(Raw, "rim.json"))); var world = new GameObject("World").transform; long tris = 0;
            foreach (var g in info["groups"].Map) { var root = new GameObject(g.Key).transform; root.SetParent(world, false); foreach (var n in g.Value.List) { var o = Put(n.S, root, Vector3.zero, g.Key != "wall" && g.Key != "wallflora" && g.Key != "moss" && g.Key != "moon" && g.Key != "huts"); var m = o.GetComponent<MeshFilter>().sharedMesh; for (var k = 0; k < m.subMeshCount; k++) tris += m.GetIndexCount(k) / 3; } }
            var game = new GameObject("Rim").AddComponent<RimGame>(); var air = game.gameObject.AddComponent<RimAir>(); game.Air = air; var spots = info["spots"];
            // light
            var moon = new GameObject("Moonlight").AddComponent<Light>(); moon.type = LightType.Directional; moon.color = Hex("9ADFDA"); moon.intensity = 1.05f; moon.shadows = LightShadows.Soft; moon.shadowStrength = 1f; moon.shadowBias = .6f; moon.shadowNormalBias = .5f; var dir = At(spots["moon"]) - new Vector3(0f, 1f, 2.3f); dir.y += 13f; dir.x += 7f; moon.transform.rotation = Quaternion.LookRotation(-dir); air.Moon = moon;
            var lamps = new List<Light>(); foreach (var l in info["lights"].List) { var o = new GameObject("lamp").AddComponent<Light>(); o.transform.SetParent(world, false); o.transform.position = At(l["p"]); o.type = LightType.Point; o.color = new Color(l["c"][0].F, l["c"][1].F, l["c"][2].F).gamma; o.range = l["r"].F * 1.12f; o.intensity = l["i"].F * 2.45f * Mathf.Max(1f, l["r"].F * .22f); o.shadows = LightShadows.None; lamps.Add(o); }
            air.Lamps = lamps.OrderBy(l => (l.transform.position - new Vector3(0f, 1f, 8f)).sqrMagnitude).ToArray(); air.Sky = Bright("2C6470", .55f); air.Side = Bright("173A48", .42f); air.Deep = Bright("231F55", .60f); air.Back = Bright("7FE6DC", .55f); air.AirMoon = Bright("5FC4BC", .26f); air.AirSky = Bright("0F3F4A", .36f); air.AirDeep = Bright("063A46", .34f); air.AirViolet = Bright("4A22A0", .62f); air.Shape = new Vector4(.008f, .016f, -3f, .075f); air.LampAir = .0022f;
            RenderSettings.skybox = Mat("sky", "Sky"); RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            var volume = new GameObject("Grade").AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = Grade();
            Life(game, info, spots, world);
            var random = new System.Random(11); var noise = new byte[32 * 32 * 32]; random.NextBytes(noise); var lattice = new Texture3D(32, 32, 32, TextureFormat.R8, false) { name = "Lattice", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; lattice.SetPixelData(noise, 0); lattice.Apply(false, false); AssetDatabase.AddObjectToAsset(lattice, _store); game.Air.Lattice = lattice;
            EditorUtility.SetDirty(_store); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene, ScenePath); Debug.Log($"[Rim] scene, {tris / 1000} thousand triangles, {lamps.Count} lamps"); if (Arg("-rimShots") != null) Look();
        }

        public static void Look()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath); var folder = Arg("-rimShots"); Directory.CreateDirectory(folder); var before = Swap();
            try
            {
                var game = UnityEngine.Object.FindAnyObjectByType<RimGame>(); game.Pose(); game.Air.Push(3f); var cam = game.View;
                void Shot(string name, Vector3 eye, Vector3 at, float fov = 50f) { var t = new RenderTexture(1600, 900, 24, RenderTextureFormat.DefaultHDR) { antiAliasing = 1 }; var o = new RenderTexture(1600, 900, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); cam.fieldOfView = fov; cam.targetTexture = o; for (var i = 0; i < 3; i++) { var q = new RenderPipeline.StandardRequest { destination = o }; RenderPipeline.SubmitRenderRequest(cam, q); } cam.targetTexture = null; RenderTexture.active = o; var p = new Texture2D(1600, 900, TextureFormat.RGB24, false); p.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); p.Apply(); File.WriteAllBytes(Path.Combine(folder, name + ".png"), p.EncodeToPNG()); RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(p); t.Release(); o.Release(); }
                var h = game.Courier.position; Shot("a-main", h + new Vector3(.40f, 1.55f, -3.0f), h + new Vector3(.1f, 2.0f, 6f), 58f); Shot("b-down", new Vector3(.4f, 2.6f, 2.2f), new Vector3(.2f, -9f, 14f), 62f); Shot("c-hero", h + new Vector3(1.1f, 1.1f, 1.9f), h + new Vector3(0f, .72f, 0f), 38f); Shot("d-tree", new Vector3(1.6f, 1.5f, -2.8f), new Vector3(-4.2f, 1.9f, 1.8f), 58f); Shot("e-balcony", new Vector3(1.6f, 1.75f, -.9f), new Vector3(6f, 1.2f, 4f), 55f); Shot("f-moss", new Vector3(-1.0f, .75f, .6f), new Vector3(.6f, .25f, 2.6f), 45f); Shot("g-back", new Vector3(.8f, 1.5f, 1.2f), new Vector3(-1.2f, 1f, -4f), 60f); Shot("h-far", new Vector3(0f, 3.4f, 4f), new Vector3(0f, 8f, 30f), 32f); Shot("j-watch", new Vector3(0f, 6f, 8f), new Vector3(0f, 10f, 33f), 26f); Shot("k-wall", new Vector3(2f, 1.6f, 0f), new Vector3(8f, 2f, 1f), 50f); Shot("i-creature", game.Creature.position + new Vector3(.3f, .45f, 1.25f), game.Creature.position + new Vector3(0f, .2f, 0f), 34f);
            }
            finally { Restore(before); }
        }

        /// <summary>Just enough of a reader for the one file Blender writes.</summary>
        internal sealed class JsonNode
        {
            public Dictionary<string, JsonNode> Map; public List<JsonNode> List; public string S; public float F; public JsonNode this[int i] => List[i]; public JsonNode this[string k] => Map[k];
            public static JsonNode Read(string s) { var i = 0; return Node(s, ref i); }
            private static void Skip(string s, ref int i) { while (i < s.Length && (char.IsWhiteSpace(s[i]) || s[i] == ',' || s[i] == ':')) i++; }
            private static JsonNode Node(string s, ref int i)
            {
                Skip(s, ref i); var n = new JsonNode();
                if (s[i] == '{') { i++; n.Map = new Dictionary<string, JsonNode>(); for (Skip(s, ref i); s[i] != '}'; Skip(s, ref i)) { var k = Node(s, ref i).S; n.Map[k] = Node(s, ref i); } i++; }
                else if (s[i] == '[') { i++; n.List = new List<JsonNode>(); for (Skip(s, ref i); s[i] != ']'; Skip(s, ref i)) n.List.Add(Node(s, ref i)); i++; }
                else if (s[i] == '"') { var e = s.IndexOf('"', i + 1); n.S = s.Substring(i + 1, e - i - 1); i = e + 1; }
                else { var e = i; while (e < s.Length && ",]} \n\r\t".IndexOf(s[e]) < 0) e++; n.F = float.Parse(s.Substring(i, e - i), System.Globalization.CultureInfo.InvariantCulture); i = e; }
                return n;
            }
        }
    }
}
