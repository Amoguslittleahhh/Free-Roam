using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Draws every copy of each street prop / tree / building model with GPU instancing: one draw per material per detail level,
// however many copies are in view. Each prop has three meshes (full, ~1/4, ~1/16 of the triangles) chosen by distance, as a
// person sees less detail farther away; beyond its draw distance a prop is not drawn. Colliders are separate, plain shapes.
// The buildings carry up to 290,000 triangles in 43 materials: theirs come in more steps (Steps), and all shadows are drawn apart, from coarser shapes in as few pieces as possible.
public class PropInstancer : MonoBehaviour
{
    class Kind
    {
        public Mesh[] oL; public int[] oF; public float[] oD; //TEMP
        public Mesh[] lods; public int[] force; public Material[] mats; public float[] lodDist; public float maxDist, radius;
        public readonly List<Matrix4x4> all = new List<Matrix4x4>(); public readonly List<Vector3> pos = new List<Vector3>();
        public readonly List<Cell> cells = new List<Cell>(); public int filed;   // the copies by 108 m squares, so whole squares out of range or out of view are skipped at once
        public List<Matrix4x4>[] bucket; public readonly List<Matrix4x4> shadowNear = new List<Matrix4x4>(), shadowFar = new List<Matrix4x4>(); public Mesh caster; public Material casterMat; public int far = 1; public float near;   // far, near: a prop without a caster throws the shadow of its full shape up to 'near' metres, of level 'far' beyond that and out of view; caster: all opaque parts in one mesh of one material, for the shadows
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
        k = new Kind { lods = pl.lods, force = pl.forceLod, lodDist = pl.lodDistance, maxDist = pl.drawDistance, radius = pl.radius, near = pl.lodDistance.Length > 0 ? pl.lodDistance[0] : 0f };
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
        Steps(k); Caster(k);
        k.bucket = new List<Matrix4x4>[k.lods.Length]; for (int i = 0; i < k.lods.Length; i++) k.bucket[i] = new List<Matrix4x4>();
        kinds[key] = k;
        return k;
    }

    static int Tris(Mesh m, int level) { long n = 0; for (int s = 0; s < m.subMeshCount; s++) n += m.GetLod(s, level).indexCount / 3; return (int)n; }
    // Heavy meshes that hold all their detail levels (a shophouse has 290,000 triangles): the step between the full shape and the next one is used, too, and each from the distance on at which
    // it still has about one triangle for every pixel it covers. The coarser one far away stays where it was (coarser still and the roof tiles go).
    static void Steps(Kind k)
    {
        if (k.force == null || k.force.Length < 2 || k.force[0] != 0 || k.force[1] < 3) return; var m = k.lods[0]; if (Tris(m, 0) < 20000) return;
        var lods = new List<Mesh>(k.lods); var force = new List<int>(k.force); var dist = new List<float>(k.lodDist); int at = 0;
        float From(int L) => 850f * k.radius / Mathf.Sqrt(Tris(m, L)) + k.radius * 0.5f;   // 950 pixels a metre covers at 1 m on a screen 1100 lines high, and a little less
        dist[0] = Mathf.Min(dist[0], From(k.force[1])); if (From(1) < dist[0]) { dist.Insert(at++, From(1)); lods.Insert(at, m); force.Insert(at, 2); }
        k.oL = k.lods; k.oF = k.force; k.oD = k.lodDist; //TEMP
        k.lods = lods.ToArray(); k.force = force.ToArray(); k.lodDist = dist.ToArray(); k.far = 1 + at;
    }
    public static bool Dbg; //TEMP
    // the shadows of an opaque prop of many materials: one mesh, one material, one draw instead of 43
    static void Caster(Kind k)
    {
        var m = k.lods[0]; if (k.mats.Length < 3 || k.force == null || k.force.Length == 0) return; bool twoSided = false;
        foreach (var q in k.mats) { if (q.renderQueue >= 2450 || q.IsKeywordEnabled("_ALPHATEST_ON")) return; twoSided |= q.HasFloat("_Cull") && q.GetFloat("_Cull") < 0.5f; }
        var c = GameKit.ShadowMesh(m, 47000); if (!c) return;
        k.caster = c; k.casterMat = new Material(GameKit.Mat(Color.white, key: "propshadow")) { enableInstancing = true }; if (twoSided) k.casterMat.SetFloat("_Cull", 0f);
    }

    public static bool Add(string key, Vector3 p, Quaternion r, float scale)
    {
        var k = Get(key); if (k == null) return false;
        if (inst == null) inst = new GameObject("PropInstancer").AddComponent<PropInstancer>();
        k.all.Add(Matrix4x4.TRS(p, r, Vector3.one * scale)); k.pos.Add(p + Vector3.up * k.radius * 0.5f * scale);
        return true;
    }

    public const int LAYER = 10;   // the props as the player sees them; the camera of the street reflections gets its own coarse ones (For)
    // the props for another camera, now: every copy within reach in the coarsest shape (its picture is 128 pixels wide)
    public static void For(Camera cam, float reach)
    {
        if (inst == null) return; GeometryUtility.CalculateFrustumPlanes(cam, inst.planes); Vector3 cp = cam.transform.position;
        foreach (var k in kinds.Values)
        {
            if (k == null) continue; if (k.filed != k.pos.Count) File(k); var list = k.shadowFar; list.Clear(); float max = Mathf.Min(reach, k.maxDist), max2 = max * max;
            foreach (var cell in k.cells)
            {
                if (cell.b.SqrDistance(cp) > max2 || !GeometryUtility.TestPlanesAABB(inst.planes, cell.b)) continue;
                foreach (int i in cell.at) { Vector3 p = k.pos[i]; if ((p - cp).sqrMagnitude < max2 && GeometryUtility.TestPlanesAABB(inst.planes, new Bounds(p, Vector3.one * k.radius * 2.4f))) list.Add(k.all[i]); }
            }
            if (list.Count > 0) inst.Draw(k, k.lods.Length - 1, list, ShadowCastingMode.Off, cam, 0, new Bounds(cp, Vector3.one * k.maxDist * 2f));
        }
    }
    void Draw(Kind k, int ml, List<Matrix4x4> list, ShadowCastingMode shadows, Camera only, int layer, Bounds all)
    {
        var mesh = k.lods[ml];
        for (int s = 0; s < mesh.subMeshCount && s < k.mats.Length; s++)
        {
            var rp = new RenderParams(k.mats[s]) { forceMeshLod = k.force != null && ml < k.force.Length ? k.force[ml] : -1, shadowCastingMode = shadows, receiveShadows = true, worldBounds = all, camera = only, layer = layer };
            Batch(rp, mesh, s, list);
        }
    }
    void Batch(in RenderParams rp, Mesh mesh, int s, List<Matrix4x4> list)
    {
        if (list.Count <= 1023) { Graphics.RenderMeshInstanced(rp, mesh, s, list); return; }
        for (int c0 = 0; c0 < list.Count; c0 += 1023)
        {
            int n = Mathf.Min(1023, list.Count - c0); chunk.Clear(); for (int j = 0; j < n; j++) chunk.Add(list[c0 + j]); Graphics.RenderMeshInstanced(rp, mesh, s, chunk);
        }
    }

    readonly Plane[] planes = new Plane[6];
    //TEMP<
    void OldDraw(Camera cam)
    {
        Vector3 cp = cam.transform.position;
        float sd = (GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)?.shadowDistance ?? 70f, shadow2 = sd * sd;
        foreach (var k in kinds.Values)
        {
            if (k == null) continue;
            foreach (var b in k.bucket) b.Clear(); k.shadowFar.Clear();
            float md = k.maxDist * (GraphicsTier.Integrated ? 0.75f : 1f), max2 = md * md;
            if (k.filed != k.pos.Count) File(k);
            foreach (var cell in k.cells)
            {
                float near2 = cell.b.SqrDistance(cp); if (near2 > max2) continue;
                bool seen = GeometryUtility.TestPlanesAABB(planes, cell.b); if (!seen && near2 > shadow2) continue;
                foreach (int i in cell.at)
                {
                    Vector3 p = k.pos[i]; float d2 = (p - cp).sqrMagnitude;
                    if (d2 > max2) continue;
                    if (!seen || !GeometryUtility.TestPlanesAABB(planes, new Bounds(p, Vector3.one * k.radius * 2.4f)))
                    {   // out of view, but its shadow may fall into view: draw it into the shadow maps only
                        if (d2 < shadow2) k.shadowFar.Add(k.all[i]);
                        continue;
                    }
                    int L = 0; while (L < (k.oD ?? k.lodDist).Length && d2 > (k.oD ?? k.lodDist)[L] * (k.oD ?? k.lodDist)[L]) L++;
                    k.bucket[Mathf.Min(L, (k.oL ?? k.lods).Length - 1)].Add(k.all[i]);
                }
            }
            for (int L = 0; L <= (k.oL ?? k.lods).Length; L++)
            {
                bool shadowPass = L == (k.oL ?? k.lods).Length;
                var list = shadowPass ? k.shadowFar : k.bucket[L]; if (list.Count == 0) continue;
                int ml = shadowPass ? Mathf.Min(1, (k.oL ?? k.lods).Length - 1) : L;
                var mesh = (k.oL ?? k.lods)[ml];
                for (int s = 0; s < mesh.subMeshCount && s < k.mats.Length; s++)
                {
                    var rp = new RenderParams(k.mats[s]) { forceMeshLod = (k.oF ?? k.force) != null && ml < (k.oF ?? k.force).Length ? (k.oF ?? k.force)[ml] : -1, shadowCastingMode = shadowPass ? ShadowCastingMode.ShadowsOnly : L < 2 ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, layer = LAYER, worldBounds = new Bounds(cp, Vector3.one * k.maxDist * 2f) };
                    for (int c0 = 0; c0 < list.Count; c0 += 1023)
                    {
                        int n = Mathf.Min(1023, list.Count - c0);
                        if (c0 == 0 && n == list.Count) Graphics.RenderMeshInstanced(rp, mesh, s, list);
                        else { chunk.Clear(); for (int j = 0; j < n; j++) chunk.Add(list[c0 + j]); Graphics.RenderMeshInstanced(rp, mesh, s, chunk); }
                    }
                }
            }
        }
    }
    //TEMP>
    readonly List<Matrix4x4> chunk = new List<Matrix4x4>(1023);
    void LateUpdate()
    {
        using var span = Hitch.Span("props");
        var cam = GameKit.Cam; if (cam == null) return;
        GeometryUtility.CalculateFrustumPlanes(cam, planes);
        if (Dbg) { OldDraw(cam); return; } //TEMP
        Vector3 cp = cam.transform.position;
        float sd = (GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)?.shadowDistance ?? 70f;
        foreach (var k in kinds.Values)
        {
            if (k == null) continue;
            foreach (var b in k.bucket) b.Clear(); k.shadowNear.Clear(); k.shadowFar.Clear();
            float md = k.maxDist * (GraphicsTier.Integrated ? 0.75f : 1f), max2 = md * md, sh = sd + k.radius, shadow2 = sh * sh;
            if (k.filed != k.pos.Count) File(k);
            foreach (var cell in k.cells)
            {
                float near2 = cell.b.SqrDistance(cp); if (near2 > max2) continue;
                bool seen = GeometryUtility.TestPlanesAABB(planes, cell.b); if (!seen && near2 > shadow2) continue;
                foreach (int i in cell.at)
                {
                    Vector3 p = k.pos[i]; float d2 = (p - cp).sqrMagnitude;
                    if (d2 > max2) continue;
                    bool here = seen && GeometryUtility.TestPlanesAABB(planes, new Bounds(p, Vector3.one * k.radius * 2.4f));
                    if (d2 < shadow2) (here && d2 < k.near * k.near ? k.shadowNear : k.shadowFar).Add(k.all[i]);   // in view or not: its shadow may fall into view
                    if (!here) continue;
                    int L = 0; while (L < k.lodDist.Length && d2 > k.lodDist[L] * k.lodDist[L]) L++;
                    k.bucket[Mathf.Min(L, k.lods.Length - 1)].Add(k.all[i]);
                }
            }
            var all = new Bounds(cp, Vector3.one * k.maxDist * 2f);
            for (int L = 0; L < k.lods.Length; L++) if (k.bucket[L].Count > 0) Draw(k, L, k.bucket[L], ShadowCastingMode.Off, null, LAYER, all);
            if (k.caster) { k.shadowFar.AddRange(k.shadowNear); if (k.shadowFar.Count > 0) Batch(new RenderParams(k.casterMat) { shadowCastingMode = ShadowCastingMode.ShadowsOnly, worldBounds = all, layer = LAYER }, k.caster, 0, k.shadowFar); continue; }
            if (k.shadowNear.Count > 0) Draw(k, 0, k.shadowNear, ShadowCastingMode.ShadowsOnly, null, LAYER, all);
            if (k.shadowFar.Count > 0) Draw(k, Mathf.Min(k.far, k.lods.Length - 1), k.shadowFar, ShadowCastingMode.ShadowsOnly, null, LAYER, all);
        }
    }
}
