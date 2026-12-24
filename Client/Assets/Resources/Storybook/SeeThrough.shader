// URP Lit for leaves and bark, with one addition: pixels nearer to the camera than the farmer thin
// out in a disc around them. Shadows stay whole. _StorybookSight is off until SightLine sets it.
Shader "Storybook/See Through"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.5
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        _SpecColor("Specular", Color) = (0.2, 0.2, 0.2)
        _BumpScale("Scale", Float) = 1.0
        _OcclusionStrength("Strength", Range(0.0, 1.0)) = 1.0
        [HDR] _EmissionColor("Color", Color) = (0,0,0)
        [HideInInspector] _Surface("__surface", Float) = 0.0
        _Cull("__cull", Float) = 2.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" }
        LOD 300

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"

        float4 _StorybookSight; // xyz the farmer's chest, w disc radius in half screen heights

        void ThinOut(float4 positionCS)
        {
            if (_StorybookSight.w <= 0.0) return;
            float4 farmer = TransformWorldToHClip(_StorybookSight.xyz);
            float depth = LinearEyeDepth(positionCS.z, _ZBufferParams);
            if (farmer.w <= 0.0 || depth > farmer.w - 0.9) return;

            float2 at = farmer.xy / farmer.w * 0.5 + 0.5;
            #if UNITY_UV_STARTS_AT_TOP
            at.y = 1.0 - at.y;
            #endif
            float away = distance(positionCS.xy, at * _ScaledScreenParams.xy) / (_ScaledScreenParams.y * 0.5);
            // Leaves right at the lens fill the screen, so their opening is wider.
            float radius = _StorybookSight.w * lerp(2.4, 1.0, saturate((depth - 2.0) / 6.0));
            float keep = smoothstep(radius * 0.7, radius, away);

            static const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            uint2 cell = uint2(positionCS.xy) % 4;
            clip(keep - (bayer[cell.y * 4 + cell.x] + 0.5) / 16.0);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex LitPassVertex
            #pragma fragment SeeThroughForward

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _LIGHT_FALLOFF_QUADRATIC
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            void SeeThroughForward(Varyings input, out half4 color : SV_Target0)
            {
                ThinOut(input.positionCS);
                LitPassFragment(input, color);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment SeeThroughDepth
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"

            half SeeThroughDepth(Varyings input) : SV_TARGET
            {
                ThinOut(input.positionCS);
                return DepthOnlyFragment(input);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment SeeThroughNormals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"

            void SeeThroughNormals(Varyings input, out half4 normal : SV_Target0)
            {
                ThinOut(input.positionCS);
                DepthNormalsFragment(input, normal);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
