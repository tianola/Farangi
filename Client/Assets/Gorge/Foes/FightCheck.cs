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
        private GorgeClient _client; private GorgeDrill _drill; private string _folder; private int _wrong, _shots; private bool _side;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Join() { if (GorgeClient.Has("-gorgeFight")) new GameObject("Fight check").AddComponent<FightCheck>(); }

        private static string Said(string name) { var a = GorgeClient.Arg(name); return string.IsNullOrEmpty(a) || a[0] == '-' ? null : a; }
        private void Check(bool ok, string what) { if (!ok) _wrong++; Debug.Log($"[Gorge] {(ok ? "ok" : "WRONG")}: {what}"); }

        private IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(3f); _client = FindAnyObjectByType<GorgeClient>(); var game = _client.Link.Game; var me = game.Find(_client.Link.Me); _folder = GorgeClient.Arg("-gorgePictures"); if (_folder != null) Directory.CreateDirectory(_folder);
            var kind = Said("-gorgeFight") ?? GorgeGame.Thief; if (!game.Knows(kind)) { Check(false, "nobody has written the foe " + kind); Application.Quit(1); yield break; }
            var home = game.HomeOf(kind); var spot = Said("-gorgeAt") ?? game.Place.Spots.FirstOrDefault(s => (s.Kind == "phone" || s.Kind == "wake") && s.Level == home)?.Id ?? "phone1"; if (game.Place.Spot(spot) == null) { Check(false, "there is no place called " + spot); Application.Quit(1); yield break; }
            game.State.clock = 60f * (float.TryParse(Said("-gorgeHour"), out var hour) ? hour : 10f); me.body.mode = Mode.Walk; me.body.At = game.Place.Spot(spot).At; var limit = Time.unscaledTime + 30f; yield return new WaitForSecondsRealtime(1f); while (_client.Look.Stream != null && !_client.Look.Stream.Ready(game, me.body.At) && Time.unscaledTime < limit) yield return null; yield return new WaitForSecondsRealtime(2f);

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
            _client.Puppet = null; Check(over, "the fight came to an end"); foreach (var t in _drill.Trouble) Check(false, t); foreach (var m in GorgeDrill.Moments) if (!_drill.Seen.Contains(m)) Check(false, "never came to: " + m);
            if (GorgeRigs.Bodies.ContainsKey(kind)) Check(off < 1.5f, $"its own body stands where the rules say, at most {off:0.00} m off"); else Debug.Log($"[Gorge] {kind} has no body of its own yet and was drawn as the dark figure");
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
