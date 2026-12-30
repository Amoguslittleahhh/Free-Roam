using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// A bicycle, a scooter or a small motorcycle, and how it goes: the rider's power against air, rolling and slope; steering by leaning (the lean that balances the curve, tan(a) = v2 / (g r)); brakes that are worth less in the rain; kerbs that jolt, walls and cars that throw
// the rider off. It follows its two wheels over the ground and is not one of the physics' bodies while somebody rides it; parked on its stand it is one, asleep until something knocks it over.
// The shapes: CycleKit. The rider's pose: HumanCycle. Whose they are, shops, sharing, saving: Cycles. Other people on them: CycleRiders.
public class Cycle : MonoBehaviour
{
    public enum Type { Used, City, Road, Fold, EBike, Kick, EScooter, Moto, Shared }
    public class Spec
    {
        public Type type; public string name, badge, note; public int price; public Color[] paints; public float mass, CdA = 0.6f, crr = 0.007f, brake = 4.8f, leanMax = 24f, crash = 3.4f, kerb = 5.2f;   // mass kg; brake m/s2 in the dry; crash: how fast (m/s) one may run into something and stay on; kerb: how fast up a full kerb
        public float cruise, top; public bool pedals = true, motor, drop, stands; public float watt, push, range;   // km/h; motor: goes by itself (push: newtons at most); range: metres on one battery, 0: none
        public float wb, r, tyre, head, rake, seat, bbY, bbZ, saddleY, tubeLen, crank = 0.17f, barW, barY, barZ, stem, sweep, deck, feetX, feetZ, feetGap;   // the measurements (metres, degrees): see CycleKit
        public bool Device => motor || type == Type.EBike;   // power assisted: not allowed on a footpath
    }
    static Color C(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
    public static readonly Spec[] Specs =
    {
        new Spec { type = Type.Used, name = "Used city bicycle", badge = "TITIWANGSA", note = "Six gears, most of them work. Basket, lamp and bell included.", price = 60, paints = new[] { C(0x7A2B25), C(0x2D4A3A), C(0x33475E) }, mass = 17f, crr = 0.0085f, cruise = 17f, top = 28f, brake = 4.2f, wb = 1.08f, r = 0.335f, tyre = 0.0195f, head = 19f, rake = 0.050f, seat = 17.5f, bbY = 0.285f, bbZ = -0.085f, saddleY = 0.90f, tubeLen = 0.50f, barW = 0.265f, barY = 1.02f, barZ = 0.185f, stem = 0.050f, sweep = 0.26f },
        new Spec { type = Type.City, name = "City bicycle", badge = "MERANTI", note = "Low frame, covered chain, basket. Goes to work in office shoes.", price = 180, paints = new[] { C(0x2E6F73), C(0xB9C4B6), C(0xA8483A), C(0x22324F) }, mass = 15.5f, cruise = 18f, top = 30f, wb = 1.09f, r = 0.335f, tyre = 0.0195f, head = 20f, rake = 0.052f, seat = 18f, bbY = 0.285f, bbZ = -0.088f, saddleY = 0.90f, tubeLen = 0.45f, barW = 0.265f, barY = 1.05f, barZ = 0.140f, stem = 0.045f, sweep = 0.38f },
        new Spec { type = Type.Road, name = "Road bicycle", badge = "KESTREL 9", note = "Eight and a half kilos and thin tyres. Fast; hates kerbs.", price = 650, paints = new[] { C(0x9E1B22), C(0x1B1D20), C(0xD8DADB), C(0x1F4E8C) }, mass = 8.5f, CdA = 0.37f, crr = 0.0042f, cruise = 28f, top = 45f, brake = 5.6f, leanMax = 30f, kerb = 3.6f, drop = true, wb = 0.99f, r = 0.336f, tyre = 0.0128f, head = 17f, rake = 0.045f, seat = 16.5f, bbY = 0.270f, bbZ = -0.091f, saddleY = 0.97f, tubeLen = 0.53f, barW = 0.205f, barY = 0.955f, barZ = 0.435f, stem = 0.095f, sweep = 0f },
        new Spec { type = Type.Fold, name = "Folding bicycle", badge = "LIPAT 20", note = "Small wheels, a hinge in the middle. Fold it (G) and take it along by bus, train or lift.", price = 260, paints = new[] { C(0xE0A81E), C(0x2B2E33), C(0x3C7FB1), C(0xC9CCCE) }, mass = 12f, CdA = 0.56f, crr = 0.0082f, cruise = 16f, top = 25f, kerb = 4f, leanMax = 22f, wb = 1.00f, r = 0.228f, tyre = 0.021f, head = 17f, rake = 0.030f, seat = 18f, bbY = 0.290f, bbZ = -0.105f, saddleY = 0.92f, tubeLen = 0.19f, barW = 0.245f, barY = 1.03f, barZ = 0.232f, stem = 0.012f, sweep = 0.06f },
        new Spec { type = Type.EBike, name = "Power-assisted bicycle", badge = "VOLTA PAB", note = "The motor helps while you pedal, up to 25 km/h. Cycle paths and roads only.", price = 1290, paints = new[] { C(0x2C2F33), C(0xC4C7C9), C(0x39584A) }, mass = 26f, CdA = 0.6f, crr = 0.009f, cruise = 25f, top = 29f, watt = 250f, range = 30000f, brake = 5.6f, kerb = 5.5f, wb = 1.08f, r = 0.252f, tyre = 0.027f, head = 18f, rake = 0.035f, seat = 18f, bbY = 0.285f, bbZ = -0.120f, saddleY = 0.88f, tubeLen = 0.42f, barW = 0.262f, barY = 1.06f, barZ = 0.215f, stem = 0.028f, sweep = 0.16f },
        new Spec { type = Type.Kick, name = "Kick scooter", badge = "SEPAK", note = "One foot on it, the other does the work. Fits under a table.", price = 90, paints = new[] { C(0x2B2E33), C(0x2F7DA8), C(0xB23A32) }, mass = 5f, CdA = 0.55f, crr = 0.013f, cruise = 12f, top = 16f, pedals = false, stands = true, brake = 3.2f, kerb = 1.6f, crash = 2.8f, leanMax = 13f, wb = 0.80f, r = 0.100f, tyre = 0.0150f, head = 12f, rake = 0f, deck = 0.088f, barW = 0.190f, barY = 1.00f, barZ = 0.209f, feetX = 0.026f, feetZ = -0.075f, feetGap = 0.27f },
        new Spec { type = Type.EScooter, name = "E-scooter", badge = "KILAT S", note = "Up to 25 km/h without lifting a foot. Registered, for cycle paths only.", price = 480, paints = new[] { C(0x202327), C(0x8D949A) }, mass = 18f, CdA = 0.62f, crr = 0.012f, cruise = 25f, top = 25f, pedals = false, motor = true, stands = true, watt = 420f, push = 135f, range = 18000f, brake = 4.6f, kerb = 2.6f, crash = 3f, leanMax = 16f, wb = 0.93f, r = 0.110f, tyre = 0.024f, head = 14f, rake = 0f, deck = 0.168f, barW = 0.215f, barY = 1.13f, barZ = 0.206f, feetX = 0.034f, feetZ = -0.085f, feetGap = 0.29f },
        new Spec { type = Type.Moto, name = "Used motorcycle, 110 cc", badge = "HARIMAU 110", note = "Starts at the third kick and then runs for ever. Belongs on the road.", price = 2800, paints = new[] { C(0x23508C), C(0x9C2A24), C(0x2F6B47) }, mass = 100f, CdA = 0.56f, crr = 0.015f, cruise = 60f, top = 90f, pedals = false, motor = true, watt = 6300f, push = 640f, brake = 6.4f, leanMax = 36f, kerb = 8f, crash = 4f, wb = 1.235f, r = 0.285f, tyre = 0.036f, head = 26f, rake = 0.060f, seat = 0f, bbY = 0.30f, bbZ = -0.155f, saddleY = 0.775f, barW = 0.290f, barY = 1.000f, barZ = 0.105f, stem = 0f, sweep = 0.22f, deck = 0.290f, feetX = 0.180f, feetZ = 0.070f },
        new Spec { type = Type.Shared, name = "Kayuh shared bicycle", badge = "", note = "Unlock it, ride it, leave it in a yellow box.", price = 0, paints = new[] { C(0x0E8C7F) }, mass = 19f, crr = 0.0095f, cruise = 16f, top = 26f, brake = 4.4f, kerb = 6f, wb = 1.08f, r = 0.325f, tyre = 0.0215f, head = 20f, rake = 0.050f, seat = 18f, bbY = 0.285f, bbZ = -0.085f, saddleY = 0.88f, tubeLen = 0.36f, barW = 0.265f, barY = 1.06f, barZ = 0.165f, stem = 0.040f, sweep = 0.30f },
    };

    public static Cycle Mine;                                   // the one the player rides, null if none
    public class Offer { public Type type; public string name, note; public int price; public float cruise, top; public System.Action buy; }   // price in dollars, speeds in km/h; buy: puts one beside the player (free in creative mode)
    public static readonly List<Offer> Shop = new List<Offer>();
    public static readonly List<Cycle> All = new List<Cycle>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Mine = null; Shop.Clear(); All.Clear(); tipT = 0f; }

    [System.NonSerialized] public Spec S; [System.NonSerialized] public CycleKit K; [System.NonSerialized] public Human rider; public Color paint; public float Charge = 1f; public bool Locked; [System.NonSerialized] public string number;
    public string Name => S.name; public float Speed => Mathf.Abs(v); public float Kmh => Mathf.Abs(v) * 3.6f; public float Battery => S.range > 0f ? Charge : -1f; public bool OnPath { get; private set; } public bool OnRoadway { get; private set; }
    public float Gauge => Mathf.Clamp01(Kmh / Mathf.Max(20f, S.top * 1.1f)); public string GearName => S.pedals ? gear.ToString() : "";

    // ---------- the parts ----------
    public Transform tilt, steerT, wheelF, wheelR, crankT, pedL, pedR; Transform saddleT; Rigidbody rb; BoxCollider box; MeshFilter[] f; MeshRenderer[] m; MeshRenderer farR, words, blurF, blurR; int shown = -1; bool lamps, stop; float seatUp;   // f, m: body, steer, wheelF, wheelR, spokesF, spokesR, crank, pedal L, pedal R, saddle, stand, lock
    static Material haze; EngineVoice voice; Light beam;
    public static Cycle Create(Transform parent, Type t, Vector3 at, float yaw, Color? colour = null)
    {
        Budget.Use(); using var span = Hitch.Span("new cycle"); var g = new GameObject(Specs[(int)t].name); g.transform.SetParent(parent, false); var c = g.AddComponent<Cycle>(); c.S = Specs[(int)t]; c.K = CycleKit.Of(t); c.paint = colour ?? c.S.paints[Random.Range(0, c.S.paints.Length)]; c.number = Random.Range(1000, 9999).ToString(); c.Build(); c.Put(at, yaw); All.Add(c); return c;
    }
    Transform Part(string n, Transform p, Vector3 at, Quaternion? q = null) { var o = new GameObject(n).transform; o.SetParent(p, false); o.localPosition = at; if (q.HasValue) o.localRotation = q.Value; return o; }
    void Build()
    {
        tilt = Part("tilt", transform, Vector3.zero); steerT = Part("steer", tilt, K.steerAt, K.steerQ); Quaternion inv = Quaternion.Inverse(K.steerQ); var fork = Part("fork", steerT, inv * (K.front - K.steerAt), inv); wheelF = Part("front wheel", fork, Vector3.zero); wheelR = Part("rear wheel", tilt, K.rear);
        if (S.pedals) { crankT = Part("crank", tilt, K.bb); pedR = Part("pedal", crankT, new Vector3(0.122f, -K.crankLen, 0f)); pedL = Part("pedal", crankT, new Vector3(-0.122f, K.crankLen, 0f)); } saddleT = Part("saddle", tilt, K.SaddleAt(K.saddleY)); seatUp = K.saddleY;
        var n = K.near; f = new MeshFilter[12]; m = new MeshRenderer[12]; void Draw(int i, Transform t, Mesh q) { if (!q || !t) return; var g = GameKit.Render(t, "part", q, Tin.Mat(paint), true); f[i] = g.GetComponent<MeshFilter>(); m[i] = g.GetComponent<MeshRenderer>(); if (i == 4 || i == 5) m[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        Draw(0, tilt, n.body); Draw(1, steerT, n.steer); Draw(2, wheelF, n.wheelF); Draw(3, wheelR, n.wheelR); Draw(4, wheelF, n.spokesF); Draw(5, wheelR, n.spokesR); Draw(6, crankT, n.crank); Draw(7, pedL, n.pedal); Draw(8, pedR, n.pedal); Draw(9, saddleT, n.saddle); Draw(10, tilt, n.stand); Draw(11, tilt, n.lockUp); if (m[11]) m[11].enabled = false;
        farR = GameKit.Render(tilt, "far", K.far, Tin.Mat(paint), false).GetComponent<MeshRenderer>(); farR.enabled = false; if (n.words) words = GameKit.Render(tilt, "words", n.words, CityArt.Letters(false), false).GetComponent<MeshRenderer>();
        if (S.type == Type.Shared) { var mb = new GameKit.MB(); for (int e = -1; e <= 1; e += 2) { Vector3 at = K.rear + new Vector3(e * 0.041f, 0.200f, -0.02f); CityArt.Write(mb, "KAYUH", CityArt.YELLOW, at + new Vector3(0f, 0.022f, 0f), new Vector3(0f, 0f, e), new Vector3(e, 0f, 0f), 0.030f, 0.2f); CityArt.Write(mb, number, CityArt.WHITE, at + new Vector3(0f, -0.018f, 0f), new Vector3(0f, 0f, e), new Vector3(e, 0f, 0f), 0.022f, 0.2f); } var q = Kit.Plain(mb, "number"); own.Add(q); words = GameKit.Render(tilt, "words", q, CityArt.Letters(false), false).GetComponent<MeshRenderer>(); }
        if (n.spokesF) { if (!haze) { haze = GameKit.Transparent(new Color(0.62f, 0.63f, 0.64f, 0.13f), 0.5f); haze.SetFloat("_Cull", 0f); haze.name = "spokes in motion"; } blurF = GameKit.Render(wheelF, "blur", K.blur, haze, false).GetComponent<MeshRenderer>(); blurR = GameKit.Render(wheelR, "blur", K.blur, haze, false).GetComponent<MeshRenderer>(); blurF.enabled = blurR.enabled = false; }
        rb = gameObject.AddComponent<Rigidbody>(); rb.mass = S.mass; rb.isKinematic = true; rb.useGravity = true; rb.linearDamping = 0.1f; rb.angularDamping = 0.6f; box = gameObject.AddComponent<BoxCollider>(); float hi = S.stands ? S.barY : 0.98f, L = S.wb * 0.5f + S.r; box.center = new Vector3(0f, hi * 0.5f + 0.01f, 0f); box.size = new Vector3(S.type == Type.Moto ? 0.34f : 0.18f, hi, L * 2f); rb.centerOfMass = new Vector3(0f, S.stands ? 0.25f : 0.42f, 0f);
        if (S.motor) { voice = gameObject.AddComponent<EngineVoice>(); voice.kind = S.type == Type.Moto ? EngineVoice.Kind.Four : EngineVoice.Kind.Electric; voice.Top = 7500f; voice.On = false; }
    }
    readonly List<Object> own = new List<Object>();
    void OnDestroy() { All.Remove(this); if (Mine == this) Mine = null; foreach (var o in own) if (o) Destroy(o); if (body != null) Traffic.Fixed.Remove(body); }

    // how it is drawn: 3 near by, 2 the lighter parts, 1 one piece, 0 not at all
    public void Show(float d, bool hidden)
    {
        int want = hidden ? 0 : d > (shown == 1 ? 36f : 40f) ? 1 : d > (shown == 2 ? 10f : 12f) && Mine != this ? 2 : 3; if (want == shown) return; int was = shown; shown = want; bool parts = want >= 2; farR.enabled = want == 1; farR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var s = want == 2 ? K.mid : K.near; for (int i = 0; i < m.Length; i++) if (m[i]) { m[i].forceRenderingOff = !parts; if (parts && (was < 2 || was != want)) { var q = i switch { 0 => s.body, 1 => s.steer, 2 => s.wheelF, 3 => s.wheelR, 4 => s.spokesF, 5 => s.spokesR, 6 => s.crank, 7 => s.pedal, 8 => s.pedal, 9 => s.saddle, 10 => s.stand, _ => s.lockUp }; if (q) f[i].sharedMesh = q; } } if (words) words.enabled = want >= 2 && d < 25f; Lamps(true);
    }
    void Lamps(bool force = false)
    {
        bool on = rider && !rider.Dead && (DayNight.Night01 > 0.25f || DayNight.Rain01 > 0.5f || S.type == Type.Moto) && (S.range <= 0f || Charge > 0.01f); if (on == lamps && stop == braking && !force) return; lamps = on; stop = braking; var q = Tin.Mat(paint, on, on && braking && S.motor); foreach (var r in m) if (r) r.sharedMaterial = q; farR.sharedMaterial = q;
        bool beamOn = on && Mine == this && DayNight.Night01 > 0.25f; if (beamOn && !beam) { beam = new GameObject("beam").AddComponent<Light>(); beam.transform.SetParent(steerT, false); beam.transform.position = steerT.position + steerT.forward * 0.25f + Vector3.up * 0.45f; beam.type = LightType.Spot; beam.spotAngle = 62f; beam.innerSpotAngle = 20f; beam.shadows = LightShadows.None; beam.color = new Color(1f, 0.96f, 0.88f); } if (beam) { beam.enabled = beamOn; beam.range = S.type == Type.Moto ? 38f : 18f; beam.intensity = S.type == Type.Moto ? 14f : 6f; beam.transform.rotation = Quaternion.LookRotation(transform.forward - Vector3.up * 0.16f); }
    }

    // ---------- standing about ----------
    public bool Fallen => !rider && Vector3.Dot(transform.up, Vector3.up) < 0.8f; bool loose; float looseT;
    public void Put(Vector3 at, float yaw)
    {
        v = vy = turn = lean = steerDeg = 0f; pos = at; this.yaw = yaw; pitch = 0f; loose = false; rb.isKinematic = true; box.enabled = !rider; transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); if (m[10]) m[10].enabled = !rider; if (m[11]) m[11].enabled = !rider && Locked; tilt.localRotation = Quaternion.Euler(0f, 0f, rider ? 0f : S.stands ? 5f : 7f); steerT.localRotation = K.steerQ * Quaternion.Euler(0f, rider ? 0f : -16f, 0f); if (crankT) Cranks(rider ? 90f : 235f); Physics.SyncTransforms();
    }
    public void Lock(bool on) { Locked = on; if (m[11]) m[11].enabled = on && !rider; }
    // pushed over, thrown down: from now on the physics has it until it lies still
    public void Drop(Vector3 vel, Vector3 spin)
    {
        Vector3 at = transform.position; Quaternion q = transform.rotation * Quaternion.Euler(0f, 0f, -lean); tilt.localRotation = Quaternion.identity; transform.SetPositionAndRotation(at + Vector3.up * 0.03f, q); box.enabled = true; rb.isKinematic = false; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.linearVelocity = vel; rb.angularVelocity = spin; loose = true; looseT = 0f; if (m[10]) m[10].enabled = false; if (m[11]) m[11].enabled = false; v = 0f; lean = 0f;
    }
    // called a few times a second for every machine nobody rides
    public void Rest(float dt)
    {
        if (rider) return; if (loose) { looseT += dt; if (rb.IsSleeping() || looseT > 6f && rb.linearVelocity.sqrMagnitude < 0.04f) { loose = false; rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None; pos = transform.position; yaw = transform.eulerAngles.y; } return; }
        // a car on its way through: over it goes, instead of stopping the car like a wall
        foreach (var o in Traffic.Movers()) { if (o.speed < 1f) continue; Vector3 d = transform.position - o.p; d.y = 0f; float r = o.v.S.L * 0.5f + 0.7f + o.speed * 0.12f; if (d.sqrMagnitude > r * r || Mathf.Abs(o.p.y - transform.position.y) > 2f) continue; Vector3 l = o.v.transform.InverseTransformPoint(transform.position); if (Mathf.Abs(l.x) > o.v.S.W * 0.5f + 0.5f) continue; Drop(o.vel * 0.7f + Vector3.up * 0.6f, Random.insideUnitSphere * 3f); Synth.At(Sounds.metal != null ? Synth.Clip(Sounds.metal) : Synth.Thud(), transform.position, 0.6f, 1.6f); return; }
    }
    public void PickUp() { if (loose || Fallen) { Vector3 at = transform.position; if (Physics.Raycast(at + Vector3.up * 0.8f, Vector3.down, out var h, 3f, GROUND, QueryTriggerInteraction.Ignore) && h.rigidbody == null) at = h.point; Vector3 fw = Vector3.ProjectOnPlane(transform.forward, Vector3.up); Put(at, fw.sqrMagnitude > 0.01f ? Quaternion.LookRotation(fw).eulerAngles.y : yaw); } }

    // ---------- on and off ----------
    // mount: 0 beside it, 1 in the saddle
    public float Mount { get; private set; } = 1f; bool getOff, wish; Vector3 offTo; float mountLen = 0.75f;
    public void Take(Human h)
    {
        PickUp(); rider = h; h.Bike = this; h.Seated = true; h.Aiming = false; h.Velocity = Vector3.zero; box.enabled = false; rb.isKinematic = true; if (m[10]) m[10].enabled = false; if (m[11]) m[11].enabled = false; Locked = false; seatUp = h.SaddleFor(this); if (saddleT) saddleT.localPosition = K.SaddleAt(seatUp); v = vy = turn = 0f; foot = 1f; Mount = 1f; getOff = wish = false; upW = 0f; power = 0f; still = 0f;
    }
    // the player gets on: a short movement from beside it
    public void Board(Player p)
    {
        if (Mine || p.car || rider) return; p.Equip(0); if (p.arms.model) p.arms.model.gameObject.SetActive(false); Take(p.body); Mine = this; Mount = 0f; mountLen = S.stands ? 0.45f : 0.8f; p.cc.enabled = false; p.transform.SetParent(Game.Root, true); foreach (var o in m) if (o) o.enabled = true; if (m[10]) m[10].enabled = false; if (m[11]) m[11].enabled = false; Lamps(true); Follow(p); 
        if (S.type == Type.Moto) { Synth.Play(Sounds.starter, transform.position, 0.45f, 1.3f, 5f, 80f, transform); Hud.Hint("moto", "W+S", "Throttle, brakes", "A+D", "Lean into the curve", "Space", "Both brakes hard", "H", "Horn", "F", "Get off"); }
        else if (S.stands) Hud.Hint("scooter", "W+S", S.motor ? "Go, brake" : "Kick, brake", "A+D", "Steer", "H", "Bell", "F", "Get off"); else Hud.Hint("cycle", "W+S", "Pedal, brake", "Shift", "Sprint, out of the saddle", "A+D", "Lean into the curve", "H", "Bell", "F", "Get off");
    }
    // where he steps down: to the left, or to the right if there is no room
    bool Beside(out Vector3 at)
    {
        for (int k = 0; k < 6; k++) { float s = k % 2 == 0 ? -1f : 1f; at = pos + transform.right * s * (k < 4 ? 0.62f : 0.95f) + transform.forward * (k < 2 ? -0.05f : -0.75f) + Vector3.up * 0.08f; if (Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, out var h, 1.6f, GROUND, QueryTriggerInteraction.Ignore)) at.y = h.point.y + 0.04f; if (!Physics.CheckCapsule(at + Vector3.up * 0.42f, at + Vector3.up * 1.4f, 0.27f, GROUND, QueryTriggerInteraction.Ignore)) return true; } at = pos + Vector3.up * 0.1f; return false;
    }
    // at: where he stands afterwards (null: beside it). now: without the movement
    public void Leave(bool now = false)
    {
        if (Mine != this) return; var p = Player.I; if (!now && !getOff) { getOff = true; v = 0f; Beside(out offTo); return; }
        Beside(out Vector3 at); Mine = null; Free(); p.transform.SetParent(Game.Root, true); p.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); p.body.transform.localPosition = Vector3.zero; p.body.transform.localRotation = Quaternion.identity; p.Dismounted(yaw); if (p.arms.model) p.arms.model.gameObject.SetActive(true); Put(pos, yaw); Cycles.Left(this);
    }
    // the rider is off it, however that came about
    void Free() { if (rider) { rider.Bike = null; rider.Seated = false; rider.OpenGrip(); } rider = null; getOff = wish = false; Mount = 1f; if (voice) { voice.On = false; voice.Speed = 0f; } if (whir && whir.isPlaying) whir.Stop(); if (blurF) blurF.enabled = blurR.enabled = false; if (m[4]) { m[4].enabled = m[5].enabled = true; } if (body != null) { Traffic.Fixed.Remove(body); listed = false; } braking = false; Lamps(true); if (beam) beam.enabled = false; }

    // thrown off: rider and machine go their own ways with the speed they had. hurt: the speed in m/s that was taken out of them
    public void Crash(Vector3 vel, Vector3 up, float hurt)
    {
        var h = rider; if (!h) return; bool me = Mine == this; Vector3 at = transform.position; float kmh = hurt * 3.6f; if (me) Mine = null; Free(); Quaternion upright = Quaternion.Euler(0f, yaw, 0f); if (me) { var p = Player.I; p.transform.SetParent(Game.Root, true); p.transform.rotation = upright; h.transform.localPosition = Vector3.zero; h.transform.localRotation = Quaternion.identity; }
        Synth.At(Synth.Crash(), at, Mathf.Clamp01(kmh / 60f) * 0.6f + 0.15f, 1.5f, 3f, 120f); Synth.At(Synth.Thud(), at, 0.7f); float soft = 0f; if (me) { var worn = Player.I.gear.worn; foreach (var a in worn.Values) soft += a.soft; } float dmg = Mathf.Max(0f, kmh - 10f) * (S.type == Type.Moto ? 0.95f : 0.7f) * Mathf.Clamp01(1f - soft); h.Velocity = vel * 0.85f + up; h.Grounded = true; h.Damage(dmg, null); Vector3 rel = vel * 0.35f + Vector3.up * 0.4f; Drop(rel, transform.forward * Random.Range(-2.5f, 2.5f) + transform.up * Random.Range(-1.5f, 1.5f) + transform.right * Mathf.Min(4f, hurt * 0.4f));
        if (h.Dead) { h.Ragdoll(Vector3.zero, h.Center); return; } if (me) { Player.I.Thrown(vel, Mathf.Clamp(0.9f + kmh * 0.03f, 1.1f, 2.8f)); if (kmh > 14f && Time.time > tipT) { tipT = Time.time + 90f; if (!Cycles.Helmet) Hud.Toast("A helmet takes the worst out of a fall. Bicycle shops and outfitters sell them", Hud.Note.Info); } } else CycleRiders.Down(h, vel);
    }
    static float tipT;
    // struck by a car (Vehicle.PedestrianContact)
    public void Struck(Vector3 carVel, float carMass)
    {
        var h = rider; if (!h) return; bool me = Mine == this; Vector3 own = transform.forward * v; if (me) Mine = null; Free(); if (me) { var p = Player.I; p.transform.SetParent(Game.Root, true); p.transform.rotation = Quaternion.Euler(0f, yaw, 0f); h.transform.localPosition = Vector3.zero; h.transform.localRotation = Quaternion.identity; } Drop(carVel * 0.8f + Vector3.up, Random.insideUnitSphere * 4f); Synth.At(Synth.Crash(), transform.position, 0.5f, 1.3f, 4f, 160f);
        if (!me) CycleRiders.Down(h, carVel); if ((carVel - own).magnitude * 3.6f < 12f) { h.Velocity = carVel; h.Damage(4f, null); if (me) Player.I.Thrown(carVel, 1.4f); else if (!h.Dead) h.Fall(1.6f, carVel * 6f); } else { h.HitByVehicle(carVel, h.Center, carMass); if (me) Player.I.Down(); }
    }

    // ---------- the ride ----------
    const int GROUND = ~((1 << Human.LAYER) | (1 << Human.RAGDOLL) | (1 << 2)); static readonly RaycastHit[] hits = new RaycastHit[12];
    Vector3 pos; float yaw, v, vy, turn, lean, steerDeg, pitch, power, foot = 1f, upW, still, crank = 90f, crankV, roll, slip, jolt, wob, kickT, pushW, gearT, hitT; int gear = 3; bool braking, winded; float gF, gR; bool known;
    public float Lean => lean; public float Steer => steerDeg; public float Foot => foot; public float Up => upW; public float Yaw => yaw; public float Kick => pushW; public float KickAt => kickT; public Vector3 Place => pos; public float Jolt => jolt; public bool Pedalling => crankV > 20f; public bool Braking => braking; public bool Hard { get; private set; } public float SaddleY => seatUp;

    // the player's keys, once a frame (Player.Update)
    public void Drive(Player p, Keyboard kb)
    {
        float dt = Time.deltaTime; if (dt <= 0f) return; if (p.body.HandsUp || Crime.Surrendering) wish = true;
        if (getOff) { Mount = Mathf.MoveTowards(Mount, 0f, dt / (S.stands ? 0.4f : 0.7f)); foot = Mathf.MoveTowards(foot, 1f, dt / 0.2f); Pose(dt, 0f); Follow(p); if (Mount <= 0f) Leave(true); return; }
        if (Mount < 1f) { Mount = Mathf.MoveTowards(Mount, 1f, dt / mountLen); Pose(dt, 0f); Follow(p); if (kb.fKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) getOff = true; return; }
        if (kb.fKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) { if (Speed < 1f) { Leave(); return; } wish = !wish; }
        if (S.type == Type.Fold && kb.gKey.wasPressedThisFrame && Speed < 1.2f) { Cycles.Fold(this, p); return; }
        if (kb.hKey.wasPressedThisFrame) Ring();
        float gas = kb.wKey.isPressed ? 1f : 0f, stopIt = kb.sKey.isPressed ? 1f : 0f, st = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f); bool sprint = kb.leftShiftKey.isPressed, hard = kb.spaceKey.isPressed; if (Player.DbgThrottle >= 0f) { gas = Mathf.Min(1f, Player.DbgThrottle); sprint = Player.DbgThrottle > 1f; st = Player.DbgSteer; stopIt = Player.DbgBrake; hard = Player.DbgBrake > 1f; }
        if (wish) { gas = 0f; stopIt = 1f; if (Speed < 0.6f) { Leave(); return; } }
        if (p.Stamina <= 0.01f) winded = true; else if (p.Stamina > 0.22f) winded = false; if (winded) sprint = false;
        for (int n = Mathf.Clamp(Mathf.CeilToInt(dt / 0.012f), 1, 6), i = 0; i < n && rider; i++) Step(dt / n, gas, sprint, stopIt, hard, st);
        if (!rider) return; Breath(p, dt, gas, sprint); Pose(dt, gas); Follow(p); Lamps(); Wear(p, dt);
    }
    void Breath(Player p, float dt, float gas, bool sprint)
    {
        if (S.motor) { if (!Boosted) p.Stamina = Mathf.Clamp01(p.Stamina + dt / 9f); return; } if (Boosted) { p.Stamina = 1f; return; } float hill = Mathf.Clamp01(-pitch / 7f); float d = gas <= 0f ? 1f / 12f : sprint ? -1f / 26f : hill > 0.2f ? -hill / 45f : S.type == Type.EBike && Charge > 0f ? 1f / 25f : S.type == Type.Kick ? 1f / 60f : 1f / 45f; p.Stamina = Mathf.Clamp01(p.Stamina + d * dt);
    }
    static bool Boosted => Boost.On || Creative.On;
    void Follow(Player p) { p.transform.SetPositionAndRotation(tilt.position, tilt.rotation); p.body.transform.localPosition = Vector3.zero; p.body.transform.localRotation = Quaternion.identity; p.body.Velocity = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * v; p.body.Grounded = true; p.body.Intent = 0f; }

    void Step(float dt, float gas, bool sprint, float stopIt, bool hard, float st)
    {
        float grip = Mathf.Clamp(Weather.Grip, 0.3f, 1f), mass = S.mass + (rider ? rider.Mass : 70f); Vector3 fw = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward; const float G = 9.81f;
        // power: legs take a moment to press, a motor less
        float cr = S.cruise / 3.6f, tp = S.top / 3.6f, sl = Mathf.Sin(-pitch * Mathf.Deg2Rad), rho = 0.5f * 1.17f * S.CdA; float Need(float q) => (S.crr * mass * G + rho * q * q) * q; power = Mathf.MoveTowards(power, gas, dt / (S.motor ? 0.25f : 0.45f)); float F = 0f, q = Mathf.Max(Mathf.Abs(v), 0.5f);
        if (S.pedals)
        {   // nobody pedals to a halt on a slope: uphill the legs give a little more
            float P = (sprint ? Need(tp) * 1.12f : Need(cr) * (S.type == Type.EBike ? 0.45f : 1.04f) + mass * G * Mathf.Max(0f, sl) * 1.2f) * power * (winded ? 0.7f : 1f); F = Mathf.Min(P / Mathf.Max(q, 1.1f), sprint ? 210f : 125f * power); if (S.type == Type.EBike && gas > 0f && Charge > 0f) { float help = Mathf.InverseLerp(26.5f / 3.6f, 23.5f / 3.6f, v); F += Mathf.Min(S.watt / Mathf.Max(q, 1.6f), 95f) * help * power; }
        }
        else if (S.motor) { float cut = S.type == Type.EScooter ? Mathf.InverseLerp(25.4f / 3.6f, 23.6f / 3.6f, v) : 1f; F = Mathf.Min(S.watt * 0.9f / q, S.push) * power * cut; if (S.range > 0f && Charge <= 0f) F = v < 1.8f ? 40f * power : 0f; }
        else
        {   // the kick scooter: a push, a glide, a push
            float want = sprint ? tp : cr; if (pushW > 0f) { kickT += dt / 0.42f; F = v < want * 1.25f ? 160f * Mathf.Sin(Mathf.Clamp01(kickT) * Mathf.PI) : 0f; if (kickT >= 1f) { pushW = 0f; kickT = 0f; still = sprint ? 0.22f : 0.55f; } } else { still -= dt; if (gas > 0f && still <= 0f && v < want * 1.05f) { pushW = 1f; kickT = 0f; } }
        }
        Vector3 wind = Weather.Wind; float air = v - Vector3.Dot(wind, fw) * 0.6f; float a = (F - rho * air * Mathf.Abs(air)) / mass; if (Mathf.Abs(v) > 0.03f) a -= Mathf.Sign(v) * S.crr * G; a -= sl * G * (Mathf.Abs(v) < 0.05f && gas <= 0f ? 0f : 1f);
        // brakes: blocks on wet rims bite late, tyres on a wet road let go early
        braking = stopIt > 0f && v > 0.05f || hard; Hard = hard; float b = 0f; if (braking) b = Mathf.Min((hard ? S.brake * 1.25f : S.brake * 0.72f) * Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0.55f, 1f, grip)), 0.86f * grip * G); if (v > 0f && b > 0f) { v = Mathf.Max(0f, v - b * dt); a = Mathf.Min(a, 0f); }
        if (stopIt > 0f && gas <= 0f && v <= 0.05f && !wish) v = Mathf.MoveTowards(v, -0.75f, 1.2f * dt); else if (v < 0f) v = Mathf.MoveTowards(v, 0f, 2.5f * dt); v += a * dt; if (gas <= 0f && Mathf.Abs(v) < 0.06f) v = v < 0f && stopIt > 0f ? v : 0f;
        // steering: the handlebar turns the slow machine, the lean turns the fast one
        float sp = Mathf.Abs(v), most = Mathf.Min(S.leanMax, Mathf.Atan(grip * 0.72f) * Mathf.Rad2Deg), tight = S.stands ? 1.05f : S.type == Type.Moto ? 2.1f : 1.7f, kMax = Mathf.Min(1f / tight, G * Mathf.Tan(most * Mathf.Deg2Rad) / Mathf.Max(sp * sp, 0.1f)); turn = Mathf.MoveTowards(turn, st, dt * (Mathf.Abs(st) > Mathf.Abs(turn) ? Mathf.Lerp(3.6f, 2.1f, sp / 12f) : 4.2f)); float shape = turn * (0.45f + 0.55f * Mathf.Abs(turn)), k = shape * kMax; wob = Mathf.PerlinNoise(Time.time * 1.7f, 3.3f) - 0.5f; float shaky = Mathf.InverseLerp(3.2f, 0.8f, sp) * (sp > 0.25f ? 1f : 0f) * (S.stands ? 0.4f : 1f); k += wob * 0.10f * shaky + wob * jolt * 0.05f; yaw += v * k * Mathf.Rad2Deg * dt; lean = Mathf.Lerp(lean, Mathf.Atan(v * Mathf.Abs(v) * k / G) * Mathf.Rad2Deg + wob * 2.4f * shaky, 1f - Mathf.Exp(-13f * dt)); steerDeg = Mathf.Lerp(steerDeg, Mathf.Clamp(Mathf.Atan(S.wb * k) * Mathf.Rad2Deg * 1.15f + (sp < 0.3f ? turn * 32f : 0f), -48f, 48f), 1f - Mathf.Exp(-16f * dt));
        // too much of everything on a wet road: the wheel slides away
        float asked = Mathf.Sqrt(Mathf.Pow(v * v * k, 2f) + b * b) / (grip * G); slip = asked > 0.80f && sp > 4f && grip < 0.86f && Mathf.Abs(lean) > 9f ? slip + dt : Mathf.Max(0f, slip - dt * 2f); if (slip > 0.38f) { slip = 0f; Hud.Toast("The wheel slid away on the wet road. Brake before the curve, not in it", Hud.Note.Bad); Crash(fw * v, transform.right * Mathf.Sign(lean) * 0.6f, Mathf.Min(5f, sp * 0.55f)); return; }
        jolt = Mathf.MoveTowards(jolt, 0f, dt * 2.6f); fw = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward; float step = v * dt; if (Mathf.Abs(step) > 1e-6f) { if (!Way(fw, ref step)) return; pos += fw * step; roll += step / S.r * Mathf.Rad2Deg; }
        if (!Ground(fw, dt)) return; People(fw); if (!rider) return; if (S.range > 0f && (gas > 0f || S.motor) && F > 5f && !Creative.On) Charge = Mathf.Max(0f, Charge - Mathf.Abs(step) / S.range * (S.motor ? 1f : 0.8f)); if (voice) { voice.On = S.type == Type.Moto || S.range <= 0f || Charge > 0f; voice.Load = power; voice.Speed = sp; voice.Slip = 0f; float rpm = sp * 60f / (2f * Mathf.PI * S.r); if (S.type == Type.Moto) { float[] box4 = { 17f, 11f, 8.2f, 6.6f }; gearT -= dt; float r1 = rpm * box4[gear = Mathf.Clamp(gear, 0, 3)]; if (r1 > (power > 0.6f ? 6600f : 5000f) && gear < 3 && gearT <= 0f) { gear++; gearT = 0.5f; } else if (r1 < 2700f && gear > 0 && gearT <= 0f) { gear--; gearT = 0.35f; } voice.Rpm = Mathf.Lerp(voice.Rpm, Mathf.Max(1350f + 1900f * power * Mathf.InverseLerp(4f, 0f, sp), r1), 1f - Mathf.Exp(-9f * dt)); } else voice.Rpm = 900f + sp * 700f; }
    }
    // is the way free? Walls, cars, posts: a slow touch turns the machine along them, a fast one throws the rider off
    bool Way(Vector3 fw, ref float step)
    {
        float s = Mathf.Sign(step), reach = S.wb * 0.5f + S.r * 0.75f - 0.24f, far = reach + Mathf.Abs(step); Vector3 lo = pos + Vector3.up * 0.50f, hi = pos + Vector3.up * 1.20f; int n = Physics.CapsuleCastNonAlloc(lo, hi, 0.24f, fw * s, hits, far, GROUND, QueryTriggerInteraction.Ignore); float best = float.MaxValue; int at = -1; for (int i = 0; i < n; i++) { var h = hits[i]; if (h.collider == box || h.collider is CharacterController || h.distance <= 0f || Mathf.Abs(h.normal.y) > 0.64f) continue; if (h.distance < best) { best = h.distance; at = i; } } if (at < 0) return true;
        var o = hits[at]; float room = Mathf.Max(0f, best - reach); step = s * Mathf.Min(Mathf.Abs(step), room); Vector3 nr = o.normal; nr.y = 0f; if (nr.sqrMagnitude < 0.01f) nr = -fw * s; nr.Normalize(); Vector3 them = o.rigidbody && !o.rigidbody.isKinematic ? o.rigidbody.linearVelocity : Vector3.zero; if (room > 0.03f) return true; float into = -Vector3.Dot(fw * v - them, nr); if (into <= 0f) return true;
        var other = Vehicle.Owner(o.collider); if (into > S.crash) { if (other) { other.Health -= into * into * 0.6f; if (other.rb.IsSleeping()) other.rb.WakeUp(); } Vector3 on = Vector3.ProjectOnPlane(fw * v, nr) * 0.8f + (other && o.point.y < pos.y + 1.05f ? fw * v * 0.55f + Vector3.up * into * 0.24f : nr * into * 0.12f); Crash(on, Vector3.up * 0.4f, into); return false; }
        if (Time.time > hitT && into > 1f) { hitT = Time.time + 0.5f; Synth.At(Synth.Thud(), o.point, 0.25f + into * 0.08f, 1.3f); jolt = Mathf.Max(jolt, 0.4f); } Vector3 along = Vector3.ProjectOnPlane(fw * v, nr); float side = Vector3.SignedAngle(fw, along.sqrMagnitude > 0.01f ? along : Vector3.Cross(nr, Vector3.up), Vector3.up); if (Mathf.Abs(side) < 75f) yaw += Mathf.Clamp(side, -1f, 1f) * Mathf.Min(Mathf.Abs(side), 2.2f); v = Mathf.Abs(side) > 60f ? 0f : Mathf.Sign(v) * along.magnitude; return true;
    }
    static float Under(Vector3 p, float y) { return Physics.Raycast(new Vector3(p.x, y + 0.62f, p.z), Vector3.down, out var h, 2.2f, GROUND, QueryTriggerInteraction.Ignore) && h.rigidbody == null && !(h.collider is CharacterController) ? h.point.y : float.NaN; }
    // the height of a wheel that stands or rolls here: a round wheel meets a kerb before its middle is there
    float Wheel(Vector3 p, Vector3 fw, out float flat)
    {
        flat = Under(p, pos.y); float best = float.IsNaN(flat) ? float.NegativeInfinity : flat; for (int i = -2; i <= 2; i++) { if (i == 0) continue; float d = i * 0.42f * S.r, g = Under(p + fw * d, pos.y); if (!float.IsNaN(g) && g - pos.y < 0.34f) best = Mathf.Max(best, g + Mathf.Sqrt(S.r * S.r - d * d) - S.r); } return best;
    }
    bool Ground(Vector3 fw, float dt)
    {
        float yF = Wheel(pos + fw * S.wb * 0.5f, fw, out float a), yR = Wheel(pos - fw * S.wb * 0.5f, fw, out float b); if (float.IsInfinity(yF) || float.IsInfinity(yR)) { if (float.IsInfinity(yF) && float.IsInfinity(yR)) { vy -= 9.81f * dt; pos.y += vy * dt; if (vy < -9f) { Crash(fw * v + Vector3.up * vy, Vector3.zero, -vy); return false; } return true; } if (float.IsInfinity(yF)) yF = yR - 0.4f; else yR = yF - 0.4f; }
        // an edge under the front wheel: up a kerb it costs speed, or the ride
        if (known && !float.IsNaN(a) && Mathf.Abs(v) > 0.2f) { float up = a - gF; if (Mathf.Abs(up) > 0.055f && Mathf.Abs(up) < 0.6f) { float sp = Mathf.Abs(v); if (up > 0f) { if (up > S.r * 1.1f && sp > 0.9f || sp > S.kerb * 1.35f && up > 0.09f) { Hud.Hint("kerb", "", "Take kerbs slowly, or cross where they are lowered"); Crash(fw * v * 0.8f, Vector3.up * 1.2f, sp * 0.6f); return false; } v *= 1f - Mathf.Clamp(up * 2.4f * Mathf.Clamp01(sp / S.kerb), 0f, 0.6f); jolt = Mathf.Clamp01(jolt + up * 4f * sp / S.kerb + 0.15f); } else jolt = Mathf.Clamp01(jolt - up * 2.5f * sp / 6f); Synth.At(Synth.Thud(), pos, Mathf.Clamp01(0.12f + Mathf.Abs(up) * sp * 0.25f), 1.5f, 1.5f, 40f); } } if (!float.IsNaN(a)) gF = a; known = true;
        float mid = (yF + yR) * 0.5f, to = Mathf.Atan2(yR - yF, S.wb) * Mathf.Rad2Deg; vy -= 9.81f * dt; float y = pos.y + vy * dt; if (y <= mid || mid - pos.y > -0.02f && vy > -1f) { if (vy < -4.6f) { Crash(fw * v, Vector3.zero, -vy); return false; } if (vy < -2f) jolt = 1f; float rise = mid - pos.y; pos.y = Mathf.Abs(rise) < 0.004f ? mid : Mathf.MoveTowards(pos.y, mid, Mathf.Max(0.6f, Mathf.Abs(rise) * 22f, Mathf.Abs(v) * 0.9f) * dt); vy = 0f; pitch = Mathf.Lerp(pitch, Mathf.Clamp(to, -32f, 32f), 1f - Mathf.Exp(-24f * dt)); } else { pos.y = y; pitch = Mathf.Lerp(pitch, Mathf.Clamp(-vy * 2f, -10f, 16f), 1f - Mathf.Exp(-3f * dt)); }
        return true;
    }
    void People(Vector3 fw)
    {
        if (Mathf.Abs(v) < 0.8f) return; for (int i = Peds.People.Count - 1; i >= 0; i--)
        {
            var h = Peds.People[i]; if (!h || h.Dead || h.Ragdolled || h.Seated || Time.time < h.StruckUntil) continue; Vector3 d = h.transform.position - pos; if (Mathf.Abs(d.y) > 1.2f) continue; float along = d.x * fw.x + d.z * fw.z, side = d.x * fw.z - d.z * fw.x; if (along < 0.1f || along > S.wb * 0.5f + 0.42f || Mathf.Abs(side) > 0.46f) continue; h.StruckUntil = Time.time + 0.8f; float sp = Mathf.Abs(v); Vector3 push = fw * sp + transform.right * Mathf.Sign(side == 0f ? 1f : side) * 0.8f;
            if (S.type == Type.Moto && sp > 5f) { h.HitByVehicle(fw * sp * 0.8f, h.Center, S.mass + 70f); if (Mine == this) Crime.Report(Crime.Kind.RunOver, h.transform.position, rider); Crash(fw * v * 0.7f, Vector3.up * 0.5f, sp * 0.5f); return; }
            if (sp < 2.4f) { if (h.Walker) h.Walker.Shove(push.normalized * 0.35f); Peds.Say(h, "Eh, careful with that!"); v *= 0.4f; continue; }
            h.Fall(1.4f, push * h.Mass * 0.30f); Peds.Say(h, "Aiyo! Watch where you ride!"); Synth.At(Synth.Thud(), h.Center, 0.6f); if (sp > 5.8f) { Crash(fw * v * 0.7f, Vector3.up * 0.4f, sp * 0.5f); return; } v *= 0.35f; jolt = 1f;
        }
    }
    void Wear(Player p, float dt)
    {
        var bk = City.BlockAt(pos.x, pos.z); OnRoadway = bk == null && City.OnRoad(pos.x, pos.z) && pos.y < 3f; OnPath = City.OnCyclePath(pos);
        // what the drivers behind see: something narrow that moves along the lane
        if (OnRoadway) { body ??= new Traffic.Body(); if (!listed) { listed = true; Traffic.Fixed.Add(body); } Vector3 fw = transform.forward; fw.y = 0f; body.p = pos; body.f = fw.sqrMagnitude > 0.01f ? fw.normalized : Vector3.forward; body.vel = body.f * v; body.speed = Mathf.Abs(v); body.hl = S.wb * 0.5f + S.r; body.hw = 0.38f; body.stand = body.speed < 0.3f ? body.stand + dt : 0f; body.dead = body.stand > 9f; } else if (listed) { listed = false; Traffic.Fixed.Remove(body); }
    }
    Traffic.Body body; bool listed;

    // ---------- other people's: moved along by whoever leads them (CycleRiders) ----------
    public void Lead(Vector3 at, float heading, float speed, bool pedals, float dt)
    {
        float dy = Mathf.DeltaAngle(yaw, heading); yaw = heading; pos = at; float k = speed > 0.4f ? dy * Mathf.Deg2Rad / Mathf.Max(0.02f, speed * dt) : 0f; v = speed; roll += speed * dt / S.r * Mathf.Rad2Deg; lean = Mathf.Lerp(lean, Mathf.Clamp(Mathf.Atan(speed * speed * k / 9.81f) * Mathf.Rad2Deg, -20f, 20f), 1f - Mathf.Exp(-7f * dt)); steerDeg = Mathf.Lerp(steerDeg, Mathf.Clamp(Mathf.Atan(S.wb * k) * Mathf.Rad2Deg, -35f, 35f), 1f - Mathf.Exp(-9f * dt)); if (S.stands && !S.motor) { if (pushW > 0f) { kickT += dt / 0.45f; if (kickT >= 1f) { pushW = 0f; still = Random.Range(0.6f, 1.3f); } } else { still -= dt; if (pedals && still <= 0f && speed > 0.5f) { pushW = 1f; kickT = 0f; } } }
        Pose(dt, pedals ? 1f : 0f); if (rider) { rider.transform.SetPositionAndRotation(tilt.position, tilt.rotation); rider.Velocity = transform.forward * speed; } if ((Time.frameCount & 15) == 0) Lamps(); if (voice) { voice.On = true; voice.Speed = speed; voice.Load = pedals ? 0.4f : 0f; voice.Rpm = 1400f + Mathf.Repeat(speed * 0.22f, 1f) * 3600f; }
    }

    // ---------- everything that turns ----------
    void Cranks(float deg) { crank = Mathf.Repeat(deg, 360f); if (!crankT) return; crankT.localRotation = Quaternion.Euler(crank, 0f, 0f); }
    void Pose(float dt, float gas)
    {
        float sp = Mathf.Abs(v); foot = Mathf.MoveTowards(foot, sp < 0.75f && (gas <= 0f || sp < 0.12f) || v < -0.05f ? 1f : 0f, dt / (sp > 2f ? 0.12f : 0.26f));
        if (crankT)
        {   // the gears keep the feet at 55 to 85 turns a minute; whoever stops pushing leaves the pedals level
            float dev = 5.4f; gearT -= dt; float[] g = S.type == Type.Shared ? one : S.type == Type.Road ? race : six; gear = Mathf.Clamp(gear, 1, g.Length); dev = g[gear - 1]; float rpm = sp / dev * 60f; if (gearT <= 0f) { if (rpm > 86f && gear < g.Length) { gear++; gearT = 0.7f; Click(); } else if (rpm < 56f && gear > 1) { gear--; gearT = 0.5f; Click(); } }
            bool turnThem = gas > 0f && sp > 0.15f && foot < 0.5f; float want = turnThem ? sp / dev * 360f : 0f; crankV = Mathf.MoveTowards(crankV, want, (want > crankV ? 700f : 900f) * dt); if (!turnThem && sp > 0.4f) { float to = Mathf.DeltaAngle(crank, Mathf.Repeat(crank, 360f) < 180f ? 90f : 270f); if (crankV < 60f) crankV = Mathf.Clamp(to * 5f, 0f, 160f); } float next = crank + crankV * dt; if (foot > 0.5f && sp < 0.4f) next = Mathf.LerpAngle(crank, 235f, 1f - Mathf.Exp(-7f * dt)); Cranks(next);
            Quaternion q = Quaternion.Euler(-crank, 0f, 0f); pedL.localRotation = q * Quaternion.Euler(PedalTilt(crank + 180f), 0f, 0f); pedR.localRotation = q * Quaternion.Euler(PedalTilt(crank), 0f, 0f); upW = Mathf.MoveTowards(upW, gas > 0f && power > 0.8f && foot < 0.1f && Hill(sp) ? 1f : 0f, dt / 0.4f);
        }
        float sway = upW * Mathf.Sin(crank * Mathf.Deg2Rad) * 5.5f, down = foot * (S.stands ? 3.5f : 6.5f); transform.SetPositionAndRotation(pos, Quaternion.Euler(pitch, yaw, 0f)); tilt.localRotation = Quaternion.Euler(0f, 0f, -(lean + sway) + down); steerT.localRotation = K.steerQ * Quaternion.Euler(0f, steerDeg - sway * 0.35f - down * 0.8f, 0f); wheelF.localRotation = wheelR.localRotation = Quaternion.Euler(Mathf.Repeat(roll, 360f), 0f, 0f);
        if (blurF && shown >= 2) { bool fast = sp / S.r > 13f; if (blurF.enabled != fast) { blurF.enabled = blurR.enabled = fast; if (m[4]) m[4].enabled = !fast; if (m[5]) m[5].enabled = !fast; } } Sound(dt, sp, gas);
    }
    bool Hill(float sp) => Mine == this && Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Player.DbgThrottle > 1f) && !winded && sp < S.top / 3.6f * 0.93f && S.type != Type.EBike;
    // toes a little down as the pedal comes up behind, level at the bottom
    public static float PedalTilt(float deg) => 9f + 9f * Mathf.Sin((deg - 40f) * Mathf.Deg2Rad);
    static readonly float[] six = { 2.4f, 3.0f, 3.8f, 4.7f, 5.8f, 7.0f }, race = { 2.6f, 3.4f, 4.3f, 5.3f, 6.4f, 7.7f, 9.2f }, one = { 2.9f, 3.9f, 5.2f };

    // ---------- sound: the pawls of the freewheel, the chain and tyres, the bell ----------
    AudioSource whir; float tickAt; static AudioClip bell, tyres, tick; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetSounds() { bell = tyres = tick = null; haze = null; }
    static AudioClip Bell { get { if (bell) return bell; const int R = 44100; var d = new float[(int)(R * 1.5f)]; for (int hit = 0; hit < 2; hit++) { int o = (int)(hit * 0.115f * R); for (int i = o; i < d.Length; i++) { float t = (i - o) / (float)R; d[i] += 0.32f * (Mathf.Sin(t * 2f * Mathf.PI * 2350f) * Mathf.Exp(-t * 4.2f) + 0.55f * Mathf.Sin(t * 2f * Mathf.PI * 3890f) * Mathf.Exp(-t * 6.5f) + 0.30f * Mathf.Sin(t * 2f * Mathf.PI * 6120f) * Mathf.Exp(-t * 11f)) * Mathf.Min(1f, t * 900f); } } bell = AudioClip.Create("bicycle bell", d.Length, 1, R, false); bell.SetData(d, 0); return bell; } }
    static AudioClip Tick { get { if (tick) return tick; const int R = 44100; var d = new float[R / 50]; var g = new System.Random(5); for (int i = 0; i < d.Length; i++) { float t = i / (float)R; d[i] = ((float)g.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 900f) * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * 4200f) * Mathf.Exp(-t * 500f) * 0.35f; } tick = AudioClip.Create("freewheel", d.Length, 1, R, false); tick.SetData(d, 0); return tick; } }
    void Click() { if (Mine == this) Synth.At(Tick, pos + Vector3.up * 0.4f, 0.30f, 0.7f, 1f, 15f); }
    public void Ring(bool other = false)
    {
        if (S.type == Type.Moto) { Synth.At(Synth.Horn(), pos + Vector3.up * 0.8f, 0.55f, 1.5f, 5f, 160f); Peds.Horn(pos, transform.forward); return; } Synth.At(Bell, pos + Vector3.up * 0.9f, other ? 0.35f : 0.6f, Random.Range(0.97f, 1.03f), 2.5f, 60f); ringT = Time.time; if (!other) Cycles.Rang(this);
    }
    float ringT = -9f; public bool Ringing => Time.time - ringT < 1.6f;
    void Sound(float dt, float sp, float gas)
    {
        if (S.type == Type.Moto) return; bool near = Mine == this || (Synth.Ear - pos).sqrMagnitude < 18f * 18f; if (!near) { if (whir && whir.isPlaying) whir.Stop(); return; }
        if (!whir) { if (!tyres) tyres = Synth.Clip(Sounds.tyres); whir = gameObject.AddComponent<AudioSource>(); whir.clip = tyres; whir.loop = true; whir.playOnAwake = false; whir.spatialBlend = 1f; whir.minDistance = 1.2f; whir.maxDistance = 30f; whir.priority = 160; } float vol = Mathf.Clamp01(sp / 11f) * 0.20f; if (vol > 0.004f) { if (!whir.isPlaying) whir.Play(); whir.volume = vol; whir.pitch = 1.25f + sp * 0.035f; } else if (whir.isPlaying) whir.Stop();
        if (crankT && sp > 0.8f && crankV < sp * 20f) { tickAt += sp / (2f * Mathf.PI * S.r) * 18f * dt; if (tickAt > 1f) { tickAt %= 1f; Synth.At(Tick, pos + Vector3.up * 0.35f, Mine == this ? 0.13f : 0.07f, Random.Range(0.95f, 1.05f), 1f, 12f); } }
    }

    // ---------- the camera ----------
    // it swings round behind the rider when the mouse is left alone
    public void View(ref float camYaw, ref float camPitch, float idle, float dt) { if (idle < 1.6f || Mathf.Abs(v) < 1.6f) return; float w = 1f - Mathf.Exp(-2.4f * dt); camYaw = Mathf.LerpAngle(camYaw, yaw, w); camPitch = Mathf.Lerp(camPitch, 11f + pitch * 0.4f, w * 0.8f); }
    // with his own eyes: between the brows, looking where the mouse points; of the lean a third is felt
    public void Eye(Player p, Camera cam, float camYaw, float camPitch)
    { var h = p.body; float s = h.H / 1.75f; Vector3 at = h.head.position + tilt.up * 0.085f * s + Quaternion.Euler(0f, camYaw, 0f) * Vector3.forward * 0.085f * s; cam.transform.SetPositionAndRotation(at, Quaternion.Euler(camPitch + jolt * wob * 3f, camYaw, -lean * 0.35f)); }
}
