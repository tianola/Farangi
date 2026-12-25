using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StorybookFarm.Rim
{
    /// <summary>Checks the keyboard and mouse path, which the automatic player skips: -rimKeys.</summary>
    public sealed class RimKeys : MonoBehaviour
    {
        private RimGame _game; private int _wrong;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin() { if (Array.IndexOf(Environment.GetCommandLineArgs(), "-rimKeys") < 0) return; var game = FindAnyObjectByType<RimGame>(); if (game != null) game.gameObject.AddComponent<RimKeys>()._game = game; }
        private void Check(bool ok, string what) { Debug.Log($"[Rim] {(ok ? "ok" : "WRONG")} {what}"); if (!ok) _wrong++; }
        private static IEnumerator Press(float seconds, params Key[] keys) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys)); yield return new WaitForSecondsRealtime(seconds); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return new WaitForSecondsRealtime(.25f); }

        private IEnumerator Walks(string what, float least, params Key[] keys)
        {
            var start = _game.Start_; _game.Place(start, 0f); yield return new WaitForSecondsRealtime(.3f); var from = _game.Courier.position; yield return Press(.6f, keys); var gone = (_game.Courier.position - from).magnitude; Check(gone > least, $"{what}, {gone:0.00} m");
        }

        private IEnumerator Start()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); // someone may be typing
            InputSystem.AddDevice<Keyboard>().MakeCurrent(); InputSystem.AddDevice<Mouse>().MakeCurrent(); yield return new WaitForSecondsRealtime(3f);
            var yaw = _game.Yaw; InputSystem.QueueStateEvent(Mouse.current, new MouseState { delta = new Vector2(200f, 0f) }); yield return new WaitForSecondsRealtime(.3f); Check(_game.Yaw - yaw > 5f, $"the mouse turns the view, {_game.Yaw - yaw:0} degrees");
            yield return Walks("W walks", .4f, Key.W); yield return Walks("S walks", .4f, Key.S); yield return Walks("A walks", .3f, Key.A); yield return Walks("D walks", .3f, Key.D); yield return Walks("Shift runs", .9f, Key.W, Key.LeftShift);
            InputSystem.QueueStateEvent(Mouse.current, new MouseState().WithButton(MouseButton.Right)); yield return new WaitForSecondsRealtime(1.5f); Check(_game.Hero.Raise > .9f, "the right button raises the lamp"); InputSystem.QueueStateEvent(Mouse.current, new MouseState()); yield return new WaitForSecondsRealtime(1f);
            var phone = _game.Phone.position; _game.Place(phone - new Vector3(.75f, 0f, .35f), 70f); yield return new WaitForSecondsRealtime(.3f); yield return Press(.1f, Key.E); Check(_game.Answered == 1 && _game.Listening, "E answers the telephone"); yield return new WaitForSecondsRealtime(5.5f); InputSystem.QueueStateEvent(Mouse.current, new MouseState().WithButton(MouseButton.Left)); yield return new WaitForSecondsRealtime(.2f); InputSystem.QueueStateEvent(Mouse.current, new MouseState()); Check(_game.Answered == 2, "a click answers it again");
            yield return Press(.1f, Key.Escape); Check(_game.Paused && Time.timeScale == 0f, "Esc stops it"); yield return Press(.1f, Key.Escape); Check(!_game.Paused && Time.timeScale == 1f, "Esc again goes on"); Debug.Log($"[Rim] keys, {_wrong} wrong"); Application.Quit(_wrong == 0 ? 0 : 3);
        }
    }
}
