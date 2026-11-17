using System.Collections.Generic;
using UnityEngine;

// Skin conforming (Rule 7, no visible gap). A real finger and a glove flatten onto a surface they are pressed against; a rigid skinned mesh cannot, so a curled finger hovers a few millimetres off a curved grip.
// After the pose is final each frame, every skin vertex of the palm, fingers and thumb that lies within ConformCap of the gun is moved along the surface normal to ConformLift above the metal (full pull within
// ConformFull, easing to nothing at ConformCap), and a vertex inside the metal is pushed out. The bones never move, so the pose stays the natural one; only the skin squashes. The offset is mapped back into the
// mesh's bind pose (through the inverse bone matrices) and the CPU skin copy (Skin.fp) is updated too, so HoldScan and every rule measure exactly the mesh that is drawn.
// Recomputed only when the hand pose changes (at most every 2nd frame while it moves); switched off while a hold is being solved so the solver sees the plain skin (Skin.fp0).
public partial class OwnHands
{
    public static bool ConformOn = true;
    public const float ConformCap = 0.004f, ConformFull = 0.002f, ConformLift = 0.0010f;
    readonly float[] conformKey = new float[39];

    void ConformBoth()
    {
        confSlotUsed = false;
        if (ConformOn && solved && !Solving && surf != null) { ConformHand(hR); ConformHand(hL); }
        else { if (ConfDbgOn && hR != null && hR.conformed) ConfDbg += "ALL" + Time.frameCount + " "; ResetConform(hR); ResetConform(hL); }
    }

    // (2026-11-14) the last finished corrections, three per hand: after a reload the support hand used to sit uncorrected on the handguard (fingers up to 9 mm into it) for the 0.4 s the pass takes
    class ConfCache { public float[] key = new float[39]; public Vector3[] v, fp; public bool[] mv; public int stamp; }
    readonly ConfCache[] ccR = new ConfCache[8], ccL = new ConfCache[8];   /* eight, was three: a reload can finish a pass on the magazine, at the pouch and on the charging handle, which pushed the handguard hold out and left the hand uncorrected for 0.2 s on its return */ int ccStamp;
    static bool ConfSameHold(float[] k, float[] c) { for (int i = 0; i < 23; i++) if (Mathf.Abs(k[i] - c[i]) > (i < 3 ? 0.0015f : i < 7 ? 0.02f : ConfKeepAng)) return false; return true; }
    ConfCache FindConfCache(Hand h, float[] key) { var a = h == hR ? ccR : ccL; for (int i = 0; i < a.Length; i++) if (a[i] != null && a[i].v.Length == h.curV.Length && ConfSameHold(key, a[i].key)) return a[i]; return null; }
    void SaveConfCache(Hand h)
    {
        var a = h == hR ? ccR : ccL; int slot = -1;
        for (int i = 0; i < a.Length; i++) if (a[i] != null && ConfSameHold(h.ckey, a[i].key)) { slot = i; break; }
        if (slot < 0) for (int i = 0; i < a.Length; i++) if (a[i] == null) { slot = i; break; }
        if (slot < 0) { slot = 0; for (int i = 1; i < a.Length; i++) if (a[i].stamp < a[slot].stamp) slot = i; }
        var c = a[slot]; if (c == null || c.v.Length != h.curV.Length) c = a[slot] = new ConfCache { fp = new Vector3[0], v = new Vector3[h.curV.Length], mv = new bool[h.moved.Length] };
        if (c.fp.Length != h.skin.fp.Length) c.fp = new Vector3[h.skin.fp.Length];
        System.Array.Copy(h.skin.fp, c.fp, c.fp.Length); System.Array.Copy(h.curV, c.v, c.v.Length); System.Array.Copy(h.moved, c.mv, c.mv.Length); System.Array.Copy(h.ckey, c.key, 39); c.stamp = ++ccStamp;
    }
    public static bool ConfDbgOn; public static string ConfDbg = "";
    public static float ConfKeepPos = 0.006f, ConfKeepRot = 0.06f, ConfKeepAng = 35f;
    // q and -q are the same rotation: the key takes the one whose largest component is positive (2026-11-14: the sign flipped four times in a reload, and each flip threw the firing hand's skin correction away)
    public static Quaternion CanonQ(Quaternion q) { float m = q.w; if (Mathf.Abs(q.x) > Mathf.Abs(m)) m = q.x; if (Mathf.Abs(q.y) > Mathf.Abs(m)) m = q.y; if (Mathf.Abs(q.z) > Mathf.Abs(m)) m = q.z; return m < 0f ? new Quaternion(-q.x, -q.y, -q.z, -q.w) : q; }
    static bool ConfNear(float[] k, float[] c)
    {
        for (int i = 0; i < 23; i++) if (Mathf.Abs(k[i] - c[i]) > (i < 3 ? ConfKeepPos : i < 7 ? ConfKeepRot : ConfKeepAng)) return false;
        return true;
    }
    void ResetConform(Hand h)
    {
        if (h == null || !h.conformed) return;
        System.Array.Copy(h.skin.fp0, h.skin.fp, h.skin.fp.Length); System.Array.Clear(h.moved, 0, h.moved.Length);
        if (h == hR) otherHandDirty = true;
        h.curV = (Vector3[])h.baseV.Clone(); h.mesh.vertices = h.baseV; h.mesh.RecalculateNormals(); h.conformed = false; h.ckey = null;
    }

    // distance of a point to the nearest gun surface (signed, negative inside) and that surface's normal; the 1-cell lookup first, the 2-cell one only when that finds nothing
    List<int>[] nbR, nbL;
    public const float ConformMaxMove = 0.008f; public static float ConformSoftCap = ConformCap, ConformSoftFull = ConformFull, ConformSoftMove = ConformMaxMove; /* a longer reach for the palm (12 / 6 / 12 mm) was tried on 2026-11-11 and tore the skin once the pose settled: keep equal to the finger values */ public static float ConformSmooth = 0.3f; public static int ConformSmoothIters = 2;
    List<int>[] BuildNeighbours(Hand h)
    {
        int n = h.skin.fw.Length / 4; var nb = new List<int>[n]; for (int i = 0; i < n; i++) nb[i] = new List<int>(6);
        for (int t = 0; t + 2 < h.tris.Length; t += 3) { int a = h.tris[t], b = h.tris[t + 1], c = h.tris[t + 2]; AddNb(nb, a, b); AddNb(nb, b, c); AddNb(nb, c, a); }
        return nb;
    }
    static void AddNb(List<int>[] nb, int a, int b) { if (!nb[a].Contains(b)) nb[a].Add(b); if (!nb[b].Contains(a)) nb[b].Add(a); }
    bool conformAll;   // true while the arm is being pushed out: it must clear every part, including the magazine
    List<GunSurface> conformSurfs = new List<GunSurface>();   // what the skin is pulled onto: everything, except that the firing hand is never pulled onto the magazine or the charging handle
    float ConformSD(Vector3 p, out Vector3 n)
    {
        float best = 1f; n = Vector3.up; var cl = conformAll ? testSurfs : conformSurfs;
        if (confXf) p = confD.MultiplyPoint3x4(p);   // a sliced pass works in the world as it was when it began: carry the point along with the rifle
        for (int t = 0; t < cl.Count; t++) { var s = cl[t]; if (s.NearC(p, 0.027f) && s.SignedNear(p, out float d, out Vector3 nn) && d < best) { best = d; n = nn; } }
        if (best >= 1f) for (int t = 0; t < cl.Count; t++) { var s = cl[t]; if (s.NearC(p, 0.027f) && s.Signed(p, out float d, out Vector3 nn, 2) && d < best) { best = d; n = nn; } }
        if (confXf) n = confDI.MultiplyVector(n);
        return best < -0.006f ? FixSign(p, best) : best;
    }

    void ConformHand(Hand h)
    {
        var key = conformKey; { int n = 0; Vector3 gp = basePiv.InverseTransformPoint(h.palm.position); Quaternion gq = CanonQ(Quaternion.Inverse(basePiv.rotation) * h.palm.rotation);
            key[n++] = gp.x; key[n++] = gp.y; key[n++] = gp.z; key[n++] = gq.x; key[n++] = gq.y; key[n++] = gq.z; key[n++] = gq.w;
            for (int i = 0; i < 4; i++) { key[n++] = h.mcp[i]; key[n++] = h.pip[i]; key[n++] = h.dip[i]; } key[n++] = h.t0; key[n++] = h.t1; key[n++] = h.t2; key[n++] = h.t3;
            if (cam != null) for (int ti = 0; ti < 3; ti++) { Vector3 cp = cam.transform.InverseTransformPoint((ti == 0 ? h.palm : ti == 1 ? h.fA : h.uA).position); key[n++] = cp.x; key[n++] = cp.y; key[n++] = cp.z; } }   // the arm and the body move relative to the gun too (elbow swing, aiming), so they are part of the key
        // Two parts, so recoil does not redo the whole hand every other frame (that cost 30-70 ms and 15 MB of garbage per frame while firing):
        // the hand (palm, fingers, thumb) only depends on its pose in gun space (key 0-22); the arm (elbow swing, the body) also on where it is in camera space, to 2 mm.
        {   // is the hand moving over the gun right now (travelling between holds in a reload)? A full pass costs 15-40 ms, and redoing it every second frame of the travel dropped the game to about 12 frames a second:
            // a moving hand is shown as posed (no skin correction) and is conformed once it has been still for three frames.
            bool movedNow = h.kPrev == null; if (h.kPrev == null) h.kPrev = new float[23];
            for (int i = 0; i < 23 && !movedNow; i++) if (Mathf.Abs(key[i] - h.kPrev[i]) > (i < 3 ? 2e-5f : 2e-4f)) movedNow = true;
            System.Array.Copy(key, h.kPrev, 23); h.kStable = movedNow ? 0 : h.kStable + 1;
        }
        if (!h.conformed)
        {   // back on a hold whose finished correction is remembered (the support hand returning to the handguard after a reload): put it on at once; a fresh pass refines it once the hand is still
            var cc = FindConfCache(h, key);
            if (cc != null)
            {
                System.Array.Copy(cc.fp, h.skin.fp, cc.fp.Length); System.Array.Copy(cc.v, h.curV, cc.v.Length); System.Array.Copy(cc.mv, h.moved, cc.mv.Length);
                h.mesh.vertices = h.curV; h.mesh.RecalculateNormals(); h.conformed = true; if (h.ckey == null) h.ckey = new float[39]; System.Array.Copy(cc.key, h.ckey, 39); if (h == hR) otherHandDirty = true;
            }
        }
        bool sameHand = h.conformed && h.ckey != null, sameArm = sameHand;
        if (sameHand) for (int i = 0; i < 23; i++) if (Mathf.Abs(key[i] - h.ckey[i]) > (i < 3 ? 2e-5f : 2e-4f)) { sameHand = false; ConfWhy[i + (h == hR ? 0 : 26)]++; ConfWhyD[i + (h == hR ? 0 : 26)] = Mathf.Max(ConfWhyD[i + (h == hR ? 0 : 26)], Mathf.Abs(key[i] - h.ckey[i])); break; }
        if (sameArm) for (int i = 23; i < 32; i++) if (Mathf.Abs(key[i] - h.ckey[i]) > 2e-3f) { sameArm = false; break; }
        var job = h.cjob;
        if (job != null && job.co != null)
        {   // a full pass is under way (spread over frames): go on with it while the hand stays where it was when the pass began, drop it if the hand moved
            bool still = true; for (int i = 0; i < 23; i++) if (Mathf.Abs(key[i] - job.key[i]) > (i < 3 ? 2e-5f : 2e-4f)) { still = false; break; }
            if (still) { if (!confSlotUsed) { confSlotUsed = true; StepConform(h, job, ConformSliceMs); } return; }
            job.co = null;
        }
        if (sameHand && sameArm) return;
        if (!sameHand && h.kStable < 3)
        {   // moving. (2026-11-14) A hand that has only shifted a little on its hold keeps the skin correction it had (it is stored per bone, so it travels with the hand): the holds rest up to 8 mm into
            // the metal before the correction (flesh pressed flat), and dropping it for every small shift showed the fingers inside the handguard for the first 0.8 s of each reload. A hand that has really left is shown as posed.
            if (h.conformed && h.ckey != null && ConfNear(key, h.ckey)) return;
            if (ConfDbgOn && h.conformed) { string w = ""; if (h.ckey != null) for (int i = 0; i < 23; i++) if (Mathf.Abs(key[i] - h.ckey[i]) > (i < 3 ? ConfKeepPos : i < 7 ? ConfKeepRot : ConfKeepAng)) w += i + ":" + (key[i] - h.ckey[i]).ToString("F4") + " "; ConfDbg += (h == hR ? "R" : "L") + Time.frameCount + "[" + w + "] "; }
            ResetConform(h); return;
        }
        if (sameHand && Time.frameCount - h.ckFrame < 4) return;   // the arm alone (recoil, aiming): at most every fourth frame
        if (!sameHand && confSlotUsed) return;                     // one hand's pass per frame
        if (!sameHand && h == hL && hR != null && hR.skin != null && (otherHandSurf == null || otherHandDirty))
        {   // the firing hand as it is now (conformed), so no support-hand vertex is squashed into it; built again only after the firing hand itself changed (it used to be rebuilt on every pass: 20 ms and 15 MB of garbage)
            UpdateM(hR); int nv0 = hR.skin.fw.Length / 4; var wvR = new Vector3[nv0]; for (int q = 0; q < nv0; q++) wvR[q] = VW(hR, q); otherHandSurf = new GunSurface(basePiv, wvR, hR.tris); otherHandDirty = false; UpdateM(h);
            confSlotUsed = true; return;   // that build is this frame's share (about 20 ms); the pass itself starts on the next frame
        }
        if (job == null) job = h.cjob = new ConfJob();
        System.Array.Copy(key, job.key, 39); job.g0 = sameHand ? 6 : 0; h.ckFrame = Time.frameCount;
        if (job.g0 == 0) { if (h == hR) NConfR++; else NConfL++; } else NConfArm++;
        job.G0inv = basePiv.worldToLocalMatrix; UpdateM(h); for (int b = 0; b < 17; b++) { job.M[b] = h.skin.M[b]; job.inv[b] = (h.skin.M[b] * h.bpx[b]).inverse; }
        job.co = ConformCo(h, job);
        if (job.g0 == 6) StepConform(h, job, 0.0); else { confSlotUsed = true; StepConform(h, job, ConformSliceMs); }
    }

    // --- the pass itself, as an iterator so a full pass (15-40 ms) can be spread over frames -----------------------------------------------------------------------------------------
    // The pass works in the world as it was when it began (job.M: the bone matrices then). The rifle keeps moving in the world meanwhile (sway, recoil, walking), so every point that is
    // tested against the gun is first carried along with the rifle's motion since then (confD), and normals are carried back (confDI). The hand itself is still in gun space (else the pass is dropped).
    public static double ConformSliceMs = 3.0;   // per frame; 0 = the whole pass in one frame (also used while the Editor is paused: scripted single steps)
    public class ConfJob { public System.Collections.IEnumerator co; public int g0; public float[] key = new float[39]; public Matrix4x4 G0inv; public Matrix4x4[] M = new Matrix4x4[17], inv = new Matrix4x4[17]; public Vector3[] disp, disp2, disp0, org; public bool[] mv; }
    bool confSlotUsed, confXf; Matrix4x4 confD = Matrix4x4.identity, confDI = Matrix4x4.identity; double confBudget; readonly System.Diagnostics.Stopwatch confSw = new System.Diagnostics.Stopwatch(); BodyPart[] confBparts;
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
        for (int g = g0; g < 7; g++)   // 0-5 palm, fingers, thumb (pulled onto the gun); 6 the arm (only pushed out of the gun, and off the chest)
        {
            var list = sk.byGroup[g]; conformAll = g == 6;
            for (int li = 0; li < list.Count; li++)
            {
                if ((li & 31) == 31 && ConfOver()) { yield return null; conformAll = g == 6; }
                int i = list[li], o = 4 * i; Vector3 w = Vector3.zero;
                for (int k = 0; k < 4; k++) { float wt = sk.fw[o + k]; if (wt > 0f) w += M[sk.fb[o + k]].MultiplyPoint3x4(fp0[o + k]) * wt; }
                Vector3 dw = Vector3.zero; bool move = false;
                Vector3 bn; float best = ConformSD(w, out bn);
                float cCap = (h == hL && (g == 0 || g == 5)) ? ConformSoftCap : ConformCap, cFull = (h == hL && (g == 0 || g == 5)) ? ConformSoftFull : ConformFull;   // the palm and the thumb base are thick flesh: on the support hand they mould onto the handguard from further away than a finger does (not on the firing hand: its palm skin would be dragged onto the trigger housing)
                if (g < 6 ? (best < cCap && best > -0.02f) : (best < ConformLift && best > -0.02f))
                {
                    float f = g < 6 ? (best <= cFull ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (best - cFull) / (cCap - cFull))) : 1f;
                    dw = bn.normalized * ((ConformLift - best) * f); move = true;
                    {   // the normal of a hollow part (grip, guard loop) can point the wrong way: if the move does not bring the vertex nearer the target height, take the opposite one
                        float d2 = ConformSD(w + dw, out _);
                        if (Mathf.Abs(d2 - ConformLift) > Mathf.Abs(best - ConformLift)) dw = -dw;
                        {   // second pass: if the moved vertex still sits inside the metal (a corner, or a second part), push it out along the normal found there (at most 12 mm, and only if that really helps)
                            d2 = ConformSD(w + dw, out Vector3 n2);
                            if (d2 < ConformLift - 0.0002f && d2 > -0.012f) { Vector3 dw2 = dw + n2.normalized * (ConformLift - d2); if (ConformSD(w + dw2, out _) > d2) dw = dw2; }
                        }
                    }
                }
                if (g == 6 && move && ConformSD(w + dw, out _) < 0f)
                {   // (2026-11-14) still inside (the sleeve pressed into the side of the stock in the reload: the nearest face there is an inner one, so the normal leads nowhere, and no elbow swing clears it):
                    // the sleeve gives way instead, toward the forearm's own axis, as cloth pressed against the rifle does (at most 16 mm, never past half way to the axis)
                    Vector3 eP = h.fA.position, wP = h.palm.position; if (confXf) { eP = confDI.MultiplyPoint3x4(eP); wP = confDI.MultiplyPoint3x4(wP); }
                    Vector3 ax = wP - eP; float tt = Mathf.Clamp01(Vector3.Dot(w - eP, ax) / Mathf.Max(1e-8f, ax.sqrMagnitude)); Vector3 inw = eP + ax * tt - w; float len = inw.magnitude;
                    if (len > 1e-4f) { inw /= len; for (float sg = 0.002f; sg <= Mathf.Min(0.016f, len * 0.5f); sg += 0.002f) if (ConformSD(w + inw * sg, out _) >= 0.0005f) { dw = inw * sg; break; } }
                }
                if (move && g < 6 && otherHand != null)
                {   // never squash a support-hand vertex into the firing hand
                    Vector3 pt = confD.MultiplyPoint3x4(w + dw); float dH = 1f; if (otherHand.NearC(pt, 0.03f)) { if (!otherHand.SignedNear(pt, out dH)) otherHand.Signed(pt, out dH, out _, 2); } if (dH < 0.002f) { dw = Vector3.zero; move = false; }
                }
                if (g == 6)
                {   // the sleeve against the chest: push the vertex out along the body proxy's gradient to 2 mm clear
                    var bparts = confBparts; Vector3 p = confD.MultiplyPoint3x4(w + dw); float db = BodyDist(bparts, Rel(p), out _);
                    if (db < 0.001f && db > -0.04f)
                    {
                        const float e = 0.003f; Vector3 gr = new Vector3(BodyDist(bparts, Rel(p + Vector3.right * e), out _) - BodyDist(bparts, Rel(p - Vector3.right * e), out _), BodyDist(bparts, Rel(p + Vector3.up * e), out _) - BodyDist(bparts, Rel(p - Vector3.up * e), out _), BodyDist(bparts, Rel(p + Vector3.forward * e), out _) - BodyDist(bparts, Rel(p - Vector3.forward * e), out _));
                        if (gr.sqrMagnitude > 1e-12f) { dw += confDI.MultiplyVector(gr.normalized) * (0.002f - db); move = true; }
                    }
                }
                cDisp[i] = move ? dw : Vector3.zero; cOrg[i] = w; cMv[i] = move;
            }
        }
        // Smooth the displacement field over the mesh (palm, fingers, thumb), so the skin stays one continuous surface instead of tearing into shards, then push out anything that went back into the metal.
        if (g0 == 0) System.Array.Copy(cDisp, cDisp0, cDisp.Length); else foreach (int i in sk.byGroup[6]) cDisp0[i] = cDisp[i];
        var nb = h == hR ? (nbR ?? (nbR = BuildNeighbours(h))) : (nbL ?? (nbL = BuildNeighbours(h)));
        for (int it = 0; g0 == 0 && it < ConformSmoothIters; it++)
        {
            for (int g = 0; g < 6; g++) foreach (int i in sk.byGroup[g])
            {
                Vector3 sum = Vector3.zero; var l = nb[i]; for (int q = 0; q < l.Count; q++) sum += cDisp[l[q]];
                cDisp2[i] = Vector3.Lerp(cDisp[i], l.Count > 0 ? sum / l.Count : cDisp[i], ConformSmooth);
            }
            for (int g = 0; g < 6; g++) foreach (int i in sk.byGroup[g]) cDisp[i] = cDisp2[i];
        }
        for (int g = g0; g < 7; g++) { var l3 = sk.byGroup[g]; for (int li = 0; li < l3.Count; li++)
        {
            if ((li & 31) == 31 && ConfOver()) yield return null;
            int i = l3[li]; conformAll = g == 6; Vector3 w = cOrg[i], dw = cDisp[i]; cMv[i] = dw.sqrMagnitude > 1e-10f;
            float d2 = ConformSD(w + dw, out Vector3 n2);
            if (d2 < ConformLift - 0.0002f)
            {   // went back into the metal: push out along the normal there (only if that really helps), else fall back to this vertex's own unsmoothed move
                Vector3 dwA = dw + n2.normalized * (ConformLift - d2), dwB = dw - n2.normalized * (ConformLift - d2);
                float dA = ConformSD(w + dwA, out _), dB = ConformSD(w + dwB, out _), d0 = ConformSD(w + cDisp0[i], out _);
                if (dA > d2 && dA >= dB) { cDisp[i] = dwA; d2 = dA; } else if (dB > d2) { cDisp[i] = dwB; d2 = dB; }
                if (d2 < ConformLift - 0.0002f && d0 > d2) { cDisp[i] = cDisp0[i]; d2 = d0; }
                cMv[i] = true;
            }
            if (g < 6 && otherHand != null && cMv[i]) { float dH = 1f; Vector3 pt = confD.MultiplyPoint3x4(w + cDisp[i]); if (otherHand.NearC(pt, 0.03f)) { if (!otherHand.SignedNear(pt, out dH)) otherHand.Signed(pt, out dH, out _, 2); } if (dH < 0.002f) { cDisp[i] = Vector3.zero; cMv[i] = false; } }
        } }
        // no vertex of the palm, fingers or thumb may be thrown further than this: a vertex inside a thin shell can be pushed out the far side, which stretches the skin into a needle
        for (int g = g0; g < 6; g++) foreach (int i in sk.byGroup[g]) { float mg = cDisp[i].magnitude, mx = (h == hL && (g == 0 || g == 5)) ? ConformSoftMove : ConformMaxMove; if (mg > mx) cDisp[i] *= mx / mg; }
        // last look (2026-11-13): smoothing and the cap above can leave a vertex a few tenths of a millimetre inside; lift those just clear (the scan counts anything deeper than 0.2 mm)
        if (g0 == 0) { conformAll = false; for (int g = 0; g < 6; g++) { var l4 = sk.byGroup[g]; for (int li = 0; li < l4.Count; li++) { if ((li & 63) == 63 && ConfOver()) { yield return null; conformAll = false; } int i = l4[li]; float d4 = ConformSD(cOrg[i] + cDisp[i], out Vector3 n4); if (d4 < 0.0003f && d4 > -0.003f) { cDisp[i] += n4 * (0.0005f - d4); cMv[i] = true; } } } }
        for (int g = g0; g < 7; g++)
        {
            var list = sk.byGroup[g];
            for (int li = 0; li < list.Count; li++)
            {
                int i = list[li], o = 4 * i; Vector3 w = cOrg[i], dw = cDisp[i];
                if (cMv[i])
                {
                    Vector3 dv = Vector3.zero;
                    for (int k = 0; k < 4; k++) { float wt = sk.fw[o + k]; if (wt > 0f) dv += conformInv[sk.fb[o + k]].MultiplyVector(dw) * wt; }
                    for (int it = 0; it < 3; it++)
                    {   // vertices skinned to bones that turn differently (the thumb base) do not move by exactly dw with this one inverse-bone average: measure where it really lands and correct
                        Vector3 got = Vector3.zero, nvv = h.baseV[i] + dv; for (int k = 0; k < 4; k++) { float wt = sk.fw[o + k]; if (wt > 0f) got += M[sk.fb[o + k]].MultiplyPoint3x4(h.bpx[sk.fb[o + k]].MultiplyPoint3x4(nvv)) * wt; }
                        Vector3 err = (w + dw) - got; if (err.sqrMagnitude < 1e-8f) break;
                        for (int k = 0; k < 4; k++) { float wt = sk.fw[o + k]; if (wt > 0f) dv += conformInv[sk.fb[o + k]].MultiplyVector(err) * wt; }
                    }
                    Vector3 nv = h.baseV[i] + dv; cur[i] = nv;
                    for (int k = 0; k < 4; k++) fp[o + k] = h.bpx[sk.fb[o + k]].MultiplyPoint3x4(nv);
                    h.moved[i] = true; changed = true;
                }
                else if (h.moved[i]) { cur[i] = h.baseV[i]; for (int k = 0; k < 4; k++) fp[o + k] = fp0[o + k]; h.moved[i] = false; changed = true; }
            }
        }
        if (changed || !h.conformed) { h.mesh.vertices = cur; h.mesh.RecalculateNormals(); }
        h.conformed = true; if (h.ckey == null) h.ckey = new float[39];
        if (g0 == 0) { System.Array.Copy(job.key, h.ckey, 39); if (h == hR) otherHandDirty = true; SaveConfCache(h); } else System.Array.Copy(job.key, 23, h.ckey, 23, 9);
    }
    public static int[] ConfWhy = new int[52]; public static float[] ConfWhyD = new float[52];   // which key entry changed first (0-25 right hand, 26-51 left) and by how much at most
    GunSurface otherHandSurf; bool otherHandDirty = true;
    public static int NConfR, NConfL, NConfArm; public static double MsConf, MsConfOther;   // cost counters: full passes per hand, arm-only passes, total ms
}
