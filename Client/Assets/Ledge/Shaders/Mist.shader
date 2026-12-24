Shader "Ledge/Mist"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" } ZWrite Off ZTest Always Cull Off
        Pass
        {
            Name "Mist"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Mist.hlsl"
            float4 _LedgeTown;
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; float raw = SampleSceneDepth(uv); float3 colour = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
                #if !UNITY_REVERSED_Z
                raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
                #endif
                bool sky = raw < 1e-6; float3 p = ComputeWorldSpacePosition(uv, sky ? .00001 : raw, UNITY_MATRIX_I_VP), o = _WorldSpaceCameraPos, d = normalize(p - o); float l = sky ? 260. : length(p - o);
                float s = MistDepth(o, d, l, _LedgeTown.y); float through = exp(-s); if (sky) through = max(through, saturate(d.y * 1.15 - .12) * .62);
                return half4(colour * through + MistColour(d) * (1. - through) + MistLamps(o, d, l), 1);
            }
            ENDHLSL
        }
    }
}
