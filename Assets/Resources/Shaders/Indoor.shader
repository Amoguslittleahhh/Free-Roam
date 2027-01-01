// Everything indoors, and food: the colour and the kind of surface come from a small picture (one point for each colour, its alpha says what it is made of), the light of the room's lamps travels in the mesh (uv.y) and shines by itself.
// The grain of wood, the joints between tiles, the weave of cloth and so on are worked out here from the place on the surface: no pictures to load, and as sharp as one likes from near by. See Shell.Skin for the kinds.
// _Mode 1: printed things (packets, posters, menus) from the picture Art/goods; the light is then packed into the whole part of uv.x (steps of 2).
Shader "FreeRoam/Indoor"
{
    Properties
    {
        _InkTex ("Colours", 2D) = "white" {}
        _PrintTex ("Prints", 2D) = "white" {}
        _NoiseTex ("Noise", 2D) = "gray" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        [HDR] _EmissionColor ("Room light", Color) = (0,0,0,1)
        _Smoothness ("Smoothness", Float) = 0.1
        _Mode ("0 colours, 1 prints", Float) = 0
        _Bake ("Light from the mesh", Float) = 1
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
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #define _ENVIRONMENTREFLECTIONS_OFF 1
            #include "Assets/Resources/Shaders/FRCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _EmissionColor, _InkTex_TexelSize; float _Smoothness, _Mode, _Bake;
            CBUFFER_END
            TEXTURE2D(_InkTex); SAMPLER(sampler_InkTex); TEXTURE2D(_PrintTex); SAMPLER(sampler_PrintTex);

            // lines of a grid with a distance of 1: 1 on the line, softened to the size of a point on the screen
            float Joint(float2 g, float w) { float2 d = abs(frac(g + 0.5) - 0.5), fw = fwidth(g); float2 l = 1.0 - smoothstep(w, w + max(fw, 1e-4) * 1.2, d); return max(l.x, l.y) * saturate(1.4 - max(fw.x, fw.y) * 2.2); }
            // how the surface leans near the joints (towards them)
            float2 Lean(float2 g, float w) { float2 d = frac(g + 0.5) - 0.5, a = abs(d), fw = fwidth(g); return sign(d) * (1.0 - smoothstep(w * 0.8, w * 2.4, a)) * saturate(1.0 - fw * 8.0); }
            float N(float2 p) { return SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p).r; }

            half4 Frag(FRV i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float3 n = normalize(i.n), V = GetWorldSpaceNormalizeViewDir(i.ws); half3 c; half s = _Smoothness, metal = 0; float L = saturate((i.uv.y * 16.0 - 0.5) / 15.0); float2 bump = 0;
                float3 P = i.os, O = normalize(i.nos), A = abs(O); int face = A.y > 0.70 ? 1 : A.x > A.z ? 0 : 2; float2 q = face == 1 ? P.xz : face == 0 ? float2(P.z, P.y) : float2(P.x, P.y);   // metres on the surface; y is up on walls
                if (_Mode > 0.5)
                {
                    float k = floor(i.uv.x * 0.5); L = saturate(k / 31.0); float2 uv = float2(i.uv.x - k * 2.0, i.uv.y); c = SAMPLE_TEXTURE2D_GRAD(_PrintTex, sampler_PrintTex, uv, ddx(i.uv), ddy(i.uv)).rgb;
                }
                else
                {
                    float4 ink = SAMPLE_TEXTURE2D_LOD(_InkTex, sampler_InkTex, float2(i.uv.x, 0.5), 0); c = ink.rgb; int kind = (int)(ink.a * 255.0 + 0.5); float m = N(q * 0.9), fine = N(q * 6.1);
                    if (kind == 0) c *= 0.965 + 0.07 * m;                                                                                  // paint, plastic
                    else if (kind == 1)
                    {   // wood: long fibres, darker pores
                        float2 g = face == 1 ? q.yx : q.xy; float board = floor(g.x / 0.31); g.y += board * 3.7; float w = N(float2(g.x * 7.0 + N(g * float2(1.3, 0.35)) * 0.55, g.y * 0.22 + board * 0.13)), por = N(float2(g.x * 42.0, g.y * 1.1));
                        c *= (0.74 + 0.52 * w) * (0.90 + 0.16 * por); s = max(s, 0.30) + 0.12 * w; bump.x = (por - 0.5) * 0.10;
                    }
                    else if (kind == 2) { float st = N(float2(q.x * 0.7, q.y * 55.0)); c *= 0.90 + 0.16 * st; metal = 0.75; s = 0.62 + 0.10 * st; bump.y = (st - 0.5) * 0.05; }      // brushed steel
                    else if (kind == 3)
                    {   // floor tiles, 60 cm
                        float2 g = q / 0.6, id = floor(g); float j = Joint(g, 0.0035), h = FRHash(id); float v = N(q * 0.45 + h * 7.0), v2 = N(q * 2.3 + h * 3.0); c *= (0.955 + 0.07 * h) * (0.90 + 0.13 * v + 0.07 * v2); c = lerp(c, c * 0.72, j); s = lerp(0.74, 0.25, j); bump = -Lean(g, 0.0035) * 0.35;
                    }
                    else if (kind == 4)
                    {   // wall tiles, 20 x 10 cm, in courses
                        float2 g = q / float2(0.2, 0.1); g.x += fmod(abs(floor(g.y)), 2.0) * 0.5; float2 id = floor(g); float j = Joint(g, 0.012); c *= 0.94 + 0.09 * FRHash(id); c = lerp(c, half3(0.52, 0.50, 0.47), j * 0.75); s = lerp(0.84, 0.1, j); bump = -Lean(g, 0.02) * 0.4;
                    }
                    else if (kind == 5)
                    {   // parquet: boards 12 cm wide, 90 cm long
                        float row = floor(q.x / 0.12); float2 g = float2(q.x / 0.12, q.y / 0.9 + FRHash(float2(row, 3.0))), id = floor(g); float h = FRHash(id), j = Joint(g, 0.006); float w = N(float2(q.x * 7.0 + h * 5.0 + N(q * float2(1.3, 0.35)) * 0.4, q.y * 0.25 + h * 9.0)), por = N(float2(q.x * 46.0, q.y * 1.4 + h));
                        c *= (0.80 + 0.30 * h) * (0.78 + 0.40 * w) * (0.92 + 0.12 * por); c = lerp(c, c * 0.35, j * 0.8); s = lerp(0.50 + 0.1 * w, 0.1, j); bump = float2(-Lean(g, 0.012).x * 0.25, 0);
                    }
                    else if (kind == 6) { float p1 = N(q * 11.0), p2 = N(q * 27.0 + 0.3); c *= 0.72 + 0.30 * p1 + 0.26 * p2; s = 0.02; bump = float2(p1 - 0.5, p2 - 0.5) * 0.5; }                      // carpet
                    else if (kind == 7) { float b = N(q * 0.23), sp = N(q * 9.0); c *= 0.74 + 0.30 * b + 0.16 * m + 0.08 * sp; s = 0.12 + 0.22 * b; bump = float2(sp - 0.5, fine - 0.5) * 0.10; }           // concrete
                    else if (kind == 8) { float2 g = q * 260.0; float fw = saturate(1.6 - max(fwidth(g).x, fwidth(g).y) * 0.35); float wv = (sin(g.x) * sin(g.y)); c *= (0.92 + 0.12 * m) * (1.0 + 0.10 * wv * fw) * (0.93 + 0.14 * fine); s = 0.04; bump = float2(cos(g.x) * sin(g.y), sin(g.x) * cos(g.y)) * 0.18 * fw; float rim = 1.0 - saturate(dot(n, V)); c *= 1.0 + 0.35 * rim * rim; }   // cloth
                    else if (kind == 9)
                    {   // bricks
                        float2 g = q / float2(0.225, 0.075); g.x += fmod(abs(floor(g.y)), 2.0) * 0.5; float2 id = floor(g); float h = FRHash(id), h2 = FRHash(id + 31.0), j = max(Joint(g, 0.030), Joint(float2(0.5, g.y), 0.075) ); c *= (0.70 + 0.55 * h) * (0.82 + 0.34 * fine); c = lerp(c, c * half3(1.15, 0.9, 0.85), h2); c = lerp(c, half3(0.36, 0.34, 0.31) * (0.8 + 0.4 * fine), j); s = 0.06; bump = -Lean(g, 0.05) * 0.8 + float2(fine - 0.5, m - 0.5) * 0.35;
                    }
                    else if (kind == 10) { float p1 = N(q * 8.0), p2 = N(q * 17.0); c *= 0.88 + 0.14 * p1 + 0.06 * m; s = 0.42 - 0.12 * p2; bump = float2(p1 - 0.5, p2 - 0.5) * 0.22; }                       // leather
                    else if (kind == 11) { float v1 = N(q * 0.55 + N(q * 1.3) * 0.35), vein = pow(saturate(1.0 - abs(v1 - 0.5) * 9.0), 3.0), sp = N(q * 13.0); c *= 0.92 + 0.14 * m; c = lerp(c, c * 0.62, vein * 0.55); c *= 0.94 + 0.12 * sp; s = 0.80; if (face == 1) { float2 g = q / float2(1.2, 0.8); g.x += fmod(abs(floor(g.y)), 2.0) * 0.5; float j = Joint(g, 0.0016); c *= 0.95 + 0.10 * FRHash(floor(g)); c = lerp(c, c * 0.66, j); s = lerp(0.88, 0.3, j); } }   // marble, polished stone
                    else if (kind == 12)
                    {   // ceiling boards 60 x 120 cm in a white grid, pinholes
                        float2 g = q / float2(1.2, 0.6); float j = Joint(g, 0.0095); float2 hg = frac(q * 22.0) - 0.5; float fw = saturate(1.0 - fwidth(q.x) * 90.0); float dot1 = step(0.55, FRHash(floor(q * 22.0))) * smoothstep(0.16, 0.08, length(hg)) * fw; c *= (0.965 + 0.05 * FRHash(floor(g))) * (1.0 - 0.28 * dot1); c = lerp(c, c * 1.05, j); float edge = Joint(g, 0.016) - j; c *= 1.0 - 0.35 * saturate(edge); s = 0.05;
                    }
                    else if (kind == 13)
                    {   // boiled rice, minced meat, shaved ice: grains
                        float2 g = q * 150.0; float2 id = floor(g), f = frac(g); float best = 9.0, hb = 0.0; float2 to = 0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 o = float2(x, y), h = float2(FRHash(id + o), FRHash(id + o + 7.7)); float2 r = o + h - f; r = float2(r.x * 1.5 + r.y * (h.x - 0.5), r.y); float d = dot(r, r); if (d < best) { best = d; hb = h.x; to = r; } }
                        float fw = saturate(1.3 - fwidth(g.x) * 0.9); c *= lerp(0.93, (1.10 - 0.55 * saturate(best)) * (0.90 + 0.16 * hb), fw); bump = -to * 0.9 * fw; s = max(s, 0.38);
                    }
                    else if (kind == 14) { float p1 = N(q * 7.0), p2 = N(q * 19.0), p3 = N(q * 3.1); c *= 0.62 + 0.46 * p1 + 0.24 * p3; c = lerp(c, c * half3(1.12, 0.80, 0.55), saturate(p2 * 2.0 - 1.05)); s = 0.72 + 0.16 * p2; bump = float2(p1 - 0.5, p2 - 0.5) * 0.45; }   // greasy, wet: skin, gravy, fried things
                    else if (kind == 15) { float p1 = N(q * 14.0); c *= 0.86 + 0.26 * p1; s = 0.22; bump = float2(p1 - 0.5, fine - 0.5) * 0.16; }                                                     // rubber, rough plastic
                    else if (kind == 16) { float p1 = N(q * 3.3); c *= 0.93 + 0.10 * m + 0.05 * p1; s = 0.05; bump = float2(p1 - 0.5, fine - 0.5) * 0.09; }                                              // plaster on a wall
                    else if (kind == 17) { float v1 = N(float2(q.x * 3.0, q.y * 0.6)); c *= 0.72 + 0.50 * v1 + 0.12 * fine; s = 0.45; }                                                                  // leaves
                    else if (kind == 18) { float w = sin(q.y * 90.0); c *= 0.86 + 0.14 * w; bump.y = cos(q.y * 90.0) * 0.5; s = 0.45; metal = 0.4; }                                                      // ribbed sheet
                    else if (kind == 19) { float v1 = N(q * 1.7 + i.uv.x * 9.0), v2 = N(q * 5.0); c *= 0.94 + 0.10 * v1; s = 0.90 - 0.06 * v2; }                                                          // broth, glaze: a wet mirror
                    else if (kind == 20) { float2 g = q / 0.3; float j = Joint(g, 0.008); float sp = N(q * 15.0), sp2 = N(q * 6.0 + 0.4); c *= 0.86 + 0.10 * m; c = lerp(c, c * 0.55, step(0.64, sp)); c = lerp(c, half3(0.75, 0.72, 0.66), step(0.70, sp2) * 0.6); c = lerp(c, c * 0.5, j); s = lerp(0.55, 0.1, j); bump = -Lean(g, 0.008) * 0.3; }   // speckled tiles, 30 cm: the hawker centre's floor
                    if (kind == 3 || kind == 11) s *= 0.94 + 0.08 * m;
                }
                if (any(bump)) { float3 T = face == 1 ? float3(1, 0, 0) : face == 0 ? float3(0, 0, 1) : float3(1, 0, 0), B = face == 1 ? float3(0, 0, 1) : float3(0, 1, 0); n = normalize(n + TransformObjectToWorldDir(T) * bump.x + TransformObjectToWorldDir(B) * bump.y); }
                c *= _BaseColor.rgb;
                // the lamps' light from the mesh, dimmed in the corners like everything else, and what a smooth surface mirrors of a lit room: brighter above, where the lamps are, darker below
                half ao = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS)).indirectAmbientOcclusion;
                #endif
                float3 R = reflect(-V, n); float nv = saturate(dot(n, V)), g2 = s * s; half3 F0 = lerp(half3(0.04, 0.04, 0.04), c, metal), F = F0 + (max(half3(g2, g2, g2), F0) - F0) * pow(1.0 - nv, 5.0); half3 light = _EmissionColor.rgb * L * _Bake * ao;
                float up = R.y, room = lerp(0.42, 1.0, smoothstep(-0.7, 0.3, up)) + smoothstep(0.55, 0.98, up) * 1.5 * g2; half3 env = light * room * 1.15 + max(0.0, SampleSH(lerp(n, R, g2))) * (1.0 - _Bake * 0.6) * ao;
                float lean = 0.86 + 0.14 * dot(n, normalize(i.n)) + dot(n - normalize(i.n), float3(0.15, 0.9, 0.1)) * 0.35;   // grain and joints show in the lamps' light, too
                half3 e = c * (1.0 - metal) * light * saturate(lean) * 1.0 + env * F * (0.35 + 0.65 * g2) * (metal > 0.1 ? 1.0 : 0.85);
                return FRShade(i, n, c, metal, s, 1, e);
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
            float4 _BaseColor, _EmissionColor, _InkTex_TexelSize; float _Smoothness, _Mode, _Bake;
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
            #include "Assets/Resources/Shaders/FRCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _EmissionColor, _InkTex_TexelSize; float _Smoothness, _Mode, _Bake;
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
            #include "Assets/Resources/Shaders/FRCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _EmissionColor, _InkTex_TexelSize; float _Smoothness, _Mode, _Bake;
            CBUFFER_END
            #include "Assets/Resources/Shaders/FRPasses.hlsl"
            ENDHLSL
        }
    }
}
