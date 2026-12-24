using UnityEngine;
using UnityEngine.InputSystem;

namespace StorybookFarm.Cliff
{
    public struct CliffInput
    {
        public Vector2 Move, Look;
        public bool Run, Jump, Use, Other, Car, View, Turn, Brake, Menu, Start, Slower, Faster;
        public int Choice;

        public static CliffInput Read(float sensitivity)
        {
            var read = new CliffInput(); var keys = Keyboard.current; var mouse = Mouse.current; var pad = Gamepad.current;
            if (keys != null)
            {
                float Axis(UnityEngine.InputSystem.Controls.KeyControl up, UnityEngine.InputSystem.Controls.KeyControl up2, UnityEngine.InputSystem.Controls.KeyControl down, UnityEngine.InputSystem.Controls.KeyControl down2) =>
                    (up.isPressed || up2.isPressed ? 1f : 0f) - (down.isPressed || down2.isPressed ? 1f : 0f);
                read.Move = new Vector2(Axis(keys.dKey, keys.rightArrowKey, keys.aKey, keys.leftArrowKey), Axis(keys.wKey, keys.upArrowKey, keys.sKey, keys.downArrowKey));
                read.Run = keys.leftShiftKey.isPressed; read.Jump = keys.spaceKey.wasPressedThisFrame; read.Brake = keys.spaceKey.isPressed;
                read.Use = keys.eKey.wasPressedThisFrame; read.Other = keys.qKey.wasPressedThisFrame; read.Car = keys.fKey.wasPressedThisFrame;
                read.View = keys.vKey.wasPressedThisFrame; read.Turn = keys.rKey.wasPressedThisFrame; read.Menu = keys.escapeKey.wasPressedThisFrame;
                read.Start = keys.enterKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame;
                read.Slower = keys.minusKey.wasPressedThisFrame || keys.numpadMinusKey.wasPressedThisFrame; read.Faster = keys.equalsKey.wasPressedThisFrame || keys.numpadPlusKey.wasPressedThisFrame;
                if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) read.Choice = 1;
                if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) read.Choice = 2;
                if (keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame) read.Choice = 3;
            }
            if (mouse != null) { read.Look = mouse.delta.ReadValue() * .08f * sensitivity; read.Start |= mouse.leftButton.wasPressedThisFrame; }
            if (pad == null) return read;
            var stick = pad.leftStick.ReadValue(); if (stick.sqrMagnitude > .03f) read.Move = stick;
            var drive = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue(); if (Mathf.Abs(drive) > .05f) read.Move.y = drive;
            read.Look += pad.rightStick.ReadValue() * 150f * sensitivity * Time.unscaledDeltaTime;
            read.Run |= pad.leftStickButton.isPressed; read.Jump |= pad.buttonSouth.wasPressedThisFrame; read.Brake |= pad.buttonSouth.isPressed;
            read.Use |= pad.buttonWest.wasPressedThisFrame; read.Other |= pad.buttonEast.wasPressedThisFrame; read.Car |= pad.buttonNorth.wasPressedThisFrame;
            read.View |= pad.selectButton.wasPressedThisFrame; read.Turn |= pad.leftShoulder.wasPressedThisFrame; read.Menu |= pad.startButton.wasPressedThisFrame; read.Start |= pad.buttonSouth.wasPressedThisFrame;
            if (pad.dpad.left.wasPressedThisFrame) read.Choice = 1;
            if (pad.dpad.up.wasPressedThisFrame) read.Choice = 2;
            if (pad.dpad.right.wasPressedThisFrame) read.Choice = 3;
            return read;
        }
    }
}
