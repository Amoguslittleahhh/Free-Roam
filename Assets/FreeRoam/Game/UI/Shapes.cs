using System;
using UnityEngine;
using UnityEngine.UIElements;

// Everything on screen that is drawn rather than written: small helpers for lines and boxes, icons (UI/Icons.cs), ring gauges, bars that show what was just lost, shaded edges. All vector shapes, sharp at any size.
public static class Draw
{
    public static void Poly(Painter2D p, Vector2 o, float s, ReadOnlySpan<float> xy)
    {
        p.BeginPath(); p.MoveTo(o + new Vector2(xy[0], xy[1]) * s); for (int i = 2; i < xy.Length; i += 2) p.LineTo(o + new Vector2(xy[i], xy[i + 1]) * s); p.ClosePath();
    }
    public static void Rect(Painter2D p, float x, float y, float w, float h) { p.BeginPath(); p.MoveTo(new Vector2(x, y)); p.LineTo(new Vector2(x + w, y)); p.LineTo(new Vector2(x + w, y + h)); p.LineTo(new Vector2(x, y + h)); p.ClosePath(); }
    public static void Round(Painter2D p, float x, float y, float w, float h, float r) { p.BeginPath(); RoundTo(p, x, y, w, h, r); }
    public static void RoundTo(Painter2D p, float x, float y, float w, float h, float r)
    {
        r = Mathf.Min(r, Mathf.Min(w, h) * 0.5f); if (r < 0.2f) { p.MoveTo(new Vector2(x, y)); p.LineTo(new Vector2(x + w, y)); p.LineTo(new Vector2(x + w, y + h)); p.LineTo(new Vector2(x, y + h)); p.ClosePath(); return; }
        p.MoveTo(new Vector2(x + r, y)); p.LineTo(new Vector2(x + w - r, y)); p.Arc(new Vector2(x + w - r, y + r), r, Angle.Degrees(270f), Angle.Degrees(360f)); p.LineTo(new Vector2(x + w, y + h - r)); p.Arc(new Vector2(x + w - r, y + h - r), r, Angle.Degrees(0f), Angle.Degrees(90f));
        p.LineTo(new Vector2(x + r, y + h)); p.Arc(new Vector2(x + r, y + h - r), r, Angle.Degrees(90f), Angle.Degrees(180f)); p.LineTo(new Vector2(x, y + r)); p.Arc(new Vector2(x + r, y + r), r, Angle.Degrees(180f), Angle.Degrees(270f)); p.ClosePath();
    }
    public static void Dot(Painter2D p, Vector2 c, float r) { p.BeginPath(); p.Arc(c, r, Angle.Degrees(0f), Angle.Degrees(360f)); p.ClosePath(); }
    public static void ArcLine(Painter2D p, Vector2 c, float r, float a0, float a1) { if (Mathf.Abs(a1 - a0) < 0.05f) return; p.BeginPath(); if (a1 < a0) (a0, a1) = (a1, a0); p.Arc(c, r, Angle.Degrees(a0), Angle.Degrees(a1)); p.Stroke(); }
    public static void Seg(Painter2D p, Vector2 a, Vector2 b) { p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.Stroke(); }
    public static Vector2 At(Vector2 c, float r, float deg) { float a = deg * Mathf.Deg2Rad; return new Vector2(c.x + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r); }

    public static void Icon(Painter2D p, Ico k, Vector2 o, float s, Color c) => Icons.Paint(p, k, o, s, c);
}

public class IconEl : VisualElement
{
    Ico icon; Color tint = Ui.Text;
    public IconEl(Ico i, Color c, string cls) { icon = i; tint = c; pickingMode = PickingMode.Ignore; Ui.Cls(this, "icon " + cls); generateVisualContent += G; }
    public void Set(Ico i, Color c) { if (i == icon && c == tint) return; icon = i; tint = c; MarkDirtyRepaint(); }
    void G(MeshGenerationContext m) { var r = contentRect; if (r.width < 1f || icon == Ico.None) return; float s = Mathf.Min(r.width, r.height); Icons.Paint(m.painter2D, icon, r.position + (r.size - Vector2.one * s) * 0.5f, s, tint, s < 20f ? 2.4f : 2f); }
}

// an element drawn by a function; call MarkDirtyRepaint() when what it shows has changed
public class PaintEl : VisualElement
{
    public PaintEl(string cls, Action<Painter2D, Rect> draw) { pickingMode = PickingMode.Ignore; Ui.Cls(this, cls); generateVisualContent += m => { var r = contentRect; if (r.width >= 1f && r.height >= 1f) draw(m.painter2D, r); }; }
}

// A value that falls leaves a pale trace which follows a moment later, so that one sees how much was lost. Draws again only while something moves.
public struct Trail
{
    public float now, ghost; float wait; public bool Move(float v, float dt)
    {
        bool moved = Mathf.Abs(v - now) > 0.002f || v != now && (v <= 0f || v >= 1f); if (moved) { if (v < now - 0.004f) { wait = 0.45f; ghost = Mathf.Max(ghost, now); } now = v; }
        if (ghost > now) { if (wait > 0f) wait -= dt; else { ghost = Mathf.MoveTowards(ghost, now, dt * (0.25f + (ghost - now) * 3f)); moved = true; } } else if (ghost < now) ghost = now; return moved;
    }
}

// a round gauge with an icon in it: stamina, hunger, an energy drink, a battery
public class Dial : VisualElement
{
    Trail v; Color c; readonly IconEl icon; Ico ico; bool low; readonly Label text;
    public Dial(VisualElement parent, Ico i, Color col, string cls = "") { pickingMode = PickingMode.Ignore; Ui.Cls(this, "dial " + cls); c = col; ico = i; Ui.Shadow(this, 24); generateVisualContent += G; icon = new IconEl(i, col, "dial-icon"); Add(icon); text = Ui.Label(this, "", "dial-text disp"); Ui.Show(text, false); parent?.Add(this); v.now = v.ghost = 1f; }
    // warn: below this it turns red
    public void Set(float value, float dt, float warn = 0.2f) { bool l = value < warn; if (l != low) { low = l; icon.Set(ico, l ? Ui.Red : c); MarkDirtyRepaint(); } if (v.Move(Mathf.Clamp01(value), dt)) MarkDirtyRepaint(); }
    public void Look(Ico i, Color col) { if (i == ico && col == c) return; ico = i; c = col; icon.Set(i, low ? Ui.Red : c); MarkDirtyRepaint(); }
    public void Text(string s) { Ui.Show(text, s != null); if (s != null) text.Set(s); }
    void G(MeshGenerationContext m)
    {
        var r = contentRect; if (r.width < 4f) return; var p = m.painter2D; var o = r.center; float R = r.width * 0.5f; p.fillColor = Ui.Plate1; Draw.Dot(p, o, R); p.Fill(); float w = R * 0.17f, q = R - w * 0.5f - 2f; p.lineCap = LineCap.Butt; p.lineWidth = w;
        p.strokeColor = Ui.Line; Draw.Dot(p, o, q); p.Stroke(); if (v.ghost > v.now + 0.003f) { p.strokeColor = Ui.Text; Draw.ArcLine(p, o, q, -90f + 360f * v.now, -90f + 360f * v.ghost); } if (v.now > 0.003f) { p.strokeColor = low ? Ui.Red : c; if (v.now > 0.997f) { Draw.Dot(p, o, q); p.Stroke(); } else Draw.ArcLine(p, o, q, -90f, -90f + 360f * v.now); }
    }
}

// a straight bar (progress, a figure, a stock); solid colours, round ends
public class Bar : VisualElement
{
    readonly VisualElement fill; float was = -1f; Color cwas;
    public Bar(VisualElement parent, string cls, Color c, float v = 0f) { pickingMode = PickingMode.Ignore; Ui.Cls(this, "bar " + cls); fill = Ui.Box(this, "bar-fill"); fill.style.backgroundColor = cwas = c; parent?.Add(this); Set(v); }
    public void Set(float v) { v = Mathf.Clamp01(v); if (Mathf.Abs(v - was) < 0.002f && (v > 0f || was == 0f)) return; was = v; fill.style.width = Length.Percent(v * 100f); }
    public void Tint(Color c) { if (c == cwas) return; cwas = c; fill.style.backgroundColor = c; }
}

// A strip of stations as over the doors of a train: a line in its colour, a ring for every stop, the names beneath, and where one is.
public class Strip : VisualElement
{
    readonly Label[] names; Color c = Ui.Transit; int count, on = -1; float run; bool stand; float pad = 60f;
    public Strip(VisualElement parent, int most, string cls = "") { pickingMode = PickingMode.Ignore; Ui.Cls(this, "strip " + cls); names = new Label[most]; for (int i = 0; i < most; i++) names[i] = Ui.Label(this, "", "strip-name"); generateVisualContent += G; RegisterCallback<GeometryChangedEvent>(_ => Lay()); parent?.Add(this); }
    public void Set(Color col, int n, Func<int, string> name) { c = col; count = Mathf.Min(n, names.Length); for (int i = 0; i < names.Length; i++) { Ui.Show(names[i], i < count); if (i < count) names[i].Set(name(i)); } Lay(); MarkDirtyRepaint(); }
    // on: the stop that is lit; run: how far the train is on its way to it from the left edge (0..1); stand: it is there
    public void At(int i, float r, bool here) { if (i == on && here == stand && Mathf.Abs(r - run) < 0.004f) return; if (i != on) for (int k = 0; k < names.Length; k++) names[k].EnableInClassList("strip-on", k == i); on = i; run = r; stand = here; MarkDirtyRepaint(); }
    float X(int i) { float w = contentRect.width; return count < 2 ? w * 0.5f : pad + (w - 2f * pad) * i / (count - 1); }
    void Lay() { if (!(contentRect.width > 1f)) return; float w = count < 2 ? contentRect.width : (contentRect.width - 2f * pad) / (count - 1); for (int i = 0; i < count; i++) { names[i].style.left = X(i) - w * 0.5f; names[i].style.width = w; } MarkDirtyRepaint(); }
    void G(MeshGenerationContext m)
    {
        var r = contentRect; if (r.width < 10f || count < 1) return; var p = m.painter2D; const float Y = 17f; p.lineCap = LineCap.Round; p.lineWidth = 9f; p.strokeColor = c; Draw.Seg(p, new Vector2(8f, Y), new Vector2(r.width - (count > 1 ? 8f : 0f), Y));
        for (int i = 0; i < count; i++) { var o = new Vector2(X(i), Y); bool lit = i == on; p.fillColor = Ui.Text; Draw.Dot(p, o, lit ? 13f : 9f); p.Fill(); p.fillColor = lit && stand ? Ui.Amber : lit ? c : Ui.Plate1; Draw.Dot(p, o, lit ? 8f : 5f); p.Fill(); }
        if (on < 0 || stand) return; float x = Mathf.Lerp(8f, X(on) - 24f, run); p.fillColor = Ui.Amber; p.strokeColor = Ui.Ink; p.lineWidth = 3f; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(new Vector2(x - 7f, Y - 10f)); p.LineTo(new Vector2(x + 10f, Y)); p.LineTo(new Vector2(x - 7f, Y + 10f)); p.ClosePath(); p.Stroke(); p.Fill();
    }
}

// darkening from one edge (or all round) so white text stays readable on a bright street
public class Shade : VisualElement
{
    public enum From { Left, Right, Top, Bottom, Edges }
    static readonly ushort[] quad = { 0, 1, 2, 0, 2, 3 };
    readonly From from; Color c;
    public Shade(From f, Color col, string cls) { from = f; c = col; pickingMode = PickingMode.Ignore; Ui.Cls(this, cls); generateVisualContent += G; }
    void G(MeshGenerationContext m)
    {
        var r = contentRect; if (r.width < 1f) return; Color z = Ui.A(c, 0f);
        void Quad(Rect q, Color tl, Color tr, Color br, Color bl)
        {   // vertex colours: no gradient texture needed
            var w = m.Allocate(4, 6); float d = Vertex.nearZ;
            w.SetNextVertex(new Vertex { position = new Vector3(q.xMin, q.yMin, d), tint = tl }); w.SetNextVertex(new Vertex { position = new Vector3(q.xMax, q.yMin, d), tint = tr });
            w.SetNextVertex(new Vertex { position = new Vector3(q.xMax, q.yMax, d), tint = br }); w.SetNextVertex(new Vertex { position = new Vector3(q.xMin, q.yMax, d), tint = bl }); w.SetAllIndices(quad);
        }
        switch (from)
        {
            case From.Left: Quad(r, c, z, z, c); break;
            case From.Right: Quad(r, z, c, c, z); break;
            case From.Top: Quad(r, c, c, z, z); break;
            case From.Bottom: Quad(r, z, z, c, c); break;
            default:
                float ex = r.width * 0.22f, ey = r.height * 0.28f;
                Quad(new Rect(r.xMin, r.yMin, ex, r.height), c, z, z, c); Quad(new Rect(r.xMax - ex, r.yMin, ex, r.height), z, c, c, z);
                Quad(new Rect(r.xMin, r.yMin, r.width, ey), c, c, z, z); Quad(new Rect(r.xMin, r.yMax - ey, r.width, ey), z, z, c, c); break;
        }
    }
}
