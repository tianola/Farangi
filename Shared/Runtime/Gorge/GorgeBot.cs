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
        private GorgeReply Do(string verb, string target = null, string item = null, int n = 1) => _do(new GorgeAct { verb = verb, target = target, item = item, n = n });
        // Whoever waits with a closed box keeps an eye on the one behind.
        private GorgeInput Still() => new GorgeInput { seq = ++_seq, yaw = S.hunt.on && S.hunt.by == _key ? MathF.Atan2(S.hunt.at.x - Me.body.x, S.hunt.at.z - Me.body.z) * 180f / MathF.PI : Me.body.yaw };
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
            var saving = S.day >= S.debt.day ? S.debt.due : 0; var turn = 0;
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
            foreach (var stop in new[] { "lever3", "lever4", "bell", "table" })
            {
                if (S.clock > until || new GorgeRoute(_game.Place, Variant, _game.Open).Find(Me.body.At, _game.Place.Spot(stop).At) == null) break; var day = S.day; foreach (var i in Go(stop)) yield return i; if (S.day != day) yield break; var spot = _game.Place.Spot(stop); Deepest = Math.Max(Deepest, spot.Layer); if (spot.Kind == "lever") Do("lever", stop); else Do("read", stop);
                for (var n = 0; n < 2; n++) { var next = S.finds.Select(f => _game.Place.Spot(f.spot)).Where(s => s.Layer == spot.Layer && MathF.Abs(s.At.y - Me.body.y) < 1f && P3.Flat(s.At, Me.body.At) < 22f).OrderBy(s => P3.Flat(s.At, Me.body.At)).FirstOrDefault(); if (next == null) break; foreach (var i in Go(next.Id)) yield return i; if (Do("grab", next.Id).Ok) Finds++; else break; }
            }
            if (Deepest == 6 && GorgePlace.LayerAt(Me.body.y) == 6 && Wish != null) { foreach (var i in Go("theRope")) yield return i; Do(Wish, "theRope"); yield return Still(); yield break; }
            if (GorgeItems.Count(Me.basket, GorgeItems.Coffee) > 0) Do("drink");
        }

        private IEnumerable<GorgeInput> Evening()
        {
            foreach (var i in Store()) yield return i; foreach (var i in Build()) yield return i; foreach (var i in Go("bed")) yield return i; Do("sleep", "bed");
        }

        // ---- the way ----

        /// <summary>Goes there, however often the way changes in the meantime.</summary>
        public IEnumerable<GorgeInput> Go(string spot)
        {
            var goal = _game.Place.Spot(spot).At; var day = S.day;
            for (var tries = 0; tries < 60 && S.day == day; tries++)
            {
                if ((Me.body.At - goal).Length < 1.1f) yield break;
                var way = new GorgeRoute(_game.Place, Variant, _game.Open).Find(Me.body.At, goal); if (way == null) { for (var t = 0; t < 30; t++) yield return Still(); continue; }
                var turned = string.Join(",", S.shifts.Select(s => s.now));
                foreach (var leg in way)
                {
                    var ok = false; foreach (var i in Take(leg, () => ok = true)) yield return i;
                    if (!ok || S.day != day || turned != string.Join(",", S.shifts.Select(s => s.now))) break;
                }
            }
            if (S.day == day && (Me.body.At - goal).Length >= 1.1f) Trouble.Add("no way to " + spot + " from " + Me.body.At);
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
                if (b.slipping && !slipped) { slipped = true; Slips++; } if (ladder && b.breath < 20f) resting = true; if (b.breath > 60f) resting = false;
                yield return new GorgeInput { seq = ++_seq, up = resting ? 0f : leg.Way, yaw = b.yaw };
            }
            if (b.mode == Mode.Walk && (b.At - leg.To).Length < .5f) done();
        }
    }
}
