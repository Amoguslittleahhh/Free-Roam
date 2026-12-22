using System.Collections.Generic;
using UnityEngine;

// Debug: how much planted feet slide over the ground. For each animated person, the lower foot (when within 4 cm of its lowest height)
// should stand still in the world; its horizontal speed there, against the body's own speed, is the slip. FootSlipProbe.Report() prints it.
public class FootSlipProbe : MonoBehaviour
{
    class Acc { public float slip, speed; public int n; public Vector3[] last = new Vector3[4]; public Transform[] pts; public bool has; }
    static readonly Dictionary<Human, Acc> acc = new Dictionary<Human, Acc>();
    static FootSlipProbe inst;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { acc.Clear(); inst = null; }

    public static void Begin() { acc.Clear(); if (inst == null) inst = new GameObject("FootSlipProbe").AddComponent<FootSlipProbe>(); }

    public static Human traceH; public static System.Text.StringBuilder trace;
    public static void Trace(Human h) { Begin(); traceH = h; trace = new System.Text.StringBuilder("t px pz vx vz rate velz lx ly lz rx ry rz tlx tly tlz trx try trz" + System.Environment.NewLine); }
    void LateUpdate()
    {
        float dt = Time.deltaTime; if (dt <= 0f) return;
        if (traceH != null && trace != null)
        {
            var h = traceH; var tl = h.anim.GetBoneTransform(HumanBodyBones.LeftToes) ?? h.ftL; var tr = h.anim.GetBoneTransform(HumanBodyBones.RightToes) ?? h.ftR;
            System.Func<Vector3, string> V = q => q.x.ToString("F4") + " " + q.y.ToString("F4") + " " + q.z.ToString("F4");
            trace.AppendLine(Time.time.ToString("F4") + " " + h.transform.position.x.ToString("F4") + " " + h.transform.position.z.ToString("F4") + " " + h.Velocity.x.ToString("F3") + " " + h.Velocity.z.ToString("F3") + " " + h.anim.speed.ToString("F3") + " " + h.anim.GetFloat("VelZ").ToString("F3") + " " + V(h.ftL.position) + " " + V(h.ftR.position) + " " + V(tl.position) + " " + V(tr.position) + " " + StateName(h.anim));
        }
        foreach (var h in FindObjectsByType<Human>(FindObjectsSortMode.None))
        {
            if (h.anim == null || h.Dead || h.Ragdolled || h.Seated || !h.anim.isActiveAndEnabled) continue;
            var r = h.GetComponentInChildren<SkinnedMeshRenderer>(); if (r == null || !r.isVisible) continue;
            if (!acc.TryGetValue(h, out var a)) acc[h] = a = new Acc();
            if (a.pts == null) a.pts = new[] { h.ftL, h.ftR, h.anim.GetBoneTransform(HumanBodyBones.LeftToes) ?? h.ftL, h.anim.GetBoneTransform(HumanBodyBones.RightToes) ?? h.ftR };
            var f = new Vector3[4]; for (int i = 0; i < 4; i++) f[i] = a.pts[i].position;
            if (a.has)
            {
                int lo = 0; for (int i = 1; i < 4; i++) if (f[i].y < f[lo].y) lo = i;
                Vector3 v = (f[lo] - a.last[lo]) / dt; v.y = 0f;
                Vector3 hv = h.Velocity; hv.y = 0f;
                if (hv.magnitude > 0.3f) { a.slip += v.magnitude; a.speed += hv.magnitude; a.n++; }
            }
            for (int i = 0; i < 4; i++) a.last[i] = f[i]; a.has = true;
        }
    }

    public static string StateName(Animator a)
    {
        var s = a.GetCurrentAnimatorStateInfo(0); string n = "?";
        foreach (var k in new[] { "Locomotion", "Fall", "Land", "GetUpBack", "GetUpFront", "Cower", "Drive" }) if (s.IsName(k)) n = k;
        var p = a.layerCount > 2 && a.GetCurrentAnimatorStateInfo(2).IsName("Punch") ? "+Punch" : "";
        return n + p;
    }

    public static string Report()
    {
        var sb = new System.Text.StringBuilder();
        float ts = 0, tv = 0; int tn = 0;
        foreach (var kv in acc)
        {
            var a = kv.Value; if (a.n < 20 || kv.Key == null) continue;
            sb.AppendFormat("{0}{1} v={2:F2} slip={3:F2} m/s ({4:F0}%) n={5}\n", kv.Key.name, (kv.Key.IsPlayer ? "*" : "") + (kv.Key.Female ? "F" : "M"), a.speed / a.n, a.slip / a.n, 100f * a.slip / Mathf.Max(a.speed, 1e-3f), a.n);
            ts += a.slip; tv += a.speed; tn += a.n;
        }
        return string.Format("ALL slip {0:F0}% of speed over {1} samples\n", 100f * ts / Mathf.Max(tv, 1e-3f), tn) + sb;
    }
}
