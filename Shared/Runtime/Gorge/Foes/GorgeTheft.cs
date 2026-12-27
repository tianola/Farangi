using System;
using System.Collections.Generic;
using System.Globalization;

namespace StorybookFarm.Gorge
{
    /// <summary>Something that was carried off for good and lies in another level until a hand picks it up.</summary>
    public struct GorgeFallen { public string Id, Who, Part, Level; public float Took; public P3 At; }

    // What exactly is taken: one colour, one sound, one letter, a face. How much is gone stays in Body.loss; which part it was is saved beside it.
    public sealed partial class GorgeGame
    {
        public const float MostLost = .9f; public const int MostFallen = 6; private const float TookOnce = .3f, SnatchFar = 3.4f, SnatchLeast = 1.2f, Healed = .01f;
        private const string MissingAt = "theft.", FallenAt = "fallen.";
        private static readonly string[][] Parts = { new[] { "breath" }, new[] { "colour.red", "colour.yellow", "colour.blue" }, new[] { "sound.steps", "sound.whistle", "sound.voice", "sound.rhythm" }, null, new[] { "face" } };
        private static readonly string[] Keeps = { "town", "fronts", "forest", "stage", "sea" }; // which level keeps which sense
        private float _heal;

        /// <summary>The sense a part belongs to, or -1.</summary>
        public static int SenseOf(string part) { if (part == null) return -1; if (part.StartsWith("letter.", StringComparison.Ordinal)) return Sense.Names; for (var i = 0; i < Parts.Length; i++) if (Parts[i] != null && Array.IndexOf(Parts[i], part) >= 0) return i; return -1; }
        /// <summary>How a part is called on the screen. Every letter has the same words.</summary>
        public static string PartName(string part) => part != null && part.StartsWith("letter.", StringComparison.Ordinal) ? "part.letter" : "part." + part;

        /// <summary>What somebody lacks right now, such as colour.red or letter.2, the third letter of the name.</summary>
        public string[] Missing(PlayerState p) { var m = MarkOf(MissingAt, p.key); return string.IsNullOrEmpty(m?.text) ? Array.Empty<string>() : m.text.Split(','); }
        public bool Lacks(PlayerState p, string part) => Array.IndexOf(Missing(p), part) >= 0;

        private MarkState MarkOf(string kind, string key) { foreach (var m in State.marks) if (m.id.Length == kind.Length + key.Length && m.id.StartsWith(kind, StringComparison.Ordinal) && m.id.EndsWith(key, StringComparison.Ordinal)) return m; return null; }
        private void Lack(PlayerState p, string part) { if (part == null || Lacks(p, part)) return; var m = Mark(MissingAt + p.key); m.text = string.IsNullOrEmpty(m.text) ? part : m.text + "," + part; Revision++; }
        private void Regain(PlayerState p, Func<string, bool> which) { var m = MarkOf(MissingAt, p.key); if (m == null) return; var left = Array.FindAll(Missing(p), x => !which(x)); if (left.Length == 0) State.marks.Remove(m); else m.text = string.Join(",", left); Revision++; }

        // Something is always left to play with. What the way up has taken beyond that stays as it is.
        private static float Take(Body b, int sense, float much) { var took = MathF.Max(0f, MathF.Min(much, MostLost - b.loss[sense])); b.loss[sense] += took; return took; }

        private string Part(PlayerState p, int sense)
        {
            var all = Parts[sense]; if (all == null) { var letters = new List<string>(); for (var i = 0; i < (p.name?.Length ?? 0); i++) if (char.IsLetter(p.name[i])) letters.Add("letter." + i); all = letters.ToArray(); } var free = Array.FindAll(all, x => !Lacks(p, x)); return free.Length == 0 ? all.Length == 0 ? null : all[State.Roll(all.Length)] : free[State.Roll(free.Length)];
        }

        // True when it got something. It hangs between the two like a thread at first, see Snatch.
        private bool Rob(FoeState f, PlayerState p, int sense)
        {
            if (sense == Sense.Sound && Choired) return false; var took = Take(p.body, sense, TookOnce); if (took <= 0f) return false; f.took = took; f.has = sense.ToString(CultureInfo.InvariantCulture); f.of = p.key; f.part = f.level == Party_ && sense == Sense.Sound && !Lacks(p, Rhythm) ? Rhythm : f.kind == Echo ? Wants(p) : Part(p, sense); if (f.part == Rhythm) f.step = 0; Lack(p, f.part); Tell("robbed", p, f.at, f.part == null ? "sense." + sense : PartName(f.part)); return true;
        }

        // From a foe back to whoever it belongs to, and a little more for the trouble.
        private void GiveBack(FoeState f, float more = .1f)
        {
            if (f.has == null || !int.TryParse(f.has, out var sense) || Find(f.of) is not { } owner) { f.has = f.part = null; return; }
            var l = owner.body.loss; l[sense] = MathF.Max(0f, l[sense] - f.took - more); var part = f.part; if (part != null) Regain(owner, x => x == part); Tell("backAgain", owner, f.at, part == null ? "sense." + sense : PartName(part)); f.has = f.part = null; f.took = 0f; Revision++;
        }

        /// <summary>How long a theft can still be grabbed out of the air here: one beat, or as many as it takes to get back on the feet.</summary>
        private float Thread(FoeState f) { var beat = Arena(f.level).Pulse(this, f.at).Turn; return beat * MathF.Ceiling(SnatchLeast / beat); }
        private bool Hangs(FoeState f) => f.act == "flee" && f.has != null && f.time < Thread(f);

        private FoeState Snatchable(PlayerState p) { foreach (var f in State.foes) if (Hangs(f) && f.of == p.key && (f.at - p.body.At).Length < SnatchFar) return f; return null; }
        internal GorgeReply Snatch(PlayerState p) { if (p.body.mode != Mode.Walk) return GorgeReply.No("no.hands"); var f = Snatchable(p); if (f == null) return GorgeReply.No("no.thread"); GiveBack(f, 0f); Do_(f, "miss"); Tell("snatched", p, p.body.At); return GorgeReply.Yes(); }

        // ---- what got away ----

        // It lies in the level that keeps its kind. Beyond the most that can lie about, the oldest is forgotten and only sleep brings it back.
        private void Drop(FoeState f)
        {
            if (f.has == null || !int.TryParse(f.has, out var sense) || Find(f.of) is not { } owner) return; if (Temper(f.kind) > .5f && f.level != null && !State.Has("kindly.", f.level)) { State.Flag("kindly." + f.level); GiveBack(f, 0f); Tell("kindly", owner, f.at); return; } Tell("tookAway", owner, f.at, f.part == null ? "sense." + sense : PartName(f.part)); if (f.part == null) return;
            var level = Keeps[sense]; if (Collects(f, owner, level)) return; if (Arena(level).Rest(this, sense) is not { } at && !Lay(level, out at)) return; Leave(f, owner, level, at);
        }
        // The thing itself, on the floor of a level.
        private void Leave(FoeState f, PlayerState owner, string level, P3 at)
        {
            var mine = 0; MarkState oldest = null; foreach (var m in State.marks) if (Read(m, out var x) && x.Who == owner.key) { mine++; if (oldest == null || m.n < oldest.n) oldest = m; } if (mine >= MostFallen) State.marks.Remove(oldest);
            var next = 0; foreach (var m in State.marks) if (m.id.StartsWith(FallenAt, StringComparison.Ordinal)) next = Math.Max(next, m.n); next++; var made = Mark(FallenAt + next); made.n = next; made.f = f.took; made.text = string.Join("|", f.part, level, N(at.x), N(at.y), N(at.z), owner.key); f.has = f.part = null; Revision++;
        }
        private static string N(float v) => v.ToString("R", CultureInfo.InvariantCulture);

        // Where other lost things lie, not on top of one another and not at anybody's feet while there is room.
        private bool Lay(string level, out P3 at)
        {
            at = default; var found = false; var most = -1f; foreach (var s in Place.Spots) { if (s.Kind != "find" && s.Kind != "phone" || LevelId(s.At) != level || !Ground.Stand(s.At.x, s.At.y, s.At.z, out _)) continue; var least = 20f; foreach (var x in Fallen()) least = MathF.Min(least, (x.At - s.At).Length); foreach (var p in State.players) if (p.here) least = MathF.Min(least, (p.body.At - s.At).Length); least += State.Roll(100) * .05f; if (least > most) { most = least; at = s.At; found = true; } } return found;
        }

        private static bool Read(MarkState m, out GorgeFallen x)
        {
            x = default; if (!m.id.StartsWith(FallenAt, StringComparison.Ordinal)) return false; var s = (m.text ?? "").Split(new[] { '|' }, 6); if (s.Length != 6 || SenseOf(s[0]) < 0 || !F(s[2], out var a) || !F(s[3], out var b) || !F(s[4], out var c)) return false;
            x = new GorgeFallen { Id = m.id, Who = s[5], Part = s[0], Level = s[1], Took = m.f, At = new P3(a, b, c) }; return true; static bool F(string t, out float v) => float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }
        /// <summary>Everything that lies about, for the screen as well.</summary>
        public IEnumerable<GorgeFallen> Fallen() { foreach (var m in State.marks) if (Read(m, out var x)) yield return x; }

        /// <summary>Picks up what lies here. A friend's thing goes back to the friend.</summary>
        internal GorgeReply Reclaim(PlayerState p)
        {
            if (p.body.mode != Mode.Walk) return GorgeReply.No("no.hands"); GorgeFallen? near = null; var far = Reach + .3f; foreach (var x in Fallen()) if (MathF.Abs(x.At.y - p.body.y) < 1.5f && P3.Flat(x.At, p.body.At) < far) { far = P3.Flat(x.At, p.body.At); near = x; } if (near is not { } it) return GorgeReply.No("no.empty");
            State.marks.RemoveAll(m => m.id == it.Id); if (it.Who != p.key && Find(it.Who) == null) Warms(Thief, -.05f); if (Find(it.Who) is { } owner) { var sense = SenseOf(it.Part); owner.body.loss[sense] = MathF.Max(0f, owner.body.loss[sense] - it.Took); Regain(owner, x => x == it.Part); Tell("backAgain", owner, it.At, PartName(it.Part)); } Revision++; return GorgeReply.Yes();
        }

        // What sleep and food have healed is not missing any more, and nothing of it lies about.
        private void Heal()
        {
            _heal -= Tick; if (_heal > 0f) return; _heal = 1f; foreach (var p in State.players)
            {
                if (MarkOf(MissingAt, p.key) == null) continue; for (var i = 0; i < Sense.Count; i++) if (p.body.loss[i] <= Healed && Array.Exists(Missing(p), x => SenseOf(x) == i)) { var sense = i; Regain(p, x => SenseOf(x) == sense); State.marks.RemoveAll(m => Read(m, out var x) && x.Who == p.key && SenseOf(x.Part) == sense); foreach (var f in State.foes) if (f.of == p.key && SenseOf(f.part) == sense) { f.has = f.part = null; if (f.act == "flee") Do_(f, "leave"); } }
            }
        }
    }
}
