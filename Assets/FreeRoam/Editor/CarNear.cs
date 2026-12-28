using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The version of a car for near by (Resources/Cars/<car>/near.asset for the body, nearwheel0..3.asset): of the scanned model (up to 1.9 million triangles, most of them inside the engine or behind panels) only what can be seen,
// simplified by a stated error in millimetres, in four detail levels. The untouched models lie in Assets/CarModels, outside Resources, so they do not go into the game.
//   CarNear.Export()  writes what is seen to _work/near/*.bin        python Tools/car_near/simplify.py  makes the levels        CarNear.Import()  makes the meshes and puts them into the prefabs
public static class CarNear
{
    const string OUT = "_work/near/", FULL = "Assets/CarModels/"; const int RES = 4096;
    public static readonly string[] Names = { "Vellfire", "Fortuner", "Camry", "Prius", "HondaE", "Porsche930", "Accent" };
    static string Full(string car, string part) => FULL + car + "/" + part + ".asset";

    // the full models move out of Resources once
    public static string Move()
    {
        string log = ""; if (!AssetDatabase.IsValidFolder("Assets/CarModels")) AssetDatabase.CreateFolder("Assets", "CarModels");
        foreach (var n in Names) { if (!AssetDatabase.IsValidFolder(FULL + n)) AssetDatabase.CreateFolder("Assets/CarModels", n); foreach (var p in new[] { "body", "wheel0", "wheel1", "wheel2", "wheel3" }) if (!File.Exists(Full(n, p))) log += AssetDatabase.MoveAsset("Assets/Resources/Cars/" + n + "/" + p + ".asset", Full(n, p)); }
        return log + "moved";
    }

    public static string Export(string only = null)
    {
        Directory.CreateDirectory(OUT); string log = "";
        foreach (var n in Names)
        {
            if (only != null && n != only) continue; var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Cars/" + n + "/" + n + ".prefab");
            foreach (var r in pf.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = AssetDatabase.LoadAssetAtPath<Mesh>(Full(n, r.name)); if (!m) continue; log += n + "/" + r.name + ": " + One(m, r.sharedMaterials, OUT + n + "_" + r.name + ".bin") + "\n";
            }
        }
        return log;
    }
    static string One(Mesh m, Material[] mats, string path)
    {
        var V = m.vertices; var solid = new List<int>(); var clear = new List<int>(); var sub = new List<int>(); var all = new List<int[]>();
        for (int s = 0; s < m.subMeshCount; s++) all.Add(m.lodCount > 1 ? m.GetTriangles(s, 0, true) : m.GetTriangles(s, true));
        // solid triangles first, then the clear ones: that is their numbering
        var order = new List<int>(); for (int pass = 0; pass < 2; pass++) for (int s = 0; s < all.Count; s++) { bool c = s < mats.Length && mats[s] && mats[s].renderQueue > 2500; if (c != (pass == 1)) continue; order.Add(s); (c ? clear : solid).AddRange(all[s]); for (int i = 0; i < all[s].Length / 3; i++) sub.Add(s); }
        int nS = solid.Count / 3, nT = nS + clear.Count / 3; var q = new Mesh { indexFormat = IndexFormat.UInt32 }; q.SetVertices(V); q.subMeshCount = 2; q.SetTriangles(solid, 0); q.SetTriangles(clear, 1); q.UploadMeshData(false); var b = m.bounds; float R = b.extents.magnitude * 1.02f;
        var rt = new RenderTexture(RES, RES, 24, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear); rt.Create(); var tx = new Texture2D(RES, RES, TextureFormat.RFloat, false, true); var mt = new Material(Shader.Find("Hidden/FreeRoam/TriId")); var see = new byte[nT];
        var pb0 = new MaterialPropertyBlock(); pb0.SetFloat("_First", 0f); var pb1 = new MaterialPropertyBlock(); pb1.SetFloat("_First", nS);
        void Look(Vector3 d, bool panes, byte bit)
        {
            var up = Mathf.Abs(d.y) > 0.95f ? Vector3.forward : Vector3.up; var eye = b.center + d * (R * 2f); var view = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(eye, Quaternion.LookRotation(-d, up), Vector3.one).inverse; var proj = Matrix4x4.Ortho(-R, R, -R, R, R * 0.5f, R * 3.5f);
            var cb = new CommandBuffer(); cb.SetRenderTarget(rt); cb.ClearRenderTarget(true, true, Color.clear); cb.SetViewProjectionMatrices(view, proj); cb.DrawMesh(q, Matrix4x4.identity, mt, 0, 0, pb0); if (panes && clear.Count > 0) cb.DrawMesh(q, Matrix4x4.identity, mt, 1, 0, pb1); Graphics.ExecuteCommandBuffer(cb); cb.Release();
            RenderTexture.active = rt; tx.ReadPixels(new Rect(0, 0, RES, RES), 0, 0, false); RenderTexture.active = null; var px = tx.GetRawTextureData<float>(); for (int i = 0; i < px.Length; i++) { int t = (int)px[i] - 1; if (t >= 0 && t < nT) see[t] |= bit; }
        }
        const int UP = 64, DOWN = 14; for (int i = 0; i < UP + DOWN; i++) { float y = i < UP ? 1f - (i + 0.5f) / UP * 1.2f : -0.2f - (i - UP + 0.5f) / DOWN * 0.8f, a = i * 2.39996f, h = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)); var d = new Vector3(Mathf.Cos(a) * h, y, Mathf.Sin(a) * h); Look(d, true, (byte)(i < UP ? 1 : 4)); if (i < UP) Look(d, false, 2); }
        int o1 = 0, o2 = 0, o4 = 0; foreach (var x in see) { if ((x & 1) != 0) o1++; else if ((x & 2) != 0) o2++; else if (x != 0) o4++; }
        using (var w = new BinaryWriter(File.Create(path)))
        {
            var N = m.normals; var T = m.tangents; var U = m.uv; bool ht = T.Length == V.Length, hu = U.Length == V.Length; w.Write(V.Length); w.Write(nT); w.Write(m.subMeshCount); for (int s = 0; s < m.subMeshCount; s++) w.Write(s < mats.Length && mats[s] && mats[s].renderQueue > 2500 ? 1 : 0);
            for (int s = 0; s < m.subMeshCount; s++) { var k = s < mats.Length ? mats[s] : null; bool tex = false; if (k) foreach (var p in k.GetTexturePropertyNames()) tex |= k.GetTexture(p); w.Write(tex ? 1 : 0); }
            for (int i = 0; i < V.Length; i++) { w.Write(V[i].x); w.Write(V[i].y); w.Write(V[i].z); w.Write(N[i].x); w.Write(N[i].y); w.Write(N[i].z); var t = ht ? T[i] : new Vector4(1, 0, 0, 1); w.Write(t.x); w.Write(t.y); w.Write(t.z); w.Write(t.w); var u = hu ? U[i] : Vector2.zero; w.Write(u.x); w.Write(u.y); }
            for (int i = 0; i < solid.Count; i++) w.Write(solid[i]); for (int i = 0; i < clear.Count; i++) w.Write(clear[i]); foreach (int s in sub) w.Write(s); w.Write(see);
        }
        Object.DestroyImmediate(q); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(mt); return nT / 1000 + "k: outside " + o1 / 1000 + "k, through glass " + o2 / 1000 + "k, below " + o4 / 1000 + "k";
    }

    public static string Import(string only = null)
    {
        string log = "";
        foreach (var n in Names)
        {
            if (only != null && n != only) continue; string dir = "Assets/Resources/Cars/" + n + "/", pp = dir + n + ".prefab"; var root = PrefabUtility.LoadPrefabContents(pp);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                string f = OUT + n + "_" + r.name + ".out"; if (!File.Exists(f)) continue; var full = AssetDatabase.LoadAssetAtPath<Mesh>(Full(n, r.name)); var before = r.sharedMaterials; string keep = FULL + n + "/" + r.name + ".mats.txt";
                // the materials belong to the parts of the full model: remembered in the prefab's own order there
                if (!File.Exists(keep)) { var ids = new List<string>(); foreach (var q in before) { AssetDatabase.TryGetGUIDAndLocalFileIdentifier(q, out string g, out long id); ids.Add(g + " " + id); } File.WriteAllLines(keep, ids); }
                var mats = new List<Material>(); foreach (var l in File.ReadAllLines(keep)) { var c = l.Split(' '); Material q = null; foreach (var a in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(c[0]))) if (a is Material x && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(x, out string _, out long id) && id.ToString() == c[1]) q = x; mats.Add(q); }
                using var rd = new BinaryReader(File.OpenRead(f)); int nv = rd.ReadInt32(), parts = rd.ReadInt32(), lods = rd.ReadInt32(); var V = new Vector3[nv]; var N = new Vector3[nv]; var T = new Vector4[nv]; var U = new Vector2[nv];
                for (int i = 0; i < nv; i++) { V[i] = new Vector3(rd.ReadSingle(), rd.ReadSingle(), rd.ReadSingle()); N[i] = new Vector3(rd.ReadSingle(), rd.ReadSingle(), rd.ReadSingle()); T[i] = new Vector4(rd.ReadSingle(), rd.ReadSingle(), rd.ReadSingle(), rd.ReadSingle()); U[i] = new Vector2(rd.ReadSingle(), rd.ReadSingle()); }
                var m = new Mesh { name = n + " " + r.name, indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(V); m.SetNormals(N); m.SetTangents(T); m.SetUVs(0, U); m.subMeshCount = parts; var used = new Material[parts]; var cnt = new int[parts, lods]; long[] sum = new long[lods];
                for (int s = 0; s < parts; s++) { int src = rd.ReadInt32(); used[s] = src < mats.Count ? mats[src] : null; var tri = new List<int>(); for (int l = 0; l < lods; l++) { int c = cnt[s, l] = rd.ReadInt32(); sum[l] += c / 3; for (int i = 0; i < c; i++) tri.Add(rd.ReadInt32()); } m.SetTriangles(tri, s, false); }
                m.lodCount = lods; for (int s = 0; s < parts; s++) { uint at = 0; for (int l = 0; l < lods; l++) { m.SetLod(s, l, new MeshLodRange(at, (uint)cnt[s, l])); at += (uint)cnt[s, l]; } }
                m.bounds = full.bounds; string path = dir + (r.name == "body" ? "near" : "near" + r.name) + ".asset"; var ex = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (ex) { EditorUtility.CopySerialized(m, ex); m = ex; } else AssetDatabase.CreateAsset(m, path);
                r.GetComponent<MeshFilter>().sharedMesh = m; r.sharedMaterials = used; log += n + "/" + r.name + ": parts " + mats.Count + " -> " + parts + ", triangles"; foreach (var x in sum) log += " " + x / 100 / 10f + "k"; log += "\n";
            }
            PrefabUtility.SaveAsPrefabAsset(root, pp); PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets(); return log;
    }
}
