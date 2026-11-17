p = 'Assets/FreeRoam/OwnHandsGripFit.cs'; s = open(p, encoding='utf-8').read()
i0 = s.index("    // a finger joint closing until it meets the metal"); i1 = s.index("    // thumb by aim:")
s = s[:i0] + """    // a finger joint closing until it meets the metal: the most closed angle in [lo, hi] at which the bones it carries are outside the gun (if there is none, the angle that is least inside)
    void HsClose(Hand h, float[] arr, int i, float lo, float hi, int b0, int b1, float zmin)
    {
        System.Func<float, float> m = v => { arr[i] = v; h.Apply(); UpdateM(h); return HsMin(h, b0, b1, 2, zmin); };
        float a = hi, best = lo, bm = -1f; bool got = false;
        for (; a >= lo - 0.01f; a -= 3f) { float d = m(a); if (d >= 0.0003f) { got = true; break; } if (d > bm) { bm = d; best = a; } }
        if (got) { float step = 3f; for (int r = 0; r < 3; r++) { step *= 0.5f; if (a + step <= hi && m(a + step) >= 0.0003f) a += step; } } else a = best;
        arr[i] = a; h.Apply(); UpdateM(h);
    }
""" + s[i1:]
a = "HsClose(h, h.mcp, i, 0f, 95f, b, b, McpBack[i] + 0.010f); HsClose(h, h.pip, i, 0f, 105f, b + 1, b + 2, 0.008f); HsClose(h, h.dip, i, 0f, 70f, b + 2, b + 2, 0.007f);"
assert a in s
s = s.replace(a, "HsClose(h, h.mcp, i, right ? 60f : 15f, 95f, b, b, McpBack[i] + 0.010f); HsClose(h, h.pip, i, 5f, 105f, b + 1, b + 2, 0.008f); HsClose(h, h.dip, i, 5f, 70f, b + 2, b + 2, 0.007f);")
open(p, 'w', encoding='utf-8', newline='').write(s); print('patched')
