p = 'Assets/FreeRoam/OwnHandsGripFit.cs'; s = open(p, encoding='utf-8').read()
def rep(a, b, n=1):
    global s
    assert s.count(a) == n, (s.count(a), a); s = s.replace(a, b)
rep('public static float MagHandGap = 0.006f, MagFingerW = 2f, MagPalmW = 2f;', 'public static float MagHandGap = 0.006f, MagFingerW = 2f, MagPalmW = 2f, MagFarWrist = 42f; public static Vector3 MagFar;   /* MagFar: from the magazine well to the pouch (gun space, m; zero = not judged). The hold is also judged by the wrist angle it gives THERE, with the best elbow: a hold fitted only at the rifle gave a 58 degree wrist at the pouch */')
rep('magC += MagPalmW * Mathf.Max(0f, pd * 1000f - 1.5f); fgs += " palm " + (pd * 1000f).ToString("F1"); }',
    'magC += MagPalmW * Mathf.Max(0f, pd * 1000f - 1.5f); fgs += " palm " + (pd * 1000f).ToString("F1");\n'
    '                if (MagFar.sqrMagnitude > 1e-6f) { float keepRoll = h.autoRoll, bestT = 999f; Vector3 wf = w + basePiv.TransformVector(MagFar); for (int a = -90; a <= 150; a += 20) { h.autoRoll = a; PlaceHand(h, -1f, ShoulderL, wf, f, d); if (ArmBodyPen(h, wf) > 0f) continue; float t = wristDeg(); if (t < bestT) bestT = t; } h.autoRoll = keepRoll; PlaceHand(h, -1f, ShoulderL, w, f, d); UpdateM(h); float ex = Mathf.Max(0f, bestT - MagFarWrist); magC += 2f * ex * ex; fgs += " wrist at pouch " + bestT.ToString("F0"); } }')
open(p, 'w', encoding='utf-8').write(s)
p = 'Assets/FreeRoam/OwnHands.cs'; s = open(p, encoding='utf-8').read()
rep('" L " + TraceMin(hL) + " | fixR roll "', '" L " + TraceMin(hL) + " Lroll " + hL.roll.ToString("F0") + " Lauto " + hL.autoRoll.ToString("F0") + " Lwrist " + Vector3.Angle(hL.palm.forward, (hL.palm.position - hL.palm.forward * 0.05f) - hL.fA.position).ToString("F0") + " | fixR roll "')
open(p, 'w', encoding='utf-8').write(s)
print('patched')
