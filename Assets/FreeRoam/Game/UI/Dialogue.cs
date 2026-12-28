using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

// Simple building blocks for everything that sells, asks or tells: a page with a list of offers, a conversation at the bottom of the screen (answered with the number keys, the game goes on),
// the line that says what to do next, and a cut to black with something happening in the dark.
public partial class Hud
{
    public class Offer { public string name, note, price; public Ico icon = Ico.Info; public Color? tint; public Texture2D pic; public bool enabled = true; public Action pick; public bool close; }
    VisualElement listPage, listBody, listTabs, talk, talkAnswers, goal, form, formBody; Label listTitle, listSub, listMoney, talkName, talkLine, goalText; VisualElement goalFill, goalTrack;
    Func<List<Offer>> listOffers; Action listClosed; (string label, Action pick)[] answers; Transform talkWith;
    public static bool Asking => I != null && I.answers != null;   // somebody waits for an answer
    static int heldFrame = -1; public static void HoldKeys() => heldFrame = Time.frameCount;   // the key that gave the last answer or put the phone away does not draw a gun in the same frame
    public static bool Talking => Asking || Phone.Up || RushGame.On || heldFrame == Time.frameCount;   // the number keys are taken: no gun is drawn with them, and nobody starts a conversation

    void BuildDialogue(VisualElement pagesIn, VisualElement hudIn)
    {
        listPage = Ui.Box(pagesIn, "fill page"); listPage.pickingMode = PickingMode.Position; var head = Ui.Box(listPage, "page-head"); listTitle = Ui.Label(head, "", "page-title"); listMoney = Ui.Label(head, "", "page-money"); listPage.Add(Lane("page-lane"));
        listTabs = Ui.Box(listPage, "row list-tabs"); listSub = Ui.Label(listPage, "", "list-sub wrap"); var sc = new ScrollView(ScrollViewMode.Vertical); sc.AddToClassList("list-scroll"); sc.horizontalScrollerVisibility = ScrollerVisibility.Hidden; listPage.Add(sc); listBody = Ui.Box(sc, "list-grid");
        var foot = Ui.Box(listPage, "page-foot"); Ui.Key(Ui.Box(foot, "row"), "Esc", "Leave"); Ui.Button(Ui.Box(foot, "row"), "Leave", "main", () => Show(Page.None)); Ui.Show(listPage, false);
        form = Ui.Box(pagesIn, "fill center scrim"); form.pickingMode = PickingMode.Position; formBody = Ui.Box(form, "dialog form"); Ui.Show(form, false);
        talk = Ui.Box(talkSlot, "talk"); talkName = Ui.Label(talk, "", "talk-name"); talkLine = Ui.Label(talk, "", "talk-line wrap"); talkAnswers = Ui.Box(talk, "talk-answers"); Ui.Show(talk, false);
        goal = Ui.Box(hudIn, "goal"); goalText = Ui.Label(goal, "", "goal-text shadow wrap"); goalTrack = Ui.Box(goal, "goal-track"); goalFill = Ui.Box(goalTrack, "goal-fill"); Ui.Show(goal, false);
    }
    // a page of things to pick; the list is asked for again after every pick, so prices, stock and money stay right
    public static void List(string title, string subtitle, Func<List<Offer>> offers, Action closed = null) { if (I == null) return; I.TabRow(I.listTabs, null, 0, null); I.listNames = null; I.listTitle.text = title; I.listSub.text = subtitle ?? ""; I.listOffers = offers; I.listClosed = closed; I.Show(Page.List); I.FillList(); }
    // tabs over the list that was just opened (call right after List); pick opens the list again with the other section
    public static void Sections(string[] names, int on, Action<int> pick) { if (I == null || Open != Page.List) return; I.listNames = names; I.listTab = on; I.listPick = pick; I.TabRow(I.listTabs, names, on, pick); }
    string[] listNames; int listTab; Action<int> listPick;

    // A paper that has to be answered: a bill, a charge sheet. Rows with amounts, their sum, a note, and what one can do about it. Esc picks 'escape'.
    public class Choice { public string label, note; public bool enabled = true, quiet; public Action pick; }
    public class Paper { public Ico icon; public Color tint; public string title, sub, total, note; public List<(string, int)> rows; public int sum, escape; public List<Choice> picks; }
    Paper paper; public static bool Unattended => Hands;   // nobody sits at it (a test): papers are answered by themselves
    public static void Form(Paper p)
    {
        if (I == null) return; I.paper = null; if (Open == Page.Form) I.Show(Page.None); I.paper = p; I.Show(Page.Form); if (Open != Page.Form) { I.paper = null; p.picks[p.escape].pick?.Invoke(); return; }
        var b = I.formBody; b.Clear(); var h = Ui.Box(b, "row mb8"); h.Add(new IconEl(p.icon, p.tint, "s34 mr10")); Ui.Label(h, p.title, "h1 grow"); Ui.Label(h, p.sub, "dim"); b.Add(Lane("page-lane form-lane"));
        var rows = new ScrollView(ScrollViewMode.Vertical); rows.AddToClassList("form-rows"); rows.horizontalScrollerVisibility = ScrollerVisibility.Hidden; b.Add(rows); foreach (var (k, v) in p.rows) { var r = Ui.Box(rows, "stat form-row"); Ui.Label(r, k, "stat-k"); Ui.Label(r, (v < 0 ? "-$" : "$") + Mathf.Abs(v).ToString("N0"), v < 0 ? "stat-v good" : "stat-v"); }
        var t = Ui.Box(b, "row between form-total"); Ui.Label(t, p.total, "h2"); Ui.Label(t, "$" + p.sum.ToString("N0"), "h2"); if (!string.IsNullOrEmpty(p.note)) Ui.Label(b, p.note, "dim wrap mb16");
        for (int i = 0; i < p.picks.Count; i++) { int k = i; var c = p.picks[i]; var e = Ui.Button(b, "", "choice", () => Answer(k)); Ui.Label(e, c.label, "choice-name"); if (!string.IsNullOrEmpty(c.note)) Ui.Label(e, c.note, "dim small wrap"); e.SetEnabled(c.enabled); }
    }
    // the window is closed over an open paper: it counts as answered the way Esc would (or a bill would be gone with the window)
    public static void Default() { if (I == null || I.paper == null) return; var p = I.paper; I.paper = null; try { p.picks[p.escape].pick?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }
    static void Answer(int i) { if (I == null || I.paper == null) return; var p = I.paper; I.paper = null; I.Show(Page.None); p.picks[i].pick?.Invoke(); }

    void FillList()
    {
        listBody.Clear(); listMoney.text = Purse.S((int)Math.Min(int.MaxValue, Purse.Have)); if (listOffers == null) return;
        foreach (var o in listOffers())
        {
            var b = Ui.Button(listBody, "", "offer", () => { o.pick?.Invoke(); if (o.close) Show(Page.None); else if (Open == Page.List) FillList(); }); var pic = Ui.Box(b, "offer-pic center"); if (o.pic) pic.style.backgroundImage = new StyleBackground(o.pic); else pic.Add(new IconEl(o.icon, o.tint ?? Ui.Amber, "s34"));
            var t = Ui.Box(b, "grow offer-text"); Ui.Label(t, o.name, "offer-name"); if (!string.IsNullOrEmpty(o.note)) Ui.Label(t, o.note, "dim small wrap"); if (!string.IsNullOrEmpty(o.price)) Ui.Label(b, o.price, "offer-price"); b.SetEnabled(o.enabled);
        }
    }
    void LeaveList() { var c = listClosed; listClosed = null; listOffers = null; c?.Invoke(); }

    // somebody says something; answers are picked with 1-4. Walking away (4 m) ends it. No answers: the line goes by itself.
    public static void Talk(Transform who, string name, string line, params (string label, Action pick)[] answers)
    {
        if (I == null) return; if (answers.Length > 0) Phone.Close(); I.talkWith = who; I.talkName.text = name ?? ""; I.talkLine.text = line; I.talkAnswers.Clear(); I.answers = answers.Length > 0 ? answers : null; I.talkTill = Time.unscaledTime + 2.5f + line.Length * 0.05f;
        for (int i = 0; i < answers.Length; i++) Ui.Key(I.talkAnswers, (i + 1).ToString(), answers[i].label); Ui.Show(I.talk, true);
    }
    public static void EndTalk() { if (I == null) return; if (I.answers != null) HoldKeys(); I.answers = null; I.talkWith = null; Ui.Show(I.talk, false); I.talkTill = 0f; }
    float talkTill;
    void TickTalk(Player p, Keyboard kb)
    {
        if (talk.style.display == DisplayStyle.None) return; if (Game.Over) { EndTalk(); return; }
        if (answers == null) { if (Time.unscaledTime > talkTill) EndTalk(); return; }
        if (talkWith && (talkWith.position - p.transform.position).sqrMagnitude > 16f) { EndTalk(); return; } if (kb == null) return;
        for (int i = 0; i < answers.Length && i < 6; i++) if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { var a = answers[i]; EndTalk(); Ui.SndOk(); a.pick?.Invoke(); return; }
    }

    // what to do next (a job, the tutorial); null takes it away. progress: 0..1, below zero = no bar
    public static void Goal(string text, float progress = -1f) { if (I == null) return; Ui.Show(I.goal, !string.IsNullOrEmpty(text)); if (string.IsNullOrEmpty(text)) return; I.goalText.Set(text); Ui.Show(I.goalTrack, progress >= 0f); if (progress >= 0f) I.goalFill.style.width = Length.Percent(Mathf.Clamp01(progress) * 100f); }

    // black, then what happens in the dark, then the picture again
    public static void Fade(Action inTheDark, float dark = 0.25f)
    {
        if (I == null) { inTheDark?.Invoke(); return; } var f = I.fader; f.AddToClassList("fader-out"); f.style.opacity = 1f; fading = true;
        f.schedule.Execute(() => { FrameGen.Cut(); inTheDark?.Invoke(); }).ExecuteLater(260); f.schedule.Execute(() => { f.style.opacity = 0f; fading = false; }).ExecuteLater(260 + (long)(dark * 1000f));
    }
    static bool fading; public static bool Fading => fading;   // the player stands still meanwhile
}
