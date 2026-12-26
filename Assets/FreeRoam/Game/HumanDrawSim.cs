#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

// Debug: plays the draw of a long gun (or putting it away) inside one call, without waiting for frames, and adds up how deep the gun goes into the arms, trunk and legs on the way: to find a clean way for every gun at once.
public partial class Human
{
    static readonly Dictionary<string, Vector3[]> simPts = new Dictionary<string, Vector3[]>();
    Vector3[] SimPoints()
    {
        if (simPts.TryGetValue(GunId, out var r)) return r; var seen = new HashSet<Vector3Int>(); var l = new List<Vector3>();
        foreach (var f in Gun.GetComponentsInChildren<MeshFilter>())
        {
            var m = Gun.worldToLocalMatrix * f.transform.localToWorldMatrix; var v = f.sharedMesh.vertices; var t = f.sharedMesh.triangles;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = m.MultiplyPoint3x4(v[t[i]]), b = m.MultiplyPoint3x4(v[t[i + 1]]), c = m.MultiplyPoint3x4(v[t[i + 2]]); int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((b - a).magnitude, (c - a).magnitude, (c - b).magnitude) / 0.012f), 1, 60);
                for (int x = 0; x <= n; x++) for (int y = 0; x + y <= n; y++) { var p = a + (b - a) * x / n + (c - a) * y / n; if (seen.Add(Vector3Int.RoundToInt(p / 0.020f))) l.Add(p); }
            }
        }
        return simPts[GunId] = l.ToArray();
    }
    static float Capsule(Vector3 p, Vector3 a, Vector3 b, float r) { Vector3 d = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude); return r - Vector3.Distance(p, a + d * t); }
    // each step: upper arm, fore-arm, trunk, right thigh, the waiting hand (cm deep) and how far the firing hand misses
    public float SimDraw(int steps, System.Text.StringBuilder log = null)
    {
        var pts = SimPoints(); var bones = anim.GetComponentsInChildren<Transform>(); var gp = Gun.position; var gq = Gun.rotation; float d0 = drawT, sl = swingL, sr = swingR, s = H / 1.75f; var ren = Gun; simDt = drawLen / steps; anim.Update(0f);
        var P = new Vector3[bones.Length]; var Q = new Quaternion[bones.Length]; for (int i = 0; i < bones.Length; i++) { P[i] = bones[i].localPosition; Q[i] = bones[i].localRotation; }
        float ra = IsCop ? 0.064f : 0.052f, rf = IsCop ? 0.050f : 0.040f, wx = (IsCop ? 0.185f : 0.160f) * s, wz = (IsCop ? 0.150f : 0.110f) * s, sum = 0f; var D = new float[steps + 1, 7]; Vector3 lp = default, lv = default; Quaternion lq = default; float jerk = 0f, hop = 0f, wrist = 0f, bent = 0f, lastE = 0f; Vector3 elb = default;
        for (int k = 0; k <= steps; k++)
        {
            for (int i = 0; i < bones.Length; i++) { bones[i].localPosition = P[i]; bones[i].localRotation = Q[i]; }
            drawT = Mathf.Max(0f, (k - 1f) / steps); HoldFitted(heldR, heldL); Vector3 up = Vector3.up, rt = transform.right, fw = transform.forward; Vector3 a = uaR.position, e = faR.position, w = hdR.position, al = uaL.position, el = faL.position, hl = hdL.position, palm = w + hdR.rotation * Vector3.zero; var mid = anim.GetBoneTransform(HumanBodyBones.RightMiddleProximal); if (mid) palm = Vector3.Lerp(w, mid.position, 0.6f);
            Vector3 belly = hips.position - up * 0.10f * s, top = chest.position + up * 0.16f * s, th = thR.position, kn = shnR.position; float t = drawT; var g = Gun;
            float ua = 0f, fa = 0f, tr = 0f, tg = 0f, hd = 0f, sh = 0f;
            foreach (var v in pts)
            {
                Vector3 p = g.position + g.rotation * v; ua = Mathf.Max(ua, Capsule(p, Vector3.Lerp(a, e, 0.05f), e, ra * s), Capsule(p, al, el, ra * s)); fa = Mathf.Max(fa, Capsule(p, e, Vector3.Lerp(e, w, 0.72f), rf * s), Capsule(p, el, Vector3.Lerp(el, hl, 0.72f), rf * s)); tg = Mathf.Max(tg, Capsule(p, th + rt * 0.01f, kn, (IsCop ? 0.085f : 0.075f) * s));
                if (p.y > belly.y && p.y < top.y) { float h = Mathf.InverseLerp(hips.position.y, chest.position.y, p.y); Vector3 c = Vector3.Lerp(hips.position, chest.position, h); float x = Vector3.Dot(p - c, rt) / wx, z = Vector3.Dot(p - c, fw) / wz, q = Mathf.Sqrt(x * x + z * z); if (q < 1f) tr = Mathf.Max(tr, (1f - q) * wz); }
                sh = Mathf.Max(sh, Capsule(p, neck.position - up * 0.06f * s, a - rt * 0.02f * s, 0.075f * s), Capsule(p, a - rt * 0.055f * s - up * 0.03f * s, Vector3.Lerp(chest.position, hips.position, 0.35f) + rt * 0.075f * s, 0.085f * s)); if (t < Grab - 0.06f) hd = Mathf.Max(hd, 0.042f * s - Vector3.Distance(p, palm));
            }
            if (t > Grab && mid) { float b = Vector3.Angle(w - e, mid.position - w); bent = Mathf.Max(bent, b); wrist += Mathf.Pow(Mathf.Max(0f, b - 45f) / 10f, 2f); } D[k, 0] = ua; D[k, 1] = fa; D[k, 2] = tr; D[k, 3] = tg; D[k, 4] = hd; D[k, 6] = sh; D[k, 5] = t > Grab + 0.02f ? MissR : 0f;
            Vector3 vel = g.position + g.rotation * Vector3.back * 0.35f; if (k > 0) { var dv = (vel - lp) * steps; if (k > 1) jerk += (dv - lv).sqrMagnitude; lv = dv; { float es = Vector3.Distance(e, elb); lastE = Mathf.Max(lastE, es); hop += Mathf.Pow(Mathf.Max(0f, es - 0.045f) * 100f, 2f); } jerk += Mathf.Pow(Quaternion.Angle(g.rotation, lq) * steps / 700f, 4f); } lp = vel; lq = g.rotation; elb = e;
        }
        for (int k = 0; k <= steps; k++)
        {
            float t = k / (float)steps, end = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.95f, t)), start = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.0f, 0.12f, t)); float O(int i) => Mathf.Max(0f, D[k, i] - Mathf.Max(0.003f, Mathf.Max(D[steps, i] * end, i == 2 || i == 6 ? D[0, i] * start : 0f))) * 100f;
            float c = O(0) * O(0) * 3f + O(1) * O(1) * 2f + O(2) * O(2) + O(3) * O(3) * 0.8f + O(4) * O(4) + O(6) * O(6) * 2f + D[k, 5] * D[k, 5] * 1e4f; sum += c / steps;
            if (log != null) log.Append(k).Append(": ").Append(O(0).ToString("F1")).Append('/').Append(O(1).ToString("F1")).Append('/').Append(O(2).ToString("F1")).Append('/').Append(O(3).ToString("F1")).Append('/').Append(O(4).ToString("F1")).Append('/').Append(O(6).ToString("F1")).Append('/').Append((D[k, 5] * 100f).ToString("F1")).Append("  ");
        }
        if (log != null) log.Append(" jerk ").Append((jerk / steps).ToString("F2")).Append(" elbow step cm ").Append((lastE * 100f).ToString("F1")).Append(" wrist ").Append(bent.ToString("F0")).Append(" pts ").Append(pts.Length);
        for (int i = 0; i < bones.Length; i++) { bones[i].localPosition = P[i]; bones[i].localRotation = Q[i]; }
        drawT = d0; swingL = sl; swingR = sr; Gun.SetPositionAndRotation(gp, gq); simDt = 0f; return sum + wrist / steps + hop / steps * 1.5f + jerk / steps * SimSmooth;
    }
    public static float SimSmooth = 0.02f; static float[] best; public static float BestCost = float.MaxValue; public static int SimN; static System.Random rnd = new System.Random(5);
    static float[] Pack() => new[] { Way1.x, Way1.y, Way1.z, Way2.x, Way2.y, Way2.z, Dir1.x, Dir1.y, Dir2.x, Dir2.y, DrawBeat.y, DrawBeat.z, PoleA.y, PoleA.z, StowAt.x, StowAt.y, StowAt.z, StowOut, DrawBeat.x, Way0.x, Way0.y, Way0.z };
    static readonly float[] LO = { 0.18f, -0.14f, -0.30f, 0.14f, -0.12f, -0.05f, -0.45f, -0.97f, -0.45f, -0.97f, 0.50f, 0.42f, -0.9f, -0.9f, -0.08f, -0.06f, -0.75f, 0.145f, 0f, 0.10f, -0.02f, -0.36f }, HI = { 0.36f, 0.18f, 0.10f, 0.34f, 0.24f, 0.46f, 0.35f, 0.10f, 0.35f, 0.10f, 0.85f, 0.78f, 0.7f, 0.5f, 0.05f, 0.08f, 0.25f, 0.170f, 0.12f, 0.45f, 0.45f, -0.10f };
    static void Unpack(float[] v)
    {
        Vector3 D(float x, float y) => new Vector3(x, y, Mathf.Sqrt(Mathf.Max(0.02f, 1f - x * x - y * y))); Way1 = new Vector3(v[0], v[1], v[2]); Way2 = new Vector3(v[3], v[4], v[5]); Dir1 = D(v[6], v[7]); Dir2 = D(v[8], v[9]); DrawBeat = new Vector3(v[18], v[10], v[11]); PoleA = new Vector3(0.9f, v[12], v[13]); StowAt = new Vector3(v[14], v[15], v[16]); StowOut = v[17]; Way0 = new Vector3(v[19], v[20], v[21]);
    }
    public static string SimFit(List<Human> who, float secs, float wide)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew(); float Cost() { float c = 0f, m = 0f; foreach (var h in who) { float x = h.SimDraw(26); c += x; m = Mathf.Max(m, x); } return c / who.Count + m * 0.5f; }
        if (best == null) best = Pack(); Unpack(best); BestCost = Cost(); int got = 0;
        while (sw.Elapsed.TotalSeconds < secs)
        {
            var v = (float[])best.Clone(); float w = wide * Mathf.Pow(10f, -1.5f * (float)rnd.NextDouble()); for (int i = 0; i < v.Length; i++) if (rnd.NextDouble() < 0.4) v[i] = Mathf.Clamp(v[i] + (HI[i] - LO[i]) * w * ((float)rnd.NextDouble() + (float)rnd.NextDouble() - 1f), LO[i], HI[i]);
            Unpack(v); float c = Cost(); SimN++; if (c < BestCost) { BestCost = c; best = v; got++; }
        }
        Unpack(best); return BestCost.ToString("F3") + " after " + SimN + " (+" + got + ")  " + Say();
    }
    public static string Say() { string V(Vector3 v) => "(" + v.x.ToString("F3") + "," + v.y.ToString("F3") + "," + v.z.ToString("F3") + ")"; return "Way0" + V(Way0) + " Way1" + V(Way1) + " Way2" + V(Way2) + " Dir1" + V(Dir1) + " Dir2" + V(Dir2) + " Beat" + V(DrawBeat) + " Pole" + V(PoleA) + " Stow" + V(StowAt) + StowOut.ToString("F3"); }
    public static void SimReset(float[] v) { best = v; if (v != null) Unpack(v); }
}
#endif
