using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The far version of a modelled building: five pictures of it (front, back, both sides, from above), taken straight on in even light, on five flat faces with cut-out outlines. 10 triangles instead of 11 000 in 43 parts.
// PropFar.Bake("Shophouse") writes Resources/Props/<key>/<key>_far.png/.mat/.asset; PropInstancer uses it beyond PropLods.farFrom.
public static class PropFar
{
    // eave: height of the eaves (share of the whole height) of a house with a pitched roof: above it the front and back faces lean back to the ridge and take the light as a roof does
    public static string Bake(string key, float from, float eave = 0f, bool tree = false)   // tree: two pictures that cross in the middle, seen from both sides, instead of the faces of a box
    {
        string dir = "Assets/Resources/Props/" + key + "/"; var pf = AssetDatabase.LoadAssetAtPath<GameObject>(dir + key + ".prefab"); var pl = pf.GetComponent<PropLods>(); var b = pl.lods[0].bounds; const float PX = 44f;   // pixels per metre
        var go = new GameObject("far bake"); go.transform.position = new Vector3(0f, -700f, 0f); go.AddComponent<MeshFilter>().sharedMesh = pl.lods[0]; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = pl.materials; Vector3 o = go.transform.position + b.center, e = b.extents;
        var (am, asky, ri, fog, sun) = (RenderSettings.ambientMode, RenderSettings.ambientLight, RenderSettings.reflectionIntensity, RenderSettings.fog, RenderSettings.sun); var lights = Object.FindObjectsByType<Light>(); foreach (var l in lights) l.enabled = false;
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.white; RenderSettings.reflectionIntensity = 0f; RenderSettings.fog = false;
        var cg = new GameObject("far cam"); var cam = cg.AddComponent<Camera>(); cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.allowHDR = false; cam.enabled = false; var ud = cam.GetUniversalAdditionalCameraData(); ud.renderPostProcessing = false; ud.renderShadows = false; ud.antialiasing = AntialiasingMode.None;
        // where the camera looks, its up, half width and half height of the picture
        var views = new (Vector3 look, Vector3 up, float w, float h, float d)[] { (Vector3.back, Vector3.up, e.x, e.y, e.z), (Vector3.forward, Vector3.up, e.x, e.y, e.z), (Vector3.left, Vector3.up, e.z, e.y, e.x), (Vector3.right, Vector3.up, e.z, e.y, e.x), (Vector3.down, Vector3.forward, e.x, e.z, e.y) };
        int W = 0, H = 0; foreach (var v in views) { W += Mathf.CeilToInt(v.w * 2f * PX) + 8; H = Mathf.Max(H, Mathf.CeilToInt(v.h * 2f * PX)); } int TW = Mathf.Min(4096, Mathf.NextPowerOfTwo(W)), TH = Mathf.Min(1024, Mathf.NextPowerOfTwo(H)); float k = Mathf.Min((float)TW / W, (float)TH / H) * PX;
        var tex = new Texture2D(TW, TH, TextureFormat.RGBA32, true); tex.SetPixels32(new Color32[TW * TH]); var mb = new Mesh { name = key + " far" }; var V = new System.Collections.Generic.List<Vector3>(); var N = new System.Collections.Generic.List<Vector3>(); var U = new System.Collections.Generic.List<Vector2>(); var T = new System.Collections.Generic.List<int>(); int at = 4;
        for (int i = 0; i < 5; i++)
        {
            var v = views[i]; int w = Mathf.RoundToInt(v.w * 2f * k), h = Mathf.RoundToInt(v.h * 2f * k); cam.orthographicSize = v.h; cam.aspect = v.w / v.h; cam.nearClipPlane = 0.1f; cam.farClipPlane = v.d * 2f + 2f; cg.transform.SetPositionAndRotation(o - v.look * (v.d + 1f), Quaternion.LookRotation(v.look, v.up));
            Color[] Shot(Color back) { var rt = new RenderTexture(w * 2, h * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.backgroundColor = back; cam.targetTexture = rt; cam.Render(); var half = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(rt, half); RenderTexture.active = half; var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(half); Object.DestroyImmediate(rt); var p = t.GetPixels(); Object.DestroyImmediate(t); return p; }
            var A = Shot(Color.black); var B = Shot(Color.white);   // against black and against white: the difference is what one sees through
            for (int q = 0; q < A.Length; q++) { float a = 1f - Mathf.Clamp01(((B[q].r - A[q].r) + (B[q].g - A[q].g) + (B[q].b - A[q].b)) / 3f); var c = a > 0.05f ? A[q] / Mathf.Max(a, 0.3f) : Color.clear; c.a = a; A[q] = c; }
            if (eave > 0f && i < 2) for (int q = (int)(eave * h) * w; q < A.Length; q++) if (A[q].r > A[q].g * 1.8f) { float al = A[q].a; A[q] *= 0.42f; A[q].a = al; }   // the modelled tiles shade each other: from afar the real roof is that much darker than its colour
            tex.SetPixels(at, 0, w, h, A); Vector3 right = Vector3.Cross(v.up, v.look), c0 = b.center - v.look * v.d * (i < 4 ? 0.97f : 0.75f); float u0 = (float)at / TW, u1 = (float)(at + w) / TW, v1 = (float)h / TH; at += w + 8;
            void Face(float y0, float y1, Vector3 lean)
            {   // y: -1 bottom, 1 top of the picture; lean: how far the upper edge stands back
                int n0 = V.Count; Vector3 n = Vector3.Cross(right, v.up * v.h * (y1 - y0) + lean).normalized; if (Vector3.Dot(n, v.look) > 0f) n = -n;
                for (int q = 0; q < 4; q++) { float sx = (q & 1) == 0 ? -1f : 1f, sy = q < 2 ? y0 : y1; V.Add(c0 + right * sx * v.w + v.up * sy * v.h + (q < 2 ? Vector3.zero : lean)); N.Add(n); U.Add(new Vector2(sx < 0f ? u0 : u1, v1 * (sy * 0.5f + 0.5f))); }
                foreach (int t in new[] { 0, 2, 1, 1, 2, 3 }) T.Add(n0 + t);
            }
            if (tree) { if (i == 0 || i == 2) { c0 = b.center; Face(-1f, 1f, Vector3.zero); for (int q = N.Count - 4; q < N.Count; q++) N[q] = (Vector3.up * 1.4f + N[q] * 0.3f).normalized; } } else if (eave <= 0f) Face(-1f, 1f, Vector3.zero); else if (i < 2) { float y = eave * 2f - 1f; Face(-1f, y, Vector3.zero); Face(y, 1f, v.look * v.d * 0.97f); } else if (i < 4) Face(-1f, 1f, Vector3.zero);
        }
        RenderSettings.ambientMode = am; RenderSettings.ambientLight = asky; RenderSettings.reflectionIntensity = ri; RenderSettings.fog = fog; foreach (var l in lights) l.enabled = true; Object.DestroyImmediate(cg); Object.DestroyImmediate(go);
        string png = dir + key + "_far.png"; File.WriteAllBytes(png, tex.EncodeToPNG()); AssetDatabase.ImportAsset(png); var ti = (TextureImporter)AssetImporter.GetAtPath(png); ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.5f; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 4096; ti.anisoLevel = 4; ti.SaveAndReimport();
        var mat = AssetDatabase.LoadAssetAtPath<Material>(dir + key + "_far.mat"); if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, dir + key + "_far.mat"); }
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png)); mat.SetFloat("_Smoothness", 0.12f); mat.SetFloat("_Metallic", 0f); mat.SetFloat("_AlphaClip", 1f); mat.EnableKeyword("_ALPHATEST_ON"); mat.SetFloat("_Cutoff", 0.5f); mat.renderQueue = 2450; if (tree) { mat.SetFloat("_Cull", 0f); mat.doubleSidedGI = true; mat.SetFloat("_Cutoff", 0.35f); } mat.enableInstancing = true; EditorUtility.SetDirty(mat);
        mb.SetVertices(V); mb.SetNormals(N); mb.SetUVs(0, U); mb.SetTriangles(T, 0); mb.RecalculateTangents(); mb.RecalculateBounds(); string mp = dir + key + "_far.asset"; var ex = AssetDatabase.LoadAssetAtPath<Mesh>(mp); if (ex) { EditorUtility.CopySerialized(mb, ex); mb = ex; } else AssetDatabase.CreateAsset(mb, mp);
        var inst = PrefabUtility.LoadPrefabContents(dir + key + ".prefab"); var p2 = inst.GetComponent<PropLods>(); p2.farMesh = mb; p2.farMaterial = mat; p2.farFrom = from; PrefabUtility.SaveAsPrefabAsset(inst, dir + key + ".prefab"); PrefabUtility.UnloadPrefabContents(inst); AssetDatabase.SaveAssets();
        return key + " " + TW + "x" + TH + " " + b.size;
    }
}
