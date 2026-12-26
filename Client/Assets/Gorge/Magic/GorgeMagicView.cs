using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Feeds the shaders the wind, whoever walks through the plants and the ripples of what happened, and draws the threads of lost things.
    /// It joins the look as one more view, so it hears the same events as the levels and no other file has to call it.
    /// </summary>
    public sealed class GorgeMagicView : GorgeLevelView
    {
        private const int Touchers = 16, Zones = 8;
        private const float Person = .75f, Foe = 1.1f, Near = 30f;

        /// <summary>Boxes of calmer or wilder air. A level writes its own here.</summary>
        public static GorgeAirZone[] Air = new GorgeAirZone[0];

        private const int MotesEach = 160, MotesEachPhone = 100;
        private GorgeMagic _magic; private Material _motes; private int _each;
        private readonly Vector4[] _touch = new Vector4[Touchers], _at = new Vector4[GorgeRipples.Full], _shape = new Vector4[GorgeRipples.Full], _kind = new Vector4[GorgeRipples.Full], _low = new Vector4[Zones], _high = new Vector4[Zones], _air = new Vector4[Zones];

        private const int ThreadVertices = 14 * 6; // the parts of one thread in GorgeThreads.hlsl
        private Material _strands; private readonly List<GorgeThread> _threads = new List<GorgeThread>();
        private readonly Vector4[] _from = new Vector4[GorgeThreads.Room], _to = new Vector4[GorgeThreads.Room];

        public override void Begin(GorgeLook look, GorgeGame game)
        {
            base.Begin(look, game);
            _magic = new GorgeMagic(Application.isMobilePlatform ? GorgeRipples.Phone : GorgeRipples.Full);
            _each = Application.isMobilePlatform ? MotesEachPhone : MotesEach;
            if (_motes == null && Resources.Load<Shader>("GorgeMotes") is { } shader) _motes = new Material(shader);
            if (_strands == null && Resources.Load<Shader>("GorgeThreads") is { } thread) _strands = new Material(thread);
        }

        public override void Happened(GorgeEvent e)
        {
            if (Game != null) _magic?.Hear(e, Game.State.clock);
        }

        public override void Show(Vector3 at, float step)
        {
            if (Game == null || _magic == null) return;
            var now = Game.State.clock;
            _magic.Ripples.Step(now);
            var day = GorgeWindDay.From((uint)Game.State.day * 2654435761u, Game.State.wind);
            var strength = Look.Air != null ? Look.Air.Wind : day.Strength; // the look eases it in when the weather turns
            var zones = Mathf.Min(Air.Length, Zones);
            for (var i = 0; i < zones; i++) { var z = Air[i]; _low[i] = V(z.Low, 0f); _high[i] = V(z.High, 0f); _air[i] = new Vector4(z.Mul, z.Lift, z.Edge, 0f); }
            Shader.SetGlobalVector("_GorgeWind", new Vector4(strength, now, day.A, day.B));
            Shader.SetGlobalVector("_GorgeWind2", new Vector4(day.C, day.D, zones, 1f));
            Shader.SetGlobalVectorArray("_GorgeZoneLow", _low); Shader.SetGlobalVectorArray("_GorgeZoneHigh", _high); Shader.SetGlobalVectorArray("_GorgeZoneAir", _air);

            var touchers = 0;
            void Touch(P3 p, float wide) { if (touchers < Touchers && (new Vector3(p.x, p.y, p.z) - at).sqrMagnitude < Near * Near) _touch[touchers++] = V(p, wide); }
            // The own player is already pushed by RimAir's courier, so only the others are listed here.
            foreach (var p in Game.State.players) if (p.here && (new Vector3(p.body.At.x, p.body.At.y, p.body.At.z) - at).sqrMagnitude > .09f) Touch(p.body.At, Person);
            foreach (var f in Game.State.foes) if (f.act != "gone") Touch(f.at, Foe);
            if (Look.Crowd != null) foreach (var one in Look.Crowd.Here) Touch(new P3(one.at.x, one.at.y, one.at.z), Person); // those of the town who are out
            Shader.SetGlobalVectorArray("_GorgeTouch", _touch); Shader.SetGlobalFloat("_GorgeTouchCount", touchers);

            var ripples = _magic.Ripples.Count;
            for (var i = 0; i < ripples; i++)
            {
                var r = _magic.Ripples[i];
                _at[i] = V(r.At, r.Born); _shape[i] = new Vector4(r.Speed, r.Strength, r.Reach, GorgeRipple.Tail(r.Matter)); _kind[i] = new Vector4((float)r.Matter, 0f, 0f, 0f);
            }
            Shader.SetGlobalVectorArray("_GorgeRippleAt", _at); Shader.SetGlobalVectorArray("_GorgeRippleShape", _shape); Shader.SetGlobalVectorArray("_GorgeRippleKind", _kind); Shader.SetGlobalFloat("_GorgeRippleCount", ripples);
            Strands(at, now);
            if (ripples == 0 || _motes == null) return;
            _motes.SetInt("_GorgeMotesEach", _each);
            var around = new RenderParams(_motes) { worldBounds = new Bounds(at, Vector3.one * 200f) };
            Graphics.RenderPrimitives(around, MeshTopology.Triangles, ripples * _each * 6);
        }

        private void Strands(Vector3 at, float now)
        {
            if (_strands == null) return;
            _magic.Threads.Collect(Game, new P3(at.x, at.y, at.z), now, _threads);
            if (_threads.Count == 0) return;
            for (var i = 0; i < _threads.Count; i++) { var t = _threads[i]; _from[i] = V(t.From, t.Seen); _to[i] = V(t.To, t.Echo); }
            Shader.SetGlobalVectorArray("_GorgeThreadFrom", _from); Shader.SetGlobalVectorArray("_GorgeThreadTo", _to);
            Graphics.RenderPrimitives(new RenderParams(_strands) { worldBounds = new Bounds(at, Vector3.one * 200f) }, MeshTopology.Triangles, _threads.Count * ThreadVertices);
        }

        public override void End()
        {
            Shader.SetGlobalVector("_GorgeWind2", Vector4.zero);
            if (_motes != null) Destroy(_motes);
            if (_strands != null) Destroy(_strands);
        }

        private static Vector4 V(P3 p, float w) => new Vector4(p.x, p.y, p.z, w);
    }

    /// <summary>Waits for the look of the gorge and joins it, once for every gorge that is opened.</summary>
    internal sealed class GorgeMagicJoin : MonoBehaviour
    {
        private GorgeLook _joined; private float _wait;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start_()
        {
            var o = new GameObject("Gorge magic"); DontDestroyOnLoad(o); o.hideFlags = HideFlags.HideInHierarchy; o.AddComponent<GorgeMagicJoin>();
        }

        private void Update()
        {
            if (_joined != null || (_wait -= Time.unscaledDeltaTime) > 0f) return;
            _wait = .5f;
            var look = FindAnyObjectByType<GorgeLook>();
            if (look == null) return;
            _joined = look;
            var view = new GameObject("Gorge magic view").AddComponent<GorgeMagicView>();
            view.transform.SetParent(look.transform, false);
            look.Add(view);
        }
    }
}
