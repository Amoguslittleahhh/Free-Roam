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
    public static bool GfThumbReal;   // judge the thumb on the real mesh (both hands): the box models said 'touching' while most of the thumb floated 10-15 mm off the grip / the handguard wall
    public static int GfFree;   // which values the search may change: 0 all, 1 the thumb only
    public static float GfThumbRange = 30f;
    bool[] gfIsPalm, gfIsThumb;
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
        if (gfMode != 1 || GfThumbReal) foreach (int i in gfReal)   /* the magazine hold is tested against the real rifle too (the stock behind and above the magazine) */
        {
            Vector3 w = basePiv.TransformPoint(gfG[i]); float dd; gfRealD[i] = 10f; if (gfMode == 1 && !gfIsThumb[i]) { gfRealD[i] = -1f; continue; } if (GfThumbReal && gfIsThumb[i]) { gfRealD[i] = 25f; if (!surf.Near(w, 0.027f)) continue; if (!surf.SignedNear(w, out dd) && !surf.Signed(w, out dd, out _, 2)) continue; } else { if (!surf.Near(w, 0.01f)) continue; if (!surf.SignedNear(w, out dd)) continue; } dd *= 1000f; gfRealD[i] = Mathf.Max(dd, 0f); if (gfIsPalm[i] && gfMode == 0) dd += GfPalmSoft;
            if (dd < 0f) { float dc = Mathf.Max(dd, -6f); real += dc * dc; if (-dd > worstR) worstR = -dd; }
            if (dd < gfD[i] && dd >= 0f) gfD[i] = dd;   // resting on another gun part (the receiver, the guard) counts as contact too
        }
        cost += GfReal * real;
        // contact per segment: 0 palm, 1-3 index, 4-6 middle, 7-9 ring, 10-12 little, 13-14 thumb
        var tmp = new List<float>(256);
        for (int b = 0; b < 15; b++)
        {
            if (gfMode == 0 && b >= 1 && b <= 3) continue; var l = gfSegV[b]; if (l.Count == 0) continue; tmp.Clear(); float mn = 1e9f;
            bool tipSeg = gfMode == 0 && (b == 6 || b == 9 || b == 12 || b == 14 || (GfRealSeg && b >= 4 && b <= 12)) || (GfThumbReal && b >= 13);   /* fingertips of the firing hand are judged on the real mesh only, as the scan does: the box model of the post said 'touching' while the real tips were 5-7 mm off after the hand was turned round the post */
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
        gfG = new Vector3[nV]; gfD = new float[nV]; gfSegV = new List<int>[15]; for (int b = 0; b < 15; b++) gfSegV[b] = new List<int>(); gfReal = new List<int>(); gfIsPalm = new bool[nV]; gfIsThumb = new bool[nV]; foreach (int i in s.byGroup[0]) gfIsPalm[i] = true; foreach (int i in s.byGroup[5]) gfIsThumb[i] = true;
        for (int g = 0; g < 6; g++) { int c = 0; foreach (int i in s.byGroup[g]) { int o = 4 * i, bb = 0; float bw = -1f; for (int k = 0; k < 4; k++) if (s.fw[o + k] > bw) { bw = s.fw[o + k]; bb = s.fb[o + k]; } if (bb < 15) gfSegV[bb].Add(i); if (g != 1 && ((c++ % 3) == 0 || (GfThumbReal && g == 5))) gfReal.Add(i); } }
        float[] p = new float[27], lo = new float[27], hi = new float[27], st = new float[27];
        if (gp.th.Length < 5) gp.th = new[] { gp.th[0], gp.th[1], gp.th[2], gp.th.Length > 3 ? gp.th[3] : 0f, 0f };
        p[26] = gp.th[4]; lo[26] = 0f; hi[26] = mode == 0 ? 0f : GfCupMax; st[26] = 3f;   // palm cupping, support hand only
        p[0] = gp.wrist.x; p[1] = gp.wrist.y; p[2] = gp.wrist.z;
        for (int k = 0; k < 3; k++) { lo[k] = p[k] - (movePalm ? 0.03f : 0f); hi[k] = p[k] + (movePalm ? 0.03f : 0f); st[k] = 0.004f; float lim = k == 0 ? GfPitch : (k == 1 ? GfYaw : GfRoll); lo[3 + k] = movePalm ? -lim : 0f; hi[3 + k] = movePalm ? lim : 0f; st[3 + k] = 4f; }
        if (movePalm) { lo[1] = p[1] - GfDy; hi[1] = p[1] + GfDy; }
        p[22] = gp.mcp[0]; lo[22] = -30f; hi[22] = 30f; st[22] = 4f; p[23] = gp.fy[0]; lo[23] = p[23] - 40f; hi[23] = p[23] + 40f; st[23] = 4f;
        if (mode != 0) { lo[22] = 0f; hi[22] = 90f; st[22] = 8f; lo[23] = p[23] - 8f; hi[23] = p[23] + 8f; p[24] = gp.pip[0]; lo[24] = 0f; hi[24] = 105f; st[24] = 8f; p[25] = gp.dip[0]; lo[25] = 0f; hi[25] = 70f; st[25] = 8f; if (movePalm) { for (int k = 0; k < 3; k++) { lo[k] = p[k] - (mode == 2 ? 0.04f : 0.03f); hi[k] = p[k] + (mode == 2 ? 0.04f : 0.03f); lo[3 + k] = mode == 2 ? -35f : -25f; hi[3 + k] = mode == 2 ? 35f : 25f; } } }
        for (int i = 1; i < 4; i++) { int o = 6 + 4 * (i - 1); p[o] = gp.mcp[i]; p[o + 1] = gp.pip[i]; p[o + 2] = gp.dip[i]; p[o + 3] = gp.fy[i]; lo[o] = 0f; hi[o] = 90f; lo[o + 1] = 0f; hi[o + 1] = 105f; lo[o + 2] = 0f; hi[o + 2] = 70f; p[o + 3] = Mathf.Clamp(p[o + 3], -20f, 20f); lo[o + 3] = Mathf.Max(p[o + 3] - 8f, -20f); hi[o + 3] = Mathf.Min(p[o + 3] + 8f, 20f); st[o] = 8f; /* splay stays within what a finger can do (it used to drift 8 deg per run) */ st[o + 1] = 8f; st[o + 2] = 8f; st[o + 3] = 3f; }
        for (int k = 0; k < 4; k++) { p[18 + k] = gp.th[k]; lo[18 + k] = p[18 + k] - GfThumbRange; hi[18 + k] = p[18 + k] + GfThumbRange; st[18 + k] = 6f; }
        Vector3 f0 = gp.fwd, d0 = gp.dorsal; var sb = new System.Text.StringBuilder();
        float best = GfCost(h, p, f0, d0, gp, sb); sb.Append(" cost " + best.ToString("F1") + "\n"); int evals = 1;
        for (int it = 0; it < iters; it++)
        {
            bool any = false;
            for (int k = 0; k < 27; k++)
            {
                if (hi[k] <= lo[k]) continue; if (GfFree == 1 && (k < 18 || k > 21)) continue;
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
    // Wide search of the thumb alone (2026-11-13): random samples over a broad range of the four thumb angles (and the cupping of the support hand), then a pattern search from the best one.
    // Judged exactly as the scan's Rule 7 judges it (real mesh, per bone: nearest skin and the nearest quarter of the skin), nothing inside the gun, and the thumb clear of the hand's own fingers.
    // mode 0 firing hand, 1 support hand. Leaves the result in the hold (gpR / gpL); nothing is saved.
    public static float TsQ = 2f, TsFinger = 1f, TsNat = 0.002f;
    float TsCost(Hand h, float[] p, float[] p0, int stride, System.Text.StringBuilder sb)
    {
        h.t0 = p[0]; h.t1 = p[1]; h.t2 = p[2]; h.t3 = p[3]; h.cup = p[4]; h.Apply(); UpdateM(h); float cost = 0f; var tmp = new List<float>(256);
        // the hand's own fingers as capsules
        Vector3[] ca = new Vector3[12], cb = new Vector3[12]; float[] cr = new float[12];
        for (int i = 0; i < 4; i++) { Vector3 a = h.f1[i].position, b = h.f2[i].position, c = h.f3[i].position, e = c + (c - b).normalized * 0.022f; ca[3 * i] = a; cb[3 * i] = b; cr[3 * i] = 0.0095f; ca[3 * i + 1] = b; cb[3 * i + 1] = c; cr[3 * i + 1] = 0.0085f; ca[3 * i + 2] = c; cb[3 * i + 2] = e; cr[3 * i + 2] = 0.0078f; }
        for (int b = 13; b <= 14; b++)
        {
            var l = h.skin.byBone[b]; tmp.Clear(); float pen = 0f, fpen = 0f, worst = 0f, fworst = 0f;
            for (int j = 0; j < l.Count; j += stride)
            {
                Vector3 w = VW(h, l[j]); float d = Mathf.Min(HsSD(w) * 1000f, 30f); tmp.Add(Mathf.Max(d, 0f)); if (d < -TsSoft) { pen += (d + TsSoft) * (d + TsSoft); if (-d > worst) worst = -d; }   /* TsSoft: how far the flesh of the thumb may press in (the skin conform flattens it on the metal) */
                for (int c = 0; c < 12; c++) { float fd = CapsuleSD(w, ca[c], cb[c], cr[c]) * 1000f; if (fd < 0f) { fpen += fd * fd; if (-fd > fworst) fworst = -fd; } }
                if (gfMode == 0) { Vector3 g = basePiv.InverseTransformPoint(w); float tz = (g.z + 0.047f) * 1000f; if (tz > 0f && g.y > -0.030f && Mathf.Abs(g.x) < TsTrigX) pen += tz * tz; }   // never forward into the trigger window
            }
            if (tmp.Count == 0) continue; tmp.Sort(); float mn = tmp[0], q = tmp[tmp.Count / 4], md = tmp[tmp.Count / 2];
            cost += 200f * pen / tmp.Count * 50f + TsFinger * 200f * fpen / tmp.Count * 50f + 20f * Mathf.Max(0f, mn - 0.8f) * Mathf.Max(0f, mn - 0.8f) + (b == 13 ? TsBaseQ : 10f) * Mathf.Max(0f, q - TsQ) * Mathf.Max(0f, q - TsQ) + 0.5f * q + 0.2f * md;
            if (sb != null) sb.Append(" b" + b + " min " + mn.ToString("F1") + " q25 " + q.ToString("F1") + " med " + md.ToString("F1") + " in " + worst.ToString("F1") + " fing " + fworst.ToString("F1") + " |");
        }
        for (int k = 0; k < 5; k++) cost += TsNat * (p[k] - p0[k]) * (p[k] - p0[k]);
        { var tl = h.skin.byTip[14]; if (tl != null && tl.Count > 0) { float tmn = 1e9f; for (int j = 0; j < tl.Count; j++) { float td = HsSD(VW(h, tl[j])) * 1000f; if (td < tmn) tmn = td; } float tex = Mathf.Max(0f, Mathf.Min(tmn, 30f) - 0.8f); cost += TsPad * tex * tex; if (sb != null) sb.Append(" pad " + tmn.ToString("F1")); } }   // the pad of the thumb on the metal (the scan's 'thumb tip NOT ON GUN')
        { Vector3 pad = basePiv.InverseTransformPoint(h.thumb2.TransformPoint(new Vector3(0f, 0f, 0.040f))) * 1000f, kn = basePiv.InverseTransformPoint(h.thumb2.position) * 1000f; float ex = Mathf.Max(0f, pad.x + TsSideX), ek = Mathf.Max(0f, kn.x + TsSideX - 14f); cost += 5f * (ex * ex + ek * ek); }   // the thumb wraps to the gun's left side (both hands): its pad and its knuckle stay left of the grip / the handguard
        { float ang = Vector3.Angle(basePiv.InverseTransformDirection(h.thumb2.forward), Vector3.forward), ex = Mathf.Max(0f, ang - (gfMode == 0 ? TsFwdMax : TsFwdMax + 15f)); cost += TsFwd * ex * ex; if (sb != null) sb.Append(" thumb fwd " + ang.ToString("F0")); }   // the thumb lies forward along the gun (both hands), not across or down it
        return cost;
    }
    public string ThumbSearch(int mode, int samples, float range, int seed = 1)
    {
        gfMode = mode; var h = mode == 0 ? hR : hL; var gp = mode == 0 ? gpR : gpL; testSurfs = allSurfs();
        if (gp.th.Length < 5) gp.th = new[] { gp.th[0], gp.th[1], gp.th[2], gp.th.Length > 3 ? gp.th[3] : 0f, 0f };
        float[] p0 = (float[])gp.th.Clone(), best = (float[])p0.Clone(), lo = new float[5], hi = new float[5]; var sb = new System.Text.StringBuilder();
        for (int k = 0; k < 4; k++) { lo[k] = p0[k] - range; hi[k] = p0[k] + range; } lo[2] = Mathf.Max(lo[2], -TsBendMax); hi[2] = Mathf.Min(hi[2], TsBendMax < 900f ? -TsBendMin : TsBendMax); if (hi[2] < lo[2]) lo[2] = hi[2]; lo[4] = 0f; hi[4] = mode == 0 ? 0f : GfCupMax;
        float bc = TsCost(h, best, p0, 1, sb); sb.Append(" cost " + bc.ToString("F1") + "\n"); var rnd = new System.Random(seed); var p = new float[5];
        var top = new List<KeyValuePair<float, float[]>>();
        for (int n = 0; n < samples; n++)
        {
            for (int k = 0; k < 5; k++) p[k] = lo[k] + (float)rnd.NextDouble() * (hi[k] - lo[k]);
            float c = TsCost(h, p, p0, 3, null); if (top.Count < 6 || c < top[top.Count - 1].Key) { top.Add(new KeyValuePair<float, float[]>(c, (float[])p.Clone())); top.Sort((a, b) => a.Key.CompareTo(b.Key)); if (top.Count > 6) top.RemoveAt(6); }
        }
        top.Add(new KeyValuePair<float, float[]>(bc, (float[])p0.Clone()));
        foreach (var t in top)
        {
            var q = (float[])t.Value.Clone(); float c = TsCost(h, q, p0, 1, null); float[] st = { 8f, 8f, 8f, 8f, 3f };
            for (int it = 0; it < 60; it++)
            {
                bool any = false;
                for (int k = 0; k < 5; k++) { if (hi[k] <= lo[k]) continue; foreach (float sg in new[] { 1f, -1f }) { float old = q[k]; q[k] = Mathf.Clamp(old + sg * st[k], lo[k], hi[k]); if (q[k] == old) continue; float c2 = TsCost(h, q, p0, 1, null); if (c2 < c - 1e-4f) { c = c2; any = true; break; } q[k] = old; } }
                if (!any) { bool small = true; for (int k = 0; k < 5; k++) { st[k] *= 0.5f; if (st[k] > 0.4f) small = false; } if (small) break; }
            }
            sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, "  cand cost {0:F1} th {1:F0} {2:F0} {3:F0} {4:F0} cup {5:F1}\n", c, q[0], q[1], q[2], q[3], q[4]));
            if (c < bc) { bc = c; best = q; }
        }
        TsCost(h, best, p0, 1, sb); sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, " cost {0:F1}\nTH {1:F1} {2:F1} {3:F1} {4:F1} cup {5:F1}", bc, best[0], best[1], best[2], best[3], best[4]));
        gp.th = best; return sb.ToString();
    }
    // support thumb, travel pose: the thumb angles near its handguard hold that keep the whole thumb clear of the gun by 'want' mm with the hand still seated (run frozen at rest, skin correction off)
    public string ThumbClear(int samples, float range, float want)
    {
        var h = hL; var gp = gpL; testSurfs = allSurfs(); float[] p0 = { gp.th[0], gp.th[1], gp.th[2], gp.th[3] }, best = null; float bc = 1e9f, bclr = 0f; var rnd = new System.Random(5); var p = new float[4];
        float t0 = h.t0, t1 = h.t1, t2 = h.t2, t3 = h.t3;
        System.Func<float[], float> clr = q => { h.t0 = q[0]; h.t1 = q[1]; h.t2 = q[2]; h.t3 = q[3]; h.Apply(); UpdateM(h); float mn = 1f; for (int b = 13; b <= 14; b++) { var l = h.skin.byBone[b]; for (int j = 0; j < l.Count; j += 2) { float d = SD(VW(h, l[j])); if (d < mn) mn = d; } } return mn * 1000f; };
        for (int n = 0; n < samples; n++)
        {
            for (int k = 0; k < 4; k++) p[k] = p0[k] + ((float)rnd.NextDouble() * 2f - 1f) * range; p[2] = Mathf.Clamp(p[2], -15f, 0f);
            float c = clr(p), dist = 0f; for (int k = 0; k < 4; k++) dist += (p[k] - p0[k]) * (p[k] - p0[k]);
            float cost = 40f * Mathf.Max(0f, want - c) * Mathf.Max(0f, want - c) + dist; if (cost < bc) { bc = cost; best = (float[])p.Clone(); bclr = c; }
        }
        float c0 = clr(p0); string mid = ""; for (int i = 1; i < 4; i++) { float u = i / 4f; mid += " " + clr(new[] { Mathf.Lerp(p0[0], best[0], u), Mathf.Lerp(p0[1], best[1], u), Mathf.Lerp(p0[2], best[2], u), Mathf.Lerp(p0[3], best[3], u) }).ToString("F1"); }
        h.t0 = t0; h.t1 = t1; h.t2 = t2; h.t3 = t3; h.Apply(); UpdateM(h);
        return string.Format(System.Globalization.CultureInfo.InvariantCulture, "hold clear {0:F1} | open {1:F1} {2:F1} {3:F1} {4:F1} clear {5:F1} | on the way{6}", c0, best[0], best[1], best[2], best[3], bclr, mid);
    }
    public string SetThumb(int mode, float a, float b, float c, float d, float cup) { var gp = mode == 0 ? gpR : gpL; gp.th = new[] { a, b, c, d, cup }; return "set"; }
    // ---- whole-hand search (2026-11-13) --------------------------------------------------------------------------------------------------------------------------------------------
    // Random palm placements round the current hold; for each one every gripping finger is closed joint by joint until its skin meets the gun (as a real hand closes), the thumb is searched,
    // and the result is judged as the scan's Rule 7 does (real mesh; nearest skin and nearest quarter of the skin per bone), plus nothing inside the gun and the wrist within its range.
    public static float TsTrigX = 9f, TsBendMax = 999f, TsBendMin = 0f; public static bool HsRealOnly;   /* HsRealOnly: the searches judge on the real mesh alone (the analytic receiver is a half-space, far wider than the real one beside the grip) */ public static float TsPad = 20f, TsSoft = 0.3f; public static float TsSideX = 22f; public static float TsBaseQ = 2f, TsRange = 50f; public static float HsPenW = 10f, TsFwd = 0.5f, TsFwdMax = 30f; public static float HsPos = 0.012f, HsRot = 14f, HsWristMax = 45f, HsPalmSoft = 2.5f, HsReg = 0.03f, HsPalmW = 1f;
    // distance used by the searches: the real mesh, with its sign checked against the analytic shapes. The mesh test calls open air next to the thin open shells 'deep inside' (behind the top of the grip it said 39 mm inside:
    // that kept every thumb search away from where the web of the thumb belongs), so a mesh answer deeper than 6 mm counts only where the analytic shape agrees.
    float HsSD(Vector3 w)
    {
        float d = SD(w); if (gfMode >= 2 || HsRealOnly) return d; Vector3 g = basePiv.InverseTransformPoint(w); float a = gfMode == 0 ? Mathf.Min(Mathf.Min(PostSD(g), TrigSD(g)), 0.010f - g.y) : GuardSD(g);
        if (d < -0.006f) return a > 0f ? Mathf.Min(-d, a) : a;
        return gfMode == 0 && a < -0.001f ? Mathf.Min(d, a) : d;   // the handguard tapers toward the muzzle, which its analytic section does not: there the mesh alone decides
    }
    float HsMin(Hand h, int b0, int b1, int stride, float zmin = -1f)   /* zmin: skip the skin this close (m, along the bone) to the bone's own joint: it barely moves when the joint turns and is on the gun already */
    { float mn = 1f; var sk = h.skin; for (int b = b0; b <= b1; b++) { var l = sk.byBone[b]; for (int j = 0; j < l.Count; j += stride) { int vi = l[j]; if (zmin > -1f && b == b0) { bool skip = false; for (int k = 0; k < 4; k++) if (sk.fb[4 * vi + k] == b) { skip = sk.fp0[4 * vi + k].z < zmin; break; } if (skip) continue; } float d = HsSD(VW(h, vi)); if (d < mn) mn = d; } } return mn; }
    // a finger joint closing until it meets the metal: the most closed angle in [lo, hi] at which the bones it carries are outside the gun (if there is none, the angle that is least inside)
    void HsClose(Hand h, float[] arr, int i, float lo, float hi, int b0, int b1, float zmin)
    {
        System.Func<float, float> m = v => { arr[i] = v; h.Apply(); UpdateM(h); return HsMin(h, b0, b1, 2, zmin); };
        float a = hi, best = lo, bm = -1f; bool got = false;
        for (; a >= lo - 0.01f; a -= 3f) { float d = m(a); if (d >= 0.0003f) { got = true; break; } if (d > bm) { bm = d; best = a; } }
        if (got) { float step = 3f; for (int r = 0; r < 3; r++) { step *= 0.5f; if (a + step <= hi && m(a + step) >= 0.0003f) a += step; } } else a = best;
        arr[i] = a; h.Apply(); UpdateM(h);
    }
    // thumb by aim: the four thumb angles that bring the thumb's knuckle and its pad to two points given in gun space (mm). No contact test: follow with ThumbSearch over a small range.
    public string ThumbAim(int mode, Vector3 knuckleMm, Vector3 padMm, float padAlong = 0.040f)
    {
        var h = mode == 0 ? hR : hL; var gp = mode == 0 ? gpR : gpL; if (gp.th.Length < 5) gp.th = new[] { gp.th[0], gp.th[1], gp.th[2], gp.th.Length > 3 ? gp.th[3] : 0f, 0f };
        System.Func<float[], float> E = q => { h.t0 = q[0]; h.t1 = q[1]; h.t2 = q[2]; h.t3 = q[3]; h.Apply(); Vector3 k = basePiv.InverseTransformPoint(h.thumb2.position) * 1000f, t = basePiv.InverseTransformPoint(h.thumb2.TransformPoint(new Vector3(0f, 0f, padAlong))) * 1000f; return (k - knuckleMm).sqrMagnitude + (t - padMm).sqrMagnitude + 0.0005f * (q[3] - gp.th[3]) * (q[3] - gp.th[3]); };
        var rnd = new System.Random(3); float[] best = (float[])gp.th.Clone(); float bc = E(best);
        for (int n = 0; n < 4000; n++) { var q = new[] { gp.th[0] + ((float)rnd.NextDouble() * 2f - 1f) * 70f, gp.th[1] + ((float)rnd.NextDouble() * 2f - 1f) * 70f, -110f + (float)rnd.NextDouble() * 130f, gp.th[3] + ((float)rnd.NextDouble() * 2f - 1f) * 70f, gp.th[4] }; float c = E(q); if (c < bc) { bc = c; best = q; } }
        float[] st = { 8f, 8f, 8f, 8f };
        for (int it = 0; it < 200; it++) { bool any = false; for (int k = 0; k < 4; k++) foreach (float sg in new[] { 1f, -1f }) { float old = best[k]; best[k] = old + sg * st[k]; float c = E(best); if (c < bc - 1e-5f) { bc = c; any = true; break; } best[k] = old; } if (!any) { bool small = true; for (int k = 0; k < 4; k++) { st[k] *= 0.5f; if (st[k] > 0.1f) small = false; } if (small) break; } }
        E(best); gp.th = best; Vector3 kk = basePiv.InverseTransformPoint(h.thumb2.position) * 1000f, tt = basePiv.InverseTransformPoint(h.thumb2.TransformPoint(new Vector3(0f, 0f, padAlong))) * 1000f, bb = basePiv.InverseTransformPoint(h.thumb.position) * 1000f;
        return string.Format(System.Globalization.CultureInfo.InvariantCulture, "err {0:F1} mm  base {1} knuckle {2} pad {3}  th {4:F0} {5:F0} {6:F0} {7:F0}", Mathf.Sqrt(bc), bb.ToString("F0"), kk.ToString("F0"), tt.ToString("F0"), best[0], best[1], best[2], best[3]);
    }
    // x: 0-2 wrist offset (m, gun space), 3-5 turn (deg about gun x, y, z). Returns the cost; leaves the hand in the solved pose.
    float HsEval(Hand h, GripPose gp, float[] x, float[] th0, bool thumbWide, System.Text.StringBuilder sb)
    {
        Quaternion q = Quaternion.Euler(x[3], x[4], x[5]); Vector3 f = q * gp.fwd, d = q * gp.dorsal; bool right = gfMode == 0;
        PlaceHand(h, right ? 1f : -1f, right ? ShoulderR : ShoulderL, basePiv.TransformPoint(gp.wrist + new Vector3(x[0], x[1], x[2])), basePiv.TransformDirection(f).normalized, basePiv.TransformDirection(d).normalized);
        for (int i = 0; i < 4; i++) { h.mcp[i] = gp.mcp[i]; h.pip[i] = gp.pip[i]; h.dip[i] = gp.dip[i]; h.fy[i] = gp.fy[i]; }
        h.t0 = th0[0]; h.t1 = th0[1]; h.t2 = th0[2]; h.t3 = th0[3]; h.cup = th0[4]; h.Apply(); UpdateM(h); float cost = 0f;
        if (right)
        {   // the trigger finger: straight, laid along the receiver, parallel to the barrel
            h.pip[0] = 0f; h.dip[0] = 0f; float bestA = 1e9f, bm = h.mcp[0], bf = h.fy[0];
            float[] sm = { 6f, 3f, 1.5f };
            foreach (float st in sm) for (int pass = 0; pass < 2; pass++) for (int k = 0; k < 2; k++) foreach (float sg in new[] { 0f, 1f, -1f })
            {
                float m = Mathf.Clamp(bm + (k == 0 ? sg * st : 0f), -30f, 30f), fy = Mathf.Clamp(bf + (k == 1 ? sg * st : 0f), gp.fy[0] - 40f, gp.fy[0] + 40f); h.mcp[0] = m; h.fy[0] = fy; h.Apply(); UpdateM(h);
                Vector3 dir = basePiv.InverseTransformDirection(h.f3[0].position - h.f1[0].position).normalized; float ang = Mathf.Acos(Mathf.Clamp(dir.z, -1f, 1f)) * Mathf.Rad2Deg; float mnI = HsMin(h, 1, 3, 3) * 1000f;
                float c = ang * ang + 30f * Mathf.Max(0f, 0.5f - mnI) * Mathf.Max(0f, 0.5f - mnI) + 0.3f * Mathf.Max(0f, Mathf.Min(mnI, 30f) - 2f) * Mathf.Max(0f, Mathf.Min(mnI, 30f) - 2f);
                if (c < bestA) { bestA = c; bm = m; bf = fy; }
            }
            h.mcp[0] = bm; h.fy[0] = bf; h.Apply(); UpdateM(h); cost += 3f * bestA; if (sb != null) sb.Append(" idx " + bestA.ToString("F1"));
            Vector3 it = basePiv.InverseTransformPoint(h.f3[0].position) * 1000f; float ey = Mathf.Max(0f, Mathf.Abs(it.y + 12f) - 5f); cost += 2f * ey * ey;   // index stays at the height of the receiver side above the guard
        }
        for (int i = right ? 1 : 0; i < 4; i++)
        {
            int b = 3 * i + 1; h.pip[i] = Mathf.Max(0f, gp.pip[i] - 30f); h.dip[i] = Mathf.Max(0f, gp.dip[i] - 25f);
            HsClose(h, h.mcp, i, right ? 60f : 15f, 90f, b, b, McpBack[i] + 0.010f); HsClose(h, h.pip, i, 5f, 105f, b + 1, b + 2, 0.008f); HsClose(h, h.dip, i, 5f, 70f, b + 2, b + 2, 0.007f);
            float nat = h.dip[i] - 0.6f * h.pip[i]; cost += 0.01f * nat * nat;
        }
        // thumb
        float[] tp = (float[])th0.Clone(); float[] lo = new float[5], hi = new float[5]; for (int k = 0; k < 4; k++) { lo[k] = th0[k] - TsRange; hi[k] = th0[k] + TsRange; } lo[4] = 0f; hi[4] = right ? 0f : GfCupMax;
        float tc = TsCost(h, tp, th0, 2, null);
        if (thumbWide) { var rnd = new System.Random(7); var pp = new float[5]; for (int n = 0; n < 120; n++) { for (int k = 0; k < 5; k++) pp[k] = lo[k] + (float)rnd.NextDouble() * (hi[k] - lo[k]); float c = TsCost(h, pp, th0, 3, null); if (c < tc) { tc = c; tp = (float[])pp.Clone(); } } tc = TsCost(h, tp, th0, 2, null); }
        { float[] st = { 10f, 10f, 10f, 10f, 4f }; for (int it = 0; it < (thumbWide ? 40 : 10); it++) { bool any = false; for (int k = 0; k < 5; k++) { if (hi[k] <= lo[k]) continue; foreach (float sg in new[] { 1f, -1f }) { float old = tp[k]; tp[k] = Mathf.Clamp(old + sg * st[k], lo[k], hi[k]); if (tp[k] == old) continue; float c2 = TsCost(h, tp, th0, 2, null); if (c2 < tc - 1e-3f) { tc = c2; any = true; break; } tp[k] = old; } } if (!any) { bool small = true; for (int k = 0; k < 5; k++) { st[k] *= 0.5f; if (st[k] > (thumbWide ? 0.5f : 2f)) small = false; } if (small) break; } } }
        tc = TsCost(h, tp, th0, 1, sb); cost += tc;
        // judged per bone as Rule 7 does, and nothing inside
        var tmp = new List<float>(512); float pen = 0f, worst = 0f;
        for (int b = right ? 4 : 1; b <= 12; b++)
        {
            var l = h.skin.byBone[b]; if (l.Count == 0) continue; tmp.Clear(); for (int j = 0; j < l.Count; j++) { float dd = Mathf.Min(HsSD(VW(h, l[j])) * 1000f, 30f); if (dd < -0.4f) { pen += (dd + 0.4f) * (dd + 0.4f); if (-dd > worst) worst = -dd; } tmp.Add(Mathf.Max(dd, 0f)); }
            tmp.Sort(); float mn = tmp[0], qq = tmp[tmp.Count / 4]; cost += 10f * Mathf.Max(0f, mn - 0.8f) * Mathf.Max(0f, mn - 0.8f) + 4f * Mathf.Max(0f, qq - 3f) * Mathf.Max(0f, qq - 3f) + 0.3f * qq;
            if (sb != null) sb.Append(" s" + b + ":" + mn.ToString("F1") + "/" + qq.ToString("F1"));
        }
        { var l = h.skin.byGroup[0]; tmp.Clear(); for (int j = 0; j < l.Count; j++) { float dd = Mathf.Min(HsSD(VW(h, l[j])) * 1000f, 30f); float sp = dd + HsPalmSoft; if (sp < 0f) { pen += sp * sp; if (-dd > worst) worst = -dd; } tmp.Add(Mathf.Max(dd, 0f)); }
          tmp.Sort(); float mn = tmp[0], qq = tmp[tmp.Count / 4]; cost += HsPalmW * (10f * Mathf.Max(0f, mn - 0.8f) * Mathf.Max(0f, mn - 0.8f) + 4f * Mathf.Max(0f, qq - 4f) * Mathf.Max(0f, qq - 4f) + 0.3f * qq); if (sb != null) sb.Append(" palm:" + mn.ToString("F1") + "/" + qq.ToString("F1")); }
        cost += HsPenW * pen;
        float wristDeg = Vector3.Angle(h.palm.forward, (h.palm.position - h.palm.forward * 0.05f) - h.fA.position); { float ex = Mathf.Max(0f, wristDeg - HsWristMax); cost += 2f * ex * ex; }
        cost += HsReg * (1e6f * (x[0] * x[0] + x[1] * x[1] + x[2] * x[2]) + 0.3f * (x[3] * x[3] + x[4] * x[4] + x[5] * x[5]));
        if (sb != null) sb.Append(" wrist " + wristDeg.ToString("F0") + " in " + worst.ToString("F1"));
        h.t0 = tp[0]; h.t1 = tp[1]; h.t2 = tp[2]; h.t3 = tp[3]; h.cup = tp[4]; h.Apply(); UpdateM(h); hsTh = tp;
        return cost;
    }
    float[] hsTh;
    public string HandSearch(int mode, int samples, int seed = 1)
    {
        gfMode = mode; var h = mode == 0 ? hR : hL; var gp = mode == 0 ? gpR : gpL; testSurfs = allSurfs();
        if (gp.th.Length < 5) gp.th = new[] { gp.th[0], gp.th[1], gp.th[2], gp.th.Length > 3 ? gp.th[3] : 0f, 0f };
        float[] th0 = (float[])gp.th.Clone(); var sb = new System.Text.StringBuilder(); var x0 = new float[6]; float bc = HsEval(h, gp, x0, th0, false, sb); sb.Append(" cost " + bc.ToString("F1") + "\n");
        var rnd = new System.Random(seed); var top = new List<KeyValuePair<float, float[]>> { new KeyValuePair<float, float[]>(bc, x0) };
        for (int n = 0; n < samples; n++)
        {
            var x = new float[6]; for (int k = 0; k < 3; k++) x[k] = ((float)rnd.NextDouble() * 2f - 1f) * HsPos; for (int k = 3; k < 6; k++) x[k] = ((float)rnd.NextDouble() * 2f - 1f) * HsRot;
            float c = HsEval(h, gp, x, th0, false, null); top.Add(new KeyValuePair<float, float[]>(c, x)); top.Sort((a, b) => a.Key.CompareTo(b.Key)); if (top.Count > 4) top.RemoveAt(4);
        }
        float[] best = x0; float[] bestTh = th0; bc = 1e18f;
        foreach (var t in top)
        {
            var x = (float[])t.Value.Clone(); float c = HsEval(h, gp, x, th0, true, null); float[] thc = hsTh; float[] st = { 0.004f, 0.004f, 0.004f, 4f, 4f, 4f };
            for (int it = 0; it < 12; it++)
            {
                bool any = false;
                for (int k = 0; k < 6; k++) foreach (float sg in new[] { 1f, -1f }) { float old = x[k]; x[k] = Mathf.Clamp(old + sg * st[k], k < 3 ? -1.3f * HsPos : -1.3f * HsRot, k < 3 ? 1.3f * HsPos : 1.3f * HsRot); if (x[k] == old) continue; float c2 = HsEval(h, gp, x, thc, false, null); if (c2 < c - 1e-3f) { c = c2; thc = hsTh; any = true; break; } x[k] = old; }
                if (!any) { bool small = true; for (int k = 0; k < 6; k++) { st[k] *= 0.5f; if (st[k] > (k < 3 ? 0.0006f : 0.6f)) small = false; } if (small) break; }
            }
            sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, "  cand {0:F1} (sample {1:F1}) x {2:F1} {3:F1} {4:F1} mm rot {5:F1} {6:F1} {7:F1}\n", c, t.Key, x[0] * 1000f, x[1] * 1000f, x[2] * 1000f, x[3], x[4], x[5]));
            if (c < bc) { bc = c; best = x; bestTh = thc; }
        }
        bc = HsEval(h, gp, best, bestTh, false, sb); sb.Append(" cost " + bc.ToString("F1") + "\n");
        Quaternion q = Quaternion.Euler(best[3], best[4], best[5]); Vector3 f = (q * gp.fwd).normalized, d = (q * gp.dorsal).normalized;
        gp.wrist += new Vector3(best[0], best[1], best[2]); gp.fwd = f; gp.dorsal = d; for (int i = 0; i < 4; i++) { gp.mcp[i] = h.mcp[i]; gp.pip[i] = h.pip[i]; gp.dip[i] = h.dip[i]; gp.fy[i] = h.fy[i]; } gp.th = new[] { h.t0, h.t1, h.t2, h.t3, h.cup };
        sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, "FIT wr {0:F4} {1:F4} {2:F4} fwd {3:F4} {4:F4} {5:F4} dorsal {6:F4} {7:F4} {8:F4} mcp {9:F0} {10:F0} {11:F0} {12:F0} pip {13:F0} {14:F0} {15:F0} {16:F0} dip {17:F0} {18:F0} {19:F0} {20:F0} fy {21:F0} {22:F0} {23:F0} {24:F0} th {25:F0} {26:F0} {27:F0} {28:F0} cup {29:F1}",
            gp.wrist.x, gp.wrist.y, gp.wrist.z, f.x, f.y, f.z, d.x, d.y, d.z, gp.mcp[0], gp.mcp[1], gp.mcp[2], gp.mcp[3], gp.pip[0], gp.pip[1], gp.pip[2], gp.pip[3], gp.dip[0], gp.dip[1], gp.dip[2], gp.dip[3], gp.fy[0], gp.fy[1], gp.fy[2], gp.fy[3], gp.th[0], gp.th[1], gp.th[2], gp.th[3], gp.th[4]));
        return sb.ToString();
    }
    // the magazine ("M") and charging-handle ("C") holds after a change to the hand itself: the palm stays where it was fitted, each finger joint is re-seated near its fitted angle
    // (opened until it is out of the metal, or closed by up to 25 degrees until it meets it). Run in the reload pose. Leaves the result in the hold; nothing is saved.
    // Charging-handle hold, re-placed (2026-11-15): random palm placements round the current hold (offset in gun space, turn about the gun axes); for each one the fingers are re-closed until they meet
    // the metal, and the hand is judged by how deep any of it sits inside the rifle with the handle forward AND while it is pulled back (the hand travels 'pull' in gun space with the handle; only the
    // rifle itself is tested there), with the index finger kept on the handle. Run frozen with the hand seated on the handle and the skin correction off. Leaves the best hold in gpCharge.
    public static float ChWristMax = 46f, ChTop = 0.012f, ChTopW = 4f, ChMidW = 1.5f;   /* ChTop: no part of the hand may be higher than this (m, gun up, from the handle anchor): the hand reaches the handle through the gap BELOW the scope tube (user, 2026-11-15) */
    public string ChProbe()   /* test hook: metal along gun up / left from the handle anchor (finds the handle top and the scope tube) and the top of the hand */
    {
        testSurfs = allSurfs(); Vector3 anchor = holder.TransformPoint(av.SarChargeHandH), up = basePiv.up, rt = basePiv.right; var sb = new System.Text.StringBuilder("up:");
        for (int i = -15; i <= 40; i++) sb.Append(" " + (i * 2) + ":" + (SD(anchor + up * (i * 0.002f)) * 1000f).ToString("F0"));
        sb.Append("\nright at +10mm up:"); for (int i = -20; i <= 20; i++) sb.Append(" " + (i * 2) + ":" + (SD(anchor + up * 0.010f + rt * (i * 0.002f)) * 1000f).ToString("F0"));
        float top = -1f, lo = 1f, mnx = 1f, mxx = -1f; for (int g = 0; g < 6; g++) { var l = hL.skin.byGroup[g]; for (int j = 0; j < l.Count; j += 3) { Vector3 v = VW(hL, l[j]) - anchor; float y = Vector3.Dot(v, up), x = Vector3.Dot(v, rt); if (y > top) top = y; if (y < lo) lo = y; if (x < mnx) mnx = x; if (x > mxx) mxx = x; } }
        sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, "\nhand up {0:F0}..{1:F0} right {2:F0}..{3:F0} mm; lossyScale {4:F3}", lo * 1000f, top * 1000f, mnx * 1000f, mxx * 1000f, basePiv.lossyScale.x)); return sb.ToString();
    }
    public string SetChargeHold(Vector3 wrist, Vector3 fwd, Vector3 dorsal) { gpCharge.wrist = wrist; gpCharge.fwd = fwd.normalized; gpCharge.dorsal = Vector3.ProjectOnPlane(dorsal, fwd).normalized; return "set"; }
    public static float MagHandGap = 0.006f, MagFingerW = 2f, MagPalmW = 2f, MagFarWrist = 42f; public static Vector3 MagFar;   /* MagFar: from the magazine well to the pouch (gun space, m; zero = not judged). The hold is also judged by the wrist angle it gives THERE, with the best elbow: a hold fitted only at the rifle gave a 58 degree wrist at the pouch */
    // thumb of a reload hold (which 0 magazine, 1 charging handle): the thumb angles near the current ones that put the thumb's pad on the part without any of the thumb inside anything (run frozen and seated, skin correction off)
    public string HoldThumb(int which, int samples, float range, int seed = 1)
    {
        var h = hL; var gp = which == 0 ? gpMag : gpCharge; var tgt = which == 0 ? magSurf : chargeSurf; testSurfs = allSurfs(); float[] p0 = { gp.th[0], gp.th[1], gp.th[2], gp.th[3] }, best = (float[])p0.Clone(); var rnd = new System.Random(seed); var p = new float[4]; string info = "";
        System.Func<float[], bool, float> ev = (q, keep) =>
        {
            h.t0 = q[0]; h.t1 = q[1]; h.t2 = q[2]; h.t3 = q[3]; h.Apply(); UpdateM(h); float pen = 0f, near = 0.04f;
            for (int b = 12; b <= 14; b++) { var l = h.skin.byBone[b]; for (int j = 0; j < l.Count; j += 2) { Vector3 v = VW(h, l[j]); float d = SD(v); if (d < 0f && -d > pen) pen = -d; if (b == 14 && tgt != null && tgt.NearC(v, 0.04f) && tgt.SignedNear(v, out float dd) && Mathf.Abs(dd) < near) near = Mathf.Abs(dd); } }
            float dist = 0f; for (int k = 0; k < 4; k++) dist += (q[k] - p0[k]) * (q[k] - p0[k]);
            if (keep) info = string.Format(System.Globalization.CultureInfo.InvariantCulture, "thumb {0:F1} {1:F1} {2:F1} {3:F1} pad-to-part {4:F1} mm inside {5:F1} mm", q[0], q[1], q[2], q[3], near * 1000f, pen * 1000f);
            return 400f * pen * 1000f + 30f * Mathf.Max(0f, near * 1000f - 1f) + 0.01f * dist;
        };
        float bc = ev(best, true); string start = info;
        for (int n = 0; n < samples; n++) { for (int k = 0; k < 4; k++) p[k] = p0[k] + ((float)rnd.NextDouble() * 2f - 1f) * range; float c = ev(p, false); if (c < bc) { bc = c; best = (float[])p.Clone(); } }
        float[] st = { range * 0.2f, range * 0.2f, range * 0.2f, range * 0.2f };
        for (int it = 0; it < 40; it++) { bool any = false; for (int k = 0; k < 4; k++) foreach (float sg in new[] { 1f, -1f }) { float old = best[k]; best[k] = old + sg * st[k]; float c = ev(best, false); if (c < bc - 1e-3f) { bc = c; any = true; break; } best[k] = old; } if (!any) { bool small = true; for (int k = 0; k < 4; k++) { st[k] *= 0.5f; if (st[k] > 0.3f) small = false; } if (small) break; } }
        ev(best, true); var th = new float[Mathf.Max(4, gp.th.Length)]; for (int k = 0; k < th.Length; k++) th[k] = k < 4 ? best[k] : gp.th[k]; gp.th = th; return "start " + start + "\nbest  " + info;
    }
    public string ChargeSearch(int samples, float posR, float rotR, Vector3 pull, int seed = 1, int which = 1)
    {
        bool mag = which == 0; var gp = mag ? gpMag : gpCharge; var h = hL; gfMode = mag ? 2 : 3; var all = allSurfs(); var gunOnly = all.GetRange(0, 1); testSurfs = all; var rnd = new System.Random(seed);
        Vector3 anchor = holder.TransformPoint(mag ? av.SarMagHandH : av.SarChargeHandH), pullW = basePiv.TransformVector(pull), upW = basePiv.up; var tgt = mag ? magSurf : chargeSurf;
        var rp = new List<Vector3>(); for (int g = 0; g < 6; g++) { var l = hR.skin.byGroup[g]; for (int j = 0; j < l.Count; j += 12) rp.Add(VW(hR, l[j])); } Vector3 rE = hR.fA.position, rW = hR.palm.position;   /* the firing hand and forearm: the magazine hold must stay clear of them */
        System.Func<float> rClear = () => { float mn = 1f; for (int g = 0; g < 6; g++) { var l = h.skin.byGroup[g]; for (int j = 0; j < l.Count; j += 6) { Vector3 v = VW(h, l[j]); for (int k = 0; k < rp.Count; k++) { float dq = (v - rp[k]).sqrMagnitude; if (dq < mn * mn) mn = Mathf.Sqrt(dq); } Vector3 ab = rW - rE; float t = Mathf.Clamp01(Vector3.Dot(v - rE, ab) / ab.sqrMagnitude); float df = (v - (rE + ab * t)).magnitude - Mathf.Lerp(0.045f, 0.032f, t); if (df < mn) mn = df; } } return mn; };
        float[] m0 = (float[])gp.mcp.Clone(), p0 = (float[])gp.pip.Clone(), d0 = (float[])gp.dip.Clone(); float[] bm = null, bp = null, bd = null; var sbBest = "";
        System.Func<float> penAll = () => { float pen = 0f; for (int b = 0; b <= 14; b++) { if (h.skin.byBone[b].Count == 0) continue; float mn = HsMin(h, b, b, 2); if (mn < 0f) pen += -mn * 1000f; } return pen; };
        System.Func<float[], bool, string, float> eval = (x, keep, tag) =>
        {
            Quaternion q = Quaternion.Euler(x[3], x[4], x[5]); Vector3 f = basePiv.TransformDirection(q * gp.fwd).normalized, d = basePiv.TransformDirection(q * gp.dorsal).normalized, w = anchor + basePiv.TransformVector(gp.wrist + new Vector3(x[0], x[1], x[2]));
            testSurfs = all; PlaceHand(h, -1f, ShoulderL, w, f, d);
            for (int i = 0; i < 4; i++) { h.mcp[i] = m0[i]; h.pip[i] = p0[i]; h.dip[i] = d0[i]; h.fy[i] = gp.fy[i]; }
            h.t0 = gp.th[0]; h.t1 = gp.th[1]; h.t2 = gp.th[2]; h.t3 = gp.th.Length > 3 ? gp.th[3] : 0f; h.cup = gp.th.Length > 4 ? gp.th[4] : 0f; h.Apply(); UpdateM(h);
            for (int i = 0; i < 4; i++) { int b = 3 * i + 1; HsAdjust(h, h.mcp, i, 0f, 90f, b, b + 2, McpBack[i] + 0.010f); HsAdjust(h, h.pip, i, 0f, 105f, b + 1, b + 2, 0.008f); HsAdjust(h, h.dip, i, 0f, 70f, b + 2, b + 2, 0.007f); }
            float pen0 = penAll(), idx = 1f; if (mag) { float worst = 0f; for (int g = 0; g < 6; g++) { var lg = h.skin.byGroup[g]; for (int j = 0; j < lg.Count; j += 3) { float sd = SD(VW(h, lg[j])); if (-sd > worst) worst = -sd; } } pen0 += worst * 1000f; }   /* the same whole-skin test the trace uses: the per-bone test above did not see the little-finger side of the hand under the magazine base (read as 20 mm inside), and the skin correction acts on this reading */ { var l = h.skin.byBone[3]; var l2 = h.skin.byBone[2]; for (int pass = 0; pass < 2; pass++) { var ll = pass == 0 ? l : l2; for (int j = 0; j < ll.Count; j += 2) { Vector3 pt = VW(h, ll[j]); if (tgt != null && tgt.NearC(pt, 0.03f) && tgt.SignedNear(pt, out float dd) && Mathf.Abs(dd) < idx) idx = Mathf.Abs(dd); } } }
            System.Func<float> wristDeg = () => Vector3.Angle(h.palm.forward, (h.palm.position - h.palm.forward * 0.05f) - h.fA.position); float wr0 = wristDeg(); float penP = 0f; testSurfs = gunOnly; foreach (float k in new[] { 0.35f, 0.7f, 1f }) { PlaceHand(h, -1f, ShoulderL, w + pullW * k, f, d); UpdateM(h); penP += penAll(); } float wr1 = wristDeg(); testSurfs = all; PlaceHand(h, -1f, ShoulderL, w, f, d); UpdateM(h);
            float top = -1f; for (int g = 0; g < 6; g++) { var l = h.skin.byGroup[g]; for (int j = 0; j < l.Count; j += 3) { float y = Vector3.Dot(VW(h, l[j]) - anchor, upW); if (y > top) top = y; } }
            float mid = 1f; for (int b = 5; b <= 6; b++) { var ll = h.skin.byBone[b]; for (int j = 0; j < ll.Count; j += 2) { Vector3 pt = VW(h, ll[j]); if (tgt != null && tgt.NearC(pt, 0.03f) && tgt.SignedNear(pt, out float dd) && Mathf.Abs(dd) < mid) mid = Mathf.Abs(dd); } }
            float magC = 0f, clr = 1f; string fgs = ""; if (mag) { for (int i = 0; i < 4; i++) { float fd = 0.03f; for (int b = 3 * i + 1; b <= 3 * i + 3; b++) { var ll = h.skin.byBone[b]; for (int j = 0; j < ll.Count; j += 2) { Vector3 pt = VW(h, ll[j]); if (tgt != null && tgt.NearC(pt, 0.03f) && tgt.SignedNear(pt, out float dd) && Mathf.Abs(dd) < fd) fd = Mathf.Abs(dd); } } magC += MagFingerW * Mathf.Max(0f, fd * 1000f - 1.5f); fgs += " " + (fd * 1000f).ToString("F1"); } clr = rClear(); magC += 6f * Mathf.Max(0f, (MagHandGap - clr) * 1000f); float pd = 0.03f; { var ll = h.skin.byBone[0]; for (int j = 0; j < ll.Count; j += 2) { Vector3 pt = VW(h, ll[j]); if (tgt != null && tgt.NearC(pt, 0.03f) && tgt.SignedNear(pt, out float dd) && Mathf.Abs(dd) < pd) pd = Mathf.Abs(dd); } } magC += MagPalmW * Mathf.Max(0f, pd * 1000f - 1.5f); fgs += " palm " + (pd * 1000f).ToString("F1");
                if (MagFar.sqrMagnitude > 1e-6f) { float keepRoll = h.autoRoll, bestT = 999f; Vector3 wf = w + basePiv.TransformVector(MagFar); for (int a = -90; a <= 150; a += 20) { h.autoRoll = a; PlaceHand(h, -1f, ShoulderL, wf, f, d); if (ArmBodyPen(h, wf) > 0f) continue; float t = wristDeg(); if (t < bestT) bestT = t; } h.autoRoll = keepRoll; PlaceHand(h, -1f, ShoulderL, w, f, d); UpdateM(h); float ex = Mathf.Max(0f, bestT - MagFarWrist); magC += 2f * ex * ex; fgs += " wrist at pouch " + bestT.ToString("F0"); } }
            float wrx = Mathf.Max(0f, Mathf.Max(wr0, wr1) - ChWristMax); float cost = (mag ? magC : ChTopW * Mathf.Max(0f, (top - ChTop) * 1000f) + ChMidW * Mathf.Max(0f, Mathf.Min(mid, 0.03f) * 1000f - 1.5f) + 3f * Mathf.Max(0f, Mathf.Min(idx, 0.03f) * 1000f - 1.5f)) + 2f * wrx * wrx + 3f * pen0 + 1.5f * penP + 100f * new Vector3(x[0], x[1], x[2]).magnitude + 0.05f * (Mathf.Abs(x[3]) + Mathf.Abs(x[4]) + Mathf.Abs(x[5]));
            if (keep) { bm = (float[])h.mcp.Clone(); bp = (float[])h.pip.Clone(); bd = (float[])h.dip.Clone(); sbBest = string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}" + (mag ? " fingers-to-magazine" + fgs + " clear of firing hand " + (clr * 1000f).ToString("F1") : "") + " top " + (top * 1000f).ToString("F0") + " mid " + (mid * 1000f).ToString("F1") + " cost {1:F1} in(rest) {2:F1} in(pull x3) {3:F1} index-to-handle {4:F1} wrist " + wr0.ToString("F0") + "/" + wr1.ToString("F0") + " off ({5:F1},{6:F1},{7:F1}) mm rot ({8:F0},{9:F0},{10:F0})", tag, cost, pen0, penP, idx * 1000f, x[0] * 1000f, x[1] * 1000f, x[2] * 1000f, x[3], x[4], x[5]); }
            return cost;
        };
        float[] best = new float[6]; float bc = eval(best, true, "start"); string start = sbBest; var xx = new float[6];
        for (int n = 0; n < samples; n++) { for (int k = 0; k < 3; k++) xx[k] = ((float)rnd.NextDouble() * 2f - 1f) * posR; for (int k = 3; k < 6; k++) xx[k] = ((float)rnd.NextDouble() * 2f - 1f) * rotR; float c = eval(xx, false, ""); if (c < bc) { bc = c; best = (float[])xx.Clone(); } }
        float[] st = { posR * 0.3f, posR * 0.3f, posR * 0.3f, rotR * 0.3f, rotR * 0.3f, rotR * 0.3f };
        for (int it = 0; it < 30; it++) { bool any = false; for (int k = 0; k < 6; k++) foreach (float sg in new[] { 1f, -1f }) { float old = best[k]; best[k] = old + sg * st[k]; float c = eval(best, false, ""); if (c < bc - 1e-3f) { bc = c; any = true; break; } best[k] = old; } if (!any) { bool small = true; for (int k = 0; k < 6; k++) { st[k] *= 0.5f; if (st[k] > (k < 3 ? 0.0005f : 0.5f)) small = false; } if (small) break; } }
        eval(best, true, "best"); Quaternion qb = Quaternion.Euler(best[3], best[4], best[5]); gp.wrist += new Vector3(best[0], best[1], best[2]); gp.fwd = (qb * gp.fwd).normalized; gp.dorsal = (qb * gp.dorsal).normalized; gp.mcp = bm; gp.pip = bp; gp.dip = bd;
        return start + "\n" + sbBest + string.Format(System.Globalization.CultureInfo.InvariantCulture, "\nfingers mcp {0:F0} {1:F0} {2:F0} {3:F0} pip {4:F0} {5:F0} {6:F0} {7:F0} dip {8:F0} {9:F0} {10:F0} {11:F0}", bm[0], bm[1], bm[2], bm[3], bp[0], bp[1], bp[2], bp[3], bd[0], bd[1], bd[2], bd[3]);
    }
    public string HandReclose(string which)
    {
        var gp = which == "M" ? gpMag : gpCharge; var h = hL; gfMode = which == "M" ? 2 : 3; testSurfs = allSurfs(); Transform at = which == "M" ? av.SarMagT : av.SarChargeT;
        PlaceHand(h, -1f, ShoulderL, at.position + basePiv.TransformVector(gp.wrist), basePiv.TransformDirection(gp.fwd).normalized, basePiv.TransformDirection(gp.dorsal).normalized);
        for (int i = 0; i < 4; i++) { h.mcp[i] = gp.mcp[i]; h.pip[i] = gp.pip[i]; h.dip[i] = gp.dip[i]; h.fy[i] = gp.fy[i]; }
        h.t0 = gp.th[0]; h.t1 = gp.th[1]; h.t2 = gp.th[2]; h.t3 = gp.th.Length > 3 ? gp.th[3] : 0f; h.cup = gp.th.Length > 4 ? gp.th[4] : 0f; h.Apply(); UpdateM(h); var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 4; i++)
        {
            int b = 3 * i + 1; HsAdjust(h, h.mcp, i, 0f, 90f, b, b + 2, McpBack[i] + 0.010f); HsAdjust(h, h.pip, i, 0f, 105f, b + 1, b + 2, 0.008f); HsAdjust(h, h.dip, i, 0f, 70f, b + 2, b + 2, 0.007f);
            sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, " f{0}: {1:F0}/{2:F0}/{3:F0} -> {4:F0}/{5:F0}/{6:F0} min {7:F1}", i, gp.mcp[i], gp.pip[i], gp.dip[i], h.mcp[i], h.pip[i], h.dip[i], HsMin(h, b, b + 2, 1) * 1000f));
            gp.mcp[i] = h.mcp[i]; gp.pip[i] = h.pip[i]; gp.dip[i] = h.dip[i];
        }
        sb.Append(" | palm min " + (HsMin(h, 0, 0, 1) * 1000f).ToString("F1") + " thumb min " + (HsMin(h, 13, 14, 1) * 1000f).ToString("F1")); return sb.ToString();
    }
    void HsAdjust(Hand h, float[] arr, int i, float lo, float hi, int b0, int b1, float zmin)
    {
        float a0 = Mathf.Clamp(arr[i], lo, hi), a = a0; System.Func<float, bool> free = v => { arr[i] = v; h.Apply(); UpdateM(h); return HsMin(h, b0, b1, 1, zmin) >= 0.0004f; };
        if (free(a0)) { float last = a0; bool hit = false; for (float v = a0 + 1.5f; v <= Mathf.Min(hi, a0 + 25f); v += 1.5f) { if (!free(v)) { hit = true; break; } last = v; } a = hit ? last : a0; }
        else { for (float v = a0 - 1.5f; v >= Mathf.Max(lo, a0 - 45f); v -= 1.5f) if (free(v)) { a = v; break; } }
        arr[i] = a; h.Apply(); UpdateM(h);
    }
}
