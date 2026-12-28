using UnityEngine;

// Sights one can really aim over. The models came with lumps where the sights should be: here each gun gets its own kind, at true size: three-dot notch and post (Glock), drum with an aperture and a post (submachine gun),
// carrying-handle peep and a post between ears (M16), open notch on a sliding leaf and a round post between ears (AK), ghost ring and a bright bead (shotgun), a reflex window (P90). The scope of the AWM is the model's own.
public static class GunSights
{
    static Material steel, white, orange, glass;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { steel = white = orange = glass = null; }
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
}
