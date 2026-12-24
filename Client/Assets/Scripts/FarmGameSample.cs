using StorybookFarm.Client.Sample;
using StorybookFarm.Client.World;
using StorybookFarm.Protocol;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace StorybookFarm.Client
{
    // What FarmGame does differently while the sample runs: its input, cameras and pickup.
    public sealed partial class FarmGame
    {
        private const float AimReach = 1f, BedReach = 2.5f;
        private const float WalkTop = PlayerMotion.Speed;

        // The stick is relative to the camera; the server wants the world's x and z.
        private Vector2 SampleAxes(Vector2 today, ConnectionPhase phase, float dt)
        {
            var blocked = ui.IsTyping || ui.PanelsOpen || !(session.Connected || cameraProbe);
            HoldCursor(blocked);
            sample.Input.Tick(sample.Driver.Driving, blocked, dt);
            if (sample.Driver.Driving) return Vector2.zero;
            sample.Camera.Look(blocked ? Vector2.zero : sample.Input.Look, sample.Input.Device != DeviceKind.KeyboardMouse);
            if (cameraProbe || PlaytestAxes.HasValue) return today;
            return blocked ? Vector2.zero : sample.Camera.ToWorld(sample.Input.Move);
        }

        // Escape or Alt frees the mouse for the buttons on screen; a click in the world takes it back.
        private void HoldCursor(bool blocked)
        {
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) cursorFreed = !blocked;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())) cursorFreed = false;
            var wanted = !blocked && !cursorFreed && !cameraProbe && Application.isFocused &&
                sample.Input.Device == DeviceKind.KeyboardMouse && !(keys != null && keys.leftAltKey.isPressed);
            var state = wanted ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != state) { Cursor.lockState = state; Cursor.visible = !wanted; }
        }

        private CameraSubject Subject(bool driving) => new CameraSubject
        {
            Feet = new Vector3(predicted.x, WorldGen.HeightAt(predicted.x, predicted.y), predicted.y),
            Heading = driving ? sample.Driver.Yaw : yaw,
            Speed = driving ? sample.Driver.Velocity : cameraIntent.magnitude,
            TopSpeed = driving ? 17f : WalkTop,
            Driving = driving,
            Working = !driving && focus != null && focus.plotId >= 0 && cameraIntent == Vector2.zero,
            LookBack = driving && sample.Input.Held(GameAction.LookBack)
        };

        private void SampleCamera(bool driving, float dt)
        {
            SightLine.Off();
            if (driving) sample.Camera.Look(sample.Input.Look, false);
            sample.Camera.Tick(cam, Subject(driving), dt);
            crowd.Local.SetShown(sample.Camera.BodyShown && !driving);
            sample.Hands.Tick(cameraTransform, sample.Camera.FirstPerson, driving, sample.Input.Steer, dt);
        }

        private void SampleKeys()
        {
            var input = sample.Input;
            if (input.Pressed(GameAction.Camera)) sample.Camera.Next(sample.Driver.Driving);
            if (input.Pressed(GameAction.GetOut))
                SendVehicle("dismount");
            if (input.Pressed(GameAction.Second) && NearPickup()) SendVehicle("mount");
            if (!input.Pressed(GameAction.Main) || (EventSystem.current != null && Cursor.lockState != CursorLockMode.Locked &&
                EventSystem.current.IsPointerOverGameObject())) return;
            var primary = buildMode ? BuildFocus().Primary : focus?.Primary;
            if (primary != null) Send(primary);
            else if (NearPickup()) SendVehicle("mount");
            else if (session.Connected) Hint("Nothing in reach - walk closer to a bed, node or villager.");
        }

        private bool NearPickup()
        {
            var car = SampleClient.Pickup(session.Store.Current);
            return car != null && string.IsNullOrEmpty(car.driverId) &&
                (new Vector2(car.x, car.z) - predicted).sqrMagnitude < 3.5f * 3.5f;
        }

        private void SendVehicle(string action) => session.QueueCommand(new FarmAction
        {
            commandId = System.Guid.NewGuid().ToString(), action = action, vehicle = SampleVehicles.Pickup
        });

        // In first person the bed in front of the eyes counts before the nearest one.
        private FarmFocus AimedBed(FarmSnapshot farm, bool connected)
        {
            if (sample == null || !sample.Camera.FirstPerson || Inside) return null;
            var ahead = predicted + new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad)) * AimReach;
            var aimed = FocusResolver.Resolve(farm, ahead, connected, null, session.Store.LocalPlayer?.name);
            if (aimed == null || aimed.plotId < 0) return null;
            var plot = FindPlot(farm, aimed.plotId);
            return plot != null && (new Vector2(plot.x, plot.z) - predicted).sqrMagnitude <= BedReach * BedReach ? aimed : null;
        }
    }
}
