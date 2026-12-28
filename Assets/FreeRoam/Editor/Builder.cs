using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Makes the game that runs without the Editor (Builds/FreeRoam/FreeRoam.exe). Two steps, because most materials are made by code and a build throws away every shader variant no asset asks for:
//   1. in Play, once everything has been seen (night and rain, too):  Builder.KeepShaders()   -> one small material per shader and keyword set in Resources/Keep
//   2. with Play stopped:  Builder.Build()
public static class Builder
{
    const string KEEP = "Assets/Resources/Keep";
    public static string KeepShaders()
    {
        Directory.CreateDirectory(KEEP); string dp = KEEP + "/dot.png"; if (!File.Exists(dp)) { var p = new Texture2D(4, 4); File.WriteAllBytes(dp, p.EncodeToPNG()); AssetDatabase.ImportAsset(dp); } var dot = AssetDatabase.LoadAssetAtPath<Texture2D>(dp);   // stands in for every texture
        int made = 0, all = 0; string lost = "";
        foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
        {
            if (!m || !m.shader || m.shader.name.StartsWith("Hidden/") || m.shader.name.StartsWith("GUI/") || m.name.StartsWith("keep ")) continue; string sp = AssetDatabase.GetAssetPath(m.shader); if (sp.Contains("/Editor/")) continue;
            var k = new List<string>(m.shaderKeywords); k.Sort(); string id = m.shader.name + "|" + string.Join(" ", k), file = KEEP + "/keep " + Hash128.Compute(id).ToString().Substring(0, 12) + ".mat"; all++;
            if (File.Exists(file)) continue; 
            var c = new Material(m) { name = "keep", enableInstancing = true }; foreach (int t in c.GetTexturePropertyNameIDs()) if (c.GetTexture(t)) c.SetTexture(t, c.GetTexture(t).dimension == UnityEngine.Rendering.TextureDimension.Tex2D ? dot : null); if (k.Contains("_EMISSION")) { c.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; if (c.HasColor("_EmissionColor")) c.SetColor("_EmissionColor", Color.white); }   // a full copy: the pipeline sets the keywords of a saved material anew from its numbers (a bare one lost "transparent", and smoke came out as white squares)
            c.shaderKeywords = k.ToArray(); AssetDatabase.CreateAsset(c, file); made++; AssetDatabase.SaveAssetIfDirty(c); AssetDatabase.ImportAsset(file); c = AssetDatabase.LoadAssetAtPath<Material>(file); foreach (var w in k) if (!c.IsKeywordEnabled(w) && !w.Contains("SSR") && !w.Contains("FOG_ON") && !w.EndsWith("_OFF") && !w.StartsWith("ETC1")) lost += "\n" + m.shader.name + " " + m.name + ": " + w;
        }
        AssetDatabase.SaveAssets(); return made + " new of " + all + (lost == "" ? "" : "; LOST:" + lost);
    }
    public static string Build(bool dev = false, string to = null)
    {
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D12 });   // what the Editor uses, too; a second one doubles the shaders
        // scripts as machine code (needs the Editor module "Windows Build Support (IL2CPP)" and the Visual Studio build tools): less processor work, which on a laptop chip means more power for the graphics
        var pc = UnityEditor.Build.NamedBuildTarget.Standalone; bool native = !dev && Directory.Exists(Path.Combine(BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.StandaloneWindows64, BuildOptions.None), "Variations/win64_player_nondevelopment_il2cpp"));
        PlayerSettings.SetScriptingBackend(pc, native ? ScriptingImplementation.IL2CPP : ScriptingImplementation.Mono2x); PlayerSettings.SetIl2CppCompilerConfiguration(pc, Il2CppCompilerConfiguration.Release); PlayerSettings.SetManagedStrippingLevel(pc, native ? ManagedStrippingLevel.Minimal : ManagedStrippingLevel.Disabled);
        var o = new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/SampleScene.unity" }, locationPathName = to ?? (dev ? "Builds/Dev/FreeRoam.exe" : "Builds/FreeRoam/FreeRoam.exe"), target = BuildTarget.StandaloneWindows64, options = dev ? BuildOptions.Development : BuildOptions.None };
        var r = BuildPipeline.BuildPlayer(o).summary; return r.result + " " + r.totalErrors + " errors, " + (r.totalSize >> 20) + " MB, " + r.totalTime.TotalMinutes.ToString("F1") + " min";
    }
}
