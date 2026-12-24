using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace StorybookFarm.Client.Sample
{
    // One map for touch, keyboard and mouse, and gamepad. The device used last decides the prompts.
    public sealed class InputMap : IInputMap, IDisposable
    {
        private const string SavedKeys = "sample.input.";
        private const float MouseDegrees = .09f, PadDegreesPerSecond = 150f, TouchDegreesPerScreen = 210f;
        private const float SteerSeconds = .25f;
        private readonly Func<Vector2> touchStick;
        private readonly InputActionMap map = new InputActionMap("Sample");
        private readonly Dictionary<GameAction, InputAction> actions = new Dictionary<GameAction, InputAction>();
        private readonly HashSet<GameAction> live = new HashSet<GameAction>();
        private int lookFinger = -1;

        public InputMap(Func<Vector2> touchStick)
        {
            this.touchStick = touchStick;
            foreach (var line in InputTable.Lines)
            {
                var action = map.AddAction(line.Action.ToString(), InputActionType.Button);
                foreach (var path in line.Keys) action.AddBinding(path, groups: "Keys");
                foreach (var path in line.Pad) action.AddBinding(path, groups: "Pad");
                actions[line.Action] = action;
            }
            // By action name: the ids Unity would save them under are new on every start.
            foreach (var pair in actions)
                foreach (var group in new[] { "Keys", "Pad" })
                {
                    var saved = PlayerPrefs.GetString(SavedKeys + pair.Key + "." + group, string.Empty);
                    if (saved.Length > 0) Replace(pair.Value, group, saved);
                }
            map.Enable();
        }

        public DeviceKind Device { get; private set; } =
            Application.isMobilePlatform ? DeviceKind.Touch : DeviceKind.KeyboardMouse;
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float Steer { get; private set; }

        public bool Pressed(GameAction action) => live.Contains(action) && actions[action].WasPressedThisFrame();
        public bool Held(GameAction action) => live.Contains(action) && actions[action].IsPressed();

        public string Prompt(GameAction action)
        {
            if (Device == DeviceKind.Touch)
                foreach (var line in InputTable.Lines) if (line.Action == action) return line.Touch;
            return actions[action].GetBindingDisplayString(group: Device == DeviceKind.Gamepad ? "Pad" : "Keys");
        }

        // Replaces the first key or button of an action and keeps the choice.
        public void Rebind(GameAction action, DeviceKind device, string path)
        {
            var group = device == DeviceKind.Gamepad ? "Pad" : "Keys";
            Replace(actions[action], group, path);
            PlayerPrefs.SetString(SavedKeys + action + "." + group, path);
        }

        private static void Replace(InputAction action, string group, string path)
        {
            for (var i = 0; i < action.bindings.Count; i++)
                if (action.bindings[i].groups == group) { action.ApplyBindingOverride(i, path); return; }
        }

        public void ResetBindings()
        {
            map.RemoveAllBindingOverrides();
            foreach (var action in actions.Keys)
                foreach (var group in new[] { "Keys", "Pad" }) PlayerPrefs.DeleteKey(SavedKeys + action + "." + group);
        }

        public void Tick(bool driving, bool blocked, float dt)
        {
            live.Clear();
            Move = Look = Vector2.zero;
            Throttle = Brake = 0f;
            if (blocked) { Steer = 0f; lookFinger = -1; return; }
            foreach (var line in InputTable.Lines)
                if (driving ? line.Driving : line.OnFoot) live.Add(line.Action);

            var keys = Keyboard.current;
            var pad = Gamepad.current;
            var stick = touchStick?.Invoke() ?? Vector2.zero;
            var walk = Vector2.zero;
            if (keys != null)
            {
                walk.y = Axis(keys.wKey, keys.upArrowKey) - Axis(keys.sKey, keys.downArrowKey);
                walk.x = Axis(keys.dKey, keys.rightArrowKey) - Axis(keys.aKey, keys.leftArrowKey);
            }
            var left = pad?.leftStick.ReadValue() ?? Vector2.zero;
            Notice(keys, pad, stick);

            var look = Vector2.zero;
            if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
                look += Mouse.current.delta.ReadValue() * MouseDegrees;
            if (pad != null)
            {
                var right = pad.rightStick.ReadValue();
                look += right * (right.magnitude * PadDegreesPerSecond * dt);
            }
            Look = look + TouchLook();

            if (!driving)
            {
                Move = Vector2.ClampMagnitude(walk + stick + left, 1f);
                Steer = 0f;
                return;
            }
            Throttle = Mathf.Clamp01(Mathf.Max(0f, walk.y) + Mathf.Max(0f, stick.y) + (pad?.rightTrigger.ReadValue() ?? 0f));
            Brake = Mathf.Clamp01(Mathf.Max(0f, -walk.y) + Mathf.Max(0f, -stick.y) + (pad?.leftTrigger.ReadValue() ?? 0f));
            var want = Mathf.Clamp(walk.x + stick.x + left.x, -1f, 1f);
            // A key is all or nothing, so it ramps; a stick already says how far.
            Steer = Mathf.Abs(walk.x) > 0f || Device == DeviceKind.KeyboardMouse
                ? Mathf.MoveTowards(Steer, want, dt / SteerSeconds) : want;
        }

        public void Dispose() => map.Dispose();

        private static float Axis(ButtonControl a, ButtonControl b) => a.isPressed || b.isPressed ? 1f : 0f;

        private void Notice(Keyboard keys, Gamepad pad, Vector2 stick)
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed || stick != Vector2.zero)
                Device = DeviceKind.Touch;
            else if (pad != null && (pad.leftStick.ReadValue().sqrMagnitude > .04f || pad.rightStick.ReadValue().sqrMagnitude > .04f ||
                pad.wasUpdatedThisFrame && AnyButton(pad)))
                Device = DeviceKind.Gamepad;
            else if (keys != null && keys.anyKey.isPressed ||
                Mouse.current != null && (Mouse.current.leftButton.isPressed || Mouse.current.delta.ReadValue().sqrMagnitude > 4f))
                Device = DeviceKind.KeyboardMouse;
        }

        private static bool AnyButton(Gamepad pad)
        {
            foreach (var control in pad.allControls)
                if (control is ButtonControl button && !button.synthetic && button.isPressed) return true;
            return false;
        }

        // The first finger that lands on the right half, outside every button, turns the head.
        private Vector2 TouchLook()
        {
            var screen = Touchscreen.current;
            if (screen == null) return Vector2.zero;
            foreach (var touch in screen.touches)
            {
                var id = touch.touchId.ReadValue();
                if (lookFinger == -1 && touch.press.wasPressedThisFrame &&
                    touch.startPosition.ReadValue().x > Screen.width * .5f &&
                    (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(id))) lookFinger = id;
                if (id != lookFinger) continue;
                if (!touch.press.isPressed) { lookFinger = -1; continue; }
                return touch.delta.ReadValue() * (TouchDegreesPerScreen / Mathf.Max(1, Screen.height));
            }
            return Vector2.zero;
        }
    }
}
