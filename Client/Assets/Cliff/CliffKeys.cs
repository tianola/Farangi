using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StorybookFarm.Cliff
{
    // Checks the keyboard and mouse path, which the automatic player skips. Start with -cliffKeys.
    public sealed class CliffKeys : MonoBehaviour
    {
        private CliffGame game; private int bad;

        public static void FromCommandLine(CliffGame game) { if (Array.IndexOf(Environment.GetCommandLineArgs(), "-cliffKeys") >= 0) game.gameObject.AddComponent<CliffKeys>().game = game; }

        private void Check(string what, bool good) { if (!good) bad++; Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", "[Cliff] keys: " + what + (good ? " ok" : " FAILED")); }

        private static IEnumerator Press(float seconds, params Key[] keys)
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys)); yield return new WaitForSecondsRealtime(seconds); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return new WaitForSecondsRealtime(.15f);
        }

        private IEnumerator Start()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); // someone may be typing
            InputSystem.AddDevice<Keyboard>().MakeCurrent(); InputSystem.AddDevice<Mouse>().MakeCurrent(); yield return new WaitForSecondsRealtime(1.5f);
            var player = game.Player; Check("the first panel stops time", game.Hud.Open && Time.timeScale == 0f); yield return Press(.1f, Key.E); Check("E closes the panel", !game.Hud.Open && Time.timeScale == 1f);
            var yaw = player.Yaw; InputSystem.QueueStateEvent(Mouse.current, new MouseState { delta = new Vector2(200f, 0f) }); yield return new WaitForSecondsRealtime(.2f); Check("the mouse turns the view, " + (player.Yaw - yaw).ToString("0") + " degrees", player.Yaw - yaw > 5f);
            player.Put(CliffWorld.Letter + new Vector3(1f, -.8f, -1f), 0f); yield return new WaitForSecondsRealtime(.2f); yield return Press(.1f, Key.E); Check("E opens the letter", game.Hud.Open); yield return Press(.1f, Key.E); Check("the letter is read", game.Day.LetterRead);
            player.Put(new Vector3(-6f, .1f, 78f), 180f); yield return new WaitForSecondsRealtime(.2f); var from = player.Place; yield return Press(1f, Key.W); Check("W walks, " + Vector3.Distance(from, player.Place).ToString("0.0") + " m", Vector3.Distance(from, player.Place) > 2f);
            yield return Press(.1f, Key.V); Check("V changes the view", player.Close); yield return Press(.1f, Key.Escape); Check("Esc pauses", game.Hud.Open); yield return Press(.1f, Key.Escape); Check("Esc goes on", !game.Hud.Open);
            player.Put(game.Truck.transform.position + game.Truck.transform.right * 1.8f + Vector3.up * .1f, 0f); yield return new WaitForSecondsRealtime(.2f); yield return Press(.1f, Key.F); Check("F enters the pickup", player.Driving);
            yield return Press(2f, Key.W); Check("W drives, " + game.Truck.Speed.ToString("0.0") + " m/s", game.Truck.Speed > 5f); yield return Press(1.6f, Key.Space); Check("Space brakes, " + game.Truck.Speed.ToString("0.0") + " m/s, along " + game.Truck.Along.ToString("0") + ", brake " + game.Truck.Handbrake + ", panel " + game.Hud.Open, Mathf.Abs(game.Truck.Speed) < 2f);
            var facing = game.Truck.Facing; yield return Press(.1f, Key.R); Check("R turns the pickup", game.Truck.Facing != facing); yield return Press(.1f, Key.F); Check("F leaves the pickup", !player.Driving);
            yield return Press(.1f, Key.Escape); yield return Press(.1f, Key.Digit2); Check("the pause puts you back on the road", !game.Hud.Open); Check("all keys, " + bad + " wrong", bad == 0); yield return Press(.1f, Key.Escape); yield return Press(.1f, Key.Digit3); yield return new WaitForSecondsRealtime(2f); Check("quitting", false); Application.Quit(1);
        }
    }
}
