#ifndef RIM_AIR
#define RIM_AIR
// Thick air: it is denser below, drifts in banks, is lit by the moon from the front and by the deep from under.
float4 _AirMoon, _AirSky, _AirDeep, _AirViolet, _AirShape, _AirSun; // shape: density, density below, where below starts, how fast it thins. sun: direction to the moon, w: time
float4 _AirLamps[28], _AirLampColours[28]; float _AirLampCount;
#include "Lattice.hlsl"
#define AirNoise RimLattice
float4 AirAlong(float3 o, float3 d, float l, float grain)
{
    float3 sum = 0; float through = 1.; const int N = 14; float a = 0.; float face = saturate(dot(d, _AirSun.xyz)); float shine = .22 + .9 * pow(face, 5.) + 1.8 * pow(face, 40.);
    [loop] for (int i = 0; i < N; i++)
    {
        float b = l * pow((i + 1.) / N, 1.7), s = b - a; float3 p = o + d * (a + s * grain); a = b; float t = _AirSun.w; float3 q = p * float3(.085, .17, .085) + float3(t * .035, -t * .012, t * .02); float n = AirNoise(q) * .65 + AirNoise(q * 2.7) * .35;
        float low = exp(-(p.y - _AirShape.z) * _AirShape.w), dens = (_AirShape.x * smoothstep(1., 9., length(p - o)) + _AirShape.y * min(low, 9.)) * (.25 + 1.5 * smoothstep(.28, .72, n)); float k = exp(-dens * s);
        float depth = saturate((-p.y - 3.) / 22.); float violet = smoothstep(.45, .75, AirNoise(p * float3(.06, .05, .06) + 7.3)); float3 c = lerp(_AirSky.rgb, lerp(_AirDeep.rgb, _AirViolet.rgb, violet), depth) + _AirMoon.rgb * shine * saturate((p.y + 14.) / 18.) * (.5 + n); sum += through * (1. - k) * c; through *= k;
    }
    return float4(sum, through);
}
// A flat sea of fog between two heights: nothing on top of it is hidden, everything under it is.
#define SEA_TOP -168.55
#define SEA_LOW -181.
float4 _AirSea; // colour, a: thickness per metre
float4 AirSea(float3 o, float3 d, float l, out float reach) // reach: how far the eye gets before the fog has closed
{
    reach = l;     if (_AirSea.a <= 0.) return float4(0, 0, 0, 1); float slope = abs(d.y) < 1e-4 ? 1e-4 : d.y, t = _AirSun.w; float first = clamp((SEA_TOP - o.y) / slope, 0., l); float3 at = o + d * first; float swell = (AirNoise(float3(at.x * .16 + t * .05, 3.1, at.z * .22 - t * .03)) - .5) * 1.1 + (AirNoise(float3(at.x * .7 - t * .09, 8.7, at.z * .9)) - .5) * .3;
    float a = (SEA_TOP + swell * smoothstep(1., 7., first) - o.y) / slope, b = (SEA_LOW - o.y) / slope; float from = max(0., min(a, b)), to = min(l, max(a, b)); float k = exp(-max(0., to - from) * _AirSea.a); if (to > from) reach = min(l, from + 4. / _AirSea.a); float lit = .72 + .55 * saturate(swell + .5) * smoothstep(-.02, -.3, d.y) + .25 * saturate(swell); return float4(_AirSea.rgb * lit * (1. - k), k);
}
// A quick stand-in for the arctangent; nobody can tell inside a soft glow.
float2 AirArc(float2 x) { float2 a = abs(x), k = a / (1. + a), r = k * (1. + k * .5708); return sign(x) * min(r, 1.5708); }
float3 AirLamps(float3 o, float3 d, float l)
{
    float3 sum = 0; [loop] for (int i = 0; i < (int)_AirLampCount; i++) { float3 q = o - _AirLamps[i].xyz; float b = dot(d, q), s = 1. / sqrt(max(.004, dot(q, q) - b * b)); float2 k = AirArc(float2((l + b) * s, b * s)); sum += _AirLampColours[i].rgb * (s * (k.x - k.y)); } return sum;
}
#endif
