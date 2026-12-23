using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Draws every copy of each street prop / tree / building model with GPU instancing: one draw per material per detail level,
// however many copies are in view. Each prop has three meshes (full, ~1/4, ~1/16 of the triangles) chosen by distance, as a
// person sees less detail farther away; beyond its draw distance a prop is not drawn. Colliders are separate, plain shapes.
public class PropInstancer : MonoBehaviour
{
    class Kind
    {
        public Mesh[] lods; public int[] force; public Material[] mats; public float[] lodDist; public float maxDist, radius;
        public readonly List<Matrix4x4> all = new List<Matrix4x4>(); public readonly List<Vector3> pos = new List<Vector3>();
        public readonly List<Cell> cells = new List<Cell>(); public int filed;   // the copies by 108 m squares, so whole squares out of range or out of view are skipped at once
        public List<Matrix4x4>[] bucket; public readonly List<Matrix4x4> shadowOnly = new List<Matrix4x4>();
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
        k.bucket = new List<Matrix4x4>[k.lods.Length]; for (int i = 0; i < k.lods.Length; i++) k.bucket[i] = new List<Matrix4x4>();
        kinds[key] = k;
        return k;
    }

    public static bool Add(string key, Vector3 p, Quaternion r, float scale)
    {
        var k = Get(key); if (k == null) return false;
        if (inst == null) inst = new GameObject("PropInstancer").AddComponent<PropInstancer>();
        k.all.Add(Matrix4x4.TRS(p, r, Vector3.one * scale)); k.pos.Add(p + Vector3.up * k.radius * 0.5f * scale);
        return true;
    }

    readonly Plane[] planes = new Plane[6];
    readonly List<Matrix4x4> chunk = new List<Matrix4x4>(1023);
    void LateUpdate()
    {
        using var span = Hitch.Span("props");
        var cam = GameKit.Cam; if (cam == null) return;
        GeometryUtility.CalculateFrustumPlanes(cam, planes);
        Vector3 cp = cam.transform.position;
        float sd = (GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)?.shadowDistance ?? 70f, shadow2 = sd * sd;
        foreach (var k in kinds.Values)
        {
            if (k == null) continue;
            foreach (var b in k.bucket) b.Clear(); k.shadowOnly.Clear();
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
                        if (d2 < shadow2) k.shadowOnly.Add(k.all[i]);
                        continue;
                    }
                    int L = 0; while (L < k.lodDist.Length && d2 > k.lodDist[L] * k.lodDist[L]) L++;
                    k.bucket[Mathf.Min(L, k.lods.Length - 1)].Add(k.all[i]);
                }
            }
            for (int L = 0; L <= k.lods.Length; L++)
            {
                bool shadowPass = L == k.lods.Length;
                var list = shadowPass ? k.shadowOnly : k.bucket[L]; if (list.Count == 0) continue;
                int ml = shadowPass ? Mathf.Min(1, k.lods.Length - 1) : L;
                var mesh = k.lods[ml];
                for (int s = 0; s < mesh.subMeshCount && s < k.mats.Length; s++)
                {
                    var rp = new RenderParams(k.mats[s]) { forceMeshLod = k.force != null && ml < k.force.Length ? k.force[ml] : -1, shadowCastingMode = shadowPass ? ShadowCastingMode.ShadowsOnly : L < 2 ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, worldBounds = new Bounds(cp, Vector3.one * k.maxDist * 2f) };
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
}
