p = 'Assets/FreeRoam/OwnHandsGripFit.cs'; s = open(p, encoding='utf-8').read()
a = '    public string HandReclose(string which)\n'
assert s.count(a) == 1
s = s.replace(a, '''    // Charging-handle hold, re-placed (2026-11-15): random palm placements round the current hold (offset in gun space, turn about the gun axes); for each one the fingers are re-closed until they meet
    // the metal, and the hand is judged by how deep any of it sits inside the rifle with the handle forward AND while it is pulled back (the hand travels 'pull' in gun space with the handle; only the
    // rifle itself is tested there), with the index finger kept on the handle. Run frozen with the hand seated on the handle and the skin correction off. Leaves the best hold in gpCharge.
    public string ChargeSearch(int samples, float posR, float rotR, Vector3 pull, int seed = 1)
    {
        var gp = gpCharge; var h = hL; gfMode = 3; var all = allSurfs(); var gunOnly = all.GetRange(0, 1); testSurfs = all; var rnd = new System.Random(seed);
        Vector3 anchor = holder.TransformPoint(av.SarChargeHandH), pullW = basePiv.TransformVector(pull);
        float[] m0 = (float[])gp.mcp.Clone(), p0 = (float[])gp.pip.Clone(), d0 = (float[])gp.dip.Clone(); float[] bm = null, bp = null, bd = null; var sbBest = "";
        System.Func<float> penAll = () => { float pen = 0f; for (int b = 0; b <= 14; b++) { if (h.skin.byBone[b].Count == 0) continue; float mn = HsMin(h, b, b, 2); if (mn < 0f) pen += -mn * 1000f; } return pen; };
        System.Func<float[], bool, string, float> eval = (x, keep, tag) =>
        {
            Quaternion q = Quaternion.Euler(x[3], x[4], x[5]); Vector3 f = basePiv.TransformDirection(q * gp.fwd).normalized, d = basePiv.TransformDirection(q * gp.dorsal).normalized, w = anchor + basePiv.TransformVector(gp.wrist + new Vector3(x[0], x[1], x[2]));
            testSurfs = all; PlaceHand(h, -1f, ShoulderL, w, f, d);
            for (int i = 0; i < 4; i++) { h.mcp[i] = m0[i]; h.pip[i] = p0[i]; h.dip[i] = d0[i]; h.fy[i] = gp.fy[i]; }
            h.t0 = gp.th[0]; h.t1 = gp.th[1]; h.t2 = gp.th[2]; h.t3 = gp.th.Length > 3 ? gp.th[3] : 0f; h.cup = gp.th.Length > 4 ? gp.th[4] : 0f; h.Apply(); UpdateM(h);
            for (int i = 0; i < 4; i++) { int b = 3 * i + 1; HsAdjust(h, h.mcp, i, 0f, 90f, b, b + 2, McpBack[i] + 0.010f); HsAdjust(h, h.pip, i, 0f, 105f, b + 1, b + 2, 0.008f); HsAdjust(h, h.dip, i, 0f, 70f, b + 2, b + 2, 0.007f); }
            float pen0 = penAll(), idx = 1f; { var l = h.skin.byBone[3]; var l2 = h.skin.byBone[2]; for (int pass = 0; pass < 2; pass++) { var ll = pass == 0 ? l : l2; for (int j = 0; j < ll.Count; j += 2) { Vector3 pt = VW(h, ll[j]); if (all.Count > 2 && all[2].NearC(pt, 0.03f) && all[2].SignedNear(pt, out float dd) && Mathf.Abs(dd) < idx) idx = Mathf.Abs(dd); } } }
            float penP = 0f; testSurfs = gunOnly; foreach (float k in new[] { 0.35f, 0.7f, 1f }) { PlaceHand(h, -1f, ShoulderL, w + pullW * k, f, d); UpdateM(h); penP += penAll(); } testSurfs = all;
            float cost = 3f * pen0 + 1.5f * penP + 3f * Mathf.Max(0f, Mathf.Min(idx, 0.03f) * 1000f - 1.5f) + 100f * new Vector3(x[0], x[1], x[2]).magnitude + 0.05f * (Mathf.Abs(x[3]) + Mathf.Abs(x[4]) + Mathf.Abs(x[5]));
            if (keep) { bm = (float[])h.mcp.Clone(); bp = (float[])h.pip.Clone(); bd = (float[])h.dip.Clone(); sbBest = string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} cost {1:F1} in(rest) {2:F1} in(pull x3) {3:F1} index-to-handle {4:F1} off ({5:F1},{6:F1},{7:F1}) mm rot ({8:F0},{9:F0},{10:F0})", tag, cost, pen0, penP, idx * 1000f, x[0] * 1000f, x[1] * 1000f, x[2] * 1000f, x[3], x[4], x[5]); }
            return cost;
        };
        float[] best = new float[6]; float bc = eval(best, true, "start"); string start = sbBest; var xx = new float[6];
        for (int n = 0; n < samples; n++) { for (int k = 0; k < 3; k++) xx[k] = ((float)rnd.NextDouble() * 2f - 1f) * posR; for (int k = 3; k < 6; k++) xx[k] = ((float)rnd.NextDouble() * 2f - 1f) * rotR; float c = eval(xx, false, ""); if (c < bc) { bc = c; best = (float[])xx.Clone(); } }
        float[] st = { posR * 0.3f, posR * 0.3f, posR * 0.3f, rotR * 0.3f, rotR * 0.3f, rotR * 0.3f };
        for (int it = 0; it < 30; it++) { bool any = false; for (int k = 0; k < 6; k++) foreach (float sg in new[] { 1f, -1f }) { float old = best[k]; best[k] = old + sg * st[k]; float c = eval(best, false, ""); if (c < bc - 1e-3f) { bc = c; any = true; break; } best[k] = old; } if (!any) { bool small = true; for (int k = 0; k < 6; k++) { st[k] *= 0.5f; if (st[k] > (k < 3 ? 0.0005f : 0.5f)) small = false; } if (small) break; } }
        eval(best, true, "best"); Quaternion qb = Quaternion.Euler(best[3], best[4], best[5]); gp.wrist += new Vector3(best[0], best[1], best[2]); gp.fwd = (qb * gp.fwd).normalized; gp.dorsal = (qb * gp.dorsal).normalized; gp.mcp = bm; gp.pip = bp; gp.dip = bd;
        return start + "\\n" + sbBest + string.Format(System.Globalization.CultureInfo.InvariantCulture, "\\nfingers mcp {0:F0} {1:F0} {2:F0} {3:F0} pip {4:F0} {5:F0} {6:F0} {7:F0} dip {8:F0} {9:F0} {10:F0} {11:F0}", bm[0], bm[1], bm[2], bm[3], bp[0], bp[1], bp[2], bp[3], bd[0], bd[1], bd[2], bd[3]);
    }
''' + a, 1)
open(p, 'w', encoding='utf-8').write(s)
print('patched')
