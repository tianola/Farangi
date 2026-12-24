// The top of the liquid in the pot or the cup. x water, y coffee stirred in, z foam, w boiling.
Shader "Ledge/Coffee"
{
    Properties { _Mix("Mix", Vector) = (1,1,0,0) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Mist.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Mix; CBUFFER_END float4 _LedgeTown;
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; }; struct F { float4 c : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
            F Vert(A v) { F o; float r = length(v.uv * 2. - 1.); o.w = TransformObjectToWorld(v.p.xyz) + float3(0, .010 * _Mix.z * (1. - r * r), 0); o.c = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv * 2. - 1.; return o; }
            float2 Cell(float2 p) { float2 g = floor(p), f = p - g; float a = 9, k = 0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 o = float2(x, y); float2 h = frac(sin(float2(dot(g + o, float2(127.1, 311.7)), dot(g + o, float2(269.5, 183.3)))) * 43758.5); float d = length(o + h - f); if (d < a) { a = d; k = h.x; } } return float2(a, k); }
            half4 Frag(F i) : SV_Target
            {
                float t = _LedgeTown.y, r = length(i.uv); float2 q = i.uv; float turn = t * .35 * _Mix.w + r * 1.6; q = float2(q.x * cos(turn) - q.y * sin(turn), q.x * sin(turn) + q.y * cos(turn));
                float2 c = Cell(q * 13. + t * .25 * _Mix.w), c2 = Cell(q * 29. - t * .4 * _Mix.w); float swirl = MistNoise(float3(q * 3.4, t * .1)) * .6 + MistNoise(float3(q * 9., t * .2)) * .4;
                float3 water = float3(.10, .11, .11), dark = float3(.020, .009, .005), foam = lerp(float3(.21, .105, .045), float3(.50, .31, .16), swirl); float bubble = smoothstep(.10, .42, c.x) * .55 + smoothstep(.12, .40, c2.x) * .45; foam *= .55 + .65 * bubble;
                float cover = saturate(_Mix.z * 1.25 + smoothstep(.62, .98, r + (swirl - .5) * .35) * saturate(_Mix.y * 2.) * .9); float3 col = lerp(lerp(water, dark, saturate(_Mix.y)), foam, cover * saturate(_Mix.y * 3.));
                float3 N = normalize(i.n + float3(ddx(bubble), 0, ddy(bubble)) * -.0 + float3(q.x, 0, q.y) * .12 * _Mix.z), V = normalize(_WorldSpaceCameraPos - i.w); float3 light = SampleSH(N), shine = 0;
                InputData inputData = (InputData)0; inputData.positionWS = i.w; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.c);
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.w); light += l.color * l.distanceAttenuation * saturate(dot(N, l.direction)) / 3.14; shine += l.color * l.distanceAttenuation * pow(saturate(dot(N, normalize(l.direction + V))), 90.) * 2.;
                LIGHT_LOOP_END
                #endif
                float fres = .03 + .97 * pow(1. - saturate(dot(N, V)), 5.); light = light / (1. + .55 * Luminance(light)); return half4(col * light + (SampleSH(reflect(-V, N)) * fres + shine * .3) * (1. - cover * .75), 1);
            }
            ENDHLSL
        }
        Pass { Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; }; struct F { float4 c : SV_POSITION; float3 n : TEXCOORD0; };
            F Vert(A v) { F o; o.c = TransformObjectToHClip(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n); return o; }
            half4 Frag(F i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL }
    }
}
