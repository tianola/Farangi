// Smoke, steam, sparks and flame: soft edges against the scene, and the same mist as everything else.
Shader "Ledge/Puff"
{
    Properties { _Glow("Glow", Float) = 0 [Enum(UnityEngine.Rendering.BlendMode)] _Dst("Destination", Float) = 10 _Soft("Softness", Float) = 2 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" } Blend One [_Dst] ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Mist.hlsl"
            float4 _LedgeTown;
            CBUFFER_START(UnityPerMaterial) float _Glow, _Dst, _Soft; CBUFFER_END
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; }; struct F { float4 c : SV_POSITION; float4 tint : COLOR; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            F Vert(A v) { F o; o.w = TransformObjectToWorld(v.p.xyz); o.c = TransformWorldToHClip(o.w); o.tint = v.c; o.uv = v.uv; return o; }
            half4 Frag(F i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.c); float scene = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams), own = i.c.w; float2 q = i.uv * 2. - 1.; float r = dot(q, q), curl = MistNoise(float3(i.uv * 3.1, _LedgeTown.y * .45) + floor(i.tint.a * 7.)) * .7 + MistNoise(float3(i.uv * 7.3, _LedgeTown.y * .7)) * .3; float a = saturate(1. - r * (1.15 + .9 * curl)); a = a * a * (.35 + 1.1 * curl) * i.tint.a * saturate((scene - own) * _Soft);
                float3 d = i.w - _WorldSpaceCameraPos; float l = length(d); d /= l; float through = exp(-MistDepth(_WorldSpaceCameraPos, d, l, _LedgeTown.y)); float3 lit = _Glow > 0 ? i.tint.rgb * _Glow : i.tint.rgb * lerp(SampleSH(float3(0, .6, .8)), Luminance(SampleSH(float3(0, .6, .8))).xxx * float3(1.06, 1., .93), .75);
                return half4((lit * through + (_Glow > 0 ? 0 : MistColour(d) * (1. - through))) * a, _Glow > 0 ? 0 : a);
            }
            ENDHLSL
        }
    }
}
