using System;
using UnityEngine;

// Keeps the artist's gloved hands anatomical and wrapped around the gun. Runs after the clip has been sampled and the arms have been fitted.
//  1. Joint limits, measured the way a hand is measured: flexion at each joint is the angle between the bone before it and the bone after it, signed so that
//     curling toward the palm is positive. MCP -15..90, PIP 0..110, DIP 0..80 degrees; the fingertip joint may not curl much more than the middle joint
//     (DIP <= PIP + 10, it follows PIP through the tendons). Thumb joints are capped by angle (CMC 55, MCP 55, IP 80).
//  2. Contact (only when a GunSurface is bound): no joint may sit inside the metal, and the middle, ring and little fingers (both hands) and the support-hand index
//     close onto the surface until the glove just touches it, so the fingers wrap the grip instead of hovering or poking through.
// All of it works in world space from bone positions, so it does not depend on how the glTF bones are oriented.
[DefaultExecutionOrder(500)]
public class FingerLimits : MonoBehaviour
{
    class Finger { public Transform j1, j2, j3, tip; public bool thumb, wrap; }
    class Hand { public Transform wrist, point1, pink1; public Finger[] f; public float sign; public bool learned, left; }

    static readonly string[] Names = { "thumb", "point", "middle", "ring", "pink" };
    static readonly float[] Lo = { -15f, 0f, -5f }, Hi = { 90f, 110f, 80f }, ThumbMax = { 55f, 55f, 80f };
    const float Clearance = 0.007f;      // metres from a finger bone to the metal: half the glove-covered finger
    const float Step = 2f;             // degrees per contact iteration
    const int MaxIter = 60;
    readonly Hand[] hands = new Hand[2];
    GunSurface surface; Func<bool> contactOn;
    public static int ClampedLastFrame, PenetrationFixed, ContactClosed;   // diagnostics

    Transform gunSpace; readonly Vector3[] holdFwd = new Vector3[2], holdDorsal = new Vector3[2];
    public void Bind(GunSurface s, Func<bool> contact) { surface = s; contactOn = contact; }
    // the solved hold of a hand on this gun: direction from the wrist to the knuckles and the direction of the back of the hand, both in gun space (index 0 = left, 1 = right)
    public void SetHold(Transform gun, GripPose left, GripPose right)
    {
        gunSpace = gun; holdFwd[0] = left.fwd; holdDorsal[0] = left.dorsal; holdFwd[1] = right.fwd; holdDorsal[1] = right.dorsal;
    }

    void Awake()
    {
        hands[0] = Build("L_"); hands[1] = Build("R_");
        foreach (var h in hands) if (h != null) h.left = h.wrist.name.StartsWith("L_");
    }

    Hand Build(string side)
    {
        var h = new Hand { wrist = Find(side + "wrist"), point1 = Find(side + "point1"), pink1 = Find(side + "pink1") };
        if (h.wrist == null || h.point1 == null || h.pink1 == null) return null;
        h.f = new Finger[Names.Length];
        for (int i = 0; i < Names.Length; i++)
        {
            var f = new Finger { j1 = Find(side + Names[i] + "1"), j2 = Find(side + Names[i] + "2"), j3 = Find(side + Names[i] + "3"), thumb = Names[i] == "thumb" };
            if (f.j1 == null || f.j2 == null || f.j3 == null) return null;
            f.tip = f.j3.childCount > 0 ? f.j3.GetChild(0) : null;
            // the strong hand's index sits outside the trigger guard and the thumbs rest on the gun: they are kept out of the metal but not wrapped
            f.wrap = !f.thumb && !(Names[i] == "point" && side == "R_");
            h.f[i] = f;
        }
        return h;
    }
    Transform Find(string prefix) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith(prefix)) return t; return null; }

    // ---- geometry helpers ----
    static Transform Joint(Finger f, int k) { return k == 0 ? f.j1 : k == 1 ? f.j2 : f.j3; }
    // bone before the joint and the bone after it, as world vectors
    static void Segs(Hand h, Finger f, int k, out Vector3 a, out Vector3 b)
    {
        Vector3 p0 = h.wrist.position, p1 = f.j1.position, p2 = f.j2.position, p3 = f.j3.position, p4 = f.tip != null ? f.tip.position : p3 + (p3 - p2);
        if (k == 0) { a = p1 - p0; b = p2 - p1; } else if (k == 1) { a = p2 - p1; b = p3 - p2; } else { a = p3 - p2; b = p4 - p3; }
    }
    static Vector3 Flex(Vector3 lateral, Vector3 a)
    {
        Vector3 ax = lateral - a.normalized * Vector3.Dot(lateral, a.normalized); return ax.sqrMagnitude < 1e-10f ? Vector3.zero : ax.normalized;
    }
    // signed flexion (degrees, toward the palm positive) of joint k
    float Flexion(Hand h, Finger f, int k, Vector3 lateral)
    {
        Segs(h, f, k, out var a, out var b); var ax = Flex(lateral, a); if (ax == Vector3.zero) return 0f;
        return h.sign * Vector3.SignedAngle(a, b, ax);
    }
    // change the flexion of joint k by delta degrees by turning that bone about the knuckle axis
    void Bend(Hand h, Finger f, int k, float delta, Vector3 lateral)
    {
        Segs(h, f, k, out var a, out var b); var ax = Flex(lateral, a); if (ax == Vector3.zero) return;
        var j = Joint(f, k); j.rotation = Quaternion.AngleAxis(h.sign * delta, ax) * j.rotation;
    }

    void LearnSign(Hand h, Vector3 lateral)
    {
        // the clip is a gripping hand, so the direction the finger joints mostly turn in is "toward the palm"
        float sum = 0f;
        for (int i = 1; i < h.f.Length; i++) for (int k = 0; k < 3; k++)
        {
            Segs(h, h.f[i], k, out var a, out var b); var ax = Flex(lateral, a); if (ax != Vector3.zero) sum += Vector3.SignedAngle(a, b, ax);
        }
        if (Mathf.Abs(sum) > 150f) { h.sign = sum > 0f ? 1f : -1f; h.learned = true; }
        else if (h.sign == 0f) h.sign = sum >= 0f ? 1f : -1f;
    }

    void LateUpdate()
    {
        int clamped = 0; PenetrationFixed = 0; ContactClosed = 0;
        foreach (var h in hands)
        {
            if (h == null) continue;
            Vector3 lateral = (h.pink1.position - h.point1.position).normalized;
            bool on = surface != null && (contactOn == null || contactOn()) && surface.Near(h.wrist.position, 0.15f);
            if (on && gunSpace != null) Orient(h, h.left ? 0 : 1);
            lateral = (h.pink1.position - h.point1.position).normalized;
            if (!h.learned) LearnSign(h, lateral);
            foreach (var f in h.f) clamped += Limit(h, f, lateral);
            if (on)
                foreach (var f in h.f) { Contact(h, f, lateral); if (!f.thumb) Couple(h, f, lateral); }
        }
        ClampedLastFrame = clamped;
    }

    // turns the hand about the wrist so its palm faces the gun the way the solved hold has it (the wrist bends at most 80 degrees away from the forearm)
    void Orient(Hand h, int side)
    {
        Vector3 jm = Vector3.zero, tm = Vector3.zero; int n = 0;
        for (int i = 1; i < h.f.Length; i++) { var f = h.f[i]; jm += f.j1.position; tm += f.tip != null ? f.tip.position : f.j3.position; n++; }
        jm /= n; tm /= n;
        Vector3 f0 = (jm - h.wrist.position).normalized; Vector3 palm = tm - jm; palm -= f0 * Vector3.Dot(palm, f0);
        if (palm.magnitude < 0.01f) return;   // the hand is open: there is no curl to tell which side is the palm
        Vector3 d0 = -palm.normalized;
        Vector3 f1 = gunSpace.TransformDirection(holdFwd[side]).normalized, d1 = gunSpace.TransformDirection(holdDorsal[side]).normalized;
        Quaternion R = Quaternion.LookRotation(f1, d1) * Quaternion.Inverse(Quaternion.LookRotation(f0, d0));
        Vector3 fore = h.wrist.parent != null ? (h.wrist.position - h.wrist.parent.position).normalized : f0;
        Quaternion use = Quaternion.identity;
        for (float t = 1f; t >= 0f; t -= 0.1f) { var q = Quaternion.Slerp(Quaternion.identity, R, t); if (Vector3.Angle(fore, q * f0) <= 80f) { use = q; break; } }
        h.wrist.rotation = use * h.wrist.rotation;
    }

    int Limit(Hand h, Finger f, Vector3 lateral)
    {
        int n = 0;
        if (f.thumb)
        {
            for (int k = 0; k < 3; k++)
            {
                Segs(h, f, k, out var a, out var b); float ang = Vector3.Angle(a, b);
                if (ang > ThumbMax[k]) { Joint(f, k).rotation = Quaternion.AngleAxis(-(ang - ThumbMax[k]), Vector3.Cross(a, b).normalized) * Joint(f, k).rotation; n++; }
            }
            return n;
        }
        float pip = 0f;
        for (int k = 0; k < 3; k++)
        {
            float fl = Flexion(h, f, k, lateral), hi = Hi[k];
            if (k == 2) hi = Mathf.Min(hi, pip + 10f);   // DIP follows PIP
            float to = Mathf.Clamp(fl, Lo[k], hi);
            if (Mathf.Abs(to - fl) > 0.05f) { Bend(h, f, k, to - fl, lateral); n++; fl = to; }
            if (k == 1) pip = fl;
        }
        return n;
    }

    // the fingertip joint may not curl more than the middle joint plus 10 degrees
    void Couple(Hand h, Finger f, Vector3 lateral)
    {
        float pip = Flexion(h, f, 1, lateral), dip = Flexion(h, f, 2, lateral);
        if (dip > pip + 10f) Bend(h, f, 2, pip + 10f - dip, lateral);
    }

    // smallest distance from any sampled point of the finger to the metal (world metres); points: PIP joint, middle of the middle bone, DIP joint, middle of the tip bone, tip
    float Clear(Finger f, out int worst)
    {
        Vector3 p2 = f.j2.position, p3 = f.j3.position, p4 = f.tip != null ? f.tip.position : p3 + (p3 - p2);
        float min = 1f; worst = -1;
        for (int i = 0; i < 5; i++)
        {
            Vector3 p = i == 0 ? p2 : i == 1 ? (p2 + p3) * 0.5f : i == 2 ? p3 : i == 3 ? (p3 + p4) * 0.5f : p4;
            if (surface.Signed(p, out float d) && d < min) { min = d; worst = i; }
        }
        return min;
    }

    bool WorstPoint(Finger f, out int worst, out Vector3 point, out float dist, out Vector3 normal)
    {
        Vector3 p2 = f.j2.position, p3 = f.j3.position, p4 = f.tip != null ? f.tip.position : p3 + (p3 - p2);
        dist = 1f; worst = -1; point = p4; normal = Vector3.up;
        for (int i = 0; i < 5; i++)
        {
            Vector3 p = i == 0 ? p2 : i == 1 ? (p2 + p3) * 0.5f : i == 2 ? p3 : i == 3 ? (p3 + p4) * 0.5f : p4;
            if (surface.Signed(p, out float d, out Vector3 nn) && d < dist) { dist = d; worst = i; point = p; normal = nn; }
        }
        return worst >= 0;
    }

    void Contact(Hand h, Finger f, Vector3 lateral)
    {
        if (f.thumb)
        {   // the thumb has no single bending axis, so it is turned about the joint that carries the worst point, straight away from the metal
            for (int it = 0; it < MaxIter; it++)
            {
                if (!WorstPoint(f, out int w, out Vector3 p, out float c, out Vector3 n) || c >= Clearance - 0.0005f) break;
                int k = w >= 3 ? 2 : w >= 1 ? 1 : 0; if (it >= 20 && k > 0) k--;   // if the distal joint cannot clear it, the joint before it takes over
                var j = Joint(f, k); Vector3 r = p - j.position; Vector3 axis = Vector3.Cross(r, n);
                if (axis.sqrMagnitude < 1e-12f) break;
                j.rotation = Quaternion.AngleAxis(Step, axis.normalized) * j.rotation; PenetrationFixed++;
            }
            return;
        }
        for (int it = 0; it < MaxIter; it++)
        {
            float c = Clear(f, out int w);
            if (w >= 0 && c < Clearance - 0.0005f)
            {   // inside or too close: open the finger at the most distal joint that can still open (DIP, then PIP, then MCP)
                int k = w >= 3 ? 2 : w >= 1 ? 1 : 0; bool done = false;
                for (; k >= 0 && !done; k--) { float fl = Flexion(h, f, k, lateral); if (fl > Lo[k] + Step) { Bend(h, f, k, -Step, lateral); Couple(h, f, lateral); done = true; PenetrationFixed++; } }
                if (!done) break;
                continue;
            }
            if (!f.wrap) break;
            // wrapping: the fingertip is near the metal but not touching, close PIP/DIP/MCP together until the glove touches or a limit is reached
            if (w < 0 || c > Clearance + 0.045f) break;
            if (c <= Clearance + 0.0015f) break;
            float mcp = Flexion(h, f, 0, lateral), pip = Flexion(h, f, 1, lateral), dip = Flexion(h, f, 2, lateral);
            bool moved = false;
            if (pip < Hi[1] - Step && pip < 95f) { Bend(h, f, 1, Step, lateral); moved = true; }
            if (dip < Mathf.Min(Hi[2], pip + 10f) - Step * 0.7f) { Bend(h, f, 2, Step * 0.7f, lateral); moved = true; }
            if (mcp < Hi[0] - Step && c > Clearance + 0.008f) { Bend(h, f, 0, Step * 0.5f, lateral); moved = true; }
            if (!moved) break;
            if (Clear(f, out _) < Clearance - 0.0005f)
            {   // overshot into the metal: back that step out and stop
                Bend(h, f, 1, -Step, lateral); Bend(h, f, 2, -Step * 0.7f, lateral); break;
            }
            ContactClosed++;
        }
    }
}
