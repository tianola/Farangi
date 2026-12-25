using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StorybookFarm.Rim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Plays the built game without a person. -gorgeDay farmer|courier|explorer lives whole days ([-gorgeDays n] [-gorgeSpeed n]);
    /// -gorgeHands walks to each thing and uses it with real key presses. Both take [-gorgePictures folder].
    /// </summary>
    public sealed class GorgePlayer : MonoBehaviour
    {
        private GorgeClient _client; private string _folder; private int _wrong, _shots; private readonly List<float> _frames = new List<float>(); private IEnumerator<GorgeInput> _walk; private GorgeBot _bot; private float _took; private string _scene; private int _under, _looked;
        private GorgeGame Game => _client.Link.Game; private PlayerState Me => Game.Find(_client.Link.Me); private GorgeState State => Game.State;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (!GorgeClient.Has("-gorgeDay") && !GorgeClient.Has("-gorgeHands")) return; var c = FindAnyObjectByType<GorgeClient>(); if (c == null) return; var p = c.gameObject.AddComponent<GorgePlayer>(); p._client = c; p._folder = GorgeClient.Arg("-gorgePictures"); if (p._folder != null) Directory.CreateDirectory(p._folder);
        }

        private void Check(bool ok, string what) { Debug.Log($"[Gorge] {(ok ? "ok" : "WRONG")} {what}"); if (!ok) _wrong++; }
        private IEnumerator Start() { QualitySettings.vSyncCount = 0; yield return new WaitForSecondsRealtime(3f); _bot = new GorgeBot(Game, _client.Link.Me) { Style = GorgeClient.Arg("-gorgeDay") ?? GorgeBot.Courier }; yield return GorgeClient.Has("-gorgeDay") ? Days() : Hands(); Rates(); Debug.Log($"[Gorge] done, {_wrong} wrong, {_shots} pictures"); Application.Quit(_wrong == 0 ? 0 : 3); }

        private void Update() { if (Time.unscaledTime > 4f) _frames.Add(Time.unscaledDeltaTime); }
        private void Rates() { var s = _frames.OrderBy(v => v).ToArray(); if (s.Length > 20) Debug.Log($"[Gorge] {s.Length} frames, middle {1f / s[s.Length / 2]:0} fps, slow twentieth {1f / s[s.Length * 95 / 100]:0} fps, slow hundredth {1f / s[s.Length * 99 / 100]:0} fps, slowest {s[^1] * 1000f:0} ms, {Screen.width}x{Screen.height}, drawn at {((UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline).renderScale:0.00}"); }
        private IEnumerator Picture(string name) { yield return new WaitForEndOfFrame(); if (_folder == null) yield break; var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, $"{++_shots:00}-{name}.png"), t.EncodeToPNG()); Destroy(t); }

        // The body must be in the picture and stand on something that is drawn.
        private void Watch()
        {
            var b = Me.body; if (b.mode != Mode.Walk) return; var self = _client.Look.Actor(_client.Link.Me); if (self == null) return; _looked++; if (Physics.Raycast(self.At + Vector3.up * .9f, Vector3.down, out var hit, 3f)) { if (Mathf.Abs(hit.point.y - self.At.y) > .35f) { _under++; if (_under < 12) Debug.Log($"[Gorge] stands {self.At.y - hit.point.y:0.00} m off the {hit.collider.transform.parent.name}/{hit.collider.name} at {self.At}"); } } else { _under++; if (_under < 12) Debug.Log($"[Gorge] nothing under {self.At}"); }
        }

        private string Scene() { var b = Me.body; var y = b.y; return b.mode + " " + (y > -1f ? (b.x > 8f && b.z < -14f ? "house" : b.x < -8f && b.z < -10f ? "field" : "farm") : y > -14f ? "stairs" : y > -20f ? b.z > 24f ? "across" : "square" : y > -38f ? b.z > 24f ? "far town" : "lane" : y > -60f ? b.z > 24f ? "far fronts" : "fronts" : "low"); }

        private IEnumerator Days()
        {
            var days = int.Parse(GorgeClient.Arg("-gorgeDays") ?? "1"); _client.Speed = int.Parse(GorgeClient.Arg("-gorgeSpeed") ?? "4");
            for (var d = 0; d < days; d++)
            {
                var day = State.day; var plan = _bot.Day().GetEnumerator(); var over = false; _client.Puppet = () => { if (over) return new GorgeInput { yaw = Me.body.yaw }; if (!plan.MoveNext()) { over = true; return new GorgeInput { yaw = Me.body.yaw }; } return plan.Current; };
                var began = Time.unscaledTime; while (!over && Time.unscaledTime - began < 900f)
                {
                    Watch(); var s = Scene(); if (s != _scene) { _scene = s; _took = Time.unscaledTime + 1.2f; } if (_took > 0f && Time.unscaledTime > _took) { _took = 0f; if (Scene() == _scene) yield return Picture(_scene.Replace(' ', '-').ToLowerInvariant()); } yield return null;
                }
                Check(over && State.day == day + 1, $"day {day} ended after {(Time.unscaledTime - began):0} s, {State.coins} coins, {_bot.Parcels} parcels, {_bot.Finds} finds"); 
            }
            Check(_bot.Trouble.Count == 0, "no trouble " + string.Join("; ", _bot.Trouble)); Check(_under * 50 < _looked, $"the feet are on what is drawn, {_under} of {_looked} frames off");
        }

        // ---- the same hands as a person ----

        private static IEnumerator Press(float seconds, params Key[] keys) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys)); yield return new WaitForSecondsRealtime(seconds); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return new WaitForSecondsRealtime(.25f); }
        private IEnumerator Go(string spot) { _client.Speed = 8; var plan = _bot.Go(spot).GetEnumerator(); var over = false; _client.Puppet = () => { if (!over && plan.MoveNext()) return plan.Current; over = true; return new GorgeInput { yaw = Me.body.yaw }; }; var limit = Time.unscaledTime + 90f; while (!over && Time.unscaledTime < limit) yield return null; _client.Puppet = null; _client.Speed = 1; Check(over, "reaches " + spot); yield return new WaitForSecondsRealtime(.4f); }
        private IEnumerator Use(string spot, string verb) { yield return Go(spot); Check(_client.Offer?.Verb == verb, $"{spot} offers {_client.Offer?.Verb ?? "nothing"} {_client.Offer?.Why}: {_client.Hud.HintText}"); yield return Press(.08f, Key.E); }
        private IEnumerator Panel(string spot, string verb, string shot) { yield return Use(spot, verb); Check(_client.Hud.Open, spot + " opens its panel"); yield return Picture(shot); }
        private IEnumerator Shut() { yield return Press(.08f, Key.Escape); Check(!_client.Hud.Open && !_client.Hud.Reading && !_client.Paused, "Esc closes it"); }

        private IEnumerator Hands()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); // someone may be typing
            InputSystem.AddDevice<Keyboard>().MakeCurrent(); InputSystem.AddDevice<Mouse>().MakeCurrent(); yield return new WaitForSecondsRealtime(.5f); yield return Picture("wakes"); var yaw = _client.Yaw; InputSystem.QueueStateEvent(Mouse.current, new MouseState { delta = new Vector2(200f, 0f) }); yield return new WaitForSecondsRealtime(.3f); Check(_client.Yaw - yaw > 5f, "the mouse turns the view");
            yield return Go("well"); foreach (var (key, side) in new[] { (Key.W, 0f), (Key.S, 180f), (Key.A, -90f), (Key.D, 90f) }) { var from = Me.body.At; yield return Press(.5f, key); var gone = Me.body.At - from; var way = Mathf.Atan2(gone.x, gone.z) * Mathf.Rad2Deg; Check(new Vector2(gone.x, gone.z).magnitude > .4f && Mathf.Abs(Mathf.DeltaAngle(way, _client.Yaw + side)) < 40f, $"{key} walks, {new Vector2(gone.x, gone.z).magnitude:0.0} m"); }
            yield return Press(.1f, Key.V); Check(_client.Close_, "V looks through the eyes"); yield return new WaitForSecondsRealtime(.4f); yield return Picture("eyes"); yield return Press(.1f, Key.V); Check(!_client.Close_, "V goes back behind");
            yield return Use("soil1", "sow"); Check(State.beds[0].crop != null, "E sows"); yield return Use("well", "fill"); Check(Me.water == GorgeGame.CanHolds, "E fills the can"); yield return Use("soil1", "water"); Check(State.beds[0].wet, "E waters"); yield return Picture("sown");
            yield return Press(.1f, Key.Tab); Check(_client.Hud.Open, "Tab opens the basket"); yield return Picture("basket"); yield return Press(.1f, Key.Tab); Check(!_client.Hud.Open, "Tab closes it"); yield return Panel("chest", "chest", "chest"); yield return Shut(); yield return Panel("stove", "cook", "stove"); yield return Shut(); yield return Use("phone0", "answer"); yield return Picture("phone"); Check(!string.IsNullOrEmpty(_client.Hud.Line), "the telephone says something");
            yield return Panel("shop", "shop", "shop"); var coins = State.coins; _client.Hud.Press(_client.Hud.Rows - 2); yield return new WaitForSecondsRealtime(.3f); Check(State.coins != coins || coins < 5, $"a row of the shop does its work, {coins} to {State.coins} coins"); yield return Shut(); yield return Use("cafe", "buy"); Check(GorgeItems.Count(Me.basket, GorgeItems.Coffee) > 0 || State.coins < 9, "E buys a coffee"); yield return Use("basket", "read"); Check(_client.Hud.Reading, "a note opens"); yield return Picture("note"); yield return Press(.08f, Key.E); Check(!_client.Hud.Reading, "E folds it"); yield return Use("depot", "takeParcel"); Check(State.parcels.Any(p => p.by == _client.Link.Me), "E takes a parcel"); yield return Picture("depot");
            yield return Panel("lender", "pay", "lender"); yield return Shut(); yield return Panel("hoist1", "hoist", "hoist"); yield return Shut(); var climb = Game.Place.Climbs.First(c => c.Shift == null); yield return Press(.1f, Key.Escape); Check(_client.Paused, "Esc stops it"); var clock = State.clock; yield return Picture("pause"); yield return new WaitForSecondsRealtime(.6f); Check(State.clock == clock, "the day waits"); yield return Shut(); yield return new WaitForSecondsRealtime(.4f); Check(State.clock > clock, "the day goes on");
            var save = GorgeClient.Arg("-gorgeSave"); _client.Link.Close(); if (save != null) Check(File.Exists(save), "the farm is on the disk");
        }
    }
}
