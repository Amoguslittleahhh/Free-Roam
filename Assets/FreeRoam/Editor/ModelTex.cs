using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// The downloaded models (.glb) hold uncompressed pictures of up to 4096 px: 10 GB of memory with the whole city loaded, even a litter bin took 181 MB.
// This makes compressed copies (at most 2048 px; BC1 for opaque pictures, BC7 for normal maps and anything with transparency) with their own materials in
// Assets/Resources/ModelTex/<model>, and points the car or prop prefab at them, so the originals are no longer loaded. Run once per model after CarPrep / PropPrep.
public static class ModelTex
{
    const int MAX = 2048;
    public static string Run(string kind, string name)   // kind: "Cars" or "Props"
    {
        string pp = $"Assets/Resources/{kind}/{name}/{name}.prefab", dir = $"Assets/Resources/ModelTex/{name}"; Directory.CreateDirectory(dir);
        var root = PrefabUtility.LoadPrefabContents(pp); var map = new Dictionary<Material, Material>(); var tex = new Dictionary<Texture, Texture2D>(); var used = new HashSet<string>(); long bytes = 0;
        Material Conv(Material m)
        {
            if (m == null) return m;
            bool raw = AssetDatabase.GetAssetPath(m).EndsWith(".glb"); foreach (var p in m.GetTexturePropertyNames()) raw |= m.GetTexture(p) && AssetDatabase.GetAssetPath(m.GetTexture(p)).EndsWith(".glb");
            if (!raw) return m;
            if (map.TryGetValue(m, out var c)) return c;
            string n = m.name; foreach (char ch in Path.GetInvalidFileNameChars()) n = n.Replace(ch, '_'); string f = n; for (int k = 2; !used.Add(f.ToLowerInvariant()); k++) f = n + "_" + k;
            c = new Material(m); foreach (var p in m.GetTexturePropertyNames()) if (m.GetTexture(p) is Texture2D t) c.SetTexture(p, Shrink(t, p.ToLowerInvariant().Contains("normal") || p == "_BumpMap", dir, tex, ref bytes));
            AssetDatabase.CreateAsset(c, $"{dir}/{f}.mat"); map[m] = c; return c;
        }
        foreach (var r in root.GetComponentsInChildren<Renderer>(true)) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = Conv(ms[i]); r.sharedMaterials = ms; }
        var pl = root.GetComponent<PropLods>(); if (pl != null && pl.materials != null) for (int i = 0; i < pl.materials.Length; i++) pl.materials[i] = Conv(pl.materials[i]);
        PrefabUtility.SaveAsPrefabAsset(root, pp); PrefabUtility.UnloadPrefabContents(root); AssetDatabase.SaveAssets();
        return $"{name}: {map.Count} materials, {tex.Count} textures, {bytes >> 20} MB";
    }

    static Texture2D Shrink(Texture2D t, bool normal, string dir, Dictionary<Texture, Texture2D> done, ref long bytes)
    {
        if (done.TryGetValue(t, out var o)) return o;
        float k = Mathf.Min(1f, MAX / (float)Mathf.Max(t.width, t.height)); int w = Mathf.Max(4, Mathf.RoundToInt(t.width * k) / 4 * 4), h = Mathf.Max(4, Mathf.RoundToInt(t.height * k) / 4 * 4); bool srgb = t.isDataSRGB;
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear); Graphics.Blit(t, rt); var old = RenderTexture.active; RenderTexture.active = rt;
        o = new Texture2D(w, h, TextureFormat.RGBA32, true, !srgb) { name = t.name, wrapMode = t.wrapMode, filterMode = FilterMode.Trilinear, anisoLevel = 4 }; o.ReadPixels(new Rect(0, 0, w, h), 0, 0); o.Apply(true); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
        bool alpha = false; var px = o.GetPixels32(); for (int i = 0; i < px.Length && !alpha; i += 7) alpha = px[i].a < 250;
        // kept as ordinary picture files (a texture saved as an .asset is written as text, twice the size); Unity compresses them on import
        bool png = normal || alpha; string f = $"{dir}/t{done.Count}.{(png ? "png" : "jpg")}"; File.WriteAllBytes(f, png ? o.EncodeToPNG() : o.EncodeToJPG(93)); var wrap = t.wrapMode; Object.DestroyImmediate(o);
        AssetDatabase.ImportAsset(f); var ti = (TextureImporter)AssetImporter.GetAtPath(f);
        ti.textureType = TextureImporterType.Default; ti.sRGBTexture = srgb; ti.wrapMode = wrap; ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 4; ti.mipmapEnabled = true; ti.maxTextureSize = MAX; ti.npotScale = TextureImporterNPOTScale.None; ti.alphaIsTransparency = false;
        ti.textureCompression = png ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed; ti.SaveAndReimport();
        o = AssetDatabase.LoadAssetAtPath<Texture2D>(f); done[t] = o; bytes += (long)w * h * (png ? 8 : 4) / 6; return o;
    }
}
