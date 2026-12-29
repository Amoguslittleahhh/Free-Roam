using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

// What is seen of the shooting match: the page where it is set up, the live display (score, time, who got whom, little map, health, where the own side and the flags are), the board with everybody's figures, and the page at its end.
public partial class Hud
{
    public enum ArenaView { Setup, Paused, Result } static ArenaView aView; public static bool ArenaFromTitle { get; private set; }
    static readonly string[] KEYS = { "1", "2", "3", "4", "5", "6", "7", "8" };
    VisualElement aPage, aHead, aBody, aFoot, aHud, aLoad, aFill, aFeed, aDeath, aGuns, aBoard, aCallBox, purseBox; Label aTitle, aBlue, aRed, aTime, aMode, aCall, aCallSub, aKill, aHp, aNades, aBy, aBack, aLoadL; PaintEl aMap, aBar; float callTill, killTill, boardT, mapT; int feedSeen = -1, timeSeen = -1, hpSeen = -1, nadeSeen = -1, backSeen = -1, gunSeen = -1; readonly List<Label> marks = new List<Label>(); ArenaSetup draft;

    void BuildArena(VisualElement parent)
    {
        aPage = Ui.Box(parent, "fill page"); aPage.pickingMode = PickingMode.Position; aHead = Ui.Box(aPage, "page-head"); aTitle = Ui.Label(aHead, "", "page-title"); aPage.Add(Lane("page-lane")); aBody = Ui.Box(aPage, "page-body"); aFoot = Ui.Box(aPage, "page-foot"); Ui.Show(aPage, false);
        aHud = Ui.Box(hud, "fill"); Ui.Show(aHud, false); var top = Ui.Box(aHud, "ar-top"); aBlue = Ui.Label(top, "", "ar-score ar-blue"); var mid = Ui.Box(top, "ar-mid"); aTime = Ui.Label(mid, "", "ar-time"); aMode = Ui.Label(mid, "", "ar-mode"); aRed = Ui.Label(top, "", "ar-score ar-red");
        aFeed = Ui.Box(aHud, "ar-feed"); var low = Ui.Box(aHud, "ar-low"); aMap = new PaintEl("ar-map", DrawArenaMap); low.Add(aMap); var hp = Ui.Box(low, "row ar-hprow"); hp.Add(new IconEl(Ico.Heart, Ui.Green, "s34 mr8")); aHp = Ui.Label(hp, "", "ar-hp shadow"); aBar = new PaintEl("ar-bar", (p, r) => { p.fillColor = Ui.A(Ui.Ink, 0.7f); Draw.Rect(p, 0f, 0f, r.width, r.height); p.Fill(); float k = Player.I ? Mathf.Clamp01(Player.I.body.Health / 100f) : 0f; p.fillColor = k > 0.35f ? Ui.Green : Ui.Red; Draw.Rect(p, 0f, 0f, r.width * k, r.height); p.Fill(); }); hp.Add(aBar); aNades = Ui.Label(hp, "", "ar-nades shadow");
        aCallBox = Ui.Box(aHud, "ar-call"); aCall = Ui.Label(aCallBox, "", "ar-calltext"); aCallSub = Ui.Label(aCallBox, "", "ar-callsub"); aKill = Ui.Label(aHud, "", "ar-kill shadow");
        aDeath = Ui.Box(aHud, "ar-death"); aBy = Ui.Label(aDeath, "", "ar-by"); aBack = Ui.Label(aDeath, "", "ar-back"); aGuns = Ui.Box(aDeath, "row center"); for (int i = 0; i < Arena.Rack.Length; i++) { int k = i; var c = Ui.Button(aGuns, "", "ar-gun", () => Arena.Pick(k)); Ui.Label(c, KEYS[i], "keycap"); var q = Ui.Box(c, "ar-gunpic"); SetGunPic(q, Arena.Rack[i]); Ui.Label(c, Arena.Rack[i].name, ""); Ui.Label(c, Kind(Arena.Rack[i]), "dim small"); } Ui.Show(aDeath, false);
        aBoard = Ui.Box(aHud, "ar-board"); Ui.Show(aBoard, false); for (int i = 0; i < 10; i++) { var l = Ui.Label(aHud, "", "ar-mark shadow"); Ui.Show(l, false); marks.Add(l); }
        aLoad = Ui.Box(Ui.Root, "fill ar-load center"); aLoadL = Ui.Label(aLoad, "Putting up the arena", "ar-by"); aFill = Ui.Box(Ui.Box(aLoad, "load-track ar-track"), "load-fill"); Ui.Show(aLoad, false);
    }

    static string Kind(GunDef d) => (d.auto ? "Automatic" : d.burst ? "Burst" : d.bolt ? "Bolt" : d.tube ? "Pump" : "Single") + ", " + d.mag;

    // ---------- called by the match ----------
    public static void ArenaOpen(ArenaView v) { if (I == null) return; if (Open == Page.Title) ArenaFromTitle = true; else if (Open != Page.Arena && !Arena.On) ArenaFromTitle = false; aView = v; if (Open == Page.Arena) I.ArenaFill(); else I.Show(Page.Arena); }
    public static void ArenaLoading(bool on) { if (I == null) return; Ui.Show(I.aLoad, on); if (on) { I.aLoadL.Set("Putting up the arena"); I.aFill.style.width = Length.Percent(0f); } I.feedSeen = I.timeSeen = I.hpSeen = -1; }
    public static void ArenaCall(string big, string sub) { if (I == null) return; I.aCall.Set(big); I.aCallSub.Set(sub); I.callTill = Time.unscaledTime + (sub != "" && big.Length > 2 ? 3.2f : 0.85f); }
    public static void ArenaKill(string who, bool head) { if (I == null) return; I.aKill.Set(who + (head ? "   head shot" : "")); I.aKill.style.color = head ? Ui.Amber : Ui.Text; I.killTill = Time.unscaledTime + 1.6f; }
    // Esc: from the set-up back to where one came from, from the pause back into the match
    void ArenaBack() { Ui.SndBack(); if (aView == ArenaView.Paused) Show(Page.None); else if (Arena.On) { if (Arena.Ended) Arena.Exit(); else ArenaOpen(ArenaView.Paused); } else Show(ArenaFromTitle ? Page.Title : Page.None); }

    // ---------- pages ----------
    void ArenaFill()
    {
        aBody.Clear(); aFoot.Clear(); var left = Ui.Box(aFoot, "row"); var act = Ui.Box(aFoot, "row"); switch (aView)
        {
            case ArenaView.Setup: aTitle.Set("Shooting match"); Setup(); Ui.Key(left, "Esc", "Back"); Ui.Button(act, "Back", "quiet", ArenaBack); Ui.Button(act, "Start the match", "main", () => Arena.Begin(draft)); break;
            case ArenaView.Paused:
                aTitle.Set(Arena.Name(Arena.Mode) + ", " + (Arena.Map != null ? Arena.Map.name : "")); Board(aBody, true); Ui.Key(left, "Esc", "Go on"); Ui.Button(act, "Settings", "quiet", () => { Arena.Settings = true; tab = SETTINGS; Show(Page.Pause); }); Ui.Button(act, "New match", "quiet", () => ArenaOpen(ArenaView.Setup)); Ui.Button(act, ArenaFromTitle ? "Leave the match" : "Back to the city", "danger mr10", Arena.Exit).style.marginRight = 14f; Ui.Button(act, "Go on", "main", () => Show(Page.None)); break;
            default: aTitle.Set(Arena.Won ? "Won" : Arena.Winner); Board(aBody, true); Ui.Label(left, Arena.Won ? Arena.Winner : "", "dim"); Ui.Button(act, ArenaFromTitle ? "Leave" : "Back to the city", "quiet", Arena.Exit); Ui.Button(act, "Change the match", "quiet", () => ArenaOpen(ArenaView.Setup)); Ui.Button(act, "Play again", "main", () => Arena.Begin(Arena.Set)); break;
        }
    }
    static string LevelName(int i) => Arena.Name((BotLevel)i); static string GunName(int i) => i < 0 ? "Own choice" : Arena.Rack[i].name;
    void Setup()
    {
        draft = Arena.Set ?? draft ?? ArenaSetup.Read(); var s = draft; var cols = Ui.Box(aBody, "cols"); VisualElement Col(string h, string cls = "") { var c = Ui.Box(cols, "col card " + cls); Ui.Label(c, h, "h2 mb16"); return c; }
        var a = Col("Match"); Label rule = null, place = null; VisualElement list = null; Label sum = null;
        void Tell() { rule.Set(Arena.Rule(s.mode)); place.Set(s.map < 0 ? "Drawn by lot when the match starts." : ArenaMap.All[s.map].note); }
        a.Add(new OptionRow("Game", 4, () => (int)s.mode, i => { s.mode = (ArenaMode)i; s.goal = 0; Tell(); Bots(); }, i => Arena.Name((ArenaMode)i))); rule = Ui.Label(a, "", "dim small wrap ar-note");
        int maps = ArenaMap.All.Length; a.Add(new OptionRow("Arena", maps + 1, () => s.map + 1, i => { s.map = i - 1; Tell(); }, i => i == 0 ? "By lot" : ArenaMap.All[i - 1].name)); place = Ui.Label(a, "", "dim small wrap ar-note");
        int[] mins = { 1, 2, 3, 5, 8, 10, 15, 20, 30, 45, 60, 0 }; a.Add(new OptionRow("Length of the match", mins.Length, () => Mathf.Max(0, Array.IndexOf(mins, s.minutes)), i => s.minutes = mins[i], i => mins[i] == 0 ? "No limit" : mins[i] == 1 ? "1 minute" : mins[i] + " minutes"));
        int[] goals = { 0, 1, 3, 5, 10, 20, 30, 40, 60, 100 }; a.Add(new OptionRow("To win", goals.Length, () => Mathf.Max(0, Array.IndexOf(goals, s.goal)), i => s.goal = goals[i], i => i == 0 ? "Usual" : goals[i].ToString())); int[] back = { 1, 2, 3, 5, 8 }; a.Add(new OptionRow("Back after", back.Length, () => Mathf.Max(0, Array.IndexOf(back, s.respawn)), i => s.respawn = back[i], i => back[i] + " s"));

        var b = Col("Players", "ar-players"); b.Add(new OptionRow("On your side, with you", ArenaSetup.SIDE, () => s.mates, i => { s.mates = i; Bots(); }, i => (i + 1).ToString())); b.Add(new OptionRow("Against you", ArenaSetup.SIDE, () => s.foes - 1, i => { s.foes = i + 1; Bots(); }, i => (i + 1).ToString()));
        int all = (int)BotLevel.Medium; Label tell = null; b.Add(new OptionRow("Level for all bots", 7, () => all, i => { all = i; for (int k = 0; k < 16; k++) s.level[k] = i; tell.Set(Arena.Tell((BotLevel)i)); Bots(); }, LevelName)); tell = Ui.Label(b, Arena.Tell((BotLevel)all), "dim small wrap ar-note"); sum = Ui.Label(b, "", "h3 mt24"); var sv = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden }; sv.AddToClassList("ar-list"); b.Add(sv); list = sv.contentContainer;
        void Bots()
        {
            list.Clear(); bool solo = s.mode == ArenaMode.MostKills; sum.Set(solo ? "Each bot (everybody for themselves)" : "Each bot: level and gun"); int n = s.mates + s.foes; for (int i = 0; i < n; i++)
            {
                bool mate = i < s.mates; int k = mate ? i : ArenaSetup.SIDE + i - s.mates; var r = Ui.Box(list, "ar-bot"); var nm = Ui.Label(r, solo ? "Bot " + (i + 1) : (mate ? "Your side " + (i + 1) : "Enemy " + (i - s.mates + 1)), "ar-botname"); nm.style.color = solo || !mate ? Arena.Crimson : Arena.Azure;
                Button lv = null, gn = null; lv = Ui.Button(r, LevelName(s.level[k]), "ar-pick", () => { s.level[k] = (s.level[k] + 1) % 7; lv.text = LevelName(s.level[k]); }); lv.RegisterCallback<ContextClickEvent>(_ => { s.level[k] = (s.level[k] + 6) % 7; lv.text = LevelName(s.level[k]); }); int g = Arena.Rack.Length + 1; gn = Ui.Button(r, s.mode == ArenaMode.Snipers ? "AWM .338" : GunName(s.guns[k]), "ar-pick", () => { s.guns[k] = (s.guns[k] + 2) % g - 1; gn.text = GunName(s.guns[k]); }); gn.SetEnabled(s.mode != ArenaMode.Snipers); gn.RegisterCallback<ContextClickEvent>(_ => { s.guns[k] = (s.guns[k] + g) % g - 1; gn.text = GunName(s.guns[k]); });
            }
        }
        a.Add(new OptionRow("Wounds", 2, () => s.real ? 1 : 0, i => s.real = i == 1, i => i == 0 ? "Shooting game" : "As in real life")); a.Add(new OptionRow("Friendly fire", 2, () => s.ownFire ? 1 : 0, i => s.ownFire = i == 1, i => i == 0 ? "Off" : "On")); a.Add(new OptionRow("Grenades", 2, () => s.nades ? 1 : 0, i => s.nades = i == 1, i => i == 0 ? "None" : "Two each"));
        var c2 = Col("Rules"); var rows = Ui.Box(c2, ""); int[] pc = { 0, 10, 25, 50, 75, 100, 125, 150, 200, 300, 400, 500, 1000 }; void Rules()
        {
            rows.Clear(); void Per(string name, int lo, int hi, Func<int> get, Action<int> set, Func<int, string> say = null) { int a0 = Array.IndexOf(pc, lo), n = Array.IndexOf(pc, hi) - a0 + 1; rows.Add(new OptionRow(name, n, () => { int b0 = 0; for (int q = 0; q < n; q++) if (Mathf.Abs(pc[a0 + q] - get()) < Mathf.Abs(pc[a0 + b0] - get())) b0 = q; return b0; }, i => set(pc[a0 + i]), i => say != null ? say(pc[a0 + i]) : pc[a0 + i] + "%", true)); }
            Per("Gravity", 10, 300, () => s.gravity, v => s.gravity = v); Per("Jump height", 0, 1000, () => s.jump, v => s.jump = v); Per("Bullet speed", 10, 500, () => s.speed, v => s.speed = v); Per("Kinetic energy", 10, 1000, () => s.energy, v => s.energy = v); Per("Barrel heat", 0, 1000, () => s.heat, v => s.heat = v); Per("Rate of fire", 10, 500, () => s.rate, v => s.rate = v); Per("Healing", 0, 1000, () => s.heal, v => s.heal = v, v => v == 0 ? "None" : v + "%");
            rows.Add(new OptionRow("Bullets and walls", 3, () => s.walls, i => s.walls = i, i => i == 0 ? "Walls stop them" : i == 1 ? "Through thin walls" : "Through all walls"));
        }
        Rules(); Ui.Button(c2, "All as usual", "ar-reset", () => { s.gravity = s.jump = s.speed = s.energy = s.heat = s.rate = s.heal = 100; s.walls = 0; Rules(); });
        Ui.Label(c2, "One gun, chosen at the start and after every death. Rounds never run out, magazines do.", "dim small wrap ar-note mt24");         var keys = Ui.Box(c2, "ar-keys"); Ui.Key(keys, "Ctrl", "Crouch. Out of a sprint: slide"); Ui.Key(keys, "G", "Grenade"); Ui.Key(keys, "R", "Reload"); Ui.Key(keys, "Right mouse", "Aim"); Ui.Key(keys, "X", "Fire mode"); Ui.Key(keys, "Tab", "Score board"); Ui.Key(keys, "V", "First or third person"); Tell(); Bots();
    }
    // everybody's figures; full: on a page, not over the running match
    void Board(VisualElement parent, bool full)
    {
        parent.Clear(); var wrap = Ui.Box(parent, full ? "cols" : "row ar-tables"); bool solo = Arena.Solo; for (int t = 0; t < (solo ? 1 : 2); t++)
        {
            var c = Ui.Box(wrap, "col card"); var l = new List<Arena.Fighter>(); foreach (var f in Arena.All) if (solo || f.team == t) l.Add(f); l.Sort((x, y) => x.kills != y.kills ? y.kills - x.kills : x.deaths - y.deaths); var h = Ui.Box(c, "row between mb16"); var n = Ui.Label(h, solo ? "Everybody" : t == 0 ? "Your side" : "Enemies", "h2"); if (!solo) { n.style.color = t == 0 ? Arena.Azure : Arena.Crimson; Ui.Label(h, Arena.Score[t].ToString(), "h1"); }
            void Row(string a, string b, string d, string e, string g, bool me, bool head) { var r = Ui.Box(c, head ? "ar-row ar-rowhead" : me ? "ar-row ar-me" : "ar-row"); Ui.Label(r, a, "ar-c1"); Ui.Label(r, b, "ar-c2"); Ui.Label(r, d, "ar-c3"); Ui.Label(r, e, "ar-c3"); Ui.Label(r, g, "ar-c3"); } bool flag = Arena.Mode == ArenaMode.Flag; Row("", "Level", "Kills", "Deaths", flag ? "Flags" : "Heads", false, true); foreach (var f in l) Row(f.name, f.Me ? "" : Arena.Name(f.bot.level), f.kills.ToString(), f.deaths.ToString(), (flag ? f.caps : f.heads).ToString(), f.Me, false);
        }
    }

    // ---------- during the match ----------
    void ArenaLive(Player p)
    {
        bool on = Arena.On; Ui.Show(aHud, on); if (purseBox != null) Ui.Show(purseBox, !on); if (!on) return; float now = Time.unscaledTime; Ui.Show(radarBox, false); Ui.Show(sign, false); Ui.Show(prompt, false); Ui.Show(starRow, false); if (Ui.Root.panel == null) return;
        if (aLoad.style.display == DisplayStyle.Flex) { aFill.style.width = Length.Percent(Arena.Progress * 100f); return; } var me = Arena.Me; if (me == null || Arena.Map == null) return;
        int sec = Mathf.Max(0, Mathf.CeilToInt(Arena.Left)); bool limit = Arena.Set.minutes > 0; if (sec != timeSeen) { timeSeen = sec; aTime.Set(sec / 60 + ":" + (sec % 60).ToString("00")); aTime.EnableInClassList("red", limit && sec <= 20); aMode.Set(Arena.Solo ? "Most kills" : Arena.Name(Arena.Mode) + ", to " + Arena.Set.Goal); }
        if (Arena.Solo) { int top = 0; foreach (var f in Arena.All) if (!f.Me) top = Mathf.Max(top, f.kills); Num(aBlue, me.kills); Num(aRed, top); } else { Num(aBlue, Arena.Score[0]); Num(aRed, Arena.Score[1]); }
        int hp = Mathf.CeilToInt(Mathf.Max(0f, p.body.Health)); if (hp != hpSeen) { hpSeen = hp; aHp.Set(hp.ToString()); aBar.MarkDirtyRepaint(); } int nd = Arena.Set.nades ? me.nades : 0; if (nd != nadeSeen) { nadeSeen = nd; aNades.Set(Arena.Set.nades ? "G  " + nd + (nd == 1 ? " grenade" : " grenades") : ""); }
        aCallBox.style.opacity = Mathf.Clamp01((callTill - now) * 4f); aKill.style.opacity = Mathf.Clamp01((killTill - now) * 3f); if (now > mapT) { mapT = now + 0.05f; aMap.MarkDirtyRepaint(); }
        // who got whom
        int seen = 0; foreach (var n in Arena.Feed) if (Time.time - n.at < 7f) seen = seen * 31 + (int)(n.at * 100f); if (seen != feedSeen) { feedSeen = seen; aFeed.Clear(); foreach (var n in Arena.Feed) { if (Time.time - n.at >= 7f) continue; var r = Ui.Box(aFeed, "ar-news"); if (n.text != null) { var l = Ui.Label(r, n.text, ""); l.style.color = n.col; continue; } if (n.by != null) { var l = Ui.Label(r, n.by.name, ""); l.style.color = Tone(n.by); } Ui.Label(r, n.by == null ? "" : n.gun + (n.head ? ", head" : ""), "ar-with"); var v = Ui.Label(r, n.who.name + (n.by == null ? n.who.Me ? " fell" : " fell" : ""), ""); v.style.color = Tone(n.who); } }
        // struck down
        bool pick = Arena.Picking, dead = me.down && Arena.Live; Ui.Show(aDeath, dead || pick); aDeath.EnableInClassList("ar-start", !dead); if (pick && !dead) { aBy.Set("Choose your gun"); aBack.Set("You keep it until you are hit"); backSeen = -1; Ui.Show(aGuns, true); Mark(me.gun); }
        else if (dead) { aBy.Set(me.by != null ? me.by.name + (me.by.Me ? "" : " (" + Arena.Name(me.by.bot.level) + ")") + " got you with the " + (me.with != null ? me.with.name : "grenade") : "You fell"); int b = Mathf.Max(0, Mathf.CeilToInt(Arena.Wait - (Time.time - me.diedAt))); if (b != backSeen) { backSeen = b; aBack.Set(pick ? "Choose your gun to come back" + (b > 0 ? " (" + b + ")" : "") + ". Space: the same again" : "Back in " + b); } if (pick != pickSeen) { pickSeen = pick; backSeen = -1; } Ui.Show(aGuns, pick); if (pick) Mark(me.gun); }
        var kb = Keyboard.current; bool board = kb != null && kb.tabKey.isPressed || DbgBoard; Ui.Show(aBoard, board); if (board && now > boardT) { boardT = now + 0.5f; Board(aBoard, false); }
        // names over the heads of one's own side, and the flags
        int m = 0; if (!Arena.Solo) foreach (var f in Arena.All) if (!f.Me && f.team == 0 && f.Up && !Carries(f)) Marker(p, ref m, f.At + Vector3.up * 2.05f, f.name, Arena.Azure, 0.75f); foreach (var b in Arena.Flags) if (b != null && b.with != me) Marker(p, ref m, b.At + Vector3.up * 2.9f, b.team == 0 ? b.away ? b.with != null ? "Your flag, taken" : "Your flag, dropped" : "Your flag" : b.with != null ? "Their flag, " + b.with.name : "Their flag", b.team == 0 ? Arena.Azure : Arena.Crimson, 1f); if (Arena.Flags[1] != null && Arena.Flags[1].with == me) Marker(p, ref m, Arena.Flags[0].home + Vector3.up * 2f, "Bring it here", Ui.Amber, 1f); for (; m < marks.Count; m++) Ui.Show(marks[m], false);
    }
    bool pickSeen; void Mark(int g) { if (gunSeen == g) return; gunSeen = g; for (int i = 0; i < aGuns.childCount; i++) aGuns[i].EnableInClassList("shelf-on", i == g); }
    static bool Carries(Arena.Fighter f) { foreach (var b in Arena.Flags) if (b != null && b.with == f) return true; return false; }
    public static bool DbgBoard; static Color Tone(Arena.Fighter f) => f.Me ? Ui.Amber : Arena.Solo ? Ui.Text : f.Col;
    static void Num(Label l, int v) { string s = v < SMALL.Length ? SMALL[v] : v.ToString(); l.Set(s); } static readonly string[] SMALL = Small(); static string[] Small() { var a = new string[200]; for (int i = 0; i < a.Length; i++) a[i] = i.ToString(); return a; }
    void Marker(Player p, ref int m, Vector3 at, string s, Color c, float a)
    {
        if (m >= marks.Count) return; var l = marks[m++]; Vector3 v = p.cam.WorldToViewportPoint(at); if (v.z < 0.5f) { Ui.Show(l, false); return; } Ui.Show(l, true); l.Set(s); l.style.color = Ui.A(c, a); var r = aHud.contentRect; var q = new Vector2(v.x * r.width, (1f - v.y) * r.height); l.style.translate = new Translate(q.x - 150f, q.y - 26f);
    }
    // the arena from above, turned so that the player looks up; enemies only while they shoot or can be seen by somebody of his side
    void DrawArenaMap(Painter2D g, Rect r)
    {
        var map = Arena.Map; var p = Player.I; if (map == null || !p) return; g.fillColor = Ui.A(Ui.Ink, 0.72f); Draw.Rect(g, 0f, 0f, r.width, r.height); g.Fill(); float k = r.width / (map.open ? 78f : 46f), a = -p.Yaw * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a); Vector3 o = p.Where - ArenaMap.O; Vector2 mid = new Vector2(r.width * 0.5f, r.height * 0.6f);
        Vector2 T(float x, float z) { x -= o.x; z -= o.z; return mid + new Vector2(x * ca + z * sa, -(-x * sa + z * ca)) * k; } float R = r.width * 0.75f;
        g.fillColor = new Color(0.52f, 0.57f, 0.60f, 1f); foreach (var b in map.plan2) { var c = T(b.center.x, b.center.y); if ((c - mid).sqrMagnitude > R * R * 1.6f && b.width < 12f && b.height < 12f) continue; g.BeginPath(); g.MoveTo(Clip(T(b.xMin, b.yMin), r)); g.LineTo(Clip(T(b.xMin, b.yMax), r)); g.LineTo(Clip(T(b.xMax, b.yMax), r)); g.LineTo(Clip(T(b.xMax, b.yMin), r)); g.ClosePath(); g.Fill(); }
        foreach (var b in Arena.Flags) if (b != null) { var q = Clip(T(b.At.x, b.At.z - ArenaMap.O.z), r); g.fillColor = b.team == 0 ? Arena.Azure : Arena.Crimson; Draw.Rect(g, q.x - 6f, q.y - 6f, 12f, 12f); g.Fill(); }
        foreach (var f in Arena.All) { if (f.Me || !f.Up) continue; bool foe = Arena.Foe(Arena.Me, f); if (foe && !Spotted(f)) continue; Vector3 w = f.At - ArenaMap.O; var q = T(w.x, w.z); if (q.x < 4f || q.y < 4f || q.x > r.width - 4f || q.y > r.height - 4f) { if (foe) continue; q = Clip(q, r); } g.fillColor = foe ? Arena.Crimson : Arena.Azure; Draw.Dot(g, q, 5.5f); g.Fill(); }
        g.fillColor = Ui.Text; g.BeginPath(); g.MoveTo(mid + new Vector2(0f, -11f)); g.LineTo(mid + new Vector2(8f, 8f)); g.LineTo(mid + new Vector2(0f, 4f)); g.LineTo(mid + new Vector2(-8f, 8f)); g.ClosePath(); g.Fill();
    }
    static Vector2 Clip(Vector2 v, Rect r) => new Vector2(Mathf.Clamp(v.x, 0f, r.width), Mathf.Clamp(v.y, 0f, r.height));
    static bool Spotted(Arena.Fighter f) { for (int i = Arena.noises.Count - 1; i >= 0; i--) { var n = Arena.noises[i]; if (n.who == f && n.r > 40f && Time.time - n.t < 1.5f) return true; } return false; }
}
