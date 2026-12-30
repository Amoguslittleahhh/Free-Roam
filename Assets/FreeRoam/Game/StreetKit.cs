using System.Collections.Generic;
using UnityEngine;

// The builder of street furniture: turned, bent, bevelled and folded parts, each with its colour, collected into one mesh with a part for each material. Every thing is made once (StreetThings) and drawn wherever it stands by PropInstancer.
public class Forge
{
    public readonly Dictionary<Material, GameKit.MB> parts = new Dictionary<Material, GameKit.MB>(); GameKit.MB q; Vector2 code; public Matrix4x4 m = Matrix4x4.identity; public readonly int L;   // L: level of detail, 0 near .. 2 far
    readonly Material paint; public Forge(Material painted, int level) { paint = painted; L = level; q = Get(paint); }
    GameKit.MB Get(Material k) { if (!parts.TryGetValue(k, out var b)) parts[k] = b = new GameKit.MB(); return b; }
    public Forge Of(Color c, float gloss = 0.1f) { q = Get(paint); code = CityArt.Code(c, gloss); return this; }
    public Forge Of(Material k) { q = Get(k); code = Vector2.zero; return this; }
    public Forge At(Vector3 p, Quaternion r) { m = Matrix4x4.TRS(p, r, Vector3.one); return this; }
    public Forge At(float x = 0f, float y = 0f, float z = 0f, float yaw = 0f) => At(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f));
    public int Seg(int n) => L == 0 ? n : L == 1 ? Mathf.Max(5, n * 2 / 3) : Mathf.Max(4, n / 3);
    int V(Vector3 p, Vector3 n, Vector2? uv = null) { q.v.Add(m.MultiplyPoint3x4(p)); q.n.Add(m.MultiplyVector(n).normalized); q.uv.Add(uv ?? code); return q.v.Count - 1; }
    void T(int a, int b, int c) { q.t.Add(a); q.t.Add(b); q.t.Add(c); }
    // four corners, clockwise as seen from outside
    public Forge Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Vector3 n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(c - a, d - a); n.Normalize(); int i = V(a, n); V(b, n); V(c, n); V(d, n); T(i, i + 1, i + 2); T(i, i + 2, i + 3); return this; }
    public Forge Both(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Face(a, b, c, d).Face(d, c, b, a);
    // an upright picture: middle, size, looking along 'face'; uv0 lower left, uv1 upper right as the reader sees it
    public Forge Pic(Vector3 mid, float w, float h, Vector3 face, Vector2 uv0, Vector2 uv1) { Vector3 r = Vector3.Cross(Vector3.up, -face).normalized * w * 0.5f, u = Vector3.up * h * 0.5f; int i = V(mid - r - u, face, uv0); V(mid - r + u, face, new Vector2(uv0.x, uv1.y)); V(mid + r + u, face, uv1); V(mid + r - u, face, new Vector2(uv1.x, uv0.y)); T(i, i + 1, i + 2); T(i, i + 2, i + 3); return this; }
    public Forge Box(float x0, float y0, float z0, float x1, float y1, float z1, float bevel = 0f)
    {
        float b = L > 0 ? 0f : Mathf.Min(bevel, Mathf.Min(x1 - x0, Mathf.Min(y1 - y0, z1 - z0)) * 0.45f); Vector3 P(int x, int y, int z, int ax) => new Vector3((x > 0 ? x1 : x0) - (ax == 0 ? 0f : b) * x, (y > 0 ? y1 : y0) - (ax == 1 ? 0f : b) * y, (z > 0 ? z1 : z0) - (ax == 2 ? 0f : b) * z);
        for (int s = -1; s <= 1; s += 2)
        {   // six faces, drawn in by the bevel
            Quad(P(s, -1, -1, 0), P(s, 1, -1, 0), P(s, 1, 1, 0), P(s, -1, 1, 0), Vector3.right * s); Quad(P(-1, s, -1, 1), P(-1, s, 1, 1), P(1, s, 1, 1), P(1, s, -1, 1), Vector3.up * s); Quad(P(-1, -1, s, 2), P(-1, 1, s, 2), P(1, 1, s, 2), P(1, -1, s, 2), Vector3.back * -s);
        }
        if (b <= 0f) return this;
        for (int a = -1; a <= 1; a += 2) for (int c = -1; c <= 1; c += 2)
            {   // twelve edges and eight corners
                Edge(P(a, c, -1, 0), P(a, c, 1, 0), P(a, c, 1, 1), P(a, c, -1, 1), new Vector3(a, 0, 0), new Vector3(0, c, 0)); Edge(P(a, -1, c, 0), P(a, 1, c, 0), P(a, 1, c, 2), P(a, -1, c, 2), new Vector3(a, 0, 0), new Vector3(0, 0, c)); Edge(P(-1, a, c, 1), P(1, a, c, 1), P(1, a, c, 2), P(-1, a, c, 2), new Vector3(0, a, 0), new Vector3(0, 0, c));
                for (int e = -1; e <= 1; e += 2) { Vector3 p = P(a, c, e, 0), r = P(a, c, e, 1), t = P(a, c, e, 2), n = new Vector3(a, c, e); int i = V(p, Vector3.right * a); V(r, Vector3.up * c); V(t, Vector3.forward * e); if (Vector3.Dot(Vector3.Cross(r - p, t - p), n) > 0f) T(i, i + 1, i + 2); else T(i, i + 2, i + 1); }
            }
        return this;
    }
    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n) { int i = V(a, n); V(b, n); V(c, n); V(d, n); if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) > 0f) { T(i, i + 1, i + 2); T(i, i + 2, i + 3); } else { T(i, i + 2, i + 1); T(i, i + 3, i + 2); } }
    void Edge(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n0, Vector3 n1) { int i = V(a, n0); V(b, n0); V(c, n1); V(d, n1); if (Vector3.Dot(Vector3.Cross(b - a, c - a), n0 + n1) > 0f) { T(i, i + 1, i + 2); T(i, i + 2, i + 3); } else { T(i, i + 2, i + 1); T(i, i + 3, i + 2); } }
    // turned on a lathe round the y axis: (radius, height) from below upwards; corners sharper than 35 degrees stay sharp. seg: sides (few: a polygon with flat faces)
    public Forge Lathe(float x, float z, int seg, bool flat, params Vector2[] p)
    {
        seg = flat ? seg : Seg(seg); for (int j = 0; j < p.Length - 1; j++)
        {
            Vector2 d = p[j + 1] - p[j]; if (d.sqrMagnitude < 1e-10f) continue; Vector2 n = new Vector2(d.y, -d.x).normalized, n0 = n, n1 = n; Vector2 Nor(int k) { Vector2 e = p[k + 1] - p[k]; return new Vector2(e.y, -e.x).normalized; }
            if (j > 0 && Vector2.Dot(Nor(j - 1), n) > 0.82f) n0 = (Nor(j - 1) + n).normalized; if (j < p.Length - 2 && Vector2.Dot(Nor(j + 1), n) > 0.82f) n1 = (Nor(j + 1) + n).normalized; int at = q.v.Count;
            for (int i = 0; i <= seg; i++) { float a = i * Mathf.PI * 2f / seg; for (int f = 0; f < (flat ? 2 : 1); f++) { float b = flat ? (i + f - 0.5f) * Mathf.PI * 2f / seg : a; Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), on = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)); V(new Vector3(x, 0f, z) + o * p[j].x + Vector3.up * p[j].y, on * n0.x + Vector3.up * n0.y); V(new Vector3(x, 0f, z) + o * p[j + 1].x + Vector3.up * p[j + 1].y, on * n1.x + Vector3.up * n1.y); } }
            int w = flat ? 4 : 2; for (int i = 0; i < seg; i++) { int k = at + i * w + (flat ? 2 : 0), e = at + (i + 1) * w; T(k, k + 1, e + 1); T(k, e + 1, e); }
        }
        return this;
    }
    public Forge Rod(Vector3 a, Vector3 b, float r0, float r1 = -1f, int seg = 8, bool caps = true) { if (r1 < 0f) r1 = r0; return Pipe(r0, seg, caps, r1, a, b); }
    // a bent pipe through points; r1: the radius at its end
    public Forge Pipe(float r0, int seg, bool caps, float r1, params Vector3[] p)
    {
        seg = Seg(seg); int n = p.Length; Vector3 x = Vector3.zero; int at = q.v.Count; float full = 0f, run = 0f; for (int j = 1; j < n; j++) full += (p[j] - p[j - 1]).magnitude; for (int j = 0; j < n; j++)
        {
            Vector3 d = (j == 0 ? p[1] - p[0] : j == n - 1 ? p[j] - p[j - 1] : (p[j + 1] - p[j]).normalized + (p[j] - p[j - 1]).normalized).normalized; if (j == 0) x = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized; x = (x - d * Vector3.Dot(x, d)).normalized; Vector3 z = Vector3.Cross(d, x); if (j > 0) run += (p[j] - p[j - 1]).magnitude; float r = Mathf.Lerp(r0, r1, run / Mathf.Max(full, 1e-4f));
            for (int i = 0; i <= seg; i++) { float a = i * Mathf.PI * 2f / seg; Vector3 o = x * Mathf.Cos(a) + z * Mathf.Sin(a); V(p[j] + o * r, o); }
        }
        for (int j = 0; j < n - 1; j++) for (int i = 0; i < seg; i++) { int k = at + j * (seg + 1) + i, e = k + seg + 1; T(k, k + 1, e); T(k + 1, e + 1, e); }
        if (caps && L < 2) for (int e = 0; e < 2; e++) { int j = e == 0 ? 0 : n - 1; Vector3 nn = e == 0 ? (p[0] - p[1]).normalized : (p[n - 1] - p[n - 2]).normalized; int c = V(p[j], nn); int b = at + j * (seg + 1); for (int i = 0; i < seg; i++) { Vector3 u = q.v[b + i], w = q.v[b + i + 1]; int k = q.v.Count; q.v.Add(u); q.v.Add(w); Vector3 g = m.MultiplyVector(nn).normalized; q.n.Add(g); q.n.Add(g); q.uv.Add(code); q.uv.Add(code); if (e == 0) T(c, k + 1, k); else T(c, k, k + 1); } }
        return this;
    }
    // an arc in the plane of a and b round c: helper for bent pipes
    public static Vector3[] Arc(Vector3 c, Vector3 a, Vector3 b, float from, float to, int n) { var p = new Vector3[n + 1]; for (int i = 0; i <= n; i++) { float t = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad; p[i] = c + a * Mathf.Cos(t) + b * Mathf.Sin(t); } return p; }
    // a plate: an outline in (x, y), clockwise as seen from the front (-z), from z0 to z1
    public Forge Plate(float z0, float z1, params Vector2[] p)
    {
        int n = p.Length; Vector2 mid = Vector2.zero; foreach (var a in p) mid += a / n; for (int s = 0; s < 2; s++) { float z = s == 0 ? z0 : z1; Vector3 nn = s == 0 ? Vector3.back : Vector3.forward; int c = V(new Vector3(mid.x, mid.y, z), nn); foreach (var a in p) V(new Vector3(a.x, a.y, z), nn); for (int i = 0; i < n; i++) if (s == 0) T(c, c + 1 + i, c + 1 + (i + 1) % n); else T(c, c + 1 + (i + 1) % n, c + 1 + i); }
        for (int i = 0; i < n; i++) { Vector2 a = p[i], b = p[(i + 1) % n], d = b - a; Quad(new Vector3(a.x, a.y, z0), new Vector3(b.x, b.y, z0), new Vector3(b.x, b.y, z1), new Vector3(a.x, a.y, z1), new Vector3(-d.y, d.x, 0f)); } return this;
    }
    public static Vector2[] Circle(float x, float y, float r, int n) { var p = new Vector2[n]; for (int i = 0; i < n; i++) { float a = -i * Mathf.PI * 2f / n; p[i] = new Vector2(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r); } return p; }
    // a sheet bent across: height given over x, from z0 to z1, 't' thick
    public Forge Sheet(float z0, float z1, float t, params Vector2[] p)
    {
        for (int s = 0; s < 2; s++) { int at = q.v.Count; float dy = s == 0 ? 0f : -t; for (int i = 0; i < p.Length; i++) { Vector2 d = p[Mathf.Min(i + 1, p.Length - 1)] - p[Mathf.Max(i - 1, 0)]; Vector3 nn = new Vector3(-d.y, d.x, 0f).normalized * (s == 0 ? 1f : -1f); V(new Vector3(p[i].x, p[i].y + dy, z0), nn); V(new Vector3(p[i].x, p[i].y + dy, z1), nn); } for (int i = 0; i < p.Length - 1; i++) { int k = at + i * 2; if (s == 0) { T(k, k + 1, k + 3); T(k, k + 3, k + 2); } else { T(k, k + 3, k + 1); T(k, k + 2, k + 3); } } }
        for (int i = 0; i < p.Length - 1; i++) { Vector3 a = p[i], b = p[i + 1], dn = Vector3.down * t; Quad(a + Vector3.forward * z0 + dn, a + Vector3.forward * z0, b + Vector3.forward * z0, b + Vector3.forward * z0 + dn, Vector3.back); Quad(a + Vector3.forward * z1 + dn, a + Vector3.forward * z1, b + Vector3.forward * z1, b + Vector3.forward * z1 + dn, Vector3.forward); }
        foreach (int i in new[] { 0, p.Length - 1 }) { Vector3 a = p[i]; Quad(a + Vector3.forward * z0, a + Vector3.forward * z1, a + Vector3.forward * z1 + Vector3.down * t, a + Vector3.forward * z0 + Vector3.down * t, i == 0 ? Vector3.left : Vector3.right); } return this;
    }
    // one mesh with a part for each material; like: the materials of the near level, in their order (a level that has nothing of one gets an empty part)
    public Mesh Mesh(string name, ref Material[] mats)
    {
        if (mats == null) { var l = new List<Material>(); foreach (var kv in parts) if (kv.Value.Count > 0) l.Add(kv.Key); mats = l.ToArray(); }
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var ts = new List<int[]>(); foreach (var k in mats) { if (!parts.TryGetValue(k, out var b)) { ts.Add(new int[0]); continue; } int at = v.Count; v.AddRange(b.v); n.AddRange(b.Normals); uv.AddRange(b.uv); var t = b.t.ToArray(); for (int i = 0; i < t.Length; i++) t[i] += at; ts.Add(t); }
        var o = new Mesh { name = name }; if (v.Count > 65000) o.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; o.SetVertices(v); o.SetNormals(n); o.SetUVs(0, uv); o.subMeshCount = ts.Count; for (int i = 0; i < ts.Count; i++) o.SetTriangles(ts[i], i, false); o.RecalculateBounds(); return o;
    }
}
