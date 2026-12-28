using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// What the phone looks like (Life/Phone.cs says what is on it), and the small instruments of the jobs: the orders of a shift, the viewfinder of the camera, the line of the fishing rod.
public partial class Hud
{
    // ---------- the phone ----------
    class PhoneRow { public VisualElement box, texts; public Label key, text, sub, right; public IconEl icon; }
    VisualElement phone, phoneList, phoneChip; Label phoneTitle, phoneClock, phoneFoot, phoneChipText; readonly PhoneRow[] phoneRows = new PhoneRow[Phone.ROWS]; int chipShown = -1;
    void BuildPhone(VisualElement hudIn, VisualElement statusIn)
    {
        phone = Ui.Box(hudIn, "phone"); var head = Ui.Box(phone, "row between phone-head"); phoneTitle = Ui.Label(head, "", "phone-title"); phoneClock = Ui.Label(head, "", "dim small"); phoneList = Ui.Box(phone, "phone-list");
        for (int i = 0; i < phoneRows.Length; i++)
        {
            var r = phoneRows[i] = new PhoneRow { box = Ui.Box(phoneList, "phone-row") }; r.key = Ui.Label(r.box, (i + 1).ToString(), "keycap phone-key"); r.icon = new IconEl(Ico.None, Ui.Amber, "s26 mr10"); r.box.Add(r.icon); r.texts = Ui.Box(r.box, "grow"); var top = Ui.Box(r.texts, "row between"); r.text = Ui.Label(top, "", "phone-text"); r.right = Ui.Label(top, "", "phone-right"); r.sub = Ui.Label(r.texts, "", "phone-sub wrap");
        }
        var foot = Ui.Box(phone, "row between phone-foot"); phoneFoot = Ui.Label(foot, "", "dim small"); Ui.Key(foot, "Tab", "Put away"); Ui.Show(phone, false);
        phoneChip = Ui.Box(statusIn, "row end chip"); phoneChip.Add(new IconEl(Ico.Mail, Ui.Green, "s22 mr8")); phoneChipText = Ui.Label(phoneChip, "", "sign-text"); Ui.Label(phoneChip, "Tab", "keycap sign-key"); Ui.Show(phoneChip, false);
    }
    public static void PhoneShow(bool on) { if (I == null || I.phone == null) return; Ui.Show(I.phone, on); if (on) I.phone.EnableInClassList("phone-car", Player.I && Player.I.car); }
    public static void PhoneDraw(string title, List<Phone.Line> lines, int first, int at, bool deep)
    {
        if (I == null || I.phone == null) return; I.phoneTitle.Set(title); I.phoneClock.Set(DayNight.Clock);
        for (int i = 0; i < I.phoneRows.Length; i++)
        {
            var r = I.phoneRows[i]; int k = first + i; bool on = k < lines.Count; Ui.Show(r.box, on); if (!on) continue; var l = lines[k]; bool can = l.pick != null; Ui.Show(r.key, can); Ui.Show(r.icon, l.icon != Ico.None); r.icon.Set(l.icon, l.tint ?? Ui.Amber); Ui.Show(r.text.parent, !string.IsNullOrEmpty(l.text)); r.text.Set(l.text ?? ""); r.right.Set(l.right ?? ""); Ui.Show(r.sub, !string.IsNullOrEmpty(l.sub)); r.sub.Set(l.sub ?? "");
            r.box.EnableInClassList("phone-on", k == at && can); r.box.EnableInClassList("phone-off", l.off); r.box.EnableInClassList("phone-plain", string.IsNullOrEmpty(l.text));
        }
        int n = I.phoneRows.Length; I.phoneFoot.Set((deep ? "Backspace: back" : "") + (lines.Count > n ? (deep ? ".  " : "") + (first + 1) + " to " + Mathf.Min(lines.Count, first + n) + " of " + lines.Count + ", arrow keys" : "")); PhoneShow(true);
    }
    void PhoneSign() { int n = Phone.Up || Game.Over ? 0 : Phone.Unread; if (n == chipShown) return; chipShown = n; Ui.Show(phoneChip, n > 0); if (n > 0) phoneChipText.Set(n == 1 ? "1 new message" : n + " new messages"); }

    // ---------- a shift: orders come in, number keys serve them ----------
    class RushCard { public VisualElement box, bar; public Label head, text; }
    VisualElement rush, rushKeys; Label rushTitle, rushScore; readonly RushCard[] rushCards = new RushCard[RushGame.SHOWN]; NumberLabel rushTime; readonly Label[] rushKey = new Label[RushGame.KEYS];
    void BuildRush(VisualElement hudIn)
    {
        rush = Ui.Box(hudIn, "rush"); var head = Ui.Box(rush, "row between"); rushTitle = Ui.Label(head, "", "talk-name"); rushScore = Ui.Label(head, "", "sign-text"); rushTime = new NumberLabel(Ui.Label(head, "", "rush-time"), v => v + " s"); var row = Ui.Box(rush, "row rush-row");
        for (int i = 0; i < rushCards.Length; i++) { var c = rushCards[i] = new RushCard { box = Ui.Box(row, "rush-card") }; c.head = Ui.Label(c.box, "", "dim small"); c.text = Ui.Label(c.box, "", "rush-text wrap"); c.bar = Ui.Box(Ui.Box(c.box, "rush-track"), "rush-fill"); }
        rushKeys = Ui.Box(rush, "row rush-keys"); for (int i = 0; i < rushKey.Length; i++) { var k = Ui.Key(rushKeys, (i + 1).ToString(), " "); rushKey[i] = k.Q<Label>(null, "key-what"); } Ui.Show(rush, false);
    }
    // the whole panel; called when something on it has changed
    public static void RushDraw(RushGame g)
    {
        if (I == null) return; Ui.Show(I.rush, g != null); if (g == null) return; I.rushTitle.Set(g.title); I.rushScore.Set("Done " + g.served + (g.missed + g.wrong > 0 ? ", mistakes " + (g.missed + g.wrong) : "") + (g.streak >= 5 ? ", " + g.streak + " in a row" : ""));
        for (int i = 0; i < I.rushKey.Length; i++) { bool on = i < g.keys.Length; Ui.Show(I.rushKey[i].parent, on); if (on) I.rushKey[i].Set(g.keys[i]); }
        for (int i = 0; i < I.rushCards.Length; i++) { var c = I.rushCards[i]; bool on = i < g.line.Count; c.box.style.visibility = on ? Visibility.Visible : Visibility.Hidden; if (!on) continue; var t = g.line[i]; c.head.Set(t.head); c.text.Set(t.text); c.box.EnableInClassList("rush-first", i == 0); }
    }
    public static void RushBars(RushGame g) { if (I == null || g == null) return; I.rushTime.Set(Mathf.CeilToInt(g.left)); for (int i = 0; i < I.rushCards.Length && i < g.line.Count; i++) { float k = Mathf.Clamp01(g.line[i].left / g.line[i].life); var b = I.rushCards[i].bar; b.style.scale = new Scale(new Vector3(k, 1f, 1f)); b.EnableInClassList("rush-late", k < 0.3f); } }

    // ---------- the camera ----------
    PaintEl finder; Label finderText; VisualElement flash; float flashA, finderGood; bool finderOn;
    void BuildFinder(VisualElement hudIn) { finder = new PaintEl("fill", DrawFinder); hudIn.Add(finder); finderText = Ui.Label(finder, "", "finder-text shadow"); flash = Ui.Box(hudIn, "fill flash"); flash.style.opacity = 0f; Ui.Show(finder, false); }
    public static void Finder(bool on, string text = null, float good = 0f)
    {
        if (I == null) return; if (on != I.finderOn) { I.finderOn = on; Ui.Show(I.finder, on); } if (!on) return; I.finderText.Set(text ?? ""); if (Mathf.Abs(good - I.finderGood) > 0.02f) { I.finderGood = good; I.finder.MarkDirtyRepaint(); I.finderText.style.color = good > 0.75f ? Ui.Green : good > 0.4f ? Ui.Amber : Ui.Text; }
    }
    public static void Flash() { if (I == null) return; I.flashA = 0.85f; }
    void DrawFinder(Painter2D p, Rect r)
    {   // four corners, a third grid, and a bar for the quality
        float w = r.width * 0.62f, h = r.height * 0.70f, x = r.center.x - w * 0.5f, y = r.center.y - h * 0.5f, a = 56f; p.lineCap = LineCap.Butt; p.strokeColor = Ui.A(Ui.Text, 0.9f); p.lineWidth = 5f; void L(float x0, float y0, float x1, float y1, float x2, float y2) { p.BeginPath(); p.MoveTo(new Vector2(x0, y0)); p.LineTo(new Vector2(x1, y1)); p.LineTo(new Vector2(x2, y2)); p.Stroke(); }
        L(x, y + a, x, y, x + a, y); L(x + w - a, y, x + w, y, x + w, y + a); L(x, y + h - a, x, y + h, x + a, y + h); L(x + w - a, y + h, x + w, y + h, x + w, y + h - a); p.strokeColor = Ui.A(Ui.Text, 0.16f); p.lineWidth = 1.5f; for (int i = 1; i < 3; i++) { p.BeginPath(); p.MoveTo(new Vector2(x + w * i / 3f, y)); p.LineTo(new Vector2(x + w * i / 3f, y + h)); p.Stroke(); p.BeginPath(); p.MoveTo(new Vector2(x, y + h * i / 3f)); p.LineTo(new Vector2(x + w, y + h * i / 3f)); p.Stroke(); }
        float bw = 300f, bx = r.center.x - bw * 0.5f, by = y + h + 22f; p.fillColor = Ui.A(Ui.Ink, 0.66f); Draw.Rect(p, bx, by, bw, 10f); p.Fill(); p.fillColor = finderGood > 0.75f ? Ui.Green : finderGood > 0.4f ? Ui.Amber : Ui.Red; Draw.Rect(p, bx, by, bw * Mathf.Max(0.02f, finderGood), 10f); p.Fill();
    }

    // ---------- the rod ----------
    PaintEl reel; float reelPull, reelIn; bool reelOn;
    void BuildReel(VisualElement hudIn) { reel = new PaintEl("reel", DrawReel); hudIn.Add(reel); Ui.Show(reel, false); }
    public static void Reel(bool on, float pull = 0f, float done = 0f) { if (I == null) return; if (on != I.reelOn) { I.reelOn = on; Ui.Show(I.reel, on); } if (!on || Mathf.Abs(pull - I.reelPull) + Mathf.Abs(done - I.reelIn) < 0.004f) return; I.reelPull = pull; I.reelIn = done; I.reel.MarkDirtyRepaint(); }
    void DrawReel(Painter2D p, Rect r)
    {   // above: the strain on the line, best between the marks; below: how near the fish is
        p.fillColor = Ui.A(Ui.Ink, 0.72f); Draw.Rect(p, 0f, 0f, r.width, r.height); p.Fill(); float x = 16f, w = r.width - 32f; p.fillColor = Ui.A(Ui.Text, 0.16f); Draw.Rect(p, x, 14f, w, 14f); p.Fill(); p.fillColor = Ui.A(Ui.Green, 0.35f); Draw.Rect(p, x + w * 0.25f, 14f, w * 0.5f, 14f); p.Fill();
        p.fillColor = reelPull > 0.85f || reelPull < 0.1f ? Ui.Red : reelPull > 0.25f && reelPull < 0.75f ? Ui.Green : Ui.Amber; Draw.Rect(p, x + w * Mathf.Clamp01(reelPull) - 4f, 8f, 8f, 26f); p.Fill(); p.fillColor = Ui.A(Ui.Text, 0.16f); Draw.Rect(p, x, 44f, w, 8f); p.Fill(); p.fillColor = Ui.Amber; Draw.Rect(p, x, 44f, w * Mathf.Clamp01(reelIn), 8f); p.Fill();
    }
    void Instruments(float dt) { if (flashA > 0f || flash.style.opacity.value > 0f) { flashA = Mathf.MoveTowards(flashA, 0f, dt * 3.2f); flash.style.opacity = flashA; } PhoneSign(); }
}
