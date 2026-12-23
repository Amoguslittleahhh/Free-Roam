import sys
p = sys.argv[1]
s = open(p, encoding='utf8').read()
def sub(a, b):
    global s
    assert a in s, a[:70]
    s = s.replace(a, b, 1)

sub('    void Build(Look L)\n    {', '''    // ---------- motion-captured body (Mixamo humanoid) ----------
    public Animator anim; bool mocap;
    static RuntimeAnimatorController ctrl; static bool triedLoad;
    static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
    static GameObject Model(string n) { if (!models.TryGetValue(n, out var g)) models[n] = g = Resources.Load<GameObject>("People/" + n); return g; }

    bool BuildMocap(Look L)
    {
        if (!triedLoad) { triedLoad = true; ctrl = Resources.Load<RuntimeAnimatorController>("People/People"); }
        string name = L.cop ? "Swat" : L.player ? "Remy" : L.female ? "Jody" : "Lewis";
        var prefab = ctrl ? Model(name) : null;
        if (prefab == null) return false;
        H = L.height; Female = L.female; IsCop = L.cop; IsPlayer = L.player;
        Mass = 23f * H * H * (Female ? 0.93f : 1f);
        var m = Instantiate(prefab, transform, false); m.name = "body";
        anim = m.GetComponent<Animator>(); if (anim == null) anim = m.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl; anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Transform B(HumanBodyBones b) => anim.GetBoneTransform(b);
        // scale the model to this stature (the head joint sits at about 0.87 of standing height)
        var headB = B(HumanBodyBones.Head);
        float modelH = (headB.position.y - transform.position.y) / 0.87f;
        if (modelH > 0.5f) m.transform.localScale = Vector3.one * (H / modelH);
        hips = B(HumanBodyBones.Hips); spine = B(HumanBodyBones.Spine); chest = B(HumanBodyBones.Chest) ?? spine; neck = B(HumanBodyBones.Neck) ?? chest; head = headB;
        shL = B(HumanBodyBones.LeftShoulder) ?? chest; shR = B(HumanBodyBones.RightShoulder) ?? chest;
        uaL = B(HumanBodyBones.LeftUpperArm); uaR = B(HumanBodyBones.RightUpperArm); faL = B(HumanBodyBones.LeftLowerArm); faR = B(HumanBodyBones.RightLowerArm);
        hdL = B(HumanBodyBones.LeftHand); hdR = B(HumanBodyBones.RightHand);
        thL = B(HumanBodyBones.LeftUpperLeg); thR = B(HumanBodyBones.RightUpperLeg); shnL = B(HumanBodyBones.LeftLowerLeg); shnR = B(HumanBodyBones.RightLowerLeg);
        ftL = B(HumanBodyBones.LeftFoot); ftR = B(HumanBodyBones.RightFoot);
        ua = Vector3.Distance(uaR.position, faR.position); fa = Vector3.Distance(faR.position, hdR.position);
        foreach (var r in m.GetComponentsInChildren<SkinnedMeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        float s = H / 1.75f;
        // colliders between each joint and the next, sized like the body segment
        ColSeg(head, null, Part.Head, 0.081f, 0.1f * s);
        ColSeg(chest, neck, Part.Chest, 0.216f, 0.15f * s);
        ColSeg(spine, chest, Part.Spine, 0.139f, 0.13f * s);
        ColSeg(hips, spine, Part.Hips, 0.142f, 0.14f * s);
        ColSeg(uaL, faL, Part.UpperArm, 0.028f, 0.05f * s); ColSeg(uaR, faR, Part.UpperArm, 0.028f, 0.05f * s);
        ColSeg(faL, hdL, Part.Forearm, 0.022f, 0.045f * s); ColSeg(faR, hdR, Part.Forearm, 0.022f, 0.045f * s);
        ColSeg(thL, shnL, Part.Thigh, 0.1f, 0.08f * s); ColSeg(thR, shnR, Part.Thigh, 0.1f, 0.08f * s);
        ColSeg(shnL, ftL, Part.Shin, 0.061f, 0.055f * s); ColSeg(shnR, ftR, Part.Shin, 0.061f, 0.055f * s);
        Joint(spine, hips, 15, 30, 20); Joint(chest, spine, 15, 30, 20); Joint(head, chest, 40, 40, 40);
        Joint(uaL, chest, 80, 90, 60); Joint(uaR, chest, 80, 90, 60); Joint(faL, uaL, 0, 140, 5, true); Joint(faR, uaR, 0, 140, 5, true);
        Joint(thL, hips, 90, 30, 30); Joint(thR, hips, 90, 30, 30); Joint(shnL, thL, 0, 140, 5, true); Joint(shnR, thR, 0, 140, 5, true);
        SetLayer(LAYER);
        foreach (var t in m.GetComponentsInChildren<Transform>()) restLocal[t] = t.localPosition;
        mocap = true;
        return true;
    }

    void ColSeg(Transform b, Transform child, Part part, float massFrac, float r)
    {
        Collider col;
        float sc0 = Mathf.Max(b.lossyScale.x, 1e-4f);
        if (child == null) { var sc = b.gameObject.AddComponent<SphereCollider>(); sc.center = b.InverseTransformPoint(b.position + Vector3.up * r * 0.9f); sc.radius = r / sc0; col = sc; }
        else
        {
            Vector3 lc = b.InverseTransformPoint(child.position);
            var cc = b.gameObject.AddComponent<CapsuleCollider>();
            int ax = Mathf.Abs(lc.x) > Mathf.Abs(lc.y) ? (Mathf.Abs(lc.x) > Mathf.Abs(lc.z) ? 0 : 2) : (Mathf.Abs(lc.y) > Mathf.Abs(lc.z) ? 1 : 2);
            cc.direction = ax; cc.center = lc * 0.5f; cc.radius = r / sc0; cc.height = lc.magnitude + cc.radius * 2f; col = cc;
        }
        parts[col] = part;
        var rb = b.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.mass = Mass * massFrac; rb.linearDamping = 0.05f; rb.angularDamping = 0.5f;
        bodies.Add(rb);
    }

    void Build(Look L)
    {
        if (BuildMocap(L)) return;''')
sub('        SetLayer(RAGDOLL);\n', '        SetLayer(RAGDOLL);\n        if (anim) anim.enabled = false;\n')
sub('        SetLayer(LAYER); Ragdolled = false; Velocity = Vector3.zero; enabled = true;', '        SetLayer(LAYER); Ragdolled = false; Velocity = Vector3.zero; enabled = true;\n        if (anim) { anim.enabled = true; anim.Rebind(); }')
sub('        foreach (var kv in restLocal) { kv.Key.localPosition = kv.Value; kv.Key.localRotation = Quaternion.identity; }', '        foreach (var kv in restLocal) { kv.Key.localPosition = kv.Value; if (!mocap) kv.Key.localRotation = Quaternion.identity; }')
sub('''    void LateUpdate()
    {
        if (Dead) return;''', '''    void LateUpdate()
    {
        if (Dead) return;
        if (mocap)
        {
            Vector3 hv = Velocity; hv.y = 0f;
            anim.SetFloat("Speed", Seated ? 0f : hv.magnitude, 0.1f, Time.deltaTime);
            anim.SetBool("Seated", Seated);
            anim.SetInteger("Aim", Gun != null && Aiming ? (TwoHanded ? 1 : 2) : 0);
            if (Seated) { if (SteerL != Vector3.zero) { Ik(uaL, faL, hdL, SteerL, hdL.position - transform.right * 0.3f + Vector3.down * 0.3f); Ik(uaR, faR, hdR, SteerR, hdR.position + transform.right * 0.3f + Vector3.down * 0.3f); } return; }
            if (Gun) HoldGun();
            return;
        }''')
sub('        Vector3 shoulder = shR.position;', '        Vector3 shoulder = mocap ? uaR.position : shR.position;')
sub('''            spine.localRotation = Quaternion.Euler(Aiming ? pitch * 0.3f : 0f, yaw * 0.4f + (Aiming && TwoHanded ? 25f : 0f), 0);
            chest.localRotation = Quaternion.Euler(Aiming ? pitch * 0.3f : 0f, yaw * 0.4f + (Aiming && TwoHanded ? 15f : 0f), 0);
            neck.localRotation = Quaternion.Euler(Aiming ? pitch * 0.4f : 0f, Aiming && TwoHanded ? -40f : 0f, 0);''', '''            if (mocap)
            {   // the aim clip already squares the body to the target: add only the pitch and any remaining yaw at the spine and chest
                if (Aiming) { Quaternion q = Quaternion.AngleAxis(pitch * 0.35f, transform.right) * Quaternion.AngleAxis(yaw * 0.35f, Vector3.up); spine.rotation = q * spine.rotation; chest.rotation = q * chest.rotation; }
            }
            else
            {
                spine.localRotation = Quaternion.Euler(Aiming ? pitch * 0.3f : 0f, yaw * 0.4f + (Aiming && TwoHanded ? 25f : 0f), 0);
                chest.localRotation = Quaternion.Euler(Aiming ? pitch * 0.3f : 0f, yaw * 0.4f + (Aiming && TwoHanded ? 15f : 0f), 0);
                neck.localRotation = Quaternion.Euler(Aiming ? pitch * 0.4f : 0f, Aiming && TwoHanded ? -40f : 0f, 0);
            }''')
a = s.index('    void Ik(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 pole)')
b = s.index('    public void SetVisible')
s = s[:a] + '''    void Ik(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 pole)
    {
        // works for any rig: bone lengths and directions are measured from the joints themselves
        Vector3 root = upper.position;
        float a = Vector3.Distance(root, lower.position), b = Vector3.Distance(lower.position, hand.position);
        Vector3 to = target - root; float d = Mathf.Clamp(to.magnitude, 0.05f, a + b - 0.001f);
        Vector3 dir = to.normalized;
        float cosA = Mathf.Clamp((a * a + d * d - b * b) / (2 * a * d), -1f, 1f);
        Vector3 bend = Vector3.ProjectOnPlane(pole - root, dir).normalized;
        if (bend.sqrMagnitude < 0.01f) bend = Vector3.down;
        Vector3 elbow = root + (dir * cosA + bend * Mathf.Sqrt(1f - cosA * cosA)) * a;
        upper.rotation = Quaternion.FromToRotation(lower.position - root, elbow - root) * upper.rotation;
        Vector3 handPos = root + dir * d;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, handPos - lower.position) * lower.rotation;
        if (!mocap) hand.rotation = lower.rotation;
    }

''' + s[b:]
open(p, 'w', encoding='utf8').write(s)
print('patched')
