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

        public void Show(GorgeGame game, Vector3 eye)
        {
            if (_of != game) { Clear(); _of = game; } if (_others.Count == 0 && _look.HasForm("lift/weight")) Build(game);
            foreach (var o in _others)
            {
                var near = Mathf.Abs(eye.y - o.Top.y) < Near && (o.Top - eye).sqrMagnitude < Near * Near * 2f; foreach (var part in o.All) if (part.activeSelf != near) part.SetActive(near); if (!near) continue;
                var up = 0f; foreach (var c in game.State.cars) if (c.id == o.Car.Id) up = game.CarAt(c).y - o.Car.Stops[0].y; var at = o.Top + Vector3.down * up; o.Weight.position = Vector3.Lerp(o.Weight.position, at, (o.Weight.position - at).sqrMagnitude > 4f ? 1f : 1f - Mathf.Exp(-14f * Time.deltaTime)); at = o.Weight.position;
                if (o.Bag != null) { o.Bag.position = at; var on = !game.State.Has(o.Car.Id + ".bare"); if (o.Bag.gameObject.activeSelf != on) o.Bag.gameObject.SetActive(on); } if (o.Rope != null) { o.Rope.position = at + Vector3.up * .62f; o.Rope.localScale = new Vector3(1f, Mathf.Max(.1f, o.Car.Stops[o.Car.Stops.Length - 1].y + High - at.y - .62f), 1f); }
            }
        }

        public void Clear() { foreach (var o in _others) foreach (var part in o.All) Object.Destroy(part); _others.Clear(); }
    }
}
