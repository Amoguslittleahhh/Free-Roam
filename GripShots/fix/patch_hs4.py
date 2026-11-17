p = 'Assets/FreeRoam/OwnHandsGripFit.cs'; s = open(p, encoding='utf-8').read()
i0 = s.index("    // the joint is turned to the most closed angle"); i1 = s.index("    // x: 0-2 wrist offset")
s = s[:i0] + """    // a finger joint closing until it meets the metal: from its present angle (or the nearest angle at which the bones it carries are outside the gun) it is turned further closed while they stay outside
    void HsClose(Hand h, float[] arr, int i, float lo, float hi, int b0, int b1, float zmin)
    {
        float a0 = Mathf.Clamp(arr[i], lo, hi), a = a0; System.Func<float, bool> free = v => { arr[i] = v; h.Apply(); UpdateM(h); return HsMin(h, b0, b1, 2, zmin) >= 0.0003f; };
        if (!free(a)) { bool got = false; for (float dlt = 4f; dlt <= 100f && !got; dlt += 4f) { if (a0 - dlt >= lo && free(a0 - dlt)) { a = a0 - dlt; got = true; } else if (a0 + dlt <= hi && free(a0 + dlt)) { a = a0 + dlt; got = true; } } }
        float step = 4f;
        for (int r = 0; r < 4; r++) { while (a + step <= hi && free(a + step)) a += step; step *= 0.5f; }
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
""" + s[i1:]
def R(a, b):
    global s
    assert a in s, a
    s = s.replace(a, b)
R("+ 10f * Mathf.Max(0f, q - TsQ) * Mathf.Max(0f, q - TsQ) + 0.5f * q + 0.2f * md;", "+ (b == 13 ? TsBaseQ : 10f) * Mathf.Max(0f, q - TsQ) * Mathf.Max(0f, q - TsQ) + 0.5f * q + 0.2f * md;")
R("public static float HsPenW = 10f,", "public static float TsBaseQ = 2f, TsRange = 50f; public static float HsPenW = 10f,")
R("for (int k = 0; k < 4; k++) { lo[k] = th0[k] - 50f; hi[k] = th0[k] + 50f; } lo[4] = 0f; hi[4] = right ? 0f : GfCupMax;", "for (int k = 0; k < 4; k++) { lo[k] = th0[k] - TsRange; hi[k] = th0[k] + TsRange; } lo[4] = 0f; hi[4] = right ? 0f : GfCupMax;")
open(p, 'w', encoding='utf-8', newline='').write(s); print('patched')
