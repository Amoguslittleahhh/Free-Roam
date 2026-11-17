using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Turns a downloaded car (Assets/Sketchfab/Cars/*.glb) into a game-ready prefab in Assets/Resources/Cars:
//  - turned so the car points along +Z, scaled to the real car's length, tyres standing on y = 0
//  - every mesh baked into one body mesh (one submesh per material) plus four wheel meshes centred on their hubs,
//    found from the geometry (tyre contact patches at the four corners, tyre radius from the gap under the wheel arch)
//  - Mesh LODs generated so thirty detailed cars can be on screen
// The measured wheel positions and tyre radius go into a CarModel component; Vehicle uses them for its physics.
public static class CarPrep
{
    public class Cfg { public string file; public float length; public string paint; public bool flip; public string[] drop = new string[0]; public float frontZ = float.NaN, rearZ = float.NaN, gap = 0.03f; }
    public static readonly Dictionary<string, Cfg> Cars = new Dictionary<string, Cfg>
    {
        // lengths from the makers' data sheets (mm)
        { "HondaE",     new Cfg { file = "HondaE",     length = 3.894f, paint = "CarPaintWhite", flip = true, drop = new[] { "SombraSuelo" } } },
        { "Camry",      new Cfg { file = "Camry",      length = 4.885f, paint = "Paint_Color" } },
        { "Prius",      new Cfg { file = "Prius",      length = 4.540f, paint = "Carro_Pintura" } },
        { "Fortuner",   new Cfg { file = "Fortuner",   length = 4.795f, paint = "carpaint" } },
        { "Porsche930", new Cfg { file = "Porsche930", length = 4.291f, paint = "paint", drop = new[] { "material_0", "Object_76" } } },
        { "Vellfire",   new Cfg { file = "Vellfire",   length = 4.935f, paint = "primary", flip = true } },
        { "Accent",     new Cfg { file = "Accent",     length = 4.370f, paint = "body", flip = true } },
    };

    class Part { public Vector3[] v; public Vector3[] n; public Vector4[] t; public Vector2[] uv; public List<int[]> subs = new List<int[]>(); public Material[] mats; }

    [MenuItem("Tools/Free Roam/Prepare cars")]
    public static void All() { foreach (var k in Cars.Keys) Prep(k); }

    public static string Prep(string key)
    {
        var cfg = Cars[key];
        var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sketchfab/Cars/" + cfg.file + ".glb");
        if (src == null) return key + ": no model";
        var inst = Object.Instantiate(src);
        var parts = new List<Part>();
        try
        {
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                Mesh m = null; Matrix4x4 M = r.transform.localToWorldMatrix;
                if (r is MeshRenderer) { var mf = r.GetComponent<MeshFilter>(); if (mf) m = mf.sharedMesh; }
                else if (r is SkinnedMeshRenderer sk) { m = new Mesh(); sk.BakeMesh(m, true); M = r.transform.localToWorldMatrix; }
                if (m == null || System.Array.IndexOf(cfg.drop, r.name) >= 0) continue;
                var p = new Part { mats = r.sharedMaterials };
                var v = m.vertices; var n = m.normals; var t = m.tangents; p.uv = m.uv;
                p.v = new Vector3[v.Length]; p.n = new Vector3[v.Length]; p.t = t.Length == v.Length ? new Vector4[v.Length] : null;
                for (int i = 0; i < v.Length; i++)
                {
                    p.v[i] = M.MultiplyPoint3x4(v[i]);
                    p.n[i] = n.Length == v.Length ? M.MultiplyVector(n[i]).normalized : Vector3.up;
                    if (p.t != null) { var tt = M.MultiplyVector(t[i]).normalized; p.t[i] = new Vector4(tt.x, tt.y, tt.z, t[i].w * Mathf.Sign(M.determinant)); }
                }
                if (M.determinant < 0) for (int s = 0; s < m.subMeshCount; s++) { var ix = m.GetTriangles(s); for (int i = 0; i < ix.Length; i += 3) (ix[i + 1], ix[i + 2]) = (ix[i + 2], ix[i + 1]); p.subs.Add(ix); }
                else for (int s = 0; s < m.subMeshCount; s++) p.subs.Add(m.GetTriangles(s));
                // drop ground-shadow planes and anything the config names
                for (int s = 0; s < p.subs.Count && s < p.mats.Length; s++) if (p.mats[s] != null) foreach (var d in cfg.drop) if (p.mats[s].name.Contains(d)) p.subs[s] = new int[0];
                parts.Add(p);
            }
        }
        finally { Object.DestroyImmediate(inst); }

        // flat sheets lying at the very bottom (baked ground shadows, decals on the floor) are not part of the car
        var b = Bounds(parts);
        float span = Mathf.Max(b.size.x, b.size.z);
        parts.RemoveAll(p => { var pb = Bounds(new List<Part> { p }); return pb.size.y < span * 0.004f && pb.min.y < b.min.y + b.size.y * 0.03f && Mathf.Max(pb.size.x, pb.size.z) > span * 0.05f; });
        // orientation: the longer horizontal axis is the car's length
        b = Bounds(parts);
        Quaternion rot = b.size.x > b.size.z ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;
        if (cfg.flip) rot = Quaternion.Euler(0, 180, 0) * rot;
        Apply(parts, Matrix4x4.Rotate(rot));
        b = Bounds(parts);
        float s0 = cfg.length / b.size.z;
        Apply(parts, Matrix4x4.Scale(Vector3.one * s0) * Matrix4x4.Translate(new Vector3(-b.center.x, -b.min.y, -b.center.z)));
        b = Bounds(parts);

        // wheels: at each corner, every low cluster of vertices is a candidate contact patch; the real tyre is the one
        // with a solid column of geometry up to 2r and then a gap (the wheel-arch clearance), and a tread as long as it is tall
        var hubs = new Vector3[4]; var radii = new float[4]; var outer = new float[4]; var width = new float[4];
        // tyres: connected mesh islands that are round seen from the side (as tall as they are long), 0.5-0.9 m across,
        // 0.1-0.45 m wide, out at a corner of the car. The biggest such island at each corner is that corner's tyre.
        var isl = Islands(parts);
        string log = "";
        var cand = new Bounds?[4];
        float floorY = Bounds(parts).min.y;
        foreach (var ib in isl)
        {
            var e3 = ib.size;
            if (e3.y < 0.5f || e3.y > 0.9f || Mathf.Abs(e3.y - e3.z) > 0.06f * e3.y || e3.x < 0.1f || e3.x > 0.55f || Mathf.Abs(ib.center.x) < 0.4f || ib.min.y > floorY + 0.15f) continue;
            int q = (ib.center.z > 0 ? 0 : 2) + (ib.center.x < 0 ? 0 : 1);
            float hint = q < 2 ? cfg.frontZ : cfg.rearZ;
            if (!float.IsNaN(hint) && Mathf.Abs(ib.center.z - hint) > 0.3f) continue;
            if (cand[q] == null || e3.y > cand[q].Value.size.y + 0.005f || (Mathf.Abs(e3.y - cand[q].Value.size.y) < 0.005f && Mathf.Abs(ib.center.x) > Mathf.Abs(cand[q].Value.center.x))) cand[q] = ib;
        }
        for (int q = 0; q < 4; q++)
        {
            if (cand[q] == null) { string d = ""; foreach (var ib in isl) if (ib.size.y > 0.35f && Mathf.Abs(ib.center.x) > 0.3f && ib.min.y < floorY + 0.3f) d += " [" + ib.center.ToString("F2") + " " + ib.size.ToString("F2") + "]"; return key + ": no tyre island at corner " + q + " floor " + floorY + d; }
            var c = cand[q].Value; float sx = q % 2 == 0 ? -1f : 1f;
            radii[q] = c.size.y * 0.5f; outer[q] = Mathf.Abs(c.center.x) + c.extents.x; width[q] = c.size.x;
            hubs[q] = new Vector3(c.center.x, c.center.y, c.center.z);
            log += $" w{q}: z={c.center.z:F3} r={radii[q]:F3} w={c.size.x:F3}";
        }
        // ground = the bottom of the tyres (spoilers and exhausts may hang lower in the model, never below the tyres in reality)
        float ground = 1e9f; for (int q = 0; q < 4; q++) ground = Mathf.Min(ground, hubs[q].y - radii[q]);
        for (int q = 0; q < 4; q++) hubs[q].x = Mathf.Sign(hubs[q].x) * (outer[q] - 0.12f);   // the steering axis sits inboard of the tyre's outer face
        Apply(parts, Matrix4x4.Translate(new Vector3(0, -ground, 0))); for (int q = 0; q < 4; q++) hubs[q].y -= ground;
        float R = (radii[0] + radii[1] + radii[2] + radii[3]) / 4f;

        // split triangles: a triangle belongs to wheel q when all its corners are inside that tyre's cylinder
        var bodyB = new Dictionary<Material, List<int>>(); var wheelB = new Dictionary<Material, List<int>>[4];
        for (int q = 0; q < 4; q++) wheelB[q] = new Dictionary<Material, List<int>>();
        var V = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var UV = new List<Vector2>(); var owner = new List<int>();
        var wV = new List<Vector3>[4]; var wN = new List<Vector3>[4]; var wT = new List<Vector4>[4]; var wUV = new List<Vector2>[4];
        for (int q = 0; q < 4; q++) { wV[q] = new List<Vector3>(); wN[q] = new List<Vector3>(); wT[q] = new List<Vector4>(); wUV[q] = new List<Vector2>(); }
        int bodyTris = 0, wheelTris = 0;
        foreach (var p in parts)
        {
            int baseB = V.Count; var mapW = new Dictionary<int, int>[4]; for (int q = 0; q < 4; q++) mapW[q] = new Dictionary<int, int>();
            V.AddRange(p.v); N.AddRange(p.n); for (int i = 0; i < p.v.Length; i++) { T.Add(p.t != null ? p.t[i] : new Vector4(1, 0, 0, 1)); UV.Add(p.uv != null && p.uv.Length == p.v.Length ? p.uv[i] : Vector2.zero); }
            for (int s = 0; s < p.subs.Count; s++)
            {
                var mat = s < p.mats.Length ? p.mats[s] : null; if (mat == null) continue;
                var ix = p.subs[s];
                for (int i = 0; i < ix.Length; i += 3)
                {
                    int w = -1;
                    for (int q = 0; q < 4 && w < 0; q++) if (InWheel(p.v[ix[i]], hubs[q], outer[q], radii[q], q, width[q]) && InWheel(p.v[ix[i + 1]], hubs[q], outer[q], radii[q], q, width[q]) && InWheel(p.v[ix[i + 2]], hubs[q], outer[q], radii[q], q, width[q])) w = q;
                    if (w < 0)
                    {
                        if (!bodyB.TryGetValue(mat, out var l)) bodyB[mat] = l = new List<int>();
                        l.Add(baseB + ix[i]); l.Add(baseB + ix[i + 1]); l.Add(baseB + ix[i + 2]); bodyTris++;
                    }
                    else
                    {
                        if (!wheelB[w].TryGetValue(mat, out var l)) wheelB[w][mat] = l = new List<int>();
                        for (int k = 0; k < 3; k++)
                        {
                            int o = ix[i + k];
                            if (!mapW[w].TryGetValue(o, out int ni)) { ni = wV[w].Count; mapW[w][o] = ni; wV[w].Add(p.v[o] - hubs[w]); wN[w].Add(p.n[o]); wT[w].Add(p.t != null ? p.t[o] : new Vector4(1, 0, 0, 1)); wUV[w].Add(p.uv != null && p.uv.Length == p.v.Length ? p.uv[o] : Vector2.zero); }
                            l.Add(ni);
                        }
                        wheelTris++;
                    }
                }
            }
        }

        // write assets
        string dir = "Assets/Resources/Cars/" + key; Directory.CreateDirectory(dir);
        var root = new GameObject(key);
        var cm = root.AddComponent<CarModel>();
        cm.hubs = hubs; cm.radius = R; cm.size = Bounds(parts).size; cm.paintMaterial = cfg.paint;
        var bodyMesh = Build(key + "_body", V, N, T, UV, bodyB, out var bodyMats);
        bodyMesh = Save(bodyMesh, dir + "/body.asset");
        var go = new GameObject("body"); go.transform.SetParent(root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = bodyMesh; go.AddComponent<MeshRenderer>().sharedMaterials = bodyMats;
        for (int q = 0; q < 4; q++)
        {
            var wm = Build(key + "_wheel" + q, wV[q], wN[q], wT[q], wUV[q], wheelB[q], out var wm2);
            wm = Save(wm, dir + "/wheel" + q + ".asset");
            var wg = new GameObject("wheel" + q); wg.transform.SetParent(root.transform, false); wg.transform.localPosition = hubs[q];
            wg.AddComponent<MeshFilter>().sharedMesh = wm; wg.AddComponent<MeshRenderer>().sharedMaterials = wm2;
        }
        PrefabUtility.SaveAsPrefabAsset(root, dir + "/" + key + ".prefab");
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        var sz2 = Bounds(parts).size;
        return $"{key}: size {sz2.x:F3} x {sz2.y:F3} x {sz2.z:F3}  wheelbase {hubs[0].z - hubs[2].z:F3} track {hubs[1].x - hubs[0].x + 0.24f:F3} R {R:F3}  body {bodyTris / 1000}k wheels {wheelTris / 1000}k |{log}";
    }

    // connected pieces of geometry (vertices welded at 1 mm), as bounds
    static List<Bounds> Islands(List<Part> parts)
    {
        var res = new List<Bounds>();
        foreach (var p in parts)
        {
            int n = p.v.Length; var par = new int[n]; for (int i = 0; i < n; i++) par[i] = i;
            int Find(int x) { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; }
            void Union(int x, int y) { x = Find(x); y = Find(y); if (x != y) par[x] = y; }
            var weld = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < n; i++) { var k = Vector3Int.RoundToInt(p.v[i] * 1000f); if (weld.TryGetValue(k, out int j)) Union(i, j); else weld[k] = i; }
            var used = new bool[n];
            foreach (var ix in p.subs) for (int i = 0; i < ix.Length; i += 3) { Union(ix[i], ix[i + 1]); Union(ix[i], ix[i + 2]); used[ix[i]] = used[ix[i + 1]] = used[ix[i + 2]] = true; }
            var bd = new Dictionary<int, Bounds>();
            for (int i = 0; i < n; i++) { if (!used[i]) continue; int r = Find(i); if (bd.TryGetValue(r, out var b)) { b.Encapsulate(p.v[i]); bd[r] = b; } else bd[r] = new Bounds(p.v[i], Vector3.zero); }
            res.AddRange(bd.Values);
        }
        return res;
    }

    static bool InWheel(Vector3 p, Vector3 hub, float xo, float r, int q, float w)
    {
        float sx = q % 2 == 0 ? -1f : 1f, ax = p.x * sx;
        if (ax < xo - Mathf.Max(0.34f, w + 0.06f) || ax > xo + 0.02f) return false;   // the whole tyre and rim, however wide
        float dy = p.y - hub.y, dz = p.z - hub.z;
        return dy * dy + dz * dz < r * r * 1.06f;
    }


    static Mesh Build(string name, List<Vector3> V, List<Vector3> N, List<Vector4> T, List<Vector2> UV, Dictionary<Material, List<int>> subs, out Material[] mats)
    {
        // keep only the vertices used, in one compact mesh
        var map = new Dictionary<int, int>(); var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<Vector4>(); var uv = new List<Vector2>();
        var lists = new List<int[]>(); var ms = new List<Material>();
        foreach (var kv in subs)
        {
            var src = kv.Value; var dst = new int[src.Count];
            for (int i = 0; i < src.Count; i++)
            {
                int o = src[i];
                if (!map.TryGetValue(o, out int ni)) { ni = v.Count; map[o] = ni; v.Add(V[o]); n.Add(N[o]); t.Add(T[o]); uv.Add(UV[o]); }
                dst[i] = ni;
            }
            lists.Add(dst); ms.Add(kv.Key);
        }
        var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        m.SetVertices(v); m.SetNormals(n); m.SetTangents(t); m.SetUVs(0, uv);
        m.subMeshCount = lists.Count;
        for (int i = 0; i < lists.Count; i++) m.SetTriangles(lists[i], i, false);
        m.RecalculateBounds();
        if (v.Count > 0) MeshLodUtility.GenerateMeshLods(m, 6);
        mats = ms.ToArray();
        return m;
    }

    static Mesh Save(Mesh m, string path) { var ex = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (ex) { EditorUtility.CopySerialized(m, ex); return ex; } AssetDatabase.CreateAsset(m, path); return m; }

    static Bounds Bounds(List<Part> parts)
    {
        bool f = true; var b = new Bounds();
        foreach (var p in parts)
        {
            var used = new HashSet<int>(); foreach (var s in p.subs) foreach (var i in s) used.Add(i);
            foreach (var i in used) { if (f) { b = new Bounds(p.v[i], Vector3.zero); f = false; } else b.Encapsulate(p.v[i]); }
        }
        return b;
    }
    static void Apply(List<Part> parts, Matrix4x4 M)
    {
        foreach (var p in parts)
        {
            for (int i = 0; i < p.v.Length; i++) { p.v[i] = M.MultiplyPoint3x4(p.v[i]); p.n[i] = M.MultiplyVector(p.n[i]).normalized; if (p.t != null) { var tt = M.MultiplyVector(p.t[i]).normalized; p.t[i] = new Vector4(tt.x, tt.y, tt.z, p.t[i].w); } }
        }
    }

    // looking straight down into the cabin with the roof cut away (to see which side the steering wheel is on)
    public static string TopCut(string key, string outPng)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Cars/" + key + "/" + key + ".prefab");
        var go = Object.Instantiate(pf); go.transform.position = new Vector3(0, -1000, 0);
        var cm = pf.GetComponent<CarModel>();
        var cam = new GameObject("pc").AddComponent<Camera>(); var lg = new GameObject("pl").AddComponent<Light>(); lg.type = LightType.Directional; lg.transform.rotation = Quaternion.Euler(90, 0, 0); lg.intensity = 2f; lg.shadows = LightShadows.None;
        cam.orthographic = true; cam.orthographicSize = cm.size.z * 0.55f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.gray;
        cam.transform.position = go.transform.position + new Vector3(0, cm.size.y * 0.78f, 0); cam.transform.rotation = Quaternion.Euler(90, 0, 0);
        cam.nearClipPlane = 0.01f; cam.farClipPlane = 3f;
        var rt = new RenderTexture(720, 1280, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(720, 1280, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 720, 1280), 0, 0); tex.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(outPng, tex.EncodeToPNG());
        Object.DestroyImmediate(go); Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(lg.gameObject); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        return outPng;
    }

    // a three-quarter view of a prepared car, saved as a PNG for checking
    public static string Preview(string key, string outPng, float yaw = 35f)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Cars/" + key + "/" + key + ".prefab");
        if (pf == null) return "no prefab";
        var go = Object.Instantiate(pf); go.transform.position = new Vector3(0, -1000, 0);
        var cam = new GameObject("pc").AddComponent<Camera>(); var lg = new GameObject("pl").AddComponent<Light>(); lg.type = LightType.Directional; lg.transform.rotation = Quaternion.Euler(40, -30, 0); lg.intensity = 1.5f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.65f); cam.fieldOfView = 30f;
        var b = new Bounds(go.transform.position, Vector3.zero); foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        cam.transform.position = b.center + Quaternion.Euler(-14f, yaw, 0) * Vector3.forward * (b.extents.magnitude * 4.2f); cam.transform.LookAt(b.center);
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
        var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(outPng, tex.EncodeToPNG());
        Object.DestroyImmediate(go); Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(lg.gameObject); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        return outPng;
    }
}
