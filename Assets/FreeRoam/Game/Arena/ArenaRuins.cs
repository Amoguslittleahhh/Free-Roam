using System.Collections.Generic;
using UnityEngine;

// What makes the arenas a place that has been fought over: worn surfaces (Ruin.shader), photographed things instead of painted boxes (the props of Resources/Props), rubble, craters, burnt-out cars and tanks, bare trees, smoke on the horizon.
public partial class ArenaMap
{
    public enum Skin { Plaster, Concrete, Steel, Plank, Earth, Rock, Sack, Burnt, Brick, Street }
    Skin skin = Skin.Concrete; string street = "Concrete"; readonly System.Collections.Generic.Dictionary<(Skin, string), Material> skins = new System.Collections.Generic.Dictionary<(Skin, string), Material>();
    Material Of(Skin k)
    {
        var key = (k, k == Skin.Street ? street : ""); if (skins.TryGetValue(key, out var m) && m) return m; var sh = Shader.Find("FreeRoam/Ruin"); if (!sh || !sh.isSupported) return CityArt.Paint(); m = new Material(sh) { name = "ruin " + k, enableInstancing = true }; CityArt.Bind(m); m.SetFloat("_Kind", (int)k); m.SetColor("_BaseColor", Color.white); Texture2D T(string n) => Resources.Load<Texture2D>("Ruin/" + n);
        void City(string set, float tile) { var src = Resources.Load<Material>("PBR/" + set + "/" + set); if (src) { m.SetTexture("_BaseMap", src.GetTexture("_BaseMap")); m.SetTexture("_BumpMap", src.GetTexture("_BumpMap")); } m.SetFloat("_Tile", tile); }
        switch (k) { case Skin.Plaster: case Skin.Brick: m.SetTexture("_BaseMap", T("plaster")); m.SetTexture("_BumpMap", T("plaster_n")); break; case Skin.Concrete: City("Concrete", 2.6f); break; case Skin.Plank: m.SetTexture("_BaseMap", T("wood")); m.SetTexture("_BumpMap", T("wood_n")); break; case Skin.Earth: case Skin.Rock: m.SetTexture("_BaseMap", T("soil")); m.SetTexture("_BumpMap", T("soil_n")); break; case Skin.Street: City(street, street == "Paving" ? 2.4f : 3f); break; }
        bool gravel = k == Skin.Earth || k == Skin.Rock; m.SetTexture("_Map2", T(gravel ? "gravel" : "soil")); m.SetTexture("_Bump2", T(gravel ? "gravel_n" : "soil_n")); return skins[key] = m;
    }
    // everything drawn in here is of this stuff
    void In(Skin k, System.Action draw) { var was = skin; skin = k; draw(); skin = was; }

    // ---------- things photographed from real ones, drawn by PropInstancer ----------
    void Thing(string key, float x, float y, float z, float yaw = 0f, float scale = 1f) => PropInstancer.Add(key, O + new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f), scale);
    void Thing(string key, Vector3 p, Quaternion q, float scale = 1f) => PropInstancer.Add(key, O + p, q, scale);

    // ---------- shapes that are not boxes ----------
    static Vector3[] ballV; static int[] ballT, pebbleT; static Vector3[] pebbleV;
    static void Ball(int detail, out Vector3[] v, out int[] t)
    {
        var P = new List<Vector3> { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }; var F = new List<int> { 0, 4, 3, 0, 3, 5, 0, 5, 2, 0, 2, 4, 1, 3, 4, 1, 5, 3, 1, 2, 5, 1, 4, 2 }; for (int d = 0; d < detail; d++) { var N = new List<int>(); var mid = new Dictionary<(int, int), int>(); int M(int a, int b) { var k = a < b ? (a, b) : (b, a); if (!mid.TryGetValue(k, out int i)) { i = P.Count; P.Add((P[a] + P[b]).normalized); mid[k] = i; } return i; } for (int i = 0; i < F.Count; i += 3) { int a = F[i], b = F[i + 1], c = F[i + 2], ab = M(a, b), bc = M(b, c), ca = M(c, a); N.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca }); } F = N; } v = P.ToArray(); t = F.ToArray();
    }
    static float Bumps(Vector3 p) => Mathf.PerlinNoise(p.x * 1.7f + 31f, p.y * 1.7f + p.z * 1.1f + 17f) * 0.62f + Mathf.PerlinNoise(p.z * 3.9f + 5f, p.x * 3.1f - p.y * 3.3f + 63f) * 0.38f;
    // a broken stone: flat faces, no two alike. r: half its size
    void Lump(Color k, Vector3 c, Vector3 r, bool large = false, float rough = 0.55f)
    {
        if (ballV == null) { Ball(2, out ballV, out ballT); Ball(1, out pebbleV, out pebbleT); } var V = large ? ballV : pebbleV; var T = large ? ballT : pebbleT; var q = At(c); var u = CityArt.Code(k, 0f); Quaternion turn = Quaternion.Euler(R(-25f, 25f), R(0f, 360f), R(-25f, 25f)); Vector3 off = new Vector3(R(0f, 50f), R(0f, 50f), R(0f, 50f)); var w = new Vector3[V.Length]; for (int i = 0; i < V.Length; i++) { Vector3 p = V[i]; float n = 1f - rough + rough * 1.55f * Bumps(p * 1.3f + off); w[i] = c + turn * Vector3.Scale(p * n, r); }
        for (int i = 0; i < T.Length; i += 3) { Vector3 a = w[T[i]], b = w[T[i + 1]], d = w[T[i + 2]], n = Vector3.Cross(b - a, d - a).normalized; if (Vector3.Dot(n, (a + b + d) / 3f - c) < 0f) { (b, d) = (d, b); n = -n; } int s = q.v.Count; q.v.Add(a); q.v.Add(b); q.v.Add(d); for (int e = 0; e < 3; e++) { q.n.Add(n); q.uv.Add(u); } q.t.Add(s); q.t.Add(s + 1); q.t.Add(s + 2); }
    }
    // ground that swells: height(u, v) over a rectangle turned by yaw; u, v from -1 to 1. Smooth, in the colour k
    void Swell(Color k, float x, float z, float w, float d, float yaw, int nx, int nz, System.Func<float, float, float> height, System.Func<float, float, Color> tint = null)
    {
        var q = At(new Vector3(x, 0f, z)); Quaternion t = Quaternion.Euler(0f, yaw, 0f); int s = q.v.Count; var P = new Vector3[(nx + 1) * (nz + 1)]; for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { float u = i * 2f / nx - 1f, v = j * 2f / nz - 1f; P[j * (nx + 1) + i] = new Vector3(x, 0f, z) + t * new Vector3(u * w * 0.5f, height(u, v), v * d * 0.5f); }
        for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { int at = j * (nx + 1) + i; Vector3 dx = P[j * (nx + 1) + Mathf.Min(nx, i + 1)] - P[j * (nx + 1) + Mathf.Max(0, i - 1)], dz = P[Mathf.Min(nz, j + 1) * (nx + 1) + i] - P[Mathf.Max(0, j - 1) * (nx + 1) + i]; var n = Vector3.Cross(dz, dx).normalized; q.v.Add(P[at]); q.n.Add(n.y < 0f ? -n : n); q.uv.Add(CityArt.Code(tint != null ? tint(i * 2f / nx - 1f, j * 2f / nz - 1f) : k, 0f)); }
        for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { int a = s + j * (nx + 1) + i, b = a + nx + 1; q.t.Add(a); q.t.Add(b); q.t.Add(b + 1); q.t.Add(a); q.t.Add(b + 1); q.t.Add(a + 1); }
    }
    static readonly Color Rubble = C(0.52f, 0.48f, 0.43f), Clay = C(0.60f, 0.36f, 0.26f);
    // what is left of a wall: a heap with stones, bricks and bent bars. hard: one can take cover behind it
    void Heap(float x, float z, float w, float d, float h, bool hard = true, bool brick = true)
    {
        float o = R(0f, 99f); In(Skin.Earth, () => Swell(Rubble, x, z, w, d, 0f, 12, 12, (u, v) => { float e = Mathf.Clamp01(1f - Mathf.Pow(u * u * u * u + v * v * v * v, 0.5f)); return e <= 0f ? -0.06f : h * Mathf.Pow(e, 0.8f) * (0.62f + 0.62f * Mathf.PerlinNoise(u * 1.9f + o, v * 1.9f + o)) - 0.02f; }));
        int n = Mathf.RoundToInt(6 + w * d * 2.2f); for (int i = 0; i < n; i++) { float u = R(-1.15f, 1.15f), v = R(-1.15f, 1.15f), e = Mathf.Clamp01(1f - Mathf.Sqrt(u * u * u * u + v * v * v * v)), y = h * Mathf.Pow(e, 0.8f) * 0.85f, r = R(0.06f, 0.20f) * (Coin(0.15f) ? 1.8f : 1f); bool b = brick && Coin(0.45f); var at = new Vector3(x + u * w * 0.5f, y, z + v * d * 0.5f); if (b && r < 0.2f) In(Skin.Brick, () => { var m = Matrix4x4.TRS(at, Quaternion.Euler(R(0f, 360f), R(0f, 360f), R(0f, 360f)), Vector3.one); float l = R(0.10f, 0.22f); Draw(Clay, new Vector3(-l, -0.05f, -0.055f), new Vector3(l, 0.05f, 0.055f), 0f, m); }); else In(Skin.Concrete, () => Lump(Pale * R(0.75f, 1f), at, new Vector3(r * R(0.8f, 1.5f), r * 0.75f, r * R(0.8f, 1.5f)), false, 0.5f)); }
        for (int i = 0; i < 3; i++) if (h > 0.7f && Coin(0.6f)) { var a = new Vector3(x + R(-0.3f, 0.3f) * w, h * 0.5f, z + R(-0.3f, 0.3f) * d); var b = a + new Vector3(R(-0.7f, 0.7f), R(0.4f, 0.9f), R(-0.7f, 0.7f)); In(Skin.Steel, () => { Rod(C(0.30f, 0.16f, 0.10f), a, b, 0.011f, 0f, 5); Rod(C(0.30f, 0.16f, 0.10f), b, b + new Vector3(R(-0.3f, 0.3f), R(-0.2f, 0.3f), R(-0.3f, 0.3f)), 0.011f, 0f, 5); }); }
        if (!hard) return; var was = quiet; quiet = true; Hard(new Vector3(x - w * 0.36f, 0f, z - d * 0.36f), new Vector3(x + w * 0.36f, h * 0.52f, z + d * 0.36f)); Hard(new Vector3(x - w * 0.22f, 0f, z - d * 0.22f), new Vector3(x + w * 0.22f, h * 0.84f, z + d * 0.22f)); quiet = was;
    }
    // where a shell came down: a ring of thrown-up earth round a burnt hollow
    void Crater(float x, float z, float r)
    {
        float o = R(0f, 99f); In(Skin.Earth, () => Swell(Rubble, x, z, r * 2.6f, r * 2.6f, R(0f, 90f), 18, 18, (u, v) => { float l = Mathf.Sqrt(u * u + v * v) * 1.3f * (0.86f + 0.3f * Mathf.PerlinNoise(u * 2.1f + o, v * 2.1f + o)); return l > 1.28f ? -0.05f : 0.012f + 0.17f * Mathf.Exp(-Mathf.Pow((l - 0.78f) / 0.17f, 2f)) * (0.6f + 0.8f * Mathf.PerlinNoise(u * 5f + o, v * 5f)); }, (u, v) => { float l = Mathf.Sqrt(u * u + v * v) * 1.3f; return Color.Lerp(C(0.13f, 0.12f, 0.11f), Rubble * 0.86f, Mathf.InverseLerp(0.35f, 1.05f, l)); }));
        for (int i = 0; i < 12; i++) { float a = R(0f, 6.28f), l = r * R(0.6f, 1.7f), q = R(0.03f, 0.11f); In(Skin.Concrete, () => Lump(Pale * R(0.6f, 0.95f), new Vector3(x + Mathf.Cos(a) * l, q * 0.4f, z + Mathf.Sin(a) * l), Vector3.one * q)); }
    }
    // full sacks, each a little different
    void Sack(Color k, Vector3 c, float len, bool alongX, float tilt)
    {
        var q = At(c); var u = CityArt.Code(k, 0f); const int A = 10, B = 6; int s = q.v.Count; Quaternion t = Quaternion.Euler(R(-4f, 4f), (alongX ? 0f : 90f) + tilt, R(-5f, 5f)); float hx2 = len * 0.5f, hy = 0.125f, hz2 = 0.20f, o = R(0f, 50f); for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++)
            {
                float a = i * Mathf.PI * 2f / A, b = (j / (float)B - 0.5f) * Mathf.PI, cb = Mathf.Cos(b); Vector3 n = new Vector3(Mathf.Sin(b), cb * Mathf.Sin(a), cb * Mathf.Cos(a)); float P(float x) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.62f); Vector3 p = new Vector3(P(n.x) * hx2, P(n.y) * hy * (1f - 0.18f * n.x * n.x), P(n.z) * hz2) * (0.93f + 0.14f * Mathf.PerlinNoise(i * 0.7f + o, j * 0.9f + o)); q.v.Add(c + t * p); q.n.Add((t * new Vector3(n.x / hx2, n.y / hy, n.z / hz2)).normalized); q.uv.Add(u);
            }
        for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) { int a = s + j * (A + 1) + i, b = a + A + 1; q.t.Add(a); q.t.Add(b + 1); q.t.Add(b); q.t.Add(a); q.t.Add(a + 1); q.t.Add(b + 1); }
    }
    void Sacks(float x, float y, float z, bool alongX, float len) => In(Skin.Sack, () => { int n = Mathf.Max(2, Mathf.RoundToInt(len / 0.55f)); for (int r = 0; r < 4; r++) for (int i = 0; i < n - (r == 3 && Coin(0.4f) ? 1 : 0); i++) { float a = (i + 0.5f - n * 0.5f + (r % 2 == 0 ? 0f : 0.24f)) * (len / n), o = R(-0.03f, 0.03f); Sack(Sand * R(0.68f, 0.92f), new Vector3(x + (alongX ? a : o), y + 0.115f + r * 0.215f, z + (alongX ? o : a)), 0.62f, alongX, R(-5f, 5f)); } });

    // ---------- wrecks ----------
    static readonly string[] wreck = { "Camry", "Accent", "Vellfire", "Fortuner", "Prius" };
    void Piece(Mesh m, Vector3 p, Quaternion q, float s = 1f) { if (!m) return; var g = GameKit.Render(root, "wreck", m, Of(Skin.Burnt), true, true); g.transform.localPosition = p; g.transform.localRotation = q; g.transform.localScale = Vector3.one * s; }
    void Turned(Vector3 lo, Vector3 hi, Vector3 p, float yaw) { Hard(lo, hi, Quaternion.Euler(0f, yaw, 0f), p); float r = Mathf.Max(hi.x, hi.z) * 0.6f; plan2.Add(Rect.MinMaxRect(p.x - r, p.z - r, p.x + r, p.z + r)); }
    // a car burnt out down to the metal, on its rims
    void BurntCar(float x, float z, float yaw) { var m = Resources.Load<Mesh>("Cars/" + wreck[rnd.Next(wreck.Length)] + "/far"); if (!m) return; var b = m.bounds; Piece(m, new Vector3(x, -0.13f, z), Quaternion.Euler(R(-1f, 1f), yaw, R(-2.5f, 2.5f))); Turned(new Vector3(-b.extents.x * 0.92f, 0f, -b.extents.z * 0.97f), new Vector3(b.extents.x * 0.92f, b.size.y * 0.55f, b.extents.z * 0.97f), new Vector3(x, 0f, z), yaw); Turned(new Vector3(-b.extents.x * 0.8f, 0.5f, -b.extents.z * 0.72f), new Vector3(b.extents.x * 0.8f, b.size.y * 0.9f, b.extents.z * 0.42f), new Vector3(x, 0f, z), yaw); for (int i = 0; i < 5; i++) { float a = R(0f, 6.28f); In(Skin.Burnt, () => Lump(Dark, new Vector3(x + Mathf.Cos(a) * R(1.6f, 3f), 0.04f, z + Mathf.Sin(a) * R(1.6f, 3f)), new Vector3(R(0.05f, 0.25f), 0.04f, R(0.05f, 0.2f)))); } }
    void DeadTank(float x, float z, float yaw)
    {
        var k = Coin(0.6f) ? TankShape.Leopard : TankShape.Hunter; if (!k.hull) return; Quaternion q = Quaternion.Euler(0f, yaw, 0f), t = q * Quaternion.Euler(R(-4f, 1f), R(-60f, 60f), R(-7f, 7f)); var at = new Vector3(x, -0.05f, z); Piece(k.hull, at, q); var ring = at + q * k.ring + Vector3.down * 0.05f; Piece(k.turret, ring, t); if (k.gun) Piece(k.gun, ring + t * k.trunnion, t * Quaternion.Euler(R(4f, 10f), 0f, 0f)); foreach (float w in k.wheels) foreach (float s in new[] { -1f, 1f }) if (k.wheel && !Coin(0.12f)) Piece(k.wheel, at + q * new Vector3(s * k.trackX, k.r, w), q * Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f)); var b = k.hull.bounds; Turned(new Vector3(-b.extents.x * 0.95f, 0f, b.center.z - b.extents.z * 0.96f), new Vector3(b.extents.x * 0.95f, 1.72f, b.center.z + b.extents.z * 0.96f), new Vector3(x, 0f, z), yaw); Turned(new Vector3(-1.3f, 1.6f, -2.2f), new Vector3(1.3f, 2.5f, 1.3f), new Vector3(x, 0f, z), yaw);
    }

    // ---------- what still stands ----------
    // a tree the fire has been through
    void BareTree(float x, float z, float y = 0f, float size = 1f)
    {
        Color bark = C(0.20f, 0.175f, 0.15f); In(Skin.Plank, () => { void Branch(Vector3 a, Vector3 d, float len, float r, int left) { Vector3 b = a + d * len; var q = At(a); int n = q.uv.Count; q.Cylinder(a, b, r, r * 0.66f, left > 2 ? 9 : left > 1 ? 6 : 4, left == 0); Tint(q, n, bark * R(0.8f, 1.1f), 0f); if (left == 0) return; int kids = left > 2 ? 4 : left > 1 ? 3 : 2; for (int i = 0; i < kids; i++) { Vector3 e = (d * R(0.7f, 1.2f) + Quaternion.AngleAxis(360f * (i + R(0f, 0.7f)) / kids, d) * Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized * R(0.5f, 1f) + Vector3.up * 0.18f).normalized; Branch(Vector3.Lerp(a, b, i == 0 ? 0.98f : R(0.6f, 0.95f)), e, len * R(0.55f, 0.8f), r * 0.58f, left - 1); } } Branch(new Vector3(x, y - 0.1f, z), new Vector3(R(-0.1f, 0.1f), 1f, R(-0.1f, 0.1f)).normalized, R(2.2f, 3.2f) * size, 0.17f * size, Coin(0.25f) ? 2 : 3); }); var was = quiet; quiet = true; Hard(new Vector3(x - 0.16f, y, z - 0.16f), new Vector3(x + 0.16f, y + 3f, z + 0.16f)); quiet = was;
    }
    void Bushes(float x, float z, int n, float spread) { string[] k = { "shrub_02_a", "shrub_02_b", "shrub_02_c", "shrub_02_d" }; for (int i = 0; i < n; i++) Thing(k[rnd.Next(4)], x + R(-spread, spread), -0.03f, z + R(-spread, spread), R(0f, 360f), R(0.6f, 1.1f)); }
    // a wall whose top has come down in steps, with the broken edge showing; h: what still gives cover everywhere
    void Broken(Color k, float x0, float z0, float x1, float z1, float h, float t, Skin of)
    {
        bool along = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float a = along ? Mathf.Min(x0, x1) : Mathf.Min(z0, z1), b = along ? Mathf.Max(x0, x1) : Mathf.Max(z0, z1), mid = along ? (z0 + z1) * 0.5f : (x0 + x1) * 0.5f, o = R(0f, 99f); int n = Mathf.Max(2, Mathf.RoundToInt((b - a) / 0.55f)); float tall = h > 2f ? 0.9f : 0.3f; In(of, () =>
        {
            for (int i = 0; i < n; i++)
            {
                float p = Mathf.Lerp(a, b, i / (float)n), q = Mathf.Lerp(a, b, (i + 1f) / n), fall = Mathf.Max(0f, Mathf.PerlinNoise(p * 0.55f + o, o) * 1.7f - 0.7f) * tall + R(0f, 0.09f), y = h - fall; Vector3 lo = along ? new Vector3(p, 0f, mid - t * 0.5f) : new Vector3(mid - t * 0.5f, 0f, p), hi = along ? new Vector3(q, y, mid + t * 0.5f) : new Vector3(mid + t * 0.5f, y, q); Draw(k, lo, hi);
                if (fall > 0.08f) In(Skin.Brick, () => { for (int j = 0; j < 2; j++) { var m = Matrix4x4.TRS(along ? new Vector3(R(p, q), y + R(0f, 0.05f), mid + R(-0.3f, 0.3f) * t) : new Vector3(mid + R(-0.3f, 0.3f) * t, y + R(0f, 0.05f), R(p, q)), Quaternion.Euler(R(-12f, 12f), (along ? 0f : 90f) + R(-9f, 9f), R(-12f, 12f)), Vector3.one); Draw(Clay, new Vector3(-0.11f, -0.07f, -t * 0.38f), new Vector3(0.11f, 0.05f, t * 0.38f), 0f, m); } });
            }
        }); float cover = h > 2f ? h - 0.5f : h - 0.12f; Hard(along ? new Vector3(a, 0f, mid - t * 0.5f) : new Vector3(mid - t * 0.5f, 0f, a), along ? new Vector3(b, cover, mid + t * 0.5f) : new Vector3(mid + t * 0.5f, cover, b)); if (Coin(0.6f)) { float e = Coin() ? a : b; Heap(along ? e : mid, along ? mid : e, 1.9f, 1.9f, 0.55f, false); }
    }
    // the face of a cliff along the edge of the arena
    void Cliff(float x0, float z0, float x1, float z1, Vector3 into, float h, Color k)
    {
        float len = Mathf.Abs(x1 - x0) + Mathf.Abs(z1 - z0); int n = Mathf.RoundToInt(len / 2.2f), m = 9; Vector3 a = new Vector3(x0, 0f, z0), dir = (new Vector3(x1, 0f, z1) - a).normalized; float o = R(0f, 99f); Vector3 P(int i, int j) { float s = len * i / n, y = j / (float)m, out1 = Mathf.PerlinNoise(s * 0.045f + o, y * 1.1f) * 5.5f + Mathf.PerlinNoise(s * 0.21f + o, y * 3.7f + 9f) * 1.9f + Mathf.Floor((1f - y) * 3.99f) * 0.7f; return a + dir * s + into * (out1 * (1f - y * 0.55f) - 0.4f) + Vector3.up * (y * h * (0.84f + 0.3f * Mathf.PerlinNoise(s * 0.06f, o))); }
        In(Skin.Rock, () => { for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) { Vector3 p0 = P(i, j), p1 = P(i, j + 1), p2 = P(i + 1, j + 1), p3 = P(i + 1, j); void Tri(Vector3 u, Vector3 v, Vector3 w) { var q = At((u + v + w) / 3f); Vector3 nn = Vector3.Cross(v - u, w - u).normalized; if (Vector3.Dot(nn, into + Vector3.up * 0.2f) < 0f) { (v, w) = (w, v); nn = -nn; } int s = q.v.Count; q.v.Add(u); q.v.Add(v); q.v.Add(w); var c = CityArt.Code(k, 0f); for (int e = 0; e < 3; e++) { q.n.Add(nn); q.uv.Add(c); } q.t.Add(s); q.t.Add(s + 1); q.t.Add(s + 2); } Tri(p0, p1, p2); Tri(p0, p2, p3); } });
        // what one runs into: blocks that follow it, and stones at its foot
        for (int i = 0; i < n; i += 2) { Vector3 p = P(i, 1), q = P(Mathf.Min(n, i + 2), 1); float deep = Mathf.Min(Vector3.Dot(p - a, into), Vector3.Dot(q - a, into)) - 0.1f; if (deep < 0.2f) continue; Vector3 s0 = a + dir * (len * i / n), s1 = a + dir * (len * Mathf.Min(n, i + 2) / n) + into * deep; var was = quiet; quiet = true; Hard(Vector3.Min(s0, s1), Vector3.Max(s0, s1) + Vector3.up * (h * 0.8f)); quiet = was; if (Coin(0.5f)) { Vector3 e = a + dir * (len * (i + 1f) / n) + into * (deep + R(0.5f, 2f)); float r = R(0.3f, 0.9f); In(Skin.Rock, () => Lump(k * R(0.9f, 1.05f), e + Vector3.up * r * 0.3f, new Vector3(r, r * 0.8f, r), true)); } }
    }

    // ---------- the sky over it ----------
    // a column of smoke that leans with the wind; large and far away it stands on the horizon, small it rises from a wreck
    void Plume(float x, float y, float z, float size, Color k)
    {
        var g = new GameObject("smoke"); g.transform.SetParent(root, false); g.transform.localPosition = new Vector3(x, y, z); var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = ps.main; float life = 7f + size * 0.8f; m.duration = life; m.loop = true; m.prewarm = true; m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.8f, life * 1.1f); m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(size * 0.55f, size * 0.9f); m.startColor = k; m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 90; var em = ps.emission; em.rateOverTime = 34f / life; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = size * 0.22f; sh.rotation = new Vector3(90f, 0f, 0f);
        var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; float up = size * 0.42f; v.y = new ParticleSystem.MinMaxCurve(up * 0.8f, up * 1.1f); v.x = new ParticleSystem.MinMaxCurve(up * 0.25f, up * 0.45f); v.z = new ParticleSystem.MinMaxCurve(-up * 0.1f, up * 0.1f); var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 3.2f)); var q = ps.rotationOverLifetime; q.enabled = true; q.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f); var c = ps.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1.5f, 1.5f, 1.5f), 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.10f), new GradientAlphaKey(0.55f, 0.55f), new GradientAlphaKey(0f, 1f) }); c.color = gr; var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Effects.Puffs; r.maxParticleSize = 4f; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.sortMode = ParticleSystemSortMode.OldestInFront; ps.Play();
    }
    void War(int far, int near) { for (int i = 0; i < far; i++) { float a = (i + R(0f, 0.6f)) / far * Mathf.PI * 2f, r = R(60f, 170f); Plume(Mathf.Cos(a) * (hx + r), 4f, Mathf.Sin(a) * (hz + r), R(9f, 17f), C(0.10f, 0.095f, 0.09f) + new Color(0f, 0f, 0f, -0.25f)); } for (int i = 0, n = 0; i < 60 && n < near; i++) { float x = R(-hx + 8f, hx - 8f), z = R(8f, hz - 18f); if (!Spare(x, z, 3.4f)) continue; n++; Take(x - 3.2f, z - 3.2f, x + 3.2f, z + 3.2f); int seed = rnd.Next(); Both(s => { rnd = new System.Random(seed); BurntCar(s * x, s * z, R(0f, 360f)); Crater(s * x + 1.5f, s * z + 1f, 1.6f); Plume(s * x, 0.8f, s * z, 1.5f, new Color(0.11f, 0.10f, 0.10f, 0.5f)); }); } }
}
