using System.Collections.Generic;
using UnityEngine;

// The other people on two wheels: commuters, students, old uncles on old bicycles, delivery riders with their boxes, somebody on a kick scooter. They ride the cycle paths (which run in straight lines beside every road, across the junctions), keep to the left of the path,
// wait at red with one foot down, ring and go round whoever walks there, overtake slower ones, and turn off now and then.
public static class CycleRiders
{
    class Rider
    {
        public Cycle c; public Human h; public int axis, road, side, dir; public float a, off, offTo, v, want, cruise, plan, thinkT, ringT, stop, born, blockT; public int turn; public bool crossing, pedal = true, bend; public Vector3 p0, p1, p2; public float u, len, yaw0, yaw1; public int toRoad, toSide, toDir;   // axis: 0 rides along x, 1 along z; road and side: beside which road and on which side of it; a: how far along; off: metres to the right of the path's middle
        public float node; public int nodeRoad, nodeSide; public Traffic.Body body; public bool listed;
    }
    static readonly List<Rider> riders = new List<Rider>(); static float nextT; static Pending wait; class Pending { public Rider r; public Human.Look look; public Cycle.Type type; public Color? colour; }
    public static int Target = 7; public static int Count => riders.Count;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { riders.Clear(); nextT = 0f; wait = null; }
    const float LINE = City.ROAD * 0.5f + (City.CYCLE0 + City.CYCLE1) * 0.5f, KEEP = 0.48f;   // the middle of the path from the middle of the road; how far left of it one rides

    // ---------- the lines they ride on ----------
    static bool Exists(int road, int side) => !(road == 0 && side < 0 || road == City.N && side > 0) && road >= 0 && road <= City.N;
    static Vector3 Way(int axis, int dir) => axis == 0 ? new Vector3(dir, 0f, 0f) : new Vector3(0f, 0f, dir);
    static Vector3 At(int axis, int road, int side, int dir, float a, float off) { float c = City.Road(road) + side * LINE; Vector3 right = Vector3.Cross(Vector3.up, Way(axis, dir)); Vector3 p = axis == 0 ? new Vector3(a, 0f, c) : new Vector3(c, 0f, a); p += right * off; p.y = City.GroundY(p); return p; }
    // the next line that crosses this one, ahead of 'a'
    static void Next(Rider r)
    {
        float best = 1e9f; int d = r.dir; int k0 = City.NearestRoad(r.a); for (int k = k0 - 1; k <= k0 + 2; k++) for (int s = -1; s <= 1; s += 2) { if (!Exists(k, s)) continue; float at = City.Road(k) + s * LINE, ahead = (at - r.a) * d; if (ahead < 1.6f || ahead >= best) continue; best = ahead; r.node = at; r.nodeRoad = k; r.nodeSide = s; } r.turn = 0; if (best > 1e8f) { r.nodeRoad = -1; return; }
        // straight on, unless it is the end of the city; now and then round a corner
        bool past = r.nodeSide * d < 0;   // the line before the road: straight on means over the road
        bool can = past ? Exists(r.nodeRoad, -r.nodeSide) : true; float q = Random.value; if (!can) r.turn = q < 0.5f ? 1 : -1; else if (q < 0.10f) r.turn = 1; else if (q < 0.24f) r.turn = -1; if (r.turn != 0 && !Turnable(r, r.turn)) { r.turn = -r.turn; if (can || !Turnable(r, r.turn)) r.turn = can ? 0 : r.turn; }
    }
    // turning (1 right, -1 left) at the next line: is there path that way?
    static int DirAfter(Rider r, int turn) { Vector3 w = Quaternion.Euler(0f, 90f * turn, 0f) * Way(r.axis, r.dir); return r.axis == 0 ? (w.z > 0f ? 1 : -1) : (w.x > 0f ? 1 : -1); }
    static bool Turnable(Rider r, int turn) { int d = DirAfter(r, turn); float c = City.Road(r.road) + r.side * LINE; float to = c + d * 20f; return Mathf.Abs(to) < City.HALF; }

    // ---------- who ----------
    static Pending Somebody()
    {
        float hr = DayNight.Hours; bool meal = hr > 11f && hr < 14f || hr > 17f && hr < 21f, rush = hr > 7f && hr < 9.5f || hr > 17f && hr < 19.5f; float q = Random.value * (meal ? 1.25f : 1f); var l = Human.RandomLook(); l.remy = false; var w = new Pending { r = new Rider() }; float v = 4.6f;
        if (q > 0.78f) { l.folk = Human.Folk.Rider; w.type = Random.value < 0.6f ? Cycle.Type.EBike : Cycle.Type.City; v = w.type == Cycle.Type.EBike ? 6.6f : 5.4f; }
        else if (q > 0.62f) { l.folk = Human.Folk.Elderly; w.type = Cycle.Type.Used; v = 3.2f; l.height = Mathf.Clamp(l.height - 0.05f, 1.48f, 1.72f); }
        else if (q > 0.50f) { l.folk = Human.Folk.Student; w.type = Random.value < 0.35f ? Cycle.Type.Kick : Cycle.Type.Shared; v = w.type == Cycle.Type.Kick ? 3.0f : 3.9f; l.height = Mathf.Clamp(l.height - 0.12f, 1.45f, 1.66f); l.pack = Random.value < 0.6f; }
        else if (q > 0.38f) { l.folk = Human.Folk.Jogger; w.type = Cycle.Type.Road; v = 6.7f; }
        else { l.folk = rush && Random.value < 0.6f ? Human.Folk.Office : Human.Folk.Casual; float t = Random.value; w.type = t < 0.30f ? Cycle.Type.City : t < 0.50f ? Cycle.Type.Fold : t < 0.72f ? Cycle.Type.Shared : t < 0.88f ? Cycle.Type.EScooter : Cycle.Type.Used; v = w.type == Cycle.Type.EScooter ? 6.2f : Random.Range(4.2f, 5.3f); }
        l.hat = Human.Hat.None; w.look = l; w.r.cruise = v * Random.Range(0.93f, 1.07f); return w;
    }
    static bool Place(Rider r, Vector3 near, float lo, float hi, bool hide)
    {
        for (int k = 0; k < 14; k++)
        {
            r.axis = Random.Range(0, 2); r.road = Mathf.Clamp(City.NearestRoad(r.axis == 0 ? near.z : near.x) + Random.Range(-2, 3), 0, City.N); r.side = Random.value < 0.5f ? 1 : -1; if (!Exists(r.road, r.side)) continue; r.dir = Random.value < 0.5f ? 1 : -1; r.a = (r.axis == 0 ? near.x : near.z) + Random.Range(-hi, hi); if (Mathf.Abs(r.a) > City.HALF - 24f) continue; float m = Mathf.Repeat(r.a + City.HALF, City.P); if (m < 17f || m > City.P - 17f) continue;
            r.off = r.offTo = -KEEP; Vector3 p = At(r.axis, r.road, r.side, r.dir, r.a, r.off); float d = Vector3.Distance(p, near); if (d < lo || d > hi || hide && Traffic.InView(p, d, 150f)) continue; bool near2 = false; foreach (var o in riders) if (o.c && (o.c.transform.position - p).sqrMagnitude < 36f) near2 = true; if (near2) continue; return true;
        }
        return false;
    }

    // ---------- every frame ----------
    public static void Tick(Player p, float dt)
    {
        if (dt <= 0f) return; Vector3 me = p.Where; for (int i = riders.Count - 1; i >= 0; i--)
        {
            var r = riders[i]; if (!r.c || !r.h) { Gone(r); riders.RemoveAt(i); if (r.h) Peds.Drop(r.h); continue; } if (r.c.rider != r.h) { riders.RemoveAt(i); Off(r); continue; } if (r.h.Dead) { r.c.Crash(r.c.transform.forward * r.v, Vector3.zero, r.v); riders.RemoveAt(i); Off(r); continue; }
            float d2 = (r.c.transform.position - me).sqrMagnitude; if (d2 > 175f * 175f || d2 > 120f * 120f && !Traffic.InView(r.c.transform.position, Mathf.Sqrt(d2), 175f)) { Gone(r); riders.RemoveAt(i); Peds.Drop(r.h); Cycle.All.Remove(r.c); Object.Destroy(r.c.gameObject); continue; } Move(r, p, dt);
        }
        // somebody new, in two frames: the machine, then whoever sits on it
        if (wait != null) { if (wait.r.c == null) { if (!Budget.Free) return; var q = At(wait.r.axis, wait.r.road, wait.r.side, wait.r.dir, wait.r.a, wait.r.off); wait.r.c = Cycle.Create(Traffic.Root, wait.type, q, Quaternion.LookRotation(Way(wait.r.axis, wait.r.dir)).eulerAngles.y, wait.colour); wait.r.c.Show(60f, false); return; } if (!Budget.Free) return; Sit(wait); wait = null; return; }
        if (Time.time < nextT) return; nextT = Time.time + (Traffic.Rush ? 0.1f : 1.2f); float hr = DayNight.Hours, many = Target * (hr > 23f || hr < 5.5f ? 0.2f : hr > 7f && hr < 9.5f || hr > 17f && hr < 20f ? 1.2f : 0.9f) * (DayNight.Rain01 > 0.4f ? 0.45f : 1f); if (Interiors.Inside != null || riders.Count >= Mathf.RoundToInt(many) || !Budget.Free) return; var w = Somebody(); if (Place(w.r, me, Traffic.Rush ? 18f : 45f, 115f, !Traffic.Rush)) wait = w; else nextT = Time.time + 0.2f;
    }
    static void Sit(Pending w)
    {
        var r = w.r; r.h = Human.Create(Peds.Root, r.c.transform.position, w.look, "Cyclist"); r.h.transform.rotation = r.c.transform.rotation; Peds.Watch(r.h); r.c.Take(r.h); if (Random.value < (w.type == Cycle.Type.Road || w.look.folk == Human.Folk.Rider ? 0.9f : 0.4f)) { Color[] h = { new Color(0.12f, 0.12f, 0.13f), new Color(0.85f, 0.86f, 0.87f), new Color(0.66f, 0.14f, 0.12f), new Color(0.15f, 0.33f, 0.58f) }; r.h.Helmet(true, h[Random.Range(0, h.Length)]); } r.v = r.want = r.cruise; r.born = Time.time; Next(r); riders.Add(r);
    }
    // for tests: one at once, on the nearest path
    public static Cycle DbgNew(Vector3 near, Cycle.Type t, Human.Folk f) { var w = Somebody(); w.type = t; w.look.folk = f; if (!Place(w.r, near, 6f, 40f, false)) return null; w.r.c = Cycle.Create(Traffic.Root, t, near, 0f); Sit(w); return w.r.c; }

    static void Move(Rider r, Player p, float dt)
    {
        if (Time.time > r.thinkT) { r.thinkT = Time.time + 0.12f + Random.value * 0.04f; Think(r, p); }
        float acc = r.want > r.v ? 1.0f : Mathf.Max(1.6f, Mathf.Min(6f, r.stop > 0f ? r.v * r.v / (2f * Mathf.Max(0.3f, r.stop)) : 2.2f)); r.v = Mathf.MoveTowards(r.v, r.want, acc * dt); float step = r.v * dt; r.off = Mathf.MoveTowards(r.off, r.offTo, Mathf.Min(0.9f, r.v * 0.22f) * dt); Vector3 at; float yaw;
        if (r.bend)
        {   // round a corner from one path to the other
            r.u += step / r.len; if (r.u >= 1f) { r.bend = false; r.axis = 1 - r.axis; r.road = r.toRoad; r.side = r.toSide; r.dir = r.toDir; r.a = r.axis == 0 ? r.p2.x : r.p2.z; r.off = r.offTo = -KEEP; Next(r); at = At(r.axis, r.road, r.side, r.dir, r.a, r.off); yaw = Quaternion.LookRotation(Way(r.axis, r.dir)).eulerAngles.y; }
            else { float u = r.u; at = Vector3.Lerp(Vector3.Lerp(r.p0, r.p1, u), Vector3.Lerp(r.p1, r.p2, u), u); at.y = City.GroundY(at); Vector3 d = Vector3.Lerp(r.p1 - r.p0, r.p2 - r.p1, u); d.y = 0f; yaw = Quaternion.LookRotation(d).eulerAngles.y; }
        }
        else
        {
            r.a += step * r.dir; at = At(r.axis, r.road, r.side, r.dir, r.a, r.off); yaw = Quaternion.LookRotation(Way(r.axis, r.dir)).eulerAngles.y + Mathf.Clamp((r.offTo - r.off) * 14f, -9f, 9f); float left = (r.node - r.a) * r.dir; const float R = 1.7f;
            if (r.nodeRoad >= 0 && r.turn != 0 && left <= R) Bend(r, R); else if (r.nodeRoad >= 0 && left < -0.4f) Next(r);
        }
        r.c.Lead(at, yaw, r.v, r.pedal && r.v > 0.3f || r.want > r.v + 0.2f, dt); Listed(r, at);
    }
    static void Bend(Rider r, float R)
    { r.toRoad = r.nodeRoad; r.toSide = r.nodeSide; r.toDir = DirAfter(r, r.turn); r.p0 = At(r.axis, r.road, r.side, r.dir, r.a, r.off); int ax = 1 - r.axis; float c = City.Road(r.road) + r.side * LINE; r.p2 = At(ax, r.toRoad, r.toSide, r.toDir, c + r.toDir * R, -KEEP); Vector3 w = Way(r.axis, r.dir), to = Way(ax, r.toDir); r.p1 = r.p0 + w * Vector3.Dot(r.p2 - r.p0, w); r.p1.y = r.p0.y; r.len = Mathf.Max(0.6f, ((r.p1 - r.p0).magnitude + (r.p2 - r.p1).magnitude) * 0.86f); r.u = 0f; r.bend = true; }
    // drivers see them while they are on the road
    static void Listed(Rider r, Vector3 at)
    {
        bool on = City.OnRoad(at.x, at.z); if (on) { r.body ??= new Traffic.Body(); r.body.p = at; r.body.f = r.c.transform.forward; r.body.vel = r.body.f * r.v; r.body.speed = r.v; r.body.hl = 0.9f; r.body.hw = 0.35f; } if (on == r.listed) return; r.listed = on; if (on) Traffic.Fixed.Add(r.body); else Traffic.Fixed.Remove(r.body);
    }
    static void Gone(Rider r) { if (r.listed) { r.listed = false; Traffic.Fixed.Remove(r.body); } }
    static void Off(Rider r) { Gone(r); if (r.c) Cycles.Litter(r.c); }

    static void Think(Rider r, Player p)
    {
        Vector3 at = r.c.transform.position, w = r.c.transform.forward, right = r.c.transform.right; float want = r.cruise * (DayNight.Rain01 > 0.4f ? 0.85f : 1f); r.stop = 0f; r.pedal = Mathf.Repeat(Time.time * 0.19f + r.born, 1f) < 0.82f; float left = r.nodeRoad >= 0 ? (r.node - r.a) * r.dir : 99f; if (r.bend || r.turn != 0 && left < 5f) want = Mathf.Min(want, 2.7f); void Halt(float d) { r.stop = Mathf.Max(0.05f, d); want = Mathf.Min(want, d < 0.35f ? 0f : Mathf.Sqrt(2f * 1.5f * Mathf.Max(0f, d - 0.25f))); }
        // the road ahead: over it only with the green man
        if (!r.bend)
        {
            int k = City.NearestRoad(r.a + r.dir * 6f); float c = City.Road(k), before = (c - r.a) * r.dir - City.ROAD * 0.5f - 0.75f; bool turnsFirst = r.turn != 0 && left < before + 0.2f; r.crossing = before < 0f && before > -City.ROAD - 1f; if (before >= -0.35f && before < 9f && !turnsFirst && !r.crossing || before >= -0.35f && before < 0f && r.v < 0.6f && !turnsFirst)
            { Vector3 kerb = At(r.axis, r.road, r.side, r.dir, r.a + before * r.dir, r.off); float need = (City.ROAD + 1f) / Mathf.Max(3f, r.cruise); bool go = City.CanCross(1 - r.axis, kerb) || Signals.State(1 - r.axis, kerb) == City.Sig.Red && Signals.GreenFor(r.axis, kerb) >= 0f && Signals.GreenFor(r.axis, kerb) < 9f - need; if (!go) Halt(Mathf.Max(0f, before)); }
            if (r.crossing || before < 2f && before > -City.ROAD) foreach (var m in Traffic.Movers()) { Vector3 d = m.p + m.vel * 0.5f - (at + w * 2.6f); if (d.x * d.x + d.z * d.z < 9f && m.speed > 1.5f) { Halt(0.6f); break; } }
        }
        // who is on the path?
        float slow = 99f, near = 99f; int side = 0; bool foe = false; void Look(Vector3 q, float speedAlong, bool walks) { Vector3 d = q - at; if (Mathf.Abs(d.y) > 1.3f) return; float a = d.x * w.x + d.z * w.z, s = d.x * right.x + d.z * right.z; if (a < 0.3f || a > 11f || Mathf.Abs(s) > (a < 4f ? 0.72f : 0.95f)) return; if (speedAlong > r.v + 0.2f) return; if (a < near) { near = a; slow = speedAlong; side = s >= 0f ? 1 : -1; foe = walks; } }
        if (!p.car && !p.body.Dead) Look(p.Where, Vector3.Dot(p.body.Velocity, w), !Cycle.Mine); foreach (var h in Peds.People) if (h && !h.Seated && !h.Dead) Look(h.transform.position, Vector3.Dot(h.Velocity, w), true); foreach (var o in riders) if (o != r && o.c) Look(o.c.transform.position, Vector3.Dot(o.c.transform.forward, w) * o.v, false);
        float home = -KEEP; if (near < 11f)
        {
            float to = side > 0 ? r.off - 0.95f : r.off + 0.95f; bool fits = to > -1.0f && to < 1.0f && !Comes(r, at, w, right, to > r.off); if (fits && near < 9f) r.offTo = to; if (foe && Time.time > r.ringT && near < 8f && near > 1.2f) { r.ringT = Time.time + Random.Range(4f, 7f); r.c.Ring(true); foreach (var h in Peds.People) if (h && h.Walker && !h.Seated && (h.transform.position - (at + w * near)).sqrMagnitude < 0.6f) h.Walker.Shove(right * (side > 0 ? 0.30f : -0.30f)); } bool clear = Mathf.Abs(r.off - r.offTo) < 0.35f && fits; if (!clear) { if (slow < 0.4f) Halt(Mathf.Max(0f, near - 1.5f)); else want = Mathf.Min(want, Mathf.Max(0f, slow + (near - 2.6f) * 0.5f)); } r.blockT = r.v < 0.3f ? r.blockT + 0.14f : 0f; if (r.blockT > 6f) { r.blockT = 0f; r.offTo = r.off > 0f ? -0.85f : 0.85f; want = 1.2f; }
        }
        else { r.blockT = 0f; if (Mathf.Abs(r.offTo - home) > 0.05f && !Behind(r, at, w, right)) r.offTo = home; }
        r.want = want; if (r.h) r.h.LookAt = near < 6f ? at + w * near + Vector3.up * 1.4f : null;
    }
    // somebody coming the other way in the half I want to use
    static bool Comes(Rider r, Vector3 at, Vector3 w, Vector3 right, bool rightHalf) { if (!rightHalf) return false; foreach (var o in riders) { if (o == r || !o.c) continue; Vector3 d = o.c.transform.position - at; float a = Vector3.Dot(d, w); if (a > 0f && a < 24f && Mathf.Abs(Vector3.Dot(d, right)) < 1.6f && Vector3.Dot(o.c.transform.forward, w) < -0.5f) return true; } return false; }
    static bool Behind(Rider r, Vector3 at, Vector3 w, Vector3 right) { foreach (var o in riders) { if (o == r || !o.c) continue; Vector3 d = o.c.transform.position - at; float a = Vector3.Dot(d, w); if (a > -2.6f && a < 1.5f && Mathf.Abs(Vector3.Dot(d, right)) < 1.3f) return true; } return false; }

    // knocked off: back on two feet, a passer-by like any other
    public static void Down(Human h, Vector3 vel) { h.transform.SetParent(Peds.Root, true); h.transform.rotation = Quaternion.Euler(0f, h.transform.eulerAngles.y, 0f); if (h.Dead) return; h.Helmet(false, default); Peds.Adopt(h, false, h.transform.position - vel); if (vel.sqrMagnitude > 9f && vel.sqrMagnitude < 100f && !h.Ragdolled) h.Fall(1.8f, vel * 4f); }
    // the player rides into one of them
    public static bool Meet(Cycle mine, out float hard)
    {
        hard = 0f; foreach (var r in riders) { if (!r.c || r.c.rider != r.h) continue; Vector3 d = r.c.transform.position - mine.Place; if (d.x * d.x + d.z * d.z > 1.1f * 1.1f || Mathf.Abs(d.y) > 1f) continue; Vector3 mv = mine.transform.forward * mine.Speed, ov = r.c.transform.forward * r.v; float close = -Vector3.Dot(d.normalized, ov - mv); if (close < 0.5f) continue; hard = close; if (close > 3f) r.c.Crash(ov * 0.5f + mv * 0.3f, Vector3.up * 0.3f, close * 0.6f); else { r.v *= 0.2f; Peds.Say(r.h, "Oi, keep left can?"); } return true; } return false;
    }
}
