using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// -gorgeLevels: goes into every level that has a scene of its own and out again, looks for floors that nobody has drawn, and works one handle
    /// of every kind with the mouse, with a held button and with a gamepad. The handles are put on the farm for this check only.
    /// </summary>
    public sealed partial class GorgePlayer
    {
        private IEnumerator Until(System.Func<bool> so, float limit) { var end = Time.unscaledTime + limit; while (!so() && Time.unscaledTime < end) yield return null; }

        private IEnumerator Levels()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); InputSystem.AddDevice<Keyboard>().MakeCurrent(); InputSystem.AddDevice<Mouse>().MakeCurrent(); yield return new WaitForSecondsRealtime(.5f);
            var stream = _client.Look.Stream; foreach (var piece in stream.Pieces)
            {
                Check(stream.View(piece.Level) == null, piece.Level + " is not there while nobody is near"); var home = Me.body.At; var lamps = _client.Look.Air.Lamps.Length; var full = _client.Look.Air.Lamps[0].intensity;
                foreach (var again in new[] { false, true })
                {
                    var floors = Game.Place.Decks.Where(d => d.Level == piece.Level && d.Shift == null && d.HalfX > .8f && d.HalfZ > .8f).ToArray(); var first = floors.First(d => Game.Ground.Stand(d.X, d.Y, d.Z, out _)); var began = Time.unscaledTime; Me.body.At = new P3(first.X, first.Y, first.Z); yield return Until(() => stream.View(piece.Level) != null, 20f); Check(stream.View(piece.Level) != null, $"{piece.Level} comes{(again ? " again" : "")}, after {Time.unscaledTime - began:0.0} s"); if (stream.View(piece.Level) == null) break;
                    if (!again) { yield return Until(() => _client.Hud.SignText != null, 4f); Check(_client.Hud.SignText == GorgeText.Of("level." + piece.Level), "its name is on the screen: " + _client.Hud.SignText); yield return new WaitForSecondsRealtime(.8f); yield return Picture("sign-" + piece.Level); }
                    if (!again) yield return Floors(piece.Level, floors); Me.body.At = home; yield return Until(() => stream.View(piece.Level) == null, 10f); yield return new WaitForSecondsRealtime(.6f); Check(stream.View(piece.Level) == null && _client.Look.Air.Lamps.Length == lamps, $"and it goes when nobody is near, {_client.Look.Air.Lamps.Length} of {lamps} lamps");
                }
                Check(Mathf.Abs(_client.Look.Air.Lamps[0].intensity / full - 1f) < .35f, "the lamps of the farm burn as before");
            }
            yield return Grips();
        }

        // Every floor the rules know must be drawn at the same height, at its middle and near its corners.
        private IEnumerator Floors(string level, Deck[] floors)
        {
            int seen = 0, wrong = 0; Physics.SyncTransforms(); foreach (var d in floors) foreach (var (a, b) in new[] { (0f, 0f), (.8f, .8f), (-.8f, .8f), (.8f, -.8f), (-.8f, -.8f) })
            {
                var w = d.World(d.HalfX * a, d.HalfZ * b); if (!d.Holds(w.x, w.z, out var h) || !Game.Ground.Stand(w.x, h, w.z, out var y) || Mathf.Abs(y - h) > .3f) continue; seen++; var ok = false; foreach (var hit in Physics.RaycastAll(new Vector3(w.x, h + 1.2f, w.z), Vector3.down, 1.7f)) if (Mathf.Abs(hit.point.y - h) < .3f) ok = true; if (!ok && ++wrong < 8) Debug.Log($"[Gorge] nothing is drawn under {d.Id} at {w}");
            }
            Check(seen > 0 && wrong == 0, $"{level}: {seen - wrong} of {seen} places on {floors.Length} floors are drawn where the feet are"); var n = 0; foreach (var d in floors.OrderByDescending(d => d.HalfX * d.HalfZ).Take(5)) { P3 at = d.World(0f, -d.HalfZ * .55f); if (!d.Holds(at.x, at.z, out var h) || !Game.Ground.Stand(at.x, h, at.z, out _)) continue; Me.body.At = new P3(at.x, h, at.z); _client.Yaw = n++ * 70f; _client.Pitch = 4f; yield return new WaitForSecondsRealtime(1.4f); yield return Picture(level + "-" + d.Id); }
        }

        private IEnumerator Grips()
        {
            Me.body.At = Game.Place.Spot("well").At; yield return new WaitForSecondsRealtime(1f); var x = 0f; foreach (var kind in new[] { Grip.Crank, Grip.Lever, Grip.Slide, Grip.Rope })
            {
                var spot = Me.body.At; for (var k = 0; k < 40; k++) { spot = new P3(-4f + x, 0f, -7f - k * .25f); if (Game.Ground.Stand(spot.x, spot.y, spot.z, out _) && Game.Place.Spots.All(s => (s.At - spot).Length > 2.4f)) break; } x += 2.6f; var g = Game.Place.Work(new Grip { Id = "check." + kind, Kind = kind, At = spot, Yaw = 180f, High = kind == Grip.Crank || kind == Grip.Rope ? 6f : 1f, Mass = .3f }); State.grips.Add(new GripState { id = g.Id }); Me.body.At = spot; Me.body.breath = 100f; yield return new WaitForSecondsRealtime(.7f);
                Check(_client.Offer?.Verb == "grip", $"the {kind} offers {_client.Offer?.Verb}"); yield return Press(.08f, Key.E); Check(Me.body.mode == Mode.Grip, "E takes hold of it"); yield return new WaitForSecondsRealtime(.8f); Check(_client.Look.Actor(_client.Link.Me).HandR != null, "the right hand is on it"); yield return Picture("grip-" + kind);
                var from = Game.Turned(g.Id); yield return Pull(kind, 2.2f); Check(Game.Turned(g.Id) > from + .08f, $"the mouse works it, {Game.Turned(g.Id) - from:0.00} of its way, the hand at {Me.body.hx:0.0} {Me.body.hy:0.0}"); yield return Picture("pulled-" + kind); Me.body.breath = 100f;
                yield return Press(.1f, Key.V); yield return new WaitForSecondsRealtime(.6f); yield return Picture("eyes-" + kind); yield return Press(.1f, Key.V); Game.GripOf(g.Id).at = 0f; Game.GripOf(g.Id).speed = 0f; InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.LeftShift)); yield return new WaitForSecondsRealtime(2f); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); Check(Game.Turned(g.Id) > .08f, $"a held Shift works it, {Game.Turned(g.Id):0.00}"); Check(_client.Hud.HintText != null && _client.Hud.HintText.Contains(GorgeText.Of("how." + kind)), "the screen says how: " + _client.Hud.HintText?.Replace('\n', '|'));
                yield return Press(.08f, Key.E); Check(Me.body.mode == Mode.Walk, "E lets go");
            }
            var pad = InputSystem.AddDevice<Gamepad>(); pad.MakeCurrent(); var crank = Game.Place.Grip("check." + Grip.Crank); Game.GripOf(crank.Id).at = 0f; Me.body.At = crank.At; Me.body.breath = 100f; yield return new WaitForSecondsRealtime(.6f); yield return Press(.08f, Key.E); for (var t = 0f; t < 2.4f; t += Time.unscaledDeltaTime) { var a = t * 5f; InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * .9f }); yield return null; } InputSystem.QueueStateEvent(pad, new GamepadState()); Check(Game.Turned(crank.Id) > .1f, $"the right stick turns the crank, {Game.Turned(crank.Id):0.00}"); yield return Press(.08f, Key.E);
            yield return Press(.08f, Key.E);
            Check(Me.body.mode == Mode.Grip, "E takes hold for the two-hand check");
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.A));
            yield return new WaitForSecondsRealtime(.15f);
            Check(Me.body.left && Me.body.loosed, "A closes only the left hand");
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.D));
            yield return new WaitForSecondsRealtime(.15f);
            Check(!Me.body.left && !Me.body.loosed, "D closes only the right hand");
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.A, Key.D));
            yield return new WaitForSecondsRealtime(.15f);
            Check(Me.body.left && !Me.body.loosed, "A and D can close both hands");
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            yield return new WaitForSecondsRealtime(.15f);
            Check(!Me.body.left && Me.body.loosed, "releasing both keys opens both hands");
            yield return Press(.08f, Key.Space);
            Check(Me.body.mode == Mode.Walk, "Space leaves the mechanism");
            Me.body.even = Me.body.y + 60f; yield return new WaitForSecondsRealtime(1f); Check(_client.Hud.Line == GorgeText.Of("press.on"), "the ears say it was too fast: " + _client.Hud.Line); yield return Picture("press");
        }

        // The way a hand would go: around, down, to the right, or down again and again.
        private IEnumerator Pull(string kind, float seconds)
        {
            var hand = new Vector2(Me.body.hx, Me.body.hy); for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                var b = Me.body; var s = Game.GripOf(b.on); var g = Game.Place.Grip(b.on); if (s == null) yield break; Vector2 want; if (kind == Grip.Rope) { var up = Mathf.Repeat(t * 1.1f, 1f); want = new Vector2(0f, up < .8f ? 1f - up * 2.4f : 1f); } else if (kind == Grip.Crank) want = new Vector2(Mathf.Sin(t * 5f), Mathf.Cos(t * 5f)) * .8f; else { var way = Mathf.Lerp(-.8f, 1f, t / 1.4f); want = kind == Grip.Lever ? new Vector2(0f, -way) : new Vector2(way, 0f); } // never waits for the machine, as no person does
                var step = want - hand; hand = want; InputSystem.QueueStateEvent(Mouse.current, new MouseState { delta = step / (.075f * GorgeClient.HandPace) }); yield return null;
            }
            InputSystem.QueueStateEvent(Mouse.current, new MouseState());
        }
    }
}
