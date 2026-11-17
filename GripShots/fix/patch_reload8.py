p = 'Assets/FreeRoam/OwnHandsGripFit.cs'; s = open(p, encoding='utf-8').read()
def rep(a, b, n=1):
    global s
    assert s.count(a) == n, (s.count(a), a); s = s.replace(a, b)
# palm contact for the magazine hold (without it the search hooked the magazine with the fingertips and lifted the palm 13 mm off it)
rep('clr = rClear(); magC += 6f * Mathf.Max(0f, (MagHandGap - clr) * 1000f); }',
    'clr = rClear(); magC += 6f * Mathf.Max(0f, (MagHandGap - clr) * 1000f); float pd = 0.03f; { var ll = h.skin.byBone[0]; for (int j = 0; j < ll.Count; j += 2) { Vector3 pt = VW(h, ll[j]); if (tgt != null && tgt.NearC(pt, 0.03f) && tgt.SignedNear(pt, out float dd) && Mathf.Abs(dd) < pd) pd = Mathf.Abs(dd); } } magC += MagPalmW * Mathf.Max(0f, pd * 1000f - 1.5f); fgs += " palm " + (pd * 1000f).ToString("F1"); }')
rep('public static float MagHandGap = 0.006f, MagFingerW = 2f;', '''public static float MagHandGap = 0.006f, MagFingerW = 2f, MagPalmW = 2f;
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
        for (int n = 0; n < samples; n++) { for (int k = 0; k < 4; k++) p[k] = p0[k] + ((float)rnd.NextDouble() * 2f - 1f) * range; p[2] = Mathf.Clamp(p[2], -70f, 10f); p[3] = Mathf.Clamp(p[3], -110f, 60f); float c = ev(p, false); if (c < bc) { bc = c; best = (float[])p.Clone(); } }
        float[] st = { range * 0.2f, range * 0.2f, range * 0.2f, range * 0.2f };
        for (int it = 0; it < 40; it++) { bool any = false; for (int k = 0; k < 4; k++) foreach (float sg in new[] { 1f, -1f }) { float old = best[k]; best[k] = old + sg * st[k]; float c = ev(best, false); if (c < bc - 1e-3f) { bc = c; any = true; break; } best[k] = old; } if (!any) { bool small = true; for (int k = 0; k < 4; k++) { st[k] *= 0.5f; if (st[k] > 0.3f) small = false; } if (small) break; } }
        ev(best, true); var th = new float[Mathf.Max(4, gp.th.Length)]; for (int k = 0; k < th.Length; k++) th[k] = k < 4 ? best[k] : gp.th[k]; gp.th = th; return "start " + start + "\\nbest  " + info;
    }''')
open(p, 'w', encoding='utf-8').write(s)
print('patched')
