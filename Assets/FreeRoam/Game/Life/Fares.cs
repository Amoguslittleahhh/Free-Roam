using System;
using UnityEngine;

// What a ride costs: the distance fares of the Public Transport Council for adults with a card, valid since 26 December 2026, the same for basic buses and trains. One taps in and taps out; the fare follows from the metres really ridden.
// Whoever changes within 45 minutes goes on with the same journey (up to five changes, two hours in all): the metres are added up and only the difference is paid. A train entered before 7.45 am on a weekday costs 50 cents less.
// The card carries money of its own and is topped up by itself from the purse. All amounts in cents.
public static class Fares
{
    // up to so many kilometres : cents
    static readonly (float km, int cents)[] card = { (3.2f, 140), (4.2f, 151), (5.2f, 162), (6.2f, 172), (7.2f, 181), (8.2f, 188), (9.2f, 195), (10.2f, 199), (11.2f, 203), (12.2f, 207), (13.2f, 211), (14.2f, 215), (15.2f, 220), (16.2f, 224), (17.2f, 228), (18.2f, 233), (19.2f, 237), (20.2f, 240), (21.2f, 243), (22.2f, 246), (23.2f, 249), (24.2f, 251), (25.2f, 253), (26.2f, 255) };
    static readonly (float km, int cents)[] cash = { (3.2f, 230), (6.2f, 250), (9.2f, 270), (11.2f, 290), (15.2f, 310), (19.2f, 320), (23.2f, 330) };
    public const int EARLY = 50, TOPUP = 1000, LOW = 300, HOPS = 5; const float CHANGE = 45f * 60f, WHOLE = 120f * 60f;   // TOPUP: what the card takes from the purse at a time; LOW: below this it does so; seconds between tapping out and in again; seconds for a whole journey

    public static int Card(float metres) { float km = metres / 1000f; foreach (var b in card) if (km <= b.km + 0.05f) return b.cents; return km > 40.25f ? 270 : Mathf.Min(269, 255 + Mathf.CeilToInt(km - 26.25f)); }
    public static int Cash(float metres) { float km = metres / 1000f; foreach (var b in cash) if (km <= b.km + 0.05f) return b.cents; return 340; }
    public static int Base => card[0].cents;

    // ---------- the card ----------
    public static int Balance { get; private set; }
    static float metres, begun, outAt; static int paid, hops; static bool open, early; static string last;   // the journey so far: metres ridden, seconds of play when it began and when he last tapped out, what it has cost, changes, the service he used last
    static bool inside; static string service; static bool rail; static int due;   // tapped in now
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Balance = 0; metres = begun = outAt = 0f; paid = hops = due = 0; open = early = inside = rail = false; last = service = null; }
    public static bool Inside => inside;
    static float Now => Stats.PlaySeconds;
    public static void Init() => SaveGame.Add("card", () => string.Join("\t", Balance, metres.ToString("F0", C), begun.ToString("F0", C), outAt.ToString("F0", C), paid, hops, open ? 1 : 0, early ? 1 : 0, last), t =>
    {
        var f = t.Split('\t'); float F(int i) => i < f.Length && float.TryParse(f[i], System.Globalization.NumberStyles.Float, C, out float v) && !float.IsNaN(v) ? v : 0f; Balance = Mathf.Clamp((int)F(0), 0, 50000); metres = Mathf.Max(0f, F(1)); begun = F(2); outAt = F(3); paid = Mathf.Max(0, (int)F(4)); hops = (int)F(5); open = F(6) == 1f; early = F(7) == 1f; last = f.Length > 8 ? f[8] : null; inside = false;
    });
    static readonly System.Globalization.CultureInfo C = System.Globalization.CultureInfo.InvariantCulture;

    // money from the purse onto the card, until 'need' is on it. False: there is not enough
    static bool Fill(int need) { if (Balance >= Mathf.Max(need, LOW)) return true; int d = TOPUP; while (Balance + d < need) d += TOPUP; if (!Purse.Can(d)) d = (int)Math.Min(Purse.Have, d); if (Balance + d < need) return false; if (d > 0 && Purse.Pay(d)) { Balance += d; Hud.Toast("Travel card topped up by " + Purse.S(d), Hud.Note.Money); } return true; }
    public static bool TopUp(int cents) { if (!Purse.Pay(cents)) return false; Balance += cents; Hud.Toast("Card balance " + Purse.S(Balance), Hud.Note.Money); return true; }

    static bool Goes(string line, float now) => open && hops < HOPS && now - outAt < CHANGE && now - begun < WHOLE && line != last;   // still the same journey? (the same bus again is a new one)
    static bool Morning => DayNight.Hours < 7.75f && Days.Day % 7 != 0 && Days.Day % 7 != 6;
    // the fare for 'm' more metres now, for somebody who is about to get on or already inside
    public static int For(float m, bool byRail = true, string line = null)
    {
        bool goes = inside ? open : Goes(line, Now); float all = m + (goes ? metres : 0f); bool cheap = inside ? early : goes ? early : byRail && Morning; return Mathf.Max(0, Card(all) - (cheap ? EARLY : 0) - (goes ? paid : 0));
    }
    // the card is held to the reader on the way in: 'line' the number of the bus, or the name of the railway
    public static bool TapIn(string line, bool byRail)
    {
        float now = Now; bool goes = Goes(line, now); int need = goes ? Mathf.Max(0, Card(metres) - paid) : Base; if (!Fill(need)) { Hud.Toast("Your card needs at least " + Purse.S(need) + ". Top it up", Hud.Note.Bad); return false; }
        if (goes) hops++; else { metres = 0f; paid = hops = 0; begun = now; early = byRail && Morning; } open = inside = true; service = line; rail = byRail; Hud.Toast((goes ? "Tapped in, same journey. " : "Tapped in. ") + "Card " + Purse.S(Balance), Hud.Note.Money); SaveGame.Soon(); return true;
    }
    // ... and on the way out, 'm' metres later. Returns what it cost
    public static int TapOut(float m, string note = null)
    {
        if (!inside) return 0; int cost = For(m); inside = false; metres += m; if (!Fill(cost)) cost = Balance; Balance -= cost; paid += cost; outAt = Now; last = service;
        Hud.Toast((note ?? "Tapped out") + ": " + Km(m) + ", " + (cost == 0 ? "no extra fare" : Purse.S(cost)) + (hops > 0 ? " (change)" : early ? " (early train)" : "") + ". Card " + Purse.S(Balance), Hud.Note.Money); SaveGame.Soon(); return cost;
    }
    // brought out by somebody or by an accident: nothing is charged
    public static void Void() { inside = false; }
    public static string Km(float m) => (Mathf.Max(100f, m) / 1000f).ToString("0.0", C) + " km";
}
