// Puts the pictures on the screen: pass 0 the calculated one between two real ones, drawn from both along the motion FrameGen.compute has decided on; pass 1 a real one. See FrameGen.cs.
// Both read the pictures with the same sharp filter (Catmull-Rom), so that calculated and real pictures are equally crisp: a softer one in between, 60 times a second, is seen as shimmering.
Shader "FreeRoam/FrameGenShow"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
            #pragma target 4.5
            #pragma vertex Vert
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            TEXTURE2D(_GenA); TEXTURE2D(_GenB); TEXTURE2D(_GenWay); float4 _GenA_TexelSize, _GenWay_TexelSize; float _GenPaint;
            // Catmull-Rom in five samples (the corners, which hardly count, are left out), kept within what lies around: no bright or dark rims
            half3 Sharp(TEXTURE2D_PARAM(t, s), float2 uv, float4 size)
            {
                float2 p = uv * size.zw, c = floor(p - 0.5) + 0.5, f = p - c; float2 w0 = f * (-0.5 + f * (1.0 - 0.5 * f)), w1 = 1.0 + f * f * (-2.5 + 1.5 * f), w2 = f * (0.5 + f * (2.0 - 1.5 * f)), w3 = f * f * (-0.5 + 0.5 * f);
                float2 w12 = w1 + w2, p0 = (c - 1.0) * size.xy, p3 = (c + 2.0) * size.xy, p12 = (c + w2 / w12) * size.xy;
                half3 m = SAMPLE_TEXTURE2D_LOD(t, s, p12, 0).rgb, n = SAMPLE_TEXTURE2D_LOD(t, s, float2(p12.x, p0.y), 0).rgb, d = SAMPLE_TEXTURE2D_LOD(t, s, float2(p12.x, p3.y), 0).rgb, l = SAMPLE_TEXTURE2D_LOD(t, s, float2(p0.x, p12.y), 0).rgb, r = SAMPLE_TEXTURE2D_LOD(t, s, float2(p3.x, p12.y), 0).rgb;
                float a = w12.x * w0.y, b = w0.x * w12.y, e = w12.x * w12.y, g = w3.x * w12.y, h = w12.x * w3.y; half3 v = (n * a + l * b + m * e + r * g + d * h) / (a + b + e + g + h);
                return clamp(v, min(m, min(min(n, d), min(l, r))), max(m, max(max(n, d), max(l, r))));
            }
        ENDHLSL
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma fragment Frag
            half3 Soft(TEXTURE2D_PARAM(t, s), float2 uv) { return SAMPLE_TEXTURE2D_LOD(t, s, uv, 0).rgb; }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; float3 w = SAMPLE_TEXTURE2D_LOD(_GenWay, sampler_PointClamp, uv, 0).xyz;
                // the motion is known at every second point only. Along the outline of a thing the four points around disagree: the one along which both pictures show the same colour is right here
                float4 mx = GATHER_RED_TEXTURE2D(_GenWay, sampler_PointClamp, uv), my = GATHER_GREEN_TEXTURE2D(_GenWay, sampler_PointClamp, uv), mz = GATHER_BLUE_TEXTURE2D(_GenWay, sampler_PointClamp, uv);
                float2 spread = max(float2(max(mx.x, mx.y), max(my.x, my.y)), float2(max(mx.z, mx.w), max(my.z, my.w))) - min(float2(min(mx.x, mx.y), min(my.x, my.y)), float2(min(mx.z, mx.w), min(my.z, my.w)));
                UNITY_BRANCH if (dot(spread * _GenA_TexelSize.zw, 1.0) > 0.75)
                {
                    float best = 1e9; float3 pick = w;
                    for (int k = 0; k < 4; k++)
                    {
                        float3 c = float3(mx[k], my[k], mz[k]); float z = c.z > 1.5 ? c.z - 2.0 : c.z; float3 d = Soft(TEXTURE2D_ARGS(_GenA, sampler_LinearClamp), uv - 0.5 * c.xy) - Soft(TEXTURE2D_ARGS(_GenB, sampler_LinearClamp), uv + 0.5 * c.xy);
                        float cost = (abs(z - 0.5) > 0.1 ? 0.10 : dot(abs(d), 1.0)) - (all(c == w) ? 0.05 : 0.0); if (cost < best) { best = cost; pick = c; }   // (what is seen in one picture only has nothing to be compared with: it wins when nothing else fits well)
                    }
                    w = pick;
                }
                bool guess = w.z > 1.5; if (guess) w.z -= 2.0;
                half3 a = Sharp(TEXTURE2D_ARGS(_GenA, sampler_LinearClamp), uv - 0.5 * w.xy, _GenA_TexelSize), b = Sharp(TEXTURE2D_ARGS(_GenB, sampler_LinearClamp), uv + 0.5 * w.xy, _GenA_TexelSize), c = lerp(b, a, w.z);
                if (_GenPaint > 1.5) c = lerp(c, guess ? half3(1, 0, 0) : w.z > 0.9 ? half3(0, 0, 1) : w.z < 0.1 ? half3(0, 1, 0) : c, 0.6);
                return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { return half4(Sharp(TEXTURE2D_ARGS(_GenA, sampler_LinearClamp), i.texcoord, _GenA_TexelSize), 1); }
            ENDHLSL
        }
    }
}
