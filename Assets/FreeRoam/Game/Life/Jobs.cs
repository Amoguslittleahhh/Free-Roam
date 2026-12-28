using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Work: what there is, how well he is known in each trade, what it pays, and the one job he is doing at the moment. The jobs themselves: JobsRound.cs (deliveries), JobsShift.cs (stall, parcel hub, litter),
// JobsWheels.cs (taxi, bus, cars), JobsField.cs (photographs, errands, fishing), JobsDark.cs (what nobody should see).
// Pay: about $60 to $150 for five minutes at the start; every step of reputation adds 40 % of that, so five steps make three times as much.
public abstract class Job
{
    public Jobs.Kind kind; readonly List<Interact.Spot> spots = new List<Interact.Spot>();
    public abstract bool Begin(Player p);              // false: not possible here and now (it says why itself)
    public abstract void Tick(Player p, float dt);     // every frame, but not while he is dead, under arrest or in a menu
    public abstract string Goal(Player p);             // the line at the top of the screen, asked for four times a second
    public virtual Human.Thing Carry => Human.Thing.None;   // what he has in his hands for it
    public virtual float Progress => -1f; public virtual void End(bool well) { } public virtual void Arrested(Player p) { }
    protected Interact.Spot Use(Vector3 at, float radius, string text, Action<Player> use, bool inCar = false, Transform on = null) { var s = Interact.Add(at, radius, text, use, null, on); s.inCar = inCar; spots.Add(s); return s; }
    protected Interact.Spot Use(Vector3 at, float radius, Func<string> text, Action<Player> use, Func<bool> when = null, Transform on = null) { var s = Interact.Add(at, radius, text, use, when, on); spots.Add(s); return s; }
    protected void Drop(Interact.Spot s) { if (s == null) return; Interact.Remove(s); spots.Remove(s); }
    public void Clear() { foreach (var s in spots) Interact.Remove(s); spots.Clear(); }
}

public static class Jobs
{
    public class Kind
    {
        public string id, name, firm, note; public Ico icon; public bool grey; public string need; public int needLevel; public Func<Job> make; public int points, count;
        public int Level { get { int l = 0; foreach (int s in steps) if (points >= s) l++; return l; } } public float Pay => 1f + 0.4f * Level; public int Next { get { foreach (int s in steps) if (points < s) return s - points; return 0; } }
    }
    static readonly int[] steps = { 3, 8, 16, 28, 45 };
    static Kind K(string id, string name, string firm, Ico icon, string note, Func<Job> make, string need = null, int level = 0, bool grey = false) => new Kind { id = id, name = name, firm = firm, icon = icon, note = note, make = make, need = need, needLevel = level, grey = grey };
    public static readonly Kind[] All =
    {
        K("food", "Food delivery", "MakanDash", Ico.Food, "From the stall to the lift lobby while it is hot", () => new FoodJob()),
        K("runner", "Runner", "Swift Shoe Couriers", Ico.Run, "Papers between offices, on foot, against the clock", () => new RunnerJob()),
        K("stall", "Hawker stall", "By the shift", Ico.Cup, "Orders come in, you serve. A shift is two hours", () => new StallJob()),
        K("sort", "Parcel hub", "Kampong Parcel", Ico.Box, "Every parcel down the right chute. Two hours a shift", () => new SortJob()),
        K("clean", "Clean streets", "Town council", Ico.Tree, "Pick up what others dropped", () => new CleanJob()),
        K("photo", "Photographer", "Lorong Magazine", Ico.Camera, "Three pictures of the city for the next issue", () => new PhotoJob()),
        K("fish", "Fishing", "On the quay", Ico.Fish, "A rod, the sea, a fishmonger who pays by weight", () => new FishJob()),
        K("taxi", "Taxi driver", "Sampan Taxis", Ico.Car, "The company lends the car. Fares, tips, a bonus", () => new TaxiWork()),
        K("parcel", "Parcel round", "Kampong Parcel", Ico.Box, "A van full of parcels, door to door", () => new ParcelJob(), "food", 1),
        K("valet", "Car return", "KeyBack", Ico.Key, "Bring customers' cars to the workshop, without a scratch", () => new ValetJob(), "taxi", 1),
        K("bus", "Bus driver", "Dockside Depot", Ico.Bus, "A route, a timetable, sixty people behind you", () => new BusWork(), "taxi", 2),
        K("errand", "Errands", "People you meet", Ico.Info, "Talk to people: somebody always needs something", null),
        K("steal", "Cars to order", "No name", Ico.Car, "A certain car, undamaged, to the quay at Dockside", () => new StealJob(), null, 0, true),
        K("package", "Sealed package", "No name", Ico.Bag, "From one bench to another. Not past an officer", () => new PackageJob(), null, 0, true),
    };
    public static Kind Of(string id) { foreach (var k in All) if (k.id == id) return k; return null; }

    public static Job Now { get; private set; } public static int Done; public static string Boost; public static int BoostDay;   // Done: tasks finished since the start; Boost: the trade that pays half as much again today
    static Vector3? goal; static float lostT; static bool wasOver; static Human.Thing brought;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Now = null; Done = 0; Boost = null; BoostDay = 0; goal = null; lostT = 0f; wasOver = false; brought = Human.Thing.None; foreach (var k in All) k.points = k.count = 0; RestT = 0f; }

    public static void Init()
    {
        Talk.Requests.Add(ErrandJob.Ask); Interact.Finder(FishJob.Offer); Beacons.Init();
        SaveGame.Add("jobs", () => { var s = new StringBuilder(SaveGame.Row(Done, Boost ?? "", BoostDay)); foreach (var k in All) if (k.points > 0 || k.count > 0) s.Append('\n').Append(SaveGame.Row(k.id, k.points, k.count)); return s.ToString(); }, t =>
        { var l = t.Split('\n'); var f = SaveGame.Cells(l[0]); Done = SaveGame.I(f, 0); Boost = SaveGame.S(f, 1); BoostDay = SaveGame.I(f, 2); for (int i = 1; i < l.Length; i++) { var c = SaveGame.Cells(l[i]); var k = Of(SaveGame.S(c, 0)); if (k == null) continue; k.points = Mathf.Clamp(SaveGame.I(c, 1), 0, 999); k.count = Mathf.Max(0, SaveGame.I(c, 2)); } });
    }

    // ---------- starting and stopping ----------
    public static bool Open(Kind k) { if (k.need == null) return true; var n = Of(k.need); return n == null || n.Level >= k.needLevel; }
    // why not? null: it can start
    static string No(Kind k, Player p)
    {
        if (!p || p.body.Dead || Game.Over) return "Not now"; if (Now != null) return "Finish or end the job you have first"; if (k.make == null) return "Talk to people in the street"; if (!Open(k)) return "First " + Of(k.need).name.ToLowerInvariant() + ", level " + k.needLevel; if (Crime.Stars > 0) return "Not with the police after you"; if (Interiors.Inside != null) return "Go outside first"; if (Taxis.Busy || Rides.In) return "Finish your ride first"; return null;
    }
    public static bool Start(string id) => Start(Of(id)); public static bool Start(Kind k)
    {
        var p = Player.I; if (k == null) return false; string no = No(k, p); if (no != null) { Hud.Toast(no, Hud.Note.Bad); return false; } return Take(k, k.make());
    }
    public static bool Take(Kind k, Job j)
    {
        if (Now != null || !Player.I) return false; j.kind = k; bool ok = false; try { ok = j.Begin(Player.I); } catch (Exception e) { Debug.LogException(e); } if (!ok) { j.End(false); j.Clear(); Guide(null); return false; } Now = j; wasOver = false; Hud.Hint("job", "Tab", "Phone: the way again, or end the job"); return true;
    }
    public static void Stop(string why = null, bool well = false)
    {
        var j = Now; if (j == null) return; Now = null; try { j.End(well); } catch (Exception e) { Debug.LogException(e); } j.Clear(); Guide(null); Beacons.Clear(); Hud.RushDraw(null); Hud.Finder(false); Hud.Reel(false); if (why != null) Hud.Toast(why, well ? Hud.Note.Good : Hud.Note.Info); RestT = Time.time + 20f;
    }
    public static float RestT;   // people do not ask for the next favour at once

    // ---------- pay ----------
    // dollars: what the work is worth at the start of a career; how: 0..1, how well it was done. Returns what was paid
    public static int Pay(Kind k, float dollars, float how, string what)
    {
        var p = Player.I; if (!p) return 0; bool boost = k.id == Boost && BoostDay == Days.Day; int d = Mathf.Max(0, Mathf.RoundToInt(dollars * k.Pay * (boost ? 1.5f : 1f))); p.Money += d; Synth.Play2D(Synth.Click(), 0.4f); Hud.Toast(what + ": $" + d + (boost ? " (busy day)" : ""), Hud.Note.Money); Credit(k, how); return d;
    }
    public static void Credit(Kind k, float how)
    {
        int was = k.Level; k.count++; Done++; k.points += how > 0.75f ? 2 : how > 0.25f ? 1 : 0; if (k.Level > was) { Hud.Toast(k.firm + ": level " + k.Level + ". Your work pays " + Mathf.RoundToInt((k.Pay - 1f) * 100f) + "% more now", Hud.Note.Good); foreach (var o in All) if (o.need == k.id && o.needLevel == k.Level) Hud.Toast("New work in the jobs app: " + o.name.ToLowerInvariant(), Hud.Note.Good); } SaveGame.Soon();
    }
    public static void Blame(Kind k, int points = 1) { k.points = Mathf.Max(0, k.points - points); SaveGame.Soon(); }

    // ---------- the way ----------
    // where he has to go: marked on the map and with a light in the street. null: nowhere
    public static void Guide(Vector3? at, bool light = true) { if (at == null && goal.HasValue && Nav.Target.HasValue && (Nav.Target.Value - goal.Value).sqrMagnitude < 1f) Nav.Set(null); goal = at; lostT = 0f; var p = Player.I; if (at.HasValue && p) { Vector3 d = at.Value - Me(p); if (d.x * d.x + d.z * d.z > 20f * 20f) Nav.Set(at); else Nav.Set(null); } Beacons.Show(0, light ? at : null); }
    public static Vector3 Me(Player p) => p.car ? p.car.transform.position : p.transform.position;
    public static float Grid(Vector3 a, Vector3 b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.z - b.z);   // the way along the streets
    public static string Clock(float s) { int n = Mathf.Max(0, Mathf.CeilToInt(s)); return n / 60 + ":" + (n % 60).ToString("00"); }

    public static void Tick(Player p)
    {
        var bring = Now == null || p.car ? Human.Thing.None : Now.Carry; if (bring != brought) { brought = bring; p.body.Hold(bring); }
        Beacons.Tick(p); GoalLine.Tick(p); if (Hud.MenuOpen) return; if (Now == null) { if (!Game.Over) Remind(p, Time.deltaTime); return; }
        if (Game.Over) { if (!wasOver) { wasOver = true; if (Game.WasBusted) { var j = Now; j.Arrested(p); } } return; }
        if (wasOver) { wasOver = false; if (Now == null) return; Hud.Toast("You still have a job: " + Now.kind.name.ToLowerInvariant(), Hud.Note.Info); if (goal.HasValue) Nav.Set(goal); }
        float dt = Time.deltaTime; if (dt <= 0f) return; var now = Now; try { now.Tick(p, dt); } catch (Exception e) { Debug.LogException(e); Stop("The job was called off"); return; }
        Remind(p, dt);
    }
    // he has cleared the mark, or been somewhere else first: shown again after a while
    static void Remind(Player p, float dt)
    {
        if (goal.HasValue && Nav.Target == null && (goal.Value - Me(p)).sqrMagnitude > 45f * 45f) { lostT += dt; if (lostT > 3f) { lostT = 0f; Nav.Set(goal); } } else lostT = 0f;
    }

    // ---------- the jobs app ----------
    public static void List(List<Phone.Line> l)
    {
        if (Now != null)
        {
            var j = Now; l.Add(new Phone.Line { text = j.kind.name, sub = j.Goal(Player.I) ?? "", icon = j.kind.icon, tint = Ui.Green }); if (goal.HasValue) l.Add(new Phone.Line { text = "Show me the way", icon = Ico.Pin, pick = () => { if (goal.HasValue) Nav.Set(goal); Phone.Close(); } }); l.Add(new Phone.Line { text = "End this job", sub = "What you have earned so far is yours", icon = Ico.Info, tint = Ui.Red, pick = () => { Stop("Job ended"); Phone.Close(); } }); return;
        }
        Offers(l, false);
    }
    public static void Offers(List<Phone.Line> l, bool grey)
    {
        if (grey && Now != null && Now.kind.grey) { l.Add(new Phone.Line { text = "Call it off", sub = Now.Goal(Player.I) ?? "", icon = Ico.Info, tint = Ui.Red, pick = () => { var k = Now?.kind; if (k != null) Blame(k); Stop("\"Pity. Do not make a habit of it.\""); Phone.Close(); } }); return; }
        foreach (var k in All)
        {
            if (k.grey != grey) continue; var q = k; bool open = Open(k); int lv = k.Level; string stars = lv > 0 ? "Level " + lv : ""; l.Add(new Phone.Line { text = k.name, right = k.id == Boost && BoostDay == Days.Day ? "Pays x1.5" : stars, sub = open ? k.firm + ". " + k.note : "Needs " + Of(k.need).name.ToLowerInvariant() + ", level " + k.needLevel, icon = k.icon, off = !open, tint = open ? (Color?)null : Ui.A(Ui.Text, 0.4f), pick = () => { if (q.make == null) { Hud.Toast("Talk to people in the street (E). Somebody always needs something."); Phone.Close(); return; } if (Start(q)) Phone.Close(); } });
        }
    }
    // every morning one trade is short of people
    public static void Morning()
    {
        if (Days.Day % 2 == 1) { Boost = null; return; } var open = new List<Kind>(); foreach (var k in All) if (!k.grey && k.make != null && k.id != "fish" && Open(k)) open.Add(k); if (open.Count == 0) return; var c = open[UnityEngine.Random.Range(0, open.Count)]; Boost = c.id; BoostDay = Days.Day; Phone.Mail(c.firm, c.name + ": we are short of people today. Everything pays half as much again until midnight.", () => { Start(c); Phone.Close(); });
    }

    // ---------- finding places ----------
    static readonly List<Place> fit = new List<Place>();
    // one of these kinds, so far away along the streets; the nearest one beyond the lower limit when there is none in between. Never a place nobody can walk up to
    public static Place Pick(Vector3 from, float lo, float hi, Place not, params PlaceKind[] kinds)
    {
        fit.Clear(); Place near = null; float nd = float.MaxValue; foreach (var q in Places.All) { if (q == not || q.secret || q.kind == PlaceKind.Camp || Array.IndexOf(kinds, q.kind) < 0 || Mathf.Abs(q.door.y) > 1.5f) continue; float d = Grid(from, q.door); if (d < lo) continue; if (d <= hi) fit.Add(q); if (d < nd) { nd = d; near = q; } }
        return fit.Count > 0 ? fit[UnityEngine.Random.Range(0, fit.Count)] : near;
    }
    public static Place Nearest(Vector3 from, params PlaceKind[] kinds) { Place best = null; float bd = float.MaxValue; foreach (var q in Places.All) { if (q.secret || Array.IndexOf(kinds, q.kind) < 0) continue; float d = Grid(from, q.door); if (d < bd) { bd = d; best = q; } } return best; }
    // where things are collected and handed over, and from how near. At a door one can go in by, it is a step to the street side of it: at the door itself E means going in
    public static Vector3 Counter(Place q) => q.open ? q.counter : Interiors.CanEnter(q) ? q.door + q.outward * 1.9f : q.door; public static float Reach(Place q) => q.open ? 4.4f : Interiors.CanEnter(q) ? 1.9f : 3.4f;
    public static Address Flat(Place q) => new Address { place = q, floor = UnityEngine.Random.Range(2, Mathf.Max(3, q.floors + 1)), unit = UnityEngine.Random.Range(0, Homes.PerFloor) };
    // is he on the storey of this flat? (only where one can go up)
    public static bool Upstairs(Address a) => Interiors.Inside != null && Interiors.Inside == a.place && Interiors.Floor + 1 == a.floor;   // (addresses count the ground floor as 1, the rooms as 0)
    static readonly string[] names = { "Tan", "Lim", "Mdm Lee", "Priya", "Hafiz", "Uncle Ong", "Mei Ling", "Kumar", "Aisyah", "Auntie Rose", "Wei Jie", "Farah", "Daniel", "Siew Hoon", "Raju", "Nicole", "Boon Kiat", "Nurul", "Jia Yi", "Azman" };
    public static string Name() => names[UnityEngine.Random.Range(0, names.Length)];
    // carefulness: a hard knock in the car or a fall on the way
    public static bool Knocked(Player p, ref float at) { if (Time.time - at < 1.5f) return false; if (p.car && Time.time - p.car.LastHit < 0.25f && p.car.LastBlow > 9f || p.body.Ragdolled) { at = Time.time; return true; } return false; }
}

// The line at the top of the screen: one writer at a time. A taxi ride writes its own; then the job, then the tutorial.
public static class GoalLine
{
    static float next; static bool mine;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { next = 0f; mine = false; }
    public static void Tick(Player p)
    {
        if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.25f; if (Taxis.Riding) { mine = false; return; } string s = null; float f = -1f; if (!Game.Over) { if (Jobs.Now != null) try { s = Jobs.Now.Goal(p); f = Jobs.Now.Progress; } catch (Exception) { s = null; } else s = Tutorial.Goal(p, out f); }
        if (string.IsNullOrEmpty(s)) { if (mine) { mine = false; Hud.Goal(null); } return; } mine = true; Hud.Goal(s, f);
    }
}

// Slim posts of light with an arrow over the spot that is meant; seen from far away, wider the further off they are. One mesh, one material, no shadows, no lamps.
public static class Beacons
{
    class Post { public Transform root, arrow; public MeshRenderer a, b; public Vector3 at; public bool on; }
    static readonly List<Post> posts = new List<Post>(); static Mesh post, tip; static Material glow; static Transform root;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { posts.Clear(); post = tip = null; glow = null; root = null; }
    public static void Init()
    {
        root = new GameObject("beacons").transform; root.SetParent(Game.Root, false); glow = GameKit.Glow(new Color(0.9f, 0.55f, 0.1f), new Color(1f, 0.55f, 0.10f) * 2.2f); glow.name = "beacon"; var m = new GameKit.MB(); m.Cylinder(new Vector3(0f, 3.4f, 0f), new Vector3(0f, 16f, 0f), 0.045f, 0.02f, 6, false);
        for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10f, b = (i + 1) * Mathf.PI / 10f; Vector3 P(float t, float r) => new Vector3(Mathf.Cos(t) * r, 0.03f, Mathf.Sin(t) * r); m.Quad(P(a, 0.62f), P(b, 0.62f), P(b, 0.76f), P(a, 0.76f), Vector3.up, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); m.Quad(P(a, 0.76f), P(b, 0.76f), P(b, 0.62f), P(a, 0.62f), Vector3.up, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); }
        post = m.ToMesh("beacon"); var t2 = new GameKit.MB(); t2.Cylinder(new Vector3(0f, -0.22f, 0f), new Vector3(0f, 0.22f, 0f), 0.001f, 0.20f, 4); tip = t2.ToMesh("beacon arrow");
    }
    public static void Show(int i, Vector3? at)
    {
        while (posts.Count <= i) { var p = new Post { root = new GameObject("beacon").transform }; p.root.SetParent(root, false); p.a = GameKit.Render(p.root, "post", post, glow, false).GetComponent<MeshRenderer>(); p.b = GameKit.Render(p.root, "arrow", tip, glow, false).GetComponent<MeshRenderer>(); p.arrow = p.b.transform; p.a.receiveShadows = p.b.receiveShadows = false; p.root.gameObject.SetActive(false); posts.Add(p); }
        var q = posts[i]; q.on = at.HasValue; if (at.HasValue) { q.at = at.Value; q.root.position = q.at; } q.root.gameObject.SetActive(q.on);
    }
    public static void Clear() { for (int i = 0; i < posts.Count; i++) if (posts[i].on) Show(i, null); }
    public static void Tick(Player p)
    {
        if (posts.Count == 0) return; Vector3 me = Jobs.Me(p); bool inside = Interiors.Inside != null; float bob = Mathf.Sin(Time.time * 2.6f) * 0.10f, turn = Time.time * 70f;
        for (int i = 0; i < posts.Count; i++)
        {
            var q = posts[i]; if (!q.on) continue; if (!q.root) { q.on = false; continue; } float d = new Vector2(q.at.x - me.x, q.at.z - me.z).magnitude; bool show = !inside && d > 1.2f; if (q.a.enabled != show) q.a.enabled = q.b.enabled = show; if (!show) continue; float k = Mathf.Clamp(d / 30f, 1f, 9f); q.a.transform.localScale = new Vector3(Mathf.Min(k, 5f), 1f + (k - 1f) * 0.25f, Mathf.Min(k, 5f)); float s = Mathf.Clamp(d / 14f, 1f, 6f); q.arrow.localPosition = new Vector3(0f, 2.5f + bob + (s - 1f) * 0.35f, 0f); q.arrow.localScale = Vector3.one * s; q.arrow.localRotation = Quaternion.Euler(0f, turn, 0f);
        }
    }
}
