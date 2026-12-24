using UnityEngine;

namespace StorybookFarm.Cliff
{
    public enum Chase { Quiet, Seen, Searched }

    // The patrol car. It drives on the road's coordinates and loses you when rock comes in between.
    public sealed class CliffPatrol : MonoBehaviour
    {
        public const float Sight = 55f, ForgetSeconds = 2.5f, SearchSeconds = 11f, ArrestSeconds = 3f, ArrestReach = 7f, LongestChase = 170f;
        public Chase State { get; private set; }
        public float Held { get; private set; }
        public float Gap { get; private set; }
        public bool Caught { get; private set; }
        private CliffTruck truck; private float along, side, speed, unseen, search, last, course = 1f, total; private bool tunnel;
        private GameObject view; private Light lamp;

        public static CliffPatrol Make(CliffWorld world, CliffTruck truck)
        {
            var made = new GameObject("Patrol") { layer = 2 }.AddComponent<CliffPatrol>(); made.transform.SetParent(world.Root, false); made.truck = truck;
            made.view = new GameObject("View"); made.view.transform.SetParent(made.transform, false);
            CliffShape paint = new CliffShape(), dark = new CliffShape(), glow = new CliffShape();
            paint.Box(new Vector3(0f, .75f, 0f), new Vector3(1.8f, .6f, 4.3f)); paint.Box(new Vector3(0f, 1.55f, -.2f), new Vector3(1.5f, .1f, 1.9f)); dark.Box(new Vector3(0f, 1.28f, -.2f), new Vector3(1.55f, .46f, 2f));
            foreach (var x in new[] { -.85f, .85f }) foreach (var z in new[] { -1.3f, 1.3f }) dark.Round(new Vector3(x - .13f, .4f, z), new Vector3(x + .13f, .4f, z), .4f, .4f, 12);
            glow.Box(new Vector3(0f, 1.7f, -.2f), new Vector3(1.2f, .18f, .3f)); foreach (var x in new[] { -.6f, .6f }) glow.Disc(new Vector3(x, .8f, 2.16f), Vector3.forward, .16f);
            paint.Build("Paint", world.Light, made.view.transform); dark.Build("Trim", world.Darker, made.view.transform); glow.Build("Bar", world.Siren, made.view.transform, false, false);
            made.lamp = new GameObject("Beam").AddComponent<Light>(); made.lamp.transform.SetParent(made.view.transform, false); made.lamp.transform.localPosition = new Vector3(0f, 1.8f, 0f); made.lamp.type = LightType.Spot; made.lamp.spotAngle = 70f; made.lamp.range = 45f; made.lamp.intensity = 160f;
            made.view.SetActive(false);
            return made;
        }

        public void Begin(float heading)
        {
            along = Mathf.Clamp(truck.Along - heading * 38f, 2f, CliffRoad.Length - 2f); if (Mathf.Abs(along - truck.Along) < 15f) along = truck.Along + heading * 38f;
            side = 0f; speed = 9f; State = Chase.Seen; Held = unseen = total = 0f; Caught = false; tunnel = CliffRoad.InTunnel(along, truck.Side); last = truck.Along;
            view.SetActive(true); Place();
        }

        public void End() { State = Chase.Quiet; Held = 0f; Caught = false; view.SetActive(false); }

        private void Update()
        {
            if (State == Chase.Quiet) return;
            var dt = Time.deltaTime; total += dt;
            Vector3 to = truck.transform.position - transform.position; Gap = to.magnitude;
            var hidden = Physics.Linecast(transform.position + Vector3.up * 1.6f, truck.transform.position + Vector3.up * 1.3f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            var sees = Gap < Sight && !hidden && Mathf.Abs(to.y) < 9f;
            if (sees)
            {
                State = Chase.Seen; unseen = 0f; last = truck.Along;
                if (CliffRoad.Tunnel(along) < 0f && !CliffRoad.InTunnel(along, side)) tunnel = CliffRoad.InTunnel(truck.Along, truck.Side) || truck.Side < -CliffRoad.LeftEdge;
            }
            else if (State == Chase.Seen && (unseen += dt) > ForgetSeconds) { State = Chase.Searched; search = 0f; }
            if (State == Chase.Searched && (search += dt) > SearchSeconds || total > LongestChase) { End(); return; }

            var goal = State == Chase.Seen ? truck.Along : last + course * 200f; var way = goal - along;
            if (Mathf.Abs(way) > 1f) course = Mathf.Sign(way);
            var bend = Vector3.Angle(CliffRoad.Forward(along), CliffRoad.Forward(Mathf.Clamp(along + course * 9f, 0f, CliffRoad.Length)));
            var want = State == Chase.Searched ? 8f : Gap < 12f ? 10.6f : Gap > 40f ? 15.5f : 12.6f;
            if (bend > 12f) want = Mathf.Min(want, 7.8f);
            if (State == Chase.Seen && Mathf.Abs(way) < 5.4f) want = 0f;
            speed = Mathf.MoveTowards(speed, want, (want < speed ? 12f : 5.5f) * dt); along = Mathf.Clamp(along + course * speed * dt, 2f, CliffRoad.Length - 2f);
            var bore = CliffRoad.Tunnel(along); var line = bore < 0f && tunnel ? bore : Mathf.Clamp(truck.Side, -2.2f, 2.2f) * (Gap < 25f && State == Chase.Seen ? .6f : 0f);
            if (bore == 0f) tunnel = false;
            side = Mathf.MoveTowards(side, line, 7f * dt); Place();

            if (sees && Gap < ArrestReach && Mathf.Abs(truck.Speed) < 1.5f) { Held += dt; if (Held >= ArrestSeconds) Caught = true; } else Held = Mathf.Max(0f, Held - dt * 2f);
            lamp.transform.localRotation = Quaternion.Euler(12f, Mathf.Sin(Time.time * 1.6f) * 60f, 0f);
        }

        private void Place() => transform.SetPositionAndRotation(CliffRoad.At(along, side), Quaternion.LookRotation(CliffRoad.Forward(along) * course));
    }
}
