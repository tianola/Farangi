using System;

namespace StorybookFarm.Gorge
{
    // How those of the party belong together. A stolen rhythm draws the others in, and a horn does not care whom its rings knock over.
    public sealed partial class GorgeGame
    {
        private const string Rhythm = "sound.rhythm"; private const float Keeps_ = 24f, GatherFar = 30f, GatherWide = 2.6f, Guards = 4f, InnerFar = 6f, Without = .6f, Within = 1.4f, DrownFar = 14f, Hates = 2.4f;

        // The one that runs with somebody's rhythm in it, or null.
        private FoeState Carrier(string level, string owner = null) { foreach (var f in State.foes) if (!f.ghost && f.part == Rhythm && f.has != null && f.level == level && f.act != "gone" && (owner == null || f.of == owner)) return f; return null; }

        /// <summary>How well somebody still hears a beat, 1 as a rule. Without a rhythm of one's own it is hard, and beside the one that carries it away it is loud again.</summary>
        public float Ear(PlayerState p) { if (!Lacks(p, Rhythm)) return 1f; return Carrier(LevelId(p.body.At), p.key) is { } f && (f.at - p.body.At).Length < InnerFar ? Within : Without; }

        // It takes the rhythm among the dancers and stays there as long as it can, for they all need it. True while it does.
        private bool Dances(FoeState f)
        {
            if (f.level != Party_ || f.part != Rhythm) return false; if (f.time > Keeps_) { if (f.step == 0) { f.step = 1; f.to = Shade(f.level, f.at, true); } if (f.time < Keeps_ + 9f && P3.Flat(f.at, f.to) > 1f) { Toward(f, f.to, 3.3f); return true; } return false; }
            if (f.step == 0 && f.time < Tick * 2f) f.to = Floor_(f); if (P3.Flat(f.at, f.to) > 1.2f) Toward(f, f.to, 3.3f); else f.yaw += 200f * Tick; return true;
        }
        // The group of dancers that is farthest from whoever was robbed, yet not at the other end of the hall.
        private P3 Floor_(FoeState f) { var from = Find(f.of) is { } p ? p.body.At : f.at; var best = f.at; var most = float.MinValue; foreach (var at in GorgeMap.Crowd) { var worth = MathF.Min((at - from).Length, 16f) - .3f * (at - f.at).Length; if (worth > most) { most = worth; best = at; } } return best; }

        // Whoever has nothing better to do comes to where a rhythm is and stands around it, looking out. True while it does.
        private bool Gathers(FoeState f)
        {
            if (f.level != Party_ || f.ghost || f.has != null || f.act != "come" || Carrier(f.level) is not { } c || c == f || (c.at - f.at).Length > GatherFar) return false; if (Prey(f, Guards) != null) return false;
            var a = f.id * 2.4f; var to = c.at + new P3(MathF.Sin(a) * GatherWide, 0f, MathF.Cos(a) * GatherWide); if (P3.Flat(f.at, to) > .5f) Toward(f, to, 3f); else f.yaw = Way(c.at, f.at); f.time = MathF.Min(f.time, 5f); return true;
        }

        // A ring knows no friends. Only the one it came from stands in the middle of it.
        private void Topple(in Ring r, float was)
        {
            foreach (var f in State.foes) { if (f.id == r.From || f.ghost || f.kind == Giant || f.kind == Choir || f.act is "open" or "gone" or "leave" or "clings" or "tug" or Kneels or HeldAct or "noose" or "beam" or "sits" || MathF.Abs(f.at.y - r.At.y) > .6f) continue; var far = P3.Flat(f.at, r.At); if (far < was || far > r.Wide) continue; f.lean = 0f; Do_(f, "open"); Tell("rungFoe", null, f.at, f.kind); }
        }

        // Whoever speaks drowns a horn that has just drawn its breath. It does not forgive that.
        private void Drowns(PlayerState p) { foreach (var f in State.foes) { if (f.kind != Horn || f.act is not ("come" or "wind") || (f.at - p.body.At).Length > DrownFar || LevelId(p.body.At) != f.level) continue; if (f.act == "wind") { Do_(f, "come"); Tell("drowned", p, f.at, f.kind); } f.step = 1; } }
    }
}
