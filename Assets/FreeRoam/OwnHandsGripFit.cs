using System.Collections.Generic;
using UnityEngine;

// Direct fit of the firing hand onto the SAR-21 grip post (tuning tool, called from the editor scripts: OwnHands.GripFit).
// The grip post is described analytically (a stack of chamfered rectangles measured from the CAD, gun space), so "inside" and "distance" are exact there, which the triangle test of the thin CAD shells is not.
// Pattern search over the wrist position, the hand orientation, the curl of the middle / ring / little fingers and the thumb. Cost: nothing inside the post or the other gun parts, the palm and every finger
// segment resting on the post (nearest point and the nearest quarter of the skin), fingertips round on the left face, fingers side by side without crossing or gaps.
public partial class OwnHands
{
    // station: y, zBack, zFront (mm, gun space); half width 16 mm, corner chamfer 6 mm
    static readonly float[][] PostSt = { new[] { -15f, -87f, -41f }, new[] { -30f, -97f, -47f }, new[] { -45f, -101f, -55f }, new[] { -60f, -106f, -63f }, new[] { -75f, -109f, -68f }, new[] { -90f, -108f, -70f }, new[] { -105f, -95f, -70f } };
    public static float PostSD(Vector3 g)
    {
        float y = g.y * 1000f, x = g.x * 1000f, z = g.z * 1000f; int n = PostSt.Length; float zb, zf;
        if (y >= PostSt[0][0]) { zb = PostSt[0][1]; zf = PostSt[0][2]; }
        else if (y <= PostSt[n - 1][0]) { zb = PostSt[n - 1][1]; zf = PostSt[n - 1][2]; }
        else { int k = 0; while (k + 2 < n && y < PostSt[k + 1][0]) k++; float t = (y - PostSt[k][0]) / (PostSt[k + 1][0] - PostSt[k][0]); zb = Mathf.Lerp(PostSt[k][1], PostSt[k + 1][1], t); zf = Mathf.Lerp(PostSt[k][2], PostSt[k + 1][2], t); }
        float qx = Mathf.Abs(x) - 16f, qz = Mathf.Abs(z - 0.5f * (zb + zf)) - 0.5f * (zf - zb);
        float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qz, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qz), 0f);
        d = Mathf.Max(d, (qx + qz + 9f) * 0.7071f);   // corner cut measured on the CAD: 9 mm (front and rear faces are only 14-16 mm wide)
        float below = PostSt[n - 1][0] - y; if (below > 0f) d = d > 0f ? Mathf.Sqrt(d * d + below * below) : Mathf.Max(d, below);
        float above = y + 12f; if (above > 0f) d = d > 0f ? Mathf.Sqrt(d * d + above * above) : Mathf.Max(d, above);   // the post ends in the receiver; above it the real surface test takes over
        return d * 0.001f;
    }

    // the handguard (gun space, mm): the same bulb section from z = 95 mm forward; a convex lower bulb plus the narrow upper wall
    static readonly Vector2[] GuardPoly = { new Vector2(12f, -11f), new Vector2(26f, -3f), new Vector2(31f, 8f), new Vector2(27f, 20f), new Vector2(17f, 31f), new Vector2(-17f, 31f), new Vector2(-27f, 20f), new Vector2(-31f, 8f), new Vector2(-26f, -3f), new Vector2(-12f, -11f) };
    // the trigger and its housing hanging into the guard window ahead of the grip post (measured from the CAD): 22 mm wide, z -40..-11, bottom tip at y -25 (2 mm margin)
    public static float TrigSD(Vector3 g)
    {
        float bx = Mathf.Abs(g.x * 1000f) - 11f, by = Mathf.Abs(g.y * 1000f + 8.5f) - 18.5f, bz = Mathf.Abs(g.z * 1000f + 25.5f) - 14.5f;
        return (new Vector3(Mathf.Max(bx, 0f), Mathf.Max(by, 0f), Mathf.Max(bz, 0f)).magnitude + Mathf.Min(Mathf.Max(bx, Mathf.Max(by, bz)), 0f)) * 0.001f;
    }
    public static float GuardSD(Vector3 g)
    {
        Vector2 q = new Vector2(g.x * 1000f, g.y * 1000f); float d = -1e9f; int n = GuardPoly.Length;
        for (int i = 0; i < n; i++) { Vector2 a = GuardPoly[i], b = GuardPoly[(i + 1) % n], e = (b - a).normalized; Vector2 nr = new Vector2(e.y, -e.x); float di = Vector2.Dot(q - a, nr); if (di > d) d = di; }
        float bx = Mathf.Abs(q.x) - 16f, by = Mathf.Abs(q.y - 50f) - 20f; float d2 = new Vector2(Mathf.Max(bx, 0f), Mathf.Max(by, 0f)).magnitude + Mathf.Min(Mathf.Max(bx, by), 0f);
        d = Mathf.Min(d, d2); float back = 95f - g.z * 1000f; if (back > 0f) d = d > 0f ? Mathf.Sqrt(d * d + back * back) : Mathf.Max(d, back);
        return d * 0.001f;
    }
    // the magazine (offsets from its pivot, gun axes, mm): 24 wide, 72 deep, leaning forward going down; exposed below the stock
    public static float MagSD(Vector3 q)
    {
        float x = q.x * 1000f, y = q.y * 1000f, z = q.z * 1000f; float zc = -11.5f + (-20f - y) * 0.18f;
        float qx = Mathf.Abs(x) - 12f, qy = Mathf.Abs(y + 67f) - 87f, qz = Mathf.Abs(z - zc) - 36f;
        float d = new Vector3(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f), Mathf.Max(qz, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, Mathf.Max(qy, qz)), 0f);
        return d * 0.001f;
    }
    static float CapsuleSD(Vector3 p, Vector3 a, Vector3 b, float r) { Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-9f, ab.sqrMagnitude)); return (p - (a + ab * t)).magnitude - r; }
    Vector3 gfAnchorG, gfArmA, gfArmB, gfPalmR;
    int gfMode;   // 0 = firing hand on the grip post, 1 = support hand on the handguard
    Vector3[] gfG; float[] gfD; int[] gfSeg; List<int>[] gfSegV; List<int> gfReal;
    public static float GfWristR = 0f; public static float GfTipOn = 20f; static readonly int[] TipBones = { 6, 9, 12, 14 };
    public static bool GfRealSeg;   // judge every segment of the three gripping fingers on the real mesh too (the box model of the post is fatter than the real grip at its front: the proximal segments sat 5-7 mm off it)
    float[] gfRealD;   // real-mesh distance (mm) of the sampled vertices, -1 = not sampled
    public static string GripFitLog = "";
    public static float GfPen = 100f, GfReal = 30f, GfTouch = 20f, GfQuarter = 3f, GfTip = 2f, GfSide = 5f, GfIndex = 3f, GfPalmSoft = 5f, GfThumbQ = 0.5f, GfPalmQ = 0.3f, GfCupMax = 14f, GfWrist = 3f, GfNat = 0.3f, GfDy = 0.002f, GfYaw = 30f, GfPitch = 2f, GfRoll = 15f;

    // p: 0-2 wrist (gun space, m), 3-5 rotation (deg) about gun x, y, z applied to the authored orientation, 6-17 mcp/pip/dip/fy of middle, ring, little, 18-21 thumb
    float GfCost(Hand h, float[] p, Vector3 f0, Vector3 d0, GripPose gp, System.Text.StringBuilder sb)
    {
        Quaternion q = Quaternion.Euler(p[3], p[4], p[5]); Vector3 f = q * f0, d = q * d0;
        PlaceHand(h, gfMode == 0 ? 1f : -1f, gfMode == 0 ? ShoulderR : ShoulderL, basePiv.TransformPoint((gfMode == 2 ? gfAnchorG : Vector3.zero) + new Vector3(p[0], p[1], p[2])), basePiv.TransformDirection(f).normalized, basePiv.TransformDirection(d).normalized);
        h.mcp[0] = p[22]; h.pip[0] = gfMode == 0 ? gp.pip[0] : p[24]; h.dip[0] = gfMode == 0 ? gp.dip[0] : p[25]; h.fy[0] = p[23];
        for (int i = 1; i < 4; i++) { int o = 6 + 4 * (i - 1); h.mcp[i] = p[o]; h.pip[i] = p[o + 1]; h.dip[i] = p[o + 2]; h.fy[i] = p[o + 3]; }
        h.t0 = p[18]; h.t1 = p[19]; h.t2 = p[20]; h.t3 = p[21]; h.cup = p[26]; h.Apply(); UpdateM(h);
        var s = h.skin; int nV = s.fw.Length / 4; Matrix4x4 w2g = basePiv.worldToLocalMatrix;
        float cost = 0f, pen = 0f, worst = 0f;
        float wristDeg = Vector3.Angle(h.palm.forward, (h.palm.position - h.palm.forward * 0.05f) - h.fA.position); if (gfMode != 0) { float ex = Mathf.Max(0f, wristDeg - 35f); cost += GfWrist * ex * ex; } else if (GfWristR > 0f) { float ex = Mathf.Max(0f, wristDeg - 40f); cost += GfWristR * ex * ex; }   /* firing hand: only used when the fit is run at full aim, where the forearm comes up steeply under the rifle */
        for (int g = 0; g < 6; g++) foreach (int i in s.byGroup[g])
        {
            int o = 4 * i; Vector3 w = Vector3.zero; for (int k = 0; k < 4; k++) { float wt = s.fw[o + k]; if (wt > 0f) w += s.M[s.fb[o + k]].MultiplyPoint3x4(s.fp0[o + k]) * wt; }
            Vector3 gp3 = w2g.MultiplyPoint3x4(w); gfG[i] = gp3; float sd = (gfMode == 0 ? Mathf.Min(PostSD(gp3), TrigSD(gp3)) : gfMode == 1 ? GuardSD(gp3) : MagSD(gp3 - gfAnchorG)) * 1000f;
            if (gfMode == 2) { float o2 = Mathf.Min(PostSD(gp3), Mathf.Min(CapsuleSD(gp3, gfArmA, gfArmB, 0.038f), (gp3 - gfPalmR).magnitude - 0.045f)) * 1000f; if (o2 < 0f) { pen += o2 * o2; if (-o2 > worst) worst = -o2; } float st2 = (gp3.y - 0.010f) * -1000f; if (st2 < 0f && Mathf.Abs(gp3.x) < 0.02f) { pen += st2 * st2; } } gfD[i] = sd;
            float sp = g == 0 ? sd + (gfMode == 0 ? GfPalmSoft : 1f) : sd; if (sp < 0f) { pen += sp * sp; if (-sp > worst) worst = -sp; }
        }
        cost += GfPen * pen;
        if (gfRealD == null || gfRealD.Length != gfD.Length) gfRealD = new float[gfD.Length]; for (int i = 0; i < gfRealD.Length; i++) gfRealD[i] = -1f;
        float real = 0f, worstR = 0f;
        if (gfMode != 1) foreach (int i in gfReal)   /* the magazine hold is tested against the real rifle too (the stock behind and above the magazine) */
        {
            Vector3 w = basePiv.TransformPoint(gfG[i]); float dd; gfRealD[i] = 10f; if (!surf.Near(w, 0.01f)) continue; if (!surf.SignedNear(w, out dd)) continue; dd *= 1000f; gfRealD[i] = Mathf.Max(dd, 0f);
            if (dd < 0f) { float dc = Mathf.Max(dd, -6f); real += dc * dc; if (-dd > worstR) worstR = -dd; }
            if (dd < gfD[i] && dd >= 0f) gfD[i] = dd;   // resting on another gun part (the receiver, the guard) counts as contact too
        }
        cost += GfReal * real;
        // contact per segment: 0 palm, 1-3 index, 4-6 middle, 7-9 ring, 10-12 little, 13-14 thumb
        var tmp = new List<float>(256);
        for (int b = 0; b < 15; b++)
        {
            if (gfMode == 0 && b >= 1 && b <= 3) continue; var l = gfSegV[b]; if (l.Count == 0) continue; tmp.Clear(); float mn = 1e9f;
            bool tipSeg = gfMode == 0 && (b == 6 || b == 9 || b == 12 || b == 14 || (GfRealSeg && b >= 4 && b <= 12));   /* fingertips of the firing hand are judged on the real mesh only, as the scan does: the box model of the post said 'touching' while the real tips were 5-7 mm off after the hand was turned round the post */
            foreach (int i in l) { float v = Mathf.Max(gfD[i], 0f); if (tipSeg) { if (gfRealD[i] < 0f) continue; v = gfRealD[i]; } tmp.Add(v); if (v < mn) mn = v; }
            if (tmp.Count == 0) continue;
            tmp.Sort(); float q25 = tmp[tmp.Count / 4];
            float wq = b == 0 ? GfPalmQ : (b >= 13 ? GfThumbQ : 1f);
            cost += GfTouch * Mathf.Max(0f, mn - 0.5f) * Mathf.Max(0f, mn - 0.5f) + GfQuarter * wq * Mathf.Max(0f, q25 - 3f) * Mathf.Max(0f, q25 - 3f);
            if (sb != null) sb.Append(" s" + b + ":" + mn.ToString("F1") + "/" + q25.ToString("F1"));
        }
        // fingertips round on the left face (x < -16 mm side), and the fingers side by side
        if (gfMode == 0 && GfTipOn > 0f) foreach (int tb in TipBones)
        {   // the pad at the end of each gripping finger must be on the metal: the same vertices and the same distance the scan's "tip ... NOT ON GUN" line uses
            var tl = h.skin.byTip[tb]; if (tl == null || tl.Count == 0) continue; float tmn = 1e9f;
            for (int j = 0; j < tl.Count; j++) { float td = SD(basePiv.TransformPoint(gfG[tl[j]])) * 1000f; if (td < tmn) tmn = td; }
            float tex = Mathf.Max(0f, tmn - 0.8f); cost += GfTipOn * tex * tex; if (sb != null) sb.Append(" t" + tb + ":" + tmn.ToString("F1"));
        }
        Vector3[] cen = new Vector3[15]; for (int b = 0; b < 15; b++) { var l = gfSegV[b]; Vector3 c = Vector3.zero; foreach (int i in l) c += gfG[i]; cen[b] = l.Count > 0 ? c / l.Count : c; }
        if (gfMode == 0) { float e = (cen[3] - new Vector3(0.022f, -0.012f, 0.047f)).magnitude * 1000f, e1 = (cen[1] - new Vector3(0.024f, -0.014f, -0.012f)).magnitude * 1000f; cost += GfIndex * (e * e + e1 * e1); }   // the index stays where it was authored: straight along the guard
        if (gfMode == 0) for (int fi = 1; fi < 4; fi++) { float x = cen[3 * fi + 3].x * 1000f; cost += GfTip * Mathf.Max(0f, x + 14f) * Mathf.Max(0f, x + 14f) * 0.05f; }
        for (int fi = 0; fi < 3; fi++) for (int sg = 0; sg < 3; sg++)
        {
            if (gfMode == 0 && fi == 0 && sg > 0) continue; float dist = (cen[3 * fi + 1 + sg] - cen[3 * fi + 4 + sg]).magnitude * 1000f;
            cost += GfSide * (Mathf.Max(0f, 16f - dist) * Mathf.Max(0f, 16f - dist) + 0.3f * Mathf.Max(0f, dist - 20f) * Mathf.Max(0f, dist - 20f));
        }
        { float dist = Mathf.Min((cen[14] - cen[6]).magnitude, (cen[14] - cen[5]).magnitude) * 1000f; cost += GfSide * Mathf.Max(0f, 17f - dist) * Mathf.Max(0f, 17f - dist); }   // the thumb tip beside, not through, the middle finger
        // natural curl: the end joint follows the middle joint, neighbours curl alike
        for (int i = 1; i < 4; i++) { int o = 6 + 4 * (i - 1); float e = p[o + 2] - 0.55f * p[o + 1]; cost += GfNat * e * e; if (i < 3) { float e2 = p[o] - p[o + 4]; cost += 0.004f * e2 * e2; } }
        if (gfMode == 2) { for (int fi = 0; fi < 4; fi++) { float x = (cen[3 * fi + 3].x - gfAnchorG.x) * 1000f; cost += GfTip * 0.05f * Mathf.Max(0f, 14f - x) * Mathf.Max(0f, 14f - x); } float tx2 = (cen[14].x - gfAnchorG.x) * 1000f; cost += GfTip * 0.05f * Mathf.Max(0f, tx2 + 14f) * Mathf.Max(0f, tx2 + 14f); }   // fingertips on the right face, thumb on the left
        if (gfMode == 1) { float tx = cen[14].x * 1000f, ty = cen[14].y * 1000f; cost += GfTip * 0.05f * (Mathf.Max(0f, tx + 30f) * Mathf.Max(0f, tx + 30f) + Mathf.Max(0f, 5f - ty) * Mathf.Max(0f, 5f - ty)); }   // the support thumb lies up the left side of the handguard, not under it
        if (gfMode != 0) { float e = p[25] - 0.55f * p[24]; cost += GfNat * e * e; float e2 = p[22] - p[6]; cost += 0.004f * e2 * e2; }
        if (sb != null) sb.Append(" wrist " + wristDeg.ToString("F0"));
        if (sb != null) sb.Append(" | post pen " + worst.ToString("F1") + " real pen " + worstR.ToString("F1") + " tipx " + (cen[6].x * 1000f).ToString("F0") + "/" + (cen[9].x * 1000f).ToString("F0") + "/" + (cen[12].x * 1000f).ToString("F0"));
        return cost;
    }

    // runs the search from the current authored right grip; returns the fitted values (and leaves them in gpR so a scan shows them). iters: sweeps over all parameters.
    public string GripFit(int iters, bool movePalm, int mode = 0)
    {
        gfMode = mode; var h = mode == 0 ? hR : hL; var gp = mode == 0 ? gpR : mode == 1 ? gpL : gpMag;
        if (mode == 2) { gfAnchorG = basePiv.InverseTransformPoint(av.SarMagT.position); gfArmA = basePiv.InverseTransformPoint(hR.fA.position); gfArmB = basePiv.InverseTransformPoint(hR.palm.position - hR.palm.forward * 0.05f); gfPalmR = basePiv.InverseTransformPoint(hR.palm.position); } if (gp.th.Length < 4) gp.th = new[] { gp.th[0], gp.th[1], gp.th[2], 0f }; testSurfs = allSurfs(); var s = h.skin; int nV = s.fw.Length / 4;
        gfG = new Vector3[nV]; gfD = new float[nV]; gfSegV = new List<int>[15]; for (int b = 0; b < 15; b++) gfSegV[b] = new List<int>(); gfReal = new List<int>();
        for (int g = 0; g < 6; g++) { int c = 0; foreach (int i in s.byGroup[g]) { int o = 4 * i, bb = 0; float bw = -1f; for (int k = 0; k < 4; k++) if (s.fw[o + k] > bw) { bw = s.fw[o + k]; bb = s.fb[o + k]; } if (bb < 15) gfSegV[bb].Add(i); if (g != 1 && (c++ % 3) == 0) gfReal.Add(i); } }
        float[] p = new float[27], lo = new float[27], hi = new float[27], st = new float[27];
        if (gp.th.Length < 5) gp.th = new[] { gp.th[0], gp.th[1], gp.th[2], gp.th.Length > 3 ? gp.th[3] : 0f, 0f };
        p[26] = gp.th[4]; lo[26] = 0f; hi[26] = mode == 0 ? 0f : GfCupMax; st[26] = 3f;   // palm cupping, support hand only
        p[0] = gp.wrist.x; p[1] = gp.wrist.y; p[2] = gp.wrist.z;
        for (int k = 0; k < 3; k++) { lo[k] = p[k] - (movePalm ? 0.03f : 0f); hi[k] = p[k] + (movePalm ? 0.03f : 0f); st[k] = 0.004f; float lim = k == 0 ? GfPitch : (k == 1 ? GfYaw : GfRoll); lo[3 + k] = movePalm ? -lim : 0f; hi[3 + k] = movePalm ? lim : 0f; st[3 + k] = 4f; }
        if (movePalm) { lo[1] = p[1] - GfDy; hi[1] = p[1] + GfDy; }
        p[22] = gp.mcp[0]; lo[22] = -30f; hi[22] = 30f; st[22] = 4f; p[23] = gp.fy[0]; lo[23] = p[23] - 40f; hi[23] = p[23] + 40f; st[23] = 4f;
        if (mode != 0) { lo[22] = 0f; hi[22] = 90f; st[22] = 8f; lo[23] = p[23] - 8f; hi[23] = p[23] + 8f; p[24] = gp.pip[0]; lo[24] = 0f; hi[24] = 105f; st[24] = 8f; p[25] = gp.dip[0]; lo[25] = 0f; hi[25] = 70f; st[25] = 8f; if (movePalm) { for (int k = 0; k < 3; k++) { lo[k] = p[k] - (mode == 2 ? 0.04f : 0.03f); hi[k] = p[k] + (mode == 2 ? 0.04f : 0.03f); lo[3 + k] = mode == 2 ? -35f : -25f; hi[3 + k] = mode == 2 ? 35f : 25f; } } }
        for (int i = 1; i < 4; i++) { int o = 6 + 4 * (i - 1); p[o] = gp.mcp[i]; p[o + 1] = gp.pip[i]; p[o + 2] = gp.dip[i]; p[o + 3] = gp.fy[i]; lo[o] = 0f; hi[o] = 90f; lo[o + 1] = 0f; hi[o + 1] = 105f; lo[o + 2] = 0f; hi[o + 2] = 70f; p[o + 3] = Mathf.Clamp(p[o + 3], -20f, 20f); lo[o + 3] = Mathf.Max(p[o + 3] - 8f, -20f); hi[o + 3] = Mathf.Min(p[o + 3] + 8f, 20f); st[o] = 8f; /* splay stays within what a finger can do (it used to drift 8 deg per run) */ st[o + 1] = 8f; st[o + 2] = 8f; st[o + 3] = 3f; }
        for (int k = 0; k < 4; k++) { p[18 + k] = gp.th[k]; lo[18 + k] = p[18 + k] - 30f; hi[18 + k] = p[18 + k] + 30f; st[18 + k] = 6f; }
        Vector3 f0 = gp.fwd, d0 = gp.dorsal; var sb = new System.Text.StringBuilder();
        float best = GfCost(h, p, f0, d0, gp, sb); sb.Append(" cost " + best.ToString("F1") + "\n"); int evals = 1;
        for (int it = 0; it < iters; it++)
        {
            bool any = false;
            for (int k = 0; k < 27; k++)
            {
                if (hi[k] <= lo[k]) continue;
                foreach (float sg in new[] { 1f, -1f })
                {
                    float old = p[k]; p[k] = Mathf.Clamp(old + sg * st[k], lo[k], hi[k]); if (p[k] == old) continue;
                    float c = GfCost(h, p, f0, d0, gp, null); evals++;
                    if (c < best - 1e-4f) { best = c; any = true; break; } else p[k] = old;
                }
            }
            if (!any) { bool small = true; for (int k = 0; k < 27; k++) { st[k] *= 0.5f; if (st[k] > (k < 3 ? 0.0003f : 0.4f)) small = false; } if (small) break; }
        }
        GfCost(h, p, f0, d0, gp, sb); sb.Append(" cost " + best.ToString("F1") + " evals " + evals + "\n");
        Quaternion q = Quaternion.Euler(p[3], p[4], p[5]); Vector3 f = (q * f0).normalized, d = (q * d0).normalized;
        gp.wrist = new Vector3(p[0], p[1], p[2]); gp.fwd = f; gp.dorsal = d;
        for (int i = 1; i < 4; i++) { int o = 6 + 4 * (i - 1); gp.mcp[i] = p[o]; gp.pip[i] = p[o + 1]; gp.dip[i] = p[o + 2]; gp.fy[i] = p[o + 3]; }
        for (int k = 0; k < 4; k++) gp.th[k] = p[18 + k]; gp.th[4] = p[26];
        gp.mcp[0] = p[22]; gp.fy[0] = p[23]; if (mode != 0) { gp.pip[0] = p[24]; gp.dip[0] = p[25]; }
        sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, "FIT wr {0:F4} {1:F4} {2:F4} fwd {3:F4} {4:F4} {5:F4} dorsal {6:F4} {7:F4} {8:F4} mcp {9:F0} {10:F0} {11:F0} {12:F0} pip {13:F0} {14:F0} {15:F0} {16:F0} dip {17:F0} {18:F0} {19:F0} {20:F0} fy {21:F0} {22:F0} {23:F0} {24:F0} th {25:F0} {26:F0} {27:F0} {28:F0} cup {29:F1}",
            p[0], p[1], p[2], f.x, f.y, f.z, d.x, d.y, d.z, gp.mcp[0], gp.mcp[1], gp.mcp[2], gp.mcp[3], gp.pip[0], gp.pip[1], gp.pip[2], gp.pip[3], gp.dip[0], gp.dip[1], gp.dip[2], gp.dip[3], gp.fy[0], gp.fy[1], gp.fy[2], gp.fy[3], gp.th[0], gp.th[1], gp.th[2], gp.th[3], gp.th[4]));
        GripFitLog = sb.ToString(); return GripFitLog;
    }
    public string GfDump()
    {
        var h = gfMode == 0 ? hR : hL; var sb = new System.Text.StringBuilder(); System.Func<Vector3, string> G = w => { var g = (basePiv.InverseTransformPoint(w) - (gfMode == 2 ? gfAnchorG : Vector3.zero)) * 1000f; return "(" + g.x.ToString("F0") + "," + g.y.ToString("F0") + "," + g.z.ToString("F0") + ")"; };
        sb.Append("palm " + G(h.palm.position) + " wristFA " + G(h.fA.position) + " ; ");
        for (int i = 0; i < 4; i++) sb.Append("f" + i + " mcp " + G(h.f1[i].position) + " pip " + G(h.f2[i].position) + " dip " + G(h.f3[i].position) + " tipcen " + (gfSegV != null ? G(basePiv.TransformPoint(Cen(3 * i + 3))) : "") + " ; ");
        sb.Append("thumb " + G(h.thumb.position) + " " + G(h.thumb2.position) + " ; ");
        // palm skin nearest the post
        float mn = 1e9f; Vector3 at = Vector3.zero; foreach (int i in gfSegV[0]) if (gfD[i] < mn) { mn = gfD[i]; at = gfG[i]; }
        sb.Append("palm nearest " + mn.ToString("F1") + " at " + (at * 1000f).ToString("F0"));
        var idx = new List<int>(); for (int g = 0; g < 6; g++) foreach (int i in h.skin.byGroup[g]) if (gfD[i] < -1f) idx.Add(i); idx.Sort((a, b) => gfD[a].CompareTo(gfD[b]));
        sb.Append(" ; inside>1mm " + idx.Count + ":"); for (int k = 0; k < Mathf.Min(8, idx.Count); k++) { int i = idx[k], o = 4 * i; sb.Append(" v" + i + " " + gfD[i].ToString("F1") + " " + (gfG[i] * 1000f).ToString("F0") + " b" + h.skin.fb[o] + ":" + h.skin.fw[o].ToString("F1") + "/" + h.skin.fb[o + 1] + ":" + h.skin.fw[o + 1].ToString("F1")); }
        var cnt = new int[15]; foreach (int i in idx) { int o = 4 * i, bb = 0; float bw = -1f; for (int k = 0; k < 4; k++) if (h.skin.fw[o + k] > bw) { bw = h.skin.fw[o + k]; bb = h.skin.fb[o + k]; } if (bb < 15) cnt[bb]++; }
        sb.Append(" ; per segment:"); for (int b = 0; b < 15; b++) if (cnt[b] > 0) sb.Append(" s" + b + "=" + cnt[b]);
        return sb.ToString();
    }
    Vector3 Cen(int b) { Vector3 c = Vector3.zero; foreach (int i in gfSegV[b]) c += gfG[i]; return gfSegV[b].Count > 0 ? c / gfSegV[b].Count : c; }
    // set a hold from a "FIT ..." line printed by GripFit (which: R, L, M magazine, C charging handle)
    public string ApplyFit(string which, string line)
    {
        var gp = which == "R" ? gpR : which == "L" ? gpL : which == "M" ? gpMag : gpCharge; var t = line.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries); var ci = System.Globalization.CultureInfo.InvariantCulture;
        System.Func<string, int, float[]> F = (key, n) => { int i = System.Array.IndexOf(t, key); var r = new float[n]; for (int k = 0; k < n; k++) r[k] = float.Parse(t[i + 1 + k], ci); return r; };
        var w = F("wr", 3); var f = F("fwd", 3); var d = F("dorsal", 3); gp.wrist = new Vector3(w[0], w[1], w[2]); gp.fwd = new Vector3(f[0], f[1], f[2]).normalized; gp.dorsal = new Vector3(d[0], d[1], d[2]).normalized;
        gp.mcp = F("mcp", 4); gp.pip = F("pip", 4); gp.dip = F("dip", 4); gp.fy = F("fy", 4); gp.th = F("th", 4); if (System.Array.IndexOf(t, "cup") >= 0) gp.th = new[] { gp.th[0], gp.th[1], gp.th[2], gp.th[3], F("cup", 1)[0] }; return "applied " + which;
    }
    // write the four holds as they are now to the cache file (the same file the solver writes)
    public string SaveHolds()
    {
#if UNITY_EDITOR
        int sig = PoseSig(SarHold.Firing()) + 7919 * SolverVersion;
        System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "Resources", "SarHoldRefined.json"), JsonUtility.ToJson(new RefinedFile { tri = surf.TriCount, sig = sig, r = Pack(gpR), l = Pack(gpL), mag = Pack(gpMag), charge = Pack(gpCharge) }));
        UnityEditor.AssetDatabase.Refresh();   // otherwise the next play session loads the stale imported copy and writes it back over this one
        return "saved sig " + sig;
#else
        return "editor only";
#endif
    }
}
