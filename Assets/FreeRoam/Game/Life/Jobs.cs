using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Work: what there is, how well he is known in each trade, what it pays, and the one job he is doing at the moment. The jobs themselves: JobsRound.cs (deliveries), JobsShift.cs (stall, parcel hub, litter),
// JobsWheels.cs (taxi, bus, cars), JobsField.cs (photographs, errands, fishing), JobsDark.cs (what nobody should see), JobsKitchen.cs (cook, bubble tea, tuition, post), JobsHands.cs (car wash, gardener, technician, night guard),
// JobsHigh.cs (window cleaner, crane, drone), JobsGuide.cs (tours). What they share: JobsKit.cs.
// Pay: about $25 to $45 for an hour of the game (two minutes) at the start; every step of reputation adds 40 % of that, so five steps make three times as much. The right clothes add a tenth, rain and heat their own bonus.
public abstract class Job
{
    public Jobs.Kind kind; readonly List<Interact.Spot> spots = new List<Interact.Spot>();
    public abstract bool Begin(Player p);              // false: not possible here and now (it says why itself)
    public abstract void Tick(Player p, float dt);     // every frame, but not while he is dead, under arrest or in a menu
    public abstract string Goal(Player p);             // the line at the top of the screen, asked for four times a second
    public virtual Human.Thing Carry => Human.Thing.None;   // what he has in his hands for it
    public virtual bool Holds => false;                     // his hands and feet are busy: he does not walk, the job reads the keys itself (JobKeys)
    public virtual bool View(Camera cam) => false;          // the job shows the picture (from a crane's cabin, from a drone)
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
        public string id, name, firm, note; public Ico icon; public bool grey; public string need; public int needLevel; public Func<Job> make; public int points, count; public float from, to = 24f; public PlaceKind? at; public string wear; public bool roof; public int hourly = 25;   // from, to: hours it can be started in; at: where one works; wear: the clothes that suit it; roof: under one, so the weather does not matter; hourly: what a beginner makes in an hour of the game
        public Kind Open(float a, float b) { from = a; to = b; return this; } public Kind At(PlaceKind k) { at = k; return this; } public Kind Wear(string w) { wear = w; return this; } public Kind Roof() { roof = true; return this; } public Kind Rate(int d) { hourly = d; return this; }
        public bool Hours { get { float h = DayNight.Hours; return from <= to ? h >= from && h < to : h >= from || h < to; } } public string When => from == 0f && to >= 24f ? "any time" : from.ToString("00") + ":00 to " + (to % 24f).ToString("00") + ":00";
        public bool Dressed { get { var p = Player.I; return wear != null && p && Gear.Outfits[Mathf.Clamp(p.gear.outfit, 0, Gear.Outfits.Length - 1)].name == wear; } }
       
        public int Level { get { int l = 0; foreach (int s in steps) if (points >= s) l++; return l; } } public float Pay => 1f + 0.4f * Level; public int Next { get { foreach (int s in steps) if (points < s) return s - points; return 0; } }
    }
    static readonly int[] steps = { 3, 8, 16, 28, 45 };
    static Kind K(string id, string name, string firm, Ico icon, string note, Func<Job> make, string need = null, int level = 0, bool grey = false) => new Kind { id = id, name = name, firm = firm, icon = icon, note = note, make = make, need = need, needLevel = level, grey = grey };
    public static readonly Kind[] All =
    {
        K("food", "Food delivery", "MakanDash", Ico.Food, "From the stall to the lift lobby while it is hot", () => new FoodJob()).At(PlaceKind.Hawker).Wear("Courier").Rate(24),
        K("runner", "Runner", "Swift Shoe Couriers", Ico.Run, "Papers between offices, on foot, against the clock", () => new RunnerJob()).At(PlaceKind.Office).Open(7f, 21f).Wear("Runner").Rate(30),
        K("stall", "Hawker stall", "By the shift", Ico.Cup, "Orders come in, you serve. A shift is two hours", () => new StallJob()).At(PlaceKind.Hawker).Open(6f, 23f).Wear("Kopitiam").Roof().Rate(18),
        K("cook", "Hawker cook", "By the shift", Ico.Flame, "Rice, noodles, wok: every dish in the right order, and nothing burnt", () => new CookJob(), "stall", 1).At(PlaceKind.Hawker).Open(6f, 23f).Wear("Kopitiam").Roof().Rate(24),
        K("tea", "Bubble tea", "Pearl & Leaf", Ico.Cup, "Pour to the line, the right sugar, shake, seal. A stand outside the mall", () => new TeaJob()).At(PlaceKind.Mall).Open(10f, 22f).Rate(20),
        K("sort", "Parcel hub", "Kampong Parcel", Ico.Box, "Every parcel down the right chute. Two hours a shift", () => new SortJob()).At(PlaceKind.Depot).Roof().Rate(17),
        K("post", "Postal worker", "Lion City Post", Ico.Mail, "The day's letters into the right letterboxes, under the blocks", () => new PostJob()).At(PlaceKind.Flats).Open(7f, 19f).Wear("Courier").Roof().Rate(22),
        K("wash", "Car wash", "By the car", Ico.Car, "Foam on, dirt off, rinse. Three cars a shift, and the owner looks closely", () => new WashJob()).At(PlaceKind.Workshop).Open(7f, 21f).Rate(24),
        K("clean", "Clean streets", "Town council", Ico.Tree, "Pick up what others dropped", () => new CleanJob()).Wear("Site worker").Rate(22),
        K("garden", "Landscape gardener", "Town council", Ico.Tree, "Shrubs for the green strip along the road: dig, plant, water", () => new GardenJob()).Open(7f, 19f).Wear("Site worker").Rate(26),
        K("photo", "Photographer", "Lorong Magazine", Ico.Camera, "Three pictures of the city for the next issue", () => new PhotoJob()).Open(6.5f, 22f).Rate(28),
        K("guide", "Tour guide", "Two Rivers Walks", Ico.Eye, "Three sights, four guests. Keep them together and know your city", () => new GuideJob()).Open(8f, 20f).Rate(30),
        K("tutor", "Tuition teacher", "Bright Star Tuition", Ico.School, "Quick questions at the kitchen table. You should know the answers", () => new TutorJob()).At(PlaceKind.Flats).Open(9f, 22f).Wear("Office").Roof().Rate(28),
        K("guard", "Night guard", "Watchful Eye Security", Ico.Shield, "Round the building with a torch: scan the tags, look into what is not right", () => new GuardJob()).At(PlaceKind.Office).Open(20f, 6f).Wear("All black").Rate(27),
        K("aircon", "Air-con technician", "Cool Breeze Services", Ico.Wrench, "Up the ladder, read the gauges, find the fault, put it right", () => new AirconJob()).At(PlaceKind.Convenience).Open(8f, 21f).Wear("Site worker").Rate(32),
        K("window", "Window cleaner", "Clear View Facades", Ico.Eye, "In a gondola up the face of an office tower. Not in a high wind", () => new WindowJob(), "clean", 1).At(PlaceKind.Office).Open(7f, 19f).Wear("Site worker").Rate(36),
        K("drone", "Drone inspector", "Skyline Surveys", Ico.Camera, "Fly along a block, find the cracks and stains, take their pictures", () => new DroneJob(), "photo", 1).At(PlaceKind.Flats).Open(7f, 19f).Rate(38),
        K("crane", "Crane operator", "Port of Dockside", Ico.Box, "Containers onto trailers. The load swings, take your time", () => new CraneJob(), "sort", 1).Wear("Site worker").Rate(40),
        K("fish", "Fishing", "On the quay", Ico.Fish, "A rod, the sea, a fishmonger who pays by weight", () => new FishJob()).Rate(20),
        K("taxi", "Taxi driver", "Sampan Taxis", Ico.Car, "The company lends the car. Fares, tips, a bonus", () => new TaxiWork()).Rate(34),
        K("parcel", "Parcel round", "Kampong Parcel", Ico.Box, "A van full of parcels, door to door", () => new ParcelJob(), "food", 1).Open(7f, 22f).Wear("Courier").Rate(34),
        K("valet", "Car return", "KeyBack", Ico.Key, "Bring customers' cars to the workshop, without a scratch", () => new ValetJob(), "taxi", 1).At(PlaceKind.Workshop).Rate(34),
        K("bus", "Bus driver", "Dockside Depot", Ico.Bus, "A route, a timetable, sixty people behind you", () => new BusWork(), "taxi", 2).At(PlaceKind.Depot).Open(5f, 24f).Rate(40),
        K("errand", "Errands", "People you meet", Ico.Info, "Talk to people: somebody always needs something", null),
        K("steal", "Cars to order", "No name", Ico.Car, "A certain car, undamaged, to the quay at Dockside", () => new StealJob(), null, 0, true),
        K("package", "Sealed package", "No name", Ico.Bag, "From one bench to another. Not past an officer", () => new PackageJob(), null, 0, true),
    };
    public static Kind Of(string id) { foreach (var k in All) if (k.id == id) return k; return null; }

    public static Job Now { get; private set; } public static int Done; public static string Boost; public static int BoostDay;   // Done: tasks finished since the start; Boost: the trade that pays half as much again today
    static Vector3? goal; static float lostT; static bool wasOver; static readonly List<(string what, float d)> ledger = new List<(string, float)>(); static float ledgerHow; static int ledgerN, order;   // ledger: what this job has paid so far, for the slip at the end; order: how the app sorts
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Now = null; Done = 0; Boost = null; BoostDay = 0; goal = null; lostT = 0f; wasOver = false; ledger.Clear(); ledgerN = order = 0; signs.Clear(); signT = 0f; foreach (var k in All) k.points = k.count = 0; RestT = 0f; }

    public static void Init()
    {
        Talk.Requests.Add(ErrandJob.Ask); Interact.Finder(FishJob.Offer); Beacons.Init();
        SaveGame.Add("jobs", () => { var s = new StringBuilder(SaveGame.Row(Done, Boost ?? "", BoostDay)); foreach (var k in All) if (k.points > 0 || k.count > 0) s.Append('\n').Append(SaveGame.Row(k.id, k.points, k.count)); return s.ToString(); }, t =>
        { var l = t.Split('\n'); var f = SaveGame.Cells(l[0]); Done = SaveGame.I(f, 0); Boost = SaveGame.S(f, 1); BoostDay = SaveGame.I(f, 2); for (int i = 1; i < l.Length; i++) { var c = SaveGame.Cells(l[i]); var k = Of(SaveGame.S(c, 0)); if (k == null) continue; k.points = Mathf.Clamp(SaveGame.I(c, 1), 0, 999); k.count = Mathf.Max(0, SaveGame.I(c, 2)); } });
    }

    // ---------- starting and stopping ----------
    public static bool Open(Kind k) { if (k.need == null || Creative.On) return true; var n = Of(k.need); return n == null || n.Level >= k.needLevel; }
    // why not? null: it can start
    static string No(Kind k, Player p)
    {
        if (!p || p.body.Dead || Game.Over) return "Not now"; if (Now != null) return "Finish or end the job you have first"; if (k.make == null) return "Talk to people in the street"; if (!Open(k)) return "First " + Of(k.need).name.ToLowerInvariant() + ", level " + k.needLevel; if (!k.Hours) return "Work from " + k.When; if (Crime.Stars > 0) return "Not with the police after you"; if (Interiors.Inside != null) return "Go outside first"; if (Taxis.Busy || Rides.In) return "Finish your ride first"; return null;
    }
    public static bool Start(string id) => Start(Of(id)); public static bool Start(Kind k)
    {
        var p = Player.I; if (k == null) return false; string no = No(k, p); if (no != null) { Hud.Toast(no, Hud.Note.Bad); return false; } return Take(k, k.make());
    }
    public static bool Take(Kind k, Job j)
    {
        if (Now != null || !Player.I) return false; j.kind = k; bool ok = false; try { ok = j.Begin(Player.I); } catch (Exception e) { Debug.LogException(e); } if (!ok) { j.End(false); j.Clear(); Guide(null); return false; } Now = j; wasOver = false; ledger.Clear(); ledgerN = 0; if (k.wear != null && !k.Dressed && Player.I.gear.wardrobe.Contains(Array.FindIndex(Gear.Outfits, o => o.name == k.wear))) Hud.Toast("Your " + k.wear.ToLowerInvariant() + " clothes would earn you a tenth more here", Hud.Note.Info); Hud.Hint("job", "Tab", "Phone: the way again, or end the job"); return true;
    }
    public static void Stop(string why = null, bool well = false)
    {
        var j = Now; if (j == null) return; Now = null; try { j.End(well); } catch (Exception e) { Debug.LogException(e); } j.Clear(); JobPanel.Close(); if (ledger.Count > 0) { float s = 0f; foreach (var q in ledger) s += q.d; if (s > 0f && ledgerN > 1) JobPanel.Slip(j.kind, null, new List<(string, float)>(ledger), Mathf.RoundToInt(s), 1f); ledger.Clear(); } Guide(null); Beacons.Clear(); Hud.RushDraw(null); Hud.Finder(false); Hud.Reel(false); if (why != null) Hud.Toast(why, well ? Hud.Note.Good : Hud.Note.Info); RestT = Time.time + 20f;
    }
    public static float RestT;   // people do not ask for the next favour at once

    // ---------- pay ----------
    // dollars: what the work is worth at the start of a career; how: 0..1, how well it was done. Returns what was paid
    public static int Pay(Kind k, float dollars, float how, string what)
    {
        var p = Player.I; if (!p) return 0; bool boost = k.id == Boost && BoostDay == Days.Day; int d = Mathf.Max(0, Mathf.RoundToInt(dollars * k.Pay * (boost ? 1.5f : 1f) * (k.Dressed ? 1.1f : 1f))); p.Money += d; if (d > 0) { ledgerN++; int at = ledger.FindIndex(q => q.what == what); if (at >= 0) ledger[at] = (what, ledger[at].d + d); else if (ledger.Count < 9) ledger.Add((what, d)); else ledger[8] = ("Other", ledger[8].d + d); } Synth.Play2D(Synth.Click(), 0.4f); Hud.Toast(what + ": $" + d + (boost ? " (busy day)" : ""), Hud.Note.Money); Credit(k, how); return d;
    }
    // a piece of work with its parts written out: what it is worth at the start of a career, row by row; level, busy days and the right clothes are added here. Shows the slip and pays
    public static int Slip(Kind k, float how, string note, params (string what, float dollars)[] rows)
    {
        var p = Player.I; if (!p) return 0; var l = new List<(string, float)>(); float s = 0f; foreach (var r in rows) { if (Mathf.Abs(r.dollars) < 0.005f) continue; l.Add(r); s += r.dollars; } s = Mathf.Max(0f, s); void Extra(string n, float share) { if (share <= 0f || s <= 0f) return; float d = s * share; l.Add((n, d)); s += d; }
        Extra("Level " + k.Level, k.Pay - 1f); if (k.Id(Boost) && BoostDay == Days.Day) Extra("Busy day", 0.5f); if (k.Dressed) Extra("Dressed for the job", 0.1f); int sum = Mathf.RoundToInt(s); p.Money += sum; Synth.Play2D(Synth.Click(), 0.4f); Credit(k, how); JobPanel.Slip(k, note, l, sum, how); Hud.Toast(k.name + ": $" + sum, Hud.Note.Money); return sum;
    }
    static bool Id(this Kind k, string id) => k.id == id;
    public static void Credit(Kind k, float how)
    {
        int was = k.Level; k.count++; Done++; k.points += how > 0.75f ? 2 : how > 0.25f ? 1 : 0; if (k.Level > was) { Hud.Toast(k.firm + ": level " + k.Level + ". Your work pays " + Mathf.RoundToInt((k.Pay - 1f) * 100f) + "% more now", Hud.Note.Good); foreach (var o in All) if (o.need == k.id && o.needLevel == k.Level) Hud.Toast("New work in the jobs app: " + o.name.ToLowerInvariant(), Hud.Note.Good); } SaveGame.Soon();
    }
    public static void Blame(Kind k, int points = 1) { k.points = Mathf.Max(0, k.points - points); SaveGame.Soon(); }

    // ---------- the way ----------
    // where he has to go: marked on the map and with a light in the street. null: nowhere
    public static void Guide(Vector3? at, bool light = true) { if (at == null && goal.HasValue && Nav.Target.HasValue && (Nav.Target.Value - goal.Value).sqrMagnitude < 1f) Nav.Set(null); goal = at; lostT = 0f; var p = Player.I; if (at.HasValue && p) { Vector3 d = at.Value - Me(p); if (d.x * d.x + d.z * d.z > 20f * 20f) Nav.Set(at); else Nav.Set(null); } Beacons.Show(0, light ? at : null); }
    public static Vector3 Me(Player p) => p.Where;
    public static float Grid(Vector3 a, Vector3 b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.z - b.z);   // the way along the streets
    public static string Clock(float s) { int n = Mathf.Max(0, Mathf.CeilToInt(s)); return n / 60 + ":" + (n % 60).ToString("00"); }

    public static void Tick(Player p)
    {
        JobPanel.Tick(); Signs(p); var bring = Now == null || p.car ? Human.Thing.None : Now.Carry; if (bring == Human.Thing.None) bring = Weather.Hand(p); if (p.body.Holding != bring) p.body.Hold(bring);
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
    // how far the next place is where this work is done; below zero: anywhere
    static float Far(Kind k) { if (k.at == null) return -1f; var q = Nearest(Me(Player.I), k.at.Value); return q == null ? -1f : Grid(Me(Player.I), q.door); }
    static readonly string[] orders = { "Nearest first", "Best paid first", "What I know best first", "What I can start now" };
    public static void Offers(List<Phone.Line> l, bool grey)
    {
        if (grey && Now != null && Now.kind.grey) { l.Add(new Phone.Line { text = "Call it off", sub = Now.Goal(Player.I) ?? "", icon = Ico.Info, tint = Ui.Red, pick = () => { var k = Now?.kind; if (k != null) Blame(k); Stop("\"Pity. Do not make a habit of it.\""); Phone.Close(); } }); return; }
        var list = new List<Kind>(); foreach (var k in All) if (k.grey == grey) list.Add(k); if (!grey)
        {
            l.Add(new Phone.Line { text = orders[order], sub = "Press to sort another way", icon = Ico.Info, tint = Ui.Text, pick = () => order = (order + 1) % orders.Length }); var far = new Dictionary<Kind, float>(); foreach (var k in list) far[k] = Mathf.Max(0f, Far(k)); bool Ready(Kind k) => Open(k) && k.Hours && k.make != null; float Rank(Kind k) => order == 0 ? far[k] : order == 1 ? -k.hourly * k.Pay : order == 2 ? -k.points : Ready(k) ? far[k] : 1e6f; if (order == 3) list.RemoveAll(k => !Ready(k)); list.Sort((a, b) => { int c = Open(b).CompareTo(Open(a)); return c != 0 ? c : Rank(a).CompareTo(Rank(b)); });
        }
        foreach (var k in list)
        {
            var q = k; bool open = Open(k), hours = k.Hours; float d = grey ? -1f : Far(k); string where = d < 0f ? "" : ". " + GameSettings.Distance(d); l.Add(new Phone.Line { text = k.name, right = k.id == Boost && BoostDay == Days.Day ? "Pays x1.5" : k.make == null || grey ? k.Level > 0 ? "Level " + k.Level : "" : "$" + Mathf.RoundToInt(k.hourly * k.Pay) + "/h" + (k.Level > 0 ? ", L" + k.Level : ""), sub = !open ? "Needs " + Of(k.need).name.ToLowerInvariant() + ", level " + k.needLevel : !hours ? "Work from " + k.When : k.firm + where + ". " + k.note, icon = k.icon, off = !open || !hours, tint = open && hours ? (Color?)null : Ui.A(Ui.Text, 0.4f), pick = () => { if (q.make == null) { Hud.Toast("Talk to people in the street (E). Somebody always needs something."); Phone.Close(); return; } if (Start(q)) Phone.Close(); } });
        }
    }

    // ---------- boards at the doors: "Staff wanted" ----------
    // where a kind of work is done stands a board on the pavement; whoever reads it can start at once
    class Sign { public Kind k; public Place at; public Transform t; public Vector3 pos; public Interact.Spot spot; } static readonly List<Sign> signs = new List<Sign>(); static float signT; static bool signed;
    static void Signs(Player p)
    {
        if (Time.time < signT && signT < Time.time + 5f) return; signT = Time.time + 0.7f; Vector3 me = p.Where;
        if (signs.Count == 0)
        {   // two of each kind of work, at the places nearest to the middle of town
            var used = new Dictionary<Place, int>(); foreach (var k in All) { if (k.at == null || k.grey) continue; for (int n = 0; n < 2; n++) { Place best = null; float bd = float.MaxValue; foreach (var q in Places.All) { if (q.kind != k.at.Value || q.secret || Mathf.Abs(q.door.y) > 1.5f || signs.Exists(s => s.k == k && s.at == q) || used.TryGetValue(q, out int u) && u >= 3) continue; float d = q.door.sqrMagnitude; if (d < bd) { bd = d; best = q; } } if (best == null) break; used.TryGetValue(best, out int c); used[best] = c + 1; Vector3 side = Vector3.Cross(Vector3.up, best.outward), at = best.door + best.outward * 1.1f + side * (c == 0 ? 2.6f : c == 1 ? -2.6f : 3.7f); at.y = City.KERB; signs.Add(new Sign { k = k, at = best, pos = at }); } } if (signs.Count == 0) signs.Add(new Sign());
        }
        foreach (var s in signs)
        {
            if (s.k == null) continue; bool near = (s.pos - me).sqrMagnitude < 55f * 55f; if (near == (s.t != null)) continue; if (!near) { Interact.Remove(s.spot); s.spot = null; UnityEngine.Object.Destroy(s.t.gameObject); s.t = null; continue; } if (!Budget.Free) return; Budget.Use(); s.t = Board(s.pos, s.at.outward, s.k); var q = s; s.spot = Interact.Add(s.pos, 1.5f, () => Now != null ? "Staff wanted: " + q.k.name.ToLowerInvariant() : !Open(q.k) ? q.k.name + ": needs " + Of(q.k.need).name.ToLowerInvariant() + ", level " + q.k.needLevel : !q.k.Hours ? q.k.name + ", " + q.k.When : "Start work: " + q.k.name.ToLowerInvariant() + ", about $" + Mathf.RoundToInt(q.k.hourly * q.k.Pay) + " an hour", _ => Start(q.k), () => Interiors.Inside == null); return;
        }
    }
    static Transform Board(Vector3 at, Vector3 face, Kind k)
    {   // a folding board: two leaning plates in a wooden frame, hinged at the top, a chain between them lower down
        var t = Shape.Root("staff wanted", at, Quaternion.LookRotation(-face).eulerAngles.y); var wood = new Color(0.36f, 0.22f, 0.12f); foreach (int e in new[] { 0, 1 })
        {
            var side = new GameObject("side").transform; side.SetParent(t, false); side.localRotation = Quaternion.Euler(0f, e * 180f, 0f) * Quaternion.Euler(11f, 0f, 0f); side.localPosition = side.localRotation * new Vector3(0f, 0f, 0f) + Quaternion.Euler(0f, e * 180f, 0f) * new Vector3(0f, 0f, -0.19f);   // (the feet apart, the tops together)
            Shape.Part(side, "frame", wood, 0.25f, 0f, m => { foreach (int s in new[] { -1, 1 }) Shape.Rounded(m, new Vector3(s * 0.28f, 0.49f, 0f), new Vector3(0.045f, 0.98f, 0.028f), 0.007f); foreach (float y in new[] { 0.20f, 0.95f }) Shape.Rounded(m, new Vector3(0f, y, 0f), new Vector3(0.56f, 0.05f, 0.026f), 0.007f); });
            Shape.Part(side, "slate", new Color(0.03f, 0.032f, 0.035f), 0.18f, 0f, m => Shape.Rounded(m, new Vector3(0f, 0.575f, 0.002f), new Vector3(0.53f, 0.72f, 0.012f), 0.004f)); Shape.Part(side, "hinges", new Color(0.62f, 0.60f, 0.55f), 0.6f, 0.8f, m => { foreach (int s in new[] { -1, 1 }) { Shape.Tube(m, new Vector3(s * 0.2f - 0.03f, 0.985f, 0.004f), new Vector3(s * 0.2f + 0.03f, 0.985f, 0.004f), 0.008f); if (e == 0) Shape.Tube(m, new Vector3(s * 0.27f, 0.36f, 0.01f), new Vector3(s * 0.27f, 0.30f, 0.27f), 0.003f, 5); } });
            var mb = new GameKit.MB(); void Chalk(string s, float y, float cap, int row) => CityArt.Write(mb, s, row, new Vector3(0f, y, -0.0075f), Vector3.right, Vector3.back, cap, 0.50f); Chalk("STAFF WANTED", 0.845f, 0.075f, CityArt.YELLOW); var words = k.name.Split(' '); if (words.Length == 1 || k.name.Length < 9) Chalk(k.name, 0.64f, 0.11f, CityArt.BLACK); else for (int i = 0; i < words.Length && i < 3; i++) Chalk(words[i], 0.70f - i * 0.125f, 0.10f, CityArt.BLACK); Chalk("ASK HERE", 0.30f, 0.055f, CityArt.BLACK); GameKit.Render(side, "chalk", mb.ToMesh("chalk"), CityArt.Letters(false), false);
        }
        return t;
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
