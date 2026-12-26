using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The boats that people row: the hull as it rolls, both oars, the lines to the jetties and the fog that comes over the side.
    /// The hands of whoever rows or pulls are taken from here, so that they always lie on what is drawn.
    /// </summary>
    public sealed class GorgeHullView
    {
        private const float Pin = .62f, PinZ = -.45f, PinY = .46f, Swing = .27f, Far = 90f; private const int Parts = 7;
        private sealed class Hull { public GameObject Car, Pins, Fog; public readonly Transform[] Oars = new Transform[2]; public readonly float[] Dip = new float[2], Pull = { .2f, .2f }, Out = new float[2]; public readonly List<Transform> Line = new List<Transform>(); public readonly Transform[] Posts = new Transform[2]; public float Slack = 1f; }
        private readonly GorgeLook _look; private readonly Dictionary<string, Hull> _hulls = new Dictionary<string, Hull>();
        public GorgeHullView(GorgeLook look) { _look = look; }

        public void Clear()
        {
            foreach (var h in _hulls.Values) { Drop(h.Pins); Drop(h.Fog); foreach (var o in h.Oars) Drop(o); foreach (var o in h.Line) Drop(o); foreach (var o in h.Posts) Drop(o); }
            _hulls.Clear(); void Drop(Object o) { if (o is Transform t) o = t != null ? t.gameObject : null; if (o != null) Object.Destroy(o); }
        }

        /// <summary>Puts the drawn hull where the rules have it, and everything that hangs on it.</summary>
        public void Show(GorgeGame game, Vector3 near, float step)
        {
            foreach (var ride in game.State.rides)
            {
                var car = _look.Part(_look.Of("car/", ride.id)); if (car == null) continue; var at = GorgeReach.V(ride.Shown()); var k = 1f - Mathf.Exp(-14f * step); var body = car.transform;
                body.position = (at - body.position).sqrMagnitude > 9f ? at : Vector3.Lerp(body.position, at, k); body.rotation = Quaternion.Slerp(body.rotation, Quaternion.Euler(Mathf.Sin(Time.time * .9f + at.x) * .8f, ride.Looks() * Mathf.Rad2Deg, ride.boat.roll * Mathf.Rad2Deg), k);
                var seen = (at - near).sqrMagnitude < Far * Far; if (!_hulls.TryGetValue(ride.id, out var h)) { if (!seen) continue; _hulls[ride.id] = h = Make(game, ride.id, car); }
                Oars(game, ride, h, step); Line(game, ride, h, step); if (h.Fog == null) continue; var deep = Mathf.Clamp01(ride.boat.water / GorgeBoat.MostWater); if (h.Fog.activeSelf != deep > .02f) h.Fog.SetActive(deep > .02f); h.Fog.transform.localPosition = new Vector3(0f, Mathf.Lerp(-.03f, .33f, deep), 0f);
            }
        }

        private Hull Make(GorgeGame game, string id, GameObject car)
        {
            var h = new Hull { Car = car, Pins = Copy("boat/pins", car.transform), Fog = Copy("boat/fog", car.transform) }; for (var i = 0; i < 2; i++) h.Oars[i] = Copy("boat/oar", car.transform)?.transform; for (var i = 0; i < Parts; i++) if (Copy("boat/rope", null) is { } r) h.Line.Add(r.transform);
            var ride = game.Place.Car(id); for (var i = 0; i < 2; i++) if (Copy("boat/post", null) is { } post) { h.Posts[i] = post.transform; post.transform.SetPositionAndRotation(Post(ride, i), Quaternion.Euler(0f, GorgeRides.Outward(ride, i) * Mathf.Rad2Deg, 0f)); } return h;
        }
        private GameObject Copy(string form, Transform to) { var o = _look.Copy(form); if (o == null) return null; if (to != null) o.transform.SetParent(to, false); o.transform.localPosition = Vector3.zero; o.transform.localRotation = Quaternion.identity; o.SetActive(true); return o; }
        private static Vector3 Post(Car car, int stop) => GorgeReach.V(car.Stops[stop]) + Quaternion.Euler(0f, GorgeRides.Outward(car, stop) * Mathf.Rad2Deg, 0f) * new Vector3(.7f, 0f, .5f);

        // Side 0 is the oar of whoever rows alone in the right hand, on the left of the hull. Nobody holds it: it lies along the side.
        private static void Oars(GorgeGame game, RideState ride, Hull h, float step)
        {
            for (var i = 0; i < 2; i++)
            {
                if (h.Oars[i] == null) continue; var side = i == 0 ? -1f : 1f; var (b, left) = Rower(game, ride.id, i); var held = b != null; var shut = held && (left ? b.left : !b.loosed); var pull = held ? left ? b.ly : b.hy : .2f;
                h.Out[i] = Mathf.MoveTowards(h.Out[i], held ? 1f : 0f, step * 2.2f); h.Dip[i] = Mathf.MoveTowards(h.Dip[i], shut ? 1f : 0f, step * 9f); h.Pull[i] = Mathf.Lerp(h.Pull[i], pull, 1f - Mathf.Exp(-25f * step));
                var hand = Vector3.Lerp(new Vector3(side * .50f, .50f, -1.15f), Hold(h, i, side), Mathf.SmoothStep(0f, 1f, h.Out[i])); h.Oars[i].localPosition = hand; var pin = new Vector3(side * Pin, PinY, PinZ); h.Oars[i].localRotation = Quaternion.LookRotation(pin - hand, Vector3.up);
            }
        }
        private static Vector3 Hold(Hull h, int i, float side) => new Vector3(side * .16f, Mathf.Lerp(.42f, .68f, h.Dip[i]), PinZ - h.Pull[i] * Swing);

        private static (Body body, bool left) Rower(GorgeGame game, string boat, int oar)
        {
            Body both = null; foreach (var p in game.State.players) { if (!p.here || p.body.mode != Mode.Grip || game.Place.Grip(p.body.on) is not { } g || g.Kind != Grip.Oar || g.On != boat) continue; if (g.Twin == null == (oar == 1)) return (p.body, false); if (g.Twin != null) both = p.body; } return (oar == 1 ? both : null, true);
        }

        /// <summary>Where a hand is in the world, or null when it holds nothing of a boat.</summary>
        public Vector3? Hand(GorgeGame game, Body b, bool left)
        {
            if (game.Place.Grip(b.on) is not { } g) return null; if (g.Kind == Grip.Line) return Pulls(game, b, left); if (g.Kind != Grip.Oar || !_hulls.TryGetValue(g.On, out var h)) return null;
            var alone = game.HandsOn(g.On + ".oarL") == 0; var i = g.Twin == null || left && alone ? 1 : 0; if (h.Oars[i] == null) return null; return h.Oars[i].TransformPoint(new Vector3(0f, 0f, left && !(alone && g.Twin != null) ? .24f : .05f));
        }

        // Hand over hand: far and high when it takes the rope, low and close when it has pulled.
        private Vector3 Pulls(GorgeGame game, Body b, bool left) => Seat(game, b) + Quaternion.Euler(0f, game.GripYaw(game.Place.Grip(b.on)), 0f) * new Vector3((left ? -.06f : .06f) + .04f * (left ? b.lx : b.hx), (Sits(game, b) ? .72f : 1.02f) + .2f * (left ? b.ly : b.hy), .44f + .17f * (left ? b.ly : b.hy));

        public static bool Sits(GorgeGame game, Body b) => game.Aboard(b) != null;

        /// <summary>The place in the drawn hull of somebody who is aboard; on land, where the feet are.</summary>
        public Vector3 Seat(GorgeGame game, Body b)
        {
            var at = GorgeReach.V(b.At); if (game.Aboard(b) is not { } ride || _look.Part(_look.Of("car/", ride.id)) is not { } car) return at; var in_ = Quaternion.Euler(0f, -ride.Looks() * Mathf.Rad2Deg, 0f) * (at - GorgeReach.V(ride.Shown())); return car.transform.TransformPoint(in_);
        }

        // One line at a time: to whoever hauls on land, from whoever pulls on board to the post, or the short one of a boat that is tied.
        private void Line(GorgeGame game, RideState ride, Hull h, float step)
        {
            if (h.Line.Count < Parts) return; var bow = h.Car.transform.TransformPoint(new Vector3(0f, .42f, 1.5f)); Vector3 from = bow, to = bow; var on = false; var tight = false; var car = game.Place.Car(ride.id);
            if (ride.dock >= 0) { to = Post(car, ride.dock) + Vector3.up * .55f; on = true; }
            foreach (var p in game.State.players)
            {
                if (!p.here || p.body.mode != Mode.Grip || game.Place.Grip(p.body.on) is not { } g || g.Kind != Grip.Line) continue; var b = p.body; var left = b.loosed && b.left; var hand = Pulls(game, b, left); if (g.On == ride.id && game.InReach(ride) is var stop && stop >= 0) { from = hand; to = Post(car, stop) + Vector3.up * .55f; }
                else if (g.On == null && g.Id == GorgeRides.Rope(ride.id, 0) || g.Id == GorgeRides.Rope(ride.id, 1)) { from = bow; to = hand; } else continue; on = true; tight = !b.loosed || b.left; break;
            }
            h.Slack = Mathf.Lerp(h.Slack, tight ? 0f : 1f, 1f - Mathf.Exp(-7f * step)); var long_ = (to - from).magnitude; var sag = Mathf.Min(1.1f, long_ * .5f) * (.12f + .5f * h.Slack);
            for (var i = 0; i < Parts; i++)
            {
                var o = h.Line[i]; if (o.gameObject.activeSelf != on) o.gameObject.SetActive(on); if (!on) continue; Vector3 a = At(i / (float)Parts), c = At((i + 1f) / Parts); var way = c - a; o.position = a; if (way.sqrMagnitude > 1e-6f) o.rotation = Quaternion.LookRotation(way); o.localScale = new Vector3(1f, 1f, way.magnitude);
            }
            Vector3 At(float t) => Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4f * t * (1f - t));
        }
    }
}
