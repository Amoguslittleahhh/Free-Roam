// Motion and distance of what the camera sees, at half resolution; of the points under each texel the nearest one counts (thin things in front keep their motion). See FrameGen.cs.
Shader "FreeRoam/FrameGenMove"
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
            TEXTURE2D_X(_MoveIn); TEXTURE2D_X_FLOAT(_DepthIn); float4 _InSize;
            float4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; int2 c = (int2)(uv * _InSize.xy), best = c; float d = UNITY_RAW_FAR_CLIP_VALUE;
                for (int k = 0; k < 5; k++) { int2 q = clamp(c + (k == 0 ? int2(0, 0) : int2((k & 1) * 2 - 1, (k > 2) * 2 - 1)), 0, (int2)_InSize.xy - 1); float e = LOAD_TEXTURE2D_X_LOD(_DepthIn, q, 0).r;
                #if UNITY_REVERSED_Z
                    if (e > d)
                #else
                    if (e < d)
                #endif
                    { d = e; best = q; } }
                return float4(LOAD_TEXTURE2D_X_LOD(_MoveIn, best, 0).rg, LinearEyeDepth(d, _ZBufferParams), 1);
            }
            ENDHLSL
        }
    }
}
