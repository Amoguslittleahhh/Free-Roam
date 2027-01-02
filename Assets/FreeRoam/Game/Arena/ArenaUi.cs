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
    VisualElement aNadeKey, aPage, aHead, aBody, aFoot, aHud, aLoad, aFill, aFeed, aDeath, aGuns, aBoard, aCallBox, purseBox, aTop, aLow, aFilm, aPick, aPickBar, aPickList, aGunView; readonly VisualElement[] aStat = new VisualElement[5]; readonly Label[] aStatV = new Label[5]; Shade aPulse; GunStage arm; int aimSeen = -1, secSeen = -1, sightSeen = -1; readonly Button[] aSights = new Button[GunSights.KINDS], aUnder = new Button[GunAdds.KINDS]; VisualElement aUnderRow; int underSeen = -1; bool lockSeen, wasOn; Label aTitle, aBlue, aRed, aTime, aMode, aCall, aCallSub, aKill, aHp, aNades, aBy, aBack, aLoadL, aFilmBig, aFilmSub, aSkip, aGhost, aPickName, aPickKind, aPickSec, aPickHead, aLock; readonly List<Label> cards = new List<Label>(); PaintEl aMap, aBar; float callTill, killTill, boardT, mapT; int feedSeen = -1, timeSeen = -1, hpSeen = -1, nadeSeen = -1, backSeen = -1; readonly List<Label> marks = new List<Label>(); ArenaSetup draft;

    void BuildArena(VisualElement parent)
    {
        aPage = Ui.Box(parent, "fill page"); aPage.pickingMode = PickingMode.Position; aHead = Ui.Box(aPage, "page-head"); aTitle = Ui.Label(aHead, "", "page-title"); aPage.Add(Lane("page-lane")); aBody = Ui.Box(aPage, "page-body"); aFoot = Ui.Box(aPage, "page-foot"); Ui.Show(aPage, false);
        aHud = Ui.Box(hud, "fill"); Ui.Show(aHud, false); var top = aTop = Ui.Box(aHud, "ar-top"); aBlue = Ui.Label(top, "", "ar-score ar-blue"); var mid = Ui.Box(top, "ar-mid"); aTime = Ui.Label(mid, "", "ar-time"); aMode = Ui.Label(mid, "", "ar-mode"); aRed = Ui.Label(top, "", "ar-score ar-red");
        aFeed = Ui.Box(aHud, "ar-feed"); var low = aLow = Ui.Box(aHud, "ar-low"); aMap = new PaintEl("ar-map", DrawArenaMap); low.Add(aMap); var hp = Ui.Box(low, "row ar-hprow"); hp.Add(new IconEl(Ico.Heart, Ui.Green, "s34 mr8")); aHp = Ui.Label(hp, "", "ar-hp shadow"); aBar = new PaintEl("ar-bar", (p, r) => { p.fillColor = Ui.A(Ui.Ink, 0.7f); Draw.Rect(p, 0f, 0f, r.width, r.height); p.Fill(); float k = Player.I ? Mathf.Clamp01(Player.I.body.Health / 100f) : 0f; p.fillColor = k > 0.35f ? Ui.Green : Ui.Red; Draw.Rect(p, 0f, 0f, r.width * k, r.height); p.Fill(); }); hp.Add(aBar); aNadeKey = Ui.Cap(hp, "G", "ar-nadekey"); aNades = Ui.Label(hp, "", "ar-nades shadow");
        aCallBox = Ui.Box(aHud, "ar-call"); aCall = Ui.Label(aCallBox, "", "ar-calltext"); aCallSub = Ui.Label(aCallBox, "", "ar-callsub"); aKill = Ui.Label(aHud, "", "ar-kill shadow");
        BuildPick();
        aDeath = Ui.Box(aHud, "ar-death"); aBy = Ui.Label(aDeath, "", "ar-by"); aBack = Ui.Label(aDeath, "", "ar-back"); aGuns = Ui.Box(aPick, "ar-guns"); for (int i = 0; i < Arena.Rack.Length; i++) { int k = i; var c = Ui.Button(aGuns, "", "ar-gun", () => Arena.Point(k)); Ui.Label(c, KEYS[i], "keycap"); var q = Ui.Box(c, "ar-gunpic"); SetGunPic(q, Arena.Rack[i]); Ui.Label(c, Arena.Rack[i].name, ""); Ui.Label(c, Kind(Arena.Rack[i]), "dim small"); } Ui.Show(aDeath, false);
        aBoard = Ui.Box(aHud, "ar-board"); Ui.Show(aBoard, false); for (int i = 0; i < 10; i++) { var l = Ui.Label(aHud, "", "ar-mark shadow"); Ui.Show(l, false); marks.Add(l); }
        aFilm = Ui.Box(aHud, "fill"); Ui.Box(aFilm, "ar-bar1"); Ui.Box(aFilm, "ar-bar2"); aFilmBig = Ui.Label(aFilm, "", "ar-filmbig"); aFilmSub = Ui.Label(aFilm, "", "ar-filmsub"); for (int i = 0; i < 8; i++) { var l = Ui.Label(aFilm, "", "ar-card shadow"); Ui.Show(l, false); cards.Add(l); } aSkip = Ui.Label(aFilm, "Space: skip", "ar-skip"); Ui.Show(aFilm, false);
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
        draft ??= Arena.Set?.Copy() ?? ArenaSetup.Read(); if (Arena.Set != null) draft.gun = Arena.Set.gun; var s = draft; var cols = Ui.Box(aBody, "cols"); VisualElement Col(string h, string cls = "") { var c = Ui.Box(cols, "col card " + cls); Ui.Label(c, h, "h2 mb16"); return c; }
        var a = Col("Match"); Label rule = null, place = null, tell = null; OptionRow every = null; VisualElement list = null; Label sum = null;
        void Tell() { rule.Set(Arena.Rule(s.mode)); place.Set(s.map < 0 ? "Drawn by lot when the match starts." : ArenaMap.All[s.map].note); }
        a.Add(new OptionRow("Game", 4, () => (int)s.mode, i => { s.mode = (ArenaMode)i; s.goal = 0; Tell(); Bots(); }, i => Arena.Name((ArenaMode)i))); rule = Ui.Label(a, "", "dim small wrap ar-note");
        int maps = ArenaMap.All.Length; a.Add(new OptionRow("Arena", maps + 1, () => s.map + 1, i => { s.map = i - 1; Tell(); }, i => i == 0 ? "By lot" : ArenaMap.All[i - 1].name)); place = Ui.Label(a, "", "dim small wrap ar-note");
        int[] mins = { 1, 2, 3, 5, 8, 10, 15, 20, 30, 45, 60, 0 }; a.Add(new OptionRow("Length of the match", mins.Length, () => Mathf.Max(0, Array.IndexOf(mins, s.minutes)), i => s.minutes = mins[i], i => mins[i] == 0 ? "No limit" : mins[i] == 1 ? "1 minute" : mins[i] + " minutes"));
        int[] goals = { 0, 1, 3, 5, 10, 20, 30, 40, 60, 100 }; a.Add(new OptionRow("To win", goals.Length, () => Mathf.Max(0, Array.IndexOf(goals, s.goal)), i => s.goal = goals[i], i => i == 0 ? "Usual" : goals[i].ToString())); int[] back = { 1, 2, 3, 5, 8 }; a.Add(new OptionRow("Back after", back.Length, () => Mathf.Max(0, Array.IndexOf(back, s.respawn)), i => s.respawn = back[i], i => back[i] + " s"));

        var b = Col("Players", "ar-players"); b.Add(new OptionRow("On your side, with you", ArenaSetup.SIDE, () => s.mates, i => { s.mates = i; Bots(); }, i => (i + 1).ToString())); b.Add(new OptionRow("Against you", ArenaSetup.SIDE, () => s.foes - 1, i => { s.foes = i + 1; Bots(); }, i => (i + 1).ToString()));
        // what stands there is true: the level they all have, or "Mixed"
        int Common() { int c = -1; for (int i = 0; i < s.mates + s.foes; i++) { int l = s.level[i < s.mates ? i : ArenaSetup.SIDE + i - s.mates]; if (c >= 0 && l != c) return 7; c = l; } return c; } string Said() { int c = Common(); return c == 7 ? "Set for each of them below." : Arena.Tell((BotLevel)c); }
        every = new OptionRow("Level for all bots", 7, Common, i => { for (int k = 0; k < 16; k++) s.level[k] = i; tell.Set(Said()); Bots(); }, i => i == 7 ? "Mixed" : LevelName(i)); b.Add(every); tell = Ui.Label(b, Said(), "dim small wrap ar-note"); sum = Ui.Label(b, "", "h3 mt24"); var sv = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden }; sv.AddToClassList("ar-list"); b.Add(sv); list = sv.contentContainer;
        void Bots()
        {
            list.Clear(); bool solo = s.mode == ArenaMode.MostKills; sum.Set(solo ? "Each bot (everybody for themselves)" : "Each bot: level and gun"); int n = s.mates + s.foes; for (int i = 0; i < n; i++)
            {
                bool mate = i < s.mates; int k = mate ? i : ArenaSetup.SIDE + i - s.mates; var r = Ui.Box(list, "ar-bot"); var nm = Ui.Label(r, solo ? "Bot " + (i + 1) : (mate ? "Your side " + (i + 1) : "Enemy " + (i - s.mates + 1)), "ar-botname"); nm.style.color = solo || !mate ? Arena.Crimson : Arena.Azure;
                Button lv = null, gn = null; lv = Ui.Button(r, LevelName(s.level[k]), "ar-pick", () => { s.level[k] = (s.level[k] + 1) % 7; lv.text = LevelName(s.level[k]); every.Show(); tell.Set(Said()); }); lv.RegisterCallback<ContextClickEvent>(_ => { s.level[k] = (s.level[k] + 6) % 7; lv.text = LevelName(s.level[k]); every.Show(); tell.Set(Said()); }); int g = Arena.Rack.Length + 1; gn = Ui.Button(r, s.mode == ArenaMode.Snipers ? "AWM .338" : GunName(s.guns[k]), "ar-pick", () => { s.guns[k] = (s.guns[k] + 2) % g - 1; gn.text = GunName(s.guns[k]); }); gn.SetEnabled(s.mode != ArenaMode.Snipers); gn.RegisterCallback<ContextClickEvent>(_ => { s.guns[k] = (s.guns[k] + g) % g - 1; gn.text = GunName(s.guns[k]); });
            }
        }
        a.Add(new OptionRow("Wounds", 2, () => s.real ? 1 : 0, i => s.real = i == 1, i => i == 0 ? "Shooting game" : "As in real life")); a.Add(new OptionRow("Friendly fire", 2, () => s.ownFire ? 1 : 0, i => s.ownFire = i == 1, i => i == 0 ? "Off" : "On")); a.Add(new OptionRow("Opening and ending", 2, () => s.film ? 1 : 0, i => s.film = i == 1, i => i == 0 ? "Off" : "As a film")); a.Add(new OptionRow("Grenades", 2, () => s.nades ? 1 : 0, i => s.nades = i == 1, i => i == 0 ? "None" : "Two each"));
        var c2 = Col("Rules"); var rows = Ui.Box(c2, "ar-rules"); int[] near = { 10, 25, 50, 75, 100, 125, 150, 200, 300 }, mid = { 10, 25, 50, 75, 100, 150, 200, 300, 500 }, wide = { 0, 25, 50, 75, 100, 200, 300, 500, 1000 }; void Rules()   // the usual 100 % stands in the middle of every bar
        {
            rows.Clear(); void Per(string name, int[] pc, Func<int> get, Action<int> set, Func<int, string> say = null) { const int a0 = 0; int n = pc.Length; rows.Add(new OptionRow(name, n, () => { int b0 = 0; for (int q = 0; q < n; q++) if (Mathf.Abs(pc[a0 + q] - get()) < Mathf.Abs(pc[a0 + b0] - get())) b0 = q; return b0; }, i => set(pc[a0 + i]), i => say != null ? say(pc[a0 + i]) : pc[a0 + i] + "%", true)); }
            Per("Gravity", near, () => s.gravity, v => s.gravity = v); Per("Jump height", wide, () => s.jump, v => s.jump = v); Per("Bullet speed", mid, () => s.speed, v => s.speed = v); Per("Kinetic energy", new[] { 10, 25, 50, 75, 100, 200, 300, 500, 1000 }, () => s.energy, v => s.energy = v); Per("Barrel heat", wide, () => s.heat, v => s.heat = v); Per("Rate of fire", mid, () => s.rate, v => s.rate = v); Per("Healing", wide, () => s.heal, v => s.heal = v, v => v == 0 ? "None" : v + "%");
            rows.Add(new OptionRow("Bullets and walls", 3, () => s.walls, i => s.walls = i, i => i == 0 ? "Walls stop them" : i == 1 ? "Through thin walls" : "Through all walls"));
        }
        Rules(); Ui.Button(c2, "All as usual", "ar-reset", () => { s.gravity = s.jump = s.speed = s.energy = s.heat = s.rate = s.heal = 100; s.walls = 0; Rules(); });
        Ui.Label(a, "One gun, chosen at the start and after every death. Rounds never run out, magazines do.", "dim small wrap ar-note mt16");         var keys = Ui.Box(c2, "ar-keys"); Ui.Key(keys, "C", "Slide while running, otherwise crouch"); Ui.Key(keys, "G", "Grenade"); Ui.Key(keys, "R", "Reload"); Ui.Key(keys, "Right mouse", "Aim"); Ui.Key(keys, "X", "Fire mode"); Ui.Key(keys, "Tab", "Score board"); var sar = Ui.Box(c2, "ar-keys"); Ui.Label(sar, "SAR-21", "dim mr10 ar-keyhead"); Ui.Key(sar, "L", "Laser"); Ui.Key(sar, "B", "Launcher"); Ui.Key(sar, "Wheel", "Its range"); Ui.Key(sar, "T", "Bayonet"); Tell(); Bots();
    }
    // everybody's figures; full: on a page, not over the running match
    void Board(VisualElement parent, bool full)
    {
        parent.Clear(); var wrap = Ui.Box(parent, full ? "cols ar-sheet" : "row ar-tables"); bool solo = Arena.Solo; for (int t = 0; t < (solo ? 1 : 2); t++)
        {
            var c = Ui.Box(wrap, "col card"); var l = new List<Arena.Fighter>(); foreach (var f in Arena.All) if (solo || f.team == t) l.Add(f); l.Sort((x, y) => x.kills != y.kills ? y.kills - x.kills : x.deaths - y.deaths); var h = Ui.Box(c, "row between mb16"); var n = Ui.Label(h, solo ? "Everybody" : t == 0 ? "Your side" : "Enemies", "h2"); if (!solo) { n.style.color = t == 0 ? Arena.Azure : Arena.Crimson; Ui.Label(h, Arena.Score[t].ToString(), "h1"); }
            void Row(string a, string b, string d, string e, string g, bool me, bool head) { var r = Ui.Box(c, head ? "ar-row ar-rowhead" : me ? "ar-row ar-me" : "ar-row"); Ui.Label(r, a, "ar-c1"); Ui.Label(r, b, "ar-c2"); Ui.Label(r, d, "ar-c3"); Ui.Label(r, e, "ar-c3"); Ui.Label(r, g, "ar-c3"); } bool flag = Arena.Mode == ArenaMode.Flag; Row("", "Level", "Kills", "Deaths", flag ? "Flags" : "Heads", false, true); foreach (var f in l) Row(f.name, f.Me ? "" : Arena.Name(f.bot.level), f.kills.ToString(), f.deaths.ToString(), (flag ? f.caps : f.heads).ToString(), f.Me, false);
        }
    }

    // ---------- during the match ----------
    void ArenaLive(Player p)
    {
        bool on = Arena.On; Ui.Show(aHud, on); hud.EnableInClassList("in-match", on); if (purseBox != null) Ui.Show(purseBox, !on); if (!on) { if (wasOn) { wasOn = false; Ui.Show(corner, true); Ui.Show(status, true); } return; } wasOn = true; float now = Time.unscaledTime; Ui.Show(radarBox, false); Ui.Show(sign, false); Ui.Show(prompt, false); Ui.Show(starRow, false); if (Ui.Root.panel == null) return;
        if (aLoad.style.display == DisplayStyle.Flex) { aFill.style.width = Length.Percent(Arena.Progress * 100f); return; } var me = Arena.Me; if (me == null || Arena.Map == null) return;
        bool film = ArenaFilm.Wide; Ui.Show(aFilm, film); aFilm.EnableInClassList("ar-wide", film); bool bare = ArenaFilm.On || Arena.Picking; Ui.Show(aTop, !bare); Ui.Show(aLow, !bare); Ui.Show(aFeed, !bare); Ui.Show(status, !bare); Ui.Show(corner, !bare); if (film) { Film(p, now); for (int i = 0; i < marks.Count; i++) Ui.Show(marks[i], false); Ui.Show(aDeath, false); Ui.Show(aBoard, false); aKill.style.opacity = aCallBox.style.opacity = 0f; return; }
        int sec = Mathf.Max(0, Mathf.CeilToInt(Arena.Left)); bool limit = Arena.Set.minutes > 0; if (sec != timeSeen) { timeSeen = sec; aTime.Set(sec / 60 + ":" + (sec % 60).ToString("00")); aTime.EnableInClassList("red", limit && sec <= 20); aMode.Set(Arena.Solo ? Arena.Set.Counted ? "Most kills, to " + Arena.Set.Goal : "Most kills" : Arena.Name(Arena.Mode) + ", to " + Arena.Set.Goal); }
        if (Arena.Solo) { int top = 0; foreach (var f in Arena.All) if (!f.Me) top = Mathf.Max(top, f.kills); Num(aBlue, me.kills); Num(aRed, top); } else { Num(aBlue, Arena.Score[0]); Num(aRed, Arena.Score[1]); }
        int hp = Mathf.CeilToInt(Mathf.Max(0f, p.body.Health)); if (hp != hpSeen) { hpSeen = hp; aHp.Set(hp.ToString()); aBar.MarkDirtyRepaint(); } int nd = Arena.Set.nades ? me.nades : 0; if (nd != nadeSeen) { nadeSeen = nd; aNades.Set(Arena.Set.nades ? nd + (nd == 1 ? " grenade" : " grenades") : ""); Ui.Show(aNadeKey, nd > 0); }
        aCallBox.style.opacity = Mathf.Clamp01((callTill - now) * 4f); aKill.style.opacity = Mathf.Clamp01((killTill - now) * 3f); if (now > mapT) { mapT = now + 0.05f; aMap.MarkDirtyRepaint(); }
        // who got whom
        int seen = 0; foreach (var n in Arena.Feed) if (Time.time - n.at < 7f) seen = seen * 31 + (int)(n.at * 100f); if (seen != feedSeen) { feedSeen = seen; aFeed.Clear(); foreach (var n in Arena.Feed) { if (Time.time - n.at >= 7f) continue; var r = Ui.Box(aFeed, "ar-news"); if (n.text != null) { var l = Ui.Label(r, n.text, ""); l.style.color = n.col; continue; } if (n.by != null) { var l = Ui.Label(r, n.by.name, ""); l.style.color = Tone(n.by); } Ui.Label(r, n.by == null ? "" : n.gun + (n.head ? ", head" : ""), "ar-with"); var v = Ui.Label(r, n.who.name + (n.by == null ? n.who.Me ? " fell" : " fell" : ""), ""); v.style.color = Tone(n.who); } }
        // struck down
        bool pick = Arena.Picking, dead = me.down && Arena.Live; Ui.Show(aDeath, dead && !pick); PickLive(pick, dead, me, now); if (dead && !pick) { aBy.Set(me.by != null ? me.by.name + (me.by.Me ? "" : " (" + Arena.Name(me.by.bot.level) + ")") + " got you with the " + (me.with != null ? me.with.name : "grenade") : "You fell"); int b = Mathf.Max(0, Mathf.CeilToInt(Arena.Wait - (Time.time - me.diedAt))); if (b != backSeen) { backSeen = b; aBack.Set("Back in " + b); } }
        var kb = Keyboard.current; bool board = kb != null && kb.tabKey.isPressed || DbgBoard; Ui.Show(aBoard, board); if (board && now > boardT) { boardT = now + 0.5f; Board(aBoard, false); }
        // names over the heads of one's own side, and the flags
        int m = 0; bare |= board; if (!bare && !Arena.Solo) foreach (var f in Arena.All) if (!f.Me && f.team == 0 && f.Up && !Carries(f)) Marker(p, ref m, f.At + Vector3.up * 2.05f, f.name, Arena.Azure, 0.95f); if (!bare) foreach (var b in Arena.Flags) if (b != null && b.with != me) Marker(p, ref m, b.At + Vector3.up * 2.9f, b.team == 0 ? b.away ? b.with != null ? "Your flag, taken" : "Your flag, dropped" : "Your flag" : b.with != null ? "Their flag, " + b.with.name : "Their flag", b.team == 0 ? Arena.Azure : Arena.Crimson, 1f); if (!bare && Arena.Flags[1] != null && Arena.Flags[1].with == me) Marker(p, ref m, Arena.Flags[0].home + Vector3.up * 2f, "Bring it here", Ui.Amber, 1f); for (; m < marks.Count; m++) Ui.Show(marks[m], false);
    }
    // ---------- the choice of the gun: one gun, large and turning, a clock that runs out, a heart that beats faster, and the moment it locks ----------
    static readonly string[] STATS = { "Damage", "Rate of fire", "Range", "Magazine", "Reload" };
    void BuildPick()
    {
        aPick = Ui.Box(aHud, "fill ar-choose"); aPulse = new Shade(Shade.From.Edges, Ui.A(Ui.Red, 0.75f), "fill"); aPulse.style.opacity = 0f; aPick.Add(aPulse); aGhost = Ui.Label(aPick, "", "ar-ghost"); aGunView = Ui.Box(aPick, "ar-gunview"); aPickHead = Ui.Label(aPick, "", "ar-pickhead"); aPickSec = Ui.Label(aPick, "", "ar-picksec");
        var l = Ui.Box(aPick, "ar-stats"); for (int i = 0; i < STATS.Length; i++) { var r = Ui.Box(l, "row between"); Ui.Label(r, STATS[i], "ar-statk"); aStatV[i] = Ui.Label(r, "", "ar-statv"); aStat[i] = Ui.Box(Ui.Box(l, "ar-stattrack"), "ar-statfill"); } aPickList = Ui.Box(aPick, "ar-foes"); var n = Ui.Box(aPick, "ar-pickname"); aPickName = Ui.Label(n, "", "ar-picktitle"); aPickKind = Ui.Label(n, "", "ar-pickkind"); var sr = Ui.Box(n, "row ar-sights"); Ui.Label(sr, "Q", "keycap"); for (int i = 0; i < aSights.Length; i++) { int o = i; aSights[i] = Ui.Button(sr, "", "ar-sight", () => Arena.Sight(o)); } Ui.Label(sr, "E", "keycap"); aUnderRow = Ui.Box(n, "row ar-sights"); Ui.Label(aUnderRow, "F", "keycap"); for (int i = 0; i < aUnder.Length; i++) { int u = i; aUnder[i] = Ui.Button(aUnderRow, GunAdds.Name(i), "ar-sight", () => Arena.Below(u)); }
        aLock = Ui.Label(aPick, "", "ar-lock"); aPickBar = Ui.Box(Ui.Box(aPick, "ar-picktrack"), "ar-pickfill"); Ui.Show(aPick, false);
    }
    void PickLive(bool pick, bool dead, Arena.Fighter me, float now)
    {
        if (pick != Ui_Shown(aPick)) { Ui.Show(aPick, pick); if (pick) { if (!arm) { arm = GunStage.Create(transform); arm.transform.position = new Vector3(40f, -300f, 0f); arm.Drama(); aGunView.style.backgroundImage = Background.FromRenderTexture(arm.Picture); } aimSeen = secSeen = sightSeen = underSeen = -1; lockSeen = false; aPick.RemoveFromClassList("ar-locked"); aPick.EnableInClassList("ar-again", dead); aPickHead.Set(dead ? me.by != null ? me.by.name + " got you with the " + (me.with != null ? me.with.name : "grenade") : "You fell" : "Choose your gun"); aPickList.Clear(); if (dead) { if (me.by != null) { var h = Ui.Label(aPickList, me.by.name, "ar-foename"); h.style.color = Arena.Crimson; Ui.Label(aPickList, Arena.Name(me.by.bot != null ? me.by.bot.level : BotLevel.Medium) + ", " + me.by.kills + (me.by.kills == 1 ? " kill" : " kills"), "ar-foe"); } } else { Ui.Label(aPickList, Arena.Solo ? "Everybody against you" : "Against you", "ar-foehead"); foreach (var f in Arena.All) if (!f.Me && Arena.Foe(me, f) && aPickList.childCount < 9) { var r = Ui.Box(aPickList, "row end"); Ui.Label(r, f.name, "ar-foename"); Ui.Label(r, Arena.Name(f.bot.level), "ar-foe"); } } } if (arm) arm.gameObject.SetActive(pick); }
        if (!pick) return; int g = Arena.Aim, so = Arena.Optic(g), un = Arena.Under(g); if (g != aimSeen || un != underSeen) { aUnderRow.style.visibility = GunAdds.Takes(Arena.Rack[g].model, GunAdds.LAUNCHER) ? Visibility.Visible : Visibility.Hidden; for (int i = 0; i < aUnder.Length; i++) aUnder[i].EnableInClassList("ar-sighton", i == un); arm.Below(un); if (g == aimSeen) arm.Sight(Arena.Rack[g], so, true); underSeen = un; } if (g != aimSeen || so != sightSeen) { string id = Arena.Rack[g].model; for (int i = 0; i < aSights.Length; i++) { bool can = GunSights.Takes(id, i); Ui.Show(aSights[i], can); if (can) { aSights[i].text = GunSights.Name(id, i); aSights[i].EnableInClassList("ar-sighton", i == so); } } bool many = GunSights.Takes(id, 1) || GunSights.Takes(id, 2); aSights[0].parent[0].style.visibility = aSights[0].parent[aSights.Length + 1].style.visibility = many ? Visibility.Visible : Visibility.Hidden; if (g == aimSeen) arm.Sight(Arena.Rack[g], so); sightSeen = so; aPickKind.Set(GunFacts.Kind(Arena.Rack[g]) + ", " + GunFacts.Plate(Arena.Rack[g], GunAdds.Rail(id, so))); } if (g != aimSeen)
        {
            aimSeen = g; var d = Arena.Rack[g]; arm.Swing(d, so); aGhost.Set(d.name.ToUpperInvariant()); aPickName.Set(d.name);  for (int i = 0; i < aGuns.childCount; i++) aGuns[i].EnableInClassList("ar-gunon", i == g); foreach (var e in new VisualElement[] { aPickName, aGhost, aGunView }) { e.AddToClassList("ar-slam"); e.schedule.Execute(() => e.RemoveFromClassList("ar-slam")).ExecuteLater(16); }
            var (dmg, far) = Arena.Force(d.model); float rpm = d.bolt ? 60f / (60f / d.rpm + 1.2f) : d.rpm, re = d.tube ? d.reload * d.mag : Human.ReloadTime(d, true, true); Bar(0, Mathf.Clamp01(dmg * d.pellets / 117f), Mathf.RoundToInt(dmg * d.pellets) + ""); Bar(1, Mathf.Clamp01(rpm / 900f), Mathf.RoundToInt(rpm) + " a minute"); Bar(2, Mathf.Clamp01(Mathf.Sqrt(far / 400f)), Mathf.RoundToInt(far) + " m"); Bar(3, Mathf.Clamp01(d.mag / 50f), d.mag + " rounds"); Bar(4, Mathf.Clamp01(1.25f - re / 4f), re.ToString("0.0") + " s");
        }
        arm.Turn(Time.unscaledDeltaTime); float left = Mathf.Max(0f, Arena.PickLeft), k = Mathf.Clamp01(left / Arena.PickAll); int s = Mathf.CeilToInt(left); if (s != secSeen) { secSeen = s; aPickSec.Set(s.ToString()); aPickSec.EnableInClassList("red", s <= 5); aPickBar.style.backgroundColor = s <= 5 ? Ui.Red : Ui.Amber; } aPickBar.style.width = Length.Percent(k * 100f);
        float beat = Mathf.Clamp01(1f - (now - Arena.Beat) / 0.35f); aPulse.style.opacity = beat * Mathf.Lerp(0.75f, 0.12f, k); float big = 1f + beat * Mathf.Lerp(0.16f, 0.03f, k); aPickSec.style.scale = new Scale(new Vector3(big, big, 1f)); if (Arena.Locked != lockSeen) { lockSeen = Arena.Locked; aPick.EnableInClassList("ar-locked", lockSeen); } aLock.Set(Arena.Locked ? "LOCKED IN" : "Space or click again: lock it in");
    }
    public static void PickOff() { if (I != null) I.PickLive(false, false, null, 0f); }   // the choice is over, whatever is shown next
    static bool Ui_Shown(VisualElement e) => e.style.display == DisplayStyle.Flex; void Bar(int i, float v, string s) { aStat[i].style.width = Length.Percent(v * 100f); aStatV[i].Set(s); }
    // the titles of the film: they come up out of nothing and drift apart a little; under each head who it is
    void Film(Player p, float now)
    {
        float k = Mathf.Clamp01((now - ArenaFilm.TitleT) / 0.6f), e = 1f - (1f - k) * (1f - k) * (1f - k), out1 = Mathf.Clamp01((now - ArenaFilm.TitleT) / 5f); aFilmBig.Set(ArenaFilm.Big); aFilmSub.Set(ArenaFilm.Sub); aFilmBig.style.opacity = e; aFilmSub.style.opacity = Mathf.Clamp01(k * 2f - 1f); aFilmBig.style.letterSpacing = 8f + 10f * e + 5f * out1; aFilmBig.style.translate = new Translate(0f, 18f * (1f - e));
        aFilmBig.style.color = ArenaFilm.Big == "VICTORY" ? Ui.Amber : ArenaFilm.Big == "DEFEAT" ? Ui.Red : ArenaFilm.Big == "YOUR SIDE" ? Arena.Azure : ArenaFilm.Big == "AGAINST YOU" ? Arena.Crimson : Ui.Text; var r = aFilm.contentRect; for (int i = 0; i < cards.Count; i++)
        {
            var l = cards[i]; if (i >= ArenaFilm.Cards.Count) { Ui.Show(l, false); continue; } var (f, s) = ArenaFilm.Cards[i]; if (!f.h) { Ui.Show(l, false); continue; } Vector3 v = p.cam.WorldToViewportPoint(f.At + Vector3.up * 0.42f); bool on = v.z > 0.5f && v.x > 0.02f && v.x < 0.98f; Ui.Show(l, on); if (!on) continue; l.Set(s); l.style.color = f.Me ? Ui.Amber : Ui.Text; l.style.opacity = Mathf.Clamp01((now - ArenaFilm.TitleT - 0.35f) * 3f); l.style.translate = new Translate(v.x * r.width - 130f, Mathf.Min((1f - v.y) * r.height, r.height * 0.80f));
        }
    }
    static bool Carries(Arena.Fighter f) { foreach (var b in Arena.Flags) if (b != null && b.with == f) return true; return false; }
    public static bool DbgBoard; static Color Tone(Arena.Fighter f) => f.Me ? Ui.Amber : Arena.Solo ? Ui.Text : f.Col;
    static void Num(Label l, int v) { string s = v < SMALL.Length ? SMALL[v] : v.ToString(); l.Set(s); } static readonly string[] SMALL = Small(); static string[] Small() { var a = new string[200]; for (int i = 0; i < a.Length; i++) a[i] = i.ToString(); return a; }
    readonly Vector2[] markAt = new Vector2[16];
    void Marker(Player p, ref int m, Vector3 at, string s, Color c, float a)
    {
        if (m >= marks.Count) return; var l = marks[m++]; Vector3 v = p.cam.WorldToViewportPoint(at); if (v.z < 0.5f) { Ui.Show(l, false); return; } Ui.Show(l, true); l.Set(s); l.style.color = Ui.A(Color.Lerp(c, Color.white, 0.55f), a); float mid = new Vector2((v.x - 0.5f) * 1.78f, v.y - 0.5f).magnitude, sight = p.ArtistOn && p.fp ? p.fp.AimAmount : BodyView.Ads; l.style.opacity = Mathf.Lerp(1f, Mathf.InverseLerp(0.13f, 0.24f, mid), sight) * (ScopeGlass.On ? 0f : 1f);   /* nothing is written over what he aims at */ var r = aHud.contentRect; var q = new Vector2(v.x * r.width, (1f - v.y) * r.height); /* names that would lie on top of each other stand one above the other */ for (int i = 0; i < m - 1; i++) if (Mathf.Abs(q.x - markAt[i].x) < 104f && Mathf.Abs(q.y - markAt[i].y) < 27f) { q.y = markAt[i].y - 28f; i = -1; } markAt[m - 1] = q; l.style.left = q.x; l.style.top = q.y;
    }
    // the arena from above, turned so that the player looks up; enemies only while they shoot or can be seen by somebody of his side
    void DrawArenaMap(Painter2D g, Rect r)
    {
        var map = Arena.Map; var p = Player.I; if (map == null || !p) return; g.fillColor = Ui.A(Ui.Ink, 0.80f); Draw.Rect(g, 0f, 0f, r.width, r.height); g.Fill(); float k = r.width / (map.open || map.Vast ? 78f : 46f), a = -p.Yaw * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a); Vector3 o = p.Where - ArenaMap.O; Vector2 mid = new Vector2(r.width * 0.5f, r.height * 0.6f);
        Vector2 T(float x, float z) { x -= o.x; z -= o.z; return mid + new Vector2(x * ca + z * sa, -(-x * sa + z * ca)) * k; } float R = r.width * 0.75f;
        g.fillColor = new Color(0.52f, 0.57f, 0.60f, 1f); foreach (var b in map.plan2) { var c = T(b.center.x, b.center.y); if ((c - mid).sqrMagnitude > R * R * 1.6f && b.width < 12f && b.height < 12f) continue; g.BeginPath(); g.MoveTo(Clip(T(b.xMin, b.yMin), r)); g.LineTo(Clip(T(b.xMin, b.yMax), r)); g.LineTo(Clip(T(b.xMax, b.yMax), r)); g.LineTo(Clip(T(b.xMax, b.yMin), r)); g.ClosePath(); g.Fill(); }
        foreach (var b in Arena.Flags) if (b != null) { var q = Clip(T(b.At.x, b.At.z - ArenaMap.O.z), r); g.fillColor = b.team == 0 ? Arena.Azure : Arena.Crimson; Draw.Rect(g, q.x - 6f, q.y - 6f, 12f, 12f); g.Fill(); }
        foreach (var f in Arena.All) { if (f.Me || !f.Up) continue; bool foe = Arena.Foe(Arena.Me, f); if (foe && !Spotted(f)) continue; Vector3 w = f.At - ArenaMap.O; var q = T(w.x, w.z); if (q.x < 4f || q.y < 4f || q.x > r.width - 4f || q.y > r.height - 4f) { if (foe) continue; q = Clip(q, r); } g.fillColor = foe ? Arena.Crimson : Arena.Azure; Draw.Dot(g, q, 5.5f); g.Fill(); }
        g.fillColor = Ui.Text; g.BeginPath(); g.MoveTo(mid + new Vector2(0f, -11f)); g.LineTo(mid + new Vector2(8f, 8f)); g.LineTo(mid + new Vector2(0f, 4f)); g.LineTo(mid + new Vector2(-8f, 8f)); g.ClosePath(); g.Fill();
    }
    static Vector2 Clip(Vector2 v, Rect r) => new Vector2(Mathf.Clamp(v.x, 0f, r.width), Mathf.Clamp(v.y, 0f, r.height));
    static bool Spotted(Arena.Fighter f) { for (int i = Arena.noises.Count - 1; i >= 0; i--) { var n = Arena.noises[i]; if (n.who == f && n.r > 40f && Time.time - n.t < 1.5f) return true; } return false; }
}
