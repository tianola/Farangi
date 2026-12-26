using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StorybookFarm.Gorge
{
    /// <summary>-gorgeCrag: two rocks beside the rope of the nook, put there for this check alone. One out of a seed is climbed with the keys and with the mouse, a rope is left on top and it is climbed down again; on the other one every kind of hold is held, and a throw reaches what the arm does not.</summary>
    public sealed partial class GorgePlayer
    {
        private IEnumerator Crags()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); InputSystem.AddDevice<Keyboard>().MakeCurrent(); InputSystem.AddDevice<Mouse>().MakeCurrent(); State.clock = 480f; State.finds.Clear();
            Hold H(float x, float y, string kind = Hold.Firm) => new Hold { X = x, Y = y, Kind = kind }; var seeded = Game.Place.Rock("tryA", new P3(29f, -30f, 43.9f), 270f, 2f, 8f, 5); var kinds = Game.Place.Rock("tryB", new P3(29f, -30f, 41.1f), 270f, 1.8f, 8f, 0, new[] { H(-.2f, 1.3f), H(.2f, 1.5f), H(-.25f, 2f, Hold.Crack), H(.25f, 2.3f, Hold.Wet), H(-.2f, 2.7f, Hold.Loose), H(.1f, 3.1f, Hold.Edge), H(.1f, 4.75f), H(-.2f, 5.2f), H(.2f, 5.7f), H(-.1f, 6.3f), H(.15f, 6.9f, Hold.Edge), H(0f, 7.5f), H(.1f, 8f, Hold.Edge) });

            yield return Put(new P3(29.8f, -30f, 43.9f), 270f); _client.Yaw = 300f; _client.Pitch = -8f; yield return new WaitForSecondsRealtime(1f); yield return Offered("crag", "rock"); yield return new WaitForSecondsRealtime(.6f); var eyes = StartCoroutine(Behind()); Check(Me.body.mode == Mode.Crag, "E takes hold of the rock, " + Me.body.mode); yield return Picture("hanging"); Check((_client.Hud.HintText ?? "").Contains("χέρια"), "says how: " + _client.Hud.HintText);
            var from = Me.body.y; Keys(Key.W); for (var i = 0; i < 4; i++) { yield return new WaitForSecondsRealtime(.45f); yield return Picture("climbing"); } Keys(); Check(Me.body.mode == Mode.Crag && Me.body.y > from + .6f, $"W climbs {Me.body.y - from:0.0} m"); yield return new WaitForSecondsRealtime(1.2f); Check(Me.body.mode == Mode.Crag && Me.body.gr > 0 && Me.body.gl > 0, "both hands hold while nothing is pressed"); yield return Picture("resting");

            // With the left button the left hand holds, and the mouse leads the right one to the next hold.
            yield return Led(seeded); _client.Yaw = 230f; yield return Picture("led-from-the-side");
            Keys(Key.W); var began = Time.unscaledTime; var shot = 0; while (Time.unscaledTime - began < 40f && (Me.body.mode == Mode.Crag || Me.body.mode == Mode.Hang)) { if (shot < 2 && Me.body.y > -30f + 4.5f + shot * 2f) { shot++; yield return Picture("higher"); } yield return null; } Keys(); Check(Me.body.mode == Mode.Walk && Me.body.y > -22.2f, $"stands on top after {Time.unscaledTime - began:0} s with {Me.body.breath:0} breath, {Me.body.mode} at {Me.body.At}"); yield return new WaitForSecondsRealtime(.5f);
            yield return Offered("tie", "top"); yield return new WaitForSecondsRealtime(.4f); Check(Game.Ground.There(Game.Place.Climb("tryA.rope").Shift, 1), "E leaves a rope"); Me.body.breath = 100f; yield return Put(new P3(28.7f, -22f, 43.9f), 90f); _client.Yaw = 120f; yield return new WaitForSecondsRealtime(.4f); yield return Offered("lower", "edge"); yield return new WaitForSecondsRealtime(.4f);
            Check(Me.body.mode == Mode.Hang, "E hangs from the edge above it, " + Me.body.mode); _client.Yaw = Me.body.yaw; Keys(Key.S); yield return new WaitForSecondsRealtime(2.5f); yield return Picture("down"); began = Time.unscaledTime; while (Time.unscaledTime - began < 40f && (Me.body.mode == Mode.Crag || Me.body.mode == Mode.Hang)) yield return null; Keys(); Check(Me.body.mode == Mode.Walk && Me.body.y < -29.8f, $"S climbs down to the foot, {Me.body.mode} at {Me.body.At}");

            yield return Put(new P3(29.8f, -30f, 41.1f), 270f); _client.Yaw = 295f; _client.Pitch = -14f; yield return new WaitForSecondsRealtime(.8f); yield return Offered("crag", "kinds"); yield return new WaitForSecondsRealtime(.4f); foreach (var (right, left, name) in new[] { (4, 3, "crack-and-wet"), (4, 5, "loose") }) { Grab(kinds, right, left); yield return new WaitForSecondsRealtime(name == "loose" ? .9f : .5f); yield return Picture(name); }
            began = Time.unscaledTime; while (Time.unscaledTime - began < 3f && Me.body.gone == 0) yield return null; yield return new WaitForSecondsRealtime(.25f); yield return Picture("crumbled"); Check(Me.body.gone != 0, "the loose one goes");
            Me.body.breath = 90f; Grab(kinds, 6, 6); yield return new WaitForSecondsRealtime(.8f); yield return Picture("edge"); Keys(Key.W, Key.Space); yield return new WaitForSecondsRealtime(.18f); yield return Picture("thrown"); Keys(); began = Time.unscaledTime; while (Time.unscaledTime - began < 2f && Me.body.mode == Mode.Air) yield return null; yield return new WaitForSecondsRealtime(.2f); yield return Picture("caught"); Check(Me.body.mode == Mode.Crag && (Me.body.gr == 7 || Me.body.gl == 7), $"the throw is caught, {Me.body.mode} r{Me.body.gr} l{Me.body.gl}");
            StopCoroutine(eyes); Check(_tight < 1f, $"the eyes keep their distance, {_nearest:0.00} m at the least and {_tight:0.0} s on end nearer than 1.2 m, at {_tightAt}");
        }

        private float _tight, _nearest = 9f; private P3 _tightAt;
        private IEnumerator Behind()
        {
            for (var on = 0f; ; ) { yield return null; if (Me.body.mode != Mode.Crag && Me.body.mode != Mode.Hang) { on = 0f; continue; } _nearest = Mathf.Min(_nearest, _client.Behind); on = _client.Behind < 1.2f ? on + Time.unscaledDeltaTime : 0f; if (on > _tight) { _tight = on; _tightAt = Me.body.At; } }
        }

        private void Grab(Crag c, int right, int left) { var b = Me.body; GorgeAir.Rest(b); b.mode = Mode.Crag; b.on = c.Id; b.yaw = c.Yaw; b.gr = right; b.gl = left; b.seek = 0; b.slid = b.along = 0f; b.At = c.On((c.Holds[right - 1].X + c.Holds[left - 1].X) * .5f, Mathf.Min(c.Holds[right - 1].Y, c.Holds[left - 1].Y) - .62f - GorgeCrag.Chest, GorgeCrag.Off); }

        // Steers the open right hand with the mouse to the nearest hold above it, then closes it.
        private IEnumerator Led(Crag c)
        {
            var b = Me.body; if (b.gl == 0) { Check(false, "no left hand to hold with"); yield break; } var to = -1; var least = 9f; for (var i = 0; i < c.Holds.Length; i++) { if (i == b.gl - 1 || i == b.gr - 1 || (b.gone & 1L << i) != 0) continue; float dx = c.Holds[i].X - c.Holds[b.gl - 1].X, dy = c.Holds[i].Y - c.Holds[b.gl - 1].Y, d = Mathf.Sqrt(dx * dx + dy * dy); if (d < .92f && dy > .1f && d < least) { least = d; to = i; } } if (to < 0) { Check(false, "no hold in reach"); yield break; }
            var began = Time.unscaledTime; var shown = false; while (Time.unscaledTime - began < 5f && b.gr != to + 1)
            {
                var (x, y, _) = c.Of(b.At); var aim = new Vector2(c.Holds[to].X - x, c.Holds[to].Y - y - GorgeCrag.Chest) / GorgeCrag.Span; var off = aim - new Vector2(b.hx, b.hy); var near = off.magnitude < .16f; if (!shown && off.magnitude < .45f) { shown = true; yield return Picture("led-by-the-mouse"); }
                var m = new UnityEngine.InputSystem.LowLevel.MouseState { delta = Vector2.ClampMagnitude(off * 14f, 9f) }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left); if (near) m = m.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right); InputSystem.QueueStateEvent(Mouse.current, m); yield return null;
            }
            InputSystem.QueueStateEvent(Mouse.current, new UnityEngine.InputSystem.LowLevel.MouseState()); Check(b.gr == to + 1, $"the mouse leads the right hand to hold {to + 1}, it has {b.gr}"); yield return new WaitForSecondsRealtime(.3f);
        }
    }
}
