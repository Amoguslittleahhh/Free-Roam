p='Assets/FreeRoam/Editor/MixamoSetup.cs'
s=open(p,encoding='utf-8').read()
a=s.index('        AssetDatabase.DeleteAsset(Ctrl);'); b=s.index('        var rows = AssetDatabase.FindAssets')
s=s[:a]+'''        var gm = BuildCtrl(Ctrl, "WalkM", "RunM"); var gf = BuildCtrl(CtrlF, "WalkF", "RunF");
        AssetDatabase.SaveAssets();
'''+s[b:]
s=s.replace('return string.Join("; ", rows) + " | " + string.Join("; ", mats);','return "male gait " + gm + " | female gait " + gf + " | " + string.Join("; ", rows) + " | " + string.Join("; ", mats);')
s=s.replace('''    const string Ctrl = "Assets/Resources/People/People.controller";''','''    const string Ctrl = "Assets/Resources/People/People.controller", CtrlF = "Assets/Resources/People/PeopleF.controller";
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
        foreach (var (key, cn) in new[] { ("walk", walk), ("walkback", "WalkBack"), ("walkL", "StrafeWalkL"), ("walkR", "StrafeWalkR"), ("run", run), ("runback", "RunBack"), ("runL", "StrafeRunL"), ("runR", "StrafeRunR"), ("sprint", "Sprint") })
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
        foreach (var up in new[] { upB, upF }) { t = up.AddTransition(loco); t.hasExitTime = true; t.exitTime = 0.92f; t.duration = 0.2f; }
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
        return gait.ToString().Replace("\n", "; ").Replace("\r", "");
    }''')
s=s.replace('''        foreach (var c in clips)
        {
            c.loopTime = true; c.loopPose = true;''','''        string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool once = System.Array.IndexOf(MixamoSetup.OneShot, file) >= 0;
        foreach (var c in clips)
        {
            c.loopTime = !once; c.loopPose = !once;''')
open(p,'w',encoding='utf-8',newline='').write(s)
print('ok')
