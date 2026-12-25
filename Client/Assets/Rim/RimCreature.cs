using UnityEngine;

namespace StorybookFarm.Rim
{
    /// <summary>The moss creature. It follows at its own distance, sits when you stop, and hates being stared at.</summary>
    public sealed class RimCreature : MonoBehaviour
    {
        public Transform Body, EarL, EarR, FootL, FootR, EyeL, EyeR, PupilL, PupilR, Tail; [System.NonSerialized] public RimStare Stare; public bool Moving { get; private set; } public int Hops { get; private set; }
        private Vector3 _eyeL, _eyeR, _pupilL, _pupilR; private float _phase, _sit, _blink, _perk, _yaw; private bool _ready;

        private void Ready() { if (_ready) return; _ready = true; _eyeL = EyeL.localPosition; _eyeR = EyeR.localPosition; _pupilL = PupilL.localPosition; _pupilR = PupilR.localPosition; _yaw = transform.eulerAngles.y; _blink = 2f; }

        public void Tick(float step, RimWalk walk, Vector3 friend, Vector3 eye, bool stared)
        {
            Ready(); Stare.Tick(stared, step); var to = friend - transform.position; to.y = 0f; var far = to.magnitude; Moving = !Stare.Frozen && (far > 1.9f || Moving && far > 1.15f); var was = Mathf.Floor(_phase);
            if (Moving) { var fast = far > 3.5f ? 2.6f : 1.35f; _phase += step * (far > 3.5f ? 4.4f : 3f); var hop = Mathf.Max(0f, Mathf.Sin(_phase % 1f * Mathf.PI)); var next = walk.Go(transform.position, to.normalized * (fast * hop * 1.4f * step)); next.y = walk.Ground(next.x, next.z); transform.position = next; if (Mathf.Floor(_phase) != was) Hops++; }
            else _phase = Mathf.MoveTowards(_phase, Mathf.Ceil(_phase), step * 3f);
            var face = Moving ? to : eye - transform.position; face.y = 0f; if (face.sqrMagnitude > .01f) _yaw = Mathf.LerpAngle(_yaw, Quaternion.LookRotation(face).eulerAngles.y, 1f - Mathf.Exp(-(Stare.Frozen ? 1.5f : 5f) * step)); transform.rotation = Quaternion.Euler(0f, _yaw, 0f); Pose(step, eye);
        }

        public void Pose(float step, Vector3 eye)
        {
            Ready(); var f = _phase % 1f; var hop = Mathf.Sin(f * Mathf.PI); var wide = Stare.Wide; _sit = Mathf.MoveTowards(_sit, Moving ? 0f : 1f, step * 2.4f); var breath = Mathf.Sin(Time.time * (Stare.Frozen ? 0f : 2.3f)) * (1f - wide); var squash = 1f + (Moving ? Mathf.Lerp(-.09f, .10f, hop) : -.05f * _sit) + breath * .012f;
            Body.localPosition = new Vector3(0f, Moving ? hop * .11f : 0f, 0f); Body.localScale = new Vector3(1f / Mathf.Sqrt(squash), squash, 1f / Mathf.Sqrt(squash)); Body.localRotation = Quaternion.Euler(Moving ? 9f - 14f * hop : -3f * _sit, 0f, breath * 1.2f); _perk = Mathf.Lerp(_perk, wide > 0f ? 1f : Moving ? -.6f : 0f, 1f - Mathf.Exp(-8f * step));
            var flick = Mathf.Max(0f, Mathf.Sin(Time.time * 1.3f + 1f) * Mathf.Sin(Time.time * 7f) - .55f) * 40f * (1f - wide); EarL.localRotation = Quaternion.Euler(-_perk * 22f - (Moving ? hop * 20f : 0f), 0f, 6f - 10f * _perk + flick); EarR.localRotation = Quaternion.Euler(-_perk * 22f - (Moving ? hop * 20f : 0f), 0f, -6f + 10f * _perk);
            FootL.localRotation = FootR.localRotation = Quaternion.Euler(Moving ? 50f * hop : -26f * _sit, 0f, 0f); Tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 2.1f) * 16f * (1f - wide), 0f);
            _blink -= step; var shut = _blink < .13f && wide <= 0f ? .08f : 1f; if (_blink < 0f) _blink = 1.8f + 3.7f * Mathf.PerlinNoise(Time.time, 3f); var size = 1f + .55f * wide; EyeL.localScale = EyeR.localScale = new Vector3(size, size * shut, size);
            var way = Body.InverseTransformPoint(eye) - (_eyeL + _eyeR) * .5f; way = way.normalized * .016f * size; way.z = 0f; PupilL.localPosition = _pupilL + way + new Vector3(0f, 0f, .002f); PupilR.localPosition = _pupilR + way + new Vector3(0f, 0f, .002f); PupilL.localScale = PupilR.localScale = new Vector3(1f - .55f * wide, (1f - .55f * wide) * shut, 1f);
        }
    }
}
