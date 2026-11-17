p = 'Assets/FreeRoam/OwnHandsGripFit.cs'; s = open(p, encoding='utf-8').read()
def rep(a, b, n=1):
    global s
    assert s.count(a) == n, (s.count(a), a); s = s.replace(a, b)
rep('    public static float ChWristMax = 46f;\n', '''    public static float ChWristMax = 46f, ChTop = 0.012f, ChTopW = 4f, ChMidW = 1.5f;   /* ChTop: no part of the hand may be higher than this (m, gun up, from the handle anchor): the hand reaches the handle through the gap BELOW the scope tube (user, 2026-11-15) */
    public string ChProbe()   /* test hook: metal along gun up / left from the handle anchor (finds the handle top and the scope tube) and the top of the hand */
    {
        testSurfs = allSurfs(); Vector3 anchor = holder.TransformPoint(av.SarChargeHandH), up = basePiv.up, rt = basePiv.right; var sb = new System.Text.StringBuilder("up:");
        for (int i = -15; i <= 40; i++) sb.Append(" " + (i * 2) + ":" + (SD(anchor + up * (i * 0.002f)) * 1000f).ToString("F0"));
        sb.Append("\\nright at +10mm up:"); for (int i = -20; i <= 20; i++) sb.Append(" " + (i * 2) + ":" + (SD(anchor + up * 0.010f + rt * (i * 0.002f)) * 1000f).ToString("F0"));
        float top = -1f, lo = 1f, mnx = 1f, mxx = -1f; for (int g = 0; g < 6; g++) { var l = hL.skin.byGroup[g]; for (int j = 0; j < l.Count; j += 3) { Vector3 v = VW(hL, l[j]) - anchor; float y = Vector3.Dot(v, up), x = Vector3.Dot(v, rt); if (y > top) top = y; if (y < lo) lo = y; if (x < mnx) mnx = x; if (x > mxx) mxx = x; } }
        sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, "\\nhand up {0:F0}..{1:F0} right {2:F0}..{3:F0} mm; lossyScale {4:F3}", lo * 1000f, top * 1000f, mnx * 1000f, mxx * 1000f, basePiv.lossyScale.x)); return sb.ToString();
    }
    public string SetChargeHold(Vector3 wrist, Vector3 fwd, Vector3 dorsal) { gpCharge.wrist = wrist; gpCharge.fwd = fwd.normalized; gpCharge.dorsal = Vector3.ProjectOnPlane(dorsal, fwd).normalized; return "set"; }
''')
rep('float wr1 = wristDeg(); testSurfs = all;', 'float wr1 = wristDeg(); testSurfs = all; PlaceHand(h, -1f, ShoulderL, w, f, d); UpdateM(h);\n            float top = -1f; for (int g = 0; g < 6; g++) { var l = h.skin.byGroup[g]; for (int j = 0; j < l.Count; j += 3) { float y = Vector3.Dot(VW(h, l[j]) - anchor, upW); if (y > top) top = y; } }\n            float mid = 1f; for (int b = 5; b <= 6; b++) { var ll = h.skin.byBone[b]; for (int j = 0; j < ll.Count; j += 2) { Vector3 pt = VW(h, ll[j]); if (all.Count > 2 && all[2].NearC(pt, 0.03f) && all[2].SignedNear(pt, out float dd) && Mathf.Abs(dd) < mid) mid = Mathf.Abs(dd); } }')
rep('float cost = 2f * wrx * wrx + 3f * pen0', 'float cost = ChTopW * Mathf.Max(0f, (top - ChTop) * 1000f) + ChMidW * Mathf.Max(0f, Mathf.Min(mid, 0.03f) * 1000f - 1.5f) + 2f * wrx * wrx + 3f * pen0')
rep('Vector3 anchor = holder.TransformPoint(av.SarChargeHandH), pullW = basePiv.TransformVector(pull);\n        float[] m0', 'Vector3 anchor = holder.TransformPoint(av.SarChargeHandH), pullW = basePiv.TransformVector(pull), upW = basePiv.up;\n        float[] m0')
rep('"{0} cost {1:F1} in(rest)', '"{0} top " + (top * 1000f).ToString("F0") + " mid " + (mid * 1000f).ToString("F1") + " cost {1:F1} in(rest)')
open(p, 'w', encoding='utf-8').write(s)
print('patched')
