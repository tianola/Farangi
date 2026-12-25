using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace StorybookFarm.Rim
{
    /// <summary>Plays the corner on its own through the same input as a person: -rimBot [-rimPictures folder].</summary>
    public sealed class RimBot : MonoBehaviour
    {
        private RimGame _game; private RimInput _now; private string _folder; private int _wrong; private readonly List<float> _frames = new List<float>(); private bool _count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin() { var a = Environment.GetCommandLineArgs(); if (!a.Contains("-rimBot")) return; var g = FindAnyObjectByType<RimGame>(); if (g == null) return; var b = g.gameObject.AddComponent<RimBot>(); b._game = g; var i = Array.IndexOf(a, "-rimPictures"); if (i >= 0) { b._folder = a[i + 1]; Directory.CreateDirectory(b._folder); } g.Source = () => { var r = b._now; b._now.Use = b._now.Menu = false; b._now.Look = Vector2.zero; return r; }; QualitySettings.vSyncCount = 0; }
        private void Update() { if (_count) _frames.Add(Time.unscaledDeltaTime); }
        private void Check(bool ok, string what) { Debug.Log($"[Rim] {(ok ? "ok" : "WRONG")} {what}"); if (!ok) _wrong++; }
        private IEnumerator Picture(string name) { yield return new WaitForEndOfFrame(); if (_folder == null) yield break; var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, name + ".png"), t.EncodeToPNG()); Destroy(t); }
        private IEnumerator Turn(float yaw, float pitch, float seconds = 1.2f) { float y = _game.Yaw, p = _game.Pitch, t = 0f, dy = Mathf.DeltaAngle(y, yaw); while (t < seconds) { t += Time.deltaTime; var k = Mathf.SmoothStep(0f, 1f, t / seconds); _now.Look = new Vector2(Mathf.DeltaAngle(_game.Yaw, y + dy * k), _game.Pitch - Mathf.Lerp(p, pitch, k)); yield return null; } }
        private IEnumerator Go(float x, float z, float limit = 9f, bool run = false)
        {
            var end = Time.time + limit; while (Time.time < end) { var d = new Vector3(x, 0f, z) - _game.Courier.position; d.y = 0f; if (d.magnitude < .22f) break; var q = Quaternion.Euler(0f, -_game.Yaw, 0f) * d.normalized; _now.Move = new Vector2(q.x, q.z); _now.Run = run; yield return null; } _now.Move = Vector2.zero; _now.Run = false; var gone = _game.Courier.position; Check(Vector2.Distance(new Vector2(gone.x, gone.z), new Vector2(x, z)) < .5f, $"walked to {x:0.0} {z:0.0}, stands at {gone}");
        }
        private IEnumerator Start()
        {
            yield return new WaitForSeconds(4f); _count = true; yield return Picture("01-start"); yield return new WaitForSeconds(1f); Check(_game.Walk.Free(_game.Courier.position.x, _game.Courier.position.z), "starts on open ground"); yield return Go(.35f, 2.2f); yield return Turn(0f, 4f); yield return new WaitForSeconds(.6f); yield return Picture("02-rim"); yield return Turn(4f, 40f); yield return new WaitForSeconds(.5f); yield return Picture("03-deep"); yield return Turn(-30f, -6f); yield return Picture("04-left"); yield return Turn(35f, -4f); yield return Picture("05-right");
            yield return Go(1.4f, .4f); yield return Turn(60f, 4f); yield return new WaitForSeconds(4f); yield return Go(2f, 1.7f); yield return Go(3.6f, 1.5f); yield return Go(4.4f, 2.6f); yield return Turn(70f, 2f); yield return Picture("06-balcony"); var ph = _game.Phone.position; yield return Go(ph.x - .75f, ph.z - .35f); yield return Turn(70f, 2f); Check(_game.NearPhone, "the telephone is within reach"); yield return new WaitForSeconds(.5f); yield return Picture("07-phone"); _now.Use = true; yield return null; yield return new WaitForSeconds(1.2f); Check(_game.Answered == 1 && _game.Listening && _game.Hud.Line == RimGame.Calls[0], "the telephone answers"); yield return Picture("08-call"); yield return new WaitForSeconds(4.5f); Check(!_game.Listening, "the call ends");
            Check(_game.People.Select(p => p.Moves).Sum() > 0, "a paper person moved while nobody looked"); yield return Go(3.6f, 1.5f); yield return Go(2f, 1.7f); yield return Go(1.2f, .3f); yield return Turn(-105f, 6f); yield return new WaitForSeconds(.8f); yield return Picture("09-people"); var before = _game.People.Select(p => p.transform.position).ToArray(); yield return new WaitForSeconds(4f); Check(Enumerable.Range(0, before.Length).All(i => (before[i] - _game.People[i].transform.position).sqrMagnitude < 1e-4f || !_game.Seen(before[i] + Vector3.up * .9f, 1.9f)), "nobody of paper moves while seen");
            var f = _game.Friend; for (var t = 0f; t < 6f; t += Time.deltaTime) { var d = f.transform.position + Vector3.up * .25f - _game.View.transform.position; var r = Quaternion.LookRotation(d).eulerAngles; var k = Mathf.Min(1f, 3f * Time.deltaTime); _now.Look = new Vector2(Mathf.DeltaAngle(_game.Yaw, r.y) * k, -Mathf.DeltaAngle(_game.Pitch, r.x) * k); yield return null; } Check(f.Stare.Frozen, $"the creature notices the stare, {f.Stare.Time:0.0} s"); yield return Picture("10-stare"); _now.Raise = true; yield return Turn(-40f, 0f); yield return new WaitForSeconds(1f); Check(!f.Stare.Frozen || f.Stare.Time < RimStare.Full, "the creature calms down"); Check(_game.Hero.Raise > .9f, "the lamp is up"); yield return Picture("11-lamp"); _now.Raise = false; yield return Go(.3f, -1.9f); yield return Turn(-160f, 4f); yield return Picture("12-door"); yield return Turn(0f, 3f); yield return Picture("13-back"); yield return Go(0f, 1f, 5f, true);
            _now.Menu = true; yield return null; yield return null; Check(_game.Paused, "Esc stops it"); yield return new WaitForSecondsRealtime(.3f); yield return Picture("14-menu"); _now.Menu = true; yield return new WaitForSecondsRealtime(.3f); Check(!_game.Paused, "Esc again goes on");
            var s = _frames.OrderBy(v => v).ToArray(); Debug.Log($"[Rim] {s.Length} frames, middle {1f / s[s.Length / 2]:0} fps, slow twentieth {1f / s[s.Length * 95 / 100]:0} fps, slowest {s[^1] * 1000f:0} ms, {_game.Hero.Steps} steps, {f.Hops} hops, {_wrong} wrong, {Screen.width}x{Screen.height} {Screen.fullScreenMode}, drawn at {((UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline).renderScale:0.00}"); Application.Quit(_wrong == 0 ? 0 : 3);
        }
    }
}
