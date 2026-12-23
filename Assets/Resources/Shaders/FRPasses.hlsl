// depth, depth + normals and shadow passes shared by the FreeRoam shaders (each shader declares its own UnityPerMaterial block first)
#ifndef FR_PASSES
#define FR_PASSES
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
float3 _LightDirection, _LightPosition;
FRV FRShadowVert(FRIn v)
{
    FRV o = (FRV)0; UNITY_SETUP_INSTANCE_ID(v); float3 p = TransformObjectToWorld(v.positionOS.xyz), n = TransformObjectToWorldNormal(v.normalOS);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 l = normalize(_LightPosition - p);
#else
    float3 l = _LightDirection;
#endif
    o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l))); return o;
}
half4 FRNone(FRV i) : SV_Target { return 0; }
half FRDepth(FRV i) : SV_Target { return i.positionCS.z; }
half4 FRNormals(FRV i) : SV_Target { return half4(NormalizeNormalPerPixel(i.n), 0); }
#endif
