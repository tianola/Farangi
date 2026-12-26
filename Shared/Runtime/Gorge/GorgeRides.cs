using System;

namespace StorybookFarm.Gorge
{
    [Serializable]
    public sealed class RideState
    {
        public string id;
        public bool manual;
        public int dock; // -1 while under way
        public GorgeBoat boat = new GorgeBoat();

        public RideState Copy() => new RideState { id = id, manual = manual, dock = dock, boat = boat.Copy() };
    }

    public static class GorgeRides
    {
        public static bool Surface(Car car) => car != null && car.Look == "boat" && car.Stops.Length == 2 &&
            (car.Id == "boat1" || car.Id == "boat2" || car.Id == "boat4");

        public static P3 Dock(Car car, int stop)
        {
            var a = car.Stops[stop];
            var b = car.Stops[1 - stop];
            return P3.Between(a, b, 1.5f / P3.Flat(a, b));
        }

        internal static int Nearest(Car car, P3 at) => P3.Flat(at, car.Stops[0]) <= P3.Flat(at, car.Stops[1]) ? 0 : 1;

        internal static void Tie(RideState ride, Car car, int stop)
        {
            ride.dock = stop;
            ride.boat.at = Dock(car, stop);
            var toward = car.Stops[1 - stop] - car.Stops[stop];
            ride.boat.yaw = MathF.Atan2(toward.x, toward.z);
            ride.boat.velocity = default;
            ride.boat.turn = 0f;
        }
    }

    public sealed partial class GorgeGame
    {
        public RideState RideOf(string id)
        {
            foreach (var ride in State.rides) if (ride.id == id) return ride;
            return null;
        }

        private RideState ManualRide(Body b)
        {
            var id = b.mode == Mode.Ride ? b.on : b.mode == Mode.Grip ? Place.Grip(b.on)?.On : null;
            return id != null && RideOf(id) is { manual: true } ride ? ride : null;
        }

        private void MendRides()
        {
            State.rides.RemoveAll(r => r?.boat == null || !GorgeRides.Surface(Place.Car(r.id)));
            foreach (var c in State.cars)
            {
                var car = Place.Car(c.id);
                if (!GorgeRides.Surface(car)) continue;
                var ride = RideOf(c.id);
                if (ride == null)
                {
                    ride = new RideState { id = c.id };
                    State.rides.Add(ride);
                }
                if (ride.manual) continue;
                var stop = c.at <= .5f ? 0 : 1;
                GorgeRides.Tie(ride, car, stop);
                if (c.at != c.to)
                {
                    ride.dock = -1;
                    ride.boat.at = CarAt(c);
                }
                if (State.version >= 2) continue;
                foreach (var player in State.players)
                {
                    var b = player.body;
                    if (b.mode != Mode.Ride || b.on != c.id) continue;
                    b.At = car.Stops[stop];
                    Free(b);
                }
            }
            if (State.version < 2) State.version = 2;
        }

        public bool BoardBoat(PlayerState p, Car car, int stop)
        {
            if (!GorgeRides.Surface(car) || stop < 0 || stop > 1 || !Open(car.Id) ||
                !p.here || p.body.mode != Mode.Walk || !Near(p, car.Stops[stop])) return false;
            var ride = RideOf(car.Id);
            var c = State.cars.Find(x => x.id == car.Id);
            if (ride == null || c == null || c.at != stop || c.to != stop || ride.manual && ride.dock != stop) return false;
            if (!ride.manual)
            {
                GorgeRides.Tie(ride, car, stop);
                ride.manual = true;
                ride.boat.people = 0;
            }
            if (ride.boat.people >= Most) return false;
            Free(p.body);
            p.body.mode = Mode.Ride;
            p.body.on = car.Id;
            p.body.At = ride.boat.at;
            p.holding = null;
            ride.boat.people++;
            return true;
        }

        public void DriveBoat(RideState ride, bool guess = false)
        {
            if (!ride.manual || ride.boat.people == 0) return;
            var car = Place.Car(ride.id);
            var hull = ride.boat;
            float? left = null, right = null;
            foreach (var player in State.players)
            {
                var b = player.body;
                if (!player.here || b.mode != Mode.Grip || ManualRide(b) != ride) continue;
                left = Blade(b.left, b.lreach, b.ly);
                right = Blade(!b.loosed, b.reach, b.hy);
            }

            if (ride.dock >= 0)
            {
                if (MathF.Abs(left ?? 0f) + MathF.Abs(right ?? 0f) < .01f) return;
                ride.dock = -1;
            }

            var before = hull.at;
            hull.Step(Tick, left, right, GorgeWater.Current(hull.at, State.clock, State.day));
            for (int stop = 0; stop < 2; stop++)
            {
                var dock = GorgeRides.Dock(car, stop);
                if (P3.Flat(before, dock) <= 1.2f || P3.Flat(hull.at, dock) > 1.2f) continue;
                DockBoat(ride, car, stop);
                if (!guess) Tell("carStop", null, hull.at, ride.id);
                break;
            }
            if (ride.dock < 0) KeepAfloat(hull);
            foreach (var player in State.players)
            {
                var body = player.body;
                if (ManualRide(body) != ride) continue;
                body.At = hull.at;
                if (body.mode == Mode.Grip) body.yaw = GripYaw(Place.Grip(body.on));
                else if (!guess && player.here) GorgeToll.Step(body, Place.LayerAt(body.At), 0f, false, Tick);
            }
        }

        private static float? Blade(bool closed, float before, float now)
        {
            if (!closed || MathF.Abs(before - now) > 1f) return null;
            return (before - now) * (2f * Grip.Stroke / 1.6f) / Tick;
        }

        private void KeepAfloat(GorgeBoat hull)
        {
            hull.at.x = Math.Clamp(hull.at.x, -35f, 35f);
            hull.at.z = Math.Clamp(hull.at.z, 1f, 44f);
            foreach (var deck in Place.Decks)
            {
                if (deck.Look != "jetty") continue;
                var (x, z) = deck.Local(hull.at.x, hull.at.z);
                var dx = deck.HalfX + .35f - MathF.Abs(x);
                var dz = deck.HalfZ + .35f - MathF.Abs(z);
                if (dx <= 0f || dz <= 0f) continue;
                if (dx < dz) x += x < 0 ? -dx : dx;
                else z += z < 0 ? -dz : dz;
                hull.at = deck.World(x, z);
                hull.velocity = default;
            }
        }

        private void LeaveBoat(PlayerState p, RideState ride)
        {
            var car = Place.Car(ride.id);
            var stop = ride.dock >= 0 ? ride.dock : GorgeRides.Nearest(car, ride.boat.at);
            p.body.At = car.Stops[stop];
            Free(p.body);
            ride.boat.people = Math.Max(0, ride.boat.people - 1);
            if (ride.boat.people == 0) DockBoat(ride, car, stop);
        }

        private void DockBoat(RideState ride, Car car, int stop)
        {
            GorgeRides.Tie(ride, car, stop);
            var c = State.cars.Find(x => x.id == car.Id);
            c.at = c.to = stop;
        }
    }
}
