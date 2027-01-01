using System.Collections.Generic;
using UnityEngine;

// Where people live: slab blocks of the housing estates with their open void decks, condominiums, terrace houses, walk-ups and the shophouse rows of the old town.
// The measures of a slab block, shared by what is built outside (City.Slab) and the rooms inside (Shell). Seen from the street: x to the right from the middle of the ground, z away from the street, metres.
// From left to right: the tower with two lifts (their doors look to the right) and, behind the lift lobby, the stairs; the bridge; six homes. In front of the homes runs the corridor.
public static class SlabPlan
{
    public const float W = 16.5f, D = 12f, G = 3.6f, ZF = 1.4f, ZW = 2.9f;          // half the width, depth, height of the void deck; the corridor lies between ZF and ZW
    public const float TOWER = 4.2f, SHAFT = 1.6f, LOBBY = 4.8f, GAP = 2.6f;        // width of the tower and of the lift shafts in it, depth of the lobby, length of the bridge
    public const float LIFT1 = 5.15f, LIFT2 = 3.15f, LIFTW = 0.92f;                 // where along z the lifts stand (the first one runs), width of their doors
    public const float HOMES = -W + TOWER + GAP, U = (W - HOMES) / 6f;              // where the homes begin, width of each
    public const float DOOR0 = 0.5f, DOORW = 0.95f;                                 // a front door begins so far from the left side of its home
    public const float DOORX = -13.6f, DOORZ = 4.15f;                               // the spot in front of the lifts
}
public static partial class City
{
    static readonly Color[] cloths = { new Color(0.80f, 0.20f, 0.20f), new Color(0.90f, 0.88f, 0.84f), new Color(0.20f, 0.36f, 0.62f), new Color(0.92f, 0.74f, 0.30f), new Color(0.36f, 0.56f, 0.42f), new Color(0.72f, 0.48f, 0.62f) };

    // ---------- slab blocks ----------
    // A slab block 'floors' storeys high on ground of 33 x 12 m, laid out as the upgraded blocks are: the lifts and the stairs stand in a tower of their own at one end, on every storey a short open bridge leads over to the corridor, and along that lie six front doors.
    // The ground floor is an open void deck: only its pillars, tables, letterboxes, the lift tower and a store room are solid. Where things are: SlabPlan (the rooms inside are built to the same measures).
    static Place Slab(Site s, int floors)
    {
        const float G = SlabPlan.G, F = GameKit.FLOOR, zf = SlabPlan.ZF, zw = SlabPlan.ZW, W = SlabPlan.W, X1 = -W + SlabPlan.TOWER, XS = -W + SlabPlan.SHAFT, XH = X1 + SlabPlan.GAP, ZL = zf + SlabPlan.LOBBY, U = SlabPlan.U; const int N6 = 6;
        float D = s.d, DT = D - 0.4f, top = G + (floors - 1) * F, topT = top + 3f; var a = s.b.area; var p = a.paint ?? Areas[5].paint; int up = floors - 1; string no = (a.firstNo + a.built++).ToString(), name = "Blk " + no + " " + StreetOf(s); used.Add(name); int look = Shell.Hash(s.b.i, s.b.j, s.side) % 6;
        Color wall = Of(p.wall, Stuff.Plaster), band = Of(p.band, Stuff.Plaster), soft = Of(p.trim, Stuff.Plaster), slab1 = Of(new Color(0.70f, 0.69f, 0.66f), Stuff.Plaster), alu = look % 3 == 0 ? new Color(0.33f, 0.27f, 0.21f) : new Color(0.76f, 0.77f, 0.76f), under = Of(new Color(0.76f, 0.75f, 0.72f), Stuff.Plaster), deckc = new Color(0.58f, 0.55f, 0.50f);

        // ----- the homes -----
        s.Bare(0, XH, G, XH + SlabPlan.DOOR0, top, zw, p.wall); for (int k = 0; k < N6; k++)
        {
            float x = XH + k * U, x1 = x + SlabPlan.DOOR0, x2 = x1 + SlabPlan.DOORW, x3 = k == N6 - 1 ? W : x + U + SlabPlan.DOOR0; s.Front(0, x2, G, x3, top, zw, 1, up, Op.At(Glaze.Home, 0.42f, 1.9f, 0.95f, 1.25f, 3), p.wall, alu);
            for (int f = 0; f < up; f++) { float y = G + f * F; int h = Shell.Hash(k + 7, f, s.b.i * 22 + s.b.j); s.Front(0, x1, y, x2, y + 2.1f, zw, 1, 1, Op.At(Glaze.Door, 0f, SlabPlan.DOORW, 0f, 2.1f, 1), p.wall, leafs[h % leafs.Length]); s.Front(0, x1, y + 2.1f, x2, y + F, zw, 1, 1, Op.At(Glaze.Louvre, 0.12f, SlabPlan.DOORW - 0.24f, 0.14f, 0.42f, 1), p.wall, alu); }
            // the back: the bedroom's window, and beside it the painted strip with the louvres of the bathroom
            s.Front(2, x + 1.45f, G, x + U, top, D, 1, up, Op.At(Glaze.Home, 0.45f, 2.0f, 0.95f, 1.3f, 3), p.wall, alu); s.Front(2, x, G, x + 1.45f, top, D, 1, up, Op.At(Glaze.Louvre, 0.40f, 0.65f, 1.35f, 0.75f, 1), look % 2 == 0 ? p.trim : p.wall, alu); s.Box(wall, x - 0.11f, G, D, x + 0.11f, top, D + 0.44f, 0f, true);
        }
        s.Box(wall, W - 0.11f, G, D, W + 0.0f, top, D + 0.44f, 0f, true); s.Bare(1, zw, G, D, top, W, p.wall); s.Bare(3, zw, G, D, top, XH, p.wall); s.Box(wall, W - 0.15f, G, zf, W, top, zw); s.Box(band, W, G, 6.1f, W + 0.05f, top, 8.8f);
        for (int f = 0; f < up; f++)
        {   // the corridor's floor and its parapet with a painted coping; a ledge against sun and rain over the windows at the back
            float y = G + f * F; s.Box(slab1, X1, y - 0.18f, zf, W, y, zw, 0f, true); var rail = look < 3 ? f % 4 == 3 ? soft : wall : look == 3 ? (f % 2 == 0 ? wall : soft) : wall; s.Box(rail, X1, y - 0.18f, zf - 0.02f, W, y + 0.96f, zf + 0.12f); s.Box(band, X1, y + 0.96f, zf - 0.05f, W, y + 1.05f, zf + 0.15f, 0f, true); s.Box(wall, X1, y, zw - 0.12f, XH, y + 1.05f, zw, 0f, true); s.Box(slab1, XH, y + 2.46f, D, W, y + 2.55f, D + 0.62f, 0f, true);
        }
        for (int k = 0; k <= N6; k++) { float x = Mathf.Min(XH + k * U, W - 0.13f); s.Box(wall, x - 0.13f, G, zf - 0.09f, x + 0.13f, top, zf + 0.17f); }

        // ----- the tower with the lifts and the stairs -----
        s.Bare(3, zf, 0f, DT, topT, -W, look == 4 ? p.wall : p.trim); LiftWallOut(s, XS, zf, ZL, up); s.Bare(0, XS, 0f, X1, top, ZL, new Color(0.80f, 0.79f, 0.75f)); s.Front(1, ZL, G, DT, top, X1, 2, up, Op.Mid(Glaze.Louvre, (DT - ZL) * 0.5f, 0.8f, 1.1f, 1.2f, 1), p.wall, alu); s.Bare(1, ZL, 0f, DT, G, X1, p.wall); s.Front(2, -W, G, X1, top, DT, 2, up, Op.Mid(Glaze.Louvre, SlabPlan.TOWER * 0.5f, 0.9f, 1.3f, 0.9f, 1), p.trim, alu); s.Bare(2, -W, 0f, X1, G, DT, p.wall);
        s.Bare(0, -W, 0f, XS, topT, zf, look == 4 ? p.band : p.trim); foreach (float x in new[] { XS, X1 - 0.3f }) s.Box(wall, x, 0f, zf, x + 0.3f, top, zf + 0.3f); s.Box(wall, X1 - 0.3f, G, zw, X1, top, zw + 0.3f); s.Box(wall, X1 - 0.3f, G, ZL - 0.3f, X1, top, ZL);
        for (int f = 0; f < up; f++) { float y = G + f * F; s.Box(slab1, XS, y - 0.18f, zf, X1, y, ZL, 0f, true); s.Box(wall, XS, y - 0.30f, zf + 0.03f, X1, y + 1.05f, zf + 0.17f, 0f, true); s.Box(wall, X1 - 0.17f, y - 0.30f, zw, X1 - 0.03f, y + 1.05f, ZL, 0f, true); }
        s.Bare(1, zf, top, DT, topT, X1, p.trim); s.Bare(0, XS, top, X1, topT, zf, p.trim); s.Bare(2, -W, top, X1, topT, DT, p.trim); s.Box(slab1, XS, top - 0.2f, zf, X1, top, ZL, 0f, true); s.Box(slab1, -W - 0.25f, topT, zf - 0.25f, X1 + 0.25f, topT + 0.28f, DT + 0.25f, 0f, true); s.Box(band, -W - 0.02f, topT - 0.8f, zf - 0.02f, X1 + 0.02f, topT - 0.5f, DT + 0.02f);
        s.Pane(new Color(0.16f, 0.17f, 0.17f), 1, 7.2f, top + 0.7f, 9.6f, top + 1.7f, X1 + 0.02f, 0.2f); for (int k = 0; k < 8; k++) s.Box(STEEL, X1, top + 0.72f + k * 0.12f, 7.2f, X1 + 0.05f, top + 0.76f + k * 0.12f, 9.6f, 0.4f, true, true);   // louvres of the machine room
        s.Rod(STEEL, new Vector3(-14.6f, topT + 0.28f, 9f), new Vector3(-14.6f, topT + 4.2f, 9f), 0.03f, 6, 0.5f, true); for (int k = 0; k < 4; k++) s.Rod(STEEL, new Vector3(-15.2f + k * 0.1f, topT + 2.7f + k * 0.4f, 9f), new Vector3(-14f - k * 0.1f, topT + 2.7f + k * 0.4f, 9f), 0.012f, 4, 0.5f, true);

        // ----- roof, numbers, murals -----
        s.Roof(XH, zf, W, D, top, wall); s.Bare(1, 4.6f, top, 9.6f, top + 2.7f, -2f, p.wall); s.Bare(0, -7.5f, top, -2f, top + 2.7f, 4.6f, p.wall); s.Bare(2, -7.5f, top, -2f, top + 2.7f, 9.6f, p.wall); s.Bare(3, 4.6f, top, 9.6f, top + 2.7f, -7.5f, p.wall); s.Box(slab1, -7.7f, top + 2.7f, 4.4f, -1.8f, top + 2.95f, 9.8f, 0f, true);   // the water tanks' house
        for (int r = 0; r < 3; r++) for (int k = 0; k < 5; k++) { float x = 0f + k * 3.1f, z = 3.6f + r * 2.7f; Color cell = new Color(0.035f, 0.05f, 0.09f); Vector3 v0 = new Vector3(x, top + 0.45f, z), v1 = new Vector3(x, top + 0.95f, z + 1.9f), v2 = new Vector3(x + 3f, top + 0.95f, z + 1.9f), v3 = new Vector3(x + 3f, top + 0.45f, z); s.Quad(cell, v0, v1, v2, v3, 0.88f, true); s.Quad(STEEL, v3, v2, v1, v0, 0.3f, true); }
        s.Write(no, p.row, 1, 7.45f, top - 3.2f, W + 0.07f, 2.1f, D - 3f, false); s.Write(no, p.row, 3, 6.5f, topT - 5.2f, -W - 0.02f, 2.3f, 8f, false); s.Write("BLK " + no, p.row, 0, -W + 0.8f + 1.3f, G - 0.55f, zf - 0.02f, 0.42f, 4f, true, 3.6f);
        if (look == 4) Rainbow(s, 1, W, 7.45f, G + 1.2f, Mathf.Min(top - 5.4f, G + 22f)); else if (look == 1 && up > 9) Leafs(s, 1, W, 7.45f, G + 2f, p);

        // ----- the void deck -----
        s.Quad(under, new Vector3(X1, G - 0.18f, D), new Vector3(X1, G - 0.18f, zf), new Vector3(W, G - 0.18f, zf), new Vector3(W, G - 0.18f, D)); s.Box(wall, XH - 0.1f, G - 0.18f, D - 0.3f, W, G, D); s.Flat(Of(deckc, Stuff.Terrazzo), -W, 0.5f, W, D, 0.012f, 0.3f);
        foreach (float z in new[] { zf + 0.35f, 6.9f, D - 0.4f }) { s.Box(under, XH, G - 0.62f, z - 0.17f, W, G - 0.18f, z + 0.17f, 0f, true); for (int k = 0; k <= N6; k++) { float x = Mathf.Clamp(XH + k * U, XH + 0.2f, W - 0.2f); if (k == 6 && z > 6f) continue; s.Block(wall, x - 0.2f, 0f, z - 0.34f, x + 0.2f, G - 0.3f, z + 0.34f, Hard.Concrete); s.Box(Of(look % 2 == 0 ? p.band : p.trim, Stuff.Tiles, 1), x - 0.215f, 0f, z - 0.355f, x + 0.215f, 1.15f, z + 0.355f, 0.4f); } }
        // the store and switch rooms under the last flat
        s.Bare(3, 6.3f, 0f, D - 0.1f, G, W - 4.2f, p.wall); s.Bare(0, W - 4.2f, 0f, W, G, 6.3f, p.wall); s.Bare(1, 6.3f, 0f, D - 0.1f, G, W, p.wall); s.Bare(2, W - 4.2f, 0f, W, G, D - 0.1f, p.wall); s.Solid(W - 4.2f, 0f, 6.3f, W, G, D - 0.1f, Hard.Concrete); s.Leaf(new Color(0.36f, 0.42f, 0.44f), 0, W - 3f, 6.3f, 1f, 2.1f, 0.35f); s.Leaf(new Color(0.36f, 0.42f, 0.44f), 0, W - 1.4f, 6.3f, 1f, 2.1f, 0.35f);
        float t0 = XH + U * 1.5f; TableSet(s, t0, 4.4f); TableSet(s, XH + U * 3.5f, 9.4f); if (look % 2 == 0) TableSet(s, XH + U * 2.5f, 9.4f); for (int k = 0; k < 4; k++) s.Glow(XH + U * (k + 0.5f) - 0.6f, 4.3f, XH + U * (k + 0.5f) + 0.6f, 4.42f, G - 0.24f); s.Glow(-13.9f, 3.6f, -13.1f, 3.72f, G - 0.24f);
        s.Block(Dim(STEEL, 0.9f), XH + 0.6f, 0.35f, 8.6f, XH + 3.3f, 1.75f, 9.0f, Hard.Scenery, 0.45f); s.Solid(XH + 0.6f, 0f, 8.6f, XH + 3.3f, 0.35f, 9.0f);   // the letterboxes
        s.Block(new Color(0.62f, 0.10f, 0.09f), -11.9f, 0f, 7.4f, -11.0f, 1.86f, 8.2f, Hard.Scenery, 0.4f); if (look != 2) s.Block(new Color(0.12f, 0.30f, 0.52f), -11.9f, 0f, 8.4f, -11.0f, 1.86f, 9.2f, Hard.Scenery, 0.4f);                          // drinks from a machine

        // ----- solid, and the place itself -----
        var body = s.Solid(X1, G, zf, W, top, D, Hard.Concrete); s.Solid(-W, top, zf, X1, topT, DT, Hard.Concrete); var shaft = s.Solid(-W, 0f, zf, XS, top, ZL, Hard.Concrete); s.Solid(-W, 0f, ZL, X1, top, DT, Hard.Concrete); s.Solid(XS, G - 0.3f, zf, X1, top, ZL, Hard.Concrete); s.Mass(-W, 0f, W, D, top, false);
        var place = s.Add(PlaceKind.Flats, name, SlabPlan.DOORX, SlabPlan.DOORZ, -W, zf, W, D, floors, shaft, F, G); place.upper = body; SlabParts(s, p, no, floors, look, D, DT, alu); return place;
    }
    static readonly Color[] leafs = { new Color(0.40f, 0.24f, 0.15f), new Color(0.52f, 0.34f, 0.20f), new Color(0.30f, 0.17f, 0.11f), new Color(0.22f, 0.34f, 0.33f), new Color(0.74f, 0.71f, 0.64f), new Color(0.24f, 0.27f, 0.36f), new Color(0.46f, 0.28f, 0.17f) }, gates = { new Color(0.80f, 0.79f, 0.74f), new Color(0.20f, 0.24f, 0.23f), new Color(0.44f, 0.33f, 0.20f), new Color(0.30f, 0.34f, 0.38f) }, pots = cloths;

    // painted walls: a rainbow over the whole end of a block, big leaves in the estate's colours
    static void Rainbow(Site s, int face, float at, float u, float y0, float y1)
    {
        Color[] k = { new Color(0.78f, 0.22f, 0.20f), new Color(0.90f, 0.50f, 0.20f), new Color(0.93f, 0.76f, 0.30f), new Color(0.36f, 0.62f, 0.40f), new Color(0.24f, 0.50f, 0.68f), new Color(0.42f, 0.34f, 0.58f) }; float w = 0.62f, R = 3.9f; for (int i = 0; i < 6; i++) { float r1 = R - i * w * 0.62f, r0 = r1 - w * 0.62f; var c = Of(k[i], Stuff.Plaster); s.Arc(c, face, u, y1, at, 0.09f, r0, r1, 0f, 180f, 20); foreach (float e in new[] { -1f, 1f }) { float a = u + e * r0, b = u + e * r1; if (a > b) (a, b) = (b, a); s.Pane(c, face, a, y0, b, y1, at + 0.09f); } }
    }
    static void Leafs(Site s, int face, float at, float u, float y, Paint p)
    {
        for (int i = 0; i < 9; i++) { float a = (i % 2 == 0 ? 52f : 128f) + i * 3f, len = 3.1f - i * 0.12f, q = a * Mathf.Deg2Rad; Vector2 o = new Vector2(u, y + i * 1.7f), d = new Vector2(Mathf.Cos(q), Mathf.Sin(q)) * len, n = new Vector2(-d.y, d.x) * 0.20f; var k = Of(i % 3 == 0 ? p.band : i % 3 == 1 ? p.trim : Color.Lerp(p.band, p.wall, 0.45f), Stuff.Plaster); Vector3 V(Vector2 v) => new Vector3(at + 0.09f, v.y, v.x); s.Quad(k, V(o), V(o + d * 0.35f + n), V(o + d), V(o + d * 0.35f - n)); }
        s.Pane(Of(p.band, Stuff.Plaster), face, u - 0.07f, y - 2f, u + 0.07f, y + 15f, at + 0.085f);
    }

    // everything small on a block of flats: gates, plants, shoes and bicycles along the corridors, air conditioners, pipes and washing at the back, lift doors, letterboxes
    static void SlabParts(Site s, Paint p, string no, int floors, int look, float D, float DT, Color alu)
    {
        const float G = SlabPlan.G, F = GameKit.FLOOR, zf = SlabPlan.ZF, zw = SlabPlan.ZW, W = SlabPlan.W, X1 = -W + SlabPlan.TOWER, XS = -W + SlabPlan.SHAFT, XH = X1 + SlabPlan.GAP, ZL = zf + SlabPlan.LOBBY, U = SlabPlan.U; int up = floors - 1; const int BAND = 3; Color sill = new Color(0.78f, 0.77f, 0.73f);
        for (int f0 = 0; f0 < up; f0 += BAND)
        {
            int a = f0, e = Mathf.Min(up, f0 + BAND); float ya = G + a * F, ye = G + e * F;
            s.Near(XH, ya, zf, W, ye, zw, q =>
            {   // the corridor
                var r = s.Dice(a + 3); float R(float lo, float hi) => lo + (float)r.NextDouble() * (hi - lo); for (int f = a; f < e; f++)
                {
                    float y = G + f * F; q.Rod(new Color(0.70f, 0.69f, 0.65f), new Vector3(XH, y + F - 0.30f, zw - 0.07f), new Vector3(W, y + F - 0.30f, zw - 0.07f), 0.03f, 6, 0.2f); q.Rod(new Color(0.62f, 0.62f, 0.60f), new Vector3(XH, y + F - 0.24f, zw - 0.15f), new Vector3(W, y + F - 0.24f, zw - 0.15f), 0.018f, 5, 0.2f);
                    for (int k = 0; k < 6; k++)
                    {
                        float x = XH + k * U, d0 = x + SlabPlan.DOOR0, d1 = d0 + SlabPlan.DOORW, m = (d0 + d1) * 0.5f; int h = Shell.Hash(k + 3, f * 7 + 1, s.b.i * 22 + s.b.j); q.Box(new Color(0.76f, 0.76f, 0.74f), m + 0.7f, y + F - 0.26f, 2.05f, m + 1.9f, y + F - 0.2f, 2.17f, 0.2f, true); q.Glow(m + 0.74f, 2.075f, m + 1.86f, 2.145f, y + F - 0.275f);
                        // the door's frame and threshold, the gate before it, its number, the bell, the meter box
                        Color fr = new Color(0.62f, 0.61f, 0.58f); q.Box(fr, d0 - 0.06f, y, zw - 0.05f, d0, y + 2.16f, zw, 0.1f); q.Box(fr, d1, y, zw - 0.05f, d1 + 0.06f, y + 2.16f, zw, 0.1f); q.Box(fr, d0 - 0.06f, y + 2.1f, zw - 0.05f, d1 + 0.06f, y + 2.17f, zw, 0.1f, true); q.Box(new Color(0.34f, 0.32f, 0.30f), d0, y, zw - 0.16f, d1, y + 0.03f, zw, 0.2f);
                        if (h % 10 < 8) Gate(q, gates[h / 10 % 4], d0, d1, y, zw - 0.10f, h / 40 % 3); q.Write("#" + (f + 2).ToString("00") + "-" + (100 + k * 2), CityArt.WHITE, 0, d1 + 0.42f, y + 1.82f, zw - 0.02f, 0.075f, 0.62f, false, 0.5f); q.Box(WHITE, d1 + 0.18f, y + 1.32f, zw - 0.03f, d1 + 0.26f, y + 1.44f, zw, 0.3f, true); q.Box(new Color(0.60f, 0.61f, 0.60f), d0 - 0.42f, y + 1.55f, zw - 0.16f, d0 - 0.12f, y + 2.0f, zw, 0.35f, true); q.Pane(GLASS, 0, d0 - 0.36f, y + 1.72f, d0 - 0.18f, y + 1.9f, zw - 0.165f, 0.8f);
                        // mat and shoes, plants on the parapet side, a rack, a bicycle, an altar for the god of the threshold
                        q.Box(Of(cloths[h / 3 % 6] * 0.7f, Stuff.Cloth), m - 0.33f, y, zw - 0.72f, m + 0.33f, y + 0.018f, zw - 0.26f); for (int i = 0; i < h / 11 % 5; i++) Shoe(q, d1 + 0.14f + i / 2 * 0.28f + i % 2 * 0.11f, y, zw - 0.34f, h / (i + 2)); int kind = h / 13 % 9; float px = x + 2.55f;
                        if (kind < 4) { int n = 2 + h / 5 % 5; for (int i = 0; i < n; i++) q.PotPlant(px - 0.9f + i * R(0.34f, 0.42f), y, zf + 0.34f, R(0.35f, 0.95f), h + i * 5); if (kind == 0) { q.Box(WOOD, px - 1.05f, y + 1.05f, zf + 0.1f, px + 0.4f, y + 1.09f, zf + 0.34f, 0f, true); } } else if (kind == 4) Bike(q, px, y, zw - 0.35f, 90f, cloths[h % 6]); else if (kind == 5) { q.Box(new Color(0.60f, 0.10f, 0.08f), d0 - 0.40f, y + 0.02f, zw - 0.24f, d0 - 0.10f, y + 0.42f, zw, 0.35f); q.Box(GOLD, d0 - 0.37f, y + 0.08f, zw - 0.245f, d0 - 0.13f, y + 0.30f, zw - 0.24f, 0.5f); for (int i = 0; i < 3; i++) q.Rod(new Color(0.5f, 0.2f, 0.1f), new Vector3(d0 - 0.28f + i * 0.03f, y + 0.42f, zw - 0.18f), new Vector3(d0 - 0.29f + i * 0.04f, y + 0.62f, zw - 0.18f), 0.003f, 3); }
                        else if (kind == 6) { for (int i = 0; i < 3; i++) q.Box(WOOD, d1 + 0.12f, y + 0.12f + i * 0.24f, zw - 0.32f, d1 + 0.92f, y + 0.145f + i * 0.24f, zw - 0.02f, 0f, true); foreach (float u in new[] { d1 + 0.12f, d1 + 0.90f }) q.Box(WOOD, u, y, zw - 0.32f, u + 0.02f, y + 0.68f, zw - 0.02f); for (int i = 0; i < 6; i++) Shoe(q, d1 + 0.2f + i % 3 * 0.24f, y + 0.145f + i / 3 * 0.24f, zw - 0.2f, h / (i + 3)); }
                        // the window: a grille before the panes, its sill
                        float w0 = d1 + 0.42f, w1 = w0 + 1.9f; q.Box(sill, w0 - 0.08f, y + 0.88f, zw - 0.08f, w1 + 0.08f, y + 0.95f, zw, 0f, true); q.Box(sill, w0 - 0.05f, y + 2.2f, zw - 0.06f, w1 + 0.05f, y + 2.27f, zw, 0f, true); if (h / 9 % 3 > 0) { Color g = gates[h / 7 % 4]; for (int i = 0; i <= 12; i++) q.Box(g, w0 + i * 0.158f - 0.006f, y + 0.95f, zw - 0.045f, w0 + i * 0.158f + 0.006f, y + 2.2f, zw - 0.033f, 0.4f); foreach (float v in new[] { 1.2f, 1.95f }) q.Box(g, w0, y + v, zw - 0.05f, w1, y + v + 0.02f, zw - 0.03f, 0.4f, true); }
                    }
                }
            }, 48f);
            s.Near(XH, ya, D, W, ye, D + 0.6f, q =>
            {   // the back
                var r = s.Dice(a + 57); float R(float lo, float hi) => lo + (float)r.NextDouble() * (hi - lo); for (int k = 0; k < 6; k++)
                {
                    float x = XH + k * U; Color pipe = new Color(0.78f, 0.77f, 0.73f); q.Rod(pipe, new Vector3(x + 0.24f, ya, D + 0.10f), new Vector3(x + 0.24f, ye, D + 0.10f), 0.055f, 8, 0.2f); q.Rod(pipe, new Vector3(x + 1.25f, ya, D + 0.08f), new Vector3(x + 1.25f, ye, D + 0.08f), 0.04f, 7, 0.2f); for (int f = a; f < e; f++)
                    {
                        float y = G + f * F; int h = Shell.Hash(k + 31, f, s.b.i * 22 + s.b.j); q.Box(pipe, x + 0.16f, y + 0.4f, D, x + 0.32f, y + 0.44f, D + 0.17f, 0.2f, true); q.Rod(pipe, new Vector3(x + 0.24f, y + 1.1f, D + 0.1f), new Vector3(x + 0.6f, y + 1.18f, D + 0.05f), 0.035f, 6, 0.2f);
                        float w0 = x + U - 0.45f - 2.0f, w1 = x + U - 0.45f; q.Box(sill, w0 - 0.08f, y + 0.87f, D, w1 + 0.08f, y + 0.95f, D + 0.10f, 0f, true); foreach (float u in new[] { w0 - 0.06f, w1 }) q.Box(sill, u, y + 0.95f, D, u + 0.06f, y + 2.25f, D + 0.03f); if (h % 10 < 7) q.AirCon(2, x + 1.95f + h % 3 * 0.35f, y + 0.12f, D); if (h % 10 < 3) q.AirCon(2, x + 3.45f, y + 0.12f, D);
                        if (h / 10 % 4 == 0)
                        {   // washing on bamboo poles pushed out of the window
                            float px = x + 2.0f + h / 40 % 3 * 0.5f; for (int i = 0; i < 2; i++) { float u = px + i * 0.55f, len = R(2.0f, 2.5f); q.Rod(new Color(0.70f, 0.58f, 0.34f), new Vector3(u, y + 1.02f, D - 0.05f), new Vector3(u, y + 1.12f, D + len), 0.019f, 5, 0.1f); for (int c = 0; c < 4; c++) { float z = D + 0.35f + c * 0.46f, w = R(0.30f, 0.42f), l = R(0.42f, 0.85f); var kc = Of(cloths[(h + c * 5 + i) % 6], Stuff.Cloth); q.Box(kc, u - 0.024f, y + 1.06f - l, z, u - 0.012f, y + 1.10f, z + w, 0f, true); q.Box(kc, u + 0.012f, y + 1.06f - l * 0.8f, z, u + 0.024f, y + 1.10f, z + w, 0f, true); q.Box(kc, u - 0.024f, y + 1.09f, z, u + 0.024f, y + 1.115f, z + w); } }
                        }
                        else if (h / 10 % 4 == 1) { q.Box(new Color(0.74f, 0.74f, 0.71f), w0 + 0.2f, y + 0.92f, D + 0.1f, w0 + 1.3f, y + 0.95f, D + 0.42f, 0.2f, true); for (int i = 0; i < 3; i++) q.PotPlant(w0 + 0.4f + i * 0.35f, y + 0.95f, D + 0.27f, R(0.25f, 0.5f), h + i); }
                    }
                }
            }, 48f);
            s.Near(-W, ya, zf, XH, ye, ZL, q =>
            {   // the lift lobby: the doors, which storey this is, the way to the stairs, a lamp; the bridge's rails
                for (int f = a; f < e; f++)
                {
                    float y = G + f * F; LiftDoors(q, y, (f + 2).ToString()); q.Write((f + 2).ToString(), p.row, 0, X1 - 0.75f, y + 1.75f, ZL - 0.012f, 0.5f, 1.1f, false); q.Pane(Dim(new Color(0.34f, 0.40f, 0.42f), 0.55f), 0, XS + 0.2f, y, XS + 1.3f, y + 2.17f, ZL - 0.02f, 0.3f); q.Pane(new Color(0.34f, 0.40f, 0.42f), 0, XS + 0.27f, y, XS + 1.23f, y + 2.1f, ZL - 0.032f, 0.3f); q.Pane(GLASS, 0, XS + 0.95f, y + 1.2f, XS + 1.1f, y + 1.85f, ZL - 0.04f, 0.9f); q.Box(STEEL, XS + 1.08f, y + 0.95f, ZL - 0.09f, XS + 1.18f, y + 1.1f, ZL - 0.03f, 0.6f, true);
                    q.Glow(XS + 0.9f, 3.3f, XS + 1.7f, 3.42f, y + F - 0.25f); q.Box(new Color(0.76f, 0.76f, 0.74f), XS + 0.86f, y + F - 0.235f, 3.26f, XS + 1.74f, y + F - 0.19f, 3.46f); q.Box(new Color(0.66f, 0.10f, 0.08f), X1 - 0.24f, y + 1.15f, ZL - 0.16f, X1 - 0.04f, y + 1.65f, ZL - 0.02f, 0.4f, true); foreach (float z in new[] { zf + 0.06f, zw - 0.06f }) q.Rod(STEEL, new Vector3(X1, y + 1.13f, z), new Vector3(XH, y + 1.13f, z), 0.022f, 7, 0.6f);
                }
            }, 48f);
        }
        s.Near(-W, 0f, zf, W, G, D, q =>
        {   // the void deck
            LiftDoors(q, 0f, "G"); q.Pane(new Color(0.20f, 0.26f, 0.28f), 0, XS + 0.27f, 0f, XS + 1.23f, 2.1f, ZL - 0.03f, 0.3f); q.Write("STAIRS", CityArt.GREEN, 0, XS + 0.75f, 2.35f, ZL - 0.03f, 0.13f, 1f, false); q.Glow(XS + 0.9f, 3.3f, XS + 1.7f, 3.42f, G - 0.25f); q.Box(new Color(0.66f, 0.10f, 0.08f), X1 + 0.0f, 0.7f, 7.0f, X1 + 0.24f, 1.6f, 7.7f, 0.4f, true); q.Write("FIRE HOSE REEL", CityArt.WHITE, 1, 7.35f, 1.42f, X1 + 0.25f, 0.07f, 0.64f, false); q.Hoop(new Color(0.60f, 0.08f, 0.06f), 1, 7.35f, 1.06f, X1 + 0.25f, 0.03f, 0.2f, 0.035f, 14);
            // letterboxes: one door for each home, numbered
            float lx = XH + 0.64f; for (int j = 0; j < 7; j++) for (int i = 0; i < 12; i++) { float x = lx + i * 0.219f, y = 0.40f + j * 0.19f; q.Box(new Color(0.70f, 0.72f, 0.73f), x, y, 8.585f, x + 0.209f, y + 0.18f, 8.6f, 0.5f, true); q.Box(DARK, x + 0.03f, y + 0.135f, 8.582f, x + 0.18f, y + 0.15f, 8.586f, 0f); q.Box(new Color(0.42f, 0.40f, 0.36f), x + 0.165f, y + 0.055f, 8.575f, x + 0.185f, y + 0.075f, 8.586f, 0.7f); } q.Write("BLK " + no, p.row, 0, XH + 1.95f, 1.9f, 8.6f, 0.13f, 1.2f, false); q.Box(STEEL, XH + 0.5f, 1.75f, 8.5f, XH + 3.4f, 1.8f, 9.05f, 0.4f, true);
            // the notice board
            float bz = 6.9f - 0.36f, bx = XH + U * 3f; q.Box(new Color(0.42f, 0.43f, 0.44f), bx - 0.95f, 1.0f, bz - 0.09f, bx + 0.95f, 2.25f, bz, 0.5f, true); q.Pane(Of(new Color(0.24f, 0.36f, 0.28f), Stuff.Cloth), 0, bx - 0.88f, 1.07f, bx + 0.88f, 2.02f, bz - 0.095f); q.Write("NOTICES", p.row, 0, bx, 2.13f, bz - 0.10f, 0.1f, 1.7f, false); var rn = s.Dice(9); for (int i = 0; i < 9; i++) { float x = bx - 0.72f + i % 5 * 0.34f, y = 1.14f + i / 5 * 0.42f, w = 0.21f + (float)rn.NextDouble() * 0.07f; q.Turned(i % 4 == 1 ? new Color(0.90f, 0.80f, 0.36f) : i % 4 == 3 ? new Color(0.62f, 0.78f, 0.86f) : WHITE, x, y, bz - 0.099f, w, w * 1.35f, 0.002f, 0f, 0f, true, (float)rn.NextDouble() * 5f - 2.5f); for (int l = 0; l < 4; l++) q.Pane(new Color(0.3f, 0.3f, 0.3f), 0, x - w * 0.35f, y + 0.06f + l * 0.05f, x + w * 0.25f, y + 0.07f + l * 0.05f, bz - 0.104f); }
            foreach (var (z, c, on) in new[] { (7.4f, new Color(0.62f, 0.10f, 0.09f), true), (8.4f, new Color(0.12f, 0.30f, 0.52f), look != 2) }) if (on) Vending(q, -11.0f, z, c); q.Leaf(STEEL, 0, W - 3f, 6.29f, 1f, 2.1f, 0.4f); foreach (float x in new[] { W - 3f, W - 1.4f }) { for (int i = 0; i < 6; i++) q.Box(new Color(0.24f, 0.28f, 0.30f), x - 0.3f, 0.3f + i * 0.07f, 6.24f, x + 0.3f, 0.325f + i * 0.07f, 6.27f, 0.3f, true); q.Box(STEEL, x + 0.34f, 0.98f, 6.2f, x + 0.42f, 1.1f, 6.27f, 0.6f, true); } q.Write("SWITCH ROOM", CityArt.YELLOW, 0, W - 1.4f, 1.72f, 6.262f, 0.055f, 0.8f, false); q.Write("NO CYCLING OR FOOTBALL", CityArt.WHITE, 0, XH + U * 5f, 2.55f, 6.55f, 0.1f, 2.2f, false);
            // bicycles at the rack by the pillars, pipes under the ceiling
            for (int i = 0; i < 5; i++) { float x = XH + U * 4.25f + i * 0.55f; if (i % 3 != 1 || look > 2) Bike(q, x, 0f, D - 1.6f, 4f + i, cloths[(i * 2 + look) % 6]); q.Rod(STEEL, new Vector3(x + 0.22f, 0f, D - 1.1f), new Vector3(x + 0.22f, 0.75f, D - 1.1f), 0.022f, 6, 0.6f); q.Rod(STEEL, new Vector3(x + 0.22f, 0f, D - 1.7f), new Vector3(x + 0.22f, 0.75f, D - 1.7f), 0.022f, 6, 0.6f); q.Rod(STEEL, new Vector3(x + 0.22f, 0.75f, D - 1.1f), new Vector3(x + 0.22f, 0.75f, D - 1.7f), 0.022f, 6, 0.6f); }
            q.Rod(new Color(0.62f, 0.12f, 0.10f), new Vector3(X1 + 0.1f, G - 0.36f, 5.2f), new Vector3(W - 0.1f, G - 0.36f, 5.2f), 0.05f, 8, 0.3f); q.Rod(new Color(0.72f, 0.71f, 0.68f), new Vector3(XH, G - 0.32f, 10.2f), new Vector3(W - 0.1f, G - 0.32f, 10.2f), 0.075f, 8, 0.2f); for (int k = 0; k < 6; k++) { float x = XH + U * (k + 0.24f); q.Rod(new Color(0.78f, 0.77f, 0.73f), new Vector3(x - 0.8f, 0f, D + 0.1f), new Vector3(x - 0.8f, G, D + 0.1f), 0.055f, 8, 0.2f); }
        }, 45f);
    }
    // the wall between lobby and shafts, open where the lifts' doors are, and in the openings the closed doors: those of the lift that runs are left out while its cabin stands behind them (OpenDoor)
    static void LiftWallOut(Site s, float at, float z0, float z1, int up)
    {
        const float h = SlabPlan.LIFTW * 0.5f; Color wall = new Color(0.80f, 0.79f, 0.75f), steel = new Color(0.64f, 0.65f, 0.66f); float top = SlabPlan.G + up * GameKit.FLOOR; s.Bare(1, z0, 0f, SlabPlan.LIFT2 - h, top, at, wall); s.Bare(1, SlabPlan.LIFT2 + h, 0f, SlabPlan.LIFT1 - h, top, at, wall); s.Bare(1, SlabPlan.LIFT1 + h, 0f, z1, top, at, wall);
        for (int f = 0; f <= up; f++) { float y = f == 0 ? 0f : SlabPlan.G + (f - 1) * GameKit.FLOOR, y1 = SlabPlan.G + f * GameKit.FLOOR; foreach (float z in new[] { SlabPlan.LIFT1, SlabPlan.LIFT2 }) { s.Front(1, z - h, y, z + h, y + 2.1f, at, 1, 1, Op.At(Glaze.Door, 0f, SlabPlan.LIFTW, 0f, 2.1f, 2), wall, steel); s.Bare(1, z - h, y + 2.1f, z + h, y1, at, wall); } }
    }
    // the doors of the two lifts in the tower, facing the lobby: frame, what storey the cabin is at, the buttons
    static void LiftDoors(Site q, float y, string storey)
    {
        const float XS = -SlabPlan.W + SlabPlan.SHAFT; foreach (float z in new[] { SlabPlan.LIFT1, SlabPlan.LIFT2 })
        {
            Color fr = new Color(0.50f, 0.51f, 0.52f); q.Proud(fr, 1, z - 0.56f, y, z - 0.46f, y + 2.2f, XS, 0f, 0.05f, 0.6f, false); q.Proud(fr, 1, z + 0.46f, y, z + 0.56f, y + 2.2f, XS, 0f, 0.05f, 0.6f, false); q.Proud(fr, 1, z - 0.56f, y + 2.1f, z + 0.56f, y + 2.22f, XS, 0f, 0.05f, 0.6f);
            q.Proud(DARK, 1, z - 0.2f, y + 2.28f, z + 0.2f, y + 2.46f, XS, 0f, 0.03f, 0.6f); q.Write(storey, CityArt.YELLOW, 1, z, y + 2.37f, XS + 0.035f, 0.1f, 0.3f);
        }
        float b = (SlabPlan.LIFT1 + SlabPlan.LIFT2) * 0.5f; q.Proud(new Color(0.60f, 0.61f, 0.62f), 1, b - 0.09f, y + 0.92f, b + 0.09f, y + 1.32f, XS, 0f, 0.02f, 0.65f); foreach (float v in new[] { 1.05f, 1.19f }) q.Disc(new Color(0.92f, 0.62f, 0.20f), 1, b, y + v, XS, 0.024f, 0.026f, 10, 0.5f);
    }
    // a gate of flat and round bars before a front door
    static void Gate(Site q, Color g, float x0, float x1, float y, float z, int kind)
    {
        void Bar(float a, float b0, float c0, float d0) => q.Box(g, a, b0, z - 0.012f, c0, d0, z + 0.012f, 0.45f, true); Bar(x0 + 0.01f, y + 0.03f, x0 + 0.05f, y + 2.09f); Bar(x1 - 0.05f, y + 0.03f, x1 - 0.01f, y + 2.09f); Bar(x0, y + 0.03f, x1, y + 0.08f); Bar(x0, y + 2.04f, x1, y + 2.09f); Bar(x0, y + 0.92f, x1, y + 1.06f); q.Box(DARK, x1 - 0.13f, y + 0.95f, z - 0.03f, x1 - 0.06f, y + 1.03f, z + 0.01f, 0.5f);
        int n = kind == 0 ? 9 : kind == 1 ? 6 : 7; for (int i = 1; i < n; i++) { float x = Mathf.Lerp(x0 + 0.03f, x1 - 0.03f, i / (float)n); q.Box(g, x - 0.007f, y + 0.08f, z - 0.007f, x + 0.007f, y + 2.04f, z + 0.007f, 0.45f); } if (kind == 1) for (int i = 0; i < 9; i++) if (i != 4) Bar(x0 + 0.04f, y + 0.18f + i * 0.21f, x1 - 0.04f, y + 0.195f + i * 0.21f); if (kind == 2) foreach (float v in new[] { 0.5f, 1.55f }) { float m = (x0 + x1) * 0.5f; q.Hoop(g, 0, m, y + v, z, 0f, 0.22f, 0.008f, 12); q.Hoop(g, 0, m, y + v, z, 0f, 0.11f, 0.008f, 10); }
    }
    static void Shoe(Site q, float x, float y, float z, int h) { Color c = (h % 5) switch { 0 => new Color(0.10f, 0.10f, 0.11f), 1 => new Color(0.75f, 0.74f, 0.70f), 2 => new Color(0.36f, 0.22f, 0.13f), 3 => new Color(0.20f, 0.30f, 0.50f), _ => new Color(0.62f, 0.20f, 0.18f) }; q.Ball(c, x, y + 0.032f, z, 0.045f, 0.032f, 0.125f, 6, 0.2f); if (h % 3 > 0) q.Ball(Dim(c, 0.8f), x, y + 0.055f, z + 0.05f, 0.04f, 0.045f, 0.065f, 6, 0.1f); }
    // a bicycle leaning a little; yaw 0: it stands along z
    static void Bike(Site q, float x, float y, float z, float yaw, Color c)
    {
        var turn = Quaternion.Euler(0f, yaw, -7f); Vector3 V(float a, float h) => new Vector3(x, y, z) + turn * new Vector3(0f, h, a); Color rubber = new Color(0.08f, 0.08f, 0.08f); const float R = 0.32f; foreach (float w in new[] { -0.52f, 0.52f }) { for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7f, b = (i + 1) * Mathf.PI / 7f; q.Rod(rubber, V(w + Mathf.Cos(a) * R, R + Mathf.Sin(a) * R), V(w + Mathf.Cos(b) * R, R + Mathf.Sin(b) * R), 0.017f, 5, 0.1f); if (i % 2 == 0) q.Rod(STEEL, V(w, R), V(w + Mathf.Cos(a) * R, R + Mathf.Sin(a) * R), 0.002f, 3, 0.6f); } q.Rod(STEEL, V(w, R) + turn * Vector3.left * 0.05f, V(w, R) + turn * Vector3.right * 0.05f, 0.02f, 6, 0.6f); }
        Vector3 crank = V(-0.05f, 0.28f), seat = V(-0.22f, 0.78f), head = V(0.36f, 0.80f), rear = V(-0.52f, R), front = V(0.52f, R); foreach (var (a, b, r) in new[] { (crank, seat, 0.017f), (crank, head, 0.019f), (seat, head, 0.016f), (crank, rear, 0.012f), (seat, rear, 0.011f), (head, front, 0.014f), (head, V(0.33f, 0.98f), 0.015f), (seat, V(-0.245f, 0.90f), 0.014f) }) q.Rod(c, a, b, r, 6, 0.5f); q.Rod(DARK, V(0.33f, 0.98f) + turn * Vector3.left * 0.27f, V(0.33f, 0.98f) + turn * Vector3.right * 0.27f, 0.014f, 6, 0.3f); Vector3 st = V(-0.25f, 0.92f); q.Ball(DARK, st.x, st.y, st.z, yaw > 45f ? 0.13f : 0.07f, 0.035f, yaw > 45f ? 0.07f : 0.13f, 8, 0.2f); q.Hoop(STEEL, 1, z, y, x, 0f, 0f, 0f, 3);
        q.Rod(STEEL, crank + turn * Vector3.left * 0.03f, crank + turn * Vector3.right * 0.06f, 0.085f, 12, 0.6f); if (yaw < 45f) { q.Box(new Color(0.45f, 0.46f, 0.47f), x - 0.16f, y + 0.72f, z + 0.50f, x + 0.16f, y + 0.94f, z + 0.76f, 0.4f, true); }
    }
    // the front of a drinks machine, looking to the right
    static void Vending(Site q, float at, float z, Color c)
    {
        q.Pane(DARK, 1, z + 0.06f, 0.78f, z + 0.58f, 1.74f, at + 0.01f, 0.5f); q.Lit(CityArt.WHITE, 1, z + 0.05f, 1.55f, z + 0.59f, 1.80f, at + 0.012f); for (int r = 0; r < 4; r++) { q.Proud(new Color(0.75f, 0.76f, 0.76f), 1, z + 0.07f, 0.80f + r * 0.185f, z + 0.57f, 0.81f + r * 0.185f, at, 0.0f, 0.03f, 0.3f); for (int i = 0; i < 6; i++) q.Rod(cloths[(r * 2 + i) % 6], q.On(1, z + 0.11f + i * 0.082f, 0.81f + r * 0.185f, at, 0.025f), q.On(1, z + 0.11f + i * 0.082f, 0.935f + r * 0.185f, at, 0.025f), 0.028f, 7, 0.5f); }
        q.Proud(new Color(0.70f, 0.71f, 0.72f), 1, z + 0.62f, 0.85f, z + 0.75f, 1.5f, at, 0f, 0.02f, 0.5f); q.Pane(DARK, 1, z + 0.64f, 1.36f, z + 0.73f, 1.44f, at + 0.024f, 0.6f); q.Pane(DARK, 1, z + 0.655f, 1.0f, z + 0.665f, 1.06f, at + 0.024f); q.Proud(Dim(c, 0.6f), 1, z + 0.1f, 0.25f, z + 0.55f, 0.48f, at, 0f, 0.02f, 0.3f); q.Pane(DARK, 1, z + 0.12f, 0.27f, z + 0.53f, 0.44f, at + 0.022f, 0.3f); q.Glow(at - 0.1f, z + 0.1f, at + 0.05f, z + 0.55f, 1.80f);
    }
    static void TableSet(Site s, float x, float z)
    {   // a round table and four stools of cast terrazzo, a chess board let into the top
        Color stone = Of(new Color(0.66f, 0.63f, 0.57f), Stuff.Terrazzo), foot = Of(new Color(0.55f, 0.54f, 0.51f), Stuff.Raw); s.Cyl(foot, x, 0f, z, x, 0.05f, z, 0.27f, 0.25f, 14, 0f, true, true); s.Cyl(foot, x, 0.05f, z, x, 0.68f, z, 0.17f, 0.12f, 12, 0f, false, true); s.Cyl(stone, x, 0.68f, z, x, 0.70f, z, 0.42f, 0.46f, 20, 0.4f, true, true); s.Cyl(stone, x, 0.70f, z, x, 0.76f, z, 0.46f, 0.455f, 20, 0.4f, true, true); s.Solid(x - 0.4f, 0f, z - 0.4f, x + 0.4f, 0.76f, z + 0.4f);
        s.Near(x - 0.5f, 0f, z - 0.5f, x + 0.5f, 0.8f, z + 0.5f, q => { for (int i = 0; i < 8; i++) for (int k = 0; k < 8; k++) { float a = x - 0.2f + i * 0.05f, b = z - 0.2f + k * 0.05f; q.Quad((i + k) % 2 == 0 ? new Color(0.12f, 0.12f, 0.12f) : new Color(0.80f, 0.77f, 0.70f), new Vector3(a, 0.762f, b), new Vector3(a, 0.762f, b + 0.05f), new Vector3(a + 0.05f, 0.762f, b + 0.05f), new Vector3(a + 0.05f, 0.762f, b), 0.4f); } }, 14f);
        for (int k = 0; k < 4; k++) { float q = x + (k == 0 ? 0.85f : k == 1 ? -0.85f : 0f), r = z + (k == 2 ? 0.85f : k == 3 ? -0.85f : 0f); s.Cyl(foot, q, 0f, r, q, 0.38f, r, 0.15f, 0.13f, 10, 0f, false, true); s.Cyl(stone, q, 0.38f, r, q, 0.44f, r, 0.19f, 0.185f, 14, 0.35f, true, true); s.Solid(q - 0.16f, 0f, r - 0.16f, q + 0.16f, 0.44f, r + 0.16f); Vector3 seat = s.P(q, 0.44f, r), face = s.P(x, 0.44f, z) - seat; Peds.AddSeat(seat, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, true); }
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
    // a multi-storey car park: open decks of bare concrete behind parapets, green growing down from them, cars standing at the edge
    static void CarParkDecks(Site s)
    {
        float w = s.w * 0.5f, d = s.d; var p = s.b.area.paint ?? Areas[5].paint; const int L = 5; const float F = 2.9f; Color raw = CONCRETE, wall = Of(p.wall, Stuff.Plaster), band = Of(p.band, Stuff.Plaster), dim = Of(new Color(0.30f, 0.30f, 0.29f), Stuff.Raw);
        s.Bare(0, -w + 6f, 0f, w - 5f, L * F, d * 0.5f - 0.4f, new Color(0.34f, 0.34f, 0.33f)); s.Bare(2, -w + 1f, 0f, w - 1f, L * F, d * 0.5f + 0.4f, new Color(0.34f, 0.34f, 0.33f)); s.Bare(3, d * 0.5f - 0.4f, 0f, d * 0.5f + 0.4f, L * F, -w + 6f, new Color(0.34f, 0.34f, 0.33f));   // the ramp's core in the middle: what one sees between the decks
        for (int f = 0; f <= L; f++)
        {
            float y = f * F; if (f == 0) { s.Flat(dim, -w, 0.3f, w, d, 0.013f); continue; } s.Box(raw, -w, y - 0.32f, 0f, w, y, d, 0f, true); var rail = f % 2 == 0 ? band : wall; foreach (int e in new[] { 0, 1, 2, 3 }) { float a = e % 2 == 0 ? -w : 0.16f, b = e % 2 == 0 ? w : d - 0.16f, at = e == 0 ? 0f : e == 1 ? w : e == 2 ? d : -w; s.Proud(rail, e, a, y - 0.32f, b, y + 0.92f, at, -0.16f, 0.02f); s.Proud(wall, e, a, y + 0.92f, b, y + 0.98f, at, -0.2f, 0.06f); }
            for (int k = 0; k < 7; k++) { float x = -w + 2.4f + k * 4.2f + (f * 3 + k * 5) % 3 * 0.7f; if (x > w - 6.2f) continue; if ((f * 7 + k * 3) % 5 < 3) City.Place(s.o.t, "covered_car", s.P(x, y, 2.9f), Mathf.Atan2(s.inw.x, s.inw.z) * Mathf.Rad2Deg, 1f, 0.02f); }
            for (int k = 0; k < 4; k++) s.Glow(-w + 5f + k * 7f, 3.4f, -w + 6.2f + k * 7f, 3.52f, y - 0.40f);
        }
        for (int k = 0; k <= 6; k++) { float x = Mathf.Min(-w + k * (2f * w - 0.45f) / 6f, w - 0.45f); foreach (float z in new[] { 0.1f, d - 0.7f }) { s.Box(raw, x, 0f, z, x + 0.45f, L * F, z + 0.6f); s.Solid(x, 0f, z, x + 0.45f, F, z + 0.6f, Hard.Concrete); s.Box(YELLOW, x - 0.006f, 0f, z - 0.006f, x + 0.456f, 0.9f, z + 0.606f); s.Box(DARK, x - 0.008f, 0.3f, z - 0.008f, x + 0.458f, 0.6f, z + 0.608f); } }
        foreach (int e in new[] { 0, 2 }) for (int f = 2; f <= L; f += 1) if ((f + e) % 2 == 0) s.Proud(HEDGE, e, -w + 1.5f, f * F - 0.55f - 0.2f * (f % 3), w - 7f, f * F + 1.02f, e == 0 ? 0f : d, 0.05f, 0.30f);   // planters
        // the stair and lift tower, the way in with its barriers
        s.Fronts(w - 5f, 0f, -0.3f, w, L * F + 3.4f, 4f, 2.5f, F, c => Op.Mid(Glaze.Louvre, c, 0.9f, 1.1f, 1.0f, 1), p.trim, STEEL); s.Flat(ROOF, w - 5f, -0.3f, w, 4f, L * F + 3.4f); s.Box(wall, w - 5.15f, L * F + 3.4f, -0.45f, w + 0.15f, L * F + 3.65f, 4.15f, 0f, true); s.Pane(p.wall, 0, w - 3.4f, 0f, w - 1.6f, 2.6f, -0.31f); s.Leaf(p.door, 0, w - 2.5f, -0.32f);
        s.Box(band, -4.6f, 2.45f, -0.35f, 4.6f, 3.25f, 0.02f, 0f, true); s.Write("CAR PARK " + (s.b.area.firstNo + s.b.i % 9), p.row, 0, 0f, 2.86f, -0.37f, 0.40f, 8f); s.Drive(-3.4f, 3.4f); s.Block(PALE, -0.35f, 0f, 0.4f, 0.35f, 0.14f, 5f); s.Block(YELLOW, -0.18f, 0.14f, 1f, 0.18f, 1.15f, 1.4f, Hard.Scenery, 0.3f);
        s.Near(-4.6f, 0f, -0.4f, 4.6f, 3.4f, 5f, q =>
        {   // barriers, the height bar on its chains, the card reader, a board with free lots
            foreach (float e in new[] { -1f, 1f }) { for (int k = 0; k < 6; k++) q.Rod(k % 2 == 0 ? WHITE : RED, new Vector3(e * (0.25f + k * 0.48f), 0.98f, 1.2f), new Vector3(e * (0.25f + (k + 1) * 0.48f), 0.98f, 1.2f), 0.035f, 8, 0.3f); q.Box(YELLOW, e < 0 ? -3.4f : 0.5f, 2.18f, -0.62f, e < 0 ? -0.5f : 3.4f, 2.28f, -0.56f, 0.3f, true); foreach (float x in new[] { 0.8f, 3.1f }) q.Rod(STEEL, new Vector3(e * x, 2.28f, -0.59f), new Vector3(e * x, 2.48f, -0.34f), 0.01f, 4); q.Write("MAX 2.1 M", CityArt.YELLOW, 0, e * 1.95f, 2.23f, -0.63f, 0.075f, 1.2f, false); }
            q.Box(DARK, -0.13f, 0.75f, 0.985f, 0.13f, 1.05f, 1.0f, 0.5f); q.Write("LOTS 47", CityArt.GREEN, 0, 3.9f, 2.0f, -0.36f, 0.16f, 1.1f);
        }, 45f);
        s.Solid(-w + 6f, 0f, 5.2f, w - 5f, F, d - 5.2f, Hard.Concrete); s.Solid(-w, 0f, 0.7f, -w + 0.4f, F, d - 0.7f, Hard.Concrete); s.Solid(w - 0.4f, 0f, 4f, w, F, d - 0.7f, Hard.Concrete); s.Solid(-w, F - 0.32f, 0f, w, L * F + 0.95f, d, Hard.Concrete); s.Solid(w - 5f, 0f, -0.3f, w, L * F, 4f, Hard.Concrete); s.Mass(-w, 0f, w, d, L * F, false);
    }

    // ---------- condominiums ----------
    static readonly string[] condoA = { "Lantana", "Casuarina", "Seraya", "Lagoon", "Marina", "Oleander", "Coral", "Palm", "Tidewater", "Kestrel", "Bougainvillea", "Sandbar", "Lily", "Pearl", "Banyan", "Monsoon", "Jasmine", "Heron", "Sundial", "Lantern" }, condoB = { "Court", "Heights", "Park", "Residences", "Terrace", "Gardens", "Place", "Vista", "Crest" };
    // a tower with balconies behind a hedge: lobby, pool, a guard at the gate
    static void Condo(Site s)
    {
        float w = s.w * 0.5f, d = s.d; bool full = d > 20f; string name = Unique(condoA[(s.b.i * 7 + s.b.j * 11) % condoA.Length] + " " + condoB[(s.b.i * 4 + s.b.j * 7) % condoB.Length], s); int floors = full ? GameKit.Ri(18, 31) : GameKit.Ri(10, 17); const float F = GameKit.FLOOR, G = 4.2f; float top = G + (floors - 1) * F; int up = floors - 1, look = (s.b.i * 5 + s.b.j * 3) % 4;
        const float x0 = -11f, x1 = 7f; float z0 = full ? 10f : 2.6f, z1 = full ? 24f : d - 0.6f; Color wall = new[] { new Color(0.86f, 0.85f, 0.82f), new Color(0.80f, 0.76f, 0.70f), new Color(0.72f, 0.74f, 0.76f), new Color(0.84f, 0.80f, 0.73f) }[look], rib = new[] { new Color(0.36f, 0.30f, 0.26f), new Color(0.24f, 0.30f, 0.34f), new Color(0.58f, 0.50f, 0.40f), new Color(0.44f, 0.24f, 0.18f) }[(s.b.i * 2 + s.b.j) % 4], alu = look % 2 == 0 ? new Color(0.16f, 0.17f, 0.18f) : new Color(0.62f, 0.63f, 0.64f); var tint = look == 1 ? Glass.Blue : look == 3 ? Glass.Bronze : Glass.Clear; Color pw = Of(wall, Stuff.Plaster), pr = Of(rib, look == 0 ? Stuff.Boards : Stuff.Tiles, look == 0 ? 1 : 6);
        // the walls: two stacks of balconies on each side, a strip with the lift lobbies' windows between them
        foreach (int e in new[] { 0, 2 })
        {
            float at = e == 0 ? z0 : z1; bool bal = e == 0 || full; foreach (float a in new[] { x0 + 1.6f, x1 - 7.4f }) s.Front(e, a, G, a + 5.8f, top, at, 1, up, bal ? Op.At(Glaze.Balcony, 0.3f, 5.2f, 0.02f, 2.45f, 4, tint) : Op.At(Glaze.Home, 0.6f, 4.6f, 0.5f, 2.0f, 4, tint), wall, alu); s.Front(e, x0 + 7.4f, G, x1 - 7.4f, top, at, 1, up, Op.At(Glaze.Home, 0.7f, 1.8f, 0.6f, 1.9f, 2, tint), wall, alu); s.Bare(e, x0, G, x0 + 1.6f, top, at, wall); s.Bare(e, x1 - 1.6f, G, x1, top, at, wall);
        }
        foreach (int e in new[] { 1, 3 }) { float at = e == 1 ? x1 : x0; s.Front(e, z0, G, z1, top, at, 4, up, Op.Mid(Glaze.Home, (z1 - z0) / 4f, 1.7f, 0.5f, 1.9f, 2, tint), wall, alu); s.Proud(pr, e, (z0 + z1) * 0.5f - 0.9f, 0f, (z0 + z1) * 0.5f + 0.9f, top + 2.2f, at, 0f, 0.35f); }
        foreach (float x in new[] { x0 - 0.3f, x1 - 0.5f }) s.Box(pr, x, 0f, z0 - 0.3f, x + 0.8f, top + 1.6f, z0 + 0.5f); foreach (float x in new[] { x0 - 0.3f, x1 - 0.5f }) s.Box(pr, x, 0f, z1 - 0.5f, x + 0.8f, top + 1.6f, z1 + 0.3f);
        Color rail = look == 1 ? new Color(0.34f, 0.46f, 0.52f) : new Color(0.36f, 0.42f, 0.42f); for (int f = 1; f < floors; f++)
        {   // balconies: a slab with a drip edge, a glass front in steel shoes
            float y = G + (f - 1) * F; bool deep = look == 3 && f % 2 == 0; for (int e = 0; e < (full ? 2 : 1); e++) for (int k = 0; k < 2; k++)
            {
                float a = k == 0 ? x0 + 1.6f : x1 - 7.4f, c = a + 5.8f, dz = deep ? 1.2f : 1.7f, near = e == 0 ? z0 - dz : z1, far = e == 0 ? z0 : z1 + dz; s.Box(pw, a, y - 0.2f, near, c, y + 0.03f, far, 0f, true); float g = e == 0 ? near + 0.06f : far - 0.06f;
                if (look == 2 && (f + k) % 3 == 0) { s.Box(pw, a, y + 0.03f, e == 0 ? near : far - 0.1f, c, y + 1.02f, e == 0 ? near + 0.1f : far); continue; } foreach (int q in new[] { 0, 2 }) s.Pane(rail, q, a, y + 0.08f, c, y + 1.08f, g, 0.92f); foreach (int q in new[] { 1, 3 }) foreach (float u in new[] { a + 0.05f, c - 0.05f }) s.Pane(rail, q, Mathf.Min(near, far) + 0.06f, y + 0.08f, Mathf.Max(near, far) - 0.06f, y + 1.08f, u, 0.92f);
            }
        }
        const int BAND = 3; for (int f0 = 1; f0 < floors; f0 += BAND) for (int e = 0; e < (full ? 2 : 1); e++)
        {
            int a0 = f0, a1 = Mathf.Min(floors, f0 + BAND), side = e; s.Near(x0, G + (a0 - 1) * F, e == 0 ? z0 - 1.8f : z1, x1, G + (a1 - 1) * F, e == 0 ? z0 : z1 + 1.8f, q =>
            {   // handrails, chairs and plants, the compressors on their ledge, lamps
                for (int f = a0; f < a1; f++) for (int k = 0; k < 2; k++)
                {
                    float y = G + (f - 1) * F, a = k == 0 ? x0 + 1.6f : x1 - 7.4f, c = a + 5.8f, dz = look == 3 && f % 2 == 0 ? 1.2f : 1.7f, sg = side == 0 ? -1f : 1f, wz = side == 0 ? z0 : z1, g = wz + sg * (dz - 0.06f); int h = Shell.Hash(s.b.i * 22 + s.b.j, f * 2 + k, side + 91); q.Rod(STEEL, new Vector3(a, y + 1.11f, g), new Vector3(c, y + 1.11f, g), 0.024f, 8, 0.7f); foreach (float u in new[] { a + 0.05f, c - 0.05f }) q.Rod(STEEL, new Vector3(u, y + 1.11f, g), new Vector3(u, y + 1.11f, wz), 0.024f, 8, 0.7f); for (int i = 0; i <= 4; i++) q.Box(STEEL, a + 0.03f + i * 1.43f, y + 0.03f, g - 0.03f, a + 0.07f + i * 1.43f, y + 1.1f, g + 0.03f, 0.6f);
                    q.Glow(a + 2.6f, wz + sg * 0.75f - 0.1f, a + 2.9f, wz + sg * 0.75f + 0.1f, y + F - 0.26f); if (h % 3 > 0) for (int i = 0; i < 1 + h / 5 % 4; i++) q.PotPlant(a + 0.45f + i * 0.45f, y + 0.03f, wz + sg * (dz - 0.4f), 0.5f + h % 7 * 0.1f, h + i); if (h % 4 == 1) { float t = c - 1.6f; q.Cyl(DARK, t, y + 0.03f, wz + sg * 0.8f, t, y + 0.7f, wz + sg * 0.8f, 0.03f, 0.03f, 6, 0.4f); q.Cyl(WHITE, t, y + 0.7f, wz + sg * 0.8f, t, y + 0.73f, wz + sg * 0.8f, 0.32f, 0.32f, 16, 0.4f); foreach (float u in new[] { -0.6f, 0.6f }) { q.Box(new Color(0.30f, 0.27f, 0.23f), t + u - 0.22f, y + 0.40f, wz + sg * 0.8f - 0.22f, t + u + 0.22f, y + 0.45f, wz + sg * 0.8f + 0.22f, 0.1f, true); q.Box(new Color(0.30f, 0.27f, 0.23f), t + u * 1.36f - 0.02f, y + 0.4f, wz + sg * 0.8f - 0.22f, t + u * 1.36f + 0.02f, y + 0.85f, wz + sg * 0.8f + 0.22f, 0.1f, true); foreach (float v in new[] { -0.18f, 0.18f }) foreach (float v2 in new[] { -0.18f, 0.18f }) q.Rod(DARK, new Vector3(t + u + v, y + 0.03f, wz + sg * 0.8f + v2), new Vector3(t + u + v, y + 0.4f, wz + sg * 0.8f + v2), 0.012f, 5, 0.4f); } }
                    if (h % 5 == 2) { q.Rod(STEEL, new Vector3(a + 0.6f, y + 1.9f, wz + sg * 0.9f), new Vector3(a + 2.8f, y + 1.9f, wz + sg * 0.9f), 0.012f, 5); for (int i = 0; i < 4; i++) q.Box(Of(cloths[(h + i) % 6], Stuff.Cloth), a + 0.7f + i * 0.52f, y + 1.25f + h * (i + 1) % 5 * 0.08f, wz + sg * 0.9f - 0.012f, a + 1.12f + i * 0.52f, y + 1.9f, wz + sg * 0.9f + 0.012f, 0f, true); }
                }
                for (int f = a0; f < a1; f++) { float y = G + (f - 1) * F, wz = side == 0 ? z0 : z1; int fc = side == 0 ? 0 : 2; q.Proud(pw, fc, x0 + 8.0f, y - 0.1f, x1 - 8.0f, y - 0.02f, wz, 0f, 0.55f); q.AirCon(fc, -2.6f, y, wz); q.AirCon(fc, -1.5f, y, wz); for (int i = 0; i < 7; i++) q.Proud(Dim(rib, 1.1f), fc, x0 + 7.9f, y + 0.02f + i * 0.09f, x1 - 7.9f, y + 0.055f + i * 0.09f, wz, 0.52f, 0.55f, 0.2f); q.Proud(pw, fc, x0 + 8.0f, y + 0.52f, x1 - 8f, y + 0.6f, wz, 0f, 0.1f); }
            }, 48f);
        }
        // the crown: a frame of beams over the roof garden, tanks and lift house
        s.Roof(x0, z0, x1, z1, top, wall, 0, 1.4f); s.Fronts(-5f, top, z0 + 3f, 1f, top + 4.4f, z1 - 3f, 3f, 4.4f, c => Op.Mid(Glaze.Louvre, c, 1.2f, 1.6f, 1.2f, 1), wall, alu); s.Box(pw, -5.4f, top + 4.4f, z0 + 2.6f, 1.4f, top + 4.7f, z1 - 2.6f, 0f, true); if (look != 1) { foreach (float x in new[] { x0, x1 - 0.5f }) foreach (float z in new[] { z0, z1 - 0.5f }) s.Box(pw, x, top + 1.4f, z, x + 0.5f, top + 4.6f, z + 0.5f); s.Box(pw, x0, top + 4.6f, z0, x1, top + 5.2f, z0 + 0.5f, 0f, true); s.Box(pw, x0, top + 4.6f, z1 - 0.5f, x1, top + 5.2f, z1, 0f, true); s.Box(pw, x0, top + 4.6f, z0, x0 + 0.5f, top + 5.2f, z1, 0f, true); s.Box(pw, x1 - 0.5f, top + 4.6f, z0, x1, top + 5.2f, z1, 0f, true); for (int k = 0; k < 6; k++) s.Box(pr, x0 + 2f + k * 2.6f, top + 5.2f, z0, x0 + 2.2f + k * 2.6f, top + 5.5f, z1, 0f, true, true); } else { s.Quad(pr, new Vector3(x0, top + 1.4f, z0), new Vector3(x0, top + 5.6f, z0 + 0.3f), new Vector3(x1, top + 8.6f, z0 + 0.3f), new Vector3(x1, top + 1.4f, z0)); s.Quad(pr, new Vector3(x1, top + 1.4f, z0 + 0.35f), new Vector3(x1, top + 8.6f, z0 + 0.35f), new Vector3(x0, top + 5.6f, z0 + 0.35f), new Vector3(x0, top + 1.4f, z0 + 0.35f)); }
        // the lobby: glass from floor to ceiling, a porch on round columns
        Color stone = new Color(0.50f, 0.46f, 0.40f); s.Fronts(x0 + 0.6f, 0f, z0, x1 - 0.6f, G, z1, 4.2f, G, c => Op.Mid(Glaze.Home, c, 2.2f, 1.1f, 1.8f, 3, tint), stone, alu, Skin.Stone, 14); s.Front(0, x0 + 0.6f, 0f, x1 - 0.6f, G, z0, 1, 1, Op.At(Glaze.Lobby, 0.5f, x1 - x0 - 2.2f, 0.12f, 3.2f, 9), stone, alu, Skin.Stone); s.Door(0, -2f, z0, 3f, 2.7f, DARK); s.Box(pw, -5.4f, 3.36f, z0 - 2.6f, 1.4f, 3.66f, z0, 0f, true); s.Box(pr, -5.45f, 3.42f, z0 - 2.65f, 1.45f, 3.6f, z0 - 2.58f); s.Glow(-3.6f, z0 - 1.5f, -0.4f, z0 - 1.2f, 3.35f); foreach (float q in new[] { -5f, 1f }) { s.Cyl(Of(rib, Stuff.Tiles, 4), q, 0f, z0 - 2.3f, q, 3.36f, z0 - 2.3f, 0.17f, 0.17f, 14, 0.4f, false); s.Post(q, z0 - 2.3f, 0.18f, 3.36f); }
        var solid = s.Solid(x0 - 0.3f, 0f, z0 - 0.3f, x1 + 0.3f, top + 1f, z1 + 0.3f, Hard.Concrete); s.Mass(x0, z0, x1, z1, top, true); s.Add(PlaceKind.Condo, name, -2f, z0 - 1.4f, x0, z0, x1, z1, floors, solid, F, G);
        s.Write(name.ToUpperInvariant(), CityArt.BLACK, 0, -2f, 3.98f, z0 - 0.34f, 0.42f, 11f);
        if (!full) { s.Hedge(-w, 0f, -5.6f, 0.6f, 1.2f); s.Hedge(2f, 0f, w, 0.6f, 1.2f); s.Shrubs(12.5f, 7f); s.Tree(12.5f, 10f); s.Ground(grassM, 8f, 0.6f, w, d); return; }
        // the garden behind a fence of steel bars
        s.Ground(grassM, -w, 0.6f, w, d); s.Flat(Of(new Color(0.62f, 0.59f, 0.53f), Stuff.Tiles, 8), -5f, 0f, 1f, z0, 0.02f, 0.2f); foreach (var (h0, h1) in new[] { (-w, -5.2f), (1.2f, w) }) { s.Hedge(h0 + 0.1f, 0.35f, h1 - 0.1f, 0.95f, 1.35f); s.Block(pw, h0, 0f, 0f, h1, 0.42f, 0.25f, Hard.Concrete); s.Near(h0, 0.4f, 0f, h1, 1.9f, 0.3f, q => q.Railing(DARK, new Vector3(h0 + 0.05f, 0.42f, 0.12f), new Vector3(h1 - 0.05f, 0.42f, 0.12f), 1.35f, 0.12f, 0.010f), 50f); } foreach (int e in new[] { -1, 1 }) s.Hedge(e < 0 ? -w : w - 0.7f, 0.95f, e < 0 ? -w + 0.7f : w, d, 1.5f); s.Hedge(-w + 0.7f, d - 0.7f, w - 0.7f, d, 1.5f);
        s.Fronts(2.4f, 0f, 1.6f, 5f, 2.7f, 4.2f, 2.6f, 2.7f, c => Op.Mid(Glaze.Office, c, 2f, 1f, 1.3f, 2, tint), stone, alu, Skin.Stone); s.Solid(2.4f, 0f, 1.6f, 5f, 2.7f, 4.2f, Hard.Concrete); s.Box(pr, 1.9f, 2.7f, 1.1f, 5.5f, 2.9f, 4.7f, 0f, true); s.Box(pw, -13.4f, 0f, 0.0f, -7.6f, 1.5f, 0.3f); s.Write(name.ToUpperInvariant(), CityArt.BLACK, 0, -10.5f, 0.95f, -0.02f, 0.42f, 5.4f, true);
        // the pool: tiled rim, blue water, a ladder, loungers under parasols
        Color deck = Of(new Color(0.66f, 0.62f, 0.55f), Stuff.Boards); s.Block(deck, 7.4f, 0f, 8.4f, 15.6f, 0.30f, 27.6f); s.Box(Of(new Color(0.76f, 0.80f, 0.80f), Stuff.Tiles, 3), 8.9f, 0.30f, 9.3f, 14.3f, 0.42f, 26.7f, 0.5f); s.Flat(WATER, 9.2f, 9.6f, 14f, 26.4f, 0.43f, 0.95f); s.Solid(8.9f, 0.3f, 9.3f, 14.3f, 0.45f, 26.7f);
        s.Near(7.4f, 0f, 8.4f, 15.6f, 3f, 27.6f, q => { for (int k = 0; k < 4; k++) { float z = 11.2f + k * 3.7f; q.Box(new Color(0.42f, 0.33f, 0.24f), 7.55f, 0.55f, z, 8.75f, 0.60f, z + 0.62f, 0.1f, true); q.Quad(new Color(0.86f, 0.85f, 0.80f), new Vector3(7.6f, 0.61f, z), new Vector3(7.6f, 0.61f, z + 0.6f), new Vector3(8.2f, 0.61f, z + 0.6f), new Vector3(8.2f, 0.61f, z)); q.Quad(new Color(0.86f, 0.85f, 0.80f), new Vector3(8.2f, 0.61f, z), new Vector3(8.2f, 0.61f, z + 0.6f), new Vector3(8.72f, 0.95f, z + 0.6f), new Vector3(8.72f, 0.95f, z)); foreach (float x in new[] { 7.62f, 8.68f }) foreach (float e in new[] { 0.04f, 0.58f }) q.Rod(STEEL, new Vector3(x, 0.3f, z + e), new Vector3(x, 0.56f, z + e), 0.015f, 5); if (k % 2 == 0) { q.Rod(STEEL, new Vector3(8.1f, 0.3f, z + 1.3f), new Vector3(8.1f, 2.5f, z + 1.3f), 0.025f, 7); q.Cyl(Of(new Color(0.80f, 0.74f, 0.62f), Stuff.Cloth), 8.1f, 2.2f, z + 1.3f, 8.1f, 2.7f, z + 1.3f, 1.35f, 0.04f, 10, 0f, false); q.Cyl(Of(new Color(0.60f, 0.55f, 0.46f), Stuff.Cloth), 8.1f, 2.69f, z + 1.3f, 8.1f, 2.19f, z + 1.3f, 0.04f, 1.35f, 10, 0f, false); } } foreach (float z in new[] { 12f, 12.5f }) { q.Rod(STEEL, new Vector3(14.6f, 0.3f, z), new Vector3(14.6f, 1.15f, z), 0.02f, 7, 0.8f); q.Rod(STEEL, new Vector3(14.6f, 1.15f, z), new Vector3(14.0f, 1.15f, z), 0.02f, 7, 0.8f); q.Rod(STEEL, new Vector3(14.0f, 1.15f, z), new Vector3(14.0f, 0.42f, z), 0.02f, 7, 0.8f); } }, 45f);
        s.Tree(-14f, 5f); s.Tree(-14f, 28.5f); s.Tree(3f, 28.5f); s.Tree(12f, 5f); s.Shrubs(-8.6f, 4f); s.Shrubs(-6f, 28.4f); s.Shrubs(13f, 29.6f, 0.8f);
    }

    // ---------- low houses ----------
    static void TerraceBlock(Site s) { const float H = 16.5f; if (GameKit.Rf(0f, 1f) < 0.45f) { WalkUp(s.Part(-H, 0f, H, 15.5f)); if (GameKit.Rf(0f, 1f) < 0.5f) WalkUp(s.Part(-H, 17.5f, H, 33f, 2)); else Terrace(s.Part(-H, 17.5f, H, 33f, 2)); } else { Terrace(s.Part(-H, 0f, H, 15.5f)); Terrace(s.Part(-H, 17.5f, H, 33f, 2)); } }

    // a row of two-storey houses with walled front yards, car porches and one long tiled roof stepped at the party walls
    static void Terrace(Site s)
    {
        float w = s.w * 0.5f, d = s.d; const float zb = 4.6f; int n = 5; float U = 2f * w / n, H = 6.5f; Color[] coats = { new Color(0.90f, 0.86f, 0.72f), new Color(0.76f, 0.83f, 0.82f), new Color(0.88f, 0.76f, 0.70f), new Color(0.84f, 0.86f, 0.76f), WHITE, new Color(0.70f, 0.76f, 0.84f) }; int first = GameKit.Ri(0, 6), look = first % 3; Color tiles = look == 0 ? TERRACOTTA : look == 1 ? Of(new Color(0.40f, 0.17f, 0.12f), Stuff.RoofTiles) : Of(new Color(0.27f, 0.30f, 0.30f), Stuff.RoofTiles), white = Of(WHITE, Stuff.Plaster);
        s.Pitched(tiles, white, -w, zb, w, d, H, 2.6f, 0.5f); s.Ground(grassM, -w, 0.3f, w, zb); float mz = (zb + d) * 0.5f; for (int k = 0; k <= n; k++) { float x = -w + k * U; for (int e = 0; e < 2; e++) { float z = e == 0 ? zb - 0.45f : d + 0.45f; Vector3 lo = new Vector3(x, H - 0.05f, z), hi = new Vector3(x, H + 2.95f, mz); s.Quad(white, lo + Vector3.left * 0.12f, hi + Vector3.left * 0.12f, hi + Vector3.right * 0.12f, lo + Vector3.right * 0.12f); foreach (float q in new[] { -0.12f, 0.12f }) { Vector3 o = Vector3.right * q, dn = Vector3.down * 0.45f; s.Quad(white, lo + o + dn, lo + o, hi + o, hi + o + dn); s.Quad(white, hi + o + dn, hi + o, lo + o, lo + o + dn); } } }
        for (int k = 0; k < n; k++)
        {
            float x = -w + k * U, m = x + U * 0.5f; int h = Shell.Hash(s.b.i, s.b.j + s.side * 40, k); Color wall = coats[(first + k * 5) % 6]; var pw = Of(wall, Stuff.Plaster); Color alu = h % 2 == 0 ? WHITE : new Color(0.30f, 0.25f, 0.20f); var op = Op.Mid(Glaze.Home, U * 0.5f, 2.0f, 1.0f, 1.45f, 3);
            s.Front(0, x, 3.25f, x + U, H, zb, 2, 1, op, wall, alu); s.Front(0, x + 2.75f, 0f, x + U, 3.25f, zb, 1, 1, Op.At(Glaze.Balcony, 0.3f, 3.0f, 0.05f, 2.35f, 4), wall, alu); s.Front(0, x, 0f, x + 2.75f, 3.25f, zb, 1, 1, Op.At(Glaze.Door, 1.15f, 1.05f, 0f, 2.25f, 1), wall, h % 3 == 0 ? new Color(0.16f, 0.32f, 0.26f) : new Color(0.42f, 0.27f, 0.17f)); s.Front(2, x, 0f, x + U, H, d, 2, 2, op, wall, alu); s.Sills(0, x, 3.25f, x + U, H, zb, 2, 1, op, WHITE, true); s.Sills(2, x, 0f, x + U, H, d, 2, 2, op, WHITE, true);
            if (k == 0) s.Bare(3, zb, 0f, d, H, x, wall); if (k == n - 1) s.Bare(1, zb, 0f, d, H, x + U, wall); s.Box(white, x - 0.12f, 0f, zb - 0.4f, x + 0.12f, H - 0.05f, zb);
            // the porch, the yard, a wall with a gate
            s.Box(pw, x + 0.3f, 2.95f, zb - 2.5f, x + U - 0.3f, 3.18f, zb, 0f, true); s.Box(white, x + 0.25f, 3.12f, zb - 2.55f, x + U - 0.25f, 3.24f, zb - 2.4f, 0f, true); foreach (float q in new[] { x + 0.55f, x + U - 0.55f }) { s.Box(white, q - 0.13f, 0f, zb - 2.4f, q + 0.13f, 2.95f, zb - 2.14f); s.Box(Of(new Color(0.46f, 0.36f, 0.28f), Stuff.Bricks), q - 0.17f, 0f, zb - 2.44f, q + 0.17f, 0.9f, zb - 2.1f); s.Post(q, zb - 2.27f, 0.15f, 3f); }
            s.Flat(Of(new Color(0.60f, 0.52f, 0.44f), Stuff.Tiles, 6), x + 0.4f, 0f, x + U - 0.4f, zb, 0.022f, 0.3f); s.Block(pw, x + 3.6f, 0f, 0f, x + U, 1.1f, 0.22f, Hard.Brick); s.Block(pw, x, 0f, 0f, x + 0.6f, 1.1f, 0.22f, Hard.Brick); s.Box(white, x + 3.55f, 1.1f, -0.04f, x + U, 1.18f, 0.26f, 0f, true); s.Box(white, x, 1.1f, -0.04f, x + 0.65f, 1.18f, 0.26f, 0f, true); if (k > 0) s.Block(pw, x - 0.08f, 0f, 0.22f, x + 0.08f, 1.3f, zb - 0.4f, Hard.Brick); if (k % 2 == 0) s.Shrubs(m + 1.6f, 1.3f, 0.42f);
            float gx = x + 0.6f; s.Near(x, 0f, -0.1f, x + U, H + 0.6f, zb + 0.1f, q =>
            {   // a folding gate half open, letterbox, lamp, gutter and pipe, number, air conditioner, plants, shoes
                Color g = h % 2 == 0 ? new Color(0.16f, 0.17f, 0.18f) : new Color(0.62f, 0.60f, 0.54f); foreach (var (a, b1) in new[] { (new Vector3(gx, 0.05f, 0.1f), new Vector3(gx + 0.15f, 0.05f, 1.5f)), (new Vector3(gx + 3f, 0.05f, 0.1f), new Vector3(gx + 2.85f, 0.05f, 1.5f)) }) q.Railing(g, a, b1, 1.5f, 0.10f, 0.011f); q.Box(h % 3 == 0 ? RED : new Color(0.24f, 0.26f, 0.28f), x + 3.8f, 0.72f, -0.13f, x + 4.15f, 1.0f, -0.0f, 0.4f, true); q.Box(DARK, x + 3.84f, 0.92f, -0.135f, x + 4.11f, 0.94f, -0.12f); q.Write((21 + k * 2 + s.side).ToString(), CityArt.WHITE, 0, x + 4.6f, 0.86f, -0.012f, 0.16f, 0.6f, false);
                q.Cyl(new Color(0.70f, 0.70f, 0.68f), x + 0.1f, H - 0.42f, zb - 0.58f, x + U - 0.1f, H - 0.42f, zb - 0.58f, 0.075f, 0.075f, 8, 0.2f); q.Pipe(new Color(0.72f, 0.72f, 0.70f), 0, x + U - 0.3f, 0f, H - 0.4f, zb); q.AirCon(0, x + U - 1.1f, 3.35f, zb); q.Box(DARK, x + 1.05f, 2.38f, zb - 0.14f, x + 1.17f, 2.62f, zb, 0.4f, true); q.Glow(x + 1.06f, zb - 0.13f, x + 1.16f, zb - 0.02f, 2.36f); for (int i = 0; i < 4; i++) q.PotPlant(x + 3.7f + i * 0.5f, 0.02f, zb - 0.35f, 0.5f + (h + i * 3) % 5 * 0.12f, h + i); for (int i = 0; i < 4; i++) Shoe(q, x + 2.35f + i % 2 * 0.12f, 0.02f, zb - 0.3f - i / 2 * 0.3f, h / (i + 2)); if (h % 4 == 0) Bike(q, x + 0.55f, 0.02f, 2.6f, 5f, cloths[h % 6]);
            }, 45f);
        }
        s.Solid(-w, 0f, zb, w, H, d, Hard.Brick); s.Solid(-w, H, mz - 2.6f, w, H + 1.3f, mz + 2.6f, Hard.Brick); s.Mass(-w, zb, w, d, H, true);
    }
    const float F2 = 3.2f;

    // A walk-up of the first years of public housing: five storeys, round corners, long ledges over the windows, a stair tower with a wall of glass blocks over the door.
    static void WalkUp(Site s)
    {
        const float x0 = -9.25f, x1 = 10.95f, z0 = 2.6f, z1 = 11.8f, F = GameKit.FLOOR, R = 1.3f, dx = 3.7f; const int floors = 5; float top = floors * F; var a = s.b.area; string no = (a.firstNo + a.built++).ToString(), name = "Blk " + no + " " + StreetOf(s); used.Add(name); int look = (s.b.i + s.b.j * 2 + s.side) % 3; Color wall = new[] { new Color(0.89f, 0.87f, 0.80f), new Color(0.86f, 0.80f, 0.70f), new Color(0.82f, 0.86f, 0.84f) }[look], trim = new[] { new Color(0.56f, 0.24f, 0.18f), new Color(0.28f, 0.42f, 0.40f), new Color(0.24f, 0.34f, 0.50f) }[look]; var pw = Of(wall, Stuff.Plaster); var pt = Of(trim, Stuff.Plaster); Color steel = new Color(0.88f, 0.88f, 0.84f);
        // straight walls between the round corners; the tower over the door stands out a little
        var win = Op.At(Glaze.Home, 0.42f, 1.75f, 0.95f, 1.35f, 3); s.Front(0, x0 + R, 0f, dx - 1.5f, top, z0, 4, floors, new Op { g = Glaze.Home, x0 = 0.5f, x1 = 2.45f, y0 = 0.95f, y1 = 2.3f, panes = 3 }, wall, steel); s.Front(0, dx + 1.5f, 0f, x1 - R, top, z0, 2, floors, Op.Mid(Glaze.Home, (x1 - R - dx - 1.5f) / 2f, 1.75f, 0.95f, 1.35f, 3), wall, steel); s.Front(2, x0 + R, 0f, x1 - R, top, z1, 7, floors, Op.Mid(Glaze.Home, (x1 - x0 - 2f * R) / 7f, 1.6f, 0.95f, 1.35f, 2), wall, steel); foreach (int e in new[] { 1, 3 }) s.Front(e, z0 + R, 0f, z1 - R, top, e == 1 ? x1 : x0, 2, floors, Op.Mid(Glaze.Home, (z1 - z0 - 2f * R) / 2f, 1.5f, 0.95f, 1.35f, 2), wall, steel);
        foreach (float x in new[] { x0 + R, x1 - R }) foreach (float z in new[] { z0 + R, z1 - R }) s.Cyl(pw, x, 0f, z, x, top, z, R, R, 24, 0f, false); for (int f = 1; f <= floors; f++) { float y = f * F - 0.62f; foreach (int e in new[] { 0, 1, 2, 3 }) s.Proud(pw, e, e % 2 == 0 ? x0 + R : z0 + R, y, e % 2 == 0 ? x1 - R : z1 - R, y + 0.12f, e == 0 ? z0 : e == 1 ? x1 : e == 2 ? z1 : x0, 0f, 0.55f); foreach (float x in new[] { x0 + R, x1 - R }) foreach (float z in new[] { z0 + R, z1 - R }) s.Cyl(pw, x, y, z, x, y + 0.12f, z, R + 0.55f, R + 0.55f, 24, 0f, true); }
        s.Box(pt, x0 - 0.02f + R, 0f, z0 - 0.04f, x1 - R, 0.75f, z0); s.Bare(1, z0 - 1.1f, 0f, z0 + 0.1f, top + 2.6f, dx + 1.5f, wall); s.Bare(3, z0 - 1.1f, 0f, z0 + 0.1f, top + 2.6f, dx - 1.5f, wall); s.Bare(0, dx - 1.5f, 0f, dx - 0.75f, top + 2.6f, z0 - 1.1f, wall); s.Bare(0, dx + 0.75f, 0f, dx + 1.5f, top + 2.6f, z0 - 1.1f, wall); s.Front(0, dx - 0.75f, 3.1f, dx + 0.75f, top + 1.6f, z0 - 1.1f, 1, 1, Op.At(Glaze.Louvre, 0f, 1.5f, 0f, top - 1.5f, 3), wall, steel); s.Bare(0, dx - 0.75f, 2.4f, dx + 0.75f, 3.1f, z0 - 1.1f, wall); s.Bare(0, dx - 0.75f, top + 1.6f, dx + 0.75f, top + 2.6f, z0 - 1.1f, wall); s.Box(pt, dx - 1.62f, top + 2.6f, z0 - 1.22f, dx + 1.62f, top + 2.85f, z0 + 2f, 0f, true); s.Bare(2, dx - 1.5f, top, dx + 1.5f, top + 2.6f, z0 + 1.9f, wall); s.Bare(1, z0, top, z0 + 1.9f, top + 2.6f, dx + 1.5f, wall); s.Bare(3, z0, top, z0 + 1.9f, top + 2.6f, dx - 1.5f, wall);
        s.Box(pw, dx - 1.9f, 2.55f, z0 - 2.4f, dx + 1.9f, 2.72f, z0 - 1.1f, 0f, true); s.Cyl(pw, dx, 2.55f, z0 - 2.0f, dx, 2.72f, z0 - 2.0f, 1.9f, 1.9f, 24, 0f, true); s.Glow(dx - 0.4f, z0 - 1.8f, dx + 0.4f, z0 - 1.68f, 2.5f); s.Front(0, dx - 0.75f, 0f, dx + 0.75f, 2.4f, z0 - 0.02f, 1, 1, Op.At(Glaze.Door, 0.2f, 1.1f, 0f, 2.2f, 1), wall, trim); s.Quad(pw, new Vector3(dx - 0.75f, 2.4f, z0), new Vector3(dx - 0.75f, 2.4f, z0 - 1.1f), new Vector3(dx + 0.75f, 2.4f, z0 - 1.1f), new Vector3(dx + 0.75f, 2.4f, z0)); s.Bare(1, z0 - 1.1f, 0f, z0, 2.4f, dx - 0.75f, wall); s.Bare(3, z0 - 1.1f, 0f, z0, 2.4f, dx + 0.75f, wall); s.Flat(Of(new Color(0.50f, 0.26f, 0.19f), Stuff.Tiles, 3), dx - 1.5f, z0 - 2.6f, dx + 1.5f, z0, 0.02f, 0.4f);
        // the roof, its parapet, tanks and somebody's washing lines
        s.Flat(ROOF, x0 + 0.2f, z0 + 0.2f, x1 - 0.2f, z1 - 0.2f, top); foreach (int e in new[] { 0, 1, 2, 3 }) s.Proud(pw, e, e % 2 == 0 ? x0 + R : z0 + R, top, e % 2 == 0 ? x1 - R : z1 - R, top + 0.75f, e == 0 ? z0 : e == 1 ? x1 : e == 2 ? z1 : x0, -0.15f, 0f); foreach (float x in new[] { x0 + R, x1 - R }) foreach (float z in new[] { z0 + R, z1 - R }) s.Cyl(pw, x, top, z, x, top + 0.75f, z, R, R, 24, 0f, true); foreach (float x in new[] { -5f, -2.6f, 8f }) { s.Cyl(STEEL, x, top + 0.5f, 8.6f, x, top + 2.1f, 8.6f, 0.75f, 0.75f, 16, 0.6f); foreach (float q in new[] { -0.45f, 0.45f }) s.Box(Dim(STEEL, 0.6f), x + q - 0.05f, top, 8f, x + q + 0.05f, top + 0.5f, 9.2f); }
        for (int f0 = 0; f0 < floors; f0 += 2) { int lo = f0, hi = Mathf.Min(floors, f0 + 2); s.Near(x0, lo * F, z0 - 0.6f, x1, hi * F, z1 + 0.6f, q => { for (int f = lo; f < hi; f++) { float y = f * F; for (int k = 0; k < 4; k++) { int h = Shell.Hash(s.b.i * 22 + s.b.j, f, k + s.side * 10); float u = x0 + R + (k + 0.5f) * (dx - 1.5f - x0 - R) / 4f; if (h % 3 == 0) q.AirCon(0, u + 0.95f, y + 0.12f, z0, 0.74f, 0.5f); if (h % 5 == 1) { for (int i = 0; i < 3; i++) q.PotPlant(u - 0.4f + i * 0.4f, y + 0.95f, z0 - 0.12f, 0.35f, h + i); q.Proud(pw, 0, u - 0.7f, y + 0.86f, u + 0.7f, y + 0.95f, z0, 0f, 0.3f); } } for (int k = 0; k < 7; k++) { int h = Shell.Hash(s.b.i * 22 + s.b.j, f, k + 77); float u = x0 + R + (k + 0.5f) * (x1 - x0 - 2f * R) / 7f; if (h % 5 < 2) q.AirCon(2, u + 0.6f, y + 0.12f, z1, 0.74f, 0.5f); if (h % 7 == 3) for (int c = 0; c < 3; c++) q.Box(Of(cloths[(h + c) % 6], Stuff.Cloth), u - 0.6f + c * 0.4f, y + 0.5f, z1 + 0.45f, u - 0.28f + c * 0.4f, y + 1.1f, z1 + 0.47f, 0f, true); } } foreach (float u in new[] { x0 + R + 0.12f, dx - 1.72f, x1 - R - 0.12f }) q.Rod(new Color(0.74f, 0.72f, 0.66f), new Vector3(u, lo * F, z0 - 0.09f), new Vector3(u, hi * F, z0 - 0.09f), 0.05f, 8, 0.2f); foreach (float u in new[] { -6f, -1.5f, 4f, 8f }) q.Rod(new Color(0.40f, 0.38f, 0.34f), new Vector3(u, lo * F, z1 + 0.09f), new Vector3(u, hi * F, z1 + 0.09f), 0.06f, 8, 0.2f); }, 48f); }
        s.Sills(0, x0 + R, 0f, dx - 1.5f, top, z0, 4, floors, new Op { x0 = 0.5f, x1 = 2.45f, y0 = 0.95f, y1 = 2.3f }, new Color(0.82f, 0.80f, 0.74f)); s.Sills(2, x0 + R, 0f, x1 - R, top, z1, 7, floors, Op.Mid(Glaze.Home, (x1 - x0 - 2f * R) / 7f, 1.6f, 0.95f, 1.35f), new Color(0.82f, 0.80f, 0.74f));
        Collider hall = s.Solid(x0, 0f, z0, x1, top + 0.7f, z1, Hard.Concrete); s.Solid(dx - 1.5f, 0f, z0 - 1.1f, dx - 0.75f, top + 2.6f, z0, Hard.Concrete); s.Solid(dx + 0.75f, 0f, z0 - 1.1f, dx + 1.5f, top + 2.6f, z0, Hard.Concrete); s.Mass(x0, z0, x1, z1, top, true); s.Add(PlaceKind.Flats, name, dx, z0 - 0.75f, x0, z0, x1, z1, floors, hall); s.Write("BLK " + no, CityArt.GREEN, 0, dx, 2.86f, z0 - 1.13f, 0.30f, 1.5f, false, 1.4f);
        s.Ground(grassM, -16.4f, 1f, -11.2f, 14.6f); s.Ground(grassM, 12.6f, 1f, 16.4f, 14.6f); s.Shrubs(-14f, 5f, 0.8f); s.Tree(14.6f, 10f); s.Seat(14.6f, 4f, 180f); s.Hedge(x0 + 1f, 0.4f, dx - 2.4f, 1.0f, 0.7f); s.Hedge(dx + 2.4f, 0.4f, x1, 1.0f, 0.7f); s.Ground(grassM, x0, 1f, dx - 2.2f, z0); s.Ground(grassM, dx + 2.2f, 1f, x1, z0);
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
        for (int k = 0; k < 4; k++) { float x = -13f + k * 8.4f + GameKit.Rf(-1f, 1f); if (dealer && x > -9f && x < 1f) continue; if (k % 2 == 0) { City.Place(s.o.t, "plastic_crate_02", s.P(x + 0.4f, 0f, 19.9f), 12f * k, 1f, 0.02f); City.Place(s.o.t, "cardboard_box_01", s.P(x + 1.2f, 0f, 20f), 30f * k, 1.2f, 0.02f); s.Solid(x, 0f, 19.5f, x + 1.6f, 0.6f, 20.4f); } else { foreach (float q in new[] { 0f, 0.85f }) { s.Box(JADE, x + q, 0.1f, 19.5f, x + q + 0.75f, 1.02f, 20.3f, 0.3f, true, true); s.Turned(Dim(JADE, 0.85f), x + q + 0.375f, 1.02f, 19.9f, 0.8f, 0.07f, 0.86f, 0f, 0.3f); s.Box(DARK, x + q + 0.05f, 0f, 20.2f, x + q + 0.7f, 0.2f, 20.32f, 0f, false, true); } s.Solid(x, 0f, 19.5f, x + 1.6f, 1.1f, 20.35f); } }
        s.Near(-H, 0f, 12.4f, H, 5f, 20.6f, q => { for (int k = 0; k < 6; k++) { float x = -13.6f + k * 5.4f; q.AirCon(2, x, 2.7f, 12.45f); q.Pipe(new Color(0.60f, 0.58f, 0.52f), 2, x + 1.6f, 0f, 5.6f, 12.45f); q.Rod(DARK, new Vector3(x, 4.6f - k % 2 * 0.4f, 12.6f), new Vector3(x + 5.4f, 4.4f + k % 2 * 0.2f, 12.6f), 0.014f, 4); } }, 40f);
    }
    // shophouses are 5.56 m wide and 12.39 m deep; behind their front pillars runs the five-foot way, which can be walked from end to end
    static readonly (string name, int sells)[] trades = { ("TIAN AN MEDICAL HALL", 5), ("SIN HUP TAILORS", 2), ("RAJU TEXTILES", 2), ("NAM SENG TEA", 3), ("LUCKY FRAMES", 7), ("CHOP GUAN LEE RICE", 0), ("AL-AMIN PERFUMES", 5), ("PEONY FLORIST", 10), ("OLD TOWN BARBER", 8), ("ANG CLOCKMAKER", 7), ("RATTAN & CANE", 9), ("MERANTI BOOKS", 1), ("TWO SISTERS BAKERY", 11), ("KIAN SENG TOYS", 12), ("BATIK CORNER", 2), ("DEEPA JEWELLERS", 7), ("GOLDEN CARP FRUITS", 4), ("PAPER & INK", 1), ("TAI SING HARDWARE", 9), ("THE SPICE ROOM", 0), ("MEI LING BRIDAL", 2), ("SERENE CLINIC", 8), ("KOPI & TOAST", 3) };   // what each sells: see CityArt.ShopOf
    // what stands behind the glass of a house (its own model is an empty room), and the tube under the ceiling of the five-foot way
    static void ShopOf(Site s, float x, int sells, int i) { var m = CityArt.Shop(); if (m) { float id = CityArt.ShopOf(sells, i) * 4f; s.Upright(s.c[m], 0, x - 1.86f, 0.02f, x + 1.86f, 2.42f, 2.93f, new Vector2(id + 0.14f, 0f), new Vector2(id + 3.86f, 2.42f)); } s.Glow(x - 0.6f, 1.55f, x + 0.6f, 1.63f, 2.95f); }
    static void ShophouseRow(Site s, (PlaceKind kind, string name) shop = default)
    {
        const float W = 5.56f, D = 12.39f, H = 9.5f, zc = D * 0.5f; int n = Mathf.FloorToInt(s.w / W); if (PropPrefab("Shophouse") == null || n < 1) { Lots(s, 1, 0f, 2, 4); return; }
        float yaw = Mathf.Atan2(-s.inw.x, -s.inw.z) * Mathf.Rad2Deg, half = n * W * 0.5f; int first = Shell.Hash(s.b.i * 22 + s.b.j, s.side, 31), named = shop.name == null ? -1 : n / 2, step = first % 2 == 0 ? 1 : 5;
        for (int k = 0; k < n; k++)
        {   // every house in its own colours and with its own name on the board over the shop
            float x = -half + (k + 0.5f) * W; Place(s.o.t, "Shophouse~" + (1 + (first + k * step) % PropInstancer.LIVERIES), s.P(x, 0f, zc), yaw, 1f, 0.03f); if (k == named) continue;
            var t = trades[(first + k * 7) % trades.Length]; s.Write(t.name, new[] { CityArt.RED, CityArt.GREEN, CityArt.BLACK, CityArt.BLUE }[(first + k) % 4], 0, x, 2.71f, 0.53f, 0.27f, 3.3f, true); ShopOf(s, x, t.sells, first + k);
        }
        var solid = s.Solid(-half + 0.1f, 0f, zc - 3.2f, half - 0.1f, 2.6f, zc + 6.05f, Hard.Brick); s.Solid(-half + 0.1f, 2.6f, 0.3f, half - 0.1f, 6f, zc + 6.05f, Hard.Brick); s.Solid(-half + 0.1f, 6f, zc - 3.4f, half - 0.1f, 7.4f, zc + 3.4f, Hard.Brick); s.Solid(-half + 0.1f, 7.4f, zc - 1.2f, half - 0.1f, 8.7f, zc + 1.2f, Hard.Brick);
        for (int k = 0; k <= n; k++) { float x = -half + k * W, a = Mathf.Max(x - 0.8f, -half + 0.08f), b = Mathf.Min(x + 0.72f, half - 0.08f); s.Solid(a, 0f, zc - 5.9f, b, 2.6f, zc - 5.25f, Hard.Brick); s.Solid(a, 0f, zc - 3.75f, b, 2.6f, zc - 3.2f, Hard.Brick); }   // the pillars at the street and beside the shop windows
        NightGlow.Shops.Add(s.Area(-half + 0.5f, 2.6f, half - 0.5f, 3.2f)); s.Mass(-half, 0f, half, D, H, false); var r = s.Area(-half + 0.5f, 3.2f, half - 0.5f, D - 0.5f); Occlusion.Solids.Add(new Bounds(new Vector3(r.center.x, 3.4f, r.center.y), new Vector3(r.width, 6.8f, r.height)));   // what it hides for certain: the core behind the five-foot way, up to the eaves
        if (shop.name == null) return; string name = Unique(shop.name, s); float m = n % 2 == 1 ? 0f : W * 0.5f; s.Write(name.ToUpperInvariant(), CityArt.RED, 0, m, 2.71f, 0.52f, 0.30f, 3.5f, true, 3.7f); ShopOf(s, m, shop.kind == PlaceKind.Clothes ? 2 : 0, first);
        s.Add(shop.kind, name, m, zc - 4.4f, m - W * 0.5f + 0.2f, zc - 3.2f, m + W * 0.5f - 0.2f, D - 0.3f, 2, solid);
    }
}
