using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The version of a car for beyond some 35 m (Resources/Cars/<car>/far.asset, shader FreeRoam/CarFar): only what can be seen from outside, gathered on a 2.5 cm grid, one piece with its colours in the corners, then simplified by Unity's mesh levels, which keep the shape (the grid alone at 7 cm dented every panel).
// The scanned cars cannot get below 80 000 triangles in 53 parts by themselves. Run CarFar.Make() after changing a car.
public static class CarFar
{
    const float G = 0.025f; const int MOST = 15000; const int LAYER = 31;
    static readonly Dictionary<Texture, Texture2D> small = new Dictionary<Texture, Texture2D>();
    // a texture brought down to at most 1024 across, readable, in linear colours
    static Texture2D Small(Texture t)
    {
        if (!t) return null; if (small.TryGetValue(t, out var x)) return x; int s = Mathf.Clamp(Mathf.ClosestPowerOfTwo(t.width), 16, 1024); var a = RenderTexture.GetTemporary(s, s, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); Graphics.Blit(t, a);
        RenderTexture.active = a; x = new Texture2D(s, s, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Repeat }; x.ReadPixels(new Rect(0, 0, s, s), 0, 0); x.Apply(); RenderTexture.active = null; RenderTexture.ReleaseTemporary(a); return small[t] = x;
    }
    static float F(Material m, float d, params string[] n) { foreach (var k in n) if (m.HasFloat(k)) return m.GetFloat(k); return d; }
    public static string Make()
    {
        string log = ""; small.Clear();
        foreach (var dir in AssetDatabase.GetSubFolders("Assets/Resources/Cars"))
        {
            string n = System.IO.Path.GetFileName(dir); var pf = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "/" + n + ".prefab"); if (!pf) continue; var cm = pf.GetComponent<CarModel>();
            var P = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<int>(); var K = new List<int>(); var clearT = new List<bool>(); var fine = new List<bool>(); var uv = new List<Vector2>(); var mats = new List<(Color c, float a, float s, float m, Texture2D t)>();   // every triangle with its material
            foreach (var r in pf.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = r.GetComponent<MeshFilter>().sharedMesh; var ms = r.sharedMaterials; var at = Vector3.zero; if (r.name.StartsWith("wheel") && int.TryParse(r.name.Substring(5), out int w) && w < cm.hubs.Length) at = cm.hubs[w];
                int L = 0; while (L < m.lodCount - 1 && Count(m, L) > 160000) L++; int off = P.Count; foreach (var v in m.vertices) P.Add(v + at); N.AddRange(m.normals); if (m.uv.Length == m.vertexCount) uv.AddRange(m.uv); while (uv.Count < P.Count) uv.Add(Vector2.zero);
                for (int s = 0; s < m.subMeshCount && s < ms.Length; s++)
                {
                    var q = ms[s]; if (!q) continue; int kind = Vehicle.LampKind(cm, q); bool clear = q.renderQueue > 2500; Color c = q.HasColor("baseColorFactor") ? q.GetColor("baseColorFactor") : q.HasColor("_BaseColor") ? q.GetColor("_BaseColor") : Color.white; c = c.linear; var tex = Small(q.HasTexture("baseColorTexture") ? q.GetTexture("baseColorTexture") : q.HasTexture("_BaseMap") ? q.GetTexture("_BaseMap") : null);
                    float code = (kind & 1) != 0 ? 0.25f : (kind & 2) != 0 ? 0.5f : (kind & 4) != 0 ? 0.75f : clear ? 1f : 0f; mats.Add((c, code, 1f - F(q, 0.6f, "roughnessFactor"), F(q, 0f, "metallicFactor", "_Metallic") * 0.7f, tex)); int id = mats.Count - 1;
                    foreach (var i in m.lodCount > 1 ? m.GetTriangles(s, L, true) : m.GetTriangles(s, true)) T.Add(i + off); while (K.Count < T.Count / 3) { K.Add(id); clearT.Add(clear); fine.Add(r.name.StartsWith("wheel")); }
                }
            }
            // what is seen from outside: a ray from just above the triangle gets away in at least one of 40 directions
            var To = new List<int>(); for (int t = 0; t < K.Count; t++) if (!clearT[t]) { To.Add(T[t * 3]); To.Add(T[t * 3 + 1]); To.Add(T[t * 3 + 2]); }
            var solid = new Mesh { indexFormat = IndexFormat.UInt32 }; solid.SetVertices(P); solid.SetTriangles(To, 0); var go = new GameObject("car solid") { layer = LAYER }; go.transform.position = new Vector3(0f, -900f, 0f); var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = solid; Physics.SyncTransforms(); bool back = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
            // a clear coat or sticker lies on something solid: the solid is what counts; a pane has nothing right behind it and hides what is inside
            var drop = new bool[K.Count]; for (int t = 0; t < K.Count; t++) if (clearT[t]) { Vector3 a = P[T[t * 3]], b = P[T[t * 3 + 1]], c = P[T[t * 3 + 2]], q = (a + b + c) / 3f + go.transform.position, fn = Vector3.Cross(b - a, c - a).normalized; drop[t] = fn == Vector3.zero || Physics.Raycast(q + fn * 0.03f, -fn, 0.06f, 1 << LAYER); if (!drop[t]) { To.Add(T[t * 3]); To.Add(T[t * 3 + 1]); To.Add(T[t * 3 + 2]); } }
            solid.SetTriangles(To, 0); mc.sharedMesh = null; mc.sharedMesh = solid; Physics.SyncTransforms();
            var dirs = new List<Vector3>(); for (int i = 0; i < 48; i++) { float y = 1f - (i + 0.5f) / 48f * 1.25f, a = i * 2.39996f, q = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)); dirs.Add(new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q)); }
            var cell = new Dictionary<(Vector3Int, int), int>(); var sum = new List<Vector3>(); var nor = new List<Vector3>(); var col = new List<Color>(); var cnt = new List<int>(); var ids = new List<int>(); var outT = new List<int>(); var seen = new HashSet<(int, int, int)>(); var looked = new Dictionary<(Vector3Int, int), bool>(); int kept = 0;
            for (int t = 0; t < K.Count; t++)
            {
                if (drop[t]) continue; float g = fine[t] ? G * 0.6f : G; Vector3 a = P[T[t * 3]], b = P[T[t * 3 + 1]], c = P[T[t * 3 + 2]], mid = (a + b + c) / 3f, fn = Vector3.Cross(b - a, c - a).normalized; if (fn == Vector3.zero) continue; var lk = (Vector3Int.RoundToInt(mid / 0.035f), K[t] * 7 + (Mathf.Abs(fn.y) > 0.6f ? 1 : Mathf.Abs(fn.x) > 0.6f ? 2 : 3));
                if (!looked.TryGetValue(lk, out bool vis)) { foreach (var d in dirs) { var o = mid + go.transform.position + d * 0.012f; if (!Physics.Raycast(o, d, 8f, 1 << LAYER)) { vis = true; break; } } looked[lk] = vis; }
                if (!vis) continue; kept++; int A = C(T[t * 3]), B = C(T[t * 3 + 1]), D = C(T[t * 3 + 2]); if (A == B || B == D || A == D) continue; int lo = Mathf.Min(A, Mathf.Min(B, D)), hi = Mathf.Max(A, Mathf.Max(B, D)); if (!seen.Add((lo, A + B + D - lo - hi, hi))) continue; outT.Add(A); outT.Add(B); outT.Add(D);
                int C(int i) { var k = (Vector3Int.RoundToInt(P[i] / g), K[t]); if (!cell.TryGetValue(k, out int x)) { cell[k] = x = sum.Count; sum.Add(Vector3.zero); nor.Add(Vector3.zero); col.Add(Color.clear); cnt.Add(0); ids.Add(K[t]); } sum[x] += P[i]; nor[x] += N[i]; var tx = mats[K[t]].t; col[x] += tx ? tx.GetPixelBilinear(uv[i].x, uv[i].y) : Color.white; cnt[x]++; return x; }
            }
            Physics.queriesHitBackfaces = back; Object.DestroyImmediate(go); Object.DestroyImmediate(solid);
            var V = new Vector3[sum.Count]; var NN = new Vector3[V.Length]; var CC = new Color[V.Length]; var U = new Vector2[V.Length]; for (int i = 0; i < V.Length; i++) { V[i] = sum[i] / cnt[i]; NN[i] = nor[i].sqrMagnitude > 1e-6f ? nor[i].normalized : Vector3.up; var q = mats[ids[i]]; CC[i] = new Color(q.c.r * col[i].r / cnt[i], q.c.g * col[i].g / cnt[i], q.c.b * col[i].b / cnt[i], q.a); U[i] = new Vector2(q.s, q.m); }
            var far = new Mesh { name = n + " far", indexFormat = V.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; far.SetVertices(V); far.SetNormals(NN); far.SetColors(CC); far.SetUVs(0, U); far.SetTriangles(outT, 0); far.RecalculateBounds();
            MeshLodUtility.GenerateMeshLods(far, 9); int cut = 0; while (cut < far.lodCount - 2 && far.GetLod(0, cut).indexCount / 3 > MOST) cut++; string lv = ""; for (int L = 0; L < far.lodCount; L++) lv += " " + far.GetLod(0, L).indexCount / 3; far = Diet.Lighter(far, cut);
            string path = dir + "/far.asset"; var ex = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (ex) EditorUtility.CopySerialized(far, ex); else AssetDatabase.CreateAsset(far, path); log += n + " " + K.Count / 1000 + "k -> seen " + kept / 1000 + "k -> " + outT.Count / 3 + " levels" + lv + " kept from " + cut + "\n";
        }
        AssetDatabase.SaveAssets(); return log;
    }
    static long Count(Mesh m, int L) { long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.lodCount > 1 ? (long)m.GetLod(s, L).indexCount / 3 : (long)m.GetIndexCount(s) / 3; return t; }
}
