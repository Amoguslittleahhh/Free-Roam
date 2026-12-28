using System.Collections.Generic;
using UnityEngine;

// The shapes of the army's two tracked vehicles, built from their published sizes: the Leopard 2SG (hull 7.7 x 3.75 m, 2.8 m high, gun forward 9.7 m, seven road wheels a side, add-on armour on turret and skirts, 120 mm smoothbore) and the Hunter (6.9 x 3.4 x 3.2 m,
// six road wheels a side, 30 mm gun in a turret without a crew). Each kind is made once and shared. The origin lies on the ground under the middle of the hull, z ahead. The paint is a pattern of square patches that travels in the mesh, so hull, turret and gun need one material.
public class TankShape
{
    public bool ifv; public Mesh hull, turret, gun, wheel, sprocket, far, farTurret, farGun; public Bounds body, tower;   // body and tower: what one bumps into, hull and turret (turret space)
    public float[] wheels; public float r, trackX, trackW, idlerZ, idlerY, idlerR, driveZ, driveY, driveR, top;       // road wheels (their z), radius, middle and width of a track, front and rear wheel of the track, height of its upper run
    public int links; public float pitch;
    public Vector3 ring, trunnion, muzzle, coax, sight; public float down, up, traverse, lift, recoil;               // turret ring (hull space); trunnion and sight (turret space); muzzle and machine gun (gun space, from the trunnion); limits in degrees and degrees per second
    public Vector3[] smoke; public Vector3[] smokeDir;                                                                // grenade launchers (turret space)

    static TankShape leopard, hunter; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { leopard = hunter = null; }
    public static TankShape Leopard => leopard != null && leopard.hull ? leopard : leopard = Heavy(); public static TankShape Hunter => hunter != null && hunter.hull ? hunter : hunter = Light();

    // ---------- paint ----------
    static readonly Color Green = new Color(0.205f, 0.245f, 0.135f), DarkG = new Color(0.110f, 0.145f, 0.085f), Brown = new Color(0.245f, 0.190f, 0.110f), Iron = new Color(0.12f, 0.12f, 0.115f), Tyre = new Color(0.05f, 0.05f, 0.05f), Glass = new Color(0.07f, 0.09f, 0.10f), Sand = new Color(0.36f, 0.33f, 0.22f);
    const float CELL = 0.24f;
    static float Hash(int x, int y, int z) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1440662683); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / 16777216f; } }
    static Color Camo(Vector3 p)
    {   // large patches with frayed edges
        int x = Mathf.FloorToInt(p.x / CELL + 100f), y = Mathf.FloorToInt(p.y / CELL + 100f), z = Mathf.FloorToInt(p.z / CELL + 100f); float a = Hash(x / 4, y / 3, z / 5) * 0.62f + Hash((x + 2) / 3 + 77, y / 2, (z + 1) / 3) * 0.26f + Hash(x, y + 31, z) * 0.12f; return a < 0.40f ? DarkG : a > 0.66f ? Brown : Green;
    }
    // a flat piece of armour: corners as somebody before it sees them (bottom left, top left, top right, bottom right), painted in patches
    static void Plate(Kit k, Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br)
    {
        float w = Mathf.Max((br - bl).magnitude, (tr - tl).magnitude), h = Mathf.Max((tl - bl).magnitude, (tr - br).magnitude); int n = Mathf.Clamp(Mathf.RoundToInt(w / CELL), 1, 40), m = Mathf.Clamp(Mathf.RoundToInt(h / CELL), 1, 12); Vector3 At(float u, float v) => Vector3.Lerp(Vector3.Lerp(bl, br, u), Vector3.Lerp(tl, tr, u), v);
        for (int j = 0; j < m; j++)
            for (int i = 0; i < n;)
            {   // cells of one colour beside each other are one piece
                float v0 = j / (float)m, v1 = (j + 1f) / m; Color c = Camo(At((i + 0.5f) / n, (v0 + v1) * 0.5f)); int e = i + 1; while (e < n && Same(Camo(At((e + 0.5f) / n, (v0 + v1) * 0.5f)), c)) e++;
                k.Of(c, 0.12f).Face(At(i / (float)n, v0), At(i / (float)n, v1), At(e / (float)n, v1), At(e / (float)n, v0)); i = e;
            }
    }
    static bool Same(Color a, Color b) => a.r == b.r && a.g == b.g && a.b == b.b;
    static void Crate(Kit k, float x0, float y0, float z0, float x1, float y1, float z1, bool under = false)
    {
        Vector3 P(float x, float y, float z) => new Vector3(x, y, z); Plate(k, P(x0, y0, z0), P(x0, y1, z0), P(x1, y1, z0), P(x1, y0, z0)); Plate(k, P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1), P(x0, y0, z1)); Plate(k, P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1)); Plate(k, P(x0, y0, z1), P(x0, y1, z1), P(x0, y1, z0), P(x0, y0, z0)); Plate(k, P(x0, y1, z0), P(x0, y1, z1), P(x1, y1, z1), P(x1, y1, z0)); if (under) Plate(k, P(x0, y0, z1), P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1));
    }
    // a body with a many-cornered plan: 'plan' runs round it as seen from above against the clock (x, z), at y0 drawn in by a, at y1 by b (towards the point 'mid')
    static void Prism(Kit k, Vector2[] plan, float y0, float y1, float a, float b, Vector2 mid, bool lid = true, bool under = true)
    {
        int n = plan.Length; Vector3 P(int i, float y, float inset) { var p = plan[(i + n) % n]; Vector2 d = mid - p; float m = d.magnitude; p += d / Mathf.Max(m, 0.01f) * Mathf.Min(inset, m); return new Vector3(p.x, y, p.y); }
        for (int i = 0; i < n; i++) Plate(k, P(i, y0, a), P(i, y1, b), P(i + 1, y1, b), P(i + 1, y0, a));   // (seen from outside the next corner lies to the right)
        Vector3 c1 = new Vector3(mid.x, y1, mid.y), c0 = new Vector3(mid.x, y0, mid.y); if (lid) for (int i = 0; i < n; i++) { Vector3 p = P(i, y1, b), q = P(i + 1, y1, b); Fan(k, c1, p, q); } if (under) for (int i = 0; i < n; i++) k.Of(DarkG, 0.1f).Face(c0, P(i, y0, a), P(i + 1, y0, a), c0);
    }
    // a triangle of the roof, cut into strips from the middle outwards
    static void Fan(Kit k, Vector3 c, Vector3 a, Vector3 b) { int n = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max((a - c).magnitude, (b - c).magnitude) / 0.45f), 1, 6); for (int i = 0; i < n; i++) { float u = i / (float)n, v = (i + 1f) / n; Vector3 a0 = Vector3.Lerp(c, a, u), a1 = Vector3.Lerp(c, a, v), b0 = Vector3.Lerp(c, b, u), b1 = Vector3.Lerp(c, b, v); Plate(k, a0, b0, b1, a1); } }
    static void Tube(Kit k, Color c, Vector3 a, Vector3 b, float ra, float rb, int seg = 12, float gloss = 0.2f, bool caps = true) => k.Of(c, gloss).Cone(a, b, ra, rb, seg, caps);

    static Mesh Wheel(float r, float w, bool twin, bool teeth)
    {
        var k = new Kit(); float h = w * 0.5f; void Disc(float x0, float x1) { Tube(k, Tyre, new Vector3(x0, 0f, 0f), new Vector3(x1, 0f, 0f), r, r, 20, 0.1f); }
        if (teeth)
        {
            foreach (float s in new[] { -1f, 1f }) { Tube(k, Iron, new Vector3(s * h, 0f, 0f), new Vector3(s * (h - 0.05f), 0f, 0f), r, r, 18, 0.45f); for (int i = 0; i < 12; i++) { var was = k.at; k.at = Matrix4x4.Rotate(Quaternion.Euler(i * 30f, 0f, 0f)); k.Of(Iron, 0.45f).Box(s > 0 ? h - 0.05f : -h, r - 0.01f, -0.028f, s > 0 ? h : -h + 0.05f, r + 0.05f, 0.028f); k.at = was; } }
            Tube(k, DarkG, new Vector3(-h, 0f, 0f), new Vector3(h, 0f, 0f), r * 0.55f, r * 0.55f, 14); Tube(k, Green, new Vector3(-h - 0.03f, 0f, 0f), new Vector3(h + 0.03f, 0f, 0f), r * 0.32f, r * 0.32f, 10); return k.ToMesh("drive wheel");
        }
        if (twin) { Disc(-h, -0.06f); Disc(0.06f, h); } else Disc(-h, h); foreach (float s in new[] { -1f, 1f })
        {   // the rim, its hub and the bolts
            Tube(k, Green, new Vector3(s * (h - 0.02f), 0f, 0f), new Vector3(s * (h + 0.006f), 0f, 0f), r * 0.78f, r * 0.78f, 18, 0.15f); Tube(k, DarkG, new Vector3(s * h, 0f, 0f), new Vector3(s * (h + 0.012f), 0f, 0f), r * 0.62f, r * 0.62f, 16, 0.15f); Tube(k, Green, new Vector3(s * h, 0f, 0f), new Vector3(s * (h + 0.05f), 0f, 0f), r * 0.30f, r * 0.24f, 12, 0.2f);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; Vector3 p = new Vector3(s * (h + 0.012f), Mathf.Cos(a) * r * 0.47f, Mathf.Sin(a) * r * 0.47f); Tube(k, Iron, p, p + Vector3.right * s * 0.02f, 0.022f, 0.022f, 6, 0.4f); }
        }
        return k.ToMesh("road wheel");
    }

    // ---------- Leopard 2SG ----------
    static TankShape Heavy()
    {
        var t = new TankShape { r = 0.35f, trackX = 1.46f, trackW = 0.635f, idlerZ = 3.22f, idlerY = 0.80f, idlerR = 0.30f, driveZ = -3.30f, driveY = 0.80f, driveR = 0.33f, top = 1.13f, links = 82, pitch = 0.184f, down = -9f, up = 20f, traverse = 42f, lift = 30f, recoil = 0.36f };
        t.wheels = new float[7]; for (int i = 0; i < 7; i++) t.wheels[i] = 2.48f - i * 0.827f; t.ring = new Vector3(0f, 1.74f, 0.12f); t.trunnion = new Vector3(0f, 0.40f, 1.62f); t.muzzle = new Vector3(0f, 0f, 4.11f); t.coax = new Vector3(-0.32f, 0.02f, 1.02f); t.sight = new Vector3(0.62f, 0.98f, 1.15f);
        var k = new Kit(); Vector3 V(float x, float y, float z) => new Vector3(x, y, z); const float W = 1.12f, F = 1.79f, D = 1.72f;
        // hull: the tub between the tracks, the glacis, the deck, the rear
        // (seen from the front the left-hand corner is at +x)
        Plate(k, V(W, 0.52f, 3.05f), V(W, 1.08f, 3.85f), V(-W, 1.08f, 3.85f), V(-W, 0.52f, 3.05f)); Plate(k, V(F, 1.08f, 3.85f), V(F, 1.30f, 3.55f), V(-F, 1.30f, 3.55f), V(-F, 1.08f, 3.85f)); Plate(k, V(F, 1.30f, 3.55f), V(F, D, 1.95f), V(-F, D, 1.95f), V(-F, 1.30f, 3.55f));
        Plate(k, V(-F, D, -3.70f), V(-F, D, 1.95f), V(F, D, 1.95f), V(F, D, -3.70f)); Plate(k, V(-F, 1.15f, -3.85f), V(-F, D, -3.70f), V(F, D, -3.70f), V(F, 1.15f, -3.85f)); Plate(k, V(-W, 0.60f, -3.55f), V(-W, 1.15f, -3.85f), V(W, 1.15f, -3.85f), V(W, 0.60f, -3.55f)); k.Of(DarkG, 0.1f).Face(V(W, 0.52f, 3.05f), V(-W, 0.52f, 3.05f), V(-W, 0.52f, -3.55f), V(W, 0.52f, -3.55f));
        foreach (float s in new[] { -1f, 1f })
        {
            void Side(float x, float y0, float z0, float y1, float z1, bool camo) { Vector3 a = V(s * x, y0, z0), b = V(s * x, y1, z0), c = V(s * x, y1, z1), d = V(s * x, y0, z1); if (s < 0) (a, b, c, d) = (d, c, b, a); if (camo) Plate(k, a, b, c, d); else k.Of(DarkG, 0.1f).Face(a, b, c, d); }
            Side(W, 0.52f, -3.6f, 1.30f, 3.05f, false); Side(F, 1.24f, -3.72f, D, 1.95f, true); { Vector3 a = V(s * F, 1.24f, 1.95f), b = V(s * F, D, 1.95f), c = V(s * F, 1.28f, 3.58f), d = V(s * F, 1.08f, 3.80f); if (s > 0) k.Of(Green, 0.12f).Face(a, b, c, d); else k.Of(Green, 0.12f).Face(d, c, b, a); }
            float u0 = s > 0 ? W : -F, u1 = s > 0 ? F : -W; k.Of(DarkG, 0.1f).Face(V(u0, 1.24f, 3.70f), V(u0, 1.24f, -3.72f), V(u1, 1.24f, -3.72f), V(u1, 1.24f, 3.70f));   // over the tracks
            // skirts: four thick modules in front, rubber behind; between them gaps
            float o = s * 1.875f, i = s * 1.795f; void Slab(float z0, float z1, float y0, float y1, float x) { Crate(k, Mathf.Min(i, x), y0, z0, Mathf.Max(i, x), y1, z1, true); }
            Slab(2.62f, 3.42f, 0.86f, 1.56f, o); Slab(1.79f, 2.59f, 0.66f, 1.62f, o); Slab(0.96f, 1.76f, 0.66f, 1.62f, o); Slab(0.13f, 0.93f, 0.66f, 1.62f, o); for (int q = 0; q < 4; q++) Slab(-0.70f - q * 0.80f, 0.08f - q * 0.80f, 0.74f, 1.60f, s * 1.835f);
            for (int q = 0; q < 4; q++) foreach (float dz in new[] { 0.16f, 0.64f }) Tube(k, Iron, V(o, 1.48f, 0.13f + q * 0.83f + dz), V(o + s * 0.02f, 1.48f, 0.13f + q * 0.83f + dz), 0.035f, 0.035f, 8, 0.35f);
            // lamps, tow hooks, mud flaps, tools and the tow cable
            k.Of(Iron, 0.3f).Box(s * 1.38f - 0.17f, 1.33f, 3.38f, s * 1.38f + 0.17f, 1.52f, 3.56f); k.Of(new Color(0.75f, 0.76f, 0.74f), 0.85f).Box(s * 1.38f - 0.12f, 1.36f, 3.555f, s * 1.38f + 0.12f, 1.49f, 3.575f); k.Of(new Color(0.45f, 0.05f, 0.04f), 0.7f).Box(s * 1.55f - 0.08f, 1.45f, -3.80f, s * 1.55f + 0.08f, 1.55f, -3.77f); Tube(k, Iron, V(s * 0.8f, 0.92f, 3.62f), V(s * 0.8f, 0.92f, 3.86f), 0.07f, 0.05f, 8); Tube(k, Iron, V(s * 0.8f, 0.95f, -3.74f), V(s * 0.8f, 0.95f, -3.95f), 0.07f, 0.05f, 8); k.Of(Tyre, 0.1f).Box(s > 0 ? 1.15f : -1.79f, 0.72f, -3.83f, s > 0 ? 1.79f : -1.15f, 1.16f, -3.80f);
            for (int q = 0; q < 6; q++) Tube(k, Iron, V(s * 1.66f, 1.755f, -3.2f + q * 0.8f), V(s * 1.66f, 1.755f, -2.4f + q * 0.8f), 0.022f, 0.022f, 6, 0.3f, false); Crate(k, s > 0 ? 1.12f : -1.60f, D, -2.6f, s > 0 ? 1.60f : -1.12f, 1.90f, -1.7f);
            // the round grilles of the cooling fans
            Tube(k, DarkG, V(s * 0.62f, D, -2.85f), V(s * 0.62f, D + 0.035f, -2.85f), 0.52f, 0.52f, 22); Tube(k, Iron, V(s * 0.62f, D + 0.03f, -2.85f), V(s * 0.62f, D + 0.04f, -2.85f), 0.46f, 0.46f, 22, 0.1f); for (int q = -3; q <= 3; q++) k.Of(DarkG, 0.2f).Box(s * 0.62f - 0.44f, D + 0.04f, -2.85f + q * 0.12f - 0.012f, s * 0.62f + 0.44f, D + 0.055f, -2.85f + q * 0.12f + 0.012f);
            // the cage over the exhaust
            for (int q = 0; q < 7; q++) k.Of(Iron, 0.25f).Box(s > 0 ? 0.16f : -1.70f, 1.18f + q * 0.075f, -4.02f, s > 0 ? 1.70f : -0.16f, 1.20f + q * 0.075f, -3.99f); foreach (float x in new[] { 0.18f, 0.93f, 1.68f }) k.Box(s * x - 0.012f, 1.16f, -4.03f, s * x + 0.012f, 1.66f, -3.80f);
        }
        k.Of(Iron, 0.2f); for (int q = 0; q < 6; q++) k.Box(-0.95f, D, -1.62f - q * 0.10f, 0.95f, D + 0.03f, -1.56f - q * 0.10f); Tube(k, Green, V(-0.62f, D - 0.02f, 1.72f), V(-0.62f, D + 0.05f, 1.72f), 0.33f, 0.31f, 16); k.Of(Glass, 0.9f).Box(-0.80f, D + 0.02f, 2.00f, -0.44f, D + 0.10f, 2.08f);   // the driver's hatch and his prisms
        k.Of(new Color(0.85f, 0.85f, 0.80f), 0.2f); CityMark(k, V(0.95f, 1.40f, 3.24f)); t.hull = k.ToMesh("leopard hull");

        // turret (its own space: origin on the ring)
        k = new Kit(); var plan = new[] { new Vector2(0.62f, 2.36f), new Vector2(1.48f, 1.52f), new Vector2(1.66f, 0.55f), new Vector2(1.62f, -1.35f), new Vector2(1.38f, -2.72f), new Vector2(-1.38f, -2.72f), new Vector2(-1.62f, -1.35f), new Vector2(-1.66f, 0.55f), new Vector2(-1.48f, 1.52f), new Vector2(-0.62f, 2.36f) }; System.Array.Reverse(plan);
        Prism(k, plan, 0.10f, 0.30f, 0.16f, 0f, Vector2.zero, false, true); Prism(k, plan, 0.30f, 0.72f, 0f, 0.05f, Vector2.zero, false, false); Prism(k, plan, 0.72f, 0.80f, 0.05f, 0.16f, Vector2.zero, true, false); Tube(k, DarkG, V(0f, -0.04f, 0f), V(0f, 0.11f, 0f), 1.10f, 1.10f, 24, 0.1f, false);
        // seams of the armour modules
        foreach (float s in new[] { -1f, 1f }) { foreach (float z in new[] { 0.50f, -0.42f, -1.36f }) k.Of(new Color(0.03f, 0.035f, 0.03f), 0.1f).Box(s * 1.655f - 0.02f, 0.16f, z - 0.012f, s * 1.655f + 0.012f, 0.74f, z + 0.012f); }
        // gunner's sight in its box, the commander's cupola and panoramic sight, the loader's hatch with a machine gun
        Crate(k, 0.40f, 0.78f, 0.62f, 0.86f, 1.06f, 1.12f); k.Of(Glass, 0.95f).Box(0.45f, 0.84f, 1.115f, 0.81f, 1.01f, 1.13f); Tube(k, Green, V(0.52f, 0.78f, -0.42f), V(0.52f, 0.95f, -0.42f), 0.40f, 0.36f, 18); for (int q = 0; q < 8; q++) { float a = q * Mathf.PI / 4f; Vector3 p = V(0.52f + Mathf.Sin(a) * 0.37f, 0.88f, -0.42f + Mathf.Cos(a) * 0.37f); k.Of(Glass, 0.95f).Box(p.x - 0.07f, p.y - 0.04f, p.z - 0.07f, p.x + 0.07f, p.y + 0.04f, p.z + 0.07f); } Tube(k, DarkG, V(0.52f, 0.95f, -0.42f), V(0.52f, 0.99f, -0.42f), 0.28f, 0.26f, 16);
        Tube(k, Green, V(0.48f, 0.78f, 0.22f), V(0.48f, 1.08f, 0.22f), 0.13f, 0.12f, 12); Tube(k, DarkG, V(0.48f, 1.08f, 0.22f), V(0.48f, 1.32f, 0.22f), 0.15f, 0.14f, 12); k.Of(Glass, 0.95f).Box(0.39f, 1.12f, 0.34f, 0.57f, 1.26f, 0.375f); Tube(k, Green, V(-0.58f, 0.78f, -0.38f), V(-0.58f, 0.86f, -0.38f), 0.36f, 0.34f, 18); Tube(k, DarkG, V(-0.58f, 0.86f, -0.38f), V(-0.58f, 0.89f, -0.38f), 0.28f, 0.27f, 16);
        Tube(k, Iron, V(-0.60f, 0.84f, 0.02f), V(-0.60f, 1.06f, 0.06f), 0.03f, 0.03f, 8); k.Of(Iron, 0.35f).Box(-0.645f, 1.04f, -0.30f, -0.555f, 1.15f, 0.26f); Tube(k, Iron, V(-0.60f, 1.10f, 0.26f), V(-0.60f, 1.10f, 0.82f), 0.018f, 0.018f, 8, 0.4f); k.Of(DarkG, 0.2f).Box(-0.76f, 0.99f, -0.12f, -0.65f, 1.13f, 0.12f);
        // baskets behind, antennas, wind sensor
        Crate(k, -1.30f, 0.20f, -3.12f, 1.30f, 0.52f, -2.74f, true); for (int q = 0; q < 5; q++) k.Of(Iron, 0.25f).Box(-1.42f, 0.22f + q * 0.11f, -3.26f, 1.42f, 0.24f + q * 0.11f, -3.23f); foreach (float x in new[] { -1.40f, -0.7f, 0f, 0.7f, 1.40f }) k.Box(x - 0.014f, 0.18f, -3.27f, x + 0.014f, 0.72f, -3.22f); foreach (float s in new[] { -1f, 1f }) for (int q = 0; q < 5; q++) k.Box(s * 1.42f - 0.012f, 0.22f + q * 0.11f, -3.25f, s * 1.42f + 0.012f, 0.24f + q * 0.11f, -2.60f);
        foreach (float s in new[] { -1f, 1f }) { Tube(k, DarkG, V(s * 1.12f, 0.78f, -2.3f), V(s * 1.12f, 0.98f, -2.3f), 0.06f, 0.04f, 8); Tube(k, Iron, V(s * 1.12f, 0.98f, -2.3f), V(s * 1.16f, 2.9f, -2.45f), 0.012f, 0.005f, 5, 0.2f, false); } Tube(k, Iron, V(0f, 0.78f, -2.4f), V(0f, 1.15f, -2.4f), 0.015f, 0.015f, 6); k.Of(Sand, 0.05f).Box(-1.0f, 0.79f, -2.55f, -0.2f, 0.98f, -1.9f); k.Of(DarkG, 0.05f).Box(0.25f, 0.79f, -2.5f, 0.95f, 0.95f, -2.0f);
        Launchers(t, k, V(1.60f, 0.52f, -0.75f), 4); t.turret = k.ToMesh("leopard turret");

        // gun (origin on the trunnion): the mantlet, the barrel in its sleeves, the evacuator and the muzzle reference
        k = new Kit(); Crate(k, -0.52f, -0.26f, 0.30f, 0.52f, 0.30f, 0.98f, true); Tube(k, DarkG, V(0f, 0f, 0.95f), V(0f, 0f, 1.25f), 0.22f, 0.17f, 16); Tube(k, Green, V(0f, 0f, 1.20f), V(0f, 0f, 2.30f), 0.115f, 0.110f, 16); Tube(k, DarkG, V(0f, 0f, 2.30f), V(0f, 0f, 2.42f), 0.115f, 0.165f, 16, 0.15f, false); Tube(k, Green, V(0f, 0f, 2.42f), V(0f, 0f, 2.98f), 0.165f, 0.165f, 16); Tube(k, DarkG, V(0f, 0f, 2.98f), V(0f, 0f, 3.10f), 0.165f, 0.105f, 16, 0.15f, false); Tube(k, Green, V(0f, 0f, 3.10f), V(0f, 0f, 4.02f), 0.102f, 0.092f, 16, 0.15f, false); Tube(k, Iron, V(0f, 0f, 4.00f), V(0f, 0f, 4.11f), 0.098f, 0.098f, 16, 0.3f, true); Tube(k, Color.black, V(0f, 0f, 4.105f), V(0f, 0f, 4.114f), 0.060f, 0.060f, 14, 0f); foreach (float z in new[] { 1.72f, 3.5f }) Tube(k, Iron, V(0f, 0f, z), V(0f, 0f, z + 0.05f), 0.122f, 0.122f, 16, 0.25f, true); k.Of(Iron, 0.3f).Box(-0.02f, 0.085f, 3.95f, 0.02f, 0.13f, 4.05f); Tube(k, Iron, V(-0.32f, 0.02f, 0.95f), V(-0.32f, 0.02f, 1.02f), 0.035f, 0.035f, 10, 0.3f); t.gun = k.ToMesh("leopard gun");

        t.wheel = Wheel(t.r, 0.50f, true, false); t.sprocket = Wheel(t.driveR - 0.02f, 0.56f, true, true); t.body.SetMinMax(V(-1.87f, 0.52f, -3.85f), V(1.87f, 1.72f, 3.85f)); t.tower.SetMinMax(V(-1.62f, 0f, -2.9f), V(1.62f, 0.95f, 2.2f)); Afar(t); return t;
    }
    // a small white number plate of the army
    static void CityMark(Kit k, Vector3 p) { k.Box(p.x - 0.22f, p.y, p.z - 0.01f, p.x + 0.22f, p.y + 0.10f, p.z + 0.03f); }
    static void Launchers(TankShape t, Kit k, Vector3 at, int n)
    {
        var p = new List<Vector3>(); var d = new List<Vector3>(); foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < n; i++)
            {
                float a = 18f + i * 22f; Vector3 dir = Quaternion.Euler(-28f, s * a, 0f) * Vector3.forward, o = new Vector3(s * (at.x + 0.05f), at.y + (i % 2) * 0.16f, at.z + (i / 2) * 0.20f); Tube(k, Iron, o, o + dir * 0.30f, 0.048f, 0.048f, 10, 0.25f, true); Tube(k, Color.black, o + dir * 0.299f, o + dir * 0.304f, 0.038f, 0.038f, 8, 0f); p.Add(o + dir * 0.32f); d.Add(dir);
            }
        foreach (float s in new[] { -1f, 1f }) k.Of(DarkG, 0.15f).Box(Mathf.Min(s * (at.x - 0.10f), s * (at.x + 0.06f)), at.y - 0.10f, at.z - 0.10f, Mathf.Max(s * (at.x - 0.10f), s * (at.x + 0.06f)), at.y + 0.26f, at.z + 0.30f); t.smoke = p.ToArray(); t.smokeDir = d.ToArray();
    }

    // ---------- Hunter ----------
    static TankShape Light()
    {
        var t = new TankShape { ifv = true, r = 0.33f, trackX = 1.36f, trackW = 0.50f, idlerZ = -2.92f, idlerY = 0.74f, idlerR = 0.27f, driveZ = 2.92f, driveY = 0.86f, driveR = 0.30f, top = 1.10f, links = 78, pitch = 0.172f, down = -10f, up = 45f, traverse = 60f, lift = 50f, recoil = 0.10f };
        t.wheels = new float[6]; for (int i = 0; i < 6; i++) t.wheels[i] = 2.12f - i * 0.84f; t.ring = new Vector3(0f, 2.14f, -0.35f); t.trunnion = new Vector3(0f, 0.42f, 0.55f); t.muzzle = new Vector3(0f, 0f, 3.05f); t.coax = new Vector3(0.24f, -0.05f, 0.95f); t.sight = new Vector3(-0.45f, 1.10f, 0.35f);
        var k = new Kit(); Vector3 V(float x, float y, float z) => new Vector3(x, y, z); const float W = 1.08f, F = 1.62f, D = 2.14f;
        Plate(k, V(W, 0.46f, 2.55f), V(W, 0.98f, 3.40f), V(-W, 0.98f, 3.40f), V(-W, 0.46f, 2.55f)); Plate(k, V(F, 0.98f, 3.40f), V(F, 1.42f, 3.42f), V(-F, 1.42f, 3.42f), V(-F, 0.98f, 3.40f)); Plate(k, V(F, 1.42f, 3.42f), V(F * 0.94f, D, 1.45f), V(-F * 0.94f, D, 1.45f), V(-F, 1.42f, 3.42f)); Plate(k, V(-F * 0.94f, D, -3.35f), V(-F * 0.94f, D, 1.45f), V(F * 0.94f, D, 1.45f), V(F * 0.94f, D, -3.35f)); k.Of(DarkG, 0.1f).Face(V(W, 0.46f, 2.55f), V(-W, 0.46f, 2.55f), V(-W, 0.46f, -3.30f), V(W, 0.46f, -3.30f));
        // the rear with its ramp
        Plate(k, V(-F, 1.05f, -3.42f), V(-F * 0.94f, D, -3.35f), V(F * 0.94f, D, -3.35f), V(F, 1.05f, -3.42f)); Plate(k, V(-W, 0.46f, -3.30f), V(-W, 1.05f, -3.42f), V(W, 1.05f, -3.42f), V(W, 0.46f, -3.30f)); Crate(k, -0.85f, 0.62f, -3.52f, 0.85f, 1.98f, -3.40f, true); k.Of(Iron, 0.2f).Box(-0.32f, 0.80f, -3.535f, 0.32f, 1.70f, -3.52f);
        foreach (float s in new[] { -1f, 1f })
        {
            void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool camo) { a.x *= s; b.x *= s; c.x *= s; d.x *= s; if (s < 0) (a, b, c, d) = (d, c, b, a); if (camo) Plate(k, a, b, c, d); else k.Of(DarkG, 0.1f).Face(a, b, c, d); }
            Side(V(W, 0.46f, -3.3f), V(W, 1.25f, -3.46f), V(W, 1.25f, 2.6f), V(W, 0.46f, 2.55f), false); Side(V(F, 1.18f, -3.40f), V(F * 0.94f, D, -3.35f), V(F * 0.94f, D, 1.45f), V(F, 1.18f, 1.45f), true); Side(V(F, 1.18f, 1.45f), V(F * 0.94f, D, 1.45f), V(F, 1.42f, 3.42f), V(F, 1.00f, 3.40f), true);
            float u0 = s > 0 ? W : -F, u1 = s > 0 ? F : -W; k.Of(DarkG, 0.1f).Face(V(u0, 1.18f, 3.38f), V(u0, 1.18f, -3.40f), V(u1, 1.18f, -3.40f), V(u1, 1.18f, 3.38f));
            // side armour in six modules, a skirt of rubber under it
            for (int q = 0; q < 6; q++) { float z1 = 2.85f - q * 1.02f; Crate(k, Mathf.Min(s * 1.60f, s * 1.70f), 0.98f, z1 - 0.99f, Mathf.Max(s * 1.60f, s * 1.70f), 1.78f, z1, true); k.Of(Tyre, 0.1f).Box(s * 1.655f - 0.015f, 0.70f, z1 - 0.99f, s * 1.655f + 0.015f, 0.98f, z1); foreach (float dz in new[] { 0.2f, 0.8f }) Tube(k, Iron, V(s * 1.70f, 1.68f, z1 - dz), V(s * 1.715f, 1.68f, z1 - dz), 0.03f, 0.03f, 8, 0.35f); }
            k.Of(Iron, 0.3f).Box(s * 1.28f - 0.20f, 1.30f, 3.40f, s * 1.28f + 0.20f, 1.44f, 3.50f); k.Of(new Color(0.75f, 0.76f, 0.74f), 0.85f).Box(s * 1.28f - 0.16f, 1.32f, 3.495f, s * 1.28f + 0.16f, 1.42f, 3.51f); k.Of(new Color(0.45f, 0.05f, 0.04f), 0.7f).Box(s * 1.42f - 0.07f, 1.60f, -3.44f, s * 1.42f + 0.07f, 1.74f, -3.40f); Tube(k, Iron, V(s * 0.7f, 0.82f, 3.10f), V(s * 0.7f, 0.82f, 3.42f), 0.06f, 0.045f, 8); Crate(k, s > 0 ? 0.92f : -1.48f, D, -3.2f, s > 0 ? 1.48f : -0.92f, 2.34f, -2.1f);
            Tube(k, Iron, V(s * 1.45f, D, 1.2f), V(s * 1.45f, D + 0.32f, 1.2f), 0.02f, 0.02f, 6); k.Of(Glass, 0.9f).Box(s * 1.45f - 0.06f, D + 0.30f, 1.14f, s * 1.45f + 0.06f, D + 0.42f, 1.24f);   // cameras all round: the crew has no windows
        }
        Tube(k, Green, V(-0.55f, D - 0.02f, 1.08f), V(-0.55f, D + 0.07f, 1.08f), 0.34f, 0.32f, 16); for (int q = -1; q <= 1; q++) k.Of(Glass, 0.95f).Box(-0.55f + q * 0.22f - 0.08f, D + 0.0f, 1.42f - Mathf.Abs(q) * 0.05f, -0.55f + q * 0.22f + 0.08f, D + 0.10f, 1.50f - Mathf.Abs(q) * 0.05f); Tube(k, Green, V(0.55f, D - 0.02f, 1.08f), V(0.55f, D + 0.06f, 1.08f), 0.34f, 0.32f, 16);
        k.Of(Iron, 0.2f); for (int q = 0; q < 6; q++) { float z = 2.95f - q * 0.13f, y = Mathf.Lerp(1.42f, D, (3.42f - z) / 1.97f); k.Box(0.25f, y, z - 0.03f, 1.15f, y + 0.045f, z + 0.03f); } k.Of(new Color(0.85f, 0.85f, 0.80f), 0.2f); CityMark(k, V(0f, 1.12f, 3.42f)); t.hull = k.ToMesh("hunter hull");

        // the turret: low, many-cornered, a launcher for two missiles on its left, sights on its roof
        k = new Kit(); var plan = new[] { new Vector2(0.42f, 1.18f), new Vector2(0.98f, 0.62f), new Vector2(1.08f, -0.35f), new Vector2(0.92f, -1.32f), new Vector2(-0.92f, -1.32f), new Vector2(-1.08f, -0.35f), new Vector2(-0.98f, 0.62f), new Vector2(-0.42f, 1.18f) }; System.Array.Reverse(plan);
        Prism(k, plan, 0.03f, 0.26f, 0.22f, 0f, Vector2.zero, false, true); Prism(k, plan, 0.26f, 0.74f, 0f, 0.20f, Vector2.zero, true, false); Tube(k, DarkG, V(0f, -0.04f, 0f), V(0f, 0.05f, 0f), 0.85f, 0.85f, 22, 0.1f, false);
        Crate(k, -1.52f, 0.36f, -0.95f, -1.10f, 0.72f, 0.45f, true); foreach (float y in new[] { 0.46f, 0.62f }) Tube(k, Color.black, V(-1.31f, y, 0.44f), V(-1.31f, y, 0.46f), 0.070f, 0.070f, 12, 0f); k.Of(DarkG, 0.15f).Box(-1.12f, 0.46f, -0.5f, -0.98f, 0.60f, 0.0f);
        Crate(k, -0.62f, 0.72f, 0.10f, -0.28f, 1.02f, 0.50f); k.Of(Glass, 0.95f).Box(-0.58f, 0.78f, 0.495f, -0.32f, 0.96f, 0.51f); Tube(k, Green, V(0.42f, 0.72f, -0.40f), V(0.42f, 0.95f, -0.40f), 0.15f, 0.14f, 14); Tube(k, DarkG, V(0.42f, 0.95f, -0.40f), V(0.42f, 1.17f, -0.40f), 0.17f, 0.15f, 14); k.Of(Glass, 0.95f).Box(0.33f, 0.99f, -0.27f, 0.51f, 1.12f, -0.235f); foreach (float s in new[] { -1f, 1f }) Tube(k, Iron, V(s * 0.72f, 0.70f, -1.1f), V(s * 0.75f, 2.4f, -1.2f), 0.011f, 0.005f, 5, 0.2f, false);
        Launchers(t, k, V(1.02f, 0.40f, -0.62f), 4); t.turret = k.ToMesh("hunter turret");
        k = new Kit(); Crate(k, -0.24f, -0.20f, 0.30f, 0.24f, 0.22f, 0.92f, true); Tube(k, DarkG, V(0f, 0f, 0.90f), V(0f, 0f, 1.35f), 0.095f, 0.065f, 12); Tube(k, Iron, V(0f, 0f, 1.30f), V(0f, 0f, 2.80f), 0.042f, 0.036f, 12, 0.3f); Tube(k, Iron, V(0f, 0f, 2.76f), V(0f, 0f, 3.05f), 0.055f, 0.055f, 12, 0.3f); for (int q = 0; q < 3; q++) k.Of(Color.black, 0f).Box(-0.058f, -0.018f, 2.82f + q * 0.07f, 0.058f, 0.018f, 2.85f + q * 0.07f); Tube(k, Iron, V(0.24f, -0.05f, 0.6f), V(0.24f, -0.05f, 0.95f), 0.022f, 0.022f, 8, 0.3f); t.gun = k.ToMesh("hunter gun");

        t.wheel = Wheel(t.r, 0.40f, true, false); t.sprocket = Wheel(t.driveR - 0.02f, 0.44f, true, true); t.body.SetMinMax(V(-1.68f, 0.50f, -3.45f), V(1.68f, 2.10f, 3.40f)); t.tower.SetMinMax(V(-1.45f, 0f, -1.3f), V(1.05f, 0.95f, 1.1f)); Afar(t); return t;
    }

    // the same from afar: boxes in the middle tone, with the running gear as one dark block
    static void Afar(TankShape t)
    {
        Color c = Color.Lerp(Green, DarkG, 0.35f); var k = new Kit(); Vector3 a = t.body.min, b = t.body.max; k.Of(Iron, 0.1f).Box(a.x + 0.1f, 0.02f, a.z + 0.35f, b.x - 0.1f, 1.1f, b.z - 0.35f); k.Of(c, 0.12f).Box(a.x, 0.78f, a.z, b.x, 1.55f, b.z - 0.5f); k.Of(c, 0.12f); k.Face(new Vector3(b.x, 0.9f, b.z), new Vector3(b.x, b.y, b.z - 1.9f), new Vector3(a.x, b.y, b.z - 1.9f), new Vector3(a.x, 0.9f, b.z)); k.Box(a.x, 1.55f, a.z, b.x, b.y, b.z - 1.9f); t.far = k.ToMesh("tank afar");
        k = new Kit(); Vector3 p = t.tower.min, q = t.tower.max; k.Of(c, 0.12f).Box(p.x, 0f, p.z, q.x, q.y - 0.18f, q.z - 0.4f); k.Box(p.x * 0.4f, 0.1f, q.z - 0.4f, q.x * 0.4f, 0.62f, q.z); t.farTurret = k.ToMesh("tank turret afar"); k = new Kit(); k.Of(c, 0.12f).Cone(new Vector3(0f, 0f, 0.6f), t.muzzle, t.ifv ? 0.05f : 0.12f, t.ifv ? 0.04f : 0.10f, 6); t.farGun = k.ToMesh("tank gun afar");
    }
}
