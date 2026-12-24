using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StorybookFarm.Ledge
{
    // Checks the keyboard and mouse path, which the automatic player skips. Start with -ledgeKeys.
    public sealed class LedgeKeys : MonoBehaviour
    {
        private LedgeGame game; private int bad;

        public static void FromCommandLine(LedgeGame game) { if (Array.IndexOf(Environment.GetCommandLineArgs(), "-ledgeKeys") >= 0) game.gameObject.AddComponent<LedgeKeys>().game = game; }
        private void Check(string what, bool good) { if (!good) bad++; Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", "[Ledge] keys: " + what + (good ? " ok" : " FAILED")); }
        private static IEnumerator Press(float seconds, params Key[] keys) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys)); yield return new WaitForSecondsRealtime(seconds); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return new WaitForSecondsRealtime(.15f); }
        private static IEnumerator Click(MouseButton button, float seconds) { InputSystem.QueueStateEvent(Mouse.current, new MouseState().WithButton(button)); yield return new WaitForSecondsRealtime(seconds); InputSystem.QueueStateEvent(Mouse.current, new MouseState()); yield return new WaitForSecondsRealtime(.15f); }

        private void Face(string spot) { var to = game.Spots.Find(s => s.Name == spot).At() - game.Eyes.transform.position; game.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; game.Pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg; }

        private IEnumerator Start()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); // someone may be typing
            InputSystem.AddDevice<Keyboard>().MakeCurrent(); InputSystem.AddDevice<Mouse>().MakeCurrent(); yield return new WaitForSecondsRealtime(2.5f);
            var yaw = game.Yaw; InputSystem.QueueStateEvent(Mouse.current, new MouseState { delta = new Vector2(200f, 0f) }); yield return new WaitForSecondsRealtime(.2f); Check("the mouse turns the view, " + (game.Yaw - yaw).ToString("0") + " degrees", game.Yaw - yaw > 5f);
            game.Yaw = 180f; var from = game.Place; yield return Press(.6f, Key.W); Check("W walks, " + (game.Place - from).magnitude.ToString("0.0") + " m", (game.Place - from).magnitude > .4f); from = game.Place; yield return Press(.4f, Key.S); Check("S walks back", (game.Place - from).magnitude > .3f); from = game.Place; yield return Press(.4f, Key.A); yield return Press(.2f, Key.D); Check("A and D step aside", (game.Place - from).magnitude > .1f);
            Face("briki"); yield return new WaitForSecondsRealtime(.2f); yield return Press(.1f, Key.E); yield return new WaitForSecondsRealtime(.6f); Check("E takes the pot", game.Hands.Item == LedgeItem.Briki); Face("water"); yield return new WaitForSecondsRealtime(.2f); yield return Click(MouseButton.Left, .1f); yield return new WaitForSecondsRealtime(2.2f); Check("a click pours water", game.Brew.Water);
            yield return Press(.1f, Key.Q); yield return new WaitForSecondsRealtime(.6f); Check("Q puts it back", game.Hands.Item == LedgeItem.None); InputSystem.QueueStateEvent(Mouse.current, new MouseState().WithButton(MouseButton.Right)); yield return new WaitForSecondsRealtime(.5f); Check("the right button looks closer", game.Eyes.fieldOfView < 40f); InputSystem.QueueStateEvent(Mouse.current, new MouseState()); yield return new WaitForSecondsRealtime(.4f);
            yield return Press(.1f, Key.Escape); Check("Esc pauses", game.Paused && Time.timeScale == 0f); yield return Press(.1f, Key.Escape); Check("Esc goes on", !game.Paused && Time.timeScale == 1f); Check("all keys, " + bad + " wrong", bad == 0); Application.Quit(bad == 0 ? 0 : 1);
        }
    }
}
