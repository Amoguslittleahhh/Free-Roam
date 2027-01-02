Shader "FreeRoam/Front"
{
    // Walls with windows in them. One rectangle carries a whole wall: a grid of cells (bay x storey), in each an opening set back into the wall, with its frame, its panes, and a room behind the glass (worked out along the line of sight, no geometry).
    // Everything is measured in metres, so it is as sharp at arm's length as at the end of the street. The numbers come with the mesh (City.Front in CityFront.cs), so one material serves every wall of the city.
    Properties { _BaseColor ("Tint", Color) = (1,1,1,1) _NoiseTex ("Noise", 2D) = "gray" {} }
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
            #include "Assets/Resources/Shaders/FRFront.hlsl"

            // where the ray from o along d (z into the building) leaves a box x0..x1, 0..H, 0..D. side: 0 back, 1 left or right wall, 2 floor, 3 ceiling
            float3 InBox(float3 o, float3 d, float x0, float x1, float H, float D, out int side)
            {
                float tx = ((d.x > 0 ? x1 : x0) - o.x) / (abs(d.x) < 1e-4 ? 1e-4 : d.x), ty = ((d.y > 0 ? H : 0.0) - o.y) / (abs(d.y) < 1e-4 ? 1e-4 : d.y), tz = (D - o.z) / d.z, t = min(tz, min(tx, ty)); side = t == tz ? 0 : t == tx ? 1 : d.y < 0 ? 2 : 3; return o + d * t;
            }
            // the room behind the glass: its colour as lit by its own lamps; 'sun': how much daylight reaches the spot
            half3 Home(float3 o, float3 d, float4 w, float H, float3 h, out half sun)
            {
                int s; float x0 = w.x - 0.7, x1 = w.y + 0.7; float3 q = InBox(o, d, x0, x1, H, 3.4, s); half3 paint = FRHue(h.y, 0.08, 0.80), c = paint; sun = exp(-q.z * 0.55);
                if (s == 0)
                {   // wardrobe and picture, or a door and a poster
                    float a = (q.x - x0) / (x1 - x0); if (h.z < 0.5) { if (a > 0.12 && a < 0.62 && q.y < 2.05) c = lerp(half3(0.42, 0.29, 0.18), half3(0.66, 0.60, 0.52), step(0.5, frac(h.x * 9.0))) * (abs(a - 0.37) < 0.006 ? 0.5 : 1.0); else if (a > 0.72 && a < 0.92 && abs(q.y - 1.55) < 0.28) c = FRHue(h.x * 5.0, 0.5, 0.5); }
                    else if (a > 0.55 && a < 0.87 && q.y < 2.1) c = half3(0.55, 0.42, 0.30); else if (a < 0.45 && abs(q.y - 1.5) < 0.35 && a > 0.12) c = FRHue(h.x * 3.0, 0.45, 0.55);
                }
                else if (s == 1) c = q.y < 0.95 && q.z > 1.2 ? FRHue(h.x * 7.0, 0.35, 0.45) : paint * 0.92; else if (s == 2) c = half3(0.42, 0.33, 0.25); else { c = half3(0.85, 0.85, 0.83); if (length(q.xz - float2((x0 + x1) * 0.5, 1.7)) < 0.24) c = 5.0; }
                return c;
            }
            half3 Office(float3 o, float3 d, float x0, float x1, float H, float3 h, out half sun)
            {
                int s; float3 q = InBox(o, d, x0, x1, H, 9.0, s); half3 c = half3(0.72, 0.72, 0.70); sun = exp(-q.z * 0.33);
                if (s == 3) { float2 k = abs(frac(float2(q.x / 1.8, q.z / 2.4)) - 0.5); c = half3(0.62, 0.62, 0.60) * (k.x < 0.485 && k.y < 0.485 ? 1.0 : 0.8); if (k.x < 0.16 && k.y < 0.25) c = half3(3.4, 3.5, 3.6); }
                else if (s == 2) c = lerp(half3(0.18, 0.20, 0.23), half3(0.26, 0.24, 0.21), step(0.5, h.x)); else if (s == 0) { float a = frac(q.x / 3.7 + h.y); c = a < 0.06 ? half3(0.35, 0.35, 0.35) : a < 0.45 ? lerp(half3(0.62, 0.64, 0.64), FRHue(h.z, 0.55, 0.45), step(0.6, h.x)) : half3(0.74, 0.73, 0.70); }
                float t = 1e5;   // three rows of desks with screens and chairs
                for (int r = 0; r < 3; r++)
                {
                    float z = 1.3 + r * 2.4, k = (z - o.z) / d.z; float3 p = o + d * k; if (k > 0 && k < t && z < q.z && p.x > x0 + 0.3 && p.x < x1 - 0.3)
                    {
                        float u = p.x / 1.6 + r * 0.37 + h.z, id = FRHash(float2(floor(u), r + h.x * 57.0)); u = frac(u); bool dk = u > 0.12 && u < 0.90;
                        if (p.y > 0.70 && p.y < 0.76 && dk) { c = half3(0.62, 0.52, 0.40); t = k; } else if (p.y < 0.70 && dk && (u < 0.17 || u > 0.85 || id > 0.6)) { c = half3(0.30, 0.31, 0.33); t = k; }
                        else if (p.y > 0.84 && p.y < 1.18 && u > 0.34 && u < 0.68) { c = id > 0.45 ? half3(0.10, 0.11, 0.12) : half3(0.55, 0.75, 1.0); t = k; } else if (p.y < 1.05 && u > 0.40 && u < 0.62 && id < 0.55) { c = half3(0.10, 0.12, 0.16); t = k; }
                    }
                }
                if (t < 1e4) sun = exp(-(o.z + d.z * t) * 0.33); return c;
            }
            half3 HotelRoom(float3 o, float3 d, float4 w, float H, out half sun)
            {
                int s; float3 q = InBox(o, d, w.x - 0.35, w.y + 0.35, H, 5.0, s); half3 c = half3(0.72, 0.62, 0.50); sun = exp(-q.z * 0.45); if (s == 2) c = half3(0.34, 0.22, 0.20); else if (s == 3) c = 0.8; else if (s == 1 && q.z > 1.4 && q.z < 3.9) { if (q.z < 3.4) { if (q.y < 0.62) c = 0.85; else if (q.y < 1.35) c = half3(0.34, 0.22, 0.14); } if (abs(q.z - 3.7) < 0.18 && abs(q.y - 1.2) < 0.2) c = half3(4.0, 3.0, 1.9); } return c;
            }
            half3 LobbyRoom(float3 o, float3 d, float H, float3 h, out half sun)
            {   // stone floor, downlights, a timber wall with lift doors, a desk before it
                int s; float3 q = InBox(o, d, -0.4, 99.0, H, 8.0, s); sun = exp(-q.z * 0.25); half3 c = half3(0.74, 0.70, 0.63);
                if (s == 2) { float2 k = abs(frac(q.xz / 0.9) - 0.5); c = half3(0.52, 0.49, 0.45) * (max(k.x, k.y) > 0.492 ? 0.7 : 1.0); }
                else if (s == 3) { float2 k = frac(q.xz / 1.8) - 0.5; c = 0.78; if (length(k) < 0.055) c = half3(9.0, 8.2, 7.0); }
                else if (s == 0) { float a = frac((q.x + 40.0) / 5.6); c = half3(0.40, 0.27, 0.17) * (0.9 + 0.2 * step(0.5, frac(q.x / 0.6))); if ((a < 0.17 || a > 0.30 && a < 0.47) && q.y < 2.3) c = half3(0.62, 0.63, 0.65) * (abs(a - 0.085) < 0.003 || abs(a - 0.385) < 0.003 ? 0.4 : 1.0); if (a > 0.6 && a < 0.95 && abs(q.y - 1.7) < 0.5) c = FRHue(h.x, 0.4, 0.6); }
                float k2 = (5.4 - o.z) / d.z; float3 p = o + d * k2; float a2 = frac((p.x + 40.0) / 9.0); if (k2 > 0 && q.z > 5.4 && p.y < 1.1 && a2 > 0.3 && a2 < 0.68) c = p.y > 1.04 ? half3(0.80, 0.78, 0.74) : half3(0.24, 0.20, 0.17);
                return c;
            }

            half4 Frag(V2 i) : SV_Target
            {
                float3 n = normalize(i.n), up = float3(0, 1, 0), T = normalize(cross(n, up)), vw = GetWorldSpaceNormalizeViewDir(i.ws), v = -vw; float3 d = float3(dot(v, T), v.y, max(dot(v, -n), 0.04));
                float2 cs = i.cell.xy, c = floor(i.uv / cs), q = i.uv - c * cs, fw = max(fwidth(i.uv), 0.0004); float f = max(fw.x, fw.y); int glaze = (int)(fmod(i.cell.z, 16.0) + 0.5), skin = (int)(i.cell.z / 16.0 + 0.01); float seed = i.cell.w; float3 h = FRHash3(c * float2(3.0, 5.0) + float2(seed * 7.0, seed * 3.0) + 11.0);
                float x0 = i.win.x, x1 = i.win.y, y0 = i.win.z, y1 = i.win.w, along = abs(n.x) > abs(n.z) ? i.ws.z : i.ws.x; float2 wp = float2(along, i.ws.y); half3 wall = i.wall.rgb, fr = i.frame.rgb; int tint = (int)(i.wall.a * 8.0 + 0.5); float leaves = max(1.0, floor(i.frame.a * 15.0 + 0.5));
                float back = glaze == BALCONY ? 0.22 : glaze == HOLE ? 0.6 : glaze == CURTAIN ? 0.05 : glaze == OFFICE ? 0.12 : glaze == LOBBY ? 0.10 : glaze == DOOR ? 0.07 : 0.11, near = saturate(1.5 - f / 0.05); float2 w = q + d.xy * (back / d.z) * near;   // near by, the glass lies behind the face of the wall
                float open = FRBand(q.x, x0, x1, fw.x) * FRBand(q.y, y0, y1, fw.y), deep = FRBand(w.x, x0, x1, fw.x) * FRBand(w.y, y0, y1, fw.y);
                FRSurf g; g.c = wall; g.s = 0.14; g.m = 0; g.o = 1; g.t = 0; half3 e = 0; float glass = 0;
                // ---------- the wall ----------
                if (open < 0.999)
                {
                    if (skin == 1) { FRBrick(g, wp, f); g.c *= lerp(0.82, 1.08, FRNoise(wp / 11.0).r); }
                    else if (skin == 3) { FRTiles(g, wp + float2(0.0, 0.1), float2(0.9, 0.6), f, 0.6); g.s = 0.45; g.c *= lerp(0.88, 1.08, FRNoise(wp / 3.1).r); }
                    else if (skin == 4) { FRTiles(g, wp, float2(0.05, 0.05), f, 0.75); g.s = 0.5; g.c *= lerp(0.88, 1.04, FRNoise(wp / 9.0).r); }
                    else if (skin == 5) { g.s = 0.62; g.m = 0.35; float j = max(FRLine(min(q.x, cs.x - q.x), 0.0, 0.007, fw.x), FRLine(min(abs(q.y - y0 + 0.02), abs(q.y - y1 - 0.02)), 0.0, 0.007, fw.y)); g.c *= (1.0 - 0.6 * j) * lerp(0.92, 1.05, FRNoise(wp / 17.0).r); }
                    else
                    {
                        FRPlaster(g, wp, i.ws.y, f); float j = skin == 2 ? max(FRLine(min(q.x, cs.x - q.x), 0.0, 0.010, fw.x), FRLine(min(q.y, cs.y - q.y), 0.0, 0.010, fw.y)) : FRLine(min(q.y, cs.y - q.y), 0.0, 0.006, fw.y) * 0.7; g.c *= 1.0 - 0.55 * j; if (skin == 2) g.c *= lerp(0.94, 1.03, h.x);
                    }
                    // rain runs off both ends of a sill and leaves its marks below it
                    if (y0 > 0.3 && q.y < y0) { float below = y0 - q.y, r = FRNoise(float2(along / 0.41, i.ws.y / 7.0)).r, ends = exp(-abs(q.x - x0) * 7.0) + exp(-abs(q.x - x1) * 7.0); g.c *= lerp(half3(1, 1, 1), half3(0.70, 0.68, 0.62), saturate(ends + 0.35 * FRBand(q.x, x0, x1, 0.06)) * smoothstep(0.30, 0.75, r) * exp(-below * 1.4) * (skin == 5 ? 0.2 : 0.8)); }
                    // a painted moulding around the opening
                    if (glaze != CURTAIN && glaze != LOBBY && skin != 5 && skin != 4) { float2 r = max(float2(x0, y0) - q, q - float2(x1, y1)); float edge = max(r.x, r.y); g.c = lerp(g.c, skin == 1 ? half3(0.50, 0.48, 0.44) : g.c * 1.06, 0.8 * saturate((0.07 - edge) / f + 0.5)); g.o *= lerp(0.80, 1.0, saturate(edge / 0.05)); }
                }
                // ---------- the opening ----------
                if (open > 0.001)
                {
                    FRSurf b; b.c = wall * 0.85; b.s = 0.2; b.m = 0; b.o = 0.75; b.t = 0; float gl = 0; half3 be = 0; float W = x1 - x0, Hh = y1 - y0;
                    if (deep < 0.5) { float2 r = max(float2(x0, y0) - w, w - float2(x1, y1)); if (r.x > r.y) { b.t = float2(w.x < x0 ? 1.0 : -1.0, 0) * 2.5; b.c *= 0.9; } else { b.t = float2(0, w.y < y0 ? 2.5 : -2.5); b.c *= w.y < y0 ? 1.0 : 0.62; } }   // jambs, sill, underside of the lintel
                    else if (glaze == DOOR && leaves > 1.5)
                    {   // the two leaves of a lift
                        b.c = fr * lerp(0.88, 1.05, FRNoise(float2(w.x * 0.4, w.y * 9.0)).r); b.m = 0.7; b.s = 0.62; b.o = 0.95; b.c *= 1.0 - 0.85 * FRLine(w.x, (x0 + x1) * 0.5, 0.005, f);
                    }
                    else if (glaze == DOOR)
                    {   // a panelled or boarded door in its frame
                        float2 r = min(w - float2(x0, y0), float2(x1, y1) - w), u = (w - float2(x0, y0)) / float2(W, Hh); float edge = min(r.x, y1 - w.y); int kind = (int)(h.x * 3.999); b.c = fr * lerp(0.85, 1.1, h.y) * lerp(0.90, 1.08, FRNoise(float2(w.x * 6.0, w.y * 0.35) + h.xy).r); b.s = 0.35; b.o = 0.9;
                        float2 k = kind == 0 ? float2(frac(u.x * 2.0), frac(u.y * 3.0)) : kind == 1 ? float2(u.x, frac(u.y * 2.0)) : float2(0.5, frac(u.y * 6.0)), a = min(k, 1.0 - k) * (kind == 0 ? float2(0.45, 0.7) : kind == 1 ? float2(0.9, 1.05) : float2(1.0, 0.35)); float m = min(a.x, a.y);
                        if (kind < 3) { b.c *= 1.0 - 0.45 * FRLine(m, kind == 2 ? 0.0 : 0.09, 0.006, f); if (kind < 2) b.t += 0.35 * FRLine(m, 0.10, 0.012, f) * (a.x < a.y ? float2(k.x < 0.5 ? -1 : 1, 0) : float2(0, k.y < 0.5 ? -1 : 1)); }
                        if (length(w - float2(x1 - 0.12, y0 + 1.02)) < 0.035) { b.c = 0.55; b.m = 0.9; b.s = 0.7; } if (edge < 0.055) { b.c = fr * 0.55; b.t = 0; b.o = 1; }
                    }
                    else if (glaze == HOLE) { b.c = 0.03; b.o = 0.4; }
                    else
                    {
                        // frame and bars
                        float2 r = min(w - float2(x0, y0), float2(x1, y1) - w); float bw = glaze == CURTAIN ? 0.030 : glaze == OFFICE || glaze == LOBBY ? 0.032 : 0.028, pitch = W / leaves, bar = max(FRLine(min(r.x, r.y), 0.0, bw * 1.5, f), leaves > 1.5 ? FRRepeat(w.x - x0, pitch, bw, fw.x) : 0.0);
                        if (glaze == BALCONY || glaze == HOTEL && Hh > 2.0) bar = max(bar, FRLine(w.y, y0 + 0.06, 0.05, f)); if ((glaze == HOME || glaze == SCHOOL) && Hh > 1.4) bar = max(bar, FRLine(w.y, y1 - 0.42, 0.02, f)); if (glaze == WORKSHOP) bar = max(bar, FRRepeat(w.y - y0, Hh / 3.0, 0.02, fw.y)); if (glaze == LOBBY && Hh > 3.0) bar = max(bar, FRLine(w.y, y0 + 2.55, 0.03, f)); if (glaze == CURTAIN && Hh > 2.6) bar = max(bar, FRLine(w.y, y0 + Hh * 0.72, 0.018, f));
                        // the room and who is in
                        float day = saturate(1.0 - _FRNight), lit; half sun; half3 room, warm = lerp(half3(1.0, 0.80, 0.55), half3(0.90, 0.97, 1.0), step(0.6, h.y)); float H = max(cs.y - 0.25, y1 + 0.1); float3 o = float3(w, 0); bool homes = glaze == HOME || glaze == LOUVRE || glaze == BALCONY;
                        float2 grp = float2(floor(c.x / 4.0), c.y); float3 hr = FRHash3(grp * float2(3.0, 5.0) + seed * 1.7 + 5.0);
                        if (homes) lit = step(h.z, 0.58 * _FRWin); else if (glaze == HOTEL) lit = step(h.z, 0.45 * _FRWin); else if (glaze == LOBBY) lit = 1; else if (glaze == OFFICE || glaze == CURTAIN) lit = max(0.55 * day * step(0.25, hr.x), step(hr.z, 0.16 + 0.32 * _FRWin) * (1.0 - day)); else lit = max(0.4 * day * step(0.4, hr.x), 0.9 * step(hr.z, 0.12) * (1.0 - day));
                        lit *= lerp(1.0, homes ? lerp(0.45, 1.05, h.y) : lerp(0.28, 1.0, hr.y * hr.y), 1.0 - day);   // no two lamps are as bright
                        [branch] if (f < 0.12)
                        {
                            if (homes) room = Home(o, d, i.win, H, h, sun); else if (glaze == HOTEL) room = HotelRoom(o, d, i.win, H, sun); else if (glaze == LOBBY) room = LobbyRoom(o + float3(c.x * cs.x, 0, 0), d, H, h, sun);
                            else { o.x += (c.x - grp.x * 4.0) * cs.x; room = Office(o, d, 0.0, cs.x * 4.0, H, hr, sun); warm = lerp(half3(1.0, 0.93, 0.82), half3(0.90, 0.97, 1.0), hr.y); }
                        }
                        else { room = homes ? FRHue(h.y, 0.12, 0.55) : half3(0.60, 0.60, 0.60); sun = 0.35; }
                        room = room * (warm * lit * 0.62 + sun * 0.22 * day + 0.004);
                        // curtains and blinds just behind the glass
                        float a = (w.x - x0) / W; float3 hc = frac(h * 7.31 + 0.17); half3 cl = 0; float cov = 0;
                        if (homes || glaze == HOTEL)
                        {
                            float side = glaze == HOTEL ? 0.16 : hc.x < (_FRNight > 0.5 ? 0.75 : 0.45) ? 0.5 : 0.08 + 0.26 * hc.y; if (hc.z < 0.16 && glaze == HOME) side = 0; cov = side > 0.49 ? 1.0 : 1.0 - FRBand(a, side, 1.0 - side, fw.x / W); half3 tone = glaze == HOTEL ? half3(0.74, 0.66, 0.54) * lerp(0.85, 1.08, hc.y) : FRHue(hc.y * 1.7, 0.06 + 0.26 * hc.z * hc.z, 0.72); float fold = f > 0.03 ? 0.86 : 0.80 + 0.20 * sin(w.x * 46.0 + 3.0 * sin(w.x * 7.0 + h.x * 9.0));
                            cl = tone * fold * (0.30 * day + lit * warm * 0.42 + 0.006); if (glaze == HOTEL && hc.y > 0.4) room = lerp(room, half3(0.80, 0.80, 0.78) * (0.9 + 0.1 * sin(w.x * 60.0)) * (0.30 * day + 0.40 * lit * warm), 0.55);
                            if (glaze == HOME && hc.z < 0.30 && hc.z > 0.16) { cov = FRBand(w.y, y1 - Hh * lerp(0.25, 1.0, hc.y), y1 + 1.0, fw.y); cl = half3(0.74, 0.72, 0.68) * (0.75 + 0.25 * lerp(1.0, saturate(frac(w.y / 0.05) * 1.6), saturate(1.5 - f / 0.012))) * (0.30 * day + lit * warm * 0.35 + 0.006); }
                        }
                        else if ((glaze == OFFICE || glaze == CURTAIN) && hc.x < 0.55) { cov = FRBand(w.y, y1 - Hh * hc.y * hc.y * 0.9, y1 + 1.0, fw.y) * 0.92; cl = half3(0.66, 0.66, 0.63) * (0.26 * day + lit * 0.42) * (0.8 + 0.2 * lerp(1.0, step(0.25, frac(w.y / 0.06)), saturate(1.5 - f / 0.015))); }
                        room = lerp(room, cl, cov);
                        // a grille behind the panes of most homes
                        if (homes && glaze != BALCONY && h.x > 0.30 && f < 0.05) { float gr = max(FRRepeat(w.x - x0, W / max(4.0, floor(W / 0.13)), 0.005, fw.x), max(FRLine(w.y, y0 + Hh * 0.33, 0.006, f), FRLine(w.y, y0 + Hh * 0.72, 0.006, f))); room = lerp(room, fr * (0.16 * day + 0.05 * lit), gr * (1.0 - cov * 0.4)); }
                        half3 tn = TINT[min(tint, 5)]; room *= tn; gl = 1.0 - bar; float2 lean = 0;
                        if (glaze == LOUVRE) { float k = frac((w.y - y0) / 0.11); lean.y = 0.45 * saturate(1.5 - f / 0.03); gl *= 1.0 - 0.7 * FRLine(k * 0.11, 0.0, 0.007, f); room = lerp(room, half3(0.45, 0.50, 0.50) * (0.24 * day + 0.3 * lit), 0.55); }
                        else lean = (FRHash3(c + floor((w.x - x0) / pitch) * 3.0 + seed).xy - 0.5) * (glaze == CURTAIN || glaze == OFFICE ? 0.012 : 0.02);   // no two panes hang quite alike, so each mirrors another piece of sky
                        b.c = lerp(fr, half3(0.02, 0.022, 0.024), gl); b.s = lerp(0.45, 0.96, gl); b.m = lerp(0.3, 0.0, gl); b.t = lean; b.o = lerp(0.85, 1.0, gl);
                        // panes mirror the sky above the roofs opposite, which a picture taken in the street cannot see
                        float3 nn = normalize(n + T * lean.x + up * lean.y), rf = reflect(v, nn); rf.y = abs(rf.y) + 0.12; float fres = pow(1.0 - saturate(dot(vw, nn)), 4.0); half strong = glaze == CURTAIN ? (tint == 4 ? 0.42 : 0.26) : glaze == OFFICE ? 0.16 : 0.07;
                        be = gl * (room * (1.0 - strong) + (strong + 0.62 * fres) * tn * SampleSH(normalize(rf)) * smoothstep(-14.0, 30.0, i.ws.y) * lerp(0.75, 1.1, FRNoise(rf.xz * 0.35 + rf.y).r));
                    }
                    g.c = lerp(g.c, b.c, open); g.s = lerp(g.s, b.s, open); g.m = lerp(g.m, b.m, open); g.o = lerp(g.o, b.o, open); g.t = lerp(g.t, b.t, open); e = be * open; glass = gl * open;
                }
                // the bars of a curtain wall stand before the glass: a lighter and a darker side
                if (glaze == CURTAIN) { float x = min(q.x, cs.x - q.x) * (q.x < cs.x * 0.5 ? 1.0 : -1.0), m = FRLine(x, 0.0, 0.032, fw.x); g.c = lerp(g.c, fr, m); g.s = lerp(g.s, 0.5, m); g.m = lerp(g.m, 0.5, m); e *= 1.0 - m; g.t.x = lerp(g.t.x, clamp(x * 26.0, -0.8, 0.8) * near, m); g.o = lerp(g.o, 1.0, m); }
                if (_FRWet > 0.01) { g.c *= lerp(1.0, 0.80, _FRWet * (1.0 - glass)); g.s = max(g.s, 0.42 * _FRWet); }
                return FRShadeAt(i.ws, i.positionCS, i.fog, normalize(n + T * g.t.x + up * g.t.y), g.c * _BaseColor.rgb, g.m, g.s, g.o, e);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex FRShadowVert
            #pragma fragment FRNone
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Assets/Resources/Shaders/FRFront.hlsl"
            #include "Assets/Resources/Shaders/FRPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fr
            #pragma multi_compile_instancing
            #include "Assets/Resources/Shaders/FRFront.hlsl"
            half Fr(V2 i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fr
            #pragma multi_compile_instancing
            #include "Assets/Resources/Shaders/FRFront.hlsl"
            half4 Fr(V2 i) : SV_Target { return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
}
