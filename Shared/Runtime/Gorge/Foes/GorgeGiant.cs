using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>Where the joints of the giant are, from nothing but his place, his turn, what he does and for how long. The rules put hands there and the picture puts bones there.</summary>
    public readonly struct GorgeGiant
    {
        public readonly P3 Fist, Elbow, Shoulder, Chest, Knees;
        private GorgeGiant(P3 fist, P3 elbow, P3 shoulder, P3 chest, P3 knees) { Fist = fist; Elbow = elbow; Shoulder = shoulder; Chest = chest; Knees = knees; }

        /// <param name="to">What the fist is meant for.</param>
        /// <param name="lift">Seconds from the raising of the fist until it lands.</param>
        /// <param name="hangs">The screw of the shoulder is out, and the arm only hangs.</param>
        public static GorgeGiant Pose(P3 at, float yaw, string act, float time, P3 to, float lift, bool hangs)
        {
            var r = yaw * MathF.PI / 180f; float s = MathF.Sin(r), c = MathF.Cos(r); P3 On(float right, float up, float ahead) => at + new P3(c * right + s * ahead, up, c * ahead - s * right); static float Smooth(float t) { t = Math.Clamp(t, 0f, 1f); return t * t * (3f - 2f * t); }
            var down = act == "fall" ? 1f - Smooth(time / 2.4f) : act == "rise" ? Smooth(time / 3.2f) : act == "sleep" ? 0f : 1f; var reach = MathF.Min(4f, P3.Flat(at, to) * .4f); var bent = hangs ? 0f : act == "slam" ? Smooth(time / lift * 2f - 1f) : act == "stuck" ? 1f : 0f; var sag = act == "dizzy" ? .5f + .2f * MathF.Sin(time * 2.2f) : 0f;
            var shoulder = On(.95f, .7f + 2.9f * down - 1.1f * bent - sag, reach * bent); var chest = On(0f, .6f + 2.3f * down - .8f * bent - sag, .55f + reach * bent); var knees = On(0f, .3f + .9f * down, .5f); var hung = On(1.25f, .45f, .5f); var high = On(.9f, 5f, .7f); var hit = to + new P3(0f, .35f, 0f);
            var fist = hangs ? hung : act == "stuck" ? hit : act == "slam" ? time < lift * .5f ? P3.Between(hung, high, Smooth(time / lift * 2f)) : P3.Between(high, hit, Smooth((time / lift - .75f) * 4f)) : hung; var elbow = P3.Between(shoulder, fist, .5f) + On(.35f, .35f + .4f * bent, 0f) - at; return new GorgeGiant(fist, elbow, shoulder, chest, knees);
        }
        /// <summary>Along the arm: 0 the fist, 1 the elbow, 2 the shoulder, 3 the chest.</summary>
        public P3 Along(float way) => way < 1f ? P3.Between(Fist, Elbow, Math.Clamp(way, 0f, 1f)) : way < 2f ? P3.Between(Elbow, Shoulder, way - 1f) : P3.Between(Shoulder, Chest, Math.Min(1f, way - 2f));
    }

    // Up his arm and into his joints. FoeState.part names the screws that are out, pull how far the present one has come, speed which one that is.
    public sealed partial class GorgeGame
    {
        /// <summary>What is worked at on the giant, how long an arm's length of climbing takes, and how often he jerks.</summary>
        public const string GiantAt = "foes/giant"; public const float ArmPace = .55f, JerkEvery = PartyBeat * 4f, CrankTurns = 3f, LeverLong = 3.2f, ConeLong = 5f; private const float JerkEase = .16f, ScrewNear = .2f, ScaleFar = 2.4f, Strays = .035f; private static readonly string[] Screws = { "elbow", "shoulder", "chest" };
        private readonly Dictionary<string, float> _cranked = new Dictionary<string, float>(); private readonly float[] _out = new float[3]; private readonly HashSet<string> _warned = new HashSet<string>(); // nobody is thrown off by a jerk they had no sign of

        private FoeState TheGiant { get { foreach (var f in State.foes) if (f.kind == Giant && f.act != "gone") return f; return null; } }
        /// <summary>Whether a screw of his is out.</summary>
        public static bool Unscrewed(FoeState f, int screw) => f.part != null && f.part.IndexOf((char)('0' + screw)) >= 0;
        private float LiftOf(FoeState f) => PartyBeat * (State.rave.mix == Drums ? .75f : 1f) * (f.life < GiantLife / 2 ? 3f : 4f);
        /// <summary>His joints at this moment, for hands and for bones.</summary>
        public GorgeGiant PoseOf(FoeState f) => GorgeGiant.Pose(f.at, f.yaw, f.act, f.time, f.to, LiftOf(f), Unscrewed(f, 1));
        /// <summary>The way he fell, once he has: elbow, shoulder or chest. His body lies there, and it is a way to somewhere.</summary>
        public string GiantFell { get { foreach (var s in Screws) if (State.Has("giant.fell.", s)) return s; return null; } }

        private bool Scalable(PlayerState p) => TheGiant is { } f && (f.act == "stuck" || f.act == "dizzy" || Unscrewed(f, 1) && (f.act == "come" || f.act == "stamp")) && (PoseOf(f).Fist - p.body.At).Length < ScaleFar;
        internal GorgeReply Scales(PlayerState p) { if (p.body.mode != Mode.Walk) return GorgeReply.No("no.hands"); if (!Scalable(p)) return GorgeReply.No("no.arm"); if (p.body.breath < 20f) return GorgeReply.No("no.breath"); Grasps(p, "giant", p.body.yaw); _cranked.Remove(p.key); _warned.Remove(p.key); Tell("scales", p, p.body.At); return GorgeReply.Yes(); }

        // Along his arm while he moves. A guest does the same and only the host decides who falls.
        private bool Scaling(Body b, GorgeInput input)
        {
            var f = TheGiant; if (f == null || f.act is "fall" or "sleep" || !Fingers(b, input)) return false; if (MathF.Abs(input.up) > .1f) b.along = Math.Clamp(b.along + MathF.Sign(input.up) * ArmPace * Tick, 0f, 3f); b.slid = input.up; var at = PoseOf(f).Along(b.along); b.At = at; b.even = at.y; b.yaw = f.yaw; return true;
        }

        private void Scalers()
        {
            var f = TheGiant; if (f == null) { if (_cranked.Count > 0) _cranked.Clear(); Array.Clear(_out, 0, 3); return; } var off = Off(Now, JerkEvery); var jerks = MathF.Abs(off) < JerkEase; if (off < -PartyBeat && off + PartyBeat >= -Tick) { foreach (var p in State.players) if (p.body.on == GiantAt) { _warned.Add(p.key); Tell("twitch", p, p.body.At); } }
            foreach (var p in State.players)
            {
                var b = p.body; if (b.mode != Mode.Led || b.on != GiantAt) continue; b.breath = MathF.Max(0f, b.breath - 1.4f * Tick); var right = b.loosed ? 0f : b.reach - b.hy; var left = b.left ? b.lreach - b.ly : 0f; var stirs = MathF.Abs(b.slid) > .1f || MathF.Abs(right) > Strays || MathF.Abs(left) > Strays || b.loosed && !b.left;
                if (jerks && stirs && _warned.Contains(p.key) || b.breath <= 0f) { Tell("shaken", p, b.At); Flung(p, f); continue; } var n = (int)MathF.Round(b.along) - 1; if (n < 0 || n > 2 || MathF.Abs(b.along - n - 1f) > ScrewNear || Unscrewed(f, n)) { _cranked.Remove(p.key); continue; }
                float done; if (n == 0) { var angle = MathF.Atan2(b.hx, b.hy); var had = _cranked.TryGetValue(p.key, out var was); _cranked[p.key] = angle; if (!had || b.loosed || b.hx * b.hx + b.hy * b.hy < .1f) continue; var d = angle - was; if (d > MathF.PI) d -= MathF.PI * 2f; if (d < -MathF.PI) d += MathF.PI * 2f; _out[0] = MathF.Max(0f, _out[0] + Math.Clamp(d, -.5f, .5f) / (MathF.PI * 2f)); done = CrankTurns; } else if (n == 1) { _out[1] += MathF.Max(0f, right); done = LeverLong; } else { _out[2] += MathF.Max(0f, right) + MathF.Max(0f, left); done = ConeLong; }
                f.speed = n; f.pull = _out[n] / done; if (_out[n] < done) continue; f.part += (char)('0' + n); f.pull = 0f; f.speed = -1f; f.has = null; _cranked.Remove(p.key); Revision++; Tell("screw", p, b.At, "screw." + Screws[n]); if (f.part.Length < 3) continue; State.Flag("giant.fell." + Screws[n]); f.yaw = n == 0 ? f.yaw + 90f : n == 1 ? f.yaw + 180f : f.yaw; var outs = f.part; Beaten(f, p); f.part = outs; return;
            }
        }
        private void Flung(PlayerState p, FoeState f) { var b = p.body; Free(b); b.mode = Mode.Air; b.on = null; b.open = false; b.leap = b.At; b.top = b.y; b.rise = 2f; var d = b.At - f.at; var l = MathF.Max(.1f, MathF.Sqrt(d.x * d.x + d.z * d.z)); b.vx = d.x / l * 3f; b.vz = d.z / l * 3f; Hurt(p, 8f); }

        // ---- what the hands are at ----

        /// <summary>What both hands of a body work at, when it belongs to a foe: null, or a word for the hint.</summary>
        public static string HowOf(Body b) => b.mode != Mode.Led || b.on == null ? null : TugOf(b) != 0 ? "tug" : b.on == FaceAt || b.on == KnotAt || b.on == ShiftAt || b.on == GiantAt ? b.on.Substring(TugAt.Length) : null;
    }
}
