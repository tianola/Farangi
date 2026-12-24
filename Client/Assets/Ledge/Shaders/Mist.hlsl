#ifndef LEDGE_MIST
#define LEDGE_MIST
float4 _MistNear, _MistFar, _MistShape; // shape: density, density at the bottom, height of the bottom, how fast it thins out
float4 _MistLamps[32]; float4 _MistLampColours[32]; float _MistLampCount;
float MistNoise(float3 p)
{
    float3 i = floor(p), f = frac(p); f = f * f * (3. - 2. * f); float4 r = 0; float2 e = float2(0, 1);
    #define HH(q) frac(sin(dot(q, float3(127.1, 311.7, 74.7))) * 43758.5453)
    return lerp(lerp(lerp(HH(i), HH(i + e.yxx), f.x), lerp(HH(i + e.xyx), HH(i + e.yyx), f.x), f.y), lerp(lerp(HH(i + e.xxy), HH(i + e.yxy), f.x), lerp(HH(i + e.xyy), HH(i + e.yyy), f.x), f.y), f.z);
}
float MistDepth(float3 o, float3 d, float l, float t)
{
    float k = _MistShape.w, h = exp(-(o.y - _MistShape.z) * k), y = d.y * k; float low = abs(y) < 1e-4 ? l : (1. - exp(-y * l)) / y; float s = _MistShape.x * l + _MistShape.y * h * min(low, 1e4);
    float bank = 0; [loop] for (int i = 0; i < 4; i++) { float q = 9. + 11. * i; if (q < l) { float3 p = (o + d * q) * float3(.055, .13, .055) + float3(t * .035, -t * .006, t * .012); bank += smoothstep(.42, .85, MistNoise(p) * .65 + MistNoise(p * 2.3) * .35) * saturate((l - q) * .2); } }
    return s + bank * .042;
}
float3 MistColour(float3 d) { return lerp(_MistFar.rgb, _MistNear.rgb, saturate(d.y * 1.4 + .35)); }
float3 MistLamps(float3 o, float3 d, float l)
{
    float3 sum = 0; [loop] for (int i = 0; i < (int)_MistLampCount; i++) { float3 q = o - _MistLamps[i].xyz; float b = dot(d, q), s = 1. / sqrt(max(1e-4, dot(q, q) - b * b)); sum += _MistLampColours[i].rgb * (s * (atan((l + b) * s) - atan(b * s))); } return sum;
}
#endif
