using System;

namespace StorybookFarm.Gorge
{
    [Serializable]
    public sealed class RideState
    {
        public string id;
        public int dock, left = -1; // the jetty it is tied to, -1 on the water. left: the jetty it was untied from, until it is well away
        public bool inL, inR;       // whether each blade is in the water
        public bool came;           // it has just arrived, and nobody has boarded since
        public float hardL, hardR;  // the roughest moment of this stroke
        public GorgeBoat boat = new GorgeBoat();
        internal P3 slip; internal float swung; // on a guest's screen: how far the last correction still has to fade

        /// <summary>Where the hull is drawn, and which way it looks.</summary>
        public P3 Shown() => boat.at + slip;
        public float Looks() => boat.yaw + swung;
        public RideState Copy() { var r = (RideState)MemberwiseClone(); r.boat = boat.Copy(); return r; }
    }

    /// <summary>
    /// The boats of the sea. Nothing drives them but hands: oars on board, a long rope at every jetty, and the line that is thrown to land.
    /// The boat that sinks is not one of them.
    /// </summary>
    public static class GorgeRides
    {
        public const float Throw = 3.2f, Away = 4.5f, Tied = .5f, Step = 1f; // metres: how far the line is thrown, when a jetty is left behind, when a boat lies at it, and the longest step ashore
        public const float Quiet = .15f;                                  // below this nobody hears an oar
        private const float LineGrip = 400f, OneHand = 180f;             // what a rope pulls for each metre a second it is faster than the boat, and the most of one hand, in newtons

        public static bool Surface(Car car) => car != null && car.Look == "boat" && car.Stops.Length == 2 && car.Stops[0].y == car.Stops[1].y;

        /// <summary>What every such boat needs for its hands. A level calls it once for each boat.</summary>
        public static void Fit(GorgePlace place, string boat)
        {
            var car = place.Car(boat);
            place.Work(new Grip { Id = boat + ".oarR", Twin = boat + ".oarL", Kind = Grip.Oar, On = boat, Hands = 1 });
            place.Work(new Grip { Id = boat + ".oarL", Kind = Grip.Oar, On = boat, Hands = 1 });
            place.Work(new Grip { Id = boat + ".line", Kind = Grip.Line, On = boat, Hands = 2 });
            for (var i = 0; i < 2; i++) place.Work(new Grip { Id = Rope(boat, i), Kind = Grip.Line, At = car.Stops[i], Yaw = Outward(car, i) * 180f / MathF.PI, Hands = 2 });
        }
        public static string Rope(string boat, int stop) => boat + ".rope" + stop;
        /// <summary>The boat that a rope on land belongs to, and the jetty it hangs from.</summary>
        internal static (string boat, int stop) Hauls(Grip g)
        {
            if (g == null || g.Kind != Grip.Line || g.On != null) return (null, -1); var n = g.Id.Length - 6; return (g.Id.Substring(0, n), g.Id[g.Id.Length - 1] - '0');
        }

        /// <summary>Where the middle of the hull lies when it is tied.</summary>
        public static P3 Dock(Car car, int stop) { var a = car.Stops[stop]; var b = car.Stops[1 - stop]; return P3.Between(a, b, 1.5f / P3.Flat(a, b)); }
        public static float Outward(Car car, int stop) { var way = car.Stops[1 - stop] - car.Stops[stop]; return MathF.Atan2(way.x, way.z); }
        internal static int Nearest(Car car, P3 at) => P3.Flat(at, car.Stops[0]) <= P3.Flat(at, car.Stops[1]) ? 0 : 1;
        internal static float Wrap(float a) => a - 2f * MathF.PI * MathF.Round(a / (2f * MathF.PI));

        /// <summary>The metres a second that a hand draws in, or a blade sweeps back. Null while the hand is open or reaches back at once, as a hand that only holds a button does.</summary>
        internal static float? Sweep(bool closed, bool was, float before, float now, float metres)
        {
            var way = before - now; if (!closed || MathF.Abs(way) > 1f) return null;
            return !was && MathF.Abs(way) > .3f ? 0f : way * metres / 1.6f / GorgeGame.Tick; // a thumb that lands far from where it left has not pulled yet
        }

        /// <summary>How hard a rope pulls a boat that already comes with this speed.</summary>
        internal static float Tension(float rope, float comes, int hands) => Math.Clamp((rope - comes) * LineGrip, 0f, OneHand * hands);

        /// <summary>The next point to steer for so that no jetty lies between.</summary>
        public static P3 Course(GorgePlace place, P3 from, P3 to)
        {
            Deck worst = null; var near = float.MaxValue;
            foreach (var deck in place.Decks) if (deck.Look == "jetty" && Cuts(deck, from, to, .35f) && P3.Flat(from, new P3(deck.X, 0f, deck.Z)) < near) { worst = deck; near = P3.Flat(from, new P3(deck.X, 0f, deck.Z)); }
            if (worst == null) return to; var best = to; var least = float.MaxValue;
            for (var i = 0; i < 4; i++)
            {
                var corner = worst.World((i < 2 ? 1f : -1f) * (worst.HalfX + 1.1f), (i % 2 == 0 ? 1f : -1f) * (worst.HalfZ + 1.1f)); corner.y = from.y; if (Cuts(worst, from, corner, .35f) || corner.z < 1f || corner.z > 44f) continue;
                var far = P3.Flat(from, corner) + P3.Flat(corner, to) + (Cuts(worst, corner, to, .35f) ? 12f : 0f); if (P3.Flat(from, corner) > .8f && far < least) { least = far; best = corner; }
            }
            return best;
        }

        private static bool Cuts(Deck deck, P3 a, P3 b, float room)
        {
            var (ax, az) = deck.Local(a.x, a.z); var (bx, bz) = deck.Local(b.x, b.z); float low = 0f, high = 1f;
            return Slab(ax, bx - ax, deck.HalfX + room, ref low, ref high) && Slab(az, bz - az, deck.HalfZ + room, ref low, ref high) && high - low > .01f;
        }
        private static bool Slab(float at, float way, float half, ref float low, ref float high)
        {
            if (MathF.Abs(way) < 1e-5f) return MathF.Abs(at) < half; var a = (-half - at) / way; var b = (half - at) / way; low = MathF.Max(low, MathF.Min(a, b)); high = MathF.Min(high, MathF.Max(a, b)); return low < high;
        }
    }

    public sealed partial class GorgeGame
    {
        public RideState RideOf(string id) { foreach (var ride in State.rides) if (ride.id == id) return ride; return null; }

        /// <summary>The boat this body sits in, whether it rows, holds the line or only sits.</summary>
        public RideState Aboard(Body b) { var id = b.mode == Mode.Ride ? b.on : b.mode == Mode.Grip ? Place.Grip(b.on)?.On : null; return id == null ? null : RideOf(id); }
        internal bool Lies(RideState r) => r.dock >= 0 && r.boat.velocity.Length < .001f && MathF.Abs(r.boat.turn) + MathF.Abs(r.boat.roll) + MathF.Abs(r.boat.rollSpeed) < .001f && Crew(r) == 0;
        private int Crew(RideState ride) { var n = 0; foreach (var p in State.players) if (p.here && Aboard(p.body) == ride) n++; return n; }

        /// <summary>The jetty that the line reaches from this boat, or -1.</summary>
        public int InReach(RideState ride)
        {
            if (ride.dock >= 0) return -1; var car = Place.Car(ride.id); for (var i = 0; i < 2; i++) if (i != ride.left && P3.Flat(ride.boat.at, GorgeRides.Dock(car, i)) < GorgeRides.Throw) return i; return -1;
        }
        // The jetty that one can step onto from here with the line in the hand.
        private int Beside(RideState ride)
        {
            if (ride.dock >= 0) return ride.dock; var car = Place.Car(ride.id); for (var i = 0; i < 2; i++) if (P3.Flat(ride.boat.at, GorgeRides.Dock(car, i)) < GorgeRides.Step) return i; return -1;
        }

        private void MendRides()
        {
            State.rides.RemoveAll(r => r?.boat == null || !GorgeRides.Surface(Place.Car(r.id)));
            foreach (var c in State.cars)
            {
                var car = Place.Car(c.id); if (!GorgeRides.Surface(car) || RideOf(c.id) != null) continue;
                // A farm from before the oars: whoever was carried across stands on the nearest jetty, and the boat drifts where it was.
                var at = RouteAt(c); var stop = GorgeRides.Nearest(car, at); var ride = new RideState { id = c.id, dock = c.at == c.to ? stop : -1 }; ride.boat.yaw = GorgeRides.Outward(car, stop); ride.boat.at = ride.dock < 0 ? at : GorgeRides.Dock(car, stop); State.rides.Add(ride); c.at = c.to = stop;
                foreach (var p in State.players) if (p.body.mode == Mode.Ride && p.body.on == c.id) { p.body.At = car.Stops[stop]; Free(p.body); }
            }
            State.version = GorgeState.Current;
        }

        private GorgeReply BoardBoat(PlayerState p, Car car)
        {
            if (!Open(car.Id)) return GorgeReply.No(Shut(car.Id)); var stop = StopNear(p, car); if (stop < 0) return GorgeReply.No("no.far"); var ride = RideOf(car.Id);
            if (ride.dock != stop) return GorgeReply.No("no.boatAway"); if (Crew(ride) >= Most) return GorgeReply.No("no.boatFull");
            if (Crew(ride) == 0) ride.came = false; Free(p.body); p.body.mode = Mode.Ride; p.body.on = car.Id; p.body.At = ride.boat.at; p.holding = null; return GorgeReply.Yes("yes.aboard");
        }

        // What somebody in a boat does with its rope. The oars are taken like every other mechanism.
        private GorgeReply Boat(PlayerState p, RideState ride, string verb)
        {
            if (verb == "castOff")
            {
                if (ride.dock < 0) return GorgeReply.No("no.untied"); ride.left = ride.dock; ride.dock = -1; ride.came = false; Tell("castOff", p, ride.boat.at, ride.id); return GorgeReply.Yes();
            }
            if (verb == "bail")
            {
                if (ride.boat.water < 1f) return GorgeReply.No("no.dry"); ride.boat.water = MathF.Max(0f, ride.boat.water - 9f); p.body.breath = MathF.Max(1f, p.body.breath - 2.5f); Tell("bail", p, p.body.At, ride.id); return GorgeReply.Yes();
            }
            if (InReach(ride) < 0) return GorgeReply.No("no.boatDock"); var line = Place.Grip(ride.id + ".line"); if (HandsOn(line.Id) >= line.Hands) return GorgeReply.No("no.gripFull"); if (p.body.breath < 10f) return GorgeReply.No("no.breath");
            Hands(p, line); Tell("moor", p, ride.boat.at, ride.id); return GorgeReply.Yes();
        }

        private GorgeOffer BoatOffer(RideState ride)
        {
            var id = ride.id; if (ride.boat.water > 20f) return new GorgeOffer { Verb = "bail", Target = id }; if (ride.dock >= 0) return new GorgeOffer { Verb = ride.came ? "leave" : "castOff", Target = id };
            if (InReach(ride) >= 0 && HandsOn(id + ".line") < 2) return new GorgeOffer { Verb = "moor", Target = id };
            foreach (var oar in new[] { id + ".oarR", id + ".oarL" }) if (HandsOn(oar) < 1) return new GorgeOffer { Verb = "grip", Target = oar }; return null;
        }

        /// <summary>With an oar in the hands: the line when a jetty is near, the fog when there is too much of it.</summary>
        private GorgeOffer OarOffer(Body b)
        {
            if (Place.Grip(b.on)?.Kind != Grip.Oar || Aboard(b) is not { } ride) return null;
            return ride.boat.water > 40f ? new GorgeOffer { Verb = "bail", Target = ride.id } : InReach(ride) >= 0 && HandsOn(ride.id + ".line") < 2 ? new GorgeOffer { Verb = "moor", Target = ride.id } : null;
        }

        private GorgeOffer DockOffer(Car car, int stop)
        {
            var locked = Open(car.Id) ? null : Shut(car.Id); var ride = RideOf(car.Id); if (ride == null) { if (locked == null && Place.Grip(GorgeCabin.Winch(car.Id, stop)) is { } winch && State.cars.Find(x => x.id == car.Id).at != stop) return new GorgeOffer { Verb = "grip", Target = winch.Id, Why = HandsOn(winch.Id) >= winch.Hands ? "no.gripFull" : null }; return new GorgeOffer { Verb = "ride", Target = car.Id, Why = locked }; }
            if (locked != null || ride.dock == stop) return new GorgeOffer { Verb = "board", Target = car.Id, Why = locked ?? (Crew(ride) >= Most ? "no.boatFull" : null) };
            var rope = GorgeRides.Rope(car.Id, stop); return new GorgeOffer { Verb = "grip", Target = rope, Why = HandsOn(rope) >= 2 ? "no.gripFull" : ride.dock >= 0 && Crew(ride) > 0 ? "no.boatAway" : null };
        }

        /// <summary>Ashore, wherever that is possible from here.</summary>
        private bool Ashore(PlayerState p, RideState ride)
        {
            var stop = Beside(ride); if (stop < 0) return false; if (ride.dock < 0) Tie(ride, stop, false); p.body.At = Place.Car(ride.id).Stops[stop]; Free(p.body); return true;
        }

        private void Tie(RideState ride, int stop, bool guess)
        {
            ride.dock = stop; ride.left = -1; ride.came = true; ride.inL = ride.inR = false; ride.boat.velocity = default; ride.boat.turn = 0f; foreach (var c in State.cars) if (c.id == ride.id) c.at = c.to = stop;
            foreach (var p in State.players)
            {
                var g = p.body.mode == Mode.Grip ? Place.Grip(p.body.on) : null; if (g == null || g.Kind != Grip.Line) continue;
                if (g.On == ride.id) { Free(p.body); p.body.mode = Mode.Ride; p.body.on = ride.id; } else if (GorgeRides.Hauls(g).boat == ride.id) Free(p.body);
            }
            if (!guess) Tell("carStop", null, ride.boat.at, ride.id);
        }

        /// <summary>One tick of one boat, on the host and as a guess at whoever rows it.</summary>
        private void DriveBoat(RideState ride, bool guess = false)
        {
            var car = Place.Car(ride.id); var hull = ride.boat; float? left = null, right = null, rope = null; var hands = 0; var pulled = -1; float lean = 0f; hull.people = 0;
            foreach (var p in State.players)
            {
                if (!p.here) continue; var b = p.body; var g = b.mode == Mode.Grip ? Place.Grip(b.on) : null; var haul = GorgeRides.Hauls(g);
                if (haul.boat == ride.id || g != null && g.Kind == Grip.Line && g.On == ride.id)
                {
                    var stop = haul.boat != null ? haul.stop : InReach(ride); if (g.On != null) hull.people++; if (stop < 0) { if (!guess) LetGo(p); continue; } if (pulled >= 0 && pulled != stop) continue; pulled = stop;
                    Draw(b, !b.loosed, b.reach, b.hy); Draw(b, b.left, b.lreach, b.ly); if (b.loosed && !b.left) Breathe(b, 9f); continue;
                }
                if (Aboard(b) != ride) continue; hull.people++; if (g == null) { lean += b.hx; continue; }
                if (g.Twin == null) left = GorgeRides.Sweep(!b.loosed, ride.inL, b.reach, b.hy, 2f * Grip.Stroke);
                else { right = GorgeRides.Sweep(!b.loosed, ride.inR, b.reach, b.hy, 2f * Grip.Stroke); if (HandsOn(ride.id + ".oarL") == 0) left = GorgeRides.Sweep(b.left, ride.inL, b.lreach, b.ly, 2f * Grip.Stroke); }
            }
            static void Breathe(Body b, float much) => b.breath = Math.Clamp(b.breath + much * Tick, 0f, GorgeWalk.MostBreath(b));
            void Draw(Body b, bool closed, float before, float now)
            {
                if (GorgeRides.Sweep(closed, true, before, now, Grip.Stroke) is not { } v) return; hands++; rope = MathF.Max(rope ?? 0f, v); if (v > 0f) b.breath -= v * 4f * Tick;
            }

            if (ride.dock >= 0 && pulled >= 0 && pulled != ride.dock && hull.people == 0 && rope > 0f) ride.dock = -1; // a pull from the other side unties an empty boat
            if (ride.dock >= 0) { Rest(ride, car); Seat(ride, guess); return; }
            var flow = GorgeWater.Current(hull.at, State.clock, State.day); Blade(ride, true, left, flow, guess); Blade(ride, false, right, flow, guess);
            if (pulled >= 0 && rope is { } speed)
            {
                var to = GorgeRides.Course(Place, hull.at, GorgeRides.Dock(car, pulled)); var way = to - hull.at; var far = MathF.Max(.01f, P3.Flat(to, hull.at)); float x = way.x / far, z = way.z / far; var comes = hull.velocity.x * x + hull.velocity.z * z;
                var push = GorgeRides.Tension(speed, comes, hands) * Tick / hull.Mass; hull.velocity.x += x * push; hull.velocity.z += z * push;
                // The rope is tied to the bow, so the bow comes round to it.
                hull.turn += GorgeRides.Wrap(MathF.Atan2(x, z) - hull.yaw) * push * 1.2f;
            }
            hull.Step(Tick, right, left, flow, // whoever rows looks back, so the left hand holds the oar on the starboard side
                 hull.people > 0 ? Math.Clamp(lean, -2f, 2f) / hull.people : 0f); Afloat(ride, guess);
            if (ride.left >= 0 && P3.Flat(hull.at, GorgeRides.Dock(car, ride.left)) > GorgeRides.Away) ride.left = -1;
            if (pulled >= 0 && P3.Flat(hull.at, GorgeRides.Dock(car, pulled)) < GorgeRides.Tied) Tie(ride, pulled, guess); Seat(ride, guess);
        }

        // A tied boat is swung round by its rope until the bow looks out, so that nobody has to begin backwards.
        private static void Rest(RideState ride, Car car)
        {
            var hull = ride.boat; var way = GorgeRides.Dock(car, ride.dock) - hull.at; var far = way.Length; if (far > .001f) { var k = MathF.Min(1f, .35f * Tick / far); hull.at += new P3(way.x * k, way.y * k, way.z * k); }
            hull.yaw += Math.Clamp(GorgeRides.Wrap(GorgeRides.Outward(car, ride.dock) - hull.yaw), -.5f * Tick, .5f * Tick); hull.roll *= .95f; hull.rollSpeed = 0f;
        }

        // An oar slaps when it enters slower than the water goes by, or still on its way forward. A hand that already sweeps back when it closes makes no sound.
        private void Blade(RideState ride, bool lefty, float? sweep, P3 flow, bool guess)
        {
            var hull = ride.boat; var was = lefty ? ride.inL : ride.inR; float sin = MathF.Sin(hull.yaw), cos = MathF.Cos(hull.yaw); var late = sin * (hull.velocity.x - flow.x) + cos * (hull.velocity.z - flow.z) - (sweep ?? 0f); var slip = MathF.Abs(late); late = MathF.Max(0f, late);
            if (Rower(ride, lefty) is { } who) who.body.breath = Math.Clamp(who.body.breath + (sweep is { } v ? -.47f * slip * slip * MathF.Abs(v) : 4.5f) * Tick, 0f, GorgeWalk.MostBreath(who.body)); // a calm stroke costs what the way back gives
            var hard = lefty ? ride.hardL : ride.hardR; var side = lefty ? 1.5f : -1.5f; var at = new P3(hull.at.x + cos * side, hull.at.y, hull.at.z - sin * side);
            if (sweep.HasValue && !was) { hard = slip; Oar("oarIn", Math.Clamp(.04f + .03f * slip * slip + .35f * late * late, 0f, 1f)); }
            else if (sweep.HasValue) hard = MathF.Max(hard, slip); else if (was) Oar("oarOut", Math.Clamp(.02f + .03f * hard * hard, 0f, 1f));
            if (lefty) { ride.inL = sweep.HasValue; ride.hardL = hard; } else { ride.inR = sweep.HasValue; ride.hardR = hard; }
            void Oar(string kind, float loud) { if (guess) return; var rower = Rower(ride, lefty); Tell(kind, rower, at, ride.id + (lefty ? ".oarL" : ".oarR"), loud); if (loud > GorgeRides.Quiet) Sounds(at, loud, rower); }
        }
        private PlayerState Rower(RideState ride, bool lefty) { PlayerState both = null; foreach (var p in State.players) if (p.here && p.body.mode == Mode.Grip) { if (p.body.on == ride.id + (lefty ? ".oarL" : ".oarR")) return p; if (p.body.on == ride.id + ".oarR") both = p; } return both; }

        // The planks of a jetty and the end of the fog stop a hull. A bump is loud and turns it a little.
        private void Afloat(RideState ride, bool guess)
        {
            var hull = ride.boat; var was = hull.velocity; var hit = false; float x = Math.Clamp(hull.at.x, -35f, 35f), z = Math.Clamp(hull.at.z, 1f, 44f); if (x != hull.at.x) { hull.at.x = x; hull.velocity.x *= -.2f; hit = true; } if (z != hull.at.z) { hull.at.z = z; hull.velocity.z *= -.2f; hit = true; }
            foreach (var deck in Place.Decks)
            {
                if (deck.Look != "jetty" || MathF.Abs(deck.Y - hull.at.y) > 1f) continue; var (lx, lz) = deck.Local(hull.at.x, hull.at.z); var dx = deck.HalfX + .4f - MathF.Abs(lx); var dz = deck.HalfZ + .4f - MathF.Abs(lz); if (dx <= 0f || dz <= 0f) continue;
                var (ox, oz) = dx < dz ? (lx < 0f ? -1f : 1f, 0f) : (0f, lz < 0f ? -1f : 1f); var y = hull.at.y; hull.at = deck.World(lx + ox * dx * (dx < dz ? 1f : 0f), lz + oz * dz * (dx < dz ? 0f : 1f)); hull.at.y = y;
                var tip = deck.World(ox, oz); float nx = tip.x - deck.X, nz = tip.z - deck.Z; var into = hull.velocity.x * nx + hull.velocity.z * nz; if (into >= 0f) continue; hull.velocity.x -= 1.2f * into * nx; hull.velocity.z -= 1.2f * into * nz; hit = true;
            }
            if (!hit || guess) return; var hard = (hull.velocity - was).Length; if (hard < .35f) return; var loud = Math.Clamp(hard * .45f, 0f, 1f); Tell("hull", null, hull.at, ride.id, loud); Sounds(hull.at, loud);
        }

        /// <summary>For a guest who drives: friends are heard late, but they sit in the hull that is drawn.</summary>
        internal void Gather(string boat) { if (RideOf(boat) is { } ride) Seat(ride, true); }

        // Everybody sits somewhere: whoever rows in the middle, two of them side by side, and the rest behind and before.
        private void Seat(RideState ride, bool guess)
        {
            var at = ride.Shown(); float sin = MathF.Sin(ride.Looks()), cos = MathF.Cos(ride.Looks()); var free = 0; bool left = HandsOn(ride.id + ".oarL") > 0, right = HandsOn(ride.id + ".oarR") > 0, pair = left && right, rowed = left || right;
            foreach (var p in State.players)
            {
                var b = p.body; if (!p.here || Aboard(b) != ride) continue; var g = b.mode == Mode.Grip ? Place.Grip(b.on) : null; float x = 0f, z = 0f;
                if (g != null && g.Kind == Grip.Oar) x = !pair ? 0f : g.Twin == null ? .3f : -.3f; else { z = (rowed ? free + 1 : free) switch { 0 => 0f, 1 => -.95f, 2 => .95f, 3 => -1.45f, _ => 1.45f }; free++; }
                b.At = new P3(at.x + cos * x + sin * z, at.y, at.z - sin * x + cos * z); if (g != null) { b.yaw = GripYaw(g); continue; } if (guess) continue; GorgeToll.Step(b, Place.LayerAt(b.At), 0f, false, Tick); if (b.y < p.deepest) p.deepest = b.y;
            }
        }
    }
}
