using System.Collections.Generic;
using UnityEngine;

// How a person handles a gun. The motion-captured body carries it (the clips are of people with rifles and pistols), so in the carry the gun simply lies in the moving hands.
// From there every action is a blend with its own weight, never a jump: raising to the shoulder, lowering, reloading, drawing and putting away. Shots push the gun and the
// shoulders back on springs. Whatever pose the gun ends up in, both arms are then solved onto the holds that were fitted on the real hand meshes (GripHolds).
public partial class Human
{
    // ---------- what the arsenal tells this body ----------
    public bool ReloadEmpty, ReloadFirst; public float ReloadLen = 2.5f;   // the running reload: from an empty chamber? the first shell? its length in seconds
    float aimW, reloadW, drawT = 1f, drawLen = 0.5f, putT = 1f; Transform oldGun; Vector3 oldP, handP; Quaternion oldQ, handQ = Quaternion.identity; bool oldLong; HandHold oldHold, oldHoldL; const float Grab = 0.40f, PutLong = 0.42f;   // Grab: when the firing hand has a long gun that comes from the back
    static float simDt; static float Dt => simDt > 0f ? simDt : Time.deltaTime;
    public bool GunReady => drawT >= 1f; public float AimWeight => aimW;

    // springs: the gun's own push (metres back, degrees up / aside / roll), and the knocks of a reload
    Vector3 kick, kickV, twist, twistV; float cycleT = 9f, cycleLen; bool pumping, bolting; Transform slide, pump; Vector3 slideRest, pumpRest; bool slideOpen; float slideT = 9f;

    // a new gun in the hands: the old one goes away first (to the back or the hip), then this one comes up
    public void TakeUp(Transform old, bool oldTwoHanded, float seconds)
    {
        if (oldGun && !Seated) { if (old) Destroy(old.gameObject); old = oldGun; }   // changed again while the first gun is still on its way to the back: that one goes on, the one in between was never seen
        else
        {
            if (oldGun) Destroy(oldGun.gameObject); oldGun = old; oldLong = oldTwoHanded; oldHold = heldR; oldHoldL = heldL; oldFore = ForeOffOf(heldId); handP = transform.InverseTransformPoint(hdR.position); handQ = Quaternion.Inverse(transform.rotation) * hdR.rotation; if (handP.x > 0.5f && hips) { handP = transform.InverseTransformPoint(hips.position) + new Vector3(0.30f, -0.02f, 0.05f); handQ = Quaternion.AngleAxis(-90f, Vector3.forward) * handQ; }   /* a person made this very moment still stands with the arms out: they hang down first */ if (old) { oldP = transform.InverseTransformPoint(old.position); oldQ = Quaternion.Inverse(transform.rotation) * old.rotation; } putT = old ? 0f : 1f;
        }
        drawT = 0f; drawLen = Mathf.Max(0.05f, seconds); aimW = 0f; reloadW = 0f; kick = kickV = twist = twistV = Vector3.zero; pumping = bolting = slideOpen = false; slideT = cycleT = 9f;
        slide = Gun ? Gun.Find("slide") : null; pump = Gun ? Gun.Find("pump") : null; if (slide) slideRest = slide.localPosition; if (pump) pumpRest = pump.localPosition;
        if (Gun) foreach (var r in Gun.GetComponentsInChildren<Renderer>()) r.enabled = !old;
    }

    // a shot: free recoil goes into the hands and shoulder, the action cycles, brass flies
    public void Kick(GunDef d, bool last)
    {
        float k = d.kickDeg; const float W = 22f / 0.46f;   // the spring's first swing reaches the wanted peak
        kickV.z += 0.013f * Mathf.Sqrt(k) * W * (d.handgun ? 0.6f : 1f); twistV.x += (d.handgun ? 2.4f : 1.25f) * k * W; twistV.y += Random.Range(-0.45f, 0.6f) * Mathf.Sqrt(k) * W * 0.5f; twistV.z += Random.Range(-0.8f, 0.8f) * W * 0.5f;
        slideT = 0f; slideOpen = last && slide != null;
        if (d.tube) { pumping = true; cycleT = -0.16f; cycleLen = 0.42f; } else if (d.bolt) { bolting = true; cycleT = -0.30f; cycleLen = 1.05f; }
        else if (Gun) Eject(d);
    }
    void Eject(GunDef d) { Vector3 rt = Gun.right, up = Gun.up; Casings.Throw(Gun.TransformPoint(new Vector3(0.022f, d.handgun ? 0.05f : 0.055f, d.handgun ? 0.02f : GunGrip.z + 0.10f)), Velocity + rt * Random.Range(1.6f, 2.6f) + up * Random.Range(1.2f, 2.1f) - Gun.forward * Random.Range(0.1f, 0.7f), Gun.rotation, d.cal); }
    void Knock(float back, float up, float roll) { const float W = 22f / 0.46f; kickV.z += back * W; twistV.x += up * W; twistV.z += roll * W; }

    static void Spring(ref Vector3 x, ref Vector3 v, float w, float z, float dt) { for (int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.006f)), i = 0; i < n; i++) { float h = dt / n; v += (-w * w * x - 2f * z * w * v) * h; x += v * h; } }
    static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (6f * t - 15f) + 10f); }
    static float S(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

    // ---------- the pose of every frame ----------
    void HoldFitted(HandHold hr, HandHold hl)
    {
        float s = H / 1.75f, dt = Dt; Vector3 up = Vector3.up, fw = transform.forward, rt = transform.right; bool posed = Posed;
        bool wantAim = Aiming && ReloadT < 0f && drawT >= 0.8f; if (IceT >= 0f) IceT = Mathf.Min(1f, IceT + dt / IceLen);
        aimW = Mathf.MoveTowards(aimW, wantAim ? 1f : 0f, dt / (wantAim ? (TwoHanded ? 0.24f : 0.18f) : 0.30f)); reloadW = Mathf.MoveTowards(reloadW, ReloadT >= 0f ? 1f : 0f, dt / 0.24f);
        Spring(ref kick, ref kickV, 22f, 0.62f, dt); Spring(ref twist, ref twistV, 20f, 0.55f, dt); cycleT += dt; slideT += dt;
        if (oldGun) { PutAway(dt, s); if (oldGun) return; }   // one thing at a time: the new gun waits in its place
        Drills();
        if (drawT < 1f) drawT = Mathf.Min(1f, drawT + dt / drawLen);
        float e = Ease(aimW), r = Ease(reloadW);

        Vector3 eye = head.position + up * 0.075f * s, aim = (AimPoint - eye).normalized; if (aim.sqrMagnitude < 0.01f || !Aiming && aimW <= 0f) aim = fw; if (Aiming) lastAim = aim; else if (aimW > 0f && lastAim.sqrMagnitude > 0.5f) aim = lastAim;
        if (posed)
        {   // people aim with the trunk, not only the arms; the recoil rocks the shoulders back
            Vector3 flat = aim; flat.y = 0f; float yaw = Mathf.Clamp(Vector3.SignedAngle(fw, flat, up), -75f, 75f), pitch = -Mathf.Asin(Mathf.Clamp(aim.y, -1f, 1f)) * Mathf.Rad2Deg;
            Quaternion q = Quaternion.AngleAxis(pitch * 0.35f * e - twist.x * 0.30f - kick.z * 60f, rt) * Quaternion.AngleAxis(yaw * 0.38f * e, up); spine.rotation = q * spine.rotation; chest.rotation = q * chest.rotation;
            float sq = Mathf.Max(e, r); if (sq > 0f)
            {   // the clips stand almost side-on, which folds the support arm and its wrist: a trained shooter turns the chest square to the target (a little less for a long gun)
                Vector3 line = uaL.position - uaR.position; line.y = 0f; float blade = Vector3.SignedAngle(-Vector3.Cross(up, flat), line, up), turn = Mathf.Clamp((TwoHanded ? 24f : 6f) - blade, -44f, 20f) * sq;
                Quaternion look = head.rotation, half = Quaternion.AngleAxis(turn * 0.5f, up); spine.rotation = half * spine.rotation; chest.rotation = half * chest.rotation; head.rotation = look;
            }
        }

        // carried: the gun lies in the two moving hands
        Vector3 handL = hdL.position, cp; Quaternion handLq = hdL.rotation, cq;
        if (TwoHanded)
        {
            Vector3 v0 = hl.p - hr.p, v1 = handL - hdR.position; Vector3 roll = Vector3.Slerp(up, (hdR.rotation * Quaternion.Inverse(hr.q)) * up, 0.35f);
            cq = Quaternion.LookRotation(v1, roll) * Quaternion.Inverse(Quaternion.LookRotation(v0, up)); cp = hdR.position - cq * hr.p;
        }
        else { cq = hdR.rotation * Quaternion.Inverse(hr.q); cp = hdR.position - cq * hr.p; }
        if (posed && IsCop && TwoHanded && trunk != null)
        {   // an officer in a vest carries it at the low ready: the butt at the shoulder, the muzzle down in front of him; the steps still rock it a little
            Quaternion ready = Quaternion.LookRotation(fw, up) * Quaternion.Euler(ReadyDown, -16f, 0f); ready = Quaternion.Slerp(ready, cq, 0.10f); Vector3 at = uaR.position + (fw * ReadyAt.z + rt * ReadyAt.x + up * ReadyAt.y) * s - ready * new Vector3(0f, 0f, GunButtZ); cp = at + fw * Mathf.Min(InTrunk(at, ready, true), 0.16f); cq = ready;
        }
        Vector3 pos = cp; Quaternion rot = cq;

        if (e > 0f)
        {
            Quaternion toward = trunk != null ? Quaternion.LookRotation(aim, up) * Quaternion.Euler(TwoHanded ? 7f : 2f, 0f, 0f) * trunk.headRest : head.rotation;   // the face looks along the barrel, whatever the clip does with it
            if (posed && !TwoHanded) { Twist(aim, up, 0.5f * e); head.rotation = Quaternion.Slerp(head.rotation, toward, e); }
            if (posed && TwoHanded)
            {   // the support shoulder reaches forward, the other comes up under the butt, and the head goes forward, down and over to the stock
                shL.rotation = Quaternion.AngleAxis(16f * e, up) * shL.rotation; shR.rotation = Quaternion.AngleAxis(11f * e, fw) * shR.rotation;
                Twist(aim, up, 0.5f * e); Quaternion look = Quaternion.Slerp(head.rotation, toward, e); neck.rotation = Quaternion.AngleAxis(LeanN * e, aim) * Quaternion.AngleAxis(20f * e, rt) * neck.rotation; head.rotation = Quaternion.AngleAxis(LeanH * e, aim) * look;
                eye = head.position + head.rotation * Quaternion.Inverse(look) * up * 0.075f * s;
            }
            float reachL = Vector3.Distance(uaL.position, faL.position) + Vector3.Distance(faL.position, hdL.position); Vector3 ap = default; Quaternion aq = default;
            for (int k = 0; k < 5; k++)
            {
                AimPose(aim, eye, s, out ap, out aq); if (posed && TwoHanded) ap += aim * Mathf.Clamp(InTrunk(ap, aq) - 0.018f, 0f, 0.14f);   /* the butt plate presses into the shoulder, it does not go into it */
                if (!posed || k == 4 || Vector3.Distance(uaL.position, ap + aq * hl.p) < reachL * 0.975f) break;
                // the support arm is too short: bring that shoulder forward, as a shooter blades the body to a long rifle; the head stays on the target
                Quaternion hq = head.rotation; chest.rotation = Quaternion.AngleAxis(7f * e, up) * chest.rotation; head.rotation = hq;
            }
            if (posed && TwoHanded && trunk != null)
            {   // the head comes over to the stock until the right eye is behind the sights
                Vector3 side = Vector3.Cross(up, aim).normalized, eyeR = head.position + head.rotation * Quaternion.Inverse(trunk.headRest) * new Vector3(0.032f, 0.075f, 0.07f) * s; float off = Vector3.Dot(ap - eyeR, side); Quaternion hq = head.rotation;
                neck.rotation = Quaternion.AngleAxis(-Mathf.Clamp(off / (0.105f * s), -0.2f, 0.55f) * Mathf.Rad2Deg * e, aim) * neck.rotation; head.rotation = hq;
            }
            float arc = Mathf.Sin(e * Mathf.PI) * 0.03f; pos = Vector3.Lerp(pos, ap, e) + fw * arc; rot = Quaternion.Slerp(rot, aq, e);
        }
        if (posed && TwoHanded)
        {   // while the support hand is on the fore-end in a reload the gun may be further out than that arm reaches: the shoulder comes forward with it
            float ahead = 0f;
            if (r > 0f && ReloadT >= 0f)
            {
                float x = Secs, w = 1f - S(0.05f, 0.28f, x); if (!tube) { var b = BeatOf(GunId, ReloadEmpty); w = Mathf.Max(w, S(HomeOf(b) - 0.40f, HomeOf(b) - 0.14f, x)); }
                float arm = Vector3.Distance(uaL.position, faL.position) + Vector3.Distance(faL.position, hdL.position); float armR = Vector3.Distance(uaR.position, faR.position) + Vector3.Distance(faR.position, hdR.position); Quaternion c0 = chest.rotation;
                if (w > 0f) for (int k = 0; k < 8; k++) { ReloadPose(s, out var gp, out var gq); if (Vector3.Distance(uaL.position, gp + gq * hl.p) < arm * 0.985f || Vector3.Distance(uaR.position, gp + gq * hr.p) > armR * 0.98f) break; ahead += 5f; chest.rotation = Quaternion.AngleAxis(ahead, up) * c0; }
                chest.rotation = c0; ahead *= w;
            }
            reachYaw = Mathf.Lerp(reachYaw, ahead, 1f - Mathf.Exp(-16f * dt)); if (reachYaw > 0.05f) { Quaternion hq = head.rotation; chest.rotation = Quaternion.AngleAxis(reachYaw * r, up) * chest.rotation; head.rotation = hq; }
        }
        // seen with his own eyes: in a sprint the gun goes across the chest, muzzle up and to the left, and swings with the steps; it used to drop out of the picture altogether
        eyesRun = Mathf.MoveTowards(eyesRun, Mine && EyesRun && ReloadT < 0f && drawT >= 1f && IceT < 0f ? 1f : 0f, dt / 0.24f); if (eyesRun > 0f && posed)
        {
            float k = Ease(eyesRun) * (1f - r); steps += dt * Mathf.PI * Mathf.Clamp(Velocity.magnitude * 0.48f, 1.5f, 3.2f); Vector3 see = (AimPoint - transform.position - up * H * 0.93f).normalized; if (see.sqrMagnitude < 0.5f) see = fw; Quaternion v = Quaternion.LookRotation(see, up), q = v * Quaternion.Euler(TwoHanded ? RunTurn : RunTurnP) * Quaternion.Euler(0f, 0f, Mathf.Sin(steps) * 2.5f);
            Vector3 at = transform.position + up * (H * 0.935f - Crouch * 0.52f - LandDip * 0.16f) + fw * 0.09f + v * ((TwoHanded ? RunAt : RunAtP) + (GunId == "p90" ? new Vector3(0.02f, 0.01f, 0.09f) : Vector3.zero) + new Vector3(Mathf.Sin(steps) * 0.016f, -Mathf.Abs(Mathf.Cos(steps)) * 0.016f, 0f)) * s - q * hr.p;
            if (TwoHanded)
            {   // both hands stay closed on it: the support shoulder comes forward, and what its arm is still short of, the gun comes nearer
                Vector3 fore = at + q * hl.p; Forward(true, fore, k); Vector3 d = fore - uaL.position; float far = Mathf.Max(0f, d.magnitude - ArmLength(true) * 0.955f); near1 = Mathf.Max(far, Mathf.Lerp(near1, far, 1f - Mathf.Exp(-6f * dt))); at -= d.normalized * near1;
            }
            pos = Vector3.Lerp(pos, at, k); rot = Quaternion.Slerp(rot, q, k);
        }
        if (r > 0f) { ReloadPose(s, out var rp, out var rq); if (Mine) rp += (up * (EyesLift.y + Higher) + fw * EyesLift.z + rt * EyesLift.x) * s; if (Mine) { Vector3 d = rp + rq * hr.p - uaR.position; rp -= d.normalized * Mathf.Max(0f, d.magnitude - ArmLength(false) * 0.95f); }   /* never out of the firing hand's reach */  pos = Vector3.Lerp(pos, rp, r); rot = Quaternion.Slerp(rot, rq, r); }
        Vector3 reach = default; Quaternion reachQ = default;   // where the firing hand waits for a long gun: at the hip, where it will come down to
        if (drawT < 1f)
        {   // out of its place on the back or the hip, round the side of the body
            Stow(TwoHanded, s, out var sp, out var sq); if (TwoHanded) { reach = pos; reachQ = rot; DrawWay(Mathf.Max(drawT, Grab), hr.p, s, sp, sq, ref reach, ref reachQ); reach += reachQ * (hr.p + Aside * (1f - S(Grab - 0.12f, Grab + 0.02f, drawT))); reachQ *= hr.q; DrawWay(drawT, hr.p, s, sp, sq, ref pos, ref rot); } else { float d = Ease(Mathf.InverseLerp(0.30f, 1f, drawT)); /* first the hand reaches it */ pos = Vector3.Lerp(sp, pos, d) + (rt * 0.20f + fw * 0.06f) * Mathf.Sin(d * Mathf.PI) * s * 0.35f; rot = Quaternion.Slerp(sq, rot, S(0.32f, 0.97f, drawT)); }
        }
        if (drawT >= 1f) led = false; poleW = drawT < 1f ? (led ? 1f : S(0f, 0.12f, drawT)) * (1f - S(TwoHanded ? 0.70f : 0.45f, 1f, drawT)) : 0f; pole = rt * PoleA.x + up * PoleA.y + fw * PoleA.z;
        if (posed && TwoHanded && e < 1f && r < 1f && (IsCop || drawT < 1f))
        {   // the firing hand stays on the grip: the shoulder comes forward with it, and what is still missing the gun comes nearer
            float w = (1f - e) * (1f - r) * S(Grab - 0.08f, Grab, drawT); Forward(false, pos + rot * hr.p, w); Vector3 at = pos + rot * hr.p - uaR.position; pos -= at.normalized * Mathf.Max(0f, at.magnitude - ArmLength(false) * 0.985f) * w; Forward(true, pos + rot * hl.p, (1f - e) * (1f - r) * S(0.45f, 1f, drawT));
        }
        // recoil: a long gun turns about the shoulder, a pistol about the grip
        Vector3 pivot = pos + rot * (TwoHanded ? new Vector3(0f, 0f, GunButtZ) : GunGrip); Quaternion kq = Quaternion.AngleAxis(-twist.x, rot * Vector3.right) * Quaternion.AngleAxis(twist.y, rot * up) * Quaternion.AngleAxis(twist.z, rot * Vector3.forward);
        pos = pivot + kq * (pos - pivot) - rot * Vector3.forward * kick.z; rot = kq * rot;
        float need = posed && drawT >= 1f && e < 1f ? Mathf.Min(InTrunk(pos, rot, IsCop) + (IsCop && TwoHanded ? CopOut * (1f - r) : 0f), 0.24f) * (1f - e) * (1f - eyesRun) : 0f;   /* (across the chest in a sprint it is already in front of him: pushed out further, the support hand lost it) */ clear = Mathf.Lerp(clear, need, 1f - Mathf.Exp((need > clear ? -60f : -10f) * dt)); if (posed) { float most = (Vector3.Distance(uaR.position, faR.position) + Vector3.Distance(faR.position, hdR.position)) * 0.985f; for (int k = 0; k < 8 && clear > 0.001f && Vector3.Distance(uaR.position, pos + fw * clear + rot * hr.p) > most; k++) clear *= 0.75f; }   // never out of the firing hand's reach
        pos += fw * clear;
        Gun.SetPositionAndRotation(pos, rot); Action();
        if (!posed) return;
        if (TwoHanded && (e > 0f || r > 0f && drawT >= 1f))
        {   // the cheek rests on the stock
            float want = 0f; Quaternion n0 = neck.rotation, h0 = head.rotation; for (int k = 0; k < 3; k++) { want += Mathf.Max(0f, InCheek(pos, rot) - 0.003f) * 0.95f; neck.rotation = Quaternion.AngleAxis(Mathf.Min(want / (0.105f * s), 0.75f) * Mathf.Rad2Deg, fw) * n0; head.rotation = h0; if (want <= 0f) break; }
            cheek = Mathf.Lerp(cheek, want * Mathf.Max(e, r * 0.8f), 1f - Mathf.Exp(-14f * dt)); neck.rotation = Quaternion.AngleAxis(Mathf.Min(cheek / (0.105f * s), 0.75f) * Mathf.Rad2Deg, fw) * n0; head.rotation = h0;
        }
        else cheek = 0f;

        bool pistolCarry = IceT < 0f && !TwoHanded && e <= 0f && r <= 0f && drawT >= 1f && eyesRun <= 0f;
        trigW = Mathf.MoveTowards(trigW, Aiming && aimW > 0.75f && ReloadT < 0f ? 1f : 0f, dt / 0.10f); Fingers(false, hr, trigW > 0f ? hTrig : null, trigW);   // the finger goes to the trigger only when the sights are up
        if (pistolCarry) { RestMag(); BeltShow(false); hdL.localScale = Vector3.one; return; }   // at the side, in the swing of the arm
        float left = TwoHanded ? S(0.45f, 1f, drawT) : Mathf.Max(S(0.35f, 1f, aimW), r);   // the other hand arrives a little later
        if (r > 0f && ReloadT >= 0f) { Reload(hr, hl, s, handL, handLq, left); return; }
        if (bolting && cycleT > 0f && hBolt != null) Bolt(hr);
        else if (TwoHanded && drawT < Grab + 0.02f) { float to = S(0f, 0.30f, drawT); Fingers(false, Opened(hr, false), hr, S(Grab - 0.10f, Grab + 0.02f, drawT)); Arm(false, Vector3.Lerp(transform.TransformPoint(handP), reach, to), Quaternion.Slerp(transform.rotation * handQ, reachQ, to)); }
        else if (drawT < 0.40f) { float to = S(0f, 0.30f, drawT); Fingers(false, Opened(hr, false), hr, S(0.30f, 0.40f, drawT)); /* the open hand comes from the outside and closes when the palm touches */ Arm(false, Vector3.Lerp(transform.TransformPoint(handP), pos + rot * (hr.p + Aside * 0.7f * (1f - S(0.24f, 0.36f, drawT))), to), Quaternion.Slerp(transform.rotation * handQ, rot * hr.q, to)); }
        else Arm(false, pos + rot * hr.p, rot * hr.q);
        RestMag(); if (kept && kept.activeSelf && Time.time >= refillAt) kept.SetActive(false); BeltShow(false); if (TwoHanded && r > 0f) hl = Nearer(hl, pos, rot); Vector3 lp = hl.p; if (pump) lp.z += pump.localPosition.z - pumpRest.z;
        Vector3 tp = pos + rot * lp; Quaternion tq = rot * hl.q;
        if (TwoHanded && drawT < 1f) FreeHand(hl, lp, pos, rot, handL, handLq, drawT, s, ForeOff, out tp, out tq);
        else if (left < 1f) { tp = Vector3.Lerp(handL, tp, left); tq = Quaternion.Slerp(handLq, tq, left); }
        if (backT < 0.24f)
        {
            backT += dt; float k = S(0f, 0.15f, backT), c = S(0.14f, 0.24f, backT); Vector3 near = tp + rot * ForeOff; Arm(true, Vector3.Lerp(Vector3.Lerp(transform.TransformPoint(lastL), near, k), tp, c), Quaternion.Slerp(transform.rotation * lastLq, tq, k)); Fingers(true, Opened(hl, true), hl, c); return;
        }
        if (IceT >= 0f) { IceHand(hl, tp, tq); return; }
        Arm(true, tp, tq); Fingers(true, hl, null, 0f, TwoHanded ? S(0.84f, 1f, drawT) : left);
    }
    float ArmLength(bool left) => left ? Vector3.Distance(uaL.position, faL.position) + Vector3.Distance(faL.position, hdL.position) : Vector3.Distance(uaR.position, faR.position) + Vector3.Distance(faR.position, hdR.position);
    // a shoulder reaches forward, by as much as the hand needs to get to 'at'
    void Forward(bool left, Vector3 at, float w)
    {
        Transform sh = left ? shL : shR, ua = left ? uaL : uaR; float arm = ArmLength(left) * 0.985f, lo = 0f, hi = Protract; if (w <= 0f || Vector3.Distance(ua.position, at) <= arm) return; Quaternion q0 = sh.rotation; Vector3 up = transform.up;
        for (int k = 0; k < 7; k++) { float m = (lo + hi) * 0.5f; sh.rotation = Quaternion.AngleAxis(left ? m : -m, up) * q0; if (Vector3.Distance(ua.position, at) > arm) lo = m; else hi = m; }
        sh.rotation = Quaternion.AngleAxis((left ? hi : -hi) * w, up) * q0;
    }
    // the neck takes its share of the turn between the chest and the face
    void Twist(Vector3 to, Vector3 up, float w)
    {
        if (trunk == null) return; Vector3 f = head.rotation * Quaternion.Inverse(trunk.headRest) * Vector3.forward; f.y = 0f; to.y = 0f; float a = Vector3.SignedAngle(f, to, up); Quaternion hq = head.rotation;
        neck.rotation = Quaternion.AngleAxis(a * w, (head.position - neck.position).normalized) * neck.rotation; head.rotation = hq;
    }
    public static float LeanN = -6f, LeanH = -26f;   // how far the neck and the head tip over the stock (degrees)
    Vector3 lastAim; float clear, cheek, reachYaw;
    // only for the player while he looks through his own eyes (BodyView): where the firing hand is in a sprint, seen from the eye, how the gun is turned there, and how much higher it is held to be reloaded, so that the hands work in sight
    [System.NonSerialized] public bool EyesRun; float eyesRun, steps, near1; bool Mine => IsPlayer && BodyView.On; public float ReloadWeight => reloadW; public static Vector3 RunAt = new Vector3(0.13f, -0.255f, 0.33f), RunTurn = new Vector3(-19f, -36f, 8f), RunAtP = new Vector3(0.14f, -0.205f, 0.42f), RunTurnP = new Vector3(-26f, -10f, -4f), EyesLift = new Vector3(0f, 0.01f, 0.10f); float Higher => GunId switch { "p90" => 0.09f, "awm" => 0.12f, "r870" => 0.12f, "glock17" => 0.07f, _ => 0f };

    // The front of the trunk as a height map (measured once for each model, standing in its rest pose), so that a stock never sinks into the chest.
    class Trunk { public float hip = 0.12f; public float[] waist = new float[WAIST]; public Quaternion hipRest; public Quaternion rest, headRest; public float[] front = new float[TW * TH], cheek = new float[HN * HN]; }
    const int WAIST = 32, HN = 24, TW = 26, TH = 44; const float TC = 0.02f; static readonly Dictionary<string, Trunk> trunks = new Dictionary<string, Trunk>(); static readonly Dictionary<string, Vector3[]> stocks = new Dictionary<string, Vector3[]>(); Trunk trunk;
    void MapTrunk(GameObject model)
    {
        if (trunks.TryGetValue(bodyName, out trunk)) return;
        trunk = trunks[bodyName] = new Trunk { rest = Quaternion.Inverse(transform.rotation) * chest.rotation, headRest = Quaternion.Inverse(transform.rotation) * head.rotation, hipRest = Quaternion.Inverse(transform.rotation) * hips.rotation }; float hipOut = 0f; for (int i = 0; i < HN * HN; i++) trunk.cheek[i] = -9f; var raw = new float[TW * TH]; for (int i = 0; i < raw.Length; i++) raw[i] = -9f;
        foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var m = new Mesh(); r.BakeMesh(m, true); var v = m.vertices; var w = r.transform.localToWorldMatrix; Destroy(m); Quaternion inv = Quaternion.Inverse(transform.rotation); float wide = Mathf.Abs((inv * (uaR.position - chest.position)).x) / H, low = (hips.position.y - chest.position.y) / H - 0.06f, high = (neck.position.y - chest.position.y) / H + 0.025f;
            if (!r.name.ToLower().Contains("hair")) foreach (var a in v)
            {   // the right side of the face, seen from the side
                Vector3 p = inv * (w.MultiplyPoint3x4(a) - head.position) / H; int z = Mathf.RoundToInt(p.z / 0.01f) + 9, y = Mathf.RoundToInt(p.y / 0.01f) + 7; if (Mathf.Abs(p.x) > 0.08f || p.y < (neck.position.y - head.position.y) / H) continue;
                for (int b = -1; b <= 1; b++) for (int c = -1; c <= 1; c++) if (y + b >= 0 && y + b < HN && z + c >= 0 && z + c < HN) { int k = (y + b) * HN + z + c; trunk.cheek[k] = Mathf.Max(trunk.cheek[k], p.x); }
            }
            foreach (var a in v) { Vector3 h = inv * (w.MultiplyPoint3x4(a) - hips.position) / H; if (Mathf.Abs(h.y - 0.045f) < 0.022f && Mathf.Abs(h.x) < 0.16f) { int k = Mathf.RoundToInt(Mathf.Atan2(h.x, h.z) / (2f * Mathf.PI) * WAIST + WAIST) % WAIST; float d = new Vector2(h.x, h.z).magnitude; for (int n = -1; n <= 1; n++) trunk.waist[(k + n + WAIST) % WAIST] = Mathf.Max(trunk.waist[(k + n + WAIST) % WAIST], d); } if (Mathf.Abs(h.y - 0.045f) < 0.03f && Mathf.Abs(h.x) < 0.16f && Mathf.Abs(Vector3.Dot(h, Vector3.Cross(BeltOut, Vector3.up))) < 0.05f) hipOut = Mathf.Max(hipOut, Vector3.Dot(h, BeltOut)); }
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = inv * (w.MultiplyPoint3x4(v[i]) - chest.position) / H; if (Mathf.Abs(p.x) > wide || p.y < low || p.y > high) continue; /* the arms stand out to the sides in this pose */ int x = Mathf.RoundToInt(p.x / TC) + TW / 2, y = Mathf.RoundToInt(p.y / TC) + 27;
                for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { int xx = x + a, yy = y + b; if (xx >= 0 && xx < TW && yy >= 0 && yy < TH) raw[yy * TW + xx] = Mathf.Max(raw[yy * TW + xx], p.z); }
            }
        }
        trunk.front = raw; if (hipOut > 0.03f) trunk.hip = hipOut;
    }
    // how far the head would have to go to the left for the cheek to lie against the stock, not in it
    float InCheek(Vector3 pos, Quaternion rot)
    {
        if (trunk == null || !stocks.TryGetValue(GunId, out var pts)) return 0f; Quaternion q = Quaternion.Inverse(head.rotation * Quaternion.Inverse(trunk.headRest)); float deep = 0f;
        for (int k = 0; k + 7 < pts.Length; k += 4) for (int j = 0; j < 12; j++)
        {   // the left side of the stock between two slices, from its lower to its upper edge
            float u = (j % 4) / 4f, t = (j / 4) * 0.5f; Vector3 lo = Vector3.Lerp(new Vector3(pts[k + 1].x, pts[k + 3].y, pts[k + 3].z), new Vector3(pts[k + 5].x, pts[k + 7].y, pts[k + 7].z), u), hi = Vector3.Lerp(new Vector3(pts[k + 1].x, pts[k + 2].y, pts[k + 2].z), new Vector3(pts[k + 5].x, pts[k + 6].y, pts[k + 6].z), u);
            Vector3 p = q * (pos + rot * Vector3.Lerp(lo, hi, t) - head.position) / H; int z = Mathf.RoundToInt(p.z / 0.01f) + 9, y = Mathf.RoundToInt(p.y / 0.01f) + 7; if (y < 0 || y >= HN || z < 0 || z >= HN) continue; float d = trunk.cheek[y * HN + z] - p.x; if (d > deep && d < 0.12f) deep = d;
        }
        return deep * H;
    }
    float Comb() { if (combs.TryGetValue(GunId, out float c)) return c; InTrunk(Gun.position, Gun.rotation); return combs.TryGetValue(GunId, out c) ? c : 0f; }   // the top edge of the stock, where the cheek lies
    static readonly Dictionary<string, float> combs = new Dictionary<string, float>();
    // how far the stock would have to come forward to be clear of the trunk
    readonly List<Vector3> magPts = new List<Vector3>(); string magOf;
    float InTrunk(Vector3 pos, Quaternion rot, bool withMag = false)
    {
        if (trunk == null || !TwoHanded || Gun == null) return 0f;
        if (!stocks.TryGetValue(GunId, out var pts))
        {   // the outline of the rear half: the outermost points of eight slices
            var l = new List<Vector3>(); float z0 = GunButtZ, z1 = GunGrip.z + 0.04f; var hi = new Vector3[8, 4]; var any = new bool[8];
            foreach (var f in Gun.GetComponentsInChildren<MeshFilter>())
            {
                if (GunMag && f.transform.IsChildOf(GunMag)) continue; var m = Gun.worldToLocalMatrix * f.transform.localToWorldMatrix;
                foreach (var v in f.sharedMesh.vertices) { var p = m.MultiplyPoint3x4(v); int k = Mathf.FloorToInt((p.z - z0) / (z1 - z0) * 8f); if (k < 0 || k > 7) continue; if (!any[k]) { any[k] = true; for (int j = 0; j < 4; j++) hi[k, j] = p; } if (p.x > hi[k, 0].x) hi[k, 0] = p; if (p.x < hi[k, 1].x) hi[k, 1] = p; if (p.y > hi[k, 2].y) hi[k, 2] = p; if (p.y < hi[k, 3].y) hi[k, 3] = p; }
            }
            for (int k = 0; k < 8; k++) if (any[k]) for (int j = 0; j < 4; j++) l.Add(hi[k, j]); stocks[GunId] = pts = l.ToArray(); float comb = -1f; foreach (var v in pts) if (v.z < z0 + 0.20f) comb = Mathf.Max(comb, v.y); combs[GunId] = comb;
        }
        if (withMag && magOf != GunId && GunMag)
        {   // the corners and edges of the magazine, as it stands in the gun
            magOf = GunId; magPts.Clear(); foreach (var f in GunMag.GetComponentsInChildren<MeshFilter>()) { var b = f.sharedMesh.bounds; for (int i = 0; i < 18; i++) magPts.Add(GunMagRest + GunMag.InverseTransformPoint(f.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3(i % 2 * 2 - 1, i / 2 % 3 - 1, i / 6 - 1))))); }
        }
        Quaternion q = Quaternion.Inverse(chest.rotation * Quaternion.Inverse(trunk.rest)); float deep = 0f;
        for (int n = 0, all = pts.Length + (withMag ? magPts.Count : 0); n < all; n++)
        {
            Vector3 g = n < pts.Length ? pts[n] : magPts[n - pts.Length], p = q * (pos + rot * g - chest.position) / H; int x = Mathf.RoundToInt(p.x / TC) + TW / 2, y = Mathf.RoundToInt(p.y / TC) + 27; if (x < 0 || x >= TW || y < 0 || y >= TH) continue;
            float d = trunk.front[y * TW + x] + 0.004f - p.z; if (d > deep && d < 0.25f) deep = d;
        }
        return deep * H;
    }

    void AimPose(Vector3 aim, Vector3 eyes, float s, out Vector3 pos, out Quaternion rot)
    {
        Vector3 up = Vector3.up, fw = transform.forward, rt = transform.right; float t = Time.time + phaseSeed, sway = (TwoHanded ? 0.22f : 0.42f) * (1f + Velocity.magnitude * 0.6f);   // nobody holds a gun perfectly still
        rot = Quaternion.LookRotation(aim, up) * Quaternion.Euler((Mathf.PerlinNoise(t * 0.9f, 3f) - 0.5f) * sway, (Mathf.PerlinNoise(7f, t * 0.8f) - 0.5f) * sway, 0f);
        Vector3 eye = eyes + fw * 0.07f * s, sight = new Vector3(0f, TwoHanded ? Mathf.Max(GunSightY, Comb() + 0.048f) : GunSightY, 0f);
        if (!TwoHanded)
        {   // pistol: sights at eye height, pushed out until the arms are almost straight, never further than both hands reach
            float d = 0.50f * s, max = Vector3.Distance(uaR.position, faR.position) + Vector3.Distance(faR.position, hdR.position), maxL = Vector3.Distance(uaL.position, faL.position) + Vector3.Distance(faL.position, hdL.position); pos = eye - rot * sight;
            for (int k = 0; k < 12 && (Vector3.Distance(uaR.position, pos + aim * d + rot * heldR.p) > max * 0.965f || Vector3.Distance(uaL.position, pos + aim * d + rot * heldL.p) > maxL * 0.965f); k++) d -= 0.018f * s;
            pos += aim * d; return;
        }
        // the butt plate in the pocket of the shoulder, then raised until the sights come near the eye
        Vector3 pocket = uaR.position - rt * 0.040f * s + Vector3.ProjectOnPlane(aim, up).normalized * 0.05f * s;
        if (IsCop && trunk != null) { Quaternion c = chest.rotation * Quaternion.Inverse(trunk.rest); pocket = uaR.position + Vector3.ProjectOnPlane(c * new Vector3(-0.055f, 0f, 0.075f), up) * s; }   // over a vest the pocket lies in front of the shoulder strap, whichever way the chest is turned
        pos = pocket - rot * new Vector3(0f, 0f, GunButtZ); float lift = Vector3.Dot(eye - (pos + rot * sight), up); pos += up * Mathf.Clamp(lift > 0f ? lift * 0.8f : lift, -0.10f * s, 0.065f * s);   // low enough for the eye to look over the stock
    }
    float phaseSeed;

    // where a gun hangs when it is not in the hands: a long one across the back, a pistol at the right hip
    public static Vector3 StowAt = new Vector3(0.050f, -0.058f, -0.750f);   // on the back: aside and up from the chest, and how much it hangs across
    public static float StowOut = 0.170f;
    void Stow(bool two, float s, out Vector3 p, out Quaternion q)
    {   // it hangs on the chest or the hip and goes with it when the body leans
        Quaternion b = trunk == null ? transform.rotation : two ? chest.rotation * Quaternion.Inverse(trunk.rest) : hips.rotation * Quaternion.Inverse(trunk.hipRest); Vector3 up = b * Vector3.up, fw = b * Vector3.forward, rt = b * Vector3.right;
        if (two) { q = Quaternion.LookRotation((-up * 0.9f + rt * StowAt.z).normalized, rt * 0.9f + up * StowAt.z - fw * 0.15f); /* flat on its side, the magazine to the left */ p = chest.position + (rt * StowAt.x + up * StowAt.y - fw * (IsCop ? StowOut : StowOut - 0.035f)) * s; }   // (an officer's vest is thicker)
        else { q = Quaternion.LookRotation((-up + fw * 0.12f).normalized, fw); p = hips.position + rt * 0.19f * s - up * 0.02f * s + fw * 0.01f; }
    }
    // What the player carries but does not hold: the long gun on the back, the pistol at the hip. The very gun that is taken up or put away, in the same place, so nothing comes out of thin air.
    GunDef longNow, longLast, shortNow, shortLast; Transform onBack, onHip; string onBackId, onHipId;
    public void Carries(GunDef now, GunDef lastLong, GunDef lastShort) { longNow = now.handgun || now.melee ? null : now; shortNow = now.handgun && !now.melee ? now : null; longLast = lastLong; shortLast = lastShort; }
    void Carried()
    {
        if (!IsPlayer || !chest) return; bool free = !oldGun; float s = H / 1.75f;
        GunDef back = longNow == null ? oldGun && oldLong ? null : longLast : free || oldLong ? null : longNow, hip = shortNow == null ? oldGun && !oldLong ? null : shortLast : free || !oldLong ? null : shortNow;   // one long gun and one pistol are shown, the ones used last; while a long gun is in the hands the back is empty
        bool seen = !Seated && !(Player.I && Player.I.ArtistOn); var gear = Player.I ? Player.I.gear : null; bool Shown(GunDef d) => seen && d != null && !(gear != null && gear.gunsHidden && gear.CanHide(d)) && !(!d.handgun && gear != null && global::Gear.BagOf(gear.bag) is { longGun: true });   // under the shirt, in the bag
        Put(ref onBack, ref onBackId, Shown(back) ? back : null, true, s); Put(ref onHip, ref onHipId, Shown(hip) ? hip : null, false, s); KeepClear();
    }
    void Put(ref Transform g, ref string id, GunDef d, bool two, float s)
    {
        if (d != null && (!g || id != d.model)) { if (g) Destroy(g.gameObject); var at = two ? chest : hips; g = Guns.Model(d, at, out _); g.localScale *= transform.lossyScale.x / at.lossyScale.x; id = d.model; }
        if (!g) return; if (g.gameObject.activeSelf != (d != null)) g.gameObject.SetActive(d != null); if (d != null && !Ragdolled && !Dead) { Stow(two, s, out var p, out var q); g.SetPositionAndRotation(p, q); }
    }
    // A long gun on its way from the back into the hands (t 0-1): it sinks behind the right hip and tips level, the butt lower than the armpit; there the hand has it and draws it forward between the arm and the ribs;
    // only when the butt is in front of the arm it comes up to the shoulder. wrist: where the wrist of the firing hand is on the gun; pos, rot: how it is held in the end.
    void DrawWay(float t, Vector3 wrist, float s, Vector3 sp, Quaternion sq, ref Vector3 pos, ref Quaternion rot)
    {
        Transform tr = transform; Vector3 At(Vector3 v) => hips.position + tr.TransformDirection(v) * s; float mid = (DrawBeat.x + Grab) * 0.5f, a0 = S(DrawBeat.x, mid + 0.03f, t), a = S(mid - 0.05f, Grab, t), b = S(Grab - 0.10f, DrawBeat.y, t), c = S(DrawBeat.z, 1f, t);
        Quaternion q1 = Quaternion.LookRotation(tr.TransformDirection(Dir1).normalized, tr.up + tr.forward * 0.2f), q2 = Quaternion.LookRotation(tr.TransformDirection(Dir2).normalized, tr.up);
        Vector3 w = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(sp + sq * wrist, At(Way0), a0), At(Way1), a), At(Way2), b), pos + rot * wrist, c); rot = Quaternion.Slerp(Quaternion.Slerp(Quaternion.Slerp(sq, q1, S(DrawBeat.x, Grab, t)), q2, b), rot, c); pos = w - rot * wrist;
    }
    public static Vector3 Way0 = new Vector3(0.100f, -0.014f, -0.360f), Way1 = new Vector3(0.185f, -0.109f, -0.269f), Way2 = new Vector3(0.306f, 0.189f, 0.079f), Dir1 = new Vector3(0.319f, -0.970f, 0.141f), Dir2 = new Vector3(0.112f, -0.940f, 0.322f), DrawBeat = new Vector3(0.050f, 0.502f, 0.615f), Aside = new Vector3(0.060f, 0f, -0.025f);   // the wrist, from the hips; where the muzzle points; when; where the open hand waits, beside the grip
    // and back again: the same way, the other way round
    void PutAway(float dt, float s)
    {
        if (!oldGun) return; putT = Mathf.Min(1f, putT + dt / (oldLong ? PutLong : 0.24f)); float d = Ease(putT), t = 1f - putT; Stow(oldLong, s, out var sp, out var sq); Vector3 up = Vector3.up, rt = transform.right;
        Vector3 at = transform.TransformPoint(oldP), hp = oldHold != null ? oldHold.p : Vector3.zero; Quaternion aq = transform.rotation * oldQ; Vector3 ha = at; Quaternion hq = aq;
        if (oldLong) { DrawWay(Mathf.Max(t, Grab), hp, s, sp, sq, ref ha, ref hq); DrawWay(t, hp, s, sp, sq, ref at, ref aq); } else { at = Vector3.Lerp(at, sp, d) + rt * 0.18f * Mathf.Sin(d * Mathf.PI) * s * 0.3f; aq = Quaternion.Slerp(aq, sq, d); ha = at; hq = aq; }
        bool two = Posed && oldLong && oldHold != null && oldHoldL != null; Vector3 handL = hdL.position; Quaternion handLq = hdL.rotation;
        if (two)
        {
            float w = S(Grab - 0.08f, Grab, t); Forward(false, at + aq * hp, w); Vector3 far = at + aq * hp - uaR.position; far = far.normalized * Mathf.Max(0f, far.magnitude - ArmLength(false) * 0.985f) * w; at -= far; ha -= far; Forward(true, at + aq * oldHoldL.p, S(0.45f, 1f, t));
        }
        poleW = oldLong ? 1f - S(0.70f, 1f, t) : S(0f, 0.3f, putT); led = true; pole = transform.TransformDirection(PoleA); oldGun.SetPositionAndRotation(at, aq);
        if (Posed && oldHold != null)
        {   // the hand takes it to the hip and lets go there: a long gun swings to the back on its sling
            Arm(false, ha + hq * (hp + (oldLong ? Aside * 1.3f * (1f - S(Grab - 0.02f, Grab + 0.12f, t)) : Vector3.zero)), hq * oldHold.q); if (oldLong && t < Grab + 0.14f) Fingers(false, Opened(oldHold, false), oldHold, S(Grab, Grab + 0.14f, t));   /* it is clear before the gun turns away */ else Fingers(false, oldHold, null, 0f);
            handP = transform.InverseTransformPoint(hdR.position); handQ = Quaternion.Inverse(transform.rotation) * hdR.rotation;
        }
        poleW = 0f;
        if (two) { FreeHand(oldHoldL, oldHoldL.p, at, aq, handL, handLq, t, s, oldFore, out var tp, out var tq); Arm(true, tp, tq); Fingers(true, oldHoldL, null, 0f, S(0.84f, 1f, t)); }
        if (putT < 1f) return; Destroy(oldGun.gameObject); oldGun = null; if (Gun) foreach (var r in Gun.GetComponentsInChildren<Renderer>()) r.enabled = true;
    }
    // the other hand while a long gun is drawn: out of the way of the gun that comes across, then to the fore-end from below
    void FreeHand(HandHold hl, Vector3 lp, Vector3 pos, Quaternion rot, Vector3 handL, Quaternion handLq, float t, float s, Vector3 fore, out Vector3 tp, out Quaternion tq)
    {
        float wide = S(0f, 0.30f, t) * (1f - S(0.76f, 0.97f, t)), left = S(0.45f, 1f, t); Vector3 aside = (transform.right * -0.15f - Vector3.up * 0.10f) * wide * s;
        tp = pos + rot * (lp + fore * (1f - S(0.82f, 1f, t))) + aside; tq = rot * hl.q; if (left < 1f) { tp = Vector3.Lerp(handL + aside, tp, left); tq = Quaternion.Slerp(handLq, tq, left); }
    }

    // slide, fore-end: the parts that move by themselves with a shot
    void Action()
    {
        if (slide) { float open = slideOpen && !slideShut ? 1f : slideT < 0.09f ? Mathf.Sin(Mathf.Clamp01(slideT / 0.09f) * Mathf.PI) : 0f; slide.localPosition = slideRest - Vector3.forward * 0.036f * open; }
        if (!pump) return; float c = pumping ? Mathf.Clamp01(cycleT / cycleLen) : 0f, back = pumping ? S(0f, 0.42f, c) - S(0.52f, 0.95f, c) : 0f; pump.localPosition = pumpRest - Vector3.forward * 0.085f * back;
        if (!pumping || cycleT < 0f) return;
        if (Cross(ref pumpSnd, c, 0.05f)) Synth.At(Synth.Rack(), Gun.position, 0.55f); if (Cross(ref pumpOut, c, 0.40f)) { Knock(0.006f, -0.8f, 1.5f); Casings.Throw(Gun.TransformPoint(new Vector3(0.025f, 0.03f, -0.10f)), Velocity + Gun.right * 1.6f + Vector3.up * 1.1f, Gun.rotation, "12ga"); } if (Cross(ref pumpIn, c, 0.93f)) Knock(-0.008f, 1.0f, -1f);
        if (c >= 1f) { pumping = false; pumpSnd = pumpOut = pumpIn = 0f; }
    }
    float pumpSnd, pumpOut, pumpIn; bool slideShut;
    static bool Cross(ref float last, float now, float at) { bool c = last < at && now >= at; last = now; return c; }

    // ---------- drills ----------
    // A drill is a list of places a hand is at, with the time it gets there. Between two places the hand travels along a slightly bowed line, eased at both ends, and the fingers close or open on the way.
    struct At { public float t, bow; public Vector3 p; public Quaternion q; public HandHold h; public bool sharp, pass; }
    readonly At[] way = new At[36]; int ways;
    void Go(float t, Vector3 p, Quaternion q, HandHold h, float bow = 0f, bool sharp = false) { if (ways < way.Length && h != null) way[ways++] = new At { t = t, p = p, q = q, h = h, bow = bow, sharp = sharp }; }
    void Via(float t, Vector3 p, Quaternion q, HandHold h, float bow = 0f) { Go(t, p, q, h, bow); if (ways > 0) way[ways - 1].pass = true; }   // passed on the way, without stopping there
    void On(float t, Vector3 gp, Quaternion gq, HandHold h, float bow = 0f, bool sharp = false) => Go(t, gp + gq * h.p, gq * h.q, h, bow, sharp);   // on a hold fitted to something standing at (gp, gq)
    // the same place, a little off the surface and with the fingers opened: how a hand comes to a hold and leaves it, so that no finger passes through the metal
    void Off(float t, Vector3 gp, Quaternion gq, HandHold h, bool left, Vector3 off, float bow = 0f) { if (h != null) Via(t, gp + gq * (h.p + off), gq * h.q, Opened(h, left), bow); }
    readonly Dictionary<HandHold, HandHold> opened = new Dictionary<HandHold, HandHold>();
    HandHold Opened(HandHold h, bool left)
    {
        if (opened.TryGetValue(h, out var o)) return o; o = new HandHold { p = h.p, q = h.q, s = h.s };
        for (int i = 0; i < 15; i++) o.f[i] = Quaternion.Slerp(h.f[i], (left ? flatL : flatR)[i], i < 3 ? 0.35f : i % 3 == 0 ? 0.45f : 0.62f); if (h == hShell) for (int i = 9; i < 15; i++) o.f[i] = h.f[i];   // the spare fingers stay folded at the row of shells
        if (GunId == "glock17" && h == heldL) for (int i = 0; i < 3; i++) o.f[i] = h.f[i];   // the support thumb stays along the left of the frame: opened, it would sweep through the trigger guard
        if (GunId == "p90" && h == hRack) for (int i = 0; i < 15; i++) o.f[i] = i >= 3 && i < 6 ? Quaternion.Slerp(h.f[i], flatL[i], 0.12f) : h.f[i];   // the hand comes to the knob already hooked: straight fingers would go through the receiver
        return opened[h] = o;
    }
    readonly Quaternion[] flatL = new Quaternion[15], flatR = new Quaternion[15];   // the fingers of the model at rest: straight
    // how fast the hand goes through a place it does not stop at; never so fast that the curve swings wide of the straight line
    Vector3 Speed(int i)
    {
        if (!way[i].pass || i == 0 || i >= ways - 1) return Vector3.zero; var a = way[i - 1]; var b = way[i]; var c = way[i + 1]; float t1 = Mathf.Max(b.t - a.t, 0.01f), t2 = Mathf.Max(c.t - b.t, 0.01f); Vector3 v = (c.p - a.p) / (t1 + t2);
        float most = 1.5f * Mathf.Min((b.p - a.p).magnitude / t1, (c.p - b.p).magnitude / t2); return v.magnitude > most ? v * (most / v.magnitude) : v;
    }
    // moves one hand along the drill to the time 'now'
    void Walk(bool left, float now, Vector3 aside)
    {
        int i = 0; while (i < ways - 2 && now >= way[i + 1].t) i++; var a = way[i]; var b = way[Mathf.Min(i + 1, ways - 1)]; float whole = b.t > a.t ? Mathf.Clamp01((now - a.t) / (b.t - a.t)) : 1f, u = whole, part = 1f, k;
        bool shut = a.pass && !b.pass && a.h != b.h && opened.TryGetValue(b.h, out var o1) && o1 == a.h, loose = !a.pass && b.pass && a.h != b.h && opened.TryGetValue(a.h, out var o2) && o2 == b.h;
        if (shut) { part = 0.58f; u = Mathf.Clamp01(whole / part); } else if (loose) { part = 0.68f; u = Mathf.Clamp01((whole - 1f + part) / part); }   /* the palm is there before the fingers close, and stays until they are open */
        k = b.sharp ? u * u * (1.6f - 0.6f * u) : u * u * (3f - 2f * u);
        if ((a.pass || b.pass) && !b.sharp && i + 1 < ways) { float u2 = u * u, u3 = u2 * u; k = (u3 - 2f * u2 + u) * (a.pass ? 1f : 0f) + 3f * u2 - 2f * u3 + (u3 - u2) * (b.pass ? 1f : 0f); }
        Vector3 p = Vector3.LerpUnclamped(a.p, b.p, a.pass || b.pass ? u * u * (3f - 2f * u) : k); if (i + 1 < ways && !b.sharp) { float T = (b.t - a.t) * part; p += (u * (1f - u) * (1f - u) * Speed(i) - u * u * (1f - u) * Speed(i + 1)) * T; } p += aside * b.bow * Mathf.Sin(k * Mathf.PI); Quaternion q = Quaternion.Slerp(a.q, b.q, k); Arm(left, p, q); float f = a.h == b.h ? 0f : shut ? S(0.50f, 1f, whole) : loose ? S(0f, 0.55f, whole) : b.pass ? S(0f, 0.55f, u) : a.pass ? S(0.40f, 1f, u) : Mathf.Clamp01(k * 1.25f - 0.12f);   /* the fingers open at once and close when the palm is there */ Fingers(left, a.h, b.h, f); if (a.h != b.h && Mathf.Abs(a.h.s - b.h.s) > 1e-5f) (left ? hdL : hdR).localScale = Vector3.one * Mathf.Lerp(a.h.s, b.h.s, f) / modelScale;
    }

    // The fore-end is the same all along: when the arm is a little too short for the usual place, the hand takes it that much further back.
    HandHold nearer, nearerOf;
    HandHold Nearer(HandHold h, Vector3 gp, Quaternion gq)
    {
        if (nearerOf != h) { nearerOf = h; nearer = new HandHold { p = h.p, q = h.q, s = h.s }; for (int i = 0; i < 15; i++) nearer.f[i] = h.f[i]; }
        float most = (Vector3.Distance(uaL.position, faL.position) + Vector3.Distance(faL.position, hdL.position)) * 0.99f, back = 0f; while (back < 0.05f && Vector3.Distance(uaL.position, gp + gq * (h.p + Vector3.back * back)) > most) back += 0.004f;
        nearer.p = h.p + Vector3.back * back; return nearer;
    }

    // which holds this gun's drills use (all fitted on the real shapes; see Tools/grip_fit)
    HandHold hTrig, hRack, hBolt, hCatch, hShell, hPush; string drillId; Transform drillGun;
    void Drills() { if (drillGun != Gun) { drillGun = Gun; bolt = Gun ? Gun.Find("bolt") : null; if (bolt) { boltRest = bolt.localPosition; boltTurn = bolt.localRotation; } }   /* the same kind of gun taken up again is a new object */ if (drillId == GunId) return; drillId = GunId; refillAt = 0f; HandHold H(string k, bool l) => GripHolds.Get(bodyName, GunId + k, l); hTrig = H(".trg", false); hRack = H(".rack", GunId != "ak47"); hBolt = H(".bolt", false); hCatch = H(".catch", true); hShell = H(".shell", true); hPush = H(".push", true); BeltKit(); }
    Transform bolt; Vector3 boltRest; Quaternion boltTurn = Quaternion.identity; float trigW;
    static readonly Vector3 awmBore = new Vector3(-0.013f, 0.0325f, 0f);

    // the bolt rifle: the hand leaves the grip, turns the handle up, draws it, pushes it home, turns it down. open: 0 closed .. 1 fully back
    void BoltPose(float lift, float back, out Vector3 p, out Quaternion q)
    {
        Quaternion turn = Quaternion.AngleAxis(58f * lift, Vector3.forward); Vector3 pull = Vector3.back * 0.095f * back; if (bolt) { bolt.localRotation = turn * boltTurn; bolt.localPosition = awmBore + turn * (boltRest - awmBore) + pull; }
        var h = hBolt; Quaternion hold = Quaternion.AngleAxis(10f * lift, Vector3.forward); Vector3 knob = new Vector3(0.0345f, 0.0115f, -0.231f), at = awmBore + turn * (knob - awmBore) + pull; p = Gun.TransformPoint(at + hold * (h.p - knob)); q = Gun.rotation * hold * h.q;
    }
    void Bolt(HandHold hr)
    {
        float x = Mathf.Clamp(cycleT, 0f, cycleLen), lift = S(0.24f, 0.36f, x) - S(0.78f, 0.88f, x), back = S(0.36f, 0.52f, x) - S(0.58f, 0.76f, x); BoltPose(lift, back, out var bp, out var bq); Vector3 gp = Gun.position + Gun.rotation * hr.p; Quaternion gq = Gun.rotation * hr.q;
        Vector3 offG = Gun.rotation * new Vector3(0.045f, 0.004f, -0.012f), by = bp + Gun.rotation * new Vector3(0.040f, 0.012f, -0.010f); var ob = Opened(hBolt, false); var og = Opened(hr, false); ways = 0; Go(0f, gp, gq, hr); Go(0.07f, gp + offG, gq, og); Go(0.16f, by, bq, ob); Go(0.23f, bp, bq, hBolt); Go(0.90f, bp, bq, hBolt); Go(0.94f, by, bq, ob); Go(cycleLen - 0.05f, gp + offG, gq, og); Go(cycleLen, gp, gq, hr); Walk(false, x, Gun.right);
        if (Cross(ref boltSnd, x, 0.26f)) Synth.At(Synth.Rack(), Gun.position, 0.5f); if (Cross(ref boltOut, x, 0.51f)) { Knock(0.004f, 0.4f, 1f); Casings.Throw(Gun.TransformPoint(new Vector3(0.02f, 0.05f, -0.17f)), Velocity + Gun.right * 1.7f + Vector3.up * 1.2f, Gun.rotation, "338"); } if (Cross(ref boltIn, x, 0.75f)) Knock(-0.005f, -0.5f, -1f);
        if (cycleT >= cycleLen) { bolting = false; boltSnd = boltOut = boltIn = 0f; if (bolt) { bolt.localPosition = boltRest; bolt.localRotation = boltTurn; } }
    }
    float boltSnd, boltOut, boltIn;

    // ---------- reloading ----------
    // How the gun is held while it is worked on: degrees muzzle up, muzzle to the left, roll toward the shooter; metres forward and down from the shoulders (a long gun: from the pocket of the shoulder to its butt plate, which stays there while the hands work). dir / tip: the way its magazine leaves (gun space).
    class Way { public float up = 14f, left = 18f, roll = -16f, fwd = 0.035f, down = 0.06f, tip; public Vector3 dir = Vector3.down; }
    static readonly Way m16 = new Way { dir = new Vector3(0f, -0.99f, 0.12f) }, ak = new Way { roll = -22f, down = 0.02f, dir = new Vector3(0f, -0.90f, 0.43f), tip = -14f }, ump = new Way { up = 18f }, sar = new Way { up = 16f, left = 20f, roll = -20f, fwd = 0.10f, down = 0.08f, dir = new Vector3(0f, -0.98f, -0.17f) }, p90 = new Way { up = 6f, left = 22f, roll = -20f, fwd = 0.215f, down = 0.13f, dir = new Vector3(-0.66f, 0.72f, -0.20f), tip = 8f },
        awm = new Way { up = 8f, left = 16f, roll = -20f }, pistolWay = new Way { up = 24f, left = 14f, roll = -14f, fwd = 0.34f, down = 0.02f, dir = new Vector3(0f, -0.957f, -0.292f) }, tubeWay = new Way { up = 10f, left = 20f, roll = -42f, down = 0.08f };
    static Way WayOf(string id) => id switch { "ak47" => ak, "mp5" => ump, "sar21" => sar, "p90" => p90, "awm" => awm, "glock17" => pistolWay, "r870" => tubeWay, _ => m16 };
    float Secs => Mathf.Max(0f, ReloadT) * ReloadLen; bool tube => GunId == "r870";

    // The times of a magazine change, in seconds. A magazine that still holds rounds goes back into the pouch; an empty one falls: by itself where the gun lets it go at the press of a button, thrown aside where it must be taken out by hand.
    static bool Keeps(string id) => id == "awm" || id == "p90";   // long, dear magazines go back on the belt even when they are empty
    struct Beat { public float grab, strip, pouch, take, well, seat, work, end; public bool falls; }
    float HomeOf(Beat b) => GunId == "ak47" || GunId == "awm" ? b.work + 0.48f : b.end - 0.02f;   // when the support hand is back on the fore-end
    static Beat BeatOf(string id, bool empty)
    {
        bool button = id == "m16a4" || id == "mp5" || id == "glock17"; float a = id == "awm" && empty ? 0.62f : 0f, slow = id == "glock17" ? 0.88f : id == "awm" || id == "p90" ? 1.12f : 1f; var b = new Beat { falls = empty && button };
        if (b.falls) { b.grab = b.strip = id == "glock17" ? 0.22f : 0.09f; b.pouch = 0.42f; b.take = 0.56f; } else { bool drop = empty && !Keeps(id); b.grab = a + 0.30f; b.strip = a + (id == "p90" ? 0.56f : 0.46f); b.pouch = a + (drop ? 0.80f : id == "p90" ? 1.06f : 0.96f); b.take = a + (drop ? 0.94f : id == "p90" ? 1.38f : 1.28f); }
        b.pouch *= slow; b.take *= slow; b.well = b.take + 0.50f * slow; bool palm = id == "glock17" || id == "awm"; if (palm && !b.falls) { b.strip += 0.12f; b.pouch += 0.12f; b.take += 0.12f; b.well += 0.12f; } b.seat = b.well + (id == "ak47" ? 0.20f : id == "p90" ? 0.32f : palm ? 0.36f : 0.13f); b.work = b.seat + 0.10f;
        b.end = b.work + (!empty ? 0.52f : id == "ak47" ? 1.10f : id == "awm" ? 0.94f : id == "glock17" ? 0.80f : id == "sar21" || id == "p90" ? 1.08f : 0.96f); return b;
    }
    public static float ReloadTime(GunDef d, bool empty, bool first) => d.tube ? d.reload + (first ? 0.45f : 0f) : BeatOf(d.model, empty).end;

    void ReloadPose(float s, out Vector3 pos, out Quaternion rot)
    {
        var w = WayOf(GunId); Vector3 up = Vector3.up, fw = transform.forward, rt = transform.right; float x = ReloadT < 0f ? 9f : Secs; var b = tube ? default : BeatOf(GunId, ReloadEmpty);
        bool rifle = TwoHanded && !tube && GunId != "p90";
        // the gun works with the hand: it dips as the old magazine is pulled, rises to meet the new one, and comes level while the action is worked
        float dip = tube ? 0f : S(b.grab - 0.05f, b.strip, x) - S(b.strip, b.pouch, x), meet = tube ? 0.3f : S(b.take, b.well, x) - S(b.seat, b.work + 0.15f, x), work = tube || !ReloadEmpty ? 0f : S(b.work, b.work + 0.2f, x), look = Mathf.Sin((Time.time + phaseSeed) * 1.7f) * 0.8f;
        rot = Quaternion.LookRotation(fw, up) * Quaternion.Euler(-(w.up + 5f * meet - 4f * dip - 6f * work) + look * 0.5f, -(w.left * (rifle ? LeftK : 1f) * (1f - 0.35f * work)) + look, -(w.roll * (1f + 0.35f * meet) * (1f - 0.7f * work)));
        if (TwoHanded) { pos = uaR.position - rt * (rifle ? 0f : 0.045f) * s + fw * (0.05f + w.fwd) * s - up * (w.down + 0.015f * dip - 0.025f * meet) * s - rot * new Vector3(0f, 0f, GunButtZ); return; }
        pos = Vector3.Lerp(uaL.position, uaR.position, 0.62f) - up * (w.down + 0.02f * dip - 0.035f * meet + 0.045f * work) * s + fw * (w.fwd + 0.085f * work) * s - rot * GunGrip;   // the slide is worked at arm's length, not under the nose
    }

    // ---------- the belt ----------
    // The next magazine is carried in the open, on a clip at the left front of the belt (shells for the shotgun stand there in a row), so it never appears out of nothing: the hand takes it from there. A magazine with rounds left goes on the clip behind.
    static readonly Vector3 BeltOut = new Vector3(-0.80f, 0f, 0.60f), BeltAlong = new Vector3(0.60f, 0f, 0.80f); const int SHELLS = 6;
    [System.NonSerialized] public int SpareRounds = 1; Transform belt; GameObject spare, kept; readonly GameObject[] row = new GameObject[SHELLS]; float refillAt; int shellNo; string beltId;
    Quaternion BeltTurn(float s) => GunId == "p90" ? Quaternion.LookRotation(Vector3.Cross((BeltAlong * 0.92f - Vector3.up * 0.38f).normalized, BeltOut), BeltOut) : Quaternion.LookRotation(BeltAlong) * Quaternion.Euler(tube ? ShellTilt : GunId == "glock17" ? 70f : 50f, 0f, 0f);
    readonly List<Mesh> beltMade = new List<Mesh>(); void BeltOff() { if (belt) Destroy(belt.gameObject); belt = null; foreach (var m in beltMade) if (m) Destroy(m); beltMade.Clear(); }   // its meshes are made for this waist and this gun: they go with it
    void BeltKit()
    {
        BeltOff(); spare = kept = null; for (int i = 0; i < SHELLS; i++) row[i] = null; if (trunk == null || !Gun || !GunMag && !tube) return;
        float s = H / 1.75f; belt = new GameObject("belt").transform; belt.SetParent(hips, false); belt.localScale = Vector3.one / hips.lossyScale.x;   /* the model is scaled to its stature, metal is not */ Quaternion inv = Quaternion.Inverse(trunk.hipRest); Vector3 size = new Vector3(0.022f, 0.05f, 0.05f); Mesh mesh = null;
        if (!tube) { foreach (var f in GunMag.GetComponentsInChildren<MeshFilter>()) if (mesh == null || f.sharedMesh.vertexCount > mesh.vertexCount) mesh = f.sharedMesh; size = mesh.bounds.size; }
        float thick = GunId == "p90" ? size.y : size.x, gap = tube ? 0.021f : 0.024f;   // room for the fingers behind it
        Vector3 at = BeltOut * (trunk.hip * H + thick * 0.5f + gap) + Vector3.up * (0.045f * H - (GunId == "p90" ? 0.09f : 0f)); belt.position = hips.position + hips.rotation * inv * at; belt.rotation = hips.rotation * inv * BeltTurn(s);
        var cloth = GameKit.Mat(new Color(0.035f, 0.036f, 0.038f), 0.25f);
        // the belt itself, laid round the waist of this model
        var band = new Mesh { name = "belt" }; var bv = new List<Vector3>(); var bt = new List<int>(); Quaternion toBelt = Quaternion.Inverse(belt.rotation) * hips.rotation * inv; Vector3 mid = belt.InverseTransformPoint(hips.position);
        for (int i = 0; i < WAIST; i++) { float a = i * 2f * Mathf.PI / WAIST, d = (trunk.waist[i] + trunk.waist[(i + 1) % WAIST] + trunk.waist[(i + WAIST - 1) % WAIST]) / 3f * H + 0.005f; for (int k = 0; k < 4; k++) bv.Add(mid + toBelt * (new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (d - (k == 0 || k == 3 ? 0.012f : 0f)) + Vector3.up * (0.045f * H + (k < 2 ? -0.019f : 0.019f)))); }
        for (int i = 0; i < WAIST; i++) for (int k = 0; k < 3; k++) { int a = i * 4 + k, b = (i + 1) % WAIST * 4 + k; bt.Add(a); bt.Add(a + 1); bt.Add(b + 1); bt.Add(a); bt.Add(b + 1); bt.Add(b); bt.Add(a); bt.Add(b + 1); bt.Add(a + 1); bt.Add(a); bt.Add(b); bt.Add(b + 1); }
        band.SetVertices(bv); band.SetTriangles(bt, 0); band.RecalculateNormals(); band.normals = System.Array.ConvertAll(band.vertices, q => (q - mid - toBelt * Vector3.up * Vector3.Dot(toBelt * Vector3.up, q - mid)).normalized); band.RecalculateBounds(); beltMade.Add(band); GameKit.Render(belt, "band", band, cloth);
        if (tube)
        {
            for (int i = 0; i < SHELLS; i++) { var t = Casings.Loose("12ga"); t.SetParent(belt, false); t.localPosition = ShellAt(i); t.localRotation = Quaternion.identity; row[i] = t.gameObject; }
for (int i = 0; i < SHELLS; i++) { float x = (i - (SHELLS - 1) * 0.5f) * 0.029f; Vector3 n = (BeltOut + BeltAlong * x * 6.4f).normalized; Plate(belt, belt.InverseTransformDirection(hips.rotation * inv * Vector3.Cross(n, Vector3.up)), belt.InverseTransformDirection(hips.rotation * inv * n), ShellAt(i) + belt.InverseTransformPoint(belt.position - hips.rotation * inv * n * 0.021f + belt.rotation * new Vector3(0f, 0f, 0.020f)), new Vector3(0.030f, 0.014f, 0.022f), cloth); }
            return;
        }
        spare = Copy(Vector3.zero); kept = Copy(belt.InverseTransformPoint(belt.position + hips.rotation * inv * KeptAt)); kept.SetActive(false);
        for (int i = 0; i < 2; i++) { Vector3 o = i == 0 ? Vector3.zero : KeptAt; Plate(belt, belt.InverseTransformDirection(hips.rotation * inv * BeltAlong), belt.InverseTransformDirection(hips.rotation * inv * BeltOut), belt.InverseTransformPoint(belt.position + hips.rotation * inv * (o - BeltOut * (thick * 0.5f + gap * 0.5f)) + belt.rotation * ClipAt(size)), new Vector3(0.030f, 0.030f, gap), cloth); }
    }
    Vector3 ClipAt(Vector3 size) => GunId == "p90" ? new Vector3(0f, 0f, size.z * 0.06f - 0.09f) : Vector3.up * size.y * 0.30f;   // the clip holds the end the hand does not
    static Vector3 KeptAt => BeltAlong * -KeptBack - BeltOut * (0.175f - Mathf.Sqrt(0.175f * 0.175f - KeptBack * KeptBack)); public static float KeptBack = 0.138f;   // far enough behind the next one for a hand between them
    Vector3 ShellAt(int i) { float x = (i - (SHELLS - 1) * 0.5f) * 0.029f; return Quaternion.Inverse(BeltTurn(1f)) * (BeltAlong * x - BeltOut * (x * x * 3.2f)); }   // the row follows the waist
    GameObject Copy(Vector3 at) { var g = Instantiate(GunMag.gameObject, belt, false); g.name = "spare"; g.transform.localPosition = at + GunMagRest - GunMagMid; g.transform.localRotation = Quaternion.identity; g.SetActive(true); foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.enabled = true; return g; }
    void Plate(Transform on, Vector3 along, Vector3 outward, Vector3 at, Vector3 size, Material m) { var mb = new GameKit.MB(); mb.Box(-size * 0.5f, size * 0.5f, 1, 1, true, true); var t = new GameObject("clip").transform; t.SetParent(on, false); t.localPosition = at; t.localRotation = Quaternion.LookRotation(outward, Vector3.Cross(outward, along)); var clip = mb.ToMesh(); beltMade.Add(clip); GameKit.Render(t, "part", clip, m); }
    // what hangs on the belt just now
    void BeltShow(bool taken)
    {
        if (!belt) return; bool full = Time.time >= refillAt;
        if (spare && spare.activeSelf != (!taken && full && SpareRounds > 0)) spare.SetActive(!spare.activeSelf);
        if (tube) for (int i = 0; i < SHELLS; i++) if (row[i]) { bool on = (ReloadT < 0f && full || i > shellNo % SHELLS || i == shellNo % SHELLS && ReloadT >= 0f && !taken) && i < SpareRounds; if (row[i].activeSelf != on) row[i].SetActive(on); }
    }
    void OnBelt(out Vector3 p, out Quaternion q) { q = belt.rotation; p = belt.position - q * GunMagMid; }

    float evMag, evIn, evTap, evRack, evDrop;
    void Reload(HandHold hr, HandHold hl, float s, Vector3 handL, Quaternion handLq, float left)
    {
        Quaternion gq = Gun.rotation; Vector3 gp = Gun.position; Vector3 up = transform.up, fw = transform.forward, rt = transform.right; float x = Secs;
        Vector3 pp, aside = gq * new Vector3(-1f, -0.35f, 0f); Quaternion bq; if (belt) OnBelt(out pp, out bq); else { bq = Quaternion.LookRotation(fw, up) * Quaternion.Euler(50f, 0f, 0f); pp = hips.position - rt * 0.18f * s + fw * 0.14f * s + up * 0.10f * s - bq * GunMagMid; }
        if (TwoHanded && GunId != "p90") hl = Nearer(hl, gp, gq);
        if (tube) { Shells(hr, hl, s, x, gp, gq, aside); return; }
        var hm = heldMag ?? hl; var w = WayOf(GunId); var b = BeatOf(GunId, ReloadEmpty); Vector3 dir = w.dir.normalized, mid = GunMagMid, hinge = mid - dir * 0.05f; float len = GunId == "ak47" ? 0.085f : TwoHanded ? 0.15f : 0.12f; bool empty = ReloadEmpty, keeps = !empty || Keeps(GunId);
        // the gun's frame as the magazine sees it: drawn out along its way and tipped by k
        void Out(float k, out Vector3 p, out Quaternion q)
        {
            if (GunId == "p90")
            {   // it lies on top, under the sight: its tail is lifted, then it is drawn out backwards until its nose is clear of the sight's legs
                Vector3 nose = new Vector3(0f, mid.y, 0.150f); Quaternion lift = Quaternion.AngleAxis(13f * S(0f, 0.35f, k), Vector3.right); p = gp + gq * (nose - lift * nose + lift * Vector3.back * 0.128f * S(0.22f, 1f, k)); q = gq * lift; return;
            } Quaternion tip = Quaternion.AngleAxis(w.tip * Mathf.Min(1f, k * 2f), Vector3.right); p = gp + gq * (dir * len * k + hinge - tip * hinge); q = gq * tip; }
        float half = GunId == "p90" ? 0.3f : 0.62f; Out(1f, out var op, out var oq); Out(0.32f, out var lp1, out var lq1); bool top = GunId == "p90"; Vector3 fore = gp + gq * hl.p; Quaternion foreQ = gq * hl.q; if (left < 1f) { fore = Vector3.Lerp(handL, fore, left); foreQ = Quaternion.Slerp(handLq, foreQ, left); }
        // to which side the open hand is clear of a hold: the fore-end, the magazine (on its left; the P90's on top), the cocking piece
        Vector3 offF = ForeOff, offM = GunId == "p90" ? new Vector3(-0.01f, 0.050f, 0f) : new Vector3(-0.045f, -0.008f, 0f), offR = GunId == "p90" ? new Vector3(-0.050f, 0f, 0f) : GunId == "glock17" ? new Vector3(-0.030f, 0.040f, -0.020f) : new Vector3(-0.075f, -0.004f, 0.004f), offP = new Vector3(-0.01f, -0.045f, 0f);

        Vector3 offB = belt ? Quaternion.Inverse(bq) * (hips.rotation * Quaternion.Inverse(trunk.hipRest) * BeltOut) * 0.055f : offM, offK = belt ? offB * 1.8f - Quaternion.Inverse(bq) * (hips.rotation * Quaternion.Inverse(trunk.hipRest) * BeltAlong) * 0.045f : offM;   // at the belt the hand comes and goes straight out from the body

        // ---- the support hand ----
        ways = 0; Go(0f, fore, foreQ, hl);
        if (b.falls) { if (fromGun) { Off(0.09f, gp, gq, hl, true, offF); if (TwoHanded) { Via(0.20f, gp + gq * (hl.p + new Vector3(-0.105f, -0.085f, 0f)), Quaternion.Slerp(foreQ, bq * hm.q, 0.04f), Opened(hl, true)); Via(0.33f, Vector3.Lerp(gp + gq * (hl.p + new Vector3(-0.13f, -0.12f, -0.03f)), pp + bq * (hm.p + offM), 0.45f), Quaternion.Slerp(foreQ, bq * hm.q, 0.36f), Opened(hl, true)); } } }   /* out to the left first: the old magazine hangs in the way */
        else
        {
            float a0 = GunId == "awm" && empty ? 0.56f : 0f; if (a0 > 0f) Go(a0, fore, foreQ, hl); if (fromGun) Off(a0 + 0.10f, gp, gq, hl, true, offF);
            if (hPush != null) { Out(half, out var h1, out var h2); Off(b.grab - 0.07f, gp, gq, hPush, true, offP, 0.03f); On(b.grab, gp, gq, hPush); On((b.grab + b.strip) * 0.5f, h1, h2, hPush); On(b.strip, op, oq, hm); } else { Off(b.grab - 0.09f, gp, gq, hm, true, offM, 0.03f); On(b.grab, gp, gq, hm); if (top) { On(b.grab + 0.10f, lp1, lq1, hm); On(b.strip + 0.10f, op, oq, hm); } else On(b.strip, op, oq, hm, 0f, true); }
            if (!keeps) Off(b.strip + 0.12f, op, oq, hm, true, offM); else { Vector3 pk = kept ? kept.transform.position - bq * GunMagRest : pp; Via(b.pouch - 0.13f, pk + bq * (hm.p + offK), bq * hm.q, hm, 0.05f); On(b.pouch, pk, bq, hm); Off(b.pouch + 0.085f, pk, bq, hm, true, offK); Via((b.pouch + b.take) * 0.5f + 0.015f, Vector3.Lerp(pk, pp, 0.5f) + bq * (hm.p + offB * 2.2f), bq * hm.q, Opened(hm, true)); }   /* out from the body, over to the next one */
        }
        if (!keeps || b.falls) Off(b.take - 0.10f, pp, bq, hm, true, offB, 0.05f); else Off(b.take - 0.09f, pp, bq, hm, true, offB * 1.5f);
        On(b.take, pp, bq, hm); On(b.take + 0.08f, pp + bq * offB * 0.8f, bq, hm);
        On(b.well, op, oq, hm, top ? 0.12f : 0.07f); if (top) On(b.seat - 0.07f, lp1, lq1, hm); if (GunId == "ak47") { Out(0.42f, out var hp, out var hq); On(b.well + 0.09f, hp, gq * Quaternion.AngleAxis(w.tip, Vector3.right), hm); }
        if (hPush != null)
        {   // a short magazine vanishes into the grip: the fingers let go half-way and the open palm drives it home
            Out(half, out var up1, out var uq1); On(b.seat - 0.22f, up1, uq1, hm); On(b.seat - 0.09f, up1, uq1, hPush); On(b.seat, gp, gq, hPush, 0f, true); On(b.work, gp, gq, hPush); Off(b.work + 0.07f, gp, gq, hPush, true, offP);
        }
        else { On(b.seat, gp, gq, hm, 0f, true); On(b.work, gp, gq, hm); Off(b.work + 0.08f, gp, gq, hm, true, offM); }
        if (empty && hCatch != null)
        {   // up the side of the well: the thumb presses the bolt catch
            Vector3 offC = new Vector3(-0.035f, -0.012f, 0f); Off(b.work + 0.17f, gp, gq, hCatch, true, offC); On(b.work + 0.25f, gp, gq, hCatch); On(b.work + 0.41f, gp + gq * Vector3.right * 0.004f, gq, hCatch); Off(b.work + 0.48f, gp, gq, hCatch, true, offC);
        }
        else if (empty && GunId == "glock17" && hRack != null)
        {   // the slide stands open: over the top of it, a little further back, and let go: it slams shut on the first round
            float t0 = b.work + 0.28f; Vector3 f = gq * Vector3.forward; Off(t0 - 0.10f, gp - f * 0.034f, gq, hRack, true, offR); On(t0, gp - f * 0.034f, gq, hRack); On(t0 + 0.12f, gp - f * 0.041f, gq, hRack); Off(t0 + 0.21f, gp - f * 0.060f, gq, hRack, true, offR);
        }
        else if (empty && hRack != null && GunId != "ak47")
        {   // over to the cocking lever: back, let go
            float t0 = b.work + 0.28f; Vector3 f = gq * Vector3.forward; if (top) Via(b.work + 0.135f, gp + gq * (Vector3.Lerp(hm.p + offM, hRack.p + offR, 0.55f) + new Vector3(-0.045f, 0.010f, 0f)), gq * Quaternion.Slerp(hm.q, hRack.q, 0.5f), Opened(hRack, true)); Off(t0 - 0.09f, gp, gq, hRack, true, offR); On(t0, gp, gq, hRack); On(t0 + 0.16f, gp - f * 0.065f, gq, hRack, 0f, true); On(t0 + 0.21f, gp - f * 0.070f, gq, hRack); Off(t0 + 0.26f, gp - f * 0.070f, gq, hRack, true, offR);
        }
        float home = HomeOf(b);
        if (TwoHanded) Via(home - 0.31f, gp + gq * (hl.p + (top ? new Vector3(-0.060f, -0.050f, -0.040f) : new Vector3(-0.100f, -0.085f, 0.025f))), gq * hl.q, Opened(hl, true));   /* down the left side, then under the fore-end */
        else Via(home - 0.19f, gp + gq * (hl.p + new Vector3(-0.105f, -0.050f, 0.015f)), gq * hl.q, Opened(hl, true));
        Off(home - 0.15f, gp, gq, hl, true, TwoHanded && !top ? offF + new Vector3(0f, -0.022f, 0.012f) : offF); Go(home, gp + gq * hl.p, gq * hl.q, hl); Walk(true, x, aside);

        // ---- the firing hand ---- (it only leaves the grip where the real drill asks for it)
        bool away = false;
        if (empty && GunId == "ak47" && hRack != null)
        {
            float t0 = b.work + 0.36f, pull = S(t0 + 0.26f, t0 + 0.42f, x) - Mathf.InverseLerp(t0 + 0.45f, t0 + 0.49f, x); if (bolt) bolt.localPosition = boltRest - Vector3.forward * 0.082f * pull; float hand = S(t0 + 0.26f, t0 + 0.42f, x);
            Vector3 offG = new Vector3(0.045f, -0.006f, -0.012f), offH = new Vector3(0.048f, 0.012f, 0f), slid = gp - gq * Vector3.forward * 0.082f * hand; ways = 0; On(0f, gp, gq, hr); On(t0, gp, gq, hr); Off(t0 + 0.07f, gp, gq, hr, false, offG); Off(t0 + 0.18f, gp, gq, hRack, false, offH); On(t0 + 0.25f, gp, gq, hRack); On(t0 + 0.45f, slid, gq, hRack); Off(t0 + 0.53f, slid, gq, hRack, false, offH); Off(b.end - 0.09f, gp, gq, hr, false, offG); On(b.end, gp, gq, hr); if (x > t0) { Walk(false, x, gq * Vector3.right); away = true; }
            if (Cross(ref evRack, x, t0 + 0.27f)) Synth.At(Synth.Rack(), gp, 0.5f, 1.1f); if (Cross(ref evTap, x, t0 + 0.48f)) Knock(-0.010f, -1.4f, 1.5f);
        }
        else if (GunId == "awm" && empty && hBolt != null)
        {   // open the bolt first, close it on the fresh magazine
            float lift = S(0.20f, 0.32f, x) - S(b.work + 0.59f, b.work + 0.70f, x), back = S(0.32f, 0.48f, x) - S(b.work + 0.37f, b.work + 0.57f, x); BoltPose(lift, back, out var bp, out var bq2); Vector3 offG = new Vector3(0.045f, 0.004f, -0.012f), by = bp + gq * new Vector3(0.040f, 0.012f, -0.010f); var ob = Opened(hBolt, false); ways = 0; On(0f, gp, gq, hr); Off(0.06f, gp, gq, hr, false, offG); Go(0.13f, by, bq2, ob); Go(0.19f, bp, bq2, hBolt); Go(0.50f, bp, bq2, hBolt); Go(0.56f, by, bq2, ob); Off(0.66f, gp, gq, hr, false, offG); On(0.72f, gp, gq, hr); On(b.work + 0.03f, gp, gq, hr); Off(b.work + 0.10f, gp, gq, hr, false, offG); Via(b.work + 0.25f, by, bq2, ob); Go(b.work + 0.33f, bp, bq2, hBolt); Go(b.work + 0.72f, bp, bq2, hBolt); Via(b.work + 0.79f, by, bq2, ob); Off(b.end - 0.06f, gp, gq, hr, false, offG); On(b.end, gp, gq, hr); Walk(false, x, gq * Vector3.right); away = true;
            if (Cross(ref evRack, x, 0.24f) | Cross(ref evDrop2, x, b.work + 0.41f)) Synth.At(Synth.Rack(), gp, 0.45f); if (Cross(ref evTap, x, b.work + 0.56f)) Knock(-0.005f, -0.5f, -1f);
        }
        if (!away) { Arm(false, gp + gq * hr.p, gq * hr.q); Fingers(false, hr, null, 0f); }

        // ---- slide, lever, sounds, the magazine itself ----
        if (empty && hCatch != null && Cross(ref evRack, x, b.work + 0.34f)) { Knock(-0.008f, -1.0f, 1f); Synth.At(Synth.MagIn(), gp, 0.55f, 1.5f); }
        if (empty && hRack != null && GunId != "ak47") { float t0 = b.work + 0.28f; if (GunId == "glock17") { slideShut = x > t0 + 0.13f; if (Cross(ref evRack, x, t0 + 0.13f)) { slideT = 0.06f; Knock(-0.006f, -2.5f, 0f); Synth.At(Synth.Rack(), gp, 0.4f, 1.5f); } } else { if (bolt) bolt.localPosition = boltRest - Vector3.forward * LeverBack(x - t0); if (Cross(ref evRack, x, t0 + 0.01f)) Synth.At(Synth.Rack(), gp, 0.5f, 1.15f); if (Cross(ref evTap, x, t0 + 0.29f)) Knock(-0.009f, -1.2f, 1.2f); } }
        if (Cross(ref evMag, x, b.grab)) Synth.At(Synth.MagOut(), gp, 0.5f); if (Cross(ref evIn, x, b.seat)) { Knock(0.004f, TwoHanded ? 2.2f : 3.5f, 1.2f); Synth.At(Synth.MagIn(), gp, 0.6f); }
        if (!GunMag) return;
        float gone = b.falls ? b.grab : keeps ? b.pouch + 0.01f : b.strip + 0.06f; BeltShow(x >= b.take); if (kept && keeps && !b.falls && x >= gone && !kept.activeSelf) kept.SetActive(true); bool inHand = x > b.grab && x < b.seat && !(b.falls && x < b.take);
        // it rides in the hand: its place follows from where the hand really is
        Quaternion mq = hdL.rotation * Quaternion.Inverse(hm.q); Vector3 mp = hdL.position - mq * hm.p;
        if (b.falls || !keeps) { if (inHand && x < gone) GunMag.SetPositionAndRotation(mp + mq * GunMagRest, mq); if (Cross(ref evDrop, x, gone)) Casings.Drop(GunMag, Velocity + (b.falls ? gq * dir * 1.1f : gq * new Vector3(0.75f, -0.35f, 0.7f))); }
        if (hPush != null && (x > b.grab && x < b.strip && !b.falls || x > b.seat - 0.22f && x < b.seat))
        {   // resting on the palm, or half in the gun while the hand changes from fingers to palm
            float mid2 = (b.grab + b.strip) * 0.5f, k = x < b.strip ? (x < mid2 ? half * S(b.grab, mid2, x) : half + (1f - half) * S(mid2, b.strip, x)) : half * (1f - Mathf.Pow(Mathf.InverseLerp(b.seat - 0.09f, b.seat, x), 2f)); Out(k, out mp, out mq);
        }
        bool shown = !(x >= gone && x < b.take); if (GunMag.gameObject.activeSelf != shown) GunMag.gameObject.SetActive(shown);
        if (inHand && shown) GunMag.SetPositionAndRotation(mp + mq * GunMagRest, mq); else if (!inHand) RestMagOnly();
    }
    bool fromGun = true; Vector3 lastL; Quaternion lastLq; float backT = 9f;   // where the hand was when the last shell was in: it travels back to the pump from there
    Vector3 oldFore; bool led; Vector3 ForeOff => ForeOffOf(GunId); static Vector3 ForeOffOf(string id) => id == "p90" ? new Vector3(-0.050f, -0.015f, 0.005f) : id == "glock17" ? new Vector3(-0.060f, -0.030f, 0.012f) : new Vector3(id == "m16a4" ? 0.006f : -0.012f, -0.058f, 0f);
    static float LeverBack(float t) { float u = Mathf.Clamp01(t / 0.16f), v = Mathf.Clamp01((t - 0.16f) / 0.05f); return (0.065f * u * u * (1.6f - 0.6f * u) + 0.005f * v * v * (3f - 2f * v)) * (1f - Mathf.InverseLerp(0.262f, 0.300f, t)); }   // with the finger all the way, forward again when the hand is off it
    public static Vector3 ReadyAt = new Vector3(0.050f, -0.050f, 0.180f), PoleA = new Vector3(0.900f, 0.000f, -0.024f);   // the officer's butt plate, from the shoulder joint
    public static float Protract = 24f, CopOut = 0.010f, ReadyDown = 24f;   // a vest, its pouches and the magazine need room
    float evDrop2; public static float LeftK = 1.8f;   // a rifle's muzzle swings well to the left for a reload: it brings the magazine well within reach
    public static float BeltTilt = -1f, ShellRoll = 10f, ShellGrab = 88f, ShellTilt = 82f;   // tests may try another angle; the top of the magazine leans forward, so the hand meets it with a straight wrist

    // a tube magazine: one shell after another from the belt into the port under the receiver, each pushed in with the thumb
    Transform shell;
    void Shells(HandHold hr, HandHold hl, float s, float x, Vector3 gp, Quaternion gq, Vector3 aside)
    {
        Arm(false, gp + gq * hr.p, gq * hr.q); Fingers(false, hr, null, 0f); var h = hShell ?? hl; float lead = ReloadLen > 0.8f ? ReloadLen - 0.55f : 0f, u = x - lead; Vector3 low = gp + gq * new Vector3(0f, -0.080f, -0.085f), port = gp + gq * new Vector3(0f, -0.020f, -0.070f), pushed = gp + gq * new Vector3(0f, -0.002f, -0.022f);
        Quaternion pq = gq * Quaternion.AngleAxis(ShellRoll, Vector3.forward);   // a shell is round: the hand comes from below, clear of the receiver
        Quaternion bq = belt ? belt.rotation * Quaternion.AngleAxis(ShellGrab, Vector3.forward) : gq; Vector3 bp = belt ? belt.TransformPoint(ShellAt(shellNo % SHELLS)) : hips.position, outw = belt ? hips.rotation * Quaternion.Inverse(trunk.hipRest) * BeltOut : -transform.right, half = Vector3.Lerp(bp + outw * 0.05f, low, 0.75f); Quaternion hq = Quaternion.Slerp(bq, pq, 0.75f); var ho = Opened(h, true); float take = lead > 0f ? 0f : 0.14f;
        ways = 0; if (lead > 0f) { On(-lead, gp, gq, hl); Off(-lead + 0.10f, gp, gq, hl, true, ForeOff); Go(-0.08f, bp + outw * 0.045f + bq * h.p, bq * h.q, ho, 0.04f); On(0f, bp, bq, h); } else { Go(0f, half + hq * h.p, hq * h.q, ho); Go(0.08f, bp + outw * 0.045f + bq * h.p, bq * h.q, ho); On(0.14f, bp, bq, h); }
        On(take + 0.05f, bp + outw * 0.045f, bq, h); On(0.34f, low, pq, h, 0.03f); On(0.41f, port, pq, h); Go(0.485f, port + gq * new Vector3(-0.004f, 0.004f, 0.040f) + pq * h.p, pq * h.q, ho); /* the thumb drives it home */ Via(0.52f, port + gq * new Vector3(-0.010f, -0.040f, 0.020f) + pq * h.p, pq * h.q, ho); Go(0.55f, half + hq * h.p, hq * h.q, ho); Walk(true, u, aside); BeltShow(u >= take);
        if (!shell) { shell = Casings.Loose("12ga"); shell.SetParent(Gun, true); shell.name = "shell"; }
        bool show = u >= take && u < 0.50f; if (shell.gameObject.activeSelf != show) shell.gameObject.SetActive(show); if (show) { Quaternion mq = hdL.rotation * Quaternion.Inverse(h.q); shell.SetPositionAndRotation(hdL.position - mq * h.p, mq);
            if (u > 0.40f) { float a = S(0.40f, 0.44f, u), c = S(0.43f, 0.50f, u); Quaternion nose = pq * Quaternion.AngleAxis(-16f * (1f - c) * a, Vector3.right); Vector3 way = Vector3.Lerp(port, gp + gq * new Vector3(0f, 0.004f, -0.052f), a); shell.SetPositionAndRotation(Vector3.Lerp(way, gp + gq * new Vector3(0f, 0.016f, 0.012f), c), nose); } }   // nose up into the port, then forward into the tube
        if (Cross(ref evIn, u, 0.47f)) { Knock(0.002f, 1.1f, 0.8f); Synth.At(Synth.MagIn(), gp, 0.45f, 1.35f); }
    }

    // a new reload begins: nothing of it has happened yet
    public void BeginReload(bool empty, bool first, float seconds) { ReloadEmpty = empty; ReloadFirst = first; ReloadLen = seconds; evMag = evIn = evTap = evRack = evDrop = evDrop2 = -9f; slideShut = false; pumping = false; if (first) { shellNo = 0; fromGun = TwoHanded || aimW > 0.5f; refillAt = 0f; /* what this reload takes hangs there from its start */ } else shellNo++; if (empty && slide) slideOpen = true; }
    public void EndReload(bool racked)
    {
        refillAt = Time.time + 12f; if (tube && Posed) { lastL = transform.InverseTransformPoint(hdL.position); lastLq = Quaternion.Inverse(transform.rotation) * hdL.rotation; backT = 0f; }
        ReloadT = -1f; slideOpen = false; slideShut = false; RestMag(); if (shell) shell.gameObject.SetActive(false); if (bolt) { bolt.localPosition = boltRest; bolt.localRotation = boltTurn; }
        if (racked && pump) { pumping = true; cycleT = -0.19f; cycleLen = 0.42f; pumpSnd = pumpOut = pumpIn = 0f; }
    }
    void RestMag() { if (!GunMag) return; if (!GunMag.gameObject.activeSelf) GunMag.gameObject.SetActive(true); RestMagOnly(); }
    void RestMagOnly() { GunMag.localPosition = GunMagRest; GunMag.localRotation = Quaternion.identity; }
}
