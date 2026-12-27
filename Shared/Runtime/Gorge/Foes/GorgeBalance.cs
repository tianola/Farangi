using System;

namespace StorybookFarm.Gorge
{
    // What a blow does to somebody who has weight and stands on something.
    public sealed partial class GorgeGame
    {
        private const float Steadies = .3f, Tipping = .55f, Laden = 2f, Glancing = .35f, Stuck = .85f;

        // Every blow that lands tips it. Whoever runs with something under the arm is twice as easy to throw off balance.
        private bool Tips(FoeState f, GorgeBlow blow, bool strong)
        {
            var kind = KindOf(f.kind); var way = blow.Way == Swung.Over ? 1.35f : blow.Way == Swung.Thrust ? .8f : 1f; f.lean += Tipping * blow.Push / (kind?.Mass ?? 1f) * way * (strong ? 1f : Glancing) * (f.has != null ? Laden : 1f); return f.lean >= 1f && (kind?.Pulls ?? false);
        }

        // It goes where the hand went. True when that was over an edge, which takes a stroke of the hand and not just a key.
        private bool Pushed(FoeState f, PlayerState by, GorgeBlow blow, float yaw, bool hard)
        {
            var away = f.at - by.body.At; var l = MathF.Max(.1f, MathF.Sqrt(away.x * away.x + away.z * away.z)); float x = away.x / l, z = away.z / l, r = yaw * MathF.PI / 180f; var side = blow.Way == Swung.Right ? 1f : blow.Way == Swung.Left ? -1f : 0f; if (side != 0f) { x = x * .5f + MathF.Cos(r) * side; z = z * .5f - MathF.Sin(r) * side; var n = MathF.Max(.1f, MathF.Sqrt(x * x + z * z)); x /= n; z /= n; }
            var far = (blow.Way == Swung.Thrust ? 1.5f : blow.Way == Swung.Over ? .25f : .7f) * Math.Clamp(blow.Push, .4f, 1.4f) / MathF.Sqrt(KindOf(f.kind)?.Mass ?? 1f); for (var gone = 0f; gone < far; gone += .25f)
            {
                var was = f.at; Stride(f, x * .25f, z * .25f, false); if (P3.Flat(was, f.at) > .1f) continue; if (hard && f.kind != Twin && Drops(f.at, x, z)) { Topples(f, by); return true; } break;
            }
            return false;
        }

        // Nothing to stand on for more than a step, and open air instead of a wall. A floor right below is a stair, not an edge.
        private bool Drops(P3 at, float x, float z)
        {
            for (var far = .6f; far < 1.3f; far += .3f) { float ax = at.x + x * far, az = at.z + z * far; if (Ground.Stand(ax, at.y, az, out _) || Ground.Blocked(ax, at.y, az) || !Ground.Air(ax, at.y, az) || Ground.Land(ax, at.y, at.y - 2.5f, az, out _)) return false; } return true;
        }

        // Down it goes, and what it carried stays on the edge.
        private void Topples(FoeState f, PlayerState by) { Spills(f); foreach (var p in State.players) if (Pulls(p, f)) Unhand(p); Tell("foeOver", by, f.at, f.kind); f.act = "gone"; Revision++; }

        // What it holds flies out of its arms and lies there until a hand picks it up.
        private void Spills(FoeState f)
        {
            if (f.has == null || f.part == null || Find(f.of) is not { } owner) return; Tell("spilt", owner, f.at, PartName(f.part)); Leave(f, owner, f.level, f.at);
        }

        // A blow from above that meets nobody drives the tool into the floor. One from below leaves the one who struck open for a beat.
        private void Recoils(PlayerState p, GorgeBlow blow, bool hit) { if (blow.Way == Swung.Over && !hit) { p.body.swing = Stuck; Tell("stuckIn", p, p.body.At); } else if (blow.Way == Swung.Under) p.body.swing = MathF.Max(SwingTime, PulseOf(p).Turn); }
    }
}
