using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// The counter: a shelf on the left, the thing itself in the middle (a gun turning under lamps, or the player wearing what is for sale), its figures and what one can do with it on the right.
// Used by dealers, outfitters, clothes shops, and by the pause menu's weapons page. What is on the shelf comes from Trade.
public partial class Hud
{
    public class Deal { public string label, note; public int cents; public bool can = true, small; public Action act; }   // one button; cents: what it costs, 0 = nothing
    public class Ware
    {
        public string name, sub, title, line, story = ""; public bool good; public GunDef gun; public Ico icon = Ico.Info; public GearLook.Set? wear;
        public readonly List<(string k, string v, float bar)> facts = new List<(string, string, float)>(); public readonly List<Deal> deals = new List<Deal>(); public void Fact(string k, string v, float bar) => facts.Add((k, v, bar));
    }
    VisualElement shopPage, shopBody, shopTabs; Label shopMoney, shopTitle, shopSub; GunStage stage; string[] shopNames; Func<int, List<Ware>> shopStock; int shopTab;
    int shelf; ScrollView shelfList; readonly List<Button> shelfRows = new List<Button>(); VisualElement facts, picture; IconEl pictureIcon; Label stageNote; List<Ware> wares;

    void BuildShops(VisualElement parent)
    {
        shopPage = Ui.Box(parent, "fill page"); shopPage.pickingMode = PickingMode.Position; var head = Ui.Box(shopPage, "page-head"); shopTitle = Ui.Label(head, "", "page-title"); shopMoney = Ui.Label(head, "", "page-money");
        shopPage.Add(Lane("page-lane")); var bar = Ui.Box(shopPage, "row between shop-bar"); shopTabs = Ui.Box(bar, "row"); shopSub = Ui.Label(bar, "", "dim"); shopBody = Ui.Box(shopPage, "page-body"); var foot = Ui.Box(shopPage, "page-foot"); var k = Ui.Box(foot, "row"); Ui.Key(k, "Esc", "Leave"); Ui.Key(k, "Q", ""); Ui.Key(k, "E", "Change shelf"); Ui.Label(k, "Drag the picture to turn it", "dim ml24"); Ui.Button(Ui.Box(foot, "row"), "Leave", "main", () => Show(Page.None));
    }

    // opens a counter; stock(i) is asked for section i again after every deal, so prices, stock and money stay right
    public static void Counter(string title, string[] sections, Func<int, List<Ware>> stock, int section = 0, string sub = null)
    {
        if (I == null || Game.Over) return; I.shopNames = sections; I.shopStock = stock; I.shopTab = section; I.shelf = 0; I.shopTitle.text = title; I.shopSub.text = sub ?? ""; if (Open == Page.Guns) I.OpenShop(); else I.Show(Page.Guns);
    }
    void OpenShop() { if (shopStock == null) return; TabRow(shopTabs, shopNames, shopTab, i => { shopTab = i; shelf = 0; OpenShop(); }); shopMoney.text = Purse.S((int)Math.Min(int.MaxValue, Purse.Have)); BuildShelf(shopBody, shopStock(shopTab), "Nothing here today"); }
    void TabRow(VisualElement row, string[] names, int on, Action<int> pick) { row.Clear(); Ui.Show(row, names != null && names.Length > 1); if (names == null) return; for (int i = 0; i < names.Length; i++) { int k = i; var b = Ui.Button(row, names[i], "tab tab-small", () => pick(k)); b.EnableInClassList("tab-on", i == on); } }

    void BuildShelf(VisualElement where, List<Ware> list, string empty)
    {
        where.Clear(); shelfRows.Clear(); wares = list; if (stage == null) stage = GunStage.Create(transform);
        if (list.Count == 0) { stage.gameObject.SetActive(false); Ui.Label(where, empty, "empty-note"); return; }
        shelf = Mathf.Clamp(shelf, 0, list.Count - 1); shelfList = new ScrollView(ScrollViewMode.Vertical); shelfList.AddToClassList("shelf"); shelfList.horizontalScrollerVisibility = ScrollerVisibility.Hidden; where.Add(shelfList);
        for (int i = 0; i < list.Count; i++)
        {
            int k = i; var w = list[i]; var b = Ui.Button(shelfList, "", "shelf-row", () => PickWare(k)); var pic = Ui.Box(b, "shelf-pic center"); if (w.gun != null) SetGunPic(pic, w.gun); else pic.Add(new IconEl(w.icon, w.good ? Ui.Green : Ui.Amber, "s34"));
            var t = Ui.Box(b, "grow"); Ui.Label(t, w.name, "shelf-name"); Ui.Label(t, w.sub ?? "", w.good ? "good shelf-sub" : "dim shelf-sub"); shelfRows.Add(b);
        }
        picture = Ui.Box(where, "stage"); picture.pickingMode = PickingMode.Position; picture.AddManipulator(new Turner(stage)); pictureIcon = new IconEl(Ico.None, Ui.A(Ui.Text, 0.5f), "stage-icon"); picture.Add(pictureIcon); stageNote = Ui.Label(picture, "", "stage-note"); facts = Ui.Box(where, "facts"); PickWare(shelf); var row = shelfRows[shelf]; shelfList.schedule.Execute(() => { if (row.panel != null) shelfList.ScrollTo(row); });
    }
    void PickWare(int i)
    {
        shelf = i; for (int k = 0; k < shelfRows.Count; k++) shelfRows[k].EnableInClassList("shelf-on", k == i); var w = wares[i]; facts.Clear(); bool shown = w.gun != null || w.wear.HasValue; stage.gameObject.SetActive(shown); if (w.gun != null) stage.Show(w.gun); else if (w.wear.HasValue) stage.Dress(w.wear.Value);
        picture.style.backgroundImage = shown ? Background.FromRenderTexture(stage.Picture) : new StyleBackground(StyleKeyword.None); pictureIcon.Set(shown ? Ico.None : w.icon, Ui.A(Ui.Text, 0.5f)); stageNote.text = ""; Ui.Label(facts, w.title ?? w.name, "h1"); if (!string.IsNullOrEmpty(w.line)) Ui.Label(facts, w.line, "dim wrap"); if (!string.IsNullOrEmpty(w.story)) Ui.Label(facts, w.story, "wrap story"); foreach (var (k, v, bar) in w.facts) Fact(facts, k, v, bar);
        Ui.Box(facts, "grow"); foreach (var d in w.deals)
        {
            var q = d; bool rich = Purse.Can(q.cents); var b = Ui.Button(facts, q.label, (q.small ? "" : "main ") + "wide deal", () => { if (!Purse.Can(q.cents)) { Ui.SndDeny(); return; } q.act?.Invoke(); if (Open == Page.Guns) OpenShop(); else if (Open == Page.Pause) SetTab(tab); }); b.SetEnabled(q.can && rich); string note = q.can && !rich ? Purse.S((int)(q.cents - Purse.Have)) + " short" : q.note; if (!string.IsNullOrEmpty(note)) Ui.Label(facts, note, (q.can && !rich ? "bad" : "dim") + " small wrap deal-note");
        }
    }
    static void Fact(VisualElement to, string k, string v, float bar) { var f = Ui.Box(to, "fact"); var r = Ui.Box(f, "row between"); Ui.Label(r, k, "stat-k"); Ui.Label(r, v, "stat-v"); Ui.Box(Ui.Box(f, "fact-track"), "fact-fill").style.width = Length.Percent(Mathf.Clamp(bar, 0.03f, 1f) * 100f); }

    // the pause menu's weapons page: the same shelf with what he carries
    List<Ware> OwnGuns()
    {
        var o = new List<Ware>(); var p = Player.I; for (int i = 0; i < p.arms.slots.Count; i++) { var s = p.arms.slots[i]; if (s.d.melee) continue; int k = i; bool held = p.arms.cur == i; var w = Trade.GunWare(s.d); w.sub = "Key " + (i + 1) + ", " + s.inMag + " / " + s.reserve; w.good = held; w.deals.Add(new Deal { label = held ? "In your hands" : "Take in hand", note = "You have " + (s.inMag + s.reserve) + " rounds", can = !held && p.car == null, act = () => p.Equip(k) }); o.Add(w); }
        return o;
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

// A small photo studio far below the city: the gun on show or the player trying something on, three lamps and a camera that draws into the menu's picture. Runs only while such a page is open.
public class GunStage : MonoBehaviour
{
    public RenderTexture Picture; Transform turn, model, person; Camera cam; float yaw = 90f, pitch, idle; GunDef shown; GearLook.Dressing dressing; readonly List<(Light l, Vector3 at, float power)> lamps = new List<(Light, Vector3, float)>();
    public static GunStage Create(Transform parent)
    {
        var go = new GameObject("GunStage"); go.transform.SetParent(parent, false); go.transform.position = new Vector3(0f, -300f, 0f); var s = go.AddComponent<GunStage>();
        s.Picture = new RenderTexture(1200, 900, 24, RenderTextureFormat.ARGB32) { name = "gun on show" }; s.turn = new GameObject("turntable").transform; s.turn.SetParent(go.transform, false);
        s.cam = new GameObject("lens").AddComponent<Camera>(); s.cam.transform.SetParent(go.transform, false); s.cam.targetTexture = s.Picture; s.cam.fieldOfView = 24f; s.cam.nearClipPlane = 0.05f; s.cam.farClipPlane = 8f; s.cam.clearFlags = CameraClearFlags.SolidColor; s.cam.backgroundColor = new Color32(19, 26, 29, 255); s.cam.cullingMask = 1 << Human.LAYER;
        void Lamp(Vector3 p, Color c, float i) { var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(go.transform, false); l.transform.localPosition = p; l.type = LightType.Point; l.range = 6f; l.color = c; l.intensity = i; l.shadows = LightShadows.None; s.lamps.Add((l, p, i)); }
        Lamp(new Vector3(-1.1f, 1.3f, -1.2f), new Color(1f, 0.95f, 0.88f), 5f); Lamp(new Vector3(1.4f, 0.5f, -0.9f), new Color(0.75f, 0.86f, 1f), 2.2f); Lamp(new Vector3(0.2f, 1.1f, 1.3f), new Color(1f, 0.8f, 0.55f), 4f);
        return s;
    }
    // for the choice before a match: no background, little light from the front, hard edges from behind; each new gun swings in fast and comes to rest
    float spin; int optic, under; public void Below(int u) => under = u; public void Drama()
    {
        cam.backgroundColor = Color.clear; cam.allowHDR = false; Picture.Release(); Picture.width = 1600; Picture.height = 700; Picture.Create(); cam.ResetAspect(); foreach (var (l, _, _) in lamps) Destroy(l.gameObject); lamps.Clear();
        void Lamp(Vector3 p, Color c, float i) { var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.localPosition = p; l.type = LightType.Point; l.range = 6f; l.color = c; l.intensity = i; l.shadows = LightShadows.None; lamps.Add((l, p, i)); }
        Lamp(new Vector3(-0.9f, 1.2f, 0.9f), new Color(1f, 0.62f, 0.24f), 11f); Lamp(new Vector3(1.2f, 0.9f, 0.8f), new Color(0.45f, 0.70f, 1f), 9f); Lamp(new Vector3(0.1f, 0.7f, -1.5f), new Color(1f, 0.96f, 0.9f), 4.2f);
    }
    public void Swing(GunDef d, int sight) { if (sight != optic) { optic = sight; shown = null; } Show(d); yaw = 250f; spin = -620f; idle = 0f; Turn(0f); }
    void Room(float size) { foreach (var (l, at, power) in lamps) { l.transform.localPosition = at * size; l.intensity = power * size * size * 0.8f; l.range = 6f * size; } }   // a person needs the lamps further away, and stronger
    public void Show(GunDef d)
    {
        if (person) person.gameObject.SetActive(false); Room(1f); if (shown == d && model) { if (!model.gameObject.activeSelf) { model.gameObject.SetActive(true); yaw = 100f; pitch = 0f; } Frame(); return; } shown = d; if (model) Destroy(model.gameObject); model = Guns.Model(d, turn, out var info, optic, under); if (optic != 0 && info != null) GunSights.Mount(model, info, d.model, optic); model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity; yaw = 100f; pitch = 0f; idle = 0f; Frame();
    }
    public void Sight(GunDef d, int sight, bool anew = false) { if (sight == optic && shown == d && !anew) return; optic = sight; shown = null; float y = yaw, s = spin; Show(d); yaw = y; spin = s; Turn(0f); }   // the same gun with something else on top
    void Frame()
    {
        turn.localRotation = Quaternion.identity; model.localPosition = Vector3.zero; var b = new Bounds(); bool any = false; foreach (var r in model.GetComponentsInChildren<Renderer>()) { if (!r.enabled || !r.gameObject.activeInHierarchy) continue; if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; } }
        model.localPosition = -(b.center - turn.position); float half = Mathf.Max(b.extents.z, b.extents.x, b.extents.y * 1.05f * Picture.width / Picture.height);   /* a pistol is as tall as it is long */ cam.transform.localPosition = new Vector3(0f, half * 0.18f, -(half * 1.25f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / (Picture.width / (float)Picture.height) + 0.12f)); cam.transform.LookAt(turn.position); Turn(0f);
    }
    // the player as he would look in these things
    public void Dress(GearLook.Set s)
    {
        if (model) model.gameObject.SetActive(false);
        if (!person)
        {
            var pf = Resources.Load<GameObject>("People/Remy"); if (!pf) return; person = Instantiate(pf, turn, false).transform; person.localPosition = new Vector3(0f, -0.90f, 0f); foreach (var t in person.GetComponentsInChildren<Transform>()) t.gameObject.layer = Human.LAYER;
            if (person.TryGetComponent<Animator>(out var an)) { an.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("People/People"); an.applyRootMotion = false; GearLook.Scale(person, an); an.updateMode = AnimatorUpdateMode.UnscaledTime; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
            dressing = new GearLook.Dressing(person); yaw = 180f; pitch = 0f;
        }
        if (!person.gameObject.activeSelf) { person.gameObject.SetActive(true); yaw = 180f; pitch = 0f; } dressing.Wear(s); Room(2.2f); idle = 2.5f; cam.transform.localPosition = new Vector3(0f, 0.06f, -4.85f); cam.transform.localRotation = Quaternion.identity; Turn(0f);
    }
    public void Drag(Vector2 d) { yaw -= d.x * 0.35f; pitch = Mathf.Clamp(pitch - d.y * 0.25f, person && person.gameObject.activeSelf ? -12f : -50f, person && person.gameObject.activeSelf ? 12f : 50f); idle = 3f; }
    public void Turn(float dt) { if (spin != 0f) { yaw += spin * dt; spin = Mathf.MoveTowards(spin, 0f, 1280f * dt); } idle -= dt; if (idle < 0f) { yaw += dt * 14f; pitch = Mathf.MoveTowards(pitch, 0f, dt * 12f); } turn.localRotation = Quaternion.Euler(pitch, yaw, 0f); }
    void OnDestroy() { dressing?.Off(); if (Picture) { cam.targetTexture = null; Picture.Release(); Destroy(Picture); } }
}
