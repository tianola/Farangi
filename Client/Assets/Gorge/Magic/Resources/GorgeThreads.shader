Shader "Gorge/Threads"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off

        // What the lamp catches: only where nothing is in the way.
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Shaders/GorgeThreads.hlsl"

            float4 Frag(ThreadMid i) : SV_Target { return float4(GorgeThreadLight(i, 1.0), 0); }
            ENDHLSL
        }

        // What the echo found: it shows faintly through whatever stands in front.
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZTest Greater
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Shaders/GorgeThreads.hlsl"

            float4 Frag(ThreadMid i) : SV_Target { return float4(GorgeThreadLight(i, 0.0) * 0.55, 0); }
            ENDHLSL
        }
    }
}
