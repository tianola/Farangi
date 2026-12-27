using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>The other end of a lift that is worked by hand: a weight that goes down while the lift goes up, the bag on it, the bags on the upper floor and the line that lets one go.</summary>
    public sealed class GorgeWeightView
    {
        private const float Side = 1.5f, Before = .75f, High = 3.4f, Near = 70f; // beside the lift, in front of the upper floor's edge, the wheel over the upper floor, and how far it is drawn
        private sealed class Other { public Car Car; public Transform Weight, Bag, Rope; public List<GameObject> All = new List<GameObject>(); public Vector3 Top; public float Way; }
        private readonly GorgeLook _look; private readonly List<Other> _others = new List<Other>(); private GorgeGame _of;
        public GorgeWeightView(GorgeLook look) { _look = look; }

        private static bool Hung(GorgeGame game, Car car) => car.Look == "lift" && game.Place.Grip(car.Grip) is { Kind: Grip.Rope };

        private GameObject Put(Other o, string form, Vector3 at) { var part = _look.Copy(form); if (part == null) return null; part.SetActive(true); part.transform.SetPositionAndRotation(at, Quaternion.identity); o.All.Add(part); return part; }

        private void Build(GorgeGame game)
        {
            foreach (var car in game.Place.Cars) if (Hung(game, car))
            {
                var low = GorgeReach.V(car.Stops[0]); var top = GorgeReach.V(car.Stops[car.Stops.Length - 1]); var o = new Other { Car = car, Way = top.y - low.y }; o.Top = new Vector3(top.x + Side, top.y + .1f, top.z + Before * Mathf.Sign(low.z - top.z) + (low.z - top.z) * .3f);
                if (Put(o, "lift/weight", o.Top) is not { } weight) continue; o.Weight = weight.transform; o.Bag = Put(o, "lift/bag", o.Top)?.transform; o.Rope = Put(o, "lift/rope", o.Top)?.transform; Put(o, "lift/wheel", new Vector3(o.Top.x, top.y + High, o.Top.z));
                foreach (var s in game.Place.Spots) if (s.Kind == "sandbag" && s.Data == car.Id) Put(o, s.At.y > (low.y + top.y) * .5f ? "lift/pile" : "lift/line", GorgeReach.V(s.At)); _others.Add(o);
            }
        }

        // Where a lift goes through a floor on its way, or null. The boards are left out there and two flaps lie over the hole.
        public const float Half = .95f;
        public static P3? Gap(GorgePlace place, Deck d)
        {
            foreach (var car in place.Cars)
            {
                if (car.Look != "lift") continue; var a = car.Stops[0]; var b = car.Stops[car.Stops.Length - 1]; if (a.y > b.y) (a, b) = (b, a); if (d.Y < a.y + .5f || d.Y > b.y + .05f) continue;
                var at = Vector3.Lerp(GorgeReach.V(a), GorgeReach.V(b), Mathf.Clamp01((d.Y - a.y) / (b.y - a.y))); if (Mathf.Abs(at.x - d.X) < d.HalfX && Mathf.Abs(at.z - d.Z) < d.HalfZ) return new P3(at.x, d.Y, at.z);
            }
            return null;
        }

        private sealed class Flaps { public Car Car; public Vector3 At; public Transform Left, Right; public float Open; }
        private readonly List<Flaps> _flaps = new List<Flaps>();
        private void Holes(GorgeGame game)
        {
            foreach (var d in game.Place.Decks)
            {
                if (d.Look != "grid" || d.Slope != 0f || d.Yaw != 0f || !(Gap(game.Place, d) is { } gap)) continue; Car car = null; foreach (var c in game.Place.Cars) if (c.Look == "lift" && Mathf.Abs(c.Stops[0].x - gap.x) < 1f) car = c; var l = _look.Copy("lift/flap"); var r = _look.Copy("lift/flap"); if (car == null || l == null || r == null) continue;
                _flaps.Add(new Flaps { Car = car, At = GorgeReach.V(gap), Left = l.transform, Right = r.transform, Open = 1f });
            }
        }

        // They stand open while the lift, or whoever is in it, is in the hole.
        private void Lids(GorgeGame game, Vector3 eye)
        {
            foreach (var f in _flaps)
            {
                var near = (f.At - eye).sqrMagnitude < Near * Near; if (f.Left.gameObject.activeSelf != near) { f.Left.gameObject.SetActive(near); f.Right.gameObject.SetActive(near); } if (!near) continue; var y = 0f; foreach (var c in game.State.cars) if (c.id == f.Car.Id) y = game.CarAt(c).y;
                var free = f.At.y - y > 3.1f || y - f.At.y > .5f; f.Open = Mathf.MoveTowards(f.Open, free ? 0f : 1f, Time.deltaTime * (free ? 1.1f : 3f)); var turn = Mathf.SmoothStep(0f, 1f, f.Open) * 100f;
                f.Left.SetPositionAndRotation(f.At + Vector3.left * Half, Quaternion.Euler(0f, 0f, turn)); f.Right.SetPositionAndRotation(f.At + Vector3.right * Half, Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(0f, 0f, turn));
            }
        }

        // A cabin's other end runs on the second cable beside it, the other way.
        public static Vector3 Beside(Car car) { var way = GorgeReach.V(car.Stops[1]) - GorgeReach.V(car.Stops[0]); return Vector3.Cross(Vector3.up, way).normalized * Track + Vector3.up * 2.75f; } public const float Track = 1.25f;
        private readonly Dictionary<string, (Transform weight, Transform rope)> _far = new Dictionary<string, (Transform, Transform)>();
        private void Cabins(GorgeGame game, Vector3 eye)
        {
            foreach (var car in game.Place.Cars)
            {
                if (game.Place.Grip(car.Grip)?.Brake == null) continue; if (!_far.TryGetValue(car.Id, out var o)) { var w = _look.Copy("lift/weight"); var r = _look.Copy("lift/rope"); if (w == null || r == null) continue; _far[car.Id] = o = (w.transform, r.transform); }
                var t = 0f; foreach (var c in game.State.cars) if (c.id == car.Id) t = 1f - c.at; var at = Vector3.Lerp(GorgeReach.V(car.Stops[0]), GorgeReach.V(car.Stops[1]), t) + Beside(car); var near = (at - eye).sqrMagnitude < Near * Near; if (o.weight.gameObject.activeSelf != near) { o.weight.gameObject.SetActive(near); o.rope.gameObject.SetActive(near); } if (!near) continue;
                o.weight.position = at + Vector3.down * 1.3f; o.rope.position = at + Vector3.down * .68f; o.rope.localScale = new Vector3(1f, .68f, 1f);
            }
        }

        // The weight of a hoist hangs in its frame and stands as high as its rope was pulled.
        private readonly Dictionary<string, (Transform weight, Transform rope)> _hoists = new Dictionary<string, (Transform, Transform)>();
        private void Hoists(GorgeGame game, Vector3 eye)
        {
            foreach (var h in game.State.hoists)
            {
                var g = game.Place.Grip(GorgeHoist.Rope(h.id)); var spot = game.Place.Spot(h.id); if (g == null || spot == null) continue; if (!_hoists.TryGetValue(h.id, out var o)) { var w = _look.Copy("lift/weight"); var r = _look.Copy("lift/rope"); if (w == null || r == null) continue; _hoists[h.id] = o = (w.transform, r.transform); }
                var top = GorgeReach.V(spot.At) + new Vector3(Mathf.Sign(g.At.x - spot.At.x) * .95f, 2.45f, .9f); var near = (top - eye).sqrMagnitude < Near * Near; if (o.weight.gameObject.activeSelf != near) { o.weight.gameObject.SetActive(near); o.rope.gameObject.SetActive(near); } if (!near) continue;
                var at = top + Vector3.down * Mathf.Lerp(2.4f, .75f, game.Turned(g.Id)); o.weight.position = Vector3.Lerp(o.weight.position, at, (o.weight.position - at).sqrMagnitude > 1f ? 1f : 1f - Mathf.Exp(-14f * Time.deltaTime)); o.rope.position = o.weight.position + Vector3.up * .62f; o.rope.localScale = new Vector3(1f, Mathf.Max(.05f, top.y - o.rope.position.y), 1f);
            }
        }

        public void Show(GorgeGame game, Vector3 eye)
        {
            if (_of != game) { Clear(); _of = game; } if (_others.Count == 0 && _look.HasForm("lift/weight")) { Build(game); Holes(game); } Cabins(game, eye); Lids(game, eye); Hoists(game, eye);
            foreach (var o in _others)
            {
                var near = Mathf.Abs(eye.y - o.Top.y) < Near && (o.Top - eye).sqrMagnitude < Near * Near * 2f; foreach (var part in o.All) if (part.activeSelf != near) part.SetActive(near); if (!near) continue;
                var up = 0f; foreach (var c in game.State.cars) if (c.id == o.Car.Id) up = game.CarAt(c).y - o.Car.Stops[0].y; var at = o.Top + Vector3.down * up; o.Weight.position = Vector3.Lerp(o.Weight.position, at, (o.Weight.position - at).sqrMagnitude > 4f ? 1f : 1f - Mathf.Exp(-14f * Time.deltaTime)); at = o.Weight.position;
                if (o.Bag != null) { o.Bag.position = at; var on = !game.State.Has(o.Car.Id + ".bare"); if (o.Bag.gameObject.activeSelf != on) o.Bag.gameObject.SetActive(on); } if (o.Rope != null) { o.Rope.position = at + Vector3.up * .62f; o.Rope.localScale = new Vector3(1f, Mathf.Max(.1f, o.Car.Stops[o.Car.Stops.Length - 1].y + High - at.y - .62f), 1f); }
            }
        }

        public void Clear() { foreach (var o in _others) foreach (var part in o.All) Object.Destroy(part); _others.Clear(); foreach (var o in _far.Values) { Object.Destroy(o.weight.gameObject); Object.Destroy(o.rope.gameObject); } _far.Clear(); foreach (var o in _hoists.Values) { Object.Destroy(o.weight.gameObject); Object.Destroy(o.rope.gameObject); } _hoists.Clear(); foreach (var f in _flaps) { Object.Destroy(f.Left.gameObject); Object.Destroy(f.Right.gameObject); } _flaps.Clear(); }
    }
}
