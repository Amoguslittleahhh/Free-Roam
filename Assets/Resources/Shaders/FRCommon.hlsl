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

half4 FRShade(FRV i, float3 n, half3 albedo, half metallic, half smoothness, half occlusion, half3 emission)
{
    InputData d = (InputData)0;
    d.positionWS = i.ws; d.positionCS = i.positionCS; d.normalWS = normalize(n); d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
    d.shadowCoord = TransformWorldToShadowCoord(i.ws); d.fogCoord = InitializeInputDataFog(float4(i.ws, 1.0), i.fog);
    d.bakedGI = SampleSH(d.normalWS); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.shadowMask = half4(1, 1, 1, 1);
    SurfaceData s = (SurfaceData)0;
    s.albedo = saturate(albedo); s.metallic = metallic; s.smoothness = saturate(smoothness); s.occlusion = occlusion; s.emission = emission; s.alpha = 1; s.normalTS = half3(0, 0, 1);
    half4 c = UniversalFragmentPBR(d, s); c.rgb = MixFog(c.rgb, d.fogCoord); c.a = 1; return c;
}
#endif
