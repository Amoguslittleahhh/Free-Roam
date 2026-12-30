using System.Collections.Generic;
using UnityEngine;

// Lettering and printed matter of trains, stations and buses: capitals and small letters in five pairs of colours, pictograms, notices, the line map and posters (pictures made by Tools/make_transit_art.py, which prints the tables below).
public static class Print
{
    public const int SIGN = 0, PAPER = 1, YELLOW = 2, RED = 3, LED = 4;   // white on dark grey, black on white, black on yellow, white on the line's red, amber lamps on black
    const string UPPER = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789$", LOWER = "abcdefghijklmnopqrstuvwxyz&'-.,/#():+!? ";
    static readonly int[] x0 = { 0, 61, 116, 173, 238, 286, 331, 395, 462, 489, 525, 581, 625, 710, 780, 848, 902, 971, 1027, 1077, 1127, 1191, 1250, 1338, 1395, 1447, 1501, 1551, 1588, 1639, 1689, 1742, 1792, 1843, 1892, 1943, 1993, 2044 }, x1 = { 0, 50, 108, 153, 211, 262, 295, 353, 409, 434, 459, 510, 535, 620, 676, 733, 791, 849, 884, 926, 960, 1016, 1065, 1138, 1186, 1235, 1279, 1348, 1373, 1411, 1434, 1457, 1497, 1554, 1586, 1618, 1641, 1707, 1736, 1779, 1806 };
    static readonly int[] w0 = { 96, 86, 89, 102, 74, 72, 100, 105, 42, 57, 87, 70, 132, 110, 108, 84, 108, 89, 78, 79, 100, 92, 138, 89, 82, 84, 79, 57, 79, 79, 82, 79, 80, 76, 79, 80, 79 }, w1 = { 75, 86, 67, 86, 76, 49, 86, 83, 38, 38, 75, 38, 126, 83, 85, 86, 86, 53, 61, 52, 83, 72, 108, 71, 72, 66, 102, 37, 57, 34, 34, 59, 85, 48, 48, 34, 99, 43, 64, 39 };
    static readonly Dictionary<string, Vector4> spots = new Dictionary<string, Vector4> { { "train", new Vector4(4, 4, 138, 138) }, { "bus", new Vector4(150, 4, 138, 138) }, { "lift", new Vector4(296, 4, 138, 138) }, { "escalator", new Vector4(442, 4, 138, 138) }, { "stairs", new Vector4(588, 4, 138, 138) }, { "wheelchair", new Vector4(734, 4, 138, 138) }, { "elderly", new Vector4(880, 4, 138, 138) }, { "pregnant", new Vector4(1026, 4, 138, 138) }, { "child", new Vector4(1172, 4, 138, 138) }, { "nofood", new Vector4(1318, 4, 138, 138) }, { "nosmoke", new Vector4(1464, 4, 138, 138) }, { "noflame", new Vector4(1610, 4, 138, 138) }, { "nodurian", new Vector4(1756, 4, 138, 138) }, { "left", new Vector4(1902, 4, 138, 138) }, { "right", new Vector4(4, 150, 138, 138) }, { "up", new Vector4(150, 150, 138, 138) }, { "down", new Vector4(296, 150, 138, 138) }, { "info", new Vector4(442, 150, 138, 138) }, { "ticket", new Vector4(588, 150, 138, 138) }, { "cycle", new Vector4(734, 150, 138, 138) }, { "taxi", new Vector4(880, 150, 138, 138) }, { "sos", new Vector4(1026, 150, 138, 138) }, { "fire", new Vector4(1172, 150, 138, 138) }, { "cctv", new Vector4(1318, 150, 138, 138) }, { "gap", new Vector4(1464, 150, 138, 138) }, { "toilet", new Vector4(1610, 150, 138, 138) }, { "map", new Vector4(4, 300, 1016, 520) }, { "rules", new Vector4(1028, 300, 500, 256) }, { "reserved", new Vector4(1536, 300, 504, 256) }, { "mind", new Vector4(1028, 564, 500, 256) }, { "help", new Vector4(1536, 564, 504, 256) }, { "kopi", new Vector4(4, 828, 332, 500) }, { "bank", new Vector4(344, 828, 332, 500) }, { "water", new Vector4(684, 828, 332, 500) }, { "kind", new Vector4(1024, 828, 332, 500) }, { "fruit", new Vector4(1364, 828, 332, 500) }, { "city", new Vector4(1704, 828, 332, 500) }, { "floor", new Vector4(4, 1336, 400, 300) }, { "machine", new Vector4(412, 1336, 400, 300) }, { "tap", new Vector4(820, 1336, 200, 200) }, { "go", new Vector4(1028, 1336, 200, 100) }, { "keys", new Vector4(1236, 1336, 120, 240) }, { "busplate", new Vector4(1364, 1336, 300, 220) }, { "white", new Vector4(1672, 1336, 60, 60) } };
    const float W = 2048f, H = 1024f, ROW = 100f, CAP = 60f, UPS = 44.4f;   // size of the picture; height of a row and of a capital; the middle of a capital below the top of its row

    static Material signs, plain, pics, led, floor, ceiling;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { signs = plain = pics = led = floor = ceiling = null; }
    static Texture2D Tx(string n) => Resources.Load<Texture2D>("Art/" + n);
    static Material Lit(string tex, float glow, string name) { var t = Tx(tex); var m = GameKit.Glow(Color.white, Color.white * glow, t, t); m.name = name; m.SetFloat("_Smoothness", 0.35f); m.enableInstancing = true; return m; }
    public static Material Signs => signs ? signs : signs = Lit("transit", 0.45f, "transit signs");        // boards lit from behind
    public static Material Plain => plain ? plain : plain = GameKit.Mat(Color.white, 0.3f, 0f, Tx("transit"), key: "transit plain");   // painted or stuck on
    public static Material Pics => pics ? pics : pics = Lit("transitpics", 0.30f, "transit pictures");
    public static Material Led { get { if (!led) { var t = Tx("transit"); led = GameKit.Glow(new Color(0.35f, 0.35f, 0.35f), new Color(1f, 0.62f, 0.22f) * 2.2f, t, t); led.name = "transit led"; led.SetFloat("_Smoothness", 0.55f); } return led; } }
    public static Material Floor => floor ? floor : floor = GameKit.Mat(new Color(0.92f, 0.92f, 0.92f), 0.58f, 0f, Tx("transitfloor"), key: "transit floor");     // granite tiles, one repeat 2.4 m
    public static Material Ceiling => ceiling ? ceiling : ceiling = Lit("transitceiling", 0.10f, "transit ceiling");   // strips of white metal, one repeat 1.5 m

    static bool Find(char ch, out int row, out int i) { row = 0; i = UPPER.IndexOf(ch); if (i >= 0) return true; row = 1; i = LOWER.IndexOf(ch); if (i >= 0) return true; i = LOWER.Length - 1; return false; }
    static float Wide(char ch) { Find(ch, out int r, out int i); return (r == 0 ? w0[i] : w1[i]) * 0.01f; }
    public static float Width(string s, float cap) { float w = 0f; foreach (char c in s) w += Wide(c); return w * cap; }
    static Vector2 Uv(float px, int pair, int row, float py) => new Vector2(px / W, 1f - ((pair * 2 + row) * ROW + py) / H);
    public static Vector2 Blank(int pair) => new Vector2(1960f / W, 1f - ((pair * 2 + 1) * ROW + 50f) / H);
    // Writes s: 'mid' the middle of its capitals, 'right' the reader's right, 'n' towards the reader, 'cap' the height of a capital in metres, smaller if need be to fit 'max'. align -1: mid is the left end, 1: the right end. Returns the width.
    public static float Write(GameKit.MB mb, string s, int pair, Vector3 mid, Vector3 right, Vector3 n, float cap, float max = 1e9f, int align = 0, Vector3? upward = null)
    {
        float w = Width(s, cap); if (w > max) { cap *= max / w; w = max; } Vector3 up = upward ?? Vector3.up; float x = align < 0 ? 0f : align > 0 ? -w : -w * 0.5f, hi = (UPS - 7f) / CAP * cap, lo = -(94f - UPS) / CAP * cap;
        foreach (char c in s) { Find(c, out int r, out int i); float e = x + Wide(c) * cap; if (c != ' ') { var xs = r == 0 ? x0 : x1; Vector3 a = mid + right * x, b = mid + right * e; mb.Quad(a + up * lo, a + up * hi, b + up * hi, b + up * lo, n, Uv(xs[i], pair, r, 94f), Uv(xs[i], pair, r, 7f), Uv(xs[i + 1], pair, r, 7f), Uv(xs[i + 1], pair, r, 94f)); } x = e; }
        return w;
    }
    // a plain board in the ground colour of a pair, w x h metres round 'mid'
    public static void Board(GameKit.MB mb, int pair, Vector3 mid, Vector3 right, Vector3 n, float w, float h) { var t = Blank(pair); Vector3 r = right * w * 0.5f, u = Vector3.up * h * 0.5f; mb.Quad(mid - r - u, mid - r + u, mid + r + u, mid + r - u, n, t, t, t, t); }
    // a picture by its name, w x h metres round 'mid'
    public static void Pic(GameKit.MB mb, string name, Vector3 mid, Vector3 right, Vector3 n, float w, float h, Vector3? upward = null)
    {
        var s = spots[name]; float a = (s.x + 1f) / 2048f, b = (s.x + s.z - 1f) / 2048f, t = 1f - (s.y + 1f) / 2048f, d = 1f - (s.y + s.w - 1f) / 2048f; Vector3 r = right * w * 0.5f, u = (upward ?? Vector3.up) * h * 0.5f; mb.Quad(mid - r - u, mid - r + u, mid + r + u, mid + r - u, n, new Vector2(a, d), new Vector2(a, t), new Vector2(b, t), new Vector2(b, d));
    }
    // a station's number in a red box and its name after it; returns the width of both
    public static float Station(GameKit.MB mb, Metro.Station st, int pair, Vector3 left, Vector3 right, Vector3 n, float cap, float max = 1e9f)
    {
        float box = Width(st.code, cap * 0.8f) + cap * 0.7f; if (left != default) { Board(mb, RED, left + right * box * 0.5f + n * 0.002f, right, n, box, cap * 1.45f); Write(mb, st.code, RED, left + right * box * 0.5f + n * 0.004f, right, n, cap * 0.8f); Write(mb, st.name, pair, left + right * (box + cap * 0.5f), right, n, cap, max - box - cap * 0.5f, -1); } return box + cap * 0.5f + Mathf.Min(Width(st.name, cap), max - box - cap * 0.5f);
    }
}
