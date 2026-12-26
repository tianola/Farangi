#ifndef RIM_FIELD_INCLUDED
#define RIM_FIELD_INCLUDED
// What moves the living things of the gorge: its wind, whoever walks through them, and the ripples of what happened.
// Rim.hlsl calls RimFieldSway only when RimFieldOn() is true, so a scene nobody feeds looks as it did.
#include "GorgeWind.hlsl"

#define GORGE_TOUCHERS 16
#define GORGE_RIPPLES 48
#define GORGE_RISE 0.12

float4 _GorgeTouch[GORGE_TOUCHERS];  // where, how wide
float _GorgeTouchCount;
float4 _GorgeRippleAt[GORGE_RIPPLES];    // where, born
float4 _GorgeRippleShape[GORGE_RIPPLES]; // speed, strength, reach, afterglow
float4 _GorgeRippleKind[GORGE_RIPPLES];  // matter
float _GorgeRippleCount;

bool RimFieldOn() { return _GorgeWind2.w > 0.5; }

// Each kind of matter moves a plant in its own way. away points out from where it began.
float3 GorgeAnswer(float matter, float3 away, float felt, float since, float seed)
{
    float shiver = sin(since * 38.0 + seed * 20.0), slow = sin(since * 9.0 + seed * 3.0);
    float3 side = float3(-away.z, 0.0, away.x), up = float3(0.0, 1.0, 0.0);
    if (matter < 0.5) return -away * felt * 0.20;                                   // light: it leans to it
    if (matter < 1.5) return (away * slow + up * 0.4) * felt * 0.26;                // breath: pushed, and let go
    if (matter < 2.5) return (-away + up * 0.5) * felt * 0.18;                      // colour: it reaches for it
    if (matter < 3.5) return (side * shiver * 0.6 + away * 0.4) * felt * 0.16;      // sound: a quick shiver
    if (matter < 4.5) return (up * abs(slow) + away * 0.5) * felt * 0.30;           // rhythm: it jumps
    if (matter < 5.5) return (side * cos(since * 5.0) + away * sin(since * 5.0)) * felt * 0.20; // name: it turns round
    return away * felt * 0.34 - up * felt * 0.10;                                   // face: it shrinks back
}

float3 RimFieldSway(float3 w, float sway, float seed)
{
    if (sway <= 0.0) return w;
    float t = _GorgeWind.y;
    float3 air = GorgeWindAt(w);
    float slow = sin(t * 1.15 + dot(w.xz, float2(0.43, 0.32)) + seed * 6.28), quick = sin(t * 4.1 + seed * 40.0 + w.y * 5.0) * 0.30;
    float3 moved = w;
    moved.xz += air.xz * (slow * 0.35 + 0.75 + quick) * sway * 0.11;
    moved.xz += float2(-air.z, air.x) * quick * sway * 0.08;
    moved.y += air.y * sway * 0.04 - sway * sway * length(air.xz) * 0.02 * (1.0 + slow);

    int touchers = min((int)_GorgeTouchCount, GORGE_TOUCHERS);
    for (int i = 0; i < touchers; i++)
    {
        float3 q = w - _GorgeTouch[i].xyz;
        float l = length(q.xz), push = saturate(1.0 - l / max(_GorgeTouch[i].w, 0.001)) * saturate(1.3 - abs(q.y - 0.2)) * saturate(sway * 3.0);
        moved.xz += q.xz / max(l, 0.05) * push * 0.22; moved.y -= push * 0.10;
    }

    int ripples = min((int)_GorgeRippleCount, GORGE_RIPPLES);
    for (int r = 0; r < ripples; r++)
    {
        float3 q = w - _GorgeRippleAt[r].xyz;
        float far = length(q), speed = _GorgeRippleShape[r].x, reach = _GorgeRippleShape[r].z;
        if (far >= reach) continue;
        float since = t - _GorgeRippleAt[r].w - far / speed;
        if (since <= 0.0) continue;
        float rise = saturate(since / GORGE_RISE), fade = saturate(1.0 - (since - GORGE_RISE) / _GorgeRippleShape[r].w);
        float felt = _GorgeRippleShape[r].y * (1.0 - far * far / (reach * reach)) * rise * fade * fade;
        if (felt <= 0.0) continue;
        float3 away = float3(q.x, 0.0, q.z) / max(length(q.xz), 0.05);
        moved += GorgeAnswer(_GorgeRippleKind[r].x, away, felt, since, seed) * saturate(sway * 2.5);
    }
    return moved;
}
#endif
