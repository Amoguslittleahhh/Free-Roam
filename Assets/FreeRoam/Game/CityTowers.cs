using System;
using UnityEngine;

// The faces of offices, hotels, flats over shops and towers: real windows with rooms behind them (Front.shader), and the depth a front has in a hot country: sunshades, fins, balconies, gardens in the sky.
// Which face a building gets follows from where it stands, never from the city's random numbers, so that the map stays as it is.
public static partial class City
{
    static readonly string[] owners = { "Straits Pacific", "Meridian", "Orchid Life", "Temasia Bank", "Nusa Capital", "Liongate", "Tanjong Trust", "Harbourline", "Selat Telecom", "Equator Air", "Rimba Foods", "Monsoon Media", "Kestrel & Tan", "Kallang Steel", "Bintang Hotels", "Pelita Energy" };
    static readonly Color[] stones = { new Color(0.76f, 0.72f, 0.64f), new Color(0.62f, 0.58f, 0.53f), new Color(0.70f, 0.60f, 0.52f), new Color(0.55f, 0.56f, 0.57f) }, pales = { new Color(0.86f, 0.86f, 0.84f), new Color(0.84f, 0.80f, 0.72f), new Color(0.76f, 0.80f, 0.82f), new Color(0.88f, 0.84f, 0.80f), new Color(0.74f, 0.80f, 0.74f) };
    static readonly Color[] bricks = { new Color(0.48f, 0.25f, 0.19f), new Color(0.58f, 0.40f, 0.28f), new Color(0.44f, 0.30f, 0.25f) }, tiles = { new Color(0.82f, 0.81f, 0.76f), new Color(0.56f, 0.68f, 0.70f), new Color(0.80f, 0.70f, 0.58f), new Color(0.62f, 0.72f, 0.62f), new Color(0.78f, 0.64f, 0.62f) };
    static readonly Color alu = new Color(0.66f, 0.67f, 0.68f), dark = new Color(0.17f, 0.18f, 0.19f), leaves = Of(new Color(0.17f, 0.30f, 0.11f), Stuff.Leaves);

    // a sheet of glass and bars around a box, and its lid
    static void Glazed(Site s, float x0, float y0, float z0, float x1, float y1, float z1, float storey, Glass tint = Glass.Blue, int faces = 15, bool lid = true)
    { s.Fronts(x0, y0, z0, x1, y1, z1, 2f, storey, c => Op.At(Glaze.Curtain, 0f, c, 0.25f, 60f, 1, tint), new Color(0.24f, 0.28f, 0.32f), alu, Skin.Metal, faces); if (lid) s.Flat(new Color(0.30f, 0.36f, 0.40f), x0, z0, x1, z1, y1); }

    // a shelf around a building, and upright fins before its walls (every one at the edge of 'each' cells of a front made with this bay)
    static void Shelf(Site s, Color k, float x0, float z0, float x1, float z1, float y, float thick, float deep, float gloss = 0.1f)
    { s.Proud(k, 0, x0 - deep, y, x1 + deep, y + thick, z0, 0f, deep, gloss); s.Proud(k, 2, x0 - deep, y, x1 + deep, y + thick, z1, 0f, deep, gloss); s.Proud(k, 1, z0, y, z1, y + thick, x1, 0f, deep, gloss); s.Proud(k, 3, z0, y, z1, y + thick, x0, 0f, deep, gloss); }
    static void Fins(Site s, Color k, float x0, float y0, float z0, float x1, float y1, float z1, float bay, int each, float wide, float deep, float gloss = 0.2f)
    {
        for (int e = 0; e < 4; e++)
        {
            float a = e % 2 == 0 ? x0 : z0, b = e % 2 == 0 ? x1 : z1; int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / bay));
            for (int i = 0; i <= n; i += each) { float u = Mathf.Lerp(a, b, i / (float)n), h = wide * 0.5f; s.Proud(k, e, Mathf.Max(a, u - h), y0, Mathf.Min(b, u + h), y1, e == 0 ? z0 : e == 1 ? x1 : e == 2 ? z1 : x0, 0f, deep, gloss, false); }
        }
    }
    // the outer halves of air conditioners below some of the windows, near by only
    static void Coolers(Site s, int face, float u0, float y0, float u1, float at, int nx, int ny, int h)
    {
        const float F = GameKit.FLOOR; float W = (u1 - u0) / nx; for (int f0 = 0; f0 < ny; f0 += 3)
        {
            int a = f0, e = Mathf.Min(ny, f0 + 3); Vector3 lo = s.On(face, u0, y0 + a * F, at, 0f), hi = s.On(face, u1, y0 + e * F, at, 0.6f);
            s.Near(lo.x, lo.y, lo.z, hi.x, hi.y, hi.z, q => { for (int f = a; f < e; f++) for (int i = 0; i < nx; i++) if (Mix(i, f, h + face) % 5 < 2) q.AirCon(face, u0 + W * (i + 0.5f), y0 + f * F + 0.22f, at); }, 45f);
        }
    }

    // One box of a building gets its face. high: a tower; garden: may have gardens cut into it. Returns whether it has (its solid mass is then only the core).
    static bool Dress(Site s, GameKit.Facade f, int h, float x0, float y0, float z0, float x1, float y1, float z1, bool high, bool garden)
    {
        const float F = GameKit.FLOOR; int ny = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / F)), style = h % 8; var tint = (Glass)(1 + h / 8 % 5); Color pale = pales[h / 16 % pales.Length], stone = stones[h / 16 % stones.Length];
        void Walls(float ya, float yb, float bay, Func<float, Op> op, Color wall, Color frame, Skin skin) => s.Fronts(x0, ya, z0, x1, yb, z1, bay, F, op, wall, frame, skin);
        if (f == GameKit.Facade.Brick)
        {   // an old commercial house: brick, upright windows, string courses and a cornice
            Color br = bricks[h % bricks.Length], trim = new Color(0.80f, 0.76f, 0.68f); Op W(float c) => Op.Mid(Glaze.Home, c, 1.25f, 0.85f, 1.75f, 2); Walls(y0, y1, 2.6f, W, br, h % 2 == 0 ? pales[0] : new Color(0.18f, 0.28f, 0.24f), Skin.Brick);
            Shelf(s, trim, x0, z0, x1, z1, y0 + F - 0.12f, 0.16f, 0.12f); Shelf(s, trim, x0, z0, x1, z1, y1 - 0.42f, 0.22f, 0.22f); Shelf(s, trim, x0, z0, x1, z1, y1 - 0.20f, 0.20f, 0.42f); Fins(s, br, x0, y0, z0, x1, y1 - 0.42f, z1, 2.6f, 3, 0.5f, 0.10f, 0f);
            for (int e = 0; e < 4; e++) { float a = e % 2 == 0 ? x0 : z0, b = e % 2 == 0 ? x1 : z1, at = e == 0 ? z0 : e == 1 ? x1 : e == 2 ? z1 : x0; int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 2.6f)); s.Sills(e, a, y0, b, y1, at, n, ny, W((b - a) / n), trim, h % 3 == 0); if (e > 0) Coolers(s, e, a, y0, b, at, n, ny, h); }
            return false;
        }
        if (f == GameKit.Facade.Shop)
        {   // small tiles, flats or studios over the shops: balconies towards the street or long windows under sunshades
            Color t = tiles[h % tiles.Length], trim = Color.Lerp(t, Color.white, 0.5f);
            if (h / 8 % 2 == 0)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 4f)); float W = (x1 - x0) / n; s.Front(0, x0, y0, x1, y1, z0, n, ny, Op.At(Glaze.Balcony, 0.5f, W - 1f, 0.05f, 2.4f, 3), t, alu, Skin.Mosaic); Op O(float c) => Op.Mid(Glaze.Home, c, 1.8f, 0.95f, 1.35f, 3);
                s.Fronts(x0, y0, z0, x1, y1, z1, 3f, F, O, t, alu, Skin.Mosaic, 14); for (int k = 0; k < ny; k++) for (int i = 0; i < n; i++) { float u = x0 + i * W, y = y0 + k * F; s.Proud(trim, 0, u + 0.25f, y - 0.14f, u + W - 0.25f, y, z0, 0f, 1.15f); s.Proud(k % 2 == 0 ? trim : t, 0, u + 0.25f, y, u + W - 0.25f, y + 0.95f, z0, 1.05f, 1.15f); foreach (float q in new[] { u + 0.25f, u + W - 0.33f }) s.Proud(trim, 0, q, y, q + 0.08f, y + 0.95f, z0, 0f, 1.05f); }
                for (int e = 1; e < 4; e++) { float a = e % 2 == 0 ? x0 : z0, b = e % 2 == 0 ? x1 : z1, at = e == 1 ? x1 : e == 2 ? z1 : x0; int m = Mathf.Max(1, Mathf.RoundToInt((b - a) / 3f)); s.Sills(e, a, y0, b, y1, at, m, ny, O((b - a) / m), trim, true); Coolers(s, e, a, y0, b, at, m, ny, h); }
            }
            else { Walls(y0, y1, 3.2f, c => Op.At(Glaze.Office, 0.12f, c - 0.24f, 0.95f, 1.55f, 3, h % 3 == 0 ? Glass.Green : Glass.Clear), t, alu, Skin.Mosaic); for (int k = 0; k < ny; k++) Shelf(s, trim, x0, z0, x1, z1, y0 + k * F + 2.62f, 0.10f, 0.55f); Fins(s, t, x0, y0, z0, x1, y1, z1, 3.2f, 4, 0.55f, 0.30f); }
            return false;
        }
        if (!high && f == GameKit.Facade.Stone && h % 8 == 4)
        {   // a hotel
            Walls(y0, y1, 3.6f, c => Op.Mid(Glaze.Hotel, c, 2.3f, 0.35f, 2.25f, 2, Glass.Bronze), stone, dark, Skin.Stone); Fins(s, Color.Lerp(stone, Color.white, 0.25f), x0, y0, z0, x1, y1, z1, 3.6f, 1, 0.5f, 0.35f); Shelf(s, stone, x0, z0, x1, z1, y1 - 0.5f, 0.5f, 0.6f); return false;
        }
        bool cut = garden && ny > 14 && (style == 4 || style == 7 || style == 0 && h / 64 % 2 == 0); int stack = 7 + h / 32 % 3; float from = y0;
        while (from < y1 - 0.1f)
        {
            float to = cut ? Mathf.Min(y1, from + stack * F) : y1; if (y1 - to < 4f * F) to = y1; float a = from, b = to;
            switch (style)
            {
                case 0: Walls(a, b, 3f, c => Op.At(Glaze.Curtain, 0f, c, 0.85f, 60f, 2, tint), Color.Lerp(dark, new Color(0.16f, 0.26f, 0.36f), 0.6f), alu, Skin.Metal); break;
                case 1: Walls(a, b, 3f, c => Op.At(Glaze.Curtain, 0f, c, 0.6f, 60f, 2, Glass.Silver), new Color(0.50f, 0.53f, 0.56f), alu, Skin.Metal); Fins(s, pales[0], x0, a, z0, x1, b, z1, 3f, 1, 0.14f, 0.45f, 0.4f); break;
                case 2: Walls(a, b, 3f, c => Op.At(Glaze.Office, 0f, c, 0.9f, 1.75f, 2, tint), pale, alu, Skin.Panel); for (float y = a; y < b - 0.1f; y += F) Shelf(s, pale, x0, z0, x1, z1, y + 2.66f, 0.14f, 0.70f); break;
                case 3: Walls(a, b, 3.4f, c => Op.Mid(Glaze.Office, c, c - 1f, 0.45f, 2.4f, 2, Glass.Bronze), stone, dark, Skin.Stone); Fins(s, stone, x0, a, z0, x1, b, z1, 3.4f, 2, 0.9f, 0.45f, 0.1f); break;
                case 4: Walls(a, b, 3f, c => Op.At(Glaze.Curtain, 0f, c, 0.7f, 60f, 1, Glass.Green), new Color(0.20f, 0.32f, 0.28f), pales[0], Skin.Metal); for (float y = a + 2f * F; y < b - 0.1f; y += 2f * F) Shelf(s, pales[0], x0, z0, x1, z1, y, 0.16f, 0.50f, 0.3f); break;
                case 5: Walls(a, b, 2.7f, c => Op.Mid(Glaze.Office, c, 1.6f, 0.75f, 1.75f, 1, tint), pale, dark, Skin.Panel); for (float y = a + 5f * F; y < b - 0.1f; y += 5f * F) Shelf(s, stone, x0, z0, x1, z1, y - 0.15f, 0.3f, 0.18f); break;
                case 6: Walls(a, b, 2f, c => Op.At(Glaze.Curtain, 0f, c, 0.95f, 60f, 1, Glass.Grey), dark, dark, Skin.Metal); Fins(s, new Color(0.44f, 0.36f, 0.26f), x0, a, z0, x1, b, z1, 2f, 3, 0.35f, 0.30f, 0.5f); break;
                default: Walls(a, b, 3.2f, c => Op.At(Glaze.Office, 0.1f, c - 0.2f, 0.35f, 2.6f, 2, Glass.Clear), pales[0], alu, Skin.Plaster); Fins(s, pales[0], x0, a, z0, x1, b, z1, 3.2f, 1, 0.20f, 0.75f, 0f); for (float y = a; y < b - 0.1f; y += F) Shelf(s, pales[0], x0, z0, x1, z1, y - 0.1f, 0.20f, 0.75f, 0f); break;
            }
            if (to >= y1 - 0.1f) break; from = to + 2f * F;   // two storeys of garden between two stacks
            const float IN = 3.6f; s.Flat(CONCRETE, x0, z0, x1, z1, to); s.Fronts(x0 + IN, to, z0 + IN, x1 - IN, from, z1 - IN, 3.2f, 2f * F, c => Op.At(Glaze.Lobby, 0.06f, c - 0.12f, 0.1f, 5.6f, 2, Glass.Clear), pale, alu, Skin.Stone); foreach (var e in new[] { 0, 1, 2, 3 }) { float u0 = e % 2 == 0 ? x0 : z0 + IN, u1 = e % 2 == 0 ? x1 : z1 - IN; s.Proud(pales[0], e, u0, from - 0.35f, u1, from, e == 0 ? z0 : e == 1 ? x1 : e == 2 ? z1 : x0, -IN, 0f); }
            for (int e = 0; e < 4; e++)
            {
                float u0 = e % 2 == 0 ? x0 : z0, u1 = e % 2 == 0 ? x1 : z1, at = e == 0 ? z0 : e == 1 ? x1 : e == 2 ? z1 : x0; s.Proud(pales[0], e, u0, to, u1, to + 0.55f, at, -0.95f, 0f); s.Proud(leaves, e, u0 + 0.1f, to + 0.5f, u1 - 0.1f, to + 1.05f, at, -0.85f, 0.18f); s.Proud(leaves, e, u0 + 0.6f, to - 0.5f, u1 - 0.6f, to + 0.7f, at, 0f, 0.14f);   // (the green hangs over the edge)
                int n = Mathf.Max(2, Mathf.RoundToInt((u1 - u0) / 5f)); for (int i = 0; i < n; i++) { int r = Mix(i, (int)to, h + e); Vector3 p = s.On(e, Mathf.Lerp(u0 + 2f, u1 - 2f, (i + 0.5f) / n), to + 0.02f, at, -1.9f); Place(s.o.t, r % 3 == 0 ? "Frangipani" : r % 3 == 1 ? "Heliconia" : "Palm", s.P(p.x, p.y, p.z), r % 360, r % 3 == 2 ? 0.5f : 0.9f, 0.012f); }
            }
            foreach (float x in new[] { x0 + 0.5f, x1 - 0.5f }) foreach (float z in new[] { z0 + 0.5f, z1 - 0.5f }) s.Box(pales[0], x - 0.45f, to, z - 0.45f, x + 0.45f, from, z + 0.45f);
        }
        return cut;
    }
    // the name in lights at the top of a tower
    static void Owner(Site s, int h, float x0, float z0, float x1, float z1, float y)
    { string n = owners[h / 3 % owners.Length].ToUpperInvariant(); int row = new[] { CityArt.BLUE, CityArt.WHITE, CityArt.RED, CityArt.GREEN, CityArt.BLACK }[h / 5 % 5]; float mid = (x0 + x1) * 0.5f; s.Write(n, row, 0, mid, y, z0 - 0.06f, 1.9f, (x1 - x0) * 0.72f); s.Write(n, row, 2, mid, y, z1 + 0.06f, 1.9f, (x1 - x0) * 0.72f); }
}
