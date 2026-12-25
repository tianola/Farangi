Shader "Rim/Solid"
{
    Properties
    {
        _Map ("Paint", 2D) = "grey" {}
        _Relief ("Relief", 2D) = "bump" {}
        _MossMap ("Moss paint", 2D) = "grey" {}
        _Mean ("Mean of the paint", Color) = (.5,.5,.5,1)
        _MossMean ("Mean of the moss", Color) = (.5,.5,.5,1)
        _Light ("Lit colour", Color) = (.5,.5,.5,1)
        _Dark ("Hollow colour", Color) = (.1,.1,.1,1)
        _Edge ("Worn edge", Color) = (.7,.7,.7,1)
        _Moss ("Moss", Color) = (.2,.3,.05,1)
        _MossDark ("Moss in the shade", Color) = (.03,.07,.02,1)
        _Scale ("Repeats per metre or per uv", Float) = 1
        _Depth ("Relief strength", Float) = 1
        _Paint ("How much of the paint's own colour", Range(0,1)) = .4
        _MossOn ("Moss amount", Range(0,1)) = 0
        _Wrap ("Wrap", Range(0,1)) = .25
        _Spec ("Shine", Range(0,1)) = .04
        _Gloss ("Tightness", Float) = 20
        _Line ("Cold line", Float) = 1
        _Twist ("Twisted strands", Float) = 0
        _Direct ("The paint is the colour", Range(0,1)) = 0
        _Sway ("Sway", Float) = 1
        [Toggle(_UVMAP)] _UvMap ("Use uv", Float) = 0
        [Enum(Off,0,Front,1,Back,2)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Rim.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Mean, _MossMean, _Light, _Dark, _Edge, _Moss, _MossDark; float _Scale, _Depth, _Paint, _MossOn, _Wrap, _Spec, _Gloss, _Line, _Twist, _Sway, _Direct;
        CBUFFER_END
        float _RimFaces;
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma shader_feature_local _UVMAP
            TEXTURE2D(_Map); SAMPLER(sampler_Map); TEXTURE2D(_Relief); SAMPLER(sampler_Relief); TEXTURE2D(_MossMap); SAMPLER(sampler_MossMap);
            Mid Vert(In i) { return RimVert(i, _Sway); }
            float4 Tri(TEXTURE2D_PARAM(t, s), float3 p, float3 b) { return SAMPLE_TEXTURE2D(t, s, p.zy) * b.x + SAMPLE_TEXTURE2D(t, s, p.xz) * b.y + SAMPLE_TEXTURE2D(t, s, p.xy) * b.z; }
            half4 Frag(Mid i, bool face : SV_IsFrontFace) : SV_Target
            {
                RimPeek(i.w, i.h.xy); float3 on = normalize(i.on), n = normalize(i.n); if (!face) { n = -n; on = -on; } float3 b = pow(abs(on), 5.); b /= b.x + b.y + b.z; float4 c; float3 bump;
                #ifdef _UVMAP
                float2 uv = i.uv.xy * _Scale; c = SAMPLE_TEXTURE2D_BIAS(_Map, sampler_Map, uv, _Direct * _RimFaces * 5.5); // faces run together for whoever has lost them
                float2 r = UnpackNormal(SAMPLE_TEXTURE2D(_Relief, sampler_Relief, uv)).xy * _Depth;
                float3 dx = ddx(i.w), dy = ddy(i.w); float2 ux = ddx(uv), uy = ddy(uv); float3 px = cross(dy, n), py = cross(n, dx), t = px * ux.x + py * uy.x, q = px * ux.y + py * uy.y; float k = rsqrt(max(1e-12, max(dot(t, t), dot(q, q)))); bump = (t * r.x + q * r.y) * k;
                #else
                float3 p = i.o * _Scale; c = Tri(TEXTURE2D_ARGS(_Map, sampler_Map), p, b); float2 x = UnpackNormal(SAMPLE_TEXTURE2D(_Relief, sampler_Relief, p.zy)).xy, y = UnpackNormal(SAMPLE_TEXTURE2D(_Relief, sampler_Relief, p.xz)).xy, z = UnpackNormal(SAMPLE_TEXTURE2D(_Relief, sampler_Relief, p.xy)).xy;
                bump = TransformObjectToWorldDir((float3(0, x.y, x.x) * b.x + float3(y.x, 0, y.y) * b.y + float3(z.x, z.y, 0) * b.z), false) * _Depth;
                #endif
                float tone = dot(c.rgb, .3333) / max(.02, dot(_Mean.rgb, .3333)), cavity = c.a; float3 tint = lerp(1., c.rgb / max(.02, _Mean.rgb) / max(.2, tone), _Paint);
                float broad = RimNoise(i.o * .45) * .6 + RimNoise(i.o * 1.7) * .4, edge = (i.c.b - .5) * 2.; float v = saturate(tone * .5 + (broad - .5) * .55 + edge * .35);
                float3 a = lerp(_Dark.rgb, _Light.rgb, v) * tint; a = lerp(a, _Edge.rgb * tint, saturate(edge * 1.6 - .12 + (tone - 1.) * .4) * .75); a *= lerp(1., cavity, .55);
                a = lerp(a, c.rgb * _Light.rgb, _Direct);
                if (_Twist > 0) { float s = frac(i.uv.x * 2. + i.uv.y * _Twist), f = sin(s * 3.14159); a *= .35 + .75 * f; bump += n * 0 + (s - .5) * float3(0, -1.1, 0); }
                Clay s1 = (Clay)0; float moss = saturate((i.c.a * _MossOn - .34 + (1. - cavity) * .35 + (broad - .5) * .5) * 3.2) * _MossOn;
                if (_MossOn > 0) { float3 m = SAMPLE_TEXTURE2D(_MossMap, sampler_MossMap, i.w.xz * 1.6 + i.w.y).rgb; float t2 = dot(m, .3333) / max(.02, dot(_MossMean.rgb, .3333)); a = lerp(a, lerp(_MossDark.rgb, _Moss.rgb, saturate(t2 * .55 + (broad - .5) * .9 + edge * .2 + (RimNoise(i.w * 38.) - .5) * .55)) * (.55 + .9 * RimNoise(i.w * float3(90., 45., 90.))), moss); bump += (float3(RimNoise(i.w * 60.), .5, RimNoise(i.w * 60. + 9.)) - .5) * moss * 1.1; }
                s1.n = normalize(n + bump * (1. - moss * .6)); s1.albedo = a; s1.ao = i.c.g; s1.wrap = lerp(_Wrap, .5, moss); s1.spec = _Spec * (1. - moss) * (.4 + tone * .6) * i.c.g; s1.gloss = _Gloss; s1.cold = _Line; s1.through = 0;
                return half4(RimLit(s1, i.w, RimScreen(i.h)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" } ZWrite On ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #pragma vertex ShadowVert
            #pragma fragment Black
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "RimShadow.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" } ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #pragma vertex PeekVert
            #pragma fragment PeekBlack
            #define RIM_PEEK
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "RimShadow.hlsl"
            ENDHLSL
        }
    }
}
