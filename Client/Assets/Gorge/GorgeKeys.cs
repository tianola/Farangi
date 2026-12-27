using UnityEngine;
using UnityEngine.InputSystem;

namespace StorybookFarm.Gorge
{
    public struct GorgeHands
    {
        public Vector2 Move, Look, Right;
        public bool Run, Use, Raise, Menu, Bag, Eye, Jump, Whistle, Back, Strike, Stick;
        /// <summary>The left button and the right trigger before it is known whether they use, run or strike, and a thumb on the button that strikes. See GorgeSwingHand.</summary>
        internal bool Click, Grasp, Trigger, Swings; internal Vector2 SwingTo;
        internal GripDevice GripDevice;
        internal Vector2 LeftTarget, RightTarget, HandDelta, Glance;
        internal bool CloseLeft, CloseRight, FreeLook;
    }

    internal enum GripDevice { Legacy, Mouse, Keys, Pad, Touch }

    internal sealed class GorgeKeys
    {
        internal static bool PadUpdated => Gamepad.current?.wasUpdatedThisFrame ?? false;
        private GripDevice _gripDevice;
        private string _on;

        internal void Reset() { _on = null; _gripDevice = GripDevice.Legacy; }

        internal GorgeHands Read(GorgeTouch touch, float sensitivity, bool panelOpen, Body body, bool holds = false)
        {
            var on = GorgeHand.Held(body) ?? (body.mode == Mode.Climb ? body.on : null);
            if (on != _on) { _on = on; _gripDevice = GripDevice.Legacy; }
            var gripping = on != null || holds; // holds: the rope of somebody who climbs
            var hands = new GorgeHands();
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            if (keys != null)
            {
                hands.Move = new Vector2(
                    Axis(keys.dKey.isPressed || keys.rightArrowKey.isPressed, keys.aKey.isPressed || keys.leftArrowKey.isPressed),
                    Axis(keys.wKey.isPressed || keys.upArrowKey.isPressed, keys.sKey.isPressed || keys.downArrowKey.isPressed));
                hands.Run = keys.leftShiftKey.isPressed;
                hands.Use = keys.eKey.wasPressedThisFrame;
                hands.Menu = keys.escapeKey.wasPressedThisFrame;
                hands.Bag = keys.tabKey.wasPressedThisFrame;
                hands.Eye = keys.vKey.wasPressedThisFrame;
                hands.Jump = keys.spaceKey.wasPressedThisFrame;
                hands.Whistle = keys.qKey.wasPressedThisFrame;
                hands.Strike = keys.fKey.wasPressedThisFrame;
            }
            if (mouse != null)
            {
                hands.Look = mouse.delta.ReadValue() * (.075f * sensitivity);
                hands.Raise = !gripping && mouse.rightButton.isPressed;
                hands.Click = !gripping && !panelOpen && mouse.leftButton.wasPressedThisFrame; hands.Grasp = !gripping && mouse.leftButton.isPressed;
            }
            if (pad != null)
            {
                var move = pad.leftStick.ReadValue();
                if (move.sqrMagnitude > .03f) hands.Move = move;
                hands.Right = pad.rightStick.ReadValue();
                hands.Stick = hands.Right.sqrMagnitude > .06f;
                hands.Look += hands.Right * (140f * sensitivity * Time.unscaledDeltaTime);
                hands.Run |= pad.leftStickButton.isPressed; hands.Trigger = !gripping && pad.rightTrigger.isPressed;
                hands.Use |= pad.buttonSouth.wasPressedThisFrame;
                hands.Raise |= !gripping && pad.leftTrigger.isPressed;
                hands.Menu |= pad.startButton.wasPressedThisFrame;
                hands.Bag |= pad.buttonNorth.wasPressedThisFrame;
                hands.Eye |= pad.rightStickButton.wasPressedThisFrame;
                hands.Jump |= pad.buttonWest.wasPressedThisFrame;
                hands.Back = pad.buttonEast.wasPressedThisFrame;
                hands.Whistle |= !gripping && hands.Back;
                hands.Strike |= gripping ? on != null && (on.EndsWith(".crank") || on.EndsWith(".brake")) && pad.leftShoulder.wasPressedThisFrame : pad.rightShoulder.wasPressedThisFrame; // the gear of a cabin; the right one turns the view there
            }
            if (holds && !panelOpen) { hands.CloseLeft = mouse != null && mouse.leftButton.isPressed || pad != null && pad.leftTrigger.isPressed; hands.CloseRight = mouse != null && mouse.rightButton.isPressed || pad != null && pad.rightTrigger.isPressed; }
            if (on != null && !panelOpen) ReadGrip(ref hands, keys, mouse, pad, sensitivity, body.mode == Mode.Crag || body.mode == Mode.Climb);
            touch.Read(ref hands, sensitivity, body);
            if (on != null && !panelOpen) _gripDevice = hands.GripDevice;
            return hands;
        }

        private void ReadGrip(ref GorgeHands hands, Keyboard keys, Mouse mouse, Gamepad pad, float sensitivity, bool rock) // on a rope too
        {
            if (rock) _gripDevice = GripDevice.Legacy; // on a rock a direction is enough, and a hand is only led while a button holds the other one
            else if (keys != null && (keys.aKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame))
                _gripDevice = GripDevice.Keys;
            if (mouse != null && (rock ? mouse.leftButton.isPressed || mouse.rightButton.isPressed : mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                _gripDevice = GripDevice.Mouse;
            if (pad != null && (rock ? pad.leftTrigger.isPressed || pad.rightTrigger.isPressed : pad.leftTrigger.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame))
                _gripDevice = GripDevice.Pad;

            hands.GripDevice = _gripDevice;
            hands.Jump |= hands.Back;
            if (rock && _gripDevice == GripDevice.Legacy) { hands.Raise = keys != null && keys.rKey.isPressed; return; }
            var keyTurn = Vector2.zero;
            if (keys != null)
            {
                keyTurn = new Vector2(Axis(keys.rightArrowKey.isPressed, keys.leftArrowKey.isPressed),
                    Axis(keys.upArrowKey.isPressed, keys.downArrowKey.isPressed));
                if (keyTurn != Vector2.zero && (pad == null || pad.leftStick.ReadValue().sqrMagnitude <= .03f))
                    hands.Move = new Vector2(Axis(keys.dKey.isPressed, keys.aKey.isPressed), Axis(keys.wKey.isPressed, keys.sKey.isPressed));
                hands.Raise = keys.rKey.isPressed;
            }
            float glanceSpeed = 140f * sensitivity * Time.unscaledDeltaTime;
            hands.Glance = keyTurn * glanceSpeed;
            hands.FreeLook = keyTurn != Vector2.zero;
            if (mouse != null && keys != null && keys.altKey.isPressed)
            {
                hands.Glance += mouse.delta.ReadValue() * (.075f * sensitivity);
                hands.FreeLook = true;
            }
            if (pad != null && pad.rightShoulder.isPressed)
            {
                hands.Glance += hands.Right * glanceSpeed;
                hands.FreeLook = true;
            }

            switch (_gripDevice)
            {
                case GripDevice.Mouse when mouse != null:
                    hands.CloseLeft = mouse.leftButton.isPressed;
                    hands.CloseRight = mouse.rightButton.isPressed;
                    if (!hands.FreeLook) hands.HandDelta = mouse.delta.ReadValue() * (.075f * sensitivity * GorgeClient.HandPace);
                    break;
                case GripDevice.Keys when keys != null:
                    hands.Use = pad != null && pad.buttonSouth.wasPressedThisFrame;
                    hands.Whistle = false;
                    hands.CloseLeft = keys.aKey.isPressed;
                    hands.CloseRight = keys.dKey.isPressed;
                    var move = new Vector2(Axis(keys.eKey.isPressed, keys.qKey.isPressed), Axis(keys.wKey.isPressed, keys.sKey.isPressed));
                    hands.HandDelta = Vector2.ClampMagnitude(move, 1f) * (2f * sensitivity * Time.unscaledDeltaTime);
                    break;
                case GripDevice.Pad when pad != null:
                    hands.CloseLeft = pad.leftTrigger.isPressed;
                    hands.CloseRight = pad.rightTrigger.isPressed;
                    hands.LeftTarget = pad.leftStick.ReadValue();
                    hands.RightTarget = hands.Right;
                    break;
            }
        }

        private static float Axis(bool plus, bool minus) => (plus ? 1f : 0f) - (minus ? 1f : 0f);
    }
}
