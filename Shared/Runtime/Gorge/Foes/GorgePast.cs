using System;
using System.Globalization;

namespace StorybookFarm.Gorge
{
    /// <summary>One step of somebody: where they were, what they held, which way the hands went and how hard.</summary>
    public struct GorgeMoment
    {
        public P3 At; public float Yaw, Hx, Hy, Lx, Ly, Push; public string Mode, On, Way; // On: what the hands were on. Way: the stroke that landed in this step, null for none or for a blow without one
        public bool Loosed, Left, Holds, Raised, Struck, Beat; // Loosed: the right hand open. Left: the left one closed. Struck: a blow, and Beat: it fell on the beat
    }

    /// <summary>What somebody does again and again without knowing it.</summary>
    public struct GorgeHabits
    {
        public string Way; public int Side; public bool Feints; // the stroke they trust most, the side they dodge to (1 right, -1 left, 0 none), and whether they lift a tool without striking
        public string Text() => string.Join("|", Way ?? "", Side.ToString(CultureInfo.InvariantCulture), Feints ? "1" : "0");
        public static GorgeHabits Read(string text) { var s = (text ?? "").Split('|'); if (s.Length != 3 || !int.TryParse(s[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var side)) return default; return new GorgeHabits { Way = s[0].Length == 0 ? null : s[0], Side = Math.Sign(side), Feints = s[2] == "1" }; }
    }

    /// <summary>The last forty seconds of somebody, step by step, oldest first. Whatever has to do again what they did reads it here; nothing of it is saved.</summary>
    public sealed class GorgePast
    {
        public const float Lasts = 40f; public static readonly int Most = (int)MathF.Round(Lasts / GorgeGame.Tick); private const int Trusts = 3; private const float Drift = 2f;
        private readonly GorgeMoment[] _all = new GorgeMoment[Most]; private int _first;
        public int Count { get; private set; }
        public GorgeMoment this[int i] => _all[(_first + i) % Most];

        public void Add(in GorgeMoment m) { _all[(_first + Count) % Most] = m; if (Count < Most) Count++; else _first = (_first + 1) % Most; }
        public void Clear() => Count = _first = 0;

        /// <summary>What they were doing so many seconds ago. False when that is longer ago than it remembers.</summary>
        public bool Ago(float seconds, out GorgeMoment m) { var i = Count - 1 - (int)MathF.Round(seconds / GorgeGame.Tick); if (seconds < 0f || i < 0) { m = default; return false; } m = this[i]; return true; }

        /// <summary>The same as a recording that is kept with the farm. Only the way since the last jump from one place to another is told.</summary>
        public void Fill(GorgeTape tape)
        {
            var from = 0; for (var i = 1; i < Count; i++) if ((this[i].At - this[i - 1].At).Length > 2f) from = i; var every = (int)MathF.Round(GorgeTape.Every / GorgeGame.Tick); var b = new Body();
            for (var i = from + (Count - 1 - from) % every; i < Count; i += every) { var m = this[i]; b.At = m.At; b.yaw = m.Yaw; b.hx = m.Hx; b.hy = m.Hy; if (!tape.Keep(b)) break; } tape.Close();
        }

        public GorgeHabits Habits()
        {
            var ways = new[] { Swung.Left, Swung.Right, Swung.Over, Swung.Under, Swung.Thrust }; var many = new int[ways.Length]; var all = 0; var side = 0f; var lifted = 0; var held = false; var used = false;
            for (var i = 0; i < Count; i++)
            {
                var m = this[i]; if (m.Struck && m.Way != null) { many[Array.IndexOf(ways, m.Way)]++; all++; } if (m.Holds) { if (!held) used = false; used |= m.Struck; } else if (held && !used) lifted++; held = m.Holds;
                if (i == 0) continue; var d = m.At - this[i - 1].At; if (d.x * d.x + d.z * d.z > 1f) continue; var r = m.Yaw * MathF.PI / 180f; side += d.x * MathF.Cos(r) - d.z * MathF.Sin(r);
            }
            var best = 0; for (var i = 1; i < many.Length; i++) if (many[i] > many[best]) best = i; return new GorgeHabits { Way = many[best] >= Trusts && many[best] * 2 >= all ? ways[best] : null, Side = MathF.Abs(side) < Drift ? 0 : side > 0f ? 1 : -1, Feints = lifted >= 2 };
        }
    }

    public sealed partial class GorgeGame
    {
        private readonly System.Collections.Generic.Dictionary<string, GorgePast> _pasts = new System.Collections.Generic.Dictionary<string, GorgePast>(); private readonly System.Collections.Generic.Dictionary<string, (string way, float push, bool beat)> _blows = new System.Collections.Generic.Dictionary<string, (string, float, bool)>();

        /// <summary>The last forty seconds of a player, or null before their first step. Only a host has it.</summary>
        public GorgePast PastOf(string key) => _pasts.TryGetValue(key, out var past) ? past : null;

        private void Remembers()
        {
            foreach (var p in State.players)
            {
                if (!p.here || p.body.mode == Mode.Sleep) continue; if (!_pasts.TryGetValue(p.key, out var past)) _pasts[p.key] = past = new GorgePast(); var b = p.body; var struck = _blows.TryGetValue(p.key, out var blow);
                past.Add(new GorgeMoment { At = b.At, Yaw = b.mode == Mode.Walk && _last.TryGetValue(p.key, out var i) ? i.yaw : b.yaw, Hx = b.hx, Hy = b.hy, Lx = b.lx, Ly = b.ly, Mode = b.mode, On = b.on, Loosed = b.loosed, Left = b.left, Holds = b.holds, Raised = b.raised, Struck = struck, Way = blow.way, Push = blow.push, Beat = blow.beat });
            }
            _blows.Clear();
        }
    }
}
