p = 'Assets/FreeRoam/OwnHands.cs'; s = open(p, encoding='utf-8').read()
def rep(a, b, n=1):
    global s
    assert s.count(a) == n, (s.count(a), a); s = s.replace(a, b)
rep('vMidC = basePiv.TransformVector(new Vector3(-0.11f, 0f, 0f))', 'vMidC = basePiv.TransformVector(MidC)')
rep('float wl = Sm(wb, 0.28f, 0.8f); Vector3 anchor = chAnchor;', 'float wl = Sm(wb, ChWlA, ChWlB); Vector3 anchor = chAnchor;')
rep('Sm(wb, 0.45f, 0.75f)', 'Sm(wb, ChCloseA, ChCloseB)', 2)
rep('Sm(wb, 0f, 0.25f) * (1f - Sm(wb, 0.45f, 0.7f))', 'Sm(wb, 0f, 0.25f) * (1f - Sm(wb, ChOpenA, ChOpenB))')
rep('public static Vector3 MagIn =', 'public static Vector3 MidC = new Vector3(-0.11f, 0f, 0f); public static float ChWlA = 0.28f, ChWlB = 0.8f, ChCloseA = 0.45f, ChCloseB = 0.75f, ChOpenA = 0.45f, ChOpenB = 0.7f; public static Vector3 MagIn =')
open(p, 'w', encoding='utf-8').write(s)
print('patched')
