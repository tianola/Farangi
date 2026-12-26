using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>One thread: it starts at a lost thing and leans the way that thing is pulled.</summary>
    public struct GorgeThread
    {
        public P3 From, To;
        /// <summary>How faintly the lamp catches it, 0 when the player is too far to see it.</summary>
        public float Seen;
        /// <summary>The echo in it, 0 to 1. Lit through walls while it lasts.</summary>
        public float Echo;
    }

    /// <summary>
    /// The threads of lost things and the answer of the echo. Read from the state of the game on every screen,
    /// so it changes no rule, saves nothing and is the same for whoever shares the farm.
    /// </summary>
    public sealed class GorgeThreads
    {
        public const int Room = 16;
        public const float SeenFrom = 11f, Long = 2.4f, Above = .35f;
        /// <summary>The five beats of an answer, in seconds from the moment the echo arrives.</summary>
        public const float Omen = .35f, Rise = .12f, Peak = .5f, Fade = 2.6f, Trace = 6f, TraceStrength = .12f;

        private struct Answer { public P3 At; public float Arrives; }
        private readonly List<Answer> _answers = new List<Answer>();

        /// <summary>A lost thing at <paramref name="at"/> will answer when the clock reaches <paramref name="arrives"/>.</summary>
        public void Answered(P3 at, float arrives)
        {
            _answers.RemoveAll(a => (a.At - at).Length < .1f);
            if (_answers.Count == 4) _answers.RemoveAt(0);
            _answers.Add(new Answer { At = at, Arrives = arrives });
        }

        public void Clear() => _answers.Clear();

        /// <summary>A faint intake of breath, a fast rise, a hold, a long fall and a trace that stays a while.</summary>
        public static float Envelope(float since)
        {
            if (since <= -Omen) return 0f;
            if (since < 0f) return TraceStrength * (1f + since / Omen);
            if (since < Rise) return TraceStrength + (1f - TraceStrength) * (since / Rise);
            if (since < Peak) return 1f;
            var fall = (since - Peak) / Fade;
            if (fall < 1f) return TraceStrength + (1f - TraceStrength) * (1f - fall) * (1f - fall);
            return TraceStrength * GorgeWind.Saturate(1f - (since - Peak - Fade) / Trace);
        }

        private float EchoAt(P3 at, float now)
        {
            var best = 0f;
            foreach (var a in _answers) if ((a.At - at).Length < .1f) best = MathF.Max(best, Envelope(now - a.Arrives));
            return best;
        }

        public void Collect(GorgeGame game, P3 eye, float now, List<GorgeThread> into)
        {
            into.Clear();
            _answers.RemoveAll(a => now - a.Arrives > Peak + Fade + Trace || now < a.Arrives - 30f);
            var place = game.Place; var state = game.State;

            void Try(P3 at, P3 toward)
            {
                var echo = EchoAt(at, now);
                var seen = GorgeWind.Saturate((SeenFrom - (at - eye).Length) / (SeenFrom * .5f));
                if (seen <= 0f && echo <= 0f) return;
                var from = at + new P3(0f, Above, 0f);
                var way = toward - from; var far = way.Length;
                var lean = far < .01f ? new P3(0f, 1f, 0f) : new P3(way.x / far, way.y / far, way.z / far);
                // Mostly upward: everything here fell, and what pulls it back pulls from above.
                var up = new P3(lean.x, lean.y + 1f, lean.z); var size = MathF.Max(up.Length, .01f);
                var end = from + new P3(up.x / size * Long, up.y / size * Long, up.z / size * Long);
                Keep(into, new GorgeThread { From = from, To = end, Seen = seen, Echo = echo });
            }

            P3 Overhead(P3 at) => at + new P3(0f, 20f, 0f);

            foreach (var f in state.finds) if (place.Spot(f.spot) is { } s) Try(s.At, Overhead(s.At));
            foreach (var level in place.Levels) if (level.Story is { } tale)
                foreach (var hide in tale.Hides) if (!state.Has("found.", hide.Id) && place.Spot(hide.Spot) is { } s) Try(s.At, Overhead(s.At));
            foreach (var s in place.Spots)
                if (s.Kind == "name" && game.Hangs(s.Data)) Try(s.At, place.Spot("n." + s.Data) is { } owner ? owner.At : Overhead(s.At));

            // An echo from somewhere with nothing lost in it: a voice that answered first. It gets a thread as well, and it lies.
            foreach (var a in _answers)
            {
                var known = false;
                foreach (var t in into) if ((t.From - (a.At + new P3(0f, Above, 0f))).Length < .1f) { known = true; break; }
                if (!known && EchoAt(a.At, now) > 0f && state.voices.Exists(v => place.Spot(v.id) is { } s && (s.At - a.At).Length < .1f)) Try(a.At, Overhead(a.At));
            }
        }

        // What answers matters more than what is only near.
        private static void Keep(List<GorgeThread> list, GorgeThread thread)
        {
            if (list.Count < Room) { list.Add(thread); return; }
            var least = 0; for (var i = 1; i < list.Count; i++) if (list[i].Seen + list[i].Echo * 2f < list[least].Seen + list[least].Echo * 2f) least = i;
            if (thread.Seen + thread.Echo * 2f > list[least].Seen + list[least].Echo * 2f) list[least] = thread;
        }
    }
}
