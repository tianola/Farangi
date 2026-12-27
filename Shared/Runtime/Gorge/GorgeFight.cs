using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Somebody who wants something from a player. A thief takes a sense and runs with it, a horn sends rings along the floor, a hand wants the
    /// music back, a twin wears a face that is not its own, the giant is made of scrap.
    /// </summary>
    [Serializable]
    public sealed class FoeState
    {
        public int id; public string kind, act = "come", of, has, level, part; public float pull, speed, lean; // lean: how far off its balance blows have brought it, at 1 it opens. level: where it lives and stays. part: which colour, sound or letter it has. pull, speed: how far that has come out while somebody pulls, in metres. of: who it is after, or whose face it wears, or who alone can see it. has: the number of the sense it runs with
        public P3 at, to; public float yaw, time, took; public int life, step; public bool ghost, dim; // ghost: only in one head. dim: only somebody with moon in their eyes sees more than a shimmer
        [NonSerialized] public float alone, sure; [NonSerialized] internal GorgeGame.FoeWay way; [NonSerialized] public P3 heard; [NonSerialized] public string eyes, aim; [NonSerialized] public double asked, went, glanced; [NonSerialized] public bool busy, riled; [NonSerialized] public P3 home; // busy, home: it has work of its own, and where. alone: seconds without anybody in its level. way: how it gets around things. sure: how much it has noticed, heard and eyes: where and whom. aim, asked, went: whose turn it wants, when it asked and when it last had one
        public FoeState Copy() { var f = (FoeState)MemberwiseClone(); f.way = null; return f; }
    }

    // Fights. There is no bar of life: what is taken are colours, sounds and names, and a blow brings them back.
    // A blow counts for much when it falls on the beat, and for little when it does not.
    public sealed partial class GorgeGame
    {
        public const string Thief = "thief", Horn = "horn", Hand = "hand", Twin = "twin", Giant = "giant";
        public const float PartyBeat = 2f / 3f, OwnBeat = .8f, SwingTime = .32f, StrikeFar = 2.2f, StrikeWide = 75f, GrabFar = 1.5f, RingPace = 7f, RingFar = 10f, SlamWide = 3.2f, ParryTime = .5f; public const int GiantLife = 60;
        private readonly Body _foot = new Body(); private readonly List<Ring> _rings = new List<Ring>(); private readonly Dictionary<string, List<P3>> _shades = new Dictionary<string, List<P3>>(); private int _foe; private float _stir = 20f;
        public struct Ring { public P3 At; public float Wide; public int From; } public IReadOnlyList<Ring> Waves => _rings; // only a host knows these; a screen draws them from what it was told

        // ---- the beat ----

        /// <summary>Seconds since the first morning. One minute of the clock is one second.</summary>
        public double Now => (State.day - 1) * 1440.0 + State.clock;
        /// <summary>What beats where somebody stands: the drum, the breath of the houses, the fog.</summary>
        public GorgePulse PulseOf(PlayerState p) => ArenaAt(p.body.At).Pulse(this, p.body.At);
        /// <summary>How far a moment is from the nearest beat, in seconds; below zero before it.</summary>
        public static float Off(double at, float every) { var part = at / every; return (float)((part - Math.Round(part)) * every); }
        public bool OnBeat(PlayerState p, double at) { var pulse = PulseOf(p); var back = p.high == Backwards; return MathF.Abs(pulse.Off(at)) < (p.wide && !back ? pulse.Eased(Tuned) : pulse.Window(Tuned)) * (back ? 1f : Ear(p)) != back; }

        // What a body does besides walking. A guest foresees it with the same lines.
        private static bool Manners(Body b, ref GorgeInput input, out GorgeBlow blow)
        {
            blow = new GorgeBlow { Push = 1f };
            b.swing = MathF.Max(0f, b.swing - Tick); if (b.dazed > 0f) { b.dazed = MathF.Max(0f, b.dazed - Tick); input.mx = input.mz = 0f; input.jump = input.strike = input.holds = false; } b.raised = input.raise && b.mode == Mode.Walk;
            if (b.pose != 0 && (b.mode != Mode.Walk || input.jump || input.strike || input.holds || MathF.Abs(input.mx) + MathF.Abs(input.mz) > .05f)) b.pose = 0;
            var had = b.holds; b.holds = input.holds && (b.mode == Mode.Walk || b.mode == Mode.Air);
            if (b.holds) { if (!had) { b.arm.Rest(input.hx, input.hy); return false; } if (!b.arm.Step(GorgeTool.Hoe, input.hx, input.hy, Tick, out var landed) || b.swing > 0f) return false; blow = landed; b.swing = SwingTime; return true; }
            if (!input.strike || b.swing > 0f || b.mode != Mode.Walk && b.mode != Mode.Air) return false; b.swing = SwingTime; return true;
        }

        private static float Way(P3 from, P3 to) => MathF.Atan2(to.x - from.x, to.z - from.z) * 180f / MathF.PI;
        private static float Turn(float a, float b) { var d = a - b; return MathF.Abs(d - 360f * MathF.Round(d / 360f)); }

        private void Strike(PlayerState p, GorgeInput input, GorgeBlow blow)
        {
            var b = p.body; var pressed = Pressed(input) - blow.Ago; var on = OnBeat(p, pressed); var tired = b.breath < 4f; if (Uncover(p) || Nooser(p) != null) tired = true; var leans = Reaches(p) ? .8f : 0f; var hasty = _hasty.TryGetValue(p.key, out var off) && pressed - off < HastyFor; if (!on) _hasty[p.key] = pressed; var strong = on && !tired && !hasty; b.breath = MathF.Max(0f, b.breath - (on ? 1f : 7f)); var hit = false; var loud = .2f;
            for (var i = State.foes.Count - 1; i >= 0; i--)
            {
                var f = State.foes[i]; if (f.ghost && f.of != p.key || f.act == "gone") continue; var reach = StrikeFar + leans + (strong ? .5f : 0f) + (State.Has("giant") ? .4f : 0f) + (f.kind == Giant ? 1.6f : 0f); var at = f.kind == Giant && f.act == "stuck" ? f.to : f.at;
                if (P3.Flat(at, b.At) > reach || MathF.Abs(at.y - b.y) > 1.8f || P3.Flat(at, b.At) > .7f && Turn(Way(b.At, at), input.yaw) > StrikeWide) continue; hit = true; loud = MathF.Max(loud, (KindOf(f.kind)?.Loud ?? .5f) * (strong ? 1f : .7f)); Harm(f, p, strong ? 2 + Math.Min(8, b.flow) / 4 + (State.Has("giant") ? 1 : 0) : 1, strong, blow, input.yaw);
            }
            Recoils(p, blow, hit);
            if (strong && hit) { b.flow++; b.breath = MathF.Min(GorgeWalk.MostBreath(b), b.breath + 7f); } else if (!on) b.flow = 0; _blows[p.key] = (blow.Way, blow.Push, on); if (hit && Lives(Choir, LevelId(b.At)) == false) Recall(p, blow.Way); Tell(hit ? strong ? "strong" : "weak" : strong ? "beat" : "swing", p, b.At); Sounds(b.At, Muffled(b.At, loud, on), p); Knocks(p); Ripples(p, strong && hit);
        }

        private void Harm(FoeState f, PlayerState by, int much, bool strong, GorgeBlow blow, float yaw)
        {
            f.riled = true; if (f.ghost) { f.act = "gone"; Tell("ghost", by, f.at); return; } if (f.kind == Choir) { Answered(f, by, strong, blow); return; } if (f.act == "clings") { if (strong) Falls(f, by); else Tell("knuckles", by, f.at, f.kind); return; } if (KindOf(f.kind) is { } kind && kind.Struck(this, f, by, much, strong)) return;
            if (f.kind == Giant) { if (f.act == "sleep") return; if (f.act != "stuck" && f.act != "dizzy") { Tell("clank", by, f.at); return; } f.life -= much; Tell("bent", by, f.to, f.act); if (f.life <= 0) Beaten(f, by); return; }
            if (f.kind == Twin && Expects(f, by, strong, blow)) return;
            if (Glances(f, by, strong)) return;
            f.life -= f.act == "miss" ? much * 2 : much; var opens = Tips(f, blow, strong); if (Pushed(f, by, blow, yaw, strong && blow.Way != null && (opens || blow.Way == Swung.Thrust))) return; if (f.life <= 0) { Beaten(f, by); return; } if (strong && blow.Way == Swung.Under) Spills(f); if (f.act == "tug") { if (strong) f.pull += .15f; } else if (f.act != "press" || strong) { if (opens) f.lean = 0f; Do_(f, opens ? "open" : "hurt"); } Tell("hurt", by, f.at, f.kind);
        }

        // Beside the beat a blow does not stop an arm that is already coming, and one after another only the first is felt.
        private const float GlanceFor = 1.6f, HastyFor = .7f; private readonly Dictionary<string, double> _hasty = new Dictionary<string, double>(); // whoever strikes again right after a blow beside the beat has not got the tool back yet
        private bool Glances(FoeState f, PlayerState by, bool strong)
        {
            if (strong || f.act == "open" || f.act == "miss" || f.act == "tug") { f.glanced = 0; return false; } var again = Now - f.glanced < GlanceFor; f.glanced = Now; if (!again && f.act != "wind") return false; if (!again && --f.life <= 0) { Beaten(f, by); return true; } Tell("glances", by, f.at, f.kind); return true;
        }

        private void Beaten(FoeState f, PlayerState by)
        {
            GiveBack(f); if (f.kind == Twin) { Kneel(f); return; }
            if (f.kind == Giant) { State.Flag("giant"); GorgeItems.Add(Fits(by.basket, "cog") ? by.basket : State.chest, "cog"); Do_(f, "fall"); Revision++; Tell("giantDown", null, f.at); return; }
            Warms(f.kind, -.03f); Tell("foeDown", by, f.at, f.kind); f.act = "gone"; Revision++;
        }

        // ---- what is done to a player ----

        // Pushed off the feet, away from something. It is a short leap, so the ground decides where it ends.
        private void Shove(PlayerState p, P3 from, float breath)
        {
            var b = p.body; var d = b.At - from; var l = MathF.Max(.1f, MathF.Sqrt(d.x * d.x + d.z * d.z)); Unhand(p); if (b.mode == Mode.Walk) { b.leap = b.At; b.top = b.y; } if (b.mode == Mode.Walk || b.mode == Mode.Air) { b.mode = Mode.Air; b.on = null; b.open = false; b.rise = 2.6f; b.vx = d.x / l * 4.2f; b.vz = d.z / l * 4.2f; }
            b.flow = 0; b.pose = 0; b.dazed = .35f; p.holding = null; Hurt(p, breath);
        }

        private void Hurt(PlayerState p, float breath) { if (p.high == Stone) return; var b = p.body; b.breath -= breath; if (b.breath > 0f || breath <= 0f) { b.breath = MathF.Max(0f, b.breath); return; } b.breath = 0f; Fall(p); }

        // Nobody dies. They wake somewhere safe in the same level, and something with their face walks about until they find it.
        private void Sinks(PlayerState p)
        {
            var b = p.body; Tell("fell", p, b.At); var fell = b.mode == Mode.Air ? b.leap : b.At; var level = LevelId(b.At); b.At = Wake(p, level); b.even = b.y; Free(b); b.breath = 55f; b.flow = 0; b.dazed = 1.2f; b.pose = level == Party_ ? 1 : 0; p.safe = 14f; p.holding = null;
            if (!p.twin) { p.twin = true; Lost(p, level, fell); Imprint(p); Tell("twin", p, b.At); } for (var i = p.basket.Count - 1; i >= 0; i--) { var s = p.basket[i]; if (GorgeItems.Of(s.id)?.Kind != "find" || s.id == Lamp) continue; GorgeItems.Add(p.kept, s.id, s.n); p.basket.RemoveAt(i); }
            foreach (var f in State.foes) if (f.of == p.key && f.kind != Twin && f.has == null) f.of = null; Revision++;
        }

        // ---- what they do ----

        internal void Do_(FoeState f, string act) { f.act = act; f.time = 0f; if (act == "wind") f.went = Now; }
        internal void Tell_(string what, PlayerState who, P3 at, string key) => Tell(what, who, at, key);
        /// <summary>Somebody new, in the level where they stand. Without a life they get the one of their kind.</summary>
        public FoeState Rouse(string kind, P3 at, string of = null, int life = 0)
        {
            var known = KindOf(kind) ?? throw new ArgumentException("nobody has written the foe " + kind, nameof(kind)); var f = new FoeState { id = ++_foe, kind = kind, at = at, to = at, of = of, life = life > 0 ? life : known.Life, level = LevelId(at) }; State.foes.Add(f); return f;
        }

        // Feet that obey the same ground as everybody's.
        private void Stride(FoeState f, float dx, float dz, bool turn = true) { _foot.At = f.at; _foot.yaw = f.yaw; GorgeWalk.Feet(Ground, _foot, dx, dz); f.at = _foot.At; if (turn && (dx != 0f || dz != 0f)) f.yaw = MathF.Atan2(dx, dz) * 180f / MathF.PI; }
        internal PlayerState Prey(FoeState f, float far)
        {
            if (Calm(f)) return null; PlayerState best = null; foreach (var p in State.players) { if (!Fit(p) || Holding(p) || Masked(p) || LevelId(p.body.At) != f.level || f.ghost && p.key != f.of) continue; var d = (p.body.At - f.at).Length; if (d < far) { far = d; best = p; } } return best;
        }
        private bool Calm(FoeState f) => Quiet && !f.riled && f.kind != Twin; // with the heart unplugged nobody tells them what to bring, so none of them begins
        // Whoever sits by a fire is left alone, and so is somebody who has just woken up on the floor.
        private bool Fit(PlayerState p) => p.here && p.safe <= 0f && p.high != Backwards && (p.body.mode == Mode.Walk || p.body.mode == Mode.Air || TugOf(p.body) != 0) && p.body.pose != 2 && !ArenaAt(p.body.At).Safe(this, p.body.At);
        private bool Fair(PlayerState p) => Fit(p) && GorgeMap.Party(p.body.At);
        private bool AnyAtParty() { foreach (var p in State.players) if (p.here && p.body.mode != Mode.Sleep && GorgeMap.Party(p.body.At)) return true; return false; }
        private bool Peopled(string level) { foreach (var p in State.players) if (p.here && p.body.mode != Mode.Sleep && LevelId(p.body.At) == level) return true; return false; }

        // A foe makes up its mind on a beat, so whoever hears the music knows when it comes.
        private bool Beats(float every) { var a = Now / every; return Math.Floor(a) != Math.Floor((Now - Tick) / every); }
        internal bool Beats(FoeState f, int many = 1) => Arena(f.level).Pulse(this, f.at).Turned(Now - Tick, Now, many);

        private const float Listens = 5f; // seconds it stands and listens before it goes back to work
        private const float Lonely = 2f; // seconds an empty level keeps its foes, so that a step over the border ends no fight
        private void Fights()
        {
            foreach (var p in State.players) if (p.safe > 0f) p.safe -= Tick; Passing(); Covers(); Whistles(); Heal(); Think(); Remembers(); Knees(); Seen_(); Answers(); Catches(); Knots(); Shifts(); Roads(); Scalers();
            for (var i = State.foes.Count - 1; i >= 0; i--)
            {
                var f = State.foes[i]; f.level ??= LevelId(f.at); f.time += Tick; f.lean = MathF.Max(0f, f.lean - Steadies * Tick); f.alone = Peopled(f.level) ? 0f : f.alone + Tick; var kind = KindOf(f.kind);
                if (kind == null || f.act == "gone" || f.act == "leave" && f.time > 5f || f.alone > Lonely) { if (f.act != "gone") Drop(f); foreach (var p in State.players) if (Pulls(p, f)) Unhand(p); State.foes.RemoveAt(i); continue; } if (f.alone > 0f) continue; if (f.act == "tug") Tussle(f); else if (f.act == "clings") Clings(f); else kind.Step(this, f);
            }
            Below(); Rings(); Stir();
        }

        // On its feet again: it runs on with what it has, or comes back for more.
        private void Again(FoeState f) { if (f.has == null) { Do_(f, "come"); return; } Do_(f, "flee"); f.time = Thread(f); }
        internal bool Reels(FoeState f) { if (f.act == "hurt") { if (f.time > .3f) Again(f); return true; } if (f.act == "open") { if (f.time > OpenFor * Arena(f.level).Pulse(this, f.at).Turn) Again(f); return true; } if (f.act == "miss") { if (f.time > 1f) Again(f); return true; } if (f.act == "leave") { Toward(f, Shade(f.level, f.at, true), 3.4f); return true; } return false; }

        // Comes close, lifts its arms, and reaches out on the next beat but one.
        private void Steal(FoeState f)
        {
            if (Reels(f)) return; if (f.act == "flee") { if (Dances(f)) return; Toward(f, f.to, 3.3f); if (f.time > 9f || P3.Flat(f.at, f.to) < 1f && MathF.Abs(f.at.y - f.to.y) < 2f) { Drop(f); f.act = "gone"; } return; }
            if (Busy(f) || Gathers(f)) return; var p = Prey(f, 40f); if (p == null) { if (f.busy) Do_(f, "listen"); else if (f.time > 6f || f.ghost) Do_(f, "leave"); return; } if (!f.ghost) f.of = p.key; var far = (p.body.At - f.at).Length;
            if (f.act == "wind") { f.yaw = Way(f.at, p.body.At); if (f.time < Warns(f) || !Beats(f)) return; Reach_(f, p, far); return; }
            var turn = far < 3.4f && MayAttack(f, p); if (far < 1.9f && turn) { Do_(f, "wind"); Tell("wind", p, f.at, f.kind); return; } if (far < 3.4f && !turn) { Circle(f, p); return; } var side = far > 5f ? 0f : MathF.Sin((float)(Now % 100.0) * 2.1f + f.id * 2f) * 1.6f; var d = p.body.At - f.at; var to = p.body.At + new P3(d.z / far * side, 0f, -d.x / far * side); Toward(f, to, far > 7f ? 3.2f : 2.4f);
        }

        // Whoever was sent after nobody has work of its own, and first has to make somebody out. True while it is not after anybody. At the party they come for the dancers.
        private bool Busy(FoeState f)
        {
            if (f.ghost || f.level == Party_ || !f.busy && f.of != null) return false; if (!f.busy) { f.busy = true; f.home = f.at; } var seen = Notice(f); var uneasy = Uneasy(f, out var at);
            if (f.act != "work" && f.act != "listen") { if (f.of != null && uneasy) return false; f.of = null; Do_(f, uneasy ? "listen" : "work"); }
            if (seen != null) { f.of = seen.key; Do_(f, "come"); Tell("madeOut", seen, f.at, f.kind); return false; }
            if (f.act == "work" && uneasy) { Do_(f, "listen"); Tell("listens", null, f.at, f.kind); }
            if (f.act == "listen") { if (!uneasy && f.time > Listens) { f.of = null; Do_(f, "work"); return true; } if (f.time < 1.2f || P3.Flat(f.at, at) < 1.6f) f.yaw = Way(f.at, at); else Toward(f, at, 1.5f); return true; }
            var next = f.home + new P3(MathF.Sin(f.step * 2.4f + f.id) * 2.6f, 0f, MathF.Cos(f.step * 2.4f + f.id) * 2.6f); if (f.time > 7.5f) { f.step++; Do_(f, "work"); } else if (f.time > 4.8f && P3.Flat(f.at, next) > .4f) Toward(f, next, 1.1f); return true; // 4.8 s: both hands have held something up to the eyes
        }

        // Not its turn: walks around whoever it wants, never closer than an arm can reach, and hesitates now and then.
        internal void Circle(FoeState f, PlayerState p)
        {
            var d = f.at - p.body.At; var l = MathF.Max(.1f, MathF.Sqrt(d.x * d.x + d.z * d.z)); var way = f.id % 2 == 0 ? 1f : -1f; if (l > 2.4f && (int)(Now * .7 + f.id * .37) % 3 == 0) { f.yaw = Way(f.at, p.body.At); return; }
            var ring = p.body.At + new P3(d.x / l * 2.9f - d.z / l * way, 0f, d.z / l * 2.9f + d.x / l * way); Toward(f, ring, 1.8f); f.yaw = Way(f.at, p.body.At);
        }

        // True when it touched somebody.
        internal bool Reach_(FoeState f, PlayerState p, float far)
        {
            var b = p.body; Stride(f, MathF.Sin(f.yaw * MathF.PI / 180f) * MathF.Min(.7f, MathF.Max(0f, far - .7f)), MathF.Cos(f.yaw * MathF.PI / 180f) * MathF.Min(.7f, MathF.Max(0f, far - .7f))); far = (b.At - f.at).Length; Tell("reach", p, f.at, f.kind);
            if (far > GrabFar || b.mode == Mode.Air && b.y - f.at.y > .45f) { Do_(f, "miss"); return false; } if (f.ghost) { f.act = "gone"; Tell("ghost", p, f.at); return false; }
            if (b.raised && _last.TryGetValue(p.key, out var i) && Turn(Way(b.At, f.at), i.yaw) < 60f) { Do_(f, "miss"); if (p.lit < ParryTime) { b.flow += 2; f.time = -.8f; Tell("parry", p, f.at); return false; } Tell("block", p, f.at); Hurt(p, 14f); return false; }
            if (f.kind == Twin) { Shove(p, f.at, 26f); Do_(f, "miss"); return true; } var sense = f.kind == Hand ? Sense.Sound : f.level == Party_ ? 1 + f.id % 3 : Arena(f.level).Takes; if (!Rob(f, p, sense)) { Shove(p, f.at, 24f); Do_(f, "miss"); return true; } Shove(p, f.at, 24f); f.to = Shade(f.level, f.at, true); Do_(f, "flee"); Revision++; return true;
        }

        // A box on legs. It keeps its distance and sends a ring along the floor on the first beat of every second bar: one leaps over it.
        private void Hoot(FoeState f)
        {
            if (Reels(f) || Gathers(f)) return; var p = Prey(f, 40f); if (p == null) { if (f.time > 6f) Do_(f, "leave"); return; } var hates = f.step == 1; var far = (p.body.At - f.at).Length; f.yaw = Way(f.at, p.body.At); if (f.act == "wind") { if (Beats(f, hates ? 1 : 2) && f.time > .5f) { _rings.Add(new Ring { At = f.at, From = f.id }); f.step = 0; Tell("ring", null, f.at); Do_(f, "come"); } return; }
            if (Beats(f, hates ? 1 : 4) && far < 11f) { Do_(f, "wind"); Tell("wind", p, f.at, f.kind); return; } if (far > (hates ? 4f : 6f)) Toward(f, p.body.At, hates ? Hates : 1.5f); else if (far < 3.5f) { Toward(f, f.at + (f.at - p.body.At), 1.3f); f.yaw = Way(f.at, p.body.At); }
        }

        private void Rings()
        {
            for (var i = _rings.Count - 1; i >= 0; i--)
            {
                var r = _rings[i]; var was = r.Wide; r.Wide += RingPace * Tick; _rings[i] = r; if (r.Wide > RingFar) { _rings.RemoveAt(i); continue; } Topple(r, was);
                foreach (var p in State.players) { if (!Fit(p) || p.body.mode != Mode.Walk || MathF.Abs(p.body.y - r.At.y) > .6f) continue; var far = P3.Flat(p.body.At, r.At); if (far < was || far > r.Wide) continue; var wax = GorgeItems.Count(p.basket, Wax) > 0; Take(p.body, Sense.Sound, wax ? .03f : .12f); Tell("rung", p, p.body.At); Shove(p, r.At, 16f); }
            }
        }

        // It wants the music back. It only fights whoever stands in its way.
        private void Work(FoeState f)
        {
            if (Reels(f)) return; if (f.act == "flee") { Steal(f); return; } var desk = Place.Spot("desk").At; if (State.rave.hush <= 0f) { if (f.act != "leave") Do_(f, "leave"); return; }
            var p = Prey(f, 2.3f); if (f.act == "wind") { if (p == null) { Do_(f, "come"); return; } f.yaw = Way(f.at, p.body.At); if (f.time >= .5f && Beats(f)) Reach_(f, p, (p.body.At - f.at).Length); return; }
            if (f.act == "press") { if (f.time > Slides(f)) Slide(f); return; } if (P3.Flat(f.at, desk) < 1f) { Do_(f, "press"); Tell("press", null, f.at); return; } if (p != null && f.time > .8f) { Do_(f, "wind"); Tell("wind", p, f.at, f.kind); return; } Toward(f, desk, 2.7f);
        }

        // ---- the giant ----

        private GorgeReply Gong(PlayerState p, string target)
        {
            if (At(p, target, "gong") == null) return GorgeReply.No("no.far"); if (State.Has("giant")) return GorgeReply.No("no.giantDone"); foreach (var x in State.foes) if (x.kind == Giant) return GorgeReply.No("no.giantUp"); if (State.rave.hush > 0f) return GorgeReply.No("no.giantHush");
            var f = Rouse(Giant, GorgeMap.Giant, p.key, GiantLife); Do_(f, "rise"); Tell("giantUp", null, f.at); return GorgeReply.Yes("yes.gong");
        }

        // He lifts a fist, the shadow stays where somebody stood, and he brings it down two bars later. While it is stuck in the floor it can be bent.
        private void Lumber(FoeState f)
        {
            var angry = f.life < GiantLife / 2; var beat = PartyBeat * (State.rave.mix == Drums ? .75f : 1f); switch (f.act)
            {
                case "rise": if (f.time > 3.2f) Do_(f, "come"); return; case "fall": if (f.time > 9f) f.act = "gone"; return; case "dizzy": if (f.time > PartyBeat * 8f) Do_(f, "come"); return;
                case "slam": if (f.time < beat * (angry ? 3f : 4f)) return; Tell("slam", null, f.to); foreach (var p in State.players) if (Fair(p) && P3.Flat(p.body.At, f.to) < SlamWide && MathF.Abs(p.body.y - f.to.y) < 3f) { Take(p.body, Sense.Colour, .12f); Shove(p, f.to, 38f); } if (angry && !Unscrewed(f, 0)) { _rings.Add(new Ring { At = f.to }); Tell("ring", null, f.to); } Do_(f, "stuck"); return;
                case "stuck": if (f.time > beat * (Unscrewed(f, 0) ? 9f : 5f)) { f.step++; Do_(f, "come"); } return;
                case "stamp": if (f.time < beat * 3f || !Beats(PartyBeat)) return; _rings.Add(new Ring { At = f.at, From = f.id }); Tell("ring", null, f.at); if (f.time > beat * (angry ? 6.5f : 4.5f)) { f.step++; Do_(f, "come"); } return;
            }
            if (f.act == "sleep") return; var prey = Prey(f, 60f); if (prey == null) { if (f.time > 20f) { f.act = "gone"; Tell("giantSits", null, f.at); } return; } var far = P3.Flat(prey.body.At, f.at); if (far > 6f) { Toward(f, prey.body.At, angry ? 2.3f : 1.7f); if (f.time < 6f) return; } else f.yaw = Way(f.at, prey.body.At);
            if (f.time < beat * 2f || far > 11f || !Beats(PartyBeat)) return; if ((f.step % 3 == 2 || Unscrewed(f, 1)) && !Unscrewed(f, 2)) { Do_(f, "stamp"); Tell("wind", null, f.at, f.kind); return; } if (Unscrewed(f, 1)) return; f.to = prey.body.At; f.yaw = Way(f.at, f.to); Do_(f, "slam"); Tell("shadow", null, f.to);
        }

        // ---- who comes, and when ----

        // A dark place far from everybody. With near it is the closest one that is not right here.
        private P3 Shade(P3 from, bool near) => Shade(Party_, from, near);
        private P3 Shade(string level, P3 from, bool near)
        {
            var best = from; var most = float.MinValue; foreach (var at in Shades(level))
            {
                if (level != Party_ && !Ground.Stand(at.x, at.y, at.z, out _)) continue; var least = 99f; foreach (var p in State.players) if (p.here) least = MathF.Min(least, (p.body.At - at).Length); var worth = MathF.Min(least, 16f) - (Seen(at + new P3(0f, 1f, 0f)) ? 8f : 0f) - (near ? .35f * (at - from).Length : 0f) + State.Roll(40) * .1f; if (worth > most) { most = worth; best = at; }
            }
            return best;
        }

        // Until a level has dark corners of its own, one hides where things get lost, or behind a door.
        private List<P3> Shades(string level)
        {
            if (_shades.TryGetValue(level, out var all)) return all; all = new List<P3>(); foreach (var kind in new[] { "shade", "find", "house", "phone" }) { foreach (var s in Place.Kind(kind)) if (LevelId(s.At) == level) all.Add(s.At); if (all.Count > 0) break; } if (all.Count == 0) foreach (var s in Place.Spots) if (LevelId(s.At) == level) all.Add(s.At); return _shades[level] = all;
        }

        private void Stir()
        {
            foreach (var p in State.players)
            {
                if (!p.here || !p.twin) continue; var about = false; foreach (var f in State.foes) about |= f.kind == Twin && f.of == p.key; if (about) continue; var (level, at) = Lost(p); if (LevelId(p.body.At) != level) continue; if (!Ground.Stand(at.x, at.y, at.z, out _)) at = Wake(p, level);
                if (level == Party_) foreach (var c in GorgeMap.Crowd) if ((c - p.body.At).Length > (at - p.body.At).Length) at = c; var twin = Rouse(Twin, at, p.key, 7); twin.home = at; Do_(twin, "dance");
            }
            if (!AnyAtParty() || Quiet) return;
            if (State.rave.hush > 0f) { Guard(); return; } _stir -= Tick; if (_stir > 0f) return; var late = State.clock > 22 * 60f; _stir = late ? 14f + State.Roll(14) : 26f + State.Roll(26); var most = late ? 1 : 0; var real = 0; PlayerState who = null; foreach (var p in State.players) if (Fair(p)) { most++; if (who == null || State.Roll(2) == 0) who = p; } foreach (var f in State.foes) if (!f.ghost && f.kind != Twin) { real++; if (f.kind == Giant) return; }
            if (who == null || real >= most + (Temper(Thief) < -.5f ? 1 : 0)) return; if (State.Roll(4) == 0) Rouse(Horn, Shade(who.body.At, false), who.key, 8); else Rouse(Thief, Shade(who.body.At, false), who.key, 4).dim = State.Roll(4) == 0;
        }
    }
}
