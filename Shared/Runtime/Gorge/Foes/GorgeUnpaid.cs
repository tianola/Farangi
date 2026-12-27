using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>He was hired for a week, pulled for three and was never paid. He fights with a rope only, and strength does not beat him: he keeps the beat of the rope.</summary>
    public sealed class UnpaidFoe : GorgeFoe
    {
        public override string Kind => GorgeGame.Unpaid;
        public override int Life => 6;
        public override bool Pulls => false;
        public override bool Wanders => false;
        public override float Mass => 2f;
        public override void Step(GorgeGame g, FoeState f) => g.Claims(f);
        public override bool Struck(GorgeGame g, FoeState f, PlayerState by, int much, bool strong) { Tell(g, f, "unpaidBraced", by); return true; }
    }

    // A noose around the hand that holds the tool. FoeState.step counts the beats somebody has pulled beside him, lean how far the beam has come.
    public sealed partial class GorgeGame
    {
        /// <summary>The beat they pulled to at ten, how many of them make a shift, and how many the beam holds.</summary>
        public const string Unpaid = "unpaid"; public const float ShiftBeat = 1.6f, NooseFar = 6.5f; public const int ShiftLong = 10, BeamHolds = 3; private const string ShiftAt = "foes/shift"; private const float ShiftEase = .32f, BeamFar = 2f, NooseLets = 12f, SitsFor = 7f;
        private readonly Dictionary<string, bool> _shifts = new Dictionary<string, bool>();

        private FoeState Nooser(PlayerState p) { foreach (var f in State.foes) if (f.kind == Unpaid && f.of == p.key && (f.act == "noose" || f.act == "beam")) return f; return null; }
        private FoeState Shifter(P3 at) { foreach (var f in State.foes) if (f.kind == Unpaid && (f.act == "noose" || f.act == "beam") && (f.at - at).Length < 2.4f) return f; return null; }
        private bool Shifted(FoeState f) { foreach (var p in State.players) if (p.here && p.body.mode == Mode.Led && p.body.on == ShiftAt && (p.body.At - f.at).Length < 3f) return true; return false; }
        private static bool Turned_(double now, float every) => Math.Floor(now / every) != Math.Floor((now - Tick) / every);

        internal void Claims(FoeState f)
        {
            if (f.act == "sits") { if (f.time > SitsFor) Do_(f, "leave"); return; } if (f.act == "flee") { Runs(f, 3f); return; } if (Reels(f)) return; var p = Find(f.of); if (p == null || !p.here || LevelId(p.body.At) != f.level) p = Prey(f, 40f); if (p == null) { if (f.time > 8f) Do_(f, "leave"); return; } f.of = p.key; var b = p.body; var far = (b.At - f.at).Length;
            if (f.act == "noose" || f.act == "beam")
            {
                f.yaw = Way(f.at, b.At); if (far > NooseLets || b.mode == Mode.Sleep) { Do_(f, "come"); Tell("nooseSlips", p, f.at); return; } if (Shifted(f) || !Turned_(Now, ShiftBeat)) return; Tell("nooseBeat", p, f.at);
                if (f.act == "beam") { f.lean = 1f - (f.step - 1f) / BeamHolds; if (--f.step > 0) return; Mark(RoadAt + Unpaid).n = State.day + 3; Tell("beamDown", p, f.at); Sounds(f.at, 1f); Do_(f, "leave"); Revision++; return; }
                if (far > 1.7f) { Yank(p, f.at, 5f); return; } if (!Fit(p)) return; var sense = Arena(f.level).Takes; if (Rob(f, p, sense)) { Shove(p, f.at, 12f); f.to = Shade(f.level, f.at, true); Do_(f, "flee"); Revision++; } else { Shove(p, f.at, 20f); Do_(f, "come"); } return;
            }
            if (!Fit(p) || Holding(p) || Masked(p)) return; if (f.act == "wind") { f.yaw = Way(f.at, b.At); if (f.time < MathF.Max(.9f, Arena(f.level).Warn) || !Turned_(Now, ShiftBeat)) return; if (far > NooseFar || b.mode == Mode.Air || !GorgeSight.Clear(Ground, f.at + new P3(0f, 1.4f, 0f), b.At + new P3(0f, 1f, 0f))) { Do_(f, "miss"); Tell("nooseMiss", p, f.at); return; } Do_(f, "noose"); f.step = 0; Tell("noosed", p, f.at); Revision++; return; }
            if (far < NooseFar - 1.5f && MathF.Abs(f.at.y - b.y) < 1.5f) { if (MayAttack(f, p)) { Do_(f, "wind"); Tell("wind", p, f.at, f.kind); } else Circle(f, p); return; } Toward(f, b.At, 2.3f);
        }

        // His own end around something that stands: from now on he pulls at the beam.
        private Block Beam(PlayerState p) { foreach (var w in Place.Blocks) if (MathF.Abs(w.Y - p.body.y) < 1.5f && P3.Flat(new P3(w.X, w.Y, w.Z), p.body.At) < MathF.Max(w.HalfX, w.HalfZ) + BeamFar) return w; return null; }
        internal GorgeReply Hitch(PlayerState p) { if (p.body.mode != Mode.Walk) return GorgeReply.No("no.hands"); var f = Nooser(p); if (f == null || f.act != "noose") return GorgeReply.No("no.noose"); var w = Beam(p); if (w == null) return GorgeReply.No("no.beam"); Do_(f, "beam"); f.step = BeamHolds; f.to = new P3(w.X, w.Y, w.Z); Tell("hitched", p, f.to); Revision++; return GorgeReply.Yes(); }

        // Beside him at his rope. Ten of his beats, and somebody has taken his shift at last.
        internal GorgeReply Shift_(PlayerState p) { if (p.body.mode != Mode.Walk) return GorgeReply.No("no.hands"); var f = Shifter(p.body.At); if (f == null) return GorgeReply.No("no.shift"); if (f.act == "beam") Do_(f, "noose"); f.step = 0; Grasps(p, "shift", Way(p.body.At, f.at)); _shifts[p.key] = false; Tell("shift", p, f.at); return GorgeReply.Yes(); }
        private void Shifts()
        {
            foreach (var p in State.players)
            {
                var b = p.body; if (b.mode != Mode.Led || b.on != ShiftAt) { _shifts.Remove(p.key); continue; } var f = Shifter(b.At); if (f == null) { Free(b); continue; } var pulls = !b.loosed && b.reach - b.hy > .005f || b.left && b.lreach - b.ly > .005f; _shifts.TryGetValue(p.key, out var did); _shifts[p.key] = pulls; if (!pulls || did) continue;
                b.breath = MathF.Max(1f, b.breath - 1.5f); if (MathF.Abs(Off(Now, ShiftBeat)) > ShiftEase) { Tell("shiftOff", p, f.at); continue; } f.step++; Tell("shiftBeat", p, f.at); if (f.step < ShiftLong) continue; Free(b); State.Flag("unpaid.paid"); State.Flag("unpaid.gloves"); Wear(); Do_(f, "sits"); f.of = null; Tell("unpaidRests", p, f.at); Revision++;
            }
        }
    }
}
