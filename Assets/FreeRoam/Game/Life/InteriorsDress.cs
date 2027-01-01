using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// What turns a hall into a place somebody runs: columns, green islands with seats, pictures and notices on bare walls, cooling units, plants in the corners, a few more people. Put in last, and only where nothing stands, hangs, is used or is walked through.
public partial class Shell
{
    struct Span { public Frame f; public bool alongX; public float at, a0, a1, y0, h, t; public Gap[] gaps; public Color ca, cb; } readonly List<Span> spans = new List<Span>();
    void Noted(bool alongX, float at, float a0, float a1, float y0, float y1, float t, Color ca, Color cb, Gap[] gaps) { if (y1 - y0 > 2f && a1 - a0 > 1.6f && Mathf.Abs(y0) < 0.01f) spans.Add(new Span { f = f, alongX = alongX, at = at, a0 = a0, a1 = a1, y0 = y0, h = y1, t = t, gaps = gaps, ca = ca, cb = cb }); }

    // where something hangs already: a box in the world, a hand deep
    readonly List<(Vector3 lo, Vector3 hi)> hung = new List<(Vector3, Vector3)>();
    void Hung(float x, float y, float z, int rot, float w, float h) { var k = Put(x, z, rot); Vector3 p = W(-w * 0.5f, y, -0.2f), q = W(w * 0.5f, y + h, 0.2f); f = k; hung.Add((Vector3.Min(p, q), Vector3.Max(p, q))); }

    enum Manner { None, Civic, Smart, Shop, Care } Manner Manners()
    {
        if (unit >= 0 || Slab || walkOut) return Manner.None; switch (p.kind)
        {
            case PlaceKind.Hotel: case PlaceKind.Condo: case PlaceKind.Bank: return Manner.Smart; case PlaceKind.Office: return p.floors > 4 ? Manner.Smart : Manner.Civic; case PlaceKind.Police: case PlaceKind.School: case PlaceKind.FireStation: case PlaceKind.Depot: case PlaceKind.Library: return Manner.Civic;
            case PlaceKind.Hospital: return Manner.Care; case PlaceKind.Convenience: case PlaceKind.Petrol: case PlaceKind.Clothes: case PlaceKind.Outfitter: case PlaceKind.Gym: case PlaceKind.Workshop: return Manner.Shop; default: return Manner.None;
        }
    }
    static bool Cross(Vector3 lo, Vector3 hi, Solid s) => s.lo.x < hi.x && s.hi.x > lo.x && s.lo.y < hi.y && s.hi.y > lo.y && s.lo.z < hi.z && s.hi.z > lo.z;
    // nothing solid in this box of the frame (floors and ceilings do not count)
    bool Empty(float x0, float y0, float z0, float x1, float y1, float z1) { Vector3 a = W(x0, y0, z0), b = W(x1, y1, z1), lo = Vector3.Min(a, b), hi = Vector3.Max(a, b); foreach (var s in solids) if (Cross(lo, hi, s)) return false; return true; }
    bool Away(float x, float z, float far) { Vector3 w = W(x, 0f, z); foreach (var u in uses) { float dx = u.at.x - w.x, dz = u.at.z - w.z; if (dx * dx + dz * dz < far * far && Mathf.Abs(u.at.y - w.y) < 2f) return false; } foreach (var q in posts) { float dx = q.at.x - w.x, dz = q.at.z - w.z; if (dx * dx + dz * dz < far * far * 0.6f && Mathf.Abs(q.at.y - w.y) < 2f) return false; } { Vector3 e = entry - w; e.y = 0f; if (e.sqrMagnitude < 4f) return false; } if (landing.HasValue) { Vector3 e = landing.Value - w; e.y = 0f; if (e.sqrMagnitude < 4f) return false; } return true; }

    public IEnumerator Dress()
    {
        var style = Manners(); if (style == Manner.None || spans.Count == 0) yield break; var home = f; float x0 = l, x1 = r, z0 = a, z1 = b, h = 9f; foreach (var s in spans) h = Mathf.Min(h, s.h); Color wall = spans[0].cb; var floors = new List<(Rect r, float y)>(grounds);
        bool Inside(float x, float z) => x > x0 + 0.2f && x < x1 - 0.2f && z > z0 + 0.2f && z < z1 - 0.2f;

        // ---------- bare walls ----------
        var list = new List<Span>(spans); int made = 0, art = rnd.Next(6); foreach (var s in list)
        {
            f = s.f; bool whole = Mathf.Abs(Vector3.Dot(s.f.x, right)) > 0.9f || Mathf.Abs(Vector3.Dot(s.f.x, inw)) > 0.9f; if (!whole) continue;
            for (int side = 0; side < 2; side++)
            {
                f = s.f; float off = side == 0 ? s.at - 0.7f : s.at + s.t + 0.7f, mid = (s.a0 + s.a1) * 0.5f; { Vector3 m = s.alongX ? W(mid, 0f, off) : W(off, 0f, mid); Vector3 v = m - origin; if (!Inside(Vector3.Dot(v, right), Vector3.Dot(v, inw))) continue; }
                int rot = s.alongX ? (side == 0 ? 0 : 2) : side == 0 ? 1 : 3; float face = side == 0 ? s.at : s.at + s.t; Frame own; { if (s.alongX) own = Put(0f, face, rot); else own = Put(face, 0f, rot); }   // from here on x runs along the wall (to the right of one who faces it), z into it
                float dir = Vector3.Dot(f.x, s.alongX ? own.x : own.z); var used = new List<Vector2>(); foreach (var layer in mb) foreach (var v in layer.v) { Vector3 d = v - f.o; float z = Vector3.Dot(d, f.z); if (z > -0.016f || z < -0.55f) continue; float y = d.y; if (y < 0.16f || y > s.h - 0.1f) continue; used.Add(new Vector2(Vector3.Dot(d, f.x), y)); }
                bool Bare(float u0, float u1, float lo, float hi) { foreach (var q in used) if (q.x > u0 && q.x < u1 && q.y > lo && q.y < hi) return false; foreach (var g in s.gaps) { float g0 = Mathf.Min(g.a * dir, g.b * dir), g1 = Mathf.Max(g.a * dir, g.b * dir); if (g0 < u1 && g1 > u0) return false; } { Vector3 p = W(u0, lo, -0.3f), q = W(u1, hi, 0f), l0 = Vector3.Min(p, q), h0 = Vector3.Max(p, q); foreach (var (c, d) in hung) if (c.x < h0.x && d.x > l0.x && c.y < h0.y && d.y > l0.y && c.z < h0.z && d.z > l0.z) return false; } return Empty(u0, lo, -0.5f, u1, hi, -0.03f); }
                bool NoDoor(float u) { foreach (var g in s.gaps) { if (g.glass || g.lo > 0.3f) continue; float m = (g.a + g.b) * 0.5f * dir, w = (g.b - g.a) * 0.5f; if (Mathf.Abs(u - m) < w + 0.9f) return false; } return true; }
                float from = Mathf.Min(s.a0 * dir, s.a1 * dir) + 0.5f, to = Mathf.Max(s.a0 * dir, s.a1 * dir) - 0.5f; int k = rnd.Next(5); for (float u = from + 0.7f; u < to - 0.5f; u += 0.45f)
                {
                    int what = k % 5; bool did = false; if (style == Manner.Shop)
                    {   // posters, bills
                        float w = what % 2 == 0 ? 0.84f : 0.60f, hh = what % 2 == 0 ? 0.84f : 0.80f; if (Bare(u - w * 0.5f - 0.1f, u + w * 0.5f + 0.1f, 1.15f, 1.3f + hh)) { Box(White, u - w * 0.5f - 0.02f, 1.2f, -0.018f, u + w * 0.5f + 0.02f, 1.24f + hh, 0f, MATTE, true); Print(Cell(what == 0 ? 86 : what == 1 ? 35 + rnd.Next(5) : what == 2 ? rnd.Next(16) : what == 3 ? 71 : 16 + rnd.Next(8)), u - w * 0.5f, 1.22f, u + w * 0.5f, 1.22f + hh, -0.0195f); did = true; u += w + 1.6f; }
                    }
                    else if (what == 3 && style != Manner.Smart) { if (Bare(u - 0.95f, u + 0.95f, 0.95f, 2.2f)) { var g = f; Board(u, 1.05f, 0f, 0, 1.6f, 1.05f, style == Manner.Care ? new Color(0.50f, 0.64f, 0.62f) : new Color(0.58f, 0.46f, 0.32f)); f = g; did = true; u += 2.6f; } }
                    else if (what == 1 && NoDoor(u) && Away(u, -0.6f, 1.5f) && Bare(u - 1.0f, u + 1.0f, 0.2f, 1.1f) && Empty(u - 1f, 0.1f, -1.3f, u + 1f, 1.5f, -0.03f)) { var g = f; if (style == Manner.Smart && rnd.Next(2) == 0 && Empty(u - 1.5f, 0.1f, -2.4f, u + 1.5f, 1.5f, -0.03f) && Prop("modern_arm_chair_01", u - 0.85f, 0f, -0.62f, 180f)) { Prop("modern_arm_chair_01", u + 0.85f, 0f, -0.62f, 180f); Prop("modern_coffee_table_01", u, 0f, -1.35f, 90f); Prop("ceramic_vase_01", u, 0.39f, -1.35f); foreach (float e in new[] { -0.85f, 0.85f }) Hard(u + e - 0.4f, 0f, -1.05f, u + e + 0.4f, 0.9f, -0.15f); Hard(u - 0.6f, 0f, -1.65f, u + 0.6f, 0.4f, -1.05f); }
                        else if (style == Manner.Care && rnd.Next(2) == 0 && Prop("wheelchair_01", u - 0.3f, 0f, -0.62f, 180f)) { Hard(u - 0.7f, 0f, -1.1f, u + 0.1f, 1f, -0.1f); Plant(u + 0.8f, -0.32f, 1.35f); }
                        else if (style == Manner.Smart) { SideTable(u, -0.30f, 0, Teak, true); Plant(u + 0.72f, -0.32f, 1.5f); } else { Bench(u, -0.32f, 0, 1.6f, style == Manner.Care ? White : Oak); Plant(u + 1.1f, -0.32f, 1.35f); } f = g; did = true; u += 2.4f; }
                    else { float w = what == 0 ? 1.45f : what == 2 ? 0.66f : 1.05f, hh = what == 2 ? 0.9f : w * 0.66f, y = 1.72f - hh * 0.5f; if (Bare(u - w * 0.5f - 0.15f, u + w * 0.5f + 0.15f, y - 0.1f, y + hh + 0.1f)) {
                            int cell = what == 2 ? (rnd.Next(2) == 0 ? 41 : 45) : new[] { 40, 42, 43, 44, 46, 47 }[(art++ + p.id) % 6]; Hung(u, y, 0f, 0, w, hh); Color frame = style == Manner.Smart ? Gold : Dark; Box(frame, u - w * 0.5f, y, -0.026f, u + w * 0.5f, y + hh, 0f, MATTE, true); Box(White, u - w * 0.5f + 0.02f, y + 0.02f, -0.028f, u + w * 0.5f - 0.02f, y + hh - 0.02f, -0.02f);
                            float m = Mathf.Min(w, hh) * 0.10f, pw = w - 2f * m, ph = hh - 2f * m, want = pw / ph, cy = want > 1f ? 0.5f - 0.5f / want : 0f, cx = want < 1f ? 0.5f - 0.5f * want : 0f; if (cell == 45 || cell == 46) cx = cy = 0f; Print(Cell(cell, cx, cy, 1f - cx, 1f - cy), u - w * 0.5f + m, y + m, u + w * 0.5f - m, y + hh - m, -0.0295f); did = true; u += w + 1.3f;
                        } }
                    if (did) { k++; made++; if (made % 4 == 0) yield return null; } else if (rnd.Next(3) == 0) k++;
                }
                // a cooling unit high on the wall every seven metres, where the ceiling is not too high
                if (s.h < 3.7f && style != Manner.Smart) for (float u = from + 2f; u < to - 1f; u += 7f) if (Bare(u - 0.55f, u + 0.55f, s.h - 0.55f, s.h - 0.12f)) { var g = f; AirCon(u, s.h - 0.48f, 0f, 0); f = g; }
                f = home; yield return null;
            }
        }
        f = home;

        // ---------- the open floor ----------
        float wide = x1 - x0, deep = z1 - z0; if (wide < 13f || deep < 9f || style == Manner.Shop) yield break; Color stone = style == Manner.Smart ? new Color(0.50f, 0.46f, 0.42f) : Color.Lerp(wall, White, 0.3f);
        // columns on a grid of about 7.5 m, symmetrical to the door
        int nx = Mathf.Max(1, Mathf.RoundToInt(wide / 7.5f)), nz = Mathf.Max(1, Mathf.RoundToInt(deep / 7.5f)); for (int i = 1; i < nx; i++) for (int j = 1; j < nz; j++)
        {
            float x = Mathf.Lerp(x0, x1, i / (float)nx), z = Mathf.Lerp(z0, z1, j / (float)nz); if (Mathf.Abs(x) < 1.7f || !Empty(x - 0.8f, 0.05f, z - 0.8f, x + 0.8f, h - 0.1f, z + 0.8f) || !Away(x, z, 1.3f)) continue; float top = h; foreach (var g in floors) { } int was = As(style == Manner.Smart ? MARBLE : PAINT); Box(stone, x - 0.27f, 0f, z - 0.27f, x + 0.27f, top, z + 0.27f); As(was); Box(Dark, x - 0.285f, 0f, z - 0.285f, x + 0.285f, 0.10f, z + 0.285f); Hard(x - 0.27f, 0f, z - 0.27f, x + 0.27f, top, z + 0.27f, true);
        }
        yield return null;
        // islands: a low box of green with a seat all round, and now and then somebody on it
        int isles = 0, most = Mathf.Clamp(Mathf.RoundToInt(wide * deep / 130f), 1, 4); for (float z = z0 + 2.9f; z < z1 - 2.6f && isles < most; z += 1.3f) for (float x = x0 + 2.8f; x < x1 - 2.6f && isles < most; x += 1.3f)
        {
            if (Mathf.Abs(x) < 2.6f || rnd.Next(3) == 0 || !Empty(x - 1.9f, 0.05f, z - 1.9f, x + 1.9f, 2f, z + 1.9f) || !Away(x, z, 2.7f)) continue; isles++; var k = Put(x, z); int was = As(style == Manner.Smart ? MARBLE : PAINT); Color box = style == Manner.Smart ? new Color(0.34f, 0.32f, 0.30f) : White; Box(box, -0.62f, 0f, -0.62f, 0.62f, 0.62f, 0.62f); As(WOOD); foreach (float e in new[] { -1f, 1f }) { Box(Oak, Mathf.Min(e * 0.62f, e * 1.04f), 0.40f, -1.04f, Mathf.Max(e * 0.62f, e * 1.04f), 0.45f, 1.04f, MATTE, true); Box(Oak, -0.62f, 0.40f, Mathf.Min(e * 0.62f, e * 1.04f), 0.62f, 0.45f, Mathf.Max(e * 0.62f, e * 1.04f), MATTE, true); } As(was);
            foreach (float e in new[] { -0.95f, 0.95f }) foreach (float g in new[] { -0.95f, 0.95f }) Box(Steel, e - 0.025f, 0f, g - 0.025f, e + 0.025f, 0.40f, g + 0.025f, GLOSS); Box(new Color(0.14f, 0.10f, 0.08f), -0.56f, 0.58f, -0.56f, 0.56f, 0.625f, 0.56f); string[] green = { "pachira_a", "calathea_a", "anthurium_a", "fern_a", "calathea_c", "anthurium_c", "fern_c" }; for (int q = 0; q < 6; q++) { float t = q * 1.05f; Prop(green[q == 0 ? 0 : 1 + (q + isles) % 6], q == 0 ? 0f : Mathf.Cos(t) * 0.34f, 0.60f, q == 0 ? 0f : Mathf.Sin(t) * 0.34f, rnd.Next(360), 1f); }
            Hard(-1.04f, 0f, -1.04f, 1.04f, 0.45f, 1.04f); Hard(-0.62f, 0f, -0.62f, 0.62f, 1.1f, 0.62f); f = k; if (rnd.Next(2) == 0) Person(x + Rnd(-0.4f, 0.4f), z - 0.84f, 0, rnd.Next(3) == 0 ? Who.Elder : Who.Guest, false, true, 0.45f, rnd.Next(2) == 0 ? Human.Thing.Phone : Human.Thing.None); yield return null;
        }
        // people who have business here
        int more = Mathf.Clamp(Mathf.RoundToInt(wide * deep / 160f), 0, 4); for (int i = 0; i < 24 && more > 0; i++) { float x = Rnd(x0 + 1.5f, x1 - 1.5f), z = Rnd(z0 + 2f, z0 + deep * 0.6f); if (Mathf.Abs(x) < 1.6f || !Empty(x - 0.6f, 0.05f, z - 0.6f, x + 0.6f, 1.9f, z + 0.6f) || !Away(x, z, 1.9f)) continue; more--; Person(x, z, rnd.Next(4), style == Manner.Civic && p.kind == PlaceKind.School ? Who.Student : rnd.Next(3) == 0 ? Who.Suit : Who.Guest, holds: rnd.Next(3) == 0 ? Human.Thing.Phone : rnd.Next(3) == 0 ? Human.Thing.Bag : Human.Thing.None); }
    }
}
