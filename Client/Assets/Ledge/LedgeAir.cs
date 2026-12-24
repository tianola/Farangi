using UnityEngine;

namespace StorybookFarm.Ledge
{
    // The mist, the wind and the windows of the town: every shader of the piece reads them from here.
    [ExecuteAlways]
    public sealed class LedgeAir : MonoBehaviour
    {
        public Transform[] Halos; public Color[] HaloColours;
        [ColorUsage(false, true)] public Color Near = new Color(.150f, .178f, .212f), Far = new Color(.070f, .086f, .108f);
        public Vector4 Shape = new Vector4(.0030f, .040f, -30f, .085f);
        public float Wind = .22f, Town = .36f, Rooms = 1f;
        [HideInInspector] public Vector4 Answer;

        private static readonly int near = Shader.PropertyToID("_MistNear"), far = Shader.PropertyToID("_MistFar"), shape = Shader.PropertyToID("_MistShape"), lamps = Shader.PropertyToID("_MistLamps"), colours = Shader.PropertyToID("_MistLampColours"),
            count = Shader.PropertyToID("_MistLampCount"), wind = Shader.PropertyToID("_LedgeWind"), town = Shader.PropertyToID("_LedgeTown"), answer = Shader.PropertyToID("_LedgeAnswer");
        private readonly Vector4[] places = new Vector4[32], glows = new Vector4[32];

        public static float Now => Application.isPlaying ? Time.time : 37f;

        private void OnEnable() => Apply();
        private void LateUpdate() => Apply();

        public void Apply()
        {
            Shader.SetGlobalVector(near, Near); Shader.SetGlobalVector(far, Far); Shader.SetGlobalVector(shape, Shape);
            Shader.SetGlobalVector(wind, new Vector4(Wind, Now, 0f, 0f)); Shader.SetGlobalVector(town, new Vector4(Town, Now, Rooms, 0f)); Shader.SetGlobalVector(answer, Answer);
            var n = 0;
            if (Halos != null)
                for (var i = 0; i < Halos.Length && n < 32; i++)
                {
                    if (Halos[i] == null || !Halos[i].gameObject.activeInHierarchy) continue;
                    var glow = HaloColours[i]; if (Halos[i].TryGetComponent<Light>(out var light)) glow *= light.enabled ? light.intensity : 0f;
                    places[n] = Halos[i].position; glows[n++] = glow;
                }
            Shader.SetGlobalVectorArray(lamps, places); Shader.SetGlobalVectorArray(colours, glows); Shader.SetGlobalFloat(count, n);
        }
    }
}
