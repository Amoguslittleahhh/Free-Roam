UnityEditor.AssetDatabase.Refresh();
var go = UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/People/Lewis.fbx"));
var an = go.GetComponent<Animator>(); an.enabled = false;
float k = 1.75f / (go.transform.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Head).position).y / 0.87f);
var pts = new[] { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.RightFoot), an.GetBoneTransform(HumanBodyBones.LeftToes), an.GetBoneTransform(HumanBodyBones.RightToes) };
var headB = an.GetBoneTransform(HumanBodyBones.Head);
var sb = new System.Text.StringBuilder("name len vx vz speed slip% headBob headSway\n");
foreach (var path in System.IO.Directory.GetFiles("Assets/Resources/Anims/Cand", "*.fbx"))
{
    var clip = System.Linq.Enumerable.FirstOrDefault(System.Linq.Enumerable.OfType<AnimationClip>(UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path.Replace('\\', '/'))), c => !c.name.StartsWith("__preview"));
    int N = Mathf.Max(90, Mathf.RoundToInt(clip.length * 150f)); float dt = clip.length / N;
    var P = new Vector3[4, N + 1]; var Hd = new Vector3[N + 1];
    for (int i = 0; i <= N; i++) { clip.SampleAnimation(go, i * dt); for (int f = 0; f < 4; f++) P[f, i] = go.transform.InverseTransformPoint(pts[f].position) * k; Hd[i] = go.transform.InverseTransformPoint(headB.position) * k; }
    // the contact point each frame: the lowest of the two heels and two toes
    var vs = new System.Collections.Generic.List<Vector2>();
    float gmin = float.MaxValue; for (int i = 0; i <= N; i++) for (int f = 0; f < 4; f++) gmin = Mathf.Min(gmin, P[f, i].y);
    for (int i = 0; i < N; i++)
    {
        int lo = 0; for (int f = 1; f < 4; f++) if (P[f, i].y < P[lo, i].y) lo = f;
        if (P[lo, i].y > gmin + 0.04f) continue;   // airborne (running flight phase)
        vs.Add(-new Vector2(P[lo, i + 1].x - P[lo, i].x, P[lo, i + 1].z - P[lo, i].z) / dt);
    }
    var xs = new System.Collections.Generic.List<float>(); var zs = new System.Collections.Generic.List<float>();
    foreach (var v in vs) { xs.Add(v.x); zs.Add(v.y); }
    xs.Sort(); zs.Sort(); var med = new Vector2(xs[xs.Count / 2], zs[zs.Count / 2]);
    var dev = new System.Collections.Generic.List<float>(); foreach (var v in vs) dev.Add((v - med).magnitude); dev.Sort();
    float hy0 = 9, hy1 = -9, hx0 = 9, hx1 = -9; for (int i = 0; i <= N; i++) { hy0 = Mathf.Min(hy0, Hd[i].y); hy1 = Mathf.Max(hy1, Hd[i].y); hx0 = Mathf.Min(hx0, Hd[i].x); hx1 = Mathf.Max(hx1, Hd[i].x); }
    sb.AppendLine(string.Format("{0} {1:F2} {2:F2} {3:F2} {4:F2} {5:F0} {6:F3} {7:F3}", System.IO.Path.GetFileNameWithoutExtension(path), clip.length, med.x, med.y, med.magnitude, 100f * dev[dev.Count / 2] / Mathf.Max(med.magnitude, 0.1f), hy1 - hy0, hx1 - hx0));
}
UnityEngine.Object.DestroyImmediate(go);
return sb.ToString();
