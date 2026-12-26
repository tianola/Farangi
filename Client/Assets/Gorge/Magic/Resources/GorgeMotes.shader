Shader "Gorge/Motes"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Shaders/GorgeMotes.hlsl"

            int _GorgeMotesEach;
            struct Mid { float4 h : SV_Position; float2 q : TEXCOORD0; float3 light : TEXCOORD1; };

            Mid Vert(uint id : SV_VertexID)
            {
                Mid o;
                int mote = id / 6, corner = id % 6, each = max(_GorgeMotesEach, 1);
                float size; float3 light;
                float3 at = GorgeMote(mote / each, mote % each, size, light);
                float2 q = float2(corner == 1 || corner == 2 || corner == 4 ? 1.0 : -1.0, corner == 2 || corner == 4 || corner == 5 ? 1.0 : -1.0);
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                o.h = TransformWorldToHClip(at + (right * q.x + up * q.y) * size);
                o.q = q; o.light = light;
                return o;
            }

            float4 Frag(Mid i) : SV_Target
            {
                float soft = saturate(1.0 - dot(i.q, i.q));
                return float4(i.light * soft * soft * 1.6, 0);
            }
            ENDHLSL
        }
    }
}
