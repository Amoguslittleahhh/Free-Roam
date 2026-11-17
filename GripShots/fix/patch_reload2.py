p = 'Assets/FreeRoam/OwnHands.cs'; s = open(p, encoding='utf-8').read()
a = '    string TraceMin(Hand h)\n'
assert s.count(a) == 1
s = s.replace(a, '''    // test hook: which straight way in to the magazine (or the charging handle) keeps the shaped support hand out of the metal. Run frozen with the hand seated on that hold, skin correction off.
    // Tries n random offsets (gun space, m) inside the box lo..hi; the hand is placed at hold + offset * s for s = 0.15..1 and its deepest point inside anything is taken. Lists the best few.
    public string PathSearch(int which, int n, Vector3 lo, Vector3 hi, int seed = 1)
    {
        testSurfs = allSurfs(); var gp = which == 1 ? gpCharge : gpMag; Vector3 anchor = holder.TransformPoint(which == 1 ? av.SarChargeHandH : av.SarMagHandH);
        Vector3 w0 = anchor + basePiv.TransformVector(gp.wrist), f = basePiv.TransformDirection(gp.fwd).normalized, d = basePiv.TransformDirection(gp.dorsal).normalized;
        System.Func<Vector3, float> pen = o => { PlaceHand(hL, -1f, ShoulderL, w0 + basePiv.TransformVector(o), f, d); UpdateM(hL); float mn = 0f; for (int g = 0; g < 6; g++) { var l = hL.skin.byGroup[g]; for (int j = 0; j < l.Count; j += 3) { float sd = SD(VW(hL, l[j])); if (sd < mn) mn = sd; } } return -mn * 1000f; };
        float[] ss = { 0.15f, 0.3f, 0.45f, 0.6f, 0.8f, 1f }; var rnd = new System.Random(seed); var top = new List<KeyValuePair<float, string>>(); float p0 = pen(Vector3.zero);
        for (int i = 0; i < n; i++)
        {
            Vector3 o = new Vector3(Mathf.Lerp(lo.x, hi.x, (float)rnd.NextDouble()), Mathf.Lerp(lo.y, hi.y, (float)rnd.NextDouble()), Mathf.Lerp(lo.z, hi.z, (float)rnd.NextDouble())); if (o.magnitude < 0.045f) continue;
            float worst = 0f, far = 0f; string prof = ""; foreach (float u in ss) { float q = pen(o * u); if (q > worst) worst = q; if (u >= 0.8f && q > far) far = q; prof += " " + q.ToString("F1"); }
            float cost = worst + 3f * far + 10f * o.magnitude; top.Add(new KeyValuePair<float, string>(cost, string.Format(System.Globalization.CultureInfo.InvariantCulture, "worst {0:F1} off ({1:F3},{2:F3},{3:F3}) along{4}", worst, o.x, o.y, o.z, prof)));
            if (top.Count > 40) { top.Sort((x, y) => x.Key.CompareTo(y.Key)); top.RemoveRange(6, top.Count - 6); }
        }
        top.Sort((x, y) => x.Key.CompareTo(y.Key)); PlaceHand(hL, -1f, ShoulderL, w0, f, d); UpdateM(hL);
        var sb = new System.Text.StringBuilder("seated " + p0.ToString("F1") + "\\n"); for (int i = 0; i < Mathf.Min(6, top.Count); i++) sb.Append(top[i].Value + "\\n"); return sb.ToString();
    }
''' + a, 1)
open(p, 'w', encoding='utf-8').write(s)
print('patched')
