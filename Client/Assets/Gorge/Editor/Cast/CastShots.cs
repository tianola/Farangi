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
                    foreach (var act in new[] { "idle", "walk", "wind", "tug", "hauled", "lost", "open", "reeling" })
                    {
                        var body = GorgeCastBody.Make("gatherer", like); body.GetComponent<SkinnedMeshRenderer>().forceMatrixRecalculationPerRender = true;
                        var walking = act == "walk"; var turn = Quaternion.LookRotation(walking ? Vector3.Cross(Vector3.up, eye - at).normalized : new Vector3(eye.x - at.x, 0f, eye.z - at.z).normalized);
                        body.transform.SetPositionAndRotation(at, turn); var state = new FoeState { kind = GorgeGame.Thief, act = walking ? "come" : act == "reeling" ? "come" : act, lean = act == "reeling" ? .85f : 0f };
                        if (act == "tug") state.pull = .4f; else if (act == "hauled") { state.act = "tug"; state.pull = 1.6f; }
                        else if (act == "lost") { state.act = "tug"; state.pull = 1.7f; body.Show(state, .1f, .05f); state.act = "miss"; }
                        for (var i = 0; i < (act == "lost" ? 6 : 40); i++) { if (walking) body.transform.position += turn * Vector3.forward * .05f; body.Show(state, .1f, .05f); }
                        body.transform.position = at;
                        Photo(look, cam, eye, at + Vector3.up * .9f, hour * 60f, Path.Combine(folder, $"cast-{hour:00}-{act}.png"));
                        Object.DestroyImmediate(body.gameObject);
                    }
                foreach (var hour in new[] { 12f, 20f })
                    foreach (var act in new[] { "idle", "walk", "wind", "press", "tug", "open", "hurt", "reeling" })
                    {
                        var body = GorgeCastBody.Make("hands", like); body.GetComponent<SkinnedMeshRenderer>().forceMatrixRecalculationPerRender = true;
                        var walking = act == "walk"; var turn = Quaternion.LookRotation(walking ? Vector3.Cross(Vector3.up, eye - at).normalized : new Vector3(eye.x - at.x, 0f, eye.z - at.z).normalized);
                        body.transform.SetPositionAndRotation(at, turn); var state = new FoeState { kind = GorgeGame.Hand, act = walking || act == "idle" || act == "reeling" ? "come" : act, lean = act == "reeling" ? .85f : 0f, pull = act == "tug" ? 1.1f : 0f };
                        for (var i = 0; i < 40; i++) { if (walking) body.transform.position += turn * Vector3.forward * .05f; body.Show(state, .1f, .05f); }
                        body.transform.position = at;
                        Photo(look, cam, eye, at + Vector3.up * .7f, hour * 60f, Path.Combine(folder, $"hands-{hour:00}-{act}.png"));
                        Object.DestroyImmediate(body.gameObject);
                    }
                // the people with names, where the made scene put them: the crowd gives them their bodies, as in the game
                var homes = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var t in homes) if (t.name.StartsWith("Back ")) t.gameObject.SetActive(true);
                foreach (var t in homes)
                {
                    if (!t.name.StartsWith("Back ")) continue; var front = t.rotation * Vector3.forward; var side = t.rotation * Vector3.right; var player = t.position + front * 1.5f + side * .5f;
                    foreach (var (name, clock, stand) in new[] { ("near", 12 * 60f, player), ("far", 20 * 60f, t.position + front * 30f), ("ten", 22 * 60f + 1f, t.position + front * 5f) })
                    {
                        for (var i = 0; i < 40; i++) look.Crowd.Show(clock, clock, .1f, stand);
                        foreach (var skin in t.GetComponentsInChildren<SkinnedMeshRenderer>()) skin.forceMatrixRecalculationPerRender = true;
                        Photo(look, cam, t.position + front * 3.4f - side * 1.1f + Vector3.up * 1.6f, t.position + Vector3.up * 1f, clock, Path.Combine(folder, $"cast-{t.name.Substring(5)}-{name}.png"));
                    }
                    t.gameObject.SetActive(false);
                }
                var four = new[] { "keeper", "lender", "carrier", "daughter" };
                foreach (var hour in new[] { 12f, 20f })
                {
                    var row = new System.Collections.Generic.List<GorgeCastBody>(); var across = Vector3.Cross(Vector3.up, at - eye).normalized;
                    for (var i = 0; i < four.Length; i++)
                    {
                        var body = GorgeCastBody.Make(four[i], like); body.GetComponent<SkinnedMeshRenderer>().forceMatrixRecalculationPerRender = true;
                        body.transform.SetPositionAndRotation(at + across * (i - 1.5f) * 1.15f, Quaternion.LookRotation(new Vector3(eye.x - at.x, 0f, eye.z - at.z).normalized)); row.Add(body);
                    }
                    for (var k = 0; k < 40; k++) for (var i = 0; i < four.Length; i++) row[i].ShowPerson(four[i], row[i].transform.position + row[i].transform.forward * 2.4f, false, .1f, 0f);
                    Photo(look, cam, eye, at + Vector3.up * .9f, hour * 60f, Path.Combine(folder, $"four-{hour:00}.png"));
                    foreach (var body in row) Object.DestroyImmediate(body.gameObject);
                }
                var argyro = look.Crowd.transform.Find("argyro");
                if (argyro == null) Debug.LogError("[Cast] Argyro has no body");
                else foreach (var (name, clock, ahead) in new[] { ("near", 12 * 60f, 1.5f), ("far", 20 * 60f, 30f) })
                {
                    var front = argyro.rotation * Vector3.forward;
                    for (var i = 0; i < 40; i++) look.Crowd.Show(clock, clock, .1f, argyro.position + front * ahead);
                    foreach (var skin in argyro.GetComponentsInChildren<SkinnedMeshRenderer>()) skin.forceMatrixRecalculationPerRender = true;
                    Photo(look, cam, argyro.position + front * 4f - argyro.right * 1.2f + Vector3.up * 1.7f, argyro.position + Vector3.up * .9f, clock, Path.Combine(folder, $"cast-argyro-{name}.png"));
                }
            }
            finally { RimBuild.Restore(before); }
        }

        private static void Photo(GorgeLook look, Camera cam, Vector3 eye, Vector3 to, float clock, string path)
        {
            look.Settle(eye, clock); look.Air.Push(.5f); look.Air.Push(0f);
            var target = new RenderTexture(1200, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var twin = Object.Instantiate(cam.gameObject).GetComponent<Camera>(); twin.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(to - eye)); twin.fieldOfView = 42f; twin.aspect = 4f / 3f;
            for (var i = 0; i < 3; i++) RenderPipeline.SubmitRenderRequest(twin, new RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target; var p = new Texture2D(1200, 900, TextureFormat.RGB24, false); p.ReadPixels(new Rect(0, 0, 1200, 900), 0, 0); p.Apply();
            File.WriteAllBytes(path, p.EncodeToPNG());
            RenderTexture.active = null; Object.DestroyImmediate(p); Object.DestroyImmediate(twin.gameObject); target.Release();
        }
    }
}
