using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Navigation: street and district names, the destination the player picked, and the way there along the roads.
public static class Nav
{
    // roads running north-south (counted from the west) and east-west (from the south): shade trees and birds of Singapore, as its street names often are
    static readonly string[] ns = { "Canal Road", "Merbau Road", "Angsana Street", "Saga Lane", "Meranti Road", "Tembusu Avenue", "Rain Tree Way", "Kapok Street", "Cassia Road", "Pulai Road", "Frangipani Street", "Central Boulevard", "Tamarind Road", "Banyan Avenue", "Casuarina Road", "Nutmeg Lane", "Durian Street", "Keruing Avenue", "Gelam Road", "Sea Apple Lane", "Trumpet Tree Road", "Pong Pong Street", "Eastern Quay" };
    static readonly string[] ew = { "Harbour View", "Kingfisher Road", "Heron Street", "Jalan Murai", "Oriole Road", "Hornbill Avenue", "Parliament Way", "Myna Street", "Sunbird Lane", "Swiftlet Road", "Jalan Helang", "Commerce Street", "Barbet Street", "Kite Road", "Pelican Lane", "Egret Street", "Bulbul Road", "Sandpiper Avenue", "Jalan Merbuk", "Tailorbird Street", "Koel Road", "Drongo Lane", "North Reach" };
    public const int ROADS = City.N + 1;   // in each direction

    public static Vector3? Target; public static readonly List<Vector2> Way = new List<Vector2>(); public static float WayLength; static float next;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Target = null; Way.Clear(); WayLength = 0f; next = 0f; }

    public static string Road(int k, bool northSouth) => (northSouth ? ns : ew)[k];
    public static string Street(Vector3 p)
    {
        int i = City.NearestRoad(p.x), j = City.NearestRoad(p.z);
        return Mathf.Abs(p.x - City.Road(i)) < Mathf.Abs(p.z - City.Road(j)) ? ns[i] : ew[j];
    }
    public static string District(Vector3 p) => City.AreaAt(p).name;

    public static void Set(Vector3? t) { Target = t; next = 0f; if (t == null) { Way.Clear(); WayLength = 0f; } }

    public static void Tick(Vector3 from)
    {
        if (Target == null || Time.unscaledTime < next) return;
        next = Time.unscaledTime + 0.25f; Plan(from, Target.Value);
        if (Vector2.Distance(new Vector2(from.x, from.z), new Vector2(Target.Value.x, Target.Value.z)) < 14f) { Set(null); Hud.Toast("You have arrived", Hud.Note.Good); }
    }

    // the shortest way along the grid: out to the nearest road, along it, over by the cross street that costs least, and along the destination's road
    static void Plan(Vector3 a, Vector3 b)
    {
        Way.Clear();
        (Vector2 p, bool ns) On(Vector3 q)
        {
            float rx = City.Road(City.NearestRoad(q.x)), rz = City.Road(City.NearestRoad(q.z)), L = City.HALF;
            return Mathf.Abs(q.x - rx) < Mathf.Abs(q.z - rz) ? (new Vector2(rx, Mathf.Clamp(q.z, -L, L)), true) : (new Vector2(Mathf.Clamp(q.x, -L, L), rz), false);
        }
        var (s, sv) = On(a); var (t, tv) = On(b);
        Way.Add(new Vector2(a.x, a.z)); Way.Add(s);
        if (sv != tv) Way.Add(sv ? new Vector2(s.x, t.y) : new Vector2(t.x, s.y));
        else if (sv ? Mathf.Abs(s.x - t.x) > 1f : Mathf.Abs(s.y - t.y) > 1f)
        {
            float best = float.MaxValue, at = 0f;
            for (int k = 0; k <= City.N; k++) { float r = City.Road(k), d = sv ? Mathf.Abs(s.y - r) + Mathf.Abs(r - t.y) : Mathf.Abs(s.x - r) + Mathf.Abs(r - t.x); if (d < best - 0.01f) { best = d; at = r; } }
            Way.Add(sv ? new Vector2(s.x, at) : new Vector2(at, s.y)); Way.Add(sv ? new Vector2(t.x, at) : new Vector2(at, t.y));
        }
        Way.Add(t); Way.Add(new Vector2(b.x, b.z));
        WayLength = 0f; for (int i = 1; i < Way.Count; i++) WayLength += Vector2.Distance(Way[i - 1], Way[i]);
    }
}

// The city drawn from above. The radar uses a picture painted once at start (smooth while it turns); the full-screen map draws the same shapes as sharp vectors at any zoom.
public class CityMap : VisualElement
{
    public struct Blip { public Vector3 at; public Ico icon; public Color c; public float size, turn; public bool keep; }   // keep: stays on the rim when it is off the map
    static readonly Color32 land = new Color32(24, 34, 32, 255), road = new Color32(72, 82, 90, 255), walk = new Color32(30, 38, 43, 255), park = new Color32(36, 66, 50, 255), lot = new Color32(38, 46, 52, 255), plaza = new Color32(46, 52, 54, 255), yard = new Color32(47, 45, 42, 255), army = new Color32(48, 58, 38, 255), sea = new Color32(20, 44, 62, 255), shore = new Color32(44, 50, 53, 255), line = new Color32(128, 136, 138, 255), rail = new Color32(226, 120, 176, 255);
    static Texture2D pic; static float E => City.HALF + 46f;   // the painted picture shows a strip of what lies beyond the last roads
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { pic = null; if (sheet) { sheet.Release(); UnityEngine.Object.DestroyImmediate(sheet); } sheet = null; Only = null; Buses = true; marks.Clear(); marked = -1; }

    public Vector2 Center; public float Scale = 2f, Yaw; public bool Vector; public float Rim = 14f;
    public readonly List<Blip> Blips = new List<Blip>(); public float SearchRadius; public Vector3 SearchAt;
    float sin, cos;

    public CityMap(string cls) { Ui.Cls(this, cls); generateVisualContent += G; RegisterCallback<DetachFromPanelEvent>(_ => Free()); }
    float was = float.NaN; Vector2 wasC; float wasS, wasY;
    // painted anew only when something on it has moved by a visible amount
    public void Refresh()
    {
        float h = SearchRadius + SearchAt.x * 3.1f + SearchAt.z * 1.7f + (Nav.Target != null ? Nav.WayLength + Nav.Way.Count * 13f : -5f); foreach (var b in Blips) h = h * 1.013f + Mathf.Round(b.at.x * Scale * 2f) + Mathf.Round(b.at.z * Scale * 2f) * 1.7f + Mathf.Round(b.turn) * 0.37f + b.c.r + b.c.g * 2f + b.c.a * 3f + b.size;
        if (h == was && ((Center - wasC) * Scale).sqrMagnitude < 0.06f && Mathf.Abs(Scale - wasS) < 0.002f && Mathf.Abs(Mathf.DeltaAngle(Yaw, wasY)) < 0.08f) return; was = h; wasC = Center; wasS = Scale; wasY = Yaw; Redraw();
    }
    public void Redraw() { float a = Yaw * Mathf.Deg2Rad; sin = Mathf.Sin(a); cos = Mathf.Cos(a); Print(); MarkDirtyRepaint(); }

    public Vector2 ToPanel(float x, float z) { float dx = (x - Center.x) * Scale, dz = (z - Center.y) * Scale; var r = contentRect; return new Vector2(r.width * 0.5f + dx * cos - dz * sin, r.height * 0.5f - dx * sin - dz * cos); }
    public Vector2 ToWorld(Vector2 p) { var r = contentRect; float u = (p.x - r.width * 0.5f) / Scale, v = -(p.y - r.height * 0.5f) / Scale; return new Vector2(Center.x + u * cos + v * sin, Center.y - u * sin + v * cos); }

    static Color32 Roof(Bounds b) { byte v = (byte)Mathf.Clamp(62f + b.size.y * 0.75f, 62f, 138f); return new Color32((byte)(v * 0.93f), v, (byte)Mathf.Min(255f, v * 1.06f), 255); }
    static Color32 Ground(City.Block b) => b.kind == City.Kind.Park ? park : b.kind == City.Kind.Parking ? lot : b.kind == City.Kind.Plaza ? plaza : b.kind == City.Kind.Yard ? yard : b.kind == City.Kind.Camp ? army : walk;

    // land and water around the city, out to 'far': sea in the south and east, the canal in the west
    static void Water(System.Action<float, float, float, float, Color32> fill, float far)
    {
        float R = City.HALF + City.ROAD * 0.5f; fill(-far, -far, far, far, land); fill(-far, -far, far, -R - 8f, sea); fill(R + 8f, -far, far, far, sea); fill(-R - 23f, -R - 8f, -R - 6f, far, sea); fill(-R - 5f, -R - 8f, R + 8f, -R, shore); fill(R, -R - 8f, R + 8f, R + 4f, shore);
    }
    // the elevated line runs in a loop above four roads
    static void Railway(System.Action<float, float, float, float, Color32> fill, float h)
    { float a = City.Road(City.METRO_A), b = City.Road(City.METRO_B); if (Metro.Length > 1f) { for (float s = 0f; s < Metro.Length; s += Mathf.Max(0.8f, h * 0.6f)) { var q = Metro.Line(s, 0f, out _); fill(q.x - h, q.z - h, q.x + h, q.z + h, rail); } return; } fill(a - h, a - h, b + h, a + h, rail); fill(a - h, b - h, b + h, b + h, rail); fill(a - h, a + h, a + h, b - h, rail); fill(b - h, a + h, b + h, b - h, rail); }

    public static void Paint()
    {
        MapArt.Make(); if (MapArt.Ready) return;   // (what follows is for a graphics chip that cannot draw it)
        const int n = 1792; float k = n / (2f * E); var px = new Color32[n * n];
        void Fill(float x0, float z0, float x1, float z1, Color32 c)
        {
            int a = Mathf.Clamp(Mathf.RoundToInt((x0 + E) * k), 0, n), b = Mathf.Clamp(Mathf.RoundToInt((x1 + E) * k), 0, n), l = Mathf.Clamp(Mathf.RoundToInt((z0 + E) * k), 0, n), h = Mathf.Clamp(Mathf.RoundToInt((z1 + E) * k), 0, n);
            for (int y = l; y < h; y++) System.Array.Fill(px, c, y * n + a, Mathf.Max(0, b - a));
        }
        float R = City.HALF + City.ROAD * 0.5f; Water(Fill, E); Fill(-R, -R, R, R, road);
        foreach (var b in City.Blocks) { Fill(b.x0, b.z0, b.x1, b.z1, Ground(b)); foreach (var bb in b.buildings) Fill(bb.min.x, bb.min.z, bb.max.x, bb.max.z, Roof(bb)); }
        Railway(Fill, 2.6f);
        pic = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "city map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 1 };
        pic.SetPixels32(px); pic.Apply(true, true);
    }

    static readonly ushort[] quad = { 0, 1, 2, 0, 2, 3 }; readonly List<(Vector4 r, Color32 c)> rects = new List<(Vector4, Color32)>(2048);
    void G(MeshGenerationContext m)
    {
        var view = contentRect; if (view.width < 2f || City.Blocks == null) return;
        if (Vector && !MapArt.Ready) DrawVector(m, view); else DrawPicture(m);
        var p = m.painter2D;
        if (SearchRadius > 0f) { var q = ToPanel(SearchAt.x, SearchAt.z); p.fillColor = Ui.A(Ui.Blue, 0.05f); Draw.Dot(p, q, SearchRadius * Scale); p.Fill(); p.strokeColor = Ui.A(Ui.Blue, 0.7f); p.lineWidth = 2f; Draw.Dot(p, q, SearchRadius * Scale); p.Stroke(); }
        if (Nav.Target != null && Nav.Way.Count > 1)
        {
            p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round;
            for (int pass = 0; pass < 2; pass++)
            {
                p.strokeColor = pass == 0 ? Ui.A(Ui.Ink, 0.65f) : Ui.Amber; p.lineWidth = Mathf.Clamp(Scale * 3.2f, 5f, 12f) + (pass == 0 ? 4f : 0f);
                p.BeginPath(); for (int i = 0; i < Nav.Way.Count; i++) { var q = ToPanel(Nav.Way[i].x, Nav.Way[i].y); if (i == 0) p.MoveTo(q); else p.LineTo(q); } p.Stroke();
            }
        }
        foreach (var b in Blips)
        {
            var q = ToPanel(b.at.x, b.at.z); bool outside = q.x < Rim || q.y < Rim || q.x > view.width - Rim || q.y > view.height - Rim;
            if (outside) { if (!b.keep) continue; var c = view.size * 0.5f; var d = q - c; float f = Mathf.Min((c.x - Rim) / Mathf.Max(Mathf.Abs(d.x), 0.01f), (c.y - Rim) / Mathf.Max(Mathf.Abs(d.y), 0.01f)); q = c + d * Mathf.Min(1f, f); }
            if (b.icon == Ico.None) { p.fillColor = Ui.A(Ui.Ink, 0.8f); Draw.Dot(p, q, b.size * 0.5f + 1.5f); p.Fill(); p.fillColor = b.c; Draw.Dot(p, q, b.size * 0.5f); p.Fill(); continue; }
            if (b.icon == Ico.Arrow) { DrawArrow(p, q, b.size, b.turn, b.c); continue; }
            if (b.icon != Ico.Pin) { p.fillColor = Ui.A(Ui.Ink, 0.88f); Draw.Dot(p, q, b.size * 0.72f); p.Fill(); Draw.Icon(p, b.icon, q - Vector2.one * b.size * 0.42f, b.size * 0.84f, b.c); }
            else Draw.Icon(p, b.icon, q - new Vector2(b.size * 0.5f, b.size), b.size, b.c);
        }
    }

    static void DrawArrow(Painter2D p, Vector2 q, float s, float deg, Color c)
    {
        float a = deg * Mathf.Deg2Rad, sn = Mathf.Sin(a), cs = Mathf.Cos(a); Vector2 R(float x, float y) => q + new Vector2(x * cs - y * sn, x * sn + y * cs) * s;
        for (int pass = 0; pass < 2; pass++) { p.fillColor = c; p.strokeColor = Ui.A(Ui.Ink, 0.9f); p.lineWidth = 4f; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(R(0f, -0.55f)); p.LineTo(R(0.42f, 0.48f)); p.LineTo(R(0f, 0.26f)); p.LineTo(R(-0.42f, 0.48f)); p.ClosePath(); if (pass == 0) p.Stroke(); else p.Fill(); }
    }

    // ---------- the printed map (MapArt) ----------
    static RenderTexture sheet; static Vector2 sheetMid; const int SHEET = 1280; const float SPAN = 900f;   // the streets round the player for the radar: made again when he has gone 110 m
    RenderTexture own; Vector2 ownMid; float ownScale; bool ownBuses, stale; Transit.Line ownLine; public static bool Buses = true; public static Transit.Line Only;   // the big map: a picture as large as the page; with the bus routes, or one line alone
    public void Free() { if (own) { own.Release(); UnityEngine.Object.Destroy(own); own = null; } }
    // before the panel is painted: is the picture still the right one?
    void Print()
    {
        if (!MapArt.Ready) return; if (!Vector) { if (!sheet || !sheet.IsCreated() || (Center - sheetMid).sqrMagnitude > 110f * 110f) { if (!sheet) sheet = MapArt.Sheet(SHEET, SHEET, true, "radar map"); sheetMid = new Vector2(Mathf.Round(Center.x / 40f) * 40f, Mathf.Round(Center.y / 40f) * 40f); MapArt.Draw(sheet, sheetMid, Vector2.one * SPAN); } return; }
        var r = contentRect; if (!(r.width > 4f) || float.IsNaN(r.width)) return; float k = panel != null ? Mathf.Clamp(Screen.height / 1080f, 1f, 1.7f) : 1f; int w = Mathf.RoundToInt(r.width * k), h = Mathf.RoundToInt(r.height * k); if (own && (own.width != w || own.height != h)) Free(); bool made = !own; if (made) own = MapArt.Sheet(w, h, false, "big map");
        if (!made && !stale && own.IsCreated() && (ownMid - Center).sqrMagnitude < 1e-4f && Mathf.Abs(ownScale - Scale) < 1e-4f && ownBuses == Buses && ownLine == Only) return; stale = false; ownMid = Center; ownScale = Scale; ownBuses = Buses; ownLine = Only; MapArt.Draw(own, Center, r.size / Scale, Buses, Only);
    }
    void DrawPicture(MeshGenerationContext m)
    {
        if (MapArt.Ready && (Vector ? own : sheet)) { var t = Vector ? own : sheet; Vector2 mid = Vector ? ownMid : sheetMid, h = Vector ? contentRect.size / ownScale * 0.5f : Vector2.one * SPAN * 0.5f; var q4 = m.Allocate(4, 6, t); float zn = Vertex.nearZ; void P(float x, float y, float u, float v) { var q = ToPanel(mid.x + x * h.x, mid.y + y * h.y); q4.SetNextVertex(new Vertex { position = new Vector3(q.x, q.y, zn), tint = Color.white, uv = new Vector2(u, v) }); } P(-1f, 1f, 0f, 1f); P(1f, 1f, 1f, 1f); P(1f, -1f, 1f, 0f); P(-1f, -1f, 0f, 0f); q4.SetAllIndices(quad); return; }
        if (pic == null) return;
        var w = m.Allocate(4, 6, pic); float z = Vertex.nearZ;
        void V(float x, float y, float u, float v) { var q = ToPanel(x, y); w.SetNextVertex(new Vertex { position = new Vector3(q.x, q.y, z), tint = Color.white, uv = new Vector2(u, v) }); }
        V(-E, E, 0f, 1f); V(E, E, 1f, 1f); V(E, -E, 1f, 0f); V(-E, -E, 0f, 0f); w.SetAllIndices(quad);
    }

    void DrawVector(MeshGenerationContext m, Rect view)
    {
        rects.Clear();
        void Add(float x0, float z0, float x1, float z1, Color32 c)
        {
            var a = ToPanel(x0, z1); var b = ToPanel(x1, z0); float l = Mathf.Max(a.x, 0f), t = Mathf.Max(a.y, 0f), r = Mathf.Min(b.x, view.width), d = Mathf.Min(b.y, view.height);
            if (r > l && d > t) rects.Add((new Vector4(l, t, r, d), c));
        }
        float R = City.HALF + City.ROAD * 0.5f; Water(Add, 4000f); Add(-R, -R, R, R, road);
        if (Scale > 1.5f) for (int k = 0; k <= City.N; k++) { float r = City.Road(k), h = 0.6f / Scale; Add(r - h, -R, r + h, R, line); Add(-R, r - h, R, r + h, line); }
        foreach (var b in City.Blocks)
        {
            Add(b.x0, b.z0, b.x1, b.z1, Ground(b)); foreach (var bb in b.buildings) Add(bb.min.x, bb.min.z, bb.max.x, bb.max.z, Roof(bb));
        }
        Railway(Add, Mathf.Max(2.2f, 2f / Scale));
        float z = Vertex.nearZ;
        for (int s = 0; s < rects.Count; s += 4000)
        {
            int n = Mathf.Min(4000, rects.Count - s); var w = m.Allocate(n * 4, n * 6);
            for (int i = 0; i < n; i++)
            {
                var (r, c) = rects[s + i];
                w.SetNextVertex(new Vertex { position = new Vector3(r.x, r.y, z), tint = c }); w.SetNextVertex(new Vertex { position = new Vector3(r.z, r.y, z), tint = c });
                w.SetNextVertex(new Vertex { position = new Vector3(r.z, r.w, z), tint = c }); w.SetNextVertex(new Vertex { position = new Vector3(r.x, r.w, z), tint = c });
            }
            for (int i = 0; i < n; i++) foreach (var q in quad) w.SetNextIndex((ushort)(i * 4 + q));
        }
    }

    // The places with an icon, the important ones last (they are drawn on top). from: the zoom of the big map from which on they show; near: also on the radar.
    struct Mark { public Place p; public Ico icon; public Color c; public float from; public bool near, main; }
    static readonly List<Mark> marks = new List<Mark>(); static int marked = -1;
    static void Marks()
    {
        if (marked == Places.All.Count) return; marked = Places.All.Count; marks.Clear();
        foreach (var p in Places.All)
        {
            float from; bool near = true;
            switch (p.kind)
            {
                case PlaceKind.Hospital: case PlaceKind.Police: from = p.name.StartsWith("Neighbourhood") || p.name.EndsWith("Post") ? 1.35f : 0f; break;
                case PlaceKind.GunDealer: from = 0f; break;
                case PlaceKind.Mall: case PlaceKind.Station: from = 1.05f; break;
                case PlaceKind.Petrol: case PlaceKind.Depot: case PlaceKind.Hawker: from = 1.6f; break;
                case PlaceKind.Camp: from = 1.05f; near = false; break;
                case PlaceKind.Workshop: case PlaceKind.Convenience: case PlaceKind.Clothes: case PlaceKind.Outfitter: case PlaceKind.Bank: from = 2.1f; break; case PlaceKind.Cycles: from = 1.6f; break;
                case PlaceKind.FireStation: case PlaceKind.School: case PlaceKind.Library: case PlaceKind.Hotel: case PlaceKind.Temple: case PlaceKind.Gym: from = 2.1f; near = false; break;
                case PlaceKind.Office: from = 3.2f; near = false; break;
                default: continue;   // homes: there are hundreds
            }
            var (icon, c, _) = Hud.Sign(p.kind); marks.Add(new Mark { p = p, icon = icon, c = c, from = from, near = near, main = from == 0f });
        }
        marks.Sort((a, b) => a.from != b.from ? b.from.CompareTo(a.from) : a.p.id.CompareTo(b.p.id));
    }

    // places, police and the player; shared by the radar and the big map
    public void Collect(Player p, bool big)
    {
        Blips.Clear(); float s = big ? 30f : 22f; bool flash = Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.3f; Marks();
        float reach = (contentRect.width + contentRect.height) * 0.5f / Mathf.Max(Scale, 0.1f);   // what lies farther from the middle is not on this map
        for (int i = 0; i < marks.Count; i++)
        {
            var m = marks[i]; if (!m.p.known || (big ? Scale < m.from : !m.near)) continue; float dx = m.p.door.x - Center.x, dz = m.p.door.z - Center.y; if (Mathf.Abs(dx) > reach || Mathf.Abs(dz) > reach) continue;
            Blips.Add(new Blip { at = m.p.door, icon = m.icon, c = m.c, size = m.main ? s : big ? Mathf.Lerp(17f, 26f, Mathf.InverseLerp(m.from, m.from + 1.5f, Scale)) : 17f });
        }
        if (big && Scale > 2.0f && (Buses || Only != null)) foreach (var l in Transit.Lines) { if (l.rail || Only != null && l != Only) continue; foreach (var q in l.stops) { float dx = q.at.x - Center.x, dz = q.at.z - Center.y; if (Mathf.Abs(dx) < reach && Mathf.Abs(dz) < reach) Blips.Add(new Blip { at = q.at, c = Color.Lerp(l.color, Color.white, 0.35f), size = Scale > 3.2f ? 11f : 8f }); } }
        if (Homes.Mine.Real) Blips.Add(new Blip { at = Homes.Mine.place.door, icon = Ico.Home, c = Ui.Green, size = s });
        if (Crime.Stars > 0)
        {
            foreach (var c in Crime.Cops) if (c && !c.h.Dead) Blips.Add(new Blip { at = c.transform.position, c = flash ? Ui.Red : Ui.Blue, size = 9f });
            foreach (var v in Vehicle.All) if (v && v.type == Vehicle.Type.Police && v.SirenOn && v != p.car) Blips.Add(new Blip { at = v.transform.position, c = flash ? Ui.Red : Ui.Blue, size = 13f });
        }
        bool hiding = Crime.Stars > 0 && !Crime.Seen; SearchRadius = hiding ? 40f + Crime.Stars * 25f : 0f; SearchAt = Crime.LastKnown;
        if (Nav.Target != null) Blips.Add(new Blip { at = Nav.Target.Value, icon = Ico.Pin, c = Ui.Amber, size = big ? 38f : 28f, keep = true });
        Cycles.Marks((at, his) => Blips.Add(new Blip { at = at, icon = his ? Cycles.Icon : Ico.Pin, c = his ? Ui.Text : Ui.Green, size = his ? s : s * 0.8f }));   // (CYCLES)
        if (Hud.LastCar && Hud.LastCar != p.car && !Hud.LastCar.Wrecked) Blips.Add(new Blip { at = Hud.LastCar.transform.position, icon = Ico.Car, c = Ui.Text, size = s });
        Vector3 at0 = p.Where; float head = p.car ? p.car.transform.eulerAngles.y : p.FirstPerson && Camera.main ? Camera.main.transform.eulerAngles.y : p.transform.eulerAngles.y;
        Blips.Add(new Blip { at = at0, icon = Ico.Arrow, c = Ui.Text, size = big ? 30f : 24f, turn = head - Yaw, keep = true });
    }
}
