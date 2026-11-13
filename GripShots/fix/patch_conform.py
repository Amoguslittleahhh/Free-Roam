# one-off patch (2026-11-13): turns OwnHands.ConformHand's pass into a frame-sliced iterator
p = 'Assets/FreeRoam/OwnHandsConform.cs'
s = open(p, encoding='utf-8').read()
i0 = s.index("        bool sameHand = h.conformed && h.ckey != null, sameArm = sameHand;")
i1 = s.index("        int nV = sk.fw.Length / 4;")
i2 = s.index("        h.conformed = true;\n")
i3 = s.index("    public static int[] ConfWhy")
head = s[:i0]; body = s[i1:i2]; tail = s[i3:]
lines = s[i0:i1].split('\n')
keep = '\n'.join(lines[:3]) + '\n'   # sameHand, hand compare, arm compare
new_mid = keep + """        var job = h.cjob;
        if (job != null && job.co != null)
        {   // a full pass is under way (spread over frames): go on with it while the hand stays where it was when the pass began, drop it if the hand moved
            bool still = true; for (int i = 0; i < 23; i++) if (Mathf.Abs(key[i] - job.key[i]) > (i < 3 ? 2e-5f : 2e-4f)) { still = false; break; }
            if (still) { if (!confSlotUsed) { confSlotUsed = true; StepConform(h, job, ConformSliceMs); } return; }
            job.co = null;
        }
        if (sameHand && sameArm) return;
        if (!sameHand && h.kStable < 3) { ResetConform(h); return; }
        if (sameHand && Time.frameCount - h.ckFrame < 4) return;   // the arm alone (recoil, aiming): at most every fourth frame
        if (!sameHand && confSlotUsed) return;                     // one hand's pass per frame
        if (job == null) job = h.cjob = new ConfJob();
        System.Array.Copy(key, job.key, 39); job.g0 = sameHand ? 6 : 0; h.ckFrame = Time.frameCount;
        if (job.g0 == 0) { if (h == hR) NConfR++; else NConfL++; } else NConfArm++;
        job.G0inv = basePiv.worldToLocalMatrix; UpdateM(h); for (int b = 0; b < 17; b++) { job.M[b] = h.skin.M[b]; job.inv[b] = (h.skin.M[b] * h.bpx[b]).inverse; }
        if (job.g0 == 0 && h == hL && hR != null && hR.skin != null && (otherHandSurf == null || otherHandDirty))
        {   // the firing hand as it is now (conformed), so no support-hand vertex is squashed into it; built again only after the firing hand itself changed (it used to be rebuilt on every pass: 20 ms and 15 MB of garbage)
            UpdateM(hR); int nv0 = hR.skin.fw.Length / 4; var wvR = new Vector3[nv0]; for (int q = 0; q < nv0; q++) wvR[q] = VW(hR, q); otherHandSurf = new GunSurface(basePiv, wvR, hR.tris); otherHandDirty = false; UpdateM(h);
        }
        job.co = ConformCo(h, job);
        if (job.g0 == 6) StepConform(h, job, 0.0); else { confSlotUsed = true; StepConform(h, job, ConformSliceMs); }
    }

    // --- the pass itself, as an iterator so a full pass (15-40 ms) can be spread over frames -----------------------------------------------------------------------------------------
    // The pass works in the world as it was when it began (job.M: the bone matrices then). The rifle keeps moving in the world meanwhile (sway, recoil, walking), so every point that is
    // tested against the gun is first carried along with the rifle's motion since then (confD), and normals are carried back (confDI). The hand itself is still in gun space (else the pass is dropped).
    public static double ConformSliceMs = 3.0;   // per frame; 0 = the whole pass in one frame (also used while the Editor is paused: scripted single steps)
    public class ConfJob { public System.Collections.IEnumerator co; public int g0; public float[] key = new float[39]; public Matrix4x4 G0inv; public Matrix4x4[] M = new Matrix4x4[17], inv = new Matrix4x4[17]; public Vector3[] disp, disp2, disp0, org; public bool[] mv; }
    bool confSlotUsed, confXf; Matrix4x4 confD = Matrix4x4.identity, confDI = Matrix4x4.identity; double confBudget; readonly System.Diagnostics.Stopwatch confSw = new System.Diagnostics.Stopwatch(); List<Part> confBparts;
    bool ConfOver() { return confBudget > 0.0 && confSw.Elapsed.TotalMilliseconds > confBudget; }
    void StepConform(Hand h, ConfJob job, double budgetMs)
    {
        long tc0 = System.Diagnostics.Stopwatch.GetTimestamp();
#if UNITY_EDITOR
        if (UnityEditor.EditorApplication.isPaused) budgetMs = 0.0;
#endif
        testSurfs = allSurfs(); conformSurfs.Clear(); foreach (var cs in testSurfs) if (!(h == hR && (cs == magSurf || cs == chargeSurf))) conformSurfs.Add(cs);
        if (otherHandSurf != null) otherHandSurf.CacheMatrix();
        confD = basePiv.localToWorldMatrix * job.G0inv; confDI = confD.inverse; confXf = true; confBparts = BodyParts(); confBudget = budgetMs; confSw.Restart();
        bool more = false; try { more = job.co.MoveNext(); } catch (System.Exception e) { Debug.LogException(e); }
        if (!more) job.co = null;
        confXf = false;
        MsConf += (System.Diagnostics.Stopwatch.GetTimestamp() - tc0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }

    System.Collections.IEnumerator ConformCo(Hand h, ConfJob job)
    {
        int g0 = job.g0; var sk = h.skin; var cur = h.curV; var fp = sk.fp; var fp0 = sk.fp0; bool changed = false; var conformInv = job.inv; var M = job.M;
        GunSurface otherHand = (g0 == 0 && h == hL) ? otherHandSurf : null;
        int nV = sk.fw.Length / 4; if (job.disp == null || job.disp.Length != nV) { job.disp = new Vector3[nV]; job.disp2 = new Vector3[nV]; job.disp0 = new Vector3[nV]; job.org = new Vector3[nV]; job.mv = new bool[nV]; }
        var cDisp = job.disp; var cDisp2 = job.disp2; var cDisp0 = job.disp0; var cOrg = job.org; var cMv = job.mv;
"""
b = body
b = b[b.index("        for (int g = g0; g < 7; g++)   // 0-5 palm"):]


def R(a, c, n=None):
    global b
    assert a in b, a
    assert n is None or b.count(a) == n, (a, b.count(a))
    b = b.replace(a, c)


R("sk.M[", "M[")
R("                int i = list[li], o = 4 * i; Vector3 w = Vector3.zero;\n",
  "                if ((li & 31) == 31 && ConfOver()) { yield return null; conformAll = g == 6; }\n                int i = list[li], o = 4 * i; Vector3 w = Vector3.zero;\n", 1)
R("Vector3 pt = w + dw; float dH = 1f;", "Vector3 pt = confD.MultiplyPoint3x4(w + dw); float dH = 1f;", 1)
R("Vector3 p = w + dw; float db = BodyDist(bparts, Rel(p), out _);",
  "var bparts = confBparts; Vector3 p = confD.MultiplyPoint3x4(w + dw); float db = BodyDist(bparts, Rel(p), out _);", 1)
R("if (gr.sqrMagnitude > 1e-12f) { dw += gr.normalized * (0.002f - db); move = true; }",
  "if (gr.sqrMagnitude > 1e-12f) { dw += confDI.MultiplyVector(gr.normalized) * (0.002f - db); move = true; }", 1)
R("        for (int g = g0; g < 7; g++) foreach (int i in sk.byGroup[g])\n        {\n            conformAll = g == 6; Vector3 w = cOrg[i], dw = cDisp[i];",
  "        for (int g = g0; g < 7; g++) { var l3 = sk.byGroup[g]; for (int li = 0; li < l3.Count; li++)\n        {\n            if ((li & 31) == 31 && ConfOver()) yield return null;\n            int i = l3[li]; conformAll = g == 6; Vector3 w = cOrg[i], dw = cDisp[i];", 1)
R("Vector3 pt = w + cDisp[i]; if (otherHand.NearC(pt, 0.03f)) { if (!otherHand.SignedNear(pt, out dH)) otherHand.Signed(pt, out dH, out _, 2); } if (dH < 0.002f) { cDisp[i] = Vector3.zero; cMv[i] = false; } }\n        }\n",
  "Vector3 pt = confD.MultiplyPoint3x4(w + cDisp[i]); if (otherHand.NearC(pt, 0.03f)) { if (!otherHand.SignedNear(pt, out dH)) otherHand.Signed(pt, out dH, out _, 2); } if (dH < 0.002f) { cDisp[i] = Vector3.zero; cMv[i] = false; } }\n        } }\n", 1)
end = """        h.conformed = true; if (h.ckey == null) h.ckey = new float[39];
        if (g0 == 0) { System.Array.Copy(job.key, h.ckey, 39); if (h == hR) otherHandDirty = true; } else System.Array.Copy(job.key, 23, h.ckey, 23, 9);
    }
    GunSurface otherHandSurf; bool otherHandDirty = true;
    public static int NConfR, NConfL, NConfArm; public static double MsConf, MsConfOther;   // cost counters: full passes per hand, arm-only passes, total ms
"""
tail = tail[:tail.index("    GunSurface otherHandSurf;")] + end + "}\n"
s = head + new_mid + b + tail
a = "        float best = 1f; n = Vector3.up; var cl = conformAll ? testSurfs : conformSurfs;\n"
assert a in s; s = s.replace(a, a + "        if (confXf) p = confD.MultiplyPoint3x4(p);   // a sliced pass works in the world as it was when it began: carry the point along with the rifle\n")
a = "        return best;\n    }\n\n    void ConformHand"
assert a in s; s = s.replace(a, "        if (confXf) n = confDI.MultiplyVector(n);\n        return best;\n    }\n\n    void ConformHand")
a = "        if (ConformOn && solved && !Solving && surf != null) { ConformHand(hR); ConformHand(hL); }"
assert a in s; s = s.replace(a, "        confSlotUsed = false;\n" + a)
a = "    Vector3[] cDisp, cDisp2, cDisp0, cOrg; bool[] cMv; List<int>[] nbR, nbL;"
assert a in s; s = s.replace(a, "    List<int>[] nbR, nbL;")
a = "    readonly Matrix4x4[] conformInv = new Matrix4x4[17]; readonly float[] conformKey"
assert a in s; s = s.replace(a, "    readonly float[] conformKey")
open(p, 'w', encoding='utf-8', newline='').write(s)

p = 'Assets/FreeRoam/OwnHands.cs'
s = open(p, encoding='utf-8').read()
a = "public float[] ckey, kPrev; public int ckFrame, kStable;"
assert a in s; s = s.replace(a, a + " public ConfJob cjob;")
open(p, 'w', encoding='utf-8', newline='').write(s)
print("patched")
