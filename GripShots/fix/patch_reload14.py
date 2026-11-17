def patch(p, reps):
    s = open(p, encoding='utf-8').read()
    for a, b in reps:
        assert s.count(a) == 1, (s.count(a), a); s = s.replace(a, b)
    open(p, 'w', encoding='utf-8').write(s)
patch('Assets/FreeRoam/GunSurface.cs', [
 ('public GunSurface(Transform gunSpace, IEnumerable<MeshFilter> filters)\n    {', '''// An open shell (the magazine body has no bottom: the baseplate is a separate box that does not cover all of the opening) has no inside or outside near its opening: skin just below it read 12-20 mm "inside".
    // Each open edge loop is closed with a fan of triangles to its centre, so the part is a solid.
    static void CapOpen(ref Vector3[] v, ref int[] t)
    {
        var id = new Dictionary<Vector3Int, int>(); var map = new int[v.Length];
        for (int i = 0; i < v.Length; i++) { var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 20000f), Mathf.RoundToInt(v[i].y * 20000f), Mathf.RoundToInt(v[i].z * 20000f)); if (!id.TryGetValue(k, out int q)) { q = id.Count; id[k] = q; } map[i] = q; }
        var cnt = new Dictionary<long, int>(); var dir = new Dictionary<long, Vector2Int>();
        for (int i = 0; i + 2 < t.Length; i += 3) for (int e = 0; e < 3; e++) { int a = t[i + e], b = t[i + (e + 1) % 3]; int p = map[a], q = map[b]; if (p == q) continue; long k = p < q ? (long)p * 1000000 + q : (long)q * 1000000 + p; cnt[k] = cnt.TryGetValue(k, out int c) ? c + 1 : 1; dir[k] = new Vector2Int(a, b); }
        var open = new List<Vector2Int>(); foreach (var kv in cnt) if (kv.Value == 1) open.Add(dir[kv.Key]);
        if (open.Count < 3) return;
        var comp = new Dictionary<int, int>(); System.Func<int, int> find = null; find = x => { if (!comp.TryGetValue(x, out int r)) { comp[x] = x; return x; } if (r == x) return x; int rr = find(r); comp[x] = rr; return rr; };
        foreach (var e in open) { int a = find(map[e.x]), b = find(map[e.y]); if (a != b) comp[a] = b; }
        var loops = new Dictionary<int, List<Vector2Int>>(); foreach (var e in open) { int r = find(map[e.x]); if (!loops.TryGetValue(r, out var l)) loops[r] = l = new List<Vector2Int>(); l.Add(e); }
        var nv = new List<Vector3>(v); var nt = new List<int>(t);
        foreach (var l in loops.Values) { if (l.Count < 3) continue; Vector3 c = Vector3.zero; foreach (var e in l) c += v[e.x] + v[e.y]; c /= 2f * l.Count; int ci = nv.Count; nv.Add(c); foreach (var e in l) { nt.Add(e.y); nt.Add(e.x); nt.Add(ci); } }
        v = nv.ToArray(); t = nt.ToArray();
    }
    public GunSurface(Transform gunSpace, IEnumerable<MeshFilter> filters, bool capOpen = false)
    {'''),
 ('for (int i = 0; i < v.Length; i++) wv[i] = space.InverseTransformPoint(mf.transform.TransformPoint(v[i]));\n            AddPart(wv, t);',
  'for (int i = 0; i < v.Length; i++) wv[i] = space.InverseTransformPoint(mf.transform.TransformPoint(v[i]));\n            if (capOpen) CapOpen(ref wv, ref t);\n            AddPart(wv, t);')])
patch('Assets/FreeRoam/OwnHandsDump.cs', [('return new GunSurface(mt, mt.GetComponentsInChildren<MeshFilter>());', 'return new GunSurface(mt, mt.GetComponentsInChildren<MeshFilter>(), true);')])
print('patched')
