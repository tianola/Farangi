Shader "Rim/Sky"
{
    // A painted backcloth: strokes of teal, a few pin-prick stars, brighter around the moon.
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Air.hlsl"
            float4 _RimDay; struct B { float4 h : SV_POSITION; float3 d : TEXCOORD0; };
            B Vert(float4 p : POSITION) { B o; o.h = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            half4 Frag(B i) : SV_Target
            {
                float3 d = normalize(i.d); float near = saturate(dot(d, _AirSun.xyz)); float strokes = AirNoise(d * float3(9, 26, 9) + AirNoise(d * 4.) * 3.); float3 c = lerp(float3(.012, .040, .050), float3(.05, .15, .16), pow(near, 6.)) * (.7 + .6 * strokes);
                c += _RimDay.rgb * (.35 + .65 * pow(1. - saturate(abs(d.y)), 3.)) * (.75 + .5 * strokes); float3 g = d * 85.; float s = AirHash(floor(g)); float3 f = frac(g) - .5; c += step(.988, s) * smoothstep(.22, .0, length(f)) * float3(.5, .75, .7) * (.6 + .4 * sin(_AirSun.w * 2. + s * 900.)) * saturate(d.y * 3.) * (1. - _RimDay.a); return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
