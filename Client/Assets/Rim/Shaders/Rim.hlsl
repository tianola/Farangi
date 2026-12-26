#ifndef RIM_COMMON
#define RIM_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
// Vertex colour: sway, open air, edge (half is flat), moss. In plants: sway, open air, tip, light that comes through.
float4 _RimSky, _RimSide, _RimDeep, _RimBack; // light from above, from the walls, from below, and the cold line around things
float4 _RimWind;   // direction (x, z), strength, time
float4 _RimTouch;  // the courier: position and how far plants bend away
struct In { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD0; float2 e : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct Mid { float4 h : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 c : COLOR; float4 uv : TEXCOORD2; float3 o : TEXCOORD3; float3 on : TEXCOORD4; };
float RimHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float RimHash3(float3 p) { p = frac(p * .1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
#include "Lattice.hlsl"
#define RimNoise RimLattice
#include "../../Gorge/Magic/Shaders/RimField.hlsl"
float3 RimSway(float3 w, float sway, float seed)
{
    if (RimFieldOn()) w = RimFieldSway(w, sway, seed); // the gorge feeds its own wind and ripples
    else
    {
        float t = _RimWind.w, a = dot(w.xz, float2(.31, .23)), gust = .55 + .45 * sin(t * .43 + a * .6) * sin(t * .27 + 1.7); float2 d = _RimWind.xy;
        float slow = sin(t * 1.15 + a * 1.4 + seed * 6.28), quick = sin(t * 4.1 + seed * 40. + w.y * 5.) * .30;
        w.xz += d * (slow * .6 + .5 + quick) * gust * sway * _RimWind.z * .16; w.y -= sway * sway * gust * _RimWind.z * .03 * (1. + slow); w.xz += float2(-d.y, d.x) * quick * sway * _RimWind.z * .10;
    }
    float3 q = w - _RimTouch.xyz; float l = length(q.xz), push = saturate(1. - l / .75) * saturate(1.3 - abs(q.y - .2)) * saturate(sway * 3.) * _RimTouch.w; w.xz += q.xz / max(l, .05) * push * .22; w.y -= push * .10; return w;
}
float2 _RimGrow; // copies of one shape: how far they reach, and how quickly they sink into the ground on the way there
float3 RimPlace(In i, out float own)
{
    float3 w = TransformObjectToWorld(i.p.xyz); own = 0;
    #ifdef INSTANCING_ON
    float3 o = UNITY_MATRIX_M._m03_m13_m23; own = RimHash(o.xz * 3.7 + o.y); if (_RimGrow.x > 0) w = lerp(o, w, saturate((_RimGrow.x - distance(o, _WorldSpaceCameraPos)) * _RimGrow.y));
    #endif
    return w;
}
Mid RimVert(In i, float sway)
{
    Mid o; UNITY_SETUP_INSTANCE_ID(i); float own; float3 w = RimPlace(i, own); i.e.x = frac(i.e.x + own); w = RimSway(w, i.c.r * sway, i.e.x); o.w = w; o.n = TransformObjectToWorldNormal(i.n); o.h = TransformWorldToHClip(w); o.c = i.c; o.uv = float4(i.uv, i.e); o.o = i.p.xyz; o.on = i.n; return o;
}
struct Clay { float3 albedo, n, glow; float ao, wrap, spec, gloss, through, cold; };
float3 RimLit(Clay s, float3 w, float2 screen)
{
    float3 v = normalize(_WorldSpaceCameraPos - w); InputData inputData = (InputData)0; inputData.positionWS = w; inputData.normalWS = s.n; inputData.viewDirectionWS = v; inputData.normalizedScreenSpaceUV = screen;
    float up = s.n.y; float3 sum = lerp(lerp(_RimSide.rgb, _RimDeep.rgb, saturate(-up)), _RimSky.rgb, saturate(up * .8 + .2)) * s.albedo * s.ao * s.ao;
    Light m = GetMainLight(TransformWorldToShadowCoord(w), w, half4(1, 1, 1, 1)); float nl = dot(s.n, m.direction); float lit = saturate((nl + s.wrap) / (1. + s.wrap)); float sh = m.shadowAttenuation; float open = lerp(.35, 1., s.ao);
    float3 h = normalize(m.direction + v); sum += m.color * (s.albedo * lit * open + s.spec * pow(saturate(dot(s.n, h)), s.gloss) * saturate(nl * 4.)) * sh;
    sum += m.color * s.albedo * s.through * pow(saturate(dot(-v, m.direction) * .5 + .5), 3.) * 1.5 * lerp(.25, 1., sh) * open;
    float edge = pow(1. - saturate(dot(s.n, v)), 3.4); sum += _RimBack.rgb * edge * s.cold * s.ao * saturate(dot(s.n, normalize(m.direction + float3(0, .5, 0))) * .7 + .4) * lerp(.35, 1., sh);
    #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
    uint count = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(count) // a cluster also holds lamps that do not reach this point: those are left before any real work
        float3 far = _AdditionalLightsPosition[lightIndex].xyz - w; [branch] if (dot(far, far) * _AdditionalLightsAttenuation[lightIndex].x < .92) { Light l = GetAdditionalLight(lightIndex, w, half4(1, 1, 1, 1)); float q = dot(s.n, l.direction); float a = l.distanceAttenuation; a = a / (1. + .30 * a) * l.shadowAttenuation; float3 k = normalize(l.direction + v);
        sum += l.color * a * (s.albedo * (saturate((q + s.wrap * .7) / (1. + s.wrap * .7)) + s.through * saturate(-q) * .55) * lerp(.5, 1., s.ao) + s.spec * pow(saturate(dot(s.n, k)), s.gloss) * saturate(q * 4.)); }
    LIGHT_LOOP_END
    #endif
    return sum + s.glow;
}
// Where the player's chest is, and how wide a hole to open in whatever stands between it and the eye. Width 0: none.
float4 _RimPeek;
void RimPeek(float3 w, float2 pixel)
{
    if (_RimPeek.w <= 0) return; float3 e = _WorldSpaceCameraPos, d = _RimPeek.xyz - e; float l = length(d); d /= max(l, .001); float t = dot(w - e, d), away = length(w - e - d * t);
    clip(InterleavedGradientNoise(pixel, 0) - .9 * saturate((_RimPeek.w - away) / (.45 * _RimPeek.w)) * saturate((l - .7 - t) * 4.));
}
float2 RimScreen(float4 h) { return GetNormalizedScreenSpaceUV(h); }
#endif
