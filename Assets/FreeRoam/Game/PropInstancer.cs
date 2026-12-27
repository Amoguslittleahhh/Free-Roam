using System.Collections.Generic;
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
        public readonly List<Cell> cells = new List<Cell>(); public int filed;   // the copies by 108 m squares, so whole squares out of range or out of view are skipped at once
        public bool dense; public List<Matrix4x4>[] casts;   // dense: its shadow is thrown by the next coarser level (casts: by that level)
        public List<Matrix4x4>[] bucket, still; public readonly List<Matrix4x4> shadowOnly = new List<Matrix4x4>();   // bucket: in view; still: in view, but their shadows are not; shadowOnly: the other way round
        public readonly List<Bounds> box = new List<Bounds>(); public GameKit.Caster[] caster;   // box: what each copy fills; caster: for the first two detail levels, all solid parts in one mesh for the shadows (null: each part throws its own)
    }
    class Cell { public Bounds b; public readonly List<int> at = new List<int>(); }
    static void File(Kind k)
    {
        const float S = 108f; var map = new Dictionary<Vector2Int, Cell>(); k.cells.Clear(); k.filed = k.pos.Count;
        for (int i = 0; i < k.pos.Count; i++)
        {
            Vector3 p = k.pos[i]; var key = new Vector2Int(Mathf.FloorToInt(p.x / S), Mathf.FloorToInt(p.z / S)); var one = new Bounds(p, Vector3.one * k.radius * 2.4f);
            if (!map.TryGetValue(key, out var c)) { map[key] = c = new Cell { b = one }; k.cells.Add(c); } else c.b.Encapsulate(one);
            c.at.Add(i);
        }
    }
    static readonly Dictionary<string, Kind> kinds = new Dictionary<string, Kind>();
    static PropInstancer inst;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { kinds.Clear(); inst = null; }   // Domain Reload can be off

    static Kind Get(string key)
    {
        if (kinds.TryGetValue(key, out var k)) return k;
        var pf = Resources.Load<GameObject>("Props/" + key + "/" + key);
        var pl = pf ? pf.GetComponent<PropLods>() : null;
        if (pl == null) { kinds[key] = null; return null; }
        k = new Kind { lods = pl.lods, force = pl.forceLod, lodDist = pl.lodDistance, maxDist = pl.drawDistance, radius = pl.radius };
        if (GraphicsTier.Integrated) { k.lodDist = (float[])k.lodDist.Clone(); for (int i = 0; i < k.lodDist.Length; i++) k.lodDist[i] *= k.radius > 6f && pl.materials.Length > 3 ? 0.40f : 0.70f; }
        if (GraphicsTier.Integrated && pl.farMesh && k.force != null && k.lods[0].lodCount > 5) { var m = k.lods[0]; k.lods = new[] { m, m, m, m }; k.force = new[] { 0, 2, 4, 5 }; k.lodDist = new[] { 10f, 24f, 45f }; }   // whole rows of houses: a level of its own for every doubling of the distance   // a house 5.5 m wide with 280 000 triangles 60 m away: several to every pixel
        if (pl.farMesh)
        {   // the last level: flat pictures, with a material of their own
            System.Array.Resize(ref k.lods, k.lods.Length + 1); k.lods[k.lods.Length - 1] = pl.farMesh; System.Array.Resize(ref k.lodDist, k.lodDist.Length + 1); k.lodDist[k.lodDist.Length - 1] = pl.farFrom; k.far = new[] { pl.farMaterial };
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
        k.casts = new List<Matrix4x4>[k.lods.Length]; for (int i = 0; i < k.casts.Length; i++) k.casts[i] = new List<Matrix4x4>(); k.dense = Tris(k, 0) > 8000; k.bucket = new List<Matrix4x4>[k.lods.Length]; k.still = new List<Matrix4x4>[k.lods.Length]; for (int i = 0; i < k.lods.Length; i++) { k.bucket[i] = new List<Matrix4x4>(); k.still[i] = new List<Matrix4x4>(); }
        if (k.mats.Length > 3) { k.caster = new GameKit.Caster[Mathf.Min(2, k.lods.Length)]; for (int i = 0; i < k.caster.Length; i++) k.caster[i] = GameKit.ShadowOf(k.lods[i], k.mats); if (System.Array.IndexOf(k.caster, null) >= 0) k.caster = null; }
        kinds[key] = k;
        return k;
    }

    public static bool Add(string key, Vector3 p, Quaternion r, float scale)
    {
        var k = Get(key); if (k == null) return false;
        if (inst == null) inst = new GameObject("PropInstancer").AddComponent<PropInstancer>();
        var at = Matrix4x4.TRS(p, r, Vector3.one * scale); k.all.Add(at); k.box.Add(GeometryUtility.CalculateBounds(Corners(k.lods[0].bounds), at)); k.pos.Add(p + Vector3.up * k.radius * 0.5f * scale);
        return true;
    }

    static readonly Vector3[] eight = new Vector3[8];
    static Vector3[] Corners(Bounds b) { for (int i = 0; i < 8; i++) eight[i] = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)); return eight; }

    // Can the shadow of what stands in this box fall on something in view? The box is swept along the sunlight down to well below the ground; when that lies wholly behind one side of the view, or beyond the shadow distance, it cannot.
    Vector3 sun, eye; float reach; bool all;
    bool Falls(Bounds b)
    {
        if (all) return true; Vector3 c = b.center, e = b.extents + Vector3.one, way = sun * ((b.max.y + 12f) / -sun.y);
        for (int i = 0; i < 6; i++) { Vector3 n = planes[i].normal; float d = Vector3.Dot(n, c) + planes[i].distance + Mathf.Abs(n.x) * e.x + Mathf.Abs(n.y) * e.y + Mathf.Abs(n.z) * e.z; if (d < 0f && d + Vector3.Dot(n, way) < 0f) return false; }
        var path = new Bounds(c, e * 2f); path.Encapsulate(new Bounds(c + way, e * 2f)); return path.SqrDistance(eye) < reach * reach;
    }

    // a police helicopter at night: its searchlight throws shadows from another side (it arrives from 400 m away, so looking for it twice a second is enough)
    Heli heli; float lookAt;
    bool Searchlight() { if (DayNight.Night01 < 0.25f) return false; if (!heli && Time.unscaledTime > lookAt) { lookAt = Time.unscaledTime + 0.5f; heli = FindAnyObjectByType<Heli>(); } return heli; }

    readonly Plane[] planes = new Plane[6];
    readonly List<Matrix4x4> chunk = new List<Matrix4x4>(1023);
    void LateUpdate()
    {
        using var span = Hitch.Span("props");
        var cam = GameKit.Cam; if (cam == null) return;
        GeometryUtility.CalculateFrustumPlanes(cam, planes);
        Vector3 cp = cam.transform.position;
        float sd = (GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)?.shadowDistance ?? 70f, shadow2 = sd * sd;
        var light = RenderSettings.sun; eye = cp; reach = sd + 2f; sun = light ? light.transform.forward : Vector3.down;
        all = !light || sun.y > -0.03f || Searchlight();   // (the searchlight of the helicopter throws shadows, too)
        Occlusion.Look(cp); Occlusion.Apply(sd);
        foreach (var k in kinds.Values)
        {
            if (k == null) continue; bool apart = k.caster != null;
            foreach (var b in k.bucket) b.Clear(); foreach (var b in k.still) b.Clear(); foreach (var b in k.casts) b.Clear(); k.shadowOnly.Clear(); Bounds reachOf = default, seenOf = default; bool any = false, anySeen = false; int off = Mathf.Min(k.dense ? 2 : 1, k.lods.Length - 1);
            float md = k.maxDist * (GraphicsTier.Integrated ? 0.75f : 1f), max2 = md * md;
            if (k.filed != k.pos.Count) File(k);
            foreach (var cell in k.cells)
            {
                float near2 = cell.b.SqrDistance(cp); if (near2 > max2) continue;
                bool seen = GeometryUtility.TestPlanesAABB(planes, cell.b) && !Occlusion.Hidden(cell.b); if (!seen && near2 > shadow2) continue;
                foreach (int i in cell.at)
                {
                    Vector3 p = k.pos[i]; float d2 = (p - cp).sqrMagnitude;
                    if (d2 > max2) continue;
                    if (!seen || !GeometryUtility.TestPlanesAABB(planes, new Bounds(p, Vector3.one * k.radius * 2.4f)) || Occlusion.Hidden(k.box[i]))
                    {   // out of view (or behind a building), but its shadow may fall into view: draw it into the shadow maps only
                        if (d2 >= shadow2 || !Falls(k.box[i])) continue;
                        if (apart) Cast(k, 1, i); else { k.shadowOnly.Add(k.all[i]); if (any) reachOf.Encapsulate(k.box[i]); else { reachOf = k.box[i]; any = true; } }
                        continue;
                    }
                    int L = 0; while (L < k.lodDist.Length && d2 > k.lodDist[L] * k.lodDist[L]) L++;
                    L = Mathf.Min(L, k.lods.Length - 1); bool falls = (L < 2 || apart && d2 < shadow2) && Falls(k.box[i]); if (apart && falls) { Cast(k, L, i); falls = false; }
                    if (falls && k.dense) { k.casts[Mathf.Min(L + 1, k.lods.Length - 1)].Add(k.all[i]); if (anySeen) seenOf.Encapsulate(k.box[i]); else { seenOf = k.box[i]; anySeen = true; } falls = false; }
                    if (!falls) { k.still[L].Add(k.all[i]); continue; }
                    k.bucket[L].Add(k.all[i]); if (anySeen) seenOf.Encapsulate(k.box[i]); else { seenOf = k.box[i]; anySeen = true; }
                }
            }
            var wide = new Bounds(cp, Vector3.one * k.maxDist * 2f); if (all) reachOf = seenOf = wide;
            for (int L = 0; L < k.lods.Length; L++) { Draw(k, L, k.bucket[L], ShadowCastingMode.On, seenOf); Draw(k, L, k.still[L], ShadowCastingMode.Off, wide); Draw(k, L, k.casts[L], ShadowCastingMode.ShadowsOnly, seenOf); }
            Draw(k, off, k.shadowOnly, ShadowCastingMode.ShadowsOnly, reachOf);
        }
    }
    static long Tris(Kind k, int L) { var m = k.lods[L]; long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += (m.lodCount > 1 ? m.GetLod(s, Mathf.Max(0, Level(k, L))).indexCount : m.GetIndexCount(s)) / 3; return t; }
    static int Level(Kind k, int L) => k.force != null && L < k.force.Length ? k.force[L] : -1;
    // a building's shadow comes from its next coarser level: 280 000 triangles or 45 000, the outline is the same
    static void Cast(Kind k, int L, int i)
    {
        int fine = Mathf.Min(L, k.caster.Length - 1); L = k.lods.Length - (k.far != null ? 2 : 1); Note(k, L, "cast", 1);
        var c = k.caster[fine]; for (int s = 0; s < c.mats.Length; s++) Graphics.RenderMesh(new RenderParams(c.mats[s]) { forceMeshLod = Level(k, L), shadowCastingMode = ShadowCastingMode.ShadowsOnly, worldBounds = k.box[i] }, c.mesh, s, k.all[i]);
    }
    public static Dictionary<string, long> Count;   // debug: triangles by kind and use
    static void Note(Kind k, int L, string use, int n) { if (Count == null) return; string key = k.lods[0].name + " " + use + " L" + L; Count.TryGetValue(key, out long t); Count[key] = t + Tris(k, L) * n; }
    void Draw(Kind k, int L, List<Matrix4x4> list, ShadowCastingMode shadows, Bounds bounds)
    {
        if (list.Count == 0) return; Note(k, L, shadows.ToString(), list.Count); var mesh = k.lods[L];
        var mats = k.far != null && L == k.lods.Length - 1 ? k.far : k.mats;
        for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
        {
            var rp = new RenderParams(mats[s]) { forceMeshLod = Level(k, L), shadowCastingMode = shadows, receiveShadows = true, worldBounds = bounds };
            for (int c0 = 0; c0 < list.Count; c0 += 1023)
            {
                int n = Mathf.Min(1023, list.Count - c0);
                if (c0 == 0 && n == list.Count) Graphics.RenderMeshInstanced(rp, mesh, s, list);
                else { chunk.Clear(); for (int j = 0; j < n; j++) chunk.Add(list[c0 + j]); Graphics.RenderMeshInstanced(rp, mesh, s, chunk); }
            }
        }
    }
}
