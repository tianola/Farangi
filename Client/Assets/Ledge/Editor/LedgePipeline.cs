using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.Ledge
{
    // The piece has its own copy of the desktop render settings, with mist, so the main game's stay as they are.
    public static partial class LedgeBuild
    {
        private const string PipelinePath = Folder + "LedgePipeline.asset", RendererPath = Folder + "LedgeRenderer.asset", GradePath = Folder + "Grade.asset";

        private static UniversalRenderPipelineAsset Pipeline()
        {
            AssetDatabase.DeleteAsset(PipelinePath); AssetDatabase.DeleteAsset(RendererPath);
            AssetDatabase.CopyAsset("Assets/Settings/PC_Renderer.asset", RendererPath); AssetDatabase.CopyAsset("Assets/Settings/PC_RPAsset.asset", PipelinePath);
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath); var mist = LedgeMaterial("mist", "Ledge/Mist");
            var pass = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>(); pass.name = "Mist"; pass.passMaterial = mist; pass.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents; pass.fetchColorBuffer = true; pass.requirements = ScriptableRenderPassInput.Depth; AssetDatabase.AddObjectToAsset(pass, renderer); renderer.rendererFeatures.Add(pass);
            var ao = renderer.rendererFeatures.First(f => f.name.Contains("Ambient")); var so = new SerializedObject(ao); so.FindProperty("m_Settings.Intensity").floatValue = 1.35f; so.FindProperty("m_Settings.Radius").floatValue = .32f; so.FindProperty("m_Settings.Samples").intValue = 0; so.FindProperty("m_Settings.DirectLightingStrength").floatValue = .35f; so.ApplyModifiedPropertiesWithoutUndo();
            var list = new SerializedObject(renderer); AssetDatabase.TryGetGUIDAndLocalFileIdentifier(pass, out _, out long id); var map = list.FindProperty("m_RendererFeatureMap"); map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id; list.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(renderer);
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath); var p = new SerializedObject(asset); p.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            void Set(string name, object value) { var q = p.FindProperty(name); if (q == null) { Debug.LogWarning("[Ledge] no setting " + name); return; } if (value is bool b) q.boolValue = b; else if (value is int i) q.intValue = i; else q.floatValue = (float)value; }
            Set("m_MSAA", 4); Set("m_ShadowDistance", 46f); Set("m_ShadowCascadeCount", 3); Set("m_MainLightShadowmapResolution", 2048); Set("m_AdditionalLightsShadowmapResolution", 2048); Set("m_AdditionalLightShadowsSupported", true); Set("m_AdditionalLightsPerObjectLimit", 8); Set("m_SoftShadowsSupported", true); Set("m_ReflectionProbeBlending", true); Set("m_ReflectionProbeBoxProjection", true); Set("m_RequireDepthTexture", true); Set("m_SupportsHDR", true);
            p.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset); AssetDatabase.SaveAssets(); return asset;
        }

        public static Material LedgeMaterial(string name, string shader, Action<Material> set = null)
        {
            var path = Folder + "Materials/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); } else m.shader = Shader.Find(shader); set?.Invoke(m); EditorUtility.SetDirty(m); return m;
        }

        private static VolumeProfile Grade()
        {
            AssetDatabase.DeleteAsset(GradePath); var profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, GradePath);
            T Add<T>() where T : VolumeComponent { var c = profile.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, profile); return c; }
            Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = Add<Bloom>(); bloom.threshold.Override(1.0f); bloom.intensity.Override(.42f); bloom.scatter.Override(.72f); bloom.highQualityFiltering.Override(true); bloom.tint.Override(new Color(1f, .93f, .86f));
            var colour = Add<ColorAdjustments>(); colour.postExposure.Override(.85f); colour.contrast.Override(6f); colour.saturation.Override(-4f);
            var tones = Add<ShadowsMidtonesHighlights>(); tones.shadows.Override(new Vector4(.97f, 1f, 1.05f, .0f)); tones.highlights.Override(new Vector4(1.03f, 1f, .96f, 0f));
            Add<Vignette>().intensity.Override(.24f); var grain = Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(.16f); Add<MotionBlur>().intensity.Override(0f); Add<DepthOfField>().mode.Override(DepthOfFieldMode.Off);
            EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets(); return profile;
        }

        private static (RenderPipelineAsset, RenderPipelineAsset[]) Swap()
        {
            var asset = Pipeline(); var levels = new RenderPipelineAsset[QualitySettings.names.Length]; var now = QualitySettings.GetQualityLevel(); var before = GraphicsSettings.defaultRenderPipeline;
            for (var i = 0; i < levels.Length; i++) { levels[i] = QualitySettings.GetRenderPipelineAssetAt(i); QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = asset; }
            QualitySettings.SetQualityLevel(now, true); GraphicsSettings.defaultRenderPipeline = asset; return (before, levels);
        }

        private static void Restore((RenderPipelineAsset main, RenderPipelineAsset[] levels) before)
        {
            var now = QualitySettings.GetQualityLevel(); for (var i = 0; i < before.levels.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = before.levels[i]; }
            QualitySettings.SetQualityLevel(now, false); GraphicsSettings.defaultRenderPipeline = before.main; AssetDatabase.SaveAssets();
        }
    }
}
