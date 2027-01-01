using UnityEngine;

// The gun as its owner sees it through his own eyes. It hangs on the view, not on the moving body: it stands still on the screen, and everything that moves it is made here on purpose and in small measure
// (a step, a turn of the head, a shot). Hands and arms are then solved onto it as always.
public partial class Human
{
    // where the pistol grip is, seen from the eye (right, up, ahead; metres)
    static Vector3 HipOf(string id) => id switch { "glock17" => new Vector3(0.100f, -0.172f, 0.38f), "p90" => new Vector3(0.120f, -0.245f, 0.29f), "mp5" => new Vector3(0.125f, -0.315f, 0.29f), "r870" => new Vector3(0.115f, -0.215f, 0.25f), "awm" => new Vector3(0.125f, -0.260f, 0.23f), "ak47" => new Vector3(0.120f, -0.290f, 0.27f), "sar21" => new Vector3(0.115f, -0.262f, 0.30f), _ => new Vector3(0.125f, -0.335f, 0.28f) };
    Vector2 lag; float bobT, bobW, rollW; [System.NonSerialized] public Vector3 InView, SightInView; Quaternion eyeWas = Quaternion.identity; bool ownView, shMoved; Vector3 shR0, shL0, anchorR, anchorL;

    // ---------- a grenade: the support hand leaves the gun, comes up beside the head and throws; the gun goes down a little meanwhile ----------
    public const float TossLen = 0.62f, TossOut = 0.26f; [System.NonSerialized] public float TossT = -1f; GameObject tossed;
    public bool Toss() { if (TossT >= 0f || TubeT >= 0f || StabT >= 0f || ReloadT >= 0f || Dead) return false; if (IsPlayer && Player.I.ArtistOn && Player.I.fp.Artist && Player.I.fp.Artist.Busy) return false; TossT = 0f; return true; }
    void TossStep(float dt) { if (TossT < 0f) return; TossT += dt; if (TossT >= TossLen) TossT = -1f; if (tossed && (TossT < 0f || TossT >= TossOut)) Destroy(tossed); }
    void TossHand(HandHold hl, Vector3 E, Quaternion v, Vector3 tp, Quaternion tq, float s)
    {
        float t = TossT; Vector3 back = E + v * new Vector3(-0.23f, -0.09f, 0.34f) * s, front = E + v * new Vector3(-0.05f, 0.02f, 0.58f) * s, down = E + v * new Vector3(-0.16f, -0.28f, 0.44f) * s; Quaternion up = v * Quaternion.Euler(-70f, 20f, 25f) * hl.q, over = v * Quaternion.Euler(15f, 10f, 10f) * hl.q; Vector3 p; Quaternion q; float open;
        if (t < 0.16f) { float k = S(0f, 0.16f, t); p = Vector3.Lerp(tp, back, k) + v * Vector3.down * Mathf.Sin(k * Mathf.PI) * 0.05f; q = Quaternion.Slerp(tq, up, k); open = 0f; } else if (t < TossOut + 0.03f) { float k = S(0.16f, TossOut + 0.03f, t); p = Vector3.Lerp(back, front, k); q = Quaternion.Slerp(up, over, k); open = S(TossOut - 0.03f, TossOut + 0.02f, t); } else if (t < 0.42f) { float k = S(TossOut + 0.03f, 0.42f, t); p = Vector3.Lerp(front, down, k); q = Quaternion.Slerp(over, tq, k); open = 1f; } else { float k = S(0.42f, TossLen, t); p = Vector3.Lerp(down, tp, k); q = tq; open = 1f - S(0.5f, TossLen, t); }
        Arm(true, p, q); Fingers(true, hl, Opened(hl, true), open); if (t > 0.05f && t < TossOut) { if (!tossed) { tossed = Arena.Body(transform); tossed.layer = LAYER; tossed.transform.localScale = Vector3.one * 0.85f; } Vector3 palm = (new Vector3(0f, hl.p.y * 0.5f + GunFore.y * 0.5f, hl.p.z) - hl.p) * 0.8f; tossed.transform.SetPositionAndRotation(p + q * Quaternion.Inverse(hl.q) * palm, q); }
    }

    // nobody sees his own shoulder: where an arm is too short for what the hand holds, its root comes along instead of the gun
    void Stretch(bool left, Vector3 wrist)
    {
        var u = left ? uaL : uaR; Vector3 d = wrist - u.position; float over = d.magnitude - ArmLength(left) * 0.965f; if (over <= 0f) return; if (!shMoved) { shR0 = uaR.localPosition; shL0 = uaL.localPosition; shMoved = true; } u.position += d.normalized * over;
    }
    void ShouldersBack() { if (!shMoved) return; shMoved = false; uaR.localPosition = shR0; uaL.localPosition = shL0; }

    void OwnView(HandHold hr, HandHold hl, float r, float s, float dt)
    {
        var p = Player.I; p.Eyes(out Vector3 E, out Quaternion v); float a = BodyView.Step(p, dt), free = 1f - a; Quaternion flat = Quaternion.Euler(0f, p.Yaw, 0f); Vector3 go = Quaternion.Inverse(flat) * Velocity; float pace = Grounded && Lean < 0.3f ? new Vector2(go.x, go.z).magnitude : 0f;
        // it trails a little behind a turn of the head, rocks with the steps and leans into a side step: all of it gone when the sights are up
        Vector3 turn = (Quaternion.Inverse(eyeWas) * v).eulerAngles; eyeWas = v; Vector2 rate = new Vector2(Mathf.DeltaAngle(0f, turn.y), Mathf.DeltaAngle(0f, turn.x)) / Mathf.Max(dt, 1e-4f); if (rate.sqrMagnitude > 2000f * 2000f) rate = Vector2.zero; lag = Vector2.Lerp(lag, new Vector2(Mathf.Clamp(-rate.x * 0.008f, -1.6f, 1.6f), Mathf.Clamp(-rate.y * 0.008f, -1.2f, 1.2f)), 1f - Mathf.Exp(-11f * dt));
        bobW = Mathf.MoveTowards(bobW, Mathf.Clamp01(pace / 4.7f), dt * 5f); bobT += dt * Mathf.PI * Mathf.Clamp(pace * 0.44f, 1.2f, 2.9f); Vector3 bob = new Vector3(Mathf.Sin(bobT) * 0.0055f, -Mathf.Abs(Mathf.Cos(bobT)) * 0.0055f, 0f) * bobW; rollW = Mathf.Lerp(rollW, Mathf.Clamp(-go.x * 0.35f, -1.6f, 1.6f) + Lean * 9f, 1f - Mathf.Exp(-9f * dt));
        Quaternion rot = v * Quaternion.Euler(lag.y * free, lag.x * free, rollW * free); Vector3 pos = E + v * ((HipOf(GunId) + bob + Vector3.down * LandDip * 0.05f) * s) - rot * GunGrip;
        if (a > 0f) { Vector3 sight = E + v * new Vector3(0f, 0f, p.arms.SightEye) - rot * p.arms.Sight; pos = Vector3.Lerp(pos, sight, a); }
        if (GunUnder != 0) TubePose(E, v, a, s, ref pos, ref rot);
        // a sprint: across the chest, swinging with the steps
        eyesRun = Mathf.MoveTowards(eyesRun, EyesRun && ReloadT < 0f && drawT >= 1f && IceT < 0f && TubeT < 0f && StabT < 0f ? 1f : 0f, dt / (EyesRun ? 0.22f : 0.15f)); if (eyesRun > 0f)
        {
            float k = Ease(eyesRun) * (1f - r) * free; Quaternion q = v * Quaternion.Euler(TwoHanded ? RunTurn : RunTurnP) * Quaternion.Euler(0f, 0f, Mathf.Sin(bobT) * 2f); Vector3 at = E + v * ((TwoHanded ? RunAt : RunAtP) + (GunId == "p90" ? new Vector3(0.02f, 0.01f, 0.09f) : Vector3.zero) + bob * 2.2f) * s - q * hr.p; pos = Vector3.Lerp(pos, at, k); rot = Quaternion.Slerp(rot, q, k);
        }
        if (r > 0f)
        {   // worked on in front of his eyes, wherever he looks
            anchorR = E + flat * (TwoHanded ? new Vector3(0.180f, -0.250f, -0.210f) : new Vector3(0.207f, -0.216f, -0.161f)) * s; anchorL = E + flat * new Vector3(-0.146f, -0.253f, -0.124f) * s; ReloadPose(s, out var rp, out var rq); rp += flat * (EyesLift + Vector3.up * Higher) * s; Quaternion tip = v * Quaternion.Inverse(flat); pos = Vector3.Lerp(pos, E + tip * (rp - E), r); rot = Quaternion.Slerp(rot, tip * rq, r);
        }
        if (TossT >= 0f) { float d = S(0f, 0.16f, TossT) * (1f - S(0.40f, TossLen, TossT)); pos += v * new Vector3(0.03f, -0.05f, -0.03f) * d; rot *= Quaternion.Euler(7f * d, 5f * d, -10f * d); }
        if (drawT < 1f) { float d = 1f - Ease(drawT); pos += v * new Vector3(0.02f, -0.30f, -0.08f) * d; rot *= Quaternion.Euler(34f * d, -14f * d, 0f); }   // taken up: it rises into the picture
        // the shot: back into the shoulder; the muzzle hardly leaves the target when it is held over the sights
        float tw = Mathf.Lerp(0.50f, 0.07f, a); Vector3 pivot = pos + rot * (TwoHanded ? new Vector3(0f, 0f, GunButtZ) : GunGrip); Quaternion kq = Quaternion.AngleAxis(-twist.x * tw, rot * Vector3.right) * Quaternion.AngleAxis(twist.y * tw, rot * Vector3.up) * Quaternion.AngleAxis(twist.z * tw, rot * Vector3.forward); pos = pivot + kq * (pos - pivot) - rot * Vector3.forward * kick.z * Mathf.Lerp(1f, 0.6f, a); rot = kq * rot;
        InView = Quaternion.Inverse(v) * (pos + rot * Vector3.forward * 0.2f - E); SightInView = Quaternion.Inverse(v) * (pos + rot * p.arms.Sight - E);   // (for the tests: how still it stands)
        Gun.SetPositionAndRotation(pos, rot); Action(); cheek = clear = 0f; led = false; poleW = 0f;

        trigW = Mathf.MoveTowards(trigW, Aiming && aimW > 0.75f && ReloadT < 0f ? 1f : 0f, dt / 0.10f); Fingers(false, hr, trigW > 0f ? hTrig : null, trigW);
        if (r > 0f && ReloadT >= 0f) { Reload(hr, hl, s, pos + rot * hl.p, rot * hl.q, 1f); return; }
        if (bolting && cycleT > 0f && hBolt != null) Bolt(hr); else if (GunUnder == GunAdds.LAUNCHER) TubeHandR(hr, pos, rot, trigW); else Arm(false, pos + rot * hr.p, rot * hr.q);
        RestMag(); if (kept && kept.activeSelf && Time.time >= refillAt) kept.SetActive(false); BeltShow(false); if (TwoHanded && r > 0f) hl = Nearer(hl, pos, rot); Vector3 lp = hl.p; if (pump) lp.z += pump.localPosition.z - pumpRest.z; Vector3 tp = pos + rot * lp; Quaternion tq = rot * hl.q;
        if (TubeT >= 0f && hRound != null) { TubeLoad(hl, E, v, pos, rot, s); return; }
        if (backT < 0.24f) { backT += dt; float k = S(0f, 0.15f, backT), c = S(0.14f, 0.24f, backT); Arm(true, Vector3.Lerp(Vector3.Lerp(transform.TransformPoint(lastL), tp + rot * ForeOff, k), tp, c), Quaternion.Slerp(transform.rotation * lastLq, tq, k)); Fingers(true, Opened(hl, true), hl, c); return; }
        if (IceT >= 0f) { IceHand(hl, tp, tq); return; }
        if (TossT >= 0f) { TossHand(hl, E, v, tp, tq, s); return; }
        Arm(true, tp, tq); Fingers(true, hl, null, 0f, 1f);
    }
}
