// A wet eye: the iris lies under the surface, the lid throws a shadow on it, and there is always one light in it.
Shader "Star/Eye"
{
    Properties { _Iris ("Iris", Color) = (.16,.36,.36,1) _IrisDeep ("Iris at the rim", Color) = (.02,.07,.09,1) _White ("White", Color) = (.72,.66,.58,1) _Size ("Iris size", Float) = .60 _Pupil ("Pupil", Range(0,1)) = .42 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #include "Star.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Iris, _IrisDeep, _White; float _Size, _Pupil;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; }; struct B { float4 h : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
            B Vert(A i) { B o; o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv * 2. - 1.; o.h = TransformWorldToHClip(o.w); return o; }
            half4 Frag(B i) : SV_Target
            {
                Coat s = (Coat)0; s.n = s.gn = normalize(i.n); float r = length(i.uv) / _Size, a = atan2(i.uv.y, i.uv.x), aa = fwidth(r) * 1.2, flat = _StarStyle > .5 && _StarStyle < 1.5 ? 1. : 0.;
                float streak = RimNoise(float3(cos(a) * 5., sin(a) * 5., r * 1.3)) * .7 + RimNoise(float3(cos(a) * 14., sin(a) * 14., r * 2.)) * .5; float3 iris = lerp(_Iris.rgb * (flat ? 1.2 : .55 + streak), _IrisDeep.rgb, smoothstep(.62, .98, r)) ; iris += _Iris.rgb * smoothstep(.75, .1, r) * saturate(-i.uv.y / _Size + .35) * 1.3; iris = lerp(iris, 0.004, 1. - smoothstep(_Pupil - .03 - aa, _Pupil + .03 + aa, r));
                float3 white = _White.rgb * (1. - .35 * smoothstep(1., 2.1, r)) * lerp(1., float3(1., .72, .66), smoothstep(1.2, 1.7, r)); float in_ = 1. - smoothstep(1. - .05 - aa, 1. + .03 + aa, r); s.albedo = lerp(white, iris, in_); s.albedo *= 1. - .55 * smoothstep(.10, .75, i.uv.y); s.rough = .9; s.ao = .9; s.thin = .3; s.brush = .5;
                float2 g = i.uv - float2(-.20, .20) * _Size * 1.4; float gl = 1. - smoothstep(.13 - fwidth(g.x), .13 + fwidth(g.x) * 2., length(g * float2(1., .85)) / _Size * .8); g = i.uv - float2(.22, -.26) * _Size; gl += .35 * (1. - smoothstep(.05, .10, length(g))); float3 c = StarLit(s, i.w, RimScreen(i.h)); float lum = dot(c, .33) + dot(_RimSky.rgb, .33); s.albedo = 1.; s.rough = .15; return half4(c + gl * float3(1., .93, .82) * (.35 + saturate(lum * 6.)) * .9, 1);
            }
            ENDHLSL
        }
        UsePass "Star/Body/DEPTHONLY"
    }
}
