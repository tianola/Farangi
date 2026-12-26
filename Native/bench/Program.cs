using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using StorybookFarm.Gorge;
using StorybookFarm.Native;

namespace Farangi.Bench
{
    /// <summary>Times the parts of the game that work hardest. Every line is the median of several runs after a warm-up.</summary>
    internal static class Program
    {
        private static void Main(string[] args)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; Console.WriteLine("runtime: " + (Type.GetType("Mono.Runtime") != null ? "Mono of Unity" : ".NET " + Environment.Version));
            bool Wanted(string part) => args.Length == 0 || args.Contains(part);
            if (Wanted("music")) Music(); if (Wanted("same")) Alike(); if (Wanted("desk")) Desk(); if (Wanted("route")) Route(); if (Wanted("step")) Step();
        }

        internal static double Median(int runs, Action what)
        {
            what(); var all = new List<double>(); for (var i = 0; i < runs; i++) { var w = Stopwatch.StartNew(); what(); all.Add(w.Elapsed.TotalMilliseconds); }
            all.Sort(); return all[all.Count / 2];
        }

        private static readonly string[] Layers = { "kick", "broken", "bass", "metal", "acid", "mental", "voices", "heart" };
        private static void Music()
        {
            Console.WriteLine("library: " + (NativeCore.Ready ? "ready" : NativeCore.Why)); Console.WriteLine("music            C# today     C# tuned         Rust   difference in power"); double a = 0, b = 0, c = 0;
            for (var l = 0; l < GorgeMusic.Count; l++)
            {
                var k = l; float[] old = null, rust = null; var x = Median(3, () => old = GorgeMusic.Make(k)); var y = Median(3, () => TunedMusic.Make(k)); var z = Median(5, () => rust = NativeMusic.Make(k)); a += x; b += y; c += z;
                double most = 0, all = 0; for (var i = 0; i < old.Length; i++) { var off = (double)old[i] - rust[i]; most += off * off; all += (double)old[i] * old[i]; } most = Math.Sqrt(most / all); Console.WriteLine($"{Layers[l],-12} {x,9:0.0} ms {y,9:0.0} ms {z,9:0.0} ms   {most:0.000000}");
            }
            Console.WriteLine($"{"all",-12} {a,9:0.0} ms {b,9:0.0} ms {c,9:0.0} ms");
        }

        // The same sums without the library: what the runtime's own compiler makes of them.
        private static unsafe void Alike()
        {
            var d = new float[GorgeMusic.Make(2).Length];
            fixed (float* at = d) { var p = at; Console.WriteLine($"same sums, C#   bass {Median(5, () => Same.Bass(p, d.Length)),7:0.0} ms   mental {Median(5, () => Same.Mental(p, d.Length)),7:0.0} ms"); }
        }

        // What the sound thread does: 1024 frames at 48,000 leave it 21,333 us. All eight faders up, the filter and the delay on.
        private static void Desk()
        {
            foreach (var native in new[] { false, true })
            {
                using var desk = new SoundDesk(48000, native); for (var l = 0; l < 8; l++) desk.Load(l, NativeMusic.Make(l)); var k = new DeskKnobs { Tone = -.4f, Delay = .0102f, Left = 20, Right = 24 }; for (var f = 0; f < 8; f++) k[f] = .8f; desk.Turn(k);
                var d = new float[2048]; var times = new List<double>(12000); for (var i = 0; i < 200; i++) desk.Render(i * 1024L, d); var swept = GC.CollectionCount(0);
                for (var i = 0; i < 12000; i++) { var w = Stopwatch.GetTimestamp(); desk.Render(i * 1024L, d); times.Add((Stopwatch.GetTimestamp() - w) * 1e6 / Stopwatch.Frequency); }
                times.Sort(); Console.WriteLine($"desk {(desk.Native ? "Rust" : "C#"),-5} median {times[6000],7:0.0} us, 99% {times[11880],7:0.0} us, worst {times[11999],7:0} us, {GC.CollectionCount(0) - swept} collections");
            }
            var loop = new float[940800]; long Now() { GC.Collect(); GC.WaitForPendingFinalizers(); using var p = Process.GetCurrentProcess(); return p.PrivateMemorySize64 / 1024 / 1024; }
            void Round() { using var desk = new SoundDesk(48000); for (var l = 0; l < 8; l++) desk.Load(l, loop); }
            for (var i = 0; i < 10; i++) Round(); var early = Now(); for (var i = 0; i < 300; i++) Round(); Console.WriteLine($"desk opened and closed 300 times with 30 MB of loops: {early} MB before, {Now()} MB after");
        }

        internal static Func<string, int> Turned(int a, int b, int c, int d) => id => id switch { "turnA" => a, "turnB" => b, "turnC" => c, "turnD" => c, "doors" => d, _ => 0 };
        private static void Route()
        {
            var bed = GorgeMap.Place.Spot("bed").At; var far = GorgeMap.Place.Spot("find4_5").At; var many = 0;
            Console.WriteLine($"route flood   {Median(9, () => many = new GorgeRoute(GorgeMap.Place, Turned(0, 0, 0, 0)).All(bed).Count),9:0.00} ms, {many} places");
            var legs = 0; Console.WriteLine($"route find    {Median(9, () => legs = new GorgeRoute(GorgeMap.Place, Turned(0, 0, 0, 0)).Find(bed, far)?.Count ?? -1),9:0.00} ms, {legs} legs");
        }

        // Whole days of an automatic player. What the player itself thinks is left out: only Step is on the clock.
        private static void Step()
        {
            foreach (var style in new[] { GorgeBot.Farmer, GorgeBot.Diver })
            {
                var g = new GorgeGame(GorgeGame.Fresh(5)); g.Join("a", "a"); var bot = new GorgeBot(g, "a") { Style = style }; long ticks = 0; var times = new List<long>(); var before = GC.GetTotalMemory(false); var swept = GC.CollectionCount(0);
                for (var day = 0; day < 2; day++) foreach (var i in bot.Day()) { g.Input("a", i); var w = Stopwatch.GetTimestamp(); g.Step(); times.Add(Stopwatch.GetTimestamp() - w); ticks++; g.Events.Clear(); }
                times.Sort(); double Us(double q) => times[(int)((times.Count - 1) * q)] * 1e6 / Stopwatch.Frequency; Console.WriteLine($"step {style,-8} median {Us(.5),7:0.0} us, 99% {Us(.99),7:0.0} us, worst {Us(1),8:0} us, {ticks} steps, {GC.CollectionCount(0) - swept} collections");
            }
        }
    }
}
