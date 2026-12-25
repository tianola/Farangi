using StorybookFarm.Rim;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>One player's body on the screen. The rules say where it is, this says how it holds itself.</summary>
    public sealed class GorgeActor : MonoBehaviour
    {
        public RimCourier Courier; public Vector3 Was, Now; private float _face; private Vector3 _shown, _off; private bool _begun; private Renderer[] _skins;
        public GameObject Taller, Box, Feathers; // worn because of what was built or taken
        public void Wear(bool taller, bool box, bool feathers) { void On(GameObject o, bool on) { if (o != null && o.activeSelf != on) o.SetActive(on); } On(Taller, taller); On(Box, box); On(Feathers, feathers); }
        public Vector3 At => _shown; public float Face => _face; public int Steps => Courier.Steps;

        public void Next(Body b) { Was = Now; Now = new Vector3(b.x, b.y, b.z); if (!_begun || (Now - Was).sqrMagnitude > 4f) { Was = Now; _begun = true; _face = b.yaw; } }

        public void Show(Body b, Climb climb, float part, float step, float lookYaw, float lookPitch, bool raise, Vector3? carried = null)
        {
            var before = _shown; _shown = Vector3.Lerp(Was, Now, part); _off = carried is { } seat ? seat - _shown : Vector3.Lerp(_off, Vector3.zero, 1f - Mathf.Exp(-9f * step)); if (_off.sqrMagnitude > 9f) _off = Vector3.zero; _shown += _off; if (b.mode == Mode.Climb && climb != null) { var up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(climb.Tall - .8f, climb.Tall, _shown.y - climb.Foot.y)); _shown.x = Mathf.Lerp(climb.Foot.x, climb.Head.x, up); _shown.z = Mathf.Lerp(climb.Foot.z, climb.Head.z, up); } // outside the edge until the hands reach the top
            if ((before - _shown).sqrMagnitude > 4f) before = _shown; var wish = b.yaw; var climbing = b.mode == Mode.Climb && climb != null;
            if (climbing) wish = Mathf.Atan2(climb.Head.x - climb.Foot.x, climb.Head.z - climb.Foot.z) * Mathf.Rad2Deg; var was = _face; _face = Mathf.MoveTowardsAngle(_face, wish, step * 520f); transform.SetPositionAndRotation(_shown, Quaternion.Euler(0f, _face, 0f));
            var gone = _shown - before; gone.y = 0f; var speed = b.mode == Mode.Walk && step > 0f ? gone.magnitude / step : 0f; var look = new Vector2(Mathf.DeltaAngle(_face, lookYaw), lookPitch - 8f); if (Mathf.Abs(look.x) > 110f) look.x = 0f; Courier.Tick(step, speed, step > 0f ? Mathf.DeltaAngle(was, _face) / step : 0f, raise && !climbing, look, step > 0f ? Mathf.Clamp((_shown.y - before.y) / step, -1f, 1f) * -.3f : 0f);
            if (climbing) Climbing(b.along, b.slipping); else if (b.mode == Mode.Sleep) { transform.rotation = Quaternion.Euler(-88f, 180f, 0f); transform.position = _shown + new Vector3(-1.4f, .62f, .2f); }
        }

        // One hand over the other, a foot under each.
        private void Climbing(float along, bool slipping)
        {
            var c = Courier; var s = slipping ? 1f : Mathf.Sin(along * 5.2f); c.Body.localPosition = new Vector3(.02f * s, 0f, .10f); c.Body.localRotation = Quaternion.Euler(-6f, 3f * s, 2f * s);
            c.ArmL.localRotation = Quaternion.Euler(-142f - 22f * s, 0f, 8f); c.ArmR.localRotation = Quaternion.Euler(-142f + 22f * s, 0f, -8f); c.LegL.localRotation = Quaternion.Euler(-34f + 24f * s, 6f, 0f); c.LegR.localRotation = Quaternion.Euler(-34f - 24f * s, -6f, 0f);
            c.Lamp.SetPositionAndRotation(c.Basket.position + transform.rotation * new Vector3(.22f, .12f, -.12f), transform.rotation);
        }

        public void Hide(bool on) { if (_skins == null) _skins = GetComponentsInChildren<Renderer>(true); foreach (var r in _skins) r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On; }
    }
}
