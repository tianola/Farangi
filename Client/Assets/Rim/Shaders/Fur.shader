Shader "Rim/Fur"
{
    Properties
    {
        _Light ("Tip", Color) = (.35,.45,.08,1)
        _Dark ("Root", Color) = (.02,.05,.02,1)
        _Other ("Patches", Color) = (.2,.35,.15,1)
        _Hairs ("Hairs per uv", Float) = 14
        _Thin ("How thin at the tip", Range(0,1)) = .85
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Rim.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Light, _Dark, _Other; float _Hairs, _Thin;
            CBUFFER_END
            Mid Vert(In i) { return RimVert(i, 1); }
            half4 Frag(Mid i) : SV_Target
            {
                float h = i.uv.w; float2 q = i.uv.xy * _Hairs, id = floor(q), f = frac(q) - .5; float r = RimHash(id), r2 = RimHash(id + 17.3); f -= (float2(r2, RimHash(id + 5.1)) - .5) * .45; float tall = .35 + .65 * r;
                clip(step(h, tall * 1.02) - .5); clip((1. - h / tall * _Thin) * .56 - length(f));
                float broad = RimNoise(i.w * 1.7); float3 tip = lerp(_Light.rgb, _Other.rgb, saturate(broad * 1.6 - .4 + (i.c.a - .5) * .6)); Clay s = (Clay)0; s.albedo = lerp(_Dark.rgb, tip, h * (.65 + .5 * r2)); s.n = normalize(i.n + float3(f.x, 0, f.y) * .5); s.ao = i.c.g * lerp(.35, 1., h); s.wrap = .55; s.through = .5 * h; s.cold = .9 * h; return half4(RimLit(s, i.w, RimScreen(i.h)), 1);
            }
            ENDHLSL
        }
    }
}
