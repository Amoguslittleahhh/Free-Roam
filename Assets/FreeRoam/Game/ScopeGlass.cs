using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// What one sees with the eye at a closed scope: a bright round picture, its edge a little soft, the dark inside of the eyepiece round it and nothing else. Every scope has the marks of its real model:
//   Sniper   a long variable scope with a P4 reticle: three heavy posts, a fine cross, ticks every half thousandth (they grow with the magnification, so they always measure true)
//   Chevron  a short 4x combat scope: a lit red chevron, its tip is the aim, and a ladder below it whose rungs are where this very gun's rounds strike at longer range
//   Pso      the 4x scope of the Soviet rifles: a lit chevron with three more below, a scale to both sides, and the curve that tells how far a standing man is
//   Claw     the 4x scope clamped onto submachine guns: the German number four, three posts and a fine cross
//   Ring     the 1.5x scope built into the SAR-21: a fine cross through the whole window, an open ring in the middle and a dot in it
public static class ScopeGlass
{
    public enum Kind { None, Sniper, Chevron, Pso, Claw, Ring }
    static VisualElement glass; static Kind kind; static float fov, shown, last; static Vector2 shade; static GunDef gun; static int frame = -9; static readonly Dictionary<(GunDef, float, float, int), float> falls = new Dictionary<(GunDef, float, float, int), float>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { glass = null; kind = Kind.None; frame = -9; falls.Clear(); shown = 0f; }
    public static bool On => kind != Kind.None && Time.frameCount - frame <= 1 && shown > 0.5f;   // the eye is at a scope: only the world is seen
    public static Kind Of(Arsenal.Slot s) => s == null ? Kind.None : s.optic == GunSights.SCOPE ? s.d.model == "ak47" ? Kind.Pso : s.d.model == "mp5" ? Kind.Claw : Kind.Chevron : s.d.model == "awm" ? Kind.Sniper : s.d.model == "sar21" ? Kind.Ring : Kind.None;

    // asked for in every frame in which the eye is at the glass. k: how far it is there (0..1); off: how far the eye is from the middle of the eyepiece (a share of its radius): then a shadow comes in from that side
    public static void Show(Arsenal.Slot s, float fieldOfView, float k, Vector2 off)
    {
        frame = Time.frameCount; var was = kind; kind = Of(s); gun = s.d; fov = fieldOfView; shown = k; shade = Vector2.ClampMagnitude(off, 0.30f); if (glass == null) { glass = new PaintEl("fill", Paint) { pickingMode = PickingMode.Ignore }; Ui.Root.Insert(0, glass); } Ui.Show(glass, true); float now = fov * 7f + k * 31f + shade.x * 173f + shade.y * 311f + (int)kind * 1000f; if (was != kind || Mathf.Abs(now - last) > 0.05f) { last = now; glass.MarkDirtyRepaint(); }
    }
    // put away when nobody asked for it in this frame (BodyView and WeaponAim call this when they have no scope to show)
    public static void Rest() { if (glass == null || frame == Time.frameCount || kind == Kind.None) return; kind = Kind.None; shown = 0f; last = -1f; Ui.Show(glass, false); }

    // how far below the line of sight a round of this gun is at 'range' metres, as an angle (thousandths); flown exactly as Projectiles does it
    static float Fall(GunDef d, int range)
    {
        var key = (d, Arena.Gravity, Arena.BulletSpeed, range); if (falls.TryGetValue(key, out float a)) return a; float z = BulletSim.ZeroAngle(d), bc = d.bcG7 * 703.0696f, rho = Atmosphere.AirDensity, c = Atmosphere.SpeedOfSound; const float H = 1f / 240f; Vector2 p = Vector2.zero, v = new Vector2(Mathf.Cos(z), Mathf.Sin(z)) * d.v0 * Arena.BulletSpeed;
        for (int i = 0; i < 2400 && p.x < range && v.x > 40f; i++) { float s = v.magnitude; Vector2 n = v - v / s * (Mathf.PI / 8f * rho * s * s * Ammo556.G7Cd(s / c) / bc) * H + Vector2.down * 9.81f * Arena.Gravity * H; p += (v + n) * 0.5f * H; v = n; } return falls[key] = -p.y / Mathf.Max(1f, p.x) * 1000f;
    }

    static void Paint(Painter2D g, Rect r)
    {
        if (kind == Kind.None) return; Vector2 c = r.center; float px = r.height * 0.5f / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), mil = px * 0.001f, R = r.height * (kind == Kind.Pso ? 0.43f : kind == Kind.Ring ? 0.45f : 0.465f), a = Mathf.Clamp01(shown), u = r.height / 1080f; Color ink = new Color(0.015f, 0.015f, 0.018f, 0.96f * a);
        void Line(Vector2 p, Vector2 q, float w, Color k) { g.strokeColor = k; g.lineWidth = w * u; g.BeginPath(); g.MoveTo(p); g.LineTo(q); g.Stroke(); }
        void Hoop(Vector2 m, float rad, float w, Color k) { g.strokeColor = k; g.lineWidth = w; g.BeginPath(); g.Arc(m, rad, Angle.Degrees(0f), Angle.Degrees(360f)); g.Stroke(); }
        void Roof(Vector2 tip, float wide, float high, float w, Color k) { g.strokeColor = k; g.lineWidth = w * u; g.lineJoin = LineJoin.Miter; g.BeginPath(); g.MoveTo(tip + new Vector2(-wide, high)); g.LineTo(tip); g.LineTo(tip + new Vector2(wide, high)); g.Stroke(); }
        Color lit = new Color(1f, 0.16f, 0.07f, a), glow = new Color(0.8f, 0.02f, 0f, 0.35f * a);
        switch (kind)
        {
            case Kind.Sniper:
            {
                foreach (var d in new[] { Vector2.right, Vector2.left, Vector2.up }) { float from = Mathf.Min(10f * mil, R * 0.62f); Line(c + d * from, c + d * R, 9f, ink); Line(c + d * 0.25f * mil, c + d * from, 1.5f, ink); } Line(c + Vector2.down * 0.25f * mil, c + Vector2.down * R, 1.5f, ink);   // (down is up in the coordinates of the interface)
                foreach (var d in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down }) { var n = new Vector2(-d.y, d.x); for (int m = 1; m <= 20; m++) { float at = m * 0.5f * mil; if (at > Mathf.Min(10f * mil, R * 0.60f) + 1f) break; float h = (m % 2 == 0 ? 7f : 3.5f) * u; Line(c + d * at - n * h, c + d * at + n * h, 1.4f, ink); } } g.fillColor = ink; Draw.Dot(g, c, Mathf.Max(1f, 0.035f * mil)); g.Fill(); break;
            }
            case Kind.Chevron:
            {
                Roof(c, 2.9f * mil, 3.9f * mil, 7f, glow); Roof(c, 2.9f * mil, 3.9f * mil, 3.4f, lit); foreach (float e in new[] { -1f, 1f }) { Line(c + new Vector2(e * 9f * mil, 0f), c + new Vector2(e * R, 0f), 1.8f, ink); for (int m = 10; m < 40; m += 5) { float at = m * mil; if (at > R * 0.9f) break; Line(c + new Vector2(e * at, -3f * u), c + new Vector2(e * at, 3f * u), 1.4f, ink); } }
                bool slow = gun.v0 < 500f; int step = slow ? 50 : 100; float first = Mathf.Max(5f, Fall(gun, slow ? 100 : 200)) * mil, low = first; for (int i = 0; i < 4; i++) { int range = (slow ? 100 : 200) + i * step; float y = Fall(gun, range) * mil; if (y < 4.6f * mil) { low = Mathf.Max(low, 4.6f * mil); continue; } float w = 0.24f / range * 1000f * mil; Line(c + new Vector2(-w, y), c + new Vector2(w, y), 1.9f, ink); low = Mathf.Max(low, y); } Line(c + new Vector2(0f, 4.6f * mil), c + new Vector2(0f, low + 2f * mil), 1.6f, ink); break;   // each rung is as wide as a man's shoulders at its range
            }
            case Kind.Pso:
            {
                for (int i = 0; i < 4; i++) { float y = i == 0 ? 0f : Mathf.Max(3.2f * i, Fall(gun, 200 + i * 100)) * mil; Roof(c + new Vector2(0f, y), 1.5f * mil, 2f * mil, i == 0 ? 5.5f : 4f, glow); Roof(c + new Vector2(0f, y), 1.5f * mil, 2f * mil, i == 0 ? 2.8f : 2f, i == 0 ? lit : ink); }
                foreach (float e in new[] { -1f, 1f }) { Line(c + new Vector2(e * 3f * mil, 0f), c + new Vector2(e * 11f * mil, 0f), 1.5f, ink); for (int m = 1; m <= 10; m++) Line(c + new Vector2(e * m * mil, 0f), c + new Vector2(e * m * mil, (m % 5 == 0 ? 2.1f : 1.1f) * mil), 1.5f, ink); }
                // the range finder: the man's feet on the line, his head on the curve (1.7 m; from left to right 1000 to 200 m)
                Vector2 f0 = c + new Vector2(-15f * mil, 11f * mil); Line(f0, f0 + new Vector2(13f * mil, 0f), 1.6f, ink); g.strokeColor = ink; g.lineWidth = 1.8f * u; g.BeginPath(); for (int i = 0; i <= 24; i++) { float range = Mathf.Lerp(1000f, 200f, i / 24f), x = (1f - (range - 200f) / 800f) * 13f * mil; var q = f0 + new Vector2(x, -1.7f / range * 1000f * mil); if (i == 0) g.MoveTo(q); else g.LineTo(q); } g.Stroke(); foreach (int range in new[] { 1000, 800, 600, 400, 200 }) { float x = (1f - (range - 200f) / 800f) * 13f * mil, y = 1.7f / range * 1000f * mil; Line(f0 + new Vector2(x, -y), f0 + new Vector2(x, -y - 0.8f * mil), 1.5f, ink); } break;
            }
            case Kind.Claw:
            {
                float gap = 7.5f * mil; foreach (var d in new[] { Vector2.right, Vector2.left, Vector2.up }) { Line(c + d * gap, c + d * R, 10f, ink); } Line(c + Vector2.left * gap, c + Vector2.right * gap, 1.7f, ink); Line(c + Vector2.up * gap, c + Vector2.down * R, 1.7f, ink); break;
            }
            case Kind.Ring:
            {
                foreach (var d in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down }) Line(c + d * R * 0.112f, c + d * R, 2.6f, ink); Hoop(c, R * 0.085f, R * 0.042f, ink); g.fillColor = ink; Draw.Dot(g, c, R * 0.011f); g.Fill(); break;
            }
        }
        // the eyepiece: black all round, the edge of the picture soft; an eye that is not quite in the middle loses a crescent on one side
        Vector2 o = c + shade * R * 0.55f; Color black = new Color(0f, 0f, 0f, a); void Mask(Vector2 m, float rad) { g.fillColor = black; g.BeginPath(); g.MoveTo(new Vector2(r.xMin - 4f, r.yMin - 4f)); g.LineTo(new Vector2(r.xMax + 4f, r.yMin - 4f)); g.LineTo(new Vector2(r.xMax + 4f, r.yMax + 4f)); g.LineTo(new Vector2(r.xMin - 4f, r.yMax + 4f)); g.ClosePath(); g.MoveTo(m + new Vector2(rad, 0f)); g.Arc(m, rad, Angle.Degrees(0f), Angle.Degrees(360f)); g.ClosePath(); g.Fill(FillRule.OddEven); }
        Mask(c, R); if (shade.sqrMagnitude > 1e-5f) Mask(o, R * 1.04f); const int SOFT = 14; for (int i = 0; i < SOFT; i++) { float q = (i + 0.5f) / SOFT, w = R * 0.10f / SOFT; Hoop(c, R - R * 0.10f * q, w * 1.25f, new Color(0f, 0f, 0f, a * 0.80f * (1f - q) * (1f - q))); if (shade.sqrMagnitude > 1e-4f) Hoop(o, R * 1.04f - R * 0.20f * q, w * 2.5f, new Color(0f, 0f, 0f, a * 0.55f * (1f - q) * (1f - q))); }
        // the rubber and the metal of the eyepiece, hardly lit
        Hoop(c, R * 1.018f, R * 0.030f, new Color(0.055f, 0.057f, 0.062f, a)); Hoop(c, R * 1.060f, R * 0.045f, new Color(0.022f, 0.023f, 0.026f, a)); Hoop(c, R * 1.004f, R * 0.005f, new Color(0.14f, 0.15f, 0.17f, a * 0.8f));
    }
}
