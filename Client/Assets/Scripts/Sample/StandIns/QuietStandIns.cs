using System.Collections.Generic;
using StorybookFarm.Protocol;
using UnityEngine;

namespace StorybookFarm.Client.Sample
{
    public sealed class PlainLook : ILook { public void Tick(FarmSnapshot farm, float dt) { } }

    public sealed class NoSounds : ISounds { public void Tick(FarmSnapshot farm, float dt) { } }

    public sealed class NoPlaces : IPlacesView { public void Show(FarmSnapshot farm, float dt) { } }

    // Follows the server's car without predicting. Task 1 replaces it.
    public sealed class StraightDriver : IDriver
    {
        private const float InputSeconds = .05f;
        private readonly List<DriveInput> waiting = new List<DriveInput>();
        private int sequence;
        private float sinceInput;

        public bool Driving { get; private set; }
        public Vector2 Position { get; private set; }
        public float Yaw { get; private set; }
        public float Velocity { get; private set; }

        public void Tick(IInputMap input, VehicleSnapshot car, bool mine, float dt)
        {
            if (car == null || !mine) { Driving = false; waiting.Clear(); return; }
            var authority = new Vector2(car.x, car.z);
            if (!Driving)
            {
                Driving = true; Position = authority; Yaw = car.yaw;
                sequence = car.ackSeq; sinceInput = 0f;
            }
            waiting.RemoveAll(sent => sent.seq <= car.ackSeq);
            sinceInput += dt;
            while (sinceInput >= InputSeconds)
            {
                sinceInput -= InputSeconds;
                waiting.Add(new DriveInput
                {
                    seq = ++sequence, throttle = input.Throttle, brake = input.Brake, steer = input.Steer,
                    hand = input.Held(GameAction.Handbrake)
                });
            }
            Velocity = car.velocity;
            var ease = 1f - Mathf.Exp(-9f * dt);
            Yaw = Mathf.LerpAngle(Yaw, car.yaw, ease);
            var facing = new Vector2(Mathf.Sin(Yaw * Mathf.Deg2Rad), Mathf.Cos(Yaw * Mathf.Deg2Rad));
            Position = Vector2.Lerp(Position + facing * (Velocity * dt), authority, ease * .5f);
        }

        // The server keeps six; anything older has missed its moment.
        public DriveInput[] Unanswered()
        {
            if (waiting.Count > 6) waiting.RemoveRange(0, waiting.Count - 6);
            return Driving ? waiting.ToArray() : null;
        }
    }

    // Two boxes where the hands belong, moving with each action.
    public sealed class GreyHands : IHands
    {
        private readonly Transform left, right;
        private float reach;

        public GreyHands()
        {
            left = Box("Left hand stand-in"); right = Box("Right hand stand-in");
        }

        public void Perform(string action) => reach = 1f;

        public void Tick(Transform eyes, bool shown, bool driving, float steer, float dt)
        {
            reach = Mathf.MoveTowards(reach, 0f, dt * 2.5f);
            Place(left, eyes, shown, -1f, driving, steer);
            Place(right, eyes, shown, 1f, driving, steer);
        }

        private void Place(Transform hand, Transform eyes, bool shown, float side, bool driving, float steer)
        {
            if (hand.gameObject.activeSelf != shown) hand.gameObject.SetActive(shown);
            if (!shown) return;
            var push = Mathf.Sin(reach * Mathf.PI) * .18f;
            var at = driving
                ? new Vector3(side * .19f, -.27f - side * steer * .08f, .52f)
                : new Vector3(side * .24f, -.27f, .46f + push);
            hand.SetPositionAndRotation(eyes.TransformPoint(at), eyes.rotation);
        }

        private static Transform Box(string name)
        {
            var box = GreyCity.Box(name, null, new Vector3(.08f, .08f, .2f), GreyCity.Pale);
            box.gameObject.SetActive(false);
            return box;
        }
    }
}
