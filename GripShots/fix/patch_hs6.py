p = 'Assets/FreeRoam/OwnHandsGripFit.cs'; s = open(p, encoding='utf-8').read()
a = "        { float ang = Vector3.Angle(basePiv.InverseTransformDirection(h.thumb2.forward), Vector3.forward)"
assert a in s
s = s.replace(a, "        { Vector3 pad = basePiv.InverseTransformPoint(h.thumb2.TransformPoint(new Vector3(0f, 0f, 0.040f))) * 1000f, kn = basePiv.InverseTransformPoint(h.thumb2.position) * 1000f; float ex = Mathf.Max(0f, pad.x + TsSideX), ek = Mathf.Max(0f, kn.x + TsSideX - 14f); cost += 5f * (ex * ex + ek * ek); }   // the thumb wraps to the gun's left side (both hands): its pad and its knuckle stay left of the grip / the handguard\n" + a)
a = "public static float TsBaseQ = 2f,"
assert a in s
s = s.replace(a, "public static float TsSideX = 22f; public static float TsBaseQ = 2f,")
open(p, 'w', encoding='utf-8', newline='').write(s); print('patched')
