// Shadow and depth passes, shared by everything solid.
float3 _LightDirection;
struct Dark { float4 h : SV_POSITION; };
Dark ShadowVert(In i) { Dark o; UNITY_SETUP_INSTANCE_ID(i); float3 w = RimSway(TransformObjectToWorld(i.p.xyz), i.c.r * _Sway, i.e.x), n = TransformObjectToWorldNormal(i.n); o.h = TransformWorldToHClip(ApplyShadowBias(w, n, _LightDirection)); 
    #if UNITY_REVERSED_Z
    o.h.z = min(o.h.z, UNITY_NEAR_CLIP_VALUE);
    #else
    o.h.z = max(o.h.z, UNITY_NEAR_CLIP_VALUE);
    #endif
    return o; }
Dark DepthVert(In i) { Dark o; UNITY_SETUP_INSTANCE_ID(i); o.h = TransformWorldToHClip(RimSway(TransformObjectToWorld(i.p.xyz), i.c.r * _Sway, i.e.x)); return o; }
half4 Black(Dark i) : SV_Target { return 0; }
