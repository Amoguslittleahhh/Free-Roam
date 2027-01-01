using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// The saved game: every part of the game hands in one piece of text and gets it back at the next start (persistentDataPath/save.json).
// It is written to a new file first, which then takes the place of the old one (kept beside it as save.old.json): a crash or an empty battery in the middle of writing costs nothing.
// Reading forgives: an unknown piece is passed over, a broken one leaves its part of the game as a new game has it. Tests and benchmarks neither read nor write.
public static class SaveGame
{
    public const int VERSION = 1;
    class Part { public string key; public Func<string> get; public Action<string> set; }
    [Serializable] class Piece { public string k, v; }
    [Serializable] class Book { public int version; public string line, when; public List<Piece> parts = new List<Piece>(); }
    static readonly List<Part> parts = new List<Part>(); static Book found; static bool looked, dirty; static float nextAt; static Task writing;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Settle(); parts.Clear(); found = null; looked = dirty = Playing = Dbg = false; slot = ""; nextAt = 0f; Application.quitting -= Quitting; Application.quitting += Quitting; }

    public static void Add(string key, Func<string> get, Action<string> set) { parts.RemoveAll(p => p.key == key); parts.Add(new Part { key = key, get = get, set = set }); }
    // test hook: with Dbg set, a run without anybody at it saves and loads all the same (into a file of its own) and has phone messages and the tutorial:  SaveGame.Dbg = true; SaveGame.Begin(); ... SaveGame.Write(); SaveGame.Again()
    public static bool Dbg; public static bool Quiet => Hud.Unattended && !Dbg; public static bool Allowed => Dbg || !Hud.Unattended && !PerfBench.Running; public static bool Again() { Settle(); looked = false; found = null; return Read(); }
    public static bool Playing { get; private set; }   // the title page is behind him: from now on there is something to save
    static string slot = ""; static string Name(string end) => Path.Combine(Application.persistentDataPath, (Dbg ? "test" : "save") + slot + end); static string File1 => Name(".json"); static string Old => Name(".old.json"); static string New => Name(".new.json");
    // (WORK, creative mode) another file for another life; the state of everything as one text, without a file, and back; written at once
    public static void Use(string s) { Settle(); slot = s; looked = false; found = null; } public static void Flush() => Put(true); public static string Snap() => JsonUtility.ToJson(Note()); public static bool Load(string t) { Book b = null; try { b = JsonUtility.FromJson<Book>(t); } catch (Exception e) { Debug.LogException(e); } if (b == null || b.parts == null || b.parts.Count == 0) return false; Apply(b); return true; }

    // ---------- reading ----------
    static Book Look()
    {
        if (looked) return found; looked = true; if (!Allowed) return null;
        foreach (var f in new[] { File1, New, Old })
        {
            try { if (!File.Exists(f)) continue; var b = JsonUtility.FromJson<Book>(File.ReadAllText(f, Encoding.UTF8)); if (b != null && b.version > 0 && b.parts != null && b.parts.Count > 0) return found = b; } catch (Exception e) { Debug.LogWarning("Saved game not readable: " + Path.GetFileName(f) + ", " + e.Message); }
        }
        return null;
    }
    public static bool Exists => Look() != null;
    public static string Line => Look()?.line ?? "";   // one line about it, for the title page
    // everything as it was. False when there is nothing to read
    public static bool Read()
    {
        var b = Look(); if (b == null) return false; Apply(b); return true;
    }
    static void Apply(Book b)
    {
        var by = new Dictionary<string, string>(); foreach (var q in b.parts) if (q != null && q.k != null) by[q.k] = q.v ?? "";
        foreach (var p in parts.ToArray()) if (by.TryGetValue(p.key, out var t)) try { p.set(t); } catch (Exception e) { Debug.LogWarning("Saved game: part '" + p.key + "' is damaged and was left out (" + e.Message + ")"); }
        Playing = true; nextAt = Time.unscaledTime + 30f;
    }
    // a new life: what was saved stays as the old file until the first saving of the new one
    public static void Begin() { Creative.Forget(); found = null; looked = true; Playing = true; nextAt = Time.unscaledTime + 20f; dirty = true; Days.Set(1, 9.5f, 31f); }   // (the clock ran on behind the title page)

    // ---------- writing ----------
    // something worth keeping has happened: saved soon, but not more often than twice a minute
    public static void Soon() { if (Playing) dirty = true; }
    public static void Tick() { if (!Playing || Time.unscaledTime < nextAt || !dirty && Time.unscaledTime < nextAt + 240f) return; if (Game.Over || Hud.Fading || Hud.Open == Hud.Page.Form || Player.I == null || Player.I.body.Ragdolled) return; Write(); }
    public static void Write() => Put(false);
    static void Put(bool now)
    {
        if (!Playing || !Allowed || !Player.I || Arena.On) return; dirty = false; nextAt = Time.unscaledTime + 30f; var b = Note();
        string text = JsonUtility.ToJson(b, true), to = File1, fresh = New, old = Old; Settle(); void Do()
        {   // (the paths were asked for on the main thread)
            try { Directory.CreateDirectory(Path.GetDirectoryName(to)); File.WriteAllText(fresh, text, Encoding.UTF8); if (!File.Exists(to)) { File.Move(fresh, to); return; } try { File.Replace(fresh, to, old); } catch (Exception) { File.Copy(to, old, true); File.Copy(fresh, to, true); File.Delete(fresh); } }
            catch (Exception e) { Debug.LogWarning("The game could not be saved: " + e.Message); }
        }
        if (now) Do(); else writing = Task.Run(Do);
    }
    static Book Note()
    {
        var b = new Book { version = VERSION, when = DateTime.Now.ToString("s", CultureInfo.InvariantCulture), line = (Creative.On ? "Creative mode. " : "") + "Day " + Days.Day + ", " + DayNight.Clock + ". " + (Homes.Mine.Real ? Homes.Mine.ToString() : "No fixed address") + ". $" + ((long)Player.I.Money + Bank.Balance).ToString("N0", CultureInfo.InvariantCulture) };
        foreach (var p in parts) try { b.parts.Add(new Piece { k = p.key, v = p.get() ?? "" }); } catch (Exception e) { Debug.LogException(e); }
        return b;
    }
    public static void Rest() { Playing = false; dirty = false; }   // back behind the title page
    static void Settle() { try { writing?.Wait(3000); } catch (Exception) { } writing = null; }
    // the window closes: what is on the way to the disk arrives there first
    static void Quitting() { if (Playing) { Hud.Default(); Put(true); } Settle(); Playing = false; }

    // ---------- the pieces that belong to no other file ----------
    public static void Init()
    {
        Add("money", () => Row(Player.I.Money, Purse.Coins, Bank.Balance, Bank.Loan, Bills.Hospital, Bills.Court, Bills.Refused ? 1 : 0, Bills.Plan, Bills.PlanTill, Trade.Regular, Bank.PaidAt), t =>
        {
            var f = Cells(t); Player.I.Money = Mathf.Max(0, I(f, 0)); Purse.Coins = I(f, 1); Bank.Balance = Mathf.Max(0, I(f, 2)); Bank.Loan = Mathf.Max(0, I(f, 3)); Bills.Hospital = Mathf.Clamp(I(f, 4), 0, Bills.CAP); Bills.Court = Mathf.Max(0, I(f, 5)); Bills.Refused = I(f, 6) == 1; Bills.Plan = Mathf.Clamp(I(f, 7), 0, 2); Bills.PlanTill = I(f, 8); Trade.Regular = I(f, 9); Bank.PaidAt = F(f, 10, -1f); Bills.Known();
        });
        Add("clock", () => Row(Days.Day, DayNight.Hours, Days.Up), t => { var f = Cells(t); Days.Set(Mathf.Max(1, I(f, 0, 1)), F(f, 1, 9.5f), F(f, 2, 24f)); });
        Add("gear", Gears, SetGears); Add("arms", () => Slots(Player.I.arms.slots, i => Ammo.Carried(i), Player.I.arms.cur), t => { var a = Player.I.arms; a.slots.RemoveAll(s => !s.d.melee); a.cur = 0; var n = new int[Ammo.KINDS]; int cur = SetSlots(t, a.slots, n, true); Ammo.Sync(a); for (int i = 0; i < n.Length; i++) Ammo.Set(i, n[i]); a.Select(Mathf.Clamp(cur, 0, a.slots.Count - 1)); Player.I.SetFirstPerson(Player.I.FirstPerson); });
        Add("safe", () => Slots(Store.Safe.guns, i => Store.Safe.ammo[i], Store.Safe.cash), t => Store.Safe.cash = Mathf.Max(0, SetSlots(t, Store.Safe.guns, Store.Safe.ammo)));
        Add("cars", Garage.Keep, Garage.Restore);
        Add("places", () => { var s = new StringBuilder(); foreach (var p in Places.All) if (p.secret && p.known) s.Append(p.name).Append('\n'); return s.ToString(); }, t => { var n = new HashSet<string>(t.Split('\n')); foreach (var p in Places.All) if (p.secret) p.known = n.Contains(p.name); });
        Add("record", () => Row(Stats.Shots, Stats.HitShots, Stats.Headshots, Stats.Kills, Stats.CopKills, Stats.CarsStolen, Stats.Evasions, Stats.MostStars, Stats.Earned, Stats.Spent, Stats.TimesWasted, Stats.TimesBusted, Stats.OnFootM, Stats.DrivenM, Stats.TopKmh, Stats.PlaySeconds), t =>
        { var f = Cells(t); Stats.Shots = I(f, 0); Stats.HitShots = I(f, 1); Stats.Headshots = I(f, 2); Stats.Kills = I(f, 3); Stats.CopKills = I(f, 4); Stats.CarsStolen = I(f, 5); Stats.Evasions = I(f, 6); Stats.MostStars = I(f, 7); Stats.Earned = I(f, 8); Stats.Spent = I(f, 9); Stats.TimesWasted = I(f, 10); Stats.TimesBusted = I(f, 11); Stats.OnFootM = F(f, 12); Stats.DrivenM = F(f, 13); Stats.TopKmh = F(f, 14); Stats.PlaySeconds = F(f, 15); if (Bank.PaidAt < 0f || Bank.PaidAt > Stats.PlaySeconds) Bank.PaidAt = Stats.PlaySeconds; Charges.Clear(); });
        Add("hints", Hud.Hinted, Hud.SetHinted);
        Add("at", Where, SetWhere);   // last: where he is, and how the last evening ended
    }

    // health, stamina, clothes, armour, bag, food
    static string Gears()
    {
        var p = Player.I; var g = p.gear; var s = new StringBuilder(); s.Append(Row(p.body.Health, p.Stamina, g.hunger, g.bag ?? "", g.rig ? 1 : 0, g.gunsHidden ? 1 : 0, g.outfit, g.rod ? 1 : 0, BarrelThermal.Carried));
        foreach (var a in g.worn.Values) s.Append('\n').Append(Row("worn", a.id, a.left)); foreach (var a in g.spare) s.Append('\n').Append(Row("spare", a.id, a.left)); foreach (int o in g.wardrobe) s.Append('\n').Append(Row("cloth", o)); foreach (var kv in g.food) s.Append('\n').Append(Row("food", kv.Key, kv.Value)); return s.ToString();
    }
    static void SetGears(string t)
    {
        var p = Player.I; var g = p.gear; var lines = t.Split('\n'); var f = Cells(lines[0]); p.body.Health = Mathf.Clamp(F(f, 0, 100f), 20f, 100f); p.Stamina = Mathf.Clamp01(F(f, 1, 1f)); g.worn.Clear(); g.spare.Clear(); g.food.Clear(); g.wardrobe.Clear(); g.wardrobe.Add(0);
        for (int i = 1; i < lines.Length; i++)
        {
            var c = Cells(lines[i]); switch (S(c, 0))
            {
                case "worn": case "spare": var a = Gear.Make(S(c, 1)); if (a == null) break; a.left = Mathf.Clamp01(F(c, 2, 1f)); if (S(c, 0) == "worn" && !g.worn.ContainsKey(a.where)) g.worn[a.where] = a; else g.spare.Add(a); break;
                case "cloth": int o = I(c, 1); if (o >= 0 && o < Gear.Outfits.Length) g.wardrobe.Add(o); break; case "food": if (Food.Of(S(c, 1)) != null && I(c, 2) > 0) g.food[S(c, 1)] = Mathf.Min(99, I(c, 2)); break;
            }
        }
        g.bag = Gear.BagOf(S(f, 3)) != null ? S(f, 3) : null; g.rig = I(f, 4) == 1; g.gunsHidden = I(f, 5) == 1; int fit = I(f, 6); g.outfit = g.wardrobe.Contains(fit) ? fit : 0; g.rod = I(f, 7) == 1; BarrelThermal.Carried = Mathf.Clamp(I(f, 8, 3), 0, 6); g.hunger = Mathf.Clamp01(F(f, 2, 1f)); g.Changed();
    }

    // guns with what is in their magazines, and ammunition by calibre. 'more': one number that belongs to it (the gun in his hand, the cash in a safe)
    public static string Slots(List<Arsenal.Slot> guns, Func<int, int> ammo, int more)
    {
        var s = new StringBuilder(); s.Append(more); foreach (var g in guns) if (!g.d.melee) s.Append('\n').Append(Row("gun", g.d.model, g.inMag, g.semi ? 1 : 0)); for (int i = 0; i < Ammo.KINDS; i++) if (ammo(i) > 0) s.Append('\n').Append(Row("ammo", Ammo.All[i].id, ammo(i))); return s.ToString();
    }
    public static int SetSlots(string t, List<Arsenal.Slot> guns, int[] ammo, bool carried = false)   // carried: one gun of a kind (a safe or a boot may hold several)
    {
        guns.RemoveAll(g => !g.d.melee); Array.Clear(ammo, 0, ammo.Length); var lines = t.Split('\n');
        for (int i = 1; i < lines.Length; i++)
        {
            var c = Cells(lines[i]); if (S(c, 0) == "gun") { foreach (var d in Guns.All) if (!d.melee && d.model == S(c, 1) && !(carried && guns.Exists(x => x.d == d))) guns.Add(new Arsenal.Slot { d = d, inMag = Mathf.Clamp(I(c, 2), 0, d.mag), semi = I(c, 3) == 1 }); } else if (S(c, 0) == "ammo") { int k = Ammo.Index(S(c, 1)); if (k >= 0) ammo[k] = Mathf.Clamp(I(c, 2), 0, 100000); }
        }
        return I(lines, 0);
    }

    static string Where()
    {
        var p = Player.I; Vector3 at = Interiors.Inside != null ? Interiors.Inside.door : p.car ? p.car.DoorPoint : p.transform.position; return Row(at.x, at.y, at.z, p.Yaw, Crime.Stars, Game.Over ? Game.WasBusted ? "busted" : "dead" : "", City.P);
    }
    static void SetWhere(string t)
    {
        var f = Cells(t); var p = Player.I; float was = F(f, 6, 54f), k = was > 1f ? City.P / was : 1f; Vector3 at = Ground(new Vector3(F(f, 0, City.PlayerStart.x) * k, 0f, F(f, 2, City.PlayerStart.z) * k));   // (the blocks were 54 m apart until December 2026: the same street corner in the wider city)
        string end = S(f, 5); int stars = Mathf.Clamp(I(f, 4), 0, 5);
        if (end != "") { var q = Care.Nearest(end == "dead" ? PlaceKind.Hospital : PlaceKind.Police, at); if (q != null) at = q.door + Vector3.up * 0.05f; Care.Afterwards(end == "dead"); }   // he closed the game in the ambulance or in handcuffs
        else if (stars > 0) { Bills.Court = Mathf.Min(8000, Bills.Court + 250 * stars); Hud.Toast("A letter from the court about last time: $" + (250 * stars).ToString("N0"), Hud.Note.Police); }
        p.MoveTo(at, F(f, 3)); FrameGen.Cut();
    }
    // a spot one can stand on near this one: out of walls, off the road, inside the city
    public static Vector3 Ground(Vector3 at)
    {
        float E = City.HALF + City.ROAD * 0.5f + 4f; if (float.IsNaN(at.x) || float.IsNaN(at.z)) at = City.PlayerStart; at.x = Mathf.Clamp(at.x, -E, E); at.z = Mathf.Clamp(at.z, -E, E);
        if (City.OnRoad(at.x, at.z)) { var b = City.BlockNear(at); at.x = Mathf.Clamp(at.x, b.x0 + 1.2f, b.x1 - 1.2f); at.z = Mathf.Clamp(at.z, b.z0 + 1.2f, b.z1 - 1.2f); }
        var on = City.BlockAt(at.x, at.z); at.y = (on != null ? City.KERB : 0f) + 0.05f; bool shut = City.InsideBuilding(at, 0.5f) || on != null && (on.kind == City.Kind.Camp || on.kind == City.Kind.Yard); if (!shut && on != null) shut = Physics.CheckCapsule(at + Vector3.up * 0.45f, at + Vector3.up * 1.4f, 0.25f, 1 << 0, QueryTriggerInteraction.Ignore);
        if (!shut) return at; var best = Places.Nearest(at, q => !q.secret && q.kind != PlaceKind.Camp); return best != null ? best.door + Vector3.up * 0.05f : City.PlayerStart;
    }

    // ---------- text in rows of cells: numbers as every country's computer reads them ----------
    public static string Row(params object[] cells) { var s = new StringBuilder(); for (int i = 0; i < cells.Length; i++) { if (i > 0) s.Append('\t'); s.Append(cells[i] is float x ? x.ToString("0.###", CultureInfo.InvariantCulture) : Convert.ToString(cells[i], CultureInfo.InvariantCulture).Replace('\t', ' ').Replace('\n', ' ')); } return s.ToString(); }
    public static string[] Cells(string row) => (row ?? "").Split('\t');
    public static string S(string[] c, int i) => i < c.Length ? c[i] : "";
    public static int I(string[] c, int i, int otherwise = 0) => i < c.Length && int.TryParse(c[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : otherwise;
    public static float F(string[] c, int i, float otherwise = 0f) => i < c.Length && float.TryParse(c[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float v) && !float.IsNaN(v) && !float.IsInfinity(v) ? v : otherwise;
}
