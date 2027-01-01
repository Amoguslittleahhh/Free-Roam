using UnityEngine;

// Sights one can really aim over. The models came with lumps where the sights should be: here each gun gets its own kind, at true size: three-dot notch and post (Glock), drum with an aperture and a post (submachine gun),
// carrying-handle peep and a post between ears (M16), open notch on a sliding leaf and a round post between ears (AK), ghost ring and a bright bead (shotgun), a reflex window (P90). The scope of the AWM is the model's own.
public static class GunSights
{
    static Material steel, white, orange, glass;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { steel = white = orange = glass = body = lens = pane = null; made.Clear(); }
    public static void Fit(string id, Transform gun, GunKit.Info i)
    {
        if (!steel) { steel = GameKit.Mat(new Color(0.045f, 0.045f, 0.048f), 0.30f, 0.35f, key: "sightsteel"); white = GameKit.Glow(new Color(0.85f, 0.88f, 0.82f), new Color(0.75f, 0.85f, 0.70f) * 0.55f); orange = GameKit.Glow(new Color(1f, 0.42f, 0.08f), new Color(1f, 0.32f, 0.05f) * 0.9f); }
        var m = new GameKit.MB(); var dots = new GameKit.MB(); Material mark = white; float y = i.sightY, zr = i.sightZ;
        void Box(float x0, float x1, float y0, float y1, float z0, float z1) => m.Box(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), 1f, 1f, true, true);
        // a ring with its hole along the barrel: what is seen through is round
        void Ring(float cy, float inner, float outer, float z0, float z1)
        {
            const int N = 24; for (int k = 0; k < N; k++)
            {
                float a = k * 2f * Mathf.PI / N, b = (k + 1) * 2f * Mathf.PI / N; Vector3 P(float r, float q, float z) => new Vector3(Mathf.Cos(q) * r, cy + Mathf.Sin(q) * r, z); Vector2 o = Vector2.zero; Vector3 n = new Vector3(Mathf.Cos((a + b) * 0.5f), Mathf.Sin((a + b) * 0.5f), 0f);
                m.Quad(P(inner, b, z0), P(outer, b, z0), P(outer, a, z0), P(inner, a, z0), Vector3.back, o, o, o, o); m.Quad(P(inner, a, z1), P(outer, a, z1), P(outer, b, z1), P(inner, b, z1), Vector3.forward, o, o, o, o);
                m.Quad(P(outer, b, z0), P(outer, b, z1), P(outer, a, z1), P(outer, a, z0), n, o, o, o, o); m.Quad(P(inner, a, z0), P(inner, a, z1), P(inner, b, z1), P(inner, b, z0), -n, o, o, o, o);
            }
        }
        void Dot(float x, float cy, float r, float z) { const int N = 10; for (int k = 0; k < N; k++) { float a = k * 2f * Mathf.PI / N, b = (k + 1) * 2f * Mathf.PI / N; Vector3 c = new Vector3(x, cy, z), p = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * r, q = c + new Vector3(Mathf.Cos(b), Mathf.Sin(b)) * r; dots.Quad(c, q, p, c, Vector3.back, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); } }
        switch (id)
        {
            case "glock17": y = 0.0676f; zr = -0.080f;
                Box(-0.0095f, -0.0019f, 0.0600f, y, zr, zr + 0.007f); Box(0.0019f, 0.0095f, 0.0600f, y, zr, zr + 0.007f); Box(-0.0019f, 0.0019f, 0.0600f, 0.0636f, zr, zr + 0.007f); Box(-0.0017f, 0.0017f, 0.0600f, y, 0.078f, 0.084f);
                Dot(-0.0050f, 0.0650f, 0.0010f, zr - 0.0002f); Dot(0.0050f, 0.0650f, 0.0010f, zr - 0.0002f); Dot(0f, 0.0655f, 0.0011f, 0.0778f); break;
            case "mp5": y = 0.1600f; zr = -0.060f; Ring(y, 0.0034f, 0.0085f, zr, zr + 0.006f); Box(-0.0070f, 0.0070f, 0.1440f, y - 0.0070f, zr, zr + 0.006f); Box(-0.0011f, 0.0011f, 0.1440f, y, 0.258f, 0.262f); Ring(y - 0.001f, 0.0115f, 0.0135f, 0.252f, 0.268f); break;
            case "m16a4": y = 0.1790f; zr = -0.160f; Ring(y, 0.0026f, 0.0065f, zr, zr + 0.004f); Box(-0.0050f, 0.0050f, 0.1490f, y - 0.0052f, zr, zr + 0.010f); foreach (float s in new[] { -1f, 1f }) Box(s * 0.0125f - 0.0012f, s * 0.0125f + 0.0012f, 0.1490f, y + 0.0060f, zr - 0.004f, zr + 0.016f); Box(-0.0120f, 0.0120f, 0.1490f, 0.1530f, zr - 0.004f, zr + 0.016f);
                Box(-0.0010f, 0.0010f, 0.1700f, y, 0.312f, 0.315f); foreach (float s in new[] { -1f, 1f }) Box(s * 0.0082f - 0.0010f, s * 0.0082f + 0.0010f, 0.1690f, y + 0.0062f, 0.306f, 0.322f); Box(-0.0082f, 0.0082f, 0.1680f, 0.1715f, 0.306f, 0.322f); break;
            case "ak47": y = 0.1410f; zr = 0.040f; Box(-0.0085f, -0.0012f, 0.1210f, y, zr, zr + 0.004f); Box(0.0012f, 0.0085f, 0.1210f, y, zr, zr + 0.004f); Box(-0.0012f, 0.0012f, 0.1210f, y - 0.0026f, zr, zr + 0.004f); Box(-0.0080f, 0.0080f, 0.1200f, 0.1300f, zr, zr + 0.070f);
                m.Cylinder(new Vector3(0f, 0.1280f, 0.423f), new Vector3(0f, y, 0.423f), 0.0011f, 0.0011f, 10); foreach (float s in new[] { -1f, 1f }) Box(s * 0.0085f - 0.0011f, s * 0.0085f + 0.0011f, 0.1270f, y + 0.0055f, 0.415f, 0.431f); Box(-0.0085f, 0.0085f, 0.1260f, 0.1300f, 0.415f, 0.431f); break;
            case "r870": y = 0.0900f; zr = -0.090f; Ring(y, 0.0058f, 0.0080f, zr, zr + 0.004f); Box(-0.0050f, 0.0050f, 0.0660f, y - 0.0066f, zr, zr + 0.012f); Box(-0.0014f, 0.0014f, 0.0640f, y - 0.0010f, 0.402f, 0.418f); mark = orange; Dot(0f, y - 0.0016f, 0.0019f, 0.4018f); break;
            case "p90": y = 0.1120f; zr = 0.075f; foreach (float s in new[] { -1f, 1f }) Box(s * 0.0165f - 0.0012f, s * 0.0165f + 0.0012f, 0.0960f, y + 0.0130f, zr, zr + 0.022f); Box(-0.0165f, 0.0165f, y + 0.0118f, y + 0.0140f, zr, zr + 0.022f); Box(-0.0165f, 0.0165f, 0.0950f, y - 0.0115f, zr - 0.018f, zr + 0.026f);
                if (!glass) glass = GameKit.Transparent(new Color(0.55f, 0.72f, 0.66f, 0.10f), 0.95f); var g = new GameKit.MB(); g.Quad(new Vector3(-0.0155f, y - 0.0115f, zr + 0.016f), new Vector3(-0.0155f, y + 0.0118f, zr + 0.016f), new Vector3(0.0155f, y + 0.0118f, zr + 0.016f), new Vector3(0.0155f, y - 0.0115f, zr + 0.016f), Vector3.back, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); GameKit.Render(gun, "sight glass", g.ToMesh("sight glass"), glass, false).layer = Human.LAYER; break;
            default: return;
        }
        GameKit.Render(gun, "sights", m.ToMesh(id + " sights"), steel).layer = Human.LAYER; if (dots.Count > 0) GameKit.Render(gun, "sight marks", dots.ToMesh(id + " marks"), mark, false).layer = Human.LAYER;
        i.sightY = y; i.sightZ = zr;
    }

    // ---------- what can be mounted instead ----------
    public const int IRON = 0, DOT = 1, SCOPE = 2; static readonly System.Collections.Generic.Dictionary<string, Mesh> made = new System.Collections.Generic.Dictionary<string, Mesh>(); static Material body, lens, pane;
    public static bool Takes(string id, int optic) => optic == IRON || (optic == DOT ? id is "glock17" or "mp5" or "m16a4" or "ak47" or "r870" : optic == SCOPE && id is "mp5" or "m16a4" or "ak47" or "p90");
    public static string Name(string id, int optic) => optic == DOT ? "Red dot" : optic == SCOPE ? id == "ak47" ? "4x PSO scope" : id == "mp5" ? "4x claw scope" : "4x combat scope" : id == "awm" ? "4-12x scope" : id == "sar21" ? "Built-in 1.5x scope" : id == "p90" ? "Reflex sight" : "Iron sights";
    // the top of each gun where it sits: height, and where its rear end is
    static (float y, float z) Rail(string id) => id switch { "glock17" => (0.0605f, -0.078f), "mp5" => (0.135f, -0.030f), "m16a4" => (0.150f, -0.215f), "ak47" => (0.1235f, -0.130f), "r870" => (0.068f, -0.130f), "p90" => (0.094f, 0.060f), _ => (0.1f, 0f) };
    // puts it on and returns the point the eye looks through
    public static Vector3 Mount(Transform gun, GunKit.Info i, string id, int optic)
    {
        if (optic == IRON || !Takes(id, optic)) return new Vector3(i.sightX, i.sightY, i.sightZ); foreach (var n in new[] { "sights", "sight marks", "sight glass" }) foreach (Transform t in gun) if (t.name == n) t.gameObject.SetActive(false);
        if (!body) { body = GameKit.Mat(new Color(0.030f, 0.031f, 0.033f), 0.42f, 0.25f, key: "opticbody"); lens = GameKit.Mat(new Color(0.02f, 0.03f, 0.07f), 0.96f, 0.6f, key: "opticlens"); pane = GameKit.Transparent(new Color(0.45f, 0.62f, 0.72f, 0.07f), 0.95f); }
        bool small = id == "glock17"; var (y, z) = Rail(id); float up = id == "m16a4" ? 0.014f : id == "mp5" ? 0.010f : 0f, h = optic == SCOPE ? 0.030f : small ? 0.0165f : 0.027f; var root = new GameObject("optic").transform; root.SetParent(gun, false); root.localPosition = new Vector3(0f, y + h + up, z); string k = optic + (small ? "s" : "");
        void Part(string what, Material m, bool shadow) { if (!made.TryGetValue(k + what, out var q) || !q) { var mb = new GameKit.MB(); if (optic == SCOPE) Scope(mb, what); else Reflex(mb, what, small); made[k + what] = q = mb.ToMesh("optic " + k + what); } GameKit.Render(root, what, q, m, shadow).layer = Human.LAYER; }
        if (up > 0f) { if (!made.TryGetValue("riser", out var q) || !q) { var mb = new GameKit.MB(); mb.Box(new Vector3(-0.0095f, -0.5f, 0f), new Vector3(0.0095f, 0.5f, 1f), 1f, 1f, true, true); made["riser"] = q = mb.ToMesh("riser"); } var t = GameKit.Render(root, "riser", q, body).transform; t.gameObject.layer = Human.LAYER; float len = optic == SCOPE ? 0.058f : 0.040f; t.localPosition = new Vector3(0f, -h - up * 0.5f, optic == SCOPE ? 0.042f : 0.008f); t.localScale = new Vector3(1f, up + 0.006f, len); }   // over the front sight, which on this rifle does not fold
        Part("body", body, true); if (optic == SCOPE) Part("lens", lens, false); else Part("pane", pane, false); return root.localPosition;
    }
    // a turned tube: the profile (distance along, radius) run round the axis, smooth across, hard at the ends
    static void Turned(GameKit.MB m, float cx, float cy, bool inside, params Vector2[] p)
    {
        const int N = 40; for (int j = 0; j + 1 < p.Length; j++) for (int q = 0; q < N; q++)
        {
            float a = q * 2f * Mathf.PI / N, b = (q + 1) * 2f * Mathf.PI / N; Vector3 A(float t, int e) => new Vector3(cx + Mathf.Cos(t) * p[e].y, cy + Mathf.Sin(t) * p[e].y, p[e].x); Vector2 d = (p[j + 1] - p[j]).normalized; Vector3 R(float t) { var n = new Vector3(Mathf.Cos(t) * d.x, Mathf.Sin(t) * d.x, -d.y); return inside ? -n : n; } int i = m.v.Count;
            if (inside) { m.v.Add(A(a, j)); m.v.Add(A(a, j + 1)); m.v.Add(A(b, j + 1)); m.v.Add(A(b, j)); m.n.Add(R(a)); m.n.Add(R(a)); m.n.Add(R(b)); m.n.Add(R(b)); } else { m.v.Add(A(b, j)); m.v.Add(A(b, j + 1)); m.v.Add(A(a, j + 1)); m.v.Add(A(a, j)); m.n.Add(R(b)); m.n.Add(R(b)); m.n.Add(R(a)); m.n.Add(R(a)); }
            for (int c = 0; c < 4; c++) m.uv.Add(Vector2.zero); m.t.Add(i); m.t.Add(i + 1); m.t.Add(i + 2); m.t.Add(i); m.t.Add(i + 2); m.t.Add(i + 3);
        }
    }
    static Vector2 V(float z, float r) => new Vector2(z, r);
    static void Scope(GameKit.MB m, string what)
    {   // a short fixed-power scope, 15 cm long, in two rings on a rail mount
        if (what == "lens") { Turned(m, 0f, 0f, false, V(0.0062f, 0.0001f), V(0.0060f, 0.0155f)); Turned(m, 0f, 0f, false, V(0.1464f, 0.0190f), V(0.1462f, 0.0001f)); return; }
        Turned(m, 0f, 0f, false, V(0f, 0.0158f), V(0f, 0.0195f), V(0.030f, 0.0195f), V(0.040f, 0.0155f), V(0.098f, 0.0155f), V(0.116f, 0.0225f), V(0.150f, 0.0225f), V(0.150f, 0.0192f)); Turned(m, 0f, 0f, true, V(0f, 0.0158f), V(0.007f, 0.0155f)); Turned(m, 0f, 0f, true, V(0.1455f, 0.0190f), V(0.150f, 0.0192f));
        for (int k = 0; k < 2; k++) { float z = k == 0 ? 0.046f : 0.084f; Turned(m, 0f, 0f, false, V(z, 0.0155f), V(z, 0.0185f), V(z + 0.012f, 0.0185f), V(z + 0.012f, 0.0155f)); m.Box(new Vector3(-0.0085f, -0.0300f, z), new Vector3(0.0085f, -0.0150f, z + 0.012f), 1f, 1f, true, true); }
        m.Box(new Vector3(-0.0105f, -0.0305f, 0.040f), new Vector3(0.0105f, -0.0235f, 0.102f), 1f, 1f, true, true); m.Cylinder(new Vector3(0f, 0.014f, 0.071f), new Vector3(0f, 0.0265f, 0.071f), 0.0085f, 0.0080f, 20); m.Cylinder(new Vector3(0.014f, 0f, 0.071f), new Vector3(0.0255f, 0f, 0.071f), 0.0085f, 0.0080f, 20);
    }
    // an open red dot: a window with round corners in a thin hood on a low base; the dot itself is drawn where the barrel points (BodyView.Paint)
    static void Reflex(GameKit.MB m, string what, bool small)
    {
        float w = small ? 0.0115f : 0.0175f, h = small ? 0.0095f : 0.0150f, t = small ? 0.0016f : 0.0022f, c = small ? 0.0045f : 0.0060f, z0 = small ? 0.010f : 0.018f, z1 = small ? 0.021f : 0.042f, low = small ? -0.0165f : -0.027f; const int S = 9; var inner = new Vector2[S * 4]; var outer = new Vector2[S * 4];
        for (int q = 0; q < 4; q++) for (int k = 0; k < S; k++) { float a = (q + k / (S - 1f)) * Mathf.PI * 0.5f; Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), o = new Vector2((q == 0 || q == 3 ? 1f : -1f) * (w - c), (q < 2 ? 1f : -1f) * (h - c)); inner[q * S + k] = o + d * c; outer[q * S + k] = o + d * (c + t); }
        int N = inner.Length; Vector3 P(Vector2 v, float z) => new Vector3(v.x, v.y, z); Vector2 u = Vector2.zero;
        for (int k = 0; k < N; k++)
        {
            int b = (k + 1) % N; if (what == "pane") { m.Quad(P(inner[b], z0 + 0.003f), P(inner[k], z0 + 0.003f), P(Vector2.zero, z0 + 0.003f), P(Vector2.zero, z0 + 0.003f), Vector3.back, u, u, u, u); continue; }
            Vector2 n = (new Vector2(outer[b].y - outer[k].y, outer[k].x - outer[b].x)).normalized; m.Quad(P(inner[b], z0), P(outer[b], z0), P(outer[k], z0), P(inner[k], z0), Vector3.back, u, u, u, u); m.Quad(P(inner[k], z1), P(outer[k], z1), P(outer[b], z1), P(inner[b], z1), Vector3.forward, u, u, u, u); m.Quad(P(outer[b], z0), P(outer[b], z1), P(outer[k], z1), P(outer[k], z0), n, u, u, u, u); m.Quad(P(inner[k], z0), P(inner[k], z1), P(inner[b], z1), P(inner[b], z0), -n, u, u, u, u);
        }
        if (what == "pane") return; float half = small ? 0.0115f : 0.0125f; m.Box(new Vector3(-half, low, small ? 0f : 0.002f), new Vector3(half, -h - t * 0.5f, z1 + (small ? 0.004f : 0.016f)), 1f, 1f, true, true); if (!small) { m.Box(new Vector3(-0.0150f, low, 0.006f), new Vector3(0.0150f, low + 0.0060f, 0.050f), 1f, 1f, true, true); m.Cylinder(new Vector3(0.0120f, -0.0215f, 0.030f), new Vector3(0.0185f, -0.0215f, 0.030f), 0.0050f, 0.0050f, 16); }
    }
}
