#ifndef STAR_COMMON
#define STAR_COMMON
#include "../../Rim/Shaders/Rim.hlsl"
// One set of paint, three ways to light it. 0 painted: soft light, relief, shine. 1 cartoon: flat colour, two steps of light, black ink. 2 storybook: the paint stays, light breaks along brush strokes, ink takes the colour of what it goes around.
float _StarStyle;
struct Coat { float3 albedo, n, gn, glow; float rough, metal, ao, thin, brush; };
float StarSteps(float x, float brush)
{
    if (_StarStyle < .5) return x;
    if (_StarStyle < 1.5) return smoothstep(.30, .33, x) * .55 + smoothstep(.62, .65, x) * .45;
    float k = x + (brush - .5) * .34; return lerp(smoothstep(.16, .27, k) * .42 + smoothstep(.46, .56, k) * .33 + smoothstep(.76, .84, k) * .25, x, .22);
}
// The reach of a lamp in rings: a drawing has no slow fall of light
float StarReach(float a, float brush)
{
    if (_StarStyle < .5) return a; float l = log2(max(a, 1e-4)) + (_StarStyle > 1.5 ? (brush - .5) * 1.1 : 0.), f = floor(l), r = l - f, w = _StarStyle < 1.5 ? .06 : .22; float s = exp2(f + smoothstep(.5 - w, .5 + w, r)); return _StarStyle < 1.5 ? s * smoothstep(.012, .02, a) : lerp(s, a, .35);
}
float3 StarShine(Coat s, float3 v, float3 l, float nl)
{
    float3 h = normalize(l + v); float nh = saturate(dot(s.n, h)); float3 f0 = lerp(.04, s.albedo, s.metal);
    if (_StarStyle > .5 && _StarStyle < 1.5) return f0 * smoothstep(.955, .965, nh + (1. - s.rough) * .02) * (s.metal > .5 ? 9. : (1. - s.rough) * 4.) * step(0., nl);
    float a = max(.02, s.rough * s.rough), d = nh * nh * (a * a - 1.) + 1.; float g = a * a / (3.14159 * d * d + 1e-5); float3 f = f0 + (1. - f0) * pow(1. - saturate(dot(v, h)), 5.); float3 c = min(f * g * .25 / max(.15, dot(v, s.n) * .5 + .5), 14.) * saturate(nl);
    return _StarStyle > 1.5 ? lerp(c, f0 * smoothstep(.25, .45, g * .08 + (s.brush - .5) * .3) * (1.2 + 5. * s.metal) * saturate(nl * 5.), .55) : c;
}
float3 StarAround(float3 d) { return lerp(lerp(_RimSide.rgb, _RimDeep.rgb, saturate(-d.y)), _RimSky.rgb, saturate(d.y * .8 + .2)); }
float3 StarLit(Coat s, float3 w, float2 screen)
{
    float3 v = normalize(_WorldSpaceCameraPos - w); InputData inputData = (InputData)0; inputData.positionWS = w; inputData.normalWS = s.n; inputData.viewDirectionWS = v; inputData.normalizedScreenSpaceUV = screen; float3 matt = s.albedo * (1. - s.metal); float ao = _StarStyle > .5 && _StarStyle < 1.5 ? 1. : s.ao;
    float3 dome = StarAround(_StarStyle > .5 && _StarStyle < 1.5 ? float3(0, .3, 0) : s.n); float3 sum = dome * matt * ao * ao * (_StarStyle > .5 ? 1.25 : 1.) + StarAround(reflect(-v, s.n)) * lerp(.04, s.albedo, s.metal) * ao * (1.6 - s.rough) * (s.metal * 1.6 + .5);
    Light m = GetMainLight(TransformWorldToShadowCoord(w), w, half4(1, 1, 1, 1)); float wrap = .22 + s.thin * .5, nl = dot(s.n, m.direction), sh = m.shadowAttenuation; if (_StarStyle > .5) sh = smoothstep(.35, .65, sh + (_StarStyle > 1.5 ? (s.brush - .5) * .3 : 0.));
    float lit = StarSteps(saturate((nl + wrap) / (1. + wrap)) * lerp(sh, 1., .0), s.brush); sum += m.color * (matt * lit * sh * lerp(.45, 1., ao) + StarShine(s, v, m.direction, nl) * sh); sum += m.color * matt * s.thin * pow(saturate(dot(-v, m.direction) * .5 + .5), 3.) * 1.2 * lerp(.25, 1., sh);
    float edge = 1. - saturate(dot(s.n, v)); edge = _StarStyle < .5 ? pow(edge, 3.2) : smoothstep(.66, _StarStyle < 1.5 ? .69 : .80, edge + (_StarStyle > 1.5 ? (s.brush - .5) * .25 : 0.)) * .55; sum += _RimBack.rgb * edge * s.ao * saturate(dot(s.n, normalize(m.direction + float3(0, .5, 0))) * .7 + .4) * lerp(.35, 1., sh) * (.35 + s.albedo);
    #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
    uint count = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(count)
        float3 far = _AdditionalLightsPosition[lightIndex].xyz - w; [branch] if (dot(far, far) * _AdditionalLightsAttenuation[lightIndex].x < .92)
        {
            Light l = GetAdditionalLight(lightIndex, w, half4(1, 1, 1, 1)); float q = dot(s.n, l.direction), a = l.distanceAttenuation; a = StarReach(a / (1. + .30 * a), s.brush); float dark = l.shadowAttenuation; if (_StarStyle > .5) dark = smoothstep(.35, .65, dark);
            float w2 = wrap * .8, x = StarSteps(saturate((q + w2) / (1. + w2)), s.brush); float3 through = s.thin * saturate(-q + .2) * .6 * lerp(1., float3(1., .35, .20), s.thin); sum += l.color * a * dark * (matt * (x + through) * lerp(.55, 1., ao) + StarShine(s, v, l.direction, q));
        }
    LIGHT_LOOP_END
    #endif
    return sum + s.glow;
}
float3 StarVivid(float3 c, float k) { float g = dot(c, float3(.3, .59, .11)); return max(0., g + (c - g) * k); }
#endif
