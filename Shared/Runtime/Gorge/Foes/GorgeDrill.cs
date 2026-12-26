using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// One whole fight played without a person, with any kind of foe: it hides, makes itself heard, lets something be taken, runs after it and pulls it back.
    /// A test runs it with the rules alone, -gorgeFight runs the same steps in the built game and takes a picture whenever Moment changes.
    /// It holds the breath through the rules, so it needs the host's game. The pull is its own unless somebody brings Hands.
    /// </summary>
    public sealed class GorgeDrill
    {
        /// <summary>What a kind that steals goes through, in this order.</summary>
        public static readonly string[] Moments = { "at-work", "hidden", "heard", "warning", "robbed", "flees", "opened", "pulling", "taken-back" };
        private const float Tick = GorgeGame.Tick;
        private readonly GorgeGame _g; private readonly string _key, _kind; private int _seq; private float _yaw, _right = 1f, _left; private bool _down = true;

        public string Moment { get; private set; } = ""; public FoeState Foe { get; private set; }
        public readonly List<string> Seen = new List<string>(), Trouble = new List<string>();
        /// <summary>What was taken, how long the chase and the pull took, and how far off the feet were when it began.</summary>
        public string Part { get; private set; } public float Chased { get; private set; } public float Pulled { get; private set; } public float Ahead { get; private set; }

        /// <summary>Somebody else takes hold and pulls, with real keys and a real mouse. While Reaches is true they move the player, and end it with Let.</summary>
        public bool Hands; public bool Reaches { get; private set; }
        /// <param name="seconds">How long they pulled.</param>
        public void Let(float seconds) { Reaches = false; Pulled = seconds; }
        /// <summary>Another one to look at, after the fight.</summary>
        public void Watch(FoeState foe) => Foe = foe;
        /// <summary>They have hold of it and pull.</summary>
        public void Hauls() => Now("pulling");

        public GorgeDrill(GorgeGame game, string key, string kind) { if (!game.Knows(kind)) throw new ArgumentException("nobody has written the foe " + kind, nameof(kind)); _g = game; _key = key; _kind = kind; }

        private PlayerState P => _g.Find(_key); private Body B => P.body;
        private void Now(string moment) { Moment = moment; if (!Seen.Contains(moment)) Seen.Add(moment); }
        private float Far => (Foe.at - B.At).Length; private bool Gone => Foe.act == "gone" || !_g.State.foes.Contains(Foe);

        private GorgeInput Stand(bool face = true) { if (face) _yaw = Way(B.At, Foe.at); return new GorgeInput { seq = ++_seq, yaw = _yaw }; }
        private GorgeInput Go(P3 to, bool run, bool look = false) { var d = to - B.At; var l = MathF.Max(.01f, MathF.Sqrt(d.x * d.x + d.z * d.z)); _yaw = look ? Way(B.At, Foe.at) : Way(B.At, to); return l < .15f ? new GorgeInput { seq = ++_seq, yaw = _yaw } : new GorgeInput { seq = ++_seq, yaw = _yaw, mx = d.x / l, mz = d.z / l, run = run }; }
        private static float Way(P3 a, P3 b) => MathF.Atan2(b.x - a.x, b.z - a.z) * 180f / MathF.PI;

        // One hand after the other, as on a rope.
        private GorgeInput Pull()
        {
            const float d = 1.6f * Tick; if (_down) { _right = MathF.Max(-1f, _right - d); _left = MathF.Min(1f, _left + d * 2f); if (_right <= -1f) _down = false; } else { _left = MathF.Max(-1f, _left - d); _right = MathF.Min(1f, _right + d * 2f); if (_left <= -1f) _down = true; }
            var i = Stand(); i.hy = _right; i.ly = _left; i.left = !_down; i.loosed = !_down; return i;
        }

        /// <summary>Puts both in the level of that spot, and plays. Every step is the input of one tick.</summary>
        public IEnumerable<GorgeInput> Run(string spot)
        {
            _g.State.foes.Clear(); var (from, there) = Floor(_g.Place.Spot(spot).At); var b = B; b.mode = Mode.Walk; b.on = null; b.At = from; b.even = b.y; b.breath = 100f; P.safe = 0f; Foe = _g.Rouse(_kind, there); Foe.yaw = Way(from, there); var time = 0f;

            for (; time < 1.5f && Foe.act != "wind"; time += Tick) yield return Stand(); if (Foe.of == null) Now("at-work");
            for (time = 0f; time < 12f && Foe.sure < .5f && Foe.act != "wind"; time += Tick) yield return Far > 6f ? Go(Foe.at, false) : Stand();

            // It has caught something out of the corner of its eye. Hold the breath and walk away: it goes to where they were.
            var was = b.At; if (!_g.HoldBreath(P)) Trouble.Add("could not hold the breath"); var away = Aside(was);
            for (time = 0f; _g.Holding(P) && b.breath > 20f; time += Tick) { if (Foe.act == "wind") { Trouble.Add("attacked somebody who hides"); break; } if (time > 3f) Now("hidden"); yield return time < 1f ? Stand() : Go(away, false, true); }

            // A whistle needs breath, so it ends the hiding, and it says where they are now.
            if (!_g.Do(_key, new GorgeAct { verb = "whistle" }).Ok) Trouble.Add("could not whistle"); yield return Stand(); yield return Stand(); if (_g.Holding(P)) Trouble.Add("whistled with a held breath");
            if (Foe.sure > .3f && (Foe.heard - b.At).Length < 1f) { for (time = 0f; time < .4f; time += Tick) yield return Stand(); Now("heard"); } else Trouble.Add($"the whistle was not heard from {Far:0.0} m"); for (time = 0f; time < .6f; time += Tick) yield return Stand();

            b.breath = MathF.Max(b.breath, 80f); for (time = 0f; time < 60f && Foe.has == null && !Gone; time += Tick) { if (Foe.act == "wind" && Foe.time > .25f) Now("warning"); if (Foe.act == "work" && P.hush <= 0f) _g.Do(_key, new GorgeAct { verb = "whistle" }); yield return Foe.act == "work" && Far > 5f ? Go(Foe.at, false) : Stand(); }
            if (Foe.has == null) { Trouble.Add(_kind + " took nothing in a minute, it is at " + Foe.act); yield break; } Part = Foe.part; for (time = 0f; time < .25f; time += Tick) yield return Stand();
            Now("robbed"); while (b.mode != Mode.Walk || b.dazed > 0f) yield return Stand(); Ahead = Far; if (MathF.Abs(b.y - Foe.at.y) > 2f) Trouble.Add($"pushed off the edge, {Foe.at.y - b.y:0.0} m down");

            // After it, and a blow on the beat throws it off its balance.
            for (time = 0f; time < 30f && Foe.act != "open" && !Gone && Foe.has != null; time += Tick)
            {
                if (time > .5f && Moment == "robbed") Now("flees"); var i = Far > 1.2f ? Go(Foe.at, true) : Stand(); if (Far < 2f && b.swing <= 0f && _g.OnBeat(P, _g.Now)) { i.strike = true; i.at = _g.State.clock; } yield return i;
            }
            Chased = time; if (Foe.act != "open") { Trouble.Add($"it got away with {Part}, {Far:0.0} m ahead after {time:0.0} s"); yield break; }
            for (time = 0f; time < 5f && Foe.act == "open"; time += Tick) { if (time > .2f) Now("opened"); if (time > .7f && Far < GorgeGame.TugFar && b.mode == Mode.Walk) { if (Hands) { Reaches = true; break; } var r = _g.Do(_key, new GorgeAct { verb = "pull" }); if (!r.Ok) { Trouble.Add("could not pull: " + r.Key); yield break; } break; } yield return Far > 1.2f ? Go(Foe.at, true) : Stand(); }
            while (Reaches) yield return Stand();
            if (!Hands) for (time = 0f; time < 15f && GorgeGame.TugOf(b) == Foe.id; time += Tick) { if (time > .7f) Now("pulling"); Pulled = time; yield return Pull(); }
            if (_g.Lacks(P, Part)) Trouble.Add("pulled and still lacks " + Part); else Now("taken-back"); for (time = 0f; time < 1f; time += Tick) yield return Stand();
        }

        // Two places on one floor that see each other, with a clear walk between, as far apart as it allows up to ten metres.
        private (P3, P3) Floor(P3 near)
        {
            var best = (near, near + new P3(1f, 0f, 0f)); var most = 0f; for (var r = 0; r < 4; r++) for (var a = 0; a < 8; a++)
                {
                    var from = near + new P3(MathF.Sin(a * .785f) * r * 2f, 0f, MathF.Cos(a * .785f) * r * 2f); if (!_g.Ground.Stand(from.x, from.y, from.z, out var h) || MathF.Abs(h - near.y) > 1f) continue; from.y = h;
                    for (var w = 0; w < 24; w++) { var (far, end) = Along(from, w * 15f, 10f); if (far > most + .2f) { most = far; best = (from, end); } }
                }
            if (most < 4f) Trouble.Add($"only {most:0.0} m of floor"); return best;
        }

        // How far one can walk straight on, with room on both sides.
        private (float, P3) Along(P3 from, float way, float most)
        {
            float x = MathF.Sin(way * MathF.PI / 180f), z = MathF.Cos(way * MathF.PI / 180f); var at = from; var far = 0f; for (; far < most; far += .25f)
            {
                var next = new P3(at.x + x * .25f, at.y, at.z + z * .25f); if (!_g.Ground.Stand(next.x, next.y, next.z, out var h) || MathF.Abs(h - at.y) > .3f || !_g.Ground.Stand(next.x + z * .5f, h, next.z - x * .5f, out _) || !_g.Ground.Stand(next.x - z * .5f, h, next.z + x * .5f, out _)) break; next.y = h; at = next;
            }
            return (far, at);
        }

        // Where to slip away to: the longest way that does not lead towards the foe, and not to its very end, because a robber pushes.
        private P3 Aside(P3 from) { var best = from; var most = 0f; var foe = Way(from, Foe.at); for (var w = 0; w < 24; w++) { var turn = MathF.Abs(w * 15f - foe - 360f * MathF.Round((w * 15f - foe) / 360f)); if (turn < 60f) continue; var (far, end) = Along(from, w * 15f, 7f); if (far > most) { most = far; best = P3.Between(from, end, MathF.Max(0f, far - 2f) / MathF.Max(.1f, far)); } } return best; }
    }
}
