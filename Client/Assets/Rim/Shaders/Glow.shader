Shader "Rim/Glow"
{
    Properties
    {
        _Map ("Paint", 2D) = "white" {}
        [HDR] _Core ("Middle", Color) = (3,1.6,.6,1)
        [HDR] _Rim ("Edge", Color) = (1,.3,.05,1)
        [HDR] _Second ("Second kind", Color) = (1,.3,.05,1)
        _Kinds ("Share of the second kind", Range(0,1)) = 0
        _Pane ("Window pane", Float) = 0
        _Flicker ("Flicker", Range(0,1)) = .1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Rim.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Core, _Rim, _Second; float _Kinds, _Pane, _Flicker;
            CBUFFER_END
            TEXTURE2D(_Map); SAMPLER(sampler_Map);
            Mid Vert(In i) { return RimVert(i, 1); }
            half4 Frag(Mid i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.w); float f = pow(abs(dot(normalize(i.n), v)), 1.4), seed = i.uv.z, t = _RimWind.w; float beat = 1. - _Flicker * (.5 + .5 * sin(t * (2.1 + seed * 3.) + seed * 40.)) * (.6 + .4 * sin(t * 11. + seed * 9.));
                float3 map = SAMPLE_TEXTURE2D(_Map, sampler_Map, i.uv.xy).rgb, c;
                if (_Pane > .5 && i.uv.w < .5) { float2 q = i.uv.xy; float curtain = smoothstep(.34, .10, abs(q.x - .5) * -1. + .5) * (.6 + .4 * sin(q.x * 60. + seed * 9.)); float grime = RimNoise(float3(q * 9., seed * 9.)); float low = 1. - q.y; c = lerp(_Rim.rgb, _Core.rgb, saturate(.25 + low * .55 + (grime - .5) * .7)) * (1. - curtain * .55) * (.55 + .45 * smoothstep(0, .2, q.y)); }
                else { float3 k = seed < _Kinds ? _Second.rgb : _Core.rgb; c = lerp(seed < _Kinds ? _Second.rgb * .45 : _Rim.rgb, k, f) * map; }
                return half4(c * beat, 1);
            }
            ENDHLSL
        }
    }
}
