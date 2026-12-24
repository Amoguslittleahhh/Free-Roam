using System.Collections.Generic;
using UnityEngine;

// How a person moves over the ground: which stride suits the speed, leaning into turns and starts, feet that find kerbs, a head that looks where its owner looks, jumping and landing, footsteps.
public partial class Human
{
    // ---------- stride ----------
    int pace, paceSet = -1;   // 0 walk, 1 run, 2 sprint
    // Each clip is right at exactly one ground speed. The body picks walk, run or sprint and plays that clip a little slower or faster: feet stay planted, and two different strides are never mixed for long.
    void Stride(Vector3 hv, int set, float dt, out Vector2 p, out float rate)
    {
        Vector3 lv = transform.InverseTransformDirection(hv); p = new Vector2(lv.x, lv.z) * (1.75f / H); rate = 1f; float m = p.magnitude;
        if (Seated || Busy || m < 0.08f) { p = Vector2.zero; pace = 0; return; }
        if (gait == null) return; var g = gait.sets[set]; Vector2 d = p / m; float w = Gait.Speed(g.walk, d), r = Gait.Speed(g.run, d), t = Gait.Speed(g.top, d); if (w < 0.1f) return; if (r < w) r = w; if (t < r) t = r;
        float wr = Mathf.Lerp(w, r, 0.30f), rt = Mathf.Lerp(r, t, 0.55f); if (paceSet != set) { paceSet = set; pace = m > rt ? 2 : m > wr ? 1 : 0; }
        if (pace == 0 && m > wr * 1.06f) pace = 1; else if (pace == 1 && m < wr * 0.92f) pace = 0; else if (pace == 1 && t > r * 1.05f && m > rt * 1.03f) pace = 2; else if (pace == 2 && m < rt * 0.95f) pace = 1;
        float c = pace == 0 ? w : pace == 1 ? r : t; rate = Mathf.Clamp(m / c, pace == 0 ? 0.62f : 0.70f, 1.45f); p = d * Mathf.Min(c, m / rate);   // slower still: the same stride, shorter (blended toward standing)
    }

    // ---------- lean, kerbs, landing ----------
    Vector3 lastHv, acc; float leanR, leanP, stepY, lastRootY, landT = 9f, landK, fallV; bool jumped;
    void Sway(Transform model, Vector3 hv, float dt)
    {
        // a runner leans into the turn and into the start, and sits back to stop: the lean that balances the push, tan(a) = a / g
        Vector3 a = (hv - lastHv) / Mathf.Max(dt, 1e-4f); lastHv = hv; if (a.sqrMagnitude > 900f) a = Vector3.zero; acc = Vector3.Lerp(acc, a, 1f - Mathf.Exp(-9f * dt));
        bool stand = Seated || Busy || !Grounded || HandsUp; float side = stand ? 0f : Vector3.Dot(acc, transform.right), fore = stand ? 0f : Vector3.Dot(acc, transform.forward);
        leanR = Mathf.Lerp(leanR, Mathf.Clamp(-Mathf.Atan(side / 9.81f) * Mathf.Rad2Deg * 0.65f, -13f, 13f), 1f - Mathf.Exp(-7f * dt)); leanP = Mathf.Lerp(leanP, Mathf.Clamp(Mathf.Atan(fore / 9.81f) * Mathf.Rad2Deg * 0.42f, -9f, 11f), 1f - Mathf.Exp(-7f * dt));
        // up or down a kerb: the root jumps the 15 cm at once, the body follows within a stride
        float y = transform.position.y; if (IsPlayer && Grounded && !Seated && Mathf.Abs(y - lastRootY) < 0.4f) stepY += lastRootY - y; else if (!Grounded || Seated) stepY = 0f; lastRootY = y; stepY = Mathf.Lerp(stepY, 0f, 1f - Mathf.Exp(-11f * dt));
        model.localPosition = new Vector3(0f, Mathf.Clamp(stepY, -0.3f, 0.3f), 0f); model.localRotation = Quaternion.Euler(leanP, 0f, leanR); landT += dt;
    }
    public float LandDip => landT < 0.45f ? landK * Mathf.Sin(landT / 0.45f * Mathf.PI) * Mathf.Exp(-landT * 3f) : 0f;   // the knees give after a drop (the camera follows)

    // each foot stands on what is under it, and the pelvis comes down to the lower one
    float gL, gR, gHip;
    void Ground(float dt)
    {
        if (!IsPlayer || HandsUp) return; bool on = Grounded && !Busy && !jumped; float dip = LandDip * 0.10f * H / 1.75f; float s = H / 1.75f, root = transform.position.y; Vector3 lp = ftL.position, rp = ftR.position;
        float Under(Vector3 f) => Physics.Raycast(new Vector3(f.x, root + 0.55f, f.z), Vector3.down, out var h, 1.0f, ~((1 << LAYER) | (1 << RAGDOLL) | (1 << 2)), QueryTriggerInteraction.Ignore) && !(h.collider is CharacterController) && h.rigidbody == null ? Mathf.Clamp(h.point.y - root, -0.32f, 0.32f) : 0f;
        float k = 1f - Mathf.Exp(-14f * dt); gL = Mathf.Lerp(gL, on ? Under(lp) : 0f, k); gR = Mathf.Lerp(gR, on ? Under(rp) : 0f, k); gHip = Mathf.Lerp(gHip, Mathf.Min(0f, Mathf.Min(gL, gR)), k);
        if (Mathf.Abs(gL) + Mathf.Abs(gR) < 0.004f && dip < 0.002f) return;
        Quaternion ql = ftL.rotation, qr = ftR.rotation; hips.position += Vector3.up * (gHip - dip); Vector3 kneeL = shnL.position + transform.forward * 0.6f, kneeR = shnR.position + transform.forward * 0.6f;
        Ik(thL, shnL, ftL, lp + Vector3.up * gL, kneeL); Ik(thR, shnR, ftR, rp + Vector3.up * gR, kneeR); ftL.rotation = ql; ftR.rotation = qr;
    }

    // ---------- the head ----------
    [System.NonSerialized] public Vector3? LookAt; float lookY, lookP, clipYaw;
    void TurnHead(float dt)
    {
        if (trunk != null && Gun)
        {   // the rifle and pistol clips stand with the face turned well to the side: take that out, keep the small movements
            Vector3 f = Quaternion.Inverse(transform.rotation) * head.rotation * Quaternion.Inverse(trunk.headRest) * Vector3.forward; float a = Mathf.Abs(f.y) < 0.95f && !Busy ? Mathf.Clamp(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, -75f, 75f) : 0f;
            clipYaw = Mathf.Lerp(clipYaw, a, 1f - Mathf.Exp(-6f * dt)); neck.rotation = Quaternion.AngleAxis(-clipYaw * 0.45f, Vector3.up) * neck.rotation; head.rotation = Quaternion.AngleAxis(-clipYaw * 0.55f, Vector3.up) * head.rotation;
        }
        else clipYaw = 0f;
        Vector3? to = LookAt; Vector3 fw = transform.forward; float wy = 0f, wp = 0f;
        if (ReloadT >= 0f && Gun && ReloadT < 0.72f) to = Gun.TransformPoint(GunMag ? GunMagMid : Vector3.zero);   // the eyes go to the magazine well
        if (to.HasValue && (!Aiming || ReloadT >= 0f) && !Busy)
        {
            Vector3 d = transform.InverseTransformDirection((to.Value - head.position).normalized); float y = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, p = -Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
            if (Mathf.Abs(y) < 115f) { float run = Mathf.InverseLerp(7f, 3f, Velocity.magnitude) * 0.5f + 0.5f; wy = Mathf.Clamp(y, -62f, 62f) * run; wp = Mathf.Clamp(p, -30f, 38f) * run; }   // nobody looks over the shoulder for long
        }
        float k = 1f - Mathf.Exp(-7f * dt); lookY = Mathf.Lerp(lookY, wy, k); lookP = Mathf.Lerp(lookP, wp, k); if (Mathf.Abs(lookY) + Mathf.Abs(lookP) < 0.2f) return;
        Vector3 up = Vector3.up, rt = transform.right; void Turn(Transform b, float f) => b.rotation = Quaternion.AngleAxis(lookY * f, up) * Quaternion.AngleAxis(lookP * f, rt) * b.rotation;
        Turn(chest, 0.12f); Turn(neck, 0.35f); Turn(head, 0.45f);
    }

    // ---------- jumping ----------
    public void Jump() { if (!mocap || !anim) return; jumped = true; airT = 0.01f; anim.SetTrigger(aJump); }

    // ---------- footsteps ----------
    bool downL, downR; float stepAt;
    void Steps(Vector3 hv)
    {
        if (!IsPlayer && !IsCop) return; float v = hv.magnitude; if (!Grounded || v < 0.6f) { downL = downR = false; return; }
        float y = transform.position.y, lim = 0.125f * H / 1.75f; bool l = ftL.position.y - y - gL < lim, r = ftR.position.y - y - gR < lim;
        if ((l && !downL || r && !downR) && Time.time > stepAt) { stepAt = Time.time + 0.16f; Synth.At(Synth.Step(), transform.position, Mathf.Lerp(0.05f, 0.30f, v / 6f) * (IsPlayer ? 1f : 0.7f), Random.Range(0.85f, 1.1f) * (v > 4f ? 0.9f : 1f), 1.5f, 40f); }
        downL = l; downR = r;
    }
}
