using System;

namespace StorybookFarm.Gorge
{
    /// <summary>Fights like somebody who has understood it: strikes on the beat, lifts the lamp when an arm comes, leaps over rings and runs out of shadows. Checks use it to weigh a fight.</summary>
    public sealed class GorgeFighter
    {
        private readonly GorgeGame _game; private readonly string _key; private readonly Random _dice; public float Sloppy; // seconds a blow may fall away from the beat
        public GorgeFighter(GorgeGame game, string key, float sloppy = .05f, int seed = 1) { _game = game; _key = key; Sloppy = sloppy; _dice = new Random(seed); }
        private float _late;

        public GorgeInput Next(P3? stay = null)
        {
            var p = _game.Find(_key); var b = p.body; var s = _game.State; var i = new GorgeInput { yaw = b.yaw }; FoeState foe = null; var near = 60f; foreach (var f in s.foes) { if (f.kind == GorgeGame.Tied || f.kind == GorgeGame.Loaded || f.ghost && f.of != _key || f.act == "gone" || f.act == "leave" || f.kind == GorgeGame.Twin && f.act == "dance" && near < 50f) continue; var far = P3.Flat(f.at, b.At) - (f.has != null && f.of == _key ? 8f : 0f); if (far < near) { near = far; foe = f; } }
            void Go(P3 to, bool run, float close = .3f) { var d = to - b.At; var l = MathF.Sqrt(d.x * d.x + d.z * d.z); if (l < close) return; i.mx = d.x / l; i.mz = d.z / l; i.run = run; i.yaw = MathF.Atan2(d.x, d.z) * 180f / MathF.PI; }
            foreach (var r in _game.Waves) { var gap = P3.Flat(r.At, b.At) - r.Wide; if (gap > 0f && gap < 1.1f && b.mode == Mode.Walk) i.jump = true; }
            if (foe == null) { if (stay is { } home) Go(home, false, 1f); return i; } var at = foe.at; var arm = 1.5f;
            if (foe.kind == GorgeGame.Giant)
            {
                if (foe.act == "slam" && P3.Flat(foe.to, b.At) < GorgeGame.SlamWide + 1f) { var d = b.At - foe.to; var l = MathF.Max(.1f, P3.Flat(foe.to, b.At)); Go(b.At + new P3(d.x / l * 3f + .1f, 0f, d.z / l * 3f), true); return i; }
                if (foe.act == "stuck" || foe.act == "dizzy") { at = foe.act == "stuck" ? foe.to : foe.at; arm = 3f; } else { if (P3.Flat(foe.at, b.At) < 5f) { var d = b.At - foe.at; Go(b.At + d, true); } else if (P3.Flat(foe.at, b.At) > 9f) Go(foe.at, true); return i; }
            }
            var gapTo = P3.Flat(at, b.At); if (gapTo > arm) Go(at, true); i.yaw = MathF.Atan2(at.x - b.x, at.z - b.z) * 180f / MathF.PI; if (foe.act == "wind" && foe.kind != GorgeGame.Horn && foe.time > .25f) i.raise = true;
            var off = _game.PulseOf(p).Off(_game.Now); if (off < -.2f) _late = (float)(_dice.NextDouble() * 2.0 - 1.0) * Sloppy; if (gapTo < arm + .5f && b.swing <= 0f && MathF.Abs(off - _late) < .02f) i.strike = true; return i;
        }
    }
}
