using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// A tracked vehicle of the army: a Vehicle whose wheels, steering, body and damage are its own, so that getting in, the camera, the display, the map and the police treat it like any car.
// Each road wheel hangs on its own spring and feels the ground with a ray, seven (six) a side; the tracks push along the ground with what the engine gives (power / speed, at most what grips), hold it sideways, and turn it on the spot by running against each other.
// The turret follows the view as fast as its real drive turns it, the gun rises and sinks within its limits and allows for the fall of the shell; both are felt in the hull when it fires.
//   Left mouse: main gun. Right mouse: gunner's sight. Left Shift: machine gun beside the gun. G: smoke.
[DefaultExecutionOrder(60)]   // after the camera (Player): the sight looks through it
public class Tank : MonoBehaviour
{
    public Vehicle v; public TankShape T; [System.NonSerialized] public Transform turret, gun, idle; public bool Heavy => !T.ifv;
    [System.NonSerialized] public bool Army = true, Taken, Hostile;   // Army: belongs to the army (taking it is a crime); Taken: the player has driven it; Hostile: its crew fights the player
    [System.NonSerialized] public int Shells, Rounds = 2400, Smoke = 2;     // main gun, machine gun, salvos of smoke
    public float Reload01 => reload <= 0f ? 1f : Mathf.Clamp01(1f - (readyAt - Time.time) / reload); public float Zoom { get; private set; } = 1f;

    // ---------- making one ----------
    public static Tank Build(Vehicle v, PhysicsMaterial pm, out Material head, out Material tail, List<Object> owned)
    {
        using var span = Hitch.Span("new tank"); var t = v.gameObject.AddComponent<Tank>(); t.v = v; t.T = v.type == Vehicle.Type.IFV ? TankShape.Hunter : TankShape.Leopard; head = GameKit.Glow(new Color(0.75f, 0.76f, 0.74f), Color.black); tail = GameKit.Glow(new Color(0.45f, 0.05f, 0.04f), Color.black); owned.Add(head); owned.Add(tail); t.Make(pm, head, tail, owned); return t;
    }
    int N; float[] squash, squashWas, wheelY; bool[] down; Transform[] road; Transform[] ends = new Transform[4]; readonly List<Renderer> nearR = new List<Renderer>(), farR = new List<Renderer>(); int shown = 2; MeshRenderer belts;
    void Make(PhysicsMaterial pm, Material head, Material tail, List<Object> owned)
    {
        idle = new GameObject("idle").transform; idle.SetParent(transform, false); var paint = CityArt.Paint(); void Near(GameObject g) => nearR.Add(g.GetComponent<MeshRenderer>()); void Far(GameObject g) { var r = g.GetComponent<MeshRenderer>(); r.forceRenderingOff = true; farR.Add(r); }
        Near(GameKit.Render(transform, "hull", T.hull, paint)); Far(GameKit.Render(transform, "far", T.far, paint, false)); turret = new GameObject("turret").transform; turret.SetParent(transform, false); turret.localPosition = T.ring; Near(GameKit.Render(turret, "turret", T.turret, paint)); Far(GameKit.Render(turret, "far", T.farTurret, paint, false));
        gun = new GameObject("gun").transform; gun.SetParent(turret, false); gun.localPosition = T.trunnion; barrel = GameKit.Render(gun, "gun", T.gun, paint).transform; Near(barrel.gameObject); Far(GameKit.Render(gun, "far", T.farGun, paint, false));
        N = T.wheels.Length; squash = new float[N * 2]; squashWas = new float[N * 2]; wheelY = new float[N * 2]; down = new bool[N * 2]; road = new Transform[N * 2]; for (int i = 0; i < N * 2; i++) { wheelY[i] = Contact; squash[i] = squashWas[i] = SAG; var g = GameKit.Render(transform, "road wheel", T.wheel, paint, false); road[i] = g.transform; road[i].localPosition = new Vector3(Side(i) * T.trackX, Contact, T.wheels[i % N]); Near(g); }
        for (int i = 0; i < 4; i++) { bool drive = i < 2; var g = GameKit.Render(transform, drive ? "drive wheel" : "idler", drive ? T.sprocket : T.wheel, paint, false); ends[i] = g.transform; ends[i].localPosition = new Vector3((i % 2 == 0 ? -1f : 1f) * T.trackX, drive ? T.driveY : T.idlerY, drive ? T.driveZ : T.idlerZ); if (!drive) ends[i].localScale = new Vector3(0.96f, T.idlerR / T.r, T.idlerR / T.r); Near(g); }
        Belts(owned); var lh = new GameKit.MB(); var lt = new GameKit.MB(); foreach (float s in new[] { -1f, 1f }) { if (T.ifv) { lh.Box(new Vector3(s * 1.28f - 0.16f, 1.32f, 3.50f), new Vector3(s * 1.28f + 0.16f, 1.42f, 3.516f)); lt.Box(new Vector3(s * 1.42f - 0.07f, 1.60f, -3.446f), new Vector3(s * 1.42f + 0.07f, 1.74f, -3.43f)); } else { lh.Box(new Vector3(s * 1.38f - 0.12f, 1.36f, 3.565f), new Vector3(s * 1.38f + 0.12f, 1.49f, 3.582f)); lt.Box(new Vector3(s * 1.55f - 0.08f, 1.45f, -3.806f), new Vector3(s * 1.55f + 0.08f, 1.55f, -3.79f)); } }
        Near(Kit.Emit(lh, transform, "head", head, owned).gameObject); Near(Kit.Emit(lt, transform, "tail", tail, owned).gameObject);
        // solid: hull and nose; the turret's box turns with it
        void Box(GameObject on, Vector3 a, Vector3 b) { var c = on.AddComponent<BoxCollider>(); c.center = (a + b) * 0.5f; c.size = b - a; c.sharedMaterial = pm; } Vector3 lo = T.body.min, hi = T.body.max; Box(gameObject, new Vector3(lo.x, 0.58f, lo.z), new Vector3(hi.x, hi.y, hi.z - 1.6f)); Box(gameObject, new Vector3(lo.x + 0.1f, 0.80f, hi.z - 1.6f), new Vector3(hi.x - 0.1f, 1.38f, hi.z - 0.05f)); Box(turret.gameObject, T.tower.min, T.tower.max);
        Shells = Heavy ? 42 : 240; reload = 0f; readyAt = 0f;
    }
    float Side(int i) => i < N ? -1f : 1f; const float SAG = 0.11f, BUMP = 0.32f, BELT = 0.07f; float Contact => T.r + BELT;   // the wheel's middle over the ground at rest: it stands on the track

    public void Show(float dist, bool hidden)
    {
        if (idleHold && !v.Resting) idleHold = false; int want = hidden && dist > 60f ? 0 : dist > (shown == 1 ? 92f : 100f) ? 1 : 2; if (want == shown) return; shown = want; foreach (var r in nearR) if (r) r.forceRenderingOff = want != 2; foreach (var r in farR) if (r) r.forceRenderingOff = want != 1; idleHold = false;
    }

    // ---------- one physics step ----------
    float spinL, spinR, yawRate; static readonly int MASK = ~((1 << Human.LAYER) | (1 << Human.RAGDOLL) | (1 << 2));
    public void Step(float dt)
    {
        var rb = v.rb; float m = v.S.mass, W = N * 2f, k = m * 9.81f / (W * SAG), c = 2f * 0.42f * Mathf.Sqrt(k * m / W); int on = 0; Vector3 up = transform.up, normal = Vector3.zero; const float FEEL = 0.14f; float high = Contact + BUMP + 0.05f;
        for (int i = 0; i < N * 2; i++)
        {
            Vector3 top = transform.TransformPoint(new Vector3(Side(i) * T.trackX, high, T.wheels[i % N])); float reach = high + SAG - FEEL; squashWas[i] = squash[i];
            bool hit = Physics.SphereCast(top, FEEL, -up, out var h, reach, MASK, QueryTriggerInteraction.Ignore) && h.rigidbody != rb; down[i] = hit; if (!hit) { squash[i] = 0f; wheelY[i] = Mathf.MoveTowards(wheelY[i], Contact - SAG, dt * 1.5f); continue; }
            float ground = high - h.distance - FEEL, x = Mathf.Clamp(ground + SAG, 0f, SAG + BUMP); squash[i] = x; wheelY[i] = Contact + x - SAG; on++; normal += h.normal;
            float f = k * x + c * (x - squashWas[i]) / dt + (x > SAG + 0.20f ? k * 3f * (x - SAG - 0.20f) : 0f); if (f > 0f) rb.AddForceAtPosition(up * Mathf.Min(f, m * 9.81f * 0.6f), top - up * high);
        }
        float grip = on / W; bool player = v.PlayerDriving; float vf = Vector3.Dot(rb.linearVelocity, transform.forward);
        if (player) { if (v.gear > 0 && vf < 0.5f && v.brake > 0.1f && v.throttle < 0.05f && !v.Wrecked) v.gear = -1; if (v.gear < 0 && v.throttle > 0.1f && vf > -0.5f) v.gear = 1; } else if (v.Reverse != (v.gear < 0) && Mathf.Abs(vf) < 1f) v.gear = v.Reverse ? -1 : 1;
        float gas = v.Wrecked ? 0f : v.gear < 0 && player ? v.brake : v.throttle, stop = v.gear < 0 && player ? v.throttle : v.brake, turn = v.Wrecked ? 0f : v.steer; if (v.handbrake) stop = 1f;
        if (grip > 0f)
        {
            normal.Normalize(); Vector3 fw = Vector3.ProjectOnPlane(transform.forward, normal).normalized, side = Vector3.Cross(normal, fw); float vx = Vector3.Dot(rb.linearVelocity, fw), vy = Vector3.Dot(rb.linearVelocity, side), mu = Mathf.Lerp(1f, 0.75f, DayNight.Wetness), max = v.gear < 0 ? 8.5f : Heavy ? 19.6f : 20.0f;
            // ahead: what the engine gives at this speed (power / speed, 70 % of it reaches the tracks), at most 3 m/s2, and never faster than it is built for; the earth it kneads and the brakes hold it back
            float pull = Mathf.Min(v.S.Pmax * 0.70f / Mathf.Max(Mathf.Abs(vx), 1f), m * 3f) * gas * Mathf.Clamp01((max - Mathf.Abs(vx)) * 0.8f) * (v.gear < 0 ? -1f : 1f), drag = (0.40f + (gas < 0.05f ? 0.9f : 0f) + Mathf.Abs(turn) * 0.5f + stop * 5.5f * mu) * m;
            float fx = pull; if (Mathf.Abs(vx) > 0.12f) fx -= Mathf.Sign(vx) * drag; else if (gas < 0.05f || stop > 0.1f) fx = -vx * m / dt * 0.25f;
            float fy = -Mathf.Clamp(vy * 9f, -7f * mu, 7f * mu) * m; Vector3 at = rb.worldCenterOfMass - up * (v.S.cogH * 0.75f); rb.AddForceAtPosition((fw * fx + side * fy) * grip, at);
            // round: the tracks run at different speeds. The player asks for a rate of turn (on the spot, too), a program at the controls steers it like a car
            float limit = Heavy ? 0.72f : 0.90f, want = player ? turn * Mathf.Min(limit, 4.6f / Mathf.Max(Mathf.Abs(vx), 0.1f)) * (vx < -0.4f && v.gear < 0 ? -1f : 1f) : Mathf.Clamp(vx * Mathf.Tan(turn * v.S.maxSteerDeg / (1f + vx * vx / 600f) * Mathf.Deg2Rad) / v.S.wheelbase, -limit, limit);
            yawRate = Vector3.Dot(rb.angularVelocity, up); rb.AddTorque(up * (Mathf.Clamp((want - yawRate) * 5f, -2.4f, 2.4f) * grip * mu), ForceMode.Acceleration); vf = vx;
        }
        spinL = vf + yawRate * T.trackX; spinR = vf - yawRate * T.trackX; float work = Mathf.Max(Mathf.Abs(spinL), Mathf.Abs(spinR)) / 19f; if (v.gear > 0) v.gear = Mathf.Clamp(1 + (int)(Mathf.Abs(vf) / 4.6f), 1, 4); float span4 = Mathf.Repeat(Mathf.Abs(vf), 4.6f) / 4.6f; v.rpm = Mathf.Lerp(v.rpm, 750f + 1100f * Mathf.Max(gas * 0.8f, Mathf.Abs(turn) * 0.45f) + 700f * (work > 0.02f ? span4 : 0f), dt * 3f);
        Vector3 air = rb.linearVelocity; rb.AddForce(-air * (air.magnitude * 0.5f * Atmosphere.AirDensity * v.S.CdA));
    }
    // what is in the way of 30 or 60 tonnes: cars are flattened, heavier ones pushed and dented
    public void Touch(Collision col, bool first)
    {
        var o = col.rigidbody ? Vehicle.Owner(col.collider) : null; float speed = v.rb.linearVelocity.magnitude; if (o)
        {
            if (o.Crushed) return; Vector3 to = o.transform.position - transform.position; bool into = Vector3.Dot(to, transform.forward) * (v.gear < 0 ? -1f : 1f) > 0f; if (speed > 0.6f && into && o.Crush(Crew)) { v.rb.linearVelocity *= 0.93f; return; }
            if (first && speed > 2f && !o.tank) { o.Hurt(speed * 30f, Crew); Synth.At(Synth.Crash(), col.GetContact(0).point, Mathf.Clamp01(speed / 8f), 0.7f, 5f, 300f); } return;
        }
        if (!first) return; float dv = col.impulse.magnitude / v.S.mass; if (dv > 0.8f) { Synth.At(Synth.Crash(), col.GetContact(0).point, Mathf.Clamp01(dv / 5f), 0.55f, 5f, 260f); Effects.Dust(col.GetContact(0).point, col.GetContact(0).normal, 5f); if (dv > 6f) v.Health -= (dv - 6f) * 12f; }
    }
    // how much of a blow comes through the armour
    public float Through(float dmg) => Heavy ? dmg < 160f ? 0f : (dmg - 130f) * 0.36f : dmg < 30f ? dmg * 0.12f : dmg < 160f ? dmg * 0.28f : dmg * 0.80f;
    public Human Crew => v.PlayerDriving && Player.I ? Player.I.body : v.driver;

    // ---------- the tracks ----------
    // Every link is drawn: the belt runs round its wheels, front to back on the ground, and lies on them wherever the springs have put them. Made anew only while it moves and somebody is near.
    Mesh belt; Vector3[] bv, bn; readonly Vector2[] path = new Vector2[32]; readonly float[] along = new float[33]; readonly float[] phase = new float[2]; float dust; bool idleHold;
    void Belts(List<Object> owned)
    {
        int links = T.links * 2; bv = new Vector3[links * 16]; bn = new Vector3[links * 16]; var uv = new Vector2[bv.Length]; var tris = new int[links * 24]; Vector2 outer = CityArt.Code(new Color(0.10f, 0.095f, 0.085f), 0.25f), inner = CityArt.Code(new Color(0.15f, 0.145f, 0.135f), 0.4f); for (int i = 0; i < uv.Length; i++) uv[i] = i % 16 < 4 ? outer : inner; for (int q = 0; q < links * 4; q++) { int a = q * 4, t = q * 6; tris[t] = a; tris[t + 1] = a + 1; tris[t + 2] = a + 2; tris[t + 3] = a; tris[t + 4] = a + 2; tris[t + 5] = a + 3; }
        belt = new Mesh { name = "tracks" }; belt.MarkDynamic(); owned.Add(belt); for (int s = 0; s < 2; s++) Lay(s); belt.SetVertices(bv); belt.SetNormals(bn); belt.SetUVs(0, uv); belt.SetTriangles(tris, 0); belt.bounds = new Bounds(new Vector3(0f, 0.7f, 0f), new Vector3(4f, 2f, 8f)); belts = GameKit.Render(transform, "tracks", belt, CityArt.Paint()).GetComponent<MeshRenderer>(); nearR.Add(belts);
    }
    void Lay(int s)
    {
        int n = 0; for (int i = 0; i < N; i++) path[n++] = new Vector2(T.wheels[i], wheelY[s * N + i] - T.r); bool rearDrive = T.driveZ < 0f; float bz = rearDrive ? T.driveZ : T.idlerZ, by = rearDrive ? T.driveY : T.idlerY, br = rearDrive ? T.driveR : T.idlerR, fz = rearDrive ? T.idlerZ : T.driveZ, fy = rearDrive ? T.idlerY : T.driveY, fr = rearDrive ? T.idlerR : T.driveR;
        for (int j = 0; j <= 6; j++) { float a = (-78f + j * 28f) * Mathf.Deg2Rad; path[n++] = new Vector2(bz - br * Mathf.Cos(a), by + br * Mathf.Sin(a)); } path[n++] = new Vector2(-1.7f, T.top); path[n++] = new Vector2(0f, T.top - 0.02f); path[n++] = new Vector2(1.7f, T.top); for (int j = 0; j <= 6; j++) { float a = (90f - j * 28f) * Mathf.Deg2Rad; path[n++] = new Vector2(fz + fr * Mathf.Cos(a), fy + fr * Mathf.Sin(a)); }
        along[0] = 0f; for (int i = 0; i < n; i++) { Vector2 d = path[(i + 1) % n] - path[i]; along[i + 1] = along[i] + Mathf.Sqrt(d.x * d.x + d.y * d.y); } float step = along[n] / T.links, h = step * 0.46f, x0 = (s == 0 ? -1f : 1f) * T.trackX - T.trackW * 0.5f, x1 = x0 + T.trackW; int p = 0, at = s * T.links * 16;
        for (int i = 0; i < T.links; i++)
        {
            float d = (i + phase[s]) * step; while (p < n - 1 && along[p + 1] < d) p++; Vector2 a = path[p], b = path[(p + 1) % n]; float len = Mathf.Max(along[p + 1] - along[p], 1e-4f), u = (d - along[p]) / len, tz = (b.x - a.x) / len, ty = (b.y - a.y) / len, cz = a.x + (b.x - a.x) * u, cy = a.y + (b.y - a.y) * u; float oz = -ty * BELT, oy = tz * BELT;
            Vector3 iA0 = new Vector3(x0, cy - ty * h, cz - tz * h), iB0 = new Vector3(x0, cy + ty * h, cz + tz * h), iA1 = iA0, iB1 = iB0; iA1.x = iB1.x = x1; Vector3 o = new Vector3(0f, oy, oz), oA0 = iA0 + o, oB0 = iB0 + o, oA1 = iA1 + o, oB1 = iB1 + o, nr = new Vector3(0f, tz, -ty);
            bv[at] = oA0; bv[at + 1] = oB0; bv[at + 2] = oB1; bv[at + 3] = oA1; bv[at + 4] = iB0; bv[at + 5] = iA0; bv[at + 6] = iA1; bv[at + 7] = iB1; bv[at + 8] = iA1; bv[at + 9] = oA1; bv[at + 10] = oB1; bv[at + 11] = iB1; bv[at + 12] = iB0; bv[at + 13] = oB0; bv[at + 14] = oA0; bv[at + 15] = iA0;
            for (int q = 0; q < 4; q++) { bn[at + q] = nr; bn[at + 4 + q] = -nr; bn[at + 8 + q] = Vector3.right; bn[at + 12 + q] = Vector3.left; } at += 16;
        }
    }
    // ---------- drawn every frame (Vehicle.LateUpdate) ----------
    Transform barrel; float recoil, angL, angR;
    // have the tracks moved by a millimetre since they were laid? (a tank with a crew that stands still laid 164 links every frame)
    float[] laid;
    bool Turned()
    {
        int n = wheelY.Length; if (laid == null) { laid = new float[n + 2]; laid[0] = -9f; } float e = 0.001f / T.pitch; bool moved = Mathf.Abs(phase[0] - laid[0]) > e || Mathf.Abs(phase[1] - laid[1]) > e; for (int i = 0; i < n && !moved; i++) moved = Mathf.Abs(wheelY[i] - laid[i + 2]) > 0.001f;
        if (moved) { laid[0] = phase[0]; laid[1] = phase[1]; for (int i = 0; i < n; i++) laid[i + 2] = wheelY[i]; } return moved;
    }
    public void Draw(float dt)
    {
        if (dt <= 0f) return; if (recoil > 0f) { recoil = Mathf.Max(0f, recoil - dt / (Heavy ? 0.9f : 0.16f)); float r = recoil > 0.88f ? (1f - recoil) / 0.12f : recoil / 0.88f; barrel.localPosition = new Vector3(0f, 0f, -T.recoil * Mathf.SmoothStep(0f, 1f, r)); }
        float fast = Mathf.Max(Mathf.Abs(spinL), Mathf.Abs(spinR)); if (shown < 2) return; if (v.Resting) { if (idleHold) return; idleHold = true; } else idleHold = false;
        phase[0] = Mathf.Repeat(phase[0] + spinL * dt / T.pitch, 1f); phase[1] = Mathf.Repeat(phase[1] + spinR * dt / T.pitch, 1f); angL = Mathf.Repeat(angL + spinL * dt / T.r * Mathf.Rad2Deg, 360f); angR = Mathf.Repeat(angR + spinR * dt / T.r * Mathf.Rad2Deg, 360f);
        for (int i = 0; i < N * 2; i++) road[i].SetLocalPositionAndRotation(new Vector3(Side(i) * T.trackX, wheelY[i], T.wheels[i % N]), Quaternion.Euler(i < N ? angL : angR, 0f, 0f)); for (int i = 0; i < 4; i++) { float q = T.r / (i < 2 ? T.driveR : T.idlerR); ends[i].localRotation = Quaternion.Euler((i % 2 == 0 ? angL : angR) * q, 0f, 0f); }
        if (Turned()) { Lay(0); Lay(1); belt.SetVertices(bv); belt.SetNormals(bn); }
        // dust and exhaust
        dust += fast * dt; if (dust > 1.1f && fast > 2.5f) { dust = 0f; float wet = DayNight.Wetness; if (wet < 0.6f) for (int s = -1; s <= 1; s += 2) Effects.Smoke(transform.TransformPoint(s * T.trackX, 0.15f, -T.body.extents.z), -transform.forward * 0.5f, 0.9f + fast * 0.05f, new Color(0.52f, 0.49f, 0.43f, 0.16f * (1f - wet))); }
        if (Crew && !v.Wrecked && v.throttle > 0.5f && Random.value < dt * 7f) Effects.Smoke(transform.TransformPoint(T.ifv ? 1.55f : 0.9f, T.ifv ? 1.5f : 1.3f, T.ifv ? 0.8f : -4.1f), T.ifv ? transform.right : -transform.forward, 0.7f, new Color(0.18f, 0.18f, 0.18f, 0.3f));
    }

    // ---------- turret and guns ----------
    public const float V120 = 1050f, V30 = 1080f; float readyAt, reload, mgAt, mgSay, smokeAt, turretYaw, gunPitch, sight01; Vector3 aim; bool aiming; int mgShot; public float MuzzleSpeed => Heavy ? V120 : V30; public Vector3 AimAt => aim;
    static readonly GunDef Coax = new GunDef { name = "7.62 mm machine gun", cal = "762", bulletKg = 0.0095f, v0 = 840f, bcG7 = 0.20f, spreadRad = 0.0016f, rpm = 720f, auto = true, mag = 200, kickDeg = 0.2f, tracerEvery = 5 };
    static readonly GunDef CoaxSoft = new GunDef { name = "7.62 mm machine gun", cal = "762", bulletKg = 0.0012f, v0 = 840f, bcG7 = 0.20f, spreadRad = 0.0016f, rpm = 720f, auto = true, mag = 200, kickDeg = 0.2f, tracerEvery = 3 };   // the crew's: as with the police, a third of the harm
    static readonly GunDef Kick120 = new GunDef { name = "120 mm", cal = "338", kickDeg = 2.4f }, Kick30 = new GunDef { name = "30 mm", cal = "338", kickDeg = 0.28f, auto = true };
    // turns turret and gun towards a point, as fast as they go; true when the gun points there
    public bool Point(Vector3 at, float dt)
    {
        aim = at; Vector3 l = transform.InverseTransformPoint(at) - T.ring; float yaw = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg; float left = Mathf.DeltaAngle(turretYaw, yaw); turretYaw = Mathf.Repeat(turretYaw + Mathf.Clamp(left, -T.traverse * dt, T.traverse * dt) + 180f, 360f) - 180f; turret.localRotation = Quaternion.Euler(0f, turretYaw, 0f);
        Vector3 q = turret.InverseTransformPoint(at) - T.trunnion; float flat = Mathf.Max(Mathf.Sqrt(q.x * q.x + q.z * q.z), 1f), t = flat / MuzzleSpeed, el = Mathf.Clamp(Mathf.Atan2(q.y + 4.905f * t * t, flat) * Mathf.Rad2Deg, T.down, T.up); float rest = el - gunPitch; gunPitch += Mathf.Clamp(rest, -T.lift * dt, T.lift * dt); gun.localRotation = Quaternion.Euler(-gunPitch, 0f, 0f); return Mathf.Abs(left) < 1.2f && Mathf.Abs(rest) < 1.2f;
    }
    public Vector3 Muzzle => gun.TransformPoint(T.muzzle);
    // soft: fired by the army's crew at the player (it does a part of the harm)
    public bool Fire(bool soft = false)
    {
        if (Time.time < readyAt || Shells <= 0 || v.Wrecked) return false; Shells--; reload = Heavy ? 6f : 0.30f; readyAt = Time.time + reload; recoil = 1f; Vector3 m = Muzzle, d = gun.forward; float sp = Heavy ? 0.0005f : 0.0012f; Vector3 dir = (d + Random.insideUnitSphere * sp).normalized; var by = Crew;
        ShellFire.Fire(m, dir * MuzzleSpeed + v.rb.linearVelocity, Heavy, by, v, soft); v.rb.AddForceAtPosition(-d * (Heavy ? 21000f : 700f), gun.position, ForceMode.Impulse);
        Effects.Muzzle(m, d, Heavy ? 7f : 2.4f); if (Heavy) { for (int i = 0; i < 9; i++) Effects.Fire(m + d * (0.3f + i * 0.28f) + Random.insideUnitSphere * 0.25f, 1.9f - i * 0.12f); for (int i = 0; i < 7; i++) Effects.Smoke(m + d * (0.5f + i * 0.5f), d * (5f - i * 0.5f) + Random.insideUnitSphere, 2.2f, new Color(0.66f, 0.65f, 0.62f, 0.34f)); Vector3 g = m; g.y = Physics.Raycast(m, Vector3.down, out var h, 4f, MASK, QueryTriggerInteraction.Ignore) ? h.point.y : transform.position.y; for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); Effects.Smoke(g + o * 1.2f, o * 4.5f, 1.5f, new Color(0.55f, 0.52f, 0.46f, 0.26f)); } }
        Synth.Shot(Heavy ? "120" : "30", m); if (by) Crime.Gunshot(m, by); if (v.PlayerDriving && Player.I) Player.I.Punched(Heavy ? Kick120 : Kick30); return true;
    }
    public bool MachineGun(Vector3? at = null, bool soft = false)
    {
        if (Time.time < mgAt || Rounds <= 0 || v.Wrecked) return false; Rounds--; mgAt = Time.time + 60f / Coax.rpm; Vector3 m = gun.TransformPoint(T.coax), to = at ?? aim, d = to - m; float dist = d.magnitude; if (Vector3.Dot(d, gun.forward) < 0.9f * dist) d = gun.forward * dist; else { float t = dist / Coax.v0; d += Vector3.up * (4.905f * t * t); }
        Vector2 r = Random.insideUnitCircle * Coax.spreadRad; Vector3 dir = Quaternion.AngleAxis(r.x * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(r.y * Mathf.Rad2Deg, transform.right) * d.normalized; mgShot++; var by = Crew; var gd = soft ? CoaxSoft : Coax; Projectiles.Fire(m + dir * 0.3f, dir * gd.v0, gd, by, mgShot % (int)gd.tracerEvery == 0); Effects.Muzzle(m, dir, 1f); Synth.At(Synth.Gunshot("762"), m, 0.9f, Random.Range(0.96f, 1.04f), 6f, 1500f); if (by && Time.time > mgSay) { mgSay = Time.time + 0.4f; Crime.Gunshot(m, by); } return true;
    }
    public bool Grenades() { if (Smoke <= 0 || Time.time < smokeAt || v.Wrecked) return false; Smoke--; smokeAt = Time.time + 2f; for (int i = 0; i < T.smoke.Length; i++) ShellFire.Grenade(turret.TransformPoint(T.smoke[i]), turret.TransformDirection(T.smokeDir[i]) * 17f + v.rb.linearVelocity); Synth.At(Synth.Gunshot("12ga"), turret.position, 0.7f, 0.7f, 6f, 300f); return true; }

    // ---------- the player in it ----------
    static readonly RaycastHit[] rays = new RaycastHit[24];
    void Update()
    {
        var p = Player.I; bool mine = v.PlayerDriving && p && p.car == v; if (!mine) { aiming = false; if (sight01 > 0f) { sight01 = 0f; Zoom = 1f; } return; }
        if (!Taken) { Taken = true; v.Keep = true; Hud.Hint("tank", "Mouse", "Aim the turret", "Left", "Main gun", "Right", "Gunner's sight", "Shift", "Machine gun", "G", "Smoke"); if (Army) Tanks.Stolen(this); }
        var mouse = Mouse.current; var kb = Keyboard.current; bool free = !Hud.MenuOpen && !Game.Over && !p.Paused && !Hud.Fading && !v.Wrecked && Cursor.lockState == CursorLockMode.Locked; float dt = Time.deltaTime; if (dt <= 0f || !p.cam) return;
        aiming = free && mouse != null && mouse.rightButton.isPressed; Point(Look(p.cam.transform), dt); if (!free || mouse == null || kb == null) return;
        if (Heavy ? mouse.leftButton.wasPressedThisFrame : mouse.leftButton.isPressed) { if (Shells <= 0) { if (mouse.leftButton.wasPressedThisFrame) Hud.Toast("No shells left", Hud.Note.Bad); } else Fire(); }
        if (kb.leftShiftKey.isPressed) MachineGun(); if (kb.gKey.wasPressedThisFrame && !Grenades()) Hud.Toast(Smoke > 0 ? "The launchers are not ready" : "No smoke grenades left");
    }
    // where the middle of the picture lies: past the tank itself
    Vector3 Look(Transform cam)
    {
        Vector3 from = cam.position, d = cam.forward; float skip = sight01 > 0.5f ? 0.5f : Mathf.Max(0f, Vector3.Dot(turret.position - from, d)); from += d * skip; int n = Physics.RaycastNonAlloc(from, d, rays, 1400f, ~(1 << 2), QueryTriggerInteraction.Ignore); float best = 1400f; for (int i = 0; i < n; i++) if (rays[i].distance < best && rays[i].rigidbody != v.rb && !(rays[i].collider is CharacterController)) { var h = Human.Of(rays[i].collider); if (h && h.IsPlayer) continue; best = rays[i].distance; } return from + d * Mathf.Max(best, 8f);
    }
    // the gunner's sight: seen from the turret, ten times enlarged. (LateUpdate runs after the player's camera)
    void LateUpdate()
    {
        var p = Player.I; if (!v.PlayerDriving || !p || p.car != v || !p.cam) { TankSight.Hide(this); return; } float dt = Time.deltaTime; bool was = sight01 > 0.5f; sight01 = Mathf.MoveTowards(sight01, aiming ? 1f : 0f, Time.unscaledDeltaTime / 0.18f); bool on = sight01 > 0.5f; if (on != was) FrameGen.Cut();
        if (on) { float fov = Mathf.Lerp(28f, 9f, Mathf.SmoothStep(0f, 1f, (sight01 - 0.5f) * 2f)); p.cam.transform.position = turret.TransformPoint(T.sight) + p.cam.transform.forward * 0.3f; p.cam.fieldOfView = fov; Zoom = Mathf.Tan(GameSettings.Fov * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad); } else { Zoom = 1f; if (was) p.cam.fieldOfView = GameSettings.Fov; }
        TankSight.Show(this, p.cam, on);
    }
    void OnDisable() { TankSight.Hide(this); }
}
