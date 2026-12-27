using System;
using System.Collections.Generic;
using UnityEngine;

// The way through the grid to one spot at a kerb: for every junction and direction how far it still is (worked out once, from the end backwards), so a driver always takes the exit that is shortest from where he is, also after a detour.
public class WayTo : IRoute
{
    public readonly Vector3 at, dir; public readonly Vector3 end;   // at: the spot on the road beside the kerb; dir: which way its lane runs; end: the junction behind it
    readonly float[] cost; const int M = City.N + 1; static readonly Vector3[] D = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
    static int Dir(Vector3 d) => d.x > 0.5f ? 0 : d.x < -0.5f ? 1 : d.z > 0.5f ? 2 : 3;
    static bool In(int i, int j) => i >= 0 && j >= 0 && i < M && j < M;
    // state: (junction ahead, direction of travel towards it)
    public WayTo(Vector3 to)
    {
        Kerb(to, out at, out dir, out end); cost = new float[M * M * 4]; for (int i = 0; i < cost.Length; i++) cost[i] = 1e9f; var open = new List<int>(256); int ei = City.NearestRoad(end.x), ej = City.NearestRoad(end.z), g = (ei * M + ej) * 4 + Dir(dir); cost[g] = 0f; open.Add(g);
        while (open.Count > 0)
        {   // cheapest first; a list is quick enough for 2000 places, and this runs once a ride
            int b = 0; for (int k = 1; k < open.Count; k++) if (cost[open[k]] < cost[open[b]]) b = k; int s = open[b]; open[b] = open[open.Count - 1]; open.RemoveAt(open.Count - 1); int d = s & 3, i = (s >> 2) / M, j = (s >> 2) % M; Vector3 v = D[d]; int pi = i - Mathf.RoundToInt(v.x), pj = j - Mathf.RoundToInt(v.z); if (!In(pi, pj)) continue;
            for (int q = 0; q < 4; q++) { float dot = Vector3.Dot(D[q], v); if (dot < -0.5f) continue; float turn = dot > 0.5f ? 0f : Vector3.Dot(City.KeepSide(D[q]), v) > 0.5f ? 12f : 26f; int fi = pi - Mathf.RoundToInt(D[q].x), fj = pj - Mathf.RoundToInt(D[q].z); if (!In(fi, fj)) continue; int t = (pi * M + pj) * 4 + q; float c = cost[s] + City.P + turn; if (c < cost[t] - 0.01f) { cost[t] = c; if (!open.Contains(t)) open.Add(t); } }
        }
    }
    public Vector3 Next(Vector3 J, Vector3 v)
    {
        int i = City.NearestRoad(J.x), j = City.NearestRoad(J.z); float best = 1e9f; Vector3 r = v; for (int q = 0; q < 4; q++) { if (Vector3.Dot(D[q], v) < -0.5f) continue; int a = i + Mathf.RoundToInt(D[q].x), b = j + Mathf.RoundToInt(D[q].z); if (!In(a, b)) continue; float c = cost[(a * M + b) * 4 + q] + (Vector3.Dot(D[q], v) > 0.5f ? 0f : 12f); if (c < best) { best = c; r = D[q]; } } return r;
    }
    // metres still to drive for somebody 'before' metres short of junction J
    public float Left(Vector3 J, Vector3 v, float before) { if (OnLastLeg(J, v)) return Mathf.Max(0f, before - Vector3.Dot(end - at, dir)); int i = City.NearestRoad(J.x), j = City.NearestRoad(J.z); float c = cost[(i * M + j) * 4 + Dir(v)]; return c > 9e8f ? 0f : Mathf.Max(0f, c + before - Vector3.Dot(end - at, dir)); }
    public bool OnLastLeg(Vector3 J, Vector3 v) => (J - end).sqrMagnitude < 1f && Vector3.Dot(v, dir) > 0.9f;
    // the nearest place at a kerb where a car can stop (the middle of a block, on the side of the road where the place lies)
    public static void Kerb(Vector3 to, out Vector3 at, out Vector3 dir, out Vector3 end)
    {
        float L = City.HALF; to.x = Mathf.Clamp(to.x, -L, L); to.z = Mathf.Clamp(to.z, -L, L); int ri = City.NearestRoad(to.x), rj = City.NearestRoad(to.z); float rx = City.Road(ri), rz = City.Road(rj); bool alongZ = Mathf.Abs(to.x - rx) < Mathf.Abs(to.z - rz);
        float side = alongZ ? Mathf.Sign(to.x - rx + 0.001f) : Mathf.Sign(to.z - rz + 0.001f); if (alongZ && Mathf.Abs(rx) > L - 1f) side = -Mathf.Sign(rx); else if (!alongZ && Mathf.Abs(rz) > L - 1f) side = -Mathf.Sign(rz);
        dir = alongZ ? Vector3.forward : Vector3.right; if (Vector3.Dot(City.KeepSide(dir), alongZ ? Vector3.right * side : Vector3.forward * side) < 0f) dir = -dir; float a = alongZ ? to.z : to.x; int seg = Mathf.Clamp(Mathf.FloorToInt((a + L) / City.P), 0, City.N - 1); float lo = City.Road(seg); a = Mathf.Clamp(a, lo + 22f, lo + City.P - 22f);
        at = alongZ ? new Vector3(rx, 0f, a) : new Vector3(a, 0f, rz); at += City.KeepSide(dir) * (City.ROAD * 0.5f); end = alongZ ? new Vector3(rx, 0f, City.Road(dir.z > 0f ? seg + 1 : seg)) : new Vector3(City.Road(dir.x > 0f ? seg + 1 : seg), 0f, rz);
        foreach (var b in City.BusStops) if ((b.at - at).sqrMagnitude < 81f) { float s = Vector3.Dot(at - b.at, dir); at += dir * (9f - s); float x = Vector3.Dot(end - at, dir); if (x < 21f) at -= dir * (21f - x); break; }   // not in a bus stop
    }
}

// Taxis for the player. The ones with a lit roof sign are free: with E at the kerb he hails one that comes along, or he calls one (Call). It stops, he gets in the back, says where to, and is driven there, or skips the ride for the same fare.
public static class Taxis
{
    public const int FLAG = 440, STEP = 26; public const float STEP_M = 400f, FLAG_M = 1000f;   // cents: $4.40 for the first kilometre, 26 cents for every 400 m after that
    public const int CALL_FEE = 230;
    enum State { None, Coming, Waiting, Riding, Arrived } static State state; static Vehicle cab; static Driver drv; static WayTo way; static Vector3 spot, spotDir; static float t, driven, paidFor, timer, skipAt; static Vector3 last; static bool called, asked; static string where; static Interact.Spot hail, door, skip; static Vehicle near; static int nearFrame = -99; static float hailT; static Vehicle hailed;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { state = State.None; cab = hailed = null; drv = null; way = null; t = driven = timer = skipAt = hailT = 0f; called = asked = false; where = null; hail = door = skip = null; near = null; nearFrame = -99; ready = false; TaxiJob.Reset(); }
    static bool ready;
    public static bool Busy => state != State.None; public static bool Riding => state == State.Riding; public static Vehicle Cab => cab;
    public static int Fare(float metres) => FLAG + (metres > FLAG_M ? Mathf.CeilToInt((metres - FLAG_M) / STEP_M) * STEP : 0);
    // what a ride from a to b costs, in cents (the grid way)
    public static int Quote(Vector3 a, Vector3 b) => Fare(Mathf.Abs(a.x - b.x) + Mathf.Abs(a.z - b.z));
    // one line for the phone or the display
    public static string Status => state == State.Coming ? "Your taxi is " + Mathf.Max(10, Mathf.RoundToInt(Away / 10f) * 10) + " m away" : state == State.Waiting ? "Your taxi is waiting" : state == State.Riding ? "Taxi to " + where + ": " + Purse.S(Fare(driven)) : "";
    static float Away => cab ? drv && drv.enabled && way != null ? way.Left(drv.Junction, drv.Heading, drv.ToJunction) : (cab.transform.position - spot).magnitude : 0f;

    // a taxi to the kerb nearest to 'at' (the phone). False when one is already on its way or none can be found
    public static bool Call(Vector3 at)
    {
        if (Busy || TaxiJob.Active) return false; WayTo w = new WayTo(at); Vehicle best = null; float bd = float.MaxValue; foreach (var v in Vehicle.All) { if (!Free(v) || v.ai.Turn != 0 && v.ai.ToJunction < Driver.STOP) continue; float d = w.Left(v.ai.Junction, v.ai.Heading, v.ai.ToJunction); if (d > 25f && d < bd) { bd = d; best = v; } }
        if (!best || bd > 700f) { best = Traffic.SpawnOnRoad(at, 90f, 240f, Vehicle.Type.Taxi, false, out _); if (!best) return false; }
        Engage(best, w); called = true; Hud.Toast("A taxi is on its way to " + Nav.Street(w.at), Hud.Note.Good); return true;
    }
    public static void Cancel() { if (state == State.Riding) return; Release(); }
    static bool Free(Vehicle v) => v && v.type == Vehicle.Type.Taxi && !v.Wrecked && !v.Keep && !v.PlayerDriving && !v.Stalled && v.ai && v.ai.enabled && !v.ai.Chasing && v.ai.Route == null && v.Health > 500f;
    static void Engage(Vehicle v, WayTo w) { cab = v; drv = v.ai; cab.Keep = true; cab.Sign(false); way = w; drv.Route = w; drv.StopAt(w.at); drv.Replan(); spot = w.at; spotDir = w.dir; state = State.Coming; t = 0f; called = false; asked = false; }
    static void Release()
    {
        if (cab) { cab.Rider = false; cab.Keep = false; cab.Hazard = false; cab.Sign(true); if (drv) { drv.Route = null; drv.GoOn(); drv.Replan(); drv.Cruise = UnityEngine.Random.Range(12.5f, 15f); } } cab = null; drv = null; way = null; state = State.None;
    }

    public static void Tick(Player p)
    {
        if (!ready) { ready = true; Interact.Finder(Offer); hail = new Interact.Spot { radius = 30f, text = () => "Hail the taxi", use = Hail }; door = new Interact.Spot { radius = 2.6f, text = () => "Get in the back", use = GetIn }; skip = new Interact.Spot { radius = 9f, inCar = true, text = () => "Skip the ride to " + where + ", " + Purse.S(Fare(driven + Away)), use = Skip }; }
        TaxiJob.Tick(p); if (hailT > 0f) Wave(p); if (state == State.None) return; float dt = Time.deltaTime; t += dt;
        if (!cab || cab.Wrecked || !drv || !drv.enabled || cab.PlayerDriving) { if (state == State.Riding) { if (cab && p.car == cab) Out(p, true); Hud.Toast("The ride is over", Hud.Note.Bad); } var c = cab; cab = null; if (c) { c.Rider = c.Keep = false; } drv = null; way = null; state = State.None; return; }
        Vector3 me = p.transform.position;
        switch (state)
        {
            case State.Coming:
                if (drv.Halted) { state = State.Waiting; t = 0f; cab.Hazard = true; if (called) { Hud.Toast("Your taxi is here"); Synth.At(Synth.Horn(), cab.transform.position, 0.35f, 1.7f, 4f, 90f); } }
                else if (t > 200f || (cab.transform.position - spot).sqrMagnitude > 900f * 900f || drv.Stuck > 60f) { if (called) Hud.Toast("The taxi could not get through. Try again", Hud.Note.Bad); Release(); }
                break;
            case State.Waiting:
                if (t > (called ? 75f : 30f) || (me - cab.transform.position).sqrMagnitude > 60f * 60f && t > 25f || p.Aiming && (me - cab.transform.position).sqrMagnitude < 144f) { Hud.Toast("The taxi has driven off"); Release(); }
                break;
            case State.Riding:
                if (p.car != cab) { bool far = driven > 60f; int due = Fare(driven); if (far && !Purse.Pay(due)) { Purse.Pay((int)Math.Min(Purse.Have, due)); } if (far) Hud.Toast("You got out early. Fare: " + Purse.S(due), Hud.Note.Money); Release(); return; }   // got out on the way (or jumped)
                if (!asked) { if (Hud.Open == Hud.Page.None && t > 0.4f) { asked = true; Ask(p); } return; }
                if (way == null) { if (Hud.Open == Hud.Page.None) { Out(p, false); Hud.Toast("Tell the next driver where to", Hud.Note.Info); Release(); } return; }
                Vector3 at = cab.transform.position; driven += Mathf.Min(3f, (at - last).magnitude); last = at; timer -= dt; if (timer <= 0f) { timer = 0.5f; Hud.Goal("Taxi to " + where + "  " + Purse.S(Fare(driven)), Mathf.Clamp01(1f - Away / Mathf.Max(1f, paidFor))); }
                if (drv.Halted) Arrive(p); else if (drv.Stuck > 45f) { Hud.Toast("The driver is stuck. You get out here"); Arrive(p); }
                break;
        }
    }

    // ---------- hailing ----------
    static Interact.Spot Offer(Player p)
    {
        if (state == State.Riding) return p.car == cab && way != null && driven > 5f && Away > 60f ? Here(skip, p) : null; if (p.car || TaxiJob.Active) return null;
        if (state == State.Waiting) { door.at = cab.RearDoor(false); return door; } if (state != State.None) return null;
        if (Time.frameCount - nearFrame > 6)
        {
            nearFrame = Time.frameCount; near = null; Vector3 me = p.transform.position; if (me.y < 1.5f && NearKerb(me)) { float bd = 25f * 25f; foreach (var v in Vehicle.All) { if (!Free(v)) continue; Vector3 d = me - v.transform.position; float m = d.sqrMagnitude; if (m > bd || Vector3.Dot(d, v.transform.forward) < 4f && m > 36f) continue; WayTo.Kerb(me, out var at, out var dir, out _); if (Vector3.Dot(dir, v.ai.Heading) < 0.5f || !v.ai.Passes(at)) continue; bd = m; near = v; } }
        }
        if (!near || !Free(near)) return null; return Here(hail, p);
    }
    static Interact.Spot Here(Interact.Spot s, Player p) { s.at = p.car ? p.car.transform.position : p.transform.position; if (s == hail) { Vector3 d = near.transform.position - s.at; d.y = 0f; s.at += d.normalized * 28f; } return s; }   // (28 of 30 m: anything else within reach, a door or a shop, goes first)
    static bool NearKerb(Vector3 me) { float x = Mathf.Abs(me.x - City.Road(City.NearestRoad(me.x))), z = Mathf.Abs(me.z - City.Road(City.NearestRoad(me.z))), m = Mathf.Min(x, z); return m > 3.4f && m < City.ROAD * 0.5f + 3.2f; }
    static void Hail(Player p)
    {
        if (!near || !Free(near) || Busy) return; hailT = 1.6f; hailed = near; WayTo w = new WayTo(p.transform.position); Vector3 stop = w.at; float ahead = Vector3.Dot(stop - near.transform.position, w.dir), need = near.Velocity.sqrMagnitude / 5f + 7f; if (ahead < need) stop += w.dir * Mathf.Min(need - ahead, 10f);
        if (Vector3.Dot(w.end - stop, w.dir) < Driver.STOP + 2.5f) { Hud.Toast("He has passed. Wait for the next one"); return; } Engage(near, w); drv.StopAt(stop); spot = stop;
    }
    // the raised arm: laid over whatever the body is doing
    static void Wave(Player p) { hailT -= Time.deltaTime; HailPose.For(p.body, Mathf.Clamp01(hailT * 4f) * Mathf.Clamp01((1.6f - hailT) * 5f)); }

    // ---------- the ride ----------
    static void GetIn(Player p)
    {
        if (state != State.Waiting || !cab || p.car) return; if (Crime.Stars >= 2) { Hud.Toast("\"Not with the police behind you!\"", Hud.Note.Bad); Release(); return; }
        if (p.FirstPerson) p.SetFirstPerson(false); cab.Rider = true; cab.Hazard = false; p.car = cab; p.cc.enabled = false; p.transform.SetParent(cab.transform, true); p.transform.position = cab.Seat(); p.transform.rotation = cab.transform.rotation; p.body.Seated = true; p.body.Aiming = false; p.body.Velocity = Vector3.zero; if (p.arms.model) p.arms.model.gameObject.SetActive(false);
        Synth.At(Synth.Thud(), cab.transform.position, 0.7f, 1.3f); state = State.Riding; way = null; t = 0f; asked = false; driven = 0f; last = cab.transform.position; if (!cab.TryGetComponent<PassengerHands>(out _)) cab.gameObject.AddComponent<PassengerHands>();
    }
    static readonly (string name, PlaceKind[] kinds, Ico icon)[] groups =
    {
        ("Health and police", new[] { PlaceKind.Hospital, PlaceKind.Police, PlaceKind.FireStation }, Ico.Hospital), ("Food and shopping", new[] { PlaceKind.Hawker, PlaceKind.Mall, PlaceKind.Convenience, PlaceKind.Clothes, PlaceKind.Outfitter }, Ico.Food), ("Stations", new[] { PlaceKind.Station }, Ico.Train),
        ("Services", new[] { PlaceKind.Bank, PlaceKind.Workshop, PlaceKind.Petrol, PlaceKind.Hotel, PlaceKind.Depot }, Ico.Work), ("Sights and leisure", new[] { PlaceKind.Temple, PlaceKind.Library, PlaceKind.Gym, PlaceKind.School, PlaceKind.Camp }, Ico.Tree),
    };
    static int section;
    static void Ask(Player p) { section = 0; List(p); }
    static void List(Player p)
    {
        var names = new string[groups.Length + 1]; names[0] = "Mine"; for (int i = 0; i < groups.Length; i++) names[i + 1] = groups[i].name; Vector3 me = p.transform.position;
        Hud.List("Where to?", "Flag-down " + Purse.S(FLAG) + " for the first kilometre, then " + Purse.S(STEP) + " for every 400 m.", () =>
        {
            var l = new List<Hud.Offer>(); void Add(string name, string note, Vector3 to, Ico ic) { float d = Mathf.Abs(to.x - me.x) + Mathf.Abs(to.z - me.z); if (d < 70f) return; int f = Fare(d); l.Add(new Hud.Offer { name = name, note = note + ", " + GameSettings.Distance(d), price = "about " + Purse.S(f), icon = ic, enabled = Purse.Can(FLAG), pick = () => SetOff(name, to), close = true }); }
            if (section == 0)
            {
                if (Nav.Target.HasValue) Add("The marked place", Nav.Street(Nav.Target.Value), Nav.Target.Value, Ico.Pin); if (Homes.Mine.Real) Add("Home", Homes.Mine.ToString(), Homes.Mine.place.door, Ico.Home); foreach (var k in new[] { PlaceKind.Hospital, PlaceKind.Station, PlaceKind.Hawker, PlaceKind.Mall, PlaceKind.Bank }) { var q = Places.Nearest(k, me, true); if (q != null) Add(q.name, "Nearest", q.door, Icon(k)); }
            }
            else
            {
                var g = groups[section - 1]; var found = new List<Place>(); foreach (var q in Places.All) if (q.known && !q.secret && Array.IndexOf(g.kinds, q.kind) >= 0) found.Add(q); found.Sort((a, b) => (a.door - me).sqrMagnitude.CompareTo((b.door - me).sqrMagnitude)); for (int i = 0; i < found.Count && l.Count < 24; i++) Add(found[i].name, Nav.District(found[i].door), found[i].door, Icon(found[i].kind));
            }
            return l;
        });
        Hud.Sections(names, section, i => { section = i; List(p); });
    }
    static Ico Icon(PlaceKind k) { foreach (var g in groups) if (Array.IndexOf(g.kinds, k) >= 0) return k == PlaceKind.Police ? Ico.Police : g.icon; return Ico.Pin; }
    static void SetOff(string name, Vector3 to) { if (state != State.Riding || !cab || !drv) return; where = name; way = new WayTo(to); drv.Route = way; drv.GoOn(); drv.StopAt(way.at); drv.Replan(); drv.Cruise = 14.5f; driven = 0f; last = cab.transform.position; paidFor = Mathf.Max(1f, Away); timer = 0f; }
    static void Skip(Player p) { if (state != State.Riding || way == null || Time.time < skipAt) return; skipAt = Time.time + 2f; float rest = Away; var c = cab; Hud.Fade(() => { if (cab != c || !c || state != State.Riding || way == null) return; driven += rest; DayNight.Hours = Mathf.Repeat(DayNight.Hours + rest / 11f / 3600f * DayNight.TimeScale, 24f); c.PutAt(new Vector3(way.at.x, c.transform.position.y, way.at.z) - City.KeepSide(way.dir) * (c.S.W * 0.5f + 0.35f), Quaternion.LookRotation(way.dir).eulerAngles.y); Traffic.MakeRoom(c); last = c.transform.position; Arrive(p); }); }
    static void Arrive(Player p)
    {
        int due = Fare(driven); bool ok = Purse.Pay(due); if (!ok) Purse.Pay((int)Math.Min(Purse.Have, due)); Out(p, false); Hud.Goal(null); Hud.Toast(ok ? "You have arrived. Fare: " + Purse.S(due) : "The driver takes what you have: it was " + Purse.S(due), ok ? Hud.Note.Money : Hud.Note.Bad); if (Nav.Target.HasValue && (Nav.Target.Value - p.transform.position).sqrMagnitude < 60f * 60f) Nav.Set(null); Release();
    }
    static void Out(Player p, bool thrown) { Hud.Goal(null); if (!cab || p.car != cab) return; Vector3 at = cab.RearDoor(false) - cab.transform.right * 0.35f; at.y = (City.BlockAt(at.x, at.z) != null ? City.KERB : 0f) + 0.05f; float yaw = cab.transform.eulerAngles.y - 90f; cab.Rider = false; p.car = null; p.body.Seated = false; p.body.Wheel = null; if (p.arms.model) p.arms.model.gameObject.SetActive(true); p.MoveTo(at, yaw); Synth.At(Synth.Thud(), at, 0.7f, 1.3f); }
}

// The player as a passenger does not hold the wheel.
[DefaultExecutionOrder(-60)]
public class PassengerHands : MonoBehaviour
{
    Vehicle v; void Awake() { v = GetComponent<Vehicle>(); }
    void LateUpdate() { var p = Player.I; if (!v || !v.Rider || !p || p.car != v) { Destroy(this); return; } p.body.Wheel = null; }
}

// One arm up, over whatever the body is doing.
[DefaultExecutionOrder(150)]
public class HailPose : MonoBehaviour
{
    Human h; float w, till; public static void For(Human h, float w) { if (!h) return; var x = h.GetComponent<HailPose>(); if (!x) x = h.gameObject.AddComponent<HailPose>(); x.h = h; x.w = w; x.till = Time.time + 0.15f; x.enabled = true; }
    public static void Hold(Human h, bool on) { if (!h) return; var x = h.GetComponent<HailPose>(); if (on) { if (!x) x = h.gameObject.AddComponent<HailPose>(); x.h = h; x.till = float.MaxValue; x.enabled = true; x.goal = 1f; } else if (x) { x.till = Time.time + 1f; x.goal = 0f; } }
    float goal = -1f;
    void LateUpdate()
    {
        if (!h || h.Dead || h.Ragdolled || Time.time > till) { enabled = false; return; } if (goal >= 0f) w = Mathf.MoveTowards(w, goal, Time.deltaTime * 4f); if (w <= 0f || h.Seated) return; float k = Mathf.SmoothStep(0f, 1f, w), sway = Mathf.Sin(Time.time * 5f) * 7f; Transform t = h.transform; Vector3 up = t.up, side = -t.right;
        void Aim(Transform a, Transform b, Vector3 dir) { Vector3 now = b.position - a.position; if (now.sqrMagnitude < 1e-6f) return; a.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(now, dir), k) * a.rotation; }
        Aim(h.uaL, h.faL, (up * 1.2f + side * 0.55f + t.forward * 0.35f).normalized); Aim(h.faL, h.hdL, Quaternion.AngleAxis(sway, t.forward) * (up + side * 0.12f + t.forward * 0.12f).normalized);
    }
}

// Driving a taxi for money. The player takes the wheel of any taxi and starts the job; people at the kerb wave, get in the back, say where to, and pay the meter, with a tip for a quick and smooth ride and complaints about crashes.
public static class TaxiJob
{
    public static bool Active { get; private set; } public static string Status { get; private set; } = ""; public static float Progress { get; private set; } = -1f; public static int Earned { get; private set; } public static int Rides { get; private set; } public static Vehicle Cab { get; private set; } public static Action<int> Finished;   // Earned: whole dollars; Finished: called with them at the end
    enum Step { Look, Come, In, Drive, Out } static Step step; static Human fare; static Vector3 from, to; static string name; static float timer, par, rough, lost, metres, lastV, sayT, spawnT; static Vector3 last; static int cents, crashes;
    public static void Reset() { Active = false; Status = ""; Progress = -1f; Earned = Rides = 0; Cab = null; Finished = null; fare = null; step = Step.Look; cents = 0; }

    // starts the job in the taxi he sits in, or in one put at the kerb near him. False when there is no room for one
    public static bool Start()
    {
        var p = Player.I; if (Active || !p || Taxis.Busy) return false; Vehicle v = p.car && p.car.type == Vehicle.Type.Taxi && !p.car.Rider ? p.car : null;
        if (!v) { Vector3 me = p.car ? p.car.transform.position : p.transform.position; if (!Garage.Kerb(me, out var at, out float yaw)) return false; v = Vehicle.Create(Traffic.Root, Vehicle.Type.Taxi, at, yaw); v.handbrake = true; v.brake = 1f; }
        Cab = v; v.Keep = true; v.Sign(true); Active = true; Earned = Rides = cents = 0; step = Step.Look; fare = null; lost = 0f; spawnT = 0f; Hud.Hint("taxijob", "F", "Get in the taxi", "H", "Horn"); return true;
    }
    public static void Stop()
    {
        if (!Active) return; Active = false; Status = ""; Progress = -1f; Nav.Set(null); if (fare) { HailPose.Hold(fare, false); if (step == Step.Drive || step == Step.In) LetOut(); else Errand.Stroll(fare); } fare = null; if (Cab) { Cab.Keep = false; Cab.Sign(true); } Cab = null; int pay = Earned; Finished?.Invoke(pay);
    }
    static void LetOut() { if (!fare || !Cab) return; fare.Seated = false; fare.transform.SetParent(Peds.Root, true); Vector3 at = Cab.RearDoor(false); at.y = City.BlockAt(at.x, at.z) != null ? City.KERB : 0f; fare.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-Cab.transform.right)); Errand.Stroll(fare); Synth.At(Synth.Thud(), at, 0.6f, 1.3f); }
    static void Say(string s) { if (fare) Hud.Talk(null, "Passenger", s); }

    public static void Tick(Player p)
    {
        if (!Active) return; float dt = Time.deltaTime; if (!Cab || Cab.Wrecked || p.body.Dead || Game.Over) { if (Cab && Cab.Wrecked) Hud.Toast("The taxi is a wreck. The shift is over", Hud.Note.Bad); if (fare && Cab && fare.transform.parent == Cab.transform) LetOut(); fare = null; Stop(); return; }
        if (p.car != Cab) { lost += dt; Status = "Get back in the taxi"; if (lost > 90f) { Hud.Toast("The taxi company has ended your shift", Hud.Note.Bad); Stop(); } else if (step == Step.Drive && lost > 25f && fare) { Say("I'm not waiting any longer. Goodbye!"); LetOut(); fare = null; step = Step.Look; } return; }
        lost = 0f; Vector3 at = Cab.transform.position; float v = Cab.rb.linearVelocity.magnitude;
        if (fare && (fare.Dead || fare.Ragdolled)) { if (step >= Step.In) Hud.Toast("Your passenger is hurt. No fare", Hud.Note.Bad); fare = null; step = Step.Look; Cab.Sign(true); Nav.Set(null); }
        if (fare && step <= Step.Come && fare.Panic > 0.5f) { HailPose.Hold(fare, false); fare = null; step = Step.Look; Nav.Set(null); }
        switch (step)
        {
            case Step.Look:
                Progress = -1f; Status = "Look for somebody waving at the kerb"; if (fare) { if (step == Step.Look && (at - fare.transform.position).sqrMagnitude < 9f * 9f) { if (v < 1f) { step = Step.Come; HailPose.Hold(fare, false); var h = fare; Errand.Go(h, DoorSpot(), () => GetIn(h), 2.2f, null); timer = 14f; } else Status = "Stop beside the passenger"; } else if ((at - fare.transform.position).sqrMagnitude > 260f * 260f) { Peds.Forget(fare); UnityEngine.Object.Destroy(fare.gameObject); fare = null; } return; }
                spawnT -= dt; if (spawnT > 0f || !Budget.Free) return; spawnT = 0.4f; Find(at); break;
            case Step.Come: Status = "The passenger is getting in"; timer -= dt; if (v > 2.5f || timer < 0f) { if (fare) { HailPose.Hold(fare, true); fare.GetComponent<Errand>().enabled = false; fare.Velocity = Vector3.zero; } step = Step.Look; } break;
            case Step.Drive:
                timer += dt; metres += Mathf.Min(3f, (at - last).magnitude); last = at; float acc = Mathf.Abs(v - lastV) * 6f; lastV = Mathf.Lerp(lastV, v, 1f - Mathf.Exp(-6f * dt)); if (acc > 6.5f || Mathf.Abs(Cab.rb.angularVelocity.y) * v > 6.5f) rough += dt; sayT -= dt;
                if (Time.time - Cab.LastHit < 0.3f && Cab.LastBlow > 5f && sayT < 0f) { crashes++; sayT = 3f; Say(crashes == 1 ? "Hey! Watch the road, please!" : crashes == 2 ? "Are you sure you have a licence?" : "I am getting out. Stop the car!"); if (crashes >= 4) { Hud.Toast("The passenger has had enough and pays nothing", Hud.Note.Bad); crashes = 0; if (v < 6f) { LetOut(); fare = null; step = Step.Look; Cab.Sign(true); Nav.Set(null); } return; } }
                else if (rough > 5f && sayT < 0f) { rough = 2f; sayT = 12f; Say("Could you drive a little more gently?"); } else if (sayT < 0f && v > 26f) { sayT = 20f; Say("There are speed cameras here, you know."); }
                float left = (at - to).magnitude; Progress = Mathf.Clamp01(1f - left / Mathf.Max(1f, par)); Status = name + ", " + Purse.S(Taxis.Fare(metres)); if (Nav.Target == null && left > 20f) Nav.Set(to);
                if (left < 16f) { Status = "Stop here at the kerb"; if (v < 0.6f) Arrive(); } break;
        }
    }
    static Vector3 DoorSpot() => Cab.RearDoor(Vector3.Dot(fare.transform.position - Cab.transform.position, Cab.transform.right) > 0f);
    // somebody on a pavement ahead, a minute's drive away at most, and not appearing before his eyes
    static void Find(Vector3 at)
    {
        for (int i = 0; i < 8; i++)
        {
            var a = City.SidewalkPoint(at, 60f, 170f, out var b, out int side); if (b == null || Traffic.InView(a, (a - at).magnitude, 130f)) continue; float s = UnityEngine.Random.Range(15f, 25f); Vector3 k = City.SidewalkEdge(b, side, s, 0.45f); if ((k - at).sqrMagnitude < 50f * 50f || City.InsideBuilding(k)) continue;
            fare = Human.Create(Peds.Root, k, Human.RandomLook(), "Taxi passenger"); Vector3 road = City.SidewalkEdge(b, side, s, -2f) - k; road.y = 0f; fare.transform.rotation = Quaternion.LookRotation(road); Peds.Watch(fare); HailPose.Hold(fare, true); from = k; Nav.Set(k); return;
        }
    }
    static void GetIn(Human h)
    {
        if (!Active || !h || h != fare || step != Step.Come || !Cab) return; h.transform.SetParent(Cab.transform, true); h.transform.SetPositionAndRotation(Cab.RearSeat(false), Cab.transform.rotation); h.Velocity = Vector3.zero; h.Seated = true; Synth.At(Synth.Thud(), Cab.transform.position, 0.7f, 1.3f); Cab.Sign(false);
        // where to: a known place some way off
        Place best = null; for (int i = 0; i < 40; i++) { if (Places.All.Count == 0) break; var q = Places.All[UnityEngine.Random.Range(0, Places.All.Count)]; if (q.secret) continue; float d = (q.door - from).magnitude; if (d > 220f && d < 900f) { best = q; break; } }
        if (best != null) { WayTo.Kerb(best.door, out to, out _, out _); name = best.name; } else { WayTo.Kerb(new Vector3(UnityEngine.Random.Range(-City.HALF, City.HALF), 0f, UnityEngine.Random.Range(-City.HALF, City.HALF)), out to, out _, out _); name = Nav.Street(to); }
        step = Step.Drive; timer = metres = rough = 0f; crashes = 0; sayT = 6f; last = Cab.transform.position; par = Mathf.Max(100f, (to - last).magnitude); Nav.Set(to); Say(UnityEngine.Random.value < 0.5f ? name + ", please." : "Hello! To " + name + ", please. No hurry, but not too slow either.");
    }
    static void Arrive()
    {
        float grid = Mathf.Abs(to.x - from.x) + Mathf.Abs(to.z - from.z), good = grid / 9f + 20f; int f = Taxis.Fare(Mathf.Min(metres, grid * 1.4f + 200f)), tip = crashes > 0 || rough > 6f ? 0 : timer < good ? 400 : timer < good * 1.5f ? 200 : 0; cents += f + tip; Purse.Get(f + tip); Earned = cents / 100; Rides++; Say(crashes > 1 ? "That was the last time I take this company." : tip >= 400 ? "That was quick. Keep the change!" : tip > 0 ? "Thank you, nice ride." : "Here you are. Goodbye."); Hud.Toast("Fare " + Purse.S(f) + (tip > 0 ? ", tip " + Purse.S(tip) : ""), Hud.Note.Money);
        LetOut(); fare = null; step = Step.Look; spawnT = 3f; Cab.Sign(true); Nav.Set(null);
    }
}
