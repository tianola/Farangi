using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    // Everything here is written to the save and sent over the network by both Unity's JsonUtility and
    // System.Text.Json, so: plain classes, public fields, lists instead of dictionaries.

    [Serializable]
    public struct P3
    {
        public float x, y, z;
        public P3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static P3 operator +(P3 a, P3 b) => new P3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static P3 operator -(P3 a, P3 b) => new P3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static P3 Between(P3 a, P3 b, float t) => new P3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
        public float Length => MathF.Sqrt(x * x + y * y + z * z);
        public static float Flat(P3 a, P3 b) => MathF.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));
        public override string ToString() => FormattableString.Invariant($"({x:0.0}, {y:0.0}, {z:0.0})");
    }

    [Serializable] public sealed class Stack { public string id; public int n; }

    /// <summary>What the climb takes away. The order is also the order of the layers that take it.</summary>
    public static class Sense
    {
        public const int Breath = 0, Colour = 1, Sound = 2, Names = 3, Faces = 4, Count = 5;
    }

    public static class Mode
    {
        public const string Walk = "walk", Climb = "climb", Ride = "ride", Sleep = "sleep", Air = "air", Grip = "grip", Led = "led", Hang = "hang", Over = "over", Crag = "crag"; // Hang: by the hands at the edge of a floor. Crag: by the hands on a rock. Over: a hand on something low and the legs past it. Led: a level moves this body, see GorgeLevel.Lead
        /// <summary>No floor under the feet, and leap is one that holds.</summary>
        public static bool Aloft(string mode) => mode == Air || mode == Hang || mode == Over || mode == Crag;
    }

    /// <summary>Where a body is and what it has left. The client predicts its own copy with the same code.</summary>
    [Serializable]
    public sealed class Body
    {
        public float x, y, z, yaw;
        public string mode = Mode.Walk, on;   // on: the climb, the car or the mechanism
        public float along;                   // metres up from the foot of the climb
        public bool slipping; public float slid;
        public float breath = 100f, strain, warm; public bool loose, coat, knots; // loose: nothing pulls from below any more. coat: feathers in the lining. knots: somebody showed them how to hold a rope
        public P3 leap; public float top, rise, vx, vz; public bool open, again, skids; // skids: stops or turns back from a run, and the feet drag along.
        // in the air: where they leapt, how high they were, how fast they go, whether the cloth is open, and whether they asked for the next leap just before the floor
        public int pose, flow; public float swing, dazed; public bool raised; // pose: 1 dances, 2 sits. flow: blows in a row that fell on the beat. swing: what is left of a blow. dazed: does not move yet. raised: the lamp is held up
        public float hx, hy, reach, lx, ly, lreach; public bool loosed, left; // the hands on a mechanism, right and left: beside and above the chest, and how high they were a tick ago. loosed: the right one is open. left: the left one is closed
        public int gr, gl, seek; public long gone, dry; public float wipe; // on a rock: the holds in the right and the left hand, the one a hand is on its way to, those that crumbled, those rubbed dry, and how much was rubbed so far. See GorgeCrag
        // On a rope: how tired the right and the left hand are, how even they take turns, seconds since one closed and between the two before, and how far the rope swings out here. See GorgeHaul.
        // Empty for everybody else, because a body travels thirty times a second.
        public float[] rope = Array.Empty<float>(); private const int Ropes = 7;
        private float Rope(int i) => rope != null && i < rope.Length ? rope[i] : 0f; private void Rope(int i, float v) { if (rope == null || rope.Length != Ropes) { if (v == 0f) return; rope = new float[Ropes]; } rope[i] = v; }
        public float tr { get => Rope(0); set => Rope(0, value); } public float tl { get => Rope(1); set => Rope(1, value); } public float tact { get => Rope(2); set => Rope(2, value); } public float beat { get => Rope(3); set => Rope(3, value); }
        public float last { get => Rope(4); set => Rope(4, value); } public float sx { get => Rope(5); set => Rope(5, value); } public float sz { get => Rope(6); set => Rope(6, value); }
        [NonSerialized] public bool holds; [NonSerialized] public GorgeSwing arm; // a tool is held up to strike, and where its head is and how fast it goes. GorgeMover carries it, and only while it is held
        public float even; // the height the ears and the blood are used to. It follows slowly, see GorgeToll
        [NonSerialized] public float pace = 1f; // what the ground of a level does to the feet, asked again before every step
        public float[] loss = new float[Sense.Count];

        public P3 At { get => new P3(x, y, z); set { x = value.x; y = value.y; z = value.z; } }
        public void Set(Body b) { x = b.x; y = b.y; z = b.z; yaw = b.yaw; mode = b.mode; on = string.IsNullOrEmpty(b.on) ? null : b.on; along = b.along; slipping = b.slipping; slid = b.slid; breath = b.breath; strain = b.strain; warm = b.warm; loose = b.loose; coat = b.coat; knots = b.knots; leap = b.leap; top = b.top; rise = b.rise; vx = b.vx; vz = b.vz; open = b.open; again = b.again; skids = b.skids; gr = b.gr; gl = b.gl; seek = b.seek; gone = b.gone; dry = b.dry; wipe = b.wipe; if (b.rope == null || b.rope.Length == 0) rope = Array.Empty<float>(); else { if (rope == null || rope.Length != b.rope.Length) rope = new float[b.rope.Length]; Array.Copy(b.rope, rope, rope.Length); } pose = b.pose; flow = b.flow; swing = b.swing; dazed = b.dazed; raised = b.raised; hx = b.hx; hy = b.hy; reach = b.reach; lx = b.lx; ly = b.ly; lreach = b.lreach; loosed = b.loosed; left = b.left; holds = b.holds; arm = b.arm; even = b.even; loss = (float[])b.loss.Clone(); }
        public Body Copy() { var b = (Body)MemberwiseClone(); b.loss = (float[])loss.Clone(); if (rope != null && rope.Length > 0) b.rope = (float[])rope.Clone(); return b; }
    }

    [Serializable]
    public sealed class PlayerState
    {
        public string key, name;
        public Body body = new Body();
        public List<Stack> basket = new List<Stack>();
        public string holding;      // the rope held for somebody else
        public bool fed;            // ate something grown at home since the last sleep
        public int water;           // left in the can
        public int ack;             // the last input that was used
        public float deepest;       // the lowest height ever reached
        public List<string> read = new List<string>();
        public string high, camp; public float left; public bool after, twin; public List<Stack> kept = new List<Stack>(); // what they took and for how long, the tent they sleep in, whether last night still hangs on them, and whether something else wears their face and what it carries
        public string level, rest; public int far; // the level they are in, the refuge they wake up in (null is the bed at home), and the deepest level they have stood in
        [NonSerialized] public float since; // seconds on the other side of a border
        [NonSerialized] public bool here; // in the game right now
        [NonSerialized] public float safe, lit, next; // seconds: left alone, lamp held up, until the next thing that is not there
        [NonSerialized] public float hush; // seconds until they can whistle again
        [NonSerialized] public bool wide; // asked for more time around a beat. It comes with every input, so host and guest judge alike
    }

    [Serializable] public sealed class BedState { public string id, crop; public int days; public bool wet; }
    [Serializable] public sealed class FindState { public string spot, item; }
    [Serializable] public sealed class HoistState { public string id; public List<Stack> load = new List<Stack>(); public float left; public bool taken; }
    [Serializable] public sealed class CarState { public string id; public float at; public int to; }
    [Serializable] public sealed class ParcelState { public string id, to, by; public float left; public int pay; }
    /// <summary>The closed box of the day, and the one who walks after whoever carries it.</summary>
    [Serializable] public sealed class HuntState { public string to, by; public int pay; public bool on; public P3 at; public float yaw, wait; }
    [Serializable] public sealed class PersonState { public string id; public int place; public float unseen; }
    [Serializable] public sealed class VoiceState { public string id; public bool quiet; public float near, wait; }
    /// <summary>Somebody on the mute sea who walks where you walked. What they take from you they bring home, and are there before you.</summary>
    [Serializable] public sealed class DoubleState { public bool on; public string of; public P3 at; public float yaw; public int met; public List<Stack> kept = new List<Stack>(); }
    [Serializable] public sealed class ShiftState { public string id; public int now; public float unseen; }

    [Serializable]
    public sealed class DebtState { public int left, due, day; public int missed; }

    /// <summary>One farm and its gorge. This is the save file.</summary>
    [Serializable]
    public sealed class GorgeState
    {
        public const int Current = 2;
        public int version = Current;
        public uint dice = 1;
        public int day = 1; public float clock = 6 * 60f; // minutes since midnight; runs past 1440 until 02:00
        public bool rain, wind; public int coins; public string wanted;
        public DebtState debt = new DebtState();
        public List<Stack> chest = new List<Stack>();
        public List<BedState> beds = new List<BedState>();
        public List<FindState> finds = new List<FindState>();
        public List<HoistState> hoists = new List<HoistState>();
        public List<CarState> cars = new List<CarState>();
        public List<RideState> rides = new List<RideState>();
        public List<ParcelState> parcels = new List<ParcelState>();
        public List<PersonState> people = new List<PersonState>();
        public List<ShiftState> shifts = new List<ShiftState>();
        public List<VoiceState> voices = new List<VoiceState>(); public DoubleState other = new DoubleState(); public HuntState hunt = new HuntState(); public List<FoeState> foes = new List<FoeState>(); public RaveState rave = new RaveState();
        public List<GripState> grips = new List<GripState>(); public List<MarkState> marks = new List<MarkState>(); public List<GorgeTape> tapes = new List<GorgeTape>(); public List<DeedState> deeds = new List<DeedState>(), before = new List<DeedState>(); // before: what was done yesterday
         [NonSerialized] public List<MoverState> movers = new List<MoverState>(); // for the levels: what is turned by hand, what they remember, what they move about
        public List<string> flags = new List<string>();
        public List<string> notes = new List<string>();
        public List<PlayerState> players = new List<PlayerState>();

        // The same seed gives the same game, on every machine.
        public uint Roll() { dice ^= dice << 13; dice ^= dice >> 17; dice ^= dice << 5; if (dice == 0) dice = 1; return dice; }
        public int Roll(int sides) => (int)(Roll() % (uint)sides);
        public float Chance() => Roll(10000) / 10000f;
        public bool Has(string flag) => flags.Contains(flag);
        /// <summary>The same for a flag in two parts. It is asked in every tick and every frame, so the parts are not joined into a new string.</summary>
        public bool Has(string kind, string id) { foreach (var f in flags) if (f.Length == kind.Length + id.Length && f.StartsWith(kind, StringComparison.Ordinal) && f.EndsWith(id, StringComparison.Ordinal)) return true; return false; }
        public void Flag(string flag) { if (!flags.Contains(flag)) flags.Add(flag); }
    }

    /// <summary>What one player does with their body during one tick.</summary>
    [Serializable]
    public struct GorgeInput
    {
        public int seq;
        public float mx, mz;   // wanted direction on the ground, at most 1 long
        public float up;       // on a rope or ladder: 1 up, -1 down
        public bool run, jump, raise, strike; // jump and strike: pressed during this tick. In the air a jump opens and folds the cloth
        public float at;       // the clock at the moment of the blow, so that a long line to the host does not spoil the beat
        public bool holds;     // a tool is held up to strike, and hx, hy say where the hand is. The blow lands when the head goes through the middle
        public float hx, hy, lx, ly; public bool loosed, left, own; public int hold; // own: on a rock the player moves the hands, instead of a direction. hold: the one they pointed at, from one. hx and the rest: where the right and the left hand on a mechanism want to be, at most 1 from the middle. The right one holds unless loosed, the left one only when asked
        public float yaw, pitch; // where the eyes look; decides what counts as seen
        public bool wide;      // this player asked for more time around a beat
    }

    [Serializable] public sealed class GorgeAct { public string verb, target, item; public int n = 1; }

    public readonly struct GorgeReply
    {
        public readonly bool Ok; public readonly string Key; // the key of a sentence in GorgeText
        public GorgeReply(bool ok, string key) { Ok = ok; Key = key; }
        public static GorgeReply Yes(string key = "") => new GorgeReply(true, key);
        public static GorgeReply No(string key) => new GorgeReply(false, key);
    }

    /// <summary>Something that just happened, for sound and pictures. Never saved.</summary>
    [Serializable] public sealed class GorgeEvent { public string kind, who, key; public P3 at; public float loud; }
}
