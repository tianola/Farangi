using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StorybookFarm.Gorge
{
    /// <summary>-gorgeLedge: edges with a real keyboard: a leap that falls short ends in both hands and is climbed, a bench and a barrel are passed with a hand on top, and from the gallery of the feast one hangs, moves along by the hands and drops into the hall.</summary>
    public sealed partial class GorgePlayer
    {
        private IEnumerator Ledges()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); InputSystem.AddDevice<Keyboard>().MakeCurrent(); InputSystem.AddDevice<Mouse>().MakeCurrent();
            State.clock = 480f; yield return Leapt("front", new P3(-11.5f, -61f, 2.9f), 45f); yield return Leapt("balcony", new P3(-.5f, -67f, 54.4f), 135f); yield return Leapt("nest", new P3(-17f, -86.6f, 13.7f), 225f);

            yield return Vaulted("bench", new P3(7.4f, 0f, -21f), 0f); yield return Vaulted("drum", new P3(7.6f, -72f, 63f), 0f);
            yield return Put(new P3(-41.5f, -67f, 62.4f), 135f); yield return Offered("lower", "above"); yield return new WaitForSecondsRealtime(.4f); Check(Me.body.mode == Mode.Hang, "E hangs from the edge, " + Me.body.mode); _client.Yaw = Me.body.yaw + 60f; yield return new WaitForSecondsRealtime(.6f); yield return Picture("hanging"); Check(_client.Hud.HintText.Contains("Μπροστά"), "says what the hands can do: " + _client.Hud.HintText);
            _client.Yaw = Me.body.yaw; var from = Me.body.At; Keys(Key.D); yield return new WaitForSecondsRealtime(1f); yield return Picture("along"); yield return new WaitForSecondsRealtime(.6f); Keys(); var moved = P3.Flat(Me.body.At, from); Check(moved > .5f && moved < 1.3f && Me.body.mode == Mode.Hang, $"moves {moved:0.00} m by the hands");
            var high = Me.body.y; Keys(Key.S); yield return new WaitForSecondsRealtime(.25f); Keys(); yield return Picture("falling"); var began = Time.unscaledTime; while (Me.body.mode == Mode.Air && Time.unscaledTime - began < 4f) yield return null; yield return new WaitForSecondsRealtime(.15f); yield return Picture("landed"); Check(Me.body.mode == Mode.Walk && high - Me.body.y > 2f, $"lands {high - Me.body.y:0.0} m below the feet");
        }

        // Runs at something low, seen from the side, and must come out behind it as fast as before.
        private IEnumerator Vaulted(string name, P3 at, float yaw)
        {
            yield return Put(at, yaw); _client.Yaw = yaw - 90f; yield return new WaitForSecondsRealtime(.5f); Keys(Key.D, Key.LeftShift); var began = Time.unscaledTime; while (Time.unscaledTime - began < 3f && Me.body.mode != Mode.Over) yield return null; var over = Me.body.mode == Mode.Over; Check(over, $"{name}: a run goes over it, {Me.body.mode} at {Me.body.At}"); if (!over) { Keys(); yield return Picture(name + "-stopped"); yield break; }
            var shot = 0; while (Me.body.mode == Mode.Over && Time.unscaledTime - began < 6f) { if (shot < 3 && Me.body.along > .15f + .28f * shot) { shot++; yield return Picture(name + "-over"); } yield return null; }
            yield return null; var after = new Vector2(Me.body.vx, Me.body.vz).magnitude; Check(Me.body.mode == Mode.Walk && after > 2f, $"{name}: runs on at {after:0.0} m/s"); yield return Picture(name + "-after"); Keys(); yield return new WaitForSecondsRealtime(.5f);
        }

        private static void Keys(params Key[] keys) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
        private IEnumerator Put(P3 at, float yaw) { Keys(); State.foes.Clear(); Me.body.At = at; Me.body.yaw = yaw; Me.body.breath = 100f; _client.Yaw = yaw; _client.Pitch = 12f; yield return new WaitForSecondsRealtime(2.5f); State.foes.Clear(); Me.body.At = at; Me.body.yaw = yaw; Me.body.breath = 100f; yield return new WaitForSecondsRealtime(.3f); }

        // Runs, leaps and lets the keys go once the hands have it, so that one sees it hang; then forward again until it stands on top.
        private IEnumerator Leapt(string name, P3 at, float yaw)
        {
            yield return Put(at, yaw); Keys(Key.W, Key.LeftShift, Key.Space); var began = Time.unscaledTime; while (Time.unscaledTime - began < 2.5f && Me.body.mode != Mode.Hang && (Me.body.mode == Mode.Air || Time.unscaledTime - began < .3f)) yield return null; var caught = Me.body.mode == Mode.Hang; Keys(); Check(caught, $"{name}: the leap ends in both hands, {Me.body.mode} at {Me.body.At}"); if (!caught) { yield return Picture(name + "-missed"); yield break; }
            var top = Me.body.leap; _client.Yaw = Me.body.yaw + 70f; Keys(Key.A); var shot = 0; began = Time.unscaledTime; yield return Picture(name + "-caught");
            while (Time.unscaledTime - began < 4f && Me.body.mode == Mode.Hang) { if (shot < 3 && Me.body.along > .3f + .27f * shot) { shot++; yield return Picture(name + "-up"); } yield return null; }
            Keys(); yield return new WaitForSecondsRealtime(.3f); yield return Picture(name + "-top"); Check(Me.body.mode == Mode.Walk && Mathf.Abs(Me.body.y - top.y) < .1f, $"{name}: stands on top after {Time.unscaledTime - began:0.0} s, breath {Me.body.breath:0}");
        }
    }
}
