using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>One foot that touched the ground, as it is remembered.</summary>
    public readonly struct GorgeTread
    {
        public readonly P3 At;
        public readonly float Clock, Force;
        public readonly GorgeFootSide Side;
        public readonly GorgeFootKind Kind;

        public GorgeTread(P3 at, float clock, float force, GorgeFootSide side, GorgeFootKind kind) { At = at; Clock = clock; Force = force; Side = side; Kind = kind; }
    }

    /// <summary>The last twenty minutes of somebody's steps, oldest first.</summary>
    public sealed class GorgeTrace
    {
        public const int Most = 4096;
        private readonly GorgeTread[] _all = new GorgeTread[Most];
        private int _first;

        public int Count { get; private set; }
        public GorgeTread this[int i] => _all[(_first + i) % Most];

        public void Add(in GorgeTread tread)
        {
            _all[(_first + Count) % Most] = tread;
            if (Count < Most) Count++; else _first = (_first + 1) % Most;
        }
    }

    // What the feet of the players do, as the host counts it. Foes and levels hear this; the sound a player hears comes from the feet on their own screen.
    public sealed partial class GorgeGame
    {
        /// <summary>Below this nobody hears a step. A walk stays under it, a run does not.</summary>
        public const float SoftStep = .2f;
        private const float StepCarries = .42f;

        private sealed class Tread { public GorgeGaitState Gait; public readonly GorgeTrace Trace = new GorgeTrace(); public PlayerState Who; }
        private readonly Dictionary<string, Tread> _treads = new Dictionary<string, Tread>();
        private Func<P3, P3, GorgeFootSurface> _surface;
        private Action<GorgeFootEvent> _trod;
        private Tread _treading;

        /// <summary>Told about every step the host counts.</summary>
        public event Action<GorgeFootEvent> Trod;
        public GorgeTrace TraceOf(string key) => _treads.TryGetValue(key, out var t) ? t.Trace : null;

        private void Treads(PlayerState p, P3 from, bool walked, float fell)
        {
            if (!_treads.TryGetValue(p.key, out var t)) _treads[p.key] = t = new Tread();
            t.Who = p; _treading = t; var b = p.body; var load = GorgeItems.Weight(p.basket);
            if (fell > 0f)
            {
                t.Gait = default; var force = Math.Clamp(.3f + fell * .12f, 0f, 1f);
                Count(new GorgeFootEvent(p.key, GorgeFootKind.Drop, GorgeFootSide.Right, Surface(b.At, b.At), MathF.Sqrt(b.vx * b.vx + b.vz * b.vz), force, load, force * StepCarries * 1.6f, fell));
            }
            else if (!walked || b.mode != Mode.Walk || (b.At - from).Length > 1f) t.Gait = default;
            else GorgeGait.Advance(ref t.Gait, new GorgeGaitMotion(p.key, from, b.At, Tick, load, StepCarries, b.skids), _surface ??= Surface, _trod ??= Count);
        }

        private GorgeFootSurface Surface(P3 body, P3 foot)
        {
            var deck = Ground.Under(foot.x, foot.y, foot.z, out var y);
            if (deck == null) { foot = body; deck = Ground.Under(foot.x, foot.y, foot.z, out y); }
            return deck == null ? new GorgeFootSurface(body, null) : new GorgeFootSurface(new P3(foot.x, y, foot.z), deck.Look, 0f, deck.Slope);
        }

        private void Count(GorgeFootEvent e)
        {
            Trod?.Invoke(e); if (e.Kind == GorgeFootKind.Push) return;
            var t = _treading; t.Trace.Add(new GorgeTread(e.Surface.At, State.clock, e.Force, e.Side, e.Kind));
            if (e.Loud > SoftStep) foreach (var level in Place.Levels) level.Noise(this, e.Surface.At, e.Loud, t.Who);
        }
    }
}
