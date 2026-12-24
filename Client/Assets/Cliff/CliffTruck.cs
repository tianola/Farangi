using UnityEngine;

namespace StorybookFarm.Cliff
{
    // The farm's pickup. It moves on the road's own coordinates, so it cannot fall or get stuck.
    public sealed class CliffTruck : MonoBehaviour
    {
        public const float Half = .95f, Reach = 1.45f, HardHit = 7f;
        public float Throttle, Steer; public bool Handbrake;
        public float Along { get; private set; }
        public float Side { get; private set; }
        public float Speed { get; private set; }
        public bool Better, GateOpen;
        public System.Action<float> Hit;
        private Vector3 place, velocity; private float yaw, pitch, wheel, left; private float quiet;
        private Transform body; private readonly Transform[] wheels = new Transform[4]; private readonly GameObject[] crates = new GameObject[CliffDay.TruckRoom];
        private GameObject box; private Light[] lamps;
        public float Top => Better ? 18.5f : 16.5f;
        private float Grip => (Better ? 11f : 9f) * (Handbrake ? .55f : 1f);
        public float Facing => Vector3.Dot(transform.forward, CliffRoad.Forward(Along)) < 0f ? -1f : 1f;
        public Vector3 Velocity => velocity;
        public Vector3 Bed => transform.TransformPoint(new Vector3(0f, .6f, -2.7f));
        public Vector3 Seat => transform.TransformPoint(new Vector3(-.42f, 1.66f, .56f));

        public static CliffTruck Make(CliffWorld world)
        {
            var made = new GameObject("Pickup") { layer = 2 }.AddComponent<CliffTruck>(); made.transform.SetParent(world.Root, false);
            made.body = new GameObject("Body").transform; made.body.SetParent(made.transform, false);
            CliffShape paint = new CliffShape(), dark = new CliffShape(), glow = new CliffShape(), red = new CliffShape();
            paint.Box(new Vector3(0f, .72f, 0f), new Vector3(1.8f, .22f, 4.4f)); paint.Box(new Vector3(0f, .98f, 1.62f), new Vector3(1.7f, .42f, 1.2f));
            paint.Box(new Vector3(0f, .98f, .45f), new Vector3(1.8f, .4f, 1.3f)); paint.Box(new Vector3(0f, 1.98f, .3f), new Vector3(1.56f, .1f, 1.25f));
            foreach (var x in new[] { -.75f, .75f }) { foreach (var z in new[] { -.28f, .9f }) paint.Box(new Vector3(x, 1.57f, z), new Vector3(.08f, .8f, .08f)); paint.Box(new Vector3(x * 1.15f, 1.02f, -1.2f), new Vector3(.08f, .42f, 1.95f)); }
            paint.Box(new Vector3(0f, 1.02f, -2.15f), new Vector3(1.8f, .42f, .08f)); dark.Box(new Vector3(0f, .62f, 2.24f), new Vector3(1.86f, .16f, .12f)); dark.Box(new Vector3(0f, .62f, -2.24f), new Vector3(1.86f, .16f, .12f));
            foreach (var x in new[] { -.6f, .6f }) { glow.Disc(new Vector3(x, .98f, 2.23f), Vector3.forward, .15f); red.Box(new Vector3(x, .86f, -2.2f), new Vector3(.3f, .1f, .04f)); }
            paint.Build("Paint", world.Mid, made.body); dark.Build("Trim", world.Darker, made.body); glow.Build("Lamps", world.Glow, made.body, false, false); red.Build("Rear lamps", world.Red, made.body);
            for (var i = 0; i < 4; i++)
            {
                var tyre = new CliffShape(); tyre.Round(Vector3.left * .15f, Vector3.right * .15f, .42f, .42f, 14);
                made.wheels[i] = tyre.Build("Wheel", world.Darker, made.body).transform; made.wheels[i].localPosition = new Vector3(i % 2 == 0 ? -.88f : .88f, .42f, i < 2 ? 1.35f : -1.35f);
            }
            for (var i = 0; i < made.crates.Length; i++)
            {
                var crate = new CliffShape(); crate.Box(Vector3.zero, new Vector3(.62f, .36f, .44f)); made.crates[i] = crate.Build("Crate", world.Wood, made.body);
                made.crates[i].transform.localPosition = new Vector3(i % 2 == 0 ? -.4f : .4f, 1.02f, -.65f - i / 2 * .46f);
            }
            var strange = new CliffShape(); strange.Box(Vector3.zero, new Vector3(1f, .8f, .9f)); made.box = strange.Build("Box", world.Orange, made.body); made.box.transform.localPosition = new Vector3(0f, 1.3f, -1.4f); made.box.SetActive(false);
            var solid = made.gameObject.AddComponent<BoxCollider>(); solid.center = new Vector3(0f, .95f, 0f); solid.size = new Vector3(1.85f, 1.3f, 4.4f);
            var rigid = made.gameObject.AddComponent<Rigidbody>(); rigid.isKinematic = true;
            made.lamps = new Light[2];
            for (var i = 0; i < 2; i++)
            {
                var lamp = new GameObject("Headlight").AddComponent<Light>(); lamp.transform.SetParent(made.body, false); lamp.transform.localPosition = new Vector3(i == 0 ? -.6f : .6f, 1f, 2.3f); lamp.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
                lamp.type = LightType.Spot; lamp.range = 38f; lamp.spotAngle = 62f; lamp.intensity = 60f; lamp.color = new Color(1f, .95f, .82f); made.lamps[i] = lamp;
            }
            return made;
        }

        public void Park(float along, float side, bool backwards = false)
        {
            Along = along; Side = side; place = CliffRoad.At(along, side); velocity = Vector3.zero; Speed = Throttle = Steer = 0f;
            var f = CliffRoad.Forward(along) * (backwards ? -1f : 1f); yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; Settle(); Show(0f);
        }

        public void Show(int count, bool strange) { for (var i = 0; i < crates.Length; i++) crates[i].SetActive(i < count); box.SetActive(strange); }
        public void Lamps(bool on) { foreach (var lamp in lamps) lamp.enabled = on; }

        private void Update()
        {
            left = Mathf.Min(left + Time.deltaTime, .25f);
            const float step = 1f / 100f;
            while (left >= step) { Step(step); left -= step; }
            Show(Time.deltaTime);
        }

        public void Step(float dt)
        {
            quiet -= dt;
            Vector3 f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, r = new Vector3(f.z, 0f, -f.x);
            float ahead = Vector3.Dot(velocity, f), across = Vector3.Dot(velocity, r), top = Top;
            if (Throttle > 0f) ahead += (ahead < -.2f ? 11f : 6f * Mathf.Clamp01(1f - ahead / top) + (ahead < 4f ? 1.2f : 0f)) * Throttle * dt;
            else if (Throttle < 0f) ahead += (ahead > .3f ? 12f : ahead > -5f ? 4f : 0f) * Throttle * dt;
            else ahead = Mathf.MoveTowards(ahead, 0f, 1.1f * dt);
            if (Handbrake) ahead = Mathf.MoveTowards(ahead, 0f, 6f * dt);
            if (Mathf.Abs(ahead) > .4f || Throttle != 0f) ahead += Mathf.Sin(pitch * Mathf.Deg2Rad) * 3f * dt;
            wheel = Mathf.MoveTowards(wheel, Steer, 4.5f * dt);
            var angle = Mathf.Lerp(34f, 12f, Mathf.Abs(ahead) / top) * wheel;
            var turn = ahead / 2.7f * Mathf.Tan(angle * Mathf.Deg2Rad);
            var most = (Better ? 11f : 9f) * (Handbrake ? 1.5f : 1f) / Mathf.Max(2f, Mathf.Abs(ahead));
            turn = Mathf.Clamp(turn, -most, most);
            across = Mathf.MoveTowards(across, 0f, Grip * 1.35f * dt);
            velocity = f * ahead + r * across; yaw += turn * Mathf.Rad2Deg * dt; place += velocity * dt;
            for (var k = -1; k <= 1; k++) Keep(k * Reach);
            Settle();
            Speed = Vector3.Dot(velocity, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward);
        }

        private void Keep(float offset)
        {
            var f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward; var at = place + f * offset;
            var s = CliffRoad.Nearest(at, out var side, Along); CliffRoad.Room(s, side, Half, out var least, out var most);
            var push = side < least ? least - side : side > most ? most - side : 0f;
            if (push != 0f)
            {
                var right = CliffRoad.Right(s); place += right * push; yaw += Mathf.Clamp(Vector3.Dot(right, new Vector3(f.z, 0f, -f.x)) * push * offset * 16f, -4f, 4f);
                Stop(right * Mathf.Sign(push));
            }
            var ahead = CliffRoad.Forward(s); float end = GateOpen ? CliffRoad.Length - 4f : CliffRoad.GateAt - .8f;
            if (s > end) { place -= ahead * (s - end); Stop(-ahead); }
            else if (s < 1.2f) { place += ahead * (1.2f - s); Stop(ahead); }
        }

        private void Stop(Vector3 away)
        {
            away.y = 0f; away.Normalize(); var into = -Vector3.Dot(velocity, away);
            if (into <= 0f) return;
            velocity += away * into; velocity *= 1f - Mathf.Clamp01(into * .035f);
            if (into > 2.5f && quiet <= 0f) { quiet = .5f; Hit?.Invoke(into); }
        }

        private void Settle()
        {
            Along = CliffRoad.Nearest(place, out var side, Along); Side = side;
            var f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float front = CliffRoad.At(CliffRoad.Nearest(place + f * Reach, out _, Along)).y, back = CliffRoad.At(CliffRoad.Nearest(place - f * Reach, out _, Along)).y;
            place.y = (front + back) * .5f; pitch = Mathf.Atan2(back - front, Reach * 2f) * Mathf.Rad2Deg;
        }

        private void Show(float dt)
        {
            transform.SetPositionAndRotation(place, Quaternion.Euler(pitch, yaw, 0f));
            for (var i = 0; i < 4; i++) { wheels[i].localRotation = Quaternion.Euler(0f, i < 2 ? wheel * 26f : 0f, 0f) * Quaternion.Euler((wheels[i].localEulerAngles.x + Speed * dt / .42f * Mathf.Rad2Deg) % 360f, 0f, 0f); }
        }
    }
}
