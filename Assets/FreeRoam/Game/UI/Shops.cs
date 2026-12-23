using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// The gun store, the pause menu's weapons page (the same shelf, showing what you carry) and the hospital.
public partial class Hud
{
    VisualElement shopPage, shopBody, clinic, clinicBody; Label shopMoney; GunStage stage;
    static readonly (GunDef d, int rounds)[] stock = { (Guns.Glock, 34), (Guns.MP5, 60), (Guns.R870, 16), (Guns.AK, 60), (Guns.M16, 60), (Guns.SAR21, 60), (Guns.P90, 100), (Guns.AWM, 15) };
    const int VEST = 900; int shelf; bool selling; readonly List<Button> shelfRows = new List<Button>(); VisualElement facts, picture; Label vestText;

    void BuildShops(VisualElement parent)
    {
        shopPage = Ui.Box(parent, "fill page"); shopPage.pickingMode = PickingMode.Position; var head = Ui.Box(shopPage, "page-head"); Ui.Label(head, "Gun store", "page-title"); shopMoney = Ui.Label(head, "", "page-money");
        shopPage.Add(Lane("page-lane")); shopBody = Ui.Box(shopPage, "page-body"); var foot = Ui.Box(shopPage, "page-foot"); var k = Ui.Box(foot, "row"); Ui.Key(k, "Esc", "Leave"); Ui.Label(k, "Drag the weapon to turn it", "dim ml24"); Ui.Button(Ui.Box(foot, "row"), "Leave", "main", () => Show(Page.None));
        clinic = Ui.Box(parent, "fill center scrim"); clinic.pickingMode = PickingMode.Position; clinicBody = Ui.Box(clinic, "dialog");
    }

    void OpenShop() { shelf = 0; BuildArmoury(shopBody, true); }

    void BuildArmoury(VisualElement where, bool sell)
    {
        where.Clear(); selling = sell; shelfRows.Clear(); var p = Player.I;
        if (stage == null) stage = GunStage.Create(transform);
        var list = new ScrollView(ScrollViewMode.Vertical); list.AddToClassList("shelf"); list.horizontalScrollerVisibility = ScrollerVisibility.Hidden; where.Add(list);
        var guns = new List<GunDef>(); if (sell) foreach (var s in stock) guns.Add(s.d); else foreach (var s in p.arms.slots) if (!s.d.melee) guns.Add(s.d);
        if (guns.Count == 0) { list.RemoveFromHierarchy(); Ui.Label(where, "You carry no weapons. The gun store is marked on the map.", "empty-note"); return; }
        shelf = Mathf.Clamp(shelf, 0, guns.Count - 1 + (sell ? 1 : 0));
        for (int i = 0; i < guns.Count; i++) { int k = i; var d = guns[i]; var b = Ui.Button(list, "", "shelf-row", () => Pick(k, guns)); var pic = Ui.Box(b, "shelf-pic"); SetGunPic(pic, d); var t = Ui.Box(b, "grow"); Ui.Label(t, d.name, "shelf-name"); bool own = p.arms.slots.Exists(s => s.d == d); Ui.Label(t, sell ? (own ? "Owned" : "$" + d.price.ToString("N0")) : GunFacts.Calibre(d), own && sell ? "good" : "dim"); shelfRows.Add(b); }
        if (sell) { int k = guns.Count; var b = Ui.Button(list, "", "shelf-row", () => Pick(k, guns)); var pic = Ui.Box(b, "shelf-pic center"); pic.Add(new IconEl(Ico.Shield, Ui.Blue, "s34")); var t = Ui.Box(b, "grow"); Ui.Label(t, "Body armour", "shelf-name"); Ui.Label(t, "$" + VEST, "dim"); shelfRows.Add(b); }
        picture = Ui.Box(where, "stage"); picture.pickingMode = PickingMode.Position; picture.style.backgroundImage = Background.FromRenderTexture(stage.Picture); picture.AddManipulator(new Turner(stage)); vestText = Ui.Label(picture, "", "stage-note");
        facts = Ui.Box(where, "facts"); Pick(shelf, guns);
    }

    void Pick(int i, List<GunDef> guns)
    {
        shelf = i; for (int k = 0; k < shelfRows.Count; k++) shelfRows[k].EnableInClassList("shelf-on", k == i);
        var p = Player.I; shopMoney.text = "$" + p.Money.ToString("N0"); facts.Clear();
        if (i >= guns.Count)
        {   // the vest
            stage.gameObject.SetActive(false); picture.style.backgroundImage = new StyleBackground(StyleKeyword.None); vestText.text = "NIJ level IIIA soft vest"; Ui.Label(facts, "Body armour", "h1"); Ui.Label(facts, "Stops handgun rounds to the chest and back. Rifle rounds go through it, and each hit wears it down.", "dim wrap mb24");
            Fact("Condition", p.body.Armor.ToString("0") + "%", p.body.Armor / 100f); Ui.Box(facts, "grow"); bool full = p.body.Armor >= 99.5f;
            Buy(full ? "Already wearing a new vest" : "Buy a new vest", VEST, !full, () => p.body.Armor = 100f, guns); return;
        }
        var d = guns[i]; vestText.text = ""; stage.gameObject.SetActive(true); stage.Show(d); picture.style.backgroundImage = Background.FromRenderTexture(stage.Picture);
        var slot = p.arms.slots.Find(s => s.d == d); Ui.Label(facts, d.name, "h1"); Ui.Label(facts, GunFacts.Calibre(d) + ", " + GunFacts.Kind(d).ToLowerInvariant(), "dim"); Ui.Label(facts, GunFacts.Story(d), "wrap story");
        Fact("Energy", GunFacts.Energy(d).ToString("N0") + " J", Mathf.Sqrt(GunFacts.Energy(d) / 6600f)); Fact("Muzzle speed", d.v0.ToString("0") + " m/s", d.v0 / 1000f); Fact("Rate of fire", d.rpm.ToString("0") + " / min", d.rpm / 900f);
        Fact("Group at 100 m", GunFacts.GroupMm(d) >= 1000f ? (GunFacts.GroupMm(d) / 1000f).ToString("0.0") + " m" : GunFacts.GroupMm(d).ToString("0") + " mm", Mathf.Clamp01(1f - Mathf.Log10(GunFacts.GroupMm(d) / 25f) / 2.6f)); Fact("Magazine", d.mag + " rounds", d.mag / 50f); Fact("Reload", (d.tube ? d.reload * d.mag : d.reload).ToString("0.0") + " s", 1f - Mathf.Clamp01(((d.tube ? d.reload * d.mag : d.reload) - 1.5f) / 2.8f));
        Ui.Box(facts, "grow"); if (slot != null) Ui.Label(facts, "You have " + (slot.inMag + slot.reserve) + " rounds", "dim mb8");
        if (!selling) { int k = p.arms.slots.IndexOf(slot); bool held = p.arms.cur == k; var b = Ui.Button(facts, held ? "In your hands" : "Take in hand", "main wide", () => { p.Equip(k); Pick(i, guns); }); b.SetEnabled(!held && p.car == null); return; }
        int rounds = stock[i].rounds; if (slot != null) Buy("Buy " + rounds + " rounds", GunFacts.RoundPrice(d, rounds), true, () => p.arms.Give(d, rounds), guns); else Buy("Buy it with " + (rounds + d.mag) + " rounds", d.price, true, () => p.arms.Give(d, d.mag + rounds), guns);
    }
    void Fact(string k, string v, float bar) { var f = Ui.Box(facts, "fact"); var r = Ui.Box(f, "row between"); Ui.Label(r, k, "stat-k"); Ui.Label(r, v, "stat-v"); Ui.Box(Ui.Box(f, "fact-track"), "fact-fill").style.width = Length.Percent(Mathf.Clamp(bar, 0.03f, 1f) * 100f); }
    void Buy(string what, int price, bool can, System.Action give, List<GunDef> guns)
    {
        var p = Player.I; bool rich = p.Money >= price; if (can && !rich) Ui.Label(facts, "$" + (price - p.Money).ToString("N0") + " short", "bad mb8");
        var b = Ui.Button(facts, can ? what + " for $" + price.ToString("N0") : what, "main wide", () => { if (p.Money < price) { Ui.SndDeny(); return; } p.Money -= price; Stats.Spent += price; give(); Synth.Play2D(Synth.Reload(), 0.5f); int keep = shelf; BuildArmoury(shopBody, true); Pick(keep, guns); }); b.SetEnabled(can && rich);
    }

    // ---------- hospital ----------
    void OpenClinic()
    {
        var p = Player.I; clinicBody.Clear(); int hurt = Mathf.RoundToInt(100f - p.body.Health), cost = Mathf.CeilToInt((100f - p.body.Health) * 8f);
        var h = Ui.Box(clinicBody, "row mb16"); h.Add(new IconEl(Ico.Hospital, Ui.Red, "s34 mr10")); Ui.Label(h, "Hospital reception", "h1");
        Ui.Label(clinicBody, hurt < 1 ? "The doctor finds nothing wrong with you." : p.body.Health < 35f ? "You are badly hurt. The doctor can see you now." : "You are hurt. The doctor can see you now.", "wrap mb24"); facts = clinicBody; Fact("Health", p.body.Health.ToString("0") + "%", p.body.Health / 100f);
        var r = Ui.Box(clinicBody, "row end mt24"); Ui.Button(r, "Leave", "quiet", () => Show(Page.None));
        if (hurt < 1) return; bool rich = p.Money >= cost; var b = Ui.Button(r, "Get treated for $" + cost.ToString("N0"), "main", () => { p.Money -= cost; Stats.Spent += cost; p.body.Health = 100f; Toast("Treated and discharged", Note.Good); Show(Page.None); }); b.SetEnabled(rich);
        if (!rich) Ui.Label(clinicBody, "Treatment costs $" + cost.ToString("N0") + ". You have $" + p.Money.ToString("N0") + ".", "bad mt24");
    }
}

// turn the gun on show by dragging
public class Turner : PointerManipulator
{
    readonly GunStage stage; bool on; public Turner(GunStage s) { stage = s; }
    protected override void RegisterCallbacksOnTarget() { target.RegisterCallback<PointerDownEvent>(Down); target.RegisterCallback<PointerMoveEvent>(Move); target.RegisterCallback<PointerUpEvent>(Up); }
    protected override void UnregisterCallbacksFromTarget() { target.UnregisterCallback<PointerDownEvent>(Down); target.UnregisterCallback<PointerMoveEvent>(Move); target.UnregisterCallback<PointerUpEvent>(Up); }
    void Down(PointerDownEvent e) { on = true; target.CapturePointer(e.pointerId); }
    void Move(PointerMoveEvent e) { if (on) stage.Drag(e.deltaPosition); }
    void Up(PointerUpEvent e) { on = false; target.ReleasePointer(e.pointerId); }
}

// A small photo studio far below the city: the gun on show, three lamps and a camera that draws into the menu's picture. Runs only while such a page is open.
public class GunStage : MonoBehaviour
{
    public RenderTexture Picture; Transform turn, model; Camera cam; float yaw = 90f, pitch, idle; GunDef shown;
    public static GunStage Create(Transform parent)
    {
        var go = new GameObject("GunStage"); go.transform.SetParent(parent, false); go.transform.position = new Vector3(0f, -300f, 0f); var s = go.AddComponent<GunStage>();
        s.Picture = new RenderTexture(1200, 900, 24, RenderTextureFormat.ARGB32) { name = "gun on show" }; s.turn = new GameObject("turntable").transform; s.turn.SetParent(go.transform, false);
        s.cam = new GameObject("lens").AddComponent<Camera>(); s.cam.transform.SetParent(go.transform, false); s.cam.targetTexture = s.Picture; s.cam.fieldOfView = 24f; s.cam.nearClipPlane = 0.05f; s.cam.farClipPlane = 8f; s.cam.clearFlags = CameraClearFlags.SolidColor; s.cam.backgroundColor = new Color32(19, 26, 29, 255); s.cam.cullingMask = 1 << Human.LAYER;
        void Lamp(Vector3 p, Color c, float i) { var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(go.transform, false); l.transform.localPosition = p; l.type = LightType.Point; l.range = 6f; l.color = c; l.intensity = i; l.shadows = LightShadows.None; }
        Lamp(new Vector3(-1.1f, 1.3f, -1.2f), new Color(1f, 0.95f, 0.88f), 5f); Lamp(new Vector3(1.4f, 0.5f, -0.9f), new Color(0.75f, 0.86f, 1f), 2.2f); Lamp(new Vector3(0.2f, 1.1f, 1.3f), new Color(1f, 0.8f, 0.55f), 4f);
        return s;
    }
    public void Show(GunDef d)
    {
        if (shown == d && model) return; shown = d; if (model) Destroy(model.gameObject); model = Guns.Model(d, turn, out _); model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity; yaw = 100f; pitch = 0f; idle = 0f; turn.localRotation = Quaternion.identity;
        var b = new Bounds(); bool any = false; foreach (var r in model.GetComponentsInChildren<Renderer>()) { if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; } }
        model.localPosition = -(b.center - turn.position); float half = Mathf.Max(b.extents.z, b.extents.x); cam.transform.localPosition = new Vector3(0f, half * 0.18f, -(half * 1.25f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / (Picture.width / (float)Picture.height) + 0.12f)); cam.transform.LookAt(turn.position); Turn(0f);
    }
    public void Drag(Vector2 d) { yaw -= d.x * 0.35f; pitch = Mathf.Clamp(pitch - d.y * 0.25f, -50f, 50f); idle = 3f; }
    public void Turn(float dt) { idle -= dt; if (idle < 0f) { yaw += dt * 14f; pitch = Mathf.MoveTowards(pitch, 0f, dt * 12f); } turn.localRotation = Quaternion.Euler(pitch, yaw, 0f); }
    void OnDestroy() { if (Picture) { cam.targetTexture = null; Picture.Release(); Destroy(Picture); } }
}
