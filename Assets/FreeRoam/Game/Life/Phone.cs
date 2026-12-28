using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

// The phone (Tab). A small panel at the lower right while the game goes on: number keys or arrow keys choose, Backspace goes back, Tab puts it away. This file says what is on it; UI/PhoneView.cs draws it.
public static class Phone
{
    public class Line { public string text, sub, right; public Ico icon = Ico.None; public Color? tint; public bool off; public Action pick; }
    class Leaf { public string title; public Action<List<Line>> fill; public int at, first; }
    public const int ROWS = 7;   // lines that fit on the screen at once
    static readonly List<Leaf> leaves = new List<Leaf>(); static readonly List<Line> lines = new List<Line>(); static float freshT, copT, newsT; static Player who;
    public static bool Up { get; private set; } public static int Opened; public static string Seen = "";   // Opened, Seen: how often, and which page last (the tutorial looks at it)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { leaves.Clear(); lines.Clear(); letters.Clear(); Up = false; Opened = 0; Seen = ""; freshT = copT = newsT = 0f; who = null; kills = cars = shots = busted = wasted = 0; newsKnown = false; tipAt = 0; loanDay = sunDay = -1; }

    public static void Init()
    {
        Days.New += Morning; SaveGame.Add("letters", Keep, Restore);
    }

    // ---------- turning pages ----------
    public static void Toggle() { if (Up) { Ui.SndBack(); Close(); } else Open(); }
    public static void Open() { var p = Player.I; if (Up || !p || !Can(p)) return; Up = true; Opened++; leaves.Clear(); Home(); Synth.Play2D(Synth.Click(), 0.25f); Hud.Hint("phone", "1+to+7", "Choose", "Up+Down", "Move", "Backspace", "Back", "Tab", "Put it away"); }
    public static void Close() { if (!Up) return; Up = false; Hud.HoldKeys(); leaves.Clear(); lines.Clear(); Hud.PhoneShow(false); }
    static bool Can(Player p) => !Game.Over && !Hud.MenuOpen && !Hud.WheelOpen && !Hud.Asking && !Hud.Fading && !p.body.Dead && !p.body.Ragdolled && !p.body.HandsUp && !p.Entering && !RushGame.On;
    public static void Home() { if (!Up) return; leaves.Clear(); Go("Phone", Apps); }
    public static void Go(string title, Action<List<Line>> fill) { if (!Up) { Open(); if (!Up) return; } leaves.Add(new Leaf { title = title, fill = fill }); Seen = title; Fill(); }
    static void Back() { if (leaves.Count <= 1) { Ui.SndBack(); Close(); return; } leaves.RemoveAt(leaves.Count - 1); Seen = leaves[leaves.Count - 1].title; Ui.SndBack(); Fill(); }
    static void Fill()
    {
        if (!Up || leaves.Count == 0) return; var q = leaves[leaves.Count - 1]; lines.Clear(); try { q.fill(lines); } catch (Exception e) { Debug.LogException(e); } if (leaves.Count == 0 || q != leaves[leaves.Count - 1]) return; freshT = Time.unscaledTime + 1f;
        q.at = Mathf.Clamp(q.at, 0, Mathf.Max(0, lines.Count - 1)); if (q.at < q.first) q.first = q.at; if (q.at >= q.first + ROWS) q.first = q.at - ROWS + 1; q.first = Mathf.Clamp(q.first, 0, Mathf.Max(0, lines.Count - ROWS)); Hud.PhoneDraw(q.title, lines, q.first, q.at, leaves.Count > 1);
    }

    public static void Tick(Player p)
    {
        who = p; News(p); var kb = Keyboard.current; if (Up && !Can(p)) Close(); if (kb == null || SaveGame.Quiet) return;
        if (kb.tabKey.wasPressedThisFrame && !kb.altKey.isPressed) { Toggle(); return; } if (!Up) return;
        // an officer who walks up to him wants to be listened to
        if (Crime.Stars > 0 && Time.time > copT) { copT = Time.time + 0.25f; foreach (var c in Crime.Cops) if (c && c.h && !c.h.Dead && (c.transform.position - p.transform.position).sqrMagnitude < 36f) { Close(); return; } }
        var q = leaves[leaves.Count - 1];
        for (int i = 0; i < ROWS; i++) if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { Pick(q, q.first + i); return; }
        if (kb.backspaceKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) { Back(); return; } if (kb.enterKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { Pick(q, q.at); return; }
        int d = (kb.downArrowKey.wasPressedThisFrame ? 1 : 0) - (kb.upArrowKey.wasPressedThisFrame ? 1 : 0); if (d != 0 && lines.Count > 0) { q.at = (q.at + d + lines.Count) % lines.Count; Ui.SndMove(); Fill(); return; }
        if (Time.unscaledTime > freshT) Fill();   // times and prices move on
    }
    public static void Choose(int row) { if (Up && leaves.Count > 0) { var q = leaves[leaves.Count - 1]; Pick(q, q.first + row); } }   // the row with this number, counted from 0 (tests have no keyboard)
    static void Pick(Leaf q, int i)
    {
        if (i < 0 || i >= lines.Count) return; var l = lines[i]; q.at = i; if (l.off || l.pick == null) { if (l.off) Ui.SndDeny(); Fill(); return; } Ui.SndOk(); l.pick(); if (Up) Fill();
    }

    // ---------- the first page ----------
    static void Apps(List<Line> l)
    {
        int un = Unread; l.Add(new Line { text = "Jobs", sub = Jobs.Now != null ? "On the job: " + Jobs.Now.kind.name : "Work near you", icon = Ico.Work, pick = () => Go("Jobs", Jobs.List) });
        l.Add(new Line { text = "Messages", sub = un > 0 ? un + (un == 1 ? " new message" : " new messages") : "Nothing new", icon = Ico.Mail, tint = un > 0 ? Ui.Green : (Color?)null, pick = () => Go("Messages", Letters) });
        l.Add(new Line { text = "Taxi", sub = Taxis.Busy ? Taxis.Status : "Call one to where you are", icon = Ico.Car, pick = () => Go("Taxi", Taxi) });
        l.Add(new Line { text = "Places", sub = "Find something near you", icon = Ico.Pin, pick = () => Go("Places", Around) });
        l.Add(new Line { text = "Contacts", sub = "Landlord, lawyer and others", icon = Ico.Phone, pick = () => Go("Contacts", People) });
        l.Add(new Line { text = Bank.NAME, sub = "$" + Bank.Balance.ToString("N0") + (Bank.Loan + Bills.Hospital + Bills.Court > 0 ? ", bills to pay" : ""), icon = Ico.Cash, tint = Ui.Green, pick = () => Go(Bank.NAME, Money) });
        l.Add(new Line { text = "Weather and help", sub = DayNight.Rain01 > 0.2f ? "Rain" : DayNight.Cloud > 0.62f ? "Cloudy" : "Dry", icon = DayNight.Rain01 > 0.2f ? Ico.Rain : DayNight.Night01 > 0.6f ? Ico.Moon : Ico.Sun, pick = () => Go("Weather and help", Sky) });
    }

    // ---------- taxi ----------
    static void Taxi(List<Line> l)
    {
        Vector3 me = who.car ? who.car.transform.position : who.transform.position; if (Taxis.Busy) { l.Add(new Line { text = Taxis.Status, sub = Taxis.Riding ? "Press E to skip the ride" : "Wait at the kerb and get in with E", icon = Ico.Car, tint = Ui.Amber }); if (!Taxis.Riding) l.Add(new Line { text = "Cancel the taxi", icon = Ico.Info, pick = () => { Taxis.Cancel(); Hud.Toast("Taxi cancelled"); } }); return; }
        bool can = !who.car && Interiors.Inside == null && Rides.In == null && !TaxiJob.Active && Crime.Stars < 2; l.Add(new Line { text = "Call a taxi to me", sub = can ? "It stops at " + Nav.Street(me) : who.car ? "You are in a car" : Crime.Stars >= 2 ? "No driver comes with the police about" : TaxiJob.Active ? "You are driving one yourself" : "Go out to the street first", icon = Ico.Car, off = !can, pick = () => { if (!Taxis.Call(who.transform.position)) Hud.Toast("No taxi free near you just now. Try again in a minute", Hud.Note.Bad); else Close(); } });
        void Quote(string n, Vector3 to, Ico i) { l.Add(new Line { text = n, right = "about " + Purse.S(Taxis.Quote(me, to)), sub = "Tell the driver when you are in", icon = i }); }
        if (Nav.Target.HasValue) Quote("The marked place", Nav.Target.Value, Ico.Pin); if (Homes.Mine.Real) Quote("Home", Homes.Mine.place.door, Ico.Home); l.Add(new Line { text = "Flag-down " + Purse.S(Taxis.FLAG), sub = "The first kilometre, then " + Purse.S(Taxis.STEP) + " for every 400 m. You can also wave at one with a lit sign: E at the kerb", icon = Ico.Info });
    }

    // ---------- places ----------
    static readonly (string name, PlaceKind[] kinds, Ico icon)[] sorts =
    {
        ("Food", new[] { PlaceKind.Hawker, PlaceKind.Convenience, PlaceKind.Mall }, Ico.Food), ("Clothes and sports", new[] { PlaceKind.Clothes, PlaceKind.Outfitter, PlaceKind.Mall }, Ico.Shirt), ("Health and police", new[] { PlaceKind.Hospital, PlaceKind.Police, PlaceKind.FireStation }, Ico.Hospital),
        ("MRT and buses", new[] { PlaceKind.Station, PlaceKind.Depot }, Ico.Train), ("Cars", new[] { PlaceKind.Workshop, PlaceKind.Petrol }, Ico.Wrench), ("Bank, hotel, sights", new[] { PlaceKind.Bank, PlaceKind.Hotel, PlaceKind.Library, PlaceKind.Temple, PlaceKind.Gym }, Ico.Cash),
    };
    static void Around(List<Line> l)
    {
        Vector3 me = Here; if (Homes.Mine.Real) l.Add(Spot("Home", Homes.Mine.place.door, me, Ico.Home, Homes.Mine.ToString())); foreach (var s in sorts) { var k = s; l.Add(new Line { text = k.name, sub = Nearest(k.kinds, me), icon = k.icon, pick = () => Go(k.name, o => Some(o, k.kinds)) }); }
        if (Nav.Target.HasValue) l.Add(new Line { text = "Clear the destination", icon = Ico.Info, pick = () => Nav.Set(null) });
    }
    static Vector3 Here => who ? who.car ? who.car.transform.position : who.transform.position : Vector3.zero;
    static string Nearest(PlaceKind[] kinds, Vector3 me) { Place best = null; float bd = float.MaxValue; foreach (var k in kinds) { var q = Places.Nearest(k, me, true); if (q == null) continue; float d = (q.door - me).sqrMagnitude; if (d < bd) { bd = d; best = q; } } return best != null ? best.name + ", " + GameSettings.Distance(Mathf.Sqrt(bd)) : "None in this city"; }
    static readonly List<Place> hits = new List<Place>();
    static void Some(List<Line> l, PlaceKind[] kinds)
    {
        Vector3 me = Here; hits.Clear(); foreach (var q in Places.All) if (q.known && Array.IndexOf(kinds, q.kind) >= 0) hits.Add(q); hits.Sort((a, b) => (a.door - me).sqrMagnitude.CompareTo((b.door - me).sqrMagnitude)); for (int i = 0; i < hits.Count && i < 14; i++) { var q = hits[i]; l.Add(Spot(q.name, q.door, me, Hud.Sign(q.kind).icon, Nav.Street(q.door))); } if (hits.Count == 0) l.Add(new Line { text = "Nothing found", icon = Ico.Info });
    }
    static Line Spot(string name, Vector3 at, Vector3 me, Ico icon, string sub) => new Line { text = name, right = GameSettings.Distance(new Vector2(at.x - me.x, at.z - me.z).magnitude), sub = sub, icon = icon, pick = () => { Nav.Set(at); Hud.Toast(name + " is marked on your map", Hud.Note.Good); Close(); } };

    // ---------- the bank ----------
    static void Money(List<Line> l)
    {
        int both = Purse.Both; l.Add(new Line { text = "In the account", right = "$" + Bank.Balance.ToString("N0"), sub = "Paying in and out: at any bank or mall", icon = Ico.Cash, tint = Ui.Green });
        void Pay(string n, string sub, int d, Action a) => l.Add(new Line { text = n, right = "$" + d.ToString("N0"), sub = both < d ? "You have $" + both.ToString("N0") + " in all" : sub, icon = Ico.Paper, tint = Ui.Red, off = both < d, pick = () => { a(); Hud.Toast("Paid", Hud.Note.Money); } });
        if (Bills.Hospital > 0) { int h = Bills.Hospital; Pay("Hospital bill", Bills.Refused ? "Overdue" : "Or a fifth of what you earn", h, () => Bills.Settle(h)); if (h > 100) Pay("Part of the hospital bill", "$" + (h - 100).ToString("N0") + " would be left", 100, () => Bills.Settle(100)); } if (Bills.Court > 0) { int c = Bills.Court; Pay("Court fines", "Or a fifth of what you earn", c, () => Bills.SettleCourt(c)); }
        if (Household.Owed > 0) Pay("Rent", "Owed to the landlord", Household.Owed, Household.Settle); if (Bank.Loan > 0) { int k = Bank.Loan; Pay("Pay back the loan", "It costs 2% a day", k, () => Bank.Repay(k)); if (k > 200) Pay("Part of the loan", "$" + (k - 200).ToString("N0") + " would be left", 200, () => Bank.Repay(200)); }
        for (int i = 1; i <= 2; i++) { int k = i, d = Bills.PlanPrice(k); bool on = Bills.Insured && Bills.Plan == k; l.Add(new Line { text = Bills.PlanName(k), right = "$" + d, sub = on ? "Runs until day " + Bills.PlanTill + ". Paying again adds 7 days" : "Pays " + (k == 2 ? 90 : 60) + "% of a hospital bill, 7 days", icon = Ico.Shield, tint = on ? Ui.Green : Ui.Blue, off = both < d, pick = () => { if (Purse.PayBoth(d)) { Bills.Insure(k); Hud.Toast("Insured until day " + Bills.PlanTill, Hud.Note.Good); } } }); }
    }

    // ---------- contacts ----------
    static int tipAt;
    public static bool Fixer { get { foreach (var q in Places.All) if (q.kind == PlaceKind.GunDealer && q.known) return true; return false; } }   // whoever knows a dealer is given the other number, too
    static void People(List<Line> l)
    {
        l.Add(new Line { text = "Jo", sub = "An old friend, always up on things", icon = Ico.Phone, pick = Friend }); l.Add(new Line { text = "Landlord", sub = Household.Owed > 0 ? "Wants $" + Household.Owed.ToString("N0") : "Rent, and flats to let", icon = Ico.Home, tint = Household.Owed > 0 ? Ui.Red : (Color?)null, pick = () => Go("Landlord", Household.Landlord) });
        l.Add(new Line { text = "Lim & Raju, lawyers", sub = Crime.Stars > 0 ? "They see the news about you already" : "For when the police want you", icon = Ico.Paper, pick = () => Go("Lawyers", Lawyer) });
        if (!Fixer) return; l.Add(new Line { text = "Number without a name", sub = "Files, cars, parcels. No questions", icon = Ico.Key, tint = Ui.Amber, pick = () => Go("No name", Dark) });
        foreach (var q in Places.All) if (q.kind == PlaceKind.GunDealer && q.known) { var d = q; l.Add(new Line { text = d.name, sub = "What is new?", icon = Ico.Gun, tint = Ui.Amber, pick = () => Go("Dealer", o => Dealer(o, d)) }); }
    }
    static readonly string[] tips =
    {
        "Wherever there is a hawker centre there is work: orders for the delivery app, and a stall that is short of hands.", "Taxis are cheap. If you are late with a delivery, take one and sleep in the back.", "Buy a bag. Food, ammunition, and nobody asks what is in it.", "Put your savings in the bank. If you end up in hospital, what is in your pockets shrinks on the way.",
        "Reputation is money. Stay with one kind of work for a while and they pay you more and more.", "Get hospital insurance before you need it. Afterwards it is only advice.", "Witnesses describe clothes. A new shirt and a corner between you and them, and you are somebody else.", "A rod, the quay, a quiet hour. The fishmonger pays by the kilo.", "If the police have lost you, stay out of sight and do nothing clever.", "Photographs for the magazine pay best when the thing fills the picture and the light is nice.",
    };
    static void Friend()
    {
        var p = who; string s; if (Crime.Stars > 0) s = "I hear sirens. Are those yours? Get out of their sight, change your shirt, and call me when it is quiet."; else if (p.gear.hunger < 0.25f) s = "You sound hungry. Go and eat something, then we talk."; else if (p.body.Health < 40f) s = "You sound terrible. See a doctor. Really."; else if (Household.Locked) s = "Locked out? Do two or three shifts, pay the landlord, done. You can take a room at a hotel meanwhile.";
        else if (Purse.Both < 60 && Jobs.Now == null) s = "Broke again? Open the jobs app, take the first delivery. Two hours and you can eat."; else if (Bank.Balance < 100 && p.Money > 1200) s = "You walk about with $" + p.Money.ToString("N0") + "? Bring it to the bank."; else s = tips[tipAt++ % tips.Length]; Close(); Hud.Talk(null, "Jo, on the phone", s);
    }
    static void Lawyer(List<Line> l)
    {
        if (Crime.Stars == 0) l.Add(new Line { text = "Nothing to settle", sub = "\"The police have no open case against you. Keep it that way.\"", icon = Ico.Check, tint = Ui.Green }); else if (Crime.Stars > 2) l.Add(new Line { text = "Not this one", sub = "\"With three stars and more nobody settles anything. Lose them first, then call.\"", icon = Ico.Info, tint = Ui.Red });
        else for (int i = 1; i <= Crime.Stars; i++) { int k = i, c = Crime.PayOffPrice(k); l.Add(new Line { text = k == Crime.Stars ? "Settle the case" : "Settle part of it", right = "$" + c.ToString("N0"), sub = who.Money < c ? "In cash. You have $" + who.Money.ToString("N0") : k == Crime.Stars ? "The search is called off" : "One star less", icon = Ico.Paper, off = who.Money < c, pick = () => { if (Crime.PayOff(k)) SaveGame.Soon(); } }); }
        if (Bills.Court > 0) { int c = Bills.Court, less = Mathf.CeilToInt(c * 0.85f); l.Add(new Line { text = "Settle your fines", right = "$" + less.ToString("N0"), sub = "Instead of $" + c.ToString("N0") + ", if you pay at once", icon = Ico.Police, tint = Ui.Blue, off = Purse.Both < less, pick = () => { if (Purse.PayBoth(less)) { Bills.Court = 0; Hud.Toast("The fines are settled", Hud.Note.Good); } } }); }
    }
    static void Dark(List<Line> l)
    {
        int c = Crime.BribePrice; if (Crime.Stars > 0 && Crime.Stars < 5) { int one = 900; l.Add(new Line { text = "Lose a file", right = "$" + one, sub = who.Money < one ? "In cash. You have $" + who.Money.ToString("N0") : "One star less, at once", icon = Ico.Star, off = who.Money < one, pick = () => { if (Crime.Bribe(one)) SaveGame.Soon(); } }); if (c >= 1800) l.Add(new Line { text = "Lose two files", right = "$1,800", sub = "Two stars less, at once", icon = Ico.Star, off = who.Money < 1800, pick = () => { if (Crime.Bribe(1800)) SaveGame.Soon(); } }); } else if (Crime.Stars == 5) l.Add(new Line { text = "Not now", sub = "\"Too many people are watching.\"", icon = Ico.Info, tint = Ui.Red });
        Jobs.Offers(l, true);
    }
    static void Dealer(List<Line> l, Place d)
    {
        l.Add(new Line { text = "Where was it again?", sub = "Off " + Nav.Street(d.door) + ", " + Nav.District(d.door), icon = Ico.Pin, pick = () => { Nav.Set(d.door); Hud.Toast("The back room is marked on your map", Hud.Note.Good); Close(); } }); foreach (var (gun, price, trust) in Trade.Rack()) { bool known = Trade.Regular >= trust, own = who.arms.slots.Exists(s => s.d == gun); l.Add(new Line { text = known ? gun.name : "Something better", right = known ? "$" + price.ToString("N0") : "", sub = own ? "You have one" : known ? GunFacts.Kind(gun) + ", " + GunFacts.Calibre(gun) : "Spend another $" + (trust - Trade.Regular).ToString("N0") + " there first", icon = Ico.Gun, tint = known ? Ui.Amber : Ui.A(Ui.Text, 0.4f) }); if (!known) break; }
    }

    // ---------- weather and help ----------

    static void Sky(List<Line> l)
    {
        bool rain = DayNight.Rain01 > 0.15f; l.Add(new Line { text = rain ? DayNight.Rain01 > 0.7f ? "Heavy rain" : "Showers" : DayNight.Cloud > 0.62f ? "Cloudy" : DayNight.Night01 > 0.6f ? "Clear night" : "Sunny intervals", right = Mathf.RoundToInt(Atmosphere.AirTempC) + "\u00b0", sub = rain ? "Most showers are over within the hour. Roads are slippery" : DayNight.Wetness > 0.3f ? "The roads are still wet" : "Showers are possible at any time", icon = rain ? Ico.Rain : DayNight.Night01 > 0.6f ? Ico.Moon : Ico.Sun });
        l.Add(new Line { text = "Sunrise " + SunAt(true) + ", sunset " + SunAt(false), sub = Days.Name(Days.Day) + ", day " + Days.Day, icon = Ico.Moon }); for (int i = 0; i < Tutorial.Help.Length; i++) { int k = i; l.Add(new Line { text = Tutorial.Help[k].title, sub = "Help", icon = Ico.Info, tint = Ui.Text, pick = () => Go(Tutorial.Help[k].title, o => { foreach (var s in Tutorial.Help[k].lines) o.Add(new Line { sub = s }); }) }); } if (Tutorial.Skipped) l.Add(new Line { text = "Go on with the tutorial", icon = Ico.Check, tint = Ui.Green, pick = () => { Tutorial.Resume(); Close(); } });
    }
    static int sunDay = -1; static string up, down;
    static string SunAt(bool rise)
    {
        if (sunDay != DayNight.DayOfYear) { sunDay = DayNight.DayOfYear; float Zero(float a, float b) { for (int i = 0; i < 14; i++) { float m = (a + b) * 0.5f; DayNight.SolarPosition(m, sunDay, out float e, out _); DayNight.SolarPosition(a, sunDay, out float ea, out _); if (e > 0f == ea > 0f) a = m; else b = m; } return a; } string T(float h) => ((int)h).ToString("00") + ":" + ((int)(h % 1f * 60f)).ToString("00"); up = T(Zero(4f, 12f)); down = T(Zero(14f, 22f)); } return rise ? up : down;
    }

    // ---------- messages ----------
    class Letter { public string from, text, when; public bool read; public Action open; }
    static readonly List<Letter> letters = new List<Letter>(); public static int Unread { get { int n = 0; foreach (var m in letters) if (!m.read) n++; return n; } }
    // open: what the message leads to (may be null; it is not kept in the saved game)
    public static void Mail(string from, string text, Action open)
    {
        if (SaveGame.Quiet || !SaveGame.Playing) return; letters.Insert(0, new Letter { from = from, text = text, when = "Day " + Days.Day + ", " + DayNight.Clock, open = open }); while (letters.Count > 14) letters.RemoveAt(letters.Count - 1); Hud.Toast("Message from " + from, Hud.Note.Info); Synth.Play2D(Synth.Tinkle(), 0.35f); Hud.Hint("mail", "Tab", "Phone: read your messages"); if (Up) Fill();
    }
    static void Letters(List<Line> l)
    {
        if (letters.Count == 0) { l.Add(new Line { text = "No messages", icon = Ico.Mail }); return; } foreach (var m in letters) { var k = m; l.Add(new Line { text = k.from, right = k.when, sub = k.text.Length > 46 ? k.text.Substring(0, 44).TrimEnd() + "..." : k.text, icon = Ico.Mail, tint = k.read ? Ui.A(Ui.Text, 0.45f) : Ui.Green, pick = () => { k.read = true; Go(k.from, o => { o.Add(new Line { sub = k.text }); if (k.open != null) o.Add(new Line { text = "Answer", icon = Ico.Phone, pick = k.open }); o.Add(new Line { text = "Delete", icon = Ico.Info, pick = () => { letters.Remove(k); Back(); } }); }); } }); }
    }
    static string Keep() { var s = new StringBuilder(); foreach (var m in letters) s.Append(SaveGame.Row(m.from, m.when, m.read ? 1 : 0, m.text)).Append('\n'); return s.ToString(); }
    static void Restore(string t) { letters.Clear(); foreach (var row in t.Split('\n')) { var c = SaveGame.Cells(row); if (c.Length >= 4) letters.Add(new Letter { from = c[0], when = c[1], read = c[2] == "1", text = c[3] }); } newsKnown = false; }

    // ---------- what the city writes about him ----------
    static int kills, cars, shots, busted, wasted; static bool newsKnown;
    static void Remember() { kills = Stats.Kills; cars = Stats.CarsStolen; shots = Stats.Shots; busted = Stats.TimesBusted; wasted = Stats.TimesWasted; newsKnown = true; }
    static void News(Player p) { if (!newsKnown && Time.time > 1f) Remember(); if (Time.time < newsT || SaveGame.Quiet) return; newsT = Time.time + 20f; if (Bank.Loan > Bank.LOAN_MAX && Unread == 0 && Days.Day % 3 == 0 && loanDay != Days.Day) { loanDay = Days.Day; Mail(Bank.NAME, "Your loan has grown to $" + Bank.Loan.ToString("N0") + ". Two per cent a day add up. Pay part of it when you can.", () => Go(Bank.NAME, Money)); } }
    static int loanDay = -1;
    static void Morning()
    {
        if (SaveGame.Quiet || !newsKnown || !SaveGame.Playing) return; string from = "Straits Courier";
        int k = Stats.Kills - kills, c = Stats.CarsStolen - cars, s = Stats.Shots - shots; if (k >= 3) Mail(from, "Police search for the person behind " + k + " deaths. Residents are asked to stay indoors and report anything unusual.", null); else if (k > 0) Mail(from, (k == 1 ? "One person was" : "Two people were") + " killed yesterday. The police ask witnesses to come forward.", null); else if (s > 15) Mail(from, "Shots fired in " + Nav.District(Here) + ". Nobody was hurt badly, several people had to sit down.", null); else if (c >= 2) Mail(from, c + " cars stolen in a day. Drivers: lock your doors at red lights.", null); else if (Stats.TimesWasted > wasted) Mail("Jo", "I heard you were in hospital. Do you need anything? Soup? Insurance?", null); else if (Stats.TimesBusted > busted) Mail("Jo", "Arrested? You? Call me when you are out. And hide those things under your shirt next time.", null);
        Remember(); if (Bills.Hospital > 0 && Days.Day % 2 == 0) Mail("Hospital accounts", "Open balance: $" + Bills.Hospital.ToString("N0") + (Bills.Refused ? ". Please contact us to agree on instalments." : ". It is paid off with a fifth of what you earn. Thank you."), () => Go(Bank.NAME, Money)); Jobs.Morning();
    }
}
