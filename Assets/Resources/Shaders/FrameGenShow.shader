// The picture between two real ones, drawn from both along the motion FrameGen.compute has decided on. See FrameGen.cs.
Shader "FreeRoam/FrameGenShow"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            TEXTURE2D(_GenA); TEXTURE2D(_GenB); TEXTURE2D(_GenWay); float _GenPaint;
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; float3 w = SAMPLE_TEXTURE2D_LOD(_GenWay, sampler_PointClamp, uv, 0).xyz; bool guess = w.z > 1.5; if (guess) w.z -= 2.0;
                half3 a = SAMPLE_TEXTURE2D_LOD(_GenA, sampler_LinearClamp, uv - 0.5 * w.xy, 0).rgb, b = SAMPLE_TEXTURE2D_LOD(_GenB, sampler_LinearClamp, uv + 0.5 * w.xy, 0).rgb, c = lerp(b, a, w.z);
                if (_GenPaint > 1.5) c = lerp(c, guess ? half3(1, 0, 0) : w.z > 0.9 ? half3(0, 0, 1) : w.z < 0.1 ? half3(0, 1, 0) : c, 0.6);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
