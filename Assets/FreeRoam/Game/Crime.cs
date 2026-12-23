using System.Collections.Generic;
using UnityEngine;

// Crimes become known the way they do in life: police who see or hear it respond at once; civilians who witness it phone it in after a delay
// (and cannot if they are killed first). The wanted level (1-5 stars) sets how many units come and how they are armed. Break line of sight
// long enough and the search is called off.
public static class Crime
{
    public enum Kind { Gunshot, Assault, AssaultCop, Kill, KillCop, Carjack, RunOver, CarCrash, Vandalism, Explosion, ThreatenCop }
    public static int Stars; public static float Heat;
    public static Vector3 LastKnown; public static float LastSeen = -999f; public static bool Seen;
    class Call { public float at; public Human caller; public int level; public Vector3 where; }
    static readonly List<Call> calls = new List<Call>();
    public static readonly List<Cop> Cops = new List<Cop>();
    static readonly List<Driver> units = new List<Driver>();
    static Heli heli; static float dispatchT, arrestT;
    public static Transform Root;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Stars = 0; Heat = 0f; LastSeen = -999f; Seen = false; calls.Clear(); Cops.Clear(); units.Clear(); heli = null; dispatchT = arrestT = 0f; Root = null; }   // Domain Reload can be off: statics would keep destroyed objects from the last Play

    public static void Init(Transform parent) { Root = new GameObject("Police").transform; Root.SetParent(parent, false); }

    static int Level(Kind k) => k switch
    {
        Kind.Gunshot => 1, Kind.Assault => 1, Kind.Vandalism => 1, Kind.Carjack => 1, Kind.CarCrash => 0, Kind.ThreatenCop => 2,
        Kind.AssaultCop => 2, Kind.RunOver => 2, Kind.Kill => 3, Kind.Explosion => 3, Kind.KillCop => 4, _ => 1
    };

    public static void Gunshot(Vector3 at, Human shooter)
    {
        // a gunshot is ~150-165 dB at the muzzle: plainly audible a few hundred metres away
        Peds.Panic(at, 120f, 18f);
        if (shooter != null && shooter.IsPlayer) Report(Kind.Gunshot, at, shooter);
    }

    public static void Report(Kind k, Vector3 at, Human perp)
    {
        if (perp == null || !perp.IsPlayer || Game.Over) return;
        int lvl = Level(k); if (lvl == 0) return;
        bool heard = k == Kind.Gunshot || k == Kind.Explosion;
        // police: sight within 60 m (30 m at night), or hearing gunfire within 250 m
        foreach (var c in Cops)
        {
            if (c == null || c.h.Dead) continue;
            float d = Vector3.Distance(c.h.transform.position, at);
            if ((heard && d < 250f) || (d < (DayNight.Night01 > 0.5f ? 30f : 60f) && CanSee(c.h, at))) { Raise(lvl, at, true); return; }
        }
        foreach (var u in units) if (u && u.person && !u.person.Dead && Vector3.Distance(u.transform.position, at) < (heard ? 250f : 40f)) { Raise(lvl, at, true); return; }
        // civilians: a witness calls it in after 10-30 s
        foreach (var h in Peds.People)
        {
            if (h == null || h.Dead || h.IsPlayer || h.IsCop) continue;
            float d = Vector3.Distance(h.transform.position, at);
            if ((heard && d < 150f) || (d < 40f && CanSee(h, at)))
            {
                // already wanted: the police are already on it, a new crime counts at its own level straight away
                if (Stars > 0) Raise(lvl, at, false);
                else calls.Add(new Call { at = Time.time + Random.Range(10f, 30f), caller = h, level = lvl, where = at });
                return;
            }
        }
    }

    static void Raise(int lvl, Vector3 at, bool seen)
    {
        int before = Stars;
        Stars = Mathf.Clamp(Mathf.Max(Stars, lvl) + (Stars >= lvl && lvl >= 3 ? 1 : 0), 0, 5);
        Heat += lvl;
        LastKnown = at; if (seen) { LastSeen = Time.time; }
        if (Stars > before) { Hud.Toast(Stars == 1 ? "Police have been alerted" : "Wanted level " + Stars); dispatchT = 0f; }
        if (before == 0) LastSeen = Time.time;
    }

    public static bool CanSee(Human h, Vector3 p)
    {
        Vector3 eye = h.HeadPos; Vector3 d = p + Vector3.up * 1.2f - eye;
        if (d.magnitude > 120f) return false;
        return !Physics.Raycast(eye, d.normalized, d.magnitude - 0.6f, 1 << 0, QueryTriggerInteraction.Ignore);
    }

    public static void Clear()
    {
        Stars = 0; Heat = 0f; calls.Clear();
        foreach (var u in units) if (u) { u.Chasing = false; u.Police = false; }
        units.Clear();
        foreach (var c in Cops) if (c) c.StandDown();
        if (heli) heli.Leave();
    }

    public static void Tick(Player p)
    {
        float now = Time.time;
        for (int i = calls.Count - 1; i >= 0; i--)
        {
            var c = calls[i];
            if (c.caller == null || c.caller.Dead) { calls.RemoveAt(i); continue; }   // a dead witness makes no call
            if (now >= c.at) { calls.RemoveAt(i); Raise(c.level, c.where, false); Hud.Toast("A witness called the police"); }
        }
        if (Stars == 0) { Cleanup(p); return; }
        Vector3 pp = p.car ? p.car.transform.position : p.transform.position;
        // is the player seen by any officer (on foot, in a car or in the helicopter)?
        Seen = false;
        float sight = DayNight.Night01 > 0.5f ? 45f : 90f;
        foreach (var c in Cops) if (c && !c.h.Dead && !c.h.Ragdolled && Vector3.Distance(c.h.transform.position, pp) < sight && CanSee(c.h, pp)) { Seen = true; break; }
        if (!Seen) foreach (var u in units) if (u && u.person && !u.person.Dead && Vector3.Distance(u.transform.position, pp) < sight * 0.8f && CanSee(u.person, pp)) { Seen = true; break; }
        if (!Seen && heli && heli.Sees(pp)) Seen = true;
        if (Seen) { LastSeen = now; LastKnown = pp; }
        else
        {   // the search clock only runs once officers have reached the area; until then they are still responding
            bool onScene = false;
            foreach (var u in units) if (u && Vector3.Distance(u.transform.position, LastKnown) < 120f) { onScene = true; break; }
            if (!onScene) foreach (var c in Cops) if (c && !c.h.Dead && Vector3.Distance(c.transform.position, LastKnown) < 120f) { onScene = true; break; }
            if (!onScene && heli == null) LastSeen = Mathf.Max(LastSeen, now - 2f);
        }
        // lose them long enough and the search ends
        float evade = 12f + Stars * 8f;
        if (now - LastSeen > evade) { Hud.Toast("You lost the police"); Clear(); return; }

        // units: one car per star (two at five), STAR tactical team rifles from four stars, an air unit from four stars
        dispatchT -= Time.deltaTime;
        units.RemoveAll(u => u == null || u.person == null || u.person.Dead || u.v == null || u.v.Wrecked);
        int wantCars = Mathf.Min(Stars + (Stars >= 5 ? 1 : 0), 6);
        if (units.Count < wantCars && dispatchT <= 0f)
        {
            dispatchT = Stars == 1 ? 8f : 4f;
            var v = Traffic.SpawnOnRoad(pp, 110f, 240f, Vehicle.Type.Police, true, out var drv);
            if (v && drv) { drv.Chasing = true; drv.Cruise = 22f; drv.Target = LastKnown; units.Add(drv); v.SirenOn = v.Siren = true; }
        }
        foreach (var u in units)
        {
            u.Target = Seen ? pp : LastKnown;
            float d = Vector3.Distance(u.transform.position, pp);
            bool stopped = p.car == null || p.car.rb.linearVelocity.magnitude < 3f;
            if (d < 22f && stopped && u.v.rb.linearVelocity.magnitude < 4f) Deploy(u);
        }
        units.RemoveAll(u => u == null || !u.enabled);
        if (Stars >= 4 && heli == null) heli = Heli.Create(Root, pp + new Vector3(300f, 120f, 300f));
        else if (Stars >= 4 && heli != null) heli.Resume();   // a helicopter that was leaving turns back
        // arrest: at one or two stars an officer within arm's reach of a player who stands still and doesn't raise a gun
        bool near = false;
        foreach (var c in Cops) if (c && !c.h.Dead && !c.h.Ragdolled && Vector3.Distance(c.h.transform.position, p.transform.position) < 1.8f) { near = true; break; }
        if (Stars <= 2 && near && p.car == null && p.body.Velocity.magnitude < 0.7f && !p.body.Aiming) { arrestT += Time.deltaTime; if (arrestT > 1.5f) { arrestT = 0f; Game.Busted(); } }
        else arrestT = 0f;
        Cleanup(p);
    }

    // officers leave the car: the driver and a partner (two-officer patrol)
    static void Deploy(Driver u)
    {
        var v = u.v; var d = u.person;
        u.enabled = false; Object.Destroy(u);
        v.driver = null; v.throttle = 0f; v.brake = 1f; v.handbrake = true;
        d.Seated = false; d.transform.SetParent(Root, true);
        d.transform.position = v.DoorPoint; d.transform.rotation = v.transform.rotation;
        MakeCop(d);
        var look = Human.RandomLook(); look.cop = true; look.top = new Color(0.12f, 0.16f, 0.3f); look.bottom = new Color(0.1f, 0.12f, 0.2f);
        float driverSide = Mathf.Sign(v.transform.InverseTransformPoint(v.DoorPoint).x);   // the partner gets out on the other side
        var partner = Human.Create(Root, v.transform.TransformPoint(new Vector3(-driverSide * (v.S.W * 0.5f + 0.6f), 0, 0)), look, "Officer");
        partner.IsCop = true; Peds.Watch(partner);
        MakeCop(partner);
    }

    static void MakeCop(Human h)
    {
        h.IsCop = true; h.Armor = 100f;
        var c = h.gameObject.AddComponent<Cop>(); c.Init(Stars >= 4 ? Guns.SAR21 : Stars >= 3 ? Guns.MP5 : Guns.Glock);
        Cops.Add(c);
    }

    static void Cleanup(Player p)
    {
        for (int i = Cops.Count - 1; i >= 0; i--)
        {
            var c = Cops[i];
            if (c == null) { Cops.RemoveAt(i); continue; }
            float d = Vector3.Distance(c.transform.position, p.transform.position);
            if (d > 200f || (c.h.Dead && d > 80f) || (Stars == 0 && d > 90f)) { Peds.Forget(c.h); Object.Destroy(c.gameObject); Cops.RemoveAt(i); }
        }
    }
}

// An officer on foot: closes to engagement range, takes aim (reaction time ~0.5-1 s), fires aimed shots. At one star they come to arrest instead.
public class Cop : MonoBehaviour
{
    public Human h; Arsenal arms; float readyAt, nextShot, strafe; bool standDown;
    public void Init(GunDef g)
    {
        h = GetComponent<Human>();
        arms = new Arsenal(h); arms.Give(g, g.mag * 4); arms.Select(0);
        readyAt = Time.time + Random.Range(0.6f, 1.2f); strafe = Random.Range(-1f, 1f);
    }
    public void StandDown() { standDown = true; h.Aiming = false; }

    void Update()
    {
        if (h.Dead || h.Ragdolled) return;
        var p = Player.I; if (p == null) return;
        float dt = Time.deltaTime;
        arms.Tick();
        Vector3 target = p.car ? p.car.transform.position : p.transform.position;
        Vector3 to = target - transform.position; to.y = 0; float d = to.magnitude;
        if (standDown || Crime.Stars == 0 || p.body.Dead)
        {
            h.Aiming = false;
            Move(-to.normalized, 1.4f, dt);
            return;
        }
        bool see = Crime.CanSee(h, target);
        bool lethal = Crime.Stars >= 2;
        // escalate: the suspect points a gun at the police
        if (!lethal && p.body.Aiming && d < 30f && see) Crime.Report(Crime.Kind.ThreatenCop, target, p.body);
        float range = arms.Cur.d.handgun ? 14f : 24f;
        if (!lethal)
        {
            h.Aiming = d < 10f && see; h.AimPoint = p.body.Center;
            if (d > 1.2f) Move(to / d, d > 6f ? 4f : 1.6f, dt); else Move(Vector3.zero, 0f, dt);
            return;
        }
        if (!see || d > range)
        {
            h.Aiming = false;
            Vector3 goal = see ? target : Crime.LastKnown; Vector3 g = goal - transform.position; g.y = 0;
            Move(g.magnitude > 0.5f ? g.normalized : Vector3.zero, 4.2f, dt);
            readyAt = Time.time + Random.Range(0.4f, 0.9f);
            return;
        }
        // in range and in sight: stop, raise the weapon, fire controlled shots
        h.Aiming = true;
        h.AimPoint = p.car ? target + Vector3.up * 0.9f : p.body.Center;
        Vector3 side = Vector3.Cross(Vector3.up, to.normalized) * strafe;
        Move(side * 0.4f, 0.8f, dt, to.normalized);
        if (Time.time >= readyAt && Time.time >= nextShot)
        {
            Vector3 muzzle = arms.model ? arms.model.position + arms.model.forward * (arms.Cur.d.handgun ? 0.11f : 0.4f) : h.Center;
            Vector3 dir = (h.AimPoint - muzzle).normalized;
            // real police hit rates in gunfights are low (often 20-30%): a few milliradians of wobble plus stress
            float spread = 0.012f + d * 0.0006f + (p.body.Velocity.magnitude > 2f ? 0.01f : 0f);
            if (arms.Fire(muzzle, dir, false, spread)) nextShot = Time.time + (arms.Cur.d.auto ? Random.Range(0.25f, 0.5f) : Random.Range(0.45f, 0.9f));
            if (arms.Cur.inMag == 0) arms.Reload();
        }
    }

    void Move(Vector3 dir, float speed, float dt, Vector3? face = null)
    {
        Vector3 np = transform.position + dir * speed * dt;
        if (City.InsideBuilding(np, 0.35f))
        {
            Vector3 alt = Quaternion.Euler(0, 90f * Mathf.Sign(strafe + 0.01f), 0) * dir;
            np = transform.position + alt * speed * dt;
            if (City.InsideBuilding(np, 0.35f)) np = transform.position;
        }
        np.y = City.BlockAt(np.x, np.z) != null ? City.KERB : 0f;
        h.Velocity = (np - transform.position) / Mathf.Max(dt, 1e-4f);
        transform.position = np;
        Vector3 f = face ?? dir;
        if (f.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(f), dt * 8f);
    }
}

// A police helicopter: flies by its own accelerations (tilting into them as a real rotorcraft must, pitch = atan(a / g)),
// orbits the suspect at ~60 m, lights them with a searchlight at night, and a marksman fires from the door at five stars.
public class Heli : MonoBehaviour
{
    Vector3 vel; float orbit, nextShot, hp = 2500f; bool leaving, falling; Transform rotor, tailRotor; Light spot; AudioSource snd; Arsenal arms; Human gunner;
    public static Heli Create(Transform parent, Vector3 p)
    {
        var go = new GameObject("PoliceHeli"); go.transform.SetParent(parent, false); go.transform.position = p;
        var h = go.AddComponent<Heli>(); h.Build(); return h;
    }
    void Build()
    {
        var body = GameKit.Mat(new Color(0.12f, 0.15f, 0.3f), 0.6f, 0.3f, key: "heli");
        var white = GameKit.Mat(new Color(0.9f, 0.9f, 0.92f), 0.6f, key: "heliW");
        var mb = new GameKit.MB(); mb.Sphere(new Vector3(0, 0, 0.6f), new Vector3(1.1f, 1.0f, 2.2f), 14);
        var tb = new GameKit.MB(); tb.Cylinder(new Vector3(0, 0.2f, -1.2f), new Vector3(0, 0.45f, -6.5f), 0.35f, 0.15f, 10); tb.Box(new Vector3(-0.05f, 0.3f, -6.8f), new Vector3(0.05f, 1.6f, -6.0f));
        var sk = new GameKit.MB(); foreach (float x in new[] { -0.9f, 0.9f }) sk.Box(new Vector3(x - 0.05f, -1.25f, -1f), new Vector3(x + 0.05f, -1.15f, 2f));
        GameKit.Render(transform, "fuselage", mb.ToMesh(), body); GameKit.Render(transform, "tail", tb.ToMesh(), white); GameKit.Render(transform, "skids", sk.ToMesh(), GameKit.Mat(new Color(0.2f, 0.2f, 0.2f), 0.4f, key: "skid"));
        var gl = new GameKit.MB(); gl.Sphere(new Vector3(0, 0.25f, 1.8f), new Vector3(0.95f, 0.75f, 1.0f), 12);
        GameKit.Render(transform, "canopy", gl.ToMesh(), GameKit.Mat(new Color(0.05f, 0.08f, 0.1f), 0.95f, 0.3f, key: "carglass"));
        rotor = new GameObject("rotor").transform; rotor.SetParent(transform, false); rotor.localPosition = new Vector3(0, 1.3f, 0.4f);
        var rb = new GameKit.MB(); for (int i = 0; i < 4; i++) rb.Box(new Vector3(-0.15f, 0, 0.3f), new Vector3(0.15f, 0.04f, 5.2f), 1, 1, true, true, 0f, Matrix4x4.Rotate(Quaternion.Euler(0, i * 90f, 0)));
        GameKit.Render(rotor, "blades", rb.ToMesh(), GameKit.Mat(new Color(0.1f, 0.1f, 0.1f), 0.3f, key: "blade"));
        tailRotor = new GameObject("tailrotor").transform; tailRotor.SetParent(transform, false); tailRotor.localPosition = new Vector3(0.2f, 1.0f, -6.5f);
        var trb = new GameKit.MB(); trb.Box(new Vector3(0, -0.6f, -0.05f), new Vector3(0.03f, 0.6f, 0.05f)); GameKit.Render(tailRotor, "tblades", trb.ToMesh(), GameKit.Mat(new Color(0.1f, 0.1f, 0.1f), 0.3f, key: "blade"));
        var col = gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0, 0, 0.5f); col.size = new Vector3(2f, 2.2f, 4.5f);
        spot = new GameObject("searchlight").AddComponent<Light>(); spot.transform.SetParent(transform, false); spot.transform.localPosition = new Vector3(0, -1.2f, 1.6f);
        spot.type = LightType.Spot; spot.spotAngle = 12f; spot.range = 220f; spot.intensity = 0f; spot.color = Mathf.CorrelatedColorTemperatureToRGB(6000f).gamma; spot.shadows = LightShadows.Hard;
        snd = Synth.Loop(gameObject, Synth.Rotor(), 1f, 25f, 900f);
        var look = Human.RandomLook(); look.cop = true; look.top = new Color(0.1f, 0.12f, 0.15f);
        gunner = Human.Create(transform, transform.TransformPoint(1.2f, -0.6f, 0.8f), look, "Marksman"); gunner.Seated = true; gunner.IsCop = true; gunner.transform.localRotation = Quaternion.Euler(0, 90, 0);
        arms = new Arsenal(gunner); arms.Give(Guns.SAR21, 300); arms.Select(0);
        Peds.Watch(gunner);
        orbit = Random.Range(0f, 6.28f);
    }
    public void Leave() { leaving = true; }
    public void Resume() { leaving = false; }
    public bool Sees(Vector3 p) => !falling && Vector3.Distance(transform.position, p) < 250f && !Physics.Linecast(transform.position + Vector3.down * 2f, p + Vector3.up, 1 << 0);

    public void Damage(float e, Human attacker = null)
    {
        hp -= e * 0.1f;
        if (hp <= 0f && !falling)
        {
            falling = true;
            var rb = gameObject.AddComponent<Rigidbody>(); rb.mass = 2500f; rb.linearVelocity = vel; rb.angularVelocity = new Vector3(0, 3f, 0.5f);
            if (attacker != null && attacker.IsPlayer) Crime.Report(Crime.Kind.KillCop, transform.position, attacker);   // only the player's own fire makes it the player's crime
        }
    }
    void OnCollisionEnter(Collision c) { if (falling) { Effects.Explosion(transform.position); Synth.At(Synth.Explosion(), transform.position, 1f, 0.8f, 20f, 2000f); if (gunner) gunner.Damage(500f, null); Destroy(gameObject, 0.1f); } }

    void Update()
    {
        float dt = Time.deltaTime;
        rotor.Rotate(0, 2400f * dt, 0, Space.Self);     // ~400 rpm main rotor
        tailRotor.Rotate(2400f * 4.5f * dt, 0, 0, Space.Self);
        if (falling) return;
        var p = Player.I; if (p == null) return;
        Vector3 tgt = p.car ? p.car.transform.position : p.transform.position;
        orbit += dt * 0.15f;
        Vector3 want = leaving ? transform.position + (transform.position - tgt).normalized * 100f + Vector3.up * 30f : tgt + new Vector3(Mathf.Cos(orbit) * 70f, 65f, Mathf.Sin(orbit) * 70f);
        if (leaving && Vector3.Distance(transform.position, tgt) > 600f) { Destroy(gameObject); return; }
        // a simple flight controller: accelerate toward a point with ~4 m/s^2 at most, top speed ~60 m/s
        Vector3 desiredV = Vector3.ClampMagnitude((want - transform.position) * 0.6f, 55f);
        Vector3 acc = Vector3.ClampMagnitude((desiredV - vel) * 1.2f, 4.5f);
        vel += acc * dt; transform.position += vel * dt;
        Vector3 look = tgt - transform.position; look.y = 0;
        Quaternion yaw = look.sqrMagnitude > 1f ? Quaternion.LookRotation(look) : transform.rotation;
        Vector3 la = Quaternion.Inverse(yaw) * acc;
        transform.rotation = Quaternion.Slerp(transform.rotation, yaw * Quaternion.Euler(Mathf.Atan2(la.z, 9.81f) * Mathf.Rad2Deg, 0, -Mathf.Atan2(la.x, 9.81f) * Mathf.Rad2Deg), dt * 2f);
        spot.intensity = DayNight.Night01 > 0.3f ? 60f : 0f;
        spot.transform.rotation = Quaternion.LookRotation(tgt - spot.transform.position);
        arms.Tick();
        if (Crime.Stars >= 5 && !leaving && Sees(tgt) && Time.time > nextShot && gunner && !gunner.Dead)
        {
            nextShot = Time.time + Random.Range(1.2f, 2.5f);
            Vector3 m = gunner.Center + transform.right * 0.6f;
            Vector3 aim = (p.car ? tgt + Vector3.up : p.body.Center) - m;
            arms.Fire(m, aim.normalized, false, 0.006f);
        }
    }
}
