using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// What one sees with the eye at a closed scope: a bright round picture, its edge a little soft, the dark inside of the eyepiece round it and nothing else. Every scope has the marks of its real model:
//   Sniper   a long variable scope with a P4 reticle: three heavy posts, a fine cross, a scale in half thousandths, a range finder (all of it grows with the magnification, so it always measures true)
//   Chevron  a short 4x combat scope: a lit red chevron, its tip is the aim, and a ladder below it whose rungs are where this very gun's rounds strike at longer range
//   Pso      the 4x scope of the Soviet rifles: a lit chevron with three more below, a scale to both sides, and the curve that tells how far a standing man is
//   Claw     the 4x scope clamped onto submachine guns: two bars with a scale and a pointed post
//   Ring     the scope built into the SAR-21 (1.5x, or 3x): measured on a photograph taken through it. A fine cross through the whole window, a black ring whose outer edge lies at a tenth of the window's radius and its hole at a twentieth, a tiny dot in the hole;
//            round the dark eyepiece the world goes on, as in that photograph
public static class ScopeGlass
{
    public enum Kind { None, Sniper, Chevron, Pso, Claw, Ring }
    static VisualElement glass; static Kind kind; static float fov, shown, last; static Vector2 shade; static GunDef gun; static int frame = -9; static readonly Dictionary<(GunDef, float, float, int), float> falls = new Dictionary<(GunDef, float, float, int), float>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { glass = housing = shadow = null; bars = null; ringTex = shadeTex = ownTex = ownShade = null; kind = Kind.None; frame = -9; falls.Clear(); shown = 0f; }
    public static bool On => kind != Kind.None && Time.frameCount - frame <= 1 && shown > 0.5f;   // the eye is at a scope: only the world is seen
    public static Kind Of(Arsenal.Slot s) => s == null ? Kind.None : s.optic == GunSights.SCOPE ? s.d.model == "ak47" ? Kind.Pso : s.d.model == "mp5" ? Kind.Claw : Kind.Chevron : s.d.model == "awm" ? Kind.Sniper : s.d.model == "sar21" && s.optic != GunSights.DOT ? Kind.Ring : Kind.None;

    // asked for in every frame in which the eye is at the glass. k: how far it is there (0..1); off: how far the eye is from the middle of the eyepiece (a share of its radius): then a shadow comes in from that side
    public static void Show(Arsenal.Slot s, float fieldOfView, float k, Vector2 off)
    {
        frame = Time.frameCount; var was = kind; kind = Of(s); gun = s.d; fov = fieldOfView; shown = k; shade = Vector2.ClampMagnitude(off, 0.30f); if (glass == null) { glass = new PaintEl("fill", Paint) { pickingMode = PickingMode.Ignore }; Ui.Root.Insert(0, glass); } Ui.Show(glass, true); float now = fov * 7f + k * 31f + shade.x * 173f + shade.y * 311f + (int)kind * 1000f; if (was != kind || Mathf.Abs(now - last) > 0.05f) { last = now; glass.style.opacity = shown; glass.MarkDirtyRepaint(); Around(); }
    }
    // put away when nobody asked for it in this frame (BodyView and WeaponAim call this when they have no scope to show)
    public static void Rest() { if (glass == null || frame == Time.frameCount || kind == Kind.None) return; kind = Kind.None; shown = 0f; last = -1f; Ui.Show(glass, false); }

    // how far below the line of sight a round of this gun is at 'range' metres, as an angle (thousandths); flown exactly as Projectiles does it
    public static float Drop(GunDef d, int range)
    {
        var key = (d, Arena.Gravity, Arena.BulletSpeed, range); if (falls.TryGetValue(key, out float a)) return a; float z = BulletSim.ZeroAngle(d), bc = d.bcG7 * 703.0696f, rho = Atmosphere.AirDensity, c = Atmosphere.SpeedOfSound; const float H = 1f / 240f; Vector2 p = Vector2.zero, v = new Vector2(Mathf.Cos(z), Mathf.Sin(z)) * d.v0 * Arena.BulletSpeed;
        for (int i = 0; i < 2400 && p.x < range && v.x > 40f; i++) { float s = v.magnitude; Vector2 n = v - v / s * (Mathf.PI / 8f * rho * s * s * Ammo556.G7Cd(s / c) / bc) * H + Vector2.down * 9.81f * Arena.Gravity * H; p += (v + n) * 0.5f * H; v = n; } return falls[key] = -p.y / Mathf.Max(1f, p.x) * 1000f;
    }

    // a small filled circle that stays round (the painter makes triangles of arcs a few points wide)
    public static void Round(Painter2D g, Vector2 m, float rad) { const int N = 20; g.BeginPath(); for (int i = 0; i < N; i++) { float a = (i + 0.5f) * 2f * Mathf.PI / N; var q = m + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad; if (i == 0) g.MoveTo(q); else g.LineTo(q); } g.ClosePath(); g.Fill(); }
    public static void Loop(Painter2D g, Vector2 m, float rad) { const int N = 40; g.BeginPath(); for (int i = 0; i < N; i++) { float a = i * 2f * Mathf.PI / N; var q = m + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad; if (i == 0) g.MoveTo(q); else g.LineTo(q); } g.ClosePath(); g.Stroke(); }
    // the figures on the glass, as strokes in a box one wide and one high
    static readonly Dictionary<char, Vector2[]> Strokes = new Dictionary<char, Vector2[]>
    {
        ['0'] = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f) }, ['1'] = new[] { new Vector2(0.5f, 0f), new Vector2(0.5f, 1f) }, ['2'] = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0.45f), new Vector2(0f, 1f), new Vector2(1f, 1f) },
        ['4'] = new[] { new Vector2(0.72f, 1f), new Vector2(0.72f, 0f), new Vector2(0f, 0.68f), new Vector2(1.05f, 0.68f) }, ['6'] = new[] { new Vector2(0.9f, 0f), new Vector2(0f, 0.55f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(0.05f, 0.5f) }, ['7'] = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.35f, 1f) }, ['8'] = new[] { new Vector2(0.08f, 0.46f), new Vector2(0.08f, 0f), new Vector2(0.92f, 0f), new Vector2(0.92f, 0.46f), new Vector2(0f, 0.46f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0.46f) },
    };

    static void Paint(Painter2D g, Rect r)
    {
        if (kind == Kind.None) return; Vector2 c = r.center; float px = r.height * 0.5f / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), mil = px * 0.001f, R = r.height * 0.5f * Glass(kind), a = Mathf.Clamp01(shown), u = r.height / 1080f; Color ink = new Color(0.015f, 0.015f, 0.018f, 0.96f * a);
        void Line(Vector2 p, Vector2 q, float w, Color k) { g.strokeColor = k; g.lineWidth = w * u; g.BeginPath(); g.MoveTo(p); g.LineTo(q); g.Stroke(); }
        void Hoop(Vector2 m, float rad, float w, Color k) { g.strokeColor = k; g.lineWidth = w; g.BeginPath(); g.Arc(m, rad, Angle.Degrees(0f), Angle.Degrees(360f)); g.Stroke(); }
        void Roof(Vector2 tip, float wide, float high, float w, Color k) { g.strokeColor = k; g.lineWidth = w * u; g.lineJoin = LineJoin.Miter; g.BeginPath(); g.MoveTo(tip + new Vector2(-wide, high)); g.LineTo(tip); g.LineTo(tip + new Vector2(wide, high)); g.Stroke(); }
        Color lit = new Color(1f, 0.25f, 0.10f, a), glow = new Color(1f, 0.10f, 0.03f, 0.34f * a);
        // all measures are those of the makers' drawings (1 MOA = 0.2909 thousandths); a line thinner than the screen can show is drawn as thin as it can
        const float MOA = 0.2909f; float W(float mils) => Mathf.Max(mils * mil, 1.25f * u); Vector2 At(float x, float y) => c + new Vector2(x, y) * mil; void Mark(float x0, float y0, float x1, float y1, float w, Color k) => Line(At(x0, y0), At(x1, y1), W(w) / u, k);
        void Digits(string t, Vector2 mid, float h, Color k)
        {
            float w = h * 0.52f, step = w * 1.5f; Vector2 o = mid - new Vector2((t.Length - 1) * step * 0.5f + w * 0.5f, h * 0.5f); g.strokeColor = k; g.lineWidth = Mathf.Max(1.1f * u, h * 0.11f); g.lineJoin = LineJoin.Round;
            foreach (char ch in t) { if (Strokes.TryGetValue(ch, out var p)) { g.BeginPath(); g.MoveTo(o + new Vector2(p[0].x * w, p[0].y * h)); for (int i = 1; i < p.Length; i++) g.LineTo(o + new Vector2(p[i].x * w, p[i].y * h)); g.Stroke(); } o.x += step; }
        }
        float rim = R / mil;   // the edge of the picture, in thousandths
        switch (kind)
        {
            case Kind.Sniper:
            {   // P4: posts one thousandth thick from five out, left, right and above; a scale in halves, every fifth longer; below it the lines between which a target one metre high stands at 1000, 800, 600 and 400 m
                const float F = 0.067f; foreach (float e in new[] { -1f, 1f }) { Mark(e * 5f, 0f, e * rim, 0f, 1f, ink); Mark(e, 0f, e * 5f, 0f, F, ink); Mark(0f, 0f, e * 0.65f, 0f, F, ink); Mark(0f, 0f, 0f, e * 0.65f, F, ink); } Mark(0f, -5f, 0f, -rim, 1f, ink); Mark(0f, -1f, 0f, -5f, F, ink); Mark(0f, 1f, 0f, rim, F, ink);
                bool halves = mil * 0.5f > 3.2f * u; for (int i = 2; i < 100; i++) { bool whole = i % 2 == 0, five = i % 10 == 0; float at = i * 0.5f; if (!whole && !halves) continue; if (at < 4.9f) foreach (float e in new[] { -1f, 1f }) { float h = whole ? 0.5f : 0.27f; Mark(e * at, -h, e * at, h, F, ink); if (e < 0f) Mark(-h, -at, h, -at, F, ink); } if (at < Mathf.Min(rim * 0.96f, 30f)) { float h = five ? 1f : whole ? 0.5f : 0.27f; Mark(-h, at, h, at, F, ink); } }
                Mark(-8f, 10f, 8f, 10f, F, ink); Mark(-8f, 9f, -5f, 9f, F, ink); Mark(-4f, 8.75f, -1f, 8.75f, F, ink); Mark(1f, 8.33f, 4f, 8.33f, F, ink); Mark(5f, 7.5f, 8f, 7.5f, F, ink); break;
            }
            case Kind.Chevron:
            {   // the chevron: 5.5 MOA wide, 4.1 high, its tip the point of aim at 100 m. The post below it begins where the round strikes at the next range, each rung is a hundred metres further and as wide as a man's shoulders (19 inches) there
                void Arrow(float grow, Color k) { float wide = 2.75f * MOA + grow, low = 4.1f * MOA + grow * 0.6f; g.fillColor = k; g.BeginPath(); g.MoveTo(At(0f, -grow)); g.LineTo(At(wide, low)); g.LineTo(At(wide * 0.51f - grow * 0.6f, low)); g.LineTo(At(0f, 2f * MOA + grow)); g.LineTo(At(-wide * 0.51f + grow * 0.6f, low)); g.LineTo(At(-wide, low)); g.ClosePath(); g.Fill(); }
                Arrow(0.22f, glow); Arrow(0f, lit); Color half = new Color(0.45f, 0.03f, 0.02f, 0.95f * a); int first = 0; float last = 0f; for (int range = 200; range <= 800; range += 100)
                {
                    float y = Drop(gun, range); if (y < 4.3f * MOA) continue; if (y > 62f * MOA || y > rim * 0.8f) break; if (first == 0) { first = range; last = y; continue; } int n = (range - first) / 100; Color k = n == 1 ? lit : n <= 3 ? half : ink; Mark(0f, last, 0f, y, 0.4f * MOA, k); float w = 0.2413f / range * 1000f; Mark(-w, y, w, y, 0.4f * MOA, k); last = y;
                    if (range % 200 == 0) Digits((range / 100).ToString(), At(0f, y) + new Vector2(Mathf.Max(w * mil + 7f * u, 4.6f * MOA * mil), 0f), Mathf.Clamp(2.6f * MOA * mil, 8.5f * u, 15f * u), k);
                }
                break;
            }
            case Kind.Pso:
            {   // one thousandth a step to both sides; the lower chevrons are this rifle's own 300, 400 and 500 m; the range finder: a man of 1.7 m with his feet on the line touches the curve at his distance
                Color red = ink; void Peak(float y, float wide, float high, float w, Color k) => Roof(At(0f, y), wide * mil, high * mil, Mathf.Max(w, W(0.2f) / u), k); Peak(0f, 0.75f, 1.05f, 4.5f, glow); Peak(0f, 0.75f, 1.05f, 1.9f, lit); float low = 3f; for (int i = 1; i <= 3; i++) { float y = Drop(gun, 200 + i * 100); if (y < 2f * i || y > 30f) continue; Peak(y, 0.42f, 0.95f, 1.5f, lit); low = y; }
                float post = Mathf.Max(12.8f, low + 2f); Mark(0f, post, 0f, post + 20f, 0.15f, red); foreach (float e in new[] { -1f, 1f }) { Mark(e * 12f, 0f, e * 32f, 0f, 0.15f, red); for (int m = 1; m <= 10; m++) Mark(e * m, 0f, e * m, m % 5 == 0 ? 2f : 1f, 0.15f, red); Digits("10", At(e * 10f, 4f), Mathf.Max(8.5f * u, 2.2f * mil), red); }
                const float FEET = 20f; float X(float range) => Mathf.Lerp(-5.4f, -31.7f, (range - 200f) / 800f); Mark(-31.7f, FEET, -5.4f, FEET, 0.15f, red); Digits("17", At(-5.6f, FEET + 2.4f), Mathf.Max(8.5f * u, 2.2f * mil), red); Mark(-5.6f, FEET + 3.3f, -5.9f, FEET + 4f, 0.15f, red);
                for (int range = 200; range <= 1000; range += 100) { float x = X(range), y = FEET - 1700f / range; bool even = range % 200 == 0; Mark(x, y - 0.3f, x, y - (even ? 2.2f : 1.2f), 0.15f, red); float r0 = Mathf.Max(200f, range - 36f), r1 = Mathf.Min(1000f, range + 36f); Mark(X(r0), FEET - 1700f / r0, X(r1), FEET - 1700f / r1, 0.15f, red); if (even) Digits((range / 100).ToString(), At(x, y - 4.2f), Mathf.Max(8.5f * u, 2.2f * mil), red); } break;
            }
            case Kind.Claw:
            {   // bars one thousandth thick from ten out, a stroke every five (four and two and a half high); the post one and a half thick, its point, at sixty degrees, is the aim
                foreach (float e in new[] { -1f, 1f }) { Mark(e * 10f, 0.5f, e * rim, 0.5f, 1f, ink); for (int m = 10; m < rim - 4f; m += 5) Mark(e * m, 0f, e * m, m % 10 == 0 ? -4f : -2.5f, 0.15f, ink); }
                g.fillColor = ink; g.BeginPath(); g.MoveTo(At(-0.25f, 0f)); g.LineTo(At(0.25f, 0f)); g.LineTo(At(0.75f, 0.87f)); g.LineTo(At(0.75f, rim)); g.LineTo(At(-0.75f, rim)); g.LineTo(At(-0.75f, 0.87f)); g.ClosePath(); g.Fill(); break;
            }
            case Kind.Ring:
            {
                Color black = new Color(0.012f, 0.012f, 0.014f, a); foreach (var d in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down }) Line(c + d * R * 0.097f, c + d * R, Mathf.Max(R * 0.0168f / u, 1.5f), black); g.strokeColor = black; g.lineWidth = R * 0.05f; Loop(g, c, R * 0.075f); g.fillColor = black; Round(g, c, Mathf.Max(R * 0.0042f, 1.1f * u)); break;
            }
        }
    }

    // ---------- what is round the picture ----------
    // Seen from a few centimetres the eyepiece is a broad dark ring out of focus: a deep shadow where the glass ends, then the metal and rubber of the housing with a little light on the upper left, its outer edge lost in the dark. Worked out once, as a picture
    const int TEX = 768; const float REACH = 2.1f;   // the picture reaches as far as this many radii of the glass
    static Texture2D Housing(bool body, bool own = false)
    {
        var t = new Texture2D(TEX, TEX, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = body ? "eyepiece" : "eye shadow", hideFlags = HideFlags.DontSave }; var c = new Color32[TEX * TEX]; float S(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
        for (int y = 0; y < TEX; y++) for (int x = 0; x < TEX; x++)
        {
            float u = ((x + 0.5f) / TEX * 2f - 1f) * REACH, v = ((y + 0.5f) / TEX * 2f - 1f) * REACH, r = Mathf.Sqrt(u * u + v * v); float al, g = 0f;
            if (!body) { al = S(0.90f, 1.22f, r) * (own ? 1f - S(1.24f, 1.34f, r) : 1f); c[y * TEX + x] = new Color32(0, 0, 0, (byte)(al * 255f)); continue; }
            al = Mathf.Max(0.20f * S(0.62f, 1f, r), S(0.965f, 1.006f, r)); float light = r > 0.01f ? Mathf.Clamp01((-u * 0.50f + v * 0.86f) / r * 0.5f + 0.5f) : 0f, ring = S(1.03f, 1.13f, r) * (1f - S(1.36f, 1.62f, r)), lip = S(1.06f, 1.12f, r) * (1f - S(1.13f, 1.22f, r));
            g = ring * (0.050f + 0.075f * light * light) + lip * 0.055f * light * light * light; if (own) { float top = (1f - S(0.50f, 0.64f, Mathf.Abs(u + 0.10f) + (v - 1.2f) * 0.22f)) * S(1.0f, 1.1f, v), leg = (1f - S(0.84f, 1.02f, Mathf.Abs(u) - (-v - 1.2f) * 0.10f)) * S(1.0f, 1.1f, -v), rim = 1f - S(1.22f, 1.37f, r); al *= Mathf.Max(rim, Mathf.Max(top, leg) * 0.985f); g = g * 0.55f * rim; }
            float grain = Mathf.PerlinNoise(x * 0.9f + 7f, y * 0.9f + 3f) * 0.010f * ring; g = Mathf.Max(0f, g + grain - 0.005f * ring); c[y * TEX + x] = new Color32((byte)(g * 250f), (byte)(g * 252f), (byte)(g * 262f), (byte)(al * 255f));
        }
        t.SetPixels32(c); t.Apply(false, true); return t;
    }
    static Texture2D ringTex, shadeTex, ownTex, ownShade; static VisualElement housing, shadow; static VisualElement[] bars;
    public static void Prepare() { if (!ringTex) ringTex = Housing(true); if (!shadeTex) shadeTex = Housing(false); if (!ownTex) ownTex = Housing(true, true); if (!ownShade) ownShade = Housing(false, true); }
    // how large the glass is on the screen, a share of half its height: long scopes sit close to the eye, short ones show more of their housing
    static float Glass(Kind k) => k == Kind.Sniper ? 0.84f : k == Kind.Ring ? 0.66f : 0.74f;
    static void Around()
    {
        Prepare(); if (housing == null) { VisualElement E(Texture2D t) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; e.style.position = Position.Absolute; if (t) { e.style.backgroundImage = t; e.style.backgroundSize = new BackgroundSize(Length.Percent(100f), Length.Percent(100f)); } else e.style.backgroundColor = Color.black; glass.Add(e); return e; } shadow = E(shadeTex); housing = E(ringTex); bars = new[] { E(null), E(null), E(null), E(null), E(null), E(null), E(null), E(null) }; }
        var area = glass.contentRect; if (area.width < 1f || float.IsNaN(area.width)) return; float R = area.height * 0.5f * Glass(kind), half = R * REACH; void Put(VisualElement e, float x0, float y0, float x1, float y1) { e.style.left = x0; e.style.top = y0; e.style.width = Mathf.Max(0f, x1 - x0); e.style.height = Mathf.Max(0f, y1 - y0); }
        void Square(VisualElement e, int bar, Vector2 m) { Put(e, m.x - half, m.y - half, m.x + half, m.y + half); Put(bars[bar], -4f, -4f, m.x - half + 1f, area.height + 4f); Put(bars[bar + 1], m.x + half - 1f, -4f, area.width + 4f, area.height + 4f); Put(bars[bar + 2], -4f, -4f, area.width + 4f, m.y - half + 1f); Put(bars[bar + 3], -4f, m.y + half - 1f, area.width + 4f, area.height + 4f); }
        bool ring = kind == Kind.Ring; housing.style.backgroundImage = ring ? ownTex : ringTex; shadow.style.backgroundImage = ring ? ownShade : shadeTex; for (int i = 0; i < 4; i++) Ui.Show(bars[i], !ring);
        Square(housing, 0, area.center); bool off = shade.sqrMagnitude > 1e-5f; Ui.Show(shadow, off); for (int i = 4; i < 8; i++) Ui.Show(bars[i], off && !ring); if (off) Square(shadow, 4, area.center + shade * R * 0.9f);
    }
}
