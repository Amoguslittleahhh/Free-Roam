using System.Collections.Generic;
using UnityEngine;

// AI driving. A driver knows the leg he is on: the lane to the next junction and his way through it (straight on, a quarter circle to the kerb side or across the oncoming traffic). Everything else is measured along that line:
// who is ahead on it, where its stop line lies, whether there is room behind the junction. He keeps his lane (left; the kerb lane turns left, the inner lane right), follows with a time gap (Intelligent Driver Model), stops at red and at
// amber when he can, enters a junction only when he can leave it, waits in its middle for a gap when he turns across oncoming traffic, goes round what will not move and lets others in who have to.
// The same rules run in _work/traffic/sim.py, where jams were hunted: 27-28 km/h with 34 cars, no wait over 31 s, no gridlock in 30 minutes.
// A police driver in a chase picks turns toward its target, runs red lights with the siren on and closes in directly when near.
public interface IRoute { Vector3 Next(Vector3 junction, Vector3 dir); }   // the way out of a junction reached in direction dir

public class Driver : MonoBehaviour
{
    public const float STOP = 17.3f;   // where bumpers stop: metres before the junction's centre (the zebra begins at 15.5, the line is painted at 16.8 to 17.1)
    public Vehicle v; public Human person;
    public bool Police, Chasing, Fleeing; public Vector3 Target;
    public float Cruise = 13.9f;   // 50 km/h, the default urban limit
    public bool Waiting;           // the car is on the road, the person at the wheel is built in a later frame (both at once made one long frame)
    [System.NonSerialized] public IRoute Route; [System.NonSerialized] public bool KerbLane;   // Route: where to (taxis, buses), null = wherever; KerbLane: keeps to the lane of the bus stops when he can
    public enum Why : byte { Go, Signal, Box, Room, Yield, Queue, Person, LetIn, Halt }   // why he stands
    [System.NonSerialized] public bool Hold, Escort, Urgent;       // Hold: stands still for the moment; Escort: police or army without a siren; Urgent: ambulance or fire engine on a call (lights and siren, carefully over red)
    [System.NonSerialized] public Why Reason; [System.NonSerialized] public Traffic.Body Leader; [System.NonSerialized] public int Wants = -1;   // Wants: the lane he has to get into and cannot
    [System.NonSerialized] public float Stuck;                      // seconds he has stood without a halt of his own
    public float Blocked, DbgVt, DbgGap;

    // the leg: junction ahead, direction, kerb side; u = metres of the car's middle past the junction's centre along the way (negative: before it)
    Vector3 J, dir, S, nd; int lane, turn; float goal, line, u, E0 = 12f, R, arc, end; bool looked, round;   // goal: metres beside the road's centre he wants to be at; line: where he is steering now
    float acc, refV, still, stuck, reverseUntil, boxT, blockT, honkAt, personT; int honks, tick, id; Traffic.Body me; Vector3? halt; bool halted; float haltX;
    static int turns; static readonly int[] ways = new int[3];
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { turns = 0; }   // Domain Reload can be off: statics would keep destroyed objects from the last Play

    public Vector3 Junction => J; public Vector3 Heading => dir; public int Turn => turn; public bool Halted => halted; public float ToJunction => -u;
    public int Blink => halt.HasValue ? 1 : Mathf.Abs(goal - line) > 0.6f && !round ? (goal > line ? 1 : -1) : Wants >= 0 ? (Wants == 1 ? 1 : -1) : turn != 0 && u > -42f && u < end ? turn : 0;   // the indicator: 1 left, -1 right

    void Update() { if (Waiting && Budget.Free) TakeSeat(); }
    public void TakeSeat()
    {
        Waiting = false; if (person != null || !v || v.Wrecked || v.PlayerDriving) return;
        var look = Human.RandomLook(); if (Police) { look.cop = true; look.top = new Color(0.12f, 0.16f, 0.3f); look.bottom = new Color(0.1f, 0.12f, 0.2f); }
        person = Human.Create(v.transform, v.DriverSeat(), look, Police ? "Officer" : "Driver");
        person.transform.rotation = v.transform.rotation; person.Seated = true; person.IsCop = Police;
        v.driver = person; Peds.Watch(person);
    }
    // the chase is over: back to an ordinary drive at an ordinary speed
    public void StandDown() { Chasing = false; Police = false; Cruise = Random.Range(12.5f, 15f); if (v) v.SirenOn = v.Siren = false; }

    public void Init(Vector3 heading, float laneOff)
    {
        v = GetComponent<Vehicle>(); v.ai = this; id = turns++; tick = id & 7; me = v.Road; E0 = v.S.L > 8f ? 10f : 12f; dir = heading; S = City.KeepSide(dir); lane = laneOff > City.LANE ? 1 : 0; goal = line = Lane(lane);
        Vector3 p = transform.position; bool alongX = Mathf.Abs(dir.x) > 0.5f; float sgn = alongX ? dir.x : dir.z, a = alongX ? p.x : p.z;
        int k = sgn > 0 ? Mathf.CeilToInt((a + City.HALF) / City.P) : Mathf.FloorToInt((a + City.HALF) / City.P); float jc = City.Road(Mathf.Clamp(k, 0, City.N)), cross = alongX ? City.Road(City.NearestRoad(p.z)) : City.Road(City.NearestRoad(p.x));
        J = alongX ? new Vector3(jc, 0, cross) : new Vector3(cross, 0, jc); u = Vector3.Dot(Flat(p - J), dir); refV = v.Velocity.magnitude; Plan();
    }

    // ---------- the way ----------
    static float Lane(int l) => City.LANE * (l == 0 ? 0.5f : 1.5f);
    static bool Inside(Vector3 j) => Mathf.Abs(j.x) <= City.HALF + 0.1f && Mathf.Abs(j.z) <= City.HALF + 0.1f;
    static Vector3 Flat(Vector3 a) { a.y = 0; return a; }
    Vector3 Out(int t) => t == 0 ? dir : t == 1 ? S : -S;
    // where may one go from this lane? straight on or to its own side; at the edge of the city whatever is left
    int Ways(int l)
    {
        int n = 0; bool fw = Inside(J + dir * City.P), le = Inside(J + S * City.P), ri = Inside(J - S * City.P); if (fw) ways[n++] = 0; if (l == 1 && le) ways[n++] = 1; if (l == 0 && ri) ways[n++] = -1;
        if (n == 0) ways[n++] = le ? 1 : -1; return n;
    }
    void Plan()
    {
        looked = false; int n = Ways(lane); turn = n > 1 && Random.value < 0.22f ? ways[1] : ways[0]; Wants = -1;
        if (Chasing) { float best = float.MaxValue; for (int t = -1; t <= 1; t++) { if (!Inside(J + Out(t) * City.P)) continue; float d = (J + Out(t) * City.P - Target).sqrMagnitude; if (d < best) { best = d; turn = t; } } }
        else if (Route != null) { Vector3 to = Route.Next(J, dir); int t = Vector3.Dot(to, dir) > 0.5f ? 0 : Vector3.Dot(to, S) > 0.5f ? 1 : -1; if (Inside(J + Out(t) * City.P)) turn = t; }
        Curve();
    }
    // the quarter circle for the lane he is in
    void Curve()
    {
        nd = Out(turn); if (turn == 0) { end = 12f; arc = 0f; return; }
        R = Mathf.Max(3f, E0 - turn * line); arc = R * Mathf.PI * 0.5f; end = -E0 + arc;
    }
    bool RightLane(int l) => turn == 0 || (turn == 1) == (l == 1) || !Inside(J + dir * City.P) && !Inside(J + Out(l == 1 ? 1 : -1) * City.P);

    float Drift => Mathf.Min(0.45f, 1.3f / Mathf.Max(1f, refV));   // metres sideways for a metre ahead
    float LineAt(float x) => Mathf.MoveTowards(line, goal, Mathf.Max(0f, x - u) * Drift);
    // the point x metres along the leg, and the direction there
    public Vector3 At(float x, out Vector3 d)
    {
        if (turn == 0 || x <= -E0) { d = dir; return J + dir * x + S * LineAt(x); }
        Vector3 C = J - dir * E0 + S * line + nd * R; float q = x + E0;
        if (q < arc) { float th = q / R, c = Mathf.Cos(th), s = Mathf.Sin(th); d = dir * c + nd * s; return C - nd * (R * c) + dir * (R * s); }
        d = nd; return C + dir * R + nd * (q - arc);
    }
    // where a point lies along the leg, and how far beside the line
    float Along(Vector3 p, out float lat)
    {
        float rx = p.x - J.x, rz = p.z - J.z, al = rx * dir.x + rz * dir.z; if (turn == 0 || al < -E0 && u < -E0) { lat = rx * S.x + rz * S.z - LineAt(al); return al; }
        Vector3 C = J - dir * E0 + S * line + nd * R; float cx = p.x - C.x, cz = p.z - C.z, f = cx * dir.x + cz * dir.z, w = -(cx * nd.x + cz * nd.z);
        if (f >= 0f && w >= 0f) { lat = Mathf.Sqrt(f * f + w * w) - R; return -E0 + Mathf.Atan2(f, w) * R; }
        if (w < 0f) { lat = f - R; return -E0 + arc - w; }
        lat = w - R; return -E0 + f;
    }
    void NextLeg() { J += nd * City.P; u = u - end - (City.P - 12f); if (turn != 0) { dir = nd; S = City.KeepSide(dir); u = Vector3.Dot(Flat(v.Place - J), dir); } round = false; goal = Lane(lane); Plan(); }

    // ---------- orders ----------
    // pull in at the kerb beside this spot (when the leg reaches it) and wait there until GoOn
    public void StopAt(Vector3 at) { halt = at; halted = false; }
    public void GoOn() { halt = null; halted = false; if (!round) goal = Lane(lane); }
    public void Replan() { if (u < -STOP) Plan(); }
    // the lane beside a spot: the direction traffic runs there
    public bool Passes(Vector3 at) { float x = Vector3.Dot(Flat(at - J), dir); return Mathf.Abs(Vector3.Dot(Flat(at - J), S) - City.ROAD * 0.5f) < 5f && x > u + 6f && x < -STOP; }

    // ---------- every physics step ----------
    void FixedUpdate()
    {
        if (v == null || v.Wrecked || (person == null && !Waiting) || (person != null && person.Dead)) { if (v) v.Pedals(0f, 1f, 0f, false); enabled = false; return; }
        if (v.PlayerDriving) { Destroy(this); return; }
        using var span = Hitch.Span("drivers");
        float dt = Time.fixedDeltaTime; Vector3 pos = v.Place, fw = v.Ahead; float speed = Vector3.Dot(v.Velocity, fw), half = v.S.wheelbase * 0.5f;
        // where am I on the leg? The rear wheels follow the line
        float x = Along(pos - fw * half, out float lat); u = x + half; if (x > end) { NextLeg(); x = Along(pos - fw * half, out lat); u = x + half; }
        if (u < -E0 || turn == 0) { lat += LineAt(x); line = Mathf.MoveTowards(line, goal, Mathf.Min(1.3f, Mathf.Max(0f, speed) * 0.45f) * dt); if (Mathf.Abs(lat - line) > 1.3f) line = Mathf.Clamp(lat, -5.4f, 6.2f); if (u < -E0) Curve(); }
        // a chase across anything goes after a car only; for somebody on foot the police stay on the road and stop near by, where the crew gets out (they used to drive onto the square, into him and their own colleague)
        float near = Chasing ? (pos - Target).sqrMagnitude : 1e9f; bool afoot = Chasing && !(Player.I && Player.I.car), direct = !afoot && near < 40f * 40f;
        if ((++tick & (Traffic.Far(pos) ? 7 : 3)) == 0) { float step = (Traffic.Far(pos) ? 8f : 4f) * dt; if (direct) Pursue(pos, fw, speed); else Decide(pos, fw, speed, step); }
        if (afoot && near < 30f * 30f && (turn == 0 || u < -E0)) { acc = Mathf.Min(acc, speed > 0.3f ? -6f : -1f); refV = Mathf.Min(refV, Mathf.Max(0f, speed)); }

        if (Hold) { acc = Mathf.Min(acc, speed > 0.3f ? -4.5f : -1f); refV = Mathf.Min(refV, Mathf.Max(0f, speed)); }

        // steering: pure pursuit from the rear axle, delta = atan(2 L sin(alpha) / Ld)
        float Ld = turn != 0 && u > -E0 - 6f ? 4f + 0.4f * Mathf.Abs(speed) : 5f + 0.7f * Mathf.Abs(speed); Vector3 aim = direct ? Target : At(x + Ld, out _), to = aim - pos + fw * half, local = new Vector3(to.x * fw.z - to.z * fw.x, 0f, to.x * fw.x + to.z * fw.z);
        float alpha = Mathf.Atan2(local.x, Mathf.Max(local.z, 0.1f)), delta = Mathf.Atan(2f * v.S.wheelbase * Mathf.Sin(alpha) / Mathf.Max(local.magnitude, 1f)) * Mathf.Rad2Deg, steer = Mathf.Clamp(delta / (v.S.maxSteerDeg / (1f + speed * speed / 600f)), -1f, 1f); if (local.z < 0f) steer = Mathf.Sign(local.x);

        // held up by something that is not on the line (a pole, a wall, a car on its roof): back up a little
        stuck = Mathf.Abs(speed) < 0.25f && acc > 0.5f && !halted ? stuck + dt : 0f; if (stuck > 3f) { reverseUntil = Time.time + 1.6f; stuck = 0f; }
        if (Time.time < reverseUntil)
        {
            refV = 0f; if (!Traffic.ClearBehind(this)) { reverseUntil = 0f; }
            else if (v.Kinematic) { v.Glide(-1.2f, 0f, dt); return; }
            else { v.Reverse = true; v.Pedals(speed > -1.6f ? 0.35f : 0f, 0f, -steer * 0.6f, false); return; }
        }
        v.Reverse = false; if (v.Kinematic) { refV = Mathf.Max(0f, refV + acc * dt); v.Glide(refV, delta, dt); }
        else
        {   // the pedals follow a speed that runs ahead of the car by what he wants to gain
            refV = Mathf.Clamp(refV + acc * dt, Mathf.Max(0f, speed - 0.4f), speed + 1.7f); float err = refV - speed, brake = acc < -0.35f ? Mathf.Clamp01(-acc / 9f) : 0f; if (speed < 0.35f && acc <= 0.05f) { brake = Mathf.Max(brake, 0.4f); refV = 0f; }
            v.Pedals(acc > -0.35f ? Mathf.Clamp(err * (Chasing ? 0.8f : 0.35f), 0f, Chasing ? 1f : 0.55f) : 0f, brake, steer, false);
        }
        if (Urgent) v.SirenOn = v.Siren = !halted; else if (Police && !Escort) v.SirenOn = v.Siren = Chasing;
        if (person != null) person.Wheel = v;
        still = Mathf.Abs(speed) < 0.3f ? still + dt : 0f; Stuck = halted || Mathf.Abs(speed) > 0.6f ? 0f : Stuck + dt; DbgVt = refV; Blocked = blockT;
    }

    // the desired acceleration behind a leader 'gap' metres ahead that moves at vl along the same line (gap < 0: free road)
    static float Follow(float speed, float v0, float gap, float vl, float s0 = 2f, float T = 1.2f)
    {
        float r = speed / Mathf.Max(v0, 0.1f), f = 1f - r * r * r * r; const float A = 1.8f, B = 2.5f; if (gap < 0f) return Mathf.Max(A * f, -3f);
        float want = s0 + Mathf.Max(0f, speed * T + speed * (speed - vl) / (2f * Mathf.Sqrt(A * B))), q = want / Mathf.Max(gap, 0.1f); return A * (f - q * q);
    }
    // close to the target: straight at it, as fast as the distance allows
    void Pursue(Vector3 pos, Vector3 fw, float speed)
    {
        float vt = Mathf.Clamp(Vector3.Distance(pos, Target) * 0.6f, 0f, 22f); Leader = null; Reason = Why.Go; float best = 60f, hl = v.S.L * 0.5f;
        foreach (var b in Traffic.Bodies()) { if (b == me || b.v && b.v.PlayerDriving) continue; Vector3 r = b.p - pos; float a = r.x * fw.x + r.z * fw.z, s = r.x * fw.z - r.z * fw.x; if (a > 0f && Mathf.Abs(s) < v.S.W * 0.5f + b.hw + 0.3f) best = Mathf.Min(best, a - hl - b.hl); }
        foreach (var w in Traffic.Feet()) { if (w.player) continue; Vector3 r = w.p - pos; float a = r.x * fw.x + r.z * fw.z, s = r.x * fw.z - r.z * fw.x; if (a > 0f && Mathf.Abs(s) < v.S.W * 0.5f + 0.5f) best = Mathf.Min(best, a - hl); }
        vt = Mathf.Min(vt, Mathf.Sqrt(Mathf.Max(0f, 8f * (best - 2f)))); acc = Mathf.Clamp((vt - speed) * 1.5f, -8f, 5f); DbgGap = best;
    }

    // ---------- looking around: 25 times a second, a different physics step for each driver ----------
    void Decide(Vector3 pos, Vector3 fw, float speed, float step)
    {
        me = v.Road; var all = Traffic.Bodies(); float hl = v.S.L * 0.5f, hw = v.S.W * 0.5f, sp = Mathf.Max(0f, speed), v0 = Chasing ? Cruise : Cruise * Weather.PaceAt(pos);   /* (WORK: wet roads) */ Reason = Why.Go;
        if (round) v0 = Mathf.Min(v0, 4.5f);
        // corners at a comfortable 2.4 m/s2 sideways
        float vc = turn == 0 ? 99f : Mathf.Max(3.6f, Mathf.Sqrt(2.4f * R)) + (Chasing ? 3f : 0f), before = -E0 - u; if (turn != 0 && u < end && before < 0f) v0 = Mathf.Min(v0, vc);

        // who is ahead on my line?
        Leader = null; float gap = Ahead(all, 0.35f, 45f, out Leader, out float vl); bool dead = Leader != null && Leader.dead, passable = dead || Leader != null && Leader.Halting;
        acc = Follow(sp, v0, gap, vl, dead && Mathf.Abs(goal - line) < 0.3f && !round ? 8f : 2f); if (gap >= 0f && gap < 9f && sp < 1f) Reason = Why.Queue; DbgGap = gap;
        if (turn != 0 && before > 0f && sp > vc) { float need = (sp * sp - vc * vc) / (2f * Mathf.Max(before, 1f)); if (need > 1.2f) acc = Mathf.Min(acc, -need); }

        // people on the road, where they are now and where they will be in a moment
        float pg = PersonAhead(hl, hw, sp, out bool standing, out bool him); if (pg >= 0f) { acc = Mathf.Min(acc, Follow(sp, v0, Mathf.Max(pg, 0.05f), 0f, 1.8f, 0.8f)); if (sp < 1f && pg < 7f) Reason = Why.Person; }
        personT = pg >= 0f && pg < 6f && sp < 0.4f ? personT + step : 0f;

        // the junction
        float dl = -u - hl - STOP; bool fw0 = dl > -0.5f; int ax = Mathf.Abs(dir.x) > 0.5f ? 0 : 1;   // dl: bumper to stop line
        if (!Chasing)
        {
            if (fw0) Signals.Coming(ax, J, Mathf.Max(0f, dl) / Mathf.Max(sp, 6f)); if (Reason == Why.Go && Inside(J + nd * City.P) && !halt.HasValue) Signals.Coming(Mathf.Abs(nd.x) > 0.5f ? 0 : 1, J + nd * City.P, (dl + City.P) / Mathf.Max(sp, 6f) + (turn == 0 ? 0f : 1.5f));
            if (fw0 && dl < 45f)
            {
                var sig = Signals.State(ax, J); Why w = Why.Go; if (Urgent && sig != City.Sig.Green) { v0 = Mathf.Min(v0, 6f); acc = Mathf.Min(acc, Follow(sp, v0, gap, vl)); if (dl < 14f && Crossed(all, hl, hw)) w = Why.Box; } else if (sig == City.Sig.Red || sig == City.Sig.Amber && dl > sp * sp / 6f + 0.5f) w = Why.Signal; else if (dl < 14f) { if (Crossed(all, hl, hw)) w = Why.Box; else if (!Room(all, hl)) w = Why.Room; else if (Route != null && !RightLane(lane) && still < 8f) w = Why.LetIn; }
                if (w != Why.Go) { acc = Mathf.Min(acc, Follow(sp, v0, Mathf.Max(dl + 0.8f, 0.05f), 0f, 0.8f)); if (sp < 1f) Reason = w; }
                else if (Route != null && dl < 1f && !RightLane(lane)) { int n = Ways(lane); turn = ways[0]; Curve(); }   // nobody let him over: the way goes on from another street
            }
            else if (turn == -1 && u < -E0 + arc * 0.5f)
            {   // in the middle, waiting for a gap in the oncoming traffic: the bumper 6.5 m before the centre
                float dy = -u - hl - 6.5f; if (dy > -1f && Oncoming(all)) { acc = Mathf.Min(acc, Follow(sp, v0, Mathf.Max(dy + 0.6f, 0.05f), 0f, 0.6f)); if (sp < 1f) Reason = Why.Yield; }
            }
        }

        // an order to pull in at the kerb
        if (halt.HasValue && u < -E0)
        {
            float hx = Vector3.Dot(Flat(halt.Value - J), dir), beside = Vector3.Dot(Flat(halt.Value - J), S); haltX = Mathf.Min(hx, -STOP - hl);
            if (beside > 3f && beside < City.ROAD * 0.5f + 4f && hx > -City.P + 10f && hx < -STOP + 4f && u < haltX + 3f)
            {
                float d = haltX - u; if (lane == 0) { Wants = 1; if (d < 40f) acc = Mathf.Min(acc, Follow(sp, v0, Mathf.Max(d - 9f, 0.05f), 0f, 1f)); }
                else { if (d < 26f) goal = City.ROAD * 0.5f - hw - 0.3f; acc = Mathf.Min(acc, Follow(sp, v0, Mathf.Max(d + 0.9f, 0.05f), 0f, 0.9f)); if (d < 0.8f && sp < 0.15f) halted = true; }
                if (halted) { Reason = Why.Halt; acc = Mathf.Min(acc, -1f); }
            }
        }

        // lanes
        if (!round && Mathf.Abs(goal - line) < 0.4f && u > -City.P + 13f && u < -E0 && !halted)
        {
            int want = -1; if (Route != null && !RightLane(lane) && !Chasing) want = turn == 1 ? 1 : 0; else if (halt.HasValue && Wants == 1 && lane == 0) want = 1; else if (passable && gap < 35f) want = 1 - lane; else if (KerbLane && lane == 0 && turn == 0 && dl > 6f) want = -2; else if (!looked && Route == null && !Chasing && dl > 12f && u > -38f) { looked = true; if (Random.value < 0.2f) want = -2 - lane; }
            bool must = want >= 0; if (want < -1) want = 1 - (-2 - want); Wants = must ? want : -1;
            if (want >= 0 && (dl > 2f || !must || passable) && Free(all, want, hl, hw, sp)) { lane = want; goal = Lane(lane); Wants = -1; if (Route == null && !Chasing) { int n = Ways(lane); bool ok = false; for (int i = 0; i < n; i++) ok |= ways[i] == turn; if (!ok) turn = ways[0]; } Curve(); }
            else if (must && passable && still > 3f && gap < 6f && reverseUntil < Time.time && Traffic.ClearBehind(this)) reverseUntil = Time.time + 1.8f;   // too close to pull out: a little back first
        }
        else if (round && (Leader == null || gap > 14f) && personT <= 0f && Clear(all, Lane(lane), hl, hw, -3f, 12f)) { round = false; goal = Lane(lane); }
        // both lanes shut, or somebody who will not leave the road: slowly past, where there is room
        if (!round && u < -E0 && dl > -0.5f && (still > (Chasing ? 1f : 7f) && Leader != null && passable && gap < 14f || personT > 9f) || Chasing && !round && Leader != null && gap < 18f && vl < sp - 3f) GoRound(all, hl, hw, pg >= 0f && (gap < 0f || pg < gap) ? pg : gap);

        // somebody beside and ahead of me has to come over: one is let in
        if (u < -E0 && sp < 9f && Wants < 0)
            foreach (var b in all) { var o = b.d; if (!o || o == this || o.Wants != lane || o.lane == lane || b.stand < 1.2f || (o.J - J).sqrMagnitude > 1f || Vector3.Dot(o.dir, dir) < 0.9f) continue; float a = o.u - u; if (a < hl || a > 24f) continue; acc = Mathf.Min(acc, Follow(sp, v0, Mathf.Max(a - hl - b.hl - 1f, 0.1f), 0f)); if (sp < 0.5f && Reason == Why.Go) Reason = Why.LetIn; }

        // knots: two who wait for each other, or somebody caught in the middle of the junction. The first by number goes, slowly, if it fits
        boxT = sp < 0.3f && dl < -0.5f && u < end + 5f ? boxT + step : 0f; bool knot = still > 2f && Leader?.d && Leader.d.Leader == me && id < Leader.d.id;
        if ((boxT > 8f || knot) && Reason != Why.Person && !halted) { float g = Ahead(all, 0.04f, 12f, out var L2, out _); if (g < 0f || g > 1f || knot && L2 != Leader) acc = sp < 2f ? 0.9f : 0f; }
        // bumper to bumper in the middle, nose against nose: neither can go on. The later one by number backs off a little, or after a while whoever has room behind him (without this two cars that had touched stood there for good, and the jam grew behind them: _work/traffic/sim.py, 2 runs of 6)
        bool locked = still > 5f && Leader?.d && Leader.d.Leader == me && (id > Leader.d.id || still > 9f); if ((locked && gap >= 0f && gap < 1f || boxT > 15f && gap >= 0f && gap < 0.6f) && !halted && !Hold && Reason != Why.Person && Time.time > reverseUntil && Traffic.ClearBehind(this)) reverseUntil = Time.time + 2f;

        acc = Mathf.Clamp(acc, -8f, Chasing ? 5f : 2.2f); Horn(pos, sp, gap, him, step);
    }

    // the nearest thing on my line within reach: free metres to it (-1: nothing) and its speed along the line
    float Ahead(List<Traffic.Body> all, float margin, float reach, out Traffic.Body who, out float vl)
    {
        who = null; vl = 0f; float best = float.MaxValue, hl = v.S.L * 0.5f, hw = v.S.W * 0.5f, far = reach + 8f; Vector3 pos = v.Road.p, on = dir;
        foreach (var b in all)
        {
            if (b == me || Mathf.Abs(b.p.x - pos.x) > far || Mathf.Abs(b.p.z - pos.z) > far) continue;
            for (int i = -1; i <= 1; i++)
            {
                Vector3 q = b.p + b.f * (b.hl * i); float a = Along(q, out float l) - u; if (a <= 0.3f || Mathf.Abs(l) > hw + b.hw + margin) continue; At(u + a, out Vector3 d);
                float c = Mathf.Abs(b.f.x * d.z - b.f.z * d.x); if (Mathf.Abs(l) > hw + b.hw * Mathf.Sqrt(Mathf.Max(0f, 1f - c * c)) + margin) continue; float g = a - hl - b.hw * c; if (g > reach || g < -hl) continue; if (g < best) { best = g; who = b; on = d; }
            }
        }
        if (who == null) return -1f; vl = Mathf.Max(0f, who.vel.x * on.x + who.vel.z * on.z); return Mathf.Max(best, 0f);
    }
    float PersonAhead(float hl, float hw, float sp, out bool standing, out bool him)
    {
        standing = him = false; float best = -1f, reach = 6f + sp * 2.2f + hl; Vector3 pos = v.Road.p;
        foreach (var w in Traffic.Feet())
        {
            if (Mathf.Abs(w.p.x - pos.x) > reach || Mathf.Abs(w.p.z - pos.z) > reach) continue; if (Chasing && w.player) continue;
            for (int i = 0; i < 2; i++)
            {
                if (i == 1 && w.vel.sqrMagnitude < 0.1f) break; float a = Along(i == 0 ? w.p : w.p + w.vel * 1.1f, out float l) - u; if (a < hl * 0.8f || a > reach || Mathf.Abs(l) > hw + (i == 0 ? 0.55f : 0.3f)) continue;
                float g = Mathf.Max(0f, a - hl); if (best < 0f || g < best) { best = g; standing = w.vel.sqrMagnitude < 0.2f; him = w.player; } break;
            }
        }
        return best;
    }
    // is the other lane free beside me, before and behind? (who is on his way into it counts, too)
    bool Free(List<Traffic.Body> all, int l, float hl, float hw, float sp)
    {
        float lo = Lane(l); foreach (var b in all)
        {
            if (b == me) continue; float rx = b.p.x - J.x, rz = b.p.z - J.z, a = rx * dir.x + rz * dir.z - u; if (Mathf.Abs(a) > 60f) continue; float la = rx * S.x + rz * S.z, lb = la; if (Mathf.Abs(la) > 9f) continue;
            if (b.d && Vector3.Dot(b.d.u > -b.d.E0 ? b.d.nd : b.d.dir, dir) > 0.9f && Mathf.Abs(la) < 7.5f) lb = b.d.goal; if (Mathf.Min(la, lb) - lo > hw + b.hw + 0.3f || lo - Mathf.Max(la, lb) > hw + b.hw + 0.3f) continue;
            float ov = b.vel.x * dir.x + b.vel.z * dir.z, g = Mathf.Abs(a) - hl - b.hl * Mathf.Max(0.5f, Mathf.Abs(b.f.x * dir.x + b.f.z * dir.z)); if (a >= 0f ? g < (b.dead || b.Halting ? 12f : 3f + Mathf.Max(0f, sp - ov) * 1.5f) : g < 2f + Mathf.Max(0f, ov - sp) * 2f + ov * 0.3f) return false;
        }
        return true;
    }
    // is the strip at 'off' metres beside the road's centre free from 'from' behind me to 'to' ahead?
    bool Clear(List<Traffic.Body> all, float off, float hl, float hw, float from, float to)
    {
        foreach (var b in all) { if (b == me) continue; float rx = b.p.x - J.x, rz = b.p.z - J.z, a = rx * dir.x + rz * dir.z - u, al = Mathf.Abs(b.f.x * dir.x + b.f.z * dir.z), ex = b.hl * al + b.hw * (1f - al), ey = b.hw * al + b.hl * (1f - al); if (a + ex < from - hl || a - ex > to + hl) continue; if (Mathf.Abs(rx * S.x + rz * S.z - off) < hw + ey + 0.2f) return false; }
        foreach (var w in Traffic.Feet()) { float rx = w.p.x - J.x, rz = w.p.z - J.z, a = rx * dir.x + rz * dir.z - u; if (a > from - hl && a < to + hl && Mathf.Abs(rx * S.x + rz * S.z - off) < hw + 0.6f) return false; }
        return true;
    }
    static readonly float[] sides = { 5.25f, 1.75f, 3.5f, 6f, 0.4f, -1.75f, -3f };
    void GoRound(List<Traffic.Body> all, float hl, float hw, float gap)
    {
        float to = Mathf.Max(gap, 0f) + 9f; foreach (float o in sides)
        {
            float off = Mathf.Min(o, City.ROAD * 0.5f - hw - 0.15f); if (Mathf.Abs(off - line) < 0.8f || !Clear(all, off, hl, hw, 0f, to)) continue;
            if (off < hw + 0.3f)
            {   // over the middle line only while nobody comes
                bool comes = -u - to < STOP; foreach (var b in all) { if (b == me) continue; float rx = b.p.x - J.x, rz = b.p.z - J.z, a = rx * dir.x + rz * dir.z - u, l = rx * S.x + rz * S.z; if (a > 0f && a < 75f && l < 0.5f && l > -7f && b.vel.x * dir.x + b.vel.z * dir.z < -1f) { comes = true; break; } } if (comes && !Chasing) continue;
            }
            goal = off; round = true; personT = 0f; return;
        }
    }
    // is somebody in the middle whose way crosses mine, or about to run in late?
    bool Crossed(List<Traffic.Body> all, float hl, float hw)
    {
        foreach (var b in all)
        {
            float rx = b.p.x - J.x, rz = b.p.z - J.z; if (b == me || Mathf.Abs(rx) > 45f || Mathf.Abs(rz) > 45f) continue; var o = b.d && b.d.enabled && (b.d.J - J).sqrMagnitude < 1f ? b.d : null; Vector3 od = o ? o.dir : b.f; float same = od.x * dir.x + od.z * dir.z; if (same > 0.75f) continue;   // comes the way I come: he is a leader or not in my way
            if (Mathf.Abs(rx) < 17f + b.hl && Mathf.Abs(rz) < 17f + b.hl)
            {
                if (o && -o.u - b.hl > STOP - 0.5f || same < -0.75f && turn == -1) continue;   // still behind his line; oncoming: that is settled in the middle
                for (int i = -1; i <= 1; i++) if (Hits(b.p + b.f * (b.hl * i), hl, hw)) return true;
                if (o) { float left = same < -0.75f && o.turn == -1 ? b.speed * 1.5f : (o.turn == 0 ? 17f : o.end + 5f) - o.u; for (float x = 0f; x < left; x += 3f) if (Hits(o.At(o.u + b.hl + x, out _), hl, hw)) return true; }
                else for (int i = 1; i <= 3; i++) if (Hits(b.p + b.f * b.hl + b.vel * (0.5f * i), hl, hw)) return true;
            }
            else if (Mathf.Abs(same) < 0.5f && b.speed > 4f)
            {   // too fast to stop any more
                float to = -(rx * b.f.x + rz * b.f.z), dd = to - b.hl - STOP; if (to <= 0f || to > 40f || Mathf.Abs(rx * b.f.z - rz * b.f.x) > 7f || dd >= b.speed * b.speed / 9f) continue;
                if (Signals.State(Mathf.Abs(b.f.x) > 0.5f ? 0 : 1, J) != City.Sig.Red || dd <= 2f + b.speed * b.speed / 12f) return true;
            }
        }
        return false;
    }
    bool Hits(Vector3 q, float hl, float hw) { float a = Along(q, out float l) - u; return a > hl && a < -u + 16f + hl && Mathf.Abs(l) < hw + 1.25f; }
    // is there room for me behind the junction, or will there be when I get there?
    bool Room(List<Traffic.Body> all, float hl)
    {
        float need = 2f * hl + 1.5f, clear = turn == 0 ? 16f : end + 4f; foreach (var b in all)
        {
            float rx = b.p.x - J.x, rz = b.p.z - J.z; if (b == me || Mathf.Abs(rx) > 50f || Mathf.Abs(rz) > 50f || b.dead || b.f.x * nd.x + b.f.z * nd.z < 0.5f) continue;
            float a = Along(b.p - b.f * b.hl, out float l); if (Mathf.Abs(l) > 1.6f || a - u < 5f) continue; a += b.speed * 2f + b.speed * b.speed / 6f; if (a < clear + need) return false;
        }
        return true;
    }
    bool Oncoming(List<Traffic.Body> all)
    {
        foreach (var b in all)
        {
            if (b == me || b.f.x * dir.x + b.f.z * dir.z > -0.8f) continue; float rx = b.p.x - J.x, rz = b.p.z - J.z, to = rx * dir.x + rz * dir.z - b.hl; if (to < -4f - 2f * b.hl || to > 70f || Mathf.Abs(rx * S.x + rz * S.z) > 7f) continue;   // to: his bumper before the centre
            var o = b.d && b.d.enabled ? b.d : null; if (o) { bool here = (o.J - J).sqrMagnitude < 1f; if (!here && to > 0f || here && o.turn == -1) continue; }
            float dd = to - STOP; int ax = Mathf.Abs(b.f.x) > 0.5f ? 0 : 1; if (dd > 0f)
            {
                var g = Signals.State(ax, J); if (g == City.Sig.Red && dd > b.speed * b.speed / 9f || g == City.Sig.Amber && dd > b.speed * b.speed / 6f || b.speed < 0.5f && (dd > 8f || b.stand > 3f && Signals.GreenFor(ax, J) > 3f)) continue;
            }
            else if (b.speed < 0.3f && b.stand > 3f && boxT > 4f) continue;
            if ((to - 2f) / Mathf.Max(b.speed, 3f) < 4.2f - Mathf.Min(2f, boxT * 0.1f)) return true;
        }
        return false;
    }

    // The horn is for somebody who has no reason to stand: the first at a light that has long been green, or somebody in the road. Once, perhaps twice; never for a queue.
    void Horn(Vector3 pos, float sp, float gap, bool him, float step)
    {
        if (sp > 2f) { honks = 0; blockT = 0f; return; } if (Police || halted || sp > 0.4f) return; bool cause = Reason == Why.Person && him && personT > 0f || Reason == Why.Queue && Leader != null && gap >= 0f && gap < 9f && Leader.Dawdles;
        if (!cause) { blockT = Mathf.Max(0f, blockT - step); return; }
        blockT += step; if (blockT < 3.5f || honks >= 2 || Time.time < honkAt) return; honkAt = Time.time + Random.Range(6f, 10f); if (Traffic.Horn(pos)) honks++;
    }
}

// Keeps a believable amount of traffic around the player: cars appear on lanes beyond about 90 m (out of view when possible) and are removed beyond ~280 m.
public static class Traffic
{
    public static Transform Root;
    public static int Target = 34;
    static float timer, parkTimer; static int parkNext;
    public static bool Rush;                          // the loading screen is up: fill the streets as fast as one per frame allows
    public static bool Full { get; private set; }     // as many cars as there should be
    static readonly HashSet<int> parkedSpots = new HashSet<int>();
    static readonly Dictionary<Vehicle, int> spotOf = new Dictionary<Vehicle, int>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics()
    {   // Domain Reload can be off: statics would keep destroyed objects from the last Play
        Root = null; timer = parkTimer = 0f; parkNext = 0; Rush = Full = false; bodies.Clear(); Fixed.Clear(); feet.Clear(); bodiesAt = feetAt = moversAt = -9f; movers.Clear(); hornAt = 0f; parkedSpots.Clear(); spotOf.Clear(); blink = null; blinkR = null; bv.Clear(); bn.Clear(); eye = Vector3.zero;
    }

    public static void Init(Transform parent) { Root = new GameObject("Traffic").transform; Root.SetParent(parent, false); }

    // ---------- what is on the roads, read once for all drivers ----------
    public class Body
    {
        public Vector3 p, f, vel; public float hl = 2.3f, hw = 0.92f, speed, stand; public bool dead; public Vehicle v; public Driver d;   // place, heading and speed on the ground plane, half length and width, seconds it has stood; dead: it will not move again; d: the program driving it
        public bool Halting => d && d.Halted;
        // does it stand for no good reason? (a queue asks its first car)
        public bool Dawdles
        {
            get
            {
                var b = this; for (int i = 0; i < 8; i++)
                {
                    if (b.dead) return b.v && b.stand < 40f; if (b.v && b.v.PlayerDriving) return !PlayerExcused(b); if (!b.d) return false;
                    if (b.d.Reason == Driver.Why.Go) return b.stand > 3f; if (b.d.Reason != Driver.Why.Queue || b.d.Leader == null) return false; b = b.d.Leader;
                }
                return false;
            }
        }
    }
    // the player stands at a red light, at one that has just changed, or behind somebody else
    static bool PlayerExcused(Body b)
    {
        int ax = Mathf.Abs(b.f.x) > Mathf.Abs(b.f.z) ? 0 : 1; float s = ax == 0 ? Mathf.Sign(b.f.x) : Mathf.Sign(b.f.z), a = ax == 0 ? b.p.x : b.p.z, next = City.Road(Mathf.Clamp(s > 0f ? Mathf.CeilToInt((a + 8f + City.HALF) / City.P) : Mathf.FloorToInt((a - 8f + City.HALF) / City.P), 0, City.N)), to = (next - a) * s;
        if (to < 40f) { Vector3 J = ax == 0 ? new Vector3(next, 0f, City.Road(City.NearestRoad(b.p.z))) : new Vector3(City.Road(City.NearestRoad(b.p.x)), 0f, next); if (to > 14f && Signals.GreenFor(ax, J) < 3f) return true; }
        foreach (var o in bodies) { if (o == b) continue; Vector3 r = o.p - b.p; float al = r.x * b.f.x + r.z * b.f.z; if (al > 0f && al < b.hl + o.hl + 7f && Mathf.Abs(r.x * b.f.z - r.z * b.f.x) < 2f) return true; }
        return false;
    }
    public struct Walker { public Vector3 p, vel; public bool player; }
    static readonly List<Body> bodies = new List<Body>(64); public static readonly List<Body> Fixed = new List<Body>();   // Fixed: closed lanes and the like (see Roadworks)
    static readonly List<Walker> feet = new List<Walker>(32); static float bodiesAt = -9f, feetAt = -9f; static Vector3 eye;
    public static bool Far(Vector3 p) => (p - eye).sqrMagnitude > 140f * 140f;
    public static List<Body> Bodies()
    {
        float now = Time.fixedTime, dt = now - bodiesAt; if (dt < 0.015f && dt >= 0f) return bodies; if (dt > 0.2f || dt < 0f) dt = 0.02f; bodiesAt = now; bodies.Clear(); var pl = Player.I; if (pl) eye = pl.Where;
        foreach (var v in Vehicle.All)
        {
            if (!v || !v.rb) continue; Vector3 p = v.Place; if (p.y > 3f || p.y < -3f || !City.OnRoad(p.x, p.z)) continue; var b = v.Road; b.v = v; b.p = p; Vector3 f = v.Ahead; f.y = 0f; b.f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward; b.hl = v.S.L * 0.5f; b.hw = v.S.W * 0.5f;
            Vector3 u = v.Velocity; u.y = 0f; b.vel = u; b.speed = u.magnitude; b.stand = b.speed < 0.3f ? b.stand + dt : 0f; b.d = v.ai && v.ai.enabled ? v.ai : null; b.dead = v.Wrecked || v.Stalled || (v.PlayerDriving ? b.stand > 7f : b.d == null) && b.speed < 0.5f; bodies.Add(b);
        }
        for (int i = 0; i < Fixed.Count; i++) bodies.Add(Fixed[i]); return bodies;
    }
    // the vehicles that move, wherever they are (also on a pavement), for people on foot
    public struct Mover { public Vehicle v; public Vector3 p, vel; public float speed; }
    static readonly List<Mover> movers = new List<Mover>(); static float moversAt = -9f;
    public static List<Mover> Movers()
    {
        if (moversAt == Time.fixedTime) return movers; moversAt = Time.fixedTime; movers.Clear(); foreach (var o in Vehicle.All) { if (!o || !o.rb || o.Resting) continue; Vector3 u = o.Velocity; u.y = 0f; float q = u.magnitude; if (q > 0.8f) movers.Add(new Mover { v = o, p = o.Place, vel = u, speed = q }); } return movers;
    }
    // everybody on foot in a road, ten times a second
    public static List<Walker> Feet()
    {
        float now = Time.fixedTime; if (now - feetAt < 0.095f && now >= feetAt) return feet; feetAt = now; feet.Clear();
        foreach (var h in Human.All) { if (!h || h.Seated) continue; Vector3 p = h.Ragdolled && h.hips ? h.hips.position : h.transform.position; if (p.y > 1.4f || p.y < -1f || !City.OnRoad(p.x, p.z)) continue; bool lies = h.Dead || h.Ragdolled; feet.Add(new Walker { p = p, vel = lies ? Vector3.zero : new Vector3(h.Velocity.x, 0f, h.Velocity.z), player = h.IsPlayer }); }
        return feet;
    }
    public static bool ClearBehind(Driver d)
    {
        var me = d.v.Road; foreach (var b in Bodies()) { if (b == me) continue; Vector3 r = b.p - me.p; float a = -(r.x * me.f.x + r.z * me.f.z); if (a > 0f && a < me.hl + b.hl + 3.5f && Mathf.Abs(r.x * me.f.z - r.z * me.f.x) < me.hw + b.hw + 0.3f) return false; }
        foreach (var w in Feet()) { Vector3 r = w.p - me.p; float a = -(r.x * me.f.x + r.z * me.f.z); if (a > 0f && a < me.hl + 3f && Mathf.Abs(r.x * me.f.z - r.z * me.f.x) < me.hw + 0.4f) return false; }
        return true;
    }
    // may somebody sound the horn here? Near the player one in six seconds is enough; far away nobody would hear it
    static float hornAt; public static bool Horn(Vector3 p)
    {
        if (Time.time < hornAt || (p - eye).sqrMagnitude > 110f * 110f) return false; hornAt = Time.time + Random.Range(6f, 9f); Synth.At(Synth.Horn(), p, 0.7f, Random.Range(0.92f, 1.08f) * 1.6f, 6f, 200f); return true;   // (a short press: the clip lasts a second)
    }

    // would the player see something appear at p?
    public static bool InView(Vector3 p, float d, float maxD)
    {
        var cam = GameKit.Cam; if (!cam || d >= maxD) return false;
        Vector3 vp = cam.WorldToViewportPoint(p + Vector3.up);
        return vp.z > 0 && vp.x > -0.1f && vp.x < 1.1f && vp.y > -0.1f && vp.y < 1.1f && !Physics.Linecast(cam.transform.position, p + Vector3.up, 1 << 0);
    }

    public static Vehicle.Type RandomType()
    {
        float r = Random.value;
        return r < 0.31f ? Vehicle.Type.Sedan : r < 0.50f ? Vehicle.Type.Taxi : r < 0.64f ? Vehicle.Type.Hatch : r < 0.77f ? Vehicle.Type.SUV : r < 0.85f ? Vehicle.Type.Van : r < 0.90f ? Vehicle.Type.Courier : r < 0.94f ? Vehicle.Type.Lorry : Vehicle.Type.Sports;
    }

    public static Vehicle SpawnOnRoad(Vector3 near, float minD, float maxD, Vehicle.Type type, bool police, out Driver drv, bool avoidView = true)
    {
        drv = null; int span = Mathf.CeilToInt(maxD / City.P) + 1, cx = City.NearestRoad(near.x), cz = City.NearestRoad(near.z);   // (looked for near the player: across the whole of a big city most throws missed)
        for (int tries = 0; tries < 24; tries++)
        {
            bool alongZ = Random.value < 0.5f; int k = (alongZ ? cx : cz) + (!police && Random.value < 0.55f ? 0 : Random.Range(-span, span + 1));   /* more than half of them on the two roads he can look along */ if (k < 0 || k > City.N) continue;
            float along = (alongZ ? near.z : near.x) + Random.Range(-maxD, maxD); if (Mathf.Abs(along) > City.HALF - 12f) continue;
            if (SpawnAt(k, alongZ, along, near, minD, maxD, type, police, out drv, avoidView) is Vehicle v) return v;
        }
        return null;
    }
    static Vehicle SpawnAt(int k, bool alongZ, float along, Vector3 near, float minD, float maxD, Vehicle.Type type, bool police, out Driver drv, bool avoidView)
    {
        drv = null; float rc = City.Road(k), rel = Mathf.Repeat(along + City.HALF, City.P); if (rel < 24f || rel > City.P - 24f) return null;   // not inside or right at a junction
        Vector3 dir = alongZ ? (Random.value < 0.5f ? Vector3.forward : Vector3.back) : (Random.value < 0.5f ? Vector3.right : Vector3.left); float lane = Random.value < 0.5f ? City.LANE * 0.5f : City.LANE * 1.5f;
        Vector3 p = (alongZ ? new Vector3(rc, 0, along) : new Vector3(along, 0, rc)) + City.KeepSide(dir) * lane; float d = Vector3.Distance(p, near); if (d < minD || d > maxD || avoidView && InView(p, d, 200f)) return null;
        foreach (var o in Vehicle.All) if (o && (o.transform.position - p).sqrMagnitude < (o.S.L > 8f ? 17f * 17f : 12f * 12f)) return null; foreach (var o in Fixed) if ((o.p - p).sqrMagnitude < (o.hl + 7f) * (o.hl + 7f)) return null;
        var veh = Vehicle.Create(Root, type, p + Vector3.up * 0.05f, Quaternion.LookRotation(dir).eulerAngles.y); veh.rb.linearVelocity = dir * (police ? 12f : 10f);
        drv = veh.gameObject.AddComponent<Driver>(); drv.Police = police; drv.Waiting = true;   // takes the seat in a later frame
        drv.Cruise = Random.Range(12.5f, 15f); drv.Init(dir, lane); return veh;
    }

    public static void Remove(Vehicle v) { if (!v) return; if (spotOf.TryGetValue(v, out int s)) { parkedSpots.Remove(s); spotOf.Remove(v); } if (v.driver) Peds.Forget(v.driver); Object.Destroy(v.gameObject); }

    // in the dark of a cut: cars of the traffic that stand where this one has just been put are taken away
    public static void MakeRoom(Vehicle c) { for (int i = Vehicle.All.Count - 1; i >= 0; i--) { var v = Vehicle.All[i]; if (v && v != c && !v.Keep && v.ai && (v.transform.position - c.transform.position).sqrMagnitude < 8f * 8f) Remove(v); } }

    public static void Tick(Vector3 player)
    {
        eye = player; Roadworks.Tick(player); Blinkers();
        parkTimer -= Time.deltaTime; if (parkTimer <= 0f || Rush) Park(player);   // (parked cars, too, wait for their turn in a frame)
        timer -= Time.deltaTime; if (timer > 0f && !Rush) return; timer = 0.5f;
        int count = 0; bool waiting = false;
        for (int i = Vehicle.All.Count - 1; i >= 0; i--)
        {
            var v = Vehicle.All[i]; if (v == null || v.Keep) continue;   // (buses, the player's taxi and the like are looked after elsewhere)
            if (v.PlayerDriving || (Player.I && Player.I.car == v)) continue;
            float d2 = (v.transform.position - player).sqrMagnitude;
            var drv = v.ai; bool police = drv && drv.Police;
            bool lost = drv && drv.Stuck > 45f && d2 > 35f * 35f && !InView(v.transform.position, Mathf.Sqrt(d2), 300f);   // hopelessly stuck, and nobody looks: gone
            if (d2 > 290f * 290f || (drv && !police && d2 > 205f * 205f && !InView(v.transform.position, Mathf.Sqrt(d2), 300f)) || (v.Wrecked && d2 > 120f * 120f) || (!drv && d2 > 180f * 180f && !spotOf.ContainsKey(v)) || lost) { Remove(v); timer = 0f; return; }   // one per frame: after a long jump across the city dozens went at once
            if (drv && !police) count++;
            if (drv && drv.Waiting) { waiting = true; if (Budget.Free) drv.TakeSeat(); }
        }
        float density = DayNight.Hours > 23f || DayNight.Hours < 5.5f ? 0.45f : 1f;   // fewer cars late at night
        bool enough = count >= Target * density; Full = enough && !waiting; if (enough) return;
        if (Budget.Free) SpawnOnRoad(player, 80f, 240f, RandomType(), false, out _); else timer = 0f;
    }

    // ---------- indicators and hazard lights of the cars near the player: one small mesh for all of them, lit half of the time ----------
    static Mesh blink; static MeshRenderer blinkR; static readonly List<Vector3> bv = new List<Vector3>(), bn = new List<Vector3>(); static readonly int[] bt = new int[6 * 4 * 64]; static bool btDone;
    static void Blinkers()
    {
        bool on = Mathf.Repeat(Time.time, 0.72f) < 0.38f; if (!on) { if (blinkR && blinkR.enabled) blinkR.enabled = false; return; }
        if (!blink) { blink = new Mesh { name = "indicators" }; blink.MarkDynamic(); var m = GameKit.Glow(new Color(0.9f, 0.45f, 0.05f), new Color(1f, 0.32f, 0.01f) * 4f); m.name = "indicators"; blinkR = GameKit.Render(Root, "indicators", blink, m, false).GetComponent<MeshRenderer>(); blinkR.receiveShadows = false; }
        bv.Clear(); bn.Clear(); foreach (var v in Vehicle.All)
        {
            if (!v || bv.Count >= 4 * 4 * 56 || (v.transform.position - eye).sqrMagnitude > 70f * 70f) continue; int b = v.ai && v.ai.enabled ? v.ai.Blink : 0; bool all = v.Stalled || v.Hazard; if (b == 0 && !all) continue;
            var t = v.transform; float x = v.S.W * 0.5f - 0.16f, z = v.S.L * 0.5f, y = v.LampY; for (int s = -1; s <= 1; s += 2) { if (!all && s != -b) continue; for (int e = -1; e <= 1; e += 2) { Face(t, new Vector3(s * x, y, e * (z - 0.05f)), new Vector3(0f, 0f, e)); Face(t, new Vector3(s * (v.S.W * 0.5f + 0.006f), y, e * (z - 0.42f)), new Vector3(s, 0f, 0f)); } }
        }
        blinkR.enabled = bv.Count > 0; if (bv.Count == 0) return; if (!btDone) { btDone = true; for (int i = 0; i < bt.Length / 6; i++) { bt[i * 6] = i * 4; bt[i * 6 + 1] = i * 4 + 1; bt[i * 6 + 2] = i * 4 + 2; bt[i * 6 + 3] = i * 4; bt[i * 6 + 4] = i * 4 + 2; bt[i * 6 + 5] = i * 4 + 3; } }
        blink.Clear(); blink.SetVertices(bv); blink.SetNormals(bn); blink.SetIndices(bt, 0, bv.Count / 4 * 6, MeshTopology.Triangles, 0, false); blink.bounds = new Bounds(eye, Vector3.one * 160f);
    }
    static void Face(Transform t, Vector3 c, Vector3 n) { Vector3 r = Vector3.Cross(Vector3.up, n) * 0.075f, u = Vector3.up * 0.035f; c += n * 0.03f; bv.Add(t.TransformPoint(c + r - u)); bv.Add(t.TransformPoint(c + r + u)); bv.Add(t.TransformPoint(c - r + u)); bv.Add(t.TransformPoint(c - r - u)); Vector3 w = t.TransformDirection(n); bn.Add(w); bn.Add(w); bn.Add(w); bn.Add(w); }

    // parked cars in the car parks near the player, one at a time: filling a whole car park at once made one long frame
    static void Park(Vector3 player)
    {
        parkTimer = 0.25f; int n = City.ParkingSpots.Count;
        for (int k = 0; k < n; k++)
        {
            int i = (parkNext + k) % n; if (parkedSpots.Contains(i)) continue;
            Vector3 p = City.ParkingSpots[i];
            float d2 = (p - player).sqrMagnitude; if (d2 >= 160f * 160f || d2 <= 40f * 40f) continue;
            if (!Budget.Free) { parkTimer = 0f; return; }
            var kind = RandomType(); if (kind == Vehicle.Type.Lorry) kind = Vehicle.Type.Sedan;   /* too long for a bay */ var v = Vehicle.Create(Root, kind, p + Vector3.up * 0.1f, City.ParkingHeadings[i] + Random.Range(-3f, 3f));
            v.Park(); parkedSpots.Add(i); spotOf[v] = i; parkNext = i + 1;
            return;
        }
    }
}
