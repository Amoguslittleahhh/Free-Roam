p = 'Assets/FreeRoam/OwnHandsGripFit.cs'; s = open(p, encoding='utf-8').read()
a = "float HsSD(Vector3 w) { float d = SD(w); Vector3 g = basePiv.InverseTransformPoint(w); float a = gfMode == 0 ? Mathf.Min(PostSD(g), TrigSD(g)) : GuardSD(g); return a < -0.001f ? Mathf.Min(d, a) : d; }"
assert a in s
s = s.replace(a, """// distance used by the searches: the real mesh, with its sign checked against the analytic shapes. The mesh test calls open air next to the thin open shells 'deep inside' (behind the top of the grip it said 39 mm inside:
    // that kept every thumb search away from where the web of the thumb belongs), so a mesh answer deeper than 6 mm counts only where the analytic shape agrees.
    float HsSD(Vector3 w)
    {
        float d = SD(w); Vector3 g = basePiv.InverseTransformPoint(w); float a = gfMode == 0 ? Mathf.Min(Mathf.Min(PostSD(g), TrigSD(g)), 0.010f - g.y) : GuardSD(g);
        if (d < -0.006f) return a > 0f ? Mathf.Min(-d, a) : a;
        return a < -0.001f ? Mathf.Min(d, a) : d;
    }""")
open(p, 'w', encoding='utf-8', newline='').write(s); print('patched')
