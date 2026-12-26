using System;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The music of the hole in the rock, worked out from nothing: no recordings, nobody else's track. 180 beats a minute, eight layers of
    /// sixteen bars that all end where they begin, so any of them can be louder or silent at any moment without falling out of step.
    /// No Unity in here: the client plays it, a test measures it.
    /// </summary>
    public static class GorgeMusic
    {
        public const int Rate = 44100, Beat = Rate / 3, Bar = Beat * 4, Bars = 16, Length = Bar * Bars; public const float BarTime = 4f / 3f;
        public const int Kick = 0, Broken = 1, Bass = 2, Metal = 3, Acid = 4, Mental = 5, Voices = 6, Heart = 7, Count = 8;

        public static float[] Make(int layer)
        {
            var d = new float[Length]; var dice = new Random(23 + layer * 101); switch (layer) { case Kick: Kicks(d, false); break; case Broken: Kicks(d, true); break; case Bass: Basses(d); break; case Metal: Metals(d, dice); break; case Acid: Acids(d, dice); break; case Mental: Mentals(d); break; case Voices: Mouths(d, dice); break; default: Hearts(d); break; }
            Level(d); var top = 1e-4f; foreach (var v in d) top = MathF.Max(top, MathF.Abs(v)); for (var i = 0; i < d.Length; i++) d[i] *= .92f / top; return d;
        }

        // Takes out what lies under hearing. It goes round twice, so the end still meets the beginning.
        private static void Level(float[] d) { double was = 0, out_ = 0; for (var pass = 0; pass < 2; pass++) for (var i = 0; i < d.Length; i++) { var v = d[i]; out_ = v - was + .9966 * out_; was = v; if (pass == 1) d[i] = (float)out_; } }

        /// <summary>How loud each layer is in a bar. It follows from the number of the bar alone, so everybody on a farm hears the same party.</summary>
        public static void Levels(int bar, float[] into)
        {
            var part = bar / 8; var at = bar % 8; var h = Mix(unchecked((uint)part * 2654435761u + 97u)); var kind = part % 6 == 5 ? 5 : (int)(h % 5u); void L(float k, float b, float s, float m, float a, float n, float v) { into[Kick] = k; into[Broken] = b; into[Bass] = s; into[Metal] = m; into[Acid] = a; into[Mental] = n; into[Voices] = v; into[Heart] = .25f; }
            switch (kind)
            {
                case 0: L(1f, 0f, .75f, .55f, .7f, 0f, .25f); break;            // it runs
                case 1: L(1f, 0f, .8f, .7f, .25f, .55f, 0f); break;             // it climbs
                case 2: L(0f, 1f, .4f, .8f, .8f, .3f, .5f); break;              // it stumbles
                case 3: L(1f, .35f, .85f, .8f, .85f, .6f, .35f); break;         // everything at once
                case 4: L(.9f, 0f, .3f, .3f, 0f, .75f, .7f); break;             // mouths
                default: L(0f, 0f, 0f, .15f, 0f, .8f, .8f); into[Heart] = 1f; if (at >= 6) { into[Broken] = .8f; into[Metal] = .8f; } break; // the floor falls away, and only what is under it goes on
            }
            if (at == 7 && kind != 5) { into[Kick] *= .0f; into[Broken] = MathF.Max(into[Broken], .9f); }
        }
        /// <summary>What somebody at the desk makes of it.</summary>
        public static void Mixed(string mix, float[] into)
        {
            switch (mix)
            {
                case GorgeGame.Hush: for (var i = 0; i < Count; i++) into[i] = 0f; into[Heart] = 1f; break; case GorgeGame.More: for (var i = 0; i < Count; i++) into[i] *= .5f; into[Kick] = into[Bass] = 1f; break;
                case GorgeGame.Drums: into[Bass] = into[Acid] = into[Mental] = into[Voices] = 0f; into[Kick] = into[Broken] = into[Metal] = 1f; break; case GorgeGame.Acid: into[Mental] = into[Voices] = 0f; into[Kick] = .9f; into[Acid] = 1f; break;
            }
        }
        private static uint Mix(uint h) { h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; return h ^ h >> 16; }

        // ---- the parts ----

        private static float Bite(float v, float hard) => MathF.Tanh(v * hard);
        private static void Put(float[] d, int at, int long_, Func<float, float> what) { for (var i = 0; i < long_; i++) d[(at + i) % d.Length] += what(i / (float)Rate); }

        // A click, a fall from high to low that is bitten twice, and a tail with a note of its own.
        private static void Thump(float[] d, int at, float note, float long_, float loud, float hard)
        {
            float turn = 0f, low = 0f; var n = (int)(long_ * Rate); for (var i = 0; i < n; i++)
            {
                var t = i / (float)Rate; var f = note + 190f * MathF.Exp(-t * 34f) + 1900f * MathF.Exp(-t * 210f); turn += f / Rate; if (turn > 1f) turn -= 1f; var s = MathF.Sin(turn * 6.28318f); s = Bite(s * (1f + 2.5f * MathF.Exp(-t * 14f)), hard); s = Bite(s + .32f * MathF.Sin(turn * 12.56637f + 1.1f) * hard * .3f, 1.7f);
                low += (s - low) * (.10f + .75f * MathF.Exp(-t * 19f)); var end = MathF.Min(1f, (n - i) / 260f); d[(at + i) % d.Length] += (low * .8f + s * .26f) * MathF.Exp(-t * 2.2f) * end * loud;
            }
        }
        private static readonly float[] Notes = { 49f, 49f, 51.9f, 46.2f };
        private static void Kicks(float[] d, bool broken)
        {
            for (var bar = 0; bar < Bars; bar++)
            {
                var note = Notes[bar / 4]; if (broken)
                {
                    // Sixteenths, a different limp in every bar.
                    var steps = (bar % 4) switch { 0 => "x..x..x.x..x.xx.", 1 => "x.x..x.xx..x.x.x", 2 => "x..xx..x.xx.x.x.", _ => "x.x.xxx.xxxxxxxx" }; for (var i = 0; i < 16; i++) if (steps[i] == 'x') Thump(d, bar * Bar + i * Beat / 4, note * (i > 11 && bar % 4 == 3 ? 1f + (i - 11) * .09f : 1f), .16f, .9f, 6f); continue;
                }
                for (var b = 0; b < 4; b++)
                {
                    var at = (bar * 4 + b) * Beat; if (bar % 8 == 7 && b == 3) { for (var k = 0; k < 3; k++) Thump(d, at + k * Beat / 3, note * (1f + .14f * k), .10f, .85f, 7f); continue; } // three where one was
                    Thump(d, at, note, .315f, 1f, 5.2f); if (bar % 2 == 1 && b == 3) Thump(d, at + Beat * 3 / 4, note * 1.06f, .075f, .6f, 6f);
                }
            }
        }

        // It pushes in the holes the kick leaves.
        private static void Basses(float[] d)
        {
            for (var bar = 0; bar < Bars; bar++) for (var i = 0; i < 16; i++)
            {
                if (i % 4 == 0) continue; var note = Notes[bar / 4] * (i % 4 == 2 ? 2f : 1f) * (bar % 4 == 3 && i > 10 ? 1.4983f : 1f); var loud = i % 4 == 2 ? 1f : .55f; float turn = 0f, a = 0f, b = 0f; Put(d, bar * Bar + i * Beat / 4, Beat / 4 - 90, t =>
                {
                    turn += note / Rate; if (turn > 1f) turn -= 1f; var s = turn * 2f - 1f + (turn < .5f ? .5f : -.5f); var cut = .03f + .22f * MathF.Exp(-t * 32f); a += (s - a) * cut; b += (a - b) * cut; return Bite(b, 3.2f) * loud * MathF.Min(1f, t * 900f) * MathF.Min(1f, (.0813f - t) * 300f);
                });
            }
        }

        // Hats, a clap like a dropped plank, and pipes that count to five while everybody else counts to four.
        private static void Metals(float[] d, Random dice)
        {
            float White() => (float)dice.NextDouble() * 2f - 1f; void Hiss(int at, float fall, float loud) { float was = 0f, was2 = 0f; Put(d, at, (int)(fall * 6f * Rate), t => { var w = White(); var high = w - was; was = w; var out_ = high - was2; was2 = high; return out_ * .5f * MathF.Exp(-t / fall) * loud; }); }
            void Pipe(int at, float f, float loud) => Put(d, at, Rate / 5, t => (MathF.Sin(t * f * 6.28f) + .7f * MathF.Sin(t * f * 2.756f * 6.28f) + .5f * MathF.Sin(t * f * 5.404f * 6.28f)) * MathF.Exp(-t * 26f) * loud);
            for (var i = 0; i < Bars * 16; i++)
            {
                var at = i * Beat / 4; Hiss(at, i % 4 == 2 ? .055f : .012f, i % 4 == 2 ? .75f : .28f + .2f * (float)dice.NextDouble()); if (i % 5 == 3) Pipe(at, 310f * MathF.Pow(1.0594631f, (i / 5 * 7) % 12), .30f); if (i % 8 == 4) { Hiss(at, .03f, .5f); Hiss(at + 380, .05f, .55f); }
                if (i % 64 > 55) { Hiss(at, .02f, .6f); Hiss(at + Beat / 8, .02f, .6f); }
            }
        }

        // One saw through a filter that sings, sixteen steps that change a little every four bars.
        private static void Acids(float[] d, Random dice)
        {
            var steps = new int[16]; var loud = new bool[16]; var slide = new bool[16]; int[] scale = { 0, 0, 1, 3, 0, 6, 7, 10, 12, 13 }; for (var i = 0; i < 16; i++) { steps[i] = scale[dice.Next(scale.Length)]; loud[i] = dice.Next(3) == 0; slide[i] = dice.Next(4) == 0; }
            float turn = 0f, f = 98f, a = 0f, b = 0f, env = 0f; const int all = Bars * 16; for (var pass = 0; pass < 2; pass++) for (var n = 0; n < all; n++) // the second pass starts with the filter as the first one left it, so the loop closes
            {
                var i = n % 16; var turned = n / 64; var step = steps[(i + turned * 3) % 16] + (turned == 2 ? 12 : 0); var to = 98f * MathF.Pow(2f, step / 12f); var hit = loud[(i + turned) % 16]; if (!slide[i]) { f = to; env = hit ? 1f : .6f; }
                var open = .5f + .5f * MathF.Sin(n / (float)all * 6.28318f * 3f - 1.5f); for (var k = 0; k < Beat / 4; k++)
                {
                    f += (to - f) * .0016f; turn += f / Rate; if (turn > 1f) turn -= 1f; env *= .99975f; var cut = 160f + (500f + 3300f * open) * env * env; var q = .12f + .10f * (1f - open); var g = 2f * MathF.Sin(MathF.PI * MathF.Min(.18f, cut / Rate)); var s = turn * 2f - 1f; var high = s - b - q * a; a += g * high; b += g * a; if (pass == 1) d[n * (Beat / 4) + k] = Bite(b * (hit ? 1.5f : 1f), 1.9f) * MathF.Min(1f, k / 60f) * (slide[(i + 1) % 16] ? 1f : MathF.Min(1f, (Beat / 4 - k) / 500f));
                }
            }
        }

        // A note that rises for ever and never arrives, two sirens that disagree, and a saw blade that turns faster and slower.
        private static void Mentals(float[] d)
        {
            const int voices = 7; var turn = new double[voices]; double Pitch(int v, double k) => 55.0 * Math.Pow(2.0, v + k) / Rate; for (var v = 1; v < voices; v++) { var gone = turn[v - 1]; for (var i = 0; i < d.Length; i++) gone += Pitch(v - 1, i / (double)d.Length); turn[v] = gone % 1.0; } /* each voice ends as the next one began */ double one = 0, two = 0, blade = 0; for (var i = 0; i < d.Length; i++)
            {
                var k = i / (double)d.Length; var s = 0.0; for (var v = 0; v < voices; v++) { var up = (v + k) / voices; turn[v] += Pitch(v, k); s += Math.Sin(turn[v] * 6.283185307) * Math.Pow(Math.Sin(up * Math.PI), 2.0) * .5; }
                var wave = Math.Sin(k * 6.283185307 * 24.0); one += (620.0 + 190.0 * wave) / Rate; two += (657.0 - 170.0 * wave) / Rate; blade += (31.0 + 22.0 * Math.Sin(k * 6.283185307 * 4.0)) / Rate; var gate = Math.Pow(.5 + .5 * Math.Sin(blade * 6.283185307), 3.0); var swell = .5 - .5 * Math.Cos(k * 6.283185307 * 4.0); var edge = Math.Min(1.0, Math.Min(i, d.Length - i) / 400.0);
                d[i] = (float)(s * (.65 + .35 * gate) + Math.Tanh((Math.Sin(one * 6.283185307 + 2.2 * Math.Sin(two * 6.283185307)) + Math.Sin(two * 6.283185307)) * 1.4) * gate * swell * .42 * edge);
            }
        }

        // Mouths without words: a buzzing throat through three moving holes, cut in pieces and thrown back, some of them backwards.
        private static void Mouths(float[] d, Random dice)
        {
            (float, float, float)[] shapes = { (730f, 1090f, 2440f), (270f, 2290f, 3010f), (300f, 870f, 2240f), (530f, 1840f, 2480f), (640f, 1190f, 2390f) }; for (var bar = 0; bar < Bars; bar++)
            {
                var from = shapes[dice.Next(5)]; var to = shapes[dice.Next(5)]; var pitch = 78f + 14f * dice.Next(5); var cut = new[] { 0, 3, 6, 8, 11, 14 }; var word = new float[Beat]; var y = new float[6]; float turn = 0f; for (var i = 0; i < word.Length; i++)
                {
                    var k = i / (float)word.Length; turn += pitch * (1f + .25f * MathF.Sin(k * 7f)) / Rate; if (turn > 1f) turn -= 1f; var s = (turn < .18f ? 1f : -.2f) + ((float)dice.NextDouble() - .5f) * .3f; var sum = 0f; for (var h = 0; h < 3; h++) { var fh = h == 0 ? from.Item1 + (to.Item1 - from.Item1) * k : h == 1 ? from.Item2 + (to.Item2 - from.Item2) * k : from.Item3; var g = 2f * MathF.Sin(MathF.PI * fh / Rate); var high = s - y[h * 2 + 1] - .09f * y[h * 2]; y[h * 2] += g * high; y[h * 2 + 1] += g * y[h * 2]; sum += y[h * 2] * (h == 0 ? 1f : .6f); }
                    word[i] = Bite(sum, .9f);
                }
                foreach (var c in cut)
                {
                    if (dice.Next(3) == 0) continue; var back = dice.Next(3) == 0; var skip = dice.Next(word.Length / 2); var many = dice.Next(4) == 0 ? 3 : 1; for (var r = 0; r < many; r++) { var n = Beat / 4 * (many == 3 ? 1 : 2) / (many == 3 ? 3 : 1); var at = bar * Bar + c * Beat / 4 + r * n; for (var i = 0; i < n; i++) { var q = back ? skip + n - 1 - i : skip + i; d[(at + i) % d.Length] += word[q % word.Length] * MathF.Min(1f, MathF.Min(i, n - i) / 120f); } }
                }
            }
        }

        // What is under all of it, at half the speed. It was there before the speakers.
        private static void Hearts(float[] d)
        {
            for (var b = 0; b < Bars * 2; b++) { var at = b * Beat * 2; foreach (var (late, f, loud) in new[] { (0, 41f, 1f), (Beat * 2 / 3, 47f, .62f) }) { float turn = 0f; Put(d, at + late, Rate / 3, t => { turn += (f + 34f * MathF.Exp(-t * 26f)) / Rate; return Bite(MathF.Sin(turn * 6.28318f), 1.6f) * MathF.Exp(-t * 9.5f) * MathF.Min(1f, t * 260f) * loud; }); } }
        }
    }
}
