using System;

namespace StorybookFarm.Gorge
{
    /// <summary>A sleeper that got up without a face. It finds people by the noise they make. One good blow fells it, a bad one wakes another, and it is best not to strike at all.</summary>
    public sealed class MuteFoe : GorgeFoe
    {
        public override string Kind => GorgeGame.Mute;
        public override string Home => "sea";
        public override int Life => 1;
        public override float Loud => .3f;
        public override bool Wanders => false;
        public override float Gentle => .75f;
        public override float Strength => .2f;
        public override void Step(GorgeGame g, FoeState f) => g.Gropes(f);
        public override bool Struck(GorgeGame g, FoeState f, PlayerState by, int much, bool strong) { if (strong) return false; Tell(g, f, "muteStands", by); return true; }
        public override bool Yields(GorgeGame g, FoeState f) => f.act == "tug" || f.act == "miss" || f.has == null && (f.act == "come" || f.act == "listen") && g.Hushed(f);
        public override bool Drawn(GorgeGame g, FoeState f, PlayerState by) => g.Unfaces(f, by);
    }

    // The sleepers of the sea. How awake one is shows in its face, and it lies in FoeState.step: 0 eyes shut, 1 lids that tremble, 2 a mouth that opens.
    public sealed partial class GorgeGame
    {
        /// <summary>How long it takes to get up, how long it stands without a sound until it lies down again, and how many are up at once.</summary>
        public const string Mute = "mute"; public const float RisesFor = 1.6f, SleepsAfter = 12f; public const int MutesMost = 6; private const float LampWakes = .4f, LampFar = 5f, BreathFar = 1.7f, Drags = 1.15f;

        /// <summary>Puts a sleeper somewhere. Awake goes from 0, fast asleep, to 1, when it gets up.</summary>
        public FoeState Lay(P3 at, float awake = 0f) { var f = Rouse(Mute, at); f.act = "sleep"; f.sure = awake; f.home = at; return f; }
        /// <summary>Whether somebody has lost so many faces that friends look to them like these.</summary>
        public static bool Faceless(PlayerState p) => p.body.loss[Sense.Faces] >= .5f;
        // Somebody stands before it without a breath, so it does not know that a hand comes.
        internal bool Hushed(FoeState f) { foreach (var p in State.players) if (Holding(p) && (p.body.At - f.at).Length < TugFar) return true; return false; }

        internal void Gropes(FoeState f)
        {
            if (f.act == "sleep")
            {
                if (f.sure >= Aware && Risen(f.level) < MutesMost) { Do_(f, "rise"); Tell("muteRises", Find(f.eyes), f.at, f.kind); return; } var lit = false; if (f.step > 0) foreach (var p in State.players) lit |= p.here && p.body.raised && (p.body.At - f.at).Length < LampFar; f.sure = MathF.Max(0f, f.sure + (lit ? LampWakes : -.03f) * Tick); f.step = f.sure < .3f ? 0 : f.sure < .65f ? 1 : 2; return;
            }
            if (f.act == "rise") { if (f.time > RisesFor) { f.step = 3; Do_(f, "come"); } return; } if (Reels(f)) return; if (f.act == "flee") { Runs(f, 2.2f); return; }
            PlayerState near = null; var least = BreathFar; foreach (var p in State.players) { if (!Fit(p) || Holding(p) || Masked(p) || LevelId(p.body.At) != f.level) continue; var d = (p.body.At - f.at).Length; if (d < least) { least = d; near = p; } }
            if (f.act == "wind") { if (near == null) { Do_(f, "listen"); return; } f.yaw = Way(f.at, near.body.At); if (f.time >= Arena(f.level).Warn && Beats(f)) Reach_(f, near, least); return; }
            if (near != null) { f.yaw = Way(f.at, near.body.At); f.heard = near.body.At; f.sure = MathF.Max(f.sure, .6f); if (MayAttack(f, near)) { f.of = near.key; Do_(f, "wind"); Tell("wind", near, f.at, f.kind); } return; }
            if (f.sure > .05f && P3.Flat(f.at, f.heard) > .8f) { f.sure = MathF.Max(0f, f.sure - .05f * Tick); f.yaw = Way(f.at, f.heard); if (f.act != "come") Do_(f, "come"); if (f.time > .6f) Toward(f, f.heard, Drags); return; } // first they all turn to where it came from, then their feet begin to drag
            f.sure = MathF.Max(0f, f.sure - .3f * Tick); if (f.act != "listen") Do_(f, "listen"); else if (f.time > SleepsAfter) { f.step = 0; f.sure = 0f; f.eyes = null; Do_(f, "sleep"); Tell("muteSleeps", null, f.at, f.kind); }
        }

        private int Risen(string level) { var up = 0; foreach (var f in State.foes) if (f.kind == Mute && f.level == level && f.act != "gone" && f.act != "sleep") up++; return up; }

        // A place to have slept in: a few steps away on the same floor, and on nobody else.
        private P3 Bed(string level, P3 from)
        {
            var turn = State.Roll(16); foreach (var far in BedsFar) for (var i = 0; i < 16; i++) { var a = (turn + i) * MathF.PI / 8f; var x = from + new P3(MathF.Sin(a) * far, 0f, MathF.Cos(a) * far); if (!Ground.Stand(x.x, x.y + .3f, x.z, out var y) || MathF.Abs(y - from.y) > 1f) continue; x = new P3(x.x, y, x.z); var free = true; foreach (var f in State.foes) free &= f.act == "gone" || (f.at - x).Length > 1.2f; if (free) return x; } return Shade(level, from, true);
        }
        private static readonly float[] BedsFar = { 7f, 5.5f, 4f };

        // Every blow that fells nobody goes on as a ring in the fog.
        private void Ripples(PlayerState p, bool felled)
        {
            var level = LevelId(p.body.At); if (felled || !Lives(Mute, level)) return; FoeState next = null; var near = 99f; foreach (var f in State.foes) { if (f.kind != Mute || f.level != level || f.act != "sleep") continue; var d = (f.at - p.body.At).Length; if (d < near) { near = d; next = f; } }
            if (Risen(level) >= MutesMost) return; if (next == null) { next = Lay(Bed(level, p.body.At)); next.level = level; } next.sure = Aware * 1.2f; next.heard = p.body.At; next.eyes = p.key;
        }

        // The face comes off like wet paper. Under it is somebody who was asleep, and lies down again. Whoever holds it can wear it.
        internal bool Unfaces(FoeState f, PlayerState by)
        {
            f.speed = f.pull = f.lean = 0f; f.sure = 0f; f.step = 0; f.eyes = f.of = null; Do_(f, "sleep"); var l = by.body.loss; l[Sense.Faces] = MathF.Max(0f, l[Sense.Faces] - .15f); WearFace(by); Tell("unfaced", by, f.at, f.kind); Revision++; return true;
        }
    }
}
