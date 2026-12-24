using UnityEngine;
using UnityEngine.InputSystem;

namespace StorybookFarm.Ledge
{
    public struct LedgeInput
    {
        public Vector2 Move, Look; public bool Use, Hold, Drop, Near, Slow, Menu;

        public static LedgeInput Read(float sensitivity)
        {
            var read = new LedgeInput(); var keys = Keyboard.current; var mouse = Mouse.current; var pad = Gamepad.current;
            if (keys != null)
            {
                float Axis(bool plus, bool minus) => (plus ? 1f : 0f) - (minus ? 1f : 0f);
                read.Move = new Vector2(Axis(keys.dKey.isPressed || keys.rightArrowKey.isPressed, keys.aKey.isPressed || keys.leftArrowKey.isPressed), Axis(keys.wKey.isPressed || keys.upArrowKey.isPressed, keys.sKey.isPressed || keys.downArrowKey.isPressed));
                read.Use = keys.eKey.wasPressedThisFrame; read.Hold = keys.eKey.isPressed; read.Drop = keys.qKey.wasPressedThisFrame; read.Slow = keys.leftShiftKey.isPressed; read.Menu = keys.escapeKey.wasPressedThisFrame;
            }
            if (mouse != null) { read.Look = mouse.delta.ReadValue() * .075f * sensitivity; read.Use |= mouse.leftButton.wasPressedThisFrame; read.Hold |= mouse.leftButton.isPressed; read.Near = mouse.rightButton.isPressed; }
            if (pad == null) return read;
            var stick = pad.leftStick.ReadValue(); if (stick.sqrMagnitude > .03f) read.Move = stick; read.Look += pad.rightStick.ReadValue() * (140f * sensitivity * Time.unscaledDeltaTime);
            read.Use |= pad.buttonSouth.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame; read.Hold |= pad.buttonSouth.isPressed || pad.rightTrigger.isPressed; read.Drop |= pad.buttonEast.wasPressedThisFrame; read.Near |= pad.leftTrigger.isPressed; read.Menu |= pad.startButton.wasPressedThisFrame;
            return read;
        }
    }
}
