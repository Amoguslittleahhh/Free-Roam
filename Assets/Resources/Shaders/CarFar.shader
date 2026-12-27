// A car seen from afar in one piece: colours in the corners (alpha says what it is: 0 as it is, 0.25 paint, 0.5 head lamp, 0.75 tail lamp, 1 glass), uv = smoothness and metal. Made by CarShadows.
Shader "FreeRoam/CarFar"
{
    Properties
    {
        _Paint ("Paint", Color) = (0.5,0.5,0.5,1)
        [HDR] _Head ("Head lamps", Color) = (0,0,0,1)
        [HDR] _Tail ("Tail lamps", Color) = (0,0,0,1)
        _NoiseTex ("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off
        Pass
        {
            Name "ForwardLit" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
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
            float4 _Paint, _Head, _Tail;
            CBUFFER_END
            struct In { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 col : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            FRV Vert(In v)
            {
                FRV o = (FRV)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.ws = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv; o.nos = v.col.rgb; o.os = float3(v.col.a, 0, 0); o.fog = ComputeFogFactor(o.positionCS.z); return o;
            }
            half4 Frag(FRV i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float3 n = normalize(i.n); if (dot(n, _WorldSpaceCameraPos - i.ws) < 0) n = -n; float k = i.os.x * 4.0; half3 c = i.nos, e = 0; half s = i.uv.x, m = i.uv.y;
                if (k > 3.5) { c = half3(0.012, 0.014, 0.016); s = 0.92; m = 0; } else if (k > 2.5) e = _Tail.rgb; else if (k > 1.5) e = _Head.rgb; else if (k > 0.5) { c = _Paint.rgb; s = 0.84; m = 0.25; }
                return FRShade(i, n, c, m, s, 1, e);
            }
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
            float4 _Paint, _Head, _Tail;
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
            float4 _Paint, _Head, _Tail;
            CBUFFER_END
            #include "Assets/Resources/Shaders/FRPasses.hlsl"
            ENDHLSL
        }
        // where it was a frame ago, for the pictures between two real ones
        UsePass "Hidden/Universal Render Pipeline/ObjectMotionVectorFallback/MOTIONVECTORS"
    }
}
