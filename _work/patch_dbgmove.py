p = 'Assets/FreeRoam/Game/Player.cs'
s = open(p, encoding='utf-8').read()
def R(a, b):
    global s
    assert a in s, a[:80]; s = s.replace(a, b, 1)
R('public static bool DbgFire; public static Vector3? DbgAim;', 'public static bool DbgFire; public static Vector3? DbgAim;\n    // test hook: x = right, y = forward input; z: 0 jog, 1 walk, 2 sprint, 3 aim (walk facing the camera)\n    public static Vector3? DbgMove;')
R('DbgFire = false; DbgAim = null; }', 'DbgFire = false; DbgAim = null; DbgMove = null; }')
R('''        if (inp.sqrMagnitude > 1f) inp.Normalize();
        aiming = mouse.rightButton.isPressed && !FirstPerson && !arms.Cur.d.melee;
        bool sprint = kb.leftShiftKey.isPressed && inp.y > 0.3f && !aiming && Stamina > 0.05f;
        bool walk = kb.leftCtrlKey.isPressed || aiming;''', '''        int dm = DbgMove.HasValue ? Mathf.RoundToInt(DbgMove.Value.z) : -1;
        if (dm >= 0) inp = new Vector2(DbgMove.Value.x, DbgMove.Value.y);
        if (inp.sqrMagnitude > 1f) inp.Normalize();
        aiming = (mouse.rightButton.isPressed || dm == 3) && !FirstPerson && !arms.Cur.d.melee;
        bool sprint = (kb.leftShiftKey.isPressed || dm == 2) && inp.y > 0.3f && !aiming && Stamina > 0.05f;
        bool walk = kb.leftCtrlKey.isPressed || dm == 1 || aiming;''')
open(p, 'w', encoding='utf-8', newline='').write(s)
print('ok')
