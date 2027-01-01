using UnityEngine;

// Sights one can really aim over. The models came with lumps where the sights should be: here each gun gets its own kind, at true size: a white U round the notch and a white dot on the post (Glock), drum with an aperture and a post (submachine gun),
// carrying-handle peep and a post between ears (M16), open notch on a sliding leaf and a round post between ears (AK), ghost ring and a bright bead (shotgun), a reflex window (P90). The scope of the AWM is the model's own.
public static class GunSights
{
    static Material steel, white, orange, glass;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { steel = white = orange = glass = body = lens = pane = null; made.Clear(); }
    public static void Fit(string id, Transform gun, GunKit.Info i)
    {
        if (!steel) { steel = GameKit.Mat(new Color(0.092f, 0.092f, 0.097f), 0.26f, 0f, key: "sightsteel"); white = GameKit.Glow(new Color(0.85f, 0.88f, 0.82f), new Color(0.75f, 0.85f, 0.70f) * 0.55f); orange = GameKit.Glow(new Color(1f, 0.42f, 0.08f), new Color(1f, 0.32f, 0.05f) * 0.9f); }
        var m = new GameKit.MB(); var dots = new GameKit.MB(); Material mark = white; float y = i.sightY, zr = i.sightZ;
        void Box(float x0, float x1, float y0, float y1, float z0, float z1) => m.Box(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), 1f, 1f, true, true);
        // a ring with its hole along the barrel, or a piece of one (degrees from the right, counter-clockwise)
        void Arc(float cy, float inner, float outer, float z0, float z1, float from, float to)
        {
            bool whole = to - from > 359f; int N = Mathf.Max(6, Mathf.RoundToInt((to - from) / 7.5f)); Vector3 P(float r, float q, float z) => new Vector3(Mathf.Cos(q) * r, cy + Mathf.Sin(q) * r, z); Vector2 o = Vector2.zero; for (int k = 0; k < N; k++)
            {
                float a = (from + (to - from) * k / N) * Mathf.Deg2Rad, b = (from + (to - from) * (k + 1) / N) * Mathf.Deg2Rad; Vector3 n = new Vector3(Mathf.Cos((a + b) * 0.5f), Mathf.Sin((a + b) * 0.5f), 0f);
                m.Quad(P(inner, b, z0), P(outer, b, z0), P(outer, a, z0), P(inner, a, z0), Vector3.back, o, o, o, o); m.Quad(P(inner, a, z1), P(outer, a, z1), P(outer, b, z1), P(inner, b, z1), Vector3.forward, o, o, o, o);
                m.Quad(P(outer, b, z0), P(outer, b, z1), P(outer, a, z1), P(outer, a, z0), n, o, o, o, o); m.Quad(P(inner, a, z0), P(inner, a, z1), P(inner, b, z1), P(inner, b, z0), -n, o, o, o, o);
                if (whole) continue; if (k == 0) { Vector3 e = new Vector3(Mathf.Sin(a), -Mathf.Cos(a)); m.Quad(P(inner, a, z0), P(outer, a, z0), P(outer, a, z1), P(inner, a, z1), e, o, o, o, o); } if (k == N - 1) { Vector3 e = new Vector3(-Mathf.Sin(b), Mathf.Cos(b)); m.Quad(P(inner, b, z1), P(outer, b, z1), P(outer, b, z0), P(inner, b, z0), e, o, o, o, o); }
            }
        }
        void Ring(float cy, float inner, float outer, float z0, float z1) => Arc(cy, inner, outer, z0, z1, 0f, 360f);
        // a plate of any outline (given clockwise as the shooter sees it), and one with a round hole through it
        void Edge(Vector2[] p, float z0, float z1) { Vector2 o = Vector2.zero; for (int k = 0; k < p.Length; k++) { Vector2 a = p[k], b = p[(k + 1) % p.Length]; if ((b - a).sqrMagnitude < 1e-10f) continue; Vector2 n = new Vector2(-(b.y - a.y), b.x - a.x).normalized; m.Quad(new Vector3(a.x, a.y, z0), new Vector3(a.x, a.y, z1), new Vector3(b.x, b.y, z1), new Vector3(b.x, b.y, z0), n, o, o, o, o); } }
        void Solid(float z0, float z1, params Vector2[] p)
        {
            Vector2 c = Vector2.zero, o = Vector2.zero; foreach (var q in p) c += q / p.Length; for (int k = 0; k < p.Length; k++) { Vector2 a = p[k], b = p[(k + 1) % p.Length]; Vector3 A(Vector2 v, float z) => new Vector3(v.x, v.y, z); m.Quad(A(c, z0), A(a, z0), A(b, z0), A(c, z0), Vector3.back, o, o, o, o); m.Quad(A(c, z1), A(b, z1), A(a, z1), A(c, z1), Vector3.forward, o, o, o, o); } Edge(p, z0, z1);
        }
        // a cheek beside the sight: its side view (distance along, height) is drawn with a round back, and it may lean in towards the top
        void Cheek(float e, float low, float high, float x0, float x1, float thick, float z0, float z1)
        {
            const int N = 14; Vector2 o = Vector2.zero; for (int k = 0; k < N; k++)
            {
                float a = k / (float)N, b = (k + 1) / (float)N; Vector3 At(float t, bool back, bool outer) { float h = Mathf.Lerp(low, high, t), cut = (z1 - z0) * 0.42f * (1f - Mathf.Sqrt(Mathf.Max(0f, 1f - t * t * t))); return new Vector3(e * (Mathf.Lerp(x0, x1, t * t) + (outer ? thick * 0.5f : -thick * 0.5f)), h, back ? z0 + cut : z1 - cut); }
                Vector3 lean = new Vector3(e, 0f, 0f); void Face(Vector3 p, Vector3 q, Vector3 r, Vector3 s, Vector3 n) { if (Vector3.Dot(Vector3.Cross(q - p, r - p), n) < 0f) { var y1 = q; q = s; s = y1; } m.Quad(p, q, r, s, n, o, o, o, o); }
                Vector3 nb = new Vector3(0f, At(b, true, true).z - At(a, true, true).z, -(At(b, true, true).y - At(a, true, true).y)).normalized, nf = new Vector3(0f, nb.y, -nb.z); Face(At(a, true, false), At(b, true, false), At(b, true, true), At(a, true, true), nb); Face(At(a, false, false), At(b, false, false), At(b, false, true), At(a, false, true), nf); Face(At(a, true, true), At(b, true, true), At(b, false, true), At(a, false, true), lean); Face(At(a, true, false), At(b, true, false), At(b, false, false), At(a, false, false), -lean);
                if (k == N - 1) Face(At(1f, true, false), At(1f, true, true), At(1f, false, true), At(1f, false, false), Vector3.up);
            }
        }
        void Plate(float cy, float inner, float z0, float z1, params Vector2[] p)
        {
            var at = new System.Collections.Generic.List<float>(); for (int k = 0; k < 48; k++) at.Add(k * Mathf.PI / 24f); Vector2 c = new Vector2(0f, cy), o = Vector2.zero; foreach (var q in p) at.Add(Mathf.Repeat(Mathf.Atan2(q.y - cy, q.x), 2f * Mathf.PI)); at.Sort();
            Vector2 Out(float ang) { Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)); float best = 1f; for (int k = 0; k < p.Length; k++) { Vector2 a = p[k] - c, e = p[(k + 1) % p.Length] - p[k]; float den = d.x * e.y - d.y * e.x; if (Mathf.Abs(den) < 1e-9f) continue; float t = (a.x * e.y - a.y * e.x) / den, w = (a.x * d.y - a.y * d.x) / den; if (t > 0f && w > -0.001f && w < 1.001f) best = Mathf.Min(best, t); } return c + d * best; }
            for (int k = 0; k < at.Count; k++)
            {
                float a = at[k], b = k + 1 < at.Count ? at[k + 1] : at[0] + 2f * Mathf.PI; if (b - a < 1e-4f) continue; Vector2 ia = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * inner, ib = c + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * inner, oa = Out(a + 1e-5f), ob = Out(b - 1e-5f); Vector3 A(Vector2 v, float z) => new Vector3(v.x, v.y, z); Vector3 n = -new Vector3(Mathf.Cos((a + b) * 0.5f), Mathf.Sin((a + b) * 0.5f));
                m.Quad(A(ib, z0), A(ob, z0), A(oa, z0), A(ia, z0), Vector3.back, o, o, o, o); m.Quad(A(ia, z1), A(oa, z1), A(ob, z1), A(ib, z1), Vector3.forward, o, o, o, o); m.Quad(A(ia, z0), A(ia, z1), A(ib, z1), A(ib, z0), n, o, o, o, o);
            }
            Edge(p, z0, z1);
        }
        void Dot(float x, float cy, float r, float z) { const int N = 20; for (int k = 0; k < N; k++) { float a = k * 2f * Mathf.PI / N, b = (k + 1) * 2f * Mathf.PI / N; Vector3 c = new Vector3(x, cy, z), p = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * r, q = c + new Vector3(Mathf.Cos(b), Mathf.Sin(b)) * r; dots.Quad(c, q, p, c, Vector3.back, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); } }
        switch (id)
        {
            case "glock17": y = 0.0676f; zr = -0.080f;
                Box(-0.0095f, -0.0019f, 0.0600f, y, zr, zr + 0.007f); Box(0.0019f, 0.0095f, 0.0600f, y, zr, zr + 0.007f); Box(-0.0019f, 0.0019f, 0.0600f, 0.0636f, zr, zr + 0.007f); Box(-0.0020f, 0.0020f, 0.0600f, y, 0.0690f, 0.0760f);   // (the post stands just before the lump the model has there)
                { float z = zr - 0.0002f; void Flat(float x0, float x1, float y0, float y1) => dots.Quad(new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z), Vector3.back, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); Flat(-0.0032f, -0.0023f, 0.0622f, y - 0.0003f); Flat(0.0023f, 0.0032f, 0.0622f, y - 0.0003f); Flat(-0.0023f, 0.0023f, 0.0622f, 0.0631f); } Dot(0f, 0.0656f, 0.0013f, 0.0687f); break;
            case "mp5": y = 0.1600f; zr = -0.060f;   // the drum: a short upright cylinder with notches in its rim, held between two low cheeks
                Plate(y, 0.0031f, zr, zr + 0.018f, V(-0.0098f, y - 0.016f), V(-0.0098f, y + 0.0062f), V(-0.0090f, y + 0.0070f), V(-0.0042f, y + 0.0070f), V(-0.0040f, y + 0.0054f), V(0.0040f, y + 0.0054f), V(0.0042f, y + 0.0070f), V(0.0090f, y + 0.0070f), V(0.0098f, y + 0.0062f), V(0.0098f, y - 0.016f));
                for (int q = -7; q <= 7; q++) Box(q * 0.00125f - 0.0004f, q * 0.00125f + 0.0004f, y - 0.0125f, y - 0.0065f, zr - 0.0004f, zr + 0.001f); foreach (float e in new[] { -1f, 1f }) Cheek(e, 0.1440f, y - 0.0035f, 0.0121f, 0.0118f, 0.0024f, zr - 0.002f, zr + 0.030f); Box(-0.0133f, 0.0133f, 0.1400f, 0.1465f, zr - 0.003f, zr + 0.034f);
                Box(-0.0010f, 0.0010f, 0.1440f, y, 0.258f, 0.262f); Ring(y - 0.001f, 0.0115f, 0.0135f, 0.252f, 0.268f); break;
            case "m16a4": y = 0.1790f; zr = -0.160f;   // a thin round leaf on a short neck between two cheeks with round tops, on a wide base
                Ring(y, 0.0026f, 0.0066f, zr, zr + 0.003f); Solid(zr, zr + 0.003f, V(-0.0036f, 0.1600f), V(-0.0036f, y - 0.0052f), V(0.0036f, y - 0.0052f), V(0.0036f, 0.1600f)); Solid(zr - 0.007f, zr + 0.019f, V(-0.0135f, 0.1480f), V(-0.0125f, 0.1610f), V(-0.0110f, 0.1640f), V(0.0110f, 0.1640f), V(0.0125f, 0.1610f), V(0.0135f, 0.1480f));
                foreach (float e in new[] { -1f, 1f }) Cheek(e, 0.1630f, y + 0.0040f, 0.0114f, 0.0108f, 0.0020f, zr - 0.005f, zr + 0.019f);
                Box(-0.00092f, 0.00092f, 0.1700f, y, 0.312f, 0.315f); foreach (float e in new[] { -1f, 1f }) Cheek(e, 0.1690f, y + 0.0062f, 0.0070f, 0.0090f, 0.0018f, 0.306f, 0.322f); Box(-0.0080f, 0.0080f, 0.1680f, 0.1712f, 0.306f, 0.322f); break;
            case "ak47": y = 0.1410f; zr = 0.040f;   // the end of the leaf with its notch, the slider with its two catches below it, the block it lies on
                Solid(zr, zr + 0.004f, V(-0.0088f, y - 0.0080f), V(-0.0088f, y - 0.0006f), V(-0.0082f, y), V(-0.0012f, y), V(-0.0012f, y - 0.0080f)); Solid(zr, zr + 0.004f, V(0.0012f, y - 0.0080f), V(0.0012f, y), V(0.0082f, y), V(0.0088f, y - 0.0006f), V(0.0088f, y - 0.0080f)); Box(-0.0012f, 0.0012f, y - 0.0080f, y - 0.0026f, zr, zr + 0.004f);
                Solid(zr - 0.001f, zr + 0.014f, V(-0.0125f, y - 0.0120f), V(-0.0125f, y - 0.0085f), V(-0.0115f, y - 0.0072f), V(0.0115f, y - 0.0072f), V(0.0125f, y - 0.0085f), V(0.0125f, y - 0.0120f)); for (int q = 0; q < 4; q++) foreach (float e in new[] { -1f, 1f }) Box(e * (0.0100f + q * 0.0007f) - 0.0002f, e * (0.0100f + q * 0.0007f) + 0.0002f, y - 0.0115f, y - 0.0080f, zr - 0.0016f, zr); Solid(zr + 0.001f, zr + 0.070f, V(-0.0105f, 0.1180f), V(-0.0085f, 0.1292f), V(0.0085f, 0.1292f), V(0.0105f, 0.1180f));
                m.Cylinder(new Vector3(0f, 0.1280f, 0.423f), new Vector3(0f, y, 0.423f), 0.0010f, 0.0010f, 14); Arc(y - 0.0030f, 0.0080f, 0.0100f, 0.415f, 0.431f, -58f, 62f); Arc(y - 0.0030f, 0.0080f, 0.0100f, 0.415f, 0.431f, 118f, 238f); Box(-0.0070f, 0.0070f, 0.1260f, 0.1310f, 0.415f, 0.431f); break;
            case "r870": y = 0.0900f; zr = -0.090f;   // the ghost ring on its foot, screwed to the receiver; a bright bead on the ramp at the muzzle
                Ring(y, 0.0058f, 0.0078f, zr, zr + 0.004f); Solid(zr, zr + 0.004f, V(-0.0062f, 0.0700f), V(-0.0030f, 0.0790f), V(-0.0026f, y - 0.0066f), V(0.0026f, y - 0.0066f), V(0.0030f, 0.0790f), V(0.0062f, 0.0700f)); Solid(zr - 0.006f, zr + 0.030f, V(-0.0100f, 0.0480f), V(-0.0090f, 0.0680f), V(-0.0075f, 0.0710f), V(0.0075f, 0.0710f), V(0.0090f, 0.0680f), V(0.0100f, 0.0480f));
                Solid(0.402f, 0.418f, V(-0.0034f, 0.0640f), V(-0.0016f, 0.0760f), V(-0.0013f, y - 0.0010f), V(0.0013f, y - 0.0010f), V(0.0016f, 0.0760f), V(0.0034f, 0.0640f)); mark = orange; Dot(0f, y - 0.0017f, 0.0018f, 0.4018f); break;
            case "p90": y = 0.1120f; zr = 0.060f;   // a dark housing with a small round window: the circle on the glass nearly fills it
                Plate(y, 0.0078f, zr, zr + 0.028f, V(-0.0165f, 0.0945f), V(-0.0160f, y - 0.0080f), V(-0.0128f, y + 0.0070f), V(-0.0105f, y + 0.0098f), V(-0.0075f, y + 0.0108f), V(0.0075f, y + 0.0108f), V(0.0105f, y + 0.0098f), V(0.0128f, y + 0.0070f), V(0.0160f, y - 0.0080f), V(0.0165f, 0.0945f)); Ring(y, 0.0078f, 0.0090f, zr - 0.0012f, zr); Box(-0.0165f, 0.0165f, 0.0930f, y - 0.0130f, zr - 0.010f, zr + 0.042f);
                if (!glass) glass = GameKit.Transparent(new Color(0.50f, 0.66f, 0.62f, 0.08f), 0.95f); var g = new GameKit.MB(); for (int q = 0; q < 24; q++) { float a0 = q * Mathf.PI / 12f, a1 = (q + 1) * Mathf.PI / 12f; Vector3 c0 = new Vector3(0f, y, zr + 0.014f); g.Quad(c0, c0 + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1)) * 0.0078f, c0 + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.0078f, c0, Vector3.back, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); } GameKit.Render(gun, "sight glass", g.ToMesh("sight glass"), glass, false).layer = Human.LAYER; break;
            default: return;
        }
        GameKit.Render(gun, "sights", m.ToMesh(id + " sights"), steel).layer = Human.LAYER; if (dots.Count > 0) GameKit.Render(gun, "sight marks", dots.ToMesh(id + " marks"), mark, false).layer = Human.LAYER;
        i.sightY = y; i.sightZ = zr;
    }

    // ---------- what can be mounted instead ----------
    public const int IRON = 0, DOT = 1, SCOPE = 2, THREE = 3, KINDS = 4;   // THREE: the SAR-21's other scope, 3x
    static readonly System.Collections.Generic.Dictionary<string, Mesh> made = new System.Collections.Generic.Dictionary<string, Mesh>(); static Material body, lens, pane;
    public static bool Takes(string id, int optic) => optic == IRON || (optic == DOT ? id is "glock17" or "mp5" or "m16a4" or "ak47" or "r870" or "sar21" : optic == THREE ? id == "sar21" : optic == SCOPE && id is "mp5" or "m16a4" or "ak47" or "p90" or "sar21");
    public static string Name(string id, int optic) => id == "sar21" ? optic == THREE ? "3x scope" : optic == DOT ? "Rail, holo sight" : optic == SCOPE ? "Rail, 4x scope" : "1.5x scope" : optic == DOT ? id == "glock17" ? "Red dot" : "Holo sight" : optic == SCOPE ? id == "ak47" ? "4x PSO scope" : id == "mp5" ? "4x claw scope" : "4x combat scope" : id == "awm" ? "3-12x scope" : id == "sar21" ? "Built-in 1.5x scope" : id == "p90" ? "Reflex sight" : "Iron sights";
    // the top of each gun where it sits: height, and where its rear end is
    static (float y, float z) Rail(string id) => id switch { "glock17" => (0.0605f, -0.078f), "mp5" => (0.135f, -0.030f), "m16a4" => (0.150f, -0.215f), "ak47" => (0.1235f, -0.130f), "r870" => (0.068f, -0.130f), "p90" => (0.094f, 0.060f), "sar21" => (0.085f, -0.085f), _ => (0.1f, 0f) };
    // puts it on and returns the point the eye looks through
    public static Vector3 Mount(Transform gun, GunKit.Info i, string id, int optic)
    {
        if (id == "sar21" && optic != DOT && optic != SCOPE) return GunAdds.Scope; if (optic == IRON || !Takes(id, optic)) return new Vector3(i.sightX, i.sightY, i.sightZ); if (id == "sar21" && optic == DOT) { GunAdds.Part("sar21_holo", gun); return new Vector3(0f, 0.1248f, -0.0446f); } foreach (var n in new[] { "sights", "sight marks", "sight glass" }) foreach (Transform t in gun) if (t.name == n) t.gameObject.SetActive(false);
        if (!body) { body = GameKit.Mat(new Color(0.080f, 0.081f, 0.085f), 0.24f, 0f, key: "opticbody"); lens = GameKit.Mat(new Color(0.02f, 0.03f, 0.07f), 0.96f, 0.6f, key: "opticlens"); pane = GameKit.Transparent(new Color(0.45f, 0.62f, 0.72f, 0.07f), 0.95f); }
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
    // the pistol's open red dot: a window with round corners on a low base. For long guns the holographic sight: its window (30 by 24 mm) stands under a hood of its own, on a box with the buttons at the back. What lights up in the glass is drawn where the barrel points (BodyView.Paint)
    static void Reflex(GameKit.MB m, string what, bool small)
    {
        const int S = 9; Vector2 u = Vector2.zero; Vector3 P(Vector2 v, float z) => new Vector3(v.x, v.y, z);
        Vector2[] Round(float w, float h, float c) { var r = new Vector2[S * 4]; for (int q = 0; q < 4; q++) for (int k = 0; k < S; k++) { float a = (q + k / (S - 1f)) * Mathf.PI * 0.5f; r[q * S + k] = new Vector2((q == 0 || q == 3 ? 1f : -1f) * (w - c), (q < 2 ? 1f : -1f) * (h - c)) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * c; } return r; }
        void Frame(Vector2[] inner, Vector2[] outer, float z0, float z1) { for (int k = 0; k < inner.Length; k++) { int b = (k + 1) % inner.Length; Vector2 n = (new Vector2(outer[b].y - outer[k].y, outer[k].x - outer[b].x)).normalized; m.Quad(P(inner[b], z0), P(outer[b], z0), P(outer[k], z0), P(inner[k], z0), Vector3.back, u, u, u, u); m.Quad(P(inner[k], z1), P(outer[k], z1), P(outer[b], z1), P(inner[b], z1), Vector3.forward, u, u, u, u); m.Quad(P(outer[b], z0), P(outer[b], z1), P(outer[k], z1), P(outer[k], z0), n, u, u, u, u); m.Quad(P(inner[k], z0), P(inner[k], z1), P(inner[b], z1), P(inner[b], z0), -n, u, u, u, u); } }
        void Glass(Vector2[] edge, float z) { for (int k = 0; k < edge.Length; k++) m.Quad(P(edge[(k + 1) % edge.Length], z), P(edge[k], z), P(Vector2.zero, z), P(Vector2.zero, z), Vector3.back, u, u, u, u); }
        void Block(float x, float y0, float y1, float z0, float z1) => m.Box(new Vector3(-x, y0, z0), new Vector3(x, y1, z1), 1f, 1f, true, true);
        if (small) { var w = Round(0.0115f, 0.0095f, 0.0045f); if (what == "pane") { Glass(w, 0.013f); return; } Frame(w, Round(0.0131f, 0.0111f, 0.0061f), 0.010f, 0.021f); Block(0.0115f, -0.0165f, -0.0103f, 0f, 0.025f); return; }
        var win = Round(0.0150f, 0.0120f, 0.0035f); if (what == "pane") { Glass(win, 0.030f); return; }
        Frame(win, Round(0.0164f, 0.0134f, 0.0049f), 0.026f, 0.036f); Frame(Round(0.0190f, 0.0160f, 0.0062f), Round(0.0207f, 0.0177f, 0.0079f), 0.014f, 0.044f);   // the window and the hood over it
        Block(0.0192f, -0.0270f, -0.0145f, 0.006f, 0.052f); Block(0.0165f, -0.0268f, -0.0165f, 0f, 0.008f); Block(0.0128f, -0.0300f, -0.0265f, 0.002f, 0.056f); foreach (float x in new[] { -0.0075f, 0f, 0.0075f }) m.Cylinder(new Vector3(x, -0.0215f, -0.0014f), new Vector3(x, -0.0215f, 0.0004f), 0.0026f, 0.0030f, 16); m.Cylinder(new Vector3(0.0190f, -0.0225f, 0.030f), new Vector3(0.0235f, -0.0225f, 0.030f), 0.0048f, 0.0048f, 16);
    }
}
