// Surfaces of the shooting match's arenas: a place that has been fought over. Everything is laid on in the world's own measure (so a wall of any size has bricks of the right size), the colour asked for comes with the mesh as in Ground.shader, mode 5.
// _Kind: 0 plaster that has fallen off the bricks in places, 1 cast concrete, 2 painted steel with rust, 3 planks, 4 earth and rubble, 5 rock, 6 sacking, 7 burnt out, 8 bare brick, 9 a street covered with dirt
Shader "FreeRoam/Ruin"
{
    Properties
    {
        _BaseMap ("Colour", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _MetallicGlossMap ("Metal R, smooth A", 2D) = "black" {}
        _OcclusionMap ("Occlusion", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Tile ("Metres per repeat", Float) = 3
        _Kind ("What it is made of", Float) = 0
        _Map2 ("Second colour", 2D) = "gray" {}
        _Bump2 ("Second normal", 2D) = "bump" {}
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
            float4 _BaseColor; float _Tile, _Kind;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_MetallicGlossMap); TEXTURE2D(_OcclusionMap); TEXTURE2D(_Map2); TEXTURE2D(_Bump2);
            #define SMP(t, uv) SAMPLE_TEXTURE2D(t, sampler_BaseMap, uv)
            struct G { half3 c; half s, m, o; float3 n; };
            // bricks 22 x 7.5 cm in running bond: colour, and how far the mortar lies back
            half3 Brick(float2 uv, out float2 slope, out float joint)
            {
                float far = smoothstep(0.018, 0.045, max(length(ddx(uv)), length(ddy(uv)))); if (far > 0.995) { slope = 0; joint = 0; return half3(0.345, 0.185, 0.125) * lerp(0.80, 1.10, FRNoise(uv * 0.37).r); }   // from afar the joints run together (they shimmered)
                float2 b = uv / float2(0.235, 0.085); float row = floor(b.y); b.x += 0.5 * fmod(abs(row), 2.0); float2 id = float2(floor(b.x), row), f = frac(b); float3 r = FRHash3(id + 3.1); float wob = (FRNoise(uv * 2.3).g - 0.5) * 0.10;
                float2 e = min(f, 1.0 - f) * float2(0.235, 0.085); float d = min(e.x, e.y) + wob * 0.02; joint = 1.0 - smoothstep(0.004, 0.009, d); slope = float2(f.x < 0.5 ? 1 : -1, f.y < 0.5 ? 1 : -1) * (e.x < e.y ? float2(1, 0) : float2(0, 1)) * (smoothstep(0.014, 0.006, d)) * 0.7;
                half3 c = lerp(half3(0.30, 0.125, 0.075), half3(0.44, 0.235, 0.15), r.x); c = lerp(c, half3(0.20, 0.10, 0.08), step(0.86, r.y)); c *= lerp(0.75, 1.12, FRNoise(uv * 3.7 + r.xy).r); c = lerp(c, half3(0.42, 0.39, 0.34) * lerp(0.7, 1.05, FRNoise(uv * 5.1).g), joint); slope *= 1.0 - far; return lerp(c, half3(0.345, 0.185, 0.125) * lerp(0.80, 1.10, FRNoise(uv * 0.37).r), far);
            }
            // where rounds have struck: small craters, in groups
            void Pocks(float2 uv, float much, inout half3 c, inout float2 t, half3 deep)
            {
                UNITY_BRANCH if (max(length(ddx(uv)), length(ddy(uv))) > 0.06) return;   // too far away to be seen
                float group = smoothstep(0.50, 0.78, FRNoise(uv / 6.7 + 0.37).g); for (int k = 0; k < 2; k++)
                {
                    float s = k == 0 ? 0.42 : 0.19; float2 q = uv / s + k * 7.3, id = floor(q), f = frac(q) - 0.5; float3 r = FRHash3(id + 11.0 * k); float on = step(1.0 - much * (0.10 + 0.65 * group), r.z); float2 d = f - (r.xy - 0.5) * 0.5; float rad = lerp(0.07, 0.17, frac(r.z * 17.0)), l = length(d) * (1.0 + 0.35 * (FRNoise(uv * 4.1).r - 0.5)); float hole = on * (1.0 - smoothstep(rad * 0.75, rad, l)), rim = on * (1.0 - smoothstep(rad, rad * 1.7, l)) - hole;
                    c = lerp(c, deep * lerp(0.45, 1.0, saturate(l / rad)), hole); c = lerp(c, c * 1.18 + 0.03, saturate(rim) * 0.7); t += normalize(d + 1e-4) * hole * 0.9;
                }
            }
            half4 Frag(FRV i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float3 n = normalize(i.n), an = abs(n), ws = i.ws; float2 uv; float3 T, B; bool flat = an.y > 0.6;
                if (flat) { uv = ws.xz; T = float3(1, 0, 0); B = float3(0, 0, 1); } else if (an.x > an.z) { uv = ws.zy; T = float3(0, 0, 1); B = float3(0, 1, 0); } else { uv = ws.xy; T = float3(1, 0, 0); B = float3(0, 1, 0); }
                float2 q = floor(i.uv + 0.5), hi = floor(q / 256.0), lo = q - hi * 256.0; half3 tint = pow(max(half3(hi.x, lo.x, hi.y) / 255.0, 0.0001), 2.2); half gloss = lo.y / 255.0;
                float4 n0 = FRNoise(uv / 27.0 + 0.13), n1 = FRNoise(uv / 8.3), n2 = FRNoise(uv / 2.1 + 0.41), n3 = FRNoise(uv / 0.61); half3 c = tint; float2 t = 0; half s = 0.08, m = 0, o = 1; float foot = ws.y + n2.r * 0.6; half3 dust = half3(0.36, 0.31, 0.24);
                if (_Kind < 0.5)
                {   // plaster; it has come off in patches, most of all near the ground and where it was hit
                    half3 p = SMP(_BaseMap, uv / 2.1).rgb; float2 tn = UnpackNormal(SMP(_BumpMap, uv / 2.1)).xy; c = tint * (0.55 + 0.62 * dot(p, 0.333)) * lerp(0.80, 1.07, n1.r) * lerp(0.92, 1.05, n2.g); t = tn * 0.8;
                    float d = n1.g * 0.52 + n2.r * 0.30 + n3.g * 0.16 + n0.b * 0.14 + 0.16 * smoothstep(1.3, 0.0, foot), cut = 0.655, off = smoothstep(cut, cut + 0.012, d), lip = smoothstep(cut - 0.035, cut, d) * (1.0 - off);
                    c = lerp(c, c * 1.12 + 0.04, lip * 0.8); UNITY_BRANCH if (off > 0.0) { float2 bs; float j; half3 br = Brick(uv, bs, j); half3 under = lerp(br, half3(0.47, 0.44, 0.40) * lerp(0.8, 1.05, n3.r), smoothstep(0.44, 0.56, n2.b)); c = lerp(c, under * lerp(0.62, 1.0, smoothstep(cut, cut + 0.07, d)), off); t = lerp(t, bs, off); } Pocks(uv, 0.55, c, t, half3(0.20, 0.16, 0.13));
                    if (!flat) { float crack = 1.0 - smoothstep(0.0, 0.010, abs(n1.b - 0.5)); crack *= smoothstep(0.50, 0.66, n0.g); c *= 1.0 - 0.55 * crack * (1.0 - off); }
                }
                else if (_Kind < 1.5)
                {   // concrete: stains, cracks, rust where the bars lie close to the surface; on the floor, dust and dirt
                    half3 p = lerp(SMP(_BaseMap, uv / 2.6).rgb, 0.47, 0.35); t = UnpackNormal(SMP(_BumpMap, uv / 2.6)).xy * 0.7; c = tint * p * 1.9 * lerp(0.74, 1.07, n1.r) * lerp(0.88, 1.06, n2.r); float crack = (1.0 - smoothstep(0.0, 0.008, abs(n1.g - 0.5))) * smoothstep(0.48, 0.62, n0.b); c *= 1.0 - 0.6 * crack;
                    if (flat) { float d = smoothstep(0.42, 0.72, n1.b * 0.6 + n2.g * 0.3 + n3.r * 0.15); half3 e = SMP(_Map2, uv / 1.7).rgb * half3(1.0, 0.93, 0.82); c = lerp(c, e, d * 0.75); t = lerp(t, UnpackNormal(SMP(_Bump2, uv / 1.7)).xy, d * 0.75); }
                    else { float run = FRNoise(float2(uv.x / 1.7, uv.y / 31.0)).b; c *= 1.0 - 0.34 * smoothstep(0.56, 0.95, run); float ru = smoothstep(0.66, 0.80, FRNoise(float2(uv.x / 2.9 + 0.2, uv.y / 13.0)).g) * smoothstep(0.45, 0.7, n2.r); c = lerp(c, half3(0.24, 0.115, 0.055), ru * 0.5); Pocks(uv, 0.5, c, t, tint * 0.35); }
                }
                else if (_Kind < 2.5)
                {   // painted steel
                    float r = smoothstep(0.56, 0.66, n1.r * 0.42 + n2.r * 0.30 + n3.r * 0.22 + 0.16 * smoothstep(0.9, 0.0, foot)), edge = smoothstep(0.50, 0.57, n1.r * 0.42 + n2.r * 0.30 + n3.r * 0.22 + 0.16 * smoothstep(0.9, 0.0, foot)) - r; half3 ru = lerp(half3(0.26, 0.115, 0.05), half3(0.115, 0.06, 0.04), n3.g); float run = flat ? 0.0 : smoothstep(0.60, 0.90, FRNoise(float2(uv.x / 0.9, uv.y / 17.0)).r);
                    c = tint * lerp(0.72, 1.05, n1.r) * lerp(0.9, 1.05, n2.r); c = lerp(c, c * 0.55 + ru * 0.35, saturate(run * 0.6 + edge * 0.7)); c = lerp(c, ru, r); s = lerp(max(0.22, gloss * 0.75), 0.07, saturate(r + run * 0.5)); m = (1.0 - r) * 0.15; t = (float2(n3.r, n3.b) - 0.5) * 0.25 * r; if (gloss > 0.8) { c = tint; s = gloss; m = 0; }
                }
                else if (_Kind < 3.5) { half3 p = SMP(_BaseMap, uv / 1.3).rgb; c = tint * p * 2.0 * lerp(0.62, 1.06, n1.r) * lerp(0.86, 1.06, n3.g); t = UnpackNormal(SMP(_BumpMap, uv / 1.3)).xy; }
                else if (_Kind < 4.5) { float k = smoothstep(0.40, 0.62, n1.r * 0.6 + n2.b * 0.4); half3 a = SMP(_BaseMap, uv / 1.9).rgb, b = SMP(_Map2, uv / 1.5).rgb; c = lerp(a, b, k) * tint * 2.1 * lerp(0.72, 1.08, n1.g); t = lerp(UnpackNormal(SMP(_BumpMap, uv / 1.9)).xy, UnpackNormal(SMP(_Bump2, uv / 1.5)).xy, k);
                    // far off the small noise is only seen as a pattern that repeats: there the ground takes its mean colour and broad, slow changes
                    float away = flat ? smoothstep(60.0, 240.0, distance(ws, _WorldSpaceCameraPos)) : 0.0; UNITY_BRANCH if (away > 0.0) { half3 mean = lerp(SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, uv / 90.0, 7).rgb, SAMPLE_TEXTURE2D_LOD(_Map2, sampler_BaseMap, uv / 90.0, 7).rgb, 0.45) * tint * 2.1 * 0.90; float2 w = float2(uv.x * 0.83 + uv.y * 0.56, uv.y * 0.83 - uv.x * 0.56); mean *= lerp(0.80, 1.16, FRNoise(w / 611.0 + 0.2).r * 0.6 + FRNoise(w.yx / 197.0).g * 0.4); c = lerp(c, mean, away * 0.92); t *= 1.0 - away; } }
                else if (_Kind < 5.5)
                {   // rock: beds of different stone, broken edges, dust on everything that lies flat
                    float y = ws.y * 1.3 + n1.r * 1.6 + n2.r * 0.35; float bed = FRNoise(float2(y * 0.071, 0.37)).r; c = tint * lerp(0.66, 1.18, bed) * lerp(0.86, 1.08, n2.g) * lerp(0.88, 1.06, n3.r) * lerp(0.85, 1.08, n0.r); t = UnpackNormal(SMP(_Bump2, uv / 1.3)).xy * 0.8 + (float2(n2.r, n3.b) - 0.5) * 0.35; c *= 1.0 - 0.45 * (1.0 - smoothstep(0.0, 0.02, abs(n1.b - 0.5))); c = lerp(c, dust * 1.05, smoothstep(0.55, 0.95, n.y) * 0.6);
                }
                else if (_Kind < 6.5) { float2 w = uv / 0.011; c = tint * lerp(0.70, 1.10, n2.r) * lerp(0.86, 1.06, n3.b) * (0.90 + 0.10 * sin(w.x) * sin(w.y)); c = lerp(c, dust * 0.75, smoothstep(0.5, 0.8, n1.g) * 0.5); t = float2(cos(w.x), cos(w.y)) * 0.10; s = 0.03; }
                else if (_Kind < 7.5) { half3 ash = lerp(half3(0.020, 0.019, 0.018), half3(0.115, 0.108, 0.10), smoothstep(0.42, 0.75, n2.r)); half3 ru = lerp(half3(0.21, 0.095, 0.045), half3(0.34, 0.165, 0.075), n3.r); float k = smoothstep(0.40, 0.60, n1.b * 0.5 + n2.g * 0.35 + n3.b * 0.2); c = lerp(ash, ru, k); s = 0.10; t = (float2(n3.r, n3.g) - 0.5) * 0.7; }
                else if (_Kind < 8.5) { float2 bs; float j; c = Brick(uv, bs, j) * lerp(0.70, 1.08, n1.r) * (0.55 + 0.9 * tint); t = bs; float soot = smoothstep(0.55, 0.85, n0.g * 0.6 + n1.g * 0.5); c *= 1.0 - 0.45 * soot; Pocks(uv, 0.6, c, t, half3(0.25, 0.12, 0.08)); }
                else
                {   // a street nobody sweeps any more: the old surface, and over it earth, gravel and ash
                    half3 p = SMP(_BaseMap, uv / _Tile).rgb * tint * 2.0 * lerp(0.72, 1.06, n1.r); float2 pn = UnpackNormal(SMP(_BumpMap, uv / _Tile)).xy; half3 e = SMP(_Map2, uv / 2.3).rgb * half3(0.98, 0.90, 0.78) * lerp(0.75, 1.10, n2.b); float2 en = UnpackNormal(SMP(_Bump2, uv / 2.3)).xy;
                    float d = smoothstep(0.43, 0.60, n0.r * 0.55 + n1.b * 0.35 + n2.g * 0.18); c = lerp(p, e, d * 0.92); t = lerp(pn, en, d); float crack = (1.0 - smoothstep(0.0, 0.010, abs(n1.g - 0.52))) * (1.0 - d); c *= 1.0 - 0.6 * crack; float burn = smoothstep(0.70, 0.84, n0.g * 0.7 + n1.r * 0.38); c *= 1.0 - 0.60 * burn; 
                }
                if (!flat && _Kind != 7 && _Kind != 5) c *= lerp(0.66, 1.0, smoothstep(0.0, 0.9, foot));   // splashed and sooty at the foot
                if (gloss > 0.8 && _Kind != 2) { c = tint; s = gloss; t = 0; } float3 nn = normalize(T * t.x + B * t.y + n); if (_FRWet > 0.01) { c *= lerp(1.0, 0.66, _FRWet); s = lerp(s, 0.60, _FRWet * saturate(n.y + 0.3)); }
                return FRShade(i, nn, c * _BaseColor.rgb, m, s, o, c * half3(0.055, 0.050, 0.043) * (1.0 - _FRNight * 0.7));   // light thrown back by the sunlit ground outside: rooms are dim, not black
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
            float4 _BaseColor; float _Tile, _Kind;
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
            float4 _BaseColor; float _Tile, _Kind;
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
            float4 _BaseColor; float _Tile, _Kind;
            CBUFFER_END
            #include "Assets/Resources/Shaders/FRPasses.hlsl"
            ENDHLSL
        }
    }
}
