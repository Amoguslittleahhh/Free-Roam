using System;
using System.Collections.Generic;
using UnityEngine;

// What happens after the worst: the hospital that puts the player together again and its bill, the police station with its list of charges. Nobody is ruined by either: what cannot be paid is owed, and what is owed has a limit.
public static class Care
{
    // set by whoever builds the rooms: where one wakes up in this building (a ward bed, a cell bench), and which way one faces. Without them, or when they return null, it is the street door.
    public static Func<Place, (Vector3 at, float yaw)?> Bed, Cell;
    static int shots, knocks, wanted, lost; static bool gaveUp; static string taken; static Place ward, station;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Bed = Cell = null; shots = knocks = wanted = lost = 0; gaveUp = false; taken = null; ward = station = null; }

    // every hurt of this life, for the surgeon's bill
    public static void Hurt(float dmg, Human by) { if (by != null && by.Gun) shots++; else if (dmg > 8f) knocks++; }
    public static void Healed() { shots = knocks = 0; }

    // the nearest one, whether or not the city has registered its places yet
    public static Place Nearest(PlaceKind k, Vector3 at)
    {
        var p = Places.Nearest(k, at); if (p != null) return p; Vector3 door = k == PlaceKind.Hospital ? City.HospitalDoor : k == PlaceKind.Police ? City.PoliceDoor : City.GunShopDoor; var b = City.BlockAt(door.x, door.z); if (b == null) return null; Vector3 mid = new Vector3((b.x0 + b.x1) * 0.5f, door.y, (b.z0 + b.z1) * 0.5f);
        return new Place { kind = k, name = k == PlaceKind.Hospital ? "City Hospital" : k == PlaceKind.Police ? "Central Police Division" : "Back room", block = b, door = door, outward = (door - mid).normalized, lot = new Rect(b.x0, b.z0, b.x1 - b.x0, b.z1 - b.z0) };
    }

    // called in the moment of death, before the search is called off
    public static void Died(Player p)
    {
        wanted = Crime.Stars; Vector3 at = p.car ? p.car.transform.position : p.body.hips ? p.body.hips.position : p.transform.position; ward = Nearest(PlaceKind.Hospital, at); taken = null; Hud.EndTalk();
        if (wanted > 0 && !p.car && p.arms.Cur is Arsenal.Slot s && !s.d.melee) { taken = s.d.name; p.arms.slots.Remove(s); p.arms.cur = 0; }   // the police pick up what lay beside him; what was put away nobody looks for
        lost = Mathf.Min(500, Mathf.FloorToInt(Mathf.Max(0, p.Money - 100) * 0.15f));
    }

    public static void Wake(Player p)
    {
        Vector3 door = ward != null ? ward.door : City.HospitalDoor; Lay(p, ward, Bed, door); p.body.Health = 100f; p.gear.Feed(0.7f); p.Money -= Mathf.Min(lost, p.Money);
        int nights = Mathf.Clamp(1 + (shots + knocks) / 5, 1, 3), operated = Mathf.Min(4, shots), set = Mathf.Min(2, knocks); var rows = new List<(string, int)> { ("Ambulance", 274), ("Emergency department", 140) };
        if (operated > 0) rows.Add(("Surgery, " + operated + (operated == 1 ? " bullet removed" : " bullets removed"), 380 * operated)); if (set > 0 || operated == 0) rows.Add(("Fractures and bruises treated", 240 * Mathf.Max(1, set))); if (operated > 2) rows.Add(("Blood, " + (operated - 1) + " bags", 85 * (operated - 1)));
        rows.Add(("Ward bed, " + nights + (nights == 1 ? " night" : " nights"), 62 * nights)); rows.Add(("Medicine and dressings", 48)); int sum = 0; foreach (var r in rows) sum += r.Item2;
        int sub = sum / 2; rows.Add(("Resident subsidy, 50%", -sub)); sum -= sub; if (Bills.Insured) { int paid = Mathf.RoundToInt(Mathf.Max(0, sum - Bills.EXCESS) * Bills.Cover); rows.Add((Bills.PlanName(Bills.Plan) + " pays", -paid)); sum -= paid; }
        Healed(); Charges.Clear(); Days.Skip((nights - 1) * 24f + Days.Until(9f));
        string note = "You wake up after " + nights + (nights == 1 ? " night" : " nights") + ", patched up and fed."; if (lost > 0) note += " $" + lost.ToString("N0") + " from your pockets went missing on the way."; if (taken != null) note += " The police took the " + taken + " that lay beside you."; if (wanted > 0 && p.arms.slots.Count > 1) note += " What you had put away was handed back with your clothes."; if (Bank.Balance > 0) note += " Your savings are untouched."; lost = 0; taken = null;
        if (Hud.Unattended) { Bills.Owe(sum, false); return; }
        int bill = sum, both = Purse.Both; Hud.Form(new Hud.Paper
        {
            icon = Ico.Hospital, tint = Ui.Red, title = ward != null ? ward.name : "Hospital", sub = "Discharge and bill", rows = rows, total = "To pay", sum = bill, note = note, escape = 1,
            picks = new List<Hud.Choice>
            {
                new Hud.Choice { label = "Pay $" + bill.ToString("N0") + " now", note = both >= bill ? "Cash first, the rest from your savings. Then it is settled." : "You have $" + both.ToString("N0") + " in all.", enabled = both >= bill, pick = () => { Purse.PayBoth(bill); Hud.Toast("Hospital bill paid", Hud.Note.Good); } },
                new Hud.Choice { label = "Pay in instalments", note = "A fifth of everything you earn goes to the hospital until it is paid. No interest.", pick = () => { Bills.Owe(bill, false); Hud.Toast("You owe the hospital $" + Bills.Hospital.ToString("N0"), Hud.Note.Info); } },
                new Hud.Choice { label = "Leave without paying", note = "A collector will call, the debt grows by 3% a day, and until it is settled the hospital treats you in emergencies only.", quiet = true, pick = () => { Bills.Owe(bill, true); Hud.Toast("You left without paying $" + bill.ToString("N0"), Hud.Note.Bad); } },
            }
        });
    }

    // the game was closed in the ambulance or in handcuffs: the bill or the summons lies in the letterbox
    public static void Afterwards(bool dead)
    {
        var p = Player.I; if (!p) return; if (dead) { p.body.Health = 100f; p.gear.Feed(0.5f); int lose = Mathf.Min(500, Mathf.FloorToInt(Mathf.Max(0, p.Money - 100) * 0.15f)); p.Money -= lose; Bills.Owe(Bills.Insured ? 160 : 640, false); Hud.Toast("Discharged from hospital. The bill goes on your account", Hud.Note.Info); return; }
        p.arms.slots.RemoveAll(s => !s.d.melee); p.arms.cur = 0; p.arms.Select(0); Ammo.Empty(); p.gear.gunsHidden = false; Bills.Court = Mathf.Min(8000, Bills.Court + 700); Hud.Toast("Released. You owe the court $" + Bills.Court.ToString("N0"), Hud.Note.Info);
    }

    static void Lay(Player p, Place where, Func<Place, (Vector3 at, float yaw)?> room, Vector3 door)
    {
        (Vector3 at, float yaw)? spot = null; try { if (where != null && room != null) spot = room(where); } catch (Exception e) { Debug.LogException(e); }
        if (Interiors.Inside != null) Interiors.Leave(); p.Respawn(door + Vector3.up * 0.05f); if (spot.HasValue) p.MoveTo(spot.Value.at, spot.Value.yaw); Nav.Set(null);
    }

    // ---------- arrest ----------
    public static void Arrested(Player p) { gaveUp = Crime.Surrendering; station = Nearest(PlaceKind.Police, p.car ? p.car.transform.position : p.transform.position); Hud.EndTalk(); }

    public static void Book(Player p)
    {
        var guns = new List<string>(); foreach (var s in p.arms.slots) if (!s.d.melee) guns.Add(s.d.name); bool rounds = Ammo.Any; p.arms.slots.RemoveAll(s => !s.d.melee); p.arms.cur = 0; Ammo.Empty(); p.gear.gunsHidden = false;
        p.body.HandsUp = false; float health = p.body.Health; Lay(p, station, Cell, station != null ? station.door : City.PoliceDoor); p.body.Health = Mathf.Max(health, 40f);
        var rows = Charges.List(guns.Count, rounds); int fines = 0; foreach (var r in rows) fines += r.Item2; if (rows.Count == 0) { rows.Add(("Disorderly behaviour", 200)); fines = 200; } Charges.Clear(); if (gaveUp) { int off = Mathf.RoundToInt(fines * 0.4f); rows.Add(("You gave yourself up, 40% off", -off)); fines -= off; }
        int both = Purse.Both, bail = Mathf.CeilToInt(fines * 0.3f), night = Mathf.Max(0, fines - 800); bool poor = both < bail; string seized = guns.Count > 0 ? "Seized: " + string.Join(", ", guns) + (rounds ? " and all ammunition." : ".") : rounds ? "Your ammunition was seized." : "Nothing was found on you."; seized += " What lies in your safe at home or in a boot is still yours.";
        void Out(float hours) { Days.Skip(hours); p.gear.Feed(0.5f); }
        void Owed(int d) { Bills.Court = Mathf.Min(8000, Bills.Court + d); }
        if (Hud.Unattended) { Owed(night); Out(Days.Until(7f)); return; }
        var picks = new List<Hud.Choice>
        {
            new Hud.Choice { label = "Pay the fines, $" + fines.ToString("N0"), note = both >= fines ? "Out in an hour, and the matter is closed." : "You have $" + both.ToString("N0") + " in all.", enabled = both >= fines, pick = () => { Purse.PayBoth(fines); Out(1f); Hud.Toast("Fines paid. You are free to go.", Hud.Note.Good); } },
            new Hud.Choice { label = "Bail, $" + bail.ToString("N0"), note = "Out in two hours. The other $" + (fines - bail).ToString("N0") + " are taken from what you earn, a fifth at a time.", enabled = both >= bail, pick = () => { Purse.PayBoth(bail); Owed(fines - bail); Out(2f); Hud.Toast("Out on bail. You owe the court $" + Bills.Court.ToString("N0"), Hud.Note.Info); } },
            new Hud.Choice { label = "A night in the cell", note = "Out at seven in the morning. A night counts for $800 of the fines" + (night > 0 ? "; the other $" + night.ToString("N0") + " are taken from what you earn." : ": nothing is left to pay."), pick = () => { Owed(night); Out(Days.Until(7f)); Hud.Toast(night > 0 ? "Released. You owe the court $" + Bills.Court.ToString("N0") : "Released. Nothing left to pay.", Hud.Note.Info); } },
        };
        if (poor) picks.Insert(2, new Hud.Choice { label = "Ask for legal aid", note = "For people who cannot pay bail. The lawyer gets half of it dropped; you stay one night, and $" + Mathf.Max(0, fines / 2 - 800).ToString("N0") + " are left to pay off.", pick = () => { Owed(Mathf.Max(0, fines / 2 - 800)); Out(Days.Until(7f)); Hud.Toast("Your lawyer got half of it dropped", Hud.Note.Good); } });
        Hud.Form(new Hud.Paper { icon = Ico.Police, tint = Ui.Blue, title = station != null ? station.name : "Police station", sub = "Booking", rows = rows, total = "Fines", sum = fines, note = seized, picks = picks, escape = picks.Count - 1 });
    }
}

// What the police can charge him with. Crime.Report hands each deed over (Charges.Note); what nobody could pin on him before the search ended is forgotten. If nobody hands anything over, the session's record tells what happened.
public static class Charges
{
    static readonly Dictionary<string, (int n, float last)> deeds = new Dictionary<string, (int, float)>(); static int kills, cops, cars, shots, was; static bool told;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { deeds.Clear(); kills = cops = cars = shots = was = 0; told = false; }
    public static void Tick() { int s = Crime.Stars; if (was > 0 && s == 0 && !Game.Over) Clear(); was = s; }
    const float DAY = 2880f;   // seconds of play

    public static void Note(Crime.Kind k) { told = true; Note(k.ToString()); }
    public static void Note(string s)   // (also deeds that are nobody's business but the grey jobs': "Smuggling", "Theft")
    {
         deeds.TryGetValue(s, out var d); if (d.n > 0 && Time.time - d.last < 2f && (s == "Gunshot" || s == "ThreatenCop" || s == "Vandalism")) { deeds[s] = (d.n, Time.time); return; } deeds[s] = (d.n + 1, Time.time);   // a burst of fire is one deed
    }
    static (string text, int fine) Of(string k) => k switch
    {
        "Gunshot" => ("Firing a gun in public", 400), "Assault" => ("Assault", 250), "AssaultCop" => ("Assaulting an officer", 600), "Kill" => ("Killing", 1500), "KillCop" => ("Killing an officer", 2500), "Carjack" => ("Taking a car by force", 400), "RunOver" => ("Running somebody over", 500),
        "CarCrash" => ("Dangerous driving", 100), "Vandalism" => ("Damage to property", 120), "Explosion" => ("Causing an explosion", 1200), "ThreatenCop" => ("Threatening an officer", 350), "GunSeen" => ("Carrying a gun openly", 300), "Trespass" => ("Trespassing", 150), "Theft" => ("Theft", 250), "Robbery" => ("Robbery", 700), "Smuggling" => ("Handling smuggled goods", 450), "Speeding" => ("Speeding", 130), _ => ("Breach of the peace", 200)
    };
    public static List<(string, int)> List(int guns, bool rounds)
    {
        var o = new List<(string, int)>(); if (!told) { Guess("Kill", Stats.Kills - Stats.CopKills - kills); Guess("KillCop", Stats.CopKills - cops); Guess("Carjack", Stats.CarsStolen - cars); if (Stats.Shots > shots) Guess("Gunshot", 1); }
        void Guess(string k, int n) { if (n > 0) deeds[k] = (n, Time.time); }
        foreach (var kv in deeds) { if (Time.time - kv.Value.last > DAY) continue; var (text, fine) = Of(kv.Key); int n = Mathf.Min(kv.Value.n, 5); o.Add((n > 1 ? text + ", " + (kv.Value.n > 5 ? "5 counts and more" : n + " counts") : text, fine * n)); }
        o.Sort((a, b) => b.Item2.CompareTo(a.Item2)); if (guns > 0) o.Add((guns > 1 ? "Possessing firearms, " + guns : "Possessing a firearm", 350 * Mathf.Min(guns, 4))); if (rounds) o.Add(("Possessing ammunition", 150)); return o;
    }
    public static void Clear() { deeds.Clear(); kills = Stats.Kills - Stats.CopKills; cops = Stats.CopKills; cars = Stats.CarsStolen; shots = Stats.Shots; }
}
