using System;
using System.Collections.Generic;
using UnityEngine;

// Furniture, second part: what stands in shops, offices, hospitals, police stations, gyms, workshops and at the dealer's. Placed as in InteriorsThings.cs: unturned, the front looks along -z.
public partial class Shell
{
    // ---------- shops ----------
    // boards at these heights full of small goods, seen from -z; w along x from its left end
    void Goods(float x0, float x1, float y, float z, float depth, float high, Color[] set, float pitch = 0.16f)
    {
        float x = x0 + 0.015f; int run = 0, left = 0, sort = 0; if (set == books)
        {   // rows of books, some gone
            while (x < x1 - 0.06f) { int c = 32 + rnd.Next(3), from = rnd.Next(6), n = Mathf.Min(8 - from, rnd.Next(3, 8)); float w = n * 0.034f, h = high * Rnd(0.74f, 1f), d = depth * 0.8f; if (x + w > x1 - 0.01f) break; Item(Ink(set[(c * 3 + from) % set.Length]), x, y, z + 0.03f, x + w, y + h, z + d); Print(Cell(c, from / 8f, 0f, (from + n) / 8f, 1f), x, y, x + w, y + h, z + 0.029f); x += w + (rnd.Next(4) == 0 ? Rnd(0.05f, 0.18f) : 0.002f); } return;
        }
        if (set == cloth)
        {   // folded shirts in piles
            int was = As(CLOTH); while (x < x1 - 0.2f) { float w = Mathf.Min(0.28f, x1 - x - 0.02f); int n = rnd.Next(3, 7); Color c = Any(cloth); for (int i = 0; i < n && (i + 1) * 0.045f < high; i++) Pillow(c * (0.92f + 0.05f * (i % 3)), x, y + i * 0.043f, z, x + w, y + i * 0.043f + 0.050f, z + depth, 0.25f, 0.5f, MATTE, 12, 4); x += w + 0.04f; } As(was); return;
        }
        if (set != packs)
        {   // shoes in pairs, their heels to the wall
            int was = As(CLOTH); while (x < x1 - 0.22f) { Color c = Any(set); foreach (float e in new[] { 0.05f, 0.15f }) { Pillow(White * 0.9f, x + e - 0.045f, y, z - 0.01f, x + e + 0.045f, y + 0.032f, z + 0.26f, 0.6f, 0.3f, MATTE, 10, 4); Pillow(c, x + e - 0.042f, y + 0.016f, z - 0.005f, x + e + 0.042f, y + 0.080f, z + 0.18f, 0.65f, 0.7f, MATTE, 10, 6); Pillow(c, x + e - 0.038f, y + 0.02f, z + 0.10f, x + e + 0.038f, y + 0.115f, z + 0.255f, 0.6f, 0.4f, MATTE, 10, 6); } x += 0.27f; } As(was); return;
        }
        while (x < x1 - 0.05f)
        {   // products stand in rows of the same thing, as a shop sorts them; now and then a gap
            if (left-- <= 0) { run = rnd.Next(48); left = rnd.Next(3, 7); sort = high > 0.18f ? rnd.Next(10) : rnd.Next(7); } bool gap = rnd.Next(16) == 0; float w;
            if (sort < 6) { bool drug = pitch < 0.11f; w = pitch * (0.80f + 0.35f * (run % 5) / 5f); int cell = drug ? 28 + run % 4 : run % 16; float h = Mathf.Min(high, w * (1.15f + 0.45f * (run % 4) / 4f)); if (x + w > x1 - 0.005f) break; if (!gap) { Item(Ink(drug ? White : packSide[cell % 16]), x, y, z, x + w - 0.008f, y + h, z + depth); Print(Cell(cell), x + 0.002f, y + 0.002f, x + w - 0.010f, y + h - 0.003f, z - 0.0015f); } }
            else if (sort < 8) { w = 0.074f; if (x + w > x1) break; if (!gap) { Lathe(new Color(0.72f, 0.73f, 0.75f), x + 0.036f, y, z + 0.04f, 8, GLOSS, 0.034f, 0f, 0.034f, 0.108f, 0.028f, 0.112f, 0f, 0.112f); Label(Cell(16 + run % 8), x + 0.036f, y + 0.006f, y + 0.104f, z + 0.04f, 0.0345f, 6, 0f, 200f); } }
            else { w = 0.072f; if (x + w > x1) break; if (!gap) { Color c = (run % 4) switch { 0 => new Color(0.70f, 0.82f, 0.90f), 1 => new Color(0.30f, 0.55f, 0.85f), 2 => new Color(0.92f, 0.86f, 0.70f), _ => new Color(0.20f, 0.09f, 0.05f) }; float h = Mathf.Min(high, 0.22f); Lathe(c, x + 0.035f, y, z + 0.04f, 8, GLOSS, 0.031f, 0f, 0.031f, h * 0.62f, 0.013f, h * 0.88f, 0.013f, h, 0f, h); Label(Cell(24 + run % 4), x + 0.035f, y + h * 0.18f, y + h * 0.58f, z + 0.04f, 0.0315f, 6, 0f, 200f); } }
            x += w;
        }
    }
    void Price(float x, float y, float z, float w = 0.07f) { int c = rnd.Next(24); Print(Cell(85, c % 4 / 4f, c / 4 / 6f, c % 4 / 4f + 0.25f, c / 4 / 6f + 0.166f), x, y, x + w, y + 0.036f, z); }
    // a free-standing shelf (gondola): goods on both sides, 'len' along its own z
    public void Gondola(float x, float z, int rot, float len, float h = 1.45f)
    {
        var k = Put(x, z, rot); Box(Grey, -0.02f, 0f, 0f, 0.02f, h, len); Box(Mid, -0.40f, 0f, 0.01f, 0.40f, 0.11f, len - 0.01f); int n = Mathf.Max(2, Mathf.RoundToInt((h - 0.12f) / 0.36f)); for (int s = 0; s < 2; s++)
        {
            var q = s == 0 ? Put(-0.40f, len, 1) : Put(0.40f, 0f, 3); for (int i = 0; i < n; i++) { float y = 0.12f + i * (h - 0.12f) / n, d = i == 0 ? 0f : 0.03f; Box(White * 0.93f, 0f, y - 0.022f, d, len, y, 0.375f, MATTE, true); Box(new Color(0.88f, 0.88f, 0.86f), 0f, y - 0.036f, d - 0.010f, len, y + 0.006f, d); for (float a = 0.06f; a < len - 0.10f; a += 0.34f) Price(a, y - 0.033f, d - 0.0115f); Goods(0f, len, y, d + 0.025f, 0.25f, (h - 0.12f) / n - 0.07f, packs); } f = q;
        }
        // the ends: a panel with the offer of the week
        for (int s = 0; s < 2; s++) { var q = s == 0 ? Put(0f, 0f, 0) : Put(0f, len, 2); Box(White * 0.95f, -0.40f, 0.11f, -0.012f, 0.40f, h, 0f); Print(Cell(86), -0.30f, h - 0.68f, 0.30f, h - 0.10f, -0.0135f); f = q; } Box(Red, -0.42f, h, -0.02f, 0.42f, h + 0.025f, len + 0.02f, MATTE, true); Hard(-0.42f, 0f, 0f, 0.42f, h, len); f = k;
    }
    // a shelf against a wall
    public void WallShelf(float x, float z, int rot, float w, float h, Color frame, Color[] set, float pitch = 0.16f, float depth = 0.36f)
    {
        var k = Put(x, z, rot); Box(frame * 0.92f, 0f, 0f, depth - 0.02f, w, h, depth); int up = Mathf.Max(1, Mathf.RoundToInt(w / 1.2f)); for (int i = 0; i <= up; i++) { float a = Mathf.Min(w - 0.022f, w * i / up); Box(frame, a, 0f, 0f, a + 0.022f, h, depth); } bool lib = set == books; int n = Mathf.Max(2, Mathf.RoundToInt(h / (lib ? 0.34f : 0.42f))); Box(frame * 0.8f, 0f, 0f, 0.02f, w, 0.07f, depth);
        for (int i = 0; i < n; i++) { float y = 0.08f + i * (h - 0.08f) / n; Box(frame * 1.06f, 0f, y - 0.022f, 0.006f, w, y, depth, MATTE, true); for (int j = 0; j < up; j++) { float a = w * j / up + 0.026f, b = w * (j + 1) / up; if (set == packs) { Box(White, a, y - 0.032f, -0.004f, b - 0.004f, y + 0.004f, 0.006f); for (float g = a + 0.05f; g < b - 0.12f; g += 0.38f) Price(g, y - 0.032f, -0.0055f, 0.065f); } Goods(a, b, y, 0.03f, depth - 0.08f, (h - 0.08f) / n - (lib ? 0.06f : 0.10f), set, pitch); } } Box(frame, 0f, h - 0.025f, 0f, w, h, depth, MATTE, true); Hard(0f, 0f, 0f, w, h, depth); f = k;
    }
    // printed sleeves that shine by themselves, inside lit glass
    void LabelLit(Rect u, float x, float y0, float y1, float z, float r) { int at = mb[PRINT].uv.Count; Label(u, x, y0, y1, z, r, 6, 0f, 200f); var uv = mb[PRINT].uv; for (int i = at; i < uv.Count; i++) { var q = uv[i]; q.x = q.x - 2f * Mathf.Floor(q.x * 0.5f) + 62f; uv[i] = q; } }
    void ColdCan(float x, float y, float z, int c) { Lathe(new Color(0.80f, 0.81f, 0.83f), x, y, z, 8, SCREEN, 0.0315f, 0f, 0.0315f, 0.112f, 0.026f, 0.118f, 0f, 0.118f); LabelLit(Cell(16 + c % 7), x, y + 0.006f, y + 0.108f, z, 0.032f); }
    // tall refrigerators with glass doors, lit inside
    public void Chillers(float x, float z, int rot, int doors)
    {
        var k = Put(x, z, rot); float w = doors * 0.75f; Box(Dark, 0f, 0f, 0.66f, w, 2.1f, 0.7f); Box(Dark, 0f, 0f, 0.02f, w, 0.13f, 0.7f); for (int i = 0; i < 5; i++) Box(Mid, 0.05f, 0.03f + i * 0.018f, 0.012f, w - 0.05f, 0.038f + i * 0.018f, 0.022f); Box(new Color(0.12f, 0.30f, 0.52f), 0f, 1.96f, -0.02f, w, 2.16f, 0.7f, GLOSS); Quad(new Color(0.80f, 0.90f, 1f), new Vector3(0f, 0.14f, 0.655f), new Vector3(0f, 1.95f, 0.655f), new Vector3(w, 1.95f, 0.655f), new Vector3(w, 0.14f, 0.655f), LAMP); Text("COLD DRINKS", CityArt.BLUE, w * 0.5f, 2.06f, -0.022f, 0, 0.11f, Mathf.Min(w, 1.6f));
        for (int d = 0; d <= doors; d++) { float a = Mathf.Min(d * 0.75f, w - 0.04f); Box(Dark, a, 0.13f, 0f, a + 0.04f, 1.96f, 0.66f); } for (int d = 0; d < doors; d++) for (int i = 0; i < 5; i++)
        {
            float y = 0.17f + i * 0.355f, a0 = d * 0.75f + 0.05f; Box(White, a0, y - 0.012f, 0.08f, a0 + 0.69f, y, 0.64f, SCREEN); int row = (d * 5 + i * 3 + floor) % 12; for (int j = 0; j < 9; j++)
            {
                float cx = a0 + 0.04f + j * 0.0765f, cz = 0.14f; int c = row + j / 3; if (i == 3 || i == 4) { for (int s = 0; s < 2; s++) ColdCan(cx, y + s * 0.122f, cz, c); continue; }
                float h = i == 2 ? 0.20f : 0.225f; Color liq = (c % 4) switch { 0 => new Color(0.72f, 0.86f, 0.94f), 1 => new Color(0.28f, 0.56f, 0.90f), 2 => new Color(0.95f, 0.90f, 0.74f), _ => new Color(0.94f, 0.55f, 0.14f) }; Lathe(liq, cx, y, cz, 8, SCREEN, 0.031f, 0f, 0.031f, h * 0.62f, 0.013f, h * 0.88f); Lathe(c % 2 == 0 ? White : Red, cx, y + h * 0.88f, cz, 8, SCREEN, 0.015f, 0f, 0.015f, h * 0.1f, 0f, h * 0.1f); LabelLit(Cell(24 + c % 4), cx, y + h * 0.18f, y + h * 0.56f, cz, 0.0315f);
            }
        }
        for (int d = 0; d < doors; d++) { float a = d * 0.75f + 0.04f, b = d * 0.75f + 0.74f; GlassX(0.004f, a, b, 0.14f, 1.95f); foreach (float q in new[] { a, b - 0.025f }) Box(Mid, q, 0.14f, -0.012f, q + 0.025f, 1.95f, 0.008f, GLOSS); foreach (float q in new[] { 0.14f, 1.925f }) Box(Mid, a, q, -0.012f, b, q + 0.025f, 0.008f, GLOSS, true); Handle(new Vector3(b - 0.045f, 0.80f, -0.012f), new Vector3(b - 0.045f, 1.30f, -0.012f), 0.038f, 0.008f); } Hard(0f, 0f, 0f, w, 2.15f, 0.7f); f = k;
    }
    // a counter w wide with its till; customers stand at -z, the keeper behind it
    public void Counter(float x, float z, int rot, float w, Color body, Color top, bool till = true, float h = 1.02f, float depth = 0.6f)
    {
        var k = Put(x, z, rot); float q = w * 0.5f; Block(body, -q, 0f, 0f, q, h - 0.05f, depth); Box(Dark, -q, 0f, -0.004f, q, 0.09f, 0f); int n = Mathf.Max(1, Mathf.RoundToInt(w / 0.9f)); for (int i = 0; i < n; i++) { float a = -q + w * i / n + 0.012f, b = -q + w * (i + 1) / n - 0.012f; Box(body * 1.12f, a, 0.12f, -0.016f, b, h - 0.075f, 0f); Box(body * 0.96f, a + 0.07f, 0.19f, -0.020f, b - 0.07f, h - 0.145f, -0.012f); }
        int was = skin; if (skin < 0 && Skin(top) == PAINT) skin = MARBLE; Plate(top, -q - 0.03f, h - 0.05f, -0.05f, q + 0.03f, h, depth + 0.03f, 0.02f, GLOSS, 0.009f); skin = was; if (till) Till(Mathf.Min(q - 0.3f, 0.35f), h, 0.32f); f = k;
    }
    // a till: drawer, screen for the keeper, a small display for the customer, a card reader, a receipt
    public void Till(float a, float h, float z)
    {
        Box(Dark, a - 0.19f, h, z - 0.16f, a + 0.19f, h + 0.085f, z + 0.18f); Tube(Dark, 0.018f, 8, GLOSS, new Vector3(a, h + 0.085f, z), new Vector3(a, h + 0.20f, z - 0.01f)); Box(Dark, a - 0.17f, h + 0.19f, z - 0.035f, a + 0.17f, h + 0.42f, z - 0.012f, GLOSS, true); Print(Cell(74), new Vector3(a + 0.16f, h + 0.20f, z - 0.0105f), new Vector3(a + 0.16f, h + 0.41f, z - 0.0105f), new Vector3(a - 0.16f, h + 0.41f, z - 0.0105f), new Vector3(a - 0.16f, h + 0.20f, z - 0.0105f), true);
        Tube(Dark, 0.009f, 6, GLOSS, new Vector3(a + 0.13f, h + 0.085f, z - 0.10f), new Vector3(a + 0.13f, h + 0.24f, z - 0.10f)); Box(Dark, a + 0.06f, h + 0.23f, z - 0.115f, a + 0.20f, h + 0.28f, z - 0.085f, GLOSS, true); Box(new Color(0.35f, 0.95f, 0.75f), a + 0.07f, h + 0.24f, z - 0.118f, a + 0.19f, h + 0.27f, z - 0.114f, SCREEN); Plate(Dark, a - 0.47f, h, z - 0.22f, a - 0.39f, h + 0.028f, z - 0.05f, 0.015f, GLOSS, 0.006f); Box(new Color(0.55f, 0.80f, 0.70f), a - 0.46f, h + 0.027f, z - 0.10f, a - 0.40f, h + 0.030f, z - 0.065f, SCREEN); for (int i = 0; i < 9; i++) Box(White, a - 0.459f + i % 3 * 0.021f, h + 0.027f, z - 0.205f + i / 3 * 0.024f, a - 0.443f + i % 3 * 0.021f, h + 0.031f, z - 0.188f + i / 3 * 0.024f); Box(White, a - 0.30f, h, z - 0.10f, a - 0.24f, h + 0.002f, z + 0.05f);
    }
    // clothes on a rail, 'len' along x: a run of one kind after the other, each seen as neck, shoulders and hem on its hanger
    public void Rail(float x, float z, int rot, float len, bool wall)
    {
        var k = Put(x, z, rot); const float y = 1.5f; Tube(Steel, 0.013f, 8, GLOSS, Bend(0.05f, new Vector3(0.02f, 0.03f, 0.3f), new Vector3(0.02f, y, 0.3f), new Vector3(len - 0.02f, y, 0.3f), new Vector3(len - 0.02f, 0.03f, 0.3f))); if (!wall) foreach (float a in new[] { 0.02f, len - 0.02f }) Tube(Steel, 0.013f, 8, GLOSS, new Vector3(a, 0.02f, 0.06f), new Vector3(a, 0.02f, 0.54f));
        Color c = Any(cloth); int left = 0, was = As(CLOTH); float low = 0.72f; var q = mb[MATTE]; var o = new Vector2[5]; for (float a = 0.09f; a < len - 0.08f; a += 0.062f)
        {
            if (left-- <= 0) { c = Any(cloth); left = rnd.Next(3, 8); low = Rnd(0.62f, 0.95f); } float d = Rnd(0.205f, 0.225f), w = Rnd(0.017f, 0.024f), yb = y - low, m = a + Rnd(-0.008f, 0.008f); Color g = c * Rnd(0.90f, 1.06f); float ink = Ink(g); Near(W(a, 1.1f, 0.3f)); o[0] = new Vector2(0.05f, y - 0.055f); o[1] = new Vector2(d, y - 0.125f); o[2] = new Vector2(d * 1.02f, y - 0.36f); o[3] = new Vector2(d * 0.86f, yb + 0.05f); o[4] = new Vector2(d * 0.90f, yb);
            for (int s = 0; s < 2; s++)
            {
                float e = s == 0 ? -w : w, sg = s == 0 ? -1f : 1f; int at = q.v.Count; for (int i = 0; i < 5; i++) { float b = i == 0 ? 0.3f : 1f; Point(q, W(m + e * b, o[i].y, 0.3f - o[i].x), Way(new Vector3(sg, 0f, -0.8f).normalized), ink, MATTE); Point(q, W(m + e * b * 1.25f, o[i].y, 0.3f), Way(new Vector3(sg, 0f, 0f)), ink, MATTE); Point(q, W(m + e * b, o[i].y, 0.3f + o[i].x), Way(new Vector3(sg, 0f, 0.8f).normalized), ink, MATTE); }
                for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) { int p0 = at + i * 3 + j, p1 = p0 + 3; if (s == 0) { q.t.Add(p0); q.t.Add(p0 + 1); q.t.Add(p1); q.t.Add(p0 + 1); q.t.Add(p1 + 1); q.t.Add(p1); } else { q.t.Add(p0); q.t.Add(p1); q.t.Add(p0 + 1); q.t.Add(p0 + 1); q.t.Add(p1); q.t.Add(p1 + 1); } }
            }
            Quad(g * 0.9f, new Vector3(m - w, yb, 0.3f - d * 0.9f), new Vector3(m - w, y - 0.12f, 0.3f - d), new Vector3(m + w, y - 0.12f, 0.3f - d), new Vector3(m + w, yb, 0.3f - d * 0.9f)); Quad(g * 0.9f, new Vector3(m + w, yb, 0.3f + d * 0.9f), new Vector3(m + w, y - 0.12f, 0.3f + d), new Vector3(m - w, y - 0.12f, 0.3f + d), new Vector3(m - w, yb, 0.3f + d * 0.9f)); As(STEEL); Rod(Steel, a, y - 0.06f, 0.3f, a, y + 0.016f, 0.3f, 0.002f, -1f, 4, GLOSS, false); As(CLOTH);
        }
        As(was); Hard(0f, 0f, 0.06f, len, y, 0.54f); f = k;
    }
    public void TableOfClothes(float x, float z, int rot, float w = 1.6f) { Table(x, z, rot, w, 0.9f, 0.78f, Oak, Teak); var k = Put(x, z, rot, 0.78f); int was = As(CLOTH); for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) { float a = -w * 0.5f + 0.08f + i * (w - 0.1f) / 4f, b = -0.4f + j * 0.42f; Color c = Any(cloth); int n = rnd.Next(2, 6); for (int s = 0; s < n; s++) { float o = Rnd(-0.006f, 0.006f); Pillow(c * (0.93f + 0.04f * (s % 3)), a + o, s * 0.040f, b + o, a + 0.30f + o, s * 0.040f + 0.048f, b + 0.35f + o, 0.22f, 0.5f, MATTE, 14, 4); } Box(c * 0.7f, a + 0.11f, n * 0.040f + 0.003f, b + 0.02f, a + 0.19f, n * 0.040f + 0.011f, b + 0.06f); } As(was); f = k; }
    // a figure without a face that wears something
    public void Dummy(float x, float z, int rot)
    {
        var k = Put(x, z, rot); Color a = Any(cloth), b = Any(cloth), s = new Color(0.86f, 0.84f, 0.81f); Lathe(Steel, 0f, 0f, 0f, 20, GLOSS, 0.19f, 0f, 0.19f, 0.008f, 0.17f, 0.018f, 0f, 0.022f); int was = As(CLOTH); foreach (float q in new[] { -1f, 1f }) { TubeOf(b, 0.062f, 0.088f, 12, MATTE, new[] { new Vector3(q * 0.10f, 0.10f, 0.01f), new Vector3(q * 0.095f, 0.50f, -0.01f), new Vector3(q * 0.088f, 0.90f, 0f) }, 3); Pillow(Dark, q * 0.10f - 0.045f, 0.018f, -0.17f, q * 0.10f + 0.045f, 0.10f, 0.07f, 0.6f, 0.6f, GLOSS, 12, 6); }
        Pillow(b, -0.165f, 0.80f, -0.105f, 0.165f, 1.02f, 0.105f, 0.75f, 0.6f, MATTE, 16, 8); Pillow(a, -0.17f, 0.90f, -0.105f, 0.17f, 1.52f, 0.105f, 0.72f, 0.42f, MATTE, 18, 12); Pillow(a, -0.225f, 1.30f, -0.085f, 0.225f, 1.50f, 0.085f, 0.8f, 0.7f, MATTE, 16, 8); foreach (float q in new[] { -1f, 1f }) { TubeOf(a, 0.058f, 0.050f, 10, MATTE, new[] { new Vector3(q * 0.195f, 1.42f, 0f), new Vector3(q * 0.245f, 1.17f, 0.01f) }, 2); As(PAINT); TubeOf(s, 0.036f, 0.026f, 10, GLOSS, new[] { new Vector3(q * 0.245f, 1.18f, 0.01f), new Vector3(q * 0.262f, 0.97f, -0.05f), new Vector3(q * 0.25f, 0.82f, -0.10f) }, 3); As(CLOTH); }
        As(PAINT); Lathe(s, 0f, 1.47f, 0f, 14, GLOSS, 0.060f, 0f, 0.048f, 0.06f, 0.050f, 0.12f); Ball(s, 0f, 1.69f, -0.005f, 0.078f, 0.115f, 0.098f, 16, GLOSS); As(was); Hard(-0.2f, 0f, -0.2f, 0.2f, 1.7f, 0.2f); f = k;
    }
    public void FittingRoom(float x, float z, int rot, Color curtain) { var k = Put(x, z, rot); Block(White, 0f, 0f, 0f, 0.05f, 2.1f, 1.1f); Block(White, 1.05f, 0f, 0f, 1.1f, 2.1f, 1.1f); Tube(Steel, 0.012f, 8, GLOSS, new Vector3(0f, 2.0f, 0.03f), new Vector3(1.1f, 2.0f, 0.03f)); Drape(curtain, 0.06f, 1.04f, 0.12f, 1.98f, 0.04f, 9, 0.028f, true); for (int i = 0; i < 9; i++) LatheOn(Steel, new Vector3(0.11f + i * 0.11f, 2.0f, 0.03f), Vector3.right, 8, GLOSS, 0.020f, 0f, 0.022f, 0.002f, 0.020f, 0.004f); Hard(0f, 0f, 0f, 1.1f, 2f, 0.06f); f = k; }
    public void Vending(float x, float z, int rot)
    {
        var k = Put(x, z, rot); float e0 = Edge; Edge = 0.02f; Block(Red, -0.45f, 0.05f, 0f, 0.45f, 1.85f, 0.75f, GLOSS); Edge = e0; Box(Dark, -0.42f, 0f, 0.03f, 0.42f, 0.06f, 0.72f); Box(Dark, -0.40f, 0.70f, -0.010f, 0.20f, 1.76f, 0.002f, GLOSS); Quad(new Color(0.85f, 0.92f, 1f), new Vector3(-0.385f, 0.715f, -0.0115f), new Vector3(-0.385f, 1.745f, -0.0115f), new Vector3(0.185f, 1.745f, -0.0115f), new Vector3(0.185f, 0.715f, -0.0115f), LAMP);
        for (int i = 0; i < 4; i++) { float y = 0.735f + i * 0.255f; Box(White, -0.38f, y - 0.010f, -0.070f, 0.18f, y, -0.012f, SCREEN); for (int j = 0; j < 7; j++) { float cx = -0.345f + j * 0.079f; ColdCan(cx, y, -0.042f, i * 2 + j / 2); Box(j % 3 == 0 ? new Color(0.3f, 1f, 0.5f) : new Color(1f, 0.9f, 0.6f), cx - 0.012f, y - 0.034f, -0.014f, cx + 0.012f, y - 0.018f, -0.0115f, SCREEN); } }
        GlassX(-0.078f, -0.395f, 0.195f, 0.70f, 1.76f); foreach (float a in new[] { -0.40f, 0.19f }) Box(Dark, a, 0.70f, -0.082f, a + 0.010f, 1.76f, -0.01f, GLOSS); foreach (float y in new[] { 0.692f, 1.755f }) Box(Dark, -0.40f, y, -0.082f, 0.20f, y + 0.010f, -0.01f, GLOSS, true); Text("ICE COLD", CityArt.RED, -0.10f, 0.61f, -0.004f, 0, 0.075f, 0.56f); Box(new Color(0.06f, 0.06f, 0.07f), -0.36f, 0.24f, -0.006f, 0.16f, 0.48f, 0f); Box(Mid, -0.35f, 0.33f, -0.012f, 0.15f, 0.475f, -0.005f, GLOSS);
        Box(Dark, 0.25f, 0.88f, -0.012f, 0.41f, 1.52f, 0f, GLOSS); Box(new Color(0.35f, 0.9f, 1f), 0.27f, 1.40f, -0.015f, 0.39f, 1.47f, -0.011f, SCREEN); for (int i = 0; i < 12; i++) Box(Mid, 0.275f + i % 3 * 0.040f, 1.18f + i / 3 * 0.045f, -0.016f, 0.303f + i % 3 * 0.040f, 1.21f + i / 3 * 0.045f, -0.011f, GLOSS); Box(Steel, 0.28f, 1.08f, -0.018f, 0.38f, 1.12f, -0.010f, GLOSS); Box(new Color(0.03f, 0.03f, 0.03f), 0.30f, 1.095f, -0.0195f, 0.36f, 1.103f, -0.0175f); Print(Cell(86), 0.24f, 0.30f, 0.42f, 0.50f, -0.003f); f = k;
    }

    // ---------- work ----------
    public void Desk(float x, float z, int rot, float w = 1.4f, bool screen = true)
    {   // whoever works at it sits at +z and looks to -z
        var k = Put(x, z, rot); float q = w * 0.5f; Plate(Pine, -q, 0.712f, -0.35f, q, 0.74f, 0.35f, 0.012f, MATTE, 0.005f); foreach (float a in new[] { -q + 0.05f, q - 0.05f }) { Box(Mid, a - 0.02f, 0.03f, -0.02f, a + 0.02f, 0.712f, 0.02f, GLOSS); Box(Mid, a - 0.02f, 0f, -0.31f, a + 0.02f, 0.03f, 0.31f, GLOSS); Box(Mid, a - 0.02f, 0.685f, -0.31f, a + 0.02f, 0.712f, 0.31f, GLOSS, true); } Box(Grey, -q + 0.07f, 0.34f, -0.30f, q - 0.07f, 0.69f, -0.285f, MATTE, true); if (w > 1.35f) { Box(Grey, q - 0.47f, 0.06f, -0.10f, q - 0.08f, 0.62f, 0.31f); for (int i = 0; i < 3; i++) Box(White, q - 0.465f, 0.075f + i * 0.18f, 0.308f, q - 0.085f, 0.245f + i * 0.18f, 0.320f); } Hard(-q, 0f, -0.35f, q, 0.74f, 0.35f);
        if (screen)
        {
            Lathe(Dark, 0f, 0.74f, -0.17f, 14, GLOSS, 0.10f, 0f, 0.10f, 0.008f, 0.03f, 0.016f); Tube(Dark, 0.012f, 6, GLOSS, new Vector3(0f, 0.75f, -0.17f), new Vector3(0f, 0.98f, -0.17f)); Box(Dark, -0.275f, 0.86f, -0.165f, 0.275f, 1.185f, -0.145f, GLOSS, true); bool on = rnd.Next(5) > 0; Print(on ? Cell(73 + rnd.Next(3), 0f, 0.35f, 1f, 1f) : Cell(47, 0.02f, 0.02f, 0.06f, 0.06f), new Vector3(0.265f, 0.873f, -0.1435f), new Vector3(0.265f, 1.176f, -0.1435f), new Vector3(-0.265f, 1.176f, -0.1435f), new Vector3(-0.265f, 0.873f, -0.1435f), on);
            Plate(Dark, -0.21f, 0.74f, 0.05f, 0.21f, 0.756f, 0.18f, 0.012f, MATTE, 0.005f); for (int r = 0; r < 4; r++) Box(Mid, -0.198f, 0.7555f, 0.060f + r * 0.029f, 0.198f, 0.759f, 0.083f + r * 0.029f); Pillow(Dark, 0.26f, 0.74f, 0.07f, 0.32f, 0.772f, 0.175f, 0.8f, 0.8f, GLOSS, 10, 6);
        }
        if (rnd.Next(2) == 0) { int n = rnd.Next(2, 7); for (int i = 0; i < n; i++) { float o = Rnd(-0.008f, 0.008f); Box(i % 3 == 2 ? Any(packs) : White, 0.38f + o, 0.74f + i * 0.012f, -0.24f + o, 0.59f + o, 0.7515f + i * 0.012f, 0.06f + o); } } if (rnd.Next(3) == 0) Mug(-0.45f, 0.74f, 0.1f, Any(packs)); if (rnd.Next(4) == 0) { Lathe(Dark, -0.55f, 0.74f, -0.2f, 10, MATTE, 0.036f, 0f, 0.038f, 0.10f, 0.034f, 0.10f, 0.034f, 0.02f); for (int i = 0; i < 4; i++) Rod(Any(packs), -0.55f, 0.76f, -0.2f, -0.55f + Rnd(-0.03f, 0.03f), 0.90f, -0.2f + Rnd(-0.03f, 0.03f), 0.0035f, -1f, 5); } f = k;
    }
    public void Cabinet(float x, float z, int rot, float w, float h, Color c) { var k = Put(x, z, rot); Block(c * 0.92f, 0f, 0f, 0.004f, w, h, 0.45f); int nx = Mathf.Max(1, Mathf.RoundToInt(w / 0.45f)), ny = Mathf.Max(1, Mathf.RoundToInt(h / 0.42f)); for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) { float a = w * i / nx, b = 0.03f + (h - 0.04f) * j / ny, a1 = a + w / nx, b1 = 0.03f + (h - 0.04f) * (j + 1) / ny, m = (a + a1) * 0.5f; Box(c * 1.06f, a + 0.005f, b + 0.004f, -0.014f, a1 - 0.005f, b1 - 0.004f, 0.006f, GLOSS); Handle(new Vector3(m - 0.055f, b1 - 0.065f, -0.014f), new Vector3(m + 0.055f, b1 - 0.065f, -0.014f), 0.02f, 0.0045f); Box(White, m - 0.035f, b1 - 0.045f, -0.0165f, m + 0.035f, b1 - 0.020f, -0.013f); } f = k; }
    public void Lockers(float x, float z, int rot, int n, Color c) { var k = Put(x, z, rot); Block(c * 0.85f, 0f, 0.06f, 0.004f, n * 0.4f, 1.85f, 0.5f); Box(Dark, 0.01f, 0f, 0.03f, n * 0.4f - 0.01f, 0.06f, 0.48f); for (int i = 0; i < n; i++) { float a = i * 0.4f; Box(c * 1.06f, a + 0.006f, 0.075f, -0.014f, a + 0.394f, 1.84f, 0.006f, GLOSS); foreach (float y in new[] { 0.22f, 1.55f }) for (int j = 0; j < 5; j++) Box(Dark, a + 0.10f, y + j * 0.032f, -0.0155f, a + 0.30f, y + 0.010f + j * 0.032f, -0.012f); Box(Steel, a + 0.325f, 0.93f, -0.024f, a + 0.350f, 1.05f, -0.012f, GLOSS); Lathe(Gold, a + 0.337f, 0.89f, -0.030f, 8, GLOSS, 0.012f, 0f, 0.012f, 0.022f, 0f, 0.024f); Box(White, a + 0.15f, 1.42f, -0.0165f, a + 0.25f, 1.46f, -0.013f); } f = k; }
    public void Bench(float x, float z, int rot, float w, Color c) { var k = Put(x, z, rot); float q = w * 0.5f; for (int i = 0; i < 4; i++) Box(c, -q, 0.415f, -0.19f + i * 0.097f, q, 0.45f, -0.10f + i * 0.097f, MATTE, true); foreach (float a in new[] { -q + 0.13f, q - 0.13f }) Tube(Dark, 0.016f, 8, GLOSS, Bend(0.05f, new Vector3(a, 0.01f, -0.16f), new Vector3(a, 0.40f, -0.14f), new Vector3(a, 0.40f, 0.14f), new Vector3(a, 0.01f, 0.16f))); Hard(-q, 0f, -0.19f, q, 0.45f, 0.19f); f = k; }
    // a row of n joined seats that look to -z
    public void Seats(float x, float z, int rot, int n, Color c)
    {
        var k = Put(x, z, rot); float w = n * 0.56f, q = w * 0.5f; for (int i = 0; i < n; i++) { float a = -q + i * 0.56f; Pillow(c, a + 0.04f, 0.405f, -0.22f, a + 0.52f, 0.452f, 0.20f, 0.35f, 0.5f, GLOSS, 14, 6); var t = Put(a + 0.28f, 0f); Curved(c, 0.235f, 0.215f, 0.48f, 0.88f, 0.175f, 0.05f, 0.035f, 0.014f, GLOSS); f = t; if (i > 0) Tube(Steel, 0.010f, 6, GLOSS, Bend(0.03f, new Vector3(a, 0.38f, 0.14f), new Vector3(a, 0.64f, 0.14f), new Vector3(a, 0.64f, -0.12f), new Vector3(a, 0.60f, -0.14f))); }
        Box(Steel, -q + 0.02f, 0.345f, -0.02f, q - 0.02f, 0.40f, 0.04f, GLOSS, true); foreach (float a in new[] { -q + 0.22f, q - 0.22f }) { Tube(Steel, 0.018f, 8, GLOSS, new Vector3(a, 0.03f, 0.01f), new Vector3(a, 0.36f, 0.01f)); Tube(Steel, 0.015f, 8, GLOSS, new Vector3(a, 0.018f, -0.22f), new Vector3(a, 0.03f, 0.01f), new Vector3(a, 0.018f, 0.24f)); } Hard(-q, 0f, -0.22f, q, 0.6f, 0.23f); f = k;
    }
    public void SitOn(float x, float z, int rot, Who who, float y = 0.45f, Human.Thing holds = Human.Thing.None) => Person(x, z, rot, who, false, true, y, holds);   // rot: the way the seat's back is turned, as for the seat itself
    // posts with a belt between them, from x0 to x1
    public void Queue(float x0, float z0, float x1, float z1)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt((Mathf.Abs(x1 - x0) + Mathf.Abs(z1 - z0)) / 1.6f)); Vector3 A = new Vector3(x0, 0f, z0), B = new Vector3(x1, 0f, z1), up = Vector3.up; for (int i = 0; i <= n; i++)
        {
            Vector3 p1 = Vector3.Lerp(A, B, i / (float)n); Lathe(Steel, p1.x, 0f, p1.z, 18, GLOSS, 0.165f, 0f, 0.165f, 0.012f, 0.12f, 0.035f, 0.030f, 0.055f, 0.024f, 0.08f, 0.024f, 0.90f, 0.033f, 0.905f, 0.033f, 0.965f, 0.02f, 0.985f, 0f, 0.988f); if (i == 0) continue; Vector3 p0 = Vector3.Lerp(A, B, (i - 1f) / n); int was = As(CLOTH);
            for (int j = 0; j < 6; j++) { float s0 = j / 6f, s1 = (j + 1) / 6f, y0 = 0.935f - 0.14f * s0 * (1f - s0), y1 = 0.935f - 0.14f * s1 * (1f - s1); Vector3 a = Vector3.Lerp(p0, p1, s0), b = Vector3.Lerp(p0, p1, s1); Quad(Blue, a + up * (y0 - 0.05f), a + up * y0, b + up * y1, b + up * (y1 - 0.05f)); Quad(Blue, b + up * (y1 - 0.05f), b + up * y1, a + up * y0, a + up * (y0 - 0.05f)); } As(was);
        }
        if (Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0)) Hard(x0, 0f, z0 - 0.04f, x1, 0.95f, z0 + 0.04f); else Hard(x0 - 0.04f, 0f, z0, x0 + 0.04f, 0.95f, z1);
    }
    // a notice board with its papers pinned on
    static readonly int[] pinned = { 64, 65, 66, 67, 69, 70, 45, 46 };
    public void Board(float x, float y, float z, int rot, float w, float h, Color back)
    {
        Hung(x, y, z, rot, w, h); var k = Put(x, z, rot, y); Box(Oak, -w * 0.5f, 0f, -0.028f, w * 0.5f, h, 0f, MATTE, true); int was = As(CLOTH); Box(back, -w * 0.5f + 0.03f, 0.03f, -0.031f, w * 0.5f - 0.03f, h - 0.03f, -0.024f); As(was); int c = rnd.Next(8); for (float a = -w * 0.5f + 0.09f; a < w * 0.5f - 0.26f; a += 0.33f) for (float b = 0.09f; b < h - 0.30f; b += 0.34f) { if (rnd.Next(6) == 0) continue; float s = Rnd(0.22f, 0.29f), px = a + Rnd(-0.015f, 0.015f), g = Rnd(-0.012f, 0.012f); Print(Cell(pinned[c++ % 8]), new Vector3(px, b, -0.033f), new Vector3(px - g, b + s, -0.033f), new Vector3(px + s - g, b + s + g, -0.033f), new Vector3(px + s, b + g, -0.033f)); Knob(Any(packs), px + s * 0.5f, b + s - 0.015f, -0.02f); } f = k;
    }

    // ---------- hospital, police ----------
    public void WardBed(float x, float z, int rot, Color curtain)
    {   // head at +z
        var k = Put(x, z, rot); Box(Steel, -0.45f, 0.36f, 0.02f, 0.45f, 0.42f, 2.03f, GLOSS, true); foreach (float a in new[] { -0.38f, 0.38f }) foreach (float q in new[] { 0.16f, 1.88f }) { Tube(Steel, 0.017f, 8, GLOSS, new Vector3(a, 0.10f, q), new Vector3(a, 0.38f, q)); LatheOn(Dark, new Vector3(a - 0.014f, 0.055f, q), Vector3.right, 12, GLOSS, 0.02f, 0f, 0.055f, 0f, 0.055f, 0.028f, 0.02f, 0.028f); }
        int was = As(CLOTH); Pillow(White, -0.445f, 0.40f, 0.02f, 0.445f, 0.575f, 2.02f, 0.14f, 0.35f, MATTE, 20, 8); Pillow(Sky, -0.462f, 0.40f, 0f, 0.462f, 0.60f, 1.28f, 0.14f, 0.4f, MATTE, 20, 8); Pillow(White, -0.466f, 0.44f, 1.16f, 0.466f, 0.612f, 1.36f, 0.2f, 0.5f, MATTE, 16, 6); Pillow(White * 1.04f, -0.30f, 0.555f, 1.52f, 0.30f, 0.71f, 1.94f, 0.55f, 0.85f, MATTE, 18, 8); As(was); Plate(Cream, -0.47f, 0.40f, 2.05f, 0.47f, 1.06f, 2.085f, 0.01f, GLOSS); Plate(Cream, -0.47f, 0.40f, -0.04f, 0.47f, 0.82f, -0.005f, 0.01f, GLOSS); Print(Cell(74, 0f, 0.2f, 0.8f, 1f), -0.15f, 0.50f, 0.15f, 0.76f, -0.042f);
        foreach (float e in new[] { -0.485f, 0.485f }) { Tube(Steel, 0.012f, 8, GLOSS, Bend(0.06f, new Vector3(e, 0.42f, 0.72f), new Vector3(e, 0.77f, 0.72f), new Vector3(e, 0.77f, 1.62f), new Vector3(e, 0.42f, 1.62f))); foreach (float q in new[] { 1.02f, 1.32f }) Tube(Steel, 0.007f, 6, GLOSS, new Vector3(e, 0.43f, q), new Vector3(e, 0.76f, q)); }
        // the drip with its bag and tube, the monitor, the locker with a jug
        Tube(Steel, 0.010f, 8, GLOSS, new Vector3(0.72f, 0.05f, 1.9f), new Vector3(0.72f, 1.92f, 1.9f)); for (int i = 0; i < 4; i++) { float g = i * 1.571f; Tube(Steel, 0.009f, 6, GLOSS, new Vector3(0.72f, 0.06f, 1.9f), new Vector3(0.72f + Mathf.Cos(g) * 0.20f, 0.025f, 1.9f + Mathf.Sin(g) * 0.20f)); } Tube(Steel, 0.005f, 5, GLOSS, new Vector3(0.64f, 1.88f, 1.9f), new Vector3(0.72f, 1.92f, 1.9f), new Vector3(0.80f, 1.88f, 1.9f)); Pillow(new Color(0.86f, 0.92f, 0.94f), 0.59f, 1.58f, 1.875f, 0.69f, 1.84f, 1.925f, 0.5f, 0.5f, GLOSS, 12, 6); Tube(new Color(0.85f, 0.88f, 0.88f), 0.0025f, 4, GLOSS, new Vector3(0.64f, 1.58f, 1.9f), new Vector3(0.66f, 1.2f, 1.86f), new Vector3(0.56f, 0.9f, 1.75f), new Vector3(0.38f, 0.66f, 1.45f));
        Tube(Mid, 0.012f, 8, GLOSS, new Vector3(-0.12f, 1.06f, 2.09f), new Vector3(-0.12f, 1.4f, 2.09f)); Box(Dark, -0.33f, 1.34f, 2.04f, 0.09f, 1.65f, 2.10f, GLOSS, true); Print(Cell(78), -0.31f, 1.36f, 0.07f, 1.63f, 2.0385f, true); Block(White, -0.98f, 0.04f, 1.65f, -0.60f, 0.8f, 2.05f, GLOSS); for (int i = 0; i < 2; i++) { float y = 0.08f + i * 0.36f; Box(White, -0.97f, y, 1.636f, -0.61f, y + 0.34f, 1.652f, GLOSS); Handle(new Vector3(-0.85f, y + 0.28f, 1.636f), new Vector3(-0.73f, y + 0.28f, 1.636f), 0.02f); } Lathe(new Color(0.70f, 0.84f, 0.88f), -0.86f, 0.8f, 1.86f, 14, GLOSS, 0.05f, 0f, 0.055f, 0.16f, 0.048f, 0.18f, 0.045f, 0.16f); Mug(-0.72f, 0.8f, 1.80f, White);
        Tube(Steel, 0.012f, 8, GLOSS, new Vector3(1.12f, 2.2f, 0f), new Vector3(1.12f, 2.2f, 2.1f)); var t = Put(1.12f, 2.1f, 1); Drape(curtain, 0.02f, 0.86f, 0.35f, 2.19f, 0f, 9, 0.03f, true); f = t; Hard(-0.48f, 0f, 0f, 0.48f, 0.7f, 2.1f); f = k;
    }
    // iron bars from x0 to x1 with an opening
    public void Bars(float z, float x0, float x1, float h, float way0, float way1)
    {
        for (float x = x0; x <= x1 + 0.001f; x += 0.12f) { if (x > way0 && x < way1) continue; Rod(Mid, x, 0f, z, x, h, z, 0.014f, -1f, 6, GLOSS, false); } foreach (float y in new[] { 0.06f, 1.1f, h - 0.04f }) { if (way0 > x0) Box(Mid, x0, y - 0.02f, z - 0.02f, y > h - 0.1f ? x1 : way0, y + 0.02f, z + 0.02f); if (way1 < x1 && y < h - 0.1f) Box(Mid, way1, y - 0.02f, z - 0.02f, x1, y + 0.02f, z + 0.02f); }
        for (float x = way0; x <= way1; x += 0.12f) Rod(Mid, x - (way1 - way0), 0f, z + 0.07f, x - (way1 - way0), h - 0.06f, z + 0.07f, 0.014f, -1f, 6, GLOSS, false); if (way0 > x0) Hard(x0, 0f, z - 0.03f, way0, h, z + 0.08f); if (way1 < x1) Hard(way1, 0f, z - 0.03f, x1, h, z + 0.03f);   // the gate stands open, slid behind the bars
    }

    // ---------- the gym, the workshop, the dealer ----------
    public void Treadmill(float x, float z, int rot)
    {
        var k = Put(x, z, rot); float e0 = Edge; Edge = 0.02f; foreach (float e in new[] { -0.38f, 0.265f }) Box(Dark, e, 0.02f, -0.9f, e + 0.115f, 0.165f, 0.9f, MATTE, true); Box(Dark, -0.36f, 0.02f, -0.98f, 0.36f, 0.24f, -0.72f, GLOSS, true); Edge = e0; int was = As(RUBBER); Box(new Color(0.09f, 0.09f, 0.095f), -0.268f, 0.05f, -0.76f, 0.268f, 0.168f, 0.88f); As(was); LatheOn(Mid, new Vector3(-0.26f, 0.105f, 0.88f), Vector3.right, 12, GLOSS, 0.055f, 0f, 0.055f, 0.52f);
        foreach (float a in new[] { -0.35f, 0.35f }) { Tube(Steel, 0.028f, 10, GLOSS, new Vector3(a, 0.16f, -0.80f), new Vector3(a, 0.72f, -0.83f), new Vector3(a, 1.20f, -0.88f)); Tube(Dark, 0.020f, 8, MATTE, Bend(0.06f, new Vector3(a, 1.02f, -0.86f), new Vector3(a, 1.0f, -0.34f), new Vector3(a, 0.86f, -0.30f))); } Pillow(Dark, -0.42f, 1.14f, -0.95f, 0.42f, 1.44f, -0.84f, 0.3f, 0.4f, GLOSS, 18, 8); Print(Cell(79), new Vector3(0.20f, 1.20f, -0.838f), new Vector3(0.20f, 1.38f, -0.838f), new Vector3(-0.20f, 1.38f, -0.838f), new Vector3(-0.20f, 1.20f, -0.838f), true); Box(Red, -0.03f, 1.155f, -0.840f, 0.03f, 1.18f, -0.832f, GLOSS, true); Hard(-0.4f, 0f, -0.92f, 0.4f, 0.17f, 0.9f); Hard(-0.4f, 0f, -0.95f, 0.4f, 1.4f, -0.8f); f = k;
    }
    void Disk(float x, float y, float z, float e, float r, float t) { int was = As(RUBBER); LatheOn(Dark, new Vector3(x, y, z), new Vector3(e, 0f, 0f), 26, MATTE, 0.03f, 0f, r * 0.88f, 0f, r, t * 0.15f, r, t * 0.85f, r * 0.88f, t, r * 0.6f, t * 0.8f, 0.05f, t); As(was); }
    public void WeightBench(float x, float z, int rot)
    {
        var k = Put(x, z, rot); int was = As(LEATHER); Pillow(Dark, -0.15f, 0.38f, -0.62f, 0.15f, 0.47f, 0.10f, 0.25f, 0.5f, GLOSS, 16, 6); Pillow(Dark, -0.15f, 0.38f, 0.10f, 0.15f, 0.47f, 0.66f, 0.25f, 0.5f, GLOSS, 16, 6); As(was); Color fr = new Color(0.72f, 0.56f, 0.10f); Box(fr, -0.03f, 0.31f, -0.55f, 0.03f, 0.385f, 0.60f, GLOSS, true); foreach (float q in new[] { -0.48f, 0.42f }) { Box(fr, -0.03f, 0.05f, q, 0.03f, 0.32f, q + 0.06f, GLOSS); Box(fr, -0.28f, 0f, q, 0.28f, 0.05f, q + 0.06f, GLOSS); }
        foreach (float a in new[] { -0.55f, 0.55f }) { Box(fr, a - 0.03f, 0.04f, 0.42f, a + 0.03f, 1.05f, 0.48f, GLOSS); Box(fr, a - 0.03f, 0f, 0.15f, a + 0.03f, 0.05f, 0.78f, GLOSS); Tube(Steel, 0.012f, 6, GLOSS, Bend(0.02f, new Vector3(a, 1.02f, 0.42f), new Vector3(a, 1.04f, 0.375f), new Vector3(a, 1.12f, 0.37f))); } Tube(Steel, 0.014f, 10, GLOSS, new Vector3(-1.08f, 1.08f, 0.40f), new Vector3(1.08f, 1.08f, 0.40f)); foreach (float e in new[] { -1f, 1f }) { Disk(e * 0.86f, 1.08f, 0.40f, e, 0.225f, 0.054f); Disk(e * 0.92f, 1.08f, 0.40f, e, 0.15f, 0.040f); LatheOn(Steel, new Vector3(e * 0.965f, 1.08f, 0.40f), new Vector3(e, 0f, 0f), 12, GLOSS, 0.014f, 0f, 0.030f, 0.002f, 0.030f, 0.03f, 0.014f, 0.032f); } Hard(-0.15f, 0f, -0.6f, 0.15f, 0.46f, 0.65f); Hard(-1.05f, 0f, 0.36f, 1.05f, 1.3f, 0.52f); f = k;
    }
    public void DumbbellRack(float x, float z, int rot, float w)
    {
        var k = Put(x, z, rot); foreach (float a in new[] { 0f, w - 0.05f }) { Box(Mid, a, 0f, 0.05f, a + 0.05f, 0.05f, 0.62f, GLOSS); Box(Mid, a, 0.04f, 0.42f, a + 0.05f, 1.02f, 0.48f, GLOSS); } for (int j = 0; j < 3; j++) { float y = 0.25f + j * 0.33f, z0 = 0.10f + j * 0.10f; foreach (float q in new[] { 0.01f, 0.19f }) Box(Mid, 0f, y - 0.03f, z0 + q, w, y, z0 + q + 0.035f, GLOSS, true); for (float a = 0.16f; a < w - 0.1f; a += 0.26f) { float r = 0.048f + 0.030f * a / w + j * 0.004f; int was = As(RUBBER); foreach (float q in new[] { -0.02f, 0.155f }) LatheOn(Dark, new Vector3(a, y + r, z0 + q), Vector3.forward, 6, MATTE, 0f, 0f, r * 0.9f, 0f, r, 0.010f, r, 0.080f, r * 0.9f, 0.090f, 0f, 0.090f); As(was); Tube(Steel, 0.014f, 8, GLOSS, new Vector3(a, y + r, z0 + 0.06f), new Vector3(a, y + r, z0 + 0.17f)); } } Hard(0f, 0f, 0.05f, w, 1.1f, 0.5f); f = k;
    }
    public void Workbench(float x, float z, int rot, float w)
    {
        var k = Put(x, z, rot); for (int i = 0; i < 4; i++) Box(Oak * (0.80f + 0.04f * (i % 2)), 0f, 0.845f, i * 0.176f, w, 0.90f, i * 0.176f + 0.173f, MATTE, true); foreach (float a in new[] { 0.03f, w - 0.11f }) { Box(Teak, a, 0f, 0.04f, a + 0.08f, 0.845f, 0.12f); Box(Teak, a, 0f, 0.58f, a + 0.08f, 0.845f, 0.66f); Box(Teak, a + 0.01f, 0.70f, 0.12f, a + 0.07f, 0.80f, 0.58f, MATTE, true); } Box(Teak, 0.05f, 0.2f, 0.06f, w - 0.05f, 0.235f, 0.64f, MATTE, true);
        if (!Prop("metal_toolbox", 0.5f, 0.235f, 0.34f)) Box(Red, 0.2f, 0.235f, 0.15f, 0.75f, 0.50f, 0.45f, GLOSS); if (w > 1.9f) Prop("cardboard_box_01", w - 0.45f, 0.235f, 0.35f, 90f);
        // the vice
        Color v = new Color(0.16f, 0.30f, 0.42f); Lathe(v, 0.24f, 0.90f, 0.17f, 14, GLOSS, 0.075f, 0f, 0.075f, 0.02f, 0.045f, 0.04f, 0.04f, 0.08f); Box(v, 0.18f, 0.97f, 0.10f, 0.30f, 1.04f, 0.27f, GLOSS, true); Box(v, 0.18f, 0.98f, 0f, 0.30f, 1.05f, 0.055f, GLOSS, true); Box(Steel, 0.17f, 1.035f, 0.10f, 0.31f, 1.065f, 0.115f, GLOSS); Box(Steel, 0.17f, 1.035f, 0.04f, 0.31f, 1.065f, 0.055f, GLOSS); Tube(Steel, 0.011f, 8, GLOSS, new Vector3(0.24f, 1.0f, 0.02f), new Vector3(0.24f, 1.0f, -0.10f)); Tube(Steel, 0.006f, 6, GLOSS, new Vector3(0.18f, 1.0f, -0.095f), new Vector3(0.30f, 1.0f, -0.095f)); if (w > 1.4f) Lathe(new Color(0.75f, 0.68f, 0.30f), w - 0.35f, 0.90f, 0.45f, 14, GLOSS, 0.05f, 0f, 0.05f, 0.12f, 0.045f, 0.125f, 0.012f, 0.15f, 0.010f, 0.18f, 0f, 0.182f); Hard(0f, 0f, 0f, w, 0.9f, 0.7f); f = k;
    }
    // hammers, spanners, screwdrivers, pliers, saws on a perforated board
    public void ToolWall(float x, float y, float z, int rot, float w)
    {
        var k = Put(x, z, rot, y); Box(new Color(0.34f, 0.36f, 0.38f), 0f, 0f, -0.018f, w, 0.95f, 0f, MATTE, true); for (float a = 0.05f; a < w - 0.03f; a += 0.10f) for (float b = 0.05f; b < 0.92f; b += 0.10f) Quad(new Color(0.10f, 0.10f, 0.11f), new Vector3(a - 0.004f, b - 0.004f, -0.0185f), new Vector3(a - 0.004f, b + 0.004f, -0.0185f), new Vector3(a + 0.004f, b + 0.004f, -0.0185f), new Vector3(a + 0.004f, b - 0.004f, -0.0185f)); int i = 0; const float q = -0.036f; for (float a = 0.12f; a < w - 0.1f; a += 0.19f, i++)
        {
            float t = 0.62f + (i % 3) * 0.13f; Color g = Any(packs); switch (i % 5)
            {
                case 0: Tube(Teak, 0.013f, 8, MATTE, new Vector3(a, t - 0.30f, q), new Vector3(a, t, q)); Box(Steel, a - 0.055f, t - 0.01f, q - 0.014f, a + 0.045f, t + 0.022f, q + 0.014f, GLOSS, true); break;
                case 1: Tube(Steel, 0.009f, 6, GLOSS, new Vector3(a, t - 0.22f, q), new Vector3(a, t - 0.03f, q)); foreach (float u in new[] { t - 0.24f, t }) { Box(Steel, a - 0.022f, u - 0.018f, q - 0.006f, a - 0.008f, u + 0.022f, q + 0.006f, GLOSS, true); Box(Steel, a + 0.008f, u - 0.018f, q - 0.006f, a + 0.022f, u + 0.022f, q + 0.006f, GLOSS, true); Box(Steel, a - 0.022f, u - 0.022f, q - 0.006f, a + 0.022f, u - 0.006f, q + 0.006f, GLOSS, true); } break;
                case 2: Tube(Steel, 0.0045f, 6, GLOSS, new Vector3(a, t - 0.25f, q), new Vector3(a, t - 0.10f, q)); Lathe(g, a, t - 0.11f, q, 8, GLOSS, 0.010f, 0f, 0.016f, 0.02f, 0.015f, 0.09f, 0.008f, 0.11f, 0f, 0.112f); break;
                case 3: foreach (float e in new[] { -1f, 1f }) Tube(g, 0.008f, 6, GLOSS, new Vector3(a + e * 0.035f, t - 0.22f, q), new Vector3(a + e * 0.022f, t - 0.13f, q), new Vector3(a, t - 0.06f, q)); Pillow(Steel, a - 0.018f, t - 0.075f, q - 0.008f, a + 0.018f, t + 0.005f, q + 0.008f, 0.8f, 0.9f, GLOSS, 10, 6); break;
                default: Box(Steel, a - 0.05f, t - 0.32f, q, a + 0.02f, t - 0.10f, q + 0.003f, GLOSS, true); Box(Teak, a - 0.055f, t - 0.10f, q - 0.010f, a + 0.035f, t, q + 0.012f, MATTE, true); break;
            }
        }
        f = k;
    }
    // a box of boards nailed together
    public void Crate(float x, float z, float yaw90, float w, float h, Color c)
    {
        var k = Put(x, z, Mathf.RoundToInt(yaw90)); float q = w * 0.5f; int was = As(WOOD); Box(c * 0.70f, -q + 0.012f, 0.01f, -q + 0.012f, q - 0.012f, h - 0.01f, q - 0.012f); int n = Mathf.Max(2, Mathf.RoundToInt(h / 0.14f)); for (int i = 0; i < n; i++) { float y0 = h * i / n + 0.004f, y1 = h * (i + 1) / n - 0.004f; Color d = c * (0.92f + 0.05f * (i * 7 % 3)); Box(d, -q, y0, -q, q, y1, -q + 0.016f, MATTE, true); Box(d, -q, y0, q - 0.016f, q, y1, q, MATTE, true); Box(d, -q, y0, -q, -q + 0.016f, y1, q, MATTE, true); Box(d, q - 0.016f, y0, -q, q, y1, q, MATTE, true); }
        foreach (float e in new[] { -q - 0.012f, q - 0.05f }) { Box(c * 1.10f, e, 0f, -q - 0.012f, e + 0.062f, h, -q + 0.004f); Box(c * 1.10f, e, 0f, q - 0.004f, e + 0.062f, h, q + 0.012f); } int m = Mathf.Max(3, Mathf.RoundToInt(w / 0.14f)); for (int i = 0; i < m; i++) Box(c * (0.98f + 0.05f * (i % 2)), -q + w * i / m + 0.002f, h - 0.012f, -q, -q + w * (i + 1) / m - 0.002f, h + 0.004f, q); As(was); if (c.g > c.r) Print(Cell(83 + rnd.Next(2)), -q * 0.55f, h * 0.24f, q * 0.55f, h * 0.24f + Mathf.Min(h * 0.6f, w * 0.5f), -q - 0.0015f); Hard(-q, 0f, -q, q, h, q); f = k;
    }
    // a rack of long guns on a wall: silhouettes in wood and steel
    public void GunRack(float x, float y, float z, int rot, int n)
    {
        var k = Put(x, z, rot, y); float w = n * 0.2f + 0.1f; Box(Teak, 0f, 0f, -0.10f, w, 0.07f, 0f, MATTE, true); Box(Teak, 0f, 0.62f, -0.08f, w, 0.68f, 0f, MATTE, true); Box(Teak * 0.7f, 0f, -0.05f, -0.015f, w, 1.12f, 0f); for (int i = 0; i < n; i++)
        {   // standing on their butts, muzzles up
            float a = 0.12f + i * 0.2f; bool wood = i % 3 == 0; Color st = wood ? Oak * 0.8f : Dark, me = new Color(0.17f, 0.17f, 0.18f); Quad(st, new Vector3(a - 0.055f, 0.07f, -0.07f), new Vector3(a - 0.02f, 0.36f, -0.07f), new Vector3(a + 0.025f, 0.36f, -0.07f), new Vector3(a + 0.045f, 0.07f, -0.07f)); Box(st, a - 0.045f, 0.07f, -0.068f, a + 0.035f, 0.34f, -0.035f); Box(me, a - 0.03f, 0.34f, -0.07f, a + 0.025f, 0.56f, -0.035f, GLOSS); Box(st, a - 0.02f, 0.56f, -0.068f, a + 0.02f, 0.78f, -0.036f); Rod(me, a, 0.5f, -0.05f, a, 1.06f, -0.05f, 0.009f, -1f, 6, GLOSS); if (!wood) { Box(me, a + 0.025f, 0.38f, -0.065f, a + 0.11f, 0.43f, -0.04f, MATTE, true); }
        }
        f = k;
    }
    // handguns lying on their side on green baize: slide, frame, grip, guard, with a magazine beside each
    public void Pistols(float x, float y, float z, int rot, float w)
    {
        var k = Put(x, z, rot, y); int was = As(CLOTH), i = 0; Plate(Green * 0.7f, 0f, 0f, 0f, w, 0.010f, 0.4f, 0.01f); As(was); for (float a = 0.18f; a < w - 0.1f; a += 0.30f, i++)
        {
            Color c = Any(new[] { Dark, new Color(0.3f, 0.3f, 0.32f), new Color(0.2f, 0.19f, 0.17f) }), g = i % 3 == 1 ? Teak : Dark * 1.2f; Box(c, a - 0.10f, 0.010f, 0.10f, a + 0.09f, 0.036f, 0.128f, GLOSS); for (int j = 0; j < 5; j++) Box(c * 0.6f, a + 0.050f + j * 0.007f, 0.0355f, 0.102f, a + 0.053f + j * 0.007f, 0.0375f, 0.126f); Box(c * 0.85f, a - 0.08f, 0.012f, 0.128f, a + 0.07f, 0.034f, 0.146f, GLOSS);
            Quad(g, new Vector3(a + 0.050f, 0.036f, 0.235f), new Vector3(a + 0.030f, 0.036f, 0.144f), new Vector3(a + 0.078f, 0.036f, 0.144f), new Vector3(a + 0.092f, 0.036f, 0.230f), GLOSS); Quad(g * 0.8f, new Vector3(a + 0.030f, 0.010f, 0.144f), new Vector3(a + 0.030f, 0.036f, 0.144f), new Vector3(a + 0.050f, 0.036f, 0.235f), new Vector3(a + 0.050f, 0.010f, 0.235f), GLOSS); Quad(g * 0.8f, new Vector3(a + 0.092f, 0.010f, 0.230f), new Vector3(a + 0.092f, 0.036f, 0.230f), new Vector3(a + 0.078f, 0.036f, 0.144f), new Vector3(a + 0.078f, 0.010f, 0.144f), GLOSS); Tube(c, 0.004f, 5, GLOSS, Bend(0.012f, new Vector3(a - 0.022f, 0.023f, 0.146f), new Vector3(a - 0.018f, 0.023f, 0.178f), new Vector3(a + 0.036f, 0.023f, 0.178f))); Box(Mid, a - 0.06f, 0.010f, 0.26f, a + 0.045f, 0.028f, 0.290f, GLOSS);
        }
        f = k;
    }
    public void Extinguisher(float x, float z, int rot) { var k = Put(x, z, rot); Lathe(Red, 0f, 0.55f, -0.10f, 18, GLOSS, 0f, 0f, 0.060f, 0f, 0.075f, 0.018f, 0.075f, 0.38f, 0.055f, 0.435f, 0.022f, 0.46f, 0.022f, 0.485f); Box(Dark, -0.018f, 1.03f, -0.125f, 0.018f, 1.075f, -0.06f, GLOSS, true); Tube(Steel, 0.006f, 6, GLOSS, new Vector3(0f, 1.075f, -0.07f), new Vector3(0f, 1.105f, -0.17f)); Tube(Steel, 0.006f, 6, GLOSS, new Vector3(0f, 1.055f, -0.12f), new Vector3(0f, 1.045f, -0.19f)); Tube(Dark, 0.009f, 8, MATTE, new Vector3(0.018f, 1.05f, -0.09f), new Vector3(0.095f, 1.0f, -0.09f), new Vector3(0.105f, 0.80f, -0.09f), new Vector3(0.090f, 0.66f, -0.10f)); Box(White, -0.045f, 0.70f, -0.1765f, 0.045f, 0.86f, -0.170f); Box(Steel, -0.09f, 0.78f, -0.03f, 0.09f, 0.80f, 0f, GLOSS, true); Text("FIRE", CityArt.RED, 0f, 1.32f, -0.006f, 0, 0.06f, 0.24f); f = k; }
    // a wall clock that shows the time at which one comes in
    public void Clock(float x, float y, float z, int rot)
    {
        var k = Put(x, z, rot, y); LatheOn(Dark, Vector3.zero, Vector3.back, 28, GLOSS, 0.165f, 0f, 0.165f, 0.030f, 0.155f, 0.038f, 0.148f, 0.030f); LatheOn(White, new Vector3(0f, 0f, -0.026f), Vector3.back, 28, MATTE, 0.150f, 0f, 0f, 0f); Vector3 At(float turn, float r, float d) => new Vector3(Mathf.Sin(turn * 2f * Mathf.PI) * r, Mathf.Cos(turn * 2f * Mathf.PI) * r, d); for (int i = 0; i < 12; i++) Tube(Dark, i % 3 == 0 ? 0.0035f : 0.002f, 4, MATTE, At(i / 12f, i % 3 == 0 ? 0.118f : 0.128f, -0.0275f), At(i / 12f, 0.138f, -0.0275f)); Vector3 m = new Vector3(0f, 0f, -0.032f); Tube(Dark, 0.0045f, 5, MATTE, m, At(Hour / 12f, 0.075f, -0.032f)); Tube(Dark, 0.003f, 5, MATTE, m, At(Hour % 1f, 0.115f, -0.034f)); f = k;
    }
}
