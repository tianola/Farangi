using System;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// A cabin on a cable, with as much weight on the other end as the cabin and half a person. A spring holds its brake shut and a hand lifts it: whoever lets go stops.
    /// The crank takes hold of the cable only while somebody pulls it. Each stop has a winch for a cabin that is elsewhere, and its handle lifts the brake as well.
    /// </summary>
    public static class GorgeCabin
    {
        public const float Person = .55f, Counter = .275f, Calm = 2.1f, Hard = 1f, Bounce = 2.5f, Press = 4f, Free = .85f, Latch = .15f; // forces in hands, speeds in metres a second. Free: a lever lifted this far presses nothing. Latch: how near a stop the cabin clicks into it
        private const float Gentle = .6f;                                                                       // how early a quiet hand begins to brake
        public static string Line(string car) => car + ".line"; public static string Crank(string car) => car + ".crank"; public static string Brake(string car) => car + ".brake"; public static string Winch(string car, int stop) => car + ".winch" + stop; public static string Low(string car) => car + ".low";
        public static string CarOf(Grip g) => g == null ? null : g.Winds ?? (g.On != null && (g.Id == Crank(g.On) || g.Id == Brake(g.On)) ? g.On : null);

        /// <summary>Gives a cable car its drum. Fast and heavy are the metres of the handle for one metre of cable.</summary>
        public static void Drum(this GorgePlace p, string id, float fast, float heavy)
        {
            var car = p.Car(id); var way = car.Stops[1] - car.Stops[0]; var turn = MathF.Atan2(way.x, way.z); var yaw = turn * 180f / MathF.PI; P3 Beside(float x) => new P3(MathF.Cos(turn) * x, 0f, -MathF.Sin(turn) * x); car.Grip = Line(id); car.Speed = Calm;
            p.Work(new Grip { Id = Brake(id), Kind = Grip.Lever, On = id, At = Beside(-.34f), Yaw = yaw, High = .7f, Load = .6f, Mass = .06f, Rub = .2f, Stick = .02f, Hands = 2, Loud = 9f });
            p.Work(new Grip { Id = Line(id), On = id, High = way.Length, Mass = .24f, Rub = .05f, Stick = .02f, Hands = 0, Loud = 3.2f, Knock = Hard, Brake = Brake(id), Press = Press });
            Grip Handle(Grip g) { g.High = Grip.Round * 100f; g.Endless = true; g.Mass = .1f; g.Rub = .35f; g.Loud = 9f; return p.Work(g); }
            Handle(new Grip { Id = Crank(id), On = id, At = Beside(.16f), Yaw = yaw, Twin = Brake(id) }); p.Joints.Add(new Joint { A = Line(id), B = Crank(id), Ratio = fast, Unless = Low(id), Pulled = true }); p.Joints.Add(new Joint { A = Line(id), B = Crank(id), Ratio = heavy, When = Low(id), Pulled = true });
            for (var i = 0; i < 2; i++) { Handle(new Grip { Id = Winch(id, i), At = car.Stops[i], Yaw = i == 0 ? yaw : yaw + 180f, Winds = id }); p.Joints.Add(new Joint { A = Line(id), B = Winch(id, i), Ratio = fast, Pulled = true }); }
        }

        /// <summary>
        /// Both hands of somebody calm: they lift the brake where the weight does the work, crank where it does not, and slow down before the stop. Way 1 goes to the last stop, -1 to the first, 0 lets the brake hold. Wild lifts it all the way and leaves it there.
        /// </summary>
        public static void Drive(GorgeGame g, Body b, int way, ref GorgeInput i, bool wild = false)
        {
            if (g.Place.Grip(b.on) is not { } held || CarOf(held) is not { } id) return; var line = g.Place.Grip(Line(id)); var s = g.GripOf(line.Id); i.loosed = true; i.left = false; if (way == 0) return;
            if (wild && g.Hangs(line) * way > line.Stick + .03f && held.Winds == null) { if (held.Id == Brake(id)) { i.loosed = false; i.hx = 0f; i.hy = -1f; } else { i.left = true; i.lx = 0f; i.ly = -1f; } return; }
            var left = way > 0 ? line.High - s.at : s.at - line.Low; var want = MathF.Min(Calm, MathF.Sqrt(2f * Gentle * MathF.Max(0f, left)) + .12f); var v = s.speed * way; var pull = g.Hangs(line) * way; var alone = held.Id == Brake(id); var falls = pull > line.Stick + MathF.Max(.03f, line.Rub * Calm * .5f);
            var press = falls || v > want ? Math.Clamp(pull + (v - want) * 2f, 0f, line.Press) : 0f; var lift = press <= 0f ? -1f : Math.Clamp(.8f - 1.6f * Free * (1f - press / line.Press) - .25f, -1f, 1f);
            if (alone) { i.loosed = false; i.hx = 0f; i.hy = lift; return; }
            if (held.Winds == null) { i.left = true; i.lx = 0f; i.ly = lift; if (falls) return; }
            i.loosed = false; (i.hx, i.hy) = GorgeHand.Handle(held, g.GripOf(held.Id).at + way * (v < .1f ? .26f : Math.Clamp((want - v) * .5f, -.32f, .26f)));
        }
    }

    public sealed partial class GorgeGame
    {
        /// <summary>What hangs on this cable, along its way: the people and what they carry against the weight on the other end.</summary>
        public float Hangs(Grip line)
        {
            if (line.Brake == null) return 0f; var car = Place.Car(line.On); var load = (GripOf(GorgeTank.Own(line.On))?.at ?? 0f) - (GripOf(GorgeTank.Far(line.On))?.at ?? 0f) - line.Weight; foreach (var p in State.players) if (p.here && (p.body.mode == Mode.Ride && p.body.on == car.Id || p.body.mode == Mode.Grip && Place.Grip(p.body.on)?.On == car.Id)) load += GorgeCabin.Person + GorgeItems.Weight(p.basket) / 90f;
            return load * (car.Stops[0].y - car.Stops[1].y) / line.Tall;
        }

        // A hand that is closed around this handle. Another machine's clutch asks for the same.
        public bool Heavy(string car) { var line = Place.Grip(GorgeCabin.Line(car)); foreach (var j in Place.Joints) if (j.A == line.Id && j.Unless != null) return MathF.Abs(Hangs(line)) > j.Ratio * .75f; return false; }
        private bool Pulls(string grip) { foreach (var p in State.players) if (p.here && p.body.mode == Mode.Grip && p.body.on == grip && (!p.body.loosed || p.body.left && Place.Grip(grip).Twin == null)) return true; return false; }
        private float Braked(Grip line) { if (line.Brake == null) return 0f; for (var i = 0; i < 2; i++) if (Pulls(GorgeCabin.Winch(line.On, i))) return 0f; return line.Press * MathF.Max(0f, 1f - Turned(line.Brake) / GorgeCabin.Free) + (Place.Grip(GorgeTank.Own(line.On)) == null ? 0f : MathF.Max(0f, MathF.Abs(GripOf(line.Id).speed) - GorgeTank.Fast) * 1.6f); }

        // With the brake shut, a cabin that has all but arrived slides home into its stop, so that nobody stands a hand's breadth below a floor.
        private float Latched(Grip line, float v)
        {
            if (line.Brake == null || Turned(line.Brake) > .1f || MathF.Abs(v) > GorgeCabin.Hard || Pulls(GorgeCabin.Winch(line.On, 0)) || Pulls(GorgeCabin.Winch(line.On, 1))) return v; var at = GripOf(line.Id).at; float low = at - line.Low, high = line.High - at;
            return low > 0f && low < GorgeCabin.Latch ? -MathF.Min(.25f, low / Tick) : high > 0f && high < GorgeCabin.Latch ? MathF.Min(.25f, high / Tick) : v;
        }

        /// <summary>The other gear of the drum: slow and strong, or fast again.</summary>
        private GorgeReply Gear(PlayerState p)
        {
            if (p.body.mode != Mode.Grip || GorgeCabin.CarOf(Place.Grip(p.body.on)) is not { } car || Place.Grip(p.body.on).Winds != null) return GorgeReply.No("no.what"); var low = GorgeCabin.Low(car); if (State.Has(low)) Unset(low); else { State.Flag(low); Changed(); } Tell("gear", p, p.body.At, car); return GorgeReply.Yes();
        }
    }
}
