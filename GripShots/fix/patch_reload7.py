p = 'Assets/FreeRoam/OwnHandsGripFit.cs'; s = open(p, encoding='utf-8').read()
def rep(a, b, n=1):
    global s
    assert s.count(a) == n, (s.count(a), a); s = s.replace(a, b)
# ChargeSearch becomes a search for either reload hold: which 1 = charging handle (as before), 0 = magazine (all four fingers must lie on the magazine, the hand must stay clear of the firing hand and forearm)
rep('public string ChargeSearch(int samples, float posR, float rotR, Vector3 pull, int seed = 1)\n    {\n        var gp = gpCharge; var h = hL; gfMode = 3;',
    'public static float MagHandGap = 0.006f, MagFingerW = 2f;\n    public string ChargeSearch(int samples, float posR, float rotR, Vector3 pull, int seed = 1, int which = 1)\n    {\n        bool mag = which == 0; var gp = mag ? gpMag : gpCharge; var h = hL; gfMode = mag ? 2 : 3;')
rep('Vector3 anchor = holder.TransformPoint(av.SarChargeHandH), pullW = basePiv.TransformVector(pull), upW = basePiv.up;',
    'Vector3 anchor = holder.TransformPoint(mag ? av.SarMagHandH : av.SarChargeHandH), pullW = basePiv.TransformVector(pull), upW = basePiv.up; var tgt = mag ? magSurf : chargeSurf;\n'
    '        var rp = new List<Vector3>(); for (int g = 0; g < 6; g++) { var l = hR.skin.byGroup[g]; for (int j = 0; j < l.Count; j += 12) rp.Add(VW(hR, l[j])); } Vector3 rE = hR.fA.position, rW = hR.palm.position;   /* the firing hand and forearm: the magazine hold must stay clear of them */\n'
    '        System.Func<float> rClear = () => { float mn = 1f; for (int g = 0; g < 6; g++) { var l = h.skin.byGroup[g]; for (int j = 0; j < l.Count; j += 6) { Vector3 v = VW(h, l[j]); for (int k = 0; k < rp.Count; k++) { float dq = (v - rp[k]).sqrMagnitude; if (dq < mn * mn) mn = Mathf.Sqrt(dq); } Vector3 ab = rW - rE; float t = Mathf.Clamp01(Vector3.Dot(v - rE, ab) / ab.sqrMagnitude); float df = (v - (rE + ab * t)).magnitude - Mathf.Lerp(0.045f, 0.032f, t); if (df < mn) mn = df; } } return mn; };')
rep('if (all.Count > 2 && all[2].NearC(pt, 0.03f) && all[2].SignedNear(pt, out float dd) && Mathf.Abs(dd) < idx) idx = Mathf.Abs(dd);',
    'if (tgt != null && tgt.NearC(pt, 0.03f) && tgt.SignedNear(pt, out float dd) && Mathf.Abs(dd) < idx) idx = Mathf.Abs(dd);')
rep('if (all.Count > 2 && all[2].NearC(pt, 0.03f) && all[2].SignedNear(pt, out float dd) && Mathf.Abs(dd) < mid) mid = Mathf.Abs(dd); } }',
    'if (tgt != null && tgt.NearC(pt, 0.03f) && tgt.SignedNear(pt, out float dd) && Mathf.Abs(dd) < mid) mid = Mathf.Abs(dd); } }\n'
    '            float magC = 0f, clr = 1f; string fgs = ""; if (mag) { for (int i = 0; i < 4; i++) { float fd = 0.03f; for (int b = 3 * i + 1; b <= 3 * i + 3; b++) { var ll = h.skin.byBone[b]; for (int j = 0; j < ll.Count; j += 2) { Vector3 pt = VW(h, ll[j]); if (tgt != null && tgt.NearC(pt, 0.03f) && tgt.SignedNear(pt, out float dd) && Mathf.Abs(dd) < fd) fd = Mathf.Abs(dd); } } magC += MagFingerW * Mathf.Max(0f, fd * 1000f - 1.5f); fgs += " " + (fd * 1000f).ToString("F1"); } clr = rClear(); magC += 6f * Mathf.Max(0f, (MagHandGap - clr) * 1000f); }')
rep('float cost = ChTopW * Mathf.Max(0f, (top - ChTop) * 1000f) + ChMidW * Mathf.Max(0f, Mathf.Min(mid, 0.03f) * 1000f - 1.5f) + 2f * wrx * wrx + 3f * pen0 + 1.5f * penP + 3f * Mathf.Max(0f, Mathf.Min(idx, 0.03f) * 1000f - 1.5f)',
    'float cost = (mag ? magC : ChTopW * Mathf.Max(0f, (top - ChTop) * 1000f) + ChMidW * Mathf.Max(0f, Mathf.Min(mid, 0.03f) * 1000f - 1.5f) + 3f * Mathf.Max(0f, Mathf.Min(idx, 0.03f) * 1000f - 1.5f)) + 2f * wrx * wrx + 3f * pen0 + 1.5f * penP')
rep('"{0} top " + (top * 1000f).ToString("F0") + " mid "', '"{0}" + (mag ? " fingers-to-magazine" + fgs + " clear of firing hand " + (clr * 1000f).ToString("F1") : "") + " top " + (top * 1000f).ToString("F0") + " mid "')
open(p, 'w', encoding='utf-8').write(s)
print('patched')
