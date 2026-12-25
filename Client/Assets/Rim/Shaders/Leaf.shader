Shader "Rim/Leaf"
{
    Properties
    {
        _Light ("Tip", Color) = (.3,.5,.1,1)
        _Dark ("Base", Color) = (.03,.1,.05,1)
        _Other ("Second kind", Color) = (.1,.3,.2,1)
        _Dry ("Dry", Color) = (.4,.25,.05,1)
        _DryOn ("Dry ones", Range(0,1)) = .08
        _Vein ("Vein", Range(0,1)) = .5
        _Through ("Light comes through", Range(0,2)) = .8
        _Wrap ("Wrap", Range(0,1)) = .45
        _Spec ("Shine", Range(0,1)) = .10
        _Gloss ("Tightness", Float) = 24
        _Line ("Cold line", Float) = .7
        _Sway ("Sway", Float) = 1
        [Enum(Off,0,Front,1,Back,2)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Rim.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Light, _Dark, _Other, _Dry; float _DryOn, _Vein, _Through, _Wrap, _Spec, _Gloss, _Line, _Sway;
        CBUFFER_END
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
            Mid Vert(In i) { return RimVert(i, _Sway); }
            half4 Frag(Mid i, bool face : SV_IsFrontFace) : SV_Target
            {
                clip(length(i.w - _WorldSpaceCameraPos) - .55 - .85 * InterleavedGradientNoise(i.h.xy, 0)); // a leaf against the lens thins out
                float3 n = normalize(i.n); if (!face) n = -n; float seed = frac(i.uv.z * 7.13), tip = i.c.b; float2 uv = i.uv.xy; float side = abs(uv.x - .5) * 2.; float broad = RimNoise(i.w * 1.3), fine = RimNoise(i.w * 26.);
                float3 lit = lerp(_Light.rgb, _Other.rgb, saturate(seed * 1.3 - .35 + (broad - .5) * .8)); float3 a = lerp(_Dark.rgb, lit, saturate(tip * .85 + (broad - .5) * .5 + (fine - .5) * .22 + .08));
                float net = RimNoise(float3(uv.x * 9., uv.y * 16., i.uv.z * 30.)); a *= .72 + .5 * net * _Vein + .28 * (1. - _Vein); a = lerp(a, _Dry.rgb * .55, smoothstep(.70, .86, RimNoise(float3(uv * 5., i.uv.z * 50.))) * smoothstep(.45, 1., side) * _Vein * .7); float cells = RimNoise(float3(uv.x * 26., uv.y * 34. - side * 6., i.uv.z * 9.)); a *= lerp(1., .78 + .46 * smoothstep(.25, .7, cells), _Vein); float ribs = smoothstep(.38, .5, abs(frac(uv.y * 7. - side * 1.6) - .5)) * .30 + smoothstep(.10, .0, side) * .45; a = lerp(a, a * 1.55 + lit * .06, ribs * _Vein); a *= lerp(1., .72, smoothstep(.6, 1., side) * _Vein * fine);
                a = lerp(a, _Dry.rgb * (.5 + tip * .6), step(1. - _DryOn, RimHash(float2(i.uv.z, 3.7))) * saturate(tip * 1.3)); if (!face) a = lerp(a, dot(a, .333) * 1.15, .25);
                Clay s = (Clay)0; s.albedo = a; s.n = n; s.ao = i.c.g; s.wrap = _Wrap; s.spec = _Spec * (.5 + fine) * i.c.g; s.gloss = _Gloss; s.cold = _Line; s.through = _Through * i.c.a; return half4(RimLit(s, i.w, RimScreen(i.h)), 1);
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
            #pragma vertex DepthVert
            #pragma fragment Black
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "RimShadow.hlsl"
            ENDHLSL
        }
    }
}
