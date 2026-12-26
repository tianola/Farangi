using System;
using System.Runtime.CompilerServices;
#if BURST
using Unity.Burst;
#endif

namespace Farangi.Bench
{
#if !BURST
    [AttributeUsage(AttributeTargets.All)] internal sealed class BurstCompileAttribute : Attribute { }
#endif
    /// <summary>Two layers of music.rs line by line, without arrays or lambdas, so that Burst takes them too: the
    /// heaviest one (mental) and the bass. The same sums on every side leave only the compiler to compare.</summary>
    [BurstCompile]
    public static unsafe class Same
    {
        private const double Whole = 6755399441055744.0; private const float R = 44100f;
        private struct Fall { public double Now, Keep; public static Fall New(double speed) => new Fall { Now = 1, Keep = Exp(-speed / 44100.0) }; [MethodImpl(MethodImplOptions.AggressiveInlining)] public float Next() { var v = Now; Now *= Keep; return (float)v; } }
        private struct Tone
        {
            public double S, C, X, Y; public static Tone New(double from, double step) => new Tone { S = Sin(from), C = Sin(from + Math.PI * .5), X = Sin(step), Y = Sin(step + Math.PI * .5) };
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public double Next() { var v = S; S = v * Y + C * X; C = C * Y - v * X; return v; }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] private static double Nearest(double x) => x + Whole - Whole;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double Sin(double x)
        {
            var half = Nearest(x * (1.0 / Math.PI)); var r = x - half * Math.PI; var odd = Math.Abs(half * .5 - Nearest(half * .5)) * 4.0; var q = r * r;
            var t = -1.0 / 1307674368000.0; t = t * q + 1.0 / 6227020800.0; t = t * q - 1.0 / 39916800.0; t = t * q + 1.0 / 362880.0; t = t * q - 1.0 / 5040.0; t = t * q + 1.0 / 120.0; t = t * q - 1.0 / 6.0; return (r + r * q * t) * (1.0 - odd);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double Exp(double x)
        {
            x = x < -700.0 ? -700.0 : x > 700.0 ? 700.0 : x; var n = Nearest(x * 1.4426950408889634); var r = x - n * .6931471805599453; var s = 1.0 / 3628800.0;
            s = s * r + 1.0 / 362880.0; s = s * r + 1.0 / 40320.0; s = s * r + 1.0 / 5040.0; s = s * r + 1.0 / 720.0; s = s * r + 1.0 / 120.0; s = s * r + 1.0 / 24.0; s = s * r + 1.0 / 6.0; s = s * r + .5; s = s * r + 1.0; s = s * r + 1.0; var bits = ((long)n + 1023) << 52; return s * *(double*)&bits;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] private static double Tanh(double x) => 1.0 - 2.0 / (Exp(2.0 * x) + 1.0);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] private static float Bite(float v, float hard) => (float)Tanh(v * hard);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] private static double Pitch(double k) => 55.0 * Exp(k * .6931471805599453) / 44100.0;

        [BurstCompile]
        public static void Mental(float* d, int n)
        {
            const int Voices = 7; double len = n, whole = 0; for (var i = 0; i < n; i++) whole += Pitch(i / len);
            var turn = stackalloc double[Voices]; var waves = stackalloc double[Voices]; var arches = stackalloc Tone[Voices];
            turn[0] = 0; for (var v = 1; v < Voices; v++) turn[v] = (turn[v - 1] + whole * (1u << (v - 1))) % 1.0;
            for (var v = 0; v < Voices; v++) arches[v] = Tone.New((double)v / Voices * Math.PI, Math.PI / Voices / len);
            const double Tau = Math.PI * 2; var wave = Tone.New(0, 24.0 * Tau / len); var breath = Tone.New(0, 4.0 * Tau / len); var swell = Tone.New(Math.PI * .5, 4.0 * Tau / len); double one = 0, two = 0, blade = 0;
            for (var i = 0; i < n; i++)
            {
                var b = Pitch(i / len); for (var v = 0; v < Voices; v++) { turn[v] += b * (1u << v); waves[v] = Sin(turn[v] * Tau); }
                double s = 0; for (var v = 0; v < Voices; v++) { var a = arches[v].Next(); s += waves[v] * a * a * .5; }
                var w = wave.Next(); one += (620.0 + 190.0 * w) / 44100.0; two += (657.0 - 170.0 * w) / 44100.0; blade += (31.0 + 22.0 * breath.Next()) / 44100.0;
                var gate = .5 + .5 * Sin(blade * Tau); gate = gate * gate * gate; var sw = .5 - .5 * swell.Next(); var edge = (i < n - i ? i : n - i) / 400.0; if (edge > 1) edge = 1;
                var other = Sin(two * Tau); var sirens = Tanh((Sin(one * Tau + 2.2 * other) + other) * 1.4); d[i] = (float)(s * (.65 + .35 * gate) + sirens * gate * sw * .42 * edge);
            }
            Finish(d, n);
        }

        /// <summary>The bass: every sample needs the one before it, so there is nothing to do side by side.</summary>
        [BurstCompile]
        public static void Bass(float* d, int n)
        {
            const int Beat = 14700, Bar = Beat * 4, Long = Beat / 4 - 90; for (var i = 0; i < n; i++) d[i] = 0;
            for (var bar = 0; bar < 16; bar++) for (var i = 0; i < 16; i++)
            {
                if (i % 4 == 0) continue; var note = (bar / 4 < 2 ? 49f : bar / 4 == 2 ? 51.9f : 46.2f) * (i % 4 == 2 ? 2f : 1f) * (bar % 4 == 3 && i > 10 ? 1.4983f : 1f); var loud = i % 4 == 2 ? 1f : .55f;
                float turn = 0, a = 0, b = 0; var fall = Fall.New(32); var at = d + bar * Bar + i * Beat / 4;
                for (var k = 0; k < Long; k++)
                {
                    var t = k / R; turn += note / R; if (turn > 1f) turn -= 1f; var s = turn * 2f - 1f + (turn < .5f ? .5f : -.5f); var cut = .03f + .22f * fall.Next(); a += (s - a) * cut; b += (a - b) * cut;
                    var on = t * 900f; var off = (.0813f - t) * 300f; at[k] += Bite(b, 3.2f) * loud * (on < 1f ? on : 1f) * (off < 1f ? off : 1f);
                }
            }
            Finish(d, n);
        }

        // Takes out what lies under hearing and sets the loudness, as every layer does at its end.
        private static void Finish(float* d, int n)
        {
            double was = 0, last = 0; for (var i = 0; i < n; i++) { double v = d[i]; last = v - was + .9966 * last; was = v; }
            var top = 1e-4f; for (var i = 0; i < n; i++) { double v = d[i]; last = v - was + .9966 * last; was = v; var o = (float)last; d[i] = o; if (o < 0) o = -o; if (o > top) top = o; }
            var by = .92f / top; for (var i = 0; i < n; i++) d[i] *= by;
        }
    }
}
