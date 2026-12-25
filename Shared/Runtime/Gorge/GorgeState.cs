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
        public const string Walk = "walk", Climb = "climb", Ride = "ride", Sleep = "sleep", Air = "air";
    }

    /// <summary>Where a body is and what it has left. The client predicts its own copy with the same code.</summary>
    [Serializable]
    public sealed class Body
    {
        public float x, y, z, yaw;
        public string mode = Mode.Walk, on;   // on: the climb or the car
        public float along;                   // metres up from the foot of the climb
        public bool slipping; public float slid;
        public float breath = 100f, strain, warm; public bool loose, coat, knots; // loose: nothing pulls from below any more. coat: feathers in the lining. knots: somebody showed them how to hold a rope
        public P3 leap; public float top, rise, vx, vz; public bool open; // in the air: where they leapt, how high they were, how fast they go, and whether the cloth is open
        public float[] loss = new float[Sense.Count];

        public P3 At { get => new P3(x, y, z); set { x = value.x; y = value.y; z = value.z; } }
        public void Set(Body b) { x = b.x; y = b.y; z = b.z; yaw = b.yaw; mode = b.mode; on = string.IsNullOrEmpty(b.on) ? null : b.on; along = b.along; slipping = b.slipping; slid = b.slid; breath = b.breath; strain = b.strain; warm = b.warm; loose = b.loose; coat = b.coat; knots = b.knots; leap = b.leap; top = b.top; rise = b.rise; vx = b.vx; vz = b.vz; open = b.open; loss = (float[])b.loss.Clone(); }
        public Body Copy() { var b = (Body)MemberwiseClone(); b.loss = (float[])loss.Clone(); return b; }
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
        [NonSerialized] public bool here; // in the game right now
        [NonSerialized] public float hush; // seconds until they can whistle again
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
        public const int Current = 1;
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
        public List<ParcelState> parcels = new List<ParcelState>();
        public List<PersonState> people = new List<PersonState>();
        public List<ShiftState> shifts = new List<ShiftState>();
        public List<VoiceState> voices = new List<VoiceState>(); public DoubleState other = new DoubleState(); public HuntState hunt = new HuntState();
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
        public bool run, jump; // jump: pressed during this tick. In the air it opens and folds the cloth
        public float yaw, pitch; // where the eyes look; decides what counts as seen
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
    [Serializable] public sealed class GorgeEvent { public string kind, who, key; public P3 at; }
}
