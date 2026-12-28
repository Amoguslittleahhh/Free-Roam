using System.Collections.Generic;
using UnityEngine;

// Bodies for the vans and lorries of the city, built from boxes and panels: a delivery van, an ambulance on the same kind of van, a box lorry and a fire engine with a cab for six. Painted metal in one mesh (Kit), glass one can see through near by, seats, dashboard and wheel inside,
// lamps, signs, wheels in cut-out arches. The wheels, the springs and the engine are Vehicle's.
public class HeavyModel : MonoBehaviour
{
    public readonly Transform[] pivots = new Transform[4], spins = new Transform[4]; public float lampY = 0.8f; public bool Near => shown == 2;
    Transform body; MeshRenderer shell, inside, panes, dark, letters; readonly List<Renderer> small = new List<Renderer>(), crew = new List<Renderer>(); int shown = 2; Vehicle.Spec S; float sag; List<Object> owned;
    static readonly string[] firms = { "PANDAN PARCELS", "LION CITY LOGISTICS", "SAMPAN DELIVERY", "ORCHID FRESH FOODS", "KETUPAT CATERING", "TEMASEK TILES", "DURIAN EXPRESS", "GOLDEN BANYAN TRADING" };

    public static HeavyModel Build(Vehicle v, float sag, PhysicsMaterial pm, out Material head, out Material tail, out Material red, out Material blue, List<Object> owned)
    {
        using var span = Hitch.Span("new lorry"); var m = v.gameObject.AddComponent<HeavyModel>(); m.S = v.S; m.sag = sag; m.owned = owned; head = GameKit.Glow(new Color(0.9f, 0.9f, 0.88f), Color.black); tail = GameKit.Glow(new Color(0.5f, 0.02f, 0.02f), Color.black); owned.Add(head); owned.Add(tail); red = blue = null;
        bool siren = v.type == Vehicle.Type.Ambulance || v.type == Vehicle.Type.FireEngine; if (siren) { red = GameKit.Glow(new Color(0.5f, 0.05f, 0.05f), Color.black); blue = GameKit.Glow(new Color(0.05f, 0.1f, 0.5f), Color.black); owned.Add(red); owned.Add(blue); }
        m.body = new GameObject("body").transform; m.body.SetParent(v.transform, false); m.body.localPosition = new Vector3(0f, sag, 0f); if (v.type == Vehicle.Type.Ambulance || v.type == Vehicle.Type.Courier) m.Van(v.type == Vehicle.Type.Ambulance, v.paint, head, tail, red, blue); else m.Truck(v.type == Vehicle.Type.FireEngine, v.paint, head, tail, red, blue); m.Wheels(v.transform, v.type == Vehicle.Type.FireEngine || v.type == Vehicle.Type.Lorry); m.Solids(v.type, pm); return m;
    }

    // ---------- tools: everything is drawn once for the right side and once, mirrored, for the left ----------
    Kit k, n; GameKit.MB g, txt; static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    // a panel on side s: its corners in (z, y), seen from the right-hand side: bottom rear, top rear, top front, bottom front
    void Side(Kit q, int s, float x, Vector2 a, Vector2 b, Vector2 c, Vector2 d) { if (s > 0) q.Face(V(x, a.y, a.x), V(x, b.y, b.x), V(x, c.y, c.x), V(x, d.y, d.x)); else q.Face(V(-x, d.y, d.x), V(-x, c.y, c.x), V(-x, b.y, b.x), V(-x, a.y, a.x)); }
    void Side(Kit q, int s, float x, float z0, float z1, float y0, float y1) => Side(q, s, x, new Vector2(z0, y0), new Vector2(z0, y1), new Vector2(z1, y1), new Vector2(z1, y0));
    void SidePane(int s, float x, Vector2 a, Vector2 b, Vector2 c, Vector2 d) { Vector3 A = V(s * x, a.y, a.x), B = V(s * x, b.y, b.x), C = V(s * x, c.y, c.x), D = V(s * x, d.y, d.x); if (s > 0) { Kit.Face(g, A, B, C, D); Kit.Face(g, D, C, B, A); } else { Kit.Face(g, D, C, B, A); Kit.Face(g, A, B, C, D); } }
    // across the front (look = 1) or the back (-1): from (y0, z0) up to (y1, z1), w0 and w1 the half widths there
    void Across(Kit q, int look, float y0, float z0, float w0, float y1, float z1, float w1) { if (look > 0) q.Face(V(w0, y0, z0), V(w1, y1, z1), V(-w1, y1, z1), V(-w0, y0, z0)); else q.Face(V(-w0, y0, z0), V(-w1, y1, z1), V(w1, y1, z1), V(w0, y0, z0)); }
    void AcrossPane(float y0, float z0, float w0, float y1, float z1, float w1) { Vector3 A = V(w0, y0, z0), B = V(w1, y1, z1), C = V(-w1, y1, z1), D = V(-w0, y0, z0); Kit.Face(g, A, B, C, D); Kit.Face(g, D, C, B, A); }
    void Top(Kit q, float x0, float z0, float x1, float z1, float y) => q.Face(V(x0, y, z0), V(x0, y, z1), V(x1, y, z1), V(x1, y, z0));
    // the lower flank from z0 to z1 with the wheel arches cut out of it
    void Flank(int s, float x, float z0, float z1, float y0, float y1, Color c, float gloss)
    {
        float zf = S.wheelbase * 0.5f + S.hubShift, zr = -S.wheelbase * 0.5f + S.hubShift, ar = S.r + 0.07f, at = z0; foreach (float z in new[] { zr, zf })
        {
            if (z + ar < z0 || z - ar > z1) continue; k.Of(c, gloss); Side(k, s, x, at, z - ar, y0, y1); const int N = 10; for (int i = 0; i < N; i++)
            {
                float a0 = Mathf.PI * i / N, a1 = Mathf.PI * (i + 1) / N; Vector2 p = new Vector2(z - Mathf.Cos(a0) * ar, Mathf.Max(y0, S.r + Mathf.Sin(a0) * ar)), q = new Vector2(z - Mathf.Cos(a1) * ar, Mathf.Max(y0, S.r + Mathf.Sin(a1) * ar)); if (p.y < y1 && q.y < y1) { k.Of(c, gloss); Side(k, s, x, p, new Vector2(p.x, y1), new Vector2(q.x, y1), q); }
                Vector3 A = V(s * (x - 0.36f), p.y, p.x), B = V(s * x, p.y, p.x), C = V(s * x, q.y, q.x), D = V(s * (x - 0.36f), q.y, q.x); k.Of(Kit.Rubber, 0.1f); if (s > 0) k.Face(A, B, C, D); else k.Face(B, A, D, C);
            }
            k.Of(Kit.Rubber, 0.1f); Side(k, s, x - 0.36f, z - ar, z + ar, 0.25f, S.r + ar); at = z + ar;
        }
        k.Of(c, gloss); Side(k, s, x, at, z1, y0, y1);
    }
    void Mirror(int s, float x, float y, float z, float h) { k.Of(Kit.Dark, 0.4f).Rod(V(s * x, y, z), V(s * (x + 0.20f), y + 0.02f, z + 0.02f), 0.018f, 6); k.Box(s * (x + 0.20f) - 0.09f, y - h * 0.5f, z - 0.03f, s * (x + 0.20f) + 0.09f, y + h * 0.5f, z + 0.05f); }
    // seats, dashboard and wheel; floor: height of the cab's floor
    void Cab(float floor, float dashZ, float dashTop, float inner, int rows)
    {
        n.Of(new Color(0.16f, 0.17f, 0.18f), 0.2f); Top(n, -inner, S.seatZ - 0.6f - (rows - 1) * 1.05f, inner, dashZ + 0.2f, floor); float seat = S.hipY - 0.46f; for (int r = 0; r < rows; r++) foreach (float s in r == 0 ? new[] { -1f, 1f } : new[] { -1f, 0f, 1f }) { float z = S.seatZ - r * 1.05f; n.Of(new Color(0.2f, 0.21f, 0.22f), 0.2f).Box(s * S.seatX - 0.2f, floor, z - 0.2f, s * S.seatX + 0.2f, seat + 0.38f, z + 0.18f, false); n.Seat(s * S.seatX, seat, z, 0f, new Color(0.13f, 0.14f, 0.16f), 0.46f); }
        n.Of(new Color(0.10f, 0.105f, 0.11f), 0.25f).Box(-inner, dashTop - 0.34f, dashZ, inner, dashTop, dashZ + 0.42f, true); Vector3 c = S.wheelC; Quaternion q = Quaternion.LookRotation(new Vector3(0f, -Mathf.Sin(S.wheelTilt * Mathf.Deg2Rad), Mathf.Cos(S.wheelTilt * Mathf.Deg2Rad)), Vector3.up); n.Of(Kit.Rubber, 0.3f); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7f, b = (i + 1) * Mathf.PI / 7f; n.Rod(c + q * V(Mathf.Cos(a), Mathf.Sin(a), 0f) * S.wheelR, c + q * V(Mathf.Cos(b), Mathf.Sin(b), 0f) * S.wheelR, 0.014f, 5, false); } n.Rod(c + q * V(-S.wheelR, 0f, 0f), c + q * V(S.wheelR, 0f, 0f), 0.013f, 5, false); n.Rod(c, c + q * V(0f, 0f, 0.26f), 0.028f, 6);
    }
    void Finish(GameKit.MB hl, GameKit.MB tl, GameKit.MB rl, GameKit.MB bl, Material head, Material tail, Material red, Material blue)
    {
        shell = k.Emit(body, "shell", owned); inside = n.Emit(body, "inside", owned, false); panes = Kit.Emit(g, body, "glass", Kit.Glass, owned); var dk = new Kit(); dk.Of(new Color(0.045f, 0.055f, 0.065f), 0.93f); for (int i = 0; i < g.v.Count; i += 4) dk.mb.Quad(g.v[i], g.v[i + 1], g.v[i + 2], g.v[i + 3], g.n[i], Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); dark = dk.Emit(body, "dark glass", owned, false); dark.forceRenderingOff = true;
        letters = Kit.Emit(txt, body, "letters", CityArt.Letters(false), owned); small.Add(Kit.Emit(hl, body, "head", head, owned)); small.Add(Kit.Emit(tl, body, "tail", tail, owned)); if (red) { small.Add(Kit.Emit(rl, body, "bar red", red, owned)); small.Add(Kit.Emit(bl, body, "bar blue", blue, owned)); } k = n = null; g = txt = null;
    }

    // ---------- vans ----------
    void Van(bool help, Color paint, Material head, Material tail, Material red, Material blue)
    {
        k = new Kit(); n = new Kit(); g = new GameKit.MB(); txt = new GameKit.MB(); var hl = new GameKit.MB(); var tl = new GameKit.MB(); var rl = new GameKit.MB(); var bl = new GameKit.MB(); float f = S.L * 0.5f, b = -f, x = S.W * 0.5f, R = help ? S.H - 0.14f : S.H, y0 = 0.34f, HOOD = 1.02f, BELT = 1.28f, c = 0.10f, GL = 0.7f; Color trim = Kit.Dark, band = new Color(0.80f, 0.16f, 0.06f), lime = new Color(0.74f, 0.80f, 0.10f);
        float zs = f - 0.66f, zt = f - 1.52f, zd = f - 2.42f, WT = R - 0.16f; lampY = 0.80f;   // foot and top of the windscreen, rear edge of the front doors, top of the windows
        foreach (int s in new[] { -1, 1 })
        {
            Flank(s, x, b, f - 0.10f, y0, HOOD, paint, GL); k.Of(paint, GL); Side(k, s, x, b, zs, HOOD, BELT); Side(k, s, x, new Vector2(zs, HOOD), new Vector2(zs, BELT), new Vector2(f - 0.12f, HOOD + 0.01f), new Vector2(f - 0.10f, HOOD)); Side(k, s, x, b, zd, BELT, R - c); Side(k, s, x, zd, zt, WT, R - c);
            // the front window between its pillars
            k.Of(trim, 0.5f); Side(k, s, x + 0.002f, zd, zd + 0.09f, BELT, WT); Side(k, s, x, new Vector2(zs - 0.11f, BELT), new Vector2(zt - 0.09f, WT), new Vector2(zt, WT), new Vector2(zs, BELT)); SidePane(s, x - 0.012f, new Vector2(zd + 0.09f, BELT), new Vector2(zd + 0.09f, WT), new Vector2(zt - 0.09f, WT), new Vector2(zs - 0.11f, BELT));
            // edge of the roof, sills, seams of the doors, handles
            k.Of(paint, GL); { Vector3 A = V(s * x, R - c, b), B = V(s * (x - c), R, b), C = V(s * (x - c), R, zt - 0.06f), D = V(s * x, R - c, zt); if (s > 0) k.Face(A, B, C, D); else k.Face(D, C, B, A); } k.Of(trim, 0.2f); Side(k, s, x + 0.006f, b + 0.05f, f - 0.1f, y0, y0 + 0.10f); foreach (float z in new[] { zd, f - 1.02f }) Side(k, s, x + 0.003f, z - 0.007f, z + 0.007f, 0.5f, z == zd ? WT : BELT); k.Box(s * (x + 0.012f) - 0.014f, 1.12f, zd + 0.12f, s * (x + 0.012f) + 0.014f, 1.16f, zd + 0.30f); if (s < 0 || !help) { Side(k, s, x + 0.003f, zd - 1.28f, zd - 1.266f, 0.5f, R - c - 0.05f); Side(k, s, x + 0.004f, b + 0.35f, zd - 0.05f, 1.235f, 1.255f); } Mirror(s, x, BELT + 0.12f, zs - 0.16f, 0.30f);
            n.Of(new Color(0.42f, 0.43f, 0.44f), 0.15f); { float xi = x - 0.05f; if (s > 0) n.Face(V(xi, y0 + 0.1f, zs), V(xi, BELT, zs), V(xi, BELT, zd), V(xi, y0 + 0.1f, zd)); else n.Face(V(-xi, y0 + 0.1f, zd), V(-xi, BELT, zd), V(-xi, BELT, zs), V(-xi, y0 + 0.1f, zs)); }
            hl.Box(V(s * (x - 0.30f) - 0.20f, 0.70f, f - 0.10f), V(s * (x - 0.30f) + 0.20f, 0.92f, f - 0.015f)); tl.Box(V(s * (x - 0.09f) - 0.07f, 0.92f, b - 0.012f), V(s * (x - 0.09f) + 0.07f, 1.42f, b + 0.03f));
            if (help)
            {   // the livery: a broad band with a chequered edge, the word on both sides, a window with frosted glass, lights along the roof
                k.Of(band, GL); Side(k, s, x + 0.004f, b, zd, 0.98f, 1.24f); Side(k, s, x + 0.004f, zd, f - 0.14f, 0.80f, 1.0f); for (int i = 0; i < 16; i++) { float z = b + 0.02f + i * 0.215f; if (z > zd - 0.2f) break; k.Of(i % 2 == 0 ? lime : band, 0.5f); Side(k, s, x + 0.005f, z, z + 0.215f, 0.80f, 0.98f); } CityArt.Write(txt, "AMBULANCE", CityArt.WHITE, V(s * (x + 0.009f), 1.60f, (b + zd) * 0.5f - 0.1f), V(0f, 0f, s), V(s, 0f, 0f), 0.30f, 2.7f); CityArt.Write(txt, "CIVIL RESCUE", CityArt.WHITE, V(s * (x + 0.009f), 0.90f, f - 1.55f), V(0f, 0f, s), V(s, 0f, 0f), 0.09f, 1.0f); k.Of(new Color(0.62f, 0.70f, 0.72f), 0.85f); Side(k, s, x + 0.006f, zd - 1.0f, zd - 0.35f, 1.86f, 2.28f);
                (s > 0 ? rl : bl).Box(V(s * (x - 0.10f) - 0.05f, R - 0.02f, b + 0.10f), V(s * (x - 0.10f) + 0.05f, R + 0.10f, b + 0.55f));
            }
        }
        // front: bumper, grille, bonnet, windscreen; roof; back with two doors
        k.Of(trim, 0.25f); Across(k, 1, y0 - 0.02f, f - 0.06f, x - 0.02f, 0.60f, f, x - 0.02f); k.Box(-x - 0.012f, y0 - 0.02f, f - 0.25f, x + 0.012f, 0.60f, f - 0.06f); k.Of(paint, GL); Across(k, 1, 0.60f, f - 0.01f, x - 0.03f, HOOD, f - 0.10f, x - 0.03f); Across(k, 1, HOOD, f - 0.10f, x, BELT, zs, x - 0.01f); k.Of(trim, 0.4f); k.Box(-0.52f, 0.68f, f - 0.06f, 0.52f, 0.88f, f - 0.018f); for (int i = 0; i < 3; i++) k.Of(Kit.Steel, 0.6f).Box(-0.50f, 0.71f + i * 0.055f, f - 0.05f, 0.50f, 0.725f + i * 0.055f, f - 0.008f); k.Of(trim, 0.4f); Across(k, 1, BELT, zs + 0.004f, x - 0.01f, BELT + 0.05f, zs - 0.044f, x - 0.01f); AcrossPane(BELT + 0.05f, zs - 0.045f, x - 0.05f, WT, zt - 0.01f, x - 0.09f); foreach (int s in new[] { -1, 1 }) { Vector3 A = V(s * (x - 0.05f), BELT + 0.05f, zs - 0.045f), B = V(s * (x - 0.09f), WT, zt - 0.01f), C = V(s * x, WT, zt), D = V(s * x, BELT, zs); if (s > 0) k.Face(D, C, B, A); else k.Face(A, B, C, D); }
        k.Of(paint, GL); Across(k, 1, WT, zt, x, R, zt - 0.10f, x - c); Top(k, -x + c, b, x - c, zt - 0.10f, R); Across(k, -1, 0.42f, b, x, R - c, b, x); Across(k, -1, R - c, b, x, R, b, x - c); k.Of(trim, 0.3f); k.Box(-x + 0.02f, 0.32f, b - 0.07f, x - 0.02f, 0.52f, b + 0.02f); k.Box(-0.007f, 0.55f, b - 0.004f, 0.007f, R - 0.12f, b + 0.01f); k.Box(0.05f, 1.02f, b - 0.03f, 0.20f, 1.07f, b); k.Of(new Color(0.05f, 0.06f, 0.07f), 0.93f); foreach (int s in new[] { -1, 1 }) k.Box(s * 0.46f - 0.30f, 1.48f, b - 0.006f, s * 0.46f + 0.30f, WT - 0.05f, b + 0.01f); k.Of(new Color(0.95f, 0.8f, 0.1f), 0.4f).Box(-0.26f, 0.62f, b - 0.012f, 0.26f, 0.73f, b); k.Of(Kit.White, 0.4f).Box(-0.26f, 0.42f, f - 0.02f, 0.26f, 0.53f, f + 0.008f); k.Of(Kit.Rubber, 0.05f).Face(V(-x + 0.05f, y0, f - 0.3f), V(-x + 0.05f, y0, b + 0.05f), V(x - 0.05f, y0, b + 0.05f), V(x - 0.05f, y0, f - 0.3f));
        n.Of(new Color(0.42f, 0.43f, 0.44f), 0.15f).Box(-x + 0.04f, y0 + 0.1f, zd - 0.10f, x - 0.04f, R - 0.05f, zd - 0.05f, false); n.Of(new Color(0.55f, 0.56f, 0.56f), 0.1f).Face(V(-x + 0.1f, WT + 0.02f, zt), V(-x + 0.1f, WT + 0.02f, zd), V(x - 0.1f, WT + 0.02f, zd), V(x - 0.1f, WT + 0.02f, zt)); Cab(y0 + 0.12f, zs - 0.44f, BELT + 0.02f, x - 0.06f, 1);
        if (help) { k.Of(trim, 0.4f).Box(-0.78f, R, zt - 0.46f, 0.78f, R + 0.05f, zt - 0.18f); rl.Box(V(-0.76f, R + 0.05f, zt - 0.44f), V(-0.06f, R + 0.16f, zt - 0.20f)); bl.Box(V(0.06f, R + 0.05f, zt - 0.44f), V(0.76f, R + 0.16f, zt - 0.20f)); CityArt.Write(txt, "AMBULANCE", CityArt.RED, V(0f, WT + 0.075f, zt - 0.0f + 0.02f), V(-1f, 0f, 0f), V(0f, 0f, 1f), 0.10f, 1.3f); CityArt.Write(txt, "AMBULANCE", CityArt.RED, V(0f, 1.25f, b - 0.012f), V(1f, 0f, 0f), V(0f, 0f, -1f), 0.17f, 1.5f); }
        else { string firm = firms[Random.Range(0, firms.Length)]; int row = paint.b > 0.8f ? CityArt.BLUE : CityArt.WHITE; foreach (int s in new[] { -1, 1 }) CityArt.Write(txt, firm, row, V(s * (x + 0.009f), 1.66f, (b + zd) * 0.5f), V(0f, 0f, s), V(s, 0f, 0f), 0.24f, 2.4f); CityArt.Write(txt, firm, row, V(0f, 1.28f, b - 0.012f), V(1f, 0f, 0f), V(0f, 0f, -1f), 0.13f, 1.4f); }
        Finish(hl, tl, rl, bl, head, tail, red, blue);
    }

    // ---------- lorry and fire engine ----------
    void Truck(bool fire, Color paint, Material head, Material tail, Material red, Material blue)
    {
        k = new Kit(); n = new Kit(); g = new GameKit.MB(); txt = new GameKit.MB(); var hl = new GameKit.MB(); var tl = new GameKit.MB(); var rl = new GameKit.MB(); var bl = new GameKit.MB(); float f = S.L * 0.5f, b = -f, x = S.W * 0.5f, xc = fire ? x : x - 0.04f, cab = fire ? 2.95f : 1.72f, zb = f - cab, y0 = fire ? 0.42f : 0.40f, sill = fire ? 1.00f : 0.90f, BELT = fire ? 1.72f : 1.58f, WT = fire ? 2.62f : 2.28f, R = fire ? 2.90f : 2.46f, GL = 0.7f, c = 0.09f; Color trim = Kit.Dark, white = Kit.White, silver = new Color(0.66f, 0.68f, 0.69f), lime = new Color(0.74f, 0.80f, 0.10f); lampY = fire ? 0.86f : 0.78f;
        Color cabC = fire ? paint : white; if (!fire && paint.b < 0.8f) cabC = paint; float zw = f - 0.05f, zt = f - 0.26f;   // the windscreen leans back a little
        foreach (int s in new[] { -1, 1 })
        {
            Flank(s, xc, zb, f - 0.02f, y0, sill + 0.08f, cabC, GL); k.Of(cabC, GL); Side(k, s, xc, zb, zw, sill + 0.08f, BELT); Side(k, s, xc, zb, zt, WT, R - c); { Vector3 A = V(s * xc, R - c, zb), B = V(s * (xc - c), R, zb), C = V(s * (xc - c), R, zt - 0.04f), D = V(s * xc, R - c, zt); if (s > 0) k.Face(A, B, C, D); else k.Face(D, C, B, A); }
            // windows: one for each row of seats, posts between them
            var posts = fire ? new[] { zb, f - 1.52f, f - 1.40f } : new[] { zb, zb + 0.30f }; float w0 = posts[posts.Length - 1]; k.Of(trim, 0.5f); Side(k, s, xc, new Vector2(zw - 0.10f, BELT), new Vector2(zt - 0.09f, WT), new Vector2(zt, WT), new Vector2(zw, BELT)); SidePane(s, xc - 0.012f, new Vector2(w0, BELT), new Vector2(w0, WT), new Vector2(zt - 0.09f, WT), new Vector2(zw - 0.10f, BELT)); if (fire) { Side(k, s, xc, zb, zb + 0.10f, BELT, WT); Side(k, s, xc, posts[1], posts[2], BELT, WT); SidePane(s, xc - 0.012f, new Vector2(zb + 0.10f, BELT), new Vector2(zb + 0.10f, WT), new Vector2(posts[1], WT), new Vector2(posts[1], BELT)); } else { k.Of(cabC, GL); Side(k, s, xc, zb, zb + 0.30f, BELT, WT); }
            k.Of(trim, 0.3f); foreach (float z in fire ? new[] { f - 1.46f, f - 0.34f, zb + 0.05f } : new[] { zb + 0.28f, f - 0.24f }) Side(k, s, xc + 0.003f, z - 0.007f, z + 0.007f, y0 + 0.35f, BELT); foreach (float z in fire ? new[] { f - 1.30f, zb + 0.18f } : new[] { zb + 0.40f }) k.Box(s * (xc + 0.012f) - 0.014f, BELT - 0.16f, z, s * (xc + 0.012f) + 0.014f, BELT - 0.12f, z + 0.18f); k.Box(s > 0 ? xc - 0.30f : -xc - 0.02f, y0 - 0.04f, f - 1.20f, s > 0 ? xc + 0.02f : -xc + 0.30f, y0 + 0.03f, f - 0.50f); Mirror(s, xc, BELT + 0.34f, zw - 0.06f, 0.42f);
            n.Of(new Color(0.42f, 0.43f, 0.44f), 0.15f); { float xi = xc - 0.05f; if (s > 0) n.Face(V(xi, sill, zw - 0.05f), V(xi, BELT, zw - 0.05f), V(xi, BELT, zb), V(xi, sill, zb)); else n.Face(V(-xi, sill, zb), V(-xi, BELT, zb), V(-xi, BELT, zw - 0.05f), V(-xi, sill, zw - 0.05f)); }
            hl.Box(V(s * (xc - 0.30f) - 0.19f, lampY - 0.10f, f - 0.05f), V(s * (xc - 0.30f) + 0.19f, lampY + 0.10f, f + 0.012f)); tl.Box(V(s * (x - 0.22f) - 0.16f, fire ? 0.92f : 0.70f, b - 0.012f), V(s * (x - 0.22f) + 0.16f, fire ? 1.04f : 0.82f, b + 0.03f));
        }
        k.Of(trim, 0.25f).Box(-xc - 0.012f, y0 - 0.06f, f - 0.18f, xc + 0.012f, y0 + 0.22f, f + 0.03f); k.Of(cabC, GL); Across(k, 1, y0 + 0.22f, f - 0.01f, xc, BELT, zw, xc); k.Of(trim, 0.4f).Box(-0.62f, fire ? 1.12f : 0.98f, f - 0.06f, 0.62f, fire ? 1.46f : 1.24f, f + 0.004f); for (int i = 0; i < 4; i++) k.Of(Kit.Steel, 0.6f).Box(-0.60f, (fire ? 1.16f : 1.01f) + i * 0.07f, f - 0.05f, 0.60f, (fire ? 1.18f : 1.03f) + i * 0.07f, f + 0.012f); k.Of(trim, 0.4f); Across(k, 1, BELT, zw, xc, BELT + 0.05f, zw - 0.012f, xc); AcrossPane(BELT + 0.05f, zw - 0.012f, xc - 0.06f, WT, zt, xc - 0.08f); foreach (int s in new[] { -1, 1 }) { Vector3 A = V(s * (xc - 0.06f), BELT + 0.05f, zw - 0.012f), B = V(s * (xc - 0.08f), WT, zt), C = V(s * xc, WT, zt), D = V(s * xc, BELT, zw); if (s > 0) k.Face(D, C, B, A); else k.Face(A, B, C, D); } k.Of(cabC, GL); Across(k, 1, WT, zt, xc, R, zt - 0.05f, xc - c); Top(k, -xc + c, zb, xc - c, zt - 0.05f, R); Across(k, -1, y0, zb, xc, R - c, zb, xc); Across(k, -1, R - c, zb, xc, R, zb, xc - c);
        k.Of(trim, 0.3f); foreach (float wx in new[] { -0.55f, 0.25f }) k.Rod(V(wx, BELT + 0.02f, zw + 0.012f), V(wx + 0.52f, BELT + 0.30f, zw - 0.045f), 0.010f, 4); k.Of(Kit.White, 0.4f).Box(-0.26f, y0 + 0.02f, f + 0.02f, 0.26f, y0 + 0.13f, f + 0.04f); k.Of(new Color(0.95f, 0.8f, 0.1f), 0.4f).Box(-0.26f, 0.56f, b - 0.03f, 0.26f, 0.67f, b - 0.01f);
        n.Of(new Color(0.55f, 0.56f, 0.56f), 0.1f); n.Face(V(-xc + 0.1f, WT + 0.02f, zt), V(-xc + 0.1f, WT + 0.02f, zb), V(xc - 0.1f, WT + 0.02f, zb), V(xc - 0.1f, WT + 0.02f, zt)); n.Face(V(xc - 0.04f, sill, zb + 0.05f), V(xc - 0.04f, WT, zb + 0.05f), V(-xc + 0.04f, WT, zb + 0.05f), V(-xc + 0.04f, sill, zb + 0.05f)); Cab(sill, zw - 0.52f, BELT + 0.02f, xc - 0.07f, fire ? 2 : 1);
        // the frame under it all, tanks, mudguards
        k.Of(Kit.Dark, 0.15f).Box(-0.48f, 0.52f, b + 0.1f, 0.48f, 0.78f, f - 0.3f); k.Of(silver, 0.6f).Rod(V(-x + 0.36f, 0.66f, -0.55f), V(-x + 0.36f, 0.66f, 0.25f), 0.24f, 14); k.Of(Kit.Dark, 0.15f).Box(-x + 0.06f, 0.34f, b - 0.02f, x - 0.06f, 0.46f, b + 0.05f);
        if (!fire)
        {   // the box: aluminium edges, two doors at the back with their rods, the firm's name
            float t = S.H, bz1 = zb - 0.10f, by = 0.94f; k.Of(paint.b > 0.8f ? paint : white, 0.4f).Box(-x, by, b, x, t, bz1); k.Of(silver, 0.6f); foreach (int s in new[] { -1, 1 }) { foreach (float z in new[] { b, bz1 - 0.05f }) k.Box(s * x - 0.02f, by, z, s * x + 0.02f, t + 0.01f, z + 0.05f); k.Box(s * x - 0.02f, t - 0.05f, b, s * x + 0.02f, t + 0.015f, bz1); k.Box(s * x - 0.02f, by - 0.02f, b, s * x + 0.02f, by + 0.06f, bz1); foreach (float o in new[] { 0.16f, 0.52f }) k.Rod(V(s * o, by + 0.05f, b - 0.03f), V(s * o, t - 0.08f, b - 0.03f), 0.014f, 6); } k.Of(trim, 0.2f).Box(-0.008f, by + 0.05f, b - 0.006f, 0.008f, t - 0.05f, b); foreach (int s in new[] { -1, 1 }) k.Of(Kit.Dark, 0.1f).Box(s > 0 ? x - 0.42f : -x + 0.02f, 0.86f, -S.wheelbase * 0.5f + S.hubShift - 0.62f, s > 0 ? x - 0.02f : -x + 0.42f, 0.93f, -S.wheelbase * 0.5f + S.hubShift + 0.62f);
            k.Of(Kit.Dark, 0.15f).Box(-x + 0.04f, 0.66f, b + 0.03f, x - 0.04f, 0.86f, b + 0.09f); foreach (int s in new[] { -1, 1 }) k.Box(s * 0.62f - 0.04f, 0.36f, b - 0.01f, s * 0.62f + 0.04f, by, b + 0.12f);   // the bar with the lamps, and what the underrun guard hangs on
            string firm = firms[Random.Range(0, firms.Length)]; int row = paint.b > 0.8f ? CityArt.GREEN : CityArt.BLUE; foreach (int s in new[] { -1, 1 }) CityArt.Write(txt, firm, row, V(s * (x + 0.024f), 2.05f, (b + bz1) * 0.5f), V(0f, 0f, s), V(s, 0f, 0f), 0.42f, 4.2f); CityArt.Write(txt, firm, row, V(0f, 2.35f, b - 0.012f), V(1f, 0f, 0f), V(0f, 0f, -1f), 0.20f, 1.9f);
        }
        else
        {   // the pump and its lockers behind silver shutters, hose reel, ladder and lamps on the roof, a chequered band
            float t = 3.02f, bz1 = zb - 0.06f; foreach (int s in new[] { -1, 1 })
            {
                Flank(s, x, b, bz1, 0.46f, 1.22f, paint, GL); k.Of(paint, GL); Side(k, s, x, b, bz1, 1.22f, t); for (int i = 0; i < 3; i++) { float z0 = b + 0.14f + i * 1.58f, z1 = z0 + 1.46f, yb = i == 1 ? 1.30f : i == 0 ? 1.30f : 0.72f; if (z1 > bz1 - 0.04f) z1 = bz1 - 0.04f; k.Of(silver, 0.55f); Side(k, s, x + 0.006f, z0, z1, yb, 2.62f); k.Of(silver * 0.72f, 0.45f); for (float y = yb + 0.10f; y < 2.6f; y += 0.12f) Side(k, s, x + 0.008f, z0, z1, y, y + 0.012f); k.Of(trim, 0.3f).Box(s * (x + 0.02f) - 0.015f, yb + 0.05f, (z0 + z1) * 0.5f - 0.18f, s * (x + 0.02f) + 0.015f, yb + 0.09f, (z0 + z1) * 0.5f + 0.18f); }
                k.Of(white, 0.6f); Side(k, s, x + 0.005f, b, f - 0.06f, 1.08f, 1.24f); for (int i = 0; i < 40; i++) { float z = b + i * 0.2f; if (z > f - 0.26f) break; if (i % 2 == 0) { k.Of(lime, 0.5f); Side(k, s, x + 0.007f, z, z + 0.2f, 1.08f, 1.16f); } else { k.Of(lime, 0.5f); Side(k, s, x + 0.007f, z, z + 0.2f, 1.16f, 1.24f); } }
                CityArt.Write(txt, "FIRE & RESCUE", CityArt.RED, V(s * (x + 0.012f), 2.82f, (b + bz1) * 0.5f), V(0f, 0f, s), V(s, 0f, 0f), 0.24f, 3.6f); CityArt.Write(txt, "FIRE", CityArt.RED, V(s * (x + 0.012f), 1.48f, f - 0.86f), V(0f, 0f, s), V(s, 0f, 0f), 0.20f, 0.9f); (s > 0 ? rl : bl).Box(V(s * (x - 0.14f) - 0.08f, t + 0.02f, b + 0.06f), V(s * (x - 0.14f) + 0.08f, t + 0.18f, b + 0.40f));
            }
            k.Of(paint, GL); Top(k, -x, b, x, bz1, t); Across(k, -1, 0.46f, b, x, t, b, x); Across(k, 1, 0.46f, bz1, x, t, bz1, x); k.Of(silver, 0.55f).Box(-0.62f, 1.15f, b - 0.01f, 0.62f, 2.62f, b + 0.02f); for (float y = 1.25f; y < 2.6f; y += 0.12f) k.Of(silver * 0.72f, 0.45f).Box(-0.62f, y, b - 0.014f, 0.62f, y + 0.012f, b); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { k.Of(i % 2 == 0 ? lime : new Color(0.75f, 0.06f, 0.05f), 0.5f); float y = 1.20f + i * 0.30f; Across(k, -1, y, b - 0.006f, 0f, y, b - 0.006f, 0f); k.Box(s > 0 ? 0.70f : -1.18f, y, b - 0.008f, s > 0 ? 1.18f : -0.70f, y + 0.22f, b); }
            // the ladder: two rails with rungs, on its rack
            k.Of(silver, 0.6f); foreach (float o in new[] { -0.62f, -0.14f }) k.Box(o - 0.025f, t + 0.22f, b + 0.25f, o + 0.025f, t + 0.32f, zb + 1.6f); for (float z = b + 0.45f; z < zb + 1.55f; z += 0.32f) k.Rod(V(-0.62f, t + 0.27f, z), V(-0.14f, t + 0.27f, z), 0.016f, 6, false); foreach (float z in new[] { b + 0.6f, bz1 - 0.3f }) k.Of(trim, 0.3f).Box(-0.75f, t, z - 0.04f, 0f, t + 0.22f, z + 0.04f); k.Of(new Color(0.75f, 0.12f, 0.06f), 0.4f).Rod(V(0.30f, t + 0.20f, b + 0.8f), V(0.95f, t + 0.20f, b + 0.8f), 0.20f, 14); k.Of(trim, 0.3f).Box(0.25f, t, -0.8f, 1.0f, t + 0.26f, 0.4f, false);
            k.Of(trim, 0.4f).Box(-0.95f, R, f - 0.95f, 0.95f, R + 0.05f, f - 0.62f); rl.Box(V(-0.93f, R + 0.05f, f - 0.93f), V(-0.08f, R + 0.20f, f - 0.64f)); bl.Box(V(0.08f, R + 0.05f, f - 0.93f), V(0.93f, R + 0.20f, f - 0.64f)); CityArt.Write(txt, "FIRE", CityArt.RED, V(0f, WT + 0.13f, zt + 0.012f), V(-1f, 0f, 0f), V(0f, 0f, 1f), 0.15f, 1.0f);
        }
        Finish(hl, tl, rl, bl, head, tail, red, blue);
    }

    void Wheels(Transform root, bool twin)
    {
        float zf = S.wheelbase * 0.5f + S.hubShift, zr = -S.wheelbase * 0.5f + S.hubShift; var meshes = new Mesh[4]; for (int i = 0; i < 4; i++)
        {
            bool front = i < 2, left = i % 2 == 0; float s = left ? -1f : 1f, r = S.r, w = twin ? front ? 0.27f : 0.50f : 0.22f, o = s * w * (twin && !front ? 0.28f : 0.5f); pivots[i] = new GameObject("wheel").transform; pivots[i].SetParent(root, false); pivots[i].localPosition = new Vector3(s * S.track * 0.5f, r + sag, front ? zf : zr); spins[i] = new GameObject("spin").transform; spins[i].SetParent(pivots[i], false);
            var q = new Kit(); q.Of(Kit.Rubber, 0.15f).Rod(V(o, 0f, 0f), V(o - s * w, 0f, 0f), r, 20); q.Of(Kit.Steel, 0.6f).Rod(V(o + s * 0.006f, 0f, 0f), V(o - s * 0.04f, 0f, 0f), r * 0.62f, 16); q.Of(Kit.Dark, 0.3f).Rod(V(o + s * 0.010f, 0f, 0f), V(o, 0f, 0f), r * 0.40f, 12); q.Of(Kit.Steel, 0.6f).Rod(V(o + s * 0.05f, 0f, 0f), V(o, 0f, 0f), r * 0.20f, 10); for (int b = 0; b < 6; b++) { float a = b * Mathf.PI / 3f; Vector3 c = V(o, Mathf.Cos(a) * r * 0.51f, Mathf.Sin(a) * r * 0.51f); q.Of(Kit.Dark, 0.3f).Rod(c + Vector3.right * s * 0.014f, c, r * 0.05f, 6); } small.Add(q.Emit(spins[i], "tyre", owned));
        }
    }
    void Solids(Vehicle.Type type, PhysicsMaterial pm)
    {
        void Box(float x, float y0, float y1, float z0, float z1) { var c = gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0f, sag + (y0 + y1) * 0.5f, (z0 + z1) * 0.5f); c.size = new Vector3(x * 2f, y1 - y0, z1 - z0); c.sharedMaterial = pm; } float f = S.L * 0.5f, x = S.W * 0.5f;
        if (type == Vehicle.Type.Ambulance || type == Vehicle.Type.Courier) { Box(x, 0.30f, 1.20f, -f, f); Box(x - 0.04f, 1.20f, S.H - (type == Vehicle.Type.Ambulance ? 0.14f : 0f), -f, f - 1.25f); } else if (type == Vehicle.Type.FireEngine) { Box(x, 0.42f, 3.02f, -f, f - 2.95f); Box(x, 0.42f, 2.90f, f - 2.95f, f); } else { Box(x, 0.42f, S.H, -f, f - 1.82f); Box(x - 0.04f, 0.42f, 2.46f, f - 1.82f, f); }
    }

    // near: everything; from 45 m on the panes are dark and the inside is left out; behind a building nothing at all (its shadow excepted when it is close)
    public void Show(float dist, bool hidden, Human driver)
    {
        int want = hidden && dist > 60f ? 0 : dist > (shown == 1 ? 40f : 44f) ? 1 : 2; if (driver && !driver.IsPlayer) driver.Unseen = want < 2; if (want == shown && (want == 2 || !driver || crew.Count > 0)) return; shown = want; void On(Renderer r, bool on) { if (r) r.forceRenderingOff = !on; } On(shell, want > 0); On(letters, want > 0); On(dark, want == 1); On(panes, want == 2); On(inside, want == 2); foreach (var r in small) On(r, want > 0);
        foreach (var r in crew) if (r) r.forceRenderingOff = false; crew.Clear(); if (want < 2 && driver && !driver.IsPlayer) foreach (var r in driver.GetComponentsInChildren<Renderer>()) { r.forceRenderingOff = true; crew.Add(r); }
    }
}
