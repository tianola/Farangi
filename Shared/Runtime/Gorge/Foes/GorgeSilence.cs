using System;

namespace StorybookFarm.Gorge
{
    // A minute without music. The Hands want to go on playing and push the sliders up one by one, and every noise reminds the dancers of their feet.
    public sealed partial class GorgeGame
    {
        public const int Sliders = 8, SlidersLost = 5, GroupsLost = 4; public const float SlideFor = 2.6f, SootheFar = 2.4f;
        private const float NoiseFar = 32f, NoiseWeight = 1.9f, Settle = .012f, Spreads = .014f, Covered = .2f, LowerEvery = .8f;
        private static readonly float[] WavesAt = { 4f, 18f, 33f, 47f };
        private readonly float[] _feet = new float[GorgeMap.Crowd.Length]; private readonly System.Collections.Generic.Dictionary<string, double> _lowered = new System.Collections.Generic.Dictionary<string, double>();

        /// <summary>How near a group of dancers is to beating its foot, 0 to 1. Only a host knows it; everybody else sees RaveState.taps.</summary>
        public float Restless(int group) => MathF.Min(1f, _feet[group]);
        private static int Count(int bits) { var n = 0; for (; bits != 0; bits &= bits - 1) n++; return n; }

        private void Hushes() { var r = State.rave; r.mix = null; r.hush = Tick; r.waves = r.up = r.taps = 0; Array.Clear(_feet, 0, _feet.Length); foreach (var f in State.foes) if (f.kind == Thief || f.kind == Horn) f.act = "gone"; }
        private void Plays() { var r = State.rave; r.hush = 0f; r.mix = null; r.up = r.taps = 0; }
        private void Pressed(string how) { Plays(); foreach (var f in State.foes) if (f.kind == Hand && f.act != "flee") Do_(f, "leave"); Revision++; Tell(how, null, Place.Spot("desk").At); }

        // Keep it silent long enough and one hears what drives it. The Hands have waited for somebody to go on with, and do not want that.
        private void Guard()
        {
            var r = State.rave; r.hush += Tick; if (Heard) { if (r.hush > 30f) Pressed("pressed"); return; } var many = 0; foreach (var p in State.players) if (Fair(p)) many++;
            if (r.waves < WavesAt.Length && r.hush > WavesAt[r.waves]) { r.waves++; for (var n = 0; n < Math.Max(1, many) + r.waves / 2; n++) { var f = Rouse(Hand, Shade(Place.Spot("desk").At, false), null, 3); f.at += new P3(n * .3f, 0f, 0f); if (!Ground.Stand(f.at.x, f.at.y, f.at.z, out _)) f.at = f.to; if (r.waves == 1 && n == 0) f.step = Hesitates; } Tell("wave", null, Place.Spot("desk").At); }
            Feet(); if (Count(r.up) >= SlidersLost) { Pressed("pressed"); return; } if (Count(r.taps) >= GroupsLost) { Pressed("stamped"); return; }
            if (r.hush < HushHolds) return; State.Flag("heart.heard"); Plays(); foreach (var f in State.foes) if (f.kind == Hand && f.act != "flee") Do_(f, "leave"); Revision++; Tell("heard", null, Place.Spot("heart").At);
        }

        // One foot brings the next. A group left alone forgets it again, unless enough others go on.
        private void Feet()
        {
            var r = State.rave; var going = Count(r.taps); for (var i = 0; i < _feet.Length; i++)
            {
                if ((r.taps & 1 << i) != 0) continue; _feet[i] = MathF.Max(0f, _feet[i] + (going * Spreads - Settle) * Tick); if (_feet[i] < 1f) continue; r.taps |= 1 << i; Revision++; Tell("taps", null, GorgeMap.Crowd[i]);
            }
        }

        /// <summary>A noise in the hall while it is silent.</summary>
        internal void Stamp(P3 at, float loud) { if (State.rave.hush <= 0f || Heard || !GorgeMap.Party(at)) return; for (var i = 0; i < _feet.Length; i++) { var near = 1f - (GorgeMap.Crowd[i] - at).Length / (NoiseFar * loud); if (near > 0f) _feet[i] = MathF.Min(1.2f, _feet[i] + loud * near * NoiseWeight); } }
        // What falls together with the heart under the floor is not heard as a noise.
        private float Muffled(P3 at, float loud, bool on) => on && State.rave.hush > 0f && GorgeMap.Party(at) ? loud * Covered : loud;

        private const int Hesitates = 3; // the one among them that always waits before the third slider
        private float Slides(FoeState f) { var next = Next(); return f.step == Hesitates && next == 2 ? SlideFor * 3f : SlideFor; }
        private int Next() { for (var i = 0; i < Sliders; i++) if ((State.rave.up & 1 << i) == 0) return i; return -1; }
        private void Slide(FoeState f) { var next = Next(); f.time = 0f; if (next < 0) return; State.rave.up |= 1 << next; Revision++; Tell("sliderUp", null, Place.Spot("desk").At, next.ToString(System.Globalization.CultureInfo.InvariantCulture)); }

        /// <summary>Somebody at the desk pushes the last slider down again.</summary>
        internal GorgeReply Lower(PlayerState p)
        {
            var r = State.rave; if (p.body.mode != Mode.Walk) return GorgeReply.No("no.hands"); if (At(p, "desk", "desk") == null) return GorgeReply.No("no.far"); if (r.hush <= 0f || r.up == 0) return GorgeReply.No("no.sliders"); if (_lowered.TryGetValue(p.key, out var last) && Now - last < LowerEvery) return GorgeReply.Yes();
            _lowered[p.key] = Now; for (var i = Sliders - 1; i >= 0; i--) if ((r.up & 1 << i) != 0) { r.up &= ~(1 << i); Revision++; Tell("sliderDown", p, p.body.At, i.ToString(System.Globalization.CultureInfo.InvariantCulture)); break; } return GorgeReply.Yes();
        }

        private int Tapping(PlayerState p) { var r = State.rave; if (r.hush > 0f && r.taps != 0) for (var i = 0; i < GorgeMap.Crowd.Length; i++) if ((r.taps & 1 << i) != 0 && (GorgeMap.Crowd[i] - p.body.At).Length < SootheFar) return i; return -1; }
        /// <summary>A hand on a shoulder, and a foot stops.</summary>
        internal GorgeReply Soothe(PlayerState p) { if (p.body.mode != Mode.Walk) return GorgeReply.No("no.hands"); var i = Tapping(p); if (i < 0) return GorgeReply.No("no.soothe"); State.rave.taps &= ~(1 << i); _feet[i] = 0f; Revision++; Tell("soothed", p, GorgeMap.Crowd[i]); return GorgeReply.Yes(); }

        // ---- held by the wrist ----

        // They grew calm: they let go and walk off, and nobody has struck anybody.
        private void Calms(FoeState f, PlayerState by) { f.speed = f.pull = f.lean = 0f; Do_(f, "leave"); Tell("calmed", by, f.at, f.kind); Revision++; }
        // Whoever pulls at them quickly feels them tighten, and then their fingers rap on the floor.
        private bool Startles(FoeState f, float gentle) { if (f.speed > gentle) f.lean += (f.speed - gentle) * 6f * Tick + Steadies * Tick; if (f.lean < 1f) return false; f.lean = 0f; Sounds(f.at, .45f); return true; }
    }
}
