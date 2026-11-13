using System;
using System.Collections.Generic;
using UnityEngine;

// Joint solver for a hold: wrist position (3), hand turn (3), the 12 finger joints and 3 thumb joints are optimised TOGETHER against the real hand mesh and the real gun surface.
// Manual control: the authored pose in SarHold (the starting point and the regularisation target) and the limits below; the algorithm only moves away from it as far as the two hard rules need.
//   cost = touch error of the palm and each digit (should be within 1 mm of the gun) + heavy penalty for any vertex inside the gun + a light pull back toward the authored pose.
public partial class OwnHands
{
    const int NP = 21;
    static readonly float[] PLo = { -0.05f, -0.05f, -0.05f, -30f, -30f, -30f, -15f, -15f, -15f, -15f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -40f, -10f, -15f };
    static readonly float[] PHi = { 0.05f, 0.05f, 0.05f, 30f, 30f, 30f, 90f, 90f, 90f, 90f, 105f, 105f, 105f, 105f, 70f, 70f, 70f, 70f, 30f, 75f, 45f };

    class JointCtx
    {
        public Hand h; public float side; public Vector3 shoulderCam, wrist0; public Quaternion q0; public GripPose auth; public bool strong; public float[] lo = new float[NP], hi = new float[NP];
    }

    void Apply(JointCtx c, float[] p, out Vector3 w, out Quaternion q)
    {
        w = c.wrist0 + c.q0 * new Vector3(p[0], p[1], p[2]); q = c.q0 * Quaternion.Euler(p[3], p[4], p[5]);
        var h = c.h;
        for (int i = 0; i < 4; i++) { h.mcp[i] = p[6 + i]; h.pip[i] = p[10 + i]; h.dip[i] = Mathf.Min(p[14 + i], p[10 + i] + 10f); h.fy[i] = c.auth.fy[i]; }
        h.t0 = p[18]; h.t1 = p[19]; h.t2 = p[20];
        PlaceHand(h, c.side, c.shoulderCam, w, q * Vector3.forward, q * Vector3.up); h.Apply(); UpdateM(h);
    }

    // returns the cost; fills per-group results when res != null
    float JointCost(JointCtx c, float[] p, int stride, float[] minD, int[] inside, float[] depth)
    {
        Apply(c, p, out Vector3 w, out Quaternion q); var h = c.h; float cost = 0f;
        for (int g = 0; g < 7; g++)
        {
            var list = h.skin.byGroup[g]; float md = 1f, dsum = 0f, dmax = 0f; int ins = 0, n = 0;
            for (int j = (g * 5) % stride; j < list.Count; j += stride)
            {
                float d = SD(VW(h, list[j])); n++; if (d < md) md = d;
                if (d < InsideTol) { ins++; float dd = -d - InsideTol; dsum += dd; if (dd > dmax) dmax = dd; }
            }
            if (minD != null) { minD[g] = md; inside[g] = ins; depth[g] = dmax; }
            if (ins > 0) cost += 30f * dmax + 0.02f * dsum / Mathf.Max(1, n) * 100f + 0.002f * ins;
            if (g < 6) cost += 4f * Mathf.Max(0f, Mathf.Min(md, 0.08f) - 0.0009f);
        }
        // light pull toward the authored pose
        for (int i = 0; i < 3; i++) cost += 0.3f * Mathf.Abs(p[i]);
        for (int i = 3; i < 6; i++) cost += 0.0004f * Mathf.Abs(p[i]);
        var a = c.auth;
        for (int i = 0; i < 4; i++) cost += 0.00025f * (Mathf.Abs(p[6 + i] - a.mcp[i]) + Mathf.Abs(p[10 + i] - a.pip[i]) + Mathf.Abs(p[14 + i] - a.dip[i]));
        cost += 0.0002f * (Mathf.Abs(p[18] - a.th[0]) + Mathf.Abs(p[19] - a.th[1]) + Mathf.Abs(p[20] - a.th[2]));
        return cost;
    }

    float[] AuthStart(GripPose a)
    {
        var p = new float[NP]; for (int i = 0; i < 4; i++) { p[6 + i] = a.mcp[i]; p[10 + i] = a.pip[i]; p[14 + i] = a.dip[i]; }
        p[18] = a.th[0]; p[19] = a.th[1]; p[20] = a.th[2]; return p;
    }

    // pattern search from p0: coordinate steps with shrinking step sizes
    float[] Optimise(JointCtx c, float[] p0, int stride, int rounds, out float best)
    {
        var p = (float[])p0.Clone(); best = JointCost(c, p, stride, null, null, null);
        float[] stepBase = { 0.006f, 0.006f, 0.006f, 5f, 5f, 5f, 8f, 8f, 8f, 8f, 8f, 8f, 8f, 8f, 6f, 6f, 6f, 6f, 8f, 8f, 8f };
        var order = new int[NP]; for (int i = 0; i < NP; i++) order[i] = i;
        var rng = new System.Random(12345);
        for (int r = 0; r < rounds; r++)
        {
            float sc = Mathf.Pow(0.5f, r);
            for (int sweep = 0; sweep < 4; sweep++)
            {
                bool any = false;
                for (int k = NP - 1; k > 0; k--) { int j = rng.Next(k + 1); int t = order[k]; order[k] = order[j]; order[j] = t; }
                foreach (int i in order)
                {
                    float st = stepBase[i] * sc;
                    foreach (float sg in new[] { 1f, -1f })
                    {
                        float old = p[i]; float v = Mathf.Clamp(old + sg * st, PLo[i], PHi[i]); if (Mathf.Approximately(v, old)) continue;
                        p[i] = v; float cst = JointCost(c, p, stride, null, null, null);
                        if (cst < best - 1e-7f) { best = cst; any = true; break; } else p[i] = old;
                    }
                }
                if (!any) break;
            }
        }
        return p;
    }

    Cand JointSolve(Hand h, GripPose gp, float side, Vector3 shoulderCam, Vector3 wrist0, Vector3 fwd, Vector3 dor, bool strong, out Vector3 wOut, out Quaternion qOut)
    {
        var auth = new GripPose { mcp = (float[])gp.mcp.Clone(), pip = (float[])gp.pip.Clone(), dip = (float[])gp.dip.Clone(), fy = (float[])gp.fy.Clone(), th = (float[])gp.th.Clone() };
        var c = new JointCtx { h = h, side = side, shoulderCam = shoulderCam, wrist0 = wrist0, q0 = Quaternion.LookRotation(fwd, dor), auth = auth, strong = strong };
        float[] bestP = null; float bestC = float.MaxValue; float[] tmpMin = new float[7], tmpDepth = new float[7]; int[] tmpIns = new int[7];
        // starts: the authored pose, the authored pose with the fingers a little more open, and with the palm 8 mm further out (all along the hand's own axes)
        var starts = new List<float[]>();
        var s0 = AuthStart(auth); starts.Add(s0);
        var s1 = (float[])s0.Clone(); for (int i = 6; i < 18; i++) s1[i] *= 0.6f; starts.Add(s1);
        var s2 = (float[])s0.Clone(); s2[1] = 0.008f; starts.Add(s2);
        var s3 = (float[])s0.Clone(); s3[1] = -0.008f; starts.Add(s3);
        foreach (var st in starts)
        {
            var p = Optimise(c, st, 2, 5, out float cc);
            // verify on every vertex
            float full = JointCost(c, p, 1, tmpMin, tmpIns, tmpDepth);
            int touching = 0, pen = 0; for (int g = 0; g < 7; g++) { if (g < 6 && tmpMin[g] <= TouchMax && tmpIns[g] == 0) touching++; if (tmpIns[g] > 0) pen++; }
            float score = -full - 1000f * pen + 100f * touching;
            if (bestP == null || score > bestC || bestC == float.MaxValue) { bestC = score; bestP = p; }
            if (touching == 6 && pen == 0) break;
        }
        Apply(c, bestP, out wOut, out qOut);
        var res = new Cand { shift = wOut - wrist0, turn = qOut * Quaternion.Inverse(c.q0) };
        JointCost(c, bestP, 1, tmpMin, tmpIns, tmpDepth);
        for (int g = 0; g < 7; g++)
        {
            bool touch = tmpMin[g] <= TouchMax && tmpIns[g] == 0; if (g < 6) { res.touch[g] = touch; if (touch) res.touching++; }
            if (tmpIns[g] > 0) res.pen++; res.depth += tmpDepth[g];
        }
        for (int i = 0; i < 4; i++) { res.m[i] = h.mcp[i]; res.p[i] = h.pip[i]; res.d[i] = h.dip[i]; }
        res.t0 = h.t0; res.t1 = h.t1; res.t2 = h.t2;
        return res;
    }
}
