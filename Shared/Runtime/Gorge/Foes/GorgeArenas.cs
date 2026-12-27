using System;
using System.Collections.Generic;
using System.Globalization;

namespace StorybookFarm.Gorge
{
    // Where a fight happens and who knows how to fight: one arena for every level, one kind for every foe.
    public sealed partial class GorgeGame
    {
        private const string Party_ = "rave", LostAt = "foes.twin."; private const float PassedBy = 3f;
        private Dictionary<string, GorgeArena> _arenas; private Dictionary<string, GorgeFoe> _kinds; private readonly Dictionary<(string who, string level), P3> _passed = new Dictionary<(string, string), P3>();

        // The place itself, and not what the player remembers: a border counts only after a while, a fight at once.
        private string LevelId(P3 at) => GorgeMap.Party(at) ? Party_ : Place.LevelAt(at)?.Id ?? "";
        private GorgeArena ArenaAt(P3 at) => Arena(LevelId(at));
        internal GorgeArena Arena(string level) { if (_arenas == null) Learn(); return _arenas.TryGetValue(level ?? "", out var a) ? a : GorgeArena.Usual(level); }
        private GorgeFoe KindOf(string kind) { if (_kinds == null) Learn(); return kind != null && _kinds.TryGetValue(kind, out var k) ? k : null; }

        /// <summary>How far the pulse of the place is where a foe stands, 0 to 1: its body beats when a blow at it counts.</summary>
        public float BeatOf(FoeState f) => Arena(f.level ?? LevelId(f.at)).Pulse(this, f.at).Part(Now);
        /// <summary>The level whose foe this is, or null for the five that go everywhere.</summary>
        public string HomeOf(string kind) { foreach (var level in Place.Levels) if (level is IGorgeFights own) foreach (var k in own.Arena.Foes) if (k.Kind == kind) return level.Id; return KindOf(kind)?.Home; }
        public bool Knows(string kind) => KindOf(kind) != null;

        private void Learn()
        {
            _arenas = new Dictionary<string, GorgeArena>(); _kinds = new Dictionary<string, GorgeFoe>(); void Know(GorgeFoe k) { if (_kinds.ContainsKey(k.Kind)) throw new InvalidOperationException("two foes are called " + k.Kind); _kinds.Add(k.Kind, k); }
            Know(new Old(Thief, 4, (g, f) => g.Steal(f))); Know(new Old(Horn, 8, (g, f) => g.Hoot(f), .8f)); Know(new Old(Hand, 3, (g, f) => g.Work(f))); Know(new Old(Twin, 7, (g, f) => g.Mirror(f))); Know(new Old(Giant, GiantLife, (g, f) => g.Lumber(f), 1f));
            Know(new EchoFoe()); Know(new MuteFoe()); Know(new TiedFoe()); Know(new UnpaidFoe()); Know(new LoadedFoe()); Know(new ChoirFoe());
            foreach (var level in Place.Levels) { var arena = level is IGorgeFights own ? own.Arena : GorgeArena.Usual(level.Id); _arenas[level.Id] = arena; foreach (var k in arena.Foes) Know(k); }
        }

        // The five that were here before the others.
        private sealed class Old : GorgeFoe
        {
            private readonly string _kind; private readonly int _life; private readonly float _loud; private readonly Action<GorgeGame, FoeState> _step; public Old(string kind, int life, Action<GorgeGame, FoeState> step, float loud = .5f) { _loud = loud; _kind = kind; _life = life; _step = step; }
            public override string Kind => _kind; public override int Life => _life; public override float Loud => _loud; public override bool Pulls => _kind != Giant && _kind != Twin; public override bool Wanders => _kind == Thief || _kind == Horn; public override float Gentle => _kind == Hand ? .75f : 0f; public override float Strength => _kind == Hand ? .22f : base.Strength;
            public override bool Yields(GorgeGame g, FoeState f) => base.Yields(g, f) || _kind == Hand && f.has == null && (f.act == "come" || f.act == "press"); public override void Step(GorgeGame g, FoeState f) => _step(g, f);
        }

        // ---- where one wakes up ----

        // Remembers where somebody came into a level, and then the last telephone they walked past.
        private void Passing()
        {
            foreach (var p in State.players)
            {
                if (!p.here || p.body.mode != Mode.Walk) continue; var at = p.body.At; var key = (p.key, LevelId(at)); if (!_passed.ContainsKey(key)) _passed[key] = at;
                foreach (var s in Place.Spots) if ((s.Kind == "phone" || s.Kind == "wake") && MathF.Abs(s.At.y - at.y) < 1.5f && P3.Flat(s.At, at) < PassedBy) _passed[key] = s.At;
            }
        }

        // Only places they have already stood in, so that losing never carries anybody past something closed.
        private P3 Wake(PlayerState p, string level)
        {
            var b = p.body; if (p.rest != null && Refuge(p.rest) is { } own && LevelId(own.At) == level) return own.At; if (Arena(level).Wake(this, p) is { } said) return said;
            if (_passed.TryGetValue((p.key, level), out var last) && Ground.Stand(last.x, last.y, last.z, out _)) return last; return b.mode == Mode.Air ? b.leap : b.At;
        }

        // ---- where a face was lost ----

        private void Lost(PlayerState p, string level, P3 at) => Mark(LostAt + p.key).text = string.Join("|", level, at.x.ToString("R", CultureInfo.InvariantCulture), at.y.ToString("R", CultureInfo.InvariantCulture), at.z.ToString("R", CultureInfo.InvariantCulture));
        private void Found(PlayerState p) => State.marks.RemoveAll(m => m.id == LostAt + p.key);

        // A farm from before the other levels had fights lost every face at the party.
        private (string level, P3 at) Lost(PlayerState p)
        {
            foreach (var m in State.marks) if (m.id.StartsWith(LostAt, StringComparison.Ordinal) && m.id.Length == LostAt.Length + p.key.Length && m.id.EndsWith(p.key, StringComparison.Ordinal))
                {
                    var s = (m.text ?? "").Split('|'); if (s.Length == 4 && s[0] != Party_ && F(s[1], out var x) && F(s[2], out var y) && F(s[3], out var z)) return (s[0], new P3(x, y, z));
                }
            return (Party_, p.body.At); bool F(string t, out float v) => float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }
    }
}
