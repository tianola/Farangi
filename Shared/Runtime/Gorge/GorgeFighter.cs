using System;

namespace StorybookFarm.Gorge
{
    /// <summary>Fights like somebody who has understood it: strikes on the beat, lifts the lamp when an arm comes, leaps over rings and runs out of shadows. Checks use it to weigh a fight.</summary>
    public sealed class GorgeFighter
    {
        /// <summary>How somebody plays. Careful has understood every foe, hasty knows the beat but not the tricks, a beginner sees late and strikes beside the beat, and blind only runs at it and strikes.</summary>
        public enum Hand { Careful, Hasty, Beginner, Blind }

        private readonly GorgeGame _game; private readonly string _key; private readonly Random _dice; private readonly Hand _hand; public float Sloppy; // seconds a blow may fall away from the beat
        private float _late, _stroke = -1f, _since, _bold; private string _way; private int _wind, _chased; private readonly System.Collections.Generic.Queue<P3> _trail = new System.Collections.Generic.Queue<P3>(); private P3 _last;
        public GorgeFighter(GorgeGame game, string key, float sloppy = .05f, int seed = 1) { _game = game; _key = key; Sloppy = sloppy; _dice = new Random(seed); }
        public GorgeFighter(GorgeGame game, string key, Hand hand, int seed) : this(game, key, hand == Hand.Careful ? .05f : hand == Hand.Hasty ? .16f : hand == Hand.Beginner ? .3f : 9f, seed) => _hand = hand;

        public GorgeInput Next(P3? stay = null)
        {
            var p = _game.Find(_key); var b = p.body; var s = _game.State; var i = new GorgeInput { yaw = b.yaw }; FoeState foe = null; var near = 60f; foreach (var f in s.foes) { if (f.kind == GorgeGame.Tied || f.kind == GorgeGame.Loaded || f.ghost && f.of != _key || f.act == "gone" || f.act == "leave" || f.act == "sleep" || f.act == "sits" || f.kind == GorgeGame.Twin && f.act == "dance" && near < 50f) continue; var far = P3.Flat(f.at, b.At) - (f.has != null && f.of == _key ? 8f : 0f); if (far < near) { near = far; foe = f; } }
            void Go(P3 to, bool run, float close = .3f) { var d = to - b.At; var l = MathF.Sqrt(d.x * d.x + d.z * d.z); if (l < close) return; i.mx = d.x / l; i.mz = d.z / l; i.run = run; i.yaw = MathF.Atan2(d.x, d.z) * 180f / MathF.PI; }
            if (_hand != Hand.Blind) foreach (var r in _game.Waves) { var gap = P3.Flat(r.At, b.At) - r.Wide; if (gap > 0f && gap < (_hand == Hand.Beginner ? .75f : 1.1f) && b.mode == Mode.Walk) i.jump = true; }
            if (foe == null) { if (stay is { } home) Go(home, false, 1f); return i; } var at = foe.at; var arm = 1.5f; var knows = _hand == Hand.Careful; if (b.mode == Mode.Led) return Hands(b, foe); i.yaw = MathF.Atan2(at.x - b.x, at.z - b.z) * 180f / MathF.PI;
            if (knows && foe.kind == GorgeGame.Mute) return new GorgeInput { yaw = i.yaw }; if (knows && foe.kind == GorgeGame.Choir) return Sing(p, foe, i);
            if (foe.kind == GorgeGame.Giant)
            {
                if (foe.act == "slam" && P3.Flat(foe.to, b.At) < GorgeGame.SlamWide + 1f) { var d = b.At - foe.to; var l = MathF.Max(.1f, P3.Flat(foe.to, b.At)); Go(b.At + new P3(d.x / l * 3f + .1f, 0f, d.z / l * 3f), true); return i; }
                if (foe.act == "stuck" || foe.act == "dizzy") { at = foe.act == "stuck" ? foe.to : foe.at; arm = 3f; } else { if (P3.Flat(foe.at, b.At) < 5f) { var d = b.At - foe.at; Go(b.At + d, true); } else if (P3.Flat(foe.at, b.At) > 9f) Go(foe.at, true); return i; }
            }
            // Somebody who knows a thief lets it come and answers. The others run at it.
            var gapTo = P3.Flat(at, b.At); if (gapTo > arm) Go(_hand == Hand.Blind ? at : Trail(foe, b.At, at, gapTo), true); i.yaw = MathF.Atan2(at.x - b.x, at.z - b.z) * 180f / MathF.PI; if (_wind != foe.id || foe.act != "wind") { _wind = foe.act == "wind" ? foe.id : 0; _bold = (float)_dice.NextDouble(); }
            if (_hand != Hand.Blind && foe.act == "wind" && foe.kind != GorgeGame.Horn && foe.time > (_hand == Hand.Beginner ? .45f : .25f) && _bold > (_hand == Hand.Beginner ? .45f : _hand == Hand.Hasty ? .25f : 0f)) i.raise = true;
            if (_hand == Hand.Blind) { _since += GorgeGame.Tick; if (gapTo < arm + .5f && b.swing <= 0f && _since > .45f) { _since = (float)_dice.NextDouble() * .2f; i.strike = true; } return i; }
            var off = _game.PulseOf(p).Off(_game.Now); if (off < -.2f) _late = (float)(_dice.NextDouble() * 2.0 - 1.0) * Sloppy; if (gapTo < arm + .5f && b.swing <= 0f && MathF.Abs(off - _late) < .02f) i.strike = true; return i;
        }

        // Whoever runs off with something goes around corners and up ramps, and whoever runs after them goes the same way.
        private P3 Trail(FoeState foe, P3 me, P3 at, float gap)
        {
            if (foe.act != "flee" || _chased != foe.id) { _trail.Clear(); _chased = foe.act == "flee" ? foe.id : 0; _last = foe.at; return at; } if (P3.Flat(_last, foe.at) > .5f) _trail.Enqueue(_last = foe.at); while (_trail.Count > 0 && P3.Flat(_trail.Peek(), me) < .6f) _trail.Dequeue(); return gap > 2f && _trail.Count > 0 ? _trail.Peek() : at;
        }

        // The same stroke back, so that it lands on the beat.
        private GorgeInput Sing(PlayerState p, FoeState foe, GorgeInput i)
        {
            var far = P3.Flat(foe.at, p.body.At); if (far > 1.7f) { var d = foe.at - p.body.At; i.mx = d.x / far; i.mz = d.z / far; } if (_stroke < 0f && foe.act == "wind" && foe.part != null && far < 2.1f && p.body.swing <= 0f && MathF.Abs(_game.PulseOf(p).Off(_game.Now + Lands)) < .025f) { _stroke = 0f; _way = foe.part; }
            if (_stroke < 0f) return i; i.holds = GorgeStroke.Hand(_way, _stroke, out i.hx, out i.hy); _stroke += GorgeGame.Tick; if (!i.holds) _stroke = -1f; return i;
        }
        private const float Lands = .17f; // from the beginning of a stroke until the head goes through the middle

        // At a rope beside him: down when he pulls, up again in between.
        private GorgeInput Hands(Body b, FoeState foe) { var off = GorgeGame.Off(_game.Now + GorgeGame.Tick, GorgeGame.ShiftBeat); return new GorgeInput { yaw = b.yaw, hy = off is > -.05f and < .4f ? MathF.Max(-1f, b.hy - .06f) : MathF.Min(1f, b.hy + .08f) }; }

        /// <summary>What it would do with its hands now, beside moving: the verb of an offer worth taking, or null.</summary>
        public string Takes() { if (_hand != Hand.Careful) return null; var o = _game.FightOffer(_key); return o != null && o.Why == null && (o.Verb == "shift" || o.Verb == "snatch" || o.Verb == "face") ? o.Verb : null; }
    }
}
