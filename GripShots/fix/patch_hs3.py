p = 'Assets/FreeRoam/OwnHandsGripFit.cs'; s = open(p, encoding='utf-8').read()
i0 = s.index("    void HsClose("); i1 = s.index("    // x: 0-2 wrist offset")
s = s[:i0] + """    // the joint is turned to the most closed angle at which the bones it carries are still outside the gun (a finger closing until it meets the metal)
    void HsClose(Hand h, float[] arr, int i, float lo, float hi, int b0, int b1, float zmin)
    {
        float a = hi, step = 4f; arr[i] = a; h.Apply(); UpdateM(h);
        while (a > lo && HsMin(h, b0, b1, 2, zmin) < 0.0003f) { a = Mathf.Max(lo, a - step); arr[i] = a; h.Apply(); UpdateM(h); }
        if (a < hi) for (int r = 0; r < 3; r++) { step *= 0.5f; float n = Mathf.Min(hi, a + step); arr[i] = n; h.Apply(); UpdateM(h); if (HsMin(h, b0, b1, 2, zmin) >= 0.0003f) a = n; }
        arr[i] = a; h.Apply(); UpdateM(h);
    }
""" + s[i1:]
a = "float old = x[k]; x[k] = old + sg * st[k]; float c2 = HsEval(h, gp, x, thc, false, null);"
assert a in s
s = s.replace(a, "float old = x[k]; x[k] = Mathf.Clamp(old + sg * st[k], k < 3 ? -1.3f * HsPos : -1.3f * HsRot, k < 3 ? 1.3f * HsPos : 1.3f * HsRot); if (x[k] == old) continue; float c2 = HsEval(h, gp, x, thc, false, null);")
open(p, 'w', encoding='utf-8', newline='').write(s); print('patched')
