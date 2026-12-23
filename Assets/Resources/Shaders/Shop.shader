Shader "FreeRoam/Shop"
{
    Properties
    {
        _SignTex ("Shop signs", 2D) = "black" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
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
            float4 _BaseColor;
            CBUFFER_END
            TEXTURE2D(_SignTex); SAMPLER(sampler_SignTex);
            // uv: x runs to the viewer's right along the wall, 4 units per shop unit (whole numbers of units per wall); y = metres above the pavement
            half3 Hue(float h, float s, float v) { half3 k = saturate(abs(frac(h + float3(0, 0.6667, 0.3333)) * 6.0 - 3.0) - 1.0); return v * lerp(1.0, k, s); }
            half3 Shelves(float2 q, float id, half3 wall)
            {   // stocked shelving: a board every 0.42 m with rows of goods on it
                float row = floor(q.y / 0.42), fy = frac(q.y / 0.42); if (q.y > 2.35) return wall; if (fy < 0.07) return half3(0.42, 0.36, 0.28);
                float w = lerp(0.07, 0.42, FRHash(float2(row * 0.37, id))), col = floor(q.x / w), fx = frac(q.x / w); float3 h = FRHash3(float2(col + row * 57.0, id)); float top = lerp(0.45, 0.93, h.x);
                return fy < top && fx > 0.07 ? Hue(h.y, 0.55 * h.z + 0.1, lerp(0.25, 0.85, h.x)) * lerp(0.8, 1.05, fx) : wall * 0.35;
            }
            half4 Frag(FRV i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float3 n = normalize(i.n), T = normalize(cross(n, float3(0, 1, 0))); float id = floor(i.uv.x / 4.0), x = i.uv.x - id * 4.0, y = i.uv.y; float3 h = FRHash3(float2(id, 11.0));
                float4 ns = FRNoise(float2(i.uv.x, y) / 6.0); half3 wall = lerp(half3(0.42, 0.40, 0.37), half3(0.62, 0.56, 0.47), h.y) * lerp(0.75, 1.05, ns.r) * lerp(0.7, 1.0, smoothstep(0.0, 0.7, y));
                bool shut = h.x > (_FRNight > 0.5 ? 0.55 : 0.90); float open = shut ? 0 : 1;
                if (x < 0.14 || x > 3.86 || y > 3.92) return FRShade(i, n, wall, 0, 0.25, 1, 0);                                              // piers and lintel
                if (y > 3.02)
                {   // the name board
                    float2 s = float2((x - 0.14) / 3.72, (y - 3.04) / 0.86); float cell = floor(frac(h.z * 7.13) * 32.0); half3 bg = Hue(h.x * 3.3 + 0.05, 0.75, lerp(0.10, 0.45, h.y)); if (h.z > 0.8) bg = half3(0.75, 0.73, 0.68);
                    float tx = SAMPLE_TEXTURE2D_GRAD(_SignTex, sampler_SignTex, (float2(fmod(cell, 4.0), 7.0 - floor(cell / 4.0)) + saturate(s)) / float2(4, 8), ddx(i.uv) * float2(0.067, 0.145), ddy(i.uv) * float2(0.067, 0.145)).r;
                    half3 ink = h.z > 0.8 ? half3(0.08, 0.08, 0.10) : lerp(half3(0.95, 0.93, 0.88), half3(1.0, 0.80, 0.22), step(0.5, frac(h.y * 9.0))); half3 c = lerp(bg, ink, tx);
                    return FRShade(i, n, c, 0, 0.45, 1, c * lerp(0.0, tx > 0.4 || h.z > 0.8 ? 1.9 : 0.55, saturate(_FRNight * 1.2)) * lerp(0.25, 1.0, open));
                }
                if (shut)
                {   // roller shutter
                    float w = frac(y / 0.085) - 0.5; float3 sn = normalize(n + float3(0, w * 0.9, 0)); return FRShade(i, sn, half3(0.30, 0.31, 0.32) * lerp(0.7, 1.05, ns.b), 0.55, 0.45, 0.6 + 0.4 * saturate(1 - abs(w) * 1.6), 0);
                }
                bool door = x > 2.75 && x < 3.75; float fr = 1; fr = min(fr, abs(x - 0.17) - 0.03); fr = min(fr, abs(x - 3.83) - 0.03); fr = min(fr, abs(y - 2.97) - 0.06); fr = min(fr, abs(x - 2.72) - 0.035); fr = min(fr, abs(x - 3.78) - 0.035);
                if (door) { fr = min(fr, abs(y - 2.25) - 0.035); fr = min(fr, y - 0.09); fr = min(fr, max(abs(x - 2.92) - 0.018, abs(y - 1.05) - 0.22)); } else { if (y < 0.42) return FRShade(i, n, Hue(h.x * 3.3 + 0.05, 0.35, 0.30) * lerp(0.7, 1.0, ns.r), 0, 0.5, 1, 0); fr = min(fr, abs(y - 0.45) - 0.035); fr = min(fr, abs(x - 1.44) - 0.02); }
                if (fr < 0) return FRShade(i, n, lerp(half3(0.05, 0.05, 0.055), half3(0.45, 0.46, 0.47), step(0.6, h.y)), 0.7, 0.55, 1, 0);
                // look through the glass into a box 4 m wide, 3 m high and 4-7 m deep
                float3 v = -GetWorldSpaceNormalizeViewDir(i.ws), d = float3(dot(v, T), v.y, max(dot(v, -n), 0.02)), o = float3(x, y, 0); float D = lerp(4.0, 7.0, h.z);
                float tx2 = ((d.x > 0 ? 4.0 : 0.0) - o.x) / (abs(d.x) < 1e-4 ? 1e-4 : d.x), ty = ((d.y > 0 ? 3.0 : 0.0) - o.y) / (abs(d.y) < 1e-4 ? 1e-4 : d.y), tz = D / d.z, t = min(tz, min(tx2, ty)); float3 q = o + d * t;
                half3 room = Hue(h.y * 2.7, 0.18, 0.72), c; half3 e = 0;
                if (t == tz) c = Shelves(q.xy, id, room); else if (t == tx2) c = frac(h.x * 5.3 + (d.x > 0 ? 0.5 : 0.0)) > 0.45 ? room * (q.y < 0.95 ? 0.55 : 1.0) * (abs(q.y - 0.97) < 0.03 ? 0.4 : 1.0) : Shelves(float2(q.z + 3.0, q.y), id + (d.x > 0 ? 5.0 : 9.0), room);
                else if (d.y < 0) { float2 k = floor(q.xz / 0.4); c = lerp(half3(0.42, 0.40, 0.37), half3(0.56, 0.54, 0.50), fmod(abs(k.x + k.y), 2.0)); }
                else { float2 k = abs(frac(float2(q.x / 2.0, q.z / 1.6)) - 0.5); c = half3(0.7, 0.7, 0.68); if (k.x < 0.32 && k.y < 0.05) e = half3(5.0, 4.7, 4.2); }
                // a counter in front of the back wall
                float zc = D * 0.62, tc = zc / d.z; float3 qc = o + d * tc; if (tc < t && qc.y < 1.02 && qc.x > 0.5 && qc.x < 2.6) { c = lerp(half3(0.30, 0.19, 0.11), half3(0.55, 0.53, 0.50), step(0.96, qc.y)); e = 0; q = qc; }
                float light = lerp(0.42, 0.95, _FRNight); half3 warm = lerp(half3(1.0, 0.86, 0.66), half3(0.92, 0.97, 1.0), step(0.55, h.z)); c = c * warm * light * lerp(1.0, 0.45, saturate(q.z / D)) * (0.55 + 0.45 * saturate(q.y / 2.2)) + e * light;
                return FRShade(i, n, half3(0.02, 0.022, 0.022), 0, 0.965, 1, c * 0.86);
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
            float4 _BaseColor;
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
            float4 _BaseColor;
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
            float4 _BaseColor;
            CBUFFER_END
            #include "Assets/Resources/Shaders/FRPasses.hlsl"
            ENDHLSL
        }
    }
}
