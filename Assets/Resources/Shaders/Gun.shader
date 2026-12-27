Shader "FreeRoam/Gun"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (0.05,0.05,0.05,1)
        _Metallic ("Metallic", Float) = 0
        _Smoothness ("Smoothness", Float) = 0.4
        _Kind ("0 polymer, 1 steel, 2 wood", Float) = 0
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
            float4 _BaseColor; float _Metallic, _Smoothness, _Kind;
            CBUFFER_END

            half4 Frag(FRV i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float3 n = normalize(i.n), a = abs(normalize(i.nos)), p = i.os; float2 uv = a.x > a.y && a.x > a.z ? p.zy : a.y > a.z ? p.xz : p.xy; half3 c = _BaseColor.rgb; float s = _Smoothness, m = _Metallic; float3 b = 0;
                float4 big = FRNoise(uv * 5.0), mid = FRNoise(uv * 19.0 + 0.3), fine = FRNoise(uv * 60.0); float near = saturate(1.6 - distance(_WorldSpaceCameraPos, i.ws) * 0.35);
                if (_Kind < 0.5) { c *= lerp(0.90, 1.12, big.r); s += (big.b - 0.5) * 0.12; b = (float3(fine.a, FRNoise(uv * 60.0 + 0.5).a, fine.r) - 0.5) * 0.16 * near; }                          // moulded grain, shinier where hands polish it
                else if (_Kind < 1.5) { float scr = smoothstep(0.93, 1.0, FRNoise(float2(uv.x * 2.0, uv.y * 38.0)).r); c = c * lerp(0.85, 1.2, big.r) + scr * 0.10 * mid.r * near; s += (mid.b - 0.5) * 0.14 - scr * 0.08; b = (fine.rar - 0.5) * 0.05 * near; }
                else { float2 g = float2(p.z * 3.0, (p.y + p.x * 0.7) * 26.0) + (big.r - 0.5) * 0.35; float gr = FRNoise(g).r; c *= lerp(0.45, 1.35, gr); s += (gr - 0.5) * 0.12; b = (fine.rga - 0.5) * 0.05 * near; }
                return FRShade(i, n + b, c, m, s, 1, 0);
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
            float4 _BaseColor; float _Metallic, _Smoothness, _Kind;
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
            float4 _BaseColor; float _Metallic, _Smoothness, _Kind;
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
            float4 _BaseColor; float _Metallic, _Smoothness, _Kind;
            CBUFFER_END
            #include "Assets/Resources/Shaders/FRPasses.hlsl"
            ENDHLSL
        }
        // where it was a frame ago, for the pictures between two real ones
        UsePass "Hidden/Universal Render Pipeline/ObjectMotionVectorFallback/MOTIONVECTORS"
    }
}
