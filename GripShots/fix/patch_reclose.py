p='Assets/FreeRoam/OwnHandsGripFit.cs'; s=open(p,encoding='utf-8').read()
a="        float d = SD(w); Vector3 g = basePiv.InverseTransformPoint(w); float a = gfMode == 0 ?"
assert a in s
s=s.replace(a,"        float d = SD(w); if (gfMode >= 2) return d; Vector3 g = basePiv.InverseTransformPoint(w); float a = gfMode == 0 ?")
add=r'''
    // the magazine ("M") and charging-handle ("C") holds after a change to the hand itself: the palm stays where it was fitted, each finger joint is re-seated near its fitted angle
    // (opened until it is out of the metal, or closed by up to 25 degrees until it meets it). Run in the reload pose. Leaves the result in the hold; nothing is saved.
    public string HandReclose(string which)
    {
        var gp = which == "M" ? gpMag : gpCharge; var h = hL; gfMode = which == "M" ? 2 : 3; testSurfs = allSurfs(); Transform at = which == "M" ? av.SarMagT : av.SarChargeT;
        PlaceHand(h, -1f, ShoulderL, at.position + basePiv.TransformVector(gp.wrist), basePiv.TransformDirection(gp.fwd).normalized, basePiv.TransformDirection(gp.dorsal).normalized);
        for (int i = 0; i < 4; i++) { h.mcp[i] = gp.mcp[i]; h.pip[i] = gp.pip[i]; h.dip[i] = gp.dip[i]; h.fy[i] = gp.fy[i]; }
        h.t0 = gp.th[0]; h.t1 = gp.th[1]; h.t2 = gp.th[2]; h.t3 = gp.th.Length > 3 ? gp.th[3] : 0f; h.cup = gp.th.Length > 4 ? gp.th[4] : 0f; h.Apply(); UpdateM(h); var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 4; i++)
        {
            int b = 3 * i + 1; HsAdjust(h, h.mcp, i, 0f, 90f, b, b + 2, McpBack[i] + 0.010f); HsAdjust(h, h.pip, i, 0f, 105f, b + 1, b + 2, 0.008f); HsAdjust(h, h.dip, i, 0f, 70f, b + 2, b + 2, 0.007f);
            sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, " f{0}: {1:F0}/{2:F0}/{3:F0} -> {4:F0}/{5:F0}/{6:F0} min {7:F1}", i, gp.mcp[i], gp.pip[i], gp.dip[i], h.mcp[i], h.pip[i], h.dip[i], HsMin(h, b, b + 2, 1) * 1000f));
            gp.mcp[i] = h.mcp[i]; gp.pip[i] = h.pip[i]; gp.dip[i] = h.dip[i];
        }
        sb.Append(" | palm min " + (HsMin(h, 0, 0, 1) * 1000f).ToString("F1") + " thumb min " + (HsMin(h, 13, 14, 1) * 1000f).ToString("F1")); return sb.ToString();
    }
    void HsAdjust(Hand h, float[] arr, int i, float lo, float hi, int b0, int b1, float zmin)
    {
        float a0 = Mathf.Clamp(arr[i], lo, hi), a = a0; System.Func<float, bool> free = v => { arr[i] = v; h.Apply(); UpdateM(h); return HsMin(h, b0, b1, 1, zmin) >= 0.0004f; };
        if (free(a0)) { float last = a0; bool hit = false; for (float v = a0 + 1.5f; v <= Mathf.Min(hi, a0 + 25f); v += 1.5f) { if (!free(v)) { hit = true; break; } last = v; } a = hit ? last : a0; }
        else { for (float v = a0 - 1.5f; v >= Mathf.Max(lo, a0 - 45f); v -= 1.5f) if (free(v)) { a = v; break; } }
        arr[i] = a; h.Apply(); UpdateM(h);
    }
}'''
i=s.rindex('}'); s=s[:i]+add.lstrip('\n')+'\n'
open(p,'w',encoding='utf-8',newline='').write(s); print('patched')
