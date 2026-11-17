import re
def patch(p, reps):
    s = open(p, encoding='utf-8').read()
    for a, b, n in reps:
        assert s.count(a) == n, (s.count(a), a); s = s.replace(a, b)
    open(p, 'w', encoding='utf-8').write(s)
patch('Assets/FreeRoam/ArtistView.cs', [('public static Vector3 DropSide = new Vector3(0.3f, 0f, 0f);', 'public static Vector3 DropSide = new Vector3(0.5f, 0f, 0f);', 1)])
s = open('Assets/FreeRoam/OwnHands.cs', encoding='utf-8').read()
i = s.index('var list = h.skin.byGroup[6]; int cnt = list.Count;'); j = s.index('return worst * 1000f;', i)
blk = s[i:j]; assert blk.count('0.0004f') == 6, blk.count('0.0004f'); s = s[:i] + blk.replace('0.0004f', 'ArmGap') + s[j:]
a = 'bool busy = handling != null && handling();'; assert s.count(a) == 1
s = s.replace(a, a + ' ArmGap = busy ? ArmGapBusy : 0.0004f;   /* while the rifle is handled (reload) the forearm keeps a few mm off the metal: resting 0.4 mm off the stock, each jolt of the rifle put it 1-4 mm inside for a frame */')
a = 'static readonly int[] ArmGroups'; assert s.count(a) == 1
s = s.replace(a, 'public static float ArmGap = 0.0004f, ArmGapBusy = 0.004f;\n    ' + a)
open('Assets/FreeRoam/OwnHands.cs', 'w', encoding='utf-8').write(s)
# the elbow tuck must not pull the forearm back onto the metal that the swing (FixArm) just cleared: the two settled with the arm grazing the stock
patch('Assets/FreeRoam/OwnHandsBody.cs', [('h.autoRoll = Mathf.MoveTowards(keep, bestA, AutoElbowRate * Time.deltaTime);\n        PlaceHand(h, side, shoulderCam, wrist, fwd, dor);',
 'h.autoRoll = Mathf.MoveTowards(keep, bestA, AutoElbowRate * Time.deltaTime);\n        PlaceHand(h, side, shoulderCam, wrist, fwd, dor);\n        if (h.roll != 0f && h.autoRoll != keep && solved && testSurfs.Count > 0 && ArmScore(h) > 0.0006f) { h.autoRoll = keep; PlaceHand(h, side, shoulderCam, wrist, fwd, dor); }', 1)])
print('patched')
