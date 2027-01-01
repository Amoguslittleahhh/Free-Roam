using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Rnd = System.Random;

// Test tool: plays the game by itself, at random but repeatable by its seed, with keys, shops, the phone, jobs, cars, police, sleep and saving, and looks every moment whether something is as it never may be.
//   SimPlayer.Begin(seed, seconds of play, "mix" or one task)   writes _work/sim/<seed>_<task>.txt; SimPlayer.Status tells how far it is.  It only ever saves into the test file (SaveGame.Dbg).
public static class SimPlayer
{
    const BindingFlags BF = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static object Get(object o, string f) { var t = o as Type ?? o.GetType(); object on = o is Type ? null : o; for (; t != null; t = t.BaseType) { var x = t.GetField(f, BF); if (x != null) return x.GetValue(x.IsStatic ? null : on); var q = t.GetProperty(f, BF); if (q != null) return q.GetValue(on); } throw new Exception("no field " + f); }
    static void Set(object o, string f, object v) { var t = o as Type ?? o.GetType(); object on = o is Type ? null : o; for (; t != null; t = t.BaseType) { var x = t.GetField(f, BF); if (x != null) { x.SetValue(x.IsStatic ? null : on, v); return; } } throw new Exception("no field " + f); }
    static object Call(object o, string m, params object[] a) { var t = o as Type ?? o.GetType(); object on = o is Type ? null : o; for (; t != null; t = t.BaseType) foreach (var x in t.GetMethods(BF)) if (x.Name == m && x.GetParameters().Length == a.Length) return x.Invoke(x.IsStatic ? null : on, a); throw new Exception("no method " + m); }

    static Rnd r; static float left, taskT, stepT, wait; static int frame, seedNo; static string file, only, task = ""; static bool on; static readonly List<string> acts = new List<string>(); static readonly Dictionary<string, int> found = new Dictionary<string, int>(); static readonly Dictionary<string, int> count = new Dictionary<string, int>(); static IEnumerator run;
    public static string Status => (on ? "running" : "idle") + " task " + task + " left " + left.ToString("0") + " found " + found.Count + " | " + string.Join(", ", count.OrderBy(k => k.Key).Select(k => k.Key + " " + k.Value));
    public static bool On => on;
    static void Did(string s) { acts.Add(Time.time.ToString("0.0") + " " + s); if (acts.Count > 26) acts.RemoveAt(0); }
    static void Tell(string key, string more)
    {
        found.TryGetValue(key, out int n); found[key] = n + 1; if (n >= 2) return; var p = Player.I; string where = p ? p.transform.position.ToString("0.0") + " inside " + (Interiors.Inside != null ? Interiors.Inside.name + " floor " + Interiors.Floor : "-") + " car " + (p.car ? p.car.name : "-") + " page " + Hud.Open + " stars " + Crime.Stars + " job " + (Jobs.Now != null ? Jobs.Now.kind.id : "-") : "";
        File.AppendAllText(file, "### " + key + "\n" + more + "\n    at " + where + "\n    before: " + string.Join("; ", acts) + "\n\n");
    }
    public static string Begin(int seed, float seconds, string what = "mix")
    {
        if (!Application.isPlaying || !Player.I) return "not playing"; SaveGame.Dbg = true; Set(typeof(Hud), "hands", (bool?)false); r = new Rnd(seed); UnityEngine.Random.InitState(seed); seedNo = seed; left = seconds; only = what; found.Clear(); count.Clear(); acts.Clear(); file = "_work/sim/" + seed + "_" + what + ".txt"; Directory.CreateDirectory("_work/sim"); File.WriteAllText(file, "");
        if (Hud.Open != Hud.Page.None) Hud.I.Show(Hud.Page.None); if (!SaveGame.Playing) { SaveGame.Begin(); Homes.Give(); } Set(typeof(Tutorial), "resting", true); Player.I.Money = 8000; run = null; on = true; frame = -1; Application.logMessageReceived -= Log; Application.logMessageReceived += Log; EditorApplication.update -= Tick; EditorApplication.update += Tick; Time.captureDeltaTime = 1f / 30f; return "started";
    }
    public static string End() { on = false; EditorApplication.update -= Tick; Application.logMessageReceived -= Log; Time.captureDeltaTime = 0f; Keys(); var s = new StringBuilder("\n==== " + Status + "\n"); foreach (var k in found.OrderByDescending(x => x.Value)) s.Append(k.Value + " x " + k.Key + "\n"); if (file != null) File.AppendAllText(file, s.ToString()); return s.ToString(); }
    static void Log(string m, string st, LogType t)
    {
        if (t != LogType.Exception && t != LogType.Error && t != LogType.Assert) return; if (m.Contains("Curl error") || m.Contains("TrimDiskCache")) return; string first = (st ?? "").Split('\n').FirstOrDefault(l => l.Contains("Assets/") && !l.Contains("SimPlayer")) ?? (st ?? "").Split('\n')[0]; Tell("LOG " + m.Split('\n')[0] + " @ " + first.Trim(), st);
    }

    // ---------- hands ----------
    static float R(float a, float b) => a + (float)r.NextDouble() * (b - a); static bool P(float p) => r.NextDouble() < p; static T Any<T>(IList<T> l) => l[r.Next(l.Count)];
    static void Keys(params Key[] k) { var kb = Keyboard.current; if (kb != null) InputSystem.QueueStateEvent(kb, new KeyboardState(k)); }
    static void Mouse(Vector2 d, bool l = false, bool rt = false) { var m = UnityEngine.InputSystem.Mouse.current; if (m == null) return; var s = new MouseState { delta = d, position = new Vector2(400, 300) }; if (l) s = s.WithButton(MouseButton.Left); if (rt) s = s.WithButton(MouseButton.Right); InputSystem.QueueStateEvent(m, s); }
    static IEnumerator Wait(float s) { float t = 0f; while (t < s) { t += 1f / 30f; yield return null; } }
    static IEnumerator Press(Key k, float s = 0.1f) { Did("key " + k); Keys(k); yield return Wait(s); Keys(); yield return Wait(0.1f); }
    static bool Free => Hud.Open == Hud.Page.None && !Hud.Fading && !Game.Over && !Player.I.body.Dead && !Player.I.body.Ragdolled && !Interiors.Busy;
    static void Look(Vector3 at) { var p = Player.I; Vector3 d = at - (p.transform.position + Vector3.up * 1.6f); Set(p, "yaw", Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); Set(p, "pitch", Mathf.Clamp(-Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg, -70f, 80f)); }
    static void To(Vector3 at, float yaw = 0f) { var p = Player.I; if (Interiors.Inside != null) Interiors.Leave(); if (Rides.In) Rides.Leave(); p.MoveTo(at + Vector3.up * 0.2f, yaw); Did("put at " + at.ToString("0")); }
    static void Door(Place q) { To(Interiors.DoorOf(q) + q.outward * 0.4f, Quaternion.LookRotation(-q.outward).eulerAngles.y); Did("door of " + q.name); }
    static Place Some(params PlaceKind[] k) => Any(Places.All.Where(q => k.Length == 0 || k.Contains(q.kind)).ToList());

    // ---------- pages: what a click on a button does ----------
    static bool Page()
    {
        var I = Hud.I; switch (Hud.Open)
        {
            case Hud.Page.List:
            {
                var f = Get(I, "listOffers") as Func<List<Hud.Offer>>; var names = Get(I, "listNames") as string[]; if (names != null && P(0.2f)) { int k = r.Next(names.Length); Did("section " + names[k]); (Get(I, "listPick") as Action<int>)(k); return true; } var l = f?.Invoke()?.Where(o => o.enabled).ToList(); if (l == null || l.Count == 0 || P(0.12f)) { Did("leave the list"); I.Show(Hud.Page.None); return true; }
                var q = Any(l); Did("offer \"" + q.name + "\" " + q.price); int m = Player.I.Money; q.pick?.Invoke(); if (q.close) I.Show(Hud.Page.None); else if (Hud.Open == Hud.Page.List) Call(I, "FillList"); return true;
            }
            case Hud.Page.Guns:
            {
                var f = Get(I, "shopStock") as Func<int, List<Hud.Ware>>; var names = Get(I, "shopNames") as string[]; if (names != null && P(0.25f)) { Set(I, "shopTab", r.Next(names.Length)); Call(I, "OpenShop"); return true; } var l = f?.Invoke((int)Get(I, "shopTab")); if (l == null || l.Count == 0 || P(0.15f)) { Did("leave the shop"); I.Show(Hud.Page.None); return true; }
                var w = Any(l); var ds = w.deals.Where(d => d.can && Purse.Can(d.cents)).ToList(); if (ds.Count == 0) return true; var q = Any(ds); Did("deal \"" + w.name + ": " + q.label + "\""); long had = Purse.Have; q.act?.Invoke(); if (q.cents > 0 && Purse.Have > had - q.cents + 0) Tell("a deal did not cost what it says", w.name + ": " + q.label + " " + q.cents + " had " + had + " has " + Purse.Have); if (Hud.Open == Hud.Page.Guns) Call(I, "OpenShop"); return true;
            }
            case Hud.Page.Form: { var q = Get(I, "paper") as Hud.Paper; if (q == null) { Tell("a form without a paper", ""); I.Show(Hud.Page.None); return true; } var ok = Enumerable.Range(0, q.picks.Count).Where(i => q.picks[i].enabled).ToList(); int k = Any(ok); Did("form " + q.title + ": " + q.picks[k].label); Call(typeof(Hud), "Answer", k); return true; }
            case Hud.Page.None: return false;
            default: Did("close " + Hud.Open); I.Show(Hud.Page.None); return true;
        }
    }

    // ---------- tasks ----------
    static readonly Key[] monkey = { Key.W, Key.W, Key.W, Key.W, Key.A, Key.D, Key.S, Key.Space, Key.LeftShift, Key.LeftCtrl, Key.E, Key.E, Key.F, Key.V, Key.Q, Key.R, Key.J, Key.X, Key.C, Key.B, Key.H, Key.G, Key.Tab, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Backspace, Key.UpArrow, Key.DownArrow, Key.I, Key.M, Key.Escape, Key.LeftAlt, Key.Enter };
    static IEnumerator Monkey(float secs, bool violent)
    {
        float t = 0f; while (t < secs) { int n = r.Next(1, 4); var k = new Key[n]; for (int i = 0; i < n; i++) k[i] = Any(monkey); if (P(0.6f)) k[0] = Key.W; Did("keys " + string.Join("+", k)); Keys(k); float s = R(0.05f, 0.9f); int f = Mathf.CeilToInt(s * 30f); Vector2 turn = new Vector2(R(-60, 60), R(-12, 12)); bool l = violent && P(0.3f), a = violent && P(0.2f); for (int i = 0; i < f; i++) { Mouse(turn, l, a); yield return null; } Keys(); Mouse(Vector2.zero); t += s; for (int i = 0; i < 3; i++) yield return null; if (Hud.Open != Hud.Page.None && P(0.8f)) { Page(); yield return Wait(0.1f); } }
    }
    static IEnumerator Shop()
    {
        var q = Any(Places.All.Where(x => Trade.Sells(x.kind)).ToList()); if (q.secret) q.known = true; var p = Player.I; if (p.Money < 3000) p.Money += r.Next(0, 9000); if (!P(0.2f) && p.arms.Cur != null && !p.arms.Cur.d.melee) p.Equip(0); if (P(0.8f)) p.gear.gunsHidden = true;
        Door(q); yield return Wait(0.3f); Did("shop " + q.name); Trade.Open(q); yield return Wait(0.2f); for (int i = 0; i < 14 && Hud.Open != Hud.Page.None; i++) { Page(); yield return Wait(0.1f); while (Hud.Fading) yield return null; } if (Hud.Open != Hud.Page.None) Hud.I.Show(Hud.Page.None);
    }
    static IEnumerator Home()
    {
        if (!Homes.Mine.Real) yield break; Door(Homes.Mine.place); yield return Wait(0.2f); Did("home"); if (Interiors.CanEnter(Homes.Mine.place) && !Household.Locked) { Interiors.Go(Homes.Mine.place, Homes.Mine.floor - 1, Homes.Mine.unit); yield return Wait(2f); if (!Interiors.AtHome) Tell("not at home after going in", ""); } var what = r.Next(4); Did("furniture " + what); (what == 0 ? HomeSpots.Bed : what == 1 ? HomeSpots.Fridge : what == 2 ? HomeSpots.Wardrobe : HomeSpots.Safe)?.Invoke(Player.I); for (int i = 0; i < 9 && Hud.Open != Hud.Page.None; i++) { Page(); yield return Wait(0.1f); while (Hud.Fading) yield return null; } if (Hud.Open != Hud.Page.None) Hud.I.Show(Hud.Page.None);
    }
    static IEnumerator Inside()
    {
        var q = Any(Places.All.Where(Interiors.CanEnter).ToList()); if (q.secret) q.known = true; Door(q); yield return Wait(0.2f); int fl = q.floors > 1 && P(0.6f) ? r.Next(q.floors) : 0; Did("enter " + q.name + " floor " + fl); if (fl > 0 && Shell.IsSlab(q)) Lifts.From(q, fl); else Interiors.Enter(q, fl); float t = 0f; while ((Interiors.Busy || Interiors.Inside != q) && t < 14f) { t += 1f / 30f; yield return null; }
        if (Interiors.Inside != q) { Tell("could not get in", q.name + " " + q.kind + " floor " + fl); yield break; } if (Interiors.Floor != fl && q.kind != PlaceKind.Mall) Tell("wrong storey", q.name + " wanted " + fl + " got " + Interiors.Floor); yield return Wait(0.5f);
        var spots = (Get(typeof(Interact), "spots") as List<Interact.Spot>).Where(s => !s.gone && (s.Pos - Player.I.transform.position).sqrMagnitude < 60f * 60f && Mathf.Abs(s.Pos.y - Player.I.transform.position.y) < 1.5f).ToList();
        for (int i = 0; i < 4 && spots.Count > 0 && Interiors.Inside == q; i++)
        {
            var s = Any(spots); if (s.gone) { spots.Remove(s); continue; } yield return WalkTo(s.Pos, s.radius * 0.8f, 8f + (s.Pos - Player.I.transform.position).magnitude * 1.1f); if (Interiors.Inside != q || !Free) break; Vector3 d = s.Pos - Player.I.transform.position; d.y = 0f; if (d.magnitude > s.radius + 0.2f) { Tell("cannot walk to something indoors: " + q.kind + " \"" + s.text() + "\"", q.name + " floor " + Interiors.Floor + " still " + d.magnitude.ToString("0.0") + " m away, spot " + s.Pos.ToString("0.0")); continue; }
            Did("use \"" + s.text() + "\""); yield return Press(Key.E); yield return Wait(0.3f); for (int k = 0; k < 6 && Hud.Open != Hud.Page.None; k++) { Page(); yield return Wait(0.1f); } if (Hud.Open != Hud.Page.None) Hud.I.Show(Hud.Page.None); t = 0f; while (Interiors.Busy && t < 14f) { t += 1f / 30f; yield return null; } if (Interiors.Busy) Tell("the building stays busy", q.name);
        }
    }
    static IEnumerator WalkTo(Vector3 to, float near, float secs)
    {
        var p = Player.I; float t = 0f; Vector3 was = p.transform.position; float stuck = 0f; while (t < secs) { if (!Free) { Keys(); yield break; } Vector3 d = to - p.transform.position; d.y = 0f; if (d.magnitude < near) break; Vector3 next = to; if (Interiors.Inside != null) Interiors.Path(p.transform.position, to, out next); Look(next + Vector3.up * 1.4f); Keys(Key.W, Key.LeftCtrl); stuck = (p.transform.position - was).magnitude < 0.01f ? stuck + 1f / 30f : 0f; was = p.transform.position; if (stuck > 2.5f) break; t += 1f / 30f; yield return null; } Keys(); yield return null; yield return null;
    }
    static IEnumerator Drive(bool wild)
    {
        var p = Player.I; if (!p.car) { var v = Vehicle.All.Where(x => x && !x.Wrecked && !x.Crushed && !(x.tank && x.driver) && (x.transform.position - p.transform.position).sqrMagnitude < 150f * 150f).OrderBy(_ => r.Next()).FirstOrDefault(); if (!v) yield break; To(v.DoorPoint); yield return Wait(0.15f); Did("take " + v.Title + (v.driver ? " with driver" : "")); yield return Press(Key.F); yield return Wait(1.3f); if (!p.car) yield break; }
        float t = 0f; while (t < R(8f, 25f) && p.car && Free) { var k = new List<Key> { P(0.85f) ? Key.W : Key.S }; if (P(wild ? 0.5f : 0.3f)) k.Add(P(0.5f) ? Key.A : Key.D); if (P(0.08f)) k.Add(Key.Space); if (P(0.05f)) k.Add(Key.H); Did("drive " + string.Join("+", k)); Keys(k.ToArray()); float s = R(0.2f, 1.6f); t += s; yield return Wait(s); } Keys(); if (p.car && P(0.6f)) { yield return Press(Key.F); yield return Wait(1f); }
    }
    static IEnumerator Crimes()
    {
        var p = Player.I; if (p.car) p.ExitCar(); var g = Any(Guns.All); if (!g.melee) { var s = p.arms.Give(g, 0); s.inMag = g.mag; int i = Ammo.Index(g.cal); Ammo.Add(i, 60); p.Equip(p.arms.slots.IndexOf(s)); } Did("armed with " + g.name); yield return Wait(1.2f); float t = 0f; while (t < R(4f, 14f) && Free) { var h = Peds.People.Where(x => x && !x.Dead && !x.Seated).OrderBy(x => (x.transform.position - p.transform.position).sqrMagnitude).FirstOrDefault(); if (h) Look(h.Center); Mouse(Vector2.zero, true, P(0.5f)); for (int i = 0; i < 6; i++) yield return null; Mouse(Vector2.zero); yield return null; if (P(0.3f)) Keys(Key.W); else if (P(0.2f)) Keys(Key.R); t += 0.25f; } Keys(); Mouse(Vector2.zero);
        int end = r.Next(5); if (end == 0 && Crime.Stars > 0) { yield return Press(Key.H); yield return Wait(12f); } else if (end == 1) { Did("dies"); p.body.Damage(500f, null); yield return Wait(1f); } else if (end == 2 && Crime.Stars > 0 && Free) { Did("busted"); Game.Busted(); yield return Wait(1f); } else if (end == 3) Crime.PayOff(Crime.Stars);
    }
    static IEnumerator Police() { int s = r.Next(1, 6); Did("wanted " + s); Crime.Alarm(Player.I.transform.position, s, 0.1f); yield return Wait(R(5f, 40f)); if (P(0.3f)) yield return Drive(true); if (P(0.3f)) yield return Inside(); if (P(0.5f)) { yield return Wait(R(5f, 30f)); } if (P(0.6f)) { Crime.Clear(); Did("search called off"); } }
    static IEnumerator PhoneTask() { Did("phone"); Phone.Open(); for (int i = 0; i < 12 && Phone.Up; i++) { int k = r.Next(Phone.ROWS); Did("phone " + Phone.Seen + " row " + k); Phone.Choose(k); yield return Wait(0.15f); if (P(0.15f)) yield return Press(Key.Backspace); if (P(0.2f)) yield return Press(Key.DownArrow); } Phone.Close(); if (Hud.Asking) yield return Press(Any(new[] { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 })); }
    static IEnumerator Chat()
    {
        var p = Player.I; if (p.car) p.ExitCar(); var h = Peds.People.Where(x => x && !x.Dead && !x.Seated && x.Walker && x.Walker.enabled).OrderBy(_ => r.Next()).FirstOrDefault(); if (!h) yield break; To(h.transform.position + h.transform.forward * 1.2f); yield return null; Look(h.HeadPos); Did("talk to " + (h.IsCop ? "officer" : h.Walker.who.name)); Call(typeof(Talk), "Open", h, p); for (int i = 0; i < 9 && Hud.Asking; i++) { yield return Wait(0.2f); int n = ((Array)Get(Hud.I, "answers"))?.Length ?? 0; if (n == 0) break; int k = r.Next(n); Did("answer " + (k + 1)); yield return Press(Key.Digit1 + k, 0.07f); }
    }
    static IEnumerator Sleep() { float h = R(0.5f, 40f); Did("skip " + h.ToString("0.0") + " h"); if (P(0.5f)) Trade.Sleep(h, 60f, 0.5f); else Days.Skip(h); yield return Wait(1.6f); }
    static IEnumerator Save()
    {
        var parts = Get(typeof(SaveGame), "parts") as IList; string A(object q, string f) => (Get(q, f) as Func<string>)(); var p = Player.I; if (p.car) p.ExitCar(); yield return Wait(0.3f); Crime.Clear(); if (!Free) yield break; var was = new Dictionary<string, string>(); SaveGame.Write(); foreach (var q in parts) was[(string)Get(q, "key")] = A(q, "get"); Did("save and load"); if (!SaveGame.Again()) { Tell("a saved game cannot be read", ""); yield break; }
        foreach (var q in parts) { string k = (string)Get(q, "key"), now = A(q, "get"); if (k == "at" || k == "clock") continue; if (now != was[k]) { var a = was[k].Split('\n'); var b = now.Split('\n'); string diff = ""; for (int i = 0; i < Mathf.Max(a.Length, b.Length); i++) { string x = i < a.Length ? a[i] : "(nothing)", y = i < b.Length ? b[i] : "(nothing)"; if (x != y) diff += "      was " + x.Replace('\t', '|') + "\n      now " + y.Replace('\t', '|') + "\n"; } Tell("loading changes \"" + k + "\"", diff); } } yield return Wait(0.3f);
    }
    static IEnumerator Ride()
    {
        int w = r.Next(3); if (w == 0) { var p = Player.I; if (p.car) p.ExitCar(); To(City.SidewalkPoint(City.Start.x0 * Vector3.right + City.Start.z0 * Vector3.forward, 5f, 200f, out _, out _)); yield return Wait(0.3f); Did("taxi"); if (!Taxis.Call(p.transform.position)) yield break; float t = 0f; while (t < 60f && Taxis.Busy && !Taxis.Riding) { if (Taxis.Cab && (string)Get(typeof(Taxis), "state").ToString() == "Waiting") { p.MoveTo(Taxis.Cab.RearDoor(false) + Vector3.up * 0.1f, 0f); yield return Wait(0.2f); yield return Press(Key.E); } t += 0.5f; yield return Wait(0.5f); } if (!Taxis.Riding) { Taxis.Cancel(); yield break; } t = 0f; while (t < 90f && Taxis.Riding) { if (Hud.Open != Hud.Page.None) Page(); if (P(0.05f)) { Did("skip"); yield return Press(Key.E); } if (P(0.02f)) yield return Press(Key.F); t += 0.3f; yield return Wait(0.3f); } if (Taxis.Riding) Tell("a taxi ride takes for ever", Taxis.Status); }
        else if (w == 1) { var b = Vehicle.All.FirstOrDefault(x => x && x.bus && x.Kinematic); if (!b) yield break; var runs = Get(typeof(Buses), "Runs") as IList; foreach (var x in runs) if ((Vehicle)Get(x, "v") == b) { float t = 0f; while (t < 70f && b && !(bool)Get(x, "open")) { t += 0.3f; if ((b.transform.position - Player.I.transform.position).sqrMagnitude > 900f) To(Peds.Flat(b.DoorPoint - b.transform.right * 3f)); yield return Wait(0.3f); } if (!b || !(bool)Get(x, "open")) yield break; Did("bus"); Call(typeof(Buses), "Enter", Player.I, x); yield return Wait(R(2f, 25f)); for (int i = 0; i < 40 && Rides.In; i++) { yield return Press(Any(new[] { Key.E, Key.W, Key.F, Key.V, Key.S })); yield return Wait(0.8f); } if (Rides.In) { Rides.Leave(); To(City.PlayerStart); } yield break; } }
        else { if (Metro.Stations.Count == 0) yield break; var st = Any(Metro.Stations); Did("mrt " + st.name); var pf = Any(st.sides); To(pf.top); yield return Wait(R(20f, 60f)); for (int i = 0; i < 20; i++) { yield return Monkey(1.5f, false); if (!Free) break; } To(City.PlayerStart); }
    }
    static IEnumerator Job()
    {
        var p = Player.I; if (Interiors.Inside != null || Rides.In) To(City.PlayerStart); Crime.Clear(); if (p.car) p.ExitCar(); yield return Wait(0.3f); foreach (var q in Jobs.All) q.points = Mathf.Max(q.points, r.Next(0, 50)); p.gear.rod = true; p.gear.hunger = 0.9f; if (p.arms.Cur != null && !p.arms.Cur.d.melee) p.Equip(0); var kinds = Jobs.All.Where(k => k.make != null).ToList(); var kind = Any(kinds); if (Jobs.Now == null) { To(City.SidewalkPoint(Vector3.zero, 5f, 450f, out _, out _)); yield return Wait(0.3f); Did("job " + kind.id); if (!Jobs.Start(kind)) { Did("not possible: " + kind.id); yield break; } }
        kind = Jobs.Now.kind; int done = Jobs.Done, money = p.Money; float t = 0f, limit = 150f; while (t < limit && Jobs.Now != null && Jobs.Done == done)
        {
            t += 0.4f; yield return Wait(0.4f); if (!Free) { if (Hud.Open != Hud.Page.None) Page(); continue; } var j = Jobs.Now; if (j == null) break; var goal = (Vector3?)Get(typeof(Jobs), "goal"); Vehicle want = null; if (j is TaxiWork) want = TaxiJob.Cab; else if (j is BusWork) want = BusJob.Bus; else if (j is ParcelJob) want = Get(j, "van") as Vehicle; else if (j is CarJob) want = Get(j, "car") as Vehicle;
            if (j is StealJob && !want) { var v = Vehicle.All.FirstOrDefault(x => x && x.type == (Vehicle.Type)Get(j, "want") && !x.Wrecked && !x.Keep) ?? Vehicle.Create(Traffic.Root, (Vehicle.Type)Get(j, "want"), City.Road(8) * Vector3.right + Vector3.forward * (City.Road(8) + 27f) + Vector3.right * 2f, 0f); if (v.driver) continue; p.EnterCar(v); yield return Wait(0.8f); continue; }
            if (want)
            {
                if (j is ParcelJob) { bool hand = (bool)Get(j, "hand"); var stops = Get(j, "stops") as IList; int at = (int)Get(j, "at"); if (at >= stops.Count) continue; if (hand) { if (goal.HasValue) { p.MoveTo(goal.Value + Vector3.up * 0.1f, 0f); yield return Wait(0.2f); yield return Press(Key.E); } } else { var who = (Address)Get(stops[at], "who"); if (p.car != want) p.EnterCar(want); WayTo.Kerb(who.place.door, out var k, out var d, out _); want.PutAt(new Vector3(k.x, want.transform.position.y, k.z) - City.KeepSide(d) * 1.4f, Quaternion.LookRotation(d).eulerAngles.y); yield return Wait(0.8f); p.ExitCar(); yield return Wait(0.3f); p.MoveTo(want.transform.TransformPoint(new Vector3(0f, 0.2f, -(want.S.L * 0.5f + 0.7f))), 0f); yield return Wait(0.2f); yield return Press(Key.E); } continue; }
                if (p.car != want) { if (want.driver) continue; if (p.car) p.ExitCar(); p.EnterCar(want); yield return Wait(0.5f); continue; } var to = j is TaxiWork || j is BusWork ? Nav.Target : goal ?? Nav.Target; if (to.HasValue && (to.Value - want.transform.position).sqrMagnitude > 5f * 5f) { if (j is BusWork) { var route = Get(typeof(BusJob), "route") as Buses.Route; var h = route.halts[(int)Get(typeof(BusJob), "at")]; want.PutAt(new Vector3(h.at.x, want.transform.position.y, h.at.z) - City.KeepSide(h.stop.travel) * 1.5f, Quaternion.LookRotation(h.stop.travel).eulerAngles.y); } else { WayTo.Kerb(to.Value, out var k, out var d, out _); want.PutAt(new Vector3(k.x, want.transform.position.y, k.z) - City.KeepSide(d) * 1.4f, Quaternion.LookRotation(d).eulerAngles.y); } yield return Wait(1.5f); } Keys(); continue;
            }
            if (j is ShiftJob) { var g = Get(j, "game") as RushGame; if (g != null) { if (g.line.Count > 0) { int k = P(0.9f) ? g.line[0].want[0] : r.Next(g.keys.Length); yield return Press(Key.Digit1 + k, 0.05f); } t -= 0.25f; continue; } }
            if (j is FishJob) { string step = Get(j, "step").ToString(); if (step == "Go") { if (goal.HasValue) To(goal.Value); continue; } if (step == "Ready" || step == "Bite") { yield return Press(Key.E, 0.06f); continue; } if (step == "Fight") { float t2 = 0f; while (t2 < 40f && Jobs.Now == j && Get(j, "step").ToString() == "Fight") { if ((float)Get(j, "pull") < 0.5f) Keys(Key.E); else Keys(); t2 += 1f / 30f; yield return null; } Keys(); if ((int)Get(j, "caught") > 0 && P(0.3f)) { Jobs.Stop("enough", true); break; } } continue; }
            if (j is DroneJob && (bool)Get(j, "flying"))
            {   // put down in the air in front of each flaw, looking at it
                object f = null; foreach (var w in (IEnumerable)Get(j, "flaws")) if (!(bool)Get(w, "done")) { f = w; break; } if (f == null) continue; Vector3 at = (Vector3)Get(f, "at"), from = at + (Vector3)Get(f, "n") * R(2.5f, 5f), look = Quaternion.LookRotation(at - from).eulerAngles; Set(j, "pos", from); Set(j, "vel", Vector3.zero); Set(j, "yaw", look.y); Set(j, "pitch", Mathf.DeltaAngle(0f, look.x)); yield return null; yield return Press(Key.E); continue;
            }
            if (j is CleanJob) { var n = Get(j, "near"); if (n != null) { p.MoveTo((Vector3)Get(n, "at") + Vector3.up * 0.1f, 0f); yield return Wait(0.2f); yield return Press(Key.E); } continue; }
            if (j is PhotoJob) { var s = Call(j, "Due"); if (s == null) continue; var mid = (Vector3)Get(s, "mid"); float size = (float)Get(s, "size"); var pl = (Place)Get(s, "at"); if (!(bool)Get(j, "looking")) { Vector3 b = pl.door + pl.outward * Mathf.Min(size * R(0.8f, 1.6f), 40f); if (City.InsideBuilding(b, 0.5f)) b = pl.door + pl.outward * 6f; To(b); yield return Wait(0.2f); } Look(mid); yield return Wait(0.3f); yield return Press(Key.E); continue; }
            if (goal.HasValue) { p.MoveTo(goal.Value + Vector3.up * 0.1f, 0f); if (j is ErrandJob && Get(j, "what").ToString() == "Bring" && !(bool)Get(j, "has")) p.gear.Pack((string)Get(j, "id")); yield return Wait(0.25f); var sp = Interact.Look(p); Did("at the goal: " + (sp != null ? sp.text() : "nothing to use")); yield return Press(Key.E); }
        }
        string res = kind.id + (Jobs.Done > done ? " done" : Jobs.Now == null ? " ended" : " unfinished"); count.TryGetValue("job " + res, out int c); count["job " + res] = c + 1; if (Jobs.Done == done && Jobs.Now != null) { Tell("a job does not get done: " + kind.id, "goal line: " + Jobs.Now.Goal(p)); } if (Jobs.Now != null && P(0.6f)) Jobs.Stop("sim"); if (p.car && P(0.7f)) p.ExitCar();
    }
    static IEnumerator Climb() { To(City.SidewalkPoint(Vector3.zero, 10f, 480f, out _, out _)); yield return Wait(0.2f); for (int i = 0; i < 10 && Free; i++) { Set(Player.I, "yaw", R(0f, 360f)); Keys(Key.W, Key.LeftShift); yield return Wait(R(0.5f, 2.2f)); Keys(Key.W, Key.Space); yield return Wait(0.15f); Keys(Key.W); yield return Wait(R(0.2f, 1f)); } Keys(); }
    static IEnumerator Army() { var p = Player.I; var t = Vehicle.All.FirstOrDefault(v => v && v.tank && !v.driver && !v.Wrecked) ?? Vehicle.Create(Traffic.Root, P(0.5f) ? Vehicle.Type.Tank : Vehicle.Type.IFV, City.Road(11) * Vector3.right + Vector3.forward * (City.Road(11) + 27f), 0f); if (p.car) p.ExitCar(); To(t.DoorPoint); yield return Wait(0.2f); p.EnterCar(t); Did("tank"); for (int i = 0; i < 25 && p.car == t && Free; i++) { Keys(P(0.8f) ? Key.W : Key.S, P(0.3f) ? Key.A : Key.LeftShift, P(0.1f) ? Key.G : Key.W); for (int k = 0; k < 20; k++) { Mouse(new Vector2(R(-30, 30), R(-5, 5)), P(0.3f), P(0.3f)); yield return null; } } Keys(); Mouse(Vector2.zero); if (p.car == t) p.ExitCar(); }

    // a meal from the order to the tray, left at some moment or other
    static IEnumerator Eat()
    {
        var p = Player.I; if (p.car) p.ExitCar(); var q = Some(PlaceKind.Hawker); To(q.counter + q.outward * 0.6f); p.gear.hunger = 0.4f; yield return Wait(2f); var d = Food.Of(Any(Food.Hawker)); Did("order " + d.id); if (!Meals.Order(d)) { Did("no order"); yield break; } float t = 0f; string S() => Get(typeof(Meals), "state").ToString(); while (S() == "Cooking" && t < 20f) { t += 0.3f; yield return Wait(0.3f); } if (S() != "Ready") { Tell("the food does not come", S()); yield break; }
        yield return Press(Key.E); yield return Wait(0.3f); if (S() != "Carrying") { Tell("the tray cannot be taken", S() + " " + (Interact.Look(p)?.text() ?? "-")); yield break; } if (P(0.15f)) { yield return Monkey(4f, false); yield break; } var s = Peds.FreeTable(p.Where, 30f); if (s == null) yield break; p.MoveTo(Peds.Flat(s.at) - Quaternion.Euler(0f, s.yaw, 0f) * Vector3.forward * 0.9f + Vector3.up * 0.1f, s.yaw); yield return Wait(0.4f); yield return Press(Key.E); yield return Wait(0.3f); if (!Meals.Sitting) { Tell("he cannot sit down to eat", S() + " " + (Interact.Look(p)?.text() ?? "-")); yield break; }
        float end = P(0.5f) ? 25f : R(1f, 12f); t = 0f; while (Meals.Sitting && t < end) { t += 0.5f; yield return Wait(0.5f); } if (Meals.Sitting) { yield return Press(Key.W); yield return Wait(0.4f); } if (Meals.Sitting) { Tell("he does not get up from the table", ""); yield break; } if (P(0.5f)) { p.MoveTo(q.counter + q.outward * 0.6f, 0f); yield return Wait(0.5f); yield return Press(Key.E); yield return Wait(0.3f); } else To(City.PlayerStart); yield return Wait(1f);
    }
    static IEnumerator Lane()
    {
        var p = Player.I; if (p.car) p.ExitCar(); var q = Some(PlaceKind.GunDealer); q.known = true; To(q.door); yield return Wait(0.5f); Interiors.Enter(q); float t = 0f; while ((Interiors.Busy || Interiors.Inside != q) && t < 12f) { t += 0.3f; yield return Wait(0.3f); } if (Interiors.Inside != q) { Did("not in"); yield break; } var l = (Vector3)Get(typeof(Range), "line"); var a = (Vector3)Get(typeof(Range), "ahead"); p.arms.Give(Any(Guns.All.Where(g => !g.melee).ToList()), 90); p.Equip(p.arms.slots.Count - 1); p.MoveTo(new Vector3(l.x, l.y - 1.45f, l.z) - a * 0.75f, Quaternion.LookRotation(a).eulerAngles.y); yield return Wait(1f);
        for (int i = 0; i < 4; i++) { Look(l + a * 7f); for (int k = 0; k < 60; k++) { Mouse(Vector2.zero, k % 6 < 3, true); yield return null; } Mouse(Vector2.zero); yield return Wait(2f); if (P(0.5f)) yield return Press(Key.E); yield return Press(Key.R); yield return Wait(1f); } p.Equip(0); Interiors.Leave(); To(q.door);
    }
    // in at one station, through the whole train, out at another
    static IEnumerator Train()
    {
        var p = Player.I; if (p.car) p.ExitCar(); var st = Any(Metro.Stations); int side = r.Next(2), dir = side == 0 ? 1 : -1; var pf = st.sides[side]; To(pf.top); yield return Wait(1f); Fares.TapIn(Metro.LINE, true); var clock = typeof(Metro).GetField("clock", BF); float e = Metro.Eta(st.id, dir, out float after); if (e < 3f) e = after; clock.SetValue(null, Mathf.Repeat((float)clock.GetValue(null) + e - 2f, Metro.Lap)); yield return Wait(6f);
        object my = null; foreach (var t in Get(typeof(Metro), "trains") as IList) if ((int)Get(t, "stop") == st.id && (int)Get(t, "dir") == dir) my = t; if (my == null) { Tell("no train came", st.name); yield break; } var cars = (Metro.Car[])Get(my, "cars"); p.MoveTo(cars[2].t.TransformPoint(new Vector3(0f, 0.05f, 1f)), cars[2].t.eulerAngles.y); yield return Wait(0.6f); if (!Metro.Riding) { Tell("not taken along by the train", st.name); yield break; } Did("rides");
        for (float t = 0f; t < 90f && Metro.Riding; t += 1f) { if (P(0.5f)) { Set(p, "yaw", p.transform.parent ? p.transform.parent.eulerAngles.y + (P(0.5f) ? 0f : 180f) : 0f); Keys(Key.W); yield return Wait(1f); Keys(); } else yield return Wait(1f); if (P(0.05f)) { var g = Transit.Trip; if (g == null) Tell("no journey shown in the train", ""); } Vector3 w = p.transform.position; if (Metro.Riding && (w.y < 10.9f || w.y > 12.2f)) Tell("he is not on the floor of the train", w.ToString()); }
        Keys(); if (Rides.In) Rides.Leave(); To(City.PlayerStart); yield return Wait(0.5f);
    }
    static IEnumerator Owls() { var ms = Get(typeof(Clues), "marks") as IList; if (ms.Count == 0) { Tell("no owls", ""); yield break; } var p = Player.I; if (p.car) p.ExitCar(); foreach (var q in Places.All) if (q.kind == PlaceKind.GunDealer) q.known = false; var first = Any(ms.Cast<object>().ToList()); var to = Get(first, "to"); int n = 0; foreach (var m in ms) { if (Get(m, "to") != to) continue; Set(m, "seen", false); } foreach (var m in ms) { if (Get(m, "to") != to || n >= 3) continue; n++; To((Vector3)Get(m, "at")); yield return Wait(0.8f); yield return Press(Key.E); yield return Wait(0.4f); } if (!((Place)to).known) Tell("three owls and no address", ((Place)to).name); }
    static IEnumerator LiftRide() { var p = Player.I; if (p.car) p.ExitCar(); var q = Any(Places.All.Where(x => Shell.IsSlab(x)).ToList()); Door(q); yield return Wait(0.8f); int fl = r.Next(1, q.floors); Did("lift to " + fl); Lifts.From(q, fl); float t = 0f; while (t < 16f && !(Interiors.Inside == q && !Interiors.Busy && Interiors.Floor == fl)) { t += 0.3f; yield return Wait(0.3f); } if (Interiors.Inside != q) { Tell("the lift does not arrive", q.name + " " + fl); yield break; } yield return Wait(1.5f); Set(p, "yaw", p.transform.eulerAngles.y); Keys(Key.W); yield return Wait(1.2f); Keys(); yield return Monkey(6f, false); if (P(0.6f) && Interiors.Inside == q && !Interiors.Busy) { Interiors.Go(q, fl, r.Next(6)); yield return Wait(4f); yield return Monkey(5f, false); } if (Interiors.Inside != null) Interiors.Leave(); To(City.PlayerStart); }
    static IEnumerator MapTask() { Hud.I.Show(Hud.Page.Pause); yield return Wait(0.3f); for (int i = 0; i < 6; i++) { Call(Hud.I, "SetTab", r.Next(6)); yield return Wait(0.2f); } Call(Hud.I, "SetTab", 0); yield return Wait(0.2f); Nav.Set(City.SidewalkPoint(Vector3.zero, 10f, 600f, out _, out _)); var map = Get(Hud.I, "map") as CityMap; for (int i = 0; i < 8; i++) { map.Center += new Vector2(R(-200f, 200f), R(-200f, 200f)); map.Scale = R(0.9f, 6f); if (Transit.Lines.Count > 0 && P(0.4f)) CityMap.Only = Any(Transit.Lines); yield return Wait(0.2f); } CityMap.Only = null; Hud.I.Show(Hud.Page.None); Nav.Set(null); }

    static readonly (string n, int w)[] mix = { ("monkey", 5), ("fight", 2), ("shop", 5), ("home", 3), ("inside", 6), ("drive", 4), ("crime", 3), ("police", 2), ("phone", 4), ("chat", 4), ("sleep", 2), ("save", 4), ("ride", 2), ("job", 7), ("climb", 2), ("army", 1), ("eat", 4), ("range", 2), ("train", 4), ("owl", 2), ("lift", 3), ("map", 2) };
    static IEnumerator Task(string n) => n switch { "monkey" => Monkey(R(5f, 25f), false), "fight" => Monkey(R(5f, 15f), true), "shop" => Shop(), "home" => Home(), "inside" => Inside(), "drive" => Drive(true), "crime" => Crimes(), "police" => Police(), "phone" => PhoneTask(), "chat" => Chat(), "sleep" => Sleep(), "save" => Save(), "ride" => Ride(), "job" => Job(), "climb" => Climb(), "army" => Army(), "eat" => Eat(), "range" => Lane(), "train" => Train(), "owl" => Owls(), "lift" => LiftRide(), "map" => MapTask(), _ => Monkey(5f, false) };

    // ---------- what may never be ----------
    static float seatedT, ccT, fadeT, outT, parentT, lowT, clockT, checkT, overT, bigT, rushT; static int peak; static readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
    static void Long(ref float t, bool bad, float secs, string key, string more = "") { t = bad ? t + 1f / 30f : 0f; if (t > secs) { Tell(key, more); t = -20f; } }
    static bool Bad(Vector3 v) => float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z);
    static void Check()
    {
        var p = Player.I; if (!p) { Tell("the player is gone", ""); End(); return; } var b = p.body; Vector3 at = p.transform.position; if (Bad(at)) { Tell("the player's place is not a number", ""); p.MoveTo(City.PlayerStart, 0f); }
        Long(ref seatedT, b.Seated != ((bool)p.car || Meals.Sitting) && !b.Dead, 1f, p.car ? "in a car but not seated" : "seated without a car"); Long(ref ccT, !p.cc.enabled && !p.car && !Meals.Sitting && !b.Dead && !b.Ragdolled && !Game.Over && Hud.Open == Hud.Page.None && !Hud.Fading, 4f, "cannot move: the controller is off"); Long(ref fadeT, Hud.Fading, 6f, "the picture stays black"); Long(ref overT, Game.Over, 25f, "Wasted or Busted does not end"); Long(ref parentT, !p.car && !Rides.In && p.transform.parent != Game.Root, 1f, "the player hangs on something", p.transform.parent ? p.transform.parent.name : "nothing");
        Long(ref lowT, b.Center.y < -4.5f && !b.Dead, 2f, "the player is under the city", at.ToString()); Long(ref rushT, RushGame.On && Jobs.Now == null, 1f, "a shift goes on without a job"); if (Interiors.Inside != null && !Interiors.Busy && !Game.Over) { var l = Interiors.Inside.lot; bool far = at.x < l.xMin - 7f || at.x > l.xMax + 7f || at.z < l.yMin - 7f || at.z > l.yMax + 7f; Long(ref outT, far && !b.Dead, 2f, "outside, but the game thinks he is inside", Interiors.Inside.name); } else outT = 0f;
        float ts = Time.timeScale, wantTs = Hud.Open == Hud.Page.None || Hud.Open == Hud.Page.Title ? Game.Over && !Game.WasBusted ? 0.35f : Hud.WheelOpen ? 0.2f : 1f : 0f; Long(ref clockT, Mathf.Abs(ts - wantTs) > 0.01f, 1f, "the clock runs wrong", ts + " instead of " + wantTs);
        if (Time.unscaledTime < checkT) return; checkT = Time.unscaledTime + 0.4f; if (p.Money < 0 || Bank.Balance < 0 || Bank.Loan < 0 || Bank.Loan > Bank.LOAN_MAX * 2 || Bills.Hospital < 0 || Bills.Hospital > Bills.CAP || Bills.Court < 0 || Bills.Court > 8000 || Household.Owed < 0 || Store.Safe.cash < 0) Tell("money out of bounds", "money " + p.Money + " bank " + Bank.Balance + " loan " + Bank.Loan + " hospital " + Bills.Hospital + " court " + Bills.Court + " rent " + Household.Owed + " safe " + Store.Safe.cash);
        if (Crime.Stars < 0 || Crime.Stars > 5) Tell("stars out of bounds", Crime.Stars.ToString()); var a = p.arms; if (a.slots.Count == 0 || a.cur < 0 || a.cur >= a.slots.Count) Tell("no such gun in hand", a.cur + " of " + a.slots.Count); foreach (var s in a.slots) { if (s.inMag < 0 || s.inMag > s.d.mag || s.reserve < 0) Tell("rounds out of bounds: " + s.d.name, s.inMag + " / " + s.reserve); if (a.slots.Count(x => x.d == s.d) > 1) Tell("two of the same gun carried", s.d.name); }
        var g = p.gear; if (b.Health > 100.01f || float.IsNaN(b.Health) || g.hunger < 0f || g.hunger > 1f || p.Stamina < 0f || p.Stamina > 1f || float.IsNaN(p.Stamina)) Tell("the body's numbers are out of bounds", b.Health + " " + g.hunger + " " + p.Stamina); foreach (var w in g.worn.Values) if (w.left < 0f || w.left > 1f) Tell("armour out of bounds", w.name + " " + w.left); foreach (var f in g.food) if (f.Value <= 0) Tell("food that is not there", f.Key + " " + f.Value); foreach (int n in Store.Safe.ammo) if (n < 0) Tell("ammunition below zero in the safe", "");
        int wrecks = 0; foreach (var v in Vehicle.All) { if (!v) { Tell("a destroyed car in the list", ""); break; } if (Bad(v.transform.position)) Tell("a car's place is not a number", v.name); else if (v.transform.position.y < -8f && !v.Keep) Tell("a car under the city", v.Title + " " + v.transform.position); if (v.Wrecked && v.Keep) wrecks++; } if (wrecks > 0) Tell("a wreck that is kept", wrecks.ToString()); if (Vehicle.All.Count > 170) Tell("too many cars", Vehicle.All.Count.ToString()); if (Human.All.Count > 190) Tell("too many people", Human.All.Count.ToString()); var sp = Get(typeof(Interact), "spots") as IList; if (sp.Count > 90) Tell("too many things to use", sp.Count.ToString());
        foreach (var h in Human.All) if (h && Bad(h.transform.position)) Tell("a person's place is not a number", h.name); if (!p.car && !Rides.In && Interiors.Inside == null && !b.Ragdolled && City.InsideBuilding(at, -0.45f) && at.y < 2f && at.y > -1f) Tell("standing inside a wall", at.ToString("0.0")); if (Hud.Open != Hud.Page.None) bigT += 0.4f; else bigT = 0f; if (bigT > 60f) { Tell("a page that does not close", Hud.Open.ToString()); Hud.I.Show(Hud.Page.None); }
        foreach (var x in Peds.People) if (x && x.Walker && Bad(x.Velocity)) { Tell("a walker's speed is not a number", ""); break; }
    }
    static void Tick()
    {
        if (!on) return; if (!Application.isPlaying) { on = false; EditorApplication.update -= Tick; return; } if (Time.frameCount == frame) return; frame = Time.frameCount; left -= 1f / 30f; if (left <= 0f) { End(); return; }
        try { Check(); } catch (Exception e) { Tell("CHECK " + e.GetType().Name + " " + e.Message, e.StackTrace); }
        try
        {
            taskT += 1f / 30f; if (stack.Count == 0 || taskT > 200f)
            {   // whatever is open is closed, then something new
                if (taskT > 200f) Did("task took too long: " + task); stack.Clear(); Keys(); Mouse(Vector2.zero); if (Hud.Open != Hud.Page.None) { Page(); return; } if (Hud.Fading || Game.Over || Player.I.body.Ragdolled || Interiors.Busy) { if (taskT > 200f) taskT = 0f; return; } if (Phone.Up) Phone.Close();
                string n = only; if (only == "mix") { int k = r.Next(mix.Sum(x => x.w)); foreach (var (q, w) in mix) { if ((k -= w) < 0) { n = q; break; } } } task = n; taskT = 0f; count.TryGetValue(n, out int c); count[n] = c + 1; Did("--- " + n); if (Player.I.body.Health < 40f) Player.I.body.Health = 90f; stack.Push(Task(n)); return;
            }
            var e = stack.Peek(); if (!e.MoveNext()) stack.Pop(); else if (e.Current is IEnumerator i) stack.Push(i);
        }
        catch (Exception e) { var x = e is TargetInvocationException t && t.InnerException != null ? t.InnerException : e; stack.Clear(); string first = (x.StackTrace ?? "").Split('\n').FirstOrDefault(l => l.Contains("Assets") && !l.Contains("SimPlayer")) ?? "in the test itself"; Tell("THROWN " + x.GetType().Name + ": " + x.Message + " @ " + first.Trim(), x.StackTrace); }
    }
}
