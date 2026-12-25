using UnityEngine;
using UnityEngine.InputSystem;

namespace StorybookFarm.Rim
{
    public struct RimInput
    {
        public Vector2 Move, Look; public bool Run, Use, Raise, Menu;

        public static RimInput Read(float sensitivity)
        {
            var read = new RimInput(); var keys = Keyboard.current; var mouse = Mouse.current; var pad = Gamepad.current;
            if (keys != null)
            {
                float Axis(bool plus, bool minus) => (plus ? 1f : 0f) - (minus ? 1f : 0f);
                read.Move = new Vector2(Axis(keys.dKey.isPressed || keys.rightArrowKey.isPressed, keys.aKey.isPressed || keys.leftArrowKey.isPressed), Axis(keys.wKey.isPressed || keys.upArrowKey.isPressed, keys.sKey.isPressed || keys.downArrowKey.isPressed)); read.Run = keys.leftShiftKey.isPressed; read.Use = keys.eKey.wasPressedThisFrame; read.Menu = keys.escapeKey.wasPressedThisFrame;
            }
            if (mouse != null) { read.Look = mouse.delta.ReadValue() * .075f * sensitivity; read.Raise = mouse.rightButton.isPressed; read.Use |= mouse.leftButton.wasPressedThisFrame; }
            if (pad != null) { var s = pad.leftStick.ReadValue(); if (s.sqrMagnitude > .03f) read.Move = s; read.Look += pad.rightStick.ReadValue() * (140f * sensitivity * Time.unscaledDeltaTime); read.Run |= pad.leftStickButton.isPressed || pad.rightTrigger.isPressed; read.Use |= pad.buttonSouth.wasPressedThisFrame; read.Raise |= pad.leftTrigger.isPressed; read.Menu |= pad.startButton.wasPressedThisFrame; }
            return read;
        }
    }
}
