// what the shaders of the buildings share: thin lines that stay thin at any distance, brick, tiles, plaster
#ifndef FR_BUILD
#define FR_BUILD
#include "Assets/Resources/Shaders/FRCommon.hlsl"
float FRBand(float x, float a, float b, float f) { return saturate(min(x - a, b - x) / f + 0.5); }                                  // 1 between a and b; f: metres in a pixel
float FRLine(float x, float at, float hw, float f) { return saturate((hw - abs(x - at)) / f + 0.5) * min(1.0, 2.0 * hw / f); }      // a line 2 hw wide, paler (not wider) when it is thinner than a pixel
float FRRepeat(float x, float p, float hw, float f) { return FRLine((frac(x / p + 0.5) - 0.5) * p, 0.0, hw, f); }                      // the same every p metres
half3 FRHue(float h, float s, float v) { half3 k = saturate(abs(frac(h + float3(0, 0.6667, 0.3333)) * 6.0 - 3.0) - 1.0); return v * lerp(1.0, k, s); }
half4 FRShadeAt(float3 ws, float4 cs, float fog, float3 n, half3 c, half m, half s, half o, half3 e) { FRV i = (FRV)0; i.ws = ws; i.positionCS = cs; i.fog = fog; return FRShade(i, n, c, m, s, o, e); }

// one surface: colour, smoothness, metal, and how far its normal leans to the right (x) and up (y)
struct FRSurf { half3 c; half s, m, o; float2 t; };

// bricks 225 x 75 mm in stretcher bond
void FRBrick(inout FRSurf g, float2 p, float f)
{
    float near = saturate(1.6 - f / 0.022); float row = floor(p.y / 0.075); float2 q = float2(p.x / 0.225 + 0.5 * fmod(abs(row), 2.0), p.y / 0.075), id = float2(floor(q.x), row), r = (frac(q) - 0.5) * float2(0.225, 0.075);
    float3 h = FRHash3(id + 71.0); half3 b = g.c * lerp(0.74, 1.20, h.x) * lerp(half3(1.0, 0.94, 0.90), half3(1.04, 1.0, 1.0), h.y); float2 e = float2(0.1075, 0.0325) - abs(r); float m = 1.0 - saturate(min(e.x, e.y) / max(f, 0.003) + 0.5);
    half3 avg = g.c * 0.97 * 0.86 + half3(0.42, 0.40, 0.37) * 0.14; g.c = lerp(avg, lerp(b, half3(0.44, 0.42, 0.39), m), near);
    float2 k = saturate(1.0 - e / 0.007) * sign(r); g.t += k * 0.55 * near * (1.0 - m); g.s = 0.12; g.o *= 1.0 - 0.35 * m * near;
}
// ceramic tiles or stone slabs of this size with 3 mm joints
void FRTiles(inout FRSurf g, float2 p, float2 size, float f, half joint)
{
    float near = saturate(1.6 - f / (size.x * 0.25)); float2 q = p / size, id = floor(q), r = (frac(q) - 0.5) * size; float3 h = FRHash3(id + 13.0); float2 e = size * 0.5 - 0.0025 - abs(r); float m = 1.0 - saturate(min(e.x, e.y) / max(f, 0.0015) + 0.5);
    g.c = lerp(g.c * 0.97, lerp(g.c * lerp(0.90, 1.08, h.x), g.c * joint, m * min(1.0, 0.005 / max(f, 0.001))), near); g.t += (h.yz - 0.5) * 0.035 * near + saturate(1.0 - e / 0.004) * sign(r) * 0.4 * near * (1.0 - m); g.s = lerp(g.s, 0.2, m * near);
}
// rendered and painted concrete: hand-made unevenness, patches of repainting, rain streaks, dirt at the foot
void FRPlaster(inout FRSurf g, float2 p, float y, float f)
{
    float4 a = FRNoise(p / 13.0), b = FRNoise(p / 2.9 + 0.31); float near = saturate(1.5 - f / 0.02); g.c *= lerp(0.90, 1.05, a.r) * lerp(0.965, 1.03, b.r);
    float run = FRNoise(float2(p.x / 2.6, p.y / 46.0)).b, fine = FRNoise(float2(p.x / 0.55, p.y / 21.0 + 0.4)).g; g.c *= lerp(half3(1, 1, 1), half3(0.80, 0.79, 0.74), smoothstep(0.52, 0.95, run) * lerp(0.35, 1.0, fine));
    g.c = lerp(g.c * half3(0.66, 0.62, 0.55), g.c, smoothstep(0.0, 0.9, y + b.g * 0.7 - 0.1));
    if (near > 0.0) { float4 d = FRNoise(p / 0.43), e = FRNoise(p / 0.43 + float2(0.012, 0.0)), u = FRNoise(p / 0.43 + float2(0.0, 0.012)); g.t += float2(d.r - e.r, d.r - u.r) * 0.55 * near; g.c *= lerp(1.0, lerp(0.94, 1.04, d.a), near); }
}
#endif
