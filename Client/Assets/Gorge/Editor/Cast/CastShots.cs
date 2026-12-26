using System.IO;
using StorybookFarm.Rim;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace StorybookFarm.Gorge
{
    public static partial class GorgeBuild
    {
        /// <summary>The figures of Art/Cast standing in the yard, photographed with the light of the game. Needs the made scene.</summary>
        public static void CastShots()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            var folder = RimBuild.Arg("-gorgeShots"); Directory.CreateDirectory(folder); var before = RimBuild.Swap();
            try
            {
                var look = Object.FindAnyObjectByType<GorgeLook>(); var cam = look.View; cam.enabled = false; Shader.SetGlobalFloat("_RimGrey", 0f);
                var foe = look.Templates[System.Array.FindIndex(look.Templates, t => t.Id == "foe")].What;
                var like = GorgeCastBody.Cloth(foe);
                var at = new Vector3(7f, 0f, -7f); var eye = new Vector3(10.6f, 1.7f, -10.8f);
                foreach (var hour in new[] { 12f, 20f })
                    foreach (var act in new[] { "idle", "walk", "wind", "tug", "open" })
                    {
                        var body = GorgeCastBody.Make("gatherer", like); body.GetComponent<SkinnedMeshRenderer>().forceMatrixRecalculationPerRender = true;
                        var walking = act == "walk"; var turn = Quaternion.LookRotation(walking ? Vector3.Cross(Vector3.up, eye - at).normalized : new Vector3(eye.x - at.x, 0f, eye.z - at.z).normalized);
                        body.transform.SetPositionAndRotation(at, turn); var state = new FoeState { kind = GorgeGame.Thief, act = walking ? "come" : act };
                        for (var i = 0; i < 40; i++) { if (walking) body.transform.position += turn * Vector3.forward * .05f; body.Show(state, .1f, .05f); }
                        body.transform.position = at;
                        look.Settle(eye, hour * 60f); look.Air.Push(.5f); look.Air.Push(0f);
                        var target = new RenderTexture(1200, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                        var twin = Object.Instantiate(cam.gameObject).GetComponent<Camera>(); twin.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at + Vector3.up * .9f - eye)); twin.fieldOfView = 42f; twin.aspect = 4f / 3f;
                        for (var i = 0; i < 3; i++) RenderPipeline.SubmitRenderRequest(twin, new RenderPipeline.StandardRequest { destination = target });
                        RenderTexture.active = target; var p = new Texture2D(1200, 900, TextureFormat.RGB24, false); p.ReadPixels(new Rect(0, 0, 1200, 900), 0, 0); p.Apply();
                        File.WriteAllBytes(Path.Combine(folder, $"cast-{hour:00}-{act}.png"), p.EncodeToPNG());
                        RenderTexture.active = null; Object.DestroyImmediate(p); Object.DestroyImmediate(twin.gameObject); target.Release(); Object.DestroyImmediate(body.gameObject);
                    }
            }
            finally { RimBuild.Restore(before); }
        }
    }
}
