using UnityEngine;

namespace StorybookFarm.Rim
{
    /// <summary>The courier's body: every part turns around its own joint, and the walk is worked out from how far the feet have gone.</summary>
    public sealed class RimCourier : MonoBehaviour
    {
        public Transform Body, Coat, Head, Scarf, Basket, ArmL, ArmR, LegL, LegR, Lamp; public Light Flame; public float Raise { get; private set; } public float Pace { get; private set; } public int Steps { get; private set; }
        private float _phase, _lean, _swing, _swingSpeed, _look, _nod, _last; private Vector3 _wasLamp; private bool _started;
        private const float Hip = .447f, Leg = .447f; private bool _driven;

        /// <summary>Whoever moves the feet also says where in the walk the rest of the body is, and counts the steps.</summary>
        public void Beat(float phase) { _phase = phase; _driven = true; }
        public void Free() { if (_driven) _last = Mathf.Floor(_phase / Mathf.PI); _driven = false; }
        public void Stepped() => Steps++;

        public void Tick(float step, float speed, float turn, bool raise, Vector2 look, float slope)
        {
            Pace = Mathf.Lerp(Pace, speed, 1f - Mathf.Exp(-10f * step)); Raise = Mathf.MoveTowards(Raise, raise ? 1f : 0f, step * 3f); var stride = Mathf.Lerp(.62f, 1.02f, Mathf.InverseLerp(1.2f, 3f, Pace)); if (_driven) { Pose(step, turn, look, slope); return; } _phase += Pace * step / stride * Mathf.PI; if (Mathf.Floor(_phase / Mathf.PI) != _last) { _last = Mathf.Floor(_phase / Mathf.PI); if (Pace > .3f) Steps++; }
            Pose(step, turn, look, slope);
        }

        public void Pose(float step, float turn, Vector2 look, float slope)
        {
            var go = Mathf.Clamp01(Pace / 1.3f); var run = Mathf.InverseLerp(1.7f, 3f, Pace); var s = Mathf.Sin(_phase); var c = Mathf.Cos(_phase); var breath = Mathf.Sin(Time.time * 1.6f); var up = Mathf.Lerp(0f, .028f + .02f * run, go) * Mathf.Abs(c) - .03f * run; _lean = Mathf.Lerp(_lean, Mathf.Clamp(turn * .035f, -7f, 7f) * go, 1f - Mathf.Exp(-6f * step));
            Body.localPosition = new Vector3(.012f * s * go, up + breath * .002f, 0f); Body.localRotation = Quaternion.Euler(3.5f * go + 9f * run + slope * 8f, s * 4f * go, -_lean + s * 1.6f * go); Coat.localScale = new Vector3(1f + .008f * breath, 1f, 1f + .010f * breath); Coat.localRotation = Quaternion.Euler(-4f * run + 2.2f * c * go, 0f, -1.8f * s * go);
            var swing = Mathf.Lerp(24f, 38f, run) * go; void Foot(Transform t, float k, float side) { var lift = Mathf.Max(0f, Mathf.Cos(_phase) * k) * go; t.localPosition = new Vector3(side * .072f, Hip + up * .5f + lift * (.035f + .04f * run), 0f); t.localRotation = Quaternion.Euler(-swing * s * k + lift * 14f, side * 5f, 0f); }
            Foot(LegL, 1f, -1f); Foot(LegR, -1f, 1f);
            ArmL.localRotation = Quaternion.Euler(20f * s * go - 8f, 0f, -9f - 4f * run); var hold = Mathf.Lerp(-34f, -98f, Mathf.SmoothStep(0f, 1f, Raise)); ArmR.localRotation = Quaternion.Euler(hold + 5f * s * go + breath, -6f, 11f);
            _look = Mathf.Lerp(_look, Mathf.Clamp(look.x, -62f, 62f), 1f - Mathf.Exp(-5f * step)); _nod = Mathf.Lerp(_nod, Mathf.Clamp(look.y, -22f, 26f), 1f - Mathf.Exp(-5f * step)); Head.localRotation = Quaternion.Euler(_nod - 3.5f * go - 8f * run + 1.4f * Mathf.Abs(c) * go, _look * .85f, _look * .06f); Scarf.localRotation = Quaternion.Euler(6f * run, _look * .2f, 0f); Basket.localRotation = Quaternion.Euler(1.6f * c * go, 0f, 2.2f * Mathf.Sin(_phase - .5f) * go);
            var hand = ArmR.TransformPoint(new Vector3(.010f, -.335f, .030f)); if (!_started) { _started = true; _wasLamp = hand; } if (step > 0f) { var forward = transform.InverseTransformDirection(hand - _wasLamp).z / step; _swingSpeed += (-_swing * 34f - _swingSpeed * 2.4f - Mathf.Clamp(forward, -4f, 4f) * 26f) * step; _swing = Mathf.Clamp(_swing + _swingSpeed * step, -26f, 26f); } _wasLamp = hand;
            Lamp.SetPositionAndRotation(hand, transform.rotation * Quaternion.Euler(-10f * Raise + _swing * .35f, 4f, 0f));
        }
    }
}
