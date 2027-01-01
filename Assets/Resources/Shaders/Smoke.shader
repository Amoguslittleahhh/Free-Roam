// Smoke, as cheap as it can be: one look at the picture, the colour of the particle, the haze. (The particle shader of the pipeline took four times as long for the same.)
Shader "FreeRoam/Smoke"
{
    Properties { _BaseMap ("Picture", 2D) = "white" {} _Dst ("Blend to", Float) = 10 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" } Blend SrcAlpha [_Dst] ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float _Dst; CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; }; struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            V Vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.c = i.c; o.c.rgb = MixFog(o.c.rgb, ComputeFogFactor(o.p.z)); o.uv = i.uv; return o; }
            half4 Frag(V i) : SV_Target { half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); return half4(t.rgb * i.c.rgb, t.a * i.c.a); }
            ENDHLSL
        }
    }
}
