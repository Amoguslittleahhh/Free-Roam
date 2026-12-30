// The soft dark edge where furniture stands on a floor and a floor meets a wall: it only darkens what is already there. uv.x: 1 at the thing, 0 where the shade ends; uv.y: how dark.
Shader "FreeRoam/IndoorShade"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" }
        Pass
        {
            Name "Shade" Tags { "LightMode" = "UniversalForward" }
            Blend Zero OneMinusSrcAlpha ZWrite Off ZTest LEqual Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; }; struct B { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            B Vert(A v) { B o; o.p = TransformObjectToHClip(v.p.xyz); o.uv = v.uv; return o; }
            half4 Frag(B i) : SV_Target { float x = saturate(i.uv.x); return half4(0, 0, 0, x * x * (3.0 - 2.0 * x) * i.uv.y); }
            ENDHLSL
        }
    }
}
