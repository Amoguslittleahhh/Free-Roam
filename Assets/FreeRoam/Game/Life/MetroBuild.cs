using System.Collections.Generic;
using UnityEngine;

// The Loop Line: an elevated railway over the roads 5 and 17 in both directions, built with the city. This file is what stands still: the deck on its portal frames, two tracks with third rail and parapets, and eight stations with side platforms,
// screen doors, a roof, stairs and a lift down to the pavement and a fare gate. Lengths in metres; along the line everything is placed by s, metres along the middle of the deck (anticlockwise: east along the southern road first).
public static partial class Metro
{
    public const float DECK = 10f, FLOOR = 11.15f, TRACK = 2.1f, RC = 48f, HALFW = 4.5f, EDGE = 3.58f, BACK = 7.10f, OUT = 8.70f, PLAT = 72f;   // height of the deck and of the platforms (and of the floors of the trains); middle of a track beside the middle of the deck; radius of the corners; platform edge, back wall and outer wall of the stairs beside the middle; half a platform's length
    const float STEP_Z = 0.25f, LAND0 = 13.6f, LAND1 = 15.2f, FOOT = 32.0f, REST = 1.3f, LIFT0 = 23.2f, LIFT1 = 24.9f; const int STEPS = 62, FIRST = 34;   // stairs: 62 steps of 17.7 x 25 cm (35 degrees) with a rest after 34; distances from the middle of the station
    static float lo, hi, side, straight; public static float Length => side * 4f;
    static readonly float arc = RC * Mathf.PI * 0.5f;

    public class Station
    {
        public int id; public string name; public string code => CODE + (id + 1); public float s; public Vector3 at, along, outward; public Place place; public readonly Platform[] sides = new Platform[2];   // sides[0]: trains anticlockwise (inner track), sides[1]: clockwise (outer track)
        public GameObject go, near; public bool shown = true;
        public Vector3 Point(float x, float y, float z) => at + outward * x + Vector3.up * y + along * z;   // x: outward from the middle of the deck, z: along the line
    }
    public class Platform { public Station st; public int track; public float sx; public Transform leafA, leafB; public GameObject blockers; public float open; public bool want; public Vector3 foot, top, liftDown, liftUp, gate; public Transform flapA, flapB; public Collider bar; public float gateTill, gateOpen; public MeshRenderer times; public string timesText; public Transform liftA, liftB; public float liftTill, liftOpen, drawnOpen = -1f; public bool closed = true; public int fed = -9; }
    public static readonly List<Station> Stations = new List<Station>();


    // the point of the line at s, 'x' metres outward; along: direction of growing s
    public static Vector3 Line(float s, float x, out Vector3 along)
    {
        s = Mathf.Repeat(s, side * 4f); int k = Mathf.Min(3, (int)(s / side)); s -= k * side; float a = k * 90f; Vector3 d = k == 0 ? Vector3.right : k == 1 ? Vector3.forward : k == 2 ? Vector3.left : Vector3.back, o = new Vector3(d.z, 0f, -d.x); float h = (hi - lo) * 0.5f;   // d: along this side, o: outward
        if (s <= straight) { along = d; return o * (h + x) + d * (s - straight * 0.5f); }
        float th = (s - straight) / RC, c = Mathf.Cos(th), n = Mathf.Sin(th); Vector3 mid = o * (h - RC) + d * (straight * 0.5f); along = d * c - o * n; return mid + (o * c + d * n) * (RC + x);
    }
    // the corner that begins on side k: s of its beginning and end
    static float CornerFrom(int k) => k * side + straight; static float CornerTo(int k) => (k + 1) * side;

    // does the line pass above this place in one of its bends? (they lead over the corner parks: nothing tall grows there, and no lamp stands against a pier)
    public static bool Over(Vector3 p, float r = 8.5f)
    {
        float l = City.Road(City.METRO_A), m = City.Road(City.METRO_B); foreach (float cx in new[] { l + RC, m - RC }) foreach (float cz in new[] { l + RC, m - RC }) { float dx = p.x - cx, dz = p.z - cz; if (dx * (cx < 0f ? 1f : -1f) > 0f || dz * (cz < 0f ? 1f : -1f) > 0f) continue; if (Mathf.Abs(Mathf.Sqrt(dx * dx + dz * dz) - RC) < r) return true; } return false;
    }
    const float PIER = 36f;   // degrees from the beginning and the end of a bend to its two piers

    public static void Build(Transform root)
    {
        Stations.Clear(); lo = City.Road(City.METRO_A); hi = City.Road(City.METRO_B); straight = hi - lo - 2f * RC; side = straight + arc; var top = new GameObject("Metro").transform; top.SetParent(root, false);
        // stations: in the middle of each side, and two blocks before each corner
        float mid = (hi - lo) * 0.5f; int two = City.METRO_B - City.METRO_A > 8 ? 2 : 1; for (int k = 0; k < 4; k++) { AddStation(k, straight * 0.5f); AddStation(k, straight * 0.5f + mid - two * City.P); }
        Track(top); foreach (var st in Stations) BuildStation(st, top);
        Trains(top);
    }
    static void AddStation(int k, float off)
    {
        var st = new Station { id = Stations.Count, s = k * side + off }; st.at = Line(st.s, 0f, out st.along); st.outward = new Vector3(st.along.z, 0f, -st.along.x); bool alongX = k % 2 == 0; int cross = City.NearestRoad(alongX ? st.at.x : st.at.z); string n = Nav.Road(cross, alongX); int sp = n.LastIndexOf(' '); if (sp > 0 && !n.StartsWith("Jalan") && !n.StartsWith("Lorong")) n = n.Substring(0, sp); foreach (var o in Stations) if (o.name == n) { n = Nav.District(st.at); break; } foreach (var o in Stations) if (o.name == n) { n = Nav.Street(st.at); break; } st.name = n; Stations.Add(st);
    }

    // ---------- the deck ----------
    static readonly Color Concrete = new Color(0.66f, 0.65f, 0.62f), Pale = new Color(0.80f, 0.79f, 0.76f), Rail = new Color(0.33f, 0.27f, 0.23f), Ballast = new Color(0.40f, 0.39f, 0.37f), LineRed = new Color(0.78f, 0.16f, 0.14f);
    struct Frame { public Vector3 p, x; public float wi, wo; }   // wi, wo: how much wider the deck is here on its inner and its outer side
    // A car of 23 m swings its ends out and its middle in: through a corner the deck is that much wider (and 20 cm more), beginning a little before it
    static float Wide(float s, bool outer)
    {
        float r = Mathf.Repeat(s, side) - straight; if (r < -side * 0.5f) r += side; float d = Mathf.Min(r, arc - r); return outer ? 0.90f * Mathf.SmoothStep(0f, 1f, (d + 11f) / 9f) : 0.84f * Mathf.SmoothStep(0f, 1f, (d + 9f) / 11f);
    }
    static void Frames(List<Frame> l, float a, float b)
    {
        l.Clear(); int n = 1; for (int k = 0; k < 4; k++) for (int t = -1; t <= 1; t++) if (b > CornerFrom(k) - 13f + t * side * 4f && a < CornerTo(k) + 13f + t * side * 4f) n = Mathf.Max(2, Mathf.CeilToInt((b - a) / 2.7f));
        for (int i = 0; i <= n; i++) { float s = Mathf.Lerp(a, b, i / (float)n) - (i == n ? 0.001f : 0f); Vector3 p = Line(s, 0f, out var t); l.Add(new Frame { p = p, x = new Vector3(t.z, 0f, -t.x), wi = Wide(s, false), wo = Wide(s, true) }); }
    }
    // a strip of the cross-section, from (x0, y0) to (x1, y1), drawn along the frames; seen by somebody to whose right the line runs on
    static void Sweep(Kit k, List<Frame> f, float x0, float y0, float x1, float y1) { float X(Frame q, float x) => x > 2.4f ? x + q.wo : x < -2.4f ? x - q.wi : x; for (int i = 0; i < f.Count - 1; i++) { Frame a = f[i], b = f[i + 1]; k.Face(a.p + a.x * X(a, x0) + Vector3.up * y0, a.p + a.x * X(a, x1) + Vector3.up * y1, b.p + b.x * X(b, x1) + Vector3.up * y1, b.p + b.x * X(b, x0) + Vector3.up * y0); } }
    // a bar along the line: outer face, top, inner face, and its underside if asked for
    static void Bar(Kit k, List<Frame> f, float x0, float x1, float y0, float y1, bool under = false) { Sweep(k, f, x1, y0, x1, y1); Sweep(k, f, x1, y1, x0, y1); Sweep(k, f, x0, y1, x0, y0); if (under) Sweep(k, f, x0, y0, x1, y0); }

    static void Track(Transform top)
    {
        // pieces: straight stretches cut at every road, the corners by themselves
        var cuts = new List<float>(); for (int k = 0; k < 4; k++) { cuts.Add(k * side); for (float d = City.P - RC; d < straight - 1f; d += City.P) cuts.Add(k * side + d); cuts.Add(CornerFrom(k)); } cuts.Add(4f * side);
        var f = new List<Frame>(); for (int i = 0; i < cuts.Count - 1; i++)
        {
            float a = cuts[i], b = cuts[i + 1]; if (b - a < 0.5f) continue; Frames(f, a, b); var k = new Kit(); var go = new GameObject("viaduct").transform; go.SetParent(top, false);
            k.Of(Concrete, 0f); Sweep(k, f, HALFW, 9.72f, HALFW, DECK); Sweep(k, f, -HALFW, DECK, -HALFW, 9.72f); Sweep(k, f, 2.5f, 9.45f, HALFW, 9.72f); Sweep(k, f, -HALFW, 9.72f, -2.5f, 9.45f); Sweep(k, f, 2.0f, 8.5f, 2.5f, 9.45f); Sweep(k, f, -2.5f, 9.45f, -2.0f, 8.5f); Sweep(k, f, -2.0f, 8.5f, 2.0f, 8.5f);   // the girder: slab, webs, underside
            k.Of(Ballast, 0f); Sweep(k, f, HALFW, DECK, -HALFW, DECK);
            foreach (float t in new[] { -TRACK, TRACK }) { k.Of(Pale, 0f); Bar(k, f, t - 1.02f, t - 0.46f, DECK, 10.12f); Bar(k, f, t + 0.46f, t + 1.02f, DECK, 10.12f); k.Of(Rail, 0.62f); Bar(k, f, t - 0.755f, t - 0.685f, 10.12f, 10.27f); Bar(k, f, t + 0.685f, t + 0.755f, 10.12f, 10.27f); }
            k.Of(new Color(0.55f, 0.56f, 0.57f), 0.6f); Bar(k, f, -0.40f, -0.30f, 10.20f, 10.32f, true); Bar(k, f, 0.30f, 0.40f, 10.20f, 10.32f, true); k.Of(new Color(0.86f, 0.62f, 0.12f), 0.3f); Bar(k, f, -0.45f, -0.25f, 10.34f, 10.38f, true); Bar(k, f, 0.25f, 0.45f, 10.34f, 10.38f, true);   // the third rails under their yellow covers
            // parapets, except where the platforms are
            float from = a, to = b; Station st = null; foreach (var q in Stations) if (q.s + PLAT > a && q.s - PLAT < b) st = q;
            void Wall(float u, float w) { if (w - u < 0.3f) return; Frames(f, u, w); k.Of(Pale, 0f); Bar(k, f, HALFW - 0.16f, HALFW, DECK, 11.05f); Bar(k, f, -HALFW, -HALFW + 0.16f, DECK, 11.05f); k.Of(LineRed, 0.4f); Sweep(k, f, HALFW + 0.004f, 10.72f, HALFW + 0.004f, 10.86f); Sweep(k, f, -HALFW - 0.004f, 10.86f, -HALFW - 0.004f, 10.72f); }
            if (st == null) Wall(from, to); else { Wall(from, Mathf.Min(to, st.s - PLAT)); Wall(Mathf.Max(from, st.s + PLAT), to); }
            var r = k.Emit(go, "viaduct", null); r.gameObject.isStatic = true; Occlusion.Block(r); Solids(go, a, b);
        }
        // portal frames: two legs on the pavements, 10.5 m from each end of every block (clear of the crossings, the lamps and the bus stops), and a beam under the girder
        var legs = new Kit(); int count = 0; Transform home = null; void Flush() { if (count == 0) return; var r = legs.Emit(home, "portals", null); r.gameObject.isStatic = true; Occlusion.Block(r); legs = new Kit(); count = 0; }
        for (int k = 0; k < 4; k++)
        {
            for (float d = -RC; d < straight; d += City.P)
            {
                if (count == 0) { home = new GameObject("portals").transform; home.SetParent(top, false); }
                foreach (float e in new[] { 17.5f, City.P - 17.5f })
                {
                    if (d + e < -5f || d + e > straight + 5f) continue;   // (the bends stand on piers of their own)
                    Vector3 p = Line(k * side + Mathf.Clamp(d + e, 0.01f, straight - 0.01f), 0f, out var t); p += t * (d + e - Mathf.Clamp(d + e, 0.01f, straight - 0.01f)); Vector3 x = new Vector3(t.z, 0f, -t.x); legs.at = Matrix4x4.TRS(p, Quaternion.LookRotation(t), Vector3.one); legs.Of(Concrete, 0f);
                    for (int s = -1; s <= 1; s += 2) { float c = s * 7.6f; legs.Box(c - 0.36f, City.KERB - 0.1f, -0.42f, c + 0.36f, 7.45f, 0.42f, false); legs.Box(c - 0.46f, City.KERB - 0.1f, -0.52f, c + 0.46f, City.KERB + 0.35f, 0.52f, false); Hard(home, p + x * c, t, new Vector3(0f, 3.7f, 0f), new Vector3(0.72f, 7.6f, 0.84f)); }
                    legs.Box(-7.96f, 7.40f, -0.48f, 7.96f, 8.50f, 0.48f); legs.at = Matrix4x4.identity; count++;
                }
                if (count >= 4) Flush();
            }
            Flush();
            home = new GameObject("piers").transform; home.SetParent(top, false); foreach (float e in new[] { PIER, 90f - PIER })
            {   // one column with a broad head, in the green strip or at the edge of the park
                Vector3 p = Line(CornerFrom(k) + e * Mathf.Deg2Rad * RC, 0f, out var t); legs.at = Matrix4x4.TRS(p, Quaternion.LookRotation(t), Vector3.one); legs.Of(Concrete, 0f); legs.Box(-0.62f, City.KERB - 0.1f, -0.75f, 0.62f, 7.1f, 0.75f, false); legs.Box(-0.74f, City.KERB - 0.1f, -0.87f, 0.74f, City.KERB + 0.35f, 0.87f, false);
                foreach (float w in new[] { 1.1f, 1.9f, 2.9f }) { float y = w < 1.5f ? 6.7f : w < 2.5f ? 7.1f : 7.6f; legs.Box(-w, y, -0.80f, w, 8.50f, 0.80f); } Hard(home, p, t, new Vector3(0f, 3.7f, 0f), new Vector3(1.24f, 7.6f, 1.5f)); legs.at = Matrix4x4.identity; count++;
            }
            Flush();
        }
    }
    static BoxCollider Hard(Transform parent, Vector3 at, Vector3 along, Vector3 c, Vector3 size, string name = "metro") { var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.SetPositionAndRotation(at, Quaternion.LookRotation(along)); g.isStatic = true; var b = g.AddComponent<BoxCollider>(); b.center = c; b.size = size; return b; }
    // the deck is solid: bullets, helicopters and cameras stop at it
    static void Solids(Transform go, float a, float b) { var f = new List<Frame>(); Frames(f, a, b); for (int i = 0; i < f.Count - 1; i++) { Vector3 d = f[i + 1].p - f[i].p; float wi = Mathf.Max(f[i].wi, f[i + 1].wi), wo = Mathf.Max(f[i].wo, f[i + 1].wo); Hard(go, (f[i].p + f[i + 1].p) * 0.5f, d.normalized, new Vector3((wo - wi) * 0.5f, 9.3f, 0f), new Vector3(HALFW * 2f + wi + wo, 1.6f, d.magnitude + 0.3f)); } }

    // ---------- a station ----------
    static void BuildStation(Station st, Transform top)
    {
        st.go = new GameObject("station " + st.name); st.go.transform.SetParent(top, false); st.go.transform.SetPositionAndRotation(st.at, Quaternion.LookRotation(st.along)); var T = st.go.transform;   // from here on: x outward, z along the line
        st.near = new GameObject("fittings"); st.near.transform.SetParent(T, false); var k = new Kit(); var n = new Kit(); var g = new GameKit.MB(); var lit = new GameKit.MB(); var txt = new GameKit.MB(); var board = new GameKit.MB();
        BoxCollider Box(float x0, float y0, float z0, float x1, float y1, float z1, Transform on = null) { var h = (on ? on : T).gameObject.AddComponent<BoxCollider>(); h.center = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f); h.size = new Vector3(Mathf.Abs(x1 - x0), y1 - y0, Mathf.Abs(z1 - z0)); return h; }
        void Both(Kit q, float sx, float a, float y0, float z0, float b, float y1, float z1, bool under = true) { float x0 = Mathf.Min(sx * a, sx * b), x1 = Mathf.Max(sx * a, sx * b); q.Box(x0, y0, Mathf.Min(z0, z1), x1, y1, Mathf.Max(z0, z1), under); }
        void Pane(float sx, float x, float y0, float z0, float y1, float z1) { if (z0 > z1) (z0, z1) = (z1, z0); Vector3 a = new Vector3(sx * x, y0, z0), b = new Vector3(sx * x, y1, z0), c = new Vector3(sx * x, y1, z1), d = new Vector3(sx * x, y0, z1); Kit.Both(g, a, b, c, d); }
        void PaneZ(float z, float x0, float x1, float y0, float y1) { Vector3 a = new Vector3(x0, y0, z), b = new Vector3(x0, y1, z), c = new Vector3(x1, y1, z), d = new Vector3(x1, y0, z); Kit.Both(g, a, b, c, d); }
        const float F = FLOOR, WALL = F + 1.10f, HIGH = F + 2.50f;
        for (int t = 0; t < 2; t++)
        {
            float sx = t == 0 ? -1f : 1f, sz = sx; var pf = new Platform { st = st, track = t, sx = sx }; st.sides[t] = pf;   // the stairs go down in the block where the kerb is clear: ahead on the outer side, behind on the inner one
            // platform: slab, edge beam, tactile strip, tiles in two greys
            k.Of(Concrete, 0f); Both(k, sx, EDGE, F - 0.38f, -PLAT, BACK + 0.15f, F - 0.01f, PLAT); Both(k, sx, 6.5f, F - 1.25f, -PLAT, 6.95f, F - 0.38f, PLAT); Both(k, sx, EDGE + 0.05f, 9.99f, -PLAT, EDGE + 0.3f, F - 0.38f, PLAT);
            k.Of(new Color(0.58f, 0.58f, 0.56f), 0.35f); FlatTop(k, sx, EDGE, BACK, -PLAT, PLAT, F); n.Of(new Color(0.90f, 0.72f, 0.12f), 0.3f); FlatTop(n, sx, EDGE + 0.32f, EDGE + 0.62f, -PLAT + 0.6f, PLAT - 0.6f, F + 0.006f); n.Of(new Color(0.44f, 0.45f, 0.45f), 0.35f); FlatTop(n, sx, BACK - 0.9f, BACK, -PLAT, PLAT, F + 0.004f);
            Box(sx * EDGE, F - 0.38f, -PLAT, sx * (BACK + 0.15f), F, PLAT);
            // back wall: a painted panel, glass above; openings for the stairs and the lift
            var gaps = new List<Vector2> { sz > 0 ? new Vector2(LAND0, LAND1) : new Vector2(-LAND1, -LAND0), sz > 0 ? new Vector2(-LIFT1 + 0.2f, -LIFT0 - 0.2f) : new Vector2(LIFT0 + 0.2f, LIFT1 - 0.2f) }; gaps.Sort((p, q) => p.x.CompareTo(q.x)); float z = -PLAT; for (int i = 0; i <= gaps.Count; i++)
            {
                float e = i < gaps.Count ? gaps[i].x : PLAT; k.Of(Pale, 0.15f); Both(k, sx, BACK, F, z, BACK + 0.10f, WALL, e, false); k.Of(LineRed, 0.45f); Both(k, sx, BACK - 0.006f, WALL - 0.22f, z, BACK + 0.106f, WALL - 0.12f, e, false); k.Of(Kit.Steel, 0.6f); Both(k, sx, BACK + 0.01f, WALL, z, BACK + 0.09f, WALL + 0.05f, e); Both(k, sx, BACK + 0.01f, HIGH, z, BACK + 0.09f, HIGH + 0.06f, e);
                int panes = Mathf.Max(1, Mathf.RoundToInt((e - z) / 3f)); for (int q = 0; q < panes; q++) { float a = Mathf.Lerp(z, e, q / (float)panes), b = Mathf.Lerp(z, e, (q + 1f) / panes); Pane(sx, BACK + 0.05f, WALL + 0.05f, a + 0.03f, HIGH, b - 0.03f); n.Of(Kit.Steel, 0.6f); Both(n, sx, BACK + 0.02f, WALL, a - 0.03f, BACK + 0.08f, HIGH, a + 0.03f, false); }
                Box(sx * BACK, F, z, sx * (BACK + 0.12f), HIGH + 0.4f, e); if (i < gaps.Count) z = gaps[i].y;
            }
            // the ends of the platform
            foreach (float e in new[] { -PLAT, PLAT }) { k.Of(Pale, 0.15f); Both(k, sx, EDGE, F, e - 0.06f, BACK + 0.10f, WALL + 0.4f, e + 0.06f, false); PaneZ(e, Mathf.Min(sx * EDGE, sx * BACK), Mathf.Max(sx * EDGE, sx * BACK), WALL + 0.4f, HIGH); Box(sx * EDGE, F, e - 0.08f, sx * (BACK + 0.12f), HIGH + 0.4f, e + 0.08f); }
            // columns of the roof, benches between them, name boards on the wall
            for (int i = -6; i <= 6; i++) { float cz = i * 10.5f + (Mathf.Abs(i * 10.5f - sz * 14.4f) < 1.6f ? sz * 2.6f : 0f); k.Of(Kit.Steel, 0.45f); Both(k, sx, BACK - 0.24f, F, cz - 0.11f, BACK - 0.02f, 15.2f, cz + 0.11f, false); Box(sx * (BACK - 0.24f), F, cz - 0.11f, sx * BACK, F + 2.6f, cz + 0.11f); }
            foreach (float bz in new[] { -57.8f, -47.2f, -36.8f, -15.8f, -5.2f, 5.2f, 27.4f, 36.8f, 47.2f, 57.8f }) { float q = bz * sz; n.Of(new Color(0.72f, 0.26f, 0.10f), 0.5f); Both(n, sx, BACK - 0.62f, F + 0.42f, q - 0.9f, BACK - 0.16f, F + 0.47f, q + 0.9f); n.Of(Kit.Steel, 0.5f); Both(n, sx, BACK - 0.5f, F, q - 0.7f, BACK - 0.28f, F + 0.42f, q - 0.62f, false); Both(n, sx, BACK - 0.5f, F, q + 0.62f, BACK - 0.28f, F + 0.42f, q + 0.7f, false); Box(sx * (BACK - 0.62f), F, q - 0.9f, sx * BACK, F + 0.48f, q + 0.9f); }
            foreach (float bz in new[] { -68f, -52.5f, -42f, -26f, -10.4f, 0f, 21f, 31.5f, 42f, 52.5f, 68f }) CityArt.Write(txt, st.name, CityArt.WHITE, new Vector3(sx * (BACK - 0.012f), F + 1.95f, bz * sz), new Vector3(0f, 0f, -sx), new Vector3(-sx, 0f, 0f), 0.24f, 2.9f, 1.8f);
            // the boards with the next trains (what is written on them: Metro.Board)
            foreach (float bz in BoardZ) { n.Of(Kit.Dark, 0.3f).Box(sx * BOARDX - 0.72f, F + 2.36f, bz - 0.05f, sx * BOARDX + 0.72f, F + 2.80f, bz + 0.05f); n.Of(Kit.Steel, 0.5f); foreach (float o in new[] { -0.5f, 0.5f }) n.Rod(new Vector3(sx * BOARDX + o, F + 2.80f, bz), new Vector3(sx * BOARDX + o, F + 4.15f, bz), 0.018f, 6, false); }
            ScreenDoors(pf, st.near.transform, T); Stairs(pf, st, T, k, n, g, txt, Box, sx, sz); Lift(pf, st, k, g, txt, Box, sx, sz);
            // lights along the ceiling
            Kit.Face(lit, new Vector3(sx * 5.55f - 0.08f, 14.78f, PLAT - 1f), new Vector3(sx * 5.55f - 0.08f, 14.78f, -PLAT + 1f), new Vector3(sx * 5.55f + 0.08f, 14.78f, -PLAT + 1f), new Vector3(sx * 5.55f + 0.08f, 14.78f, PLAT - 1f));
        }
        // the roof: a shallow vault over both platforms and the tracks, white below, on ribs
        const int SEG = 8; float RX = 7.75f; float RY(float x) => 14.85f + 0.95f * (1f - x * x / (7.75f * 7.75f)); for (int i = 0; i < SEG; i++)
        {
            float a = Mathf.Lerp(-RX, RX, i / (float)SEG), b = Mathf.Lerp(-RX, RX, (i + 1f) / SEG), ya = RY(a), yb = RY(b); k.Of(new Color(0.74f, 0.75f, 0.74f), 0.3f).Face(new Vector3(a, ya + 0.14f, -PLAT - 1f), new Vector3(a, ya + 0.14f, PLAT + 1f), new Vector3(b, yb + 0.14f, PLAT + 1f), new Vector3(b, yb + 0.14f, -PLAT - 1f)); k.Of(Kit.White, 0.2f).Face(new Vector3(a, ya, PLAT + 1f), new Vector3(a, ya, -PLAT - 1f), new Vector3(b, yb, -PLAT - 1f), new Vector3(b, yb, PLAT + 1f));
            k.Of(LineRed, 0.45f).Face(new Vector3(b, yb, PLAT + 1f), new Vector3(b, yb + 0.14f, PLAT + 1f), new Vector3(a, ya + 0.14f, PLAT + 1f), new Vector3(a, ya, PLAT + 1f)); k.Face(new Vector3(a, ya, -PLAT - 1f), new Vector3(a, ya + 0.14f, -PLAT - 1f), new Vector3(b, yb + 0.14f, -PLAT - 1f), new Vector3(b, yb, -PLAT - 1f));
            k.Of(Kit.Steel, 0.45f); for (int q = -6; q <= 6; q++) { float z = q * 10.5f; k.Face(new Vector3(a, ya - 0.22f, z - 0.07f), new Vector3(a, ya, z - 0.07f), new Vector3(b, yb, z - 0.07f), new Vector3(b, yb - 0.22f, z - 0.07f)); k.Face(new Vector3(b, yb - 0.22f, z + 0.07f), new Vector3(b, yb, z + 0.07f), new Vector3(a, ya, z + 0.07f), new Vector3(a, ya - 0.22f, z + 0.07f)); k.Face(new Vector3(a, ya - 0.22f, z + 0.07f), new Vector3(a, ya - 0.22f, z - 0.07f), new Vector3(b, yb - 0.22f, z - 0.07f), new Vector3(b, yb - 0.22f, z + 0.07f)); }
        }
        k.Of(LineRed, 0.45f); foreach (float s in new[] { -1f, 1f }) { Both(k, s, RX, 14.80f, -PLAT - 1f, RX + 0.06f, 15.04f, PLAT + 1f); }
        Box(-RX, 14.85f, -PLAT - 1f, RX, 15.9f, PLAT + 1f);
        // the name over the street, to be read by those who drive towards it
        foreach (float e in new[] { -1f, 1f }) CityArt.Write(txt, "MRT  " + st.name, CityArt.RED, new Vector3(0f, 9.12f, e * (PLAT - 0.2f)), new Vector3(-e, 0f, 0f), new Vector3(0f, 0f, e), 0.62f, 8.5f, 6f);
        void Static(MeshRenderer r) { if (!r) return; r.gameObject.isStatic = true; Occlusion.Block(r); } Static(k.Emit(T, "station", null)); n.Emit(st.near.transform, "fittings", null, false); Kit.Emit(g, st.near.transform, "glass", Clear, null); Kit.Emit(lit, T, "tubes", Kit.Light, null); Kit.Emit(txt, T, "names", CityArt.Letters(true), null);
        var foot = st.Point(st.sides[1].sx * 7.9f, 0f, st.sides[1].sx * (FOOT + 1.6f)); foot.y = City.KERB; var blk = City.BlockAt(foot.x, foot.z); Vector3 c0 = st.Point(-OUT, 0f, -PLAT), c1 = st.Point(OUT, 0f, PLAT); st.place = Places.Add(PlaceKind.Station, st.name + " MRT station", blk, foot, st.along, Rect.MinMaxRect(Mathf.Min(c0.x, c1.x), Mathf.Min(c0.z, c1.z), Mathf.Max(c0.x, c1.x), Mathf.Max(c0.z, c1.z)), 1, null); st.place.open = true;
    }
    static void FlatTop(Kit k, float sx, float a, float b, float z0, float z1, float y) { float x0 = Mathf.Min(sx * a, sx * b), x1 = Mathf.Max(sx * a, sx * b); k.Face(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0)); }

    // ---------- glass between platform and track, with doors where the doors of a train stop ----------
    const float BOARDX = 5.3f; static readonly float[] BoardZ = { -48f, -9.5f, 9.5f, 48f };
    static void ScreenDoors(Platform pf, Transform near, Transform T)
    {
        const float F = FLOOR, H = 2.5f, X = EDGE + 0.05f, W = 0.09f; float sx = pf.sx; var k = new Kit(); var g = new GameKit.MB(); void Slab(float y0, float y1, float z0, float z1) { float a = Mathf.Min(sx * X, sx * (X + W)), b = Mathf.Max(sx * X, sx * (X + W)); k.Box(a, y0, z0, b, y1, z1); }
        void Pane(float z0, float z1) { float x = sx * (X + W * 0.5f); Vector3 a = new Vector3(x, F + 0.12f, z0), b = new Vector3(x, F + 2.05f, z0), c = new Vector3(x, F + 2.05f, z1), d = new Vector3(x, F + 0.12f, z1); Kit.Both(g, a, b, c, d); }
        var doors = new List<float>(); for (int c = 0; c < CARS; c++) foreach (float d in DoorZ) doors.Add((c - (CARS - 1) * 0.5f) * PITCH + d); doors.Sort(); float at = -PLAT; var solid = new GameObject("screens"); solid.transform.SetParent(T, false); void Solid(GameObject on, float z0, float z1) { var b = on.AddComponent<BoxCollider>(); b.center = new Vector3(sx * (X + W * 0.5f), F + H * 0.5f, (z0 + z1) * 0.5f); b.size = new Vector3(W, H, z1 - z0); }
        k.Of(Kit.Steel, 0.6f); Slab(F + 2.05f, F + H, -PLAT, PLAT); pf.blockers = new GameObject("screen doors shut"); pf.blockers.transform.SetParent(T, false);
        for (int i = 0; i <= doors.Count; i++)
        {
            float to = i < doors.Count ? doors[i] - DOORW : PLAT; Slab(F, F + 0.12f, at, to); Slab(F + 0.12f, F + 2.05f, at, at + 0.06f); Slab(F + 0.12f, F + 2.05f, to - 0.06f, to); Pane(at + 0.06f, to - 0.06f); Solid(solid, at, to); if (i < doors.Count) { Solid(pf.blockers, to, doors[i] + DOORW); at = doors[i] + DOORW; }
        }
        Solid(solid, -PLAT, -PLAT + 0.01f); var over = solid.AddComponent<BoxCollider>(); over.center = new Vector3(sx * (X + W * 0.5f), F + 2.3f, 0f); over.size = new Vector3(W, 0.4f, PLAT * 2f);
        k.Emit(near, "screens", null, false); Kit.Emit(g, near, "screen glass", Clear, null);
        // all left leaves are one piece, all right ones another: they slide by the same amount
        for (int s = 0; s < 2; s++)
        {
            var leaf = new GameObject("leaves").transform; leaf.SetParent(near, false); if (s == 0) pf.leafA = leaf; else pf.leafB = leaf; k = new Kit(); g = new GameKit.MB(); k.Of(Kit.Steel, 0.6f);
            foreach (float d in doors) { float a = s == 0 ? d - DOORW : d + 0.004f, b = s == 0 ? d - 0.004f : d + DOORW; Slab(F + 0.01f, F + 0.13f, a, b); Slab(F + 1.95f, F + 2.045f, a, b); Slab(F + 0.13f, F + 1.95f, a, a + 0.05f); Slab(F + 0.13f, F + 1.95f, b - 0.05f, b); Pane(a + 0.05f, b - 0.05f); }
            k.Emit(leaf, "leaf frames", null, false); Kit.Emit(g, leaf, "leaf glass", Clear, null);
        }
    }

    // ---------- down to the street ----------
    delegate BoxCollider Boxer(float x0, float y0, float z0, float x1, float y1, float z1, Transform on = null);
    static void Stairs(Platform pf, Station st, Transform T, Kit k, Kit n, GameKit.MB g, GameKit.MB txt, Boxer Box, float sx, float sz)
    {
        const float F = FLOOR, X0 = BACK + 0.05f, X1 = OUT; float rise = (F - City.KERB) / STEPS; float a = Mathf.Min(sx * X0, sx * X1), b = Mathf.Max(sx * X0, sx * X1); Color tread = new Color(0.50f, 0.50f, 0.49f);
        void Bx(Kit q, float x0, float y0, float z0, float x1, float y1, float z1, bool under = true) => q.Box(Mathf.Min(x0, x1), y0, Mathf.Min(sz * z0, sz * z1), Mathf.Max(x0, x1), y1, Mathf.Max(sz * z0, sz * z1), under);
        // the landing at the top, beside the platform
        k.Of(Concrete, 0f); Bx(k, a, F - 0.30f, LAND0, b, F - 0.005f, LAND1); k.Of(tread, 0.3f); { float z0 = Mathf.Min(sz * LAND0, sz * LAND1), z1 = Mathf.Max(sz * LAND0, sz * LAND1); k.Face(new Vector3(a, F, z0), new Vector3(a, F, z1), new Vector3(b, F, z1), new Vector3(b, F, z0)); } Box(a, F - 0.30f, sz * LAND0, b, F, sz * LAND1);
        // the steps: as they are drawn, so they are climbed
        var sv = new List<Vector3>(); var tris = new List<int>(); void Hit(Vector3 p, Vector3 q, Vector3 r, Vector3 s) { int i = sv.Count; sv.Add(p); sv.Add(q); sv.Add(r); sv.Add(s); tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); tris.Add(i); tris.Add(i + 2); tris.Add(i + 3); }
        float z = LAND1, y = F; for (int i = 0; i < STEPS; i++)
        {
            float len = i == FIRST ? REST + STEP_Z : STEP_Z, y1 = y - rise; if (i == STEPS - 1) { y1 = City.KERB; len = 0f; } float zz = z + len; k.Of(tread, 0.3f);
            // riser from y1 up to y at z, tread at y1 from z to zz
            Vector3 L(float x, float h, float d) => new Vector3(x, h, sz * d); float l = sz > 0 ? b : a, r = sz > 0 ? a : b;   // l, r: left and right for somebody who looks up the stairs
            k.Of(Concrete, 0f).Face(L(l, y1, z), L(l, y, z), L(r, y, z), L(r, y1, z)); Hit(L(l, y1, z), L(l, y, z), L(r, y, z), L(r, y1, z)); n.Of(new Color(0.88f, 0.70f, 0.12f), 0.3f).Face(L(l, y - 0.045f, z + 0.003f), L(l, y, z + 0.003f), L(r, y, z + 0.003f), L(r, y - 0.045f, z + 0.003f));
            if (len > 0f) { k.Of(tread, 0.3f).Face(L(l, y1, zz), L(l, y1, z), L(r, y1, z), L(r, y1, zz)); Hit(L(l, y1, zz), L(l, y1, z), L(r, y1, z), L(r, y1, zz)); }
            z = zz; y = y1;
        }
        // soffit and strings under the flight, balustrades with a handrail on both sides
        float zf = LAND1 + FIRST * STEP_Z, yf = F - FIRST * rise - rise, zr = zf + REST + STEP_Z, zb = FOOT; void Slope(float zA, float yA, float zB, float yB)
        {
            Vector3 L(float x, float h, float d) => new Vector3(x, h, sz * d); float l = sz > 0 ? b : a, r = sz > 0 ? a : b; k.Of(Concrete, 0f).Face(L(l, yB - 0.30f, zB), L(r, yB - 0.30f, zB), L(r, yA - 0.30f, zA), L(l, yA - 0.30f, zA));   // from below
            foreach (float x in new[] { a, b })
            {
                float o = x == a ? -1f : 1f, xo = x + o * 0.05f; void Skin(float lowA, float lowB, float up, Color c, float gl) { k.Of(c, gl); for (int f = 0; f < 2; f++) { float q = f == 0 ? xo : x - o * 0.03f; bool flip = (f == 0 ? o : -o) * sz > 0f; Vector3 A = L(q, yA + lowA, zA), B = L(q, yA + up, zA), C = L(q, yB + up, zB), D = L(q, yB + lowB, zB); if (flip) k.Face(A, B, C, D); else k.Face(D, C, B, A); } }
                Skin(-0.34f, -0.34f, 0.30f, Pale, 0.1f); k.Of(Kit.Steel, 0.6f).Rod(L(x, yA + 1.02f, zA), L(x, yB + 1.02f, zB), 0.03f, 6); Vector3 e = L(xo - o * 0.04f, yA + 0.30f, zA), h = L(xo - o * 0.04f, yB + 0.30f, zB), up1 = Vector3.up * 0.69f; Kit.Both(g, e, e + up1, h + up1, h);
                Vector3 m = (L(x + o * 0.03f, yA + 0.5f, zA) + L(x + o * 0.03f, yB + 0.5f, zB)) * 0.5f, d = L(x + o * 0.03f, yB, zB) - L(x + o * 0.03f, yA, zA); var c0 = new GameObject("balustrade").AddComponent<BoxCollider>(); c0.transform.SetParent(T, false); c0.transform.localPosition = m; c0.transform.localRotation = Quaternion.LookRotation(d); c0.size = new Vector3(0.08f, 1.15f, d.magnitude);
            }
        }
        Slope(LAND1, F, zf, yf + rise); Slope(zf, yf, zr, yf); Slope(zr, yf, zb, City.KERB + 0.02f); foreach (float px in new[] { a + 0.12f, b - 0.12f }) { k.Of(Kit.Steel, 0.4f); foreach (float pz in new[] { LAND0 + 0.15f, zf + 0.7f }) k.Rod(new Vector3(px, City.KERB, sz * pz), new Vector3(px, (pz < zf ? F : yf) - 0.3f, sz * pz), 0.08f, 8, false); }
        foreach (float pz in new[] { zf + 0.7f }) foreach (float px in new[] { a + 0.12f, b - 0.12f }) Box(px - 0.08f, City.KERB, sz * pz - 0.08f, px + 0.08f, yf - 0.3f, sz * pz + 0.08f);
        // walls round the landing: outside and at its far end
        k.Of(Pale, 0.15f); float xo2 = sx * X1; Bx(k, xo2 - 0.05f * sx, F, LAND0, xo2 + 0.05f * sx, F + 1.1f, LAND1, false); Bx(k, a, F, LAND0 - 0.05f, b, F + 1.1f, LAND0 + 0.05f, false); Box(xo2 - 0.05f, F, sz * LAND0, xo2 + 0.05f, F + 2.5f, sz * LAND1); Box(a, F, sz * LAND0 - 0.05f, b, F + 2.5f, sz * LAND0 + 0.05f); { float zz0 = Mathf.Min(sz * LAND0, sz * LAND1), zz1 = Mathf.Max(sz * LAND0, sz * LAND1); Vector3 A = new Vector3(xo2, F + 1.1f, zz0), B = new Vector3(xo2, F + 2.5f, zz0), C = new Vector3(xo2, F + 2.5f, zz1), D = new Vector3(xo2, F + 1.1f, zz1); Kit.Both(g, A, B, C, D); }
        k.Of(new Color(0.74f, 0.75f, 0.74f), 0.3f); Bx(k, sx * (BACK - 0.1f), F + 2.75f, LAND0 - 0.2f, sx * (X1 + 0.15f), F + 2.85f, LAND1 + 2.2f);   // a small roof over it
        var step = new Mesh { name = "steps" }; step.SetVertices(sv); step.SetTriangles(tris, 0); var mc = new GameObject("steps").AddComponent<MeshCollider>(); mc.transform.SetParent(T, false); mc.sharedMesh = step; mc.gameObject.isStatic = true;
        // the fare gate in the opening: two flaps between card readers
        k.Of(Kit.Grey, 0.6f); foreach (float gz in new[] { LAND0 + 0.10f, LAND1 - 0.10f }) { Bx(k, sx * (BACK - 0.45f), F, gz - 0.10f, sx * (BACK + 0.55f), F + 1.0f, gz + 0.10f); Box(sx * (BACK - 0.45f), F, sz * gz - 0.10f, sx * (BACK + 0.55f), F + 1.25f, sz * gz + 0.10f); } n.Of(new Color(0.12f, 0.45f, 0.25f), 0.7f); Bx(n, sx * (BACK + 0.28f), F + 1.0f, LAND1 - 0.17f, sx * (BACK + 0.48f), F + 1.03f, LAND1 - 0.03f); Bx(n, sx * (BACK - 0.38f), F + 1.0f, LAND1 - 0.17f, sx * (BACK - 0.18f), F + 1.03f, LAND1 - 0.03f);
        float mz = (LAND0 + LAND1) * 0.5f; for (int s = 0; s < 2; s++) { var h = new GameObject("flap").transform; h.SetParent(st.near.transform, false); float hz = s == 0 ? LAND0 + 0.20f : LAND1 - 0.20f; h.localPosition = new Vector3(sx * (BACK + 0.05f), F, sz * hz); var q = new Kit(); q.Of(new Color(0.75f, 0.12f, 0.10f), 0.8f); float w = 0.58f * (s == 0 ? 1f : -1f) * sz; q.Box(-0.02f, 0.25f, Mathf.Min(0f, w), 0.02f, 0.95f, Mathf.Max(0f, w)); q.Emit(h, "flap", null, false); if (s == 0) pf.flapA = h; else pf.flapB = h; }
        var bar = new GameObject("gate"); bar.transform.SetParent(T, false); var bc = bar.AddComponent<BoxCollider>(); bc.center = new Vector3(sx * (BACK + 0.05f), F + 0.62f, sz * mz); bc.size = new Vector3(0.12f, 1.25f, LAND1 - LAND0 - 0.4f); pf.bar = bc; pf.gate = st.Point(sx * (BACK + 0.05f), F, sz * mz);
        pf.top = st.Point(sx * 5.6f, F, sz * mz); pf.foot = st.Point(sx * (X0 + X1) * 0.5f, City.KERB, sz * (FOOT + 1.1f));
        // signs: over the gate, and at the foot of the stairs
        CityArt.Write(txt, "EXIT", CityArt.BLACK, new Vector3(sx * (BACK - 0.02f), F + 2.25f, sz * mz), new Vector3(0f, 0f, -sx), new Vector3(-sx, 0f, 0f), 0.16f, 1.1f, 1.0f); var pole = new Vector3(sx * (X1 + 0.02f), City.KERB, sz * (FOOT + 0.25f)); k.Of(Kit.Steel, 0.5f).Rod(pole, pole + Vector3.up * 3.2f, 0.045f, 8); Box(pole.x - 0.05f, City.KERB, pole.z - 0.05f, pole.x + 0.05f, 3.2f, pole.z + 0.05f);
        foreach (float e in new[] { -1f, 1f }) { CityArt.Write(txt, "MRT", CityArt.RED, pole + new Vector3(-sx * 0.55f, 3.02f, e * 0.05f), new Vector3(-e, 0f, 0f), new Vector3(0f, 0f, e), 0.30f, 1.0f, 0.95f); CityArt.Write(txt, st.name, CityArt.WHITE, pole + new Vector3(-sx * 0.55f, 2.68f, e * 0.05f), new Vector3(-e, 0f, 0f), new Vector3(0f, 0f, e), 0.15f, 1.0f, 0.95f); }
    }
    // a glass lift in the other block
    static void Lift(Platform pf, Station st, Kit k, GameKit.MB g, GameKit.MB txt, Boxer Box, float sx, float sz)
    {
        const float F = FLOOR, TOP = F + 2.75f; float a = Mathf.Min(sx * (BACK + 0.12f), sx * (OUT + 0.05f)), b = Mathf.Max(sx * (BACK + 0.12f), sx * (OUT + 0.05f)), z0 = Mathf.Min(-sz * LIFT0, -sz * LIFT1), z1 = Mathf.Max(-sz * LIFT0, -sz * LIFT1), mz = (z0 + z1) * 0.5f, xo = sx * (OUT + 0.05f);
        k.Of(Kit.Steel, 0.55f); foreach (float x in new[] { a, b }) foreach (float z in new[] { z0, z1 }) k.Box(x - 0.07f, City.KERB, z - 0.07f, x + 0.07f, TOP, z + 0.07f, false); for (float y = 2.6f; y < TOP; y += 2.77f) { k.Box(a, y - 0.05f, z0 - 0.05f, b, y + 0.05f, z0 + 0.05f); k.Box(a, y - 0.05f, z1 - 0.05f, b, y + 0.05f, z1 + 0.05f); k.Box(xo - 0.05f, y - 0.05f, z0, xo + 0.05f, y + 0.05f, z1); k.Box(-xo + a + b - 0.05f, y - 0.05f, z0, -xo + a + b + 0.05f, y + 0.05f, z1); } k.Box(a - 0.1f, TOP, z0 - 0.1f, b + 0.1f, TOP + 0.25f, z1 + 0.1f);
        foreach (float z in new[] { z0, z1 }) Kit.Both(g, new Vector3(a, City.KERB, z), new Vector3(a, TOP, z), new Vector3(b, TOP, z), new Vector3(b, City.KERB, z)); Kit.Both(g, new Vector3(xo, 2.6f, z0), new Vector3(xo, TOP, z0), new Vector3(xo, TOP, z1), new Vector3(xo, 2.6f, z1));
        k.Of(new Color(0.72f, 0.74f, 0.75f), 0.72f); { float x = xo, y = City.KERB; k.Box(x - 0.03f, y, mz - 0.62f, x + 0.03f, y + 2.1f, mz - 0.006f); k.Box(x - 0.03f, y, mz + 0.006f, x + 0.03f, y + 2.1f, mz + 0.62f); }   // the doors to the street, shut: the lift is above
        foreach (float y in new[] { City.KERB, F }) { float x = y < 1f ? xo : sx * (BACK + 0.07f); k.Of(Kit.Grey, 0.5f).Box(x - 0.05f, y + 2.1f, mz - 0.72f, x + 0.05f, y + 2.35f, mz + 0.72f); }
        for (int h = 0; h < 2; h++) { var leaf = new GameObject("lift door").transform; leaf.SetParent(st.near.transform, false); var q = new Kit(); float x = sx * (BACK + 0.062f); q.Of(new Color(0.72f, 0.74f, 0.75f), 0.72f).Box(x - 0.026f, F, h == 0 ? mz - 0.64f : mz + 0.004f, x + 0.026f, F + 2.1f, h == 0 ? mz - 0.004f : mz + 0.64f); q.Emit(leaf, "lift leaf", null, false); if (h == 0) pf.liftA = leaf; else pf.liftB = leaf; }
        k.Of(Kit.Grey, 0.35f).Box(a, F - 0.12f, z0, b, F - 0.004f, z1); k.Of(new Color(0.60f, 0.62f, 0.63f), 0.5f).Box(xo - 0.06f, F, z0 + 0.07f, xo - 0.03f, F + 1.05f, z1 - 0.07f);   // the cabin, waiting at the top
        Box(a, City.KERB, z0, b, TOP, z1); pf.liftDown = st.Point(sx * (OUT + 0.75f), City.KERB, mz); pf.liftUp = st.Point(sx * (BACK - 0.8f), F, mz); CityArt.Write(txt, "LIFT", CityArt.BLUE, new Vector3(xo + sx * 0.056f, City.KERB + 2.225f, mz), new Vector3(0f, 0f, sx), new Vector3(sx, 0f, 0f), 0.14f, 1.0f, 0.8f); CityArt.Write(txt, "LIFT", CityArt.BLUE, new Vector3(sx * (BACK + 0.014f), F + 2.225f, mz), new Vector3(0f, 0f, -sx), new Vector3(-sx, 0f, 0f), 0.14f, 1.0f, 0.8f);
    }
}
