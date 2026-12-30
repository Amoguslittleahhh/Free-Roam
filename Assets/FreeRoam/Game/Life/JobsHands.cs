using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

// Work with tools: the sponge, the spade, the spanner, the torch.

// One small task for one hand, read off a gauge. Keep: hold E and let go so that the needle stays in the green for a while. Fill: hold E once and let go in the green. Hit: press E as the needle passes the green, several times. Pump: A and D in turn.
public class Handwork
{
    public enum Kind { Keep, Fill, Hit, Pump } readonly Kind kind; readonly float width; readonly string name; readonly int times; float v, t, vel, held, mid; int hits, side; bool started; public int Slips { get; private set; } public float Quality => Mathf.Clamp01(1f - Slips * 0.22f); public float Done { get; private set; }
    public Handwork(Kind k, string label, int level, int n = 3) { kind = k; name = label; width = 0.26f - 0.018f * level; times = n; mid = k == Kind.Fill ? Random.Range(0.60f, 0.80f) : Random.Range(0.42f, 0.62f); t = Random.value * 6f; Keys(); }
    public void Keys() { switch (kind) { case Kind.Keep: JobPanel.Keys("Hold E", "More. Let go: less"); break; case Kind.Fill: JobPanel.Keys("Hold E", "Let go in the green"); break; case Kind.Hit: JobPanel.Keys("E", "Now, when it stands in the green"); break; default: JobPanel.Keys("A+D", "One after the other"); break; } }
    // true when it is finished; slipped: something went wrong in this very frame
    public bool Tick(float dt, out bool slipped)
    {
        slipped = false; float lo = mid - width * 0.5f, hi = mid + width * 0.5f; switch (kind)
        {
            case Kind.Keep: vel += ((JobKeys.Held(Key.E) ? 1.5f : -1.25f) - vel * 1.6f) * dt; v = Mathf.Clamp01(v + vel * dt); if (v <= 0f || v >= 1f) vel = 0f; if (v > lo && v < hi) { held += dt; started = true; } else if (v > hi + 0.16f && started) { started = false; Slips++; slipped = true; } Done = held / 2.6f; JobPanel.Gauge(v, lo, hi, name + " " + Mathf.RoundToInt(Mathf.Clamp01(Done) * 100f) + "%"); return held > 2.6f;
            case Kind.Fill: JobPanel.Gauge(v, lo, hi, name); if (JobKeys.Held(Key.E)) { started = true; v += dt * 0.40f; if (v > 1f) { v = 0f; started = false; Slips += 2; slipped = true; } return false; } if (!started) return false; if (v < lo - 0.02f) { started = false; return false; } if (v > hi) { Slips++; slipped = true; } Done = 1f; return true;
            case Kind.Hit: t += dt * (2.3f + 0.35f * hits); v = 0.5f + 0.5f * Mathf.Sin(t); JobPanel.Gauge(v, lo, hi, name + " " + hits + "/" + times); if (!JobKeys.Down(Key.E)) return false; if (v > lo && v < hi) { hits++; Done = hits / (float)times; mid = Random.Range(0.3f, 0.7f); struck = true; } else { Slips++; slipped = true; } return hits >= times;
            default: int s = JobKeys.Down(Key.A) ? -1 : JobKeys.Down(Key.D) ? 1 : 0; if (s != 0 && s != side) { side = s; v += 0.075f; struck = true; } v = Mathf.Max(0f, v - dt * 0.10f); Done = v; JobPanel.Gauge(v, 0f, 0f, name); return v >= 1f;
        }
    }
    bool struck; public bool Struck { get { bool s = struck; struck = false; return s; } }   // a blow has landed: for the sound of it
}

// Cars come covered in dust and mud. Round the car with the hose: hold E at a dirty patch until the foam has loosened it and the water has taken it away.
public class WashJob : Job
{
    class Patch { public Transform mud, foam; public Vector3 at, n; public float p; public Vector2 size; } readonly List<Patch> patches = new List<Patch>(); Place shop; Vehicle car; Vector3 spot; float yaw; Interact.Spot use; Patch near; int cars; float clock, par, pay, tips, time, sndT; bool begun, busy; Transform bucket; string owner; Interact.Spot start;
    public override bool Begin(Player p)
    {
        if (Weather.Rain > 0.25f) { Hud.Toast("Nobody has their car washed in the rain. Come back when it is dry", Hud.Note.Info); return false; } shop = Jobs.Nearest(Jobs.Me(p), PlaceKind.Workshop); if (shop == null || !Room(shop, out spot, out yaw)) { Hud.Toast("The forecourt is full just now", Hud.Note.Bad); return false; }
        start = Use(spot - shop.outward * 1.2f, 3.6f, "Start washing cars", Go); Jobs.Guide(spot); return true;
    }
    static bool Room(Place q, out Vector3 at, out float yaw)
    {
        Vector3 side = Vector3.Cross(Vector3.up, q.outward); yaw = Quaternion.LookRotation(side).eulerAngles.y; at = q.counter; foreach (float s in new[] { 4f, -4f, 0f, 7f, -7f }) foreach (float o in new[] { 0.6f, 2.2f, -1f }) { Vector3 v = q.counter + side * s + q.outward * o; v.y = City.KERB + 0.05f; if (City.InsideBuilding(v, 1f) || Physics.CheckBox(v + Vector3.up * 1.1f, new Vector3(1.9f, 0.8f, 3.4f), Quaternion.Euler(0f, yaw, 0f), 1 << 0, QueryTriggerInteraction.Ignore)) continue; bool free = true; foreach (var c in Vehicle.All) if (c && (c.transform.position - v).sqrMagnitude < 36f) free = false; if (free) { at = v; return true; } } return false;
    }
    void Go(Player p)
    {
        if (begun) return; begun = true; Drop(start); Jobs.Guide(null); if (p.arms.Cur != null && !p.arms.Cur.d.melee) p.Equip(0); JobPanel.Open("Car wash, " + shop.name); JobPanel.Keys("Hold E", "Wash the patch in front of you", "F", "Hands off: it is not your car"); bucket = Bucket(spot - shop.outward * 2.1f); use = Use(Vector3.zero, 2.4f, () => near != null && near.p < 1f ? "Hold: foam it" : "Hold: rinse it", _ => { }, () => near != null); Next();
    }
    static readonly Vehicle.Type[] sorts = { Vehicle.Type.Hatch, Vehicle.Type.Sedan, Vehicle.Type.SUV, Vehicle.Type.Van, Vehicle.Type.Sports, Vehicle.Type.Taxi };
    void Next()
    {
        Clean(); var t = sorts[Random.Range(0, kind.Level >= 2 ? 6 : 4)]; car = Vehicle.Create(Traffic.Root, t, spot, yaw); car.Keep = true; car.Park(); owner = Jobs.Name(); clock = 0f; int n = 7 + Mathf.Min(3, kind.Level); par = 24f + n * 6.5f; pay = t == Vehicle.Type.Van || t == Vehicle.Type.SUV ? 15f : t == Vehicle.Type.Sports ? 18f : 12f; made = false;
    }
    bool made;
    // the dirt sits where a ray from outside meets the body
    void Soil()
    {
        made = true; var S = car.S; int n = 7 + Mathf.Min(3, kind.Level); for (int i = 0; i < 40 && patches.Count < n; i++)
        {
            float z = Random.Range(-0.42f, 0.42f) * S.L, h = Random.Range(0.42f, Mathf.Min(1.0f, S.H - 0.45f)); int side = i % 4; Vector3 from = side < 2 ? new Vector3((side == 0 ? 1f : -1f) * 4f, h, z) : side == 2 ? new Vector3(Random.Range(-0.3f, 0.3f) * S.W, 4f, z) : new Vector3(Random.Range(-0.35f, 0.35f) * S.W, h, (i % 8 < 4 ? 1f : -1f) * (S.L * 0.5f + 3f)), to = side < 2 ? new Vector3(0f, h, z) : side == 2 ? new Vector3(from.x, 0f, z) : new Vector3(from.x, h, 0f); Vector3 a = car.transform.TransformPoint(from), d = car.transform.TransformPoint(to) - a;
            bool any = false; RaycastHit best = default; foreach (var h2 in Physics.RaycastAll(a, d.normalized, d.magnitude, ~0, QueryTriggerInteraction.Ignore)) if (Vehicle.Of(h2.collider) == car && (!any || h2.distance < best.distance)) { any = true; best = h2; } if (!any) continue; bool close = false; foreach (var q in patches) close |= (q.at - best.point).sqrMagnitude < 0.45f; if (close) continue;
            var size = new Vector2(Random.Range(0.55f, 0.95f), Random.Range(0.40f, 0.65f)); var pt = new Patch { at = best.point, n = best.normal, size = size, mud = Shape.Decal(car.transform, best.point, best.normal, size, Shape.Stain(new Color(0.33f, 0.24f, 0.15f, 0.92f), 0.08f)) }; pt.mud.Rotate(0f, 0f, Random.Range(0f, 360f), Space.Self); int k = i; pt.foam = Shape.Part(car.transform, "foam", new Color(0.94f, 0.96f, 0.97f), 0.55f, 0f, m => { var r = new System.Random(k); for (int j = 0; j < 22; j++) { float x = (float)r.NextDouble() - 0.5f, y = (float)r.NextDouble() - 0.5f, s = 0.035f + 0.06f * (float)r.NextDouble(); if (x * x + y * y > 0.25f) continue; m.Sphere(new Vector3(x * size.x, y * size.y, -s * 0.25f), new Vector3(s, s, s * 0.6f), 8); } }, false); pt.foam.SetPositionAndRotation(best.point, Quaternion.LookRotation(-best.normal, Mathf.Abs(best.normal.y) > 0.9f ? car.transform.forward : Vector3.up)); pt.foam.localScale = Vector3.zero; patches.Add(pt);
        }
    }
    public override void Tick(Player p, float dt)
    {
        if (!begun) { if ((spot - Jobs.Me(p)).sqrMagnitude > 420f * 420f) Jobs.Stop("The forecourt has found somebody else"); return; } if (busy) return; if (!car || car.Wrecked) { Jobs.Blame(kind, 2); Jobs.Stop("The customer's car is damaged. They send you home without pay"); return; } if (!made) { Soil(); return; }
        if (p.car == car) { p.ExitCar(); Hud.Toast("\"Eh! That is my car!\"", Hud.Note.Bad); tips -= 1f; } float away = (p.transform.position - spot).magnitude; if (away > 45f) { Finish(p, "You walked away from the hose"); return; }
        clock += dt; time += dt; int left = 0; near = null; float bd = 2.5f * 2.5f; Vector3 me = p.transform.position; foreach (var q in patches) { if (q.p >= 2f) continue; left++; Vector3 a = q.mud.position; a.y = me.y; float d = (a - me).sqrMagnitude; if (d < bd) { bd = d; near = q; } } if (near != null) use.at = me;
        JobPanel.Head(Jobs.Clock(Mathf.Max(0f, par - clock)) + "   car " + (cars + 1) + " of 3"); if (left == 0) { Ready(p); return; }
        bool wash = near != null && JobKeys.Held(Key.E); if (wash)
        {
            near.p = Mathf.Min(2f, near.p + dt * (0.85f + 0.06f * kind.Level)); float f = Mathf.Clamp01(near.p), r = Mathf.Clamp01(near.p - 1f); near.mud.localScale = new Vector3(near.size.x, near.size.y, 1f) * (1f - 0.55f * f) * (1f - r); near.mud.gameObject.SetActive(r < 0.98f); near.foam.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, f) * (1f - r); Vector3 hand = p.body.hdR ? p.body.hdR.position : p.body.Center; RainFall.Jet(hand, near.mud.position, 4); Vector3 to = near.mud.position - me; to.y = 0f; if (to.sqrMagnitude > 0.05f) p.transform.rotation = Quaternion.Slerp(p.transform.rotation, Quaternion.LookRotation(to), dt * 7f);
            if (Time.time > sndT) { sndT = Time.time + 0.32f; Synth.Play(Sounds.splash, near.mud.position, 0.30f, Random.Range(1.1f, 1.35f), 2f, 30f); }
        }
        JobPanel.Say(owner + "'s " + car.Title, near == null ? left + (left == 1 ? " dirty patch" : " dirty patches") + " left. Walk round the car" : near.p < 1f ? "Foam on" : "Rinse"); JobPanel.Gauge(near != null ? near.p * 0.5f : 1f - left / (float)Mathf.Max(1, patches.Count), 0f, 0f, near != null ? "This patch" : "The whole car");
        if (Weather.Rain > 0.35f) Finish(p, "The rain does the rest. No more customers today"); else if (clock > par * 2.4f) Finish(p, owner + " had to go. The car drives off half washed");
    }
    void Ready(Player p)
    {
        float k = Mathf.Clamp01(1f - clock / par); earned += pay; tips += pay * 0.35f * Mathf.Clamp01(k * 1.8f); cars++; Hud.Talk(null, owner, k > 0.35f ? "Like new, and so quick!" : k > 0f ? "Lovely. Thank you." : "Clean at last. I nearly missed my appointment."); if (cars >= 3) { Finish(p, null); return; } busy = true; Hud.Fade(() => { busy = false; if (Jobs.Now == this) Next(); }, 0.4f);
    }
    float earned;
    void Finish(Player p, string why) { float how = cars >= 3 ? Mathf.Clamp01(0.45f + tips / Mathf.Max(1f, earned) * 1.6f) : cars / 3f * 0.6f; Jobs.Slip(kind, how, why, (cars + (cars == 1 ? " car" : " cars"), earned), ("Tips", tips)); Jobs.Stop(); }
    public override string Goal(Player p) => !begun ? "Go to the forecourt of " + shop.name + ", " + Nav.Street(shop.counter) : null;
    void Clean() { foreach (var q in patches) { if (q.mud) UnityEngine.Object.Destroy(q.mud.gameObject); if (q.foam) UnityEngine.Object.Destroy(q.foam.gameObject); } patches.Clear(); near = null; if (car) { if (Hud.LastCar == car) Hud.LastCar = null; UnityEngine.Object.Destroy(car.gameObject); } car = null; }
    public override void End(bool well) { Clean(); if (bucket) UnityEngine.Object.Destroy(bucket.gameObject); }
    static Transform Bucket(Vector3 at) { var t = Shape.Root("bucket", at, 20f); Shape.Part(t, "bucket", new Color(0.12f, 0.36f, 0.62f), 0.45f, 0f, m => { m.Cylinder(new Vector3(0f, 0.01f, 0f), new Vector3(0f, 0.27f, 0f), 0.115f, 0.15f, 20, false); m.Cylinder(new Vector3(0f, 0.262f, 0f), new Vector3(0f, 0.278f, 0f), 0.158f, 0.158f, 20, false); }); Shape.Part(t, "foam", new Color(0.94f, 0.96f, 0.97f), 0.5f, 0f, m => { for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = 0.03f * Mathf.Sqrt(i) + 0.01f; m.Sphere(new Vector3(Mathf.Cos(a) * r * 1.2f, 0.25f + (i % 3) * 0.012f, Mathf.Sin(a) * r * 1.2f), Vector3.one * 0.05f, 8); } }); Shape.Part(t, "handle", new Color(0.6f, 0.6f, 0.62f), 0.7f, 0.9f, m => { for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 10f, b = (i + 1) * Mathf.PI / 10f; Shape.Tube(m, new Vector3(Mathf.Cos(a) * 0.155f, 0.26f - Mathf.Sin(a) * 0.05f, Mathf.Sin(a) * 0.15f), new Vector3(Mathf.Cos(b) * 0.155f, 0.26f - Mathf.Sin(b) * 0.05f, Mathf.Sin(b) * 0.15f), 0.004f, 5); } }); return t; }
}

// The green strip between kerb and cycle path wants shrubs. Three strokes with the spade, the plant in, and as much water as it can take. When it rains the sky waters them.
public class GardenJob : Job
{
    class Bed { public Vector3 at; public Transform t, hole, plant, wet; public bool done; } readonly List<Bed> beds = new List<Bed>(); Bed cur; Handwork hand; int step; float clock, par, quality, wait, strain; Interact.Spot use; int planted, round; public override bool Holds => hand != null;
    public override bool Begin(Player p) => Next(p);
    bool Next(Player p)
    {
        Sweep(); Vector3 me = Jobs.Me(p); var here = City.BlockNear(me); for (int tries = 0; tries < 200 && beds.Count < 4; tries++)
        {
            int i = Mathf.Clamp(here.i + (tries < 90 ? 0 : Random.Range(-1, 2)), 0, City.N - 1), j = Mathf.Clamp(here.j + (tries < 90 ? 0 : Random.Range(-1, 2)), 0, City.N - 1); var b = City.Blocks[i, j]; if (b.kind == City.Kind.Camp) continue; Vector3 at = City.SidewalkEdge(b, Random.Range(0, 4), Random.Range(10f, City.BLOCK - 10f), 1.15f); at.y = City.KERB; if (Physics.CheckCapsule(at + Vector3.up * 0.35f, at + Vector3.up * 1.6f, 0.55f, 1 << 0, QueryTriggerInteraction.Ignore)) continue; bool close = false; foreach (var o in beds) close |= (o.at - at).sqrMagnitude < 49f; foreach (var q in City.BusStops) close |= (q.at - at).sqrMagnitude < 60f; if (!close) beds.Add(new Bed { at = at });
        }
        if (beds.Count < 3) { Hud.Toast("Everything is planted here already. Try another street", Hud.Note.Bad); return false; } foreach (var b in beds) { b.t = Shape.Root("bed", b.at, Random.Range(0f, 360f)); Flag(b.t); } clock = quality = 0f; planted = 0; par = 30f + beds.Count * 26f; Point(p); return true;
    }
    static void Flag(Transform t) { Shape.Part(t, "stake", new Color(0.72f, 0.58f, 0.38f), 0.2f, 0f, m => Shape.Tube(m, Vector3.zero, new Vector3(0f, 0.62f, 0f), 0.009f, 6)); Shape.Part(t, "ribbon", new Color(0.95f, 0.42f, 0.10f), 0.2f, 0f, m => { Shape.Rounded(m, new Vector3(0.062f, 0.565f, 0f), new Vector3(0.12f, 0.075f, 0.004f), 0.0015f); }); }
    void Point(Player p) { cur = null; float bd = float.MaxValue; foreach (var b in beds) { if (b.done) continue; float d = (b.at - Jobs.Me(p)).sqrMagnitude; if (d < bd) { bd = d; cur = b; } } Drop(use); use = null; if (cur == null) return; var c = cur; use = Use(c.at, 2f, "Dig here", q => Dig(q, c)); Jobs.Guide(c.at); }
    void Dig(Player p, Bed b)
    {
        if (hand != null) return; cur = b; if (p.arms.Cur != null && !p.arms.Cur.d.melee) p.Equip(0); Drop(use); use = null; Jobs.Guide(null); Vector3 to = b.at - p.transform.position; to.y = 0f; if (to.magnitude < 0.55f) p.MoveTo(b.at - (to.sqrMagnitude > 0.01f ? to.normalized : Vector3.forward) * 0.75f, Quaternion.LookRotation(to.sqrMagnitude > 0.01f ? to : Vector3.forward).eulerAngles.y); else p.transform.rotation = Quaternion.LookRotation(to); step = 0; hand = new Handwork(Handwork.Kind.Hit, "Spade", kind.Level); JobPanel.Open(kind.name); hand.Keys(); JobPanel.Say("Dig the hole", "Three good strokes. The marker shows when to push"); foreach (Transform c in b.t) UnityEngine.Object.Destroy(c.gameObject); b.hole = Shape.Decal(b.t, b.at, Vector3.up, Vector2.one * 0.12f, Shape.Stain(new Color(0.12f, 0.075f, 0.045f, 0.97f), 0.05f));
    }
    public override void Tick(Player p, float dt)
    {
        clock += dt; if (wait > 0f) { wait -= dt; if (wait <= 0f && !Next(p)) Jobs.Stop("The strip is full. The lorry drives back", true); return; } if (hand == null) { if (clock > par * 3f) { Jobs.Blame(kind); Jobs.Stop("The plants have dried out on the lorry"); } return; }
        if (JobKeys.Down(Key.Backspace)) { hand = null; JobPanel.Close(); Point(p); return; } strain = Weather.Heat; JobPanel.Head("Shrub " + (planted + 1) + " of " + beds.Count); bool end = hand.Tick(dt, out bool slip); if (hand.Struck) { Synth.Play(Sounds.stepGrass, cur.at, 0.7f, 0.7f); p.body.PunchAnim(); if (cur.hole) cur.hole.localScale = Vector3.one * Mathf.Lerp(0.15f, 0.72f, hand.Done); if (strain > 0.3f) p.Stamina = Mathf.Max(0f, p.Stamina - 0.06f * strain); } if (slip) { Ui.SndDeny(); JobPanel.Say(step == 0 ? "A root. Again" : "Too much: the soil swims", ""); } if (!end) return;
        quality += hand.Quality; if (step == 0)
        {
            cur.plant = Shrub(cur.t, cur.at, planted + round * 4); Trade.Cloth(0.6f); if (Weather.Rain > 0.25f) { quality += 1f; Done(p, "The rain waters it for you"); return; } step = 1; hand = new Handwork(Handwork.Kind.Fill, "Water", kind.Level); JobPanel.Say("Water it", "Not too little, not too much"); cur.wet = Shape.Decal(cur.t, cur.at + Vector3.up * 0.004f, Vector3.up, Vector2.one * 1.0f, Shape.Stain(new Color(0.09f, 0.06f, 0.04f, 0.75f), 0.6f)); Synth.Play(Sounds.splash, cur.at, 0.5f, 0.8f, 2f, 30f); return;
        }
        Done(p, null);
    }
    void Done(Player p, string say)
    {
        cur.done = true; planted++; hand = null; JobPanel.Close(); Ui.SndOk(); if (say != null) Hud.Toast(say, Hud.Note.Good); if (planted < beds.Count) { Point(p); return; }
        float q = quality / (planted * 2f), k = Mathf.Clamp01(1f - clock / par); Jobs.Slip(kind, 0.25f + 0.5f * q + 0.25f * k, q > 0.92f ? "The council sends somebody to take a photograph" : null, (planted + " shrubs planted", planted * 4.6f), ("Good work", 9f * Mathf.Clamp01((q - 0.4f) / 0.6f)), ("Finished early", 7f * k), ("Heat allowance", 5f * strain), ("Rain allowance", Weather.Rain > 0.25f ? 5f : 0f)); round++; wait = 6f; old.AddRange(beds); beds.Clear(); while (old.Count > 12) { if (old[0].t) UnityEngine.Object.Destroy(old[0].t.gameObject); old.RemoveAt(0); }
    }
    readonly List<Bed> old = new List<Bed>();
    void Sweep() { foreach (var b in beds) if (!b.done && b.t) UnityEngine.Object.Destroy(b.t.gameObject); beds.Clear(); Drop(use); use = null; }
    public override string Goal(Player p) => wait > 0f ? "The next strip is on its way" : hand != null ? null : cur == null ? null : "Plant the shrubs along the road: " + planted + " of " + beds.Count + ", " + Nav.Street(cur.at) + ". " + (clock < par ? Jobs.Clock(par - clock) : "Overtime");
    public override void End(bool well) { hand = null; Sweep(); foreach (var b in old) if (b.t) UnityEngine.Object.Destroy(b.t.gameObject, 60f); }
    // an ixora: a dome of folded leaves on short stems, with heads of small flowers
    static readonly Color[] blooms = { new Color(0.86f, 0.16f, 0.12f), new Color(0.95f, 0.50f, 0.14f), new Color(0.88f, 0.24f, 0.52f), new Color(0.93f, 0.90f, 0.82f) };
    static Transform Shrub(Transform parent, Vector3 at, int seed)
    {
        var t = new GameObject("shrub").transform; t.SetParent(parent, false); t.position = at; var r = new System.Random(seed * 77 + 5); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); for (int tone = 0; tone < 2; tone++)
            Shape.Part(t, "leaves", tone == 0 ? new Color(0.13f, 0.27f, 0.09f) : new Color(0.22f, 0.38f, 0.13f), 0.35f, 0f, m => { for (int i = 0; i < 150; i++) { float a = F(0f, 6.283f), e = Mathf.Asin(F(0.02f, 1f)), rad = F(0.62f, 1f); Vector3 d = new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e)), c = Vector3.Scale(d, new Vector3(0.36f, 0.42f, 0.36f)) * rad + Vector3.up * 0.12f, along = (d + new Vector3(F(-0.5f, 0.5f), F(-0.2f, 0.6f), F(-0.5f, 0.5f))).normalized, side = Vector3.Cross(along, d + Vector3.up * 0.01f).normalized, up = Vector3.Cross(side, along); if (up.y < 0f) up = -up; float L = F(0.055f, 0.085f), W = L * 0.36f; Vector3 p0 = c, p1 = c + along * L * 0.5f + side * W + up * 0.010f, p2 = c + along * L, p3 = c + along * L * 0.5f - side * W + up * 0.010f; m.Quad(p0, p1, p2, p3, (up + d * 0.5f).normalized, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); m.Quad(p3, p2, p1, p0, (up + d * 0.5f).normalized, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } });
        Shape.Part(t, "stems", new Color(0.30f, 0.21f, 0.13f), 0.1f, 0f, m => { for (int i = 0; i < 7; i++) { float a = i * 0.9f; Shape.Tube(m, new Vector3(Mathf.Cos(a) * 0.03f, 0f, Mathf.Sin(a) * 0.03f), new Vector3(Mathf.Cos(a) * F(0.12f, 0.24f), F(0.22f, 0.36f), Mathf.Sin(a) * F(0.12f, 0.24f)), 0.007f, 5); } }); Shape.Part(t, "flowers", blooms[(seed & 0x7fffffff) % 4], 0.25f, 0f, m => { for (int k = 0; k < 9; k++) { float a = F(0f, 6.283f), e = F(0.45f, 1.5f); Vector3 c = new Vector3(Mathf.Cos(a) * Mathf.Cos(e) * 0.36f, 0.12f + Mathf.Sin(e) * 0.42f, Mathf.Sin(a) * Mathf.Cos(e) * 0.36f); for (int i = 0; i < 9; i++) m.Sphere(c + new Vector3(F(-0.03f, 0.03f), F(-0.012f, 0.018f), F(-0.03f, 0.03f)), new Vector3(0.012f, 0.008f, 0.012f), 6); } }); return t;
    }
}

// A shop is hot and its air-conditioner hums for nothing. Up the ladder: the gauges say what is wrong, if one can read them; then the right remedy.
public class AirconJob : Job
{
    static readonly (string fault, float air, float gas, float amps, float drop, string see, Handwork.Kind fix, string tool, string say)[] faults =
    {
        ("Dirty filter", 35f, 8.0f, 3.1f, 4f, "Hardly any air comes out", Handwork.Kind.Keep, "Pressure", "Wash the filter: keep the pressure in the green"), ("Too little gas", 97f, 4.3f, 2.6f, 5f, "Ice on the thin pipe", Handwork.Kind.Fill, "Refrigerant", "Fill it up: close the valve in the green"), ("Fan motor", 4f, 8.1f, 0.5f, 1f, "It hums, and nothing turns", Handwork.Kind.Hit, "Spanner", "New capacitor: three turns of the spanner"),
        ("Blocked drain", 95f, 7.9f, 3.4f, 10f, "Water drips on the shelf inside", Handwork.Kind.Pump, "Pump", "Pump the drain clear"), ("Dirty condenser", 96f, 11.6f, 5.3f, 6f, "The outside unit is hot as a stove", Handwork.Kind.Keep, "Pressure", "Rinse the fins: keep the pressure in the green"),
    };
    Place shop, last; Transform rig; Vector3 foot, wall, outw; int fault, tries; Handwork hand; bool up, chosen; float clock, par, wait; Interact.Spot use; int done; public override bool Holds => up;
    static readonly PlaceKind[] shops = { PlaceKind.Convenience, PlaceKind.Clothes, PlaceKind.Outfitter, PlaceKind.Gym, PlaceKind.Bank, PlaceKind.Mall, PlaceKind.Library, PlaceKind.School };
    public override bool Begin(Player p) => Next(p);
    bool Next(Player p)
    {
        Clear(); Pack(); Vector3 me = Jobs.Me(p); for (int i = 0; i < 14; i++) { var q = Jobs.Pick(me, i < 10 ? 0f : 100f, 320f + i * 30f, last, shops); if (q == null || q == last || !Wall(q, out wall, out outw)) { last = q; continue; } shop = q; break; } if (shop == null || shop == last && done > 0) { Hud.Toast("No calls near you just now", Hud.Note.Bad); return false; }
        last = shop; fault = Random.Range(0, faults.Length); tries = 0; chosen = false; hand = null; clock = 0f; float g = Jobs.Grid(me, wall); par = 55f + g / 3.6f; foot = wall + outw * 0.95f; foot.y = City.KERB; use = Use(foot, 2.4f, "Set up the ladder and climb", Climb); Jobs.Guide(foot); return true;
    }
    // a bare piece of wall beside the shop door, high enough for the unit
    static bool Wall(Place q, out Vector3 at, out Vector3 n)
    {
        at = n = default; if (Mathf.Abs(q.door.y - City.KERB) > 0.3f) return false; Vector3 side = Vector3.Cross(Vector3.up, q.outward); foreach (float s in new[] { 3.4f, -3.4f, 4.6f, -4.6f, 6f, -6f, 2.4f, -2.4f }) { Vector3 from = q.door + q.outward * 1.6f + side * s; from.y = City.KERB + 2.95f; if (!Physics.Raycast(from, -q.outward, out var hit, 5f, 1 << 0, QueryTriggerInteraction.Ignore) || Vector3.Dot(hit.normal, q.outward) < 0.9f) continue; Vector3 low = from; low.y = City.KERB + 0.9f; if (!Physics.Raycast(low, -q.outward, out var h2, 5.4f, 1 << 0, QueryTriggerInteraction.Ignore) || Mathf.Abs(h2.distance - hit.distance) > 0.5f) continue; Vector3 f = hit.point + q.outward * 0.95f; f.y = City.KERB; if (Physics.CheckCapsule(f + Vector3.up * 0.4f, f + Vector3.up * 2.4f, 0.42f, 1 << 0, QueryTriggerInteraction.Ignore)) continue; at = hit.point; n = q.outward; return true; } return false;
    }
    void Climb(Player p)
    {
        if (up) return; if (Weather.Wind.magnitude > 9f) { Hud.Toast("Far too windy for a ladder. Wait until it drops", Hud.Note.Bad); return; } Drop(use); use = null; Jobs.Guide(null); if (p.arms.Cur != null && !p.arms.Cur.d.melee) p.Equip(0); rig = Rig(wall, outw); up = true; Synth.Play2D(Synth.Thud(), 0.4f); p.MoveTo(wall + outw * 0.62f + Vector3.up * (City.KERB + 1.18f - wall.y), Quaternion.LookRotation(-outw).eulerAngles.y); JobPanel.Open(kind.name + ", " + shop.name); Ask("What is wrong with it?");
    }
    void Ask(string s)
    {
        var f = faults[fault]; JobPanel.Gauge(-1f); JobPanel.Say(s + "  \"" + f.see + "\"", "Healthy: air 90 to 100%, gas 7.5 to 8.5 bar, current 3 to 3.6 A, 9 to 11\u00b0 colder"); JobPanel.Steps(new List<(string, int)> { ("Air " + f.air.ToString("0") + "%", 0), ("Gas " + f.gas.ToString("0.0") + " bar", 0), ("Current " + f.amps.ToString("0.0") + " A", 0), (f.drop.ToString("0") + "\u00b0 colder", 0) }); JobPanel.Keys("1", faults[0].fault, "2", faults[1].fault, "3", faults[2].fault, "4", faults[3].fault, "5", faults[4].fault);
    }
    public override void Tick(Player p, float dt)
    {
        if (wait > 0f) { wait -= dt; if (wait <= 0f && !Next(p)) Jobs.Stop("No more calls today", true); return; } clock += dt; if (!up) { if (clock > par * 4f) { Jobs.Blame(kind); Jobs.Stop("They have called another firm"); } return; } JobPanel.Head(Jobs.Clock(Mathf.Max(0f, par - clock)));
        if (JobKeys.Down(Key.Backspace)) { Down(p); use = Use(foot, 2.4f, "Climb the ladder again", Climb); Jobs.Guide(foot); return; }
        if (!chosen) { int k = JobKeys.Digit(5); if (k < 0) return; if (k == fault) { chosen = true; var f = faults[fault]; Ui.SndOk(); hand = new Handwork(f.fix, f.tool, kind.Level); JobPanel.Steps(null); JobPanel.Say(f.say, tries == 0 ? "Right at the first look" : ""); hand.Keys(); } else { tries++; clock += 8f; Ui.SndDeny(); Ask("Not that. Read the gauges again."); } return; }
        bool end = hand.Tick(dt, out bool slip); if (hand.Struck) Synth.Play(Sounds.click, wall, 0.6f, 0.6f); if (slip) { Ui.SndDeny(); if (Weather.Wet > 0.5f && Random.value < 0.25f && !Creative.On) { Down(p); p.body.Damage(9f, null); if (!p.body.Dead) p.body.Ragdoll(outw * 60f, p.body.Center); Hud.Toast("The wet rung gave way under your foot", Hud.Note.Bad); p.StartCoroutine(Rise(p)); use = Use(foot, 2.4f, "Climb the ladder again", Climb); hand = null; chosen = false; Jobs.Guide(foot); return; } } if (!end) return;
        float q = hand.Quality * (1f - 0.3f * Mathf.Min(2, tries)), t = Mathf.Clamp01(1f - clock / par); done++; Down(p); Synth.Play2D(Sounds.aircon, 0.3f); Hud.Talk(null, Jobs.Name() + ", " + shop.name, Weather.Heat > 0.4f ? "Cold air! You have saved my day, really." : "It runs. I had forgotten how quiet it can be."); Jobs.Slip(kind, 0.2f + 0.5f * q + 0.3f * t, tries == 0 ? null : "The first guess was wrong", ("Call-out", 14f), (faults[fault].fault, 12f + 8f * q), ("Quickly done", 7f * t), ("Heat bonus", 7f * Weather.Heat)); wait = 5f;
    }
    static System.Collections.IEnumerator Rise(Player p) { yield return new WaitForSeconds(2.4f); if (p && p.body && p.body.Ragdolled && !p.body.Dead) p.body.Recover(); }
    void Down(Player p) { up = false; JobPanel.Close(); p.MoveTo(foot + outw * 0.5f + Vector3.up * 0.05f, Quaternion.LookRotation(-outw).eulerAngles.y); }
    public override string Goal(Player p) => wait > 0f ? "Waiting for the next call" : up ? null : "The air-conditioner of " + shop.name + " has failed, " + Nav.Street(shop.door) + ". " + (clock < par ? Jobs.Clock(par - clock) : "They are sweating");
    void Pack() { if (rig) UnityEngine.Object.Destroy(rig.gameObject); rig = null; } public override void End(bool well) { if (up) Down(Player.I); Pack(); }
    // the outside unit on its brackets with a round grille and pipes, and an aluminium ladder against the wall
    static Transform Rig(Vector3 wall, Vector3 n)
    {
        Vector3 at = wall; at.y = City.KERB; var t = Shape.Root("air-conditioner", at, Quaternion.LookRotation(n).eulerAngles.y); Color white = new Color(0.86f, 0.86f, 0.83f), dark = new Color(0.08f, 0.085f, 0.09f), alu = new Color(0.74f, 0.75f, 0.76f); Shape.Part(t, "unit", white, 0.35f, 0f, m => { Shape.Rounded(m, new Vector3(0f, 2.80f, 0.22f), new Vector3(0.80f, 0.56f, 0.29f), 0.022f); for (int i = 0; i < 9; i++) Shape.Rounded(m, new Vector3(0.402f, 2.62f + i * 0.045f, 0.22f), new Vector3(0.006f, 0.012f, 0.20f), 0.002f); });
        Shape.Part(t, "fan", dark, 0.3f, 0f, m => { m.Cylinder(new Vector3(-0.11f, 2.80f, 0.358f), new Vector3(-0.11f, 2.80f, 0.369f), 0.235f, 0.235f, 32); }); Shape.Part(t, "grille", new Color(0.55f, 0.56f, 0.56f), 0.5f, 0.4f, m => { for (int r = 1; r <= 5; r++) for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14f, b = (i + 1) * Mathf.PI / 14f, q = r * 0.046f; Shape.Tube(m, new Vector3(-0.11f + Mathf.Cos(a) * q, 2.80f + Mathf.Sin(a) * q, 0.378f), new Vector3(-0.11f + Mathf.Cos(b) * q, 2.80f + Mathf.Sin(b) * q, 0.378f), 0.0028f, 4); } for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 4f; Shape.Tube(m, new Vector3(-0.11f - Mathf.Cos(a) * 0.235f, 2.80f - Mathf.Sin(a) * 0.235f, 0.377f), new Vector3(-0.11f + Mathf.Cos(a) * 0.235f, 2.80f + Mathf.Sin(a) * 0.235f, 0.377f), 0.0035f, 4); } });
        Shape.Part(t, "blades", new Color(0.30f, 0.31f, 0.32f), 0.3f, 0f, m => { for (int i = 0; i < 3; i++) Shape.Rounded(m, new Vector3(-0.11f, 2.80f, 0.371f) + Quaternion.Euler(0f, 0f, i * 120f) * new Vector3(0f, 0.11f, 0f), new Vector3(0.085f, 0.19f, 0.004f), 0.0015f, Quaternion.Euler(0f, 0f, i * 120f + 18f)); m.Cylinder(new Vector3(-0.11f, 2.80f, 0.369f), new Vector3(-0.11f, 2.80f, 0.376f), 0.04f, 0.036f, 16); }); Shape.Part(t, "brackets", new Color(0.50f, 0.51f, 0.52f), 0.4f, 0.7f, m => { foreach (int s in new[] { -1, 1 }) { Shape.Rounded(m, new Vector3(s * 0.29f, 2.505f, 0.21f), new Vector3(0.035f, 0.03f, 0.42f), 0.005f); Shape.Rounded(m, new Vector3(s * 0.29f, 2.37f, 0.012f), new Vector3(0.035f, 0.30f, 0.022f), 0.004f); Shape.Tube(m, new Vector3(s * 0.29f, 2.26f, 0.02f), new Vector3(s * 0.29f, 2.49f, 0.36f), 0.010f, 6); foreach (float y in new[] { 2.27f, 2.45f }) m.Cylinder(new Vector3(s * 0.29f, y, 0.022f), new Vector3(s * 0.29f, y, 0.032f), 0.011f, 0.011f, 6); } });
        Shape.Part(t, "pipes", new Color(0.88f, 0.87f, 0.82f), 0.15f, 0f, m => { Vector3 a = new Vector3(0.42f, 2.66f, 0.16f); foreach (Vector3 b in new[] { new Vector3(0.52f, 2.62f, 0.12f), new Vector3(0.545f, 2.50f, 0.06f), new Vector3(0.545f, 2.0f, 0.045f), new Vector3(0.50f, 1.94f, 0.03f), new Vector3(0.50f, 1.94f, -0.02f) }) { Shape.Tube(m, a, b, 0.024f, 9); m.Sphere(b, Vector3.one * 0.024f, 8); a = b; } });
        Shape.Part(t, "ladder", alu, 0.55f, 0.85f, m => { Vector3 L(float x, float h) => new Vector3(x, h, Mathf.Lerp(1.02f, 0.46f, h / 2.45f)); var lean = Quaternion.LookRotation(Vector3.Cross(Vector3.right, L(0f, 2.45f) - L(0f, 0f)).normalized * -1f, L(0f, 2.45f) - L(0f, 0f)); foreach (int s in new[] { -1, 1 }) Shape.Rounded(m, (L(s * 0.21f, 0f) + L(s * 0.21f, 2.45f)) * 0.5f, new Vector3(0.026f, 2.52f, 0.062f), 0.006f, lean); for (int i = 1; i <= 8; i++) Shape.Tube(m, L(-0.21f, i * 0.28f), L(0.21f, i * 0.28f), 0.014f, 8); }); Shape.Part(t, "feet", dark, 0.1f, 0f, m => { foreach (int s in new[] { -1, 1 }) Shape.Rounded(m, new Vector3(s * 0.21f, 0.025f, 1.02f), new Vector3(0.05f, 0.05f, 0.09f), 0.012f); }); return t;
    }
}

// From eight in the evening until six: once round the building with a torch. Little tags hang where he has to have been; now and then something is not as it should be, and he has to decide.
public class GuardJob : Job
{
    class Post { public Vector3 at; public Transform t; public bool done; public int odd = -1; } readonly List<Post> posts = new List<Post>(); Place place, last; float clock, par, wait, runT; int right, wrong, scanned; Interact.Spot use; Post cur; Light torch; Human thief; bool caught, fled, asking; Transform bag;
    static readonly (string see, string[] picks, int right, string yes, string no)[] odd =
    {
        ("The side door stands ajar, and there are fresh scratches round the lock.", new[] { "Lock it, write it down, tell control", "Pull it shut and go on", "Go in and shout" }, 0, "Control thanks you: the camera shows somebody who tried it at nine.", "In the morning somebody asks why that was not in the book."), ("Water runs out from under the plant room door.", new[] { "Not my job", "Call the technician on duty", "Put a sign there and go on" }, 1, "The technician shuts a valve just in time.", "By morning the basement stands under water."),
        ("A bag stands alone against the wall. Nobody is near it.", new[] { "Open it and look", "Carry it to the desk", "Keep away and call the police" }, 2, "A student's gym bag, says the officer. But you did everything right.", "It was only a gym bag. This time. You get a long talk about rules."), ("Somebody sleeps on the bench, their shoes neatly beside them.", new[] { "Wake them kindly and ask if they need help", "Shine the torch in their face", "Call the police" }, 0, "They missed the last train. You show them where the night bus stops.", "They leave without a word. You do not feel good about it."),
        ("The fire panel blinks: fault in zone four.", new[] { "Press reset until it stops", "Look at zone four, then report it", "Pull the alarm" }, 1, "A dusty sensor. It goes on tomorrow's list.", "Control rings: next time look first."), ("A delivery rider wants to leave a parcel. No name on it, and the office is closed.", new[] { "Take it and sign", "Let them carry it up", "Send them back: deliveries from eight" }, 2, "The rider shrugs and rides off. The office had ordered nothing.", "Nobody in the office has ordered anything. Now it is your problem."),
    };
    public override bool Begin(Player p) => Next(p);
    bool Next(Player p)
    {
        Clear(); Sweep(); for (int i = 0; i < 10 && posts.Count < 5; i++) { posts.Clear(); place = Jobs.Pick(Jobs.Me(p), 0f, 300f + i * 40f, last, PlaceKind.Office, PlaceKind.Office, PlaceKind.Mall, PlaceKind.Hotel, PlaceKind.School, PlaceKind.Condo); if (place == null) break; Ring(); } if (place == null || posts.Count < 5) { Hud.Toast("No building near you needs a guard tonight", Hud.Note.Bad); return false; }
        last = place; clock = 0f; right = wrong = scanned = 0; caught = fled = asking = false; runT = 0f; float len = 0f; for (int i = 1; i < posts.Count; i++) len += (posts[i].at - posts[i - 1].at).magnitude; par = 40f + len / 1.9f + Jobs.Grid(Jobs.Me(p), posts[0].at) / 4f; int n = Mathf.Min(posts.Count - 1, 2 + kind.Level / 2); var used = new List<int>(); while (n-- > 0) { var q = posts[Random.Range(1, posts.Count)]; if (q.odd >= 0) continue; int k; do k = Random.Range(0, odd.Length + 1); while (used.Contains(k)); used.Add(k); q.odd = k; } foreach (var q in posts) q.t = Tag(q.at, place); Point(); return true;
    }
    // round the building, a step away from its walls
    void Ring()
    {
        var r = place.lot; const float o = 1.6f; var c = new[] { new Vector2(r.center.x, r.yMin - o), new Vector2(r.xMax + o, r.yMin + r.height * 0.2f), new Vector2(r.xMax + o, r.yMax - r.height * 0.2f), new Vector2(r.center.x, r.yMax + o), new Vector2(r.xMin - o, r.yMax - r.height * 0.2f), new Vector2(r.xMin - o, r.yMin + r.height * 0.2f) }; int first = 0; float bd = float.MaxValue; for (int i = 0; i < 6; i++) { float d = (new Vector2(place.door.x, place.door.z) - c[i]).sqrMagnitude; if (d < bd) { bd = d; first = i; } }
        for (int i = 0; i < 6; i++) { var q = c[(first + i) % 6]; Vector3 v = new Vector3(q.x, City.KERB, q.y); for (int k = 0; k < 5; k++) { Vector3 away = (v - place.Centre); away.y = 0f; Vector3 w = v + away.normalized * k * 0.9f; w.y = City.KERB; if (City.OnRoad(w.x, w.z) || City.InsideBuilding(w, 0.35f) || Physics.CheckCapsule(w + Vector3.up * 0.4f, w + Vector3.up * 1.6f, 0.35f, 1 << 0, QueryTriggerInteraction.Ignore)) continue; posts.Add(new Post { at = w }); break; } }
    }
    void Point() { cur = null; foreach (var q in posts) if (!q.done) { cur = q; break; } Drop(use); use = null; if (cur == null) return; var c = cur; use = Use(c.at, 2f, "Scan the tag", p => Scan(p, c)); Jobs.Guide(c.at); if (c.odd == odd.Length) Lurk(c); if (c.odd == 2) { bag = Shape.Root("lone bag", c.at + Quaternion.Euler(0f, 40f, 0f) * Vector3.forward * 0.9f, 25f); Shape.Part(bag, "bag", new Color(0.16f, 0.20f, 0.30f), 0.15f, 0f, m => { Shape.Rounded(m, new Vector3(0f, 0.14f, 0f), new Vector3(0.52f, 0.27f, 0.26f), 0.09f); }); Shape.Part(bag, "handles", new Color(0.05f, 0.05f, 0.06f), 0.2f, 0f, m => { foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 8f, b = (i + 1) * Mathf.PI / 8f; Shape.Tube(m, new Vector3(Mathf.Cos(a) * 0.13f, 0.24f + Mathf.Sin(a) * 0.12f, s * 0.06f), new Vector3(Mathf.Cos(b) * 0.13f, 0.24f + Mathf.Sin(b) * 0.12f, s * 0.06f), 0.010f, 6); } }); } }
    // somebody who has no business here waits at the next tag, and runs when the light falls on them
    void Lurk(Post q) { var l = Human.RandomLook(); l.folk = Human.Folk.Casual; l.cop = false; thief = Human.Create(Peds.Root, q.at + (place.Centre - q.at).normalized * 0.5f, l, "Prowler"); thief.transform.rotation = Quaternion.LookRotation(new Vector3(place.Centre.x - q.at.x, 0f, place.Centre.z - q.at.z)); Peds.Watch(thief); }
    void Scan(Player p, Post q)
    {
        if (q.done || asking) return; if (thief && !fled && !caught) { Flee(p); return; } q.done = true; scanned++; Synth.Play2D(Synth.Tinkle(), 0.4f); if (q.t) { var g = q.t.Find("led"); if (g) g.GetComponent<MeshRenderer>().sharedMaterial = GameKit.Mat(new Color(0.1f, 0.5f, 0.2f), 0.4f, 0f, null, null, new Color(0.1f, 1f, 0.3f) * 1.5f, "tag green"); }
        if (q.odd >= 0 && q.odd < odd.Length) { var o = odd[q.odd]; asking = true; Drop(use); use = null; Jobs.Guide(null); var picks = new (string, Action)[3]; for (int i = 0; i < 3; i++) { int k = i; picks[i] = (o.picks[i], () => { asking = false; bool ok = k == o.right; if (ok) right++; else wrong++; Hud.Talk(null, "Control, on the radio", ok ? o.yes : o.no); Go(); }); } Hud.Talk(null, "Your round", o.see, picks); return; } Go();
    }
    void Go() { if (Jobs.Now != this) return; Point(); if (cur != null) return; float t = Mathf.Clamp01(1f - clock / par); Jobs.Slip(kind, Mathf.Clamp01(0.35f + 0.25f * t + 0.4f * (right + (caught ? 1 : 0)) / Mathf.Max(1f, right + wrong + (caught || fled ? 1 : 0))), caught ? "The police have taken the prowler along" : wrong > 1 ? "Control wants a word with you" : null, (scanned + " tags", scanned * 3.2f), ("Handled well", right * 5f), ("Prowler caught", caught ? 14f : 0f), ("Finished in good time", 6f * t), ("Night allowance", 5f), ("In the rain", Weather.Rain > 0.2f ? 5f : 0f)); wait = 6f; }
    void Flee(Player p) { fled = true; runT = 0f; var w = thief.GetComponent<Ped>(); if (!w) { w = thief.gameObject.AddComponent<Ped>(); w.Init(City.BlockNear(thief.transform.position), 0f, City.FOOTLO); } w.Scare(p.transform.position, 30f); Voices.Say(thief, Voices.Mood.Surprise, 0.6f); Hud.Toast("Somebody was here! After them, or let them go and scan on", Hud.Note.Police); }
    public override void Tick(Player p, float dt)
    {
        if (!torch) { torch = new GameObject("torch").AddComponent<Light>(); torch.transform.SetParent(Game.Root, false); torch.type = LightType.Spot; torch.range = 26f; torch.spotAngle = 46f; torch.innerSpotAngle = 14f; torch.color = new Color(1f, 0.96f, 0.87f); torch.shadows = LightShadows.None; } bool lit = !p.car && Interiors.Inside == null; torch.enabled = lit; if (lit) { var cam = p.cam.transform; torch.intensity = 34f; torch.transform.SetPositionAndRotation(p.body.Center + p.transform.forward * 0.25f + p.transform.right * 0.2f, Quaternion.LookRotation(cam.position + cam.forward * 14f - p.body.Center)); }
        if (wait > 0f) { wait -= dt; if (wait <= 0f) { if (!kind.Hours) Jobs.Stop("Six o'clock. The day shift takes over", true); else if (!Next(p)) Jobs.Stop("No more rounds tonight", true); } return; } clock += dt; if (asking && !Hud.Asking) { asking = false; wrong++; Hud.Toast("You walked on without deciding", Hud.Note.Bad); Go(); return; }
        if (thief && !caught) { float d = (thief.transform.position - p.transform.position).magnitude; if (!fled && d < 9f) Flee(p); if (fled) { runT += dt; if (d < 2.1f && runT > 0.8f && !p.car) { caught = true; Voices.Say(thief, Voices.Mood.Scared, 0.6f); Hud.Talk(thief.transform, "Prowler", "All right, all right! I only wanted to see if the door was open."); var h = thief; var w = h.GetComponent<Ped>(); if (w) UnityEngine.Object.Destroy(w); h.HandsUp = true; h.Velocity = Vector3.zero; h.Panic = 0f; UnityEngine.Object.Destroy(h.gameObject, 14f); thief = null; } else if (d > 60f || runT > 40f) { Hud.Toast("They got away. You write down what they looked like", Hud.Note.Info); thief = null; } } }
        if (clock > par * 3f) { Jobs.Blame(kind); Jobs.Stop("Control has sent somebody else round"); }
    }
    public override string Goal(Player p) => wait > 0f ? "The next building is on its way" : asking ? null : thief && fled && !caught ? "Catch the prowler, or go on with your round" : cur == null ? null : "Night round, " + place.name + ": tag " + (scanned + 1) + " of " + posts.Count + ". " + (clock < par ? Jobs.Clock(par - clock) : "Behind time");
    public override float Progress => posts.Count > 0 ? scanned / (float)posts.Count : -1f; void Sweep() { foreach (var q in posts) if (q.t) UnityEngine.Object.Destroy(q.t.gameObject); posts.Clear(); if (bag) UnityEngine.Object.Destroy(bag.gameObject); if (thief && !fled) Peds.Drop(thief); thief = null; Drop(use); use = null; }
    public override void End(bool well) { Sweep(); if (torch) UnityEngine.Object.Destroy(torch.gameObject); if (asking) Hud.EndTalk(); }
    static Transform Tag(Vector3 at, Place p)
    {
        Vector3 to = at - p.Centre; to.y = 0f; var t = Shape.Root("guard tag", at + Vector3.Cross(Vector3.up, to).normalized * 0.55f, Quaternion.LookRotation(to).eulerAngles.y); Shape.Part(t, "post", new Color(0.33f, 0.345f, 0.355f), 0.45f, 0.6f, m => { Shape.Tube(m, Vector3.zero, new Vector3(0f, 1.02f, 0f), 0.024f, 12); m.Cylinder(Vector3.zero, new Vector3(0f, 0.012f, 0f), 0.075f, 0.07f, 16); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI * 0.5f + 0.78f; m.Cylinder(new Vector3(Mathf.Cos(a) * 0.055f, 0.012f, Mathf.Sin(a) * 0.055f), new Vector3(Mathf.Cos(a) * 0.055f, 0.022f, Mathf.Sin(a) * 0.055f), 0.008f, 0.008f, 6); } }); Shape.Part(t, "tag", new Color(0.10f, 0.22f, 0.42f), 0.5f, 0f, m => Shape.Rounded(m, new Vector3(0f, 1.05f, 0.02f), new Vector3(0.10f, 0.14f, 0.028f), 0.012f)); var led = Shape.Part(t, "led", Color.black, 0.4f, 0f, m => m.Sphere(new Vector3(0f, 1.09f, 0.036f), Vector3.one * 0.008f, 8), false); led.GetComponent<MeshRenderer>().sharedMaterial = GameKit.Mat(new Color(0.5f, 0.1f, 0.05f), 0.4f, 0f, null, null, new Color(1f, 0.15f, 0.05f) * 2f, "tag red"); var w = new GameKit.MB(); CityArt.Write(w, "GUARD", CityArt.BLUE, new Vector3(0f, 1.035f, 0.0355f), Vector3.left, Vector3.forward, 0.018f, 0.085f); GameKit.Render(t, "word", w.ToMesh("word"), CityArt.Letters(false), false); return t;
    }
}
