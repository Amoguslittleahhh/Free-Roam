# one-off patch (2026-11-13): adds OwnHands.HandSearch (whole-hand search: random palm placements, fingers closed until contact, thumb search) to OwnHandsGripFit.cs
p = 'Assets/FreeRoam/OwnHandsGripFit.cs'; s = open(p, encoding='utf-8').read()
assert 'HandSearch' not in s
a = "Vector3 w = VW(h, l[j]); float d = SD(w) * 1000f; tmp.Add(Mathf.Max(d, 0f));"
assert a in s; s = s.replace(a, "Vector3 w = VW(h, l[j]); float d = Mathf.Min(HsSD(w) * 1000f, 30f); tmp.Add(Mathf.Max(d, 0f));")
add = r'''
    // ---- whole-hand search (2026-11-13) --------------------------------------------------------------------------------------------------------------------------------------------
    // Random palm placements round the current hold; for each one every gripping finger is closed joint by joint until its skin meets the gun (as a real hand closes), the thumb is searched,
    // and the result is judged as the scan's Rule 7 does (real mesh; nearest skin and nearest quarter of the skin per bone), plus nothing inside the gun and the wrist within its range.
    public static float HsPos = 0.012f, HsRot = 14f, HsWristMax = 45f, HsPalmSoft = 2.5f, HsReg = 0.03f, HsPalmW = 1f;
    float HsSD(Vector3 w) { float d = SD(w); Vector3 g = basePiv.InverseTransformPoint(w); float a = gfMode == 0 ? Mathf.Min(PostSD(g), TrigSD(g)) : GuardSD(g); return a < -0.001f ? Mathf.Min(d, a) : d; }
    float HsMin(Hand h, int b0, int b1, int stride) { float mn = 1f; for (int b = b0; b <= b1; b++) { var l = h.skin.byBone[b]; for (int j = 0; j < l.Count; j += stride) { float d = HsSD(VW(h, l[j])); if (d < mn) mn = d; } } return mn; }
    void HsClose(Hand h, float[] arr, int i, float lo, float hi, int b0, int b1)
    {
        float a = Mathf.Clamp(arr[i], lo, hi); arr[i] = a; h.Apply(); UpdateM(h);
        while (a > lo && HsMin(h, b0, b1, 2) < 0.0004f) { a = Mathf.Max(lo, a - 3f); arr[i] = a; h.Apply(); UpdateM(h); }   // open until free
        float step = 3f;
        while (step > 0.5f)
        {
            while (a < hi) { float n = Mathf.Min(hi, a + step); arr[i] = n; h.Apply(); UpdateM(h); if (HsMin(h, b0, b1, 2) < 0.0004f) { arr[i] = a; break; } a = n; }
            step *= 0.5f; if (a >= hi) break;
        }
        arr[i] = a; h.Apply(); UpdateM(h);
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
            HsClose(h, h.mcp, i, 0f, 95f, b, b); HsClose(h, h.pip, i, 0f, 105f, b + 1, b + 2); HsClose(h, h.dip, i, 0f, 70f, b + 2, b + 2);
            float nat = h.dip[i] - 0.6f * h.pip[i]; cost += 0.01f * nat * nat;
        }
        // thumb
        float[] tp = (float[])th0.Clone(); float[] lo = new float[5], hi = new float[5]; for (int k = 0; k < 4; k++) { lo[k] = th0[k] - 50f; hi[k] = th0[k] + 50f; } lo[4] = 0f; hi[4] = right ? 0f : GfCupMax;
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
        cost += 3f * pen;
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
                for (int k = 0; k < 6; k++) foreach (float sg in new[] { 1f, -1f }) { float old = x[k]; x[k] = old + sg * st[k]; float c2 = HsEval(h, gp, x, thc, false, null); if (c2 < c - 1e-3f) { c = c2; thc = hsTh; any = true; break; } x[k] = old; }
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
}'''
i = s.rindex('}'); s = s[:i] + add.lstrip('\n') + '\n'
open(p, 'w', encoding='utf-8', newline='').write(s)
print('patched')
