using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// The player's own four walls: bed, fridge, wardrobe, safe, the rent for them, and moving somewhere better. Where the flat can be entered its furniture calls Bed, Fridge, Wardrobe and Safe (HomeSpots);
// until then all of it is reached at the lift lobby of his block.
public static class Household
{
    public const int RENT = 450, MOVING = 180, SHELVES = 24; public static int Weekly = RENT, Owed; public static int Visits;   // Visits: how often he has been home (the tutorial looks at it)
    static readonly Dictionary<string, int> fridge = new Dictionary<string, int>(); static Interact.Spot lobby;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Weekly = RENT; Owed = Visits = 0; fridge.Clear(); lobby = null; market = null; marketWeek = -1; }

    public static void Init()
    {
        lobby = new Interact.Spot { radius = 2.8f, text = () => "Go up to your flat, " + Homes.Mine.Unit, use = p => Door() }; Interact.Finder(p => { var h = Homes.Mine; if (p.car || !h.Real || Interiors.Inside != null || Interiors.CanEnter(h.place) || (h.place.door - p.transform.position).sqrMagnitude > 9f) return null; lobby.at = h.place.door; return lobby; });
        Days.New += Midnight; HomeSpots.Bed = p => { Visits++; Bed(p); }; HomeSpots.Fridge = Fridge; HomeSpots.Wardrobe = Wardrobe; HomeSpots.Safe = Safe;
        SaveGame.Add("flat", () => { var s = new StringBuilder(SaveGame.Row(Weekly, Owed, Visits)); foreach (var kv in fridge) s.Append('\n').Append(SaveGame.Row(kv.Key, kv.Value)); return s.ToString(); }, t =>
        {
            var l = t.Split('\n'); var f = SaveGame.Cells(l[0]); Weekly = Mathf.Clamp(SaveGame.I(f, 0, RENT), 100, 10000); Owed = Mathf.Clamp(SaveGame.I(f, 1), 0, 100000); Visits = SaveGame.I(f, 2); fridge.Clear(); for (int i = 1; i < l.Length; i++) { var c = SaveGame.Cells(l[i]); if (Food.Of(SaveGame.S(c, 0)) != null && SaveGame.I(c, 1) > 0) fridge[SaveGame.S(c, 0)] = Mathf.Min(SHELVES, SaveGame.I(c, 1)); }
        });
    }

    // ---------- rent: every seventh night, from the bank first ----------
    public static int DueIn { get { int d = 8 - ((Days.Day - 1) % 7 + 1); return d; } }   // nights until the next one
    public static bool Locked => Owed > Weekly;   // more than a week behind: the landlord has changed the lock. What lies in the flat stays his
    static void Midnight()
    {
        if (!Homes.Mine.Real || SaveGame.Quiet || !SaveGame.Playing) return; if (DueIn == 1) Phone.Mail("Landlord", "Rent tomorrow: $" + Weekly.ToString("N0") + ". It comes off your account by itself, or out of your pocket. Make sure that it is there.", Household.Letter); if ((Days.Day - 1) % 7 != 0 || Days.Day == 1) return;
        int due = Weekly + Owed; if (Take(due)) { Owed = 0; Phone.Mail("Landlord", "Rent received, $" + due.ToString("N0") + ". Thank you, and mind the lift doors.", null); return; }
        Owed = Mathf.Min(due, Weekly * 4); Phone.Mail("Landlord", Locked ? "Two weeks without rent. I have changed the lock. Your things are safe, but you sleep somewhere else until I have the $" + Owed.ToString("N0") + "." : "No rent this week. You owe me $" + Owed.ToString("N0") + ". Another week like this and I change the lock.", Letter);
    }
    static bool Take(int due) { var p = Player.I; if (!p || Purse.Both < due) return false; int b = Mathf.Min(due, Bank.Balance); Bank.Balance -= b; p.Money -= due - b; Stats.Spent += due; SaveGame.Soon(); return true; }
    public static void Settle() { if (Owed <= 0) return; if (!Take(Owed)) { Hud.Toast("That takes $" + Owed.ToString("N0"), Hud.Note.Bad); return; } Owed = 0; Hud.Toast("The rent is paid", Hud.Note.Good); }
    static void Letter() => Phone.Go("Landlord", Landlord);

    // the landlord's page on the phone
    public static void Landlord(List<Phone.Line> l)
    {
        l.Add(new Phone.Line { text = Homes.Mine.Real ? Homes.Mine.ToString() : "No fixed address", sub = "$" + Weekly.ToString("N0") + " a week. Next rent in " + DueIn + (DueIn == 1 ? " night" : " nights"), icon = Ico.Home, tint = Ui.Green, pick = () => { if (Homes.Mine.Real) { Nav.Set(Homes.Mine.place.door); Hud.Toast("Home is marked on your map", Hud.Note.Good); } } });
        if (Owed > 0) l.Add(new Phone.Line { text = "Pay what you owe", right = "$" + Owed.ToString("N0"), sub = Locked ? "Then the lock is changed back" : "Before the lock is changed", icon = Ico.Cash, tint = Ui.Red, off = Purse.Both < Owed, pick = Settle });
        l.Add(new Phone.Line { text = "Move somewhere else", sub = "What is to let this week", icon = Ico.Key, pick = () => Phone.Go("To let", ToLet) });
    }

    // ---------- moving ----------
    class Let { public Address at; public int rent, first; public string note; }
    static List<Let> market; static int marketWeek = -1;
    static void ToLet(List<Phone.Line> l)
    {
        int week = (Days.Day - 1) / 7; if (market == null || marketWeek != week)
        {
            marketWeek = week; market = new List<Let>(); var r = new System.Random(week * 7919 + (Homes.Mine.Real ? Homes.Mine.place.id * 31 + Homes.Mine.floor : 0)); int flats = 0, condos = 0;
            for (int i = 0; i < 200 && (flats < 2 || condos < 2); i++)
            {
                var a = Homes.Random(r); if (!a.Real || Homes.Mine.Real && a.place == Homes.Mine.place) continue; bool condo = a.place.kind == PlaceKind.Condo; if (condo ? condos >= 2 : flats >= 2) continue; if (condo) condos++; else flats++;
                bool sea = Mathf.Max(a.place.door.x, -a.place.door.z) > City.HALF - 5f * City.P; int rent = condo ? 950 + a.floor * 14 + (sea ? 250 : 0) : 400 + a.floor * 5 + (sea ? 60 : 0); rent = Mathf.RoundToInt(rent / 10f) * 10; market.Add(new Let { at = a, rent = rent, first = rent + MOVING, note = (condo ? "Condominium with pool" : "Flat") + ", floor " + a.floor + (sea ? ", near the sea" : "") + ", " + Nav.District(a.place.door) });
            }
        }
        foreach (var q in market)
        {
            var k = q; l.Add(new Phone.Line { text = k.at.ToString(), right = "$" + k.rent.ToString("N0") + " / week", sub = k.note, icon = k.at.place.kind == PlaceKind.Condo ? Ico.Key : Ico.Home, pick = () => Phone.Go("To let", o => Viewing(o, k)) });
        }
    }
    static void Viewing(List<Phone.Line> l, Let k)
    {
        bool can = Owed == 0 && Purse.Both >= k.first; l.Add(new Phone.Line { text = k.at.ToString(), sub = k.note + ". On " + Nav.Street(k.at.place.door), icon = Ico.Pin, pick = () => { Nav.Set(k.at.place.door); Hud.Toast("Marked on your map", Hud.Note.Good); } });
        l.Add(new Phone.Line { text = "Take it", right = "$" + k.first.ToString("N0"), sub = Owed > 0 ? "Pay the old rent first" : "First week and $" + MOVING + " for the removal van. Everything in your flat moves with you", icon = Ico.Check, tint = Ui.Green, off = !can, pick = () => Move(k) });
    }
    static void Move(Let k)
    {
        if (Owed > 0 || Interiors.Inside != null && Homes.Mine.Real && Interiors.Inside == Homes.Mine.place || !Take(k.first)) { Hud.Toast(Owed > 0 ? "Pay the old rent first" : Interiors.Inside != null ? "Go outside first: the removal men want to start" : "That takes $" + k.first.ToString("N0"), Hud.Note.Bad); return; }
        Homes.Mine = k.at; Weekly = k.rent; market = null; Nav.Set(k.at.place.door); Phone.Home(); Hud.Toast("Your new address: " + k.at, Hud.Note.Good); Phone.Mail("Landlord", "The keys are in the letterbox. " + k.at + ", $" + k.rent.ToString("N0") + " a week.", Letter); SaveGame.Soon();
    }

    // ---------- at home ----------
    static bool Shut() { if (!Locked) return false; Hud.Toast("The lock has been changed. The landlord wants $" + Owed.ToString("N0") + " (phone, Contacts)", Hud.Note.Bad); return true; }
    static void Door()
    {
        Visits++; Hud.List("Home", Homes.Mine + ", " + Nav.District(Homes.Mine.place.door), () =>
        {
            var o = new List<Hud.Offer>(); if (Locked) { o.Add(new Hud.Offer { name = "Locked out", note = "The landlord has changed the lock. Pay what you owe and it is yours again.", price = "$" + Owed.ToString("N0"), icon = Ico.Key, tint = Ui.Red, enabled = Purse.Both >= Owed, pick = Settle }); return o; }
            o.Add(new Hud.Offer { name = "Bed", note = "Sleep, and save the game", icon = Ico.Bed, tint = Ui.Blue, pick = () => Bed(Player.I) }); o.Add(new Hud.Offer { name = "Fridge", note = Stored == 0 ? "Empty" : Stored + " of " + SHELVES + " things in it", icon = Ico.Food, pick = () => Fridge(Player.I) });
            o.Add(new Hud.Offer { name = "Wardrobe", note = Player.I.gear.wardrobe.Count + (Player.I.gear.wardrobe.Count == 1 ? " set of clothes" : " sets of clothes"), icon = Ico.Shirt, pick = () => Wardrobe(Player.I) }); o.Add(new Hud.Offer { name = "Safe", note = Store.Safe.Empty ? "Empty. Nobody finds what you put here" : "Guns, ammunition, money", icon = Ico.Key, pick = () => Safe(Player.I) });
            o.Add(new Hud.Offer { name = "Letterbox", note = Owed > 0 ? "The landlord wants $" + Owed.ToString("N0") : "Rent: $" + Weekly.ToString("N0") + " in " + DueIn + (DueIn == 1 ? " night" : " nights"), price = Owed > 0 ? "Pay" : null, icon = Ico.Mail, tint = Owed > 0 ? Ui.Red : (Color?)null, enabled = Owed > 0 && Purse.Both >= Owed, pick = Settle }); return o;
        });
    }
    public static void Bed(Player p)
    {
        if (!p || Shut()) return; bool seen = Crime.Stars > 0 && Crime.Seen, hurt = p.body.Health < 99.5f; Hud.List("Bed", Days.Tired ? "You have been up for " + Mathf.RoundToInt(Days.Awake) + " hours" : "You are not tired yet", () => new List<Hud.Offer>
        {
            new Hud.Offer { name = "Sleep until seven", note = seen ? "Not with the police at the door" : Days.Tired ? "Health to 100%. The game is saved." : "You lie awake and look at the ceiling. Come back later in the day.", icon = Ico.Moon, tint = Ui.Blue, enabled = Days.Tired && !seen, close = true, pick = () => Trade.Sleep(Days.Until(7f), 100f, 0f) },
            new Hud.Offer { name = "Lie down for an hour", note = seen ? "Not with the police at the door" : hurt ? "Health to 50% at least, stamina full. The game is saved." : "Stamina full. The game is saved.", icon = Ico.Bed, enabled = !seen, close = true, pick = () => Trade.Sleep(1f, 50f, 0f) },
        });
    }
    static int Stored { get { int n = 0; foreach (int k in fridge.Values) n += k; return n; } }
    public static void Fridge(Player p)
    {
        if (!p || Shut()) return; Hud.List("Fridge", "What is in it keeps. " + SHELVES + " things fit in.", () =>
        {
            var o = new List<Hud.Offer>(); var g = p.gear; int room = SHELVES - Stored; foreach (var kv in new List<KeyValuePair<string, int>>(fridge)) { var d = Food.Of(kv.Key); if (d == null || kv.Value <= 0) continue; string id = kv.Key; bool can = g.CanPack(d); o.Add(new Hud.Offer { name = "Take " + d.name.ToLowerInvariant(), note = kv.Value + " here. " + d.Effect + (can ? "" : ". No room in your pockets"), price = "Out", icon = d.sort == Dish.Sort.Drink ? Ico.Cup : Ico.Food, enabled = can, pick = () => { Put(id, -1); g.Pack(id); } }); if (d.fill < 0.1f || g.Room > 0.03f) o.Add(new Hud.Offer { name = (d.sort == Dish.Sort.Drink ? "Drink " : "Eat ") + d.name.ToLowerInvariant(), note = d.Effect, price = "Now", icon = d.sort == Dish.Sort.Drink ? Ico.Cup : Ico.Food, tint = Ui.Green, pick = () => { Put(id, -1); g.Consume(d); } }); }
            foreach (var kv in new List<KeyValuePair<string, int>>(g.food)) { var d = Food.Of(kv.Key); if (d == null || kv.Value <= 0 || d.sort == Dish.Sort.Medicine) continue; string id = kv.Key; o.Add(new Hud.Offer { name = "Put in " + d.name.ToLowerInvariant(), note = "You carry " + kv.Value, price = "In", icon = d.sort == Dish.Sort.Drink ? Ico.Cup : Ico.Food, enabled = room > 0, pick = () => { if (g.Count(id) <= 0) return; g.Pack(id, -1); Put(id, 1); } }); }
            if (o.Count == 0) o.Add(new Hud.Offer { name = "Empty", note = "Buy something to take away and put it in here.", icon = Ico.Info, enabled = false }); return o;
        });
    }
    static void Put(string id, int n) { fridge.TryGetValue(id, out int k); k += n; if (k <= 0) fridge.Remove(id); else fridge[id] = k; SaveGame.Soon(); }
    public static void Wardrobe(Player p) { if (!p || Shut()) return; Hud.Counter("Wardrobe", null, _ => Trade.OutfitWares(false), 0, "Other clothes: witnesses describe somebody else"); }
    public static void Safe(Player p) { if (!p || Shut()) return; Trade.OpenSafe(); }
}
