using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybookFarm.Gorge
{
    /// <summary>One thing a player can do right here, for the line on the screen.</summary>
    public sealed class GorgeOffer { public string Verb, Target, Item, Why; public bool Ok => Why == null; }

    public sealed partial class GorgeGame
    {
        public const int DebtWhole = 2400, DebtEvery = 3, CoffeeWarm = 150, CanHolds = 6; public static int Instalment(int number) => 90 + 10 * Math.Min(number, 12);

        /// <summary>Does it, or says why not. Nothing else changes the game apart from time.</summary>
        public GorgeReply Do(string key, GorgeAct act)
        {
            var p = Find(key); if (p == null || !p.here) return GorgeReply.No("no.gone"); if (act == null || act.verb == null || act.n < 1 || act.n > 999) return GorgeReply.No("no.what"); if (act.item == "") act.item = null; if (act.target == "") act.target = null;
            var reply = Act(p, act, act.verb); if (reply.Ok) { Deed(p, act); Revision++; Tell("did", p, p.body.At, act.verb); } return reply;
        }

        private bool Near(PlayerState p, P3 at, float reach = Reach) => P3.Flat(p.body.At, at) < reach && MathF.Abs(p.body.y - at.y) < 1.2f;
        private Spot At(PlayerState p, string target, params string[] kinds) { var s = Place.Spot(target); return s != null && kinds.Contains(s.Kind) && Near(p, s.At) ? s : null; }

        private GorgeReply Act(PlayerState p, GorgeAct a, string verb)
        {
            var b = p.body;
            if (b.mode == Mode.Sleep) { if (verb != "wake") return GorgeReply.No("no.asleep"); Free(b); return GorgeReply.Yes(); }
            if (verb == "whistle") return b.mode == Mode.Climb ? GorgeReply.No("no.hands") : Whistle(p); if (b.mode == Mode.Air && verb != "climb") return GorgeReply.No("no.air");
            if (b.mode == Mode.Climb && verb != "eat" && verb != "drink") return GorgeReply.No("no.hands");
            if (b.mode == Mode.Led) { foreach (var level in Place.Levels) if (level.Act(this, p, a) is { } r) return r; return GorgeReply.No("no.hands"); }
            if (b.mode == Mode.Grip) { if (verb == "letGo") { LetGo(p); return GorgeReply.Yes(); } return GorgeReply.No("no.hands"); }
            if (b.mode == Mode.Ride)
            {
                if (verb == "leave" && RideOf(b.on)?.manual == true)
                    return (a.target == null || a.target == b.on) && StepOff(p) ? GorgeReply.Yes() : GorgeReply.No("no.boatDock");
                if (verb == "letGo" || verb == "stepOff") return StepOff(p) ? GorgeReply.Yes() : GorgeReply.No("no.riding");
                if (verb == "grip") return Board(p, a.target);
                if (verb != "eat" && verb != "drink") return GorgeReply.No("no.riding");
            }
            switch (verb)
            {
                case "sow": case "water": case "pick": return Field(p, a, verb);
                case "fill": if (At(p, a.target, "well") == null) return GorgeReply.No("no.far"); if (p.water >= CanHolds) return GorgeReply.No("no.canFull"); p.water = CanHolds; return GorgeReply.Yes();
                case "cook": return Cook(p, a);
                case "eat": return Eat(p, a.item);
                case "drink": if (GorgeItems.Count(p.basket, GorgeItems.Coffee) < 1) return GorgeReply.No("no.coffee"); GorgeItems.Add(p.basket, GorgeItems.Coffee, -1); b.warm = CoffeeWarm * (Met(Cook_) ? 2 : 1); b.breath = GorgeWalk.MostBreath(b); return GorgeReply.Yes("yes.warm");
                case "put": case "take": return Chest(p, a, verb == "put");
                case "sleep": return Sleep(p, a);
                case "buy": case "sell": return Trade(p, a, verb == "buy");
                case "pay": return Pay(p, a);
                case "grab": return Grab(p, a.target);
                case "grip": return Take(p, a.target);
                case "load": case "unload": case "send": return Hoist(p, a, verb);
                case "climb": return Climb(p, a.target);
                case "holdRope": return HoldRope(p, a.target);
                case "ride": return Ride(p, a);
                case "board": return BoardAtDock(p, a.target);
                case "callBoat": return Ride(p, a, callOnly: true);
                case "pass": return Pass(p, a.target);
                case "takeParcel": case "deliver": return Parcel(p, a, verb);
                case "read": return Read(p, a.target);
                case "answer": return Answer(p, a.target);
                case "lever": return Lever(p, a.target); case "feed": return Feed(p, a); case Cut: case Tug: return End(p, a, verb); case "build": return Build(p, a); case "job": return Job(p, a.target); case "name": return TakeName(p, a.target); case "talk": return Talk(p, a.target);
                case "dance": return Pose(p, 1); case "sit": return Pose(p, 2); case "mix": return Mix(p, a); case "swap": return Swap(p, a); case "dose": return Dose(p, a.item); case "chat": return Chat(p, a.target); case "gong": return Gong(p, a.target); case "heart": return Heart(p, a);
                default: foreach (var level in Place.Levels) if (level.Act(this, p, a) is { } reply) return reply; return GorgeReply.No("no.what");
            }
        }

        // ---- the farm ----

        private GorgeReply Field(PlayerState p, GorgeAct a, string verb)
        {
            if (At(p, a.target, "soil") == null) return GorgeReply.No("no.far"); var bed = State.beds.First(x => x.id == a.target); var crop = GorgeItems.Crops.FirstOrDefault(c => c.Id == bed.crop);
            if (verb == "sow")
            {
                if (crop != null) return GorgeReply.No("no.bedTaken"); var kind = GorgeItems.Crops.FirstOrDefault(c => c.Seed == a.item); if (kind == null) return GorgeReply.No("no.seed");
                if (!Spend(p, a.item)) return GorgeReply.No("no.seed"); bed.crop = kind.Id; bed.days = 0; return GorgeReply.Yes();
            }
            if (crop == null) return GorgeReply.No("no.empty");
            if (verb == "water") { if (bed.wet) return GorgeReply.No("no.wet"); if (bed.days >= crop.Days) return GorgeReply.No("no.ripe"); if (p.water < 1) return GorgeReply.No("no.canEmpty"); p.water--; bed.wet = true; return GorgeReply.Yes(); }
            if (bed.days < crop.Days) return GorgeReply.No("no.green"); if (!Fits(p.basket, crop.Id, crop.Yield)) return GorgeReply.No("no.heavy");
            GorgeItems.Add(p.basket, crop.Id, crop.Yield); bed.crop = null; bed.days = 0; bed.wet = false; return GorgeReply.Yes();
        }

        // At home the basket and the chest count as one.
        private bool Spend(PlayerState p, string id, int n = 1) { var own = GorgeItems.Count(p.basket, id); if (own + GorgeItems.Count(State.chest, id) < n) return false; var mine = Math.Min(own, n); GorgeItems.Add(p.basket, id, -mine); GorgeItems.Add(State.chest, id, mine - n); return true; }
        private int Got(PlayerState p, string id) => GorgeItems.Count(p.basket, id) + GorgeItems.Count(State.chest, id);

        private GorgeReply Cook(PlayerState p, GorgeAct a)
        {
            if (At(p, a.target, "stove") == null) return GorgeReply.No("no.far"); var dish = GorgeItems.Dishes.FirstOrDefault(d => d.Id == a.item); if (dish == null) return GorgeReply.No("no.dish");
            if (dish.Needs.Any(n => Got(p, n.id) < n.n)) return GorgeReply.No("no.needs"); foreach (var n in dish.Needs) Spend(p, n.id, n.n);
            GorgeItems.Add(Fits(p.basket, dish.Id) ? p.basket : State.chest, dish.Id); return GorgeReply.Yes();
        }

        private GorgeReply Eat(PlayerState p, string item)
        {
            var kind = GorgeItems.Of(item)?.Kind; if (kind != "food" && kind != "crop" || GorgeItems.Count(p.basket, item) < 1) return GorgeReply.No("no.food");
            GorgeItems.Add(p.basket, item, -1); p.fed = true; p.body.breath = MathF.Min(GorgeWalk.MostBreath(p.body), p.body.breath + 50f); return GorgeReply.Yes("yes.fed");
        }

        private GorgeReply Chest(PlayerState p, GorgeAct a, bool put)
        {
            if (At(p, a.target, "chest") == null) return GorgeReply.No("no.far"); var from = put ? p.basket : State.chest; if (GorgeItems.Of(a.item)?.Kind == "parcel") return GorgeReply.No("no.parcel");
            if (GorgeItems.Of(a.item) == null || GorgeItems.Count(from, a.item) < a.n) return GorgeReply.No("no.have"); if (!put && !Fits(p.basket, a.item, a.n)) return GorgeReply.No("no.heavy");
            GorgeItems.Add(from, a.item, -a.n); GorgeItems.Add(put ? State.chest : p.basket, a.item, a.n); return GorgeReply.Yes();
        }

        private GorgeReply Sleep(PlayerState p, GorgeAct a) { if (At(p, a.target, "bed", "tent", "refuge") is not { } s) return GorgeReply.No("no.far"); if (s.Kind == "refuge" && Refuge(s.Id) == null) return GorgeReply.No("no.refuge"); if (s.Kind == "tent") foreach (var f in State.foes) if (f.of == p.key && f.act != "dance") return GorgeReply.No("no.hunted"); p.camp = s.Kind == "tent" ? s.Id : null; if (s.Kind != "tent") p.rest = s.Kind == "refuge" ? s.Id : null; p.body.pose = 0; p.body.mode = Mode.Sleep; TrySleep(); return GorgeReply.Yes(p.body.mode == Mode.Sleep ? "yes.wait" : ""); }

        // ---- the town ----

        /// <summary>What the shop pays. Two missed instalments in a row and the word gets around.</summary>
        public int Price(string item) { var d = GorgeItems.Of(item); if (d == null) return 0; var price = item == Wanted ? d.Price * 3 / 2 : d.Price; return State.debt.missed >= 2 ? price * 8 / 10 : price; }

        /// <summary>What the canteen by the dance floor pays. Nobody there has seen a tomato for years.</summary>
        public int Canteen(string item) => Meal(item) ? GorgeItems.Of(item).Price * 2 : 0;

        private GorgeReply Trade(PlayerState p, GorgeAct a, bool buy)
        {
            var d = GorgeItems.Of(a.item); if (At(p, a.target, "shop", "cafe", "canteen") is not { } spot) return GorgeReply.No("no.far"); if (d == null) return GorgeReply.No("no.what");
            if (spot.Kind == "canteen") { if (Quiet) return GorgeReply.No("no.quietNow"); if (buy) return d.Id != Wax ? GorgeReply.No("no.stock") : Buy(p, Wax, a.n, 6); if (!Meal(d.Id)) return GorgeReply.No("no.onlyFood"); if (GorgeItems.Count(p.basket, d.Id) < a.n) return GorgeReply.No("no.have"); GorgeItems.Add(p.basket, d.Id, -a.n); Earn(Canteen(d.Id) * a.n); return GorgeReply.Yes(); }
            if (spot.Kind == "cafe") { if (!buy || d.Id != GorgeItems.Coffee) return GorgeReply.No("no.cafe"); return Buy(p, d.Id, a.n, 9); }
            if (buy) return d.Cost < 1 ? GorgeReply.No("no.stock") : Buy(p, d.Id, a.n, d.Cost);
            if (Price(d.Id) < 1) return GorgeReply.No("no.buyer"); if (GorgeItems.Count(p.basket, d.Id) < a.n) return GorgeReply.No("no.have"); GorgeItems.Add(p.basket, d.Id, -a.n); Earn(Price(d.Id) * a.n); return GorgeReply.Yes();
        }

        private GorgeReply Buy(PlayerState p, string id, int n, int cost) { if (State.coins < cost * n) return GorgeReply.No("no.coins"); if (!Fits(p.basket, id, n)) return GorgeReply.No("no.heavy"); State.coins -= cost * n; GorgeItems.Add(p.basket, id, n); return GorgeReply.Yes(); }
        private void Earn(int coins) { State.coins = Math.Min(999999, State.coins + coins); }

        private GorgeReply Pay(PlayerState p, GorgeAct a)
        {
            if (At(p, a.target, "lender") == null) return GorgeReply.No("no.far"); var d = State.debt; if (d.left < 1) return GorgeReply.No("no.debt"); var n = Math.Min(a.n, d.left); if (State.coins < n) return GorgeReply.No("no.coins");
            State.coins -= n; d.left -= n; d.due = Math.Max(0, d.due - n); if (d.left == 0) { d.due = 0; State.Flag("free"); } if (d.due == 0) d.missed = 0; return GorgeReply.Yes(d.left == 0 ? "yes.free" : d.due == 0 ? "yes.paid" : "yes.part");
        }

        // Every third evening the instalment falls due. What is missing costs a tenth more and stays on the next one.
        private void Evening()
        {
            var d = State.debt; if (d.left < 1 || State.day < d.day) return; var fee = (d.due + 9) / 10; if (d.due > 0) { d.left += fee; d.due += fee; d.missed++; Tell("missed", null, default); }
            d.day += DebtEvery; d.due = Math.Min(d.left, d.due + Instalment(d.day / DebtEvery));
        }

        private GorgeReply Parcel(PlayerState p, GorgeAct a, string verb)
        {
            if (verb == "takeParcel")
            {
                if (At(p, a.target, "depot") == null) return GorgeReply.No("no.far"); if (State.clock > 21 * 60f) return GorgeReply.No("no.closed"); var next = State.parcels.FirstOrDefault(x => x.by == null && (a.item == null || x.id == a.item)); if (next == null) return GorgeReply.No("no.parcels");
                if (!Fits(p.basket, GorgeItems.Parcel)) return GorgeReply.No("no.heavy"); next.by = p.key; GorgeItems.Add(p.basket, GorgeItems.Parcel); return GorgeReply.Yes("yes.parcel");
            }
            if (At(p, a.target, "house") == null) return GorgeReply.No("no.far"); if (State.hunt.by == p.key && State.hunt.to == a.target) return Delivered(p); var mine = State.parcels.FirstOrDefault(x => x.by == p.key && x.to == a.target); if (mine == null) return GorgeReply.No("no.address");
            State.parcels.Remove(mine); GorgeItems.Add(p.basket, GorgeItems.Parcel, -1); Earn((mine.left > 0f ? mine.pay * 14 / 10 : mine.pay * 6 / 10) * (Met(Postman) ? 5 : 4) / 4); return GorgeReply.Yes(mine.left > 0f ? "yes.onTime" : "yes.late");
        }

        // ---- down ----

        private GorgeReply Grab(PlayerState p, string target)
        {
            if (At(p, target, "find") == null) return GorgeReply.No("no.far"); var f = State.finds.FirstOrDefault(x => x.spot == target); if (f == null) return GorgeReply.No("no.empty"); if (!Fits(p.basket, f.item)) return GorgeReply.No("no.heavy");
            State.finds.Remove(f); GorgeItems.Add(p.basket, f.item); return GorgeReply.Yes("got." + f.item);
        }

        /// <summary>The chance that a thing is missing when the hoist arrives. Nobody dares while a friend waits at the top.</summary>
        public float Risk(string hoist) => Here.Any(o => P3.Flat(o.body.At, Place.Spot("hoist0").At) < 6f && o.body.y > -1f) ? 0f : MathF.Min(.6f, .10f * GorgePlace.LayerAt(Place.Spot(hoist).At.y)) * (Built("window") ? .5f : 1f);

        private GorgeReply Hoist(PlayerState p, GorgeAct a, string verb)
        {
            if (At(p, a.target, "hoist") == null) return GorgeReply.No("no.far"); var h = State.hoists.First(x => x.id == a.target); if (h.left > 0f) return GorgeReply.No("no.hoistAway");
            if (verb == "send") { if (h.load.Count == 0) return GorgeReply.No("no.hoistEmpty"); h.taken = State.Chance() < Risk(h.id); h.left = 10f - Place.Spot(h.id).At.y / 1.2f; return GorgeReply.Yes("yes.sent"); }
            var from = verb == "load" ? p.basket : h.load; var to = verb == "load" ? h.load : p.basket; if (GorgeItems.Of(a.item)?.Kind == "parcel") return GorgeReply.No("no.parcel"); if (GorgeItems.Of(a.item) == null || GorgeItems.Count(from, a.item) < a.n) return GorgeReply.No("no.have"); if (!Fits(to, a.item, a.n)) return GorgeReply.No("no.heavy");
            GorgeItems.Add(from, a.item, -a.n); GorgeItems.Add(to, a.item, a.n); return GorgeReply.Yes();
        }

        private GorgeReply Climb(PlayerState p, string target)
        {
            var c = Place.Climb(target); if (c == null) return GorgeReply.No("no.what"); if (!Unlocked(c.Gate)) return GorgeReply.No(Locked(c.Gate)); if (Here.Count(o => o != p && o.body.mode == Mode.Climb && o.body.on == target) > 1) return GorgeReply.No("no.ropeFull");
            if (p.body.breath < 15f) return GorgeReply.No("no.breath"); if (!GorgeWalk.Hold(Ground, p.body, c) && !GorgeAir.Catch(Ground, p.body, c)) return GorgeReply.No("no.far"); p.holding = null; return GorgeReply.Yes();
        }

        private GorgeReply HoldRope(PlayerState p, string target)
        {
            if (p.holding == target && target != null) { p.holding = null; return GorgeReply.Yes(); } var c = Place.Climb(target); if (c == null || !Near(p, c.Head, GorgeWalk.Reach) || !Ground.There(c.Shift, c.Variant)) return GorgeReply.No("no.far"); p.holding = target; return GorgeReply.Yes("yes.holding");
        }

        private int StopNear(PlayerState p, Car car)
        {
            var stop = -1;
            for (var i = 0; i < car.Stops.Length; i++) if (Near(p, car.Stops[i])) stop = i;
            return stop;
        }

        private GorgeReply BoardAtDock(PlayerState p, string target)
        {
            var car = Place.Car(target);
            if (car == null || RideOf(car.Id) == null) return GorgeReply.No("no.what");
            if (!Open(car.Id)) return GorgeReply.No(Shut(car.Id));
            var stop = StopNear(p, car);
            if (stop < 0) return GorgeReply.No("no.far");
            return BoardBoat(p, car, stop) ? GorgeReply.Yes("yes.aboard") : GorgeReply.No("no.boatAway");
        }

        private bool BoatOccupied(string car) => Here.Any(o =>
            o.body.mode == Mode.Ride && o.body.on == car || o.body.mode == Mode.Grip && Place.Grip(o.body.on)?.On == car);

        private GorgeReply Ride(PlayerState p, GorgeAct a, bool callOnly = false)
        {
            var car = Place.Car(a.target);
            if (car == null) return GorgeReply.No("no.what");
            var boat = RideOf(car.Id);
            if (callOnly && boat == null) return GorgeReply.No("no.what");
            if (!Open(car.Id)) return GorgeReply.No(Shut(car.Id));
            var stop = StopNear(p, car);
            if (stop < 0) return GorgeReply.No("no.far");

            var c = State.cars.First(x => x.id == car.Id);
            if (boat != null && (c.at != c.to || BoatOccupied(car.Id) || boat.manual && boat.dock < 0))
                return GorgeReply.No("no.boatAway");
            if (callOnly && c.at == stop) return GorgeReply.No("no.boatHere");
            if (boat != null) boat.manual = false;
            if (car.Grip != null) { if (c.at != stop) return GorgeReply.No("no.carAway"); Free(p.body); p.body.mode = Mode.Ride; p.body.on = car.Id; p.holding = null; return GorgeReply.Yes("yes.aboard"); }
            if (c.at != c.to) return GorgeReply.No("no.carBusy");
            if (c.at != stop) { c.to = stop; return GorgeReply.Yes(boat != null ? "yes.boatComes" : "yes.carComes"); }
            var to = stop + 1 < car.Stops.Length ? stop + 1 : 0; if (a.item != null && int.TryParse(a.item, out var wish) && wish >= 0 && wish < car.Stops.Length && wish != stop) to = wish;
            foreach (var o in Here) if (o == p || Near(o, car.Stops[stop], 1.1f) && o.body.mode == Mode.Walk) { Free(o.body); o.body.mode = Mode.Ride; o.body.on = car.Id; o.holding = null; } c.to = to; return GorgeReply.Yes();
        }

        private GorgeReply Pass(PlayerState p, string target)
        {
            if (At(p, target, "door") is not { } door) return GorgeReply.No("no.far"); var to = Place.Spot("door" + GorgeMap.DoorTo(int.Parse(door.Data), Variant("doors"))); var b = p.body; var up = to.At.y - b.y;
            b.At = to.At; p.holding = null; if (b.y < p.deepest) p.deepest = b.y; for (var left = up; left > 0f; left -= 1f) GorgeToll.Step(b, to.At.y - left + .5f, MathF.Min(1f, left), false, 0f); return GorgeReply.Yes("yes.door"); // the way up costs the same through a door
        }

        // ---- what can be done here ----

        /// <summary>The nearest thing within reach. The screen shows it; the rules decide again when it is chosen.</summary>
        public GorgeOffer Offer(string key)
        {
            var p = Find(key); if (p == null) return null; var b = p.body; if (b.mode == Mode.Sleep) return new GorgeOffer { Verb = "wake" }; if (b.mode == Mode.Air) { foreach (var c in Place.Climbs) if (Ground.There(c.Shift, c.Variant) && b.y > c.Foot.y && b.y < c.Head.y && P3.Flat(P3.Between(c.Foot, c.Head, (b.y - c.Foot.y) / c.Tall), b.At) < GorgeWalk.Reach) return new GorgeOffer { Verb = "catch", Target = c.Id, Why = b.breath < 15f ? "no.breath" : null }; return null; } if (b.mode == Mode.Grip) return new GorgeOffer { Verb = "letGo", Target = b.on }; if (b.mode == Mode.Ride) return RideOffer(p); if (b.mode != Mode.Walk) return null;
            // Asked thirty times a second about everything on the map: only what is near may cost memory.
            GorgeOffer best = null; var near = Reach; bool Close(P3 at, float reach) => Near(p, at, MathF.Min(near, reach)); void Take(P3 at, GorgeOffer o) { if (o == null) return; near = P3.Flat(b.At, at); best = o; }
            foreach (var s in Place.Spots) if (Close(s.At, Reach)) Take(s.At, OfferAt(p, s));
            foreach (var c in Place.Climbs) if (Ground.There(c.Shift, c.Variant)) { if (Close(c.Foot, GorgeWalk.Reach)) Take(c.Foot, new GorgeOffer { Verb = "climb", Target = c.Id, Why = Unlocked(c.Gate) ? null : Locked(c.Gate) }); if (Close(c.Head, GorgeWalk.Reach)) Take(c.Head, new GorgeOffer { Verb = Hanging(p, c.Id) ? "holdRope" : "climb", Target = c.Id, Why = Unlocked(c.Gate) ? null : Locked(c.Gate) }); }
            foreach (var g in Place.Grips) if (g.On == null && Close(g.At, Reach)) Take(g.At, new GorgeOffer { Verb = "grip", Target = g.Id, Why = !Unlocked(g.Gate) ? Locked(g.Gate) : HandsOn(g.Id) >= g.Hands ? "no.gripFull" : null });
            foreach (var car in Place.Cars)
                for (int stop = 0; stop < car.Stops.Length; stop++)
                    if (Close(car.Stops[stop], Reach)) Take(car.Stops[stop], DockOffer(car, stop));
            return best;
        }

        private GorgeOffer RideOffer(PlayerState p)
        {
            var car = p.body.on;
            var boat = RideOf(car);
            foreach (var grip in Place.Grips)
            {
                if (grip.On != car || HandsOn(grip.Id) >= grip.Hands) continue;
                if (grip.Kind == Grip.Oar && (boat?.manual != true || grip.Twin == null)) continue;
                return new GorgeOffer { Verb = "grip", Target = grip.Id };
            }
            if (boat?.manual == true)
                return boat.dock >= 0 ? new GorgeOffer { Verb = "leave", Target = car } : null;
            return Place.Car(car)?.Grip != null ? new GorgeOffer { Verb = "stepOff", Target = car } : null;
        }

        private GorgeOffer DockOffer(Car car, int stop)
        {
            var locked = Open(car.Id) ? null : Shut(car.Id);
            var boat = RideOf(car.Id);
            if (boat == null) return new GorgeOffer { Verb = "ride", Target = car.Id, Why = locked };

            var c = State.cars.First(x => x.id == car.Id);
            var dock = boat.manual ? boat.dock : c.at == c.to ? c.to : -1;
            if (locked != null || dock == stop) return new GorgeOffer { Verb = "board", Target = car.Id, Why = locked };
            if (dock >= 0 && !BoatOccupied(car.Id)) return new GorgeOffer { Verb = "callBoat", Target = car.Id };
            return new GorgeOffer { Verb = "board", Target = car.Id, Why = "no.boatAway" };
        }

        private bool Hanging(PlayerState but, string climb) { foreach (var o in State.players) if (o.here && o != but && o.body.mode == Mode.Climb && o.body.on == climb) return true; return false; }

        private GorgeOffer OfferAt(PlayerState p, Spot s)
        {
            GorgeOffer O(string verb, string why = null, string item = null) => new GorgeOffer { Verb = verb, Target = s.Id, Why = why, Item = item };
            switch (s.Kind)
            {
                case "soil":
                    var bed = State.beds.First(x => x.id == s.Id); var crop = GorgeItems.Crops.FirstOrDefault(c => c.Id == bed.crop);
                    if (crop == null) { var seed = GorgeItems.Crops.Select(c => c.Seed).FirstOrDefault(i => Got(p, i) > 0); return O("sow", seed == null ? "no.seed" : null, seed); }
                    return bed.days >= crop.Days ? O("pick", Fits(p.basket, crop.Id, crop.Yield) ? null : "no.heavy") : bed.wet ? null : O("water", p.water < 1 ? "no.canEmpty" : null);
                case "well": return p.water >= CanHolds ? null : O("fill"); case "stove": return O("cook"); case "bed": return O("sleep"); case "refuge": return Refuge(s.Id) == null ? null : O("sleep"); case "chest": return O("chest"); case "shop": return O("shop"); case "cafe": return O("buy", null, GorgeItems.Coffee);
                case "lender": return State.debt.left < 1 ? null : O("pay"); case "depot": return State.parcels.Any(x => x.by == null) ? O("takeParcel") : null; case "house": return State.parcels.Any(x => x.by == p.key && x.to == s.Id) || State.hunt.by == p.key && State.hunt.to == s.Id ? O("deliver") : null; case "bench": return O("bench"); case "fixer": return State.hunt.to == null || State.hunt.by != null ? null : O("job", Fits(p.basket, GorgeItems.Box) ? null : "no.heavy");
                case "find": var f = State.finds.FirstOrDefault(x => x.spot == s.Id); return f == null ? null : O("grab", Fits(p.basket, f.item) ? null : "no.heavy", f.item);
                case "hoist": return O("hoist", State.hoists.First(x => x.id == s.Id).left > 0f ? "no.hoistAway" : null); case "door": return O("pass"); case "notes": return Waiting(s.Id) == null ? null : O("read"); case "phone": return O("answer"); case "lever": return State.Has("on." + s.Data) ? null : O("lever"); case "rope": return Ending != null ? null : O("rope");
                case "desk": return Quiet ? null : O("desk"); case "canteen": return Quiet ? null : O("canteen"); case "milkman": return Quiet ? null : O("milkman"); case "tent": return O("sleep"); case "raver": return O("chat"); case "heart": return Quiet || Tuned ? null : O("heart"); case "gong": if (State.Has("giant") || Quiet) return null; foreach (var x in State.foes) if (x.kind == Giant) return null; return O("gong");
                case "name": return Hangs(s.Data) ? O("name") : null; case "neighbour": return Back(s.Data) ? O("talk") : null; case "mimic": if (State.voices.First(v => v.id == s.Id).quiet) return null; var meal = Cheapest(p); return O("feed", meal == null ? "no.foodForIt" : null, meal); default: foreach (var level in Place.Levels) if (level.Offer(this, p, s) is { } own) return own; return null;
            }
        }
    }
}
