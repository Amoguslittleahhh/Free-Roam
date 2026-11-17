using System.Collections.Generic;
using UnityEngine;

// The gun's outer surface as triangles in the gun's own space, with a spatial hash so a fingertip can ask "how far am I from the metal, and am I inside it?" cheaply.
// The CAD parts are not guaranteed to have consistent winding, so each triangle's outward side is taken as the side facing away from its part's centre.
public class GunSurface
{
    struct Tri { public Vector3 a, b, c, n; public int part, ia, ib, ic; }
    readonly List<Vector3> vN = new List<Vector3>();                   // angle-weighted vertex normals (welded per part)
    readonly Dictionary<long, Vector3> eN = new Dictionary<long, Vector3>();   // edge normals: the sum of the two faces' normals
    static long EKey(int a, int b) { return a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; }
    readonly List<Tri> tris = new List<Tri>();
    readonly Dictionary<long, List<int>> grid = new Dictionary<long, List<int>>();
    readonly Transform space; int[] stamp; int epoch; int nParts; float[] pBest, pSign; int[] pStamp; int[] touched;
    const float Cell = 0.010f;   // 10 mm cells, gun units
    Vector3 bMin, bMax;

    // An open shell (the magazine body has no bottom: the baseplate is a separate box that does not cover all of the opening) has no inside or outside near its opening: skin just below it read 12-20 mm "inside".
    // Each open edge loop is closed with a fan of triangles to its centre, so the part is a solid.
    static void CapOpen(ref Vector3[] v, ref int[] t)
    {
        var id = new Dictionary<Vector3Int, int>(); var map = new int[v.Length];
        for (int i = 0; i < v.Length; i++) { var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 20000f), Mathf.RoundToInt(v[i].y * 20000f), Mathf.RoundToInt(v[i].z * 20000f)); if (!id.TryGetValue(k, out int q)) { q = id.Count; id[k] = q; } map[i] = q; }
        var cnt = new Dictionary<long, int>(); var dir = new Dictionary<long, Vector2Int>();
        for (int i = 0; i + 2 < t.Length; i += 3) for (int e = 0; e < 3; e++) { int a = t[i + e], b = t[i + (e + 1) % 3]; int p = map[a], q = map[b]; if (p == q) continue; long k = p < q ? (long)p * 1000000 + q : (long)q * 1000000 + p; cnt[k] = cnt.TryGetValue(k, out int c) ? c + 1 : 1; dir[k] = new Vector2Int(a, b); }
        var open = new List<Vector2Int>(); foreach (var kv in cnt) if (kv.Value == 1) open.Add(dir[kv.Key]);
        if (open.Count < 3) return;
        var comp = new Dictionary<int, int>(); System.Func<int, int> find = null; find = x => { if (!comp.TryGetValue(x, out int r)) { comp[x] = x; return x; } if (r == x) return x; int rr = find(r); comp[x] = rr; return rr; };
        foreach (var e in open) { int a = find(map[e.x]), b = find(map[e.y]); if (a != b) comp[a] = b; }
        var loops = new Dictionary<int, List<Vector2Int>>(); foreach (var e in open) { int r = find(map[e.x]); if (!loops.TryGetValue(r, out var l)) loops[r] = l = new List<Vector2Int>(); l.Add(e); }
        var nv = new List<Vector3>(v); var nt = new List<int>(t);
        foreach (var l in loops.Values) { if (l.Count < 3) continue; Vector3 c = Vector3.zero; foreach (var e in l) c += v[e.x] + v[e.y]; c /= 2f * l.Count; int ci = nv.Count; nv.Add(c); foreach (var e in l) { nt.Add(e.y); nt.Add(e.x); nt.Add(ci); } }
        v = nv.ToArray(); t = nt.ToArray();
    }
    public GunSurface(Transform gunSpace, IEnumerable<MeshFilter> filters, bool capOpen = false)
    {
        space = gunSpace; bMin = new Vector3(1e9f, 1e9f, 1e9f); bMax = -bMin;
        foreach (var mf in filters)
        {
            var m = mf.sharedMesh; if (m == null || !mf.gameObject.name.StartsWith("part")) continue;   // the gun's own parts (named "part"), not the scope glass, ice pack or other helpers
            var v = m.vertices; var t = m.triangles; if (v.Length == 0) continue;
            var wv = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) wv[i] = space.InverseTransformPoint(mf.transform.TransformPoint(v[i]));
            if (capOpen) CapOpen(ref wv, ref t);
            AddPart(wv, t);
        }
        Finish();
    }

    // any closed mesh given in world space (a hand, for the hand-against-hand test), as one part
    public GunSurface(Transform gunSpace, Vector3[] worldVerts, int[] tris)
    {
        space = gunSpace; bMin = new Vector3(1e9f, 1e9f, 1e9f); bMax = -bMin;
        var wv = new Vector3[worldVerts.Length]; for (int i = 0; i < wv.Length; i++) wv[i] = space.InverseTransformPoint(worldVerts[i]);
        AddPart(wv, tris); Finish();
    }
    Vector3[] pMin, pMax;
    void Finish() { pMin = new Vector3[nParts]; pMax = new Vector3[nParts]; for (int i = 0; i < nParts; i++) { pMin[i] = Vector3.one * float.MaxValue; pMax[i] = Vector3.one * float.MinValue; } foreach (var t in tris) { pMin[t.part] = Vector3.Min(pMin[t.part], Vector3.Min(t.a, Vector3.Min(t.b, t.c))); pMax[t.part] = Vector3.Max(pMax[t.part], Vector3.Max(t.a, Vector3.Max(t.b, t.c))); } stamp = new int[tris.Count]; pBest = new float[nParts]; pSign = new float[nParts]; pStamp = new int[nParts]; touched = new int[nParts]; }

    void AddPart(Vector3[] wv, int[] t)
    {
        {
            int partId = nParts; Vector3 cen = Vector3.zero;
            for (int i = 0; i < wv.Length; i++) cen += wv[i];
            cen /= wv.Length;
            // the winding of a CAD part is consistent, so "outside" is the side its winding says once the whole mesh is oriented by its signed volume (positive = faces point outward);
            // "away from the part's centre" is wrong for hollow shapes such as the grip and the trigger-guard loop
            float vol = 0f;
            for (int i = 0; i + 2 < t.Length; i += 3) vol += Vector3.Dot(wv[t[i]] - cen, Vector3.Cross(wv[t[i + 1]] - cen, wv[t[i + 2]] - cen));
            float flip = vol < 0f ? -1f : 1f; nParts++;
            // weld the part's vertices (10 micrometres) so edges and corners are shared between faces, then build the pseudo-normals that make the inside/outside sign reliable at edges and corners
            var weld = new Dictionary<long, int>(); var wid = new int[wv.Length];
            for (int i = 0; i < wv.Length; i++)
            {
                long k = ((long)Mathf.RoundToInt(wv[i].x * 1e5f) * 73856093L) ^ ((long)Mathf.RoundToInt(wv[i].y * 1e5f) * 19349663L) ^ ((long)Mathf.RoundToInt(wv[i].z * 1e5f) * 83492791L);
                if (!weld.TryGetValue(k, out int id)) { id = vN.Count; vN.Add(Vector3.zero); weld[k] = id; }
                wid[i] = id;
            }
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = wv[t[i]], b = wv[t[i + 1]], c = wv[t[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a); float l = n.magnitude; if (l < 1e-12f) continue; n = n / l * flip;
                int ia = wid[t[i]], ib = wid[t[i + 1]], ic = wid[t[i + 2]];
                vN[ia] += n * Vector3.Angle(b - a, c - a); vN[ib] += n * Vector3.Angle(a - b, c - b); vN[ic] += n * Vector3.Angle(a - c, b - c);
                foreach (long ek in new[] { EKey(ia, ib), EKey(ib, ic), EKey(ic, ia) }) { eN.TryGetValue(ek, out Vector3 e0); eN[ek] = e0 + n; }
                Add(new Tri { a = a, b = b, c = c, n = n, part = partId, ia = ia, ib = ib, ic = ic });
            }
        }
    }

    public int TriCount { get { return tris.Count; } }
    public Vector3 BoundsMin { get { return bMin; } }
    public Vector3 BoundsMax { get { return bMax; } }
    // debug: the surface as an OBJ in the gun's own space (metres, x right), one object per CAD part, so a grip can be studied offline
    public void DumpObj(string path)
    {
        var sb = new System.Text.StringBuilder(); int vb = 1, part = -1;
        for (int i = 0; i < tris.Count; i++)
        {
            var t = tris[i]; if (t.part != part) { part = t.part; sb.Append("o part").Append(part).Append('\n'); }
            foreach (var v in new[] { t.a, t.b, t.c }) sb.Append("v ").Append(v.x.ToString("F5")).Append(' ').Append(v.y.ToString("F5")).Append(' ').Append(v.z.ToString("F5")).Append('\n');
            sb.Append("f ").Append(vb).Append(' ').Append(vb + 1).Append(' ').Append(vb + 2).Append('\n'); vb += 3;
        }
        System.IO.File.WriteAllText(path, sb.ToString());
    }
    static long Key(int x, int y, int z) { return ((long)(x + 4096) << 40) | ((long)(y + 4096) << 20) | (long)(z + 4096); }
    void Add(Tri t)
    {
        int id = tris.Count; tris.Add(t);
        Vector3 lo = Vector3.Min(t.a, Vector3.Min(t.b, t.c)), hi = Vector3.Max(t.a, Vector3.Max(t.b, t.c));
        bMin = Vector3.Min(bMin, lo); bMax = Vector3.Max(bMax, hi);
        int x0 = Mathf.FloorToInt(lo.x / Cell), x1 = Mathf.FloorToInt(hi.x / Cell), y0 = Mathf.FloorToInt(lo.y / Cell), y1 = Mathf.FloorToInt(hi.y / Cell), z0 = Mathf.FloorToInt(lo.z / Cell), z1 = Mathf.FloorToInt(hi.z / Cell);
        if ((long)(x1 - x0 + 1) * (y1 - y0 + 1) * (z1 - z0 + 1) > 3000) return;   // a huge sheet: skipped (the grip never touches those)
        for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++)
        {
            long k = Key(x, y, z); if (!grid.TryGetValue(k, out var l)) { l = new List<int>(4); grid[k] = l; }
            l.Add(id);
        }
    }

    Matrix4x4 w2l; float invScale = 1f;
    // Cache the world-to-gun matrix once per skin update, so NearC (called for every hand vertex) does a plain matrix multiply instead of a Transform call
    public void CacheMatrix() { w2l = space.worldToLocalMatrix; invScale = 1f / Mathf.Max(1e-4f, space.lossyScale.x); }
    public bool NearC(Vector3 world, float margin)
    {
        Vector3 p = w2l.MultiplyPoint3x4(world); float m = margin * invScale;
        return p.x > bMin.x - m && p.x < bMax.x + m && p.y > bMin.y - m && p.y < bMax.y + m && p.z > bMin.z - m && p.z < bMax.z + m;
    }

    // distance from the point (world) to the surface's bounding box, 0 inside it: a smooth guide for searches when the point is too far for the triangle lookup to find anything
    public float BoxDist(Vector3 world)
    {
        Vector3 p = space.InverseTransformPoint(world);
        float dx = Mathf.Max(0f, Mathf.Max(bMin.x - p.x, p.x - bMax.x)), dy = Mathf.Max(0f, Mathf.Max(bMin.y - p.y, p.y - bMax.y)), dz = Mathf.Max(0f, Mathf.Max(bMin.z - p.z, p.z - bMax.z));
        return Mathf.Sqrt(dx * dx + dy * dy + dz * dz) * space.lossyScale.x;
    }

    // True while the point (world) is within reach of the gun's bounds; hands far away skip the solver.
    public bool Near(Vector3 world, float margin)
    {
        Vector3 p = space.InverseTransformPoint(world); float m = margin / Mathf.Max(1e-4f, space.lossyScale.x);
        return p.x > bMin.x - m && p.x < bMax.x + m && p.y > bMin.y - m && p.y < bMax.y + m && p.z > bMin.z - m && p.z < bMax.z + m;
    }

    // Signed distance in world metres (positive outside the metal). False when nothing lies within about 2 cells.
    public bool Signed(Vector3 world, out float dist) { return Signed(world, out dist, out _, 2); }
    public bool SignedNear(Vector3 world, out float dist) { return Signed(world, out dist, out _, 1); }
    public bool SignedNear(Vector3 world, out float dist, out Vector3 normal) { return Signed(world, out dist, out normal, 1); }

    // Same, plus the outward direction of the nearest surface (world space)
    // The sign is decided PER PART and the parts are united: a point inside any one part is inside the gun. (With one global nearest triangle the sign flips at the interface between two
    // touching CAD parts, where each part's face has the opposite outward direction.) The distance is the smallest signed distance over the parts.
    public bool Signed(Vector3 world, out float dist, out Vector3 normal, int reach = 2)
    {
        Vector3 p = space.InverseTransformPoint(world); bool any = false; epoch++; int nt = 0; Vector3 nl = Vector3.up;
        int cx = Mathf.FloorToInt(p.x / Cell), cy = Mathf.FloorToInt(p.y / Cell), cz = Mathf.FloorToInt(p.z / Cell);
        for (int x = cx - reach; x <= cx + reach; x++) for (int y = cy - reach; y <= cy + reach; y++) for (int z = cz - reach; z <= cz + reach; z++)
        {
            if (!grid.TryGetValue(Key(x, y, z), out var l)) continue;
            for (int i = 0; i < l.Count; i++)
            {
                int id = l[i]; if (stamp[id] == epoch) continue; stamp[id] = epoch;
                var t = tris[id]; Vector3 c = Closest(p, t.a, t.b, t.c, out int feat); float d = (p - c).sqrMagnitude; int pt = t.part;
                if (pStamp[pt] != epoch) { pStamp[pt] = epoch; pBest[pt] = float.MaxValue; touched[nt++] = pt; }
                if (d < pBest[pt] * 0.99999f) { Vector3 pn = PseudoNormal(t, feat); pBest[pt] = d; pSign[pt] = Vector3.Dot(p - c, pn) >= 0f ? 1f : -1f; nlPart(pt, t.n); }
                else if (d <= pBest[pt] * 1.00001f && pSign[pt] < 0f && Vector3.Dot(p - c, PseudoNormal(t, feat)) >= 0f) pSign[pt] = 1f;   // a tie between two surfaces facing opposite ways (the middle of a gap): the point is outside, never reported inside because of float noise
            }
        }
        float bestSigned = float.MaxValue;
        for (int k = 0; k < nt; k++)
        {
            int pt = touched[k]; float sg = pSign[pt]; if (sg < 0f) { Vector3 mn = pMin[pt], mx = pMax[pt]; if (p.x < mn.x || p.y < mn.y || p.z < mn.z || p.x > mx.x || p.y > mx.y || p.z > mx.z) sg = 1f; } float sd = sg * Mathf.Sqrt(pBest[pt]);
            if (sd < bestSigned) { bestSigned = sd; nl = pN[pt]; any = true; }
        }
        dist = any ? bestSigned * space.lossyScale.x : 1f; normal = space.TransformDirection(nl).normalized; return any;
    }
    Vector3[] pN; void nlPart(int pt, Vector3 n) { if (pN == null) pN = new Vector3[nParts]; pN[pt] = n; }

    Vector3 PseudoNormal(Tri t, int feat)
    {
        Vector3 r;
        switch (feat)
        {
            case 1: r = eN[EKey(t.ia, t.ib)]; break;
            case 2: r = eN[EKey(t.ia, t.ic)]; break;
            case 3: r = eN[EKey(t.ib, t.ic)]; break;
            case 4: r = vN[t.ia]; break;
            case 5: r = vN[t.ib]; break;
            case 6: r = vN[t.ic]; break;
            default: return t.n;
        }
        return r.sqrMagnitude > 1e-12f ? r : t.n;
    }

    // closest point on a triangle; feat: 0 face, 1 edge ab, 2 edge ac, 3 edge bc, 4 vertex a, 5 vertex b, 6 vertex c
    static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c, out int feat)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); feat = 4;
        if (d1 <= 0 && d2 <= 0) return a;
        Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); feat = 5;
        if (d3 >= 0 && d4 <= d3) return b;
        float vc = d1 * d4 - d3 * d2; feat = 1; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
        Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); feat = 6;
        if (d6 >= 0 && d5 <= d6) return c;
        float vb = d5 * d2 - d1 * d6; feat = 2; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
        float va = d3 * d6 - d5 * d4; feat = 3; if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
        feat = 0; float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den);
    }
}
