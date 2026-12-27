// Glass with a flame behind it. Lit 0 is a dead lamp: dirty glass.
Shader "Star/Glow"
{
    Properties { [HDR] _Hot ("Flame", Color) = (6,3.6,1.5,1) [HDR] _Warm ("Glass", Color) = (1.6,.62,.16,1) _Dead ("Dead glass", Color) = (.06,.07,.07,1) _Lit ("Lit", Range(0,1)) = 1 _Core ("How narrow the flame is", Float) = 5 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Star.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Hot, _Warm, _Dead; float _Lit, _Core;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; }; struct B { float4 h : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
            B Vert(A i) { B o; o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.h = TransformWorldToHClip(o.w); return o; }
            half4 Frag(B i) : SV_Target { float3 v = normalize(_WorldSpaceCameraPos - i.w); float k = abs(dot(normalize(i.n), v)); float f = pow(k, _Core); if (_StarStyle > .5) f = _StarStyle < 1.5 ? smoothstep(.45, .5, f) : lerp(f, smoothstep(.35, .55, f), .6); float3 dead = _Dead.rgb * (.4 + StarAround(reflect(-v, normalize(i.n))) * 3.) + pow(1. - k, 3.) * _RimBack.rgb * .3; return half4(lerp(dead, lerp(_Warm.rgb, _Hot.rgb, f), _Lit), 1); }
            ENDHLSL
        }
        UsePass "Star/Body/DEPTHONLY"
    }
}
