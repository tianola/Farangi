using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybookFarm.Gorge
{
    /// <summary>A flat or tilted board to stand on. Decks that touch at nearly the same height join by themselves.</summary>
    public class Deck
    {
        public string Id, Look, Level; public int Layer; public float X, Y, Z, HalfX, HalfZ, Yaw, Slope; // Slope: rise for each metre along local z
        public string Shift; public int Variant; // there only while its shift stands at this variant
        private float _sin, _cos;

        public Deck Ready() { var a = Yaw * MathF.PI / 180f; _sin = MathF.Sin(a); _cos = MathF.Cos(a); return this; }
        public (float x, float z) Local(float x, float z) { x -= X; z -= Z; return (x * _cos - z * _sin, x * _sin + z * _cos); }
        public virtual P3 World(float lx, float lz) => new P3(X + lx * _cos + lz * _sin, Y + lz * Slope, Z - lx * _sin + lz * _cos);
        public virtual bool Holds(float x, float z, out float height) { var (lx, lz) = Local(x, z); height = Y + lz * Slope; return MathF.Abs(lx) <= HalfX && MathF.Abs(lz) <= HalfZ; }
        public virtual float Low => Y - MathF.Abs(Slope) * HalfZ;
        public virtual float High => Y + MathF.Abs(Slope) * HalfZ;
        /// <summary>Too steep for feet at this point.</summary>
        public virtual bool Sheer(float x, float z) => false;
    }

    /// <summary>A rope or a ladder. Foot and Head are where the feet stand before and after.</summary>
    public sealed class Climb { public string Id, Kind, Level; public P3 Foot, Head; public float Tall => Head.y - Foot.y; public string Shift, Gate; public int Variant; }

    /// <summary>Something that carries people between its stops: a cable car, a lift, the moon, a boat. With Opened it stands still until somebody finds its lever.</summary>
    public sealed class Car { public string Id, Level, Look = "cabin"; public P3[] Stops; public float Speed = 2.2f; public bool Opened; public string Gate, Grip; } // Grip: the mechanism that moves it instead of a motor. Its low end is the first stop

    /// <summary>A thing one can do something with.</summary>
    public sealed class Spot { public string Id, Kind, Name, Level; public P3 At; public float Yaw; public int Layer; public string Data; }

    /// <summary>Something solid on a deck: a round post, or a box when HalfZ is above zero.</summary>
    public sealed class Block { public string Look, Level; public float X, Y, Z, HalfX, HalfZ, Yaw, Tall = 2f; }

    /// <summary>A part of the way that is somewhere else after nobody has looked at it for a while.</summary>
    public sealed class Shift { public string Id, Level; public P3 At; public int Variants; public float Wait = 6f; public bool Own; } // Own: its level turns it, not the general rule

    /// <summary>The places a paper person stands at, one after the other.</summary>
    public sealed class Person { public string Id, Level; public P3[] Places; public float Wait = 5f; public bool Own; }

    /// <summary>A piece of open air below the rim. Outside of them there is only rock.</summary>
    public sealed class Hollow { public P3 Low, High; public string Shift, Level; public int Variant; public bool Holds(float x, float y, float z) => x >= Low.x && x <= High.x && y >= Low.y && y <= High.y && z >= Low.z && z <= High.z; }

    /// <summary>The whole gorge as data. It has no look: what a deck is made of is only a word for the art to read.</summary>
    public sealed class GorgePlace
    {
        public const float LayerTall = 40f;
        public readonly List<Deck> Decks = new List<Deck>(); public readonly List<Climb> Climbs = new List<Climb>(); public readonly List<Crag> Crags = new List<Crag>(); public readonly List<Car> Cars = new List<Car>();
        public readonly List<Spot> Spots = new List<Spot>(); public readonly List<Block> Blocks = new List<Block>(); public readonly List<Shift> Shifts = new List<Shift>(); public readonly List<Person> People = new List<Person>(); public readonly List<Hollow> Hollows = new List<Hollow>();
        public readonly List<GorgeLevel> Levels = new List<GorgeLevel>(); public readonly List<Grip> Grips = new List<Grip>(); public readonly List<Joint> Joints = new List<Joint>(); public readonly List<Trial> Trials = new List<Trial>(); private readonly Dictionary<string, Grip> _grips = new Dictionary<string, Grip>();
        private readonly Dictionary<string, Spot> _spots = new Dictionary<string, Spot>(); private readonly Dictionary<string, Climb> _climbs = new Dictionary<string, Climb>(); private readonly Dictionary<string, Car> _cars = new Dictionary<string, Car>();

        /// <summary>0 is the farm on the edge, 1 the hanging town, and so on down.</summary>
        public static int LayerAt(float y) => y > -.75f ? 0 : Math.Min(6, 1 + (int)((-y - .75f) / LayerTall));
        /// <summary>The same for a place. A level that says where it is counts there, whatever the height; of two the smaller one.</summary>
        public int LayerAt(P3 at) => RealmAt(at)?.Level.Layer ?? LayerAt(at.y);
        public readonly List<Realm> Realms = new List<Realm>();
        public Realm RealmAt(P3 at) { Realm best = null; foreach (var r in Realms) if (r.Holds(at) && (best == null || r.Size < best.Size)) best = r; return best; }
        /// <summary>The level somebody is in, for its sign, its light and its rules.</summary>
        public GorgeLevel LevelAt(P3 at) { var r = RealmAt(at); if (r != null) return r.Level; var layer = LayerAt(at.y); foreach (var l in Levels) if (l.Layer == layer && !l.Apart) return l; return Levels.Count > 0 ? Levels[0] : null; }

        /// <summary>Metres from a level, 0 inside it. The screen asks this to know which scenes it needs.</summary>
        public float Away(GorgeLevel level, P3 at)
        {
            var best = float.MaxValue; foreach (var r in Realms) if (r.Level == level) best = MathF.Min(best, r.Away(at)); if (best < float.MaxValue || level.Apart) return best;
            float high = level.Layer == 0 ? float.MaxValue : -.75f - LayerTall * (level.Layer - 1), low = level.Layer == 0 ? -.75f : level.Layer == 6 ? float.MinValue : high - LayerTall; return MathF.Max(0f, MathF.Max(low - at.y, at.y - high));
        }

        public Grip Grip(string id) => id != null && _grips.TryGetValue(id, out var g) ? g : null;
        public Spot Spot(string id) => id != null && _spots.TryGetValue(id, out var s) ? s : null;
        public Crag Crag(string id) { foreach (var c in Crags) if (c.Id == id) return c; return null; }
        /// <summary>Something to climb by the hands. Foot is the middle of its lower edge, yaw is where one looks who hangs on it. The edge of the floor above it lies right over the foot. Without holds of its own it gets them out of the seed.</summary>
        public Crag Rock(string id, P3 foot, float yaw, float wide, float tall, int seed, Hold[] holds = null, string look = "rock", string shift = null, int variant = 0) { var c = new Crag { Id = id, Level = _level, Foot = foot, Yaw = yaw, Wide = wide, Tall = tall, Holds = holds ?? Gorge.Crag.Seeded(seed, wide, tall), Look = look, Shift = shift, Variant = variant }; Crags.Add(c); if (shift == null) Rope(id + Gorge.Crag.Rope, c.Tied(false), c.Tied(true), "rope", Gorge.Crag.Ties + id, 1); return c; }
        public Climb Climb(string id) => id != null && _climbs.TryGetValue(id, out var c) ? c : null;
        public Shift Shift(string id) { foreach (var s in Shifts) if (s.Id == id) return s; return null; }
        public Person Person(string id) { foreach (var w in People) if (w.Id == id) return w; return null; }
        public Car Car(string id) => id != null && _cars.TryGetValue(id, out var c) ? c : null;
        public IEnumerable<Spot> Kind(string kind) => Spots.Where(s => s.Kind == kind);

        // ---- what is near a point ----

        // Decks and blocks by boxes of the air, each list in the order of the map. Built at the first question, when the map is whole.
        private const float Wide = 4f; private Dictionary<(int, int, int), (Deck[] decks, Block[] blocks)> _near; private static readonly (Deck[] decks, Block[] blocks) Nothing = (new Deck[0], new Block[0]);
        private static int Cell(float v) => (int)MathF.Floor(v / Wide);

        public (Deck[] decks, Block[] blocks) Near(float x, float y, float z) => (_near ??= Sorted()).TryGetValue((Cell(x), Cell(y), Cell(z)), out var n) ? n : Nothing;

        private Dictionary<(int, int, int), (Deck[], Block[])> Sorted()
        {
            var decks = new Dictionary<(int, int, int), List<Deck>>(); var blocks = new Dictionary<(int, int, int), List<Block>>();
            void Add<T>(Dictionary<(int, int, int), List<T>> into, T what, float x, float z, float reachX, float reachZ, float low, float high) { for (var i = Cell(x - reachX); i <= Cell(x + reachX); i++) for (var j = Cell(low); j <= Cell(high); j++) for (var k = Cell(z - reachZ); k <= Cell(z + reachZ); k++) { if (!into.TryGetValue((i, j, k), out var l)) into[(i, j, k)] = l = new List<T>(); l.Add(what); } }
            foreach (var d in Decks) if (d is Land l) { const float up = GorgeGround.StepUp + .01f; for (var i = Cell(l.X0); i <= Cell(l.X0 + l.HalfX * 2f); i++) for (var k = Cell(l.Z0); k <= Cell(l.Z0 + l.HalfZ * 2f); k++) if (l.Span(i * Wide, k * Wide, (i + 1) * Wide, (k + 1) * Wide, out var low, out var high)) Add(decks, d, (i + .5f) * Wide, (k + .5f) * Wide, 0f, 0f, low - up - GorgeGround.Head, high + up); }
            foreach (var d in Decks) if (!(d is Land)) { P3 a = d.World(d.HalfX, d.HalfZ), b = d.World(d.HalfX, -d.HalfZ); Add(decks, d, d.X, d.Z, MathF.Max(MathF.Abs(a.x - d.X), MathF.Abs(b.x - d.X)) + .01f, MathF.Max(MathF.Abs(a.z - d.Z), MathF.Abs(b.z - d.Z)) + .01f, d.Low - GorgeGround.StepUp - .01f, d.High + GorgeGround.StepUp + .01f); }
            foreach (var b in Blocks) { var r = b.HalfX + b.HalfZ + GorgeGround.Shoulder * 2f; Add(blocks, b, b.X, b.Z, r, r, b.Y - .61f, b.Y + b.Tall + .01f); }
            var all = new Dictionary<(int, int, int), (Deck[], Block[])>(); foreach (var k in decks.Keys.Union(blocks.Keys)) all[k] = (decks.TryGetValue(k, out var d) ? d.ToArray() : Nothing.decks, blocks.TryGetValue(k, out var b) ? b.ToArray() : Nothing.blocks); return all;
        }

        // ---- building ----

        public Deck Flat(string id, float x0, float z0, float x1, float z1, float y, string look = "planks", string shift = null, int variant = 0) =>
            Add(new Deck { Id = id, Look = look, X = (x0 + x1) / 2f, Z = (z0 + z1) / 2f, HalfX = MathF.Abs(x1 - x0) / 2f, HalfZ = MathF.Abs(z1 - z0) / 2f, Y = y, Shift = shift, Variant = variant });

        // Stairs and bridges run from a to b and reach a little into the decks at both ends, so that feet never meet a gap.
        public Deck Run(string id, P3 a, P3 b, float width, string look = "stairs", string shift = null, int variant = 0)
        {
            const float into = .35f; var flat = P3.Flat(a, b); var yaw = MathF.Atan2(b.x - a.x, b.z - a.z) * 180f / MathF.PI;
            return Add(new Deck { Id = id, Look = look, X = (a.x + b.x) / 2f, Y = (a.y + b.y) / 2f, Z = (a.z + b.z) / 2f, HalfX = width / 2f, HalfZ = flat / 2f + into, Yaw = yaw, Slope = (b.y - a.y) / flat, Shift = shift, Variant = variant });
        }

        private Deck Add(Deck deck) { deck.Layer = LayerAt(new P3(deck.X, deck.Y, deck.Z)); deck.Level = _level; Decks.Add(deck.Ready()); _near = null; return deck; }
        /// <summary>Wide ground. The height is asked once for every knot of the net; NaN leaves a hole.</summary>
        public Land Ground(string id, string look, float x0, float z0, float x1, float z1, Func<float, float, float> height, float cell = 1f, string shift = null, int variant = 0) => (Land)Add(new Land(id, look, x0, z0, x1, z1, cell, height) { Shift = shift, Variant = variant });
        private string _level;
        public void Rope(string id, P3 foot, P3 head, string kind = "rope", string shift = null, int variant = 0) { var c = new Climb { Id = id, Level = _level, Kind = kind, Foot = foot, Head = head, Shift = shift, Variant = variant }; Climbs.Add(c); _climbs.Add(id, c); }
        public void Cable(string id, params P3[] stops) { var c = new Car { Id = id, Level = _level, Stops = stops }; Cars.Add(c); _cars.Add(id, c); }
        public void Carry(string id, string look, float speed, bool opened, params P3[] stops) { Cable(id, stops); var c = _cars[id]; c.Look = look; c.Speed = speed; c.Opened = opened; }
        public Spot Put(string id, string kind, float x, float y, float z, string name = null, string data = null, float yaw = 0f) { var s = new Spot { Id = id, Kind = kind, At = new P3(x, y, z), Name = name ?? kind, Data = data, Yaw = yaw, Level = _level, Layer = LayerAt(new P3(x, y, z)) }; Spots.Add(s); _spots.Add(id, s); return s; }
        public void Solid(float x, float y, float z, float halfX, float halfZ = 0f, float yaw = 0f, string look = "post", float tall = 2f) => Blocks.Add(new Block { Level = _level, X = x, Y = y, Z = z, HalfX = halfX, HalfZ = halfZ, Yaw = yaw, Look = look, Tall = tall });
        public void Turning(string id, P3 at, int variants, float wait = 6f) => Shifts.Add(new Shift { Id = id, At = at, Variants = variants, Wait = wait });
        public void Hole(P3 low, P3 high, string shift = null, int variant = 0) => Hollows.Add(new Hollow { Level = _level, Low = low, High = high, Shift = shift, Variant = variant });
        public void Add(params GorgeLevel[] levels)
        {
            foreach (var l in levels) { Levels.Add(l); foreach (var r in l.Realms) { r.Level = l; Realms.Add(r); } } // all borders first, so that everything knows where it lies
            foreach (var l in levels) { int shifts = Shifts.Count, people = People.Count, grips = Grips.Count; _level = l.Id; l.Map(this); _level = null; Trials.AddRange(l.Trials); foreach (var s in Shifts.Skip(shifts)) s.Level ??= l.Id; foreach (var w in People.Skip(people)) w.Level ??= l.Id; foreach (var g in Grips.Skip(grips)) g.Level ??= l.Id; }
        }
        /// <summary>The same things, but only those of some levels, for whoever draws them. Its people, words and rules are the ones of the whole.</summary>
        public GorgePlace Only(Func<string, bool> level)
        {
            var p = new GorgePlace(); p.Decks.AddRange(Decks.Where(d => level(d.Level))); p.Blocks.AddRange(Blocks.Where(b => level(b.Level))); p.Shifts.AddRange(Shifts.Where(s => level(s.Level))); p.People.AddRange(People.Where(w => level(w.Level))); p.Hollows.AddRange(Hollows.Where(h => level(h.Level))); p.Levels.AddRange(Levels); p.Realms.AddRange(Realms); p.Joints.AddRange(Joints); p.Trials.AddRange(Trials);
            p.Crags.AddRange(Crags.FindAll(c => level(c.Level))); foreach (var c in Climbs) if (level(c.Level)) { p.Climbs.Add(c); p._climbs.Add(c.Id, c); } foreach (var c in Cars) if (level(c.Level)) { p.Cars.Add(c); p._cars.Add(c.Id, c); } foreach (var s in Spots) if (level(s.Level)) { p.Spots.Add(s); p._spots.Add(s.Id, s); } foreach (var g in Grips) if (level(g.Level)) p.Work(g); return p;
        }
        /// <summary>A mechanism for hands. Couple says how far it goes when another one goes a metre.</summary>
        public Grip Work(Grip g) { Grips.Add(g); _grips.Add(g.Id, g); return g; }
        public void Couple(string a, string b, float ratio = 1f, string when = null, string unless = null) => Joints.Add(new Joint { A = a, B = b, Ratio = ratio, When = when, Unless = unless });
        /// <summary>The rope, car or mechanism of this name waits for a gate.</summary>
        public void Bar(string id, string gate) { if (Climb(id) is { } c) c.Gate = gate; else if (Car(id) is { } k) k.Gate = gate; else Grip(id).Gate = gate; }
        public void Paper(string id, params P3[] places) => People.Add(new Person { Id = id, Places = places });
    }

    /// <summary>The gorge as it stands at this moment: which of the turning parts are where.</summary>
    public sealed partial class GorgeGround
    {
        public const float StepUp = .5f, Shoulder = .3f;
        public readonly GorgePlace Place; private readonly Func<string, int> _variant;
        public GorgeGround(GorgePlace place, Func<string, int> variant = null) { Place = place; _variant = variant ?? (_ => 0); }

        public bool There(string shift, int variant) => shift == null || _variant(shift) == variant;

        /// <summary>The highest ground under a point that can be reached from this height, or null. Highest, because a stair begins on the floor it leads away from.</summary>
        public Deck Under(float x, float y, float z, out float height)
        {
            Deck best = null; height = 0f;
            foreach (var d in Place.Near(x, y, z).decks)
            {
                if (y < d.Low - StepUp || y > d.High + StepUp || !There(d.Shift, d.Variant) || !d.Holds(x, z, out var h) || d.Sheer(x, z)) continue;
                if (MathF.Abs(h - y) > StepUp || best != null && h <= height) continue;
                best = d; height = h;
            }
            return best;
        }

        /// <summary>How far down the air lets somebody fall, whether they own a cloth, and whether the wind carries it.</summary>
        public Func<float> Bottom; public Func<bool> Flying, Blowing; public float Deep => Bottom?.Invoke() ?? float.MinValue; public bool Cloth => Flying?.Invoke() ?? false; public bool Wind => Blowing?.Invoke() ?? false;

        /// <summary>The highest floor that feet pass on the way from one height down to another.</summary>
        public bool Land(float x, float from, float to, float z, out float height) => Land(x, from, to, z, out height, out _);
        public bool Land(float x, float from, float to, float z, out float height, out Deck floor)
        {
            var any = false; height = 0f; floor = null; foreach (var d in Place.Near(x, to, z).decks) { if (!There(d.Shift, d.Variant) || !d.Holds(x, z, out var h) || h < to || h > from + .001f || any && h <= height) continue; any = true; height = h; floor = d; } return any;
        }

        /// <summary>Whether somebody may fly here, or meets the rock.</summary>
        public bool Air(float x, float y, float z) { foreach (var h in Place.Hollows) if (h.Holds(x, y, z) && There(h.Shift, h.Variant)) return true; return false; }

        /// <summary>The nearest open air at this height, for somebody who is in the rock.</summary>
        public (float x, float z) Out(float x, float y, float z) { var best = float.MaxValue; var at = (x, z); foreach (var h in Place.Hollows) { if (y < h.Low.y || y > h.High.y || !There(h.Shift, h.Variant)) continue; float a = Math.Clamp(x, h.Low.x, h.High.x), c = Math.Clamp(z, h.Low.z, h.High.z), far = (a - x) * (a - x) + (c - z) * (c - z); if (far < best) { best = far; at = (a, c); } } return at; }

        public bool Blocked(float x, float y, float z) => Into(x, y, z) != null;

        /// <summary>The solid thing at a point, or null.</summary>
        public Block Into(float x, float y, float z)
        {
            foreach (var b in Place.Near(x, y, z).blocks)
            {
                if (y < b.Y - .6f || y > b.Y + b.Tall) continue;
                float dx = x - b.X, dz = z - b.Z;
                if (b.HalfZ <= 0f) { var r = b.HalfX + Shoulder; if (dx * dx + dz * dz < r * r) return b; continue; }
                var a = b.Yaw * MathF.PI / 180f; float s = MathF.Sin(a), c = MathF.Cos(a), lx = dx * c - dz * s, lz = dx * s + dz * c;
                if (MathF.Abs(lx) < b.HalfX + Shoulder && MathF.Abs(lz) < b.HalfZ + Shoulder) return b;
            }
            return null;
        }

        public bool Stand(float x, float y, float z, out float height) => Under(x, y, z, out height) != null && !Blocked(x, height, z);
    }
}
