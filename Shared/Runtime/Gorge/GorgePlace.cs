using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybookFarm.Gorge
{
    /// <summary>A flat or tilted board to stand on. Decks that touch at nearly the same height join by themselves.</summary>
    public sealed class Deck
    {
        public string Id, Look; public int Layer; public float X, Y, Z, HalfX, HalfZ, Yaw, Slope; // Slope: rise for each metre along local z
        public string Shift; public int Variant; // there only while its shift stands at this variant
        private float _sin, _cos;

        public Deck Ready() { var a = Yaw * MathF.PI / 180f; _sin = MathF.Sin(a); _cos = MathF.Cos(a); return this; }
        public (float x, float z) Local(float x, float z) { x -= X; z -= Z; return (x * _cos - z * _sin, x * _sin + z * _cos); }
        public P3 World(float lx, float lz) => new P3(X + lx * _cos + lz * _sin, Y + lz * Slope, Z - lx * _sin + lz * _cos);
        public bool Holds(float x, float z, out float height) { var (lx, lz) = Local(x, z); height = Y + lz * Slope; return MathF.Abs(lx) <= HalfX && MathF.Abs(lz) <= HalfZ; }
        public float Low => Y - MathF.Abs(Slope) * HalfZ;
        public float High => Y + MathF.Abs(Slope) * HalfZ;
    }

    /// <summary>A rope or a ladder. Foot and Head are where the feet stand before and after.</summary>
    public sealed class Climb { public string Id, Kind; public P3 Foot, Head; public float Tall => Head.y - Foot.y; public string Shift; public int Variant; }

    /// <summary>Something that carries people between its stops: a cable car, a lift, the moon, a boat. With Opened it stands still until somebody finds its lever.</summary>
    public sealed class Car { public string Id, Look = "cabin"; public P3[] Stops; public float Speed = 2.2f; public bool Opened; }

    /// <summary>A thing one can do something with.</summary>
    public sealed class Spot { public string Id, Kind, Name; public P3 At; public float Yaw; public int Layer; public string Data; }

    /// <summary>Something solid on a deck: a round post, or a box when HalfZ is above zero.</summary>
    public sealed class Block { public string Look; public float X, Y, Z, HalfX, HalfZ, Yaw, Tall = 2f; }

    /// <summary>A part of the way that is somewhere else after nobody has looked at it for a while.</summary>
    public sealed class Shift { public string Id; public P3 At; public int Variants; public float Wait = 6f; }

    /// <summary>The places a paper person stands at, one after the other.</summary>
    public sealed class Person { public string Id; public P3[] Places; public float Wait = 5f; }

    /// <summary>The whole gorge as data. It has no look: what a deck is made of is only a word for the art to read.</summary>
    public sealed class GorgePlace
    {
        public const float LayerTall = 40f;
        public readonly List<Deck> Decks = new List<Deck>(); public readonly List<Climb> Climbs = new List<Climb>(); public readonly List<Car> Cars = new List<Car>();
        public readonly List<Spot> Spots = new List<Spot>(); public readonly List<Block> Blocks = new List<Block>(); public readonly List<Shift> Shifts = new List<Shift>(); public readonly List<Person> People = new List<Person>();
        private readonly Dictionary<string, Spot> _spots = new Dictionary<string, Spot>(); private readonly Dictionary<string, Climb> _climbs = new Dictionary<string, Climb>(); private readonly Dictionary<string, Car> _cars = new Dictionary<string, Car>();

        /// <summary>0 is the farm on the edge, 1 the hanging town, and so on down.</summary>
        public static int LayerAt(float y) => y > -.75f ? 0 : Math.Min(6, 1 + (int)((-y - .75f) / LayerTall));

        public Spot Spot(string id) => id != null && _spots.TryGetValue(id, out var s) ? s : null;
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
            foreach (var d in Decks) { P3 a = d.World(d.HalfX, d.HalfZ), b = d.World(d.HalfX, -d.HalfZ); Add(decks, d, d.X, d.Z, MathF.Max(MathF.Abs(a.x - d.X), MathF.Abs(b.x - d.X)) + .01f, MathF.Max(MathF.Abs(a.z - d.Z), MathF.Abs(b.z - d.Z)) + .01f, d.Low - GorgeGround.StepUp - .01f, d.High + GorgeGround.StepUp + .01f); }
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

        private Deck Add(Deck deck) { deck.Layer = LayerAt(deck.Y); Decks.Add(deck.Ready()); return deck; }
        public void Rope(string id, P3 foot, P3 head, string kind = "rope", string shift = null, int variant = 0) { var c = new Climb { Id = id, Kind = kind, Foot = foot, Head = head, Shift = shift, Variant = variant }; Climbs.Add(c); _climbs.Add(id, c); }
        public void Cable(string id, params P3[] stops) { var c = new Car { Id = id, Stops = stops }; Cars.Add(c); _cars.Add(id, c); }
        public void Carry(string id, string look, float speed, bool opened, params P3[] stops) { Cable(id, stops); var c = _cars[id]; c.Look = look; c.Speed = speed; c.Opened = opened; }
        public Spot Put(string id, string kind, float x, float y, float z, string name = null, string data = null, float yaw = 0f) { var s = new Spot { Id = id, Kind = kind, At = new P3(x, y, z), Name = name ?? kind, Data = data, Yaw = yaw, Layer = LayerAt(y) }; Spots.Add(s); _spots.Add(id, s); return s; }
        public void Solid(float x, float y, float z, float halfX, float halfZ = 0f, float yaw = 0f, string look = "post", float tall = 2f) => Blocks.Add(new Block { X = x, Y = y, Z = z, HalfX = halfX, HalfZ = halfZ, Yaw = yaw, Look = look, Tall = tall });
        public void Turning(string id, P3 at, int variants, float wait = 6f) => Shifts.Add(new Shift { Id = id, At = at, Variants = variants, Wait = wait });
        public void Paper(string id, params P3[] places) => People.Add(new Person { Id = id, Places = places });
    }

    /// <summary>The gorge as it stands at this moment: which of the turning parts are where.</summary>
    public sealed class GorgeGround
    {
        public const float StepUp = .5f, Shoulder = .3f;
        public readonly GorgePlace Place; private readonly Func<string, int> _variant;
        public GorgeGround(GorgePlace place, Func<string, int> variant = null) { Place = place; _variant = variant ?? (_ => 0); }

        public bool There(string shift, int variant) => shift == null || _variant(shift) == variant;

        /// <summary>The ground under a point that can be reached from this height, or null.</summary>
        public Deck Under(float x, float y, float z, out float height)
        {
            Deck best = null; height = 0f; var near = StepUp;
            foreach (var d in Place.Near(x, y, z).decks)
            {
                if (y < d.Low - StepUp || y > d.High + StepUp || !There(d.Shift, d.Variant) || !d.Holds(x, z, out var h)) continue;
                var off = MathF.Abs(h - y); if (off > near || best != null && off == near && h <= height) continue;
                near = off; best = d; height = h;
            }
            return best;
        }

        /// <summary>How far down the air lets somebody fall, whether they own a cloth, and whether the wind carries it.</summary>
        public Func<float> Bottom; public Func<bool> Flying, Blowing; public float Deep => Bottom?.Invoke() ?? float.MinValue; public bool Cloth => Flying?.Invoke() ?? false; public bool Wind => Blowing?.Invoke() ?? false;

        /// <summary>The highest floor that feet pass on the way from one height down to another.</summary>
        public bool Land(float x, float from, float to, float z, out float height)
        {
            var any = false; height = 0f; foreach (var d in Place.Near(x, to, z).decks) { if (!There(d.Shift, d.Variant) || !d.Holds(x, z, out var h) || h < to || h > from + .001f || any && h <= height) continue; any = true; height = h; } return any;
        }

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
