Shader "FreeRoam/Ground"
{
    Properties
    {
        _BaseMap ("Colour", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _MetallicGlossMap ("Metal R, smooth A", 2D) = "black" {}
        _OcclusionMap ("Occlusion", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Tile ("Metres per repeat", Float) = 3
        _Mode ("0 asphalt, 1 paving, 2 grass or soil, 3 concrete, 4 road paint, 5 painted", Float) = 0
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
            float4 _BaseColor; float _Tile, _Mode;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_MetallicGlossMap); TEXTURE2D(_OcclusionMap);
            #define SMP(t, uv) SAMPLE_TEXTURE2D(t, sampler_BaseMap, uv)

            // city grid (City.cs): 54 m between road centres, one of them at 0 (432 = any whole number of them); roads 14 m wide, lanes 3.5 m
            #define HALFC 432.0
            #define PITCH 54.0
            struct G { half3 c; half s, m, o; float3 n; };
            float3 Tn(float2 uv) { return UnpackNormal(SMP(_BumpMap, uv)); }

            float Ripples(float2 p, float t)   // rings from raindrops: one drop per 0.25 m cell, each on its own clock
            {
                float2 c = floor(p * 4.0), f = frac(p * 4.0) - 0.5; float h = FRHash(c), a = frac(t * 1.3 + h); float r = length(f - (FRHash3(c + floor(t * 1.3 + h)).xy - 0.5) * 0.4);
                return sin((r - a * 0.6) * 55.0) * smoothstep(0.10, 0.0, abs(r - a * 0.6)) * (1.0 - a);
            }

            void Wet(inout G g, float2 p, float low, float porous)
            {
                float w = _FRWet; if (w < 0.01) return;
                float pud = smoothstep(0.80 - 0.23 * w, 0.88 - 0.23 * w, low) * w;
                g.c *= lerp(1.0, porous, w); g.s = lerp(g.s, 0.70, w * 0.75); g.s = lerp(g.s, 0.96, pud); g.c *= lerp(1.0, 0.75, pud);
                float3 up = float3(0, 1, 0);
                [branch] if (_FRRain > 0.05 && pud > 0.001) { float t = _Time.y, e = 0.012; float h0 = Ripples(p, t), hx = Ripples(p + float2(e, 0), t), hz = Ripples(p + float2(0, e), t); up = normalize(float3((h0 - hx) * 0.25 * _FRRain, 1, (h0 - hz) * 0.25 * _FRRain)); }
                g.n = normalize(lerp(g.n, up, pud * 0.96));
            }

            G Asphalt(float3 ws)
            {
                G g; float2 p = ws.xz; float4 n1 = FRNoise(p / 41.0), n2 = FRNoise(p / 9.7 + 0.37), n3 = FRNoise(p / 2.3);
                // two turned copies of the photograph blended by noise, so its repeat never shows
                float2 a = p / _Tile, b = float2(p.y, -p.x) / (_Tile * 1.37) + 0.21; float k = smoothstep(0.38, 0.62, n2.r);
                half3 ca = SMP(_BaseMap, a).rgb, cb = SMP(_BaseMap, b).rgb; g.c = lerp(ca, cb, k) * _BaseColor.rgb;
                float3 ta = Tn(a), tb = Tn(b); float3 t = lerp(ta, float3(-tb.y, tb.x, tb.z), k); g.n = normalize(float3(t.x, t.z, t.y));
                g.s = lerp(SMP(_MetallicGlossMap, a).a, SMP(_MetallicGlossMap, b).a, k) * 0.9; g.m = 0; g.o = 1;
                g.c *= lerp(0.80, 1.16, n1.r) * lerp(0.90, 1.10, n2.b);
                // where on the road is this: distance from the nearest centre lines
                float2 q = (p + HALFC) / PITCH, r = (frac(q + 0.5) - 0.5) * PITCH, ar = abs(r); bool onZ = ar.x < 7.0, onX = ar.y < 7.0; float gut = 0, lane = 99, along = 0, road = 0;
                if (onZ != onX) { lane = onZ ? r.x : r.y; along = onZ ? p.y : p.x; road = onZ ? floor(q.x + 0.5) : floor(q.y + 0.5) + 40.0; }
                if (lane < 50)
                {
                    float al = abs(lane), lp = al < 3.5 ? al - 1.75 : al - 5.25;             // offset from the lane's own centre
                    float track = exp(-pow((abs(lp) - 0.75) / 0.26, 2.0)), oil = exp(-pow(lp / 0.34, 2.0)) * smoothstep(0.45, 0.95, n2.b) * (0.4 + 0.6 * n3.r);
                    g.c *= 1.0 - 0.13 * track - 0.42 * oil; g.s += 0.05 * track + 0.16 * oil;
                    gut = smoothstep(6.0, 6.95, al); g.c = lerp(g.c, half3(0.155, 0.140, 0.115), gut * 0.55 * n3.r);
                    // utility trench: a strip re-laid with newer, darker asphalt, sealed at its edges
                    float seg = floor(along / 23.0), h = FRHash(float2(seg, road)); float2 c = float2((h > 0.5 ? 1.0 : -1.0) * lerp(1.2, 5.2, frac(h * 7.3)), (seg + 0.5) * 23.0), hw = float2(0.55 + 0.7 * frac(h * 13.7), 2.0 + 5.5 * frac(h * 29.1));
                    if (frac(h * 3.7) > 0.52) { float2 e = abs(float2(lane, along) - c) - hw; float m = max(e.x, e.y) + (n3.a - 0.5) * 0.03; g.c *= lerp(1.0, 0.70, smoothstep(0.01, -0.01, m)); g.c *= 1.0 - 0.6 * smoothstep(0.035, 0.015, abs(m)); }
                    // cast-iron manhole covers in the near lanes
                    float s2 = floor(along / 31.0), h2 = FRHash(float2(s2 + 7.0, road)); float2 mc = float2((h2 > 0.5 ? 1.75 : -5.25), (s2 + 0.35 + 0.3 * frac(h2 * 5.1)) * 31.0), md = float2(lane, along) - mc; float rr = length(md);
                    if (rr < 0.42 && frac(h2 * 11.0) > 0.35)
                    {
                        if (rr < 0.33) { float2 w = abs(frac(md / 0.055) - 0.5); float stud = step(0.22, min(w.x, w.y)) * step(rr, 0.29); g.c = lerp(half3(0.055, 0.052, 0.050), half3(0.115, 0.105, 0.098), stud); g.m = 0.55; g.s = 0.38 + 0.18 * stud; g.n = float3(0, 1, 0); }
                        else g.c *= rr < 0.35 ? 0.35 : 0.80;
                    }
                }
                float cr = FRNoise(p / 6.3).g * smoothstep(0.55, 0.85, n1.b); g.c *= 1.0 - 0.62 * cr; g.s *= 1.0 - 0.5 * cr;
                Wet(g, p, n1.r * 0.45 + n2.r * 0.40 + gut * 0.30, 0.52); return g;
            }

            G Paving(float3 ws)
            {
                G g; float2 p = ws.xz, a = p / _Tile; float4 n1 = FRNoise(p / 23.0), n2 = FRNoise(p / 5.1 + 0.6), n3 = FRNoise(p / 1.3);
                g.c = SMP(_BaseMap, a).rgb * _BaseColor.rgb; float3 t = Tn(a); g.n = normalize(float3(t.x, t.z, t.y)); g.s = SMP(_MetallicGlossMap, a).a; g.m = 0; g.o = SMP(_OcclusionMap, a).r;
                g.c *= lerp(0.74, 1.08, n1.r) * lerp(0.84, 1.08, n2.r); g.c *= 1.0 - 0.35 * smoothstep(0.80, 0.95, n2.b);            // years of foot traffic, spills
                g.c *= 1.0 - 0.45 * smoothstep(0.965, 0.975, n3.b);                                                                  // chewing-gum spots
                Wet(g, p, n1.b * 0.5 + n2.r * 0.35, 0.60); return g;
            }

            G Grass(float3 ws)
            {
                G g; float2 p = ws.xz, a = p / _Tile, b = float2(p.y, -p.x) / (_Tile * 2.3); float4 n1 = FRNoise(p / 31.0), n2 = FRNoise(p / 6.0);
                g.c = lerp(SMP(_BaseMap, a).rgb, SMP(_BaseMap, b).rgb, 0.35) * _BaseColor.rgb; float3 t = Tn(a); g.n = normalize(float3(t.x, t.z, t.y));
                g.c *= lerp(half3(1.12, 0.98, 0.62), half3(0.62, 0.86, 0.55), smoothstep(0.15, 0.85, n1.r)) * lerp(0.75, 1.15, n2.r); g.s = 0.06; g.m = 0; g.o = SMP(_OcclusionMap, a).r * 0.9;
                if (_FRWet > 0.01) { g.c *= lerp(1.0, 0.72, _FRWet); g.s = lerp(g.s, 0.35, _FRWet); } return g;
            }

            G Concrete(float3 ws, float3 n)
            {
                G g; float3 an = abs(n); float2 uv; float3 T, Bt;
                if (an.y > 0.6) { uv = ws.xz; T = float3(1, 0, 0); Bt = float3(0, 0, 1); } else if (an.x > an.z) { uv = ws.zy; T = float3(0, 0, 1); Bt = float3(0, 1, 0); } else { uv = ws.xy; T = float3(1, 0, 0); Bt = float3(0, 1, 0); }
                float4 n1 = FRNoise(uv / 17.0), n2 = FRNoise(uv / 4.3); g.c = lerp(SMP(_BaseMap, uv / _Tile).rgb, 0.47, 0.45) * _BaseColor.rgb; float3 t = Tn(uv / _Tile); t.xy *= 0.6; g.n = normalize(T * t.x + Bt * t.y + n * t.z);
                g.s = SMP(_MetallicGlossMap, uv / _Tile).a; g.m = 0; g.o = 1; g.c *= lerp(0.78, 1.08, n1.r) * lerp(0.90, 1.06, n2.r);
                if (an.y < 0.6) { float run = FRNoise(float2(uv.x / 3.1, uv.y / 60.0)).b; g.c *= 1.0 - 0.20 * smoothstep(0.60, 0.97, run); g.c *= lerp(0.72, 1.0, smoothstep(0.0, 1.1, ws.y + n2.r * 0.5)); }   // rain streaks, splash dirt at the foot
                if (_FRWet > 0.01) { g.c *= lerp(1.0, 0.68, _FRWet); g.s = lerp(g.s, 0.62, _FRWet * saturate(n.y + 0.35)); } return g;
            }

            half4 Frag(FRV i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float3 n = normalize(i.n); G g;
                if (_Mode < 0.5) g = Asphalt(i.ws); else if (_Mode < 1.5) g = Paving(i.ws); else if (_Mode < 2.5) g = Grass(i.ws); else if (_Mode < 3.5) g = Concrete(i.ws, n);
                else if (_Mode > 4.5)
                {   // painted concrete, metal and dark glass: the colour comes with the mesh, as whole numbers in its texture coordinates (red x 256 + green, blue x 256 + gloss), so one material serves every colour of the city
                    float2 q = floor(i.uv + 0.5), hi = floor(q / 256.0), lo = q - hi * 256.0; half3 tint = pow(max(half3(hi.x, lo.x, hi.y) / 255.0, 0.0001), 2.2); half gloss = lo.y / 255.0;
                    g = Concrete(i.ws, n); half k = smoothstep(0.25, 0.7, gloss); g.c = lerp(g.c, _BaseColor.rgb * 0.45, max(k, 0.68)) * tint; g.s = max(g.s, gloss); g.n = normalize(lerp(g.n, n, max(k, 0.6)));   /* paint evens out the wall: bare concrete with all its streaks looked like stained wood */ g.o = 1;
                }
                else
                {   // thermoplastic road paint worn through to the asphalt
                    g = Asphalt(float3(i.ws.x, 0, i.ws.z)); float4 a = FRNoise(i.ws.xz / 1.9), b = FRNoise(i.ws.xz / 13.0);
                    float wear = a.r * 0.55 + a.a * 0.25 + b.r * 0.35 + a.g * 0.6, k = 1.0 - smoothstep(0.80, 0.94, wear); g.c = lerp(g.c, _BaseColor.rgb * lerp(0.72, 1.0, b.b) * (1.0 - 0.25 * _FRWet), k); g.s = lerp(g.s, max(g.s, 0.34), k); g.m *= 1.0 - k;
                }
                return FRShade(i, g.n, g.c, g.m, g.s, g.o, 0);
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
            float4 _BaseColor; float _Tile, _Mode;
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
            float4 _BaseColor; float _Tile, _Mode;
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
            float4 _BaseColor; float _Tile, _Mode;
            CBUFFER_END
            #include "Assets/Resources/Shaders/FRPasses.hlsl"
            ENDHLSL
        }
    }
}
