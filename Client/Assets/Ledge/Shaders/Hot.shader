// Charcoal that breathes. _Heat goes from 0 (cold) to 1.
Shader "Ledge/Embers"
{
    Properties { _Heat("Heat", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Mist.hlsl"
        CBUFFER_START(UnityPerMaterial) float _Heat; CBUFFER_END float4 _LedgeTown;
        struct A { float4 p : POSITION; float3 n : NORMAL; }; struct F { float4 c : SV_POSITION; float3 n : TEXCOORD0; float3 o : TEXCOORD1; };
        F Vert(A v) { F o; o.o = v.p.xyz; o.c = TransformObjectToHClip(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n); return o; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(F i) : SV_Target
            {
                float t = _LedgeTown.y; float n = MistNoise(i.o * 150. + float3(0, t * .10, 0)), m = MistNoise(i.o * 34. + float3(t * .16, 0, -t * .11)), g = MistNoise(i.o * 420.); float3 N = normalize(i.n); float up = saturate(N.y);
                float3 coal = lerp(float3(.018, .017, .018), float3(.40, .38, .36), smoothstep(.46, .72, n * .6 + g * .4) * up * (.25 + .75 * _Heat)); float hot = saturate(_Heat * 1.35 - .15) * smoothstep(.36, .92, m * .72 + (1. - up) * .40 + n * .12);
                float3 fire = lerp(float3(1.1, .06, .008), float3(2.2, .62, .12), smoothstep(.3, .9, hot)) * hot * 2.6; return half4(coal * (SampleSH(N) + .04) + fire, 1);
            }
            ENDHLSL
        }
        Pass { Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(F i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL }
    }
}
