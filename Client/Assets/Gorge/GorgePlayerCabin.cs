using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StorybookFarm.Gorge
{
    /// <summary>-gorgeCabin: the cable car of the farm down on its brake and up with the crank, with the keys and with the mouse, thrown when nobody brakes, and fetched with the winch.</summary>
    public sealed partial class GorgePlayer
    {
        private IEnumerator Cabins()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); InputSystem.AddDevice<Keyboard>().MakeCurrent(); InputSystem.AddDevice<Mouse>().MakeCurrent(); State.clock = 480f; State.finds.Clear();
            var car = Game.Place.Car("car1"); var line = Game.GripOf(car.Grip); var b = Me.body; var crank = GorgeCabin.Crank(car.Id); float At() => Game.Turned(car.Grip);

            // Down and up with the keys.
            yield return Enter(car, 0); Check((_client.Hud.HintText ?? "").Contains("φρένο"), "says how: " + _client.Hud.HintText); yield return Picture("cabin-top"); yield return new WaitForSecondsRealtime(1f); Check(At() <= 0f, "the brake holds a cabin with somebody in it");
            var began = Time.unscaledTime; Keys(Key.S); yield return new WaitForSecondsRealtime(3f); yield return Picture("brake-lifted"); Keys(); yield return new WaitForSecondsRealtime(1.2f); var stood = line.at; yield return new WaitForSecondsRealtime(.6f); Check(line.at == stood && At() > 0f && At() < 1f, "without a hand it stops on its way"); yield return Picture("brake-holds");
            Keys(Key.S); while (Time.unscaledTime - began < 40f && At() < 1f) yield return null; Keys(); Check(At() >= 1f, $"S lets it down in {Time.unscaledTime - began:0} s"); Check(b.dazed <= 0f, "a calm hand throws nobody"); yield return Picture("cabin-bottom"); b.breath = 100f;
            began = Time.unscaledTime; Keys(Key.W); yield return new WaitForSecondsRealtime(4f); yield return Picture("crank"); yield return new WaitForSecondsRealtime(.4f); yield return Picture("crank-turned"); while (Time.unscaledTime - began < 50f && At() > 0f) yield return null; Keys(); Check(At() <= 0f, $"W cranks it up in {Time.unscaledTime - began:0} s, breath {b.breath:0}");
            var low = State.Has(GorgeCabin.Low(car.Id)); yield return Press(.08f, Key.F); yield return new WaitForSecondsRealtime(.2f); Check(State.Has(GorgeCabin.Low(car.Id)) != low, "F changes the gear"); yield return Press(.08f, Key.F);

            // With the mouse: the left button lifts the brake, and closing nothing shuts it.
            yield return new WaitForSecondsRealtime(.3f); began = Time.unscaledTime; yield return Hold_(true, false, -900f, 1.6f); Check(line.speed > .4f, $"the left hand lifts the brake, {line.speed:0.0} m/s"); yield return Picture("brake-mouse"); Mouse_(false, false, 0f); yield return new WaitForSecondsRealtime(1.2f); Check(line.speed == 0f, "and lets it shut");

            // Nobody brakes.
            yield return Enter(car, 0); Keys(Key.S, Key.LeftShift); began = Time.unscaledTime; while (Time.unscaledTime - began < 20f && At() < 1f) yield return null; Keys(); Check(b.dazed > 0f || b.breath < 90f, $"runs down in {Time.unscaledTime - began:0.0} s and throws one to their knees, breath {b.breath:0}"); yield return Picture("cabin-thrown");

            // The winch brings it back up.
            if (b.mode == Mode.Grip) Act_("letGo", null); yield return new WaitForSecondsRealtime(.3f); yield return Put(car.Stops[0], 200f); yield return Offered("grip", "winch"); yield return new WaitForSecondsRealtime(.4f); Check(b.mode == Mode.Grip && b.on == GorgeCabin.Winch(car.Id, 0), "holds the winch, " + b.on); began = Time.unscaledTime; Keys(Key.W); yield return new WaitForSecondsRealtime(2f); yield return Picture("winch-turns"); while (Time.unscaledTime - began < 50f && At() > 0f) yield return null; Keys(); Check(At() <= 0f, $"the winch brings it in {Time.unscaledTime - began:0} s"); yield return Picture("cabin-came"); Act_("letGo", null);

            // The level one over the town.
            var town = Game.Place.Car("car2"); yield return Enter(town, 0); began = Time.unscaledTime; Keys(Key.W); yield return new WaitForSecondsRealtime(6f); yield return Picture("over-the-town"); while (Time.unscaledTime - began < 60f && Game.Turned(town.Grip) < 1f) yield return null; Keys(); Check(Game.Turned(town.Grip) >= 1f, $"W cranks the other one across in {Time.unscaledTime - began:0} s"); yield return Picture("across");
            foreach (var id in new[] { "car3", "car4" }) yield return Water(id);

            // The moon and the lift of the hall have the same crank.
            foreach (var id in new[] { "moon", "car5" })
            {
                State.Flag("on." + id); var other = Game.Place.Car(id); yield return Enter(other, 0); yield return Picture(id + "-top"); began = Time.unscaledTime; Keys(Key.S); yield return new WaitForSecondsRealtime(5f); yield return Picture(id + "-way"); while (Time.unscaledTime - began < 90f && Game.Turned(other.Grip) < 1f) yield return null; Keys(); Check(Game.Turned(other.Grip) >= 1f, $"S lets {id} down in {Time.unscaledTime - began:0} s"); yield return Picture(id + "-below");
            }

            // The hoist: the weight goes up by hand, then the basket.
            if (b.mode == Mode.Grip) { Act_("letGo", null); yield return new WaitForSecondsRealtime(.3f); } if (b.mode == Mode.Ride) Act_("stepOff", null); var hoist = State.hoists.First(h => h.id == "hoist1"); var rope = Game.Place.Grip(GorgeHoist.Rope(hoist.id)); hoist.left = 0f; hoist.load.Clear(); GorgeItems.Add(hoist.load, "pulley"); b.breath = 100f; yield return Put(Game.Place.Spot(hoist.id).At, 0f); Act_("send", hoist.id); yield return new WaitForSecondsRealtime(.3f); Check(hoist.left == 0f, "no basket goes before the weight is up");
            yield return Put(rope.At, 0f); yield return Offered("grip", "hoist-rope"); yield return new WaitForSecondsRealtime(.4f); began = Time.unscaledTime; Keys(Key.W); yield return new WaitForSecondsRealtime(2f); yield return Picture("hoist-pulled"); while (Time.unscaledTime - began < 25f && Game.Turned(rope.Id) < .7f) yield return null; Keys(); Check(Game.Turned(rope.Id) >= .7f, $"W pulls the weight up in {Time.unscaledTime - began:0} s: {_client.Hud.HintText}"); yield return Picture("hoist-high"); Act_("letGo", null);
            yield return new WaitForSecondsRealtime(.3f); yield return Put(Game.Place.Spot(hoist.id).At, 0f); Act_("send", hoist.id); yield return new WaitForSecondsRealtime(6f); Check(hoist.left > 0f && Game.Turned(rope.Id) < .7f, "the basket travels and the weight sinks"); yield return Picture("hoist-travels");
        }

        // The tall lifts: water in at the lever, down on the brake, water again from below, and up.
        private IEnumerator Water(string id)
        {
            State.Flag("on." + id); var car = Game.Place.Car(id); var b = Me.body; float At() => Game.Turned(car.Grip); if (b.mode == Mode.Grip) { Act_("letGo", null); yield return new WaitForSecondsRealtime(.3f); } if (b.mode == Mode.Ride) Act_("stepOff", null); var line = Game.GripOf(car.Grip); line.at = 0f; line.speed = 0f;
            for (var stop = 0; stop < 2; stop++)
            {
                var valve = Game.Place.Grip(GorgeTank.Valve(id, stop)); var tank = Game.GripOf(stop == 0 ? GorgeTank.Own(id) : GorgeTank.Far(id)); yield return Put(valve.At, valve.Yaw); _client.Yaw = valve.Yaw + 25f; _client.Pitch = 6f; yield return new WaitForSecondsRealtime(1.5f); yield return Picture(id + "-lever-" + stop); yield return Offered("grip", "water"); yield return new WaitForSecondsRealtime(.4f); Check(b.mode == Mode.Grip && b.on == valve.Id, "holds the lever of the water, " + b.on);
                var want = tank.at + GorgeTank.Wants(Game, id, stop == 0 ? 1 : -1, GorgeCabin.Person); var began = Time.unscaledTime; Keys(Key.S); yield return new WaitForSecondsRealtime(1f); yield return Picture(id + "-pours-" + stop); while (Time.unscaledTime - began < 15f && tank.at < want) yield return null; Keys(); Check(tank.at >= want - .02f, $"S lets in {tank.at:0.0} of water in {Time.unscaledTime - began:0.0} s: {_client.Hud.HintText}"); yield return Picture(id + "-poured-" + stop); Act_("letGo", null); yield return new WaitForSecondsRealtime(.3f);
                yield return Put(car.Stops[stop], 0f); Act_("ride", id); yield return new WaitForSecondsRealtime(.2f); Act_("grip", GorgeCabin.Crank(id)); yield return new WaitForSecondsRealtime(.6f); Check(b.mode == Mode.Grip, "takes the brake of " + id + ", " + b.mode); b.breath = 100f; yield return Picture(id + "-aboard-" + stop);
                began = Time.unscaledTime; var shots = 0; Keys(stop == 0 ? Key.S : Key.W); while (Time.unscaledTime - began < 90f && At() != 1f - stop) { if (shots < 3 && Time.unscaledTime - began > 4f + shots * 12f) { shots++; yield return Picture(id + "-way-" + stop); } yield return null; } Keys(); Check(At() == 1f - stop, $"{(stop == 0 ? "S lets it down" : "W lets it up")} in {Time.unscaledTime - began:0} s, breath {b.breath:0}"); Check(b.dazed <= 0f, "a calm hand throws nobody"); yield return new WaitForSecondsRealtime(.5f); yield return Picture(id + "-there-" + stop); if (b.mode == Mode.Grip) { Act_("letGo", null); yield return new WaitForSecondsRealtime(.3f); } if (b.mode == Mode.Ride) Act_("stepOff", null);
            }
        }

        private IEnumerator Enter(Car car, int stop)
        {
            if (Me.body.mode == Mode.Grip) { Act_("letGo", null); yield return new WaitForSecondsRealtime(.3f); } if (Me.body.mode == Mode.Ride) Act_("stepOff", null); var s = Game.GripOf(car.Grip); s.speed = 0f; s.at = stop * Game.Place.Grip(car.Grip).High; yield return Put(car.Stops[stop], 0f); Act_("ride", car.Id); yield return new WaitForSecondsRealtime(.2f); Act_("grip", GorgeCabin.Crank(car.Id)); yield return new WaitForSecondsRealtime(.6f); Check(Me.body.mode == Mode.Grip, "takes the crank of " + car.Id + ", " + Me.body.mode); Me.body.breath = 100f;
        }
    }
}
