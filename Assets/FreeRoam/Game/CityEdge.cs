using System.Collections.Generic;
using UnityEngine;

// The edge of the city, where one can see why it ends: the sea behind a quay wall with a railing in the south and east, a canal behind a fence in the west, the noise barrier of an expressway in the north. What stops the player is always the thing that is drawn.
public static partial class City
{
    const float QUAY = 8f, BANK = 5f, VERGE = 4.4f, SEA = -1.5f;   // widths of the strips beyond the last roads; height of the water
    static Work edge;

    static void BuildEdge()
    {
        float E = HALF + ROAD * 0.5f, far = 2600f; var t = new GameObject("lot_edge").transform; t.SetParent(root, false);
        // the road surface under the whole city and the solid ground, both open where steps lead down
        // (one square for each block, corner to corner, so that no gaps open between them; under a block with steps the middle is left out)
        var road = new GameKit.MB(); float Line(int k) => k < 0 ? -E : k > N ? E : Road(k); void Four(float ax, float az, float bx, float bz, float cx, float cz, float dx, float dz) { Vector2 U(float x, float z) => new Vector2(x / 4f, z / 4f); road.Quad(new Vector3(ax, 0f, az), new Vector3(bx, 0f, bz), new Vector3(cx, 0f, cz), new Vector3(dx, 0f, dz), Vector3.up, U(ax, az), U(bx, bz), U(cx, cz), U(dx, dz)); }
        for (int i = -1; i <= N; i++) for (int j = -1; j <= N; j++)
        {
            float x0 = Line(i), x1 = Line(i + 1), z0 = Line(j), z1 = Line(j + 1); bool open = false; foreach (var h in holes) open |= h.xMin > x0 && h.xMax < x1 && h.yMin > z0 && h.yMax < z1; if (!open) { road.Flat(x0, z0, x1, z1, 0f, 4f); continue; }
            var b = Blocks[i, j]; float a = b.x0 + 2f, c = b.x1 - 2f, e = b.z0 + 2f, g = b.z1 - 2f; Four(x0, z0, x0, z1, a, g, a, e); Four(x0, z1, x1, z1, c, g, a, g); Four(x1, z1, x1, z0, c, e, c, g); Four(x1, z0, x0, z0, a, e, c, e);
        }
        GameKit.Render(t, "asphalt", ToMesh(road, "asphalt", false), asphaltM, false, true).GetComponent<MeshRenderer>().receiveShadows = true;
        var deep = new List<Rect>(holes); deep.AddRange(cellars);   // (the dealers' cellars, too: above them lies only the pavement)
        foreach (var r in Around(Rect.MinMaxRect(-E - BANK - 0.1f, -E - QUAY, E + QUAY, E + VERGE + 0.4f), deep)) GameKit.Solid(t, new Vector3(r.xMin, -2f, r.yMin), new Vector3(r.xMax, 0f, r.yMax), "ground");
        GameKit.Solid(t, new Vector3(-E - 600f, -7f, -E - 600f), new Vector3(E + 600f, -5f, E + 600f), "ground");   // the bed of the sea: whatever goes over the edge does not fall for ever (see Tick)

        // the four sides in pieces of about 100 m
        const int n = 12; edge = null;
        for (int k = 0; k < n; k++) { float a = Mathf.Lerp(-E, E, k / (float)n), b = Mathf.Lerp(-E, E, (k + 1f) / n); Shore(Strip(t, Rect.MinMaxRect(a, -E - QUAY, b, -E), 2)); Shore(Strip(t, Rect.MinMaxRect(E, a, E + QUAY, b), 3)); Canal(Strip(t, Rect.MinMaxRect(-E - BANK, a, -E, b), 1)); Barrier(Strip(t, Rect.MinMaxRect(a, E, b, E + VERGE), 0)); }
        // and the corners between them
        { var s = Strip(t, Rect.MinMaxRect(E, -E - QUAY, E + QUAY, -E), 2); s.Ground(walkM, -4f, 0f, 4f, QUAY, -0.14f); Parapet(s); Parapet(new Site(s.o, s.rect, 3)); }
        { var s = Strip(t, Rect.MinMaxRect(E, E, E + QUAY, E + VERGE), 3); s.Ground(walkM, -VERGE * 0.5f, 0f, VERGE * 0.5f, QUAY, -0.14f); Parapet(s); Wall4(new Site(s.o, s.rect, 0)); }
        { var s = Strip(t, Rect.MinMaxRect(-E - BANK, E, -E, E + VERGE), 1); s.Ground(grassM, -VERGE * 0.5f, 0f, VERGE * 0.5f, BANK, -0.145f); Channel(s); Wall4(new Site(s.o, s.rect, 0)); }
        { var s = Strip(t, Rect.MinMaxRect(-E - BANK, -E - QUAY, -E, -E), 1); s.Ground(walkM, -QUAY * 0.5f, 0f, QUAY * 0.5f, BANK, -0.14f); Channel(s); Parapet(new Site(s.o, s.rect, 2)); }
        foreach (var o in edges) o.c.Emit(o.t, o.t.name); edges.Clear();

        // water and land as far as one can see
        var sea = new GameKit.MB(); sea.Flat(-far, -far, far, -E - QUAY, SEA, 8f); sea.Flat(E + QUAY, -E - QUAY, far, far, SEA, 8f); GameKit.Render(t, "sea", ToMesh(sea, "sea", false), waterM, false, true);
        float bank = -E - BANK - 19f; var land = new GameKit.MB(); land.Flat(-far, -E - QUAY, bank, far, -0.15f, 6f); land.Flat(bank, E + VERGE, E + QUAY, far, -0.15f, 6f); GameKit.Render(t, "land", ToMesh(land, "land", false), grassM, false, true);
        var bg = new Work { b = new Block(), t = t }; var w = new Site(bg, Rect.MinMaxRect(-far, -far, far, far), 0); void Quay(Rect r, int side) { var s = new Site(bg, r, side); s.Pane(CONCRETE * 0.7f, 2, -s.w * 0.5f, -5f, s.w * 0.5f, -0.15f, s.d); }
        Quay(Rect.MinMaxRect(-far, -E - QUAY, bank, -E), 2); Quay(Rect.MinMaxRect(E, E, E + QUAY, far), 3);
        // the woods beyond, and more of the city behind them
        for (float x = -E - 60f; x < E; x += 13f) for (int r = 0; r < 2; r++) Place(t, GameKit.Rf(0f, 1f) < 0.7f ? (r == 0 ? "RainC" : "AngsanaA") : "Palm", new Vector3(x + GameKit.Rf(-4f, 4f), -0.15f, E + 12f + r * 13f + GameKit.Rf(-3f, 3f)), GameKit.Rf(0f, 360f), GameKit.Rf(1f, 1.4f)); for (float z = -E; z < E; z += 13f) for (int r = 0; r < 2; r++) Place(t, GameKit.Rf(0f, 1f) < 0.7f ? "AngsanaB" : "Palm", new Vector3(bank - 6f - r * 13f + GameKit.Rf(-3f, 3f), -0.15f, z + GameKit.Rf(-4f, 4f)), GameKit.Rf(0f, 360f), GameKit.Rf(1f, 1.4f));
        for (int k = 0; k < 26; k++)
        {
            bool north = k % 2 == 0; float along = Mathf.Lerp(-E, E, (k + GameKit.Rf(0f, 1f)) / 26f), off = GameKit.Rf(90f, 330f), h = GameKit.Ri(12, 30) * GameKit.FLOOR, len = GameKit.Rf(18f, 34f); Vector3 at = north ? new Vector3(along, 0f, E + off) : new Vector3(bank - off, 0f, along);
            var s = new Site(bg, new Rect(at.x - len, at.z - 7f, north ? len * 2f : 14f, north ? 14f : len * 2f), north ? 0 : 1); Color fw = pales[k % pales.Length]; s.Fronts(-s.w * 0.5f, -0.3f, 0f, s.w * 0.5f, h, s.d, 3.2f, GameKit.FLOOR, c => k % 3 == 0 ? Op.At(Glaze.Curtain, 0f, c, 0.7f, 60f, 2, (Glass)(1 + k % 5)) : Op.Mid(Glaze.Home, c, 1.9f, 0.95f, 1.4f, 2), k % 3 == 0 ? dark : fw, alu); s.Flat(ROOF, -s.w * 0.5f, 0f, s.w * 0.5f, s.d, h); for (int q = 0; k % 3 != 0 && q < 3; q++) s.Proud(q % 2 == 0 ? stones[k % stones.Length] : WHITE, 0, -s.w * 0.5f + s.w * (q + 0.5f) / 3f - 1.5f, 0f, -s.w * 0.5f + s.w * (q + 0.5f) / 3f + 1.5f, h + 1.5f, 0f, 0f, 1.2f); s.Box(PALE, -3f, h, 2f, 3f, h + 3.5f, 8f);
        }
        // ships at anchor
        Ship(bg, new Vector3(-220f, 0f, -E - 300f), 0, 150f); Ship(bg, new Vector3(260f, 0f, -E - 430f), 0, 190f); Ship(bg, new Vector3(E + 340f, 0f, -120f), 1, 170f); Ship(bg, new Vector3(E + 260f, 0f, 330f), 1, 110f);
        foreach (var p in new[] { new Vector3(-60f, 0f, -E - 90f), new Vector3(140f, 0f, -E - 110f), new Vector3(E + 100f, 0f, 60f), new Vector3(E + 120f, 0f, -330f) }) { w.Cyl(RED, p.x, SEA - 0.4f, p.z + far, p.x, SEA + 1.2f, p.z + far, 1.2f, 1.2f, 10, 0.3f); w.Cyl(RED, p.x, SEA + 1.2f, p.z + far, p.x, SEA + 4f, p.z + far, 0.9f, 0.25f, 8, 0.3f); }
        bg.c.Emit(t, "far", false);
    }
    static readonly List<Work> edges = new List<Work>();
    static Site Strip(Transform t, Rect r, int side) { var g = new GameObject("edge").transform; g.SetParent(t, false); edge = new Work { b = new Block(), t = g }; edges.Add(edge); return new Site(edge, r, side); }

    // x along the strip, z away from the city; the strips lie at road level, 0.15 m below the pavements
    static void Shore(Site s)
    {
        float w = s.w * 0.5f; s.Ground(walkM, -w, 0f, w, QUAY, -0.14f); s.Flat(new Color(0.46f, 0.25f, 0.20f), -w, 1.1f, w, 2.9f, -0.13f); s.Box(KERBSTONE, -w, -KERB, 3f, w, -0.09f, 3.15f); Parapet(s);
        for (float x = -w + 8f; x < w; x += 16.7f) { Tree(s.o, s.P(x, -KERB, 4.2f), 1f); s.Flat(SOIL, x - 0.7f, 3.5f, x + 0.7f, 4.9f, -0.132f); } for (float x = -w + 16f; x < w; x += 33.4f) { Lamp(s.o, s.P(x, -KERB, 3.4f), -s.inw, 7f); Bench(s.o, s.P(x + 4f, -KERB, 6.2f), 180f + s.side * -90f); }
    }
    // a low quay wall with a steel rail on it, 1.1 m high
    static void Parapet(Site s)
    {
        float w = s.w * 0.5f, z = s.d - 0.5f; s.Box(PALE, -w, -KERB, z, w, 0.25f, z + 0.4f); s.Box(STEEL, -w, 0.88f, z + 0.15f, w, 0.95f, z + 0.25f, 0.5f, true); s.Box(STEEL, -w, 0.56f, z + 0.18f, w, 0.6f, z + 0.22f, 0.5f, true, true); s.Pane(CONCRETE * 0.7f, 2, -w, -5f, w, -KERB, s.d); s.Flat(PALE, -w, z + 0.4f, w, s.d, -KERB + 0.01f);
        int n = Mathf.Max(1, Mathf.RoundToInt(s.w / 2.2f)); for (int i = 0; i <= n; i++) { float x = -w + s.w * i / n; s.Box(STEEL, x - 0.03f, 0.25f, z + 0.17f, x + 0.03f, 0.9f, z + 0.23f, 0.5f, false, true); } s.Solid(-w, -KERB, z, w, 0.95f, z + 0.4f);
    }
    static void Canal(Site s) { float w = s.w * 0.5f; s.Ground(grassM, -w, 0f, w, BANK, -0.145f); Channel(s); for (float x = -w + 9f; x < w; x += 20f) { Tree(s.o, s.P(x, -KERB, 2.4f), 1f); if (((int)(x + w)) % 3 == 0) Lamp(s.o, s.P(x + 9f, -KERB, 0.8f), -s.inw, 7f); } }
    // the fence, and behind it a concrete channel 19 m wide with water in it
    static void Channel(Site s)
    {
        float w = s.w * 0.5f, z = BANK; s.Box(CONCRETE, -w, -KERB, z - 0.4f, w, 0.03f, z); s.Solid(-w, -KERB, z - 0.4f, w, 0.03f, z); s.Fence(STEEL, -w, z - 0.2f, w, z - 0.2f, 1.7f, 2.4f, true); Color bed = CONCRETE * 0.85f; var a = s.Area(-w, z + 3f, w, z + 16f); s.c[waterM].Flat(a.xMin, a.yMin, a.xMax, a.yMax, -2.35f, 8f);
        s.Quad(bed, new Vector3(-w, -KERB, z), new Vector3(-w, -3.2f, z + 4.2f), new Vector3(w, -3.2f, z + 4.2f), new Vector3(w, -KERB, z)); s.Quad(bed, new Vector3(-w, -3.2f, z + 14.8f), new Vector3(-w, -0.3f, z + 19f), new Vector3(w, -0.3f, z + 19f), new Vector3(w, -3.2f, z + 14.8f));
    }
    static void Barrier(Site s) { float w = s.w * 0.5f; s.Ground(grassM, -w, 0f, w, VERGE, -0.145f); Wall4(s); for (float x = -w + 6f; x < w; x += 12f) { if (GameKit.Rf(0f, 1f) < 0.5f) Place(s.o.t, "Plants", s.P(x, -KERB, 2.6f), GameKit.Rf(0f, 360f), 0.8f, 0.02f); }; for (float x = -w + 16f; x < w; x += 33.4f) Lamp(s.o, s.P(x, -KERB, 0.8f), -s.inw, 7f); }
    // panels 4 m high between steel posts
    static void Wall4(Site s)
    {
        float w = s.w * 0.5f, z = s.d - 0.35f; int n = Mathf.Max(1, Mathf.RoundToInt(s.w / 4f)); s.Box(CONCRETE, -w, -KERB, z - 0.05f, w, 0.7f, z + 0.3f); for (int i = 0; i < n; i++) { float a = -w + s.w * i / n, b = -w + s.w * (i + 1) / n; int c = i % 6; s.Box(c < 3 ? new Color(0.50f, 0.60f, 0.50f) : c == 3 ? new Color(0.62f, 0.70f, 0.56f) : new Color(0.42f, 0.53f, 0.47f), a, 0.7f, z + 0.05f, b, 3.9f, z + 0.2f, 0.1f); s.Box(STEEL * 0.8f, a - 0.09f, 0f, z, a + 0.09f, 4f, z + 0.25f, 0.4f); }
        s.Solid(-w, -KERB, z - 0.05f, w, 3.9f, z + 0.3f, Hard.Concrete);
    }
    static void Ship(Work o, Vector3 at, int side, float len)
    {
        float h = len * 0.5f, b = len * 0.075f; var s = new Site(o, side % 2 == 0 ? new Rect(at.x - h, at.z - b, len, b * 2f) : new Rect(at.x - b, at.z - h, b * 2f, len), side); Color hull = side == 0 ? new Color(0.12f, 0.20f, 0.32f) : new Color(0.42f, 0.12f, 0.10f); float top = 7f, z1 = b * 2f, bow = h - len * 0.09f;
        s.Box(hull, -h, SEA - 1f, 0f, bow, top, z1, 0.2f); s.Quad(hull, new Vector3(bow, SEA - 1f, 0f), new Vector3(bow, top, 0f), new Vector3(h, top + 1.5f, b), new Vector3(h - 4f, SEA - 1f, b), 0.2f); s.Quad(hull, new Vector3(h - 4f, SEA - 1f, b), new Vector3(h, top + 1.5f, b), new Vector3(bow, top, z1), new Vector3(bow, SEA - 1f, z1), 0.2f); s.Quad(hull * 0.8f, new Vector3(bow, top, 0f), new Vector3(bow, top, z1), new Vector3(h, top + 1.5f, b), new Vector3(h, top + 1.5f, b));
        s.Box(RED * 0.7f, -h - 0.02f, SEA - 1f, -0.05f, bow, SEA + 0.7f, z1 + 0.05f); s.Box(WHITE, -h + 6f, top, 1.5f, -h + 18f, top + 20f, z1 - 1.5f); for (int f = 1; f < 6; f++) foreach (int e in new[] { 0, 1, 2 }) s.Pane(GLASS, e, e == 1 ? 2.5f : -h + 7f, top + f * 3.2f, e == 1 ? z1 - 2.5f : -h + 17f, top + f * 3.2f + 1.2f, e == 0 ? 1.45f : e == 1 ? -h + 18.05f : z1 - 1.45f, 0.9f);
        s.Cyl(hull, -h + 10f, top + 20f, b, -h + 10f, top + 25f, b, 2f, 1.7f, 12); for (float x = -h + 22f; x < bow - 14f; x += 13f) { int n = GameKit.Ri(2, 6); for (int k = 0; k < n; k++) s.Box(boxes[GameKit.Ri(0, boxes.Length)], x, top + k * 2.6f, 1f, x + 12.2f, top + (k + 1) * 2.6f - 0.05f, z1 - 1f, 0.15f); }
    }
}
