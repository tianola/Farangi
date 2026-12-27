using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The six dark houses still breathe, four seconds to a breath. After ten one carries a glass to each of them,
    /// opens the shutter by hand and holds the glass there while the house breathes out. The glass hangs from the
    /// hand like a weight on a string, so whoever turns sharply, runs, climbs or falls spills what they gathered.
    /// </summary>
    public static class TownBreath
    {
        public const string Jar = "town.jar", Post = "town.jarpost";
        public const float Cycle = 4f, OutFrom = 2.2f, OutTo = 3.7f, Ten = 22 * 60f;
        public const int Sixths = 6;
        private const float Spill = 28f, SpillEvery = .5f, Length = .55f, Damp = 2.2f, Give = .25f, Open = .8f;

        public static string Shutter(int i) => "town.shutter" + i;
        /// <summary>Whether the houses are breathing out at this moment.</summary>
        public static bool Exhales(GorgeGame g) { var t = g.State.clock % Cycle; return t >= OutFrom && t < OutTo; }
        public static string Holder(GorgeGame g) => g.Mark(Jar).text;
        public static int Full(GorgeGame g) => g.Mark(Jar).n;

        public static void Build(GorgePlace p)
        {
            p.Put(Post, "jarpost", -12f, -34f, 4f);
            for (var i = 0; i < Sixths; i++)
            {
                var x = -57.6f + i * 2.8f;
                // pulled gently it is silent; faster than Loud it creaks and the whole quarter hears it
                p.Work(new Grip { Id = Shutter(i), Kind = Grip.Slide, At = new P3(x, -22f, 2.5f), Yaw = 180f, High = .9f, Mass = .5f, Stick = .08f, Loud = .55f, Hands = 1 });
            }
        }

        public static GorgeOffer Offer(GorgeGame g, PlayerState p, Spot s)
        {
            GorgeOffer O(string verb, string why = null) => new GorgeOffer { Verb = verb, Target = s.Id, Why = why };
            if (s.Kind == "jarpost")
            {
                if (g.State.Has(TownRig.Breath)) return null;
                if (Holder(g) == p.key) return O("hangJar", Full(g) < Sixths ? "no.town.thin" : null);
                return O("takeJar", g.State.clock < Ten ? "no.town.early" : !string.IsNullOrEmpty(Holder(g)) ? "no.town.taken" : null);
            }
            if (s.Kind == "window" && Holder(g) == p.key && !Gathered(g, Number(s)))
                return O("holdJar", g.Turned(Shutter(Number(s))) < Open ? "no.town.shut" : null);
            return null;
        }

        public static GorgeReply? Act(GorgeGame g, PlayerState p, GorgeAct a)
        {
            if (a.verb != "takeJar" && a.verb != "hangJar" && a.verb != "holdJar") return null;
            var s = g.Place.Spot(a.target);
            if (s == null || (p.body.At - s.At).Length > GorgeGame.Reach) return GorgeReply.No("no.far");
            var offer = Offer(g, p, s);
            if (offer == null || offer.Verb != a.verb) return GorgeReply.No("no.what");
            if (!offer.Ok) return GorgeReply.No(offer.Why);
            var mark = g.Mark(Jar);
            if (a.verb == "takeJar") { mark.text = p.key; mark.n = 0; mark.f = 0f; Still(g); g.Changed(); return GorgeReply.Yes("yes.town.jar"); }
            if (a.verb == "hangJar") { mark.text = null; g.Set(TownRig.Breath); return GorgeReply.Yes("yes.town.lighter"); }
            if (!Exhales(g)) return GorgeReply.No("no.town.inhale");
            g.Set(Gave(Number(s))); mark.n++; g.Changed();
            return GorgeReply.Yes("yes.town.gathered");
        }

        public static void Step(GorgeGame g)
        {
            var mark = g.Mark(Jar);
            if (string.IsNullOrEmpty(mark.text)) return;
            var p = g.Find(mark.text);
            if (p == null || !p.here) { Drop(g); return; }
            Swing(g, p, mark);
        }

        /// <summary>What is in the glass is gone by morning, and the houses have it back.</summary>
        public static void Drop(GorgeGame g)
        {
            var mark = g.Mark(Jar); mark.text = null; mark.n = 0; mark.f = 0f;
            for (var i = 0; i < Sixths; i++) g.Unset(Gave(i));
            g.Changed();
        }

        private static string Gave(int i) => "town.gave." + i;
        private static bool Gathered(GorgeGame g, int i) => g.State.Has(Gave(i));
        private static int Number(Spot s) => int.Parse(s.Data);

        // The glass as a pendulum under the hand. The mover "pos" remembers where the hand was and how fast it
        // went; the mover "jar" holds the lean in its place (x east, z north) and how fast it swings in the other.
        private static void Still(GorgeGame g) { var pos = g.Mover("town.jar.pos", "jarpos"); pos.act = null; var swing = g.Mover(Jar, "jar"); swing.at = default; swing.of = null; }

        private static void Swing(GorgeGame g, PlayerState p, MarkState mark)
        {
            const float T = GorgeGame.Tick;
            var b = p.body;
            var pos = g.Mover("town.jar.pos", "jarpos");
            var jar = g.Mover(Jar, "jar");
            var velocity = g.Mover("town.jar.vel", "jarvel");
            var spin = g.Mover("town.jar.spin", "jarspin");
            var here = b.At;
            var known = pos.act == "known";
            var v = known ? new P3((here.x - pos.at.x) / T, (here.y - pos.at.y) / T, (here.z - pos.at.z) / T) : default;
            var push = known ? new P3(v.x - velocity.at.x, 0f, v.z - velocity.at.z) : default;
            pos.act = "known"; pos.at = here; velocity.at = v;
            // somebody who jumps far in one tick was carried there; that is not a swing
            if (v.Length > 12f) { push = default; velocity.at = default; }
            // only a change of pace is felt: the glass lags behind the hand by part of it, and then swings it out
            float Lean(float angle, ref float rate, float change) { rate += (-9.81f / Length * MathF.Sin(angle) - Damp * rate) * T - change * MathF.Cos(angle) * Give / Length; return angle + rate * T; }
            float rx = spin.at.x, rz = spin.at.z;
            var lx = Lean(jar.at.x, ref rx, Math.Clamp(push.x, -10f, 10f));
            var lz = Lean(jar.at.z, ref rz, Math.Clamp(push.z, -10f, 10f));
            jar.at = new P3(lx, 0f, lz); spin.at = new P3(rx, 0f, rz);
            jar.f = MathF.Sqrt(lx * lx + lz * lz) * 180f / MathF.PI;
            var rough = jar.f > Spill || b.mode == Mode.Climb || b.mode == Mode.Air || b.mode == Mode.Hang || b.mode == Mode.Over;
            // it slops over the moment it tips too far, and then needs a while before it can lose more
            mark.f = MathF.Max(0f, mark.f - T);
            if (!rough || mark.n == 0 || mark.f > 0f) return;
            mark.f = SpillEvery; mark.n--; g.Changed();
            for (var i = 0; i < Sixths; i++) if (Gathered(g, i)) { g.Unset(Gave(i)); break; }
        }
    }
}
