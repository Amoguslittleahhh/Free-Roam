using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

// Everything the player reads: the live display while playing (this file and UI/Carried.cs), the weapon wheel, and the full-screen pages (UI/Pages.cs, UI/Inventory.cs, UI/Shops.cs, UI/Dialogue.cs).
// This class alone decides which page is up, and with it whether the game's clock runs, whether sound plays and who has the mouse.
public partial class Hud : MonoBehaviour
{
    public enum Note { Info, Police, Good, Bad, Money }
    public enum Page { None, Title, Pause, Guns, List, Form, Arena }   // Guns: any counter with a shelf (Hud.Counter); List: a list of offers; Form: a paper to be answered
    public static Hud I;
    public static Page Open { get; private set; }
    public static bool MenuOpen => Open != Page.None;
    public static bool WheelOpen { get; private set; }
    public static Vehicle LastCar;   // the car the player left last, marked on the map
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; Open = Page.None; WheelOpen = false; LastCar = null; queue.Clear(); hitT = 0f; hinted.Clear(); clock = 1f; fading = false; clockAt = heldFrame = -1; }   // Domain Reload can be off: statics would keep destroyed objects from the last Play

    static readonly Queue<(string, Note)> queue = new Queue<(string, Note)>(); static float hitT; static bool hitHead, hitKill; static readonly HashSet<string> hinted = new HashSet<string>();
    public static void Toast(string s, Note kind = Note.Info) { queue.Enqueue((s, kind)); }
    public static void Fresh() { if (I) I.shownMoney = -1f; }   // (WORK: another life, another purse: no counting up or down)
    public static void HitMarker(bool head, bool kill = false) { if (Arena.On && (hitT != Time.unscaledTime || kill)) Ui.SndHit(head, kill); hitKill = kill || hitT == Time.unscaledTime && hitKill; hitHead = head || hitT == Time.unscaledTime && hitHead; hitT = Time.unscaledTime; }

    VisualElement hud, radarBox, status, starRow, gunRow, prompt, feed, hint, dash, heat, pages, big, fader, corner; Label street, district, promptKey, promptText, clockL, tempL, unitL, carL, gearL, gunName, gunMode, heatL, packL, bigL, bigSub, moneyDelta, wayL;
    NumberLabel money, mag, reserve, speed; CityMap radar; IconEl weather, damageIcon; readonly IconEl[] stars = new IconEl[5];
    PaintEl bars, gauge, aim; VisualElement gunPic, heatFill; Shade hurtEdge;
    float shownMoney = -1f, deltaT, gap = 20f, gapAlpha, hurtFlash, promptT; int delta; Human watched; string gunShown;
    readonly List<(Vector3 from, float t)> hurts = new List<(Vector3, float)>();

    public static Hud Create(Transform parent)
    {
        var go = new GameObject("Hud"); go.transform.SetParent(parent, false); I = go.AddComponent<Hud>();
        CityMap.Paint(); Ui.Create(go); I.Build(); FpsCounter.Create(parent, I.corner); GameSettings.Apply();
        if (!Hands) I.Show(Page.Title);   // (automated tests start straight in the city)
        return I;
    }

    void Build()
    {
        hud = Ui.Box(Ui.Root, "fill"); corner = Ui.Box(Ui.Root, "corner");
        hurtEdge = new Shade(Shade.From.Edges, Ui.A(Ui.Red, 0.55f), "fill"); hurtEdge.style.opacity = 0f; hud.Add(hurtEdge);
        aim = new PaintEl("fill", DrawAim); hud.Add(aim);

        radarBox = Ui.Box(hud, "radar-box"); feed = Ui.Box(radarBox, "feed");
        var where = Ui.Box(radarBox, "where"); street = Ui.Label(where, "", "street shadow"); var under = Ui.Box(where, "row"); district = Ui.Label(under, "", "district shadow"); wayL = Ui.Label(under, "", "way shadow");
        var frame = Ui.Box(radarBox, "radar-frame"); radar = new CityMap("radar") { pickingMode = PickingMode.Ignore }; frame.Add(radar);
        bars = new PaintEl("bars", DrawBars); radarBox.Add(bars);

        status = Ui.Box(hud, "status"); var purse = purseBox = Ui.Box(status, "purse"); var top = Ui.Box(purse, "row end"); weather = new IconEl(Ico.Sun, Ui.Text, "s26 mr8"); top.Add(weather); tempL = Ui.Label(top, "", "temp shadow"); clockL = Ui.Label(top, "", "clock shadow");
        money = new NumberLabel(Ui.Label(purse, "", "money shadow"), v => "$" + v.ToString("N0")); moneyDelta = Ui.Label(status, "", "money-delta shadow");
        starRow = Ui.Box(status, "row end stars"); for (int i = 0; i < 5; i++) { stars[i] = new IconEl(Ico.StarEmpty, Ui.A(Ui.Text, 0.4f), "s34 ml6"); starRow.Add(stars[i]); }
        gunRow = Ui.Box(status, "gun-row"); gunPic = Ui.Box(gunRow, "gun-pic"); var am = Ui.Box(gunRow, "row end base"); mag = new NumberLabel(Ui.Label(am, "", "mag shadow"), v => v < 0 ? "" : v.ToString()); reserve = new NumberLabel(Ui.Label(am, "", "reserve shadow"), v => v < 0 ? "" : v >= 10000 ? "/ " + (v - 10000) : "/ " + v);
        gunName = Ui.Label(gunRow, "", "gun-name shadow"); gunMode = Ui.Label(gunRow, "", "gun-mode shadow");
        BuildCarried(status, hud);
        heat = Ui.Box(gunRow, "heat"); heatL = Ui.Label(heat, "", "heat-text shadow"); heatFill = Ui.Box(Ui.Box(heat, "heat-track"), "heat-fill"); packL = Ui.Label(heat, "", "heat-text shadow");

        dash = Ui.Box(hud, "dash"); gauge = new PaintEl("fill", DrawGauge); dash.Add(gauge); var mid = Ui.Box(dash, "dash-mid"); speed = new NumberLabel(Ui.Label(mid, "", "speed shadow"), v => v.ToString()); unitL = Ui.Label(mid, "", "unit shadow"); gearL = Ui.Label(dash, "", "gear"); carL = Ui.Label(dash, "", "car-name shadow");
        damageIcon = new IconEl(Ico.Wrench, Ui.Amber, "damage"); dash.Add(damageIcon);

        var low = Ui.Box(hud, "low"); prompt = Ui.Box(low, "prompt"); talkSlot = Ui.Box(low, "talk-slot"); promptKey = Ui.Label(prompt, "", "keycap"); promptText = Ui.Label(prompt, "", "prompt-text"); Ui.Show(prompt, false);
        hint = Ui.Box(corner, "hint"); Ui.Show(hint, false); trip = new TripView(hud);
        BuildWheel(hud);
        big = Ui.Box(Ui.Root, "big"); bigL = Ui.Label(big, "", "big-text"); bigSub = Ui.Label(big, "", "big-sub"); Ui.Show(big, false);
        pages = Ui.Box(Ui.Root, "fill"); fader = Ui.Box(Ui.Root, "fill fader"); fader.style.opacity = 0f;
        BuildPages(pages); BuildDialogue(pages, hud); BuildArena(pages); BuildRush(hud); BuildFinder(hud); BuildReel(hud); BuildPhone(hud, status);
    }

    public static void ApplySettings()
    {
        if (I == null || I.radarBox == null) return;
        var s = new Scale(Vector3.one * GameSettings.UiScale); foreach (var e in new[] { I.radarBox, I.status, I.dash, I.phone }) if (e != null) e.style.scale = s;
        I.unitL.Set(GameSettings.SpeedUnit); I.speed.Refresh();
    }

    // ---------- pages, clock and mouse ----------
    static float clock = 1f; float homeT; int openedAt;   // openedAt: the key that opened a page must not turn its leaf in the same frame
    public void Show(Page p)
    {
        if (Arena.On && p == Page.Pause && !Arena.Settings) { aView = ArenaView.Paused; p = Page.Arena; } if (p != Page.Pause) Arena.Settings = false;
        if (p == Open) return;
        if (Game.Over && p != Page.None) return;   // Wasted and Busted run to their end first
        if (WheelOpen) CloseWheel(false); if (p != Page.None) Phone.Close();
        var was = Open; Open = p; openedAt = Time.frameCount; LeavePage(was); EnterPage(p);
        bool still = Still(p);
        AudioListener.pause = still; Ui.Show(hud, p == Page.None); Ui.Show(corner, p == Page.None);
        UnityEngine.Cursor.lockState = p == Page.None ? CursorLockMode.Locked : CursorLockMode.None; UnityEngine.Cursor.visible = p != Page.None;
        SetClock();
    }
    static bool Still(Page p) => p == Page.Arena || p == Page.Pause || p == Page.Guns || p == Page.List || p == Page.Form;   // the world waits
    void SetClock()
    {
        float want = Still(Open) ? 0f : Game.Over && !Game.WasBusted ? 0.35f : WheelOpen ? 0.2f : ArenaFilm.Slow;
        if (Mathf.Abs(want - clock) > 0.001f) { clock = want; Time.timeScale = want; }   // written only on a change, so tests may set their own speed
    }
    void OnApplicationFocus(bool on) { if (!on && Open == Page.None && !Hands) Show(Page.Pause); }   // switching to another program pauses the game
    static bool? hands; static bool Hands => hands ??= Application.isBatchMode || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-perfbench") >= 0;   // nobody sits at it: a test
    void OnDestroy() { AudioListener.pause = false; Time.timeScale = 1f; }

    // black for a moment, then the new place: used when the player wakes up somewhere else
    public static void Cut() { if (I == null) return; I.fader.RemoveFromClassList("fader-out"); I.fader.style.opacity = 1f; I.fader.schedule.Execute(() => { I.fader.AddToClassList("fader-out"); I.fader.style.opacity = 0f; }).ExecuteLater(250); }

    // a help box, once per session
    public static void Hint(string id, params string[] keysAndTexts)
    {
        if (I == null || !hinted.Add(id)) return;
        var h = I.hint; h.Clear(); for (int i = 0; i + 1 < keysAndTexts.Length; i += 2) Ui.Key(h, keysAndTexts[i], keysAndTexts[i + 1]);
        Ui.Show(h, true); int mine = ++I.hintNo; h.schedule.Execute(() => { if (I && I.hintNo == mine) Ui.Show(h, false); }).ExecuteLater(9000);   // (an older one going does not take the newer one with it)
    }
    int hintNo; public static string Hinted() => string.Join("\t", hinted); public static void SetHinted(string t) { foreach (var s in t.Split('\t')) if (s != "") hinted.Add(s); }

    VisualElement talkSlot;
    void Update()
    {
        var p = Player.I; var kb = Keyboard.current;
        if (kb != null) Keys(kb, p);
        if (WheelOpen && (p == null || Game.Over || p.car || p.body.Ragdolled)) CloseWheel(false);
        SetClock();
        if (p == null) return;
        if (Open == Page.None) using (Hitch.Span("hud")) Live(p);
        else TickPage(p);
        BigMessage();
    }

    void Keys(Keyboard kb, Player p)
    {
        bool esc = kb.escapeKey.wasPressedThisFrame;
        if (esc || kb.pKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame && !Arena.On)
        {
            if (Open == Page.Arena) { if (esc) ArenaBack(); }
            else if (Open == Page.Form) { if (esc && paper != null) { Ui.SndBack(); Answer(paper.escape); } }
            else if (Open == Page.None) { if (kb.mKey.wasPressedThisFrame) tab = MAP; Show(Page.Pause); if (Open == Page.Pause) Ui.SndOk(); }
            else if (Open != Page.Title && (esc || Open == Page.Pause)) { Ui.SndBack(); Show(Page.None); }
            else if (Open == Page.Title && esc && titleOptions) TitleOptions(false);
        }
        if (p == null || Game.Over) return;
        if (kb.iKey.wasPressedThisFrame && !Arena.On && Open != Page.Arena) { if (Open == Page.None) { tab = INVENTORY; Show(Page.Pause); Ui.SndOk(); } else if (Open == Page.Pause && !titleOptions) { if (tab == INVENTORY) { Ui.SndBack(); Show(Page.None); } else SetTab(INVENTORY); } return; }
        if (!Arena.On && Open == Page.None && kb.bKey.wasPressedThisFrame) p.gear.EatBest();
    }

    // ---------- the live display ----------
    void Live(Player p)
    {
        if (watched != p.body) { if (watched) watched.OnHurt -= Hurt; watched = p.body; watched.OnHurt += Hurt; }
        float now = Time.unscaledTime, dt = Time.unscaledDeltaTime; bool alive = !Game.Over;
        Ui.Show(radarBox, alive); Ui.Show(status, alive);
        Vector3 at = p.Where; Nav.Tick(at);

        // radar: the camera's heading is up; it shows more ground at speed
        var cam = p.cam; float want = (p.car ? 300f + Mathf.Abs(p.car.Kmh) * 1.1f : 210f) / GameSettings.MapZoom;
        radar.Center = new Vector2(at.x, at.z); radar.Yaw = GameSettings.RadarTurns && cam ? cam.transform.eulerAngles.y : 0f; radar.Scale = Mathf.Lerp(radar.Scale, 340f / want, 1f - Mathf.Exp(-dt * 3f));
        radar.Collect(p, false); radar.Refresh();
        if (now > homeT) { homeT = now + 0.3f; street.Set(Nav.Street(at)); district.Set(Nav.District(at)); wayL.Set(Nav.Target != null ? GameSettings.Distance(Nav.WayLength) : ""); bars.MarkDirtyRepaint(); }

        // time, weather, money
        int min = (int)(DayNight.Hours * 60f); if (min != clockAt) { clockAt = min; clockL.text = DayNight.Clock; } int deg = Mathf.RoundToInt(Atmosphere.AirTempC); if (deg != lastDeg) { lastDeg = deg; tempL.text = deg + "\u00b0"; }
        weather.Set(DayNight.Rain01 > 0.2f ? Ico.Rain : DayNight.Cloud > 0.62f ? Ico.Cloud : DayNight.Night01 > 0.6f ? Ico.Moon : Ico.Sun, Ui.Text);
        if (shownMoney < 0f) { shownMoney = p.Money; lastMoney = p.Money; }
        if (p.Money != lastMoney) { delta = (deltaT > now ? delta : 0) + p.Money - lastMoney; if (p.Money > lastMoney) Stats.Earned += p.Money - lastMoney; lastMoney = p.Money; deltaT = now + 2.5f; moneyDelta.text = (delta < 0 ? "-$" : "+$") + Mathf.Abs(delta).ToString("N0"); moneyDelta.style.color = delta < 0 ? Ui.Red : Ui.Green; }
        shownMoney = Mathf.MoveTowards(shownMoney, p.Money, Mathf.Max(60f, Mathf.Abs(p.Money - shownMoney) * 6f) * dt); money.Set(Mathf.RoundToInt(shownMoney)); moneyDelta.style.opacity = Mathf.Clamp01((deltaT - now) * 2f);

        // wanted stars: they blink while the police have lost sight, faster as the search runs out
        bool blink = Crime.Stars > 0 && !Crime.Seen && Mathf.Repeat(now, Mathf.Lerp(0.35f, 0.9f, Crime.SearchLeft01)) < Mathf.Lerp(0.17f, 0.45f, Crime.SearchLeft01);
        Ui.Show(starRow, Crime.Stars > 0); for (int i = 0; i < 5; i++) { bool on = i < Crime.Stars; stars[i].Set(on ? Ico.Star : Ico.StarEmpty, on ? (blink ? Ui.A(Ui.Text, 0.35f) : Ui.Amber) : Ui.A(Ui.Text, 0.4f)); }

        trip.Tick(alive, now); Gun(p); Carried(p, now); Bars(p, now); Dash(p); Prompt(p, now); Feed(); Instruments(dt);
        hurtFlash = Mathf.MoveTowards(hurtFlash, 0f, dt * 1.6f); float low = p.body.Health < 35f && alive ? (1f - p.body.Health / 35f) * (0.55f + 0.25f * Mathf.Sin(now * 5f)) : 0f; if (Arena.On && ArenaFilm.On) hurtFlash = low = 0f; float edge = Mathf.Clamp01(Mathf.Max(hurtFlash, low)); if (Mathf.Abs(edge - lastEdge) > 0.01f || edge == 0f && lastEdge != 0f) { lastEdge = edge; hurtEdge.style.opacity = edge; }
        Aim(p, now, dt); Ui.Show(aim, !ArenaFilm.On); ArenaLive(p);
        if (WheelOpen) TickWheel(p); TickTalk(p, Keyboard.current);
        if (p.car && !p.car.Rider && p.car != LastCar) LastCar = p.car;   // (not the taxi he was only a passenger in)
    }
    TripView trip; static int clockAt = -1; int lastMoney, lastDeg = -999; float lastEdge, lastHealth, lastStam;

    void Hurt(Human who, float dmg, Human by)
    {
        hurtFlash = Mathf.Clamp01(hurtFlash + 0.25f + dmg / 60f); bars.MarkDirtyRepaint();
        if (by != null && by != who) { hurts.RemoveAll(h => (h.from - by.transform.position).sqrMagnitude < 4f); hurts.Add((by.transform.position, Time.unscaledTime)); if (hurts.Count > 6) hurts.RemoveAt(0); }
    }

    void Gun(Player p)
    {
        var s = p.arms.Cur; bool show = s != null && p.car == null && !Cycle.Mine; Ui.Show(gunRow, show); if (!show) return;
        if (gunShown != s.d.name) { gunShown = s.d.name; gunName.text = s.d.name; SetGunPic(gunPic, s.d); Ui.Show(gunPic, !s.d.melee && !Arena.On); Ui.Show(gunPic.parent.ElementAt(1), !s.d.melee); }
        bool gun = !s.d.melee, reloading = p.arms.Reloading; string mode = gun ? s.Mode : ""; bool hot = false;
        void Warm(float barrelC, float moa, float heat01, bool packOn, float packLeft, int packs)
        {
            int c = Mathf.RoundToInt(barrelC); if (c != heatC) { heatC = c; heatL.text = "Barrel " + c + " \u00b0C" + (moa >= 0.3f ? ", group +" + moa.ToString("0.0") + " MOA" : ""); heatFill.style.width = Length.Percent(Mathf.Clamp01(barrelC / 800f) * 100f); heatFill.style.backgroundColor = Color.Lerp(Ui.Amber, Ui.Red, heat01); }
            int pk = packOn ? Mathf.RoundToInt(packLeft * 100f) : -1 - packs; if (pk != packShown) { packShown = pk; packL.text = Arena.On ? "" : packOn ? "Ice pack " + pk + "% left, C to remove" : packs > 0 ? "C: ice pack (" + packs + " left)" : ""; }
        }
        if (p.ArtistOn && p.fp && p.fp.Artist)
        {
            var i = p.fp.Artist.Info(); reloading |= i.reloading; mode = i.mode == "AUTO" ? "Automatic" : i.mode == "SEMI" ? "Semi-automatic" : i.mode == "SINGLE" ? "Single shot" : ""; hot = i.showHeat && i.barrelC > 45f || i.packOn; if (hot) Warm(i.barrelC, i.groupMoa, i.heat01, i.packOn, i.packLeft01, i.packs);
        }
        else if (gun && s.Barrel is BarrelThermal t)
        {   // every gun has a barrel that gets hot, and an ice pack helps it
            float c = (float)t.T; hot = c > 45f || t.PackOn; if (hot) Warm(c, (float)(BarrelThermal.Rise(t.T, Atmosphere.AirTempC) * BarrelThermal.GrowthMoaPerK), Mathf.Clamp01(c / 500f), t.PackOn, Mathf.Clamp01((float)t.PackLeft), t.PackStock);
        }
        Ui.Show(heat, hot); mag.Set(s.tube ? s.tubeFull ? 1 : 0 : gun ? s.inMag : -1); reserve.Set(s.tube ? s.rounds40 : gun ? Arena.On && s.reserve >= 900 ? 10000 + s.d.mag : s.reserve : -1);   /* in a match the spare rounds never end: what a full magazine holds is shown instead */
        if (s.tube && tubeAt != s.range) { tubeAt = s.range; tubeText = "Launcher, " + s.range + " m"; } gunMode.Set(s.tube ? p.body.TubeT >= 0f ? "Loading" : tubeText : !gun ? "" : reloading ? "Reloading" : s.inMag == 0 && s.reserve == 0 ? "Empty" : mode); gunRow.EnableInClassList("empty", gun && s.inMag <= Mathf.Max(1, s.d.mag / 5));
    }
    int tubeAt = -1; string tubeText = ""; int heatC = -999, packShown = -999;
    public static void SetGunPic(VisualElement e, GunDef d) { var t = d.melee ? null : Resources.Load<Texture2D>("UI/Guns/" + d.model); e.style.backgroundImage = t ? new StyleBackground(t) : new StyleBackground(StyleKeyword.None); }

    void Dash(Player p)
    {
        Ui.Show(dash, p.car != null && !Game.Over); var v = p.car; if (v == null) return;
        speed.Set(Mathf.RoundToInt(GameSettings.Speed(Mathf.Abs(v.Kmh)))); gearL.Set(v.gear < 0 ? "R" : Mathf.Abs(v.Kmh) < 1f && v.throttle < 0.1f ? "N" : v.S.ev ? "D" : Gears[Mathf.Clamp(v.gear, 0, 9)]);
        carL.Set(v.Title); damageIcon.Set(v.Health < 600f ? Ico.Wrench : Ico.None, v.Health < 300f ? Ui.Red : Ui.Amber);
        rpm01 = Mathf.Lerp(rpm01, Mathf.Clamp01(v.rpm / v.S.redline), 1f - Mathf.Exp(-Time.unscaledDeltaTime * 18f)); gauge.MarkDirtyRepaint();
    }
    static readonly string[] Gears = { "N", "1", "2", "3", "4", "5", "6", "7", "8", "9" }; float rpm01;
    void DrawGauge(Painter2D p, Rect r)
    {
        var c = new Vector2(r.width * 0.5f, r.height * 0.5f); float R = r.width * 0.5f - 12f; const float A0 = 140f, A1 = 400f, RED = 0.88f; float mid = Mathf.Lerp(A0, A1, RED), a = Mathf.Lerp(A0, A1, rpm01);
        p.fillColor = Ui.A(Ui.Ink, 0.45f); Draw.Dot(p, c, R + 10f); p.Fill(); p.lineCap = LineCap.Butt; p.lineWidth = 9f;
        p.strokeColor = Ui.A(Ui.Text, 0.16f); Draw.ArcLine(p, c, R, A0, mid - 1f); p.strokeColor = Ui.A(Ui.Red, 0.45f); Draw.ArcLine(p, c, R, mid + 1f, A1);
        p.strokeColor = Ui.Text; Draw.ArcLine(p, c, R, A0, Mathf.Min(a, mid - 1f)); if (a > mid) { p.strokeColor = Ui.Red; Draw.ArcLine(p, c, R, mid + 1f, a); }
        p.strokeColor = Ui.Amber; p.lineWidth = 4f; float q = a * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(q), Mathf.Sin(q)); p.BeginPath(); p.MoveTo(c + d * (R - 16f)); p.LineTo(c + d * (R + 8f)); p.Stroke();
    }

    void Prompt(Player p, float now)
    {
        if (now < promptT) return; promptT = now + 0.12f;
        string key = null, what = null;
        if (p.car == null && !Game.Over && !p.Entering && !Cycle.Mine)
        {
            if (Interact.Look(p) is Interact.Spot spot) { key = "E"; what = spot.text(); }
            else
            {
                float best = 9f; Vehicle v = null; foreach (var o in Vehicle.All) if (o && !Rides.In && !o.Wrecked && !(o.tank && o.driver)) { float d = (o.DoorPoint - p.transform.position).sqrMagnitude; if (d < best) { best = d; v = o; } }
                if (v) { key = "F"; what = (v.driver ? "Take the " : "Get in the ") + v.Title; }
            }
        }
        else if (p.car != null && !Game.Over && Interact.Look(p) is Interact.Spot by) { key = "E"; what = by.text(); }
        if (Asking || Fading || RushGame.On) key = null;
        Ui.Show(prompt, key != null); if (key != null) { promptKey.Set(key); promptText.Set(what); }
    }

    void Feed()
    {
        while (queue.Count > 0)
        {
            var (s, k) = queue.Dequeue(); while (feed.childCount > 3) feed.RemoveAt(0);
            var e = Ui.Box(feed, "note note-in"); var c = k == Note.Police ? Ui.Blue : k == Note.Good || k == Note.Money ? Ui.Green : k == Note.Bad ? Ui.Red : Ui.Amber;
            e.Add(new IconEl(k == Note.Police ? Ico.Siren : k == Note.Money ? Ico.Cash : k == Note.Good ? Ico.Check : Ico.Info, c, "s22 mr10")); Ui.Label(e, s, "note-text"); e.style.borderLeftColor = c;
            e.schedule.Execute(() => e.RemoveFromClassList("note-in")).ExecuteLater(20); e.schedule.Execute(() => e.AddToClassList("note-in")).ExecuteLater(5200); e.schedule.Execute(() => e.RemoveFromHierarchy()).ExecuteLater(5600);
        }
    }

    // ---------- crosshair, hit marks, where shots came from ----------
    float aimSum;
    void Aim(Player p, float now, float dt)
    {
        var d = p.arms.Cur?.d; float a = 0f, g = 6f;
        if (d != null && p.car == null && !Cycle.Mine && !Game.Over && GameSettings.Crosshair && !WheelOpen)
        {
            if (Arena.On) { if (Arena.Live && !p.body.Dead) { g = d.melee ? 0f : Mathf.Clamp((p.Spread(d) + d.spreadRad) * 540f / Mathf.Tan(p.cam.fieldOfView * 0.5f * Mathf.Deg2Rad), 4f, 110f); a = (p.ArtistOn && p.fp ? p.fp.AimAmount : BodyView.Ads) > 0.45f ? 0f : p.body.EyesRun ? 0f : 1f; } }
            else if (p.ArtistOn && p.fp && p.fp.Artist) { var i = p.fp.Artist.Info(); a = i.melee ? 0.5f : i.crossAlpha; g = i.crossGapPx * 1080f / Mathf.Max(1f, UnityEngine.Screen.height); }
            else
            {   // the gap in pixels that the real spread covers at the screen's focal length
                float spread = d.melee ? 0f : p.Spread(d) + d.spreadRad;
                g = d.melee ? 0f : Mathf.Clamp(spread * 540f / Mathf.Tan(p.cam.fieldOfView * 0.5f * Mathf.Deg2Rad), 3f, 90f); a = BodyView.Ads > 0.6f ? 0f : p.Aiming ? 0.95f : 0.55f;   // over the sights the sights are enough

            }
        }
        gap = Mathf.Lerp(gap, g, 1f - Mathf.Exp(-dt * 16f)); gapAlpha = Mathf.MoveTowards(gapAlpha, a, dt * 8f);
        for (int i = hurts.Count - 1; i >= 0; i--) if (now - hurts[i].t > 1.6f) hurts.RemoveAt(i);
        float sum = gap + gapAlpha * 100f + (now - hitT < 0.35f ? now : 0f) + (hurts.Count > 0 ? now : 0f); if (Mathf.Abs(sum - aimSum) > 0.05f) { aimSum = sum; aim.MarkDirtyRepaint(); }
    }
    void DrawAim(Painter2D p, Rect r)
    {
        var c = r.center; float now = Time.unscaledTime; var pl = Player.I; if (pl == null) return; p.lineCap = LineCap.Butt;
        if (gapAlpha > 0.02f && Arena.On)
            for (int pass = 0; pass < 2; pass++)   // four bright bars with a dark edge, and nothing in the middle that could hide a target
            {
                p.strokeColor = pass == 0 ? new Color(0f, 0f, 0f, gapAlpha * 0.6f) : new Color(0.35f, 1f, 0.35f, gapAlpha); p.lineWidth = pass == 0 ? 5f : 3f; float o = pass == 0 ? 1f : 0f; if (gap < 1f) { p.fillColor = p.strokeColor; Draw.Dot(p, c, 2f + o); p.Fill(); continue; }
                for (int i = 0; i < 4; i++) { var d = i == 0 ? Vector2.up : i == 1 ? Vector2.down : i == 2 ? Vector2.left : Vector2.right; p.BeginPath(); p.MoveTo(c + d * (gap - o)); p.LineTo(c + d * (gap + 10f + o)); p.Stroke(); }
            }
        else if (gapAlpha > 0.02f)
            for (int pass = 0; pass < 2; pass++)
            {
                p.strokeColor = pass == 0 ? Ui.A(Ui.Ink, gapAlpha * 0.55f) : Ui.A(Ui.Text, gapAlpha); p.lineWidth = pass == 0 ? 4.5f : 2f; float o = pass == 0 ? 1.2f : 0f;
                p.fillColor = p.strokeColor; Draw.Dot(p, c, pass == 0 ? 2.8f : 1.6f); p.Fill(); if (gap < 1f) continue;
                for (int i = 0; i < 4; i++) { var d = i == 0 ? Vector2.up : i == 1 ? Vector2.down : i == 2 ? Vector2.left : Vector2.right; p.BeginPath(); p.MoveTo(c + d * (gap - o)); p.LineTo(c + d * (gap + 10f + o)); p.Stroke(); }
            }
        float hk = 1f - (now - hitT) / 0.35f;
        if (hk > 0f && hk <= 1f) { p.strokeColor = Ui.A(Arena.On ? hitKill ? Ui.Red : hitHead ? Ui.Amber : Ui.Text : hitHead ? Ui.Red : Ui.Text, hk); p.lineWidth = hitKill ? 4.5f : 3f; float a0 = (hitKill ? 12f : 9f) + (1f - hk) * 5f; for (int i = 0; i < 4; i++) { var d = new Vector2((i & 1) == 0 ? 0.707f : -0.707f, i < 2 ? 0.707f : -0.707f); p.BeginPath(); p.MoveTo(c + d * a0); p.LineTo(c + d * (a0 + 12f)); p.Stroke(); } }
        foreach (var h in hurts)
        {
            Vector3 to = h.from - pl.transform.position; float ang = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - (pl.cam ? pl.cam.transform.eulerAngles.y : 0f) - 90f, k = Mathf.Clamp01(1f - (now - h.t) / 1.6f);
            p.strokeColor = Ui.A(Ui.Red, k * 0.9f); p.lineWidth = 10f; Draw.ArcLine(p, c, 190f, ang - 16f, ang + 16f);
        }
    }

    void BigMessage()
    {
        bool on = Game.Over && Open == Page.None; Ui.Show(big, on); if (!on) { big.RemoveFromClassList("big-on"); return; }
        bool dead = !Game.WasBusted; bigL.Set(dead ? "WASTED" : "BUSTED"); bigSub.Set(dead ? "An ambulance is on its way" : "You are under arrest"); bigL.EnableInClassList("red", dead);
        if (Time.unscaledTime - Game.OverAt > 0.5f) big.AddToClassList("big-on");
    }
}
