using System.Collections.Generic;
using System.IO;
using StorybookFarm.Rim;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Run from the command line: a patch of leaves drawn with the field closed, open and with a ripple passing,
    /// and the wind of the shader compared with the wind of the rules.
    /// </summary>
    public static class GorgeMagicCheck
    {
        private const float Seconds = 1234.5f;

        public static void Run()
        {
            var folder = RimBuild.Arg("-magicShots"); Directory.CreateDirectory(folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ShaderUtil.allowAsyncCompilation = false;
            CompareWind(); Pictures(folder); ReportShaders(); // the project's own render settings: the game's are made by the full build
        }

        private static void CompareWind()
        {
            var day = GorgeWindDay.From(77u, true);
            Shader.SetGlobalVector("_GorgeWind", new Vector4(day.Strength, Seconds, day.A, day.B));
            Shader.SetGlobalVector("_GorgeWind2", new Vector4(day.C, day.D, 0f, 1f));
            var points = new Vector4[64];
            for (var i = 0; i < points.Length; i++) points[i] = new Vector4(i * 3.7f - 110f, -i * 3.1f, i % 9 * 8f - 30f, 0f);
            var shader = AssetDatabase.LoadAssetAtPath<ComputeShader>("Assets/Gorge/Editor/Magic/GorgeWindCheck.compute");
            using var at = new ComputeBuffer(points.Length, 16); using var blown = new ComputeBuffer(points.Length, 16);
            at.SetData(points);
            shader.SetBuffer(0, "_Points", at); shader.SetBuffer(0, "_Winds", blown); shader.Dispatch(0, 1, 1, 1);
            var winds = new Vector4[points.Length]; blown.GetData(winds);
            var worst = 0f;
            for (var i = 0; i < points.Length; i++)
            {
                var c = GorgeWind.At(new P3(points[i].x, points[i].y, points[i].z), Seconds, day);
                worst = Mathf.Max(worst, ((Vector3)winds[i] - new Vector3(c.x, c.y, c.z)).magnitude);
            }
            Debug.Log($"[Gorge] wind: shader and rules differ by {worst:F5} at most over {points.Length} points");
        }

        private static Mesh Leaves()
        {
            var at = new List<Vector3>(); var colour = new List<Color>(); var uv = new List<Vector2>(); var seed = new List<Vector2>(); var index = new List<int>();
            var random = new System.Random(5);
            float Next() => (float)random.NextDouble();
            for (var b = 0; b < 1400; b++)
            {
                var root = new Vector3(Next() * 8f - 4f, 0f, Next() * 5f - 2f); var turn = Next() * Mathf.PI; var side = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                var tall = .5f + Next() * .7f; var own = Next(); var first = at.Count;
                for (var k = 0; k <= 4; k++)
                {
                    var h = k / 4f; var wide = .045f * (1f - h * .85f);
                    for (var s = -1; s <= 1; s += 2) { at.Add(root + Vector3.up * tall * h + side * wide * s); colour.Add(new Color(h, .4f + .6f * h, h, .5f)); uv.Add(new Vector2(s * .5f + .5f, h)); seed.Add(new Vector2(own, 0f)); }
                }
                for (var k = 0; k < 4; k++) { var v = first + k * 2; index.AddRange(new[] { v, v + 2, v + 1, v + 1, v + 2, v + 3 }); }
            }
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(at); mesh.SetColors(colour); mesh.SetUVs(0, uv); mesh.SetUVs(1, seed); mesh.SetTriangles(index, 0); mesh.RecalculateNormals();
            return mesh;
        }

        private static void Pictures(string folder)
        {
            var sun = new GameObject("sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.4f; sun.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
            var leaves = new GameObject("leaves");
            leaves.AddComponent<MeshFilter>().sharedMesh = Leaves();
            leaves.AddComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Rim/Leaf"));
            var cam = new GameObject("eye").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.02f, .03f, .05f); cam.fieldOfView = 50f;
            cam.transform.position = new Vector3(0f, 2.6f, -6.2f); cam.transform.LookAt(new Vector3(0f, .4f, .3f));
            Shader.SetGlobalColor("_RimSky", new Color(.5f, .55f, .65f)); Shader.SetGlobalColor("_RimSide", new Color(.25f, .24f, .28f)); Shader.SetGlobalColor("_RimDeep", new Color(.08f, .09f, .1f));
            Shader.SetGlobalVector("_RimWind", new Vector4(.8f, .6f, 2.1f, 3.7f)); Shader.SetGlobalVector("_RimTouch", Vector4.zero);

            void Shot(string name, Material motes = null)
            {
                var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                for (var i = 0; i < 3; i++)
                {
                    if (motes != null) Graphics.RenderPrimitives(new RenderParams(motes) { camera = cam, worldBounds = new Bounds(Vector3.zero, Vector3.one * 100f) }, MeshTopology.Triangles, 600 * 6);
                    RenderPipeline.SubmitRenderRequest(cam, new RenderPipeline.StandardRequest { destination = target });
                }
                RenderTexture.active = target;
                var picture = new Texture2D(1280, 720, TextureFormat.RGB24, false); picture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); picture.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
                RenderTexture.active = null; Object.DestroyImmediate(picture); target.Release();
            }

            Shader.SetGlobalVector("_GorgeWind2", Vector4.zero);
            Shot("off");
            var day = GorgeWindDay.From(77u, true);
            Shader.SetGlobalVector("_GorgeWind", new Vector4(day.Strength, Seconds, day.A, day.B));
            Shader.SetGlobalVector("_GorgeWind2", new Vector4(day.C, day.D, 0f, 1f));
            Shader.SetGlobalFloat("_GorgeTouchCount", 0f); Shader.SetGlobalFloat("_GorgeRippleCount", 0f);
            Shot("on");
            var at = new Vector4[GorgeRipples.Full]; var shape = new Vector4[GorgeRipples.Full]; var kind = new Vector4[GorgeRipples.Full];
            at[0] = new Vector4(0f, .5f, .3f, Seconds - .5f); shape[0] = new Vector4(8f, 1f, 6f, GorgeRipple.Tail(GorgeMatter.Sound)); kind[0] = new Vector4((float)GorgeMatter.Sound, 0f, 0f, 0f);
            Shader.SetGlobalVectorArray("_GorgeRippleAt", at); Shader.SetGlobalVectorArray("_GorgeRippleShape", shape); Shader.SetGlobalVectorArray("_GorgeRippleKind", kind); Shader.SetGlobalFloat("_GorgeRippleCount", 1f);
            var dust = new Material(Resources.Load<Shader>("GorgeMotes")); dust.SetInt("_GorgeMotesEach", 600);
            Shot("wave", dust);
            Shader.SetGlobalVector("_GorgeWind2", Vector4.zero);
        }

        private static void ReportShaders()
        {
            var bad = 0;
            foreach (var id in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Rim/Shaders", "Assets/Gorge/Magic" }))
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(id));
                if (!ShaderUtil.ShaderHasError(shader)) continue;
                bad++;
                foreach (var m in ShaderUtil.GetShaderMessages(shader)) Debug.Log($"[Gorge] Shader error {shader.name}: {m.message} {m.file}:{m.line}");
            }
            Debug.Log($"[Gorge] shaders with errors: {bad}");
        }
    }
}
