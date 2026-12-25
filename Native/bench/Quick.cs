using System;
using System.Runtime.CompilerServices;

namespace Farangi.Bench
{
    /// <summary>maths.rs in C#.</summary>
    internal static class Quick
    {
        private const double Whole = 6755399441055744.0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] private static double Nearest(double x) => x + Whole - Whole;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double Sin(double x)
        {
            var half = Nearest(x * (1.0 / Math.PI)); var r = x - half * Math.PI; var odd = Math.Abs(half * .5 - Nearest(half * .5)) * 4.0; var q = r * r;
            var tail = -1.0 / 1307674368000.0; tail = tail * q + 1.0 / 6227020800.0; tail = tail * q - 1.0 / 39916800.0; tail = tail * q + 1.0 / 362880.0; tail = tail * q - 1.0 / 5040.0; tail = tail * q + 1.0 / 120.0; tail = tail * q - 1.0 / 6.0; return (r + r * q * tail) * (1.0 - odd);
        }
        public static double Cos(double x) => Sin(x + Math.PI * .5);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double Exp(double x)
        {
            x = x < -700.0 ? -700.0 : x > 700.0 ? 700.0 : x; var n = Nearest(x * 1.4426950408889634); var r = x - n * .6931471805599453; var s = 1.0 / 3628800.0;
            s = s * r + 1.0 / 362880.0; s = s * r + 1.0 / 40320.0; s = s * r + 1.0 / 5040.0; s = s * r + 1.0 / 720.0; s = s * r + 1.0 / 120.0; s = s * r + 1.0 / 24.0; s = s * r + 1.0 / 6.0; s = s * r + .5; s = s * r + 1.0; s = s * r + 1.0; return s * BitConverter.Int64BitsToDouble(((long)n + 1023) << 52);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double Tanh(double x) => 1.0 - 2.0 / (Exp(2.0 * x) + 1.0);
    }
}
