using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Mixamo characters and motion-capture clips: imported as Humanoid rigs (so any clip drives any body), locomotion clips loop
// without root motion drift, and one Animator Controller blends idle -> walk -> jog -> sprint by measured speed, with aim and driving states.
public class MixamoImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.Contains("/Resources/People/") && !assetPath.Contains("/Resources/Anims/")) return;
        var mi = (ModelImporter)assetImporter;
        mi.animationType = ModelImporterAnimationType.Human;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.importAnimation = assetPath.Contains("/Anims/");
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        mi.isReadable = false;
        mi.importBlendShapes = false;
        if (assetPath.Contains("/People/")) mi.generateMeshLods = true;   // ~70 people on screen: coarser meshes with distance
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.Contains("/Resources/Anims/")) return;
        var mi = (ModelImporter)assetImporter;
        var clips = mi.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.loopTime = true; c.loopPose = true;
            c.lockRootRotation = true; c.keepOriginalOrientation = true;
            c.lockRootHeightY = true; c.keepOriginalPositionY = true;
            c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true;
        }
        mi.clipAnimations = clips;
    }
}

public static class MixamoSetup
{
    const string Ctrl = "Assets/Resources/People/People.controller";

    static AnimationClip Clip(string name) => AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/Anims/" + name + ".fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));

    // The FBX materials don't carry their textures into URP: build a URP Lit material per slot from the extracted maps
    // (diffuse, normal, opacity for hair and lashes) and point the model's material slots at them.
    static void FixMaterials()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/People" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(g); string model = System.IO.Path.GetFileNameWithoutExtension(path);
            string dir = "Assets/Resources/People/Textures/" + model;
            var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            var files = System.IO.Directory.GetFiles(dir, "*.png").Select(f => f.Replace('\\', '/')).ToArray();
            string Find(string key, string kind) => files.FirstOrDefault(f => System.IO.Path.GetFileName(f).ToLower().Contains(key.ToLower()) && System.IO.Path.GetFileName(f).Contains(kind));
            foreach (var n in files.Where(f => f.Contains("_Normal")))
            { var ti = (TextureImporter)AssetImporter.GetAtPath(n); if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); } }
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var names = go.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name).Distinct().ToList();
            foreach (var mn in names)
            {
                string low = mn.ToLower(); bool hair = low.Contains("hair") || low.Contains("lash");
                string key = model == "Remy" ? "Remy_" + (low.Contains("body") ? "Body" : low.Contains("bottom") ? "Bottom" : low.Contains("shoe") ? "Shoes" : low.Contains("top") ? "Top" : "Hair")
                                             : ((hair || low.EndsWith("body1")) && files.Any(f => f.Contains("1002_Diffuse")) ? "_1002" : "_1001");
                string dif = Find(key, "Diffuse"), nor = Find(key, "Normal"), opa = Find(key, "Opacity");
                var mat = new Material(lit) { name = mn };
                if (dif != null)
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dif);
                    if (opa != null) tex = Combine(dif, opa);
                    mat.SetTexture("_BaseMap", tex); mat.mainTexture = tex;
                }
                if (nor != null) { mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nor)); mat.EnableKeyword("_NORMALMAP"); }
                mat.SetFloat("_Smoothness", hair ? 0.35f : 0.3f);
                if (hair) { mat.SetFloat("_AlphaClip", 1f); mat.SetFloat("_Cutoff", 0.35f); mat.EnableKeyword("_ALPHATEST_ON"); mat.SetFloat("_Cull", 0f); mat.doubleSidedGI = true; }
                string mp = dir + "/" + mn + ".mat";
                AssetDatabase.DeleteAsset(mp); AssetDatabase.CreateAsset(mat, mp);
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mn), mat);
            }
            mi.SaveAndReimport();
        }
    }
    // diffuse colour with the opacity map in its alpha channel (hair cards are cut out by it)
    static Texture2D Combine(string dif, string opa)
    {
        string outp = dif.Replace("_Diffuse", "_DiffuseAlpha");
        foreach (var p in new[] { dif, opa }) { var ti = (TextureImporter)AssetImporter.GetAtPath(p); if (!ti.isReadable) { ti.isReadable = true; ti.SaveAndReimport(); } }
        var d = AssetDatabase.LoadAssetAtPath<Texture2D>(dif); var o = AssetDatabase.LoadAssetAtPath<Texture2D>(opa);
        var t = new Texture2D(d.width, d.height, TextureFormat.RGBA32, false);
        var dp = d.GetPixels(); var op = o.width == d.width ? o.GetPixels() : null;
        for (int i = 0; i < dp.Length; i++) dp[i].a = op != null ? op[i].grayscale : 1f;
        t.SetPixels(dp); t.Apply();
        System.IO.File.WriteAllBytes(outp, t.EncodeToPNG());
        AssetDatabase.ImportAsset(outp);
        var ti2 = (TextureImporter)AssetImporter.GetAtPath(outp); ti2.alphaIsTransparency = true; ti2.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(outp);
    }

    [MenuItem("Tools/Free Roam/Rebuild people animator")]
    public static string Build()
    {
        foreach (var p in new[] { "Assets/Resources/People", "Assets/Resources/Anims" })
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { p })) AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(g), ImportAssetOptions.ForceUpdate);
        // pull the textures embedded in each character FBX out as assets, so the imported materials can use them
        foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/People" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(g); var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            string dir = "Assets/Resources/People/Textures/" + System.IO.Path.GetFileNameWithoutExtension(path);
            System.IO.Directory.CreateDirectory(dir);
            mi.ExtractTextures(dir);
        }
        AssetDatabase.Refresh();
        foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/People" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(g); var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            mi.materialSearch = ModelImporterMaterialSearch.Everywhere; mi.materialName = ModelImporterMaterialName.BasedOnTextureName;
            mi.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
            mi.SaveAndReimport();
        }
        FixMaterials();
        AssetDatabase.DeleteAsset(Ctrl);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(Ctrl);
        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter("Aim", AnimatorControllerParameterType.Int);     // 0 none, 1 rifle, 2 pistol
        ac.AddParameter("Seated", AnimatorControllerParameterType.Bool);
        var sm = ac.layers[0].stateMachine;
        // locomotion: thresholds are each clip's real speed (m/s), so the feet don't slide
        var loco = ac.CreateBlendTreeInController("Locomotion", out var tree, 0);
        tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
        tree.AddChild(Clip("Idle"), 0f); tree.AddChild(Clip("Walk"), 1.4f); tree.AddChild(Clip("Jog"), 3.2f); tree.AddChild(Clip("Sprint"), 6.5f);
        var drive = sm.AddState("Drive"); drive.motion = Clip("Drive");
        var t1 = sm.AddAnyStateTransition(drive); t1.AddCondition(AnimatorConditionMode.If, 0, "Seated"); t1.duration = 0.15f; t1.canTransitionToSelf = false;
        var t2 = drive.AddTransition(loco); t2.AddCondition(AnimatorConditionMode.IfNot, 0, "Seated"); t2.duration = 0.2f;
        // upper body aiming layer
        var mask = new AvatarMask();
        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
        foreach (var b in new[] { AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers })
            mask.SetHumanoidBodyPartActive(b, true);
        AssetDatabase.CreateAsset(mask, "Assets/Resources/People/UpperBody.mask");
        ac.AddLayer(new AnimatorControllerLayer { name = "Aim", defaultWeight = 1f, avatarMask = mask, stateMachine = new AnimatorStateMachine { name = "Aim" }, iKPass = true });
        var layers = ac.layers; var asm = layers[1].stateMachine;
        AssetDatabase.AddObjectToAsset(asm, ac);
        var none = asm.AddState("None");
        var rifle = asm.AddState("Rifle"); rifle.motion = Clip("RifleAim");
        var pistol = asm.AddState("Pistol"); pistol.motion = Clip("PistolAim");
        asm.defaultState = none;
        foreach (var (st, v) in new[] { (none, 0), (rifle, 1), (pistol, 2) })
        {
            var tr = asm.AddAnyStateTransition(st); tr.AddCondition(AnimatorConditionMode.Equals, v, "Aim"); tr.duration = 0.15f; tr.canTransitionToSelf = false;
        }
        layers[0].iKPass = true;
        ac.layers = layers;
        EditorUtility.SetDirty(ac);
        AssetDatabase.SaveAssets();
        var rows = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/People" }).Select(g => { var p = AssetDatabase.GUIDToAssetPath(g); var av = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Avatar>().FirstOrDefault(); return p + " human=" + (av != null && av.isHuman); });
        var mats = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/People" }).Select(g => { var p = AssetDatabase.GUIDToAssetPath(g); var go = AssetDatabase.LoadAssetAtPath<GameObject>(p); var r = go.GetComponentInChildren<Renderer>(); var m = r ? r.sharedMaterial : null; return System.IO.Path.GetFileName(p) + ":" + (m ? m.shader.name + "/" + (m.mainTexture ? m.mainTexture.name : "notex") : "nomat"); });
        return string.Join("; ", rows) + " | " + string.Join("; ", mats);
    }
}
