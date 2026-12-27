using System.Collections.Generic;
using UnityEngine;

// Pedestrians walk the pavements around their block at 1.2-1.5 m/s (the measured average is ~1.34 m/s), cross at the zebra crossings when the
// green man shows, and run (4-6 m/s) from gunfire, which they hear after the sound reaches them, and from bodies they see.
public class Ped : MonoBehaviour
{
    public Human h;
    City.Block b; float s; int dirSign = 1; float off, speed, runSpeed = 5f;
    enum Mode { Walk, Wait, Cross, Free, Go }
    Mode mode, after; Vector3 goal; bool down;   // Go: straight to a spot, then on with "after"
    Vector3 crossFrom, crossTo; City.Block crossBlock; float crossS, crossT, crossLen; int crossAxis;
    float panicUntil, freeUntil; Vector3 threat; bool decided;
    float lastCorner = -1f, pace;   // pace: the speed now; nobody starts or stops within one frame

    public void Init(City.Block blk, float startS, float offset)
    {
        h = GetComponent<Human>(); h.Walker = this; b = blk; s = startS; off = offset;
        speed = Mathf.Clamp(1.34f + Random.Range(-0.25f, 0.2f) - (h.H < 1.55f ? 0.1f : 0f), 0.9f, 1.7f);
        runSpeed = Random.Range(4.2f, 5.6f) * h.H / 1.75f;
        dirSign = Random.value < 0.5f ? 1 : -1; mode = Mode.Walk; pace = speed;
        Place(Pos(), Vector3.zero);
    }

    Vector3 Pos()
    {
        float S = Mathf.Repeat(s, 4f * City.BLOCK); int side = Mathf.Clamp((int)(S / City.BLOCK), 0, 3); float local = S - side * City.BLOCK;
        return City.SidewalkEdge(b, side, Mathf.Clamp(local, off, City.BLOCK - off), off);
    }

    public void Scare(Vector3 from, float secs)
    {
        if (h == null || h.Dead) return;
        threat = from; panicUntil = Mathf.Max(panicUntil, Time.time + secs); h.Panic = 1f;
        if (mode == Mode.Walk || mode == Mode.Wait)
        {   // run the way that leads away from the danger
            if (mode == Mode.Wait) s = Along(transform.position);   // from the crossing, not from the corner before it
            Vector3 ahead = Pos(); float s0 = s; s += 2f; Vector3 p1 = Pos(); s = s0;
            dirSign = Vector3.Dot(p1 - ahead, ahead - from) >= 0f ? 1 : -1; mode = Mode.Walk;
        }
        if (Time.time >= h.ScreamAt && Random.value < 0.3f) { h.ScreamAt = Time.time + Random.Range(3f, 7f); Synth.At(Synth.Scream(), h.HeadPos, 0.5f, Random.Range(0.85f, 1.25f), 3f, 80f); }   // a scream lasts a second: automatic fire used to start a new one with every shot
    }

    public void SetFree(Vector3 runFrom, float secs) { mode = Mode.Free; threat = runFrom; freeUntil = Time.time + secs; panicUntil = Time.time + secs + 10f; h.Panic = 1f; }

    void Update()
    {
        if (h == null) return;
        if (h.Dead) { enabled = false; return; }
        if (h.Ragdolled || h.Busy) { down = true; if (h.Busy) h.Velocity = Vector3.zero; return; }
        float dt = Time.deltaTime; if (dt <= 0f) return;   // paused
        if (down) { down = false; if (mode != Mode.Free) Rejoin(); }   // back on their feet where they fell: walk to the pavement from there (they used to jump back to it)
        bool panic = Time.time < panicUntil;
        h.Panic = panic ? 1f : Mathf.MoveTowards(h.Panic, 0f, dt);
        float v = panic ? runSpeed : speed;   // each person runs at their own steady pace
        if (mode == Mode.Wait) pace = 0f; else if (mode == Mode.Go && after == Mode.Wait) v = Mathf.Min(v, 0.2f + Mathf.Sqrt(3f * Vector3.Distance(new Vector3(goal.x, transform.position.y, goal.z), transform.position)));   // slowing down to the kerb
        v = pace = Mathf.MoveTowards(pace, v, (panic ? 8f : 3.5f) * dt);
        Vector3 prev = transform.position;
        switch (mode)
        {
            case Mode.Free:
            {
                Vector3 away = transform.position - threat; away.y = 0;
                if (away.sqrMagnitude < 0.01f) away = transform.forward;
                Vector3 np = transform.position + away.normalized * v * dt;
                if (City.InsideBuilding(np, 0.3f)) np = transform.position + Quaternion.Euler(0, 90, 0) * away.normalized * v * dt;
                np.y = City.BlockAt(np.x, np.z) != null ? City.KERB : 0f;
                Place(np, (np - prev) / dt);
                if (Time.time > freeUntil) Rejoin();
                return;
            }
            case Mode.Cross:
            {
                crossT += v * dt / crossLen;
                Vector3 np = Vector3.Lerp(crossFrom, crossTo, Mathf.Clamp01(crossT));
                np.y = City.BlockAt(np.x, np.z) != null ? City.KERB : 0f;
                Place(np, (np - prev) / Mathf.Max(dt, 1e-4f));
                if (crossT >= 1f) { b = crossBlock; s = Along(transform.position); mode = Mode.Walk; lastCorner = crossS; }
                return;
            }
            case Mode.Go:
            {
                Vector3 to = goal - transform.position; to.y = 0f; float left = to.magnitude;
                if (left <= v * dt) { mode = after; Place(goal, h.Velocity); return; }
                Vector3 np = transform.position + to * (v * dt / left);
                np.y = City.BlockAt(np.x, np.z) != null ? City.KERB : 0f;
                Place(np, (np - prev) / dt);
                return;
            }
            case Mode.Wait:
            {
                Place(transform.position, Vector3.zero);
                if (City.CanCross(crossAxis) || panic) { mode = Mode.Cross; crossT = 0f; crossLen = Vector3.Distance(crossFrom, crossTo); }
                return;
            }
        }
        // walking the loop; at each corner, sometimes cross to the next block
        float before = s;
        s += dirSign * v * dt;
        float per = 4f * City.BLOCK, S0 = Mathf.Repeat(before, per), S1 = Mathf.Repeat(s, per);
        for (int c = 0; c < 4; c++)
        {
            float cs = c * City.BLOCK;
            bool passed = dirSign > 0 ? (S0 < cs && S1 >= cs) || (c == 0 && S1 < S0) : (S0 > cs && S1 <= cs) || (c == 0 && S1 > S0);
            if (!passed || Mathf.Abs(Mathf.DeltaAngle(lastCorner * 360f / per, cs * 360f / per)) < 1f) continue;
            lastCorner = cs;
            if (Random.value < (panic ? 0.5f : 0.35f)) TryCross(c);
            break;
        }
        if (mode != Mode.Walk) return;
        Vector3 p = Pos();
        Place(p, (p - prev) / Mathf.Max(dt, 1e-4f));
    }

    // corner c: 0 SW, 1 SE, 2 NE, 3 NW. Cross either east/west (over a road running along z, axis 1) or north/south (axis 0).
    void TryCross(int c)
    {
        bool ew = Random.value < 0.5f;
        int di = 0, dj = 0, nc;
        if (ew) { di = (c == 1 || c == 2) ? 1 : -1; nc = c == 0 ? 1 : c == 1 ? 0 : c == 2 ? 3 : 2; }
        else { dj = (c == 2 || c == 3) ? 1 : -1; nc = c == 0 ? 3 : c == 1 ? 2 : c == 2 ? 1 : 0; }
        int ni = b.i + di, nj = b.j + dj;
        if (ni < 0 || nj < 0 || ni >= City.N || nj >= City.N) return;
        var nb = City.Blocks[ni, nj];
        Vector3 from = Corner(b, c), to = Corner(nb, nc);
        // walk across on the zebra: shift both ends along the kerb to the crossing (about 2 m from the corner)
        Vector3 along = ew ? new Vector3(0, 0, (c == 0 || c == 1) ? 7f - off : off - 7f) : new Vector3((c == 0 || c == 3) ? 7f - off : off - 7f, 0, 0);
        crossFrom = from + along; crossTo = to + along;
        crossBlock = nb; crossS = nc * City.BLOCK; crossAxis = ew ? 1 : 0;
        Go(crossFrom, Mode.Wait);   // walk along the kerb to the crossing, then wait there
    }
    Vector3 Corner(City.Block k, int c) => c == 0 ? new Vector3(k.x0 + off, City.KERB, k.z0 + off) : c == 1 ? new Vector3(k.x1 - off, City.KERB, k.z0 + off) : c == 2 ? new Vector3(k.x1 - off, City.KERB, k.z1 - off) : new Vector3(k.x0 + off, City.KERB, k.z1 - off);

    void Go(Vector3 to, Mode then) { goal = to; after = then; mode = Mode.Go; }
    // back onto the nearest pavement loop
    void Rejoin()
    {
        var p = transform.position;
        var nb = City.BlockAt(p.x, p.z);
        if (nb == null)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt((p.x + City.HALF) / City.P), 0, City.N - 1), j = Mathf.Clamp(Mathf.FloorToInt((p.z + City.HALF) / City.P), 0, City.N - 1);
            nb = City.Blocks[i, j];
        }
        b = nb;
        s = Along(p);
        Go(Pos(), Mode.Walk);
    }
    // how far round this block's pavement loop the point nearest to p lies
    float Along(Vector3 p)
    {
        float dx0 = p.x - b.x0, dx1 = b.x1 - p.x, dz0 = p.z - b.z0, dz1 = b.z1 - p.z;
        float m = Mathf.Min(Mathf.Min(dx0, dx1), Mathf.Min(dz0, dz1));
        float B = City.BLOCK;
        return m == dz0 ? Mathf.Clamp(p.x - b.x0, 0, B) : m == dx1 ? B + Mathf.Clamp(p.z - b.z0, 0, B) : m == dz1 ? 2 * B + Mathf.Clamp(b.x1 - p.x, 0, B) : 3 * B + Mathf.Clamp(b.z1 - p.z, 0, B);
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
    static float timer;
    public static int Target = 46;
    public static bool Full { get; private set; }   // as many walkers as there should be
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Root = null; People.Clear(); timer = 0f; Full = false; }   // Domain Reload can be off: statics would keep destroyed objects from the last Play

    public static void Init(Transform parent) { Root = new GameObject("People").transform; Root.SetParent(parent, false); }

    public static Human Spawn(Vector3 near, float minD, float maxD) => Spawn(near, minD, maxD, false);
    public static Human Spawn(Vector3 near, float minD, float maxD, bool avoidView)
    {
        var p = City.SidewalkPoint(near, minD, maxD, out var blk, out int side);
        if (blk == null || (avoidView && Traffic.InView(p, Vector3.Distance(p, near), 110f))) return null;   // nobody appears out of thin air close by; the next try is soon
        var h = Human.Create(Root, p, Human.RandomLook());
        var ped = h.gameObject.AddComponent<Ped>();
        float off = Random.Range(1.7f, 2.7f);
        // the perimeter coordinate of p on its side
        float local = side == 0 ? p.x - blk.x0 : side == 1 ? p.z - blk.z0 : side == 2 ? blk.x1 - p.x : blk.z1 - p.z;
        ped.Init(blk, side * 40f + local, off);
        Watch(h);
        return h;
    }

    // every person reports to the crime system when hurt or killed
    public static void Watch(Human h)
    {
        if (!People.Contains(h)) People.Add(h);
        if (h.Watched) return; h.Watched = true; h.OnHurt += Hurt;   // listened to once, however often they change hands
    }
    static void Hurt(Human who, float dmg, Human by)
    {
        if (by == null || !by.IsPlayer) { if (by != null) Panic(who.transform.position, 25f, 12f); return; }
        if (who.Dead) Stats.Kill(who.IsCop);
        Crime.Report(who.Dead ? (who.IsCop ? Crime.Kind.KillCop : Crime.Kind.Kill) : (who.IsCop ? Crime.Kind.AssaultCop : Crime.Kind.Assault), who.transform.position, by);
        Panic(who.transform.position, 30f, 20f);
        if (who.Dead && !who.IsCop && Random.value < 0.7f) Pickups.Cash(who.transform.position + Vector3.up * 0.3f, Random.Range(5, 120));
    }
    public static void Forget(Human h) { People.Remove(h); }

    public static void Adopt(Human h, bool panic, Vector3 from)
    {
        h.transform.SetParent(Root, true); h.Wheel = null; Watch(h);
        if (h.Dead) { if (!h.Ragdolled) h.Ragdoll(Vector3.zero, h.Center); return; }   // someone who died at the wheel and is pulled out falls; they used to be left sitting in the air
        Vector3 at = h.transform.position;   // Init places a walker on its block's pavement: keep them where they actually are
        var ped = h.gameObject.GetComponent<Ped>();
        if (ped == null) ped = h.gameObject.AddComponent<Ped>();
        var blk = City.BlockAt(at.x, at.z) ?? City.Blocks[City.N / 2, City.N / 2];
        ped.Init(blk, 0f, 2f);
        h.transform.position = new Vector3(at.x, City.BlockAt(at.x, at.z) != null ? City.KERB : 0f, at.z);
        ped.SetFree(from, panic ? 5f : 1f);
    }

    // people within 'radius' who can hear or see something terrible run from it
    public static void Panic(Vector3 at, float radius, float secs)
    {
        foreach (var h in People)
        {
            if (h == null || h.Dead || h.IsCop) continue;
            if (h.Walker && (h.transform.position - at).sqrMagnitude <= radius * radius) h.Walker.Scare(at, secs);
        }
    }

    public static void Tick(Vector3 player)
    {
        timer -= Time.deltaTime; if (timer > 0f && !Traffic.Rush) return; timer = 0.3f;
        int alive = 0;
        for (int i = People.Count - 1; i >= 0; i--)
        {
            var h = People[i];
            if (h == null) { People.RemoveAt(i); continue; }
            if (h.Seated || (h.IsCop && h.TryGetComponent<Cop>(out _))) continue;   // officers belong to Crime, except one the player threw out of a car: that one walks off like anyone else
            float d2 = (h.transform.position - player).sqrMagnitude;
            if (d2 > 170f * 170f || (h.Dead && (d2 > 90f * 90f || (h.TryGetComponent<DeadTimer>(out var t) && t.Expired))))
            { People.RemoveAt(i); Object.Destroy(h.gameObject); timer = 0f; return; }   // one per frame
            if (h.Dead && !h.TryGetComponent<DeadTimer>(out _)) h.gameObject.AddComponent<DeadTimer>();
            if (!h.Dead) alive++;
        }
        float hr = DayNight.Hours, density = hr > 23.5f || hr < 5.5f ? 0.25f : hr < 7f || hr > 21f ? 0.6f : 1f;
        Full = alive >= Target * density * (DayNight.Rain01 > 0.5f ? 0.5f : 1f); if (Full) return;
        if (!Budget.Free) timer = 0f; else if (Spawn(player, 45f, 150f, !Traffic.Rush) == null) timer = 0.05f;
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
