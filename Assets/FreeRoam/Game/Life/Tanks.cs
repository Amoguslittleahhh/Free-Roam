using System.Collections.Generic;
using UnityEngine;

// The army in the city: two Leopards and two Hunters in the vehicle yard of the camp and the soldiers who guard it, one Hunter that comes when the police cannot cope any more (five stars), now and then a column on the road behind a police car, and an old
// Leopard on a plinth in the park.
public static class Tanks
{
    class Sentry { public Human h; public Vector3 post, face; public bool fallen; }
    static bool ready, shaped, told; static float timer, inside, sayT, stealT, columnT, quietT, spawnT; static int steals; static City.Block yard, gate; static Vector3 campAt; static readonly List<Vehicle> parked = new List<Vehicle>(); static readonly List<Sentry> guards = new List<Sentry>(); static readonly List<Vehicle> army = new List<Vehicle>(), column = new List<Vehicle>(), taken = new List<Vehicle>(); static readonly Dictionary<Material, Material> green = new Dictionary<Material, Material>(); static Vector3? called; static int next; static bool alert;
    static Vector3 columnAt, columnDir; static IRoute columnWay; static int columnLeft; static GameObject monumentNear, monumentFar; static Vector3 monumentAt; static bool near = true;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics()
    {
        ready = shaped = told = alert = false; timer = inside = sayT = stealT = quietT = spawnT = 0f; steals = next = columnLeft = 0; columnT = 260f; yard = gate = null; parked.Clear(); guards.Clear(); army.Clear(); column.Clear(); taken.Clear(); foreach (var m in green.Values) if (m) Object.Destroy(m); green.Clear(); called = null; columnWay = null; monumentNear = monumentFar = null; near = true;
    }

    // An armoured vehicle on the road out of sight, 110 to 240 m from 'near', with a crew that hunts the player or merely drives. Null when there is no room for it now
    public static Vehicle Spawn(bool heavy, Vector3 near, bool hostile)
    {
        var v = Traffic.SpawnOnRoad(near, 110f, 240f, heavy ? Vehicle.Type.Tank : Vehicle.Type.IFV, true, out var d); if (!v) return null; Crew(v, d, hostile); return v;
    }
    static void Crew(Vehicle v, Driver d, bool hostile) { v.Keep = true; v.tank.Army = true; v.tank.Hostile = hostile; d.Escort = true; d.Chasing = hostile; d.Cruise = hostile ? 15f : 8.5f; var c = v.gameObject.AddComponent<TankCrew>(); c.t = v.tank; c.d = d; }
    public static bool OnDuty { get { foreach (var v in army) if (v && !v.Wrecked && v.tank.Hostile) return true; return false; } }

    public static void Tick(Player p)
    {
        using var span = Hitch.Span("army"); float dt = Time.deltaTime; ShellFire.Tick(dt); if (!ready) { if (City.Blocks == null) return; if (Traffic.Rush) { if (!shaped) { shaped = true; _ = TankShape.Leopard; _ = TankShape.Hunter; } return; }   /* their shapes are made while the loading screen is up */ ready = true; Crime.Army += at => called = at; Find(); }
        Vector3 me = p.car ? p.car.transform.position : p.transform.position; timer -= dt; if (timer > 0f) return; timer = 0.25f; float now = Time.time;
        if (called.HasValue && Crime.Stars < 5) called = null; if (called.HasValue && now > spawnT && Budget.Free && !OnDuty) { spawnT = now + 0.5f; var v = Spawn(false, me, true); if (v) { called = null; army.Add(v); Hud.Toast("The army is sending an armoured vehicle", Hud.Note.Police); } }
        for (int i = army.Count - 1; i >= 0; i--) { var v = army[i]; if (!v) { army.RemoveAt(i); continue; } if (v.tank.Taken) { army.RemoveAt(i); continue; } float d = (v.transform.position - me).magnitude; if (d > 300f || (v.Wrecked || !v.tank.Hostile) && d > 110f && !Traffic.InView(v.transform.position, d, 260f)) { army.RemoveAt(i); Traffic.Remove(v); return; } }
        for (int i = taken.Count - 1; i >= 0; i--) { var v = taken[i]; if (!v) taken.RemoveAt(i); else if (v != p.car && (v.transform.position - me).sqrMagnitude > (v.Wrecked ? 150f * 150f : 420f * 420f)) { taken.RemoveAt(i); Traffic.Remove(v); return; } }   // left standing somewhere: fetched back
        if (yard != null) Camp(p, me, now); Column(me, now); Steal(me, now);
        if (monumentNear) { var cam = GameKit.Cam; bool n = cam && (cam.transform.position - monumentAt).sqrMagnitude < 110f * 110f * p.Zoom * p.Zoom; if (n != near) { near = n; monumentNear.SetActive(n); monumentFar.SetActive(!n); } }
    }

    // ---------- the camp ----------
    static void Find()
    {
        if (City.TankSpots.Count > 0) { var s = City.TankSpots[0].at; yard = City.BlockAt(s.x, s.z); } foreach (var b in City.Blocks) if (b.kind == City.Kind.Camp && b != yard) gate = b; if (yard != null) campAt = Mid(yard);
        if (yard == null) { Monument(); return; } var q = City.TankSpots; Vector3 mid = Vector3.zero; foreach (var t in q) mid += t.at; mid /= q.Count; Vector3 f = Quaternion.Euler(0f, q[0].heading, 0f) * Vector3.forward, r = Vector3.Cross(Vector3.up, f);
        void Post(Vector3 at, Vector3 look) { at.y = City.KERB; guards.Add(new Sentry { post = at, face = look }); } Post(mid + f * 21.6f + r * 5.4f, f); Post(mid + f * 21.6f - r * 5.4f, f); Post(mid + f * 9.5f + r * 11.5f, f); Post(mid + f * 9.0f - r * 3.6f, f);
        Place c = Places.Nearest(PlaceKind.Camp, campAt); if (c != null) { Vector3 o = c.outward, s = Vector3.Cross(Vector3.up, o); Post(c.door - o * 1.1f + s * 4.4f, o); Post(c.door - o * 1.1f - s * 4.4f, o); } Monument();
    }
    static Vector3 Mid(City.Block b) => new Vector3((b.x0 + b.x1) * 0.5f, City.KERB, (b.z0 + b.z1) * 0.5f);
    static bool In(City.Block b, Vector3 p) => b != null && Mathf.Abs(p.x - (b.x0 + b.x1) * 0.5f) < City.BLOCK * 0.5f - City.WALK - 0.15f && Mathf.Abs(p.z - (b.z0 + b.z1) * 0.5f) < City.BLOCK * 0.5f - City.WALK - 0.15f && p.y < 12f;

    static void Camp(Player p, Vector3 me, float now)
    {
        float far = (new Vector2(me.x - campAt.x, me.z - campAt.z)).magnitude; for (int i = parked.Count - 1; i >= 0; i--) if (!parked[i]) parked.RemoveAt(i);
        if (far > 330f)
        {   // nobody near: the yard is put away, and next time everything stands in its place again
            alert = told = false; inside = 0f; foreach (var g in guards) { if (g.h && !g.h.TryGetComponent<Cop>(out _)) { Peds.Forget(g.h); Object.Destroy(g.h.gameObject); g.h = null; return; } g.h = null; g.fallen = false; } for (int i = parked.Count - 1; i >= 0; i--) { var v = parked[i]; if (v == p.car || (v.transform.position - me).sqrMagnitude < 200f * 200f) continue; parked.RemoveAt(i); Traffic.Remove(v); return; } if (parked.Count == 0) next = 0; return;
        }
        if (far < 230f && next < City.TankSpots.Count && Budget.Free && !Traffic.Rush)
        {
            var s = City.TankSpots[next]; float d = (s.at - me).magnitude; bool blocked = false; foreach (var o in Vehicle.All) if (o && (o.transform.position - s.at).sqrMagnitude < 25f) blocked = true; if (blocked) next++; else if (d > 60f || !Traffic.InView(s.at, d, 200f)) { var v = Vehicle.Create(Traffic.Root, next < 2 ? Vehicle.Type.Tank : Vehicle.Type.IFV, s.at, s.heading); v.Keep = true; v.handbrake = true; v.brake = 1f; parked.Add(v); next++; return; }
        }
        if (far > 150f) return;
        // guards: there while the camp is quiet; whoever has fallen is replaced once the player has gone
        foreach (var g in guards)
        {
            if (!g.h) { if (g.fallen || alert || Crime.Stars > 0 || !Budget.Free) continue; float d = (g.post - me).magnitude; if (d < 30f || d > 122f || Traffic.InView(g.post, d, 130f)) continue;   /* (people further off than 135 m are taken away, see Peds) */ g.h = Soldier(g.post, g.face); return; }
            if (g.h.Dead) { g.fallen = true; g.h = null; alert = true; continue; } if (g.h.Ragdolled || g.h.Busy) { alert = true; continue; } if (g.h.TryGetComponent<Cop>(out _)) continue; float m = (g.h.transform.position - me).magnitude; g.h.LookAt = m < 16f && !p.body.Dead ? p.body.HeadPos : null; g.h.Velocity = Vector3.zero;
        }
        bool trespass = In(yard, me) || In(gate, me); Sentry who = null; float bd = 70f * 70f; foreach (var g in guards) if (g.h && !g.h.Dead) { float d = (g.h.transform.position - me).sqrMagnitude; if (d < bd) { bd = d; who = g; } }
        if (trespass && !p.body.Dead && !Game.Over)
        {
            inside += 0.25f; if (inside > 0.4f && now > sayT && Crime.Stars == 0) { sayT = now + 4f; if (who != null) Hud.Talk(who.h.transform, "Soldier", inside < 3f ? "Stop! This is a restricted area. Turn round and leave!" : "Last warning! Out, now!"); else if (!told) Hud.Toast("Restricted area", Hud.Note.Bad); told = true; }
            if (inside > (p.car ? 4f : 7f) && Crime.Stars < 3 && (who != null || inside > 14f)) { inside = 0f; alert = true; Crime.Alarm(me, 3, 0.8f); }
        }
        else inside = Mathf.Max(0f, inside - 0.12f);
        if (Crime.Stars >= 2 && far < 90f && Crime.Seen) alert = true; if (!alert) return;
        // to arms: from now on they act as the tactical police do (Cop)
        if (Crime.Stars >= 2) { foreach (var g in guards) if (g.h && !g.h.Dead && !g.h.Ragdolled && !g.h.TryGetComponent<Cop>(out _) && (g.h.transform.position - me).sqrMagnitude < 110f * 110f) { Arm(g.h); g.h = null; g.fallen = true; return; } }
        else if (Crime.Stars == 0) { quietT += 0.25f; if (quietT > 12f) { quietT = 0f; alert = false; } }
    }
    static void Arm(Human h) { h.LookAt = null; if (h.Gun) { Object.Destroy(h.Gun.gameObject); h.Gun = null; h.GunMag = null; } var c = h.gameObject.AddComponent<Cop>(); Crime.Cops.Add(c); c.Init(Cop.Rifle, true); }

    // a soldier: the body of the tactical team in its own cloth, a pattern of small squares, dyed green; with a SAR-21
    public static Human Soldier(Vector3 at, Vector3 face)
    {
        var l = Human.RandomLook(); l.female = false; l.cop = true; l.folk = Human.Folk.Tactical; l.height = Mathf.Clamp(l.height, 1.66f, 1.86f); var h = Human.Create(Peds.Root, at, l, "Soldier"); h.transform.rotation = Quaternion.LookRotation(face); h.Armor = 90f; Cloth(h); Peds.Watch(h); var a = new Arsenal(h); a.Give(Guns.SAR21, 120); a.Select(0); return h;
    }
    static void Cloth(Human h)
    {
        var pf = Resources.Load<GameObject>("People/Swat"); if (!pf) return; var from = pf.GetComponentsInChildren<SkinnedMeshRenderer>(true); foreach (var r in h.GetComponentsInChildren<SkinnedMeshRenderer>(true)) foreach (var o in from) if (o.name == r.name)
                {
                    var ms = o.sharedMaterials; for (int i = 0; i < ms.Length; i++) { if (!ms[i]) continue; if (!green.TryGetValue(ms[i], out var g) || !g) { g = new Material(ms[i]) { name = ms[i].name }; if (g.HasProperty("_BaseColor")) g.SetColor("_BaseColor", new Color(0.62f, 0.80f, 0.46f)); if (g.HasProperty("_Smoothness")) g.SetFloat("_Smoothness", 0.14f); green[ms[i]] = g; } ms[i] = g; }
                    r.sharedMaterials = ms; break;
                }
    }

    // ---------- somebody has taken one ----------
    public static void Stolen(Tank t) { Stats.CarsStolen++; alert = true; stealT = Time.time + 1.2f; steals = 4; parked.Remove(t.v); column.Remove(t.v); army.Remove(t.v); if (!taken.Contains(t.v)) taken.Add(t.v); }
    static void Steal(Vector3 me, float now) { if (steals <= 0 || now < stealT) return; if (Crime.Stars >= 4) { steals = 0; return; } steals--; stealT = now + 2.5f; Crime.Alarm(me, 4, 0.3f); }

    // ---------- a column on the road ----------
    class StraightOn : IRoute { static bool In(Vector3 p) => Mathf.Abs(p.x) <= City.HALF + 0.1f && Mathf.Abs(p.z) <= City.HALF + 0.1f; public Vector3 Next(Vector3 J, Vector3 d) { if (In(J + d * City.P)) return d; Vector3 l = City.KeepSide(d); return In(J + l * City.P) ? l : -l; } }
    static void Column(Vector3 me, float now)
    {
        for (int i = column.Count - 1; i >= 0; i--)
        {
            var v = column[i]; if (!v || v.PlayerDriving) { column.RemoveAt(i); continue; } if (v.tank && Crime.Stars >= 3 && (v.transform.position - me).sqrMagnitude < 120f * 120f && v.LastAttacker && v.LastAttacker.IsPlayer) { v.tank.Hostile = true; if (v.ai) { v.ai.Chasing = true; v.ai.Route = null; v.ai.Cruise = 15f; } column.RemoveAt(i); army.Add(v); continue; }
            float d = (v.transform.position - me).magnitude; if (d > 300f || v.Wrecked && d > 120f || v.ai && v.ai.Stuck > 60f && d > 60f && !Traffic.InView(v.transform.position, d, 300f)) { column.RemoveAt(i); Traffic.Remove(v); return; }
        }
        if (columnLeft > 0)
        {   // one after the other from the same place, as soon as the one before has made room
            if (!Budget.Free) return; if (Crime.Stars > 0 || (columnAt - me).sqrMagnitude < 70f * 70f || Traffic.InView(columnAt, (columnAt - me).magnitude, 260f)) { if (now > columnT) columnLeft = 0; return; } foreach (var o in Vehicle.All) if (o && (o.transform.position - columnAt).sqrMagnitude < 15f * 15f) return;
            bool police = columnLeft == 3; var v = Vehicle.Create(Traffic.Root, police ? Vehicle.Type.Police : columnLeft == 2 ? Vehicle.Type.Tank : Vehicle.Type.IFV, columnAt + Vector3.up * 0.05f, Quaternion.LookRotation(columnDir).eulerAngles.y); v.Keep = true; v.rb.linearVelocity = columnDir * 7f; var d = v.gameObject.AddComponent<Driver>(); d.Police = true; d.Escort = true; d.Waiting = true; d.Route = columnWay; d.KerbLane = true; d.Init(columnDir, City.LANE * 1.5f); if (police) { d.Cruise = 8.3f; v.SirenOn = true; } else { Crew(v, d, false); } column.Add(v); columnLeft--; columnT = columnLeft == 0 ? now + Random.Range(420f, 700f) : now + 25f; return;   // (while a column forms columnT is its time limit, afterwards the time of the next one)
        }
        if (now < columnT || column.Count > 0 || Crime.Stars > 0 || Traffic.Rush) return; columnT = now + 4f; float hr = DayNight.Hours; if (hr < 7f || hr > 21f) return;
        // a stretch some way off, on a road that leads past the player
        bool alongZ = Random.value < 0.5f; int k = City.NearestRoad(alongZ ? me.x : me.z) + Random.Range(-1, 2); if (k < 0 || k > City.N) return; float a = alongZ ? me.z : me.x, s = Random.value < 0.5f ? 1f : -1f; int seg = Mathf.FloorToInt((a - s * Random.Range(130f, 200f) + City.HALF) / City.P); if (seg < 0 || seg >= City.N) return; float at = City.Road(seg) + City.P * 0.5f - s * 3f; columnDir = alongZ ? new Vector3(0f, 0f, s) : new Vector3(s, 0f, 0f); columnAt = (alongZ ? new Vector3(City.Road(k), 0f, at) : new Vector3(at, 0f, City.Road(k))) + City.KeepSide(columnDir) * (City.LANE * 1.5f); foreach (var o in Traffic.Fixed) if ((o.p - columnAt).sqrMagnitude < 30f * 30f) return;
        columnWay = new StraightOn(); columnLeft = 3; columnT = now + 25f;
    }

    // ---------- the monument ----------
    static void Monument()
    {
        // where the two paths of the park in the Civic District cross
        var b = City.Blocks.GetLength(0) > 9 ? City.Blocks[9, 5] : null; if (b == null || b.kind != City.Kind.Park) { foreach (var o in City.Blocks) if (o.kind == City.Kind.Park && o.area != null && o.area.look == City.Look.Civic) { b = o; break; } } if (b == null || b.kind != City.Kind.Park) return;
        var T = TankShape.Leopard; monumentAt = Mid(b); var root = new GameObject("Monument").transform; root.SetParent(Game.Root, false); root.position = monumentAt; const float H = 0.9f; var k = new Kit(); Color stone = new Color(0.62f, 0.60f, 0.56f); k.Of(stone, 0.1f).Box(-2.35f, -0.1f, -4.3f, 2.35f, H - 0.12f, 4.3f, false); k.Of(stone * 1.12f, 0.15f).Box(-2.5f, H - 0.12f, -4.45f, 2.5f, H, 4.45f); var txt = new GameKit.MB();
        foreach (float s in new[] { -1f, 1f }) { k.Of(new Color(0.20f, 0.17f, 0.12f), 0.5f).Box(-0.85f, 0.20f, s * 4.33f - 0.03f, 0.85f, 0.68f, s * 4.33f + 0.03f); CityArt.Write(txt, "LEOPARD 2SG", CityArt.BLACK, new Vector3(0f, 0.54f, s * 4.365f), new Vector3(-s, 0f, 0f), new Vector3(0f, 0f, s), 0.13f, 1.5f); CityArt.Write(txt, "FOR THOSE WHO SERVED", CityArt.BLACK, new Vector3(0f, 0.33f, s * 4.365f), new Vector3(-s, 0f, 0f), new Vector3(0f, 0f, s), 0.075f, 1.5f); }
        k.Emit(root, "plinth", null); Kit.Emit(txt, root, "plaque", CityArt.Letters(false), null); monumentNear = new GameObject("tank"); monumentFar = new GameObject("tank afar"); foreach (var g in new[] { monumentNear, monumentFar }) { g.transform.SetParent(root, false); g.transform.localPosition = new Vector3(0f, H, 0f); }
        void Put(GameObject on, string n, Mesh m, Vector3 at, float up = 0f, float size = 1f, bool shadow = true) { var g = GameKit.Render(on.transform, n, m, CityArt.Paint(), shadow, true); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(-up, 0f, 0f); g.transform.localScale = Vector3.one * size; } Vector3 trunnion = T.ring + T.trunnion;
        Put(monumentNear, "hull", T.hull, Vector3.zero); Put(monumentNear, "turret", T.turret, T.ring); Put(monumentNear, "gun", T.gun, trunnion, 6f); Put(monumentFar, "hull", T.far, Vector3.zero, 0f, 1f, false); Put(monumentFar, "turret", T.farTurret, T.ring, 0f, 1f, false); Put(monumentFar, "gun", T.farGun, trunnion, 6f, 1f, false); monumentFar.SetActive(false);
        for (int s = -1; s <= 1; s += 2) { foreach (float z in T.wheels) Put(monumentNear, "wheel", T.wheel, new Vector3(s * T.trackX, T.r + 0.05f, z), 0f, 1f, false); Put(monumentNear, "drive", T.sprocket, new Vector3(s * T.trackX, T.driveY, T.driveZ), 0f, 1f, false); Put(monumentNear, "idler", T.wheel, new Vector3(s * T.trackX, T.idlerY, T.idlerZ), 0f, T.idlerR / T.r, false); }
        void Solid(Vector3 a, Vector3 c) => GameKit.Solid(root, a, c, "monument"); Solid(new Vector3(-2.5f, -0.1f, -4.45f), new Vector3(2.5f, H, 4.45f)); Solid(new Vector3(-1.87f, H, -3.85f), new Vector3(1.87f, H + 1.72f, 3.6f)); Solid(new Vector3(-1.6f, H + 1.72f, -2.6f), new Vector3(1.6f, H + 2.6f, 2.3f)); b.walls.Add(Rect.MinMaxRect(monumentAt.x - 2.5f, monumentAt.z - 4.45f, monumentAt.x + 2.5f, monumentAt.z + 4.45f));
        near = true;
    }
}

// Driver and gunner of an armoured vehicle that belongs to somebody else: they keep their eyes ahead while nothing is wrong; hunting the player they stop where they can see him, need some seconds to find him in their sights, and shoot in short bursts that mostly
// go wide: the machine gun at somebody on foot, the 30 mm only at vehicles.
public class TankCrew : MonoBehaviour
{
    void Out() { if (man && (!t || man.transform.parent != t.transform)) { man.SetVisible(true); man = null; } } void OnDestroy() => Out();   // dragged out of his hatch he is to be seen again
    public Tank t; public Driver d; bool see; Human man; float seen, lookAt, fireAt, nextErr; int burst; Vector3 err, errTo, last;
    void Update()
    {
        var p = Player.I; if (!t || !p) return; if (man) Out(); if (t.v.PlayerDriving) { Destroy(this); return; } if (!d || !d.enabled || t.v.Wrecked) return; float dt = Time.deltaTime, now = Time.time; if (dt <= 0f) return; if (d.person && !man) { man = d.person; man.SetVisible(false); }   // (nobody sees him behind the armour)
        if (t.Hostile && (Crime.Stars < 3 || Game.Over)) { t.Hostile = false; d.Hold = false; d.StandDown(); d.Cruise = 10f; } if (!t.Hostile) { t.Point(t.transform.position + t.transform.forward * 80f + Vector3.up * 2f, dt * 0.4f); return; }
        Vector3 at = p.car ? p.car.transform.position + Vector3.up * (p.car.tank ? 1.5f : 0.9f) : p.body.Ragdolled && p.body.hips ? p.body.hips.position : p.body.Center, eye = t.turret.position + Vector3.up * 0.9f; float dist = Vector3.Distance(eye, at);
        if (now > lookAt)
        {
            lookAt = now + 0.2f; Vector3 q = at - eye; see = dist < 170f && Interiors.Inside == null && !(Crime.Disguised && !Crime.Seen) && !ShellFire.Smoked(eye, at); if (see && Physics.Raycast(eye, q / dist, out var h, dist - 0.8f, 1 << 0, QueryTriggerInteraction.Ignore)) see = h.rigidbody && (h.rigidbody == t.v.rb || p.car && h.rigidbody == p.car.rb);
            seen = see ? Mathf.Min(seen + 0.2f, 8f) : Mathf.Max(0f, seen - 0.15f); if (see) { last = at; if (dist < 90f || Crime.Seen) { Crime.LastSeen = now; Crime.LastKnown = at; } }
        }
        d.Target = see ? at : Crime.LastKnown; d.Chasing = true; d.Hold = see && dist < (p.car ? 30f : 45f);
        // the error of their aim wanders, and shrinks the longer they have had him in sight
        if (now > nextErr) { nextErr = now + 0.7f; float speed = p.car ? p.car.rb.linearVelocity.magnitude : p.body.Velocity.magnitude; errTo = Random.insideUnitSphere * (Mathf.Lerp(4.5f, p.car ? 1.5f : 0.85f, seen / 7f) * (0.6f + dist / 70f) * (speed > 4f ? 1.5f : 1f)); } err = Vector3.Lerp(err, errTo, dt * 2.5f);
        bool on = t.Point((see ? at : last == Vector3.zero ? t.transform.position + t.transform.forward * 60f : last) + (see ? err : Vector3.zero), dt * 0.7f); if (!see || !on || seen < 3f || now < fireAt || !Crime.Lethal || p.body.Dead) return;
        if (p.car) { if (t.Fire(true)) { if (++burst >= 3) { burst = 0; fireAt = now + Random.Range(4f, 6.5f); } } } else if (t.MachineGun(at + err, true)) { if (++burst >= 6) { burst = 0; fireAt = now + Random.Range(1.8f, 3.2f); } }
    }
}
