// Shadow and depth passes, shared by everything solid.
float3 _LightDirection;
struct Dark { float4 h : SV_POSITION; };
Dark ShadowVert(In i) { Dark o; UNITY_SETUP_INSTANCE_ID(i); float own; float3 q = RimPlace(i, own), w = RimSway(q, i.c.r * _Sway, frac(i.e.x + own)), n = TransformObjectToWorldNormal(i.n); o.h = TransformWorldToHClip(ApplyShadowBias(w, n, _LightDirection)); 
    #if UNITY_REVERSED_Z
    o.h.z = min(o.h.z, UNITY_NEAR_CLIP_VALUE);
    #else
    o.h.z = max(o.h.z, UNITY_NEAR_CLIP_VALUE);
    #endif
    return o; }
Dark DepthVert(In i) { Dark o; UNITY_SETUP_INSTANCE_ID(i); float own; float3 q = RimPlace(i, own); o.h = TransformWorldToHClip(RimSway(q, i.c.r * _Sway, frac(i.e.x + own))); return o; }
half4 Black(Dark i) : SV_Target { return 0; }
#ifdef RIM_PEEK
struct Peeked { float4 h : SV_POSITION; float3 w : TEXCOORD0; };
Peeked PeekVert(In i) { Peeked o; UNITY_SETUP_INSTANCE_ID(i); float own; float3 q = RimPlace(i, own); o.w = RimSway(q, i.c.r * _Sway, frac(i.e.x + own)); o.h = TransformWorldToHClip(o.w); return o; }
half4 PeekBlack(Peeked i) : SV_Target { RimPeek(i.w, i.h.xy); return 0; }
#endif
