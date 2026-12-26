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
            if (assetPath.Contains("/Anims/Rifle/") || assetPath.Contains("/Anims/Pistol/") || file == "JumpRun")
            {   // the gun packs travel over the ground: their travel is taken out as root motion (the game moves the body itself)
                bool loop = System.Text.RegularExpressions.Regex.IsMatch(file, "^(Idle|IdleAim|CrouchIdle|CrouchAim|JumpLoop|(Walk|Run|Sprint|Crouch|Strafe)([FBLRA]|FL|FR|BL|BR))$"), turn = file.StartsWith("Turn");
                c.loopTime = loop; c.loopPose = loop; c.lockRootRotation = !turn; c.keepOriginalOrientation = true; c.lockRootHeightY = !file.StartsWith("Jump"); c.keepOriginalPositionY = true; c.lockRootPositionXZ = false; c.keepOriginalPositionXZ = true;
                continue;
            }
            if (file == "Sprint") c.lastFrame = (c.firstFrame + c.lastFrame) * 0.5f;   // the clip holds two cycles, all others one: blended together the legs were scrambled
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

    // How a body's feet stand in a clip. The clips were made on other skeletons: on this one a planted foot points up or down by as much as 40 degrees, some of them sideways or even backwards, the left and the
    // right differently, and sinks into the floor or hangs above it. Sampled the way the game plays them (with the animator's foot IK, which SampleAnimation leaves out). For each foot: how deep the sole sinks once it is
    // levelled (m at 1.75 m), and the turn (x y z w, in the foot's own frame) that sets it down flat with the toes pointing where a person's toes point. Last: how fast the planted feet really move back under this body.
    // "vel" is the clip's ground speed; zero for standing.
    static float[] Stance(AnimationClip clip, Vector2 vel, string body)
    {
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/People/" + body + ".fbx")); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); const int N = 120; var res = new float[11]; var speed = new System.Collections.Generic.List<float>(); var graph = UnityEngine.Playables.PlayableGraph.Create("stance");
        try
        {
            var an = go.GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; float k = 1.75f / (an.GetBoneTransform(HumanBodyBones.Head).position.y / 0.87f);
            graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual); var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip); play.SetApplyFootIK(true); var link = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "pose", an); UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(link, play); Vector3 want = new Vector3(vel.x, 0f, vel.y);
            for (int i = 0; i < 2; i++)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/People/" + body + ".fbx").transform;
                var ft = an.GetBoneTransform(i == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); var to = an.GetBoneTransform(i == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes); Transform F(string n) => pf.GetComponentsInChildren<Transform>(true).First(t => t.name == n); var rf = F(ft.name); var rt = F(to.name);
                Quaternion rest = Quaternion.Inverse(pf.rotation) * rf.rotation; Vector3 ra = pf.InverseTransformPoint(rf.position), rb = pf.InverseTransformPoint(rt.position), heel = new Vector3(0f, -ra.y, -0.045f / k), ball = new Vector3(rb.x - ra.x, -ra.y, rb.z - ra.z + 0.02f / k);
                var pos = new Vector3[N + 1]; var rot = new Quaternion[N + 1]; for (int n = 0; n <= N; n++) { UnityEngine.Playables.PlayableExtensions.SetTime(play, clip.length * n / N * 0.9999f); graph.Evaluate(0f); Quaternion inv = Quaternion.Inverse(go.transform.rotation); pos[n] = inv * (ft.position - go.transform.position); rot[n] = inv * ft.rotation * Quaternion.Inverse(rest); }
                float dt = clip.length / N; var hs = pos.Select(p => p.y).OrderBy(y => y).ToArray(); float lim = hs[N * 45 / 100]; var sum = Vector4.zero; int found = 0; Quaternion first = Quaternion.identity;
                for (int pass = 0; pass < 2 && found < 6; pass++) for (int n = 1; n < N; n++)
                {
                    Vector3 v = (pos[n + 1] - pos[n - 1]) / (2f * dt) * k; v.y = 0f; if (pass == 0 && want.magnitude > 0.1f && ((v + want).magnitude > want.magnitude * 0.45f || pos[n].y > lim)) continue; if (pass == 1 && pos[n].y > hs[N * 20 / 100]) continue;
                    if (vel.magnitude > 0.1f) speed.Add(-Vector3.Dot(v, want.normalized)); if (found++ == 0) first = rot[n]; float sg = Quaternion.Dot(first, rot[n]) < 0f ? -1f : 1f; sum += new Vector4(rot[n].x, rot[n].y, rot[n].z, rot[n].w) * sg;
                }
                sum.Normalize(); var set = new Quaternion(sum.x, sum.y, sum.z, sum.w); float outw = i == 0 ? -1f : 1f, turn; Vector3 toe = set * Vector3.forward; float yaw = Mathf.Atan2(toe.x, toe.z) * Mathf.Rad2Deg, way = Mathf.Atan2(vel.x, vel.y);
                if (vel.magnitude < 0.1f) turn = outw * Mathf.Clamp(yaw * outw, 4f, i == 0 ? 18f : 42f); else turn = outw * 3f + 16f * Mathf.Sin(2f * way) + 12f * Mathf.Sin(way);   // straight ahead the toes point ahead, on a diagonal they turn some of the way
                Quaternion fix = Quaternion.Inverse(set) * Quaternion.Euler(vel.magnitude > 5.2f ? 6f : 0f, turn, 0f);   // a sprinter stays on the ball of the foot
                var low = new System.Collections.Generic.List<float>(); for (int n = 0; n <= N; n++) { Quaternion q = rot[n] * fix; low.Add((pos[n].y + Mathf.Min((q * heel).y, (q * ball).y)) * k); } low.Sort();
                for (int e = 0; e < 4; e++) res[i * 5 + 1 + e] = fix[e];
                res[i * 5] = low[4];
            }
            speed.Sort(); res[10] = speed.Count > 0 ? speed[speed.Count / 2] : 0f; return res;
        }
        finally { graph.Destroy(); Object.DestroyImmediate(go); }
    }
    static string GaitLine(int set, string ring, AnimationClip c, Vector2 v, string body) => string.Join(" ", new[] { v.x, v.y, c.length }.Concat(Stance(c, v, body)).Select(x => x.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)).Prepend(ring).Prepend(set.ToString()));

    // One controller per body type (the female walk and run differ). Base layer: a 2D blend over the body-frame velocity (VelX, VelZ) whose
    // points are each clip's measured speed, so a body moving at a given velocity plays the clip whose feet move at that velocity;
    // Human also scales the playback rate to the exact speed. Falling, landing, getting up and cowering are states around it;
    // an upper-body layer aims guns and an action layer throws punches.
    // only the two animator controllers and their measured speeds
    public static string Controllers() { var r = BuildCtrl(Ctrl, "WalkM", "RunM", "Remy", "Lewis", "Swat") + BuildCtrl(CtrlF, "WalkF", "RunF", "Jody", "Swat"); AssetDatabase.SaveAssets(); return r; }
    static string BuildCtrl(string path, string walk, string run, params string[] bodies)
    {
        AssetDatabase.DeleteAsset(path);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        foreach (var p in new[] { "VelX", "VelZ" }) ac.AddParameter(p, AnimatorControllerParameterType.Float);
        ac.AddParameter("Aim", AnimatorControllerParameterType.Int);     // 0 none, 1 rifle, 2 pistol
        ac.AddParameter("Set", AnimatorControllerParameterType.Int);     // which clips the legs use: 0 empty hands, 1 long gun, 2 raised pistol
        foreach (var p in new[] { "Seated", "Falling", "Cower" }) ac.AddParameter(p, AnimatorControllerParameterType.Bool);
        foreach (var p in new[] { "Land", "Punch", "Jump", "TurnL", "TurnR" }) ac.AddParameter(p, AnimatorControllerParameterType.Trigger);
        var sm = ac.layers[0].stateMachine; var gait = bodies.Select(_ => new System.Text.StringBuilder()).ToArray(); void Note(int set, string ring, AnimationClip c, Vector2 v) { for (int i = 0; i < bodies.Length; i++) gait[i].AppendLine(GaitLine(set, ring, c, v, bodies[i])); }
        var stands = new System.Collections.Generic.List<AnimatorState>();   // standing is a state of its own: Human.Gear goes from one to the other, and between the three ways of carrying, at the right step
        AnimatorState Loco(string name, int set, string idle, params (string ring, string clip)[] clips)
        {
            var st = ac.CreateBlendTreeInController(name, out var tree, 0); st.iKOnFeet = true; var ic = Clip(idle);
            var still = sm.AddState(set == 0 ? "Stand" : set == 1 ? "StandRifle" : "StandPistol"); still.motion = ic; still.iKOnFeet = true; stands.Add(still); Note(set, "idle", ic, Vector2.zero);
            tree.blendType = BlendTreeType.FreeformDirectional2D; tree.blendParameter = "VelX"; tree.blendParameterY = "VelZ"; tree.AddChild(ic, Vector2.zero);
            foreach (var (ring, cn) in clips)
            {
                var c = Clip(cn); var v = Measure(c); var root = new Vector2(c.averageSpeed.x, c.averageSpeed.z) * 1.06f;   // a sprinter's feet hardly rest: there the clip's own travel is the better measure
                if (root.magnitude > 0.3f && (v - root).magnitude > 0.12f * root.magnitude) v = root;
                tree.AddChild(c, v); Note(set, ring, c, v);
            }
            // a blend plays all its clips in step: nine seconds of standing about in it would slow the legs to a crawl, so there it takes as long as a stride
            var ch = tree.children; ch[0].timeScale = ic.length / Clip(clips[0].clip).length; tree.children = ch;
            return st;
        }
        (string, string)[] Ring(string ring, string clip) => new[] { "F", "B", "L", "R", "FL", "FR", "BL", "BR" }.Select(d => (ring, "Rifle/" + clip + d)).ToArray();
        var loco = Loco("Locomotion", 0, "Idle", ("walk", walk), ("walk", "WalkBack"), ("walk", "StrafeWalkL"), ("walk", "StrafeWalkR"), ("run", run), ("run", "RunBack"), ("run", "StrafeRunL"), ("run", "StrafeRunR"), ("mid", "FastRun"), ("top", "Sprint"), ("top", "RunBack"), ("top", "StrafeRunL"), ("top", "StrafeRunR"));
        var rifleL = Loco("LocoRifle", 1, "Rifle/Idle", Ring("walk", "Walk").Concat(Ring("run", "Run")).Concat(Ring("top", "Sprint")).ToArray());
        var pistolL = Loco("LocoPistol", 2, "Pistol/Idle", ("walk", "Pistol/WalkF"), ("walk", "Pistol/WalkB"), ("walk", "Pistol/StrafeA"), ("walk", "Pistol/StrafeB"), ("run", "Pistol/RunF"), ("run", "Pistol/RunB"), ("run", "Rifle/RunL"), ("run", "Rifle/RunR"), ("top", "Pistol/RunF"), ("top", "Pistol/RunB"), ("top", "Rifle/RunL"), ("top", "Rifle/RunR"));
        sm.defaultState = stands[0]; var locos = new[] { loco, rifleL, pistolL };
        AnimatorState S(string name, string clip, bool ik = true) { var st = sm.AddState(name); st.motion = Clip(clip); st.iKOnFeet = ik; return st; }
        AnimatorStateTransition T(AnimatorState from, AnimatorState to, float secs, string cond = null, AnimatorConditionMode mode = AnimatorConditionMode.If, float v = 0f) { var x = from.AddTransition(to); x.hasFixedDuration = true; x.duration = secs; x.hasExitTime = false; if (cond != null) x.AddCondition(mode, v, cond); return x; }
        var drive = S("Drive", "Drive", false);
        var fall = S("Fall", "FallIdle", false); var land = S("Land", "Land");
        var upB = S("GetUpBack", "GetUpBack"); var upF = S("GetUpFront", "GetUpFront");
        var cower = S("Cower", "Terrified");
        var t = sm.AddAnyStateTransition(drive); t.AddCondition(AnimatorConditionMode.If, 0, "Seated"); t.duration = 0.15f; t.canTransitionToSelf = false;
        T(drive, loco, 0.2f, "Seated", AnimatorConditionMode.IfNot);
        // jumping: with a long gun up, hang and down are three clips; with free hands one running leap
        var jumpU = S("Leap", "JumpRun", false); var jUp = S("JumpUp", "Rifle/JumpUp", false); var jLoop = S("JumpLoop", "Rifle/JumpLoop", false); var jDown = S("JumpDown", "Rifle/JumpDown");
        for (int i = 0; i < 3; i++) { var to = i == 1 ? jUp : jumpU; t = T(locos[i], to, 0.08f, "Jump"); t.offset = i == 1 ? 0.45f : 0.22f; t = T(locos[i], fall, 0.25f, "Falling"); t = T(stands[i], to, 0.08f, "Jump"); t.offset = i == 1 ? 0.45f : 0.22f; T(stands[i], fall, 0.25f, "Falling"); }
        t = T(jUp, jLoop, 0.12f); t.hasExitTime = true; t.exitTime = 0.9f;
        foreach (var st in new[] { jUp, jLoop }) { t = T(st, jDown, 0.07f, "Land"); t.offset = 0.30f; T(st, fall, 0.25f, "Falling"); }
        t = T(jDown, rifleL, 0.18f); t.hasExitTime = true; t.exitTime = 0.62f; T(jDown, rifleL, 0.20f, "VelZ", AnimatorConditionMode.Greater, 1.2f); T(jumpU, loco, 0.16f, "Land"); T(jumpU, fall, 0.25f, "Falling");
        T(fall, land, 0.08f, "Land"); T(fall, loco, 0.15f, "Falling", AnimatorConditionMode.IfNot);
        t = T(land, loco, 0.25f); t.hasExitTime = true; t.exitTime = 0.55f;
        // turning on the spot with the gun up: the feet step round
        foreach (var n in new[] { "TurnL", "TurnR" }) { var st = S(n, "Rifle/" + n); foreach (var from in new[] { stands[1], stands[2] }) T(from, st, 0.10f, n); t = T(st, rifleL, 0.15f, "Set", AnimatorConditionMode.Equals, 1); t.hasExitTime = true; t.exitTime = 0.72f; t = T(st, pistolL, 0.15f, "Set", AnimatorConditionMode.Equals, 2); t.hasExitTime = true; t.exitTime = 0.72f; t = T(st, loco, 0.15f, "Set", AnimatorConditionMode.Equals, 0); }
        T(loco, cower, 0.3f, "Cower"); T(stands[0], cower, 0.3f, "Cower"); T(cower, loco, 0.3f, "Cower", AnimatorConditionMode.IfNot);
        foreach (var up in new[] { upB, upF }) { up.speed = 1.4f; t = T(up, loco, 0.3f); t.hasExitTime = true; t.exitTime = 0.78f; }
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
        var rifle = asm.AddState("Rifle"); rifle.motion = Clip("Rifle/IdleAim");
        var pistol = asm.AddState("Pistol"); pistol.motion = Clip("Pistol/Idle");
        foreach (var (st, v) in new[] { (none, 0), (rifle, 1), (pistol, 2) })
        { var tr = asm.AddAnyStateTransition(st); tr.AddCondition(AnimatorConditionMode.Equals, v, "Aim"); tr.duration = 0.15f; tr.canTransitionToSelf = false; }
        var psm = Layer("Action");
        var idle = psm.AddState("None"); psm.defaultState = idle;
        var punch = psm.AddState("Punch"); punch.motion = Clip("Punch"); punch.speed = 1.3f;
        t = idle.AddTransition(punch); t.AddCondition(AnimatorConditionMode.If, 0, "Punch"); t.duration = 0.05f;
        t = punch.AddTransition(idle); t.hasExitTime = true; t.exitTime = 0.8f; t.duration = 0.2f;
        var layers = ac.layers; layers[0].iKPass = true; ac.layers = layers;
        EditorUtility.SetDirty(ac);
        for (int i = 0; i < bodies.Length; i++) { string gp = System.IO.Path.ChangeExtension(path, null) + "_gait" + (i == 0 ? "" : "_" + bodies[i]) + ".txt"; System.IO.File.WriteAllText(gp, gait[i].ToString()); AssetDatabase.ImportAsset(gp); }   // the first body has the plain name
        return gait[0].ToString().Replace(System.Environment.NewLine, "; ");
    }

    public static string MeasureAll(string dir)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var f in System.IO.Directory.GetFiles("Assets/Resources/Anims/" + dir, "*.fbx")) { var c = Clip(dir + "/" + System.IO.Path.GetFileNameWithoutExtension(f)); var v = Measure(c); sb.AppendLine(System.IO.Path.GetFileNameWithoutExtension(f) + " len " + c.length.ToString("F2") + " feet " + v.ToString("F2") + " avg " + c.averageSpeed.ToString("F2") + " turn " + (c.averageAngularSpeed * Mathf.Rad2Deg * c.length).ToString("F0") + " loop " + c.isLooping); }
        return sb.ToString();
    }

    // pictures of clips on the player's body: one row per clip, n moments along it -> _work/film/<file>.jpg
    public static string Sheet(string file, int n, float yaw, params string[] names)
    {
        const int S = 230; var at = new Vector3(0f, 900f, 0f); var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/People/Remy.fbx")); var an = go.GetComponent<Animator>(); an.enabled = false;
        var cam = new GameObject("sheet cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.62f); cam.fieldOfView = 26f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 20f; cam.enabled = false; var rt = new RenderTexture(S, S, 24); cam.targetTexture = rt;
        var key = new GameObject("sheet key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.6f; key.transform.rotation = Quaternion.Euler(45f, 30f + yaw, 0f);
        var all = new Texture2D(S * n, S * names.Length, TextureFormat.RGB24, false);
        // skinned meshes only follow their bones once per frame: bake each pose into plain meshes instead
        var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>(); var baked = new Mesh[smr.Length]; var hold = new GameObject("baked"); var parts = new Transform[smr.Length];
        for (int i = 0; i < smr.Length; i++) { baked[i] = new Mesh(); parts[i] = new GameObject("p").transform; parts[i].SetParent(hold.transform); parts[i].gameObject.AddComponent<MeshFilter>().sharedMesh = baked[i]; parts[i].gameObject.AddComponent<MeshRenderer>().sharedMaterials = smr[i].sharedMaterials; smr[i].enabled = false; }
        var hip = an.GetBoneTransform(HumanBodyBones.Hips); float mh = an.GetBoneTransform(HumanBodyBones.Head).position.y - go.transform.position.y;
        for (int r = 0; r < names.Length; r++)
        {
            var c = Clip(names[r]);
            for (int i = 0; i < n; i++)
            {
                c.SampleAnimation(go, c.length * i / (n - (c.isLooping ? 0 : 1))); go.transform.SetPositionAndRotation(at, Quaternion.identity); var o2 = hip.position - at; go.transform.position = at - new Vector3(o2.x, 0f, o2.z);
                for (int k = 0; k < smr.Length; k++) { smr[k].BakeMesh(baked[k], true); parts[k].SetPositionAndRotation(smr[k].transform.position, smr[k].transform.rotation); parts[k].localScale = smr[k].transform.lossyScale; }
                var look = at + Vector3.up * mh * 0.62f; cam.transform.position = look + Quaternion.Euler(5f, yaw, 0f) * Vector3.back * mh * 3.1f; cam.transform.LookAt(look);
                cam.Render(); RenderTexture.active = rt; all.ReadPixels(new Rect(0, 0, S, S), i * S, (names.Length - 1 - r) * S); RenderTexture.active = null;
            }
        }
        System.IO.File.WriteAllBytes("_work/film/" + file + ".jpg", all.EncodeToJPG(85)); cam.targetTexture = null; foreach (var m in baked) Object.DestroyImmediate(m); foreach (var o in new Object[] { go, hold, cam.gameObject, key.gameObject, rt, all }) Object.DestroyImmediate(o); return file;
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
        string gm = Controllers(), gf = "";
        AssetDatabase.SaveAssets();
        var rows = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/People" }).Select(g => { var p = AssetDatabase.GUIDToAssetPath(g); var av = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Avatar>().FirstOrDefault(); return p + " human=" + (av != null && av.isHuman); });
        var mats = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/People" }).Select(g => { var p = AssetDatabase.GUIDToAssetPath(g); var go = AssetDatabase.LoadAssetAtPath<GameObject>(p); var r = go.GetComponentInChildren<Renderer>(); var m = r ? r.sharedMaterial : null; return System.IO.Path.GetFileName(p) + ":" + (m ? m.shader.name + "/" + (m.mainTexture ? m.mainTexture.name : "notex") : "nomat"); });
        return "male gait " + gm + " | female gait " + gf + " | " + string.Join("; ", rows) + " | " + string.Join("; ", mats);
    }
}
