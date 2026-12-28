using System.Collections.Generic;
using UnityEngine;

// Where people live: slab blocks of the housing estates with their open void decks, condominiums, terrace houses, walk-ups and the shophouse rows of the old town.
public static partial class City
{
    static readonly Color[] cloths = { new Color(0.80f, 0.20f, 0.20f), new Color(0.90f, 0.88f, 0.84f), new Color(0.20f, 0.36f, 0.62f), new Color(0.92f, 0.74f, 0.30f), new Color(0.36f, 0.56f, 0.42f), new Color(0.72f, 0.48f, 0.62f) };

    // A slab block 'floors' storeys high on ground about 33 x 12 m. In front the common corridors run past the front doors, behind are bedrooms and kitchens. The ground floor is an open void deck: only its pillars, tables and the lift lobby are solid.
    static Place Slab(Site s, int floors)
    {
        const float G = 3.6f, F = GameKit.FLOOR, zf = 1.4f, zw = 2.9f; float W = s.w * 0.5f, D = s.d, top = G + (floors - 1) * F, U = 2f * W / 6f; var a = s.b.area; var p = a.paint ?? Areas[5].paint; int up = floors - 1;
        string no = (a.firstNo + a.built++).ToString(), name = "Blk " + no + " " + StreetOf(s); used.Add(name);
        // the homes: body, corridor floors and parapets, end walls
        s.Box(p.wall, -W, G, zw, W, top, D, 0f, true); s.Box(p.band, -W - 0.12f, G, zf - 0.05f, -W + 0.18f, top + 1.1f, D + 0.05f, 0f, true); s.Box(p.band, W - 0.18f, G, zf - 0.05f, W + 0.12f, top + 1.1f, D + 0.05f, 0f, true);
        for (int f = 0; f < up; f++) { float y = G + f * F; s.Box(PALE, -W, y - 0.18f, zf, W, y, zw, 0f, true); var rail = f % 4 == 3 ? p.trim : f % 2 == 0 ? p.band : p.wall; s.Box(rail, -W, y, zf, -2.6f, y + 1.05f, zf + 0.12f); s.Box(rail, 2.6f, y, zf, W, y + 1.05f, zf + 0.12f); }   // (open where the lifts are)
        for (int k = 0; k < 6; k++)
        {
            float x = -W + k * U; bool gate = k % 2 == 0; for (int f = 0; f < up; f++) { float y = G + f * F; s.Pane(p.door, 0, x + 0.55f, y, x + 1.5f, y + 2.1f, zw - 0.02f, 0.25f); if (f % 2 == 0 == gate) s.Pane(p.trim, 0, x + 0.42f, y + 2.1f, x + 1.63f, y + 2.3f, zw - 0.02f, 0f, true); }
            s.Windows(0, x + 2.0f, x + U - 0.3f, zw - 0.02f, G + 0.95f, up, F, 1, 1.9f, 1.2f);
        }
        // the back: two windows for each home, painted ribs, air-conditioners, washing on poles
        s.Windows(2, -W + 0.4f, W - 0.4f, D + 0.02f, G + 0.95f, up, F, 12); for (int k = 1; k < 6; k++) { float x = -W + k * U; s.Box(k % 2 == 0 ? p.trim : p.band, x - 0.22f, G, D, x + 0.22f, top, D + 0.14f); }
        for (int f = 0; f < up; f++) for (int k = 0; k < 6; k++)
        {
            float x = -W + (k + 0.5f) * U, y = G + f * F; float r = GameKit.Rf(0f, 1f); if (r < 0.6f) s.Box(PALE, x - 0.42f, y + 0.25f, D, x + 0.42f, y + 0.82f, D + 0.36f, 0.2f, true, true);
            if (r > 0.95f) { float q = x + (r > 0.975f ? 1.2f : -1.2f); s.Box(cloths[GameKit.Ri(0, cloths.Length)], q - 0.02f, y + 0.35f, D + 0.4f, q + 0.02f, y + 0.92f, D + 1.9f, 0f, true, true); s.Box(STEEL, q - 0.025f, y + 0.92f, D, q + 0.025f, y + 0.97f, D + 2.1f, 0.4f, true, true); }
        }
        // the lift tower, and at its foot the lobby
        // (its back towards the corridors is left open: whoever is up there sees the lift doors that Interiors puts in)
        s.Box(p.trim, -2.6f, top, 0f, 2.6f, top + 3.4f, zw, 0f, true); s.Pane(p.trim, 0, -2.6f, G, 2.6f, top, 0f); s.Pane(p.trim, 1, 0f, G, zf, top, 2.6f); s.Pane(p.trim, 3, 0f, G, zf, top, -2.6f); s.Flat(p.trim * 0.6f, -2.6f, 0f, 2.6f, zf, G); s.Quad(p.trim * 0.8f, new Vector3(-2.6f, G, zf), new Vector3(-2.6f, G, 0f), new Vector3(2.6f, G, 0f), new Vector3(2.6f, G, zf)); s.Pane(GLASS, 0, -0.35f, G + 0.8f, 0.35f, top + 1f, -0.02f, 0.9f); s.Box(p.band, -2.75f, top + 3.4f, -0.15f, 2.75f, top + 3.8f, zw + 0.1f, 0f, true);
        var core = s.Block(p.wall, -2.6f, 0f, 1.2f, 2.6f, G, 5.2f, Hard.Concrete); foreach (float x in new[] { -1.35f, 1.35f }) { s.Pane(DARK, 0, x - 0.68f, 0f, x + 0.68f, 2.28f, 1.18f, 0.4f); s.Pane(STEEL, 0, x - 0.56f, 0f, x - 0.01f, 2.16f, 1.165f, 0.6f); s.Pane(STEEL, 0, x + 0.01f, 0f, x + 0.56f, 2.16f, 1.165f, 0.6f); }
        s.Pane(STEEL, 0, -0.14f, 0.95f, 0.14f, 1.4f, 1.17f, 0.6f, true); s.Pane(YELLOW, 0, -0.04f, 1.12f, 0.04f, 1.2f, 1.16f, 0.4f, true); s.Write("BLK " + no, p.row, 0, 0f, 2.85f, 1.15f, 0.42f, 3.4f); s.Glow(-1.2f, 0.4f, 1.2f, 0.6f, G - 0.02f);
        // the void deck: floor, pillars, tables to sit and play chess at, letterboxes
        s.Flat(new Color(0.60f, 0.575f, 0.53f), -W, 0.5f, W, D, 0.012f, 0.25f);
        foreach (float z in new[] { zf + 0.45f, 6.7f, D - 0.4f }) for (int k = 0; k <= 6; k++) { float x = Mathf.Clamp(-W + k * U, -W + 0.3f, W - 0.3f); if (Mathf.Abs(x) < 3.2f && z < 6f) continue; s.Block(k % 6 == 0 ? p.band : CONCRETE, x - 0.18f, 0f, z - 0.35f, x + 0.18f, G, z + 0.35f, Hard.Concrete); }
        TableSet(s, -W + 5.4f, 4.4f); TableSet(s, W - 4.2f, 9f); if (GameKit.Rf(0f, 1f) < 0.5f) TableSet(s, -W + 8.6f, 9.2f); s.Block(STEEL, 4f, 0f, 3.6f, 6.4f, 1.75f, 4.1f, Hard.Scenery, 0.5f); for (int k = 0; k < 4; k++) s.Pane(DARK, 0, 4.1f, 0.45f + k * 0.32f, 6.3f, 0.47f + k * 0.32f, 3.58f, 0f, true);
        // the roof, and the number on the end walls
        s.Roof(-W, zf, W, D, top, p.wall); s.Box(PALE, -W + 2f, top, 5f, -W + 7f, top + 2.7f, 9.5f); s.Box(PALE, W - 7f, top, 5f, W - 2f, top + 2.7f, 9.5f); s.Box(CONCRETE, 2.6f, top, 3.4f, 5.4f, top + 2.3f, 6.6f);
        foreach (int e in new[] { 1, 3 }) s.Write(no, p.row, e, (zf + D) * 0.5f, top - 3f, e == 1 ? W + 0.14f : -W - 0.14f, 2.3f, D - 2f, false);
        s.Write(no, p.row, 0, 0f, top + 2.2f, -0.03f, 1.5f, 4.6f, false);
        var body = s.Solid(-W, G, zf, W, top, D, Hard.Concrete); s.Solid(-2.6f, G, 0f, 2.6f, top + 3.4f, zf, Hard.Concrete); s.Mass(-W, 0f, W, D, top, false);
        var place = s.Add(PlaceKind.Flats, name, 0f, 0.1f, -W, zf, W, D, floors, core, F, G); place.upper = body; return place;
    }
    static void TableSet(Site s, float x, float z)
    {
        s.Cyl(CONCRETE, x, 0f, z, x, 0.68f, z, 0.16f, 0.12f, 6, 0f, false, true); s.Cyl(PALE, x, 0.68f, z, x, 0.76f, z, 0.45f, 0.45f, 8, 0.2f, true, true); s.Solid(x - 0.4f, 0f, z - 0.4f, x + 0.4f, 0.76f, z + 0.4f);
        for (int k = 0; k < 4; k++) { float q = x + (k == 0 ? 0.85f : k == 1 ? -0.85f : 0f), r = z + (k == 2 ? 0.85f : k == 3 ? -0.85f : 0f); s.Cyl(PALE, q, 0f, r, q, 0.44f, r, 0.17f, 0.19f, 6, 0.1f, true, true); s.Solid(q - 0.16f, 0f, r - 0.16f, q + 0.16f, 0.44f, r + 0.16f); Vector3 seat = s.P(q, 0.44f, r), face = s.P(x, 0.44f, z) - seat; Peds.AddSeat(seat, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg); }
    }

    // a block of an estate: one or two slabs and what belongs between them. 'keep': the back half is wanted for something else
    static void Estate(Site s, Site keep = null)
    {
        const float H = 16.5f; int roll = (s.b.i * 5 + s.b.j * 3 + s.b.i * s.b.j) % 6, floors = GameKit.Ri(10, 26);
        if (keep != null) { Slab(s.Part(-H, 0f, H, 12f), floors); s.Walkway(6.6f, 12.1f, 8.6f, 17.4f, s.b.area.paint.trim); return; }
        Slab(s.Part(-H, 0f, H, 12f), floors); var back = s.Part(-H, 14.5f, H, 33f, 2);
        if (roll <= 2)
        {   // two slabs with a court between them
            Slab(s.Part(-H, 21f, H, 33f, 2), Mathf.Clamp(floors + GameKit.Ri(-6, 5), 10, 25)); s.Walkway(3.6f, 12.1f, 5.6f, 20.9f, s.b.area.paint.trim); var court = s.Part(-H, 12.4f, H, 20.6f); court.Ground(grassM, -H, 0f, 3.2f, 8.2f); court.Ground(grassM, 6f, 0f, H, 8.2f);
            if (roll == 0) Playground(court.Part(-15f, 0.4f, -4f, 7.8f)); else { court.Shrubs(-11f, 4f); court.Seat(-6f, 1.4f, 180f); court.Seat(-6f, 6.8f, 0f); } court.Tree(12f, 4f); court.Shrubs(9f, 2.4f, 0.8f); court.Seat(9f, 6.4f, 0f);
        }
        else if (roll == 3) { s.Walkway(6.6f, 12.1f, 8.6f, 16f, s.b.area.paint.trim); CarParkDecks(s.Part(-H, 16.5f, H, 33f, 2)); }
        else if (roll == 4) CarPark(back);
        else
        {   // a small park: playground, exercise corner, a shelter, a path across
            back.Ground(grassM, -H, 0f, H, 18.5f); back.Flat(PALE, -1f, 0f, 1f, 18.5f, 0.02f); back.Flat(PALE, -H, 8f, H, 9.6f, 0.022f); Playground(back.Part(3f, 10.4f, 14f, 17.8f)); Exercise(back, -9f, 14f);
            back.Tree(-13f, 4f); back.Tree(-6f, 3.4f); back.Tree(8f, 3.6f); back.Tree(14f, 5f); back.Shrubs(4f, 5.6f); back.Shrubs(-3.6f, 15.6f); back.Seat(-9f, 7.2f, 180f); back.Seat(6f, 7.2f, 180f);
        }
    }

    // soft floor, a tower with a slide, swings
    static void Playground(Site s)
    {
        float w = s.w * 0.5f, d = s.d; Color hot = new Color(0.88f, 0.36f, 0.16f), sky = new Color(0.16f, 0.50f, 0.68f); s.Flat(new Color(0.66f, 0.31f, 0.24f), -w, 0f, w, d, 0.03f); s.Flat(new Color(0.20f, 0.44f, 0.56f), -w + 0.8f, 0.8f, 0f, d - 0.8f, 0.034f);
        float x = -w + 2.6f, z = d * 0.5f; foreach (float a in new[] { -0.8f, 0.8f }) foreach (float b in new[] { -0.8f, 0.8f }) { s.Cyl(sky, x + a, 0f, z + b, x + a, 2.9f, z + b, 0.06f, 0.06f, 6, 0.4f, false, true); s.Post(x + a, z + b, 0.07f, 2.9f); }
        s.Block(YELLOW, x - 0.85f, 1.1f, z - 0.85f, x + 0.85f, 1.2f, z + 0.85f, Hard.Scenery, 0.2f, true); s.Pitched(hot, hot, x - 0.9f, z - 0.9f, x + 0.9f, z + 0.9f, 2.9f, 0.8f, 0.15f);
        for (int k = 0; k < 3; k++) s.Block(sky, x - 0.4f, 0f, z - 0.85f - (3 - k) * 0.3f, x + 0.4f, 0.3f * (k + 1), z - 0.85f - (2 - k) * 0.3f, Hard.Scenery, 0.2f, true);   // steps up
        float x1 = x + 0.85f, x2 = x + 3.4f; s.Quad(hot, new Vector3(x1, 1.2f, z - 0.35f), new Vector3(x1, 1.2f, z + 0.35f), new Vector3(x2, 0.25f, z + 0.35f), new Vector3(x2, 0.25f, z - 0.35f), 0.5f, true); s.Quad(hot, new Vector3(x1, 1.12f, z + 0.35f), new Vector3(x1, 1.12f, z - 0.35f), new Vector3(x2, 0.17f, z - 0.35f), new Vector3(x2, 0.17f, z + 0.35f), 0.5f, true);
        for (int k = 0; k < 4; k++) s.Solid(x1 + k * 0.6375f, 0f, z - 0.36f, x1 + (k + 1) * 0.6375f, 1.2f - (k + 1) * 0.2375f + 0.02f, z + 0.36f);
        float sx = w - 1.8f; foreach (float b in new[] { 1.2f, d - 1.2f }) { s.Cyl(sky, sx, 0f, b, sx, 2.3f, b, 0.06f, 0.06f, 6, 0.4f, false, true); s.Post(sx, b, 0.07f, 2.3f); } s.Box(sky, sx - 0.05f, 2.25f, 1.2f, sx + 0.05f, 2.35f, d - 1.2f, 0.4f, true, true);
        foreach (float b in new[] { d * 0.36f, d * 0.64f }) { s.Box(DARK, sx - 0.12f, 0.48f, b - 0.24f, sx + 0.12f, 0.52f, b + 0.24f, 0f, true, true); foreach (float q in new[] { -0.22f, 0.22f }) s.Box(STEEL, sx - 0.012f, 0.5f, b + q - 0.012f, sx + 0.012f, 2.28f, b + q + 0.012f, 0.5f, false, true); }
    }
    static void Exercise(Site s, float x, float z)
    {
        s.Flat(new Color(0.42f, 0.44f, 0.46f), x - 3.4f, z - 2.2f, x + 3.4f, z + 2.2f, 0.03f); foreach (float a in new[] { -2.4f, -1.2f }) { s.Cyl(YELLOW, x + a, 0f, z, x + a, 2.3f, z, 0.05f, 0.05f, 6, 0.4f, false, true); s.Post(x + a, z, 0.06f, 2.3f); } s.Box(YELLOW, x - 2.4f, 2.24f, z - 0.03f, x - 1.2f, 2.3f, z + 0.03f, 0.4f, true, true);
        s.Block(STEEL, x + 0.6f, 0f, z - 0.9f, x + 2.2f, 0.45f, z - 0.4f, Hard.Scenery, 0.4f, true); s.Block(YELLOW, x + 0.9f, 0f, z + 0.7f, x + 1.1f, 1.3f, z + 1.3f, Hard.Scenery, 0.4f, true);
    }

    // an open car park across the whole width: two rows of bays (2.5 m x 5 m, the standard lot) along a 7 m aisle, driven into from the side street
    static void CarPark(Site s)
    {
        float w = s.w * 0.5f, d = s.d, mid = d * 0.5f; if (d > 24f) { CarPark(s.Part(-w, 0f, w, 16.5f)); CarPark(s.Part(-w, 16.5f, w, d)); s.b.kind = Kind.Parking; return; }
        s.Ground(asphaltM, -w, 0f, w, d); foreach (int turn in new[] { 1, 3 }) { var e = s.Turn(turn); if (e.Open(0)) { e.Drive(-3f, 3f); break; } }
        for (int row = 0; row < 2; row++)
        {
            float z0 = row == 0 ? mid - 8.1f : mid + 3.1f; for (float x = -w + 1.4f; x <= w - 1.3f; x += 2.5f) { s.Line(x, z0, x, z0 + 5f); if (x + 2.5f <= w - 1.3f) s.Bay(x + 1.25f, z0 + 2.5f, row == 0); }
            s.Box(KERBSTONE, -w + 1.4f, 0f, row == 0 ? z0 - 0.15f : z0 + 5f, w - 1.4f, 0.12f, row == 0 ? z0 : z0 + 5.15f);
        }
        if (s.d > 17f) { s.Hedge(-w + 1f, d - 0.5f, w - 1f, d, 0.8f); }
    }
    // a multi-storey car park: open decks behind parapets
    static void CarParkDecks(Site s)
    {
        float w = s.w * 0.5f, d = s.d; var p = s.b.area.paint ?? Areas[5].paint; const int L = 5; const float F = 2.9f; s.Box(DARK, -w + 0.5f, 0f, 0.6f, w - 0.5f, L * F - 0.1f, d - 0.5f);
        for (int f = 0; f <= L; f++) { float y = f * F; if (f > 0) s.Box(CONCRETE, -w, y - 0.35f, 0f, w, y, d, 0f, true); if (f > 0) { s.Box(f % 2 == 0 ? p.band : p.wall, -w, y, 0f, w, y + 0.95f, 0.15f); s.Box(f % 2 == 0 ? p.band : p.wall, -w, y, d - 0.15f, w, y + 0.95f, d); s.Box(p.wall, -w, y, 0.15f, -w + 0.15f, y + 0.95f, d - 0.15f); s.Box(p.wall, w - 0.15f, y, 0.15f, w, y + 0.95f, d - 0.15f); } }
        for (float x = -w; x <= w - 0.4f; x += (2f * w - 0.5f) / 6f) { s.Box(CONCRETE, x, 0f, 0f, x + 0.5f, L * F, 0.6f); s.Box(CONCRETE, x, 0f, d - 0.6f, x + 0.5f, L * F, d); s.Solid(x, 0f, 0f, x + 0.5f, F, 0.6f, Hard.Concrete); s.Solid(x, 0f, d - 0.6f, x + 0.5f, F, d, Hard.Concrete); }
        s.Pane(PALE, 0, -w + 0.5f, 0f, -4f, 1.1f, 0.55f); s.Pane(PALE, 0, 4f, 0f, w - 0.5f, 1.1f, 0.55f); s.Box(p.trim, w - 5f, 0f, -0.3f, w, L * F + 3.4f, 4f); s.Leaf(p.door, 0, w - 2.5f, -0.3f); s.Write("CAR PARK", p.row, 0, 0f, 2.35f, -0.03f, 0.42f, 7f); s.Pane(YELLOW, 0, -3.8f, 1.95f, 3.8f, 2.05f, -0.02f, 0f, true); s.Drive(-3.4f, 3.4f);
        s.Solid(-w + 0.5f, 0f, 0.55f, w - 0.5f, F, d - 0.5f, Hard.Concrete); s.Solid(-w, F - 0.35f, 0f, w, L * F + 0.95f, d, Hard.Concrete); s.Solid(w - 5f, 0f, -0.3f, w, L * F, 4f, Hard.Concrete); s.Mass(-w, 0f, w, d, L * F, true);
    }

    // ---------- condominiums ----------
    static readonly string[] condoA = { "Lantana", "Casuarina", "Seraya", "Lagoon", "Marina", "Oleander", "Coral", "Palm", "Tidewater", "Kestrel", "Bougainvillea", "Sandbar", "Lily", "Pearl", "Banyan", "Monsoon", "Jasmine", "Heron", "Sundial", "Lantern" }, condoB = { "Court", "Heights", "Park", "Residences", "Terrace", "Gardens", "Place", "Vista", "Crest" };
    // a tower with balconies behind a hedge: lobby, pool, a guard at the gate
    static void Condo(Site s)
    {
        float w = s.w * 0.5f, d = s.d; bool full = d > 20f; string name = Unique(condoA[(s.b.i * 7 + s.b.j * 11) % condoA.Length] + " " + condoB[(s.b.i * 4 + s.b.j * 7) % condoB.Length], s); int floors = full ? GameKit.Ri(18, 31) : GameKit.Ri(10, 17); const float F = GameKit.FLOOR, G = 4.2f; float top = G + (floors - 1) * F;
        float x0 = -11f, x1 = 7f, z0 = full ? 10f : 2.6f, z1 = full ? 24f : d - 0.6f; Color wall = new[] { WHITE, new Color(0.80f, 0.76f, 0.70f), new Color(0.72f, 0.74f, 0.76f) }[(s.b.i + s.b.j) % 3], rib = new[] { new Color(0.36f, 0.30f, 0.26f), new Color(0.24f, 0.34f, 0.40f), new Color(0.62f, 0.56f, 0.46f) }[(s.b.i * 2 + s.b.j) % 3];
        s.Facade(FacadeMat(GameKit.Facade.Glass, 0), x0, G, z0, x1, top, z1, GameKit.Rf(0f, 1f)); s.Box(rib, x0 - 0.3f, 0f, z0 - 0.3f, x0 + 0.9f, top + 1.6f, z1 + 0.3f); s.Box(rib, x1 - 0.9f, 0f, z0 - 0.3f, x1 + 0.3f, top + 1.6f, z1 + 0.3f);
        for (int f = 1; f < floors; f++)
        {   // balconies: a slab and a glass rail
            float y = G + (f - 1) * F; for (int e = 0; e < (full ? 2 : 1); e++) for (int k = 0; k < 2; k++)
            {
                float a = k == 0 ? x0 + 1.6f : x1 - 7.4f, c = a + 5.8f, near = e == 0 ? z0 - 1.5f : z1, far = e == 0 ? z0 : z1 + 1.5f; s.Box(wall, a, y - 0.16f, near, c, y + 0.06f, far, 0f, true); float rail = e == 0 ? near + 0.04f : far - 0.04f;
                s.Pane(new Color(0.30f, 0.42f, 0.44f), e == 0 ? 0 : 2, a, y + 0.06f, c, y + 1.1f, rail, 0.92f); s.Pane(new Color(0.24f, 0.34f, 0.36f), e == 0 ? 2 : 0, a, y + 0.06f, c, y + 1.1f, rail, 0.9f); foreach (int q in new[] { 1, 3 }) s.Pane(new Color(0.30f, 0.42f, 0.44f), q, Mathf.Min(near, far), y + 0.06f, Mathf.Max(near, far), y + 1.1f, q == 1 ? c : a, 0.92f);
            }
        }
        // the lobby
        s.Box(wall, x0 + 0.6f, 0f, z0, x1 - 0.6f, G, z1); s.Door(0, -2f, z0, 3f, 2.7f, DARK); foreach (float q in new[] { -7.4f, 3.4f }) s.Pane(GLASS, 0, q - 2.4f, 0.3f, q + 2.4f, 3.2f, z0 - 0.02f, 0.92f); s.Box(wall, -5.4f, 3.2f, z0 - 2.6f, 1.4f, 3.5f, z0, 0f, true); s.Glow(-3.6f, z0 - 1.5f, -0.4f, z0 - 1.2f, 3.19f); foreach (float q in new[] { -5f, 1f }) { s.Cyl(rib, q, 0f, z0 - 2.3f, q, 3.2f, z0 - 2.3f, 0.14f, 0.14f, 8, 0.2f, false); s.Post(q, z0 - 2.3f, 0.15f, 3.2f); }
        s.Roof(x0, z0, x1, z1, top, wall, 2, 1.4f);
        var solid = s.Solid(x0 - 0.3f, 0f, z0 - 0.3f, x1 + 0.3f, top + 1f, z1 + 0.3f, Hard.Concrete); s.Mass(x0, z0, x1, z1, top, true); s.Add(PlaceKind.Condo, name, -2f, z0 - 1.4f, x0, z0, x1, z1, floors, solid, F, G);
        s.Write(name.ToUpperInvariant(), CityArt.BLACK, 0, -2f, 3.95f, z0 - 0.34f, 0.42f, 11f);
        if (!full) { s.Hedge(-w, 0f, -5.6f, 0.6f, 1.2f); s.Hedge(2f, 0f, w, 0.6f, 1.2f); s.Shrubs(12.5f, 7f); s.Tree(12.5f, 10f); s.Ground(grassM, 8f, 0.6f, w, d); return; }
        // the garden
        s.Ground(grassM, -w, 0.6f, w, d); s.Flat(PALE, -5f, 0f, 1f, z0, 0.02f); s.Hedge(-w, 0f, -5.2f, 0.7f, 1.5f); s.Hedge(1.2f, 0f, w, 0.7f, 1.5f); foreach (int e in new[] { -1, 1 }) s.Hedge(e < 0 ? -w : w - 0.7f, 0.7f, e < 0 ? -w + 0.7f : w, d, 1.5f); s.Hedge(-w + 0.7f, d - 0.7f, w - 0.7f, d, 1.5f);
        s.Block(wall, 2.4f, 0f, 1.6f, 5f, 2.7f, 4.2f); s.Pane(GLASS, 0, 2.7f, 1f, 4.7f, 2.2f, 1.58f, 0.9f); s.Pane(GLASS, 3, 1.9f, 1f, 3.9f, 2.2f, 2.38f, 0.9f); s.Box(rib, 2.1f, 2.7f, 1.3f, 5.3f, 2.86f, 4.5f, 0f, true); s.Write(name.ToUpperInvariant(), CityArt.BLACK, 0, -10.5f, 0.85f, -0.02f, 0.5f, 9f);
        s.Block(PALE, 8.6f, 0f, 9f, 14.6f, 0.45f, 27f); s.Flat(WATER, 9f, 9.4f, 14.2f, 26.6f, 0.455f, 0.93f); for (int k = 0; k < 4; k++) s.Box(WHITE, 7.4f, 0.25f, 11f + k * 3.6f, 8.1f, 0.4f, 12.9f + k * 3.6f, 0f, true, true);
        s.Tree(-14f, 5f); s.Tree(-14f, 28.5f); s.Tree(3f, 28.5f); s.Tree(12f, 5f); s.Shrubs(-8.6f, 4f); s.Shrubs(-6f, 28.4f); s.Shrubs(13f, 29.6f, 0.8f);
    }

    // ---------- low houses ----------
    static void TerraceBlock(Site s) { const float H = 16.5f; if (GameKit.Rf(0f, 1f) < 0.45f) { WalkUp(s.Part(-H, 0f, H, 15.5f)); if (GameKit.Rf(0f, 1f) < 0.5f) WalkUp(s.Part(-H, 17.5f, H, 33f, 2)); else Terrace(s.Part(-H, 17.5f, H, 33f, 2)); } else { Terrace(s.Part(-H, 0f, H, 15.5f)); Terrace(s.Part(-H, 17.5f, H, 33f, 2)); } }

    // a row of two-storey houses with front yards and one long tiled roof
    static void Terrace(Site s)
    {
        float w = s.w * 0.5f, d = s.d; const float zb = 4.6f; int n = 5; float U = 2f * w / n, H = 6.5f; Color[] coats = { new Color(0.90f, 0.86f, 0.72f), new Color(0.76f, 0.83f, 0.82f), new Color(0.88f, 0.76f, 0.70f), new Color(0.84f, 0.86f, 0.76f), WHITE, new Color(0.70f, 0.76f, 0.84f) }; int first = GameKit.Ri(0, 6);
        s.Pitched(TERRACOTTA, WHITE, -w, zb, w, d, H, 2.6f, 0.5f); s.Ground(grassM, -w, 0.3f, w, zb);
        for (int k = 0; k < n; k++)
        {
            float x = -w + k * U, m = x + U * 0.5f; Color wall = coats[(first + k * 5) % 6]; s.Box(wall, x, 0f, zb, x + U, H, d); s.Box(WHITE, x - 0.12f, 0f, zb - 0.3f, x + 0.12f, H + 0.3f, zb);
            s.Windows(0, x + 0.3f, x + U - 0.3f, zb - 0.02f, 4.1f, 1, F2, 2, 2f, 1.5f); s.Windows(0, x + 2.9f, x + U - 0.2f, zb - 0.02f, 0.9f, 1, F2, 1, 2.4f, 1.6f); s.Windows(2, x + 0.3f, x + U - 0.3f, d + 0.02f, 0.9f, 2, F2, 2, 1.6f, 1.3f); s.Leaf(k % 2 == 0 ? WOOD : JADE, 0, x + 1.7f, zb, 1.05f, 2.2f);
            s.Box(WHITE, x + 0.4f, 3f, zb - 2.2f, x + U - 0.4f, 3.16f, zb, 0f, true); foreach (float q in new[] { x + 0.6f, x + U - 0.6f }) { s.Cyl(WHITE, q, 0f, zb - 2f, q, 3f, zb - 2f, 0.12f, 0.12f, 6, 0f, false, true); s.Post(q, zb - 2f, 0.13f, 3f); }
            s.Flat(PALE, x + 0.9f, 0f, x + 2.6f, zb, 0.022f); s.Block(wall * 0.85f, x + 2.9f, 0f, 0f, x + U, 1f, 0.25f); s.Block(wall * 0.85f, x, 0f, 0f, x + 0.7f, 1f, 0.25f); if (k > 0) s.Block(WHITE, x - 0.08f, 0f, 0.25f, x + 0.08f, 1.1f, zb - 0.3f); if (k % 2 == 0) s.Shrubs(m + 1.2f, 1.6f, 0.5f);
        }
        s.Solid(-w, 0f, zb, w, H, d, Hard.Brick); s.Solid(-w, H, (zb + d) * 0.5f - 2.6f, w, H + 1.3f, (zb + d) * 0.5f + 2.6f, Hard.Brick); s.Mass(-w, zb, w, d, H, true);
    }
    const float F2 = 3.2f;

    // a five-storey walk-up block facing the street (a scanned building; its walls were measured, so the solid boxes follow them)
    static void WalkUp(Site s)
    {
        const float zc = 7.2f; if (PropPrefab("BlockOld") == null) { Lots(s, 1, 0f, 4, 6); return; }
        Place(s.o.t, "BlockOld", s.P(0f, 0f, zc), Mathf.Atan2(-s.inw.x, -s.inw.z) * Mathf.Rad2Deg, 1f, 0.02f); Collider hall = null;
        void Wall(float x0, float x1, float back, float front, float y0, float y1, Hard h = Hard.Concrete) { var q = s.Solid(-x1, y0, zc - front, -x0, y1, zc - back, h); if (x0 > -3f && x0 < 0f && y0 == 0f) hall = q; }   // in the building's own measure: its front looks along +z, its x runs the other way
        Wall(-10.95f, -8f, -4.4f, 4.1f, 0f, 2.9f); Wall(-8f, -5.2f, -4.4f, 4.7f, 0f, 2.9f); Wall(-5.2f, -2.25f, -4.3f, 3.9f, 0f, 2.9f); Wall(-2.25f, 0.45f, -5.2f, 5.4f, 0f, 2.9f); Wall(0.45f, 3.6f, -5.8f, 5.4f, 0f, 2.9f); Wall(3.6f, 6.3f, -4.1f, 6.3f, 0f, 2.9f); Wall(6.3f, 9.25f, -3f, 5.6f, 0f, 2.9f);
        Wall(-5.2f, -2.25f, 3.9f, 5.7f, 0f, 0.4f, Hard.Scenery); Wall(-5.2f, -2.25f, 5.7f, 6.3f, 0f, 0.2f, Hard.Scenery); Wall(9.9f, 10.7f, 2.7f, 3.8f, 0f, 15f, Hard.Scenery);
        Wall(-10.95f, 9.25f, -4.8f, 5.4f, 2.9f, 13.9f); var a = s.b.area; string no = (a.firstNo + a.built++).ToString(), name = "Blk " + no + " " + StreetOf(s); used.Add(name); s.Mass(-9.25f, 1.8f, 10.95f, 12.2f, 13.9f, false);
        var inner = s.Area(-7.5f, 3.5f, 9f, 10.6f); Occlusion.Solids.Add(new Bounds(new Vector3(inner.center.x, 6f, inner.center.y), new Vector3(inner.width, 12f, inner.height)));
        s.Add(PlaceKind.Flats, name, 3.7f, 0.2f, -9.25f, 2.6f, 10.95f, 11.8f, 5, hall); s.Block(DARK, 6.4f, 0f, 0.3f, 8.8f, 1.3f, 0.45f); s.Write("BLK " + no, CityArt.GREEN, 0, 7.6f, 0.85f, 0.28f, 0.4f, 2.3f, false, 2.3f);
        s.Ground(grassM, -16.4f, 1f, -11.8f, 14.6f); s.Ground(grassM, 11.4f, 1f, 16.4f, 14.6f); s.Shrubs(-14f, 5f, 0.8f); s.Tree(14f, 10f); s.Seat(14f, 4f, 180f);
    }

    // ---------- the old town ----------
    static readonly (PlaceKind, string)[] oldShops = { (PlaceKind.Clothes, "Lim's Silks"), (PlaceKind.Convenience, "Heng Provision Shop") };
    // two terraces of two-storey shophouses back to back, with a lane between them. dealer: a steel door in that lane, down some steps
    static void OldTown(Site s, bool dealer = false)
    {
        const float H = 16.5f; bool named = s.b.i == 6 && s.b.j == 12 || s.b.i == 7 && s.b.j == 16; ShophouseRow(s.Part(-H, 0f, H, 12.4f), named ? oldShops[s.b.i - 6] : default); if (dealer || GameKit.Rf(0f, 1f) < 0.75f) ShophouseRow(s.Part(-H, 20.6f, H, 33f, 2)); else { var g = s.Part(-H, 20.6f, H, 33f, 2); g.Ground(grassM, -H, 0f, H, 12.4f); g.Tree(-9f, 6f); g.Tree(8f, 7f); g.Shrubs(0f, 8f); g.Seat(-3f, 2f, 180f); g.Seat(4f, 2f, 180f); }
        // the lane: crates, bins, a tap of an air-conditioner here and there
        if (dealer) Dealer(s, -7f, 14f, "the lane behind " + StreetOf(s));
        s.Flat(new Color(0.42f, 0.415f, 0.40f), -H, 12.5f, H, 20.5f, 0.012f); s.Flat(DARK, -H, 16.3f, H, 16.6f, 0.016f);
        for (int k = 0; k < 4; k++) { float x = -13f + k * 8.4f + GameKit.Rf(-1f, 1f); if (dealer && x > -9f && x < 1f) continue; s.Block(k % 2 == 0 ? WOOD : JADE, x, 0f, 19.4f, x + 1.1f, 1f, 20.4f, Hard.Scenery, 0f, true); }
    }
    // shophouses are 5.56 m wide and 12.39 m deep; behind their front pillars runs the five-foot way, which can be walked from end to end
    static void ShophouseRow(Site s, (PlaceKind kind, string name) shop = default)
    {
        const float W = 5.56f, D = 12.39f, H = 9.5f, zc = D * 0.5f; int n = Mathf.FloorToInt(s.w / W); if (PropPrefab("Shophouse") == null || n < 1) { Lots(s, 1, 0f, 2, 4); return; }
        float yaw = Mathf.Atan2(-s.inw.x, -s.inw.z) * Mathf.Rad2Deg, half = n * W * 0.5f; for (int k = 0; k < n; k++) Place(s.o.t, "Shophouse", s.P(-half + (k + 0.5f) * W, 0f, zc), yaw, 1f, 0.03f);
        var solid = s.Solid(-half + 0.1f, 0f, zc - 3.2f, half - 0.1f, 2.6f, zc + 6.05f, Hard.Brick); s.Solid(-half + 0.1f, 2.6f, 0.3f, half - 0.1f, 6f, zc + 6.05f, Hard.Brick); s.Solid(-half + 0.1f, 6f, zc - 3.4f, half - 0.1f, 7.4f, zc + 3.4f, Hard.Brick); s.Solid(-half + 0.1f, 7.4f, zc - 1.2f, half - 0.1f, 8.7f, zc + 1.2f, Hard.Brick);
        for (int k = 0; k <= n; k++) { float x = -half + k * W, a = Mathf.Max(x - 0.8f, -half + 0.08f), b = Mathf.Min(x + 0.72f, half - 0.08f); s.Solid(a, 0f, zc - 5.9f, b, 2.6f, zc - 5.25f, Hard.Brick); s.Solid(a, 0f, zc - 3.75f, b, 2.6f, zc - 3.2f, Hard.Brick); }   // the pillars at the street and beside the shop windows
        s.Mass(-half, 0f, half, D, H, false); var r = s.Area(-half + 0.5f, 3.2f, half - 0.5f, D - 0.5f); Occlusion.Solids.Add(new Bounds(new Vector3(r.center.x, 3.4f, r.center.y), new Vector3(r.width, 6.8f, r.height)));   // what it hides for certain: the core behind the five-foot way, up to the eaves
        if (shop.name == null) return; string name = Unique(shop.name, s); float m = n % 2 == 1 ? 0f : W * 0.5f; s.Write(name.ToUpperInvariant(), CityArt.RED, 0, m, 3.4f, 0.12f, 0.42f, 4.2f, true, 4.2f); s.Door(0, m, zc - 3.24f, 1.6f, 2.2f, WOOD);
        s.Add(shop.kind, name, m, zc - 4.4f, m - W * 0.5f + 0.2f, zc - 3.2f, m + W * 0.5f - 0.2f, D - 0.3f, 2, solid);
    }
}
