using UnityEditor;
using UnityEngine;

// Import settings for the pictures of Resources/Ruin (see Ruin.shader): the _n files are normals.
public static class RuinPrep
{
    public static string All() { string log = ""; foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Ruin" })) { string p = AssetDatabase.GUIDToAssetPath(g); var i = (TextureImporter)AssetImporter.GetAtPath(p); bool n = p.Contains("_n."); i.textureType = n ? TextureImporterType.NormalMap : TextureImporterType.Default; i.sRGBTexture = !n; i.wrapMode = TextureWrapMode.Repeat; i.anisoLevel = 8; i.mipmapEnabled = true; i.maxTextureSize = 1024; i.textureCompression = TextureImporterCompression.CompressedHQ; i.SaveAndReimport(); log += p + " "; } return log; }
}
