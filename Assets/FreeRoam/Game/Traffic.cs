using System.Collections.Generic;
using UnityEngine;

// AI driving: follows its lane (keep left), obeys the signals (stops for red, and for amber when it can stop comfortably at ~3 m/s^2),
// keeps a two-second gap to whatever is ahead, slows for turns to ~2.5 m/s^2 of lateral acceleration, and steers by pure pursuit.
// A police driver in a chase picks turns toward its target, runs red lights with the siren on and closes in directly when near.
public class Driver : MonoBehaviour
{
    public Vehicle v; public Human person;
    public bool Police, Chasing, Fleeing; public Vector3 Target;
    public float Cruise = 13.9f;   // 50 km/h, the default urban limit
    readonly List<Vector3> path = new List<Vector3>();
    readonly List<bool> stopAt = new List<bool>();
    Vector3 dir; float laneOff; Vector3 nextJ;
    float stuck, honkT, reverseUntil;
    public float Blocked, DbgVt, DbgGap;
    Vector3 lastWp; bool hasLast;
    readonly Queue<(Vector3 J, Vector3 inDir, int turn)> junctions = new Queue<(Vector3, Vector3, int)>();
    public bool Waiting;   // the car is on the road, the person at the wheel is built in a later frame (both at once made one long frame)
    static int turns; int tick; float gap = float.MaxValue; bool wait;   // looking around is done every fourth physics step (25 times a second), a different step for each driver
    static readonly Vector3[] ways = new Vector3[3];
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { turns = 0; scenery.Clear(); }   // Domain Reload can be off: statics would keep destroyed objects from the last Play

    void Update() { if (Waiting && Budget.Free) TakeSeat(); }
    public void TakeSeat()
    {
        Waiting = false; if (person != null || !v || v.Wrecked || v.PlayerDriving) return;
        var look = Human.RandomLook(); if (Police) { look.cop = true; look.top = new Color(0.12f, 0.16f, 0.3f); look.bottom = new Color(0.1f, 0.12f, 0.2f); }
        person = Human.Create(v.transform, v.Seat(), look, Police ? "Officer" : "Driver");
        person.transform.rotation = v.transform.rotation; person.Seated = true; person.IsCop = Police;
        v.driver = person; Peds.Watch(person);
    }
    // the chase is over: back to an ordinary drive at an ordinary speed
    public void StandDown() { Chasing = false; Police = false; Cruise = Random.Range(12.5f, 15f); if (v) v.SirenOn = v.Siren = false; }

    public void Init(Vector3 heading, float lane)
    {
        v = GetComponent<Vehicle>(); v.ai = this; tick = turns++ & 3;
        dir = heading; laneOff = lane;
        Vector3 p = transform.position;
        // the next junction ahead along the heading
        bool alongX = Mathf.Abs(dir.x) > 0.5f; float sgn = alongX ? dir.x : dir.z;
        float a = alongX ? p.x : p.z;
        int k = sgn > 0 ? Mathf.CeilToInt((a + City.HALF) / City.P) : Mathf.FloorToInt((a + City.HALF) / City.P);
        float jc = City.Road(Mathf.Clamp(k, 0, City.N));
        float cross = alongX ? City.Road(City.NearestRoad(p.z)) : City.Road(City.NearestRoad(p.x));
        nextJ = alongX ? new Vector3(jc, 0, cross) : new Vector3(cross, 0, jc);
        Plan();
    }

    bool Inside(Vector3 j) => Mathf.Abs(j.x) <= City.HALF + 0.1f && Mathf.Abs(j.z) <= City.HALF + 0.1f;

    // add the waypoints to the next junction and through it
    void Plan()
    {
        Vector3 side = City.KeepSide(dir);
        Vector3 entry = nextJ - dir * 12f + side * laneOff;
        path.Add(nextJ - dir * 17.6f + side * laneOff); stopAt.Add(true);
        path.Add(entry); stopAt.Add(false);
        // choose a way out: not back, not off the map; police head for their target
        int nw = 0; Vector3 left = new Vector3(-dir.z, 0, dir.x), right = new Vector3(dir.z, 0, -dir.x); bool ahead = Inside(nextJ + dir * City.P);
        if (ahead) ways[nw++] = dir; if (Inside(nextJ + left * City.P)) ways[nw++] = left; if (Inside(nextJ + right * City.P)) ways[nw++] = right;
        if (nw == 0) ways[nw++] = -dir;
        Vector3 nd = ways[0];
        if (Chasing)
        {
            float best = float.MaxValue;
            for (int i = 0; i < nw; i++) { float dd = Vector3.Distance(nextJ + ways[i] * City.P, Target); if (dd < best) { best = dd; nd = ways[i]; } }
        }
        else if (!ahead || Random.value >= 0.6f) nd = ways[Random.Range(0, nw)];
        int turn = Vector3.Dot(nd, dir) > 0.5f ? 0 : Vector3.Dot(nd, City.KeepSide(dir)) > 0.5f ? 1 : -1;   // 1 = turn toward the kerb side, -1 = across oncoming traffic
        junctions.Enqueue((nextJ, dir, turn));
        Vector3 side2 = City.KeepSide(nd);
        Vector3 exit = nextJ + nd * 12f + side2 * laneOff;
        if (Vector3.Dot(nd, dir) < 0.5f)
        {   // a turn: a quadratic Bezier between the two lane lines
            Vector3 ctrl = nextJ + side * laneOff + side2 * laneOff;
            for (int i = 1; i <= 5; i++) { float t = i / 6f; path.Add((1 - t) * (1 - t) * entry + 2 * (1 - t) * t * ctrl + t * t * exit); stopAt.Add(false); }
        }
        path.Add(exit); stopAt.Add(false);
        dir = nd; nextJ += nd * City.P;
    }

    void FixedUpdate()
    {
        if (v == null || v.Wrecked || (person == null && !Waiting) || (person != null && person.Dead)) { if (v) { v.throttle = 0; v.brake = 1f; } enabled = false; return; }
        if (v.PlayerDriving) { Destroy(this); return; }
        using var span = Hitch.Span("drivers");
        float dt = Time.fixedDeltaTime; bool look = (++tick & 3) == 0;
        Vector3 pos = transform.position, fw = transform.forward;
        float speed = Vector3.Dot(v.rb.linearVelocity, fw);
        // drop waypoints already reached or passed
        while (path.Count > 0)
        {
            Vector3 d = path[0] - pos; d.y = 0;
            if (d.magnitude < 3.5f || (Vector3.Dot(d, fw) < 0f && d.magnitude < 10f)) { lastWp = path[0]; hasLast = true; path.RemoveAt(0); stopAt.RemoveAt(0); }
            else break;
        }
        if (path.Count < 6) Plan();

        Vector3 aim; float vt = Cruise;
        bool direct = Chasing && Vector3.Distance(pos, Target) < 40f;
        if (direct) { aim = Target; vt = Mathf.Clamp(Vector3.Distance(pos, Target) * 0.6f, 0f, 22f); }
        else
        {
            float Ld = 5f + Mathf.Abs(speed) * 0.7f;   // pure-pursuit look-ahead grows with speed
            // the aim point lies ON the lane line: project the car onto the segment it is on, then walk Ld along the path
            // (aiming at a far waypoint directly would swing a wide arc into the kerb whenever the car is not yet aligned)
            aim = path[path.Count - 1];
            Vector3 prev = hasLast ? lastWp : pos;
            Vector3 seg = Flat(path[0] - prev); float sl = seg.magnitude;
            float tpro = sl > 0.01f ? Mathf.Clamp01(Vector3.Dot(Flat(pos - prev), seg) / (sl * sl)) : 1f;
            prev = prev + (path[0] - prev) * tpro;
            float acc = 0f;
            for (int i = 0; i < path.Count; i++)
            {
                float l = Vector3.Distance(prev, path[i]);
                if (acc + l >= Ld) { aim = Vector3.Lerp(prev, path[i], (Ld - acc) / Mathf.Max(l, 0.01f)); break; }
                acc += l; prev = path[i];
            }
            // corners: v = sqrt(a_lat * R), with a comfortable 2.5 m/s^2
            float bend = Vector3.Angle(fw, Flat(path[Mathf.Min(path.Count - 1, 2)] - pos));
            if (bend > 20f) vt = Mathf.Min(vt, Mathf.Sqrt(2.5f * 9f) + (Police && Chasing ? 3f : 0f));
        }
        // junction rules: don't enter while crossing traffic is still inside it; turning across oncoming traffic, give way to it
        while (junctions.Count > 0 && Vector3.Dot(Flat(junctions.Peek().J - pos), junctions.Peek().inDir) < -8f) junctions.Dequeue();
        if (junctions.Count > 0 && !(Police && Chasing))
        {
            var (J, inDir, turn) = junctions.Peek();
            float toJ = Vector3.Dot(Flat(J - pos), inDir);
            // the signal governs until the stop line (9.8 m from the centre; the car's centre stops ~12 m out)
            if (toJ > 11.5f && toJ < 60f)
            {
                var sig = City.Signal(Mathf.Abs(inDir.x) > 0.5f ? 0 : 1);
                float dl = toJ - 12f;
                bool mustStop = sig == City.Sig.Red || (sig == City.Sig.Amber && dl > speed * speed / (2f * 3f) + 1f);
                if (mustStop) vt = Mathf.Min(vt, Mathf.Sqrt(Mathf.Max(0f, 2f * 3f * dl)));
            }
            // only before the stop line: once past it a driver commits and clears the junction
            if (toJ > 11.5f && toJ < 30f)
            {
                if (look)
                {
                    wait = false;
                    foreach (var o in Traffic.Movers())
                    {
                        if (o.v == v) continue;
                        Vector3 rel = o.p - J; rel.y = 0f; if (Mathf.Abs(rel.x) > 120f || Mathf.Abs(rel.z) > 120f) continue;   // too far away to matter
                        Vector3 ov = o.vel; float os = o.speed, along = Vector3.Dot(ov, inDir) / os;
                        bool crossing = Mathf.Abs(along) < 0.7f;
                        if (crossing && Mathf.Abs(rel.x) < 8.5f && Mathf.Abs(rel.z) < 8.5f) { wait = true; break; }
                        // a crossing car still clearing on the change of lights, about to enter within ~1.5 s: let it through
                        // (not one that is going to stop at its own red: it is still short of its stop line and its light is red)
                        if (crossing && os > 4f && Vector3.Dot(-rel, ov) > 0f && rel.magnitude < 8.5f + os * 1.5f
                            && !(City.Signal(Mathf.Abs(ov.x) > Mathf.Abs(ov.z) ? 0 : 1) == City.Sig.Red && rel.magnitude > 11.5f)) { wait = true; break; }
                        if (turn == -1 && os > 1.5f && along < -0.8f)
                        {
                            float oTo = Vector3.Dot(rel, inDir);
                            if (oTo > -6f && oTo < 10f + os * 3.5f) { wait = true; break; }   // oncoming car within ~3.5 s of the junction
                        }
                    }
                }
                if (wait) vt = Mathf.Min(vt, Mathf.Sqrt(Mathf.Max(0f, 2f * 3.5f * (toJ - 12.5f))));
            }
            else wait = false;
        }
        // the gap ahead: two seconds, never closer than 3 m
        if (!look) { if (gap < float.MaxValue) gap = Mathf.Max(0f, gap - Mathf.Max(speed, 0f) * dt); }   // between two looks: closer by what the car has driven
        else gap = ClearAhead(pos, fw, Mathf.Max(4f + Mathf.Max(speed, 0f) * 2.2f, 34f));
        // yellow-box rule: do not enter a junction unless there is room to leave it on the far side
        if (junctions.Count > 0 && !(Police && Chasing))
        {
            var (J2, inDir2, turn2) = junctions.Peek();
            float toJ2 = Vector3.Dot(Flat(J2 - pos), inDir2);
            if (turn2 == 0 && toJ2 > 11.5f && toJ2 < 25f && gap < toJ2 + 9f) vt = Mathf.Min(vt, Mathf.Sqrt(Mathf.Max(0f, 2f * 3.5f * (toJ2 - 12.5f))));
        }
        if (gap < float.MaxValue) vt = Mathf.Min(vt, Mathf.Sqrt(Mathf.Max(0f, 2f * 4f * (gap - 3.5f))));
        Blocked = gap < 6f && speed < 0.5f ? Blocked + dt : 0f;
        if (Blocked > 4f && Time.time > honkT && !Police) { honkT = Time.time + Random.Range(3f, 7f); Synth.At(Synth.Horn(), pos, 0.8f, Random.Range(0.9f, 1.1f), 6f, 250f); }

        // steering: pure pursuit, delta = atan(2 L sin(alpha) / Ld)
        Vector3 local = transform.InverseTransformPoint(aim); local.y = 0;
        float alpha = Mathf.Atan2(local.x, Mathf.Max(local.z, 0.1f));
        float ld = Mathf.Max(local.magnitude, 1f);
        float delta = Mathf.Atan(2f * v.S.wheelbase * Mathf.Sin(alpha) / ld) * Mathf.Rad2Deg;
        float maxSteer = v.S.maxSteerDeg / (1f + speed * speed / 600f);
        v.steer = Mathf.Clamp(delta / maxSteer, -1f, 1f);
        if (local.z < 0f) v.steer = Mathf.Sign(local.x);

        // stuck against something: back up a little
        stuck = speed < 0.3f && vt > 3f ? stuck + dt : 0f;
        if (stuck > 3f) { reverseUntil = Time.time + 1.5f; stuck = 0f; }
        if (Time.time < reverseUntil) { v.Reverse = true; v.throttle = 0.4f; v.brake = 0f; v.steer = -v.steer; v.handbrake = false; return; }
        v.Reverse = false;

        DbgVt = vt; DbgGap = gap;
        float err = vt - speed;
        v.throttle = Mathf.Clamp(err * 0.35f, 0f, Police && Chasing ? 1f : 0.55f);   // everyday drivers pull away gently (about 2 m/s^2); a pursuit floors it
        v.brake = err < -0.6f || vt < 0.3f ? Mathf.Clamp01(-err * 0.35f + (vt < 0.3f ? 0.4f : 0f)) : 0f;
        v.handbrake = false;
        v.SirenOn = Police && Chasing; v.Siren = v.SirenOn;
        if (person != null) person.Wheel = v;
    }

    static Vector3 Flat(Vector3 a) { a.y = 0; return a; }
    static readonly RaycastHit[] hits = new RaycastHit[12];
    // kerbs and signal poles beside the road: fixed things that are not buildings (remembered per collider: reading a name makes garbage)
    static readonly Dictionary<Collider, bool> scenery = new Dictionary<Collider, bool>();
    static bool Scenery(Collider c) { if (!scenery.TryGetValue(c, out bool s)) scenery[c] = s = c.gameObject.isStatic && c.name != "building"; return s; }
    float ClearAhead(Vector3 pos, Vector3 fw, float range)
    {
        Vector3 o = pos + Vector3.up * 0.8f + fw * (v.S.L * 0.5f + 0.3f);
        int n = Physics.BoxCastNonAlloc(o, new Vector3(v.S.W * 0.45f, 0.5f, 0.2f), fw, hits, transform.rotation, range, ~(1 << Human.RAGDOLL), QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var h = hits[i]; var c = h.collider;
            if (h.rigidbody == v.rb || (h.rigidbody && c.gameObject.layer == Human.LAYER && c.transform.IsChildOf(transform))) continue;   // the car itself and the people in it
            if (!h.rigidbody && Scenery(c)) continue;
            if (Chasing && Police && Player.I && (c == Player.I.cc || (c.gameObject.layer == Human.LAYER && c.transform.IsChildOf(Player.I.transform)))) continue;
            var hm = Human.Of(c); if (hm != null && (hm.Dead || hm.Seated)) continue;
            best = Mathf.Min(best, h.distance);
        }
        return best;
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
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Root = null; timer = parkTimer = 0f; parkNext = 0; Rush = Full = false; movers.Clear(); moversAt = -1f; parkedSpots.Clear(); spotOf.Clear(); }   // Domain Reload can be off: statics would keep destroyed objects from the last Play

    public static void Init(Transform parent) { Root = new GameObject("Traffic").transform; Root.SetParent(parent, false); }

    // the cars that move, with position and velocity (on the ground plane), read once per physics step for all drivers
    public struct Mover { public Vehicle v; public Vector3 p, vel; public float speed; }
    static readonly List<Mover> movers = new List<Mover>(); static float moversAt = -1f;
    public static List<Mover> Movers()
    {
        if (moversAt == Time.fixedTime) return movers;
        moversAt = Time.fixedTime; movers.Clear();
        foreach (var o in Vehicle.All)
        {
            if (!o || !o.rb || o.Resting) continue;
            Vector3 u = o.rb.linearVelocity; u.y = 0f; float s = u.magnitude; if (s > 0.8f) movers.Add(new Mover { v = o, p = o.transform.position, vel = u, speed = s });
        }
        return movers;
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
        return r < 0.33f ? Vehicle.Type.Sedan : r < 0.53f ? Vehicle.Type.Taxi : r < 0.68f ? Vehicle.Type.Hatch : r < 0.83f ? Vehicle.Type.SUV : r < 0.92f ? Vehicle.Type.Van : Vehicle.Type.Sports;
    }

    public static Vehicle SpawnOnRoad(Vector3 near, float minD, float maxD, Vehicle.Type type, bool police, out Driver drv, bool avoidView = true)
    {
        drv = null;
        for (int tries = 0; tries < 30; tries++)
        {
            int k = Random.Range(1, City.N); bool alongZ = Random.value < 0.5f;
            float rc = City.Road(k);
            float along = Random.Range(-City.HALF + 12f, City.HALF - 12f);
            // not inside or right at a junction
            float rel = Mathf.Repeat(along + City.HALF, City.P);
            if (rel < 24f || rel > City.P - 24f) continue;
            Vector3 dir = alongZ ? (Random.value < 0.5f ? Vector3.forward : Vector3.back) : (Random.value < 0.5f ? Vector3.right : Vector3.left);
            float lane = Random.value < 0.5f ? City.LANE * 0.5f : City.LANE * 1.5f;
            Vector3 p = (alongZ ? new Vector3(rc, 0, along) : new Vector3(along, 0, rc)) + City.KeepSide(dir) * lane;
            float d = Vector3.Distance(p, near);
            if (d < minD || d > maxD) continue;
            if (avoidView && InView(p, d, 200f)) continue;
            bool clash = false; foreach (var o in Vehicle.All) if (o && (o.transform.position - p).sqrMagnitude < 12f * 12f) { clash = true; break; }
            if (clash) continue;
            var veh = Vehicle.Create(Root, type, p + Vector3.up * 0.05f, Quaternion.LookRotation(dir).eulerAngles.y);
            veh.rb.linearVelocity = dir * (police ? 12f : 10f);
            drv = veh.gameObject.AddComponent<Driver>(); drv.Police = police; drv.Waiting = true;   // takes the seat in a later frame
            drv.Cruise = Random.Range(12.5f, 15f);
            drv.Init(dir, lane);
            return veh;
        }
        return null;
    }

    public static void Tick(Vector3 player)
    {
        parkTimer -= Time.deltaTime; if (parkTimer <= 0f || Rush) Park(player);   // (parked cars, too, wait for their turn in a frame)
        timer -= Time.deltaTime; if (timer > 0f && !Rush) return; timer = 0.5f;
        int count = 0; bool waiting = false;
        for (int i = Vehicle.All.Count - 1; i >= 0; i--)
        {
            var v = Vehicle.All[i]; if (v == null) continue;
            if (v.PlayerDriving || (Player.I && Player.I.car == v)) continue;
            float d2 = (v.transform.position - player).sqrMagnitude;
            var drv = v.ai; bool police = drv && drv.Police;
            if (d2 > 290f * 290f || (v.Wrecked && d2 > 120f * 120f) || (!drv && d2 > 180f * 180f && !spotOf.ContainsKey(v)))
            {   // one per frame: after a long jump across the city dozens went at once
                if (spotOf.TryGetValue(v, out int s)) { parkedSpots.Remove(s); spotOf.Remove(v); }
                if (v.driver) Peds.Forget(v.driver);
                Object.Destroy(v.gameObject); timer = 0f; return;
            }
            if (drv && !police) count++;
            if (drv && drv.Waiting) { waiting = true; if (Budget.Free) drv.TakeSeat(); }
        }
        float density = DayNight.Hours > 23f || DayNight.Hours < 5.5f ? 0.45f : 1f;   // fewer cars late at night
        bool enough = count >= Target * density; Full = enough && !waiting; if (enough) return;
        if (Budget.Free) SpawnOnRoad(player, 90f, 260f, RandomType(), false, out _); else timer = 0f;
    }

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
            var v = Vehicle.Create(Root, RandomType(), p + Vector3.up * 0.1f, City.ParkingHeadings[i] + Random.Range(-3f, 3f));
            v.handbrake = true; v.brake = 1f; parkedSpots.Add(i); spotOf[v] = i; parkNext = i + 1;
            return;
        }
    }
}
