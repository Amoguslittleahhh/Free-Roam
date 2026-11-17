p = 'Assets/FreeRoam/ArtistView.cs'; s = open(p, encoding='utf-8').read()
def rep(a, b, n=1):
    global s
    assert s.count(a) == n, (s.count(a), a); s = s.replace(a, b)
# the dropped magazine: it fell straight down in world space through the fingers still round it (ring finger 24 mm inside at u27). It now leaves along its own axis (the way it was pulled out of the well) and then falls.
rep('else if (aOn) { Vector3 w = holder.TransformPoint(magRestH + outP); w.y -= 6f * ts * ts + ts; w.x -= 0.3f * ts; sarMagPivot.position = w; }',
    'else if (aOn) { Vector3 w = holder.TransformPoint(magRestH + outP); float td = (u - 26f) * 3.5f / 89f; Vector3 ax = holder.TransformVector(outP).normalized; w += ax * (DropAxisV * td) + cam.transform.TransformVector(DropSide) * td + Vector3.down * (4.9f * td * td); sarMagPivot.position = w; }')
rep('public static Vector3 PouchCam', 'public static float DropAxisV = 0.9f; public static Vector3 DropSide = Vector3.zero;   /* the let-go magazine: speed along its own axis (m/s) and a sideways drift in the player\'s frame */\n    public static Vector3 PouchCam')
open(p, 'w', encoding='utf-8').write(s)
p = 'Assets/FreeRoam/OwnHands.cs'; s = open(p, encoding='utf-8').read()
rep('if (!h.fixActive) { h.fixActive = true; h.fixIter = 0;', 'if (!h.fixActive) { if (TraceOn && side < 0f) TraceLog += "FIXL " + Time.time.ToString("F2") + " score " + ArmScore(h).ToString("F4") + " body " + (ArmBodyPen(h, wrist) * 1000f).ToString("F2") + " " + TraceMin(h) + " ;"; h.fixActive = true; h.fixIter = 0;')
open(p, 'w', encoding='utf-8').write(s)
print('patched')
