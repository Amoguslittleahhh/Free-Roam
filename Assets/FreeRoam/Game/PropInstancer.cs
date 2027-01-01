using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

// Draws every copy of each street prop / tree / building model with GPU instancing: one draw per material per detail level,
// however many copies are in view. Each prop has three meshes (full, ~1/4, ~1/16 of the triangles) chosen by distance, as a
// person sees less detail farther away; beyond its draw distance a prop is not drawn. Colliders are separate, plain shapes.
// Shadows: only copies whose shadow can fall on something in view are drawn into the shadow maps, and a building of 43 materials goes there in one piece, copy by copy, so each shadow cascade takes only its own.
public class PropInstancer : MonoBehaviour
{
    class Kind
    {
        public Mesh[] lods; public int[] force; public Material[] mats, far; public float[] lodDist; public float maxDist, radius;
        public readonly List<Matrix4x4> all = new List<Matrix4x4>(); public readonly List<Vector3> pos = new List<Vector3>();
        public int filed = -1; public bool dense;        // filed: how many copies the arrays below hold; dense: its shadow is thrown by a coarser level
        public NativeArray<Matrix4x4> at; public NativeArray<float3> p; public NativeArray<Occlusion.Box> fills, cells; public NativeArray<int> first;   // the copies in the order of 108 m squares, so whole squares out of range or out of view are skipped at once
        public NativeArray<float> steps; public NativeList<int> hits; public NativeArray<Matrix4x4> drawn; public NativeArray<int> starts; public NativeList<int2> lone; public NativeArray<float3> ends;
        public void Drop() { if (filed < 0) return; filed = -1; at.Dispose(); p.Dispose(); fills.Dispose(); cells.Dispose(); first.Dispose(); steps.Dispose(); hits.Dispose(); drawn.Dispose(); starts.Dispose(); lone.Dispose(); ends.Dispose(); }
        public readonly List<Bounds> box = new List<Bounds>(); public GameKit.Caster[] caster;   // box: what each copy fills; caster: for the first two detail levels, all solid parts in one mesh for the shadows (null: each part throws its own)
    }
    static void File(Kind k)
    {
        const float S = 108f; k.Drop(); int n = k.filed = k.pos.Count; var map = new Dictionary<Vector2Int, int>(); var cells = new List<(Bounds b, List<int> at)>();
        for (int i = 0; i < n; i++)
        {
            Vector3 p = k.pos[i]; var key = new Vector2Int(Mathf.FloorToInt(p.x / S), Mathf.FloorToInt(p.z / S)); var one = new Bounds(p, Vector3.one * k.radius * 2.4f);
            if (!map.TryGetValue(key, out int c)) { map[key] = c = cells.Count; cells.Add((one, new List<int>())); } else { var x = cells[c]; x.b.Encapsulate(one); cells[c] = x; } cells[c].at.Add(i);
        }
        const Allocator A = Allocator.Persistent; k.at = new NativeArray<Matrix4x4>(n, A); k.p = new NativeArray<float3>(n, A); k.fills = new NativeArray<Occlusion.Box>(n, A); k.cells = new NativeArray<Occlusion.Box>(cells.Count, A); k.first = new NativeArray<int>(cells.Count + 1, A);
        k.steps = new NativeArray<float>(k.lods.Length - 1, A); for (int i = 0; i < k.steps.Length; i++) k.steps[i] = i < k.lodDist.Length ? k.lodDist[i] * k.lodDist[i] : 1e12f; k.hits = new NativeList<int>(n * 2, A); k.drawn = new NativeArray<Matrix4x4>(n * 2, A); k.starts = new NativeArray<int>(4 * MAXL + 1, A); k.lone = new NativeList<int2>(n, A); k.ends = new NativeArray<float3>(4, A);
        int t = 0; for (int c = 0; c < cells.Count; c++) { k.cells[c] = new Occlusion.Box(cells[c].b); k.first[c] = t; foreach (int i in cells[c].at) { k.at[t] = k.all[i]; k.p[t] = k.pos[i]; k.fills[t] = new Occlusion.Box(k.box[i]); t++; } } k.first[cells.Count] = t;
    }
    const int MAXL = 6;

    // Which copies are drawn, at which level, and whose shadow can fall on something in view. Everything about one kind of thing, in machine code (as ordinary script this was the largest single item of a frame).
    [BurstCompile] struct Sort : IJob
    {
        [ReadOnly] public Occlusion.Horizon h; [ReadOnly] public NativeArray<float4> planes; public float3 cp, sun; public float max2, shadow2, reach, radius; public bool all, apart, dense; public int levels, off;
        [ReadOnly] public NativeArray<Matrix4x4> at; [ReadOnly] public NativeArray<float3> p; [ReadOnly] public NativeArray<Occlusion.Box> fills, cells; [ReadOnly] public NativeArray<int> first; [ReadOnly] public NativeArray<float> steps;
        public NativeList<int> hits; public NativeArray<Matrix4x4> drawn; public NativeArray<int> starts; public NativeList<int2> lone; public NativeArray<float3> ends;   // groups: level + 6 x (0 with its shadow, 1 without, 2 shadow alone of what is in view, 3 of what is not); ends: what their shadows come from
        bool InView(float3 c, float3 e) { for (int i = 0; i < 6; i++) if (math.dot(planes[i].xyz, c) + planes[i].w + math.dot(math.abs(planes[i].xyz), e) < 0f) return false; return true; }
        static float Away(float3 lo, float3 hi, float3 q) { float3 d = math.max(0f, math.max(lo - q, q - hi)); return math.dot(d, d); }
        // Can the shadow of what stands in this box fall on something in view? The box is swept along the sunlight down to well below the ground; when that lies wholly behind one side of the view, or beyond the shadow distance, it cannot.
        bool Falls(Occlusion.Box b)
        {
            if (all) return true; float3 c = b.c, e = b.e + 1f, way = sun * ((b.c.y + b.e.y + 12f) / -sun.y);
            for (int i = 0; i < 6; i++) { float3 n = planes[i].xyz; float d = math.dot(n, c) + planes[i].w + math.dot(math.abs(n), e); if (d < 0f && d + math.dot(n, way) < 0f) return false; }
            return Away(math.min(c - e, c + way - e), math.max(c + e, c + way + e), cp) < reach * reach;
        }
        void Add(int group, int i, int side) { hits.Add(group); hits.Add(i); if (side < 0) return; ends[side] = math.min(ends[side], fills[i].c - fills[i].e); ends[side + 1] = math.max(ends[side + 1], fills[i].c + fills[i].e); }
        public void Execute()
        {
            hits.Clear(); lone.Clear(); ends[0] = ends[2] = 1e9f; ends[1] = ends[3] = -1e9f;
            for (int c = 0; c < cells.Length; c++)
            {
                var cell = cells[c]; float near2 = Away(cell.c - cell.e, cell.c + cell.e, cp); if (near2 > max2) continue;
                bool seen = InView(cell.c, cell.e) && !h.Hidden(cell.c, cell.e); if (!seen && near2 > shadow2) continue;
                for (int i = first[c]; i < first[c + 1]; i++)
                {
                    float d2 = math.distancesq(p[i], cp); if (d2 > max2) continue; var box = fills[i];
                    if (!seen || !InView(p[i], radius * 1.2f) || h.Hidden(box.c, box.e))
                    {   // out of view (or behind a building), but its shadow may fall into view: draw it into the shadow maps only
                        if (d2 >= shadow2 || !Falls(box)) continue; if (apart) lone.Add(new int2(i, 1)); else Add(3 * MAXL + off, i, 2); continue;
                    }
                    int L = 0; while (L < steps.Length && d2 > steps[L]) L++;
                    bool falls = (L < 2 || (apart || dense) && d2 < shadow2) && Falls(box);
                    if (falls && apart) { lone.Add(new int2(i, L)); falls = false; }
                    if (falls && dense) { Add(2 * MAXL + math.min(math.max(L + 1, levels - 2), levels - 1), i, 0); falls = false; }
                    Add((falls ? 0 : MAXL) + L, i, falls ? 0 : -1);
                }
            }
            for (int g = 0; g < starts.Length; g++) starts[g] = 0; for (int q = 0; q < hits.Length; q += 2) starts[hits[q] + 1]++; for (int g = 1; g < starts.Length; g++) starts[g] += starts[g - 1];
            var next = new NativeArray<int>(starts.Length, Allocator.Temp); next.CopyFrom(starts); for (int q = 0; q < hits.Length; q += 2) drawn[next[hits[q]]++] = at[hits[q + 1]];
        }
    }
    static readonly Dictionary<string, Kind> kinds = new Dictionary<string, Kind>();
    static PropInstancer inst;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { foreach (var k in kinds.Values) k?.Drop(); kinds.Clear(); inst = null; }   // Domain Reload can be off

    static Kind Get(string key)
    {
        if (kinds.TryGetValue(key, out var k)) return k; string whole = key; int livery = 0; { int q = key.IndexOf('~'); if (q > 0) { livery = int.Parse(key.Substring(q + 1)); key = key.Substring(0, q); } }   // "Shophouse~3": the same model in other colours
        var pf = Resources.Load<GameObject>("Props/" + key + "/" + key);
        var pl = pf ? pf.GetComponent<PropLods>() : null;
        if (pl == null) { kinds[whole] = null; return null; }
        k = new Kind { lods = pl.lods, force = pl.forceLod, lodDist = pl.lodDistance, maxDist = pl.drawDistance, radius = pl.radius };
        if (GraphicsTier.Integrated) { k.lodDist = (float[])k.lodDist.Clone(); for (int i = 0; i < k.lodDist.Length; i++) k.lodDist[i] *= k.radius > 6f && pl.materials.Length > 3 ? 0.40f : 0.70f; }
        if (GraphicsTier.Integrated && pl.farMesh && k.force != null && k.lods[0].lodCount > 5 && key != "Palm") { var m = k.lods[0]; k.lods = new[] { m, m, m, m }; k.force = new[] { 0, 2, 4, 5 }; k.lodDist = new[] { 18f, 28f, 45f }; }   // whole rows of houses: a level of its own for every doubling of the distance   // a house 5.5 m wide with 280 000 triangles 60 m away: several to every pixel
        if (char.IsLower(key[0]) || key is "WoodenTable_03" or "WoodenChair_01") { float q = Mathf.Clamp(k.radius, 0.35f, 2f); if (k.lods.Length == 3) k.lodDist = new[] { 3.5f * q, 13f * q }; k.maxDist = Mathf.Min(k.maxDist, 30f + 45f * q); }   // the small things of the arenas lie about in hundreds: a stack of cases must not weigh more than the house behind it
        if (pl.farMesh)
        {   // the last level: flat pictures, with a material of their own
            System.Array.Resize(ref k.lods, k.lods.Length + 1); k.lods[k.lods.Length - 1] = pl.farMesh; System.Array.Resize(ref k.lodDist, k.lodDist.Length + 1); k.lodDist[k.lodDist.Length - 1] = pl.farFrom; for (int i = 0; i < k.lodDist.Length - 1; i++) k.lodDist[i] = Mathf.Min(k.lodDist[i], pl.farFrom); k.far = new[] { pl.farMaterial };
            if (k.force != null) { System.Array.Resize(ref k.force, k.lods.Length); k.force[k.force.Length - 1] = -1; }
        }
        // instancing-enabled copies of the materials (the imported ones are read-only sub-assets)
        k.mats = new Material[pl.materials.Length];
        for (int i = 0; i < k.mats.Length; i++) {
            var m = k.mats[i] = new Material(pl.materials[i]) { enableInstancing = true };
            if (key == "Palm" || key == "RainTree" || key == "Plants")
            {   // leaves and bark are never metal or glossy (the source files leave both at 1, which turned the trees grey-white under lamps)
                if (m.HasFloat("metallicFactor")) m.SetFloat("metallicFactor", 0f); if (m.HasFloat("roughnessFactor")) m.SetFloat("roughnessFactor", Mathf.Max(m.GetFloat("roughnessFactor"), 0.8f));
                if (key == "RainTree") foreach (var cp in new[] { "baseColorFactor", "_BaseColor" }) if (m.HasColor(cp)) m.SetColor(cp, new Color(0.66f, 0.80f, 0.50f));   // its scan is overexposed: chalky leaves
                if (m.HasFloat("_Metallic")) m.SetFloat("_Metallic", 0f); if (m.HasFloat("_Smoothness")) m.SetFloat("_Smoothness", Mathf.Min(m.GetFloat("_Smoothness"), 0.25f));
            }
        }
        if (livery > 0) Paint(k, pl, key, livery);
        k.dense = Tris(k, 0) > 8000;
        if (k.mats.Length > 3) { k.caster = new GameKit.Caster[Mathf.Min(2, k.lods.Length)]; for (int i = 0; i < k.caster.Length; i++) k.caster[i] = GameKit.ShadowOf(k.lods[i], k.mats); if (System.Array.IndexOf(k.caster, null) >= 0) k.caster = null; }
        kinds[whole] = k;
        return k;
    }
    // ---------- shophouses in colours ----------
    // Each house of a row in its own colours, as in the old quarters of Singapore: plaster, mouldings and shutters. The model's own pictures are blue and rose; they are tinted so that their average comes out as the colour wanted.
    // The model's shop names are left out: every house gets its own (City.ShophouseRow). The flat pictures for far away: Tools/shophouse_colours.py, same colours.
    public const int LIVERIES = 6;
    static readonly (Color wall, Color trim, Color shut)[] Liveries =
    {
        (Rgb(226, 196, 128), Rgb(238, 232, 216), Rgb(74, 110, 96)), (Rgb(214, 152, 140), Rgb(240, 232, 220), Rgb(86, 70, 58)), (Rgb(162, 186, 150), Rgb(236, 232, 214), Rgb(120, 58, 44)),
        (Rgb(232, 226, 210), Rgb(196, 204, 206), Rgb(58, 92, 128)), (Rgb(204, 170, 186), Rgb(244, 240, 236), Rgb(60, 64, 72)), (Rgb(146, 170, 172), Rgb(224, 216, 206), Rgb(70, 92, 96)),
    };
    static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    static void Paint(Kind k, PropLods pl, string key, int livery)
    {
        var (wall, trim, shut) = Liveries[(livery - 1) % LIVERIES]; Color blue = Rgb(146, 170, 172), rose = Rgb(196, 181, 180); var plain = Get(key); if (plain == null) return;
        for (int i = 0; i < k.mats.Length; i++)
        {
            string n = pl.materials[i].name.Replace("Project3", ""), pic = k.mats[i].HasTexture("baseColorTexture") && k.mats[i].GetTexture("baseColorTexture") ? k.mats[i].GetTexture("baseColorTexture").name : ""; Color? to = null, was = rose;
            var box = k.lods[0].GetSubMesh(i).bounds; if (n == "Text" || box.max.z < 3.26f && box.max.y < 2.7f && box.min.y > -0.1f && box.max.z > 0f && box.min.x > -2.2f && box.max.x < 2.2f) /* the names, and the empty room behind the shop front that is put before it */ { Object.Destroy(k.mats[i]); k.mats[i] = null; continue; }
            if (n == "Signboard" || n == "Interior_Wall") { k.mats[i].SetTexture("baseColorTexture", null); k.mats[i].SetColor("baseColorFactor", n == "Signboard" ? Rgb(236, 232, 220) : Rgb(214, 212, 204)); continue; }
            if (pic is "t1" or "t2" or "t10" or "t11") { to = wall; was = blue; } else if (pic is "t6" or "t7") to = shut; else if (pic is "t4" or "t5" or "t8" or "t9" or "t12" or "t13" or "t14" or "t33" or "t34") to = trim;
            if (to == null) { Object.Destroy(k.mats[i]); k.mats[i] = plain.mats[i]; continue; }   // the rest looks the same in every house
            Color a = to.Value.linear, b = was.Value.linear; k.mats[i].SetColor("baseColorFactor", new Color(Mathf.LinearToGammaSpace(a.r / b.r), Mathf.LinearToGammaSpace(a.g / b.g), Mathf.LinearToGammaSpace(a.b / b.b), 1f));
        }
        var flat = Resources.Load<Texture2D>("Props/" + key + "/" + key + "_far_" + livery); if (flat && k.far != null) { var m = new Material(k.far[0]) { enableInstancing = true }; m.SetTexture("_BaseMap", flat); m.mainTexture = flat; k.far = new[] { m }; }
    }

    // A thing made by the program itself (street furniture, see StreetThings): make(level) builds it for level 0, 1 .. dist.Length; dist: metres from which the next level is used; draw: not drawn beyond.
    public static void Define(string key, System.Func<int, Forge> make, float[] dist, float draw)
    {
        if (kinds.TryGetValue(key, out var had) && had != null) return; int n = dist.Length + 1; var k = new Kind { lods = new Mesh[n], lodDist = dist, maxDist = draw / (GraphicsTier.Integrated ? 0.75f : 1f) }; Material[] mats = null;
        for (int i = 0; i < n; i++) { k.lods[i] = make(i).Mesh(key + "_" + i, ref mats); if (i == 0) { k.mats = mats; k.radius = k.lods[0].bounds.extents.magnitude; foreach (var q in mats) q.enableInstancing = true; } } kinds[key] = k;
    }
    public static bool Has(string key) => Get(key) != null;

    // what was there before an arena was put up, and back to it when the arena goes (its things were added last)
    public static Dictionary<string, int> Mark() { var d = new Dictionary<string, int>(); foreach (var q in kinds) if (q.Value != null) d[q.Key] = q.Value.pos.Count; return d; }
    public static void Restore(Dictionary<string, int> d) { foreach (var q in kinds) { var k = q.Value; if (k == null) continue; d.TryGetValue(q.Key, out int n); if (k.pos.Count <= n) continue; k.all.RemoveRange(n, k.all.Count - n); k.box.RemoveRange(n, k.box.Count - n); k.pos.RemoveRange(n, k.pos.Count - n); k.filed = -1; } }
    public static bool Add(string key, Vector3 p, Quaternion r, float scale)
    {
        var k = Get(key); if (k == null) return false;
        if (inst == null) inst = new GameObject("PropInstancer").AddComponent<PropInstancer>();
        var at = Matrix4x4.TRS(p, r, Vector3.one * scale); k.all.Add(at); k.box.Add(GeometryUtility.CalculateBounds(Corners(k.lods[0].bounds), at)); k.pos.Add(p + Vector3.up * k.radius * 0.5f * scale);
        return true;
    }

    static readonly Vector3[] eight = new Vector3[8];
    static Vector3[] Corners(Bounds b) { for (int i = 0; i < 8; i++) eight[i] = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)); return eight; }

    // a police helicopter at night: its searchlight throws shadows from another side (it arrives from 400 m away, so looking for it twice a second is enough)
    Heli heli; float lookAt;
    bool Searchlight() { if (DayNight.Night01 < 0.25f) return false; if (!heli && Time.unscaledTime > lookAt) { lookAt = Time.unscaledTime + 0.5f; heli = FindAnyObjectByType<Heli>(); } return heli; }

    readonly Plane[] planes = new Plane[6];
    NativeArray<float4> sides; void OnDestroy() { if (sides.IsCreated) sides.Dispose(); foreach (var k in kinds.Values) k?.Drop(); }
    void LateUpdate()
    {
        using var span = Hitch.Span("props");
        var cam = GameKit.Cam; if (cam == null) return;
        GeometryUtility.CalculateFrustumPlanes(cam, planes);
        Vector3 cp = cam.transform.position;
        float sd = (GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)?.shadowDistance ?? 70f, shadow2 = sd * sd;
        var light = RenderSettings.sun; Vector3 sun = light ? light.transform.forward : Vector3.down;
        bool search = Searchlight(); float cast = light && light.shadows == LightShadows.None && !search ? 0f : sd; shadow2 = cast * cast;   // no shadows, nothing to prepare for them
        bool all = !light || sun.y > -0.03f || search;   // (the searchlight of the helicopter throws shadows, too)
        if (!sides.IsCreated) sides = new NativeArray<float4>(6, Allocator.Persistent); for (int i = 0; i < 6; i++) sides[i] = new float4(planes[i].normal, planes[i].distance);
        Occlusion.Look(cp); Occlusion.Apply(sd);
        foreach (var k in kinds.Values)
        {
            if (k == null) continue; bool apart = k.caster != null; float md = k.maxDist * (GraphicsTier.Integrated ? 0.75f : 1f); if (k.filed != k.pos.Count) File(k);
            new Sort
            {
                h = Occlusion.View, planes = sides, cp = cp, sun = sun, max2 = md * md, shadow2 = shadow2, reach = cast > 0f ? cast + 2f : 0f, radius = k.radius, all = all, apart = apart, dense = k.dense, levels = k.lods.Length, off = Mathf.Min(k.dense ? 9 : 1, k.lods.Length - 1),
                at = k.at, p = k.p, fills = k.fills, cells = k.cells, first = k.first, steps = k.steps, hits = k.hits, drawn = k.drawn, starts = k.starts, lone = k.lone, ends = k.ends
            }.Run();
            var wide = new Bounds(cp, Vector3.one * k.maxDist * 2f); Bounds seenOf = wide, reachOf = wide; if (!all) { seenOf.SetMinMax(k.ends[0], k.ends[1]); reachOf.SetMinMax(k.ends[2], k.ends[3]); }
            for (int q = 0; q < k.lone.Length; q++) Cast(k, k.lone[q].y, k.lone[q].x);
            for (int g = 0; g < 4 * MAXL; g++) { int n = k.starts[g + 1] - k.starts[g]; if (n > 0) Draw(k, g % MAXL, k.starts[g], n, g < MAXL ? ShadowCastingMode.On : g < 2 * MAXL ? ShadowCastingMode.Off : ShadowCastingMode.ShadowsOnly, g < MAXL || g / MAXL == 2 ? seenOf : g < 2 * MAXL ? wide : reachOf); }
        }
    }
    static long Tris(Kind k, int L) { var m = k.lods[L]; long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += (m.lodCount > 1 ? m.GetLod(s, Mathf.Max(0, Level(k, L))).indexCount : m.GetIndexCount(s)) / 3; return t; }
    static int Level(Kind k, int L) => k.force != null && L < k.force.Length ? k.force[L] : -1;
    // a building's shadow comes from its next coarser level: 280 000 triangles or 45 000, the outline is the same
    static void Cast(Kind k, int L, int i)
    {
        int fine = Mathf.Min(L, k.caster.Length - 1); L = k.lods.Length - (k.far != null ? 2 : 1); Note(k, L, "cast", 1);
        var c = k.caster[fine]; for (int s = 0; s < c.mats.Length; s++) Graphics.RenderMesh(new RenderParams(c.mats[s]) { forceMeshLod = Level(k, L), shadowCastingMode = ShadowCastingMode.ShadowsOnly, worldBounds = new Bounds(k.fills[i].c, k.fills[i].e * 2f) }, c.mesh, s, k.at[i]);
    }
    public static Dictionary<string, long> Count;   // debug: triangles by kind and use
    static void Note(Kind k, int L, string use, int n) { if (Count == null) return; string key = k.lods[0].name + " " + use + " L" + L; Count.TryGetValue(key, out long t); Count[key] = t + Tris(k, L) * n; }
    void Draw(Kind k, int L, int from, int n, ShadowCastingMode shadows, Bounds bounds)
    {
        Note(k, L, shadows.ToString(), n); var mesh = k.lods[L]; var mats = k.far != null && L == k.lods.Length - 1 ? k.far : k.mats;
        for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
        {
            if (mesh.GetSubMesh(s).indexCount == 0 || !mats[s]) continue;
            var rp = new RenderParams(mats[s]) { forceMeshLod = Level(k, L), shadowCastingMode = shadows, receiveShadows = true, worldBounds = bounds };
            for (int c = 0; c < n; c += 1023) Graphics.RenderMeshInstanced(rp, mesh, s, k.drawn, Mathf.Min(1023, n - c), from + c);
        }
    }
}
