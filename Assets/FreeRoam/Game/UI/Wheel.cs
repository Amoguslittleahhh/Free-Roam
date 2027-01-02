using UnityEngine;
using UnityEngine.UIElements;

// The weapon wheel: hold Q, push the mouse toward a gun, let go. Every gun has its fixed place, so the hand learns the direction; time runs slow meanwhile.
public partial class Hud
{
    VisualElement wheel; PaintEl wheelArt; Label wName, wAmmo, wNote; readonly VisualElement[] wPic = new VisualElement[Guns.All.Length]; readonly Label[] wCount = new Label[Guns.All.Length], wKey = new Label[Guns.All.Length];
    Vector2 stick; int wPick = -1; readonly int[] wSlot = new int[Guns.All.Length]; const float R1 = 372f, R0 = 168f; static float Step => 360f / Guns.All.Length;

    void BuildWheel(VisualElement parent)
    {
        wheel = Ui.Box(parent, "wheel"); wheelArt = new PaintEl("fill", DrawWheel); wheel.Add(wheelArt);
        for (int i = 0; i < Guns.All.Length; i++)
        {
            float a = (i * Step - 90f) * Mathf.Deg2Rad, r = (R0 + R1) * 0.5f; var o = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            var cell = Ui.Box(wheel, "wheel-cell"); cell.style.left = 400f + o.x - 80f; cell.style.top = 400f + o.y - 50f;
            wPic[i] = Ui.Box(cell, "wheel-pic"); if (Guns.All[i].melee) Ui.Label(wPic[i], "Fists", "wheel-fists"); else SetGunPic(wPic[i], Guns.All[i]); var under = Ui.Box(cell, "row"); wKey[i] = Ui.Label(under, "", "keycap wheel-key"); wCount[i] = Ui.Label(under, "", "wheel-count shadow");
        }
        var mid = Ui.Box(wheel, "wheel-mid"); wName = Ui.Label(mid, "", "wheel-name"); wAmmo = Ui.Label(mid, "", "wheel-ammo"); wNote = Ui.Label(mid, "", "wheel-note"); Ui.Show(wheel, false);
    }

    public static void OpenWheel()
    {
        var p = Player.I; if (I == null || p == null || WheelOpen || MenuOpen || Game.Over || p.car) return;
        WheelOpen = true; I.stick = Vector2.zero; I.wPick = -1; if (p.fp) p.fp.WheelOpen = true;
        for (int i = 0; i < Guns.All.Length; i++)
        {
            int k = p.arms.slots.FindIndex(s => s.d == Guns.All[i]); I.wSlot[i] = k; I.wPic[i].style.opacity = k >= 0 ? 1f : 0.13f; Ui.Show(I.wKey[i], k >= 0 && k < CELLS); I.wKey[i].text = (k + 1).ToString();
            I.wCount[i].text = k < 0 || Guns.All[i].melee ? "" : (p.arms.slots[k].inMag + p.arms.slots[k].reserve).ToString(); if (k == p.arms.cur) I.Pick(i, p);
        }
        Ui.Show(I.wheel, true); I.wheelArt.MarkDirtyRepaint(); I.SetClock();
    }
    public static void CloseWheel(bool take)
    {
        if (!WheelOpen || I == null) return; WheelOpen = false; Ui.Show(I.wheel, false); var p = Player.I; if (p && p.fp) p.fp.WheelOpen = false;
        if (take) I.WheelUsed(); if (take && p && I.wPick >= 0 && I.wSlot[I.wPick] >= 0) p.Equip(I.wSlot[I.wPick]); I.SetClock();
    }
    public static void WheelMove(Vector2 mouse) { if (I != null) I.stick = Vector2.ClampMagnitude(I.stick + mouse, 160f); }

    void TickWheel(Player p)
    {
        if (stick.magnitude < 45f) return;
        int i = Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(stick.x, stick.y) * Mathf.Rad2Deg, 360f) / Step) % Guns.All.Length; if (i != wPick) { Pick(i, p); Ui.SndMove(); }
    }
    void Pick(int i, Player p)
    {
        wPick = i; var d = Guns.All[i]; int k = wSlot[i]; wName.text = d.name; wheelArt.MarkDirtyRepaint();
        if (k < 0) { wAmmo.text = ""; wNote.text = "Not carried"; return; }
        var s = p.arms.slots[k]; wAmmo.text = d.melee ? "" : s.inMag + " / " + s.reserve; wNote.text = d.melee ? "Bare hands" : GunFacts.Calibre(d) + (d.auto ? ", automatic" : d.burst ? ", burst" : d.bolt ? ", bolt action" : d.tube ? ", pump action" : ", semi-automatic");
    }
    void DrawWheel(Painter2D p, Rect r)
    {
        var c = r.center; p.lineCap = LineCap.Butt; float mid = (R0 + R1) * 0.5f, w = R1 - R0;
        for (int i = 0; i < Guns.All.Length; i++)
        {
            float a = i * Step - 90f; bool on = i == wPick, have = wSlot[i] >= 0; p.strokeColor = Ui.A(Ui.Ink, on ? 0.97f : have ? 0.90f : 0.72f); p.lineWidth = w; Draw.ArcLine(p, c, mid, a - Step * 0.5f + 0.7f, a + Step * 0.5f - 0.7f);
            if (on) { p.strokeColor = have ? Ui.Amber : Ui.A(Ui.Text, 0.4f); p.lineWidth = 7f; Draw.ArcLine(p, c, R1 + 7f, a - Step * 0.5f + 0.7f, a + Step * 0.5f - 0.7f); }
        }
        p.fillColor = Ui.A(Ui.Ink, 0.95f); Draw.Dot(p, c, R0 - 8f); p.Fill();
        if (stick.magnitude > 20f) { var d = new Vector2(stick.x, -stick.y).normalized; p.strokeColor = Ui.Amber; p.lineWidth = 4f; p.BeginPath(); p.MoveTo(c + d * (R0 - 24f)); p.LineTo(c + d * (R0 - 10f)); p.Stroke(); }
    }
}

// Figures a buyer would compare, all from the published data the bullets are flown with.
public static class GunFacts
{
    public static string Calibre(GunDef d) => d.cal switch { "9mm" => "9 x 19 mm", "556" => "5.56 x 45 mm", "762" => "7.62 x 39 mm", "338" => ".338 Lapua Magnum", "12ga" => "12 gauge", "57" => "5.7 x 28 mm", _ => "" };
    public static float Energy(GunDef d) => 0.5f * d.bulletKg * d.v0 * d.v0 * d.pellets;   // joules at the muzzle, all pellets together
    public static float GroupMm(GunDef d) => d.spreadRad * 2f * 100000f;                    // the circle its rounds fall in at 100 m
    // without its magazine, as the maker states it (sources: Docs/GUN_SPECS.md)
    public static float Kilos(GunDef d) => d.model switch { "glock17" => 0.63f, "mp5" => 2.9f, "sar21" => 4.0f, "m16a4" => 3.4f, "ak47" => 3.47f, "r870" => 3.2f, "awm" => 6.9f, "p90" => 2.8f, _ => 0f };
    public static string Plate(GunDef d, bool rail = false) => Calibre(d) + ", " + Mathf.RoundToInt(d.v0) + " m/s, " + (rail ? 3.6f : Kilos(d)).ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture) + " kg";
    public static string Kind(GunDef d) => d.auto ? "Automatic" : d.burst ? "Three-round burst" : d.bolt ? "Bolt action" : d.tube ? "Pump action" : "Semi-automatic";
    public static string Story(GunDef d) => d.model switch
    {
        "glock17" => "The service pistol most of the world's police carry. Light, plain, 17 rounds.",
        "mp5" => "A closed-bolt submachine gun: gentle to shoot and precise for a 9 mm.",
        "r870" => "A pump shotgun. Nine heavy pellets, devastating up close, wide of the mark beyond 40 m.",
        "ak47" => "Hits hard and kicks hard. Loose tolerances keep it running in any weather.",
        "m16a4" => "A flat-shooting rifle that fires in threes and reaches far down a street.",
        "sar21" => "Singapore's own bullpup: a full-length barrel in a short rifle, with a 1.5x scope built in.",
        "p90" => "Fifty small, fast rounds lying flat on top of a very short gun.",
        "awm" => "A long-range bolt rifle. One round, very far, very accurately.",
        _ => ""
    };
}
