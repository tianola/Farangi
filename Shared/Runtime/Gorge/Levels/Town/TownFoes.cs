using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The town breathes in fours and fights in fours. Its own foe is made of hung washing that has filled with
    /// somebody's breath: it only moves at night, comes to noise, and besides reaching out it blows.
    /// </summary>
    public sealed class TownArena : GorgeArena
    {
        public TownArena() { Beat = new GorgePulse(TownBreath.Cycle); Warn = .85f; Takes = Sense.Breath; }
        public override IEnumerable<GorgeFoe> Foes { get { yield return new TownWheezer(); } }
        public override float Light(GorgeGame g, P3 at) => g.State.clock >= TownBreath.Ten && at.x < -30f ? .35f : 1f;
    }

    public sealed class TownWheezer : GorgeFoe
    {
        public const string Id = "town.wheezer";
        public const float GustFar = 6f, GustCost = 30f;
        private const float Near = 1.9f, Waiting = 3.4f, Pace = 2.1f;
        private const int Most = 3;
        private const float Again = 20f;      // seconds before noise can fill another one
        private const string Filled = "town.wheeze";

        public override string Kind => Id;
        public override float Loud => .3f;    // cloth
        public override float Mass => .6f;

        /// <summary>A tap only makes the cloth billow. It takes a blow on the beat to let breath out of it.</summary>
        public override bool Struck(GorgeGame g, FoeState f, PlayerState by, int much, bool strong)
        {
            if (strong) return false;
            Tell(g, f, "billows", by);
            return true;
        }

        public override void Step(GorgeGame g, FoeState f)
        {
            if (Reels(g, f)) return;
            var night = g.State.clock >= TownBreath.Ten;
            var p = night ? Prey(g, f, 30f) : null;
            if (p == null) { if (!night || f.time > 8f) Do(g, f, "leave"); return; }
            var far = (p.body.At - f.at).Length;

            if (f.act == "gust")
            {
                f.yaw = Way(f.at, p.body.At);
                if (f.time < .6f || !Beats(g, f)) return;
                // over the gust with both feet and it blows itself off balance
                if (p.body.mode == Mode.Air) { Do(g, f, "open"); Tell(g, f, "overblown", p); return; }
                if (far < GustFar) { p.body.breath = MathF.Max(0f, p.body.breath - GustCost); Tell(g, f, "gusted", p); }
                Do(g, f, "come");
                return;
            }
            if (f.act == "wind")
            {
                f.yaw = Way(f.at, p.body.At);
                if (f.time >= .85f && Beats(g, f)) Reach(g, f, p);
                return;
            }
            if (far > Waiting && far < GustFar && f.time > 6f) { Do(g, f, "gust"); Tell(g, f, "inhales", p); return; }
            var turn = far < Waiting && MayAttack(g, f, p);
            if (far < Near && turn) { Do(g, f, "wind"); Tell(g, f, "wind", p); return; }
            if (far < Waiting && !turn) { Circle(g, f, p); return; }
            Toward(g, f, p.body.At, Pace);
        }

        /// <summary>A loud noise in the town at night fills another one, a few paces from where it was.</summary>
        public static void Hear(GorgeGame g, P3 at, float loud)
        {
            if (loud < .9f || g.State.clock < TownBreath.Ten || at.y > -1f || at.y < -44f || MathF.Abs(at.x) > 60f) return;
            var mark = g.Mark(Filled);
            if (g.State.clock - mark.f < Again && g.State.clock >= mark.f) return;
            var there = 0; foreach (var f in g.State.foes) if (f.kind == Id) there++;
            if (there >= Most) return;
            for (var i = 0; i < 8; i++)
            {
                var a = (i * 45f + 20f) * MathF.PI / 180f;
                var x = at.x + MathF.Sin(a) * 6f; var z = at.z + MathF.Cos(a) * 6f;
                if (!g.Ground.Stand(x, at.y, z, out _)) continue;
                mark.f = g.State.clock;
                g.Rouse(Id, new P3(x, at.y, z));
                return;
            }
        }
    }
}
