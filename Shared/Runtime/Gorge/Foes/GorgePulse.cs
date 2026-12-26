using System;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// What beats in a place. It follows from the clock alone, so a host and a guest never disagree about a blow.
    /// A level that changes its pulse changes it in one step: a period that slides would throw every later beat about.
    /// </summary>
    public readonly struct GorgePulse
    {
        public const float Quick = GorgeGame.PartyBeat, Slow = 4f, Tight = .11f, Broad = .30f, Tuning = .06f, Easing = 1.8f, Most = .32f;
        /// <summary>Seconds between two beats; seconds by which the first one is late; how far a beat may stray, as a part of Every; which one in a row is strong, 0 for none.</summary>
        public readonly float Every, Late, Stray; public readonly int Accent;

        public GorgePulse(float every, float late = 0f, float stray = 0f, int accent = 0)
        {
            if (!(every > 0f)) throw new ArgumentOutOfRangeException(nameof(every)); if (stray < 0f || stray > .4f) throw new ArgumentOutOfRangeException(nameof(stray));
            Every = every; Late = late; Stray = stray; Accent = accent;
        }

        /// <summary>The slower the pulse, the more room there is around a beat.</summary>
        public float Window(bool tuned) => Math.Clamp(Tight + (Every - Quick) / (Slow - Quick) * (Broad - Tight), Tight, Broad) + (tuned ? Tuning : 0f);
        /// <summary>For whoever asked for more time. A part of every beat stays wrong, or there would be no rhythm left to hear.</summary>
        public float Eased(bool tuned) { var w = Window(tuned); return MathF.Max(w, MathF.Min(w * Easing, Every * Most)); }

        /// <summary>How often a foe makes up its mind. Nobody waits four seconds with an arm in the air, so a slow pulse counts its halves too.</summary>
        public float Turn => Every > 2f ? Every / 2f : Every;

        /// <summary>The moment of a beat, counted from the first morning.</summary>
        public double At(long beat) => (beat + (Stray > 0f ? Stray * Wander(beat) : 0f)) * (double)Every + Late;

        /// <summary>The beat that is closest to a moment.</summary>
        public long Nearest(double at)
        {
            var n = (long)Math.Round((at - Late) / Every); if (Stray <= 0f) return n;
            var best = n; for (var i = n - 1; i <= n + 1; i++) if (Math.Abs(at - At(i)) < Math.Abs(at - At(best))) best = i; return best;
        }

        /// <summary>Seconds from the closest beat, below zero before it.</summary>
        public float Off(double at) => (float)(at - At(Nearest(at)));

        /// <summary>The first beat after a moment.</summary>
        public double Next(double at) { var n = Nearest(at); return At(n) > at ? At(n) : At(n + 1); }

        /// <summary>0 on a beat, growing to 1 at the next one.</summary>
        public float Part(double at) { var next = Next(at); var n = Nearest(next); var last = At(n - 1); return Math.Clamp((float)((at - last) / (next - last)), 0f, 1f); }

        public bool Strong(double at) { if (Accent <= 0) return false; var n = Nearest(at) % Accent; return n == 0; }

        /// <summary>Whether a beat fell in this stretch of time. Many counts only every second one, every fourth one.</summary>
        public bool Fell(double from, double to, int many = 1)
        {
            if (Stray <= 0f) { var every = Every * many; return Math.Floor((from - Late) / every) != Math.Floor((to - Late) / every); }
            var n = Nearest(to); var at = At(n); return at > from && at <= to && n % many == 0;
        }

        /// <summary>The same for the turns of a foe.</summary>
        public bool Turned(double from, double to, int many = 1) => Turn < Every ? new GorgePulse(Turn, Late).Fell(from, to, many) : Fell(from, to, many);

        // The same beat strays the same way on every machine.
        private static float Wander(long beat) { unchecked { var h = (uint)beat * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (h & 0xffff) / 32767.5f - 1f; } }
    }
}
