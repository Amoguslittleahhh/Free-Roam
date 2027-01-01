using System;
using System.Collections.Generic;
using UnityEngine;

// What stands about in the rooms: furniture, shelves with goods, counters, machines. Each piece is placed at x, z and turned 'rot' quarters clockwise; unturned, its front looks along -z and it reaches from z = 0 backwards to +z (tables and chairs stand around their middle).
public partial class Shell
{
    public static readonly Color White = new Color(0.90f, 0.90f, 0.88f), Cream = new Color(0.89f, 0.85f, 0.76f), Grey = new Color(0.60f, 0.61f, 0.62f), Mid = new Color(0.42f, 0.43f, 0.45f), Dark = new Color(0.13f, 0.135f, 0.145f), Steel = new Color(0.62f, 0.64f, 0.66f), Oak = new Color(0.66f, 0.50f, 0.34f), Teak = new Color(0.44f, 0.29f, 0.18f), Pine = new Color(0.78f, 0.64f, 0.45f),
        Red = new Color(0.68f, 0.13f, 0.11f), Blue = new Color(0.13f, 0.27f, 0.54f), Green = new Color(0.14f, 0.42f, 0.28f), Sky = new Color(0.60f, 0.74f, 0.80f), Sand = new Color(0.78f, 0.72f, 0.62f), Gold = new Color(0.78f, 0.60f, 0.22f), Orange = new Color(0.86f, 0.44f, 0.12f), Yellow = new Color(0.90f, 0.72f, 0.16f), Leaf = new Color(0.20f, 0.40f, 0.16f), Brick = new Color(0.50f, 0.29f, 0.22f), Rose = new Color(0.80f, 0.52f, 0.52f);
    static readonly Color[] packs = { new Color(0.80f, 0.16f, 0.13f), new Color(0.92f, 0.70f, 0.14f), new Color(0.16f, 0.40f, 0.66f), new Color(0.24f, 0.52f, 0.28f), new Color(0.90f, 0.88f, 0.82f), new Color(0.88f, 0.46f, 0.14f), new Color(0.50f, 0.24f, 0.48f), new Color(0.36f, 0.62f, 0.68f) };
    static readonly Color[] cloth = { new Color(0.88f, 0.87f, 0.84f), new Color(0.16f, 0.17f, 0.20f), new Color(0.22f, 0.34f, 0.56f), new Color(0.62f, 0.20f, 0.20f), new Color(0.72f, 0.64f, 0.48f), new Color(0.30f, 0.48f, 0.38f), new Color(0.80f, 0.56f, 0.60f), new Color(0.86f, 0.72f, 0.30f) };
    static readonly Color[] books = { new Color(0.50f, 0.14f, 0.12f), new Color(0.14f, 0.26f, 0.42f), new Color(0.20f, 0.36f, 0.24f), new Color(0.72f, 0.62f, 0.42f), new Color(0.34f, 0.22f, 0.34f), new Color(0.82f, 0.80f, 0.74f), new Color(0.70f, 0.38f, 0.16f), new Color(0.18f, 0.18f, 0.20f) };

    void Legs(Color c, float x0, float z0, float x1, float z1, float h, float t = 0.02f) { foreach (float x in new[] { x0, x1 }) foreach (float z in new[] { z0, z1 }) Box(c, x - t, 0f, z - t, x + t, h, z + t); }
    // four round legs, a little thinner below and standing outwards, with rubber feet
    void Feet4(Color c, float x0, float z0, float x1, float z1, float h, float r, float splay = 0.03f) { foreach (float x in new[] { x0, x1 }) foreach (float z in new[] { z0, z1 }) { float sx = x > (x0 + x1) * 0.5f ? splay : -splay, sz = z > (z0 + z1) * 0.5f ? splay : -splay; Rod(c, x + sx, 0.008f, z + sz, x, h, z, r * 0.72f, r, 10, MATTE, false); Rod(Dark, x + sx, 0f, z + sz, x + sx, 0.01f, z + sz, r * 0.9f, -1f, 8); } }
    static bool Wooden(Color c) => Skin(c) == WOOD;
    void Knob(Color c, float x, float y, float z) => LatheOn(c, new Vector3(x, y, z), Vector3.back, 8, GLOSS, 0.004f, 0f, 0.004f, 0.010f, 0.012f, 0.016f, 0.010f, 0.024f, 0f, 0.026f);
    // a bow handle from a to b, standing 'out' in front of a door at z
    void Handle(Vector3 a, Vector3 b, float o = 0.034f, float r = 0.005f) => Tube(Steel, r, 6, GLOSS, Bend(0.014f, a, a + Vector3.back * o, b + Vector3.back * o, b));

    // ---------- sitting, eating, sleeping ----------
    public void Table(float x, float z, int rot, float w, float d, float h, Color top, Color leg)
    {
        var k = Put(x, z, rot); float a = w * 0.5f, b = d * 0.5f; Plate(top, -a, h - 0.032f, -b, a, h, b, 0.03f, Wooden(top) ? MATTE : GLOSS, 0.007f); foreach (float q in new[] { -b + 0.06f, b - 0.08f }) Box(leg, -a + 0.07f, h - 0.09f, q, a - 0.07f, h - 0.03f, q + 0.02f, MATTE, true); foreach (float q in new[] { -a + 0.06f, a - 0.08f }) Box(leg, q, h - 0.09f, -b + 0.07f, q + 0.02f, h - 0.03f, b - 0.07f, MATTE, true);
        if (h < 0.55f) Feet4(leg, -a + 0.08f, -b + 0.08f, a - 0.08f, b - 0.08f, h - 0.03f, 0.018f); else Feet4(leg, -a + 0.075f, -b + 0.075f, a - 0.075f, b - 0.075f, h - 0.03f, 0.024f, 0.012f); Hard(-a, 0f, -b, a, h, b); f = k;
    }
    public void RoundTable(float x, float z, float r, float h, Color top, Color leg)
    {
        var k = Put(x, z); Lathe(top, 0f, h - 0.034f, 0f, 28, Wooden(top) ? MATTE : GLOSS, 0f, 0f, r - 0.012f, 0f, r, 0.010f, r, 0.026f, r - 0.008f, 0.034f, 0f, 0.034f); Lathe(leg, 0f, 0f, 0f, 16, GLOSS, r * 0.58f, 0f, r * 0.58f, 0.012f, r * 0.40f, 0.030f, 0.05f, 0.055f, 0.034f, 0.09f, 0.034f, h - 0.10f, 0.05f, h - 0.06f, r * 0.45f, h - 0.034f); Hard(-r * 0.75f, 0f, -r * 0.75f, r * 0.75f, h, r * 0.75f); f = k;
    }
    // the back rest is at +z: whoever sits looks to -z
    public void Chair(float x, float z, int rot, Color c, Color leg)
    {
        var k = Put(x, z, rot); bool wood = Wooden(c); if (wood)
        {
            Plate(c, -0.21f, 0.432f, -0.21f, 0.21f, 0.456f, 0.20f, 0.05f, MATTE, 0.008f); foreach (float e in new[] { -0.17f, 0.17f }) Tube(c, 0.014f, 8, MATTE, new Vector3(e * 1.05f, 0.44f, 0.17f), new Vector3(e, 0.66f, 0.205f), new Vector3(e * 0.98f, 0.87f, 0.235f)); for (int i = 0; i < 3; i++) { float y = 0.56f + i * 0.125f, q = 0.19f + i * 0.018f; Box(c, -0.175f, y, q, 0.175f, y + 0.055f, q + 0.016f, MATTE, true); }
        }
        else
        {   // a moulded seat and a curved back on steel
            Pillow(c, -0.215f, 0.42f, -0.215f, 0.215f, 0.468f, 0.20f, 0.35f, 0.5f, GLOSS, 16, 6); Curved(c, 0.20f, 0.185f, 0.50f, 0.86f, 0.185f, 0.055f, 0.035f, 0.012f, GLOSS); foreach (float e in new[] { -0.14f, 0.14f }) Tube(leg, 0.009f, 6, GLOSS, Bend(0.04f, new Vector3(e, 0.43f, 0.05f), new Vector3(e, 0.425f, 0.215f), new Vector3(e, 0.62f, 0.228f)));
        }
        Feet4(leg, -0.165f, -0.165f, 0.165f, 0.16f, 0.435f, wood ? 0.017f : 0.011f, 0.035f); Hard(-0.21f, 0f, -0.21f, 0.21f, 0.5f, 0.21f); f = k;
    }
    // a back rest that bends round the sitter: half as wide as w0 below and w1 above, leaning back by 'lean', its sides 'bow' further forward
    void Curved(Color c, float w0, float w1, float y0, float y1, float z, float lean, float bow, float thick, int layer)
    {
        const int n = 10, m = 4; var q = mb[layer]; float ink = Ink(c); Near(W(0f, (y0 + y1) * 0.5f, z)); for (int s = 0; s < 2; s++)
        {
            int at = q.v.Count; for (int j = 0; j <= m; j++) for (int i = 0; i <= n; i++) { float u = i / (float)n * 2f - 1f, v = j / (float)m, wd = Mathf.Lerp(w0, w1, v) * (j == m || j == 0 ? 0.94f : 1f); Vector3 nn = Way(new Vector3(-0.35f * u, 0.12f, -1f).normalized) * (s == 0 ? 1f : -1f); Point(q, W(u * wd, Mathf.Lerp(y0, y1, v), z + v * lean - bow * u * u + s * thick), nn, ink, layer); }
            for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) { int a = at + j * (n + 1) + i, b = a + n + 1; if (s == 0) { q.t.Add(a); q.t.Add(b); q.t.Add(b + 1); q.t.Add(a); q.t.Add(b + 1); q.t.Add(a + 1); } else { q.t.Add(a); q.t.Add(b + 1); q.t.Add(b); q.t.Add(a); q.t.Add(a + 1); q.t.Add(b + 1); } }
        }
        int f0 = q.v.Count - 2 * (n + 1) * (m + 1), b0 = f0 + (n + 1) * (m + 1); for (int i = 0; i < n; i++) { int a = f0 + m * (n + 1) + i, b = b0 + m * (n + 1) + i; q.t.Add(a); q.t.Add(b); q.t.Add(b + 1); q.t.Add(a); q.t.Add(b + 1); q.t.Add(a + 1); }   // its upper edge
    }
    public void Stool(float x, float z, Color c)
    { var k = Put(x, z); Lathe(c, 0f, 0.418f, 0f, 18, GLOSS, 0f, 0f, 0.140f, 0f, 0.160f, 0.014f, 0.162f, 0.026f, 0.150f, 0.038f, 0.110f, 0.040f, 0f, 0.036f); Lathe(Steel, 0f, 0f, 0f, 14, GLOSS, 0.150f, 0f, 0.150f, 0.008f, 0.120f, 0.020f, 0.040f, 0.034f, 0.026f, 0.055f, 0.026f, 0.395f, 0.060f, 0.418f); Hard(-0.14f, 0f, -0.14f, 0.14f, 0.46f, 0.14f); f = k; }
    public void OfficeChair(float x, float z, int rot)
    {
        var k = Put(x, z, rot); int was = As(CLOTH); Pillow(Dark, -0.24f, 0.425f, -0.24f, 0.24f, 0.505f, 0.22f, 0.4f, 0.6f, MATTE, 14, 6); Pillow(Dark, -0.215f, 0.60f, 0.20f, 0.215f, 1.06f, 0.265f, 0.45f, 0.4f, MATTE, 14, 8); As(was); Tube(Mid, 0.016f, 6, GLOSS, Bend(0.06f, new Vector3(0f, 0.43f, 0.05f), new Vector3(0f, 0.425f, 0.29f), new Vector3(0f, 0.74f, 0.27f))); foreach (float e in new[] { -0.27f, 0.27f }) { Tube(Mid, 0.012f, 6, GLOSS, Bend(0.04f, new Vector3(e * 0.6f, 0.43f, 0.02f), new Vector3(e, 0.44f, 0.02f), new Vector3(e, 0.66f, 0f))); Box(Dark, e - 0.03f, 0.655f, -0.13f, e + 0.03f, 0.685f, 0.12f, MATTE, true); }
        Lathe(Mid, 0f, 0.08f, 0f, 10, GLOSS, 0.038f, 0f, 0.036f, 0.14f, 0.022f, 0.15f, 0.022f, 0.34f); for (int i = 0; i < 5; i++) { float a = i * 1.2566f + 0.3f, cx = Mathf.Cos(a), cz = Mathf.Sin(a); Rod(Mid, cx * 0.03f, 0.105f, cz * 0.03f, cx * 0.27f, 0.075f, cz * 0.27f, 0.018f, 0.012f, 6, GLOSS); Rod(Dark, cx * 0.27f - cz * 0.02f, 0.028f, cz * 0.27f + cx * 0.02f, cx * 0.27f + cz * 0.02f, 0.028f, cz * 0.27f - cx * 0.02f, 0.028f, -1f, 8); } Hard(-0.23f, 0f, -0.22f, 0.23f, 0.6f, 0.24f); f = k;
    }
    // w wide, its seat towards -z
    public void Sofa(float x, float z, int rot, float w, Color c)
    {
        var k = Put(x, z, rot); float h = w * 0.5f; Color d = c * 0.88f; int was = As(c.g < 0.24f && c.r < 0.42f ? LEATHER : CLOTH); Box(d, -h + 0.03f, 0.12f, 0.06f, h - 0.03f, 0.30f, 0.84f, MATTE, true); Pillow(d, -h + 0.04f, 0.16f, 0.60f, h - 0.04f, 0.80f, 0.90f, 0.22f, 0.35f, MATTE, 20, 10); int n = Mathf.Max(1, Mathf.RoundToInt((w - 0.40f) / 0.65f)); float s = (w - 0.40f) / n;
        for (int i = 0; i < n; i++) { float a = -h + 0.20f + i * s; Pillow(c, a + 0.004f, 0.285f, -0.01f, a + s - 0.004f, 0.465f, 0.66f, 0.26f, 0.48f, MATTE, 20, 8); Pillow(c * 1.04f, a + 0.01f, 0.42f, 0.44f, a + s - 0.01f, 0.84f, 0.67f, 0.32f, 0.5f, MATTE, 18, 9); }
        foreach (float e in new[] { -h, h - 0.21f }) Pillow(d, e, 0.10f, 0f, e + 0.21f, 0.62f, 0.86f, 0.25f, 0.42f, MATTE, 18, 9); if (w > 1.4f) Pillow(Color.Lerp(c, Gold, 0.55f), -h + 0.24f, 0.46f, 0.30f, -h + 0.62f, 0.80f, 0.46f, 0.55f, 0.75f, MATTE, 16, 8); As(was); Feet4(Teak, -h + 0.09f, 0.12f, h - 0.09f, 0.78f, 0.14f, 0.02f, 0.01f); Hard(-h, 0f, 0f, h, 0.8f, 0.88f); f = k;
    }
    public void Bed(float x, float z, int rot, float w, Color spread, Color frame)
    {   // foot at z = 0, head board at 2.08; the blanket hangs over the edges, its upper end turned back
        var k = Put(x, z, rot); float h = w * 0.5f; Box(frame, -h, 0.10f, 0.01f, h, 0.28f, 2.04f, MATTE, true); Plate(frame, -h - 0.03f, 0.04f, 2.03f, h + 0.03f, 1.02f, 2.09f, 0.02f); Feet4(frame, -h + 0.07f, 0.08f, h - 0.07f, 1.95f, 0.12f, 0.028f, 0f); int was = As(CLOTH); Pillow(White, -h + 0.01f, 0.25f, 0.02f, h - 0.01f, 0.50f, 2.03f, 0.10f, 0.35f, MATTE, 24, 8); Pillow(spread, -h - 0.035f, 0.17f, -0.035f, h + 0.035f, 0.555f, 1.42f, 0.12f, 0.32f, MATTE, 28, 10); Pillow(Color.Lerp(spread, Color.white, 0.55f), -h - 0.04f, 0.36f, 1.24f, h + 0.04f, 0.585f, 1.50f, 0.14f, 0.5f, MATTE, 24, 8);
        int n = w > 1.2f ? 2 : 1; for (int i = 0; i < n; i++) { float m = n == 1 ? 0f : (i == 0 ? -1f : 1f) * w * 0.24f; Pillow(White * 1.04f, m - 0.33f, 0.47f, 1.56f, m + 0.33f, 0.655f, 1.98f, 0.55f, 0.85f, MATTE, 20, 10); } As(was); Hard(-h, 0f, 0f, h, 0.55f, 2.1f); f = k;
    }
    public void SideTable(float x, float z, int rot, Color c, bool lamp = true)
    {
        var k = Put(x, z, rot); Box(c, -0.22f, 0.12f, 0.01f, 0.22f, 0.47f, 0.40f, MATTE, true); Plate(c * 1.05f, -0.235f, 0.465f, -0.01f, 0.235f, 0.49f, 0.41f, 0.02f); Feet4(c * 0.8f, -0.18f, 0.05f, 0.18f, 0.36f, 0.13f, 0.016f, 0.015f); for (int i = 0; i < 2; i++) { Box(c * 1.08f, -0.205f, 0.135f + i * 0.165f, -0.004f, 0.205f, 0.29f + i * 0.165f, 0.012f); Knob(Gold, 0f, 0.215f + i * 0.165f, -0.004f); } Hard(-0.22f, 0f, 0f, 0.22f, 0.49f, 0.4f);
        if (lamp) { Lathe(Color.Lerp(c, White, 0.6f), 0f, 0.49f, 0.2f, 16, GLOSS, 0.065f, 0f, 0.065f, 0.012f, 0.045f, 0.03f, 0.062f, 0.085f, 0.050f, 0.15f, 0.014f, 0.18f, 0.010f, 0.23f); Lathe(new Color(1f, 0.92f, 0.76f), 0f, 0.70f, 0.2f, 18, SCREEN, 0.135f, 0f, 0.092f, 0.19f, 0.088f, 0.19f, 0.131f, 0f); Box(Any(packs), -0.18f, 0.49f, 0.03f, -0.07f, 0.515f, 0.17f); } f = k;
    }
    public void Wardrobe(float x, float z, int rot, float w, Color c)
    {
        var k = Put(x, z, rot); float h = w * 0.5f; Block(c, -h, 0.07f, 0.02f, h, 2.05f, 0.58f); Box(c * 0.7f, -h + 0.02f, 0f, 0.05f, h - 0.02f, 0.08f, 0.57f); Plate(c * 1.05f, -h - 0.015f, 2.045f, -0.005f, h + 0.015f, 2.085f, 0.585f, 0.01f); int n = Mathf.Max(2, Mathf.RoundToInt(w / 0.5f)); for (int i = 0; i < n; i++)
        {   // panelled doors
            float a = -h + w * i / n, b = a + w / n; Box(c * 1.06f, a + 0.003f, 0.09f, -0.002f, b - 0.003f, 2.035f, 0.02f); for (int j = 0; j < 2; j++) { float y0 = j == 0 ? 0.17f : 1.15f, y1 = j == 0 ? 1.05f : 1.95f; Box(c * 0.94f, a + 0.06f, y0, -0.006f, b - 0.06f, y1, 0f); Box(c * 1.10f, a + 0.085f, y0 + 0.025f, -0.010f, b - 0.085f, y1 - 0.025f, -0.004f); } float g = i % 2 == 0 ? b - 0.035f : a + 0.035f; Handle(new Vector3(g, 0.98f, -0.004f), new Vector3(g, 1.16f, -0.004f));
        }
        f = k;
    }
    public void Television(float x, float z, int rot, float w = 1.2f)
    {
        var k = Put(x, z, rot); float h = w * 0.5f, H = w * 0.58f; Block(Teak, -h - 0.15f, 0.10f, 0.01f, h + 0.15f, 0.42f, 0.4f, MATTE, true); Plate(Teak * 1.1f, -h - 0.165f, 0.415f, -0.005f, h + 0.165f, 0.44f, 0.41f, 0.015f); Feet4(Teak * 0.8f, -h - 0.08f, 0.06f, h + 0.08f, 0.35f, 0.11f, 0.017f, 0.02f); for (int i = 0; i < 3; i++) { float a = -h - 0.14f + i * (w + 0.28f) / 3f, b = a + (w + 0.28f) / 3f; if (i == 1) { Box(Dark, a + 0.01f, 0.12f, 0.005f, b - 0.01f, 0.40f, 0.012f); Box(Mid, a + 0.06f, 0.13f, 0f, b - 0.08f, 0.19f, 0.2f, GLOSS); } else { Box(Teak * 1.2f, a + 0.008f, 0.12f, -0.004f, b - 0.008f, 0.405f, 0.012f); Knob(Gold, (a + b) * 0.5f, 0.35f, -0.004f); } }
        foreach (float e in new[] { -h * 0.6f, h * 0.6f }) { Tube(Dark, 0.007f, 6, GLOSS, new Vector3(e, 0.445f, 0.12f), new Vector3(e, 0.52f, 0.21f), new Vector3(e, 0.445f, 0.30f)); } Box(Dark, -h, 0.50f, 0.195f, h, 0.51f + H, 0.23f, GLOSS, true); bool on = Hour > 17f || Hour < 1f || rnd.Next(3) == 0; Print(on ? Cell(rnd.Next(2) == 0 ? 76 : 77, 0f, 0.06f, 1f, 0.92f) : Cell(47, 0.02f, 0.02f, 0.06f, 0.06f), -h + 0.008f, 0.514f, h - 0.008f, 0.50f + H, 0.1935f, on); f = k;
    }
    public void Rug(float x, float z, float w, float d, Color c) { int was = As(CARPET); float a = w * 0.5f, b = d * 0.5f; Plate(c, x - a, 0f, z - b, x + a, 0.012f, z + b, 0.02f, MATTE, 0.004f); Plate(Color.Lerp(c, Color.white, 0.30f), x - a + 0.10f, 0.010f, z - b + 0.10f, x + a - 0.10f, 0.0145f, z + b - 0.10f, 0.02f, MATTE, 0.001f); Plate(c * 0.85f, x - a + 0.15f, 0.012f, z - b + 0.15f, x + a - 0.15f, 0.0165f, z + b - 0.15f, 0.02f, MATTE, 0.001f); As(was); }
    // a picture on a wall behind it (+z)
    public void Picture(float x, float y, float z, int rot, float w, float h, Color c)
    {
        Hung(x, y, z, rot, w, h); var k = Put(x, z, rot, y); float q = w * 0.5f, m = Mathf.Min(w, h) * 0.12f; Box(Dark, -q, 0f, -0.024f, q, h, 0f, MATTE, true); Box(White, -q + 0.022f, 0.022f, -0.026f, q - 0.022f, h - 0.022f, -0.02f); int i = w < h * 0.9f ? 41 : c.b > c.r ? (rnd.Next(2) == 0 ? 40 : 44) : 40 + rnd.Next(3); float want = (w - 2f * m) / (h - 2f * m), cy = want > 1f ? 0.5f - 0.5f / want : 0f, cx = want < 1f ? 0.5f - 0.5f * want : 0f; Print(Cell(i, cx, cy, 1f - cx, 1f - cy), -q + m, m, q - m, h - m, -0.0275f); f = k;
    }
    public void Mirror(float x, float y, float z, int rot, float w, float h) { var k = Put(x, z, rot, y); Box(Steel, -w * 0.5f, 0f, -0.016f, w * 0.5f, h, 0f, GLOSS, true); int was = As(WET); Box(new Color(0.66f, 0.72f, 0.74f), -w * 0.5f + 0.012f, 0.012f, -0.019f, w * 0.5f - 0.012f, h - 0.012f, -0.012f, GLOSS); As(was); f = k; }
    public void Plant(float x, float z, float h = 1.3f, bool solid = true)
    {
        if (solid) { var s = Put(x, z); Hard(-0.16f, 0f, -0.16f, 0.16f, 0.6f, 0.16f); f = s; } int pick = rnd.Next(3); if (h > 0.75f && (pick == 0 ? Prop("potted_plant_01", x, 0f, z, rnd.Next(360), h / 1.35f) : pick == 1 && Prop("potted_plant_02", x, 0f, z, rnd.Next(360), Mathf.Clamp(h / 1.1f, 0.8f, 1.35f)))) return;
        var k = Put(x, z); Color pot = Any(new[] { new Color(0.58f, 0.36f, 0.26f), new Color(0.82f, 0.81f, 0.78f), new Color(0.22f, 0.24f, 0.26f) }); int was = As(PAINT); Lathe(pot, 0f, 0f, 0f, 18, MATTE, 0f, 0f, 0.115f, 0f, 0.125f, 0.012f, 0.165f, 0.27f, 0.185f, 0.275f, 0.187f, 0.32f, 0.160f, 0.32f, 0.155f, 0.28f); As(CONCRETE); Disc(new Color(0.16f, 0.11f, 0.08f), 0f, 0.285f, 0f, 0.158f, 12); As(LEAVES); int kind = rnd.Next(2), n = kind == 0 ? 15 : 10; for (int i = 0; i < n; i++)
        {
            float a = i * 2.39996f + Rnd(-0.2f, 0.2f), c = Mathf.Cos(a), s = Mathf.Sin(a), u = i / (float)n, big = Mathf.Min(1.2f, h); Color g = Leaf * Rnd(0.75f, 1.45f);
            if (kind == 0) { float r = Mathf.Lerp(0.16f, 0.46f, u) * big, top = Mathf.Lerp(h, h * 0.62f, u); Vector3 o = new Vector3(c * r * 0.62f, top - 0.03f, s * r * 0.62f); Tube(new Color(0.24f, 0.36f, 0.16f), 0.006f, 5, MATTE, new Vector3(c * 0.02f, 0.28f, s * 0.02f), new Vector3(c * r * 0.35f, Mathf.Lerp(0.3f, top, 0.6f), s * r * 0.35f), o); Blade(g, o, o + new Vector3(c * 0.12f, 0.05f, s * 0.12f), o + new Vector3(c * 0.30f, -0.09f, s * 0.30f), 0.085f * big); }   // big leaves on stems
            else { float top = h * Rnd(0.70f, 1f), r = Rnd(0.03f, 0.15f); Blade(g, new Vector3(c * 0.05f, 0.27f, s * 0.05f), new Vector3(c * r * 0.6f, Mathf.Lerp(0.27f, top, 0.55f), s * r * 0.6f), new Vector3(c * r * 1.3f, top, s * r * 1.3f), 0.036f, 6, 0.5f); }   // a snake plant
        }
        As(was); f = k;
    }
    public void Shoes(float x, float z, int rot) { var k = Put(x, z, rot); Color c = Any(cloth); int was = As(CLOTH); foreach (float q in new[] { -0.062f, 0.062f }) { Pillow(White * 0.9f, q - 0.048f, 0f, 0f, q + 0.048f, 0.034f, 0.27f, 0.6f, 0.3f, MATTE, 12, 4); Pillow(c, q - 0.045f, 0.018f, 0.004f, q + 0.045f, 0.082f, 0.20f, 0.65f, 0.7f, MATTE, 12, 6); Pillow(c, q - 0.040f, 0.02f, 0.12f, q + 0.040f, 0.105f, 0.265f, 0.6f, 0.4f, MATTE, 12, 6); Disc(Dark, q, 0.1055f, 0.205f, 0.028f, 10); Box(White, q - 0.02f, 0.076f, 0.085f, q + 0.02f, 0.082f, 0.125f); } As(was); f = k; }

    // ---------- kitchen and bath ----------
    // a kitchen line w long: cupboards, sink, cooker, wall units; the fridge at its right end if asked
    public void Kitchen(float x, float z, int rot, float w, Color c, bool fridge)
    {
        var k = Put(x, z, rot); float a = 0f, b = fridge ? w - 0.66f : w; Block(c * 0.92f, a, 0.08f, 0.01f, b, 0.86f, 0.56f); Box(Dark, a, 0f, 0.05f, b, 0.08f, 0.56f); int was = As(MARBLE); Box(new Color(0.42f, 0.41f, 0.39f), a, 0.86f, -0.03f, b, 0.90f, 0.58f, GLOSS, true); As(WALLTILE); Quad(new Color(0.86f, 0.87f, 0.84f), new Vector3(a, 0.90f, 0.572f), new Vector3(a, 1.45f, 0.572f), new Vector3(b, 1.45f, 0.572f), new Vector3(b, 0.90f, 0.572f), GLOSS); As(was);
        int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 0.5f)); for (int i = 0; i < n; i++)
        {
            float q = a + (b - a) * i / n, e = a + (b - a) * (i + 1) / n, m = (q + e) * 0.5f; Box(c * 1.05f, q + 0.003f, 0.10f, -0.010f, e - 0.003f, 0.70f, 0.01f); Box(c * 1.05f, q + 0.003f, 0.706f, -0.010f, e - 0.003f, 0.85f, 0.01f); foreach (float y in new[] { 0.655f, 0.78f }) Handle(new Vector3(m - 0.07f, y, -0.010f), new Vector3(m + 0.07f, y, -0.010f), 0.026f);
            Box(c * 0.95f, q, 1.45f, 0.24f, e, 2.1f, 0.56f, MATTE, true); Box(c * 1.05f, q + 0.003f, 1.452f, 0.222f, e - 0.003f, 2.098f, 0.242f); Handle(new Vector3(q + 0.05f, 1.49f, 0.222f), new Vector3(q + 0.05f, 1.62f, 0.222f), 0.026f);
        }
        // the sink, sunk in, with its tap; the cooker with a wok and a pot, its hood; a kettle, bottles, a board
        float s = a + 0.45f; Plate(Steel, s - 0.27f, 0.896f, 0.06f, s + 0.27f, 0.906f, 0.48f, 0.04f, GLOSS, 0.004f); Plate(new Color(0.28f, 0.29f, 0.30f), s - 0.21f, 0.9f, 0.10f, s + 0.21f, 0.908f, 0.42f, 0.05f, GLOSS, 0.002f); Disc(Mid, s, 0.909f, 0.26f, 0.03f, 10, GLOSS); Tube(Steel, 0.011f, 8, GLOSS, Bend(0.08f, new Vector3(s, 0.9f, 0.50f), new Vector3(s, 1.19f, 0.50f), new Vector3(s, 1.19f, 0.30f), new Vector3(s, 1.10f, 0.30f))); Tube(Steel, 0.007f, 6, GLOSS, new Vector3(s + 0.05f, 0.91f, 0.5f), new Vector3(s + 0.05f, 0.95f, 0.5f), new Vector3(s + 0.05f, 0.965f, 0.44f));
        if (b - a > 1.5f)
        {
            float h = b - 0.42f; Plate(Dark, h - 0.29f, 0.899f, 0.05f, h + 0.29f, 0.912f, 0.50f, 0.02f, GLOSS, 0.004f); foreach (float q in new[] { -0.145f, 0.145f }) { Burner(h + q, 0.912f, 0.28f); Knob(Steel, h + q, 0.80f, -0.012f); } Wok(h + 0.145f, 0.936f, 0.28f, 0.16f); Pot(h - 0.145f, 0.936f, 0.28f, 0.10f, 0.12f); Box(Steel, h - 0.30f, 1.40f, 0.10f, h + 0.30f, 1.47f, 0.56f, GLOSS, true);
            float m = (s + h) * 0.5f; if (h - s > 1.0f) { was = As(PAINT); Lathe(White, m, 0.90f, 0.42f, 16, GLOSS, 0.075f, 0f, 0.078f, 0.02f, 0.066f, 0.17f, 0.045f, 0.20f, 0f, 0.205f); As(was); Tube(Dark, 0.009f, 6, GLOSS, Bend(0.03f, new Vector3(m + 0.065f, 1.07f, 0.42f), new Vector3(m + 0.13f, 1.07f, 0.42f), new Vector3(m + 0.13f, 0.95f, 0.42f), new Vector3(m + 0.075f, 0.94f, 0.42f))); Bottle(27, m - 0.16f, 0.90f, 0.50f, new Color(0.20f, 0.09f, 0.05f), Red, 0.028f, 0.20f); Bottle(26, m - 0.23f, 0.90f, 0.50f, new Color(0.85f, 0.74f, 0.30f), Yellow, 0.03f, 0.23f); Plate(Oak, m - 0.14f, 0.90f, 0.08f, m + 0.14f, 0.922f, 0.26f, 0.02f); }
        }
        if (fridge) Refrigerator(b + 0.33f, 0f, 0); Hard(a, 1.45f, 0.24f, b, 2.1f, 0.56f); f = k;
    }
    public void Burner(float x, float y, float z) { Lathe(Mid, x, y, z, 14, GLOSS, 0.055f, 0f, 0.055f, 0.012f, 0.035f, 0.018f, 0f, 0.018f); for (int i = 0; i < 4; i++) { float g = i * 1.571f + 0.785f, c = Mathf.Cos(g), s = Mathf.Sin(g); Tube(Dark, 0.006f, 5, GLOSS, new Vector3(x + c * 0.03f, y + 0.022f, z + s * 0.03f), new Vector3(x + c * 0.105f, y + 0.022f, z + s * 0.105f), new Vector3(x + c * 0.105f, y, z + s * 0.105f)); } }
    public void Wok(float x, float y, float z, float r, bool grip = true) { Color iron = new Color(0.13f, 0.13f, 0.135f); Lathe(iron, x, y, z, 20, GLOSS, r * 0.28f, 0f, r * 0.62f, r * 0.10f, r * 0.90f, r * 0.30f, r, r * 0.46f, r * 0.965f, r * 0.46f, r * 0.86f, r * 0.31f, r * 0.58f, r * 0.13f, r * 0.24f, r * 0.04f, 0f, r * 0.04f); if (grip) Tube(Teak, 0.012f, 8, MATTE, new Vector3(x, y + r * 0.46f, z - r * 0.98f), new Vector3(x, y + r * 0.62f, z - r * 1.65f)); }
    public void Pot(float x, float y, float z, float r, float h, bool lid = true)
    {
        Lathe(Steel, x, y, z, 20, GLOSS, r * 0.92f, 0f, r, h * 0.05f, r, h * 0.97f, r * 1.03f, h, r * 0.96f, h, r * 0.95f, h * 0.55f); if (lid) { Lathe(Steel, x, y + h, z, 20, GLOSS, r * 1.02f, 0f, r * 0.7f, h * 0.10f, r * 0.12f, h * 0.15f); Lathe(Dark, x, y + h * 1.14f, z, 10, GLOSS, 0.008f, 0f, 0.008f, 0.012f, 0.018f, 0.018f, 0.014f, 0.03f, 0f, 0.032f); }
        foreach (float e in new[] { -1f, 1f }) Tube(Dark, 0.006f, 6, GLOSS, Bend(0.015f, new Vector3(x + e * r, y + h * 0.75f, z - 0.03f), new Vector3(x + e * (r + 0.035f), y + h * 0.75f, z - 0.03f), new Vector3(x + e * (r + 0.035f), y + h * 0.75f, z + 0.03f), new Vector3(x + e * r, y + h * 0.75f, z + 0.03f)));
    }
    public void Mug(float x, float y, float z, Color c) { int was = As(PAINT); Lathe(c, x, y, z, 14, GLOSS, 0.030f, 0f, 0.038f, 0.006f, 0.040f, 0.090f, 0.036f, 0.092f, 0.035f, 0.075f); As(WET); Disc(new Color(0.20f, 0.10f, 0.05f), x, y + 0.075f, z, 0.0355f, 12, GLOSS); As(PAINT); Tube(c, 0.0055f, 6, GLOSS, Bend(0.018f, new Vector3(x + 0.037f, y + 0.072f, z), new Vector3(x + 0.066f, y + 0.072f, z), new Vector3(x + 0.066f, y + 0.026f, z), new Vector3(x + 0.036f, y + 0.022f, z))); As(was); }
    public void Refrigerator(float x, float z, int rot)
    {
        var k = Put(x, z, rot); Color c = new Color(0.76f, 0.78f, 0.80f); Block(c * 0.8f, -0.30f, 0.03f, 0f, 0.30f, 1.72f, 0.60f, GLOSS); float e0 = Edge; Edge = 0.018f; Box(c, -0.298f, 0.05f, -0.055f, 0.298f, 1.115f, -0.004f, GLOSS, true); Box(c, -0.298f, 1.128f, -0.055f, 0.298f, 1.71f, -0.004f, GLOSS, true); Edge = e0; Box(Dark, -0.28f, 0f, 0.02f, 0.28f, 0.05f, 0.58f); Handle(new Vector3(0.24f, 0.62f, -0.055f), new Vector3(0.24f, 1.08f, -0.055f), 0.04f, 0.009f); Handle(new Vector3(0.24f, 1.17f, -0.055f), new Vector3(0.24f, 1.48f, -0.055f), 0.04f, 0.009f); Print(Cell(45), -0.22f, 1.30f, -0.08f, 1.45f, -0.0565f); Print(Cell(70), -0.05f, 1.34f, 0.05f, 1.45f, -0.0565f); Print(Cell(38), -0.2f, 0.82f, -0.06f, 0.98f, -0.0565f); f = k;
    }
    public void Toilet(float x, float z, int rot)
    {
        var k = Put(x, z, rot); Color c = White; float e0 = Edge; Edge = 0.02f; Box(c, -0.19f, 0.40f, 0.43f, 0.19f, 0.76f, 0.61f, GLOSS, true); Box(c, -0.20f, 0.76f, 0.42f, 0.20f, 0.795f, 0.62f, GLOSS, true); Edge = e0; Lathe(Steel, 0f, 0.795f, 0.52f, 10, GLOSS, 0.022f, 0f, 0.022f, 0.006f, 0f, 0.008f); Pillow(c, -0.12f, -0.05f, 0.10f, 0.12f, 0.30f, 0.56f, 0.6f, 0.2f, GLOSS, 18, 8); Pillow(c, -0.185f, 0.18f, 0f, 0.185f, 0.40f, 0.48f, 0.75f, 0.45f, GLOSS, 20, 8); Pillow(c * 0.97f, -0.19f, 0.385f, -0.005f, 0.19f, 0.425f, 0.45f, 0.8f, 0.35f, GLOSS, 20, 6); Pillow(new Color(0.55f, 0.62f, 0.64f), -0.12f, 0.405f, 0.05f, 0.12f, 0.429f, 0.36f, 0.9f, 0.3f, GLOSS, 16, 4); LatheOn(White, new Vector3(0.24f, 0.62f, 0.56f), Vector3.right, 12, MATTE, 0.02f, 0f, 0.055f, 0f, 0.055f, 0.10f, 0.02f, 0.10f); Hard(-0.2f, 0f, 0.03f, 0.2f, 0.78f, 0.62f); f = k;
    }
    public void Basin(float x, float z, int rot, bool mirror = true)
    {
        var k = Put(x, z, rot); Pillow(White, -0.27f, 0.66f, -0.01f, 0.27f, 0.86f, 0.44f, 0.45f, 0.35f, GLOSS, 20, 8); Pillow(new Color(0.62f, 0.66f, 0.67f), -0.19f, 0.80f, 0.05f, 0.19f, 0.865f, 0.30f, 0.7f, 0.3f, GLOSS, 18, 6); Lathe(White, 0f, 0f, 0.27f, 14, GLOSS, 0.10f, 0f, 0.085f, 0.05f, 0.07f, 0.45f, 0.11f, 0.70f); Tube(Steel, 0.010f, 8, GLOSS, Bend(0.04f, new Vector3(0f, 0.86f, 0.37f), new Vector3(0f, 1.0f, 0.37f), new Vector3(0f, 0.98f, 0.22f))); Tube(Steel, 0.006f, 6, GLOSS, new Vector3(0f, 0.99f, 0.38f), new Vector3(0f, 1.045f, 0.33f)); Lathe(new Color(0.55f, 0.75f, 0.80f), 0.20f, 0.86f, 0.36f, 10, GLOSS, 0.026f, 0f, 0.028f, 0.09f, 0.010f, 0.11f, 0.010f, 0.135f, 0f, 0.14f); if (mirror) Mirror(0f, 1.2f, 0.42f, 0, 0.55f, 0.7f); Hard(-0.26f, 0f, 0f, 0.26f, 0.86f, 0.42f); f = k;
    }
    public void Shower(float x, float z, int rot, float w = 0.9f)
    {
        var k = Put(x, z, rot); float m = w * 0.5f, b = w - 0.04f; Plate(White * 0.96f, 0f, 0f, 0f, w, 0.04f, w, 0.02f, GLOSS); Lathe(Steel, m, 0.04f, m, 12, GLOSS, 0.05f, 0f, 0.05f, 0.003f, 0f, 0.003f); int was = As(WALLTILE); Quad(new Color(0.78f, 0.84f, 0.85f), new Vector3(0f, 0.04f, w - 0.006f), new Vector3(0f, 2.1f, w - 0.006f), new Vector3(w, 2.1f, w - 0.006f), new Vector3(w, 0.04f, w - 0.006f), GLOSS); As(was); GlassX(0f, 0f, w * 0.45f, 0.04f, 1.95f); Tube(Steel, 0.012f, 8, GLOSS, new Vector3(0f, 1.95f, 0f), new Vector3(w, 1.95f, 0f)); Box(Steel, w * 0.45f - 0.012f, 0.04f, -0.012f, w * 0.45f + 0.012f, 1.95f, 0.012f, GLOSS);
        Tube(Steel, 0.010f, 8, GLOSS, Bend(0.10f, new Vector3(m, 1.0f, b), new Vector3(m, 2.10f, b), new Vector3(m, 2.10f, b - 0.26f), new Vector3(m, 2.04f, b - 0.26f))); Lathe(Steel, m, 2.015f, b - 0.26f, 18, GLOSS, 0f, 0f, 0.10f, 0f, 0.10f, 0.010f, 0.02f, 0.025f); Box(Steel, m - 0.09f, 1.0f, b - 0.03f, m + 0.09f, 1.05f, b + 0.02f, GLOSS, true); f = k;
    }

    // ---------- what every room has ----------
    void Cover(float x0, float y0, float x1, float y1) => Box(White, x0, y0, -0.009f, x1, y1, 0f, GLOSS, true);
    // a switch by the door and a socket near the floor, on a wall behind them (+z)
    public void Switch(float x, float z, int rot, float y = 1.2f) { var k = Put(x, z, rot, y); Cover(-0.043f, 0f, 0.043f, 0.086f); foreach (float e in new[] { -0.028f, 0.002f }) Box(White * 1.05f, e, 0.012f, -0.013f, e + 0.026f, 0.074f, -0.008f, GLOSS, true); f = k; }
    public void Socket(float x, float z, int rot, float y = 0.3f) { var k = Put(x, z, rot, y); Cover(-0.075f, 0f, 0.075f, 0.086f); foreach (float e in new[] { -0.036f, 0.036f }) { Box(Dark, e - 0.004f, 0.050f, -0.0095f, e + 0.004f, 0.064f, -0.008f); foreach (float q in new[] { -0.011f, 0.011f }) Box(Dark, e + q - 0.005f, 0.026f, -0.0095f, e + q + 0.005f, 0.033f, -0.008f); } f = k; }
    // a moulding where the wall meets the ceiling at height h, along x from x0 to x1 on a wall behind it
    public void Cornice(float x0, float x1, float h, float z, int rot) { var k = Put(0f, z, rot); Box(White, x0, h - 0.035f, -0.030f, x1, h, 0f, MATTE, true); Box(White, x0, h - 0.060f, -0.014f, x1, h - 0.034f, 0f, MATTE, true); f = k; }
    // the inside part of an air conditioner, high on a wall
    public void AirCon(float x, float y, float z, int rot) { var k = Put(x, z, rot, y); float e0 = Edge; Edge = 0.03f; Box(White, -0.42f, 0f, -0.21f, 0.42f, 0.29f, 0f, GLOSS, true); Edge = e0; Box(new Color(0.20f, 0.21f, 0.22f), -0.36f, 0.002f, -0.19f, 0.36f, 0.012f, -0.10f, MATTE, true); Box(White, -0.36f, 0.010f, -0.216f, 0.36f, 0.060f, -0.205f, GLOSS); Box(new Color(0.4f, 1f, 0.5f), 0.34f, 0.10f, -0.2115f, 0.355f, 0.106f, -0.2085f, SCREEN); f = k; }
    // a ceiling fan: its rose and rod stand still, the blades are turned by Interiors
    public readonly List<Vector3> fans = new List<Vector3>();
    public void Fan(float x, float z, float h, float drop = 0.32f) { Lathe(White, x, h - 0.05f, z, 14, GLOSS, 0.02f, 0f, 0.07f, 0.02f, 0.07f, 0.05f); Tube(White, 0.012f, 8, GLOSS, new Vector3(x, h - drop, z), new Vector3(x, h - 0.03f, z)); fans.Add(W(x, h - drop, z)); }
    public static Shell FanBlades()
    {
        var s = Bench(); s.lamps.Add(new Lamp { room = Rect.MinMaxRect(-2f, -2f, 2f, 2f), y0 = -2f, y1 = 1f, at = new Vector3(0f, -1.2f, 0f), power = 1.6f }); s.Lathe(White, 0f, -0.10f, 0f, 18, GLOSS, 0f, 0f, 0.05f, 0.004f, 0.105f, 0.035f, 0.11f, 0.075f, 0.06f, 0.10f, 0.012f, 0.105f);
        for (int i = 0; i < 3; i++) { float a = i * 2.0944f, c = Mathf.Cos(a), n = Mathf.Sin(a); s.f = new Frame { o = Vector3.zero, x = new Vector3(c, 0f, n), z = new Vector3(-n, 0f, c) }; s.Box(Steel, 0.09f, -0.055f, -0.020f, 0.20f, -0.048f, 0.020f, GLOSS, true); Vector3 A = new Vector3(0.16f, -0.040f, -0.06f), B = new Vector3(0.62f, -0.036f, -0.075f), C = new Vector3(0.63f, -0.056f, 0.055f), D = new Vector3(0.16f, -0.056f, 0.05f); s.Quad(White, A, D, C, B); s.Quad(White * 0.92f, A, B, C, D); } return s;
    }
    // curtains to both sides of a window in the wall behind them, drawn back
    public void Curtains(float x, float w, float y0, float y1, float z, int rot, Color c) { var k = Put(x, z, rot); float q = w * 0.5f + 0.22f; Tube(Steel, 0.011f, 8, GLOSS, new Vector3(-q - 0.05f, y1 + 0.05f, -0.08f), new Vector3(q + 0.05f, y1 + 0.05f, -0.08f)); Drape(c, -q, -q + 0.38f, y0, y1 + 0.05f, -0.075f, 5, 0.035f, true); Drape(c, q - 0.38f, q, y0, y1 + 0.05f, -0.075f, 5, 0.035f, true); f = k; }
    // a lamp hanging over a table: y its lower edge, h the ceiling
    public void Pendant(float x, float z, float h, float y, Color c) { Lathe(White, x, h - 0.03f, z, 12, GLOSS, 0.012f, 0f, 0.05f, 0.012f, 0.05f, 0.03f); Tube(Dark, 0.0035f, 5, MATTE, new Vector3(x, y + 0.2f, z), new Vector3(x, h - 0.02f, z)); Lathe(c, x, y, z, 22, GLOSS, 0.21f, 0f, 0.17f, 0.09f, 0.06f, 0.17f, 0.02f, 0.20f, 0f, 0.21f); Lathe(White, x, y, z, 22, SCREEN, 0f, 0.165f, 0.055f, 0.160f, 0.165f, 0.085f, 0.205f, 0f); Ball(new Color(1f, 0.95f, 0.82f), x, y + 0.07f, z, 0.035f, 0.045f, 0.035f, 10, LAMP); }
}
