#ifndef GORGE_THREADS_INCLUDED
#define GORGE_THREADS_INCLUDED
// A thread of a lost thing: a thin curved ribbon made from its two ends alone. It moves with the same air and ripples as the plants.
#include "RimField.hlsl"

#define GORGE_THREADS 16
#define GORGE_THREAD_PARTS 14

float4 _GorgeThreadFrom[GORGE_THREADS]; // where, how clearly the lamp catches it
float4 _GorgeThreadTo[GORGE_THREADS];   // where it leans, the echo in it

struct ThreadMid { float4 h : SV_Position; float3 q : TEXCOORD0; float2 lit : TEXCOORD1; };

float3 GorgeThreadPoint(int thread, float t)
{
    float3 a = _GorgeThreadFrom[thread].xyz, b = _GorgeThreadTo[thread].xyz;
    float echo = _GorgeThreadTo[thread].w, seed = frac(dot(a, float3(0.137, 0.291, 0.433)));
    float3 p = lerp(a, b, t);
    p.x += sin(t * 3.14159265) * 0.18 * sin(seed * 40.0);  // no two hang alike
    p.z += sin(t * 3.14159265) * 0.18 * cos(seed * 40.0);
    p = RimFieldSway(p, t * 0.7, seed);
    float time = _GorgeWind.y;
    p.x += sin(t * 47.0 - time * 33.0) * 0.06 * echo * sin(t * 3.14159265); // the echo runs along it
    p.z += sin(t * 39.0 - time * 29.0) * 0.06 * echo * sin(t * 3.14159265);
    return p;
}

ThreadMid Vert(uint id : SV_VertexID)
{
    ThreadMid o;
    int part = id / 6, corner = id % 6, thread = min(part / GORGE_THREAD_PARTS, GORGE_THREADS - 1);
    part = part % GORGE_THREAD_PARTS;
    float end = corner == 1 || corner == 2 || corner == 4 ? 1.0 : 0.0, side = corner == 2 || corner == 4 || corner == 5 ? 1.0 : -1.0;
    float t = (part + end) / GORGE_THREAD_PARTS, step = 1.0 / GORGE_THREAD_PARTS;
    float3 p = GorgeThreadPoint(thread, t);
    float3 along = GorgeThreadPoint(thread, min(t + step * 0.5, 1.0)) - GorgeThreadPoint(thread, max(t - step * 0.5, 0.0));
    float3 toEye = _WorldSpaceCameraPos - p;
    float3 wide = normalize(cross(along, toEye) + float3(1e-5, 0, 0));
    float echo = _GorgeThreadTo[thread].w;
    float half_ = max(0.004 + 0.05 * echo, length(toEye) * 0.0008); // never thinner than about a pixel
    o.h = TransformWorldToHClip(p + wide * side * half_);
    o.q = float3(side, t, thread);
    o.lit = float2(_GorgeThreadFrom[thread].w, echo);
    return o;
}

// lamp: 1 for what is in plain sight, 0 for what shows through a wall.
float3 GorgeThreadLight(ThreadMid i, float lamp)
{
    float across = saturate(1.0 - i.q.x * i.q.x), tip = saturate(1.0 - i.q.y) * 0.8 + 0.2;
    float glint = pow(saturate(sin(i.q.y * 9.0 - _GorgeWind.y * 1.7 + i.q.z * 2.3)), 12.0); // a slow glint climbs it
    float3 faint = float3(0.62, 0.66, 0.72) * (0.10 + 0.55 * glint) * i.lit.x * lamp;
    float x = abs(i.q.x), core = pow(saturate(1.0 - x), 6.0), halo = across * across;
    float bead = pow(saturate(sin(i.q.y * 16.0 - _GorgeWind.y * 11.0)), 6.0); // the answer climbs it in beads
    float3 echo = float3(0.36, 0.80, 0.74) * i.lit.y * (core * (1.6 + 3.0 * bead) + halo * (0.12 + 0.5 * bead));
    return (faint * across + echo) * tip;
}
#endif
