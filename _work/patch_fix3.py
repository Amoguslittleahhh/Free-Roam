def rw(p, f):
    s = open(p, encoding='utf-8').read(); s2 = f(s); assert s2 != s, p; open(p, 'w', encoding='utf-8', newline='').write(s2)
G = 'Assets/FreeRoam/Game/'
def R(s, a, b, cnt=1):
    assert a in s, a[:90]; return s.replace(a, b, cnt)

def cr(s):
    s = R(s, '''                calls.Add(new Call { at = Time.time + Random.Range(10f, 30f), caller = h, level = lvl, where = at });
                if (Stars > 0) Raise(Mathf.Max(lvl, Stars), at, false);   // already wanted: it adds up''', '''                // already wanted: the police are already on it, a new crime counts at its own level straight away
                if (Stars > 0) Raise(lvl, at, false);
                else calls.Add(new Call { at = Time.time + Random.Range(10f, 30f), caller = h, level = lvl, where = at });''')
    s = R(s, '''        var partner = Human.Create(Root, v.transform.TransformPoint(new Vector3(-(v.S.W * 0.5f + 0.6f) * (City.LeftHandTraffic ? 1 : -1), 0, 0)), look, "Officer");''', '''        float driverSide = Mathf.Sign(v.transform.InverseTransformPoint(v.DoorPoint).x);   // the partner gets out on the other side
        var partner = Human.Create(Root, v.transform.TransformPoint(new Vector3(-driverSide * (v.S.W * 0.5f + 0.6f), 0, 0)), look, "Officer");''')
    s = R(s, "        if (Stars >= 4 && heli == null) heli = Heli.Create(Root, pp + new Vector3(300f, 120f, 300f));", "        if (Stars >= 4 && heli == null) heli = Heli.Create(Root, pp + new Vector3(300f, 120f, 300f));\n        else if (Stars >= 4 && heli != null) heli.Resume();   // a helicopter that was leaving turns back")
    s = R(s, "    public void Leave() { leaving = true; }", "    public void Leave() { leaving = true; }\n    public void Resume() { leaving = false; }")
    s = R(s, "    public void Damage(float e)\n    {", "    public void Damage(float e, Human attacker = null)\n    {")
    s = R(s, "            Crime.Report(Crime.Kind.KillCop, transform.position, Player.I.body);", "            if (attacker != null && attacker.IsPlayer) Crime.Report(Crime.Kind.KillCop, transform.position, attacker);   // only the player's own fire makes it the player's crime")
    return s
rw(G + 'Crime.cs', cr)

def pl(s):
    s = R(s, "        if (car != null) { car.PlayerDriving = false; car = null; transform.SetParent(Game.Root, true); }", "        if (car != null) { car.PlayerDriving = false; car.throttle = 0f; car.steer = 0f; car.brake = 1f; car.handbrake = true; car = null; transform.SetParent(Game.Root, true); }   // nobody is on the pedals any more")
    s = R(s, "            d.transform.position = best.DoorPoint + best.transform.right * 0.8f; d.transform.rotation = Quaternion.LookRotation(best.transform.right);", "            Vector3 outward = best.transform.right * Mathf.Sign(best.transform.InverseTransformPoint(best.DoorPoint).x);   // away from the driver's door\n            d.transform.position = best.DoorPoint + outward * 0.8f; d.transform.rotation = Quaternion.LookRotation(outward);")
    return s
rw(G + 'Player.cs', pl)

rw(G + 'Human.cs', lambda s: R(s, "        if (Dead) Ragdoll(dir * Mathf.Sqrt(2f * Mathf.Max(energyJ, 1f) * 0.004f) * 3f, point, col.attachedRigidbody);", "        if (Dead && !Seated) Ragdoll(dir * Mathf.Sqrt(2f * Mathf.Max(energyJ, 1f) * 0.004f) * 3f, point, col.attachedRigidbody);   // killed in a seat: slumps there"))

def we(s):
    s = R(s, '''                bool stopped = false;
                for (int k = 0; k < n && !stopped; k++)
                {
                    var hit = hits[k];
                    var hm = hit.collider.GetComponentInParent<Human>();''', '''                bool stopped = false; Human lastHm = null; Vehicle lastVeh = null;
                for (int k = 0; k < n && !stopped; k++)
                {
                    var hit = hits[k];
                    var hm = hit.collider.GetComponentInParent<Human>();
                    // one hit per person and per vehicle on each piece of the path (their several colliders lie along the same line)
                    if (hm != null && hm == lastHm) continue;
                    var hv = hm == null ? hit.collider.GetComponentInParent<Vehicle>() : null;
                    if (hv != null && hv == lastVeh) continue;
                    if (hm != null) lastHm = hm;
                    if (hv != null) lastVeh = hv;''')
    s = R(s, "        if (heli != null) { heli.Damage(E); ", "        if (heli != null) { heli.Damage(E, p.owner); ")
    return s
rw(G + 'Weapons.cs', we)

def pe(s):
    s = R(s, "        float S0 = Mathf.Repeat(before, 160f), S1 = Mathf.Repeat(s, 160f);", "        float per = 4f * City.BLOCK, S0 = Mathf.Repeat(before, per), S1 = Mathf.Repeat(s, per);")
    s = R(s, "            float cs = c * 40f;", "            float cs = c * City.BLOCK;")
    s = R(s, "            if (!passed || Mathf.Abs(Mathf.DeltaAngle(lastCorner * 2.25f, cs * 2.25f)) < 1f) continue;", "            if (!passed || Mathf.Abs(Mathf.DeltaAngle(lastCorner * 360f / per, cs * 360f / per)) < 1f) continue;")
    s = R(s, "        crossBlock = nb; crossS = nc * 40f;", "        crossBlock = nb; crossS = nc * City.BLOCK;")
    s = R(s, "        if (m == dz0) s = Mathf.Clamp(p.x - b.x0, 0, 40); else if (m == dx1) s = 40 + Mathf.Clamp(p.z - b.z0, 0, 40); else if (m == dz1) s = 80 + Mathf.Clamp(b.x1 - p.x, 0, 40); else s = 120 + Mathf.Clamp(b.z1 - p.z, 0, 40);", "        float B = City.BLOCK;\n        if (m == dz0) s = Mathf.Clamp(p.x - b.x0, 0, B); else if (m == dx1) s = B + Mathf.Clamp(p.z - b.z0, 0, B); else if (m == dz1) s = 2 * B + Mathf.Clamp(b.x1 - p.x, 0, B); else s = 3 * B + Mathf.Clamp(b.z1 - p.z, 0, B);")
    return s
rw(G + 'Peds.cs', pe)

def cp(s):
    s = R(s, "var hubs = new Vector3[4]; var radii = new float[4]; var outer = new float[4];", "var hubs = new Vector3[4]; var radii = new float[4]; var outer = new float[4]; var width = new float[4];")
    s = R(s, "            radii[q] = c.size.y * 0.5f; outer[q] = Mathf.Abs(c.center.x) + c.extents.x;", "            radii[q] = c.size.y * 0.5f; outer[q] = Mathf.Abs(c.center.x) + c.extents.x; width[q] = c.size.x;")
    s = R(s, "InWheel(p.v[ix[i]], hubs[q], outer[q], radii[q], q) && InWheel(p.v[ix[i + 1]], hubs[q], outer[q], radii[q], q) && InWheel(p.v[ix[i + 2]], hubs[q], outer[q], radii[q], q)", "InWheel(p.v[ix[i]], hubs[q], outer[q], radii[q], q, width[q]) && InWheel(p.v[ix[i + 1]], hubs[q], outer[q], radii[q], q, width[q]) && InWheel(p.v[ix[i + 2]], hubs[q], outer[q], radii[q], q, width[q])")
    s = R(s, "    static bool InWheel(Vector3 p, Vector3 hub, float xo, float r, int q)", "    static bool InWheel(Vector3 p, Vector3 hub, float xo, float r, int q, float w)")
    s = R(s, "        if (ax < xo - 0.34f || ax > xo + 0.02f) return false;", "        if (ax < xo - Mathf.Max(0.34f, w + 0.06f) || ax > xo + 0.02f) return false;   // the whole tyre and rim, however wide")
    return s
rw('Assets/FreeRoam/Editor/CarPrep.cs', cp)
print('part3 ok')
