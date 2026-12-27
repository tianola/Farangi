using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// -gorgeFoes: what goes on between a foe and a player beside blows, with a real mouse and keyboard in the built game. A knot is undone, a noose is tied to a post, somebody pulls
    /// along for a shift, a cage is climbed and robbed, the giant is climbed, and the two choices of the menu are played. Pictures go to -gorgePictures, one from the eyes and one from the side.
    /// </summary>
    [DefaultExecutionOrder(1000)] // after the game has placed its camera
    internal sealed class FoeCheck : MonoBehaviour
    {
        private GorgeClient _client; private string _folder; private int _wrong, _shots; private Vector3? _from, _to;
        private GorgeGame Game => _client.Link.Game; private PlayerState Me => Game.Find(_client.Link.Me);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Join() { if (GorgeClient.Has("-gorgeFoes")) new GameObject("Foe check").AddComponent<FoeCheck>(); }
        private void Check(bool ok, string what) { if (!ok) _wrong++; Debug.Log($"[Gorge] {(ok ? "ok" : "WRONG")}: {what}"); }

        private IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(3f); _client = FindAnyObjectByType<GorgeClient>(); _folder = GorgeClient.Arg("-gorgePictures"); if (_folder != null) Directory.CreateDirectory(_folder); QualitySettings.vSyncCount = 0;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); InputSystem.AddDevice<Keyboard>().MakeCurrent(); InputSystem.AddDevice<Mouse>().MakeCurrent();
            var press = GorgeSwingHand.Press; var wide = GorgeSwingHand.Wide; GorgeSwingHand.Press = GorgeSwingHand.Wide = false; // the choices of whoever plays here are put back at the end
            yield return Knot(); yield return Noose(); yield return Shift(); yield return Cage(); yield return Giant(); yield return Choices(); GorgeSwingHand.Press = press; GorgeSwingHand.Wide = wide; PlayerPrefs.Save();
            Debug.Log($"[Gorge] foes beside blows: {_wrong} wrong, {_shots} pictures"); Application.Quit(_wrong == 0 ? 0 : 1);
        }

        private IEnumerator Go(string spot, float hour) { _from = null; Game.State.foes.Clear(); foreach (var k in new[] { GorgeGame.Tied, GorgeGame.Unpaid, GorgeGame.Loaded }) Game.Mark("road." + k).n = 9999; Game.State.clock = hour * 60f; var b = Me.body; b.mode = Mode.Walk; b.on = null; b.At = Game.Place.Spot(spot).At; b.breath = 100f; var limit = Time.unscaledTime + 30f; yield return new WaitForSecondsRealtime(1f); while (_client.Look.Stream != null && !_client.Look.Stream.Ready(Game, b.At) && Time.unscaledTime < limit) yield return null; yield return new WaitForSecondsRealtime(1.5f); Game.State.foes.Clear(); b.breath = 100f; Me.safe = 0f; Open(); }
        // Turns the eyes to where there is most room.
        private void Open() { var h = Me.body.At; var most = 0f; for (var a = 0; a < 360; a += 30) { var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward; var clear = 0f; while (clear < 5f && Game.Ground.Stand(h.x + d.x * clear, h.y, h.z + d.z * clear, out _)) clear += .25f; if (clear > most) { most = clear; _client.Yaw = a; } } _client.Pitch = 8f; }
        private P3 Ahead(float far) { var d = Quaternion.Euler(0f, _client.Yaw, 0f) * Vector3.forward; var at = Me.body.At; at = new P3(at.x + d.x * far, at.y, at.z + d.z * far); if (Game.Ground.Stand(at.x, at.y, at.z, out var y)) at.y = y; return at; }
        private IEnumerator Until(System.Func<bool> so, float limit) { var began = Time.unscaledTime; while (!so() && Time.unscaledTime - began < limit) yield return null; }
        private IEnumerator Use(string verb) { yield return Until(() => _client.Offer?.Verb == verb, 3f); Check(_client.Offer?.Verb == verb && _client.Offer.Ok, $"{verb} is offered, the screen says: {_client.Hud.HintText}"); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.E)); yield return new WaitForSecondsRealtime(.08f); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return new WaitForSecondsRealtime(.25f); }
        private static void Hand(MouseButton? held, Vector2 by) { var m = new MouseState { delta = by }; InputSystem.QueueStateEvent(Mouse.current, held is { } b ? m.WithButton(b) : m); }
        // One pull down with a button held, and the hand up again without it.
        private IEnumerator Pull(MouseButton with) { for (var t = 0f; t < .7f; t += Time.unscaledDeltaTime) { var down = t > .25f; Hand(down ? with : (MouseButton?)null, new Vector2(0f, (down ? -520f : 900f) * Time.unscaledDeltaTime)); yield return null; } Hand(null, Vector2.zero); yield return null; }

        private IEnumerator Knot()
        {
            yield return Go("phone3", 10f); var f = Game.Rouse(GorgeGame.Tied, Ahead(3f), Me.key); f.level = Game.Place.LevelAt(Me.body.At).Id; yield return Until(() => Game.Roped(Me), 14f); Check(Game.Roped(Me), "she ties her rope around the waist"); yield return new WaitForSecondsRealtime(.4f); yield return Picture("tied", f.at);
            yield return Use("unknot"); Check(GorgeGame.HowOf(Me.body) == "knot", "both hands are at the knot: " + _client.Hud.HintText); yield return Picture("knot", f.at); for (var i = 0; i < 6 && Game.Roped(Me); i++) { yield return Pull(MouseButton.Left); yield return Pull(MouseButton.Right); } Check(!Game.Roped(Me), "the knot opens with a pull of each hand"); yield return new WaitForSecondsRealtime(.4f); Check(Game.HasHerRope, "she leaves the rope: " + _client.Hud.Line); yield return Picture("untied", f.at);
        }

        private IEnumerator Noose()
        {
            yield return Go("phone4", 10f); var home = Me.body.At; var post = Game.Place.Blocks.Where(w => Mathf.Abs(w.Y - home.y) < 1f && Mathf.Max(w.HalfX, w.HalfZ) < 1.5f).OrderBy(w => P3.Flat(new P3(w.X, w.Y, w.Z), home)).FirstOrDefault(w => Stands(w, out _)); if (post == null) { Check(false, "nothing stands near the telephone of the stage"); yield break; } Stands(post, out var beside); Me.body.At = beside; yield return new WaitForSecondsRealtime(.5f); Open();
            var f = Game.Rouse(GorgeGame.Unpaid, Ahead(3.5f), Me.key); f.level = Game.Place.LevelAt(Me.body.At).Id; yield return Until(() => f.act == "wind" && f.time > .5f, 12f); yield return Picture("aims", f.at); yield return Until(() => f.act == "noose", 8f); Check(f.act == "noose", "the noose lands"); yield return Picture("noose", f.at); yield return Use("hitch"); Check(f.act == "beam", "his end is around something that stands"); yield return Picture("beam", f.at); yield return Until(() => f.act == "leave" || f.act == "gone", 9f); Check(f.act == "leave" || f.act == "gone", "he pulls it down himself: " + _client.Hud.Line);
        }
        private bool Stands(Block w, out P3 at) { for (var a = 0; a < 8; a++) { var d = Quaternion.Euler(0f, a * 45f, 0f) * Vector3.forward; at = new P3(w.X + d.x * (w.HalfX + .8f), w.Y, w.Z + d.z * (w.HalfZ + .8f)); if (Game.Ground.Stand(at.x, at.y + .3f, at.z, out var y)) { at.y = y; return true; } } at = default; return false; }

        private IEnumerator Shift()
        {
            yield return Go("phone4", 10f); var f = Game.Rouse(GorgeGame.Unpaid, Ahead(1.6f), Me.key); f.level = Game.Place.LevelAt(Me.body.At).Id; f.act = "noose"; f.time = 0f; yield return Use("shift"); Check(GorgeGame.HowOf(Me.body) == "shift", "the hands are at his rope: " + _client.Hud.HintText); yield return Picture("shift", f.at);
            var limit = Time.unscaledTime + 60f; var held = false; while (f.act != "sits" && GorgeGame.HowOf(Me.body) == "shift" && Time.unscaledTime < limit) { var off = GorgeGame.Off(Game.Now, GorgeGame.ShiftBeat); held = off > -.06f && off < .4f; Hand(held ? MouseButton.Left : (MouseButton?)null, new Vector2(0f, (held ? -520f : 700f) * Time.unscaledDeltaTime)); yield return null; } Hand(null, Vector2.zero); Check(f.act == "sits", $"ten pulls along and he sits down, {f.step} counted: {_client.Hud.Line}"); yield return Picture("sits", f.at);
        }

        private IEnumerator Cage()
        {
            yield return Go("phone1", 10f); for (var i = 0; i < 3; i++) { var m = Game.Mark("cage." + (i + 1)); m.n = i + 1; m.f = .2f; m.text = "breath|town|0|0|0|" + Me.key; } var f = Game.Rouse(GorgeGame.Loaded, Ahead(2f)); f.level = Game.Place.LevelAt(Me.body.At).Id; f.to = f.at; yield return new WaitForSecondsRealtime(1.5f); yield return Picture("porter", f.at); Me.body.At = new P3(f.at.x - Mathf.Sin(f.yaw * Mathf.Deg2Rad) * 1.3f, f.at.y, f.at.z - Mathf.Cos(f.yaw * Mathf.Deg2Rad) * 1.3f); yield return Use("mount"); Check(Me.body.on == "foes/cage", "somebody sits on the cage"); yield return new WaitForSecondsRealtime(.6f); yield return Picture("on-the-cage", f.at);
            yield return Use("rummage"); Check(f.has != null, "it tilts when something is missing: " + _client.Hud.Line); yield return new WaitForSecondsRealtime(.5f); yield return Picture("tilts", f.at); yield return Until(() => Me.body.mode != Mode.Led, 6f); Check(Me.body.mode != Mode.Led, "and he throws the rider off"); Game.State.marks.RemoveAll(m => m.id.StartsWith("cage."));
        }

        private IEnumerator Giant()
        {
            yield return Go("gong", 20f); Me.body.breath = 100f; yield return Use("gong"); var f = Game.State.foes.FirstOrDefault(x => x.kind == GorgeGame.Giant); Check(f != null, "the gong wakes him"); if (f == null) yield break; yield return new WaitForSecondsRealtime(3.4f); yield return Picture("giant", f.at); yield return Until(() => { Me.safe = 5f; Me.body.breath = 100f; return f.act == "slam" && f.time > 1f; }, 20f); yield return Picture("giant-lifts", f.at);
            Me.safe = 0f; f.act = "stuck"; f.time = 0f; f.to = Ahead(1.2f); yield return new WaitForSecondsRealtime(.3f); yield return Picture("giant-stuck", f.at); yield return Use("scale"); Check(Me.body.on == GorgeGame.GiantAt, "the hands are on his arm: " + _client.Hud.HintText); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W)); yield return Until(() => { f.time = 0f; Me.body.breath = 100f; return Me.body.along > .9f || Me.body.mode != Mode.Led; }, 6f); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); Check(Me.body.along > .9f && Me.body.mode == Mode.Led, $"W climbs to his elbow, {Me.body.along:0.00}"); yield return Picture("giant-climb", f.at); Game.State.foes.Clear();
        }

        // One press for a whole stroke, and a blow that is late but not too late for whoever asked for more time.
        private IEnumerator Choices()
        {
            foreach (var wide in new[] { false, true })
            {
                yield return Go("phone2", 10f); GorgeSwingHand.Press = true; GorgeSwingHand.Wide = wide; var at = Ahead(1.35f); var f = Game.Rouse(GorgeGame.Thief, at, Me.key, 40); var last = 1f; var pulse = Game.PulseOf(Me); var late = wide ? (pulse.Window(false) + pulse.Eased(false)) * .5f : 0f; var began = Time.unscaledTime;
                while (Time.unscaledTime - began < 12f) { f.act = "listen"; f.time = 0f; f.at = at; f.lean = 0f; var off = Game.PulseOf(Me).Off(Game.Now + .17) - late; if (off >= 0f && last < 0f && off - last < .3f) break; last = off; yield return null; }
                Hand(MouseButton.Left, Vector2.zero); yield return new WaitForSecondsRealtime(.06f); Hand(null, Vector2.zero); yield return Until(() => f.life < 40, .8f); Check(f.life <= 38, $"one press {(wide ? "beside the beat, with more time, " : "")}makes a strong stroke, {f.life - 40} life, it is at {f.act}"); yield return Picture(wide ? "press-wide" : "press", f.at);
            }
        }

        private IEnumerator Picture(string name, P3 other) { yield return Shot(name); _from = GorgeReach.V(Me.body.At); _to = GorgeReach.V(other); yield return null; yield return Shot(name + "-side"); _from = null; }
        private IEnumerator Shot(string name) { yield return new WaitForEndOfFrame(); if (_folder == null) yield break; var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, $"{++_shots:00}-{name}.png"), t.EncodeToPNG()); Destroy(t); }

        // Both in one picture, from whichever side has more room.
        private void LateUpdate()
        {
            if (_from is not { } a || _to is not { } b) return; var middle = (a + b) * .5f + Vector3.up * 1.4f; var way = b - a; way.y = 0f; var gap = way.magnitude; way = gap > .1f ? way / gap : Vector3.forward; var far = Mathf.Max(4.6f, gap * .95f + 2.6f); var best = Vector3.up; var most = -1f;
            foreach (var turn in new[] { 90f, -90f, 60f, -60f, 120f, -120f }) { var to = (Quaternion.Euler(0f, turn, 0f) * way + Vector3.up * .2f).normalized; var room = Physics.SphereCast(middle, .2f, to, out var hit, far) ? hit.distance - .1f : far; if (room > most + .2f) { most = room; best = to; } } var view = _client.Look.View.transform; view.position = middle + best * Mathf.Max(1.5f, most); view.LookAt(middle); Shader.SetGlobalVector("_RimPeek", Vector4.zero);
        }
    }
}
