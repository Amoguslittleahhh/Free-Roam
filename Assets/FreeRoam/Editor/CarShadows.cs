using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// A car throws its shadow with a plain, coarse copy of itself (Resources/Cars/<car>/shadow.asset): the scanned bodies have up to 1.9 million triangles in up to 53 parts, and even their coarsest detail level 80 000.
// All solid parts and the four wheels, corners gathered on a 4.5 cm grid and drawn 2 cm inwards (so the car's own paint does not fall into this shadow). Run CarShadows.Make() after changing a car.
public static class CarShadows
{
    public static string Make()
    {
        string log = "";
        foreach (var dir in AssetDatabase.GetSubFolders("Assets/Resources/Cars"))
        {
            string n = System.IO.Path.GetFileName(dir); var pf = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "/" + n + ".prefab"); if (!pf) continue; var cm = pf.GetComponent<CarModel>(); const float G = 0.045f;
            var cell = new Dictionary<Vector3Int, int>(); var sum = new List<Vector3>(); var nor = new List<Vector3>(); var cnt = new List<int>(); var tris = new List<int>(); var seen = new HashSet<(int, int, int)>();
            foreach (var r in pf.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = r.GetComponent<MeshFilter>().sharedMesh; var mats = r.sharedMaterials; var at = Vector3.zero; if (r.name.StartsWith("wheel") && int.TryParse(r.name.Substring(5), out int w) && w < cm.hubs.Length) at = new Vector3(cm.hubs[w].x, cm.hubs[w].y, cm.hubs[w].z);
                int L = 0; while (L < m.lodCount - 1 && Count(m, L) > 150000) L++; var v = m.vertices; var nn = m.normals;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var q = s < mats.Length ? mats[s] : null; if (!q || q.renderQueue > 2500 || q.FindPass("ShadowCaster") < 0) continue; var sub = m.lodCount > 1 ? m.GetTriangles(s, L, true) : m.GetTriangles(s, true);
                    for (int i = 0; i + 2 < sub.Length; i += 3)
                    {
                        int A = P(sub[i]), B = P(sub[i + 1]), C = P(sub[i + 2]); if (A == B || B == C || A == C) continue; int lo = Mathf.Min(A, Mathf.Min(B, C)), hi = Mathf.Max(A, Mathf.Max(B, C)); if (!seen.Add((lo, A + B + C - lo - hi, hi))) continue; tris.Add(A); tris.Add(B); tris.Add(C);
                    }
                }
                int P(int i) { Vector3 p = v[i] + at; var k = Vector3Int.RoundToInt(p / G); if (!cell.TryGetValue(k, out int c)) { cell[k] = c = sum.Count; sum.Add(Vector3.zero); nor.Add(Vector3.zero); cnt.Add(0); } sum[c] += p; nor[c] += nn[i]; cnt[c]++; return c; }
            }
            var o = new Mesh { name = n + " shadow", indexFormat = IndexFormat.UInt32 }; var V = new Vector3[sum.Count]; var N = new Vector3[sum.Count]; for (int i = 0; i < V.Length; i++) { N[i] = nor[i].sqrMagnitude > 1e-6f ? nor[i].normalized : Vector3.up; V[i] = sum[i] / cnt[i] - N[i] * 0.02f; }
            o.SetVertices(V); o.SetNormals(N); o.SetTriangles(tris, 0); o.RecalculateBounds(); MeshLodUtility.GenerateMeshLods(o, 5);   // welded into one piece it can be thinned out properly
            { int L = 0; while (L < o.lodCount - 1 && o.GetLod(0, L).indexCount > 7000 * 3) L++; var t = o.GetTriangles(0, L, true); var map = new Dictionary<int, int>(); var v2 = new List<Vector3>(); var n2 = new List<Vector3>(); for (int i = 0; i < t.Length; i++) { if (!map.TryGetValue(t[i], out int k)) { map[t[i]] = k = v2.Count; v2.Add(V[t[i]]); n2.Add(N[t[i]]); } t[i] = k; } o = new Mesh { name = n + " shadow" }; o.SetVertices(v2); o.SetNormals(n2); o.SetTriangles(t, 0); o.RecalculateBounds(); tris = new List<int>(t); }
            string path = dir + "/shadow.asset"; var ex = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (ex) EditorUtility.CopySerialized(o, ex); else AssetDatabase.CreateAsset(o, path); log += n + " " + tris.Count / 3 + "  ";
        }
        AssetDatabase.SaveAssets(); return log;
    }
    static long Count(Mesh m, int L) { long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.lodCount > 1 ? (long)m.GetLod(s, L).indexCount / 3 : (long)m.GetIndexCount(s) / 3; return t; }
}
