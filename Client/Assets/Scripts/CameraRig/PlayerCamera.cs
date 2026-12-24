using StorybookFarm.Protocol.Sample;
using UnityEngine;

namespace StorybookFarm.Client.Sample
{
    // First person, close and far, on foot and in the car. The player turns it; it turns by itself
    // only behind a walking player on touch and gamepad, and behind the car.
    public sealed class PlayerCamera : ICameraRig
    {
        private float yaw, pitch;
        private float glance, sinceLook = 10f;
        private bool swingsBack, driving, placed, back;
        private float reach = 1f;
        // The view being left. It fades out over the change, so no change is a cut.
        private Vector3 leftOffset;
        private float leftField, change = 1f;
        private Vector3 lastOffset;
        private float lastField = 60f;
        private float work, fast, distance = 10f;

        public CameraMode Mode { get; private set; } = CameraChoice.Mode(false);
        public float Yaw => yaw + glance + (back ? 180f : 0f);
        public float Pitch => pitch;
        public bool FirstPerson => Mode == CameraMode.First;
        public bool BodyShown => distance >= CameraTuning.BodyHiddenBelow;

        public Vector2 ToWorld(Vector2 stick)
        {
            float sin = Mathf.Sin(yaw * Mathf.Deg2Rad), cos = Mathf.Cos(yaw * Mathf.Deg2Rad);
            return new Vector2(stick.x * cos + stick.y * sin, stick.y * cos - stick.x * sin);
        }

        public void Look(Vector2 degrees, bool swings)
        {
            swingsBack = swings;
            if (degrees.sqrMagnitude < 1e-8f) return;
            sinceLook = 0f;
            degrees *= CameraChoice.Sensitivity(Mode);
            if (CameraChoice.Inverted) degrees.y = -degrees.y;
            var place = CameraTuning.Of(Mode, driving);
            if (driving) glance = Mathf.Clamp(glance + degrees.x, -CameraTuning.CarGlance, CameraTuning.CarGlance);
            else yaw = Mathf.Repeat(yaw + degrees.x, 360f);
            pitch = Mathf.Clamp(pitch - degrees.y, -place.LookUp, place.LookDown);
        }

        public void Next(bool inCar)
        {
            Choose((CameraMode)(((int)Mode + 1) % 3));
            CameraChoice.Keep(inCar, Mode);
        }

        public void Choose(CameraMode mode)
        {
            if (mode == Mode) return;
            Mode = mode;
            Leave();
        }

        public void Snap(CameraSubject subject)
        {
            driving = subject.Driving;
            Mode = CameraChoice.Mode(driving);
            yaw = subject.Heading;
            pitch = glance = 0f;
            reach = 1f; change = 1f; work = fast = 0f;
            placed = false;
        }

        public void Tick(Camera camera, CameraSubject subject, float dt)
        {
            if (subject.Driving != driving)
            {
                driving = subject.Driving;
                Mode = CameraChoice.Mode(driving);
                if (driving) yaw = subject.Heading;
                pitch = glance = 0f;
                Leave();
            }
            back = driving && subject.LookBack;
            Turn(subject, dt);
            var place = CameraTuning.Of(Mode, driving);
            var hurry = subject.TopSpeed > 0f ? Mathf.Clamp01(Mathf.Abs(subject.Speed) / subject.TopSpeed) : 0f;
            fast = Ease(fast, driving ? hurry : 0f, 2.4f, dt);
            work = Ease(work, Mode == CameraMode.Far && !driving && subject.Working ? 1f : 0f, 4f, dt);

            var head = subject.Feet + Vector3.up * CameraTuning.HeadHeight;
            var up = Mathf.Lerp(place.Up, CameraTuning.WorkUp, work) - CameraTuning.HeadHeight;
            var tilt = Mathf.Lerp(place.Pitch, CameraTuning.WorkPitch, work);
            var facing = Quaternion.Euler(0f, Yaw, 0f);
            var rotation = facing * Quaternion.Euler(Mathf.Clamp(tilt + pitch, -80f, 80f), 0f, 0f);
            Vector3 offset;
            if (FirstPerson)
                // The driver's eyes stay in the seat when the head turns; on foot they are the head.
                offset = Quaternion.Euler(0f, driving ? subject.Heading : Yaw, 0f) * new Vector3(place.Right, up, -place.Back);
            else
                offset = facing * (Quaternion.Euler(pitch, 0f, 0f) *
                    new Vector3(place.Right, up, -Mathf.Lerp(place.Back, place.FastBack, fast)));
            var field = Mathf.Clamp(Mathf.Lerp(place.Field, place.FastField, fast) + CameraChoice.WiderBy,
                CameraTuning.LeastField, CameraTuning.MostField);

            change = Mathf.MoveTowards(change, 1f, dt / CameraTuning.ChangeSeconds);
            var blend = Mathf.SmoothStep(0f, 1f, change);
            offset = Vector3.Lerp(leftOffset, offset, placed ? blend : 1f);
            field = Mathf.Lerp(leftField, field, placed ? blend : 1f);
            placed = true;
            lastOffset = offset;
            lastField = field;

            var free = FirstPerson && change >= 1f ? 1f : FreeShare(head, offset);
            // In at once, out slowly: a wall must never be seen from the inside.
            reach = free < reach ? free : Mathf.MoveTowards(reach, free, dt / CameraTuning.ReturnSeconds);
            var at = head + offset * reach;
            at.y = Mathf.Max(at.y, World.WorldGen.HeightAt(at.x, at.z) + CameraTuning.Ball);
            distance = Vector3.Distance(at, head);
            if (driving && !FirstPerson) distance = Mathf.Max(distance, CameraTuning.BodyHiddenBelow);

            camera.transform.SetPositionAndRotation(at, rotation);
            camera.fieldOfView = field;
            camera.nearClipPlane = CameraTuning.NearPlane;
            camera.farClipPlane = CameraTuning.FarPlane;
        }

        private void Turn(CameraSubject subject, float dt)
        {
            sinceLook += dt;
            if (driving)
            {
                yaw = FirstPerson ? subject.Heading
                    : Mathf.LerpAngle(yaw, subject.Heading, 1f - Mathf.Exp(-dt / CameraTuning.CarBehindSeconds));
                if (sinceLook > CameraTuning.CarGlanceSeconds) glance = Ease(glance, 0f, 5f, dt);
                return;
            }
            if (FirstPerson || !swingsBack || subject.Speed < .5f || sinceLook < CameraTuning.SwingAfterSeconds) return;
            // Walking towards the camera is not a wish to turn around.
            var off = Mathf.DeltaAngle(yaw, subject.Heading);
            if (Mathf.Abs(off) > 150f) return;
            yaw = Mathf.Repeat(yaw + off * (1f - Mathf.Exp(-CameraTuning.SwingRate * dt)), 360f);
        }

        private void Leave()
        {
            leftOffset = lastOffset; leftField = lastField; change = 0f;
        }

        private static float Ease(float from, float to, float rate, float dt) =>
            Mathf.Lerp(from, to, 1f - Mathf.Exp(-rate * dt));

        // How much of the way from the head to the camera is free, 0 to 1.
        private static float FreeShare(Vector3 head, Vector3 offset)
        {
            var length = offset.magnitude;
            if (length < .001f) return 1f;
            var direction = offset / length;
            var free = length;
            var backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            if (Physics.SphereCast(head, CameraTuning.Ball, direction, out var hit, length,
                1 << CameraObstacles.Layer, QueryTriggerInteraction.Ignore)) free = hit.distance;
            // A cast that starts in touch with a wall does not report it; the thin line still does.
            if (Physics.Raycast(head, direction, out hit, length, 1 << CameraObstacles.Layer,
                QueryTriggerInteraction.Ignore)) free = Mathf.Min(free, Mathf.Max(0f, hit.distance - CameraTuning.Ball));
            Physics.queriesHitBackfaces = backfaces;
            return free / length;
        }
    }
}
