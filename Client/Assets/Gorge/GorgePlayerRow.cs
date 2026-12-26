using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StorybookFarm.Gorge
{
    /// <summary>-gorgeRow: crosses the fog with a real mouse and keyboard: boards, unties, rows, throws the line, pulls, steps ashore, and hauls the boat back from land.</summary>
    public sealed partial class GorgePlayer
    {
        private RideState Boat => Game.RideOf("boat1");

        private IEnumerator Row()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); InputSystem.AddDevice<Keyboard>().MakeCurrent(); InputSystem.AddDevice<Mouse>().MakeCurrent();
            State.Flag("on.moon"); State.clock = 480f; var car = Game.Place.Car("boat1"); Me.body.At = car.Stops[0]; Me.body.yaw = _client.Yaw = GorgeRides.Outward(car, 0) * Mathf.Rad2Deg; _client.Pitch = 14f; yield return new WaitForSecondsRealtime(3f); yield return Offered("board", "jetty"); Check(Me.body.mode == Mode.Ride, "E boards");
            yield return new WaitForSecondsRealtime(.7f); yield return Offered("castOff", "aboard"); Check(Boat.dock < 0, "E unties it"); yield return Offered("grip", "untied"); Check(Me.body.on == "boat1.oarR", "E takes the oars, " + Me.body.on); yield return new WaitForSecondsRealtime(1f);
            var began = Time.unscaledTime; var shot = 0; var turned = false; var goal = GorgeRides.Dock(car, 1); var phase = 0f; var from = Boat.boat.at;
            while (Time.unscaledTime - began < 90f && _client.Offer?.Verb != "moor")
            {
                var way = GorgeRides.Course(Game.Place, Boat.boat.at, goal) - Boat.boat.at; var off = Mathf.DeltaAngle((Boat.boat.yaw + Boat.boat.turn * .8f) * Mathf.Rad2Deg, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg); phase += Time.unscaledDeltaTime; var down = phase % 1.1f < .6f; Drag(down && off > -14f, down && off < 14f, down ? -330f : 400f); yield return null; if (Mathf.Abs(off) > 14f) turned = true;
                if (shot < 3 && Time.unscaledTime - began > 1.35f + shot * 2.6f) { shot++; yield return Picture("rowing"); }
            }
            Drag(false, false, 0f); Check(P3.Flat(Boat.boat.at, from) > 6f, $"the mouse rows, {P3.Flat(Boat.boat.at, from):0.0} m in {Time.unscaledTime - began:0} s, turned {turned}"); Check(Vector3.Distance(_client.Look.Part("car/boat1").transform.position, GorgeReach.V(Boat.boat.at)) < .5f, "the hull is drawn where it is");
            yield return Press(.08f, Key.V); yield return new WaitForSecondsRealtime(.8f); yield return Picture("eyes-of-the-rower"); yield return Press(.08f, Key.V); yield return Offered("moor", "line"); Check(Me.body.on == "boat1.line", "E throws the line, " + Me.body.on);
            began = Time.unscaledTime; shot = 0; while (Time.unscaledTime - began < 40f && Boat.dock < 0) { var down = (Time.unscaledTime - began) % 1.1f < .6f; Drag(down, false, down ? -330f : 400f); yield return null; if (shot < 1 && Time.unscaledTime - began > .9f) { shot++; yield return Picture("pulling-in"); } }
            Drag(false, false, 0f); Check(Boat.dock == 1, $"the line brings it in after {Time.unscaledTime - began:0} s"); yield return new WaitForSecondsRealtime(.6f); yield return Offered("leave", "tied"); Check(Me.body.mode == Mode.Walk && (Me.body.At - car.Stops[1]).Length < .6f, "E steps ashore");

            // Somebody took the boat to the other side: the rope of this jetty brings it back.
            Me.body.At = car.Stops[0]; _client.Yaw = GorgeRides.Outward(car, 0) * Mathf.Rad2Deg; yield return new WaitForSecondsRealtime(1.5f); yield return Offered("grip", "far-boat"); Check(Me.body.on == "boat1.rope0", "E takes the long rope, " + Me.body.on); began = Time.unscaledTime; shot = 0;
            while (Time.unscaledTime - began < 90f && Boat.dock != 0) { var down = (Time.unscaledTime - began) % 1.1f < .6f; var rest = Me.body.breath < 14f; Drag(down && !rest, !down && !rest, down ? -330f : 330f); yield return null; if (shot < 2 && Time.unscaledTime - began > 1.4f + shot * 9f) { shot++; yield return Picture("hauling"); } if (Me.body.mode != Mode.Grip) break; }
            Drag(false, false, 0f); Check(Boat.dock == 0, $"hauled across in {Time.unscaledTime - began:0} s, breath {Me.body.breath:0}"); yield return new WaitForSecondsRealtime(1f); yield return Picture("hauled");
        }

        private static void Drag(bool left, bool right, float pace) { var m = new MouseState { delta = new Vector2(0f, pace * Time.unscaledDeltaTime) }; if (left) m = m.WithButton(MouseButton.Left); if (right) m = m.WithButton(MouseButton.Right); InputSystem.QueueStateEvent(Mouse.current, m); }
        private IEnumerator Offered(string verb, string shot) { yield return Picture(shot); Check(_client.Offer?.Verb == verb && _client.Offer.Ok, $"{shot} offers {_client.Offer?.Verb ?? "nothing"} {_client.Offer?.Why}: {_client.Hud.HintText}"); yield return Press(.08f, Key.E); }
    }
}
