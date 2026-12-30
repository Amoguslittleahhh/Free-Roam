using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// The ten arenas of the shooting match. Each is put up far away from the city when a match begins and taken down afterwards: one mesh for everything painted, plain boxes to stand on and hide behind, and a net of walkable ground for the bots.
// x runs across, z from the blue base (minus) to the red one (plus). What Two builds stands a second time turned by half a circle, so that both sides have the same chances.
public class ArenaMap
{
    public string name, note; public float hour, hx, hz; public System.Action<ArenaMap> plan; public bool open; public bool Vast => hz > 45f;   // Vast: so large that one runs between fights and comes back nearer to them; open: long lines of sight; hx, hz: half the size
    public Transform root; public readonly List<Vector3> blue = new List<Vector3>(), red = new List<Vector3>(), points = new List<Vector3>(); public Vector3 blueFlag, redFlag; public float fall = -8f;
    public readonly List<Rect> plan2 = new List<Rect>();   // what stands higher than the hip, for the little map

    public static readonly Vector3 O = new Vector3(0f, 0f, 5200f);   // where the arenas stand
    static ArenaMap M(string n, string note, float hx, float hz, float hour, System.Action<ArenaMap> plan, bool open = false) => new ArenaMap { name = n, note = note, hx = hx, hz = hz, hour = hour, plan = plan, open = open };
    public static readonly ArenaMap[] All =
    {
        M("Plain Yard", "Flat ground, a few walls. Nothing but aim and movement.", 17f, 24f, 10f, Plain),
        M("Container Port", "Very large. More than twenty stacks a side round a gantry crane; they stand differently in every match.", 46f, 66f, 9f, Port),
        M("Void Deck", "Under a block of flats: pillars, stone tables and the lift lobby in the middle.", 22f, 30f, 11f, Deck),
        M("Three Lanes", "Long lane, short lane and a middle that may be open or shut today.", 26f, 36f, 14f, Lanes),
        M("Warehouse", "Large. Long aisles between high shelves, and two galleries one can shoot down from.", 36f, 50f, 10.5f, Store),
        M("Night Market", "Two rows of stalls under lanterns. Short sight, quick fights.", 21f, 28f, 19.02f, Market),
        M("Rooftops", "Three roofs joined by bridges. Mind the edge.", 20f, 36f, 17.2f, Roofs),
        M("Killhouse", "Small rooms and doorways. Every corner counts.", 13f, 19f, 12f, Rooms),
        M("Quarry", "Huge. Over 200 m from end to end, with terraces, dump trucks and four towers. Made for scopes.", 52f, 110f, 8.5f, Quarry, true),
        M("Shifting Ground", "Very large, and nobody has played it before: the walls are drawn anew for each match.", 38f, 56f, 16f, Shifting),
    };

    // ---------- building ----------
    GameKit.MB paint; NavMeshDataInstance net; readonly List<Object> made = new List<Object>();   // made: meshes and the net, taken away with the arena
    readonly List<NavMeshBuildSource> src = new List<NavMeshBuildSource>(); readonly List<(Material m, GameKit.MB mb)> more = new List<(Material, GameKit.MB)>(); Transform solids; System.Random rnd = new System.Random(1);
    float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a); bool Coin(float p = 0.5f) => rnd.NextDouble() < p;
    static Color C(float r, float g, float b) => new Color(r, g, b);
    static readonly Color Wall = C(0.72f, 0.70f, 0.66f), Dark = C(0.16f, 0.17f, 0.18f), Steel = C(0.52f, 0.54f, 0.56f), Wood = C(0.52f, 0.37f, 0.22f), Pale = C(0.80f, 0.79f, 0.75f), Kerb = C(0.55f, 0.54f, 0.52f), Blue = C(0.16f, 0.36f, 0.66f), Red = C(0.66f, 0.18f, 0.14f), Sand = C(0.66f, 0.56f, 0.40f), Orange = C(0.86f, 0.44f, 0.12f), Green = C(0.24f, 0.42f, 0.30f), Yellow = C(0.86f, 0.68f, 0.14f);

    public void Build(Transform parent, int seed)
    {
        rnd = new System.Random(seed); root = new GameObject("Arena " + name).transform; root.SetParent(parent, false); root.position = O; solids = new GameObject("building").transform; solids.SetParent(root, false); solids.gameObject.isStatic = true; solids.gameObject.AddComponent<BulletSurface>().material = Ammo556.Mat.Concrete;
        paint = new GameKit.MB(); more.Clear(); src.Clear(); blue.Clear(); red.Clear(); points.Clear(); plan2.Clear(); fall = -8f; plan(this);
        Mesh Own(Mesh q) { made.Add(q); return q; } var g = GameKit.Render(root, "painted", Own(paint.ToMesh("arena")), CityArt.Paint(), true, true); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided; foreach (var (m, mb) in more) if (mb.Count > 0) GameKit.Render(root, "ground", Own(mb.ToMesh("arena ground")), m, false, true); Physics.SyncTransforms(); Net();
    }
    public void Clear() { if (net.valid) net.Remove(); foreach (var o in made) if (o) Object.Destroy(o); made.Clear(); if (root) Object.Destroy(root.gameObject); root = null; paint = null; more.Clear(); src.Clear(); }

    void Net()
    {
        var s = NavMesh.GetSettingsByID(0); s.agentRadius = 0.36f; s.agentHeight = 1.9f; s.agentClimb = 0.3f; s.agentSlope = 42f; s.minRegionArea = 6f; s.overrideVoxelSize = true; s.voxelSize = Vast ? 0.16f : 0.12f; float grid = Vast ? 5.2f : 3.6f;
        var data = NavMeshBuilder.BuildNavMeshData(s, src, new Bounds(O + Vector3.up * 4f, new Vector3(hx * 2f + 4f, 30f, hz * 2f + 4f)), Vector3.zero, Quaternion.identity); net = NavMesh.AddNavMeshData(data); made.Add(data);
        // places worth going to: spread over what can be reached from the blue base (the tops of crates cannot)
        var path = new NavMeshPath(); Vector3 from = Ground(blue[0]);
        for (float z = -hz + 2f; z < hz - 1f; z += grid) for (float x = -hx + 2f; x < hx - 1f; x += grid) foreach (float y in new[] { 0.2f, 3.2f })
                    if (NavMesh.SamplePosition(O + new Vector3(x + R(-1f, 1f), y, z + R(-1f, 1f)), out var h, 1.2f, NavMesh.AllAreas) && !points.Exists(q => (q - h.position).sqrMagnitude < 4f) && NavMesh.CalculatePath(from, h.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete) points.Add(h.position);
        for (int i = 0; i < blue.Count; i++) blue[i] = Ground(blue[i]); for (int i = 0; i < red.Count; i++) red[i] = Ground(red[i]); blueFlag = Ground(blueFlag); redFlag = Ground(redFlag);
    }
    public static Vector3 Ground(Vector3 p) => !NavMesh.SamplePosition(p, out var h, 3f, NavMesh.AllAreas) ? p : Physics.Raycast(h.position + Vector3.up * 0.4f, Vector3.down, out var g, 0.8f, 1 << 0, QueryTriggerInteraction.Ignore) ? g.point : h.position;

    // the nearest place that can surely be reached
    public Vector3 Near(Vector3 p) { Vector3 b = p; float bd = 1e9f; foreach (var q in points) { float d = (q - p).sqrMagnitude; if (d < bd) { bd = d; b = q; } } return b; }

    static void Tint(GameKit.MB q, int from, Color k, float gloss) { var u = CityArt.Code(k, gloss); for (int i = from; i < q.uv.Count; i++) q.uv[i] = u; }
    void Draw(Color k, Vector3 lo, Vector3 hi, float gloss = 0f, Matrix4x4? m = null, bool under = true) { int n = paint.uv.Count; paint.Box(lo, hi, 1f, 1f, true, under, 0f, m); Tint(paint, n, k, gloss); }
    void Rod(Color k, Vector3 a, Vector3 b, float r, float gloss = 0.3f, int seg = 8) { int n = paint.uv.Count; paint.Cylinder(a, b, r, r, seg); Tint(paint, n, k, gloss); }
    BoxCollider Hard(Vector3 lo, Vector3 hi, Quaternion? q = null, Vector3 at = default)
    {
        BoxCollider b; if (q == null) { b = solids.gameObject.AddComponent<BoxCollider>(); b.center = (lo + hi) * 0.5f + at; }
        else { var g = new GameObject("building"); g.isStatic = true; g.transform.SetParent(root, false); g.transform.localPosition = at; g.transform.localRotation = q.Value; g.AddComponent<BulletSurface>().material = Ammo556.Mat.Concrete; b = g.AddComponent<BoxCollider>(); b.center = (lo + hi) * 0.5f; }
        b.size = hi - lo; src.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = b.size, transform = Matrix4x4.TRS(O + (q == null ? b.center : at + q.Value * b.center), q ?? Quaternion.identity, Vector3.one), area = 0 });
        // a block is hollow to the net of walkable ground: its inside is ruled out, or people find a room in there
        if (q == null && b.size.y > 1.2f && Mathf.Min(b.size.x, b.size.z) > 0.8f) src.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, size = new Vector3(b.size.x - 0.1f, b.size.y - 0.2f, b.size.z - 0.1f), transform = Matrix4x4.Translate(O + b.center + Vector3.down * 0.2f), area = 1 });
        if (q == null && hi.y + at.y > 1.1f && lo.y + at.y < 1.2f) plan2.Add(Rect.MinMaxRect(lo.x + at.x, lo.z + at.z, hi.x + at.x, hi.z + at.z)); return b;
    }
    // something solid and painted. cap: a lighter edge on top of a wall, as poured concrete and blockwork have
    void Box(Color k, float x0, float y0, float z0, float x1, float y1, float z1, float gloss = 0f) { var lo = new Vector3(Mathf.Min(x0, x1), y0, Mathf.Min(z0, z1)); var hi = new Vector3(Mathf.Max(x0, x1), y1, Mathf.Max(z0, z1)); Draw(k, lo, hi, gloss); Hard(lo, hi); }
    void Both(System.Action<float> f) { f(1f); f(-1f); }
    void Two(Color k, float x0, float y0, float z0, float x1, float y1, float z1, float gloss = 0f) => Both(s => Box(k, x0 * s, y0, z0 * s, x1 * s, y1, z1 * s, gloss));
    void Floor(string set, int mode, Color tint, float tile, float y = 0f, float hx2 = 0f, float hz2 = 0f)
    {
        float X = hx2 > 0f ? hx2 : hx, Z = hz2 > 0f ? hz2 : hz; var m = CityArt.Ground(set, mode, tint, tile, GameKit.Mat(tint, 0.1f, key: "arena" + set)); var mb = new GameKit.MB(); mb.Flat(-X, -Z, X, Z, y, tile); more.Add((m, mb)); Hard(new Vector3(-X, y - 1f, -Z), new Vector3(X, y, Z)); plan2.Clear();
    }
    void Fence(Color k, float h = 4.5f, float t = 0.4f)
    {   // the wall round the arena, with piers
        Box(k, -hx - t, 0f, -hz - t, hx + t, h, -hz); Box(k, -hx - t, 0f, hz, hx + t, h, hz + t); Box(k, -hx - t, 0f, -hz, -hx, h, hz); Box(k, hx, 0f, -hz, hx + t, h, hz);
        for (float z = -hz; z <= hz + 0.1f; z += 6f) foreach (float s in new[] { -1f, 1f }) { Draw(k * 0.86f, new Vector3(s * hx - 0.16f, 0f, z - 0.3f), new Vector3(s * hx + 0.16f, h + 0.12f, z + 0.3f)); } for (float x = -hx; x <= hx + 0.1f; x += 6f) foreach (float s in new[] { -1f, 1f }) Draw(k * 0.86f, new Vector3(x - 0.3f, 0f, s * hz - 0.16f), new Vector3(x + 0.3f, h + 0.12f, s * hz + 0.16f));
        foreach (float s in new[] { -1f, 1f }) { Draw(Kerb, new Vector3(-hx, h, s * hz - 0.28f), new Vector3(hx, h + 0.12f, s * hz + 0.28f)); Draw(Kerb, new Vector3(s * hx - 0.28f, h, -hz), new Vector3(s * hx + 0.28f, h + 0.12f, hz)); }
    }
    // a wall with a lighter coping
    void WallTo(Color k, float x0, float z0, float x1, float z1, float h = 3f, float t = 0.3f) { bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float a = t * 0.5f; Box(k, x0 - (alongX ? 0f : a), 0f, z0 - (alongX ? a : 0f), x1 + (alongX ? 0f : a), h, z1 + (alongX ? a : 0f)); Draw(Kerb, new Vector3(Mathf.Min(x0, x1) - (alongX ? 0f : a + 0.05f), h, Mathf.Min(z0, z1) - (alongX ? a + 0.05f : 0f)), new Vector3(Mathf.Max(x0, x1) + (alongX ? 0f : a + 0.05f), h + 0.07f, Mathf.Max(z0, z1) + (alongX ? a + 0.05f : 0f))); }
    void Face(Color k, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { var u = CityArt.Code(k, 0f); paint.Quad(a, b, c, d, Vector3.Cross(b - a, c - a).normalized, u, u, u, u); }
    // a concrete barrier as on building sites: broad foot, narrow top, 0.95 m high
    void Barrier(float x, float z, bool alongX, float len = 2.6f)
    {
        float l = len * 0.5f; var p = new[] { new Vector2(0.30f, 0f), new Vector2(0.30f, 0.09f), new Vector2(0.16f, 0.34f), new Vector2(0.10f, 0.60f), new Vector2(0.092f, 0.78f), new Vector2(0.085f, 0.92f), new Vector2(0.06f, 0.95f) }; Vector3 V(float a, float y, float o) => alongX ? new Vector3(x + a, y, z + o) : new Vector3(x + o, y, z - a);
        for (int i = 0; i < p.Length - 1; i++) foreach (float e in new[] { -1f, 1f }) { Color k = i == 3 ? Yellow : i == 0 ? Kerb : Pale; Vector3 a = V(-l * e, p[i].y, -p[i].x * e), b = V(-l * e, p[i + 1].y, -p[i + 1].x * e), c = V(l * e, p[i + 1].y, -p[i + 1].x * e), d = V(l * e, p[i].y, -p[i].x * e); Face(k, a, b, c, d); Face(i == 3 ? Yellow * 0.95f : Pale * 0.94f, V(l * e, p[i].y, -p[i].x * e), V(l * e, p[i + 1].y, -p[i + 1].x * e), V(l * e, p[i + 1].y, p[i + 1].x * e), V(l * e, p[i].y, p[i].x * e)); }
        Face(Pale, V(-l, 0.95f, -0.06f), V(-l, 0.95f, 0.06f), V(l, 0.95f, 0.06f), V(l, 0.95f, -0.06f)); Hard(new Vector3(x - (alongX ? l : 0.26f), 0f, z - (alongX ? 0.26f : l)), new Vector3(x + (alongX ? l : 0.26f), 0.95f, z + (alongX ? 0.26f : l)));
    }
    // a wooden crate: boards inside a frame
    void Crate(float x, float z, float s = 1.2f, float y = 0f, Color? tint = null)
    {
        Color k = tint ?? Wood; float h = s * 0.5f, t = s * 0.08f; float q0 = h - t * 0.45f; Draw(k * 0.92f, new Vector3(x - q0, y + h - q0, z - q0), new Vector3(x + q0, y + h + q0, z + q0)); Color f = k * 1.15f;
        foreach (float a in new[] { -1f, 1f }) foreach (float b in new[] { -1f, 1f }) { Vector3 q(float px, float py, float pz) => new Vector3(x + px, y + h + py, z + pz); void E(Vector3 c, Vector3 r) => Draw(f, c - r, c + r); float e = h - t * 0.5f, w = t * 0.62f; E(q(a * e, 0f, b * e), new Vector3(w, h, w)); E(q(0f, a * e, b * e), new Vector3(h, w, w)); E(q(a * e, b * e, 0f), new Vector3(w, w, h)); }
        for (int i = 1; i < 4; i++) { float o = -h + s * i / 4f; foreach (float a in new[] { -1f, 1f }) { Draw(k * 0.6f, new Vector3(x + o - 0.012f, y + t, z + a * q0 - 0.004f), new Vector3(x + o + 0.012f, y + s - t, z + a * q0 + 0.004f)); Draw(k * 0.6f, new Vector3(x + a * q0 - 0.004f, y + t, z + o - 0.012f), new Vector3(x + a * q0 + 0.004f, y + s - t, z + o + 0.012f)); } }
        Hard(new Vector3(x - h, y, z - h), new Vector3(x + h, y + s, z + h));
    }
    void Drum(float x, float z, Color k) { Rod(k, new Vector3(x, 0f, z), new Vector3(x, 0.9f, z), 0.29f, 0.45f, 14); foreach (float y in new[] { 0.03f, 0.3f, 0.6f, 0.87f }) Rod(k * 0.8f, new Vector3(x, y - 0.02f, z), new Vector3(x, y + 0.02f, z), 0.305f, 0.5f, 14); Hard(new Vector3(x - 0.27f, 0f, z - 0.27f), new Vector3(x + 0.27f, 0.9f, z + 0.27f)); }
    // a shipping container, 6.06 x 2.44 x 2.59 m: corrugated sides, corner posts, doors with rods at one end
    void Container(float x, float z, bool alongX, Color k, float y = 0f, bool open = false)
    {
        const float L = 3.03f, W = 1.22f, H = 2.59f; var m = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0f, alongX ? 90f : 0f, 0f), Vector3.one); void D(Color c, float x0, float y0, float z0, float x1, float y1, float z1, float g = 0.25f) => Draw(c, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), g, m);
        Color post = k * 0.75f; if (open) { D(k, -W + 0.05f, 0.05f, -L, -W + 0.12f, H - 0.05f, L); D(k, W - 0.12f, 0.05f, -L, W - 0.05f, H - 0.05f, L); D(k * 0.9f, -W + 0.05f, H - 0.12f, -L, W - 0.05f, H - 0.03f, L); D(Wood * 0.7f, -W + 0.05f, 0f, -L, W - 0.05f, 0.06f, L, 0f); } else D(k, -W + 0.06f, 0.06f, -L + 0.06f, W - 0.06f, H - 0.04f, L - 0.06f);
        for (float a = -L + 0.3f; a < L - 0.2f; a += 0.36f) foreach (float s in new[] { -1f, 1f }) D(k * 1.06f, s > 0f ? W - 0.06f : -W, 0.14f, a, s > 0f ? W : -W + 0.06f, H - 0.14f, a + 0.18f);
        foreach (float a in new[] { -1f, 1f }) foreach (float b in new[] { -1f, 1f }) { D(post, a * (W - 0.05f) - 0.05f, 0f, b * (L - 0.06f) - 0.06f, a * (W - 0.05f) + 0.05f, H, b * (L - 0.06f) + 0.06f); foreach (float yy in new[] { 0f, H - 0.12f }) D(Steel * 0.7f, a * (W - 0.08f) - 0.085f, yy, b * (L - 0.09f) - 0.095f, a * (W - 0.08f) + 0.085f, yy + 0.12f, b * (L - 0.09f) + 0.095f); }
        foreach (float a in new[] { -1f, 1f }) { D(post, a * (W - 0.05f) - 0.05f, 0f, -L, a * (W - 0.05f) + 0.05f, 0.14f, L); D(post, a * (W - 0.05f) - 0.05f, H - 0.1f, -L, a * (W - 0.05f) + 0.05f, H, L); if (!open) foreach (float r in new[] { 0.3f, 0.75f }) { D(Steel, a * r - 0.025f, 0.12f, L - 0.05f, a * r + 0.025f, H - 0.12f, L + 0.03f, 0.5f); D(Steel, a * r - 0.12f, 1.0f, L, a * r + 0.12f, 1.05f, L + 0.05f, 0.5f); } }
        void S(float x0, float y0, float z0, float x1, float y1, float z1) { if (alongX) Hard(new Vector3(x + z0, y + y0, z + x0), new Vector3(x + z1, y + y1, z + x1)); else Hard(new Vector3(x + x0, y + y0, z + z0), new Vector3(x + x1, y + y1, z + z1)); }
        if (!open) S(-W, 0f, -L, W, H, L); else { S(-W, 0f, -L, -W + 0.12f, H, L); S(W - 0.12f, 0f, -L, W, H, L); S(-W, H - 0.12f, -L, W, H, L); }
    }
    // a ramp from a to b (middle of its lower and upper edge), w wide, with a low kerb on both sides
    void Ramp(Color k, Vector3 a, Vector3 b, float w, bool planks = true)
    {
        Vector3 d = b - a; Quaternion q = Quaternion.LookRotation(d.normalized); float l = d.magnitude; Vector3 at = (a + b) * 0.5f, lo = new Vector3(-w * 0.5f, -0.2f, -l * 0.5f - 0.1f), hi = new Vector3(w * 0.5f, 0f, l * 0.5f + 0.1f); var m = Matrix4x4.TRS(at, q, Vector3.one); Draw(k, lo, hi, 0f, m); Hard(lo, hi, q, at); if (!planks) return;
        foreach (float s in new[] { -1f, 1f }) Draw(k * 0.7f, new Vector3(s * w * 0.5f - 0.05f, -0.2f, lo.z), new Vector3(s * w * 0.5f + 0.05f, 0.1f, hi.z), 0f, m); for (float z = lo.z + 0.4f; z < hi.z; z += 0.6f) Draw(k * 0.82f, new Vector3(-w * 0.5f, 0f, z), new Vector3(w * 0.5f, 0.012f, z + 0.06f), 0f, m, false);
    }
    void Rail(float x0, float z0, float x1, float z1, float y) { Vector3 a = new Vector3(x0, y, z0), b = new Vector3(x1, y, z1); int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 1.5f)); for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); Rod(Steel, p, p + Vector3.up * 1.05f, 0.025f, 0.5f, 6); } foreach (float h in new[] { 0.55f, 1.05f }) Rod(Steel, a + Vector3.up * h, b + Vector3.up * h, 0.025f, 0.5f, 6); }
    void Bags(float x, float z, bool alongX, float len = 2.4f) { int n = Mathf.RoundToInt(len / 0.6f); for (int r = 0; r < 4; r++) for (int i = 0; i < n; i++) { float a = -len * 0.5f + (i + 0.5f + (r % 2) * 0.35f - 0.17f) * 0.6f, y = r * 0.23f; Vector3 h = alongX ? new Vector3(0.29f, 0.12f, 0.2f) : new Vector3(0.2f, 0.12f, 0.29f), c = new Vector3(x + (alongX ? a : 0f), y + 0.12f, z + (alongX ? 0f : a)); Draw(Sand * (0.86f + 0.05f * ((i * 3 + r * 5) % 5)), c - h, c + h); Draw(Sand * 0.8f, c - h * 0.86f + Vector3.up * 0.02f, c + h * 0.86f + Vector3.up * 0.02f); } float l = len * 0.5f + 0.1f; Hard(new Vector3(x - (alongX ? l : 0.22f), 0f, z - (alongX ? 0.22f : l)), new Vector3(x + (alongX ? l : 0.22f), 0.94f, z + (alongX ? 0.22f : l))); }
    void Lantern(float x, float y, float z, Color k, bool lit) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(g.GetComponent<Collider>()); g.transform.SetParent(root, false); g.transform.localPosition = new Vector3(x, y, z); g.transform.localScale = new Vector3(0.34f, 0.28f, 0.34f); g.GetComponent<MeshRenderer>().sharedMaterial = Glow(k); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (lit) Light(x, y - 0.2f, z, Color.Lerp(k, Color.white, 0.35f), 13f, 6f); }
    readonly Dictionary<Color, Material> glows = new Dictionary<Color, Material>(); Material Glow(Color k) { if (!glows.TryGetValue(k, out var m) || !m) { glows[k] = m = GameKit.Glow(k * 0.5f, k * 0.30f); } return m; }
    void Light(float x, float y, float z, Color k, float range, float power) { var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = new Vector3(x, y, z); l.type = LightType.Point; l.range = range; l.intensity = power; l.color = k; l.shadows = LightShadows.None; }
    // the two bases: a painted floor, places to come back to, the flag's stand
    void Bases(float z, float w, float flagZ, float y = 0f)
    {
        for (int i = 0; i < 8; i++) { float x = (i % 4 - 1.5f) * w / 4f, q = z + (i / 4) * 2f; blue.Add(O + new Vector3(x, y, -q)); red.Add(O + new Vector3(-x, y, q)); } blueFlag = O + new Vector3(0f, y, -flagZ); redFlag = O + new Vector3(0f, y, flagZ);
        Draw(Blue, new Vector3(-w * 0.5f, y + 0.004f, -z - 2.8f), new Vector3(w * 0.5f, y + 0.012f, -z - 2.6f), 0.2f); Draw(Red, new Vector3(-w * 0.5f, y + 0.004f, z + 2.6f), new Vector3(w * 0.5f, y + 0.012f, z + 2.8f), 0.2f); if (Arena.Set != null && Arena.Mode != ArenaMode.Flag) return; Draw(Blue, new Vector3(-1.1f, y + 0.004f, -flagZ - 1.1f), new Vector3(1.1f, y + 0.014f, -flagZ + 1.1f), 0.2f); Draw(Red, new Vector3(-1.1f, y + 0.004f, flagZ - 1.1f), new Vector3(1.1f, y + 0.014f, flagZ + 1.1f), 0.2f);
    }

    // ---------- 1 ----------
    static void Plain(ArenaMap a)
    {
        a.Floor("Concrete", 3, C(0.70f, 0.70f, 0.69f), 3f); a.Fence(Wall); a.Bases(20f, 18f, 17.5f); a.WallTo(Pale, -3f, 0f, 3f, 0f, 2.4f, 0.4f);
        a.Both(s => { a.WallTo(Pale, s * 8f, s * 5f, s * 13f, s * 5f, 2.4f, 0.4f); a.WallTo(Pale, s * -10f, s * 6f, s * -10f, s * 11f, 2.4f, 0.4f); a.Barrier(s * 4f, s * 9f, true); a.Barrier(s * -4f, s * 6f, true); a.Barrier(s * 12f, s * 13f, false); a.Crate(s * 0f, s * 13f, 1.3f); a.Crate(s * 14.5f, s * 0.5f, 1.3f); a.Drum(s * -14f, s * 3f, Blue); });
    }
    // ---------- 2 ----------
    static readonly Color[] tins = { C(0.62f, 0.22f, 0.14f), C(0.15f, 0.34f, 0.50f), C(0.22f, 0.42f, 0.30f), C(0.70f, 0.52f, 0.18f), C(0.56f, 0.57f, 0.55f), C(0.36f, 0.24f, 0.40f) };
    static void Port(ArenaMap a)
    {
        a.Floor("Asphalt", 0, C(0.60f, 0.60f, 0.61f), 3f); a.Fence(C(0.56f, 0.58f, 0.60f), 5f); a.Bases(60f, 30f, 55f); Color T() => tins[a.rnd.Next(tins.Length)]; foreach (float x in new[] { -29f, -14.5f, 14.5f, 29f }) a.Draw(Yellow * 0.8f, new Vector3(x - 0.07f, 0.004f, -51f), new Vector3(x + 0.07f, 0.010f, 51f), 0.1f, null, false);
        // six lanes of four stacks on each side; which kind of stack stands where is drawn anew
        for (int i = 0; i < 6; i++) for (int j = 0; j < 4; j++) { if (i == 0 && j == 3) continue; int kind = a.rnd.Next(6); float x = (i - 2.5f) * 14.5f + a.R(-0.4f, 0.4f), z = 12.8f + j * 11.5f; a.Both(s => Stack(a, x * s, z * s, s, kind, T)); }
        a.Both(s =>
        {
            foreach (float x in new[] { -29f, 29f }) { a.Rod(Steel, new Vector3(x, 0f, s * 18.5f), new Vector3(x, 13f, s * 18.5f), 0.16f, 0.4f, 10); a.Hard(new Vector3(x - 0.3f, 0f, s * 18.5f - 0.3f), new Vector3(x + 0.3f, 1.05f, s * 18.5f + 0.3f)); a.Draw(Pale, new Vector3(x - 0.3f, 0f, s * 18.5f - 0.3f), new Vector3(x + 0.3f, 1.05f, s * 18.5f + 0.3f)); a.Draw(Dark, new Vector3(x - 1.1f, 12.8f, s * 18.5f - 0.35f), new Vector3(x + 1.1f, 13.1f, s * 18.5f + 0.35f), 0.4f); }
            // a deck of concrete in the corner, to look down the lanes from
            a.Box(Pale, s * -44f, 0f, s * 45f, s * -38f, 2.6f, s * 51f); a.Ramp(Pale * 0.9f, new Vector3(s * -41f, 0f, s * 58f), new Vector3(s * -41f, 2.6f, s * 51f), 2.6f); a.Bags2(s * -41f, 2.6f, s * 45.4f, 4.4f); a.Barrier(s * 5f, s * 53.6f, true); a.Barrier(s * -5f, s * 53.6f, true);
            Trailer(a, s * 27f, s * 1.5f, T()); a.Crate(s * 20f, s * -2.5f, 1.4f); a.Crate(s * 20f, s * -4f, 1.2f); a.Barrier(s * 38f, s * 3f, false); a.Drum(s * 34f, s * -4f, Blue); a.Drum(s * 34.7f, s * -3.6f, Orange); a.Crate(s * 7f, s * 5.6f, 1.3f);
            // the crane: four legs on wheels
            foreach (float x in new[] { -13f, 13f }) { a.Box(Orange, x - 0.45f, 1.1f, s * 6.5f - 0.45f, x + 0.45f, 10.5f, s * 6.5f + 0.45f, 0.3f); a.Box(Dark, x - 0.6f, 0f, s * 6.5f - 1.3f, x + 0.6f, 1.1f, s * 6.5f + 1.3f, 0.3f); a.Rod(Yellow, new Vector3(x, 1.1f, s * 7.6f), new Vector3(x, 1.5f, s * 7.6f), 0.1f, 0.4f); }
            a.Draw(Orange, new Vector3(-22f, 10.5f, s * 6.5f - 0.5f), new Vector3(22f, 11.9f, s * 6.5f + 0.5f), 0.3f); a.Draw(Orange * 0.9f, new Vector3(s * 21f - 0.4f, 10.7f, -6.5f), new Vector3(s * 21f + 0.4f, 11.6f, 6.5f), 0.3f); a.Rod(Dark, new Vector3(-22f, 12.9f, s * 6.5f), new Vector3(22f, 12.9f, s * 6.5f), 0.03f, 0.3f, 6);
        });
        // what hangs from it, and what stands below
        float hook = a.R(-9f, 9f); a.Draw(Yellow, new Vector3(hook - 2f, 10.9f, -7.4f), new Vector3(hook + 2f, 12.6f, 7.4f), 0.3f); a.Draw(C(0.16f, 0.20f, 0.24f), new Vector3(hook + 2f, 9.4f, -1f), new Vector3(hook + 3.8f, 11.4f, 1f), 0.6f); foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -2.6f, 2.6f }) a.Rod(Dark, new Vector3(hook + x, 8.6f, z), new Vector3(hook + x * 0.6f, 10.9f, z * 0.4f), 0.025f, 0.3f, 5); a.Container(hook, 0f, false, T(), 6f);
        bool cross = a.Coin(); a.Container(0f, 0f, cross, T()); if (a.Coin()) a.Container(0f, 0f, cross, T(), 2.6f);
    }
    // one stack of the port; s: the side it stands on, so that both halves are the same place turned round
    static void Stack(ArenaMap a, float x, float z, float s, int kind, System.Func<Color> T)
    {
        void P(float dx, float dz, bool along, float y = 0f, bool open = false) => a.Container(x + s * dx, z + s * dz, along, T(), y, open); void B(float dx, float dz, float size) => a.Crate(x + s * dx, z + s * dz, size); switch (kind)
        {
            case 0: P(-1.25f, 0f, false); P(1.25f, 0f, false); P(-1.25f, 0f, false, 2.6f); B(3.3f, -1.6f, 1.3f); break;
            case 1: P(-3.1f, -1.25f, true); P(3.1f, -1.25f, true); P(3.1f, 1.25f, true); P(3.1f, -1.25f, true, 2.6f); break;
            case 2: P(-1.5f, 0f, false, 0f, true); P(2.85f, -1.8f, true); a.Barrier(x - s * 4.6f, z + s * 2f, true); break;
            case 3: P(-1.25f, 0f, false); P(1.25f, 0f, false); P(-1.25f, 0f, false, 2.6f); P(1.25f, 0f, false, 2.6f); P(1.25f, 0f, false, 5.2f); a.Drum(x + s * 3.2f, z + s * 2f, Blue); a.Drum(x + s * 3.8f, z + s * 1.6f, Red); break;
            case 4: P(0f, 0f, true); B(-4.3f, 0.9f, 1.3f); B(-4.3f, -0.5f, 1.2f); B(-4.3f, 0.9f, 1f); a.Barrier(x + s * 5f, z + s * 2f, false); break;
            default: P(-3.4f, 2f, false); P(3.4f, -2f, false); P(3.4f, -2f, false, 2.6f); a.Bags(x, z, true, 3f); break;
        }
    }
    // a flat trailer with a container on it, standing along z; one can shoot, but not walk, below
    static void Trailer(ArenaMap a, float x, float z, Color k) { a.Box(Dark, x - 1.2f, 0.75f, z - 6f, x + 1.2f, 1.1f, z + 6f, 0.3f); a.Container(x, z - 2.4f, false, k, 1.1f); foreach (float s in new[] { -1f, 1f }) { foreach (float q in new[] { -5f, -3.8f, 4.6f }) { a.Rod(Dark * 0.7f, new Vector3(x + s * 0.75f, 0.5f, z + q), new Vector3(x + s * 1.18f, 0.5f, z + q), 0.5f, 0.1f, 16); a.Rod(Steel, new Vector3(x + s * 1.18f, 0.5f, z + q), new Vector3(x + s * 1.2f, 0.5f, z + q), 0.24f, 0.4f, 12); } } }
    // a dump truck, 8.4 m long, nose towards +z or -z
    static void Truck(ArenaMap a, float x, float z, float s, Color k)
    {
        a.Box(Dark, x - 1.1f, 0.45f, z - 4f, x + 1.1f, 1.25f, z + 4f, 0.3f); a.Box(k, x - 1.35f, 1.25f, z - s * 4.2f, x + 1.35f, 2.9f, z + s * 1.3f, 0.3f); a.Draw(Sand * 0.9f, new Vector3(x - 1.2f, 2.9f, z + Mathf.Min(-s * 3.9f, s * 1f)), new Vector3(x + 1.2f, 3.15f, z + Mathf.Max(-s * 3.9f, s * 1f))); for (int i = 0; i < 5; i++) { float q = z + s * (-3.8f + i * 1.2f); a.Draw(k * 0.85f, new Vector3(x - 1.42f, 1.25f, q - 0.08f), new Vector3(x + 1.42f, 2.95f, q + 0.08f), 0.3f); }
        a.Box(k * 0.95f, x - 1.25f, 0.9f, z + s * 1.7f, x + 1.25f, 3.0f, z + s * 4.0f, 0.4f); a.Draw(C(0.14f, 0.18f, 0.22f), new Vector3(x - 1.1f, 1.95f, z + s * 4.0f - 0.03f), new Vector3(x + 1.1f, 2.8f, z + s * 4.0f + 0.03f), 0.85f); a.Draw(C(0.14f, 0.18f, 0.22f), new Vector3(x - 1.28f, 1.95f, z + s * 2.9f - 0.6f), new Vector3(x + 1.28f, 2.7f, z + s * 2.9f + 0.6f), 0.85f);
        foreach (float e in new[] { -1f, 1f }) foreach (float q in new[] { -3f, -1.6f, 2.8f }) { a.Rod(Dark * 0.7f, new Vector3(x + e * 0.85f, 0.6f, z + s * q), new Vector3(x + e * 1.38f, 0.6f, z + s * q), 0.6f, 0.1f, 16); a.Rod(Yellow * 0.8f, new Vector3(x + e * 1.38f, 0.6f, z + s * q), new Vector3(x + e * 1.40f, 0.6f, z + s * q), 0.28f, 0.4f, 12); }
    }
    // ---------- 3 ----------
    static void Deck(ArenaMap a)
    {
        a.Floor("Paving", 1, C(0.80f, 0.80f, 0.82f), 2.4f); a.Fence(C(0.82f, 0.80f, 0.74f), 3.2f); a.Bases(26f, 24f, 23f); Color band = C(0.20f, 0.42f, 0.36f), cream = C(0.86f, 0.84f, 0.76f);
        for (int i = -3; i <= 3; i++) foreach (float z in new[] { -13f, -6.5f, 6.5f, 13f }) { float x = i * 5.6f; a.Box(i % 3 == 0 ? band : cream, x - 0.3f, 0f, z - 0.45f, x + 0.3f, 3.6f, z + 0.45f); }
        // the flats above: two slabs with a light well between them
        foreach (float s in new[] { -1f, 1f }) { a.Draw(cream, new Vector3(-19f, 3.6f, s > 0 ? 5f : -15f), new Vector3(19f, 6.4f, s > 0 ? 15f : -5f)); a.Draw(band, new Vector3(-19.1f, 6.4f, s > 0 ? 4.9f : -15.1f), new Vector3(19.1f, 7.4f, s > 0 ? 15.1f : -4.9f)); for (int i = 0; i < 6; i++) a.Draw(C(0.95f, 0.95f, 0.90f), new Vector3(-14.5f + i * 5.6f, 3.55f, s * 10f - 0.1f), new Vector3(-13.1f + i * 5.6f, 3.6f, s * 10f + 0.1f)); a.Light(-9f, 3.1f, s * 10f, C(1f, 0.96f, 0.88f), 13f, 1.5f); a.Light(9f, 3.1f, s * 10f, C(1f, 0.96f, 0.88f), 13f, 1.5f); }
        // the lift lobby
        a.Box(cream, -4f, 0f, -2.4f, 4f, 3.6f, 2.4f); foreach (float s in new[] { -1f, 1f }) foreach (float x in new[] { -1.6f, 1.6f }) { a.Draw(Steel, new Vector3(x - 0.55f, 0f, s * 2.42f - 0.03f), new Vector3(x + 0.55f, 2.2f, s * 2.42f + 0.03f), 0.6f); a.Draw(Dark, new Vector3(x - 0.01f, 0f, s * 2.42f - 0.035f), new Vector3(x + 0.01f, 2.2f, s * 2.42f + 0.035f)); }
        a.Both(s =>
        {
            foreach (var (x, z) in new[] { (-11f, 9.6f), (8.4f, 10f) }) { a.Rod(Pale, new Vector3(s * x, 0f, s * z), new Vector3(s * x, 0.7f, s * z), 0.16f); a.Rod(Pale, new Vector3(s * x, 0.7f, s * z), new Vector3(s * x, 0.78f, s * z), 0.5f, 0.2f, 16); a.Hard(new Vector3(s * x - 0.4f, 0f, s * z - 0.4f), new Vector3(s * x + 0.4f, 0.78f, s * z + 0.4f)); for (int i = 0; i < 4; i++) { float c = i * Mathf.PI * 0.5f; Vector3 q = new Vector3(s * x + Mathf.Cos(c) * 0.95f, 0f, s * z + Mathf.Sin(c) * 0.95f); a.Rod(Pale, q, q + Vector3.up * 0.45f, 0.18f, 0.1f, 10); a.Hard(q + new Vector3(-0.17f, 0f, -0.17f), q + new Vector3(0.17f, 0.45f, 0.17f)); } }
            a.Box(Steel, s * 12f, 0f, s * 2f, s * 15f, 1.7f, s * 2.6f, 0.4f); for (int i = 1; i < 8; i++) a.Draw(Dark, new Vector3(Mathf.Min(s * 12f, s * 15f), i * 0.21f, s * 2f - 0.31f * s - 0.31f), new Vector3(Mathf.Max(s * 12f, s * 15f), i * 0.21f + 0.012f, s * 2f - 0.31f * s - 0.30f));   // letterboxes
            a.WallTo(cream, s * -18f, s * 4f, s * -12f, s * 4f, 1.25f); a.Box(band, s * 4f, 0f, s * 18f, s * 9f, 0.55f, s * 19.4f); a.Draw(Green, new Vector3(Mathf.Min(s * 4.15f, s * 8.85f), 0.55f, Mathf.Min(s * 18.15f, s * 19.25f)), new Vector3(Mathf.Max(s * 4.15f, s * 8.85f), 1.0f, Mathf.Max(s * 18.15f, s * 19.25f))); a.Barrier(s * -6f, s * 18f, true); a.Crate(s * -19.5f, s * 15f, 1.2f);
        });
    }
    // ---------- 4 ----------
    static void Lanes(ArenaMap a)
    {
        Color w = C(0.78f, 0.68f, 0.52f), w2 = C(0.70f, 0.58f, 0.42f); a.Floor("Paving", 1, C(0.92f, 0.82f, 0.66f), 2.4f); a.Fence(w, 5.5f); a.Bases(32f, 28f, 28.5f); bool shut = a.Coin(), left = a.Coin();
        a.Both(s =>
        {
            // the blocks between the lanes
            a.Box(w, s * -17f, 0f, s * 6f, s * -6f, 4.6f, s * 21f); a.Draw(Kerb, new Vector3(Mathf.Min(s * -17.1f, s * -5.9f), 4.6f, Mathf.Min(s * 5.9f, s * 21.1f)), new Vector3(Mathf.Max(s * -17.1f, s * -5.9f), 4.75f, Mathf.Max(s * 5.9f, s * 21.1f)));
            a.Box(w2, s * 6f, 0f, s * 8f, s * 16f, 4.2f, s * 13f); a.Box(w2, s * 6f, 0f, s * 17f, s * 16f, 4.2f, s * 22f); a.Draw(Wood, new Vector3(Mathf.Min(s * 6f, s * 16f), 3f, Mathf.Min(s * 13f, s * 17f)), new Vector3(Mathf.Max(s * 6f, s * 16f), 3.2f, Mathf.Max(s * 13f, s * 17f)));   // a passage under a beam
            // window recesses and a door in the big wall
            for (int i = 0; i < 4; i++) { float z = s * (8.4f + i * 3.4f); foreach (float x in new[] { -17f, -6f }) { a.Draw(w2 * 0.6f, new Vector3(s * x - 0.05f, 1.7f, z - 0.55f), new Vector3(s * x + 0.05f, 3f, z + 0.55f)); a.Draw(w2, new Vector3(s * x - 0.12f, 1.55f, z - 0.7f), new Vector3(s * x + 0.12f, 1.7f, z + 0.7f)); } }
            // a platform over the long lane
            a.Box(w2, s * 20f, 0f, s * 4f, s * 26f, 1.6f, s * 13f); a.Ramp(w2 * 0.9f, new Vector3(s * 23f, 0f, s * 18.4f), new Vector3(s * 23f, 1.6f, s * 13f), 3f); a.Crate(s * 21f, s * 5f, 1.1f, 1.6f);
            a.Crate(s * 1.5f, s * 17f, 1.4f); a.Crate(s * 1.5f, s * 18.5f, 1.4f); a.Crate(s * 1.5f, s * 17.6f, 1.1f, 1.4f); a.Crate(s * -22f, s * 12f, 1.4f); a.Crate(s * -20.6f, s * 12.3f, 1.2f); a.Bags(s * -22f, s * 22f, true); a.Bags(s * 19f, s * 23f, true); a.Drum(s * 4.6f, s * 9f, Red); a.Barrier(s * -23f, s * 3f, true);
            a.WallTo(w, s * -26f, s * -1.2f, s * -21f, s * -1.2f, 3.4f, 0.4f);
        });
        // the middle: a wall with two gates, of which one or none is open today
        a.WallTo(w, -6f, 0f, -3.6f, 0f, 3.6f, 0.5f); a.WallTo(w, -1f, 0f, 1f, 0f, 3.6f, 0.5f); a.WallTo(w, 3.6f, 0f, 6f, 0f, 3.6f, 0.5f); foreach (int g in new[] { -1, 1 }) if (shut || left == (g < 0)) { a.Box(Wood * 0.8f, g * 1f, 0f, -0.1f, g * 3.6f, 2.9f, 0.1f); for (int i = 0; i < 3; i++) a.Draw(Dark, new Vector3(Mathf.Min(g * 1f, g * 3.6f), 0.4f + i, -0.13f), new Vector3(Mathf.Max(g * 1f, g * 3.6f), 0.5f + i, 0.13f), 0.4f); }
        if (shut) a.Both(s => a.Box(w2, s * 6f, 0f, s * 0f - 0.25f, s * 8.4f, 3.6f, 0.25f)); else a.Both(s => a.WallTo(w2, s * 6f, 0f, s * 13f, 0f, 3.6f, 0.5f));
    }
    // ---------- 5 ----------
    static void Store(ArenaMap a)
    {
        a.Floor("Concrete", 3, C(0.62f, 0.63f, 0.64f), 3f); a.Fence(C(0.62f, 0.66f, 0.68f), 8f); a.Bases(45.5f, 26f, 41f);
        for (float z = -40f; z <= 40f; z += 10f) { a.Rod(Steel * 0.8f, new Vector3(-36f, 8f, z), new Vector3(36f, 8f, z), 0.16f); a.Rod(Steel * 0.8f, new Vector3(-36f, 7f, z), new Vector3(36f, 7f, z), 0.1f); for (float x = -36f; x < 36f; x += 4f) { a.Rod(Steel * 0.8f, new Vector3(x, 7f, z), new Vector3(x + 2f, 8f, z), 0.045f, 0.3f, 5); a.Rod(Steel * 0.8f, new Vector3(x + 2f, 8f, z), new Vector3(x + 4f, 7f, z), 0.045f, 0.3f, 5); } }
        for (int i = 0; i < 6; i++) for (int j = 0; j < 2; j++)
            {   // the aisles; here and there a shelf is missing today and goods stand on the floor
                float x = -27f + i * 7f, z = 13.5f + j * 14.5f; bool gone = a.Coin(0.14f); a.Both(s => { if (!gone) { Rack(a, s * x, s * z, 10.5f); return; } a.Crate(s * x, s * (z - 2.4f), 1.4f); a.Crate(s * (x + 1.3f), s * (z - 2.3f), 1.2f); a.Crate(s * x, s * (z - 2.4f), 1.1f, 1.4f); a.Crate(s * (x - 0.6f), s * (z + 2.6f), 1.4f); a.Drum(s * (x + 0.8f), s * (z + 2.4f), Blue); });
            }
        a.Both(s =>
        {
            // the middle: a conveyor with gaps, crates, fork lifts
            foreach (var (x0, x1) in new[] { (4f, 11f), (15f, 24f) }) { a.Box(Steel * 0.7f, s * x0, 0.55f, s * 1.2f, s * x1, 0.85f, s * 2.2f, 0.4f); for (float x = x0 + 0.3f; x < x1; x += 0.35f) a.Rod(Steel, new Vector3(s * x, 0.87f, s * 1.25f), new Vector3(s * x, 0.87f, s * 2.15f), 0.05f, 0.5f, 6); for (float x = x0 + 0.5f; x < x1; x += 2.6f) foreach (float z in new[] { 1.3f, 2.1f }) a.Rod(Dark, new Vector3(s * x, 0f, s * z), new Vector3(s * x, 0.55f, s * z), 0.04f, 0.4f, 6); for (float x = x0 + 1f; x < x1 - 0.8f; x += 2.3f) a.Box(C(0.66f, 0.52f, 0.36f) * a.R(0.85f, 1.05f), s * (x - 0.4f), 0.92f, s * 1.35f, s * (x + 0.4f), 0.92f + a.R(0.45f, 0.95f), s * 2.05f); }
            a.Crate(s * 0f, s * 4.4f, 1.4f); a.Crate(s * 1.45f, s * 4.4f, 1.4f); a.Crate(s * 0.7f, s * 4.4f, 1.1f, 1.4f); a.Crate(s * -8f, s * 4.6f, 1.4f); a.Barrier(s * -14f, s * 5.4f, true); a.Crate(s * -21f, s * 3f, 1.4f); a.Crate(s * 9f, s * 37.5f, 1.4f); a.Crate(s * -9f, s * 37.5f, 1.4f); a.Barrier(s * 0f, s * 37f, true); a.Barrier(s * -22f, s * 38f, true); a.Drum(s * -33f, s * 22f, Blue); a.Drum(s * -33.6f, s * 22.5f, Blue); Lift(a, s * -31.5f, s * 9f, s); Lift(a, s * 11.5f, s * 5.8f, -s);
            // the gallery along one side, with a ramp at its end and a stair-like one in the middle
            a.Box(Steel * 0.75f, s * 29f, 2.9f, s * -4f, s * 36f, 3.1f, s * 30f, 0.3f); for (float z = -3.5f; z < 30f; z += 6.6f) a.Box(Yellow, s * 29.2f, 0f, s * z, s * 29.5f, 2.9f, s * (z + 0.3f)); a.Ramp(Steel * 0.7f, new Vector3(s * 33f, 0f, s * 37.6f), new Vector3(s * 33f, 3.1f, s * 30f), 3f); a.Ramp(Steel * 0.7f, new Vector3(s * 33f, 0f, s * -11.6f), new Vector3(s * 33f, 3.1f, s * -4f), 3f); a.Rail(s * 29.1f, s * -3.9f, s * 29.1f, s * 30f, 3.1f);
            a.Crate(s * 34.4f, s * 6f, 1.1f, 3.1f); a.Crate(s * 31f, s * 20f, 1.1f, 3.1f); a.Box(Steel * 0.6f, s * 29.1f, 3.1f, s * 10f, s * 29.4f, 4.1f, s * 13f, 0.3f); a.Box(Steel * 0.6f, s * 29.1f, 3.1f, s * 23f, s * 29.4f, 4.1f, s * 26f, 0.3f);
        });
    }
    // a fork lift, its fork towards s
    static void Lift(ArenaMap a, float x, float z, float s) { a.Box(Yellow, x - 0.6f, 0.2f, z - s * 1.1f, x + 0.6f, 1.05f, z + s * 0.7f, 0.4f); a.Draw(Dark, new Vector3(x - 0.55f, 0.9f, z - s * 0.85f - 0.25f), new Vector3(x + 0.55f, 1.3f, z - s * 0.85f + 0.25f), 0.2f); foreach (float e in new[] { -0.52f, 0.52f }) { foreach (float q in new[] { -0.75f, 0.55f }) { a.Rod(Dark, new Vector3(x + e, 1.05f, z + s * q), new Vector3(x + e, 2.15f, z + s * q * 0.8f), 0.035f, 0.4f, 6); a.Rod(Dark * 0.7f, new Vector3(x + e * 0.9f, 0.27f, z + s * q), new Vector3(x + e * 1.25f, 0.27f, z + s * q), 0.27f, 0.1f, 14); } a.Rod(Steel * 0.6f, new Vector3(x + e * 0.7f, 0.1f, z + s * 0.85f), new Vector3(x + e * 0.7f, 2.3f, z + s * 0.85f), 0.05f, 0.4f, 6); a.Draw(Steel * 0.7f, new Vector3(x + e * 0.6f - 0.06f, 0.1f, z + s * 1.4f - 0.55f), new Vector3(x + e * 0.6f + 0.06f, 0.15f, z + s * 1.4f + 0.55f), 0.4f); } a.Draw(Dark, new Vector3(x - 0.6f, 2.12f, z - 0.75f), new Vector3(x + 0.6f, 2.18f, z + 0.65f), 0.3f); }
    static void Rack(ArenaMap a, float x, float z, float len)
    {
        float l = len * 0.5f; foreach (float o in new[] { -l, -l / 3f, l / 3f, l }) foreach (float s in new[] { -0.5f, 0.5f }) a.Draw(Blue, new Vector3(x + s - 0.05f, 0f, z + o - 0.05f), new Vector3(x + s + 0.05f, 4.2f, z + o + 0.05f), 0.3f);
        for (int r = 0; r < 3; r++) { float y = 0.12f + r * 1.45f; a.Draw(Orange, new Vector3(x - 0.55f, y - 0.1f, z - l), new Vector3(x - 0.47f, y, z + l), 0.3f); a.Draw(Orange, new Vector3(x + 0.47f, y - 0.1f, z - l), new Vector3(x + 0.55f, y, z + l), 0.3f); a.Draw(Wood * 0.9f, new Vector3(x - 0.5f, y - 0.03f, z - l), new Vector3(x + 0.5f, y, z + l)); for (float q = -l + 0.65f; q < l - 0.4f; q += 1.35f) { if (r > 0 && a.Coin(0.2f)) continue; float h = a.R(0.7f, 1.15f), w = a.R(0.36f, 0.45f); Color k = a.Coin(0.6f) ? C(0.66f, 0.52f, 0.36f) * a.R(0.85f, 1.05f) : a.Coin() ? C(0.30f, 0.42f, 0.52f) : C(0.75f, 0.75f, 0.72f); a.Draw(k, new Vector3(x - w, y, z + q - 0.55f), new Vector3(x + w, y + h, z + q + 0.55f)); a.Draw(k * 1.15f, new Vector3(x - w - 0.004f, y + h * 0.4f, z + q - 0.06f), new Vector3(x + w + 0.004f, y + h + 0.004f, z + q + 0.06f)); } }
        a.Hard(new Vector3(x - 0.5f, 0f, z - l), new Vector3(x + 0.5f, 4.1f, z + l));
    }
    // ---------- 6 ----------
    static void Market(ArenaMap a)
    {
        a.Floor("Asphalt", 0, C(0.66f, 0.64f, 0.62f), 3f); a.Fence(C(0.50f, 0.34f, 0.28f), 4.5f); a.Bases(24.5f, 22f, 21.5f); Color[] cloth = { Red, C(0.84f, 0.62f, 0.18f), C(0.18f, 0.46f, 0.44f), C(0.80f, 0.78f, 0.72f), C(0.60f, 0.24f, 0.42f) }; int n = 0;
        foreach (float x in new[] { -13f, -4.6f, 4.6f, 13f }) for (int i = -2; i <= 2; i++)
            {
                float z = i * 7f + (Mathf.Abs(x) > 10f ? 0f : 3.5f * Mathf.Sign(x)); if (Mathf.Abs(z) > 17f) continue; Color k = cloth[n++ % cloth.Length]; float o = Mathf.Sign(x) * (Mathf.Abs(x) > 10f ? 1f : -1f);
                a.Box(Wood, x - 1.5f, 0f, z - 1.1f, x + 1.5f, 0.92f, z - 0.5f); a.Draw(k * 0.8f, new Vector3(x - 1.52f, 0.15f, z - 1.13f), new Vector3(x + 1.52f, 0.8f, z - 1.1f)); a.Box(k * 0.7f, x - 1.5f, 0f, z + 1.0f, x + 1.5f, 2.3f, z + 1.12f); for (int g = 0; g < 6; g++) a.Draw(cloth[(n + g) % 5] * a.R(0.8f, 1.2f), new Vector3(x - 1.35f + g * 0.46f, 0.92f, z - 1.02f), new Vector3(x - 1.02f + g * 0.46f, 0.92f + a.R(0.1f, 0.3f), z - 0.6f));
                foreach (float p in new[] { -1.55f, 1.55f }) foreach (float q in new[] { -1.4f, 1.1f }) a.Rod(Steel, new Vector3(x + p, 0f, z + q), new Vector3(x + p, 2.5f, z + q), 0.03f, 0.5f, 6); var m = Matrix4x4.TRS(new Vector3(x, 2.62f, z - 0.2f), Quaternion.Euler(9f, 0f, 0f), Vector3.one); for (int t = 0; t < 8; t++) a.Draw(t % 2 == 0 ? k : Pale, new Vector3(-1.8f + t * 0.45f, 0f, -1.6f), new Vector3(-1.35f + t * 0.45f, 0.05f, 1.5f), 0f, m); a.Lantern(x, 2.1f, z - 1.3f, C(1f, 0.62f, 0.26f), i % 2 == 0);
            }
        a.Both(s => { a.Crate(s * 0f, s * 9f, 1.1f); a.Crate(s * 1.2f, s * 9f, 1.1f); a.Crate(s * 9f, s * 1.5f, 1.2f); a.Crate(s * -18.6f, s * 8f, 1.2f); a.Drum(s * -9f, s * 12f, Green); a.Barrier(s * 9f, s * 17f, true); a.Barrier(s * -6f, s * 19f, true); }); a.Box(Pale, -1.3f, 0f, -1.3f, 1.3f, 1.05f, 1.3f); a.Rod(Pale, new Vector3(0f, 1.05f, 0f), new Vector3(0f, 2.6f, 0f), 0.35f, 0.1f, 12);
        for (float z = -20f; z <= 20f; z += 5f) for (int i = 0; i < 7; i++) a.Lantern(-15f + i * 5f, 3.9f - Mathf.Abs(i - 3) * -0.12f, z, C(1f, 0.30f, 0.16f), false);
        foreach (float s in new[] { -1f, 0f, 1f }) foreach (float x in new[] { -9f, 9f }) a.Light(x, 5f, s * 20f, C(1f, 0.85f, 0.65f), 22f, 9f);
    }
    // ---------- 7 ----------
    static void Roofs(ArenaMap a)
    {
        a.fall = -5f; Color roof = C(0.50f, 0.50f, 0.49f), rim = C(0.74f, 0.70f, 0.62f); a.Hard(new Vector3(-80f, -31f, -90f), new Vector3(80f, -30f, 90f)); a.src.Clear(); a.plan2.Clear(); a.Draw(C(0.20f, 0.21f, 0.22f), new Vector3(-80f, -30.2f, -90f), new Vector3(80f, -30f, 90f));
        void Slab(float x0, float z0, float x1, float z1)
        {   // a roof with a parapet that has gaps where the bridges are
            a.Box(roof, x0, -0.4f, z0, x1, 0f, z1); a.Draw(rim * 0.92f, new Vector3(x0, -30f, z0), new Vector3(x1, -0.4f, z1)); for (float y = -3.4f; y > -29f; y -= 3.2f) foreach (float s in new[] { 0f, 1f }) for (float x = x0 + 1.2f; x < x1 - 1.8f; x += 3f) a.Draw(C(0.12f, 0.16f, 0.20f), new Vector3(x, y, (s > 0f ? z1 : z0) - 0.04f), new Vector3(x + 1.7f, y + 1.5f, (s > 0f ? z1 : z0) + 0.04f), 0.85f);
        }
        void Edge(float x0, float z0, float x1, float z1) { if (Mathf.Abs(x1 - x0) > 0.5f || Mathf.Abs(z1 - z0) > 0.5f) a.WallTo(rim, x0, z0, x1, z1, 0.9f, 0.3f); }
        Slab(-20f, -9f, 20f, 9f); a.Both(s => { float z0 = Mathf.Min(s * 14f, s * 36f), z1 = Mathf.Max(s * 14f, s * 36f); Slab(-16f, z0, 16f, z1); Edge(-16f, s * 36f, 16f, s * 36f); Edge(-16f, z0, -16f, z1); Edge(16f, z0, 16f, z1); });
        foreach (float s in new[] { -1f, 1f }) { Edge(s * 20f, -9f, s * 20f, 9f); foreach (float z in new[] { 9f, 14f }) { float end = z == 9f ? 20f : 16f; Edge(-end, s * z, -11.6f, s * z); Edge(-8.4f, s * z, -1.6f, s * z); Edge(1.6f, s * z, 8.4f, s * z); Edge(11.6f, s * z, end, s * z); } foreach (float x in new[] { -10f, 0f, 10f }) { a.Box(Steel * 0.8f, x - 1.5f, -0.15f, s * 8.9f, x + 1.5f, 0f, s * 14.1f, 0.3f); a.Rail(x - 1.5f, s * 9f, x - 1.5f, s * 14f, 0f); a.Rail(x + 1.5f, s * 9f, x + 1.5f, s * 14f, 0f); } }
        a.Bases(31f, 22f, 28f); a.Both(s =>
        {
            a.Box(Pale, s * -4f, 0f, s * 2f, s * -0.4f, 2.7f, s * 5.4f); a.Draw(Green, new Vector3(Mathf.Min(s * -2.7f, s * -1.7f), 0f, s * 5.42f - 0.03f), new Vector3(Mathf.Max(s * -2.7f, s * -1.7f), 2.1f, s * 5.42f + 0.03f)); Plant(a, s * 8f, s * 4f, 3.4f, 1.8f); Plant(a, s * -13f, s * -3f, 2f, 3.6f); Plant(a, s * 14f, s * -4.6f, 2.2f, 2.2f); a.Rod(Steel, new Vector3(s * 16.5f, 0f, s * 5.5f), new Vector3(s * 16.5f, 2.4f, s * 5.5f), 1.2f, 0.35f, 20); a.Hard(new Vector3(s * 16.5f - 1f, 0f, s * 5.5f - 1f), new Vector3(s * 16.5f + 1f, 2.4f, s * 5.5f + 1f));
            Plant(a, s * -8f, s * 19f, 3.4f, 1.8f); Plant(a, s * 6f, s * 20f, 2f, 3.4f); a.Box(Pale, s * 10f, 0f, s * 24f, s * 14f, 2.7f, s * 27.4f); Plant(a, s * -12f, s * 25.6f, 2.2f, 2.2f); a.Barrier(s * 0f, s * 20f, true); a.Rod(Steel, new Vector3(s * 12f, 2.7f, s * 25.7f), new Vector3(s * 12f, 7.5f, s * 25.7f), 0.05f, 0.5f, 6);
        });
        // the city below and around
        for (int i = 0; i < 26; i++) { float an = i / 26f * Mathf.PI * 2f, r = a.R(62f, 150f), h = a.R(-16f, 34f), w = a.R(8f, 15f); var at = new Vector3(Mathf.Cos(an) * r, 0f, Mathf.Sin(an) * r); a.Draw(C(0.62f, 0.62f, 0.62f) * a.R(0.7f, 1.15f), at + new Vector3(-w, -30f, -w), at + new Vector3(w, h, w)); for (float y = -26f; y < h - 3f; y += 3.4f) a.Draw(C(0.16f, 0.20f, 0.24f), at + new Vector3(-w - 0.05f, y, -w - 0.05f), at + new Vector3(w + 0.05f, y + 1.5f, w + 0.05f), 0.8f); }
    }
    static void Plant(ArenaMap a, float x, float z, float w, float d)
    {   // cooling plant: louvred box on feet with two fans on top
        a.Box(Steel, x - w * 0.5f, 0.2f, z - d * 0.5f, x + w * 0.5f, 1.8f, z + d * 0.5f, 0.3f); a.Hard(new Vector3(x - w * 0.5f, 0f, z - d * 0.5f), new Vector3(x + w * 0.5f, 0.3f, z + d * 0.5f)); for (float y = 0.45f; y < 1.6f; y += 0.16f) a.Draw(Steel * 0.7f, new Vector3(x - w * 0.5f - 0.03f, y, z - d * 0.5f - 0.03f), new Vector3(x + w * 0.5f + 0.03f, y + 0.05f, z + d * 0.5f + 0.03f), 0.3f); foreach (float o in new[] { -0.25f, 0.25f }) { Vector3 q = new Vector3(x + (w > d ? o * w : 0f), 1.8f, z + (w > d ? 0f : o * d)); a.Rod(Dark, q, q + Vector3.up * 0.22f, Mathf.Min(w, d) * 0.36f, 0.3f, 16); }
    }
    // ---------- 8 ----------
    static void Rooms(ArenaMap a)
    {
        a.Floor("Concrete", 3, C(0.66f, 0.64f, 0.60f), 3f); a.Fence(C(0.60f, 0.62f, 0.60f), 3.2f, 0.3f); a.Bases(15.4f, 16f, 15f); Color ply = C(0.66f, 0.54f, 0.38f), block = C(0.64f, 0.64f, 0.62f);
        void W(Color k, float x0, float z0, float x1, float z1) => a.WallTo(k, x0, z0, x1, z1, 2.7f, 0.2f);
        a.Both(s =>
        {
            W(block, s * -13f, s * 11f, s * -7f, s * 11f); W(block, s * -5.2f, s * 11f, s * 1f, s * 11f); W(block, s * 2.8f, s * 11f, s * 9f, s * 11f); W(block, s * 10.8f, s * 11f, s * 13f, s * 11f); W(ply, s * -4f, s * 11f, s * -4f, s * 8f); W(ply, s * -4f, s * 6.2f, s * -4f, s * 4f); W(ply, s * 5f, s * 11f, s * 5f, s * 6.8f);
            W(block, s * -13f, s * 4f, s * -9.6f, s * 4f); W(block, s * -7.8f, s * 4f, s * -2f, s * 4f); W(block, s * 0f, s * 4f, s * 7f, s * 4f); W(block, s * 8.8f, s * 4f, s * 13f, s * 4f); W(ply, s * -8.6f, s * 4f, s * -8.6f, s * 1.6f); W(ply, s * 4.4f, s * 4f, s * 4.4f, s * 1f);
            a.Crate(s * -11f, s * 8f, 1.1f); a.Crate(s * 9.5f, s * 8f, 1.1f); a.Drum(s * 0.8f, s * 6.4f, Red); a.Box(Wood * 0.8f, s * -11.8f, 0f, s * 0.9f, s * -10.2f, 0.78f, s * 1.7f); a.Crate(s * 7.8f, s * 1.6f, 0.95f); a.Bags(s * 0f, s * 13.4f, true, 1.8f);
        }); a.Box(block, -1.6f, 0f, -0.12f, 1.6f, 2.7f, 0.12f);
        for (float z = -14f; z <= 14f; z += 7f) a.Draw(Steel * 0.8f, new Vector3(-13f, 3.15f, z - 0.06f), new Vector3(13f, 3.3f, z + 0.06f), 0.3f);
    }
    // ---------- 9 ----------
    static void Quarry(ArenaMap a)
    {
        Color rock = C(0.60f, 0.54f, 0.46f), soil = C(0.64f, 0.56f, 0.44f); a.Floor("Concrete", 3, C(0.80f, 0.70f, 0.54f), 3f); a.Fence(rock, 11f, 2f); a.Bases(103f, 34f, 97f);
        foreach (float s in new[] { -1f, 1f }) { for (float z = -a.hz + 0.5f; z < a.hz - 4f; z += a.R(2.4f, 4.2f)) { float h = a.R(4.5f, 10.6f), w = a.R(0.4f, 2.2f); a.Draw(rock * a.R(0.82f, 1.08f), new Vector3(s > 0f ? a.hx - w : -a.hx, 0f, z), new Vector3(s > 0f ? a.hx : -a.hx + w, h, z + a.R(2f, 4.4f))); } for (float x = -a.hx + 0.5f; x < a.hx - 4f; x += a.R(2.4f, 4.2f)) { float h = a.R(4.5f, 10.6f), w = a.R(0.4f, 1.4f); a.Draw(rock * a.R(0.82f, 1.08f), new Vector3(x, 0f, s > 0f ? a.hz - w : -a.hz), new Vector3(x + a.R(2f, 4.4f), h, s > 0f ? a.hz : -a.hz + w)); } }
        a.Both(s =>
        {
            Tower(a, s, -8f, 34f); Tower(a, s, 40f, 2f);
            // a terrace against the side of the pit, with a ramp at each end
            a.Box(soil, s * 30f, 0f, s * -14f, s * 52f, 3.2f, s * 24f); a.Ramp(soil * 0.96f, new Vector3(s * 41f, 0f, s * 33f), new Vector3(s * 41f, 3.2f, s * 24f), 7f, false); a.Ramp(soil * 0.96f, new Vector3(s * 41f, 0f, s * -23f), new Vector3(s * 41f, 3.2f, s * -14f), 7f, false); a.Bags2(s * 33f, 3.2f, s * 23.4f, 3.6f); a.Crate(s * 32f, s * 12f, 1.3f, 3.2f); a.Crate(s * 32f, s * 0f, 1.3f, 3.2f); a.Crate(s * 45f, s * 6f, 1.4f, 3.2f);
            // banks of earth
            foreach (var (x, z, w, h) in new[] { (12f, 40f, 12f, 1.5f), (-8f, 30f, 14f, 1.7f), (16f, 20f, 10f, 1.4f), (-18f, 14f, 10f, 1.6f), (-36f, 34f, 12f, 1.7f), (2f, 60f, 16f, 1.7f), (-20f, 66f, 12f, 1.5f), (30f, 72f, 14f, 1.7f), (6f, 82f, 14f, 1.5f) }) Bank(a, soil, s * x, s * z, w, h);
            Truck(a, s * 6f, s * 50f, s, Yellow); Truck(a, s * -30f, s * 52f, -s, Orange); Truck(a, s * 24f, s * 6f, s, Yellow);
            for (int i = 0; i < 24; i++) { float x = a.R(-47f, 47f), z = a.R(5f, 90f), w = a.R(0.8f, 2.2f), h = a.R(0.9f, 2.4f); if (x > 27f && z < 36f || x < -26f && z < 25f || Mathf.Abs(x + 30f) < 5f && z > 74f || Mathf.Abs(x - 18f) < 5f && z > 43f && z < 63f) continue; Rock(a, rock, s * x, s * z, w, h); }
            a.Bags(s * 4f, s * 70f, true, 3f); a.Bags(s * -14f, s * 42f, true, 3f); a.Bags(s * -40f, s * 60f, true, 3f); a.Bags(s * 40f, s * 58f, true, 3f); a.Bags(s * 0f, s * 9f, true, 3f); a.Bags(s * -10f, s * 88f, true, 3f); a.Bags(s * 14f, s * 90f, true, 3f); a.Container(s * 44f, s * 46f, false, tins[2]); a.Container(s * 44f, s * 82f, true, tins[0]); a.Barrier(s * 13f, s * 3f, true); a.Crate(s * 9f, s * 11f, 1.4f);
        }); a.Container(-3.4f, 0f, true, tins[3]); a.Container(3.4f, 0f, true, tins[1]); a.Container(3.4f, 0f, true, tins[4], 2.6f);
    }
    // a tower on legs, reached by a long ramp from behind; dx, dz: where it stands
    static void Tower(ArenaMap a, float s, float dx, float dz)
    {
        float X(float x) => s * (x + dx); float Z(float z) => s * (z + dz); foreach (float x in new[] { -24.5f, -20f }) foreach (float z in new[] { 44f, 48.5f }) a.Box(Wood, X(x) - 0.12f, 0f, Z(z) - 0.12f, X(x) + 0.12f, 4f, Z(z) + 0.12f); a.Box(Wood * 0.9f, X(-25f), 4f, Z(43.5f), X(-19.5f), 4.2f, Z(49f)); a.Ramp(Wood * 0.85f, new Vector3(X(-22.2f), 0f, Z(58.6f)), new Vector3(X(-22.2f), 4.2f, Z(49f)), 2.2f); a.Bags2(X(-22.2f), 4.2f, Z(43.9f), 5f); foreach (float x in new[] { -25f, -19.5f }) a.WallTo2(Wood * 0.8f, X(x), 4.2f, Z(43.5f), Z(49f), 0.95f);
        a.Draw(C(0.42f, 0.44f, 0.42f), new Vector3(Mathf.Min(X(-25.4f), X(-19.1f)), 6.6f, Mathf.Min(Z(43.1f), Z(49.4f))), new Vector3(Mathf.Max(X(-25.4f), X(-19.1f)), 6.7f, Mathf.Max(Z(43.1f), Z(49.4f)))); foreach (float x in new[] { -25f, -19.5f }) foreach (float z in new[] { 43.5f, 49f }) a.Rod(Wood, new Vector3(X(x), 4.2f, Z(z)), new Vector3(X(x), 6.6f, Z(z)), 0.06f);
    }
    void Bags2(float x, float y, float z, float len) { for (int r = 0; r < 4; r++) for (float q = -len * 0.5f + 0.3f; q < len * 0.5f; q += 0.6f) Draw(Sand * (0.86f + 0.04f * (r % 3)), new Vector3(x + q - 0.29f, y + r * 0.23f, z - 0.2f), new Vector3(x + q + 0.29f, y + r * 0.23f + 0.24f, z + 0.2f)); Hard(new Vector3(x - len * 0.5f, y, z - 0.2f), new Vector3(x + len * 0.5f, y + 0.94f, z + 0.2f)); }
    void WallTo2(Color k, float x, float y, float z0, float z1, float h) { var lo = new Vector3(x - 0.06f, y, Mathf.Min(z0, z1)); var hi = new Vector3(x + 0.06f, y + h, Mathf.Max(z0, z1)); Draw(k, lo, hi); Hard(lo, hi); }
    // a long heap of earth one can walk over: two slopes and a flat crest across the pit
    static void Bank(ArenaMap a, Color k, float x, float z, float w, float h) { a.Box(k, x - w * 0.5f, 0f, z - 0.7f, x + w * 0.5f, h, z + 0.7f); a.Ramp(k, new Vector3(x, 0f, z - 0.7f - h * 2f), new Vector3(x, h, z - 0.7f), w, false); a.Ramp(k * 0.96f, new Vector3(x, 0f, z + 0.7f + h * 2f), new Vector3(x, h, z + 0.7f), w, false); }
    static void Rock(ArenaMap a, Color k, float x, float z, float w, float h) { for (int i = 0; i < 4; i++) { var m = Matrix4x4.TRS(new Vector3(x + a.R(-0.2f, 0.2f) * w, h * (0.42f - i * 0.08f), z + a.R(-0.2f, 0.2f) * w), Quaternion.Euler(a.R(-14f, 14f), a.R(0f, 90f), a.R(-14f, 14f)), Vector3.one); float q = w * (0.72f - i * 0.06f); a.Draw(k * a.R(0.86f, 1.06f), new Vector3(-q * 0.7f, -h * 0.5f, -q * 0.6f), new Vector3(q * 0.7f, h * 0.5f, q * 0.6f), 0f, m); } a.Hard(new Vector3(x - w * 0.5f, 0f, z - w * 0.5f), new Vector3(x + w * 0.5f, h * 0.9f, z + w * 0.5f)); }
    // ---------- 10 ----------
    // drawn by lot: the ground is cut into cells of about 4 m, each gets a wall, cover, a container or nothing; where the walls would shut the way a gap is left, because no wall is longer than its cell
    static void Shifting(ArenaMap a)
    {
        int look = a.rnd.Next(3); Color k = look == 0 ? C(0.62f, 0.70f, 0.72f) : look == 1 ? C(0.74f, 0.62f, 0.48f) : C(0.58f, 0.62f, 0.52f), k2 = tins[a.rnd.Next(tins.Length)]; a.Floor(look == 0 ? "Concrete" : look == 1 ? "Paving" : "Asphalt", look == 0 ? 3 : look == 1 ? 1 : 0, C(0.72f, 0.71f, 0.68f), look == 1 ? 2.4f : 3f); a.Fence(k, 4.5f); a.Bases(51f, 26f, 47f); float dense = a.R(0.64f, 0.88f);
        // four open squares a side, wherever they fall, and in each something to fight for
        var yards = new List<Vector3>(); for (int i = 0; i < 40 && yards.Count < 4; i++) { var q = new Vector3(a.R(-29f, 29f), 0f, a.R(9f, 38f)); if (yards.TrueForAll(y => (y - q).magnitude > 16f) && !(q.x > 18f && q.z < 16f)) yards.Add(q); }
        foreach (var y in yards) { int what = a.rnd.Next(4); a.Both(s => { float x = s * y.x, z = s * y.z; if (what == 0) { a.Container(x, z, true, k2); a.Container(x, z, true, k2 * 0.9f, 2.6f); } else if (what == 1) { a.Box(k * 0.86f, x - 2.6f, 0f, z - 2f, x + 2.6f, 1.5f, z + 2f); a.Ramp(k * 0.8f, new Vector3(x, 0f, z + s * 6f), new Vector3(x, 1.5f, z + s * 2f), 3f); } else if (what == 2) { a.Bags(x - 2f, z, false, 3f); a.Bags(x + 2f, z, false, 3f); a.Crate(x, z, 1.35f); } else { a.Container(x, z, false, k2, 0f, true); a.Drum(x + 2f, z + s * 2f, k2); } }); }
        for (int i = 0; i < 17; i++) for (int j = 0; j < 12; j++)
            {
                float x = -34f + i * 4.25f, z = 2f + j * 4f; if (!a.Coin(dense) || j >= 10 && Mathf.Abs(x) < 15f || x > 26f && z < 12f || yards.Exists(y => Mathf.Abs(y.x - x) < 5.4f && Mathf.Abs(y.z - z) < 6.4f)) continue; float r = a.R(0f, 1f), h = a.Coin(0.7f) ? 2.8f : 1.2f; float ox = a.R(-0.4f, 0.4f), oz = a.R(-0.4f, 0.4f);
                a.Both(s => { float X = s * (x + ox), Z = s * (z + oz); if (r < 0.28f) a.WallTo(k, X - 1.4f, Z, X + 1.4f, Z, h, 0.35f); else if (r < 0.54f) a.WallTo(k * 0.94f, X, Z - 1.4f, X, Z + 1.4f, h, 0.35f); else if (r < 0.64f) a.Crate(X, Z, 1.35f); else if (r < 0.74f) { a.Crate(X, Z, 1.2f); a.Crate(X + 1.25f * s, Z, 1.2f); } else if (r < 0.84f) a.Barrier(X, Z, true); else if (r < 0.92f) a.Barrier(X, Z, false); else a.Drum(X, Z, k2); });
            }
        if (a.Coin()) a.Container(0f, 0f, a.Coin(), k2); a.Both(s => { a.Box(k * 0.86f, s * 31f, 0f, s * -3f, s * 38f, 1.8f, s * 4f); a.Ramp(k * 0.8f, new Vector3(s * 34.6f, 0f, s * 9f), new Vector3(s * 34.6f, 1.8f, s * 4f), 3f); a.Crate(s * 32f, s * 0f, 1.1f, 1.8f); });
    }
}
