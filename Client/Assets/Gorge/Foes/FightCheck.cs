using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// -gorgeFight [kind] [-gorgeAt spot] [-gorgeHour n]: plays one whole fight with that kind of foe in the built game, the Gatherer when none is named. With -gorgePictures folder
    /// it takes two pictures of every moment: what the player sees, and both of them from the side. The steps are those of GorgeDrill, so a level tries them with dotnet first.
    /// </summary>
    [DefaultExecutionOrder(1000)] // after the game has placed its camera
    internal sealed class FightCheck : MonoBehaviour
    {
        private GorgeClient _client; private GorgeDrill _drill; private string _folder; private int _wrong, _shots; private bool _side; private readonly System.Collections.Generic.List<float> _frames = new System.Collections.Generic.List<float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Join() { if (GorgeClient.Has("-gorgeFight")) new GameObject("Fight check").AddComponent<FightCheck>(); }

        private static string Said(string name) { var a = GorgeClient.Arg(name); return string.IsNullOrEmpty(a) || a[0] == '-' ? null : a; }
        private void Check(bool ok, string what) { if (!ok) _wrong++; Debug.Log($"[Gorge] {(ok ? "ok" : "WRONG")}: {what}"); }

        private void Update() { GorgeCost.On = true; if (GorgeCost.Frame(Time.unscaledDeltaTime * 1000f, "fight")) _frames.Add(Time.unscaledDeltaTime); }
        private void Rates(string when) { var s = _frames.OrderBy(v => v).ToArray(); _frames.Clear(); if (s.Length > 0) Debug.Log($"[Gorge] {when}: {s.Length} frames, middle {1f / s[s.Length / 2]:0} fps, slow twentieth {1f / s[s.Length * 95 / 100]:0} fps, vsync {QualitySettings.vSyncCount}, focus {Application.isFocused}"); }

        private IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(3f); _client = FindAnyObjectByType<GorgeClient>(); var game = _client.Link.Game; var me = game.Find(_client.Link.Me); _folder = GorgeClient.Arg("-gorgePictures"); if (_folder != null) Directory.CreateDirectory(_folder);
            var kind = Said("-gorgeFight") ?? GorgeGame.Thief; if (!game.Knows(kind)) { Check(false, "nobody has written the foe " + kind); Application.Quit(1); yield break; }
            var home = game.HomeOf(kind); var spot = Said("-gorgeAt") ?? game.Place.Spots.FirstOrDefault(s => (s.Kind == "phone" || s.Kind == "wake") && s.Level == home)?.Id ?? "phone1"; if (game.Place.Spot(spot) == null) { Check(false, "there is no place called " + spot); Application.Quit(1); yield break; }
            game.State.clock = 60f * (float.TryParse(Said("-gorgeHour"), out var hour) ? hour : 10f); me.body.mode = Mode.Walk; me.body.At = game.Place.Spot(spot).At; var limit = Time.unscaledTime + 30f; yield return new WaitForSecondsRealtime(1f); while (_client.Look.Stream != null && !_client.Look.Stream.Ready(game, me.body.At) && Time.unscaledTime < limit) yield return null; yield return new WaitForSecondsRealtime(2f);
            // A window that nobody sees waits for a screen that does not draw, so the check does not wait for it.
            _frames.Clear(); yield return new WaitForSecondsRealtime(3f); Rates("waiting for the screen"); QualitySettings.vSyncCount = 0; yield return new WaitForSecondsRealtime(1f); _frames.Clear(); yield return new WaitForSecondsRealtime(3f); Rates("not waiting"); _frames.Clear();

            // A keyboard and a mouse that belong to nobody, so that whoever sits here does not take part.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); InputSystem.AddDevice<Keyboard>().MakeCurrent(); InputSystem.AddDevice<Mouse>().MakeCurrent();
            _drill = new GorgeDrill(game, me.key, kind) { Hands = true }; var plan = _drill.Run(spot).GetEnumerator(); var over = false; _client.Pitch = 10f; System.Func<GorgeInput?> walks = () => { if (!over && plan.MoveNext()) return plan.Current; over = true; return new GorgeInput { yaw = me.body.yaw }; }; _client.Puppet = walks;
            var seen = ""; var off = 0f; limit = Time.unscaledTime + 240f; while (!over && Time.unscaledTime < limit)
            {
                if (_client.Paused) { Debug.Log("[Gorge] somebody paused the game, so this run says nothing"); Application.Quit(2); yield break; }
                if (_drill.Moment != seen && _drill.Moment != "pulling") { seen = _drill.Moment; Debug.Log($"[Gorge] {seen}: {kind} is at {_drill.Foe.act}, {(_drill.Foe.at - me.body.At).Length:0.0} m away, breath {me.body.breath:0}, on the screen: {_client.Hud.Line} {_client.Hud.HintText}"); yield return Picture(seen); }
                if (_drill.Foe is { } foe && foe.act != "gone" && GorgeRigs.Bodies.ContainsKey(kind)) { var near = float.MaxValue; foreach (var b in FindObjectsByType<GorgeCastBody>(FindObjectsInactive.Exclude)) near = Mathf.Min(near, (b.transform.position - GorgeReach.V(foe.at)).magnitude); if (Time.unscaledTime > limit - 238f) off = Mathf.Max(off, near); }
                if (_drill.Reaches) { _client.Puppet = null; yield return Haul(game, me); _client.Puppet = walks; }
                yield return null;
            }
            Rates("the fight"); _client.Puppet = null; if (over && _drill.Trouble.Count == 0 && kind == GorgeGame.Thief) yield return Strokes(game, me, kind, game.Place.Spot(spot).At); Rates("the strokes"); foreach (var line in GorgeCost.Slowest(6)) Debug.Log("[Gorge] slow " + line); Check(over, "the fight came to an end"); foreach (var t in _drill.Trouble) Check(false, t); foreach (var m in GorgeDrill.Moments) if (!_drill.Seen.Contains(m)) Check(false, "never came to: " + m);
            if (kind != GorgeGame.Giant && GorgeRigs.Bodies.ContainsKey(kind)) Check(off < 1.5f, $"its own body stands where the rules say, at most {off:0.00} m off"); else Debug.Log($"[Gorge] {kind} has no body of its own yet and was drawn as the dark figure");
            Check(_drill.Trouble.Count == 0 && _drill.Part != null, $"{_drill.Part} was taken, caught after {_drill.Chased:0.0} s and pulled back in {_drill.Pulled:0.0} s"); Debug.Log($"[Gorge] the fight with {kind} at {spot}: {_wrong} wrong, {_shots} pictures"); Application.Quit(_wrong == 0 ? 0 : 1);
        }

        // What a person does: E takes hold, and the mouse goes down with the button held, up without it, and down again.
        private IEnumerator Haul(GorgeGame game, PlayerState me)
        {
            yield return null; Check(_client.Offer?.Verb == "pull" && _client.Offer.Ok, $"it can be pulled, the screen says: {_client.Hud.HintText}"); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.E)); yield return new WaitForSecondsRealtime(.08f); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            var began = Time.unscaledTime; while (Time.unscaledTime - began < .5f && GorgeGame.TugOf(me.body) != _drill.Foe.id) yield return null; Check(GorgeGame.TugOf(me.body) == _drill.Foe.id, "E takes hold of it"); began = Time.unscaledTime; var most = 0f; var shot = false;
            while (Time.unscaledTime - began < 25f && GorgeGame.TugOf(me.body) == _drill.Foe.id)
            {
                var down = (Time.unscaledTime - began) % .7f < .45f; var m = new MouseState { delta = new Vector2(0f, (down ? -430f : 700f) * Time.unscaledDeltaTime) }; InputSystem.QueueStateEvent(Mouse.current, down ? m.WithButton(MouseButton.Left) : m); most = Mathf.Max(most, _drill.Foe.pull); yield return null;
                if (!shot && most > .8f) { shot = true; _drill.Hauls(); yield return Picture("pulling"); }
            }
            InputSystem.QueueStateEvent(Mouse.current, new MouseState()); Debug.Log($"[Gorge] {most:0.00} m came out, breath {me.body.breath:0}"); _drill.Let(Time.unscaledTime - began);
        }

        // The left button lifts the hoe, the mouse goes to one side and comes back across on the beat. Whoever is struck stands still until then.
        private IEnumerator Strokes(GorgeGame game, PlayerState me, string kind, P3 home)
        {
            var one = 1f / (.075f * PlayerPrefs.GetFloat("gorge.look", 1f) * GorgeClient.HandPace); void Move(Vector2 by, bool held) { var m = new MouseState { delta = by * one }; InputSystem.QueueStateEvent(Mouse.current, held ? m.WithButton(MouseButton.Left) : m); }
            var turn = _client.Yaw; var most = 0f; var way = Vector3.forward; var side = Vector3.zero; for (var a = 0; a < 360; a += 30) { var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward; var clear = 0f; while (clear < 3.5f && game.Ground.Stand(home.x + d.x * clear, home.y, home.z + d.z * clear, out _)) clear += .25f; if (clear > most) { most = clear; way = d; turn = a; } }
            foreach (var (name, from, to) in new[] { ("right", Vector2.left, Vector2.right), ("over", Vector2.up, Vector2.down), ("under", Vector2.down, Vector2.up) })
            {
                game.State.foes.Clear(); me.body.mode = Mode.Walk; me.body.At = home; me.body.breath = 100f; me.body.swing = me.body.dazed = 0f; me.safe = 0f; _client.Yaw = turn; Move(Vector2.zero, false); yield return new WaitForSecondsRealtime(.6f);
                var at = home + new P3(way.x * 1.35f, 0f, way.z * 1.35f); var f = game.Rouse(kind, at, me.key, 40); _drill.Watch(f); if (name == "under") { f.has = "0"; f.part = "breath"; f.took = .2f; me.body.loss[Sense.Breath] = .2f; } var began = Time.unscaledTime;
                yield return Go(from, .2f); yield return Go(Vector2.zero, .1f); Check(me.body.holds, name + ": the left button lifts the hoe"); yield return Shot("stroke-" + name + "-lifted"); _side = true; yield return Go(Vector2.zero, 0f); yield return Shot("stroke-" + name + "-lifted-side"); _side = false;
                Check(f.life == 40, name + ": lifting it strikes nobody"); var frames = Time.frameCount; var last = 1f; while (Time.unscaledTime - began < 12f) { var off = game.PulseOf(me).Off(game.Now + .17); if (off >= 0f && last < 0f && off - last < .3f) break; last = off; yield return Go(Vector2.zero, 0f); }
                Debug.Log($"[Gorge] waited {Time.unscaledTime - began:0.0} s for the beat at {(Time.frameCount - frames) / Mathf.Max(.01f, Time.unscaledTime - began):0} frames a second"); var strikes = Time.unscaledTime; yield return Go((to - from) * 1.2f, .15f); while (f.life == 40 && Time.unscaledTime - strikes < .8f) yield return Go(Vector2.zero, 0f); Check(f.life <= 38 && (f.act == "hurt" || f.act == "open"), $"{name}: the stroke lands on the beat, {f.life - 40} life, it is at {f.act} and leans {f.lean:0.00}"); side = GorgeReach.V(f.at) - GorgeReach.V(at); var lies = game.Fallen().Any(x => x.Part == "breath"); _side = true; yield return null; yield return Shot("stroke-" + name + "-lands-side"); _side = false; yield return Shot("stroke-" + name + "-lands");
                if (name == "right") { var gone = Vector3.Dot(side, Quaternion.Euler(0f, 90f, 0f) * way); Check(gone > .3f && gone < 1.6f, $"the blow itself pushes it {gone:0.00} m to the right"); } if (name == "under") Check(lies, "what it carried is on the floor, the screen says: " + _client.Hud.Line + " " + _client.Hud.HintText); Move(Vector2.zero, false); yield return new WaitForSecondsRealtime(.3f);

                IEnumerator Go(Vector2 by, float seconds)
                {
                    var gone = 0f; do { var k = seconds <= 0f ? 1f : Mathf.Min(1f, gone + Time.unscaledDeltaTime / seconds); Move(by * (k - gone), true); gone = k; if (f.life == 40) { f.act = "listen"; f.time = 0f; f.at = at; f.lean = 0f; } yield return null; } while (gone < 1f);
                }
            }
            InputSystem.QueueStateEvent(Mouse.current, new MouseState());
        }

        private IEnumerator Picture(string name) { yield return Shot(name); _side = true; yield return null; yield return Shot(name + "-side"); _side = false; }
        private IEnumerator Shot(string name) { yield return new WaitForEndOfFrame(); if (_folder == null) yield break; GorgeCost.Own(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, $"{++_shots:00}-{name}.png"), t.EncodeToPNG()); Destroy(t); }

        // Both in one picture, from whichever side has more room.
        private void LateUpdate()
        {
            if (!_side || _drill?.Foe == null) return; var a = GorgeReach.V(_client.Link.Game.Find(_client.Link.Me).body.At); var b = GorgeReach.V(_drill.Foe.at); var middle = (a + b) * .5f + Vector3.up * 1.1f; var way = b - a; way.y = 0f; var gap = way.magnitude; way = gap > .1f ? way / gap : Vector3.forward; var far = Mathf.Max(3.4f, gap * .95f + 1.6f);
            var best = Vector3.zero; var most = -1f; foreach (var turn in new[] { 90f, -90f, 60f, -60f, 120f, -120f }) { var to = (Quaternion.Euler(0f, turn, 0f) * way + Vector3.up * .22f).normalized; var room = Physics.SphereCast(middle, .2f, to, out var hit, far) ? hit.distance - .1f : far; if (room > most + .2f) { most = room; best = to; } }
            var view = _client.Look.View.transform; view.position = middle + best * Mathf.Max(1.5f, most); view.LookAt(middle); Shader.SetGlobalVector("_RimPeek", Vector4.zero);
        }
    }
}
