// Lit cloth that hangs from v = 0 and swings at v = 1. The wind is one global value, so nothing here adds to the material's buffer.
Shader "Ledge/Cloth"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {} [MainColor] _BaseColor("Color", Color) = (1,1,1,1) _Cutoff("Cutoff", Range(0,1)) = 0.5
        _Smoothness("Smoothness", Range(0,1)) = 0.08 _Metallic("Metallic", Range(0,1)) = 0 _BumpScale("Bump", Float) = 1 _BumpMap("Normal", 2D) = "bump" {}
        _OcclusionStrength("Occlusion", Range(0,1)) = 1 _OcclusionMap("Occlusion map", 2D) = "white" {} [HDR] _EmissionColor("Emission", Color) = (0,0,0) _EmissionMap("Emission map", 2D) = "white" {}
        _SpecColor("Specular", Color) = (0.2,0.2,0.2) _MetallicGlossMap("Metallic map", 2D) = "white" {} _SpecGlossMap("Specular map", 2D) = "white" {} _Cull("Cull", Float) = 2
        _Parallax("Parallax", Float) = 0 _ParallaxMap("Height", 2D) = "black" {} _DetailMask("Mask", 2D) = "white" {} _DetailAlbedoMapScale("a", Float) = 1 _DetailAlbedoMap("b", 2D) = "linearGrey" {} _DetailNormalMapScale("c", Float) = 1 [Normal] _DetailNormalMap("d", 2D) = "bump" {}
        _ClearCoatMask("e", Float) = 0 _ClearCoatSmoothness("f", Float) = 0 _Surface("g", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
        float4 _LedgeWind; // x strength, y time
        float3 Sway(float3 p, float v)
        {
            float3 w = TransformObjectToWorld(p); float t = _LedgeWind.y, k = saturate(v); k *= k;
            float gust = .55 + .45 * sin(t * .43 + w.x * .11 + w.z * .07) * sin(t * .19 + w.y * .2);
            float a = sin(t * 2.1 + w.x * 1.9 + w.y * .7) + .5 * sin(t * 4.7 + w.x * 4.3 + w.z * 2.);
            return p + TransformWorldToObjectDir(float3(.35 + .15 * a, .05 * a * a, .75 * a * .35 + .30), false) * (k * gust * _LedgeWind.x);
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode" = "UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment LitPassFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            Varyings Vert(Attributes v) { v.positionOS.xyz = Sway(v.positionOS.xyz, v.texcoord.y); return LitPassVertex(v); }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" } ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            Varyings Vert(Attributes v) { v.positionOS.xyz = Sway(v.positionOS.xyz, v.texcoord.y); return ShadowPassVertex(v); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" } Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment DepthNormalsFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            Varyings Vert(Attributes v) { v.positionOS.xyz = Sway(v.positionOS.xyz, v.texcoord.y); return DepthNormalsVertex(v); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" } ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            Varyings Vert(Attributes v) { v.position.xyz = Sway(v.position.xyz, v.texcoord.y); return DepthOnlyVertex(v); }
            ENDHLSL
        }
    }
}
