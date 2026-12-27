Shader "Star/Body"
{
    Properties
    {
        _Map ("Paint", 2D) = "grey" {}
        _Relief ("Relief", 2D) = "bump" {}
        _Mask ("Rough, hollow, metal", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Depth ("Relief strength", Float) = 1
        _Thin ("Light comes through", Range(0,1)) = 0
        _Ink ("Width of the line", Float) = 1
        _Sway ("Sway", Float) = 0
        [Enum(Off,0,Front,1,Back,2)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Star.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Tint; float _Depth, _Thin, _Ink, _Sway;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            TEXTURE2D(_Map); SAMPLER(sampler_Map); TEXTURE2D(_Relief); SAMPLER(sampler_Relief); TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; };
            struct B { float4 h : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 t : TEXCOORD2; float2 uv : TEXCOORD3; float3 o : TEXCOORD4; };
            B Vert(A i) { B o; o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.t = float4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale()); o.uv = i.uv; o.o = i.p.xyz; o.h = TransformWorldToHClip(o.w); return o; }
            half4 Frag(B i, bool face : SV_IsFrontFace) : SV_Target
            {
                float flat = _StarStyle > .5 && _StarStyle < 1.5 ? 1. : 0.; Coat s = (Coat)0; float3 n = normalize(i.n) * (face ? 1. : -1.); float3 c = SAMPLE_TEXTURE2D_BIAS(_Map, sampler_Map, i.uv, flat * 4.2).rgb, m = SAMPLE_TEXTURE2D_BIAS(_Mask, sampler_Mask, i.uv, flat * 4.).rgb; float3 r = UnpackNormal(SAMPLE_TEXTURE2D(_Relief, sampler_Relief, i.uv)); r.xy *= _Depth * (_StarStyle < .5 ? 1. : _StarStyle < 1.5 ? 0. : .7);
                float3 t = normalize(i.t.xyz), b = cross(normalize(i.n), t) * i.t.w; s.gn = n; s.n = normalize(t * r.x + b * r.y + n * max(.2, r.z)); s.albedo = c * _Tint.rgb; s.rough = m.r; s.ao = m.g; s.metal = m.b; s.thin = _Thin;
                float3 q = i.w * float3(1., .55, 1.); s.brush = RimNoise(q * 9. + RimNoise(q * 3.) * 2.) * .6 + RimNoise(q * 31.) * .4;
                if (flat > 0.) { s.albedo = StarVivid(s.albedo, 1.45) * 1.35; s.metal = smoothstep(.4, .6, s.metal) * .55; s.rough = .6; } else if (_StarStyle > 1.5) s.albedo = StarVivid(s.albedo, 1.22) * 1.12;
                return half4(StarLit(s, i.w, RimScreen(i.h)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Ink" Tags { "LightMode" = "SRPDefaultUnlit" } Cull Front
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            TEXTURE2D(_Map); SAMPLER(sampler_Map);
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct B { float4 h : SV_POSITION; float2 uv : TEXCOORD0; };
            B Vert(A i)
            {
                B o; float3 w = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.h = TransformWorldToHClip(w); if (_StarStyle < .5 || _Ink <= 0.) { o.h = float4(2, 2, 2, 1); return o; }
                // the line swells and thins like a pen, and grows finer with distance, but never to nothing
                float pen = _StarStyle < 1.5 ? 1. : .35 + 1.1 * RimNoise(w * 7.), wide = _Ink * (_StarStyle < 1.5 ? 2.5 : 1.5) * pen * clamp(5.5 / o.h.w, .35, 1.8) * _ScreenParams.y / 1000.; float2 d = mul((float3x3)UNITY_MATRIX_VP, n).xy; d = normalize(d + 1e-5); o.h.xy += d * wide * 2. / _ScreenParams.xy * o.h.w; o.h.z -= .00006 * o.h.w * (UNITY_REVERSED_Z ? 1 : -1); return o;
            }
            half4 Frag(B i) : SV_Target { float3 c = SAMPLE_TEXTURE2D_BIAS(_Map, sampler_Map, i.uv, 4.).rgb; return half4(_StarStyle < 1.5 ? float3(.006, .005, .009) : StarVivid(c, 1.7) * float3(.055, .045, .075) + float3(.0025, .002, .005), 1); }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" } ZWrite On ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition; struct A { float4 p : POSITION; float3 n : NORMAL; };
            float4 V(A i) : SV_POSITION
            {
                float3 w = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(i.n);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - w);
                #else
                float3 l = _LightDirection;
                #endif
                float4 h = TransformWorldToHClip(ApplyShadowBias(w, n, l)); return ApplyShadowClamping(h);
            }
            half4 F() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" } ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex V
            #pragma fragment F
            float4 V(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 F() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
