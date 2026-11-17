using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Builds URP Lit materials from photographed CC0 PBR sets (ambientCG, in _downloads/ambientcg) into Assets/Resources/PBR.
// Maps: Color -> _BaseMap, NormalGL -> _BumpMap, Metalness + (1 - Roughness) packed into _MetallicGlossMap (R, A),
// AmbientOcclusion -> _OcclusionMap, and for facades the lit-window Emission of the night variant -> _EmissionMap
// (its strength is driven by the time of day in DayNight). Tile size (metres per repeat) is stored in the material name table.
public static class TexPrep
{
    // name, day set, emission set (or null), metres per texture repeat (real size of the photographed patch)
    public static readonly (string name, string set, string emit, float metres)[] Sets =
    {
        ("FacadeBrickRed",  "Facade018A", "Facade018B", 13f),
        ("FacadeBrickGrey", "Facade019A", "Facade019B", 13f),
        ("FacadeBrickTan",  "Facade020A", "Facade020B", 13f),
        ("FacadeGlass",     "Facade002",  "Facade002",  24f),
        ("FacadeGlassDay",  "Facade001",  null,         24f),
        ("FacadeOffice",    "Facade006",  null,         24f),
        ("Road",            "Road011A",   null,         4f),
        ("Asphalt",         "Asphalt031", null,         3f),
        ("Paving",          "PavingStones136", null,    2.4f),
        ("Concrete",        "Concrete034", null,        1.1f),
        ("Grass",           "Grass004",   null,         1.4f),
    };

    [MenuItem("Tools/Free Roam/Prepare PBR materials")]
    public static string All() { var sb = new System.Text.StringBuilder(); foreach (var s in Sets) sb.Append(Prep(s.name) + "\n"); AssetDatabase.SaveAssets(); return sb.ToString(); }

    public static string Prep(string name)
    {
        var s = System.Array.Find(Sets, x => x.name == name);
        string src = "_downloads/ambientcg/" + s.set + "/" + s.set + "_2K-JPG_";
        string dir = "Assets/Resources/PBR/" + name; Directory.CreateDirectory(dir);
        string Copy(string map, string dst) { string f = src + map + ".jpg"; if (!File.Exists(f)) return null; File.Copy(f, dir + "/" + dst, true); return dir + "/" + dst; }
        string col = Copy("Color", "color.jpg"), nrm = Copy("NormalGL", "normal.jpg"), ao = Copy("AmbientOcclusion", "ao.jpg");
        string emit = null;
        if (s.emit != null) { string f = "_downloads/ambientcg/" + s.emit + "/" + s.emit + "_2K-JPG_Emission.jpg"; if (File.Exists(f)) { File.Copy(f, dir + "/emission.jpg", true); emit = dir + "/emission.jpg"; } }
        // metallic (R) + smoothness (A)
        string ms = dir + "/metal_smooth.png";
        {
            var rough = Load(src + "Roughness.jpg"); var metal = Load(src + "Metalness.jpg");
            int w = rough != null ? rough.width : 512, h = rough != null ? rough.height : 512;
            var o = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            var rp = rough?.GetPixels(); var mp = metal != null && metal.width == w ? metal.GetPixels() : null; var px = new Color[w * h];
            // real outdoor surfaces are rougher than these maps say (dry grass ~0.8, concrete paving ~0.65, asphalt ~0.7): floor the roughness
            float rMin = name == "Grass" ? 0.78f : name == "Paving" ? 0.62f : name == "Road" || name == "Asphalt" ? 0.66f : name == "Concrete" ? 0.68f : 0f;
            for (int i = 0; i < px.Length; i++) { float r = rp != null ? rp[i].r : 0.8f, m = mp != null ? mp[i].r : 0f; r = Mathf.Lerp(rMin, 1f, r); px[i] = new Color(m, 0, 0, 1f - r); }
            o.SetPixels(px); File.WriteAllBytes(ms, o.EncodeToPNG());
        }
        AssetDatabase.Refresh();
        Setup(col, false, true); Setup(nrm, true, false); Setup(ao, false, false); Setup(ms, false, false); Setup(emit, false, true);
        string mp2 = dir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(mp2);
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, mp2); }
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(col)); mat.SetColor("_BaseColor", Color.white);
        if (nrm != null) { mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nrm)); mat.SetFloat("_BumpScale", 1f); mat.EnableKeyword("_NORMALMAP"); }
        mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ms)); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); mat.SetFloat("_Smoothness", 1f); mat.SetFloat("_Metallic", 1f);
        if (ao != null) { mat.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ao)); mat.EnableKeyword("_OCCLUSIONMAP"); mat.SetFloat("_OcclusionStrength", 1f); }
        if (emit != null) { mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(emit)); mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", Color.black); mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return name + ": " + string.Join(", ", new[] { col, nrm, ao, emit }.Where2());
    }
    static IEnumerable<string> Where2(this string[] a) { foreach (var x in a) if (x != null) yield return Path.GetFileName(x); }

    static Texture2D Load(string f) { if (!File.Exists(f)) return null; var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); t.LoadImage(File.ReadAllBytes(f)); return t; }
    static void Setup(string path, bool normal, bool srgb)
    {
        if (path == null) return;
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.sRGBTexture = srgb; ti.mipmapEnabled = true; ti.anisoLevel = 8; ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.Compressed; ti.wrapMode = TextureWrapMode.Repeat;
        ti.SaveAndReimport();
    }
}
