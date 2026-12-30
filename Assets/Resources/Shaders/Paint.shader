Shader "FreeRoam/Paint"
{
    // Everything the builders of the city paint, cast, lay or bolt on, in one material: colour, gloss and what it is made of travel in the mesh as whole numbers (CityArt.Code; City.Stuff adds the material):
    // uv.x = stuff x 65536 + red x 256 + green, uv.y = size x 65536 + blue x 256 + gloss
    Properties { _BaseMap ("Concrete", 2D) = "white" {} _BumpMap ("Normal", 2D) = "bump" {} _MetallicGlossMap ("Metal R, smooth A", 2D) = "black" {} _BaseColor ("Tint", Color) = (1,1,1,1) _NoiseTex ("Noise", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #pragma target 3.5
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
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
            #include "Assets/Resources/Shaders/FRBuild.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_MetallicGlossMap);
            struct V2 { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float fog : TEXCOORD2; nointerpolation float2 uv : TEXCOORD3; };
            V2 Vert(FRIn v) { V2 o; UNITY_SETUP_INSTANCE_ID(v); o.ws = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(v.normalOS); o.uv = v.uv; o.fog = ComputeFogFactor(o.positionCS.z); return o; }

            half4 Frag(V2 i) : SV_Target
            {
                float3 n = normalize(i.n), an = abs(n); float2 q = floor(i.uv + 0.5), stuff = floor(q / 65536.0); q -= stuff * 65536.0; float2 hi = floor(q / 256.0), lo = q - hi * 256.0; half3 k = pow(max(half3(hi.x, lo.x, hi.y) / 255.0, 0.0001), 2.2); half gloss = lo.y / 255.0; int kind = (int)stuff.x; float size = stuff.y;
                // the surface's own directions: T to the right, B up (or away, on a floor)
                float2 p; float3 T, B; if (an.y > 0.75) { p = i.ws.xz; T = float3(1, 0, 0); B = float3(0, 0, 1); } else if (an.x > an.z) { p = i.ws.zy; T = float3(0, 0, 1); B = float3(0, 1, 0); } else { p = i.ws.xy; T = float3(1, 0, 0); B = float3(0, 1, 0); }
                float2 dp = max(fwidth(p), 0.0004); float f = max(dp.x, dp.y); bool wall = an.y < 0.6; FRSurf g; g.c = k; g.s = gloss; g.m = 0; g.o = 1; g.t = 0; half3 e = 0;
                [branch] if (kind == 0)
                {   // paint on whatever is under it; bare metal and lacquer when it is glossy; dark glass when it is very glossy
                    float4 a = FRNoise(p / 17.0), b = FRNoise(p / 4.3); half s = smoothstep(0.25, 0.7, gloss), rough = 1.0 - s; half3 photo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p / 1.9).rgb; float3 t = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, p / 1.9));
                    g.c *= lerp(1.0, lerp(0.86, 1.05, a.r) * lerp(0.94, 1.04, b.r) * lerp(1.0, dot(photo, 0.72), 0.45), rough); g.t = t.xy * 0.24 * rough; g.s = max(gloss, 0.10 + 0.25 * SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_BaseMap, p / 1.9).a);
                    if (wall) { float run = FRNoise(float2(p.x / 3.1, p.y / 60.0)).b; g.c *= 1.0 - 0.16 * smoothstep(0.60, 0.97, run) * rough; g.c *= lerp(lerp(0.76, 1.0, smoothstep(0.0, 1.1, i.ws.y + b.r * 0.5)), 1.0, s); }
                    if (gloss > 0.85) { float3 v = -GetWorldSpaceNormalizeViewDir(i.ws), rf = reflect(v, n); rf.y = abs(rf.y) + 0.12; e = (0.10 + 0.6 * pow(1.0 - saturate(dot(-v, n)), 4.0)) * SampleSH(normalize(rf)) * smoothstep(-14.0, 30.0, i.ws.y); }
                }
                else if (kind == 1) { FRPlaster(g, p, wall ? i.ws.y : 9.0, f); if (wall && size > 0.0) g.c *= 1.0 - 0.45 * max(FRRepeat(p.y - 0.15, size * 0.1, 0.006, dp.y), FRRepeat(p.x, size * 0.1 * 1.25, 0.006, dp.x)); }                    // rendered wall; size: panel joints every so many decimetres
                else if (kind == 2 || kind == 10)
                {   // profiled sheet: ribs upright (kind 2) or slats of a shutter lying (kind 10); size: centimetres between them
                    float pitch = max(size, 2.0) * 0.01, x = kind == 2 ? p.x : p.y, fx = kind == 2 ? dp.x : dp.y, u = frac(x / pitch), near = saturate(1.8 - fx / (pitch * 0.3)); float a = kind == 2 ? clamp(sin(u * 6.2832) * 2.2, -1.0, 1.0) : (u - 0.5) * 1.6; g.t = (kind == 2 ? float2(a, 0) : float2(0, a)) * 0.6 * near; g.s = max(gloss, 0.42); g.m = 0.35; g.o = lerp(1.0, kind == 2 ? 0.80 + 0.20 * u : 0.55 + 0.45 * saturate(u * 3.0), near);
                    float4 a1 = FRNoise(p / 7.0), b1 = FRNoise(float2(p.x / 0.9, p.y / 8.0)); g.c *= lerp(0.84, 1.06, a1.r); float rust = smoothstep(0.68, 0.92, b1.r * 0.6 + a1.b * 0.5); g.c = lerp(g.c, half3(0.20, 0.085, 0.035), rust * 0.65); g.s *= 1.0 - 0.6 * rust; g.m *= 1.0 - rust; if (wall) g.c *= lerp(0.70, 1.0, smoothstep(0.0, 0.8, i.ws.y));
                }
                else if (kind == 3)
                {   // clay or glazed roof tiles: courses down the slope, half-round pans across
                    float3 r = normalize(cross(n, float3(0, 1, 0)) + float3(1e-4, 0, 0)), s = cross(r, n); float x = dot(i.ws, r), y = dot(i.ws, s); float2 fw = max(float2(fwidth(x), fwidth(y)), 0.0005); float pan = 0.24, course = 0.32, near = saturate(1.8 - max(fw.x, fw.y) / 0.06), u = frac(x / pan), w = frac(y / course); float3 h = FRHash3(float2(floor(x / pan), floor(y / course)) + 200.0);
                    g.c *= lerp(1.0, lerp(0.74, 1.18, h.x) * lerp(0.55, 1.0, saturate(w * 7.0)), near) * lerp(0.80, 1.05, FRNoise(float2(x, y) / 5.0).r); g.c = lerp(g.c, half3(0.07, 0.075, 0.05), 0.45 * smoothstep(0.62, 0.9, FRNoise(float2(x, y) / 2.2 + 0.5).r)); T = r; B = s; g.t = float2(sin(u * 6.2832) * 0.75, 0.22) * near; g.o = lerp(1.0, 0.72 + 0.28 * saturate(sin(u * 3.1416) * 1.6), near); g.s = max(gloss, 0.2);
                }
                else if (kind == 4) { FRBrick(g, p, f); g.c *= lerp(0.80, 1.08, FRNoise(p / 11.0).r); if (wall) g.c *= lerp(0.72, 1.0, smoothstep(0.0, 1.0, i.ws.y)); }
                else if (kind == 5) { FRTiles(g, p, max(size, 1.0) * 0.05, f, 0.62); g.s = lerp(g.s, max(gloss, 0.45), 0.8); g.c *= lerp(0.84, 1.06, FRNoise(p / 4.7).r); if (!wall) g.c *= 1.0 - 0.22 * smoothstep(0.6, 0.9, FRNoise(p / 1.7).b); }                                        // tiles; size x 5 cm
                else if (kind == 6)
                {   // timber boards; size: 1 = they stand upright
                    float2 b = size > 0.5 ? p.yx : p; float2 fb = size > 0.5 ? dp.yx : dp; float row = floor(b.y / 0.12), h = FRHash(float2(row, 3.0)); g.c *= lerp(0.78, 1.14, h) * lerp(0.80, 1.10, FRNoise(float2(b.x / 2.4 + h * 7.0, b.y * 4.5)).r) * (1.0 - 0.65 * FRRepeat(b.y, 0.12, 0.004, fb.y)); g.s = max(gloss, 0.25);
                }
                else if (kind == 7)
                {   // terrazzo: chips of stone in polished cement, thin metal strips between the fields
                    float near = saturate(1.6 - f / 0.012); float2 c = p / 0.022; float3 h = FRHash3(floor(c) + 31.0); float d = length(frac(c) - 0.5 - (h.xy - 0.5) * 0.5), chip = step(d, 0.18 + 0.24 * h.z); half3 sc = h.x < 0.35 ? half3(0.62, 0.58, 0.52) : h.x < 0.6 ? half3(0.10, 0.09, 0.09) : h.x < 0.8 ? half3(0.30, 0.14, 0.09) : half3(0.30, 0.31, 0.27);
                    g.c = lerp(g.c * 0.94, lerp(g.c, sc, chip * 0.75), near) * lerp(0.80, 1.06, FRNoise(p / 5.0).r) * (1.0 - 0.25 * smoothstep(0.62, 0.9, FRNoise(p / 1.9).b)); float j = max(FRRepeat(p.x, 1.2, 0.003, dp.x), FRRepeat(p.y, 1.2, 0.003, dp.y)); g.c = lerp(g.c, half3(0.36, 0.30, 0.18), j); g.s = 0.62;
                }
                else if (kind == 8)
                {   // bare concrete as it came out of the formwork: joints of the boards, tie holes, air bubbles
                    half3 photo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p / 1.9).rgb; float3 t = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, p / 1.9)); g.c *= dot(photo, 0.75) + 0.05; g.t = t.xy * 0.6; g.c *= lerp(0.74, 1.10, FRNoise(p / 9.0).r) * (1.0 - 0.35 * max(FRRepeat(p.x, 2.4, 0.005, dp.x), FRRepeat(p.y, 1.2, 0.005, dp.y)));
                    float2 h = abs(float2(frac(p.x / 1.2 + 0.25) - 0.5, frac(p.y / 1.2) - 0.5)) * 1.2; g.c *= 1.0 - 0.6 * saturate((0.02 - length(h)) / f + 0.5) * saturate(0.03 / f); if (wall) { float run = FRNoise(float2(p.x / 1.9, p.y / 34.0)).b; g.c *= 1.0 - 0.38 * smoothstep(0.5, 0.95, run); g.c *= lerp(0.66, 1.0, smoothstep(0.0, 1.0, i.ws.y)); } g.s = 0.16;
                }
                else if (kind == 9)
                {   // clipped hedge or ivy: leaves in clumps
                    float4 a = FRNoise(p / 0.8), b = FRNoise(p / 0.23 + 0.4), c = FRNoise(p / 3.7); float near = saturate(1.7 - f / 0.05); g.c *= lerp(0.62, 1.35, lerp(0.5, b.r, near)) * lerp(0.70, 1.15, a.r) * lerp(half3(1.15, 1.0, 0.7), half3(0.8, 0.95, 0.8), c.r); g.t = (float2(b.g, b.b) - 0.5) * 1.9 * near + (float2(a.g, a.b) - 0.5) * 0.8; g.o = lerp(1.0, saturate(0.35 + 0.9 * b.r), near); g.s = 0.22;
                }
                else if (kind == 11)
                {   // woven cloth and canvas: soft folds, two threads
                    float a = FRNoise(float2(p.x / 0.9, p.y / 5.0)).r; g.c *= lerp(0.78, 1.10, a) * lerp(1.0, 0.86 + 0.14 * step(0.5, frac((p.x + p.y) / 0.008)), saturate(1.5 - f / 0.004)); g.t.x = (a - 0.5) * 1.2; g.s = 0.05; if (size > 0.5) { float s = step(0.5, frac(p.x / (size * 0.02))); g.c = lerp(g.c, half3(0.80, 0.79, 0.74) * lerp(0.8, 1.05, a), s); }                  // size: stripes of so many centimetres
                }
                if (_FRWet > 0.01) { half open = kind == 0 && gloss > 0.5 ? 0.0 : 1.0; g.c *= lerp(1.0, 0.72, _FRWet * open); g.s = lerp(g.s, max(g.s, 0.60), _FRWet * saturate(n.y + 0.35)); }
                return FRShadeAt(i.ws, i.positionCS, i.fog, normalize(n + T * g.t.x + B * g.t.y), g.c * _BaseColor.rgb, g.m, g.s, g.o, e);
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
