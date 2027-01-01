using System;
using System.Collections.Generic;
using UnityEngine;

// The finer tools for everything indoors (and for food): what a surface is made of, rounded boxes, turned and bent shapes, cushions, curtains, printed things, and the soft shade where a thing stands on the floor.
// The kinds of surface are drawn by Resources/Shaders/Indoor.shader; the printed things come from Resources/Art/goods.png (Tools/make_goods.py).
public partial class Shell
{
    // ---------- what things are made of ----------
    public const int PAINT = 0, WOOD = 1, STEEL = 2, TILES = 3, WALLTILE = 4, PARQUET = 5, CARPET = 6, CONCRETE = 7, CLOTH = 8, BRICKS = 9, LEATHER = 10, MARBLE = 11, BOARDS = 12, GRAIN = 13, GREASY = 14, RUBBER = 15, PLASTER = 16, LEAVES = 17, RIBBED = 18, WET = 19, SPECKLED = 20;
    static int skin = -1; internal static void Bare() => skin = -1;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetSkins() { skin = -1; Edge = 0.007f; stock.Clear(); }
    // from now on everything is made of this (-1: the colour says it, see Skin); returns what it was before, to be put back
    public static int As(int kind) { int was = skin; skin = kind; return was; }
    static readonly (Color c, int kind)[] known = { (Oak, WOOD), (Teak, WOOD), (Pine, WOOD), (Steel, STEEL), (Leaf, LEAVES) };
    // the named woods and metals are recognised in any brightness
    static int Skin(Color c)
    {
        if (skin >= 0) return skin; float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); if (m < 0.03f) return PAINT;
        foreach (var (k, kind) in known) { float n = Mathf.Max(k.r, Mathf.Max(k.g, k.b)); if (Mathf.Abs(c.r / m - k.r / n) + Mathf.Abs(c.g / m - k.g / n) + Mathf.Abs(c.b / m - k.b / n) < 0.004f) return kind; } return PAINT;
    }
    static readonly int[] layGrain = { RUBBER, TILES, PARQUET, CARPET, CONCRETE };
    int CeilingSkin => p == null || p.Home || p.kind == PlaceKind.Hotel || p.kind == PlaceKind.Temple || p.kind == PlaceKind.GunDealer || p.kind == PlaceKind.Mall || p.kind == PlaceKind.FireStation ? PLASTER : BOARDS;
    // floors: one sheet, its joints and boards are drawn by the shader
    readonly List<(Rect r, float y)> grounds = new List<(Rect, float)>();
    void Paved(float x0, float z0, float x1, float z1, Lay lay, Color c, float y)
    {
        int was = skin; if (skin < 0) skin = lay == Lay.Tiles && unit < 0 && (p.kind == PlaceKind.Bank || p.kind == PlaceKind.Hotel || p.kind == PlaceKind.Mall || p.kind == PlaceKind.Condo || p.kind == PlaceKind.Office && p.floors > 4) ? MARBLE : layGrain[(int)lay]; Sheet(MATTE, c, new Vector3(x0, y, z0), new Vector3(x1 - x0, 0f, 0f), new Vector3(0f, 0f, z1 - z0), 0.9f); skin = was; grounds.Add((World(x0, z0, x1, z1), W(0f, y, 0f).y));
    }

    // ---------- boxes with rounded edges ----------
    // Every corner has a point on each of its three faces, a little way in from the edge; the bevel between them takes its shine from both sides and looks round. As many points as a plain box.
    static int[] softT, softU; public static float Edge = 0.007f;
    static void SoftTables()
    {
        int[] Build(bool under)
        {
            var t = new List<int>(); Vector3 S(int i) { int c = i / 3, a = i % 3; Vector3 s = new Vector3((c & 1) * 2 - 1, (c >> 1 & 1) * 2 - 1, (c >> 2 & 1) * 2 - 1), q = s * 0.8f; q[a] = s[a]; return q; }
            void Tri(int a, int b, int c, Vector3 o) { if (Vector3.Dot(Vector3.Cross(S(b) - S(a), S(c) - S(a)), o) < 0f) (b, c) = (c, b); t.Add(a); t.Add(b); t.Add(c); }
            bool Down(int axis, int sign) => !under && axis == 1 && sign == 0; Vector3 E(int a, int s) { var v = Vector3.zero; v[a] = s * 2 - 1; return v; }
            for (int a = 0; a < 3; a++) for (int s = 0; s < 2; s++)
            {
                int b = (a + 1) % 3, d = (a + 2) % 3; int C(int sb, int sd) => ((s << a) | (sb << b) | (sd << d)) * 3 + a; if (!Down(a, s)) { Tri(C(0, 0), C(1, 0), C(1, 1), E(a, s)); Tri(C(0, 0), C(1, 1), C(0, 1), E(a, s)); }
                for (int u = 0; u < 2; u++) { if (Down(a, s) || Down(b, u)) continue; int V(int face, int k) => ((s << a) | (u << b) | (k << d)) * 3 + face; Vector3 o = E(a, s) + E(b, u); Tri(V(a, 0), V(a, 1), V(b, 1), o); Tri(V(a, 0), V(b, 1), V(b, 0), o); }
            }
            for (int c = 0; c < 8; c++) if (under || (c >> 1 & 1) == 1) Tri(c * 3, c * 3 + 1, c * 3 + 2, E(0, c & 1) + E(1, c >> 1 & 1) + E(2, c >> 2 & 1)); return t.ToArray();
        }
        softT = Build(false); softU = Build(true);
    }
    // (called by Box) false: the caller draws it plainly
    bool Soft(Color c, float x0, float y0, float z0, float x1, float y1, float z1, int layer, bool under)
    {
        if (layer != MATTE && layer != GLOSS) return false; if (softT == null) SoftTables(); if (x0 > x1) (x0, x1) = (x1, x0); if (y0 > y1) (y0, y1) = (y1, y0); if (z0 > z1) (z0, z1) = (z1, z0);
        float e = Mathf.Min(Edge, Mathf.Min(x1 - x0, Mathf.Min(y1 - y0, z1 - z0)) * 0.3f), low = under ? e : 0f, u = Ink(c); var q = mb[layer]; int at = q.v.Count; Near(W((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f));
        for (int i = 0; i < 8; i++)
        {
            bool X = (i & 1) == 1, Y = (i & 2) == 2, Z = (i & 4) == 4; float x = X ? x1 : x0, y = Y ? y1 : y0, z = Z ? z1 : z0, ix = X ? x1 - e : x0 + e, iy = Y ? y1 - e : y0 + low, iz = Z ? z1 - e : z0 + e; Vector3 nx = f.x * (X ? 1f : -1f), nz = f.z * (Z ? 1f : -1f), ny = Y ? Vector3.up : Vector3.down;
            Point(q, W(x, iy, iz), nx, u, layer); Point(q, W(ix, y, iz), ny, u, layer); Point(q, W(ix, iy, z), nz, u, layer);
        }
        foreach (int k in under ? softU : softT) q.t.Add(at + k); return true;
    }
    void Point(GameKit.MB q, Vector3 w, Vector3 n, float u, int layer) { q.v.Add(w); q.n.Add(n); q.uv.Add(new Vector2(u, layer == LAMP || layer == SCREEN ? 1f : Ramp(Shade(w, n)))); }

    // ---------- turned, bent, stuffed ----------
    Vector3 Way(Vector3 d) => f.x * d.x + f.z * d.z + Vector3.up * d.y;
    // Something turned on a lathe: outline (radius, height) from below upwards on the outside, inwards and down again for the inside of a bowl; sharp corners stay sharp. Around the axis 'up' (null: straight up)
    public void Lathe(Color c, float x, float y, float z, int seg, int layer, params float[] rh) => LatheOn(c, new Vector3(x, y, z), Vector3.up, seg, layer, rh);
    public void LatheOn(Color c, Vector3 at, Vector3 axis, int seg, int layer, params float[] rh)
    {
        Vector3 o = W(at.x, at.y, at.z), u = Way(axis).normalized, a = Mathf.Abs(u.y) > 0.99f ? f.x : Vector3.Cross(Vector3.up, u).normalized, b = Vector3.Cross(a, u); var q = mb[layer]; float ink = Ink(c); int n = rh.Length / 2; Near(o + u * rh[n]);
        Vector2 P(int i) => new Vector2(rh[i * 2], rh[i * 2 + 1]); Vector2 Nor(int i) { Vector2 d = P(i + 1) - P(i); d = new Vector2(d.y, -d.x); return d.sqrMagnitude > 1e-14f ? d.normalized : Vector2.up; }
        int Ring(Vector2 p, Vector2 m) { int at0 = q.v.Count; for (int k = 0; k <= seg; k++) { float g = k * 2f * Mathf.PI / seg; Vector3 d = a * Mathf.Cos(g) + b * Mathf.Sin(g); Point(q, o + d * p.x + u * p.y, (d * m.x + u * m.y).normalized, ink, layer); } return at0; }
        int last = -1; for (int i = 0; i < n - 1; i++)
        {
            Vector2 m = Nor(i), m0 = m, m1 = m; bool join = i > 0 && Vector2.Dot(Nor(i - 1), m) > 0.80f; if (join) m0 = (Nor(i - 1) + m).normalized; if (i < n - 2 && Vector2.Dot(Nor(i + 1), m) > 0.80f) m1 = (Nor(i + 1) + m).normalized;
            int r0 = join && last >= 0 ? last : Ring(P(i), m0), r1 = Ring(P(i + 1), m1); last = r1; bool p0 = P(i).x < 1e-5f, p1 = P(i + 1).x < 1e-5f; for (int k = 0; k < seg; k++) { if (!p0) { q.t.Add(r0 + k); q.t.Add(r1 + k); q.t.Add(r0 + k + 1); } if (!p1) { q.t.Add(r1 + k); q.t.Add(r1 + k + 1); q.t.Add(r0 + k + 1); } }
        }
    }
    public void Disc(Color c, float x, float y, float z, float r, int seg = 16, int layer = MATTE) => Lathe(c, x, y, z, seg, layer, r, 0f, 0f, 0f);
    // a bar bent through these points, with round ends
    public void Tube(Color c, float r, int seg, int layer, params Vector3[] pts) => TubeOf(c, r, r, seg, layer, pts, pts.Length);
    public void TubeOf(Color c, float r, float r1, int seg, int layer, IList<Vector3> pts, int n)
    {
        if (n < 2) return; var q = mb[layer]; float ink = Ink(c); Vector3 At(int i) => W(pts[i].x, pts[i].y, pts[i].z); Near(At(n / 2)); Vector3 side = Vector3.zero; int last = -1;
        void Ring(Vector3 o, Vector3 t, float rad, float lean) { if (side == Vector3.zero) side = Vector3.Cross(Mathf.Abs(t.y) < 0.9f ? Vector3.up : Vector3.right, t).normalized; else side = Vector3.ProjectOnPlane(side, t).normalized; if (side.sqrMagnitude < 0.5f) side = Vector3.Cross(Mathf.Abs(t.y) < 0.9f ? Vector3.up : Vector3.right, t).normalized; Vector3 b = Vector3.Cross(t, side); int at0 = q.v.Count; for (int k = 0; k <= seg; k++) { float g = k * 2f * Mathf.PI / seg; Vector3 d = side * Mathf.Cos(g) + b * Mathf.Sin(g); Point(q, o + d * rad, (d + t * lean).normalized, ink, layer); } if (last >= 0) for (int k = 0; k < seg; k++) { q.t.Add(last + k); q.t.Add(last + k + 1); q.t.Add(at0 + k); q.t.Add(last + k + 1); q.t.Add(at0 + k + 1); q.t.Add(at0 + k); } last = at0; }
        for (int i = 0; i < n; i++)
        {
            Vector3 o = At(i), t = ((i < n - 1 ? (At(i + 1) - o).normalized : Vector3.zero) + (i > 0 ? (o - At(i - 1)).normalized : Vector3.zero)).normalized; float rad = Mathf.Lerp(r, r1, i / (n - 1f)); if (t.sqrMagnitude < 0.5f) t = Vector3.up;
            if (i == 0) { Ring(o - t * rad * 0.7f, t, rad * 0.02f, -3f); Ring(o - t * rad * 0.35f, t, rad * 0.8f, -0.8f); } Ring(o, t, rad, 0f); if (i == n - 1) { Ring(o + t * rad * 0.35f, t, rad * 0.8f, 0.8f); Ring(o + t * rad * 0.7f, t, rad * 0.02f, 3f); }
        }
    }
    // points of a bend with a radius, for Tube
    public static Vector3[] Bend(float r, params Vector3[] p)
    {
        var o = new List<Vector3> { p[0] }; for (int i = 1; i < p.Length - 1; i++) { Vector3 a = p[i - 1] - p[i], b = p[i + 1] - p[i]; float k = Mathf.Min(r, Mathf.Min(a.magnitude, b.magnitude) * 0.49f); Vector3 q0 = p[i] + a.normalized * k, q1 = p[i] + b.normalized * k; for (int j = 0; j <= 4; j++) { float t = j / 4f; o.Add(Vector3.Lerp(Vector3.Lerp(q0, p[i], t), Vector3.Lerp(p[i], q1, t), t)); } } o.Add(p[p.Length - 1]); return o.ToArray();
    }
    // a stuffed thing: cushions, pillows, buns, seats. e: 1 = an egg, 0.3 = nearly a box; e1 the same for its height
    public void Pillow(Color c, float x0, float y0, float z0, float x1, float y1, float z1, float e = 0.4f, float e1 = 0.6f, int layer = MATTE, int seg = 16, int rings = 8)
    {
        var q = mb[layer]; float ink = Ink(c), hx = (x1 - x0) * 0.5f, hy = (y1 - y0) * 0.5f, hz = (z1 - z0) * 0.5f; Vector3 o = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f); Near(W(o.x, o.y, o.z)); int at = q.v.Count; float Pw(float v, float k) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), k);
        for (int j = 0; j <= rings; j++)
        {
            float a = -Mathf.PI * 0.5f + Mathf.PI * j / rings, ca = Mathf.Max(0f, Mathf.Cos(a)), sa = Mathf.Sin(a); for (int i = 0; i <= seg; i++)
            {
                float b = 2f * Mathf.PI * i / seg, cb = Mathf.Cos(b), sb = Mathf.Sin(b); Vector3 d = new Vector3(Pw(ca, e1) * Pw(cb, e) * hx, Pw(sa, e1) * hy, Pw(ca, e1) * Pw(sb, e) * hz), n = new Vector3(Pw(ca, 2f - e1) * Pw(cb, 2f - e) / hx, Pw(sa, 2f - e1) / hy, Pw(ca, 2f - e1) * Pw(sb, 2f - e) / hz);
                if (n.sqrMagnitude < 1e-9f) n = new Vector3(0f, sa, 0f); Point(q, W(o.x + d.x, o.y + d.y, o.z + d.z), Way(n).normalized, ink, layer);
            }
        }
        for (int j = 0; j < rings; j++) for (int i = 0; i < seg; i++) { int a = at + j * (seg + 1) + i, b = a + seg + 1; q.t.Add(a); q.t.Add(b); q.t.Add(a + 1); q.t.Add(b); q.t.Add(b + 1); q.t.Add(a + 1); }
    }
    // a board with round corners: table tops, seats, trays, screens lying down
    public void Plate(Color c, float x0, float y0, float z0, float x1, float y1, float z1, float r, int layer = MATTE, float e = 0.006f, int arc = 4)
    {
        r = Mathf.Min(r, Mathf.Min(x1 - x0, z1 - z0) * 0.499f); e = Mathf.Min(e, Mathf.Min((y1 - y0) * 0.45f, r)); var q = mb[layer]; float ink = Ink(c); Near(W((x0 + x1) * 0.5f, y1, (z0 + z1) * 0.5f)); int N = (arc + 1) * 4;
        int Ring(float y, float inset, int way) { int at0 = q.v.Count; for (int k = 0; k < 4; k++) for (int i = 0; i <= arc; i++) { float g = (k + i / (float)arc) * Mathf.PI * 0.5f; Vector3 d = new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)); float mx = k == 0 || k == 3 ? x1 - r : x0 + r, mz = k < 2 ? z1 - r : z0 + r; Point(q, W(mx + d.x * (r - inset), y, mz + d.z * (r - inset)), way == 0 ? Way(d) : way > 0 ? Vector3.up : Vector3.down, ink, layer); } return at0; }
        void Join(int a, int b) { for (int i = 0; i < N; i++) { int j = (i + 1) % N; q.t.Add(a + i); q.t.Add(b + i); q.t.Add(b + j); q.t.Add(a + i); q.t.Add(b + j); q.t.Add(a + j); } }
        int A = Ring(y0, e, -1), B = Ring(y0 + e, 0f, 0), C = Ring(y1 - e, 0f, 0), D = Ring(y1, e, 1); Join(A, B); Join(B, C); Join(C, D); for (int i = 1; i < N - 1; i++) { q.t.Add(D); q.t.Add(D + i + 1); q.t.Add(D + i); q.t.Add(A); q.t.Add(A + i); q.t.Add(A + i + 1); }
    }
    // cloth hanging in folds between x0 and x1 at z, seen from -z (both: from behind, too)
    public void Drape(Color c, float x0, float x1, float y0, float y1, float z, int folds, float deep = 0.035f, bool both = false)
    {
        int was = As(CLOTH); var q = mb[MATTE]; float ink = Ink(c); Near(W((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z)); int nx = folds * 6; for (int side = 0; side < (both ? 2 : 1); side++)
        {
            int at = q.v.Count; for (int j = 0; j < 4; j++) for (int i = 0; i <= nx; i++)
            {
                float t = i / (float)nx, g = t * folds * 2f * Mathf.PI, v = j / 3f, amp = deep * (1f - 0.35f * v), s = Mathf.Sin(g) + 0.25f * Mathf.Sin(g * 0.37f + 1f), x = Mathf.Lerp(x0, x1, t), dz = Mathf.Cos(g) * folds * 2f * Mathf.PI / Mathf.Max(0.05f, x1 - x0) * amp; Vector3 n = Way(new Vector3(dz, 0f, -1f).normalized); if (side == 1) n = -n; Vector3 w = W(x, Mathf.Lerp(y0, y1, v), z + s * amp + side * 0.002f); q.v.Add(w); q.n.Add(n); q.uv.Add(new Vector2(ink, Ramp(Shade(w, n) * (0.80f + 0.20f * -s)))); }
            for (int j = 0; j < 3; j++) for (int i = 0; i < nx; i++) { int a = at + j * (nx + 1) + i, b = a + nx + 1; if (side == 0) { q.t.Add(a); q.t.Add(b); q.t.Add(b + 1); q.t.Add(a); q.t.Add(b + 1); q.t.Add(a + 1); } else { q.t.Add(a); q.t.Add(b + 1); q.t.Add(b); q.t.Add(a); q.t.Add(a + 1); q.t.Add(b + 1); } }
        }
        As(was);
    }
    // a leaf or a flat strip bent over: from p0 to p2 with p1 in between, w wide in the middle, seen from both sides
    void Blade(Color c, Vector3 p0, Vector3 p1, Vector3 p2, float w, int steps = 5, float fold = 0.25f)
    {
        var q = mb[MATTE]; float ink = Ink(c); Near(W(p1.x, p1.y, p1.z)); Vector3 P(float t) => Vector3.Lerp(Vector3.Lerp(p0, p1, t), Vector3.Lerp(p1, p2, t), t); Vector3 along = p2 - p0; Vector3 s = Vector3.Cross(Vector3.up, new Vector3(along.x, 0f, along.z)).normalized; if (s.sqrMagnitude < 0.5f) s = Vector3.right;
        for (int side = 0; side < 2; side++)
        {
            int at = q.v.Count; for (int i = 0; i <= steps; i++) { float t = i / (float)steps, h = w * Mathf.Sin(Mathf.PI * Mathf.Clamp(t * 0.90f + 0.08f, 0f, 1f)); Vector3 m = P(t), d = (P(Mathf.Min(1f, t + 0.05f)) - P(Mathf.Max(0f, t - 0.05f))).normalized, up = Vector3.Cross(d, s).normalized; if (up.y < 0f) up = -up; for (int k = -1; k <= 1; k++) { Vector3 n = Way((up + s * k * 0.35f).normalized) * (side == 0 ? 1f : -1f), o = m + s * k * h + up * (k == 0 ? -h * fold : 0f); Point(q, W(o.x, o.y, o.z), n, ink, MATTE); } }
            for (int i = 0; i < steps; i++) for (int k = 0; k < 2; k++) { int a = at + i * 3 + k; Vector3 g = Vector3.Cross(q.v[a + 3] - q.v[a], q.v[a + 1] - q.v[a]); bool flip = Vector3.Dot(g, q.n[a]) < 0f; if (!flip) { q.t.Add(a); q.t.Add(a + 3); q.t.Add(a + 1); q.t.Add(a + 1); q.t.Add(a + 3); q.t.Add(a + 4); } else { q.t.Add(a); q.t.Add(a + 1); q.t.Add(a + 3); q.t.Add(a + 1); q.t.Add(a + 4); q.t.Add(a + 3); } }
        }
    }

    // ---------- photographed models ----------
    // Models from Resources/Props that stand in a room as things of their own; the room's light at their place goes with them (see Interiors.Dress). False: there is none of that name, so the caller builds something himself.
    public struct Model { public string name; public Vector3 at; public float yaw, scale, light; }
    public readonly List<Model> props = new List<Model>(); static readonly Dictionary<string, GameObject> stock = new Dictionary<string, GameObject>();
    public static GameObject Stock(string name) { if (!stock.TryGetValue(name, out var g)) stock[name] = g = Resources.Load<GameObject>("Props/" + name + "/" + name); return g; }
    public bool Prop(string name, float x, float y, float z, float turn = 0f, float scale = 1f)
    {
        if (!Stock(name)) return false; Vector3 w = W(x, y, z), e = w + Vector3.up * 0.4f; Near(e); props.Add(new Model { name = name, at = w, yaw = Yaw(f.z) + turn, scale = scale, light = (Shade(e, Vector3.up) + Shade(e, -f.z)) * 0.5f }); return true;
    }

    // ---------- printed things ----------
    // cells of the picture, 8 across: 0-15 packets, 16-23 cans, 24-27 bottles, 28-31 medicine, 32-34 books (eight each), 35-39 magazines, 40-47 pictures, 48-63 menus, 64-71 notices, 72-79 screens, 80 periodic table, 81 blackboard, 82 open book, 83-84 cartridges, 85 price cards, 86 offer, 87 back room
    public static Rect Cell(int i, float u0 = 0f, float v0 = 0f, float u1 = 1f, float v1 = 1f) { const float P = 0.012f; float x = i % 8, y = i / 8; u0 = Mathf.Lerp(P, 1f - P, u0); u1 = Mathf.Lerp(P, 1f - P, u1); v0 = Mathf.Lerp(P, 1f - P, v0); v1 = Mathf.Lerp(P, 1f - P, v1); return Rect.MinMaxRect((x + u0) / 8f, 1f - (y + 1f - v0) / 16f, (x + u1) / 8f, 1f - (y + 1f - v1) / 16f); }   // v from below
    static float Lit(float shade) => 2f * Mathf.Round(Mathf.Clamp01(shade) * 31f);
    // four corners clockwise from the lower left, as one looks at it
    public void Print(Rect u, Vector3 a, Vector3 b, Vector3 d, Vector3 e, bool shines = false)
    {
        a = W(a.x, a.y, a.z); b = W(b.x, b.y, b.z); d = W(d.x, d.y, d.z); e = W(e.x, e.y, e.z); Vector3 m = (a + d) * 0.5f, n = Vector3.Cross(b - a, e - a).normalized; Near(m); float k = Lit(shines ? 1f : Shade(m, n));
        mb[PRINT].Quad(a, b, d, e, n, new Vector2(u.xMin + k, u.yMin), new Vector2(u.xMin + k, u.yMax), new Vector2(u.xMax + k, u.yMax), new Vector2(u.xMax + k, u.yMin));
    }
    public void Print(Rect u, float x0, float y0, float x1, float y1, float z, bool shines = false) => Print(u, new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z), shines);
    // around the front of a can or a bottle: turn = the degrees by which its face is turned away
    public void Label(Rect u, float x, float y0, float y1, float z, float r, int seg = 8, float turn = 0f, float span = 230f)
    {
        var q = mb[PRINT]; Vector3 o = W(x, 0f, z); Near(W(x, (y0 + y1) * 0.5f, z - r)); float k = Lit(Shade(W(x, (y0 + y1) * 0.5f, z - r), -f.z)); int at = q.v.Count; for (int i = 0; i <= seg; i++) { float t = i / (float)seg, g = ((t - 0.5f) * span + turn) * Mathf.Deg2Rad; Vector3 n = f.x * Mathf.Sin(g) - f.z * Mathf.Cos(g); for (int j = 0; j < 2; j++) { q.v.Add(o + n * r + Vector3.up * (j == 0 ? y0 : y1)); q.n.Add(n); q.uv.Add(new Vector2(Mathf.Lerp(u.xMin, u.xMax, t) + k, j == 0 ? u.yMin : u.yMax)); } }
        for (int i = 0; i < seg; i++) { int a = at + i * 2; q.t.Add(a); q.t.Add(a + 1); q.t.Add(a + 3); q.t.Add(a); q.t.Add(a + 3); q.t.Add(a + 2); }
    }
    // a can: h high, r wide; cell 16 to 23
    public void Can(int cell, float x, float y, float z, float r = 0.033f, float h = 0.122f, float turn = 0f, int seg = 12)
    { Lathe(new Color(0.74f, 0.75f, 0.77f), x, y, z, seg, GLOSS, r * 0.82f, 0f, r * 0.99f, h * 0.06f, r * 0.99f, h * 0.90f, r * 0.80f, h * 0.985f, r * 0.80f, h, r * 0.74f, h, r * 0.72f, h * 0.975f, 0f, h * 0.975f); Label(Cell(cell), x, y + h * 0.065f, y + h * 0.895f, z, r * 1.004f, seg, turn, 330f); }
    // a plastic bottle with a printed sleeve; cell 24 to 27
    public void Bottle(int cell, float x, float y, float z, Color c, Color cap, float r = 0.032f, float h = 0.21f, float turn = 0f, int seg = 12)
    { Lathe(c, x, y, z, seg, GLOSS, r * 0.8f, 0f, r, h * 0.03f, r, h * 0.62f, r * 0.86f, h * 0.74f, r * 0.42f, h * 0.88f, r * 0.40f, h * 0.91f); Lathe(cap, x, y + h * 0.91f, z, seg, GLOSS, r * 0.46f, 0f, r * 0.46f, h * 0.075f, r * 0.40f, h * 0.09f, 0f, h * 0.09f); Label(Cell(cell), x, y + h * 0.20f, y + h * 0.58f, z, r * 1.01f, seg, turn, 330f); }
    // a packet or a box with its printed front
    public void Packet(int cell, float x0, float y, float z, float w, float h, float d, Color side) { Box(side, x0, y, z, x0 + w, y + h, z + d); Print(Cell(cell), x0 + 0.004f, y + 0.004f, x0 + w - 0.004f, y + h - 0.004f, z - 0.0015f); }
    static readonly Color[] packSide = { new Color(0.72f, 0.12f, 0.13f), new Color(0.24f, 0.13f, 0.08f), new Color(0.88f, 0.42f, 0.10f), new Color(0.10f, 0.46f, 0.25f), new Color(0.66f, 0.36f, 0.10f), new Color(0.92f, 0.72f, 0.12f), new Color(0.10f, 0.46f, 0.25f), new Color(0.90f, 0.90f, 0.87f), new Color(0.10f, 0.28f, 0.58f), new Color(0.28f, 0.56f, 0.82f), new Color(0.28f, 0.49f, 0.24f), new Color(0.10f, 0.10f, 0.11f), new Color(0.90f, 0.68f, 0.74f), new Color(0.78f, 0.60f, 0.38f), new Color(0.80f, 0.78f, 0.28f), new Color(0.90f, 0.80f, 0.56f) };

    // ---------- the shade under things ----------
    // Once everything stands: a dark soft rim on the floor around whatever stands on it, and along the walls.
    public void Shades()
    {
        var q = mb[SHADE]; void Patch(float x0, float z0, float x1, float z1, float y, float a, float b, float c, float d, float dark) { int at = q.v.Count; q.v.Add(new Vector3(x0, y, z0)); q.v.Add(new Vector3(x0, y, z1)); q.v.Add(new Vector3(x1, y, z1)); q.v.Add(new Vector3(x1, y, z0)); q.uv.Add(new Vector2(a, dark)); q.uv.Add(new Vector2(b, dark)); q.uv.Add(new Vector2(c, dark)); q.uv.Add(new Vector2(d, dark)); for (int i = 0; i < 4; i++) q.n.Add(Vector3.up); bool turn = a + c < b + d; if (!turn) { q.t.Add(at); q.t.Add(at + 1); q.t.Add(at + 2); q.t.Add(at); q.t.Add(at + 2); q.t.Add(at + 3); } else { q.t.Add(at); q.t.Add(at + 1); q.t.Add(at + 3); q.t.Add(at + 1); q.t.Add(at + 2); q.t.Add(at + 3); } }
        foreach (var s in solids)
        {
            if (s.door || s.hi.y - s.lo.y < 0.08f) continue; float mx = (s.lo.x + s.hi.x) * 0.5f, mz = (s.lo.z + s.hi.z) * 0.5f, w = s.hi.x - s.lo.x, d = s.hi.z - s.lo.z, y = float.NaN; if (s.wall && Mathf.Min(w, d) > 0.6f) continue; Vector2 m = new Vector2(mx, mz); foreach (var (r, gy) in grounds) if (Mathf.Abs(gy - s.lo.y) < 0.06f && mx > r.xMin - 0.3f && mx < r.xMax + 0.3f && mz > r.yMin - 0.3f && mz < r.yMax + 0.3f) { y = gy; break; } if (float.IsNaN(y)) continue;
            y += 0.019f; float e = s.wall ? 0.30f : Mathf.Clamp((s.hi.y - s.lo.y) * 0.28f, 0.05f, 0.24f), k = s.wall ? 0.30f : 0.55f, X0 = s.lo.x, X1 = s.hi.x, Z0 = s.lo.z, Z1 = s.hi.z;
            if (!s.wall) Patch(X0, Z0, X1, Z1, y, 1f, 1f, 1f, 1f, k); if (!s.wall || w > d) { Patch(X0, Z1, X1, Z1 + e, y, 1f, 0f, 0f, 1f, k); Patch(X0, Z0 - e, X1, Z0, y, 0f, 1f, 1f, 0f, k); } if (!s.wall || d >= w) { Patch(X1, Z0, X1 + e, Z1, y, 1f, 1f, 0f, 0f, k); Patch(X0 - e, Z0, X0, Z1, y, 0f, 0f, 1f, 1f, k); }
            if (s.wall) continue; Patch(X1, Z1, X1 + e, Z1 + e, y, 1f, 0f, 0f, 0f, k); Patch(X0 - e, Z1, X0, Z1 + e, y, 0f, 0f, 0f, 1f, k); Patch(X0 - e, Z0 - e, X0, Z0, y, 0f, 0f, 1f, 0f, k); Patch(X1, Z0 - e, X1 + e, Z0, y, 0f, 1f, 0f, 0f, k);
        }
    }

    // ---------- a bench for building single things (food, targets) around their own middle ----------
    public static Shell Bench() { Bare(); return new Shell(); }
    // the finished parts, one mesh for each kind of material; 'loose': lit by the lamps and the sun like people are, not by the room's own light
    public Transform Emit(string name, Transform parent, bool shadows = true, int objLayer = 0)
    {
        var t = new GameObject(name).transform; t.SetParent(parent, false); t.gameObject.layer = objLayer; for (int i = 0; i < LAYERS; i++) { if (mb[i].Count == 0) continue; var m = City.ToMesh(mb[i], name + " " + i, false); var g = GameKit.Render(t, "part " + i, m, Interiors.Loose(i), shadows && i != PANE && i != SHADE); g.layer = objLayer; } return t;
    }
    // the same without objects, to be used many times
    public List<(Mesh m, int layer)> Meshes(string name) { var o = new List<(Mesh, int)>(); for (int i = 0; i < LAYERS; i++) if (mb[i].Count > 0) o.Add((City.ToMesh(mb[i], name + " " + i, false), i)); return o; }
}
