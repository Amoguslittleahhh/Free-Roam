using System;
using System.Collections.Generic;
using UnityEngine;

// What is sold where, for how much, and what buying it does. Interiors call Open at a counter; as long as a building has no inside, the same counter is reached at its street door.
public static class Trade
{
    public static bool Sells(PlaceKind k) => k == PlaceKind.GunDealer || k == PlaceKind.Hospital || k == PlaceKind.Convenience || k == PlaceKind.Hawker || k == PlaceKind.Mall || k == PlaceKind.Clothes || k == PlaceKind.Outfitter || k == PlaceKind.Petrol || k == PlaceKind.Workshop || k == PlaceKind.Bank || k == PlaceKind.Hotel || k == PlaceKind.Cycles;

    static Place near; static float nearT; static Interact.Spot door, boot; static Vehicle bootOf; static int regular;   // regular: dollars spent at dealers so far; they show their better goods to people they know
    static bool greeted; static readonly PlaceKind[] basics = { PlaceKind.Hospital, PlaceKind.GunDealer }; static readonly Place[] stand = new Place[2];
    public static int Regular { get => regular; set => regular = Mathf.Max(0, value); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Slept = 0; greeted = false; near = null; nearT = 0f; door = boot = null; bootOf = null; regular = 0; stand[0] = stand[1] = null; carColour = 0; }

    // the doors and the boot of his car; called once when the game starts (his own front door: Household)
    public static void Init()
    {
        door = new Interact.Spot { radius = 2.6f, inCar = true, text = () => near == null ? "" : near.secret && !near.known ? "Knock at the steel door" : near.kind == PlaceKind.GunDealer ? "Go down to " + near.name : near.kind == PlaceKind.Hospital ? near.name + ": reception" : near.kind == PlaceKind.Bank || near.kind == PlaceKind.Hotel ? near.name : (near.kind == PlaceKind.Hawker ? "Order food at " : "Shop at ") + near.name, use = p => { if (near.secret && !near.known) { Synth.Play2D(Synth.Thud(), 0.6f); Hud.Toast("Nobody opens. Ask around first: somebody has to send you.", Hud.Note.Info); } else Open(near); } };
        boot = new Interact.Spot { radius = 1.5f, text = () => "Open the boot, " + (bootOf ? Garage.Plate(bootOf) : ""), use = p => { if (bootOf) OpenStore("Boot", Garage.Plate(bootOf) + ", " + bootOf.Title + ". Lost if the car is lost.", Garage.Boot(bootOf)); } };
        Interact.Finder(FindDoor); Interact.Finder(FindBoot);
    }
    static Interact.Spot FindDoor(Player p)
    {
        Vector3 at = p.Where;
        if (Time.unscaledTime >= nearT)
        {   // the nearest door that sells, looked for three times a second
            nearT = Time.unscaledTime + 0.3f; near = null; float bd = 144f; void Try(Place q) { float d = (Counter(q) - at).sqrMagnitude; if (d < bd && !Interiors.CanEnter(q)) { bd = d; near = q; } }
            for (int i = 0; i < Places.All.Count; i++) { var q = Places.All[i]; if (Sells(q.kind)) Try(q); } for (int i = 0; i < 2; i++) if (Places.Nearest(basics[i], at) == null) { stand[i] ??= Care.Nearest(basics[i], at); if (stand[i] != null) Try(stand[i]); }
        }
        if (near == null || Interiors.Inside != null) return null; if (p.car) { if (near.kind != PlaceKind.Workshop && near.kind != PlaceKind.Petrol || Mathf.Abs(p.car.Kmh) > 6f) return null; door.radius = 11f; } else door.radius = near.open ? 3.6f : 2.6f; door.at = Counter(near); if (!greeted && near.kind != PlaceKind.GunDealer) { greeted = true; Hud.Hint("shop", "E", "Shop here", "", "What you buy to take away goes into your pockets", "I", "Everything you carry"); } return door;
    }
    static Vector3 Counter(Place p) => p.open ? p.counter : p.door;   // an open hall (hawker centre, petrol station) is served where the counter stands
    static Interact.Spot FindBoot(Player p)
    {
        if (p.car) return null; var v = Garage.Near(p, p.transform.position, 6f); if (!v || v.driver || v.rb.linearVelocity.sqrMagnitude > 1f) return null; bootOf = v; boot.at = v.transform.position - v.transform.forward * (v.S.L * 0.5f + 0.35f); boot.at.y = p.transform.position.y; return boot;
    }

    // ---------- the counters ----------
    public static void Open(Place p, string section = null)
    {
        if (p == null || Hud.I == null || Game.Over) return; if (p.kind != PlaceKind.GunDealer && p.kind != PlaceKind.Hospital && !Hud.MenuOpen && !Exposure.Served(Counter(p))) return;   // nobody serves somebody with a gun in sight; dealers do not mind, doctors have to
        if (section != null) { Section(p, section.ToLowerInvariant()); return; }
        switch (p.kind)
        {
            case PlaceKind.GunDealer: p.known = true; Dealer(p, 0); break;
            case PlaceKind.Outfitter: Outfitter(p, 0); break;
            case PlaceKind.Clothes: Clothes(p); break;
            case PlaceKind.Convenience: Eat(p, "Snacks and drinks, day and night", Food.Shelf, 0); break;
            case PlaceKind.Hawker: Eat(p, "Order at the stall and find a table", Food.Hawker, 0); break;
            case PlaceKind.Hospital: Clinic(p, 0); break;
            case PlaceKind.Petrol: Petrol(p, 0); break;
            case PlaceKind.Workshop: Workshop(p, 0); break;
            case PlaceKind.Bank: Counter(p, 0); break;
            case PlaceKind.Hotel: Hotel(p); break;
            case PlaceKind.Cycles: Cycles.Shop(p); break;   // (CYCLES)
            case PlaceKind.Mall: Hud.List(p.name, "Five floors, air-conditioned", () => new List<Hud.Offer>
            {
                Go("Food court", "Hawker dishes under one roof", Ico.Food, () => Open(p, "food")), Go("Fashion", "Sets of clothes, caps, jackets", Ico.Shirt, () => Open(p, "clothes")), Go("Sports and outdoor", "Helmets, pads, shoes, bags", Ico.Shoe, () => Open(p, "sports")),
                Go("Convenience store", "Snacks and drinks to go", Ico.Bag, () => Open(p, "convenience")), Go("Pharmacy", "First-aid kits, bandages, painkillers", Ico.Pill, () => Open(p, "pharmacy")), Go(Bank.NAME, "Savings, loans, insurance", Ico.Cash, () => Open(p, "bank")),
            }); break;
        }
    }
    static void Section(Place p, string s)
    {
        switch (s)
        {
            case "food": case "hawker": Eat(p, "Food court", Food.Hawker, 0); break; case "clothes": case "fashion": Clothes(p); break; case "sports": case "outfitter": Outfitter(p, 0); break; case "convenience": case "kiosk": Eat(p, "Snacks and drinks", Food.Shelf, 0); break;
            case "vending": Vending(); break; case "pharmacy": Clinic(p, 1); break; case "treatment": case "reception": Clinic(p, 0); break; case "bank": Counter(p, 0); break; case "insurance": Counter(p, 2); break; case "guns": Dealer(p, 0); break; case "ammo": case "ammunition": Dealer(p, 1); break;
            case "workshop": Workshop(p, 0); break; case "cars": Workshop(p, 2); break; case "hotel": Hotel(p); break; default: Debug.LogWarning("Trade: no section " + s); break;
        }
    }
    static Hud.Offer Go(string name, string note, Ico icon, Action pick) => new Hud.Offer { name = name, note = note, icon = icon, pick = pick };
    public static void Vending() => Eat(null, "Coins or card", Food.Vending, 0, "Vending machine");

    static bool Pay(int cents) { if (Purse.Pay(cents)) return true; Ui.SndDeny(); return false; }
    static bool Buy(int dollars, Action give) { if (!Pay(dollars * 100)) return false; give(); return true; }

    // ---------- food ----------
    static readonly string[] eatTabs = { "Eat here", "Take away" };
    static void Eat(Place p, string sub, string[] menu, int tab, string title = null)
    {
        string name = title ?? p?.name ?? "Food"; Hud.List(name, sub, () => FoodOffers(menu, tab == 1, tab == 0 && menu == Food.Hawker)); Hud.Sections(eatTabs, tab, i => Eat(p, sub, menu, i, title));
    }
    static List<Hud.Offer> FoodOffers(string[] menu, bool away, bool table)
    {
        var o = new List<Hud.Offer>(); var g = Player.I.gear; int left = g.FoodRoom - g.FoodCount;
        foreach (var id in menu)
        {
            var d = Food.Of(id); if (d == null) continue; bool drug = d.sort == Dish.Sort.Medicine, room = away ? g.CanPack(d) : d.fill < 0.1f || g.Room > 0.03f; int have = g.Count(id); string more = drug ? (have > 0 ? " You have " + have + "." : "") : away ? (room ? " Room for " + left + " more" + (have > 0 ? ", you have " + have + " of these." : ".") : " No room left: eat something, or carry a bag.") : room ? "" : " You cannot eat another bite.";
            o.Add(new Hud.Offer { name = d.name, note = d.Effect + ". " + d.story + more, price = Purse.S(d.cents), icon = drug ? Ico.Pill : d.sort == Dish.Sort.Drink ? Ico.Cup : Ico.Food, tint = drug ? Ui.Green : (Color?)null, enabled = room && Purse.Can(d.cents), pick = () => { if (!Pay(d.cents)) return; if (away) { g.Pack(d.id); Hud.Hint("eat", "B", "Eat what you carry", "I", "Everything you carry"); } else if (table && Meals.Order(d)) Hud.I.Show(Hud.Page.None); else { g.Consume(d); if (table) Days.Skip(d.minutes / 60f); } } });
        }
        if (menu == Food.Shelf) { int packs = BarrelThermal.Carried; o.Add(new Hud.Offer { name = "Gel ice pack", note = "For lunch boxes and sprained ankles. Cools a hot barrel, too (C). You have " + packs + " of 6.", price = "$6", icon = Ico.Bag, tint = Ui.Blue, enabled = packs < 6 && Purse.Can(600), pick = () => { if (Pay(600)) BarrelThermal.Carried++; } }); }
        return o;
    }

    // ---------- hospital ----------
    static readonly string[] clinicTabs = { "Treatment", "Pharmacy", "Bills", "Insurance" };
    static void Clinic(Place p, int tab)
    {
        string name = p.name; Hud.List(name, tab == 0 ? "A doctor can see you now" : tab == 1 ? "Take them when you need them: they are on your inventory page" : tab == 2 ? "What you owe, and how you would like to pay it" : "Pays most of a hospital bill. A game week lasts 5.6 hours of play.", () => tab switch { 0 => Treat(), 1 => FoodOffers(Food.Pharmacy, true, false), 2 => BillOffers(), _ => InsureOffers() });
        if (p.kind == PlaceKind.Hospital) Hud.Sections(clinicTabs, tab, i => Clinic(p, i));
    }
    static List<Hud.Offer> Treat()
    {
        var o = new List<Hud.Offer>(); var b = Player.I.body; int hurt = Mathf.RoundToInt(100f - b.Health); if (hurt < 1) { o.Add(new Hud.Offer { name = "Nothing to treat", note = "The doctor finds nothing wrong with you.", icon = Ico.Check, tint = Ui.Green, enabled = false }); return o; }
        int full = 30 + hurt * 5, cost = Bills.Insured ? Mathf.Min(full, Bills.EXCESS + Mathf.RoundToInt(Mathf.Max(0, full - Bills.EXCESS) * (1f - Bills.Cover))) : full; bool only = Bills.EmergencyOnly, bad = b.Health < 35f; void Heal() { b.Health = 100f; Care.Healed(); Days.Skip(1f); Hud.Toast("Treated and discharged", Hud.Note.Good); }
        if (only && !bad) { o.Add(new Hud.Offer { name = "Emergencies only", note = "With $" + Bills.Hospital.ToString("N0") + " unpaid, the hospital treats you when your life is in danger, not before. Settle the bill or agree to instalments.", icon = Ico.Hospital, tint = Ui.Red, enabled = false }); return o; }
        o.Add(new Hud.Offer { name = "Full treatment", note = "Health " + Mathf.RoundToInt(b.Health) + "% to 100%, about an hour" + (cost < full ? ". " + Bills.PlanName(Bills.Plan) + " pays $" + (full - cost) : ""), price = "$" + cost, icon = Ico.Hospital, tint = Ui.Red, enabled = Purse.Can(cost * 100), pick = () => { if (Pay(cost * 100)) Heal(); } });
        if (hurt > 25) o.Add(new Hud.Offer { name = "Dressings only", note = "Health +25", price = "$" + 70, icon = Ico.Pill, tint = Ui.Green, enabled = Purse.Can(7000), pick = () => { if (Pay(7000)) b.Health = Mathf.Min(100f, b.Health + 25f); } });
        if (!Purse.Can(cost * 100)) o.Add(new Hud.Offer { name = "Treat me, send the bill", note = "$" + cost + " on account, paid off with a fifth of what you earn", price = "Later", icon = Ico.Paper, pick = () => { Bills.Owe(cost, Bills.Refused); Heal(); } });
        return o;
    }
    static List<Hud.Offer> BillOffers()
    {
        var o = new List<Hud.Offer>(); int h = Bills.Hospital, both = Purse.Both; if (h <= 0) { o.Add(new Hud.Offer { name = "Nothing to pay", note = "You owe the hospital nothing.", icon = Ico.Check, tint = Ui.Green, enabled = false }); return o; }
        void Line(int d) { if (d < h) o.Add(new Hud.Offer { name = "Pay part of it", note = "$" + (h - d).ToString("N0") + " would be left", price = "$" + d, icon = Ico.Cash, tint = Ui.Green, enabled = both >= d, pick = () => Bills.Settle(d) }); }
        o.Add(new Hud.Offer { name = "Pay all of it", note = "Cash first, the rest from your savings", price = "$" + h.ToString("N0"), icon = Ico.Cash, tint = Ui.Green, enabled = both >= h, pick = () => Bills.Settle(h) }); Line(100); Line(500);
        o.Add(Bills.Refused ? new Hud.Offer { name = "Agree to instalments", note = "A fifth of what you earn. No interest, no more calls.", icon = Ico.Paper, pick = () => Bills.Refused = false } : new Hud.Offer { name = "Instalments are running", note = "A fifth of what you earn, no interest", icon = Ico.Paper, enabled = false }); return o;
    }
    static List<Hud.Offer> InsureOffers()
    {
        var o = new List<Hud.Offer>(); for (int i = 1; i <= 2; i++) { int k = i; bool on = Bills.Insured && Bills.Plan == k; o.Add(new Hud.Offer { name = Bills.PlanName(k), note = "Pays " + Bills.Percent(k) + "% of a hospital bill above $" + Bills.EXCESS + ", for 7 days" + (on ? ". Runs until day " + Bills.PlanTill + ", buying adds 7 days" : Bills.Insured ? ". Replaces the plan you have" : ""), price = "$" + Bills.PlanPrice(k), icon = Ico.Shield, tint = on ? Ui.Green : Ui.Blue, enabled = Purse.Can(Bills.PlanPrice(k) * 100), pick = () => { if (Pay(Bills.PlanPrice(k) * 100)) Bills.Insure(k); } }); }
        return o;
    }

    // ---------- bank ----------
    static readonly string[] bankTabs = { "Account", "Loan and fines", "Insurance" };
    static void Counter(Place p, int tab)
    {
        Hud.List(p.kind == PlaceKind.Bank ? p.name : Bank.NAME, tab == 0 ? "What lies here is safe, whatever happens to you. 1% interest for a day on your feet, at most $100" : tab == 1 ? "A loan costs 2% a day. Pay it back whenever you like." : "Pays most of a hospital bill", () => tab == 2 ? InsureOffers() : tab == 1 ? LoanOffers() : AccountOffers()); Hud.Sections(bankTabs, tab, i => Counter(p, i));
    }
    static List<Hud.Offer> AccountOffers()
    {
        var o = new List<Hud.Offer>(); var p = Player.I; string bal = "In the account: $" + Bank.Balance.ToString("N0"); foreach (int d in new[] { 100, 500, 2000, int.MaxValue }) { int k = d == int.MaxValue ? p.Money : d; o.Add(new Hud.Offer { name = d == int.MaxValue ? "Deposit everything" : "Deposit", note = bal, price = "$" + k.ToString("N0"), icon = Ico.Cash, tint = Ui.Green, enabled = k > 0 && p.Money >= k, pick = () => Bank.Deposit(k) }); }
        foreach (int d in new[] { 100, 500, 2000, int.MaxValue }) { int k = d == int.MaxValue ? Bank.Balance : d; o.Add(new Hud.Offer { name = d == int.MaxValue ? "Withdraw everything" : "Withdraw", note = bal, price = "$" + k.ToString("N0"), icon = Ico.Cash, enabled = k > 0 && Bank.Balance >= k, pick = () => Bank.Withdraw(k) }); }
        return o;
    }
    static List<Hud.Offer> LoanOffers()
    {
        var o = new List<Hud.Offer>(); foreach (int d in new[] { 500, 1000, Bank.LOAN_MAX }) { int k = d; o.Add(new Hud.Offer { name = "Borrow", note = Bank.Loan > 0 ? "You owe $" + Bank.Loan.ToString("N0") + " of at most $" + Bank.LOAN_MAX.ToString("N0") : "Into your hand, no questions", price = "$" + k.ToString("N0"), icon = Ico.Cash, enabled = Bank.Loan + k <= Bank.LOAN_MAX, pick = () => Bank.Borrow(k) }); }
        int both = Purse.Both; if (Bank.Loan > 0) { int all = Bank.Loan, part = Mathf.Min(all, 200); if (part < all) o.Add(new Hud.Offer { name = "Pay back part of the loan", note = "$" + (all - part).ToString("N0") + " would be left", price = "$" + part, icon = Ico.Paper, enabled = both >= part, pick = () => Bank.Repay(part) }); o.Add(new Hud.Offer { name = "Pay back the loan", note = "Then it costs nothing more", price = "$" + all.ToString("N0"), icon = Ico.Paper, tint = Ui.Green, enabled = both >= all, pick = () => Bank.Repay(all) }); }
        if (Bills.Hospital > 0) { int h = Bills.Hospital, room = Bank.LOAN_MAX - Bank.Loan; o.Add(new Hud.Offer { name = "Hospital bill", note = "Settle it now", price = "$" + h.ToString("N0"), icon = Ico.Hospital, tint = Ui.Red, enabled = both >= h, pick = () => Bills.Settle(h) }); if (both < h && h <= room) o.Add(new Hud.Offer { name = "Loan for the hospital bill", note = "The bank pays it, you owe the bank instead at 2% a day", price = "$" + h.ToString("N0"), icon = Ico.Hospital, pick = () => { Bank.Borrow(h); Bills.Settle(h); } }); }
        if (Bills.Court > 0) { int c = Bills.Court; o.Add(new Hud.Offer { name = "Court fines", note = "Otherwise a fifth of what you earn goes there", price = "$" + c.ToString("N0"), icon = Ico.Police, tint = Ui.Blue, enabled = both >= c, pick = () => Bills.SettleCourt(c) }); } return o;
    }

    static void Hotel(Place p) => Hud.List(p.name, "Clean sheets and no questions", () => new List<Hud.Offer>
    {
        new Hud.Offer { name = "A room for the night", note = Days.Tired ? "Sleep until seven. Health to 90%, breakfast included." : "Sleep until seven, breakfast included. You are wide awake: come back later in the day.", price = "$120", icon = Ico.Bed, enabled = Days.Tired && Purse.Can(12000) && !(Crime.Stars > 0 && Crime.Seen), close = true, pick = () => { if (Pay(12000)) Sleep(Days.Until(7f), 90f, 0.8f); } },
        new Hud.Offer { name = "Day room, three hours", note = "A shower and a nap. Health to 60%.", price = "$45", icon = Ico.Bed, enabled = Purse.Can(4500) && !(Crime.Stars > 0 && Crime.Seen), close = true, pick = () => { if (Pay(4500)) Sleep(3f, 60f, 0f); } },
    });
    // black, the hours go by, awake again: used by hotels and by the bed at home. The game is saved when he gets up
    public static int Slept;
    public static void Sleep(float hours, float health, float fed) => Hud.Fade(() => { var p = Player.I; Days.Skip(hours); if (hours >= 3f) Crime.Slept(hours); p.body.Health = Mathf.Max(p.body.Health, health); p.Stamina = 1f; if (fed > 0f) p.gear.Feed(fed); else p.gear.hunger = Mathf.Max(0.05f, p.gear.hunger - hours * 0.02f); Slept++; Hud.Toast(Days.Name(Days.Day) + ", " + DayNight.Clock + (SaveGame.Playing ? ". Game saved" : ""), Hud.Note.Info); SaveGame.Write(); }, 1.2f);

    // ---------- cars ----------
    static readonly string[] petrolTabs = { "Kiosk, eat now", "Kiosk, take away", "Your car" }, shopTabs = { "Repair", "Respray", "Used cars" };
    static void Petrol(Place p, int tab) { Hud.List(p.name, tab == 2 ? CarLine(p) : "Snacks and drinks at the till", () => tab == 2 ? RepairOffers(p, 1.2f) : FoodOffers(Food.Shelf, tab == 1, false)); Hud.Sections(petrolTabs, tab, i => Petrol(p, i)); }
    static void Workshop(Place p, int tab) { Hud.List(p.name, tab == 2 ? "Second hand, first class. The car waits at the kerb outside." : CarLine(p), () => tab == 0 ? RepairOffers(p, 1f) : tab == 1 ? SprayOffers(p) : CarOffers(p)); Hud.Sections(shopTabs, tab, i => Workshop(p, i)); }
    static Vehicle Here(Place p) => Garage.Near(Player.I, p.door, 30f);
    static string CarLine(Place p) { var v = Here(p); return v ? v.Title + ", " + Garage.Plate(v) + (Garage.Owns(v) ? ", yours" : ", not yours") : "Bring the car to the door first, or drive up and press E"; }
    static List<Hud.Offer> RepairOffers(Place p, float dear)
    {
        var o = new List<Hud.Offer>(); var v = Here(p); if (!v) { o.Add(new Hud.Offer { name = "No car here", note = "Park it within 30 metres of the door.", icon = Ico.Car, enabled = false }); return o; }
        int c = Mathf.RoundToInt(Garage.RepairPrice(v) * dear); if (v.type == Vehicle.Type.Police) o.Add(new Hud.Offer { name = "Not that one", note = "Nobody here touches a police car.", icon = Ico.Siren, tint = Ui.Blue, enabled = false });
        else o.Add(new Hud.Offer { name = c == 0 ? "Nothing to repair" : "Repair everything", note = "Condition " + Mathf.RoundToInt(v.Health / 10f) + "%", price = c == 0 ? null : "$" + c.ToString("N0"), icon = Ico.Wrench, enabled = c > 0 && Purse.Can(c * 100), pick = () => { if (!Pay(c * 100)) return; Garage.Repair(v); Days.Skip(0.5f); Hud.Toast("The car runs like new", Hud.Note.Good); } });
        o.Add(new Hud.Offer { name = "Look in the boot", note = "Guns and ammunition you keep there", icon = Ico.Bag, pick = () => OpenStore("Boot", Garage.Plate(v) + ", " + v.Title + ". Lost if the car is lost.", Garage.Boot(v)) }); return o;
    }
    static readonly (string name, Color c)[] paints = { ("Pearl white", new Color(0.92f, 0.92f, 0.92f)), ("Black", new Color(0.05f, 0.05f, 0.06f)), ("Silver", new Color(0.55f, 0.57f, 0.60f)), ("Signal red", new Color(0.72f, 0.09f, 0.08f)), ("Deep blue", new Color(0.09f, 0.18f, 0.42f)), ("Racing green", new Color(0.07f, 0.24f, 0.15f)), ("Sand", new Color(0.70f, 0.62f, 0.48f)), ("Yellow", new Color(0.92f, 0.70f, 0.10f)) };
    static List<Hud.Offer> SprayOffers(Place p)
    {
        var o = new List<Hud.Offer>(); var v = Here(p); if (!v || v.type == Vehicle.Type.Police) return RepairOffers(p, 1f); bool seen = Crime.Stars > 0 && Crime.Seen;
        foreach (var (name, c) in paints) { bool same = Mathf.Abs(v.paint.r - c.r) + Mathf.Abs(v.paint.g - c.g) + Mathf.Abs(v.paint.b - c.b) < 0.03f; o.Add(new Hud.Offer { name = name, note = seen ? "Not while the police are looking" : same ? "The colour it has" : "New colour and new number plates" + (Crime.Stars > 0 ? ": they are looking for another car" : ""), price = "$180", icon = Ico.Car, tint = c.maxColorComponent < 0.15f ? new Color(0.25f, 0.25f, 0.28f) : c, enabled = !seen && !same && Purse.Can(18000), pick = () => { if (!Pay(18000)) return; Garage.Respray(v, c); Days.Skip(1f); Resprayed(v); } }); }
        return o;
    }
    // another colour and other plates: whoever has lost sight of him looks for a car that no longer exists
    static void Resprayed(Vehicle v) { if (Crime.Stars > 0 && !Crime.Seen) Crime.Drop(2, "They are looking for another car now"); else Hud.Toast("New plates: " + Garage.Plate(v), Hud.Note.Good); }
    static int carColour; static readonly (Vehicle.Type t, string name, string note, int price)[] used = { (Vehicle.Type.Hatch, "small electric hatchback", "Quick off the mark, small, silent", 2800), (Vehicle.Type.Sedan, "saloon", "What everybody drives. Nobody remembers it", 3600), (Vehicle.Type.Van, "seven-seat van", "Room for everything. Drinks like a fish", 5200), (Vehicle.Type.SUV, "off-roader", "Four-wheel drive, takes a knock", 6500), (Vehicle.Type.Sports, "old turbo coupe", "No electronics between you and the wall", 14000) };
    static List<Hud.Offer> CarOffers(Place p)
    {
        var o = new List<Hud.Offer>(); foreach (var u in used) { var k = u; var (cn, c) = paints[(carColour + (int)k.t * 3) % paints.Length]; o.Add(new Hud.Offer { name = "Used " + k.name, note = k.note + ". " + cn + ". It keeps standing where you leave it, with a boot of its own.", price = "$" + k.price.ToString("N0"), icon = Ico.Car, tint = c.maxColorComponent < 0.15f ? new Color(0.25f, 0.25f, 0.28f) : c, enabled = Purse.Can(k.price * 100) && Garage.Mine.Count < 4, pick = () => { if (!Purse.Can(k.price * 100)) return; var car = Garage.Buy(k.t, c, k.name, p.door); if (car == null) { Hud.Toast("There is no room at the kerb just now", Hud.Note.Bad); return; } Pay(k.price * 100); carColour++; Hud.Toast("It is yours: " + car.plate, Hud.Note.Good); } }); }
        if (Garage.Mine.Count >= 4) o.Insert(0, new Hud.Offer { name = "Four cars are enough", note = "Sell one first.", icon = Ico.Info, enabled = false });
        foreach (var c in Garage.Mine) { var k = c; int worth = 0; foreach (var u in used) if (u.t == k.type) worth = Mathf.RoundToInt(u.price * 0.5f * Mathf.Clamp01(k.health / 1000f)); if (k.v && (k.v.transform.position - p.door).sqrMagnitude < 900f && Player.I.car != k.v) o.Add(new Hud.Offer { name = "Sell your " + k.name, note = k.plate + (k.boot.Empty ? "" : ". Empty the boot first"), price = "+$" + worth.ToString("N0"), icon = Ico.Cash, tint = Ui.Green, enabled = k.boot.Empty, pick = () => { Garage.Mine.Remove(k); if (Hud.LastCar == k.v) Hud.LastCar = null; UnityEngine.Object.Destroy(k.v.gameObject); Player.I.Money += worth; } }); }
        return o;
    }

    // ---------- keeping things ----------
    public static void OpenSafe() => OpenStore("Your safe", Homes.Mine.Real ? Homes.Mine + ". Nobody finds it, whatever happens to you." : "Nobody finds it, whatever happens to you.", Store.Safe, true);
    public static void OpenStore(string title, string sub, Store s, bool cash = false) => Hud.List(title, sub, () =>
    {
        var o = new List<Hud.Offer>(); var p = Player.I;
        for (int i = 0; i < p.arms.slots.Count; i++) { var g = p.arms.slots[i]; if (g.d.melee) continue; o.Add(new Hud.Offer { name = "Put away the " + g.d.name, note = g.inMag > 0 ? g.inMag + " rounds stay in the magazine" : "Empty", icon = Ico.Gun, pic = Pic(g.d), price = "In", pick = () => { s.guns.Add(g); Drop(p, g); } }); }
        foreach (var g in s.guns) { var k = g; bool have = p.arms.slots.Exists(x => x.d == k.d); o.Add(new Hud.Offer { name = "Take the " + k.d.name, note = have ? "You carry one already" : k.inMag > 0 ? k.inMag + " rounds in the magazine" : "Empty", icon = Ico.Gun, pic = Pic(k.d), price = "Out", enabled = !have, pick = () => { s.guns.Remove(k); var n = p.arms.Give(k.d, 0); n.inMag = k.inMag; Refresh(p); } }); }
        for (int i = 0; i < Ammo.KINDS; i++)
        {
            int k = i, c = Ammo.Carried(i), room = Ammo.Room(i); if (c > 0) o.Add(new Hud.Offer { name = "Put away " + Ammo.All[i].name, note = "You carry " + c + ", " + s.ammo[i] + " here", icon = Ico.Ammo, price = "In: " + c, pick = () => s.ammo[k] += Ammo.Take(k, c) });
            if (s.ammo[i] > 0) o.Add(new Hud.Offer { name = "Take " + Ammo.All[i].name, note = s.ammo[i] + " here, room for " + room + " in your pockets", icon = Ico.Ammo, price = "Out: " + Mathf.Min(room, s.ammo[i]), enabled = room > 0, pick = () => s.ammo[k] -= Ammo.Add(k, s.ammo[k]) });
        }
        if (cash) { int m = p.Money; foreach (int d in new[] { 100, m }) if (d > 0 && m >= d) { int k = d; o.Add(new Hud.Offer { name = "Put money in", note = "$" + s.cash.ToString("N0") + " in the safe", icon = Ico.Cash, tint = Ui.Green, price = "$" + k.ToString("N0"), pick = () => { p.Money -= k; s.cash += k; } }); } if (s.cash > 0) o.Add(new Hud.Offer { name = "Take the money", note = "All of it", icon = Ico.Cash, price = "$" + s.cash.ToString("N0"), pick = () => { p.Money += s.cash; Bills.NotIncome(s.cash); s.cash = 0; } }); }
        if (o.Count == 0) o.Add(new Hud.Offer { name = "Empty", note = "Guns and ammunition you put here stay here.", icon = Ico.Info, enabled = false }); return o;
    });
    static Texture2D Pic(GunDef d) => Resources.Load<Texture2D>("UI/Guns/" + d.model);
    // a gun leaves his hands for good (sold, put away)
    static void Drop(Player p, Arsenal.Slot s) { int i = p.arms.slots.IndexOf(s), cur = p.arms.cur; if (i < 0) return; p.arms.slots.RemoveAt(i); p.arms.cur = cur == i ? 0 : cur > i ? cur - 1 : cur; Refresh(p); }
    // what hangs on his back and at his hip is looked up again
    static void Refresh(Player p) { p.arms.Select(p.arms.cur); if (p.FirstPerson) p.SetFirstPerson(true); else if (p.car && p.arms.model) p.arms.model.gameObject.SetActive(false); }

    // ---------- the dealer ----------
    static readonly string[] dealTabs = { "Guns", "Ammunition", "Protection", "Bags", "Repairs", "Sell" };
    // what he shows to whom (dollars spent with dealers so far), and for how much. The pistol is a used one: the cheap way in.
    static readonly (GunDef d, int price, int trust, string note)[] rack =
    {
        (Guns.Glock, 350, 0, "Used, holster wear on the slide, shoots straight."), (Guns.R870, 1400, 0, "Sold as farm equipment. There are no farms here."), (Guns.MP5, 2200, 700, null), (Guns.AK, 3500, 700, null), (Guns.P90, 3800, 2500, null), (Guns.M16, 4000, 2500, null), (Guns.SAR21, 4500, 2500, null), (Guns.AWM, 9000, 8000, null),
    };
    public static IEnumerable<(GunDef gun, int price, int trust)> Rack() { foreach (var r in rack) yield return (r.d, r.price, r.trust); }   // the cheapest first, for the phone
    public static int GunPrice(GunDef d) { foreach (var r in rack) if (r.d == d) return r.price; return d.price; }
    static void Dealer(Place p, int tab) => Hud.Counter(p.name, dealTabs, i => i switch { 0 => GunWares(), 1 => AmmoWares(), 2 => ArmourWares(false), 3 => BagWares(true), 4 => RepairWares(false), _ => SellWares() }, tab, "No receipts, no returns");
    static void Spend(int d) { bool was = regular >= 700, more = regular >= 2500, all = regular >= 8000; regular += d; if (!was && regular >= 700 || !more && regular >= 2500 || !all && regular >= 8000) Hud.Toast("The dealer trusts you more now: better goods on the rack", Hud.Note.Good); }

    static List<Hud.Ware> GunWares()
    {
        var o = new List<Hud.Ware>(); var p = Player.I; foreach (var r in rack)
        {
            var k = r; bool own = p.arms.slots.Exists(s => s.d == k.d), known = regular >= k.trust; var w = GunWare(k.d); w.sub = own ? "Owned" : known ? "$" + k.price.ToString("N0") : "For regulars"; w.good = own; if (k.note != null) w.story += " " + k.note;
            w.deals.Add(new Hud.Deal { label = own ? "You have one" : known ? "Buy it for $" + k.price.ToString("N0") : "Shown to regulars only", note = own ? null : known ? "Comes empty. Ammunition is on the next page." : "Spend another $" + (k.trust - regular).ToString("N0") + " with dealers first.", cents = own || !known ? 0 : k.price * 100, can = !own && known, act = () => Buy(k.price, () => { p.arms.Give(k.d, 0); Refresh(p); Spend(k.price); Synth.Play2D(Synth.Rack(), 0.5f); Hud.Hint("gun", "Hold Q", "Weapon wheel", "R", "Reload", "J", "Hide or show your guns"); }) }); o.Add(w);
        }
        return o;
    }
    // a gun with its figures; also the weapons page of the pause menu
    public static Hud.Ware GunWare(GunDef d)
    {
        float full = d.tube ? d.reload * d.mag : d.reload, g = GunFacts.GroupMm(d); var w = new Hud.Ware { name = d.name, gun = d, title = d.name, line = GunFacts.Calibre(d) + ", " + GunFacts.Kind(d).ToLowerInvariant(), story = GunFacts.Story(d) };
        w.Fact("Energy", GunFacts.Energy(d).ToString("N0") + " J", Mathf.Sqrt(GunFacts.Energy(d) / 6600f)); w.Fact("Muzzle speed", d.v0.ToString("0") + " m/s", d.v0 / 1000f); w.Fact("Rate of fire", d.rpm.ToString("0") + " / min", d.rpm / 900f);
        w.Fact("Group at 100 m", g >= 1000f ? (g / 1000f).ToString("0.0") + " m" : g.ToString("0") + " mm", Mathf.Clamp01(1f - Mathf.Log10(g / 25f) / 2.6f)); w.Fact("Magazine", d.mag + " rounds", d.mag / 50f); w.Fact("Reload", full.ToString("0.0") + " s", 1f - Mathf.Clamp01((full - 1.5f) / 2.8f)); return w;
    }
    static List<Hud.Ware> AmmoWares()
    {
        var o = new List<Hud.Ware>(); var p = Player.I; var car = Garage.Near(p, p.transform.position, 80f); bool home = Homes.Mine.Real;
        for (int i = 0; i < Ammo.KINDS; i++)
        {
            int k = i; var c = Ammo.All[i]; string fits = ""; bool use = false; foreach (var g in Guns.All) if (g.cal == c.id) { fits += (fits == "" ? "" : ", ") + g.name; use |= p.arms.slots.Exists(s => s.d == g); }
            var w = new Hud.Ware { name = c.name, sub = use ? "Fits a gun you carry" : "For " + fits, good = use, icon = Ico.Ammo, title = c.name, line = "Fits " + fits, story = "A big pack costs less for each round. What does not fit into your pockets goes " + (car ? "into the boot of your car" : home ? "to your safe at home" : "nowhere yet: get a car or a home first") + "." };
            int have = Ammo.Carried(i), lim = Ammo.Limit(i); w.Fact("In your pockets", have + " of " + lim, have / (float)Mathf.Max(1, lim)); if (car) w.Fact("In the boot", Garage.Boot(car).ammo[i].ToString(), Mathf.Clamp01(Garage.Boot(car).ammo[i] / 1000f)); if (home) w.Fact("In the safe", Store.Safe.ammo[i].ToString(), Mathf.Clamp01(Store.Safe.ammo[i] / 1000f)); w.Fact("A belt rig or a bag", "carries more", (p.gear.AmmoRoom - 1f) / 2.5f);
            foreach (var pk in c.packs)
            {
                var q = pk; int over = Mathf.Max(0, q.rounds - Ammo.Room(k)); bool can = over == 0 || car || home; w.deals.Add(new Hud.Deal { label = q.name + " of " + q.rounds + " for $" + q.price, small = true, note = over == 0 ? null : car ? over + " go into the boot" : home ? over + " go to your safe" : "No room for " + over + " of them", cents = q.price * 100, can = can, act = () => Buy(q.price, () => { int rest = q.rounds - Ammo.Add(k, q.rounds); if (rest > 0) { if (car) Garage.Boot(car).ammo[k] += rest; else Store.Safe.ammo[k] += rest; } Spend(q.price); Synth.Play2D(Synth.MagIn(), 0.4f); }) });
            }
            o.Add(w);
        }
        return o;
    }
    static List<Hud.Ware> ArmourWares(bool legal)
    {
        var o = new List<Hud.Ware>(); foreach (var a in Gear.All) if (a.legal == legal) o.Add(ArmourWare(a, Player.I.gear, !legal)); return o;
    }
    static Hud.Ware ArmourWare(Gear.Armour a, Gear g, bool dealer)
    {
        bool have = Has(g, a.id, out var mine), worn = have && g.worn.TryGetValue(a.where, out var x) && x == mine; var w = ArmourFacts(a); w.sub = worn ? "Wearing it" : have ? "Owned" : "$" + a.price.ToString("N0"); w.good = have; w.wear = GearLook.Set.Of(g).With(a);
        if (!have) w.deals.Add(new Hud.Deal { label = "Buy and put on for $" + a.price.ToString("N0"), cents = a.price * 100, act = () => Buy(a.price, () => { g.PutOn(a.Copy()); if (dealer) Spend(a.price); Cloth(); }) }); else if (worn) w.deals.Add(new Hud.Deal { label = "Take off", act = () => { g.TakeOff(a.where); Cloth(); } }); else w.deals.Add(new Hud.Deal { label = "Put on", act = () => { g.PutOn(mine); Cloth(); } });
        if (have && mine.RepairPrice > 0) { int c = mine.RepairPrice; w.deals.Add(new Hud.Deal { label = "Repair for $" + c, small = true, note = "Condition " + Mathf.RoundToInt(mine.left * 100f) + "%", cents = c * 100, act = () => Buy(c, () => { mine.left = 1f; g.Changed(); Cloth(); }) }); } return w;
    }
    public static Hud.Ware ArmourFacts(Gear.Armour a)
    {
        var w = new Hud.Ware { name = a.name, icon = Icon(a.where), title = a.name, line = Part(a.where) + (a.rifle ? ", stops rifle rounds" : a.bullets ? ", stops handgun rounds" : ", no protection from bullets"), story = a.note }; w.Fact("Shield", "+" + a.shield.ToString("0"), a.shield / 80f); w.Fact("Falls and knocks", "-" + Mathf.RoundToInt(a.soft * 100f) + "%", a.soft / 0.15f); w.Fact("Weight", a.kg.ToString("0.0") + " kg", a.kg / 12.5f);
        float run = a.run - 0.008f * a.kg; w.Fact("Sprint speed", (run >= 0f ? "+" : "-") + Mathf.Abs(run * 100f).ToString("0.0") + "%", Mathf.Clamp01(0.5f + run * 5f)); if (a.left < 0.999f) w.Fact("Condition", Mathf.RoundToInt(a.left * 100f) + "%", a.left); return w;
    }
    static bool Has(Gear g, string id, out Gear.Armour a) { foreach (var x in g.worn.Values) if (x.id == id) { a = x; return true; } a = g.spare.Find(x => x.id == id); return a != null; }
    public static Ico Icon(Gear.Wear w) => w == Gear.Wear.Head ? Ico.Helmet : w == Gear.Wear.Body ? Ico.Vest : w == Gear.Wear.Legs ? Ico.Legs : Ico.Shoe; public static string Part(Gear.Wear w) => w == Gear.Wear.Head ? "Head" : w == Gear.Wear.Body ? "Chest and back" : w == Gear.Wear.Legs ? "Legs" : "Feet";
    internal static void Cloth(float volume = 0.35f) => Synth.Play2D(Synth.Noise("cloth", 0.30f, 1f, 1800f), volume);

    static List<Hud.Ware> BagWares(bool dealer)
    {
        var o = new List<Hud.Ware>(); var g = Player.I.gear; foreach (var b in Gear.Bags)
        {
            var k = b; bool on = g.bag == k.id; var set = GearLook.Set.Of(g); set.bag = k.id; var w = new Hud.Ware { name = k.name, sub = on ? "Carrying it" : "$" + k.price, good = on, icon = Ico.Bag, title = k.name, line = k.longGun ? "Hides any gun" : "Hides a pistol or a submachine gun", story = k.note, wear = set }; w.Fact("Ammunition", "+" + Mathf.RoundToInt(k.ammo * 100f) + "%", k.ammo / 1.5f); w.Fact("Food", "+" + k.food + " things", k.food / 10f);
            if (on) w.deals.Add(new Hud.Deal { label = "You carry it" , can = false }); else w.deals.Add(new Hud.Deal { label = "Buy for $" + k.price, note = g.bag != null ? "Replaces your " + Gear.BagOf(g.bag).name.ToLowerInvariant() + ". What does not fit any more stays with you." : null, cents = k.price * 100, act = () => Buy(k.price, () => { g.Carry(k.id); if (dealer) Spend(k.price); Cloth(); }) }); o.Add(w);
        }
        if (!dealer) { var w = new Hud.Ware { name = "Fishing rod", sub = g.rod ? "Owned" : "$" + Gear.ROD, good = g.rod, icon = Ico.Fish, title = "Fishing rod", line = "Telescopic, with reel and line", story = "Goes with you folded up. Cast it from the quay in the south or the east of the city; the fishmonger there pays for what bites." }; w.Fact("Line", "holds 12 kg", 0.6f); w.deals.Add(new Hud.Deal { label = g.rod ? "You have one" : "Buy for $" + Gear.ROD, can = !g.rod, cents = Gear.ROD * 100, act = () => Buy(Gear.ROD, () => { g.rod = true; Cloth(); }) }); o.Add(w); }
        if (dealer) { var w = new Hud.Ware { name = "Belt rig", sub = g.rig ? "Wearing it" : "$" + Gear.RIG, good = g.rig, icon = Ico.Ammo, title = "Belt rig", line = "Pouches under the shirt", story = "Twice as much ammunition of every calibre within reach." }; w.Fact("Ammunition", "+100%", 0.7f); w.deals.Add(new Hud.Deal { label = g.rig ? "You wear it" : "Buy for $" + Gear.RIG, can = !g.rig, cents = Gear.RIG * 100, act = () => Buy(Gear.RIG, () => { g.rig = true; Spend(Gear.RIG); Cloth(); }) }); o.Add(w); }
        return o;
    }
    static List<Hud.Ware> RepairWares(bool legal)
    {
        var o = new List<Hud.Ware>(); var g = Player.I.gear; void Try(Gear.Armour a) { if (a.legal != legal || a.RepairPrice == 0) return; int c = a.RepairPrice; var w = ArmourFacts(a); w.sub = Mathf.RoundToInt(a.left * 100f) + "%, $" + c; w.deals.Add(new Hud.Deal { label = "Repair for $" + c, cents = c * 100, act = () => Buy(c, () => { a.left = 1f; g.Changed(); if (!legal) Spend(c); Cloth(); }) }); o.Add(w); }
        foreach (var a in g.worn.Values) Try(a); foreach (var a in g.spare) Try(a); return o;
    }
    static List<Hud.Ware> SellWares()
    {
        var o = new List<Hud.Ware>(); var p = Player.I; var g = p.gear; foreach (var s in p.arms.slots) { if (s.d.melee) continue; var k = s; int c = GunPrice(k.d) / 2; var w = GunWare(k.d); w.sub = "+$" + c.ToString("N0"); w.deals.Add(new Hud.Deal { label = "Sell for $" + c.ToString("N0"), note = "Its ammunition stays with you.", act = () => { int i = Ammo.Index(k.d.cal), m = k.inMag; k.inMag = 0; Drop(p, k); if (m > 0) Ammo.Set(i, Ammo.Carried(i) + m); p.Money += c; Synth.Play2D(Synth.Click(), 0.4f); } }); o.Add(w); }
        foreach (var a in g.spare) { var k = a; int c = Mathf.Max(1, k.SellPrice); var w = ArmourFacts(k); w.sub = "+$" + c; w.deals.Add(new Hud.Deal { label = "Sell for $" + c, act = () => { g.spare.Remove(k); p.Money += c; Synth.Play2D(Synth.Click(), 0.4f); } }); o.Add(w); }
        return o;
    }

    // ---------- shoes, pads, clothes ----------
    static readonly string[] sportTabs = { "Protection and shoes", "Bags and gear", "Repairs" };
    static void Outfitter(Place p, int tab) => Hud.Counter(p.kind == PlaceKind.Mall ? "Sports and outdoor" : p.name, sportTabs, i => i == 0 ? ArmourWares(true) : i == 1 ? BagWares(false) : RepairWares(true), tab, "Safety gear for work and sport");
    static void Clothes(Place p) => Hud.Counter(p.kind == PlaceKind.Mall ? "Fashion" : p.name, null, _ => OutfitWares(true), 0, "Other clothes: witnesses describe somebody else");
    public static List<Hud.Ware> OutfitWares(bool shop)
    {
        var o = new List<Hud.Ware>(); var g = Player.I.gear; for (int i = 0; i < Gear.Outfits.Length; i++)
        {
            int k = i; var f = Gear.Outfits[i]; bool own = g.wardrobe.Contains(i), on = g.outfit == i; if (!shop && !own) continue; var set = GearLook.Set.Of(g); set.outfit = i; set.body = null; if (f.cap.a > 0f) set.head = null; string parts = (f.trousers ? "Top, trousers, shoes" : "Top, shorts, shoes") + (f.cap.a > 0f ? ", cap" : "") + (f.jacket.a > 0f ? ", jacket" : "") + (f.hiVis ? ", safety vest" : "");
            var w = new Hud.Ware { name = f.name, sub = on ? "Wearing it" : own ? "In your wardrobe" : "$" + f.price, good = own, icon = Ico.Shirt, title = f.name, line = parts, story = f.note, wear = set };
            if (own) w.deals.Add(new Hud.Deal { label = on ? "You wear it" : "Put on", can = !on, act = () => { g.Dress(k); Cloth(); } }); else w.deals.Add(new Hud.Deal { label = "Buy and put on for $" + f.price, cents = f.price * 100, act = () => Buy(f.price, () => { g.Dress(k); Cloth(); }) }); o.Add(w);
        }
        return o;
    }
}
