using UnityEngine;

namespace StorybookFarm.Rim
{
    /// <summary>Hands the shaders everything they share: the light around things, the air, the wind and the lamps.</summary>
    [ExecuteAlways]
    public sealed class RimAir : MonoBehaviour
    {
        public Light Moon; public Transform Courier; public Light[] Lamps = new Light[0]; public Texture3D Lattice;
        [ColorUsage(false, true)] public Color Sky, Side, Deep, Back, AirMoon, AirSky, AirDeep, AirViolet; public Vector4 Shape = new Vector4(.012f, .02f, -4f, .11f); public float Wind = 1f, LampAir = .02f;
        private readonly Vector4[] _at = new Vector4[28], _colour = new Vector4[28]; private float[] _full; private float _time;

        private void OnEnable() { _full = null; Push(0f); }
        private void LateUpdate() => Push(Application.isPlaying ? Time.deltaTime : 0f);

        public void Push(float step)
        {
            _time += step; if (Moon == null) return; if (Lattice != null) Shader.SetGlobalTexture("_RimLattice", Lattice); if (_full == null || _full.Length != Lamps.Length) { _full = new float[Lamps.Length]; for (var i = 0; i < Lamps.Length; i++) _full[i] = Lamps[i] != null ? Lamps[i].intensity : 0f; }
            Shader.SetGlobalVector("_RimSky", Sky); Shader.SetGlobalVector("_RimSide", Side); Shader.SetGlobalVector("_RimDeep", Deep); Shader.SetGlobalVector("_RimBack", Back); Shader.SetGlobalVector("_AirMoon", AirMoon); Shader.SetGlobalVector("_AirSky", AirSky); Shader.SetGlobalVector("_AirDeep", AirDeep); Shader.SetGlobalVector("_AirViolet", AirViolet); Shader.SetGlobalVector("_AirShape", Shape);
            var sun = -Moon.transform.forward; Shader.SetGlobalVector("_AirSun", new Vector4(sun.x, sun.y, sun.z, _time)); Shader.SetGlobalVector("_RimWind", new Vector4(.8f, .6f, Wind, _time)); var c = Courier != null ? Courier.position : new Vector3(0f, -99f, 0f); Shader.SetGlobalVector("_RimTouch", new Vector4(c.x, c.y, c.z, 1f));
            var n = 0; for (var i = 0; i < Lamps.Length; i++)
            {
                var l = Lamps[i]; if (l == null || !l.isActiveAndEnabled) continue; if (Application.isPlaying) l.intensity = _full[i] * (1f - .13f * Mathf.PerlinNoise(_time * 3.1f, i * 7.7f) - .05f * Mathf.Sin(_time * 13f + i * 3f));
                if (n >= 28) continue; var p = l.transform.position; _at[n] = p; var k = l.color.linear * (l.intensity * LampAir); _colour[n++] = new Vector4(k.r, k.g, k.b, 0f);
            }
            Shader.SetGlobalVectorArray("_AirLamps", _at); Shader.SetGlobalVectorArray("_AirLampColours", _colour); Shader.SetGlobalFloat("_AirLampCount", n);
        }
        public void SetFull(int lamp, float intensity) { if (_full != null && lamp < _full.Length) _full[lamp] = intensity; }
    }
}
