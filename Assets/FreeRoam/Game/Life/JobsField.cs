using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

// Work with open eyes: photographs for a magazine, small favours for people met in the street, and fishing.

// Three buildings, one good picture of each. The viewfinder says how good it would be: the thing should fill the frame, be whole in it, and nothing may stand in front.
public class PhotoJob : Job
{
    class Shot { public Place at; public Vector3 mid, stand; public float size, best; public bool done, night; } readonly List<Shot> shots = new List<Shot>(); bool looking, wasFirst; float clock, par = 600f, total, lookT, good, shotAt; string says = ""; Interact.Spot raise;
    static readonly PlaceKind[] sights = { PlaceKind.Temple, PlaceKind.Library, PlaceKind.Mall, PlaceKind.Hotel, PlaceKind.School, PlaceKind.FireStation, PlaceKind.Hawker, PlaceKind.Hospital, PlaceKind.Condo, PlaceKind.Office };
    public override bool Begin(Player p)
    {
        Vector3 from = Jobs.Me(p); Place last = null; for (int i = 0; i < 8 && shots.Count < 3; i++)
        {
            var q = Jobs.Pick(from, 60f, 380f, last, sights); if (q == null || shots.Exists(s => s.at == q)) continue; float high = Mathf.Min(q.groundH + Mathf.Max(0, q.floors - 1) * q.floorH, 40f), wide = Mathf.Min(Mathf.Max(q.lot.width, q.lot.height), 36f); Vector3 mid = q.Centre; mid.y = City.KERB + high * 0.5f; shots.Add(new Shot { at = q, mid = mid, size = Mathf.Clamp(Mathf.Sqrt(high * high + wide * wide), 10f, 48f), stand = q.door + q.outward * 2f, night = Random.value < 0.2f }); from = q.door; last = q;
        }
        if (shots.Count < 3) { Hud.Toast("The magazine has no assignment near you", Hud.Note.Bad); return false; } par = 240f + shots.Count * 120f; raise = Use(Vector3.zero, 3f, () => looking ? good > 0.4f ? "Take the picture" : "Put the camera away" : "Raise the camera: " + Due().at.name, Press, () => Due() != null && InReach()); Lead(); return true;
    }
    Shot Due() { foreach (var s in shots) if (!s.done) return s; return null; }
    void Lead() { var s = Due(); if (s != null) Jobs.Guide(s.stand); }
    bool InReach() { var p = Player.I; var s = Due(); if (!p || s == null || p.car || Interiors.Inside != null) return false; Vector3 d = p.transform.position - s.mid; d.y = 0f; raise.at = p.transform.position - (looking ? Vector3.zero : d.normalized * 2.85f);   // (a door, a person, a bus go first)
        return d.sqrMagnitude < Mathf.Pow(s.size * 2.6f + 12f, 2f); }
    void Press(Player p)
    {
        if (!looking) { if (p.arms.Cur != null && !p.arms.Cur.d.melee) p.Equip(0); looking = true; wasFirst = p.FirstPerson; if (!wasFirst) p.SetFirstPerson(true); Hud.Finder(true, "", 0f); Hud.Hint("camera", "Mouse", "Frame the building", "E", "Take the picture", "W+A+S+D", "Step back if it does not fit"); return; }
        if (good <= 0.4f) { Down(p); return; } var s = Due(); s.done = true; s.best = good; total += good; Hud.Flash(); Synth.Play2D(Synth.Click(), 0.7f); Synth.Play2D(Synth.Click(), 0.5f, 0.09f); Hud.Toast(good > 0.85f ? "That one goes on the cover" : good > 0.65f ? "A good picture" : "It will do", Hud.Note.Good); Down(p); if (Due() != null) { Lead(); return; }
        float mean = total / shots.Count, time = Mathf.Clamp01(1f - clock / par); Jobs.Pay(kind, 26f + 58f * mean + 14f * time, mean, "Pictures sold"); Jobs.Stop();
    }
    void Down(Player p) { if (!looking) return; looking = false; Hud.Finder(false); if (p && !wasFirst && p.FirstPerson && !p.car) p.SetFirstPerson(false); }
    public override void Tick(Player p, float dt)
    {
        clock += dt; if (clock > par * 2f) { Jobs.Blame(kind); Jobs.Stop("The issue has gone to print without your pictures"); return; } if (!looking) return; if (!InReach() || p.body.Ragdolled || !p.FirstPerson) { Down(p); return; } if (Time.time < lookT) return; lookT = Time.time + 0.08f;
        var s = Due(); var cam = p.cam; Vector3 to = s.mid - cam.transform.position; float dist = to.magnitude, off = Vector3.Angle(cam.transform.forward, to), full = 2f * Mathf.Atan(s.size * 0.5f / Mathf.Max(dist, 1f)) * Mathf.Rad2Deg, view = cam.fieldOfView, fill = full / view; bool clear = !Physics.Linecast(cam.transform.position, s.mid, out var hit, 1 << 0, QueryTriggerInteraction.Ignore) || Mine(s, hit.point);
        float centre = Mathf.Clamp01(1f - off / (view * 0.42f)), size = fill > 1.25f ? Mathf.Clamp01(1f - (fill - 1.25f) * 1.6f) : Mathf.Clamp01((fill - 0.25f) / 0.45f); good = clear ? centre * centre * (3f - 2f * centre) * (0.25f + 0.75f * size) : 0f; if (DayNight.Hours > 17.6f && DayNight.Hours < 19.4f || DayNight.Hours > 6.6f && DayNight.Hours < 8.2f) good = Mathf.Min(1f, good * 1.15f); if (DayNight.Rain01 > 0.6f) good *= 0.9f;
        says = !clear ? "Something is in the way" : off > view * 0.36f ? "Point the camera at " + s.at.name : fill > 1.35f ? "Too close: step back" : fill < 0.42f ? "Too far away" : good > 0.85f ? "Perfect" : good > 0.6f ? "Good" : "Nearly"; Hud.Finder(true, says, good);
    }
    static bool Mine(Shot s, Vector3 q) { var r = s.at.lot; return q.x > r.xMin - 2f && q.x < r.xMax + 2f && q.z > r.yMin - 2f && q.z < r.yMax + 2f; }
    public override string Goal(Player p) { var s = Due(); if (s == null || looking) return null; int n = 0; foreach (var q in shots) if (q.done) n++; return "Photograph " + s.at.name + ", " + Nav.Street(s.at.door) + ". Picture " + (n + 1) + " of " + shots.Count + (clock < par ? "" : ". The editor is waiting"); }
    public override float Progress { get { int n = 0; foreach (var q in shots) if (q.done) n++; return looking ? -1f : n / (float)Mathf.Max(1, shots.Count); } }
    public override void End(bool well) => Down(Player.I);
}

// What people in the street ask for: something lost, something forgotten, something to be brought. They thank him with a little money.
public class ErrandJob : Job
{
    enum What { Lost, Bring, Letter } What what; string name, thing; Address home; Vector3 at; string id; Transform item; bool has; float clock, pay; Interact.Spot spot; float leadT;
    static readonly (string thing, Color c, Vector3 size)[] lost = { ("wallet", new Color(0.30f, 0.17f, 0.10f), new Vector3(0.12f, 0.025f, 0.09f)), ("phone", new Color(0.08f, 0.10f, 0.16f), new Vector3(0.075f, 0.012f, 0.155f)), ("toy rabbit", new Color(0.86f, 0.80f, 0.76f), new Vector3(0.13f, 0.20f, 0.10f)), ("umbrella", new Color(0.12f, 0.28f, 0.46f), new Vector3(0.07f, 0.07f, 0.62f)), ("bunch of keys", new Color(0.62f, 0.60f, 0.52f), new Vector3(0.09f, 0.015f, 0.07f)) };
    static readonly (string id, string why)[] wants = { ("kopi", "I'm so tired I'm asleep standing up."), ("chickenrice", "I haven't eaten since morning and I can't get away."), ("water", "I'm melting, and I must wait here for the plumber."), ("plasters", "My boy has scraped his knee."), ("tehtarik", "My mother asks for it every day at this hour.") };

    // does this person need something? The same person always answers the same (Talk asks when the menu opens)
    public static Talk.Request Ask(Human h)
    {
        if (Jobs.Now != null || SaveGame.Quiet || Time.time < Jobs.RestT || !h || h.IsCop || !h.Walker) return null; var w = h.Walker.who; if (w == null || w.lead || !w.home.Real || w.chatty < 0.3f) return null; int k = 0; foreach (char ch in w.name) k = k * 31 + ch; k = Mathf.Abs(k % 7); if (k > 3) return null; if (Jobs.Grid(w.home.place.door, h.transform.position) > 700f) return null;
        var j = new ErrandJob { name = w.name, home = w.home, what = k < 2 ? What.Lost : k == 2 ? What.Bring : What.Letter }; Vector3 from = h.transform.position; string line = j.Think(from, k); if (line == null) return null;
        return new Talk.Request { line = line, accept = "I'll see to it", yes = _ => { if (Jobs.Take(Jobs.Of("errand"), j)) Hud.Toast("Look at the top of the screen for what to do", Hud.Note.Info); } };
    }
    string Think(Vector3 from, int k)
    {
        if (what == What.Lost)
        {
            for (int i = 0; i < 12; i++) { at = City.SidewalkPoint(from, 45f, 130f, out var b, out _); if (b != null && b.kind != City.Kind.Camp && !City.InsideBuilding(at, 0.5f)) break; at = Vector3.zero; } if (at == Vector3.zero) return null; var l = lost[(k * 3 + name.Length) % lost.Length]; thing = l.thing; pay = 30f; return "I've lost my " + thing + ", somewhere on " + Nav.Street(at) + ". If you find it, could you bring it to my block? I'm at " + home + ".";
        }
        if (what == What.Bring) { var q = wants[name.Length % wants.Length]; id = q.id; thing = Food.Of(id).name.ToLowerInvariant(); pay = 24f + Food.Of(id).cents / 100f; return q.why + " Could you bring " + thing + " to " + home + "? I'll pay you back, and something on top."; }
        Address to = default; var r = new System.Random(name.Length * 77 + Days.Day); for (int i = 0; i < 20 && (!to.Real || to.place == home.place || Jobs.Grid(from, to.place.door) > 650f); i++) to = Homes.Random(r, from); if (!to.Real || to.place == home.place) return null; home = to; thing = "envelope"; pay = 16f + Jobs.Grid(from, to.place.door) * 0.05f; return "Are you going that way? This envelope has to get to " + to + " today, and I can't leave.";
    }
    public override bool Begin(Player p)
    {
        clock = 0f; if (what == What.Lost)
        {
            var l = Array.Find(lost, x => x.thing == thing); var m = new GameKit.MB(); m.Box(new Vector3(-l.size.x * 0.5f, 0f, -l.size.z * 0.5f), new Vector3(l.size.x * 0.5f, l.size.y, l.size.z * 0.5f)); if (thing == "toy rabbit") { m.Box(new Vector3(-0.045f, 0.20f, -0.015f), new Vector3(-0.015f, 0.32f, 0.015f)); m.Box(new Vector3(0.015f, 0.20f, -0.015f), new Vector3(0.045f, 0.32f, 0.015f)); }
            at.y = City.KERB; item = GameKit.Render(Game.Root, thing, m.ToMesh(thing), GameKit.Mat(l.c, 0.35f, key: "lost " + thing)).transform; item.SetPositionAndRotation(at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)); spot = Use(at, 2.2f, "Pick up the " + thing, q => { has = true; Drop(spot); if (item) Object.Destroy(item.gameObject); Hud.Toast("That is it", Hud.Note.Good); Bring(); Aim(q); });
            Vector3 about = at + new Vector3(Random.Range(-14f, 14f), 0f, Random.Range(-14f, 14f)); Jobs.Guide(about, false); return true;
        }
        has = what == What.Letter || p.gear.Count(id) > 0; Bring(); Aim(p); return true;
    }
    void Bring() { spot = Use(Jobs.Counter(home.place), Jobs.Reach(home.place), () => has ? what == What.Lost ? "Leave the " + thing + " in the letterbox of " + home.Unit : "Put " + (what == What.Letter ? "the " : "") + thing + " in front of " + home.Unit : "You have no " + thing + " yet", Give); }
    // to the door, or, when he has not got it yet, to the nearest place that sells it
    void Aim(Player p)
    {
        if (has) { Jobs.Guide(Jobs.Counter(home.place)); return; } var d = Food.Of(id); var q = d.sort == Dish.Sort.Medicine ? Places.Nearest(PlaceKind.Hospital, Jobs.Me(p)) : Jobs.Nearest(Jobs.Me(p), Array.IndexOf(Food.Shelf, id) >= 0 ? PlaceKind.Convenience : PlaceKind.Hawker); if (q == null) return; shop = q.name; Jobs.Guide(Jobs.Counter(q));
    }
    string shop;
    void Give(Player p)
    {
        if (what == What.Bring) { if (p.gear.Count(id) <= 0) { Hud.Toast("Buy it to take away first", Hud.Note.Bad); return; } p.gear.Pack(id, -1); } else if (!has) return; float how = clock < 420f ? 1f : 0.5f; Hud.Talk(null, name, what == What.Lost ? "You found it! I'd given up already. Thank you, really." : what == What.Bring ? "You're an angel. Keep the change." : "Ah, I've been waiting for that. Thank you."); Jobs.Pay(kind, pay * (how < 1f ? 0.8f : 1f), how, "A thank-you"); Jobs.Stop();
    }
    public override void Tick(Player p, float dt)
    {
        clock += dt; if (clock > 1500f) { Jobs.Stop("They have stopped waiting"); return; } if (what == What.Bring && Time.time > leadT) { leadT = Time.time + 0.5f; bool now = p.gear.Count(id) > 0; if (now != has) { has = now; Aim(p); } }
        if (what == What.Lost && !has && Time.time > leadT) { leadT = Time.time + 0.5f; float d = (at - Jobs.Me(p)).magnitude; Beacons.Show(0, d < 9f ? at : (Vector3?)null); }
    }
    public override string Goal(Player p)
    {
        if (what == What.Lost && !has) { float d = (at - Jobs.Me(p)).magnitude; return "Look for the " + thing + " on the pavement, " + Nav.Street(at) + ". " + (d > 45f ? "Nothing here" : d > 22f ? "Warmer" : d > 9f ? "Close" : "Right here"); }
        return !has ? "Buy " + thing + " to take away" + (shop != null ? " at " + shop : "") + " for " + name : "Bring " + (what == What.Bring ? "" : "the ") + thing + " to " + home + ", " + Nav.Street(home.place.door);
    }
    public override void End(bool well) { if (item) Object.Destroy(item.gameObject); }
}

// From the quay in the south and the east. Cast, wait for the bite, then keep the strain between the marks: too much and the line snaps, too little and it is gone.
public class FishJob : Job
{
    static readonly (string name, float lo, float hi, float perKg, float often, int level)[] sea = { ("Yellowtail scad", 0.3f, 0.6f, 9f, 0.44f, 0), ("Snapper", 0.8f, 2.0f, 8f, 0.22f, 0), ("Sea bass", 1.0f, 3.0f, 7f, 0.14f, 0), ("Old boot", 0.7f, 0.7f, 0f, 0.07f, 0), ("Stingray", 3f, 8f, 5f, 0.05f, 0), ("Grouper", 2f, 6f, 9f, 0.08f, 1), ("Barracuda", 3f, 7f, 8f, 0.06f, 3) };
    enum Step { Go, Ready, Wait, Bite, Fight } Step step; float t, pull, done, slack, seed, kg; int fish; Vector3 stand, sea0; Transform rod, bob; int caught; float sum, idle;
    static Interact.Spot cast; static float offerT; static bool can; static bool told;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { cast = null; offerT = 0f; can = told = false; rodMesh = null; }
    static float Rail => City.HALF + City.ROAD * 0.5f + 7.5f;
    // at the railing? out: towards the water
    static bool Quay(Vector3 at, out Vector3 outw) { float R = Rail; if (at.z < -(R - 1.7f)) { outw = Vector3.back; return true; } if (at.x > R - 1.7f) { outw = Vector3.right; return true; } outw = Vector3.zero; return false; }
    public static Interact.Spot Offer(Player p)
    {
        if (p.car) return null; if (Time.time > offerT) { offerT = Time.time + 0.4f; can = Quay(p.transform.position, out _) && (Jobs.Now == null || Jobs.Now is FishJob); } if (!can || !p.gear.rod && told) return null;
        cast ??= new Interact.Spot { radius = 2f, text = () => { var g = Player.I.gear; if (!g.rod) return "Good place to fish, with a rod"; var f = Jobs.Now as FishJob; return f == null || f.step <= Step.Ready ? "Cast the line" : f.step == Step.Wait ? "Reel in" : f.step == Step.Bite ? "Strike!" : "Hold E to reel in"; }, use = Press }; cast.at = p.transform.position + p.transform.forward * 0.6f; return cast;
    }
    static void Press(Player p)
    {
        if (!p.gear.rod) { told = true; Hud.Toast("Outfitters sell a rod for $" + Gear.ROD + ". The phone shows you the way", Hud.Note.Info); return; } if (!(Jobs.Now is FishJob)) { if (Jobs.Now != null || !Jobs.Start("fish")) return; } if (Jobs.Now is FishJob f) f.Hand(p);
    }
    public override bool Begin(Player p)
    {
        if (!p.gear.rod) { var o = Jobs.Nearest(Jobs.Me(p), PlaceKind.Outfitter); Hud.Toast("You need a fishing rod first, $" + Gear.ROD + " at an outfitter" + (o != null ? ". " + o.name + " is marked on your map" : ""), Hud.Note.Info); if (o != null) Nav.Set(o.door); return false; }
        if (Quay(p.transform.position, out _) && !p.car) { step = Step.Ready; return true; } step = Step.Go; Vector3 me = Jobs.Me(p); float R = Rail - 1.1f; bool south = me.z + City.HALF < City.HALF - me.x; float lim = City.HALF - 20f; Vector3 at = south ? new Vector3(Mathf.Clamp(me.x, -lim, lim), -0.15f, -R) : new Vector3(R, -0.15f, Mathf.Clamp(me.z, -lim, lim)); Jobs.Guide(at); return true;
    }
    void Hand(Player p)
    {
        if (step == Step.Go) { step = Step.Ready; Jobs.Guide(null); } if (step == Step.Ready) { if (!Quay(p.transform.position, out var o)) return; Jobs.Guide(null); if (p.arms.Cur != null && !p.arms.Cur.d.melee) p.Equip(0); stand = p.transform.position; sea0 = stand + o * Random.Range(9f, 14f) + Vector3.Cross(Vector3.up, o) * Random.Range(-2f, 2f); sea0.y = -1.45f; Tackle(o); step = Step.Wait; t = Random.Range(5f, 16f) * (DayNight.Hours < 8f || DayNight.Hours > 17f ? 0.75f : 1f); Synth.Play2D(Synth.Noise("cloth", 0.30f, 1f, 1800f), 0.3f); Hud.Hint("fish", "E", "Strike when the float goes under", "Hold E", "Pull, and let go before the line snaps"); return; }
        if (step == Step.Wait) { Pack(); step = Step.Ready; Hud.Toast("Too early. Wait for the float to go under"); return; } if (step == Step.Bite) { step = Step.Fight; pull = 0.45f; done = 0.1f; slack = 0f; seed = Random.value * 90f; Choose(); }
    }
    void Choose() { float s = 0f; foreach (var f in sea) if (f.level <= kind.Level) s += f.often; float r = Random.value * s; for (fish = 0; fish < sea.Length - 1; fish++) { if (sea[fish].level > kind.Level) continue; r -= sea[fish].often; if (r <= 0f) break; } if (sea[fish].level > kind.Level) fish = 0; kg = Mathf.Lerp(sea[fish].lo, sea[fish].hi, Mathf.Pow(Random.value, 1.5f)); }
    static Mesh rodMesh;
    void Tackle(Vector3 o)
    {
        Pack(); if (!rodMesh) { var m = new GameKit.MB(); m.Cylinder(new Vector3(0f, 0.05f, -0.55f), new Vector3(0f, 0.95f, 0.35f), 0.014f, 0.011f, 6); m.Cylinder(new Vector3(0f, 0.95f, 0.35f), new Vector3(0f, 2.25f, 1.65f), 0.010f, 0.003f, 6); m.Cylinder(new Vector3(-0.035f, 0.36f, -0.24f), new Vector3(0.035f, 0.36f, -0.24f), 0.04f, 0.04f, 10); rodMesh = m.ToMesh("rod"); }
        Vector3 foot = stand; float R = Rail; if (o.z < -0.5f) foot.z = -(R - 0.15f); else foot.x = R - 0.15f; foot += Vector3.Cross(Vector3.up, o) * 0.35f; rod = GameKit.Render(Game.Root, "fishing rod", rodMesh, GameKit.Mat(new Color(0.10f, 0.12f, 0.14f), 0.6f, key: "rod")).transform; rod.SetPositionAndRotation(foot, Quaternion.LookRotation(o));
        bob = GameKit.Render(Game.Root, "float", GameKit.Prim(PrimitiveType.Sphere), GameKit.Mat(new Color(0.92f, 0.16f, 0.08f), 0.5f, key: "float"), false).transform; bob.localScale = Vector3.one * 0.16f; bob.position = sea0;
    }
    void Pack() { if (rod) Object.Destroy(rod.gameObject); if (bob) Object.Destroy(bob.gameObject); rod = bob = null; Hud.Reel(false); }
    public override void Tick(Player p, float dt)
    {
        if (step == Step.Go) { if (!p.car && Quay(p.transform.position, out _)) { step = Step.Ready; Jobs.Guide(null); } return; } if (step == Step.Ready) { idle += dt; if (idle > 240f || !Quay(p.transform.position, out _) && idle > 20f) Jobs.Stop(caught > 0 ? caught + (caught == 1 ? " fish" : " fish") + " sold for $" + Mathf.RoundToInt(sum) : null, caught > 0); return; } idle = 0f;
        if (p.car || p.body.Ragdolled || (p.transform.position - stand).sqrMagnitude > 9f) { Pack(); step = Step.Ready; Hud.Toast("You left the rod: the line is lost", Hud.Note.Bad); return; } float wave = Mathf.Sin(Time.time * 1.9f) * 0.05f; t -= dt; var kb = Keyboard.current; bool hold = kb != null && kb.eKey.isPressed;
        switch (step)
        {
            case Step.Wait: if (bob) bob.position = sea0 + Vector3.up * wave; if (t <= 0f) { step = Step.Bite; t = 1.1f; Synth.At(Synth.Noise("gulp", 0.13f, 1f, 420f), sea0, 1f, 0.8f, 6f, 60f); Synth.Play2D(Synth.Tinkle(), 0.35f); } break;
            case Step.Bite: if (bob) bob.position = sea0 + Vector3.down * 0.28f; if (t <= 0f) { Pack(); step = Step.Ready; Hud.Toast("Gone, and the bait with it"); } break;
            case Step.Fight:
                float heavy = Mathf.InverseLerp(0.3f, 7f, kg), jerk = Mathf.PerlinNoise(seed + Time.time * (1.1f + heavy), 0.5f) - 0.42f; pull = Mathf.Clamp(pull + ((hold ? 0.62f : -0.66f) + jerk * (0.9f + heavy * 1.3f)) * dt, -0.05f, 1.05f); bool right = pull > 0.25f && pull < 0.75f; done = Mathf.Clamp01(done + (right ? 0.20f - heavy * 0.09f : pull > 0.1f ? 0.05f : -0.12f) * dt); slack = pull < 0.06f ? slack + dt : 0f; Hud.Reel(true, pull, done); if (bob) bob.position = Vector3.Lerp(sea0, stand + (sea0 - stand).normalized * 2.4f + Vector3.up * (sea0.y - stand.y), done) + Vector3.up * wave;
                if (pull >= 1f) { Pack(); step = Step.Ready; Hud.Toast("The line has snapped", Hud.Note.Bad); return; } if (slack > 1.1f) { Pack(); step = Step.Ready; Hud.Toast("It shook off the hook", Hud.Note.Bad); return; } if (done < 1f) return; Pack(); step = Step.Ready; var f = sea[fish];
                if (f.perKg <= 0f) { Hud.Toast("An old boot. The left one", Hud.Note.Info); return; } caught++; float money = kg * f.perKg * (1f + 0.15f * kind.Level); sum += money; string w = kg.ToString("0.0") + " kg"; p.Money += Mathf.Max(1, Mathf.RoundToInt(money)); Hud.Toast(f.name + ", " + w + ". Sold for $" + Mathf.Max(1, Mathf.RoundToInt(money)), Hud.Note.Money); if (caught % 3 == 0) Jobs.Credit(kind, 0.5f); break;
        }
    }
    public override string Goal(Player p) => step switch { Step.Go => "Go to the quay and cast your line", Step.Ready => "Cast the line with E" + (caught > 0 ? ". Sold so far: $" + Mathf.RoundToInt(sum) : ""), Step.Wait => "Wait for a bite", Step.Bite => "Strike!", _ => "Keep the strain in the green" };
    public override void End(bool well) => Pack();
}
