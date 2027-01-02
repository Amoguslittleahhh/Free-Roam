#ifndef FR_COMMON
#define FR_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
float _FRWet, _FRRain, _FRNight, _FRWin;   // set by DayNight: ground wetness, rain now, darkness 0..1, lit windows 0..1

struct FRIn { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct FRV
{
    float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float4 t : TEXCOORD3; float3 os : TEXCOORD4; float3 nos : TEXCOORD5; float fog : TEXCOORD6;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

FRV FRVert(FRIn v)
{
    FRV o = (FRV)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
    o.ws = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.ws);
    o.n = TransformObjectToWorldNormal(v.normalOS); o.t = float4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
    o.uv = v.uv; o.os = v.positionOS.xyz; o.nos = v.normalOS; o.fog = ComputeFogFactor(o.positionCS.z); return o;
}

float4 FRNoise(float2 uv) { return SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv); }
float FRHash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
float3 FRHash3(float2 p) { return float3(FRHash(p), FRHash(p + 17.17), FRHash(p + 41.71)); }

// what the street lamps and shop windows beyond the real lights throw on a surface (NightGlow.cs); _FRGlowSize: 1 / metres of the map, reach of the real lights, on
TEXTURE2D(_FRGlowMap); SAMPLER(sampler_FRGlowMap); float4 _FRGlowSize;
half3 FRGlow(float3 ws, half3 n)
{
    [branch] if (_FRNight < 0.02 || _FRGlowSize.z < 0.5 || ws.y > 14.0) return 0;
    half2 g = SAMPLE_TEXTURE2D_LOD(_FRGlowMap, sampler_FRGlowMap, ws.xz * _FRGlowSize.x + 0.5, 0).rg; float2 d = ws.xz - _WorldSpaceCameraPos.xz; half away = smoothstep(_FRGlowSize.y * 0.55, _FRGlowSize.y, sqrt(dot(d, d)));
    half lamp = g.r * (0.35 + 0.65 * away) * (0.42 + 0.58 * saturate(n.y)) * (n.y < -0.5 ? 0.35 : 1.0) * smoothstep(13.0, 6.5, ws.y), shop = g.g * (0.5 + 0.5 * abs(n.y)) * smoothstep(5.5, 2.5, ws.y);
    return (lamp * half3(1.95, 1.62, 1.18) + shop * half3(1.10, 0.98, 0.80)) * _FRNight;
}

// A corner without a direction, or a division that went wrong, gives "not a number", and one such point is smeared by the glow into a white ball of half the screen. No surface may hand one on.
bool FRBad(float3 v) { uint3 e = asuint(v) & 0x7f800000u; return e.x == 0x7f800000u || e.y == 0x7f800000u || e.z == 0x7f800000u; }

half4 FRShade(FRV i, float3 n, half3 albedo, half metallic, half smoothness, half occlusion, half3 emission)
{
    InputData d = (InputData)0;
    d.positionWS = i.ws; d.positionCS = i.positionCS; d.normalWS = dot(n, n) > 1e-8 && !FRBad(n) ? normalize(n) : float3(0, 1, 0); d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
    d.shadowCoord = TransformWorldToShadowCoord(i.ws); d.fogCoord = InitializeInputDataFog(float4(i.ws, 1.0), i.fog);
    d.bakedGI = SampleSH(d.normalWS); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.shadowMask = half4(1, 1, 1, 1);
    SurfaceData s = (SurfaceData)0;
    s.albedo = saturate(albedo); s.metallic = metallic; s.smoothness = saturate(smoothness); s.occlusion = occlusion; s.emission = emission + s.albedo * (1.0 - metallic * 0.8) * FRGlow(i.ws, d.normalWS); s.alpha = 1; s.normalTS = half3(0, 0, 1);
    half4 c = UniversalFragmentPBR(d, s); if (FRBad(c.rgb)) c.rgb = FRBad(s.albedo) ? 0.05 : s.albedo * max(d.bakedGI, 0.02); c.rgb = MixFog(c.rgb, d.fogCoord); c.a = 1; return c;
}
#endif
