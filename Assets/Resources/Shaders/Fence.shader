Shader "FreeRoam/Fence"
{
    // Wire: chain link and welded mesh, cut out of flat panels. uv in metres; the packed colour and which weave come in the second pair
    Properties { _BaseColor ("Colour", Color) = (0.5,0.52,0.54,1) _Pitch ("Metres between the wires", Float) = 0.06 _Wire ("Half a wire", Float) = 0.0022 _Weave ("0 chain link, 1 welded", Float) = 0 _NoiseTex ("Noise", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" } Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #include "Assets/Resources/Shaders/FRCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor; float _Pitch, _Wire, _Weave;
        CBUFFER_END
        // how much of the pixel is wire; far away a steady haze of dots takes the place of wires thinner than a pixel
        float Cover(float2 uv) { float2 a = _Weave > 0.5 ? uv : float2(uv.x + uv.y, uv.x - uv.y) * 0.7071; float2 f = max(fwidth(a), 1e-5), r = abs(frac(a / _Pitch) - 0.5) * _Pitch; r = _Pitch * 0.5 - r; float2 c = saturate((_Wire - r) / f + 0.5) * min(1.0, 2.0 * _Wire / f); return max(c.x, c.y); }
        void Cut(float2 uv, float2 px) { clip(Cover(uv) - lerp(0.12, 0.62, frac(52.9829189 * frac(dot(floor(px), float2(0.06711056, 0.00583715)))))); }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex FRVert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            half4 Frag(FRV i, bool face : SV_IsFrontFace) : SV_Target { Cut(i.uv, i.positionCS.xy); float3 n = normalize(i.n) * (face ? 1 : -1); return FRShade(i, normalize(n + float3(0, 0.5, 0)), _BaseColor.rgb * lerp(0.75, 1.05, FRNoise(i.uv / 1.7).r), 0.5, 0.45, 1, 0); }
            ENDHLSL
        }
        Pass { Name "DepthOnly" Tags { "LightMode" = "DepthOnly" } ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex FRVert
            #pragma fragment Fr
            #pragma multi_compile_instancing
            half Fr(FRV i) : SV_Target { Cut(i.uv, i.positionCS.xy); return i.positionCS.z; }
            ENDHLSL
        }
        Pass { Name "DepthNormals" Tags { "LightMode" = "DepthNormals" } ZWrite On
            HLSLPROGRAM
            #pragma vertex FRVert
            #pragma fragment Fr
            #pragma multi_compile_instancing
            half4 Fr(FRV i) : SV_Target { Cut(i.uv, i.positionCS.xy); return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
}
