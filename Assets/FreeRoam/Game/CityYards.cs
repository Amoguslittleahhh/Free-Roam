using System.Collections.Generic;
using UnityEngine;

// Open ground and what works on it: parks, plazas, the promenade, warehouses and the port, the bus depot, the army camp, and the steps down to the gun dealers.
public static partial class City
{
    // where heavy vehicles stand: tanks in the camp's yard, buses in the depot; heading in degrees
    public struct Stand { public Vector3 at; public float heading; }
    public static readonly List<Stand> TankSpots = new List<Stand>(), BusBays = new List<Stand>();
    static Stand StandAt(Site s, float x, float z, bool out_) { Vector3 f = out_ ? -s.inw : s.inw; return new Stand { at = s.P(x, 0.05f, z), heading = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg }; }

    // ---------- green ----------
    static void Park(Site s)
    {
        s.b.kind = Kind.Park; float w = s.w * 0.5f, d = s.d, mz = d * 0.5f; s.Ground(grassM, -w, 0f, w, d); s.Flat(SOIL, -1.2f, 0f, 1.2f, d, 0.02f); s.Flat(SOIL, -w, mz - 1.2f, w, mz + 1.2f, 0.022f);
        for (int k = 0; k < 7; k++) { float x = GameKit.Rf(-w + 3f, w - 3f), z = GameKit.Rf(3f, d - 3f); if (Mathf.Abs(x) < 3f || Mathf.Abs(z - mz) < 3f) continue; s.Tree(x, z, GameKit.Rf(1.1f, 1.6f)); }
        for (int k = 0; k < 4; k++) s.Seat(k < 2 ? -2.2f : 2.2f, mz + (k % 2 == 0 ? -6f : 6f), k < 2 ? 90f : -90f);
        // beds of tropical plants (palms, bananas, monstera, ferns) in the four quarters
        for (int k = 0; k < 4; k++) s.Shrubs(k < 2 ? GameKit.Rf(-w + 3f, -4f) : GameKit.Rf(4f, w - 3f), k % 2 == 0 ? GameKit.Rf(3f, mz - 4f) : GameKit.Rf(mz + 4f, d - 3f), GameKit.Rf(0.8f, 1.2f));
        if ((s.b.i + s.b.j) % 2 == 0) { float x = -w + 5.5f, z = 5.5f; foreach (float a in new[] { -2.2f, 2.2f }) foreach (float b in new[] { -2.2f, 2.2f }) s.Block(WOOD, x + a - 0.12f, 0f, z + b - 0.12f, x + a + 0.12f, 2.7f, z + b + 0.12f, Hard.Scenery, 0.1f, true); s.Flat(PALE, x - 2.8f, z - 2.8f, x + 2.8f, z + 2.8f, 0.03f); s.Pitched(TERRACOTTA, WOOD, x - 2.6f, z - 2.6f, x + 2.6f, z + 2.6f, 2.7f, 1.4f, 0.5f); TableSet(s, x, z); }
    }
    static void Plaza(Site s)
    {   // a fountain basin with a low wall and water
        s.b.kind = Kind.Plaza; float mz = s.d * 0.5f; s.Cyl(PALE, 0f, 0f, mz, 0f, 0.5f, mz, 4f, 4f, 24); s.c[waterM].Cylinder(s.P(0f, 0.495f, mz), s.P(0f, 0.506f, mz), 3.7f, 3.7f, 24); s.Cyl(PALE, 0f, 0f, mz, 0f, 2.2f, mz, 0.4f, 0.25f, 12); s.Cyl(PALE, 0f, 1.5f, mz, 0f, 1.62f, mz, 0.9f, 1.1f, 14); s.Round(0f, mz, 4f, 0f, 0.5f); { var f = s.P(0f, 0f, mz); foreach (var (a, b) in new[] { (3.9f, 1.7f), (2.9f, 2.9f), (1.7f, 3.9f) }) s.b.walls.Add(Rect.MinMaxRect(f.x - a, f.z - b, f.x + a, f.z + b)); }   /* nobody walks through the water */ s.Post(0f, mz, 0.4f, 2.2f);
        for (int k = 0; k < 4; k++) { float a = k * Mathf.PI * 0.5f + 0.785f; float x = Mathf.Cos(a) * 11f, z = mz + Mathf.Sin(a) * 11f; s.Tree(x, z, 1.2f); s.Flat(SOIL, x - 1f, z - 1f, x + 1f, z + 1f, 0.016f); } for (int k = 0; k < 4; k++) { float a = k * Mathf.PI * 0.5f; s.Seat(Mathf.Cos(a) * 7f, mz + Mathf.Sin(a) * 7f, -a * Mathf.Rad2Deg + 90f); }
        for (int k = 0; k < 4; k++) { float x = k < 2 ? -13f : 9f, z = k % 2 == 0 ? 3f : s.d - 5f; s.Block(PALE, x, 0f, z, x + 4f, 0.55f, z + 2f); s.Flat(SOIL, x + 0.2f, z + 0.2f, x + 3.8f, z + 1.8f, 0.56f); s.Box(HEDGE, x + 0.4f, 0.55f, z + 0.4f, x + 3.6f, 0.95f, z + 1.6f, 0f, false, true); }
    }
    static void Forest(Site s)
    {
        s.b.kind = Kind.Park; float w = s.w * 0.5f, d = s.d; s.Ground(grassM, -w, 0f, w, d); bool path = (s.b.i + s.b.j) % 2 == 0; if (path) { s.Flat(SOIL, -1f, 0f, 1f, d * 0.6f, 0.02f); s.Flat(SOIL, -1f, d * 0.6f - 1f, w, d * 0.6f + 1f, 0.022f); s.Seat(-2.2f, d * 0.6f, 90f); }
        for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++) { float x = -w + 5f + a * 11.2f + GameKit.Rf(-2.6f, 2.6f), z = 5f + b * 11f + GameKit.Rf(-2.6f, 2.6f); if (path && (Mathf.Abs(x) < 2f && z < d * 0.6f + 2f || Mathf.Abs(z - d * 0.6f) < 2f && x > -2f)) continue; s.Tree(x, z, GameKit.Rf(1.2f, 1.7f)); }
        for (int k = 0; k < 3; k++) { float x = GameKit.Rf(-w + 3f, w - 3f); if (Mathf.Abs(x) < 3f) x += 5f; s.Shrubs(x, GameKit.Rf(2f, d * 0.6f - 3f), GameKit.Rf(0.9f, 1.4f)); }
    }
    // the blocks by the sea: gardens, terraces with places to eat, and the great wheel
    static void Promenade(Site s)
    {
        if (s.b.i == 11 && s.b.j == 0) { Wheel(s); return; } int k = (s.b.i + s.b.j * 2) % 3; if (k == 0) { Park(s); return; } if (k == 1) { Plaza(s); return; }
        float w = s.w * 0.5f; Building(s.Part(-w, 0f, w, 13f), GameKit.Ri(2, 4), GameKit.Facade.Shop, GameKit.Ri(0, 6)); var g = s.Part(-w, 15f, w, 33f, 2); g.Flat(new Color(0.46f, 0.34f, 0.24f), -w, 0f, w, 18f, 0.014f, 0.1f);
        for (int a = 0; a < 6; a++) { float x = -13.5f + a * 5.4f; foreach (float z in new[] { 5f, 11f }) { TableSet(g, x, z); g.Cyl(STEEL, x, 0.7f, z, x, 2.5f, z, 0.03f, 0.03f, 5, 0.4f, false, true); g.Cyl(a % 2 == 0 ? CREAM : RED, x, 2.3f, z, x, 2.75f, z, 1.5f, 0.05f, 8, 0f, true, true); } } g.Tree(-15f, 15.6f); g.Tree(0f, 15.6f); g.Tree(15f, 15.6f); g.Hedge(-w, 0f, -3f, 0.5f, 0.8f); g.Hedge(3f, 0f, w, 0.5f, 0.8f);
    }
    static void Wheel(Site s)
    {   // 30 m high, its rim along the shore
        s.b.kind = Kind.Plaza; const float R = 14.5f, cy = 17f, cz = 16f; s.Flat(PALE, -16.5f, 0f, 16.5f, 33f, 0.014f); s.Block(PALE, -7f, 0f, cz - 4.5f, 7f, 0.5f, cz + 4.5f); Vector3 At(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r, z);
        void Rod(Color k, Vector3 a, Vector3 b, float r, bool small = false) => s.Cyl(k, a.x, a.y, a.z, b.x, b.y, b.z, r, r, 6, 0.3f, false, small);
        for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14f, b = (i + 1) * Mathf.PI / 14f; foreach (float z in new[] { cz - 1f, cz + 1f }) Rod(WHITE, At(a, R, z), At(b, R, z), 0.16f); Rod(WHITE, At(a, R, cz - 1f), At(a, R, cz + 1f), 0.08f, true); if (i % 2 == 0) { Rod(STEEL, At(a, 0.8f, cz), At(a, R, cz - 1f), 0.04f, true); Rod(STEEL, At(a, 0.8f, cz), At(a, R, cz + 1f), 0.04f, true); Vector3 c = At(a, R + 1.5f, cz); s.Ball(i % 4 == 0 ? BLUE : RED, c.x, c.y, c.z, 1.1f, 1f, 1.3f, 10, 0.5f); s.Ball(GLASS, c.x, c.y + 0.1f, c.z, 1.16f, 0.6f, 1.36f, 10, 0.9f); } }
        foreach (float e in new[] { -1f, 1f }) { foreach (float x in new[] { -6f, 6f }) { Rod(WHITE, new Vector3(x, 0.4f, cz + e * 3.6f), new Vector3(0f, cy, cz + e * 1.6f), 0.38f); s.Post(x, cz + e * 3.6f, 0.5f, 3f); } } s.Cyl(WHITE, 0f, cy, cz - 2f, 0f, cy, cz + 2f, 0.9f, 0.9f, 14, 0.3f);
        s.Block(BLUE, -13f, 0f, 3f, -8f, 3f, 6f, Hard.Concrete); s.Pane(GLASS, 0, -12.4f, 1.1f, -8.6f, 2.3f, 2.97f, 0.9f); s.Write("HARBOUR WHEEL", CityArt.BLUE, 0, -10.5f, 2.66f, 2.96f, 0.36f, 4.6f); s.Tree(13f, 6f); s.Tree(-13f, 28f); s.Tree(13f, 28f); s.Seat(9f, 4f, 180f); s.Seat(4f, 4f, 180f); s.Mass(-7f, cz - 4.5f, 7f, cz + 4.5f, 6f, false);
    }

    // ---------- work ----------
    static readonly Color[] sheet = { new Color(0.62f, 0.65f, 0.67f), new Color(0.36f, 0.48f, 0.56f), new Color(0.56f, 0.42f, 0.32f), new Color(0.46f, 0.54f, 0.44f) }, boxes = { new Color(0.62f, 0.18f, 0.13f), new Color(0.14f, 0.32f, 0.54f), new Color(0.82f, 0.48f, 0.13f), new Color(0.18f, 0.42f, 0.32f), new Color(0.72f, 0.72f, 0.70f), new Color(0.42f, 0.24f, 0.44f) };
    // a long hall of profiled sheet with loading doors on the street side
    static void Warehouse(Site s, int variant)
    {
        float w = s.w * 0.5f, d = s.d; const float h = 7.6f, z0 = 1.6f; Color k = sheet[(variant + s.b.i) % 4]; s.Flat(new Color(0.45f, 0.445f, 0.43f), -w, 0f, w, z0, 0.012f); s.Box(k, -w, 0f, z0, w, h, d); s.Pitched(k * 0.85f, k, -w, z0, w, d, h, 1.6f, 0.35f, false, 0.35f); s.Box(PALE, -w - 0.04f, 0f, z0 - 0.04f, w + 0.04f, 1.1f, d + 0.04f);
        for (float x = -w + 0.6f; x < w; x += 1.1f) { s.Box(k * 0.88f, x - 0.05f, 1.1f, z0 - 0.06f, x + 0.05f, h, z0, 0.2f, false, true); s.Box(k * 0.88f, x - 0.05f, 1.1f, d, x + 0.05f, h, d + 0.06f, 0.2f, false, true); }
        for (int i = 0; i < 4; i++) { float x = -w + s.w * (i + 0.5f) / 4f; s.Box(YELLOW, x - 2.35f, 0f, z0 - 0.2f, x - 2.1f, 4.4f, z0); s.Box(YELLOW, x + 2.1f, 0f, z0 - 0.2f, x + 2.35f, 4.4f, z0); s.Pane(STEEL, 0, x - 2.1f, 0f, x + 2.1f, 4.4f, z0 - 0.07f, 0.45f); for (int f = 1; f < 9; f++) s.Pane(STEEL * 0.7f, 0, x - 2.1f, f * 0.49f, x + 2.1f, f * 0.49f + 0.03f, z0 - 0.08f, 0.4f, true); s.Write((variant * 4 + i + 1).ToString("00"), CityArt.YELLOW, 0, x, 5.4f, z0 - 0.09f, 0.8f, 2f, false); }
        s.Drive(-w * 0.75f, -w * 0.25f); s.Drive(w * 0.25f, w * 0.75f); s.Solid(-w, 0f, z0, w, h, d, Hard.Concrete); s.Solid(-w, h, (z0 + d) * 0.5f - 3f, w, h + 0.8f, (z0 + d) * 0.5f + 3f, Hard.Concrete); s.Mass(-w, z0, w, d, h, true);
    }
    static void Crates(Site s, float x, float z, int n) { for (int i = 0; i < n; i++) { float a = x + (i % 3) * 1.35f, b = z + i / 3 * 1.35f, h = GameKit.Rf(0.7f, 1.7f); s.Box(WOOD, a, 0f, b, a + 1.2f, 0.14f, b + 1.2f, 0f, false, true); s.Box(i % 2 == 0 ? new Color(0.62f, 0.52f, 0.38f) : PALE, a + 0.05f, 0.14f, b + 0.05f, a + 1.15f, h, b + 1.15f, 0f, false, true); s.Solid(a, 0f, b, a + 1.2f, h, b + 1.2f); } }
    static void Warehouses(Site s)
    {
        s.b.kind = Kind.Yard; const float H = 16.5f; Warehouse(s.Part(-H, 0f, H, 13.4f), GameKit.Ri(0, 4)); Warehouse(s.Part(-H, 19.6f, H, 33f, 2), GameKit.Ri(4, 8)); var yard = s.Part(-H, 13.4f, H, 19.6f); yard.Flat(new Color(0.43f, 0.425f, 0.41f), -H, 0f, H, 6.2f, 0.012f); foreach (int e in new[] { 1, 3 }) { var q = yard.Turn(e); if (q.Open(0)) { q.Drive(-2.4f, 2.4f); break; } }
        Crates(yard, -9f, 0.5f, 4); Crates(yard, 5f, 4.2f, 3); yard.Block(JADE, 11f, 0f, 4.4f, 13.4f, 1.4f, 5.9f, Hard.Scenery, 0.2f);
    }
    static void ContainerStack(Site s, float x, float z, int high)
    {   // 12.2 x 2.44 x 2.59 m each
        for (int k = 0; k < high; k++)
        {
            Color c = boxes[GameKit.Ri(0, boxes.Length)]; float y = k * 2.6f; s.Box(c, x - 6.1f, y, z - 1.22f, x + 6.1f, y + 2.58f, z + 1.22f, 0.15f); foreach (int f in new[] { 0, 2 }) { float at = f == 0 ? z - 1.23f : z + 1.23f; for (int i = 0; i < 12; i++) s.Pane(c * 0.82f, f, x - 5.8f + i, y + 0.16f, x - 5.4f + i, y + 2.44f, at, 0.1f, true); } s.Pane(c * 0.8f, 1, z - 0.02f, y + 0.1f, z + 0.02f, y + 2.5f, x + 6.11f, 0.1f, true); foreach (float q in new[] { -0.7f, 0.7f }) s.Box(STEEL, x + 6.1f, y + 0.15f, z + q - 0.03f, x + 6.16f, y + 2.45f, z + q + 0.03f, 0.4f, false, true);
        }
        s.Solid(x - 6.1f, 0f, z - 1.22f, x + 6.1f, high * 2.6f, z + 1.22f, Hard.Concrete); s.Mass(x - 6.1f, z - 1.22f, x + 6.1f, z + 1.22f, high * 2.6f, high > 2);
    }
    static void YardFence(Site s, float gate0, float gate1)
    { const float H = 16.4f; float d = s.d - 0.1f; s.Fence(STEEL, -H, 0.1f, gate0, 0.1f, 2.2f, 3f, true); s.Fence(STEEL, gate1, 0.1f, H, 0.1f, 2.2f, 3f, true); s.Fence(STEEL, -H, 0.1f, -H, d, 2.2f, 3f, true); s.Fence(STEEL, H, 0.1f, H, d, 2.2f, 3f, true); s.Fence(STEEL, -H, d, H, d, 2.2f, 3f, true); s.Drive(gate0, gate1); }
    static void Containers(Site s)
    { s.b.kind = Kind.Yard; s.Ground(asphaltM, -16.5f, 0f, 16.5f, 33f); YardFence(s, -4f, 4f); for (int r = 0; r < 5; r++) foreach (float x in new[] { -9.4f, 9.4f }) { float z = 5f + r * 5.4f; int n = GameKit.Ri(0, 5); if (n > 0) ContainerStack(s, x, z, n); if (n > 0 && GameKit.Rf(0f, 1f) < 0.6f) ContainerStack(s, x, z + 2.5f, GameKit.Ri(1, n + 1)); } }
    // the quay: containers under a ship crane whose arm reaches out over the road to the water
    static void Quay(Site s)
    {
        s.b.kind = Kind.Yard; s.Ground(asphaltM, -16.5f, 0f, 16.5f, 33f); YardFence(s, 9f, 15f); Color k = new Color(0.78f, 0.30f, 0.12f); void Beam(float x0, float y0, float z0, float x1, float y1, float z1) => s.Box(k, x0, y0, z0, x1, y1, z1, 0.2f, true);
        foreach (float x in new[] { -13f, 5f }) { foreach (float z in new[] { 3f, 17f }) { Beam(x - 0.7f, 0f, z - 0.7f, x + 0.7f, 26f, z + 0.7f); s.Solid(x - 0.7f, 0f, z - 0.7f, x + 0.7f, 26f, z + 0.7f, Hard.Concrete); s.Box(DARK, x - 2f, 0f, z - 0.5f, x + 2f, 0.9f, z + 0.5f); s.Solid(x - 2f, 0f, z - 0.5f, x + 2f, 0.9f, z + 0.5f); } Beam(x - 0.6f, 12f, 3f, x + 0.6f, 13.2f, 17f); Beam(x - 0.6f, 25f, 3f, x + 0.6f, 26.2f, 17f); }
        Beam(-13f, 13.2f, 2.4f, 5f, 14.4f, 3.6f); Beam(-13f, 25f, 2.4f, 5f, 26.2f, 3.6f); Beam(-13f, 25f, 16.4f, 5f, 26.2f, 17.6f); foreach (float x in new[] { -6.4f, -2.4f }) Beam(x - 0.5f, 26.2f, -34f, x + 0.5f, 27.6f, 24f); for (float z = -32f; z < 24f; z += 7f) Beam(-6.4f, 26.6f, z, -2.4f, 27.1f, z + 0.5f); Beam(-7f, 26.2f, 2.4f, -5.8f, 38f, 3.6f); Beam(-3f, 26.2f, 2.4f, -1.8f, 38f, 3.6f); Beam(-7f, 37f, 2.4f, -1.8f, 38f, 3.6f); foreach (float x in new[] { -6.4f, -2.4f }) { s.Cyl(k, x, 37.6f, 3f, x, 27.6f, -28f, 0.14f, 0.14f, 5, 0.3f, false); s.Cyl(k, x, 37.6f, 3f, x, 27.6f, 22f, 0.14f, 0.14f, 5, 0.3f, false); }
        s.Box(WHITE, -5.8f, 23.2f, -12f, -3f, 25.6f, -9f, 0.2f, true); s.Box(PALE, -7.6f, 27.6f, 12f, -1.2f, 31f, 20f, 0f, true); s.Mass(-13.7f, 2.3f, 5.7f, 17.7f, 26f, false); ContainerStack(s, -4f, 7.4f, 2); ContainerStack(s, -4f, 11f, 3); for (int r = 0; r < 3; r++) { ContainerStack(s, -9.4f, 21.4f + r * 3.6f, GameKit.Ri(2, 6)); ContainerStack(s, 5f, 21.4f + r * 3.6f, GameKit.Ri(1, 5)); }
    }
    static void Tanks(Site s)
    {
        s.b.kind = Kind.Yard; s.Flat(new Color(0.46f, 0.455f, 0.44f), -16.5f, 0f, 16.5f, 33f, 0.012f); YardFence(s, -3f, 3f); foreach (var (x, z, r, h) in new[] { (-8.4f, 9.4f, 6f, 9f), (8.4f, 9.4f, 5f, 11f), (-7.4f, 24f, 6.6f, 8f), (8f, 24f, 6f, 10f) })
        {
            s.Cyl(WHITE, x, 0f, z, x, h, z, r, r, 28, 0.25f, false); s.Cyl(WHITE * 0.95f, x, h, z, x, h + 0.9f, z, r, 0.4f, 28, 0.2f, false); s.Cyl(STEEL, x, h - 0.12f, z, x, h, z, r + 0.12f, r + 0.12f, 28, 0.4f); s.Round(x, z, r, 0f, h, Hard.Concrete); s.Mass(x - r, z - r, x + r, z + r, h, false); for (float y = 0.4f; y < h; y += 0.4f) s.Box(STEEL, x - 0.25f, y, z - r - 0.3f, x + 0.25f, y + 0.04f, z - r, 0.4f, false, true);   // rungs
            foreach (float q in new[] { -0.28f, 0.28f }) s.Box(STEEL, x + q - 0.03f, 0f, z - r - 0.3f, x + q + 0.03f, h + 1f, z - r - 0.24f, 0.4f, false, true);
        }
        foreach (float x in new[] { -0.6f, 0f, 0.6f }) s.Cyl(STEEL, x, 0.5f, 15f, x, 0.5f, 32f, 0.16f, 0.16f, 8, 0.5f, false); s.Solid(-0.8f, 0f, 15f, 0.8f, 0.68f, 32f);
    }

    // flatted factories: units with roller shutters below, long windows above, a yard behind. dealer: steps down to an unmarked door in that yard
    static void Factories(Site s, bool dealer = false)
    {
        s.b.kind = Kind.Yard; const float H = 16.5f, G = 5f, F = 4f; int floors = GameKit.Ri(3, 6); float top = G + (floors - 1) * F; Color wall = new[] { new Color(0.74f, 0.72f, 0.66f), new Color(0.62f, 0.68f, 0.72f), new Color(0.76f, 0.66f, 0.52f) }[(s.b.i + s.b.j * 2) % 3], band = new[] { new Color(0.24f, 0.40f, 0.52f), new Color(0.60f, 0.26f, 0.18f), new Color(0.30f, 0.44f, 0.32f) }[(s.b.i * 2 + s.b.j) % 3];
        s.Box(wall, -H, 0f, 1.5f, H, top, 15f); s.Box(band, -H - 0.1f, G - 0.6f, 0.4f, H + 0.1f, G, 1.6f, 0f, true); for (int f = 1; f < floors; f++) { float y = G + (f - 1) * F; s.Windows(0, -H + 0.5f, H - 0.5f, 1.48f, y + 1.1f, 1, F, 12, 2.4f, 1.7f); s.Windows(2, -H + 0.5f, H - 0.5f, 15.02f, y + 1.1f, 1, F, 12, 2.4f, 1.7f); s.Box(band, -H, y + F - 0.5f, 1.3f, H, y + F - 0.2f, 15.2f, 0f, true); }
        for (int k = 0; k < 6; k++) { float x = -H + 2.75f + k * 5.5f; s.Box(wall * 0.9f, x - 2.9f, 0f, 1.2f, x - 2.6f, G, 1.5f); if (k == 2) { s.Door(0, x, 1.5f, 2.2f, 2.5f); continue; } s.Pane(k % 2 == 0 ? STEEL : band, 0, x - 2.3f, 0f, x + 2.3f, 3.9f, 1.47f, 0.4f); for (int f = 1; f < 9; f++) s.Pane(DARK, 0, x - 2.3f, f * 0.44f, x + 2.3f, f * 0.44f + 0.025f, 1.46f, 0.3f, true); s.Write("#01-" + (k * 2 + 1).ToString("00"), CityArt.WHITE, 0, x, 4.15f, 1.45f, 0.26f, 2.4f, false); }
        s.Write(StreetOf(s).ToUpperInvariant() + " INDUSTRIAL UNITS", CityArt.BLACK, 0, 0f, top - 0.9f, 1.25f, 0.8f, 26f, false); s.Roof(-H, 1.5f, H, 15f, top, wall, 3); s.Drive(-H + 1f, -4.4f); s.Drive(4.4f, H - 1f); s.Solid(-H, 0f, 1.5f, H, top, 15f, Hard.Concrete); s.Mass(-H, 1.5f, H, 15f, top, true);
        // the yard
        var yard = s.Part(-H, 15f, H, 33f); if (dealer) Dealer(yard, -6f, 7.6f, "a yard off " + StreetOf(s)); yard.Flat(new Color(0.42f, 0.415f, 0.40f), -H, 0f, H, 18f, 0.012f); foreach (int e in new[] { 1, 3 }) { var q = yard.Turn(e); if (q.Open(0)) { q.Drive(-7f, -1f); break; } } Crates(yard, 8f, 8f, 5); Crates(yard, -14f, 12f, 3); yard.Fence(STEEL, -16.4f, 17.9f, 16.4f, 17.9f, 2.2f, 3f, true);
        if (dealer) { yard.Block(PALE, -9.4f, 0f, 9.2f, 1.2f, 3.6f, 14.8f, Hard.Concrete); yard.Box(band, -9.6f, 3.6f, 9f, 1.4f, 3.8f, 15f, 0f, true); yard.Mass(-9.4f, 9.2f, 1.2f, 14.8f, 3.7f, true); yard.Leaf(STEEL, 0, -7.6f, 9.2f, 1f, 2.1f, 0.4f); } else { for (int k = 0; k < 5; k++) { yard.Line(-12f + k * 2.6f, 5f, -12f + k * 2.6f, 10f); if (k < 4) yard.Bay(-10.7f + k * 2.6f, 7.5f, true, 0.4f); } yard.Tree(13f, 14f); }
    }

    // Steps down to an unmarked steel door, along x: from x to x + 5.1, 1.6 m wide around z. The ground is open there.
    static Place Dealer(Site s, float x, float z, string where)
    {
        const float DEEP = 2.2f, TREAD = 0.28f, HALFW = 0.8f; const int STEPS = 12; float x1 = x + 5.1f, under = -DEEP - 0.2f; Color c = new Color(0.44f, 0.43f, 0.41f); var hole = s.Area(x, z - HALFW, x1, z + HALFW); holes.Add(hole); s.b.walls.Add(hole);
        for (int k = 0; k < STEPS; k++) s.Block(c, x + k * TREAD, under, z - HALFW, x + (k + 1) * TREAD, -DEEP * (k + 1) / STEPS, z + HALFW, Hard.Concrete); s.Block(c * 0.9f, x + STEPS * TREAD, under, z - HALFW, x1, -DEEP, z + HALFW, Hard.Concrete);
        s.Block(c, x, under, z - HALFW - 0.2f, x1 + 0.25f, 0.95f, z - HALFW, Hard.Concrete); s.Block(c, x, under, z + HALFW, x1 + 0.25f, 0.95f, z + HALFW + 0.2f, Hard.Concrete); var end = s.Block(c, x1, under, z - HALFW, x1 + 0.25f, 0.95f, z + HALFW, Hard.Concrete);
        // the door: rusty steel, a slit to look through, a lamp above it
        Color rust = new Color(0.27f, 0.25f, 0.24f); s.Pane(DARK, 3, z - 0.58f, -DEEP, z + 0.58f, -DEEP + 2.12f, x1 - 0.015f, 0.2f); s.Pane(rust, 3, z - 0.5f, -DEEP, z + 0.5f, -DEEP + 2.05f, x1 - 0.03f, 0.35f); s.Pane(DARK, 3, z - 0.17f, -DEEP + 1.55f, z + 0.17f, -DEEP + 1.64f, x1 - 0.04f, 0.2f, true); s.Box(STEEL, x1 - 0.09f, -DEEP + 0.98f, z + 0.3f, x1 - 0.03f, -DEEP + 1.1f, z + 0.42f, 0.5f, true, true); foreach (float y in new[] { 0.3f, 1f, 1.8f }) s.Box(rust * 0.7f, x1 - 0.05f, -DEEP + y, z - 0.5f, x1 - 0.03f, -DEEP + y + 0.06f, z + 0.5f, 0.3f, true, true);
        s.Box(DARK, x1 - 0.34f, 0.12f, z - 0.12f, x1, 0.2f, z + 0.12f, 0.2f, true, true); s.Glow(x1 - 0.32f, z - 0.09f, x1 - 0.14f, z + 0.09f, 0.08f);
        var p = s.Add(PlaceKind.GunDealer, Unique("The back room", s), x1 - 0.9f, z, x1 + 0.3f, z - 4f, x1 + 9.3f, z + 4f, 1, end, 2.6f, 0f, true); p.door = p.counter = s.P(x1 - 0.9f, -DEEP, z); p.outward = -s.right; p.baseY = KERB - DEEP; cellars.Add(s.Area(x1 + 0.1f, z - 4.1f, x1 + 9.4f, z + 4.1f)); p.name = "Back room, " + where; if (GunShopDoor == Vector3.zero) GunShopDoor = p.door; return p;
    }

    // ---------- buses ----------
    static Place BusDepot(Site s, string name)
    {
        name = Unique(name, s); s.b.kind = Kind.Yard; const float H = 16.5f; s.Ground(asphaltM, -H, 0f, H, 33f); s.Drive(-3f, 5f); s.Drive(9f, 15.4f); s.Fence(STEEL, -H + 0.1f, 32.9f, H - 0.1f, 32.9f, 2.2f, 3f, true); foreach (float e in new[] { -1f, 1f }) s.Fence(STEEL, e * 16.4f, 0.1f, e * 16.4f, 32.9f, 2.2f, 3f, true); s.Fence(STEEL, 5.2f, 0.1f, 8.8f, 0.1f, 2.2f, 3f, true);
        // the shed: a roof on columns over six bays 13 m long
        s.Box(JADE, -7.4f, 6f, 15.4f, H, 6.9f, 32.4f, 0.2f, true); s.Flat(ROOF, -7.2f, 15.6f, H - 0.2f, 32.2f, 6.91f); s.Solid(-7.4f, 6f, 15.4f, H, 6.9f, 32.4f); foreach (float z in new[] { 15.8f, 24f, 32f }) for (int k = 0; k < 4; k++) { float x = -7f + k * 7.72f; s.Block(WHITE, x - 0.22f, 0f, z - 0.22f, x + 0.22f, 6f, z + 0.22f, Hard.Concrete); s.Pane(YELLOW, 0, x - 0.22f, 0f, x + 0.22f, 1.1f, z - 0.23f, 0.1f, true); }
        for (int k = 0; k <= 6; k++) s.Line(-7f + k * 3.86f, 16f, -7f + k * 3.86f, 31.6f, k % 2 == 0 ? (Color?)null : YELLOW); for (int k = 0; k < 6; k++) { BusBays.Add(StandAt(s, -5.07f + k * 3.86f, 23.8f, true)); s.Write((k + 1).ToString(), CityArt.GREEN, 0, -5.07f + k * 3.86f, 6.45f, 15.37f, 0.5f, 1f); } for (int k = 0; k < 3; k++) s.Glow(-4f + k * 7f, 20f, -1f + k * 7f, 20.3f, 5.96f);
        // offices, the sign, the fuel pump
        s.Box(WHITE, -15.6f, 0f, 3f, -8.4f, 7.2f, 14f); s.Box(JADE, -15.7f, 3.3f, 2.9f, -8.3f, 3.9f, 14.1f, 0f, true); s.Windows(0, -15.2f, -8.8f, 2.98f, 4.6f, 1, 3f, 3, 1.7f, 1.4f); s.Windows(1, 3.6f, 13.4f, -8.38f, 1f, 2, 3.6f, 4, 1.7f, 1.4f); s.Door(0, -12f, 3f, 2.2f, 2.5f, JADE); s.Roof(-15.6f, 3f, -8.4f, 14f, 7.2f, WHITE, 0, 0.6f); s.Write(name.ToUpperInvariant(), CityArt.GREEN, 0, -12f, 3.6f, 2.87f, 0.5f, 7f, true, 7.2f);
        s.Block(PALE, -13.4f, 0f, 18f, -10.6f, 0.16f, 26f); s.Block(YELLOW, -12.4f, 0.16f, 20f, -11.6f, 1.8f, 21f, Hard.Scenery, 0.3f); s.Block(YELLOW, -12.4f, 0.16f, 23f, -11.6f, 1.8f, 24f, Hard.Scenery, 0.3f); var solid = s.Solid(-15.6f, 0f, 3f, -8.4f, 7.2f, 14f, Hard.Concrete); s.Mass(-15.6f, 3f, -8.4f, 14f, 7.2f, true); s.Mass(-7.4f, 15.4f, H, 32.4f, 6.9f, false);
        return s.Add(PlaceKind.Depot, name, -12f, 1.9f, -15.6f, 3f, -8.4f, 14f, 2, solid, 3.6f);
    }

    // ---------- the army ----------
    // two blocks facing each other across a road: 'gate' the camp proper with guard house, parade square and barracks; the other the vehicle yard with its shed
    static void Camp(Site s, bool gate)
    {
        const float H = 16.4f; Color cream = new Color(0.78f, 0.75f, 0.63f); s.b.kind = Kind.Camp; s.Ground(grassM, -H - 0.1f, 0f, H + 0.1f, 33f); float g0 = gate ? -3.4f : -4.6f, g1 = gate ? 3.4f : 4.6f; void F(float x0, float z0, float x1, float z1) { s.Fence(OLIVE, x0, z0, x1, z1, 2.6f, 3f, true); }
        F(-H, 0.1f, g0, 0.1f); F(g1, 0.1f, H, 0.1f); F(-H, 0.1f, -H, 32.9f); F(H, 0.1f, H, 32.9f); F(-H, 32.9f, H, 32.9f); s.Drive(g0, g1); foreach (float x in new[] { g0 - 0.35f, g1 + 0.35f }) s.Block(cream, x - 0.35f, 0f, -0.2f, x + 0.35f, 2.9f, 0.5f, Hard.Concrete);
        if (!gate)
        {
            s.Ground(asphaltM, -14.6f, 0.4f, 14.6f, 31.6f, 0.025f); s.Box(OLIVE, -14.6f, 5.6f, 15f, 14.6f, 6.4f, 31.4f, 0.1f, true); s.Solid(-14.6f, 5.6f, 15f, 14.6f, 6.4f, 31.4f); s.Block(cream, -14.6f, 0f, 31f, 14.6f, 5.6f, 31.4f, Hard.Concrete); foreach (float x in new[] { -14.4f, 14.4f }) s.Block(cream, x - 0.2f, 0f, 15f, x + 0.2f, 5.6f, 31f, Hard.Concrete); foreach (float x in new[] { -7.2f, 0f, 7.2f }) s.Block(cream, x - 0.25f, 0f, 15f, x + 0.25f, 5.6f, 15.5f, Hard.Concrete);   // the shed is open to the yard
            for (int k = 0; k < 4; k++) { float x = -10.8f + k * 7.2f; TankSpots.Add(StandAt(s, x, 23f, true)); s.Write("BAY " + (k + 1), CityArt.YELLOW, 0, x, 6f, 14.97f, 0.45f, 3f, false); s.Line(x - 3.4f, 15.6f, x - 3.4f, 30.6f, YELLOW); s.Glow(x - 1f, 22f, x + 1f, 22.3f, 5.56f); }
            s.Mass(-14.6f, 15f, 14.6f, 31.4f, 6.4f, false); s.Write("NO ENTRY", CityArt.RED, 0, -9.6f, 1.5f, 0f, 0.42f, 4f, false); s.Write("VEHICLE YARD", CityArt.GREEN, 0, 10f, 1.5f, 0f, 0.42f, 5f, false); s.Block(YELLOW, 12f, 0f, 5f, 13f, 1.7f, 6f, Hard.Scenery, 0.3f);
            // sandbags and a watch tower
            for (int r = 0; r < 3; r++) for (int k = 0; k < 6 - r % 2; k++) s.Box(new Color(0.52f, 0.46f, 0.34f), -13.6f + k * 0.62f + r % 2 * 0.31f, r * 0.27f, 3.2f, -13.02f + k * 0.62f + r % 2 * 0.31f, (r + 1) * 0.27f - 0.02f, 3.7f, 0f, false, true); s.Solid(-13.6f, 0f, 3.2f, -9.9f, 0.8f, 3.7f);
            foreach (float x in new[] { -14f, -11.6f }) foreach (float z in new[] { 6f, 8.4f }) { s.Box(OLIVE, x - 0.12f, 0f, z - 0.12f, x + 0.12f, 9f, z + 0.12f); s.Post(x, z, 0.16f, 6f); } s.Box(OLIVE, -14.4f, 6f, 5.6f, -11.2f, 6.2f, 8.8f, 0f, true); s.Box(OLIVE, -14.4f, 6.2f, 5.6f, -11.2f, 7.2f, 5.7f); s.Box(OLIVE, -14.4f, 6.2f, 8.7f, -11.2f, 7.2f, 8.8f); s.Box(OLIVE, -14.4f, 6.2f, 5.7f, -14.3f, 7.2f, 8.7f); s.Box(OLIVE, -11.3f, 6.2f, 5.7f, -11.2f, 7.2f, 8.7f); s.Pitched(OLIVE, OLIVE, -14.6f, 5.4f, -11f, 9f, 8.6f, 1.1f, 0.2f); s.Solid(-14.4f, 6f, 5.6f, -11.2f, 7.2f, 8.8f); return;
        }
        // guard house, barrier and the name of the camp
        string name = Unique("Tanglewood Camp", s); s.Ground(asphaltM, -3.2f, 0f, 3.2f, 9f, 0.025f); s.Box(cream, 4.4f, 0f, 1f, 8.6f, 3f, 5f); s.Box(OLIVE, 4f, 3f, 0.6f, 9f, 3.3f, 5.4f, 0f, true); s.Pane(GLASS, 0, 5f, 1f, 8f, 2.3f, 0.98f, 0.9f); s.Pane(GLASS, 3, 1.4f, 1f, 3f, 2.3f, 4.38f, 0.9f); s.Leaf(OLIVE, 3, 4.1f, 4.4f, 0.95f, 2.1f); var solid = s.Solid(4.4f, 0f, 1f, 8.6f, 3.3f, 5f, Hard.Concrete); s.Mass(4.4f, 1f, 8.6f, 5f, 3.2f, false);
        s.Block(RED, 3.1f, 0f, 1.7f, 3.5f, 1.1f, 2.1f, Hard.Scenery, 0.2f); for (int k = 0; k < 6; k++) s.Box(k % 2 == 0 ? RED : WHITE, -2.9f + k, 0.98f, 1.86f, -1.9f + k, 1.08f, 1.94f, 0.2f, true, true); s.Solid(-2.9f, 0.9f, 1.84f, 3.1f, 1.1f, 1.96f);
        s.Write("TANGLEWOOD CAMP", CityArt.GREEN, 0, -9.6f, 1.6f, 0f, 0.7f, 10.6f, false, 11f); s.Write("RESTRICTED AREA", CityArt.RED, 0, 12f, 1.5f, 0f, 0.36f, 5f, false);
        // the parade square and the barracks
        s.Flat(new Color(0.50f, 0.49f, 0.47f), -12f, 9f, 12f, 21f, 0.02f); s.Line(-11.6f, 9.4f, 11.6f, 9.4f); s.Line(-11.6f, 20.6f, 11.6f, 20.6f); s.Line(-11.6f, 9.4f, -11.6f, 20.6f); s.Line(11.6f, 9.4f, 11.6f, 20.6f); s.Block(PALE, -2f, 0f, 19f, 2f, 0.5f, 20.6f); s.Cyl(WHITE, 0f, 0.5f, 20f, 0f, 11f, 20f, 0.07f, 0.05f, 6, 0.4f); s.Post(0f, 20f, 0.08f, 11f); s.Box(RED, 0.06f, 9.6f, 19.98f, 2f, 10.8f, 20.02f, 0f, true, true);
        s.Box(cream, -13f, 0f, 23f, 13f, 9.9f, 31f); s.Pitched(new Color(0.25f, 0.34f, 0.22f), cream, -13f, 23f, 13f, 31f, 9.9f, 2.4f, 0.7f); s.Windows(0, -12.6f, 12.6f, 22.98f, 1f, 3, 3.3f, 9, 1.7f, 1.3f); s.Windows(2, -12.6f, 12.6f, 31.02f, 1f, 3, 3.3f, 9, 1.7f, 1.3f); for (int f = 1; f < 3; f++) s.Box(OLIVE, -13.1f, f * 3.3f - 0.25f, 22.9f, 13.1f, f * 3.3f, 31.1f, 0f, true); s.Leaf(OLIVE, 0, 0f, 23f, 1.8f, 2.3f); s.Solid(-13f, 0f, 23f, 13f, 9.9f, 31f, Hard.Concrete); s.Mass(-13f, 23f, 13f, 31f, 9.9f, true); s.Tree(-14.4f, 6f); s.Tree(13.6f, 8f); s.Tree(-14.4f, 14f);
        var p = s.Add(PlaceKind.Camp, name, 2.2f, -1f, -13f, 23f, 13f, 31f, 3, solid, 3.3f); p.open = true;
    }
}
