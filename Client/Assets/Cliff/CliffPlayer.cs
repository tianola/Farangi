using UnityEngine;

namespace StorybookFarm.Cliff
{
    public sealed class CliffPlayer : MonoBehaviour
    {
        public const float Walk = 3.2f, Sprint = 6.2f, Eye = 1.62f;
        public float Yaw, Pitch; public bool Close, CarClose = true; public CliffTruck Seat;
        public CharacterController Body { get; private set; }
        public System.Action Stepped;
        private Transform view, crate; private Camera eye; private float fall, stride, reach; private Vector3 safe; private Vector3 carEye;

        public static CliffPlayer Make(CliffWorld world, Camera eye)
        {
            var root = world.Person("Farmer", CliffWorld.WakePlace, 180f, world.Wood, 1.75f, false); var made = root.gameObject.AddComponent<CliffPlayer>(); root.gameObject.layer = 2;
            made.view = new GameObject("View").transform; made.view.SetParent(root, false); foreach (var part in root.GetComponentsInChildren<MeshRenderer>()) part.transform.SetParent(made.view, false);
            var body = root.gameObject.AddComponent<CharacterController>(); body.height = 1.75f; body.radius = .3f; body.center = Vector3.up * .9f; body.stepOffset = .35f; body.slopeLimit = 50f; made.Body = body;
            var box = new CliffShape(); box.Box(Vector3.zero, new Vector3(.62f, .36f, .44f)); made.crate = box.Build("Crate", world.Wood, root).transform;
            var crop = new CliffShape(); foreach (var x in new[] { -.18f, 0f, .18f }) crop.Ball(new Vector3(x, .2f, 0f), Vector3.one * .095f, 7, 5); crop.Build("Crop", world.Crop, made.crate); made.crate.gameObject.SetActive(false);
            made.eye = eye; made.safe = root.position; made.Yaw = 180f; return made;
        }

        public bool Driving => Seat != null;
        public Vector3 Place => Driving ? Seat.transform.position : transform.position;

        public void Put(Vector3 place, float yaw, float pitch = 0f) { Body.enabled = false; transform.position = place; Body.enabled = true; Yaw = yaw; Pitch = pitch; fall = 0f; safe = place; }

        public void Carry(bool on) => crate.gameObject.SetActive(on);

        // Returns true after a fall, once the player is back on the last firm place.
        public bool Move(CliffInput input, float dt)
        {
            Yaw += input.Look.x; Pitch = Mathf.Clamp(Pitch - input.Look.y, -80f, 80f); var turn = Quaternion.Euler(0f, Yaw, 0f);
            var want = Vector2.ClampMagnitude(input.Move, 1f) * (input.Run ? Sprint : Walk); var flat = turn * new Vector3(want.x, 0f, want.y);
            if (Body.isGrounded) { fall = input.Jump ? 4.4f : -2f; if (flat.sqrMagnitude > .1f) safe = transform.position; } else fall -= 14f * dt;
            Body.Move((flat + Vector3.up * fall) * dt);
            if (Body.isGrounded && flat.sqrMagnitude > .5f && (stride += flat.magnitude * dt) > 2.1f) { stride = 0f; Stepped?.Invoke(); }
            transform.rotation = turn; view.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(stride * Mathf.PI / 2.1f)) * .04f);
            if (transform.position.y > safe.y - 9f) return false;
            Put(CliffRoad.At(CliffRoad.Nearest(safe, out _)) + Vector3.up * .2f, Yaw); return true;
        }

        public void Look(CliffInput input, float dt)
        {
            if (Driving) { Drive(input, dt); return; }
            var head = transform.position + Vector3.up * Eye; var turn = Quaternion.Euler(Pitch, Yaw, 0f); view.gameObject.SetActive(Close);
            crate.localPosition = new Vector3(0f, Close ? 1f : 1.02f, Close ? .5f : .72f); eye.fieldOfView = Mathf.MoveTowards(eye.fieldOfView, Close ? 56f : 66f, dt * 90f);
            if (!Close) { reach = 0f; eye.transform.SetPositionAndRotation(head + Vector3.up * Mathf.Sin(stride * Mathf.PI / 1.05f) * .02f, turn); return; }
            var side = head + turn * new Vector3(.55f, .15f, 0f); reach = Mathf.MoveTowards(reach, Clear(side, turn * Vector3.back, 2.4f), dt * 6f); reach = Mathf.Min(reach, Clear(side, turn * Vector3.back, 2.4f));
            eye.transform.SetPositionAndRotation(side + turn * Vector3.back * reach, turn);
        }

        public void SitDown(CliffTruck truck) { Seat = truck; Body.enabled = false; view.gameObject.SetActive(false); Yaw = Pitch = 0f; carEye = truck.transform.forward; }

        public void GetOut(Vector3 place, float yaw) { Seat = null; Put(place, yaw); }

        // While driving, yaw and pitch are only the glance away from the road.
        private void Drive(CliffInput input, float dt)
        {
            Yaw = Mathf.Clamp(Yaw + input.Look.x, -170f, 170f); Pitch = Mathf.Clamp(Pitch - input.Look.y, -25f, 30f);
            if (input.Look.sqrMagnitude < .01f && Mathf.Abs(Seat.Speed) > 3f) { Yaw = Mathf.Lerp(Yaw, 0f, dt * 1.8f); Pitch = Mathf.Lerp(Pitch, 0f, dt * 1.8f); }
            var ahead = Seat.transform.forward * (Seat.Speed < -1.5f ? -1f : 1f); transform.position = Seat.transform.position;
            if (!CarClose) { eye.fieldOfView = Mathf.MoveTowards(eye.fieldOfView, 68f, dt * 60f); eye.transform.SetPositionAndRotation(Seat.Seat, Quaternion.LookRotation(Seat.transform.forward) * Quaternion.Euler(Pitch, Yaw, 0f)); return; }
            carEye = Vector3.Slerp(carEye, ahead, 1f - Mathf.Exp(-dt * 5f)); var turn = Quaternion.LookRotation(carEye) * Quaternion.Euler(10f + Pitch, Yaw, 0f);
            var from = Seat.transform.position + Vector3.up * 1.5f; var way = turn * Vector3.back; reach = Mathf.MoveTowards(reach, 6f, dt * 6f); reach = Mathf.Min(reach, Clear(from, way, 6f));
            eye.fieldOfView = Mathf.MoveTowards(eye.fieldOfView, 60f + Mathf.Abs(Seat.Speed) * .5f, dt * 30f); eye.transform.SetPositionAndRotation(from + way * reach + Vector3.up * .5f, turn);
        }

        private static float Clear(Vector3 from, Vector3 way, float most) => Physics.SphereCast(from, .22f, way, out var hit, most, ~(1 << 2), QueryTriggerInteraction.Ignore) ? Mathf.Max(.2f, hit.distance) : most;
    }
}
