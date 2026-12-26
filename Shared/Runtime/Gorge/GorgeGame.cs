using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The rules, without a look and without a network. A phone runs this alone, a host runs the same for friends.
    /// Every rule checks first and changes afterwards, so a refusal never leaves a trace.
    /// </summary>
    public sealed partial class GorgeGame
    {
        public const float Tick = 1f / 30f, Morning = 6 * 60f, Night = 26 * 60f, Reach = 1.7f; public const int Most = 4; public const float MoonGate = -160f, FogTop = -168.6f; // nobody falls past the moon before it comes down, and nobody through the fog
        public readonly GorgePlace Place; public readonly GorgeGround Ground; public GorgeState State { get; private set; }
        public readonly List<GorgeEvent> Events = new List<GorgeEvent>();
        /// <summary>Goes up with everything except bodies, cars and glances, so a host knows when to send the rest.</summary>
        public int Revision { get; private set; }
        private readonly Dictionary<string, Queue<GorgeInput>> _inputs = new Dictionary<string, Queue<GorgeInput>>(); private readonly Dictionary<string, GorgeInput> _last = new Dictionary<string, GorgeInput>();

        public GorgeGame(GorgeState state, GorgePlace place = null)
        {
            State = state ?? throw new ArgumentNullException(nameof(state)); Place = place ?? GorgeMap.Place; Ground = new GorgeGround(Place, Variant) { Bottom = () => State.Has("on.moon") ? FogTop : MoonGate, Flying = () => Met(Tailor), Blowing = () => State.wind }; foreach (var p in State.players) p.here = false; Mend();
        }

        public static GorgeState Fresh(uint seed)
        {
            var s = new GorgeState { dice = seed == 0 ? 1 : seed, coins = 30, debt = new DebtState { left = DebtWhole, due = Instalment(1), day = DebtEvery } };
            GorgeItems.Add(s.chest, "seedOnion", 8); GorgeItems.Add(s.chest, "onion", 3); GorgeItems.Add(s.chest, GorgeItems.Beans, 2);
            var g = new GorgeGame(s); g.Dawn(); return g.State;
        }

        // Adds what a newer map has and an older save does not know, and drops what is gone.
        private void Mend()
        {
            var s = State; Words();
            foreach (var p in Place.Kind("soil")) if (s.beds.All(b => b.id != p.Id)) s.beds.Add(new BedState { id = p.Id });
            foreach (var p in Place.Kind("hoist")) if (s.hoists.All(h => h.id != p.Id)) s.hoists.Add(new HoistState { id = p.Id });
            foreach (var c in Place.Cars) if (s.cars.All(x => x.id != c.Id)) s.cars.Add(new CarState { id = c.Id });
            foreach (var c in Place.People) if (s.people.All(x => x.id != c.Id)) s.people.Add(new PersonState { id = c.Id });
            foreach (var c in Place.Shifts) if (s.shifts.All(x => x.id != c.Id)) s.shifts.Add(new ShiftState { id = c.Id });
            foreach (var v in Place.Kind("mimic")) if (s.voices.All(x => x.id != v.Id)) s.voices.Add(new VoiceState { id = v.Id }); s.voices.RemoveAll(v => Place.Spot(v.id) == null); s.other.on = false; s.other.of = null;
            s.beds.RemoveAll(b => Place.Spot(b.id) == null); s.hoists.RemoveAll(h => Place.Spot(h.id) == null); s.cars.RemoveAll(c => Place.Car(c.id) == null); s.finds.RemoveAll(f => Place.Spot(f.spot) == null); s.parcels.RemoveAll(f => Place.Spot(f.to) == null);
            s.people.RemoveAll(x => Place.People.All(p => p.Id != x.id)); s.shifts.RemoveAll(x => Place.Shifts.All(p => p.Id != x.id));
            if (s.hunt.by != null) { s.hunt.on = false; s.hunt.wait = HuntLead; } // the steps are not kept in a save, so he begins again
            foreach (var p in s.players)
            {
                if (p.body.loss == null || p.body.loss.Length != Sense.Count) { var old = p.body.loss ?? new float[0]; p.body.loss = new float[Sense.Count]; Array.Copy(old, p.body.loss, Math.Min(old.Length, Sense.Count)); }
                if (p.body.mode == Mode.Air) { p.body.At = p.body.leap; Free(p.body); }
                if (p.body.mode == Mode.Climb && Place.Climb(p.body.on) == null || p.body.mode == Mode.Ride && Place.Car(p.body.on) == null || p.body.mode == Mode.Walk && !Ground.Stand(p.body.x, p.body.y, p.body.z, out _)) Home(p);
            }
        }

        // Unity writes an absent word as an empty one.
        private void Words()
        {
            string Some(string text) => string.IsNullOrEmpty(text) ? null : text; foreach (var b in State.beds) b.crop = Some(b.crop); foreach (var x in State.parcels) x.by = Some(x.by); foreach (var p in State.players) { p.holding = Some(p.holding); p.body.on = Some(p.body.on); }
            State.voices ??= new List<VoiceState>(); State.other ??= new DoubleState(); State.other.kept ??= new List<Stack>(); State.other.of = Some(State.other.of); State.hunt ??= new HuntState(); State.wanted = Some(State.wanted); State.hunt.by = Some(State.hunt.by); State.hunt.to = Some(State.hunt.to);
        }

        /// <summary>A guest takes over what the host says, whole.</summary>
        public void Replace(GorgeState state) { State = state ?? throw new ArgumentNullException(nameof(state)); Words(); Revision++; }

        /// <summary>A guest's guess at what the host will make of an input. It moves the body and nothing else.</summary>
        public void Foresee(PlayerState p, GorgeInput input)
        {
            var b = p.body; if (b.mode != Mode.Walk && b.mode != Mode.Climb && b.mode != Mode.Air) return; var held = b.mode == Mode.Climb && Here.Any(o => o != p && o.holding == b.on); var up = GorgeWalk.Step(Ground, b, input, GorgeItems.Weight(p.basket), held, Tick);
            GorgeToll.Step(b, b.y, up, b.mode == Mode.Walk && MathF.Abs(input.mx) + MathF.Abs(input.mz) < .05f, Tick); if (b.slipping && b.mode == Mode.Walk) { b.slipping = false; b.slid = 0f; }
        }

        private int Variant(string shift) { foreach (var s in State.shifts) if (s.id == shift) return s.now; return 0; }
        private void Tell(string kind, PlayerState who, P3 at, string key = null) => Events.Add(new GorgeEvent { kind = kind, who = who?.key, at = at, key = key });

        // ---- who is here ----

        public IEnumerable<PlayerState> Here => State.players.Where(p => p.here);
        public PlayerState Find(string key) => State.players.FirstOrDefault(p => p.key == key);

        public GorgeReply Join(string key, string name)
        {
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(name)) return GorgeReply.No("no.name"); name = name.Trim(); if (name.Length > 16) name = name.Substring(0, 16);
            var p = Find(key); if (p != null && p.here) return GorgeReply.No("no.here"); if (Here.Count() >= Most) return GorgeReply.No("no.full");
            if (p == null) { p = new PlayerState { key = key, name = name }; p.body.loose = Ending == Cut; p.body.coat = Built("coat"); Home(p); State.players.Add(p); } if (p.body.mode == Mode.Walk && !Ground.Stand(p.body.x, p.body.y, p.body.z, out _)) Home(p); p.name = name; p.here = true; _inputs[key] = new Queue<GorgeInput>(); Revision++; Tell("join", p, p.body.At); return GorgeReply.Yes();
        }

        // Somebody who leaves in the middle of a rope or a ride is found on firm ground again.
        public void Leave(string key)
        {
            var p = Find(key); if (p == null || !p.here) return; p.here = false; p.holding = null; _inputs.Remove(key); _last.Remove(key); var b = p.body;
            if (b.mode == Mode.Climb) { b.At = Place.Climb(b.on).Foot; Free(b); } else if (b.mode == Mode.Ride) { var c = Place.Car(b.on); b.At = c.Stops[State.cars.First(x => x.id == c.Id).to]; Free(b); } else if (b.mode == Mode.Sleep) Free(b); else if (b.mode == Mode.Air) { b.At = b.leap; Free(b); }
            foreach (var parcel in State.parcels.Where(x => x.by == key)) { parcel.by = null; parcel.left = Allowed(Place.Spot(parcel.to)); GorgeItems.Add(p.basket, GorgeItems.Parcel, -1); } if (State.hunt.by == key) Drop(p); Revision++; Tell("leave", p, b.At); TrySleep();
        }

        private static void Free(Body b) { GorgeAir.Rest(b); b.slipping = false; b.slid = 0f; b.along = 0f; }
        private void Home(PlayerState p) { Free(p.body); var bed = Place.Spot("bed").At; p.body.At = bed; p.body.yaw = 0f; p.holding = null; }

        // ---- time ----

        public void Input(string key, GorgeInput input) { if (!_inputs.TryGetValue(key, out var q)) return; if (float.IsNaN(input.mx + input.mz + input.up + input.yaw + input.pitch) || float.IsInfinity(input.mx + input.mz + input.up + input.yaw + input.pitch)) return; if (q.Count < 12) q.Enqueue(input); }

        /// <summary>One thirtieth of a second.</summary>
        public void Step()
        {
            if (!Here.Any()) return; State.clock += Tick; Cars();
            foreach (var p in State.players)
            {
                if (!p.here) continue; var q = _inputs[p.key]; var input = _last.TryGetValue(p.key, out var last) ? last : default; input.mx = input.mz = input.up = 0f; input.jump = false; var had = 0;
                // A late packet is caught up with two steps in one tick, never more.
                do { if (q.Count > 0) { input = q.Dequeue(); _last[p.key] = input; p.ack = input.seq; } Move(p, input); had++; } while (q.Count > 3 && had < 2);
            }
            Watch(); Voices(); Seen(); Other(); Hunt(); Hoists(); Parcels(); if (State.clock >= Night) Collapse();
        }

        private void Move(PlayerState p, GorgeInput input)
        {
            var b = p.body; if (b.mode == Mode.Sleep) return; if (b.mode == Mode.Ride) { b.breath = MathF.Min(GorgeWalk.MostBreath(b), b.breath + 14f * Tick); return; }
            var held = b.mode == Mode.Climb && Here.Any(o => o != p && o.holding == b.on); var up = GorgeWalk.Step(Ground, b, input, GorgeItems.Weight(p.basket), held, Tick, out var hit); if (p.hush > 0f) p.hush -= Tick;
            var still = b.mode == Mode.Walk && MathF.Abs(input.mx) + MathF.Abs(input.mz) < .05f; GorgeToll.Step(b, b.y, up, still, Tick); if (b.y < p.deepest) p.deepest = b.y; if (Named(Own)) b.loss[Sense.Names] = 0f; Song(p, still); if (hit < 0f) { Tell("fetched", p, b.At); Tip(p); } else if (hit > 0f) { Tell(hit > GorgeAir.Hard ? "land" : "touch", p, b.At); if (hit > GorgeAir.Spill) Tip(p); }
            if (p.holding != null && P3.Flat(b.At, Place.Climb(p.holding).Head) > GorgeWalk.Reach) p.holding = null;
            if (b.slipping && b.mode == Mode.Walk) Landed(p);
        }

        // A long slide tips the basket: the dearest find is gone.
        private void Landed(PlayerState p)
        {
            var b = p.body; var far = b.slid; b.slipping = false; b.slid = 0f; b.breath = MathF.Max(b.breath, 20f); Tell("land", p, b.At); if (far >= 4f) Tip(p);
        }
        private void Tip(PlayerState p)
        {
            var b = p.body; var worst = p.basket.Where(s => GorgeItems.Of(s.id)?.Kind == "find").OrderByDescending(s => GorgeItems.Of(s.id).Price).FirstOrDefault(); if (worst == null) return; Tell("lost", p, b.At, worst.id); GorgeItems.Add(p.basket, worst.id, -1); Revision++;
        }

        private void Cars()
        {
            foreach (var c in State.cars)
            {
                if (c.at == c.to) continue; var car = Place.Car(c.id); var from = (int)MathF.Min(MathF.Floor(c.at + (c.to < c.at ? -1e-4f : 0f)), car.Stops.Length - 2); var length = (car.Stops[from + 1] - car.Stops[from]).Length; var step = car.Speed * Tick / length;
                c.at = c.to > c.at ? MathF.Min(c.to, c.at + step) : MathF.Max(c.to, c.at - step); var at = CarAt(c); var there = c.at == c.to;
                foreach (var p in State.players) if (p.here && p.body.mode == Mode.Ride && p.body.on == c.id) { var up = MathF.Max(0f, at.y - p.body.y); p.body.At = at; GorgeToll.Step(p.body, at.y, up, false, Tick); if (at.y < p.deepest) p.deepest = at.y; if (there) Free(p.body); }
                if (there) Tell("carStop", null, at, c.id);
            }
        }

        public P3 CarAt(CarState c) { var car = Place.Car(c.id); var i = Math.Clamp((int)c.at, 0, car.Stops.Length - 2); return P3.Between(car.Stops[i], car.Stops[i + 1], c.at - i); }

        private bool Seen(P3 at) { foreach (var p in State.players) if (p.here && p.body.mode != Mode.Sleep) { var i = _last.TryGetValue(p.key, out var l) ? l : default; if (GorgeSight.Sees(p.body.At + new P3(0f, 1.5f, 0f), i.yaw, i.pitch, at)) return true; } return false; }

        // A turning part is watched where it really stands, so what somebody looks at stays, and nothing appears before their eyes.
        private bool SeenShift(Shift d, int variant)
        {
            var parts = false; var chest = new P3(0f, 1f, 0f);
            foreach (var c in Place.Climbs) if (c.Shift == d.Id && c.Variant == variant) { parts = true; if (Seen(c.Head + chest) || Seen(c.Foot + chest)) return true; }
            foreach (var k in Place.Decks) if (k.Shift == d.Id && k.Variant == variant) { parts = true; if (Seen(k.World(0f, -k.HalfZ)) || Seen(k.World(0f, 0f)) || Seen(k.World(0f, k.HalfZ))) return true; }
            return !parts && Seen(d.At);
        }

        private void Watch()
        {
            foreach (var s in State.shifts)
            {
                var d = Place.Shift(s.id); if (SeenShift(d, s.now) || Used(s.id)) { s.unseen = 0f; continue; }
                if (!Layered(GorgePlace.LayerAt(d.At.y))) continue; // nothing turns in an empty street
                s.unseen += Tick; if (s.unseen < d.Wait) continue; var next = (s.now + 1 + State.Roll(d.Variants - 1)) % d.Variants; if (SeenShift(d, next)) continue;
                s.unseen = 0f; s.now = next; Tell("turn", null, d.At, s.id);
            }
            foreach (var s in State.people)
            {
                var d = Place.Person(s.id); if (s.place + 1 >= d.Places.Length) continue; if (Seen(d.Places[s.place] + new P3(0f, 1f, 0f)) || Seen(d.Places[s.place + 1] + new P3(0f, 1f, 0f))) { s.unseen = 0f; continue; }
                if (!Level(d.Places[0].y) || Beside(d.Places[s.place + 1])) continue;
                s.unseen += Tick; if (s.unseen < d.Wait) continue; s.unseen = 0f; s.place++; Tell("paper", null, d.Places[s.place], s.id);
            }
        }

        private bool Layered(int layer) { foreach (var p in State.players) if (p.here && GorgePlace.LayerAt(p.body.y) == layer) return true; return false; }
        private bool Level(float y) { foreach (var p in State.players) if (p.here && MathF.Abs(p.body.y - y) < 6f) return true; return false; }
        private bool Beside(P3 at) { foreach (var p in State.players) if (p.here && (p.body.At - at).Length < 1.6f) return true; return false; }

        // Nothing turns under somebody's feet.
        private bool Used(string shift)
        {
            foreach (var p in State.players)
            {
                if (!p.here) continue; if (p.holding != null && Place.Climb(p.holding).Shift == shift) return true;
                if (p.body.mode == Mode.Climb && Place.Climb(p.body.on).Shift == shift || p.body.mode == Mode.Walk && Ground.Under(p.body.x, p.body.y, p.body.z, out _)?.Shift == shift || p.body.mode == Mode.Air && Ground.Under(p.body.leap.x, p.body.leap.y, p.body.leap.z, out _)?.Shift == shift) return true;
            }
            return false;
        }

        private void Hoists()
        {
            foreach (var h in State.hoists)
            {
                if (h.left <= 0f) continue; h.left -= Tick; if (h.left > 0f) continue; h.left = 0f; var top = Place.Spot("hoist0").At;
                if (h.taken) { var n = h.load.OrderByDescending(s => GorgeItems.Of(s.id)?.Price ?? 0).FirstOrDefault(); if (n != null) { GorgeItems.Add(h.load, n.id, -1); Tell("stolen", null, top, n.id); State.Flag("stolen"); } h.taken = false; }
                foreach (var s in h.load) GorgeItems.Add(State.chest, s.id, s.n); h.load.Clear(); Revision++; Tell("hoistTop", null, top, h.id);
            }
        }

        private void Parcels() { foreach (var p in State.parcels) if (p.by != null && p.left > 0f) { p.left -= Tick; if (p.left <= 0f) { p.left = 0f; Revision++; Tell("late", Find(p.by), default, p.id); } } }

        // ---- night ----

        private void TrySleep() { if (Here.Any() && Here.All(p => p.body.mode == Mode.Sleep)) NextDay(); }

        // Two in the morning and still out: they wake at home, and what they carried is gone.
        private void Collapse()
        {
            foreach (var p in Here.ToArray())
            {
                if (p.body.mode == Mode.Sleep) continue; foreach (var parcel in State.parcels.Where(x => x.by == p.key)) parcel.by = null; p.basket.RemoveAll(s => GorgeItems.Of(s.id)?.Kind != "seed"); p.fed = false; Tell("collapse", p, p.body.At);
            }
            NextDay();
        }

        private void NextDay()
        {
            Overnight(); if (State.hunt.by != null) { Tell("boxGone", null, default); Drop(Find(State.hunt.by)); }
            foreach (var p in State.players) { if (!p.here) continue; GorgeToll.Sleep(p.body, p.fed || State.Has("lamp"), Built("quilt")); p.fed = false; Home(p); }
            Evening(); State.day++; State.clock = Morning; Dawn(); Tell("morning", null, Place.Spot("bed").At);
        }

        private float Away(Spot house) { var from = Place.Spot("depot").At; return P3.Flat(house.At, from) + MathF.Abs(house.At.y - from.y); }
        private float Allowed(Spot house) => 30f + Away(house) * 1.6f; // game minutes for a parcel, from the moment somebody takes it

        private void Dawn()
        {
            var s = State; foreach (var b in s.beds) { if (b.crop != null && b.wet) b.days++; b.wet = false; } s.rain = s.day > 1 && s.Roll(100) < 18; if (s.rain) foreach (var b in s.beds) b.wet = true; HomeDawn(); HuntDawn();
            s.finds.Clear(); var more = Ending == Cut ? -2 : Ending == Tug ? 2 : 0; for (var layer = 1; layer <= 5; layer++) { var spots = Place.Kind("find").Where(x => x.Layer == layer).ToList(); var kinds = GorgeItems.Finds(layer); for (var n = Math.Min(spots.Count, (layer == 1 ? 5 : 6) + more); n > 0; n--) { var i = s.Roll(spots.Count); s.finds.Add(new FindState { spot = spots[i].Id, item = kinds[Math.Min(s.Roll(kinds.Length), s.Roll(kinds.Length + 1))].Id }); spots.RemoveAt(i); } }
            if (!LampAway) s.finds.Add(new FindState { spot = "find6_0", item = Lamp }); foreach (var v in s.voices) { v.quiet = Ending == Cut; v.near = v.wait = 0f; } foreach (var p in s.players) p.body.loose = Ending == Cut;
            foreach (var x in s.people) { x.place = 0; x.unseen = 0f; }
            s.parcels.RemoveAll(x => x.by == null); var houses = Place.Kind("house").ToList(); for (var i = 0; i < (Met(Postman) ? 5 : 4) && houses.Count > 0; i++) { var h = houses[s.Roll(houses.Count)]; houses.Remove(h); s.parcels.Add(new ParcelState { id = "d" + s.day + "p" + i, to = h.Id, left = Allowed(h), pay = 12 + (int)(Away(h) * .22f) }); }
            NamesDawn(); Revision++;
        }
    }
}
