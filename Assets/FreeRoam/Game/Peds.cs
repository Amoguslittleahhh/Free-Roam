using System.Collections.Generic;
using UnityEngine;

// Finding the way on foot between the walls, and past cars that stand in it: shared by everybody who walks.
public static class Steps
{
    static bool Cut(Rect r, Vector2 a, Vector2 b, float pad)
    {
        float t0 = 0f, t1 = 1f; Vector2 d = b - a;
        for (int k = 0; k < 2; k++)
        {
            float lo = (k == 0 ? r.xMin : r.yMin) - pad, hi = (k == 0 ? r.xMax : r.yMax) + pad, p = k == 0 ? a.x : a.y, q = k == 0 ? d.x : d.y; if (Mathf.Abs(q) < 1e-5f) { if (p < lo || p > hi) return false; continue; }
            float u = (lo - p) / q, v = (hi - p) / q; if (u > v) (u, v) = (v, u); t0 = Mathf.Max(t0, u); t1 = Mathf.Min(t1, v); if (t0 > t1) return false;
        }
        return true;
    }
    static bool Through(City.Block b, Vector2 a, Vector2 c, float pad) { for (int i = 0; i < b.walls.Count; i++) if (Cut(b.walls[i], a, c, pad)) return true; return false; }
    // the first block whose walls stand between two points (looked at within five blocks)
    static City.Block Between(Vector2 a, Vector2 c, float pad)
    {
        int I(float v) => Mathf.Clamp(Mathf.FloorToInt((v + City.HALF - City.ROAD * 0.5f) / City.P), 0, City.N - 1); int i0 = I(Mathf.Min(a.x, c.x)), i1 = I(Mathf.Max(a.x, c.x)), j0 = I(Mathf.Min(a.y, c.y)), j1 = I(Mathf.Max(a.y, c.y)), ia = I(a.x), ja = I(a.y);
        i0 = Mathf.Max(i0, ia - 2); i1 = Mathf.Min(i1, ia + 2); j0 = Mathf.Max(j0, ja - 2); j1 = Mathf.Min(j1, ja + 2); City.Block best = null; float bd = float.MaxValue;
        for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++) { var b = City.Blocks[i, j]; if (!Cut(Rect.MinMaxRect(b.x0, b.z0, b.x1, b.z1), a, c, 0f) || !Through(b, a, c, pad)) continue; float d = (new Vector2((b.x0 + b.x1) * 0.5f, (b.z0 + b.z1) * 0.5f) - a).sqrMagnitude; if (d < bd) { bd = d; best = b; } }
        return best;
    }
    // which way to walk from here to there: straight if nothing is in the way, otherwise round by a corner of the block
    public static Vector3 Dir(Vector3 from, Vector3 to)
    {
        Vector2 a = new Vector2(from.x, from.z), c = new Vector2(to.x, to.z), d = c - a; float m = d.magnitude; if (m < 0.05f) return Vector3.zero; d /= m; var straight = new Vector3(d.x, 0f, d.y); if (m < 1.2f) return straight;
        Vector2 end = c - d * 0.6f; var b = Between(a, end, 0.25f); if (b == null) return straight; Vector2 best = c; float bc = float.MaxValue; const float IN = 5.8f;
        for (int k = 0; k < 4; k++)
        {
            var q = new Vector2(k % 2 == 0 ? b.x0 + IN : b.x1 - IN, k < 2 ? b.z0 + IN : b.z1 - IN); float l = (q - a).magnitude; if (l < 1.5f) continue; float cost = l + (q - c).magnitude + (Through(b, a, q, 0.2f) ? 60f : 0f) + (Through(b, q, end, 0.2f) ? 25f : 0f); if (cost < bc) { bc = cost; best = q; }
        }
        d = (best - a).normalized; return new Vector3(d.x, 0f, d.y);
    }
    // a step that would end in a wall goes along it instead
    public static void Free(ref Vector3 np, Vector3 from, Vector3 dir, float speed, float dt, ref float side)
    {
        if (!City.InsideBuilding(np, 0.3f) || City.InsideBuilding(from, 0.3f)) return;
        for (int k = 1; k <= 3; k++) for (int s = 0; s < 2; s++) { Vector3 q = from + Quaternion.Euler(0f, (s == 0 ? side : -side) * 45f * k, 0f) * dir * speed * dt; if (City.InsideBuilding(q, 0.3f)) continue; if (s == 1) side = -side; np = q; return; }
        np = from;
    }
    public static Vehicle CarAt(Vector3 p, float r)
    {
        foreach (var v in Vehicle.All) { if (!v) continue; Vector3 d = v.transform.position - p; if (d.x * d.x + d.z * d.z > 64f || Mathf.Abs(d.y) > 2.5f) continue; Vector3 l = v.transform.InverseTransformPoint(p); if (Mathf.Abs(l.x) < v.S.W * 0.5f + r + 0.5f && Mathf.Abs(l.z) < v.S.L * 0.5f + r + 0.5f) return v; }
        return null;
    }
    public static bool Push(Vehicle v, ref Vector3 p, float r)
    {
        Vector3 l = v.transform.InverseTransformPoint(p); float x = v.S.W * 0.5f + r, z = v.S.L * 0.5f + r; if (Mathf.Abs(l.x) >= x || Mathf.Abs(l.z) >= z) return false; float y = p.y;
        if (x - Mathf.Abs(l.x) < z - Mathf.Abs(l.z)) l.x = Mathf.Sign(l.x) * x; else l.z = Mathf.Sign(l.z) * z; p = v.transform.TransformPoint(l); p.y = y; return true;
    }
}

// Who somebody is: a name, a trade, a home, a temper. Made with the person, remembered as long as he is about.
public class Person
{
    public string name, job; public Human.Folk folk; public Address home; public Place work; public bool lead, umbrella, met;   // lead: knows how one gets a gun; met: has talked with the player
    public float nerve, temper, civic, chatty;   // 0..1: stays calm, gets angry, calls the police, likes to talk
    public float angryUntil, bumpedAt = -99f, paidAt = -999f, gunAt = -99f; public int said;

    static readonly string[] surA = { "Tan", "Lim", "Lee", "Ng", "Wong", "Goh", "Chua", "Koh", "Teo", "Ang", "Yeo", "Ho", "Toh", "Sim", "Chong", "Foo" }, manA = { "Wei Jie", "Jun Hao", "Kok Leong", "Boon Kiat", "Zhi Yong", "Eng Huat", "Kai Xiang", "Chee Keong", "Ming Yao", "Teck Hock" }, womanA = { "Hui Min", "Siew Hoon", "Jia Yi", "Mei Ling", "Xin Yi", "Bee Lian", "Shu Fen", "Li Ting", "Geok Eng", "Pei Shan" };
    static readonly string[] manB = { "Hafiz Rahman", "Faizal Osman", "Amirul Hakim", "Ridzuan Salleh", "Iskandar Yusof", "Azman Latiff" }, womanB = { "Nurul Aisyah", "Siti Mariam", "Farah Nadia", "Nur Hidayah", "Aminah Kassim", "Zuraida Hashim" };
    static readonly string[] manC = { "Arjun Pillai", "Suresh Menon", "Vikram Nair", "Ganesh Kumar", "Prakash Raju", "Dinesh Rajan" }, womanC = { "Priya Nair", "Kavitha Raman", "Anjali Pillai", "Meena Subramaniam", "Deepa Krishnan", "Lakshmi Devan" };
    static readonly string[] manD = { "Marcus de Rozario", "Daniel Pereira", "Oliver Hart", "Tom Becker" }, womanD = { "Nicole Oliveiro", "Rachel Pereira", "Emma Lindqvist", "Clara Moreau" };
    static T Of<T>(T[] a) => a[Random.Range(0, a.Length)]; static readonly System.Random rng = new System.Random();
    public static Person Make(Human h, Vector3 at)
    {
        var w = new Person { folk = h.Role }; float r = Random.value; bool f = h.Female;
        w.name = h.Role == Human.Folk.Tourist ? Of(f ? womanD : manD) : r < 0.66f ? Of(surA) + " " + Of(f ? womanA : manA) : r < 0.82f ? Of(f ? womanB : manB) : r < 0.95f ? Of(f ? womanC : manC) : Of(f ? womanD : manD);
        w.nerve = Mathf.Clamp01(Random.value * 0.7f + (h.Role == Human.Folk.Builder || h.IsCop ? 0.25f : 0.05f)); w.temper = Random.value; w.civic = Mathf.Clamp01(0.25f + Random.value * 0.6f + (h.Role == Human.Folk.Elderly ? 0.15f : 0f)); w.chatty = Mathf.Clamp01(Random.value + (h.Role == Human.Folk.Elderly || h.Role == Human.Folk.Tourist ? 0.25f : h.Role == Human.Folk.Office ? -0.1f : 0f)); w.umbrella = Random.value < 0.65f;
        if (h.Role != Human.Folk.Tourist) w.home = Homes.Random(rng, at);
        switch (h.Role)
        {
            case Human.Folk.Office: w.job = Of(new[] { "accountant", "clerk", "engineer", "project manager", "insurance agent", "programmer" }); w.work = Places.Nearest(PlaceKind.Office, at) ?? Places.Nearest(PlaceKind.Bank, at); break;
            case Human.Folk.Student: w.job = "student"; w.work = Places.Nearest(PlaceKind.School, at); break;
            case Human.Folk.Builder: w.job = Of(new[] { "scaffolder", "crane operator", "electrician", "site supervisor" }); break;
            case Human.Folk.Elderly: w.job = Of(new[] { "retired", "retired bus driver", "retired teacher", "a grandparent, full time" }); break;
            case Human.Folk.Cleaner: w.job = "cleaner"; w.work = Places.Nearest(PlaceKind.Hawker, at); break;
            case Human.Folk.Rider: w.job = "delivery rider"; w.work = Places.Nearest(PlaceKind.Hawker, at); break;
            case Human.Folk.Tourist: w.job = "on holiday"; w.work = Places.Nearest(PlaceKind.Hotel, at); break;
            case Human.Folk.Officer: case Human.Folk.Tactical: w.job = "police officer"; w.work = Places.Nearest(PlaceKind.Police, at); break;
            default: w.job = Of(new[] { "nurse", "taxi driver", "hawker", "teacher", "barista", "designer", "between jobs", "shop assistant", "bus driver", "bartender", "lab technician" }); w.lead = (w.job == "bus driver" || w.job == "bartender") && Random.value < 0.6f; break;
        }
        return w;
    }
}

// People in the street. They walk the pavements round the blocks at 1.2-1.5 m/s (the measured average is ~1.34 m/s), cross at the zebra crossings when the green man shows, and most of them are on their way somewhere:
// to work in the morning, to a hawker centre at noon, home in the evening, in at their own block's door. They queue, sit down, stop to talk, look at their phones, put up umbrellas, step round each other and
// round the player, and run (4-6 m/s) from gunfire and from cars on the pavement.
public class Ped : MonoBehaviour
{
    public Human h; public Person who;
    City.Block b; float s; int dirSign = 1; float off, dodge, dodgeTo, speed, runSpeed = 5f, side = 1f;
    enum Mode { Walk, Wait, Cross, Free, Go, Stand, Sit, Leave, Back, Follow }
    Mode mode, after; Vector3 goal; bool down;   // Go: to a spot, then on with "after"
    Vector3 crossFrom, crossTo; City.Block crossBlock; float crossS, crossT, crossLen, waitT; int crossAxis;
    float panicUntil, freeUntil; Vector3 threat;
    float lastCorner = -1f, pace, thinkT, planT, standTill, phoneT, exitT, chatT; Vector3? face; Human talkTo; Peds.Seat seat; Place line; Ped lead; Vector3 leadAt; Vehicle block; bool eats; System.Action<Ped> followed; float followTill;   // pace: the speed now; nobody starts or stops within one frame
    public Place Dest { get; private set; } public bool Calm => Time.time > panicUntil && mode != Mode.Free && !down; public bool Idle => mode == Mode.Walk && lead == null && Calm; public bool Leaving => mode == Mode.Leave; public bool OnPhone => h.Holding == Human.Thing.Call;

    public void Init(City.Block blk, float startS, float offset)
    {
        h = GetComponent<Human>(); h.Walker = this; b = blk; s = startS; off = offset; bool old = h.Role == Human.Folk.Elderly, jog = h.Role == Human.Folk.Jogger; who ??= Person.Make(h, transform.position);
        speed = jog ? Random.Range(2.6f, 3.3f) : Mathf.Clamp(1.34f + Random.Range(-0.25f, 0.2f) - (h.H < 1.55f ? 0.1f : 0f), 0.9f, 1.7f) * (old ? 0.70f : h.Role == Human.Folk.Tourist ? 0.85f : h.Role == Human.Folk.Rider ? 1.2f : 1f); h.Stoop = old ? Random.Range(5f, 15f) : 0f;
        runSpeed = Random.Range(4.2f, 5.6f) * h.H / 1.75f * (old ? 0.65f : 1f);
        dirSign = Random.value < 0.5f ? 1 : -1; mode = Mode.Walk; pace = speed; thinkT = Time.time + Random.value * 0.25f; planT = Time.time + Random.Range(0f, 6f); phoneT = Time.time + Random.Range(2f, 50f);
        Place(Pos(), Vector3.zero);
    }
    // put down somewhere (off a bus): from there to the pavement
    public void Here(Vector3 at) { transform.position = at; Rejoin(); }
    // two on their way together: this one walks beside the other
    public void With(Ped other) { lead = other; leadAt = transform.position; speed = other.speed; }
    // out of a door: appears just inside it and walks to the pavement
    public void From(Place p) { transform.position = p.door - p.outward * 0.5f; transform.rotation = Quaternion.LookRotation(p.outward); exitT = Time.time + 1.2f; Go(p.door + p.outward * 1.2f, Mode.Walk); after = Mode.Free; freeUntil = 0f; planT = Time.time + 60f; }

    // out of one of the many small shops along the street
    public void From(Vector3 door, Vector3 outward) { transform.position = door - outward * 0.5f; transform.rotation = Quaternion.LookRotation(outward); exitT = Time.time + 1.2f; Go(door + outward * 1.2f, Mode.Walk); after = Mode.Free; freeUntil = 0f; planT = Time.time + Random.Range(25f, 70f); }

    Vector3 Pos()
    {
        float S = Mathf.Repeat(s, 4f * City.BLOCK), o = Mathf.Clamp(off + dodge, City.FOOTLO - 0.2f, City.FOOTHI + 0.1f); int sd = Mathf.Clamp((int)(S / City.BLOCK), 0, 3); float local = S - sd * City.BLOCK;
        return City.SidewalkEdge(b, sd, Mathf.Clamp(local, o, City.BLOCK - o), o);
    }

    public void Scare(Vector3 from, float secs)
    {
        if (h == null || h.Dead) return; if (OnPhone && Random.value < 0.5f) return;   // somebody already calling stays on the line
        Rise(); lead = null; threat = from; panicUntil = Mathf.Max(panicUntil, Time.time + secs); h.Panic = 1f; h.LookAt = null;
        if (mode == Mode.Walk || mode == Mode.Wait || mode == Mode.Stand || mode == Mode.Back || mode == Mode.Follow)
        {   // run the way that leads away from the danger
            if (mode != Mode.Walk) { var nb = City.BlockAt(transform.position.x, transform.position.z); if (nb != null) b = nb; s = Along(transform.position); }   // from where he stands, not from the corner before it
            Vector3 ahead = Pos(); float s0 = s; s += 2f; Vector3 p1 = Pos(); s = s0;
            dirSign = Vector3.Dot(p1 - ahead, ahead - from) >= 0f ? 1 : -1; if ((ahead - transform.position).sqrMagnitude > 1f) Go(ahead, Mode.Walk); else mode = Mode.Walk;
        }
        if (Time.time >= h.ScreamAt && Random.value < 0.3f) { h.ScreamAt = Time.time + Random.Range(3f, 7f); float r = Random.value; Voices.Say(h, r < 0.6f ? Voices.Mood.Scared : r < 0.8f ? Voices.Mood.Surprise : Voices.Mood.Gasp); }   // a scream lasts a second: automatic fire used to start a new one with every shot
    }

    public void SetFree(Vector3 runFrom, float secs) { Rise(); lead = null; mode = Mode.Free; threat = runFrom; freeUntil = Time.time + secs; panicUntil = Time.time + secs + 10f; h.Panic = 1f; }
    // out of the way with a jump: a car on the pavement, a horn; no lasting panic
    void Jump(Vector3 from, float secs) { Rise(); lead = null; mode = Mode.Free; threat = from; freeUntil = Time.time + secs; panicUntil = Time.time + secs + 0.5f; h.Panic = 0.4f; pace = Mathf.Max(pace, 3f); }

    // ---------- stopping and going on ----------
    Transform plate;
    void Rise()
    {   // out of the seat, out of the queue
        if (plate) { Destroy(plate.gameObject); plate = null; h.EatFrom = null; } if (h.Seated && seat != null) { h.Seated = false; transform.position = Peds.Flat(seat.at + Quaternion.Euler(0f, seat.yaw, 0f) * Vector3.forward * 0.55f); mode = Mode.Stand; }
        if (seat != null) { seat.by = null; seat = null; } if (line != null) { Peds.LeaveLine(line, this); line = null; } talkTo = null; face = null;
    }
    public void Stand(float secs, Vector3? towards = null, Human with = null) { if (mode == Mode.Sit) return; mode = Mode.Stand; standTill = Time.time + secs; face = towards; talkTo = with; }
    void Resume() { Rise(); h.LookAt = null; Rejoin(); }
    public void PhonePolice() { Rise(); lead = null; panicUntil = 0f; h.Panic = 0f; h.Hold(Human.Thing.Call); h.LookAt = null; Stand(60f, transform.position + (Player.I ? transform.position - Player.I.transform.position : transform.forward)); }
    public void EndCall() { if (OnPhone || h.Holding == Human.Thing.Film) h.Hold(Human.Thing.None); if (mode == Mode.Stand) Resume(); }
    public void Follow(float secs, System.Action<Ped> done) { Rise(); lead = null; mode = Mode.Follow; followTill = Time.time + secs; followed = done; }
    public bool Following => mode == Mode.Follow;
    public enum Reaction { Stare, BackAway, Film, Run }
    // somebody has a gun, somebody behaves oddly: what this one does about it
    public void React(Reaction r, Vector3 at, float secs)
    {
        if (!Calm || mode == Mode.Cross || mode == Mode.Leave || OnPhone) return; if (r == Reaction.Run) { Scare(at, secs); return; } if (mode == Mode.Sit) { h.LookAt = at + Vector3.up * 1.4f; return; } lead = null; if (line != null) { Peds.LeaveLine(line, this); line = null; }
        if (r == Reaction.BackAway) { if (Random.value < 0.6f) Voices.Say(h, Voices.Mood.Gasp, 0.4f); mode = Mode.Back; standTill = Time.time + secs; threat = at; return; } if (r == Reaction.Film) h.Hold(Human.Thing.Film); Stand(secs, at);
    }
    public bool Sit(Peds.Seat q, float secs, bool eating)
    {
        if (q == null || q.by != null) return false; q.by = this; seat = q; eats = eating; standTill = Time.time + secs; Go(q.at + Quaternion.Euler(0f, q.yaw, 0f) * Vector3.forward * 0.5f, Mode.Sit); return true;
    }

    // ---------- where to ----------
    void Plan()
    {
        planT = Time.time + Random.Range(45f, 110f); Dest = null; if (h.IsCop || h.Role == Human.Folk.Jogger || who.lead && DayNight.Hours > 21f) return; float hr = DayNight.Hours, r = Random.value; Vector3 at = transform.position; var f = h.Role;
        Place Near(PlaceKind k) { var q = Places.Nearest(k, at, true); return q != null && (q.door - at).sqrMagnitude < 260f * 260f ? q : null; }
        if (hr >= 22f || hr < 5f) { if (r < 0.85f) Dest = Home(at); }
        else if (hr < 9.5f && who.work != null && r < 0.7f) Dest = who.work;
        else if (hr > 11.4f && hr < 14f && r < 0.5f) Dest = Near(PlaceKind.Hawker);
        else if (hr > 17f && r < 0.5f) Dest = r < 0.1f ? Near(PlaceKind.Hawker) : Home(at);
        else if (f == Human.Folk.Rider) Dest = r < 0.5f ? Near(PlaceKind.Hawker) : Places.Any(PlaceKind.Flats);
        else if (r < 0.45f) { int k = Random.Range(0, 9); Dest = Near(k < 2 ? PlaceKind.Convenience : k < 4 ? PlaceKind.Mall : k == 4 ? PlaceKind.Hawker : k == 5 ? PlaceKind.Station : k == 6 ? PlaceKind.Clothes : k == 7 ? PlaceKind.Library : f == Human.Folk.Tourist ? PlaceKind.Temple : PlaceKind.Gym); }
        if (Dest != null && (Dest.block == null || (Dest.door - at).sqrMagnitude > 420f * 420f)) Dest = null;   // further than anybody walks: he takes the bus some other time
        if (Dest != null && Dest.block == b && mode == Mode.Walk) Head();
    }
    Place Home(Vector3 at) => who.home.Real && (who.home.place.door - at).sqrMagnitude < 400f * 400f ? who.home.place : Places.Nearest(PlaceKind.Station, at, true) ?? Places.Nearest(PlaceKind.Flats, at);
    // on the block of the goal: round it the short way
    void Head() { float per = 4f * City.BLOCK, d = Mathf.Repeat(Along(Dest.door) - s, per); dirSign = d < per * 0.5f ? 1 : -1; }
    void Arrive()
    {
        var d = Dest; Dest = null; planT = Time.time + Random.Range(60f, 140f);
        if (d.open || d.kind == PlaceKind.Hawker) { if (Peds.JoinLine(d, this)) { line = d; mode = Mode.Stand; standTill = Time.time + 120f; } else if (!Sit(Peds.FreeSeat(d.counter, 22f), Random.Range(40f, 120f), true)) return; return; }
        if (Weather.Seeks(who) && d.kind == PlaceKind.Flats) { line = null; standTill = Time.time + Random.Range(35f, 90f); Go(d.door + d.outward * Random.Range(0.8f, 3.2f) + Vector3.Cross(Vector3.up, d.outward) * Random.Range(-4.5f, 4.5f), Mode.Stand); return; }   // (WORK) under the block until it lets up
        goal = d.door; line = null; Go(d.door, Mode.Leave); goalPlace = d;
    }
    Place goalPlace; float wetT;

    // ---------- every quarter of a second ----------
    void Think()
    {
        thinkT = Time.time + 0.25f; Vector3 p = transform.position; float now = Time.time; bool calm = Calm;
        // cars that come this way: on the pavement everybody jumps, on the crossing only for the player's
        if (mode != Mode.Free && !h.Seated)
        {
            bool kerb = City.BlockAt(p.x, p.z) != null;
            foreach (var m in Traffic.Movers())
            {
                if (m.speed < 2.5f) continue; Vector3 r = p - m.p; r.y = 0f; float dist2 = r.sqrMagnitude; bool mine = m.v && m.v.PlayerDriving; if (dist2 > 18f * 18f || !mine && (!kerb || City.BlockAt(m.p.x, m.p.z) == null)) continue; float t = Vector3.Dot(r, m.vel) / (m.speed * m.speed); if (t < 0f || t > (mine ? 1.4f : 0.9f)) continue;
                float aside = (r - m.vel * t).magnitude, half = m.v ? m.v.S.W * 0.5f : 1f; if (aside > half + 0.75f) continue; Jump(m.p + m.vel * t, 0.9f); if (Random.value < 0.4f && m.v && m.v.PlayerDriving) { if (Time.time >= h.ScreamAt) { h.ScreamAt = now + 4f; Voices.Say(h, Random.value < 0.5f ? Voices.Mood.Surprise : Voices.Mood.Scared); } } return;
            }
        }
        block = h.Seated ? null : Steps.CarAt(p, 0.3f);
        // others in the way: a step to one side, both to their own left if they are face to face
        dodgeTo = 0f;
        if (mode == Mode.Walk || mode == Mode.Cross)
        {
            Vector3 fw = transform.forward; float near = 2.6f * 2.6f; var P = Player.I;
            foreach (var o in Peds.People) { if (!o || o == h || o.Seated || o.Dead) continue; Vector3 r = o.transform.position - p; float m2 = r.x * r.x + r.z * r.z; if (m2 > near || Vector3.Dot(r, fw) < 0.2f) continue; if (lead && o == lead.h) continue; var ow = o.Walker; near = m2; float other = ow && ow.mode == Mode.Walk && ow.b == b ? ow.off + ow.dodge : InFrom(o.transform.position); dodgeTo = Mathf.Abs(other - off) > 0.75f ? 0f : other >= off ? -0.65f : 0.65f; }
            if (P && !P.car) { Vector3 r = P.transform.position - p; float m2 = r.x * r.x + r.z * r.z; if (m2 < near && Vector3.Dot(r, fw) > 0.1f) { float other = InFrom(P.transform.position); if (Mathf.Abs(other - off) < 0.8f) dodgeTo = other >= off ? -0.75f : 0.75f; } }
        }
        // (WORK) no umbrella and it pours: to the nearest roof
        if (calm && mode == Mode.Walk && Dest == null && !lead && !h.IsCop && Weather.Seeks(who) && now > wetT) { wetT = now + 20f; Dest = Weather.Refuge(p); if (Dest != null && Dest.block == b) Head(); }
        // rain and sun, the phone
        if (calm && !OnPhone && h.Holding != Human.Thing.Film)
        {
            bool wet = DayNight.Rain01 > 0.2f, glare = DayNight.SunElevation > 52f && DayNight.Cloud < 0.35f && h.Role == Human.Folk.Elderly && h.Female; bool up = who.umbrella && (wet || glare) && !h.Seated && h.Role != Human.Folk.Jogger && h.Role != Human.Folk.Rider && h.Role != Human.Folk.Builder && !h.IsCop;
            if (up) { if (h.Holding != Human.Thing.Umbrella) { h.Hold(Human.Thing.Umbrella); h.LookAt = null; } }
            else if (h.Holding == Human.Thing.Umbrella) h.Hold(Human.Thing.None);
            else if (now > phoneT && Talk.With != h)
            {
                bool on = h.Holding == Human.Thing.Phone; bool uses = !h.IsCop && h.Role != Human.Folk.Jogger && h.Role != Human.Folk.Builder && !eats; if (on) { h.Hold(Human.Thing.None); h.LookAt = null; phoneT = now + Random.Range(30f, 110f); } else if (uses && h.Holding == Human.Thing.None && (mode == Mode.Walk || mode == Mode.Stand || mode == Mode.Sit || mode == Mode.Wait)) { h.Hold(Human.Thing.Phone); phoneT = now + Random.Range(10f, 35f); } else phoneT = now + 15f;
            }
        }
        if (now > planT && mode == Mode.Walk && calm && !lead) { if (Dest == null) Plan(); else planT = now + 60f; }
        // tired feet
        if (calm && mode == Mode.Walk && !lead && Dest == null && !h.IsCop && Random.value < (h.Role == Human.Folk.Elderly ? 0.012f : 0.003f) && DayNight.Rain01 < 0.2f) { var q = Peds.FreeSeat(p, 14f); if (q != null) Sit(q, Random.Range(25f, 90f), false); }
    }
    // how far in from the kerb of this block's nearest side a point lies
    float InFrom(Vector3 p) => Mathf.Min(Mathf.Min(p.x - b.x0, b.x1 - p.x), Mathf.Min(p.z - b.z0, b.z1 - p.z));

    void Update()
    {
        if (h == null) return;
        if (h.Dead) { if (seat != null) seat.by = null; if (line != null) Peds.LeaveLine(line, this); h.LetGo(); enabled = false; return; }
        if (h.Ragdolled || h.Busy) { if (!down) h.LetGo(); down = true; if (h.Busy) h.Velocity = Vector3.zero; return; }
        float dt = Time.deltaTime, now = Time.time; if (dt <= 0f) return;   // paused
        if (down) { down = false; Rise(); if (mode != Mode.Free) Rejoin(); }   // back on their feet where they fell: walk to the pavement from there (they used to jump back to it)
        if (now >= thinkT) Think(); dodge = Mathf.MoveTowards(dodge, dodgeTo, dt * 1.3f);
        bool panic = now < panicUntil;
        h.Panic = panic ? Mathf.Max(h.Panic, 0.4f) : Mathf.MoveTowards(h.Panic, 0f, dt);
        if (Talk.With == h && !panic) { Vector3 to = Player.I ? Player.I.transform.position - transform.position : transform.forward; pace = 0f; h.Velocity = Vector3.zero; to.y = 0f; if (!h.Seated && to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), dt * 5f); if (Player.I) h.LookAt = Player.I.body.HeadPos; return; }   // in conversation
        if (h.Holding == Human.Thing.Phone && !h.Seated) h.LookAt = h.Center + transform.forward * 0.45f - Vector3.up * 0.12f;
        bool wet = DayNight.Rain01 > 0.2f && !who.umbrella; float v = panic ? runSpeed : speed * (wet ? 1.45f : h.Holding == Human.Thing.Phone ? 0.85f : 1f);   // each person runs at their own steady pace
        if (mode == Mode.Wait || mode == Mode.Stand || mode == Mode.Sit) pace = 0f; else if (mode == Mode.Go && (after == Mode.Wait || after == Mode.Sit || after == Mode.Stand)) v = Mathf.Min(v, 0.2f + Mathf.Sqrt(3f * Vector3.Distance(new Vector3(goal.x, transform.position.y, goal.z), transform.position)));   // slowing down to the kerb
        v = pace = Mathf.MoveTowards(pace, v, (panic ? 8f : 3.5f) * dt);
        Vector3 prev = transform.position;
        if (lead) { if (Beside(dt)) return; }
        switch (mode)
        {
            case Mode.Free:
            {
                Vector3 away = transform.position - threat; away.y = 0;
                if (away.sqrMagnitude < 0.01f) away = transform.forward; away.Normalize();
                Vector3 np = transform.position + away * v * dt; Steps.Free(ref np, prev, away, v, dt, ref side);
                if (now > freeUntil) { Rejoin(); return; } Put(np, prev, dt);
                return;
            }
            case Mode.Cross:
            {
                crossT += v * dt / crossLen;
                Vector3 np = Vector3.Lerp(crossFrom, crossTo, Mathf.Clamp01(crossT)) + Vector3.Cross(Vector3.up, (crossTo - crossFrom) / crossLen) * dodge * 0.8f * Mathf.Sin(Mathf.Clamp01(crossT) * Mathf.PI);
                Put(np, prev, dt);
                if (crossT >= 1f) { b = crossBlock; s = Along(transform.position); dodge = dodgeTo = 0f; lastCorner = crossS; Go(Pos(), Mode.Walk); if (Dest != null && Dest.block == b) Head(); }   // (from the kerb over the cycle path to the footpath)
                return;
            }
            case Mode.Go:
            {
                Vector3 to = goal - transform.position; to.y = 0f; float left = to.magnitude;
                if (left <= Mathf.Max(v * dt, 0.03f)) { mode = after; if (mode == Mode.Sit) TakeSeat(); else if (mode == Mode.Leave) exitT = now + 0.9f; else if (mode == Mode.Free) { Rejoin(); return; } else Place(new Vector3(goal.x, transform.position.y, goal.z), h.Velocity); return; }
                Vector3 dir = left < 3f || now < exitT ? to / left : Steps.Dir(transform.position, goal), np = transform.position + dir * Mathf.Min(v * dt, left); if (now > exitT && left > 1f) Steps.Free(ref np, prev, dir, v, dt, ref side);
                Put(np, prev, dt);
                return;
            }
            case Mode.Leave:
            {   // through the door, and he is gone
                var d = goalPlace; if (d == null) { Rejoin(); return; } Vector3 np = transform.position - d.outward * Mathf.Max(v, 0.8f) * dt; Put(np, prev, dt); if (now > exitT) Peds.Gone(this); return;
            }
            case Mode.Wait:
            {
                Place(transform.position, Vector3.zero); waitT += dt;
                if (City.CanCross(crossAxis, crossFrom) || panic) { mode = Mode.Cross; crossT = 0f; crossLen = Mathf.Max(0.5f, Vector3.Distance(crossFrom, crossTo)); }
                else if (waitT > 75f) Rejoin();   // nothing happens here: some other way
                return;
            }
            case Mode.Sit:
            {
                h.Velocity = Vector3.zero; if (eats) h.LookAt = Mathf.Repeat(now * 0.13f + GetHashCode() % 7, 1f) < 0.6f ? transform.position + transform.forward * 0.4f + Vector3.up * 0.35f : null; if (now > standTill || panic) { eats = false; Resume(); if (Random.value < 0.2f) h.Hold(Human.Thing.Bag); } return;
            }
            case Mode.Stand:
            {
                if (line != null) { Queue(dt, now, prev); return; }
                Vector3? f = face; if (talkTo) { if (talkTo.Dead || talkTo.Ragdolled || (talkTo.transform.position - prev).sqrMagnitude > 9f) standTill = 0f; f = talkTo.transform.position; h.LookAt = talkTo.HeadPos; if (now > chatT) { float r = Random.value; if (chatT > 0f) Voices.Say(h, r < 0.12f ? Voices.Mood.Laugh : r < 0.24f ? Voices.Mood.Hm : r < 0.5f ? Voices.Mood.Ask : Voices.Mood.Talk, 0.32f); chatT = now + Random.Range(1.8f, 5f); } } else if (f.HasValue && !OnPhone && h.Holding != Human.Thing.Phone) h.LookAt = f.Value + Vector3.up * 1.4f;
                h.Velocity = Vector3.zero; if (f.HasValue) { Vector3 d = f.Value - prev; d.y = 0f; if (d.sqrMagnitude > 0.04f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), dt * 3.5f); }
                if (now > standTill) { if (h.Holding == Human.Thing.Film) h.Hold(Human.Thing.None); Resume(); } return;
            }
            case Mode.Back:
            {   // backwards, the eyes on what is wrong
                Vector3 away = prev - threat; away.y = 0f; if (away.sqrMagnitude < 0.01f) away = -transform.forward; away.Normalize(); pace = Mathf.Min(pace, 1.1f); Vector3 np = prev + away * pace * dt; if (City.InsideBuilding(np, 0.3f) || City.BlockAt(np.x, np.z) == null) np = prev;
                h.LookAt = threat + Vector3.up * 1.3f; h.Velocity = (np - prev) / dt; transform.position = np; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-away), dt * 6f); if (now > standTill) Resume(); return;
            }
            case Mode.Follow:
            {
                var P = Player.I; if (!P || P.car || now > followTill) { var f = followed; followed = null; Resume(); f?.Invoke(this); return; } Vector3 to = P.transform.position - prev; to.y = 0f; float m = to.magnitude; h.LookAt = P.body.HeadPos;
                float want = m < 1.7f ? 0f : Mathf.Clamp(m - 1.2f, 0.8f, 3.4f); pace = Mathf.MoveTowards(pace, want, 4f * dt); Vector3 dir = m > 0.1f ? Steps.Dir(prev, P.transform.position) : Vector3.zero, np = prev + dir * pace * dt; Steps.Free(ref np, prev, dir, pace, dt, ref side); Put(np, prev, dt); if (m > 25f) followTill = 0f; return;
            }
        }
        // walking the loop; at each corner, sometimes cross to the next block
        float before = s;
        s += dirSign * v * dt; float per = 4f * City.BLOCK;
        if (Dest != null && Dest.block == b && !panic) { float to = Mathf.DeltaAngle(s * 360f / per, Along(Dest.door) * 360f / per) * per / 360f; if (Mathf.Abs(to) < 0.8f) { Arrive(); return; } }
        float S0 = Mathf.Repeat(before, per), S1 = Mathf.Repeat(s, per);
        for (int c = 0; c < 4; c++)
        {
            float cs = c * City.BLOCK;
            bool passed = dirSign > 0 ? (S0 < cs && S1 >= cs) || (c == 0 && S1 < S0) : (S0 > cs && S1 <= cs) || (c == 0 && S1 > S0);
            if (!passed || Mathf.Abs(Mathf.DeltaAngle(lastCorner * 360f / per, cs * 360f / per)) < 1f) continue;
            lastCorner = cs;
            if (Dest != null && Dest.block != b && !panic) TryCross(c, true); else if (Random.value < (panic ? 0.5f : 0.35f)) TryCross(c, false);
            break;
        }
        if (mode != Mode.Walk) return;
        Put(Pos(), prev, dt);
    }

    // beside the one he is out with; true: this frame is done
    bool Beside(float dt)
    {
        if (!lead || lead.h.Dead || lead.h.Ragdolled || !lead.Calm || !Calm || lead.mode == Mode.Sit || (lead.transform.position - transform.position).sqrMagnitude > 144f) { lead = null; Rejoin(); return true; }
        if (lead.Leaving) { goalPlace = lead.goalPlace; lead = null; Go(goalPlace.door, Mode.Leave); return true; }
        var t = lead.transform; Vector3 vel = lead.h.Velocity; vel.y = 0f; if (vel.sqrMagnitude > 0.1f) leadAt = vel.normalized; else if (leadAt.sqrMagnitude > 1.1f) leadAt = t.forward; Vector3 want = t.position + Vector3.Cross(Vector3.up, leadAt).normalized * 0.72f - leadAt * 0.12f, prev = transform.position, to = want - prev; to.y = 0f; float m = to.magnitude; pace = Mathf.MoveTowards(pace, m < 0.08f ? vel.magnitude : Mathf.Min(vel.magnitude + m * 1.6f, 3f), 5f * dt);
        Vector3 np = m > 0.01f ? prev + to * Mathf.Min(1f, pace * dt / m) : prev; if (City.InsideBuilding(np, 0.25f)) np = prev; np.y = t.position.y; if (block) Steps.Push(block, ref np, 0.28f); h.Velocity = Vector3.ClampMagnitude((np - prev) / dt, 3.5f); transform.position = np; Vector3 f = vel.sqrMagnitude > 0.1f ? vel : t.position - np; f.y = 0f; if (f.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(f), dt * 5f);
        b = lead.b; return true;
    }
    void TakeSeat()
    {
        if (seat == null) { Rejoin(); return; } transform.SetPositionAndRotation(seat.at, Quaternion.Euler(0f, seat.yaw, 0f)); h.Velocity = Vector3.zero; h.SeatDrop = Mathf.Repeat(seat.at.y - City.KERB, 3f) is > 0.3f and < 0.6f and float up ? up : 0.45f; h.Seated = true; if (eats && !plate) plate = Meals.Serve(h, seat); if (h.Holding == Human.Thing.Umbrella || h.Holding == Human.Thing.Bag) h.Hold(Human.Thing.None);
    }
    void Queue(float dt, float now, Vector3 prev)
    {
        int i = Peds.LineIndex(line, this); if (i < 0) { line = null; standTill = 0f; return; } Vector3 at = Peds.LineSpot(line, i), to = at - prev; to.y = 0f; float m = to.magnitude; Vector3 front = line.counter - line.outward - prev; front.y = 0f;
        pace = m > 0.12f ? Mathf.Min(1.2f, m * 1.5f + 0.3f) : 0f; Vector3 dir = m > 3f ? Steps.Dir(prev, at) : m > 0.01f ? to / m : Vector3.zero, np = prev + dir * Mathf.Min(pace * dt, m); if (m > 3f) Steps.Free(ref np, prev, dir, pace, dt, ref side); if (pace > 0f) Put(np, prev, dt); else { h.Velocity = Vector3.zero; if (front.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(front), dt * 4f); }
        if (i == 0 && m < 0.4f && Peds.Served(line, now)) { var p = line; Rise(); if (h.Role == Human.Folk.Rider) { planT = now; Rejoin(); return; } if (!Sit(Peds.FreeSeat(p.counter, 22f), Random.Range(40f, 120f), true)) { h.Hold(Human.Thing.Bag); planT = now + 20f; Rejoin(); } }
    }

    // corner c: 0 SW, 1 SE, 2 NE, 3 NW. Cross either east/west (over a road running along z, axis 1) or north/south (axis 0).
    void TryCross(int c, bool towards)
    {
        int ex = (c == 1 || c == 2) ? 1 : -1, ez = (c == 2 || c == 3) ? 1 : -1; bool ew = Random.value < 0.5f;
        if (towards) { bool x = (Dest.block.i - b.i) * ex > 0, z = (Dest.block.j - b.j) * ez > 0; if (!x && !z) return; ew = x && (!z || ew); }   // only a crossing that brings him nearer; the next corner has the others
        int di = ew ? ex : 0, dj = ew ? 0 : ez, nc = ew ? c == 0 ? 1 : c == 1 ? 0 : c == 2 ? 3 : 2 : c == 0 ? 3 : c == 1 ? 2 : c == 2 ? 1 : 0;
        int ni = b.i + di, nj = b.j + dj;
        if (ni < 0 || nj < 0 || ni >= City.N || nj >= City.N) return;
        var nb = City.Blocks[ni, nj];
        // across on the zebra (its middle 7 m from the corner), waiting 0.9 m from the kerb
        float at = 7f + (off - 5.95f) * 0.9f; crossFrom = ew ? Corner(b, c, 0.9f, at) : Corner(b, c, at, 0.9f); crossTo = ew ? Corner(nb, nc, 0.9f, at) : Corner(nb, nc, at, 0.9f);
        crossBlock = nb; crossS = nc * City.BLOCK; crossAxis = ew ? 1 : 0; waitT = 0f;
        Go(crossFrom, Mode.Wait);   // walk along the kerb to the crossing, then wait there
    }
    static Vector3 Corner(City.Block k, int c, float x, float z) => new Vector3(c == 0 || c == 3 ? k.x0 + x : k.x1 - x, City.KERB, c < 2 ? k.z0 + z : k.z1 - z);   // x, z: metres in from the kerbs of corner c

    void Go(Vector3 to, Mode then) { goal = to; after = then; mode = Mode.Go; }
    // back onto the nearest pavement loop
    void Rejoin()
    {
        var p = transform.position;
        b = City.BlockNear(p);
        s = Along(p); dodge = dodgeTo = 0f; lastCorner = -1f;
        Go(Pos(), Mode.Walk); if (Dest != null && Dest.block == b) Head();
    }
    // how far round this block's pavement loop the point nearest to p lies
    float Along(Vector3 p)
    {
        float dx0 = p.x - b.x0, dx1 = b.x1 - p.x, dz0 = p.z - b.z0, dz1 = b.z1 - p.z;
        float m = Mathf.Min(Mathf.Min(dx0, dx1), Mathf.Min(dz0, dz1));
        float B = City.BLOCK;
        return m == dz0 ? Mathf.Clamp(p.x - b.x0, 0, B) : m == dx1 ? B + Mathf.Clamp(p.z - b.z0, 0, B) : m == dz1 ? 2 * B + Mathf.Clamp(b.x1 - p.x, 0, B) : 3 * B + Mathf.Clamp(b.z1 - p.z, 0, B);
    }
    // shoved aside by the player's shoulder
    public void Shove(Vector3 by) { if (h.Seated || mode == Mode.Leave) return; Vector3 np = transform.position + by; if (City.InsideBuilding(np, 0.25f)) return; transform.position = np; if (mode == Mode.Walk) { float room = InFrom(np); dodge = Mathf.Clamp(room - off, -1f, 1f); } }

    void Put(Vector3 np, Vector3 prev, float dt)
    {
        if (block) Steps.Push(block, ref np, 0.28f); np.y = City.BlockAt(np.x, np.z) != null ? City.KERB : 0f; Vector3 v = (np - prev) / Mathf.Max(dt, 1e-4f); Place(np, v.sqrMagnitude > 64f ? v.normalized * pace : v);
    }
    void Place(Vector3 p, Vector3 vel)
    {
        transform.position = p;
        vel.y = 0; h.Velocity = vel;
        if (vel.sqrMagnitude > 0.04f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(vel), Time.deltaTime * 8f);
        else if (mode == Mode.Wait) { Vector3 d = crossTo - crossFrom; d.y = 0; if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 4f); }
    }
}

public static class Peds
{
    public static Transform Root;
    public static readonly List<Human> People = new List<Human>();
    static int aheadWas; static float swapT, timer, sayT, beatT, shadyT, meetT, greetT; static int lookAt; static Human shady; static Ped waitsFor; static City.Block waitB; static float waitS, waitOff;
    public static int Target = 46;
    // how many are about on their own feet (drivers and those who sit in something do not count: with 30 cars around, nobody ever waited for a bus or took a train)
    static int afoot, afootAt = -1; public static int Afoot { get { if (afootAt == Time.frameCount) return afoot; afootAt = Time.frameCount; afoot = 0; foreach (var h in People) if (h && !h.Seated) afoot++; return afoot; } }
    public const float More = 1.25f, FAR = 135f;   // people keep closer to the player than they did (135 m instead of 170), so that with a quarter more of them the streets around him are twice as full
    public static bool Full { get; private set; }   // as many walkers as there should be
    public class Seat { public Vector3 at; public float yaw; public Ped by; public bool table, taken; }   // at: the middle of the seat's surface; yaw: where the knees point
    static readonly List<Seat> seats = new List<Seat>();
    class Row { public readonly List<Ped> who = new List<Ped>(); public float next; } static readonly Dictionary<Place, Row> lines = new Dictionary<Place, Row>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Root = null; People.Clear(); swapT = timer = sayT = beatT = shadyT = meetT = greetT = 0f; lookAt = 0; shady = null; waitsFor = null; waitB = null; Full = false; seats.Clear(); lines.Clear(); }   // Domain Reload can be off: statics would keep destroyed objects from the last Play

    public static void Init(Transform parent)
    {
        Root = new GameObject("People").transform; Root.SetParent(parent, false); Human.PreloadLooks(); Homes.Init(); Talk.Init(); beatT = 20f;
        foreach (var q in City.BusStops) { Vector3 inw = new Vector3(-q.travel.z, 0f, q.travel.x), m = q.at + inw * 0.91f; for (int k = -1; k <= 1; k += 2) AddSeat(m + q.travel * 0.55f * k + Vector3.up * 0.47f, Quaternion.LookRotation(-inw).eulerAngles.y); }   // the benches of the bus shelters (as City.Shelter puts them)
    }
    // ---------- for the builders of the city, the interiors and the buses ----------
    public static void AddSeat(Vector3 at, float yaw, bool table = false) => seats.Add(new Seat { at = at, yaw = yaw, table = table });
    // the nearest free stool at a table (the player's)
    public static Seat FreeTable(Vector3 near, float r) { Seat best = null; float bd = r * r; foreach (var q in seats) { if (!q.table || q.taken || q.by) continue; float x = q.at.x - near.x, z = q.at.z - near.z, d = x * x + z * z; if (d < bd && Mathf.Abs(q.at.y - near.y) < 2f) { bd = d; best = q; } } return best; }
    // a park bench as City.Bench places it: feet of the bench at p, the back rest behind
    public static void Bench(Vector3 p, float yaw) { var q = Quaternion.Euler(0f, yaw, 0f); AddSeat(p + q * new Vector3(-0.42f, 0.46f, 0.04f), yaw); AddSeat(p + q * new Vector3(0.42f, 0.46f, 0.04f), yaw); }
    public static Seat FreeSeat(Vector3 near, float r) { Seat best = null; float bd = r * r; foreach (var q in seats) { if (q.taken) continue; if (q.by != null) { if (!q.by) q.by = null; else continue; } float d = (q.at - near).sqrMagnitude; if (d < bd && (best == null || Random.value < 0.7f)) { bd = d; best = q; } } return best; }

    public static Vector3 Flat(Vector3 p) { p.y = City.BlockAt(p.x, p.z) != null ? City.KERB : 0f; return p; }

    // ---------- queues ----------
    public static bool JoinLine(Place p, Ped w) { if (!lines.TryGetValue(p, out var l)) lines[p] = l = new Row(); l.who.RemoveAll(x => !x || x.h.Dead); if (l.who.Count >= 6) return false; if (l.who.Count == 0) l.next = Time.time + Random.Range(8f, 16f); l.who.Add(w); return true; }
    public static void LeaveLine(Place p, Ped w) { if (lines.TryGetValue(p, out var l)) l.who.Remove(w); }
    public static int LineIndex(Place p, Ped w) => lines.TryGetValue(p, out var l) ? l.who.IndexOf(w) : -1;
    public static Vector3 LineSpot(Place p, int i) => Flat(p.counter + p.outward * (0.2f + 0.8f * i));
    public static bool Served(Place p, float now) { if (!lines.TryGetValue(p, out var l) || now < l.next) return false; l.next = now + Random.Range(8f, 16f); return true; }

    // ---------- making and removing people ----------
    static Human New(Vector3 at, Human.Look l) => Human.Create(Root, at, l);
    // who is about at this hour
    static Human.Look Look()
    {
        float hr = DayNight.Hours; bool night = hr > 22.5f || hr < 5.5f, rush = hr > 6.8f && hr < 9.5f || hr > 12f && hr < 14f || hr > 17.3f && hr < 20f, school = hr > 6.3f && hr < 8f || hr > 13f && hr < 18.5f, cool = hr > 5.5f && hr < 9f || hr > 17.5f && hr < 21.5f, meal = hr > 11f && hr < 14f || hr > 17f && hr < 21f;
        float c = 34f, o = night ? 3f : rush ? 32f : 15f, st = school ? 13f : 2f, bu = hr > 7f && hr < 18.5f ? 5f : 0f, el = night ? 1f : cool ? 16f : 9f, cl = night ? 3f : 4f, ri = meal ? 8f : 4f, jo = cool ? 8f : 0.6f, to = hr > 9f && hr < 22f ? 6f : 1f, r = Random.value * (c + o + st + bu + el + cl + ri + jo + to);
        var l = Human.RandomLook(); l.folk = (r -= c) < 0f ? Human.Folk.Casual : (r -= o) < 0f ? Human.Folk.Office : (r -= st) < 0f ? Human.Folk.Student : (r -= bu) < 0f ? Human.Folk.Builder : (r -= el) < 0f ? Human.Folk.Elderly : (r -= cl) < 0f ? Human.Folk.Cleaner : (r -= ri) < 0f ? Human.Folk.Rider : (r -= jo) < 0f ? Human.Folk.Jogger : Human.Folk.Tourist;
        if (l.folk == Human.Folk.Builder) l.female = false; if (l.folk == Human.Folk.Student) l.height = Mathf.Clamp(l.height - Random.Range(0f, 0.12f), 1.45f, 1.8f); if (l.folk == Human.Folk.Elderly) l.height = Mathf.Clamp(l.height - 0.05f, 1.45f, 1.76f); if (l.folk == Human.Folk.Jogger) l.build = Mathf.Min(l.build, 1f);
        float q = Random.value; l.pack = l.folk == Human.Folk.Student ? q < 0.85f : l.folk == Human.Folk.Tourist ? q < 0.7f : l.folk == Human.Folk.Casual && q < 0.18f;
        q = Random.value; l.hat = l.folk == Human.Folk.Rider ? Human.Hat.Cap : l.folk == Human.Folk.Tourist ? q < 0.5f ? Human.Hat.Sun : Human.Hat.None : l.folk == Human.Folk.Elderly ? q < 0.2f ? Human.Hat.Sun : q < 0.4f ? Human.Hat.Cap : Human.Hat.None : l.folk == Human.Folk.Jogger || l.folk == Human.Folk.Cleaner ? q < 0.5f ? Human.Hat.Cap : Human.Hat.None : l.folk == Human.Folk.Casual && q < 0.14f ? Human.Hat.Cap : Human.Hat.None; return l;
    }
    public static Human Spawn(Vector3 near, float minD, float maxD) => Spawn(near, minD, maxD, false);
    public static Human Spawn(Vector3 near, float minD, float maxD, bool avoidView)
    {
        // most of them in the street he is in and ahead of him: spread evenly over all the pavements around, nearly all were behind houses or behind his back
        Vector3 p = default; City.Block blk = null; int side = 0; var cam = GameKit.Cam; Vector3 fw = cam ? cam.transform.forward : Vector3.forward; fw.y = 0f; fw.Normalize(); float rx = City.Road(City.NearestRoad(near.x)), rz = City.Road(City.NearestRoad(near.z)); int most = avoidView && Random.value < 0.8f ? 10 : 1;
        for (int t = 0; t < most; t++) { p = City.SidewalkPoint(near, minD, most > 1 ? maxD + 35f : maxD, out blk, out side); if (blk == null) continue; Vector3 to = p - near; if ((Mathf.Abs(p.x - rx) < 17f || Mathf.Abs(p.z - rz) < 17f) && Vector3.Dot(to, fw) > 0.15f * to.magnitude) break; }
        if (blk == null || (avoidView && Traffic.InView(p, Vector3.Distance(p, near), 110f))) return null;   // nobody appears out of thin air close by; the next try is soon
        float local = City.AlongSide(blk, side, p);   // the perimeter coordinate of p on its side
        return At(p, blk, side * City.BLOCK + local, Random.Range(City.FOOTLO, City.FOOTHI), Look());
    }
    static Human At(Vector3 p, City.Block blk, float s, float off, Human.Look l)
    {
        var h = New(p, l); var ped = h.gameObject.AddComponent<Ped>(); ped.Init(blk, s, off); Watch(h);
        if (waitsFor == null && l.folk != Human.Folk.Jogger && l.folk != Human.Folk.Rider && l.folk != Human.Folk.Elderly && (l.cop || Random.value < 0.22f)) { waitsFor = ped; waitB = blk; waitS = s; waitOff = off; }   // somebody is with him, made in a later frame
        return h;
    }
    // out of a building into the street, in plain view if need be: that is where people come from
    static Human FromDoor(Vector3 near)
    {
        if (Places.All.Count == 0) return null; float hr = DayNight.Hours;
        for (int t = 0; t < 12; t++)
        {
            var q = Places.All[Random.Range(0, Places.All.Count)]; if (q.secret || q.open || q.block == null) continue; float d = (q.door - near).sqrMagnitude; if (d < 14f * 14f || d > 110f * 110f) continue; if (t < 7) { var cm = GameKit.Cam; if (cm && Vector3.Dot(q.door - near, cm.transform.forward) < 0f) continue; } bool flats = q.Tower; if (!flats && (hr < 7f || hr > 22f)) continue; if (Interiors.Inside == q) continue;
            var h = New(q.door, Look()); var ped = h.gameObject.AddComponent<Ped>(); ped.Init(q.block, 0f, Random.Range(City.FOOTLO, City.FOOTHI)); ped.From(q); Watch(h); return h;
        }
        return null;
    }
    // customers step out of the shops of the street he walks along: so the pavement before him fills without anybody appearing out of thin air
    static Human FromShop(Vector3 near)
    {
        float hr = DayNight.Hours; if (hr < 7.5f || hr > 22.5f || !GameKit.Cam) return null; Vector3 fw = GameKit.Cam.transform.forward; float rx = City.Road(City.NearestRoad(near.x)), rz = City.Road(City.NearestRoad(near.z));
        for (int t = 0; t < 10; t++)
        {
            var p = City.SidewalkPoint(near, 13f, 85f, out var blk, out int side); if (blk == null || Mathf.Abs(p.x - rx) > 17f && Mathf.Abs(p.z - rz) > 17f || Vector3.Dot(p - near, fw) < 0f) continue;
            foreach (var r in NightGlow.Shops)
            {
                Vector3 q = new Vector3(Mathf.Clamp(p.x, r.xMin + 1f, r.xMax - 1f), City.KERB, Mathf.Clamp(p.z, r.yMin + 1f, r.yMax - 1f)), o = p - q; o.y = 0f; if (o.sqrMagnitude > 64f || o.sqrMagnitude < 0.5f || Mathf.Abs(o.x) > 0.3f && Mathf.Abs(o.z) > 0.3f) continue; o = Mathf.Abs(o.x) > Mathf.Abs(o.z) ? new Vector3(Mathf.Sign(o.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(o.z));
                q += o; var h = New(q, Look()); var ped = h.gameObject.AddComponent<Ped>(); ped.Init(blk, side * City.BLOCK + City.AlongSide(blk, side, p), Random.Range(City.FOOTLO, City.FOOTHI)); ped.From(q, o); Watch(h); return h;
            }
        }
        return null;
    }
    public static void Gone(Ped w) { if (!w) return; People.Remove(w.h); if (w.h) Object.Destroy(w.h.gameObject); }

    // every person reports to the crime system when hurt or killed
    public static void Watch(Human h)
    {
        if (!People.Contains(h)) People.Add(h);
        if (h.Watched) return; h.Watched = true; h.OnHurt += Hurt;   // listened to once, however often they change hands
    }
    static void Hurt(Human who, float dmg, Human by)
    {
        if (dmg > 2f && (!who.Dead || Random.value < 0.5f)) Voices.Say(who, Voices.Mood.Pain, who.Dead ? 0.35f : 0.5f);
        if (by == null || !by.IsPlayer) { if (by != null) Panic(who.transform.position, 25f, 12f); return; }
        if (who.Dead) Stats.Kill(who.IsCop);
        Crime.Report(who.Dead ? (who.IsCop ? Crime.Kind.KillCop : Crime.Kind.Kill) : (who.IsCop ? Crime.Kind.AssaultCop : Crime.Kind.Assault), who.transform.position, by);
        Panic(who.transform.position, 30f, 20f);
        if (who.Dead && !who.IsCop && Random.value < 0.7f) Pickups.Cash(who.transform.position + Vector3.up * 0.3f, Random.Range(5, 120));
    }
    public static void Forget(Human h) { People.Remove(h); }
    public static void Drop(Human h) { if (!h) return; Forget(h); Object.Destroy(h.gameObject); }   // out of the world

    public static void Adopt(Human h, bool panic, Vector3 from)
    {
        h.transform.SetParent(Root, true); h.Wheel = null; Watch(h);
        if (h.Dead) { if (!h.Ragdolled) h.Ragdoll(Vector3.zero, h.Center); return; }   // someone who died at the wheel and is pulled out falls; they used to be left sitting in the air
        Vector3 at = h.transform.position;   // Init places a walker on its block's pavement: keep them where they actually are
        var ped = Walker(h, at); h.transform.position = Flat(at);
        ped.SetFree(from, panic ? 5f : 1f);
    }
    static Ped Walker(Human h, Vector3 at) { if (!h.gameObject.TryGetComponent<Ped>(out var ped)) ped = h.gameObject.AddComponent<Ped>(); ped.enabled = true; ped.Init(City.BlockAt(at.x, at.z) ?? City.Blocks[City.N / 2, City.N / 2], 0f, 2f); return ped; }
    // an officer whose hunt is over goes back to walking his beat
    public static void Beat(Human h) { if (!h || h.Dead) return; Vector3 at = h.transform.position; h.transform.SetParent(Root, true); h.Aiming = false; h.LookAt = null; var old = h.Walker; if (old) { h.Walker = null; Object.Destroy(old); } var ped = h.gameObject.AddComponent<Ped>(); ped.Init(City.BlockAt(at.x, at.z) ?? City.Blocks[City.N / 2, City.N / 2], 0f, 2f); h.transform.position = at; ped.Stand(Random.Range(1f, 4f)); Watch(h); }

    // people within 'radius' who can hear or see something terrible run from it
    public static void Panic(Vector3 at, float radius, float secs)
    {
        for (int i = People.Count - 1; i >= 0; i--)
        {
            var h = People[i]; if (h == null || h.Dead || h.IsCop) continue; float d2 = (h.transform.position - at).sqrMagnitude; if (!h.Walker || d2 > radius * radius) continue;
            h.Walker.Scare(at, secs * Mathf.Lerp(1.1f, 0.5f, h.Walker.who != null ? h.Walker.who.nerve : 0.5f));
        }
    }
    // a horn: whoever stands on the road in front of it hurries, whoever is close looks round
    public static void Horn(Vector3 at, Vector3 forward)
    {
        foreach (var h in People) { if (!h || h.Dead || h.Seated || !h.Walker || !h.Walker.Calm) continue; Vector3 d = h.transform.position - at; float m = d.magnitude; if (m > 16f) continue; if (City.BlockAt(h.transform.position.x, h.transform.position.z) == null && Vector3.Dot(d, forward) > 0.7f * m) h.Walker.SetFree(at - forward * 2f, 0.8f); else if (m < 9f && Random.value < 0.35f) { h.Walker.React(Ped.Reaction.Stare, at, 1.6f); if (h.Walker.who.temper > 0.8f) Say(h, Random.value < 0.5f ? "Horn for what?" : "Wah, so loud."); } }
    }
    // a line at the bottom of the screen, when nobody else is talking and the speaker is near enough to be heard
    public static void Say(Human h, string line)
    {
        var p = Player.I; if (!h || !p || Hud.MenuOpen || Game.Over) return; float d2 = (h.transform.position - p.transform.position).sqrMagnitude; if (d2 > 40f * 40f || Time.time < sayT && !h.IsCop) return; Voices.Line(h, line); if (Hud.Talking || d2 > 22f * 22f) return; sayT = Time.time + 2.5f;   // heard further than it is understood
        var w = h.Walker ? h.Walker.who : null; Hud.Talk(h.transform, h.IsCop ? "Officer" : w != null && w.met ? w.name : "Passer-by", line);
    }

    // the player's shoulder: nobody is walked through
    static readonly string[] bump = { "Eh, watch it lah!", "Oi, careful!", "Excuse me!", "Walk properly can?", "Aiyo, slow down.", "Eh hello, got eyes or not?", "Sorry ah... no wait, you should be sorry." };
    static void Shoulders(Player p, float dt)
    {
        if (p.car || Cycle.Mine || p.body.Ragdolled || p.body.Dead) return; Vector3 at = p.transform.position, pv = p.body.Velocity; pv.y = 0f; float now = Time.time;
        for (int i = People.Count - 1; i >= 0; i--)
        {
            var h = People[i]; if (!h || h.Dead || h.Seated || h.Ragdolled || !h.Walker) continue; Vector3 d = h.transform.position - at; if (Mathf.Abs(d.y) > 1.2f) continue; d.y = 0f; float m2 = d.sqrMagnitude; if (m2 > 0.55f * 0.55f) continue; float m = Mathf.Sqrt(m2); Vector3 n = m > 0.02f ? d / m : h.transform.right; h.Walker.Shove(n * Mathf.Min(0.55f - m, 4f * dt));
            float hit = Vector3.Dot(pv - h.Velocity, n); var w = h.Walker.who; if (hit < 1.3f || now - w.bumpedAt < 6f || !h.Walker.Calm) continue; w.bumpedAt = now; Synth.At(Synth.Thud(), h.Center, 0.25f, 1.2f);
            if (hit > 5.2f && h.Role != Human.Folk.Builder) { h.Fall(1.6f, n * 45f); Crime.Report(Crime.Kind.Assault, at, p.body); w.angryUntil = now + 60f; Say(h, "Aiyo! Mad ah you?"); }   // run over at a sprint
            else { h.Walker.React(Ped.Reaction.Stare, at, 2.2f); if (w.temper > 0.75f) w.angryUntil = now + 25f; Say(h, h.IsCop ? "Watch where you're going." : bump[Random.Range(0, bump.Length)]); }
        }
    }
    // two who pass each other know each other: they stop for a chat; sometimes somebody greets the player
    static void Meet(Player p)
    {
        float now = Time.time; if (now > meetT && People.Count > 3)
        {
            meetT = now + 1.1f; var a = People[Random.Range(0, People.Count)]; if (a && a.Walker && a.Walker.Idle && !a.IsCop && a.Role != Human.Folk.Jogger && a.Role != Human.Folk.Rider && a.Walker.who.chatty > 0.35f && DayNight.Rain01 < 0.3f)
                foreach (var o in People) { if (!o || o == a || !o.Walker || !o.Walker.Idle || o.IsCop || o.Role == Human.Folk.Jogger || (o.transform.position - a.transform.position).sqrMagnitude > 3.2f * 3.2f || City.BlockAt(o.transform.position.x, o.transform.position.z) == null || City.BlockAt(a.transform.position.x, a.transform.position.z) == null) continue; float t = Random.Range(14f, 45f); a.Walker.Stand(t, null, o); o.Walker.Stand(t + Random.Range(-1f, 1f), null, a); break; }
        }
        if (now > greetT && !p.car && !Hud.Talking && Crime.Stars == 0)
        {
            greetT = now + 3f; foreach (var h in People) if (h && h.Walker && h.Walker.Idle && !h.IsCop && h.Walker.who.chatty > 0.8f && (h.transform.position - p.transform.position).sqrMagnitude < 2.6f * 2.6f && Vector3.Dot(h.transform.forward, p.transform.position - h.transform.position) > 0f && Exposure.Now < Exposure.State.Handgun) { greetT = now + Random.Range(50f, 110f); h.Walker.React(Ped.Reaction.Stare, p.transform.position, 1.2f); Say(h, Talk.Greeting(h)); break; }
        }
    }

    public static void Tick(Vector3 player)
    {
        Talk.Tick(); Talk.Errands(); var P = Player.I; float dt = Time.deltaTime; if (P) { Shoulders(P, dt); Meet(P); if (P.car && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.hKey.wasPressedThisFrame && !Hud.MenuOpen) Horn(P.car.transform.position, P.car.transform.forward); }
        for (int n = Mathf.Min(3, People.Count); n > 0; n--) { lookAt = (lookAt + 1) % People.Count; var h = People[lookAt]; if (h && !h.Dead) h.Detail((h.transform.position - player).sqrMagnitude < 50f * 50f); }
        // the one who belongs to somebody made just now
        if (waitsFor != null) { if (!waitsFor || !waitsFor.Idle) waitsFor = null; else if (Budget.Free) { var w = waitsFor; waitsFor = null; var l = Look(); if (w.h.IsCop) l = Crime.CopLook(false); else if (l.folk == Human.Folk.Jogger || l.folk == Human.Folk.Rider || l.folk == Human.Folk.Elderly || l.folk == Human.Folk.Builder) l.folk = Human.Folk.Casual; if (w.h.Role == Human.Folk.Student || w.h.Role == Human.Folk.Builder) { l.folk = w.h.Role; if (l.folk == Human.Folk.Builder) l.female = false; } var h = New(w.transform.position, l); var ped = h.gameObject.AddComponent<Ped>(); ped.Init(waitB, waitS, waitOff); h.transform.position = w.transform.position - w.transform.forward * 0.4f + w.transform.right * 0.6f; ped.With(w); Watch(h); return; } }
        timer -= dt; if (timer > 0f && !Traffic.Rush) return; timer = 0.3f;
        int alive = 0, beat = 0, ahead = 0; float roadX = City.Road(City.NearestRoad(player.x)), roadZ = City.Road(City.NearestRoad(player.z)); Vector3 look = GameKit.Cam ? GameKit.Cam.transform.forward : Vector3.forward; look.y = 0f;
        for (int i = People.Count - 1; i >= 0; i--)
        {
            var h = People[i];
            if (h == null) { People.RemoveAt(i); continue; }
            if (h.Seated && !h.Walker || (h.IsCop && h.TryGetComponent<Cop>(out _))) continue;   // drivers belong to their cars, officers on a case to Crime; an officer the player threw out of a car walks off like anyone else
            float d2 = (h.transform.position - player).sqrMagnitude;
            if (d2 > FAR * FAR && (d2 > 170f * 170f || !Traffic.InView(h.transform.position, Mathf.Sqrt(d2), 170f)) || (h.Dead && (d2 > 90f * 90f || (h.TryGetComponent<DeadTimer>(out var t) && t.Expired))))
            { People.RemoveAt(i); Object.Destroy(h.gameObject); timer = 0f; return; }   // one per frame
            // whoever is far behind him and out of sight makes room for somebody ahead
            Vector3 pos = h.transform.position; bool mine = Mathf.Abs(pos.x - roadX) < 17f || Mathf.Abs(pos.z - roadZ) < 17f, front = Vector3.Dot(pos - player, look) > 0f; if (mine && front && !h.Dead && d2 < 105f * 105f) ahead++;
            if (Full && !h.Dead && !h.IsCop && Time.time > swapT && h != shady && (d2 > 92f * 92f && !front || aheadWas < Target * 0.6f && d2 > 48f * 48f && !(mine && front)) && !Traffic.InView(pos, Mathf.Sqrt(d2), 170f)) { swapT = Time.time + 0.35f; People.RemoveAt(i); Object.Destroy(h.gameObject); timer = 0f; return; }
            if (h.Dead && !h.TryGetComponent<DeadTimer>(out _)) h.gameObject.AddComponent<DeadTimer>();
            if (!h.Dead) { if (h.IsCop) beat++; else alive++; }
        }
        aheadWas = ahead;
        // a pair on the beat now and then, while nothing is going on
        if (Time.time > beatT && !Traffic.Rush && Budget.Free) { if (beat == 0 && Crime.Stars == 0) { var p = City.SidewalkPoint(player, 60f, 120f, out var blk, out int side); if (blk != null && !Traffic.InView(p, Vector3.Distance(p, player), 120f)) { float local = City.AlongSide(blk, side, p); waitsFor = null; At(p, blk, side * City.BLOCK + local, 1.9f, Crime.CopLook(false)); beatT = Time.time + Random.Range(100f, 220f); return; } beatT = Time.time + 2f; } else beatT = Time.time + 40f; }
        float hr = DayNight.Hours; Shady(player, hr);
        float density = hr > 23.5f || hr < 5.5f ? 0.25f : hr < 7f || hr > 21f ? 0.6f : hr > 11.5f && hr < 14f || hr > 17f && hr < 20f ? 1.1f : 1f;
        Full = alive >= Target * More * density * (DayNight.Rain01 > 0.5f ? 0.6f : 1f); if (Full) return;
        if (!Budget.Free) { timer = 0f; return; } if (!Traffic.Rush && ahead < Target * 0.6f && Random.value < 0.7f && FromShop(player) != null) return; if (!Traffic.Rush && Random.value < 0.45f && FromDoor(player) != null) return; if (Spawn(player, Traffic.Rush ? 14f : 40f, 115f, !Traffic.Rush) == null) timer = 0.05f;
    }
    // after nine in the evening somebody in dark clothes and a cap stands about where few people pass: he has heard of things
    static void Shady(Vector3 player, float hr)
    {
        bool time = hr > 21f || hr < 4.5f; if (shady) { if (!time && shady.Walker) shady = null; return; } if (!time || Time.time < shadyT || !Budget.Free) return; shadyT = Time.time + 25f;
        var p = City.SidewalkPoint(player, 45f, 105f, out var blk, out int side); if (blk == null || Traffic.InView(p, Vector3.Distance(p, player), 110f)) return; Vector3 mid = new Vector3((blk.x0 + blk.x1) * 0.5f, 0f, (blk.z0 + blk.z1) * 0.5f), inw = mid - p; inw.y = 0f; inw = Mathf.Abs(inw.x) > Mathf.Abs(inw.z) ? new Vector3(Mathf.Sign(inw.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(inw.z));
        var l = Human.RandomLook(); l.folk = Human.Folk.Casual; l.set = 1; l.remy = false; l.hat = Human.Hat.Cap; var h = New(p, l); var ped = h.gameObject.AddComponent<Ped>(); ped.Init(blk, 0f, 2.6f); h.transform.position = p; ped.who.lead = true; ped.who.nerve = 0.95f; ped.who.civic = 0f; ped.who.job = "this and that"; ped.Stand(240f, p - inw * 4f); Watch(h); shady = h; shadyT = Time.time + 260f;
    }
}

public class DeadTimer : MonoBehaviour { float t0; void Awake() { t0 = Time.time; } public bool Expired => Time.time - t0 > 90f; }

// Cash dropped by people and found on the street: walk over it to pick it up.
public static class Pickups
{
    class Item { public GameObject go; public int amount; public float t; }
    static readonly List<Item> items = new List<Item>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { items.Clear(); }   // Domain Reload can be off: statics would keep destroyed objects from the last Play
    public static void Cash(Vector3 p, int amount)
    {
        var go = new GameObject("cash"); go.transform.position = p;
        go.AddComponent<MeshFilter>().sharedMesh = GameKit.Prim(PrimitiveType.Cube);
        go.AddComponent<MeshRenderer>().sharedMaterial = GameKit.Mat(new Color(0.35f, 0.6f, 0.35f), 0.3f, key: "cash");
        go.transform.localScale = new Vector3(0.16f, 0.02f, 0.07f);   // a folded bundle of notes
        var rb = go.AddComponent<Rigidbody>(); rb.mass = 0.05f; go.AddComponent<BoxCollider>();
        rb.linearVelocity = Random.insideUnitSphere * 1.5f + Vector3.up * 2f;
        go.layer = Human.RAGDOLL;
        items.Add(new Item { go = go, amount = amount, t = Time.time });
    }
    public static void Tick(Vector3 player)
    {
        for (int i = items.Count - 1; i >= 0; i--)
        {
            var it = items[i];
            if (it.go == null) { items.RemoveAt(i); continue; }
            if (!Player.I) return;
            if (Time.time - it.t > 0.8f && (it.go.transform.position - player).sqrMagnitude < 1.2f * 1.2f)
            {
                Player.I.Money += it.amount; Hud.Toast("+$" + it.amount);
                Synth.Play2D(Synth.Click(), 0.4f);
                Object.Destroy(it.go); items.RemoveAt(i);
            }
            else if (Time.time - it.t > 120f) { Object.Destroy(it.go); items.RemoveAt(i); }
        }
    }
}
