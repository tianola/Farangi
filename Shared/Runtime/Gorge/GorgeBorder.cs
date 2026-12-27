using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>What a level tells, as data for the journal. Explains and Asks name a truth of another level: what this one answers, and what it leaves open.</summary>
    public sealed class LevelStory { public string Piece, Truth, Explains, Asks; public Clue[] Clues = new Clue[0]; public Hide[] Hides = new Hide[0]; }
    /// <summary>Something that can be understood here. Kind says how: by looking at a spot, by doing something, from somebody's words.</summary>
    public sealed class Clue { public string Id, Kind; }
    /// <summary>Something hidden at a spot. It answers a whistle until it is found. Opens names the gift it needs, or null.</summary>
    public sealed class Hide { public string Id, Spot, Opens; }

    /// <summary>Something somebody did, for whoever repeats it the next day.</summary>
    [Serializable] public sealed class DeedState { public string who, verb, target, item; public P3 at; public float clock; }

    // Borders, refuges, and the small services every level uses.
    public sealed partial class GorgeGame
    {
        private const float Inside = 1f; private const int Deeds = 80; // seconds beyond a border until it counts; how many deeds of one day are kept

        // The sign of a level comes once somebody is really in it, not when they lean over its edge.
        private void Enter(PlayerState p)
        {
            var l = Place.LevelAt(p.body.At); if (l == null || l.Id == p.level) { p.since = 0f; return; } p.since += Tick; if (p.since < Inside) return;
            p.since = 0f; p.level = l.Id; p.far = Math.Max(p.far, l.Layer); var first = !State.Has("seen.", l.Id); State.Flag("seen." + l.Id); Revision++; Tell(first ? "found" : "enter", p, p.body.At, l.Id);
        }

        /// <summary>
        /// A place of one's own further down. A level puts a spot of the kind "refuge" on its map and calls Set("refuge." + id) when somebody has made it.
        /// Whoever slept there last wakes up there, also after a night outside; the bed at home takes them back.
        /// </summary>
        public Spot Refuge(string id) { var s = Place.Spot(id); return s != null && s.Kind == "refuge" && State.Has("refuge.", id) ? s : null; }

        private float Pace(PlayerState p) { var l = Level(p.level); return (l == null ? 1f : l.Pace(this, p)) * Wades(p); }
        private GorgeLevel Level(string id) { foreach (var l in Place.Levels) if (l.Id == id) return l; return null; }

        /// <summary>A level takes a body over. What says on what, for the level itself and for the picture. The place where it began is where they are found if they leave.</summary>
        public void Led(PlayerState p, GorgeLevel level, string what) { var b = p.body; var from = b.At; Free(b); b.leap = from; b.mode = Mode.Led; b.on = level.Id + "/" + what; p.holding = null; Revision++; }
        private void Lead(PlayerState p, GorgeInput input)
        {
            var b = p.body; var cut = b.on?.IndexOf('/') ?? -1; var l = cut > 0 ? Level(b.on.Substring(0, cut)) : null; var was = b.y; if (l == null || !l.Lead(this, b, input, Tick)) { Free(b); if (!Ground.Stand(b.x, b.y, b.z, out _)) { b.mode = Mode.Air; b.top = b.y; } }
            GorgeToll.Step(b, Place.LayerAt(b.At), MathF.Max(0f, b.y - was), false, Tick);
        }

        /// <summary>Somebody understood something. True the first time.</summary>
        public bool Learn(PlayerState p, string clue) { if (State.Has("clue.", clue)) return false; Set("clue." + clue); Tell("learn", p, p.body.At, clue); return true; }
        /// <summary>Somebody found what was hidden. It stops answering.</summary>
        public bool Uncover(PlayerState p, string hide) { if (State.Has("found.", hide)) return false; Set("found." + hide); Tell("uncover", p, p.body.At, hide); return true; }

        /// <summary>Turns a part of the way, for a level that decides that by itself. False while somebody stands on it.</summary>
        public bool Turn(string shift, int variant) { foreach (var s in State.shifts) if (s.id == shift) { if (s.now == variant) return true; if (Used(shift)) return false; s.now = variant; s.unseen = 0f; Tell("turn", null, Place.Shift(shift).At, shift); return true; } return false; }
        /// <summary>Holds a turning part where it stands, or lets it go again.</summary>
        public void Pin(string shift, bool held) { if (held) Set("pin." + shift); else Unset("pin." + shift); }

        /// <summary>Whether somebody really sees this point, with walls and houses in between.</summary>
        public bool Looked(P3 at)
        {
            foreach (var p in State.players) { if (!p.here || p.body.mode == Mode.Sleep) continue; var i = _last.TryGetValue(p.key, out var l) ? l : default; var eye = p.body.At + new P3(0f, 1.5f, 0f); if (GorgeSight.Sees(eye, i.yaw, i.pitch, at) && GorgeSight.Clear(Ground, eye, at)) return true; } return false;
        }

        private void Deed(PlayerState p, GorgeAct a) { if (State.deeds.Count < Deeds && a.verb != "letGo" && a.verb != "wake") State.deeds.Add(new DeedState { who = p.key, verb = a.verb, target = a.target, item = a.item, at = p.body.At, clock = State.clock }); }

        /// <summary>A recording that is kept with the farm, or null.</summary>
        public GorgeTape Tape(string id) { foreach (var t in State.tapes) if (t.id == id) return t; return null; }
        /// <summary>An empty one under this name, in place of whatever was there.</summary>
        public GorgeTape Record(string id, string grip = null) { State.tapes.RemoveAll(t => t.id == id); var made = new GorgeTape { id = id, grip = grip }; State.tapes.Add(made); return made; }
        /// <summary>Lets a recording work its mechanism for this tick, seconds after its beginning. False when it is over.</summary>
        public bool Play(GorgeTape t, float seconds) { if (t.grip == null || !t.At(seconds, out _, out _, out var x, out var y)) return false; t.At(MathF.Max(0f, seconds - Tick), out _, out _, out _, out var before); Lend(t.grip, x, y, before); return true; }
    }

    /// <summary>
    /// What a body did, ten times a second: where it was, where it looked and what its hand did. Two minutes fit in about fourteen thousand letters.
    /// </summary>
    [Serializable]
    public sealed class GorgeTape
    {
        public const float Every = .1f; public const int Longest = 1200, Bytes = 9; public string id, grip, data = ""; public P3 from; // from: places are kept in centimetres from here
        [NonSerialized] private List<byte> _all; private List<byte> All => _all ??= new List<byte>(Convert.FromBase64String(data ?? ""));
        public int Count => All.Count / Bytes; public float Lasts => Math.Max(0, Count - 1) * Every;

        /// <summary>One more moment. Call it every tenth of a second. False when the tape is full.</summary>
        public bool Keep(Body b) { if (Count >= Longest) return false; if (Count == 0) from = b.At; Long(b.x - from.x); Long(b.y - from.y); Long(b.z - from.z); All.Add((byte)(int)(((b.yaw % 360f + 360f) % 360f) / 360f * 256f)); All.Add(Short(b.hx)); All.Add(Short(b.hy)); return true; }
        /// <summary>Makes the text that is saved. Call it once at the end.</summary>
        public void Close() => data = Convert.ToBase64String(All.ToArray());

        public bool At(float seconds, out P3 at, out float yaw, out float hx, out float hy)
        {
            at = from; yaw = hx = hy = 0f; if (Count == 0 || seconds < 0f || seconds > Lasts) return false; var i = Math.Min((int)(seconds / Every), Math.Max(0, Count - 2)); var j = Math.Min(i + 1, Count - 1); var t = Math.Clamp(seconds / Every - i, 0f, 1f); P3 a = Place(i), b = Place(j); at = from + P3.Between(a, b, t);
            float ya = All[i * Bytes + 6] / 256f * 360f, turn = All[j * Bytes + 6] / 256f * 360f - ya; yaw = ya + (turn - 360f * MathF.Round(turn / 360f)) * t; float xa = Hand(i, 7), ha = Hand(i, 8); hx = xa + (Hand(j, 7) - xa) * t; var next = Hand(j, 8); hy = next - ha > .8f ? ha : ha + (next - ha) * t; return true; // a hand that reaches up again jumps
        }

        private void Long(float metres) { var v = (short)Math.Clamp((int)MathF.Round(metres * 100f), short.MinValue, short.MaxValue); All.Add((byte)(v & 255)); All.Add((byte)((v >> 8) & 255)); }
        private static byte Short(float v) => (byte)(sbyte)Math.Clamp((int)MathF.Round(v * 127f), -127, 127);
        private float Hand(int i, int k) => (sbyte)All[i * Bytes + k] / 127f;
        private float Cm(int i, int k) => (short)(All[i * Bytes + k] | (All[i * Bytes + k + 1] << 8)) / 100f;
        private P3 Place(int i) => new P3(Cm(i, 0), Cm(i, 2), Cm(i, 4));
    }
}
