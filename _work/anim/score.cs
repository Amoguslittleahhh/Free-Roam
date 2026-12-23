UnityEditor.AssetDatabase.Refresh();
var go = UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/People/Lewis.fbx"));
var an = go.GetComponent<Animator>(); an.enabled = false;
float modelH = go.transform.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Head).position).y / 0.87f;
float k = 1.75f / modelH;
var feet = new[] { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.RightFoot) };
var headB = an.GetBoneTransform(HumanBodyBones.Head); var hipB = an.GetBoneTransform(HumanBodyBones.Hips);
var sb = new System.Text.StringBuilder("name len speed slip% lat% spm step/H headBob headSway loopErr lean\n");
foreach (var path in System.IO.Directory.GetFiles("Assets/Resources/Anims/Cand", "*.fbx"))
{
    var clip = System.Linq.Enumerable.FirstOrDefault(System.Linq.Enumerable.OfType<AnimationClip>(UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path.Replace('\\', '/'))), c => !c.name.StartsWith("__preview"));
    if (clip == null) { sb.AppendLine(path + " noclip"); continue; }
    int N = Mathf.Max(90, Mathf.RoundToInt(clip.length * 120f)); float dt = clip.length / N;
    var P = new Vector3[2, N + 1]; var Hd = new Vector3[N + 1]; float leanSum = 0;
    var bonesA = new Vector3[20]; var bonesB = new Vector3[20];
    for (int i = 0; i <= N; i++)
    {
        clip.SampleAnimation(go, i * dt);
        for (int f = 0; f < 2; f++) P[f, i] = go.transform.InverseTransformPoint(feet[f].position) * k;
        Hd[i] = go.transform.InverseTransformPoint(headB.position) * k;
        Vector3 hh = go.transform.InverseTransformPoint(headB.position) - go.transform.InverseTransformPoint(hipB.position); leanSum += Mathf.Atan2(hh.z, hh.y) * Mathf.Rad2Deg;
        if (i == 0 || i == N) { int b = 0; foreach (HumanBodyBones hb in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.Head, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm }) { var t = an.GetBoneTransform(hb); var p = go.transform.InverseTransformPoint(t.position) * k; if (i == 0) bonesA[b] = p; else bonesB[b] = p; b++; } }
    }
    var vz = new System.Collections.Generic.List<float>(); var vx = new System.Collections.Generic.List<float>(); int stances = 0;
    for (int f = 0; f < 2; f++)
    {
        float ymin = float.MaxValue; for (int i = 0; i <= N; i++) ymin = Mathf.Min(ymin, P[f, i].y);
        bool inS = false;
        for (int i = 0; i < N; i++)
        {
            bool s = P[f, i].y < ymin + 0.05f && P[f, i + 1].y < ymin + 0.05f && P[f, i + 1].z < P[f, i].z;
            if (s) { vz.Add(-(P[f, i + 1].z - P[f, i].z) / dt); vx.Add(-(P[f, i + 1].x - P[f, i].x) / dt); }
            if (s && !inS) { int L = 0; while (i + L < N && P[f, i + L].y < ymin + 0.05f && P[f, i + L + 1].z < P[f, i + L].z) L++; if (L * dt > 0.08f) stances++; } inS = s;
        }
    }
    if (vz.Count < 4) { sb.AppendLine(System.IO.Path.GetFileNameWithoutExtension(path) + " len=" + clip.length.ToString("F2") + " (no stance)"); continue; }
    var sz = new System.Collections.Generic.List<float>(vz); sz.Sort(); float spd = sz[sz.Count / 2];
    var sx = new System.Collections.Generic.List<float>(vx); sx.Sort(); float lat = sx[sx.Count / 2];
    // slip: how far the planted foot's speed strays from the body speed (a perfectly planted foot moves exactly at body speed)
    float dev = 0; for (int i = 0; i < vz.Count; i++) dev += Mathf.Abs(vz[i] - spd) + Mathf.Abs(vx[i] - lat); dev /= vz.Count;
    float spm = stances / clip.length * 60f;
    float stepLen = spm > 1 ? spd / (spm / 60f) : 0;
    float hy0 = 9, hy1 = -9, hx0 = 9, hx1 = -9; for (int i = 0; i <= N; i++) { hy0 = Mathf.Min(hy0, Hd[i].y); hy1 = Mathf.Max(hy1, Hd[i].y); hx0 = Mathf.Min(hx0, Hd[i].x); hx1 = Mathf.Max(hx1, Hd[i].x); }
    float loop = 0; for (int b = 0; b < 9; b++) loop = Mathf.Max(loop, (bonesA[b] - bonesB[b]).magnitude);
    sb.AppendLine(string.Format("{0} {1:F2} {2:F2} {3:F0} {4:F0} {5:F0} {6:F2} {7:F3} {8:F3} {9:F3} {10:F0}", System.IO.Path.GetFileNameWithoutExtension(path), clip.length, spd, 100 * dev / Mathf.Max(spd, 0.1f), 100 * Mathf.Abs(lat), spm, stepLen / 1.75f, hy1 - hy0, hx1 - hx0, loop, leanSum / (N + 1)));
}
UnityEngine.Object.DestroyImmediate(go);
System.IO.File.WriteAllText("_work/anim/score.txt", sb.ToString());
return sb.ToString();
