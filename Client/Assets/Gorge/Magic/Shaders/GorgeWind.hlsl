#ifndef GORGE_WIND_INCLUDED
#define GORGE_WIND_INCLUDED
// The same wind as Shared/Runtime/Gorge/Magic/GorgeWind.cs, for the GPU. No URP includes, so compute shaders may use it too.
// A test compares the numbers here with the C# ones.

#define GORGE_DIR_X 0.8
#define GORGE_DIR_Z 0.6
#define GORGE_VEER 0.35
#define GORGE_VEER_PACE 0.021
#define GORGE_GUST_PACE 6.0
#define GORGE_LONG 0.17
#define GORGE_SHORT 0.41
#define GORGE_BREATH 23.0
#define GORGE_BREATH_DROP 0.025
#define GORGE_BREATH_LIFT 0.22
#define GORGE_DEEP_CALM 0.45
#define GORGE_DEEP 240.0
#define GORGE_ZONES 8

float4 _GorgeWind;   // strength, seconds of the day, phase A, phase B
float4 _GorgeWind2;  // phase C, phase D, how many zones, 1 when the field is fed
float4 _GorgeZoneLow[GORGE_ZONES], _GorgeZoneHigh[GORGE_ZONES], _GorgeZoneAir[GORGE_ZONES]; // air: mul, lift, soft edge

float GorgeGust(float3 p)
{
    float s = p.x * GORGE_DIR_X + p.z * GORGE_DIR_Z - _GorgeWind.y * GORGE_GUST_PACE;
    float g = saturate(0.62 * sin(s * GORGE_LONG + _GorgeWind.w) + 0.38 * sin(s * GORGE_SHORT + _GorgeWind2.x + p.y * 0.05));
    return g * g;
}

// x and z: where the air goes and how hard, y: rising or sinking. 1 is an ordinary breeze.
float3 GorgeWindAt(float3 p)
{
    float time = _GorgeWind.y;
    float angle = atan2(GORGE_DIR_Z, GORGE_DIR_X) + GORGE_VEER * sin(time * GORGE_VEER_PACE + _GorgeWind.z);
    float gust = GorgeGust(p), breath = sin(time * (6.28318531 / GORGE_BREATH) + _GorgeWind2.y + p.y * GORGE_BREATH_DROP);
    float depth = 1.0 + (GORGE_DEEP_CALM - 1.0) * saturate(-p.y / GORGE_DEEP);
    float speed = _GorgeWind.x * depth * (0.55 + 0.9 * gust + 0.2 * breath);
    float lift = breath * GORGE_BREATH_LIFT * _GorgeWind.x * depth;
    int zones = min((int)_GorgeWind2.z, GORGE_ZONES);
    for (int i = 0; i < zones; i++)
    {
        float3 a = p - _GorgeZoneLow[i].xyz, b = _GorgeZoneHigh[i].xyz - p, m = min(a, b);
        float w = saturate(min(m.x, min(m.y, m.z)) / max(_GorgeZoneAir[i].z, 0.001));
        speed *= 1.0 + (_GorgeZoneAir[i].x - 1.0) * w; lift += _GorgeZoneAir[i].y * w;
    }
    return float3(cos(angle) * speed, lift, sin(angle) * speed);
}
#endif
