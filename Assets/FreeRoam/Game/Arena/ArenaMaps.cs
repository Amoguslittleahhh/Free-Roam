using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// The ten arenas of the shooting match. Each is put up far away from the city when a match begins and taken down afterwards: one mesh for everything painted, plain boxes to stand on and hide behind, and a net of walkable ground for the bots.
// x runs across, z from the blue base (minus) to the red one (plus). What Two builds stands a second time turned by half a circle, so that both sides have the same chances.
public partial class ArenaMap
{
    public string name, note; public float hour, hx, hz; public System.Action<ArenaMap> plan; public bool open; public bool Vast => hz > 45f;   // Vast: so large that one runs between fights and comes back nearer to them; open: long lines of sight; hx, hz: half the size
    public Transform root; public readonly List<Vector3> blue = new List<Vector3>(), red = new List<Vector3>(), points = new List<Vector3>(); public Vector3 blueFlag, redFlag; public float fall = -8f;
    public readonly List<Rect> plan2 = new List<Rect>();   // what stands higher than the hip, for the little map

    public static readonly Vector3 O = new Vector3(0f, 0f, 5200f);   // where the arenas stand
    static ArenaMap M(string n, string note, float hx, float hz, float hour, System.Action<ArenaMap> plan, bool open = false) => new ArenaMap { name = n, note = note, hx = hx, hz = hz, hour = hour, plan = plan, open = open };
    public static readonly ArenaMap[] All =
    {
        M("Plain Yard", "A training ground: open yards round bare concrete houses of two to five storeys.", 60f, 92f, 10f, Plain),
        M("Container Port", "A whole terminal. Rows of stacks round a gantry crane, offices at the edge whose roofs look down the lanes.", 95f, 136f, 9f, Port),
        M("Void Deck", "A housing estate. Pillars, tables and planters below, six blocks with stairs above.", 82f, 112f, 11f, Deck),
        M("Three Lanes", "An old town of thirty houses. Three long streets, and every house can be climbed.", 82f, 118f, 14f, Lanes),
        M("Warehouse", "A hall as large as a town quarter: long aisles, galleries, and offices with windows over them.", 82f, 116f, 10.5f, Store),
        M("Night Market", "Stalls under lanterns in the middle, streets of shophouses all round.", 68f, 102f, 18.6f, Market),
        M("Rooftops", "Nine roofs at two heights, joined by bridges and ramps, with houses on top. Mind the edge.", 74f, 116f, 17.2f, Roofs),
        M("Killhouse", "A practice town: small rooms and doorways, over several storeys. Every corner counts.", 52f, 80f, 12f, Rooms),
        M("Quarry", "Almost 400 m from end to end: terraces, banks, dump trucks, towers and the works buildings. Made for scopes.", 106f, 192f, 8.5f, Quarry, true),
        M("Shifting Ground", "Nobody has played it before: walls, yards and houses are drawn anew for each match.", 86f, 126f, 16f, Shifting),
    };

    // ---------- building ----------
    // what is painted is kept in squares of 40 m, each a mesh of its own, so that only what is looked at is drawn
    readonly Dictionary<(int, int, Skin), GameKit.MB> chunks = new Dictionary<(int, int, Skin), GameKit.MB>(); const float CHUNK = 40f; GameKit.MB At(Vector3 p) { var k = (Mathf.FloorToInt(p.x / CHUNK), Mathf.FloorToInt(p.z / CHUNK), skin); if (!chunks.TryGetValue(k, out var m)) chunks[k] = m = new GameKit.MB(); return m; }
    NavMeshDataInstance net; NavMeshData netData; readonly List<Object> made = new List<Object>();   // made: meshes and the net, taken away with the arena
    readonly List<NavMeshBuildSource> src = new List<NavMeshBuildSource>(); readonly List<(Material m, GameKit.MB mb)> more = new List<(Material, GameKit.MB)>(); Transform solids; System.Random rnd = new System.Random(1);
    float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a); bool Coin(float p = 0.5f) => rnd.NextDouble() < p;
    static Color C(float r, float g, float b) => new Color(r, g, b);
    static readonly Color Wall = C(0.72f, 0.70f, 0.66f), Dark = C(0.16f, 0.17f, 0.18f), Steel = C(0.52f, 0.54f, 0.56f), Wood = C(0.52f, 0.37f, 0.22f), Pale = C(0.80f, 0.79f, 0.75f), Kerb = C(0.55f, 0.54f, 0.52f), Blue = C(0.16f, 0.36f, 0.66f), Red = C(0.66f, 0.18f, 0.14f), Sand = C(0.66f, 0.56f, 0.40f), Orange = C(0.86f, 0.44f, 0.12f), Green = C(0.24f, 0.42f, 0.30f), Yellow = C(0.86f, 0.68f, 0.14f);

    // puts it up, a little in every frame; tell: how far it is
    public System.Collections.IEnumerator Build(Transform parent, int seed, System.Action<float> tell)
    {
        rnd = new System.Random(seed); root = new GameObject("Arena " + name).transform; root.SetParent(parent, false); root.position = O; solids = new GameObject("building").transform; solids.SetParent(root, false); solids.gameObject.isStatic = true; solids.gameObject.AddComponent<BulletSurface>().material = Ammo556.Mat.Concrete;
        chunks.Clear(); more.Clear(); src.Clear(); blue.Clear(); red.Clear(); points.Clear(); plan2.Clear(); taken.Clear(); quiet = false; skin = Skin.Concrete; before ??= PropInstancer.Mark(); PropInstancer.Restore(before); fall = -8f; plan(this); tell(0.25f); yield return null;
        Mesh Own(Mesh q) { made.Add(q); return q; } var clock = System.Diagnostics.Stopwatch.StartNew(); foreach (var (at, mb) in chunks) { if (mb.Count == 0) continue; var g = GameKit.Render(root, "painted", Own(mb.ToMesh("arena")), Of(at.Item3), true, true); bool away = (Mathf.Abs(at.Item1 + 0.5f) - 0.5f) * CHUNK > hx || (Mathf.Abs(at.Item2 + 0.5f) - 0.5f) * CHUNK > hz; g.GetComponent<MeshRenderer>().shadowCastingMode = away || at.Item3 == Skin.Street ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.TwoSided; if (clock.ElapsedMilliseconds > 12) { yield return null; clock.Restart(); } } foreach (var (m, mb) in more) if (mb.Count > 0) GameKit.Render(root, "ground", Own(mb.ToMesh("arena ground")), m, false, true); chunks.Clear(); Physics.SyncTransforms(); tell(0.35f); yield return null; yield return Net(tell);
    }
    Dictionary<string, int> before;
    public void Clear() { if (before != null) PropInstancer.Restore(before); before = null; if (netData) NavMeshBuilder.Cancel(netData); netData = null; if (net.valid) net.Remove(); foreach (var o in made) if (o) Object.Destroy(o); made.Clear(); if (root) Object.Destroy(root.gameObject); root = null; chunks.Clear(); more.Clear(); src.Clear(); }

    System.Collections.IEnumerator Net(System.Action<float> tell)
    {
        var s = NavMesh.GetSettingsByID(0); s.agentRadius = 0.36f; s.agentHeight = 1.9f; s.agentClimb = 0.3f; s.agentSlope = 42f; s.minRegionArea = 6f; s.overrideVoxelSize = true; s.voxelSize = 0.16f; s.overrideTileSize = true; s.tileSize = 192;
        netData = new NavMeshData(0) { name = "arena net" }; made.Add(netData); net = NavMesh.AddNavMeshData(netData); var op = NavMeshBuilder.UpdateNavMeshDataAsync(netData, s, src, new Bounds(O + Vector3.up * 10f, new Vector3(hx * 2f + 4f, 44f, hz * 2f + 4f))); while (!op.isDone) { tell(0.35f + 0.35f * op.progress); yield return null; }
        // places worth going to, on every storey: spread over what can be reached from the blue base (the tops of crates cannot)
        var path = new NavMeshPath(); Vector3 from = Ground(blue[0]); var near = new Dictionary<(int, int, int), Vector3>(); const float G = 6.2f; var clock = System.Diagnostics.Stopwatch.StartNew(); var levels = new List<float> { 0.2f }; for (int i = 1; i < 8; i++) levels.Add(i * STOREY + 0.1f);
        for (float z = -hz + 2f; z < hz - 1f; z += G)
        {
            for (float x = -hx + 2f; x < hx - 1f; x += G) foreach (float y in levels)
                {
                    if (!NavMesh.SamplePosition(O + new Vector3(x + R(-1.5f, 1.5f), y, z + R(-1.5f, 1.5f)), out var h, 1.1f, NavMesh.AllAreas)) continue; var l = h.position - O; var key = (Mathf.RoundToInt(l.x / 2f), Mathf.RoundToInt(l.y / 1.5f), Mathf.RoundToInt(l.z / 2f)); if (near.ContainsKey(key)) continue; near[key] = h.position; if (NavMesh.CalculatePath(from, h.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete) points.Add(h.position);
                    if (clock.ElapsedMilliseconds > 14) { tell(0.7f + 0.3f * (z + hz) / (2f * hz)); yield return null; clock.Restart(); }
                }
        }
        for (int i = 0; i < blue.Count; i++) blue[i] = Ground(blue[i]); for (int i = 0; i < red.Count; i++) red[i] = Ground(red[i]); blueFlag = Ground(blueFlag); redFlag = Ground(redFlag);
    }
    public static Vector3 Ground(Vector3 p) => !NavMesh.SamplePosition(p, out var h, 3f, NavMesh.AllAreas) ? p : Physics.Raycast(h.position + Vector3.up * 0.4f, Vector3.down, out var g, 0.8f, 1 << 0, QueryTriggerInteraction.Ignore) ? g.point : h.position;

    // the nearest place that can surely be reached
    public Vector3 Near(Vector3 p) { Vector3 b = p; float bd = 1e9f; foreach (var q in points) { float d = (q - p).sqrMagnitude; if (d < bd) { bd = d; b = q; } } return b; }

    static void Tint(GameKit.MB q, int from, Color k, float gloss) { var u = CityArt.Code(k, gloss); for (int i = from; i < q.uv.Count; i++) q.uv[i] = u; }
    void Draw(Color k, Vector3 lo, Vector3 hi, float gloss = 0f, Matrix4x4? m = null, bool under = true) { var mid = (lo + hi) * 0.5f; var q = At(m.HasValue ? m.Value.MultiplyPoint3x4(mid) : mid); int n = q.uv.Count; q.Box(lo, hi, 1f, 1f, true, under, 0f, m); Tint(q, n, k, gloss); }
    void Rod(Color k, Vector3 a, Vector3 b, float r, float gloss = 0.3f, int seg = 8) { var was = skin; if (skin == Skin.Concrete || skin == Skin.Plaster || skin == Skin.Brick) skin = Skin.Steel; var q = At((a + b) * 0.5f); skin = was; int n = q.uv.Count; q.Cylinder(a, b, r, r, seg); Tint(q, n, k, gloss); }
    BoxCollider Hard(Vector3 lo, Vector3 hi, Quaternion? q = null, Vector3 at = default)
    {
        BoxCollider b; if (q == null) { b = solids.gameObject.AddComponent<BoxCollider>(); b.center = (lo + hi) * 0.5f + at; }
        else { var g = new GameObject("building"); g.isStatic = true; g.transform.SetParent(root, false); g.transform.localPosition = at; g.transform.localRotation = q.Value; g.AddComponent<BulletSurface>().material = Ammo556.Mat.Concrete; b = g.AddComponent<BoxCollider>(); b.center = (lo + hi) * 0.5f; }
        b.size = hi - lo; src.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = b.size, transform = Matrix4x4.TRS(O + (q == null ? b.center : at + q.Value * b.center), q ?? Quaternion.identity, Vector3.one), area = 0 });
        // a block is hollow to the net of walkable ground: its inside is ruled out, or people find a room in there
        if (q == null && b.size.y > 1.2f && Mathf.Min(b.size.x, b.size.z) > 0.8f) src.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, size = new Vector3(b.size.x - 0.1f, b.size.y - 0.2f, b.size.z - 0.1f), transform = Matrix4x4.Translate(O + b.center + Vector3.down * 0.2f), area = 1 });
        if (!quiet && q == null && hi.y + at.y > 1.1f && lo.y + at.y < 1.2f) plan2.Add(Rect.MinMaxRect(lo.x + at.x, lo.z + at.z, hi.x + at.x, hi.z + at.z)); return b;
    }
    // something solid and painted. cap: a lighter edge on top of a wall, as poured concrete and blockwork have
    void Box(Color k, float x0, float y0, float z0, float x1, float y1, float z1, float gloss = 0f) { var lo = new Vector3(Mathf.Min(x0, x1), y0, Mathf.Min(z0, z1)); var hi = new Vector3(Mathf.Max(x0, x1), y1, Mathf.Max(z0, z1)); Draw(k, lo, hi, gloss); Hard(lo, hi); }
    void Both(System.Action<float> f) { f(1f); f(-1f); }
    void Two(Color k, float x0, float y0, float z0, float x1, float y1, float z1, float gloss = 0f) => Both(s => Box(k, x0 * s, y0, z0 * s, x1 * s, y1, z1 * s, gloss));
    void Floor(string set, int mode, Color tint, float tile, float y = 0f, float hx2 = 0f, float hz2 = 0f)
    {
        float X = hx2 > 0f ? hx2 : hx, Z = hz2 > 0f ? hz2 : hz; street = set; var was = skin; skin = Skin.Street; var u = CityArt.Code(Color.Lerp(tint, C(0.62f, 0.60f, 0.56f), 0.5f), 0f); for (float x = -X; x < X; x += CHUNK) for (float z = -Z; z < Z; z += CHUNK) { float x1 = Mathf.Min(X, x + CHUNK), z1 = Mathf.Min(Z, z + CHUNK); At(new Vector3((x + x1) * 0.5f, 0f, (z + z1) * 0.5f)).Quad(new Vector3(x, y, z), new Vector3(x, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z), Vector3.up, u, u, u, u); } skin = was; Hard(new Vector3(-X, y - 1f, -Z), new Vector3(X, y, Z)); plan2.Clear();
    }
    void Fence(Color k, float h = 4.5f, float t = 0.4f)
    {   // the wall round the arena, with piers
        Box(k, -hx - t, 0f, -hz - t, hx + t, h, -hz); Box(k, -hx - t, 0f, hz, hx + t, h, hz + t); Box(k, -hx - t, 0f, -hz, -hx, h, hz); Box(k, hx, 0f, -hz, hx + t, h, hz);
        for (float z = -hz; z <= hz + 0.1f; z += 6f) foreach (float s in new[] { -1f, 1f }) { Draw(k * 0.86f, new Vector3(s * hx - 0.16f, 0f, z - 0.3f), new Vector3(s * hx + 0.16f, h + 0.12f, z + 0.3f)); } for (float x = -hx; x <= hx + 0.1f; x += 6f) foreach (float s in new[] { -1f, 1f }) Draw(k * 0.86f, new Vector3(x - 0.3f, 0f, s * hz - 0.16f), new Vector3(x + 0.3f, h + 0.12f, s * hz + 0.16f));
        foreach (float s in new[] { -1f, 1f }) { Draw(Kerb, new Vector3(-hx, h, s * hz - 0.28f), new Vector3(hx, h + 0.12f, s * hz + 0.28f)); Draw(Kerb, new Vector3(s * hx - 0.28f, h, -hz), new Vector3(s * hx + 0.28f, h + 0.12f, hz)); }
    }
    // a wall with a lighter coping
    void WallTo(Color k, float x0, float z0, float x1, float z1, float h = 3f, float t = 0.3f) { if (h > 1f) { Broken(k, x0, z0, x1, z1, h, t, Coin(0.3f) ? Skin.Brick : Skin.Plaster); return; } bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float a = t * 0.5f; Box(k, x0 - (alongX ? 0f : a), 0f, z0 - (alongX ? a : 0f), x1 + (alongX ? 0f : a), h, z1 + (alongX ? a : 0f)); Draw(Kerb, new Vector3(Mathf.Min(x0, x1) - (alongX ? 0f : a + 0.05f), h, Mathf.Min(z0, z1) - (alongX ? a + 0.05f : 0f)), new Vector3(Mathf.Max(x0, x1) + (alongX ? 0f : a + 0.05f), h + 0.07f, Mathf.Max(z0, z1) + (alongX ? a + 0.05f : 0f))); }
    void Face(Color k, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { var u = CityArt.Code(k, 0f); At((a + c) * 0.5f).Quad(a, b, c, d, Vector3.Cross(b - a, c - a).normalized, u, u, u, u); }
    // a concrete barrier as on building sites: broad foot, narrow top, 0.95 m high
    void Barrier(float x, float z, bool alongX, float len = 2.6f)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.42f)); float l = n * 0.71f; for (int i = 0; i < n; i++) { float a = (i + 0.5f) * 1.42f - l; bool down = n > 1 && Coin(0.07f); Vector3 p = alongX ? new Vector3(x + a, 0f, z + R(-0.05f, 0.05f)) : new Vector3(x + R(-0.05f, 0.05f), 0f, z + a); Thing("concrete_road_barrier_02", p, Quaternion.Euler(0f, (alongX ? 0f : 90f) + R(-4f, 4f), 0f), 0.9f); } Hard(new Vector3(x - (alongX ? l : 0.20f), 0f, z - (alongX ? 0.20f : l)), new Vector3(x + (alongX ? l : 0.20f), 0.98f, z + (alongX ? 0.20f : l)));
    }
    // wooden cases stacked to a block s high (and a little narrower)
    void Crate(float x, float z, float s = 1.2f, float y = 0f, Color? tint = null)
    {
        int rows = s > 1.05f ? 3 : 2; float k = s / (rows * 0.35f), deep = 0.41f * k; bool turn = Coin(); for (int r = 0; r < rows; r++) for (int i = 0; i < 2; i++) { if (r == rows - 1 && rows > 2 && y > 1f && Coin(0.3f)) continue; float o = (i - 0.5f) * (deep + 0.02f), e = R(-0.03f, 0.03f); Thing("wooden_crate_01", turn ? x + o : x + e, y + r * 0.35f * k, turn ? z + e : z + o, (turn ? 90f : 0f) + R(-3.5f, 3.5f) + (Coin() ? 180f : 0f), k * 0.995f); }
        float a = 0.415f * k, b = deep + 0.01f; Hard(new Vector3(x - (turn ? b : a), y, z - (turn ? a : b)), new Vector3(x + (turn ? b : a), y + s, z + (turn ? a : b)));
    }
    void Drum(float x, float z, Color k) { Thing("barrel_03", x, 0f, z, R(0f, 360f), 1f); Hard(new Vector3(x - 0.27f, 0f, z - 0.27f), new Vector3(x + 0.27f, 0.93f, z + 0.27f)); }
    // a shipping container, 6.06 x 2.44 x 2.59 m: corrugated sides, corner posts, doors with rods at one end
    void Container(float x, float z, bool alongX, Color k, float y = 0f, bool open = false) => In(Skin.Steel, () => Tin(x, z, alongX, k, y, open));
    void Tin(float x, float z, bool alongX, Color k, float y, bool open)
    {
        const float L = 3.03f, W = 1.22f, H = 2.59f; var m = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0f, alongX ? 90f : 0f, 0f), Vector3.one); void D(Color c, float x0, float y0, float z0, float x1, float y1, float z1, float g = 0.25f) => Draw(c, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), g, m);
        Color post = k * 0.75f; if (open) { D(k, -W + 0.05f, 0.05f, -L, -W + 0.12f, H - 0.05f, L); D(k, W - 0.12f, 0.05f, -L, W - 0.05f, H - 0.05f, L); D(k * 0.9f, -W + 0.05f, H - 0.12f, -L, W - 0.05f, H - 0.03f, L); D(Wood * 0.7f, -W + 0.05f, 0f, -L, W - 0.05f, 0.06f, L, 0f); } else D(k, -W + 0.06f, 0.06f, -L + 0.06f, W - 0.06f, H - 0.04f, L - 0.06f);
        for (float a = -L + 0.3f; a < L - 0.2f; a += 0.45f) foreach (float s in new[] { -1f, 1f }) D(k * 1.06f, s > 0f ? W - 0.06f : -W, 0.14f, a, s > 0f ? W : -W + 0.06f, H - 0.14f, a + 0.23f);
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
    void Bags(float x, float z, bool alongX, float len = 2.4f) { Sacks(x, 0f, z, alongX, len); float l = len * 0.5f + 0.1f; Hard(new Vector3(x - (alongX ? l : 0.20f), 0f, z - (alongX ? 0.20f : l)), new Vector3(x + (alongX ? l : 0.20f), 0.92f, z + (alongX ? 0.20f : l))); }
    void Lantern(float x, float y, float z, Color k, bool lit) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(g.GetComponent<Collider>()); g.transform.SetParent(root, false); g.transform.localPosition = new Vector3(x, y, z); g.transform.localScale = new Vector3(0.34f, 0.28f, 0.34f); g.GetComponent<MeshRenderer>().sharedMaterial = Glow(k); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (lit) Light(x, y - 0.2f, z, Color.Lerp(k, Color.white, 0.35f), 13f, 6f); }
    readonly Dictionary<Color, Material> glows = new Dictionary<Color, Material>(); Material Glow(Color k) { if (!glows.TryGetValue(k, out var m) || !m) { glows[k] = m = GameKit.Glow(k * 0.5f, k * 0.30f); } return m; }
    void Light(float x, float y, float z, Color k, float range, float power) { var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = new Vector3(x, y, z); l.type = LightType.Point; l.range = range; l.intensity = power; l.color = k; l.shadows = LightShadows.None; }
    // the two bases: a painted floor, places to come back to, the flag's stand
    void Bases(float z, float w, float flagZ, float y = 0f)
    {
        Take(-w * 0.5f - 2f, Mathf.Min(z, flagZ) - 6f, w * 0.5f + 2f, hz);
        for (int i = 0; i < 8; i++) { float x = (i % 4 - 1.5f) * w / 4f, q = z + (i / 4) * 2f; blue.Add(O + new Vector3(x, y, -q)); red.Add(O + new Vector3(-x, y, q)); } blueFlag = O + new Vector3(0f, y, -flagZ); redFlag = O + new Vector3(0f, y, flagZ);
        Draw(Blue, new Vector3(-w * 0.5f, y + 0.004f, -z - 2.8f), new Vector3(w * 0.5f, y + 0.012f, -z - 2.6f), 0.2f); Draw(Red, new Vector3(-w * 0.5f, y + 0.004f, z + 2.6f), new Vector3(w * 0.5f, y + 0.012f, z + 2.8f), 0.2f); if (Arena.Set != null && Arena.Mode != ArenaMode.Flag) return; Draw(Blue, new Vector3(-1.1f, y + 0.004f, -flagZ - 1.1f), new Vector3(1.1f, y + 0.014f, -flagZ + 1.1f), 0.2f); Draw(Red, new Vector3(-1.1f, y + 0.004f, flagZ - 1.1f), new Vector3(1.1f, y + 0.014f, flagZ + 1.1f), 0.2f);
    }

    // ---------- 1 ----------
    static void Plain(ArenaMap a)
    {
        a.Floor("Concrete", 3, C(0.70f, 0.70f, 0.69f), 3f); a.Fence(Wall, 5f); a.Bases(84f, 34f, 76f); a.Take(-17f, -15f, 17f, 15f); a.Skyline(50f, 130f); a.Houses(new[] { C(0.66f, 0.66f, 0.64f), C(0.72f, 0.69f, 0.62f), C(0.58f, 0.61f, 0.62f) }, C(0.44f, 0.45f, 0.46f), (34f, 16f, 14f, 10f, 3), (-38f, 22f, 14f, 10f, 2), (3f, 36f, 18f, 11f, 3), (-32f, 52f, 14f, 10f, 4), (38f, 46f, 14f, 10f, 2), (-4f, 60f, 10f, 8f, 5), (40f, 72f, 12f, 9f, 3), (-46f, 76f, 12f, 9f, 2));
        a.Strew(78, "ccbbssdwwWWrk", Pale); a.Litter(); a.WallTo(Pale, -3f, 0f, 3f, 0f, 2.4f, 0.4f);
        a.Both(s => { a.WallTo(Pale, s * 8f, s * 5f, s * 13f, s * 5f, 2.4f, 0.4f); a.WallTo(Pale, s * -10f, s * 6f, s * -10f, s * 11f, 2.4f, 0.4f); a.Barrier(s * 4f, s * 9f, true); a.Barrier(s * -4f, s * 6f, true); a.Barrier(s * 12f, s * 13f, false); a.Crate(s * 0f, s * 13f, 1.3f); a.Crate(s * 14.5f, s * 0.5f, 1.3f); a.Drum(s * -14f, s * 3f, Blue); });
    }
    // ---------- 2 ----------
    static readonly Color[] tins = { C(0.62f, 0.22f, 0.14f), C(0.15f, 0.34f, 0.50f), C(0.22f, 0.42f, 0.30f), C(0.70f, 0.52f, 0.18f), C(0.56f, 0.57f, 0.55f), C(0.36f, 0.24f, 0.40f) };
    static void Port(ArenaMap a)
    {
        a.Floor("Asphalt", 0, C(0.60f, 0.60f, 0.61f), 3f); a.Fence(C(0.56f, 0.58f, 0.60f), 5.5f); a.Bases(128f, 36f, 120f); a.Skyline(70f, 160f, 6f, 30f); a.Take(-46f, 43.5f, -36.3f, 59f); a.Take(24f, -6f, 30f, 9f); Color T() => tins[a.rnd.Next(tins.Length)]; for (int i = -5; i <= 5; i++) { if (i == 0) continue; float x = i * 14.5f; for (float z = -108f; z < 108f; z += 36f) a.Draw(Yellow * 0.8f, new Vector3(x - 0.07f, 0.004f, z), new Vector3(x + 0.07f, 0.010f, z + 36f), 0.1f, null, false); }
        a.Houses(new[] { C(0.74f, 0.75f, 0.74f), C(0.62f, 0.68f, 0.72f), C(0.78f, 0.70f, 0.58f) }, C(0.20f, 0.34f, 0.46f), (72f, 28f, 20f, 12f, 5), (-74f, 46f, 20f, 12f, 4), (30f, 78f, 18f, 11f, 3), (-28f, 90f, 18f, 11f, 4), (76f, 84f, 16f, 11f, 3), (-76f, 104f, 16f, 11f, 2), (-70f, 12f, 14f, 10f, 3));
        // six lanes of four stacks on each side; which kind of stack stands where is drawn anew
        for (int i = 0; i < 12; i++) for (int j = 0; j < 9; j++) { int kind = a.rnd.Next(6); float x = (i - 5.5f) * 14.5f + a.R(-0.4f, 0.4f), z = 12.8f + j * 11.5f; if (!a.Spare(x, z, 5f) || a.Coin(0.2f)) continue; a.Both(s => Stack(a, x * s, z * s, s, kind, T)); }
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
    static void Trailer(ArenaMap a, float x, float z, Color k) => a.In(Skin.Steel, () => Trailer1(a, x, z, k));
    static void Trailer1(ArenaMap a, float x, float z, Color k) { a.Box(Dark, x - 1.2f, 0.75f, z - 6f, x + 1.2f, 1.1f, z + 6f, 0.3f); a.Container(x, z - 2.4f, false, k, 1.1f); foreach (float s in new[] { -1f, 1f }) { foreach (float q in new[] { -5f, -3.8f, 4.6f }) { a.Rod(Dark * 0.7f, new Vector3(x + s * 0.75f, 0.5f, z + q), new Vector3(x + s * 1.18f, 0.5f, z + q), 0.5f, 0.1f, 16); a.Rod(Steel, new Vector3(x + s * 1.18f, 0.5f, z + q), new Vector3(x + s * 1.2f, 0.5f, z + q), 0.24f, 0.4f, 12); } } }
    // what came this way and got no further
    static void Truck(ArenaMap a, float x, float z, float s, Color k) { a.DeadTank(x, z, (s > 0f ? 0f : 180f) + a.R(-25f, 25f)); a.Crater(x + 3.4f, z - 2f, 1.8f); }
    // ---------- 3 ----------
    static void Deck(ArenaMap a)
    {
        a.Floor("Paving", 1, C(0.80f, 0.80f, 0.82f), 2.4f); a.Fence(C(0.82f, 0.80f, 0.74f), 4f); a.Bases(104f, 34f, 96f); a.Take(-22f, -20f, 22f, 20f); a.Skyline(45f, 130f, 20f, 60f); Color band = C(0.20f, 0.42f, 0.36f), cream = C(0.86f, 0.84f, 0.76f); int dye = a.rnd.Next(); foreach (var (x, z, w, f, k) in new[] { (-52f, 14f, 36f, 6, C(0.84f, 0.78f, 0.66f)), (50f, 32f, 36f, 7, C(0.80f, 0.82f, 0.82f)), (-46f, 50f, 36f, 5, C(0.86f, 0.72f, 0.60f)), (16f, 60f, 34f, 6, C(0.78f, 0.82f, 0.74f)), (-52f, 84f, 28f, 4, C(0.84f, 0.80f, 0.72f)), (52f, 84f, 30f, 5, C(0.76f, 0.78f, 0.84f)) }) a.Both(s => { a.rnd = new System.Random(dye + (int)x); a.House(s, x, z, w, 12f, f, k, band, 0f, true); }); a.Strew(108, "ppppbbcshhwd", cream); a.Litter();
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
        Color w = C(0.78f, 0.68f, 0.52f), w2 = C(0.70f, 0.58f, 0.42f); a.Floor("Paving", 1, C(0.92f, 0.82f, 0.66f), 2.4f); a.Fence(w, 5.5f); a.Bases(108f, 36f, 100f); a.Take(-27f, -27f, 27f, 27f); a.Skyline(50f, 130f, 8f, 26f); a.Houses(new[] { C(0.80f, 0.70f, 0.54f), C(0.74f, 0.60f, 0.46f), C(0.84f, 0.78f, 0.66f), C(0.70f, 0.64f, 0.54f) }, C(0.40f, 0.28f, 0.20f), (-44f, 14f, 16f, 12f, 3), (-68f, 20f, 12f, 14f, 2), (44f, 20f, 16f, 12f, 2), (67f, 30f, 14f, 12f, 4), (-12f, 42f, 18f, 12f, 3), (14f, 46f, 14f, 12f, 2), (-40f, 44f, 16f, 12f, 4), (40f, 50f, 18f, 12f, 3), (67f, 60f, 14f, 14f, 2), (-66f, 54f, 14f, 12f, 3), (-18f, 72f, 16f, 12f, 2), (12f, 74f, 16f, 10f, 4), (38f, 80f, 14f, 12f, 3), (-46f, 80f, 16f, 12f, 3), (-70f, 88f, 12f, 10f, 2), (64f, 94f, 14f, 10f, 3)); a.Strew(74, "ccbssdwwp", w2, 2.6f); a.Litter(); bool shut = a.Coin(), left = a.Coin();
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
        a.Floor("Concrete", 3, C(0.62f, 0.63f, 0.64f), 3f); a.Fence(C(0.62f, 0.66f, 0.68f), 14f); a.Bases(108f, 34f, 100f); a.Skyline(60f, 140f, 10f, 44f); a.Take(28f, -13f, 37f, 39f); a.Take(-4f, -6f, 26f, 7f); a.Take(-23f, 1f, -6f, 7f); a.Take(-23f, 36f, 10.5f, 39f); a.Houses(new[] { C(0.70f, 0.72f, 0.72f), C(0.62f, 0.68f, 0.74f) }, C(0.84f, 0.58f, 0.14f), (-60f, 24f, 18f, 11f, 3), (56f, 50f, 18f, 11f, 4), (-22f, 62f, 18f, 11f, 3), (26f, 84f, 16f, 11f, 3), (-62f, 78f, 16f, 11f, 4), (62f, 12f, 14f, 10f, 3));
        for (float z = -110f; z <= 110f; z += 10f) { for (float x = -80f; x < 80f; x += 8f) { a.Rod(Steel * 0.8f, new Vector3(x, 15f, z), new Vector3(x + 8f, 15f, z), 0.18f, 0.3f, 6); a.Rod(Steel * 0.8f, new Vector3(x, 13.6f, z), new Vector3(x + 8f, 13.6f, z), 0.12f, 0.3f, 6); a.Rod(Steel * 0.8f, new Vector3(x, 13.6f, z), new Vector3(x + 4f, 15f, z), 0.06f, 0.3f, 4); a.Rod(Steel * 0.8f, new Vector3(x + 4f, 15f, z), new Vector3(x + 8f, 13.6f, z), 0.06f, 0.3f, 4); } }
        for (int i = 0; i < 22; i++) for (int j = 0; j < 6; j++)
            {   // the aisles; here and there a shelf is missing today and goods stand on the floor
                float x = -76f + i * 7f, z = 14f + j * 14.5f; if (!a.Spare(x, z, 1.4f) || !a.Spare(x, z - 5f, 1.4f) || !a.Spare(x, z + 5f, 1.4f)) continue; bool gone = a.Coin(0.24f); a.Both(s => { if (!gone) { Rack(a, s * x, s * z, 10.5f); return; } a.Crate(s * x, s * (z - 2.4f), 1.4f); a.Crate(s * (x + 1.3f), s * (z - 2.3f), 1.2f); a.Crate(s * x, s * (z - 2.4f), 1.1f, 1.4f); a.Crate(s * (x - 0.6f), s * (z + 2.6f), 1.4f); a.Drum(s * (x + 0.8f), s * (z + 2.4f), Blue); });
            }
        a.Both(s =>
        {
            // the middle: a conveyor with gaps, crates, fork lifts
            foreach (var (x0, x1) in new[] { (4f, 11f), (15f, 24f) }) { a.Box(Steel * 0.7f, s * x0, 0.55f, s * 1.2f, s * x1, 0.85f, s * 2.2f, 0.4f); for (float x = x0 + 0.3f; x < x1; x += 0.35f) a.Rod(Steel, new Vector3(s * x, 0.87f, s * 1.25f), new Vector3(s * x, 0.87f, s * 2.15f), 0.05f, 0.5f, 6); for (float x = x0 + 0.5f; x < x1; x += 2.6f) foreach (float z in new[] { 1.3f, 2.1f }) a.Rod(Dark, new Vector3(s * x, 0f, s * z), new Vector3(s * x, 0.55f, s * z), 0.04f, 0.4f, 6); for (float x = x0 + 1f; x < x1 - 0.8f; x += 2.3f) a.Box(C(0.66f, 0.52f, 0.36f) * a.R(0.85f, 1.05f), s * (x - 0.4f), 0.92f, s * 1.35f, s * (x + 0.4f), 0.92f + a.R(0.45f, 0.95f), s * 2.05f); }
            a.Crate(s * 0f, s * 4.4f, 1.4f); a.Crate(s * 1.45f, s * 4.4f, 1.4f); a.Crate(s * 0.7f, s * 4.4f, 1.1f, 1.4f); a.Crate(s * -8f, s * 4.6f, 1.4f); a.Barrier(s * -14f, s * 5.4f, true); a.Crate(s * -21f, s * 3f, 1.4f); a.Crate(s * 9f, s * 37.5f, 1.4f); a.Crate(s * -9f, s * 37.5f, 1.4f); a.Barrier(s * 0f, s * 37f, true); a.Barrier(s * -22f, s * 38f, true); a.Drum(s * -33f, s * 22f, Blue); a.Drum(s * -33.6f, s * 22.5f, Blue); Lift(a, s * -31.5f, s * 9f, s); Lift(a, s * 11.5f, s * 5.8f, -s);
            // the gallery along one side, with a ramp at its end and a stair-like one in the middle
            a.Box(Steel * 0.75f, s * 29f, 2.9f, s * -4f, s * 36f, 3.1f, s * 30f, 0.3f); for (float z = -3.5f; z < 30f; z += 6.6f) a.Box(Yellow, s * 29.2f, 0f, s * z, s * 29.5f, 2.9f, s * (z + 0.3f)); a.Ramp(Steel * 0.7f, new Vector3(s * 33f, 0f, s * 37.6f), new Vector3(s * 33f, 3.1f, s * 30f), 3f); a.Ramp(Steel * 0.7f, new Vector3(s * 33f, 0f, s * -11.6f), new Vector3(s * 33f, 3.1f, s * -4f), 3f); a.Rail(s * 29.1f, s * -3.9f, s * 29.1f, s * 30f, 3.1f); a.Rail(s * 35.9f, s * -3.9f, s * 35.9f, s * 30f, 3.1f);
            a.Crate(s * 34.4f, s * 6f, 1.1f, 3.1f); a.Crate(s * 31f, s * 20f, 1.1f, 3.1f); a.Box(Steel * 0.6f, s * 29.1f, 3.1f, s * 10f, s * 29.4f, 4.1f, s * 13f, 0.3f); a.Box(Steel * 0.6f, s * 29.1f, 3.1f, s * 23f, s * 29.4f, 4.1f, s * 26f, 0.3f);
        });
    }
    // a fork lift, its fork towards s
    static void Lift(ArenaMap a, float x, float z, float s) => a.In(Skin.Steel, () => Lift1(a, x, z, s));
    static void Lift1(ArenaMap a, float x, float z, float s) { a.Box(Yellow, x - 0.6f, 0.2f, z - s * 1.1f, x + 0.6f, 1.05f, z + s * 0.7f, 0.4f); a.Draw(Dark, new Vector3(x - 0.55f, 0.9f, z - s * 0.85f - 0.25f), new Vector3(x + 0.55f, 1.3f, z - s * 0.85f + 0.25f), 0.2f); foreach (float e in new[] { -0.52f, 0.52f }) { foreach (float q in new[] { -0.75f, 0.55f }) { a.Rod(Dark, new Vector3(x + e, 1.05f, z + s * q), new Vector3(x + e, 2.15f, z + s * q * 0.8f), 0.035f, 0.4f, 6); a.Rod(Dark * 0.7f, new Vector3(x + e * 0.9f, 0.27f, z + s * q), new Vector3(x + e * 1.25f, 0.27f, z + s * q), 0.27f, 0.1f, 14); } a.Rod(Steel * 0.6f, new Vector3(x + e * 0.7f, 0.1f, z + s * 0.85f), new Vector3(x + e * 0.7f, 2.3f, z + s * 0.85f), 0.05f, 0.4f, 6); a.Draw(Steel * 0.7f, new Vector3(x + e * 0.6f - 0.06f, 0.1f, z + s * 1.4f - 0.55f), new Vector3(x + e * 0.6f + 0.06f, 0.15f, z + s * 1.4f + 0.55f), 0.4f); } a.Draw(Dark, new Vector3(x - 0.6f, 2.12f, z - 0.75f), new Vector3(x + 0.6f, 2.18f, z + 0.65f), 0.3f); }
    static void Rack(ArenaMap a, float x, float z, float len) => a.In(Skin.Steel, () => Rack1(a, x, z, len));
    static void Rack1(ArenaMap a, float x, float z, float len)
    {
        float l = len * 0.5f; foreach (float o in new[] { -l, -l / 3f, l / 3f, l }) foreach (float s in new[] { -0.5f, 0.5f }) a.Draw(Blue, new Vector3(x + s - 0.05f, 0f, z + o - 0.05f), new Vector3(x + s + 0.05f, 4.2f, z + o + 0.05f), 0.3f);
        for (int r = 0; r < 3; r++) { float y = 0.12f + r * 1.45f; a.Draw(Orange, new Vector3(x - 0.55f, y - 0.1f, z - l), new Vector3(x - 0.47f, y, z + l), 0.3f); a.Draw(Orange, new Vector3(x + 0.47f, y - 0.1f, z - l), new Vector3(x + 0.55f, y, z + l), 0.3f); a.Draw(Wood * 0.9f, new Vector3(x - 0.5f, y - 0.03f, z - l), new Vector3(x + 0.5f, y, z + l)); for (float q = -l + 0.65f; q < l - 0.4f; q += 1.35f) { if (r > 0 && a.Coin(0.2f)) continue; float h = a.R(0.7f, 1.15f), w = a.R(0.36f, 0.45f); if (a.Coin(0.25f)) a.Thing("wooden_crate_02", x, y, z + q, 90f + a.R(-5f, 5f), 0.95f); else { int n = a.rnd.Next(1, 4); for (int b = 0; b < n; b++) a.Thing("cardboard_box_01", x + a.R(-0.14f, 0.14f), y + (b == 2 ? 0.34f * 1.25f : 0f), z + q + (b == 2 ? 0f : (b - 0.5f) * 0.6f), a.R(-14f, 14f), 1.25f); } } }
        a.Hard(new Vector3(x - 0.5f, 0f, z - l), new Vector3(x + 0.5f, 4.1f, z + l));
    }
    // ---------- 6 ----------
    static void Market(ArenaMap a)
    {
        a.Floor("Asphalt", 0, C(0.66f, 0.64f, 0.62f), 3f); a.Fence(C(0.50f, 0.34f, 0.28f), 5f); a.Bases(93f, 32f, 86f); a.Take(-19.5f, -21f, 19.5f, 21f); a.Skyline(40f, 110f, 14f, 50f); a.Houses(new[] { C(0.84f, 0.74f, 0.52f), C(0.56f, 0.70f, 0.68f), C(0.82f, 0.60f, 0.52f), C(0.72f, 0.76f, 0.60f), C(0.78f, 0.74f, 0.80f) }, C(0.92f, 0.90f, 0.84f), (-32f, 12f, 13f, 12f, 3), (33f, 16f, 13f, 12f, 3), (-53f, 20f, 14f, 12f, 2), (54f, 28f, 14f, 12f, 4), (-32f, 32f, 13f, 12f, 2), (33f, 37f, 13f, 12f, 3), (-10f, 34f, 16f, 12f, 3), (12f, 42f, 14f, 10f, 2), (-34f, 54f, 14f, 12f, 3), (36f, 60f, 14f, 12f, 2), (-10f, 58f, 14f, 12f, 4), (14f, 66f, 13f, 12f, 3), (-54f, 66f, 13f, 12f, 3), (56f, 74f, 12f, 12f, 2), (-34f, 80f, 13f, 10f, 2)); a.Both(s => { foreach (var (x, z) in new[] { (-43f, 8f), (22f, 26f), (43f, 44f), (-22f, 44f), (1f, 50f), (-44f, 44f), (24f, 78f), (-20f, 70f), (46f, 88f), (-52f, 90f), (62f, 50f), (0f, 78f) }) { a.Rod(Dark, new Vector3(s * x, 0f, s * z), new Vector3(s * x, 4.6f, s * z), 0.07f, 0.4f, 8); a.Hard(new Vector3(s * x - 0.1f, 0f, s * z - 0.1f), new Vector3(s * x + 0.1f, 4.6f, s * z + 0.1f)); a.Lantern(s * x, 4.7f, s * z, C(1f, 0.72f, 0.36f), false); a.Light(s * x, 4.5f, s * z, C(1f, 0.82f, 0.60f), 24f, 11f); } }); a.Strew(68, "ccbdpwf", C(0.62f, 0.46f, 0.38f), 2.4f); a.Litter(); Color[] cloth = { Red, C(0.84f, 0.62f, 0.18f), C(0.18f, 0.46f, 0.44f), C(0.80f, 0.78f, 0.72f), C(0.60f, 0.24f, 0.42f) }; int n = 0;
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
        a.fall = -5f; const float UP = 3f; Color roof = C(0.50f, 0.50f, 0.49f), rim = C(0.74f, 0.70f, 0.62f); a.Hard(new Vector3(-160f, -31f, -190f), new Vector3(160f, -30f, 190f)); a.src.Clear(); a.plan2.Clear(); a.Draw(C(0.20f, 0.21f, 0.22f), new Vector3(-260f, -30.2f, -300f), new Vector3(260f, -30f, 300f));
        // a roof from corner to corner at height y, with a parapet that has gaps (3.2 m) where bridges and ramps arrive: side 0 towards -z, 1 +z, 2 -x, 3 +x, and the place along it
        void Slab(float s, float x0, float z0, float x1, float z1, float y, params (int side, float at)[] gaps)
        {
            float X0 = Mathf.Min(s * x0, s * x1), X1 = Mathf.Max(s * x0, s * x1), Z0 = Mathf.Min(s * z0, s * z1), Z1 = Mathf.Max(s * z0, s * z1); a.Box(roof * (y > 1f ? 1.08f : 1f), X0, y - 0.4f, Z0, X1, y, Z1); a.Draw(rim * 0.92f, new Vector3(X0, -30f, Z0), new Vector3(X1, y - 0.4f, Z1)); for (float h = y - 3.4f; h > -29f; h -= 3.2f) foreach (float e in new[] { 0f, 1f }) { a.Draw(Glass, new Vector3(X0 + 1.2f, h, (e > 0f ? Z1 : Z0) - 0.04f), new Vector3(X1 - 1.2f, h + 1.5f, (e > 0f ? Z1 : Z0) + 0.04f), 0.85f); a.Draw(Glass, new Vector3((e > 0f ? X1 : X0) - 0.04f, h, Z0 + 1.2f), new Vector3((e > 0f ? X1 : X0) + 0.04f, h + 1.5f, Z1 - 1.2f), 0.85f); }
            for (int side = 0; side < 4; side++)
            {
                float lo = side < 2 ? x0 : z0, hi = side < 2 ? x1 : z1, q = lo; var l = new List<float>(); foreach (var g in gaps) if (g.side == side) l.Add(g.at); l.Sort(); l.Add(hi + 1.6f); foreach (float g in l) { float e = Mathf.Min(hi, g - 1.6f); if (e - q > 0.3f) { float c = side == 0 ? z0 + 0.15f : side == 1 ? z1 - 0.15f : side == 2 ? x0 + 0.15f : x1 - 0.15f; Vector3 p = side < 2 ? new Vector3(s * q, 0f, s * c) : new Vector3(s * c, 0f, s * q), t = side < 2 ? new Vector3(s * e, 0f, s * c) : new Vector3(s * c, 0f, s * e); var b0 = Vector3.Min(p, t); var b1 = Vector3.Max(p, t); Vector3 r = side < 2 ? new Vector3(0f, 0f, 0.15f) : new Vector3(0.15f, 0f, 0f); a.Box(rim, b0.x - r.x, y, b0.z - r.z, b1.x + r.x, y + 0.9f, b1.z + r.z); a.Draw(Kerb, new Vector3(b0.x - r.x * 1.3f, y + 0.9f, b0.z - r.z * 1.3f), new Vector3(b1.x + r.x * 1.3f, y + 0.97f, b1.z + r.z * 1.3f)); } q = g + 1.6f; }
            }
        }
        // from one roof to the next, flat or sloping, with rails that hold
        void Way(float s, float x0, float y0, float z0, float x1, float y1, float z1)
        {
            Vector3 p = new Vector3(s * x0, y0, s * z0), q = new Vector3(s * x1, y1, s * z1); a.Ramp(Steel * 0.8f, p, q, 3f, false); Vector3 d = (q - p).normalized, side = Vector3.Cross(Vector3.up, d).normalized; Quaternion t = Quaternion.LookRotation(d); float len = (q - p).magnitude; foreach (float e in new[] { -1.46f, 1.46f }) { a.Hard(new Vector3(-0.04f, 0f, -len * 0.5f), new Vector3(0.04f, 1f, len * 0.5f), t, (p + q) * 0.5f + side * e); int n = Mathf.Max(2, Mathf.RoundToInt(len / 1.6f)); for (int i = 0; i <= n; i++) { var c = Vector3.Lerp(p, q, i / (float)n) + side * e; a.Rod(Steel, c, c + Vector3.up * 1.05f, 0.025f, 0.5f, 5); } foreach (float h in new[] { 0.55f, 1.05f }) a.Rod(Steel, p + side * e + Vector3.up * h, q + side * e + Vector3.up * h, 0.025f, 0.5f, 5); }
        }
        Slab(1f, -20f, -9f, 20f, 9f, 0f, (1, -10f), (1, 0f), (1, 10f), (0, -10f), (0, 0f), (0, 10f), (3, 2f), (2, -2f)); int dye = a.rnd.Next(); a.Both(s =>
        {
            Slab(s, -16f, 14f, 16f, 36f, 0f, (0, -10f), (0, 0f), (0, 10f), (1, -10f), (1, 4f), (2, 30f), (3, 24f)); foreach (float x in new[] { -10f, 0f, 10f }) Way(s, x, 0f, 8.9f, x, 0f, 14.1f);
            Slab(s, 26f, -6f, 68f, 30f, UP, (2, 2f), (2, 24f), (1, 46f), (0, 46f)); Way(s, 19.9f, 0f, 2f, 26.1f, UP, 2f); Way(s, 15.9f, 0f, 24f, 26.1f, UP, 24f);
            Slab(s, -62f, 24f, -22f, 62f, 0f, (3, 30f), (3, 50f), (0, -46f), (1, -30f)); Way(s, -15.9f, 0f, 30f, -22.1f, 0f, 30f); Way(s, -46f, 0f, 24.1f, -46f, UP, 5.9f);
            Slab(s, -16f, 42f, 20f, 70f, UP, (0, -10f), (0, 4f), (1, -8f), (1, 10f), (2, 50f), (3, 56f)); Way(s, -10f, 0f, 35.9f, -10f, UP, 42.1f); Way(s, 4f, 0f, 35.9f, 4f, UP, 42.1f); Way(s, -22.1f, 0f, 50f, -15.9f, UP, 50f);
            Slab(s, 28f, 38f, 68f, 76f, 0f, (0, 46f), (2, 56f), (1, 34f)); Way(s, 46f, UP, 29.9f, 46f, 0f, 38.1f); Way(s, 19.9f, UP, 56f, 28.1f, 0f, 56f);
            Slab(s, -34f, 80f, 40f, 114f, 0f, (0, -30f), (0, -8f), (0, 10f), (0, 34f)); Way(s, -8f, UP, 69.9f, -8f, 0f, 80.1f); Way(s, 10f, UP, 69.9f, 10f, 0f, 80.1f); Way(s, 34f, 0f, 75.9f, 34f, 0f, 80.1f); Way(s, -30f, 0f, 61.9f, -30f, 0f, 80.1f);
            a.rnd = new System.Random(dye); Color brick = C(0.62f, 0.40f, 0.32f), pale = C(0.80f, 0.77f, 0.70f); a.House(s, 52f, 14f, 16f, 11f, 3, pale, brick * 0.8f, UP); a.House(s, -46f, 48f, 16f, 11f, 3, brick, pale); a.House(s, 52f, 62f, 15f, 11f, 2, pale * 0.94f, C(0.24f, 0.36f, 0.38f)); a.House(s, 8f, 60f, 13f, 10f, 2, C(0.66f, 0.68f, 0.66f), brick, UP); a.House(s, 28f, 100f, 14f, 10f, 2, brick * 1.1f, pale);
            foreach (var (x, z, w, d, y) in new[] { (34f, 12f, 3.4f, 1.8f, UP), (36f, -1f, 2f, 3.4f, UP), (62f, 24f, 3.4f, 1.8f, UP), (40f, 24f, 2.2f, 2.2f, UP), (-30f, 40f, 3.4f, 1.8f, 0f), (-56f, 32f, 2f, 3.4f, 0f), (-34f, 56f, 2.2f, 2.2f, 0f), (-6f, 47f, 3.4f, 1.8f, UP), (14f, 47f, 2f, 3.4f, UP), (-10f, 64f, 2.2f, 2.2f, UP), (36f, 48f, 3.4f, 1.8f, 0f), (60f, 46f, 2.2f, 2.2f, 0f), (38f, 68f, 2f, 3.4f, 0f), (-22f, 88f, 3.4f, 1.8f, 0f), (0f, 88f, 3.4f, 1.8f, 0f), (14f, 92f, 2f, 3.4f, 0f) }) Plant(a, s * x, s * z, w, d, y);
        });
        a.Bases(106f, 30f, 101f); a.Both(s =>
        {
            a.Box(Pale, s * -4f, 0f, s * 2f, s * -0.4f, 2.7f, s * 5.4f); a.Draw(Green, new Vector3(Mathf.Min(s * -2.7f, s * -1.7f), 0f, s * 5.42f - 0.03f), new Vector3(Mathf.Max(s * -2.7f, s * -1.7f), 2.1f, s * 5.42f + 0.03f)); Plant(a, s * 8f, s * 4f, 3.4f, 1.8f); Plant(a, s * -13f, s * -3f, 2f, 3.6f); a.Rod(Steel, new Vector3(s * 15.5f, 0f, s * 6f), new Vector3(s * 15.5f, 2.4f, s * 6f), 1.2f, 0.35f, 20); a.Hard(new Vector3(s * 15.5f - 1f, 0f, s * 6f - 1f), new Vector3(s * 15.5f + 1f, 2.4f, s * 6f + 1f));
            Plant(a, s * -8f, s * 19f, 3.4f, 1.8f); Plant(a, s * 6f, s * 20f, 2f, 3.4f); a.Box(Pale, s * 10f, 0f, s * 28f, s * 14f, 2.7f, s * 31.4f); Plant(a, s * -11f, s * 25f, 2.2f, 2.2f); a.Barrier(s * 0f, s * 24f, true); a.Rod(Steel, new Vector3(s * 12f, 2.7f, s * 29.7f), new Vector3(s * 12f, 7.5f, s * 29.7f), 0.05f, 0.5f, 6);
        });
        a.Skyline(40f, 150f, -16f, 34f, -30f);
    }
    static void Plant(ArenaMap a, float x, float z, float w, float d, float g = 0f)
    {   // cooling plant: louvred box on feet with two fans on top
        a.Box(Steel, x - w * 0.5f, g + 0.2f, z - d * 0.5f, x + w * 0.5f, g + 1.8f, z + d * 0.5f, 0.3f); a.Hard(new Vector3(x - w * 0.5f, g, z - d * 0.5f), new Vector3(x + w * 0.5f, g + 0.3f, z + d * 0.5f)); for (float y = 0.45f; y < 1.6f; y += 0.16f) a.Draw(Steel * 0.7f, new Vector3(x - w * 0.5f - 0.03f, g + y, z - d * 0.5f - 0.03f), new Vector3(x + w * 0.5f + 0.03f, g + y + 0.05f, z + d * 0.5f + 0.03f), 0.3f); foreach (float o in new[] { -0.25f, 0.25f }) { Vector3 q = new Vector3(x + (w > d ? o * w : 0f), g + 1.8f, z + (w > d ? 0f : o * d)); a.Rod(Dark, q, q + Vector3.up * 0.22f, Mathf.Min(w, d) * 0.36f, 0.3f, 16); }
    }
    // ---------- 8 ----------
    static void Rooms(ArenaMap a)
    {
        a.Floor("Concrete", 3, C(0.66f, 0.64f, 0.60f), 3f); a.Fence(C(0.60f, 0.62f, 0.60f), 4.5f, 0.3f); a.Bases(72f, 30f, 65f); a.Skyline(45f, 120f, 6f, 24f); Color ply = C(0.66f, 0.54f, 0.38f), block = C(0.64f, 0.64f, 0.62f); a.Take(-14f, -15f, 14f, 15f); a.Houses(new[] { block, ply, C(0.56f, 0.60f, 0.56f) }, C(0.36f, 0.36f, 0.34f), (-27f, 9f, 14f, 12f, 2), (28f, 9f, 14f, 12f, 3), (-43f, 26f, 12f, 12f, 2), (43f, 27f, 12f, 12f, 2), (0f, 25f, 18f, 12f, 2), (-24f, 30f, 14f, 12f, 3), (23f, 33f, 14f, 12f, 2), (-41f, 47f, 14f, 12f, 2), (1f, 46f, 16f, 12f, 3), (40f, 51f, 14f, 12f, 3), (-20f, 50f, 13f, 11f, 2), (21f, 54f, 13f, 11f, 2), (-34f, 68f, 14f, 11f, 2), (36f, 70f, 13f, 10f, 2)); a.Strew(68, "cbdwWWs", block, 2.3f); a.Litter();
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
        Color rock = C(0.60f, 0.54f, 0.46f), soil = C(0.64f, 0.56f, 0.44f); a.Floor("Concrete", 3, C(0.80f, 0.70f, 0.54f), 3f); a.Fence(rock * 0.8f, 9f, 2f); a.Bases(184f, 42f, 174f); a.Take(-50f, -96f, 50f, 96f); a.Skyline(60f, 150f, 2f, 16f); a.Houses(new[] { C(0.60f, 0.62f, 0.62f), C(0.70f, 0.62f, 0.50f) }, C(0.84f, 0.58f, 0.14f), (78f, 24f, 18f, 12f, 5), (-78f, 52f, 18f, 12f, 3), (76f, 92f, 14f, 10f, 4), (-66f, 122f, 18f, 12f, 4), (22f, 122f, 18f, 12f, 3), (-24f, 148f, 14f, 10f, 2), (62f, 150f, 14f, 10f, 3)); a.Both(s => { Tower(a, s, 110f, 76f); Tower(a, s, -60f, 40f); }); a.Take(83f, 116f, 94f, 138f); a.Take(-87f, 80f, -76f, 102f);
        foreach (float s in new[] { -1f, 1f }) { a.Cliff(s * a.hx, -a.hz, s * a.hx, a.hz, new Vector3(-s, 0f, 0f), 15f, rock); a.Cliff(-a.hx, s * a.hz, a.hx, s * a.hz, new Vector3(0f, 0f, -s), 15f, rock); }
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
        }); a.Strew(125, "eeerrrrstsk", soil, 3f); a.Litter(); a.Container(-3.4f, 0f, true, tins[3]); a.Container(3.4f, 0f, true, tins[1]); a.Container(3.4f, 0f, true, tins[4], 2.6f);
    }
    // a tower on legs, reached by a long ramp from behind; dx, dz: where it stands
    static void Tower(ArenaMap a, float s, float dx, float dz)
    {
        float X(float x) => s * (x + dx); float Z(float z) => s * (z + dz); foreach (float x in new[] { -24.5f, -20f }) foreach (float z in new[] { 44f, 48.5f }) a.Box(Wood, X(x) - 0.12f, 0f, Z(z) - 0.12f, X(x) + 0.12f, 4f, Z(z) + 0.12f); a.Box(Wood * 0.9f, X(-25f), 4f, Z(43.5f), X(-19.5f), 4.2f, Z(49f)); a.Ramp(Wood * 0.85f, new Vector3(X(-22.2f), 0f, Z(58.6f)), new Vector3(X(-22.2f), 4.2f, Z(49f)), 2.2f); a.Bags2(X(-22.2f), 4.2f, Z(43.9f), 5f); foreach (float x in new[] { -25f, -19.5f }) a.WallTo2(Wood * 0.8f, X(x), 4.2f, Z(43.5f), Z(49f), 0.95f);
        a.Draw(C(0.42f, 0.44f, 0.42f), new Vector3(Mathf.Min(X(-25.4f), X(-19.1f)), 6.6f, Mathf.Min(Z(43.1f), Z(49.4f))), new Vector3(Mathf.Max(X(-25.4f), X(-19.1f)), 6.7f, Mathf.Max(Z(43.1f), Z(49.4f)))); foreach (float x in new[] { -25f, -19.5f }) foreach (float z in new[] { 43.5f, 49f }) a.Rod(Wood, new Vector3(X(x), 4.2f, Z(z)), new Vector3(X(x), 6.6f, Z(z)), 0.06f);
    }
    void Bags2(float x, float y, float z, float len) { Sacks(x, y, z, true, len); Hard(new Vector3(x - len * 0.5f, y, z - 0.2f), new Vector3(x + len * 0.5f, y + 0.92f, z + 0.2f)); }
    void WallTo2(Color k, float x, float y, float z0, float z1, float h) { var lo = new Vector3(x - 0.06f, y, Mathf.Min(z0, z1)); var hi = new Vector3(x + 0.06f, y + h, Mathf.Max(z0, z1)); Draw(k, lo, hi); Hard(lo, hi); }
    // a long heap of earth one can walk over: two slopes and a flat crest across the pit
    static void Bank(ArenaMap a, Color k, float x, float z, float w, float h)
    {
        float deep = 0.7f + h * 2f, o = a.R(0f, 99f); a.In(Skin.Earth, () => a.Swell(k, x, z, w + 2.4f, deep * 2f + 1.2f, 0f, 20, 22, (u, v) => { float q = Mathf.Abs(v) * (deep + 0.6f), p = Mathf.Abs(u) * (w * 0.5f + 1.2f), y = q < 0.7f ? h : h - (q - 0.7f) * 0.5f, side = Mathf.Clamp01((w * 0.5f + 0.9f - p) / 1.1f); return Mathf.Min(y, h) * Mathf.SmoothStep(0f, 1f, side) + 0.05f * (Mathf.PerlinNoise(u * 6f + o, v * 6f) - 0.35f) - (side <= 0f ? 0.1f : 0f); }));
        bool was = a.quiet; a.quiet = true; a.Hard(new Vector3(x - w * 0.5f, 0f, z - 0.7f), new Vector3(x + w * 0.5f, h, z + 0.7f)); a.quiet = was; a.plan2.Add(Rect.MinMaxRect(x - w * 0.5f, z - 0.7f, x + w * 0.5f, z + 0.7f)); foreach (float e in new[] { -1f, 1f }) { Vector3 p = new Vector3(x, 0f, z + e * deep), t = new Vector3(x, h, z + e * 0.7f), d = t - p; a.Hard(new Vector3(-w * 0.5f, -0.2f, -d.magnitude * 0.5f - 0.1f), new Vector3(w * 0.5f, 0f, d.magnitude * 0.5f + 0.1f), Quaternion.LookRotation(d.normalized), (p + t) * 0.5f); }
        for (int i = 0; i < 9; i++) { float r = a.R(0.06f, 0.24f); a.In(Skin.Rock, () => a.Lump(C(0.58f, 0.53f, 0.46f), new Vector3(x + a.R(-0.6f, 0.6f) * w, r * 0.3f, z + a.R(-1.1f, 1.1f) * deep), Vector3.one * r)); } if (a.Coin(0.4f)) a.Bushes(x + a.R(-0.4f, 0.4f) * w, z + (a.Coin() ? 1f : -1f) * (deep + 0.3f), 2, 0.7f);
    }
    static void Rock(ArenaMap a, Color k, float x, float z, float w, float h) { a.In(Skin.Rock, () => { a.Lump(k, new Vector3(x, h * 0.34f, z), new Vector3(w * 0.66f, h * 0.70f, w * 0.60f), true, 0.72f); a.Lump(k * 0.95f, new Vector3(x + w * 0.35f, h * 0.2f, z - w * 0.25f), new Vector3(w * 0.42f, h * 0.42f, w * 0.40f), true, 0.7f); for (int i = 0; i < 4; i++) { float an = a.R(0f, 6.28f), r = a.R(0.12f, 0.4f); a.Lump(k * a.R(0.9f, 1.05f), new Vector3(x + Mathf.Cos(an) * w * 0.75f, r * 0.3f, z + Mathf.Sin(an) * w * 0.75f), new Vector3(r, r * 0.8f, r)); } }); a.Hard(new Vector3(x - w * 0.42f, 0f, z - w * 0.40f), new Vector3(x + w * 0.42f, h * 0.84f, z + w * 0.40f)); }
    // ---------- 10 ----------
    // drawn by lot: the ground is cut into cells of about 4 m, each gets a wall, cover, a container or nothing; where the walls would shut the way a gap is left, because no wall is longer than its cell
    static void Shifting(ArenaMap a)
    {
        int look = a.rnd.Next(3); Color k = look == 0 ? C(0.62f, 0.70f, 0.72f) : look == 1 ? C(0.74f, 0.62f, 0.48f) : C(0.58f, 0.62f, 0.52f), k2 = tins[a.rnd.Next(tins.Length)]; a.Floor(look == 0 ? "Concrete" : look == 1 ? "Paving" : "Asphalt", look == 0 ? 3 : look == 1 ? 1 : 0, C(0.72f, 0.71f, 0.68f), look == 1 ? 2.4f : 3f); a.Fence(k, 5f); a.Bases(118f, 34f, 110f); a.Skyline(50f, 130f); a.Take(30f, -5f, 39f, 15f); float dense = a.R(0.30f, 0.46f);
        int want = a.rnd.Next(8, 13); var hs = new List<(float, float, float, float, int)>(); for (int i = 0, t = 0; i < want && t < 400; t++) { float w = Mathf.Round(a.R(11f, 19f)), d = Mathf.Round(a.R(9f, 13f)), x = a.R(-a.hx + 13f, a.hx - 13f), z = a.R(14f, a.hz - 20f); bool free = a.Spare(x, z, Mathf.Max(w, d) * 0.5f + 2f); foreach (var h in hs) if (Mathf.Abs(h.Item1 - x) < (h.Item3 + w) * 0.5f + 5f && Mathf.Abs(h.Item2 - z) < (h.Item4 + d) * 0.5f + 5f) free = false; if (!free) continue; i++; hs.Add((x, z, w, d, a.rnd.Next(2, 6))); } a.Houses(new[] { k, k * 0.88f, Color.Lerp(k, Pale, 0.5f) }, k2 * 0.8f, hs.ToArray());
        // four open squares a side, wherever they fall, and in each something to fight for
        var yards = new List<Vector3>(); for (int i = 0; i < 200 && yards.Count < 9; i++) { var q = new Vector3(a.R(-76f, 76f), 0f, a.R(9f, 100f)); if (yards.TrueForAll(y => (y - q).magnitude > 18f) && a.Spare(q.x, q.z, 5f)) yards.Add(q); }
        foreach (var y in yards) { int what = a.rnd.Next(4); a.Both(s => { float x = s * y.x, z = s * y.z; if (what == 0) { a.Container(x, z, true, k2); a.Container(x, z, true, k2 * 0.9f, 2.6f); } else if (what == 1) { a.Box(k * 0.86f, x - 2.6f, 0f, z - 2f, x + 2.6f, 1.5f, z + 2f); a.Ramp(k * 0.8f, new Vector3(x, 0f, z + s * 6f), new Vector3(x, 1.5f, z + s * 2f), 3f); } else if (what == 2) { a.Bags(x - 2f, z, false, 3f); a.Bags(x + 2f, z, false, 3f); a.Crate(x, z, 1.35f); } else { a.Container(x, z, false, k2, 0f, true); a.Drum(x + 2f, z + s * 2f, k2); } }); }
        for (int i = 0; i < 38; i++) for (int j = 0; j < 27; j++)
            {
                float x = -78.6f + i * 4.25f, z = 2f + j * 4f; if (!a.Coin(dense) || !a.Spare(x, z, 2f) || yards.Exists(y => Mathf.Abs(y.x - x) < 5.4f && Mathf.Abs(y.z - z) < 6.4f)) continue; float r = a.R(0f, 1f), h = a.Coin(0.7f) ? 2.8f : 1.2f; float ox = a.R(-0.4f, 0.4f), oz = a.R(-0.4f, 0.4f);
                a.Both(s => { float X = s * (x + ox), Z = s * (z + oz); if (r < 0.28f) a.WallTo(k, X - 1.4f, Z, X + 1.4f, Z, h, 0.35f); else if (r < 0.54f) a.WallTo(k * 0.94f, X, Z - 1.4f, X, Z + 1.4f, h, 0.35f); else if (r < 0.64f) a.Crate(X, Z, 1.35f); else if (r < 0.74f) { a.Crate(X, Z, 1.2f); a.Crate(X + 1.25f * s, Z, 1.2f); } else if (r < 0.84f) a.Barrier(X, Z, true); else if (r < 0.92f) a.Barrier(X, Z, false); else a.Drum(X, Z, k2); });
            }
        if (a.Coin()) a.Container(0f, 0f, a.Coin(), k2); a.Both(s => { a.Box(k * 0.86f, s * 31f, 0f, s * -3f, s * 38f, 1.8f, s * 4f); a.Ramp(k * 0.8f, new Vector3(s * 34.6f, 0f, s * 9f), new Vector3(s * 34.6f, 1.8f, s * 4f), 3f); a.Crate(s * 32f, s * 0f, 1.1f, 1.8f); });
    }
}
