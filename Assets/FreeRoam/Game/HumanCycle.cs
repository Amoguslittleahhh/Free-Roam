using UnityEngine;

// A body on two wheels: in the saddle with both hands round the grips and the balls of the feet on the pedals, on a scooter's deck, or astride a motorcycle; leaning with the machine and into its work, one foot on the ground when it stands,
// the eyes on where it goes. Getting on and off is the same pose, reached step by step from beside the machine. Every joint is placed from the machine's own measurements (CycleKit), so it fits whoever rides.
public partial class Human
{
    [System.NonSerialized] public Cycle Bike;   // what this person rides
    float headTurn, trunkNow, legLen; HandHold barL, barR; bool barRead; Renderer helmet;

    float LegLen { get { if (legLen <= 0f) legLen = Vector3.Distance(thL.position, shnL.position) + Vector3.Distance(shnL.position, ftL.position); return legLen; } }
    float Sole => feet != null ? -feet[0].ball.y : 0.09f * H / 1.75f;   // the ankle above the ground under the ball of the foot
    float Sits => 0.085f * H / 1.75f;                                   // the hip joints above the top of the saddle
    // how high the saddle has to be for these legs: the knee stays a little bent with the pedal at its lowest
    public float SaddleFor(Cycle c)
    {
        var K = c.K; if (!c.S.pedals) return K.saddleY; float want = LegLen * 0.955f, y = K.saddleY; for (int i = 0; i < 8; i++) { Vector3 h = K.SaddleAt(y) + new Vector3(0f, Sits, 0.030f), p = K.bb + new Vector3(0f, Sole - K.crankLen * 0.97f, 0.01f + K.crankLen * 0.2f - (feet != null ? feet[0].ball.z * 0.92f : 0.1f)); y += (want - Vector3.Distance(h, p)) * 0.95f; } return Mathf.Clamp(y, K.saddleY - 0.15f, K.saddleY + 0.10f);
    }
    public void OpenGrip() { OpenHands(); headTurn = 0f; if (anim) { anim.transform.localPosition = Vector3.zero; anim.transform.localRotation = Quaternion.identity; } }

    // a helmet for cyclists: a shell with ridges and holes, straps; on the head while riding
    public void Helmet(bool on, Color c)
    {
        if (!on) { if (helmet) helmet.enabled = false; return; } if (helmet) { helmet.enabled = true; return; } int body = bodyName == "Lewis" ? 0 : bodyName == "Jody" ? 1 : bodyName == "Remy" ? 2 : -1; if (body < 0 || bind.Count == 0) return;
        // (made for the body in its rest pose: it is put on in that pose)
        pose.Clear(); foreach (var (t, _, _) in bind) pose.Add((t.localPosition, t.localRotation)); foreach (var (t, p, q) in bind) t.SetLocalPositionAndRotation(p, q); Vector3 at = anim.transform.localPosition; Quaternion ro = anim.transform.localRotation; anim.transform.localPosition = Vector3.zero; anim.transform.localRotation = Quaternion.identity; helmet = Fix(head, HelmetMesh(body), Tin.Mat(c), true); anim.transform.localPosition = at; anim.transform.localRotation = ro; for (int i = 0; i < bind.Count; i++) bind[i].t.SetLocalPositionAndRotation(pose[i].p, pose[i].q);
    }
    static Mesh HelmetMesh(int body)
    {
        string key = "bikehelmet" + body; if (partMeshes.TryGetValue(key, out var had) && had) return had; var k = skull[body]; var t = new Tin(); float cz = k[0] - 0.002f, rx = k[1] + 0.011f, rz = k[2] + 0.015f, y0 = k[3] - 0.004f, y1 = k[4] + 0.017f; const int R = 13, C = 48;
        Vector3 P(int j, int i, float grow) { float u = j / (R - 1f), a = i * Mathf.PI * 2f / C, w = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(u, 2.5f)), 0.45f), front = Mathf.Cos(a), rib = Mathf.Cos(i * Mathf.PI * 2f / 8f) * 0.0030f * Mathf.Sin(u * Mathf.PI) * Mathf.Clamp01(1.4f - Mathf.Abs(Mathf.Sin(a))); float tail = front < 0f ? 1f + 0.10f * front * front * (1f - u) : 1f; return new Vector3(Mathf.Sin(a) * (rx * w + rib + grow), Mathf.Lerp(y0 - 0.010f * Mathf.Max(0f, -front), y1, u) + grow * u + (front > 0.5f ? 0.004f * (1f - u) : 0f), cz + front * (rz * w * tail + rib + grow)); }
        t.Paint(); t.Sheet(R, C, (j, i) => P(j, i, 0f), true); t.Black(); t.Sheet(2, C, (j, i) => { var p = P(0, i, j == 0 ? 0f : -0.007f); p.y -= j * 0.002f; return p; }, true);
        // the vents: dark slots between the ridges, from the forehead back
        for (int v = -2; v <= 2; v++) foreach (float back in new[] { 0f, 1f }) { float x = v * 0.0165f, z0 = back == 0f ? 0.80f : -0.10f, z1 = back == 0f ? 0.10f : -0.78f; if (v % 2 != 0) { z0 -= 0.12f; z1 -= 0.05f; } var way = new Vector3[7]; for (int i = 0; i < 7; i++) { float z = Mathf.Lerp(z0, z1, i / 6f), r = Mathf.Clamp01(z * z + (x / rx) * (x / rx)), h = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Sqrt(r), 2.22f)), 0.4f); way[i] = new Vector3(x, Mathf.Lerp(y0, y1, h) + 0.0006f, cz + z * rz); } t.Of(new Color(0.03f, 0.03f, 0.035f), 0.25f).Tube(way, u => 0.0042f * Mathf.Sin(Mathf.Clamp(u, 0.06f, 0.94f) * Mathf.PI) + 0.0006f, 8, false, 0.7f); }
        t.Of(new Color(0.06f, 0.06f, 0.065f), 0.2f); foreach (float e in new[] { -1f, 1f }) { Vector3 chin = new Vector3(e * 0.012f, y0 - 0.082f, cz + 0.022f); t.Tube(t.Curve(4, new Vector3(e * rx * 0.97f, y0 + 0.004f, cz + rz * 0.45f), new Vector3(e * rx * 0.94f, y0 - 0.040f, cz + rz * 0.22f), chin), 0.0011f, 4, false); t.Tube(t.Curve(4, new Vector3(e * rx * 0.97f, y0 - 0.002f, cz - rz * 0.40f), new Vector3(e * rx * 0.94f, y0 - 0.040f, cz + rz * 0.10f), chin), 0.0011f, 4, false); }
        return partMeshes[key] = t.ToMesh(key);
    }

    // ---------- the pose ----------
    static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
    void BikePose(bool force)
    {
        var c = Bike; if (!c || !anim) return; float dt = Mathf.Max(Time.deltaTime, 1e-4f), s = H / 1.75f; if (!Posed && !force) return; var K = c.K; var S = c.S; Transform T = c.tilt; Vector3 up = T.up, fw = T.forward, rt = T.right, floorUp = c.transform.up, O = c.transform.position; Vector3 W(Vector3 p) => T.TransformPoint(p); Vector3 G(float x, float y, float z) => c.transform.TransformPoint(new Vector3(x, y, z));
        float mt = c.Mount, down = Mathf.Max(c.Foot, 1f - Smooth(0.86f, 1f, mt)), sp = c.Speed; bool scoot = S.stands, moto = S.type == Cycle.Type.Moto;

        // 1. where the hips are
        Vector3 hip; float lean;   // lean: the trunk forward from upright, degrees
        if (scoot)
        {   // standing on the deck, the knees never quite straight; pushing off, the body sinks and comes forward
            float push = c.Kick * Mathf.Sin(Mathf.Clamp01(c.KickAt) * Mathf.PI), high = LegLen + Sole - (0.022f + 0.050f * push + 0.018f * c.Jolt) * s; hip = W(new Vector3(0f, S.deck, S.feetZ + 0.015f)) + up * high + fw * 0.045f * push + rt * -0.012f * push; lean = 5f + 7f * push + Mathf.Clamp(sp * 0.7f, 0f, 5f);
        }
        else
        {
            Vector3 seat = K.SaddleAt(c.SaddleY); float a = Mathf.Repeat(c.crankT ? c.crankT.localEulerAngles.x : 0f, 360f); hip = W(seat + new Vector3(0f, Sits + (moto ? -0.012f : 0f), moto ? 0.015f : 0.028f)); lean = S.drop ? 41f + Mathf.Clamp(sp - 8f, 0f, 5f) * 1.4f : moto ? 9f : S.type == Cycle.Type.Fold || S.type == Cycle.Type.EBike ? 20f + sp * 0.5f : 12f + sp * 0.7f;
            if (c.Up > 0f) { float u = Smooth(0f, 1f, c.Up); hip += (up * 0.075f + fw * 0.150f + rt * Mathf.Sin(CrankOf(c) * Mathf.Deg2Rad) * 0.030f) * u * s; lean = Mathf.Lerp(lean, S.drop ? 46f : 33f, u); }
            if (!moto) hip += rt * Mathf.Sin(CrankOf(c) * Mathf.Deg2Rad) * 0.006f * (c.Pedalling ? 1f : 0f);
            // standing: off the saddle to the left and forward as far as the short leg needs
            float need = Reach(hip, G(-0.235f * s, 0f, seat.z + 0.10f)); hip += (-rt * 0.030f + fw * 0.025f) * down * s; if (down > 0f && need > 0f) { Vector3 slip = fw * Mathf.Min(0.20f, need * 1.6f) - up * need; hip += slip * down; lean = Mathf.Lerp(lean, Mathf.Max(6f, lean - 6f), down); }
        }
        hip -= up * c.Jolt * 0.02f * s;
        // getting on: from beside the machine into the saddle
        Vector3 stand = G(-0.44f * s, 0f, scoot ? S.feetZ : -0.12f) + Vector3.up * (LegLen + Sole - 0.012f); float over = Smooth(scoot ? 0.15f : 0.30f, scoot ? 0.95f : 0.88f, mt); if (mt < 1f) { hip = Vector3.Lerp(stand, hip, over) + up * Mathf.Sin(over * Mathf.PI) * (scoot ? 0.02f : 0.045f) * s; lean = Mathf.Lerp(14f, lean, over) + Mathf.Sin(over * Mathf.PI) * 10f; }

        // 2. the trunk: hips under it, straight along the machine, bent forward; the arms may ask for more
        var model = anim.transform; trunkNow = force ? lean : Mathf.Lerp(trunkNow, lean, 1f - Mathf.Exp(-9f * dt)); Vector3 side = Vector3.Slerp(Vector3.up, up, 0.75f);
        Hold(c, true, out Vector3 gl, out Quaternion ql); Hold(c, false, out Vector3 gr, out Quaternion qr); if (!barRead) { barRead = true; barL = GripHolds.Get(bodyName, "wheel", true); barR = GripHolds.Get(bodyName, "wheel", false); } Vector3 wl = gl + (barL != null ? ql * barL.p : Vector3.zero), wr = gr + (barR != null ? qr * barR.p : Vector3.zero); float armOf = Vector3.Distance(uaR.position, faR.position) + Vector3.Distance(faR.position, hdR.position), bend = trunkNow;
        for (int n = 0; n < 7; n++) { Bent(bend, side, rt, hip, model, S.drop ? 0.62f : 0.50f); float far = Mathf.Max(Vector3.Distance(uaL.position, wl), Vector3.Distance(uaR.position, wr)), most = armOf * (scoot || moto ? 0.93f : 0.955f), least = armOf * 0.60f; if (far > most) bend += Mathf.Clamp((far - most) * 150f, 0.6f, 9f); else if (far < least && bend > 2f && n < 4) bend -= 2.5f; else break; }

        // 3. the head stays level and looks ahead: into the curve, now and then at the road
        Vector3 ahead = Quaternion.AngleAxis(headTurn = Mathf.Lerp(headTurn, Mathf.Clamp(c.Steer * 0.9f + c.Lean * 0.9f, -38f, 38f), 1f - Mathf.Exp(-5f * dt)), Vector3.up) * Vector3.ProjectOnPlane(fw, Vector3.up).normalized; if (LookAt.HasValue) { Vector3 to = LookAt.Value - head.position; to.y *= 0.5f; if (Vector3.Angle(to, fw) < 75f) ahead = Vector3.Slerp(ahead, to.normalized, 0.6f); }
        Quaternion level = Quaternion.LookRotation(Quaternion.AngleAxis(moto || scoot ? 4f : 7f, rt) * ahead, Vector3.Slerp(up, Vector3.up, 0.75f)), goal = level * HeadRest; neck.rotation = Quaternion.Slerp(Quaternion.identity, goal * Quaternion.Inverse(head.rotation), 0.45f) * neck.rotation; head.rotation = goal;

        // 4. the legs
        for (int i = 0; i < 2; i++)
        {
            bool L = i == 0; var f = feet != null ? feet[i] : null; Transform th = L ? thL : thR, sh = L ? shnL : shnR, ft = L ? ftL : ftR; float e = L ? -1f : 1f; if (f == null) continue; Vector3 ball, foreward = fw, sole = up; float toe = 0f, outw = e * 6f, knee = 0.10f;   // ball: where the ball of the foot stands; toe: toes down, degrees
            if (scoot)
            {
                Vector3 at = L ? K.footL : K.footR; ball = W(at + new Vector3(0f, 0f, 0.06f)); outw = L ? -4f : 20f; knee = 0.06f; if (!L && !S.motor)
                {   // the pushing foot: forward to the ground, sweeping back, up again
                    Vector3 rest = W(new Vector3(K.footR.x + 0.020f, S.deck, K.footR.z + 0.03f)); ball = rest; if (c.Kick > 0f) { float t = c.KickAt; Vector3 g0 = G(0.150f, 0f, 0.13f), g1 = G(0.150f, 0f, -0.44f); if (t < 0.18f) ball = Vector3.Lerp(rest, g0, Smooth(0f, 0.18f, t)); else if (t < 0.72f) { float q = (t - 0.18f) / 0.54f; ball = Vector3.Lerp(g0, g1, q); toe = Mathf.Lerp(-6f, 38f, q); } else { float q = Smooth(0.72f, 1f, t); ball = Vector3.Lerp(g1, rest, q) + up * Mathf.Sin(q * Mathf.PI) * 0.13f; toe = Mathf.Lerp(38f, 0f, q); } outw = Mathf.Lerp(4f, 20f, t < 0.72f ? 0f : (t - 0.72f) / 0.28f); }
                }
                if (!L && c.Kick <= 0f) {   // standing: one foot on the ground
                    float d = down * Smooth(0.8f, 1f, mt); ball = Vector3.Lerp(ball, G(0.190f * s, 0f, S.feetZ + 0.02f), d) + up * Mathf.Sin(d * Mathf.PI) * 0.05f; }
            }
            else if (moto) { ball = W(new Vector3(e * S.feetX, S.deck, S.feetZ + 0.055f)); toe = 3f; knee = 0.20f; }
            else { var p = L ? c.pedL : c.pedR; ball = p.TransformPoint(new Vector3(-e * 0.004f, 0.0095f, 0.004f)); foreward = p.forward; sole = p.up; knee = 0.055f; outw = e * 4f; }
            if (!scoot && L && down > 0f)
            {   // the left foot goes to the ground
                Vector3 seat = K.SaddleAt(c.SaddleY), g = G((moto ? -0.30f : -0.235f) * s, 0f, seat.z + (moto ? 0.12f : 0.10f)); if (Physics.Raycast(g + Vector3.up * 0.4f, Vector3.down, out var h, 0.9f, ~((1 << LAYER) | (1 << RAGDOLL) | (1 << 2)), QueryTriggerInteraction.Ignore) && h.rigidbody == null) g.y = h.point.y; float w = Smooth(0f, 1f, down); ball = Vector3.Lerp(ball, g, w) - rt * Mathf.Sin(w * Mathf.PI) * 0.06f; foreward = Vector3.Slerp(foreward, c.transform.forward, w); sole = Vector3.Slerp(sole, floorUp, w); outw = Mathf.Lerp(outw, -12f, w); knee = Mathf.Lerp(knee, 0.12f, w); float lack = Vector3.Distance(th.position, g + floorUp * Sole) - LegLen * 0.992f; if (lack > 0f) toe = Mathf.Max(toe, Mathf.Min(38f, lack * 420f) * w);
            }
            if (mt < 1f)
            {   // getting on: the left foot stands, the right one swings over the back wheel (or steps up)
                Vector3 g0 = G((-0.44f + e * 0.085f) * s, 0f, scoot ? S.feetZ + (L ? 0.10f : -0.10f) : -0.12f + (L ? 0.05f : -0.02f)); if (!L) { float w = Smooth(scoot ? 0.15f : 0.26f, scoot ? 0.85f : 0.96f, mt); if (scoot) { ball = Vector3.Lerp(g0, ball, w) + up * Mathf.Sin(w * Mathf.PI) * 0.12f; } else { float topY = K.SaddleAt(c.SaddleY).y; Vector3 p1 = G(-0.42f, topY * 0.72f, -0.66f), p2 = G(0.02f, topY + (moto ? 0.20f : 0.10f), -0.66f), p3 = G(0.34f, topY * 0.62f, -0.30f); ball = Along(w, g0, p1, p2, p3, ball); float lift = Mathf.Sin(Mathf.Clamp01(w) * Mathf.PI); toe = Mathf.Lerp(toe, 34f, lift); outw = Mathf.Lerp(outw, 38f, lift); knee = Mathf.Lerp(knee, 0.45f, lift); } foreward = Vector3.Slerp(c.transform.forward, foreward, w); sole = Vector3.Slerp(floorUp, sole, w); }
                else if (scoot) { float w = Smooth(0f, 0.45f, mt); ball = Vector3.Lerp(g0, ball, w) + up * Mathf.Sin(w * Mathf.PI) * 0.10f; } else { float w = Smooth(0.45f, 0.95f, mt); ball = Vector3.Lerp(g0, ball, w); }
            }
            Quaternion R = Quaternion.LookRotation(foreward, sole) * Quaternion.Euler(toe, outw, 0f); Vector3 ankle = ball - R * new Vector3(f.ball.x * 0.3f, f.ball.y, f.ball.z * 0.92f); Vector3 poleAt = th.position + fw * 0.9f + up * 0.45f + rt * e * knee; Ik(th, sh, ft, ankle, poleAt); ft.rotation = R * f.rest;
        }

        // 5. the hands close round the grips
        float hold = mt >= 1f ? 1f : Smooth(0f, 0.22f, mt); if (force || Posed) { Grip(true, wl, ql, barL, hold, rt, up); Grip(false, wr, qr, barR, hold, rt, up); }
    }
    Quaternion? restHead; Quaternion HeadRest { get { if (!restHead.HasValue) { Quaternion q = Quaternion.identity; Transform a = head; var chain = new System.Collections.Generic.List<Transform>(); while (a && a != transform) { chain.Add(a); a = a.parent; } for (int i = chain.Count - 1; i >= 0; i--) { var t = chain[i]; Quaternion l = t == anim.transform ? Quaternion.identity : t.localRotation; foreach (var (b, _, r) in bind) if (b == t) { l = r; break; } if (t == anim.transform) l = Quaternion.identity; q *= l; } restHead = q; } return restHead.Value; } }
    static float CrankOf(Cycle c) { if (!c.crankT) return 0f; Vector3 v = c.crankT.localRotation * Vector3.up; return Mathf.Atan2(v.z, v.y) * Mathf.Rad2Deg; }
    static Vector3 Along(float u, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 e) { float x = Mathf.Clamp01(u) * 4f; int k = Mathf.Min(3, (int)x); float t = x - k; Vector3 P(int i) => i <= 0 ? a : i == 1 ? b : i == 2 ? c : i == 3 ? d : e; Vector3 p0 = P(k - 1), p1 = P(k), p2 = P(k + 1), p3 = P(k + 2); return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t); }
    float Reach(Vector3 hip, Vector3 ground) => Mathf.Max(0f, Vector3.Distance(hip, ground + Vector3.up * Sole) - LegLen * 1.01f);
    // the pelvis at 'hip' and everything above it bent forward by so many degrees: 'share' of it in the hips, the rest along the back
    void Bent(float deg, Vector3 up, Vector3 rt, Vector3 hip, Transform model, float share)
    {
        Vector3 fw = Vector3.Cross(rt, up).normalized; Vector3 Dir(float d) => up * Mathf.Cos(d * Mathf.Deg2Rad) + fw * Mathf.Sin(d * Mathf.Deg2Rad);
        // square to the machine
        Vector3 a = Vector3.ProjectOnPlane(thR.position - thL.position, up); if (a.sqrMagnitude > 1e-6f) hips.rotation = Quaternion.FromToRotation(a, Vector3.ProjectOnPlane(rt, up)) * hips.rotation; Vector3 low = chest.position - hips.position; hips.rotation = Quaternion.FromToRotation(low, Dir(deg * share)) * hips.rotation;
        Vector3 b = uaR.position - uaL.position, t = neck.position - chest.position; chest.rotation = Quaternion.FromToRotation(t, Dir(deg * 1.18f)) * chest.rotation; b = Vector3.ProjectOnPlane(uaR.position - uaL.position, Dir(deg)); chest.rotation = Quaternion.FromToRotation(b, Vector3.ProjectOnPlane(rt, Dir(deg))) * chest.rotation; model.position += hip - (thL.position + thR.position) * 0.5f;
    }
    // where a hand holds the bar, and the frame its fitted hold is given in (the hold of a steering wheel's rim, laid along the bar: y towards the thumb, the palm on the outer side)
    void Hold(Cycle c, bool left, out Vector3 p, out Quaternion q)
    {
        var g = left ? c.K.left : c.K.right; p = c.steerT.TransformPoint(g.at); Vector3 y = c.steerT.TransformDirection(g.inward), o = c.steerT.TransformDirection(g.outward), x = left ? -o : o, z = Vector3.Cross(x, y); q = Quaternion.LookRotation(z, y);
    }
    void Grip(bool left, Vector3 wrist, Quaternion q, HandHold h, float w, Vector3 rt, Vector3 up)
    {
        Transform u = left ? uaL : uaR, l = left ? faL : faR, hd = left ? hdL : hdR; if (w < 1f) wrist = Vector3.Lerp(hd.position, wrist, w); if (h == null) { Ik(u, l, hd, wrist, u.position + rt * (left ? -0.4f : 0.4f) - up * 0.5f); return; }
        Vector3 pole = u.position + rt * (left ? -0.55f : 0.55f) - up * 0.55f; Ik(u, l, hd, wrist, pole); Quaternion to = Quaternion.Slerp(hd.rotation, q * h.q, w); Vector3 ax = (hd.position - l.position).normalized; Quaternion dq = to * Quaternion.Inverse(l.rotation * (left ? restL : restR)); float tw = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(dq.x * ax.x + dq.y * ax.y + dq.z * ax.z, dq.w) * Mathf.Rad2Deg); l.rotation = Quaternion.AngleAxis(Mathf.Clamp(tw, -110f, 110f) * 0.6f, ax) * l.rotation; hd.rotation = to; Fingers(left, h, null, 0f, w); LastWrist = Vector3.Angle(ax, to * ((left ? finL : finR)[6] ? (left ? finL : finR)[6].localPosition.normalized : Vector3.up)); LastMiss = Vector3.Distance(hd.position, wrist); if (left) MissL = LastMiss; else MissR = LastMiss;
    }
}
