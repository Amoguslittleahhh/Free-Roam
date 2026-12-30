using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

// Work with quick hands and a clear head in one spot: the wok, the tea stand, the letterboxes, the kitchen table of a pupil.

// A shift in one spot. He goes there, starts with E, and is held by the work until the time is up or he walks off (Backspace); the slip comes at the end and the clock goes on by the hours it stood for.
public abstract class DeskJob : Job
{
    protected Place place; protected bool on; protected float left; Interact.Spot spot; protected int good, bad; float leaveT; protected virtual float Hours => 1.5f; protected virtual float Length => 90f;
    protected abstract string Prompt { get; } protected abstract void Start(Player p); protected abstract void Work(Player p, float dt); protected abstract void Pay(Player p, bool gone); protected virtual void Pack() { }
    protected virtual Vector3 At => Jobs.Counter(place); protected virtual float Reach => Jobs.Reach(place); protected virtual Place Find(Player p) => Jobs.Nearest(Jobs.Me(p), kind.at ?? PlaceKind.Hawker);
    public override bool Holds => on;
    public override bool Begin(Player p) { place = Find(p); if (place == null) { Hud.Toast("Nobody near you needs a hand", Hud.Note.Bad); return false; } Ready(); return true; }
    protected void Ready() { on = false; Drop(spot); spot = Use(At, Reach, Prompt, Go); Jobs.Guide(At); }
    void Go(Player p)
    {
        if (on) return; if (p.gear.hunger < 0.06f) { Hud.Toast("Not on an empty stomach. Eat something first", Hud.Note.Bad); return; } if (!kind.Hours) { Hud.Toast("Work from " + kind.When, Hud.Note.Bad); return; } Drop(spot); spot = null; if (p.arms.Cur != null && !p.arms.Cur.d.melee) p.Equip(0); Phone.Close(); Hud.EndTalk(); Jobs.Guide(null); good = bad = 0; left = Length; on = true; JobPanel.Open(kind.name + ", " + place.name); Start(p);
    }
    public override void Tick(Player p, float dt)
    {
        if (!on) return; bool gone = p.car || p.body.Ragdolled || Crime.Stars > 0 || JobKeys.Down(Key.Backspace); left -= dt; JobPanel.Head(Jobs.Clock(left) + (good + bad > 0 ? "   " + good + " done" : "")); if (!gone && left > 0f) { Work(p, dt); return; }
        on = false; JobPanel.Close(); Pack(); Pay(p, gone); if (gone) { Jobs.Stop("You left in the middle of the shift"); return; } Hud.Fade(() => { Days.Skip(Hours); p.gear.hunger = Mathf.Max(0f, p.gear.hunger - 0.03f * Hours); }); if (Jobs.Now == this) Ready();
    }
    public override void Arrested(Player p) => Jobs.Stop();
    public override string Goal(Player p) => on ? null : (place.door - Jobs.Me(p)).sqrMagnitude < 200f ? Prompt + ", or end the job on your phone" : Prompt + " at " + place.name + ", " + Nav.Street(place.door);
    public override void End(bool well) { if (on) { on = false; JobPanel.Close(); Pack(); } }
}

// Behind the stove. The first times the steps of a dish are written out; soon only its name is, and the hands have to know. The wok wants its heat: too short is raw, too long is burnt.
public class CookJob : DeskJob
{
    static readonly string[] things = { "Rice", "Noodles", "Chicken", "Prawns", "Egg", "Greens", "Broth", "Sambal" }; const int WOK = 8;
    static readonly (string name, float pay, int[] steps, int level)[] menu =
    {
        ("Chicken rice", 2.0f, new[] { 0, 2, 5, 7 }, 0), ("Laksa", 2.2f, new[] { 1, 6, 3, 7 }, 0), ("Egg fried rice", 2.3f, new[] { 0, 4, WOK, 5 }, 0), ("Nasi lemak", 2.2f, new[] { 0, 2, 4, 7 }, 0), ("Mee goreng", 2.5f, new[] { 1, 7, 4, WOK }, 0), ("Char kway teow", 2.7f, new[] { 1, 3, 4, WOK, 5 }, 1), ("Chicken noodle soup", 2.4f, new[] { 1, 6, 2, 5 }, 1), ("Hokkien mee", 3.0f, new[] { 1, 6, 3, WOK, 7 }, 2), ("Sambal prawns", 3.1f, new[] { 7, 3, WOK, 5, 0 }, 3),
    };
    static readonly int[] known = new int[9]; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() => Array.Clear(known, 0, 9);
    int dish, step; float heat, wait, patience, money, tips, spoilt; bool slip, frying; string who; readonly List<(string, int)> show = new List<(string, int)>(); protected override string Prompt => "Take over the stove";
    protected override void Start(Player p) { money = tips = spoilt = 0f; Next(); var k = new List<string>(); for (int i = 0; i < 8; i++) { k.Add((i + 1).ToString()); k.Add(things[i]); } k.Add("Hold E"); k.Add("Wok"); k.Add("Backspace"); k.Add("Leave"); JobPanel.Keys(k.ToArray()); }
    void Next() { int d; do d = Random.Range(0, menu.Length); while (menu[d].level > kind.Level || d == dish && Random.value < 0.8f); dish = d; step = 0; heat = 0f; slip = frying = false; wait = 0f; who = Jobs.Name(); patience = 15f - Mathf.Min(5f, kind.Level) + menu[d].steps.Length * 0.6f; Draw(); }
    bool Written => known[dish] < 2; float Lo => 0.62f + 0.01f * kind.Level; float Hi => 0.86f - 0.012f * kind.Level;
    void Draw() { show.Clear(); var s = menu[dish].steps; for (int i = 0; i < s.Length; i++) show.Add((i < step || Written || slip && i == step ? s[i] == WOK ? "Wok" : things[s[i]] : "?", i < step ? 2 : i == step ? slip ? 3 : 1 : 0)); JobPanel.Steps(show); JobPanel.Say(menu[dish].name + " for " + who, Written ? "Follow the steps from left to right" : "You know this one by now"); }
    protected override void Work(Player p, float dt)
    {
        if (wait > 0f) { wait -= dt; if (wait <= 0f) Next(); return; } patience -= dt; bool wok = menu[dish].steps[step] == WOK; bool hold = JobKeys.Held(Key.E);
        if (wok) { if (hold) { frying = true; heat += dt * (0.42f + 0.02f * kind.Level); if (heat > 1.02f) { Spoil("Burnt"); return; } } else if (frying) { frying = false; if (heat < Lo) { JobPanel.Say(menu[dish].name + " for " + who, "Still raw. Back on the fire"); } else if (heat > Hi) { Spoil("Burnt"); return; } else { Synth.Play(Sounds.wok, p.transform.position + Vector3.up, 0.35f); Done(); return; } } JobPanel.Gauge(heat, Lo, Hi, "Fire: hold E, let go in the green"); } else JobPanel.Gauge(Mathf.Clamp01(patience / 16f), 0f, 0f, "The customer's patience");
        int k = JobKeys.Digit(8); if (k >= 0) { if (k == menu[dish].steps[step]) { Ui.SndMove(); Done(); return; } Ui.SndDeny(); if (slip) { Spoil("Wrong again. Into the bin"); return; } slip = true; patience -= 2f; Draw(); }
        if (patience <= 0f) Spoil(who + " has gone to another stall");
    }
    void Done()
    {
        slip = false; if (++step < menu[dish].steps.Length) { heat = 0f; Draw(); return; } good++; known[dish]++; money += menu[dish].pay; float t = Mathf.Clamp01(patience / 10f); tips += 0.5f * t; Ui.SndOk(); show.Clear(); JobPanel.Steps(null); JobPanel.Gauge(-1f); JobPanel.Say(t > 0.6f ? "\"Wah, so fast!\"" : "Served", ""); wait = 0.7f;
    }
    void Spoil(string why) { bad++; spoilt += 1f; Ui.SndDeny(); JobPanel.Steps(null); JobPanel.Gauge(-1f); JobPanel.Say(why, ""); wait = 1.1f; }
    protected override void Pay(Player p, bool gone) { float how = good / Mathf.Max(1f, good + bad * 1.5f); Jobs.Slip(kind, gone ? 0.1f : how, bad == 0 && good > 5 ? "Not one plate came back" : good == 0 ? "Not a single dish served" : null, (good + (good == 1 ? " dish" : " dishes"), money), ("Tips", tips), ("Spoilt food", -Mathf.Min(spoilt, money * 0.4f))); }
}

// A stand with a striped roof beside the entrance of a mall. Four things have to be right: the tea poured to the line, the sugar, what goes in, and shaken long enough. In the heat people queue for it.
public class TeaJob : DeskJob
{
    static readonly string[] teas = { "Black tea", "Green tea", "Oolong" }, tops = { "pearls", "grass jelly", "pudding" }; static readonly int[] sugars = { 0, 25, 50, 75, 100 };
    enum Step { Tea, Pour, Sugar, Top, Shake, Seal } Step step; int tea, sugar, top; bool ice; float cup, line, shake, wait, err, money, tips, patience; int lastSide; bool wrong; string who; Transform stand; readonly List<(string, int)> show = new List<(string, int)>();
    protected override string Prompt => "Open the tea stand"; Vector3 Spot { get { Vector3 v = place.door + place.outward * 3.4f + Vector3.Cross(Vector3.up, place.outward) * -5.2f; v.y = City.KERB; return v; } }
    protected override Vector3 At => Spot; protected override float Reach => 2.6f;
    public override bool Begin(Player p) { if (!base.Begin(p)) return false; stand = Stand(Spot, Quaternion.LookRotation(place.outward).eulerAngles.y); return true; }
    protected override void Start(Player p) { money = tips = 0f; p.MoveTo(Spot - place.outward * 0.85f + Vector3.up * 0.03f, Quaternion.LookRotation(place.outward).eulerAngles.y); Next(); }
    void Next()
    {
        tea = Random.Range(0, 3); sugar = Random.Range(0, 5); top = Random.Range(0, 3); ice = Random.value < 0.6f + 0.3f * Weather.Heat; line = ice ? Random.Range(0.52f, 0.64f) : Random.Range(0.74f, 0.88f); cup = shake = err = 0f; wrong = false; step = Step.Tea; who = Jobs.Name(); patience = 17f - kind.Level * 0.8f; wait = 0f; Draw();
    }
    string Order => teas[tea] + ", " + sugars[sugar] + "% sugar, " + tops[top] + (ice ? ", with ice" : ", no ice");
    void Draw()
    {
        show.Clear(); string[] n = { teas[tea], "Pour", sugars[sugar] + "%", char.ToUpper(tops[top][0]) + tops[top].Substring(1), "Shake", "Seal" }; for (int i = 0; i < 6; i++) show.Add((n[i], i < (int)step ? 2 : i == (int)step ? 1 : 0)); JobPanel.Steps(show); JobPanel.Say(Order + ", for " + who, ""); JobPanel.Gauge(-1f);
        switch (step) { case Step.Tea: JobPanel.Keys("1", teas[0], "2", teas[1], "3", teas[2], "Backspace", "Leave"); break; case Step.Pour: JobPanel.Keys("Hold E", "Pour. Let go at the line"); break; case Step.Sugar: JobPanel.Keys("1", "0%", "2", "25%", "3", "50%", "4", "75%", "5", "100%"); break; case Step.Top: JobPanel.Keys("1", "Pearls", "2", "Grass jelly", "3", "Pudding"); break; case Step.Shake: JobPanel.Keys("A+D", "Shake: one after the other"); break; case Step.Seal: JobPanel.Keys("E", "Seal the cup"); break; }
    }
    void Pick(int k, int want) { if (k < 0) return; if (k == want) { Ui.SndMove(); step++; Draw(); } else { Ui.SndDeny(); wrong = true; patience -= 3f; } }
    protected override void Work(Player p, float dt)
    {
        if (wait > 0f) { wait -= dt; if (wait <= 0f) Next(); return; } patience -= dt; switch (step)
        {
            case Step.Tea: Pick(JobKeys.Digit(3), tea); break; case Step.Sugar: Pick(JobKeys.Digit(5), sugar); break; case Step.Top: Pick(JobKeys.Digit(3), top); break;
            case Step.Pour: float band = 0.055f - 0.004f * kind.Level; if (JobKeys.Held(Key.E)) { cup += dt * 0.46f; if (cup > 1f) { Fail("It runs over the counter"); return; } } else if (cup > 0.08f) { err = Mathf.Abs(cup - line); step++; Draw(); if (err > 0.18f) JobPanel.Say(Order + ", for " + who, cup < line ? "Rather little in it" : "Rather full"); break; } JobPanel.Gauge(cup, line - band, line + band, "In the cup"); break;
            case Step.Shake: int s = JobKeys.Down(Key.A) ? -1 : JobKeys.Down(Key.D) ? 1 : 0; if (s != 0 && s != lastSide) { lastSide = s; shake += 0.125f; Synth.Play2D(Synth.Noise("ice", 0.07f, 1f, 5200f), 0.25f); } JobPanel.Gauge(shake, 0f, 0f, "Foam"); if (shake >= 1f) { step++; Draw(); } break;
            case Step.Seal: if (JobKeys.Down(Key.E)) { Serve(); return; } break;
        }
        if (patience <= 0f) Fail(who + " could not wait");
    }
    void Serve() { float q = Mathf.Clamp01(1f - err / 0.2f) * (wrong ? 0.6f : 1f), hot = 1f + 0.5f * Weather.Heat; good++; money += 1.5f + 0.6f * q; tips += Mathf.Clamp01(patience / 9f) * q * 0.6f * hot; Synth.Play2D(Synth.Clip(Sounds.click), 0.6f); Ui.SndOk(); JobPanel.Steps(null); JobPanel.Gauge(-1f); JobPanel.Say(q > 0.85f ? "Exactly to the line. " + who + " takes a picture of it" : q > 0.5f ? "\"Thank you!\"" : "\"Hm. It will do.\"", ""); wait = 0.7f; }
    void Fail(string why) { bad++; Ui.SndDeny(); JobPanel.Steps(null); JobPanel.Gauge(-1f); JobPanel.Say(why, ""); wait = 1f; }
    protected override void Pay(Player p, bool gone) => Jobs.Slip(kind, gone ? 0.1f : good / Mathf.Max(1f, good + bad * 1.4f), Weather.Heat > 0.4f ? "In this heat they queue round the corner" : null, (good + (good == 1 ? " cup" : " cups"), money), ("Tips", tips), ("Wasted cups", -Mathf.Min(bad * 0.8f, money * 0.4f)));
    public override void End(bool well) { base.End(well); if (stand) UnityEngine.Object.Destroy(stand.gameObject); }
    // counter with a rounded front, two posts, a striped awning, a row of cups, the sealing machine, jars
    static Transform Stand(Vector3 at, float yaw)
    {
        var t = Shape.Root("tea stand", at, yaw); Color cream = new Color(0.90f, 0.87f, 0.78f), jade = new Color(0.16f, 0.46f, 0.36f), steel = new Color(0.62f, 0.63f, 0.64f); Shape.Part(t, "counter", cream, 0.35f, 0f, m => { Shape.Rounded(m, new Vector3(0f, 0.49f, 0f), new Vector3(2.1f, 0.86f, 0.66f), 0.07f); }); Shape.Part(t, "band", jade, 0.4f, 0f, m => { Shape.Rounded(m, new Vector3(0f, 0.62f, 0.333f), new Vector3(1.96f, 0.30f, 0.012f), 0.005f); foreach (int s in new[] { -1, 1 }) Shape.Rounded(m, new Vector3(s * 0.8f, 0.05f, 0f), new Vector3(0.28f, 0.10f, 0.5f), 0.03f); });
        Shape.Part(t, "top", new Color(0.44f, 0.29f, 0.18f), 0.45f, 0f, m => Shape.Rounded(m, new Vector3(0f, 0.94f, 0.02f), new Vector3(2.22f, 0.045f, 0.78f), 0.018f)); Shape.Part(t, "posts", steel, 0.6f, 0.8f, m => { foreach (int s in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Shape.Tube(m, new Vector3(s * 1.02f, 0f, z * 0.34f), new Vector3(s * 1.02f, 2.15f + (z < 0 ? 0.28f : 0f), z * 0.34f), 0.018f, 8); Shape.Rounded(m, new Vector3(0.66f, 1.10f, -0.08f), new Vector3(0.30f, 0.30f, 0.32f), 0.03f); Shape.Tube(m, new Vector3(0.66f, 1.0f, 0.13f), new Vector3(0.66f, 1.03f, 0.13f), 0.05f, 16); });
        for (int i = 0; i < 9; i++) { int k = i; Shape.Part(t, "awning", i % 2 == 0 ? jade : cream, 0.2f, 0f, m => { float x0 = -1.17f + k * 0.26f, x1 = x0 + 0.26f; Vector3 a = new Vector3(x0, 2.47f, -0.48f), b = new Vector3(x1, 2.47f, -0.48f), c = new Vector3(x1, 2.12f, 0.72f), d = new Vector3(x0, 2.12f, 0.72f), n = Vector3.Cross(d - a, b - a).normalized; m.Quad(a, d, c, b, n, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); m.Quad(b, c, d, a, -n, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); for (int j = 0; j < 6; j++) { float u0 = j / 6f, u1 = (j + 1) / 6f, y0 = -0.16f - 0.05f * Mathf.Sin(u0 * Mathf.PI), y1 = -0.16f - 0.05f * Mathf.Sin(u1 * Mathf.PI); Vector3 p0 = Vector3.Lerp(d, c, u0), p1 = Vector3.Lerp(d, c, u1); m.Quad(p0 + Vector3.up * y0, p0, p1, p1 + Vector3.up * y1, Vector3.forward, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); m.Quad(p1 + Vector3.up * y1, p1, p0, p0 + Vector3.up * y0, Vector3.back, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }); }
        Shape.Part(t, "cups", new Color(0.92f, 0.92f, 0.90f), 0.5f, 0f, m => { for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) m.Cylinder(new Vector3(-0.92f + i * 0.105f, 0.963f + j * 0.028f, -0.22f), new Vector3(-0.92f + i * 0.105f, 1.075f + j * 0.028f, -0.22f), 0.032f, 0.045f, 14); }); Shape.Part(t, "tea", new Color(0.34f, 0.16f, 0.06f), 0.85f, 0f, m => { for (int i = 0; i < 3; i++) m.Cylinder(new Vector3(-0.30f + i * 0.21f, 0.963f, -0.16f), new Vector3(-0.30f + i * 0.21f, 1.17f, -0.16f), 0.07f, 0.075f, 18); }); Shape.Part(t, "lids", steel, 0.7f, 0.9f, m => { for (int i = 0; i < 3; i++) { m.Cylinder(new Vector3(-0.30f + i * 0.21f, 1.17f, -0.16f), new Vector3(-0.30f + i * 0.21f, 1.19f, -0.16f), 0.08f, 0.074f, 18); m.Cylinder(new Vector3(-0.30f + i * 0.21f, 1.19f, -0.16f), new Vector3(-0.30f + i * 0.21f, 1.21f, -0.16f), 0.014f, 0.014f, 8); } });
        Shape.Part(t, "drinks", new Color(0.72f, 0.50f, 0.32f), 0.75f, 0f, m => { for (int i = 0; i < 3; i++) m.Cylinder(new Vector3(0.12f + i * 0.12f, 0.963f, 0.24f), new Vector3(0.12f + i * 0.12f, 1.09f, 0.24f), 0.032f, 0.044f, 16); }); Shape.Part(t, "straws", new Color(0.80f, 0.22f, 0.30f), 0.4f, 0f, m => { for (int i = 0; i < 3; i++) Shape.Tube(m, new Vector3(0.12f + i * 0.12f, 0.99f, 0.24f), new Vector3(0.14f + i * 0.12f, 1.19f, 0.25f), 0.006f, 6); });
        var w = new GameKit.MB(); CityArt.Write(w, "PEARL & LEAF", CityArt.GREEN, new Vector3(0f, 0.62f, 0.3415f), Vector3.left, Vector3.forward, 0.17f, 1.8f); GameKit.Render(t, "name", w.ToMesh("name"), CityArt.Letters(false), false); var box = GameKit.Solid(t, new Vector3(-1.08f, 0f, -0.33f), new Vector3(1.08f, 0.96f, 0.36f), "tea stand"); box.transform.localPosition = Vector3.zero; box.transform.localRotation = Quaternion.identity; return t;
    }
}

// Under a block of flats, in front of the letterboxes: one letter after another into the right box. The storey is the row, the last digits the column; letters for another block go back to the office.
public class PostJob : DeskJob
{
    const int COLS = 6; int rows, lo, r, c, wantR, wantC, round, returned; bool foreign, rush; string letter; float money, flash; bool hit; Place last; static readonly string[] sorts = { "Letter", "Bank letter", "Postcard", "Town council notice", "Parcel slip", "Electricity bill", "Birthday card" };
    protected override string Prompt => "Open the letterboxes"; protected override float Length => 65f; protected override float Hours => 0.75f;
    protected override Place Find(Player p) => Jobs.Pick(Jobs.Me(p), round == 0 ? 0f : 60f, round == 0 ? 260f : 330f, last, PlaceKind.Flats);
    protected override void Start(Player p) { rows = Mathf.Min(6, Mathf.Max(3, place.floors - 1)); money = 0f; returned = 0; JobPanel.Keys("W+A+S+D", "Choose the box", "E", "Put it in", "R", "Return to sender", "Backspace", "Leave"); r = c = 0; Next(); }
    static string Unit(int storey, int col) => "#" + storey.ToString("00") + "-" + (101 + col * 2);
    void Next()
    {
        lo = Random.Range(2, Mathf.Max(3, place.floors - rows + 2)); wantR = Random.Range(0, rows); wantC = Random.Range(0, COLS); foreign = Random.value < 0.16f + 0.02f * kind.Level; rush = Random.value < 0.2f; string blk = place.name.Split(' ').Length > 1 ? place.name.Split(' ')[1] : "400"; if (foreign) { int.TryParse(blk, out int n); blk = (n + (Random.value < 0.5f ? 1 : 10) * (Random.value < 0.5f ? 1 : -1)).ToString(); } letter = sorts[Random.Range(0, sorts.Length)] + ": " + Jobs.Name() + ", Blk " + blk + " " + Unit(lo + wantR, wantC); flash = 0f; Draw();
    }
    void Draw()
    {
        var l = new List<(string, int)>(); int row = r; for (int i = 0; i < COLS; i++) l.Add((Unit(lo + row, i), i == c ? 1 : 0)); JobPanel.Steps(l); JobPanel.Say(letter, "You stand at " + place.name + ". Storey " + (lo + r).ToString("00") + " of " + lo.ToString("00") + " to " + (lo + rows - 1).ToString("00") + (rush ? ". Express: worth double" : ""));
    }
    protected override void Work(Player p, float dt)
    {
        if (flash > 0f) { flash -= dt; if (flash <= 0f) Next(); return; } bool moved = false; if (JobKeys.Down(Key.W)) { r = Mathf.Min(rows - 1, r + 1); moved = true; } if (JobKeys.Down(Key.S)) { r = Mathf.Max(0, r - 1); moved = true; } if (JobKeys.Down(Key.A)) { c = Mathf.Max(0, c - 1); moved = true; } if (JobKeys.Down(Key.D)) { c = Mathf.Min(COLS - 1, c + 1); moved = true; } if (moved) { Ui.SndMove(); Draw(); }
        bool e = JobKeys.Down(Key.E), back = JobKeys.Down(Key.R); if (!e && !back) return; hit = back ? foreign : !foreign && r == wantR && c == wantC; if (hit) { good++; money += (back ? 0.6f : 0.75f) * (rush ? 2f : 1f); if (back) returned++; Synth.Play2D(Synth.Noise("flap", 0.09f, 1f, 1500f), 0.5f); Ui.SndOk(); JobPanel.Say(back ? "Back to the office with it" : "In the box", ""); flash = 0.22f; } else { bad++; Ui.SndDeny(); JobPanel.Say(foreign ? "That one is for another block. Return it" : back ? "It belongs here after all: " + Unit(lo + wantR, wantC) : "Wrong box. It was " + Unit(lo + wantR, wantC), ""); flash = 1.2f; }
    }
    public override string Goal(Player p) => on ? null : base.Goal(p);
    protected override void Pay(Player p, bool gone) { float how = good / Mathf.Max(1f, good + bad * 1.5f); Jobs.Slip(kind, gone ? 0.1f : how, bad == 0 && good > 6 ? "Every letter where it belongs" : bad > 3 ? "The neighbours will be swapping letters tonight" : null, (good + " letters", money), ("Walk to the next block", round > 0 ? 6f : 3f), ("Complaints", -Mathf.Min(bad * 0.8f, money * 0.5f))); round++; last = place; var q = Find(p); if (q != null) place = q; }
}

// A pupil at the kitchen table. Sums, science, English and the city itself; four answers, the clock runs. The parents pay for what has been learnt.
public class TutorJob : DeskJob
{
    protected override string Prompt => "Ring at your pupil's door"; protected override float Length => 80f; protected override float Hours => 1f; string pupil; float money, wait; int right, streak; string[] ans = new string[4];
    static readonly (string q, string a, string b, string c, string d)[] bank =
    {
        ("What do plants take in from the air to make food?", "Carbon dioxide", "Oxygen", "Nitrogen", "Helium"), ("Which part of the cell holds the genes?", "The nucleus", "The wall", "The sap", "The membrane"), ("Water boils at 100 degrees. At what pressure?", "At sea level", "On a high mountain", "In a vacuum", "At any pressure"), ("Which gas do we breathe in most of?", "Nitrogen", "Oxygen", "Carbon dioxide", "Hydrogen"), ("What pulls the tides?", "The moon", "The wind", "The clouds", "The ships"),
        ("Which is a mammal?", "Dolphin", "Shark", "Penguin", "Monitor lizard"), ("Light travels fastest through", "empty space", "water", "glass", "air"), ("What does a voltmeter measure?", "Voltage", "Current", "Resistance", "Power"), ("Thunder comes after lightning because", "sound is slower than light", "clouds are heavy", "rain blocks it", "it starts later"), ("Rust needs iron, water and", "oxygen", "sugar", "light", "carbon"),
        ("She ____ to school by bus every day.", "goes", "go", "going", "gone"), ("Neither of the boys ____ here.", "is", "are", "were", "be"), ("The opposite of 'generous' is", "mean", "kind", "rich", "loud"), ("If I ____ you, I would take an umbrella.", "were", "am", "be", "been"), ("Which word is spelt correctly?", "Necessary", "Neccessary", "Necesary", "Neccesary"), ("The plural of 'thief' is", "thieves", "thiefs", "thieve", "thiefes"), ("He has lived here ____ 2015.", "since", "for", "from", "at"), ("A group of lions is called a", "pride", "herd", "school", "flock"),
        ("In which year did Singapore become independent?", "1965", "1945", "1959", "1971"), ("How many stars are on Singapore's flag?", "Five", "Four", "Six", "Seven"), ("What is Singapore's national flower?", "An orchid", "A lotus", "A hibiscus", "A jasmine"), ("Which is not an official language of Singapore?", "Thai", "Tamil", "Malay", "Mandarin"), ("The island lies how far from the equator?", "About 137 km", "About 1,370 km", "On it", "About 5,000 km"), ("What does 'Singapura' mean?", "Lion city", "Sea town", "Green island", "Long bridge"), ("What is a hawker centre?", "Food stalls under one roof", "A bird park", "A bus depot", "A market for cars"), ("HDB stands for Housing and ____ Board.", "Development", "Design", "District", "Dwelling"),
    };
    int asked, correct; string text; readonly List<int> used = new List<int>(); protected override Place Find(Player p) => Jobs.Pick(Jobs.Me(p), 0f, 320f, place, PlaceKind.Flats, PlaceKind.Condo);
    protected override void Start(Player p) { pupil = Jobs.Name(); money = 0f; right = streak = asked = 0; used.Clear(); Next(); }
    void Next()
    {
        asked++; string a; string[] w; if (Random.value < 0.5f) Sum(out text, out a, out w); else { int i; do i = Random.Range(0, bank.Length); while (used.Contains(i) && used.Count < bank.Length); used.Add(i); var q = bank[i]; text = q.q; a = q.a; w = new[] { q.b, q.c, q.d }; }
        correct = Random.Range(0, 4); for (int i = 0, k = 0; i < 4; i++) ans[i] = i == correct ? a : w[k++]; wait = 0f; JobPanel.Steps(null); JobPanel.Say(text, pupil + ", question " + asked + (streak >= 3 ? ". " + streak + " right in a row" : "")); JobPanel.Keys("1", ans[0], "2", ans[1], "3", ans[2], "4", ans[3]);
    }
    // sums that grow with his reputation
    void Sum(out string q, out string a, out string[] w)
    {
        int k = Random.Range(0, 3 + Mathf.Min(4, kind.Level + 1)), x, y, r; switch (k)
        {
            case 0: x = Random.Range(12, 60); y = Random.Range(6, 15); r = x * y; q = x + " x " + y + " = ?"; Near(r, y, x, out a, out w); return; case 1: x = Random.Range(3, 13); y = Random.Range(11, 40); r = y; q = x * y + " divided by " + x + " = ?"; Near(r, 1, 2, out a, out w); return; case 2: x = 5 * Random.Range(1, 18); y = 20 * Random.Range(2, 16); r = x * y / 100; q = x + "% of $" + y + " = ?"; Near(r, 2, 5, out a, out w, "$"); return;
            case 3: x = Random.Range(2, 10); y = Random.Range(3, 25); r = y; int z = Random.Range(2, 20); q = x + "x + " + z + " = " + (x * y + z) + ". What is x?"; Near(r, 1, 3, out a, out w); return; case 4: x = Random.Range(4, 13); y = Random.Range(5, 16); r = x * y / 2; if (x * y % 2 != 0) { y++; r = x * y / 2; } q = "A triangle has base " + x + " cm and height " + y + " cm. Its area?"; a = r + " cm\u00b2"; w = new[] { x * y + " cm\u00b2", (r + x) + " cm\u00b2", (x + y) + " cm\u00b2" }; if (w[2] == a || w[2] == w[1]) w[2] = r + 1 + " cm\u00b2"; return;
            case 5: x = Random.Range(40, 90); y = Random.Range(2, 6); q = "A train runs at " + x + " km/h. How far in " + y * 30 + " minutes?"; a = (x * y / 2f).ToString("0.#") + " km"; w = new[] { x * y + " km", (x * y / 2f + x * 0.5f).ToString("0.#") + " km", (x * y / 2f - 5f).ToString("0.#") + " km" }; return; default: x = Random.Range(3, 13); r = x * x; q = "The square root of " + r + "?"; Near(x, 1, 2, out a, out w); return;
        }
    }
    static void Near(int r, int d, int e, out string a, out string[] w, string pre = "") { d = Mathf.Max(1, d); if (e == d) e++; a = pre + r; int s = Random.value < 0.5f ? 1 : -1; var l = new List<int>(); foreach (int t in new[] { r + s * d, r - s * d, r + s * e, r + 10, r + 1, r + 7 }) if (t != r && t > 0 && !l.Contains(t)) l.Add(t); w = new[] { pre + l[0], pre + l[1], pre + l[2] }; }
    protected override void Work(Player p, float dt)
    {
        if (wait > 0f) { wait -= dt; if (wait <= 0f) Next(); return; } int k = JobKeys.Digit(4); if (k < 0) return; if (k == correct) { good++; right++; streak++; money += 2.6f + Mathf.Min(1.4f, streak * 0.2f); Ui.SndOk(); JobPanel.Say(streak % 4 == 0 ? pupil + ": \"Oh! Now I get it.\"" : "Right", ""); wait = 0.45f; } else { bad++; streak = 0; Ui.SndDeny(); JobPanel.Say("It is " + ans[correct], "You explain it once more"); wait = 2.2f; }
    }
    protected override void Pay(Player p, bool gone) { float how = good / Mathf.Max(1f, good + bad); Jobs.Slip(kind, gone ? 0.1f : how, how > 0.9f ? pupil + "'s mother packs you a box of cookies" : how < 0.5f ? "\"Perhaps you should look at the books again yourself.\"" : null, ("One hour of tuition", 8f * Mathf.Clamp01(how + 0.2f)), (good + " questions understood", money)); if (how > 0.9f && !gone && p.gear.FoodCount < p.gear.FoodRoom) p.gear.Pack("kayatoast"); var q = Find(p); if (q != null) place = q; }
}
