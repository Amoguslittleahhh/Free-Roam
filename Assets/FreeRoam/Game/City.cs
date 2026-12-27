using System.Collections.Generic;
using UnityEngine;

// The city: a 16 x 16 grid of 40 m blocks between 14 m roads (two 3.5 m lanes each way). Traffic keeps to the LEFT, as in Singapore.
// Kerbs are 0.15 m, floors 3.2 m, window bays 3 m, lamp posts 8 m, so every size reads true next to a 1.75 m person.
// Everything static is merged into one mesh per material per block; colliders are plain boxes.
public static class City
{
    public const int N = 16;
    public const float BLOCK = 40f, ROAD = 14f, P = BLOCK + ROAD, HALF = N * P / 2f, WALK = 3.5f, KERB = 0.15f, LANE = 3.5f;
    public const bool LeftHandTraffic = true;
    public enum Kind { Buildings, Park, Parking, Plaza, Hospital, Police, GunShop }
    public class Block { public int i, j; public Kind kind; public float x0, z0, x1, z1; public List<Bounds> buildings = new List<Bounds>(); public Vector3 door; }
    public static Block[,] Blocks;
    public static readonly List<Vector3> Lamps = new List<Vector3>();       // lamp head positions
    public static readonly List<Vector3> ParkingSpots = new List<Vector3>(); // xyz, w = heading in degrees packed in a parallel list
    public static readonly List<float> ParkingHeadings = new List<float>();
    public static readonly List<Material> WindowMats = new List<Material>();
    public static Material LampMat, SignalRedA, SignalAmberA, SignalGreenA, SignalRedB, SignalAmberB, SignalGreenB, WalkA, WalkB;
    public static Vector3 HospitalDoor, PoliceDoor, GunShopDoor, PlayerStart;
    static Transform root;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { signalsWere = -1; shopLot = 0; shelterGlass = null; propPf.Clear(); pbrCache.Clear(); Blocks = null; Lamps.Clear(); ParkingSpots.Clear(); ParkingHeadings.Clear(); WindowMats.Clear(); LampMat = SignalRedA = SignalAmberA = SignalGreenA = SignalRedB = SignalAmberB = SignalGreenB = WalkA = WalkB = null; root = null; asphaltM = walkM = kerbM = grassM = roofM = paintW = paintY = poleM = darkM = trunkM = leafM = leafM2 = dirtM = benchM = glassM = signM = redCrossM = policeBlueM = metalM = concreteM = null; }   // Domain Reload can be off: statics would keep destroyed objects from the last Play

    public static float Road(int k) => -HALF + k * P;                         // centre line of road k (k = 0..N)
    public static float BlockMin(int i) => Road(i) + ROAD * 0.5f;
    public static int NearestRoad(float v) => Mathf.Clamp(Mathf.RoundToInt((v + HALF) / P), 0, N);
    public static bool OnRoad(float x, float z)
    {
        if (Mathf.Abs(x) > HALF + ROAD * 0.5f || Mathf.Abs(z) > HALF + ROAD * 0.5f) return false;
        return Mathf.Abs(x - Road(NearestRoad(x))) < ROAD * 0.5f || Mathf.Abs(z - Road(NearestRoad(z))) < ROAD * 0.5f;
    }
    public static bool InIntersection(float x, float z) => Mathf.Abs(x - Road(NearestRoad(x))) < ROAD * 0.5f && Mathf.Abs(z - Road(NearestRoad(z))) < ROAD * 0.5f;
    // the side of the road a driver keeps to: left of the direction of travel
    public static Vector3 KeepSide(Vector3 dir) => LeftHandTraffic ? new Vector3(-dir.z, 0f, dir.x) : new Vector3(dir.z, 0f, -dir.x);

    // ---------- traffic signals: fixed-time plan, the same at every junction ----------
    // axis 0 = traffic moving along x, axis 1 = along z. 24 s green, 3 s amber, 2 s all-red, then the other axis.
    public const float GREEN = 24f, AMBER = 3f, ALLRED = 2f, CYCLE = 2f * (GREEN + AMBER + ALLRED);
    public enum Sig { Green, Amber, Red }
    public static Sig Signal(int axis)
    {
        float t = Mathf.Repeat(Time.time + (axis == 1 ? GREEN + AMBER + ALLRED : 0f), CYCLE);
        return t < GREEN ? Sig.Green : t < GREEN + AMBER ? Sig.Amber : Sig.Red;
    }
    public static float SignalTimeLeft(int axis)
    {
        float t = Mathf.Repeat(Time.time + (axis == 1 ? GREEN + AMBER + ALLRED : 0f), CYCLE);
        return t < GREEN ? GREEN - t : t < GREEN + AMBER ? GREEN + AMBER - t : CYCLE - t;
    }

    static int signalsWere = -1;
    public static void UpdateSignals()
    {
        void Set(Material m, bool on, Color c) { if (m) m.SetColor("_EmissionColor", on ? c * 2.4f : c * 0.02f); }
        var a = Signal(0); var b = Signal(1);
        // pedestrians cross the road that runs along the OTHER axis: they walk while that traffic is held
        bool walkA = b == Sig.Red && SignalTimeLeft(1) > 8f, walkB = a == Sig.Red && SignalTimeLeft(0) > 8f;
        int now = (int)a | (int)b << 2 | (walkA ? 16 : 0) | (walkB ? 32 : 0); if (now == signalsWere || !SignalRedA) return; signalsWere = now;   // the lamps are written only when one changes
        Color R = new Color(1f, 0.008f, 0.004f), A = new Color(1f, 0.30f, 0.004f), G = new Color(0.01f, 1f, 0.36f);   // pure and not too bright: the film curve turns a glaring red into white
        Set(SignalRedA, a == Sig.Red, R); Set(SignalAmberA, a == Sig.Amber, A); Set(SignalGreenA, a == Sig.Green, G);
        Set(SignalRedB, b == Sig.Red, R); Set(SignalAmberB, b == Sig.Amber, A); Set(SignalGreenB, b == Sig.Green, G);
        Set(WalkA, walkA, new Color(0.2f, 1f, 0.4f)); Set(WalkB, walkB, new Color(0.2f, 1f, 0.4f));
    }
    // can a pedestrian walk across a road running along 'roadAxis' now?
    public static bool CanCross(int roadAxis) => Signal(roadAxis) == Sig.Red && SignalTimeLeft(roadAxis) > 6f;

    // ---------- materials ----------
    static Material asphaltM, walkM, kerbM, grassM, roofM, paintW, paintY, poleM, darkM, trunkM, leafM, leafM2, dirtM, benchM, glassM, signM, redCrossM, policeBlueM, metalM, concreteM;

    public static void Build(Transform parent)
    {
        root = new GameObject("City").transform; root.SetParent(parent, false);
        // the stand-in textures are computed in code (over a million noise pixels): only when a photographed ground is missing
        bool photo = Shader.Find("FreeRoam/Ground") is Shader gs && gs && gs.isSupported; foreach (var set in new[] { "Asphalt", "Paving", "Grass", "Concrete" }) photo &= Resources.Load<Material>("PBR/" + set + "/" + set) != null;
        asphaltM = GameKit.Mat(Color.white, 0.18f, 0f, photo ? null : GameKit.Asphalt, key: "asphalt");
        walkM = GameKit.Mat(Color.white, 0.12f, 0f, photo ? null : GameKit.Pavement, key: "walk");
        kerbM = GameKit.Mat(Color.white, 0.1f, 0f, photo ? null : GameKit.Curb, key: "kerb");
        grassM = GameKit.Mat(Color.white, 0.05f, 0f, photo ? null : GameKit.Grass, key: "grass");
        roofM = GameKit.Mat(Color.white, 0.1f, 0f, photo ? null : GameKit.Roof, key: "roof");
        dirtM = GameKit.Mat(Color.white, 0.05f, 0f, photo ? null : GameKit.Dirt, key: "dirt");
        paintW = GameKit.Mat(new Color(0.92f, 0.92f, 0.88f), 0.35f, key: "paintW");
        paintY = GameKit.Mat(new Color(0.95f, 0.75f, 0.1f), 0.35f, key: "paintY");
        poleM = GameKit.Mat(new Color(0.27f, 0.285f, 0.29f), 0.36f, 0.55f, key: "pole");
        darkM = GameKit.Mat(new Color(0.06f, 0.06f, 0.07f), 0.4f, key: "dark");
        trunkM = GameKit.Mat(new Color(0.30f, 0.23f, 0.17f), 0.1f, key: "trunk");
        leafM = GameKit.Mat(new Color(0.17f, 0.33f, 0.12f), 0.15f, key: "leaf");
        leafM2 = GameKit.Mat(new Color(0.24f, 0.40f, 0.14f), 0.15f, key: "leaf2");
        benchM = GameKit.Mat(new Color(0.45f, 0.3f, 0.18f), 0.2f, key: "bench");
        glassM = GameKit.Mat(new Color(0.08f, 0.12f, 0.15f), 0.95f, 0.6f, key: "glass");
        signM = GameKit.Mat(new Color(0.95f, 0.95f, 0.95f), 0.3f, key: "signW");
        redCrossM = GameKit.Glow(new Color(0.85f, 0.05f, 0.05f), new Color(1f, 0.05f, 0.05f) * 1.5f);
        policeBlueM = GameKit.Mat(new Color(0.08f, 0.16f, 0.45f), 0.4f, key: "polblue");
        metalM = GameKit.Mat(new Color(0.6f, 0.62f, 0.64f), 0.6f, 0.8f, key: "metal");
        concreteM = GameKit.Mat(new Color(0.62f, 0.61f, 0.58f), 0.15f, key: "concrete");
        // photographed ground materials where available (tile sizes: road sheet 4 m, pavement 2.4 m, grass 3 m, concrete 3 m)
        // (the Road photograph has its own yellow lines, which ran across every junction: the plain asphalt sheet is used instead)
        asphaltM = CityArt.Ground("Asphalt", 0, new Color(0.62f, 0.62f, 0.63f), 3f, Pbr("Asphalt", 4f, 4f, asphaltM));
        walkM = CityArt.Ground("Paving", 1, new Color(0.80f, 0.84f, 1.02f), 2.4f, Pbr("Paving", 2.4f, 2.4f, walkM));
        grassM = CityArt.Ground("Grass", 2, Color.white, 1.4f, Pbr("Grass", 3f, 3f, grassM));
        var con = Pbr("Concrete", 3f, 3f, concreteM);
        concreteM = CityArt.Ground("Concrete", 3, new Color(0.80f, 0.79f, 0.76f), 1.6f, con); kerbM = CityArt.Ground("Concrete", 3, new Color(0.66f, 0.65f, 0.62f), 1.1f, kerbM);
        roofM = CityArt.Ground("Concrete", 3, new Color(0.46f, 0.455f, 0.44f), 2.2f, roofM); dirtM = CityArt.Ground("Concrete", 3, new Color(0.52f, 0.385f, 0.265f), 1.3f, dirtM);
        paintW = CityArt.Ground("Asphalt", 4, new Color(0.74f, 0.74f, 0.71f), 3f, paintW); paintY = CityArt.Ground("Asphalt", 4, new Color(0.78f, 0.50f, 0.055f), 3f, paintY);
        LampMat = GameKit.Glow(new Color(0.95f, 0.92f, 0.85f), Color.black);
        Color off = Color.black;
        SignalRedA = GameKit.Glow(new Color(0.3f, 0.02f, 0.02f), off); SignalAmberA = GameKit.Glow(new Color(0.3f, 0.18f, 0.02f), off); SignalGreenA = GameKit.Glow(new Color(0.02f, 0.25f, 0.1f), off);
        SignalRedB = GameKit.Glow(new Color(0.3f, 0.02f, 0.02f), off); SignalAmberB = GameKit.Glow(new Color(0.3f, 0.18f, 0.02f), off); SignalGreenB = GameKit.Glow(new Color(0.02f, 0.25f, 0.1f), off);
        WalkA = GameKit.Glow(new Color(0.02f, 0.2f, 0.06f), off); WalkB = GameKit.Glow(new Color(0.02f, 0.2f, 0.06f), off);

        // ground: one asphalt sheet under the whole city, and a grass apron around it
        float E = HALF + ROAD * 0.5f;
        var g = new GameKit.MB(); g.Flat(-E, -E, E, E, 0f, 4f);
        GameKit.Render(root, "asphalt", g.ToMesh("asphalt"), asphaltM, false, true).GetComponent<MeshRenderer>().receiveShadows = true;
        GameKit.Solid(root, new Vector3(-E - 400f, -2f, -E - 400f), new Vector3(E + 400f, 0f, E + 400f), "ground");
        var apron = new GameKit.MB();
        apron.Flat(-E - 400f, -E - 400f, E + 400f, -E, -0.01f, 6f); apron.Flat(-E - 400f, E, E + 400f, E + 400f, -0.01f, 6f);
        apron.Flat(-E - 400f, -E, -E, E, -0.01f, 6f); apron.Flat(E, -E, E + 400f, E, -0.01f, 6f);
        GameKit.Render(root, "apron", apron.ToMesh("apron"), grassM, false, true);
        // the edge of the map: a low wall of trees and an invisible barrier
        {
            float w = E + 25f;
            GameKit.Solid(root, new Vector3(-w - 1, 0, -w - 1), new Vector3(w + 1, 30, -w), "edge");
            GameKit.Solid(root, new Vector3(-w - 1, 0, w), new Vector3(w + 1, 30, w + 1), "edge");
            GameKit.Solid(root, new Vector3(-w - 1, 0, -w), new Vector3(-w, 30, w), "edge");
            GameKit.Solid(root, new Vector3(w, 0, -w), new Vector3(w + 1, 30, w), "edge");
        }

        Blocks = new Block[N, N];
        // special buildings near the middle, a gun shop to the east
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
            {
                var b = new Block { i = i, j = j, x0 = BlockMin(i), z0 = BlockMin(j) };
                b.x1 = b.x0 + BLOCK; b.z1 = b.z0 + BLOCK;
                float r = GameKit.Rf(0f, 1f);
                b.kind = r < 0.12f ? Kind.Park : r < 0.19f ? Kind.Parking : r < 0.23f ? Kind.Plaza : Kind.Buildings;
                Blocks[i, j] = b;
            }
        Blocks[9, 7].kind = Kind.Hospital; Blocks[6, 9].kind = Kind.Police; Blocks[10, 10].kind = Kind.GunShop; Blocks[8, 8].kind = Kind.Plaza; Blocks[7, 8].kind = Kind.Park;

        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) BuildBlock(Blocks[i, j]);
        BuildRoads();
        MergeDistricts(1);
        PlayerStart = new Vector3(Blocks[8, 8].x0 + 20f, KERB + 0.05f, Blocks[8, 8].z0 + 20f);
    }

    // ---------- blocks ----------
    class Chunk
    {
        public readonly Dictionary<Material, GameKit.MB> parts = new Dictionary<Material, GameKit.MB>();
        public GameKit.MB this[Material m] { get { if (!parts.TryGetValue(m, out var mb)) parts[m] = mb = new GameKit.MB(); return mb; } }
        public void Emit(Transform parent, string name)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.isStatic = true;
            foreach (var kv in parts) if (kv.Value.Count > 0) GameKit.Render(go.transform, kv.Key.name, kv.Value.ToMesh(name), kv.Key, true, true);
        }
    }

    static void BuildBlock(Block b)
    {
        var c = new Chunk(); var t = new GameObject($"block_{b.i}_{b.j}").transform; t.SetParent(root, false);
        float x0 = b.x0, z0 = b.z0, x1 = b.x1, z1 = b.z1;
        // raised pavement slab with rounded kerb corners (5 m radius, so turning cars clear them) and a convex collider of the same shape
        var outline = Rounded(x0, z0, x1, z1, CORNER_R, 6);
        var top = c[walkM]; int baseI = top.Count;
        Vector3 cen = new Vector3((x0 + x1) / 2, KERB, (z0 + z1) / 2);
        top.v.Add(cen); top.n.Add(Vector3.up); top.uv.Add(new Vector2(cen.x / 2.4f, cen.z / 2.4f));
        foreach (var q in outline) { top.v.Add(new Vector3(q.x, KERB, q.y)); top.n.Add(Vector3.up); top.uv.Add(new Vector2(q.x / 2.4f, q.y / 2.4f)); }
        for (int q = 0; q < outline.Count; q++) { top.t.Add(baseI); top.t.Add(baseI + 1 + (q + 1) % outline.Count); top.t.Add(baseI + 1 + q); }
        var k = c[kerbM]; float run = 0f;
        for (int q = 0; q < outline.Count; q++)
        {
            Vector2 p0 = outline[q], p1 = outline[(q + 1) % outline.Count]; float len = (p1 - p0).magnitude;
            Vector3 nrm = new Vector3(p1.y - p0.y, 0, -(p1.x - p0.x)).normalized;
            Vector3 A = new Vector3(p0.x, 0, p0.y), B = new Vector3(p1.x, 0, p1.y);
            k.Quad(A, A + Vector3.up * KERB, B + Vector3.up * KERB, B, nrm, new Vector2(run, 0), new Vector2(run, 0.25f), new Vector2(run + len, 0.25f), new Vector2(run + len, 0));
            run += len;
        }
        var slabMesh = new Mesh();
        var sv = new List<Vector3>(); foreach (var q in outline) { sv.Add(new Vector3(q.x, KERB, q.y)); sv.Add(new Vector3(q.x, -0.5f, q.y)); }
        var st = new List<int>(); for (int q = 1; q < outline.Count - 1; q++) { st.Add(0); st.Add(2 * q + 2); st.Add(2 * q); }
        slabMesh.SetVertices(sv); slabMesh.SetTriangles(st, 0);
        var sgo = new GameObject("pavement"); sgo.transform.SetParent(t, false); sgo.isStatic = true;
        var mc = sgo.AddComponent<MeshCollider>(); mc.sharedMesh = slabMesh; mc.convex = true;

        // street trees (rain trees along the kerb, every 13 m) and lamp posts (every 20 m, offset from the trees)
        for (int side = 0; side < 4; side++)
        {
            for (float s = 6f; s < BLOCK - 4f; s += 13f) { var p = Edge(b, side, s, 1.2f); if (!NearCorner(b, p)) Tree(c, t, p); }
            for (float s = 6f; s < BLOCK - 4f; s += 14f) { var p = Edge(b, side, s, 0.5f); Lamp(c, t, p, -Inward(side)); }
            // a litter bin by the crossing at the start of each side, a fire hydrant on alternate sides (roughly every 100 m of kerb)
            { var p = Edge(b, side, 12.5f, 0.75f); if (Place(t, "Bin", p, GameKit.Rf(0f, 360f), 1f, 0.03f) != null) { var bc = GameKit.Solid(t, p + new Vector3(-0.3f, 0f, -0.3f), p + new Vector3(0.3f, 1f, 0.3f), "bin"); } }
            if (side % 2 == 0) { var p = Edge(b, side, 26f, 0.6f); if (Place(t, "Hydrant", p, GameKit.Rf(0f, 360f), 1f, 0.03f) != null) { var hc = GameKit.Solid(t, p + new Vector3(-0.15f, 0f, -0.15f), p + new Vector3(0.15f, 0.8f, 0.15f), "hydrant"); } }
        }
        if (b.kind != Kind.Parking && (b.i * 7 + b.j * 3) % 5 < 2) Shelter(c, t, b, (b.i + b.j) % 4);
        // traffic signal poles on the four corners
        Signals(c, t, b);

        float ix0 = x0 + WALK, iz0 = z0 + WALK, ix1 = x1 - WALK, iz1 = z1 - WALK;
        switch (b.kind)
        {
            case Kind.Park: Park(c, t, ix0, iz0, ix1, iz1); break;
            case Kind.Parking: Parking(c, t, ix0, iz0, ix1, iz1); break;
            case Kind.Plaza: Plaza(c, t, ix0, iz0, ix1, iz1); break;
            case Kind.Hospital: b.door = Special(c, t, b, ix0, iz0, ix1, iz1, 7, new Color(0.93f, 0.93f, 0.92f), redCrossM); HospitalDoor = b.door; break;
            case Kind.Police: b.door = Special(c, t, b, ix0, iz0, ix1, iz1, 5, new Color(0.75f, 0.78f, 0.82f), policeBlueM); PoliceDoor = b.door; break;
            case Kind.GunShop: Lots(c, t, b, ix0, iz0, ix1, iz1); b.door = new Vector3((ix0 + ix1) * 0.5f, KERB, iz0 - 0.5f); GunShopDoor = b.door; Awning(c, b.door, new Color(0.6f, 0.1f, 0.1f)); break;
            default: Lots(c, t, b, ix0, iz0, ix1, iz1); break;
        }
        c.Emit(t, t.name);
    }

    public const float CORNER_R = 5f;
    // a rectangle with rounded corners, counter-clockwise seen from above (x, z)
    static List<Vector2> Rounded(float x0, float z0, float x1, float z1, float r, int seg)
    {
        var o = new List<Vector2>();
        var cs = new[] { new Vector2(x1 - r, z0 + r), new Vector2(x1 - r, z1 - r), new Vector2(x0 + r, z1 - r), new Vector2(x0 + r, z0 + r) };
        float[] start = { -90f, 0f, 90f, 180f };
        for (int c = 0; c < 4; c++)
            for (int i = 0; i <= seg; i++) { float a = (start[c] + 90f * i / seg) * Mathf.Deg2Rad; o.Add(cs[c] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
        return o;
    }

    static Vector3 Inward(int side) => side == 0 ? Vector3.forward : side == 1 ? Vector3.left : side == 2 ? Vector3.back : Vector3.right;
    // a point on the pavement, 'off' metres in from the kerb, 's' metres along side 0 (south), 1 (east), 2 (north), 3 (west)
    static Vector3 Edge(Block b, int side, float s, float off)
    {
        switch (side)
        {
            case 0: return new Vector3(b.x0 + s, KERB, b.z0 + off);
            case 1: return new Vector3(b.x1 - off, KERB, b.z0 + s);
            case 2: return new Vector3(b.x1 - s, KERB, b.z1 - off);
            default: return new Vector3(b.x0 + off, KERB, b.z1 - s);
        }
    }
    static bool NearCorner(Block b, Vector3 p) => (Mathf.Min(p.x - b.x0, b.x1 - p.x) < 6.5f) && (Mathf.Min(p.z - b.z0, b.z1 - p.z) < 6.5f);

    // ---------- 3D-scanned / modelled props (Resources/Props, prepared by PropPrep) ----------
    static readonly Dictionary<string, GameObject> propPf = new Dictionary<string, GameObject>();
    static GameObject PropPrefab(string k) { if (!propPf.TryGetValue(k, out var g)) propPf[k] = g = Resources.Load<GameObject>("Props/" + k + "/" + k); return g; }
    // places a prop; beyond 'cull' of screen height it is not drawn at all (its Mesh LODs already thin it out with distance)
    static Transform Place(Transform t, string k, Vector3 p, float yaw, float scale = 1f, float cull = 0.012f)
    {
        var pf = PropPrefab(k); if (pf == null) return null;
        if (PropInstancer.Add(k, p, Quaternion.Euler(0, yaw, 0), scale)) return t;   // drawn instanced (see PropInstancer)
        var g = Object.Instantiate(pf, t, false); g.name = k;
        g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); g.transform.localScale = Vector3.one * scale; g.isStatic = true;
        var lg = g.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(cull, g.GetComponentsInChildren<Renderer>()) }); lg.RecalculateBounds();
        return g.transform;
    }

    static void Tree(Chunk c, Transform t, Vector3 p, float scale = 1f)
    {
        // street trees: coconut palms; parks: broad shade trees and palms (real models, see CREDITS.md)
        bool shade = scale > 1f && GameKit.R.NextDouble() < 0.45;
        if (Place(t, shade ? "RainTree" : "Palm", p, GameKit.Rf(0f, 360f), (shade ? 1f : 0.9f) * GameKit.Rf(0.85f, 1.15f) * (scale > 1f ? 1.1f : 1f), shade ? 0.03f : 0.025f) != null)
        {
            var tc = new GameObject("tree").AddComponent<CapsuleCollider>(); tc.transform.SetParent(t, false);
            tc.center = p + Vector3.up * 2.5f; tc.radius = shade ? 0.3f : 0.16f; tc.height = 5f; tc.gameObject.isStatic = true;
            return;
        }
        float h = GameKit.Rf(3.2f, 4.5f) * scale, r = GameKit.Rf(2.2f, 3.2f) * scale;
        c[trunkM].Cylinder(p, p + Vector3.up * h, 0.2f * scale, 0.14f * scale, 7, false);
        // spreading umbrella crown, several overlapping lobes
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.047f + GameKit.Rf(0, 0.5f), d = i == 0 ? 0f : r * 0.55f;
            var cc = p + new Vector3(Mathf.Cos(a) * d, h + GameKit.Rf(0.2f, 0.9f), Mathf.Sin(a) * d);
            c[i % 2 == 0 ? leafM : leafM2].Sphere(cc, new Vector3(r * 0.7f, r * 0.42f, r * 0.7f), 8);
        }
        var col = new GameObject("tree").AddComponent<CapsuleCollider>(); col.transform.SetParent(t, false);
        col.center = p + Vector3.up * h * 0.5f; col.radius = 0.22f * scale; col.height = h; col.gameObject.isStatic = true;
    }

    static void Lamp(Chunk c, Transform t, Vector3 p, Vector3 toRoad)
    {
        const float H = 8f;
        c[poleM].Cylinder(p, p + Vector3.up * 0.5f, 0.16f, 0.13f, 10);
        c[poleM].Cylinder(p + Vector3.up * 0.5f, p + Vector3.up * H, 0.09f, 0.06f, 8, false);
        Vector3 top = p + Vector3.up * H, head = top + toRoad * 1.6f;
        c[poleM].Cylinder(top, head + Vector3.up * 0.05f, 0.04f, 0.04f, 6);
        var hm = Matrix4x4.TRS(head - Vector3.up * 0.05f, Quaternion.LookRotation(toRoad), Vector3.one);
        c[poleM].Box(new Vector3(-0.18f, 0f, -0.35f), new Vector3(0.18f, 0.12f, 0.35f), 1, 1, true, true, 0f, hm);
        c[LampMat].Box(new Vector3(-0.15f, -0.02f, -0.3f), new Vector3(0.15f, 0.0f, 0.3f), 1, 1, false, true, 0f, hm);
        Lamps.Add(head - Vector3.up * 0.1f);
        var col = new GameObject("lamp").AddComponent<CapsuleCollider>(); col.transform.SetParent(t, false);
        col.center = p + Vector3.up * H * 0.5f; col.radius = 0.14f; col.height = H; col.gameObject.isStatic = true;
    }

    // a signal pole on each corner: one head facing each approaching road, plus a pedestrian man on each crossing
    static void Signals(Chunk c, Transform t, Block b)
    {
        const float pi = 2.3f;
        var corners = new[] { new Vector3(b.x0 + pi, KERB, b.z0 + pi), new Vector3(b.x1 - pi, KERB, b.z0 + pi), new Vector3(b.x1 - pi, KERB, b.z1 - pi), new Vector3(b.x0 + pi, KERB, b.z1 - pi) };
        foreach (var p in corners)
        {
            if (Mathf.Abs(p.x) > HALF - 1f || Mathf.Abs(p.z) > HALF - 1f) continue;
            c[poleM].Cylinder(p, p + Vector3.up * 3.6f, 0.08f, 0.07f, 8);
            var col = new GameObject("signal").AddComponent<CapsuleCollider>(); col.transform.SetParent(t, false);
            col.center = p + Vector3.up * 1.8f; col.radius = 0.1f; col.height = 3.6f; col.gameObject.isStatic = true;
            // which roads touch this corner: the x road (running along z) on the side away from the block, and the z road
            float sx = p.x < (b.x0 + b.x1) * 0.5f ? -1f : 1f, sz = p.z < (b.z0 + b.z1) * 0.5f ? -1f : 1f;
            // head facing traffic that runs along z (axis 1) and arrives at this corner on its side of the road
            Head(c, p + Vector3.up * 2.6f, new Vector3(0, 0, -sz), 1);
            Head(c, p + Vector3.up * 2.6f, new Vector3(-sx, 0, 0), 0);
            // pedestrian lamps: crossing the z-running road (axis 1) faces along x; crossing the x-running road faces along z
            Walk(c, p + Vector3.up * 2.0f, new Vector3(sx, 0, 0), 1);
            Walk(c, p + Vector3.up * 2.0f, new Vector3(0, 0, sz), 0);
        }
    }
    static void Head(Chunk c, Vector3 at, Vector3 face, int axis)
    {
        var m = Matrix4x4.TRS(at + face * 0.18f, Quaternion.LookRotation(face), Vector3.one);
        c[darkM].Box(new Vector3(-0.17f, 0f, -0.1f), new Vector3(0.17f, 0.95f, 0.1f), 1, 1, true, true, 0f, m);
        var mats = axis == 0 ? new[] { SignalRedA, SignalAmberA, SignalGreenA } : new[] { SignalRedB, SignalAmberB, SignalGreenB };
        for (int i = 0; i < 3; i++)
        {
            float y = 0.78f - i * 0.3f;
            c[mats[i]].Box(new Vector3(-0.1f, y - 0.1f, 0.1f), new Vector3(0.1f, y + 0.1f, 0.13f), 1, 1, false, false, 0f, m);
        }
    }
    static void Walk(Chunk c, Vector3 at, Vector3 face, int roadAxis)
    {
        var m = Matrix4x4.TRS(at + face * 0.12f, Quaternion.LookRotation(face), Vector3.one);
        c[darkM].Box(new Vector3(-0.14f, 0f, -0.06f), new Vector3(0.14f, 0.3f, 0.06f), 1, 1, true, true, 0f, m);
        c[roadAxis == 0 ? WalkA : WalkB].Box(new Vector3(-0.1f, 0.05f, 0.06f), new Vector3(0.1f, 0.25f, 0.08f), 1, 1, false, false, 0f, m);
    }

    static void Park(Chunk c, Transform t, float x0, float z0, float x1, float z1)
    {
        c[grassM].Flat(x0, z0, x1, z1, KERB + 0.01f, 3f);
        float mx = (x0 + x1) * 0.5f, mz = (z0 + z1) * 0.5f;
        c[dirtM].Flat(mx - 1.2f, z0, mx + 1.2f, z1, KERB + 0.02f, 3f);
        c[dirtM].Flat(x0, mz - 1.2f, x1, mz + 1.2f, KERB + 0.02f, 3f);
        for (int k = 0; k < 7; k++)
        {
            var p = new Vector3(GameKit.Rf(x0 + 3, x1 - 3), KERB, GameKit.Rf(z0 + 3, z1 - 3));
            if (Mathf.Abs(p.x - mx) < 3f || Mathf.Abs(p.z - mz) < 3f) continue;
            Tree(c, t, p, GameKit.Rf(1.1f, 1.6f));
        }
        for (int k = 0; k < 4; k++) Bench(c, t, new Vector3(mx + (k < 2 ? -2.2f : 2.2f), KERB, mz + (k % 2 == 0 ? -6f : 6f)), k < 2 ? 90f : -90f);
        // beds of tropical plants (palms, bananas, monstera, ferns) in the four quarters
        for (int k = 0; k < 4; k++) Place(t, "Plants", new Vector3(k < 2 ? GameKit.Rf(x0 + 3f, mx - 4f) : GameKit.Rf(mx + 4f, x1 - 3f), KERB, k % 2 == 0 ? GameKit.Rf(z0 + 3f, mz - 4f) : GameKit.Rf(mz + 4f, z1 - 3f)), GameKit.Rf(0f, 360f), GameKit.Rf(0.8f, 1.2f), 0.02f);
    }
    static void Bench(Chunk c, Transform t, Vector3 p, float yaw)
    {
        if (Place(t, "Bench", p, yaw + 180f, 1f, 0.02f) != null)
        {
            var bc = GameKit.Solid(t, Vector3.zero, Vector3.one, "bench");
            bc.transform.position = p; bc.transform.rotation = Quaternion.Euler(0, yaw, 0); bc.center = new Vector3(0, 0.4f, 0); bc.size = new Vector3(1.7f, 0.8f, 0.5f);
            return;
        }
        var m = Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one);
        c[benchM].Box(new Vector3(-0.8f, 0.42f, -0.22f), new Vector3(0.8f, 0.47f, 0.22f), 1, 1, true, true, 0f, m);
        c[benchM].Box(new Vector3(-0.8f, 0.5f, -0.24f), new Vector3(0.8f, 0.85f, -0.2f), 1, 1, true, true, 0f, m);
        foreach (float x in new[] { -0.7f, 0.7f }) c[poleM].Box(new Vector3(x - 0.03f, 0f, -0.2f), new Vector3(x + 0.03f, 0.42f, 0.2f), 1, 1, true, false, 0f, m);
        var b = GameKit.Solid(t, Vector3.zero, Vector3.one, "bench");
        b.transform.position = p; b.transform.rotation = Quaternion.Euler(0, yaw, 0); b.center = new Vector3(0, 0.4f, 0); b.size = new Vector3(1.6f, 0.8f, 0.45f);
    }

    static void Parking(Chunk c, Transform t, float x0, float z0, float x1, float z1)
    {
        c[asphaltM].Flat(x0, z0, x1, z1, KERB + 0.01f, 4f);
        // bays 2.5 m x 5 m (the standard car park lot), two rows facing a 6 m aisle
        for (int row = 0; row < 2; row++)
        {
            float zr = row == 0 ? z0 + 1f : z1 - 6f;
            for (float x = x0 + 1.5f; x + 2.5f < x1 - 1f; x += 2.5f)
            {
                c[paintW].Flat(x - 0.05f, zr, x + 0.05f, zr + 5f, KERB + 0.02f);
                if (GameKit.Rf(0, 1) < 0.55f) { ParkingSpots.Add(new Vector3(x + 1.25f, KERB + 0.05f, zr + 2.5f)); ParkingHeadings.Add(row == 0 ? 0f : 180f); }
            }
        }
    }

    static void Plaza(Chunk c, Transform t, float x0, float z0, float x1, float z1)
    {
        float mx = (x0 + x1) * 0.5f, mz = (z0 + z1) * 0.5f;
        // a fountain basin with a low wall and water
        c[concreteM].Cylinder(new Vector3(mx, KERB, mz), new Vector3(mx, KERB + 0.5f, mz), 4f, 4f, 24);
        var water = GameKit.Mat(new Color(0.022f, 0.050f, 0.050f), 0.965f, 0f, key: "water");
        c[water].Cylinder(new Vector3(mx, KERB + 0.5f, mz), new Vector3(mx, KERB + 0.52f, mz), 3.7f, 3.7f, 24);
        c[concreteM].Cylinder(new Vector3(mx, KERB, mz), new Vector3(mx, KERB + 2.2f, mz), 0.4f, 0.25f, 12);
        var col = new GameObject("fountain").AddComponent<CapsuleCollider>(); col.transform.SetParent(t, false);
        col.center = new Vector3(mx, KERB + 0.4f, mz); col.radius = 4f; col.height = 0.8f; col.direction = 1; col.gameObject.isStatic = true;
        for (int k = 0; k < 4; k++) { float a = k * Mathf.PI * 0.5f + 0.785f; Tree(c, t, new Vector3(mx + Mathf.Cos(a) * 11f, KERB, mz + Mathf.Sin(a) * 11f), 1.2f); }
        for (int k = 0; k < 4; k++) { float a = k * Mathf.PI * 0.5f; Bench(c, t, new Vector3(mx + Mathf.Cos(a) * 7f, KERB, mz + Mathf.Sin(a) * 7f), -a * Mathf.Rad2Deg + 90f); }
    }

    // ordinary city block: 1, 2 or 4 buildings. Height grows toward the centre of town (a CBD skyline), floors are 3.2 m.
    static void Lots(Chunk c, Transform t, Block b, float x0, float z0, float x1, float z1)
    {
        float dc = new Vector2((x0 + x1) * 0.5f, (z0 + z1) * 0.5f).magnitude / HALF;   // 0 in the middle of town, ~1.4 in the far corners
        int split = GameKit.Rf(0, 1) < 0.35f ? 1 : GameKit.Rf(0, 1) < 0.5f ? 2 : 4;
        var lots = new List<Rect>();
        float gap = 2.5f;   // a service lane between buildings
        if (split == 1) lots.Add(Rect.MinMaxRect(x0, z0, x1, z1));
        else if (split == 2)
        {
            float m = GameKit.Rf(0.4f, 0.6f);
            if (GameKit.Rf(0, 1) < 0.5f) { float xm = Mathf.Lerp(x0, x1, m); lots.Add(Rect.MinMaxRect(x0, z0, xm - gap / 2, z1)); lots.Add(Rect.MinMaxRect(xm + gap / 2, z0, x1, z1)); }
            else { float zm = Mathf.Lerp(z0, z1, m); lots.Add(Rect.MinMaxRect(x0, z0, x1, zm - gap / 2)); lots.Add(Rect.MinMaxRect(x0, zm + gap / 2, x1, z1)); }
        }
        else
        {
            float xm = (x0 + x1) / 2, zm = (z0 + z1) / 2;
            lots.Add(Rect.MinMaxRect(x0, z0, xm - gap / 2, zm - gap / 2)); lots.Add(Rect.MinMaxRect(xm + gap / 2, z0, x1, zm - gap / 2));
            lots.Add(Rect.MinMaxRect(x0, zm + gap / 2, xm - gap / 2, z1)); lots.Add(Rect.MinMaxRect(xm + gap / 2, zm + gap / 2, x1, z1));
        }
        foreach (var r in lots)
        {
            GameKit.Facade f; int floors;
            float roll = GameKit.Rf(0, 1);
            if (dc < 0.35f && roll < 0.7f) { f = roll < 0.45f ? GameKit.Facade.Glass : GameKit.Facade.Stone; floors = GameKit.Ri(14, 46); }
            else if (roll < 0.35f) { f = GameKit.Facade.Housing; floors = GameKit.Ri(10, 26); }
            else if (roll < 0.6f) { f = GameKit.Facade.Brick; floors = GameKit.Ri(3, 8); }
            else if (roll < 0.8f) { f = GameKit.Facade.Shop; floors = GameKit.Ri(2, 5); }
            else { f = GameKit.Facade.Stone; floors = GameKit.Ri(5, 16); }
            if (dc > 0.9f) floors = Mathf.Min(floors, 12);
            // real buildings where they fit: a conservation district of shophouse rows (north-west of the centre, like Chinatown),
            // and five-storey walk-up blocks among the low-rise lots elsewhere
            bool district = (x0 + x1) * 0.5f < -80f && (z0 + z1) * 0.5f > 60f && (z0 + z1) * 0.5f < 330f && (x0 + x1) * 0.5f > -350f;
            if (district && floors <= 16 && Shophouses(t, b, r, x0, z0, x1, z1)) continue;
            if (f == GameKit.Facade.Brick && WalkUp(t, b, r, x0, z0, x1, z1)) continue;
            Building(c, t, b, r, floors, f, GameKit.Ri(0, 6));
        }
    }

    // the street-facing edges of a lot: outward normals of the sides that lie on the block's edge
    static List<(Vector3 n, float len)> Fronts(Rect r, float x0, float z0, float x1, float z1)
    {
        var l = new List<(Vector3, float)>();
        if (Mathf.Abs(r.xMin - x0) < 0.1f) l.Add((Vector3.left, r.height)); if (Mathf.Abs(r.xMax - x1) < 0.1f) l.Add((Vector3.right, r.height));
        if (Mathf.Abs(r.yMin - z0) < 0.1f) l.Add((Vector3.back, r.width)); if (Mathf.Abs(r.yMax - z1) < 0.1f) l.Add((Vector3.forward, r.width));
        l.Sort((a, c) => c.Item2.CompareTo(a.Item2));
        return l;
    }
    static void Solidify(Transform t, Block b, Vector3 centre, Vector3 size, float yaw)
    {
        var box = GameKit.Solid(t, -size * 0.5f, size * 0.5f, "building"); box.transform.position = centre + Vector3.up * size.y * 0.5f; box.transform.rotation = Quaternion.Euler(0, yaw, 0);
        box.gameObject.AddComponent<BulletSurface>().material = Ammo556.Mat.Brick;
        Vector3 w = Quaternion.Euler(0, yaw, 0) * size; w = new Vector3(Mathf.Abs(w.x), size.y, Mathf.Abs(w.z));
        b.buildings.Add(new Bounds(centre + Vector3.up * size.y * 0.5f, w));
        // what it hides for certain: the core behind the five-foot way or balconies, up to the eaves
        float top = size.y * 0.72f; Occlusion.Solids.Add(new Bounds(centre + Vector3.up * top * 0.5f, new Vector3(w.x - 5f, top, w.z - 5f)));
    }
    // a terrace of two-storey shophouses (5.6 m wide, 12.4 m deep) along the lot's main street front, five-foot way to the street
    static bool Shophouses(Transform t, Block b, Rect r, float x0, float z0, float x1, float z1)
    {
        var pf = PropPrefab("Shophouse"); if (pf == null) return false;
        var fr = Fronts(r, x0, z0, x1, z1); if (fr.Count == 0) return false;
        const float W = 5.56f, D = 12.39f, H = 9.5f;
        int placed = 0;
        foreach (var (n, len) in fr)
        {
            int count = Mathf.FloorToInt(len / W); if (count < 2) continue;
            float depthAvail = Mathf.Abs(n.x) > 0.5f ? r.width : r.height; if (depthAvail < D) continue;
            Vector3 along = new Vector3(-n.z, 0, n.x);
            Vector3 edgeMid = new Vector3(r.center.x + n.x * r.width * 0.5f, KERB, r.center.y + n.z * r.height * 0.5f);
            Vector3 rowMid = edgeMid - n * D * 0.5f;
            float yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;
            for (int k = 0; k < count; k++) Place(t, "Shophouse", rowMid + along * ((k - (count - 1) * 0.5f) * W), yaw, 1f, 0.03f);
            Solidify(t, b, rowMid, new Vector3(count * W, H, D), yaw);
            placed++;
            break;   // one terrace per lot; corner lots keep their side yard as a back lane
        }
        return placed > 0;
    }
    // a five-storey walk-up block (22.4 x 13.2 m) facing the street
    static bool WalkUp(Transform t, Block b, Rect r, float x0, float z0, float x1, float z1)
    {
        if (PropPrefab("BlockOld") == null) return false;
        const float W = 22.39f, D = 13.19f, H = 16.5f;
        foreach (var (n, len) in Fronts(r, x0, z0, x1, z1))
        {
            float depthAvail = Mathf.Abs(n.x) > 0.5f ? r.width : r.height;
            if (len < W + 1f || depthAvail < D + 1f) continue;
            Vector3 edgeMid = new Vector3(r.center.x + n.x * r.width * 0.5f, KERB, r.center.y + n.z * r.height * 0.5f);
            Vector3 pos = edgeMid - n * (D * 0.5f + 0.5f);
            float yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;
            Place(t, "BlockOld", pos, yaw, 1f, 0.02f);
            Solidify(t, b, pos, new Vector3(W, H, D), yaw);
            return true;
        }
        return false;
    }

    // photographed PBR materials (ambientCG, CC0; built by TexPrep into Resources/PBR), metres covered by one texture repeat
    static readonly Dictionary<string, float> pbrMetres = new Dictionary<string, float> { { "FacadeBrickRed", 13f }, { "FacadeBrickGrey", 13f }, { "FacadeBrickTan", 13f }, { "FacadeGlass", 24f }, { "FacadeGlassDay", 24f }, { "FacadeOffice", 24f }, { "Road", 4f }, { "Asphalt", 3f }, { "Paving", 2.4f }, { "Concrete", 1.1f }, { "Grass", 1.4f } };
    static readonly Dictionary<string, Material> pbrCache = new Dictionary<string, Material>();
    // a copy of a PBR material whose tiling turns the geometry's UVs (one unit = 'tileU' x 'tileV' metres) into the texture's real size
    static Material Pbr(string name, float tileU, float tileV, Material fallback)
    {
        string key = name + tileU + "x" + tileV;
        if (pbrCache.TryGetValue(key, out var c)) return c;
        var src = Resources.Load<Material>("PBR/" + name + "/" + name);
        if (src == null) return fallback;
        c = new Material(src) { name = key };
        c.SetTextureScale("_BaseMap", new Vector2(tileU / pbrMetres[name], tileV / pbrMetres[name]));
        pbrCache[key] = c; return c;
    }

    static Material FacadeMat(GameKit.Facade f, int variant)
    {
        {   // real photographed facades: red brick, grey brick, tan brick walk-ups and slabs, glass and office curtain walls
            string n = f == GameKit.Facade.Glass ? (variant % 3 == 0 ? "FacadeOffice" : "FacadeGlass") : f == GameKit.Facade.Brick ? "FacadeBrickRed" : f == GameKit.Facade.Shop ? (variant % 2 == 0 ? "FacadeBrickTan" : "FacadeBrickRed") : f == GameKit.Facade.Housing ? "FacadeBrickTan" : (variant % 2 == 0 ? "FacadeBrickGrey" : "FacadeBrickTan");
            var fm = CityArt.Facade(n, new Vector2(GameKit.BAY * 8f / pbrMetres[n], GameKit.FLOOR * 8f / pbrMetres[n])); if (fm != null) return fm;
            var pm = Pbr(n, GameKit.BAY * 8f, GameKit.FLOOR * 8f, null);
            if (pm != null) { if (pm.HasTexture("_EmissionMap") && pm.GetTexture("_EmissionMap") != null && !WindowMats.Contains(pm)) WindowMats.Add(pm); return pm; }
        }
        var tx = GameKit.FacadeTex(f, variant);
        string key = "facade" + f + variant;
        var m = GameKit.Mat(Color.white, f == GameKit.Facade.Glass ? 0.85f : 0.2f, f == GameKit.Facade.Glass ? 0.35f : 0f, tx[0], tx[1], Color.black, key);
        if (!WindowMats.Contains(m)) WindowMats.Add(m);
        return m;
    }

    // ground-floor walls as whole shop units about 4 m wide; uv.x counts 4 per unit to the viewer's right, uv.y is metres above the pavement (see Shop.shader)
    static int shopLot;
    static void ShopWalls(GameKit.MB mb, Vector3 a, Vector3 b)
    {
        int lot = shopLot++ % 40;
        void Wall(int side, Vector3 l, Vector3 r, Vector3 n)
        {
            float w = Vector3.Distance(l, r), u0 = (lot * 40 + side * 10) * 4f, u1 = u0 + Mathf.Clamp(Mathf.RoundToInt(w / 4f), 1, 10) * 4f; float h = b.y - a.y; Vector3 up = Vector3.up * h;
            mb.Quad(l, l + up, r + up, r, n, new Vector2(u0, 0f), new Vector2(u0, h), new Vector2(u1, h), new Vector2(u1, 0f));   // seen from outside: l on the left, r on the right
        }
        Wall(0, new Vector3(b.x, a.y, b.z), new Vector3(a.x, a.y, b.z), Vector3.forward); Wall(1, new Vector3(a.x, a.y, a.z), new Vector3(b.x, a.y, a.z), Vector3.back);
        Wall(2, new Vector3(b.x, a.y, a.z), new Vector3(b.x, a.y, b.z), Vector3.right); Wall(3, new Vector3(a.x, a.y, b.z), new Vector3(a.x, a.y, a.z), Vector3.left);
    }

    // a bus shelter at the kerb: steel frame, glass back, flat roof, bench
    static void Shelter(Chunk c, Transform t, Block b, int side)
    {
        Vector3 p = Edge(b, side, 22.6f, 0.95f), inw = Inward(side); var m = Matrix4x4.TRS(p, Quaternion.LookRotation(inw), Vector3.one);   // local z points away from the road
        c[darkM].Box(new Vector3(-1.7f, 2.45f, -0.75f), new Vector3(1.7f, 2.56f, 0.62f), 1, 1, true, true, 0f, m);
        foreach (float x in new[] { -1.62f, 0f, 1.62f }) c[poleM].Box(new Vector3(x - 0.035f, 0f, 0.48f), new Vector3(x + 0.035f, 2.45f, 0.55f), 1, 1, false, false, 0f, m);
        if (shelterGlass == null) shelterGlass = GameKit.Transparent(new Color(0.55f, 0.65f, 0.66f, 0.16f), 0.96f);
        c[shelterGlass].Box(new Vector3(-1.58f, 0.25f, 0.505f), new Vector3(1.58f, 2.3f, 0.52f), 1, 1, false, false, 0f, m);
        c[metalM].Box(new Vector3(-1.2f, 0.42f, 0.12f), new Vector3(1.2f, 0.47f, 0.44f), 1, 1, true, true, 0f, m); foreach (float x in new[] { -1.0f, 1.0f }) c[poleM].Box(new Vector3(x - 0.025f, 0f, 0.24f), new Vector3(x + 0.025f, 0.42f, 0.32f), 1, 1, false, false, 0f, m);
        var col = GameKit.Solid(t, Vector3.zero, Vector3.one, "shelter"); col.transform.position = p; col.transform.rotation = Quaternion.LookRotation(inw); col.center = new Vector3(0f, 1.2f, 0.34f); col.size = new Vector3(3.3f, 2.4f, 0.46f);
    }
    static Material shelterGlass;

    static void Building(Chunk c, Transform t, Block b, Rect r, int floors, GameKit.Facade f, int variant)
    {
        float h = floors * GameKit.FLOOR, y0 = KERB;
        var mat = FacadeMat(f, variant);
        Vector3 mn = new Vector3(r.xMin, y0, r.yMin), mx = new Vector3(r.xMax, y0 + h, r.yMax);
        // ground floor: shop fronts (4.2 m tall) under the upper floors on commercial buildings
        if (f != GameKit.Facade.Housing && floors > 2)
        {
            var shop = CityArt.Shop();
            if (shop != null) ShopWalls(c[shop], mn, new Vector3(mx.x, y0 + 4.2f, mx.z)); else c[FacadeMat(GameKit.Facade.Shop, variant % 3)].Box(mn, new Vector3(mx.x, y0 + 4.2f, mx.z), GameKit.BAY * 8f, GameKit.FLOOR * 8f, false, false);
            GameKit.Rf(0, 1);   // keeps the city's random sequence as it was
            mn.y = y0 + 4.2f;
            // a canopy over the pavement (shelter from tropical rain)
            c[concreteM].Box(new Vector3(r.xMin - 1.5f, y0 + 3.9f, r.yMin - 1.5f), new Vector3(r.xMax + 1.5f, y0 + 4.2f, r.yMax + 1.5f), 4, 4, true, true);
        }
        else if (f == GameKit.Facade.Housing)
        {
            // void deck: the open ground floor of a housing block, pillars only
            float pillar = 0.6f;
            for (float x = r.xMin; x <= r.xMax - pillar + 0.01f; x += Mathf.Max(3f, (r.width - pillar) / Mathf.Max(1, Mathf.Floor(r.width / 6f))))
                for (float z = r.yMin; z <= r.yMax - pillar + 0.01f; z += Mathf.Max(3f, (r.height - pillar) / Mathf.Max(1, Mathf.Floor(r.height / 6f))))
                    if (x < r.xMin + 0.1f || z < r.yMin + 0.1f || x > r.xMax - pillar - 0.1f || z > r.yMax - pillar - 0.1f || ((int)(x * 7 + z * 3)) % 3 == 0)
                    {
                        c[concreteM].Box(new Vector3(x, y0, z), new Vector3(x + pillar, y0 + 3.6f, z + pillar), 2, 2, false);
                        GameKit.Solid(t, new Vector3(x, y0, z), new Vector3(x + pillar, y0 + 3.6f, z + pillar), "pillar");
                    }
            c[concreteM].Box(new Vector3(r.xMin, y0 + 3.3f, r.yMin), new Vector3(r.xMax, y0 + 3.6f, r.yMax), 2, 2, false, true);
            mn.y = y0 + 3.6f;
        }
        c[mat].Box(mn, mx, GameKit.BAY * 8f, GameKit.FLOOR * 8f, false, false, GameKit.Rf(0, 1));
        // roof: membrane, parapet, plant rooms and water tanks
        c[roofM].Flat(r.xMin, r.yMin, r.xMax, r.yMax, mx.y, 4f);
        float pt = 0.25f, ph = 1.1f;
        c[concreteM].Box(new Vector3(r.xMin, mx.y, r.yMin), new Vector3(r.xMax, mx.y + ph, r.yMin + pt), 3, 3);
        c[concreteM].Box(new Vector3(r.xMin, mx.y, r.yMax - pt), new Vector3(r.xMax, mx.y + ph, r.yMax), 3, 3);
        c[concreteM].Box(new Vector3(r.xMin, mx.y, r.yMin), new Vector3(r.xMin + pt, mx.y + ph, r.yMax), 3, 3);
        c[concreteM].Box(new Vector3(r.xMax - pt, mx.y, r.yMin), new Vector3(r.xMax, mx.y + ph, r.yMax), 3, 3);
        int units = GameKit.Ri(1, 4);
        for (int u = 0; u < units; u++)
        {
            float w = GameKit.Rf(2f, 5f), d = GameKit.Rf(2f, 4f), hh = GameKit.Rf(1.5f, 3.5f);
            float ux = GameKit.Rf(r.xMin + 1.5f, r.xMax - w - 1.5f), uz = GameKit.Rf(r.yMin + 1.5f, r.yMax - d - 1.5f);
            if (r.width < w + 3 || r.height < d + 3) break;
            c[u % 2 == 0 ? concreteM : metalM].Box(new Vector3(ux, mx.y, uz), new Vector3(ux + w, mx.y + hh, uz + d), 2, 2);
        }
        if (floors > 20 && f == GameKit.Facade.Glass)
        {   // aircraft warning light and a crown on the tallest towers
            c[metalM].Cylinder(new Vector3(r.center.x, mx.y, r.center.y), new Vector3(r.center.x, mx.y + 12f, r.center.y), 0.25f, 0.08f, 6);
        }
        GameKit.Solid(t, new Vector3(r.xMin, y0, r.yMin), new Vector3(r.xMax, mx.y, r.yMax), "building").gameObject.AddComponent<BulletSurface>().material = f == GameKit.Facade.Brick ? Ammo556.Mat.Brick : Ammo556.Mat.Concrete;
        b.buildings.Add(new Bounds(new Vector3(r.center.x, mx.y * 0.5f, r.center.y), new Vector3(r.width, mx.y, r.height)));
        if (f != GameKit.Facade.Housing) Occlusion.Solids.Add(new Bounds(new Vector3(r.center.x, mx.y * 0.5f, r.center.y), new Vector3(r.width - 0.3f, mx.y - 0.1f, r.height - 0.3f)));
    }

    // hospital / police station: a wide low building set back behind a forecourt, with its sign over the door
    static Vector3 Special(Chunk c, Transform t, Block b, float x0, float z0, float x1, float z1, int floors, Color wall, Material signMat)
    {
        var r = Rect.MinMaxRect(x0 + 2f, z0 + 8f, x1 - 2f, z1 - 2f);
        float h = floors * GameKit.FLOOR;
        var wm = CityArt.Ground("Concrete", 3, wall * 1.15f, 2.4f, GameKit.Mat(wall, 0.25f, key: "special" + wall));
        var fm = FacadeMat(GameKit.Facade.Glass, 7);
        c[wm].Box(new Vector3(r.xMin, KERB, r.yMin), new Vector3(r.xMax, KERB + h, r.yMax), 4, 4, true);
        c[fm].Box(new Vector3(r.xMin + 3f, KERB + 3.2f, r.yMin - 0.05f), new Vector3(r.xMax - 3f, KERB + h - 1f, r.yMin + 0.01f), GameKit.BAY * 8f, GameKit.FLOOR * 8f, false);
        c[glassM].Box(new Vector3(r.center.x - 2.5f, KERB, r.yMin - 0.06f), new Vector3(r.center.x + 2.5f, KERB + 2.8f, r.yMin), 1, 1, false);
        // sign: red cross / blue panel
        if (signMat == redCrossM)
        {
            c[signMat].Box(new Vector3(r.center.x - 1.5f, KERB + h - 4f, r.yMin - 0.2f), new Vector3(r.center.x + 1.5f, KERB + h - 3f, r.yMin), 1, 1);
            c[signMat].Box(new Vector3(r.center.x - 0.5f, KERB + h - 5f, r.yMin - 0.2f), new Vector3(r.center.x + 0.5f, KERB + h - 2f, r.yMin), 1, 1);
        }
        else c[signMat].Box(new Vector3(r.xMin, KERB + 2.9f, r.yMin - 0.15f), new Vector3(r.xMax, KERB + 3.6f, r.yMin), 1, 1);
        c[concreteM].Flat(x0, z0, x1, r.yMin, KERB + 0.01f, 3f);
        GameKit.Solid(t, new Vector3(r.xMin, KERB, r.yMin), new Vector3(r.xMax, KERB + h, r.yMax), "building");
        b.buildings.Add(new Bounds(new Vector3(r.center.x, h * 0.5f, r.center.y), new Vector3(r.width, h, r.height))); Occlusion.Solids.Add(new Bounds(new Vector3(r.center.x, h * 0.5f, r.center.y), new Vector3(r.width - 0.3f, h, r.height - 0.3f)));
        return new Vector3(r.center.x, KERB, r.yMin - 2f);
    }

    static void Awning(Chunk c, Vector3 door, Color col)
    {
        var m = GameKit.Mat(col, 0.3f, key: "awning" + col);
        c[m].Box(new Vector3(door.x - 3f, KERB + 3f, door.z - 2f), new Vector3(door.x + 3f, KERB + 3.25f, door.z + 0.5f), 1, 1, true, true);
    }

    // ---------- road paint ----------
    // one renderer per material and district of n x n blocks (1: single blocks, so that those behind other buildings can be left out, see Occlusion)
    // (each district keeps its own bounds, so the ones behind the camera are still culled)
    static void MergeDistricts(int n)
    {
        var groups = new Dictionary<(int, int, Material), List<CombineInstance>>();
        var dead = new List<GameObject>();
        foreach (var mr in root.GetComponentsInChildren<MeshRenderer>())
        {
            var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
            if (!mr.transform.parent || !mr.transform.parent.name.StartsWith("block_")) continue;
            var c = mr.bounds.center; int gi = Mathf.FloorToInt((c.x + HALF) / (P * n)), gj = Mathf.FloorToInt((c.z + HALF) / (P * n));
            var key = (gi, gj, mr.sharedMaterial);
            if (!groups.TryGetValue(key, out var l)) groups[key] = l = new List<CombineInstance>();
            l.Add(new CombineInstance { mesh = mf.sharedMesh, transform = mr.transform.localToWorldMatrix });
            dead.Add(mr.gameObject);
        }
        var casts = new Dictionary<(int, int), List<CombineInstance>>(); var dist = new GameObject("districts").transform; dist.SetParent(root, false);
        foreach (var kv in groups)
        {
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, name = $"d{kv.Key.Item1}_{kv.Key.Item2}_{kv.Key.Item3.name}" };
            m.CombineMeshes(kv.Value.ToArray(), true, true);
            bool solid = kv.Key.Item3.renderQueue < 2450; var mr = GameKit.Render(dist, m.name, m, kv.Key.Item3, false, true).GetComponent<MeshRenderer>(); Occlusion.Block(mr); if (!solid) { mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; continue; }
            var at = (kv.Key.Item1, kv.Key.Item2); if (!casts.TryGetValue(at, out var cl)) casts[at] = cl = new List<CombineInstance>(); cl.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity });
        }
        // the shadow of a whole block is one shape without materials (one draw for each shadow cascade instead of one for each of its ten materials)
        foreach (var kv in casts)
        {
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, name = $"shadow{kv.Key.Item1}_{kv.Key.Item2}" }; m.CombineMeshes(kv.Value.ToArray(), true, false); m.tangents = null; m.uv = null; m.colors = null;
            var mr = GameKit.Render(dist, m.name, m, GameKit.Mat(Color.white, key: "shadow2"), true, true).GetComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }
        // the per-block meshes were made at runtime: free them with their objects (otherwise the city sits in memory twice)
        foreach (var g in dead) { var mf = g.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) Object.Destroy(mf.sharedMesh); Object.Destroy(g); }
    }

    static void BuildRoads()
    {
        var c = new Chunk(); var t = new GameObject("roads").transform; t.SetParent(root, false);
        const float Y = 0.012f, LW = 0.12f;   // paint 12 cm wide
        for (int k = 0; k <= N; k++)
        {
            float rc = Road(k);
            for (int s = 0; s < N; s++)
            {
                float a = BlockMin(s), b = a + BLOCK;   // a road segment between two junctions
                // centre: double solid white; lane lines: 3 m dash, 9 m gap... shortened to 2 m / 4 m on city streets
                foreach (var axis in new[] { 0, 1 })
                {
                    void Line(float off, float from, float to)
                    {
                        if (axis == 1) c[paintW].Flat(rc + off - LW / 2, from, rc + off + LW / 2, to, Y);
                        else c[paintW].Flat(from, rc + off - LW / 2, to, rc + off + LW / 2, Y);
                    }
                    Line(-0.12f, a + 11f, b - 11f); Line(0.12f, a + 11f, b - 11f);
                    for (float d = a + 14f; d < b - 14f; d += 6f) { Line(-LANE, d, d + 2f); Line(LANE, d, d + 2f); }
                    // zebra crossings (stripes 0.5 m, 3 m long), stop lines 1.5 m before them, at both ends of the segment
                    for (int e = 0; e < 2; e++)
                    {
                        float z0 = e == 0 ? a + 5.5f : b - 8.5f;
                        for (float x = -ROAD / 2 + 0.5f; x < ROAD / 2 - 0.4f; x += 1f)
                        {
                            if (axis == 1) c[paintW].Flat(rc + x, z0, rc + x + 0.5f, z0 + 3f, Y);
                            else c[paintW].Flat(z0, rc + x, z0 + 3f, rc + x + 0.5f, Y);
                        }
                        float sl = e == 0 ? a + 9.8f : b - 10.1f;
                        // stop line spans only the lanes that arrive at this end
                        Vector3 dir = axis == 1 ? (e == 0 ? Vector3.back : Vector3.forward) : (e == 0 ? Vector3.left : Vector3.right);
                        Vector3 side = KeepSide(dir); float sgn = axis == 1 ? side.x : side.z;
                        float lo = sgn > 0 ? 0.2f : -ROAD / 2 + 0.3f, hi = sgn > 0 ? ROAD / 2 - 0.3f : -0.2f;
                        if (axis == 1) c[paintW].Flat(rc + lo, sl, rc + hi, sl + 0.3f, Y);
                        else c[paintW].Flat(sl, rc + lo, sl + 0.3f, rc + hi, Y);
                    }
                    // yellow kerb lines: no parking on city streets
                    if (axis == 1) { c[paintY].Flat(rc - ROAD / 2 + 0.2f, a + 9f, rc - ROAD / 2 + 0.3f, b - 9f, Y); c[paintY].Flat(rc + ROAD / 2 - 0.3f, a + 9f, rc + ROAD / 2 - 0.2f, b - 9f, Y); }
                    else { c[paintY].Flat(a + 9f, rc - ROAD / 2 + 0.2f, b - 9f, rc - ROAD / 2 + 0.3f, Y); c[paintY].Flat(a + 9f, rc + ROAD / 2 - 0.3f, b - 9f, rc + ROAD / 2 - 0.2f, Y); }
                }
            }
        }
        c.Emit(t, "roads");
    }

    // ---------- queries for people and traffic ----------
    public static Block BlockAt(float x, float z)
    {
        int i = Mathf.FloorToInt((x + HALF - ROAD * 0.5f) / P), j = Mathf.FloorToInt((z + HALF - ROAD * 0.5f) / P);
        if (i < 0 || j < 0 || i >= N || j >= N) return null;
        var b = Blocks[i, j];
        return x >= b.x0 && x <= b.x1 && z >= b.z0 && z <= b.z1 ? b : null;
    }
    public static bool InsideBuilding(Vector3 p, float pad = 0.4f)
    {
        var b = BlockAt(p.x, p.z); if (b == null) return false;
        foreach (var bb in b.buildings) if (p.x > bb.min.x - pad && p.x < bb.max.x + pad && p.z > bb.min.z - pad && p.z < bb.max.z + pad) return true;
        return false;
    }
    // a random point on a pavement, 1.5-2.5 m in from the kerb (where people walk), within a distance band of 'near'
    public static Vector3 SidewalkPoint(Vector3 near, float minD, float maxD, out Block blk, out int side)
    {
        for (int tries = 0; tries < 40; tries++)
        {
            float a = GameKit.Rf(0, Mathf.PI * 2f), d = GameKit.Rf(minD, maxD);
            var q = near + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
            var b = BlockAt(q.x, q.z); if (b == null) continue;
            side = GameKit.Ri(0, 4); blk = b;
            return Edge(b, side, GameKit.Rf(2f, BLOCK - 2f), GameKit.Rf(1.6f, 2.6f));
        }
        blk = null; side = 0; return Vector3.zero;
    }
    public static Vector3 SidewalkEdge(Block b, int side, float s, float off) => Edge(b, side, s, off);
}
