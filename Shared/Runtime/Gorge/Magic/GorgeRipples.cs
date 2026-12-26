using System;

namespace StorybookFarm.Gorge
{
    /// <summary>What fell. Each kind of matter keeps doing what it did, so each answers in its own way.</summary>
    public enum GorgeMatter : byte { Light, Breath, Colour, Sound, Rhythm, Name, Face }

    /// <summary>
    /// Something that happened and spreads: a ball that grows from a point. Whatever it reaches answers when it gets there,
    /// so what is far answers later. A ball and not a map from above, because the decks of the gorge lie over each other.
    /// </summary>
    public struct GorgeRipple
    {
        public const float Rise = .12f; // seconds from nothing to full as the front passes

        public P3 At; public float Born, Speed, Strength, Reach; public GorgeMatter Matter; public bool Own; // Own: a player caused it

        /// <summary>How long the afterglow lasts where the front has been.</summary>
        public static float Tail(GorgeMatter m) => m == GorgeMatter.Sound ? 1.4f : m == GorgeMatter.Rhythm ? .35f : m == GorgeMatter.Breath ? 2.2f : m == GorgeMatter.Colour ? 3f : m == GorgeMatter.Name ? 2.6f : m == GorgeMatter.Face ? 1.8f : .9f;

        public float Ends => Born + Reach / Speed + Rise + Tail(Matter);

        /// <summary>How strongly the point feels it now, 0 before the front and after the afterglow.</summary>
        public float Felt(P3 point, float now)
        {
            var far = (point - At).Length; if (far >= Reach) return 0f;
            var since = now - Born - far / Speed; if (since <= 0f) return 0f;
            var rise = GorgeWind.Saturate(since / Rise); var fade = GorgeWind.Saturate(1f - (since - Rise) / Tail(Matter));
            var near = 1f - far / Reach * (far / Reach);
            return Strength * near * rise * fade * fade;
        }
    }

    /// <summary>The pulses that are on their way. Few on purpose: many at once are noise, and a phone has room for sixteen.</summary>
    public sealed class GorgeRipples
    {
        public const int Full = 48, Phone = 16;
        private readonly GorgeRipple[] _all; private float _now;
        public int Count { get; private set; }
        public GorgeRipples(int room = Full) => _all = new GorgeRipple[room];
        public GorgeRipple this[int i] => _all[i];

        /// <summary>Drops what has died. A clock that went back means a new day or another farm: then everything goes.</summary>
        public void Step(float now)
        {
            if (now < _now - 1f) Count = 0;
            _now = now;
            var kept = 0; for (var i = 0; i < Count; i++) if (_all[i].Ends > now) _all[kept++] = _all[i];
            Count = kept;
        }

        /// <summary>False when there is no room and everything on its way matters more.</summary>
        public bool Add(in GorgeRipple pulse)
        {
            if (pulse.Speed <= 0f || pulse.Reach <= 0f || pulse.Ends <= _now) return false;
            if (Count < _all.Length) { _all[Count++] = pulse; return true; }
            var least = 0; for (var i = 1; i < Count; i++) if (Worth(_all[i]) < Worth(_all[least])) least = i;
            if (Worth(pulse) <= Worth(_all[least])) return false;
            _all[least] = pulse; return true;
        }

        // What a player did outranks the world, then what is strong and has most of its life ahead.
        private float Worth(in GorgeRipple p) => (p.Own ? 10f : 0f) + p.Strength * GorgeWind.Saturate((p.Ends - _now) / MathF.Max(p.Ends - p.Born, .001f));

        /// <summary>Everything felt at a point, and the matter that is felt most.</summary>
        public float Felt(P3 point, out GorgeMatter most)
        {
            var sum = 0f; var top = 0f; most = GorgeMatter.Light;
            for (var i = 0; i < Count; i++) { var f = _all[i].Felt(point, _now); sum += f; if (f > top) { top = f; most = _all[i].Matter; } }
            return MathF.Min(sum, 1f);
        }
    }
}
