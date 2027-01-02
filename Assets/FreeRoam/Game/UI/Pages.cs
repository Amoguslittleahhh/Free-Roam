using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

// The full-screen pages: title, and the pause menu with map, inventory, weapons, record, settings and controls.
public partial class Hud
{
    static readonly string[] tabNames = { "Map", "Inventory", "Weapons", "Record", "Settings", "Controls" }; const int MAP = 0, INVENTORY = 1, WEAPONS = 2, RECORD = 3, SETTINGS = 4, CONTROLS = 5, TABS = 6;
    VisualElement title, pause, body, tabRow, loadFill, loadRow; readonly Button[] tabs = new Button[TABS]; Button playBtn, quitBtn; VisualElement askNew; Label pageClock, pageMoney, loadL; VisualElement footer;
    int tab; bool titleOptions, quitAsked;
    CityMap map; Label mapPlace, mapDest; readonly List<Label> roadNames = new List<Label>(), areaNames = new List<Label>(); Button clearBtn; Vector2 dragAt, downAt; bool dragging;

    void BuildPages(VisualElement parent)
    {
        BuildTitle(parent); BuildPause(parent); BuildShops(parent);
        foreach (var e in new[] { title, pause, shopPage }) Ui.Show(e, false);
    }

    void EnterPage(Page p)
    {
        Ui.Show(title, p == Page.Title); Ui.Show(pause, p == Page.Pause); Ui.Show(shopPage, p == Page.Guns); Ui.Show(listPage, p == Page.List); Ui.Show(form, p == Page.Form); Ui.Show(aPage, p == Page.Arena); if (p == Page.Arena) ArenaFill();
        if (p == Page.Title) { titleOptions = false; Ui.Show(askNew, false); playBtn.Focus(); titleT = 0f; }
        if (p == Page.Pause) { OpenPause(Arena.On); }
        if (p == Page.Guns) OpenShop();
    }
    void LeavePage(Page p) { if (p == Page.List) LeaveList(); if (p == Page.Form && paper != null) { var q = paper; paper = null; q.picks[q.escape].pick?.Invoke(); } Ui.Root.panel?.focusController?.focusedElement?.Blur(); if (stage) stage.gameObject.SetActive(false); if (p == Page.Pause || p == Page.Title) GameSettings.Save(); if (p == Page.List || p == Page.Guns || p == Page.Form) SaveGame.Soon(); quitAsked = false; }

    void TickPage(Player p)
    {
        if (Open == Page.Title)
        {
            float k = Warmup.Progress; Ui.Show(loadRow, k < 1f); if (k < 1f) { loadFill.style.width = Length.Percent(k * 100f); loadL.Set("Preparing the city  " + Mathf.RoundToInt(k * 100f) + "%"); }
        }
        bool inPause = Open == Page.Pause || titleOptions;
        if (Time.frameCount == openedAt) { }
        else if (inPause)
        {
            var kb = Keyboard.current; int lo = titleOptions || Arena.On ? SETTINGS : 0;
            if (kb != null && kb.eKey.wasPressedThisFrame) SetTab(tab >= TABS - 1 ? lo : tab + 1); else if (kb != null && kb.qKey.wasPressedThisFrame) SetTab(tab <= lo ? TABS - 1 : tab - 1);
            if (tab == MAP) TickMap(p);
        }
        else if (Keyboard.current is Keyboard k2 && (k2.eKey.wasPressedThisFrame || k2.qKey.wasPressedThisFrame))
        {   // the shelves of a shop
            int d = k2.eKey.wasPressedThisFrame ? 1 : -1;
            if (Open == Page.Guns && shopNames != null && shopNames.Length > 1) { shopTab = (shopTab + d + shopNames.Length) % shopNames.Length; shelf = 0; Ui.SndMove(); OpenShop(); }
            else if (Open == Page.List && listNames != null) { Ui.SndMove(); listPick((listTab + d + listNames.Length) % listNames.Length); }
        }
        pageClock.Set(DayNight.Clock); pageMoney.Set(titleOptions ? "" : "$" + p.Money.ToString("N0"));
        if (stage && stage.gameObject.activeSelf) stage.Turn(Time.unscaledDeltaTime);
    }

    // ---------- title ----------
    void BuildTitle(VisualElement parent)
    {
        title = Ui.Box(parent, "fill title"); title.Add(new Shade(Shade.From.Left, Ui.A(Ui.Ink, 0.86f), "title-shade")); title.Add(new Shade(Shade.From.Bottom, Ui.A(Ui.Ink, 0.6f), "title-floor"));
        var col = Ui.Box(title, "title-col"); Ui.Label(col, "Free Roam", "title-name"); col.Add(Lane("title-lane"));
        bool saved = SaveGame.Exists; playBtn = Ui.Button(col, saved ? "Continue" : "New game", "title-btn title-play", saved ? Continue : NewGame);
        if (saved)
        {   // starting over is asked twice: the old game goes with it
            Ui.Label(col, SaveGame.Line, "title-save wrap"); Ui.Button(col, "New game", "title-btn", () => Ui.Show(askNew, askNew.style.display == DisplayStyle.None)); askNew = Ui.Box(col, "title-ask"); Ui.Label(askNew, "Start over? The game you have saved is replaced.", "wrap mb8"); var yn = Ui.Box(askNew, "row"); Ui.Button(yn, "Start over", "danger mr10", NewGame); Ui.Button(yn, "Keep it", "", () => { Ui.Show(askNew, false); playBtn.Focus(); });
        }
        else askNew = Ui.Box(col, "title-ask"); Ui.Show(askNew, false);
        Ui.Button(col, "Shooting match", "title-btn", () => ArenaOpen(ArenaView.Setup)); Ui.Button(col, "Settings", "title-btn", () => { tab = SETTINGS; TitleOptions(true); }); Ui.Button(col, "Controls", "title-btn", () => { tab = CONTROLS; TitleOptions(true); }); Ui.Button(col, "Quit", "title-btn", Quit);
        loadRow = Ui.Box(title, "load-row"); loadL = Ui.Label(loadRow, "", "load-text"); loadFill = Ui.Box(Ui.Box(loadRow, "load-track"), "load-fill");
    }
    void NewGame() { SaveGame.Begin(); Homes.Give(); Tutorial.Begin(); Cut(); Show(Page.None); Toast("Welcome to " + Nav.District(Player.I.transform.position), Note.Info); }
    void Continue() { if (!SaveGame.Read()) { NewGame(); return; } shownMoney = -1f; Cut(); Show(Page.None); Toast("Welcome back. " + Days.Name(Days.Day) + ", " + DayNight.Clock, Note.Info); }
    static VisualElement Lane(string cls) => new PaintEl("lane " + cls, (p, r) => { p.fillColor = Ui.Amber; for (float x = 0f; x + 44f <= r.width; x += 74f) { Draw.Rect(p, x, 0f, 44f, r.height); p.Fill(); } });   // road lane marking: the dashes and gaps in proportion
    void TitleOptions(bool on) { titleOptions = on; Ui.Show(title, !on); Ui.Show(pause, on); if (on) OpenPause(true); else { GameSettings.Save(); playBtn.Focus(); } }
    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // slow camera shots of the living city behind the title
    float titleT; int shotShown = -1;
    public static bool TitleCamera(Camera cam)
    {
        if (I == null || Open != Page.Title) return false;
        const float LEN = 14f; I.titleT += Time.unscaledDeltaTime; int n = (int)(I.titleT / LEN) % 3; float t = I.titleT / LEN % 1f;
        if (n != I.shotShown) { if (I.shotShown >= 0) Cut(); I.shotShown = n; }
        Vector3 at, look; float fov; var home = Player.I.transform;
        if (n == 0) { float a = (205f + 26f * t) * Mathf.Deg2Rad; look = new Vector3(0f, 40f, 0f); at = new Vector3(Mathf.Cos(a) * 330f, 165f - 20f * t, Mathf.Sin(a) * 330f); fov = 42f; }
        else if (n == 1) { float x = City.Road(City.N / 2); at = new Vector3(x, 2.4f, -150f + 26f * t); look = at + new Vector3(0f, 0.9f, 20f); fov = 34f; }
        else { at = home.position + home.rotation * new Vector3(Mathf.Lerp(1.9f, 0.9f, t), 1.25f, 3.1f); look = home.position + home.rotation * new Vector3(0.9f, 1.25f, 0f); fov = 38f; }
        cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at)); cam.fieldOfView = fov; return true;
    }

    // ---------- pause ----------
    void BuildPause(VisualElement parent)
    {
        pause = Ui.Box(parent, "fill page"); pause.pickingMode = PickingMode.Position;
        var head = Ui.Box(pause, "page-head"); tabRow = Ui.Box(head, "row"); Ui.Label(tabRow, "Q", "keycap");
        for (int i = 0; i < TABS; i++) { int k = i; tabs[i] = Ui.Button(tabRow, tabNames[i], "tab", () => SetTab(k)); }
        Ui.Label(tabRow, "E", "keycap"); var right = Ui.Box(head, "row"); pageMoney = Ui.Label(right, "", "page-money"); pageClock = Ui.Label(right, "", "page-clock");
        pause.Add(Lane("page-lane")); body = Ui.Box(pause, "page-body"); footer = Ui.Box(pause, "page-foot");
    }
    void OpenPause(bool fromTitle)
    {
        for (int i = 0; i < SETTINGS; i++) Ui.Show(tabs[i], !fromTitle); if (fromTitle && tab < SETTINGS) tab = SETTINGS;
        footer.Clear(); var keys = Ui.Box(footer, "row"); if (fromTitle) Ui.Key(keys, "Esc", "Back"); else { Ui.Key(keys, "Esc", "Resume"); Ui.Key(keys, "Q", ""); Ui.Key(keys, "E", "Change page"); }
        var act = Ui.Box(footer, "row"); if (fromTitle) Ui.Button(act, "Back", "main", () => { if (Arena.On) ArenaOpen(ArenaView.Paused); else TitleOptions(false); }); else { quitBtn = Ui.Button(act, SaveGame.Allowed ? "Save and quit" : "Quit", "quiet", () => { if (quitAsked || Crime.Stars == 0) Quit(); else { quitAsked = true; quitBtn.text = "Quit with the police after you? The court will write"; quitBtn.AddToClassList("danger"); } }); quitAsked = false; Ui.Button(act, "Shooting match", "quiet", () => { string no = Arena.Hindrance(); if (no != null) { Ui.SndDeny(); Toast(no, Note.Bad); } else ArenaOpen(ArenaView.Setup); }); Ui.Button(act, "Resume", "main", () => Show(Page.None)); }
        SetTab(tab);
    }
    void SetTab(int i)
    {
        tab = i; body.Clear(); if (stage) stage.gameObject.SetActive(false);
        for (int k = 0; k < TABS; k++) tabs[k].EnableInClassList("tab-on", k == i);
        switch (i) { case MAP: BuildMap(); break; case INVENTORY: BuildInventory(); break; case WEAPONS: shelf = Mathf.Max(0, Player.I.arms.slots.FindAll(s => !s.d.melee).FindIndex(s => s == Player.I.arms.Cur)); BuildShelf(body, OwnGuns(), "You carry no weapons. Dealers do not advertise: ask around."); break; case RECORD: BuildRecord(); break; case SETTINGS: BuildSettings(); break; case CONTROLS: BuildControls(); break; }
    }

    // ---------- map ----------
    void BuildMap()
    {
        var p = Player.I; Vector3 at = p.Where;
        var wrap = Ui.Box(body, "map-wrap"); map = new CityMap("map") { Vector = true, Center = new Vector2(at.x, at.z), Scale = 2.3f, Rim = 24f }; map.pickingMode = PickingMode.Position; wrap.Add(map);
        roadNames.Clear(); areaNames.Clear(); for (int i = 0; i < 2 * Nav.ROADS; i++) { var l = Ui.Label(map, Nav.Road(i % Nav.ROADS, i < Nav.ROADS), "road-name"); if (i < Nav.ROADS) l.AddToClassList("road-ns"); roadNames.Add(l); }
        foreach (var a in City.Areas) areaNames.Add(Ui.Label(map, a.name, "area-name")); stopNames.Clear(); foreach (var st in Metro.Stations) stopNames.Add(Ui.Label(map, st.name, "stop-name"));
        var side = Ui.Box(body, "map-side"); mapPlace = Ui.Label(side, Nav.Street(at), "h2"); Ui.Label(side, Nav.District(at), "dim mb24");
        Ui.Label(side, "Destination", "h3"); mapDest = Ui.Label(side, "", "dim mb8 wrap"); clearBtn = Ui.Button(side, "Clear destination", "wide", () => Nav.Set(null));
        travel = Ui.Label(side, "", "travel wrap"); travelFor = null;
        // the lines: all of them, or one by itself
        var lines = Ui.Box(side, "line-row"); void Chip(string code, Color c, Transit.Line l, bool all) { Button q = null; q = Ui.Button(lines, code, "line-chip", () => { if (all) { CityMap.Buses = CityMap.Only != null || !CityMap.Buses; CityMap.Only = null; } else CityMap.Only = CityMap.Only == l ? null : l; foreach (var o in lineChips) o.Item1.EnableInClassList("line-on", o.Item2 == null ? CityMap.Buses && CityMap.Only == null : CityMap.Only == o.Item2); }); q.style.backgroundColor = c; q.style.color = Ui.On(c); lineChips.Add((q, l)); q.EnableInClassList("line-on", all ? CityMap.Buses && CityMap.Only == null : CityMap.Only == l); }
        lineChips.Clear(); Chip("All", new Color(0.24f, 0.30f, 0.33f), null, true); foreach (var l in Transit.Lines) Chip(l.code, l.color, l, false);
        Ui.Label(side, "Nearest places", "h3 mt16"); var near = new ScrollView(ScrollViewMode.Vertical); near.AddToClassList("near"); near.horizontalScrollerVisibility = ScrollerVisibility.Hidden; side.Add(near); if (Homes.Mine.Real) Place(near, "Your home", Homes.Mine.place.door, Ico.Home, Ui.Green);
        foreach (var k in new[] { PlaceKind.Hawker, PlaceKind.Convenience, PlaceKind.Hospital, PlaceKind.Clothes, PlaceKind.Outfitter, PlaceKind.Mall, PlaceKind.Bank, PlaceKind.Workshop, PlaceKind.Petrol, PlaceKind.Hotel, PlaceKind.Station, PlaceKind.Police, PlaceKind.GunDealer }) { var q = Places.Nearest(k, at, true); if (q == null && (k == PlaceKind.Hospital || k == PlaceKind.Police) && Places.Nearest(k, at) == null) q = Care.Nearest(k, at); if (q == null) continue; var (ic, col, n) = Sign(k); Place(near, n, q.door, ic, col); }
        side = near; if (LastCar && !LastCar.Wrecked && LastCar != p.car) Place(side, "Your last car", LastCar.transform.position, Ico.Car, Ui.Text);
        side = near.parent; Ui.Label(side, "Click the map to set a destination. Drag to move, scroll to zoom.", "dim wrap small");
        map.RegisterCallback<PointerDownEvent>(e => { downAt = dragAt = e.localPosition; dragging = true; map.CapturePointer(e.pointerId); });
        map.RegisterCallback<PointerMoveEvent>(e => { if (!dragging) return; Vector2 q = e.localPosition, d = q - dragAt; dragAt = q; map.Center += new Vector2(-d.x, d.y) / map.Scale; });
        map.RegisterCallback<PointerUpEvent>(e => { if (!dragging) return; dragging = false; map.ReleasePointer(e.pointerId); if (((Vector2)e.localPosition - downAt).magnitude > 6f) return; if (e.button == 1) { Nav.Set(null); Ui.SndBack(); return; } var w = map.ToWorld(e.localPosition); float E = City.HALF + 5f; Go(new Vector3(Mathf.Clamp(w.x, -E, E), 0f, Mathf.Clamp(w.y, -E, E))); });
        map.RegisterCallback<WheelEvent>(e => { var before = map.ToWorld(e.localMousePosition); map.Scale = Mathf.Clamp(map.Scale * Mathf.Exp(-e.delta.y * 0.06f), 0.85f, 7f); map.Redraw(); map.Center += before - map.ToWorld(e.localMousePosition); e.StopPropagation(); });
    }
    Label travel; Vector3? travelFor; readonly List<(Button, Transit.Line)> lineChips = new List<(Button, Transit.Line)>(); readonly List<Label> stopNames = new List<Label>();
    void Go(Vector3 at) { Nav.Set(at); Nav.Tick(Player.I.car ? Player.I.car.transform.position : Player.I.transform.position); Ui.SndOk(); }
    void Place(VisualElement side, string name, Vector3 at, Ico icon, Color c)
    {
        var b = Ui.Button(side, "", "place", () => { map.Center = new Vector2(at.x, at.z); Go(at); }); b.Add(new IconEl(icon, c, "s22 mr10")); Ui.Label(b, name, "place-name"); var p = Player.I; Ui.Label(b, GameSettings.Distance(Vector3.Distance(at, p.transform.position)), "dim");
    }
    void TickMap(Player p)
    {
        float lim = City.HALF; map.Center = new Vector2(Mathf.Clamp(map.Center.x, -lim, lim), Mathf.Clamp(map.Center.y, -lim, lim)); map.Collect(p, true); map.Redraw(); var r = map.contentRect; if (r.width < 2f) return;
        for (int i = 0; i < roadNames.Count; i++)
        {
            bool nsR = i < Nav.ROADS; float at = City.Road(i % Nav.ROADS), stagger = (i % 3 - 1) * 0.26f; var l = roadNames[i]; bool on = map.Scale > 1.25f;
            var q = nsR ? new Vector2(map.ToPanel(at, 0f).x, r.height * (0.5f + stagger)) : new Vector2(r.width * (0.5f + stagger + 0.09f), map.ToPanel(0f, at).y);
            on &= q.x > 10f && q.y > 10f && q.x < r.width - 10f && q.y < r.height - 10f; Ui.Show(l, on); if (on) l.style.translate = new Translate(q.x - 90f, q.y - 12f);
        }
        if (travelFor != Nav.Target) { travelFor = Nav.Target; travel.Set(Nav.Target == null ? "" : Transit.Say(Transit.Plan(p.Where, Nav.Target.Value))); Ui.Show(travel, Nav.Target != null); }
        for (int i = 0; i < stopNames.Count && i < Metro.Stations.Count; i++) { var q = map.ToPanel(Metro.Stations[i].at.x, Metro.Stations[i].at.z); bool on = q.x > 20f && q.y > 10f && q.x < r.width - 20f && q.y < r.height - 20f; Ui.Show(stopNames[i], on); if (on) stopNames[i].style.translate = new Translate(q.x - 80f, q.y + 14f); }
        for (int i = 0; i < areaNames.Count; i++) { var a = City.Areas[i].Centre; var q = map.ToPanel(a.x, a.z); var l = areaNames[i]; l.style.translate = new Translate(q.x - 150f, q.y - 20f); l.style.opacity = Mathf.Clamp01((2.1f - map.Scale) * 2.5f); }
        mapDest.Set(Nav.Target != null ? Nav.Street(Nav.Target.Value) + ", " + Nav.District(Nav.Target.Value) + "\n" + GameSettings.Distance(Nav.WayLength) + " by road" : "None set"); clearBtn.SetEnabled(Nav.Target != null);
    }

    // ---------- record ----------
    void BuildRecord()
    {
        var p = Player.I; var cols = Ui.Box(body, "cols");
        VisualElement Col(string h) { var c = Ui.Box(cols, "col card"); Ui.Label(c, h, "h2 mb16"); return c; }
        void Row(VisualElement c, string k, string v) { var r = Ui.Box(c, "stat"); Ui.Label(r, k, "stat-k"); Ui.Label(r, v, "stat-v"); }
        var a = Col("Getting around"); var t = TimeSpan.FromSeconds(Stats.PlaySeconds); Row(a, "Time played", (int)t.TotalHours + " h " + t.Minutes + " min"); Row(a, "On foot", GameSettings.Distance(Stats.OnFootM)); Row(a, "Driven", GameSettings.Distance(Stats.DrivenM)); Row(a, "Top speed", GameSettings.Speed(Stats.TopKmh).ToString("0") + " " + GameSettings.SpeedUnit); Row(a, "Cars taken", Stats.CarsStolen.ToString());
        var b = Col("Shooting"); Row(b, "Shots fired", Stats.Shots.ToString("N0")); Row(b, "Accuracy", (Stats.Accuracy * 100f).ToString("0") + "%"); Row(b, "Head shots", Stats.Headshots.ToString()); Row(b, "People killed", Stats.Kills.ToString()); Row(b, "Officers killed", Stats.CopKills.ToString());
        var c2 = Col("The law"); Row(c2, "Highest wanted level", Stats.MostStars + " of 5"); Row(c2, "Escapes", Stats.Evasions.ToString()); Row(c2, "Arrests", Stats.TimesBusted.ToString()); Row(c2, "Hospital visits", Stats.TimesWasted.ToString());
        var d = Col("You"); Row(d, "Health", p.body.Health.ToString("0") + "%"); Row(d, "Shield", p.body.Armor.ToString("0") + " of " + p.gear.ShieldMax.ToString("0")); Row(d, "Money", "$" + p.Money.ToString("N0")); Row(d, "Earned", "$" + Mathf.Max(0, Stats.Earned).ToString("N0")); Row(d, "Jobs done", Jobs.Done.ToString()); Row(d, "Spent", "$" + Stats.Spent.ToString("N0"));
    }

    // ---------- controls ----------
    void BuildControls()
    {
        var cols = Ui.Box(body, "cols");
        VisualElement Col(string h, params string[] kv) { var c = Ui.Box(cols, "col card"); Ui.Label(c, h, "h2 mb16"); for (int i = 0; i < kv.Length; i += 2) { var r = Ui.Box(c, "stat"); Ui.Label(r, kv[i], "stat-k"); Ui.Key(r, kv[i + 1], ""); } return c; }
        Col("On foot", "Move", "W+A+S+D", "Sprint", "Shift", "Walk slowly", "Ctrl", "Jump", "Space", "Use, talk, open, buy", "E", "Get in or take a car", "F", "Eat what you carry", "B", "Hands up", "H", "First or third person", "V");
        Col("Weapons", "Fire", "Left mouse", "Aim", "Right mouse", "Reload", "R", "Weapon wheel", "Hold Q", "Next weapon", "Q", "Choose directly", "1+to+9", "Show the numbers", "Alt", "Hide or show your guns", "J", "Fire mode", "X", "Strike, first person", "T", "Barrel ice pack", "C");
        Col("Driving", "Accelerate", "W", "Brake and reverse", "S", "Steer", "A+D", "Handbrake", "Space", "Horn", "H", "Siren, police car", "G", "Get out", "F");
        var last = Col("Screens", "Inventory", "I", "Phone", "Tab", "On the phone", "1+to+7", "Back, on the phone", "Backspace", "Next tutorial step", "N", "Map", "M", "Pause", "Esc", "Change page", "Q+E", "Frame rate", "F3", "Reset frame rate", "Shift+F3");
        Ui.Box(last, "grow"); Ui.Label(last, "Credits", "h3"); Ui.Label(last, "First-person weapons and animations: Molten Aim 25 by goblimos (MIT). Models from Sketchfab, people and movement from Mixamo, surfaces from ambientCG; authors are listed in CREDITS.md.", "dim small wrap");
    }

    // ---------- settings ----------
    void BuildSettings()
    {
        var cols = Ui.Box(body, "cols");
        VisualElement Col(string h) { var c = Ui.Box(cols, "col card"); Ui.Label(c, h, "h2 mb16"); return c; }
        void Pick(VisualElement c, string name, string[] names, Func<int> get, Action<int> set) => c.Add(new OptionRow(name, names.Length, get, set, i => names[i]));
        void Bool(VisualElement c, string name, Func<bool> get, Action<bool> set) => Pick(c, name, new[] { "Off", "On" }, () => get() ? 1 : 0, i => set(i == 1));
        void Slide(VisualElement c, string name, float lo, float hi, float step, Func<float> get, Action<float> set, Func<float, string> show) { int n = Mathf.RoundToInt((hi - lo) / step) + 1; c.Add(new OptionRow(name, n, () => Mathf.RoundToInt((get() - lo) / step), i => set(lo + i * step), i => show(lo + i * step), true)); }

        var a = Col("Picture");
        Pick(a, "Quality", new[] { "Automatic", "Low", "Medium", "High", "Ultra" }, () => (int)GameSettings.Graphics, i => GameSettings.Graphics = (GameSettings.Quality)i);
        int[] sc = { 0, 50, 60, 70, 80, 90, 100 }; Pick(a, "Render resolution", new[] { "By quality", "50%", "60%", "70%", "80%", "90%", "100%" }, () => Mathf.Max(0, Array.IndexOf(sc, GameSettings.RenderScale)), i => GameSettings.RenderScale = sc[i]);
        int[] cap = { 0, 30, 60, 90, 120, 144 }; Pick(a, "Frame rate limit", new[] { "None", "30", "60", "90", "120", "144" }, () => Mathf.Max(0, Array.IndexOf(cap, GameSettings.FpsCap)), i => GameSettings.FpsCap = cap[i]);
        Bool(a, "Vertical sync", () => GameSettings.VSync, v => GameSettings.VSync = v); if (!GraphicsTier.Integrated) Bool(a, "Frame generation", () => GameSettings.FrameGen, v => GameSettings.FrameGen = v); Bool(a, "Full screen", () => UnityEngine.Screen.fullScreen, v => UnityEngine.Screen.fullScreen = v);
        Slide(a, "Field of view", 50f, 85f, 1f, () => GameSettings.Fov, v => GameSettings.Fov = v, v => v.ToString("0") + "\u00b0");
        var b = Col("Mouse and sound");
        Slide(b, "Look sensitivity", 0.2f, 3f, 0.05f, () => GameSettings.Sens, v => GameSettings.Sens = v, v => v.ToString("0.00")); Slide(b, "Aiming sensitivity", 0.2f, 1.5f, 0.05f, () => GameSettings.AimSens, v => GameSettings.AimSens = v, v => v.ToString("0.00"));
        Pick(b, "Sprint", new[] { "Hold Shift", "Tap Shift" }, () => GameSettings.SprintToggle ? 1 : 0, i => GameSettings.SprintToggle = i == 1); Pick(b, "Aim", new[] { "Hold right button", "Press right button" }, () => GameSettings.AimToggle ? 1 : 0, i => GameSettings.AimToggle = i == 1); Bool(b, "Invert vertical look", () => GameSettings.InvertY, v => GameSettings.InvertY = v); Slide(b, "Volume", 0f, 1f, 0.05f, () => GameSettings.Volume, v => GameSettings.Volume = v, v => (v * 100f).ToString("0") + "%");
        var c2 = Col("On screen");
        Slide(c2, "Display size", 0.7f, 1.3f, 0.05f, () => GameSettings.UiScale, v => GameSettings.UiScale = v, v => (v * 100f).ToString("0") + "%"); Slide(c2, "Radar zoom", 0.6f, 1.6f, 0.1f, () => GameSettings.MapZoom, v => GameSettings.MapZoom = v, v => (v * 100f).ToString("0") + "%");
        Pick(c2, "Radar", new[] { "North up", "Turns with you" }, () => GameSettings.RadarTurns ? 1 : 0, i => GameSettings.RadarTurns = i == 1); Pick(c2, "Speed", new[] { "km/h", "mph" }, () => GameSettings.Mph ? 1 : 0, i => GameSettings.Mph = i == 1);
        Bool(c2, "Crosshair", () => GameSettings.Crosshair, v => GameSettings.Crosshair = v); Bool(c2, "Frame rate display", () => GameSettings.ShowFps, v => GameSettings.ShowFps = v);
        Ui.Box(c2, "grow"); Ui.Button(c2, "Restore defaults", "wide", () => { GameSettings.Reset(); SetTab(SETTINGS); });
    }
}

// One setting: name, value, and arrows (or a bar to drag). Works with mouse, and with the arrow keys when focused.
public class OptionRow : VisualElement
{
    readonly int n; readonly Func<int> get; readonly Action<int> set; readonly Func<int, string> show; readonly Label val; readonly VisualElement fill, track; bool drag;
    public OptionRow(string name, int count, Func<int> g, Action<int> s, Func<int, string> text, bool bar = false)
    {
        n = count; get = g; set = s; show = text; focusable = true; AddToClassList("option"); Ui.Label(this, name, "option-name"); var right = Ui.Box(this, "option-right");
        if (bar)
        {
            track = Ui.Box(right, "option-track"); fill = Ui.Box(Ui.Box(track, "option-rail"), "option-fill"); track.pickingMode = PickingMode.Position; val = Ui.Label(right, "", "option-val num");
            void At(Vector2 q) { float w = track.contentRect.width; if (w > 1f) To(Mathf.RoundToInt(Mathf.Clamp01(q.x / w) * (n - 1)), false); }
            track.RegisterCallback<PointerDownEvent>(e => { drag = true; track.CapturePointer(e.pointerId); At(e.localPosition); }); track.RegisterCallback<PointerMoveEvent>(e => { if (drag) At(e.localPosition); }); track.RegisterCallback<PointerUpEvent>(e => { drag = false; track.ReleasePointer(e.pointerId); GameSettings.Save(); Ui.SndMove(); });
        }
        else { Arrow(right, "\u2039", -1); val = Ui.Label(right, "", "option-val"); Arrow(right, "\u203a", 1); }
        RegisterCallback<NavigationMoveEvent>(e => { int d = e.direction == NavigationMoveEvent.Direction.Left ? -1 : e.direction == NavigationMoveEvent.Direction.Right ? 1 : 0; if (d == 0) return; Step(d); e.StopPropagation(); focusController?.IgnoreEvent(e); });
        Ui.Hoverable(this); Refresh();
    }
    void Arrow(VisualElement p, string s, int d) { var b = Ui.Button(p, s, "option-arrow", () => Step(d)); b.focusable = false; }
    void Step(int d) => To(fill != null ? Mathf.Clamp(get() + d, 0, n - 1) : (get() + d + n) % n, true);
    void To(int i, bool save) { if (i == get()) return; set(i); if (save) GameSettings.Save(); else Hud.ApplySettings(); Refresh(); }
    public void Show() => Refresh();
    void Refresh() { int i = Mathf.Clamp(get(), 0, fill != null ? n - 1 : n); val.text = show(i); if (fill != null) fill.style.width = Length.Percent(i * 100f / Mathf.Max(1, n - 1)); }
}
