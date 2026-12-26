using System;

namespace StorybookFarm.Gorge
{
    /// <summary>What a tool weighs in the hand and how far it reaches.</summary>
    public sealed class GorgeTool
    {
        public string Id; public float Mass = 1f, Reach = 2.2f;
        /// <summary>The hoe of the farm is what everybody starts with, and empty hands are the lightest thing there is.</summary>
        public static readonly GorgeTool Hoe = new GorgeTool { Id = "hoe" }, Hook = new GorgeTool { Id = "hook", Mass = .6f, Reach = 2.6f }, Hands = new GorgeTool { Id = "hands", Mass = .35f, Reach = 1.6f };
    }

    /// <summary>Which way a blow goes, as the one who strikes sees it.</summary>
    public static class Swung { public const string Left = "left", Right = "right", Over = "over", Thrust = "thrust", Under = "under"; }

    public struct GorgeBlow
    {
        public string Way;
        /// <summary>Metres a second times kilos, with the hoe at a brisk stroke near 1.</summary>
        public float Push;
        /// <summary>Seconds before the end of the tick in which the head passed the target.</summary>
        public float Ago;
    }

    /// <summary>
    /// A hand and the head of a tool behind it, joined by a spring. The blow lands when the head goes through the middle, not when a button goes down.
    /// The hand is at most 1 from the middle: x to the right, y up. Host, guest and automatic player run the same lines.
    /// </summary>
    [Serializable]
    public struct GorgeSwing
    {
        public float x, y, vx, vy, ox, oy, px, py; public bool spent; // the head and how fast it goes, where this stroke began, where the hand was a tick ago, and whether the head has landed already
        private const int Parts = 8; private const float Pull = 24f, Loss = .8f, Slow = 1.4f, Least = 3.2f, Brisk = 8f, Wind = .5f, Low = -.35f, Back = .3f, Jab = 5.5f;

        /// <summary>Takes the tool up where the hand is, at rest.</summary>
        public void Rest(float hx, float hy) { x = ox = px = hx; y = oy = py = hy; vx = vy = 0f; spent = false; }

        /// <summary>One tick. True when the head passed the target in it.</summary>
        public bool Step(GorgeTool tool, float hx, float hy, float seconds, out GorgeBlow blow)
        {
            blow = default; var hit = false; if (!(MathF.Abs(hx) <= 2f) || !(MathF.Abs(hy) <= 2f)) { hx = x; hy = y; } var l = MathF.Sqrt(hx * hx + hy * hy); if (l > 1f) { hx /= l; hy /= l; }
            var w = Pull / MathF.Sqrt(tool.Mass); var dt = seconds / Parts; for (var i = 0; i < Parts; i++)
            {
                var k = (i + 1f) / Parts; float toX = px + (hx - px) * k, toY = py + (hy - py) * k, fromX = x, fromY = y; vx += ((toX - x) * w - 2f * Loss * vx) * w * dt; vy += ((toY - y) * w - 2f * Loss * vy) * w * dt; x += vx * dt; y += vy * dt;
                var speed = MathF.Sqrt(vx * vx + vy * vy); float gx = x - ox, gy = y - oy; if (speed < Slow || gx * vx + gy * vy < 0f) { ox = x; oy = y; spent = false; continue; } if (spent || speed < Least) continue;
                var gone = MathF.Sqrt(gx * gx + gy * gy); if (gone < 1e-4f) continue; float dx = gx / gone, dy = gy / gone; var back = -(ox * dx + oy * dy); var need = MathF.Max(Wind, back); if (gone < need) continue;
                if (back < Back && (dy < MathF.Abs(dx) || speed < Jab)) continue; // out from the middle is only lifting the tool, unless it is a quick jab forward
                var before = (fromX - ox) * dx + (fromY - oy) * dy; var part = gone - before > 1e-5f ? Math.Clamp((need - before) / (gone - before), 0f, 1f) : 1f;
                spent = hit = true; blow = new GorgeBlow { Way = Name(dx, dy, oy), Push = tool.Mass * speed / Brisk * MathF.Min(1f, .55f + .45f * need), Ago = (Parts - i - part) * dt };
            }
            px = hx; py = hy; return hit;
        }

        /// <summary>As few letters as it takes, for the line to a friend.</summary>
        public string Text() { var c = System.Globalization.CultureInfo.InvariantCulture; return string.Join(" ", x.ToString("0.###", c), y.ToString("0.###", c), vx.ToString("0.##", c), vy.ToString("0.##", c), ox.ToString("0.###", c), oy.ToString("0.###", c), px.ToString("0.###", c), py.ToString("0.###", c), spent ? "1" : "0"); }
        public static bool Read(string text, out GorgeSwing s)
        {
            s = default; if (string.IsNullOrEmpty(text) || text.Length > 90) return false; var t = text.Split(' '); if (t.Length != 9) return false; var v = new float[9]; for (var i = 0; i < 9; i++) if (!float.TryParse(t[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v[i]) || !(MathF.Abs(v[i]) < 200f)) return false;
            s = new GorgeSwing { x = v[0], y = v[1], vx = v[2], vy = v[3], ox = v[4], oy = v[5], px = v[6], py = v[7], spent = v[8] > .5f }; return true;
        }

        // Up from low down lifts, up from the middle pushes away.
        private static string Name(float dx, float dy, float from) => MathF.Abs(dx) > MathF.Abs(dy) ? dx < 0f ? Swung.Left : Swung.Right : dy < 0f ? Swung.Over : from < Low ? Swung.Under : Swung.Thrust;
    }

    /// <summary>A whole stroke after one press, for whoever cannot or will not move a hand quickly. It goes the same way through GorgeSwing as every other stroke.</summary>
    public static class GorgeStroke
    {
        public const float Lasts = .34f; private const float Sweep = .16f, Aside = 9f, Down = 24f, Up = -6f;

        /// <summary>Towards where the eyes are: beside the foe from that side, at the floor from above, at the sky from below, else straight at it. Aside in degrees to the right of the foe, pitch in degrees down.</summary>
        public static string Toward(float aside, float pitch) => MathF.Abs(aside) > Aside && MathF.Abs(aside) < 75f ? aside > 0f ? Swung.Right : Swung.Left : pitch > Down ? Swung.Over : pitch < Up ? Swung.Under : Swung.Thrust;

        /// <summary>Where the hand is so many seconds after the press. False when it is over.</summary>
        public static bool Hand(string way, float seconds, out float x, out float y)
        {
            var k = MathF.Min(1f, seconds / Sweep); x = way == Swung.Right ? -.9f + 1.8f * k : way == Swung.Left ? .9f - 1.8f * k : 0f; y = way == Swung.Over ? .9f - 1.8f * k : way == Swung.Under ? -.9f + 1.8f * k : way == Swung.Thrust ? -.32f + 1.3f * k : 0f; return seconds < Lasts;
        }
    }
}
