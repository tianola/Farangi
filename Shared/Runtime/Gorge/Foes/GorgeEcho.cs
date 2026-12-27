using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>It hangs upside down, sees nothing and does what it hears, because it has nothing of its own. Steps come first, then the whistle, then the voice.</summary>
    public sealed class EchoFoe : GorgeFoe
    {
        public override string Kind => GorgeGame.Echo;
        public override string Home => "forest";
        public override bool Wanders => false; // it needs something to hang from
        public override float Mass => .7f;
        public override void Step(GorgeGame g, FoeState f) => g.Echoes(f);
        public override bool Struck(GorgeGame g, FoeState f, PlayerState by, int much, bool strong) => g.Slips(f, by);
        public override void Heard(GorgeGame g, FoeState f, P3 at, float loud, PlayerState who) { if (who == null && loud > .3f) g.Elsewhere(f, at); }
    }

    // The one who listens. It finds whoever always walks the same, loses whoever does not, and can only be hit while it listens to something else.
    public sealed partial class GorgeGame
    {
        /// <summary>After how many beats a blow on wood is heard again, how long it listens elsewhere, and from how many steps it knows a walk.</summary>
        public const string Echo = "echo"; public const int EchoAfter = 4, Knows_ = 6; public const float ElseFor = 3.6f; private const float EvenStep = .16f, StepsLast = 1f, WoodFar = 1.7f, Breath_ = 1.3f;
        private struct Knock { public P3 At; public double When; public string What; } private readonly List<Knock> _knocks = new List<Knock>();

        /// <summary>Whether somebody has walked the same step for a while. A stop, a turn of speed or a jump breaks it.</summary>
        public bool Steady(PlayerState p)
        {
            var t = TraceOf(p.key); if (t == null || t.Count < Knows_ || State.clock - t[t.Count - 1].Clock > StepsLast) return false; float least = float.MaxValue, most = 0f; for (var i = t.Count - Knows_ + 1; i < t.Count; i++) { var gap = t[i].Clock - t[i - 1].Clock; least = MathF.Min(least, gap); most = MathF.Max(most, gap); } return least > 0f && most < StepsLast && most - least < most * EvenStep;
        }

        internal void Echoes(FoeState f)
        {
            if (Reels(f)) return; if (f.act == "flee") { Runs(f, 3.2f); return; } if (f.act == "elsewhere") { f.yaw = Way(f.at, f.home); if (f.time > ElseFor) Do_(f, "listen"); else if (P3.Flat(f.at, f.home) > 2.2f) Toward(f, f.home, 1.6f); return; }
            PlayerState near = null; var least = 99f; foreach (var p in State.players) { if (!Fit(p) || Holding(p) || Masked(p) || LevelId(p.body.At) != f.level) continue; var d = (p.body.At - f.at).Length; if (d < Breath_ || Steady(p)) { f.sure = MathF.Min(Aware * 1.5f, f.sure + 1.1f * Tick); f.heard = p.body.At; f.eyes = p.key; } if (d < least) { least = d; near = p; } }
            f.sure = MathF.Max(0f, f.sure - .28f * Tick); if (f.act == "wind") { f.yaw = Way(f.at, f.heard); if (f.time < Arena(f.level).Warn || !Beats(f)) return; if (near == null) Do_(f, "listen"); else Reach_(f, near, least); return; }
            if (f.sure < .3f) { if (f.act != "listen") Do_(f, "listen"); return; } if (f.act == "listen") { f.yaw = Way(f.at, f.heard); if (f.sure < Aware) return; Do_(f, "come"); Tell("madeOut", Find(f.eyes), f.at, f.kind); }
            if (near != null && least < 1.8f && P3.Flat(f.heard, near.body.At) < 2f) { if (MayAttack(f, near)) { f.of = near.key; Do_(f, "wind"); Tell("wind", near, f.at, f.kind); } else Circle(f, near); return; } if (P3.Flat(f.at, f.heard) > .8f) Toward(f, f.heard, 2.5f); else f.sure = MathF.Max(0f, f.sure - .5f * Tick);
        }

        // It has heard the blow come and is gone, unless it was listening to something else or cannot get away.
        internal bool Slips(FoeState f, PlayerState by)
        {
            if (f.act is not ("come" or "listen" or "wind" or "leave")) return false; var r = Way(by.body.At, f.at) * MathF.PI / 180f; var side = f.id % 2 == 0 ? 1f : -1f; for (var i = 0; i < 8; i++) Stride(f, (MathF.Sin(r) + MathF.Cos(r) * side) * .2f, (MathF.Cos(r) - MathF.Sin(r) * side) * .2f, false); f.yaw = Way(f.at, by.body.At); Do_(f, "come"); Tell("slipped", by, f.at, f.kind); return true;
        }
        internal void Elsewhere(FoeState f, P3 at) { if (f.act is not ("come" or "listen" or "wind" or "elsewhere")) return; f.home = at; f.sure = MathF.Min(f.sure, .2f); if (f.act != "elsewhere") Tell("listensAway", null, f.at, f.kind); Do_(f, "elsewhere"); }

        // Wood keeps a blow and gives it back later, from the same place.
        private void Knocks(PlayerState p)
        {
            if (!Lives(Echo, LevelId(p.body.At))) return; var b = p.body; foreach (var w in Place.Blocks)
            {
                if (w.Look != "trunk" || b.y > w.Y + w.Tall || b.y < w.Y - 1.5f || P3.Flat(new P3(w.X, w.Y, w.Z), b.At) > w.HalfX + WoodFar) continue; var at = new P3(w.X, b.y, w.Z); _knocks.Add(new Knock { At = at, When = Now + EchoAfter * PulseOf(p).Turn, What = "echoed" }); Tell("knock", p, at); return;
            }
        }
        // What somebody whistles comes back from where it hangs.
        private void Repeats(PlayerState p) { foreach (var f in State.foes) if (f.kind == Echo && f.act != "gone" && f.level == LevelId(p.body.At) && (f.at - p.body.At).Length < ShoutFar * WhistleLoud) _knocks.Add(new Knock { At = f.at, When = Now + 2f * PulseOf(p).Turn, What = "echoWhistle" }); }
        private void Answers() { for (var i = _knocks.Count - 1; i >= 0; i--) { var k = _knocks[i]; if (Now < k.When) continue; _knocks.RemoveAt(i); Tell(k.What, null, k.At); if (k.What == "echoed") Sounds(k.At, .9f); } }

        private bool Lives(string kind, string level) { foreach (var f in State.foes) if (f.kind == kind && f.level == level && f.act != "gone" && f.act != "sleep") return true; return false; }
        // Away with what it took, to where that is kept.
        private void Runs(FoeState f, float pace) { Toward(f, f.to, pace); if (f.time > 12f || P3.Flat(f.at, f.to) < 1f && MathF.Abs(f.at.y - f.to.y) < 2f) { Drop(f); f.act = "gone"; } }
        private static readonly string[] EchoWants = { "sound.steps", "sound.whistle", "sound.voice" };
        private string Wants(PlayerState p) { foreach (var part in EchoWants) if (!Lacks(p, part)) return part; return Part(p, Sense.Sound); }
    }
}
