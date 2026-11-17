using System.Collections.Generic;
using UnityEngine;

// Arm-vs-body rule (Rule 3) and the arm-posture numbers for the HoldScan report.
// The game has no player body mesh (first person), so a proxy of an adult male (1.75 m, eye 1.65 m above the feet) is built from elliptical cylinders in the player's yaw frame,
// eye-relative. Anthropometry (ANSUR II / Dreyfuss): chest breadth ~0.32 m, chest depth ~0.24 m, bi-acromial 0.39 m, hip breadth ~0.36 m; the sagittal body axis sits ~0.09 m behind the eye.
// Tested: every vertex of both glove/arm meshes, plus the upper arm (analytic capsule shoulder-elbow, the mesh does not cover it), against the proxy and against the camera near plane.
public partial class OwnHands
{
    struct BodyPart { public string name; public float cx, cz, a, b, y0, y1; public BodyPart(string n, float cx, float cz, float a, float b, float y0, float y1) { name = n; this.cx = cx; this.cz = cz; this.a = a; this.b = b; this.y0 = y0; this.y1 = y1; } }
    // eye-relative (x right, y up, z forward), yaw frame of the player
    public static float BodyEyeBack = 0.09f;
    static BodyPart[] bodyPartsCache; static float bodyPartsZ = float.NaN;   // built once: this is asked for dozens of times a frame by the elbow search
    static BodyPart[] BodyParts()
    {
        float z = -BodyEyeBack; if (bodyPartsCache != null && bodyPartsZ == z) return bodyPartsCache; bodyPartsZ = z;
        return bodyPartsCache = new[]
        {
            new BodyPart("head", 0f, z, 0.075f, 0.095f, -0.14f, 0.10f),
            new BodyPart("neck", 0f, z, 0.058f, 0.060f, -0.26f, -0.12f),
            new BodyPart("shoulder girdle", 0f, z, 0.150f, 0.085f, -0.30f, -0.17f),
            new BodyPart("chest", 0f, z, 0.150f, 0.120f, -0.52f, -0.28f),
            new BodyPart("abdomen", 0f, z, 0.145f, 0.115f, -0.66f, -0.50f),
            new BodyPart("pelvis", 0f, z + 0.005f, 0.180f, 0.110f, -0.88f, -0.64f),
            new BodyPart("belt", 0f, z + 0.005f, 0.190f, 0.125f, -0.72f, -0.64f),
            new BodyPart("left leg", -0.095f, z + 0.01f, 0.085f, 0.095f, -1.70f, -0.86f),
            new BodyPart("right leg", 0.095f, z + 0.01f, 0.085f, 0.095f, -1.70f, -0.86f),
        };
    }
    static float PartDist(BodyPart p, Vector3 q)
    {
        float dx = q.x - p.cx + 0.03f, dz = q.z - p.cz, rn = Mathf.Sqrt(dx * dx / (p.a * p.a) + dz * dz / (p.b * p.b)); float dxy;
        if (rn < 1e-4f) dxy = -Mathf.Min(p.a, p.b);
        else { float gx = dx / (p.a * p.a * rn), gz = dz / (p.b * p.b * rn); dxy = (rn - 1f) / Mathf.Sqrt(gx * gx + gz * gz); }
        float dy = Mathf.Max(p.y0 - q.y, q.y - p.y1);
        if (dxy <= 0f && dy <= 0f) return Mathf.Max(dxy, dy);
        return Mathf.Sqrt(Mathf.Max(dxy, 0f) * Mathf.Max(dxy, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
    }
    // signed distance (negative = inside) of an eye-relative point to the body proxy, and the part that is nearest
    static float BodyDist(BodyPart[] parts, Vector3 q, out string part)
    {
        float best = 1f; part = "";
        for (int i = 0; i < parts.Length; i++) { float d = PartDist(parts[i], q); if (d < best) { best = d; part = parts[i].name; } }
        return best;
    }
    // Stance: right-handed rifle stance, chest turned ~25 degrees to the right (right shoulder back, support shoulder forward), as in the Army firing photos. The proxy and the shoulder joints turn about the body axis.
    public static float StanceYaw = 25f; static readonly Vector3 BodyC = new Vector3(-0.03f, 0f, -0.09f);
    public static Vector3 StanceShoulder(float side) { var r = Quaternion.Euler(0f, StanceYaw, 0f) * new Vector3(side * 0.19f, 0f, 0f); return new Vector3(BodyC.x + r.x, -0.21f, BodyC.z + r.z); }
    Vector3 Rel(Vector3 world) { Vector3 q0 = Quaternion.Inverse(BodyFrame0()) * (world - cam.transform.position); return BodyC + Quaternion.Euler(0f, -StanceYaw, 0f) * (q0 - BodyC); }
    Vector3 BodyForward() { return BodyFrame0() * Vector3.forward; }
    Vector3 RelDir(Vector3 d) { return Quaternion.Euler(0f, -StanceYaw, 0f) * (Quaternion.Inverse(BodyFrame0()) * d); }
    Quaternion BodyFrame0() { return cam.transform.parent != null ? Quaternion.Euler(0f, cam.transform.parent.eulerAngles.y, 0f) : Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f); }
    Quaternion BodyFrame() { return cam.transform.parent != null ? Quaternion.Euler(0f, cam.transform.parent.eulerAngles.y, 0f) : Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f); }

    // worst body penetration of a hand (all vertices and the upper-arm capsule), in metres (positive = depth), and where
    public float BodyPenetration(bool right, out string what)
    {
        var h = right ? hR : hL; var parts = BodyParts(); Quaternion fr = Quaternion.Inverse(BodyFrame()); Vector3 o = cam.transform.position; what = "";
        UpdateM(h); float worst = 0f; int n = h.skin.fb.Length / 4;
        for (int i = 0; i < n; i++) { Vector3 q = Rel(VW(h, i)); float d = BodyDist(parts, q, out string pn); if (-d > worst) { worst = -d; what = "glove/forearm vertex " + i + " in " + pn + " at eye-space " + q.ToString("F3"); } }
        float pc = UpperArmPenetration(h, parts, fr, o, out string w2); if (pc > worst) { worst = pc; what = w2; }
        return worst;
    }
    const float UpperArmR = 0.045f;
    float UpperArmPenetration(Hand h, BodyPart[] parts, Quaternion fr, Vector3 o, out string what)
    {
        what = ""; float worst = 0f; Vector3 S = h.uA.position, E = h.fA.position;
        for (int k = 0; k <= 12; k++)
        {
            float t = k / 12f; if (t < 0.25f) continue;   // the first quarter is the shoulder joint itself, which sits in the shoulder girdle
            Vector3 q = Rel(Vector3.Lerp(S, E, t)); float d = BodyDist(parts, q, out string pn); float pen = UpperArmR - d;   // the arm's surface is UpperArmR from its axis: inside when the axis is closer than that
            if (pen > worst) { worst = pen; what = "upper arm t=" + t.ToString("F2") + " in " + pn + " at eye-space " + q.ToString("F3"); }
        }
        return worst;
    }

    // Elbow placement: the elbow is swung round the shoulder-wrist line (the wrist, and so every contact, stays where it is) to the angle with the lowest cost:
    // wrist flexion/deviation beyond the comfortable range, upper arm raised sideways beyond 30 degrees (elbows down and in), and the arm inside the body proxy. Smoothed so it never snaps.
    public static bool AutoElbowOn = true; public static float AutoElbowRate = 300f, WristTotWant = 35f;
    static readonly float[] UaT = { 0.3f, 0.5f, 0.75f, 1f }, FaT = { 0.2f, 0.45f, 0.7f };
    // how deep the arm (upper arm S-E, forearm E-wrist) is inside the torso, metres (0 = clear)
    // soft: with clearance (keeps the sleeve off the vest); hard: the arm itself inside the torso (upper arm from its middle down, the top joins the shoulder)
    float ArmBodyPen(BodyPart[] parts, Vector3 S, Vector3 E, Vector3 wrist, out float hard)
    {
        float pen = 0f; hard = 0f;
        for (int i = 0; i < UaT.Length; i++) { float d = BodyDist(parts, Rel(Vector3.Lerp(S, E, UaT[i])), out _); pen = Mathf.Max(pen, UpperArmR + 0.025f - d); if (i > 0) hard = Mathf.Max(hard, UpperArmR - 0.008f - d); }   // +25 mm: the deltoid end of the sleeve is wider than the capsule
        for (int i = 0; i < FaT.Length; i++) { float d = BodyDist(parts, Rel(Vector3.Lerp(E, wrist, FaT[i])), out _); pen = Mathf.Max(pen, 0.04f - d); hard = Mathf.Max(hard, 0.032f - 0.012f * FaT[i] - d);   /* the forearm thins toward the wrist */ }
        return Mathf.Max(0f, pen);
    }
    float ArmBodyPen(Hand h, Vector3 wrist) { if (cam == null) return 0f; ArmBodyPen(BodyParts(), h.uA.position, h.fA.position, wrist, out float hard); return Mathf.Max(0f, hard); }
    public static float ElbowOutW = 8f;
    // Sideways lean of the upper arm (degrees): the angle between the arm and the fore-aft vertical plane through the shoulder. It used to be the angle of the arm's front-view projection from straight down,
    // which is meaningless once the arm is raised forward (reaching up to the charging handle: 88 degrees from down, elbow 2 cm outside the shoulder, yet "74 degrees sideways"). For an arm that hangs down
    // and swings out the two measures are the same.
    static float AbdDeg(Vector3 ua) { return ua.sqrMagnitude < 1e-10f ? 0f : Mathf.Asin(Mathf.Clamp(Mathf.Abs(ua.normalized.x), 0f, 1f)) * Mathf.Rad2Deg; }
    void AutoElbow(Hand h, float side, Vector3 shoulderCam, Vector3 wrist, Vector3 fwd, Vector3 dor)
    {
        if (!AutoElbowOn || cam == null) { h.autoRoll = 0f; return; }
        var parts = BodyParts(); Quaternion fr = Quaternion.Inverse(BodyFrame()); Vector3 o = cam.transform.position;
        Vector3 dorN = dor.normalized, fwdN = fwd.normalized, handLat = Vector3.Cross(dorN, fwdN).normalized;
        float best = 1e9f, bestA = h.autoRoll; float keep = h.autoRoll;
        for (int a = -90; a <= 150; a += 10)
        {
            h.autoRoll = a; PlaceHand(h, side, shoulderCam, wrist, fwd, dor);
            Vector3 S = h.uA.position, E = h.fA.position;
            Vector3 fa = (wrist - E).normalized, ua = RelDir(E - S);
            float flex = Mathf.Asin(Mathf.Clamp(Vector3.Dot(fa, dorN), -1f, 1f)) * Mathf.Rad2Deg, dev = Mathf.Asin(Mathf.Clamp(Vector3.Dot(fa, handLat), -1f, 1f)) * Mathf.Rad2Deg;
            float abd = AbdDeg(ua);
            float tot = Vector3.Angle(fa, fwdN); float cost = 2f * Mathf.Max(0f, tot - WristTotWant) + 0.3f * tot + 1.5f * Mathf.Max(0f, abd - 30f) + ElbowOutW * Mathf.Max(0f, abd - 35f) + 0.1f * Mathf.Abs(a);   /* the steep part from 35 degrees: the elbow sat at 40-42 degrees out at the pouch and in the sprint carry, just over the limit of Rule 6 */
            float pen = ArmBodyPen(parts, S, E, wrist, out float hardPen);
            cost += 3000f * Mathf.Max(0f, pen) + 400000f * Mathf.Max(0f, hardPen);   /* the hard term is new: with only the soft one a 45 degree wrist saving could then buy 5 cm of elbow inside the chest (seen in the reload at the pouch) */
            if (cost < best) { best = cost; bestA = a; }
        }
        h.autoRoll = Mathf.MoveTowards(keep, bestA, AutoElbowRate * Time.deltaTime);
        PlaceHand(h, side, shoulderCam, wrist, fwd, dor);
        if (h.roll != 0f && h.autoRoll != keep && solved && testSurfs.Count > 0 && ArmScore(h) > 0.0006f) { h.autoRoll = keep; PlaceHand(h, side, shoulderCam, wrist, fwd, dor); }
        // the eased elbow lags a fast hand (back from the magazine in 0.3 s): the arm then cut 3-4 cm through the chest for a few frames. If the eased arm is in the body, it goes on toward the solved
        // angle in 5 degree steps, only as far as it takes to be out.
        for (int k = 0; k < 48 && h.autoRoll != bestA; k++)
        {
            ArmBodyPen(parts, h.uA.position, h.fA.position, wrist, out float hp); if (hp <= 0f) break;
            h.autoRoll = Mathf.MoveTowards(h.autoRoll, bestA, 5f); PlaceHand(h, side, shoulderCam, wrist, fwd, dor);
        }
    }

    List<GunSurface> waistGear;
    List<GunSurface> FindWaistGear()
    {
        if (waistGear != null) return waistGear;
        waistGear = new List<GunSurface>();
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>())
        {
            if (t.parent != null || !t.name.ToLowerInvariant().StartsWith("waist")) continue;
            var mf = t.GetComponentsInChildren<MeshFilter>(); if (mf.Length > 0) waistGear.Add(new GunSurface(t, mf));
        }
        return waistGear;
    }

    public static float WristTotalMax = 55f;
    const float ArmBodyTol = 0.0005f;   // 0.5 mm: the proxy distance is a first-order approximation
    public string ArmBodyReport()
    {
        var sb = new System.Text.StringBuilder(); var parts = BodyParts(); Quaternion fr = Quaternion.Inverse(BodyFrame()); Vector3 o = cam.transform.position;
        float near = cam.nearClipPlane; float tanY = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tanX = tanY * cam.aspect;
        var gear = FindWaistGear(); bool pass = true, wristPass = true, tuckPass = true;
        sb.AppendLine("ARM vs BODY (proxy: adult male, eye 1.65 m, sagittal axis " + (BodyEyeBack * 100f).ToString("F0") + " cm behind the eye; waist gear meshes in the scene: " + gear.Count + (gear.Count == 0 ? " (none modelled; belt band only)" : "") + "; camera near plane " + (near * 1000f).ToString("F0") + " mm)");
        foreach (var hh in new[] { hR, hL })
        {
            bool right = hh == hR; UpdateM(hh); int n = hh.skin.fb.Length / 4;
            float[] worst = new float[7]; string[] where = new string[7]; int[] cnt = new int[7]; float zMin = 9f; int vNear = 0, vBehind = 0; string nearAt = "";
            foreach (var g in gear) g.CacheMatrix();
            var gl = hh.skin.byGroup; var grp = new int[n]; for (int g = 0; g < 7; g++) foreach (int i in gl[g]) grp[i] = g;
            for (int i = 0; i < n; i++)
            {
                Vector3 w = VW(hh, i); Vector3 q = Rel(w); int g = grp[i];
                bool cap = g == 6 && (w - hh.uA.position).magnitude < 0.11f;   // the top of the upper arm is the shoulder joint itself
                string pn = ""; float d = 1f; if (!cap) d = BodyDist(parts, q, out pn);
                foreach (var gs in gear) if (gs.SignedNear(w, out float dg) && dg < d) { d = dg; pn = "waist gear"; }
                if (-d > ArmBodyTol) { cnt[g]++; }
                if (-d > worst[g]) { worst[g] = -d; where[g] = pn + " at eye-space " + q.ToString("F3"); }
                Vector3 c = cam.transform.InverseTransformPoint(w); if (c.z < zMin) zMin = c.z;
                if (c.z < near) { if (c.z <= 0f) vBehind++; else if (Mathf.Abs(c.x) <= c.z * tanX + 0.0001f && Mathf.Abs(c.y) <= c.z * tanY + 0.0001f) { vNear++; nearAt = c.ToString("F3"); } }
            }
            sb.AppendLine((right ? "RIGHT" : "LEFT") + " arm/hand vs body:");
            for (int g = 0; g < 7; g++)
            {
                bool bad = worst[g] > ArmBodyTol; if (bad) pass = false;
                sb.AppendLine("  " + GroupNames[g].PadRight(7) + " deepest " + (worst[g] * 1000f).ToString("F1").PadLeft(6) + " mm inside body  (" + cnt[g] + " verts over tol)" + (bad ? "   PENETRATES " + where[g] : ""));
            }
            string pa; float pu = UpperArmPenetration(hh, parts, fr, o, out pa); bool bu = pu > ArmBodyTol; if (bu) pass = false;
            sb.AppendLine("  upper-arm capsule (r " + (UpperArmR * 1000f).ToString("F0") + " mm, shoulder joint excluded) deepest " + (pu * 1000f).ToString("F1") + " mm" + (bu ? "   PENETRATES " + pa : ""));
            bool nb = vNear > 0 || vBehind > 0; float pen = Mathf.Max(0f, near - zMin);
            if (vNear > 0) pass = false;
            sb.AppendLine("  camera near plane: nearest mesh point z " + (zMin * 1000f).ToString("F0") + " mm; " + vNear + " verts inside the view cone closer than the near plane (clipped, deepest " + (pen * 1000f).ToString("F1") + " mm)" + (vNear > 0 ? " at cam-space " + nearAt : "") + "; " + vBehind + " verts at or behind the eye plane (outside the frustum, not drawn)" + (nb && vNear == 0 ? "" : ""));
            // posture
            Vector3 S = hh.uA.position, E = hh.fA.position, W = hh.palm.position - hh.palm.forward * 0.05f;
            Vector3 ua = RelDir(E - S), fa = RelDir(W - E), up = Vector3.up;
            float uaDown = Vector3.Angle(ua, Vector3.down);
            Vector3 uaH = new Vector3(ua.x, 0f, ua.z); float uaAbd = AbdDeg(ua);   // abduction: how far the upper arm leans out of the fore-aft plane
            Vector3 gunFwd = RelDir(basePiv.forward);
            float elb = Vector3.Angle(S - E, W - E);
            Vector3 handF = RelDir(hh.palm.forward), handUp = RelDir(hh.palm.up);
            // wrist: angle between forearm and hand axis, split into flexion (about the hand's lateral axis) and deviation
            Vector3 faN = fa.normalized; float wristTot = Vector3.Angle(faN, handF);
            Vector3 handRight = Vector3.Cross(handUp, handF).normalized;   // lateral axis of the hand
            float flex = Mathf.Asin(Mathf.Clamp(Vector3.Dot(faN, handUp), -1f, 1f)) * Mathf.Rad2Deg;   // + : forearm rises toward the back of the hand = hand flexed toward the palm
            float dev = Mathf.Asin(Mathf.Clamp(Vector3.Dot(faN, handRight), -1f, 1f)) * Mathf.Rad2Deg;
            Vector3 sideTorso = new Vector3(right ? 1f : -1f, 0f, 0f);
            float elbowOut = (E - o).magnitude > 0 ? (Rel(E)).x * (right ? 1f : -1f) : 0f;
            sb.AppendLine("  POSTURE: shoulder (eye-space) " + (Rel(S)).ToString("F3") + "  elbow " + (Rel(E)).ToString("F3") + "  wrist " + (Rel(W)).ToString("F3"));
            sb.AppendLine("    upper arm: " + uaDown.ToString("F0") + " deg from straight down, " + uaAbd.ToString("F0") + " deg of it sideways (abduction; shooting stance wants elbows down and in: < 35 deg), elbow bend " + elb.ToString("F0") + " deg, elbow " + (elbowOut * 100f).ToString("F0") + " cm out from the body axis");
            sb.AppendLine("    forearm vs rifle barrel direction " + Vector3.Angle(fa, gunFwd).ToString("F0") + " deg; wrist: total " + wristTot.ToString("F0") + " deg (flexion/extension " + flex.ToString("F0") + ", deviation " + dev.ToString("F0") + ")");
            bool wOk = wristTot <= WristTotalMax, eOk = uaAbd <= 40f;
            if (!wOk) wristPass = false; if (!eOk) tuckPass = false;
            sb.AppendLine("    WRIST LIMIT (total bend forearm-to-hand axis <= " + WristTotalMax.ToString("F0") + " deg, comfortable <= 40; the forearm can pronate so the bend sits in the flexion/extension plane, anatomical range flex 75 / ext 65 / radial 20 / ulnar 35): " + (wOk ? "PASS" : "FAIL") + "   ELBOW TUCK (upper arm sideways <= 40 deg): " + (eOk ? "PASS" : "FAIL"));
        }
        sb.AppendLine("RULE 3 (no arm or hand inside the body or past the camera near plane): " + (pass ? "PASS" : "FAIL"));
        sb.AppendLine("RULE 5 (wrist angle within limits, both hands): " + (wristPass ? "PASS" : "FAIL") + "    RULE 6 (elbows down and in, both arms): " + (tuckPass ? "PASS" : "FAIL"));
        return sb.ToString();
    }
}
