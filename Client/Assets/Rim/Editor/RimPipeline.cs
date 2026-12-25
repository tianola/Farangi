using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.Rim
{
    // The corner has its own copy of the desktop render settings, so the main game's stay as they are.
    public static partial class RimBuild
    {
        private const string PipelinePath = Made + "RimPipeline.asset", RendererPath = Made + "RimRenderer.asset", GradePath = Made + "Grade.asset";

        private static UniversalRenderPipelineAsset Pipeline()
        {
            AssetDatabase.DeleteAsset(PipelinePath); AssetDatabase.DeleteAsset(RendererPath); AssetDatabase.CopyAsset("Assets/Settings/PC_Renderer.asset", RendererPath); AssetDatabase.CopyAsset("Assets/Settings/PC_RPAsset.asset", PipelinePath);
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath); foreach (var old in renderer.rendererFeatures.ToArray()) { renderer.rendererFeatures.Remove(old); AssetDatabase.RemoveObjectFromAsset(old); }
            var pass = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>(); pass.name = "Air"; pass.passMaterial = Mat("air", "Air"); pass.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents; pass.fetchColorBuffer = true; pass.requirements = ScriptableRenderPassInput.Depth; AssetDatabase.AddObjectToAsset(pass, renderer); renderer.rendererFeatures.Add(pass);
            var r = new SerializedObject(renderer); AssetDatabase.TryGetGUIDAndLocalFileIdentifier(pass, out _, out long id); var map = r.FindProperty("m_RendererFeatureMap"); map.arraySize = 1; map.GetArrayElementAtIndex(0).longValue = id; r.FindProperty("m_RenderingMode").intValue = (int)RenderingMode.ForwardPlus; r.FindProperty("m_CopyDepthMode").intValue = (int)CopyDepthMode.AfterOpaques; r.FindProperty("m_DepthPrimingMode").intValue = (int)DepthPrimingMode.Disabled; r.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(renderer);
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath); var p = new SerializedObject(asset); p.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            void Set(string name, object value) { var q = p.FindProperty(name); if (q == null) { Debug.LogWarning("[Rim] no setting " + name); return; } if (value is bool b) q.boolValue = b; else if (value is int i) q.intValue = i; else q.floatValue = (float)value; }
            Set("m_MSAA", 2); Set("m_ShadowDistance", 17f); Set("m_ShadowCascadeCount", 1); Set("m_MainLightShadowmapResolution", 2048); Set("m_AdditionalLightShadowsSupported", true); Set("m_AdditionalLightsShadowmapResolution", 1024); Set("m_AdditionalLightsRenderingMode", 1); Set("m_AdditionalLightsPerObjectLimit", 8); Set("m_SoftShadowsSupported", true); Set("m_SoftShadowQuality", (int)SoftShadowQuality.Low); Set("m_RenderScale", .8f); Set("m_UpscalingFilter", (int)UpscalingFilterSelection.FSR); Set("m_RequireDepthTexture", true); Set("m_SupportsHDR", true);
            p.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset); AssetDatabase.SaveAssets(); return asset;
        }

        internal static VolumeProfile Grade()
        {
            AssetDatabase.DeleteAsset(GradePath); var profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, GradePath);
            T Add<T>() where T : VolumeComponent { var c = profile.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, profile); return c; }
            Add<Tonemapping>().mode.Override(TonemappingMode.ACES); var bloom = Add<Bloom>(); bloom.threshold.Override(1.05f); bloom.intensity.Override(.55f); bloom.scatter.Override(.70f); bloom.highQualityFiltering.Override(true);
            var colour = Add<ColorAdjustments>(); colour.postExposure.Override(.72f); colour.contrast.Override(12f); colour.saturation.Override(-2f); var tones = Add<ShadowsMidtonesHighlights>(); tones.shadows.Override(new Vector4(.90f, 1.0f, 1.08f, .0f)); tones.highlights.Override(new Vector4(1.04f, 1f, .94f, 0f));
            Add<Vignette>().intensity.Override(.30f); var grain = Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(.12f); Add<MotionBlur>().intensity.Override(0f); Add<DepthOfField>().mode.Override(DepthOfFieldMode.Off); EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets(); return profile;
        }

        // Kept as paths: Unity unloads the assets themselves when another scene opens, and an unloaded one would be written back as nothing.
        internal static (string, string[]) Swap()
        {
            var asset = Pipeline(); var levels = new string[QualitySettings.names.Length]; var now = QualitySettings.GetQualityLevel(); var before = AssetDatabase.GetAssetPath(GraphicsSettings.defaultRenderPipeline); if (string.IsNullOrEmpty(before) || before == PipelinePath) throw new Exception("The project's own render settings are missing: git checkout -- Client/ProjectSettings");
            for (var i = 0; i < levels.Length; i++) { levels[i] = AssetDatabase.GetAssetPath(QualitySettings.GetRenderPipelineAssetAt(i)); QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = asset; }
            QualitySettings.SetQualityLevel(now, true); GraphicsSettings.defaultRenderPipeline = asset; return (before, levels);
        }

        internal static void Restore((string main, string[] levels) before)
        {
            RenderPipelineAsset At(string path) => string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(path);
            var now = QualitySettings.GetQualityLevel(); for (var i = 0; i < before.levels.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = At(before.levels[i]); }
            QualitySettings.SetQualityLevel(now, false); GraphicsSettings.defaultRenderPipeline = At(before.main); AssetDatabase.SaveAssets();
        }
    }
}
