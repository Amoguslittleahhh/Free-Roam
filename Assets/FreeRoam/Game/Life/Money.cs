using UnityEngine;

// The money in the pocket, to the cent (a kopi costs $1.40). Prices are given in cents everywhere below; Player.Money stays whole dollars, the coins are kept here.
public static class Purse
{
    static int coins; static float spentCents;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { coins = 0; spentCents = 0f; }
    public static int Coins { get => coins; set => coins = Mathf.Clamp(value, 0, 99); }
    public static long Have => Player.I ? Player.I.Money * 100L + coins : 0;
    public static bool Can(int cents) => cents <= Have || Creative.On;   // (in creative mode shops ask for nothing)
    public static bool Pay(int cents) { if (cents < 0 || !Can(cents)) return false; if (Creative.On) return true; Set(Have - cents); SaveGame.Soon(); spentCents += cents; int whole = (int)(spentCents / 100f); Stats.Spent += whole; spentCents -= whole * 100f; return true; }
    public static void Get(int cents) => Set(Have + cents);
    static void Set(long all) { if (!Player.I) return; all = System.Math.Max(0L, System.Math.Min(all, int.MaxValue * 100L)); Player.I.Money = (int)(all / 100); coins = (int)(all % 100); }
    public static string S(int cents) => cents % 100 == 0 ? "$" + (cents / 100).ToString("N0") : "$" + (cents / 100).ToString("N0") + "." + (cents % 100).ToString("00");
    // from the pocket first, the rest from the bank card
    public static int Both => Player.I ? (int)System.Math.Min(int.MaxValue, (long)Player.I.Money + Bank.Balance) : 0;
    public static bool PayBoth(int dollars) { if (Creative.On) return dollars >= 0; if (dollars < 0 || dollars > Both) return false; SaveGame.Soon(); int cash = Mathf.Min(dollars, Player.I.Money); Player.I.Money -= cash; Bank.Balance -= dollars - cash; Stats.Spent += dollars; return true; }
}

// Days as the game counts them (one lasts 48 minutes), and time that is slept, treated or sat away.
public static class Days
{
    public static int Day = 1; static float last = -1f; public static System.Action New;   // New: called once for every midnight
    // when he last got up, in hours since the game's first midnight: nobody sleeps twice in a row, however much interest the bank pays for it
    public static float Up; public static float Now => Day * 24f + DayNight.Hours; public static float Awake => Mathf.Max(0f, Now - Up); public static bool Tired => Awake > 10f || Awake > 5f && (DayNight.Hours > 20.5f || DayNight.Hours < 5f);
    public static void Set(int day, float hours, float up) { Day = day; DayNight.Hours = last = Mathf.Repeat(hours, 24f); Up = Mathf.Min(up, Now); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Day = 1; last = -1f; New = null; Up = 31f; }   // (up since seven on the first morning)
    public static void Tick() { float h = DayNight.Hours; if (last >= 0f && h < last - 12f) Next(); last = h; }
    static void Next() { Day++; Bank.Midnight(); Bills.Midnight(); New?.Invoke(); }
    public static void Skip(float hours)
    {
        if (hours <= 0f) return; float to = DayNight.Hours + hours; int nights = Mathf.FloorToInt(to / 24f); for (int i = 0; i < nights; i++) Next(); DayNight.Hours = last = Mathf.Repeat(to, 24f); if (hours >= 5f) Up = Now;   // a night, wherever it was spent
    }
    public static float Until(float hour) { float d = Mathf.Repeat(hour - DayNight.Hours, 24f); return d < 0.1f ? 24f : d; }
    public static string Name(int d) => new[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" }[((d % 7) + 7) % 7];
}

// Tembusu Savings: what lies here is not lost, whatever happens in the street. 1 % interest a day on up to $10,000; a loan costs 2 % a day.
public static class Bank
{
    public const string NAME = "Tembusu Savings"; public const int LOAN_MAX = 3000; public static int Balance, Loan;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Balance = Loan = 0; PaidAt = 0f; }
    public static void Deposit(int d) { var p = Player.I; d = Mathf.Min(d, p.Money); if (d <= 0) return; p.Money -= d; Balance += d; SaveGame.Soon(); }
    public static void Withdraw(int d) { var p = Player.I; d = Mathf.Min(d, Balance); if (d <= 0) return; Balance -= d; p.Money += d; Bills.NotIncome(d); }
    public static void Borrow(int d) { d = Mathf.Min(d, LOAN_MAX - Loan); if (d <= 0) return; Loan += d; Player.I.Money += d; Bills.NotIncome(d); }
    public static void Repay(int d) { d = Mathf.Min(d, Loan); if (d <= 0 || !Purse.PayBoth(d)) return; Loan -= d; }
    public static float PaidAt; public static void Midnight() { float share = Mathf.Clamp01((Stats.PlaySeconds - PaidAt) / 1200f); PaidAt = Stats.PlaySeconds; Balance = (int)System.Math.Min(2000000000L, (long)Balance + Mathf.Min(100, Mathf.FloorToInt(Balance * 0.01f * share)));   // (a day slept away earns next to nothing: twenty minutes on his feet make a full day)
        if (Loan > 0) Loan = Mathf.Min(LOAN_MAX * 2, Loan + Mathf.CeilToInt(Loan * 0.02f)); }
}

// What is owed, and to whom: the hospital, the court. Whoever has agreed to instalments pays a fifth of every dollar he takes in until it is settled; whoever walked out gets calls from a collector.
public static class Bills
{
    public static int Hospital, Court; public static bool Refused; static int calls; static float callT; static int seen = -1; static float shareToast; static int shareSum;
    public static int Plan, PlanTill; public const string PLAN = "Kampong Shield"; public const int CAP = 5000, EMERGENCY_ONLY = 3000;   // Plan: 0 none, 1 Basic, 2 Plus; the hospital writes off what goes beyond CAP
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Hospital = Court = 0; Refused = false; calls = 0; callT = 0f; seen = -1; Plan = PlanTill = 0; shareToast = 0f; shareSum = 0; }

    public static bool Insured => Plan > 0 && Days.Day <= PlanTill; public static float Cover => !Insured ? 0f : Plan == 2 ? 0.9f : 0.6f; public const int EXCESS = 50;
    public static int PlanPrice(int plan) => plan == 2 ? 140 : 60; public static string PlanName(int plan) => PLAN + (plan == 2 ? " Plus" : " Basic");
    public static int Percent(int plan) => plan == 2 ? 90 : 60;   // of a hospital bill (Cover: the same as a share)
    public static void Insure(int plan) { PlanTill = (Insured && Plan == plan ? PlanTill : Days.Day) + 7; Plan = plan; Hud.Toast("Insured until day " + PlanTill, Hud.Note.Good); }
    public static bool EmergencyOnly => Refused && Hospital > 0 || Hospital > EMERGENCY_ONLY;

    public static void Owe(int dollars, bool refused) { Hospital = Mathf.Min(CAP, Hospital + dollars); Refused = refused; calls = 0; callT = 240f; }
    public static void Settle(int dollars) { int d = Mathf.Min(dollars, Hospital); if (d <= 0 || !Purse.PayBoth(d)) return; Hospital -= d; if (Hospital <= 0) Clear(); }
    public static void SettleCourt(int dollars) { int d = Mathf.Min(dollars, Court); if (d <= 0 || !Purse.PayBoth(d)) return; Court -= d; }
    static void Clear() { Hospital = 0; Refused = false; calls = 0; }

    public static void NotIncome(int d) { if (seen >= 0) seen += d; Stats.Earned -= d; SaveGame.Soon(); }   // money that was his before: no instalment is taken from it, and the record does not count it as earned
    public static void Known() { if (Player.I) seen = Player.I.Money; calls = 0; callT = 300f; }   // a saved game has been read
    public static void Midnight() { if (Plan > 0 && Days.Day == PlanTill + 1) { Hud.Toast(PlanName(Plan) + " has run out", Hud.Note.Info); Plan = 0; } if (Refused && Hospital > 0) Hospital = Mathf.Min(CAP, Hospital + Mathf.CeilToInt(Hospital * 0.03f)); }

    public static void Tick(Player p)
    {
        if (seen < 0) seen = p.Money;
        if (p.Money > seen)
        {   // income: a fifth goes to the hospital and a fifth to the court, if they are owed something and it was agreed (or ordered)
            int gain = p.Money - seen, h = Hospital > 0 && !Refused ? Mathf.Min(Hospital, Mathf.CeilToInt(gain * 0.2f)) : 0, c = Court > 0 ? Mathf.Min(Court, Mathf.CeilToInt(gain * 0.2f)) : 0; if (h + c > gain) c = Mathf.Max(0, gain - h);
            if (h + c > 0) { p.Money -= h + c; Hospital -= h; Court -= c; Stats.Spent += h + c; shareSum += h + c; shareToast = Time.unscaledTime + 1.2f; if (h > 0 && Hospital <= 0) { Clear(); Hud.Toast("The hospital bill is paid off", Hud.Note.Good); } if (c > 0 && Court <= 0) { Court = 0; Hud.Toast("The fines are paid off", Hud.Note.Good); } }
        }
        seen = p.Money; if (shareSum > 0 && Time.unscaledTime > shareToast) { Hud.Toast("Instalment: $" + shareSum.ToString("N0") + (Hospital + Court > 0 ? ", $" + (Hospital + Court).ToString("N0") + " to go" : ""), Hud.Note.Money); shareSum = 0; }
        if (!Refused || Hospital <= 0) return;
        callT -= Time.deltaTime; if (callT > 0f || Hud.Talking || Hud.MenuOpen || Hud.WheelOpen || Game.Over || Crime.Stars > 0 || p.car || p.body.Velocity.sqrMagnitude > 9f) return;   // nobody is rung up in the middle of a chase
        Ring();
    }
    static void Ring()
    {
        callT = 420f; calls++; Synth.Play2D(Synth.Tinkle(), 0.5f); Synth.Play2D(Synth.Tinkle(), 0.5f, 0.25f);
        if (calls > 3) { Refused = false; Hud.Talk(null, "Collector, on the phone", "The court has signed it. From now on a fifth of what you earn goes to the hospital until the $" + Hospital.ToString("N0") + " are paid.", ("Fine", () => { })); return; }
        int part = Mathf.Min(100, Hospital);
        Hud.Talk(null, "Collector, on the phone", calls == 1 ? "Good day. You left the hospital owing $" + Hospital.ToString("N0") + ". How would you like to settle it?" : "Me again. It is $" + Hospital.ToString("N0") + " now, and it grows every day.",
            ("Pay all of it", () => { if (Purse.Both < Hospital) Hud.Toast("You do not have $" + Hospital.ToString("N0"), Hud.Note.Bad); else { Settle(Hospital); Hud.Toast("The hospital bill is paid off", Hud.Note.Good); } }),
            ("Pay $" + part, () => { if (Purse.Both < part) Hud.Toast("You do not have $" + part, Hud.Note.Bad); else { Settle(part); callT = 900f; } }),
            ("Agree to instalments", () => { Refused = false; Hud.Toast("A fifth of what you earn goes to the hospital", Hud.Note.Info); }),
            ("Hang up", () => { Hospital = Mathf.Min(CAP, Hospital + 25); Hud.Toast("Reminder fee: $25", Hud.Note.Bad); }));
    }
}
