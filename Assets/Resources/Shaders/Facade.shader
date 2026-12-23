Shader "FreeRoam/Facade"
{
    Properties
    {
        _BaseMap ("Colour", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _MetallicGlossMap ("Metal R, smooth A", 2D) = "black" {}
        _OcclusionMap ("Occlusion", 2D) = "white" {}
        _EmissionMap ("Lit windows", 2D) = "black" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _UVScale ("Texture repeats per UV unit", Vector) = (1,1,0,0)
        _HasEmission ("Has a lit-window map", Float) = 0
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
            float4 _BaseColor, _UVScale; float _HasEmission;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_MetallicGlossMap); TEXTURE2D(_OcclusionMap);
            #define SMP(t, uv) SAMPLE_TEXTURE2D(t, sampler_BaseMap, uv)
            TEXTURE2D(_EmissionMap);
            half4 Frag(FRV i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float2 uv = i.uv * _UVScale.xy; float3 n = normalize(i.n); float h = abs(n.x) > abs(n.z) ? i.ws.z : i.ws.x;
                half4 ms = SMP(_MetallicGlossMap, uv); half3 c = SMP(_BaseMap, uv).rgb * _BaseColor.rgb; float3 t = UnpackNormal(SMP(_BumpMap, uv));
                float3 T = normalize(i.t.xyz), Bt = cross(n, T) * i.t.w, nn = normalize(T * t.x + Bt * t.y + n * t.z);
                float2 blk = floor((i.ws.xz - n.xz * 0.5 + 432.0) / 54.0); float3 r = FRHash3(blk + 3.0); half glass = smoothstep(0.45, 0.75, ms.a);
                // every block weathers and is painted a little differently; walls darken below ledges and toward the street
                half3 tint = lerp(half3(0.86, 0.90, 0.96), half3(1.08, 1.00, 0.90), r.x) * lerp(0.82, 1.08, r.y); float4 n1 = FRNoise(float2(h, i.ws.y) / 29.0); float run = FRNoise(float2(h / 4.7, i.ws.y / 95.0 + r.z)).b;
                half3 wall = c * tint * lerp(0.80, 1.08, n1.r) * (1.0 - 0.30 * smoothstep(0.60, 0.97, run)) * lerp(0.78, 1.0, smoothstep(2.0, 14.0, i.ws.y));
                c = lerp(wall, c * 0.75, glass); half s = lerp(ms.a, max(ms.a, 0.90), glass); s = lerp(s, max(s, 0.5), _FRWet * 0.4 * (1 - glass));
                half3 e = 0; if (_HasEmission > 0.5 && _FRWin > 0.001) { float v = FRNoise(float2(h, i.ws.y) / 21.0 + r.xy).b; e = SMP(_EmissionMap, uv).rgb * _FRWin * lerp(0.15, 2.0, v * v); }
                // panes mirror the sky above the opposite roofs, which a street-level reflection map cannot see
                float3 vd = GetWorldSpaceNormalizeViewDir(i.ws), rf = reflect(-vd, nn); rf.y = abs(rf.y) + 0.15; half fres = 0.05 + 0.70 * pow(1.0 - saturate(dot(vd, nn)), 4.0);
                e += glass * (fres + 0.10) * SampleSH(normalize(rf)) * smoothstep(0.0, 45.0, i.ws.y + 14.0);
                return FRShade(i, nn, c, ms.r * 0.8, s, SMP(_OcclusionMap, uv).r, e);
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
            float4 _BaseColor, _UVScale; float _HasEmission;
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
            float4 _BaseColor, _UVScale; float _HasEmission;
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
            float4 _BaseColor, _UVScale; float _HasEmission;
            CBUFFER_END
            #include "Assets/Resources/Shaders/FRPasses.hlsl"
            ENDHLSL
        }
    }
}
