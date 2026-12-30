using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

// What buildings are made of: walls with windows (one rectangle for a whole wall, see Front.shader), materials that travel with a colour (Paint.shader), and the small parts that exist only while the player is near them:
// window sills, air conditioners, pipes, gates, pot plants. These are worked out on another processor core and handed to the graphics card, one building part per frame, so that walking past a block of flats costs next to nothing.
public static partial class City
{
    // ---------- what a colour is made of ----------
    public enum Stuff { Paint, Plaster, Ribs, RoofTiles, Bricks, Tiles, Boards, Terrazzo, Raw, Leaves, Slats, Cloth }
    const float STUFF = 100000f;
    // a colour with its material. Do this last: a colour that is multiplied afterwards is plain paint again (use Dim)
    public static Color Of(Color k, Stuff s, int size = 0) { k.a = STUFF + (int)s * 256 + Mathf.Clamp(size, 0, 255); return k; }
    static Color Dim(Color k, float f) => new Color(k.r * f, k.g * f, k.b * f, k.a);
    static Vector2 Ink(Color k, float gloss)
    {
        var u = CityArt.Code(new Color(k.r, k.g, k.b, 1f), gloss); if (k.a < STUFF || k.a >= STUFF + 4096f) return u;
        int c = Mathf.RoundToInt(k.a - STUFF); u.x += (c >> 8) * 65536f; u.y += (c & 255) * 65536f; return u;
    }

    // ---------- walls with windows ----------
    public enum Glaze { Home, Louvre, Office, Curtain, Hotel, Balcony, School, Hole, Door, Lobby, Workshop }
    public enum Skin { Plaster, Brick, Panel, Stone, Mosaic, Metal }
    public enum Glass { Clear, Blue, Green, Bronze, Silver, Grey }
    // the opening in one cell of a wall, in metres from the cell's lower left corner; panes: how many side by side
    public struct Op
    {
        public Glaze g; public float x0, x1, y0, y1; public int panes; public Glass tint;
        public static Op Mid(Glaze g, float cell, float w, float y0, float h, int panes = 2, Glass tint = Glass.Clear) => new Op { g = g, x0 = (cell - w) * 0.5f, x1 = (cell + w) * 0.5f, y0 = y0, y1 = y0 + h, panes = panes, tint = tint };
        public static Op At(Glaze g, float x, float w, float y0, float h, int panes = 2, Glass tint = Glass.Clear) => new Op { g = g, x0 = x, x1 = x + w, y0 = y0, y1 = y0 + h, panes = panes, tint = tint };
        public static readonly Op None = new Op { g = Glaze.Hole, x0 = -2f, x1 = -1f, y0 = -2f, y1 = -1f, panes = 1 };
    }
    struct FrontVert { public Vector3 p; public uint n; public Color32 wall; public Vector2 uv; public Vector4 cell; public ushort x0, x1, y0, y1; public Color32 frame; }
    class FrontMesh { public readonly List<FrontVert> v = new List<FrontVert>(); }
    static readonly VertexAttributeDescriptor[] FRONT = { new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float16, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.UNorm8, 4) };
    static Material frontM, wireM; static readonly int idDoor = Shader.PropertyToID("_FRDoor");
    static Material FrontMat() { if (frontM) return frontM; frontM = new Material(Shader.Find("FreeRoam/Front")) { name = "front", enableInstancing = true }; CityArt.Bind(frontM); return frontM; }
    static Material WireMat() { if (wireM) return wireM; wireM = new Material(Shader.Find("FreeRoam/Fence")) { name = "wire", enableInstancing = true }; CityArt.Bind(wireM); return wireM; }
    // the painted front door with its lower left corner here (as one stands before it) is left out while a real one swings there; null: none is
    public static void OpenDoor(Vector3? corner) => Shader.SetGlobalVector(idDoor, corner.HasValue ? new Vector4(corner.Value.x, corner.Value.y, corner.Value.z, 0.35f) : Vector4.zero);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetFronts() { frontM = wireM = null; bits.Clear(); bitNext = 0; run++; job = null; made = null; lock (free) free.Clear(); lock (desk) desk.parts.Clear(); shown = 0; PartsRange = 1f; OpenDoor(null); }

    static Mesh ToMesh(List<FrontVert> v, string name)
    {
        int n = v.Count; var m = new Mesh { name = name }; m.SetVertexBufferParams(n, FRONT); m.SetVertexBufferData(v, 0, 0, n, 0, QUICK); Vector3 lo = v[0].p, hi = lo; foreach (var q in v) { lo = Vector3.Min(lo, q.p); hi = Vector3.Max(hi, q.p); }
        var b = new Bounds(); b.SetMinMax(lo, hi); var t = new List<int>(n / 4 * 6); Quads(t, n, 0); Finish(m, t, n, b); return m;
    }
    static void Quads(List<int> t, int verts, int from) { for (int k = 0; k + 3 < verts; k += 4) { int a = from + k; t.Add(a); t.Add(a + 1); t.Add(a + 2); t.Add(a); t.Add(a + 2); t.Add(a + 3); } }

    // ---------- the small parts near the player ----------
    class Bit { public Bounds b; public Action<Site> draw; public Site s; public float range; public int state; public GameObject go; public List<Mesh> meshes; }   // state: 0 not there, 1 being made, 2 there
    static readonly List<Bit> bits = new List<Bit>(); static int bitNext, run, shown; static Task<Baked> job; static Bit made; static readonly Stack<Buffers> free = new Stack<Buffers>();
    class Buffers { public Vert[] v = new Vert[8192]; public int[] t = new int[16384]; public int nv, nt; public FrontVert[] f; public Material m; public Bounds b; }
    class Baked { public readonly List<Buffers> l = new List<Buffers>(); public Exception error; public int run; }
    static readonly Chunk desk = new Chunk { near = true }; public static float PartsRange = 1f;   // 0: none are drawn (to measure what they cost)

    static Baked Make(Bit q, int r)
    {
        var o = new Baked { run = r }; try
        {
            lock (desk)
            {
                desk.Clear(); q.draw(q.s.On(desk));
                foreach (var kv in desk.parts)
                {
                    var mb = kv.Value; int n = mb.v.Count; if (n == 0) continue; Buffers f; lock (free) f = free.Count > 0 ? free.Pop() : new Buffers(); if (f.v.Length < n) f.v = new Vert[Mathf.NextPowerOfTwo(n)]; if (f.t.Length < mb.t.Count) f.t = new int[Mathf.NextPowerOfTwo(mb.t.Count)];
                    var nor = mb.Normals; Vector3 lo = mb.v[0], hi = lo; for (int i = 0; i < n; i++) { Vector3 p = mb.v[i]; f.v[i] = new Vert { p = p, n = Pack(nor[i]), uv = mb.uv[i] }; lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } mb.t.CopyTo(f.t); f.nv = n; f.nt = mb.t.Count; f.f = null; f.m = kv.Key; f.b.SetMinMax(lo, hi); o.l.Add(f);
                }
                if (desk.front.v.Count > 0) { var v = desk.front.v; var f = new Buffers { f = v.ToArray(), nv = v.Count, m = frontM }; Vector3 lo = v[0].p, hi = lo; foreach (var p in v) { lo = Vector3.Min(lo, p.p); hi = Vector3.Max(hi, p.p); } f.b.SetMinMax(lo, hi); var t = new List<int>(); Quads(t, v.Count, 0); f.t = t.ToArray(); f.nt = t.Count; o.l.Add(f); }
            }
        }
        catch (Exception e) { o.error = e; } return o;
    }
    static void Show(Bit q, Baked k)
    {
        q.state = 2; if (k.error != null) { Debug.LogException(k.error); return; }
        q.go = new GameObject("near"); q.go.transform.SetParent(q.s.o.t, false); q.meshes = new List<Mesh>(); foreach (var f in k.l)
        {
            var m = new Mesh { name = "near" }; if (f.f != null) { m.SetVertexBufferParams(f.nv, FRONT); m.SetVertexBufferData(f.f, 0, 0, f.nv, 0, QUICK); } else { m.SetVertexBufferParams(f.nv, POS, NOR, TEX); m.SetVertexBufferData(f.v, 0, 0, f.nv, 0, QUICK); }
            m.SetIndexBufferParams(f.nt, IndexFormat.UInt32); m.SetIndexBufferData(f.t, 0, 0, f.nt, QUICK); m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, f.nt) { bounds = f.b, vertexCount = f.nv }, QUICK); m.bounds = f.b; m.UploadMeshData(true);
            q.meshes.Add(m); GameKit.Render(q.go.transform, "near", m, f.m, false, false); if (f.f == null) lock (free) free.Push(f);
        }
        shown++;
    }
    static void Drop(Bit q) { q.state = 0; if (q.go) { shown--; UnityEngine.Object.Destroy(q.go); } if (q.meshes != null) foreach (var m in q.meshes) if (m) UnityEngine.Object.Destroy(m); q.go = null; q.meshes = null; }
    // called in every frame with the eye's place: a thirtieth of the parts is looked at, one is being made, one is put up
    static void ShowParts(Vector3 eye)
    {
        if (job != null && job.IsCompleted && Budget.Free) { var k = job.Result; job = null; if (k.run == run && made != null) { Budget.Use(); Show(made, k); } made = null; }
        int n = bits.Count; for (int i = n / 30 + 1; i > 0 && n > 0; i--)
        {
            bitNext = (bitNext + 1) % n; var q = bits[bitNext]; float d = q.b.SqrDistance(eye), r = q.range * PartsRange; if (q.state == 2) { r += 14f; if (d > r * r) Drop(q); continue; }
            if (q.state != 0 || job != null || d > r * r || r <= 0f) continue; FrontMat(); WireMat(); CityArt.Letters(true); CityArt.Letters(false); q.state = 1; made = q; int at = run; job = Task.Run(() => Make(q, at));
        }
    }
    public static string PartsNote => bits.Count + " parts, " + shown + " drawn" + (job != null ? ", one being made" : "");

    // ---------- the builder's hand tools ----------
    partial class Site
    {
        // the same ground, drawn into another mesh (for the small parts; nothing solid, no props and no random numbers of the game there)
        public Site On(Chunk other) => new Site(this, other); Site(Site s, Chunk other) { o = s.o; c = other; b = s.b; rect = s.rect; side = s.side; inw = s.inw; right = s.right; w = s.w; d = s.d; m = s.m; }
        // small parts within this box of the site, drawn while the player is near
        public void Near(float x0, float y0, float z0, float x1, float y1, float z1, Action<Site> draw, float range = 55f) { var q = new Bit { draw = draw, s = this, range = range }; Vector3 p = P(x0, y0, z0), r = P(x1, y1, z1); q.b.SetMinMax(Vector3.Min(p, r), Vector3.Max(p, r)); bits.Add(q); }
        public System.Random Dice(int k) => new System.Random(Mathf.RoundToInt(m.m03 * 13f) * 31 + Mathf.RoundToInt(m.m23 * 7f) * 17 + k * 101 + side);

        // A wall on a face, nx cells wide and ny high, each with this opening. wall, frame: colours; u0, u1, at as for Pane
        public void Front(int face, float u0, float y0, float u1, float y1, float at, int nx, int ny, Op op, Color wall, Color frame, Skin skin = Skin.Plaster)
        {
            if (nx < 1 || ny < 1 || u1 - u0 < 0.01f) return; Foot(face, u0, u1, at, out var l, out var r, out var n); float W = u1 - u0, H = y1 - y0; Vector3 lo = Vector3.up * y0, hi = Vector3.up * y1; int seed = Mathf.Abs(Mathf.RoundToInt(l.x * 13f + l.z * 7f + y0 * 5f) + face * 131) % 997;
            Color32 cw = new Color(wall.r, wall.g, wall.b, (int)op.tint / 8f), cf = new Color(frame.r, frame.g, frame.b, op.panes / 15f); uint nn = Pack(n); var cell = new Vector4(W / nx, H / ny, (int)op.g + 16 * (int)skin, seed);
            var q = new FrontVert { n = nn, wall = cw, frame = cf, cell = cell, x0 = Mathf.FloatToHalf(op.x0), x1 = Mathf.FloatToHalf(op.x1), y0 = Mathf.FloatToHalf(op.y0), y1 = Mathf.FloatToHalf(op.y1) }; var v = c.front.v;
            q.p = l + lo; q.uv = new Vector2(0f, 0f); v.Add(q); q.p = l + hi; q.uv = new Vector2(0f, H); v.Add(q); q.p = r + hi; q.uv = new Vector2(W, H); v.Add(q); q.p = r + lo; q.uv = new Vector2(W, 0f); v.Add(q);
        }
        // the sides of a box (faces: 1 street, 2 right, 4 back, 8 left)
        public void Fronts(float x0, float y0, float z0, float x1, float y1, float z1, float bay, float storey, Func<float, Op> op, Color wall, Color frame, Skin skin = Skin.Plaster, int faces = 15)
        { for (int e = 0; e < 4; e++) { if ((faces >> e & 1) == 0) continue; float a = e % 2 == 0 ? x0 : z0, b1 = e % 2 == 0 ? x1 : z1; int n = Mathf.Max(1, Mathf.RoundToInt((b1 - a) / bay)); Front(e, a, y0, b1, y1, e == 0 ? z0 : e == 1 ? x1 : e == 2 ? z1 : x0, n, Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / storey)), op((b1 - a) / n), wall, frame, skin); } }
        // a bare wall
        public void Bare(int face, float u0, float y0, float u1, float y1, float at, Color wall, Skin skin = Skin.Plaster, float cell = 3f, float storey = 3.2f) => Front(face, u0, y0, u1, y1, at, Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / cell)), Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / storey)), Op.None, wall, wall, skin);

        static float Out(int face) => face == 0 || face == 3 ? -1f : 1f;
        // a box standing out of a face: from u0 to u1 along it, y0 to y1 up, from 'from' to 'to' metres before the wall at 'at'
        public void Proud(Color k, int face, float u0, float y0, float u1, float y1, float at, float from, float to, float gloss = 0f, bool under = true, bool small = false)
        { float s = Out(face), a = at + s * from, e = at + s * to; if (a > e) (a, e) = (e, a); if (face % 2 == 0) Box(k, u0, y0, a, u1, y1, e, gloss, under, small); else Box(k, a, y0, u0, e, y1, u1, gloss, under, small); }
        // a point 'off' metres before a face
        public Vector3 On(int face, float u, float y, float at, float off) { float a = at + Out(face) * off; return face % 2 == 0 ? new Vector3(u, y, a) : new Vector3(a, y, u); }
        public void Rod(Color k, Vector3 a, Vector3 z, float r, int seg = 6, float gloss = 0.4f, bool small = false) => Cyl(k, a.x, a.y, a.z, z.x, z.y, z.z, r, r, seg, gloss, false, small);
        // a moulding along a face: its section as steps, lowest first (height above y, how far it stands out)
        public void Moulding(Color k, int face, float u0, float u1, float y, float at, params (float h, float stand)[] steps)
        {
            for (int i = 0; i + 1 < steps.Length; i++) { var (h0, s0) = steps[i]; var (h1, s1) = steps[i + 1]; Vector3 a = On(face, u0 - s0, y + h0, at, s0), b1 = On(face, u0 - s1, y + h1, at, s1), c1 = On(face, u1 + s1, y + h1, at, s1), d1 = On(face, u1 + s0, y + h0, at, s0); if (face < 2) Quad(k, a, b1, c1, d1); else Quad(k, d1, c1, b1, a); }
        }
        // an upright rain pipe with its brackets and shoe
        public void Pipe(Color k, int face, float u, float y0, float y1, float at, float r = 0.055f)
        { Vector3 a = On(face, u, y0 + 0.12f, at, r + 0.03f), z = On(face, u, y1, at, r + 0.03f); Rod(k, a, z, r, 8, 0.25f); Rod(k, a, On(face, u, y0 + 0.02f, at, r + 0.16f), r, 8, 0.25f); for (float y = y0 + 1f; y < y1; y += 1.6f) Proud(Dim(STEEL, 0.8f), face, u - r - 0.03f, y, u + r + 0.03f, y + 0.035f, at, 0f, r * 2f + 0.04f, 0.4f); }
        // the outer half of an air conditioner on two brackets: casing, round grille, louvres, insulated pipes to the wall
        public void AirCon(int face, float u, float y, float at, float w1 = 0.78f, float h = 0.54f, bool pipes = true)
        {
            Color white = new Color(0.80f, 0.80f, 0.77f); float hw = w1 * 0.5f, r = h * 0.40f, m1 = u - hw * 0.22f; foreach (float e in new[] { -hw + 0.12f, hw - 0.12f }) { Proud(STEEL, face, u + e - 0.02f, y - 0.05f, u + e + 0.02f, y - 0.01f, at, 0f, 0.44f, 0.3f); Rod(STEEL, On(face, u + e, y - 0.34f, at, 0.01f), On(face, u + e, y - 0.05f, at, 0.40f), 0.014f, 4, 0.3f); }
            Proud(white, face, u - hw, y, u + hw, y + h, at, 0.10f, 0.40f, 0.25f); Proud(Dim(white, 0.92f), face, u - hw - 0.012f, y + h - 0.03f, u + hw + 0.012f, y + h, at, 0.09f, 0.415f, 0.25f); Disc(new Color(0.12f, 0.12f, 0.12f), face, m1, y + h * 0.5f, at, 0.402f, r, 14); Hoop(white, face, m1, y + h * 0.5f, at, 0.41f, r, 0.012f, 12); Hoop(white, face, m1, y + h * 0.5f, at, 0.412f, r * 0.6f, 0.006f, 8);
            for (int k = 0; k < 4; k++) { float a = k * 0.785f; Rod(white, On(face, m1 - Mathf.Cos(a) * r, y + h * 0.5f - Mathf.Sin(a) * r, at, 0.412f), On(face, m1 + Mathf.Cos(a) * r, y + h * 0.5f + Mathf.Sin(a) * r, at, 0.412f), 0.005f, 3, 0.2f); } for (int k = 0; k < 5; k++) Proud(Dim(white, 0.6f), face, u + hw - 0.17f, y + 0.09f + k * 0.075f, u + hw - 0.03f, y + 0.10f + k * 0.075f, at, 0.40f, 0.404f, 0f, false);
            if (!pipes) return; Color lag = new Color(0.72f, 0.70f, 0.64f); Rod(lag, On(face, u + hw - 0.05f, y + 0.12f, at, 0.2f), On(face, u + hw + 0.12f, y + 0.02f, at, 0.05f), 0.022f, 5, 0.1f); Rod(lag, On(face, u + hw + 0.12f, y + 0.02f, at, 0.05f), On(face, u + hw + 0.12f, y + h + 0.5f, at, 0.05f), 0.022f, 5, 0.1f);
        }
        public void Disc(Color k, int face, float u, float y, float at, float off, float r, int seg = 12, float gloss = 0.1f)
        { Vector3 mid = On(face, u, y, at, off); float sg = face < 2 ? 1f : -1f; Vector3 E(int j) { float a = j * Mathf.PI * 2f / seg; return On(face, u - sg * Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, at, off); } for (int i = 0; i < seg; i += 2) Quad(k, mid, E(i), E(i + 1), E(i + 2), gloss); }
        public void Hoop(Color k, int face, float u, float y, float at, float off, float r, float t, int seg = 12, float gloss = 0.3f) { for (int i = 0; i < seg; i++) { float a = i * Mathf.PI * 2f / seg, z = (i + 1) * Mathf.PI * 2f / seg; Rod(k, On(face, u + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, at, off), On(face, u + Mathf.Cos(z) * r, y + Mathf.Sin(z) * r, at, off), t, 4, gloss); } }
        // an arc of a flat ring on a face (murals, round windows): angles in degrees from the right, counter-clockwise as seen
        public void Arc(Color k, int face, float u, float y, float at, float off, float r0, float r1, float a0, float a1, int seg = 16)
        { float sg = face < 2 ? 1f : -1f; Vector3 E(float a, float r) { float q = a * Mathf.Deg2Rad; return On(face, u + sg * Mathf.Cos(q) * r, y + Mathf.Sin(q) * r, at, off); } for (int i = 0; i < seg; i++) { float a = Mathf.Lerp(a0, a1, i / (float)seg), z = Mathf.Lerp(a0, a1, (i + 1f) / seg); Quad(k, E(a, r0), E(z, r0), E(z, r1), E(a, r1)); } }
        // a railing from one point to another: top tube, bottom rail, thin uprights
        public void Railing(Color k, Vector3 a, Vector3 z, float h, float gap = 0.11f, float bar = 0.009f)
        {
            Vector3 up = Vector3.up * h, low = Vector3.up * 0.09f; Rod(k, a + up, z + up, 0.024f, 8, 0.5f); Rod(k, a + low, z + low, 0.014f, 5, 0.5f); float len = Vector3.Distance(a, z); int n = Mathf.Max(1, Mathf.RoundToInt(len / gap)); for (int i = 0; i <= n; i++) { Vector3 q = Vector3.Lerp(a, z, i / (float)n); bool post = i % 12 == 0 || i == n; Rod(k, q + (post ? Vector3.zero : low), q + up, post ? 0.02f : bar, post ? 6 : 4, 0.5f); }
        }
        // wire mesh between posts, along x or z
        public void Wire(float x0, float z0, float x1, float z1, float y0, float y1) { Vector3 a = P(x0, 0f, z0), z = P(x1, 0f, z1); float l = Vector3.Distance(a, z); Vector3 n = Vector3.Cross(z - a, Vector3.up).normalized, lo = Vector3.up * y0, hi = Vector3.up * y1; c[WireMat()].Quad(a + lo, a + hi, z + hi, z + lo, n, new Vector2(0f, y0), new Vector2(0f, y1), new Vector2(l, y1), new Vector2(l, y0)); }
        // a pot with a bush of leaves in it
        public void PotPlant(float x, float y, float z, float h, int kind)
        {
            Color pot = kind % 3 == 0 ? new Color(0.52f, 0.24f, 0.15f) : kind % 3 == 1 ? new Color(0.70f, 0.69f, 0.64f) : new Color(0.16f, 0.24f, 0.38f), leaf = kind % 2 == 0 ? new Color(0.15f, 0.30f, 0.10f) : new Color(0.24f, 0.36f, 0.12f); float r = 0.11f + 0.04f * (kind % 3); Cyl(pot, x, y, z, x, y + r * 1.7f, z, r * 0.72f, r, 9, 0.2f, false); Cyl(pot, x, y + r * 1.55f, z, x, y + r * 1.8f, z, r * 1.08f, r * 1.08f, 9, 0.2f); int n = 9 + kind % 5;
            for (int i = 0; i < n; i++) { float a = i * 2.4f + kind, len = h * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(i * 1.7f + kind))), lean = 0.25f + 0.5f * (i / (float)n); Vector3 dir = new Vector3(Mathf.Cos(a) * lean, 1f - lean * 0.6f, Mathf.Sin(a) * lean).normalized, s1 = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * len * 0.13f, p0 = new Vector3(x, y + r * 1.6f, z), p1 = p0 + dir * len * 0.6f, p2 = p0 + dir * len + Vector3.down * len * lean * 0.45f; Quad(leaf, p0, p1 - s1, p2, p1 + s1, 0.3f); Quad(leaf, p1 + s1, p2, p1 - s1, p0, 0.3f); }
        }
        // sills, or hoods, for a grid of windows, near by only: the same numbers as Front
        public void Sills(int face, float u0, float y0, float u1, float y1, float at, int nx, int ny, Op op, Color sill, bool hood = false)
        {
            float W = (u1 - u0) / nx, H = (y1 - y0) / ny; bool flip = face >= 2; const int BAND = 4; for (int f0 = 0; f0 < ny; f0 += BAND)
            {
                int a = f0, e = Mathf.Min(ny, f0 + BAND); Vector3 lo = On(face, u0, y0 + a * H, at, 0f), hi = On(face, u1, y0 + e * H, at, 0.3f); Near(lo.x, lo.y, lo.z, hi.x, hi.y, hi.z, s =>
                {
                    for (int f = a; f < e; f++) for (int i = 0; i < nx; i++)
                    {
                        float x0 = u0 + i * W + (flip ? W - op.x1 : op.x0), x1 = x0 + op.x1 - op.x0, y = y0 + f * H + op.y0, t = y0 + f * H + op.y1; s.Proud(sill, face, x0 - 0.08f, y - 0.07f, x1 + 0.08f, y, at, 0f, 0.09f); s.Proud(Dim(sill, 0.9f), face, x0 - 0.05f, y - 0.10f, x1 + 0.05f, y - 0.07f, at, 0f, 0.045f);
                        if (hood) s.Proud(sill, face, x0 - 0.18f, t + 0.10f, x1 + 0.18f, t + 0.17f, at, 0f, 0.42f); else { s.Proud(sill, face, x0 - 0.06f, y, x0, t, at, 0f, 0.025f, 0f, false); s.Proud(sill, face, x1, y, x1 + 0.06f, t, at, 0f, 0.025f, 0f, false); s.Proud(sill, face, x0 - 0.06f, t, x1 + 0.06f, t + 0.06f, at, 0f, 0.025f); }
                    }
                }, 42f);
            }
        }
    }
}
