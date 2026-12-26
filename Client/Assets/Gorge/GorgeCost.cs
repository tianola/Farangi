using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>What the slowest frames were busy with. It measures only while an automatic player runs.</summary>
    public static class GorgeCost
    {
        public static bool On; private static readonly Dictionary<string, double> Now = new Dictionary<string, double>(); private static readonly List<(float ms, string what)> Worst = new List<(float, string)>(); private static int _swept; private static bool _own; private static readonly FrameTiming[] Took = new FrameTiming[8]; private static readonly List<(double ms, string what)> Parts = new List<(double, string)>(); private static ulong _last;
        public static long Begin() => On ? Stopwatch.GetTimestamp() : 0L;
        public static void End(string what, long began) { if (!On || began == 0L) return; Now.TryGetValue(what, out var had); Now[what] = had + (Stopwatch.GetTimestamp() - began) * 1000.0 / Stopwatch.Frequency; }
        /// <summary>The checker did something slow itself, so this frame says nothing about the game.</summary>
        public static void Own() => _own = true;

        // Unity's own clocks, a few frames late. Zero unless the program was built with GORGE_TIMINGS=1 in the environment.
        private static void Clocks()
        {
            FrameTimingManager.CaptureFrameTimings(); var n = FrameTimingManager.GetLatestTimings((uint)Took.Length, Took); for (var i = (int)n - 1; i >= 0; i--) { var t = Took[i]; if (t.frameStartTimestamp <= _last) continue; _last = t.frameStartTimestamp; if (t.cpuFrameTime > 24.0 && Parts.Count < 400) Parts.Add((t.cpuFrameTime, $"at {Time.unscaledTime:0.0} s: main {t.cpuMainThreadFrameTime:0.0}, waits {t.cpuMainThreadPresentWaitTime:0.0}, render {t.cpuRenderThreadFrameTime:0.0}, gpu {t.gpuFrameTime:0.0}")); }
        }
        public static IEnumerable<string> Clocked(int n) => Parts.OrderByDescending(w => w.ms).Take(n).Select(w => $"clock {w.ms:0} ms {w.what}");

        /// <summary>Closes a frame. False when it should not be counted.</summary>
        public static bool Frame(float ms, string where)
        {
            Clocks(); var swept = System.GC.CollectionCount(0); var own = _own; _own = false; if (!own && ms > 24f) { Worst.Add((ms, $"at {Time.unscaledTime:0.0} s " + where + (swept != _swept ? " GC" : "") + " " + string.Join(" ", Now.Where(n => n.Value > .4).OrderByDescending(n => n.Value).Select(n => $"{n.Key}:{n.Value:0.0}")))); if (Worst.Count > 400) { Worst.Sort((a, b) => b.ms.CompareTo(a.ms)); Worst.RemoveRange(200, Worst.Count - 200); } } _swept = swept; Now.Clear(); return !own;
        }
        public static IEnumerable<string> Slowest(int n) => Worst.OrderByDescending(w => w.ms).Take(n).Select(w => $"{w.ms:0} ms {w.what}");
    }
}
