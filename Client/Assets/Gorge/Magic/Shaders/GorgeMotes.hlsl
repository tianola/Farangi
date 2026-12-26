#ifndef GORGE_MOTES_INCLUDED
#define GORGE_MOTES_INCLUDED
// The dust of the gorge hangs unseen until a ripple passes through it. Each mote comes from its number alone: nothing is kept or simulated.
#include "RimField.hlsl"

float GorgeHash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }

float3 GorgeMoteColour(float matter)
{
    if (matter < 0.5) return float3(1.0, 0.82, 0.45);
    if (matter < 1.5) return float3(0.62, 0.72, 0.78);
    if (matter < 2.5) return float3(0.85, 0.30, 0.42);
    if (matter < 3.5) return float3(0.36, 0.62, 0.60);
    if (matter < 4.5) return float3(0.55, 0.36, 0.78);
    if (matter < 5.5) return float3(0.80, 0.74, 0.60);
    return float3(0.55, 0.60, 0.66);
}

// ripple: which one, mote: its number inside it. Returns the centre of the mote, its half size and its light (0 when nobody has reached it).
float3 GorgeMote(int ripple, int mote, out float size, out float3 light)
{
    float seed = ripple * 977.0 + mote + frac(_GorgeRippleAt[ripple].w) * 311.0;
    float speed = _GorgeRippleShape[ripple].x, reach = _GorgeRippleShape[ripple].z, matter = _GorgeRippleKind[ripple].x;
    float up = GorgeHash(seed) * 2.0 - 1.0, turn = GorgeHash(seed + 1.7) * 6.28318531;
    float3 dir = float3(cos(turn) * sqrt(1.0 - up * up), up * 0.55, sin(turn) * sqrt(1.0 - up * up));
    float3 at = _GorgeRippleAt[ripple].xyz + dir * reach * pow(GorgeHash(seed + 3.1), 0.6);
    float far = length(at - _GorgeRippleAt[ripple].xyz), since = _GorgeWind.y - _GorgeRippleAt[ripple].w - far / max(speed, 0.001);
    size = 0.0; light = float3(0, 0, 0);
    if (since <= 0.0) return at;
    float life = _GorgeRippleShape[ripple].w * (0.6 + GorgeHash(seed + 5.3));
    float rise = saturate(since / GORGE_RISE), fade = saturate(1.0 - (since - GORGE_RISE) / life);
    float felt = _GorgeRippleShape[ripple].y * (1.0 - far * far / (reach * reach)) * rise * fade * fade;
    if (felt <= 0.0) return at;
    // The front throws it outward, it slows down, then the wind takes it.
    at += dir * (1.0 - exp(-since * 4.0)) * 0.35 + GorgeWindAt(at) * since * 0.12;
    if (matter > 3.5 && matter < 4.5) at.y += abs(sin(since * 9.0)) * 0.3 * fade;                                  // rhythm hops
    if (matter > 2.5 && matter < 3.5) at += float3(sin(since * 31.0 + seed), sin(since * 27.0 + seed * 2.0), 0) * 0.025; // sound trembles
    if (matter > 0.5 && matter < 1.5) at.y -= since * 0.08;                                                        // breath settles
    size = (0.012 + 0.028 * GorgeHash(seed + 7.9)) * (0.4 + felt);
    light = GorgeMoteColour(matter) * felt * (0.55 + 0.45 * sin(since * 6.0 + seed));
    return at;
}
#endif
