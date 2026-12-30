using System;
using System.Collections.Generic;
using UnityEngine;

// The bench on which cycles (and small parts of cars) are made: round tubes along curves, turned parts, moulded shapes. The colour, the gloss and the metal of every part travel in the mesh, so a whole machine is one material
// (the shader of the far cars, FreeRoam/CarFar: the alpha of a corner says 0 as it is, 0.25 the machine's own paint, 0.5 head lamp, 0.75 tail lamp, 1 dark glass).
public class Tin
{
    readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>(); Color col = Color.white; Vector2 mat;
    public Matrix4x4 at = Matrix4x4.identity; public float fine = 1f;   // fine: 1 near by, less for the lighter copies (fewer sides to a tube)
    public int Count => v.Count; public int Tris => t.Count / 3;
    public Tin Of(Color k, float smooth, float metal = 0f, float kind = 0f) { col = k.linear; col.a = kind; mat = new Vector2(smooth, metal); return this; }
    public Tin Paint() => Of(Color.white, 0.84f, 0.25f, 0.25f); public Tin HeadLamp() => Of(new Color(0.92f, 0.93f, 0.95f), 0.95f, 0f, 0.5f); public Tin TailLamp() => Of(new Color(0.55f, 0.03f, 0.03f), 0.9f, 0f, 0.75f);
    public Tin Alloy() => Of(new Color(0.74f, 0.75f, 0.76f), 0.70f, 0.9f); public Tin Chrome() => Of(new Color(0.86f, 0.87f, 0.88f), 0.90f, 1f); public Tin Black() => Of(new Color(0.105f, 0.105f, 0.11f), 0.42f); public Tin Rubber() => Of(new Color(0.095f, 0.095f, 0.10f), 0.20f); public Tin Steel() => Of(new Color(0.42f, 0.41f, 0.39f), 0.52f, 0.85f); public Tin Brass() => Of(new Color(0.80f, 0.62f, 0.30f), 0.8f, 1f);
    public Tin Amber() => Of(new Color(0.95f, 0.42f, 0.04f), 0.85f); public Tin Red() => Of(new Color(0.62f, 0.04f, 0.04f), 0.88f); public Tin Clear() => Of(new Color(0.80f, 0.82f, 0.84f), 0.92f, 0.3f);

    int Seg(int seg) => Mathf.Max(3, Mathf.RoundToInt(seg * fine));
    // a sheet of rows x cols points, smooth all over; round: the last column joins the first
    public Tin Sheet(int rows, int cols, Func<int, int, Vector3> p, bool round = false)
    {
        int s = v.Count; var q = new Vector3[rows * cols]; for (int j = 0; j < rows; j++) for (int i = 0; i < cols; i++) q[j * cols + i] = p(j, i);
        for (int j = 0; j < rows; j++) for (int i = 0; i < cols; i++)
        {
            Vector3 a = q[Mathf.Max(0, j - 1) * cols + i], b = q[Mathf.Min(rows - 1, j + 1) * cols + i]; int l = round ? (i + cols - 1) % cols : Mathf.Max(0, i - 1), r = round ? (i + 1) % cols : Mathf.Min(cols - 1, i + 1); Vector3 nr = Vector3.Cross(b - a, q[j * cols + r] - q[j * cols + l]);
            if (nr.sqrMagnitude < 1e-16f) { int o = j == 0 ? 1 : j - 1; if (rows > 1) nr = Vector3.Cross(q[Mathf.Min(rows - 1, o + 1) * cols + i] - q[Mathf.Max(0, o - 1) * cols + i], q[o * cols + r] - q[o * cols + l]); } Add(q[j * cols + i], nr);
        }
        for (int j = 0; j < rows - 1; j++) for (int i = 0; i < (round ? cols : cols - 1); i++) { int a = s + j * cols + i, b = s + j * cols + (i + 1) % cols; Tri(a, a + cols, b + cols); Tri(a, b + cols, b); }
        return this;
    }
    void Add(Vector3 p, Vector3 nr) { v.Add(at.MultiplyPoint3x4(p)); nr = at.MultiplyVector(nr); n.Add(nr.sqrMagnitude > 1e-16f ? nr.normalized : Vector3.up); uv.Add(mat); c.Add(col); }
    void Tri(int a, int b, int d) { t.Add(a); t.Add(b); t.Add(d); }
    static void Frame(Vector3 ax, out Vector3 p, out Vector3 q) { p = Vector3.Cross(ax, Mathf.Abs(ax.y) < 0.9f ? Vector3.up : Vector3.right).normalized; q = Vector3.Cross(ax, p); }
    // a round bar along points; r gives the radius at each of them. flat: how much thinner it is across 'up'
    public Tin Tube(IList<Vector3> path, Func<float, float> r, int seg = 10, bool caps = true, float flat = 1f)
    {
        int m = path.Count, k = Seg(seg); if (m < 2) return this; var P = new Vector3[m]; var Q = new Vector3[m]; Frame((path[1] - path[0]).normalized, out P[0], out Q[0]);
        for (int j = 1; j < m; j++) { Vector3 a = (path[j] - path[Mathf.Max(0, j - 1)]).normalized, b = j < m - 1 ? (path[j + 1] - path[j]).normalized : a, d = (a + b).normalized; P[j] = Vector3.ProjectOnPlane(P[j - 1], d).normalized; Q[j] = Vector3.Cross(d, P[j]); }
        Sheet(m, k, (j, i) => { float a = i * Mathf.PI * 2f / k, R = r(j / (m - 1f)); return path[j] + (P[j] * Mathf.Cos(a) * flat + Q[j] * Mathf.Sin(a)) * R; }, true);
        if (caps) { Disc(path[0], P[0], Q[0], r(0f), k, flat); Disc(path[m - 1], P[m - 1], Q[m - 1], r(1f), k, flat); } return this;
    }
    public Tin Tube(IList<Vector3> path, float r, int seg = 10, bool caps = true) => Tube(path, _ => r, seg, caps);
    public Tin Rod(Vector3 a, Vector3 b, float r, int seg = 10, bool caps = true) => Tube(new[] { a, b }, _ => r, seg, caps);
    public Tin Cone(Vector3 a, Vector3 b, float ra, float rb, int seg = 10, bool caps = true) => Tube(new[] { a, b }, u => Mathf.Lerp(ra, rb, u), seg, caps);
    void Disc(Vector3 m, Vector3 p, Vector3 q, float r, int k, float flat = 1f)
    {
        if (r < 1e-4f) return; int s = v.Count; Vector3 nr = Vector3.Cross(p, q); for (int i = 0; i < k; i++) { float a = i * Mathf.PI * 2f / k; Add(m + (p * Mathf.Cos(a) * flat + q * Mathf.Sin(a)) * r, nr); } for (int i = 1; i < k - 1; i++) Tri(s, s + i, s + i + 1);
    }
    // a turned part about an axis: profile of (radius, place along the axis). sharp: every step of the profile keeps its edge
    public Tin Turn(Vector3 mid, Vector3 axis, int seg, bool sharp, params Vector2[] prof)
    {
        axis.Normalize(); Frame(axis, out var p, out var q); int k = Seg(seg); Vector3 At(Vector2 f, int i) { float a = i * Mathf.PI * 2f / k; return mid + axis * f.y + (p * Mathf.Cos(a) + q * Mathf.Sin(a)) * f.x; }
        if (!sharp) return Sheet(prof.Length, k, (j, i) => At(prof[j], i), true); for (int s = 0; s < prof.Length - 1; s++) { int o = s; Sheet(2, k, (j, i) => At(prof[o + j], i), true); } return this;
    }
    // a toothed wheel, thin, about the x axis
    public Tin Gear(Vector3 mid, float r, float depth, int teeth, float half)
    {
        int k = fine > 0.7f ? teeth * 4 : Mathf.Max(12, teeth / 2); float R(int i) => fine > 0.7f ? r - ((i & 3) < 2 ? 0f : depth) : r - depth * 0.4f; Vector3 P(int i, float rr, float x) { float a = i * Mathf.PI * 2f / k; return mid + new Vector3(x, Mathf.Cos(a) * rr, Mathf.Sin(a) * rr); }
        for (int s = -1; s <= 1; s += 2) { int o = s; Sheet(2, k, (j, i) => P(i, j == 0 ? r * 0.80f : R(i), o * half), true); } return Sheet(2, k, (j, i) => P(i, R(i), j == 0 ? -half : half), true);
    }
    // a box with rounded edges, its middle at m
    public Tin Block(Vector3 m, Vector3 half, float round, Quaternion? turn = null)
    {
        Quaternion q = turn ?? Quaternion.identity; round = Mathf.Min(round, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.98f); Vector3 inner = half - Vector3.one * round; bool plain = fine < 0.7f || round < 1e-4f;
        for (int ax = 0; ax < 3; ax++) for (int s = -1; s <= 1; s += 2)
        {
            int a = ax, b = (ax + 1) % 3, d = (ax + 2) % 3, sg = s, st = v.Count, N = plain ? 2 : 4; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                Vector3 e = Vector3.zero, nr = Vector3.zero; nr[a] = sg; if (plain) { e[a] = sg * half[a]; e[b] = (i * 2 - 1) * half[b]; e[d] = (j * 2 - 1) * half[d]; }
                else
                {   // four lines a side: the middle of the face is flat, the rims turn over by 45 degrees and meet those of the next face
                    e[a] = sg * inner[a]; e[b] = (i < 2 ? -1 : 1) * inner[b]; e[d] = (j < 2 ? -1 : 1) * inner[d]; if (i == 0) nr[b] = -1f; else if (i == 3) nr[b] = 1f; if (j == 0) nr[d] = -1f; else if (j == 3) nr[d] = 1f; nr.Normalize(); e += nr * round;
                }
                Add(m + q * e, q * nr);
            }
            for (int j = 0; j < N - 1; j++) for (int i = 0; i < N - 1; i++) { int k = st + j * N + i; Tri(k, k + N, k + N + 1); Tri(k, k + N + 1, k + 1); }
        }
        return this;
    }
    // a moulded body: rounded cross sections (half width, half height, how square they are: 2 an ellipse, 4 nearly a box) one after the other
    public struct Cut { public Vector3 m; public float w, h, p; public Vector3 up; public Cut(float x, float y, float z, float w, float h, float p = 2.4f) { m = new Vector3(x, y, z); this.w = w; this.h = h; this.p = p; up = Vector3.zero; } }
    public Tin Loft(int seg, bool caps, params Cut[] s)
    {
        int k = Seg(seg), m = s.Length; var R = new Vector3[m]; var U = new Vector3[m]; for (int j = 0; j < m; j++) { Vector3 d = (s[Mathf.Min(m - 1, j + 1)].m - s[Mathf.Max(0, j - 1)].m).normalized, up = s[j].up != Vector3.zero ? s[j].up : Mathf.Abs(d.y) > 0.85f ? Vector3.back * Mathf.Sign(d.y) : Vector3.up; R[j] = Vector3.Cross(up, d).normalized; U[j] = Vector3.Cross(d, R[j]); }
        Vector3 At(int j, int i, float g = 1f) { float a = i * Mathf.PI * 2f / k, x = Mathf.Cos(a), y = Mathf.Sin(a), e = 2f / Mathf.Max(1f, s[j].p); return s[j].m + R[j] * (Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), e) * s[j].w * g) + U[j] * (Mathf.Sign(y) * Mathf.Pow(Mathf.Abs(y), e) * s[j].h * g); }
        Sheet(m, k, (j, i) => At(j, i), true); if (caps) foreach (int j in new[] { 0, m - 1 }) { int o = j, st = v.Count; Vector3 nr = Vector3.Cross(R[o], U[o]); for (int i = 0; i < k; i++) Add(At(o, i), nr); for (int i = 1; i < k - 1; i++) Tri(st, st + i, st + i + 1); } return this;
    }
    // a mudguard: a strip arched across, bent round an axle (x axis). Angles in degrees: 0 straight ahead, 90 up, 180 behind
    public Tin Guard(Vector3 axle, float r, float half, float crown, float a0, float a1)
    { int m = Mathf.Max(5, Mathf.RoundToInt(Mathf.Abs(a1 - a0) / (fine > 0.7f ? 9f : 24f))); return Sheet(m, 5, (j, i) => { float a = Mathf.Lerp(a0, a1, j / (m - 1f)) * Mathf.Deg2Rad, x = (i - 2) * 0.5f, R = r + crown * (1f - x * x); return axle + new Vector3(x * half, Mathf.Sin(a) * R, Mathf.Cos(a) * R); }); }
    public Tin Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e) { int s = v.Count; Vector3 nr = Vector3.Cross(b - a, d - a); Add(a, nr); Add(b, nr); Add(d, nr); Add(e, nr); Tri(s, s + 1, s + 2); Tri(s, s + 2, s + 3); return this; }
    // a line through these points, rounded, with 'per' steps between two of them
    public Vector3[] Curve(int per, params Vector3[] p)
    {
        per = Mathf.Max(1, Mathf.RoundToInt(per * Mathf.Min(1f, fine * 1.2f))); int m = p.Length; var o = new Vector3[(m - 1) * per + 1]; Vector3 G(int i) => i < 0 ? p[0] * 2f - p[1] : i >= m ? p[m - 1] * 2f - p[m - 2] : p[i];
        for (int i = 0; i < m - 1; i++) for (int k = 0; k < per; k++) { float u = k / (float)per; Vector3 a = G(i - 1), b = G(i), d = G(i + 1), e = G(i + 2); o[i * per + k] = 0.5f * (2f * b + (d - a) * u + (2f * a - 5f * b + 4f * d - e) * u * u + (3f * b - a - 3f * d + e) * u * u * u); } o[o.Length - 1] = p[m - 1]; return o;
    }
    // another piece laid into this one (its paint may become a fixed colour: for machines that only stand about, many in one mesh)
    public Tin Join(Mesh m, Matrix4x4 how, Color? paint = null)
    {
        if (!m) return this; int s = v.Count; var V = m.vertices; var N = m.normals; var U = m.uv; var C = m.colors; for (int i = 0; i < V.Length; i++) { v.Add(how.MultiplyPoint3x4(V[i])); n.Add(how.MultiplyVector(N[i]).normalized); var u = U[i]; var k = C[i]; if (paint.HasValue && Mathf.Abs(k.a - 0.25f) < 0.05f) { k = paint.Value.linear; k.a = 0f; u = new Vector2(0.78f, 0.15f); } uv.Add(u); c.Add(k); }
        foreach (int i in m.triangles) t.Add(s + i); return this;
    }
    public Mesh ToMesh(string name)
    { var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }

    // ---------- material ----------
    static readonly Dictionary<(Color, bool, bool), Material> mats = new Dictionary<(Color, bool, bool), Material>(); [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { foreach (var m in mats.Values) if (m) UnityEngine.Object.Destroy(m); mats.Clear(); }
    // shared by all machines of one colour whose lamps are in the same state
    public static Material Mat(Color paint, bool lamps = false, bool braking = false)
    {
        var k = (paint, lamps, braking); if (mats.TryGetValue(k, out var m) && m) return m; var sh = Shader.Find("FreeRoam/CarFar"); if (!sh) return GameKit.Mat(paint, 0.6f, key: "cycle" + paint);
        m = new Material(sh) { name = "cycle", enableInstancing = true }; CityArt.Bind(m); m.SetColor("_Paint", paint); m.SetColor("_Head", lamps ? new Color(1f, 0.97f, 0.9f) * 6f : Color.black); m.SetColor("_Tail", braking ? new Color(1f, 0.04f, 0.02f) * 5f : lamps ? new Color(1f, 0.04f, 0.02f) * 2.2f : Color.black); return mats[k] = m;
    }
}
