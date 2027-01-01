using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// What the city's builders work with. A block collects its shapes in a Chunk (one mesh for each material) and its solid boxes in a Work; a Site is a piece of ground seen from the street, on which a building is put up.
public static partial class City
{
    // ---------- meshes ----------
    struct Vert { public Vector3 p; public uint n; public Vector2 uv; }
    struct VertT { public Vector3 p; public uint n, t; public Vector2 uv; }
    struct VertS { public Vector3 p; public uint n; }
    static uint Pack(Vector3 v, float w = 0f) { uint S(float f) => (uint)(byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(f, -1f, 1f) * 127f); return S(v.x) | S(v.y) << 8 | S(v.z) << 16 | S(w) << 24; }
    const MeshUpdateFlags QUICK = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers;
    static readonly VertexAttributeDescriptor POS = new VertexAttributeDescriptor(VertexAttribute.Position), NOR = new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), TAN = new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), TEX = new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2);

    static void Finish(Mesh m, List<int> tris, int verts, Bounds b, bool up = true)
    {
        int n = tris.Count;
        if (verts < 65000) { m.SetIndexBufferParams(n, IndexFormat.UInt16); var i = new NativeArray<ushort>(n, Allocator.Temp, NativeArrayOptions.UninitializedMemory); for (int k = 0; k < n; k++) i[k] = (ushort)tris[k]; m.SetIndexBufferData(i, 0, 0, n, QUICK); i.Dispose(); }
        else { m.SetIndexBufferParams(n, IndexFormat.UInt32); var i = new NativeArray<int>(n, Allocator.Temp, NativeArrayOptions.UninitializedMemory); for (int k = 0; k < n; k++) i[k] = tris[k]; m.SetIndexBufferData(i, 0, 0, n, QUICK); i.Dispose(); }
        m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, n) { bounds = b, vertexCount = verts }, QUICK); m.bounds = b;
        if (up) m.UploadMeshData(true);   // the copy in ordinary memory is not needed again
    }
    // The same mesh with two more detail levels: without the faces that are less than a screen point across from 150 m on, and from 330 m on (rails, ledges, frames, the edges of slabs). In a street of flats they were half of all
    // triangles in view.
    static readonly float[] THIN = { 0.13f, 0.28f }, FINE = { 150f, 330f }; static readonly List<int> coarse = new List<int>(); internal static long coarseOf, coarseTo;
    static bool Coarser(Mesh m, GameKit.MB q, Bounds b)
    {
        int n = q.t.Count; if (n < 1500) return false; coarse.Clear(); coarse.AddRange(q.t); var from = new int[4]; from[1] = n;
        for (int L = 0; L < 2; L++)
        {
            float thin = THIN[L], small = thin * thin * 5f; for (int k = 0; k + 2 < n; k += 3)
            {
                Vector3 p = q.v[q.t[k]], u = q.v[q.t[k + 1]] - p, w = q.v[q.t[k + 2]] - p; float two = Vector3.Cross(u, w).magnitude, longest = Mathf.Sqrt(Mathf.Max(u.sqrMagnitude, Mathf.Max(w.sqrMagnitude, (u - w).sqrMagnitude)));
                if (two < thin * longest || two < small) continue; coarse.Add(q.t[k]); coarse.Add(q.t[k + 1]); coarse.Add(q.t[k + 2]);
            }
            from[L + 2] = coarse.Count; if (from[L + 2] == from[L + 1]) return false;   // nothing would be left
        }
        int c = from[3] - from[2]; coarseOf += n / 3; if (c > n * 0.8f) { coarseTo += n / 3; return false; } coarseTo += c / 3; Finish(m, coarse, q.v.Count, b, false);
        m.lodCount = 3; for (int L = 0; L < 3; L++) m.SetLod(0, L, new MeshLodRange((uint)from[L], (uint)(from[L + 1] - from[L]))); m.UploadMeshData(true); return true;
    }
    static Bounds Around(List<Vector3> v) { Vector3 lo = v[0], hi = v[0]; for (int i = 1; i < v.Count; i++) { lo = Vector3.Min(lo, v[i]); hi = Vector3.Max(hi, v[i]); } var b = new Bounds(); b.SetMinMax(lo, hi); return b; }

    // tangents: only the photographed facades have a relief that needs them
    internal static Mesh ToMesh(GameKit.MB q, string name, bool tangents, bool two = false)
    {
        int n = q.v.Count; var nor = q.Normals; var m = new Mesh { name = name };
        if (!tangents)
        {
            var a = new NativeArray<Vert>(n, Allocator.Temp, NativeArrayOptions.UninitializedMemory); for (int i = 0; i < n; i++) a[i] = new Vert { p = q.v[i], n = Pack(nor[i]), uv = q.uv[i] };
            m.SetVertexBufferParams(n, POS, NOR, TEX); m.SetVertexBufferData(a, 0, 0, n, 0, QUICK); a.Dispose();
        }
        else
        {
            var a = new NativeArray<VertT>(n, Allocator.Temp, NativeArrayOptions.UninitializedMemory); for (int i = 0; i < n; i++) a[i] = new VertT { p = q.v[i], n = Pack(nor[i]), t = Pack(Vector3.right, 1f), uv = q.uv[i] };
            for (int k = 0; k + 2 < q.t.Count; k += 3)
            {
                int i0 = q.t[k], i1 = q.t[k + 1], i2 = q.t[k + 2]; Vector3 e1 = q.v[i1] - q.v[i0], e2 = q.v[i2] - q.v[i0]; Vector2 d1 = q.uv[i1] - q.uv[i0], d2 = q.uv[i2] - q.uv[i0]; float det = d1.x * d2.y - d2.x * d1.y; if (Mathf.Abs(det) < 1e-12f) continue;
                Vector3 T = ((e1 * d2.y - e2 * d1.y) / det).normalized, B = (e2 * d1.x - e1 * d2.x) / det, nn = nor[i0]; if (T == Vector3.zero) continue; uint t = Pack(T, Vector3.Dot(Vector3.Cross(nn, T), B) < 0f ? -1f : 1f);
                var x = a[i0]; x.t = t; a[i0] = x; x = a[i1]; x.t = t; a[i1] = x; x = a[i2]; x.t = t; a[i2] = x;
            }
            m.SetVertexBufferParams(n, POS, NOR, TAN, TEX); m.SetVertexBufferData(a, 0, 0, n, 0, QUICK); a.Dispose();
        }
        var b = Around(q.v); if (!two || !Coarser(m, q, b)) Finish(m, q.t, n, b); return m;
    }

    // ---------- a block's meshes ----------
    class Chunk
    {
        public readonly Dictionary<Material, GameKit.MB> parts = new Dictionary<Material, GameKit.MB>(); readonly Dictionary<Material, GameKit.MB> little = new Dictionary<Material, GameKit.MB>();
        public GameKit.MB this[Material m] => Get(parts, m);
        public GameKit.MB Small(Material m) => Get(near ? parts : little, m);      // things too small to be seen from far away: drawn only within DETAIL metres
        public readonly FrontMesh front = new FrontMesh(); public bool near;          // walls with windows (CityFront.cs); near: this is one of the small parts near the player
        public void Clear() { foreach (var q in parts.Values) { q.v.Clear(); q.n.Clear(); q.uv.Clear(); q.t.Clear(); } front.v.Clear(); }
        static GameKit.MB Get(Dictionary<Material, GameKit.MB> d, Material m) { if (!d.TryGetValue(m, out var mb)) d[m] = mb = new GameKit.MB(); return mb; }

        // One renderer for each material, and one shape without materials that throws the shadow of everything solid (one draw for each shadow cascade).
        public void Emit(Transform parent, string name, bool shadow = true)
        {
            int verts = 0; for (int pass = 0; pass < 2; pass++)
                foreach (var kv in pass == 0 ? parts : little)
                {
                    if (kv.Value.Count == 0) continue; var m = ToMesh(kv.Value, name + " " + kv.Key.name, kv.Key.HasTexture("_BumpMap") && kv.Key.GetTexture("_BumpMap") && !kv.Key.HasFloat("_Mode"), !near && pass == 0 && kv.Key.renderQueue < 2450);
                    var r = GameKit.Render(parent, kv.Key.name, m, kv.Key, false, true).GetComponent<MeshRenderer>(); Occlusion.Block(r); if (m.lodCount > 1) { r.forceMeshLod = 0; bulk.Add(new Bulk { r = r, b = m.bounds }); } if (kv.Key.renderQueue < 2450) verts += kv.Value.Count;
                    if (pass == 1) details.Add(new Detail { r = r, at = m.bounds.center, on = true });
                }
            if (front.v.Count > 0) { var r = GameKit.Render(parent, "front", ToMesh(front.v, name + " front"), FrontMat(), false, true).GetComponent<MeshRenderer>(); Occlusion.Block(r); verts += front.v.Count; }
            if (verts == 0 || !shadow) return; var a = new NativeArray<VertS>(verts, Allocator.Temp, NativeArrayOptions.UninitializedMemory); shadowTris.Clear(); int at = 0; Vector3 lo = Vector3.one * 1e9f, hi = -lo;
            for (int pass = 0; pass < 2; pass++)
                foreach (var kv in pass == 0 ? parts : little)
                {
                    if (kv.Key.renderQueue >= 2450) continue; var q = kv.Value; for (int i = 0; i < q.v.Count; i++) { a[at + i] = new VertS { p = q.v[i], n = Pack(q.n[i]) }; lo = Vector3.Min(lo, q.v[i]); hi = Vector3.Max(hi, q.v[i]); }
                    for (int i = 0; i < q.t.Count; i++) shadowTris.Add(q.t[i] + at); at += q.v.Count;
                }
            for (int i = 0; i < front.v.Count; i++) { var p = front.v[i]; a[at + i] = new VertS { p = p.p, n = p.n }; lo = Vector3.Min(lo, p.p); hi = Vector3.Max(hi, p.p); } Quads(shadowTris, front.v.Count, at);
            var b = new Bounds(); b.SetMinMax(lo, hi); var s = new Mesh { name = name + " shadow" }; s.SetVertexBufferParams(verts, POS, NOR); s.SetVertexBufferData(a, 0, 0, verts, 0, QUICK); a.Dispose(); Finish(s, shadowTris, verts, b);
            GameKit.Render(parent, "shadow", s, GameKit.Mat(Color.white, key: "shadow2"), true, true).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
    }
    static readonly List<int> shadowTris = new List<int>();

    // Lamp posts, benches, signals and the like are not drawn beyond this distance (at 260 m a lamp post is thinner than a pixel). A twentieth of them is looked at in each frame.
    class Detail { public MeshRenderer r; public Vector3 at; public bool on; }
    static readonly List<Detail> details = new List<Detail>(); static int detailNext; const float DETAIL = 260f;
    struct Bulk { public MeshRenderer r; public Bounds b; public int level; } static readonly List<Bulk> bulk = new List<Bulk>(); static int bulkNext; public static bool AllFine;
    static void ShowDetails(Vector3 eye, float zoom)
    {
        float z = Mathf.Max(1f, zoom); for (int k = bulk.Count / 15 + 1; k > 0 && bulk.Count > 0; k--)
        {
            bulkNext = (bulkNext + 1) % bulk.Count; var q = bulk[bulkNext]; if (!q.r) continue; float d = Mathf.Sqrt(q.b.SqrDistance(eye)); int want = AllFine ? 0 : d > FINE[1] * z - (q.level == 2 ? 10f : 0f) ? 2 : d > FINE[0] * z - (q.level > 0 ? 8f : 0f) ? 1 : 0; if (want == q.level) continue; q.level = want; bulk[bulkNext] = q; q.r.forceMeshLod = (short)want;
        }
        ShowParts(eye);
        int n = details.Count; float far = DETAIL * Mathf.Max(1f, zoom); for (int k = n / 20 + 1; k > 0 && n > 0; k--)
        {
            detailNext = (detailNext + 1) % n; var d = details[detailNext]; if (!d.r) continue; float dx = d.at.x - eye.x, dz = d.at.z - eye.z, lim = d.on ? far + 15f : far; bool on = dx * dx + dz * dz < lim * lim; if (on == d.on) continue; d.on = on; d.r.enabled = on;
        }
    }

    // ---------- a block's solid boxes ----------
    enum Hard { Scenery, Concrete, Brick }
    class Work
    {
        public Block b; public Transform t; public readonly Chunk c = new Chunk(); readonly GameObject[] on = new GameObject[3];
        public readonly List<(int side, float from, float to)> gaps = new List<(int, float, float)>();   // stretches of kerb where cars drive in, in metres along the side of the block (see Edge)
        GameObject On(Hard h)
        {
            var g = on[(int)h]; if (g) return g; g = on[(int)h] = new GameObject(h == Hard.Scenery ? "solid" : "building"); g.transform.SetParent(t, false); g.isStatic = true;   // (drivers look for the name "building")
            if (h != Hard.Scenery) g.AddComponent<BulletSurface>().material = h == Hard.Brick ? Ammo556.Mat.Brick : Ammo556.Mat.Concrete; return g;
        }
        public BoxCollider Box(Vector3 lo, Vector3 hi, Hard h)
        {
            var q = On(h).AddComponent<BoxCollider>(); q.center = (lo + hi) * 0.5f; q.size = hi - lo;
            if (lo.y < KERB + 1f && hi.y > KERB + 0.55f) b.walls.Add(Rect.MinMaxRect(lo.x, lo.z, hi.x, hi.z)); return q;
        }
        // lamp posts, trunks: round, and the camera looks past them (see Player)
        public void Post(Vector3 foot, float r, float h) { var q = On(Hard.Scenery).AddComponent<CapsuleCollider>(); q.center = foot + Vector3.up * h * 0.5f; q.radius = r; q.height = h; }
    }

    // ---------- a piece of ground seen from the street ----------
    // x runs to the right along the street, z away from it, y up from the pavement; 0,0,0 is the middle of the street edge. Faces: 0 the street side, 1 the right, 2 the back, 3 the left.
    partial class Site
    {
        public readonly Work o; public readonly Chunk c; public readonly Block b; public readonly Matrix4x4 m; public readonly float w, d; public readonly Vector3 inw, right; public readonly Rect rect; public readonly int side;
        public Site(Work work, Rect r, int s)
        {
            o = work; c = o.c; b = o.b; rect = r; side = s & 3; inw = Inward(side); right = new Vector3(inw.z, 0f, -inw.x); w = side % 2 == 0 ? r.width : r.height; d = side % 2 == 0 ? r.height : r.width;
            Vector3 foot = side == 0 ? new Vector3(r.center.x, KERB, r.yMin) : side == 1 ? new Vector3(r.xMax, KERB, r.center.y) : side == 2 ? new Vector3(r.center.x, KERB, r.yMax) : new Vector3(r.xMin, KERB, r.center.y);
            m = Matrix4x4.identity; m.SetColumn(0, right); m.SetColumn(2, inw); m.SetColumn(3, new Vector4(foot.x, foot.y, foot.z, 1f));
        }
        public Vector3 P(float x, float y, float z) => m.MultiplyPoint3x4(new Vector3(x, y, z));
        public Vector3 Dir(Vector3 v) => m.MultiplyVector(v);
        public Rect Area(float x0, float z0, float x1, float z1) { Vector3 p = P(x0, 0f, z0), q = P(x1, 0f, z1); return Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.z, q.z), Mathf.Max(p.x, q.x), Mathf.Max(p.z, q.z)); }
        // a part of this ground; turn: which of its faces is its own street side
        public Site Part(float x0, float z0, float x1, float z1, int turn = 0) => new Site(o, Area(x0, z0, x1, z1), side + turn);
        public Site Turn(int turn) => new Site(o, rect, side + turn);
        // cars drive in from the street between x0 and x1: no tree or lamp post there, and the kerb is lowered (STREETS: the crossing itself is laid by City.Pavement, StreetGround.cs)
        public void Drive(float x0, float x1)
        {
            float mid = side == 0 ? rect.center.x - b.x0 : side == 1 ? rect.center.y - b.z0 : side == 2 ? b.x1 - rect.center.x : b.z1 - rect.center.y; o.gaps.Add((side, mid + x0, mid + x1));
        }
        // is this face at the edge of the block (a street, not a neighbour)?
        public bool Open(int face) { int s = (side + face) & 3; return s == 0 ? rect.yMin < b.z0 + WALK + 0.2f : s == 1 ? rect.xMax > b.x1 - WALK - 0.2f : s == 2 ? rect.yMax > b.z1 - WALK - 0.2f : rect.xMin < b.x0 + WALK + 0.2f; }

        // ----- shapes -----
        GameKit.MB Q(bool small) => small ? c.Small(paintM) : c[paintM];
        static void Tint(GameKit.MB q, int from, Color k, float gloss) { var u = Ink(k, gloss); for (int i = from; i < q.uv.Count; i++) q.uv[i] = u; }
        public void Box(Color k, float x0, float y0, float z0, float x1, float y1, float z1, float gloss = 0f, bool under = false, bool small = false)
        { var q = Q(small); int n = q.uv.Count; q.Box(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), 1f, 1f, true, under, 0f, m); Tint(q, n, k, gloss); }
        // a band around a building: only its four outer sides, so that nothing of it is seen from the rooms within
        public void Ring(Color k, float x0, float y0, float z0, float x1, float y1, float z1, float gloss = 0f) { Pane(k, 0, x0, y0, x1, y1, z0, gloss); Pane(k, 1, z0, y0, z1, y1, x1, gloss); Pane(k, 2, x0, y0, x1, y1, z1, gloss); Pane(k, 3, z0, y0, z1, y1, x0, gloss); }
        // a box standing at x, z with the size sx, sy, sz, turned by 'yaw'
        public void Turned(Color k, float x, float y, float z, float sx, float sy, float sz, float yaw, float gloss = 0f, bool small = true, float roll = 0f)
        { var q = Q(small); int n = q.uv.Count; q.Box(new Vector3(-sx * 0.5f, 0f, -sz * 0.5f), new Vector3(sx * 0.5f, sy, sz * 0.5f), 1f, 1f, true, false, 0f, m * Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, roll), Vector3.one)); Tint(q, n, k, gloss); }
        public void Cyl(Color k, float x0, float y0, float z0, float x1, float y1, float z1, float r0, float r1, int seg = 10, float gloss = 0f, bool caps = true, bool small = false)
        { var q = Q(small); int n = q.uv.Count; q.Cylinder(P(x0, y0, z0), P(x1, y1, z1), r0, r1, seg, caps); Tint(q, n, k, gloss); }
        public void Ball(Color k, float x, float y, float z, float rx, float ry, float rz, int seg = 12, float gloss = 0f, bool small = false)
        { var q = Q(small); int n = q.uv.Count; bool turned = side % 2 == 1; q.Sphere(P(x, y, z), turned ? new Vector3(rz, ry, rx) : new Vector3(rx, ry, rz), seg); Tint(q, n, k, gloss); }
        // any four corners, clockwise as seen from outside
        public void Quad(Color k, Vector3 a, Vector3 b1, Vector3 c1, Vector3 d1, float gloss = 0f, bool small = false)
        { var u = Ink(k, gloss); Vector3 A = P(a.x, a.y, a.z), B = P(b1.x, b1.y, b1.z), C = P(c1.x, c1.y, c1.z), D = P(d1.x, d1.y, d1.z), n = Vector3.Cross(B - A, C - A); if (n.sqrMagnitude < 1e-8f) n = Vector3.Cross(C - A, D - A); Q(small).Quad(A, B, C, D, n.normalized, u, u, u, u); }
        // the two lower corners of an upright rectangle on a face, left and right as one stands before it; u: x on the faces 0 and 2, z on 1 and 3
        void Foot(int face, float u0, float u1, float at, out Vector3 l, out Vector3 r, out Vector3 n)
        {
            switch (face)
            {
                case 0: l = new Vector3(u0, 0f, at); r = new Vector3(u1, 0f, at); n = Vector3.back; break;
                case 1: l = new Vector3(at, 0f, u0); r = new Vector3(at, 0f, u1); n = Vector3.right; break;
                case 2: l = new Vector3(u1, 0f, at); r = new Vector3(u0, 0f, at); n = Vector3.forward; break;
                default: l = new Vector3(at, 0f, u1); r = new Vector3(at, 0f, u0); n = Vector3.left; break;
            }
            l = P(l.x, l.y, l.z); r = P(r.x, r.y, r.z); n = Dir(n);
        }
        public void Upright(GameKit.MB q, int face, float u0, float y0, float u1, float y1, float at, Vector2 t0, Vector2 t1)
        { Foot(face, u0, u1, at, out var l, out var r, out var n); Vector3 a = Vector3.up * y0, b1 = Vector3.up * y1; q.Quad(l + a, l + b1, r + b1, r + a, n, t0, new Vector2(t0.x, t1.y), t1, new Vector2(t1.x, t0.y)); }
        // a flat coloured rectangle on a face: painted windows, doors, stripes
        public void Pane(Color k, int face, float u0, float y0, float u1, float y1, float at, float gloss = 0f, bool small = false) { var u = Ink(k, gloss); Upright(Q(small), face, u0, y0, u1, y1, at, u, u); }
        public void Flat(Color k, float x0, float z0, float x1, float z1, float y, float gloss = 0f, bool small = false) { if (y > 0.019f && y < 0.04f) y += 0.008f; var q = Q(small); int n = q.uv.Count; foreach (var r in Open(Area(x0, z0, x1, z1), y)) q.Flat(r.xMin, r.yMin, r.xMax, r.yMax, KERB + y); Tint(q, n, k, gloss); }
        // ground painted or laid on the pavement leaves the steps to a basement free (dig before you pave: see Dealer)
        static List<Rect> Open(Rect r, float y) { var one = new List<Rect>(1); if (y < 0.1f) foreach (var h in holes) if (h.Overlaps(r)) return Around(r, holes); one.Add(r); return one; }
        // layers from below: painted yards (0.012-0.018), asphalt, grass, asphalt laid on grass (give 0.025), then paths and lines (0.02-0.04 in Flat, which come out a little higher)
        public void Ground(Material g, float x0, float z0, float x1, float z1, float y = 0f) { if (y == 0f) y = g == asphaltM ? 0.019f : 0.022f; foreach (var r in Open(Area(x0, z0, x1, z1), y)) c[g].Flat(r.xMin, r.yMin, r.xMax, r.yMax, KERB + y, 3f); }
        // photographed curtain wall or brickwork on all four sides
        public void Facade(Material f, float x0, float y0, float z0, float x1, float y1, float z1, float off = 0f) => c[f].Box(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), GameKit.BAY * 8f, GameKit.FLOOR * 8f, false, false, off, m);

        // rows of windows in a wall that is already there: each its own frame, panes and a room behind (Front.shader), and near by a sill
        public void Windows(int face, float u0, float u1, float at, float y, int floors, float step, int n, float ww = 1.7f, float wh = 1.35f, Glaze g = Glaze.Home, Color? frame = null, Color? rim = null, int panes = 0, bool sills = true)
        {
            if (n < 1 || floors < 1) return; const float M = 0.06f; float pitch = (u1 - u0) / n; Color k = frame ?? new Color(0.72f, 0.73f, 0.72f), w1 = rim ?? new Color(0.80f, 0.79f, 0.76f); if (panes == 0) panes = Mathf.Max(1, Mathf.RoundToInt(ww / 0.8f)); var op = Op.At(g, M, ww, M, wh, panes);
            for (int f = 0; f < floors; f++) for (int i = 0; i < n; i++) { float mid = u0 + pitch * (i + 0.5f); Front(face, mid - ww * 0.5f - M, y + f * step - M, mid + ww * 0.5f + M, y + f * step + wh + M, at, 1, 1, op, w1, k); }
            if (sills) Sills(face, u0, y, u1, y + floors * step, at, n, floors, Op.Mid(g, pitch, ww, 0f, wh), w1);
        }
        // shop windows one can look into, about 4 m each; the door is near the right end of each (see Shop.shader). Returns the middle of the last unit's door.
        public float Shopfront(int face, float u0, float u1, float at, int first, float h = 3f, int units = 0)
        {
            var sm = CityArt.Shop(); int n = units > 0 ? units : Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / 4f)); float p = (u1 - u0) / n; bool flip = face == 2 || face == 3;
            if (sm == null) { Pane(GLASS, face, u0, 0f, u1, h, at, 0.9f); return u1 - p * 0.19f; }
            for (int i = 0; i < n; i++) { float id = CityArt.OpenShop(first + i) * 4f; Upright(c[sm], face, u0 + p * i, 0f, u0 + p * (i + 1), h, at, new Vector2(id, 0f), new Vector2(id + 4f, h)); }
            return flip ? u0 + p * 0.1875f : u1 - p * 0.1875f;
        }
        // writes on a face: u, y the middle of the board, cap the height of a capital; lit: a lightbox
        public Vector2 Write(string s, int row, int face, float u, float y, float at, float cap, float max, bool lit = true, float board = 0f)
        { Foot(face, u, u, at, out var l, out _, out var n); return CityArt.Write(c[CityArt.Letters(lit)], s, row, l + Vector3.up * y, Vector3.Cross(Vector3.up, -n), n, cap, max, board); }
        // a lightbox without letters
        public void Lit(int row, int face, float u0, float y0, float u1, float y1, float at) { var t = CityArt.Plain(row); Upright(c[CityArt.Letters(true)], face, u0, y0, u1, y1, at, t, t); }
        // a pitched roof over a rectangle, its ridge along x (or along z), with gable walls
        public void Pitched(Color tiles, Color wall, float x0, float z0, float x1, float z1, float y, float h, float over = 0.6f, bool alongZ = false, float gloss = 0.1f)
        {
            Vector3 V(float a, float yy, float b1) => alongZ ? new Vector3(b1, yy, a) : new Vector3(a, yy, b1); float a0 = alongZ ? z0 : x0, a1 = alongZ ? z1 : x1, b0 = alongZ ? x0 : z0, b2 = alongZ ? x1 : z1, mid = (b0 + b2) * 0.5f, drop = h * over / Mathf.Max(0.1f, (b2 - b0) * 0.5f);
            void Q4(Color k, Vector3 p, Vector3 q, Vector3 r, Vector3 s, Vector3 outw, float g) { if (Vector3.Dot(Vector3.Cross(q - p, r - p), outw) < 0f) { var t = q; q = s; s = t; } Quad(k, p, q, r, s, g); }
            for (int e = 0; e < 2; e++)
            {
                float edge = e == 0 ? b0 - over : b2 + over; Vector3 outw = V(0f, 1f, e == 0 ? -1f : 1f);
                Q4(tiles, V(a0 - over, y - drop + 0.12f, edge), V(a0 - over, y + h + 0.12f, mid), V(a1 + over, y + h + 0.12f, mid), V(a1 + over, y - drop + 0.12f, edge), outw, gloss);
                Q4(Dim(wall, 0.8f), V(a0 - over, y - drop, edge), V(a0 - over, y + h, mid), V(a1 + over, y + h, mid), V(a1 + over, y - drop, edge), -outw, 0f);
                Q4(wall, V(a0 - over, y - drop, edge), V(a0 - over, y - drop + 0.12f, edge), V(a1 + over, y - drop + 0.12f, edge), V(a1 + over, y - drop, edge), V(0f, 0f, e == 0 ? -1f : 1f), 0f);
                float at = e == 0 ? a0 : a1, sg = e == 0 ? -1f : 1f; Vector3 g0 = V(at, y, b0), g1 = V(at, y + h, mid), g2 = V(at, y, b2); if (Vector3.Dot(Vector3.Cross(g1 - g0, g2 - g0), V(sg, 0f, 0f)) < 0f) { var t = g0; g0 = g2; g2 = t; }
                Quad(wall, g0, g1, g2, g2);
                float lip = at + sg * over; for (int s = 0; s < 2; s++) { float b3 = s == 0 ? b0 - over : b2 + over; Q4(wall, V(lip, y - drop, b3), V(lip, y - drop + 0.12f, b3), V(lip, y + h + 0.12f, mid), V(lip, y + h, mid), V(sg, 0f, 0f), 0f); }
            }
        }
        // a flat roof: membrane, parapet, plant rooms and tanks
        public void Roof(float x0, float z0, float x1, float z1, float y, Color rim, int plant = 0, float ph = 1.1f)
        {
            const float t = 0.25f; Flat(ROOF, x0, z0, x1, z1, y); Box(rim, x0, y, z0, x1, y + ph, z0 + t); Box(rim, x0, y, z1 - t, x1, y + ph, z1); Box(rim, x0, y, z0 + t, x0 + t, y + ph, z1 - t); Box(rim, x1 - t, y, z0 + t, x1, y + ph, z1 - t);
            for (int i = 0; i < plant; i++)
            {
                float sx = GameKit.Rf(2f, 5f), sz = GameKit.Rf(2f, 4f), h = GameKit.Rf(1.5f, 3.2f); if (x1 - x0 < sx + 3f || z1 - z0 < sz + 3f) return; float ux = GameKit.Rf(x0 + 1.2f, x1 - sx - 1.2f), uz = GameKit.Rf(z0 + 1.2f, z1 - sz - 1.2f);
                Box(i % 2 == 0 ? CONCRETE : STEEL, ux, y, uz, ux + sx, y + h, uz + sz, i % 2 == 0 ? 0f : 0.45f);
            }
        }
        // a light on the underside of a roof (its lower face at y), lit with the street lamps
        public void Glow(float x0, float z0, float x1, float z1, float y) => c[LampMat].Box(new Vector3(x0, y, z0), new Vector3(x1, y + 0.05f, z1), 1f, 1f, false, true, 0f, m);
        // glass sliding doors in a metal frame, the middle at u
        public void Door(int face, float u, float at, float width = 2.4f, float h = 2.5f, Color? frame = null)
        {
            Color k = frame ?? STEEL; float s = face == 0 || face == 3 ? -1f : 1f, a = at + s * 0.05f; Pane(k, face, u - width * 0.5f - 0.12f, 0f, u + width * 0.5f + 0.12f, h + 0.14f, a, 0.5f); a += s * 0.012f; float half = width * 0.5f;
            Pane(GLASS, face, u - half, 0.08f, u - 0.03f, h, a, 0.93f); Pane(GLASS, face, u + 0.03f, 0.08f, u + half, h, a, 0.93f); a += s * 0.012f; Pane(k, face, u - 0.16f, 0.85f, u - 0.11f, 1.35f, a, 0.6f, true); Pane(k, face, u + 0.11f, 0.85f, u + 0.16f, 1.35f, a, 0.6f, true);
        }
        // a plain painted door with a frame
        public void Leaf(Color k, int face, float u, float at, float width = 0.95f, float h = 2.1f, float gloss = 0.3f, bool small = false)
        { float s = face == 0 || face == 3 ? -1f : 1f; Pane(Dim(k, 0.55f), face, u - width * 0.5f - 0.07f, 0f, u + width * 0.5f + 0.07f, h + 0.07f, at + s * 0.02f, gloss, small); Pane(k, face, u - width * 0.5f, 0f, u + width * 0.5f, h, at + s * 0.032f, gloss, small); }

        // ----- solid things -----
        public BoxCollider Solid(float x0, float y0, float z0, float x1, float y1, float z1, Hard h = Hard.Scenery) { Vector3 p = P(x0, y0, z0), q = P(x1, y1, z1); return o.Box(Vector3.Min(p, q), Vector3.Max(p, q), h); }
        // something round: a tank, a fountain, a drum
        public void Round(float x, float z, float r, float y0, float y1, Hard h = Hard.Scenery)
        {
            if (!drum)
            {
                drum = new Mesh { name = "drum" }; var v = new List<Vector3>(); var t = new List<int>(); const int n = 16; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; v.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))); v.Add(new Vector3(Mathf.Cos(a), 1f, Mathf.Sin(a))); }
                for (int i = 0; i < n; i++) { int a = i * 2, b1 = (i + 1) % n * 2; t.Add(a); t.Add(a + 1); t.Add(b1 + 1); t.Add(a); t.Add(b1 + 1); t.Add(b1); if (i > 1) { t.Add(1); t.Add(i * 2 + 1); t.Add(i * 2 - 1); t.Add(0); t.Add(i * 2 - 2); t.Add(i * 2); } } drum.SetVertices(v); drum.SetTriangles(t, 0);
            }
            var g = new GameObject(h == Hard.Scenery ? "solid" : "building"); g.transform.SetParent(o.t, false); g.isStatic = true; g.transform.position = P(x, y0, z); g.transform.localScale = new Vector3(r, y1 - y0, r); if (h != Hard.Scenery) g.AddComponent<BulletSurface>().material = Ammo556.Mat.MildSteel;
            var q = g.AddComponent<MeshCollider>(); q.convex = true; q.sharedMesh = drum; if (y0 < 1f && y1 > 0.55f) b.walls.Add(Area(x - r, z - r, x + r, z + r));
        }
        // drawn and solid in one
        public BoxCollider Block(Color k, float x0, float y0, float z0, float x1, float y1, float z1, Hard h = Hard.Scenery, float gloss = 0f, bool small = false) { Box(k, x0, y0, z0, x1, y1, z1, gloss, y0 > 0.5f, small); return Solid(x0, y0, z0, x1, y1, z1, h); }
        // buildings for the map, and what hides the things behind it (sealed: no way to look through under it)
        public void Mass(float x0, float z0, float x1, float z1, float top, bool sealed_, float hides = 1f)
        {
            var r = Area(x0, z0, x1, z1); float h = KERB + top; b.buildings.Add(new Bounds(new Vector3(r.center.x, h * 0.5f, r.center.y), new Vector3(r.width, h, r.height)));
            if (sealed_ && r.width > 2f && r.height > 2f && top > 4f) Occlusion.Solids.Add(new Bounds(new Vector3(r.center.x, h * 0.5f * hides, r.center.y), new Vector3(r.width - 0.3f, h * hides - 0.1f, r.height - 0.3f)));
        }
        // registers a building one can use: door at x, z (the spot in front of it), its rooms within x0..x1, z0..z1
        public Place Add(PlaceKind k, string name, float x, float z, float x0, float z0, float x1, float z1, int floors, Collider solid, float floorH = GameKit.FLOOR, float groundH = 0f, bool secret = false)
        { var p = Places.Add(k, name, b, P(x, 0f, z), -inw, Area(x0, z0, x1, z1), floors, solid, secret); p.floorH = floorH; p.groundH = groundH > 0f ? groundH : floorH; return p; }

        // ----- things that stand about -----
        public void Post(float x, float z, float r, float h) => o.Post(P(x, 0f, z), r, h);
        public void Tree(float x, float z, float scale = 1.2f) => City.Tree(o, P(x, 0f, z), scale);
        public void Seat(float x, float z, float yaw) => Bench(o, P(x, 0f, z), yaw + side * -90f);
        public void Shrubs(float x, float z, float scale = 1f) => City.Place(o.t, "Plants", P(x, 0f, z), GameKit.Rf(0f, 360f), scale, 0.02f);
        // a roof on posts over a footpath
        public void Walkway(float x0, float z0, float x1, float z1, Color roof, float h = 2.6f)
        {
            Box(roof, x0, h, z0, x1, h + 0.14f, z1, 0.1f, true); bool alongX = x1 - x0 > z1 - z0; float len = alongX ? x1 - x0 : z1 - z0; int n = Mathf.Max(1, Mathf.RoundToInt(len / 3.6f)); float mid = alongX ? (z0 + z1) * 0.5f : (x0 + x1) * 0.5f;
            for (int i = 0; i <= n; i++) { float a = (alongX ? x0 : z0) + 0.25f + (len - 0.5f) * i / n, off = (alongX ? z1 - z0 : x1 - x0) * 0.5f - 0.15f, x = alongX ? a : mid + off, z = alongX ? mid + off : a; Cyl(STEEL, x, 0f, z, x, h, z, 0.06f, 0.06f, 6, 0.4f, false, true); Post(x, z, 0.08f, h); }
        }
        // a fence of upright bars from one point to another along x or z, solid exactly where it is drawn
        public void Fence(Color k, float x0, float z0, float x1, float z1, float h, float post = 2.4f, bool mesh = false)
        {
            bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float a0 = alongX ? Mathf.Min(x0, x1) : Mathf.Min(z0, z1), a1 = alongX ? Mathf.Max(x0, x1) : Mathf.Max(z0, z1), at = alongX ? z0 : x0, len = a1 - a0; if (len < 0.2f) return;
            void Bar(float a, float b1, float y0, float y1, float t) { if (alongX) Box(k, a, y0, at - t, b1, y1, at + t, 0.4f, false, true); else Box(k, at - t, y0, a, at + t, y1, b1, 0.4f, false, true); }
            Bar(a0, a1, h - 0.06f, h, 0.03f); Bar(a0, a1, 0.12f, 0.17f, 0.025f); int n = Mathf.Max(1, Mathf.RoundToInt(len / post)); for (int i = 0; i <= n; i++) { float a = a0 + len * i / n; Bar(a - 0.035f, a + 0.035f, 0f, h + 0.05f, 0.035f); }
            int bars = Mathf.RoundToInt(len / (mesh ? 0.6f : 0.34f)); for (int i = 1; i < bars; i++) { float a = a0 + len * i / bars; Bar(a - 0.012f, a + 0.012f, 0.15f, h - 0.03f, 0.012f); } if (mesh) for (float y = 0.6f; y < h - 0.3f; y += 0.5f) Bar(a0, a1, y, y + 0.02f, 0.01f);
            if (alongX) Solid(a0, 0f, at - 0.05f, a1, h, at + 0.05f); else Solid(at - 0.05f, 0f, a0, at + 0.05f, h, a1);
        }
        public void Hedge(float x0, float z0, float x1, float z1, float h = 1.1f) => Block(HEDGE, x0, 0f, z0, x1, h, z1);
        // a road-marking line on a yard
        public void Line(float x0, float z0, float x1, float z1, Color? k = null) => Flat(k ?? PAINT, Mathf.Min(x0, x1) - 0.05f, Mathf.Min(z0, z1) - 0.05f, Mathf.Max(x0, x1) + 0.05f, Mathf.Max(z0, z1) + 0.05f, 0.025f, 0f, true);
        // a parking bay, its car looking along +z (or -z)
        public void Bay(float x, float z, bool back, float chance = 0.7f)
        { if (GameKit.Rf(0f, 1f) > chance) return; ParkingSpots.Add(P(x, 0.05f, z)); ParkingHeadings.Add(Mathf.Atan2(back ? -inw.x : inw.x, back ? -inw.z : inw.z) * Mathf.Rad2Deg); }
    }

    // ---------- colours (as the eye sees them) ----------
    static readonly Color CONCRETE = Of(new Color(0.57f, 0.565f, 0.54f), Stuff.Raw), PALE = new Color(0.74f, 0.73f, 0.70f), KERBSTONE = new Color(0.47f, 0.465f, 0.45f), ROOF = new Color(0.34f, 0.335f, 0.33f), SOIL = new Color(0.38f, 0.29f, 0.21f), STEEL = new Color(0.55f, 0.57f, 0.59f), POLE = new Color(0.33f, 0.345f, 0.355f),
        DARK = new Color(0.075f, 0.078f, 0.085f), GLASS = new Color(0.09f, 0.13f, 0.155f), PAINT = new Color(0.86f, 0.86f, 0.83f), HEDGE = Of(new Color(0.17f, 0.29f, 0.10f), Stuff.Leaves), WHITE = new Color(0.89f, 0.89f, 0.87f), CREAM = new Color(0.89f, 0.85f, 0.74f), RED = new Color(0.70f, 0.11f, 0.09f), BLUE = new Color(0.10f, 0.23f, 0.52f),
        JADE = new Color(0.10f, 0.40f, 0.26f), GOLD = new Color(0.80f, 0.60f, 0.18f), WOOD = Of(new Color(0.45f, 0.30f, 0.18f), Stuff.Boards), TERRACOTTA = Of(new Color(0.60f, 0.27f, 0.17f), Stuff.RoofTiles), OLIVE = new Color(0.27f, 0.30f, 0.18f), WATER = new Color(0.10f, 0.36f, 0.44f), YELLOW = new Color(0.90f, 0.66f, 0.10f);
    static Material paintM; static Mesh drum;
    // the photographed wall whose windows are used one by one: its texture repeats every 18 x 19.2 m
    static readonly Vector2 PANE_UV = new Vector2(GameKit.BAY * 8f / 18f, GameKit.FLOOR * 8f / 19.2f);
    static Material WindowPane() => FacadeMat(GameKit.Facade.Brick, 0);
}
