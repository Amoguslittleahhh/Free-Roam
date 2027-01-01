using System.Collections.Generic;
using UnityEngine;

// The city: a 22 x 22 grid of 48 m blocks between 14 m roads (two 3.5 m lanes each way), its middle at 0,0. Traffic keeps to the LEFT, as in Singapore.
// Kerbs are 0.15 m, floors 3.2 m, window bays 3 m, lamp posts 8 m, so every size reads true next to a 1.75 m person.
// Everything static is merged into one mesh per material per block; colliders are plain boxes that stand where something is drawn.
// This file: the grid, signals, materials, pavements, roads and questions about places. CityParts: the builder's tools. CityDistricts: what stands where. CityHomes, CityPlaces, CityYards: the buildings. CityEdge: sea, canal and barriers around it.
public static partial class City
{
    public const int N = 22;
    public const float BLOCK = 48f, ROAD = 14f, P = BLOCK + ROAD, HALF = N * P / 2f, WALK = 7.5f, KERB = 0.15f, LANE = 3.5f;
    // the 7.5 m between the kerb and a building, measured in from the kerb: a green strip with trees, lamps and shelters; a cycle path (2 m, both ways); a footpath (3 m)
    public const float GREEN_W = 2.2f, CYCLE0 = 2.2f, CYCLE1 = 4.2f, FOOT0 = 4.5f, FOOT1 = 7.5f, FOOTLO = 4.9f, FOOTHI = 7.0f;   // FOOTLO..FOOTHI: where people walk
    public const bool LeftHandTraffic = true;
    public enum Kind { Buildings, Park, Parking, Plaza, Yard, Camp }
    // drives: where cars drive in over the kerb, in metres along a side; buildings: what stands on the block, for the map; walls: what one cannot walk through at street level (the pillars and the lift lobby of a block of flats, not the open deck between them)
    public class Block { public int i, j; public Kind kind; public Area area; public float x0, z0, x1, z1; public readonly List<Bounds> buildings = new List<Bounds>(); public readonly List<Rect> walls = new List<Rect>(); public readonly List<(int side, float from, float to)> drives = new List<(int, float, float)>(); }
    public static Block[,] Blocks;
    public static readonly List<Vector3> Lamps = new List<Vector3>();       // lamp head positions
    public static readonly List<Vector3> ParkingSpots = new List<Vector3>(); // xyz, w = heading in degrees packed in a parallel list
    public static readonly List<float> ParkingHeadings = new List<float>();
    public static readonly List<Material> WindowMats = new List<Material>();
    public static Material LampMat;
    public static Vector3 HospitalDoor, PoliceDoor, GunShopDoor, PlayerStart;   // the main hospital, the police headquarters, the first gun dealer
    public static Block Start => Blocks[N / 2, N / 2];   // the plaza in the middle of town where the player begins
    // where buses halt: 'at' is the point on the pavement at the kerb, 'travel' the direction of the lane beside it
    public struct BusStop { public Vector3 at, travel; public string name; public Block block; }
    public static readonly List<BusStop> BusStops = new List<BusStop>();
    // the elevated railway runs above these roads: a loop along the roads 5 and 17 in both directions, between those two
    public const int METRO_A = 5, METRO_B = 17;
    static Transform root;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics()
    {   // Domain Reload can be off: statics would keep destroyed objects from the last Play
        BusStops.Clear(); shopLot = 0; shelterGlass = null; propPf.Clear(); pbrCache.Clear(); Blocks = null; Lamps.Clear(); ParkingSpots.Clear(); ParkingHeadings.Clear(); WindowMats.Clear(); holes.Clear(); cellars.Clear(); edges.Clear(); edge = null; details.Clear(); bulk.Clear(); bulkNext = 0; detailNext = 0; TankSpots.Clear(); BusBays.Clear();
        stripM = markM = null; ringSolid = null; plots.Clear(); LampMat = asphaltM = walkM = grassM = paintW = paintY = paintM = waterM = null; drum = null; root = null; HospitalDoor = PoliceDoor = GunShopDoor = PlayerStart = Vector3.zero; wetAt = 0f; ResetPlan();
    }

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

    // ---------- traffic signals: every junction has its own clock and answers to who is coming (Life/Signals.cs) ----------
    // axis 0 = traffic moving along x, axis 1 = along z. 'at': the junction meant (any point near it). Without it the answer is that of a fixed plan which no junction follows any more: always say where.
    public const float GREEN = 24f, AMBER = 3f, ALLRED = 2f, CYCLE = 2f * (GREEN + AMBER + ALLRED);
    public enum Sig { Green, Amber, Red }
    public static Sig Signal(int axis, Vector3? at = null)
    {
        if (at.HasValue) return Signals.State(axis, at.Value); float t = Mathf.Repeat(Time.time + (axis == 1 ? GREEN + AMBER + ALLRED : 0f), CYCLE);
        return t < GREEN ? Sig.Green : t < GREEN + AMBER ? Sig.Amber : Sig.Red;
    }
    public static float SignalTimeLeft(int axis, Vector3? at = null)
    {
        if (at.HasValue) return Signals.TimeLeft(axis, at.Value); float t = Mathf.Repeat(Time.time + (axis == 1 ? GREEN + AMBER + ALLRED : 0f), CYCLE);
        return t < GREEN ? GREEN - t : t < GREEN + AMBER ? GREEN + AMBER - t : CYCLE - t;
    }

    // the lamps built into the poles are dark lenses; those that are lit near the player are drawn by Signals
    static readonly Color[] lens = { new Color(0.3f, 0.02f, 0.02f), new Color(0.3f, 0.18f, 0.02f), new Color(0.02f, 0.25f, 0.1f), new Color(0.02f, 0.2f, 0.06f) };   // red, amber, green, the green man
    public static void UpdateSignals() => Signals.Tick();
    // can a pedestrian at 'at' walk across the road running along 'roadAxis' now? (asking presses the button at the crossing)
    public static bool CanCross(int roadAxis, Vector3? at = null) => at.HasValue ? Signals.Cross(roadAxis, at.Value) : Signal(roadAxis) == Sig.Red && SignalTimeLeft(roadAxis) > 6f;

    // ---------- materials ----------
    static Material asphaltM, walkM, grassM, paintW, paintY, waterM;   // paintM (CityParts) carries every other colour

    static void MakeMaterials()
    {
        // the stand-in textures are computed in code (over a million noise pixels): only when a photographed ground is missing
        bool photo = Shader.Find("FreeRoam/Ground") is Shader gs && gs && gs.isSupported; foreach (var set in new[] { "Asphalt", "Paving", "Grass", "Concrete" }) photo &= Resources.Load<Material>("PBR/" + set + "/" + set) != null;
        asphaltM = GameKit.Mat(Color.white, 0.18f, 0f, photo ? null : GameKit.Asphalt, key: "asphalt"); walkM = GameKit.Mat(Color.white, 0.12f, 0f, photo ? null : GameKit.Pavement, key: "walk"); grassM = GameKit.Mat(Color.white, 0.05f, 0f, photo ? null : GameKit.Grass, key: "grass");
        paintW = GameKit.Mat(new Color(0.92f, 0.92f, 0.88f), 0.35f, key: "paintW"); paintY = GameKit.Mat(new Color(0.95f, 0.75f, 0.1f), 0.35f, key: "paintY");
        // photographed ground materials where available (tile sizes: road sheet 4 m, pavement 2.4 m, grass 3 m)
        // (the Road photograph has its own yellow lines, which ran across every junction: the plain asphalt sheet is used instead)
        asphaltM = CityArt.Ground("Asphalt", 0, new Color(0.62f, 0.62f, 0.63f), 3f, Pbr("Asphalt", 4f, 4f, asphaltM));
        walkM = CityArt.Ground("Paving", 1, new Color(0.80f, 0.84f, 1.02f), 2.4f, Pbr("Paving", 2.4f, 2.4f, walkM));
        grassM = CityArt.Ground("Grass", 2, Color.white, 1.4f, Pbr("Grass", 3f, 3f, grassM));
        paintW = CityArt.Ground("Asphalt", 4, new Color(0.74f, 0.74f, 0.71f), 3f, paintW); paintY = CityArt.Ground("Asphalt", 4, new Color(0.78f, 0.50f, 0.055f), 3f, paintY);
        StreetMaterials(); paintM = CityArt.Paint(); waterM = GameKit.Mat(new Color(0.022f, 0.050f, 0.050f), 0.965f, 0f, key: "water"); LampMat = GameKit.Glow(new Color(0.95f, 0.92f, 0.85f), Color.black); LampMat.name = "lamps"; StreetThings.Define();
        WindowMats.Add(CityArt.Letters(true));   // signs light up with the windows
    }

    public static void Build(Transform parent)
    {
        root = new GameObject("City").transform; root.SetParent(parent, false); MakeMaterials();
        Blocks = new Block[N, N];
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
            {
                var b = new Block { i = i, j = j, x0 = BlockMin(i), z0 = BlockMin(j), area = AreaOf(i, j) };
                b.x1 = b.x0 + BLOCK; b.z1 = b.z0 + BLOCK; Blocks[i, j] = b;
            }
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) BuildBlock(Blocks[i, j]);
        BuildRoads(); BuildEdge();   // (last: the ground needs to know where steps lead down through it)
        Metro.Build(root);   // (TRANSPORT: the railway above the roads 5 and 17)
        MergeDistricts(1);
        PlayerStart = new Vector3(Start.x0 + 20f, KERB + 0.05f, Start.z0 + 8f);
    }

    // called every frame (Game.Update): small things far away are left out, and whoever went over the edge of the city is brought back
    static float wetAt;
    public static void Tick(Player p)
    {
        var cam = GameKit.Cam; if (cam) ShowDetails(cam.transform.position, p ? p.Zoom : 1f);
        if (!p || Time.time < wetAt) return; wetAt = Time.time + 0.25f; Vector3 at = p.Where; float E = HALF + ROAD * 0.5f;
        if (at.y > -0.9f || Mathf.Abs(at.x) < E && Mathf.Abs(at.z) < E || Game.Over) return;
        wetAt = Time.time + 2f; float lim = E + 2.5f; Vector3 dry = new Vector3(Mathf.Clamp(at.x, -lim, lim), 0.1f, Mathf.Clamp(at.z, -lim, lim));
        p.MoveTo(dry, Mathf.Atan2(-dry.x, -dry.z) * Mathf.Rad2Deg); Hud.Toast("You climbed back up to the road", Hud.Note.Info);
    }

    // ---------- pavements ----------
    // the ground of a block itself: StreetGround.cs. Steps to a basement leave a hole in it
    static readonly List<Rect> holes = new List<Rect>(), cellars = new List<Rect>();   // cellars: rooms under the pavement (the solid ground is left out there)
    // a rectangle without the holes in it, as rectangles
    static List<Rect> Around(Rect r, List<Rect> cuts)
    {
        var l = new List<Rect> { r }; foreach (var h in cuts)
        {
            var next = new List<Rect>(); foreach (var q in l)
            {
                if (!q.Overlaps(h)) { next.Add(q); continue; } float z0 = Mathf.Max(q.yMin, h.yMin), z1 = Mathf.Min(q.yMax, h.yMax);
                if (h.yMin > q.yMin) next.Add(Rect.MinMaxRect(q.xMin, q.yMin, q.xMax, h.yMin)); if (h.yMax < q.yMax) next.Add(Rect.MinMaxRect(q.xMin, h.yMax, q.xMax, q.yMax));
                if (h.xMin > q.xMin) next.Add(Rect.MinMaxRect(q.xMin, z0, h.xMin, z1)); if (h.xMax < q.xMax) next.Add(Rect.MinMaxRect(h.xMax, z0, q.xMax, z1));
            }
            l = next;
        }
        return l;
    }

    static void BuildBlock(Block b)
    {
        var o = new Work { b = b, t = new GameObject($"lot_{b.i}_{b.j}").transform }; o.t.SetParent(root, false); int places = Places.All.Count;
        Fill(o); b.drives.AddRange(o.gaps); plots.Clear();        // the buildings (CityDistricts)
        for (int k = 0; k < 4; k++) if (Metro.Keeps(b, k)) o.gaps.Add((k, -2f, BLOCK + 2f));   // (TRANSIT: the stairs, lifts, lamps and racks of a station stand on this green strip)
        Kerbside(o, places); Poles(o); Pavement(o); PathSigns(o); o.c.Emit(o.t, o.t.name);
    }

    // does the railway run above the street on this side of the block?
    static bool Rail(Block b, int side) { int road = side == 0 ? b.j : side == 1 ? b.i + 1 : side == 2 ? b.j + 1 : b.i, along = side % 2 == 0 ? b.i : b.j; return (road == METRO_A || road == METRO_B) && along >= METRO_A && along < METRO_B; }
    // street trees and lamp posts (about every 20 m; the middle of a side stays clear, because that is where most doors are), a litter bin, a hydrant and here and there a bus stop. Where cars drive in and out of a yard the kerb is left free.
    static void Kerbside(Work o, int firstPlace)
    {
        var b = o.b; bool Free(int side, float s, float r) { foreach (var g in o.gaps) if (g.side == side && s > g.from - r && s < g.to + r) return false; return true; }
        for (int side = 0; side < 4; side++)
        {
            bool rail = Rail(b, side);   // no trees under the railway, and lamps that stay below its deck and clear of its legs (in the middle and at the ends of a block)
            Vector3 toRoad = -Inward(side); var face = Quaternion.LookRotation(toRoad); int pick = Mix(b.i, b.j, side); string kind = Avenue(b, side, out bool broad);
            if (!rail) foreach (float s in new[] { 15.6f, 21.5f, 38f }) if (Free(side, s, 1f)) { float turn = GameKit.Rf(0f, 360f), size = GameKit.Rf(0.85f, 1.15f); if (!broad) Plant(o, kind, Edge(b, side, s, 1.15f), turn, size); }
            if (!rail && broad) foreach (float s in new[] { 15.8f, 33.2f }) if (Free(side, s, 1f)) Plant(o, kind, Edge(b, side, s, 1.1f), 0f, 0.92f + 0.16f * ((pick >> 3) % 8) / 8f, toRoad);
            if (rail) { if (Free(side, 16f, 0.6f)) Lamp(o, Edge(b, side, 16f, 0.5f), toRoad, 6.4f); if (Free(side, 34f, 0.6f)) Lamp(o, Edge(b, side, 34f, 0.5f), toRoad, 6.4f); }
            else foreach (float s in new[] { 11f, 37f }) { float q = Free(side, s, 0.6f) ? s : Free(side, s + 6f, 0.6f) ? s + 6f : Free(side, s - 4.5f, 0.6f) ? s - 4.5f : -1f; if (q > 0f) Lamp(o, Edge(b, side, q, 0.5f), toRoad, 8f); }
            // a litter bin by the crossing at the start of each side, a fire hydrant on alternate sides (roughly every 100 m of kerb)
            if (Free(side, 12.5f, 0.5f)) { var p = Edge(b, side, 12.5f, 0.85f); GameKit.Rf(0f, 360f); PropInstancer.Add("s_bin", p, face, 1f); o.Box(p + new Vector3(-0.25f, 0f, -0.25f), p + new Vector3(0.25f, 1f, 0.25f), Hard.Scenery); }
            if (side % 2 == 0 && Free(side, 32.2f, 0.4f)) { float turn = GameKit.Rf(0f, 360f); var p = Edge(b, side, broad ? 30.4f : 32.2f, 0.6f); if (Place(o.t, "Hydrant", p, turn, 1f, 0.03f) != null) o.Box(p + new Vector3(-0.15f, 0f, -0.15f), p + new Vector3(0.15f, 0.8f, 0.15f), Hard.Scenery); }
            if (rail) { Bed(17.4f, 21.0f, "NestFern", 0.9f, 1.15f); if (pick % 2 == 0) Bed(34.8f, 36.3f, "Heliconia", 0.75f, 1.15f); continue; }   // what grows in the shade of the deck
            // what grows between the trees: beds of low shrubs; what belongs to a street: a sign, racks, a post box, a railing by the crossing
            void Bed(float s0, float s1, string what, float step, float off) { if (!Free(side, s0, 0.3f) || !Free(side, s1, 0.3f) || !Free(side, (s0 + s1) * 0.5f, (s1 - s0) * 0.5f)) return; plots.Add((side, s0, s1, Lay.Bed)); int n = Mathf.Max(1, Mathf.RoundToInt((s1 - s0) / step)); for (int i = 0; i < n; i++) PropInstancer.Add(what, Edge(b, side, s0 + (i + 0.5f) * (s1 - s0) / n, off + ((i * 7 + pick) % 3 - 1) * 0.06f) + Vector3.up * 0.01f, Quaternion.Euler(0f, what == "Hedge" ? face.eulerAngles.y : (i * 97 + pick) % 360, 0f), 0.88f + (i * 5 + pick) % 5 * 0.05f); }
            string low = (pick >> 2) % 4 == 0 ? "Ixora" : (pick >> 2) % 4 == 1 ? "Hedge" : (pick >> 2) % 4 == 2 ? "Heliconia" : "Bougainvillea"; if (pick % 5 != 4) { Bed(17.4f, 21.0f, low, low == "Hedge" ? 1f : 0.75f, 1.15f); if (pick % 5 < 3) Bed(34.8f, 36.3f, low, low == "Hedge" ? 1f : 0.75f, 1.15f); }
            if (pick % 3 == 0 && Free(side, 10.2f, 0.3f)) { var p = Edge(b, side, 10.2f, 0.45f); int what = pick / 3 % 6; PropInstancer.Add("s_sign" + (what < 3 ? 1 : what == 3 ? 4 : what == 4 ? 0 : 11), p, face, 1f); o.Post(p, 0.05f, 2.6f); }
            if (pick % 4 == 1 && Free(side, 23.5f, 2f)) { var p = Edge(b, side, 23.5f, 1.1f); PropInstancer.Add("s_rack", p, face, 1f); Vector3 al = face * Vector3.right * 1.7f, dp = toRoad * 0.38f, h = new Vector3(Mathf.Abs(al.x + dp.x), 0f, Mathf.Abs(al.z + dp.z)); o.Box(p - h, p + h + Vector3.up * 0.85f, Hard.Scenery); }
            if (pick % 11 == 2 && Free(side, 13.9f, 0.5f)) { var p = Edge(b, side, 13.9f, 1.75f); PropInstancer.Add("s_postbox", p, Quaternion.LookRotation(toRoad), 1f); o.Post(p, 0.28f, 1.4f); }
        }
        if ((b.i * 7 + b.j * 3) % 5 >= 2) return;
        for (int k = 0; k < 4; k++) { int side = (b.i + b.j + k) % 4; if (Free(side, STOP, 3.4f) || k == 3 && Free(side, STOP, 2.2f)) { Shelter(o, side, firstPlace); break; } }
    }
    // a number that looks like chance but belongs to the place: the city is the same every time, and nothing else of it moves
    static int Mix(int i, int j, int k) { unchecked { uint h = (uint)(i * 73856093) ^ (uint)(j * 19349663) ^ (uint)(k * 83492791); h ^= h >> 13; h *= 1274126177; return (int)((h ^ h >> 16) & 0x7fffffff); } }
    // the trees of one side of a street: one kind for a whole street, as the parks department plants them. broad: a crown that reaches over the road (two to a side); the others stand closer
    static string Avenue(Block b, int side, out bool broad)
    {
        int road = side == 0 ? b.j : side == 1 ? b.i + 1 : side == 2 ? b.j + 1 : b.i, pick = Mix(road, side % 2, 7); bool shore = road == 0 || road == N; broad = false;
        var look = b.area != null ? b.area.look : Look.Towers; if (shore || look == Look.Harbour || look == Look.Waterfront) { if (shore || pick % 2 == 0) return "Palm"; }
        broad = true; switch (look)
        {
            case Look.Shophouses: case Look.Market: broad = false; return pick % 2 == 0 ? "SeaApple" : "Frangipani";
            case Look.Towers: case Look.Civic: case Look.Business: case Look.Hills: return pick % 3 == 0 ? "RainB" : pick % 3 == 1 ? "RainA" : "AngsanaA";
            case Look.Port: case Look.Workshops: return pick % 2 == 0 ? "AngsanaB" : "RainB";
            default: int q = pick % 5; if (q == 3) { broad = false; return "SeaApple"; } return q == 0 ? "RainA" : q == 1 ? "AngsanaA" : q == 2 ? "Flame" : "AngsanaB";
        }
    }
    static void Plant(Work o, string kind, Vector3 p, float yaw, float size, Vector3? toRoad = null)
    {
        if (kind == "Palm") { if (Place(o.t, "Palm", p, yaw, 0.9f * size, 0.025f) != null) o.Post(p, 0.16f, 5f); return; }
        if (!PropInstancer.Add(kind, p, toRoad.HasValue ? Quaternion.LookRotation(toRoad.Value) * Quaternion.Euler(0f, (yaw + Mix((int)p.x, (int)p.z, 3)) % 24 - 12f, 0f) : Quaternion.Euler(0f, yaw, 0f), size)) return; o.Post(p, kind.StartsWith("Rain") ? 0.38f : kind == "Frangipani" ? 0.16f : 0.27f, 4f);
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

    // ---------- 3D-scanned / modelled props (Resources/Props, prepared by PropPrep) ----------
    static readonly Dictionary<string, GameObject> propPf = new Dictionary<string, GameObject>();
    static GameObject PropPrefab(string k) { if (!propPf.TryGetValue(k, out var g)) { string q = k.IndexOf('~') > 0 ? k.Substring(0, k.IndexOf('~')) : k; propPf[k] = g = Resources.Load<GameObject>("Props/" + q + "/" + q); } return g; }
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

    static void Tree(Work o, Vector3 p, float scale = 1f)
    {
        // gardens and parks: whatever grows there, each in its own size (the draws from the city's own chance stay as they were, or every building would change)
        bool shade = scale > 1f && GameKit.R.NextDouble() < 0.45; float turn = GameKit.Rf(0f, 360f), size = GameKit.Rf(0.85f, 1.15f); int pick = Mix(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z), 5);
        string kind = shade ? pick % 3 == 0 ? "RainC" : pick % 3 == 1 ? "AngsanaB" : "Flame" : pick % 4 == 0 ? "Palm" : pick % 4 == 1 ? "Frangipani" : pick % 4 == 2 ? "SeaApple" : "Palm"; if (Metro.Over(p, 9.5f)) return; if (PropInstancer.Has(kind)) { Plant(o, kind, p, turn, size * (kind == "RainC" ? 0.72f : 1f)); return; }
        float h = GameKit.Rf(3.2f, 4.5f) * scale, r = GameKit.Rf(2.2f, 3.2f) * scale; var q = o.c[paintM]; int n = q.uv.Count; q.Cylinder(p, p + Vector3.up * h, 0.2f * scale, 0.14f * scale, 7, false); int m = q.uv.Count;
        // spreading umbrella crown, several overlapping lobes
        for (int i = 0; i < 6; i++) { float a = i * 1.047f + GameKit.Rf(0, 0.5f), d = i == 0 ? 0f : r * 0.55f; q.Sphere(p + new Vector3(Mathf.Cos(a) * d, h + GameKit.Rf(0.2f, 0.9f), Mathf.Sin(a) * d), new Vector3(r * 0.7f, r * 0.42f, r * 0.7f), 8); }
        for (int i = n; i < q.uv.Count; i++) q.uv[i] = CityArt.Code(i < m ? WOOD : HEDGE, 0f); o.Post(p, 0.22f * scale, h);
    }

    static void Lamp(Work o, Vector3 p, Vector3 toRoad, float H)
    {
        if (Metro.Over(p, 5f)) return;
        bool low = H < 7f; float h = low ? 6.4f : 8.6f, reach = low ? 1.5f : 2.3f; PropInstancer.Add(low ? "s_lamp_low" : "s_lamp", p, Quaternion.LookRotation(toRoad), 1f); Lamps.Add(p + toRoad * (reach + 0.35f) + Vector3.up * (h + 0.30f)); o.Post(p, 0.14f, h);
    }

    // a signal pole on each corner: heads for the two roads, one on an arm over the lanes, and the men for both crossings (StreetThings.Signal; Signals lights them)
    static void Poles(Work o)
    {
        const float d = StreetThings.POLE; var b = o.b; foreach (var (p, yaw) in new[] { (new Vector3(b.x0 + d, KERB, b.z0 + d), 0f), (new Vector3(b.x1 - d, KERB, b.z0 + d), 270f), (new Vector3(b.x1 - d, KERB, b.z1 - d), 180f), (new Vector3(b.x0 + d, KERB, b.z1 - d), 90f) }) { PropInstancer.Add("s_signal", p, Quaternion.Euler(0f, yaw, 0f), 1f); o.Post(p, 0.13f, 6f); }
    }

    static void Bench(Work o, Vector3 p, float yaw)
    {
        yaw = Mathf.Round(yaw / 90f) * 90f; bool ew = Mathf.RoundToInt(Mathf.Abs(yaw) / 90f) % 2 == 1; Vector3 half = ew ? new Vector3(0.25f, 0f, 0.85f) : new Vector3(0.85f, 0f, 0.25f);
        PropInstancer.Add("s_seat", p, Quaternion.Euler(0f, yaw, 0f), 1f);
        o.Box(p - half, p + half + Vector3.up * 0.8f, Hard.Scenery); Peds.Bench(p, yaw);
    }

    const float STOP = 27.4f;   // where along a block a bus stops: past the railway's leg in the middle
    // a bus shelter at the kerb: steel frame, glass back, flat roof, bench, and the stop's sign
    static void Shelter(Work o, int side, int firstPlace)
    {
        var c = o.c; var b = o.b; Vector3 p = Edge(b, side, STOP, 1.22f), inw = Inward(side); var m = Matrix4x4.TRS(p, Quaternion.LookRotation(inw), Vector3.one);   // local z points away from the road
        PropInstancer.Add("s_shelter", p, Quaternion.LookRotation(-inw), 1f); plots.Add((side, STOP - 3.4f, STOP + 3.4f, Lay.Foot)); Vector3 pole = p - Quaternion.LookRotation(-inw) * Vector3.right * 4.1f - inw * 0.75f; PropInstancer.Add("s_sign9", pole, Quaternion.LookRotation(-inw), 1f); o.Post(pole, 0.05f, 2.7f);
        void Solid(Vector3 lo, Vector3 hi) { Vector3 a = m.MultiplyPoint3x4(lo), z = m.MultiplyPoint3x4(hi); o.Box(Vector3.Min(a, z), Vector3.Max(a, z), Hard.Scenery); }
        Solid(new Vector3(-2.75f, 0f, 0.58f), new Vector3(2.75f, 2.45f, 0.66f)); Solid(new Vector3(2.92f, 0f, -0.62f), new Vector3(3.08f, 2.15f, 0.62f)); Solid(new Vector3(-1.5f, 0f, 0.12f), new Vector3(1.9f, 0.47f, 0.48f));
        // named after what stands on the block, or else after the two streets
        bool ns = side % 2 == 1; int road = side == 0 ? b.j : side == 1 ? b.i + 1 : side == 2 ? b.j + 1 : b.i, cross = ns ? b.j : b.i; string name = null;
        for (int i = firstPlace; i < Places.All.Count; i++) { var pl = Places.All[i]; if (!pl.secret && !pl.Home) { name = pl.name; break; } }
        if (name == null) name = Nav.Road(road, ns) + " by " + Nav.Road(cross, !ns); foreach (var s in BusStops) if (s.name == name) { name = Nav.Road(road, ns) + " by " + Nav.Road(cross, !ns); break; }
        foreach (float e in new[] { -1f, 1f }) CityArt.Write(c.Small(CityArt.Letters(true)), name, CityArt.WHITE, p + Vector3.up * 2.58f + inw * e * 0.935f, inw * e, Vector3.Cross(Vector3.up, -inw * e), 0.075f, 5.6f, 0.5f);   // its name on the edge of the roof, for those who wait and those who come
        BusStops.Add(new BusStop { at = Edge(b, side, STOP, 0.3f), travel = new Vector3(inw.z, 0f, -inw.x), name = name, block = b });
    }
    static Material shelterGlass;

    // photographed PBR materials (ambientCG, CC0; built by TexPrep into Resources/PBR), metres covered by one texture repeat. Facades: width and height of a repeat, chosen so that a storey is 3.2 m and a bay about 3 m
    static readonly Dictionary<string, float> pbrMetres = new Dictionary<string, float> { { "Asphalt", 3f }, { "Paving", 2.4f }, { "Grass", 1.4f } };
    static readonly Dictionary<string, Vector2> facadeMetres = new Dictionary<string, Vector2> { { "FacadeBrickRed", new Vector2(18f, 19.2f) }, { "FacadeBrickGrey", new Vector2(18f, 19.2f) }, { "FacadeBrickTan", new Vector2(18f, 19.2f) }, { "FacadeGlass", new Vector2(24f, 32f) }, { "FacadeOffice", new Vector2(24f, 25.6f) } };
    static readonly Dictionary<string, Material> pbrCache = new Dictionary<string, Material>();
    // a copy of a PBR material whose tiling turns the geometry's UVs (one unit = 'tileU' x 'tileV' metres) into the texture's real size
    static Material Pbr(string name, float tileU, float tileV, Material fallback)
    {
        string key = name + tileU + "x" + tileV; if (pbrCache.TryGetValue(key, out var c)) return c;
        var src = Resources.Load<Material>("PBR/" + name + "/" + name); if (src == null) return fallback;
        Vector2 size = facadeMetres.TryGetValue(name, out var f) ? f : Vector2.one * pbrMetres[name]; c = new Material(src) { name = key }; c.SetTextureScale("_BaseMap", new Vector2(tileU / size.x, tileV / size.y)); pbrCache[key] = c; return c;
    }

    static Material FacadeMat(GameKit.Facade f, int variant)
    {
        {   // real photographed facades: red brick, grey brick, tan brick walk-ups and slabs, glass and office curtain walls
            string n = f == GameKit.Facade.Glass ? (variant % 3 == 0 ? "FacadeOffice" : "FacadeGlass") : f == GameKit.Facade.Brick ? "FacadeBrickRed" : f == GameKit.Facade.Shop ? (variant % 2 == 0 ? "FacadeBrickTan" : "FacadeBrickRed") : f == GameKit.Facade.Housing ? "FacadeBrickTan" : (variant % 2 == 0 ? "FacadeBrickGrey" : "FacadeBrickTan");
            string key = "wall " + n; if (pbrCache.TryGetValue(key, out var had) && had) return had;
            var size = facadeMetres[n]; var fm = CityArt.Facade(n, new Vector2(GameKit.BAY * 8f / size.x, GameKit.FLOOR * 8f / size.y)); if (fm != null) return pbrCache[key] = fm;
            var pm = Pbr(n, GameKit.BAY * 8f, GameKit.FLOOR * 8f, null);
            if (pm != null) { if (pm.HasTexture("_EmissionMap") && pm.GetTexture("_EmissionMap") != null && !WindowMats.Contains(pm)) WindowMats.Add(pm); return pbrCache[key] = pm; }
        }
        var tx = GameKit.FacadeTex(f, variant); var m = GameKit.Mat(Color.white, f == GameKit.Facade.Glass ? 0.85f : 0.2f, f == GameKit.Facade.Glass ? 0.35f : 0f, tx[0], tx[1], Color.black, "facade" + f + variant); if (!WindowMats.Contains(m)) WindowMats.Add(m); return m;
    }

    // ground-floor walls as whole shop units about 4 m wide; uv.x counts 4 per unit to the viewer's right, uv.y is metres above the pavement (see Shop.shader)
    static int shopLot;

    // ---------- road paint ----------
    // one renderer per material and district of n x n blocks (1: single blocks, so that those behind other buildings can be left out, see Occlusion)
    // (each district keeps its own bounds, so the ones behind the camera are still culled)
    // (the blocks themselves come out merged, see Chunk.Emit; this is for what others hang under a parent named "block_...")
    static void MergeDistricts(int n)
    {
        var groups = new Dictionary<(int, int, Material), List<CombineInstance>>();
        var dead = new List<GameObject>();
        for (int k = 0; k < root.childCount; k++) if (!root.GetChild(k).name.StartsWith("lot_")) foreach (var mr in root.GetChild(k).GetComponentsInChildren<MeshRenderer>())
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
        var t = new GameObject("roads").transform; t.SetParent(root, false); var pieces = new Chunk[16]; for (int i = 0; i < 16; i++) pieces[i] = new Chunk();   // in 16 pieces, so that what lies behind the camera is left out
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
                    var c = pieces[Mathf.Min(3, k * 4 / N) * (axis == 1 ? 1 : 4) + s * 4 / N * (axis == 1 ? 4 : 1)];
                    void Line(float off, float from, float to)
                    {
                        if (axis == 1) c[paintW].Flat(rc + off - LW / 2, from, rc + off + LW / 2, to, Y);
                        else c[paintW].Flat(from, rc + off - LW / 2, to, rc + off + LW / 2, Y);
                    }
                    Line(-0.12f, a + 11f, b - 11f); Line(0.12f, a + 11f, b - 11f);
                    for (float d = a + 14f; d < b - 14f; d += 6f) { Line(-LANE, d, d + 2f); Line(LANE, d, d + 2f); }
                    CrossRoad(c, axis, k, s, rc, a, b, Y);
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
                    if (axis == 1) { c[paintY].Flat(rc - ROAD / 2 + 0.44f, a + 9f, rc - ROAD / 2 + 0.54f, b - 9f, Y); c[paintY].Flat(rc + ROAD / 2 - 0.54f, a + 9f, rc + ROAD / 2 - 0.44f, b - 9f, Y); }
                    else { c[paintY].Flat(a + 9f, rc - ROAD / 2 + 0.44f, b - 9f, rc - ROAD / 2 + 0.54f, Y); c[paintY].Flat(a + 9f, rc + ROAD / 2 - 0.54f, b - 9f, rc + ROAD / 2 - 0.44f, Y); }
                }
            }
        }
        for (int i = 0; i <= N; i++) for (int j = 0; j <= N; j++) if (BoxJunction(i, j)) YellowBox(pieces[Mathf.Min(3, i * 4 / N) + Mathf.Min(3, j * 4 / N) * 4], Road(i), Road(j), Y);
        for (int i = 0; i < 16; i++) pieces[i].Emit(t, "roads" + i, false);
    }

    // ---------- queries for people and traffic ----------
    // the block this point belongs to, also when it lies on the road
    public static Block BlockNear(Vector3 p) => BlockAt(p.x, p.z) ?? Blocks[Mathf.Clamp(Mathf.FloorToInt((p.x + HALF) / P), 0, N - 1), Mathf.Clamp(Mathf.FloorToInt((p.z + HALF) / P), 0, N - 1)];
    // metres along side 0 (south), 1 (east), 2 (north), 3 (west): the other way round of SidewalkEdge
    public static float AlongSide(Block b, int side, Vector3 p) => side == 0 ? p.x - b.x0 : side == 1 ? p.z - b.z0 : side == 2 ? b.x1 - p.x : b.z1 - p.z;
    public static Block BlockAt(float x, float z)
    {
        int i = Mathf.FloorToInt((x + HALF - ROAD * 0.5f) / P), j = Mathf.FloorToInt((z + HALF - ROAD * 0.5f) / P);
        if (i < 0 || j < 0 || i >= N || j >= N) return null;
        var b = Blocks[i, j];
        return x >= b.x0 && x <= b.x1 && z >= b.z0 && z <= b.z1 ? b : null;
    }
    // is there a wall (or a pillar, a counter, a fence) at this spot? Under a block of flats, in an arcade or an open hall one can walk.
    public static bool InsideBuilding(Vector3 p, float pad = 0.4f)
    {
        var b = BlockAt(p.x, p.z); if (b == null) return false;
        for (int i = 0; i < b.walls.Count; i++) { var r = b.walls[i]; if (p.x > r.xMin - pad && p.x < r.xMax + pad && p.z > r.yMin - pad && p.z < r.yMax + pad) return true; }
        return false;
    }
    // a random point on a footpath, within a distance band of 'near'
    public static Vector3 SidewalkPoint(Vector3 near, float minD, float maxD, out Block blk, out int side)
    {
        for (int tries = 0; tries < 40; tries++)
        {
            float a = GameKit.Rf(0, Mathf.PI * 2f), d = GameKit.Rf(minD, maxD);
            var q = near + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
            var b = BlockAt(q.x, q.z); if (b == null) continue;
            side = GameKit.Ri(0, 4); blk = b;
            return Edge(b, side, GameKit.Rf(2f, BLOCK - 2f), GameKit.Rf(FOOTLO, FOOTHI));
        }
        blk = null; side = 0; return Vector3.zero;
    }
    public static Vector3 SidewalkEdge(Block b, int side, float s, float off) => Edge(b, side, s, off);
}
