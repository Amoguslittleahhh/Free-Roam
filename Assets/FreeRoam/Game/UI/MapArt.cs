using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The city drawn as a printed map: roads with their real widths and rounded corners, the green strip and the cycle path along every pavement, parks with trees and ponds, houses in the colour of what they are used for, water, the railway in the colour of its line.
// The drawing is one mesh made once when the city is ready. From it the graphics chip makes pictures: one of the streets round the player for the radar (made again only when he has gone some way), one as large as the screen for the big map (made again when it is moved or zoomed).
public static class MapArt
{
    static Color32 C(int rgb, byte a = 255) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, a);
    static readonly Color32 land = C(0x1B2627), sea = C(0x10354D), shallow = C(0x1A4C66), shore = C(0x46504F), road = C(0x606F76), kerb = C(0x3A464C), walk = C(0x222D32), strip = C(0x2C4A39), cycle = C(0x8A4A34), lot = C(0x2B373D), line = C(0x93A1A6), zebra = C(0xC9D2D0),
        park = C(0x1F4D39), lawn = C(0x2A6147), tree = C(0x3D8A60), treeDark = C(0x2C6B4A), path = C(0x7C7862), pond = C(0x1F5C78), tarmac = C(0x323D43), bay = C(0x5F6E74), plaza = C(0x4A5150), yard = C(0x3F3B33), camp = C(0x36452C), shadow = C(0x05090B, 120);
    static Mesh city, fine; static Material ink; static readonly int idVP = Shader.PropertyToID("_MapVP"), idHalf = Shader.PropertyToID("_Half"), idTint = Shader.PropertyToID("_Tint");
    static Mesh rail; static readonly List<(Transit.Line line, Mesh mesh)> buses = new List<(Transit.Line, Mesh)>(); static CommandBuffer cmd; static MaterialPropertyBlock block; static float railOf = -1f;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { foreach (var m in new[] { city, fine, rail }) if (m) Object.DestroyImmediate(m); foreach (var (_, m) in buses) if (m) Object.DestroyImmediate(m); if (ink) Object.DestroyImmediate(ink); city = fine = rail = null; ink = null; buses.Clear(); cmd = null; block = null; railOf = -1f; Drawn = 0; }
    public static bool Ready => city && ink; public static int Drawn;   // Drawn: how many pictures were made so far (tests)

    // ---------- the pen ----------
    static readonly List<Vector3> v = new List<Vector3>(); static readonly List<Color32> c = new List<Color32>(); static readonly List<Vector2> w = new List<Vector2>(); static readonly List<int> t = new List<int>();
    static void Rect(float x0, float z0, float x1, float z1, Color32 k) { int a = v.Count; v.Add(new Vector3(x0, z0)); v.Add(new Vector3(x0, z1)); v.Add(new Vector3(x1, z1)); v.Add(new Vector3(x1, z0)); for (int i = 0; i < 4; i++) { c.Add(k); w.Add(Vector2.zero); } t.Add(a); t.Add(a + 1); t.Add(a + 2); t.Add(a); t.Add(a + 2); t.Add(a + 3); }
    const int ARC = 5; static readonly Vector2[] arc = Quarter(); static Vector2[] Quarter() { var o = new Vector2[ARC + 1]; for (int i = 0; i <= ARC; i++) { float a = i * Mathf.PI * 0.5f / ARC; o[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); } return o; }
    static void Round(float x0, float z0, float x1, float z1, float r, Color32 k)
    {
        int a = v.Count, n = 0; v.Add(new Vector3((x0 + x1) * 0.5f, (z0 + z1) * 0.5f)); for (int q = 0; q < 4; q++) for (int i = 0; i <= ARC; i++) { var d = arc[i]; if (q == 1) d = new Vector2(-d.y, d.x); else if (q == 2) d = -d; else if (q == 3) d = new Vector2(d.y, -d.x); v.Add(new Vector3((q == 0 || q == 3 ? x1 - r : x0 + r) + d.x * r, (q < 2 ? z1 - r : z0 + r) + d.y * r)); n++; }
        for (int i = 0; i <= n; i++) { c.Add(k); w.Add(Vector2.zero); } for (int i = 0; i < n; i++) { t.Add(a); t.Add(a + 1 + i); t.Add(a + 1 + (i + 1) % n); }
    }
    static void Disc(float x, float z, float r, Color32 k, int n = 9) { int a = v.Count; v.Add(new Vector3(x, z)); c.Add(k); w.Add(Vector2.zero); for (int i = 0; i < n; i++) { float q = i * 2f * Mathf.PI / n; v.Add(new Vector3(x + Mathf.Cos(q) * r, z + Mathf.Sin(q) * r)); c.Add(k); w.Add(Vector2.zero); t.Add(a); t.Add(a + 1 + i); t.Add(a + 1 + (i + 1) % n); } }
    static Mesh Done(string name) { var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, w); m.SetTriangles(t, 0, false); m.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f); m.UploadMeshData(true); v.Clear(); c.Clear(); w.Clear(); t.Clear(); return m; }
    // a line through points, as wide as the shader makes it
    static Mesh Ribbon(List<Vector2> p, bool loop, Color32 k, string name)
    {
        int n = p.Count; for (int i = 0; i < n; i++)
        {
            Vector2 a = p[loop ? (i - 1 + n) % n : Mathf.Max(0, i - 1)], b = p[loop ? (i + 1) % n : Mathf.Min(n - 1, i + 1)], d0 = (p[i] - a).normalized, d1 = (b - p[i]).normalized; if (d0 == Vector2.zero) d0 = d1; if (d1 == Vector2.zero) d1 = d0; Vector2 m = (d0 + d1).normalized, side = new Vector2(-m.y, m.x); side /= Mathf.Max(0.5f, Vector2.Dot(side, new Vector2(-d0.y, d0.x)));
            v.Add(p[i]); v.Add(p[i]); w.Add(side); w.Add(-side); c.Add(k); c.Add(k); if (i == n - 1 && !loop) break; int q = i * 2, r = (i + 1) % n * 2; t.Add(q); t.Add(q + 1); t.Add(r); t.Add(q + 1); t.Add(r + 1); t.Add(r);
        }
        return Done(name);
    }

    // ---------- the drawing ----------
    static readonly Dictionary<PlaceKind, Color32> use = new Dictionary<PlaceKind, Color32>
    {
        [PlaceKind.Flats] = C(0x7D8C91), [PlaceKind.Condo] = C(0x8898A0), [PlaceKind.Office] = C(0x687F96), [PlaceKind.Hospital] = C(0xA65E5A), [PlaceKind.Police] = C(0x4F7FB5), [PlaceKind.Mall] = C(0xA98A5C), [PlaceKind.Hawker] = C(0xB5794A), [PlaceKind.Convenience] = C(0x9A8468), [PlaceKind.Clothes] = C(0x9A8468), [PlaceKind.Outfitter] = C(0x9A8468), [PlaceKind.Hotel] = C(0x8B7CA6),
        [PlaceKind.School] = C(0xA79A62), [PlaceKind.Library] = C(0xA79A62), [PlaceKind.FireStation] = C(0xA65E5A), [PlaceKind.Petrol] = C(0x6F8F6A), [PlaceKind.Workshop] = C(0x7E776A), [PlaceKind.Depot] = C(0x7E776A), [PlaceKind.Camp] = C(0x66765A), [PlaceKind.Bank] = C(0x6E8F86), [PlaceKind.Temple] = C(0xB2703F), [PlaceKind.Gym] = C(0x7D8C91), [PlaceKind.Station] = C(0x8A6A80),
    };
    public static void Make()
    {
        var sh = Resources.Load<Shader>("Shaders/MapInk"); if (!sh || City.Blocks == null) return; ink = new Material(sh) { name = "map ink", hideFlags = HideFlags.HideAndDontSave }; cmd = new CommandBuffer { name = "city map" }; block = new MaterialPropertyBlock();
        float R = City.HALF + City.ROAD * 0.5f, F = 5000f; var rnd = new System.Random(7); float Rf(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        // land, the sea in the south and east with its shallows, the canal in the west, the quay
        Rect(-F, -F, F, F, land); Rect(-F, -F, F, -R - 8f, sea); Rect(R + 8f, -F, F, F, sea); Rect(-F, -R - 22f, R + 8f, -R - 8f, shallow); Rect(R + 8f, -R - 22f, R + 22f, F, shallow); Rect(-R - 24f, -R - 8f, -R - 5f, F, sea); Rect(-R - 5f, -R - 8f, -R, R + 5f, kerb); Rect(-R, -R - 8f, R + 8f, -R, shore); Rect(R, -R - 8f, R + 8f, R + 5f, shore); Rect(-R - 5f, R, R + 8f, R + 5f, strip);
        for (int i = 0; i < 220; i++) { float x = Rf(-R - 700f, -R - 60f), z = Rf(-R, R + 700f); Disc(x, z, Rf(6f, 16f), i % 3 == 0 ? treeDark : C(0x223630), 8); }
        Rect(-R, -R, R, R, road);
        var at = new Dictionary<(int, int), List<Place>>(); foreach (var p in Places.All) { if (p.block == null || p.secret) continue; var key = (p.block.i, p.block.j); if (!at.TryGetValue(key, out var l)) at[key] = l = new List<Place>(); l.Add(p); }
        foreach (var b in City.Blocks)
        {
            float x0 = b.x0, z0 = b.z0, x1 = b.x1, z1 = b.z1, r = City.CORNER_R; Round(x0 - 0.5f, z0 - 0.5f, x1 + 0.5f, z1 + 0.5f, r + 0.5f, kerb); Round(x0, z0, x1, z1, r, strip); const float g = City.GREEN_W, y1 = City.CYCLE1; Round(x0 + g, z0 + g, x1 - g, z1 - g, r - 1f, cycle); Round(x0 + y1, z0 + y1, x1 - y1, z1 - y1, 2f, walk); float q = City.WALK, a0 = x0 + q, b0 = z0 + q, a1 = x1 - q, b1 = z1 - q;
            switch (b.kind)
            {
                case City.Kind.Park:
                    Round(a0, b0, a1, b1, 4f, park); Round(a0 + 3f, b0 + 3f, a1 - 3f, b1 - 3f, 9f, lawn); float mx = (x0 + x1) * 0.5f, mz = (z0 + z1) * 0.5f; Rect(a0, mz - 1.2f, a1, mz + 1.2f, path); Rect(mx - 1.2f, b0, mx + 1.2f, b1, path); Disc(mx, mz, 6.4f, path, 20); if ((b.i + b.j) % 2 == 0) Disc(mx, mz, 4.6f, pond, 20);
                    for (int i = 0; i < 16; i++) { float x = Rf(a0 + 1f, a1 - 1f), z = Rf(b0 + 1f, b1 - 1f), s = Rf(1.8f, 3.4f); if (Mathf.Abs(x - mx) < s + 1.4f || Mathf.Abs(z - mz) < s + 1.4f) continue; Disc(x + 0.6f, z - 0.6f, s, shadow); Disc(x, z, s, i % 3 == 0 ? treeDark : tree); } break;
                case City.Kind.Parking: Round(a0, b0, a1, b1, 1.5f, tarmac); for (float x = a0 + 3f; x < a1 - 2f; x += 2.7f) { Rect(x, b0 + 2f, x + 0.25f, b0 + 7f, bay); Rect(x, b1 - 7f, x + 0.25f, b1 - 2f, bay); } break;
                case City.Kind.Plaza: Round(a0, b0, a1, b1, 2f, plaza); Disc((x0 + x1) * 0.5f, (z0 + z1) * 0.5f, 6f, C(0x5B6361), 20); Disc((x0 + x1) * 0.5f, (z0 + z1) * 0.5f, 4.4f, pond, 20); break;
                case City.Kind.Yard: Round(a0, b0, a1, b1, 1f, yard); break; case City.Kind.Camp: Round(a0, b0, a1, b1, 1f, camp); break; default: Round(a0, b0, a1, b1, 1.5f, lot); break;
            }
            at.TryGetValue((b.i, b.j), out var here); foreach (var u in b.buildings)
            {   // the shadow first, then the house, its roof a little lighter inside a parapet; tall ones are paler
                float h = u.size.y, s = Mathf.Clamp(h * 0.07f, 0.7f, 3.2f), e = 0.6f; Rect(u.min.x + s, u.min.z - s, u.max.x + s, u.max.z - s, shadow); Color32 k = C(0x74838A); if (here != null) foreach (var p in here) if (use.TryGetValue(p.kind, out var m) && u.center.x > p.lot.xMin - 1f && u.center.x < p.lot.xMax + 1f && u.center.z > p.lot.yMin - 1f && u.center.z < p.lot.yMax + 1f) { k = m; break; }
                Color32 light = Color32.Lerp(k, C(0xE6ECEA), Mathf.Clamp01(h / 160f) * 0.45f + 0.10f); Rect(u.min.x, u.min.z, u.max.x, u.max.z, Color32.Lerp(k, C(0x10171A), 0.28f)); if (u.size.x > 2.4f && u.size.z > 2.4f) Rect(u.min.x + e, u.min.z + e, u.max.x - e, u.max.z - e, light); else Rect(u.min.x, u.min.z, u.max.x, u.max.z, light);
            }
        }
        city = Done("city map");
        // what shows only near by: the middle of the roads, crossings, trees along the kerb
        for (int k = 0; k <= City.N; k++) for (int n = 0; n < City.N; n++)
            {
                float a = City.Road(k), s0 = City.Road(n) + City.ROAD * 0.5f, s1 = City.Road(n + 1) - City.ROAD * 0.5f; Rect(a - 0.18f, s0 + 9f, a + 0.18f, s1 - 9f, line); Rect(s0 + 9f, a - 0.18f, s1 - 9f, a + 0.18f, line);
                for (float d = s0 + 12f; d < s1 - 10f; d += 6f) foreach (float o in new[] { -3.5f, 3.5f }) { Rect(a + o - 0.1f, d, a + o + 0.1f, d + 2.2f, bay); Rect(d, a + o - 0.1f, d + 2.2f, a + o + 0.1f, bay); }
                foreach (float z in new[] { s0 + 5.5f, s1 - 8.5f }) for (int i = 0; i < 7; i++) { float o = a - 6.4f + i * 1.9f; Rect(o, z, o + 1f, z + 3f, zebra); Rect(z, o, z + 3f, o + 1f, zebra); }
            }
        foreach (var b in City.Blocks) for (int i = 0; i < 4; i++) { float m = City.GREEN_W * 0.5f, s = 1.25f; for (float d = 11f; d < City.BLOCK - 9f; d += 9f) { if (((b.i * 7 + b.j * 13 + i * 5 + (int)d) & 3) == 0) continue; float x = i == 0 ? b.x0 + d : i == 1 ? b.x1 - m : i == 2 ? b.x0 + d : b.x0 + m, z = i == 0 ? b.z0 + m : i == 1 ? b.z0 + d : i == 2 ? b.z1 - m : b.z0 + d; Disc(x, z, s, tree, 7); } }
        fine = Done("city map, fine");
    }

    // the lines of the trains and buses; the railway may be laid anew, buses plan their routes when play has begun
    static void Lines()
    {
        if (Metro.Length > 1f && railOf != Metro.Length) { railOf = Metro.Length; var p = new List<Vector2>(); int n = Mathf.CeilToInt(railOf / 6f); for (int i = 0; i < n; i++) { var q = Metro.Line(railOf * i / n, 0f, out _); p.Add(new Vector2(q.x, q.z)); } rail = Ribbon(p, true, Color.white, "railway"); }
    }
    static void BusLines()
    {
        if (buses.Count == Buses.Routes.Count) return; buses.Clear(); foreach (var l in Transit.Lines)
        {
            if (l.rail || l.route == null) continue; var p = new List<Vector2>(); var legs = l.route.legs; float off = 2.2f + buses.Count % 3 * 2.4f; for (int i = 0; i < legs.Count; i++) { var a = legs[i]; var b = legs[(i + 1) % legs.Count]; if (Vector3.Dot(a.dir, b.dir) > 0.9f) continue; Vector3 q = a.J + (City.KeepSide(a.dir) + City.KeepSide(b.dir)) * off; if (Vector3.Dot(a.dir, b.dir) < -0.9f) q = a.J + City.KeepSide(a.dir) * off; p.Add(new Vector2(q.x, q.z)); }
            if (p.Count > 2) buses.Add((l, Ribbon(p, true, Color.white, "bus " + l.code))); else buses.Add((l, null));
        }
    }

    // a picture of the map: its middle, metres from edge to edge. lines: with the bus routes; only: one of them stands out
    public static void Draw(RenderTexture to, Vector2 mid, Vector2 size, bool busLines = false, Transit.Line only = null)
    {
        if (!Ready || !to) return; Lines(); if (busLines || only != null) BusLines(); Drawn++; float px = size.x / to.width, hx = size.x * 0.5f, hy = size.y * 0.5f;   // px: metres to a pixel
        var vp = GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(mid.x - hx, mid.x + hx, mid.y - hy, mid.y + hy, -1f, 1f), true); ink.SetMatrix(idVP, vp); cmd.Clear(); cmd.SetRenderTarget(to); cmd.ClearRenderTarget(false, true, Color.clear);
        void Put(Mesh m, float half, Color tint) { if (!m) return; block.SetFloat(idHalf, half); block.SetColor(idTint, tint.linear); cmd.DrawMesh(m, Matrix4x4.identity, ink, 0, 0, block); }
        Put(city, 0f, Color.white); if (px < 0.62f) Put(fine, 0f, Color.white);
        if (busLines || only != null) foreach (var (l, m) in buses) { if (only != null && l != only) continue; Put(m, Mathf.Max(2.1f, px * 4.0f), Ui.Ink); } if (busLines || only != null) foreach (var (l, m) in buses) { if (only != null && l != only) continue; Put(m, Mathf.Max(1.5f, px * 2.7f), Color.Lerp(l.color, Color.white, 0.42f)); }
        if (rail) { bool dim = only != null && !only.rail; Put(rail, Mathf.Max(2.6f, px * 4.6f), Ui.Ink); Put(rail, Mathf.Max(1.9f, px * 3.1f), dim ? Color.Lerp(Metro.LineColor, Ui.Ink, 0.6f) : Color.Lerp(Metro.LineColor, Color.white, 0.30f)); if (px < 0.9f) Put(rail, 0.35f, Ui.Ink); }
        Graphics.ExecuteCommandBuffer(cmd);
    }
    public static RenderTexture Sheet(int w, int h, bool mips, string name) { var r = new RenderTexture(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 0) { sRGB = true, msaaSamples = 4, useMipMap = mips, autoGenerateMips = mips }) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave }; r.Create(); return r; }
}
