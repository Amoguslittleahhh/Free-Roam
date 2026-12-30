using System.Collections.Generic;
using UnityEngine;

// Building things of painted metal: like GameKit.MB, but the colour goes into the mesh (CityArt.Paint: one material for everything), so a whole bus or train car is one draw.
public partial class Kit
{
    public readonly GameKit.MB mb = new GameKit.MB(); Vector2 code; int from; public Matrix4x4 at = Matrix4x4.identity;
    public Kit Of(Color c, float gloss = 0.74f) { Code(); code = CityArt.Code(c, gloss); return this; }
    // what has been added since the last colour gets it (called by itself)
    void Code() { for (int i = from; i < mb.uv.Count; i++) mb.uv[i] = code; from = mb.uv.Count; }
    public Kit Box(float x0, float y0, float z0, float x1, float y1, float z1, bool bottom = true) { mb.Box(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), 1f, 1f, true, bottom, 0f, at); return this; }
    // a round bar or a cone, seen from outside (the one in GameKit.MB shows its inside: its sides are wound the other way round)
    public Kit Rod(Vector3 a, Vector3 b, float r, int seg = 8, bool caps = true) => Cone(a, b, r, r, seg, caps);
    public Kit Cone(Vector3 a, Vector3 b, float ra, float rb, int seg = 8, bool caps = true)
    {
        a = at.MultiplyPoint3x4(a); b = at.MultiplyPoint3x4(b); Vector3 ax = (b - a).normalized, p = Vector3.Cross(ax, Mathf.Abs(ax.y) < 0.9f ? Vector3.up : Vector3.right).normalized, q = Vector3.Cross(ax, p); float slope = (ra - rb) / Mathf.Max((b - a).magnitude, 1e-4f); int n = mb.v.Count;
        for (int i = 0; i <= seg; i++) { float t = i / (float)seg * Mathf.PI * 2f; Vector3 d = p * Mathf.Cos(t) + q * Mathf.Sin(t), nr = (d + ax * slope).normalized; mb.v.Add(a + d * ra); mb.n.Add(nr); mb.uv.Add(Vector2.zero); mb.v.Add(b + d * rb); mb.n.Add(nr); mb.uv.Add(Vector2.zero); }
        for (int i = 0; i < seg; i++) { int k = n + i * 2; mb.t.Add(k); mb.t.Add(k + 3); mb.t.Add(k + 1); mb.t.Add(k); mb.t.Add(k + 2); mb.t.Add(k + 3); }
        if (!caps) return this; for (int e = 0; e < 2; e++)
        {
            float r = e == 0 ? ra : rb; if (r < 1e-4f) continue; Vector3 c = e == 0 ? a : b, nn = e == 0 ? -ax : ax; int m = mb.v.Count; for (int i = 0; i < seg; i++) { float t = i / (float)seg * Mathf.PI * 2f; mb.v.Add(c + (p * Mathf.Cos(t) + q * Mathf.Sin(t)) * r); mb.n.Add(nn); mb.uv.Add(Vector2.zero); }
            for (int i = 1; i < seg - 1; i++) { mb.t.Add(m); if (e == 0) { mb.t.Add(m + i + 1); mb.t.Add(m + i); } else { mb.t.Add(m + i); mb.t.Add(m + i + 1); } }
        }
        return this;
    }
    // four corners as somebody in front of it sees them: bottom left, top left, top right, bottom right
    public Kit Face(Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br) { Face(mb, at.MultiplyPoint3x4(bl), at.MultiplyPoint3x4(tl), at.MultiplyPoint3x4(tr), at.MultiplyPoint3x4(br)); return this; }
    // (the direction comes from the diagonals: two corners may be the same point, as in the triangles of a roof)
    public static void Face(GameKit.MB m, Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br) => m.Quad(bl, tl, tr, br, Vector3.Cross(tr - bl, br - tl).normalized, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
    public static void Both(GameKit.MB m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Face(m, a, b, c, d); Face(m, d, c, b, a); }   // a pane: seen from both sides
    // The skin of a vehicle: an outline seen from above (x, z, with its outward normals), swept up along a profile of (how far in from the outline, height). Rounded wherever both are.
    public Kit Skin(List<Vector4> ring, int a, int b, params Vector2[] prof)
    {
        int n = prof.Length, start = mb.v.Count; for (int k = a; k <= b; k++)
            for (int m = 0; m < n; m++)
            {
                Vector2 t = (m > 0 ? (prof[m] - prof[m - 1]).normalized : Vector2.zero) + (m < n - 1 ? (prof[m + 1] - prof[m]).normalized : Vector2.zero); var r = ring[k]; Vector3 nr = new Vector3(r.z * t.y, t.x, r.w * t.y).normalized;
                mb.v.Add(at.MultiplyPoint3x4(new Vector3(r.x - r.z * prof[m].x, prof[m].y, r.y - r.w * prof[m].x))); mb.n.Add(at.MultiplyVector(nr)); mb.uv.Add(Vector2.zero);
            }
        for (int k = 0; k < b - a; k++) for (int m = 0; m < n - 1; m++) { int i = start + k * n + m, j = i + n; mb.t.Add(i); mb.t.Add(i + 1); mb.t.Add(j + 1); mb.t.Add(i); mb.t.Add(j + 1); mb.t.Add(j); }
        return this;
    }
    // the outline of a long body with rounded corners, starting at the back of the right side and going round by the front (seen from outside the next point is always to the right). Returns with it where the front begins and ends, and the back.
    public static List<Vector4> Outline(float hw, float hl, float r, int seg)
    {
        var l = new List<Vector4>(); void Corner(float cx, float cz, float a0) { for (int i = 0; i <= seg; i++) { float a = (a0 + 90f * i / seg) * Mathf.Deg2Rad; float c = Mathf.Cos(a), s = Mathf.Sin(a); l.Add(new Vector4(cx + c * r, cz + s * r, c, s)); } }
        Corner(hw - r, -hl + r, -90f); Corner(hw - r, hl - r, 0f); Corner(-hw + r, hl - r, 90f); Corner(-hw + r, -hl + r, 180f); l.Add(l[0]); return l;
    }
    public int Count { get { return mb.v.Count; } }
    public Mesh ToMesh(string name) { Code(); return Plain(mb, name); }
    public static Mesh Plain(GameKit.MB mb, string name)
    {
        var m = new Mesh { name = name }; if (mb.v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(mb.v); m.SetNormals(mb.Normals); m.SetUVs(0, mb.uv); m.SetTriangles(mb.t, 0); m.RecalculateBounds(); return m;
    }
    public MeshRenderer Emit(Transform parent, string name, List<Object> owned, bool shadows = true) { if (Count == 0) return null; var m = ToMesh(name); owned?.Add(m); return GameKit.Render(parent, name, m, CityArt.Paint(), shadows).GetComponent<MeshRenderer>(); }
    // the panes of a vehicle far away: dark, with nothing behind them
    public static MeshRenderer DarkGlass(GameKit.MB panes, Transform parent, Color c, List<Object> owned)
    {
        var k = new Kit(); k.Of(c, 0.93f); for (int i = 0; i < panes.v.Count; i += 4) k.mb.Quad(panes.v[i], panes.v[i + 1], panes.v[i + 2], panes.v[i + 3], panes.n[i], Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); return k.Emit(parent, "dark glass", owned, false);
    }
    public static MeshRenderer Emit(GameKit.MB mb, Transform parent, string name, Material mat, List<Object> owned, bool shadows = false) { if (mb.Count == 0) return null; var m = Plain(mb, name); owned?.Add(m); return GameKit.Render(parent, name, m, mat, shadows).GetComponent<MeshRenderer>(); }

    // ---------- materials shared by buses, trains and stations ----------
    static Material glass, led, glow; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { glass = led = glow = null; }
    public static Material Glass { get { if (!glass) { glass = GameKit.Transparent(new Color(0.10f, 0.14f, 0.15f, 0.34f), 0.96f); glass.name = "tinted glass"; } return glass; } }
    public static Material Led { get { if (!led) { var tx = Resources.Load<Texture2D>("Art/letters"); led = GameKit.Glow(new Color(0.5f, 0.5f, 0.5f), new Color(1f, 0.60f, 0.14f) * 1.5f, tx, tx); led.name = "led"; led.SetFloat("_Smoothness", 0.4f); } return led; } }   // amber letters on a dark board, readable by day and night
    public static Material Light { get { if (!glow) { glow = GameKit.Glow(new Color(0.9f, 0.9f, 0.88f), new Color(1f, 0.97f, 0.9f) * 1.3f); glow.name = "tube light"; } return glow; } }

    public static readonly Color Dark = new Color(0.07f, 0.075f, 0.08f), Rubber = new Color(0.04f, 0.04f, 0.045f), Steel = new Color(0.62f, 0.64f, 0.65f), Cream = new Color(0.86f, 0.86f, 0.83f), Grey = new Color(0.36f, 0.38f, 0.40f), Yellow = new Color(0.93f, 0.70f, 0.06f), White = new Color(0.93f, 0.94f, 0.93f);

    // a seat for one, facing +z (or turned): cushion, back and its frame
    public void Seat(float x, float y, float z, float turn, Color c, float w = 0.38f)
    {
        var was = at; at = was * Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0f, turn, 0f), Vector3.one); float h = w * 0.5f;
        Of(c).Box(-h, 0.38f, -0.20f, h, 0.45f, 0.22f); at *= Matrix4x4.TRS(new Vector3(0f, 0.42f, -0.20f), Quaternion.Euler(-9f, 0f, 0f), Vector3.one); Box(-h, 0f, -0.05f, h, 0.58f, 0.01f); Of(Yellow).Box(-h, 0.58f, -0.045f, h, 0.61f, 0.005f);
        at = was * Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0f, turn, 0f), Vector3.one); Of(Grey).Box(-h * 0.7f, 0f, -0.12f, h * 0.7f, 0.38f, 0.02f, false); at = was;
    }
}

// The body of a city bus, single- or double-decked, 12 m long: shell with round corners, glass one can see through from both sides, two double doors on the kerb side, wheels, lamps, signs, and an inside with seats, poles, a driver's cab and (in the tall one) stairs to the upper deck.
public class BusModel : MonoBehaviour
{
    public const float DOOR_Z = 4.62f, DOOR2_Z = 0f, FLOOR = 0.36f, UPPER = 2.34f, ZB = 1.9f, ZT = -0.3f; const float HW = 1.25f, HL = 6f, IN = 1.18f, DW = 0.62f;
    public bool tall; public Transform[] pivots = new Transform[4], spins = new Transform[4]; public readonly List<Vector3> seats = new List<Vector3>();   // seats: places for passengers (hip height comes from the seat)
    MeshRenderer shell, inside, panes, dark, lights, sign, lampsH, lampsT; readonly Transform[] leaf = new Transform[4]; float open; bool wantOpen; int shown = -1; Vehicle v; float sag; List<Object> owned; readonly List<Collider> inner = new List<Collider>(); readonly List<Renderer> crew = new List<Renderer>();
    public bool DoorsOpen => open > 0.95f; public bool DoorsShut => open < 0.02f; public Bounds Room;   // Room: where a passenger can stand (his feet), in the bus's own space

    public static BusModel Build(Vehicle v, float sag, PhysicsMaterial pm, out Material head, out Material tail, List<Object> owned)
    {
        using var span = Hitch.Span("new bus"); var b = v.gameObject.AddComponent<BusModel>(); b.v = v; b.sag = sag; b.owned = owned; b.tall = v.type == Vehicle.Type.BusTall; b.Make(v.paint, pm); head = GameKit.Glow(new Color(0.9f, 0.9f, 0.9f), Color.black); tail = GameKit.Glow(new Color(0.5f, 0.02f, 0.02f), Color.black); owned.Add(head); owned.Add(tail); b.Lamps(head, tail); return b;
    }

    Transform body;
    void Make(Color paint, PhysicsMaterial pm)
    {
        body = new GameObject("body").transform; body.SetParent(transform, false); body.localPosition = new Vector3(0f, sag, 0f);
        float H = tall ? 4.38f : 3.0f, B = 1.0f, T = tall ? 2.02f : 2.36f; float B2 = 2.92f, T2 = 3.86f;   // belt line and top of the windows; the same of the upper deck
        float zf = v.S.wheelbase * 0.5f + v.S.hubShift, zr = -v.S.wheelbase * 0.5f + v.S.hubShift, ar = v.S.r + 0.08f; var ring = Kit.Outline(HW, HL, 0.36f, 5);   // ring: 0..5 back right corner, 6..11 front right, 12..17 front left, 18..23 back left, 24 = 0
        var k = new Kit(); var gl = new GameKit.MB(); Color white = Kit.White, mask = Kit.Dark;
        Vector2 P(float d, float y) => new Vector2(d, y); Vector2[] skirt = { P(0.05f, 0.27f), P(0f, 0.36f), P(0f, B) }, roof = { P(0f, tall ? T2 : T), P(0f, H - 0.28f), P(0.04f, H - 0.14f), P(0.15f, H - 0.05f), P(0.35f, H - 0.01f) };
        // ---- lower panels: left and right side with their wheel arches and doors, front and back
        void Side(int s)
        {   // from the back to the front; s = 1 right, -1 left
            void Panel(float z0, float z1, float y0, float y1, Color col) { k.Of(col); if (s > 0) k.Face(new Vector3(HW, y0, z0), new Vector3(HW, y1, z0), new Vector3(HW, y1, z1), new Vector3(HW, y0, z1)); else k.Face(new Vector3(-HW, y0, z1), new Vector3(-HW, y1, z1), new Vector3(-HW, y1, z0), new Vector3(-HW, y0, z0)); }
            float end = HL - 0.36f; void Plain(float a, float b)
            {
                if (b - a < 0.01f) return; Panel(a, b, 0.36f, 0.62f, white); Panel(a, b, 0.62f, B, paint); k.Of(mask); if (s > 0) k.Face(new Vector3(HW - 0.05f, 0.27f, a), new Vector3(HW, 0.36f, a), new Vector3(HW, 0.36f, b), new Vector3(HW - 0.05f, 0.27f, b)); else k.Face(new Vector3(-HW + 0.05f, 0.27f, b), new Vector3(-HW, 0.36f, b), new Vector3(-HW, 0.36f, a), new Vector3(-HW + 0.05f, 0.27f, a));
            }
            void Arch(float z)
            {
                const int N = 10; float Y(float a) => v.S.r + Mathf.Sin(a) * ar; float Z(float a) => z - Mathf.Cos(a) * ar;
                for (int i = 0; i < N; i++)
                {
                    float a0 = Mathf.PI * i / N, a1 = Mathf.PI * (i + 1) / N, x = s * HW, xi = s * (HW - 0.42f); k.Of(paint); float y0 = Y(a0), y1 = Y(a1), z0 = Z(a0), z1 = Z(a1);
                    if (s > 0) k.Face(new Vector3(x, y0, z0), new Vector3(x, B + 0.1f, z0), new Vector3(x, B + 0.1f, z1), new Vector3(x, y1, z1)); else k.Face(new Vector3(x, y1, z1), new Vector3(x, B + 0.1f, z1), new Vector3(x, B + 0.1f, z0), new Vector3(x, y0, z0));
                    k.Of(Kit.Rubber); if (s > 0) k.Face(new Vector3(xi, y0, z0), new Vector3(x, y0, z0), new Vector3(x, y1, z1), new Vector3(xi, y1, z1)); else k.Face(new Vector3(x, y0, z0), new Vector3(xi, y0, z0), new Vector3(xi, y1, z1), new Vector3(x, y1, z1));
                }
                k.Of(Kit.Rubber); if (s > 0) k.Face(new Vector3(HW - 0.42f, 0.2f, z - ar), new Vector3(HW - 0.42f, B, z - ar), new Vector3(HW - 0.42f, B, z + ar), new Vector3(HW - 0.42f, 0.2f, z + ar)); else k.Face(new Vector3(-HW + 0.42f, 0.2f, z + ar), new Vector3(-HW + 0.42f, B, z + ar), new Vector3(-HW + 0.42f, B, z - ar), new Vector3(-HW + 0.42f, 0.2f, z - ar));
            }
            float d1 = DOOR_Z - DW, d2 = DOOR_Z + DW, e1 = DOOR2_Z - DW, e2 = DOOR2_Z + DW;
            Plain(-end, zr - ar); Arch(zr); if (s > 0) Plain(zr + ar, zf - ar); else { Plain(zr + ar, e1); Plain(e2, zf - ar); } Arch(zf); if (s > 0) Plain(zf + ar, end); else { Plain(zf + ar, d1); Plain(d2, end); }
            // ---- windows: panes between dark posts, above and below them the body
            void Band(float y0, float y1, bool doors)
            {
                var posts = new List<float> { -end, -4.25f, -2.85f, -1.45f, doors ? e1 : 0f, doors ? e2 : 1.4f, 2.35f, doors ? d1 : 3.75f, doors ? d2 : 4.9f, end };
                for (int i = 0; i < posts.Count - 1; i++)
                {
                    float a = posts[i], b = posts[i + 1]; if (doors && (i == 4 || i == 7)) continue; if (b - a < 0.05f) continue; Pane(gl, s, HW - 0.018f, a + 0.05f, b - 0.05f, y0 + 0.02f, y1 - 0.02f);
                }
                foreach (float z in posts) { if (z <= -end || z >= end) continue; k.Of(mask).Box(s > 0 ? IN : -HW, y0, z - 0.05f, s > 0 ? HW : -IN, y1, z + 0.05f, false); }
            }
            if (tall) { Band(B, T, s < 0); Panel(-end, end, T, B2, paint); Band(B2, T2, false); } else Band(B, T, s < 0);
            if (s < 0) foreach (float z in new[] { DOOR_Z, DOOR2_Z }) { k.Of(mask).Box(-HW, T - 0.12f, z - DW, -IN + 0.06f, T, z + DW); }
        }
        Side(1); Side(-1);
        // ---- ends: front (ring 6..17) and back (18..23, 0..5)
        k.Of(mask).Skin(ring, 6, 17, P(0.05f, 0.27f), P(0f, 0.36f), P(0f, 0.50f)); k.Of(paint).Skin(ring, 6, 17, P(0f, 0.50f), P(0f, B - 0.05f)); GlassSkin(gl, ring, 6, 17, B - 0.05f, T + 0.04f); k.Of(mask).Skin(ring, 6, 17, P(0f, T + 0.04f), P(0f, tall ? 2.36f : H - 0.28f));
        k.Of(paint).Skin(ring, 18, 24, skirt); k.Of(paint).Skin(ring, 0, 5, skirt); if (!tall) { GlassSkin(gl, ring, 18, 24, 1.55f, T); GlassSkin(gl, ring, 0, 5, 1.55f, T); k.Of(paint).Skin(ring, 18, 24, P(0f, B), P(0f, 1.55f)); k.Of(paint).Skin(ring, 0, 5, P(0f, B), P(0f, 1.55f)); }
        else
        {
            k.Of(paint).Skin(ring, 18, 24, P(0f, B), P(0f, B2)); k.Of(paint).Skin(ring, 0, 5, P(0f, B), P(0f, B2)); GlassSkin(gl, ring, 18, 24, B2, T2); GlassSkin(gl, ring, 0, 5, B2, T2); k.Of(paint).Skin(ring, 6, 17, P(0f, 2.36f), P(0f, B2 - 0.12f)); GlassSkin(gl, ring, 6, 17, B2 - 0.12f, T2);
        }
        // (the outline runs over the sides, too: the roof's edge goes all the way round)
        k.Of(white).Skin(ring, 0, 24, roof); float ry = H - 0.01f; { int a = k.mb.v.Count; k.mb.v.Add(new Vector3(0f, H, 0f)); k.mb.n.Add(Vector3.up); k.mb.uv.Add(Vector2.zero); for (int i = 0; i <= 24; i++) { var r = ring[i]; k.mb.v.Add(new Vector3(r.x - r.z * 0.35f, ry, r.y - r.w * 0.35f)); k.mb.n.Add(Vector3.up); k.mb.uv.Add(Vector2.zero); } for (int i = 0; i < 24; i++) { k.mb.t.Add(a); k.mb.t.Add(a + 2 + i); k.mb.t.Add(a + 1 + i); } }
        k.Of(Kit.Cream).Box(-0.7f, H - 0.02f, -3.4f, 0.7f, H + 0.17f, -0.6f, false); k.Of(Kit.Grey).Box(-0.55f, H + 0.17f, -3.1f, 0.55f, H + 0.19f, -0.9f, false);   // the air conditioner
        k.Of(Kit.Rubber); k.Face(new Vector3(-HW, 0.27f, HL - 0.4f), new Vector3(-HW, 0.27f, -HL + 0.4f), new Vector3(HW, 0.27f, -HL + 0.4f), new Vector3(HW, 0.27f, HL - 0.4f));   // underside
        for (int s = -1; s <= 1; s += 2) { k.Of(Kit.Dark).Rod(new Vector3(s * 1.18f, T + 0.16f, HL - 0.22f), new Vector3(s * 1.42f, T + 0.10f, HL + 0.16f), 0.022f, 6); k.Box(s * 1.42f - 0.11f, T - 0.32f, HL + 0.12f, s * 1.42f + 0.11f, T + 0.10f, HL + 0.20f); }   // mirrors
        k.Of(Kit.Dark).Box(-0.05f, B - 0.03f, HL + 0.0f, 0.75f, B, HL + 0.03f); k.Rod(new Vector3(0.1f, B, HL + 0.02f), new Vector3(0.7f, B + 0.45f, HL + 0.02f), 0.012f, 4); k.Rod(new Vector3(-0.8f, B, HL + 0.02f), new Vector3(-0.2f, B + 0.45f, HL + 0.02f), 0.012f, 4);   // wipers
        k.Of(Kit.White).Box(-0.26f, 0.40f, HL - 0.01f, 0.26f, 0.51f, HL + 0.012f); k.Of(new Color(0.95f, 0.8f, 0.1f)).Box(-0.26f, 0.56f, -HL - 0.012f, 0.26f, 0.67f, -HL + 0.01f);   // plates
        k.Of(Kit.Grey); for (int i = 0; i < 6; i++) k.Box(-0.85f, 0.78f + i * 0.055f, -HL - 0.012f, 0.85f, 0.80f + i * 0.055f, -HL + 0.01f);   // engine grille
        shell = k.Emit(body, "shell", owned);
        panes = Kit.Emit(gl, body, "glass", Kit.Glass, owned); dark = Kit.DarkGlass(gl, body, new Color(0.05f, 0.065f, 0.075f), owned);
        Doors(paint, T); Inside(T, B, H, B2, T2, zf, zr, ar); Wheels(zf, zr); Solids(H, pm);
        Room = new Bounds(); Room.SetMinMax(new Vector3(-IN + 0.3f, sag + FLOOR - 0.05f, -HL + 1.0f), new Vector3(IN - 0.3f, sag + (tall ? UPPER + 0.5f : FLOOR + 0.6f), HL - 0.75f)); PaintDoors(); Show(0f, false, null);
    }
    static void Pane(GameKit.MB g, int s, float x, float z0, float z1, float y0, float y1)
    {   // one pane, seen from outside and from inside
        Vector3 a = new Vector3(s * x, y0, z0), b = new Vector3(s * x, y1, z0), c = new Vector3(s * x, y1, z1), d = new Vector3(s * x, y0, z1); if (s > 0) { Kit.Both(g, a, b, c, d); } else { Kit.Both(g, d, c, b, a); }
    }
    static void GlassSkin(GameKit.MB g, List<Vector4> ring, int a, int b, float y0, float y1)
    { for (int i = a; i < b; i++) { Vector4 p = ring[i], q = ring[i + 1]; Vector3 A = new Vector3(p.x, y0, p.y), B = new Vector3(p.x, y1, p.y), C = new Vector3(q.x, y1, q.y), D = new Vector3(q.x, y0, q.y); Kit.Both(g, A, B, C, D); } }

    // two doors of two leaves each: glass in a dark frame, they swing out a hand's breadth and slide apart
    void Doors(Color paint, float T)
    {
        for (int d = 0; d < 2; d++) for (int i = 0; i < 2; i++)
            {
                var t = new GameObject("door").transform; t.SetParent(body, false); leaf[d * 2 + i] = t; var k = new Kit(); var g = new GameKit.MB(); float w = DW - 0.01f, a = i == 0 ? -w : 0.008f, b = i == 0 ? -0.008f : w, y0 = FLOOR - 0.04f, y1 = T - 0.13f; const float X = -HW + 0.02f, D = 0.035f;
                k.Of(Kit.Dark).Box(X, y0, a, X + D, y0 + 0.12f, b); k.Box(X, y1 - 0.07f, a, X + D, y1, b); k.Box(X, y0 + 0.12f, a, X + D, y1 - 0.07f, a + 0.05f, false); k.Box(X, y0 + 0.12f, b - 0.05f, X + D, y1 - 0.07f, b, false); k.Of(Kit.Yellow).Rod(new Vector3(X + D + 0.03f, 0.95f, i == 0 ? b - 0.09f : a + 0.09f), new Vector3(X + D + 0.03f, 1.75f, i == 0 ? b - 0.09f : a + 0.09f), 0.014f, 6);
                Pane(g, -1, -(X + D * 0.5f), a + 0.05f, b - 0.05f, y0 + 0.12f, y1 - 0.07f); k.Emit(t, "door frame", owned); Kit.Emit(g, t, "door glass", Kit.Glass, owned);
            }
    }
    public void Doors(bool openThem) { if (openThem == wantOpen) return; wantOpen = openThem; if ((transform.position - (GameKit.Cam ? GameKit.Cam.transform.position : transform.position)).sqrMagnitude < 40f * 40f) Synth.At(Synth.Rack(), transform.TransformPoint(-HW, 1f, DOOR_Z), 0.35f, 0.45f, 3f, 40f); }
    void PaintDoors()
    {
        float o = Mathf.SmoothStep(0f, 1f, open), away = Mathf.SmoothStep(0f, 1f, open * 3f) * 0.07f; for (int i = 0; i < 4; i++) leaf[i].localPosition = new Vector3(-away, 0f, (i < 2 ? DOOR_Z : DOOR2_Z) + (i % 2 == 0 ? -1f : 1f) * o * (DW - 0.06f));
    }
    void Update() { float to = wantOpen ? 1f : 0f; if (open == to) return; open = Mathf.MoveTowards(open, to, Time.deltaTime / 1.3f); PaintDoors(); }

    void Inside(float T, float B, float H, float B2, float T2, float zf, float zr, float ar)
    {
        var k = new Kit(); var lit = new GameKit.MB(); Color wall = Kit.Cream, floor = new Color(0.24f, 0.26f, 0.29f), seat = new Color(0.10f, 0.30f, 0.42f), seat2 = new Color(0.72f, 0.26f, 0.10f); float end = HL - 0.36f, C = tall ? 2.24f : 2.52f, F = FLOOR;
        void Up(float x0, float z0, float x1, float z1, float y) => k.Face(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0)); void Down(float x0, float z0, float x1, float z1, float y) => k.Face(new Vector3(x0, y, z1), new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1));
        void In(int s, float z0, float z1, float y0, float y1) { if (s > 0) k.Face(new Vector3(IN, y0, z1), new Vector3(IN, y1, z1), new Vector3(IN, y1, z0), new Vector3(IN, y0, z0)); else k.Face(new Vector3(-IN, y0, z0), new Vector3(-IN, y1, z0), new Vector3(-IN, y1, z1), new Vector3(-IN, y0, z1)); }
        void Sill(int s, float z0, float z1, float y, bool up) { float a = s > 0 ? IN : -HW, b = s > 0 ? HW : -IN; if (up) Up(a, z0, b, z1, y); else Down(a, z0, b, z1, y); }
        k.Of(floor); Up(-HW + 0.03f, -HL + 0.1f, HW - 0.03f, HL - 0.1f, F); k.Of(Kit.Yellow); foreach (float z in new[] { DOOR_Z, DOOR2_Z }) Up(-HW + 0.03f, z - DW, -HW + 0.14f, z + DW, F + 0.004f);
        for (int s = -1; s <= 1; s += 2)
        {
            k.Of(wall); if (s > 0) In(1, -end, end, F, B); else { In(-1, -end, DOOR2_Z - DW, F, B); In(-1, DOOR2_Z + DW, DOOR_Z - DW, F, B); In(-1, DOOR_Z + DW, end, F, B); } Sill(s, -end, end, tall ? B : B, true); In(s, -end, end, T, C); Sill(s, -end, end, T, false);
            foreach (float z in new[] { zf, zr }) k.Of(wall).Box(s > 0 ? HW - 0.50f : -IN, F, z - ar - 0.03f, s > 0 ? IN : -HW + 0.50f, 1.12f, z + ar + 0.03f, false);   // wheel boxes
            if (tall) { k.Of(wall); In(s, -end, end, UPPER, B2); Sill(s, -end, end, B2, true); In(s, -end, end, T2, H - 0.12f); Sill(s, -end, end, T2, false); }
        }
        k.Of(wall); if (tall) { Down(-HW, -HL + 0.1f, 0.50f, HL - 0.1f, C); Down(0.50f, -HL + 0.1f, HW, ZT, C); Down(0.50f, ZB, HW, HL - 0.1f, C); } else Down(-HW, -HL + 0.1f, HW, HL - 0.1f, C);
        // lights along the ceiling
        void Tube(float y, float z0, float z1) { for (int s = -1; s <= 1; s += 2) { float x = s * 0.62f; if (s > 0 && tall && y < 3f) { Kit.Face(lit, new Vector3(x - 0.07f, y, z1), new Vector3(x - 0.07f, y, ZB + 0.05f), new Vector3(x + 0.07f, y, ZB + 0.05f), new Vector3(x + 0.07f, y, z1)); Kit.Face(lit, new Vector3(x - 0.07f, y, ZT - 0.05f), new Vector3(x - 0.07f, y, z0), new Vector3(x + 0.07f, y, z0), new Vector3(x + 0.07f, y, ZT - 0.05f)); } else Kit.Face(lit, new Vector3(x - 0.07f, y, z1), new Vector3(x - 0.07f, y, z0), new Vector3(x + 0.07f, y, z0), new Vector3(x + 0.07f, y, z1)); } }
        Tube(C - 0.006f, -5.2f, 3.6f);
        // seats: pairs on both sides of an aisle 84 cm wide, five across at the back on a step
        void Row(int s, float y, float z, Color c) { for (int i = 0; i < 2; i++) { float x = s * (0.61f + i * 0.39f); k.Seat(x, y, z, 0f, c); seats.Add(new Vector3(x, y + 0.45f, z)); } }
        foreach (float z in tall ? new[] { -1.0f, -1.7f, -3.55f, -4.2f } : new[] { 1.95f, 1.15f, 0.35f, -0.45f, -1.25f, -3.55f, -4.2f }) Row(1, F, z, z > 1f ? seat2 : seat); foreach (float z in new[] { 1.95f, 1.2f, -1.25f, -3.55f, -4.2f }) Row(-1, F, z, z > 1f ? seat2 : seat);
        k.Of(floor).Box(-IN, F, -HL + 0.1f, IN, F + 0.30f, -4.85f, false); for (int i = 0; i < 5; i++) { float x = -0.92f + i * 0.46f; k.Seat(x, F + 0.30f, -5.30f, 0f, seat, 0.42f); seats.Add(new Vector3(x, F + 0.75f, -5.30f)); }
        // poles and rails
        k.Of(Kit.Yellow); foreach (float z in new[] { 3.85f, 0.75f, -0.75f, -2.3f }) for (int s = -1; s <= 1; s += 2) { if (s > 0 && z > 0f) continue; k.Rod(new Vector3(s * 0.44f, F, z), new Vector3(s * 0.44f, C, z), 0.017f, 7, false); } for (int s = -1; s <= 1; s += 2) k.Rod(new Vector3(s * 0.46f, C - 0.38f, s > 0 && tall ? ZT : 3.6f), new Vector3(s * 0.46f, C - 0.38f, -4.7f), 0.015f, 6);
        // the driver's place: partition, dashboard, seat, wheel; the card reader by the door
        k.Of(Kit.Grey).Box(0.26f, F, 3.93f, IN, 1.45f, 3.97f); k.Of(Kit.Dark).Box(0.26f, F, 5.28f, IN, 1.02f, 5.86f, false); k.Box(-HW + 0.1f, F, 5.45f, 0.26f, 0.80f, 5.86f, false); k.Of(Kit.Grey).Box(0.24f, F, 3.97f, 0.28f, 1.05f, 5.28f); k.Seat(v.S.seatX, F + 0.24f, 4.5f, 0f, Kit.Dark, 0.46f); k.Of(Kit.Grey).Box(0.5f, F, 4.3f, 0.94f, F + 0.3f, 4.7f, false);
        { Vector3 c = v.S.wheelC; Quaternion q = Quaternion.LookRotation(new Vector3(0f, -Mathf.Sin(v.S.wheelTilt * Mathf.Deg2Rad), Mathf.Cos(v.S.wheelTilt * Mathf.Deg2Rad)), Vector3.up); k.Of(Kit.Rubber); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f, b = (i + 1) * Mathf.PI / 8f; k.Rod(c + q * new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * v.S.wheelR, c + q * new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f) * v.S.wheelR, 0.015f, 5, false); } k.Rod(c + q * new Vector3(-v.S.wheelR, 0f, 0f), c + q * new Vector3(v.S.wheelR, 0f, 0f), 0.014f, 5, false); k.Rod(c, c + q * new Vector3(0f, 0f, 0.30f), 0.03f, 6); }
        k.Of(Kit.Yellow).Rod(new Vector3(-0.30f, F, 3.86f), new Vector3(-0.30f, 1.2f, 3.86f), 0.02f, 6); k.Of(new Color(0.12f, 0.35f, 0.62f)).Box(-0.38f, 1.12f, 3.80f, -0.22f, 1.38f, 3.88f); Kit.Face(lit, new Vector3(-0.24f, 1.2f, 3.89f), new Vector3(-0.24f, 1.34f, 3.89f), new Vector3(-0.36f, 1.34f, 3.89f), new Vector3(-0.36f, 1.2f, 3.89f));
        if (tall)
        {   // stairs on the off side, going up towards the back, and the upper deck
            const int N = 10; float rise = (UPPER - F) / N, run = (ZB - ZT) / N; k.Of(Kit.Grey); for (int i = 0; i < N; i++) { float z1 = ZB - i * run, y = F + (i + 1) * rise; k.Box(0.52f, i < 2 ? F : y - 0.24f, z1 - run - 0.02f, IN, y, z1, true); } k.Of(Kit.Yellow); for (int i = 0; i < N; i++) { float z1 = ZB - i * run, y = F + (i + 1) * rise; k.Face(new Vector3(IN, y - 0.03f, z1 + 0.003f), new Vector3(IN, y + 0.002f, z1 + 0.003f), new Vector3(0.52f, y + 0.002f, z1 + 0.003f), new Vector3(0.52f, y - 0.03f, z1 + 0.003f)); }
            k.Of(floor); Up(-HW + 0.03f, -HL + 0.1f, 0.50f, HL - 0.1f, UPPER); Up(0.50f, -HL + 0.1f, HW - 0.03f, ZT, UPPER); Up(0.50f, ZB, HW - 0.03f, HL - 0.1f, UPPER); k.Of(wall).Box(0.48f, C, ZT, 0.50f, UPPER, ZB + 0.02f); k.Box(0.50f, C, ZB, IN, UPPER, ZB + 0.02f); k.Of(wall); Down(-HW, -HL + 0.1f, HW, HL - 0.1f, H - 0.13f); Tube(H - 0.136f, -5.2f, 5.0f);
            k.Of(Kit.Yellow); k.Rod(new Vector3(0.48f, UPPER, ZT + 0.05f), new Vector3(0.48f, UPPER + 0.95f, ZT + 0.05f), 0.017f, 6); k.Rod(new Vector3(0.48f, UPPER, ZB), new Vector3(0.48f, UPPER + 0.95f, ZB), 0.017f, 6); k.Rod(new Vector3(0.48f, UPPER + 0.95f, ZT + 0.05f), new Vector3(0.48f, UPPER + 0.95f, ZB), 0.017f, 6); k.Rod(new Vector3(0.48f, UPPER + 0.95f, ZB), new Vector3(IN, UPPER + 0.95f, ZB), 0.017f, 6);
            for (float z = 4.75f; z > -5.4f; z -= 0.80f) { Row(-1, UPPER, z, seat); if (z > ZB + 0.3f || z < ZT - 0.6f) Row(1, UPPER, z, seat); }
        }
        inside = k.Emit(body, "inside", owned, false); lights = Kit.Emit(lit, body, "lights", Kit.Light, owned);
    }

    void Wheels(float zf, float zr)
    {
        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2, left = i % 2 == 0; float s = left ? -1f : 1f, w = front ? 0.30f : 0.56f, r = v.S.r, x = s * v.S.track * 0.5f, out0 = s * 0.14f; pivots[i] = new GameObject("wheel").transform; pivots[i].SetParent(transform, false); pivots[i].localPosition = new Vector3(x, r + sag, front ? zf : zr); spins[i] = new GameObject("spin").transform; spins[i].SetParent(pivots[i], false);
            var k = new Kit(); k.Of(Kit.Rubber).Rod(new Vector3(out0, 0f, 0f), new Vector3(out0 - s * w, 0f, 0f), r, 22); k.Of(Kit.Steel).Rod(new Vector3(out0 + s * 0.008f, 0f, 0f), new Vector3(out0 - s * 0.05f, 0f, 0f), r * 0.60f, 16); k.Of(Kit.Grey).Rod(new Vector3(out0 + s * 0.05f, 0f, 0f), new Vector3(out0, 0f, 0f), r * 0.24f, 10); k.Of(Kit.Dark); for (int b = 0; b < 8; b++) { float a = b * Mathf.PI / 4f; Vector3 c = new Vector3(out0, Mathf.Cos(a) * r * 0.42f, Mathf.Sin(a) * r * 0.42f); k.Rod(c + Vector3.right * s * 0.03f, c, 0.018f, 5); }
            k.Emit(spins[i], "tyre", owned);
        }
    }
    void Lamps(Material head, Material tail)
    {
        var h = new GameKit.MB(); var t = new GameKit.MB(); for (int s = -1; s <= 1; s += 2)
        {
            h.Box(new Vector3(s * 0.90f - 0.17f, 0.62f, HL - 0.05f), new Vector3(s * 0.90f + 0.17f, 0.80f, HL + 0.012f)); t.Box(new Vector3(s * 0.98f - 0.08f, 0.85f, -HL - 0.012f), new Vector3(s * 0.98f + 0.08f, 1.25f, -HL + 0.05f)); if (tall) t.Box(new Vector3(s * 0.98f - 0.06f, 2.5f, -HL - 0.012f), new Vector3(s * 0.98f + 0.06f, 2.7f, -HL + 0.05f));
        }
        lampsH = Kit.Emit(h, body, "head", head, owned); lampsT = Kit.Emit(t, body, "tail", tail, owned);
    }

    // number and place on the front, beside the door and on the back
    public void Sign(string number, string to)
    {
        if (sign) { var m = sign.GetComponent<MeshFilter>().sharedMesh; owned.Remove(m); Destroy(m); Destroy(sign.gameObject); } var g = new GameKit.MB(); float T = tall ? 2.02f : 2.36f, y = tall ? 2.20f : 2.56f, H = tall ? 4.38f : 3f; string s = number + (string.IsNullOrEmpty(to) ? "" : "  " + to);
        CityArt.Write(g, s, CityArt.BLACK, new Vector3(0f, y, HL + 0.012f), Vector3.left, Vector3.forward, 0.20f, 1.7f, 1.7f); CityArt.Write(g, number, CityArt.BLACK, new Vector3(-0.62f, tall ? 2.62f : 1.35f, -HL - 0.014f), Vector3.right, Vector3.back, 0.24f, 0.75f, 0.6f); CityArt.Write(g, number, CityArt.BLACK, new Vector3(-HW - 0.012f, T + (tall ? 0.16f : 0.14f), 3.1f), Vector3.back, Vector3.left, 0.17f, 0.9f, 0.7f);
        sign = Kit.Emit(g, body, "sign", Kit.Led, owned);
    }

    // walls, floor and roof one can bump into, from inside and outside; the seats only while somebody is aboard
    void Solids(float H, PhysicsMaterial pm)
    {
        BoxCollider Box(float x0, float y0, float z0, float x1, float y1, float z1, bool seat = false) { var c = gameObject.AddComponent<BoxCollider>(); c.center = new Vector3((x0 + x1) * 0.5f, sag + (y0 + y1) * 0.5f, (z0 + z1) * 0.5f); c.size = new Vector3(x1 - x0, y1 - y0, z1 - z0); c.sharedMaterial = pm; if (seat) { c.enabled = false; inner.Add(c); } return c; }
        Box(-HW + 0.02f, 0.24f, -HL + 0.02f, HW - 0.02f, FLOOR, HL - 0.02f); Box(-HW, 0.30f, -HL, -IN, H - 0.05f, HL); Box(IN, 0.30f, -HL, HW, H - 0.05f, HL); Box(-HW, 0.30f, HL - 0.30f, HW, H - 0.05f, HL); Box(-HW, 0.30f, -HL, HW, H - 0.05f, -HL + 0.10f); Box(-HW + 0.1f, H - 0.13f, -HL + 0.1f, HW - 0.1f, H, HL - 0.1f);
        float C = tall ? 2.24f : 2.52f; if (tall) { Box(-IN, C, -HL + 0.1f, 0.50f, UPPER, HL - 0.1f, true); Box(0.50f, C, -HL + 0.1f, IN, UPPER, ZT, true); Box(0.50f, C, ZB, IN, UPPER, HL - 0.1f, true); }
        // seats as one block for each group of rows
        void Rows(int s, float y, float z0, float z1) => Box(s > 0 ? 0.42f : -IN, y, z0 - 0.28f, s > 0 ? IN : -0.42f, y + 1.0f, z1 + 0.24f, true);
        if (tall) Rows(1, FLOOR, -4.2f, -1.0f); else Rows(1, FLOOR, -4.2f, 1.95f); Box(0.42f, FLOOR, 2.70f, IN, FLOOR + 1f, 3.94f, true); Rows(-1, FLOOR, 1.2f, 3.7f); Rows(-1, FLOOR, -4.2f, -1.25f); Box(-IN, FLOOR, -HL + 0.1f, IN, FLOOR + 1.2f, -4.85f, true); Box(0.24f, FLOOR, 3.90f, IN, FLOOR + 1.6f, HL - 0.3f, true); Box(-IN, FLOOR, 5.42f, 0.24f, FLOOR + 1.6f, HL - 0.3f, true);
        if (!tall) return; Rows(-1, UPPER, -5.6f, 4.75f); Rows(1, UPPER, -5.6f, -1.65f); Rows(1, UPPER, 2.35f, 4.75f); Box(0.46f, UPPER, ZT + 0.03f, 0.50f, UPPER + 1f, ZB + 0.02f, true); Box(0.50f, UPPER, ZB, IN, UPPER + 1f, ZB + 0.04f, true); Box(0.49f, FLOOR, ZT, 0.52f, UPPER - 0.3f, ZB - 0.2f, true); Box(-IN, UPPER, HL - 0.55f, IN, UPPER + 1.0f, HL - 0.3f, true); Box(-IN, UPPER, -HL + 0.1f, IN, UPPER + 1f, -HL + 0.35f, true);
        // the stairs: a slope of 42 degrees under the steps
        var ramp = new GameObject("stairs").AddComponent<BoxCollider>(); ramp.transform.SetParent(transform, false); float up = UPPER - FLOOR, run = ZB - ZT; float len = Mathf.Sqrt(up * up + run * run); ramp.transform.localPosition = new Vector3((0.52f + IN) * 0.5f, sag + FLOOR + up * 0.5f + 0.05f, ZB - run * 0.5f); ramp.transform.localRotation = Quaternion.Euler(Mathf.Atan2(up, run) * Mathf.Rad2Deg, 0f, 0f); ramp.center = new Vector3(0f, -0.05f, 0f); ramp.size = new Vector3(IN - 0.52f, 0.10f, len); ramp.enabled = false; inner.Add(ramp);
    }
    public void Aboard(bool on) { foreach (var c in inner) if (c) c.enabled = on; Show(0f, false, v.driver); }

    // near: everything; from 45 m the inside is left out and the panes are dark; behind a building nothing at all
    public void Show(float dist, bool hidden, Human driver)
    {
        bool here = Rides.In == transform; int want = here ? 2 : hidden && dist > 80f ? 0 : dist > (shown == 1 ? 42f : 46f) ? 1 : 2; if (driver && !driver.IsPlayer) driver.Unseen = want < 2; if (want == shown) return; shown = want;
        void On(Renderer r, bool on) { if (r) r.forceRenderingOff = !on; } On(shell, want > 0); On(sign, want > 0); On(lampsH, want > 0); On(lampsT, want > 0); On(dark, want == 1); On(panes, want == 2); On(inside, want == 2); On(lights, want == 2); foreach (var l in leaf) foreach (Transform t in l) if (t.TryGetComponent<Renderer>(out var r)) On(r, want > 0);
        foreach (var s in spins) if (s) foreach (Transform t in s) if (t.TryGetComponent<Renderer>(out var r)) On(r, want > 0);
        foreach (var r in crew) if (r) r.forceRenderingOff = false; crew.Clear(); if (want < 2) foreach (var h in GetComponentsInChildren<Human>()) if (!h.IsPlayer) foreach (var r in h.GetComponentsInChildren<Renderer>()) { r.forceRenderingOff = true; crew.Add(r); }
    }
}
