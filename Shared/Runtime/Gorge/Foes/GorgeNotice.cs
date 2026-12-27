using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    // Who sees and hears whom, who hides, and whose turn it is to attack.
    public sealed partial class GorgeGame
    {
        /// <summary>Metres within which a foe can make anything out, and how far a shout carries.</summary>
        public const float SightFar = 26f, ShoutFar = 34f;
        private const float HoldCosts = 14f, HoldLeast = 6f, Aware = 1f, Forgets = .22f, Tears = .45f; private const int Look = 6; private const float Bent = .4f; // Look: ticks between two glances of one foe. Bent: how much it sees while its head is over its work
        private sealed class Cover { public bool Held, Face, Spent; public float Left, Ran; }
        private readonly Dictionary<string, Cover> _covers = new Dictionary<string, Cover>();
        private Cover CoverOf(PlayerState p) { if (!_covers.TryGetValue(p.key, out var c)) _covers[p.key] = c = new Cover(); return c; }

        // ---- hiding ----

        /// <summary>Holds the breath: nobody sees them while it lasts. It costs breath, and the first blow after it is a weak one. The town decides who has learned it.</summary>
        public bool HoldBreath(PlayerState p) { var c = CoverOf(p); if (c.Held || p.body.mode != Mode.Walk || p.body.breath < HoldLeast * 2f) return false; c.Held = true; c.Left = p.body.breath; Tell("held", p, p.body.At); return true; }
        public void Breathe(PlayerState p) { var c = CoverOf(p); if (!c.Held) return; c.Held = false; c.Spent = true; Tell("breathed", p, p.body.At); }
        public bool Holding(PlayerState p) => _covers.TryGetValue(p.key, out var c) && c.Held;

        /// <summary>Puts on a paper face: foes take them for one of their own until they run or strike. The sea decides who has one.</summary>
        public bool WearFace(PlayerState p) { var c = CoverOf(p); if (c.Face) return false; c.Face = true; c.Ran = 0f; Tell("masked", p, p.body.At); return true; }
        public void Bare(PlayerState p, bool torn) { var c = CoverOf(p); if (!c.Face) return; c.Face = false; Tell(torn ? "torn" : "bared", p, p.body.At); }
        /// <summary>Whether they wear one. Nobody whistles through paper.</summary>
        public bool Masked(PlayerState p) => _covers.TryGetValue(p.key, out var c) && c.Face;

        private void Covers()
        {
            foreach (var p in State.players)
            {
                if (!_covers.TryGetValue(p.key, out var c)) continue; if (!p.here) { c.Held = c.Face = c.Spent = false; continue; } var b = p.body;
                if (c.Held) { c.Left -= HoldCosts * Tick; b.breath = MathF.Min(b.breath, c.Left); if (c.Left <= HoldLeast || b.mode != Mode.Walk) Breathe(p); }
                if (!c.Face) continue; var i = _last.TryGetValue(p.key, out var l) ? l : default; c.Ran = i.run && MathF.Abs(i.mx) + MathF.Abs(i.mz) > .1f ? c.Ran + Tick : 0f; if (c.Ran > Tears) Bare(p, true);
            }
        }

        // A blow ends both. True when it comes out of a held breath and has no strength.
        private bool Uncover(PlayerState p) { if (!_covers.TryGetValue(p.key, out var c)) return false; Bare(p, true); Breathe(p); var spent = c.Spent; c.Spent = false; return spent; }

        // ---- being seen ----

        /// <summary>How well a foe sees a player, 0 to 1. Darkness, charms, the moon of a level, a held breath and a paper face all count here, so no level writes a rule of its own.</summary>
        public float Seen(FoeState f, PlayerState p)
        {
            if (!Fit(p) || Holding(p) || Masked(p) || f.ghost && p.key != f.of) return 0f; var level = f.level ?? LevelId(f.at); if (LevelId(p.body.At) != level) return 0f;
            var b = p.body; var arena = Arena(level); var way = b.At - f.at; var far = way.Length; var reach = SightFar * arena.Eyes(this, f, p); if (far >= reach) return 0f;
            var light = Math.Clamp(arena.Light(this, b.At), 0f, 1f); if (b.raised) light = MathF.Max(light, .9f); var i = _last.TryGetValue(p.key, out var l) ? l : default; var moves = MathF.Abs(i.mx) + MathF.Abs(i.mz) > .1f;
            var sight = (1f - far / reach) * (.15f + .85f * light) * (moves ? i.run ? 1.35f : 1f : .6f); if (Turn(Way(f.at, b.At), f.yaw) > 100f) sight *= .25f; if (far < 2f) sight = MathF.Max(sight, .5f);
            return sight <= .01f || !GorgeSight.Clear(Ground, f.at + new P3(0f, 1.5f, 0f), b.At + new P3(0f, 1.2f, 0f)) ? 0f : MathF.Min(1f, sight);
        }

        /// <summary>For a foe that has work of its own: looks up now and then, and returns the one it has made out. Until then it may be uneasy, see Uneasy.</summary>
        internal PlayerState Notice(FoeState f)
        {
            if (((int)(Now * 30.0) + f.id) % Look == 0)
            {
                PlayerState best = null; var most = 0f; foreach (var p in State.players) { var s = Seen(f, p); if (s > most) { most = s; best = p; } }
                if (best != null) { f.sure = MathF.Min(Aware * 1.5f, f.sure + most * Look * Tick * 3f * Mild(f) * (f.act == "work" ? Bent : 1f)); f.heard = best.body.At; f.eyes = best.key; } else f.sure = MathF.Max(0f, f.sure - Forgets * Look * Tick);
            }
            if (f.sure < Aware || f.eyes == null) return null; PlayerState known = null; foreach (var p in State.players) if (p.key == f.eyes) known = p; return known != null && Fit(known) && !Holding(known) && !Masked(known) && LevelId(known.body.At) == f.level ? known : null;
        }
        /// <summary>Where it thinks somebody is, from half a glance or a noise.</summary>
        internal bool Uneasy(FoeState f, out P3 at) { at = f.heard; return f.sure > .3f; }

        // Every loud thing reaches the foes of its level. A blow far away makes them look up, one beside them gives somebody away.
        internal void Hear(P3 at, float loud, PlayerState who)
        {
            if (State.foes.Count == 0 || loud <= 0f) return; var level = LevelId(at); var reach = ShoutFar * loud * Arena(level).Ears(this, at);
            foreach (var f in State.foes) { if (f.level != level || f.act == "gone") continue; var far = (f.at - at).Length; if (far >= reach) continue; f.sure = MathF.Min(Aware * 1.5f, f.sure + loud * (1f - far / reach) * 1.2f); f.heard = at; if (who != null) f.eyes = who.key; KindOf(f.kind)?.Heard(this, f, at, loud, who); }
        }

        // A whistle is made for finding things, and whoever lives here hears it as well. It takes breath, so it ends a held one.
        private const float WhistleLoud = .8f; private readonly Dictionary<string, float> _hushed = new Dictionary<string, float>();
        private void Whistles() { foreach (var p in State.players) { if (_hushed.TryGetValue(p.key, out var was) && p.hush > was) { Breathe(p); Sounds(p.body.At, WhistleLoud, p); Drowns(p); Repeats(p); } _hushed[p.key] = p.hush; } }

        // ---- whose turn it is ----

        /// <summary>How many may attack one player at once here. Every friend in the same level brings one more, up to six.</summary>
        public int AtOnce(string level) { var here = 0; foreach (var p in State.players) if (p.here && p.body.mode != Mode.Sleep && LevelId(p.body.At) == level) here++; return Math.Min(6, Arena(level).Together + Math.Max(0, here - 1)); }

        /// <summary>Asks for a turn against somebody. Whoever has waited longest goes first; the others keep moving.</summary>
        internal bool MayAttack(FoeState f, PlayerState p)
        {
            if (Calm(f)) return false; f.aim = p.key; f.asked = Now; var busy = 0; var most = AtOnce(f.level); foreach (var o in State.foes)
            {
                if (o == f || o.aim != p.key || o.level != f.level || o.act == "gone") continue; if (o.act == "wind") { busy++; continue; }
                if (o.asked > Now - Tick * 2.5 && (o.went < f.went || o.went == f.went && o.id < f.id)) busy++; // still waiting, and longer
            }
            return busy < most;
        }
    }
}
