using System.Collections.Generic;

namespace StorybookFarm.Client.Sample
{
    // One line of the control table in Docs/Design/05-HUD.md.
    public readonly struct InputLine
    {
        public readonly GameAction Action;
        public readonly bool OnFoot, Driving;
        public readonly string[] Keys, Pad;
        // The on-screen control that does the same on touch.
        public readonly string Touch;
        public InputLine(GameAction action, bool onFoot, bool driving, string touch, string[] keys, string[] pad)
        {
            Action = action; OnFoot = onFoot; Driving = driving; Touch = touch; Keys = keys; Pad = pad;
        }
    }

    public static class InputTable
    {
        public static readonly IReadOnlyList<InputLine> Lines = new[]
        {
            new InputLine(GameAction.Main, true, false, "main button", new[] { "<Keyboard>/e", "<Mouse>/leftButton" }, new[] { "<Gamepad>/buttonSouth" }),
            new InputLine(GameAction.Second, true, false, "upper button", new[] { "<Keyboard>/f" }, new[] { "<Gamepad>/buttonWest" }),
            new InputLine(GameAction.Eat, true, false, "lower button", new[] { "<Keyboard>/q" }, new[] { "<Gamepad>/dpad/down" }),
            new InputLine(GameAction.ToolNext, true, false, "middle button", new[] { "<Mouse>/scroll/up" }, new[] { "<Gamepad>/rightShoulder" }),
            new InputLine(GameAction.ToolPrevious, true, false, "middle button, held", new[] { "<Mouse>/scroll/down" }, new[] { "<Gamepad>/leftShoulder" }),
            new InputLine(GameAction.Phone, true, true, "phone button", new[] { "<Keyboard>/tab" }, new[] { "<Gamepad>/start" }),
            new InputLine(GameAction.Map, true, true, "phone, map", new[] { "<Keyboard>/m" }, new[] { "<Gamepad>/select" }),
            new InputLine(GameAction.Camera, true, true, "camera button", new[] { "<Keyboard>/v" }, new[] { "<Gamepad>/rightStickPress" }),
            new InputLine(GameAction.LookBack, false, true, "double tap on the right half", new[] { "<Keyboard>/c" }, new[] { "<Gamepad>/leftStickPress" }),
            new InputLine(GameAction.Handbrake, false, true, "handbrake button", new[] { "<Keyboard>/space" }, new[] { "<Gamepad>/buttonSouth" }),
            new InputLine(GameAction.GetOut, false, true, "throttle when standing", new[] { "<Keyboard>/f" }, new[] { "<Gamepad>/buttonNorth" }),
        };
    }
}
