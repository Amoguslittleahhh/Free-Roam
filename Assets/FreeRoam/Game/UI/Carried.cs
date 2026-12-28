using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

// The small print of the live display: which number key takes which gun, whether anybody can see that he is armed, health, shield piece by piece, stamina and hunger.
public partial class Hud
{
    const int CELLS = 9; VisualElement slotRow, sign; readonly VisualElement[] slotCell = new VisualElement[CELLS], slotPic = new VisualElement[CELLS]; readonly NumberLabel[] slotAmmo = new NumberLabel[CELLS]; readonly GunDef[] slotGun = new GunDef[CELLS]; VisualElement wheelHint; IconEl signEye; Label signText, signKey;
    PaintEl breath; float slotsTill; int slotAt = -1, slotCount = -1; int wheelUses; float signT, lastHunger = -1f, lastShield = -1f; int gearSeen = -1;

    void BuildCarried(VisualElement status, VisualElement hudIn)
    {
        slotRow = Ui.Box(status, "slots"); for (int i = 0; i < CELLS; i++) { var c = slotCell[i] = Ui.Box(slotRow, "slot"); Ui.Label(c, (i + 1).ToString(), "slot-key"); slotPic[i] = Ui.Box(c, "slot-pic center"); slotAmmo[i] = new NumberLabel(Ui.Label(c, "", "slot-ammo"), v => v < 0 ? "" : v.ToString()); Ui.Show(c, false); }
        Ui.Show(slotRow, false); wheelHint = Ui.Box(status, "row end chip"); Ui.Key(wheelHint, "Hold Q", "Weapon wheel"); Ui.Show(wheelHint, false); wheelUses = PlayerPrefs.GetInt("fr.wheeluses", 0);
        sign = Ui.Box(status, "row chip"); signEye = new IconEl(Ico.Eye, Ui.Amber, "s26 mr8"); sign.Add(signEye); signText = Ui.Label(sign, "", "sign-text"); signKey = Ui.Label(sign, "J", "keycap sign-key"); Ui.Show(sign, false);
        breath = new PaintEl("breath", DrawBreath); hudIn.Add(breath); Ui.Show(breath, false);
    }
    void WheelUsed() { if (wheelUses >= 2) return; wheelUses++; PlayerPrefs.SetInt("fr.wheeluses", wheelUses); }

    void Carried(Player p, float now)
    {
        bool foot = p.car == null; int n = Mathf.Min(CELLS, p.arms.slots.Count), at = p.arms.cur; if (at != slotAt || n != slotCount) { if (slotAt >= 0) slotsTill = now + 4f; slotAt = at; slotCount = n; }
        var kb = Keyboard.current; bool show = foot && n > 1 && !Phone.Up && (now < slotsTill || WheelOpen || kb != null && kb.altKey.isPressed); Ui.Show(slotRow, show);
        if (show) for (int i = 0; i < CELLS; i++)
            {
                Ui.Show(slotCell[i], i < n); if (i >= n) { slotGun[i] = null; continue; } var s = p.arms.slots[i];
                if (slotGun[i] != s.d) { slotGun[i] = s.d; slotPic[i].Clear(); SetGunPic(slotPic[i], s.d); if (s.d.melee) Ui.Label(slotPic[i], "Fists", "slot-fists"); }
                slotAmmo[i].Set(s.d.melee ? -1 : s.inMag + s.reserve); slotCell[i].EnableInClassList("slot-on", i == at);
            }
        Ui.Show(wheelHint, foot && n > 1 && wheelUses < 2 && !WheelOpen && !Phone.Up); if (now < signT) return; signT = now + 0.2f;
        // what others can see of his guns and armour
        bool any = foot && !Phone.Up && (Exposure.Now != Exposure.State.None || Exposure.Hidden); Ui.Show(sign, any); if (!any) return; bool seen = Exposure.Now >= Exposure.State.Handgun; signEye.Set(Exposure.Now == Exposure.State.None ? Ico.EyeOff : Ico.Eye, seen ? Ui.Red : Exposure.Now == Exposure.State.None ? Ui.Green : Ui.Amber); signText.Set(Exposure.Text); sign.EnableInClassList("chip-warn", seen); Ui.Show(signKey, seen || Exposure.Hidden);
    }

    // ---------- bars under the radar ----------
    // first line: health, and the shield with one field for every piece he wears; second line: stamina and hunger
    static readonly Gear.Wear[] order = { Gear.Wear.Head, Gear.Wear.Body, Gear.Wear.Legs, Gear.Wear.Feet };
    void DrawBars(Painter2D p, Rect r)
    {
        var pl = Player.I; if (pl == null) return; var g = pl.gear; const float H = 11f, I = 17f, GAP = 10f; float half = r.width * 0.56f, x2 = half + GAP, y2 = 21f, hp = Mathf.Clamp01(pl.body.Health / 100f);
        void Bar(float x, float y, float w, float v, Color c) { p.fillColor = Ui.A(Ui.Ink, 0.66f); Draw.Rect(p, x, y, w, H); p.Fill(); if (v <= 0.002f) return; p.fillColor = c; Draw.Rect(p, x, y, w * v, H); p.Fill(); }
        void Line(Ico icon, Color c, float x, float y, float w, float v) { Draw.Icon(p, icon, new Vector2(x, y - 3f), I, c); Bar(x + I + 6f, y, w - I - 6f, v, c); }
        Line(Ico.Heart, hp < 0.3f ? Ui.Red : Ui.Green, 0f, 4f, half, hp); float w2 = r.width - x2; float max = g.ShieldMax, from = x2 + I + 6f, wide = w2 - I - 6f; Draw.Icon(p, Ico.Shield, new Vector2(x2, 1f), I, max > 0f ? Ui.Blue : Ui.A(Ui.Text, 0.35f));
        if (max <= 0f) Bar(from, 4f, wide, 0f, Ui.Blue); else { int n = g.worn.Count; float room = wide - (n - 1) * 3f, x = from, min = 7f; float share = room - n * min; foreach (var k in order) { if (!g.worn.TryGetValue(k, out var a)) continue; float w = min + share * a.shield / max; Bar(x, 4f, w, a.left, a.left < 0.3f ? Ui.Red : Ui.Blue); x += w + 3f; } }
        Line(Ico.Run, pl.Stamina < 0.2f ? Ui.Red : Ui.Amber, 0f, y2 + 4f, half, pl.Stamina); Line(Ico.Food, g.hunger < 0.3f ? Ui.Red : new Color(0.93f, 0.62f, 0.38f), x2, y2 + 4f, w2, g.hunger);
    }
    // the same stamina, large, in the middle of the lower edge while he runs or gets his breath back
    void DrawBreath(Painter2D p, Rect r)
    {
        var pl = Player.I; if (pl == null) return; float v = Mathf.Clamp01(pl.Stamina); p.fillColor = Ui.A(Ui.Ink, 0.70f); Draw.Rect(p, 0f, 0f, r.width, r.height); p.Fill(); Color c = v < 0.2f ? Ui.Red : Ui.Amber; Draw.Icon(p, Ico.Run, new Vector2(8f, 4f), r.height - 8f, c); float x = r.height + 4f, w = r.width - x - 10f; p.fillColor = Ui.A(Ui.Text, 0.18f); Draw.Rect(p, x, 9f, w, r.height - 18f); p.Fill(); if (v < 0.004f) return; p.fillColor = c; Draw.Rect(p, x, 9f, w * v, r.height - 18f); p.Fill();
        p.fillColor = Ui.A(Ui.Ink, 0.55f); for (int i = 1; i < 4; i++) { Draw.Rect(p, x + w * i * 0.25f - 1f, 9f, 2f, r.height - 18f); p.Fill(); }
    }
    float breathGone;
    void Bars(Player p, float now)
    {
        var g = p.gear; bool run = p.car == null && p.body.Velocity.sqrMagnitude > 25f || p.Stamina < 0.5f; if (run && p.Stamina < 0.995f) breathGone = now + 0.8f; Ui.Show(breath, now < breathGone && p.car == null && !Game.Over && !Talking && !WheelOpen);
        if (Mathf.Abs(p.body.Health - lastHealth) < 0.4f && Mathf.Abs(p.body.Armor - lastShield) < 0.3f && Mathf.Abs(p.Stamina - lastStam) < 0.004f && Mathf.Abs(g.hunger - lastHunger) < 0.004f && gearSeen == g.version) return; lastHealth = p.body.Health; lastShield = p.body.Armor; lastStam = p.Stamina; lastHunger = g.hunger; gearSeen = g.version; bars.MarkDirtyRepaint(); breath.MarkDirtyRepaint();
    }
}
