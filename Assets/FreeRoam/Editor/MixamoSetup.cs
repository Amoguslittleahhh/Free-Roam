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
        string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool once = System.Array.IndexOf(MixamoSetup.OneShot, file) >= 0;
        foreach (var c in clips)
        {
            c.loopTime = !once; c.loopPose = !once;
            c.lockRootRotation = true; c.keepOriginalOrientation = true;
            c.lockRootHeightY = true; c.keepOriginalPositionY = true;
            c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true;
        }
        mi.clipAnimations = clips;
    }
}

public static class MixamoSetup
{
    const string Ctrl = "Assets/Resources/People/People.controller", CtrlF = "Assets/Resources/People/PeopleF.controller";
    // clips that play once (everything else loops)
    public static readonly string[] OneShot = { "Land", "Punch", "GetUpBack", "GetUpFront" };

    // A clip's real ground speed: in an in-place clip the body stays put and the planted foot slides backwards under it at the walking speed.
    // Sampled on the reference body and scaled to a 1.75 m person, as a velocity in the body's frame (x right, y forward), m/s.
    public static Vector2 Measure(AnimationClip clip)
    {
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/People/Lewis.fbx"));
        try
        {
            var an = go.GetComponent<Animator>(); an.enabled = false;
            float modelH = go.transform.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Head).position).y / 0.87f;
            var feet = new[] { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.RightFoot) };
            int N = Mathf.Max(60, Mathf.RoundToInt(clip.length * 120f)); float dt = clip.length / N;
            var P = new Vector3[2, N + 1];
            for (int i = 0; i <= N; i++) { clip.SampleAnimation(go, i * dt); for (int f = 0; f < 2; f++) P[f, i] = go.transform.InverseTransformPoint(feet[f].position); }
            var vx = new System.Collections.Generic.List<float>(); var vz = new System.Collections.Generic.List<float>();
            for (int f = 0; f < 2; f++)
            {
                float ymin = float.MaxValue; for (int i = 0; i <= N; i++) ymin = Mathf.Min(ymin, P[f, i].y);
                for (int i = 0; i < N; i++) if (P[f, i].y < ymin + 0.03f && P[f, i + 1].y < ymin + 0.03f) { vx.Add(-(P[f, i + 1].x - P[f, i].x) / dt); vz.Add(-(P[f, i + 1].z - P[f, i].z) / dt); }
            }
            if (vx.Count == 0) return Vector2.zero;
            vx.Sort(); vz.Sort();
            return new Vector2(vx[vx.Count / 2], vz[vz.Count / 2]) * (1.75f / modelH);
        }
        finally { Object.DestroyImmediate(go); }
    }

    // One controller per body type (the female walk and run differ). Base layer: a 2D blend over the body-frame velocity (VelX, VelZ) whose
    // points are each clip's measured speed, so a body moving at a given velocity plays the clip whose feet move at that velocity;
    // Human also scales the playback rate to the exact speed. Falling, landing, getting up and cowering are states around it;
    // an upper-body layer aims guns and an action layer throws punches.
    static string BuildCtrl(string path, string walk, string run)
    {
        AssetDatabase.DeleteAsset(path);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        foreach (var p in new[] { "VelX", "VelZ" }) ac.AddParameter(p, AnimatorControllerParameterType.Float);
        ac.AddParameter("Aim", AnimatorControllerParameterType.Int);     // 0 none, 1 rifle, 2 pistol
        foreach (var p in new[] { "Seated", "Falling", "Cower" }) ac.AddParameter(p, AnimatorControllerParameterType.Bool);
        foreach (var p in new[] { "Land", "Punch" }) ac.AddParameter(p, AnimatorControllerParameterType.Trigger);
        var sm = ac.layers[0].stateMachine;
        var loco = ac.CreateBlendTreeInController("Locomotion", out var tree, 0);
        tree.blendType = BlendTreeType.FreeformDirectional2D; tree.blendParameter = "VelX"; tree.blendParameterY = "VelZ";
        var gait = new System.Text.StringBuilder();
        tree.AddChild(Clip("Idle"), Vector2.zero);
        foreach (var (key, cn) in new[] { ("walk", walk), ("walkback", "WalkBack"), ("walkL", "StrafeWalkL"), ("walkR", "StrafeWalkR"), ("run", run), ("runback", "RunBack"), ("runL", "StrafeRunL"), ("runR", "StrafeRunR"), ("fastrun", "FastRun"), ("sprint", "Sprint") })
        {
            var c = Clip(cn); var v = Measure(c);
            tree.AddChild(c, v);
            gait.AppendLine(key + " " + v.x.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + " " + v.y.ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
        }
        loco.iKOnFeet = true;
        sm.defaultState = loco;
        AnimatorState S(string name, string clip, bool ik = true) { var st = sm.AddState(name); st.motion = Clip(clip); st.iKOnFeet = ik; return st; }
        var drive = S("Drive", "Drive", false);
        var fall = S("Fall", "FallIdle", false); var land = S("Land", "Land");
        var upB = S("GetUpBack", "GetUpBack"); var upF = S("GetUpFront", "GetUpFront");
        var cower = S("Cower", "Terrified");
        var t = sm.AddAnyStateTransition(drive); t.AddCondition(AnimatorConditionMode.If, 0, "Seated"); t.duration = 0.15f; t.canTransitionToSelf = false;
        t = drive.AddTransition(loco); t.AddCondition(AnimatorConditionMode.IfNot, 0, "Seated"); t.duration = 0.2f;
        t = loco.AddTransition(fall); t.AddCondition(AnimatorConditionMode.If, 0, "Falling"); t.duration = 0.25f;
        t = fall.AddTransition(land); t.AddCondition(AnimatorConditionMode.If, 0, "Land"); t.duration = 0.08f;
        t = fall.AddTransition(loco); t.AddCondition(AnimatorConditionMode.IfNot, 0, "Falling"); t.duration = 0.15f;
        t = land.AddTransition(loco); t.hasExitTime = true; t.exitTime = 0.55f; t.duration = 0.25f;
        t = loco.AddTransition(cower); t.AddCondition(AnimatorConditionMode.If, 0, "Cower"); t.duration = 0.3f;
        t = cower.AddTransition(loco); t.AddCondition(AnimatorConditionMode.IfNot, 0, "Cower"); t.duration = 0.3f;
        // the clips stand fully upright by ~75 % (the rest is settling); a person who has just been knocked down gets up a bit quicker than the actor
        foreach (var up in new[] { upB, upF }) { up.speed = 1.4f; t = up.AddTransition(loco); t.hasExitTime = true; t.exitTime = 0.78f; t.duration = 0.3f; }
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>("Assets/Resources/People/UpperBody.mask");
        if (mask == null)
        {
            mask = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            foreach (var b in new[] { AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers })
                mask.SetHumanoidBodyPartActive(b, true);
            AssetDatabase.CreateAsset(mask, "Assets/Resources/People/UpperBody.mask");
        }
        AnimatorStateMachine Layer(string name)
        {
            var m = new AnimatorStateMachine { name = name, hideFlags = HideFlags.HideInHierarchy }; AssetDatabase.AddObjectToAsset(m, ac);
            var ls = ac.layers; System.Array.Resize(ref ls, ls.Length + 1); ls[ls.Length - 1] = new AnimatorControllerLayer { name = name, defaultWeight = 1f, avatarMask = mask, stateMachine = m, iKPass = true }; ac.layers = ls; return m;
        }
        var asm = Layer("Aim");
        var none = asm.AddState("None"); asm.defaultState = none;
        var rifle = asm.AddState("Rifle"); rifle.motion = Clip("RifleAim");
        var pistol = asm.AddState("Pistol"); pistol.motion = Clip("PistolAim");
        foreach (var (st, v) in new[] { (none, 0), (rifle, 1), (pistol, 2) })
        { var tr = asm.AddAnyStateTransition(st); tr.AddCondition(AnimatorConditionMode.Equals, v, "Aim"); tr.duration = 0.15f; tr.canTransitionToSelf = false; }
        var psm = Layer("Action");
        var idle = psm.AddState("None"); psm.defaultState = idle;
        var punch = psm.AddState("Punch"); punch.motion = Clip("Punch"); punch.speed = 1.3f;
        t = idle.AddTransition(punch); t.AddCondition(AnimatorConditionMode.If, 0, "Punch"); t.duration = 0.05f;
        t = punch.AddTransition(idle); t.hasExitTime = true; t.exitTime = 0.8f; t.duration = 0.2f;
        var layers = ac.layers; layers[0].iKPass = true; ac.layers = layers;
        EditorUtility.SetDirty(ac);
        string gp = System.IO.Path.ChangeExtension(path, null) + "_gait.txt";
        System.IO.File.WriteAllText(gp, gait.ToString()); AssetDatabase.ImportAsset(gp);
        return gait.ToString().Replace(System.Environment.NewLine, "; ");
    }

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
        var gm = BuildCtrl(Ctrl, "WalkM", "RunM"); var gf = BuildCtrl(CtrlF, "WalkF", "RunF");
        AssetDatabase.SaveAssets();
        var rows = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/People" }).Select(g => { var p = AssetDatabase.GUIDToAssetPath(g); var av = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Avatar>().FirstOrDefault(); return p + " human=" + (av != null && av.isHuman); });
        var mats = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/People" }).Select(g => { var p = AssetDatabase.GUIDToAssetPath(g); var go = AssetDatabase.LoadAssetAtPath<GameObject>(p); var r = go.GetComponentInChildren<Renderer>(); var m = r ? r.sharedMaterial : null; return System.IO.Path.GetFileName(p) + ":" + (m ? m.shader.name + "/" + (m.mainTexture ? m.mainTexture.name : "notex") : "nomat"); });
        return "male gait " + gm + " | female gait " + gf + " | " + string.Join("; ", rows) + " | " + string.Join("; ", mats);
    }
}
