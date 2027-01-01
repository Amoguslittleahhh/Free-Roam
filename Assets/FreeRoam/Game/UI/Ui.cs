using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

// The interface's foundation: one UI Toolkit panel laid out for 1920 x 1080 and scaled to any window, the typefaces, the colours, small element builders and the menu sounds.
// The look is the wayfinding of the city itself: DIN lettering, round line badges and station strips as on the MRT, enamel street signs, block numbers, the light boxes of a hawker centre. Sodium amber is what one can do or where one is going.
// Sizes: 18 (small print), 20, 22 (text), 26, 32, 44, 64, 96. Distances: multiples of 4. Corners: 8 (keys, chips), 14 (plates), 24 (sheets), round (badges). Everything moves in 0.2 s and eases out. All styles are in Resources/UI/Game.uss.
public static class Ui
{
    // what a colour means is the same everywhere
    public static readonly Color Ink = C(0x0C1114), Text = C(0xF4F6F2), Amber = C(0xFFB42E), Red = C(0xFF5A4C), Blue = C(0x62A8FF), Green = C(0x5FDC94),
        Dim = C(0xB4C0BF), Faint = C(0x7E8E8D), Plate1 = C(0x10171A), Plate2 = C(0x1A2327), Plate3 = C(0x263237), Line = C(0x33424A),
        Money = C(0x92EDAD), Stamina = C(0xFFD84D), Hunger = C(0xFF9B52), Boost = C(0xC9F23C), Creative = C(0xC895FF), Transit = C(0xE278B0), Street = C(0x0B5D3B), Paper = C(0xF5F1E6), PaperInk = C(0x1C2326);
    static Color C(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    public static Color A(Color c, float a) { c.a = a; return c; }
    public static bool Bright(Color c) => c.r * 0.30f + c.g * 0.59f + c.b * 0.11f > 0.52f;      // dark figures stand on it, not white ones
    public static Color On(Color c) => Bright(c) ? Ink : Color.white;

    public static UIDocument Doc; public static PanelSettings Panel; public static VisualElement Root;
    static AudioSource snd; static AudioClip move, ok, back, deny, card, coin; static readonly Dictionary<int, Texture2D> soft = new Dictionary<int, Texture2D>(); static FontDefinition display; static bool hasDisplay;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Doc = null; Panel = null; Root = null; snd = null; move = ok = back = deny = card = coin = null; soft.Clear(); hasDisplay = false; }

    public static VisualElement Create(GameObject host)
    {
        Panel = ScriptableObject.CreateInstance<PanelSettings>(); Panel.name = "Game UI";
        Panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/Base");
        Panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; Panel.referenceResolution = new Vector2Int(1920, 1080); Panel.screenMatchMode = PanelScreenMatchMode.Expand;
        Panel.sortingOrder = 100;
        Doc = host.AddComponent<UIDocument>(); Doc.panelSettings = Panel;
        Root = Doc.rootVisualElement; Root.styleSheets.Add(Resources.Load<StyleSheet>("UI/Game")); Root.AddToClassList("root"); Root.pickingMode = PickingMode.Ignore;
        SetFont();
        snd = host.AddComponent<AudioSource>(); snd.spatialBlend = 0f; snd.ignoreListenerPause = true; snd.playOnAwake = false;
        // short, dry tones; "ok" is the card held to the reader at a station gate
        move = Blip("ui_move", 0.028f, 1320f, 1320f, 0.22f); ok = Blip("ui_ok", 0.085f, 1046f, 1396f, 0.42f); back = Blip("ui_back", 0.085f, 784f, 523f, 0.40f); deny = Blip("ui_deny", 0.14f, 196f, 175f, 0.6f); card = Blip("ui_card", 0.16f, 659f, 988f, 0.30f); coin = Blip("ui_coin", 0.12f, 1568f, 2093f, 0.24f);
        return Root;
    }

    // DIN lettering comes with Windows as Bahnschrift: one cut for text, a heavier and narrower one for figures and headings. Other systems fall back to their own plain sans
    static void SetFont()
    {
        var text = Face(("Bahnschrift", "SemiBold"), ("Bahnschrift", "Regular"), ("Bahnschrift", ""), ("DIN Alternate", "Bold"), ("Segoe UI", "Semibold"), ("Segoe UI", "Regular"), ("Helvetica Neue", "Regular"), ("Arial", "Regular"));
        if (text == null) return; FontName = text.name; Root.style.unityFontDefinition = FontDefinition.FromSDFFont(text);
        var big = Face(("Bahnschrift", "Bold SemiCondensed"), ("Bahnschrift", "SemiBold SemiCondensed"), ("Bahnschrift SemiCondensed", "Bold"), ("Bahnschrift SemiBold SemiConden", "Regular"), ("Bahnschrift", "Bold"), ("DIN Condensed", "Bold")); if (big != null) { display = FontDefinition.FromSDFFont(big); hasDisplay = true; DisplayName = big.name; }
    }
    static FontAsset Face(params (string family, string style)[] tries)
    {
        foreach (var (family, style) in tries) { FontAsset fa = null; try { fa = FontAsset.CreateFontAsset(family, style, 90); } catch (Exception) { } if (fa == null) continue; fa.name = family + " " + style; return fa; }
        return null;
    }
    public static string FontName = "default", DisplayName = "none";

    static AudioClip Blip(string name, float secs, float f0, float f1, float gain)
    {
        const int SR = 44100; int n = (int)(secs * SR); var d = new float[n]; float ph = 0f;
        for (int i = 0; i < n; i++) { float t = i / (float)n; ph += 2f * Mathf.PI * (t < 0.45f ? f0 : f1) / SR; d[i] = (Mathf.Sin(ph) + 0.18f * Mathf.Sin(ph * 2f)) * gain * Mathf.Min(1f, i / 90f) * (1f - t) * (1f - t); }
        var c = AudioClip.Create(name, n, 1, SR, false); c.SetData(d, 0); return c;
    }
    static void Play(AudioClip c, float v) { if (snd && c) snd.PlayOneShot(c, v); }
    public static void SndMove() => Play(move, 0.22f);
    public static void SndOk() => Play(ok, 0.35f);
    static AudioClip tick, ding, fell; public static void SndHit(bool head, bool kill) { if (!tick) { tick = Blip("ui_hit", 0.045f, 1250f, 900f, 0.5f); ding = Blip("ui_head", 0.16f, 2350f, 2350f, 0.45f); fell = Blip("ui_kill", 0.20f, 520f, 780f, 0.6f); } Play(head ? ding : tick, head ? 0.45f : 0.55f); if (kill) Play(fell, 0.5f); }
    public static void SndBack() => Play(back, 0.35f);
    public static void SndDeny() => Play(deny, 0.5f);
    public static void SndCard() => Play(card, 0.16f);   // a card slides in
    public static void SndCoin() => Play(coin, 0.18f);

    // ---------- builders ----------
    public static VisualElement Box(VisualElement parent, string cls) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; Cls(e, cls); parent?.Add(e); return e; }
    // class "disp": the heavier, narrower cut
    public static Label Label(VisualElement parent, string text, string cls) { var l = new Label(text) { pickingMode = PickingMode.Ignore, enableRichText = false }; Cls(l, cls); if (hasDisplay && l.ClassListContains("disp")) l.style.unityFontDefinition = display; parent?.Add(l); return l; }
    public static T Disp<T>(T e) where T : VisualElement { if (hasDisplay) e.style.unityFontDefinition = display; return e; }
    public static Button Button(VisualElement parent, string text, string cls, Action onClick)
    {
        var b = new Button { text = text }; b.ClearClassList(); Cls(b, "btn"); Cls(b, cls); b.enableRichText = false;
        b.clicked += () => { SndOk(); onClick?.Invoke(); }; Hoverable(b); parent?.Add(b); return b;
    }
    public static Button Button(VisualElement parent, Ico icon, string text, string cls, Action onClick)
    { var b = Button(parent, "", cls + " btn-ico", onClick); bool dark = b.ClassListContains("main") || b.ClassListContains("danger"); b.Add(new IconEl(icon, dark ? Ink : Text, "s24")); if (!string.IsNullOrEmpty(text)) Label(b, text, "btn-text"); return b; }
    public static void Hoverable(VisualElement e) { e.RegisterCallback<PointerEnterEvent>(_ => { if (e.enabledInHierarchy) SndMove(); }); e.RegisterCallback<FocusInEvent>(_ => { if (e.focusController != null) e.AddToClassList("focused"); }); e.RegisterCallback<FocusOutEvent>(_ => e.RemoveFromClassList("focused")); }
    static readonly Dictionary<string, string[]> split = new Dictionary<string, string[]>();
    public static void Cls(VisualElement e, string cls) { if (string.IsNullOrEmpty(cls)) return; if (!split.TryGetValue(cls, out var q)) split[cls] = q = cls.Split(' '); foreach (var c in q) if (c.Length > 0) e.AddToClassList(c); }
    public static void Show(VisualElement e, bool on) { var want = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != want) e.style.display = want; }
    public static bool Shown(VisualElement e) => e != null && e.style.display != DisplayStyle.None;
    public static ScrollView Scroll(VisualElement parent, string cls) { var s = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden }; s.focusable = false; s.mouseWheelScrollSize = 60f; Cls(s, cls); parent?.Add(s); return s; }

    // a plate with a soft shadow round it (the panel knows no shadows of its own); r: the radius its class gives it, 8, 14 or 24
    public static VisualElement Plate(VisualElement parent, string cls, int r = 14) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; Cls(e, "plate"); Cls(e, cls); Shadow(e, r); parent?.Add(e); return e; }
    public static void Shadow(VisualElement e, int r = 14, float strength = 1f) => e.generateVisualContent += m => DrawShadow(m, e, r, strength);
    const int REACH = 26, DROP = 5;
    static Texture2D Soft(int r)
    {
        if (soft.TryGetValue(r, out var t) && t) return t; int c = REACH + DROP + r + 4, n = c * 2 + 1; var px = new Color32[n * n]; float half = n * 0.5f - REACH - DROP;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {   // distance to a rounded square; nothing under the plate itself, for a thin plate must not get darker than its colour
                float px0 = Mathf.Abs(x + 0.5f - n * 0.5f), py0 = Mathf.Abs(y + 0.5f - n * 0.5f); float D(float ax, float ay) { float qx = ax - half + r, qy = ay - half + r; return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r; }
                float d = D(px0, Mathf.Abs(y + 0.5f - n * 0.5f - DROP)), k = Mathf.Clamp01(1f - Mathf.Max(0f, d) / REACH), hole = Mathf.Clamp01(D(px0, py0) + 1f); px[(n - 1 - y) * n + x] = new Color32(0, 0, 0, (byte)(255f * 0.62f * k * k * k * hole));
            }
        t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "ui shadow " + r, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; t.SetPixels32(px); t.Apply(false, true); return soft[r] = t;
    }
    static readonly ushort[] nine = Nine(); static ushort[] Nine() { var o = new List<ushort>(); for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) { if (x == 1 && y == 1) continue; int a = y * 4 + x; foreach (int q in new[] { a, a + 1, a + 5, a, a + 5, a + 4 }) o.Add((ushort)q); } return o.ToArray(); }
    static void DrawShadow(MeshGenerationContext m, VisualElement e, int r, float strength)
    {
        float w = e.layout.width, h = e.layout.height; if (!(w > 2f) || !(h > 2f)) return; var t = Soft(r); int c = REACH + DROP + r + 4; float n = c * 2 + 1, o = REACH + DROP, kx = Mathf.Min(1f, w * 0.5f / (r + 4f)), ky = Mathf.Min(1f, h * 0.5f / (r + 4f));
        var g = m.Allocate(16, nine.Length, t); var uv = g.uvRegion; var tint = A(Color.white, strength); for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++)
            {
                float X = x == 0 ? -o : x == 1 ? (r + 4f) * kx : x == 2 ? w - (r + 4f) * kx : w + o, Y = y == 0 ? -o : y == 1 ? (r + 4f) * ky : y == 2 ? h - (r + 4f) * ky : h + o, U = x == 0 ? 0f : x == 1 ? c / n : x == 2 ? (c + 1f) / n : 1f, V = y == 0 ? 1f : y == 1 ? (c + 1f) / n : y == 2 ? c / n : 0f;
                g.SetNextVertex(new Vertex { position = new Vector3(X, Y, Vertex.nearZ), tint = tint, uv = new Vector2(uv.x + U * uv.width, uv.y + V * uv.height) });
            }
        g.SetAllIndices(nine);
    }

    // a round badge with an icon: solid (a line, a kind of place), or dark with a coloured icon
    public static VisualElement Disc(VisualElement parent, Ico icon, Color c, string cls = "", bool solid = true)
    { var d = Box(parent, "disc " + cls); if (solid) d.style.backgroundColor = c; d.Add(new IconEl(icon, solid ? On(c) : c, "disc-icon")); return d; }
    public static void SetDisc(VisualElement d, Ico icon, Color c, bool solid = true) { if (solid) d.style.backgroundColor = c; ((IconEl)d[0]).Set(icon, solid ? On(c) : c); }
    // the number of a line or a service: "LL" round, "57" as a pill
    public static Label Badge(VisualElement parent, string code, Color c, string cls = "") { var l = Label(parent, code, "line-badge disp " + cls); l.style.backgroundColor = c; l.style.color = On(c); return l; }

    // "F" "Enter Honda e": a key and what it does. "Hold Q" writes the word beside the key, "A+D" are two keys, mouse buttons are drawn
    public static VisualElement Key(VisualElement parent, string key, string what, string cls = "")
    {
        var r = Box(parent, "key-row " + cls); foreach (var k in key.Split('+')) if (k != "") Cap(r, k); if (!string.IsNullOrEmpty(what)) Label(r, what, "key-what"); return r;
    }
    public static VisualElement Cap(VisualElement parent, string k, string cls = "")
    {
        if (k == "to") return Label(parent, "to", "key-word"); if (k.StartsWith("Hold ")) { var h = Box(parent, "row"); Label(h, "Hold", "key-word"); Cap(h, k.Substring(5), cls); return h; }
        if (k == "Left mouse" || k == "Right mouse" || k == "Mouse" || k == "Click" || k == "Wheel") { int b = k == "Right mouse" ? 2 : k == "Mouse" ? 0 : k == "Wheel" ? 3 : 1; var m = new PaintEl("key-mouse " + cls, (p, r) => DrawMouse(p, r, b)); parent?.Add(m); return m; }
        bool arrow = k == "Up" || k == "Down" || k == "Left" || k == "Right"; var l = Label(parent, arrow ? "" : k, "keycap " + cls); if (arrow) l.Add(new IconEl(k == "Up" ? Ico.Up : k == "Down" ? Ico.Down : k == "Left" ? Ico.Left : Ico.Right, Ink, "key-arrow")); return l;
    }
    static void DrawMouse(Painter2D p, Rect r, int b)
    {   // body, the button that is meant in amber, the wheel
        float w = r.width - 3f, h = r.height - 3f, x = 1.5f, y = 1.5f, R = w * 0.5f, mid = y + h * 0.42f, cx = x + R;
        p.fillColor = Text; Draw.Round(p, x, y, w, h, R); p.Fill(); p.fillColor = Amber;
        if (b == 1) { p.BeginPath(); p.MoveTo(new Vector2(cx, mid)); p.LineTo(new Vector2(x, mid)); p.LineTo(new Vector2(x, y + R)); p.Arc(new Vector2(cx, y + R), R, Angle.Degrees(180f), Angle.Degrees(270f)); p.ClosePath(); p.Fill(); }
        if (b == 2) { p.BeginPath(); p.MoveTo(new Vector2(cx, mid)); p.LineTo(new Vector2(cx, y)); p.Arc(new Vector2(cx, y + R), R, Angle.Degrees(270f), Angle.Degrees(360f)); p.LineTo(new Vector2(x + w, mid)); p.ClosePath(); p.Fill(); }
        p.strokeColor = Ink; p.lineWidth = 2f; p.BeginPath(); p.MoveTo(new Vector2(x, mid)); p.LineTo(new Vector2(x + w, mid)); p.MoveTo(new Vector2(cx, y)); p.LineTo(new Vector2(cx, mid)); p.Stroke();
        p.fillColor = b == 3 ? Amber : Ink; Draw.Round(p, cx - 2.6f, y + h * 0.14f, 5.2f, h * 0.2f, 2.6f); p.Fill();
    }

    // a list whose lines come in one after the other
    public static void Stagger(VisualElement list, int from = 0, int most = 14)
    {
        for (int i = from; i < list.childCount && i < from + most; i++) { var e = list[i]; e.AddToClassList("stag"); e.schedule.Execute(() => e.AddToClassList("stag-in")).ExecuteLater(20 + (i - from) * 22); e.schedule.Execute(() => { e.RemoveFromClassList("stag"); e.RemoveFromClassList("stag-in"); }).ExecuteLater(520 + (i - from) * 22); }
    }

    // text that only touches the layout when it changes
    public static void Set(this Label l, string s) { if (l.text != s) l.text = s; }
}

// A number shown on screen: builds its string only when the value changes (building one every frame fed the garbage collector).
public sealed class NumberLabel
{
    readonly Label l; readonly Func<int, string> f; int last = int.MinValue;
    public NumberLabel(Label label, Func<int, string> format) { l = label; f = format; }
    public void Set(int v) { if (v == last) return; last = v; l.text = f(v); }
    public void Refresh() => last = int.MinValue;
}
