using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>Every stolen sound in one nest. It throws the blows of somebody's last fight back at them, one at a time, and falls silent lobe by lobe when each is answered with the same stroke.</summary>
    public sealed class ChoirFoe : GorgeFoe
    {
        public override string Kind => GorgeGame.Choir;
        public override int Life => GorgeGame.Lobes;
        public override float Loud => .9f;
        public override float Mass => 6f;
        public override bool Pulls => false;
        public override bool Wanders => false;
        public override string Home => "forest";
        public override void Step(GorgeGame g, FoeState f) => g.Sings(f);
    }

    // It stands where it grows. FoeState.part is the stroke it is about to throw back, step which one of them, life how many lobes still sing.
    public sealed partial class GorgeGame
    {
        /// <summary>How many lobes it has, how many blows it remembers, and how far its voice carries.</summary>
        public const string Choir = "choir"; public const int Lobes = 4, Recalls = 8; public const float SingsFar = 7f; private const float SingWarn = 1.5f, SingRest = 1.1f; private static readonly string[] Unasked = { Swung.Left, Swung.Right, Swung.Over };
        private readonly Dictionary<string, List<string>> _recalled = new Dictionary<string, List<string>>();

        /// <summary>The nest wakes. The forest calls it when four lobes are shaken together. False when it is awake already, or silent for good.</summary>
        public bool WakeChoir(P3 at, PlayerState by) { if (Choired || Lives(Choir, LevelId(at))) return false; var f = Rouse(Choir, at, by.key); f.level = LevelId(at); f.home = at; Do_(f, "rest"); Tell("choirUp", by, at); Sounds(at, 1f); return true; }
        /// <summary>Its sounds were taken back. From then on nobody can take a sound from anybody of this farm.</summary>
        public bool Choired => State.Has("choir.done");

        private void Recall(PlayerState p, string way) { if (way == null) return; if (!_recalled.TryGetValue(p.key, out var all)) _recalled[p.key] = all = new List<string>(); if (all.Count >= Recalls) all.RemoveAt(0); all.Add(way); }
        private string Throws(FoeState f) { if (f.of != null && _recalled.TryGetValue(f.of, out var all) && all.Count >= 3) return all[f.step % all.Count]; return Unasked[f.step % Unasked.Length]; }

        internal void Sings(FoeState f)
        {
            if (f.act == "open") { if (f.time > .7f) Do_(f, "rest"); return; } var p = Prey(f, 18f); if (p == null) { f.part = null; if (f.act != "rest") Do_(f, "rest"); if (f.time > 25f) { f.act = "gone"; Tell("choirSleeps", null, f.at); } return; } f.yaw = Way(f.at, p.body.At); var haste = 1f - .12f * (Lobes - f.life);
            if (f.act != "wind") { if (f.time < SingRest * haste || (p.body.At - f.at).Length > SingsFar) return; f.of = p.key; f.part = Throws(f); f.step++; Do_(f, "wind"); Tell("sings", p, f.at, "way." + f.part); return; }
            if (f.time < MathF.Max(.9f, SingWarn * haste) || !Beats(f)) return; foreach (var o in State.players) { if (!Fit(o) || (o.body.At - f.at).Length > SingsFar) continue; if (o.body.raised && _last.TryGetValue(o.key, out var i) && Turn(Way(o.body.At, f.at), i.yaw) < 60f) { Tell("block", o, f.at); Hurt(o, 9f); continue; } if (!Choired) Take(o.body, Sense.Sound, .1f); Shove(o, f.at, 18f); } Tell("choirHits", null, f.at); f.part = null; Do_(f, "rest");
        }

        // The same stroke on the beat, before its own arrives. Anything else only makes it louder.
        private void Answered(FoeState f, PlayerState by, bool strong, GorgeBlow blow)
        {
            if (f.act != "wind" || !strong || blow.Way != f.part) { Tell("choirLouder", by, f.at); return; } f.part = null; f.life--; Do_(f, "open"); Tell("choirQuiet", by, f.at); if (f.life > 0) return;
            State.Flag("choir.done"); foreach (var p in State.players) { p.body.loss[Sense.Sound] = 0f; Regain(p, x => SenseOf(x) == Sense.Sound); } State.marks.RemoveAll(m => Read(m, out var x) && SenseOf(x.Part) == Sense.Sound); f.act = "gone"; Revision++; Tell("choirDone", null, f.at);
        }
    }
}
