using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    // Pulling something out of a foe, hand over hand, while it pulls too. It makes no noise. The hands work like those on a rope.
    public sealed partial class GorgeGame
    {
        public const float TugLong = 1.8f, TugFar = 2.1f; public const int TugMost = 2; private const float TugFrom = .35f, TugMass = .35f, TugRub = .5f, TugOn = 1.5f, TugMore = .06f, Heave = 2f, OpenFor = 2f;
        private const string TugAt = "foes/"; private static readonly Grip Rope_ = new Grip { Id = "foes", Kind = Grip.Rope };
        private sealed class Stroke_ { public bool Pulls, On; } private readonly Dictionary<string, Stroke_> _strokes = new Dictionary<string, Stroke_>(); private readonly GripState _thread = new GripState { id = "foes" };

        /// <summary>The number of the foe a body is pulling at, or 0.</summary>
        public static int TugOf(Body b) => b.mode == Mode.Led && b.on != null && b.on.StartsWith(TugAt, StringComparison.Ordinal) && int.TryParse(b.on.Substring(TugAt.Length), out var id) ? id : 0;
        private FoeState FoeOf(int id) { if (id == 0) return null; foreach (var f in State.foes) if (f.id == id) return f; return null; }
        private bool Pulls(PlayerState p, FoeState f) => p.here && TugOf(p.body) == f.id;

        // Off its balance, so that hands can get at what sticks out of it.
        private bool Open_(FoeState f) => !f.ghost && f.act != "gone" && KindOf(f.kind) is { } kind && kind.Pulls && kind.Yields(this, f);

        private FoeState Pullable(PlayerState p)
        {
            FoeState best = null; var near = TugFar; foreach (var f in State.foes) { if (!Open_(f)) continue; var far = (f.at - p.body.At).Length; if (far >= near) continue; var hands = 0; foreach (var o in State.players) if (Pulls(o, f)) hands++; if (hands < TugMost) { near = far; best = f; } } return best;
        }

        internal GorgeReply Pull_(PlayerState p)
        {
            if (p.body.mode != Mode.Walk) return GorgeReply.No("no.hands"); if (p.body.breath < 10f) return GorgeReply.No("no.breath"); var f = Pullable(p); if (f == null) return GorgeReply.No("no.pull"); Bare(p, true); Breathe(p);
            if (f.act != "tug") { Do_(f, "tug"); f.pull = TugFrom; f.speed = 0f; } Led(p, Level("foes"), f.id.ToString(System.Globalization.CultureInfo.InvariantCulture)); var b = p.body; b.yaw = Way(b.At, f.at); b.hx = b.lx = 0f; b.hy = b.reach = b.ly = b.lreach = 1f; b.loosed = b.left = false; _strokes[p.key] = new Stroke_(); Tell("pull", p, f.at, f.part == null ? null : PartName(f.part)); return GorgeReply.Yes();
        }

        /// <summary>Moves the hands of a puller, on the host and as a guess at a guest. False when there is nothing left to pull at.</summary>
        internal bool Tugs(Body b, GorgeInput input)
        {
            if (OnKnee(b)) return true; if (b.on == UpAt) return Raises(b); if (b.on == OnCage) return Perches(b, input); if (b.on == GiantAt) return Scaling(b, input); if (b.on == KnotAt || b.on == ShiftAt) return Fingers(b, input); if (b.on == FaceAt) return Faces(b, input); var f = FoeOf(TugOf(b)); if (f == null || f.act != "tug" || input.jump) return false; b.reach = b.hy; b.lreach = b.ly; b.loosed = input.loosed; b.left = input.left; (b.hx, b.hy) = Arm(input.hx, input.hy); if (b.left) (b.lx, b.ly) = Arm(input.lx, input.ly); b.yaw = Way(b.At, f.at); return true;
        }

        private void Unhand(PlayerState p) { if (TugOf(p.body) == 0) return; Free(p.body); Revision++; }

        private void Tussle(FoeState f)
        {
            var force = 0f; var hands = 0; _thread.at = f.pull; _thread.speed = f.speed; foreach (var p in State.players)
            {
                if (!Pulls(p, f)) continue; hands++; var b = p.body; var h = GorgeHand.Hands(Rope_, b, Rope_, _thread, Tick); if (!_strokes.TryGetValue(p.key, out var s)) _strokes[p.key] = s = new Stroke_();
                var pulls = !b.loosed && b.reach - b.hy > .005f || b.left && b.lreach - b.ly > .005f; if (pulls && !s.Pulls) { var i = _last.TryGetValue(p.key, out var l) ? l : default; s.On = OnBeat(p, Pressed(i)); if (s.On) Tell("tugBeat", p, f.at); } s.Pulls = pulls; if (pulls) f.time = 0f;
                b.breath -= (MathF.Abs(h) * (GorgeHand.Bear + GorgeHand.Work * MathF.Abs(f.speed))) * Tick; force += h > 0f && s.On ? h * TugOn : h; if (b.breath <= 0f) { b.breath = 0f; Unhand(p); hands--; Tell("slip", p, b.At); }
            }
            if (hands > 0) { force -= KindOf(f.kind).Strength * (1f + Heave * f.time); /* time: since the last pull. Whoever only holds on is dragged along */ f.speed += (force - TugRub * f.speed) * Tick / TugMass; } else f.pull = 0f; f.speed = Math.Clamp(f.speed, -.5f, 1.4f); f.pull += f.speed * Tick; var gentle = KindOf(f.kind).Gentle; if (f.pull >= TugLong) Won(f); else if (f.pull <= 0f || gentle > 0f && Startles(f, gentle)) Torn(f);
        }

        // Out it comes. Whoever had taken something stands there empty; one that had nothing falls apart without a sound.
        private void Won(FoeState f)
        {
            PlayerState by = null; foreach (var p in State.players) if (Pulls(p, f)) { by ??= p; Unhand(p); } if (by == null) return; Tell("pulled", by, f.at, f.part == null ? null : PartName(f.part)); f.speed = f.pull = 0f; if (KindOf(f.kind).Gentle > 0f) { GiveBack(f); Warms(f.kind, .1f); if (!KindOf(f.kind).Drawn(this, f, by)) Calms(f, by); return; } if (f.has == null) { Beaten(f, by); return; } GiveBack(f); Warms(f.kind, .06f); Do_(f, "miss");
        }

        // It tears itself loose and takes a little more along.
        private void Torn(FoeState f)
        {
            foreach (var p in State.players) if (Pulls(p, f)) { Unhand(p); p.body.dazed = .35f; Tell("tugLost", p, f.at); } if (f.has != null && int.TryParse(f.has, out var sense) && Find(f.of) is { } owner) { f.took += Take(owner.body, sense, TugMore); f.to = Shade(f.level, f.at, true); Do_(f, "flee"); f.time = Thread(f); } else Do_(f, "come"); f.speed = f.pull = 0f; Revision++;
        }

        private double Pressed(GorgeInput input) => input.at > 0f && MathF.Abs(input.at - State.clock) < .5f ? (State.day - 1) * 1440.0 + input.at : Now;

        /// <summary>What a player can do to the foes or the lost things around them, for the screen. The same verbs decide again when they are chosen.</summary>
        public GorgeOffer FightOffer(string key)
        {
            var p = Find(key); if (p != null && Mounted(p) && Porter(p) is { } porter) return new GorgeOffer { Verb = porter.has != null ? "stow" : "rummage" }; if (p == null || p.body.mode != Mode.Walk) return null; if (Sunk(p) != null) return new GorgeOffer { Verb = "lift", Why = p.body.breath < 10f ? "no.breath" : null }; if (Kneeler(p) != null) return new GorgeOffer { Verb = "face" }; if (Snatchable(p) is { } thread) return new GorgeOffer { Verb = "snatch", Item = thread.part }; if (Pullable(p) is { } open) return new GorgeOffer { Verb = open.kind == Mute ? "face" : KindOf(open.kind).Gentle > 0f ? "wrist" : "pull", Item = open.part, Why = p.body.breath < 10f ? "no.breath" : null };
            if (Nooser(p) is { act: "noose" } && Beam(p) != null) return new GorgeOffer { Verb = "hitch" }; if (Shifter(p.body.At) != null) return new GorgeOffer { Verb = "shift" }; if (Roped(p) && HeldBy(p) is { } holder && (holder.at - p.body.At).Length < 2.6f && !Danger(p.body.At, 12f)) return new GorgeOffer { Verb = "unknot" };
            if (Scalable(p)) return new GorgeOffer { Verb = "scale", Why = p.body.breath < 20f ? "no.breath" : null };
            if (Porter(p) != null && !Danger(p.body.At, 12f)) return new GorgeOffer { Verb = "mount", Why = p.body.breath < 15f ? "no.breath" : null };
            if (Tapping(p) >= 0) return new GorgeOffer { Verb = "soothe" }; if (State.rave.hush > 0f && State.rave.up != 0 && At(p, "desk", "desk") != null) return new GorgeOffer { Verb = "fader" };
            foreach (var x in Fallen()) if (MathF.Abs(x.At.y - p.body.y) < 1.5f && P3.Flat(x.At, p.body.At) < Reach + .3f) return new GorgeOffer { Verb = "reclaim", Item = x.Part }; return null;
        }
    }
}
