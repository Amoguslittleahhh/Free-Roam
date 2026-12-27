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
    VisualElement listPage, listBody, talk, talkAnswers, goal; Label listTitle, listSub, listMoney, talkName, talkLine, goalText; VisualElement goalFill, goalTrack;
    Func<List<Offer>> listOffers; Action listClosed; (string label, Action pick)[] answers; Action talkClosed; Transform talkWith;
    public static bool Talking => I != null && I.answers != null;

    void BuildDialogue(VisualElement pagesIn, VisualElement hudIn)
    {
        listPage = Ui.Box(pagesIn, "fill page"); listPage.pickingMode = PickingMode.Position; var head = Ui.Box(listPage, "page-head"); listTitle = Ui.Label(head, "", "page-title"); listMoney = Ui.Label(head, "", "page-money"); listPage.Add(Lane("page-lane"));
        listSub = Ui.Label(listPage, "", "list-sub wrap"); var sc = new ScrollView(ScrollViewMode.Vertical); sc.AddToClassList("list-scroll"); sc.horizontalScrollerVisibility = ScrollerVisibility.Hidden; listPage.Add(sc); listBody = Ui.Box(sc, "list-grid");
        var foot = Ui.Box(listPage, "page-foot"); Ui.Key(Ui.Box(foot, "row"), "Esc", "Leave"); Ui.Button(Ui.Box(foot, "row"), "Leave", "main", () => Show(Page.None)); Ui.Show(listPage, false);
        talk = Ui.Box(hudIn, "talk"); talkName = Ui.Label(talk, "", "talk-name"); talkLine = Ui.Label(talk, "", "talk-line wrap"); talkAnswers = Ui.Box(talk, "talk-answers"); Ui.Show(talk, false);
        goal = Ui.Box(hudIn, "goal"); goalText = Ui.Label(goal, "", "goal-text shadow wrap"); goalTrack = Ui.Box(goal, "goal-track"); goalFill = Ui.Box(goalTrack, "goal-fill"); Ui.Show(goal, false);
    }
    // a page of things to pick; the list is asked for again after every pick, so prices, stock and money stay right
    public static void List(string title, string subtitle, Func<List<Offer>> offers, Action closed = null) { if (I == null) return; I.listTitle.text = title; I.listSub.text = subtitle ?? ""; I.listOffers = offers; I.listClosed = closed; I.Show(Page.List); I.FillList(); }
    void FillList()
    {
        listBody.Clear(); listMoney.text = "$" + Player.I.Money.ToString("N0"); if (listOffers == null) return;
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
        if (I == null) return; I.talkWith = who; I.talkName.text = name ?? ""; I.talkLine.text = line; I.talkAnswers.Clear(); I.answers = answers.Length > 0 ? answers : null; I.talkTill = Time.unscaledTime + 2.5f + line.Length * 0.05f;
        for (int i = 0; i < answers.Length; i++) Ui.Key(I.talkAnswers, (i + 1).ToString(), answers[i].label); Ui.Show(I.talk, true);
    }
    public static void EndTalk() { if (I == null) return; I.answers = null; I.talkWith = null; Ui.Show(I.talk, false); I.talkTill = 0f; }
    float talkTill;
    void TickTalk(Player p, Keyboard kb)
    {
        if (talk.style.display == DisplayStyle.None) return; if (Game.Over) { EndTalk(); return; }
        if (answers == null) { if (Time.unscaledTime > talkTill) EndTalk(); return; }
        if (talkWith && (talkWith.position - p.transform.position).sqrMagnitude > 16f) { EndTalk(); return; } if (kb == null) return;
        var keys = new[] { kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key, kb.digit5Key }; for (int i = 0; i < answers.Length && i < keys.Length; i++) if (keys[i].wasPressedThisFrame) { var a = answers[i]; EndTalk(); Ui.SndOk(); a.pick?.Invoke(); return; }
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
