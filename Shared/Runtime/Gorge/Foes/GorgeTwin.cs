using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    // What was lost tonight goes on without its owner. It walks their last steps, climbs home day by day, and in the end a hand decides what becomes of it.
    public sealed partial class GorgeGame
    {
        /// <summary>How long it kneels before it gets up again, how far a hand has to pull its face, and how long an open hand has to stay open to let it go.</summary>
        public const float KneelsFor = 20f, FacePull = 1.2f, FaceOpens = 1.6f; public const string Kneels = "kneels", HeldAct = "held";
        private const string TapeAt = "twin.", HabitAt = "twin.habit.", FaceAt = "foes/face", Kneeling = "kneel"; private const float FaceFar = 2.1f, FaceShut = .5f, Counters = 1.2f, FeintAt = .35f, AtHome_ = 2.5f; private const int TwinRises = 3;
        private sealed class FaceHand { public float Shut, Open, Pull; } private readonly Dictionary<string, FaceHand> _faces = new Dictionary<string, FaceHand>(); private readonly Dictionary<string, int> _told = new Dictionary<string, int>();

        /// <summary>Somebody let theirs go free, once. The bottom and the endings ask.</summary>
        public bool Freed => State.Has("twin.free");
        public GorgeHabits HabitsOf(string key)
        {
            foreach (var m in State.marks) if (Of(m.id, HabitAt, key)) { if (_habits.TryGetValue(key, out var known) && ReferenceEquals(known.text, m.text)) return known.read; var read = GorgeHabits.Read(m.text); _habits[key] = (m.text, read); return read; } return default;
        }
        private readonly Dictionary<string, (string text, GorgeHabits read)> _habits = new Dictionary<string, (string, GorgeHabits)>(); private Spot[] _shops;
        private static bool Of(string id, string what, string key) => id.Length == what.Length + key.Length && id.StartsWith(what, StringComparison.Ordinal) && id.EndsWith(key, StringComparison.Ordinal); // asked every step, so it makes no text

        // Everything it will ever know about its owner is what they did before they fell.
        private void Imprint(PlayerState p) { if (PastOf(p.key) is not { } past) return; past.Fill(Record(TapeAt + p.key)); var m = Mark(HabitAt + p.key); m.text = past.Habits().Text(); past.Clear(); }
        private void Forget(PlayerState p) { Found(p); State.marks.RemoveAll(m => m.id == HabitAt + p.key); State.tapes.RemoveAll(t => t.id == TapeAt + p.key); }

        // It is always half a beat late.
        private bool Lags(FoeState f) { var pulse = Arena(f.level).Pulse(this, f.at); var half = pulse.Turn * .5; return pulse.Turned(Now - half - Tick, Now - half); }

        // Up and down the last steps of its owner, beginning where they ended. False when it has none.
        private bool Replays(FoeState f)
        {
            GorgeTape tape = null; foreach (var t in State.tapes) if (Of(t.id, TapeAt, f.of)) tape = t; if (tape == null || tape.Lasts < 1f || !tape.At(tape.Lasts, out var end, out _, out _, out _)) return false; var s = (float)(f.time % (tape.Lasts * 2f)); s = s < tape.Lasts ? tape.Lasts - s : s - tape.Lasts; if (!tape.At(s, out var at, out var yaw, out _, out _)) return false;
            var to = f.home + (at - end); if (P3.Flat(to, f.at) > .12f) Toward(f, to, 5f); else f.yaw = yaw; return true;
        }

        private void Mirror(FoeState f)
        {
            var p = Find(f.of); if (p == null || !p.here || !p.twin) { f.act = "gone"; return; } if (f.act == Kneels) { if (f.time > KneelsFor) { f.life = TwinRises; Do_(f, "come"); Tell("twinRises", p, f.at); } return; } if (f.act == HeldAct) { Decides(f, p); return; } if (Reels(f)) return; var b = p.body; var far = (b.At - f.at).Length;
            if (f.act == "dance") { if (far < 4.5f && b.mode == Mode.Walk && p.safe <= 0f && Fit(p)) { Do_(f, "come"); Tell("twinSeen", p, f.at); } else if (f.level != Party_ && f.step == 0) Replays(f); return; } if (!Fit(p) || far > 24f) { if (f.level != Party_) f.home = f.at; f.step = 1; Do_(f, "dance"); return; }
            var h = HabitsOf(p.key); if (f.act == "wind") { f.yaw = Way(f.at, b.At); if (h.Feints && f.step % 3 == 2 && f.time > FeintAt) { f.step++; Do_(f, "come"); f.time = -.3f; return; } if (f.time >= Arena(f.level).Warn && Lags(f)) { f.step++; Reach_(f, p, far); } return; }
            if (far < 1.8f && f.time > 0f) { Do_(f, "wind"); Tell("wind", p, f.at, f.kind); return; } var r = (_last.TryGetValue(p.key, out var i) ? i.yaw : b.yaw) * MathF.PI / 180f; var to = b.At; if (h.Side != 0 && far > 2f) to += new P3(MathF.Cos(r) * h.Side * Counters, 0f, -MathF.Sin(r) * h.Side * Counters); // it already stands where its owner dodges to
            Toward(f, to, b.pose == 1 ? .8f : 2.7f); // it cannot help dancing when its owner does
        }

        // It knows every blow that is not on the beat, because it would have done the same, and the one stroke its owner trusted most.
        private bool Expects(FoeState f, PlayerState by, bool strong, GorgeBlow blow)
        {
            if (f.act == Kneels || f.act == HeldAct) return true; if (f.act == "dance") Do_(f, "come"); var habit = strong && blow.Way != null && by.key == f.of && blow.Way == HabitsOf(by.key).Way; if (strong && !habit) return false; Shove(by, f.at, 0f); Tell(habit ? "mirrorHabit" : "mirror", by, f.at); return true;
        }

        private void Kneel(FoeState f) { f.life = 1; f.lean = f.pull = f.speed = 0f; Do_(f, Kneels); if (Find(f.of) is { } robbed) Tell("twinKneels", robbed, f.at); Revision++; }

        // ---- the face in the hand ----

        private FoeState Kneeler(PlayerState p) { foreach (var f in State.foes) if (f.kind == Twin && f.act == Kneels && f.of == p.key && (f.at - p.body.At).Length < FaceFar) return f; return null; }
        internal GorgeReply Face_(PlayerState p)
        {
            if (p.body.mode != Mode.Walk) return GorgeReply.No("no.hands"); var f = Kneeler(p); if (f == null) return Pullable(p)?.kind == Mute ? Pull_(p) : GorgeReply.No("no.face"); Do_(f, HeldAct); f.pull = 0f; Led(p, Level("foes"), "face"); var b = p.body; b.yaw = Way(b.At, f.at); b.hx = b.lx = 0f; b.hy = b.reach = b.ly = b.lreach = 1f; b.loosed = true; b.left = false; _faces[p.key] = new FaceHand(); Tell("faceHeld", p, f.at); return GorgeReply.Yes();
        }

        /// <summary>The hands at a face, on the host and as a guess at a guest.</summary>
        internal bool Faces(Body b, GorgeInput input)
        {
            if (input.jump) return false; FoeState f = null; foreach (var x in State.foes) if (x.act == HeldAct && P3.Flat(x.at, b.At) < FaceFar + 1f) f = x; if (f == null) return false; b.reach = b.hy; b.lreach = b.ly; b.loosed = input.loosed; b.left = input.left; (b.hx, b.hy) = Arm(input.hx, input.hy); if (b.left) (b.lx, b.ly) = Arm(input.lx, input.ly); b.yaw = Way(b.At, f.at); return true;
        }

        // Pull, and it is theirs again. A hand that has held it and then stays open lets it go. Whoever only steps back finds it kneeling as before.
        private void Decides(FoeState f, PlayerState p)
        {
            var b = p.body; if (b.mode != Mode.Led || b.on != FaceAt || !_faces.TryGetValue(p.key, out var hand)) { _faces.Remove(p.key); f.pull = 0f; Do_(f, Kneels); return; }
            var shut = !b.loosed || b.left; if (shut) { hand.Shut += Tick; hand.Open = 0f; hand.Pull += (b.loosed ? 0f : MathF.Max(0f, b.reach - b.hy)) + (b.left ? MathF.Max(0f, b.lreach - b.ly) : 0f); } else if (hand.Shut > FaceShut) hand.Open += Tick; f.pull = MathF.Min(1f, hand.Pull / FacePull); f.lean = MathF.Min(.9f, hand.Open / FaceOpens);
            if (hand.Pull < FacePull && hand.Open < FaceOpens) return; _faces.Remove(p.key); Free(b); State.Flag("twin.met"); p.twin = false; Forget(p); Revision++; f.pull = f.lean = 0f;
            if (hand.Pull >= FacePull) { b.loss[Sense.Names] = 0f; foreach (var s in p.kept) GorgeItems.Add(Fits(p.basket, s.id, s.n) ? p.basket : State.chest, s.id, s.n); p.kept.Clear(); Tell("untwinned", p, f.at); f.act = "gone"; return; }
            b.loss[Sense.Names] = MathF.Min(b.loss[Sense.Names], .4f); foreach (var s in p.kept) GorgeItems.Add(State.chest, s.id, s.n); p.kept.Clear(); State.Flag("twin.free"); State.Flag("twin.free." + p.key); Tell("twinFreed", p, f.at); Do_(f, "leave"); // it takes the rest home, as it did every night
        }

        // ---- the way home ----

        /// <summary>The level a player's twin is in, or null while nobody wears their face.</summary>
        public string TwinLevel(PlayerState p) => p.twin ? Lost(p).level : null;

        // Every night it comes one level higher, until it sits where its owner eats.
        private void Rises(PlayerState p)
        {
            var from = Level(Lost(p).level); GorgeLevel above = null; foreach (var l in Place.Levels) if (!l.Apart && l.Layer < from.Layer && (above == null || l.Layer > above.Layer)) above = l; if (above == null || !Haunt(above, out var at)) return; Lost(p, above.Id, at); if (p.here && above.Layer == 0) Tell("twinHome", p, at);
        }
        private bool Haunt(GorgeLevel level, out P3 at)
        {
            at = default; foreach (var kind in level.Layer == 0 ? new[] { "stove", "bed" } : new[] { "phone", "find" }) foreach (var s in Place.Kind(kind)) if (LevelId(s.At) == level.Id) for (var a = 0; a < 8; a++) { var x = s.At + new P3(MathF.Sin(a * .785f) * 1.3f, 0f, MathF.Cos(a * .785f) * 1.3f); if (Ground.Stand(x.x, x.y, x.z, out var y) && MathF.Abs(y - s.At.y) < .5f) { at = new P3(x.x, y, x.z); return true; } } return false;
        }

        // Those who sell things have just seen them, although they have not been here.
        private void Seen_() { foreach (var p in State.players) { if (!p.here || !p.twin || _told.TryGetValue(p.key, out var day) && day == State.day) continue; foreach (var s in _shops ??= System.Linq.Enumerable.ToArray(Place.Kind("shop"))) if ((s.At - p.body.At).Length < AtHome_ && Lost(p).level is ("town" or "farm")) { _told[p.key] = State.day; Tell("justHere", p, s.At); } } }

        // ---- a hand up ----

        /// <summary>How long somebody kneels before they fall, and how near a friend has to be for that.</summary>
        public const float FriendFor = 3f, FriendFar = 6f; private readonly Dictionary<string, double> _knelt = new Dictionary<string, double>();
        /// <summary>Out of breath, on one knee, waiting for a friend.</summary>
        public static bool OnKnee(Body b) => b.mode == Mode.Led && b.on == "foes/" + Kneeling;
        private bool Befriended(PlayerState p) { foreach (var o in State.players) if (o != p && o.here && o.body.breath > 0f && !OnKnee(o.body) && o.body.mode != Mode.Sleep && (o.body.At - p.body.At).Length < FriendFar) return true; return false; }

        private void Fall(PlayerState p)
        {
            // The blow that takes the last breath has just thrown them off their feet: they kneel where they stood. Whoever really falls through the air does not.
            var b = p.body; if (!OnKnee(b) && (b.mode != Mode.Air || (b.At - b.leap).Length < 1f) && Befriended(p)) { if (b.mode == Mode.Air) b.At = b.leap; Unhand(p); Led(p, Level("foes"), Kneeling); p.body.pose = 0; _knelt[p.key] = Now + FriendFor; Tell("kneel", p, p.body.At); return; } Sinks(p);
        }
        private void Knees() { foreach (var p in State.players) { if (!OnKnee(p.body)) { continue; } p.body.breath = 0f; if (!p.here || _knelt.TryGetValue(p.key, out var till) && Now < till && Befriended(p)) continue; _knelt.Remove(p.key); Sinks(p); } }

        private PlayerState Sunk(PlayerState p) { foreach (var o in State.players) if (o != p && o.here && OnKnee(o.body) && (o.body.At - p.body.At).Length < FaceFar) return o; return null; }
        internal GorgeReply Lifts(PlayerState p)
        {
            if (p.body.mode != Mode.Walk) return GorgeReply.No("no.hands"); var o = Sunk(p); if (o == null) return GorgeReply.No("no.lift"); if (p.body.breath < 10f) return GorgeReply.No("no.breath"); p.body.breath -= 10f; _knelt.Remove(o.key); Free(o.body); o.body.breath = 35f; o.body.flow = 0; o.safe = 2f; Tell("lifted", o, o.body.At); Revision++; return GorgeReply.Yes();
        }
    }
}
