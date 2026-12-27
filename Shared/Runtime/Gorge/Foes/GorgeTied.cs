using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>She held a rope for somebody who went down, and never let go. She ties one to whoever passes, holds them when they fall, and pulls them out of fights.</summary>
    public sealed class TiedFoe : GorgeFoe
    {
        public override string Kind => GorgeGame.Tied;
        public override bool Harmless => true;
        public override bool Pulls => false;
        public override bool Wanders => false;
        public override void Step(GorgeGame g, FoeState f) => g.Holds(f);
        public override bool Struck(GorgeGame g, FoeState f, PlayerState by, int much, bool strong) { g.Severs(f, by); return true; }
    }

    // A rope around the waist with a double knot. It is kept as the mark tied.<player>, so it is still there the next morning.
    public sealed partial class GorgeGame
    {
        /// <summary>How long she needs for the knot, how far somebody falls before the rope holds, and between which lengths it is taut.</summary>
        public const string Tied = "tied"; public const float TiesFor = 2.5f, RopeHolds = 2.6f, Taut = 5.5f, RopeLong = 9f;
        private const string TiedAt = "tied.", UpAt = "foes/up", KnotAt = "foes/knot"; private const float TieFar = 1.8f, WaitsFor = 40f, PullsEvery = 7f, UpPace = 5f, LoopLong = .9f, GivesFar = 7f, Stranded = 4f;
        private sealed class Loops { public float Right, Left; } private readonly Dictionary<string, Loops> _loops = new Dictionary<string, Loops>(); private readonly Dictionary<string, P3> _raised = new Dictionary<string, P3>();

        /// <summary>Whether her rope is around somebody's waist.</summary>
        public bool Roped(PlayerState p) => MarkOf(TiedAt, p.key) != null;
        /// <summary>She gave somebody her rope. Whoever shows it to the roper learns for whom she waited.</summary>
        public bool HasHerRope => State.Has("tied.rope");
        private FoeState HeldBy(PlayerState p) { foreach (var f in State.foes) if (f.kind == Tied && f.of == p.key && f.act != "gone" && f.act != "leave" && f.level == LevelId(p.body.At)) return f; return null; }
        private bool Danger(P3 at, float far) { foreach (var f in State.foes) if (f.act != "gone" && f.act != "sleep" && f.act != "leave" && !f.ghost && !(KindOf(f.kind)?.Harmless ?? true) && (f.at - at).Length < far) return true; return false; }

        internal void Holds(FoeState f)
        {
            var p = Find(f.of); if (f.act == "leave") { Reels(f); return; } if (p == null || !p.here || LevelId(p.body.At) != f.level) { f.act = "gone"; return; } if (Reels(f)) return; var b = p.body; var far = (b.At - f.at).Length;
            if (!Roped(p))
            {
                f.sure += Tick; if (f.sure > WaitsFor) { Do_(f, "leave"); return; } if (f.act != "ties") { if (far > 1.3f) { if (f.act != "come") Do_(f, "come"); Toward(f, b.At, 1.9f); } else if (b.mode == Mode.Walk && !Danger(b.At, 8f)) { Do_(f, "ties"); Tell("tiedAsks", p, f.at); } return; }
                f.yaw = Way(f.at, b.At); if (far > TieFar || b.mode != Mode.Walk) { Do_(f, "come"); return; } if (f.time < TiesFor) return; Mark(TiedAt + p.key).n = State.day; Do_(f, "come"); Tell("tied", p, f.at); Revision++; return;
            }
            // She keeps up as well as she can. Where she cannot follow, she comes around another way.
            f.sure = far > RopeLong || MathF.Abs(b.y - f.at.y) > 3f ? f.sure + Tick : 0f; if (f.sure > Stranded && b.mode == Mode.Walk) { f.at = Bed(f.level, b.At); f.sure = 0f; } if (far > 4.8f) Toward(f, b.At, 2.7f); else f.yaw = Way(f.at, b.At);
            f.took -= Tick; if (f.took > 0f || b.mode != Mode.Walk || far < 2f) return; foreach (var o in State.foes) if (o.act == "wind" && (o.aim == p.key || o.of == p.key) && o.time > .3f && (o.at - b.At).Length < 4f) { f.took = PullsEvery; Do_(f, "hauls"); Yank(p, f.at, 0f); b.flow = 0; Tell("tiedPull", p, f.at); return; }
        }

        // A tug at the waist or the wrist: a short stumble towards whoever holds the rope.
        private void Yank(PlayerState p, P3 to, float breath)
        {
            var b = p.body; if (b.mode != Mode.Walk) return; var d = to - b.At; var l = MathF.Max(.1f, MathF.Sqrt(d.x * d.x + d.z * d.z)); b.leap = b.At; b.top = b.y; b.mode = Mode.Air; b.on = null; b.open = false; b.rise = 1.5f; b.vx = d.x / l * 4f; b.vz = d.z / l * 4f; b.pose = 0; b.dazed = .2f; if (breath > 0f) Hurt(p, breath);
        }

        // While the knot holds, no edge is the end.
        private void Catches()
        {
            foreach (var p in State.players)
            {
                var b = p.body; if (!p.here || b.mode != Mode.Air || b.open || b.rise > 0f || b.leap.y - b.y < RopeHolds || !Roped(p) || HeldBy(p) is not { } f || !Ground.Stand(b.leap.x, b.leap.y, b.leap.z, out var y)) continue; var up = new P3(b.leap.x, y, b.leap.z); _raised[p.key] = up; Led(p, Level("foes"), "up"); Do_(f, "hauls"); Tell("tiedHeld", p, b.At);
            }
        }
        // Up again on the rope. A guest does not know where to, and waits for the host.
        private bool Raises(Body b)
        {
            foreach (var p in State.players) if (p.body == b && _raised.TryGetValue(p.key, out var to)) { var d = to - b.At; var l = d.Length; var step = UpPace * Tick; if (l <= step) { b.At = to; b.even = to.y; _raised.Remove(p.key); return false; } if (b.y < to.y - .05f) b.y = MathF.Min(to.y, b.y + step); else b.At += new P3(d.x / l * step, d.y / l * step, d.z / l * step); return true; } return true;
        }

        private bool Reaches(PlayerState p) => HeldBy(p) is { } f && Roped(p) && (f.at - p.body.At).Length is > Taut and < RopeLong; // leaning into a taut rope

        // ---- the knot ----

        internal GorgeReply Unknot(PlayerState p) { if (p.body.mode != Mode.Walk) return GorgeReply.No("no.hands"); if (!Roped(p)) return GorgeReply.No("no.knot"); Grasps(p, "knot", p.body.yaw); _loops[p.key] = new Loops(); return GorgeReply.Yes(); }
        private void Grasps(PlayerState p, string what, float yaw) { Led(p, Level("foes"), what); var b = p.body; b.yaw = yaw; b.hx = b.lx = 0f; b.hy = b.reach = b.ly = b.lreach = 1f; b.loosed = true; b.left = false; }
        private static bool Fingers(Body b, GorgeInput input) { if (input.jump) return false; b.reach = b.hy; b.lreach = b.ly; b.loosed = input.loosed; b.left = input.left; (b.hx, b.hy) = Arm(input.hx, input.hy); if (b.left) (b.lx, b.ly) = Arm(input.lx, input.ly); return true; }

        // A double knot: one loop for each hand.
        private void Knots()
        {
            foreach (var p in State.players)
            {
                var b = p.body; if (b.mode != Mode.Led || b.on != KnotAt) { _loops.Remove(p.key); continue; } if (!_loops.TryGetValue(p.key, out var k)) _loops[p.key] = k = new Loops(); var was = k.Right < LoopLong; if (!b.loosed) k.Right += MathF.Max(0f, b.reach - b.hy); if (was && k.Right >= LoopLong) Tell("loop", p, b.At); if (b.left && k.Right >= LoopLong) k.Left += MathF.Max(0f, b.lreach - b.ly); if (k.Left < LoopLong) continue;
                _loops.Remove(p.key); Free(b); State.marks.RemoveAll(m => m.id == TiedAt + p.key); Mark(RoadAt + Tied).n = State.day + 1; Revision++; var f = HeldBy(p); if (f != null && (f.at - b.At).Length < GivesFar && GorgeSight.Clear(Ground, f.at + new P3(0f, 1.5f, 0f), b.At + new P3(0f, 1.2f, 0f))) { State.Flag("tied.rope"); Tell("tiedGives", p, f.at); } else Tell("untied", p, b.At); if (f != null) Do_(f, "leave");
            }
        }

        // A tool through the rope. She never ties anybody again.
        internal void Severs(FoeState f, PlayerState by)
        {
            if (f.act == "leave") return; var p = Find(f.of); if (p != null && Roped(p)) { State.marks.RemoveAll(m => m.id == TiedAt + p.key); State.Flag("tied.never"); Tell("tiedCut", p, f.at); } else { Mark(RoadAt + Tied).n = State.day + 1; Tell("tiedSteps", by, f.at); } Do_(f, "leave"); Revision++;
        }

        // ---- who walks between the levels ----

        /// <summary>Seconds of quiet in a level until somebody comes along the road.</summary>
        public const float QuietTied = 45f, QuietUnpaid = 100f; private const string RoadAt = "road."; private readonly Dictionary<string, (string level, float since)> _quiet = new Dictionary<string, (string, float)>(); private float _roads;
        private int Road(string kind) { foreach (var m in State.marks) if (m.id.Length == RoadAt.Length + kind.Length && m.id.StartsWith(RoadAt, StringComparison.Ordinal) && m.id.EndsWith(kind, StringComparison.Ordinal)) return m.n; return 0; } // the first day it comes again

        private void Roads()
        {
            _roads -= Tick; if (_roads > 0f) return; _roads = 1f; foreach (var p in State.players)
            {
                if (!p.here || p.body.mode != Mode.Walk || p.safe > 0f) continue; var level = LevelId(p.body.At); if (Level(level) is not { Apart: false } l || l.Layer < 1) { _quiet.Remove(p.key); continue; } if (Roped(p) && HeldBy(p) == null) { var back = Rouse(Tied, Bed(level, p.body.At), p.key); back.level = level; continue; }
                _quiet.TryGetValue(p.key, out var q); if (q.level != level || Danger(p.body.At, 60f)) q = (level, 0f); q.since += 1f; _quiet[p.key] = q; if (q.since > QuietLoaded && l.Layer <= 5 && Road(Loaded) <= State.day && !Lives(Loaded, level)) { Mark(RoadAt + Loaded).n = State.day + 1; State.flags.Remove("loaded.down"); State.Flag("loaded.met"); var f = Rouse(Loaded, Shade(level, p.body.At, false)); f.level = level; f.to = f.at; Tell("cageComes", p, f.at); }
                if (l.Layer < 3) continue; if (q.since > QuietTied && !Roped(p) && !State.Has("tied.never") && !State.Has("tied.rope") && Road(Tied) <= State.day && HeldBy(p) == null) { Mark(RoadAt + Tied).n = State.day + 1; var f = Rouse(Tied, Shade(level, p.body.At, true), p.key); f.level = level; }
                if (l.Layer is 4 or 5 && q.since > QuietUnpaid && !State.Has("unpaid.paid") && Road(Unpaid) <= State.day && !Lives(Unpaid, level)) { Mark(RoadAt + Unpaid).n = State.day + 1; var f = Rouse(Unpaid, Shade(level, p.body.At, true), p.key); f.level = level; Tell("unpaidComes", p, f.at); }
            }
        }
    }
}
