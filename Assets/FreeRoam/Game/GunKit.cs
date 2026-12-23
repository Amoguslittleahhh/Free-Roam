using System.Collections.Generic;
using UnityEngine;

// Builds each gun model once (parsing its mesh file on every weapon change cost a visible hitch) and hands out copies that share the meshes.
// Parts of one material are merged (the SAR-21 came as 60 separate parts = 60 draw calls), edges flatter than 35 degrees are shaded smooth,
// and the surfaces are told apart: phosphated steel, moulded polymer, oiled wood.
public static class GunKit
{
    public class Info { public GameObject proto; public float sightY, buttZ; public Vector3 muzzle; }
    static readonly Dictionary<string, Info> cache = new Dictionary<string, Info>();
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { cache.Clear(); mats.Clear(); }

    public static Info Get(string id)
    {
        if (cache.TryGetValue(id, out var info) && info.proto) return info;
        using var span = Hitch.Span("new gun");
        var ta = Resources.Load<TextAsset>("Guns/" + id); if (ta == null) { Debug.LogError("Missing gun mesh Guns/" + id); return null; }
        var g = JsonUtility.FromJson<GunFile>(ta.text);
        bool mirror = id == "awm";   // this model came in mirrored: the real rifle's bolt is on the right
        info = new Info { sightY = g.sightY, buttZ = g.bmin[2] };
        var root = new GameObject("proto_" + id); root.SetActive(false); if (Game.Root) root.transform.SetParent(Game.Root, false); info.proto = root;
        var groups = new Dictionary<(string, Material), List<Vector3>>(); var pivots = new Dictionary<string, Vector3>();
        float my = 0f; int mn = 0;
        foreach (var p in g.parts)
        {
            string n = string.IsNullOrEmpty(p.n) ? "" : p.n;
            if (n == "boltknob" && id == "awm") n = "";
            var pv = !string.IsNullOrEmpty(p.n) && p.pv != null && p.pv.Length == 3 ? new Vector3(p.pv[0], p.pv[1], p.pv[2]) : Vector3.zero;
            var off = Vector3.zero; if (n == "") off = pv; else if (!pivots.ContainsKey(n)) pivots[n] = pv; else off = pv - pivots[n];
            var key = (n, Mat(new Color(p.c[0], p.c[1], p.c[2]), id, p.n));
            if (!groups.TryGetValue(key, out var l)) groups[key] = l = new List<Vector3>();
            for (int i = 0; i < p.v.Length; i += 9)
                for (int k = 0; k < 3; k++)
                {
                    int j = i + 3 * (mirror ? 2 - k : k);
                    var v = new Vector3((p.v[j] + off.x) * (mirror ? -1f : 1f), p.v[j + 1] + off.y, p.v[j + 2] + off.z); l.Add(v);
                    if (n != "mag" && v.z + (n == "" ? 0f : pivots[n].z) > g.bmax[2] - 0.004f) { my += v.y + (n == "" ? 0f : pivots[n].y); mn++; }
                }
        }
        info.muzzle = new Vector3(0f, mn > 0 ? my / mn : 0f, g.bmax[2]);
        foreach (var kv in groups)
        {
            Transform parent = root.transform;
            if (kv.Key.Item1 != "")
            {
                parent = root.transform.Find(kv.Key.Item1);
                if (parent == null) { parent = new GameObject(kv.Key.Item1).transform; parent.SetParent(root.transform, false); parent.localPosition = pivots[kv.Key.Item1]; }
            }
            var vs = kv.Value.ToArray(); var tr = new int[vs.Length]; for (int i = 0; i < tr.Length; i++) tr[i] = i;
            var m = new Mesh { name = id + "_" + kv.Key.Item1, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.vertices = vs; m.triangles = tr; m.normals = Smooth(vs, 35f); m.RecalculateBounds();
            var go = GameKit.Render(parent, "part", m, kv.Key.Item2); go.layer = Human.LAYER;
        }
        cache[id] = info; return info;
    }

    public static Transform Spawn(string id, Transform parent, out Info info)
    {
        info = Get(id); if (info == null) return new GameObject(id).transform;
        var t = Object.Instantiate(info.proto, parent, false).transform; t.gameObject.SetActive(true); return t;
    }

    // corner normals for an unshared triangle list: the area-weighted mean of the faces around each point that lie within 'crease' degrees of this one
    public static Vector3[] Smooth(Vector3[] v, float crease)
    {
        int nt = v.Length / 3; var fn = new Vector3[nt]; var un = new Vector3[nt]; var at = new Dictionary<Vector3Int, List<int>>(v.Length);
        Vector3Int K(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1e4f), Mathf.RoundToInt(p.y * 1e4f), Mathf.RoundToInt(p.z * 1e4f));
        for (int i = 0; i < nt; i++)
        {
            fn[i] = Vector3.Cross(v[3 * i + 1] - v[3 * i], v[3 * i + 2] - v[3 * i]) * 1e4f; un[i] = fn[i].normalized;
            for (int k = 0; k < 3; k++) { var key = K(v[3 * i + k]); if (!at.TryGetValue(key, out var l)) at[key] = l = new List<int>(6); l.Add(i); }
        }
        float cs = Mathf.Cos(crease * Mathf.Deg2Rad); var o = new Vector3[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 u = un[i / 3], sum = Vector3.zero;
            foreach (int j in at[K(v[i])]) if (Vector3.Dot(un[j], u) >= cs) sum += fn[j];
            o[i] = sum.sqrMagnitude > 1e-12f ? sum.normalized : (u.sqrMagnitude > 0.5f ? u : Vector3.up);
        }
        return o;
    }

    // kind: 0 polymer (fine moulded grain), 1 phosphated / blued steel (satin, handling polish), 2 oiled wood (grain along the gun)
    public static Material Mat(Color c, string id = null, string part = null)
    {
        int kind; float g = c.grayscale;
        bool wood = c.r > c.b * 1.5f && c.r > 0.07f;
        if (wood) { kind = 2; c = new Color(0.29f, 0.145f, 0.065f); }
        else if (id == "p90") { kind = 0; float k = 0.040f + 0.035f * g; c = new Color(k, k, k * 1.03f); }                                    // its greys were baked shading
        else if (id == "sar21" && g > 0.28f) { kind = 1; c = new Color(0.060f, 0.062f, 0.066f); }                                              // barrel, scope tube, handguard fittings
        else if (id == "sar21") { kind = 0; c = new Color(0.085f, 0.095f, 0.072f); }                                                            // olive-drab polymer body
        else if (id == "awm" && c.g > 0.08f) { kind = 0; c = new Color(0.105f, 0.120f, 0.075f); }                                               // green stock sides
        else { kind = part == "slide" || part == "handle" || Mathf.Abs(g - 0.04f) < 0.004f || g > 0.08f ? 1 : 0; float k = Mathf.Clamp(g, 0.022f, 0.085f); c = new Color(k, k, k * 1.04f); }
        string key = kind + "/" + ColorUtility.ToHtmlStringRGB(c);
        if (mats.TryGetValue(key, out var m) && m) return m;
        var sh = Shader.Find("FreeRoam/Gun");
        if (sh != null) { m = new Material(sh) { name = "gun_" + key }; m.SetFloat("_Kind", kind); CityArt.Bind(m); }
        else m = new Material(GameKit.Mat(c, 0.3f));
        m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", kind == 1 ? 0.85f : 0f); m.SetFloat("_Smoothness", kind == 1 ? 0.52f : kind == 2 ? 0.42f : 0.30f); m.enableInstancing = true;
        mats[key] = m; return m;
    }
}
