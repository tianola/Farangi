using StorybookFarm.Rim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.Gorge
{
    /// <summary>How much is drawn. The world is the same at every level: only detail far away, shadows and sharpness change.</summary>
    public static class GorgeQuality
    {
        private const string Key = "gorge.detail"; public static readonly string[] Names = { "ελαφριά", "μεσαία", "πλούσια" };
        private static readonly float[] Rich = { .45f, .7f, 1f }, Shadows = { 16f, 30f, 50f }, Sharp = { .7f, .85f, 1f }, Lamps = { 22f, 34f, 48f }; private static readonly int[] Cascades = { 1, 2, 4 };
        public static int Level { get { var said = GorgeClient.Arg("-gorgeDetail"); return Mathf.Clamp(said != null && int.TryParse(said, out var n) ? n : PlayerPrefs.GetInt(Key, Application.isMobilePlatform ? 0 : 2), 0, 2); } }
        public static void Set(int level, GorgeLook look) { PlayerPrefs.SetInt(Key, level); Apply(look); }

        public static void Apply(GorgeLook look)
        {
            var l = Level; GorgeGreen.Rich = Rich[l]; if (look.Air != null) look.Air.Reach = Lamps[l]; if (Application.isMobilePlatform) Application.targetFrameRate = l == 0 ? 60 : 30;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset) { asset.renderScale = Mathf.Clamp(RimSharp.Share(Screen.width, Screen.height) * Sharp[l], .4f, 1f); asset.shadowDistance = Shadows[l]; asset.shadowCascadeCount = Cascades[l]; }
        }
    }
}
