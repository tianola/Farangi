// A window with a room behind it that has no geometry: walls, a lamp, furniture, curtains and sometimes somebody.
Shader "Ledge/Room"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
        struct F { float4 c : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
        F Vert(A v) { F o; o.w = TransformObjectToWorld(v.p.xyz); o.c = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv; return o; }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode" = "UniversalForward" } Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            float4 _LedgeTown; // x share of lit windows, y time, z brightness
            float4 _LedgeAnswer; // xyz where, w how much
            float H(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Box(float3 o, float3 d, float3 lo, float3 hi, out float3 n)
            {
                float3 a = (lo - o) / d, b = (hi - o) / d, m = min(a, b), M = max(a, b); float s = max(max(m.x, m.y), m.z), e = min(min(M.x, M.y), M.z);
                n = m.x == s ? float3(-sign(d.x), 0, 0) : m.y == s ? float3(0, -sign(d.y), 0) : float3(0, 0, -sign(d.z)); return s < e && s > 0 ? s : 1e5;
            }
            float Body(float2 q) { float head = length(q - float2(0, 1.58)) - .115, neck = max(abs(q.x) - .05, abs(q.y - 1.44) - .08), chest = length(max(abs(q - float2(0, .98)) - float2(.13, .32), 0)) - .10; return min(min(head, neck), chest); }
            half4 Frag(F i) : SV_Target
            {
                float2 id = floor(i.uv), p = frac(i.uv); float3 dx = ddx(i.w), dy = ddy(i.w); float2 ux = ddx(i.uv), uy = ddy(i.uv); float det = ux.x * uy.y - ux.y * uy.x; det = abs(det) < 1e-12 ? 1e-12 : det;
                float3 Pu = (dx * uy.y - dy * ux.y) / det, Pv = (dy * ux.x - dx * uy.x) / det; float w = clamp(length(Pu), .4, 2.), h = clamp(length(Pv), .4, 2.4); float3 N = normalize(i.n), T = normalize(Pu), B = normalize(Pv), V = normalize(i.w - _WorldSpaceCameraPos);
                float a = H(id + .17), b = H(id + 3.7), c = H(id * 1.7 + 9.1), e = H(id.yx + 21.3), t = _LedgeTown.y;
                float3 o = float3((p.x - .5) * w + (a - .5) * 1.1, p.y * h + (h > 1.8 ? .1 : .85), 0), d = float3(dot(V, T), dot(V, B), max(.02, -dot(V, N))); d = normalize(d); d += (abs(d) < 1e-4) * 1e-4;
                float W = 1.55 + b * .5, D = 2.6 + c * 1.2, C = 2.55; float3 lamp = float3((b - .5) * .7, 1.95, D * .5);
                float3 q = float3(((d.x > 0 ? W : -W) - o.x) / d.x, ((d.y > 0 ? C : 0) - o.y) / d.y, (D - o.z) / d.z); float s = min(min(q.x, q.y), q.z); float3 hit = o + d * s, n = s == q.x ? float3(-sign(d.x), 0, 0) : s == q.y ? float3(0, -sign(d.y), 0) : float3(0, 0, -1);
                float3 wall = lerp(lerp(float3(.52, .43, .30), float3(.36, .42, .36), step(.45, c)), float3(.50, .47, .43), step(.75, c)); float along = s == q.z ? hit.x : hit.z;
                wall *= e > .5 ? .86 + .14 * step(.5, frac(along * 7.)) : .93 + .07 * sin(along * 3. + hit.y * 5.); wall *= hit.y < .85 && e > .3 ? .62 : 1.;
                float3 col = s == q.y ? (d.y > 0 ? float3(.42, .39, .34) : float3(.20, .13, .08) * (.8 + .2 * step(.1, frac(hit.x * 6.)))) : wall;
                if (s == q.z) { float2 f = abs(hit.xy - float2((e - .5) * 1.4, 1.62)) - float2(.24, .18); float g = max(f.x, f.y); col = g < 0 ? (g > -.03 ? float3(.12, .08, .05) : float3(.42, .40, .36) * (.5 + .5 * H(floor(hit.xy * 9.) + id))) : col; }
                float3 m; float x0 = lerp(-W, W - 1.2, e); float k = Box(o, d, float3(x0, 0, D - .5), float3(x0 + 1.05, .9 + 1.0 * step(.5, a), D), m); if (k < s) { s = k; hit = o + d * s; n = m; col = float3(.17, .10, .06) * (.8 + .4 * step(.5, frac(hit.x * 2.))); if (hit.y > 1.) col *= .5 + H(floor(hit.xy * float2(8, 4))); }
                k = Box(o, d, float3(-.55 + b * .4, .70, D * .5 - .4), float3(.45 + b * .4, .76, D * .5 + .4), m); if (k < s) { s = k; hit = o + d * s; n = m; col = m.y > 0 ? float3(.50, .47, .42) : float3(.25, .16, .10); }
                float3 l = lamp - hit; float r = length(l); float light = max(0, dot(n, l / r)) * 1.5 / (.35 + r * r) + .10; float3 warm = lerp(float3(1., .50, .20), float3(1., .72, .42), a); float3 inside = col * warm * light * 2.6;
                float who = step(.60, H(id * 2.3 + 5.)); float z = D * .42 - .3, at = (H(id + 7.) - .5) * 1.2 + .28 * sin(t * (.05 + .06 * a) + a * 40.); float sz = z / d.z; float2 b2 = o.xy + d.xy * sz; float man = Body(float2(b2.x - at, b2.y + .06 - .1 * c)); if (who > 0 && sz < s && man < 0) inside = col * 0 + warm * float3(.05, .045, .04) * (1. + 7. * smoothstep(-.035, 0., man));
                float3 L = lamp - o; float along2 = max(0, dot(L, d)); float glare = along2 < s + .1 ? 1. / (1. + 900. * dot(L - d * along2, L - d * along2)) : 0; inside += warm * glare * 5.;
                float open = .16 + .30 * H(id + 31.), edge = min(p.x, 1. - p.x) + .015 * sin(p.y * 6. + a * 9.); float drawn = step(.80, H(id + 13.)); float fold = .75 + .25 * sin(p.x * w * 62. + 2. * sin(p.y * 3. + b * 6.));
                float3 fabric = lerp(float3(.80, .72, .60), float3(.62, .36, .22), step(.7, b)) * fold; float curtain = max(step(edge, open), drawn) * step(.18, H(id + 77.)); inside = lerp(inside, fabric * warm * (.55 + .5 * smoothstep(1.2, .1, length(float2(o.x - lamp.x, o.y - 1.6)))) * 1.05, curtain);
                float on = smoothstep(0., .015, _LedgeTown.x - H(id * .37 + 1.3)); on *= .93 + .07 * sin(t * 9. + a * 50.) * step(.9, b); on = max(on, _LedgeAnswer.w * step(length(i.w - _LedgeAnswer.xyz), 1.9));
                float3 dark = lerp(col * .030, fabric * .10, curtain); float3 up = SampleSH(reflect(V, N)); float f0 = .05 + .95 * pow(1. - saturate(-dot(V, N)), 5.); float3 sky = up * (.75 + .25 * sin(o.y * 5. + o.x * 2.)) * saturate(f0 * 1.6 + .05);
                return half4(lerp(dark * up * 3., inside * _LedgeTown.z, on) + sky, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(F i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(F i) : SV_Target { return i.c.z; }
            ENDHLSL
        }
    }
}
