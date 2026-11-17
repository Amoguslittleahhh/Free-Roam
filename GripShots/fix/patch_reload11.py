p = 'Assets/FreeRoam/ArtistView.cs'; s = open(p, encoding='utf-8').read()
def rep(a, b, n=1):
    global s
    assert s.count(a) == n, (s.count(a), a); s = s.replace(a, b)
rep('public static float DropAxisV = 0.9f; public static Vector3 DropSide = Vector3.zero;', 'public static float DropAxisV = 0f; public static Vector3 DropSide = new Vector3(0.3f, 0f, 0f);')
open(p, 'w', encoding='utf-8').write(s)
p = 'Assets/FreeRoam/OwnHands.cs'; s = open(p, encoding='utf-8').read()
# the palm-gap term kept the arm "not clear" for as long as the palm was more than 1.2 mm off the part (8 mm on the magazine): an elbow search every 90 frames that could not change the gap, and on numeric noise jumped the elbow 110 degrees for a frame
rep('return worst * 1000f + Mathf.Max(0f, pm - 0.0012f) * 10f;', 'return worst * 1000f;')
open(p, 'w', encoding='utf-8').write(s)
print('patched')
