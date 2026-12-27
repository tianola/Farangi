using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Lives whole days by the same rules as a person: it only sends inputs and actions. Each yielded input is one tick.
    /// Tests use it to weigh money and time, the client uses it to play by itself.
    /// </summary>
    public sealed class GorgeBot
    {
        public const string Farmer = "farmer", Courier = "courier", Explorer = "explorer", Diver = "diver", Runner = "runner";
        private readonly GorgeGame _game; private readonly string _key; private readonly Func<GorgeAct, GorgeReply> _do; private int _seq;
        public string Style = Courier; public readonly List<string> Trouble = new List<string>(); public int Slips, Parcels, Finds, Patience = 60, Deepest, Boxes; public bool Hurry; public string Wish; // Wish: what to do with the rope at the bottom

        public GorgeBot(GorgeGame game, string key, Func<GorgeAct, GorgeReply> act = null) { _game = game; _key = key; _do = act ?? (a => game.Do(key, a)); }

        private PlayerState Me => _game.Find(_key);
        private GorgeState S => _game.State;
        public GorgeGame Game => _game; public PlayerState Body => Me;
        public GorgeReply Do(string verb, string target = null, string item = null, int n = 1) => _do(new GorgeAct { verb = verb, target = target, item = item, n = n });
        // Whoever waits with a closed box keeps an eye on the one behind.
        public GorgeInput Still() => new GorgeInput { seq = ++_seq, yaw = S.hunt.on && S.hunt.by == _key ? MathF.Atan2(S.hunt.at.x - Me.body.x, S.hunt.at.z - Me.body.z) * 180f / MathF.PI : Me.body.yaw };
        private int Variant(string id) => S.shifts.FirstOrDefault(s => s.id == id)?.now ?? 0;

        public IEnumerable<GorgeInput> Day()
        {
            var day = S.day; foreach (var i in Morning()) yield return i;
            foreach (var i in Town()) yield return i;
            if (Style == Courier) foreach (var i in Deliver(15 * 60f)) yield return i;
            if (Style == Runner) foreach (var i in Box()) yield return i;
            if (Style == Explorer && S.clock < 14 * 60f) foreach (var i in Explore(19 * 60f)) yield return i;
            if (Style == Diver && S.clock < 14 * 60f) { foreach (var i in Dive(18 * 60f)) yield return i; if (S.day != day) yield break; }
            if (Me.basket.Any(s => _game.Price(s.id) > 0 && Sellable(s.id))) foreach (var i in Town()) yield return i;
            foreach (var i in Evening()) yield return i;
            for (var t = 0; S.day == day && t < Patience; t++) yield return Still();
            if (S.day == day) Trouble.Add("day " + day + " did not end");
        }

        private static bool Sellable(string id) { var k = GorgeItems.Of(id)?.Kind; return k == "find" || k == "food" || k == "crop"; }

        private IEnumerable<GorgeInput> Morning()
        {
            foreach (var bed in S.beds.ToArray())
            {
                var crop = GorgeItems.Crops.FirstOrDefault(c => c.Id == bed.crop); if (crop != null && bed.days >= crop.Days)
                {
                    if (!_game.Fits(Me.basket, crop.Id, crop.Yield)) foreach (var i in Store()) yield return i;
                    foreach (var i in Go(bed.id)) yield return i; Do("pick", bed.id); crop = null;
                }
                if (crop == null)
                {
                    var seed = GorgeItems.Crops.Select(c => c.Seed).LastOrDefault(s => GorgeItems.Count(Me.basket, s) + GorgeItems.Count(S.chest, s) > 0); if (seed == null) continue;
                    foreach (var i in Go(bed.id)) yield return i; Do("sow", bed.id, seed);
                }
                if (bed.wet) continue;
                if (Me.water < 1) { foreach (var i in Go("well")) yield return i; Do("fill", "well"); }
                foreach (var i in Go(bed.id)) yield return i; Do("water", bed.id);
            }
            foreach (var i in Store()) yield return i;
            foreach (var i in Go("stove")) yield return i;
            foreach (var dish in new[] { "pumpkinStew", "tomatoSoup", "onionPie" }) while (_game.Fits(Me.basket, dish, 3) && Do("cook", "stove", dish).Ok) yield return Still();
            if (GorgeItems.Count(Me.basket, GorgeItems.Coffee) < 1) Do("cook", "stove", GorgeItems.Coffee);
            var meal = Me.basket.Select(s => s.id).Where(id => GorgeItems.Of(id)?.Kind is "food" or "crop").OrderBy(id => _game.Price(id)).FirstOrDefault();
            if (meal == null) { foreach (var i in Go("chest")) yield return i; meal = S.chest.Select(s => s.id).Where(id => GorgeItems.Of(id)?.Kind is "food" or "crop").OrderBy(id => _game.Price(id)).FirstOrDefault(); if (meal != null) Do("take", "chest", meal); }
            if (meal != null) Do("eat", item: meal);
            if (S.chest.All(s => !Sellable(s.id))) yield break;
            foreach (var i in Go("chest")) yield return i;
            foreach (var s in S.chest.Where(s => Sellable(s.id)).OrderByDescending(s => _game.Price(s.id) / GorgeItems.Of(s.id).Weight).ToArray()) for (var n = s.n - (GorgeItems.Of(s.id).Kind == "crop" ? 1 : 0); n > 0 && Do("take", "chest", s.id).Ok; n--) { }
        }

        private IEnumerable<GorgeInput> Store()
        {
            if (Me.basket.Count == 0) yield break; foreach (var i in Go("chest")) yield return i;
            foreach (var s in Me.basket.ToArray()) if (s.id != GorgeItems.Parcel && s.id != GorgeItems.Coffee) Do("put", "chest", s.id, s.n);
        }

        private IEnumerable<GorgeInput> Town()
        {
            foreach (var i in Go("shop")) yield return i;
            foreach (var s in Me.basket.ToArray()) if (Sellable(s.id)) Do("sell", "shop", s.id, s.n);
            var seeds = GorgeItems.Crops.Sum(c => GorgeItems.Count(Me.basket, c.Seed) + GorgeItems.Count(S.chest, c.Seed)); var beds = S.beds.Count;
            var saving = S.day >= S.debt.day - 1 ? S.debt.due : 0; var turn = 0; // the money of the day before is put aside for it
            while (seeds < beds) { var seed = GorgeItems.Crops[turn++ % 3].Seed; if (S.coins - GorgeItems.Of(seed).Cost < saving || !Do("buy", "shop", seed).Ok) { if (seed == "seedOnion") break; continue; } seeds++; }
            if (S.coins > saving + 20 && GorgeItems.Count(Me.basket, GorgeItems.Beans) < 1) Do("buy", "shop", GorgeItems.Beans);
            if (S.debt.due > 0 && S.coins >= S.debt.due) { foreach (var i in Go("lender")) yield return i; Do("pay", "lender", n: S.debt.due); }
            if (_game.Waiting("basket") != null) { foreach (var i in Go("basket")) yield return i; Do("read", "basket"); }
        }

        private IEnumerable<GorgeInput> Deliver(float until)
        {
            while (S.clock < until && S.parcels.Any(p => p.by == null))
            {
                foreach (var i in Go("depot")) yield return i; for (var n = 0; n < 2; n++) Do("takeParcel", "depot");
                var mine = S.parcels.Where(p => p.by == _key).ToArray(); if (mine.Length == 0) yield break;
                foreach (var p in mine) { foreach (var i in Go(p.to)) yield return i; if (Do("deliver", p.to).Ok) Parcels++; else Trouble.Add("parcel to " + p.to); }
            }
        }

        // The closed box: take it and run, without looking back.
        private IEnumerable<GorgeInput> Box()
        {
            if (S.hunt.to == null) yield break; foreach (var i in Store()) yield return i; foreach (var i in Go("fixer")) yield return i; var to = S.hunt.to; if (!Do("job", "fixer").Ok) { Trouble.Add("the box is not given"); yield break; }
            Hurry = true; foreach (var i in Go(to)) yield return i; Hurry = false; if (Do("deliver", to).Ok) Boxes++; else Trouble.Add("the box to " + to);
        }

        // What can be paid without touching the next instalment.
        private IEnumerable<GorgeInput> Build()
        {
            foreach (var w in GorgeGame.Works) { if (_game.Built(w.Id) || S.coins < w.Cost + S.debt.due + 30 || w.Needs != null && GorgeItems.Count(Me.basket, w.Needs) + GorgeItems.Count(S.chest, w.Needs) < 1) continue; foreach (var i in Go("bench")) yield return i; if (!Do("build", "bench", w.Id).Ok) Trouble.Add("cannot build " + w.Id); }
        }

        private IEnumerable<GorgeInput> Explore(float until)
        {
            var given = new HashSet<string>();
            while (S.clock < until && GorgeItems.Weight(Me.basket) < _game.Room - 3)
            {
                var next = S.finds.Where(f => !given.Contains(f.spot)).Select(f => _game.Place.Spot(f.spot)).Where(s => s.Layer <= 2).OrderBy(s => (s.At - Me.body.At).Length + (s.Layer == 1 ? 25f : 0f)).FirstOrDefault(); if (next == null) break;
                given.Add(next.Id); foreach (var i in Go(next.Id)) yield return i; if (Do("grab", next.Id).Ok) Finds++;
            }
            if (GorgeItems.Count(Me.basket, GorgeItems.Coffee) > 0) Do("drink");
        }

        // As deep as the day allows: every lever on the way, a few finds at every stop, and home again.
        private IEnumerable<GorgeInput> Dive(float until)
        {
            foreach (var stop in new[] { "lever3", "lever4", "leverMoon", "bell", "table" })
            {
                foreach (var i in Gates(_game.Place.Spot(stop).At)) yield return i; if (S.clock > until || new GorgeRoute(_game.Place, Variant, _game.Usable).Find(Me.body.At, _game.Place.Spot(stop).At) == null) break; var day = S.day; foreach (var i in Go(stop)) yield return i; if (S.day != day) yield break; var spot = _game.Place.Spot(stop); Deepest = Math.Max(Deepest, spot.Layer); if (spot.Kind == "lever") Do("lever", stop); else Do("read", stop);
                for (var n = 0; n < 2; n++) { var next = S.finds.Select(f => _game.Place.Spot(f.spot)).Where(s => s.Layer == spot.Layer && MathF.Abs(s.At.y - Me.body.y) < 1f && P3.Flat(s.At, Me.body.At) < 22f).OrderBy(s => P3.Flat(s.At, Me.body.At)).FirstOrDefault(); if (next == null) break; foreach (var i in Go(next.Id)) yield return i; if (Do("grab", next.Id).Ok) Finds++; else break; }
            }
            if (Deepest == 6 && _game.Place.LayerAt(Me.body.At) == 6 && Wish != null) { foreach (var i in Go("theRope")) yield return i; Do(Wish, "theRope"); yield return Still(); yield break; }
            if (GorgeItems.Count(Me.basket, GorgeItems.Coffee) > 0) Do("drink");
        }

        private IEnumerable<GorgeInput> Evening()
        {
            foreach (var i in Store()) yield return i; foreach (var i in Build()) yield return i; foreach (var i in Go("bed")) yield return i; Do("sleep", "bed");
        }

        // ---- the way ----

        /// <summary>Turns a mechanism to a place on its way, 0 to 1, and lets go of it unless told to stay. It rests when the breath is short.</summary>
        public IEnumerable<GorgeInput> Work(string grip, float to, bool stay = false, int patience = 30 * 90)
        {
            var g = _game.Place.Grip(grip); if (Me.body.mode != Mode.Grip) { if (g.On == null) foreach (var i in Go(g.At, grip)) yield return i; if (!Do("grip", grip).Ok) { Trouble.Add("cannot hold " + grip); yield break; } }
            var rests = false; var day = S.day; for (var t = 0; t < patience && Me.body.mode == Mode.Grip && S.day == day; t++)
            {
                var off = to - _game.Turned(grip); if (MathF.Abs(off) * g.Tall < .02f) break; rests = Rests(rests); yield return Hand(g, rests ? 0 : off > 0f ? 1 : -1);
            }
            if (!stay && Me.body.mode == Mode.Grip) { Do("letGo"); yield return Still(); }
        }
        /// <summary>One tick of a quiet hand. Way 0 holds.</summary>
        public GorgeInput Hand(Grip g, int way) { var (x, y) = GorgeHand.Steady(g, _game.GripOf(g.Id), way, Me.body.hy, GorgeGame.Tick); return new GorgeInput { seq = ++_seq, hx = x, hy = y, loosed = GorgeHand.Opens(g, _game.GripOf(g.Id), way), yaw = Me.body.yaw }; }

        /// <summary>Across the fog the way a person does it: haul the boat in if it lies elsewhere, untie it, row, throw the line and pull.</summary>
        public IEnumerable<GorgeInput> Cross(string boat, int to)
        {
            var from = 1 - to; var b = Me.body; var day = S.day; var car = _game.Place.Car(boat); var goal = GorgeRides.Dock(car, to); RideState ride() => _game.RideOf(boat); bool On() => S.day == day;
            for (var t = 0; ride().dock != from && On() && t < 30 * 180; t++) { if (b.mode == Mode.Walk && !Do("grip", GorgeRides.Rope(boat, from)).Ok) { yield return Still(); continue; } yield return Haul(); }
            if (!On()) yield break; if (b.mode == Mode.Grip) Do("letGo"); if (!Do("board", boat).Ok) { yield return Still(); yield break; }
            while (ride().boat.water > 20f && Do("bail").Ok) yield return Still(); Do("castOff"); var up = false;
            for (var t = 0; ride().dock < 0 && On() && t < 30 * 240; t++)
            {
                var hull = ride().boat; var near = _game.InReach(ride()) == to; var g = b.mode == Mode.Grip ? _game.Place.Grip(b.on) : null;
                if (g?.Kind == Grip.Line) { yield return Haul(); continue; }
                if (near && hull.velocity.Length < 1.6f) { if (g != null) Do("letGo"); Do("moor"); yield return Still(); continue; }
                if (g == null) { if (!Do("grip", boat + ".oarR").Ok) Do("moor"); yield return Still(); continue; }
                // Both hands go down closed and come up open. The one on the side that has to come round stays open.
                if (b.hy < -.7f) up = true; else if (b.hy > .7f) up = false; var y = Math.Clamp(b.hy + (up ? .15f : -.085f), -.8f, .8f); var way = GorgeRides.Course(_game.Place, hull.at, goal) - hull.at; var off = GorgeRides.Wrap(MathF.Atan2(way.x, way.z) - hull.yaw - hull.turn * .8f);
                var idle = up || near || b.breath < 12f; yield return new GorgeInput { seq = ++_seq, hx = .55f, hy = y, lx = -.55f, ly = y, loosed = idle || off < -.25f, left = !idle && off < .25f, yaw = b.yaw };
            }
            if (b.mode == Mode.Ride) Do("leave"); yield return Still();
        }
        // Hand over hand: down with a closed hand, up with an open one, and a short rest when the breath is low.
        private GorgeInput Haul()
        {
            var b = Me.body; var down = !b.loosed && b.hy > -.7f || b.hy > .7f; var y = Math.Clamp(b.hy + (down ? -.1f : .15f), -.8f, .8f); if (b.breath < 15f) { down = false; y = b.hy; } return new GorgeInput { seq = ++_seq, hy = y, ly = -y, loosed = !down, left = !down && b.breath >= 15f, yaw = b.yaw };
        }

        // Opens every gate that stands before a spot and can be reached, from the top down.
        private IEnumerable<GorgeInput> Gates(P3 to)
        {
            foreach (var t in _game.Place.Trials) { if (_game.Passed(t) || new GorgeRoute(_game.Place, Variant, _game.Usable).Find(Me.body.At, to) != null) continue; foreach (var level in _game.Place.Levels) foreach (var own in level.Trials) if (own.Id == t.Id) foreach (var i in level.Solve(this, t)) yield return i; }
        }

        /// <summary>Goes there, however often the way changes in the meantime.</summary>
        public IEnumerable<GorgeInput> Go(string spot) => Go(_game.Place.Spot(spot).At, spot);
        public IEnumerable<GorgeInput> Go(P3 goal, string spot)
        {
            var day = S.day;
            for (var tries = 0; tries < 60 && S.day == day; tries++)
            {
                if ((Me.body.At - goal).Length < 1.1f) yield break;
                var way = new GorgeRoute(_game.Place, Variant, _game.Usable).Find(Me.body.At, goal); if (way == null) { for (var t = 0; t < 30; t++) yield return Still(); continue; }
                var turned = string.Join(",", S.shifts.Select(s => s.now));
                foreach (var leg in way)
                {
                    var ok = false; foreach (var i in Take(leg, () => ok = true)) yield return i;
                    if (!ok || S.day != day || turned != string.Join(",", S.shifts.Select(s => s.now))) break;
                }
            }
            if (S.day == day && (Me.body.At - goal).Length >= 1.1f) Trouble.Add("no way to " + spot + " from " + Me.body.At);
        }

        // A lift with a weight stands at the other floor: a bag on the weight brings it up, and without one it comes down.
        private IEnumerable<GorgeInput> Fetch(Car car)
        {
            var from = Me.body.At; bool Here() { foreach (var c in S.cars) if (c.id == car.Id) return c.at == c.to && (car.Stops[c.to] - from).Length < 1.5f; return true; }
            if (Here()) yield break; if (_game.Place.Grip(GorgeCabin.Line(car.Id)) != null)
            {
                var stop = (car.Stops[0] - from).Length < (car.Stops[1] - from).Length ? 0 : 1; foreach (var i in Pour(car, stop, stop == 0 ? -1 : 1, 0f)) yield return i; if (Do("grip", GorgeCabin.Winch(car.Id, stop)).Ok) foreach (var i in Winds(car, stop)) yield return i; yield break;
            }
            foreach (var s in _game.Place.Spots) if (s.Kind == "sandbag" && s.Data == car.Id && MathF.Abs(s.At.y - from.y) < 1f)
            {
                foreach (var i in Go(s.At, s.Id)) yield return i; var up = from.y > car.Stops[0].y + 1f; for (var t = 0; t < 1200 && !Here(); t++) { if (t % 90 == 0) Do(up ? "bag" : "unbag", s.Id); yield return Still(); } foreach (var i in Go(from, car.Id)) yield return i; yield break;
            }
        }

        // As much water as this load needs, from the lever of this station, and back to where it stood.
        private IEnumerable<GorgeInput> Pour(Car car, int stop, int way, float load)
        {
            if (_game.Place.Grip(GorgeTank.Own(car.Id)) == null) yield break; var more = GorgeTank.Wants(_game, car.Id, way, load); if (more < .05f) yield break; var tank = _game.GripOf(way > 0 ? GorgeTank.Own(car.Id) : GorgeTank.Far(car.Id)); var want = tank.at + more; var from = Me.body.At; var valve = _game.Place.Grip(GorgeTank.Valve(car.Id, stop)); var day = S.day;
            foreach (var i in Go(valve.At, valve.Id)) yield return i; if (Do("grip", valve.Id).Ok) { for (var t = 0; t < 30 * 20 && tank.at < want && Me.body.mode == Mode.Grip && S.day == day; t++) yield return Hand(valve, 1); if (Me.body.mode == Mode.Grip) { Do("letGo"); yield return Still(); } } foreach (var i in Go(from, car.Id)) yield return i;
        }

        // Somebody who came up too fast never gets back to a full breath, so what counts is what there is to get.
        private bool Rests(bool rests) { var most = GorgeWalk.MostBreath(Me.body); return Me.body.breath < MathF.Min(18f, most * .35f) || rests && Me.body.breath <= MathF.Min(60f, most * .85f); }

        // Brings a cabin to a stop from inside it or with the winch, in the gear that its load asks for, and rests on the brake.
        private IEnumerable<GorgeInput> Winds(Car car, int stop)
        {
            var line = _game.Place.Grip(car.Grip); var way = stop == 0 ? -1 : 1; var rests = false; var day = S.day;
            if (Me.body.on == GorgeCabin.Crank(car.Id) && (_game.Hangs(line) * way < 0f && _game.Heavy(car.Id)) != S.Has(GorgeCabin.Low(car.Id))) Do("gear");
            for (var t = 0; t < 30 * 240 && Me.body.mode == Mode.Grip && S.day == day && MathF.Abs(_game.Turned(line.Id) - stop) * line.Tall > (t > 0 && MathF.Abs(_game.GripOf(line.Id).speed) < .4f ? GorgeCabin.Latch * .6f : 0f); t++) { rests = Rests(rests); var i = Still(); GorgeCabin.Drive(_game, Me.body, rests ? 0 : way, ref i); yield return i; }
            if (Me.body.mode == Mode.Grip) Do("letGo"); for (var t = 0; t < 45 && S.day == day && _game.Turned(line.Id) != stop; t++) yield return Still();
        }

        private IEnumerable<GorgeInput> Take(Leg leg, Action done)
        {
            var b = Me.body; var day = S.day;
            if (leg.Verb == "walk")
            {
                for (var t = 0; t < 45; t++)
                {
                    float dx = leg.To.x - b.x, dz = leg.To.z - b.z, far = MathF.Sqrt(dx * dx + dz * dz); if (far < .12f) { done(); yield break; }
                    var yaw = MathF.Atan2(dx, dz) * 180f / MathF.PI; yield return new GorgeInput { seq = ++_seq, mx = dx / far, mz = dz / far, yaw = yaw, run = Hurry }; if (S.day != day) yield break;
                }
                yield break;
            }
            if (leg.Verb == "pass") { if (Do("pass", leg.Target).Ok) done(); yield return Still(); yield break; }
            if (leg.Verb == "crank" && _game.Place.Grip(GorgeCabin.Line(leg.Target)) != null) { var car = _game.Place.Car(leg.Target); foreach (var i in Fetch(car)) yield return i; foreach (var i in Pour(car, 1 - leg.Way, leg.Way == 0 ? -1 : 1, GorgeCabin.Person + GorgeItems.Weight(Me.basket) / 90f)) yield return i; if (!Do("ride", car.Id).Ok) { yield return Still(); yield break; } if (!Do("grip", GorgeCabin.Crank(car.Id)).Ok) { Do("stepOff"); yield return Still(); yield break; } foreach (var i in Winds(car, leg.Way)) yield return i; if (b.mode == Mode.Ride) Do("stepOff"); if (b.mode == Mode.Walk && (b.At - leg.To).Length < .5f) done(); yield break; }
            if (leg.Verb == "crank") { var car = _game.Place.Car(leg.Target); foreach (var i in Fetch(car)) yield return i; if (!Do("ride", car.Id).Ok) { yield return Still(); yield break; } if (!Do("grip", car.Grip).Ok) { Do("stepOff"); yield return Still(); yield break; } foreach (var i in Work(car.Grip, leg.Way / (car.Stops.Length - 1f))) yield return i; if (b.mode == Mode.Ride) Do("stepOff"); if (b.mode == Mode.Walk && (b.At - leg.To).Length < .5f) done(); yield break; }
            if (leg.Verb == "ride" && _game.RideOf(leg.Target) != null) { foreach (var i in Cross(leg.Target, leg.Way)) yield return i; if (b.mode == Mode.Walk && (b.At - leg.To).Length < .5f) done(); yield break; }
            if (leg.Verb == "ride")
            {
                for (var t = 0; t < 30 * 60 && b.mode == Mode.Walk && S.day == day; t++) { if (t % 30 == 0) Do("ride", leg.Target, leg.Way.ToString()); yield return Still(); }
                for (var t = 0; t < 30 * 60 && b.mode == Mode.Ride && S.day == day; t++) yield return Still(); if ((b.At - leg.To).Length < .5f) done(); yield break;
            }
            // Before a climb it catches its breath, and on a ladder it stops to rest.
            for (var t = 0; t < 30 * 40 && leg.Way > 0 && (b.breath < 97f || b.strain > .25f) && S.day == day; t++) yield return Still();
            if (!Do("climb", leg.Target).Ok) { yield return Still(); yield break; }
            var ladder = _game.Place.Climb(leg.Target).Kind != "rope"; var resting = false; var slipped = false;
            for (var t = 0; t < 30 * 120 && b.mode == Mode.Climb && S.day == day; t++)
            {
                if (b.slipping && !slipped) { slipped = true; Slips++; } if (ladder && b.breath < 20f) resting = true; if (b.breath > MathF.Min(60f, GorgeWalk.MostBreath(b) * .85f)) resting = false;
                yield return new GorgeInput { seq = ++_seq, up = resting ? 0f : leg.Way, yaw = b.yaw };
            }
            if (b.mode == Mode.Walk && (b.At - leg.To).Length < .5f) done();
        }
    }
}
