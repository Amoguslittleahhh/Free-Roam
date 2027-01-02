using System.Collections.Generic;
using UnityEngine;

// Shops, offices and the public buildings of the city. Each has its own outline, a sign one can read, and a door that is drawn exactly where Place.door says.
public static partial class City
{
    // ---------- ordinary buildings ----------
    // one, two or four buildings on a block. towers: how many of them are glass towers
    static void Lots(Site s, int split, float towers, int lo, int hi)
    {
        float w = s.w * 0.5f, d = s.d, g = 1.25f; var l = new List<Site>(); float xm = GameKit.Rf(-0.1f, 0.1f) * s.w, zm = d * GameKit.Rf(0.45f, 0.55f);
        if (split == 1) l.Add(s); else if (split == 2) { if (GameKit.Rf(0f, 1f) < 0.5f && s.Open(2)) { l.Add(s.Part(-w, 0f, w, zm - g)); l.Add(s.Part(-w, zm + g, w, d, 2)); } else { l.Add(s.Part(-w, 0f, xm - g, d)); l.Add(s.Part(xm + g, 0f, w, d)); } }
        else { l.Add(s.Part(-w, 0f, -g, zm - g)); l.Add(s.Part(g, 0f, w, zm - g)); l.Add(s.Part(-w, zm + g, -g, d, 2)); l.Add(s.Part(g, zm + g, w, d, 2)); }
        foreach (var q in l)
        {
            float r = GameKit.Rf(0f, 1f); int floors = GameKit.Ri(lo, hi + 1); if (r < towers) { Building(q, floors, GameKit.Facade.Glass, GameKit.Ri(0, 6)); continue; }
            r = GameKit.Rf(0f, 1f); floors = Mathf.Min(floors, 16); Building(q, r < 0.4f ? Mathf.Min(floors, 7) : floors, r < 0.4f ? GameKit.Facade.Brick : r < 0.65f ? GameKit.Facade.Shop : GameKit.Facade.Stone, GameKit.Ri(0, 6));
        }
    }

    // A building of shops below and offices or flats above. High towers stand on a broader foot. Returns its solid block.
    static Collider Building(Site s, int floors, GameKit.Facade f, int variant, bool rooms = false)
    {
        const float G = 4.2f, F = GameKit.FLOOR; float w = s.w * 0.5f, d = s.d, top = G + (floors - 1) * F; int look = Mix(Mathf.RoundToInt(s.rect.xMin), Mathf.RoundToInt(s.rect.yMin), variant); bool foot = f == GameKit.Facade.Glass && floors > 18 && s.w > 20f && d > 20f; float podium = foot ? G + 4 * F : top, inset = foot ? 3.5f : 0f; Hard hard = f == GameKit.Facade.Brick ? Hard.Brick : Hard.Concrete;
        var shop = CityArt.Shop(); if (shop != null) ShopWalls(s, shop, G); else s.Box(PALE, -w, 0f, 0f, w, G, d); s.Box(CONCRETE, -w - 0.9f, G - 0.3f, -1.5f, w + 0.9f, G, d + 0.9f, 0f, true);   // a canopy over the pavement (shelter from tropical rain)
        GameKit.Rf(0f, 1f); Dress(s, foot && look % 8 == 0 ? GameKit.Facade.Stone : f, foot ? look + 3 : look, -w, G, 0f, w, podium, d, foot, false); s.Roof(-w, 0f, w, d, podium, foot ? STEEL : CONCRETE, foot ? 0 : GameKit.Ri(1, 4)); var solid = s.Solid(-w, 0f, 0f, w, podium, d, hard); s.Mass(-w, 0f, w, d, podium, true); if (!foot) return solid;
        float x = w - inset, z0 = inset, z1 = d - inset; bool cut = Dress(s, f, look, -x, podium, z0, x, top, z1, true, !rooms); s.Solid(-x, podium, z0, x, top, z1, hard); s.Mass(-x, z0, x, z1, top, !cut); if (cut) s.Mass(-x + 3.6f, z0 + 3.6f, x - 3.6f, z1 - 3.6f, top, true); Owner(s, look, -x, z0, x, z1, top + 1.2f);
        foreach (int e in new[] { 0, 2 }) { float at = e == 0 ? 0f : d; s.Proud(CONCRETE, e, -w + 0.6f, podium, w - 0.6f, podium + 0.5f, at, -1.5f, -0.4f); s.Proud(leaves, e, -w + 0.7f, podium + 0.4f, w - 0.7f, podium + 1.5f, at, -1.4f, -0.5f); for (int k = 0; k < 4; k++) Place(s.o.t, k % 2 == 0 ? "Frangipani" : "Palm", s.P(Mathf.Lerp(-w + 2.5f, w - 2.5f, k / 3f), podium, e == 0 ? 1.9f : d - 1.9f), k * 77f, k % 2 == 0 ? 1f : 0.7f); }   // a garden on the podium
        Color fin = variant % 2 == 0 ? STEEL : new Color(0.30f, 0.32f, 0.34f);
        for (int k = 0; k < 4; k++) { float a = k < 2 ? -x : x, b = k % 2 == 0 ? z0 : z1; s.Box(fin, a - 0.25f, podium, b - 0.25f, a + 0.25f, top + 2.5f, b + 0.25f, 0.4f); }   // the corners run up into a crown
        s.Roof(-x, z0, x, z1, top, fin, 2, 2.4f); if (variant % 3 == 0) { s.Box(fin, -x * 0.55f, top, z0 + 5f, x * 0.55f, top + 7f, z1 - 5f, 0.3f); s.Cyl(STEEL, 0f, top + 7f, d * 0.5f, 0f, top + 24f, d * 0.5f, 0.25f, 0.06f, 6, 0.5f); } else if (variant % 3 == 1) { s.Quad(fin, new Vector3(-x, top + 2.4f, z0), new Vector3(-x, top + 9f, z1), new Vector3(x, top + 9f, z1), new Vector3(x, top + 2.4f, z0), 0.6f); s.Pane(fin, 2, -x, top, x, top + 9f, z1, 0.5f); s.Quad(fin, new Vector3(x, top + 2.4f, z0), new Vector3(x, top + 9f, z1), new Vector3(x, top + 2.4f, z1), new Vector3(x, top + 2.4f, z1), 0.5f); s.Quad(fin, new Vector3(-x, top + 2.4f, z1), new Vector3(-x, top + 9f, z1), new Vector3(-x, top + 2.4f, z0), new Vector3(-x, top + 2.4f, z0), 0.5f); }
        return solid;
    }
    // ground-floor walls as whole shop units about 4 m wide; uv.x counts 4 per unit to the viewer's right, uv.y is metres above the pavement (see Shop.shader)
    static void ShopWalls(Site s, Material shop, float h)
    {
        int lot = shopLot++ % 40; NightGlow.Shops.Add(s.rect); var mb = s.c[shop]; Vector3 up = Vector3.up * h; var r = s.rect;
        for (int k = 0; k < 4; k++)
        {
            Vector3 l = k == 0 ? new Vector3(r.xMax, KERB, r.yMax) : k == 1 ? new Vector3(r.xMin, KERB, r.yMin) : k == 2 ? new Vector3(r.xMax, KERB, r.yMin) : new Vector3(r.xMin, KERB, r.yMax), q = k == 0 ? new Vector3(r.xMin, KERB, r.yMax) : k == 1 ? new Vector3(r.xMax, KERB, r.yMin) : k == 2 ? new Vector3(r.xMax, KERB, r.yMax) : new Vector3(r.xMin, KERB, r.yMin), n = k == 0 ? Vector3.forward : k == 1 ? Vector3.back : k == 2 ? Vector3.right : Vector3.left;
            float w = Vector3.Distance(l, q), u0 = (lot * 40 + k * 10) * 4f, u1 = u0 + Mathf.Clamp(Mathf.RoundToInt(w / 4f), 1, 10) * 4f; mb.Quad(l, l + up, q + up, q, n, new Vector2(u0, 0f), new Vector2(u0, h), new Vector2(u1, h), new Vector2(u1, 0f));   // seen from outside: l on the left, q on the right
        }
    }

    // ---------- shops with a name ----------
    static int shopNo;
    static readonly Dictionary<PlaceKind, (Color c, int row)> brand = new Dictionary<PlaceKind, (Color, int)> { { PlaceKind.Convenience, (JADE, CityArt.GREEN) }, { PlaceKind.Clothes, (new Color(0.36f, 0.13f, 0.36f), CityArt.PURPLE) }, { PlaceKind.Outfitter, (new Color(0.84f, 0.36f, 0.10f), CityArt.ORANGE) }, { PlaceKind.Gym, (DARK, CityArt.YELLOW) }, { PlaceKind.Bank, (BLUE, CityArt.BLUE) }, { PlaceKind.Library, (BLUE, CityArt.WHITE) }, { PlaceKind.Cycles, (new Color(0.05f, 0.42f, 0.40f), CityArt.YELLOW) } };
    // a shop in the ground floor of a building: x0..x1 along the street
    static Place NamedShop(Site s, PlaceKind kind, string name, float x0, float x1, Collider solid)
    {
        name = Unique(name, s); var (k, row) = brand.TryGetValue(kind, out var b) ? b : (BLUE, CityArt.BLUE); float door = Front(s, name, k, row, x0, x1);
        var place = s.Add(kind, name, door, -1f, x0, 0.1f, x1, Mathf.Min(s.d, 11f), 1, solid, 4.2f); if (kind == PlaceKind.Cycles) place.open = true; return place;   // (CYCLES: a bicycle shop serves at its door, among the machines on the pavement)
    }
    // the shop front itself: frame, windows one can look into, the name twice. Returns where its door is.
    static float Front(Site s, string name, Color k, int row, float x0, float x1)
    {
        float mid = (x0 + x1) * 0.5f; string big = name.ToUpperInvariant();
        s.Box(k, x0 - 0.15f, 3f, -0.16f, x1 + 0.15f, 3.9f, 0.05f); foreach (float x in new[] { x0, x1 }) s.Box(k, x - 0.15f, 0f, -0.14f, x + 0.15f, 3f, 0.05f, 0.2f); float door = s.Shopfront(0, x0, x1, -0.07f, shopNo, 3f); shopNo += 7;
        s.Write(big, row, 0, mid, 3.45f, -0.18f, 0.40f, x1 - x0 - 0.4f); s.Box(k, x0, 4.2f, -1.5f, x1, 5.35f, -1.35f); s.Write(big, row, 0, mid, 4.78f, -1.53f, 0.66f, x1 - x0 - 0.3f, true, x1 - x0 - 0.3f);   // over the shop window, and above the canopy for those across the street
        return door;
    }
    // a building along the street with these shops in it
    static Collider Shops(Site s, int floors, params (PlaceKind kind, string name)[] list)
    {
        int look = shopNo; var solid = Building(s, floors, floors > 9 ? GameKit.Facade.Stone : look % 2 == 0 ? GameKit.Facade.Shop : GameKit.Facade.Brick, look % 6); float w = s.w, each = Mathf.Min(11f, w / list.Length - 1f), at = -w * 0.5f;
        for (int i = 0; i < list.Length; i++) { float mid = at + w * (i + 0.5f) / list.Length; NamedShop(s, list[i].kind, list[i].name, mid - each * 0.5f, mid + each * 0.5f, solid); }
        if (list.Length == 1 && s.b.area.look == Look.Estate) { Front(s, "Family clinic", JADE, CityArt.WHITE, -15f, -7f); Front(s, "Hair & nails", new Color(0.62f, 0.30f, 0.42f), CityArt.PURPLE, 7f, 15f); }   // what else belongs in the middle of an estate
        return solid;
    }
    // an office tower: its lobby in the middle of the street front
    static Place Offices(Site s, string name, int floors)
    {
        var solid = Building(s, floors, floors > 12 ? GameKit.Facade.Glass : GameKit.Facade.Stone, floors % 6, true); name = Unique(name, s); Color stone = new Color(0.26f, 0.25f, 0.245f); s.Box(stone, -6f, 0f, -0.35f, 6f, 4.2f, 0.05f, 0.45f); foreach (float x in new[] { -4f, 4f }) s.Pane(GLASS, 0, x - 1.6f, 0.25f, x + 1.6f, 3.4f, -0.37f, 0.93f);
        s.Door(0, 0f, -0.35f, 2.8f, 2.7f); s.Glow(-3f, -1.1f, 3f, -0.9f, 3.88f); s.Box(stone, -7f, 4.2f, -1.5f, 7f, 5.7f, -1.3f, 0.3f); s.Write(name.ToUpperInvariant(), CityArt.BLACK, 0, 0f, 4.95f, -1.53f, 0.72f, 13f, true, 13.4f); s.Solid(-6f, 0f, -0.35f, 6f, 4.2f, 0f, Hard.Concrete);
        return s.Add(PlaceKind.Office, name, 0f, -1.4f, -s.w * 0.5f, 0f, s.w * 0.5f, s.d, floors, solid, GameKit.FLOOR, 4.2f);
    }

    static Place Bank(Site s, string name)
    {   // a stone front with columns under a heavy cornice
        float w = s.w * 0.5f, d = s.d; Color stone = new Color(0.78f, 0.74f, 0.64f); name = Unique(name, s); s.Box(stone, -w, 0f, 2.4f, w, 11f, d); s.Box(stone, -w, 0f, 0f, w, 0.3f, 2.4f); s.Box(stone * 1.06f, -w - 0.2f, 9.2f, -0.2f, w + 0.2f, 11.6f, 2.4f, 0f, true);
        for (int k = 0; k < 6; k++) { float x = -w + 1.4f + k * (2f * w - 2.8f) / 5f; s.Cyl(stone * 1.08f, x, 0.3f, 1.1f, x, 9.2f, 1.1f, 0.62f, 0.52f, 14, 0f, false); s.Box(stone, x - 0.8f, 0.3f, 0.3f, x + 0.8f, 0.6f, 1.9f); s.Solid(x - 0.55f, 0f, 0.55f, x + 0.55f, 9.2f, 1.65f, Hard.Concrete); }
        s.Solid(-w, 0f, 0f, w, 0.3f, 2.4f); s.Windows(0, -w + 2.4f, w - 2.4f, 2.38f, 5.4f, 1, 3.2f, 5, 2f, 2.6f); foreach (float x in new[] { -10.4f, -5f, 5f, 10.4f }) s.Pane(GLASS, 0, x - 1.1f, 1.2f, x + 1.1f, 4.2f, 2.37f, 0.9f); s.Door(0, 0f, 2.4f, 2.6f, 3f, GOLD); s.Windows(1, 3.6f, d - 1f, w + 0.02f, 1.4f, 2, 4f, 3, 1.8f, 2.2f); s.Windows(3, 3.6f, d - 1f, -w - 0.02f, 1.4f, 2, 4f, 3, 1.8f, 2.2f);
        s.Write(name.ToUpperInvariant(), CityArt.BLUE, 0, 0f, 10.4f, -0.22f, 0.95f, 2f * w - 3f); s.Roof(-w, 2.4f, w, d, 11f, stone, 2); var solid = s.Solid(-w, 0f, 2.4f, w, 11f, d, Hard.Concrete); s.Solid(-w, 9.2f, -0.2f, w, 11.6f, 2.4f, Hard.Concrete); s.Mass(-w, 0f, w, d, 11f, true);
        s.Block(DARK, 13.2f, 0.3f, 1.9f, 14.1f, 2f, 2.4f, Hard.Scenery, 0.5f); s.Pane(new Color(0.30f, 0.55f, 0.75f), 0, 13.35f, 1.3f, 13.95f, 1.75f, 1.88f, 0.8f, true);   // a cash machine
        return s.Add(PlaceKind.Bank, name, 0f, 1.2f, -w, 2.4f, w, d, 2, solid, 4.4f);
    }

    // ---------- malls ----------
    static Place Mall(Site s, string name, int floors, int variant)
    {
        const float F = 4.6f, H = 16.5f, z0 = 1.2f; float d = s.d, top = floors * F; name = Unique(name, s); string big = name.ToUpperInvariant(); var pal = new[] { (new Color(0.86f, 0.84f, 0.80f), new Color(0.62f, 0.16f, 0.20f), CityArt.RED), (new Color(0.80f, 0.83f, 0.85f), new Color(0.12f, 0.34f, 0.52f), CityArt.BLUE), (new Color(0.88f, 0.86f, 0.76f), new Color(0.13f, 0.44f, 0.32f), CityArt.GREEN), (new Color(0.84f, 0.80f, 0.78f), new Color(0.40f, 0.18f, 0.42f), CityArt.PURPLE) }[variant % 4]; Color wall = pal.Item1, hot = pal.Item2;
        s.Box(wall, -H, F, z0, H, top, d); var shop = CityArt.Shop(); s.Ring(wall * 0.8f, -H, 0f, z0, H, F, d); foreach (int face in new[] { 1, 3 }) s.Shopfront(face, z0 + 0.6f, d - 0.6f, face == 1 ? H + 0.02f : -H - 0.02f, shopNo += 9, 3.3f); s.Shopfront(2, -H + 0.6f, 4f, d + 0.02f, shopNo += 9, 3.3f); s.Shopfront(0, -H + 0.6f, -8.6f, z0 - 0.02f, shopNo += 9, 3.3f); s.Shopfront(0, 8.6f, H - 0.6f, z0 - 0.02f, shopNo += 9, 3.3f);
        s.Leaf(STEEL, 2, 12f, d, 5f, 4f, 0.4f); s.Turn(2).Drive(-14.6f, -9.4f);   // deliveries at the back
        // the glass atrium, its ribs, and the bands of windows beside it
        Glazed(s, -8f, F + 0.4f, z0 - 0.5f, 8f, top + 1.6f, z0 + 0.1f, F * 0.5f, Glass.Clear, 11); Glazed(s, -8f, top, z0, 8f, top + 1.6f, z0 + 4f, 1.6f, Glass.Clear, 14);   // (above the roof it reaches further back; below, the halls inside begin)
        foreach (float x in new[] { -8f, -4f, 0f, 4f, 8f }) s.Box(WHITE, x - 0.18f, F, z0 - 0.85f, x + 0.18f, top + 2f, z0 - 0.45f, 0.2f); s.Box(WHITE, -8.4f, top + 1.6f, z0 - 0.9f, 8.4f, top + 2.2f, z0 + 4.2f, 0f, true);
        for (int f = 1; f < floors; f++) { float y = f * F + 1.1f; foreach (float e in new[] { -1f, 1f }) s.Pane(GLASS, 0, e < 0 ? -H + 0.8f : 9f, y, e < 0 ? -9f : H - 0.8f, y + 1.5f, z0 - 0.02f, 0.9f); foreach (int face in new[] { 1, 3 }) if (f % 2 == 1) s.Front(face, 9f, y, d - 2f, y + 1.5f, face == 1 ? H + 0.02f : -H - 0.02f, 7, 1, Op.At(Glaze.Office, 0.05f, (d - 11f) / 7f - 0.1f, 0.05f, 1.4f, 1), wall, new Color(0.3f, 0.3f, 0.31f));
            // what there is inside, on light boxes along both sides
            else if (f < floors - 1) { string[] say = { "FOOD HALL", "CINEMA", "SUPERMARKET", "SALE", "GAMES", "BOOKS" }; int[] row = { CityArt.ORANGE, CityArt.BLUE, CityArt.GREEN, CityArt.RED, CityArt.PURPLE, CityArt.YELLOW }; for (int k = 0; k < 3; k++) { int w1 = (variant + f + k * 2 + face) % 6; float u = 9f + (d - 11f) * (k + 0.5f) / 3f, o1 = face == 1 ? 1f : -1f; s.Proud(DARK, face, u - 2.7f, y - 0.5f, u + 2.7f, y + 1.7f, face == 1 ? H : -H, 0f, 0.14f, 0.3f); s.Write(say[w1], row[w1], face, u, y + 0.6f, (face == 1 ? H : -H) + o1 * 0.15f, 0.62f, 4.9f, true, 5f); } } }
        foreach (int face in new[] { 1, 3 }) { float at = face == 1 ? H : -H, o1 = face == 1 ? 0.3f : -0.3f; s.Box(hot, Mathf.Min(at, at + o1), F + 0.5f, 3f, Mathf.Max(at, at + o1), top + 1.4f, 7.6f); s.Write(big, pal.Item3, face, d * 0.6f, top - 1.6f, at + o1 * 0.1f, 1.5f, d * 0.6f); }
        s.Box(hot, -H - 0.05f, top + 0.05f, z0 - 0.08f, H + 0.05f, top + 1.35f, z0 + 0.4f); s.Write(big, pal.Item3, 0, 0f, top - 2.2f, z0 - 0.95f, 1.75f, 15.4f, true, 15.6f);
        // the canopy and the doors
        s.Box(WHITE, -10.5f, 4.2f, -2.4f, 10.5f, 4.7f, z0, 0.2f, true); s.Box(hot, -10.6f, 4.15f, -2.5f, 10.6f, 4.75f, -2.35f); foreach (float x in new[] { -9f, 9f }) { s.Cyl(WHITE, x, 0f, -1.4f, x, 4.2f, -1.4f, 0.22f, 0.22f, 12, 0.2f, false); s.Post(x, -1.4f, 0.23f, 4.2f); } for (int k = 0; k < 4; k++) s.Glow(-7.5f + k * 4.4f, -1f, -5.7f + k * 4.4f, -0.7f, 4.17f);
        s.Front(0, -8f, 0f, 8f, 4.15f, z0 - 0.03f, 1, 1, Op.At(Glaze.Lobby, 0.1f, 15.8f, 0.05f, 4f, 10), WHITE, new Color(0.62f, 0.63f, 0.64f));   // one looks into the bright hall
        foreach (float x in new[] { -5.4f, 0f, 5.4f }) { foreach (float u in new[] { -1.65f, -0.03f, 1.57f }) s.Box(STEEL, x + u, 0f, z0 - 0.16f, x + u + 0.08f, 2.9f, z0 - 0.03f, 0.5f, false, true); s.Box(STEEL, x - 1.65f, 2.8f, z0 - 0.16f, x + 1.65f, 2.92f, z0 - 0.03f, 0.5f, true, true); foreach (float u in new[] { -0.16f, 0.14f }) s.Box(STEEL, x + u, 0.8f, z0 - 0.2f, x + u + 0.03f, 1.5f, z0 - 0.16f, 0.6f, true, true); } s.Write("WELCOME", pal.Item3, 0, 0f, 3.5f, z0 - 0.08f, 0.4f, 4f);
        s.Roof(-H, z0, H, d, top, wall, 0); s.Box(GLASS, -6f, top, 9f, 6f, top + 2.4f, 25f, 0.9f); foreach (float x in new[] { -13f, -9.6f, 9.6f }) { s.Box(STEEL, x - 1.3f, top, 24f, x + 1.3f, top + 2.6f, 27f, 0.4f); s.Cyl(DARK, x, top + 2.6f, 25.5f, x, top + 2.9f, 25.5f, 1f, 1f, 12); }
        var solid = s.Solid(-H, 0f, z0, H, top, d, Hard.Concrete); s.Mass(-H, z0, H, d, top, true); return s.Add(PlaceKind.Mall, name, 0f, z0 - 1.2f, -H, z0, H, d, floors, solid, F);
    }

    // ---------- health, police, fire ----------
    static Place Hospital(Site s, string name, int floors)
    {
        const float F = 3.6f, z0 = 11f; float d = s.d, top = floors * F; name = Unique(name, s); Color blue = new Color(0.36f, 0.56f, 0.66f);
        s.Flat(new Color(0.42f, 0.42f, 0.41f), -16.5f, 0f, 16.5f, z0, 0.014f); s.Drive(-14.4f, -8.4f); s.Drive(8.4f, 14.4f);
        s.Box(WHITE, -15.5f, 0f, z0, 15.5f, top, d - 0.5f); s.Box(WHITE, -5f, top, z0 + 5f, 5f, top + 3.6f, z0 + 13f); s.Box(blue, -5.4f, 0f, z0 - 0.7f, 5.4f, top + 1.4f, z0 + 0.1f); Glazed(s, -4f, F, z0 - 0.9f, 4f, top - 1f, z0 - 0.6f, F * 0.5f);
        for (int f = 0; f < floors; f++) { float y = f * F; s.Box(blue, -15.6f, y + F - 0.5f, z0 - 0.1f, -5.4f, y + F - 0.2f, d - 0.4f, 0f, true); s.Box(blue, 5.4f, y + F - 0.5f, z0 - 0.1f, 15.6f, y + F - 0.2f, d - 0.4f, 0f, true); }
        s.Windows(0, -15.2f, -5.6f, z0 - 0.02f, 1f, floors, F, 4, 1.9f, 1.6f); s.Windows(0, 5.6f, 15.2f, z0 - 0.02f, F + 1f, floors - 1, F, 4, 1.9f, 1.6f); s.Windows(2, -15f, 15f, d - 0.48f, 1f, floors, F, 11, 1.8f, 1.6f); foreach (int face in new[] { 1, 3 }) s.Windows(face, z0 + 0.6f, d - 1f, face == 1 ? 15.52f : -15.52f, 1f, floors, F, 7, 1.8f, 1.6f);
        // the cross, the name, and the emergency entrance under its canopy
        s.Lit(CityArt.RED, 0, -1.9f, top - 2.9f, 1.9f, top - 1.7f, z0 - 0.93f); s.Lit(CityArt.RED, 0, -0.6f, top - 4.2f, 0.6f, top - 2.9f, z0 - 0.93f); s.Lit(CityArt.RED, 0, -0.6f, top - 1.7f, 0.6f, top - 0.4f, z0 - 0.93f); s.Write(name.ToUpperInvariant(), CityArt.WHITE, 0, 0f, top + 0.75f, z0 - 0.72f, 0.8f, 10.4f, true, 10.6f);
        s.Box(WHITE, -7.5f, 4.1f, 3.4f, 7.5f, 4.7f, z0 - 0.7f, 0f, true); foreach (float x in new[] { -6.8f, 6.8f }) s.Block(WHITE, x - 0.3f, 0f, 3.8f, x + 0.3f, 4.1f, 4.4f, Hard.Concrete); s.Write("HOSPITAL", CityArt.WHITE, 0, 0f, 4.42f, 3.36f, 0.42f, 12f); for (int k = 0; k < 3; k++) s.Glow(-5f + k * 4f, 6f, -3f + k * 4f, 6.4f, 4.06f); s.Door(0, 0f, z0 - 0.7f, 3.2f, 2.8f);
        s.Box(RED, 6.6f, 2.9f, z0 - 2.6f, 14.6f, 3.4f, z0, 0f, true); s.Write("EMERGENCY", CityArt.RED, 0, 10.6f, 3.15f, z0 - 2.63f, 0.42f, 7.6f, true, 7.8f); s.Door(0, 10.6f, z0, 2.8f, 2.4f, RED); foreach (float x in new[] { 6.9f, 14.3f }) { s.Cyl(WHITE, x, 0f, z0 - 2.4f, x, 2.9f, z0 - 2.4f, 0.1f, 0.1f, 8, 0.2f, false); s.Post(x, z0 - 2.4f, 0.11f, 2.9f); }
        s.Line(8f, 4f, 8f, 8f, YELLOW); s.Line(13.4f, 4f, 13.4f, 8f, YELLOW); s.Line(8f, 8f, 13.4f, 8f, YELLOW); s.Ground(grassM, -6.4f, 0.2f, 6.4f, 2.4f); s.Shrubs(-4f, 1.4f, 0.7f); s.Shrubs(4f, 1.4f, 0.7f); s.Hedge(-7.6f, 0f, -6.8f, 2.4f, 0.8f); s.Hedge(6.8f, 0f, 7.6f, 2.4f, 0.8f);
        s.Roof(-15.5f, z0, 15.5f, d - 0.5f, top, WHITE, 0); s.Cyl(CONCRETE, 9.5f, top, d - 8f, 9.5f, top + 1.2f, d - 8f, 5f, 5.2f, 20); s.Flat(PAINT, 8.3f, d - 10f, 8.8f, d - 6f, top + 1.22f); s.Flat(PAINT, 10.2f, d - 10f, 10.7f, d - 6f, top + 1.22f); s.Flat(PAINT, 8.8f, d - 8.25f, 10.2f, d - 7.75f, top + 1.22f);   // the helicopter pad
        var solid = s.Solid(-15.5f, 0f, z0, 15.5f, top, d - 0.5f, Hard.Concrete); s.Solid(-5.4f, 0f, z0 - 0.7f, 5.4f, top, z0, Hard.Concrete); s.Mass(-15.5f, z0, 15.5f, d - 0.5f, top, true); return s.Add(PlaceKind.Hospital, name, 0f, z0 - 1.9f, -15.5f, z0, 15.5f, d - 0.5f, floors, solid, F);
    }

    static Place PoliceHeadquarters(Site s)
    {
        const float F = 3.6f, z0 = 9f; const int floors = 7; float d = s.d, top = floors * F; Color wall = new Color(0.78f, 0.80f, 0.83f); string name = Unique("Central Police Headquarters", s);
        s.Box(wall, -15f, 0f, z0, 15f, top, d - 0.5f); s.Box(BLUE, -15.15f, 3.7f, z0 - 0.15f, 15.15f, 4.9f, d - 0.35f, 0f, true); Glazed(s, -5f, 5f, z0 - 0.5f, 5f, top + 1f, z0 + 0.2f, F * 0.5f); s.Box(BLUE, -5.5f, 5f, z0 - 0.7f, -5f, top + 1.6f, z0 + 0.1f); s.Box(BLUE, 5f, 5f, z0 - 0.7f, 5.5f, top + 1.6f, z0 + 0.1f);
        s.Windows(0, -14.6f, -5.8f, z0 - 0.02f, 5.4f, floors - 1, F, 3, 2.2f, 1.6f); s.Windows(0, 5.8f, 14.6f, z0 - 0.02f, 5.4f, floors - 1, F, 3, 2.2f, 1.6f); s.Windows(2, -14.6f, 14.6f, d - 0.48f, 1.2f, floors, F, 10, 1.8f, 1.5f); foreach (int face in new[] { 1, 3 }) s.Windows(face, z0 + 0.8f, d - 1.2f, face == 1 ? 15.02f : -15.02f, 5.4f, floors - 1, F, 7, 1.8f, 1.5f); foreach (float x in new[] { -11.5f, -7.5f, 7.5f, 11.5f }) s.Pane(GLASS, 0, x - 1.5f, 1f, x + 1.5f, 2.9f, z0 - 0.02f, 0.9f);
        s.Write("POLICE", CityArt.BLUE, 0, 0f, 4.3f, z0 - 0.53f, 0.8f, 9.6f, true, 10f); s.Write("POLICE HEADQUARTERS", CityArt.BLUE, 0, 0f, top + 0.5f, z0 - 0.74f, 0.75f, 10.4f, true, 11f); s.Door(0, 0f, z0, 3.2f, 2.8f, BLUE); s.Box(wall, -4f, 3.1f, z0 - 3f, 4f, 3.45f, z0, 0f, true); foreach (float x in new[] { -3.6f, 3.6f }) { s.Cyl(wall, x, 0f, z0 - 2.7f, x, 3.1f, z0 - 2.7f, 0.16f, 0.16f, 10, 0f, false); s.Post(x, z0 - 2.7f, 0.17f, 3.1f); } s.Glow(-1.6f, z0 - 1.8f, 1.6f, z0 - 1.5f, 3.08f);
        s.Ground(asphaltM, 5f, 0f, 16f, z0 - 0.6f); s.Drive(8f, 14f); for (int k = 0; k < 4; k++) s.Line(6f + k * 2.6f, 3f, 6f + k * 2.6f, z0 - 0.8f); foreach (float x in new[] { -14f, -12f, -10f }) { s.Cyl(WHITE, x, 0f, 2.4f, x, 9f, 2.4f, 0.06f, 0.04f, 6, 0.4f, true, true); s.Post(x, 2.4f, 0.07f, 9f); s.Box(x == -12f ? BLUE : RED, x + 0.05f, 7.4f, 2.38f, x + 1.8f, 8.7f, 2.42f, 0f, true, true); } s.Ground(grassM, -16f, 0.4f, -5.4f, 5.6f); s.Hedge(-16f, 0f, -5.4f, 0.5f, 0.8f); s.Shrubs(-7f, 3f, 0.8f);
        s.Roof(-15f, z0, 15f, d - 0.5f, top, wall, 2); foreach (float x in new[] { -9f, -7.6f }) s.Cyl(STEEL, x, top, 20f, x, top + 9f, 20f, 0.12f, 0.05f, 6, 0.4f);
        var solid = s.Solid(-15f, 0f, z0, 15f, top, d - 0.5f, Hard.Concrete); s.Mass(-15f, z0, 15f, d - 0.5f, top, true); return s.Add(PlaceKind.Police, name, 0f, z0 - 1.3f, -15f, z0, 15f, d - 0.5f, floors, solid, F);
    }
    // a neighbourhood police post: a small blue-roofed house before a block of flats
    static Place PolicePost(Work o, string name)
    {
        int face = (o.b.i + o.b.j) & 3; var s = Ground(o, face); const float H = 16.5f; Slab(s.Part(-H, 20.6f, H, 32.6f, 2), GameKit.Ri(12, 22)); name = Unique(name, s); Color wall = new Color(0.86f, 0.88f, 0.90f); const float z0 = 3.4f, z1 = 12f, h = 4f;
        s.Ground(grassM, -H, 0f, H, 20.4f); s.Flat(PALE, -1.4f, 0f, 1.4f, z0, 0.022f); s.Box(wall, -6.5f, 0f, z0, 6.5f, h, z1); s.Box(BLUE, -7.3f, h, z0 - 1.6f, 7.3f, h + 0.7f, z1 + 0.6f, 0f, true); s.Ring(BLUE, -6.55f, 0f, z0 - 0.05f, 6.55f, 0.7f, z1 + 0.05f); s.Door(0, 0f, z0 - 0.05f, 2.2f, 2.5f, BLUE); foreach (float x in new[] { -4.2f, 4.2f }) s.Pane(GLASS, 0, x - 1.5f, 1f, x + 1.5f, 2.6f, z0 - 0.07f, 0.9f);
        s.Write("NEIGHBOURHOOD POLICE POST", CityArt.BLUE, 0, 0f, h + 0.35f, z0 - 1.63f, 0.44f, 13.6f, true, 14.2f); s.Write("POLICE", CityArt.BLUE, 0, 0f, 3.2f, z0 - 0.08f, 0.4f, 4f); s.Glow(-1f, z0 - 1f, 1f, z0 - 0.8f, h - 0.04f); foreach (int e in new[] { 1, 3 }) s.Windows(e, z0 + 1f, z1 - 1f, e == 1 ? 6.52f : -6.52f, 1f, 1, 3f, 3, 1.6f, 1.4f);
        s.Drive(8.6f, 14.6f); s.Ground(asphaltM, 8f, 0f, 15.2f, 10f, 0.025f); s.Line(11.6f, 4f, 11.6f, 9.4f); s.Tree(-12f, 6f); s.Tree(-10f, 15f); s.Tree(6f, 16f); s.Seat(-10f, 2.4f, 180f); s.Shrubs(-3.6f, 1.8f, 0.6f); s.Shrubs(3.6f, 1.8f, 0.6f); var solid = s.Solid(-6.5f, 0f, z0, 6.5f, h + 0.7f, z1, Hard.Concrete); s.Mass(-6.5f, z0, 6.5f, z1, h + 0.7f, true);
        return s.Add(PlaceKind.Police, name, 0f, z0 - 1.1f, -6.5f, z0, 6.5f, z1, 1, solid, h);
    }

    static Place FireStation(Site s, string name)
    {
        const float z0 = 9f, h = 9f; float d = s.d; name = Unique(name, s); Color wall = new Color(0.86f, 0.83f, 0.76f); s.Ground(asphaltM, -14f, 0f, 9.4f, z0); s.Drive(-13f, 8.6f); s.Box(wall, -16f, 0f, z0, 16f, h, 25f); s.Box(RED, -16.1f, 5.1f, z0 - 0.12f, 16.1f, 6.1f, z0 + 0.1f, 0f, true);
        for (int k = 0; k < 4; k++) { float x = -11.2f + k * 5.6f; s.Box(wall * 0.9f, x - 2.7f, 0f, z0 - 0.3f, x - 2.25f, 5.1f, z0); s.Pane(RED, 0, x - 2.2f, 0f, x + 2.2f, 4.7f, z0 - 0.03f, 0.35f); for (int f = 1; f < 6; f++) s.Pane(RED * 0.6f, 0, x - 2.2f, f * 0.78f, x + 2.2f, f * 0.78f + 0.04f, z0 - 0.04f, 0.3f); s.Pane(GLASS, 0, x - 1.9f, 2.45f, x + 1.9f, 3f, z0 - 0.045f, 0.9f); s.Write((k + 1).ToString(), CityArt.WHITE, 0, x, 4.2f, z0 - 0.05f, 0.4f, 1f, false); s.Line(x - 2.4f, 0.4f, x - 2.4f, z0 - 0.4f, YELLOW); }
        s.Windows(0, -15.6f, 8f, z0 - 0.02f, 6.6f, 1, 3f, 8, 1.9f, 1.4f); s.Write(name.ToUpperInvariant(), CityArt.RED, 0, -4f, 5.6f, z0 - 0.15f, 0.62f, 22f, true, 23f); s.Door(0, 12.4f, z0, 2.2f, 2.5f, RED); s.Box(RED, 10.6f, 2.9f, z0 - 1.6f, 14.2f, 3.15f, z0, 0f, true); s.Glow(11.8f, z0 - 0.9f, 13f, z0 - 0.7f, 2.87f);
        s.Box(wall, 9.6f, h, 12f, 15.4f, 22f, 18f); foreach (int e in new[] { 0, 1, 2, 3 }) for (int f = 0; f < 4; f++) { float u = e % 2 == 0 ? 12.5f : 15f, at = e == 0 ? 11.98f : e == 1 ? 15.42f : e == 2 ? 18.02f : 9.58f; s.Pane(DARK, e, u - 1.1f, 10f + f * 3f, u + 1.1f, 11.7f + f * 3f, at, 0.2f); } s.Box(RED, 9.4f, 22f, 11.8f, 15.6f, 22.6f, 18.2f, 0f, true);   // the drill tower
        s.Roof(-16f, z0, 16f, 25f, h, wall, 1); s.Ground(asphaltM, -16f, 25f, 16f, d); s.Tree(-14f, 29f); s.Tree(13f, 29f); s.Ground(grassM, 9.8f, 0.4f, 16f, 5.6f); s.Shrubs(14.4f, 3f, 0.7f); s.Flat(PALE, 11.4f, 0f, 13.4f, z0, 0.022f);
        var solid = s.Solid(-16f, 0f, z0, 16f, h, 25f, Hard.Concrete); s.Solid(9.6f, h, 12f, 15.4f, 22.6f, 18f, Hard.Concrete); s.Mass(-16f, z0, 16f, 25f, h, true); return s.Add(PlaceKind.FireStation, name, 12.4f, z0 - 1.1f, -16f, z0, 16f, 25f, 2, solid, 4.5f);
    }

    // ---------- learning ----------
    // classrooms along open corridors in front, a field with a running track behind
    static Place School(Site s, string name, Color wall, Color band)
    {
        const float z0 = 4f, z1 = 13f, F = 3.4f; const int floors = 4; float d = s.d, top = floors * F; name = Unique(name, s); s.Box(wall, -16f, 0f, z0 + 1.8f, 16f, top, z1); for (int f = 0; f <= floors; f++) { float y = f * F; if (f > 0) s.Box(PALE, -16f, y - 0.2f, z0, 16f, y, z0 + 1.8f, 0f, true); if (f > 0 && f < floors) s.Box(band, -16f, y, z0, 16f, y + 1.05f, z0 + 0.12f); }
        for (int k = 0; k <= 8; k++) { float x = -15.8f + k * 3.95f; s.Block(wall, x - 0.2f, 0f, z0, x + 0.2f, top, z0 + 0.4f, Hard.Concrete); } for (int f = 0; f < floors; f++) for (int k = 0; k < 8; k++) { float x = -15.8f + k * 3.95f; if (f == 0 && (k == 3 || k == 4)) continue; s.Pane(band * 0.8f, 0, x + 0.5f, f * F, x + 1.45f, f * F + 2.1f, z0 + 1.78f, 0.25f); } s.Windows(0, -14.2f, -4.6f, z0 + 1.78f, 1f, floors, F, 3, 1.9f, 1.3f); s.Windows(0, 5.6f, 15.8f, z0 + 1.78f, 1f, floors, F, 3, 1.9f, 1.3f); s.Windows(2, -15.6f, 15.6f, z1 + 0.02f, 1f, floors, F, 12, 1.8f, 1.5f);
        s.Box(band, -3.6f, F, z0 - 0.5f, 3.6f, top + 2.6f, z0 + 1.8f); s.Write(name.ToUpperInvariant(), CityArt.WHITE, 0, 0f, top + 1.2f, z0 - 0.53f, 0.7f, 7f); s.Pane(GLASS, 0, -2f, F + 1f, 2f, top - 0.6f, z0 - 0.52f, 0.9f); s.Door(0, 0f, z0 + 1.8f, 3f, 2.6f, band); s.Glow(-1f, z0 + 0.8f, 1f, z0 + 1f, F - 0.24f); s.Roof(-16f, z0, 16f, z1, top, wall, 1);
        // the gate, the flag, the field
        s.Fence(JADE, -H16, 0.1f, -2.6f, 0.1f, 1.8f); s.Fence(JADE, 2.6f, 0.1f, H16, 0.1f, 1.8f); foreach (float x in new[] { -2.7f, 2.7f }) s.Block(band, x - 0.25f, 0f, -0.1f, x + 0.25f, 2.2f, 0.4f, Hard.Concrete); s.Write(name.ToUpperInvariant(), CityArt.GREEN, 0, -9.5f, 1.1f, 0.02f, 0.5f, 11f, false); s.Fence(JADE, -H16, 0.1f, -H16, d - 0.1f, 1.8f); s.Fence(JADE, H16, 0.1f, H16, d - 0.1f, 1.8f); s.Fence(JADE, -H16, d - 0.1f, H16, d - 0.1f, 1.8f);
        s.Ground(grassM, -16.3f, z1 + 0.6f, 16.3f, d - 0.3f); s.Flat(new Color(0.58f, 0.25f, 0.19f), -15.6f, 15f, 15.6f, 31.8f, 0.02f); s.Ground(grassM, -13f, 17.6f, 13f, 29.2f, 0.031f); for (int k = 1; k < 3; k++) { float a = k * 0.87f; s.Line(-15.6f + a, 15f + a, 15.6f - a, 15f + a); s.Line(-15.6f + a, 31.8f - a, 15.6f - a, 31.8f - a); s.Line(-15.6f + a, 15f + a, -15.6f + a, 31.8f - a); s.Line(15.6f - a, 15f + a, 15.6f - a, 31.8f - a); }
        foreach (float x in new[] { -12.4f, 12.4f }) { foreach (float z in new[] { 21.9f, 24.9f }) { s.Cyl(WHITE, x, 0f, z, x, 2.2f, z, 0.05f, 0.05f, 6, 0.3f, false, true); s.Post(x, z, 0.06f, 2.2f); } s.Box(WHITE, x - 0.05f, 2.15f, 21.9f, x + 0.05f, 2.25f, 24.9f, 0.3f, true, true); } s.Line(0f, 17.6f, 0f, 29.2f); s.Cyl(WHITE, 8f, 0f, 2.2f, 8f, 8f, 2.2f, 0.05f, 0.04f, 6, 0.4f, true, true); s.Post(8f, 2.2f, 0.06f, 8f); s.Box(RED, 8.05f, 6.6f, 2.18f, 9.7f, 7.8f, 2.22f, 0f, true, true); s.Shrubs(-6f, 2.4f, 0.6f); s.Shrubs(12f, 2.4f, 0.6f);
        var solid = s.Solid(-16f, 0f, z0 + 1.8f, 16f, top, z1, Hard.Concrete); s.Solid(-16f, F, z0, 16f, top, z0 + 1.8f, Hard.Concrete); s.Mass(-16f, z0, 16f, z1, top, true, 0.98f); return s.Add(PlaceKind.School, name, 0f, z0 + 0.6f, -16f, z0 + 1.8f, 16f, z1, floors, solid, F);
    }
    const float H16 = 16.45f;

    static Place Library(Site s, string name)
    {   // glass behind tall timber fins, under a broad flat roof
        const float z0 = 5f, h = 11f; float d = s.d; name = Unique(name, s); s.Box(new Color(0.30f, 0.33f, 0.35f), -13f, 0f, z0, 13f, h, 27f, 0.2f); for (int e = 0; e < 4; e++) { float a = e % 2 == 0 ? -13f : z0, b = e % 2 == 0 ? 13f : 27f, at = e == 0 ? z0 - 0.02f : e == 1 ? 13.02f : e == 2 ? 27.02f : -13.02f; s.Windows(e, a + 0.3f, b - 0.3f, at, 0.7f, 3, 3.5f, Mathf.RoundToInt((b - a) / 2.4f), 2.2f, 2.6f); }
        for (float x = -13f; x <= 13.01f; x += 1.3f) { if (Mathf.Abs(x) < 2.5f) continue; s.Box(WOOD * 1.3f, x - 0.08f, 0f, z0 - 0.9f, x + 0.08f, h, z0 - 0.3f, 0.1f); } s.Solid(-13.1f, 0f, z0 - 0.9f, -2.5f, h, z0); s.Solid(2.5f, 0f, z0 - 0.9f, 13.1f, h, z0); s.Box(WHITE, -15f, h, z0 - 3f, 15f, h + 0.8f, 28.6f, 0f, true); s.Flat(ROOF, -14.7f, z0 - 2.7f, 14.7f, 28.3f, h + 0.81f); s.Box(PALE, -5f, h + 0.8f, 14f, 5f, h + 3.4f, 21f);
        s.Box(WHITE, -2.6f, 3f, z0 - 2.6f, 2.6f, 3.3f, z0, 0f, true); s.Door(0, 0f, z0, 2.8f, 2.6f, WOOD); s.Glow(-1f, z0 - 1.6f, 1f, z0 - 1.4f, 2.97f); s.Write(name.ToUpperInvariant(), CityArt.WHITE, 0, 0f, h + 0.4f, z0 - 3.03f, 0.5f, 26f); s.Write("LIBRARY", CityArt.BLUE, 0, 0f, 3.75f, z0 - 2.4f, 0.5f, 5f);
        s.Ground(grassM, -16.5f, 0.6f, -3f, z0 - 1f); s.Ground(grassM, 3f, 0.6f, 16.5f, z0 - 1f); s.Ground(grassM, -16.5f, 28f, 16.5f, d); s.Tree(-15f, 30.5f); s.Tree(0f, 30.8f); s.Tree(14f, 30.5f); s.Seat(-6f, 2.4f, 180f); s.Seat(6f, 2.4f, 180f); s.Shrubs(-11f, 2.4f, 0.8f); s.Shrubs(11f, 2.4f, 0.8f);
        var solid = s.Solid(-13f, 0f, z0, 13f, h + 0.8f, 27f, Hard.Concrete); s.Mass(-13f, z0, 13f, 27f, h, true); return s.Add(PlaceKind.Library, name, 0f, z0 - 1.2f, -13f, z0, 13f, 27f, 3, solid, 3.5f);
    }

    static Place CityHall(Site s)
    {   // broad steps, a row of columns, a gable and a green copper dome
        const float z0 = 9f; Color stone = new Color(0.84f, 0.81f, 0.73f), copper = new Color(0.30f, 0.52f, 0.46f); float d = s.d; string name = Unique("City Hall", s); s.Ground(grassM, -16.5f, 0.4f, -6.5f, 6f); s.Ground(grassM, 6.5f, 0.4f, 16.5f, 6f);
        for (int k = 0; k < 4; k++) s.Block(PALE, -9f, k * 0.17f, 4f + k * 0.4f, 9f, (k + 1) * 0.17f, z0, Hard.Scenery); s.Box(stone, -15.5f, 0f, z0, 15.5f, 12f, d - 1f); s.Box(stone * 1.05f, -15.8f, 10.6f, z0 - 0.4f, 15.8f, 11.4f, d - 0.7f, 0f, true);
        s.Box(stone, -8.6f, 9.4f, 5.4f, 8.6f, 10.6f, z0, 0f, true); s.Pitched(new Color(0.50f, 0.30f, 0.22f), stone, -8.6f, 5.4f, 8.6f, z0 + 1f, 10.6f, 2.8f, 0.3f, true); for (int k = 0; k < 6; k++) { float x = -7.8f + k * 3.12f; s.Cyl(stone * 1.08f, x, 0.68f, 6f, x, 9.4f, 6f, 0.56f, 0.46f, 14, 0f, false); s.Solid(x - 0.48f, 0.68f, 5.52f, x + 0.48f, 9.4f, 6.48f, Hard.Concrete); }
        foreach (float a in new[] { -1f, 1f }) { s.Windows(0, a < 0 ? -15f : 9f, a < 0 ? -9f : 15f, z0 - 0.02f, 1.2f, 3, 3.3f, 3, 1.4f, 2.2f); } foreach (float x in new[] { -5.4f, 5.4f }) s.Windows(0, x - 1.6f, x + 1.6f, z0 - 0.02f, 1.6f, 2, 4f, 1, 2f, 2.8f); s.Windows(2, -15f, 15f, d - 0.98f, 1.2f, 3, 3.3f, 11, 1.5f, 2.1f); foreach (int e in new[] { 1, 3 }) s.Windows(e, z0 + 0.6f, d - 1.6f, e == 1 ? 15.52f : -15.52f, 1.2f, 3, 3.3f, 8, 1.4f, 2.1f);
        s.Pane(WOOD, 0, -1.5f, 0.68f, 1.5f, 4f, z0 - 0.03f, 0.3f); s.Pane(GOLD, 0, -0.04f, 0.68f, 0.04f, 4f, z0 - 0.045f, 0.5f); s.Pane(GOLD, 0, -0.3f, 1.7f, -0.2f, 2f, z0 - 0.05f, 0.6f, true); s.Pane(GOLD, 0, 0.2f, 1.7f, 0.3f, 2f, z0 - 0.05f, 0.6f, true); s.Write("CITY HALL", CityArt.BLACK, 0, 0f, 10f, 5.36f, 0.72f, 9f);
        s.Cyl(stone, 0f, 12f, 20f, 0f, 17f, 20f, 5f, 5f, 20); for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6f; s.Cyl(stone * 1.08f, Mathf.Cos(a) * 5.2f, 12f, 20f + Mathf.Sin(a) * 5.2f, Mathf.Cos(a) * 5.2f, 16.6f, 20f + Mathf.Sin(a) * 5.2f, 0.28f, 0.28f, 6, 0f, false); } s.Ball(copper, 0f, 17f, 20f, 5.2f, 5f, 5.2f, 18, 0.2f); s.Cyl(stone, 0f, 21.6f, 20f, 0f, 23.6f, 20f, 0.9f, 0.8f, 10); s.Cyl(GOLD, 0f, 23.6f, 20f, 0f, 27f, 20f, 0.2f, 0.03f, 6, 0.6f);
        s.Roof(-15.5f, z0, 15.5f, d - 1f, 12f, stone, 0, 0.9f); s.Tree(-13f, 3f); s.Tree(13f, 3f); s.Shrubs(-8.4f, 3f, 0.8f); s.Shrubs(8.4f, 3f, 0.8f); var solid = s.Solid(-15.5f, 0f, z0, 15.5f, 12f, d - 1f, Hard.Concrete); s.Solid(-8.6f, 9.4f, 5.4f, 8.6f, 11.5f, z0, Hard.Concrete); s.Mass(-15.5f, z0, 15.5f, d - 1f, 12f, true);
        var place = s.Add(PlaceKind.Office, name, 0f, z0 - 1.2f, -15.5f, z0, 15.5f, d - 1f, 3, solid, 3.6f); place.door = place.counter = s.P(0f, 0.68f, z0 - 1.2f); place.baseY = KERB + 0.68f; return place;
    }

    // ---------- hotels ----------
    static Place Hotel(Site s, string name, int floors, Color wall)
    {
        const float F = GameKit.FLOOR, G = 5f, z0 = 7f, z1 = 25f; float top = G + (floors - 1) * F; name = Unique(name, s); Color dark = new Color(0.25f, 0.20f, 0.17f); s.Flat(new Color(0.50f, 0.48f, 0.44f), -16.5f, 0f, 16.5f, z0, 0.014f, 0.2f); s.Drive(-15f, -9.6f); s.Drive(9.6f, 15f);
        s.Box(dark, -14f, 0f, z0, 14f, G, z1 + 3f, 0.25f); s.Box(wall, -13f, G, z0 + 1.5f, 13f, top, z1); for (int k = 0; k <= 8; k++) { float x = -13f + k * 3.25f; s.Box(wall * 0.86f, x - 0.18f, G, z0 + 1.15f, x + 0.18f, top + 1.2f, z0 + 1.5f); } s.Windows(0, -13f, 13f, z0 + 1.48f, G + 0.7f, floors - 1, F, 8, 2.2f, 1.9f); s.Windows(2, -13f, 13f, z1 + 0.02f, G + 0.7f, floors - 1, F, 8, 2.2f, 1.9f); foreach (int e in new[] { 1, 3 }) s.Windows(e, z0 + 4.5f, z1 - 3f, e == 1 ? 13.02f : -13.02f, G + 0.7f, floors - 1, F, 2, 1.6f, 1.9f);
        for (int f = 4; f < floors; f += 4) s.Ring(dark, -13.1f, G + (f - 1) * F - 0.1f, z0 + 1.3f, 13.1f, G + (f - 1) * F + 0.25f, z1 + 0.1f); s.Roof(-13f, z0 + 1.5f, 13f, z1, top, wall, 2); s.Roof(-14f, z0, 14f, z1 + 3f, G, dark, 0, 0.7f);
        // the drive under its canopy, the lit name above and down the side
        s.Box(dark, -7f, 4.2f, 0.6f, 7f, 4.8f, z0, 0.2f, true); s.Box(GOLD, -7.1f, 4.15f, 0.5f, 7.1f, 4.35f, 0.7f, 0.5f, true); foreach (float x in new[] { -6.2f, 6.2f }) { s.Cyl(wall, x, 0f, 1.6f, x, 4.2f, 1.6f, 0.42f, 0.42f, 14, 0.2f, false); s.Solid(x - 0.38f, 0f, 1.22f, x + 0.38f, 4.2f, 1.98f, Hard.Concrete); } for (int k = 0; k < 3; k++) s.Glow(-4.6f + k * 3.6f, 3.4f, -2.6f + k * 3.6f, 3.8f, 4.16f);
        foreach (float x in new[] { -9.6f, -5f, 5f, 9.6f }) s.Pane(GLASS, 0, x - 1.9f, 0.3f, x + 1.9f, 3.8f, z0 - 0.02f, 0.93f); s.Door(0, 0f, z0, 3.4f, 3f, GOLD); s.Write(name.ToUpperInvariant(), CityArt.BLACK, 0, 0f, 4.98f, 0.46f, 0.62f, 13f, true, 13.4f); s.Box(dark, 13f, top - 14f, z0 + 1.9f, 14.6f, top - 1f, z0 + 2.3f); for (int k = 0; k < 5; k++) s.Write("HOTEL"[k].ToString(), CityArt.BLACK, 0, 13.8f, top - 2.4f - k * 2.5f, z0 + 1.88f, 1.7f, 2f, true, 1.5f); s.Write(name.ToUpperInvariant(), CityArt.BLACK, 0, 0f, top + 0.65f, z0 + 1.1f, 1.1f, 18f);
        s.Ground(grassM, -8.6f, 0.2f, 8.6f, 0.9f); s.Shrubs(-12.4f, 5.4f, 0.6f); s.Shrubs(12.4f, 5.4f, 0.6f); s.Tree(-14.6f, 31f); s.Tree(14.6f, 31f); s.Ground(grassM, -16.5f, z1 + 3.2f, 16.5f, 33f); var solid = s.Solid(-14f, 0f, z0, 14f, G, z1 + 3f, Hard.Concrete); s.Solid(-13f, G, z0 + 1.2f, 13f, top + 1f, z1, Hard.Concrete); s.Mass(-14f, z0, 14f, z1 + 3f, G, true); s.Mass(-13f, z0 + 1.5f, 13f, z1, top, true);
        var place = s.Add(PlaceKind.Hotel, name, 0f, z0 - 1.3f, -14f, z0, 14f, z1 + 3f, floors, solid, F, G); return place;
    }

    // ---------- cars ----------
    static Place Petrol(Site s)
    {
        string name = Unique("Kilat Fuel", s); const float cz = 11f, h = 5.4f; Color red = new Color(0.80f, 0.16f, 0.10f); s.Flat(new Color(0.46f, 0.455f, 0.44f), -16.5f, 0f, 16.5f, 33f, 0.012f); s.Drive(-15f, -7.4f); s.Drive(7.4f, 15f);
        s.Box(WHITE, -11f, h, cz - 5f, 11f, h + 1.1f, cz + 5f, 0.2f, true); s.Box(red, -11.1f, h + 0.25f, cz - 5.1f, 11.1f, h + 0.85f, cz + 5.1f, 0.2f, true); foreach (int e in new[] { 0, 2 }) s.Write("KILAT FUEL", CityArt.RED, e, 0f, h + 0.55f, e == 0 ? cz - 5.13f : cz + 5.13f, 0.6f, 12f); for (int k = 0; k < 6; k++) s.Glow(-9f + k * 3.4f, cz - 0.5f, -8f + k * 3.4f, cz + 0.5f, h - 0.02f);
        foreach (float x in new[] { -6.5f, 0f, 6.5f }) { s.Block(PALE, x - 0.6f, 0f, cz - 3.2f, x + 0.6f, 0.16f, cz + 3.2f); s.Block(WHITE, x - 0.25f, 0.16f, cz - 0.25f, x + 0.25f, h, cz + 0.25f, Hard.Concrete, 0.2f); foreach (float z in new[] { cz - 1.9f, cz + 1.9f }) { s.Block(red, x - 0.32f, 0.16f, z - 0.45f, x + 0.32f, 1.75f, z + 0.45f, Hard.Scenery, 0.35f); foreach (int e in new[] { 1, 3 }) { float at = e == 1 ? x + 0.33f : x - 0.33f; s.Pane(DARK, e, z - 0.32f, 1.05f, z + 0.32f, 1.55f, at, 0.7f, true); s.Pane(WHITE, e, z - 0.32f, 0.35f, z + 0.32f, 0.85f, at, 0.2f, true); } s.Box(DARK, x - 0.42f, 0.7f, z - 0.05f, x + 0.42f, 1.15f, z + 0.05f, 0.3f, true, true); } }
        // the shop, the car wash, the price board
        s.Box(WHITE, -8f, 0f, 22f, 8f, 4f, 30f); s.Box(red, -8.15f, 3.1f, 21.85f, 8.15f, 4f, 30.1f, 0.2f, true); float door = s.Shopfront(0, -8f, 8f, 21.93f, 40 + s.b.i, 3f); s.Write("KILAT MART", CityArt.RED, 0, 0f, 3.55f, 21.82f, 0.5f, 9f); s.Flat(ROOF, -8f, 22f, 8f, 30f, 4.01f); s.Box(STEEL, 9.6f, 0f, 20f, 9.9f, 3.6f, 31f, 0.4f); s.Box(STEEL, 14.6f, 0f, 20f, 14.9f, 3.6f, 31f, 0.4f); s.Box(BLUE, 9.5f, 3.6f, 19.9f, 15f, 4.1f, 31.1f, 0.3f, true); s.Solid(9.6f, 0f, 20f, 9.9f, 4.1f, 31f); s.Solid(14.6f, 0f, 20f, 14.9f, 4.1f, 31f); s.Solid(9.6f, 3.6f, 20f, 14.9f, 4.1f, 31f); s.Write("CAR WASH", CityArt.BLUE, 0, 12.25f, 3.85f, 19.87f, 0.4f, 5f);
        foreach (float z in new[] { 22.5f, 25.5f, 28.5f }) { foreach (float x in new[] { 10.3f, 14.2f }) { s.Cyl(new Color(0.20f, 0.42f, 0.70f), x, 0f, z, x, 3f, z, 0.45f, 0.45f, 8, 0f, false); s.Post(x, z, 0.4f, 3f); } } s.Block(WHITE, -1.1f, 0f, 0.4f, 1.1f, 5.2f, 0.8f, Hard.Scenery, 0.2f); foreach (int e in new[] { 0, 2 }) { float at = e == 0 ? 0.38f : 0.82f; s.Write("KILAT", CityArt.RED, e, 0f, 4.7f, at, 0.5f, 2.1f, true, 2.1f); for (int k = 0; k < 3; k++) s.Write(new[] { "92 2.71", "95 2.75", "98 3.21" }[k], CityArt.BLACK, e, 0f, 3.8f - k * 0.7f, at, 0.4f, 2f, true, 2f); }
        s.Hedge(-16.5f, 31.8f, 8f, 32.6f, 1.2f); s.Shrubs(-13f, 27f); s.Ground(grassM, -16.5f, 20f, -9f, 31.8f); s.Tree(-13f, 22.5f); var solid = s.Solid(-8f, 0f, 22f, 8f, 4f, 30f, Hard.Concrete); s.Solid(-11f, h, cz - 5f, 11f, h + 1.1f, cz + 5f); s.Mass(-8f, 22f, 8f, 30f, 4f, true); s.Mass(-11f, cz - 5f, 11f, cz + 5f, h, false);
        var place = s.Add(PlaceKind.Petrol, name, door, 20.9f, -8f, 22f, 8f, 30f, 1, solid, 4f); return place;
    }

    // a repair garage: two open bays one can drive into, an office beside them
    static Place CarShop(Site s, string name)
    {
        name = Unique(name, s); const float z0 = 8f, z1 = 20f, h = 5.4f; Color wall = new[] { new Color(0.30f, 0.42f, 0.54f), new Color(0.66f, 0.52f, 0.20f), new Color(0.52f, 0.20f, 0.17f) }[(s.b.i + s.b.j) % 3]; s.Ground(asphaltM, -16.5f, 0f, 16.5f, z1 + 0.5f); s.Drive(-13f, -1f); s.Flat(new Color(0.40f, 0.40f, 0.39f), -14f, z0, 4f, z1, 0.02f, 0.35f);
        s.Block(wall, -14.3f, 0f, z0, -14f, h, z1, Hard.Concrete); s.Block(PALE, -14f, 0f, z1 - 0.3f, 4f, h, z1, Hard.Concrete); s.Block(PALE, -5.2f, 0f, z0, -4.8f, h, z0 + 0.5f, Hard.Concrete); s.Box(wall, -14.3f, 4.2f, z0 - 0.2f, 4f, h + 0.9f, z0 + 0.15f, 0f, true); s.Solid(-14.3f, 4.2f, z0 - 0.2f, 4f, h + 0.9f, z0 + 0.15f); s.Box(CONCRETE, -14.3f, h - 0.25f, z0, 4f, h, z1, 0f, true); s.Solid(-14.3f, h - 0.25f, z0, 4f, h, z1); s.Flat(ROOF, -14.3f, z0, 14f, z1, h + 0.01f); s.Box(STEEL, -14f, 3.95f, z0 + 0.15f, 4f, 4.2f, z0 + 0.5f, 0.5f, true);
        s.Box(wall, 4f, 0f, z0, 14f, h + 0.9f, z1); s.Shopfront(0, 5f, 9f, z0 - 0.03f, 90 + s.b.i, 2.9f, 1); s.Leaf(DARK, 0, 11.6f, z0, 1.1f, 2.2f); s.Windows(1, z0 + 1f, z1 - 1f, 14.02f, 1f, 1, 3f, 4, 1.6f, 1.3f); s.Write(name.ToUpperInvariant(), CityArt.YELLOW, 0, -5f, 5.1f, z0 - 0.23f, 0.75f, 17f, true, 18f); s.Glow(-11.6f, 12f, -7.6f, 12.3f, h - 0.3f); s.Glow(-2.6f, 12f, 1.4f, 12.3f, h - 0.3f);
        // clad in profiled sheet above a painted foot, as such sheds are; what they do is painted on the side wall
        Color ribs = Of(wall, Stuff.Ribs, 22), foot = Of(new Color(wall.r * 0.42f, wall.g * 0.42f, wall.b * 0.42f), Stuff.Plaster), trim = new Color(0.80f, 0.80f, 0.77f); float top = h + 0.9f;
        void Clad(int face, float u0, float u1, float at, string[] says)
        {
            s.Proud(ribs, face, u0, 2.75f, u1, top, at, 0f, 0.05f, 0.25f); s.Proud(foot, face, u0, 0f, u1, 0.75f, at, 0f, 0.03f); s.Proud(trim, face, u0, 2.68f, u1, 2.77f, at, 0f, 0.08f, 0.3f); s.Proud(trim, face, u0 - 0.05f, top - 0.04f, u1 + 0.05f, top + 0.06f, at, -0.1f, 0.10f, 0.3f);
            s.Pipe(trim, face, u0 + 0.35f, 0f, top - 0.1f, at); s.Pipe(trim, face, u1 - 0.35f, 0f, top - 0.1f, at); float p = (u1 - u0) / says.Length; for (int i = 0; i < says.Length; i++) s.Write(says[i], CityArt.WHITE, face, u0 + p * (i + 0.5f), 4.65f, at + (face == 0 || face == 3 ? -1f : 1f) * 0.075f, 0.52f, p - 0.9f, false, 0f);
        }
        Clad(1, z0, z1, 14f, new[] { "TYRES", "BRAKES", "SERVICE" }); Clad(3, z0, z1, -14.3f, new[] { "ENGINE OIL", "BATTERIES" }); Clad(2, -14.3f, 14f, z1, new[] { "REPAIRS", "PAINT", "PARTS" });
        foreach (float u in new[] { z0 + 2.6f, z1 - 2.8f }) s.AirCon(1, u, 2.95f, 14.05f); foreach (float x in new[] { -11.5f, -2.6f }) { s.Cyl(STEEL, x, h, 16f, x, h + 1.05f, 16f, 0.34f, 0.34f, 12, 0.5f); s.Ball(STEEL, x, h + 1.3f, 16f, 0.46f, 0.36f, 0.46f, 10, 0.6f); }   // turbines that draw the hot air out
        foreach (float x in new[] { -9.6f, -0.6f }) { foreach (float e in new[] { -1.45f, 1.45f }) { s.Block(BLUE, x + e - 0.14f, 0f, 14f, x + e + 0.14f, 3.6f, 14.5f, Hard.Scenery, 0.4f); s.Box(YELLOW, x + e - 0.08f, 0.12f, 12.9f, x + e + 0.08f, 0.2f, 15.6f, 0.3f, true, true); } s.Box(BLUE, x - 1.45f, 3.4f, 14.1f, x + 1.45f, 3.6f, 14.4f, 0.4f, true); }   // the lifts
        s.Block(RED, -13.6f, 0f, 18.6f, -11.6f, 1.1f, 19.4f, Hard.Scenery, 0.4f, true); s.Block(STEEL, -11f, 0f, 18.7f, -7f, 0.9f, 19.5f, Hard.Scenery, 0.4f, true); for (int k = 0; k < 5; k++) { float x = 5f + (k % 3) * 0.75f, z = z1 + 1f + k / 3 * 0.8f; s.Cyl(DARK, x, 0f, z, x, 0.9f, z, 0.33f, 0.33f, 10, 0.1f); s.Post(x, z, 0.33f, 0.9f); }
        for (int k = 0; k < 6; k++) { s.Line(-15.6f + k * 2.6f, 26.6f, -15.6f + k * 2.6f, 31.8f); if (k < 5) s.Bay(-14.3f + k * 2.6f, 29.2f, true, 0.7f); } s.Ground(asphaltM, -16.5f, z1 + 0.5f, 16.5f, 33f); s.Turn(2).Drive(3f, 15f); s.Fence(STEEL, 5f, 32.8f, 16.4f, 32.8f, 2f, 2.4f, true); s.Tree(14.4f, 27f);
        var solid = s.Solid(4f, 0f, z0, 14f, h + 0.9f, z1, Hard.Concrete); s.Mass(-14.3f, z0, 14f, z1, h, false); var place = s.Add(PlaceKind.Workshop, name, 11.6f, z0 - 1.1f, 4f, z0, 14f, z1, 1, solid, h); place.counter = s.P(-5f, 0f, z0 - 3f); return place;
    }

    // ---------- faith ----------
    // a Chinese temple: walled court, incense burner, red columns, green roofs with upturned ridges
    static Place Temple(Site s, string name)
    {
        name = Unique(name, s); Color tiles = new Color(0.16f, 0.38f, 0.28f), red = new Color(0.62f, 0.11f, 0.08f), wall = new Color(0.84f, 0.77f, 0.62f), court = Of(new Color(0.50f, 0.095f, 0.070f), Stuff.Plaster), stone = Of(new Color(0.50f, 0.48f, 0.44f), Stuff.Raw), glazed = new Color(0.10f, 0.34f, 0.24f); const float z0 = 15f, z1 = 27f, h = 5.2f; s.Flat(new Color(0.62f, 0.58f, 0.51f), -16.5f, 0f, 16.5f, 33f, 0.014f);
        foreach (float e in new[] { -1f, 1f }) { s.Block(court, e < 0 ? -16f : 3.4f, 0f, 0.6f, e < 0 ? -3.4f : 16f, 2.4f, 1f, Hard.Concrete); s.Box(tiles, e < 0 ? -16.2f : 3.4f, 2.4f, 0.35f, e < 0 ? -3.4f : 16.2f, 2.75f, 1.25f, 0.2f, true); s.Block(court, e < 0 ? -16f : 15.6f, 0f, 1f, e < 0 ? -15.6f : 16f, 2.4f, 32.4f, Hard.Concrete); s.Box(tiles, e < 0 ? -16.2f : 15.35f, 2.4f, 1.25f, e < 0 ? -15.35f : 16.2f, 2.75f, 32.4f, 0.2f, true); s.Block(red, e * 3.1f - 0.35f, 0f, 0.4f, e * 3.1f + 0.35f, 4.4f, 1.2f, Hard.Concrete); } s.Block(court, -16f, 0f, 32.2f, 16f, 2.4f, 32.6f, Hard.Concrete);
        // its foot of stone, a moulding under the coping, and openings with bars of green glaze in the shape of bamboo
        void Side(int face, float u0, float u1, float at)
        {
            s.Proud(stone, face, u0, 0f, u1, 0.40f, at, 0f, 0.07f); s.Proud(stone, face, u0, 0.40f, u1, 0.45f, at, 0f, 0.035f); s.Proud(Dim(court, 0.72f), face, u0, 2.18f, u1, 2.4f, at, 0f, 0.06f); int n = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / 3.9f)); float p = (u1 - u0) / n;
            for (int i = 0; i < n; i++)
            {
                float u = u0 + p * (i + 0.5f); s.Proud(glazed, face, u - 0.74f, 0.92f, u + 0.74f, 1.86f, at, 0f, 0.05f, 0.55f); s.Pane(DARK, face, u - 0.64f, 1.02f, u + 0.64f, 1.76f, at + (face == 0 || face == 3 ? -1f : 1f) * 0.055f, 0.1f);
                for (int k = -3; k <= 3; k++) { float x = u + k * 0.17f; s.Rod(glazed, s.On(face, x, 1.02f, at, 0.08f), s.On(face, x, 1.76f, at, 0.08f), 0.040f, 7, 0.65f, true); s.Rod(Dim(glazed, 1.35f), s.On(face, x, 1.37f, at, 0.08f), s.On(face, x, 1.41f, at, 0.08f), 0.052f, 7, 0.65f, true); }
                if (i > 0) s.Proud(Dim(court, 0.86f), face, u - p * 0.5f - 0.17f, 0.45f, u - p * 0.5f + 0.17f, 2.18f, at, 0f, 0.05f);   // piers
            }
        }
        Side(0, -16f, -3.5f, 0.6f); Side(0, 3.5f, 16f, 0.6f); Side(1, 1f, 32.4f, 16f); Side(3, 1f, 32.4f, -16f); Side(2, -16f, 16f, 32.6f);
        s.Box(red, -3.4f, 3.7f, 0.5f, 3.4f, 4.4f, 1.1f, 0f, true); Swept(s, tiles, red, -4.3f, -0.2f, 4.3f, 1.8f, 4.4f, 1.1f); s.Write(name.ToUpperInvariant(), CityArt.RED, 0, 0f, 4.05f, 0.47f, 0.4f, 6.2f, true, 6.4f);
        // the hall
        s.Block(PALE, -11f, 0f, z0 - 3f, 11f, 0.17f, z1, Hard.Scenery); s.Block(PALE, -10.6f, 0.17f, z0 - 2.6f, 10.6f, 0.34f, z1, Hard.Scenery); s.Box(wall, -10f, 0.34f, z0, 10f, h, z1); for (int k = 0; k < 6; k++) { float x = -9.6f + k * 3.84f; s.Cyl(red, x, 0.34f, z0 - 1.9f, x, h, z0 - 1.9f, 0.27f, 0.27f, 12, 0.35f, false); s.Post(x, z0 - 1.9f, 0.28f, h); if (k < 5) { s.Ball(new Color(0.86f, 0.16f, 0.08f), x + 1.92f, h - 1.1f, z0 - 2.1f, 0.3f, 0.36f, 0.3f, 8, 0.3f, true); s.Box(GOLD, x + 1.88f, h - 1.8f, z0 - 2.12f, x + 1.96f, h - 1.45f, z0 - 2.08f, 0.2f, true, true); } }
        s.Box(red, -10.4f, h - 0.5f, z0 - 2.3f, 10.4f, h, z0 - 1.5f, 0.2f, true); Swept(s, tiles, red, -11f, z0 - 2.9f, 11f, z1 + 0.8f, h, 3.8f); s.Pane(red * 0.8f, 0, -1.5f, 0.34f, 1.5f, 3.4f, z0 - 0.03f, 0.35f); for (int k = 0; k < 2; k++) for (int f = 0; f < 5; f++) s.Pane(GOLD, 0, k == 0 ? -1.1f : 0.35f, 0.9f + f * 0.45f, k == 0 ? -0.35f : 1.1f, 1.0f + f * 0.45f, z0 - 0.045f, 0.5f, true); foreach (float x in new[] { -6f, 6f }) { s.Pane(red, 0, x - 1.7f, 1.2f, x + 1.7f, 3.6f, z0 - 0.02f, 0.3f); s.Pane(DARK, 0, x - 1.5f, 1.4f, x + 1.5f, 3.4f, z0 - 0.03f, 0.2f); for (int k = 0; k < 6; k++) s.Pane(GOLD, 0, x - 1.4f + k * 0.52f, 1.4f, x - 1.32f + k * 0.52f, 3.4f, z0 - 0.04f, 0.3f, true); }
        s.Cyl(GOLD, 0f, 0.35f, 8f, 0f, 1.2f, 8f, 0.75f, 0.95f, 14, 0.5f); foreach (float x in new[] { -0.5f, 0.5f }) s.Cyl(GOLD, x, 0f, 8f, x, 0.5f, 8f, 0.1f, 0.14f, 6, 0.5f); s.Round(0f, 8f, 0.9f, 0f, 1.2f); for (int k = 0; k < 7; k++) s.Box(red, -0.45f + k * 0.15f, 1.2f, 7.98f, -0.42f + k * 0.15f, 1.75f, 8.01f, 0f, false, true); foreach (float x in new[] { -5.4f, 5.4f }) { s.Block(PALE, x - 0.5f, 0f, 4f, x + 0.5f, 0.8f, 5.2f); s.Ball(PALE, x, 1.25f, 4.6f, 0.38f, 0.5f, 0.55f, 10); s.Ball(PALE, x, 1.85f, 4.3f, 0.3f, 0.32f, 0.3f, 8); }   // stone lions
        s.Tree(-12.6f, 7f); s.Tree(12.6f, 7f); s.Shrubs(-13f, 29.6f, 0.7f); s.Shrubs(13f, 29.6f, 0.7f); var solid = s.Solid(-10f, 0f, z0, 10f, h, z1, Hard.Concrete); s.Solid(-9.5f, h, z0 + 1.6f, 9.5f, h + 2f, z1 - 3f, Hard.Concrete); s.Mass(-10f, z0, 10f, z1, h, true); var place = s.Add(PlaceKind.Temple, name, 0f, z0 - 1f, -10f, z0, 10f, z1, 1, solid, h); place.baseY = KERB + 0.34f; place.door = place.counter = s.P(0f, 0.34f, z0 - 1f); return place;
    }
    // a pitched roof whose ridge and corners sweep up
    static void Swept(Site s, Color tiles, Color wall, float x0, float z0, float x1, float z1, float y, float h)
    {
        s.Pitched(Of(tiles, Stuff.RoofTiles), Of(wall, Stuff.Plaster), x0, z0, x1, z1, y, h, 0.4f, false, 0.35f); float mz = (z0 + z1) * 0.5f, w = x1 - x0; s.Box(tiles * 0.8f, x0 - 0.4f, y + h, mz - 0.16f, x1 + 0.4f, y + h + 0.4f, mz + 0.16f, 0.2f);
        foreach (float e in new[] { -1f, 1f }) { float x = e < 0 ? x0 : x1; s.Turned(tiles * 0.8f, x + e * 0.75f, y + h + 0.1f, mz, Mathf.Min(1.8f, w * 0.12f), 0.32f, 0.3f, 0f, 0.2f, false, e * 32f); s.Turned(GOLD, x + e * 0.2f, y + h + 0.4f, mz, 0.5f, 0.5f, 0.2f, 0f, 0.4f, true, e * 45f); }
    }

    // a Hindu temple: a striped wall and a gate tower of many small painted tiers
    static Place Gopuram(Site s, string name)
    {
        name = Unique(name, s); Color cream = new Color(0.90f, 0.84f, 0.68f), stripe = new Color(0.64f, 0.18f, 0.12f); Color[] gay = { new Color(0.22f, 0.50f, 0.62f), new Color(0.84f, 0.46f, 0.52f), new Color(0.88f, 0.70f, 0.26f), new Color(0.36f, 0.58f, 0.36f), new Color(0.80f, 0.36f, 0.20f), new Color(0.56f, 0.40f, 0.66f) }; s.Flat(new Color(0.60f, 0.56f, 0.50f), -16.5f, 0f, 16.5f, 33f, 0.014f);
        foreach (float e in new[] { -1f, 1f }) { float a = e < 0 ? -16f : 4.4f, b = e < 0 ? -4.4f : 16f; s.Box(cream, a, 0f, 1f, b, 3f, 1.5f); for (float x = a; x < b - 0.4f; x += 1.2f) s.Pane(stripe, 0, x, 0f, x + 0.6f, 3f, 0.98f); s.Solid(a, 0f, 1f, b, 3f, 1.5f, Hard.Concrete); s.Block(cream, e < 0 ? -16f : 15.5f, 0f, 1.5f, e < 0 ? -15.5f : 16f, 3f, 32.4f, Hard.Concrete); s.Ball(cream, e * 10f, 3.3f, 1.25f, 0.9f, 0.6f, 0.5f, 10); } s.Block(cream, -16f, 0f, 32f, 16f, 3f, 32.4f, Hard.Concrete);
        s.Block(cream, -4.4f, 0f, 0.4f, -1.5f, 4.4f, 5.4f, Hard.Concrete); s.Block(cream, 1.5f, 0f, 0.4f, 4.4f, 4.4f, 5.4f, Hard.Concrete); s.Block(cream, -4.6f, 3.4f, 0.2f, 4.6f, 4.8f, 5.6f, Hard.Concrete); s.Write(name.ToUpperInvariant(), CityArt.PURPLE, 0, 0f, 4.1f, 0.17f, 0.42f, 8.6f, true, 8.8f);
        for (int t = 0; t < 6; t++)
        {
            float hw = 4.2f - t * 0.48f, hd = 2.4f - t * 0.24f, y = 4.8f + t * 1.7f, z = 2.9f; s.Box(gay[t], -hw, y, z - hd, hw, y + 1.35f, z + hd); s.Box(cream, -hw - 0.2f, y + 1.35f, z - hd - 0.2f, hw + 0.2f, y + 1.7f, z + hd + 0.2f, 0f, true); int n = 7 - t / 2;
            for (int k = 0; k < n; k++) { float x = -hw + (k + 0.5f) * 2f * hw / n; Color c = gay[(k + t * 2 + 1) % 6]; foreach (float zz in new[] { z - hd - 0.1f, z + hd + 0.1f }) { s.Box(c, x - 0.17f, y + 0.1f, zz - 0.1f, x + 0.17f, y + 0.8f, zz + 0.1f, 0.1f, false, true); s.Box(gay[(k + 2) % 6], x - 0.1f, y + 0.8f, zz - 0.09f, x + 0.1f, y + 1.05f, zz + 0.09f, 0.1f, false, true); } }
        }
        s.Solid(-3.2f, 4.8f, 1.2f, 3.2f, 15f, 4.6f, Hard.Concrete); s.Cyl(gay[2], -2f, 15.5f, 2.9f, 2f, 15.5f, 2.9f, 1f, 1f, 14, 0.2f); for (int k = 0; k < 5; k++) s.Cyl(GOLD, -1.6f + k * 0.8f, 16.4f, 2.9f, -1.6f + k * 0.8f, 17.3f, 2.9f, 0.14f, 0.02f, 6, 0.6f, false, true);
        // the hall, its porch and the small tower over the shrine
        s.Box(cream, -9f, 0f, 14f, 9f, 5f, 28f); s.Box(stripe, -9.1f, 4.4f, 13.9f, 9.1f, 5f, 28.1f, 0f, true); s.Box(gay[0], -7f, 3.9f, 10.6f, 7f, 4.4f, 14f, 0f, true); foreach (float x in new[] { -6.4f, -2.2f, 2.2f, 6.4f }) { s.Cyl(gay[2], x, 0f, 11.2f, x, 3.9f, 11.2f, 0.26f, 0.26f, 8, 0.1f, false); s.Post(x, 11.2f, 0.27f, 3.9f); } s.Leaf(WOOD, 0, 0f, 14f, 2.4f, 3f, 0.3f); s.Pane(GOLD, 0, -0.05f, 0f, 0.05f, 3f, 13.95f, 0.5f); foreach (float x in new[] { -5f, 5f }) s.Windows(0, x - 1.6f, x + 1.6f, 13.98f, 1.2f, 1, 3f, 1, 1.8f, 1.6f);
        for (int t = 0; t < 4; t++) { float hw = 2.6f - t * 0.55f; s.Box(gay[(t + 3) % 6], -hw, 5f + t * 1.1f, 24f - hw, hw, 6f + t * 1.1f, 24f + hw); s.Box(cream, -hw - 0.12f, 6f + t * 1.1f, 24f - hw - 0.12f, hw + 0.12f, 6.1f + t * 1.1f, 24f + hw + 0.12f, 0f, true); } s.Ball(GOLD, 0f, 9.8f, 24f, 0.7f, 0.8f, 0.7f, 10, 0.6f); s.Roof(-9f, 14f, 9f, 28f, 5f, cream, 0, 0.6f); s.Tree(-12.6f, 9f); s.Tree(12.6f, 9f);
        var solid = s.Solid(-9f, 0f, 14f, 9f, 5f, 28f, Hard.Concrete); s.Mass(-9f, 14f, 9f, 28f, 5f, true); s.Mass(-4.4f, 0.4f, 4.4f, 5.4f, 14f, false); return s.Add(PlaceKind.Temple, name, 0f, 13f, -9f, 14f, 9f, 28f, 1, solid, 5f);
    }

    static Place Mosque(Site s, string name)
    {   // a white hall with a golden dome between minarets
        name = Unique(name, s); const float z0 = 9f, z1 = 27f, h = 8f; Color white = new Color(0.90f, 0.90f, 0.86f), green = new Color(0.12f, 0.42f, 0.32f); s.Flat(new Color(0.66f, 0.63f, 0.57f), -16.5f, 0f, 16.5f, 33f, 0.014f, 0.2f); s.Box(white, -11f, 0f, z0, 11f, h, z1); s.Box(green, -11.15f, h - 0.6f, z0 - 0.15f, 11.15f, h - 0.2f, z1 + 0.15f, 0f, true);
        s.Cyl(white, 0f, h, 18f, 0f, h + 2.6f, 18f, 5.6f, 5.6f, 24); s.Ball(GOLD, 0f, h + 2.8f, 18f, 5.7f, 5.4f, 5.7f, 22, 0.62f); s.Cyl(GOLD, 0f, h + 8f, 18f, 0f, h + 11f, 18f, 0.14f, 0.04f, 6, 0.6f); for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6f; s.Turned(GLASS, Mathf.Sin(a) * 5.6f, h + 0.6f, 18f + Mathf.Cos(a) * 5.6f, 0.9f, 1.4f, 0.12f, a * Mathf.Rad2Deg, 0.9f, false); }
        foreach (float x in new[] { -12.6f, 12.6f }) { s.Box(white, x - 1.3f, 0f, z0 - 1.3f, x + 1.3f, 12f, z0 + 1.3f); s.Box(green, x - 1.7f, 12f, z0 - 1.7f, x + 1.7f, 12.5f, z0 + 1.7f, 0f, true); s.Cyl(white, x, 12.5f, z0, x, 20f, z0, 1f, 0.9f, 12); s.Cyl(green, x, 20f, z0, x, 20.4f, z0, 1.35f, 1.35f, 12); s.Cyl(white, x, 20.4f, z0, x, 23f, z0, 0.7f, 0.7f, 10); s.Ball(GOLD, x, 23.2f, z0, 1f, 1.3f, 1f, 12, 0.62f); s.Cyl(GOLD, x, 24.4f, z0, x, 25.8f, z0, 0.08f, 0.02f, 6, 0.6f); s.Solid(x - 1.3f, 0f, z0 - 1.3f, x + 1.3f, 20f, z0 + 1.3f, Hard.Concrete); }
        // the arcade in front, and pointed windows all round
        s.Box(white, -11f, 4.6f, z0 - 3f, 11f, 5.4f, z0, 0f, true); s.Box(green, -11.1f, 5.4f, z0 - 3.1f, 11.1f, 5.6f, z0, 0f, false); for (int k = 0; k < 8; k++) { float x = -10.4f + k * 2.97f; s.Block(white, x - 0.22f, 0f, z0 - 2.9f, x + 0.22f, 4.6f, z0 - 2.46f, Hard.Concrete); if (k < 7) Arch(s, white, x + 0.22f, x + 2.75f, 3.2f, 4.6f, z0 - 2.9f, z0 - 2.5f); }
        s.Leaf(WOOD, 0, 0f, z0, 2.4f, 3.2f, 0.3f); s.Pane(GOLD, 0, -0.04f, 0f, 0.04f, 3.2f, z0 - 0.05f, 0.5f); s.Glow(-1.4f, z0 - 1.6f, 1.4f, z0 - 1.4f, 4.56f); foreach (float x in new[] { -8f, -4.6f, 4.6f, 8f }) Lancet(s, 0, x, z0 - 0.02f, 1.2f, 1.1f, 2.6f, green); for (int e = 1; e <= 3; e += 2) for (int k = 0; k < 5; k++) Lancet(s, e, z0 + 2.4f + k * 3.3f, e == 1 ? 11.02f : -11.02f, 1.4f, 1.4f, 4.2f, green);
        s.Write(name.ToUpperInvariant(), CityArt.GREEN, 0, 0f, 5f, z0 - 3.03f, 0.5f, 18f); s.Roof(-11f, z0, 11f, z1, h, white, 0, 0.7f); foreach (float e in new[] { -1f, 1f }) { s.Hedge(e < 0 ? -16.5f : 2.4f, 0f, e < 0 ? -2.4f : 16.5f, 0.6f, 0.9f); s.Ground(grassM, e < 0 ? -16.5f : 4f, 0.6f, e < 0 ? -4f : 16.5f, 5f); s.Tree(e * 9f, 2.9f); s.Shrubs(e * 14f, 3f, 0.7f); } s.Tree(-14f, 30f); s.Tree(14f, 30f);
        var solid = s.Solid(-11f, 0f, z0, 11f, h, z1, Hard.Concrete); s.Solid(-4.6f, h, 13.4f, 4.6f, h + 6f, 22.6f, Hard.Concrete); s.Solid(-11f, 4.6f, z0 - 3f, 11f, 5.5f, z0, Hard.Concrete); s.Mass(-11f, z0, 11f, z1, h, true); return s.Add(PlaceKind.Temple, name, 0f, z0 - 1.2f, -11f, z0, 11f, z1, 1, solid, h);
    }
    // the filling above an arch between two pillars (a pointed opening from y0 up to y1)
    static void Arch(Site s, Color k, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        float m = (x0 + x1) * 0.5f; Vector2[] rise = { new Vector2(0f, 0f), new Vector2(0.12f, 0.42f), new Vector2(0.45f, 0.78f), new Vector2(1f, 1f) }; for (int e = 0; e < 2; e++) for (int i = 0; i < 3; i++)
        {
            float a = e == 0 ? Mathf.Lerp(x0, m, rise[i].x) : Mathf.Lerp(x1, m, rise[i].x), b = e == 0 ? Mathf.Lerp(x0, m, rise[i + 1].x) : Mathf.Lerp(x1, m, rise[i + 1].x), ya = Mathf.Lerp(y0, y1 - 0.15f, rise[i].y), yb = Mathf.Lerp(y0, y1 - 0.15f, rise[i + 1].y); if (a > b) { (a, b) = (b, a); (ya, yb) = (yb, ya); }
            s.Quad(k, new Vector3(a, ya, z0), new Vector3(a, y1, z0), new Vector3(b, y1, z0), new Vector3(b, yb, z0)); s.Quad(k, new Vector3(b, yb, z1), new Vector3(b, y1, z1), new Vector3(a, y1, z1), new Vector3(a, ya, z1)); s.Quad(k * 0.85f, new Vector3(a, ya, z1), new Vector3(a, ya, z0), new Vector3(b, yb, z0), new Vector3(b, yb, z1));
        }
    }
    // a tall window with a pointed top in a coloured frame
    static void Lancet(Site s, int face, float u, float at, float width, float y0, float h, Color frame)
    {
        float o = face == 0 || face == 3 ? -1f : 1f; void Shape(Color k, float hw, float a, float b, float tip, float z, float gloss) { s.Pane(k, face, u - hw, a, u + hw, b, z, gloss); Vector3 V(float q, float y) => face % 2 == 0 ? new Vector3(q, y, z) : new Vector3(z, y, q); bool flip = face >= 2; float l = flip ? u + hw : u - hw, r = flip ? u - hw : u + hw; s.Quad(k, V(l, b), V(u, tip), V(r, b), V(r, b), gloss); }
        Shape(frame, width * 0.5f + 0.14f, y0 - 0.14f, y0 + h * 0.72f, y0 + h + 0.2f, at + o * 0.01f, 0.1f); Shape(GLASS, width * 0.5f, y0, y0 + h * 0.72f, y0 + h, at + o * 0.03f, 0.9f);
    }

    static Place Church(Site s)
    {   // a white nave under a steep roof, a steeple over the door
        string name = Unique(s.b.i < 15 ? "St Brendan's Church" : "Church of the Good Harbour", s); Color white = new Color(0.90f, 0.89f, 0.85f), slate = new Color(0.27f, 0.30f, 0.34f); const float z0 = 7f, z1 = 29f, h = 7.5f; s.Ground(grassM, -16.5f, 0.4f, 16.5f, 33f); s.Flat(PALE, -2f, 0f, 2f, z0 - 3f, 0.022f); s.Flat(PALE, -9f, z0 - 3f, 9f, z0, 0.022f);
        s.Box(white, -7f, 0f, z0, 7f, h, z1); s.Pitched(slate, white, -7f, z0, 7f, z1, h, 6.4f, 0.5f, true); s.Box(white, -2.4f, 0f, z0 - 2.4f, 2.4f, 15f, z0 + 2.4f); s.Box(slate, -2.65f, 15f, z0 - 2.65f, 2.65f, 15.4f, z0 + 2.65f, 0f, true); for (int k = 0; k < 4; k++) { float a = k * 90f * Mathf.Deg2Rad, c = Mathf.Cos(a), q = Mathf.Sin(a); Vector3 R(float x, float y, float z) => new Vector3(x * c + z * q, y, z0 - x * q + z * c); s.Quad(slate, R(-2.5f, 15.4f, -2.5f), R(0f, 24.5f, 0f), R(2.5f, 15.4f, -2.5f), R(2.5f, 15.4f, -2.5f), 0.2f); }
        s.Box(GOLD, -0.07f, 24.3f, z0 - 0.07f, 0.07f, 26.4f, z0 + 0.07f, 0.6f); s.Box(GOLD, -0.6f, 25.4f, z0 - 0.07f, 0.6f, 25.55f, z0 + 0.07f, 0.6f, true); Lancet(s, 0, 0f, z0 - 2.42f, 2f, 5f, 3.4f, slate); foreach (int e in new[] { 0, 1, 2, 3 }) Lancet(s, e, e % 2 == 0 ? 0f : z0, e == 0 ? z0 - 2.42f : e == 1 ? 2.42f : e == 2 ? z0 + 2.42f : -2.42f, 1.4f, 11f, 3f, slate);
        foreach (int e in new[] { 1, 3 }) for (int k = 0; k < 6; k++) { float at = e == 1 ? 7f : -7f, z = z0 + 3.6f + k * 3.3f; Lancet(s, e, z, at + (e == 1 ? 0.02f : -0.02f), 1.3f, 1.8f, 4f, slate); s.Box(white * 0.94f, e == 1 ? 7f : -7.6f, 0f, z + 1.4f, e == 1 ? 7.6f : -7f, 5.4f, z + 1.9f); s.Solid(e == 1 ? 7f : -7.6f, 0f, z + 1.4f, e == 1 ? 7.6f : -7f, 5.4f, z + 1.9f); }
        s.Leaf(WOOD, 0, 0f, z0 - 2.4f, 2f, 3f, 0.3f); s.Quad(WOOD, new Vector3(-1f, 3f, z0 - 2.44f), new Vector3(0f, 4.2f, z0 - 2.44f), new Vector3(1f, 3f, z0 - 2.44f), new Vector3(1f, 3f, z0 - 2.44f), 0.3f); s.Pane(DARK, 0, -0.03f, 0f, 0.03f, 3.9f, z0 - 2.45f); s.Block(DARK, -8.4f, 0f, 1.2f, -4.4f, 1.7f, 1.4f); s.Write(name.ToUpperInvariant(), CityArt.WHITE, 0, -6.4f, 1.1f, 1.18f, 0.42f, 3.8f, false, 3.8f);
        s.Tree(-12f, 9f); s.Tree(12f, 9f); s.Tree(-12f, 26f); s.Tree(12f, 26f); s.Seat(-5f, 5.4f, 180f); s.Seat(5f, 5.4f, 180f); s.Hedge(-16.5f, 0f, -2.4f, 0.5f, 0.8f); s.Hedge(2.4f, 0f, 16.5f, 0.5f, 0.8f); var solid = s.Solid(-7f, 0f, z0, 7f, h, z1, Hard.Concrete); s.Solid(-3f, h, z0, 3f, h + 3.6f, z1, Hard.Concrete); s.Solid(-2.4f, 0f, z0 - 2.4f, 2.4f, 17f, z0, Hard.Concrete); s.Mass(-7f, z0, 7f, z1, h, true); return s.Add(PlaceKind.Temple, name, 0f, z0 - 3.6f, -7f, z0, 7f, z1, 1, solid, h);
    }
}
