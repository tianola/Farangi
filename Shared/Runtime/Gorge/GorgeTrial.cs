using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybookFarm.Gorge
{
    /// <summary>One thing that has to be true. Lapses: only as long as it stays true, so that several hands must hold at the same time.</summary>
    public sealed class TrialStep { public string Id; public string[] After = new string[0]; public Func<GorgeGame, bool> Done; public bool Lapses; public P3 At; }

    /// <summary>
    /// What stands between a level and the next one. When every step is done its gate opens for good and the farm owns its gift.
    /// Ropes, cars, floors and mechanisms name the gate they wait for; a gate that no trial owns is open.
    /// </summary>
    public sealed class Trial
    {
        public string Id, Gate, Gift; public TrialStep[] Steps = new TrialStep[0];
        public float Below = float.MinValue; // whoever has already been deeper than this has passed, whatever an older save says
    }

    /// <summary>Something a level remembers, saved with the farm.</summary>
    [Serializable] public sealed class MarkState { public string id, text; public int n; public float f; }

    /// <summary>Something a level moves about. Everybody sees it in every tick; it is not saved.</summary>
    [Serializable] public sealed class MoverState { public string id, kind, act, of; public P3 at; public float yaw, f; public MoverState Copy() => (MoverState)MemberwiseClone(); }

    public sealed partial class GorgeGame
    {
        // ---- what a level remembers ----

        public MarkState Mark(string id) { foreach (var m in State.marks) if (m.id == id) return m; var made = new MarkState { id = id }; State.marks.Add(made); return made; }
        public MoverState Mover(string id, string kind = null) { foreach (var m in State.movers) if (m.id == id) return m; if (kind == null) return null; var made = new MoverState { id = id, kind = kind }; State.movers.Add(made); return made; }
        /// <summary>Sets a flag from a level and tells every guest.</summary>
        public void Set(string flag) { if (State.Has(flag)) return; State.Flag(flag); Revision++; }
        public void Unset(string flag) { if (State.flags.Remove(flag)) Revision++; }
        public void Changed() => Revision++;

        /// <summary>
        /// One more key of something that wants an order. True when the last right one falls. A wrong one begins again, and counts as the first when it is the first.
        /// </summary>
        public bool Next(string id, string key, string[] order)
        {
            var m = Mark(id); Revision++; if (m.n < order.Length && order[m.n] == key) { m.n++; if (m.n < order.Length) { Tell("right", null, default, id); return false; } m.n = 0; Tell("whole", null, default, id); return true; }
            m.n = order[0] == key ? 1 : 0; m.f++; Tell("wrong", null, default, id); return false;
        }

        // ---- gates ----

        public IEnumerable<Trial> Trials => Place.Trials;
        public bool Passed(Trial t) => State.Has("gate.", t.Gate);
        public bool Did(Trial t, string step) => State.Has("did.", t.Id + "." + step);
        public bool Owns(string gift) => State.Has("gift.", gift);
        /// <summary>Whether a gate stands open. Null is no gate at all.</summary>
        public bool Unlocked(string gate) { if (gate == null || State.Has("gate.", gate)) return true; foreach (var t in Place.Trials) if (t.Gate == gate) return false; return true; }
        private static string Locked(string gate) => GorgeText.Has("no.gate." + gate) ? "no.gate." + gate : "no.gate";
        /// <summary>For ways: whether this rope or car can be used by somebody who stands at it.</summary>
        public bool Usable(string id) { var c = Place.Climb(id); return c != null ? Unlocked(c.Gate) : Open(id); }

        private void Tries()
        {
            foreach (var t in Place.Trials)
            {
                if (Passed(t)) continue; var all = true;
                foreach (var s in t.Steps)
                {
                    var did = Did(t, s.Id); if (did && !s.Lapses) continue; var ready = true; foreach (var a in s.After) if (!Did(t, a)) ready = false; var now = ready && s.Done(this);
                    if (now != did) { var flag = "did." + t.Id + "." + s.Id; if (now) State.Flag(flag); else State.flags.Remove(flag); Revision++; Tell(now ? "step" : "unstep", null, s.At, t.Id + "." + s.Id); } if (!now) all = false;
                }
                if (all) Pass(t);
            }
        }

        private void Pass(Trial t) { State.Flag("gate." + t.Gate); if (t.Gift != null) State.Flag("gift." + t.Gift); Revision++; Tell("gate", null, t.Steps.Length > 0 ? t.Steps[t.Steps.Length - 1].At : default, t.Gate); }

        // An older farm that has been further down never finds a closed gate behind it.
        private void Known() { foreach (var t in Place.Trials) if (!Passed(t) && State.players.Any(p => p.deepest < t.Below)) { State.Flag("gate." + t.Gate); if (t.Gift != null) State.Flag("gift." + t.Gift); } }
    }
}
