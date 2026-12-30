using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

// Creative mode: every gun, rounds without end, any vehicle on the spot, any hour and any weather, and no police. It is another life beside the ordinary one: when it is switched on the ordinary life is written down and
// put away (its file is not touched again until it is switched off), the creative one has a file of its own, and switched off everything is as it was: money, guns, flat, reputation, the hour, the place.
public static class Creative
{
    public static bool On { get; private set; }
    public static string Why = "";                                   // why Set did not work at once
    // choices inside the mode; the user interface and the phone show them (Options)
    public static bool Unhurt = true, Endless, Frozen, Flying;       // Unhurt: nothing hurts him; Endless: the magazine never runs empty; Frozen: the clock stands still; Flying: he is in the air just now
    public class Option { public string name, note; public Func<bool> get; public Action<bool> set; }
    public static readonly Option[] Options =
    {
        new Option { name = "No damage", note = "Falls, bullets and cars do nothing to you", get = () => Unhurt, set = v => Unhurt = v },
        new Option { name = "Endless magazine", note = "Off: you still reload, but the rounds never run out", get = () => Endless, set = v => Endless = v },
        new Option { name = "Fly", note = "Or press Space twice. W A S D, Space up, Ctrl down, Shift faster", get = () => Flying, set = v => Fly(v) },
        new Option { name = "Stop the clock", note = "The hour stays as it is", get = () => Frozen, set = v => Frozen = v },
    };
    const string SLOT = ".creative", KEY = "fr.creative"; static string life; static bool real, busy; static bool? want; static readonly List<Vehicle> called = new List<Vehicle>(); static float nextT, tapT = -9f; static bool stars;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { On = false; Why = ""; Unhurt = true; Endless = Frozen = Flying = false; life = null; real = busy = false; want = null; called.Clear(); nextT = 0f; tapT = -9f; }

    // called before the title page asks for a saved game: the game goes on in the life it was left in
    public static void Init()
    {
        SaveGame.Add("creative", () => On ? SaveGame.Row(1, Unhurt ? 1 : 0, Endless ? 1 : 0, Frozen ? 1 : 0) + "\n" + (life ?? "") : "0", t =>
        {
            int cut = t.IndexOf('\n'); var f = SaveGame.Cells(cut < 0 ? t : t.Substring(0, cut)); if (SaveGame.I(f, 0) != 1) return; life = cut < 0 ? null : t.Substring(cut + 1); real = false; Unhurt = SaveGame.I(f, 1, 1) == 1; Endless = SaveGame.I(f, 2) == 1; Frozen = SaveGame.I(f, 3) == 1; Begin();
        });
        if (SaveGame.Allowed && PlayerPrefs.GetInt(KEY, 0) == 1) { SaveGame.Use(SLOT); if (!SaveGame.Exists) { SaveGame.Use(""); Remember(false); } }
    }
    static void Remember(bool on) { if (Hud.Unattended) return; PlayerPrefs.SetInt(KEY, on ? 1 : 0); PlayerPrefs.Save(); }
    // the title page starts a new ordinary life: this one is over
    public static void Forget() { if (On) End(); On = false; life = null; want = null; SaveGame.Use(""); Remember(false); }

    // ---------- on and off ----------
    // Safe at any time: while he lies on the ground, is under arrest, dead, or between two rooms it waits until that is over. True: it is done or will be in a moment; Why says what it waits for ("" if nothing)
    public static bool Set(bool on)
    {
        if (on == On && want == null) return true; Why = ""; want = on; string no = Wait(); if (no != null) { Why = no; Hud.Toast((on ? "Creative mode starts " : "Your ordinary life goes on ") + no, Hud.Note.Info); return true; } Switch(); return true;
    }
    static string Wait()
    {
        var p = Player.I; if (!p || !p.body) return "in a moment"; if (Game.Over) return Game.WasBusted ? "after your release" : "when you wake up"; if (p.body.Dead) return "when you wake up"; if (p.body.Ragdolled || p.body.Busy) return "when you are on your feet"; if (p.Entering || Interiors.Busy || Hud.Fading || Hud.Open == Hud.Page.Form) return "in a moment"; return null;
    }
    static void Switch()
    {
        if (busy || want == null) return; bool on = want.Value; want = null; if (on == On) return; busy = true; if (Hud.Open == Hud.Page.Pause || Hud.Open == Hud.Page.List || Hud.Open == Hud.Page.Guns) Hud.I.Show(Hud.Page.None); Phone.Close(); Hud.EndTalk();
        Hud.Fade(() => { try { if (on) Enter(); else Leave(); } catch (Exception e) { Debug.LogException(e); } busy = false; }, 0.5f);
    }
    static void Enter()
    {
        var p = Player.I; Jobs.Stop(); life = SaveGame.Snap(); real = SaveGame.Playing && Stats.PlaySeconds > 5f; if (real) SaveGame.Flush(); SaveGame.Use(SLOT); Remember(true); Begin(); SaveGame.Soon();
        Hud.Toast("Creative mode: all guns, any vehicle, no police. Your ordinary life waits where you left it", Hud.Note.Good); Hud.Hint("creative", "Tab", "Phone, Creative: vehicles, time, weather, places", "Space+Space", "Fly", "Hold Q", "All weapons");
    }
    // the things that make the mode; also after its file was read
    static void Begin() { On = true; Crime.Clear(); nextT = 0f; Flying = false; if (Player.I) { Player.I.gear.rig = true; Player.I.gear.hunger = 1f; Player.I.body.Health = 100f; } Kit(); }
    static void End()
    {
        Flying = Endless = Frozen = false; Unhurt = true; Weather.Set(null); foreach (var v in called) if (v && !(Player.I && Player.I.car == v)) Object.Destroy(v.gameObject); called.Clear();
    }
    static void Leave()
    {
        var p = Player.I; Jobs.Stop(); SaveGame.Flush(); Off(p); Crime.Clear(); End(); On = false; SaveGame.Use(""); Remember(false); if (Taxis.Busy) Taxis.Cancel();
        // what was put away comes back: from the paper of this session, else from the file, else the new life that was noted when the mode was started from the title page
        bool ok = real && life != null ? SaveGame.Load(life) : SaveGame.Exists ? SaveGame.Read() : life != null && SaveGame.Load(life); life = null; if (!ok) { p.arms.slots.RemoveAll(s => !s.d.melee); p.arms.Select(0); Ammo.Empty(); p.Money = 400; Homes.Give(); }
        Bills.Known(); Hud.Fresh(); SaveGame.Soon(); Hud.Toast("Back in your ordinary life. " + Days.Name(Days.Day) + ", " + DayNight.Clock, Hud.Note.Info);
    }
    // out of whatever he sits, rides or stands in, standing still
    static void Off(Player p)
    {
        if (p.car) { var v = p.car; if (v.rb && !v.rb.isKinematic) { v.rb.linearVelocity = Vector3.zero; v.rb.angularVelocity = Vector3.zero; } p.ExitCar(); if (called.Contains(v)) { called.Remove(v); if (Hud.LastCar == v) Hud.LastCar = null; Object.Destroy(v.gameObject); } } if (Rides.In != null) Rides.Leave(); if (Interiors.Inside != null) Interiors.Leave();
    }

    // ---------- every frame ----------
    static void Kit()
    {
        var p = Player.I; if (!p) return; foreach (var d in Guns.All) if (!p.arms.slots.Exists(s => s.d == d)) { var s = p.arms.Give(d, 0); s.inMag = d.mag; } for (int i = 0; i < Ammo.KINDS; i++) if (Ammo.Carried(i) < 900) Ammo.Set(i, 999); BarrelThermal.Carried = 6; Trade.Regular = Mathf.Max(Trade.Regular, 1000000); if (p.Money < 900000) p.Money = 999999; Weather.Umbrella = true; foreach (var q in Places.All) if (q.kind == PlaceKind.GunDealer) q.known = true;
    }
    public static void Tick(Player p)
    {
        if (want != null && !busy && Wait() == null) Switch(); if (!On || !p || busy) return; if (Crime.Stars > 0) Crime.Clear();
        p.Stamina = 1f; if (!p.body.Dead) { p.gear.hunger = 1f; if (Unhurt && p.body.Health < 100f) p.body.Health = 100f; } Bills.Hospital = Bills.Court = 0; Household.Owed = 0;
        for (int i = 0; i < Ammo.KINDS; i++) if (Ammo.Carried(i) < 500) Ammo.Set(i, 999); if (Endless && !p.arms.Reloading) foreach (var s in p.arms.slots) if (!s.d.melee) s.inMag = s.d.mag;
        if (Time.unscaledTime > nextT) { nextT = Time.unscaledTime + 1f; if (!p.body.Dead) Kit(); }
        if (Flying && (p.car || Rides.In != null || Interiors.Inside != null || p.body.Dead || p.body.Ragdolled)) Flying = false;
    }

    // ---------- flying ----------
    static void Fly(bool on) { var p = Player.I; if (on == Flying || !p || on && (!On || p.car || Rides.In != null || Interiors.Inside != null)) return; Flying = on; if (on) { p.transform.position += Vector3.up * 0.6f; return; } if (City.InsideBuilding(p.transform.position, 0.3f) && Physics.Raycast(p.transform.position + Vector3.up * 200f, Vector3.down, out var hit, 260f, 1 << 0, QueryTriggerInteraction.Ignore) && hit.point.y > p.transform.position.y) p.MoveTo(hit.point + Vector3.up * 0.05f, p.Yaw); }
    // Player.OnFoot asks this first: true, and he has been moved already. Twice Space: up into the air and back
    public static bool Air(Player p, Keyboard kb, float dt)
    {
        if (!On) return false; if (kb.spaceKey.wasPressedThisFrame) { if (Time.unscaledTime - tapT < 0.30f) { tapT = -9f; Fly(!Flying); } else tapT = Time.unscaledTime; } if (!Flying) return false;
        Vector3 inp = new Vector3((kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f), (kb.spaceKey.isPressed ? 1f : 0f) - (kb.leftCtrlKey.isPressed ? 1f : 0f), (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f)); if (Player.DbgMove.HasValue) inp = new Vector3(Player.DbgMove.Value.x, 0f, Player.DbgMove.Value.y);
        var cam = p.cam.transform; Vector3 go = cam.forward * inp.z + cam.right * inp.x + Vector3.up * inp.y; fast = Vector3.Lerp(fast, Vector3.ClampMagnitude(go, 1f) * (kb.leftShiftKey.isPressed ? 55f : 14f), 1f - Mathf.Exp(-7f * dt)); if (p.cc.enabled) p.cc.enabled = false; Vector3 at = p.transform.position + fast * dt; float E = City.HALF + 220f; at.x = Mathf.Clamp(at.x, -E, E); at.z = Mathf.Clamp(at.z, -E, E); at.y = Mathf.Clamp(at.y, 0.1f, 420f); p.transform.position = at; p.body.Velocity = Vector3.zero; p.body.Grounded = true; p.body.Intent = 0f; Vector3 f = cam.forward; f.y = 0f; if (f.sqrMagnitude > 0.01f) p.transform.rotation = Quaternion.Slerp(p.transform.rotation, Quaternion.LookRotation(f), dt * 8f); return true;
    }
    static Vector3 fast;

    // ---------- what one can call for ----------
    // to a place on the map: with the car if he sits in one, else on foot; never into a wall or the middle of the road
    public static void Go(Vector3 at)
    {
        var p = Player.I; if (!On || !p || Game.Over || p.body.Dead) return; if (Hud.Open == Hud.Page.Pause) Hud.I.Show(Hud.Page.None); Phone.Close(); Hud.Fade(() =>
        {
            if (!p || p.body.Dead) return; if (Interiors.Inside != null) Interiors.Leave(); if (Rides.In != null) Rides.Leave(); if (p.body.Ragdolled) p.body.Recover();
            if (p.car && p.car.rb && !p.car.Rider && Garage.Kerb(at, out var kerb, out float yaw)) { var v = p.car; v.rb.linearVelocity = v.rb.angularVelocity = Vector3.zero; v.transform.SetPositionAndRotation(kerb + Vector3.up * 0.25f, Quaternion.Euler(0f, yaw, 0f)); v.rb.position = v.transform.position; v.rb.rotation = v.transform.rotation; Physics.SyncTransforms(); FrameGen.Cut(); return; }
            Off(p); Flying = false; p.MoveTo(SaveGame.Ground(at), p.Yaw);
        }, 0.4f);
    }
    public class Ride { public string name, note; public Ico icon; public Func<Vector3, float, Vehicle> make; public Action other; }
    static List<Ride> rides;
    static Ride V(string name, string note, Vehicle.Type t, Ico icon = Ico.Car) => new Ride { name = name, note = note, icon = icon, make = (at, yaw) => Vehicle.Create(Traffic.Root, t, at, yaw) };
    // everything on wheels, tracks and pedals; the bicycle shop's goods come last
    public static List<Ride> Vehicles
    {
        get
        {
            rides ??= new List<Ride> { V("Sports car", "The fastest thing on the road", Vehicle.Type.Sports), V("Saloon", "Comfortable", Vehicle.Type.Sedan), V("Hatchback", "Small, electric, quick off the mark", Vehicle.Type.Hatch), V("Off-roader", "Climbs kerbs", Vehicle.Type.SUV), V("Van", "Seven seats", Vehicle.Type.Van), V("Taxi", "With a sign on the roof", Vehicle.Type.Taxi), V("Police car", "Lights and siren with G", Vehicle.Type.Police, Ico.Police), V("Ambulance", "Lights and siren", Vehicle.Type.Ambulance, Ico.Hospital), V("Fire engine", "Fourteen tonnes", Vehicle.Type.FireEngine, Ico.Flame), V("Lorry", "For heavy loads", Vehicle.Type.Lorry), V("Courier van", "Room for parcels", Vehicle.Type.Courier, Ico.Box), V("Bus", "Twelve metres", Vehicle.Type.Bus, Ico.Bus), V("Double-decker", "Mind the bridges", Vehicle.Type.BusTall, Ico.Bus), V("Leopard tank", "120 mm gun", Vehicle.Type.Tank, Ico.Shield), V("Hunter fighting vehicle", "30 mm gun", Vehicle.Type.IFV, Ico.Shield) };
            var l = new List<Ride>(rides); foreach (var o in Cycle.Shop) { var k = o; l.Add(new Ride { name = k.name, note = k.note, icon = Ico.Run, other = () => k.buy?.Invoke() }); } return l;
        }
    }
    // puts one in front of him. False: there is no room here
    public static bool Call(Ride r)
    {
        var p = Player.I; if (!On || r == null || !p || Interiors.Inside != null || Rides.In != null) { Hud.Toast("Go out to the street first", Hud.Note.Bad); return false; } if (r.other != null) { r.other(); return true; }
        called.RemoveAll(v => !v); while (called.Count >= 6) { var old = called.Find(v => v != p.car); if (!old) break; called.Remove(old); if (Hud.LastCar == old) Hud.LastCar = null; Object.Destroy(old.gameObject); }
        Vector3 at = default; float yaw = 0f; bool ok = false; Vector3 f = p.cam.transform.forward; f.y = 0f; f.Normalize(); for (int i = 0; i < 12 && !ok; i++) { Vector3 d = Quaternion.Euler(0f, (i + 1) / 2 * 30f * (i % 2 == 0 ? 1f : -1f), 0f) * f, q = p.Where + d * 8.5f; q.y = p.Where.y; float turn = Quaternion.LookRotation(Vector3.Cross(Vector3.up, d)).eulerAngles.y; if (City.InsideBuilding(q, 1.5f) || Physics.CheckBox(q + Vector3.up * 2f, new Vector3(1.6f, 1.2f, 4.6f), Quaternion.Euler(0f, turn, 0f), 1 << 0, QueryTriggerInteraction.Ignore)) continue; bool free = true; foreach (var v in Vehicle.All) if (v && (v.transform.position - q).sqrMagnitude < 49f) { free = false; break; } if (!free) continue; at = q + Vector3.up * 0.4f; yaw = turn; ok = true; }
        if (!ok && !Garage.Kerb(p.Where, out at, out yaw)) { Hud.Toast("There is no room for it here", Hud.Note.Bad); return false; } var c = r.make(at, yaw); if (!c) return false; c.Keep = true; c.Park(); called.Add(c); Hud.LastCar = c; Synth.Play2D(Synth.Click(), 0.4f); Hud.Toast(r.name + " is waiting. F: get in", Hud.Note.Good); return true;
    }
    public static void Hour(float h) { Days.Set(Days.Day, h, Days.Day * 24f + h - 1f); }

    // ---------- the page on the phone ----------
    public static void Page(List<Phone.Line> l)
    {
        l.Add(new Phone.Line { text = "Vehicles", sub = "Any of them, here and now", icon = Ico.Car, pick = () => Phone.Go("Vehicles", o => { foreach (var r in Vehicles) { var k = r; o.Add(new Phone.Line { text = k.name, sub = k.note, icon = k.icon, pick = () => { if (Call(k)) Phone.Close(); } }); } }) });
        l.Add(new Phone.Line { text = "Time", right = DayNight.Clock, sub = Frozen ? "The clock stands still" : "Turn the clock", icon = Ico.Moon, pick = () => Phone.Go("Time", o => { foreach (var (n, h) in new[] { ("Dawn", 6.7f), ("Morning", 9f), ("Noon", 12.5f), ("Afternoon", 16f), ("Sunset", 18.7f), ("Night", 22f), ("Three in the morning", 3f) }) { float q = h; o.Add(new Phone.Line { text = n, right = ((int)h).ToString("00") + ":" + Mathf.RoundToInt(h % 1f * 60f).ToString("00"), icon = h > 6f && h < 19f ? Ico.Sun : Ico.Moon, pick = () => Hour(q) }); } }) });
        l.Add(new Phone.Line { text = "Weather", right = Weather.Name, sub = Weather.Forced.HasValue ? "Stays until you change it" : "As it comes", icon = Weather.Icon, pick = () => Phone.Go("Weather", o => { void W(string n, Weather.Kind? k, Ico i) => o.Add(new Phone.Line { text = n, icon = i, tint = Weather.Forced == k ? Ui.Green : (Color?)null, pick = () => Weather.Set(k) }); W("As it comes", null, Ico.Check); W("Sunny", Weather.Kind.Sunny, Ico.Sun); W("Hazy", Weather.Kind.Hazy, Ico.Cloud); W("Cloudy", Weather.Kind.Overcast, Ico.Cloud); W("Rain", Weather.Kind.Shower, Ico.Rain); W("Thunderstorm", Weather.Kind.Storm, Ico.Rain); }) });
        l.Add(new Phone.Line { text = "Go to", sub = Nav.Target.HasValue ? "The marked place, or one of these" : "Be there at once", icon = Ico.Pin, pick = () => Phone.Go("Go to", o => { if (Nav.Target.HasValue) { var t = Nav.Target.Value; o.Add(new Phone.Line { text = "The marked place", sub = Nav.Street(t), icon = Ico.Pin, tint = Ui.Green, pick = () => Go(t) }); } if (Homes.Mine.Real) o.Add(new Phone.Line { text = "Home", icon = Ico.Home, pick = () => Go(Homes.Mine.place.door) }); Vector3 me = Player.I.Where; foreach (PlaceKind k in Enum.GetValues(typeof(PlaceKind))) { if (k == PlaceKind.Flats) continue; var q = Places.Nearest(k, me, true); if (q == null) continue; o.Add(new Phone.Line { text = q.name, right = GameSettings.Distance((q.door - me).magnitude), sub = Nav.Street(q.door), icon = Hud.Sign(q.kind).icon, pick = () => Go(q.door + q.outward * 1.5f) }); } }) });
        foreach (var op in Options) { var k = op; l.Add(new Phone.Line { text = k.name, right = k.get() ? "On" : "Off", sub = k.note, icon = Ico.Check, tint = k.get() ? Ui.Green : Ui.A(Ui.Text, 0.45f), pick = () => { k.set(!k.get()); if (Flying) Phone.Close(); } }); }
        l.Add(new Phone.Line { text = "Leave creative mode", sub = "Back to your ordinary life, exactly as you left it", icon = Ico.Info, tint = Ui.Red, pick = () => Set(false) });
    }
}
