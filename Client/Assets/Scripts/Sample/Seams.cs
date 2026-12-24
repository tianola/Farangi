using System.Collections.Generic;
using StorybookFarm.Protocol;
using UnityEngine;

namespace StorybookFarm.Client.Sample
{
    // Who the camera looks at, or through, this frame.
    public struct CameraSubject
    {
        public Vector3 Feet;
        public float Heading;
        public float Speed, TopSpeed;
        public bool Driving, Working, LookBack;
    }

    public interface ICameraRig
    {
        float Yaw { get; }
        bool FirstPerson { get; }
        // False when the camera is inside the body, or so close that the body would fill the picture.
        bool BodyShown { get; }
        Vector2 ToWorld(Vector2 stick);
        void Look(Vector2 degrees, bool swingsBack);
        void Next(bool driving);
        void Snap(CameraSubject subject);
        void Tick(Camera camera, CameraSubject subject, float dt);
    }

    public enum DeviceKind { KeyboardMouse, Gamepad, Touch }

    public enum GameAction
    {
        Main, Second, Eat, ToolNext, ToolPrevious, Phone, Map, Camera, LookBack, Handbrake, GetOut
    }

    public interface IInputMap
    {
        DeviceKind Device { get; }
        Vector2 Move { get; }
        // Degrees to turn this frame: right and up are positive.
        Vector2 Look { get; }
        float Throttle { get; }
        float Brake { get; }
        float Steer { get; }
        bool Pressed(GameAction action);
        bool Held(GameAction action);
        string Prompt(GameAction action);
        void Tick(bool driving, bool blocked, float dt);
    }

    public interface IDriver
    {
        bool Driving { get; }
        Vector2 Position { get; }
        float Yaw { get; }
        float Velocity { get; }
        void Tick(IInputMap input, VehicleSnapshot car, bool mine, float dt);
        // Inputs the server has not answered yet, oldest first.
        DriveInput[] Unanswered();
    }

    public interface IHands
    {
        void Tick(Transform eyes, bool shown, bool driving, float steer, float dt);
        void Perform(string action);
    }

    public interface ICityView
    {
        void Show(FarmSnapshot farm, float dt);
    }

    public interface IHud
    {
        void Show(FarmSnapshot farm, PlayerSnapshot local, IInputMap input, bool driving);
    }

    public interface ILook
    {
        void Tick(FarmSnapshot farm, float dt);
    }

    public interface ISounds
    {
        void Tick(FarmSnapshot farm, float dt);
    }

    public interface IPlacesView
    {
        void Show(FarmSnapshot farm, float dt);
    }

    // Every word of the sample goes through here. Until task 6 brings the texts it answers with the id.
    public static class Texts
    {
        public static string Get(string id, params object[] args) =>
            args == null || args.Length == 0 ? id : id + " " + string.Join(" ", args);
    }
}
