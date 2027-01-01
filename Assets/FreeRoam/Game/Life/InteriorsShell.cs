using System;
using System.Collections.Generic;
using UnityEngine;

// The inside of one storey (or one flat) while it is being put up: shapes, walls, lamps, things to use and places for people, collected here and turned into one mesh for each material by Interiors.
// Everything is measured in metres from the door as one comes in: x to the right, y up from the floor, z into the building; z = 0 is the front edge of the building. Furniture is built in a frame of its own (Put) whose front looks along -z.
// How bright each corner of each surface is comes from the lamps of its room, worked out here once and stored in the mesh (see Shade), so a lit room costs no more to draw than a dark one. Nothing in this file needs the engine to run.
public partial class Shell
{
    public const int MATTE = 0, GLOSS = 1, LAMP = 2, TEXT = 3, PANE = 4, SCREEN = 5, PRINT = 6, SHADE = 7, LAYERS = 8;   // (INSIDE: PRINT, SHADE)
    public const float LIFT = 0.05f;   // the floor lies this much above the ground that is drawn under the building
    public struct Gap { public float a, b, lo, hi; public bool glass; }   // an opening in a wall from a to b, lo to hi above the floor
    public struct Solid { public Vector3 lo, hi; public bool wall, door; }   // door: stops the player, but no bullet, no officer and no line of sight
    public class Lamp { public Rect room; public float y0, y1, power; public Vector3 at; }
    public class Use { public Vector3 at; public float r; public Func<string> text; public Action<Player> use; public Func<bool> when; }
    public enum Who { Shop, Suit, Guest, Elder, Student, Worker, Cleaner, Officer, Sport }
    public class Post { public Vector3 at; public float yaw; public bool sit, keeper; public Who who; public int storey; public Human.Thing holds; }
    public class Stair { public Vector3 foot, dir; public float run, rise, half; public bool up; public int key; }   // a moving staircase: its lower end, level direction of the climb, length and height, half its width

    public readonly Place p; public readonly int floor, unit; public readonly System.Random rnd;
    public readonly GameKit.MB[] mb = new GameKit.MB[LAYERS]; public readonly List<Solid> solids = new List<Solid>(); public readonly List<Lamp> lamps = new List<Lamp>(); public readonly List<Use> uses = new List<Use>(); public readonly List<Post> posts = new List<Post>(); public readonly List<Stair> stairs = new List<Stair>();
    public Vector3 origin, right, inw; public float L, R, D, Y;       // the building seen from its door: L (negative) and R to the sides, D deep; Y: height of the floor in the world
    public Vector3 entry, exit; public float entryYaw; public bool hasDoor;   // where one stands after coming in; the door one leaves by
    public Vector3? landing;                 // in front of the lift or the stairs: where others come up to this storey
    public bool walkOut, dark; public float ceiling = 3f, low = -0.4f;  // walkOut: open to the street, one simply walks away; dark: no windows, so the city outside need not be drawn; low: how far down this storey reaches
    public (Vector3 at, int rot, bool back)? lift;                    // the lift cabin on this storey: middle of its floor, quarter turn, whether its rear doors are the ones that open here

    public Shell(Place place, int storey, int flat)
    {
        p = place; floor = storey; unit = flat; rnd = new System.Random(place.id * 7919 + storey * 613 + flat * 31 + 5); for (int i = 0; i < LAYERS; i++) mb[i] = new GameKit.MB();
        Vector3 o = p.outward; o.y = 0f; o = Mathf.Abs(o.x) > Mathf.Abs(o.z) ? new Vector3(Mathf.Sign(o.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(o.z)); inw = -o; right = new Vector3(inw.z, 0f, -inw.x); Y = p.LevelOf(storey + 1) + LIFT;
        Rect r = p.lot; Vector3 front = Interiors.DoorOf(p); if (Mathf.Abs(inw.x) > 0.5f) { front.x = inw.x > 0f ? r.xMin : r.xMax; } else front.z = inw.z > 0f ? r.yMin : r.yMax; front.y = Y; origin = front;
        float a = Mathf.Abs(inw.x) > 0.5f ? r.width : r.height, w = Mathf.Abs(inw.x) > 0.5f ? r.height : r.width; D = a; Vector3 mid = new Vector3(r.center.x, Y, r.center.y); float m = Vector3.Dot(mid - front, right); L = m - w * 0.5f; R = m + w * 0.5f;
        f = new Frame { o = origin, x = right, z = inw }; entry = W(0f, 0f, 1.5f); exit = W(0f, 0f, 0.3f); entryYaw = Yaw(inw);
    }
    public static float Yaw(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    public float Rnd(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
    public T Any<T>(T[] a) => a[rnd.Next(a.Length)];

    // ---------- where things stand ----------
    public struct Frame { public Vector3 o, x, z; }
    public Frame f;
    public Vector3 W(float x, float y, float z) => f.o + f.x * x + f.z * z + Vector3.up * y;
    // moves the frame to x, z (and up by y) and turns it 'rot' quarters clockwise; returns the old one, to be put back
    public Frame Put(float x, float z, int rot = 0, float y = 0f)
    {
        var was = f; f.o = W(x, y, z); switch (rot & 3) { case 1: f.x = -was.z; f.z = was.x; break; case 2: f.x = -was.x; f.z = -was.z; break; case 3: f.x = was.z; f.z = -was.x; break; } return was;
    }
    public float YawOf(int rot) { var k = Put(0f, 0f, rot); float y = Yaw(f.z); f = k; return y; }
    Rect World(float x0, float z0, float x1, float z1) { Vector3 a = W(x0, 0f, z0), b = W(x1, 0f, z1); return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)); }

    // ---------- colours ----------
    // Each colour is a column of a small picture; the height in the picture says how brightly it is lit.
    public static readonly List<Color32> Inks = new List<Color32>(); static readonly Dictionary<int, int> inkOf = new Dictionary<int, int>(); public const int INKS = 2048, RAMP = 16; public static float Hour = 12f; public static bool NewInk;
    public static void ResetInks() { Inks.Clear(); inkOf.Clear(); NewInk = false; Hour = 12f; }
    static float Ink(Color c)
    {
        Color32 q = c; q.r = (byte)Mathf.Min(255, (q.r + 1) / 3 * 3); q.g = (byte)Mathf.Min(255, (q.g + 1) / 3 * 3); q.b = (byte)Mathf.Min(255, (q.b + 1) / 3 * 3); q.a = (byte)Skin(c); int key = q.a << 24 | q.r << 16 | q.g << 8 | q.b; /* INSIDE: what it is made of */ if (!inkOf.TryGetValue(key, out int i))
        {
            if (Inks.Count >= INKS) { int best = 0, bd = int.MaxValue; for (int k = 0; k < Inks.Count; k++) { int dr = Inks[k].r - q.r, dg = Inks[k].g - q.g, db = Inks[k].b - q.b, d = dr * dr + dg * dg + db * db + (Inks[k].a != q.a ? 100000 : 0); if (d < bd) { bd = d; best = k; } } i = best; }
            else { i = Inks.Count; Inks.Add(q); NewInk = true; } inkOf[key] = i;
        }
        return (i * 4 + 2) / (INKS * 4f);
    }
    static float Ramp(float v) => (Mathf.Clamp01(v) * (RAMP - 1) + 0.5f) / RAMP;

    // ---------- light ----------
    readonly List<Lamp> near = new List<Lamp>();
    void Near(Vector3 at) { near.Clear(); float y = at.y; foreach (var l in lamps) if (y > l.y0 - 0.3f && y < l.y1 + 0.3f && at.x > l.room.xMin - 0.3f && at.x < l.room.xMax + 0.3f && at.z > l.room.yMin - 0.3f && at.z < l.room.yMax + 0.3f) near.Add(l); }
    float Shade(Vector3 w, Vector3 n)
    {
        float v = 0.27f + 0.05f * n.y; for (int i = 0; i < near.Count; i++) { var l = near[i]; Vector3 d = l.at - w; float m2 = d.sqrMagnitude, m = Mathf.Sqrt(m2) + 1e-3f, face = Mathf.Max(0f, Vector3.Dot(d, n) / m); v += 0.36f * l.power * (0.30f + 0.70f * face) / (1f + 0.22f * m2); }
        float h = near.Count > 0 ? w.y - near[0].y0 : w.y - Y; if (n.y < 0.5f && h < 0.5f) v *= Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(h * 2f)); return Mathf.Min(v, 1f);   // darker where a wall or a cupboard meets the floor
    }

    // ---------- shapes ----------
    // four corners, clockwise as seen from the side one looks at
    public void Quad(Color c, Vector3 a, Vector3 b, Vector3 d, Vector3 e, int layer = MATTE)
    {
        a = W(a.x, a.y, a.z); b = W(b.x, b.y, b.z); d = W(d.x, d.y, d.z); e = W(e.x, e.y, e.z); Near((a + d) * 0.5f); Flat4(layer, Ink(c), a, b, d, e);
    }
    void Flat4(int layer, float u, Vector3 a, Vector3 b, Vector3 d, Vector3 e)
    {
        Vector3 n = Vector3.Cross(b - a, d - a); if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(d - a, e - a); n.Normalize(); bool full = layer == LAMP || layer == SCREEN || layer == PANE; float V(Vector3 p) => full ? 1f : Ramp(Shade(p, n));
        mb[layer].Quad(a, b, d, e, n, new Vector2(u, V(a)), new Vector2(u, V(b)), new Vector2(u, V(d)), new Vector2(u, V(e)));
    }
    // a large flat surface in cells, so that the light can change across it: from o along du and dv (o, o+dv, o+dv+du, o+du clockwise)
    void Sheet(int layer, Color c, Vector3 o, Vector3 du, Vector3 dv, float cell = 1.6f)
    {
        Vector3 O = W(o.x, o.y, o.z), U = f.x * du.x + f.z * du.z + Vector3.up * du.y, V = f.x * dv.x + f.z * dv.z + Vector3.up * dv.y; int nu = Mathf.Max(1, Mathf.CeilToInt(U.magnitude / cell)), nv = Mathf.Max(1, Mathf.CeilToInt(V.magnitude / cell)); Vector3 n = Vector3.Cross(V, U).normalized; var q = mb[layer]; int at = q.v.Count; float u = Ink(c); Near(O + (U + V) * 0.5f + n * 0.05f);
        for (int i = 0; i <= nu; i++) for (int j = 0; j <= nv; j++) { Vector3 w = O + U * (i / (float)nu) + V * (j / (float)nv); q.v.Add(w); q.n.Add(n); q.uv.Add(new Vector2(u, layer == LAMP || layer == SCREEN ? 1f : Ramp(Shade(w, n)))); }
        for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++) { int a = at + i * (nv + 1) + j, b = a + 1, d = b + nv + 1, e = a + nv + 1; q.t.Add(a); q.t.Add(b); q.t.Add(d); q.t.Add(a); q.t.Add(d); q.t.Add(e); }
    }
    // a box; under: its lower face, too
    public void Box(Color c, float x0, float y0, float z0, float x1, float y1, float z1, int layer = MATTE, bool under = false)
    {
        if (Soft(c, x0, y0, z0, x1, y1, z1, layer, under)) return;   // INSIDE: rounded edges (InteriorsSkins.cs)
        Vector3 P(float x, float y, float z) => W(x, y, z); float u = Ink(c); Near(P((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f));
        Flat4(layer, u, P(x0, y0, z0), P(x0, y1, z0), P(x1, y1, z0), P(x1, y0, z0)); Flat4(layer, u, P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1), P(x0, y0, z1)); Flat4(layer, u, P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1)); Flat4(layer, u, P(x0, y0, z1), P(x0, y1, z1), P(x0, y1, z0), P(x0, y0, z0));
        Flat4(layer, u, P(x0, y1, z0), P(x0, y1, z1), P(x1, y1, z1), P(x1, y1, z0)); if (under) Flat4(layer, u, P(x0, y0, z1), P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1));
    }
    // a small thing on a shelf: front, sides and top
    void Item(float u, float x0, float y0, float z0, float x1, float y1, float z1) { Flat4(MATTE, u, W(x0, y0, z0), W(x0, y1, z0), W(x1, y1, z0), W(x1, y0, z0)); Flat4(MATTE, u, W(x1, y0, z0), W(x1, y1, z0), W(x1, y1, z1), W(x1, y0, z1)); Flat4(MATTE, u, W(x0, y0, z1), W(x0, y1, z1), W(x0, y1, z0), W(x0, y0, z0)); Flat4(MATTE, u, W(x0, y1, z0), W(x0, y1, z1), W(x1, y1, z1), W(x1, y1, z0)); }
    // one can walk against it (and hide behind it)
    public void Hard(float x0, float y0, float z0, float x1, float y1, float z1, bool wall = false, bool door = false) { Vector3 a = W(x0, y0, z0), b = W(x1, y1, z1); solids.Add(new Solid { lo = Vector3.Min(a, b), hi = Vector3.Max(a, b), wall = wall, door = door }); }
    public void Block(Color c, float x0, float y0, float z0, float x1, float y1, float z1, int layer = MATTE, bool under = false) { Box(c, x0, y0, z0, x1, y1, z1, layer, under); Hard(x0, y0, z0, x1, y1, z1); }
    // a round bar between two points
    public void Rod(Color c, float x0, float y0, float z0, float x1, float y1, float z1, float r, float r1 = -1f, int seg = 8, int layer = MATTE, bool caps = true)
    {
        var q = mb[layer]; int n = q.v.Count; Vector3 a = W(x0, y0, z0), b = W(x1, y1, z1); q.Cylinder(a, b, r, r1 < 0f ? r : r1, seg, caps); Lit(q, n, layer, c, (a + b) * 0.5f);
    }
    public void Ball(Color c, float x, float y, float z, float rx, float ry, float rz, int seg = 10, int layer = MATTE)
    { var q = mb[layer]; int n = q.v.Count; Vector3 a = W(x, y, z); bool turned = Mathf.Abs(f.x.x) < 0.5f; q.Sphere(a, turned ? new Vector3(rz, ry, rx) : new Vector3(rx, ry, rz), seg); Lit(q, n, layer, c, a); }
    void Lit(GameKit.MB q, int from, int layer, Color c, Vector3 mid) { Near(mid); float u = Ink(c); bool full = layer == LAMP || layer == SCREEN; for (int i = from; i < q.v.Count; i++) q.uv[i] = new Vector2(u, full ? 1f : Ramp(Shade(q.v[i], q.n[i]))); }
    static readonly Vector3[] faces = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
    // letters on a board; dir: the way it looks (0 towards -z, 1 +x, 2 +z, 3 -x). x, y, z: the middle of the board
    public void Text(string s, int row, float x, float y, float z, int dir, float cap, float max, float board = 0f)
    { { float tw = Mathf.Min(max, Mathf.Max(board, s.Length * cap * 0.75f)); Hung(x, y - cap, z, dir, tw, cap * 2f); } Vector3 d = faces[dir & 3], n = f.x * d.x + f.z * d.z; CityArt.Write(mb[TEXT], s, row, W(x, y, z), Vector3.Cross(Vector3.up, -n), n, cap, max, board); }
    // clear glass, seen from both sides
    public void Glass(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Quad(Color.white, a, b, c, d, PANE); Quad(Color.white, d, c, b, a, PANE); }
    public void GlassX(float z, float x0, float x1, float y0, float y1) => Glass(new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z));
    public void GlassZ(float x, float z0, float z1, float y0, float y1) => Glass(new Vector3(x, y0, z0), new Vector3(x, y1, z0), new Vector3(x, y1, z1), new Vector3(x, y0, z1));

    // ---------- rooms ----------
    public enum Lay { Plain, Tiles, Planks, Carpet, Concrete }
    // Lamps, floor and ceiling of a room. pitch: metres between lamps; ceil: its colour (null: no ceiling, one looks further up)
    public void Room(float x0, float z0, float x1, float z1, float h, Lay lay, Color c1, Color? ceil, float pitch = 3.4f, float y = 0f, float power = 1f, bool panels = true)
    {
        Light(x0, z0, x1, z1, y, h, pitch, power, panels && ceil.HasValue); Floor(x0, z0, x1, z1, lay, c1, y); if (ceil.HasValue) Ceiling(x0, z0, x1, z1, y + h, ceil.Value);
    }
    public void Light(float x0, float z0, float x1, float z1, float y, float h, float pitch = 3.4f, float power = 1f, bool panels = true)
    {
        int nx = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(x1 - x0) / pitch)), nz = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(z1 - z0) / pitch)); var room = World(x0, z0, x1, z1); float k = power * (1f + 1.3f / (nx * nz)); bool alongX = Mathf.Abs(x1 - x0) >= Mathf.Abs(z1 - z0);
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
        {
            float x = Mathf.Lerp(x0, x1, (i + 0.5f) / nx), z = Mathf.Lerp(z0, z1, (j + 0.5f) / nz), t = y + h; lamps.Add(new Lamp { room = room, y0 = Y0 + y, y1 = Y0 + t, power = k, at = W(x, t - 0.06f, z) }); if (!panels) continue;
            float hx = alongX ? 0.6f : 0.15f, hz = alongX ? 0.15f : 0.6f; Box(new Color(0.80f, 0.80f, 0.79f), x - hx - 0.03f, t - 0.035f, z - hz - 0.03f, x + hx + 0.03f, t, z + hz + 0.03f, MATTE); Quad(Color.white, new Vector3(x - hx, t - 0.037f, z + hz), new Vector3(x - hx, t - 0.037f, z - hz), new Vector3(x + hx, t - 0.037f, z - hz), new Vector3(x + hx, t - 0.037f, z + hz), LAMP);
        }
    }
    float Y0 => f.o.y;
    public void Floor(float x0, float z0, float x1, float z1, Lay lay, Color c, float y = 0f)
    {
        if (lay <= Lay.Concrete) { Paved(x0, z0, x1, z1, lay, c, y); return; }   // INSIDE: joints and boards are drawn by the shader (InteriorsSkins.cs)
        if (lay == Lay.Plain || lay == Lay.Concrete) { Sheet(MATTE, c, new Vector3(x0, y, z0), new Vector3(x1 - x0, 0f, 0f), new Vector3(0f, 0f, z1 - z0), 1.2f); return; }
        float w = x1 - x0, d = z1 - z0, sx = lay == Lay.Planks ? 0.16f : lay == Lay.Carpet ? 1f : 0.6f, sz = lay == Lay.Planks ? 1.5f : sx; if (lay != Lay.Planks) while (w * d / (sx * sz) > 1500f) { sx *= 2f; sz *= 2f; } else while (w * d / (sx * sz) > 1500f) sx *= 1.5f;
        int nx = Mathf.Max(1, Mathf.RoundToInt(w / sx)), nz = Mathf.Max(1, Mathf.RoundToInt(d / sz)); sx = w / nx; sz = d / nz; float a = lay == Lay.Planks ? 0.10f : lay == Lay.Carpet ? 0.05f : 0.035f; float[] tint = { Ink(c * (1f - a)), Ink(c), Ink(c * (1f + a)), Ink(c * (1f - a * 0.5f)) }; Near(W((x0 + x1) * 0.5f, y + 0.1f, (z0 + z1) * 0.5f));
        for (int i = 0; i < nx; i++)
        {
            float shift = lay == Lay.Planks ? (i * 0.37f % 1f) * sz : 0f; for (int j = 0; j < (lay == Lay.Planks ? nz + 1 : nz); j++)
            {
                float u0 = x0 + i * sx, v0 = Mathf.Clamp(z0 + j * sz - shift, z0, z1), v1 = Mathf.Clamp(z0 + (j + 1) * sz - shift, z0, z1); if (v1 - v0 < 0.01f) continue; Vector3 A = W(u0, y, v0), B = W(u0, y, v1), C = W(u0 + sx, y, v1), E = W(u0 + sx, y, v0);
                float k = tint[(i * 7 + j * 13 + i * j * 3 + rnd.Next(2)) & 3]; mb[MATTE].Quad(A, B, C, E, Vector3.up, new Vector2(k, Ramp(Shade(A, Vector3.up))), new Vector2(k, Ramp(Shade(B, Vector3.up))), new Vector2(k, Ramp(Shade(C, Vector3.up))), new Vector2(k, Ramp(Shade(E, Vector3.up))));
            }
        }
    }
    public void Ceiling(float x0, float z0, float x1, float z1, float y, Color c) { int was = As(CeilingSkin); Sheet(MATTE, c, new Vector3(x0, y, z1), new Vector3(x1 - x0, 0f, 0f), new Vector3(0f, 0f, z0 - z1), 1.7f); As(was); }
    public static Gap Way(float mid, float width = 0.95f, float h = 2.1f) => new Gap { a = mid - width * 0.5f, b = mid + width * 0.5f, lo = 0f, hi = h };
    public static Gap Window(float mid, float width, float lo, float hi) => new Gap { a = mid - width * 0.5f, b = mid + width * 0.5f, lo = lo, hi = hi, glass = true };
    public static Gap[] Row(float a, float b, float lo, float hi, float width, float pitch)
    { int n = Mathf.Max(0, Mathf.FloorToInt((b - a) / pitch)); var g = new Gap[n]; for (int i = 0; i < n; i++) g[i] = Window(a + (b - a) * (i + 0.5f) / n, width, lo, hi); return g; }
    public static Gap[] Join(params Gap[][] l) { var o = new List<Gap>(); foreach (var g in l) if (g != null) o.AddRange(g); return o.ToArray(); }
    static Gap[] One(Gap g) => new[] { g }; static readonly Gap[] none = new Gap[0];

    // A wall along x standing on z..z+t (ca: the side that looks to -z, cb: the side that looks to +z), or along z standing on x..x+t (ca looks to -x, cb to +x), with openings. Everything is solid but the openings without glass.
    public void WallX(float z, float x0, float x1, float h, float t, Color ca, Color cb, params Gap[] gaps) => Wall(true, z, x0, x1, 0f, h, t, ca, cb, gaps);
    public void WallZ(float x, float z0, float z1, float h, float t, Color ca, Color cb, params Gap[] gaps) => Wall(false, x, z0, z1, 0f, h, t, ca, cb, gaps);
    public void Wall(bool alongX, float at, float a0, float a1, float y0, float y1, float t, Color ca, Color cb, params Gap[] gaps)
    {
        gaps ??= none; Noted(alongX, at, a0, a1, y0, y1, t, ca, cb, gaps); if (gaps.Length > 1) Array.Sort(gaps, (p1, p2) => p1.a.CompareTo(p2.a)); float cur = a0; void Piece(float a, float b, float lo, float hi)
        {
            if (b - a < 0.004f || hi - lo < 0.004f) return; Vector3 up = new Vector3(0f, hi - lo, 0f); Color kick = Color.Lerp(ca, new Color(0.2f, 0.2f, 0.2f), 0.35f), kick2 = Color.Lerp(cb, new Color(0.2f, 0.2f, 0.2f), 0.35f); bool foot = lo <= y0 + 0.001f && hi - lo > 0.4f;
            if (alongX)
            {
                Sheet(MATTE, ca, new Vector3(a, lo, at), new Vector3(b - a, 0f, 0f), up); Sheet(MATTE, cb, new Vector3(b, lo, at + t), new Vector3(a - b, 0f, 0f), up); Hard(a, lo, at, b, hi, at + t, true);
                if (foot) { Box(kick, a, lo, at - 0.012f, b, lo + 0.09f, at); Box(kick2, a, lo, at + t, b, lo + 0.09f, at + t + 0.012f); } if (a <= a0) Quad(ca, new Vector3(a, lo, at + t), new Vector3(a, hi, at + t), new Vector3(a, hi, at), new Vector3(a, lo, at)); if (b >= a1) Quad(ca, new Vector3(b, lo, at), new Vector3(b, hi, at), new Vector3(b, hi, at + t), new Vector3(b, lo, at + t));   // its ends
            }
            else
            {
                Sheet(MATTE, ca, new Vector3(at, lo, b), new Vector3(0f, 0f, a - b), up); Sheet(MATTE, cb, new Vector3(at + t, lo, a), new Vector3(0f, 0f, b - a), up); Hard(at, lo, a, at + t, hi, b, true);
                if (foot) { Box(kick, at - 0.012f, lo, a, at, lo + 0.09f, b); Box(kick2, at + t, lo, a, at + t + 0.012f, lo + 0.09f, b); } if (a <= a0) Quad(ca, new Vector3(at, lo, a), new Vector3(at, hi, a), new Vector3(at + t, hi, a), new Vector3(at + t, lo, a)); if (b >= a1) Quad(ca, new Vector3(at + t, lo, b), new Vector3(at + t, hi, b), new Vector3(at, hi, b), new Vector3(at, lo, b));
            }
        }
        foreach (var g0 in gaps)
        {
            var g = g0; g.a = Mathf.Max(g.a, cur); g.b = Mathf.Min(g.b, a1); if (g.b - g.a < 0.05f) continue; g.lo = Mathf.Max(g.lo, y0); g.hi = Mathf.Min(g.hi, y1); Piece(cur, g.a, y0, y1); Piece(g.a, g.b, y0, g.lo); Piece(g.a, g.b, g.hi, y1); cur = g.b; Color rim = Color.Lerp(ca, Color.white, 0.25f);
            Vector3 P(float a, float y, float d) => alongX ? new Vector3(a, y, at + d) : new Vector3(at + d, y, a); void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 to) { if (Vector3.Dot(Vector3.Cross(b - a, c - a), to) < 0f) { var q = b; b = d; d = q; } Quad(rim, a, b, c, d); }
            Vector3 along = alongX ? Vector3.right : Vector3.forward; Face(P(g.a, g.lo, 0f), P(g.a, g.hi, 0f), P(g.a, g.hi, t), P(g.a, g.lo, t), along); Face(P(g.b, g.lo, 0f), P(g.b, g.hi, 0f), P(g.b, g.hi, t), P(g.b, g.lo, t), -along); if (g.hi < y1 - 0.004f) Face(P(g.a, g.hi, 0f), P(g.b, g.hi, 0f), P(g.b, g.hi, t), P(g.a, g.hi, t), Vector3.down); if (g.lo > y0 + 0.004f) Face(P(g.a, g.lo, 0f), P(g.b, g.lo, 0f), P(g.b, g.lo, t), P(g.a, g.lo, t), Vector3.up);
            if (!g.glass) continue; float m = t * 0.5f; Color bar = new Color(0.30f, 0.31f, 0.33f); if (alongX) { GlassX(at + m, g.a, g.b, g.lo, g.hi); Hard(g.a, g.lo, at, g.b, g.hi, at + t); } else { GlassZ(at + m, g.a, g.b, g.lo, g.hi); Hard(at, g.lo, g.a, at + t, g.hi, g.b); }
            void Bar(float a, float b, float lo, float hi) { if (alongX) Box(bar, a, lo, at + m - 0.02f, b, hi, at + m + 0.02f, MATTE, true); else Box(bar, at + m - 0.02f, lo, a, at + m + 0.02f, hi, b, MATTE, true); }   // the window's frame
            Bar(g.a, g.b, g.lo, g.lo + 0.04f); Bar(g.a, g.b, g.hi - 0.04f, g.hi); int n = Mathf.Max(1, Mathf.RoundToInt((g.b - g.a) / 1.3f)); for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(g.a + 0.02f, g.b - 0.02f, i / (float)n); Bar(a - 0.02f, a + 0.02f, g.lo, g.hi); }
        }
        Piece(cur, a1, y0, y1);
    }

    // ---------- the outline of a storey ----------
    public float M = 0.15f;   // the inner walls begin this far inside the building's own
    public const float T = 0.12f; public float l => L + M + T; public float r => R - M - T; public float b => D - M - T; public float a => M + T;   // the clear space inside them
    // the four outer walls with their windows; the front one leaves the door open (see Door). Openings may be null
    public void Outline(float h, Color c, Gap[] front, Gap[] rightSide, Gap[] back, Gap[] leftSide)
    {
        ceiling = h; WallX(M, L + M, R - M, h, T, c, c, front); WallX(D - M - T, L + M, R - M, h, T, c, c, back); WallZ(L + M, M + T, D - M - T, h, T, c, c, leftSide); WallZ(R - M - T, M + T, D - M - T, h, T, c, c, rightSide);
    }
    public void Ground(float y = 0f) => Hard(L - 0.4f, y - 0.5f, -0.4f, R + 0.4f, y, D + 0.4f, true);   // the floor under everything
    // and a solid ceiling over it: it keeps the camera and his head in the room
    public void Lid() { if (walkOut) return; Rect q = p.lot; solids.Add(new Solid { lo = new Vector3(q.xMin, Y + ceiling, q.yMin), hi = new Vector3(q.xMax, Y + ceiling + 0.14f, q.yMax), wall = true }); }
    // The way out at x in the front wall (at depth z, for a door further in): two leaves of glass, clear if the street can be seen through them, otherwise frosted; a solid nobody but the player notices; the spot for leaving
    public void Door(float x, float z, float width, float h, bool clear, Color frame, bool steel = false)
    {
        float w = width * 0.5f; hasDoor = true; entry = W(x, 0f, z + 1.5f); entryYaw = Yaw(f.z); exit = W(x, 0f, z + 0.45f); Hard(x - w, 0f, z - 0.12f, x + w, h, z, false, true);
        Box(frame, x - w - 0.07f, 0f, z - 0.05f, x - w, h + 0.07f, z + 0.03f); Box(frame, x + w, 0f, z - 0.05f, x + w + 0.07f, h + 0.07f, z + 0.03f); Box(frame, x - w, h, z - 0.05f, x + w, h + 0.07f, z + 0.03f, MATTE, true);
        if (steel) { Box(new Color(0.30f, 0.28f, 0.27f), x - w, 0f, z - 0.05f, x + w, h, z - 0.01f, GLOSS); foreach (float y in new[] { 0.35f, 1.05f, 1.8f }) Box(new Color(0.22f, 0.21f, 0.2f), x - w, y, z - 0.01f, x + w, y + 0.07f, z + 0.005f); Box(new Color(0.06f, 0.06f, 0.06f), x - 0.16f, 1.52f, z - 0.01f, x + 0.16f, 1.62f, z + 0.004f); Box(new Color(0.6f, 0.6f, 0.6f), x + w - 0.2f, 0.98f, z - 0.01f, x + w - 0.08f, 1.1f, z + 0.03f, GLOSS); }
        else for (int k = 0; k < 2; k++)
        {
            float a = k == 0 ? x - w : x + 0.01f, b = k == 0 ? x - 0.01f : x + w; if (clear) GlassX(z - 0.02f, a + 0.05f, b - 0.05f, 0.06f, h - 0.05f); else Quad(new Color(0.70f, 0.80f, 0.84f), new Vector3(b, 0f, z - 0.02f), new Vector3(b, h, z - 0.02f), new Vector3(a, h, z - 0.02f), new Vector3(a, 0f, z - 0.02f), GLOSS);
            Box(frame, a, 0f, z - 0.04f, a + 0.05f, h, z, GLOSS); Box(frame, b - 0.05f, 0f, z - 0.04f, b, h, z, GLOSS); Box(frame, a, 0f, z - 0.04f, b, 0.07f, z, GLOSS); Box(frame, a, h - 0.06f, z - 0.04f, b, h, z, GLOSS); float g = k == 0 ? b - 0.09f : a + 0.06f; Box(new Color(0.65f, 0.66f, 0.68f), g, 0.85f, z, g + 0.03f, 1.35f, z + 0.04f, GLOSS);
        }
        Box(new Color(0.25f, 0.26f, 0.28f), x - w, 0f, z + 0.1f, x + w, 0.012f, z + 1.0f); Text("EXIT", CityArt.GREEN, x, h + 0.24f, z + 0.045f, 2, 0.13f, 0.8f);
    }

    // ---------- things to use, people ----------
    public void Spot(float x, float z, float radius, string text, Action<Player> use, Func<bool> when = null, float y = 0f) => Spot(x, z, radius, () => text, use, when, y);
    public void Spot(float x, float z, float radius, Func<string> text, Action<Player> use, Func<bool> when = null, float y = 0f) => uses.Add(new Use { at = W(x, y, z), r = radius, text = text, use = use, when = when });
    // somebody who looks to -z when unturned, as furniture does
    public Post Person(float x, float z, int rot, Who who, bool keeper = false, bool sit = false, float y = 0f, Human.Thing holds = Human.Thing.None) { var q = new Post { at = W(x, y, z), yaw = YawOf(rot + 2), who = who, keeper = keeper, sit = sit, storey = floor, holds = holds }; posts.Add(q); return q; }

    // ---------- the lift's cabin and the steps of a moving staircase: pieces that move, built around their own origin ----------
    Shell() { rnd = new System.Random(1); for (int i = 0; i < LAYERS; i++) mb[i] = new GameKit.MB(); f = new Frame { x = Vector3.right, z = Vector3.forward }; unit = -1; }
    void Panel(Color c, float x0, float z0, float x1, float z1, float lo, float hi, Vector3 to, int layer = MATTE) { Vector3 p0 = new Vector3(x0, lo, z0), p1 = new Vector3(x1, lo, z1), up = Vector3.up * (hi - lo); if (Vector3.Dot(Vector3.Cross(up, p1 - p0), to) < 0f) (p0, p1) = (p1, p0); Quad(c, p0, p0 + up, p1 + up, p1, layer); }
    // half as wide as w, half as deep as d, h high; doors 'door' to each side of the middle at both ends
    public static List<(int layer, GameKit.MB mb)> Cabin(float w, float d, float h, float door)
    {
        var s = new Shell(); s.lamps.Add(new Lamp { room = Rect.MinMaxRect(-w, -d, w, d), y0 = 0f, y1 = h, at = new Vector3(0f, h - 0.05f, 0f), power = 2.4f }); Color wall = new Color(0.72f, 0.73f, 0.74f), wood = new Color(0.52f, 0.38f, 0.27f); s.Sheet(MATTE, new Color(0.24f, 0.25f, 0.27f), new Vector3(-w, 0.004f, -d - 0.03f), new Vector3(2f * w, 0f, 0f), new Vector3(0f, 0f, 2f * d + 0.06f), 0.5f); s.Sheet(MATTE, White, new Vector3(-w, h, d), new Vector3(2f * w, 0f, 0f), new Vector3(0f, 0f, -2f * d), 0.5f); s.Quad(Color.white, new Vector3(-0.4f, h - 0.006f, 0.3f), new Vector3(-0.4f, h - 0.006f, -0.3f), new Vector3(0.4f, h - 0.006f, -0.3f), new Vector3(0.4f, h - 0.006f, 0.3f), LAMP);
        foreach (float e in new[] { -1f, 1f })
        {
            s.Panel(wood, e * w, -d, e * w, d, 0f, 0.95f, new Vector3(-e, 0f, 0f)); s.Panel(wall, e * w, -d, e * w, d, 0.95f, h, new Vector3(-e, 0f, 0f), GLOSS); s.Rod(Steel, e * (w - 0.06f), 0.95f, -d + 0.12f, e * (w - 0.06f), 0.95f, d - 0.12f, 0.018f, -1f, 8, GLOSS); Vector3 n = new Vector3(0f, 0f, -e); s.Panel(wall, -w, e * d, -door, e * d, 0f, h, n, GLOSS); s.Panel(wall, door, e * d, w, e * d, 0f, h, n, GLOSS); s.Panel(wall, -door, e * d, door, e * d, 2.1f, h, n, GLOSS);
            float z0 = e < 0f ? -d - 0.09f : d, z1 = e < 0f ? -d : d + 0.09f; s.Quad(wall * 0.7f, new Vector3(-door, 2.1f, z1), new Vector3(-door, 2.1f, z0), new Vector3(door, 2.1f, z0), new Vector3(door, 2.1f, z1), GLOSS); s.Panel(wall * 0.8f, -door, e * d, -door, e * (d + 0.09f), 0f, 2.1f, Vector3.right, GLOSS); s.Panel(wall * 0.8f, door, e * d, door, e * (d + 0.09f), 0f, 2.1f, Vector3.left, GLOSS);
            // the panel with its buttons, on the right of each door as one looks at it
            float m = e * 0.60f, zp = e * (d - 0.012f); s.Panel(Dark, m - 0.09f, zp, m + 0.09f, zp, 0.85f, 1.52f, n, GLOSS); for (int i = 0; i < 12; i++) { float x = m - 0.045f + i % 2 * 0.09f, y = 0.92f + i / 2 * 0.09f, q = e * (d - 0.018f); s.Panel(i == 7 ? new Color(1f, 0.72f, 0.25f) : new Color(0.85f, 0.86f, 0.84f), x - 0.025f, q, x + 0.025f, q, y - 0.025f, y + 0.025f, n, SCREEN); }
        }
        var o = new List<(int, GameKit.MB)>(); for (int i = 0; i < LAYERS; i++) if (s.mb[i].Count > 0) o.Add((i, s.mb[i])); return o;
    }
    public static GameKit.MB LiftLeaf(float w, float h) { var s = new Shell(); s.lamps.Add(new Lamp { room = Rect.MinMaxRect(-2f, -2f, 2f, 2f), y0 = 0f, y1 = h, at = new Vector3(0f, h, -1f), power = 1.4f }); s.lamps.Add(new Lamp { room = Rect.MinMaxRect(-2f, -2f, 2f, 2f), y0 = 0f, y1 = h, at = new Vector3(0f, h, 1f), power = 1.4f }); s.Box(new Color(0.70f, 0.71f, 0.72f), -w * 0.5f + 0.002f, 0f, -0.02f, w * 0.5f - 0.002f, h, 0.02f, GLOSS); return s.mb[GLOSS]; }
    // steps number i0 to i1 - 1, each dz deep and dy high, 'half' to each side
    public static GameKit.MB Steps(int i0, int i1, float dz, float dy, float half)
    {
        var s = new Shell(); s.lamps.Add(new Lamp { room = Rect.MinMaxRect(-9f, -9f, 9f, 19f), y0 = -1f, y1 = 9f, at = new Vector3(0f, 7f, 3f), power = 6f }); for (int i = i0; i < i1; i++) { float y = (i + 0.5f) * dy, z = i * dz; s.Box(new Color(0.34f, 0.35f, 0.37f), -half + 0.01f, y - 0.30f, z, half - 0.01f, y, z + dz, GLOSS); s.Box(Yellow * 0.8f, -half + 0.01f, y, z, half - 0.01f, y + 0.003f, z + 0.03f, GLOSS); for (int k = 1; k < 8; k++) { float x = -half + k * half * 0.25f; s.Box(new Color(0.22f, 0.23f, 0.25f), x - 0.012f, y, z + 0.04f, x + 0.012f, y + 0.003f, z + dz, GLOSS); } } return s.mb[GLOSS];
    }
}
