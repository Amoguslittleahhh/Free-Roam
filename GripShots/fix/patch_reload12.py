def patch(p, reps):
    s = open(p, encoding='utf-8').read()
    for a, b in reps:
        assert s.count(a) == 1, (s.count(a), a); s = s.replace(a, b)
    open(p, 'w', encoding='utf-8').write(s)
# a point outside a part's bounding box cannot be inside that part: an open-ended shell (the magazine body, open at the bottom behind its baseplate) read up to 20 mm "inside" below its opening
patch('Assets/FreeRoam/GunSurface.cs', [
 ('void Finish() { stamp = new int[tris.Count];', 'Vector3[] pMin, pMax;\n    void Finish() { pMin = new Vector3[nParts]; pMax = new Vector3[nParts]; for (int i = 0; i < nParts; i++) { pMin[i] = Vector3.one * float.MaxValue; pMax[i] = Vector3.one * float.MinValue; } foreach (var t in tris) { pMin[t.part] = Vector3.Min(pMin[t.part], Vector3.Min(t.a, Vector3.Min(t.b, t.c))); pMax[t.part] = Vector3.Max(pMax[t.part], Vector3.Max(t.a, Vector3.Max(t.b, t.c))); } stamp = new int[tris.Count];'),
 ('int pt = touched[k]; float sd = pSign[pt] * Mathf.Sqrt(pBest[pt]);', 'int pt = touched[k]; float sg = pSign[pt]; if (sg < 0f) { Vector3 mn = pMin[pt], mx = pMax[pt]; if (p.x < mn.x || p.y < mn.y || p.z < mn.z || p.x > mx.x || p.y > mx.y || p.z > mx.z) sg = 1f; } float sd = sg * Mathf.Sqrt(pBest[pt]);')])
# the elbow swing cannot move the hand: only the forearm counts for it. Fingertip touches of 0.2-0.9 mm on the charging handle and the magazine started a search that swung the elbow up to 110 degrees for a moment
patch('Assets/FreeRoam/OwnHands.cs', [('static readonly int[] ArmGroups = { 6, 0, 1, 2, 3, 4, 5 };', 'static readonly int[] ArmGroups = { 6 };')])
print('patched')
