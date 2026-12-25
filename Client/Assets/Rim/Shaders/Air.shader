Shader "Rim/Air"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" } ZWrite Off ZTest Always Cull Off
        Pass
        {
            Name "Air"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Air.hlsl"
            float _RimGrey; // how much colour the way up has taken; the red of the telephone stays
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; float raw = SampleSceneDepth(uv); float3 colour = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
                #if !UNITY_REVERSED_Z
                raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
                #endif
                bool sky = raw < 1e-6; float3 p = ComputeWorldSpacePosition(uv, sky ? .00001 : raw, UNITY_MATRIX_I_VP), o = _WorldSpaceCameraPos, d = normalize(p - o); float l = sky ? 90. : length(p - o); float grain = InterleavedGradientNoise(i.positionCS.xy, 0);
                float reach; float4 sea = AirSea(o, d, l, reach), a = AirAlong(o, d, reach, grain); float3 all = (colour * sea.a + sea.rgb) * a.a + a.rgb + AirLamps(o, d, reach); float red = smoothstep(.30, .16, max(colour.g, colour.b) / max(.004, colour.r)) * smoothstep(.004, .02, colour.r); float grey = dot(all, float3(.30, .56, .14)); return half4(lerp(all, grey * float3(.98, 1, 1.01), _RimGrey * (1. - red)), 1);
            }
            ENDHLSL
        }
    }
}
