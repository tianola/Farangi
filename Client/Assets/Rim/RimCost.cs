using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.Rim
{
    /// <summary>Tells what each part of the picture costs: it takes one part away at a time and times the frame. -rimCost</summary>
    public sealed class RimCost : MonoBehaviour
    {
        private RimGame _game;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin() { if (!Environment.GetCommandLineArgs().Contains("-rimCost")) return; var g = FindAnyObjectByType<RimGame>(); g.Source = () => default; g.gameObject.AddComponent<RimCost>()._game = g; }

        private IEnumerator Time_(string what, Action off, Action on)
        {
            off(); for (var i = 0; i < 12; i++) yield return null; var t = Time.realtimeSinceStartupAsDouble; for (var i = 0; i < 50; i++) yield return null; var ms = (Time.realtimeSinceStartupAsDouble - t) * 20.0; on(); Debug.Log($"[Rim] {ms:0.0} ms  {what}");
        }
        private IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0; yield return new WaitForSeconds(3f); var u = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; void No() { }
            yield return Time_("everything", No, No); yield return Time_("half the size", () => u.renderScale = .5f, () => u.renderScale = .8f); yield return Time_("full size", () => u.renderScale = 1f, () => u.renderScale = .8f); yield return Time_("no MSAA", () => u.msaaSampleCount = 1, () => u.msaaSampleCount = 2);
            var far = u.shadowDistance; yield return Time_("no moon shadow", () => u.shadowDistance = 0f, () => u.shadowDistance = far); var f = _game.Hero.Flame; yield return Time_("no lantern shadow", () => f.shadows = LightShadows.None, () => f.shadows = LightShadows.Soft); yield return Time_("no lantern", () => f.enabled = false, () => f.enabled = true);
            var lamps = _game.Air.Lamps.Where(l => l != f).ToArray(); yield return Time_("no other lamps", () => { foreach (var l in lamps) l.enabled = false; }, () => { foreach (var l in lamps) l.enabled = true; }); var data = _game.View.GetUniversalAdditionalCameraData(); yield return Time_("no grading", () => data.renderPostProcessing = false, () => data.renderPostProcessing = true);
            var all = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude); foreach (var g in all.GroupBy(r => r.name.Split('@', '.', '_')[0].TrimEnd("0123456789 ".ToCharArray())).OrderByDescending(g => g.Count()).Take(12)) { var some = g.ToArray(); yield return Time_($"no {g.Key} ({some.Length})", () => { foreach (var r in some) r.enabled = false; }, () => { foreach (var r in some) r.enabled = true; }); }
            yield return Time_("nothing but air", () => { foreach (var r in all) r.enabled = false; }, () => { foreach (var r in all) r.enabled = true; }); yield return Time_("everything again", No, No); Application.Quit();
        }
    }
}
