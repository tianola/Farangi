using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>A porter with a cage on his back, twice as tall as anybody. He carries what got stuck on the roads to the level that keeps its kind, and reads the labels aloud.</summary>
    public sealed class LoadedFoe : GorgeFoe
    {
        public override string Kind => GorgeGame.Loaded;
        public override int Life => 16;
        public override float Mass => 4f;
        public override bool Harmless => true;
        public override bool Pulls => false;
        public override bool Wanders => false;
        public override void Step(GorgeGame g, FoeState f) => g.Carries(f);
        public override bool Struck(GorgeGame g, FoeState f, PlayerState by, int much, bool strong) => g.Topples(f, by, much);
    }

    // What he carries is kept as the marks cage.<n>, written like the things that lie about, so it changes hands without changing its form.
    public sealed partial class GorgeGame
    {
        /// <summary>How many things fit into the cage, how long he bears it crooked, and for how many days nobody clears the roads after he fell.</summary>
        public const string Loaded = "loaded"; public const int CageHolds = 4, StopsMost = 6, DownFor = 2; public const float TiltsFor = 3f, CageTall = 2.2f, QuietLoaded = 70f; private const string CageAt = "cage.", OnCage = "foes/cage"; private const float CageFar = 2.2f, CageBack = .45f;

        private MarkState InCage(Func<GorgeFallen, bool> which) { foreach (var m in State.marks) if (m.id.StartsWith(CageAt, StringComparison.Ordinal) && Boxed(m, out var x) && which(x)) return m; return null; }
        private static bool Boxed(MarkState m, out GorgeFallen x) { x = default; var s = (m.text ?? "").Split(new[] { '|' }, 6); if (s.Length != 6 || SenseOf(s[0]) < 0) return false; x = new GorgeFallen { Id = m.id, Who = s[5], Part = s[0], Level = s[1], Took = m.f }; return true; }
        /// <summary>What is in his cage.</summary>
        public IEnumerable<GorgeFallen> Cage() { foreach (var m in State.marks) if (m.id.StartsWith(CageAt, StringComparison.Ordinal) && Boxed(m, out var x)) yield return x; }
        /// <summary>He lies somewhere, so what gets stuck on the roads stays there.</summary>
        public bool Cluttered => Road(Loaded) > State.day && State.Has("loaded.down");

        /// <summary>How fast one gets through what lies at the ends of the roads. They are never closed.</summary>
        public const float Clutter = .6f; private const float ClutterFar = 3f; private List<P3> _ends;
        // The two ends of every rope and ladder that joins two levels.
        private List<P3> Ends() { if (_ends != null) return _ends; _ends = new List<P3>(); foreach (var c in Place.Climbs) if (LevelId(c.Foot) != LevelId(c.Head)) { _ends.Add(c.Foot); _ends.Add(c.Head); } return _ends; }
        /// <summary>Where things pile up while nobody clears the roads.</summary>
        public IReadOnlyList<P3> RoadEnds => Ends();
        private float Wades(PlayerState p) { if (!Cluttered) return 1f; foreach (var e in Ends()) if (MathF.Abs(e.y - p.body.y) < 2f && P3.Flat(e, p.body.At) < ClutterFar) return Clutter; return 1f; }

        // What a foe got away with lands in his cage now and then, once somebody has met him.
        private bool Collects(FoeState f, PlayerState owner, string level)
        {
            if (!State.Has("loaded.met") || Cluttered || State.Roll(2) == 0) return false; var many = 0; var next = 0; foreach (var m in State.marks) if (m.id.StartsWith(CageAt, StringComparison.Ordinal)) { many++; next = Math.Max(next, m.n); } if (many >= CageHolds) return false; var made = Mark(CageAt + ++next); made.n = next; made.f = f.took; made.text = string.Join("|", f.part, level, "0", "0", "0", owner.key); f.has = f.part = null; Revision++; return true;
        }
        // Out of the cage and onto the floor of the level where it belongs.
        private bool Unload(MarkState m, P3? here) { if (!Boxed(m, out var x)) { State.marks.Remove(m); return false; } if (here is not { } at && !Lay(x.Level, out at)) return false; State.marks.Remove(m); if (Find(x.Who) is { } owner) Leave(new FoeState { part = x.Part, took = x.Took }, owner, x.Level, at); return true; }

        internal void Carries(FoeState f)
        {
            if (f.act == "leave") { Reels(f); return; } if (Reels(f)) return; if (f.act == "feels") { if (f.time < .8f) return; foreach (var p in State.players) if (p.here && p.body.mode == Mode.Led && p.body.on == OnCage && (p.body.At - f.at).Length < 4f) { Free(p.body); Shove(p, f.at, 22f); } Warms(Loaded, -.1f); Do_(f, "leave"); return; }
            if (f.has != null) { f.took -= Tick; f.lean = .5f; if (f.took <= 0f) { f.has = null; f.lean = 0f; Tell("cageFeels", null, f.at, f.kind); Do_(f, "feels"); return; } }
            if (f.act == "reads") { if (f.time < 3f) return; if (InCage(x => x.Level == f.level) is { } mine) { Unload(mine, f.at); Tell("cageLays", null, f.at, f.kind); } if (++f.step >= StopsMost) { Do_(f, "leave"); return; } f.to = Stop_(f); Do_(f, "come"); return; }
            if (f.act != "come" || f.step == 0 && f.to.Equals(f.at)) { f.to = Stop_(f); Do_(f, "come"); } var was = f.at; Toward(f, f.to, .95f); if (P3.Flat(f.at, f.to) > 1.2f && f.time < 45f) { foreach (var p in State.players) if (p.body.mode == Mode.Led && p.body.on == OnCage) p.body.even += f.at.y - was.y; return; } string label = null; foreach (var x in Cage()) label = PartName(x.Part); Tell("cageReads", null, f.at, label); Do_(f, "reads");
        }
        private P3 Stop_(FoeState f) { var stops = Shades(f.level); for (var i = 0; i < 8; i++) { var at = stops[State.Roll(stops.Count)]; if (MathF.Abs(at.y - f.at.y) < 4f && P3.Flat(at, f.at) > 3f && Ground.Stand(at.x, at.y, at.z, out _)) return at; } return Bed(f.level, f.at); }

        internal bool Topples(FoeState f, PlayerState by, int much)
        {
            if (f.life > much) { Warms(Loaded, -.05f); return false; } foreach (var p in State.players) if (p.body.mode == Mode.Led && p.body.on == OnCage) Free(p.body); for (var i = State.marks.Count - 1; i >= 0; i--) if (i < State.marks.Count && State.marks[i].id.StartsWith(CageAt, StringComparison.Ordinal)) { var m = State.marks[i]; if (!Unload(m, null)) State.marks.Remove(m); i = State.marks.Count; }
            Mark(RoadAt + Loaded).n = State.day + DownFor; State.Flag("loaded.down"); Warms(Loaded, -.3f); Tell("cageDown", by, f.at, f.kind); f.act = "gone"; Sounds(f.at, 1f); Revision++; return true;
        }

        // ---- on his back ----

        private FoeState Porter(PlayerState p) { foreach (var f in State.foes) if (f.kind == Loaded && f.act is "come" or "reads" && f.kind == Loaded && P3.Flat(f.at, p.body.At) < CageFar && MathF.Abs(f.at.y - p.body.y) < 3f) return f; return null; }
        internal GorgeReply Mounts(PlayerState p) { if (p.body.mode != Mode.Walk) return GorgeReply.No("no.hands"); if (Porter(p) == null) return GorgeReply.No("no.cage"); if (p.body.breath < 15f) return GorgeReply.No("no.breath"); p.body.breath -= 10f; Led(p, Level("foes"), "cage"); return GorgeReply.Yes(); }
        // Carried along. A step off, and one stands behind him again.
        private bool Perches(Body b, GorgeInput input)
        {
            FoeState f = null; var near = 5f; foreach (var x in State.foes) if (x.kind == Loaded && x.act != "gone" && x.act != "leave" && P3.Flat(x.at, b.At) < near) { near = P3.Flat(x.at, b.At); f = x; } if (f == null || input.jump) { if (f != null) { var back = Behind(f, 1f); if (Ground.Stand(back.x, f.at.y, back.z, out var y)) b.At = new P3(back.x, y, back.z); else b.At = f.at; } else if (Ground.Stand(b.x, b.y - CageTall, b.z, out var y2)) b.y = y2; return false; }
            var on = Behind(f, CageBack); b.At = new P3(on.x, f.at.y + CageTall, on.z); b.yaw = f.yaw; return true;
        }
        private static P3 Behind(FoeState f, float far) { var r = f.yaw * MathF.PI / 180f; return f.at - new P3(MathF.Sin(r) * far, 0f, MathF.Cos(r) * far); }
        private bool Mounted(PlayerState p) => p.body.mode == Mode.Led && p.body.on == OnCage;

        // Something out of the cage. Friends' things go back to the friend, and an empty cage still has something nobody asks for.
        internal GorgeReply Rummages(PlayerState p)
        {
            if (!Mounted(p) || Porter(p) is not { } f) return GorgeReply.No("no.cage"); if (f.has != null) return GorgeReply.No("no.tilts"); var m = InCage(x => x.Who == p.key) ?? InCage(_ => true); f.has = "-1"; f.took = TiltsFor;
            if (m != null && Boxed(m, out var it)) { State.marks.Remove(m); if (Find(it.Who) is { } owner) { var sense = SenseOf(it.Part); owner.body.loss[sense] = MathF.Max(0f, owner.body.loss[sense] - it.Took); Regain(owner, x => x == it.Part); Tell("backAgain", owner, f.at, PartName(it.Part)); } if (it.Who != p.key) Warms(Loaded, -.05f); }
            else { GorgeItems.Add(Fits(p.basket, "doorknob") ? p.basket : State.chest, "doorknob"); Warms(Loaded, -.05f); } Tell("cageTilts", p, f.at); Revision++; return GorgeReply.Yes();
        }
        // Something else in its place, and he walks on.
        internal GorgeReply Stows(PlayerState p)
        {
            if (!Mounted(p) || Porter(p) is not { } f) return GorgeReply.No("no.cage"); if (f.has == null) return GorgeReply.No("no.level"); Stack least = null; foreach (var s in p.basket) if (s.id != Lamp && s.id != GorgeItems.Box && GorgeItems.Of(s.id) is { } kind && (least == null || kind.Price < GorgeItems.Of(least.id).Price)) least = s; if (least == null) return GorgeReply.No("no.stow"); GorgeItems.Add(p.basket, least.id, -1); f.has = null; f.lean = 0f; Warms(Loaded, .15f); Tell("cageLevel", p, f.at, least.id); Revision++; return GorgeReply.Yes();
        }

        // ---- what a kind remembers ----

        /// <summary>What a kind thinks of everybody here, from -1 to 1. Up when people take back only what is theirs, let somebody climb up again or part without a blow; down when they throw them over edges or take from others.</summary>
        public float Temper(string kind) { foreach (var m in State.marks) if (Of(m.id, TemperAt, kind)) return m.f; return 0f; }
        private const string TemperAt = "temper."; private void Warms(string kind, float much) { if (kind == null || kind == Twin || kind == Giant) return; var m = Mark(TemperAt + kind); m.f = Math.Clamp(m.f + much, -1f, 1f); }
        // They forget slowly, both the good and the bad.
        private void Cools() { for (var i = State.marks.Count - 1; i >= 0; i--) { var m = State.marks[i]; if (!m.id.StartsWith(TemperAt, StringComparison.Ordinal)) continue; m.f *= .92f; if (MathF.Abs(m.f) < .02f) State.marks.RemoveAt(i); } }
        // Whoever is liked is made out later and warned longer. Never less than the level itself gives.
        private float Mild(FoeState f) => 1f - .45f * MathF.Max(0f, Temper(f.kind)) + .35f * MathF.Max(0f, -Temper(f.kind));
        internal float Warns(FoeState f) => Arena(f.level).Warn + .3f * MathF.Max(0f, Temper(f.kind));
    }
}
