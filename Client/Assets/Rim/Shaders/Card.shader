Shader "Rim/Card"
{
    // Soft light on a card: glow, beams, fireflies, falling leaves of dust, thin water.
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1,1,1,1)
        [KeywordEnum(Dot,Beam,Water,Leaf)] _Kind ("Kind", Float) = 0
        _Soft ("Fade near things", Float) = .5
        [Enum(UnityEngine.Rendering.BlendMode)] _To ("To", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" } Cull Off ZWrite Off Blend SrcAlpha [_To]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _KIND_DOT _KIND_BEAM _KIND_WATER _KIND_LEAF
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Air.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint; float _Soft, _To, _Kind;
            CBUFFER_END
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct B { float4 h : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            B Vert(A i) { B o; o.w = TransformObjectToWorld(i.p.xyz); o.h = TransformWorldToHClip(o.w); o.c = i.c; o.uv = i.uv; return o; }
            half4 Frag(B i) : SV_Target
            {
                float t = _AirSun.w; float2 q = i.uv - .5; float4 c = _Tint * i.c; float a;
                #if defined(_KIND_BEAM)
                a = smoothstep(.5, .0, abs(q.x)) * smoothstep(0, .25, i.uv.y) * smoothstep(1., .35, i.uv.y) * (.55 + .45 * AirNoise(float3(i.uv.x * 7., i.uv.y * .8, t * .08)));
                #elif defined(_KIND_WATER)
                float n = AirNoise(float3(i.uv.x * 16., i.uv.y * 5. + t * 2.6, 0)) * .6 + AirNoise(float3(i.uv.x * 40., i.uv.y * 11. + t * 4.2, 3)) * .4; a = smoothstep(.35, .75, n) * smoothstep(.5, .3, abs(q.x)) * smoothstep(0, .12, i.uv.y);
                #elif defined(_KIND_LEAF)
                a = smoothstep(.02, .0, length(float2(q.x * (1.6 + q.y), q.y)) - .30);
                #else
                float r = length(q) * 2.; a = pow(saturate(1. - r), 2.5) + smoothstep(.22, .05, r) * .8;
                #endif
                float2 uv = i.h.xy / _ScaledScreenParams.xy; float behind = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams), mine = i.h.w; a *= saturate((behind - mine) / max(.01, _Soft)) * saturate((mine - .25) * 1.5); return half4(c.rgb, saturate(a * c.a));
            }
            ENDHLSL
        }
    }
}
