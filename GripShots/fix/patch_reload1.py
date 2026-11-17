p = 'Assets/FreeRoam/OwnHands.cs'; s = open(p, encoding='utf-8').read()
def rep(a, b, n=1):
    global s
    assert s.count(a) == n, (s.count(a), a); s = s.replace(a, b)
rep('vMagIn * ((1f - Sm(wm, 0.8f, 1f)) * wl)', 'vMagIn * ((1f - Sm(wm, MagInA, MagInB)) * wl)')
rep('Mathf.Max(Sm(wm, 0.6f, 0.97f), Sm(wb, 0.45f, 0.75f))', 'Mathf.Max(Sm(wm, MagCloseA, MagCloseB), Sm(wb, 0.45f, 0.75f))', 2)
rep(' hL.t0 = Mathf.Lerp(hL.t0, hL.t0 + 12f, open); hL.t1 = Mathf.Lerp(hL.t1, 5f, open); hL.Apply(); }', ' hL.Apply(); }   /* the travel pose of the thumb is ThOpenL (above): the old extra opening was tuned for an older thumb hold */')
rep('public static float ThOpenAt = 0.06f;', 'public static float ThOpenAt = 0.06f, MagInA = 0.8f, MagInB = 1f, MagCloseA = 0.6f, MagCloseB = 0.97f;')
open(p, 'w', encoding='utf-8').write(s)
p = 'Assets/FreeRoam/OwnHandsGripFit.cs'; s = open(p, encoding='utf-8').read()
a = '    public string SetThumb(int mode,'
assert s.count(a) == 1
s = s.replace(a, '''    // support thumb, travel pose: the thumb angles near its handguard hold that keep the whole thumb clear of the gun by 'want' mm with the hand still seated (run frozen at rest, skin correction off)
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
''' + a, 1)
open(p, 'w', encoding='utf-8').write(s)
print('patched')
