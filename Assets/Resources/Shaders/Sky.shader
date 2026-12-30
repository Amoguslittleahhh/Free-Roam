// Clear-air scattering (Rayleigh + haze, Kasten-Young air mass) with a wind-blown cloud layer lit by the sun, stars, the moon and the city's glow.
// The same formula runs in CityArt.Sky (C#), which feeds the ambient light and the haze colour, so sky and street always match.
Shader "FreeRoam/Sky"
{
    Properties { _NoiseTex ("Noise", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            float4 _FRSunDir, _FRMoonDir; float _FRCloud, _FRRain, _FRNight, _FRGloom, _FRFlash, _FRHaze;   // gloom: how dark the thunderclouds are; flash: lightning in them; haze: smoke low over the city
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 v : POSITION) { V o; o.p = TransformObjectToHClip(v.xyz); o.d = v.xyz; return o; }

            static const float3 bR = float3(0.0487, 0.1134, 0.278); static const float bM = 0.085;
            float Mass(float y) { y = max(y, 0.0); return 1.0 / (y + 0.50572 * pow(max(96.07995 - degrees(acos(min(y, 1.0))), 0.1), -1.6364)); }
            float3 Air(float3 d, float3 s)
            {
                float3 b = bR + bM; float y = max(d.y, 0.0), c = dot(d, s), ms = Mass(s.y), mv = min(Mass(y), 14.0), g = 0.78;
                float pR = 0.0597 * (1.0 + c * c), pM = 0.0796 * (1.0 - g * g) / pow(max(1.0 + g * g - 2.0 * g * c, 1e-3), 1.5), e = degrees(asin(clamp(s.y, -1.0, 1.0)));
                float day = smoothstep(-7.0, 2.0, e), tw = saturate((e + 9.0) / 9.0) * saturate((16.0 - e) / 16.0);
                float3 T = exp(-b * min(ms, 30.0) * (0.42 - 0.22 * sqrt(y))), S = (bR * (pR + 0.040) + bM * (pM * 0.62 + 0.020)) / b * (1.0 - exp(-b * mv));
                return 15.0 * day * T * S * (1.0 - 0.5 * exp(-y * 7.0)) + tw * float3(0.040, 0.062, 0.120) * (0.45 + 0.55 * y);
            }
            float N(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, uv, 0).r; }
            float Cloud(float2 uv) { return N(uv) * 0.56 + N(uv * 2.63 + 0.31) * 0.27 + N(uv * 6.9 + 0.77) * 0.17; }
            float H(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }

            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d), s = normalize(_FRSunDir.xyz), up = float3(d.x, abs(d.y), d.z); float y = max(up.y, 0.0), e = degrees(asin(clamp(s.y, -1.0, 1.0)));
                float3 sunT = exp(-(bR + bM) * min(Mass(s.y), 38.0)) * smoothstep(-1.0, 1.0, e), c = Air(up, s);
                float night = _FRNight; c += float3(0.0040, 0.0055, 0.0105) * night + float3(0.060, 0.042, 0.026) * night * exp(-y * 5.0);       // starlit air, the glow of the city
                if (night > 0.2 && d.y > 0.02)
                {
                    float3 q = floor(d * 260.0); float h = H(q); float3 f = frac(d * 260.0) - 0.5; c += step(0.9975, h) * smoothstep(0.35, 0.05, length(f)) * (0.25 + 2.2 * frac(h * 971.0)) * smoothstep(0.03, 0.4, y) * night * 0.55;
                    float3 md = normalize(_FRMoonDir.xyz); float md1 = dot(d, md); c += float3(0.9, 0.92, 0.85) * smoothstep(0.99995, 0.99997, md1) * (0.75 + 0.5 * N(d.xz * 40.0)) * 2.2 * night + float3(0.20, 0.22, 0.26) * pow(saturate(md1), 900.0) * night * 0.25;
                }
                c += sunT * smoothstep(0.999955, 0.99998, dot(d, s)) * 90.0 * (1.0 - 0.95 * max(_FRRain, _FRGloom)) * (1.0 - 0.8 * _FRHaze); float gl = max(_FRRain, _FRGloom);
                // cumulus sheet about 1.5 km up
                if (d.y > 0.004)
                {
                    float2 uv = d.xz / (d.y + 0.09) * 0.105 + _Time.y * float2(0.00055, 0.00023); float n = Cloud(uv), lo = 0.80 - 0.62 * _FRCloud, dens = smoothstep(lo, lo + 0.24, n);
                    if (dens > 0.001)
                    {
                        float2 to = s.xz / max(abs(s.y) + 0.25, 0.25) * 0.012; float sh = smoothstep(lo - 0.05, lo + 0.34, Cloud(uv + to)), mu = dot(d, s);
                        float lit = exp(-2.1 * sh) * (0.75 + 0.9 * pow(saturate(mu), 8.0) * (1.0 - dens)); float3 amb = Air(float3(0, 1, 0), s) * 0.55 + Air(normalize(float3(-s.x, 0.25, -s.z)), s) * 0.55;
                        amb = lerp(amb, dot(amb, float3(0.3, 0.55, 0.15)) * float3(0.97, 1.0, 1.04), 0.45 + 0.5 * gl);   // cloud is white: it mixes all the light that reaches it
                        float3 cl = sunT * 2.05 * lit * (1.0 - 0.93 * gl) + amb * lerp(1.0, 0.55, dens * 0.6) * lerp(1.0, 0.30 + 0.34 * smoothstep(0.75, 0.30, n), gl * gl) + float3(0.040, 0.031, 0.024) * night;
                        cl += float3(0.75, 0.82, 1.0) * _FRFlash * (0.35 + 2.2 * n * n); c = lerp(c, cl, dens * lerp(0.94, 1.0, gl) * smoothstep(0.004, 0.13, d.y));
                    }
                }
                float hz = _FRHaze * exp(-y * 2.2); c = lerp(c, dot(c, float3(0.3, 0.55, 0.15)) * float3(1.08, 1.0, 0.84), hz * 0.85);
                if (d.y < 0.0) c *= lerp(1.0, 0.35, saturate(-d.y * 4.0));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
