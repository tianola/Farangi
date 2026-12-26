using System;
using StorybookFarm.Rim;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>Legs whose feet stay where they stepped. The body passes over the foot, the foot lets go, and between two feet a runner is in the air.</summary>
    public sealed class GorgeStride
    {
        private const float Leg = .447f, Wide = .072f, Still = .08f;
        private readonly Vector3[] _at = new Vector3[2], _left = new Vector3[2], _to = new Vector3[2];
        private readonly float[] _whole = new float[2];
        private readonly bool[] _down = new bool[2];
        private GorgeGaitState _gait;
        private Vector3 _way = Vector3.forward;
        private float _speed, _push, _bob, _grade, _drag;
        private bool _begun, _first;
        private int _lead;
        private RimCourier _body;
        private GorgeGround _ground;
        private readonly Func<P3, P3, GorgeFootSurface> _under;
        private readonly Action<GorgeFootEvent> _step;

        /// <summary>A foot that came down or pushed off, on the frame where it is seen.</summary>
        public Action<GorgeFootEvent> Stepped;
        public Vector3 Foot(int side) => _at[side];
        /// <summary>Whether a foot stands still on the ground. One that drags does not.</summary>
        public bool Down(int side) => _down[side] && !_gait.Skids;
        public float Bob => _bob;
        public bool Flies => _gait.InFlight;

        public GorgeStride() { _under = Under; _step = Step; }

        /// <summary>Another mode has the legs. The next step begins from nothing.</summary>
        public void Rest(RimCourier body)
        {
            if (!_begun) return;
            _begun = false; _gait = default; _speed = _push = _bob = _grade = _drag = 0f; body.Free();
            body.LegL.localScale = body.LegR.localScale = Vector3.one;
        }

        /// <summary>How far the body went on this frame, before it is posed.</summary>
        public void Walk(RimCourier body, GorgeGround ground, Vector3 before, Vector3 now, float step, float load, bool skids = false)
        {
            _body = body; _ground = ground;
            var gone = now - before; gone.y = 0f;
            if (!_begun) { _begun = true; for (var i = 0; i < 2; i++) { _at[i] = _to[i] = Home(i); _down[i] = true; } }
            if (step <= 0f) return;
            var speed = gone.magnitude / step;
            _push = Mathf.Lerp(_push, Mathf.Clamp((speed - _speed) / step, -14f, 14f), 1f - Mathf.Exp(-9f * step)); _speed = speed;
            if (speed < Still) before = now; else _way = gone / gone.magnitude;
            _grade = Mathf.Lerp(_grade, speed < Still ? 0f : Mathf.Clamp((now.y - before.y) / Mathf.Max(1e-4f, gone.magnitude), -1f, 1f), 1f - Mathf.Exp(-7f * step));
            var dragged = _gait.Skids; _first = !_gait.Active; // a foot that already stands stays there when the first step begins, after a skid as well
            GorgeGait.Advance(ref _gait, new GorgeGaitMotion(null, P(before), P(now), step, load, 1f, skids), _under, _step);
            if (dragged && !_gait.Skids && !_gait.Active) for (var i = 0; i < 2; i++) _down[i] = false; // the feet come back under the body
            if (_gait.Active) body.Beat(Mathf.PI * (.5f + _gait.Phase + (_gait.Foot == GorgeFootSide.Left ? 0f : 1f))); else body.Free();
        }

        /// <summary>After the pose: hips, and legs from the hips to the feet.</summary>
        public void Pose(float step, float load, float tired)
        {
            if (!_begun) return;
            var self = _body.transform; var run = Mathf.InverseLerp(GorgeWalk.Pace, GorgeWalk.Run, _speed); var bob = 0f;
            if (_gait.Active)
            {
                var on = _gait.Stance / _gait.Length; var p = _gait.Phase; var heavy = Mathf.Clamp01(load / 18f);
                bob = p < on ? -(.016f + .026f * run + .02f * heavy) * Mathf.Sin(Mathf.PI * p / on) : .032f * run * Mathf.Sin(Mathf.PI * (p - on) / (1f - on));
            }
            bob -= .04f * Mathf.Clamp01(Mathf.Abs(_push) / 9f);
            _bob = Mathf.Lerp(_bob, bob, 1f - Mathf.Exp(-40f * step));
            _drag = Mathf.MoveTowards(_drag, _gait.Skids ? 1f : 0f, step * 9f); bob -= .05f * _drag;
            if (_gait.Skids) for (var i = 0; i < 2; i++) { var heel = Beside(i) + _way * (i == _lead ? .3f : .1f); if (_ground != null && _ground.Under(heel.x, heel.y, heel.z, out var y) != null) heel.y = y; _at[i] = Vector3.MoveTowards(_at[i], heel, (_speed + 3f) * step); }
            else for (var i = 0; i < 2; i++) if (_down[i] && _gait.Active) _at[i] = Vector3.MoveTowards(_at[i], _to[i], Mathf.Max(5f, _speed * 3f) * step); else Swing(i, step, run);
            var hips = _body.Body.localPosition; hips.y = _bob; _body.Body.localPosition = hips;
            _body.Body.localRotation = Quaternion.Euler(Mathf.Clamp(_push * 1.3f, -13f, 13f) + 6f * run + _grade * (_grade > 0f ? 16f : 12f) - 12f * _drag, 0f, 0f) * _body.Body.localRotation;
            if (tired > 0f)
            {
                var sway = _gait.Active ? Mathf.Sin(Mathf.PI * _gait.Phase) * (_gait.Foot == GorgeFootSide.Left ? 1f : -.45f) : 0f; // one side carries more than the other
                _body.Body.localRotation = Quaternion.Euler(tired * (9f + 2.5f * Mathf.Sin(Time.time * 5.2f)), 0f, tired * 6f * sway) * _body.Body.localRotation;
            }
            Hang(_body.LegL, 0, self); Hang(_body.LegR, 1, self);
        }

        private void Swing(int i, float step, float run)
        {
            if (!_gait.Active)
            {
                var home = Home(i); var off = home - _at[i]; var flat = new Vector2(off.x, off.z).magnitude; _down[i] = flat < .01f;
                _at[i] = Vector3.MoveTowards(_at[i], home, 2.4f * step); _at[i].y = Mathf.Max(_at[i].y, home.y + Mathf.Min(.03f, flat * .3f)); return;
            }
            var rest = Rest(i); var u = Mathf.Clamp01(1f - rest / Mathf.Max(.05f, _whole[i])); var land = Beside(i) + _way * (rest + _gait.Stance * .5f);
            var at = Vector3.Lerp(_left[i], land, Mathf.SmoothStep(0f, 1f, u)); at.y = Mathf.Lerp(_left[i].y, land.y, u) + Mathf.Lerp(.05f, .15f, run) * Mathf.Sin(Mathf.PI * u); _at[i] = at;
        }

        // How far the body still goes before this foot is down again.
        private float Rest(int i) => _gait.Left + ((int)_gait.Foot == i ? _gait.Length : 0f);
        private void Lift(int i) { _left[i] = _at[i]; _down[i] = false; _whole[i] = Rest(i); }

        private void Hang(Transform leg, int i, Transform self)
        {
            leg.localPosition = new Vector3(i == 0 ? -Wide : Wide, Leg + _bob, 0f); var from = leg.position; var way = _at[i] - from; if (way.sqrMagnitude < 1e-4f) return;
            leg.localScale = new Vector3(1f, Mathf.Clamp(way.magnitude / Leg, .72f, 1.25f), 1f);
            leg.rotation = Quaternion.LookRotation(Vector3.Cross(way, self.right), -way);
        }

        private Vector3 Beside(int i) => _body.transform.position + _body.transform.right * (i == 0 ? -Wide : Wide);
        private Vector3 Home(int i) { var at = Beside(i); if (_ground != null && _ground.Under(at.x, at.y, at.z, out var y) != null) at.y = y; return at; }

        // The foot comes down as far before the body as it will stay behind it.
        private GorgeFootSurface Under(P3 body, P3 foot)
        {
            var at = new P3(foot.x + _way.x * _gait.Stance * .5f, foot.y, foot.z + _way.z * _gait.Stance * .5f);
            if (_ground == null) return new GorgeFootSurface(at, null);
            var deck = _ground.Under(at.x, at.y, at.z, out var y); if (deck == null) { at = body; deck = _ground.Under(at.x, at.y, at.z, out y); }
            return new GorgeFootSurface(deck == null ? at : new P3(at.x, y, at.z), deck?.Look, 0f, deck?.Slope ?? 0f);
        }

        private void Step(GorgeFootEvent e)
        {
            var i = (int)e.Side;
            if (e.Kind == GorgeFootKind.Skid) { _lead = 1 - i; _down[0] = _down[1] = true; Stepped?.Invoke(e); return; }
            if (e.Kind == GorgeFootKind.Land) { _to[i] = _first && _down[i] ? _at[i] : new Vector3(e.Surface.At.x, e.Surface.At.y, e.Surface.At.z); _first = false; _down[i] = true; if (_down[1 - i]) Lift(1 - i); _body.Stepped(); }
            else Lift(i);
            Stepped?.Invoke(e);
        }

        private static P3 P(Vector3 v) => new P3(v.x, v.y, v.z);
    }
}
