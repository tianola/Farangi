using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>The water of the tall lifts: a tub under the cabin, another under the weight, the stream that falls into the upper one, and a red float on a rod that tells how full it is. A float stands at each lever as well, because the other tub may hang seventy metres away.</summary>
    public sealed class GorgeTankView
    {
        private const float Near = 60f, Deep = .46f, Rise = .8f, Out = .98f; // how deep the water stands in a full tub, how far a float climbs, and how far beside the middle the cabin's tub hangs
        private sealed class Tub { public GameObject Wood, Water; public float Level; }
        private sealed class Lift { public Car Car; public Vector3 Side; public Tub Own, Far; public GameObject Stream; public readonly List<(GameObject rod, GameObject ball, Vector3 at)> Floats = new List<(GameObject, GameObject, Vector3)>(); }
        private readonly GorgeLook _look; private readonly List<Lift> _lifts = new List<Lift>(); private GorgeGame _of; private bool _built;
        public GorgeTankView(GorgeLook look) { _look = look; }

        private void Build(GorgeGame game)
        {
            _built = true;
            foreach (var car in game.Place.Cars)
            {
                if (game.Place.Grip(GorgeTank.Own(car.Id)) == null) continue; var side = GorgeWeightView.Beside(car); side.y = 0f; var l = new Lift { Car = car, Side = side.normalized, Own = new Tub(), Far = new Tub() };
                foreach (var t in new[] { l.Own, l.Far }) { t.Wood = _look.Copy("lift/tub"); t.Water = _look.Copy("lift/water"); } l.Stream = _look.Copy("lift/stream"); if (l.Stream != null) l.Stream.SetActive(false);
                l.Floats.Add((_look.Copy("lift/rod"), _look.Copy("lift/float"), Vector3.zero)); for (var i = 0; i < 2; i++) { var valve = game.Place.Grip(GorgeTank.Valve(car.Id, i)); var turn = Quaternion.Euler(0f, valve.Yaw, 0f); l.Floats.Add((_look.Copy("lift/rod"), _look.Copy("lift/float"), GorgeReach.V(valve.At) + turn * new Vector3(.62f, 0f, .5f))); }
                _lifts.Add(l);
            }
        }

        private static void Place(GameObject o, Vector3 at, Quaternion turn, bool on) { if (o == null) return; if (o.activeSelf != on) o.SetActive(on); if (on) o.transform.SetPositionAndRotation(at, turn); }

        public void Show(GorgeGame game, Vector3 eye)
        {
            if (_of != game) { Clear(); _of = game; } if (!_built && _look.HasForm("lift/tub")) Build(game);
            foreach (var l in _lifts)
            {
                var car = l.Car; var at = 0f; foreach (var c in game.State.cars) if (c.id == car.Id) at = c.at; Vector3 top = GorgeReach.V(car.Stops[0]), low = GorgeReach.V(car.Stops[1]); var turn = Quaternion.LookRotation(Vector3.Cross(l.Side, Vector3.up)); var ease = 1f - Mathf.Exp(-8f * Time.deltaTime);
                var own = Vector3.Lerp(top, low, at) - l.Side * Out + Vector3.down * .14f; var far = Vector3.Lerp(top, low, 1f - at) + GorgeWeightView.Beside(car) + Vector3.down * 1.42f;
                void Fill(Tub t, Vector3 where, string tank) { t.Level = Mathf.Lerp(t.Level, game.GripOf(tank).at / GorgeTank.Full, ease); var near = (where - eye).sqrMagnitude < Near * Near; Place(t.Wood, where, turn, near); Place(t.Water, where + Vector3.down * (.56f - Deep * t.Level), turn, near && t.Level > .01f); }
                Fill(l.Own, own, GorgeTank.Own(car.Id)); Fill(l.Far, far, GorgeTank.Far(car.Id)); var above = at < .5f; var upper = above ? l.Own : l.Far; var mouth = above ? own : far;
                for (var i = 0; i < l.Floats.Count; i++) { var (rod, ball, stands) = l.Floats[i]; var where = i == 0 ? own + Vector3.up * .1f : stands; var near = (where - eye).sqrMagnitude < 30f * 30f; Place(rod, where, turn, near); Place(ball, where + Vector3.up * (.35f + Rise * (i == 0 ? l.Own.Level : upper.Level)), turn, near); }
                var open = Mathf.Max(game.Turned(GorgeTank.Valve(car.Id, 0)), game.Turned(GorgeTank.Valve(car.Id, 1))); var pours = open > .08f && (at < .001f || at > .999f) && (mouth - eye).sqrMagnitude < Near * Near; const float fall = 1.5f; var surface = mouth + Vector3.down * (.56f - Deep * upper.Level);
                Place(l.Stream, surface, Quaternion.Euler(0f, Time.time * 260f, 0f), pours); if (pours && l.Stream != null) { var wide = .5f + .7f * open; l.Stream.transform.localScale = new Vector3(wide * (1f + .08f * Mathf.Sin(Time.time * 31f)), fall + .56f - Deep * upper.Level, wide); }
            }
        }

        public void Clear() { foreach (var l in _lifts) { foreach (var t in new[] { l.Own, l.Far }) { if (t.Wood != null) Object.Destroy(t.Wood); if (t.Water != null) Object.Destroy(t.Water); } if (l.Stream != null) Object.Destroy(l.Stream); foreach (var f in l.Floats) { if (f.rod != null) Object.Destroy(f.rod); if (f.ball != null) Object.Destroy(f.ball); } } _lifts.Clear(); _built = false; }
    }
}
