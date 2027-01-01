Shader "FreeRoam/Shop"
{
    Properties
    {
        _SignTex ("Shop signs", 2D) = "black" {}
        _GoodsTex ("Goods", 2D) = "gray" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _NoiseTex ("Noise", 2D) = "gray" {}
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
            float4 _BaseColor;
            CBUFFER_END
            TEXTURE2D(_SignTex); SAMPLER(sampler_SignTex); TEXTURE2D(_GoodsTex); SAMPLER(sampler_GoodsTex);
            // uv: x runs to the viewer's right along the wall, 4 units per shop unit (whole numbers of units per wall); y = metres above the pavement
            half3 Hue(float h, float s, float v) { half3 k = saturate(abs(frac(h + float3(0, 0.6667, 0.3333)) * 6.0 - 3.0) - 1.0); return v * lerp(1.0, k, s); }
            // one picture of the goods sheet (Art/goods.png, 8 x 16 pictures; row 0 at the top); uv 0..1 within it, foot: how many metres of the wall a pixel covers, w: how wide the thing is
            half3 Goods(float col, float row, float2 uv, float foot, float w) { uv = clamp(uv, 0.02, 0.98); return SAMPLE_TEXTURE2D_LOD(_GoodsTex, sampler_GoodsTex, float2((col + uv.x) / 8.0, 1.0 - (row + 1.0 - uv.y) / 16.0), clamp(log2(max(foot, 1e-5) * 256.0 / w), 0.0, 5.0)).rgb; }
            // What each trade has on its walls. kind: 0 groceries, 1 books, 2 clothes, 3 food, 4 fruit, 5 medicine, 6 washing machines, 7 screens and small things, 8 a waiting room, 9 tools, 10 flowers, 11 bread, 12 toys
            half3 Shelves(float2 q, float id, half3 wall, int kind, float foot)
            {
                half3 board = half3(0.42, 0.36, 0.28), dark = wall * 0.30; if (kind == 3)
                {   // white tiles, the menu in lights above
                    if (q.y > 1.85 && q.y < 2.62) { float a = q.x / 0.84, k = floor(a), m = FRHash(float2(k, id)); float2 uv = float2(frac(a) / 0.94, (q.y - 1.85) / 0.77); if (uv.x > 1.0) return half3(0.06, 0.06, 0.06); return Goods(floor(m * 7.999), 6.0 + step(0.5, frac(m * 31.0)), uv, foot, 0.8) * 1.5; }
                    float2 t = abs(frac(q / 0.15) - 0.5); half3 c = lerp(half3(0.80, 0.80, 0.77), wall, 0.15) * (max(t.x, t.y) > 0.47 ? 0.8 : 1.0); if (q.y > 1.18 && q.y < 1.50) { float a = q.x / 0.34, k = floor(a), r = length(float2(frac(a) - 0.5, (q.y - 1.33) / 0.34)); if (r < 0.40) return Hue(FRHash(float2(k, id + 3.0)) * 0.12 + 0.02, 0.6, 0.55) * (1.1 - r); } return q.y < 1.16 && q.y > 1.12 ? half3(0.55, 0.56, 0.57) : c;
                }
                if (kind == 2)
                {   // a rail with clothes, folded things on two boards above
                    if (q.y > 2.45) return wall; if (q.y > 1.80) { float r = floor((q.y - 1.80) / 0.325), fy = frac((q.y - 1.80) / 0.325), k = floor(q.x / 0.36); float3 h = FRHash3(float2(k + r * 17.0, id)); return fy < 0.08 ? board : fy < 0.62 && frac(q.x / 0.36) > 0.08 ? Hue(h.x, 0.35 * h.y, 0.35 + 0.5 * h.z) * (0.75 + 0.35 * step(0.25, frac(fy * 7.0))) : dark; }
                    float w = 0.065, k = floor(q.x / w), fx = frac(q.x / w); float3 h = FRHash3(float2(k, id)); float low = lerp(0.55, 1.0, h.x); if (abs(q.y - 1.72) < 0.015) return half3(0.6, 0.6, 0.62); if (q.y < 1.70 && q.y > low) return Hue(h.y + 0.1 * floor(k / 6.0), 0.15 + 0.45 * h.z, 0.28 + 0.5 * h.x) * (0.62 + 0.5 * sin(fx * 3.14)); return q.y < 0.10 ? dark : wall * 0.8;
                }
                if (kind == 6)
                {   // two rows of machines with round doors
                    if (q.y > 1.85) return wall; float2 k = float2(floor(q.x / 0.72), floor(q.y / 0.90)), f = float2(frac(q.x / 0.72) - 0.5, frac(q.y / 0.90) - 0.5) * float2(0.72, 0.90); float r = length(f + float2(0, 0.06)); if (max(abs(f.x) - 0.345, abs(f.y) - 0.43) > 0.0) return dark; if (r < 0.19) return Hue(FRHash(k + id), 0.35, 0.30) * (0.6 + 1.6 * saturate(-f.x * 2.0 + f.y)); if (r < 0.235) return half3(0.55, 0.56, 0.58); return f.y > 0.27 ? (abs(f.x - 0.18) < 0.05 ? half3(0.1, 0.5, 0.6) : half3(0.62, 0.64, 0.66)) : half3(0.86, 0.87, 0.87);
                }
                if (kind == 8)
                {   // a counter wall: one large panel, a screen with the number, a notice
                    if (abs(q.x - 1.6) < 0.45 && abs(q.y - 2.0) < 0.36) return Goods(7.0, 9.0, float2((q.x - 1.15) / 0.9, (q.y - 1.64) / 0.72), foot, 0.9) * 1.2; if (abs(q.x - 3.1) < 0.26 && abs(q.y - 1.75) < 0.30) return Goods(2.0 + step(0.5, FRHash(float2(id, 3.0))) * 4.0, 8.0 - step(0.5, FRHash(float2(id, 3.0))) * 5.0, float2((q.x - 2.84) / 0.52, (q.y - 1.45) / 0.6), foot, 0.5); return lerp(half3(0.80, 0.84, 0.84), half3(0.40, 0.56, 0.58), step(q.y, 1.1) * step(0.03, abs(q.y - 1.0)));
                }
                if (kind == 4 || kind == 10)
                {   // stepped crates: round fruit, or flowers in buckets
                    if (q.y > 1.75) return q.y < 2.25 && frac(q.x / 0.5) < 0.8 ? Goods(5.0, 10.0, float2(frac(q.x / 0.5) / 0.8, (q.y - 1.75) / 0.5), foot, 0.4) : wall; float row = floor(q.y / 0.44), fy = frac(q.y / 0.44), k = floor(q.x / 0.62); float3 h = FRHash3(float2(k + row * 13.0, id)); if (fy < 0.20 || frac(q.x / 0.62) < 0.05) return half3(0.20, 0.42, 0.26);
                    float2 g = frac(float2(q.x + 0.045 * fmod(floor(q.y / 0.078), 2.0), q.y) / float2(0.09, 0.078)) - 0.5; float r = length(g); half3 fruit = kind == 4 ? Hue(h.x < 0.25 ? 0.01 : h.x < 0.5 ? 0.09 : h.x < 0.75 ? 0.14 : 0.26, 0.88, 0.80) : Hue(h.x * 0.25 + 0.83, 0.30 + 0.5 * h.y, 0.85); if (kind == 10 && fy < 0.5) return half3(0.14, 0.34, 0.12) * (0.7 + 0.6 * frac(q.x * 23.0)); return fruit * saturate(1.15 - r * 1.3) * (0.85 + 0.3 * g.y);
                }
                // boards with goods: each thing stands several times beside itself
                float hi = kind == 1 ? 0.34 : 0.40; if (q.y > 2.40) return kind == 0 && q.y < 2.85 ? Goods(6.0, 10.0, float2(frac(q.x / 1.3), (q.y - 2.40) / 0.45), foot, 1.3) * step(frac(q.x / 2.6), 0.5) + wall * step(0.5, frac(q.x / 2.6)) : wall; float row = floor(q.y / hi), fy = frac(q.y / hi); if (fy < 0.07) return board; fy = (fy - 0.07) / 0.93;
                if (kind == 1) { float w = 0.34, k = floor(q.x / w), m = FRHash(float2(k + row * 7.0, id)); if (fy > 0.86) return dark; return m < 0.72 ? Goods(floor(m * 4.1), 4.0, float2(frac(q.x / w), fy / 0.86), foot, w) : Goods(3.0 + floor(m * 99.0) % 5.0, 4.0, float2(frac(q.x / w), fy / 0.86), foot, w); }
                float wide = kind == 11 ? 0.24 : 0.17 + 0.10 * FRHash(float2(row, id + 1.0)), set = floor(q.x / (wide * 4.0)), fx = frac(q.x / wide); float3 h = FRHash3(float2(set + row * 31.0, id)); float top = lerp(0.62, 0.92, h.z); if (fy > top || fx < 0.05) return dark; float2 uv = float2((fx - 0.05) / 0.95, fy / top);
                if (kind == 5) return Goods(4.0 + floor(h.x * 3.99), 3.0, uv, foot, wide); if (kind == 11) { float r = length((uv - float2(0.5, 0.35)) * float2(1.0, 1.4)); return r < 0.46 ? lerp(half3(0.72, 0.44, 0.18), half3(0.45, 0.22, 0.08), r * 2.0) * (0.8 + 0.5 * uv.y) : dark; }
                if (kind == 7) return uv.y > 0.25 ? Goods(floor(h.x * 5.99), 9.0, float2(uv.x, (uv.y - 0.25) / 0.75), foot, wide) * 1.1 : half3(0.10, 0.10, 0.11); if (kind == 9) { float2 g = abs(uv - 0.5); return (g.x < 0.07 + 0.1 * h.y || g.y < 0.10 && uv.y < 0.9) ? lerp(Hue(h.x, 0.75, 0.55), half3(0.5, 0.5, 0.52), step(0.5, h.y)) : half3(0.50, 0.44, 0.36); }
                if (kind == 12) return Hue(h.x, 0.75, 0.75) * (length(uv - 0.5) < 0.28 ? 1.5 : 0.8) * (0.8 + 0.3 * uv.y);
                float pick = floor(h.x * 27.99); return Goods(fmod(pick, 8.0), floor(pick / 8.0), uv, foot, wide);
            }
            static const int TRADE[32] = { 3, 0, 11, 2, 3, 7, 3, 10, 7, 1, 0, 8, 4, 7, 3, 2, 5, 3, 6, 12, 3, 9, 9, 7, 3, 9, 8, 4, 3, 8, 9, 3 };
            half4 Frag(FRV i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float3 n = normalize(i.n), T = normalize(cross(n, float3(0, 1, 0))); float id = floor(i.uv.x / 4.0), x = i.uv.x - id * 4.0, y = i.uv.y; float3 h = FRHash3(float2(id, 11.0));
                float cell = floor(frac(h.z * 7.13) * 32.0); int kind = TRADE[(int)cell]; float pix = max(fwidth(y), 1e-4); float4 ns = FRNoise(float2(i.uv.x, y) / 6.0); half3 wall = lerp(half3(0.42, 0.40, 0.37), half3(0.62, 0.56, 0.47), h.y) * lerp(0.75, 1.05, ns.r) * lerp(0.7, 1.0, smoothstep(0.0, 0.7, y));
                bool shut = h.x > (_FRNight > 0.5 ? 0.74 : 0.90); float open = shut ? 0 : 1;
                if (x < 0.14 || x > 3.86 || y > 3.92) return FRShade(i, n, wall, 0, 0.25, 1, 0);                                              // piers and lintel
                if (y > 3.02)
                {   // the name board
                    float2 s = float2((x - 0.14) / 3.72, (y - 3.04) / 0.86);  half3 bg = Hue(h.x * 3.3 + 0.05, 0.75, lerp(0.10, 0.45, h.y)); if (h.z > 0.8) bg = half3(0.75, 0.73, 0.68);
                    float tx = SAMPLE_TEXTURE2D_GRAD(_SignTex, sampler_SignTex, (float2(fmod(cell, 4.0), 7.0 - floor(cell / 4.0)) + saturate(s)) / float2(4, 8), ddx(i.uv) * float2(0.067, 0.145), ddy(i.uv) * float2(0.067, 0.145)).r;
                    half3 ink = h.z > 0.8 ? half3(0.08, 0.08, 0.10) : lerp(half3(0.95, 0.93, 0.88), half3(1.0, 0.80, 0.22), step(0.5, frac(h.y * 9.0))); half3 c = lerp(bg, ink, tx);
                    return FRShade(i, n, c, 0, 0.45, 1, c * lerp(0.0, tx > 0.4 || h.z > 0.8 ? 1.9 : 0.55, saturate(_FRNight * 1.2)) * lerp(0.25, 1.0, open));
                }
                if (shut)
                {   // roller shutter
                    float w = frac(y / 0.085) - 0.5; float3 sn = normalize(n + float3(0, w * 0.9, 0)); return FRShade(i, sn, half3(0.30, 0.31, 0.32) * lerp(0.7, 1.05, ns.b), 0.55, 0.45, 0.6 + 0.4 * saturate(1 - abs(w) * 1.6), 0);
                }
                bool door = x > 2.75 && x < 3.75; float fr = 1; fr = min(fr, abs(x - 0.17) - 0.03); fr = min(fr, abs(x - 3.83) - 0.03); fr = min(fr, abs(y - 2.97) - 0.06); fr = min(fr, abs(x - 2.72) - 0.035); fr = min(fr, abs(x - 3.78) - 0.035);
                if (door) { fr = min(fr, abs(y - 2.25) - 0.035); fr = min(fr, y - 0.09); fr = min(fr, max(abs(x - 2.92) - 0.018, abs(y - 1.05) - 0.22)); } else { if (y < 0.42) return FRShade(i, n, Hue(h.x * 3.3 + 0.05, 0.35, 0.30) * lerp(0.7, 1.0, ns.r), 0, 0.5, 1, 0); fr = min(fr, abs(y - 0.45) - 0.035); fr = min(fr, abs(x - 1.44) - 0.02); }
                if (fr < 0) return FRShade(i, n, lerp(half3(0.05, 0.05, 0.055), half3(0.45, 0.46, 0.47), step(0.6, h.y)), 0.7, 0.55, 1, 0);
                // look through the glass into a box 4 m wide, 3 m high and 4-7 m deep
                float3 v = -GetWorldSpaceNormalizeViewDir(i.ws), d = float3(dot(v, T), v.y, max(dot(v, -n), 0.02)), o = float3(x, y, 0); float D = lerp(4.0, 7.0, h.z);
                float tx2 = ((d.x > 0 ? 4.0 : 0.0) - o.x) / (abs(d.x) < 1e-4 ? 1e-4 : d.x), ty = ((d.y > 0 ? 3.0 : 0.0) - o.y) / (abs(d.y) < 1e-4 ? 1e-4 : d.y), tz = D / d.z, t = min(tz, min(tx2, ty)); float3 q = o + d * t;
                half3 room = Hue(h.y * 2.7, 0.18, 0.72), c; half3 e = 0;
                float foot = pix * (1.0 + q.z / max(0.5, distance(i.ws, _WorldSpaceCameraPos))); if (t == tz) c = Shelves(q.xy, id, room, kind, foot); else if (t == tx2) c = frac(h.x * 5.3 + (d.x > 0 ? 0.5 : 0.0)) > 0.45 ? room * (q.y < 0.95 ? 0.55 : 1.0) * (abs(q.y - 0.97) < 0.03 ? 0.4 : 1.0) : Shelves(float2(d.x > 0 ? q.z : 8.0 - q.z, q.y), id + (d.x > 0 ? 5.0 : 9.0), room, kind == 3 || kind == 8 ? kind : kind, foot);
                else if (d.y < 0) { float2 k = floor(q.xz / 0.4); c = lerp(half3(0.42, 0.40, 0.37), half3(0.56, 0.54, 0.50), fmod(abs(k.x + k.y), 2.0)); }
                else { float2 k = abs(frac(float2(q.x / 2.0, q.z / 1.6)) - 0.5); c = half3(0.7, 0.7, 0.68); if (k.x < 0.32 && k.y < 0.05) e = half3(5.0, 4.7, 4.2); }
                // a counter in front of the back wall
                float zc = D * 0.62, tc = zc / d.z; float3 qc = o + d * tc; if (tc < t && qc.y < 1.02 && qc.x > 0.5 && qc.x < 2.6) { c = lerp(half3(0.30, 0.19, 0.11), half3(0.55, 0.53, 0.50), step(0.96, qc.y)); e = 0; q = qc; }
                // tables and stools of an eating place, low islands of goods in the others
                float z1 = 1.15 + 0.5 * h.y, t1 = z1 / d.z; float3 q1 = o + d * t1; if (t1 < t && t1 < tc + step(1.02, qc.y) * 99.0 && q1.x > 0.35 && q1.x < 2.5)
                {
                    float u = frac(q1.x / 1.05) * 1.05 - 0.525; if (kind == 3) { if (abs(q1.y - 0.74) < 0.018 && abs(u) < 0.34 || abs(u) < 0.025 && q1.y < 0.74 || abs(abs(u) - 0.42) < 0.13 && abs(q1.y - 0.45) < 0.02 || abs(abs(u) - 0.42) < 0.02 && q1.y < 0.45) { c = abs(q1.y - 0.74) < 0.018 ? half3(0.80, 0.78, 0.72) : half3(0.48, 0.20, 0.12); e = 0; q = q1; } }
                    else if (kind != 8 && kind != 6 && q1.y < 0.92) { c = q1.y > 0.88 ? half3(0.6, 0.6, 0.58) : Shelves(float2(q1.x, q1.y), id + 21.0, room, kind == 2 ? 12 : kind, foot) * (kind == 2 ? 0.7 : 1.0); e = 0; q = q1; }
                }
                float light = lerp(0.42, 0.95, _FRNight); half3 warm = lerp(half3(1.0, 0.86, 0.66), half3(0.92, 0.97, 1.0), step(0.55, h.z)); c = c * warm * light * lerp(1.0, 0.45, saturate(q.z / D)) * (0.55 + 0.45 * saturate(q.y / 2.2)) + e * light;
                // a poster on the glass here and there
                if (h.y > 0.62 && !door && x > 0.34 && x < 0.98 && y > 1.52 && y < 2.16) { half3 p = Goods(h.x < 0.5 ? 6.0 : 3.0 + floor(h.z * 4.99), h.x < 0.5 ? 10.0 : 4.0, float2((x - 0.34) / 0.64, (y - 1.52) / 0.64), pix, 0.64); return FRShade(i, n, p * 0.85, 0, 0.55, 1, p * 0.5 * _FRNight); }
                return FRShade(i, n, half3(0.02, 0.022, 0.022), 0, 0.965, 1, c * 0.86);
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
            float4 _BaseColor;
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
            float4 _BaseColor;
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
            float4 _BaseColor;
            CBUFFER_END
            #include "Assets/Resources/Shaders/FRPasses.hlsl"
            ENDHLSL
        }
    }
}
