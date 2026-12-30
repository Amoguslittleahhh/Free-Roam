using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Turns a downloaded prop/tree/building (Assets/Sketchfab/*/*.glb) into a game-ready prefab in Assets/Resources/Props:
// one mesh with a submesh per material, standing on y = 0 with its pivot at the base (the trunk for trees),
// scaled to the real object's height, with Mesh LODs. Unlit materials (KHR_materials_unlit) become lit ones so the sun lights them.
public static class PropPrep
{
    public class Cfg { public string file; public float height; public bool alphaClip; public float yaw; public string[] drop = new string[0]; public float groundCut; public int maxTris; public float cull = 0.03f; public bool centerPivot; public string[] only; public float lod1 = 20f, lod2 = 60f, draw = 120f; }
    public static readonly Dictionary<string, Cfg> Props = new Dictionary<string, Cfg>
    {
        // heights of the real things
        { "Palm",     new Cfg { file = "City/Palm",       height = 9.0f, alphaClip = true, cull = 0.025f, lod1 = 45f, lod2 = 130f, draw = 420f } },   // coconut palm, 8-12 m in Singapore streets and parks
        { "RainTree", new Cfg { file = "City/Tree",       height = 11.0f, alphaClip = true, maxTris = 160000, cull = 0.03f, lod1 = 45f, lod2 = 130f, draw = 420f } },  // a broad shade tree, as the rain trees and angsanas along Singapore roads
        { "Plants",   new Cfg { file = "City/TropicalPlants", height = 3.2f, alphaClip = true, drop = new[] { "BG_" }, lod1 = 25f, lod2 = 70f, draw = 160f } },
        { "Hydrant",  new Cfg { file = "Props/Hydrant",   height = 0.80f, maxTris = 12000 } },   // a raw scan: 1.2M vertices for a 0.8 m object
        { "Cone",     new Cfg { file = "Props/Cone",      height = 0.75f, maxTris = 6000 } },
        { "Bin",      new Cfg { file = "Props/Bin",       height = 1.0f, groundCut = 0.29f, maxTris = 12000 } },   // the scan stands on a patch of grass: cut it away
        // buildings: pivot at the middle of the footprint
        { "Shophouse", new Cfg { file = "City/Shophouse", height = 9.5f, centerPivot = true, maxTris = 60000, lod1 = 60f, lod2 = 160f, draw = 700f } },   // two-storey Straits shophouse with its pitched roof
        { "BlockOld",  new Cfg { file = "City/BlockOld",  height = 16.5f, centerPivot = true, maxTris = 80000, lod1 = 70f, lod2 = 200f, draw = 900f } },  // five storeys of ~3.1 m, roof plant
                { "Bench",    new Cfg { file = "Props/Bench",     height = 0.82f, maxTris = 16000 } },
    };

    // models from Poly Haven (CC0; Assets/PolyHaven/<name>/<name>.gltf) are in real size already; how much of them is drawn follows from that size
    // several files hold a whole set: name of the piece, file, the nodes that make it up
    static readonly Dictionary<string, (string set, string[] nodes)> Pieces = new Dictionary<string, (string, string[])>
    {
        { "aircon_unit", ("exterior_aircon_unit", new[] { "exterior_aircon_unit" }) },
        { "aircon_unit_rusted", ("exterior_aircon_unit", new[] { "exterior_aircon_unit_rusted" }) },
        { "bananas_bunch", ("bananas", new[] { "bananas_bunch" }) },
        { "banana_single", ("bananas", new[] { "bananas_a" }) },
        { "anthurium_a", ("anthurium_botany_01", new[] { "anthurium_botany_01_a" }) },
        { "anthurium_b", ("anthurium_botany_01", new[] { "anthurium_botany_01_b" }) },
        { "anthurium_c", ("anthurium_botany_01", new[] { "anthurium_botany_01_c" }) },
        { "calathea_a", ("calathea_orbifolia_01", new[] { "calathea_orbifolia_01_a" }) },
        { "calathea_b", ("calathea_orbifolia_01", new[] { "calathea_orbifolia_01_b" }) },
        { "calathea_c", ("calathea_orbifolia_01", new[] { "calathea_orbifolia_01_c" }) },
        { "fern_a", ("fern_02", new[] { "fern_02_a" }) },
        { "fern_b", ("fern_02", new[] { "fern_02_b" }) },
        { "fern_c", ("fern_02", new[] { "fern_02_c" }) },
        { "fern_d", ("fern_02", new[] { "fern_02_d" }) },
        { "shrub_02_a", ("shrub_02", new[] { "shrub_02_a" }) },
        { "shrub_02_b", ("shrub_02", new[] { "shrub_02_b" }) },
        { "shrub_02_c", ("shrub_02", new[] { "shrub_02_c" }) },
        { "shrub_02_d", ("shrub_02", new[] { "shrub_02_d" }) },
        { "shrub_03_a", ("shrub_03", new[] { "shrub_03_a" }) },
        { "shrub_03_b", ("shrub_03", new[] { "shrub_03_b" }) },
        { "shrub_03_c", ("shrub_03", new[] { "shrub_03_c" }) },
        { "shrub_03_d", ("shrub_03", new[] { "shrub_03_d" }) },
        { "pachira_a", ("pachira_aquatica_01", new[] { "pachira_aquatica_01_bark_a", "pachira_aquatica_01_leaves_a" }) },
        { "pachira_b", ("pachira_aquatica_01", new[] { "pachira_aquatica_01_bark_b", "pachira_aquatica_01_leaves_b" }) },
        { "pachira_c", ("pachira_aquatica_01", new[] { "pachira_aquatica_01_bark_c", "pachira_aquatica_01_leaves_c" }) },
        { "pachira_d", ("pachira_aquatica_01", new[] { "pachira_aquatica_01_bark_d", "pachira_aquatica_01_leaves_d" }) },
        { "periwinkle_1", ("periwinkle_plant", new[] { "periwinkle_plant_01_LOD0" }) },
        { "periwinkle_2", ("periwinkle_plant", new[] { "periwinkle_plant_02_LOD0" }) },
        { "periwinkle_3", ("periwinkle_plant", new[] { "periwinkle_plant_03_LOD0" }) },
        { "sorrel_a", ("shrub_sorrel_01", new[] { "shrub_sorrel_01_a" }) },
        { "sorrel_b", ("shrub_sorrel_01", new[] { "shrub_sorrel_01_b" }) },
        { "sorrel_c", ("shrub_sorrel_01", new[] { "shrub_sorrel_01_c" }) },
        { "food_milk_carton", ("long_life_food", new[] { "long_life_food_milk" }) },
        { "food_can_tomatoes", ("long_life_food", new[] { "long_life_food_tomatoes" }) },
        { "food_can_beans", ("long_life_food", new[] { "long_life_food_beans" }) },
        { "food_can_sardines", ("long_life_food", new[] { "long_life_food_sardines" }) },
        { "bun", ("hamburger_buns", new[] { "hamburger_buns_01" }) },
        { "football_ball", ("football", new[] { "football_inflated" }) },
        { "trash_can", ("metal_trash_can", new[] { "metal_trash_can", "metal_trash_can_lid", "metal_trash_can_handle_left", "metal_trash_can_handle_right" }) },
        { "airduct_single", ("modular_airduct_rectangular_01", new[] { "modular_airduct_rectangular_01_single_01" }) },
        { "airduct_triple", ("modular_airduct_rectangular_01", new[] { "modular_airduct_rectangular_01_tripple_01" }) },
        { "airduct_corner", ("modular_airduct_rectangular_01", new[] { "modular_airduct_rectangular_01_corner_01" }) },
        { "airduct_bend", ("modular_airduct_rectangular_01", new[] { "modular_airduct_rectangular_01_bend_01" }) },
        { "airduct_fan", ("modular_airduct_circular_01", new[] { "modular_airduct_circular_fan" }) },
        { "outdoor_chair", ("outdoor_table_chair_set_01", new[] { "outdoor_table_chair_set_01_chair_01" }) },
        { "outdoor_table", ("outdoor_table_chair_set_01", new[] { "outdoor_table_chair_set_01_table" }) },
        { "pillow", ("throw_pillows_01", new[] { "throw_pillows_01_pillow01" }) },
        { "rollershutter", ("rollershutter_door", new[] { "rollershutter_door" }) },
        { "rollershutter_graffiti", ("rollershutter_door", new[] { "rollershutter_door_graffiti" }) },
        { "fluorescent_light", ("mounted_fluorescent_lights", new[] { "mounted_fluorescent_lights_a" }) },
        { "teapot", ("tea_set_01", new[] { "tea_set_01_teapot_01", "tea_set_01_teapot_01_lid" }) },
        { "teacup", ("tea_set_01", new[] { "tea_set_01_cup_small_01" }) },
        { "saucer", ("tea_set_01", new[] { "tea_set_01_saucer_circular_03" }) },
        { "plate_round", ("tea_set_01", new[] { "tea_set_01_plate_large_circular_03" }) },
        { "wine_bordeaux", ("wine_bottles_01", new[] { "wine_bottles_01_bordeaux" }) },
        { "wine_alsace", ("wine_bottles_01", new[] { "wine_bottles_01_alsace" }) },
        { "wine_burgundy", ("wine_bottles_01", new[] { "wine_bottles_01_burgundy" }) },
        { "wine_champagne", ("wine_bottles_01", new[] { "wine_bottles_01_champagne" }) },
    };
    public static string[] PieceNames() { var l = new List<string>(Pieces.Keys); return l.ToArray(); }
    static Cfg Haven(string key)
    {
        if (Pieces.TryGetValue(key, out var pc)) { var c = Haven(pc.set, pc.nodes); if (c != null) c.only = pc.nodes; return c; } return Haven(key, null);
    }
    static Cfg Haven(string key, string[] only)
    {
        string p = "Assets/PolyHaven/" + key + "/" + key + ".gltf"; var g = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (!g) return null; var inst = Object.Instantiate(g); var b = new Bounds(); bool any = false; foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) { if (only != null && System.Array.IndexOf(only, r.name) < 0) continue; if (!any) b = r.bounds; else b.Encapsulate(r.bounds); any = true; } Object.DestroyImmediate(inst);
        float m = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)); if (key == "steel_frame_shelves_01") m = 2.14f; return new Cfg { file = p, height = key == "steel_frame_shelves_01" ? 2.14f : 0f, centerPivot = !(key.Contains("plant") || key.Contains("shrub") || key.Contains("fern")), alphaClip = key.Contains("plant") || key.Contains("shrub") || key.Contains("fern") || key.Contains("pachira") || key.Contains("anthurium") || key.Contains("calathea"), maxTris = key.Contains("crate") ? 25000 : m < 0.5f ? 5000 : m < 1.2f ? 9000 : 14000, lod1 = Mathf.Clamp(m * 7f, 2.5f, 25f), lod2 = Mathf.Clamp(m * 22f, 7f, 70f), draw = Mathf.Clamp(m * 70f, 20f, 190f) };
    }

    [MenuItem("Tools/Free Roam/Prepare props")]
    public static void All() { foreach (var k in Props.Keys) Prep(k); }

    public static string Prep(string key)
    {
        var cfg = Props.TryGetValue(key, out var known) ? known : Haven(key); if (cfg == null) return key + ": unknown";
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(cfg.file.StartsWith("Assets/") ? cfg.file : "Assets/Sketchfab/" + cfg.file + ".glb");
        if (src == null) return key + ": no model";
        var inst = Object.Instantiate(src);
        var V = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var UV = new List<Vector2>();
        var subs = new Dictionary<Material, List<int>>();
        try
        {
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (cfg.only != null && System.Array.IndexOf(cfg.only, r.name) < 0) continue; Mesh m = null; var M = r.transform.localToWorldMatrix;
                if (r is MeshRenderer) { var mf = r.GetComponent<MeshFilter>(); if (mf) m = mf.sharedMesh; }
                else if (r is SkinnedMeshRenderer sk) { m = new Mesh(); sk.BakeMesh(m, true); }
                if (m == null) continue;
                int b0 = V.Count; var v = m.vertices; var n = m.normals; var t = m.tangents; var uv = m.uv;
                for (int i = 0; i < v.Length; i++)
                {
                    V.Add(M.MultiplyPoint3x4(v[i])); N.Add(n.Length == v.Length ? M.MultiplyVector(n[i]).normalized : Vector3.up);
                    if (t.Length == v.Length) { var tt = M.MultiplyVector(t[i]).normalized; T.Add(new Vector4(tt.x, tt.y, tt.z, t[i].w)); } else T.Add(new Vector4(1, 0, 0, 1));
                    UV.Add(uv.Length == v.Length ? uv[i] : Vector2.zero);
                }
                var mats = r.sharedMaterials;
                for (int s = 0; s < m.subMeshCount && s < mats.Length; s++)
                {
                    if (mats[s] == null) continue;
                    bool dropIt = false; foreach (var d in cfg.drop) if (mats[s].name.Contains(d)) dropIt = true; if (dropIt) continue;
                    if (!subs.TryGetValue(mats[s], out var l)) subs[mats[s]] = l = new List<int>();
                    var ix = m.GetTriangles(s);
                    if (M.determinant < 0) for (int i = 0; i < ix.Length; i += 3) (ix[i + 1], ix[i + 2]) = (ix[i + 2], ix[i + 1]);
                    foreach (var i in ix) l.Add(b0 + i);
                }
            }
        }
        finally { Object.DestroyImmediate(inst); }

        // bounds of the used vertices; the base (pivot) is the centroid of the lowest 25 cm of geometry (a tree's trunk foot)
        var used = new HashSet<int>(); foreach (var l in subs.Values) foreach (var i in l) used.Add(i);
        float y0 = float.MaxValue, y1 = float.MinValue; foreach (var i in used) { y0 = Mathf.Min(y0, V[i].y); y1 = Mathf.Max(y1, V[i].y); }
        float s0 = cfg.height > 0f ? cfg.height / (y1 - y0) : 1f;
        Vector3 foot = Vector3.zero; int nf = 0; foreach (var i in used) if (V[i].y < y0 + 0.25f / s0) { foot += V[i]; nf++; }
        foot /= Mathf.Max(nf, 1); foot.y = y0;
        if (cfg.centerPivot) { float ax0 = float.MaxValue, ax1 = float.MinValue, az0 = float.MaxValue, az1 = float.MinValue; foreach (var i in used) { ax0 = Mathf.Min(ax0, V[i].x); ax1 = Mathf.Max(ax1, V[i].x); az0 = Mathf.Min(az0, V[i].z); az1 = Mathf.Max(az1, V[i].z); } foot = new Vector3((ax0 + ax1) * 0.5f, y0, (az0 + az1) * 0.5f); }
        var R = Matrix4x4.Scale(Vector3.one * s0) * Matrix4x4.Rotate(Quaternion.Euler(0, cfg.yaw, 0)) * Matrix4x4.Translate(-foot);
        for (int i = 0; i < V.Count; i++) { V[i] = R.MultiplyPoint3x4(V[i]); N[i] = R.MultiplyVector(N[i]).normalized; }

        if (cfg.groundCut > 0f)
        {
            float gy = float.MaxValue; foreach (var i in used) gy = Mathf.Min(gy, V[i].y);
            // the object's axis: centre of its geometry above the ground clutter
            Vector2 ax = Vector2.zero; int na = 0; foreach (var i in used) if (V[i].y > gy + 0.3f) { ax += new Vector2(V[i].x, V[i].z); na++; } ax /= Mathf.Max(na, 1);
            foreach (var key2 in new List<Material>(subs.Keys))
            {
                var l = subs[key2]; var keep = new List<int>();
                for (int i = 0; i < l.Count; i += 3)
                {
                    var c = (V[l[i]] + V[l[i + 1]] + V[l[i + 2]]) / 3f;
                    if (c.y < gy + 0.09f || (c.y < gy + 0.16f && (new Vector2(c.x, c.z) - ax).magnitude > cfg.groundCut)) continue;
                    keep.Add(l[i]); keep.Add(l[i + 1]); keep.Add(l[i + 2]);
                }
                subs[key2] = keep;
            }
            // stand it on what remains
            float ny = float.MaxValue; foreach (var l in subs.Values) foreach (var i in l) ny = Mathf.Min(ny, V[i].y);
            for (int i = 0; i < V.Count; i++) V[i] -= new Vector3(ax.x, ny, ax.y);
        }
        // compact mesh
        var map = new Dictionary<int, int>(); var v2 = new List<Vector3>(); var n2 = new List<Vector3>(); var t2 = new List<Vector4>(); var uv2 = new List<Vector2>();
        var lists = new List<int[]>(); var outMats = new List<Material>();
        string dir = "Assets/Resources/Props/" + key; Directory.CreateDirectory(dir);
        foreach (var kv in subs)
        {
            var dst = new int[kv.Value.Count];
            for (int i = 0; i < dst.Length; i++) { int o = kv.Value[i]; if (!map.TryGetValue(o, out int ni)) { ni = v2.Count; map[o] = ni; v2.Add(V[o]); n2.Add(N[o]); t2.Add(T[o]); uv2.Add(UV[o]); } dst[i] = ni; }
            lists.Add(dst); outMats.Add(Lit(kv.Key, cfg.alphaClip, dir));
        }
        var mesh = new Mesh { name = key, indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(v2); mesh.SetNormals(n2); mesh.SetTangents(t2); mesh.SetUVs(0, uv2);
        mesh.subMeshCount = lists.Count; for (int i = 0; i < lists.Count; i++) mesh.SetTriangles(lists[i], i, false);
        mesh.RecalculateBounds();
        // Mesh LODs are generated once, on the original mesh (regenerating them on a reduced mesh crashed the Editor's native
        // LOD builder); every detail level we keep is cut from these: the base within maxTris, then ~1/4 and ~1/16 of it
        MeshLodUtility.GenerateMeshLods(mesh, 8);
        var srcLod = mesh;
        bool single = srcLod.subMeshCount == 1;   // cutting levels out works for one-material meshes; others keep their LODs inside and the instancer forces the level
        int baseL = cfg.maxTris > 0 && single ? LevelFor(srcLod, cfg.maxTris) : 0;
        if (baseL > 0) mesh = ExtractLevel(srcLod, baseL, false);
        string mp = dir + "/" + key + "_mesh.asset"; var exm = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
        if (exm) { EditorUtility.CopySerialized(mesh, exm); mesh = exm; } else AssetDatabase.CreateAsset(mesh, mp);   // update in place so references stay valid
        // two coarser stand-alone meshes for the instanced renderer (about 1/4 and 1/16 of the triangles)
        int full = Tris(srcLod, baseL);
        var lodMeshes = new List<Mesh> { mesh };
        var force = new List<int> { single ? -1 : 0 };
        int prevL = baseL;
        foreach (var (div, nm) in new[] { (4, "_lod1"), (16, "_lod2") })
        {
            if (!single) { int Lm = Mathf.Max(LevelFor(srcLod, full / div), Mathf.Min(prevL + 1, srcLod.lodCount - 1)); prevL = Lm; lodMeshes.Add(mesh); force.Add(Lm); continue; }
            force.Add(-1);
            int L = Mathf.Max(LevelFor(srcLod, full / div), Mathf.Min(prevL + 1, srcLod.lodCount - 1)); prevL = L;
            var lm = ExtractLevel(srcLod, L, false); lm.name = key + nm;
            string lp = dir + "/" + key + nm + ".asset"; var exl = AssetDatabase.LoadAssetAtPath<Mesh>(lp);
            if (exl) { EditorUtility.CopySerialized(lm, exl); lm = exl; } else AssetDatabase.CreateAsset(lm, lp);
            lodMeshes.Add(lm);
        }
        var root = new GameObject(key);
        root.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = root.AddComponent<MeshRenderer>(); mr.sharedMaterials = outMats.ToArray();
        var pl = root.AddComponent<PropLods>(); pl.lods = lodMeshes.ToArray(); pl.forceLod = force.ToArray(); pl.lodDistance = new[] { cfg.lod1, cfg.lod2 }; pl.drawDistance = cfg.draw; pl.radius = mesh.bounds.extents.magnitude; pl.materials = outMats.ToArray();
        PrefabUtility.SaveAsPrefabAsset(root, dir + "/" + key + ".prefab"); Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        var bs = mesh.bounds;
        return $"{key}: {bs.size.x:F2} x {bs.size.y:F2} x {bs.size.z:F2} m, {mesh.vertexCount / 1000}k verts, {lists.Count} materials, scale {s0:F4}";
    }

    // keeps the first generated LOD level within the triangle budget as the new full-detail mesh, then rebuilds its LODs
    static int Tris(Mesh m, int L) { int t = 0; for (int s = 0; s < m.subMeshCount; s++) t += (int)m.GetLod(s, L).indexCount / 3; return t; }
    static int LevelFor(Mesh m, int maxTris) { for (int L = 0; L < m.lodCount; L++) if (Tris(m, L) <= maxTris) return L; return m.lodCount - 1; }
    static Mesh Reduce(Mesh m, int maxTris)
    {
        int level = LevelFor(m, maxTris);
        if (level == 0) return m;
        return ExtractLevel(m, level, true);
    }
    static Mesh ExtractLevel(Mesh m, int level, bool regen)
    {
        using (var mda = Mesh.AcquireReadOnlyMeshData(m))
        {
            var idx = mda[0].GetIndexData<int>();
            var v = m.vertices; var n = m.normals; var t4 = m.tangents; var uv = m.uv;
            var map = new Dictionary<int, int>(); var v2 = new List<Vector3>(); var n2 = new List<Vector3>(); var t2 = new List<Vector4>(); var uv2 = new List<Vector2>();
            var subs = new List<int[]>();
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var r = m.GetLod(s, level); var sd = m.GetSubMesh(s); var dst = new int[(int)r.indexCount];
                for (int i = 0; i < (int)r.indexCount; i++)
                {
                    int o = idx[sd.indexStart + (int)r.indexStart + i] + sd.baseVertex;   // LOD ranges count from the submesh start
                    if (!map.TryGetValue(o, out int ni)) { ni = v2.Count; map[o] = ni; v2.Add(v[o]); n2.Add(n[o]); t2.Add(t4.Length > o ? t4[o] : new Vector4(1, 0, 0, 1)); uv2.Add(uv.Length > o ? uv[o] : Vector2.zero); }
                    dst[i] = ni;
                }
                subs.Add(dst);
            }
            var o2 = new Mesh { name = m.name, indexFormat = IndexFormat.UInt32 };
            o2.SetVertices(v2); o2.SetNormals(n2); o2.SetTangents(t2); o2.SetUVs(0, uv2);
            o2.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) o2.SetTriangles(subs[s], s, false);
            o2.RecalculateBounds();
            if (regen) MeshLodUtility.GenerateMeshLods(o2, 5);
            return o2;
        }
    }

    // glTF materials are kept, except unlit ones (a scanned tree carries its lighting baked in, but in a day/night world it must be lit by the sun)
    static Material Lit(Material m, bool clip, string dir)
    {
        bool unlit = m.shader.name.ToLowerInvariant().Contains("unlit");
        if (!unlit && !clip) return m;
        string p = dir + "/" + San(m.name) + ".mat";
        var ex = AssetDatabase.LoadAssetAtPath<Material>(p); if (ex) return ex;
        Material o;
        if (unlit)
        {
            o = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var tex = m.HasProperty("baseColorTexture") ? m.GetTexture("baseColorTexture") : null;
            if (tex) o.SetTexture("_BaseMap", tex);
            if (m.HasProperty("baseColorFactor")) o.SetColor("_BaseColor", m.GetColor("baseColorFactor"));
            o.SetFloat("_Smoothness", 0.15f); o.SetFloat("_Metallic", 0f);
        }
        else o = new Material(m);
        if (clip)
        {
            if (o.HasProperty("_AlphaClip")) { o.SetFloat("_AlphaClip", 1f); o.EnableKeyword("_ALPHATEST_ON"); }
            if (o.HasProperty("_Cutoff")) o.SetFloat("_Cutoff", 0.4f);
            if (o.HasProperty("alphaCutoff")) o.SetFloat("alphaCutoff", 0.4f);
            if (o.HasProperty("_Cull")) o.SetFloat("_Cull", 0f);   // leaves are single sheets: draw both faces
        }
        o.enableInstancing = true;
        AssetDatabase.CreateAsset(o, p);
        return o;
    }
    static string San(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s; }

    // a quick look at a prepared prop
    public static string Preview(string key, string outPng, float yaw = 30f)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Props/" + key + "/" + key + ".prefab");
        var go = Object.Instantiate(pf); go.transform.position = new Vector3(0, -1000, 0);
        var b = go.GetComponent<Renderer>().bounds;
        var cam = new GameObject("pc").AddComponent<Camera>(); var lg = new GameObject("pl").AddComponent<Light>(); lg.type = LightType.Directional; lg.transform.rotation = Quaternion.Euler(45, -30, 0); lg.intensity = 1.5f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.65f, 0.75f); cam.fieldOfView = 30f;
        cam.transform.position = b.center + Quaternion.Euler(-10f, yaw, 0) * Vector3.forward * (b.extents.magnitude * 4f); cam.transform.LookAt(b.center); cam.nearClipPlane = 0.01f; cam.farClipPlane = 1000f;
        var rt = new RenderTexture(640, 640, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(640, 640, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 640, 640), 0, 0); tex.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(outPng, tex.EncodeToPNG());
        Object.DestroyImmediate(go); Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(lg.gameObject); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        return outPng;
    }
}
