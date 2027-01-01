using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Takes weight off what was bought or downloaded too heavy: meshes lose the finest of their detail levels (a traffic cone of 300,000 corners), pictures of small parts are kept at half their size. Run by hand (Diet.All); it finds nothing more to do the second time.
public static class Diet
{
    public static string All() => Meshes() + Pictures();
    static long Tris(Mesh m, int L) { long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += (long)m.GetLod(s, L).indexCount / 3; return t; }

    public static string Meshes()
    {
        var o = new System.Text.StringBuilder(); var most = new Dictionary<string, int> { ["Cone"] = 5000, ["Plants"] = 80000, ["potted_plant_01"] = 45000, ["potted_plant_02"] = 45000, ["pachira_aquatica_01"] = 60000 };
        foreach (var g in Resources.LoadAll<GameObject>("Props"))
        {
            var p = g.GetComponent<PropLods>(); if (!p || p.farMesh /* houses: their levels are chosen by number (PropInstancer), and close up every tile counts */ || p.lods == null || p.lods.Length == 0 || !p.lods[0] || p.lods[0].lodCount < 3) continue; var m = p.lods[0]; int max = most.TryGetValue(g.name, out int q) ? q : 24000, K = 0; while (K < m.lodCount - 2 && Tris(m, K) > max) K++; if (K == 0) continue;
            int before = m.vertexCount; var n = Lighter(m, K); EditorUtility.CopySerialized(n, m); Object.DestroyImmediate(n); EditorUtility.SetDirty(m); for (int i = 0; i < p.forceLod.Length; i++) if (p.forceLod[i] > 0) p.forceLod[i] = Mathf.Max(0, p.forceLod[i] - K); EditorUtility.SetDirty(p); PrefabUtility.SavePrefabAsset(g); o.Append(g.name + " " + before + " -> " + m.vertexCount + " corners\n");
        }
        AssetDatabase.SaveAssets(); return o.ToString();
    }
    // the same mesh without its K finest levels, and without the corners only they used
    public static Mesh Lighter(Mesh m, int K, bool hair = false)   // hair: a second material (the hair of a body) that the coarse levels leave out altogether stays on at the last level that still had it
    {
        int n = m.lodCount - K; var map = new Dictionary<int, int>(); var keep = new List<int>(); var all = new List<List<int>>(); var cuts = new List<int[]>(); for (int s = 0; s < m.subMeshCount; s++) { var t = new List<int>(); var c = new int[n]; for (int L = 0; L < n; L++) { int from = L + K; if (hair && s > 0) while (from > 0 && m.GetLod(s, from).indexCount < 1000) from--; var q = m.GetTriangles(s, from, true); c[L] = q.Length; foreach (int i in q) { if (!map.TryGetValue(i, out int k)) { map[i] = k = keep.Count; keep.Add(i); } t.Add(k); } } all.Add(t); cuts.Add(c); }
        T[] Pick<T>(T[] a) { if (a == null || a.Length == 0) return null; var r = new T[keep.Count]; for (int i = 0; i < r.Length; i++) r[i] = a[keep[i]]; return r; }
        var o = new Mesh { name = m.name, indexFormat = keep.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; o.vertices = Pick(m.vertices); var nr = Pick(m.normals); if (nr != null) o.normals = nr; var tg = Pick(m.tangents); if (tg != null) o.tangents = tg; var cl = Pick(m.colors32); if (cl != null) o.colors32 = cl; var u0 = Pick(m.uv); if (u0 != null) o.uv = u0; var u1 = Pick(m.uv2); if (u1 != null) o.uv2 = u1; var bw = Pick(m.boneWeights); if (bw != null) { o.boneWeights = bw; o.bindposes = m.bindposes; }
        o.subMeshCount = all.Count; for (int s = 0; s < all.Count; s++) o.SetTriangles(all[s], s, false); o.lodCount = n; for (int s = 0; s < all.Count; s++) { uint at = 0; for (int L = 0; L < n; L++) { o.SetLod(s, L, new MeshLodRange(at, (uint)cuts[s][L])); at += (uint)cuts[s][L]; } } var cu = m.lodSelectionCurve; cu.lodBias -= K; o.lodSelectionCurve = cu;   /* the level is counted from the finest one: with K of them gone the same size on the screen has to give a number lower by K */ o.bounds = m.bounds; return o;
    }

    // People/Far: the bodies of the crowd without their two and their four finest levels, for people a little way off (FarBodies)
    public static string Bodies()
    {
        var o = new System.Text.StringBuilder(); if (!AssetDatabase.IsValidFolder("Assets/Resources/People/Far")) AssetDatabase.CreateFolder("Assets/Resources/People", "Far");
        foreach (var who in new[] { "Jody", "Lewis", "Remy", "Swat" })
        {
            string p = "Assets/Resources/People/" + who + ".fbx"; var mi = (ModelImporter)AssetImporter.GetAtPath(p); mi.isReadable = true; mi.SaveAndReimport(); var made = new List<(Mesh m, string to)>();
            foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentsInChildren<SkinnedMeshRenderer>(true)) for (int i = 1; i < 3; i++)
            {
                var m = r.sharedMesh; if (m.lodCount < 3) { if (i == 1) o.Append(who + " " + m.name + " has one level\n"); continue; }
                var n = Lighter(m, Mathf.Min(i * 2, m.lodCount - 2), true); n.name = who + " " + m.name + " " + i; n.UploadMeshData(false); made.Add((n, "Assets/Resources/People/Far/" + n.name + ".asset")); o.Append(n.name + ": " + m.vertexCount + " -> " + n.vertexCount + " corners, " + Tris(m, 0) + " -> " + Tris(n, 0) + " triangles, bones " + n.bindposes.Length + "\n");
            }
            foreach (var (m, to) in made) { var so = new SerializedObject(m); var f = so.FindProperty("m_IsReadable"); if (f != null) { f.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); } AssetDatabase.CreateAsset(m, to); }
            mi.isReadable = false; mi.SaveAndReimport();
        }
        AssetDatabase.SaveAssets(); return o.ToString();
    }

    // the far version of each car (one mesh, 13,000 to 19,000 triangles) gets detail levels of its own: from 60 m on it is less than 60 points high on the screen
    public static string FarCars()
    {
        var o = new System.Text.StringBuilder(); foreach (var id in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/Resources/Cars" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(id); var m = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (!m || !m.name.EndsWith(" far")) continue; if (m.lodCount < 2) MeshLodUtility.GenerateMeshLods(m, 5); EditorUtility.SetDirty(m);
            o.Append(m.name + " corners " + m.vertexCount + " curve " + m.lodSelectionCurve.lodSlope.ToString("0.00") + "/" + m.lodSelectionCurve.lodBias.ToString("0.00") + ":"); for (int L = 0; L < m.lodCount; L++) o.Append(" " + Tris(m, L)); o.Append("\n");
        }
        AssetDatabase.SaveAssets(); return o.ToString();
    }

    public static string Pictures()
    {
        int n = 0; AssetDatabase.StartAssetEditing(); try
        {
            foreach (var id in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/ModelTex", "Assets/Resources/People" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(id); if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue; bool flat = ti.textureType == TextureImporterType.NormalMap || !ti.sRGBTexture, car = false; foreach (var c in new[] { "HondaE", "Porsche930", "Camry", "Fortuner", "Vellfire", "Prius", "Accent" }) car |= p.Contains("/" + c + "/");
                bool player = p.Contains("/Remy/"); if (player || !(car || flat) || ti.maxTextureSize <= 1024) { if (!p.EndsWith(".png") || ti.textureCompression != TextureImporterCompression.Uncompressed) continue; ti.textureCompression = TextureImporterCompression.Compressed; ti.SaveAndReimport(); n++; continue; }
                ti.maxTextureSize = 1024; if (ti.textureCompression == TextureImporterCompression.Uncompressed) ti.textureCompression = TextureImporterCompression.Compressed; ti.SaveAndReimport(); n++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); } return n + " pictures made smaller\n";
    }
}
