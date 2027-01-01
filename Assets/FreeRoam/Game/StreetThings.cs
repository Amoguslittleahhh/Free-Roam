using System.Collections.Generic;
using UnityEngine;

// Every thing that stands in the streets, each made once: lamp posts, traffic signals, signs, shelters, bins, boxes, bollards, railings, racks, planters, covered walkways, footbridges. Sizes are those of the real things in Singapore.
// Local axes: y up, +z towards the road, x along the kerb; the foot stands at 0,0,0. The signal pole is described for the corner north-east of a junction and turned for the other three (see Signals).
public static class StreetThings
{
    static Material signs, glass; static bool done;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { signs = glass = null; done = false; }
    public static readonly Color Galv = new Color(0.56f, 0.58f, 0.59f), Graphite = new Color(0.17f, 0.18f, 0.19f), Black = new Color(0.045f, 0.047f, 0.05f), Lead = new Color(0.36f, 0.375f, 0.385f), White = new Color(0.87f, 0.87f, 0.85f), Green = new Color(0.05f, 0.33f, 0.20f), Concrete = new Color(0.60f, 0.59f, 0.56f), Pale = new Color(0.75f, 0.74f, 0.71f), Timber = new Color(0.47f, 0.31f, 0.19f), Amber = new Color(0.90f, 0.62f, 0.08f), Red = new Color(0.72f, 0.10f, 0.08f), Granite = new Color(0.42f, 0.41f, 0.40f);
    public static Material Signs { get { if (!signs) { signs = GameKit.Mat(Color.white, 0.35f, 0f, Resources.Load<Texture2D>("Art/roadsigns"), key: "road signs"); signs.name = "road signs"; } return signs; } }
    public static Material Glass { get { if (!glass) { glass = GameKit.Transparent(new Color(0.55f, 0.66f, 0.66f, 0.17f), 0.96f); glass.name = "street glass"; glass.enableInstancing = true; } return glass; } }
    static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward; static Vector2 P(float x, float y) => new Vector2(x, y); static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // ---------- signal heads: where the lenses are (Signals lights them) ----------
    public const float POLE = 1.75f;                    // the pole stands this far in from both kerb lines
    public const float LENS = 0.33f, HEAD_Y = 3.80f, HEAD_OUT = 0.305f, ARM = 4.9f, ARM_Y = 6.30f, ARM_OUT = 0.215f, LENS_R = 0.125f;   // distance between lenses; height of the red lens and how far it lies before the pole's middle; the head on the arm: metres along it, height, and out
    public const float MAN_Y = 2.74f, MAN_STEP = 0.27f, MAN_OUT = 0.265f, MAN_R = 0.10f, COUNT_X = 0.235f;   // the red man, the green one below him, and the seconds beside him

    public static void Define()
    {
        if (done) return; done = true; var paint = CityArt.Paint(); var lamp = City.LampMat; void Def(string k, System.Action<Forge> make, float d1, float d2, float draw) => PropInstancer.Define(k, L => { var f = new Forge(paint, L); make(f); return f; }, new[] { d1, d2 }, draw);
        Def("s_lamp", f => Lamp(f, lamp, 8.6f, 2.3f, true), 22f, 60f, 300f); Def("s_lamp_low", f => Lamp(f, lamp, 6.4f, 1.5f, false), 22f, 60f, 260f); Def("s_lamp_park", f => ParkLamp(f, lamp), 18f, 50f, 220f);
        Def("s_signal", Signal, 20f, 55f, 300f); Def("s_bin", Bin, 12f, 30f, 110f); Def("s_bollard", Bollard, 10f, 26f, 90f); Def("s_rail", Rail, 14f, 36f, 130f); Def("s_rack", Rack, 14f, 36f, 100f); Def("s_postbox", PostBox, 12f, 32f, 120f); Def("s_planter", Planter, 14f, 40f, 160f); Def("s_planter_round", RoundPlanter, 14f, 40f, 150f);
        Def("s_shelter", f => Shelter(f, lamp), 24f, 65f, 280f); Def("s_link", f => Link(f, lamp), 20f, 55f, 260f); Def("s_bridge", f => Bridge(f, lamp), 40f, 110f, 420f); Def("s_refuge", Refuge, 16f, 45f, 170f); Def("s_beacon", f => Beacon(f, lamp), 16f, 45f, 200f); Def("s_nameplate", NamePost, 14f, 40f, 140f); Def("s_way", WayPost, 14f, 40f, 140f); Def("s_string", f => StringLights(f, lamp), 22f, 60f, 150f); Def("s_parasol", Parasol, 14f, 40f, 140f); Def("s_seat", Seat, 14f, 36f, 130f); Def("s_deckrail", DeckRail, 16f, 44f, 230f); Def("s_tree_grille", Grille, 10f, 26f, 70f);
        for (int i = 0; i < 14; i++) { int k = i; Def("s_sign" + k, f => RoadSign(f, k), 14f, 40f, 130f); }
    }
    static void Bolts(Forge f, float r, int n, float y) { if (f.L > 0) return; f.Of(Galv, 0.6f); for (int i = 0; i < n; i++) { float a = (i + 0.5f) * Mathf.PI * 2f / n; f.Lathe(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 6, true, P(0.016f, y), P(0.016f, y + 0.014f), P(0.007f, y + 0.014f), P(0.007f, y + 0.03f), P(0f, y + 0.03f)); } }

    // ---------- light ----------
    static void Lamp(Forge f, Material lit, float H, float reach, bool path)
    {
        f.Of(Concrete).Lathe(0f, 0f, 14, false, P(0.30f, -0.05f), P(0.30f, 0.02f), P(0.28f, 0.035f), P(0f, 0.035f)); f.Of(Lead, 0.4f); if (f.L < 2) f.Box(-0.19f, 0.035f, -0.19f, 0.19f, 0.06f, 0.19f, 0.006f); Bolts(f, 0.21f, 4, 0.06f);
        int n = f.L == 2 ? 5 : 8; f.Lathe(0f, 0f, n, true, P(0.125f, 0.05f), P(0.118f, 1.0f), P(0.058f, H - 0.55f)); if (f.L < 2) f.Lathe(0f, 0f, 10, false, P(0.15f, 0.06f), P(0.15f, 0.10f), P(0.128f, 0.13f)); if (f.L == 0) { f.Of(Lead * 0.86f, 0.4f).Box(-0.048f, 0.55f, -0.125f, 0.048f, 0.98f, -0.112f, 0.006f); f.Of(Amber, 0.3f).Box(-0.035f, 1.75f, 0.104f, 0.035f, 1.90f, 0.112f, 0.002f); }
        // the arm sweeps up and out over the lane
        f.Of(Lead, 0.4f); const float R = 0.9f; var p = new List<Vector3> { V(0f, H - 0.62f, 0f) }; p.AddRange(Forge.Arc(V(0f, H - R + 0.25f, R), -Z * R, Y * R, 0f, 78f, f.L == 0 ? 8 : f.L == 1 ? 4 : 2)); Vector3 e = p[p.Count - 1]; Vector3 end = V(0f, H + 0.36f, reach); p.Add(end); f.Pipe(0.055f, 8, false, 0.034f, p.ToArray());
        f.At(end + V(0f, 0.0f, 0.02f), Quaternion.Euler(-6f, 0f, 0f)); Head(f, lit, 0.64f); if (path) { f.At(); f.Of(Lead, 0.4f); f.Pipe(0.03f, 6, false, 0.024f, V(0f, 4.35f, 0f), V(0f, 4.62f, -0.28f), V(0f, 4.70f, -0.75f)); f.At(V(0f, 4.70f, -0.74f), Quaternion.Euler(-4f, 180f, 0f)); Head(f, lit, 0.40f); } f.At();
    }
    // a flat head of light diodes: a die-cast shell, thinner towards its nose, with ribs on its back
    static void Head(Forge f, Material lit, float l)
    {
        float w = l * 0.26f, h = 0.075f; f.Of(Graphite, 0.45f); if (f.L == 2) f.Box(-w, 0f, -0.04f, w, h, l); else { var o = new[] { P(-w * 0.55f, 0f), P(-w * 0.7f, h * 0.7f), P(-w * 0.4f, h), P(w * 0.4f, h), P(w * 0.7f, h * 0.7f), P(w * 0.55f, 0f) }; Section(f, -0.05f, 0.42f, 1f, l * 0.14f, 1f, o); Section(f, l * 0.14f, 1f, 1f, l * 0.86f, 1f, o); Section(f, l * 0.86f, 1f, 1f, l, 0.62f, o); if (f.L == 0) for (int i = 0; i < 5; i++) f.Box(-w * 0.36f + i * w * 0.18f - 0.004f, h, l * 0.18f, -w * 0.36f + i * w * 0.18f + 0.004f, h + 0.018f, l * 0.5f); }
        f.Of(lit).Box(-w * 0.5f, -0.012f, l * 0.2f, w * 0.5f, 0.002f, l * 0.9f);
    }
    static void Section(Forge f, float z0, float s0, float unused, float z1, float s1, Vector2[] o) { for (int i = 0; i < o.Length; i++) { Vector2 a = o[i], b = o[(i + 1) % o.Length]; f.Face(V(a.x * s0, a.y, z0), V(b.x * s0, b.y, z0), V(b.x * s1, b.y, z1), V(a.x * s1, a.y, z1)); } for (int e = 0; e < 2; e++) { float z = e == 0 ? z0 : z1, s = e == 0 ? s0 : s1; for (int i = 1; i < o.Length - 1; i++) { Vector3 a = V(o[0].x * s, o[0].y, z), b = V(o[i].x * s, o[i].y, z), c = V(o[i + 1].x * s, o[i + 1].y, z); if (e == 0) f.Face(a, b, c, c); else f.Face(a, c, b, b); } } }
    static void ParkLamp(Forge f, Material lit)
    {
        f.Of(Graphite, 0.4f).Lathe(0f, 0f, 14, false, P(0.17f, 0f), P(0.17f, 0.05f), P(0.12f, 0.08f), P(0.10f, 0.42f), P(0.065f, 0.48f), P(0.045f, 3.75f), P(0.065f, 3.77f), P(0.065f, 3.83f), P(0.035f, 3.86f)); Bolts(f, 0.14f, 4, 0.05f); int n = f.L == 0 ? 3 : 0; for (int i = 0; i < 3 && f.L < 2; i++) { float a = i * 2.094f; f.Rod(V(Mathf.Cos(a) * 0.04f, 3.84f, Mathf.Sin(a) * 0.04f), V(Mathf.Cos(a) * 0.2f, 4.20f, Mathf.Sin(a) * 0.2f), 0.009f, 0.009f, 5); }
        f.Lathe(0f, 0f, 20, false, P(0.02f, 4.18f), P(0.30f, 4.20f), P(0.315f, 4.215f), P(0.30f, 4.24f), P(0.10f, 4.30f), P(0f, 4.31f)); f.Of(lit).Lathe(0f, 0f, 14, false, P(0.0f, 4.165f), P(0.24f, 4.175f), P(0.25f, 4.19f)); f.Of(Graphite); if (n > 0) f.Lathe(0f, 0f, 14, false, P(0.055f, 3.86f), P(0.07f, 3.92f), P(0.03f, 3.98f), P(0f, 3.98f));
    }

    // ---------- traffic signals ----------
    static readonly Color[] dead = { new Color(0.24f, 0.035f, 0.03f), new Color(0.25f, 0.15f, 0.03f), new Color(0.03f, 0.20f, 0.12f) };
    // three lenses under visors in a black head on a board; local: the red lens at 0,0,0, looking along +z
    static void Lights(Forge f)
    {
        f.Of(Black, 0.25f); float y0 = -LENS * 2f - 0.19f, y1 = 0.19f; if (f.L < 2) { const float W = 0.30f, r = 0.06f; f.Plate(-0.155f, -0.145f, P(-W + r, y1 + 0.12f), P(W - r, y1 + 0.12f), P(W, y1 + 0.12f - r), P(W, y0 - 0.12f + r), P(W - r, y0 - 0.12f), P(-W + r, y0 - 0.12f), P(-W, y0 - 0.12f + r), P(-W, y1 + 0.12f - r)); } f.Box(-0.18f, y0, -0.20f, 0.18f, y1, -0.012f, 0.02f);
        for (int i = 0; i < 3; i++)
        {
            float y = -i * LENS; int n = f.Seg(18); f.Of(dead[i], 0.75f); if (f.L == 2) { f.Face(V(LENS_R, y - LENS_R, -0.008f), V(LENS_R, y + LENS_R, -0.008f), V(-LENS_R, y + LENS_R, -0.008f), V(-LENS_R, y - LENS_R, -0.008f)); continue; }
            for (int k = 0; k < n; k++) { float a = k * Mathf.PI * 2f / n, b = (k + 1) * Mathf.PI * 2f / n; f.Face(V(0f, y, 0.004f), V(Mathf.Cos(b) * LENS_R, y + Mathf.Sin(b) * LENS_R, -0.008f), V(Mathf.Cos(a) * LENS_R, y + Mathf.Sin(a) * LENS_R, -0.008f), V(0f, y, 0.004f)); }
            f.Of(Black, 0.2f); int m = f.L == 0 ? 12 : 6; const float R = LENS_R + 0.012f; for (int k = 0; k < m; k++) { float a = Mathf.Lerp(-25f, 205f, k / (float)m) * Mathf.Deg2Rad, b = Mathf.Lerp(-25f, 205f, (k + 1f) / m) * Mathf.Deg2Rad; float La = 0.07f + 0.13f * Mathf.Clamp01(Mathf.Sin(a) + 0.35f), Lb = 0.07f + 0.13f * Mathf.Clamp01(Mathf.Sin(b) + 0.35f); Vector3 A = V(Mathf.Cos(a) * R, y + Mathf.Sin(a) * R, -0.012f), B = V(Mathf.Cos(b) * R, y + Mathf.Sin(b) * R, -0.012f); f.Both(A, B, B + Z * Lb, A + Z * La); }
        }
    }
    // the red and the green man with the seconds beside him; local: the red man at 0,0,0, looking along +z
    static void Men(Forge f)
    {
        f.Of(Black, 0.25f).Box(-0.15f, -MAN_STEP - 0.14f, -0.15f, 0.15f, 0.14f, -0.012f, 0.015f).Box(0.15f, -MAN_STEP - 0.14f, -0.13f, 0.15f + 0.19f, -MAN_STEP + 0.13f, -0.012f, 0.012f); for (int i = 0; i < 2; i++) { float y = -i * MAN_STEP; f.Of(new Color(0.055f, 0.057f, 0.06f), 0.7f).Face(V(0.115f, y - 0.115f, -0.008f), V(0.115f, y + 0.115f, -0.008f), V(-0.115f, y + 0.115f, -0.008f), V(-0.115f, y - 0.115f, -0.008f)); if (f.L == 0) { f.Of(Black, 0.2f); f.Both(V(-0.125f, y + 0.125f, -0.012f), V(0.125f, y + 0.125f, -0.012f), V(0.125f, y + 0.12f, 0.10f), V(-0.125f, y + 0.12f, 0.10f)); foreach (float s in new[] { -1f, 1f }) f.Both(V(s * 0.125f, y + 0.125f, -0.012f), V(s * 0.125f, y + 0.12f, 0.10f), V(s * 0.125f, y - 0.05f, -0.012f), V(s * 0.125f, y - 0.05f, -0.012f)); } }
        if (f.L < 2) f.Of(new Color(0.055f, 0.057f, 0.06f), 0.7f).Face(V(0.33f, -MAN_STEP - 0.10f, -0.008f), V(0.33f, -MAN_STEP + 0.09f, -0.008f), V(0.16f, -MAN_STEP + 0.09f, -0.008f), V(0.16f, -MAN_STEP - 0.10f, -0.008f));
    }
    static void Signal(Forge f)
    {
        f.Of(Concrete).Lathe(0f, 0f, 14, false, P(0.32f, -0.05f), P(0.32f, 0.015f), P(0.30f, 0.03f), P(0f, 0.03f)); f.Of(Galv, 0.45f); if (f.L < 2) f.Box(-0.2f, 0.03f, -0.2f, 0.2f, 0.055f, 0.2f, 0.006f); Bolts(f, 0.22f, 4, 0.055f); f.Of(Galv, 0.45f).Lathe(0f, 0f, 12, false, P(0.115f, 0.05f), P(0.11f, 1.2f), P(0.082f, 6.35f), P(0.05f, 6.40f), P(0f, 6.41f));
        if (f.L == 0) f.Of(Galv * 0.86f, 0.45f).Box(-0.05f, 0.5f, -0.122f, 0.05f, 0.85f, -0.105f, 0.006f);
        // the arm over the lanes that arrive here, braced
        float hy = ARM_Y + 0.08f; f.Of(Galv, 0.45f).Pipe(0.06f, 8, true, 0.042f, V(0f, 5.95f, 0f), V(-0.5f, 6.28f, 0f), V(-1.3f, hy + 0.05f, 0f), V(-ARM - 0.35f, hy + 0.14f, 0f)); if (f.L < 2) f.Lathe(0f, 0f, 12, false, P(0.12f, 5.86f), P(0.12f, 6.04f));
        f.At(V(-ARM, ARM_Y, ARM_OUT), Quaternion.identity); Lights(f); f.At(); f.Of(Galv, 0.45f); if (f.L < 2) f.Rod(V(-ARM, ARM_Y + 0.2f, 0f), V(-ARM, ARM_Y - 0.55f, 0f), 0.02f, 0.02f, 6);
        // heads on the pole: +z the lanes this pole stands beside, +x the other road
        void Clamp(float y, Vector3 d) { if (f.L < 2) f.Of(Black, 0.25f).Rod(V(0f, y, 0f), V(0f, y, 0f) + d * 0.16f, 0.025f, 0.025f, 6, false); }
        f.At(V(0f, HEAD_Y, HEAD_OUT), Quaternion.identity); Lights(f); f.At(V(HEAD_OUT, HEAD_Y, 0f), Quaternion.Euler(0f, 90f, 0f)); Lights(f); f.At(); foreach (float y in new[] { HEAD_Y + 0.05f, HEAD_Y - 0.7f }) { Clamp(y, Z); Clamp(y, X); }
        f.At(V(-MAN_OUT, MAN_Y, 0f), Quaternion.Euler(0f, -90f, 0f)); Men(f); f.At(V(0f, MAN_Y, -MAN_OUT), Quaternion.Euler(0f, 180f, 0f)); Men(f); f.At(); foreach (float y in new[] { MAN_Y, MAN_Y - 0.3f }) { Clamp(y, -Z); Clamp(y, -X); }
        // the button: a yellow box with a big round push plate
        if (f.L < 2) for (int k = 0; k < 2; k++) { f.At(k == 0 ? V(-0.10f, 1.08f, 0f) : V(0f, 1.08f, -0.10f), Quaternion.Euler(0f, k == 0 ? -90f : 180f, 0f)); f.Of(Amber, 0.35f).Box(-0.06f, -0.13f, 0f, 0.06f, 0.13f, 0.085f, 0.012f); f.Of(Graphite, 0.5f).Plate(0.085f, 0.093f, Rev(Forge.Circle(0f, -0.04f, 0.042f, f.Seg(14)))); f.Of(new Color(0.35f, 0.02f, 0.02f), 0.7f).Plate(0.085f, 0.09f, Rev(Forge.Circle(0f, 0.07f, 0.014f, 8))); } f.At();
    }
    static Vector2[] Rev(Vector2[] p) => p;

    // ---------- signs ----------
    static readonly float[] signH = { 2.35f, 2.35f, 1.0f, 2.3f, 2.3f, 2.3f, 2.2f, 2.2f, 2.3f, 2.5f, 2.3f, 2.35f, 2.35f, 1.9f };
    static void RoadSign(Forge f, int k)
    {   // round: 0 1 2 3 4 6 7 8, triangles: 10 (point down) 11 12, squares: 5 9 13. The picture looks along the road, towards +x (somebody who comes along the kerb with the road at his right)
        float h = signH[k], r = 0.32f; f.Of(Galv, 0.5f).Lathe(0f, 0f, 10, false, P(0.03f, 0f), P(0.03f, h + 0.3f), P(0f, h + 0.31f)); if (f.L == 0) f.Of(Concrete).Lathe(0f, 0f, 12, false, P(0.13f, 0f), P(0.12f, 0.02f), P(0.03f, 0.03f)); Vector2 u0 = P(k % 4 * 0.25f, 0.75f - k / 4 * 0.25f); Vector2 U(float x, float y) => u0 + P(0.125f + Mathf.Clamp(x, -1f, 1f) * 0.1235f, 0.125f + Mathf.Clamp(y, -1f, 1f) * 0.1235f);
        Vector2[] o; if (k == 5 || k == 9 || k == 13) { float w = k == 13 ? 0.34f : 0.30f, c = 0.03f; r = w; o = new[] { P(-w + c, w), P(w - c, w), P(w, w - c), P(w, -w + c), P(w - c, -w), P(-w + c, -w), P(-w, -w + c), P(-w, w - c) }; } else if (k >= 10) { r = 0.40f; o = k == 10 ? new[] { P(-0.47f, 0.40f) * 0.85f, P(0.47f, 0.40f) * 0.85f, P(0f, -0.46f) * 0.85f } : new[] { P(0f, 0.46f) * 0.85f, P(0.47f, -0.40f) * 0.85f, P(-0.47f, -0.40f) * 0.85f }; for (int i = 0; i < 3; i++) o[i] = o[i] * (0.40f / 0.40f); r = 0.425f; } else o = Forge.Circle(0f, 0f, r, f.L == 0 ? 28 : f.L == 1 ? 14 : 8);
        f.At(V(0.04f, h, 0f), Quaternion.Euler(0f, 90f, 0f)); f.Of(Galv, 0.5f).Plate(-0.004f, 0.0f, o); var q = f.Of(Signs); Vector2 mid = Vector2.zero; int n = o.Length;
        for (int i = 0; i < n; i++) { Vector2 a = o[i], b = o[(i + 1) % n]; Tri(f, V(0f, 0f, 0.004f), V(b.x, b.y, 0.004f), V(a.x, a.y, 0.004f), U(0f, 0f), U(-b.x / r, b.y / r), U(-a.x / r, a.y / r)); } if (f.L == 0) { f.Of(Galv, 0.5f).Box(-0.12f, 0.10f, -0.035f, 0.12f, 0.13f, -0.004f).Box(-0.12f, -0.13f, -0.035f, 0.12f, -0.10f, -0.004f); } f.At();
    }
    static void Tri(Forge f, Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc) { var q = f.parts[Signs]; int i = q.v.Count; Vector3 n = f.m.MultiplyVector(Vector3.Cross(b - a, c - a)).normalized; q.v.Add(f.m.MultiplyPoint3x4(a)); q.v.Add(f.m.MultiplyPoint3x4(b)); q.v.Add(f.m.MultiplyPoint3x4(c)); for (int k = 0; k < 3; k++) q.n.Add(n); q.uv.Add(ua); q.uv.Add(ub); q.uv.Add(uc); q.t.Add(i); q.t.Add(i + 1); q.t.Add(i + 2); }
    // the post of the street names: the two plates are written by City.NamePlates
    static void NamePost(Forge f) { f.Of(Galv, 0.5f).Lathe(0f, 0f, 12, false, P(0.038f, 0f), P(0.038f, 3.05f), P(0.05f, 3.06f), P(0.05f, 3.09f), P(0f, 3.11f)); if (f.L == 0) { f.Of(Concrete).Lathe(0f, 0f, 12, false, P(0.15f, 0f), P(0.14f, 0.02f), P(0.038f, 0.03f)); f.Of(Galv, 0.5f); foreach (float y in new[] { 2.52f, 2.70f, 2.80f, 2.98f }) f.Lathe(0f, 0f, 12, false, P(0.05f, y), P(0.05f, y + 0.03f)); } }
    static void WayPost(Forge f) { f.Of(new Color(0.24f, 0.17f, 0.12f), 0.3f).Lathe(0f, 0f, 14, false, P(0.09f, 0f), P(0.09f, 0.04f), P(0.055f, 0.06f), P(0.05f, 2.95f), P(0.065f, 2.96f), P(0.065f, 3.0f), P(0.03f, 3.05f), P(0f, 3.12f)); Bolts(f, 0.075f, 4, 0.04f); }

    // ---------- small things ----------
    static void Bin(Forge f)
    {   // the green street bin with a slot on two sides and an ashtray on its lid
        Color g = new Color(0.10f, 0.36f, 0.22f); f.Of(Graphite, 0.3f).Lathe(0f, 0f, 18, false, P(0.20f, 0f), P(0.215f, 0.06f)); f.Of(g, 0.45f).Lathe(0f, 0f, 20, false, P(0.215f, 0.06f), P(0.24f, 0.09f), P(0.245f, 0.72f), P(0.235f, 0.74f)); f.Of(Graphite, 0.3f).Lathe(0f, 0f, 18, false, P(0.20f, 0.74f), P(0.20f, 0.90f)); f.Of(g, 0.45f); foreach (float a in new[] { 45f, 135f, 225f, 315f }) { f.At(0f, 0f, 0f, a); f.Box(-0.075f, 0.73f, 0.185f, 0.075f, 0.91f, 0.232f, 0.012f); } f.At(); f.Lathe(0f, 0f, 20, false, P(0.235f, 0.89f), P(0.255f, 0.91f), P(0.25f, 0.95f), P(0.18f, 1.00f), P(0.11f, 1.02f)); f.Of(Galv, 0.6f).Lathe(0f, 0f, 14, false, P(0.11f, 1.02f), P(0.11f, 1.035f), P(0.095f, 1.035f), P(0.09f, 1.01f), P(0f, 1.008f)); if (f.L == 0) { f.Of(White, 0.2f).Lathe(0f, 0f, 20, false, P(0.2472f, 0.50f), P(0.2475f, 0.60f)); }
    }
    static void Bollard(Forge f) { f.Of(Galv, 0.62f).Lathe(0f, 0f, 16, false, P(0.105f, 0f), P(0.105f, 0.015f), P(0.057f, 0.025f), P(0.057f, 0.86f), P(0.05f, 0.90f), P(0.03f, 0.92f), P(0f, 0.925f)); if (f.L < 2) f.Of(Amber, 0.4f).Lathe(0f, 0f, 16, false, P(0.0585f, 0.70f), P(0.0585f, 0.76f)); }
    static void Rail(Forge f)
    {   // two metres of railing along the kerb, along x
        Color g = new Color(0.60f, 0.62f, 0.62f); f.Of(g, 0.5f); foreach (float x in new[] { -1f, 1f }) { f.Lathe(x, 0f, 10, false, P(0.06f, 0f), P(0.06f, 0.012f), P(0.03f, 0.016f), P(0.03f, 1.06f), P(0.02f, 1.08f), P(0f, 1.085f)); } f.Rod(V(-1f, 1.0f, 0f), V(1f, 1.0f, 0f), 0.024f, 0.024f, 8, false).Rod(V(-1f, 0.16f, 0f), V(1f, 0.16f, 0f), 0.018f, 0.018f, 6, false); int n = f.L == 2 ? 5 : 15; for (int i = 1; i < n; i++) f.Rod(V(-1f + 2f * i / n, 0.16f, 0f), V(-1f + 2f * i / n, 1.0f, 0f), 0.008f, 0.008f, 5, false);
    }
    static void DeckRail(Forge f)
    {   // two metres of the railing by the water: raked steel posts, wires, a broad hardwood handrail; along x, the water at +z
        f.Of(Graphite, 0.5f); foreach (float x in new[] { -1f, 1f }) { f.At(V(x, 0f, 0f), Quaternion.identity); f.Plate2(-0.006f, 0.006f, P(-0.05f, 0f), P(-0.03f, 0.55f), P(0.02f, 1.03f), P(0.08f, 1.03f), P(0.055f, 0.5f), P(0.05f, 0f)); f.Box(-0.06f, 0f, -0.08f, 0.06f, 0.012f, 0.08f); } f.At(); f.Of(Galv, 0.7f); int n = f.L == 2 ? 3 : 7; for (int i = 0; i < n; i++) { float y = Mathf.Lerp(0.12f, 0.94f, i / (n - 1f)); f.Rod(V(-1f, y, 0.012f + y * 0.03f), V(1f, y, 0.012f + y * 0.03f), 0.004f, 0.004f, 4, false); } f.Of(Timber, 0.35f).Box(-1.0f, 1.03f, -0.03f, 1.0f, 1.075f, 0.13f, 0.014f);
    }
    static void Plate2(this Forge f, float x0, float x1, params Vector2[] zy)
    { int n = zy.Length; Vector2 mid = Vector2.zero; foreach (var a in zy) mid += a / n; for (int i = 0; i < n; i++) { Vector2 a = zy[i], b = zy[(i + 1) % n]; Vector3 A0 = V(x0, a.y, a.x), B0 = V(x0, b.y, b.x), A1 = V(x1, a.y, a.x), B1 = V(x1, b.y, b.x), M0 = V(x0, mid.y, mid.x), M1 = V(x1, mid.y, mid.x); f.Both(M0, A0, B0, B0); f.Both(M1, A1, B1, B1); f.Both(A0, B0, B1, A1); } }
    static void Rack(Forge f) { f.Of(Galv, 0.65f); for (int i = 0; i < 5; i++) { float x = -1.6f + i * 0.8f; var p = new List<Vector3> { V(x, 0f, -0.38f) }; p.AddRange(Forge.Arc(V(x, 0.62f, -0.20f), -Z * 0.18f, Y * 0.18f, 0f, 90f, f.L == 0 ? 6 : 3)); p.AddRange(Forge.Arc(V(x, 0.62f, 0.20f), Y * 0.18f, Z * 0.18f, 0f, 90f, f.L == 0 ? 6 : 3)); p.Add(V(x, 0f, 0.38f)); f.Pipe(0.024f, 8, false, 0.024f, p.ToArray()); if (f.L == 0) foreach (float z in new[] { -0.38f, 0.38f }) f.Lathe(x, z, 10, false, P(0.06f, 0f), P(0.06f, 0.01f), P(0.024f, 0.012f)); } }
    static void PostBox(Forge f)
    { f.Of(Graphite, 0.3f).Lathe(0f, 0f, 24, false, P(0.27f, 0f), P(0.27f, 0.10f)); f.Of(Red, 0.55f).Lathe(0f, 0f, 24, false, P(0.25f, 0.10f), P(0.24f, 0.13f), P(0.24f, 1.22f), P(0.28f, 1.25f), P(0.285f, 1.31f), P(0.25f, 1.36f), P(0.12f, 1.42f), P(0f, 1.435f)); f.Of(Black, 0.2f).Box(-0.13f, 1.09f, -0.255f, 0.13f, 1.125f, -0.22f); f.Of(White, 0.3f).Box(-0.09f, 0.78f, -0.248f, 0.09f, 0.98f, -0.23f, 0.004f); if (f.L == 0) { f.Of(Red * 0.8f, 0.5f).Box(-0.15f, 0.22f, -0.246f, 0.15f, 0.72f, -0.2f, 0.01f); f.Of(Galv, 0.6f).Box(0.10f, 0.45f, -0.256f, 0.125f, 0.50f, -0.24f, 0.004f); } }
    static void Planter(Forge f)
    {   // a trough of terrazzo 2.4 x 0.7 m, 0.5 high, with a seat edge
        f.Of(Pale, 0.25f).Box(-1.2f, 0.05f, -0.35f, 1.2f, 0.52f, -0.27f, 0.02f).Box(-1.2f, 0.05f, 0.27f, 1.2f, 0.52f, 0.35f, 0.02f).Box(-1.2f, 0.05f, -0.28f, -1.12f, 0.52f, 0.28f, 0.02f).Box(1.12f, 0.05f, -0.28f, 1.2f, 0.52f, 0.28f, 0.02f); f.Of(Graphite, 0.2f).Box(-1.12f, 0f, -0.29f, 1.12f, 0.06f, 0.29f); f.Of(new Color(0.16f, 0.11f, 0.08f)).Face(V(-1.13f, 0.45f, -0.28f), V(-1.13f, 0.45f, 0.28f), V(1.13f, 0.45f, 0.28f), V(1.13f, 0.45f, -0.28f));
    }
    static void RoundPlanter(Forge f) { f.Of(Pale, 0.25f).Lathe(0f, 0f, 28, false, P(0.42f, 0f), P(0.46f, 0.03f), P(0.62f, 0.50f), P(0.65f, 0.53f), P(0.65f, 0.56f), P(0.62f, 0.58f), P(0.57f, 0.58f), P(0.54f, 0.55f), P(0.54f, 0.48f)); f.Of(new Color(0.16f, 0.11f, 0.08f)).Lathe(0f, 0f, 20, false, P(0.54f, 0.50f), P(0f, 0.53f)); }
    static void Grille(Forge f) { f.Of(new Color(0.12f, 0.115f, 0.11f), 0.4f); for (int s = 0; s < 4; s++) { f.At(0f, 0f, 0f, s * 90f); f.Box(-0.75f, 0f, 0.71f, 0.75f, 0.02f, 0.75f); int n = f.L == 0 ? 9 : 4; for (int i = 0; i < n; i++) { float z = 0.34f + i * 0.40f / n; f.Box(-z, 0f, z, z, 0.018f, z + 0.022f); } } f.At(); }
    static void Seat(Forge f)
    {   // a bench of hardwood slats on cast legs, 1.8 m, with a back; one sits looking at +z
        int n = f.L == 2 ? 1 : 5; f.Of(Timber, 0.35f); for (int i = 0; i < n; i++) { float z = -0.20f + i * 0.088f, w = n == 1 ? 0.44f : 0.075f; f.Box(-0.9f, 0.415f, z, 0.9f, 0.445f, z + w, 0.008f); } int m = f.L == 2 ? 1 : 3; for (int i = 0; i < m; i++) { float y = 0.56f + i * 0.105f; f.At(V(0f, y, -0.245f - i * 0.03f), Quaternion.Euler(-14f, 0f, 0f)); f.Box(-0.9f, 0f, -0.014f, 0.9f, m == 1 ? 0.3f : 0.085f, 0.014f, 0.008f); } f.At();
        f.Of(Graphite, 0.4f); foreach (float x in new[] { -0.78f, 0f, 0.78f }) { f.Plate2(x - 0.02f, x + 0.02f, P(-0.27f, 0f), P(-0.21f, 0.40f), P(-0.34f, 0.86f), P(-0.30f, 0.87f), P(-0.17f, 0.42f), P(-0.21f, 0f)); f.Box(x - 0.02f, 0.375f, -0.22f, x + 0.02f, 0.415f, 0.24f); f.Box(x - 0.02f, 0f, 0.17f, x + 0.02f, 0.38f, 0.215f); if (f.L == 0 && x != 0f) f.Pipe(0.014f, 6, true, 0.014f, V(x, 0.42f, 0.2f), V(x, 0.62f, 0.2f), V(x, 0.64f, 0.12f), V(x, 0.64f, -0.26f)); }
    }
    static void Parasol(Forge f)
    { f.Of(Galv, 0.5f).Lathe(0f, 0f, 14, false, P(0.26f, 0f), P(0.26f, 0.05f), P(0.03f, 0.09f), P(0.022f, 2.62f), P(0f, 2.64f)); Color c = new Color(0.80f, 0.74f, 0.62f); const float R = 1.45f; for (int i = 0; i < 8; i++) { float a = i * Mathf.PI * 0.25f, b = a + Mathf.PI * 0.25f; Vector3 A = V(Mathf.Cos(a) * R, 2.14f, Mathf.Sin(a) * R), B = V(Mathf.Cos(b) * R, 2.14f, Mathf.Sin(b) * R), T = V(0f, 2.58f, 0f), M = (A + B) * 0.5f + Y * 0.03f; f.Of(i % 2 == 0 ? c : c * 0.93f, 0.05f); f.Both(T, T, B, M); f.Both(T, T, M, A); f.Both(A, M, M - Y * 0.14f, A - Y * 0.16f); f.Both(M, B, B - Y * 0.16f, M - Y * 0.14f); if (f.L == 0) f.Of(Galv, 0.5f).Rod(V(0f, 2.10f, 0f), A * 0.62f + V(0f, 2.14f * 0.38f + 0.13f, 0f), 0.007f, 0.007f, 4, false); } }
    static void StringLights(Forge f, Material lit)
    {   // 14 m of lights on a wire, along x, hung at 0,0,0 +- 7 (place it at the height of the hooks)
        var p = new List<Vector3>(); int n = f.L == 2 ? 6 : 14; for (int i = 0; i <= n; i++) { float t = i / (float)n * 2f - 1f; p.Add(V(t * 7f, -0.75f * (1f - t * t), 0f)); } f.Of(Black, 0.2f).Pipe(0.008f, 4, false, 0.008f, p.ToArray()); int k = f.L == 2 ? 7 : 19; for (int i = 1; i < k; i++) { float t = i / (float)k * 2f - 1f; float x = t * 7f, y = -0.75f * (1f - t * t); if (f.L < 2) f.Of(Black, 0.2f).Lathe(x, 0f, 6, false, P(0.014f, y - 0.05f), P(0.016f, y)); f.Of(lit).Lathe(x, 0f, 8, false, P(0f, y - 0.13f), P(0.026f, y - 0.115f), P(0.034f, y - 0.09f), P(0.014f, y - 0.05f)); }
    }
    static void Beacon(Forge f, Material lit)
    {   // the striped post with an amber globe at a zebra crossing
        for (int i = 0; i < 6; i++) f.Of(i % 2 == 0 ? Black : White, 0.35f).Lathe(0f, 0f, 14, false, P(0.045f, i * 0.42f), P(0.045f, (i + 1) * 0.42f)); f.Of(Graphite, 0.3f).Lathe(0f, 0f, 14, false, P(0.045f, 2.52f), P(0.07f, 2.54f), P(0.07f, 2.58f)); f.Of(new Color(0.95f, 0.50f, 0.03f), 0.7f).Lathe(0f, 0f, 18, false, P(0.06f, 2.58f), P(0.13f, 2.64f), P(0.15f, 2.73f), P(0.13f, 2.82f), P(0.06f, 2.88f), P(0f, 2.89f)); f.Of(Concrete).Lathe(0f, 0f, 12, false, P(0.16f, 0f), P(0.15f, 0.02f), P(0.045f, 0.03f));
    }
    static void Refuge(Forge f)
    {   // the island in the middle of a crossing: two rounded noses along z, the way through between them; 1.1 m wide
        foreach (float s in new[] { -1f, 1f })
        {
            int n = f.L == 0 ? 10 : 5; var o = new List<Vector2>(); const float W = 0.55f; for (int i = 0; i <= n; i++) { float a = i * Mathf.PI / n; o.Add(P(Mathf.Cos(a) * W, 3.1f + Mathf.Sin(a) * W)); } o.Add(P(-W, 1.6f)); o.Add(P(W, 1.6f)); int c = o.Count; f.Of(Pale, 0.1f); for (int i = 0; i < c; i++) { Vector2 a = o[i], b = o[(i + 1) % c]; Vector3 A = V(a.x, 0f, a.y * s), B = V(b.x, 0f, b.y * s), A1 = V(a.x * 0.96f, 0.15f, (a.y * 0.96f + 0.1f) * s), B1 = V(b.x * 0.96f, 0.15f, (b.y * 0.96f + 0.1f) * s), M = V(0f, 0.15f, 2.4f * s); if (s > 0f) { f.Face(B, B1, A1, A); f.Of(Concrete, 0.1f).Face(M, A1, A1, B1); f.Of(Pale, 0.1f); f.Face(M, B1, A1, A1); } else { f.Face(A, A1, B1, B); f.Face(M, A1, B1, B1); } }
            // a bollard with the arrow that says which way to pass
            f.Of(White, 0.4f).Lathe(0f, 3.1f * s, 14, false, P(0.12f, 0.15f), P(0.11f, 0.95f), P(0.05f, 1.0f), P(0f, 1.0f)); f.Of(Amber, 0.4f).Lathe(0f, 3.1f * s, 14, false, P(0.1215f, 0.35f), P(0.118f, 0.50f)); Vector2 u = P(0.5f, 0.75f); f.Of(Signs).Pic(V(0f, 0.75f, 3.1f * s + s * 0.13f), 0.21f, 0.21f, Z * s, u + P(0.035f, 0.035f), u + P(0.215f, 0.215f)); if (f.L < 2) f.Of(new Color(0.60f, 0.42f, 0.10f), 0.2f).Box(-0.5f, 0.0f, s > 0 ? 1.18f : -1.55f, 0.5f, 0.02f, s > 0 ? 1.55f : -1.18f);
        }
    }

    // ---------- roofs ----------
    static Vector2[] Curve(float w, float y, float rise, int n) { var p = new Vector2[n + 1]; for (int i = 0; i <= n; i++) { float t = i / (float)n * 2f - 1f; p[i] = P(t * w, y + rise * (1f - t * t)); } return p; }
    // a bus shelter 6 m long: +z the road. Its texts (lines, times) are written by the buses.
    static void Shelter(Forge f, Material lit)
    {
        int n = f.L == 0 ? 10 : f.L == 1 ? 5 : 2; f.At(0f, 0f, 0f, 90f);   // (the sheet runs along its own z: turned, so that it runs along the kerb)
        f.Of(new Color(0.80f, 0.82f, 0.82f), 0.5f).Sheet(-3.15f, 3.15f, 0.05f, Curve(0.92f, 2.62f, 0.16f, n)); f.At(); f.Of(Graphite, 0.45f); foreach (float s in new[] { -1f, 1f }) f.Box(-3.17f, 2.53f, s * 0.90f - 0.03f, 3.17f, 2.63f, s * 0.90f + 0.03f, 0.01f);
        foreach (float x in new[] { -2.7f, 0f, 2.7f }) { f.Of(Graphite, 0.45f).Lathe(x, -0.62f, 12, false, P(0.09f, 0f), P(0.09f, 0.015f), P(0.045f, 0.02f), P(0.045f, 2.60f)); if (f.L < 2) f.Pipe(0.03f, 6, true, 0.018f, V(x, 2.25f, -0.62f), V(x, 2.52f, -0.35f), V(x, 2.60f, 0.35f), V(x, 2.56f, 0.86f)); }
        // back: glass between the posts, with a band one can see
        foreach (float x in new[] { -1.35f, 1.35f }) { f.Of(Glass).Box(x - 1.25f, 0.28f, -0.626f, x + 1.25f, 2.25f, -0.614f); if (f.L < 2) { f.Of(Graphite, 0.45f).Box(x - 1.28f, 2.25f, -0.64f, x + 1.28f, 2.29f, -0.60f).Box(x - 1.28f, 0.24f, -0.64f, x + 1.28f, 0.28f, -0.60f); f.Of(White, 0.2f); int k = f.L == 0 ? 14 : 0; for (int i = 0; i < k; i++) f.Box(x - 1.15f + i * 0.17f, 1.40f, -0.611f, x - 1.08f + i * 0.17f, 1.47f, -0.609f); } }
        // the lit poster at one end, on both faces
        f.Of(Graphite, 0.45f).Box(-3.07f, 0.18f, -0.62f, -2.93f, 2.15f, 0.62f, 0.02f); Vector2 a = P(0.5f, 0f), b = P(0.75f, 0f); f.Of(Signs).Pic(V(-3.075f, 1.18f, 0f), 1.1f, 1.75f, -X, a + P(0.002f, 0.002f), a + P(0.248f, 0.248f)).Pic(V(-2.925f, 1.18f, 0f), 1.1f, 1.75f, X, b + P(0.002f, 0.002f), b + P(0.248f, 0.248f));
        // seats: a bar of steel mesh with rests between
        f.Of(Galv, 0.55f).Box(-1.9f, 0.43f, -0.48f, 1.5f, 0.46f, -0.12f, 0.01f); if (f.L < 2) { foreach (float x in new[] { -1.9f, -0.77f, 0.36f, 1.5f }) f.Pipe(0.014f, 6, false, 0.014f, V(x, 0.45f, -0.46f), V(x, 0.68f, -0.44f), V(x, 0.68f, -0.18f), V(x, 0.45f, -0.14f)); foreach (float x in new[] { -1.6f, 1.2f }) f.Lathe(x, -0.30f, 8, false, P(0.08f, 0f), P(0.08f, 0.012f), P(0.03f, 0.015f), P(0.03f, 0.43f)); }
        // the panel for maps and times (empty: the buses write on it), lights under the roof
        f.Of(Graphite, 0.45f).Box(1.75f, 0.85f, -0.60f, 2.55f, 2.05f, -0.55f, 0.012f); f.Of(White, 0.3f).Box(1.80f, 0.90f, -0.552f, 2.50f, 2.00f, -0.545f); f.Of(lit).Box(-2.4f, 2.70f, -0.06f, 2.4f, 2.725f, 0.06f);
    }
    // three metres of covered walkway along x: posts at one side, a curved roof with a gutter, 2.7 m wide; +z the side of the posts
    static void Link(Forge f, Material lit)
    {
        int n = f.L == 0 ? 10 : f.L == 1 ? 5 : 2; f.At(0f, 0f, 0f, 90f); f.Of(new Color(0.83f, 0.85f, 0.84f), 0.45f).Sheet(-1.51f, 1.51f, 0.035f, Curve(1.42f, 2.78f, 0.30f, n)); f.At(); f.Of(new Color(0.52f, 0.55f, 0.56f), 0.45f);
        foreach (float s in new[] { -1f, 1f }) { f.Of(new Color(0.52f, 0.55f, 0.56f), 0.45f).Box(-1.51f, 2.70f, s * 1.42f - 0.05f, 1.51f, 2.80f, s * 1.42f + 0.05f, 0.008f); }
        foreach (float z in new[] { 1.28f, -1.28f }) { if (z < 0f) continue; f.Lathe(0f, z, 12, false, P(0.10f, 0f), P(0.10f, 0.015f), P(0.055f, 0.02f), P(0.055f, 2.72f)); Bolts(f, 0.08f, 4, 0.015f); }
        f.Of(new Color(0.52f, 0.55f, 0.56f), 0.45f).Pipe(0.045f, 8, true, 0.03f, V(0f, 2.30f, 1.28f), V(0f, 2.72f, 0.95f), V(0f, 2.96f, 0.2f), V(0f, 2.94f, -0.6f), V(0f, 2.74f, -1.40f)); if (f.L == 0) f.Rod(V(0.07f, 2.72f, 1.36f), V(0.07f, 0.12f, 1.36f), 0.028f, 0.028f, 8); f.Of(lit).Box(-0.75f, 2.985f, -0.05f, 0.75f, 3.01f, 0.05f);
    }
    public const float BRIDGE_Y = 5.75f, BRIDGE_X = 8.05f, STAIR_RUN = 9.9f;   // deck above the pavement, stairs beside the road's middle, length of the stairs
    // a footbridge over a road of 14 m: the deck along x, stairs down along +z on both sides (they stand on the green strips); the foot is the middle of the road at pavement height
    static void Bridge(Forge f, Material lit)
    {
        const float D = BRIDGE_Y, W = 1.05f, E = BRIDGE_X + 1.0f; f.Of(Pale, 0.05f).Box(-E, D - 0.30f, -W, E, D, W, 0.02f); f.Box(-E + 0.4f, D - 0.72f, -0.42f, E - 0.4f, D - 0.30f, 0.42f, 0.03f);
        foreach (float s in new[] { -1f, 1f })
        {
            f.Of(Pale, 0.05f).Box(s * BRIDGE_X - 0.30f, -0.1f, -0.42f, s * BRIDGE_X + 0.30f, D - 0.68f, 0.42f, 0.06f); f.Box(s * BRIDGE_X - 0.36f, D - 0.95f, -0.9f, s * BRIDGE_X + 0.36f, D - 0.28f, 0.9f, 0.05f);
            // stairs: two flights with a landing
            float x0 = s * BRIDGE_X - 0.85f, x1 = s * BRIDGE_X + 0.85f; const int STEPS = 34; float rise = D / STEPS, y = D, z = W; float mid = 0f; for (int i = 1; i <= STEPS; i++) { bool rest = i == 17; float t = rest ? 1.2f : 0.265f; y -= rise; if (f.L < 2 || i % 2 == 0) { f.Of(Concrete, 0.05f); f.Face(V(x0, y, z), V(x0, y + rise * (f.L == 2 ? 2 : 1), z), V(x1, y + rise * (f.L == 2 ? 2 : 1), z), V(x1, y, z)); f.Face(V(x1, y, z), V(x1, y + rise, z), V(x0, y + rise, z), V(x0, y, z)); f.Face(V(x0, y, z), V(x0, y, z + t), V(x1, y, z + t), V(x1, y, z)); if (f.L == 0 && i < STEPS) f.Of(Amber, 0.2f).Face(V(x0 + 0.05f, y + 0.002f, z + t - 0.05f), V(x0 + 0.05f, y + 0.002f, z + t), V(x1 - 0.05f, y + 0.002f, z + t), V(x1 - 0.05f, y + 0.002f, z + t - 0.05f)); } z += t; if (rest) mid = z - 0.6f; }
            float half = D - rise * 17f, zm0 = W + 16f * 0.265f, zm1 = zm0 + 1.2f, zend = zm1 + 17f * 0.265f; f.Of(Pale, 0.05f); foreach (float x in new[] { x0, x1 }) { Slab(f, x, W, D, zm0, half + rise); Slab(f, x, zm0, half + rise, zm1, half + rise); Slab(f, x, zm1, half + rise, zend, 0.1f); }
            // the underside
            f.Of(Concrete * 0.85f); f.Face(V(x0, D - 0.3f, W), V(x1, D - 0.3f, W), V(x1, half - 0.2f, zm0), V(x0, half - 0.2f, zm0)); f.Face(V(x0, half - 0.2f, zm0), V(x1, half - 0.2f, zm0), V(x1, half - 0.2f, zm1), V(x0, half - 0.2f, zm1)); f.Face(V(x0, half - 0.2f, zm1), V(x1, half - 0.2f, zm1), V(x1, -0.02f, zend - 0.4f), V(x0, -0.02f, zend - 0.4f)); f.Of(Pale, 0.05f).Box(s * BRIDGE_X - 0.2f, -0.1f, mid - 0.25f, s * BRIDGE_X + 0.2f, half - 0.15f, mid + 0.25f, 0.04f);
            // hand rails down the stairs
            f.Of(Galv, 0.6f); foreach (float x in new[] { x0 + 0.05f, x1 - 0.05f }) { f.Pipe(0.024f, 8, true, 0.024f, V(x, D + 1.0f, W - 0.05f), V(x, half + rise + 1.0f, zm0), V(x, half + rise + 1.0f, zm1), V(x, 1.0f, zend), V(x, 1.0f, zend + 0.25f)); f.Pipe(0.016f, 6, false, 0.016f, V(x, D + 0.55f, W), V(x, half + rise + 0.55f, zm0), V(x, half + rise + 0.55f, zm1), V(x, 0.6f, zend)); if (f.L < 2) for (int i = 0; i <= 12; i++) { float zz = Mathf.Lerp(W, zend, i / 12f), yy = zz < zm0 ? Mathf.Lerp(D, half + rise, Mathf.InverseLerp(W, zm0, zz)) : zz < zm1 ? half + rise : Mathf.Lerp(half + rise, 0f, Mathf.InverseLerp(zm1, zend, zz)); f.Rod(V(x, yy - 0.05f, zz), V(x, yy + 1.0f, zz), 0.017f, 0.017f, 6, false); } }
            f.Of(Amber, 0.2f); if (f.L < 2) f.Box(x0 + 0.1f, 0f, zend + 0.15f, x1 - 0.1f, 0.012f, zend + 0.55f);
        }
        // the deck's sides: a parapet with a trough for the bougainvillea, rails above; a roof over it all
        foreach (float s in new[] { -1f, 1f })
        {
            float a = -E, b = E; if (s > 0f) { a = -BRIDGE_X + 0.85f; b = BRIDGE_X - 0.85f; } f.Of(Pale, 0.05f).Box(a, D, s * W - 0.05f, b, D + 0.45f, s * W + 0.05f, 0.015f); f.Box(a, D + 0.10f, s > 0 ? W + 0.05f : -W - 0.35f, b, D + 0.42f, s > 0 ? W + 0.35f : -W - 0.05f, 0.03f); f.Of(Galv, 0.6f).Rod(V(a, D + 1.1f, s * W), V(b, D + 1.1f, s * W), 0.026f, 0.026f, 8); if (f.L < 2) { f.Rod(V(a, D + 0.78f, s * W), V(b, D + 0.78f, s * W), 0.014f, 0.014f, 6); for (float x = a; x <= b + 0.01f; x += (b - a) / 9f) f.Rod(V(x, D + 0.45f, s * W), V(x, D + 1.1f, s * W), 0.018f, 0.018f, 6, false); }
        }
        foreach (float s in new[] { -1f, 1f }) { f.Of(Pale, 0.05f).Box(s * E - 0.05f, D, -W, s * E + 0.05f, D + 1.1f, W, 0.015f); }
        f.Of(Graphite, 0.45f); for (int i = 0; i < 5; i++) { float x = Mathf.Lerp(-E + 0.3f, E - 0.3f, i / 4f); f.Rod(V(x, D, -W + 0.03f), V(x, D + 2.55f, -W + 0.03f), 0.05f, 0.045f, 10, false); f.Pipe(0.04f, 8, true, 0.025f, V(x, D + 2.35f, -W + 0.03f), V(x, D + 2.62f, -W + 0.4f), V(x, D + 2.70f, W * 0.4f), V(x, D + 2.62f, W + 0.15f)); }
        f.At(0f, 0f, 0f, 90f); f.Of(new Color(0.83f, 0.85f, 0.84f), 0.45f).Sheet(-E - 0.2f, E + 0.2f, 0.04f, Curve(1.3f, D + 2.62f, 0.2f, f.L == 0 ? 10 : 4)); f.At(); for (int i = 0; i < 4; i++) { float x = Mathf.Lerp(-E + 2.2f, E - 2.2f, i / 3f); f.Of(lit).Box(x - 0.6f, D + 2.74f, -0.05f, x + 0.6f, D + 2.765f, 0.05f); }
    }
    static void Slab(Forge f, float x, float z0, float y0, float z1, float y1) { float t = 0.07f; foreach (float s in new[] { -1f, 1f }) { f.Both(V(x + s * t, y0 - 0.42f, z0), V(x + s * t, y0 + 0.12f, z0), V(x + s * t, y1 + 0.12f, z1), V(x + s * t, y1 - 0.42f, z1)); } f.Face(V(x - t, y0 + 0.12f, z0), V(x - t, y1 + 0.12f, z1), V(x + t, y1 + 0.12f, z1), V(x + t, y0 + 0.12f, z0)); f.Face(V(x - t, y0 - 0.42f, z0), V(x + t, y0 - 0.42f, z0), V(x + t, y1 - 0.42f, z1), V(x - t, y1 - 0.42f, z1)); }
}
