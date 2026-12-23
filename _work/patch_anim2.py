def rw(p, f):
    s = open(p, encoding='utf-8').read(); s2 = f(s); assert s2 != s, p; open(p, 'w', encoding='utf-8', newline='').write(s2)
def R(s, a, b):
    assert a in s, a[:100]; return s.replace(a, b, 1)
G = 'Assets/FreeRoam/Game/'

def hu(s):
    s = R(s, '''    static RuntimeAnimatorController ctrl; static bool triedLoad;''', '''    static RuntimeAnimatorController ctrl, ctrlF; static bool triedLoad;
    static Gait gaitM, gaitF; Gait gait;
    public bool Busy => Time.time < busyUntil;   // getting up: nobody moves this body until the clip ends
    float busyUntil, airT;

    // The measured ground speed of each locomotion clip (written by MixamoSetup next to the controller), for a 1.75 m person.
    // Rings of clips around the compass (walk forward / back / left / right, and the fastest one in each direction) give the speed
    // range the animation covers in any direction; outside it the playback rate is scaled so the feet keep pace with the ground.
    class Gait
    {
        public Vector2[] walk = new Vector2[4], top = new Vector2[4];
        public static Gait Load(string res)
        {
            var ta = Resources.Load<TextAsset>(res); if (ta == null) return null;
            var d = new Dictionary<string, Vector2>();
            foreach (var line in ta.text.Split('\\n'))
            {
                var f = line.Trim().Split(' '); if (f.Length < 3) continue;
                d[f[0]] = new Vector2(float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture));
            }
            Vector2 V(string k) => d.TryGetValue(k, out var v) ? v : Vector2.zero;
            return new Gait { walk = new[] { V("walk"), V("walkback"), V("walkL"), V("walkR") }, top = new[] { V("sprint"), V("runback"), V("runL"), V("runR") } };
        }
        // the ring's speed in direction d (unit): interpolate by angle between the two ring clips either side of it
        public static float Speed(Vector2[] ring, Vector2 d)
        {
            float a = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, best1 = 999f, best2 = 999f, s1 = 0f, s2 = 0f;
            foreach (var v in ring)
            {
                if (v.sqrMagnitude < 1e-4f) continue;
                float da = Mathf.DeltaAngle(a, Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg);
                if (da >= 0 && da < best1) { best1 = da; s1 = v.magnitude; }
                if (da < 0 && -da < best2) { best2 = -da; s2 = v.magnitude; }
            }
            if (s1 == 0f) return s2; if (s2 == 0f) return s1;
            return Mathf.Lerp(s2, s1, best2 / Mathf.Max(best1 + best2, 1e-3f));
        }
    }''')
    s = R(s, '''static void ResetStatics() { ctrl = null; triedLoad = false; models.Clear(); }''', '''static void ResetStatics() { ctrl = ctrlF = null; gaitM = gaitF = null; triedLoad = false; models.Clear(); }''')
    s = R(s, '''        if (!triedLoad) { triedLoad = true; ctrl = Resources.Load<RuntimeAnimatorController>("People/People"); }''', '''        if (!triedLoad)
        {
            triedLoad = true; ctrl = Resources.Load<RuntimeAnimatorController>("People/People"); ctrlF = Resources.Load<RuntimeAnimatorController>("People/PeopleF");
            gaitM = Gait.Load("People/People_gait"); gaitF = Gait.Load("People/PeopleF_gait");
        }''')
    s = R(s, '''        anim.runtimeAnimatorController = ctrl; anim.applyRootMotion = false;''', '''        bool fem = L.female && ctrlF != null;
        anim.runtimeAnimatorController = fem ? ctrlF : ctrl; gait = fem ? gaitF : gaitM; anim.applyRootMotion = false;''')
    # getting up after a ragdoll
    s = R(s, '''        Vector3 fw = Vector3.ProjectOnPlane(hips.forward, Vector3.up); if (fw.sqrMagnitude < 0.01f) fw = transform.forward;''', '''        // lying face up or face down decides how the body gets up; it stands facing away from where its head lay (feet first) when on its back,
        // and towards where its head lay when on its front (it pushes up onto its knees)
        bool faceUp = Vector3.Dot(Vector3.Cross(uaR.position - uaL.position, head.position - hips.position), Vector3.up) > 0f;   // the chest's front normal
        Vector3 headDir = Vector3.ProjectOnPlane(head.position - hips.position, Vector3.up);
        Vector3 fw = faceUp ? -headDir : headDir; if (fw.sqrMagnitude < 0.01f) fw = transform.forward;''')
    s = R(s, '''        if (anim) { anim.enabled = true; anim.Rebind(); }''', '''        if (anim)
        {
            anim.enabled = true; anim.Rebind();
            if (mocap) { anim.Play(faceUp ? "GetUpBack" : "GetUpFront", 0, 0f); anim.Update(0f); busyUntil = Time.time + 2.2f; Velocity = Vector3.zero; }
        }''')
    # the animation drive
    s = R(s, '''            Vector3 hv = Velocity; hv.y = 0f;
            anim.SetFloat("Speed", Seated ? 0f : hv.magnitude, 0.1f, Time.deltaTime);
            anim.SetBool("Seated", Seated);''', '''            Vector3 hv = Velocity; hv.y = 0f;
            float dtA = Time.deltaTime;
            // body-frame velocity scaled to a 1.75 m person (the clips' reference); then match the clip speed to it
            Vector3 lv = transform.InverseTransformDirection(hv);
            Vector2 p = new Vector2(lv.x, lv.z) * (1.75f / H);
            float m = p.magnitude, rate = 1f;
            if (Seated || Busy || m < 0.08f) p = Vector2.zero;
            else if (gait != null)
            {
                Vector2 d = p / m;
                float w = Gait.Speed(gait.walk, d), top = Gait.Speed(gait.top, d);
                // slower than the walk clip: the same walk with a slower cadence (down to 55 %), and below that a shorter stride (blend toward standing)
                if (w > 0.1f && m < w) { rate = Mathf.Max(m / w, 0.55f); p = d * (m / rate); }
                // faster than the fastest clip: quicker cadence
                else if (top > 0.1f && m > top) { rate = Mathf.Min(m / top, 1.6f); p = d * top; }
            }
            // airborne: falling pose after a moment in the air (a step down a kerb is not a fall), landing when it ends
            airT = Grounded || Seated ? (airT > 0.6f && !Seated ? -1f : 0f) : Mathf.Max(airT, 0f) + dtA;
            if (airT < 0f) { anim.SetTrigger("Land"); airT = 0f; }
            anim.SetBool("Falling", airT > 0.3f);
            if (airT > 0.3f) rate = 1f;
            anim.speed = rate;
            anim.SetFloat("VelX", p.x, 0.06f, dtA); anim.SetFloat("VelZ", p.y, 0.06f, dtA);
            anim.SetBool("Cower", !IsPlayer && Panic > 0.5f && m < 0.3f && !Seated);
            anim.SetBool("Seated", Seated);''')
    s = R(s, '''            if (Gun) HoldGun();
            return;
        }''', '''            if (HandsUp)
            {   // hands raised: palms beside the head, elbows out and down
                float s3 = H / 1.75f; Vector3 up = transform.up, rt = transform.right, fw2 = transform.forward;
                Ik(uaL, faL, hdL, head.position + up * 0.22f * s3 - rt * 0.24f * s3 + fw2 * 0.04f, uaL.position - rt * 0.4f - up * 0.2f);
                Ik(uaR, faR, hdR, head.position + up * 0.22f * s3 + rt * 0.24f * s3 + fw2 * 0.04f, uaR.position + rt * 0.4f - up * 0.2f);
                return;
            }
            if (Gun) HoldGun();
            return;
        }''')
    s = R(s, '''    // ---------- animation ----------''', '''    public void PunchAnim() { if (mocap && anim) anim.SetTrigger("Punch"); }

    // ---------- animation ----------''')
    return s
rw(G + 'Human.cs', hu)

rw(G + 'Weapons.cs', lambda s: R(s, '''        var c = owner.Center; var fw = owner.transform.forward;''', '''        owner.PunchAnim();
        var c = owner.Center; var fw = owner.transform.forward;'''))

def pl(s):
    s = R(s, '''        float dt = Time.deltaTime;
        Vector2 inp = new Vector2(''', '''        float dt = Time.deltaTime;
        if (body.Busy) { moveVel = Vector3.zero; body.Velocity = Vector3.zero; return; }   // getting up off the ground
        Vector2 inp = new Vector2(''')
    return s
rw(G + 'Player.cs', pl)

rw(G + 'Peds.cs', lambda s: R(s, '''        if (h.Ragdolled) return;
        float dt = Time.deltaTime;''', '''        if (h.Ragdolled || h.Busy) { if (h.Busy) h.Velocity = Vector3.zero; return; }
        float dt = Time.deltaTime;'''))
print('ok')
