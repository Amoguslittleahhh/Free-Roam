using UnityEngine;

// The SAR-21's add-ons in the hands, seen through his own eyes: the launcher below the barrel (the firing hand goes over to its trigger, the whole rifle is raised to the elevation of the range, a new round is put in)
// and the thrust with the bayonet. Hands use holds fitted on the real shapes, like all others (_work/addons/fitgl.py: sar21gl, sar21glf, gren40, sar21pr.rack).
public partial class Human
{
    [System.NonSerialized] public int GunUnder; [System.NonSerialized] public bool GunRail; [System.NonSerialized] public float TubeT = -1f, StabT = -1f; public const float TubeLen = 3.35f, StabLen = 0.62f, StabHit = 0.15f;
    HandHold hTubeR, hTubeT, hRound; string tubeBody; float tubeW, tubeLift, tubeKick; Transform tubeGun, tubeBarrel, tubeArm, tubeTrigger, tubeRound; bool tubeCase, tubeShut; public float TubeWeight => tubeW;
    string HoldId => GunUnder == GunAdds.LAUNCHER ? "sar21gl" : GunId;   // where the support hand goes
    bool TubeOn => IsPlayer && Player.I && Player.I.arms.Cur != null && Player.I.arms.Cur.tube;

    public bool Stab() { if (StabT >= 0f || TubeT >= 0f || ReloadT >= 0f || TossT >= 0f || GunUnder != GunAdds.BAYONET || Dead || drawT < 1f) return false; StabT = 0f; return true; }
    public void KickTube(float soft)
    {   // the push of 0.23 kg leaving at 76 m/s (17.5 Ns) is three times that of a rifle round, low under the barrel
        const float W = 22f / 0.46f; kickV.z += 0.013f * Mathf.Sqrt(3f * soft) * W; twistV.x += 1.9f * soft * W; twistV.z += Random.Range(-1f, 1f) * W * 0.6f; tubeKick = 1f;
    }

    void TubeStep(float dt)
    {
        if (tubeBody != bodyName) { tubeBody = bodyName; hTubeR = GripHolds.Get(bodyName, "sar21glf", false); hTubeT = GripHolds.Get(bodyName, "sar21glf.trg", false); hRound = GripHolds.Get(bodyName, "gren40", true); }
        if (tubeGun != Gun) { tubeGun = Gun; tubeBarrel = tubeArm = tubeTrigger = null; if (tubeRound) Destroy(tubeRound.gameObject); TubeT = StabT = -1f; var t = Gun ? Gun.Find("sar21_m203") : null; if (t) { tubeBarrel = t.Find("glbarrel"); tubeArm = t.Find("glsight"); tubeTrigger = t.Find("gltrig"); } tubeW = 0f; }
        bool on = TubeOn; var s = on ? Player.I.arms.Cur : null; tubeW = Mathf.MoveTowards(tubeW, on ? 1f : 0f, dt / 0.34f); tubeLift = Mathf.MoveTowards(tubeLift, on ? GunAdds.Elevation(s.range) : 0f, dt * 75f); tubeKick = Mathf.MoveTowards(tubeKick, 0f, dt * 7f);
        if (StabT >= 0f) { float was = StabT; StabT += dt; if (was < StabHit && StabT >= StabHit && IsPlayer) Arena.Thrust(this); if (StabT >= StabLen) StabT = -1f; }
        if (TubeT >= 0f) { TubeT += dt; if (TubeT >= TubeLen) { TubeT = -1f; tubeCase = tubeShut = false; } }
        if (tubeBarrel) tubeBarrel.localPosition = new Vector3(0f, 0f, Slid); if (tubeArm) tubeArm.localRotation = Quaternion.Euler(tubeLift * Ease(tubeW), 0f, 0f); if (tubeTrigger) tubeTrigger.localRotation = Quaternion.Euler(-14f * tubeKick, 0f, 0f);
        if (TubeT < 0f && tubeRound) Destroy(tubeRound.gameObject);
    }
    const float OPEN = 0.115f; float Slid => TubeT < 0f ? 0f : OPEN * (S(0.26f, 0.48f, TubeT) - S(2.86f, 3.04f, TubeT));   // the barrel: forward to open, back to shut (that cocks it)

    // how the launcher changes the way the rifle is held. a: how far the sights are up
    void TubePose(Vector3 E, Quaternion v, float a, float s, ref Vector3 pos, ref Quaternion rot)
    {
        float w = Ease(tubeW); if (w > 0f)
        {
            Quaternion up = rot * Quaternion.Euler(-tubeLift * w, 0f, 0f); Vector3 grip = pos + rot * GunGrip; pos = grip - up * GunGrip; rot = up;
            if (a > 0f) { Quaternion level = v * Quaternion.Euler(-tubeLift, 0f, 0f); Vector3 eye = GunAdds.TubePivot + Quaternion.Euler(tubeLift, 0f, 0f) * (GunAdds.TubeSight - GunAdds.TubePivot); pos = Vector3.Lerp(pos, E + v * new Vector3(0f, 0f, 0.30f) - level * eye, a * w); rot = Quaternion.Slerp(rot, level, a * w); }
        }
        if (TubeT >= 0f)
        {   // opened in front of him: nearer, turned so that the gap behind the barrel looks up at him
            float k = S(0f, 0.30f, TubeT) * (1f - S(TubeLen - 0.34f, TubeLen, TubeT)), push = S(2.10f, 2.25f, TubeT) - S(2.25f, 2.45f, TubeT), shut = S(2.96f, 3.04f, TubeT) - S(3.04f, 3.25f, TubeT); Quaternion q = v * Quaternion.Euler(LoadTurn); Vector3 p = E + v * ((LoadAt + new Vector3(0f, 0.006f * push, 0.014f * push - 0.016f * shut)) * s) - q * new Vector3(0f, -0.0385f, 0.195f);
            pos = Vector3.Lerp(pos, p, k); rot = Quaternion.Slerp(rot, q, k);
        }
        if (StabT >= 0f)
        {   // back a little, then the whole weight behind it, and out again
            float t = StabT, back = S(0f, 0.07f, t) - S(0.07f, 0.13f, t), go = S(0.07f, StabHit + 0.02f, t) - S(0.24f, StabLen, t); pos += v * (new Vector3(-0.075f, 0.105f, 0.27f) * go + new Vector3(0.01f, 0f, -0.05f) * back) * s; Quaternion q = rot * Quaternion.Euler(-3f * go, -4f * go, 14f * go); pos += rot * GunGrip - q * GunGrip; rot = q;
        }
    }
    public static Vector3 LoadAt = new Vector3(0.030f, -0.150f, 0.46f), LoadTurn = new Vector3(-14f, -10f, -58f);

    // the firing hand between the grip and the launcher's trigger
    void TubeHandR(HandHold hr, Vector3 pos, Quaternion rot, float pull)
    {
        if (tubeW <= 0f || hTubeR == null) { Arm(false, pos + rot * hr.p, rot * hr.q); return; }
        float k = Ease(tubeW), arc = Mathf.Sin(k * Mathf.PI); Arm(false, pos + rot * (Vector3.Lerp(hr.p, hTubeR.p, k) + new Vector3(0.050f, -0.030f, 0f) * arc), rot * Quaternion.Slerp(hr.q, hTubeR.q, k));
        if (tubeW < 0.5f) Fingers(false, hr, Opened(hr, false), S(0f, 0.3f, tubeW)); else if (tubeW < 1f) Fingers(false, Opened(hTubeR, false), hTubeR, S(0.68f, 1f, tubeW)); else Fingers(false, hTubeR, hTubeT, pull);
    }

    // a new round: the barrel is pushed forward with the hand that lies on it, the empty case falls out, a round comes from the pouch, goes in from behind and below, and the barrel is pulled shut
    void TubeLoad(HandHold hl, Vector3 E, Quaternion v, Vector3 gp, Quaternion gq, float s)
    {
        float x = TubeT; Vector3 f = gq * Vector3.forward, open = gp + f * OPEN, low = E + v * (new Vector3(-0.16f, -0.56f, 0.20f) * s); Quaternion lq = v * Quaternion.Euler(-35f, 25f, 10f), nose = gq * Quaternion.Euler(-13f, 0f, 0f); const float AX = -0.0385f; var offH = new Vector3(-0.030f, -0.050f, -0.010f); var ho = Opened(hRound, true);
        Vector3 before = gp + gq * new Vector3(-0.050f, AX - 0.075f, 0.190f), under = gp + gq * new Vector3(-0.002f, AX - 0.026f, 0.200f), into = gp + gq * new Vector3(0f, AX - 0.020f, 0.222f);
        ways = 0; On(0f, gp, gq, hl); On(0.24f, gp, gq, hl); On(0.48f, open, gq, hl, 0f, true); Off(0.58f, open, gq, hl, true, ForeOff); Via(0.98f, low + lq * (hRound.p + offH), lq * hRound.q, ho, 0.05f); On(1.12f, low, lq, hRound); On(1.20f, low + v * Vector3.forward * 0.03f, lq, hRound);
        Via(1.66f, before + nose * hRound.p, nose * hRound.q, hRound, 0.03f); On(1.90f, under, nose, hRound); On(2.06f, into, nose, hRound); Via(2.18f, into + gq * new Vector3(-0.006f, -0.014f, 0.016f) + nose * hRound.p, nose * hRound.q, ho); Off(2.56f, open, gq, hl, true, ForeOff, 0.03f); On(2.72f, open, gq, hl); On(2.86f, open, gq, hl); On(3.04f, gp, gq, hl, 0f, true); On(TubeLen, gp, gq, hl); Walk(true, x, gq * Vector3.left);
        if (Cross(ref evTube1, x, 0.27f)) Synth.At(Synth.MagOut(), gp, 0.5f, 0.8f);
        if (x > 0.50f && !tubeCase) { tubeCase = true; var c = GunAdds.Part("gren40case", null); c.SetPositionAndRotation(gp + gq * new Vector3(0f, AX - 0.004f, 0.172f), gq); Casings.Drop(c, Velocity + gq * new Vector3(-0.15f, -0.9f, 0.05f)); Destroy(c.gameObject); }
        bool held = x > 1.12f && x < 2.90f; if (held && !tubeRound) { tubeRound = GunAdds.Part("gren40", Gun); } if (tubeRound)
        {
            if (x < 2.06f) { Quaternion mq = hdL.rotation * Quaternion.Inverse(hRound.q); tubeRound.SetPositionAndRotation(hdL.position - mq * hRound.p, mq); }
            else { float k = S(2.06f, 2.22f, x); Vector3 home = gp + gq * new Vector3(0f, AX, 0.139f + 0.0480f + Slid); tubeRound.SetPositionAndRotation(Vector3.Lerp(into, home, k), Quaternion.Slerp(nose, gq, S(2.06f, 2.13f, x))); }
        }
        if (Cross(ref evTube2, x, 2.20f)) { Synth.At(Synth.MagIn(), gp, 0.5f, 0.8f); Knock(-0.002f, 0.5f, 0.3f); } if (x >= 3.02f && !tubeShut) { tubeShut = true; Synth.At(Synth.Rack(), gp, 0.55f, 0.85f); Knock(0.006f, 1.2f, -1f); Player.I.arms.TubeLoaded(); }
    }
    float evTube1, evTube2;
}
