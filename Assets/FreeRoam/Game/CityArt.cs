using System.Collections.Generic;
using UnityEngine;

// The city's own surfaces (shaders in Resources/Shaders) and the sky model shared with the sky shader. Everything falls back to plain URP Lit if a shader is missing.
public static class CityArt
{
    static Texture2D noise, signs; static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { noise = signs = null; openShops = null; cache.Clear(); }

    public static void Bind(Material m) { if (!noise) noise = Resources.Load<Texture2D>("Art/noise"); m.SetTexture("_NoiseTex", noise); }

    static Material New(string shader, string key)
    {
        var sh = Shader.Find("FreeRoam/" + shader); if (sh == null || !sh.isSupported) return null;
        var m = new Material(sh) { name = key, enableInstancing = true }; Bind(m); cache[key] = m; return m;
    }
    static void Copy(Material from, Material to) { foreach (var t in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap", "_EmissionMap" }) if (from.HasTexture(t) && to.HasTexture(t) && from.GetTexture(t)) to.SetTexture(t, from.GetTexture(t)); }

    // mode: 0 asphalt, 1 paving, 2 grass, 3 concrete, 4 road paint, 5 painted (see Paint)
    public static Material Ground(string set, int mode, Color tint, float tile, Material fallback)
    {
        string key = "ground" + set + mode + tint; if (cache.TryGetValue(key, out var c) && c) return c;
        var src = Resources.Load<Material>("PBR/" + set + "/" + set); if (src == null) return fallback;
        var m = New("Ground", key); if (m == null) return fallback;
        Copy(src, m); m.SetColor("_BaseColor", tint); m.SetFloat("_Mode", mode); m.SetFloat("_Tile", tile); return m;
    }
    public static Material Facade(string set, Vector2 uvScale)
    {
        string key = "facade" + set + uvScale; if (cache.TryGetValue(key, out var c) && c) return c;
        var src = Resources.Load<Material>("PBR/" + set + "/" + set); if (src == null) return null;
        var m = New("Facade", key); if (m == null) return null;
        Copy(src, m); m.SetVector("_UVScale", uvScale); m.SetFloat("_HasEmission", src.HasTexture("_EmissionMap") && src.GetTexture("_EmissionMap") ? 1f : 0f); return m;
    }
    public static Material Shop()
    {
        if (cache.TryGetValue("shop", out var c) && c) return c;
        var m = New("Shop", "shop"); if (m == null) return null;
        if (!signs) signs = Resources.Load<Texture2D>("Art/signs"); m.SetTexture("_SignTex", signs); if (m.HasTexture("_GoodsTex")) m.SetTexture("_GoodsTex", Resources.Load<Texture2D>("Art/goods")); return m;
    }

    // One material for everything the city's builders paint, cast or glaze: the colour travels in the mesh (Code), so a block needs one draw for all of it. (Ground.shader, mode 5; 1.4 = as bright as the colour asked for)
    public static Material Paint()
    {   // (BUILDINGS: Paint.shader knows what a colour is made of, see City.Of; Ground.shader, mode 5, is what it falls back to)
        if (cache.TryGetValue("paint", out var c) && c) return c; var src = Resources.Load<Material>("PBR/Concrete/Concrete"); var m = src ? New("Paint", "paint") : null; if (m) { Copy(src, m); return m; }
        return Ground("Concrete", 5, new Color(1.4f, 1.4f, 1.4f), 1.9f, GameKit.Mat(new Color(0.6f, 0.6f, 0.58f), 0.2f, key: "paint"));
    }
    // gloss 0 = rough wall, 0.5 = lacquer or metal, 0.9 = glass
    public static Vector2 Code(Color k, float gloss) { Color32 c = k; return new Vector2(c.r * 256 + c.g, c.b * 256 + Mathf.Clamp(Mathf.RoundToInt(gloss * 255f), 0, 255)); }

    // ---------- names on buildings: Resources/Art/letters.png, made by Tools/make_letters.py (which also prints these two tables) ----------
    const string LETTERS = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789&'-.,/# ";
    static readonly int[] letterX = { 0, 56, 112, 168, 224, 276, 323, 384, 440, 461, 504, 560, 608, 672, 728, 789, 840, 901, 957, 1009, 1056, 1112, 1164, 1237, 1289, 1341, 1388, 1431, 1474, 1517, 1560, 1603, 1646, 1689, 1732, 1776, 1819, 1875, 1893, 1919, 1940, 1962, 1983, 2026, 2048 };
    static readonly int[] letterW = { 83, 83, 83, 83, 77, 70, 89, 83, 32, 64, 83, 70, 95, 83, 89, 77, 89, 83, 77, 70, 83, 77, 108, 77, 77, 70, 64, 64, 64, 64, 64, 64, 64, 64, 64, 64, 83, 27, 38, 32, 32, 32, 64, 32 };
    public const int RED = 0, BLUE = 1, GREEN = 2, YELLOW = 3, BLACK = 4, WHITE = 5, ORANGE = 6, PURPLE = 7;   // the colours of a sign: rows of the picture
    // lit: glows after dark, as a lightbox does (the city's lit windows drive it)
    public static Material Letters(bool lit)
    {
        string key = lit ? "letters lit" : "letters"; if (cache.TryGetValue(key, out var c) && c) return c;
        var tx = Resources.Load<Texture2D>("Art/letters"); c = lit ? GameKit.Glow(Color.white, Color.black, tx, tx) : GameKit.Mat(Color.white, 0.25f, 0f, tx, key: key); c.name = key; if (lit) c.SetFloat("_Smoothness", 0.35f); cache[key] = c; return c;
    }
    static int Letter(char ch) { int i = LETTERS.IndexOf(char.ToUpperInvariant(ch)); return i < 0 ? LETTERS.Length - 1 : i; }
    public static float Width(string s, float cap) { float w = 0f; foreach (char ch in s) w += letterW[Letter(ch)]; return w * 0.01f * cap; }
    // Writes s on a board: 'mid' its centre, 'right' the reader's right, 'n' towards the reader, 'cap' the height of a capital in metres, made smaller to fit 'max'; the board is at least 'board' wide. Returns the board's size.
    public static Vector2 Write(GameKit.MB mb, string s, int row, Vector3 mid, Vector3 right, Vector3 n, float cap, float max, float board = 0f)
    {
        float w = Width(s, cap); if (w + cap * 0.5f > max) { cap *= max / (w + cap * 0.5f); w = Width(s, cap); }
        float h = cap * 118f / 86f, full = Mathf.Max(w + cap * 0.5f, board), v1 = 1f - (row * 128f + 5f) / 1024f, v0 = 1f - (row * 128f + 123f) / 1024f; Vector3 up = Vector3.up * h, at = mid - Vector3.up * h * 0.5f; var plain = new Vector2(2037f / 2048f, (v0 + v1) * 0.5f);
        void Part(float a, float b, float ua, float ub, bool blank)
        {
            Vector3 l = at + right * a, r = at + right * b; if (blank) mb.Quad(l, l + up, r + up, r, n, plain, plain, plain, plain);
            else mb.Quad(l, l + up, r + up, r, n, new Vector2(ua, v0), new Vector2(ua, v1), new Vector2(ub, v1), new Vector2(ub, v0));
        }
        float x = -w * 0.5f; Part(-full * 0.5f, x, 0f, 0f, true); Part(-x, full * 0.5f, 0f, 0f, true);
        foreach (char ch in s) { int i = Letter(ch); float e = x + letterW[i] * 0.01f * cap; Part(x, e, letterX[i] / 2048f, letterX[i + 1] / 2048f, i == LETTERS.Length - 1); x = e; }
        return new Vector2(full, h);
    }

    public static Vector2 Plain(int row) => new Vector2(2037f / 2048f, 1f - (row * 128f + 64f) / 1024f);   // the bare board of a pair of colours

    // A shop window (see Shop.shader) that is never behind its shutter: the numbers of such shops, found with the shader's own formula
    static int[] openShops;
    public static int OpenShop(int i)
    {
        if (openShops == null)
        {
            var l = new List<int>(); float F(float x) => x - Mathf.Floor(x);
            for (int id = 1700; id < 2300; id++) { float px = F(id * 0.1031f), py = F(11f * 0.1030f), q = px * (py + 33.33f) + py * (px + 33.33f); px += q; py += q; if (F((px + py) * px) < 0.45f) l.Add(id); }
            openShops = l.ToArray();
        }
        return openShops[((i % openShops.Length) + openShops.Length) % openShops.Length];
    }

    // the number of a shop that is never shut and keeps a given trade (the shader's list: 0 groceries, 1 books, 2 clothes, 3 food, 4 fruit, 5 medicine, 7 small things, 8 a waiting room, 9 tools, 10 flowers, 11 bread, 12 toys)
    static readonly int[] TRADE = { 3, 0, 11, 2, 3, 7, 3, 10, 7, 1, 0, 8, 4, 7, 3, 2, 5, 3, 6, 12, 3, 9, 9, 7, 3, 9, 8, 4, 3, 8, 9, 3 }; static readonly Dictionary<int, List<int>> byTrade = new Dictionary<int, List<int>>();
    public static int ShopOf(int trade, int i)
    {
        if (byTrade.Count == 0)
        {
            float F(float x) => x - Mathf.Floor(x); float H(float x, float y) { float px = F(x * 0.1031f), py = F(y * 0.1030f), q = px * (py + 33.33f) + py * (px + 33.33f); px += q; py += q; return F((px + py) * px); } OpenShop(0);
            foreach (int id in openShops) { float c = F(H(id + 41.71f, 11f + 41.71f) * 7.13f) * 32f, r = c - Mathf.Floor(c); if (r < 0.2f || r > 0.8f) continue; int k = TRADE[Mathf.Clamp((int)c, 0, 31)]; if (!byTrade.TryGetValue(k, out var l)) byTrade[k] = l = new List<int>(); l.Add(id); }   // (not close to the next one: the graphics chip rounds a little differently)
        }
        return byTrade.TryGetValue(trade, out var of) ? of[((i % of.Count) + of.Count) % of.Count] : OpenShop(i);
    }

    // ---------- the sky, as in Sky.shader ----------
    static readonly Vector3 bR = new Vector3(0.0487f, 0.1134f, 0.278f); const float bM = 0.085f;
    static float Mass(float y) { y = Mathf.Max(y, 0f); return 1f / (y + 0.50572f * Mathf.Pow(Mathf.Max(96.07995f - Mathf.Acos(Mathf.Min(y, 1f)) * Mathf.Rad2Deg, 0.1f), -1.6364f)); }
    public static Color SunTransmittance(float y) { float m = Mathf.Min(Mass(y), 38f); return new Color(Mathf.Exp(-(bR.x + bM) * m), Mathf.Exp(-(bR.y + bM) * m), Mathf.Exp(-(bR.z + bM) * m)); }
    public static Color Sky(Vector3 d, Vector3 s)
    {
        float y = Mathf.Max(d.y, 0f), c = Vector3.Dot(d, s), ms = Mathf.Min(Mass(s.y), 30f), mv = Mathf.Min(Mass(y), 14f); const float g = 0.78f;
        float pR = 0.0597f * (1f + c * c), pM = 0.0796f * (1f - g * g) / Mathf.Pow(Mathf.Max(1f + g * g - 2f * g * c, 1e-3f), 1.5f), e = Mathf.Asin(Mathf.Clamp(s.y, -1f, 1f)) * Mathf.Rad2Deg;
        float dk = Mathf.Clamp01((e + 7f) / 9f), day = dk * dk * (3f - 2f * dk), tw = Mathf.Clamp01((e + 9f) / 9f) * Mathf.Clamp01((16f - e) / 16f), sq = Mathf.Sqrt(y);
        var o = Color.black;
        for (int i = 0; i < 3; i++)
        {
            float b = bR[i] + bM, T = Mathf.Exp(-b * ms * (0.42f - 0.22f * sq)), S = (bR[i] * (pR + 0.040f) + bM * (pM * 0.62f + 0.020f)) / b * (1f - Mathf.Exp(-b * mv));
            o[i] = 15f * day * T * S * (1f - 0.5f * Mathf.Exp(-y * 7f)) + tw * (i == 0 ? 0.040f : i == 1 ? 0.062f : 0.120f) * (0.45f + 0.55f * y);
        }
        return o;
    }
}
