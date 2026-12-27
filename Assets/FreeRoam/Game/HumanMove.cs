using System.Collections.Generic;
using UnityEngine;

// How a person moves over the ground: which stride suits the speed, leaning into turns and starts, feet that find kerbs, a head that looks where its owner looks, jumping and landing, footsteps.
public partial class Human
{
    // ---------- stride ----------
    static readonly int[] aLoco = { Animator.StringToHash("Locomotion"), Animator.StringToHash("LocoRifle"), Animator.StringToHash("LocoPistol") }, aStand = { Animator.StringToHash("Stand"), Animator.StringToHash("StandRifle"), Animator.StringToHash("StandPistol") };
    [System.NonSerialized] public bool Square;   // it walks facing one way whatever way it goes (aiming)
    [System.NonSerialized] public float Intent;   // the speed its owner asks for (0 = stop): the body starts in the right gait instead of working its way up through all of them
    float slowT; Vector2 lastWay = Vector2.up; int pace, paceSet = -1, carry, geared = -1, leadFoot; bool moving; Vector2 velP; float stride = 1f, gaitW, beat = 1f; float sinkL, sinkR; Quaternion setL = Quaternion.identity, setR = Quaternion.identity;   // pace: 0 walk, 1 run, 2 sprint
    // Steps per minute of an adult at each speed (walking: Grieve & Gear; running: Cavanagh & Kram, Weyand): people go faster mostly by longer steps, hardly by quicker ones.
    static readonly Vector2[] CADENCE = { new Vector2(0.2f, 88f), new Vector2(0.8f, 98f), new Vector2(1.2f, 109f), new Vector2(1.6f, 118f), new Vector2(2.1f, 134f), new Vector2(2.6f, 156f), new Vector2(3.8f, 167f), new Vector2(5f, 180f), new Vector2(6.5f, 200f) };
    static float Cadence(float v) { for (int i = 1; i < CADENCE.Length; i++) if (v < CADENCE[i].x) return Mathf.Lerp(CADENCE[i - 1].y, CADENCE[i].y, Mathf.InverseLerp(CADENCE[i - 1].x, CADENCE[i].x, v)); return CADENCE[CADENCE.Length - 1].y; }

    // Each clip is right at exactly one ground speed. The body picks walk, run or sprint and plays that clip. The feet of the player and of the people near the camera are placed by Feet(): there the clip runs at a human cadence and the steps are made
    // longer or shorter to suit the speed. Everybody else's clip simply plays a little slower or faster.
    void Stride(Vector3 hv, int set, float dt, out float rate)
    {
        Vector3 lv = transform.InverseTransformDirection(hv); Vector2 p = new Vector2(lv.x, lv.z) * (1.75f / H); rate = 1f; float m = p.magnitude; bool was = moving; slowT = m < 0.16f ? slowT + dt : 0f;
        moving = !(Seated || Busy || m < (was ? 0.10f : 0.16f)) || was && Placed && Intent > 0.1f && slowT < 0.2f && !Seated && !Busy;   // turning back on the heel the body stops for an instant: that is not standing
        if (gait == null || !moving) { pace = 0; gaitW = Mathf.MoveTowards(gaitW, 0f, dt / 0.18f); if (!moving && !Placed) velP = Vector2.Lerp(velP, Vector2.zero, 1f - Mathf.Exp(-dt / 0.09f)); return; }
        var g = gait.sets[set]; Vector2 d = m > 0.05f ? p / m : lastWay; lastWay = d; if (Placed && !(IsPlayer ? Square : Aiming)) { float a = Mathf.Atan2(d.x, d.y); a = Mathf.Clamp(a, -0.6f, 0.6f); d = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }   // whoever faces where it goes never uses the backward and sideways clips, not even half-way through a turn on the heel
        if (!was) leadFoot = d.x > 0.35f ? 1 : d.x < -0.35f ? -1 : leadFoot >= 0 ? -1 : 1;   // to the right with the right foot, straight on with either
        Gait.Ring w = Gait.At(g.walk, d), r = Gait.At(g.run, d), t = Gait.At(g.top, d); if (w.v < 0.1f) return; if (r.v < w.v) r = w; if (t.v < r.v) t = r;
        float wr = Mathf.Lerp(w.v, r.v, 0.30f), rt = Mathf.Lerp(r.v, t.v, 0.55f); if (paceSet != set) { paceSet = set; pace = m > rt ? 2 : m > wr ? 1 : 0; }
        if (Placed) { wr = Mathf.Min(wr, 2.3f); rt = Mathf.Min(rt, 5f); }
        if (pace == 0 && m > wr * 1.06f) pace = 1; else if (pace == 1 && m < wr * 0.92f) pace = 0; else if (pace == 1 && t.v > r.v * 1.05f && m > rt * 1.03f) pace = 2; else if (pace == 2 && m < rt * 0.95f) pace = 1;
        int pc = pace; if (Placed) { float want = (IsPlayer ? Intent : m) * 1.75f / H; if (pc == 0 && want > wr * 1.06f || pc == 1 && want < 0.1f && was && velP.magnitude > wr) pc = 1; if (m > 2.6f && want > rt && t.v > r.v * 1.05f) pc = 2; }
        float c = (pc == 0 ? w : pc == 1 ? r : t).v;
        if (!Placed)
        {   // slower than the clip can go: the same stride, shorter (blended toward standing)
            rate = Mathf.Clamp(m / c, pc == 0 ? 0.62f : 0.70f, 1.45f); velP = Vector2.Lerp(velP, d * Mathf.Min(c, m / rate), 1f - Mathf.Exp(-dt / 0.09f)); return;
        }
        velP = was ? Vector2.Lerp(velP, d * c, 1f - Mathf.Exp(-dt / 0.11f)) : d * c; gaitW = Mathf.MoveTowards(gaitW, 1f, dt / 0.15f);
        // what the blend of clips covers at this moment: its cycle time and its ground speed, and how deep its feet sink below the floor
        float q = velP.magnitude; Vector2 e = q > 0.05f ? velP / q : d; Gait.Ring A = Gait.At(g.walk, e), B = A; foreach (var ring in g.All) { var k = Gait.At(ring, e); if (k.v <= 0f) continue; if (k.v <= q + 1e-3f && k.v >= A.v) A = k; } B = A; float near = float.MaxValue; foreach (var ring in g.All) { var k = Gait.At(ring, e); if (k.v > q + 1e-3f && k.v < near) { near = k.v; B = k; } }
        float u = B.v > A.v + 1e-3f ? Mathf.InverseLerp(A.v, B.v, q) : 0f, T = Mathf.Lerp(A.T, B.T, u), speed = Mathf.Lerp(A.real * A.T, B.real * B.T, u) / Mathf.Max(T, 0.1f); float x = 1f - Mathf.Exp(-dt / 0.05f); if (!was) x = 1f; sinkL = Mathf.Lerp(sinkL, Mathf.Lerp(A.hl, B.hl, u), x); sinkR = Mathf.Lerp(sinkR, Mathf.Lerp(A.hr, B.hr, u), x); setL = Quaternion.Slerp(setL, Quaternion.Slerp(A.ql, B.ql, u), x); setR = Quaternion.Slerp(setR, Quaternion.Slerp(A.qr, B.qr, u), x);
        float cad = Cadence(m) * (1f + 0.32f * (1f - Mathf.Abs(e.y)) + (e.y < -0.1f ? 0.10f : 0f));   // sideways and backwards people take shorter, quicker steps
        if (pc > 0 && m < 2.6f) cad = Mathf.Max(cad, 150f);
        cad *= 1f + (pc == 0 ? 0.32f : 0.15f) * Mathf.InverseLerp(0.15f, 0.5f, Mathf.Abs(Climb));   // on stairs the steps are short and quick
        rate = Mathf.Clamp(cad * T / 120f, 0.55f, 1.5f); float need = m / Mathf.Max(speed * rate, 0.1f); if (need > 1.32f) { rate *= need / 1.32f; need = 1.32f; } beat = T / rate; stride = was ? Mathf.Lerp(stride, need, 1f - Mathf.Exp(-dt / 0.05f)) : need;
    }

    // Sets the animator to this frame's movement. The player calls it as soon as it has moved, so that the pose of the same frame already answers the key; everybody else's is set at the end of the frame.
    public void Gear(float dt)
    {
        if (!mocap || !anim || Ragdolled || dt <= 0f) return; geared = Time.frameCount; Choose(); Vector3 hv = Velocity; hv.y = 0f;
        int set = Seated || HandsUp ? 0 : oldGun && oldLong && putT < 0.6f ? 1 : Gun != null && TwoHanded ? 1 : Gun != null && (Aiming || aimW > 0.2f || ReloadT >= 0f) ? 2 : 0;
        carry = set; Stride(hv, set, dt, out float rate);
        // airborne: a jump has its own clips; a fall poses after a moment in the air (a step down a kerb is not a fall); landing when it ends
        airT = Grounded || Seated ? (airT > (jumped ? 0.12f : 0.45f) && !Seated ? -1f : 0f) : Mathf.Max(airT, 0f) + dt;
        if (airT < 0f) { if (!IsPlayer || fell) anim.SetTrigger(aLand); fell = false; airT = 0f; if (jumped || fallV < -3f) { landT = 0f; landK = Mathf.Clamp01(-fallV / 7f); } jumped = false; }
        if (!Grounded) fallV = Velocity.y; bool fall = airT > 0.42f && !jumped || airT > 0.95f; fell |= fall; anim.SetBool(aFalling, fall);
        if (airT > 0f && (jumped || airT > 0.3f)) rate = IsPlayer && !fell ? 0.35f : 1f;   // a runner hangs in the air in mid-stride
        anim.speed = rate; anim.SetInteger(aSet, set); anim.SetFloat(aVelX, velP.x); anim.SetFloat(aVelZ, velP.y);
        anim.SetBool(aCower, !IsPlayer && Panic > 0.5f && hv.magnitude < 0.3f && !Seated); anim.SetBool(aSeated, Seated);
        anim.SetInteger(aAim, Gun != null && Aiming && ReloadT < 0f ? (TwoHanded ? 1 : 2) : 0);
        // standing and going, and the three ways of carrying, are states of their own: the clip taken up starts at the step the legs are in
        if (Seated || !anim.isActiveAndEnabled) return; var st = anim.GetCurrentAnimatorStateInfo(0); bool mix = anim.IsInTransition(0); if (mix) { var nx = anim.GetNextAnimatorStateInfo(0); if (nx.shortNameHash != 0) st = nx; }
        int kind = -1; bool go = false; for (int i = 0; i < 3; i++) { if (st.shortNameHash == aLoco[i]) { kind = i; go = true; } else if (st.shortNameHash == aStand[i]) kind = i; }
        if (rising && kind >= 0 && !Busy) { rising = false; anim.cullingMode = IsCop ? AnimatorCullingMode.CullUpdateTransforms : AnimatorCullingMode.CullCompletely; }   // on his feet again: asleep when nobody looks
        if (kind < 0 || kind == set && go == moving) return;
        float secs = !moving ? 0.24f : go ? 0.20f : 0.14f, at = st.normalizedTime - Mathf.Floor(st.normalizedTime); if (moving && !go) at = leadFoot > 0 ? 0.40f : 0.90f; else if (!moving) at = 0f;   // setting off: the leading leg is just passing the other one
        if (!anim.HasState(0, aStand[set])) return; snap = mix;   // cutting into a blend that is still going on makes the animator jump: Settle takes that out
        anim.CrossFade(moving ? aLoco[set] : aStand[set], secs / Mathf.Max(st.length, 0.1f), 0, at);
    }

    // ---------- no jumps from one pose to another ----------
    // Whenever the animator's pose jumps (a blend cut short, a clip taken up in the middle), the difference is kept and let go within a quarter of a second, so the body moves on from where it really was.
    Transform[] joints; Quaternion[] jWas, jOff, jRaw; Vector3 hWas, hOff; float jT = 9f; int jFrame; bool snap;
    void Settle(float dt)
    {
        if (!Placed) return; if (joints == null) { joints = new[] { hips, spine, chest, neck, head, shL, shR, uaL, uaR, faL, faR, hdL, hdR, thL, thR, shnL, shnR, ftL, ftR }; jWas = new Quaternion[joints.Length]; jOff = new Quaternion[joints.Length]; jRaw = new Quaternion[joints.Length]; }
        bool fresh = jFrame != Time.frameCount - 1; jFrame = Time.frameCount; float lim = 14f + 1500f * dt; bool jump = snap; snap = false; Vector3 h = hips.localPosition;
        float same = Mathf.Cos(lim * 0.5f * Mathf.Deg2Rad); for (int i = 0; i < joints.Length; i++) { now[i] = joints[i].localRotation; if (!fresh && !jump) jump = Mathf.Abs(Quaternion.Dot(now[i], jRaw[i])) < same; }
        if (fresh) jT = 9f; else if (jump) { for (int i = 0; i < joints.Length; i++) jOff[i] = jWas[i] * Quaternion.Inverse(now[i]); hOff = hWas - h; jT = 0f; }
        jT += dt; float w = jT < 0.24f ? 1f - Mathf.SmoothStep(0f, 1f, jT / 0.24f) : 0f; hWas = h;
        for (int i = 0; i < joints.Length; i++) { jRaw[i] = jWas[i] = now[i]; if (w > 0f) joints[i].localRotation = jWas[i] = Quaternion.Slerp(Quaternion.identity, jOff[i], w) * now[i]; } if (w > 0f) hips.localPosition = hWas = h + hOff * w;
    }
    static readonly Quaternion[] now = new Quaternion[19];

    // ---------- lean, landing ----------
    Vector3 lastHv, acc; float leanR, leanP, landT = 9f, landK, fallV; bool jumped, fell;
    void Sway(Transform model, Vector3 hv, float dt)
    {
        // a runner leans into the turn and into the start, and sits back to stop: the lean that balances the push, tan(a) = a / g
        Vector3 a = (hv - lastHv) / Mathf.Max(dt, 1e-4f); lastHv = hv; if (a.sqrMagnitude > 900f) a = Vector3.zero; acc = Vector3.Lerp(acc, a, 1f - Mathf.Exp(-12f * dt));
        bool stand = Seated || Busy || !Grounded || HandsUp; float side = stand ? 0f : Vector3.Dot(acc, transform.right), fore = stand ? 0f : Vector3.Dot(acc, transform.forward);
        leanR = Mathf.Lerp(leanR, Mathf.Clamp(-Mathf.Atan(side / 9.81f) * Mathf.Rad2Deg * 0.6f, -13f, 13f), 1f - Mathf.Exp(-9f * dt)); leanP = Mathf.Lerp(leanP, Mathf.Clamp(Mathf.Atan(fore / 9.81f) * Mathf.Rad2Deg * 0.32f, -7f, 9f), 1f - Mathf.Exp(-9f * dt));
        model.localPosition = Vector3.zero; model.localRotation = Quaternion.Euler(leanP, 0f, leanR); landT += dt;
    }
    public float LandDip => landT < 0.5f ? landK * Mathf.Sin(Mathf.Sqrt(landT / 0.5f) * Mathf.PI) : 0f;   // the knees give after a drop: down fast, up slowly (the camera follows)

    // ---------- feet ----------
    // Whose feet are placed one by one: the player's, and those of the few people nearest the camera who are on screen. Further away nobody can see a foot slide.
    public static int Crowd = 8; static readonly List<Human> near = new List<Human>(); bool Placed;
    static readonly Unity.Profiling.ProfilerMarker feetCost = new Unity.Profiling.ProfilerMarker("People feet");
    float Away => (transform.position - Player.I.cam.transform.position).sqrMagnitude;
    void Choose()
    {
        if (IsPlayer) { Placed = true; return; } if (feet == null || !Player.I || !Player.I.cam) { Placed = false; return; }
        bool want = !Seated && !Dead && !Ragdolled && Posed && Away < (Placed ? 26f * 26f : 22f * 22f);
        if (want == Placed) return; if (!want) { near.Remove(this); Unplace(); return; }
        if (near.Count >= Crowd)
        {   // all places taken: whoever is gone or much further away gives up theirs
            if ((Time.frameCount + GetHashCode()) % 12 != 0) return; float far = Away * 1.5f; Human last = null;
            for (int i = near.Count - 1; i >= 0; i--) { var h = near[i]; if (!h || !h.isActiveAndEnabled || h.Dead || h.Ragdolled || !h.Posed) { if (h) h.Unplace(); near.RemoveAt(i); } else if (h.Away > far) { far = h.Away; last = h; } }
            if (near.Count >= Crowd) { if (!last) return; near.Remove(last); last.Unplace(); }
        }
        near.Add(this); Placed = true;
    }
    void Unplace() { Placed = false; feetW = 0f; pelvis = pelvisV = drop = 0f; }
    // A foot on the ground stays where it was put, whatever the clip, the turn or the blend does with it; between steps it swings back to the clip. Each foot stands on what is really under it, a kerb or a stair is
    // cleared before it is reached, and the pelvis follows the feet. Standing still the feet are put back under the body one step at a time.
    class Foot
    {
        public Transform th, sh, ft, toe; public float toeLen, toeUp; public Quaternion toeRest, rest, bent; public Vector3 heel, ball, hinge; public Quaternion now = Quaternion.identity; public Vector3 knee; public float len, airT, swingT, reach = 0.16f, g0, shift, slide, hold, holdTilt, over, back, u; public Vector3 ahead; public bool down, byBall; public Vector3 pin, off, off0, was, at; public float pinYaw, offYaw, yaw0, g, tilt, press, step = -1f, lift, clear; public Quaternion rot; public bool known;
    }
    Foot[] feet; [System.NonSerialized] public float Climb; float lineY; float feetW, pelvis, pelvisV, drop, lastRootY, lastYaw, spin, stillT;
    // Read from the rest pose, in which the soles stand flat on the floor and the knees point ahead: where the shoe touches the ground (under the heel and under the ball, seen from the ankle), and the axis the knee bends about.
    void Soles()
    {
        Foot Make(Transform th, Transform sh, Transform ft, HumanBodyBones toe)
        {
            var to = anim.GetBoneTransform(toe); Quaternion inv = Quaternion.Inverse(transform.rotation); float s = H / 1.75f; Vector3 a = inv * (ft.position - transform.position), b = to ? inv * (to.position - transform.position) : a + Vector3.forward * 0.11f * s;
            return new Foot { th = th, sh = sh, ft = ft, toe = to, toeLen = 0.08f * s, toeUp = b.y, toeRest = to ? inv * to.rotation : Quaternion.identity, rest = inv * ft.rotation, bent = Quaternion.Inverse(sh.rotation) * ft.rotation, hinge = Quaternion.Inverse(th.rotation) * transform.right, heel = new Vector3(0f, -a.y, -0.045f * s), ball = new Vector3(b.x - a.x, -a.y, b.z - a.z + 0.02f * s) };
        }
        feet = new[] { Make(thL, shnL, ftL, HumanBodyBones.LeftToes), Make(thR, shnR, ftR, HumanBodyBones.RightToes) };
    }
    // the height of the ground at a place, looked for from a step above to a step below the body
    float Under(Vector3 p, float root) => Physics.Raycast(new Vector3(p.x, root + 0.70f, p.z), Vector3.down, out var h, 1.30f, ~((1 << LAYER) | (1 << RAGDOLL) | (1 << 2)), QueryTriggerInteraction.Ignore) && !(h.collider is CharacterController) && h.rigidbody == null ? h.point.y : float.NaN;
    // the player feels for the ground with rays; for everybody else the city knows its own pavements
    float Floor(Vector3 p, float root, float none) { if (!IsPlayer) { float c = City.BlockAt(p.x, p.z) != null ? City.KERB : 0f; return Mathf.Abs(c - root) < 0.3f ? c : root; } float y = Under(p, root); return float.IsNaN(y) ? none : y; }
    // A foothold near 'ball': the whole foot has to fit. With a stair's edge under the toes or a riser in front of them it is moved a little on or back (along 'way') until the ball of the foot stands on the highest thing under
    // the shoe. Of two places as good as each other the one already chosen stays chosen. 'ahead': where the toes point.
    static readonly float[] TRY = { 0f, -0.04f, 0.04f, -0.08f, 0.08f, -0.12f, 0.12f, -0.16f, 0.16f, -0.20f, 0.20f };
    float Foothold(Foot f, Vector3 ball, Vector3 ahead, Vector3 way, float root, ref float shift, out float tilt)
    {
        float s = H / 1.75f, back = f.ball.z - f.heel.z, first = 0f, best = float.MaxValue, got = 0f, prev = shift; shift = tilt = 0f;
        for (int i = 0; i < TRY.Length; i++)
        {
            float t = TRY[i] * s, cost = Mathf.Abs(t) + 0.5f * Mathf.Abs(t - prev); if (cost >= best) continue;
            Vector3 b = ball + way * t; float gb = Floor(b, root, root), gh = Floor(b - ahead * back, root, gb), gt = Floor(b + ahead * 0.11f * s, root, gb), rest = Mathf.Abs(gb - gh) < 0.085f ? Mathf.Lerp(gh, gb, 0.27f) : Mathf.Max(gb, gh); if (i == 0) first = Mathf.Max(rest, gt);
            if (gh < gb + 0.06f && gt < gb + 0.045f) { best = cost; shift = t; got = rest; tilt = Mathf.Abs(gb - gh) < 0.085f ? Mathf.Atan2(gh - gb, back) * Mathf.Rad2Deg : 0f; if (i == 0) break; }
        }
        return best < float.MaxValue ? got : first;
    }
    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    // In the air: out of the run the legs hang in mid-stride, from standing they are drawn up a little and reach for the ground again; the arms come up for balance. (The jump clips lean back as if sitting down.)
    float airW;
    void Airborne(float dt)
    {
        if (!IsPlayer || feet == null) return; airW = Mathf.MoveTowards(airW, !Grounded && !Busy && !Seated && !fell && (jumped || airT > 0.1f) ? 1f : 0f, dt / 0.11f); if (airW <= 0f) return;
        float s = H / 1.75f, w = Mathf.SmoothStep(0f, 1f, airW), top = 1f - Mathf.Clamp01(Mathf.Abs(Velocity.y) / 2.4f), tuck = (moving ? 0.07f : 0.05f + 0.15f * top) * s; Vector3 up = Vector3.up, fw = transform.forward, rt = transform.right;
        for (int i = 0; i < 2; i++)
        {
            var f = feet[i]; Quaternion was = f.ft.rotation; Vector3 hj = f.th.position, line = (f.ft.position - hj).normalized, knee = Vector3.Cross(line, f.th.rotation * f.hinge).normalized + fw * 0.4f;
            Ik(f.th, f.sh, f.ft, f.ft.position + (up * tuck + (moving ? Vector3.zero : fw * (i == 0 ? 0.07f : -0.05f) * s)) * w, hj + knee); f.ft.rotation = Quaternion.AngleAxis((moving ? 8f : Velocity.y > 0f ? 30f : 12f) * w, rt) * was;
        }
        if (Gun && (TwoHanded || Aiming)) return; float a = w * (moving ? 0.6f : 1f);
        for (int i = 0; i < 2; i++) { Transform u = i == 0 ? uaL : uaR, l = i == 0 ? faL : faR; u.rotation = Quaternion.AngleAxis((i == 0 ? -24f : 24f) * a, fw) * Quaternion.AngleAxis(-8f * a, rt) * u.rotation; l.rotation = Quaternion.AngleAxis(-12f * a, rt) * l.rotation; }
    }

    static float Reaching(Foot f) => f.airT >= 0f && f.hold < f.g0 - 0.02f ? Mathf.SmoothStep(0f, 1f, (f.u - 0.15f) / 0.75f) : 0f;   // a swinging foot on its way to a lower place: how far it has got
    void Feet(Vector3 hv, float dt)
    {
        if (!Placed || feet == null) return; Vector3 up = Vector3.up, root = transform.position; float s = H / 1.75f, v = hv.magnitude, yaw = transform.eulerAngles.y;
        spin = Mathf.Lerp(spin, Mathf.DeltaAngle(lastYaw, yaw) / dt, 1f - Mathf.Exp(-16f * dt)); lastYaw = yaw; float rose = root.y - lastRootY; lastRootY = root.y; if (Mathf.Abs(rose) > 0.45f) { rose = 0f; foreach (var f in feet) { f.g = root.y; f.down = f.known = false; f.off = Vector3.zero; f.offYaw = 0f; } }
        bool on = Grounded && !Busy && !jumped && !HandsUp && !Seated; feetW = Mathf.MoveTowards(feetW, on ? 1f : 0f, dt / 0.12f); stillT = on && !moving && v < 0.25f ? stillT + dt : 0f;
        if (feetW <= 0f) { foreach (var f in feet) { f.g = root.y; f.down = f.known = false; f.off = Vector3.zero; f.offYaw = 0f; f.step = -1f; } pelvis = pelvisV = drop = 0f; hips.position -= up * LandDip * 0.25f * s; return; }
        float centre = Floor(root, root.y, root.y); Vector3 way = v > 0.05f ? hv / v : transform.forward;
        var model = anim.transform; Quaternion back = transform.rotation * Quaternion.Inverse(model.rotation); Vector3 hip = Flat(root + back * (hips.position - model.position)); float k = Mathf.Lerp(1f, stride, gaitW); var still = gait != null ? gait.sets[carry].idle : null; float sunk = 0f;
        // 1. where each foot goes
        for (int i = 0; i < 2; i++)
        {
            var f = feet[i]; var o = feet[1 - i]; bool wasDown = f.down; Quaternion level = still == null ? Quaternion.identity : Quaternion.Slerp(i == 0 ? still.ql : still.qr, i == 0 ? setL : setR, gaitW); float floor = still == null ? 0f : Mathf.Lerp(i == 0 ? still.hl : still.hr, i == 0 ? sinkL : sinkR, gaitW) * s; sunk += floor * 0.5f;
            // the clip's foot, taken out of the lean, its step made longer or shorter, and levelled: on this skeleton the clips set the feet down pointing up, down or aside
            Vector3 ank = root + back * (f.ft.position - model.position); Quaternion rot = back * f.ft.rotation * Quaternion.Inverse(f.rest) * level; ank += way * (Vector3.Dot(Flat(ank) - hip, way) * (k - 1f)); Vector3 toHeel = rot * f.heel, toBall = rot * f.ball, toTip = rot * (f.ball + new Vector3(0f, 0f, 0.08f * s)), ahead = Vector3.Cross(Flat(rot * Vector3.right), up).normalized; rot *= f.rest;
            float high = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(k / 0.8f)); float hh = ank.y + toHeel.y - root.y - floor, bh = ank.y + toBall.y - root.y - floor, low = Mathf.Min(hh, bh);
            // is it standing? low, and moving over the ground much slower than the body (turning on it does not count)
            Vector3 loc = Quaternion.Inverse(transform.rotation) * (ank + toBall - root); Vector3 rel = f.known ? transform.rotation * ((loc - f.was) / dt) : Vector3.zero; f.was = loc; f.known = true; float over = Flat(rel + hv).magnitude;
            bool stand = f.step < 0f && low < (f.down ? 0.050f : 0.026f) * s && over < (f.down ? 1.1f : 0.7f) + 0.40f * v;
            if (f.step >= 0f && moving) f.step = -1f;
            bool ballNow = f.byBall ? bh < hh + 0.012f : bh < hh - 0.008f; Vector3 P = ank + (f.byBall ? toBall : toHeel), Q = ank + (ballNow ? toBall : toHeel);
            if (stand && !f.down)
            {   // set down: here it stays
                f.byBall = ballNow; f.off += Quaternion.AngleAxis(f.offYaw, up) * (Q - P) - (Q - P); f.off.y = 0f; P = Q; f.pin = P + f.off; f.pinYaw = yaw + f.offYaw; f.down = true;
            }
            else if (!stand) f.down = false;
            if (f.down)
            {
                if (f.slide != 0f) { float d = f.slide * (1f - Mathf.Exp(-34f * dt)); f.pin += way * d; f.slide = Mathf.Abs(f.slide - d) < 0.002f ? 0f : f.slide - d; }
                f.off = Flat(f.pin - P); f.offYaw = Mathf.DeltaAngle(yaw, f.pinYaw); float lim = moving ? 0.13f + 0.012f * v + Mathf.Abs(f.shift) : 0.30f, limY = moving ? 38f : 62f;
                if (f.byBall != ballNow) { Vector3 d = Q - P; f.off += Flat(Quaternion.AngleAxis(f.offYaw, up) * d - d); f.byBall = ballNow; P = Q; f.pin = P + f.off; }   // the heel comes up: now it stands on the ball
                if (f.off.magnitude > lim) { f.off = f.off.normalized * lim; f.pin = P + f.off; } if (Mathf.Abs(f.offYaw) > limY) { f.offYaw = Mathf.Sign(f.offYaw) * limY; f.pinYaw = yaw + f.offYaw; }
                // standing: when a foot is left behind or twisted it is lifted and put where the body now wants it, one after the other
                if (stillT > 0.06f && o.step < 0f && (f.off.magnitude > 0.05f * s || Mathf.Abs(f.offYaw) > 19f) && f.off.magnitude / 0.05f + Mathf.Abs(f.offYaw) / 19f >= (o.down ? o.off.magnitude / 0.05f + Mathf.Abs(o.offYaw) / 19f : 0f) - 0.01f) { f.step = 0f; f.off0 = f.off; f.yaw0 = f.offYaw; f.down = false; }
            }
            float lift = 0f;
            if (f.step >= 0f)
            {
                f.step += dt / Mathf.Lerp(0.27f, 0.19f, Mathf.Abs(spin) / 250f); float u = Mathf.Clamp01(f.step), e = u * u * (3f - 2f * u), lead = Mathf.Clamp(spin * 0.14f, -32f, 32f); Vector3 r = Flat(P - root); Vector3 to = Quaternion.AngleAxis(lead, up) * r - r;   // the body is still turning: the foot is put where it will be
                f.off = Vector3.Lerp(f.off0, to, e); f.offYaw = Mathf.LerpAngle(f.yaw0, lead, e); lift = Mathf.Sin(u * Mathf.PI) * (0.022f + 0.10f * Mathf.Min(0.35f, f.off0.magnitude + Mathf.Abs(f.yaw0) * 0.002f)) * s; if (u >= 1f) { f.step = -1f; f.down = true; f.pin = P + f.off; f.pinYaw = yaw + f.offYaw; }
            }
            else if (!f.down) { float x = Mathf.Exp(-(13f + 14f * Mathf.Clamp01(f.u)) * dt); f.off = Vector3.Lerp(way * f.shift, f.off, x); f.offYaw *= x; }
            // the ground under it
            Quaternion tw = Quaternion.AngleAxis(f.offYaw, up); Vector3 A = P + Flat(f.off) + tw * (ank - P), hp = A + tw * toHeel, bp = A + tw * toBall; f.ahead = tw * ahead; f.clear = float.MinValue; float quick = 24f; bool swing = !f.down && f.step < 0f && moving && v > 0.3f;
            if (swing)
            {   // on its way: where will it come down, and what is there? The step is led over whatever lies between, up early and down late
                if (wasDown || f.airT < 0f) { f.airT = 0f; f.g0 = f.g; f.over = 0f; } f.airT += dt; float whole = beat * (v < 2.2f ? 0.40f : 0.64f), T = Mathf.Clamp(f.swingT, whole * 0.6f, whole * 1.4f), u = Mathf.Clamp01(f.airT / T), sure = Mathf.SmoothStep(0f, 1f, (u - 0.5f) / 0.45f); f.u = u; Vector3 here = Flat(bp - f.off), aside = here - hip; aside -= way * Vector3.Dot(aside, way);
                float land = Foothold(f, Vector3.Lerp(hip + way * (f.reach * v * beat + v * Mathf.Max(0f, T - f.airT)) + aside, here, sure), f.ahead, way, root.y, ref f.shift, out float slant);   // the nearer the end, the more what counts is where the foot is
                float e = Mathf.Clamp01(land > f.g0 ? u / 0.6f : (u - 0.35f) / 0.6f); e = e * e * (3f - 2f * e); f.hold = Mathf.Lerp(f.g0, land, e); if (land < f.g0 - 0.02f && v > 2f) f.hold = Mathf.Min(f.hold, Mathf.Max(land, lineY + Climb * Vector3.Dot(Flat(bp) - Flat(root), way)) + 0.08f * s); /* running down, the back foot comes along with the body instead of staying up on its step */ f.holdTilt = slant * sure; quick = 40f;
            }
            else if (!f.down || !wasDown || f.step >= 0f || (f.at - A).sqrMagnitude > 0.09f)
            {   // set down, or feeling about while standing: what is under the heel and the ball
                if (!wasDown && f.airT > 0.05f && f.down) { f.swingT = Mathf.Lerp(f.swingT > 0f ? f.swingT : f.airT, f.airT, 0.5f); if (v > 0.8f) f.reach = Mathf.Lerp(f.reach, Mathf.Clamp(Vector3.Dot(Flat(bp - f.off) - hip, way) / (v * beat), 0f, 0.35f), 0.5f); } f.airT = -1f; f.u = 0f;
                if (!wasDown && f.down && moving) { float sl = 0f; Foothold(f, bp, f.ahead, way, root.y, ref sl, out _); f.slide = sl; f.shift += sl; hp += way * sl; bp += way * sl; }
                float gh = Floor(hp, root.y, centre), gb = Floor(bp, root.y, gh), span = Flat(bp - hp).magnitude; if (Mathf.Abs(gb - gh) < 0.085f && span > 0.05f) { f.holdTilt = Mathf.Atan2(gh - gb, span) * Mathf.Rad2Deg; f.hold = Mathf.Lerp(gh, gb, Mathf.Clamp01(Vector3.Dot(Flat(A - hp), Flat(bp - hp)) / (span * span))); } else { f.holdTilt = 0f; f.hold = Mathf.Max(gh, gb); }
            }
            f.g = Mathf.Lerp(f.g, f.hold, 1f - Mathf.Exp(-quick * dt)); f.tilt = Mathf.Lerp(f.tilt, f.holdTilt, 1f - Mathf.Exp(-24f * dt));
            f.press = Mathf.MoveTowards(f.press, f.down ? 1f : 0f, dt / 0.07f); f.lift = lift; float h = ank.y - root.y - floor; h -= f.press * low; h += Mathf.Max(0f, -(low - f.press * low)); if (!f.down) h -= Mathf.Max(0f, low) * (1f - high * Mathf.Lerp(1f, 0.45f, (f.g - o.g) / (0.16f * s)));   // stepping up, the foot only just clears the edge
            Vector3 side = tw * Quaternion.AngleAxis(yaw, up) * Vector3.right; Quaternion ti = Quaternion.AngleAxis(f.tilt, side); f.rot = ti * tw * rot; f.at = new Vector3(A.x, f.g, A.z) + ti * (up * (h + lift));
            // no part of the shoe goes through an edge on the way
            f.over *= Mathf.Exp(-(f.down ? 26f : 12f) * dt); if (swing && (Mathf.Abs(f.hold - f.g0) > 0.02f || Mathf.Abs(centre - f.g) > 0.05f)) { Vector3 tp = A + tw * toTip; f.clear = Mathf.Max(Floor(hp, root.y, -99f) - (tw * toHeel).y, Mathf.Max(Floor(bp, root.y, -99f) - (tw * toBall).y, Floor(tp, root.y, -99f) - Mathf.Lerp(Mathf.Max((tw * toTip).y, (tw * toBall).y - 0.03f * s), (tw * toTip).y, (f.u - 0.35f) / 0.3f))) + 0.012f; /* leaving the ground the toes bend: with the heel up they do not dig in */ float up2 = f.clear - f.at.y; if (up2 > f.over) f.over = Mathf.Lerp(Mathf.Max(0f, f.over), up2, 1f - Mathf.Exp((v < 2.2f ? -45f : -80f) * dt)); } f.at.y += Mathf.Max(0f, f.over);
            if (moving)
            {   // the toes stop short of a riser until they are above the edge, and the heel comes down clear of the step behind it
                Vector3 ball = f.at + tw * toBall, tip = ball + f.ahead * 0.095f * s, heel = f.at + tw * toHeel; tip.y = Mathf.Max(ball.y - 0.03f * s, f.at.y + (tw * toTip).y) + 0.045f; heel.y += 0.03f; float hit = 0f;
                if (Floor(tip, root.y, -99f) > tip.y) { hit = 0.02f; while (hit < 0.12f && Floor(tip - f.ahead * hit, root.y, -99f) > tip.y) hit += 0.02f; }
                else if (Floor(heel, root.y, -99f) > heel.y) { hit = -0.02f; while (hit > -0.12f && Floor(heel - f.ahead * hit, root.y, -99f) > heel.y) hit -= 0.02f; }
                f.back *= Mathf.Exp(-12f * dt); if (hit > 0f ? f.back < hit : hit < 0f && f.back > hit) f.back = hit; f.at -= f.ahead * f.back;
            }
            else f.back = 0f;
        }
        // 2. the pelvis: over the ground under the body, but never more than a small step above the foot that carries it: up a stair it rises once the upper foot takes the weight, going down it sinks to meet the lower one
        Foot lo = feet[0], hi = feet[1]; if (lo.g > hi.g) { lo = feet[1]; hi = feet[0]; } float loOn = Mathf.Max(lo.press, Reaching(lo));   // going down it sinks while the foot is on its way, not when it arrives
        float lowG = Mathf.Lerp(Mathf.Lerp(lo.g, hi.g, 0.8f * (1f - loOn)), Mathf.Lerp(Mathf.Lerp(hi.g, lo.g, 0.55f), lo.g, loOn), hi.press); float aim = Mathf.Min(centre, lowG + 0.09f * s);
        // running up or down stairs the body does not climb each one: it follows the line of the flight, read from the ground a little behind to a little ahead
        float mean = centre, slope = 0f; if (v > 0.5f) { float sum = centre, up2 = 0f; for (int i = -3; i <= 3; i++) if (i != 0) { float y = Floor(root + way * (0.15f * i), root.y, centre); sum += y; up2 += y * i; } mean = sum / 7f; slope = up2 / (28f * 0.15f); }
        float ease = 1f - Mathf.Exp(-14f * dt); lineY = Mathf.Abs(mean - lineY) > 0.5f ? mean : lineY + slope * v * dt + (mean - lineY - slope * v * dt) * ease; Climb = Mathf.Lerp(Climb, Mathf.Clamp(slope, -0.8f, 0.8f), ease * 0.6f);
        float fast = Mathf.InverseLerp(1.9f, 2.9f, v) * Mathf.InverseLerp(0.10f, 0.30f, Mathf.Abs(Climb)); aim = Mathf.Lerp(aim, Mathf.Min(lineY, hi.g + 0.10f * s), fast) - root.y - sunk; pelvis -= rose; pelvis = Mathf.SmoothDamp(pelvis, aim, ref pelvisV, 0.085f, 6f, dt); hips.position += up * (pelvis * feetW - LandDip * 0.25f * s);
        // 3. a standing leg that is too short pulls the hip down
        float need = 0f; foreach (var f in feet) { f.len = Vector3.Distance(f.th.position, f.sh.position) + Vector3.Distance(f.sh.position, f.ft.position); float w = f.down || f.step >= 0f ? 1f : Reaching(f); if (w <= 0f) continue; Vector3 d = f.at - f.th.position; float L = f.len * 0.997f, xz = Flat(d).magnitude; if (d.magnitude > L) need = Mathf.Max(need, w * (-d.y - Mathf.Sqrt(Mathf.Max(0f, L * L - xz * xz)))); }
        need = Mathf.Min(need, 0.15f * s); drop = Mathf.Min(Mathf.Lerp(drop, need, 1f - Mathf.Exp(-(need > drop ? 38f : 9f) * dt)), drop + 1.4f * dt); hips.position -= up * drop * feetW;
        // 4. the legs
        foreach (var f in feet)
        {
            if (!f.down)
            {   // stepping up high the leg folds only so far: the foot passes lower, just over the edge
                Vector3 d = f.at - f.th.position; float min = f.len * 0.46f, xz = Flat(d).magnitude; { float y = f.th.position.y - Mathf.Max(0.32f * f.len, Mathf.Sqrt(Mathf.Max(0f, min * min - xz * xz))); f.at.y = Mathf.Max(Mathf.Min(f.at.y, y), Mathf.Min(f.at.y, Mathf.Max(f.g - f.heel.y + 0.02f * s, f.clear))); }
            }
            // the knee bends about its own axis, but over the toes
            Vector3 hj = f.th.position, line = (Vector3.Lerp(f.ft.position, f.at, feetW) - hj).normalized, knee = Vector3.Cross(line, Quaternion.AngleAxis(f.offYaw * 0.5f, up) * (f.th.rotation * f.hinge)).normalized + f.ahead * 0.8f + transform.forward * 0.3f; Quaternion was = f.ft.rotation;
            knee = Quaternion.Inverse(transform.rotation) * knee.normalized; f.knee = feetW < 0.3f || f.knee == Vector3.zero ? knee : Vector3.Slerp(f.knee, knee, 1f - Mathf.Exp(-22f * dt)); Ik(f.th, f.sh, f.ft, Vector3.Lerp(f.ft.position, f.at, feetW), hj + transform.rotation * f.knee);
            // no further than an ankle goes and no faster than it can: some clips throw the swinging foot right over
            Quaternion shin = f.sh.rotation, want = Quaternion.Inverse(shin) * Quaternion.Slerp(was, f.rot, feetW); want = Quaternion.RotateTowards(f.bent, want, 62f); f.now = feetW < 0.05f ? want : Quaternion.RotateTowards(f.now, want, (f.down ? 1600f : 850f) * dt); f.ft.rotation = shin * f.now;
            if (f.toe && feetW > 0.5f)
            {   // the toes lie on the ground while the heel comes up
                Vector3 t = f.toe.rotation * Quaternion.Inverse(f.toeRest) * Vector3.forward, flat = Flat(t).normalized, side = Vector3.Cross(up, flat); float tip = f.toe.position.y + (f.toe.rotation * Quaternion.Inverse(f.toeRest) * new Vector3(0f, -f.toeUp, f.toeLen)).y, under = (f.down ? f.g : f.airT < 0.1f ? f.g0 : -99f) - tip; if (f.clear > float.MinValue) { Vector3 e = f.toe.position + flat * f.toeLen; under = Mathf.Max(under, Floor(e, root.y, -99f) - tip + 0.005f); }
                if (under > 0f && (f.down || f.airT >= 0f)) f.toe.rotation = Quaternion.AngleAxis(-Mathf.Min(under / f.toeLen, 0.9f) * Mathf.Rad2Deg, side) * f.toe.rotation;
            }
        }
    }

    // ---------- the trunk ----------
    // The running clips are made for games: they run doubled over (the sprint 27 degrees). A person at a steady run leans 5 to 10; more only while speeding up, and that is what Sway adds.
    float straighten;
    void Upright(Vector3 hv, float dt)
    {
        if (!Placed) return; float most = 4f + 1.1f * Mathf.Min(hv.magnitude, 7f) + Mathf.Max(0f, leanP), x = 0f;
        if (moving && !Aiming && !jumped && Grounded && !Busy && ReloadT < 0f) { Vector3 t = Quaternion.Inverse(transform.rotation) * (neck.position - hips.position); x = Mathf.Clamp(Mathf.Atan2(t.z, t.y) * Mathf.Rad2Deg - most, 0f, 24f); }
        straighten = Mathf.Lerp(straighten, x, 1f - Mathf.Exp(-7f * dt)); if (straighten < 0.2f) return; Vector3 rt = transform.right; Quaternion face = head.rotation;
        spine.rotation = Quaternion.AngleAxis(-straighten * 0.65f, rt) * spine.rotation; chest.rotation = Quaternion.AngleAxis(-straighten * 0.55f, rt) * chest.rotation; neck.rotation = Quaternion.AngleAxis(straighten * 0.5f, rt) * neck.rotation; head.rotation = Quaternion.AngleAxis(-straighten * 0.25f, rt) * face;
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
        if (Placed && !Aiming && Mathf.Abs(leanR) + Mathf.Abs(leanP) > 0.2f) { Quaternion level = Quaternion.AngleAxis(-leanR * 0.35f, transform.forward) * Quaternion.AngleAxis(-leanP * 0.35f, transform.right); neck.rotation = level * neck.rotation; head.rotation = level * head.rotation; }   // the eyes stay level while the body leans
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
    public void Jump() { if (!mocap || !anim) return; jumped = true; airT = 0.01f; if (!IsPlayer) anim.SetTrigger(aJump); }

    // ---------- footsteps ----------
    bool downL, downR; float stepAt;
    void Steps(Vector3 hv)
    {
        if (!IsPlayer && !IsCop) return; float v = hv.magnitude; if (!Grounded || v < 0.6f) { downL = downR = false; return; }
        float y = transform.position.y, lim = 0.125f * H / 1.75f; bool l = IsPlayer ? feet[0].down : ftL.position.y - y < lim, r = IsPlayer ? feet[1].down : ftR.position.y - y < lim;
        if ((l && !downL || r && !downR) && Time.time > stepAt) { stepAt = Time.time + 0.16f; Synth.At(Synth.Step(), transform.position, Mathf.Lerp(0.05f, 0.30f, v / 6f) * (IsPlayer ? 1f : 0.7f), Random.Range(0.85f, 1.1f) * (v > 4f ? 0.9f : 1f), 1.5f, 40f); }
        downL = l; downR = r;
    }
}
