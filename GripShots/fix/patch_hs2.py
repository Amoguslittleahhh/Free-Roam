p = 'Assets/FreeRoam/OwnHandsGripFit.cs'; s = open(p, encoding='utf-8').read()
def R(a, b):
    global s
    assert a in s, a
    s = s.replace(a, b)
R("float HsMin(Hand h, int b0, int b1, int stride) { float mn = 1f; for (int b = b0; b <= b1; b++) { var l = h.skin.byBone[b]; for (int j = 0; j < l.Count; j += stride) { float d = HsSD(VW(h, l[j])); if (d < mn) mn = d; } } return mn; }",
  "float HsMin(Hand h, int b0, int b1, int stride, float zmin = -1f)   /* zmin: skip the skin this close (m, along the bone) to the bone's own joint: it barely moves when the joint turns and is on the gun already */\n    { float mn = 1f; var sk = h.skin; for (int b = b0; b <= b1; b++) { var l = sk.byBone[b]; for (int j = 0; j < l.Count; j += stride) { int vi = l[j]; if (zmin > -1f && b == b0) { bool skip = false; for (int k = 0; k < 4; k++) if (sk.fb[4 * vi + k] == b) { skip = sk.fp0[4 * vi + k].z < zmin; break; } if (skip) continue; } float d = HsSD(VW(h, vi)); if (d < mn) mn = d; } } return mn; }")
R("void HsClose(Hand h, float[] arr, int i, float lo, float hi, int b0, int b1)", "void HsClose(Hand h, float[] arr, int i, float lo, float hi, int b0, int b1, float zmin)")
R("while (a > lo && HsMin(h, b0, b1, 2) < 0.0004f)", "while (a > lo && HsMin(h, b0, b1, 2, zmin) < 0.0004f)")
R("if (HsMin(h, b0, b1, 2) < 0.0004f) { arr[i] = a; break; }", "if (HsMin(h, b0, b1, 2, zmin) < 0.0004f) { arr[i] = a; break; }")
R("HsClose(h, h.mcp, i, 0f, 95f, b, b); HsClose(h, h.pip, i, 0f, 105f, b + 1, b + 2); HsClose(h, h.dip, i, 0f, 70f, b + 2, b + 2);",
  "HsClose(h, h.mcp, i, 0f, 95f, b, b, McpBack[i] + 0.010f); HsClose(h, h.pip, i, 0f, 105f, b + 1, b + 2, 0.008f); HsClose(h, h.dip, i, 0f, 70f, b + 2, b + 2, 0.007f);")
R("cost += 3f * pen;", "cost += HsPenW * pen;")
R("public static float HsPos = 0.012f,", "public static float HsPenW = 10f, TsFwd = 0.5f, TsFwdMax = 30f; public static float HsPos = 0.012f,")
R("        for (int k = 0; k < 5; k++) cost += TsNat * (p[k] - p0[k]) * (p[k] - p0[k]);\n        return cost;",
  "        for (int k = 0; k < 5; k++) cost += TsNat * (p[k] - p0[k]) * (p[k] - p0[k]);\n        { float ang = Vector3.Angle(basePiv.InverseTransformDirection(h.thumb2.forward), Vector3.forward), ex = Mathf.Max(0f, ang - (gfMode == 0 ? TsFwdMax : TsFwdMax + 15f)); cost += TsFwd * ex * ex; if (sb != null) sb.Append(\" thumb fwd \" + ang.ToString(\"F0\")); }   // the thumb lies forward along the gun (both hands), not across or down it\n        return cost;")
open(p, 'w', encoding='utf-8', newline='').write(s); print('patched')
