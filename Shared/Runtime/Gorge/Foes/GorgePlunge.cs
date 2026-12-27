using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    // Over an edge. Nobody is gone for good: it falls into the level below and waits there, and what it carried goes where its kind is kept.
    public sealed partial class GorgeGame
    {
        /// <summary>How long it hangs by its hands at least, how long a fall lasts, how long somebody has been in a level before it shows itself, and how many wait below.</summary>
        public const float ClingFor = 3f, FallsFor = 2.5f, Settles = 25f; public const int MostBelow = 3;
        private const string BelowAt = "below."; private const float Under = 1.1f, Out = .45f;
        private readonly Dictionary<string, float> _settled = new Dictionary<string, float>(); private float _below;

        /// <summary>The next level down on the main way, or null at the bottom.</summary>
        private GorgeLevel Beneath(string level) { var from = Level(level); if (from == null) return null; GorgeLevel best = null; foreach (var l in Place.Levels) if (!l.Apart && l.Layer > from.Layer && (best == null || l.Layer < best.Layer)) best = l; return best; }

        // Where nobody has been yet it catches the edge first, so that a fight never throws anybody past a closed way by accident.
        private void Topples(FoeState f, PlayerState by, float x, float z)
        {
            foreach (var p in State.players) if (Pulls(p, f)) Unhand(p); f.of = by.key; f.lean = 0f; f.life = Math.Max(1, f.life); if (Beneath(f.level) is { } below && State.Has("seen.", below.Id)) { Falls(f, by); return; }
            Drop(f); f.to = f.at; f.at += new P3(x * Out, -Under, z * Out); f.yaw = MathF.Atan2(-x, -z) * 180f / MathF.PI; Do_(f, "clings"); Tell("foeClings", by, f.at, f.kind); Revision++;
        }

        private void Falls(FoeState f, PlayerState by)
        {
            Drop(f); Warms(f.kind, -.12f); Tell("foeOver", by, f.at, f.kind); f.act = "gone"; Revision++; var below = Beneath(f.level); if (below == null || !(KindOf(f.kind)?.Wanders ?? false)) return;
            var many = 0; var next = 0; MarkState oldest = null; foreach (var m in State.marks) if (m.id.StartsWith(BelowAt, StringComparison.Ordinal)) { many++; next = Math.Max(next, m.n); if (oldest == null || m.n < oldest.n) oldest = m; } if (many >= MostBelow) State.marks.Remove(oldest);
            var made = Mark(BelowAt + ++next); made.n = next; made.f = (float)(Now + FallsFor); made.text = string.Join("|", f.kind, below.Id, by.key);
        }

        // Up again after a while, but not before the place has beaten once: there is always one good blow to be had.
        private void Clings(FoeState f) { if (f.time < MathF.Max(ClingFor, Arena(f.level).Pulse(this, f.at).Every + .5f)) return; f.at = f.to; Do_(f, "come"); Warms(f.kind, .1f); Tell("foeBack", Find(f.of), f.at, f.kind); }

        // Whoever fell waits until the others down there are gone. If somebody stands there while it falls, it lands before their eyes.
        private void Below()
        {
            _below -= Tick; if (_below > 0f) return; _below = .5f; MarkState comes = null; string[] said = null;
            foreach (var m in State.marks)
            {
                if (!m.id.StartsWith(BelowAt, StringComparison.Ordinal)) continue; var s = (m.text ?? "").Split('|'); if (s.Length != 3 || KindOf(s[0]) == null || Level(s[1]) == null) { State.marks.Remove(m); return; }
                if (!Peopled(s[1])) { _settled[s[1]] = 0f; continue; } var here = _settled.TryGetValue(s[1], out var since) ? since : 0f; if (comes == null) _settled[s[1]] = here + .5f; if (comes != null || Now < m.f || here < Settles && Now - m.f > 1.5 || State.foes.Exists(f => f.level == s[1] && !f.ghost && f.act != "gone" && f.act != "sleep" && !(KindOf(f.kind)?.Harmless ?? false))) continue; comes = m; said = s;
            }
            if (comes == null) return; var who = Find(said[2]); if (who != null && (!who.here || LevelId(who.body.At) != said[1])) who = null; P3 from = default; foreach (var p in State.players) if (p.here && LevelId(p.body.At) == said[1]) from = p.body.At;
            State.marks.Remove(comes); _settled.Remove(said[1]); var life = Math.Max(1, KindOf(said[0]).Life - 1); var f = Rouse(said[0], Shade(said[1], from, true), who?.key, life); f.level = said[1]; Do_(f, "hurt"); Tell("foeBelow", who, f.at, f.kind); Sounds(f.at, .8f, null); Revision++;
        }
    }
}
