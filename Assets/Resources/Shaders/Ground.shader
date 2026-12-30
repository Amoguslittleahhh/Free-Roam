Shader "FreeRoam/Ground"
{
    Properties
    {
        _BaseMap ("Colour", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _MetallicGlossMap ("Metal R, smooth A", 2D) = "black" {}
        _OcclusionMap ("Occlusion", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Tile ("Metres per repeat", Float) = 3
        _Mode ("0 asphalt, 1 paving, 2 grass or soil, 3 concrete, 4 road paint, 5 painted, 6 street strips, 7 painted signs", Float) = 0
        _NoiseTex ("Noise", 2D) = "gray" {}
        _GrassMap ("Grass (streets)", 2D) = "gray" {}
        _RoadMap ("Asphalt (streets)", 2D) = "gray" {}
        _MarkTex ("Markings: a soft-edged picture, 4 x 4 fields", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FRVert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #include "Assets/Resources/Shaders/FRCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor; float _Tile, _Mode;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_MetallicGlossMap); TEXTURE2D(_OcclusionMap); TEXTURE2D(_GrassMap); TEXTURE2D(_RoadMap); TEXTURE2D(_MarkTex); SAMPLER(sampler_MarkTex);
            #define SMP(t, uv) SAMPLE_TEXTURE2D(t, sampler_BaseMap, uv)

            // city grid (City.cs): 62 m between road centres, one of them at 0 (744 = any whole number of them); roads 14 m wide, lanes 3.5 m
            #define HALFC 744.0
            #define PITCH 62.0
            struct G { half3 c; half s, m, o; float3 n; };
            float3 Tn(float2 uv) { return UnpackNormal(SMP(_BumpMap, uv)); }

            float Ripples(float2 p, float t)   // rings from raindrops: one drop per 0.25 m cell, each on its own clock
            {
                float2 c = floor(p * 4.0), f = frac(p * 4.0) - 0.5; float h = FRHash(c), a = frac(t * 1.3 + h); float r = length(f - (FRHash3(c + floor(t * 1.3 + h)).xy - 0.5) * 0.4);
                return sin((r - a * 0.6) * 55.0) * smoothstep(0.10, 0.0, abs(r - a * 0.6)) * (1.0 - a);
            }

            void Wet(inout G g, float2 p, float low, float porous)
            {
                float w = _FRWet; if (w < 0.01) return;
                float pud = smoothstep(0.80 - 0.23 * w, 0.88 - 0.23 * w, low) * w;
                g.c *= lerp(1.0, porous, w); g.s = lerp(g.s, 0.70, w * 0.75); g.s = lerp(g.s, 0.96, pud); g.c *= lerp(1.0, 0.75, pud);
                float3 up = float3(0, 1, 0);
                [branch] if (_FRRain > 0.05 && pud > 0.001) { float t = _Time.y, e = 0.012; float h0 = Ripples(p, t), hx = Ripples(p + float2(e, 0), t), hz = Ripples(p + float2(0, e), t); up = normalize(float3((h0 - hx) * 0.25 * _FRRain, 1, (h0 - hz) * 0.25 * _FRRain)); }
                g.n = normalize(lerp(g.n, up, pud * 0.96));
            }

            G Asphalt(float3 ws)
            {
                G g; float2 p = ws.xz; float4 n1 = FRNoise(p / 41.0), n2 = FRNoise(p / 9.7 + 0.37), n3 = FRNoise(p / 2.3);
                // two turned copies of the photograph blended by noise, so its repeat never shows
                float2 a = p / _Tile, b = float2(p.y, -p.x) / (_Tile * 1.37) + 0.21; float k = smoothstep(0.38, 0.62, n2.r);
                half3 ca = SMP(_BaseMap, a).rgb, cb = SMP(_BaseMap, b).rgb; g.c = lerp(ca, cb, k) * _BaseColor.rgb;
                float3 ta = Tn(a), tb = Tn(b); float3 t = lerp(ta, float3(-tb.y, tb.x, tb.z), k); g.n = normalize(float3(t.x, t.z, t.y));
                g.s = lerp(SMP(_MetallicGlossMap, a).a, SMP(_MetallicGlossMap, b).a, k) * 0.9; g.m = 0; g.o = 1;
                g.c *= lerp(0.80, 1.16, n1.r) * lerp(0.90, 1.10, n2.b);
                // where on the road is this: distance from the nearest centre lines
                float2 q = (p + HALFC) / PITCH, r = (frac(q + 0.5) - 0.5) * PITCH, ar = abs(r); bool onZ = ar.x < 7.0, onX = ar.y < 7.0; float gut = 0, lane = 99, along = 0, road = 0;
                if (onZ != onX) { lane = onZ ? r.x : r.y; along = onZ ? p.y : p.x; road = onZ ? floor(q.x + 0.5) : floor(q.y + 0.5) + 40.0; }
                if (lane < 50)
                {
                    float al = abs(lane), lp = al < 3.5 ? al - 1.75 : al - 5.25;             // offset from the lane's own centre
                    float track = exp(-pow((abs(lp) - 0.75) / 0.26, 2.0)), oil = exp(-pow(lp / 0.34, 2.0)) * smoothstep(0.45, 0.95, n2.b) * (0.4 + 0.6 * n3.r);
                    g.c *= 1.0 - 0.13 * track - 0.42 * oil; g.s += 0.05 * track + 0.16 * oil;
                    // rubber left where cars brake for the crossing
                    float into = PITCH * 0.5 - abs((onZ ? r.y : r.x)) , brk = smoothstep(0.0, 4.0, abs(onZ ? r.y : r.x) - 15.5) * smoothstep(13.0, 3.0, abs(onZ ? r.y : r.x) - 15.5), who = FRHash(float2(floor(al / 3.5) + 3.0, road + floor((onZ ? q.y : q.x) + 0.5) * 7.0 + (lane > 0 ? 13.0 : 0.0)));
                    g.c *= 1.0 - 0.38 * brk * step(0.45, who) * exp(-pow((abs(lp + (who - 0.7) * 0.5) - 0.72) / 0.10, 2.0)) * (0.5 + 0.5 * n3.a);
                    gut = smoothstep(6.0, 6.95, al); g.c = lerp(g.c, half3(0.155, 0.140, 0.115), gut * 0.55 * n3.r);
                    // utility trench: a strip re-laid with newer, darker asphalt, sealed at its edges
                    float seg = floor(along / 23.0), h = FRHash(float2(seg, road)); float2 c = float2((h > 0.5 ? 1.0 : -1.0) * lerp(1.2, 5.2, frac(h * 7.3)), (seg + 0.5) * 23.0), hw = float2(0.55 + 0.7 * frac(h * 13.7), 2.0 + 5.5 * frac(h * 29.1));
                    if (frac(h * 3.7) > 0.52) { float2 e = abs(float2(lane, along) - c) - hw; float m = max(e.x, e.y) + (n3.a - 0.5) * 0.03; g.c *= lerp(1.0, 0.70, smoothstep(0.01, -0.01, m)); g.c *= 1.0 - 0.6 * smoothstep(0.035, 0.015, abs(m)); }
                    // cast-iron manhole covers in the near lanes
                    float s2 = floor(along / 31.0), h2 = FRHash(float2(s2 + 7.0, road)); float2 mc = float2((h2 > 0.5 ? 1.75 : -5.25), (s2 + 0.35 + 0.3 * frac(h2 * 5.1)) * 31.0), md = float2(lane, along) - mc; float rr = length(md);
                    if (rr < 0.42 && frac(h2 * 11.0) > 0.35)
                    {
                        if (rr < 0.33) { float2 w = abs(frac(md / 0.055) - 0.5); float stud = step(0.22, min(w.x, w.y)) * step(rr, 0.29); g.c = lerp(half3(0.055, 0.052, 0.050), half3(0.115, 0.105, 0.098), stud); g.m = 0.55; g.s = 0.38 + 0.18 * stud; g.n = float3(0, 1, 0); }
                        else g.c *= rr < 0.35 ? 0.35 : 0.80;
                    }
                }
                float cr = FRNoise(p / 2.9).g * smoothstep(0.66, 0.90, n1.b); g.c *= 1.0 - 0.42 * cr; g.s *= 1.0 - 0.4 * cr;
                Wet(g, p, n1.r * 0.45 + n2.r * 0.40 + gut * 0.30, 0.52); return g;
            }

            G Paving(float3 ws)
            {
                G g; float2 p = ws.xz, a = p / _Tile; float4 n1 = FRNoise(p / 23.0), n2 = FRNoise(p / 5.1 + 0.6), n3 = FRNoise(p / 1.3);
                g.c = SMP(_BaseMap, a).rgb * _BaseColor.rgb; float3 t = Tn(a); g.n = normalize(float3(t.x, t.z, t.y)); g.s = SMP(_MetallicGlossMap, a).a; g.m = 0; g.o = SMP(_OcclusionMap, a).r;
                g.c *= lerp(0.74, 1.08, n1.r) * lerp(0.84, 1.08, n2.r); g.c *= 1.0 - 0.35 * smoothstep(0.80, 0.95, n2.b);            // years of foot traffic, spills
                g.c *= 1.0 - 0.45 * smoothstep(0.965, 0.975, n3.b);                                                                  // chewing-gum spots
                Wet(g, p, n1.b * 0.5 + n2.r * 0.35, 0.60); return g;
            }

            G Grass(float3 ws)
            {
                G g; float2 p = ws.xz, a = p / _Tile, b = float2(p.y, -p.x) / (_Tile * 2.3); float4 n1 = FRNoise(p / 31.0), n2 = FRNoise(p / 6.0);
                g.c = lerp(SMP(_BaseMap, a).rgb, SMP(_BaseMap, b).rgb, 0.35) * _BaseColor.rgb; float3 t = Tn(a); g.n = normalize(float3(t.x, t.z, t.y));
                g.c *= lerp(half3(1.12, 0.98, 0.62), half3(0.62, 0.86, 0.55), smoothstep(0.15, 0.85, n1.r)) * lerp(0.75, 1.15, n2.r); g.s = 0.06; g.m = 0; g.o = SMP(_OcclusionMap, a).r * 0.9;
                if (_FRWet > 0.01) { g.c *= lerp(1.0, 0.72, _FRWet); g.s = lerp(g.s, 0.35, _FRWet); } return g;
            }

            G Concrete(float3 ws, float3 n)
            {
                G g; float3 an = abs(n); float2 uv; float3 T, Bt;
                if (an.y > 0.6) { uv = ws.xz; T = float3(1, 0, 0); Bt = float3(0, 0, 1); } else if (an.x > an.z) { uv = ws.zy; T = float3(0, 0, 1); Bt = float3(0, 1, 0); } else { uv = ws.xy; T = float3(1, 0, 0); Bt = float3(0, 1, 0); }
                float4 n1 = FRNoise(uv / 17.0), n2 = FRNoise(uv / 4.3); g.c = lerp(SMP(_BaseMap, uv / _Tile).rgb, 0.47, 0.45) * _BaseColor.rgb; float3 t = Tn(uv / _Tile); t.xy *= 0.6; g.n = normalize(T * t.x + Bt * t.y + n * t.z);
                g.s = SMP(_MetallicGlossMap, uv / _Tile).a; g.m = 0; g.o = 1; g.c *= lerp(0.78, 1.08, n1.r) * lerp(0.90, 1.06, n2.r);
                if (an.y < 0.6) { float run = FRNoise(float2(uv.x / 3.1, uv.y / 60.0)).b; g.c *= 1.0 - 0.20 * smoothstep(0.60, 0.97, run); g.c *= lerp(0.72, 1.0, smoothstep(0.0, 1.1, ws.y + n2.r * 0.5)); }   // rain streaks, splash dirt at the foot
                if (_FRWet > 0.01) { g.c *= lerp(1.0, 0.68, _FRWet); g.s = lerp(g.s, 0.62, _FRWet * saturate(n.y + 0.35)); } return g;
            }


            // ---------- the strips between kerb and buildings (City.Pavement): the texture coordinates say what is laid here (x = kind x 16 + metres in from the kerb, y = metres along it) ----------
            float Cov(float d, float w) { return saturate(0.5 - d / max(w, 1e-4)); }                       // how much of the pixel lies inside (d < 0)
            // rectangular pavers in running bond: joints (x), a number for each paver (y), relief across the joints (zw)
            float4 Laid(float2 p, float2 size, float bond, float joint)
            {
                float row = floor(p.y / size.y); p.x += frac(row * bond) * size.x; float2 c = float2(floor(p.x / size.x), row), f = (frac(p / size) - 0.5) * size, e = size * 0.5 - abs(f), w = max(fwidth(p), 1e-4);
                float2 j = saturate((joint - e) / w + 0.5) * saturate(joint * 1.6 / w); float2 slope = sign(f) * saturate(1.0 - (e - joint) / 0.006) * saturate(0.012 / w); return float4(max(j.x, j.y), FRHash(c + 11.0), slope);
            }
            half3 Coated(float2 p, float4 n1, float4 n2) { half3 t = SMP(_RoadMap, p / 1.7).rgb; return half3(0.235, 0.072, 0.050) * (0.45 + 2.6 * t.g) * lerp(0.82, 1.12, n1.r) * lerp(0.90, 1.08, n2.b); }   // red-brown coated asphalt
            G Street(float3 ws, float2 uv, float3 n)
            {
                G g; float2 p = ws.xz; float kind = floor(uv.x / 16.0 + 0.0005), d = uv.x - kind * 16.0, s = uv.y, fd = fwidth(d) + 1e-4, fs = fwidth(s) + 1e-4;
                float4 n1 = FRNoise(p / 23.0), n2 = FRNoise(p / 5.1 + 0.6), n3 = FRNoise(p / 1.3); float2 r = (frac((p + HALFC) / PITCH + 0.5) - 0.5) * PITCH, ab = abs(r) - 7.0;   // ab: metres in from the two nearest kerb lines
                g.n = n; g.m = 0; g.o = 1; g.s = 0.18; float grit = SMP(_RoadMap, p / 0.9).g, porous = 0.62, low = n1.b * 0.5 + n2.r * 0.35; float2 tilt = 0;
                if (kind < 0.5) { return Paving(ws); }
                if (kind < 1.5)
                {   // the green strip: turf, worn and thin in places, with a flush edging along the cycle path
                    float2 a = p / 1.4, b = float2(p.y, -p.x) / 3.2; half3 t = lerp(SMP(_GrassMap, a).rgb, SMP(_GrassMap, b).rgb, 0.35); t *= lerp(half3(1.15, 1.02, 0.62), half3(0.66, 0.90, 0.55), smoothstep(0.15, 0.85, n1.r)) * lerp(0.80, 1.18, n2.r);
                    half3 soil = half3(0.155, 0.105, 0.066) * (0.5 + 1.4 * grit) * lerp(0.8, 1.2, n3.r); float bare = smoothstep(0.70, 0.86, n2.b * 0.6 + n3.b * 0.35 + 0.10 * n1.g + 0.16 * smoothstep(0.35, 0.05, d - 0.1)); g.c = lerp(t, soil, bare); g.s = 0.06; g.n = normalize(n + float3(t.r - 0.09, 0, t.g - 0.13) * 1.6);
                    float ed = Cov(2.10 - d, fd); if (ed > 0) { float j = Cov(abs(frac(s) - 0.5) * -1.0 + 0.494, fs); g.c = lerp(g.c, half3(0.34, 0.33, 0.31) * (0.7 + 0.8 * grit) * (1.0 - 0.6 * j), ed); g.n = normalize(lerp(g.n, n, ed)); g.s = lerp(g.s, 0.2, ed); }
                    if (_FRWet > 0.01) { g.c *= lerp(1.0, 0.70, _FRWet); g.s = lerp(g.s, 0.38, _FRWet); } return g;
                }
                if (kind < 2.5)
                {   // the cycle path: 2.2 to 4.2, then an edging of concrete up to the footpath
                    float loc = frac(s / 48.0) * 48.0, m = min(loc, 48.0 - loc); g.c = Coated(p, n1, n2); g.s = 0.26; porous = 0.58; low = n1.b * 0.42 + n2.r * 0.32; tilt = (SMP(_RoadMap, p / 1.7 + 0.004).g - SMP(_RoadMap, p / 1.7).g) * 1.5;
                    float wear = n3.r * 0.5 + n3.a * 0.3 + n2.r * 0.3, ok = 1.0 - smoothstep(0.80, 0.96, wear), paint = 0;
                    paint = max(paint, Cov(abs(d - 4.10) - 0.05, fd)); if (m > 5.0) paint = max(paint, Cov(abs(d - 2.30) - 0.05, fd));
                    bool over = m > 5.5 && m < 8.5; if (!over && m > 5.0) paint = max(paint, Cov(abs(d - 3.20) - 0.045, fd) * (m < 9.6 ? 1.0 : Cov(abs(frac(s / 2.4) - 0.5) * 2.4 - 0.6, fs)));
                    if (over) paint = Cov(abs(frac((m - 5.5) / 1.0) - 0.5) - 0.25, fs) * Cov(abs(d - 3.20) - 0.92, fd);   // people on foot cross here: a small zebra
                    g.c = lerp(g.c, half3(0.60, 0.60, 0.57), paint * ok); g.s = lerp(g.s, 0.34, paint * ok);
                    float ed = Cov(4.21 - d, fd); if (ed > 0) { float j = Cov(abs(frac(s) - 0.5) * -1.0 + 0.494, fs); g.c = lerp(g.c, half3(0.36, 0.355, 0.335) * (0.7 + 0.8 * grit) * (1.0 - 0.6 * j), ed); g.s = lerp(g.s, 0.2, ed); }
                }
                else if (kind < 3.5)
                {   // the footpath: pavers 30 x 15 cm along the way, darker courses at both edges and across every six metres; the tone changes from quarter to quarter
                    float2 q = float2(s, d); float4 l = Laid(q, float2(0.30, 0.15), 0.5, 0.0022); float qtr = FRHash(floor((p + HALFC - 7.0) / (PITCH * 4.0)) + 3.0);
                    half3 a = qtr < 0.4 ? half3(0.42, 0.40, 0.365) : qtr < 0.72 ? half3(0.45, 0.385, 0.31) : half3(0.37, 0.375, 0.38), b = qtr < 0.4 ? half3(0.235, 0.215, 0.20) : qtr < 0.72 ? half3(0.27, 0.13, 0.095) : half3(0.20, 0.205, 0.215);
                    float row = floor(d / 0.15), across = floor(s / 0.30), band = (row < 31.0 || (row > 47.5 && row < 49.5)) || fmod(across + 1000.0, 20.0) < 1.0 ? 1.0 : 0.0; g.c = lerp(a, b, band) * lerp(0.84, 1.13, l.y) * (0.62 + 0.95 * grit); g.c *= 1.0 - 0.55 * l.x; tilt = l.zw * 0.5; g.s = 0.20 + 0.10 * l.y; g.o = 1.0 - 0.4 * l.x;
                    g.c *= lerp(0.80, 1.08, n1.r) * lerp(0.88, 1.06, n2.r); g.c *= 1.0 - 0.30 * smoothstep(0.82, 0.96, n2.b); g.c *= 1.0 - 0.35 * smoothstep(0.972, 0.982, n3.b);
                }
                else if (kind < 4.5)
                {   // kerb stones a metre long
                    float j = Cov(abs(frac(s) - 0.5) * -1.0 + 0.4945, fs) * saturate(0.012 / fs); g.c = half3(0.40, 0.392, 0.37) * (0.62 + 0.95 * grit) * lerp(0.86, 1.10, FRHash(float2(floor(s), 5.0))) * lerp(0.80, 1.06, n1.r) * (1.0 - 0.65 * j); g.c *= lerp(0.66, 1.0, smoothstep(0.0, 0.10, ws.y + n3.r * 0.04)); g.s = 0.24; porous = 0.7; low = 0;
                }
                else if (kind < 5.5)
                {   // the concrete channel along the kerb, with iron gratings; d was given plus one
                    d -= 1.0; float j = Cov(abs(frac(s / 2.0) - 0.5) * -2.0 + 0.992, fs); g.c = half3(0.30, 0.295, 0.275) * (0.6 + 1.0 * grit) * lerp(0.70, 1.05, n2.r) * (1.0 - 0.5 * j); g.c = lerp(g.c, half3(0.12, 0.105, 0.08), 0.55 * smoothstep(0.45, 0.8, n3.r)); g.s = 0.22; low += 0.18;
                    float k = (frac(s / 12.0 + 0.12) - 0.5) * 12.0; if (abs(k) < 0.32 && d > -0.32 && d < -0.03) { bool rim = abs(k) > 0.27 || d < -0.28 || d > -0.07; float bar = Cov(abs(frac(k / 0.055) - 0.5) * 0.055 - 0.012, fs); g.c = rim ? half3(0.13, 0.125, 0.12) : lerp(half3(0.012, 0.012, 0.012), half3(0.12, 0.115, 0.11), bar); g.m = rim ? 0.4 : 0.4 * bar; g.s = 0.45; low = 0; }
                }
                else if (kind < 6.5)
                {   // the corner: small setts, the cycle path running down to its crossing, warning studs before the zebra
                    float4 l = Laid(p, float2(0.20, 0.20), 0.0, 0.0025); g.c = half3(0.36, 0.345, 0.32) * lerp(0.82, 1.14, l.y) * (0.62 + 0.95 * grit) * (1.0 - 0.55 * l.x) * lerp(0.82, 1.08, n1.r); tilt = l.zw * 0.5;
                    float2 q = min(abs(ab - 3.2), 90.0); float lane = min(q.x, q.y), fl = fwidth(lane) + 1e-4, on = Cov(lane - 1.0, fl); if (on > 0) { half3 k = Coated(p, n1, n2); k = lerp(k, half3(0.60, 0.60, 0.57), max(Cov(abs(lane - 0.90) - 0.05, fl), 0) * (max(q.x, q.y) > 1.0 ? 1.0 : 0.0) * (1.0 - smoothstep(0.80, 0.96, n3.r * 0.5 + n3.a * 0.3 + n2.r * 0.3))); g.c = lerp(g.c, k, on); tilt *= 1.0 - on; g.s = lerp(g.s, 0.26, on); }
                    float2 t0 = abs(ab - 7.0); if (min(t0.x, t0.y) < 1.5 && d > 0.32 && d < 0.92)
                    {   // studs of 25 mm on yellow tiles of 30 cm
                        float2 c = (frac(p / 0.06) - 0.5) * 0.06, w = fwidth(p); float rr = length(c), stud = Cov(rr - 0.0145, w.x + w.y), far = saturate((w.x + w.y) / 0.05); float4 l2 = Laid(p, float2(0.30, 0.30), 0.0, 0.002); g.c = half3(0.56, 0.39, 0.075) * (0.75 + 0.6 * grit) * lerp(lerp(0.80, 1.12, stud), 0.92, far) * (1.0 - 0.5 * l2.x) * lerp(0.85, 1.05, l2.y); tilt = c / 0.0145 * step(0.009, rr) * stud * (1.0 - far) * 0.7; g.s = 0.35;
                    }
                }
                else if (kind < 7.5)
                {   // where cars drive in: concrete slabs with a broomed face
                    float j = max(Cov(abs(frac(s / 1.5) - 0.5) * -1.5 + 0.744, fs), Cov(abs(d - 1.1) - 0.005, fd)), broom = FRNoise(float2(s * 0.35, d * 9.0)).r; g.c = half3(0.335, 0.33, 0.31) * (0.60 + 0.95 * grit) * lerp(0.88, 1.08, broom) * lerp(0.78, 1.06, n1.r) * (1.0 - 0.6 * j); g.c *= 1.0 - 0.35 * smoothstep(0.62, 0.95, n2.b); g.s = 0.2;
                }
                else if (kind < 8.5)
                {   // beds: bark mulch
                    g.c = lerp(half3(0.075, 0.045, 0.028), half3(0.21, 0.13, 0.08), smoothstep(0.25, 0.85, FRNoise(p / 0.35).r * 0.7 + grit * 0.6)) * lerp(0.8, 1.15, n3.r); g.s = 0.08; g.n = normalize(n + float3(FRNoise(p / 0.4).r - 0.5, 0, FRNoise(p / 0.4 + 0.3).r - 0.5) * 0.7); low = 0;
                }
                else if (kind < 9.5)
                {   // a deck of hardwood boards 14 cm wide across the way, silvered by sun and salt
                    float b = s / 0.146, id = floor(b), e = abs(frac(b) - 0.5) * 0.146, gap = Cov(0.0695 - e, fs) * saturate(0.012 / fs), h = FRHash(float2(id, floor(d / 2.4 + frac(id * 0.37)))); float grain = FRNoise(float2(s * 3.1 + h * 7.0, d * 0.16 + h)).r * 0.6 + FRNoise(float2(s * 11.0 + h, d * 0.5)).r * 0.4;
                    g.c = lerp(half3(0.205, 0.130, 0.082), half3(0.36, 0.30, 0.235), saturate(h * 0.7 + n1.r * 0.5)) * lerp(0.72, 1.18, grain) * (1.0 - 0.88 * gap); g.s = 0.24; porous = 0.55; low *= 0.8; g.o = 1.0 - 0.5 * gap;
                    float dd = abs(frac(d / 0.6) - 0.5) * 0.6, sc = Cov(length(float2(dd, abs(e - 0.045))) - 0.006, fs) * saturate(0.012 / fs); g.c = lerp(g.c, half3(0.12, 0.12, 0.12), sc);
                }
                else if (kind > 10.5)
                {   // a cycle crossing on the road: the same coat, worn by tyres, with white squares along both edges
                    float q = min(d, 2.0 - d); g.c = Coated(p, n1, n2); float w = n3.r * 0.5 + n3.a * 0.3 + n2.r * 0.35; half3 road = SMP(_RoadMap, p / 3.0).rgb * _BaseColor.rgb * 0.75; g.c = lerp(g.c, road, 0.85 * smoothstep(0.66, 0.92, w)); g.s = 0.3; porous = 0.55; low = n1.r * 0.45 + n2.r * 0.40;
                    g.c = lerp(g.c, half3(0.62, 0.62, 0.59), Cov(abs(q - 0.20) - 0.20, fd) * Cov(abs(frac(s / 0.8) - 0.5) * 0.8 - 0.2, fs) * (1.0 - smoothstep(0.80, 0.97, w)));
                }
                else
                {   // granite setts 10 cm, grey and warm mixed (squares, streets without cars)
                    float4 l = Laid(float2(s, d), float2(0.105, 0.105), 0.5, 0.004); g.c = lerp(half3(0.22, 0.215, 0.21), half3(0.38, 0.345, 0.305), l.y) * (0.6 + 1.0 * grit) * (1.0 - 0.6 * l.x) * lerp(0.80, 1.08, n1.r); tilt = l.zw * 0.8; g.s = 0.28; g.o = 1.0 - 0.45 * l.x;
                }
                if (kind == 3.0 || kind == 10.0) { if (ab.x < ab.y) tilt = r.x > 0 ? float2(tilt.y, -tilt.x) : float2(-tilt.y, tilt.x); else if (r.y < 0) tilt = -tilt; }   // from "along, inwards" to the directions of the world
                g.n = normalize(n + float3(tilt.x, 0, tilt.y)); Wet(g, p, n.y > 0.9 ? low : 0.0, porous); return g;
            }

            half4 Frag(FRV i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float3 n = normalize(i.n); G g;
                if (_Mode < 0.5) g = Asphalt(i.ws); else if (_Mode < 1.5) g = Paving(i.ws); else if (_Mode < 2.5) g = Grass(i.ws); else if (_Mode < 3.5) g = Concrete(i.ws, n);
                else if (_Mode > 6.5)
                {   // painted signs on road or path: the field of the picture is in the coordinates; + 2: on the cycle path, + 4: yellow
                    float f = floor(i.uv.x * 0.5); float2 q = float2(i.uv.x - f * 2.0, i.uv.y); float m = SAMPLE_TEXTURE2D(_MarkTex, sampler_MarkTex, q).r, w = max(fwidth(m), 0.03), k = saturate((m - 0.5) / w + 0.5); bool path = fmod(f, 2.0) > 0.5;
                    float2 p = i.ws.xz; if (path) { float4 n1 = FRNoise(p / 23.0), n2 = FRNoise(p / 5.1 + 0.6); g.c = Coated(p, n1, n2); g.n = n; g.m = 0; g.s = 0.26; g.o = 1; Wet(g, p, n1.b * 0.42 + n2.r * 0.32, 0.58); } else g = Asphalt(float3(p.x, 0, p.y));
                    float4 a = FRNoise(p / 1.9), b = FRNoise(p / 13.0); k *= 1.0 - smoothstep(0.84, 1.0, a.r * 0.55 + a.a * 0.25 + b.r * 0.35 + a.g * 0.4); g.c = lerp(g.c, (f > 1.5 ? half3(0.62, 0.40, 0.045) : half3(0.62, 0.62, 0.59)) * lerp(0.78, 1.0, b.b) * (1.0 - 0.25 * _FRWet), k); g.s = lerp(g.s, max(g.s, 0.34), k);
                }
                else if (_Mode > 5.5) g = Street(i.ws, i.uv, n);
                else if (_Mode > 4.5)
                {   // painted concrete, metal and dark glass: the colour comes with the mesh, as whole numbers in its texture coordinates (red x 256 + green, blue x 256 + gloss), so one material serves every colour of the city
                    float2 q = floor(i.uv + 0.5), hi = floor(q / 256.0), lo = q - hi * 256.0; half3 tint = pow(max(half3(hi.x, lo.x, hi.y) / 255.0, 0.0001), 2.2); half gloss = lo.y / 255.0;
                    g = Concrete(i.ws, n); half k = smoothstep(0.25, 0.7, gloss); g.c = lerp(g.c, _BaseColor.rgb * 0.45, max(k, 0.68)) * tint; g.s = max(g.s, gloss); g.n = normalize(lerp(g.n, n, max(k, 0.6)));   /* paint evens out the wall: bare concrete with all its streaks looked like stained wood */ g.o = 1;
                }
                else
                {   // thermoplastic road paint worn through to the asphalt
                    g = Asphalt(float3(i.ws.x, 0, i.ws.z)); float4 a = FRNoise(i.ws.xz / 1.9), b = FRNoise(i.ws.xz / 13.0);
                    float wear = a.r * 0.55 + a.a * 0.25 + b.r * 0.35 + a.g * 0.6, k = 1.0 - smoothstep(0.80, 0.94, wear); g.c = lerp(g.c, _BaseColor.rgb * lerp(0.72, 1.0, b.b) * (1.0 - 0.25 * _FRWet), k); g.s = lerp(g.s, max(g.s, 0.34), k); g.m *= 1.0 - k;
                }
                return FRShade(i, g.n, g.c, g.m, g.s, g.o, 0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FRShadowVert
            #pragma fragment FRNone
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Assets/Resources/Shaders/FRCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor; float _Tile, _Mode;
            CBUFFER_END
            #include "Assets/Resources/Shaders/FRPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FRVert
            #pragma fragment FRDepth
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Assets/Resources/Shaders/FRCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor; float _Tile, _Mode;
            CBUFFER_END
            #include "Assets/Resources/Shaders/FRPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FRVert
            #pragma fragment FRNormals
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Assets/Resources/Shaders/FRCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor; float _Tile, _Mode;
            CBUFFER_END
            #include "Assets/Resources/Shaders/FRPasses.hlsl"
            ENDHLSL
        }
    }
}
