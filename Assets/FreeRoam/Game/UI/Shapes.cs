using System;
using UnityEngine;
using UnityEngine.UIElements;

// Everything on screen that is drawn rather than written: icons, stars, gauges, crosshair, weapon wheel, shaded edges. All vector shapes, sharp at any size.
public enum Ico { None, Heart, Shield, Run, Star, StarEmpty, Hospital, Police, Gun, Pin, Car, Cash, Info, Sun, Moon, Rain, Cloud, Wrench, Arrow, Siren, Check, Food, Cup, Shirt, Shoe, Bag, Pill, Ammo, Helmet, Vest, Legs, Paper, Bed, Eye, EyeOff, Phone, Home, Work, Fuel, Bus, Train, Key, Book, School, Flame, Tree, Fish, Camera, Box, Mail }

public static class Draw
{
    public static void Poly(Painter2D p, Vector2 o, float s, ReadOnlySpan<float> xy)
    {
        p.BeginPath(); p.MoveTo(o + new Vector2(xy[0], xy[1]) * s); for (int i = 2; i < xy.Length; i += 2) p.LineTo(o + new Vector2(xy[i], xy[i + 1]) * s); p.ClosePath();
    }
    public static void Rect(Painter2D p, float x, float y, float w, float h) { p.BeginPath(); p.MoveTo(new Vector2(x, y)); p.LineTo(new Vector2(x + w, y)); p.LineTo(new Vector2(x + w, y + h)); p.LineTo(new Vector2(x, y + h)); p.ClosePath(); }
    public static void Dot(Painter2D p, Vector2 c, float r) { p.BeginPath(); p.Arc(c, r, Angle.Degrees(0f), Angle.Degrees(360f)); p.ClosePath(); }
    public static void ArcLine(Painter2D p, Vector2 c, float r, float a0, float a1) { if (Mathf.Abs(a1 - a0) < 0.05f) return; p.BeginPath(); p.Arc(c, r, Angle.Degrees(a0), Angle.Degrees(a1)); p.Stroke(); }
    static void Star(Painter2D p, Vector2 c, float r)
    {
        p.BeginPath();
        for (int i = 0; i < 10; i++) { float a = (-90f + i * 36f) * Mathf.Deg2Rad, q = (i & 1) == 0 ? r : r * 0.45f; var v = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * q; if (i == 0) p.MoveTo(v); else p.LineTo(v); }
        p.ClosePath();
    }

    // an icon inside the square at o with side s
    public static void Icon(Painter2D p, Ico k, Vector2 o, float s, Color c)
    {
        Vector2 V(float x, float y) => o + new Vector2(x, y) * s; Vector2 m = V(0.5f, 0.5f);
        p.fillColor = c; p.strokeColor = c; p.lineWidth = s * 0.10f; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
        void Line(ReadOnlySpan<float> q) { p.BeginPath(); p.MoveTo(V(q[0], q[1])); for (int i = 2; i < q.Length; i += 2) p.LineTo(V(q[i], q[i + 1])); p.Stroke(); }
        switch (k)
        {
            case Ico.Heart: p.BeginPath(); p.MoveTo(V(0.5f, 0.92f)); p.BezierCurveTo(V(0.05f, 0.62f), V(-0.02f, 0.12f), V(0.27f, 0.12f)); p.BezierCurveTo(V(0.40f, 0.12f), V(0.48f, 0.20f), V(0.5f, 0.30f)); p.BezierCurveTo(V(0.52f, 0.20f), V(0.60f, 0.12f), V(0.73f, 0.12f)); p.BezierCurveTo(V(1.02f, 0.12f), V(0.95f, 0.62f), V(0.5f, 0.92f)); p.Fill(); break;
            case Ico.Shield: p.BeginPath(); p.MoveTo(V(0.5f, 0.04f)); p.LineTo(V(0.90f, 0.18f)); p.LineTo(V(0.90f, 0.5f)); p.BezierCurveTo(V(0.90f, 0.75f), V(0.70f, 0.90f), V(0.5f, 0.97f)); p.BezierCurveTo(V(0.30f, 0.90f), V(0.10f, 0.75f), V(0.10f, 0.5f)); p.LineTo(V(0.10f, 0.18f)); p.ClosePath(); p.Fill(); break;
            case Ico.Run: Poly(p, o, s, stackalloc float[] { 0.60f, 0.02f, 0.16f, 0.56f, 0.46f, 0.56f, 0.38f, 0.98f, 0.84f, 0.42f, 0.54f, 0.42f }); p.Fill(); break;
            case Ico.Star: Star(p, V(0.5f, 0.54f), s * 0.5f); p.Fill(); break;
            case Ico.StarEmpty: Star(p, V(0.5f, 0.54f), s * 0.45f); p.lineWidth = s * 0.07f; p.Stroke(); break;
            case Ico.Hospital: Poly(p, o, s, stackalloc float[] { 0.35f, 0.08f, 0.65f, 0.08f, 0.65f, 0.35f, 0.92f, 0.35f, 0.92f, 0.65f, 0.65f, 0.65f, 0.65f, 0.92f, 0.35f, 0.92f, 0.35f, 0.65f, 0.08f, 0.65f, 0.08f, 0.35f, 0.35f, 0.35f }); p.Fill(); break;
            case Ico.Police: Icon(p, Ico.Shield, o, s, c); p.fillColor = Ui.Ink; Star(p, V(0.5f, 0.5f), s * 0.25f); p.Fill(); break;
            case Ico.Gun: Poly(p, o, s, stackalloc float[] { 0.04f, 0.24f, 0.96f, 0.24f, 0.96f, 0.46f, 0.62f, 0.46f, 0.56f, 0.60f, 0.40f, 0.60f, 0.32f, 0.88f, 0.08f, 0.88f, 0.18f, 0.46f, 0.04f, 0.46f }); p.Fill(); break;
            case Ico.Pin: p.BeginPath(); p.Arc(V(0.5f, 0.38f), s * 0.34f, Angle.Degrees(155f), Angle.Degrees(385f)); p.LineTo(V(0.5f, 1f)); p.ClosePath(); p.Fill(); p.fillColor = Ui.Ink; Dot(p, V(0.5f, 0.38f), s * 0.13f); p.Fill(); break;
            case Ico.Car: Poly(p, o, s, stackalloc float[] { 0.04f, 0.72f, 0.04f, 0.50f, 0.20f, 0.44f, 0.32f, 0.24f, 0.68f, 0.24f, 0.82f, 0.46f, 0.96f, 0.52f, 0.96f, 0.72f }); p.Fill(); Dot(p, V(0.26f, 0.74f), s * 0.12f); p.Fill(); Dot(p, V(0.75f, 0.74f), s * 0.12f); p.Fill(); break;
            case Ico.Cash: Rect(p, o.x, o.y + s * 0.22f, s, s * 0.56f); p.Fill(); p.fillColor = Ui.Ink; Dot(p, m, s * 0.15f); p.Fill(); break;
            case Ico.Info: Dot(p, m, s * 0.46f); p.Fill(); p.fillColor = Ui.Ink; Dot(p, V(0.5f, 0.28f), s * 0.07f); p.Fill(); Rect(p, o.x + s * 0.44f, o.y + s * 0.42f, s * 0.12f, s * 0.34f); p.Fill(); break;
            case Ico.Sun: Dot(p, m, s * 0.22f); p.Fill(); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s; p.BeginPath(); p.MoveTo(m + d * 0.34f); p.LineTo(m + d * 0.45f); p.Stroke(); } break;
            case Ico.Moon: p.BeginPath(); p.Arc(m, s * 0.42f, Angle.Degrees(-50f), Angle.Degrees(130f), ArcDirection.CounterClockwise); p.BezierCurveTo(V(0.52f, 0.72f), V(0.52f, 0.40f), m + new Vector2(Mathf.Cos(-50f * Mathf.Deg2Rad), Mathf.Sin(-50f * Mathf.Deg2Rad)) * s * 0.42f); p.ClosePath(); p.Fill(); break;
            case Ico.Cloud: case Ico.Rain:
                float y0 = k == Ico.Rain ? -0.12f : 0f; Dot(p, V(0.30f, 0.58f + y0), s * 0.19f); p.Fill(); Dot(p, V(0.52f, 0.46f + y0), s * 0.25f); p.Fill(); Dot(p, V(0.74f, 0.60f + y0), s * 0.17f); p.Fill(); Rect(p, o.x + s * 0.30f, o.y + s * (0.56f + y0), s * 0.44f, s * 0.21f); p.Fill();
                if (k == Ico.Rain) { p.lineWidth = s * 0.07f; Line(stackalloc float[] { 0.32f, 0.78f, 0.26f, 0.94f }); Line(stackalloc float[] { 0.54f, 0.78f, 0.48f, 0.94f }); Line(stackalloc float[] { 0.76f, 0.78f, 0.70f, 0.94f }); } break;
            case Ico.Wrench: p.lineWidth = s * 0.17f; Line(stackalloc float[] { 0.18f, 0.84f, 0.60f, 0.42f }); p.lineWidth = s * 0.14f; p.lineCap = LineCap.Butt; ArcLine(p, V(0.70f, 0.31f), s * 0.20f, -10f, 280f); break;
            case Ico.Arrow: Poly(p, o, s, stackalloc float[] { 0.5f, 0.03f, 0.88f, 0.94f, 0.5f, 0.74f, 0.12f, 0.94f }); p.Fill(); break;
            case Ico.Siren: Rect(p, o.x + s * 0.12f, o.y + s * 0.78f, s * 0.76f, s * 0.14f); p.Fill(); p.BeginPath(); p.Arc(V(0.5f, 0.62f), s * 0.27f, Angle.Degrees(180f), Angle.Degrees(360f)); p.LineTo(V(0.77f, 0.72f)); p.LineTo(V(0.23f, 0.72f)); p.ClosePath(); p.Fill(); p.lineWidth = s * 0.08f; Line(stackalloc float[] { 0.5f, 0.06f, 0.5f, 0.20f }); Line(stackalloc float[] { 0.12f, 0.20f, 0.23f, 0.31f }); Line(stackalloc float[] { 0.88f, 0.20f, 0.77f, 0.31f }); break;
            case Ico.Food:   // a bowl with chopsticks
                p.BeginPath(); p.MoveTo(V(0.06f, 0.46f)); p.LineTo(V(0.94f, 0.46f)); p.BezierCurveTo(V(0.94f, 0.72f), V(0.78f, 0.88f), V(0.64f, 0.90f)); p.LineTo(V(0.36f, 0.90f)); p.BezierCurveTo(V(0.22f, 0.88f), V(0.06f, 0.72f), V(0.06f, 0.46f)); p.ClosePath(); p.Fill(); p.lineWidth = s * 0.07f; Line(stackalloc float[] { 0.34f, 0.38f, 0.62f, 0.05f }); Line(stackalloc float[] { 0.52f, 0.38f, 0.78f, 0.10f }); break;
            case Ico.Cup: Poly(p, o, s, stackalloc float[] { 0.16f, 0.28f, 0.70f, 0.28f, 0.64f, 0.92f, 0.22f, 0.92f }); p.Fill(); p.lineWidth = s * 0.08f; p.BeginPath(); p.Arc(V(0.70f, 0.52f), s * 0.17f, Angle.Degrees(-80f), Angle.Degrees(95f)); p.Stroke(); Line(stackalloc float[] { 0.34f, 0.06f, 0.34f, 0.16f }); Line(stackalloc float[] { 0.52f, 0.06f, 0.52f, 0.16f }); break;
            case Ico.Shirt: Poly(p, o, s, stackalloc float[] { 0.34f, 0.08f, 0.42f, 0.17f, 0.58f, 0.17f, 0.66f, 0.08f, 0.97f, 0.26f, 0.86f, 0.48f, 0.74f, 0.42f, 0.74f, 0.93f, 0.26f, 0.93f, 0.26f, 0.42f, 0.14f, 0.48f, 0.03f, 0.26f }); p.Fill(); break;
            case Ico.Shoe: Poly(p, o, s, stackalloc float[] { 0.06f, 0.20f, 0.38f, 0.20f, 0.46f, 0.44f, 0.86f, 0.56f, 0.96f, 0.70f, 0.96f, 0.76f, 0.06f, 0.76f }); p.Fill(); Rect(p, o.x + s * 0.06f, o.y + s * 0.80f, s * 0.90f, s * 0.08f); p.Fill(); break;
            case Ico.Bag: Rect(p, o.x + s * 0.12f, o.y + s * 0.34f, s * 0.76f, s * 0.56f); p.Fill(); p.lineWidth = s * 0.09f; p.BeginPath(); p.Arc(V(0.5f, 0.34f), s * 0.20f, Angle.Degrees(180f), Angle.Degrees(360f)); p.Stroke(); p.fillColor = Ui.Ink; Rect(p, o.x + s * 0.36f, o.y + s * 0.52f, s * 0.28f, s * 0.07f); p.Fill(); break;
            case Ico.Pill: Rect(p, o.x + s * 0.18f, o.y + s * 0.10f, s * 0.64f, s * 0.14f); p.Fill(); Rect(p, o.x + s * 0.12f, o.y + s * 0.29f, s * 0.76f, s * 0.63f); p.Fill(); p.fillColor = Ui.Ink; Rect(p, o.x + s * 0.44f, o.y + s * 0.42f, s * 0.12f, s * 0.38f); p.Fill(); Rect(p, o.x + s * 0.31f, o.y + s * 0.55f, s * 0.38f, s * 0.12f); p.Fill(); break;
            case Ico.Ammo:
                for (int i = 0; i < 3; i++) { float x = 0.10f + i * 0.29f; p.BeginPath(); p.MoveTo(V(x, 0.72f)); p.LineTo(V(x, 0.36f)); p.BezierCurveTo(V(x + 0.01f, 0.20f), V(x + 0.07f, 0.10f), V(x + 0.11f, 0.06f)); p.BezierCurveTo(V(x + 0.15f, 0.10f), V(x + 0.21f, 0.20f), V(x + 0.22f, 0.36f)); p.LineTo(V(x + 0.22f, 0.72f)); p.ClosePath(); p.Fill(); Rect(p, o.x + s * (x - 0.01f), o.y + s * 0.78f, s * 0.24f, s * 0.14f); p.Fill(); } break;
            case Ico.Helmet: p.BeginPath(); p.Arc(V(0.5f, 0.56f), s * 0.42f, Angle.Degrees(180f), Angle.Degrees(360f)); p.LineTo(V(0.92f, 0.76f)); p.LineTo(V(0.72f, 0.80f)); p.LineTo(V(0.66f, 0.60f)); p.LineTo(V(0.08f, 0.60f)); p.ClosePath(); p.Fill(); break;
            case Ico.Vest: Poly(p, o, s, stackalloc float[] { 0.20f, 0.06f, 0.36f, 0.06f, 0.40f, 0.26f, 0.60f, 0.26f, 0.64f, 0.06f, 0.80f, 0.06f, 0.80f, 0.36f, 0.90f, 0.44f, 0.90f, 0.94f, 0.10f, 0.94f, 0.10f, 0.44f, 0.20f, 0.36f }); p.Fill(); p.fillColor = Ui.Ink; for (int i = 0; i < 3; i++) { Rect(p, o.x + s * (0.20f + i * 0.21f), o.y + s * 0.60f, s * 0.17f, s * 0.22f); p.Fill(); } break;
            case Ico.Legs: Poly(p, o, s, stackalloc float[] { 0.18f, 0.06f, 0.82f, 0.06f, 0.90f, 0.95f, 0.60f, 0.95f, 0.50f, 0.36f, 0.40f, 0.95f, 0.10f, 0.95f }); p.Fill(); break;
            case Ico.Paper: Poly(p, o, s, stackalloc float[] { 0.16f, 0.05f, 0.62f, 0.05f, 0.84f, 0.27f, 0.84f, 0.95f, 0.16f, 0.95f }); p.Fill(); p.fillColor = Ui.Ink; for (int i = 0; i < 3; i++) { Rect(p, o.x + s * 0.29f, o.y + s * (0.42f + i * 0.16f), s * (i == 2 ? 0.26f : 0.42f), s * 0.06f); p.Fill(); } break;
            case Ico.Bed: Rect(p, o.x + s * 0.04f, o.y + s * 0.18f, s * 0.09f, s * 0.66f); p.Fill(); Rect(p, o.x + s * 0.04f, o.y + s * 0.56f, s * 0.92f, s * 0.16f); p.Fill(); Rect(p, o.x + s * 0.87f, o.y + s * 0.56f, s * 0.09f, s * 0.28f); p.Fill(); Dot(p, V(0.26f, 0.42f), s * 0.10f); p.Fill(); Poly(p, o, s, stackalloc float[] { 0.40f, 0.36f, 0.82f, 0.36f, 0.96f, 0.52f, 0.40f, 0.52f }); p.Fill(); break;
            case Ico.Eye: case Ico.EyeOff:
                p.BeginPath(); p.MoveTo(V(0.03f, 0.5f)); p.BezierCurveTo(V(0.25f, 0.16f), V(0.75f, 0.16f), V(0.97f, 0.5f)); p.BezierCurveTo(V(0.75f, 0.84f), V(0.25f, 0.84f), V(0.03f, 0.5f)); p.ClosePath(); p.lineWidth = s * 0.08f; p.Stroke(); Dot(p, m, s * 0.15f); p.Fill(); if (k == Ico.EyeOff) { p.strokeColor = Ui.Ink; p.lineWidth = s * 0.20f; Line(stackalloc float[] { 0.16f, 0.90f, 0.86f, 0.10f }); p.strokeColor = c; p.lineWidth = s * 0.09f; Line(stackalloc float[] { 0.14f, 0.90f, 0.86f, 0.10f }); } break;
            case Ico.Phone: Rect(p, o.x + s * 0.24f, o.y + s * 0.03f, s * 0.52f, s * 0.94f); p.Fill(); p.fillColor = Ui.Ink; Rect(p, o.x + s * 0.31f, o.y + s * 0.13f, s * 0.38f, s * 0.64f); p.Fill(); Dot(p, V(0.5f, 0.87f), s * 0.05f); p.Fill(); break;
            case Ico.Home: Poly(p, o, s, stackalloc float[] { 0.5f, 0.06f, 0.97f, 0.50f, 0.84f, 0.50f, 0.84f, 0.93f, 0.59f, 0.93f, 0.59f, 0.62f, 0.41f, 0.62f, 0.41f, 0.93f, 0.16f, 0.93f, 0.16f, 0.50f, 0.03f, 0.50f }); p.Fill(); break;
            case Ico.Work: Rect(p, o.x + s * 0.06f, o.y + s * 0.30f, s * 0.88f, s * 0.58f); p.Fill(); p.lineWidth = s * 0.09f; Line(stackalloc float[] { 0.36f, 0.28f, 0.36f, 0.14f, 0.64f, 0.14f, 0.64f, 0.28f }); p.fillColor = Ui.Ink; Rect(p, o.x + s * 0.06f, o.y + s * 0.54f, s * 0.88f, s * 0.06f); p.Fill(); break;
            case Ico.Fuel: Rect(p, o.x + s * 0.12f, o.y + s * 0.08f, s * 0.50f, s * 0.84f); p.Fill(); p.fillColor = Ui.Ink; Rect(p, o.x + s * 0.21f, o.y + s * 0.18f, s * 0.32f, s * 0.24f); p.Fill(); p.lineWidth = s * 0.08f; Line(stackalloc float[] { 0.62f, 0.56f, 0.76f, 0.56f, 0.76f, 0.80f, 0.88f, 0.80f, 0.88f, 0.34f, 0.74f, 0.18f }); break;
            case Ico.Bus: case Ico.Train:
                Rect(p, o.x + s * 0.14f, o.y + s * 0.08f, s * 0.72f, s * 0.72f); p.Fill(); if (k == Ico.Bus) { Rect(p, o.x + s * 0.20f, o.y + s * 0.80f, s * 0.15f, s * 0.12f); p.Fill(); Rect(p, o.x + s * 0.65f, o.y + s * 0.80f, s * 0.15f, s * 0.12f); p.Fill(); } else { p.lineWidth = s * 0.08f; Line(stackalloc float[] { 0.32f, 0.82f, 0.18f, 0.96f }); Line(stackalloc float[] { 0.68f, 0.82f, 0.82f, 0.96f }); }
                p.fillColor = Ui.Ink; Rect(p, o.x + s * 0.23f, o.y + s * 0.18f, s * 0.54f, s * 0.28f); p.Fill(); Dot(p, V(0.29f, 0.63f), s * 0.06f); p.Fill(); Dot(p, V(0.71f, 0.63f), s * 0.06f); p.Fill(); break;
            case Ico.Key: Dot(p, V(0.28f, 0.5f), s * 0.24f); p.Fill(); Rect(p, o.x + s * 0.44f, o.y + s * 0.44f, s * 0.52f, s * 0.12f); p.Fill(); Rect(p, o.x + s * 0.72f, o.y + s * 0.52f, s * 0.08f, s * 0.18f); p.Fill(); Rect(p, o.x + s * 0.87f, o.y + s * 0.52f, s * 0.08f, s * 0.22f); p.Fill(); p.fillColor = Ui.Ink; Dot(p, V(0.24f, 0.5f), s * 0.09f); p.Fill(); break;
            case Ico.Book: Poly(p, o, s, stackalloc float[] { 0.04f, 0.18f, 0.46f, 0.26f, 0.46f, 0.88f, 0.04f, 0.80f }); p.Fill(); Poly(p, o, s, stackalloc float[] { 0.96f, 0.18f, 0.54f, 0.26f, 0.54f, 0.88f, 0.96f, 0.80f }); p.Fill(); break;
            case Ico.School: Poly(p, o, s, stackalloc float[] { 0.5f, 0.12f, 1f, 0.36f, 0.5f, 0.60f, 0f, 0.36f }); p.Fill(); Poly(p, o, s, stackalloc float[] { 0.20f, 0.52f, 0.5f, 0.67f, 0.80f, 0.52f, 0.80f, 0.74f, 0.5f, 0.88f, 0.20f, 0.74f }); p.Fill(); break;
            case Ico.Flame: p.BeginPath(); p.MoveTo(V(0.52f, 0.03f)); p.BezierCurveTo(V(0.58f, 0.30f), V(0.86f, 0.42f), V(0.84f, 0.66f)); p.BezierCurveTo(V(0.82f, 0.88f), V(0.66f, 0.97f), V(0.5f, 0.97f)); p.BezierCurveTo(V(0.32f, 0.97f), V(0.16f, 0.86f), V(0.16f, 0.64f)); p.BezierCurveTo(V(0.16f, 0.46f), V(0.30f, 0.42f), V(0.32f, 0.26f)); p.BezierCurveTo(V(0.42f, 0.34f), V(0.44f, 0.42f), V(0.44f, 0.46f)); p.BezierCurveTo(V(0.54f, 0.34f), V(0.54f, 0.16f), V(0.52f, 0.03f)); p.ClosePath(); p.Fill(); break;
            case Ico.Tree: Dot(p, V(0.5f, 0.34f), s * 0.30f); p.Fill(); Dot(p, V(0.28f, 0.48f), s * 0.19f); p.Fill(); Dot(p, V(0.72f, 0.48f), s * 0.19f); p.Fill(); Rect(p, o.x + s * 0.44f, o.y + s * 0.55f, s * 0.12f, s * 0.40f); p.Fill(); break;
            case Ico.Fish: p.BeginPath(); p.MoveTo(V(0.04f, 0.5f)); p.BezierCurveTo(V(0.20f, 0.20f), V(0.50f, 0.18f), V(0.72f, 0.46f)); p.LineTo(V(0.96f, 0.24f)); p.LineTo(V(0.90f, 0.5f)); p.LineTo(V(0.96f, 0.76f)); p.LineTo(V(0.72f, 0.54f)); p.BezierCurveTo(V(0.50f, 0.82f), V(0.20f, 0.80f), V(0.04f, 0.5f)); p.ClosePath(); p.Fill(); p.fillColor = Ui.Ink; Dot(p, V(0.22f, 0.45f), s * 0.05f); p.Fill(); break;
            case Ico.Camera: Rect(p, o.x + s * 0.05f, o.y + s * 0.26f, s * 0.90f, s * 0.58f); p.Fill(); Poly(p, o, s, stackalloc float[] { 0.32f, 0.28f, 0.40f, 0.13f, 0.60f, 0.13f, 0.68f, 0.28f }); p.Fill(); p.fillColor = Ui.Ink; Dot(p, V(0.5f, 0.54f), s * 0.20f); p.Fill(); p.fillColor = c; Dot(p, V(0.5f, 0.54f), s * 0.11f); p.Fill(); break;
            case Ico.Box: Rect(p, o.x + s * 0.10f, o.y + s * 0.30f, s * 0.80f, s * 0.60f); p.Fill(); Rect(p, o.x + s * 0.05f, o.y + s * 0.12f, s * 0.90f, s * 0.15f); p.Fill(); p.fillColor = Ui.Ink; Rect(p, o.x + s * 0.40f, o.y + s * 0.40f, s * 0.20f, s * 0.08f); p.Fill(); break;
            case Ico.Mail: Rect(p, o.x + s * 0.05f, o.y + s * 0.20f, s * 0.90f, s * 0.62f); p.Fill(); p.strokeColor = Ui.Ink; p.lineWidth = s * 0.08f; Line(stackalloc float[] { 0.10f, 0.28f, 0.5f, 0.58f, 0.90f, 0.28f }); break;
            case Ico.Check: p.lineWidth = s * 0.15f; Line(stackalloc float[] { 0.14f, 0.54f, 0.40f, 0.80f, 0.86f, 0.24f }); break;
        }
    }
}

public class IconEl : VisualElement
{
    Ico icon; Color tint = Ui.Text;
    public IconEl(Ico i, Color c, string cls) { icon = i; tint = c; pickingMode = PickingMode.Ignore; Ui.Cls(this, "icon " + cls); generateVisualContent += G; }
    public void Set(Ico i, Color c) { if (i == icon && c == tint) return; icon = i; tint = c; MarkDirtyRepaint(); }
    void G(MeshGenerationContext m) { var r = contentRect; if (r.width < 1f || icon == Ico.None) return; Draw.Icon(m.painter2D, icon, r.position, Mathf.Min(r.width, r.height), tint); }
}

// an element drawn by a function; call MarkDirtyRepaint() when what it shows has changed
public class PaintEl : VisualElement
{
    public PaintEl(string cls, Action<Painter2D, Rect> draw) { pickingMode = PickingMode.Ignore; Ui.Cls(this, cls); generateVisualContent += m => { var r = contentRect; if (r.width >= 1f && r.height >= 1f) draw(m.painter2D, r); }; }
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
