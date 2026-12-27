using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Something that is worked by hand and has weight. Its way is measured in metres of the handle, forces in hands: one is what a person pulls without hurry.
    /// Crank: the hand goes around. Lever: from the top down. Slide: from left to right. Rope: down, open the hand, up, close it again, or hand over hand.
    /// </summary>
    public sealed class Grip
    {
        public const string Crank = "crank", Lever = "lever", Slide = "slide", Rope = "rope", Oar = "oar", Line = "line"; public const float Round = 2.2f, Stroke = .7f; // metres of one turn, and of an arm's pull
        public string Id, Kind = Crank, Level; public P3 At; public float Yaw;       // where the feet stand and where they face
        public string Twin;                                                   // what the left hand holds instead, like the other oar of a boat. Without it both hands are on the same handle
        public string On;                                                     // the car it is bolted to. At is then measured from the car
        public float Low, High = 1f, Mass = .5f, Rub = .25f, Stick = .05f;    // the ends of the way, inertia, friction that grows with speed, friction that does not
        public float Load;                                                    // what pulls it back to Low
        public bool Catches; public float[] Notches = new float[0];           // a pawl lets nothing run back. A notch holds a little
        public string Gate; public int Hands = 2;                             // the gate it waits for, and how many can hold it at once
        public float Loud = 1.6f;                                             // faster than this it can be heard
        public string Brake; public float Press;                              // the lever whose low end presses this shut, and how hard
        public string Winds; public bool Endless; public float Knock;         // the car a winch at its stop moves. Endless: goes round without an end. Knock: who arrives faster than this is thrown
        public float Weight = GorgeCabin.Counter; public string Feeds;       // what hangs on the far end of a cabin's cable, and the lift whose water a lever lets in
        public float Tall => High - Low;
    }

    /// <summary>A shaft between two mechanisms: when A goes one metre, B goes Ratio metres. When names a flag that couples them, Unless one that uncouples them. Pulled couples only while a hand is closed around B.</summary>
    public sealed class Joint { public string A, B, When, Unless; public float Ratio = 1f; public bool Pulled; }

    [Serializable] public sealed class GripState { public string id; public float at, speed; }

    /// <summary>What a hand does to a handle. The screen draws the hand from the same numbers that move the machine.</summary>
    public static class GorgeHand
    {
        public const float Both = .75f, Stiff = 2.4f, Strong = 1.35f, Holding = .85f, Work = 5.5f, Bear = 1.1f; // breath for a metre pulled with one hand's force, and for a second of holding

        /// <summary>What a body works with both its hands: a mechanism, the thread of a foe, or a rock. Null when they are free.</summary>
        public static string Held(Body b) => b.mode == Mode.Grip || b.mode == Mode.Crag || GorgeGame.TugOf(b) != 0 ? b.on : null;

        /// <summary>Where the handle is in front of the body: x to the right, y up, one is an arm's reach.</summary>
        public static (float x, float y) Handle(Grip g, float at)
        {
            if (g.Kind == Grip.Crank) { var a = at / Grip.Round * 2f * MathF.PI; return (MathF.Sin(a) * .8f, MathF.Cos(a) * .8f); }
            var t = 1.6f * Math.Clamp((at - g.Low) / MathF.Max(.01f, g.Tall), 0f, 1f) - .8f; return g.Kind == Grip.Lever ? (0f, -t) : g.Kind == Grip.Slide ? (t, 0f) : g.Kind == Grip.Oar ? (g.Twin != null ? .55f : -.55f, t) : (0f, 0f);
        }

        /// <summary>The force along the way of the handle. Before is where the hand was a tick ago.</summary>
        public static float Force(Grip g, GripState now, float hx, float hy, float before, float seconds)
        {
            if (g.Kind == Grip.Rope) { var hand = (before - hy) * Grip.Stroke / seconds; return hand > .02f ? Math.Clamp((hand - now.speed) * Stiff, -Holding, Strong) : Math.Clamp(-now.speed * 8f, 0f, Holding); } // the other hand holds while this one reaches up
            var (x, y) = Handle(g, now.at); if (g.Kind == Grip.Lever) return Math.Clamp((y - hy) * Stiff, -Strong, Strong); if (g.Kind == Grip.Slide) return Math.Clamp((hx - x) * Stiff - now.speed * 1.6f, -Strong, Strong); return Math.Clamp(((hx - x) * y - (hy - y) * x) / .8f * Stiff, -Strong, Strong);
        }

        /// <summary>What both hands of a body do to one mechanism. Two hands on one handle are stronger than one, but not twice.</summary>
        public static float Hands(Grip held, Body b, Grip g, GripState now, float seconds)
        {
            var right = !b.loosed && held.Id == g.Id; var left = b.left && (held.Twin ?? held.Id) == g.Id; var f = 0f; if (right) f += Force(g, now, b.hx, b.hy, b.reach, seconds); if (left) f += Force(g, now, b.lx, b.ly, b.lreach, seconds); return right && left ? f * Both : f;
        }

        /// <summary>A rope only pulls one way. Whoever wants the other way opens the hand until it runs, and closes it again before it runs too fast.</summary>
        public static bool Opens(Grip g, GripState now, int way) => g.Kind == Grip.Rope && way < 0 && now.speed > -1.3f;

        /// <summary>A quiet, even hand for whoever would rather hold a button than draw circles, and for automatic players. Way is 1 or -1, zero only holds.</summary>
        public static (float x, float y) Steady(Grip g, GripState now, int way, float before, float seconds)
        {
            if (g.Kind == Grip.Oar)
            {
                var y = before - way * 1.5f * seconds;
                return (g.Twin != null ? .55f : -.55f, y < -.8f ? .8f : y > .8f ? -.8f : y);
            }
            if (g.Kind == Grip.Rope || g.Kind == Grip.Line) { if (way <= 0) return (0f, before); var y = before - 1.5f * seconds; return (0f, y < -1f ? 1f : y); } // a hand that reaches up jumps, and nobody pulls with it
            if (way == 0) return Handle(g, now.at); if (g.Kind == Grip.Lever) return (0f, Math.Clamp(Handle(g, now.at).y - way * .5f, -1f, 1f)); if (g.Kind == Grip.Slide) return (Math.Clamp(Handle(g, now.at).x + way * .5f, -1f, 1f), 0f); return Handle(g, now.at + way * .32f);
        }
    }

    public sealed partial class GorgeGame
    {
        private readonly Dictionary<string, GripState> _grips = new Dictionary<string, GripState>(); private readonly List<(Grip grip, GripState now, float ratio)> _shaft = new List<(Grip, GripState, float)>(); private readonly HashSet<string> _turned = new HashSet<string>();

        /// <summary>The mechanism as it stands. Its place on the way is between Low and High.</summary>
        public GripState GripOf(string id) { if (id == null) return null; if (_grips.TryGetValue(id, out var g)) return g; foreach (var s in State.grips) if (s.id == id) return _grips[id] = s; return null; }
        /// <summary>0 at the low end, 1 at the high one.</summary>
        public float Turned(string id) { var g = Place.Grip(id); var s = GripOf(id); return g == null || s == null ? 0f : Math.Clamp((s.at - g.Low) / MathF.Max(.01f, g.Tall), 0f, 1f); }
        public P3 GripAt(Grip g) { if (g.On == null) return g.At; foreach (var c in State.cars) if (c.id == g.On) return CarAt(c) + g.At; return g.At; }
        public float GripYaw(Grip grip) => grip.Kind == Grip.Oar && RideOf(grip.On) is { } ride ? ride.Looks() * (180f / MathF.PI) + 180f : grip.Kind == Grip.Line && RideOf(grip.On) is { } boat && InReach(boat) is var stop && stop >= 0 ? GorgeRides.Outward(Place.Car(boat.id), stop) * (180f / MathF.PI) + 180f : grip.Yaw;
        public int HandsOn(string id) { var n = 0; foreach (var p in State.players) if (p.here && p.body.mode == Mode.Grip && (p.body.on == id || Place.Grip(p.body.on) is { } held && held.Twin == id && held.Kind != Grip.Oar)) n++; return n; } // the other oar is only lent: a friend may take it

        private GorgeReply Take(PlayerState p, string target)
        {
            var g = Place.Grip(target); if (g == null || !Near(p, GripAt(g))) return GorgeReply.No("no.far"); if (!Unlocked(g.Gate)) return GorgeReply.No(Locked(g.Gate)); if (g.Feeds != null && !Open(g.Feeds)) return GorgeReply.No(Shut(g.Feeds)); if (Sinks(g)) return GorgeReply.No("no.hoistAway"); if (HandsOn(g.Id) >= g.Hands) return GorgeReply.No("no.gripFull"); if (p.body.breath < 10f) return GorgeReply.No("no.breath");
            Hands(p, g); return GorgeReply.Yes();
        }

        // From the floor of a car to the mechanism that is bolted to it.
        private GorgeReply Board(PlayerState p, string target)
        {
            var g = Place.Grip(target); if (g == null || g.On != p.body.on) return GorgeReply.No("no.far"); if (g.Kind == Grip.Line) return Boat(p, RideOf(g.On), "moor"); if (g.Kind == Grip.Oar && RideOf(g.On)?.dock >= 0) return GorgeReply.No("no.tied"); if (HandsOn(g.Id) >= g.Hands) return GorgeReply.No("no.gripFull"); if (p.body.breath < 10f) return GorgeReply.No("no.breath"); Hands(p, g); return GorgeReply.Yes();
        }
        private void Hands(PlayerState p, Grip g) { var b = p.body; Free(b); b.mode = Mode.Grip; b.on = g.Id; b.pose = 0; b.At = GripAt(g); b.yaw = GripYaw(g); (b.hx, b.hy) = GorgeHand.Handle(g, GripOf(g.Id).at); b.reach = b.hy; var other = g.Twin == null ? g : Place.Grip(g.Twin); (b.lx, b.ly) = GorgeHand.Handle(other, GripOf(other.Id).at); b.lreach = b.ly; b.loosed = g.Kind == Grip.Oar || g.Kind == Grip.Line; b.left = false; p.holding = null; }

        private void LetGo(PlayerState p, bool tired = false)
        {
            var held = Place.Grip(p.body.on);
            if (held != null && RideOf(held.On) != null)
            {
                Free(p.body);
                p.body.mode = Mode.Ride;
                p.body.on = held.On;
                if (tired) Tell("slip", p, p.body.At, held.Id);
                return;
            }
            var b = p.body; var g = Place.Grip(b.on); Free(b); if (g?.On != null) { var car = Place.Car(g.On); var at = State.cars.Find(c => c.id == g.On); if (at.at != at.to) { b.mode = Mode.Ride; b.on = g.On; } else b.At = car.Stops[at.to]; } if (tired) Tell("slip", p, b.At, g?.Id);
        }

        private static (float, float) Arm(float x, float y) { var l = MathF.Sqrt(x * x + y * y); var k = l > 1f ? 1f / l : 1f; return (x * k, y * k); }

        // The hand moves here; what it does to the machine is decided once for everybody who pulls, in Machines.
        private void Handle(PlayerState p, GorgeInput input)
        {
            var held = Place.Grip(p.body.on);
            if ((held?.Kind == Grip.Oar || held?.Kind == Grip.Line) && !input.jump)
            {
                var body = p.body;
                body.reach = body.hy;
                body.lreach = body.ly;
                (body.hx, body.hy) = Arm(input.hx, input.hy);
                (body.lx, body.ly) = Arm(input.lx, input.ly);
                body.loosed = input.loosed;
                body.left = input.left;
                body.At = GripAt(held);
                body.yaw = GripYaw(held);
                return;
            }
            var b = p.body; var g = Place.Grip(b.on); if (g == null || input.jump) { LetGo(p); return; } b.reach = b.hy; b.lreach = b.ly; b.loosed = input.loosed; b.left = input.left; (b.hx, b.hy) = Arm(input.hx, input.hy); if (b.left) (b.lx, b.ly) = Arm(input.lx, input.ly); b.At = GripAt(g); b.yaw = g.Yaw;
        }

        /// <summary>A hand that belongs to nobody who plays: a recording, or somebody of the level. It pulls like any other one.</summary>
        private readonly List<(string grip, float x, float y, float reach)> _lent = new List<(string, float, float, float)>();
        /// <summary>Puts such a hand somewhere for this tick. A level calls it in every tick for as long as it holds on.</summary>
        public void Lend(string grip, float x, float y, float before) => _lent.Add((grip, x, y, before));

        // Everything that is coupled moves as one: weights, friction and hands are added up through the ratios, and two shafts that meet share their swing.
        private void Machines(bool guess)
        {
            if (Place.Grips.Count == 0) return; _turned.Clear(); foreach (var root in Place.Grips) if (root.Kind != Grip.Oar && root.Kind != Grip.Line && !_turned.Contains(root.Id)) Shaft(root, guess); _lent.Clear(); if (!guess) Waters();
            foreach (var p in State.players) if (p.here && p.body.mode == Mode.Grip) { var most = GorgeWalk.MostBreath(p.body); if (p.body.breath <= 0f) { p.body.breath = 0f; LetGo(p, true); } else if (p.body.breath > most) p.body.breath = most; }
        }

        private void Shaft(Grip root, bool guess)
        {
            _shaft.Clear(); Couple(root, 1f); float mass = 0f, swing = 0f, force = 0f, stick = 0f, rub = 0f;
            foreach (var (g, s, r) in _shaft)
            {
                mass += g.Mass * r * r; swing += g.Mass * r * s.speed; stick += (g.Stick + Braked(g)) * MathF.Abs(r); rub += g.Rub * r * r; var f = Hangs(g) - g.Load; foreach (var n in g.Notches) { var off = n - s.at; if (MathF.Abs(off) < .12f) f += off * 5f; }
                foreach (var p in State.players)
                {
                    if (!p.here || p.body.mode != Mode.Grip || Place.Grip(p.body.on) is not { } held || held.Id != g.Id && held.Twin != g.Id) continue; var b = p.body; var h = GorgeHand.Hands(held, b, g, s, Tick); f += h;
                    b.breath -= (MathF.Abs(h) * (GorgeHand.Bear + GorgeHand.Work * MathF.Abs(s.speed)) - (held.Id == g.Id && MathF.Abs(h) < .1f ? 5f : 0f)) * Tick; b.strain = MathF.Min(1f, b.strain + MathF.Abs(h * s.speed) * .02f * Tick);
                }
                foreach (var l in _lent) if (l.grip == g.Id) f += GorgeHand.Force(g, s, l.x, l.y, l.reach, Tick);
                foreach (var level in Place.Levels) f += level.Push(this, g, s); force += f * r;
            }
            var v = swing / mass; force -= rub * v; var drag = stick * Tick / mass; v += force * Tick / mass; v = MathF.Abs(v) <= drag ? 0f : v - MathF.Sign(v) * drag; if (_shaft.Count == 1) v = Latched(root, v);
            foreach (var (g, s, r) in _shaft) { var own = v * r; if (g.Endless) continue; if (g.Catches && own < 0f || s.at >= g.High && own > 0f || s.at <= g.Low && own < 0f) { v = 0f; break; } }
            foreach (var (g, s, r) in _shaft)
            {
                var was = s.at; var fast = MathF.Abs(s.speed); s.speed = v * r; if (g.Endless) { s.at += s.speed * Tick; if (s.at < 0f) s.at += g.High; else if (s.at >= g.High) s.at -= g.High; continue; } s.at = Math.Clamp(s.at + s.speed * Tick, g.Low, g.High); if (g.Knock > 0f && fast > GorgeCabin.Bounce && (s.at == g.High || s.at == g.Low)) s.speed *= -.3f; if (guess) continue; if (s.at != was && (s.at == g.High || s.at == g.Low)) { Tell(s.at == g.High ? "gripHigh" : "gripLow", null, GripAt(g), g.Id); var hard = g.Knock > 0f ? g.Knock : g.Loud; if (fast > hard) { Sounds(GripAt(g), MathF.Min(1.5f, fast / 3f)); if (g.On != null) Thrown(g, fast - hard); } }
                if (MathF.Abs(s.speed) > g.Loud && fast <= g.Loud) { Tell("gripRuns", null, GripAt(g), g.Id); Sounds(GripAt(g), .6f); }
            }
        }

        // A lift that nobody held in time: everybody in it goes to their knees.
        private void Thrown(Grip g, float hard) { foreach (var p in State.players) if (p.here && (p.body.mode == Mode.Ride && p.body.on == g.On || p.body.mode == Mode.Grip && Place.Grip(p.body.on)?.On == g.On)) { p.body.breath = MathF.Max(1f, p.body.breath - 14f * hard); p.body.dazed = MathF.Max(p.body.dazed, .5f); Tell("thrown", p, p.body.At, g.Id, hard); if (g.Knock > 0f && hard + g.Knock > GorgeCabin.Bounce) Tip(p); } }

        // A guest's guess at a mechanism they hold: the hands, everything that is coupled to it, and the car it drives. The host puts it right.
        private void Guess(PlayerState p, GorgeInput input)
        {
            var grip = Place.Grip(p.body.on);
            if ((grip?.On ?? GorgeRides.Hauls(grip).boat) is { } boat && RideOf(boat) is { } ride)
            {
                Handle(p, input); DriveBoat(ride, guess: true); p.body.breath = Math.Clamp(p.body.breath, .01f, GorgeWalk.MostBreath(p.body)); return;
            }
            Handle(p, input); var b = p.body; if (b.mode != Mode.Grip || Place.Grip(b.on) is not { } held) return; _turned.Clear(); if (GorgeCabin.CarOf(held) is { } cabin) { Shaft(Place.Grip(GorgeCabin.Brake(cabin)), true); Shaft(Place.Grip(GorgeCabin.Line(cabin)), true); } if (!_turned.Contains(held.Id)) Shaft(held, true); if (held.Twin != null && !_turned.Contains(held.Twin)) Shaft(Place.Grip(held.Twin), true);
            foreach (var c in State.cars) { var car = Place.Car(c.id); if (car.Grip != null && _turned.Contains(car.Grip)) c.at = Turned(car.Grip) * (car.Stops.Length - 1); } b.At = GripAt(held); b.breath = Math.Clamp(b.breath, .01f, GorgeWalk.MostBreath(b)); GorgeToll.Step(b, Place.LayerAt(b.At), 0f, false, Tick);
        }
        /// <summary>Whether this body drives that car with its own hands, so that a guest shows its own guess and not the late answer.</summary>
        public bool Drives(PlayerState p, string car) { if (p?.body.mode != Mode.Grip || Place.Grip(p.body.on) is not { } held) return false; if (GorgeCabin.CarOf(held) is { } cabin) return cabin == car; if (RideOf(car) != null) return (held.On ?? GorgeRides.Hauls(held).boat) == car; var grip = Place.Car(car)?.Grip; if (grip == null) return false; _turned.Clear(); _shaft.Clear(); Couple(held, 1f); return _turned.Contains(grip); }

        private void Couple(Grip g, float ratio)
        {
            if (!_turned.Add(g.Id)) return; _shaft.Add((g, GripOf(g.Id), ratio));
            foreach (var j in Place.Joints) { if (j.A != g.Id && j.B != g.Id || j.When != null && !State.Has(j.When) || j.Unless != null && State.Has(j.Unless) || j.Pulled && !Pulls(j.B)) continue; if (j.A == g.Id) Couple(Place.Grip(j.B), ratio * j.Ratio); else Couple(Place.Grip(j.A), ratio / j.Ratio); }
        }

        /// <summary>Something was loud here. Every level hears it and decides what wakes up.</summary>
        public void Sounds(P3 at, float loud, PlayerState who = null) { Tell("loud", who, at); foreach (var level in Place.Levels) level.Noise(this, at, loud, who); }
    }
}
