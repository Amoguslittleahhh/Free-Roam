Shader "FreeRoam/Foliage"
{   // trees, shrubs, grass: leaves from one picture with holes, bark in the same draw (texture coordinates from 2 on), swaying in the wind; light shines through the leaves
    Properties
    {
        _BaseMap ("Leaves", 2D) = "white" {}
        _BarkMap ("Bark", 2D) = "gray" {}
        _BarkBump ("Bark relief", 2D) = "bump" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _BarkColor ("Bark tint", Color) = (1,1,1,1)
        _Cutoff ("Cut", Float) = 0.4
        _Sway ("Sway", Float) = 1
        _Gloss ("Gloss", Float) = 0.3
        _FadeFrom ("Shrinks away from (0: never)", Float) = 0
        _NoiseTex ("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Assets/Resources/Shaders/FRCommon.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor, _BarkColor; float _Cutoff, _Sway, _Gloss, _FadeFrom;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BarkMap); SAMPLER(sampler_BarkMap); TEXTURE2D(_BarkBump);
        float4 _FRWind;   // xz: direction and strength (m/s) of the wind
        struct FIn { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct FV { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half3 n : TEXCOORD2; half4 t : TEXCOORD3; half4 c : TEXCOORD4; float fog : TEXCOORD5; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float3 Swayed(float3 w, half4 c)
        {   // c: r how freely it hangs, g its own rhythm
            float t = _Time.y, ph = c.g * 6.283 + dot(w.xz, float2(0.13, 0.17)), wind = 0.35 + 0.16 * length(_FRWind.xz); float2 d = _FRWind.xz + float2(0.6, 0.35); d /= max(length(d), 0.01);
            float slow = sin(t * 0.9 + ph) * 0.6 + sin(t * 1.7 + ph * 1.7) * 0.4 + 0.5, quick = sin(t * 4.3 + ph * 5.0 + w.y); float a = c.r * c.r * _Sway * wind; w.xz += d * a * 0.16 * slow + float2(-d.y, d.x) * a * 0.035 * quick; w.y += a * 0.05 * quick; return w;
        }
        FV Vert(FIn v)
        {
            FV o = (FV)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); float3 p = v.positionOS.xyz;
            if (_FadeFrom > 0) { float3 root = TransformObjectToWorld(float3(p.x, 0, p.z)); p.y *= saturate(1.6 - distance(root, _WorldSpaceCameraPos) / _FadeFrom); }
            o.ws = Swayed(TransformObjectToWorld(p), v.color); o.positionCS = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(v.normalOS); o.t = half4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w); o.uv = v.uv; o.c = v.color; o.fog = ComputeFogFactor(o.positionCS.z); return o;
        }
        void Hole(FV i) { if (i.uv.x < 1.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); }
        // colour and normal of what is hit
        half3 Skin(FV i, out half3 n, out bool leaf)
        {
            leaf = i.uv.x < 1.5; n = normalize(i.n);
            if (leaf) { half4 k = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); clip(k.a - _Cutoff); half3 c = k.rgb * _BaseColor.rgb; c *= lerp(half3(0.80, 0.86, 0.80), half3(1.24, 1.12, 0.90), i.c.a); half grey = dot(c, half3(0.30, 0.59, 0.11)); return lerp(grey.xxx, c, 0.74) * half3(1.02, 0.95, 0.92); }   // (the picture's greens are fresher than any leaf in the heat of a street)
            half3 b = SAMPLE_TEXTURE2D(_BarkMap, sampler_BarkMap, i.uv).rgb * _BarkColor.rgb, m = UnpackNormal(SAMPLE_TEXTURE2D(_BarkBump, sampler_BarkMap, i.uv)); half3 T = normalize(i.t.xyz), B = cross(n, T) * i.t.w; n = normalize(T * m.x * 1.3 + B * m.y * 1.3 + n * m.z);
            return b * lerp(half3(0.72, 0.80, 0.66), half3(1.08, 1.05, 1.0), FRNoise(i.ws.xz * 0.7 + i.ws.y * 0.21).r);
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            half3 Lit(Light l, half3 n, half3 v, half3 c, bool leaf)
            {
                half nl = dot(n, l.direction), at = l.distanceAttenuation * l.shadowAttenuation; if (!leaf) return c * l.color * at * saturate(nl);
                half thru = pow(saturate(dot(v, -l.direction) * 0.6 + 0.4), 3.0) * 0.75 * saturate(0.6 - nl * 0.4); half3 h = normalize(l.direction + v); half sp = pow(saturate(dot(n, h)), 24.0) * _Gloss;
                return l.color * at * (c * (saturate(nl * 0.72 + 0.28) + thru * half3(1.25, 1.15, 0.35)) + sp * 0.16);
            }
            half4 Frag(FV i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); half3 n; bool leaf; half3 c = Skin(i, n, leaf); half ao = i.c.b; c *= lerp(1.0, 0.75, _FRWet);
                InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.positionCS = i.positionCS; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); half3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                half so = 1, sd = 1;
            #if defined(_SCREEN_SPACE_OCCLUSION)
                AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV); so = f.indirectAmbientOcclusion; sd = f.directAmbientOcclusion;
            #endif
                Light l = GetMainLight(TransformWorldToShadowCoord(i.ws), i.ws, half4(1, 1, 1, 1)); half3 sky = SampleSH(n); if (leaf) { sky = lerp(sky, SampleSH(half3(0, 1, 0)), 0.30); ao = max(ao, 0.42); } half3 o = c * sky * ao * so + Lit(l, n, v, c, leaf) * lerp(0.45, 1.0, ao) * sd; if (leaf) o += c * l.color * half3(0.085, 0.090, 0.040) * saturate(l.direction.y * 1.4) * so;   // what comes through the whole crown: from below it is never black
                o += c * FRGlow(float3(i.ws.x, min(i.ws.y, 7.5), i.ws.z), half3(0, 1, 0)) * (leaf ? 0.75 * smoothstep(12.0, 5.0, i.ws.y) : 0.8);
            #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light a = GetAdditionalLight(lightIndex, i.ws, half4(1, 1, 1, 1)); o += Lit(a, n, v, c, leaf) * ao;
                LIGHT_LOOP_END
            #endif
                o = MixFog(o, InitializeInputDataFog(float4(i.ws, 1.0), i.fog)); return half4(o, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SVert
            #pragma fragment SFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection, _LightPosition;
            FV SVert(FIn v)
            {
                FV o = (FV)0; UNITY_SETUP_INSTANCE_ID(v); float3 p = Swayed(TransformObjectToWorld(v.positionOS.xyz), v.color), n = TransformObjectToWorldNormal(v.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - p);
            #else
                float3 l = _LightDirection;
            #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n * (v.uv.x < 1.5 ? 0.0 : 1.0), l))); o.uv = v.uv; return o;
            }
            half4 SFrag(FV i) : SV_Target { Hole(i); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment DFrag
            #pragma multi_compile_instancing
            half DFrag(FV i) : SV_Target { Hole(i); return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment NFrag
            #pragma multi_compile_instancing
            half4 NFrag(FV i) : SV_Target { Hole(i); return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
        Pass
        {   // for the pictures of far trees (Editor/TreeBake.cs)
            Name "Flat" Tags { "LightMode" = "FRFlat" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FlatVert
            #pragma fragment Frag
            FV FlatVert(FIn v) { FV o = (FV)0; o.ws = v.positionOS.xyz; o.positionCS = mul(UNITY_MATRIX_VP, float4(o.ws, 1)); o.n = v.normalOS; o.t = v.tangentOS; o.uv = v.uv; o.c = v.color; return o; }
            half4 Frag(FV i) : SV_Target { half3 n; bool leaf; half3 c = Skin(i, n, leaf); return half4(c * lerp(0.55, 1.0, i.c.b), 1); }
            ENDHLSL
        }
    }
}
