using System;
using System.Collections.Generic;
using UnityEngine;

// Somebody on foot with an errand: walks straight to a spot, then does what he came for (gets on a bus, sits down in a taxi, strolls off).
public class Errand : MonoBehaviour
{
    Human h; Vector3 to; float speed, pace; Action done; float? level; Transform on; float giveUp;
    // level: height to walk at; null = the ground outdoors. on: 'to' and the walker move with this (inside a train)
    public static Errand Go(Human h, Vector3 to, Action done, float speed = 1.35f, float? level = null, Transform on = null)
    { var e = h.GetComponent<Errand>(); if (!e) e = h.gameObject.AddComponent<Errand>(); e.h = h; e.to = to; e.done = done; e.speed = speed; e.level = level; e.on = on; e.enabled = true; e.giveUp = Time.time + 25f; return e; }
    void Update()
    {
        if (!h || h.Dead) { Destroy(this); return; } float dt = Time.deltaTime; if (dt <= 0f) return; if (h.Ragdolled || h.Busy) { h.Velocity = Vector3.zero; pace = 0f; return; }
        Vector3 at = on ? on.InverseTransformPoint(transform.position) : transform.position, d = to - at; d.y = 0f; float left = d.magnitude; pace = Mathf.MoveTowards(pace, speed, 3f * dt);
        if (left <= pace * dt || Time.time > giveUp) { h.Velocity = Vector3.zero; if (left < 3f) Put(new Vector3(to.x, at.y, to.z)); var f = done; done = null; enabled = false; f?.Invoke(); return; }   // (whoever is told to go on from here sets this up anew)
        Vector3 v = d / left * pace, p = at + v * dt; Put(p); if (on) v = on.TransformDirection(v); h.Velocity = v; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v), dt * 8f);
    }
    void Put(Vector3 p) { if (on) { transform.position = on.TransformPoint(p); return; } p.y = level ?? (City.BlockAt(p.x, p.z) != null ? City.KERB : 0f); transform.position = p; }
    // off along the pavement like anybody else
    public static void Stroll(Human h)
    {
        if (!h || h.Dead) return; Vector3 p = h.transform.position; var b = City.BlockNear(p);
        float s0 = p.z - b.z0, s1 = b.x1 - p.x, s2 = b.z1 - p.z, s3 = p.x - b.x0, m = Mathf.Min(Mathf.Min(s0, s1), Mathf.Min(s2, s3)), B = City.BLOCK, off = UnityEngine.Random.Range(City.FOOTLO, City.FOOTHI); int side = m == s0 ? 0 : m == s1 ? 1 : m == s2 ? 2 : 3; float s = Mathf.Clamp(City.AlongSide(b, side, p), 4f, B - 4f);
        Go(h, City.SidewalkEdge(b, side, s, off), () => { if (!h) return; var ped = h.GetComponent<Ped>(); if (!ped) ped = h.gameObject.AddComponent<Ped>(); ped.enabled = true; ped.Init(b, side * B + s, off); });
    }
}

// The city's buses: six loops along the grid (clockwise, so every corner is a turn across the wide side, which a 12 m vehicle can take), each with two buses. Far from the player a bus is only a place on its loop that moves with the timetable;
// near him it drives: pulls in at its stops, opens its doors, people get on and off, and he can ride along for $2 or take the wheel.
public static class Buses
{
    public const int FARE = 200;            // cents
    public const float PACE = 5.6f;                // m/s over the whole loop, stops and red lights included: what the arrival times are worked out with
    public class Halt { public City.BusStop stop; public string code; public int leg; public float s; public Vector3 at; }   // s: metres along the loop; at: where the bus's middle stands
    public class Route : IRoute
    {
        public string number; public Color paint; public readonly List<(Vector3 J, Vector3 dir)> legs = new List<(Vector3, Vector3)>(); public readonly List<Halt> halts = new List<Halt>(); public string there, back; public float Length => legs.Count * City.P; readonly Dictionary<int, int> index = new Dictionary<int, int>();
        static int Key(Vector3 J, Vector3 d) => (City.NearestRoad(J.x) * 64 + City.NearestRoad(J.z)) * 4 + (d.x > 0.5f ? 0 : d.x < -0.5f ? 1 : d.z > 0.5f ? 2 : 3);
        public void Close() { for (int i = 0; i < legs.Count; i++) index[Key(legs[i].J, legs[i].dir)] = i; }
        public int Leg(Vector3 J, Vector3 dir) => index.TryGetValue(Key(J, dir), out int i) ? i : -1;
        public Vector3 Next(Vector3 J, Vector3 dir)
        {
            int i = Leg(J, dir); if (i >= 0) return legs[(i + 1) % legs.Count].dir;
            // off the loop (somebody blocked the way): towards the nearest of its junctions
            float best = float.MaxValue; Vector3 to = dir; foreach (var l in legs) { float d = (l.J - J).sqrMagnitude; if (d < best && d > 1f) { best = d; to = l.J - J; } } if (best == float.MaxValue) return dir; Vector3 a = new Vector3(Mathf.Sign(to.x), 0f, 0f), b = new Vector3(0f, 0f, Mathf.Sign(to.z)); bool fx = Mathf.Abs(to.x) > 1f, fz = Mathf.Abs(to.z) > 1f;
            if (fx && Vector3.Dot(a, dir) > -0.5f && (!fz || Mathf.Abs(to.x) >= Mathf.Abs(to.z) || Vector3.Dot(b, dir) < -0.5f)) return a; return fz && Vector3.Dot(b, dir) > -0.5f ? b : City.KeepSide(dir) * -1f;
        }
        public string To(float s) => s < Length * 0.5f ? there : back; public string Name => there + " and " + back + " loop";
        public Vector3 Point(float s, out Vector3 dir, out float u) { s = Mathf.Repeat(s, Length); int i = Mathf.Min((int)(s / City.P), legs.Count - 1); dir = legs[i].dir; u = s - i * City.P - City.P; return legs[i].J + dir * u + City.KeepSide(dir) * (City.LANE * 1.5f); }
    }
    public class Run
    {
        public Route r; public float s; public bool tall; public Vehicle v; public Driver d; public BusModel m; public int next; public bool ordered, open, rung; public float dwell, away, stood; public readonly List<Human> riders = new List<Human>(); public int leg = -1; public bool sign;
        public Halt Coming => r.halts.Count > 0 ? r.halts[next % r.halts.Count] : null;
    }
    public static readonly List<Route> Routes = new List<Route>(); public static readonly List<Run> Runs = new List<Run>(); static bool made; static float timer, boardT, waitT; static Run aboard; static Interact.Spot board, bell, sign; static Halt signAt; static string signText; static readonly List<(Human h, Halt at)> queue = new List<(Human, Halt)>();
    static GameObject led; static string ledText; static Halt ledAt;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Routes.Clear(); Runs.Clear(); made = false; timer = boardT = waitT = 0f; aboard = null; board = bell = sign = null; signAt = ledAt = null; signText = ledText = null; led = null; queue.Clear(); BusJob.Reset(); }
    public static Run Aboard => aboard;     // the bus the player rides in (null: none)

    // ---------- the loops ----------
    static void Plan()
    {
        made = true; int N = City.N; if (City.BusStops.Count == 0 || N < 6) return;
        // how many stops lie along each road, for each direction, between its junctions (sums, so that a stretch is one subtraction)
        var cum = new int[4, N + 1, N + 1]; var at = new Dictionary<int, List<int>>();
        for (int q = 0; q < City.BusStops.Count; q++)
        {
            var b = City.BusStops[q]; int d = b.travel.x > 0.5f ? 0 : b.travel.x < -0.5f ? 1 : b.travel.z > 0.5f ? 2 : 3; bool alongX = d < 2; int road = City.NearestRoad(alongX ? b.at.z : b.at.x), seg = Mathf.Clamp(Mathf.FloorToInt(((alongX ? b.at.x : b.at.z) + City.HALF) / City.P), 0, N - 1); int key = d * 4096 + road * 64 + seg; if (!at.TryGetValue(key, out var l)) at[key] = l = new List<int>(); l.Add(q);
        }
        var taken = new HashSet<int>(); string[] numbers = { "14", "36", "57", "106", "133", "190" }; Color[] paints = { new Color(0.10f, 0.42f, 0.24f), new Color(0.62f, 0.10f, 0.12f), new Color(0.12f, 0.28f, 0.55f), new Color(0.10f, 0.42f, 0.24f), new Color(0.45f, 0.20f, 0.48f), new Color(0.80f, 0.40f, 0.06f) };
        for (int n = 0; n < numbers.Length; n++)
        {
            for (int d = 0; d < 4; d++) for (int road = 0; road <= N; road++) { cum[d, road, 0] = 0; for (int seg = 0; seg < N; seg++) { int c = 0; if (at.TryGetValue(d * 4096 + road * 64 + seg, out var l)) foreach (int q in l) c += taken.Contains(q) ? 0 : 1; cum[d, road, seg + 1] = cum[d, road, seg] + c; } }
            int S(int d, int road, int a, int b) => b > a ? cum[d, road, b] - cum[d, road, a] : 0; float best = -1f; int bi = 0, bj = 0, bk = 0, bl = 0;
            for (int i0 = 0; i0 < N - 4; i0++) for (int i1 = i0 + 5; i1 <= Mathf.Min(N, i0 + 14); i1++) for (int j0 = 0; j0 < N - 4; j0++) for (int j1 = j0 + 5; j1 <= Mathf.Min(N, j0 + 14); j1++)
                        {   // a stop just before or after a corner cannot be served: the bus needs that stretch to cross over to the turning lane and back
                            int c = S(2, i0, j0 + 1, j1 - 1) + S(0, j1, i0 + 1, i1 - 1) + S(3, i1, j0 + 1, j1 - 1) + S(1, j0, i0 + 1, i1 - 1); float score = c * 10f / (8f + (i1 - i0 + j1 - j0) * 0.5f) - (i0 == 0 || j0 == 0 || i1 == N || j1 == N ? 0.3f : 0f); if (score > best) { best = score; bi = i0; bj = j0; bk = i1; bl = j1; }
                        }
            if (best <= 0f) break; var r = new Route { number = numbers[n], paint = paints[n] }; Vector3 J(int i, int j) => new Vector3(City.Road(i), 0f, City.Road(j));
            for (int j = bj + 1; j <= bl; j++) r.legs.Add((J(bi, j), Vector3.forward)); for (int i = bi + 1; i <= bk; i++) r.legs.Add((J(i, bl), Vector3.right)); for (int j = bl - 1; j >= bj; j--) r.legs.Add((J(bk, j), Vector3.back)); for (int i = bk - 1; i >= bi; i--) r.legs.Add((J(i, bj), Vector3.left)); r.Close();
            for (int k = 0; k < r.legs.Count; k++)
            {
                var (E, dir) = r.legs[k]; if (Vector3.Dot(r.legs[(k + 1) % r.legs.Count].dir, dir) < 0.5f || Vector3.Dot(r.legs[(k + r.legs.Count - 1) % r.legs.Count].dir, dir) < 0.5f) continue; int d = dir.x > 0.5f ? 0 : dir.x < -0.5f ? 1 : dir.z > 0.5f ? 2 : 3; Vector3 mid = E - dir * City.P * 0.5f; int road = City.NearestRoad(d < 2 ? E.z : E.x), seg = Mathf.FloorToInt(((d < 2 ? mid.x : mid.z) + City.HALF) / City.P);
                if (!at.TryGetValue(d * 4096 + road * 64 + seg, out var l)) continue; foreach (int q in l) { taken.Add(q); var b = City.BusStops[q]; Vector3 stand = b.at - dir * (BusModel.DOOR_Z - 0.6f); r.halts.Add(new Halt { stop = b, code = (10 + b.block.i).ToString("00") + b.block.j.ToString("00") + (dir.x + dir.z > 0f ? "1" : "9"), leg = k, at = stand, s = k * City.P + City.P + Vector3.Dot(stand - E, dir) }); }
            }
            r.halts.Sort((a, b) => a.s.CompareTo(b.s)); r.there = Nav.District(J(bk, bl)); r.back = Nav.District(J(bi, bj)); if (r.there == r.back) { r.there = Nav.Road(bl, false); r.back = Nav.Road(bj, false); } Routes.Add(r);
            for (int k = 0; k < 2; k++) { var run = new Run { r = r, s = r.Length * (k * 0.5f + n * 0.13f), tall = (n + k) % 2 == 0 }; run.next = NextHalt(r, run.s); Runs.Add(run); }
        }
        Interact.Finder(Offer);
    }
    static int NextHalt(Route r, float s) { s = Mathf.Repeat(s, r.Length); for (int i = 0; i < r.halts.Count; i++) if (r.halts[i].s > s + 4f) return i; return 0; }

    // seconds until the next bus of this route is at the stop
    public static float Eta(Route r, Halt h) { float best = float.MaxValue; foreach (var x in Runs) { if (x.r != r) continue; if (x.open && x.Coming == h) return 0f; float d = Mathf.Repeat(h.s - x.s, r.Length); best = Mathf.Min(best, d / PACE); } return best; }
    // the first bus of its route that is at the stop at least 'after' seconds from now
    public static float Eta(Halt h, float after) { var r = Of(h); float best = float.MaxValue, lap = r.Length / PACE; foreach (var x in Runs) { if (x.r != r) continue; float t = x.open && x.Coming == h ? 0f : Mathf.Repeat(h.s - x.s, r.Length) / PACE; while (t < after) t += lap; best = Mathf.Min(best, t); } return best; }
    // the player's ride: the stop that comes next, whether the bus stands there with its doors open, how long until then, and whether somebody has rung the bell
    public static int Ride(out bool at, out float seconds, out bool ringing) { at = ringing = false; seconds = 0f; var x = aboard; if (x == null || x.r.halts.Count == 0) return 0; at = x.open; ringing = x.rung; var h = x.Coming; seconds = at ? 0f : Mathf.Repeat(h.s - x.s, x.r.Length) / PACE; return x.next % x.r.halts.Count; }
    static float rid; public static float RidTo(int next) { var x = aboard; return x == null ? rid : rid + (x.open ? 0f : Mathf.Repeat(x.r.halts[next % x.r.halts.Count].s - x.s, x.r.Length)); }
    static string In(float secs) => secs < 25f ? "now" : Mathf.Max(1, Mathf.RoundToInt(secs / 60f)) + " min";
    // the served stop nearest to a place, for the phone and the jobs
    public static Halt Near(Vector3 p, float within = 1e9f) { Halt best = null; float bd = within * within; foreach (var r in Routes) foreach (var h in r.halts) { float d = (h.stop.at - p).sqrMagnitude; if (d < bd) { bd = d; best = h; } } return best; }
    static Route Of(Halt h) { foreach (var r in Routes) if (r.halts.Contains(h)) return r; return null; }

    // ---------- every frame ----------
    public static void Tick(Player p)
    {
        if (!made) { if (City.Blocks == null || Traffic.Rush) return; Plan(); } float dt = Time.deltaTime; Vector3 me = p.Where; BusJob.Tick(p, dt);
        if (aboard != null && (Rides.In == null || !aboard.v || Rides.In != aboard.v.transform)) { if (aboard.m) aboard.m.Aboard(false); aboard = null; }
        timer -= dt; bool look = timer <= 0f; if (look) timer = 0.25f;
        foreach (var x in Runs)
        {
            if (!x.v) { x.s = Mathf.Repeat(x.s + PACE * dt, x.r.Length); if (look) { x.next = NextHalt(x.r, x.s); Appear(x, me); } continue; }
            Drive(x, me, dt);
        }
        if (look) { Queue(me); Board(me); }
    }
    static void Appear(Run x, Vector3 me)
    {
        if (x.away > Time.time || !Budget.Free || Traffic.Rush) return; Vector3 at = x.r.Point(x.s, out var dir, out float u); if (u > -26f || u < -34f || Vector3.Dot(x.r.Next(at + dir * -u, dir), dir) < 0.5f) return; float d = (at - me).magnitude; if (d > 260f || d < 95f || Traffic.InView(at, d, 260f)) return;
        foreach (var o in Vehicle.All) if (o && (o.transform.position - at).sqrMagnitude < 18f * 18f) return; foreach (var o in Traffic.Fixed) if ((o.p - at).sqrMagnitude < 25f * 25f) return;
        var v = Vehicle.Create(Traffic.Root, x.tall ? Vehicle.Type.BusTall : Vehicle.Type.Bus, at, Quaternion.LookRotation(dir).eulerAngles.y, x.r.paint); v.Keep = true; x.v = v; x.m = v.bus; x.d = v.gameObject.AddComponent<Driver>(); x.d.Route = x.r; x.d.Cruise = 11.5f; x.d.KerbLane = true; x.d.Waiting = true; v.Lead(true); x.d.Init(dir, City.LANE * 1.5f); x.ordered = x.open = false; x.stood = 0f; x.leg = -1; x.sign = x.s < x.r.Length * 0.5f; x.m.Sign(x.r.number, x.r.To(x.s)); x.next = NextHalt(x.r, x.s + 12f);
    }
    static void Free(Run x, bool keepCar) { foreach (var h in x.riders) if (h && !keepCar) { Peds.Drop(h); } x.riders.Clear(); if (x.v) { if (keepCar) x.v.Keep = false; else Traffic.Remove(x.v); } x.v = null; x.d = null; x.m = null; x.ordered = x.open = false; }

    static void Drive(Run x, Vector3 me, float dt)
    {
        var v = x.v; float d2 = (v.transform.position - me).sqrMagnitude;
        if (v.PlayerDriving || !x.d || !x.d.enabled || v.Wrecked) { if (aboard == x) Out(x); x.away = Time.time + 90f; Free(x, true); return; }   // taken over or shot: no longer in service
        int leg = x.r.Leg(x.d.Junction, x.d.Heading); if (leg >= 0) { x.s = leg * City.P + City.P - x.d.ToJunction; bool first = x.s < x.r.Length * 0.5f; if (first != x.sign) { x.sign = first; x.m.Sign(x.r.number, x.r.To(x.s)); } }
        if (d2 > 310f * 310f && aboard != x || aboard != x && x.d.Stuck > 60f && d2 > 60f * 60f && !Traffic.InView(v.transform.position, Mathf.Sqrt(d2), 300f)) { x.away = Time.time + 6f; Free(x, false); return; }
        if (x.riders.Count < (x.tall ? 5 : 4) && d2 < 60f * 60f && Budget.Free && !x.d.Halted && Time.frameCount % 20 == 0) Rider(x);
        var h = x.Coming; if (h == null || leg < 0) return;
        if (!x.ordered)
        {
            if (leg == h.leg) { x.d.StopAt(h.at); x.ordered = true; } else if (x.leg != leg) { x.leg = leg; if (Mathf.Repeat(h.s - x.s, x.r.Length) > x.r.Length - 60f) x.next = NextHalt(x.r, x.s); }
            return;
        }
        if (leg != h.leg) { x.d.GoOn(); x.ordered = false; x.next = (x.next + 1) % x.r.halts.Count; return; }   // went past: a car stood there
        if (!x.d.Halted) return;
        if (!x.open && x.dwell <= 0f) { x.open = true; x.dwell = 11f; x.m.Doors(true); People(x, h, d2); if (aboard == x) Hud.Toast(h.stop.name); return; }
        if (x.open)
        {
            if (!x.m.DoorsOpen) return; x.dwell -= dt; bool wants = aboard != x && (me - v.DoorPoint).sqrMagnitude < 5f && x.dwell > -9f; if (x.dwell > 0f || wants) return; x.open = false; x.m.Doors(false); x.dwell = 0.01f; return;
        }
        if (x.m.DoorsShut) { x.dwell = 0f; x.d.GoOn(); x.ordered = false; x.next = (x.next + 1) % x.r.halts.Count; }
    }

    // ---------- the others ----------
    static void Rider(Run x) { var h = Human.Create(x.v.transform, x.v.transform.position, Human.RandomLook(), "Passenger"); Peds.Watch(h); Sit(x, h); }
    static bool Sit(Run x, Human h)
    {
        var seats = x.m.seats; float sag = x.v.transform.InverseTransformPoint(x.v.DriverSeat()).y - x.v.S.hipY; for (int t = 0; t < 12; t++)
        {
            var s = seats[UnityEngine.Random.Range(0, seats.Count)]; bool used = false; foreach (var o in x.riders) if (o && (o.transform.localPosition - s).sqrMagnitude < 0.3f) used = true; if (used) continue;
            h.transform.SetParent(x.v.transform, false); h.transform.localPosition = s + Vector3.up * sag; h.transform.localRotation = Quaternion.identity; h.Velocity = Vector3.zero; h.SeatDrop = 0.45f; h.Seated = true; x.riders.Add(h); return true;
        }
        return false;
    }
    // at a stop near the player: one or two get off and walk away, those who were waiting get on
    static void People(Run x, Halt h, float d2)
    {
        if (d2 > 90f * 90f) return; x.riders.RemoveAll(o => !o || o.Dead); int off = Mathf.Min(x.riders.Count, UnityEngine.Random.Range(0, 3));
        for (int i = 0; i < off; i++) { var o = x.riders[0]; x.riders.RemoveAt(0); o.Seated = false; o.transform.SetParent(Peds.Root, true); Vector3 door = x.v.transform.TransformPoint(new Vector3(-1.75f, 0f, BusModel.DOOR2_Z + i * 0.7f - 0.3f)); door.y = City.KERB; o.transform.SetPositionAndRotation(door, Quaternion.LookRotation(-x.v.transform.right)); Errand.Stroll(o); }
        for (int i = queue.Count - 1; i >= 0; i--) { var (o, at) = queue[i]; if (at != h) continue; queue.RemoveAt(i); if (!o || o.Dead || o.Ragdolled) continue; var bus = x; Vector3 door = x.v.DoorPoint + x.v.transform.right * 0.25f; Errand.Go(o, door, () => { if (!o) return; if (bus.v && bus.open && bus.riders.Count < 7) { if (Sit(bus, o)) return; } Errand.Stroll(o); }); }
    }
    // people waiting at the stop nearest to the player
    static void Queue(Vector3 me)
    {
        for (int i = queue.Count - 1; i >= 0; i--) { var (h, at) = queue[i]; if (!h) { queue.RemoveAt(i); continue; } if (h.Dead || h.Panic > 0.5f || h.Ragdolled) { queue.RemoveAt(i); continue; } if ((h.transform.position - me).sqrMagnitude > 160f * 160f) { queue.RemoveAt(i); Peds.Drop(h); } }
        waitT -= 0.25f; if (waitT > 0f || !Budget.Free || queue.Count >= 3 || Peds.Afoot > Peds.Target + 22) return; waitT = 3f; var near = Near(me, 110f); if (near == null) return; int here = 0; foreach (var q in queue) if (q.at == near) here++; if (here >= 2) return;
        Vector3 dir = near.stop.travel, p = near.stop.at + City.KeepSide(dir) * 0.42f + dir * (here == 0 ? 0.55f : -0.6f); p.y = City.KERB; float d = (p - me).magnitude; if (d < 12f || Traffic.InView(p, d, 110f)) return; var man = Human.Create(Peds.Root, p, Human.RandomLook()); man.transform.rotation = Quaternion.LookRotation(Vector3.Slerp(-City.KeepSide(dir), -dir, 0.35f)); Peds.Watch(man); queue.Add((man, near));
    }
    // the board in the shelter near the player: which bus comes when
    static void Board(Vector3 me)
    {
        boardT -= 0.25f; if (boardT > 0f) return; boardT = 2f; var h = Near(me, 45f); if (h == null) { if (led) led.SetActive(false); ledAt = null; return; } string s = ""; int n = 0; foreach (var r in Routes) foreach (var o in r.halts) if ((o.stop.at - h.stop.at).sqrMagnitude < 4f && n++ < 3) { string t = In(Eta(r, o)); s += (s.Length > 0 ? "|" : "") + r.number + "  " + (t == "now" ? "ARRIVING" : t); }
        if (h == ledAt && s == ledText && led) return; ledAt = h; ledText = s; if (led) UnityEngine.Object.Destroy(led); led = new GameObject("bus times"); led.transform.SetParent(Traffic.Root, false); Vector3 dir = h.stop.travel, at = h.stop.at + City.KeepSide(dir) * 0.75f + dir * 1.35f; at.y = City.KERB + 2.24f; var g = new GameKit.MB(); var lines = s.Split('|'); Vector3 right = City.KeepSide(dir);
        for (int f = 0; f < 2; f++) { Vector3 look = f == 0 ? dir : -dir, rt = Vector3.Cross(Vector3.up, -look); for (int i = 0; i < lines.Length; i++) CityArt.Write(g, lines[i], CityArt.BLACK, at + look * 0.03f - Vector3.up * (0.10f + i * 0.165f), rt, look, 0.12f, 1.0f, 1.0f); }
        var k = new Kit(); k.Of(Kit.Dark); Vector3 e = right * 0.53f, t0 = dir * 0.028f; Vector3 a = at - e - t0 - Vector3.up * (0.03f + lines.Length * 0.165f), b = at + e + t0 + Vector3.up * 0.02f; k.mb.Box(Vector3.Min(a, b), Vector3.Max(a, b), 1f, 1f, true, true); k.Emit(led.transform, "board", null, false); Kit.Emit(g, led.transform, "times", Kit.Led, null);
    }

    // ---------- the player ----------
    static Interact.Spot Offer(Player p)
    {
        if (p.car) return null; if (aboard != null) return Inside(p);
        if (board == null) { board = new Interact.Spot { radius = 2.4f, text = () => boardRun == null ? "" : "Board bus " + boardRun.r.number + " to " + boardRun.r.To(boardRun.s) + ", " + Purse.S(FARE), use = q => Enter(q, boardRun) }; sign = new Interact.Spot { radius = 2.2f, text = () => signText ?? "", use = q => Times(signAt) }; }
        foreach (var x in Runs) if (x.v && x.open && x.m.DoorsOpen && (x.v.DoorPoint - p.transform.position).sqrMagnitude < 8f) { boardRun = x; board.at = x.v.DoorPoint; return board; }
        if (signAt == null || (signAt.stop.at - p.transform.position).sqrMagnitude > 9f || Time.frameCount % 60 == 0) { signAt = Near(p.transform.position, 3.4f); if (signAt != null) { var r = Of(signAt); signText = "Bus " + r.number + " to " + r.To(signAt.s) + ": " + In(Eta(r, signAt)) + ". Timetable"; } } if (signAt == null) return null; sign.at = signAt.stop.at + City.KeepSide(signAt.stop.travel) * 0.6f; return sign;
    }
    static Run boardRun;
    static void Enter(Player p, Run x)
    {
        if (x == null || !x.v || !x.open) return; if (!Purse.Pay(FARE)) { Hud.Toast("The fare is " + Purse.S(FARE), Hud.Note.Bad); return; }
        Vector3 at = x.v.transform.InverseTransformPoint(x.v.DriverSeat()); at = new Vector3(-0.70f, at.y - x.v.S.hipY + BusModel.FLOOR + 0.03f, 4.45f); x.m.Aboard(true); aboard = x; Rides.Board(p, x.v.transform, at, x.v.transform.eulerAngles.y + 180f, x.m.Room); Synth.At(Synth.Click(), p.transform.position, 0.6f, 1.4f); if (x.dwell > 2.5f) x.dwell = 2.5f;
        Hud.Toast("Bus " + x.r.number + ", " + Purse.S(FARE) + " paid", Hud.Note.Money);
    }
    // what E does aboard: off at a stop; between stops it says which one comes next
    static Interact.Spot Inside(Player p)
    {
        var x = aboard; if (bell == null) bell = new Interact.Spot { radius = 4f, text = BellText, use = q => { var y = aboard; if (y == null) return; if (y.open && y.m.DoorsOpen || y.d && y.d.Stuck > 12f) Out(y); else { Synth.At(Synth.Tinkle(), q.transform.position, 0.5f, 0.35f); Hud.Toast("Stopping at " + (y.Coming?.stop.name ?? "the next stop")); } } };
        bell.at = p.transform.position; return x.v ? bell : null;
    }
    static string BellText() { var x = aboard; if (x == null) return ""; if (x.open) return "Get off: " + (x.Coming?.stop.name ?? ""); if (x.d && x.d.Stuck > 12f) return "Ask the driver to let you out here"; return "Next stop: " + (x.Coming?.stop.name ?? "") + ". Ring the bell"; }
    static void Out(Run x)
    {
        var p = Player.I; Vector3 at = x.v.DoorPoint - x.v.transform.right * 0.15f; at = Peds.Flat(at) + Vector3.up * 0.05f; float yaw = x.v.transform.eulerAngles.y - 90f; Rides.Leave(); if (p) p.MoveTo(at, yaw); if (x.m) x.m.Aboard(false); aboard = null;
    }
    static void Times(Halt h)
    {
        if (h == null) return; Hud.List(h.stop.name, "Bus stop. Fare " + Purse.S(FARE) + ", pay the driver.", () =>
        {
            var l = new List<Hud.Offer>(); foreach (var r in Routes) foreach (var o in r.halts) if ((o.stop.at - h.stop.at).sqrMagnitude < 4f) { string via = ""; int k = r.halts.IndexOf(o); for (int i = 1; i <= 5 && i < r.halts.Count; i++) via += (i > 1 ? ", " : "") + r.halts[(k + i) % r.halts.Count].stop.name; string t = In(Eta(r, o)); l.Add(new Hud.Offer { name = "Bus " + r.number + " to " + r.To(o.s), note = "Next stops: " + via, price = t == "now" ? "Arriving" : t, icon = Ico.Bus, tint = Color.Lerp(r.paint, Color.white, 0.35f), close = true }); }
            return l;
        });
    }
}

// Driving a bus for money. Start puts the player on a route in a bus of the company (the one he sits in, if it is a bus); he has to stop at every stop with the front door at the shelter, wait until the doors have closed, and not shake the passengers.
public static class BusJob
{
    public static bool Active { get; private set; } public static string Status { get; private set; } = ""; public static float Progress { get; private set; } public static int Earned { get; private set; } public static Vehicle Bus { get; private set; } public static Action<int> Finished;   // Finished: called at the end with the pay
    static Buses.Route route; static int at, done, goal, load; static float dwell, rough, lost, lastV; static bool open;
    public static void Reset() { Active = false; Status = ""; Progress = 0f; Earned = 0; Bus = null; route = null; at = done = goal = load = 0; dwell = rough = lost = lastV = 0f; open = false; Finished = null; lineAt = -1; }
    static int lineAt = -1, lineLoad; static string line, getIn;   // the lines on the screen are made when they change, not every frame
    // stops: how many make a shift. False when there is no route or no room for the bus
    public static bool Start(int stops = 6)
    {
        var p = Player.I; if (Active || !p || Buses.Routes.Count == 0) return false; Vector3 me = p.Where; var h = Buses.Near(me); if (h == null) return false; route = null; foreach (var r in Buses.Routes) if (r.halts.Contains(h)) route = r; if (route == null || route.halts.Count < 2) return false;
        if (p.car && p.car.bus) Bus = p.car;
        else
        {   // it waits at the stop nearest to him that is free
            float best = float.MaxValue; Buses.Halt q = null; foreach (var r in Buses.Routes) foreach (var o in r.halts) { float d = (o.at - me).sqrMagnitude; if (d > best) continue; bool clash = false; foreach (var v in Vehicle.All) if (v && (v.transform.position - o.at).sqrMagnitude < 13f * 13f) { clash = true; break; } if (!clash) { best = d; q = o; route = r; } }
            if (q == null) return false; h = q; Vector3 stand = q.at + City.KeepSide(q.stop.travel) * -1.6f; stand.y = 0.05f; Bus = Vehicle.Create(Traffic.Root, Vehicle.Type.Bus, stand, Quaternion.LookRotation(q.stop.travel).eulerAngles.y, route.paint); Bus.Park();
        }
        Bus.Keep = true; Bus.bus.Sign(route.number, route.To(h.s)); at = route.halts.IndexOf(h); if (p.car == Bus) at = (at + 1) % route.halts.Count; done = 0; goal = Mathf.Max(1, stops); load = 0; Earned = 0; dwell = rough = lost = 0f; open = false; lineAt = -1; getIn = "Get in bus " + route.number; Active = true; Guide(); return true;
    }
    public static void Stop()
    {
        if (!Active) return; Active = false; Status = ""; Nav.Set(null); if (Bus) { Bus.bus.Doors(false); Bus.Keep = false; } int pay = Earned; Bus = null; Finished?.Invoke(pay);
    }
    static void Guide() { if (Bus && Player.I && Player.I.car == Bus) Nav.Set(route.halts[at].at); else if (Bus) Nav.Set(Bus.transform.position); }
    public static void Tick(Player p, float dt)
    {
        if (!Active) return; if (!Bus || Bus.Wrecked || p.body.Dead || Game.Over) { Hud.Toast(Bus && Bus.Wrecked ? "The bus is a wreck. The company takes $200 off your pay" : "Shift over", Hud.Note.Bad); if (!Bus || Bus.Wrecked) Earned = Mathf.Max(0, Earned - 200); Stop(); return; }
        var h = route.halts[at]; Progress = done / (float)goal; if (p.car != Bus) { Status = getIn; lost += dt; if (lost > 180f) { Hud.Toast("The company has given the bus to somebody else", Hud.Note.Bad); Stop(); return; } if (Nav.Target == null && (Bus.transform.position - p.transform.position).sqrMagnitude > 400f) Nav.Set(Bus.transform.position); return; }
        lost = 0f; float v = Bus.rb.linearVelocity.magnitude, acc = Mathf.Abs(v - lastV) * 6f; lastV = Mathf.Lerp(lastV, v, 1f - Mathf.Exp(-6f * dt)); if (acc > 3.2f) rough += dt; if (Time.time - Bus.LastHit < dt * 1.5f && Bus.LastBlow > 3f) rough += 1f;
        Vector3 off = Bus.transform.position - h.at; float along = Vector3.Dot(off, h.stop.travel), side = Mathf.Abs(Vector3.Dot(off, City.KeepSide(h.stop.travel))); bool there = Mathf.Abs(along) < 3.5f && side < 3.2f && Vector3.Dot(Bus.transform.forward, h.stop.travel) > 0.9f;
        if (!there || open && v > 1f)
        {
            if (open) { open = false; Bus.bus.Doors(false); if (dwell > 1f) { Hud.Toast("Somebody was still in the door", Hud.Note.Bad); rough += 2f; } Arrived(); return; }
            if (lineAt != at || lineLoad != load) { lineAt = at; lineLoad = load; line = "Route " + route.number + ": " + h.stop.name + (load > 0 ? ". Passengers: " + load : ""); } Status = line; if (Nav.Target == null) Nav.Set(h.at); return;
        }
        if (v > 0.4f) { Status = "Stop here with the front door at the shelter"; return; }
        if (!open) { open = true; dwell = 6f; Bus.bus.Doors(true); int offs = Mathf.Min(load, UnityEngine.Random.Range(0, 4)), ons = UnityEngine.Random.Range(1, 7); load = Mathf.Min(60, load - offs + ons); int pay = 8 + ons * 2 - Mathf.RoundToInt(Mathf.Min(6f, rough * 2f)); if (rough > 1.5f) Hud.Toast("The passengers complain about your driving", Hud.Note.Bad); rough = 0f; Earned += Mathf.Max(2, pay); Hud.Toast(ons + (ons == 1 ? " passenger" : " passengers") + " on board. +$" + Mathf.Max(2, pay), Hud.Note.Money); return; }
        dwell -= dt; Status = dwell > 0f ? "Passengers are getting on" : "Doors closed. Drive on"; if (dwell <= 0f) { open = false; Bus.bus.Doors(false); Arrived(); }
    }
    static void Arrived() { done++; at = (at + 1) % route.halts.Count; if (done >= goal) { Hud.Toast("End of the shift. You earned $" + Earned, Hud.Note.Good); Stop(); return; } Bus.bus.Sign(route.number, route.To(route.halts[at].s)); Nav.Set(route.halts[at].at); }
}
