using System.Collections.Generic;
using UnityEngine;

// The Loop Line at work: eight driverless trains of six open cars on their timetable (MetroTable), the doors of trains and platforms, the fare gates and lifts, people who wait, get on and get off near the player, and the player himself, who holds his card to the gate (Fares), walks in, rides standing, walks through the whole train, and
// walks out wherever he likes. What stands still is in MetroBuild, the cars are in MetroTrain. Everything follows one clock that stands still when the game does.
public static partial class Metro
{
    class Rider { public Human h; public int car, seat; public bool up; }
    class Train { public int id, dir, track, stop = -1, was = -1; public float phase, s, v, since, left, open, drawn = -1f; public bool chimed, letOut, far; public readonly Car[] cars = new Car[CARS]; public readonly Joint[] joints = new Joint[CARS - 1]; public readonly List<Rider> riders = new List<Rider>(); public AudioSource hum, whine; }
    static readonly List<Train> trains = new List<Train>(); static float clock; static bool ready;
    static Train ride, told; static int rideCar; static bool paid; static float landingAt = -9f, guardT, trackT, crowdT, boardT; static Station here; static string ledText; static Mesh ledMesh;
    static Interact.Spot gateSpot, liftSpot, infoSpot; static Platform spotOf; static bool spotUp;
    class Waiting { public Human h; public Platform pf; public Vector3 spot; public bool walking; } static readonly List<Waiting> waiting = new List<Waiting>(); static readonly List<Human> leaving = new List<Human>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics()
    {   // Domain Reload can be off: statics would keep destroyed objects from the last Play
        Stations.Clear(); trains.Clear(); legs.Clear(); clock = 0f; ready = false; ride = told = null; rideCar = 0; paid = false; landingAt = -9f; guardT = trackT = crowdT = boardT = 0f; here = null; ledText = null; ledMesh = null; gateSpot = liftSpot = infoSpot = null; spotOf = null; waiting.Clear(); leaving.Clear(); for (int i = 0; i < kinds.Length; i++) kinds[i] = null; tailLamp = clear = null; bellowsMesh = null; rid = 0f;
    }

    // ---------- what others may ask ----------
    public static bool Riding => ride != null;
    public const string CODE = "LP", LINE = "Loop Line"; public static Color LineColor => LineRed;
    static float rid;   // metres ridden since the card was held to the gate
    // where trains of a direction are going, seen from a station: the next of the four big stops that is not just round the corner, and the one before it on the way. ahead: the train has yet to come to this station
    public static string Towards(int id, int dir, bool ahead = false) { int n = Stations.Count; if (n < 4) return ""; int a = ahead ? id : id + dir, b = a + dir; if (((b % 2) + 2) % 2 != 0) b += dir; string S(int i) => Stations[((i % n) + n) % n].name; return S(b) + " via " + S(a); }
    // the player's ride: the station that comes next (or where the train stands), and how long until its doors open. Returns the direction
    public static int Ride(out int next, out bool at, out float seconds) { next = 0; at = false; seconds = 0f; if (ride == null) return 1; at = ride.stop >= 0; next = at ? ride.stop : Next(ride); seconds = at ? 0f : Until(ride, next); return ride.dir; }
    public static float RidTo(int next) => rid + (ride == null || ride.stop == next ? 0f : Mathf.Repeat((Stations[next].s - ride.s) * ride.dir, Length));
    // where the player's train is going: "Loop Line, next station Central" (empty: he is not in one)
    public static string Status => ride == null ? "" : ride.stop >= 0 ? "Loop Line, " + Stations[ride.stop].name : "Loop Line, next station " + Stations[Next(ride)].name;
    public static Station Nearest(Vector3 p) { Station b = null; float bd = float.MaxValue; foreach (var s in Stations) { float x = s.at.x - p.x, z = s.at.z - p.z, d = x * x + z * z; if (d < bd) { bd = d; b = s; } } return b; }
    // the stop that comes next (standing at one: the one after it)
    static int Next(Train t) { int b = 0; float bd = float.MaxValue; for (int i = 0; i < Stations.Count; i++) { if (i == t.stop) continue; float d = Mathf.Repeat((Stations[i].s - t.s) * t.dir, Length); if (d < bd) { bd = d; b = i; } } return b; }

    static void Trains(Transform top)
    {
        if (Stations.Count < 8) return; Schedule();
        for (int d = 0; d < 2; d++) for (int i = 0; i < EACH; i++) { var t = new Train { id = trains.Count, dir = d == 0 ? 1 : -1, track = d, phase = i * Lap / EACH }; var root = new GameObject("train " + t.id).transform; root.SetParent(top, false); for (int c = 0; c < CARS; c++) { t.cars[c] = NewCar(root, c == 0 ? 1 : c == CARS - 1 ? -1 : 0); if (c > 0) t.joints[c - 1] = NewJoint(t.cars[c - 1]); } trains.Add(t); }
    }

    // ---------- every frame (Game.Update) ----------
    public static void Tick(Player p)
    {
        if (trains.Count == 0 || !p) return; using var span = Hitch.Span("metro"); float dt = Time.deltaTime; clock = Mathf.Repeat(clock + dt, Lap); if (!ready) { ready = true; Interact.Finder(Offer); }
        var cam = GameKit.Cam; Vector3 me = p.Where, eye = cam ? cam.transform.position : me; if (ride != null && Rides.In != ride.cars[rideCar].t) ride = null;   // put down somewhere else
        foreach (var t in trains) Move(t, p, me, eye, dt);
        Halls(p, me, eye, dt); if (ride == null) Enter(p, me); Guard(p, me, dt);
        if (ride == null && told != null) { foreach (var c in told.cars) if (c.led) c.led.enabled = false; told = null; }
        crowdT -= dt; if (crowdT <= 0f) { crowdT = 0.25f; Crowd(p, me); }
    }

    static void Move(Train t, Player p, Vector3 me, Vector3 eye, float dt)
    {
        Where(t.dir, clock + t.phase, out t.s, out t.v, out t.stop, out t.since, out t.left); t.open = t.stop < 0 ? 0f : Mathf.Min(Mathf.Clamp01((t.since - 0.8f) / 1.5f), Mathf.Clamp01((t.left - 1.2f) / 1.6f));
        Vector3 mid = Line(t.s, 0f, out _); float dx = mid.x - eye.x, dz = mid.z - eye.z, d2 = dx * dx + dz * dz; bool mine = t == ride, far = d2 > 480f * 480f && !mine; if (far && (Time.frameCount + t.id * 3) % 12 != 0) return;   // (far away five times a second is enough)
        float zoom = Mathf.Max(1f, p.Zoom), reach = 130f * zoom; bool door = t.drawn != t.open;
        for (int i = 0; i < CARS; i++)
        {
            var c = t.cars[i]; Pose(t.dir, t.s, i, out var at, out var turn); c.t.SetPositionAndRotation(at, turn); float e = (at - eye).sqrMagnitude, r = c.isNear ? reach + 8f : reach; bool near = e < r * r || mine; if (near != c.isNear) { c.isNear = near; c.near.SetActive(near); c.far.SetActive(!near); if (near) ShowDoors(c, t.open); }
            bool solid = mine || me.y > 6f && (at - me).sqrMagnitude < 48f * 48f; if (solid != c.solid) { c.solid = solid; c.hull.SetActive(solid); } if (door) { if (near) ShowDoors(c, t.open); bool shut = t.open < 0.5f; if (c.shut.activeSelf != shut) c.shut.SetActive(shut); }
        }
        for (int i = 0; i < CARS - 1; i++) if (t.cars[i].isNear) Bend(t.joints[i], t.cars[i].t, t.cars[i + 1].t);
        t.drawn = t.open; bool close = d2 < 140f * 140f; if (t.stop >= 0) { var pf = Stations[t.stop].sides[t.track]; pf.open = t.open; pf.fed = Time.frameCount; }
        Vector3 ear = t.cars[0].t.position; foreach (var c in t.cars) if ((c.t.position - eye).sqrMagnitude < (ear - eye).sqrMagnitude) ear = c.t.position; if (t.stop != t.was) { if (t.stop >= 0) { t.chimed = t.letOut = false; } if (mine) Tell(t, true); t.was = t.stop; }
        if (t.stop >= 0 && close && !t.chimed && t.left < 4.6f) { t.chimed = true; foreach (var c in t.cars) { var q = c.t.TransformPoint(-1.4f, 2f, DoorZ[1]); if ((q - eye).sqrMagnitude < 26f * 26f) { Synth.Play(Sounds.chime, q, 0.5f, 1f, 3f, 40f); } } }
        Noise(t, ear, eye, mine);
        if (!mine) return; rid += Mathf.Abs(t.v) * dt;
        // the one the player stands in: carried along; at a platform with open doors he may step out, and nobody is caught between them
        var car = t.cars[rideCar]; Rides.Moved(car.t, t.open <= 0.02f); if (Rides.In != car.t) { ride = null; return; } Vector3 l = car.t.InverseTransformPoint(p.transform.position);
        int to = l.z > PITCH * 0.5f + 0.05f ? rideCar - 1 : l.z < -PITCH * 0.5f - 0.05f ? rideCar + 1 : rideCar; if (to != rideCar && to >= 0 && to < CARS) { rideCar = to; Rides.Adopt(p, t.cars[to].t, t.cars[to].Room); return; }   // he has walked on into the next car
        if (t.open > 0.3f && l.x < -CARW - 0.10f) { Rides.Leave(); ride = null; }
    }
    // a hum from the wheels and, while it speeds up or slows down, the whine of its motors
    static void Noise(Train t, Vector3 at, Vector3 eye, bool mine)
    {
        bool on = (at - eye).sqrMagnitude < 170f * 170f; if (!on) { if (t.hum && t.hum.isPlaying) { t.hum.Stop(); t.whine.Stop(); } return; }
        if (!t.hum) { var g = new GameObject("sound"); g.transform.SetParent(t.cars[0].t.parent, false); t.hum = Synth.Loop(g, Synth.City(), 0f, 9f, 190f); t.whine = Synth.Loop(g, Synth.Motor(), 0f, 7f, 120f); t.hum.dopplerLevel = t.whine.dopplerLevel = 0.3f; } else if (!t.hum.isPlaying) { t.hum.Play(); t.whine.Play(); }
        t.hum.transform.position = at; float v = Mathf.Abs(t.v); t.hum.volume = Mathf.Clamp01(0.05f + v / VMAX) * (mine ? 0.55f : 0.9f); t.hum.pitch = 0.75f + v * 0.045f; t.whine.pitch = 0.22f + v * 0.075f; t.whine.volume = v < 0.2f ? 0f : (mine ? 0.10f : 0.16f) * Mathf.Clamp01(v / 3f) * (v > VMAX - 0.3f ? 0.35f : 1f);
    }

    // ---------- the player gets on ----------
    static bool OnFoot(Player p) => !p.car && p.cc.enabled && !p.body.Dead && !p.body.Ragdolled;
    static void Enter(Player p, Vector3 me)
    {
        if (me.y < FLOOR - 1f || Rides.In || !OnFoot(p)) return; foreach (var t in trains)
        {
            if (t.stop < 0 || t.open < 0.05f) continue; for (int i = 0; i < CARS; i++)
            {
                var c = t.cars[i]; Vector3 l = c.t.InverseTransformPoint(me); if (Mathf.Abs(l.z) > CARL || l.y < -0.5f || l.y > 1.2f || Mathf.Abs(l.x) > CARW) { Squeeze(p, t, c, l); continue; }
                if (l.x > -INW + 0.06f || t.open < 0.5f) { ride = t; rideCar = i; paid = true; Rides.Adopt(p, c.t, c.Room); Tell(t, true); return; } Squeeze(p, t, c, l);
            }
        }
    }
    // whoever stands in a doorway when it closes is moved gently to the side he is nearer to
    static void Squeeze(Player p, Train t, Car c, Vector3 l)
    {
        if (t.left > 3.4f || l.x > -0.98f || l.x < -1.85f || l.y < -0.5f || l.y > 1.2f) return; bool at = false; foreach (float d in DoorZ) at |= Mathf.Abs(l.z - d) < DOORW + 0.3f; if (!at) return; bool inside = l.x > -CARW;
        if (t.open > 0.62f) { p.cc.Move(c.t.right * ((inside ? 1.8f : -1.8f) * Time.deltaTime)); return; } p.cc.enabled = false; l.x = inside ? -0.95f : -2.15f; p.transform.position = c.t.TransformPoint(l); p.cc.enabled = true;
    }

    // ---------- what the train says ----------
    static void Tell(Train t, bool aloud)
    {
        told = t; int next = Next(t); string say = t.stop >= 0 ? Stations[t.stop].name : "NEXT  " + Stations[next].name; if (aloud) { if (t.stop < 0) Hud.Toast("Next station: " + Stations[next].name + ". Doors open on the left"); else if (t.since < 3f) Hud.Toast(Stations[t.stop].name + " station"); else Hud.Toast("Loop Line via " + Stations[next].name); }
        foreach (var c in t.cars) if (!c.led) { var g = new GameObject("next"); g.transform.SetParent(c.near.transform, false); g.AddComponent<MeshFilter>(); c.led = g.AddComponent<MeshRenderer>(); c.led.sharedMaterial = Kit.Led; c.led.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        if (say != ledText || !ledMesh) { ledText = say; if (ledMesh) Object.Destroy(ledMesh); var m = new GameKit.MB(); foreach (float z in LedZ) foreach (float e in new[] { -1f, 1f }) CityArt.Write(m, say, CityArt.BLACK, new Vector3(0f, 2.105f, z + e * 0.033f), new Vector3(-e, 0f, 0f), new Vector3(0f, 0f, e), 0.075f, 0.96f, 0.94f); ledMesh = Kit.Plain(m, "metro next"); }
        foreach (var o in trains) foreach (var c in o.cars) if (c.led) { bool on = o == t; c.led.enabled = on; c.led.GetComponent<MeshFilter>().sharedMesh = on ? ledMesh : null; }
    }

    // ---------- the stations near the player: doors, gates, lifts, boards ----------
    static void Halls(Player p, Vector3 me, Vector3 eye, float dt)
    {
        here = Nearest(me); foreach (var st in Stations)
        {
            float x = st.at.x - eye.x, z = st.at.z - eye.z, al = x * st.along.x + z * st.along.z; al -= Mathf.Clamp(al, -PLAT + 10f, PLAT - 10f); float ac = x * st.outward.x + z * st.outward.z, d2 = al * al + ac * ac; bool show = d2 < (st.shown ? 128f * 128f : 120f * 120f); if (show != st.shown) { st.shown = show; st.near.SetActive(show); } if (!show && st != here) continue;
            foreach (var pf in st.sides)
            {
                if (pf.fed < Time.frameCount - 1) pf.open = 0f;
                if (pf.open != pf.drawnOpen) { pf.drawnOpen = pf.open; float o = Mathf.SmoothStep(0f, 1f, pf.open) * (DOORW - 0.05f), away = -pf.sx * Mathf.SmoothStep(0f, 1f, pf.open * 5f) * 0.038f; pf.leafA.localPosition = new Vector3(away, 0f, -o); pf.leafB.localPosition = new Vector3(away, 0f, o); bool shut = pf.open < 0.5f; if (shut != pf.closed) { pf.closed = shut; pf.blockers.SetActive(shut); } }
                bool stay = st == here && (me - pf.gate).sqrMagnitude < 1.1f && pf.gateOpen > 0.5f; if (stay) pf.gateTill = Mathf.Max(pf.gateTill, Time.time + 0.4f); float g = Mathf.MoveTowards(pf.gateOpen, Time.time < pf.gateTill ? 1f : 0f, dt / 0.35f);
                if (g != pf.gateOpen) { pf.gateOpen = g; float a = Mathf.SmoothStep(0f, 1f, g) * 82f; pf.flapA.localRotation = Quaternion.Euler(0f, a, 0f); pf.flapB.localRotation = Quaternion.Euler(0f, -a, 0f); bool bar = g < 0.5f; if (pf.bar.enabled != bar) pf.bar.enabled = bar; }
                float l = Mathf.MoveTowards(pf.liftOpen, Time.time < pf.liftTill ? 1f : 0f, dt / 1.1f); if (l != pf.liftOpen) { pf.liftOpen = l; float o = Mathf.SmoothStep(0f, 1f, l) * 0.60f; pf.liftA.localPosition = new Vector3(0f, 0f, -o); pf.liftB.localPosition = new Vector3(0f, 0f, o); }
            }
        }
        boardT -= dt; if (boardT <= 0f && here != null) { boardT = 1f; if ((here.at - eye).sqrMagnitude < 110f * 110f && eye.y > 7f) foreach (var pf in here.sides) Board(here, pf); }
        if (here == null || p.car) return;
        // in the paid area without having paid?
        Vector3 q = here.go.transform.InverseTransformPoint(me); float ax = Mathf.Abs(q.x); bool up = q.y > FLOOR - 0.6f && q.y < FLOOR + 3f && Mathf.Abs(q.z) < PLAT; if (up && ax > BACK + 0.15f && ax < OUT + 0.3f) landingAt = Time.time;
        if (me.y < 4f && ride == null) { if (paid && Fares.Inside) Fares.Void(); paid = false; } else if (up && ax < BACK - 0.35f && !paid && ride == null) { paid = true; if (Time.time - landingAt < 2.5f) { Hud.Toast("You went through without paying", Hud.Note.Bad); Crime.Report(Crime.Kind.Theft, me, p.body); } }
    }
    static string Mins(float s) => s < 1f ? "DOORS OPEN" : s < 25f ? "ARRIVING" : Mathf.Max(1, Mathf.RoundToInt(s / 60f)) + " MIN";
    static void Board(Station st, Platform pf)
    {
        int dir = pf.track == 0 ? 1 : -1; float a = Eta(st.id, dir, out float b); int next = ((st.id + dir) % Stations.Count + Stations.Count) % Stations.Count; string one = Towards(st.id, dir).ToUpperInvariant(), two = Mins(a) + "   THEN " + Mins(b), all = one + "|" + two; if (all == pf.timesText && pf.times) return; pf.timesText = all;
        var m = new GameKit.MB(); foreach (float z in BoardZ) foreach (float e in new[] { -1f, 1f }) { Vector3 right = new Vector3(-e, 0f, 0f), n = new Vector3(0f, 0f, e), at = new Vector3(pf.sx * BOARDX, FLOOR + 2.68f, z + e * 0.054f); CityArt.Write(m, one, CityArt.BLACK, at, right, n, 0.105f, 1.38f, 1.38f); CityArt.Write(m, two, CityArt.BLACK, at - Vector3.up * 0.19f, right, n, 0.105f, 1.38f, 1.38f); }
        if (pf.times) { var f = pf.times.GetComponent<MeshFilter>(); Object.Destroy(f.sharedMesh); f.sharedMesh = Kit.Plain(m, "train times"); } else pf.times = Kit.Emit(m, st.near.transform, "times", Kit.Led, null);
    }

    static Interact.Spot Offer(Player p)
    {
        if (p.car || here == null) return null; if (gateSpot == null)
        {
            gateSpot = new Interact.Spot { radius = 1.5f, text = () => spotOf == null ? "" : !spotUp ? "Tap out" : paid ? "Go through the gate" : "Tap in, from " + Purse.S(Fares.For(0f)), use = Tap }; liftSpot = new Interact.Spot { radius = 1.5f, text = () => !spotUp ? "Lift to the street" : paid ? "Lift to the platform" : "Lift to the platform, tap in from " + Purse.S(Fares.For(0f)), use = TakeLift };
        }
        Vector3 me = p.transform.position; if (ride != null) return null;
        if (Mathf.Abs(me.x - here.at.x) > 40f || Mathf.Abs(me.z - here.at.z) > 40f) return null; Interact.Spot best = null; float bd = 1.5f * 1.5f; foreach (var pf in here.sides)
        {
            float d = (pf.gate - me).sqrMagnitude; if (d < bd && pf.gateOpen < 0.5f) { bd = d; best = gateSpot; spotOf = pf; spotUp = Mathf.Abs(here.go.transform.InverseTransformPoint(me).x) > BACK + 0.05f; gateSpot.at = pf.gate; }
            d = (pf.liftDown - me).sqrMagnitude; if (d < bd) { bd = d; best = liftSpot; spotOf = pf; spotUp = true; liftSpot.at = pf.liftDown; } d = (pf.liftUp - me).sqrMagnitude; if (d < bd) { bd = d; best = liftSpot; spotOf = pf; spotUp = false; liftSpot.at = pf.liftUp; }
        }
        if (best == null) foreach (var pf in here.sides) { float d = (pf.foot - me).sqrMagnitude; if (d < 9f) { if (infoSpot == null) infoSpot = new Interact.Spot { radius = 3f, text = () => here == null ? "" : here.name + " MRT: trains, stops and fares", use = q => Transit.Show(Transit.Of(here)) }; infoSpot.at = pf.foot; return infoSpot; } }
        return best;
    }
    // the card at the gate: on the way in it must hold the lowest fare, on the way out the ride is charged by its length (Fares: the card fares of Singapore)
    static bool Fare() { if (paid) return true; if (!Fares.TapIn(LINE, true)) return false; rid = 0f; paid = true; return true; }
    static void Out_() { if (paid && Fares.Inside) Fares.TapOut(rid); rid = 0f; }
    static void Tap(Player p) { var pf = spotOf; if (pf == null || spotUp && !Fare()) return; if (!spotUp) { Out_(); paid = false; } pf.gateTill = Time.time + 4f; Synth.At(Synth.Tinkle(), pf.gate + Vector3.up, 0.5f, 0.45f, 2f, 25f); }
    static void TakeLift(Player p)
    {
        var pf = spotOf; bool up = spotUp; if (pf == null || up && !Fare()) return; if (!up) { Out_(); paid = false; } Synth.At(Synth.Tinkle(), p.transform.position + Vector3.up, 0.4f, 0.4f, 2f, 25f); Hud.Fade(() => { var q = Player.I; if (!q || q.car || q.body.Dead) return; Vector3 o = pf.st.outward * pf.sx; q.MoveTo((up ? pf.liftUp : pf.liftDown) + Vector3.up * 0.05f, Quaternion.LookRotation(up ? -o : pf.st.along).eulerAngles.y); });
    }
    // ---------- nobody walks on the tracks ----------
    // the point of the line nearest to p, and how far outward of the middle of the deck it lies
    static void Beside(Vector3 p, out float s, out float x)
    {
        float h = (hi - lo) * 0.5f, best = float.MaxValue; s = x = 0f; for (int k = 0; k < 4; k++)
        {
            Vector3 d = k == 0 ? Vector3.right : k == 1 ? Vector3.forward : k == 2 ? Vector3.left : Vector3.back, o = new Vector3(d.z, 0f, -d.x); float a = p.x * d.x + p.z * d.z, b = p.x * o.x + p.z * o.z, sx, st;
            if (Mathf.Abs(a) <= straight * 0.5f) { sx = b - h; st = k * side + a + straight * 0.5f; } else if (a > 0f && b > h - RC) { float u = a - straight * 0.5f, w = b - (h - RC); sx = Mathf.Sqrt(u * u + w * w) - RC; st = CornerFrom(k) + Mathf.Atan2(u, w) * RC; } else continue; if (Mathf.Abs(sx) < best) { best = Mathf.Abs(sx); x = sx; s = st; }
        }
    }
    static void Guard(Player p, Vector3 me, float dt)
    {
        guardT -= dt; if (guardT > 0f) return; guardT = 0.2f; if (me.y < DECK - 0.4f || me.y > DECK + 4.4f || Rides.In || p.car || p.body.Dead || here == null || Hud.Fading) { trackT = 0f; return; }
        Beside(me, out _, out float x); Vector3 q = here.go.transform.InverseTransformPoint(me); bool hall = Mathf.Abs(q.z) < PLAT + 0.2f && Mathf.Abs(q.x) > EDGE - 0.4f; if (hall || x < -HALFW - 1.3f || x > HALFW + 1.0f) { trackT = 0f; return; }
        trackT += 0.2f; if (trackT < 0.5f) return; trackT = -3f; BringBack(here);
    }
    static void BringBack(Station st) => Hud.Fade(() => { var u = Player.I; if (!u || u.car || u.body.Dead) return; var pf = st.sides[1]; paid = true; u.MoveTo(pf.top + Vector3.up * 0.05f, Quaternion.LookRotation(-st.outward * pf.sx).eulerAngles.y); Hud.Toast("Keep off the tracks. Staff have brought you back to the platform", Hud.Note.Bad); });

    // ---------- the others ----------
    const float GONE = 150f;
    static void Crowd(Player p, Vector3 me)
    {
        bool about = here != null && (me - here.at).sqrMagnitude < 105f * 105f; for (int i = leaving.Count - 1; i >= 0; i--) if (!leaving[i] || leaving[i].Dead) leaving.RemoveAt(i);
        for (int i = waiting.Count - 1; i >= 0; i--) { var w = waiting[i]; if (!w.h || w.h.Dead) { waiting.RemoveAt(i); continue; } if ((w.h.transform.position - me).sqrMagnitude > GONE * GONE) { waiting.RemoveAt(i); Peds.Drop(w.h); return; } }
        if (Crime.Stars >= 3 && about && me.y > 8f) for (int i = waiting.Count - 1; i >= 0; i--) { var w = waiting[i]; waiting.RemoveAt(i); Off(w.h, w.pf, 3.6f); }   // they do not stay beside somebody the police shoot at
        foreach (var t in trains)
        {
            for (int i = t.riders.Count - 1; i >= 0; i--) if (!t.riders[i].h) t.riders.RemoveAt(i); float d2 = float.MaxValue; int by = 0; for (int n = 0; n < CARS; n++) { float e = (t.cars[n].t.position - me).sqrMagnitude; if (e < d2) { d2 = e; by = n; } } bool mine = t == ride; if (d2 > 110f * 110f && !mine) { if (t.riders.Count > 0) { Peds.Drop(t.riders[0].h); t.riders.RemoveAt(0); return; } continue; }
            if (d2 < 80f * 80f && t.riders.Count < (mine ? 9 : 5) && Budget.Free && Peds.Afoot < Peds.Target + 24 && !Traffic.Rush && (t.stop < 0 || mine)) { int c = mine ? rideCar : by; if (t.riders.Count >= 3) c = Mathf.Clamp(c + Random.Range(-1, 2), 0, CARS - 1); var h = Human.Create(t.cars[c].t, t.cars[c].t.position, Human.RandomLook(), "Passenger"); Peds.Watch(h); if (!Sit(t, c, h, Vector3.zero)) Peds.Drop(h); return; }
            if (t.stop < 0 || t.open < 0.9f || !about || Stations[t.stop] != here) continue; var pf = here.sides[t.track];
            if (!t.letOut) { t.letOut = true; int n = Random.Range(0, 3); foreach (var r in t.riders) if (n > 0 && !r.h.Dead && !r.up) { n--; Alight(t, r, pf); } }
            if (t.since > 5f && t.left > 9f) foreach (var w in waiting) if (w.pf == pf && !w.walking && !w.h.Ragdolled) { w.walking = true; GetOn(t, w); break; }
        }
        if (!about || Traffic.Rush || !Budget.Free || waiting.Count >= 5 || Peds.Afoot > Peds.Target + 22 || Crime.Stars >= 3 || Random.value > 0.2f) return;
        // somebody comes to wait: out of the lift if the player can see it
        var side = here.sides[Random.Range(0, 2)]; int k = 0; foreach (var w in waiting) if (w.pf == side) k++; if (k >= 3) return; float dz = DoorZ[Random.Range(0, DoorZ.Length)] + (Random.value < 0.5f ? -1.15f : 1.15f); Vector3 spot = here.Point(side.sx * (EDGE + Random.Range(0.95f, 1.35f)), FLOOR, dz + (Mathf.Clamp(Mathf.RoundToInt(Vector3.Dot(me - here.at, here.along) / PITCH + (CARS - 1) * 0.5f) + Random.Range(-1, 2), 0, CARS - 1) - (CARS - 1) * 0.5f) * PITCH); foreach (var w in waiting) if ((w.spot - spot).sqrMagnitude < 0.8f) return; if ((spot - me).sqrMagnitude < 4f) return;
        bool seen = me.y > 7f && Traffic.InView(spot, (spot - me).magnitude, 90f); if (seen && side.liftOpen > 0f) return; Vector3 from = seen ? side.liftUp + here.outward * (side.sx * 1.7f) : spot; var man = Human.Create(Peds.Root, from, Human.RandomLook(), "Passenger"); Peds.Watch(man); var q = new Waiting { h = man, pf = side, spot = spot }; waiting.Add(q); Vector3 look = -here.outward * side.sx; man.transform.rotation = Quaternion.LookRotation(look);
        if (seen) { side.liftTill = Time.time + 4.5f; q.walking = true; Errand.Go(man, side.liftUp, () => Errand.Go(man, spot, () => { q.walking = false; if (man) man.transform.rotation = Quaternion.LookRotation(look); }, 1.3f, FLOOR), 1.0f, FLOOR); }
    }
    // to the lift and away
    static void Off(Human h, Platform pf, float speed = 1.35f)
    {
        if (!h || h.Dead) return; h.transform.SetParent(Peds.Root, true); leaving.Add(h); Errand.Go(h, pf.liftUp, () => { pf.liftTill = Mathf.Max(pf.liftTill, Time.time + 2.6f); if (h) Errand.Go(h, pf.liftUp + pf.st.outward * (pf.sx * 1.8f), () => { if (!h) return; leaving.Remove(h); Peds.Forget(h); Object.Destroy(h.gameObject, 2.5f); }, 1f, FLOOR); }, speed, FLOOR);
    }
    static bool Taken(Train t, int car, int seat) { foreach (var r in t.riders) if (r.car == car && r.seat == seat) return true; return false; }
    static bool Sit(Train t, int car, Human h, Vector3 near)
    {
        var seats = t.cars[car].kind.seats; int best = -1; float bd = float.MaxValue; bool any = near == Vector3.zero; for (int i = 0; i < seats.Count; i++) { if (Taken(t, car, i)) continue; float d = any ? Random.value : (seats[i].at - near).sqrMagnitude + Random.value * 3f; if (d < bd) { bd = d; best = i; } } if (best < 0) return false;
        var s = seats[best]; h.transform.SetParent(t.cars[car].t, false); h.transform.localPosition = s.at; h.transform.localRotation = Quaternion.Euler(0f, s.yaw, 0f); h.Velocity = Vector3.zero; h.SeatDrop = 0.44f; h.Seated = true; t.riders.Add(new Rider { h = h, car = car, seat = best }); return true;
    }
    static float DoorNear(float z) { float b = DoorZ[0]; foreach (float d in DoorZ) if (Mathf.Abs(d - z) < Mathf.Abs(b - z)) b = d; return b; }
    static void GetOn(Train t, Waiting w)
    {
        int car = 0; float bd = float.MaxValue; for (int i = 0; i < CARS; i++) { float d = Mathf.Abs(t.cars[i].t.InverseTransformPoint(w.h.transform.position).z); if (d < bd) { bd = d; car = i; } } var c = t.cars[car]; float dz = DoorNear(c.t.InverseTransformPoint(w.h.transform.position).z); var h = w.h;
        Errand.Go(h, c.t.TransformPoint(-1.95f, 0f, dz), () =>
        {
            if (!h) return; if (t.stop < 0 || t.open < 0.95f || t.left < 4f) { w.walking = false; return; } waiting.Remove(w); h.transform.SetParent(c.t, true);
            Errand.Go(h, new Vector3(-0.2f, 0f, dz), () => { if (!h) return; Vector3 to = new Vector3(0f, 0f, dz + (dz > 0f ? -2.2f : 2.2f)); Errand.Go(h, to, () => { if (h && !Sit(t, car, h, to)) Peds.Drop(h); }, 1.2f, null, c.t); }, 1.2f, null, c.t);
        }, 1.3f, FLOOR);
    }
    static void Alight(Train t, Rider r, Platform pf)
    {
        var h = r.h; var c = t.cars[r.car]; var at = c.kind.seats[r.seat].at; float dz = DoorNear(at.z); r.up = true; h.Seated = false; h.transform.localPosition = new Vector3(Mathf.Sign(at.x) * 0.45f, 0f, at.z); h.transform.localRotation = Quaternion.Euler(0f, dz > at.z ? 0f : 180f, 0f);
        Errand.Go(h, new Vector3(-0.2f, 0f, dz), () => { if (!h) return; t.riders.Remove(r); if (t.stop < 0 || t.open < 0.9f || t.left < 3.5f) { if (!Sit(t, r.car, h, at)) Peds.Drop(h); return; } Errand.Go(h, new Vector3(-1.95f, 0f, dz), () => Off(h, pf), 1.3f, null, c.t); }, 1.2f, null, c.t);
    }
}
