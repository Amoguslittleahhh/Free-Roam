using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

// The interface's foundation: one UI Toolkit panel laid out for 1920 x 1080 and scaled to any window, the typeface, the colours,
// small element builders and the menu sounds. The look comes from the road: DIN lettering (the typeface of road signs), sodium-lamp amber,
// lane-marking dashes. All styles are in Resources/UI/Game.uss.
public static class Ui
{
    public static readonly Color Ink = new Color32(11, 16, 18, 255), Text = new Color32(238, 242, 236, 255), Amber = new Color32(255, 180, 46, 255),
        Red = new Color32(255, 83, 64, 255), Blue = new Color32(96, 168, 255, 255), Green = new Color32(118, 220, 148, 255);
    public static Color A(Color c, float a) { c.a = a; return c; }

    public static UIDocument Doc; public static PanelSettings Panel; public static VisualElement Root;
    static AudioSource snd; static AudioClip move, ok, back, deny;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Doc = null; Panel = null; Root = null; snd = null; move = ok = back = deny = null; }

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
        move = Blip("ui_move", 0.035f, 1500f, 1500f, 0.25f); ok = Blip("ui_ok", 0.09f, 740f, 1110f, 0.5f); back = Blip("ui_back", 0.09f, 740f, 495f, 0.45f); deny = Blip("ui_deny", 0.14f, 190f, 170f, 0.6f);
        return Root;
    }

    // DIN lettering comes with Windows as Bahnschrift; other systems fall back to their own plain sans
    static void SetFont()
    {
        foreach (var (family, style) in new[] { ("Bahnschrift", "SemiBold"), ("Bahnschrift", "Regular"), ("Bahnschrift", ""), ("DIN Alternate", "Bold"), ("Segoe UI", "Semibold"), ("Segoe UI", "Regular"), ("Helvetica Neue", "Regular"), ("Arial", "Regular") })
        {
            FontAsset fa = null; try { fa = FontAsset.CreateFontAsset(family, style, 90); } catch (Exception) { }
            if (fa == null) continue;
            fa.name = family + " " + style; FontName = fa.name; Root.style.unityFontDefinition = FontDefinition.FromSDFFont(fa); return;
        }
    }
    public static string FontName = "default";

    static AudioClip Blip(string name, float secs, float f0, float f1, float gain)
    {
        const int SR = 44100; int n = (int)(secs * SR); var d = new float[n]; float ph = 0f;
        for (int i = 0; i < n; i++) { float t = i / (float)n; ph += 2f * Mathf.PI * (t < 0.45f ? f0 : f1) / SR; d[i] = Mathf.Sin(ph) * gain * Mathf.Min(1f, i / 60f) * (1f - t) * (1f - t); }
        var c = AudioClip.Create(name, n, 1, SR, false); c.SetData(d, 0); return c;
    }
    static void Play(AudioClip c, float v) { if (snd && c) snd.PlayOneShot(c, v); }
    public static void SndMove() => Play(move, 0.25f);
    public static void SndOk() => Play(ok, 0.35f);
    static AudioClip tick, ding, fell; public static void SndHit(bool head, bool kill) { if (!tick) { tick = Blip("ui_hit", 0.045f, 1250f, 900f, 0.5f); ding = Blip("ui_head", 0.16f, 2350f, 2350f, 0.45f); fell = Blip("ui_kill", 0.20f, 520f, 780f, 0.6f); } Play(head ? ding : tick, head ? 0.45f : 0.55f); if (kill) Play(fell, 0.5f); }
    public static void SndBack() => Play(back, 0.35f);
    public static void SndDeny() => Play(deny, 0.5f);

    // ---------- builders ----------
    public static VisualElement Box(VisualElement parent, string cls) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; Cls(e, cls); parent?.Add(e); return e; }
    public static Label Label(VisualElement parent, string text, string cls) { var l = new Label(text) { pickingMode = PickingMode.Ignore, enableRichText = false }; Cls(l, cls); parent?.Add(l); return l; }
    public static Button Button(VisualElement parent, string text, string cls, Action onClick)
    {
        var b = new Button { text = text }; b.ClearClassList(); Cls(b, "btn"); Cls(b, cls); b.enableRichText = false;
        b.clicked += () => { SndOk(); onClick?.Invoke(); }; Hoverable(b); parent?.Add(b); return b;
    }
    public static void Hoverable(VisualElement e) { e.RegisterCallback<PointerEnterEvent>(_ => { if (e.enabledInHierarchy) SndMove(); }); e.RegisterCallback<FocusInEvent>(_ => { if (e.focusController != null) e.AddToClassList("focused"); }); e.RegisterCallback<FocusOutEvent>(_ => e.RemoveFromClassList("focused")); }
    public static void Cls(VisualElement e, string cls) { if (string.IsNullOrEmpty(cls)) return; foreach (var c in cls.Split(' ')) if (c.Length > 0) e.AddToClassList(c); }
    public static void Show(VisualElement e, bool on) { var want = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != want) e.style.display = want; }

    // "F" "Enter Honda e": a key cap and what it does
    public static VisualElement Key(VisualElement parent, string key, string what, string cls = "")
    {
        var r = Box(parent, "key-row " + cls); foreach (var k in key.Split('+')) if (k != "") Label(r, k, "keycap"); if (!string.IsNullOrEmpty(what)) Label(r, what, "key-what"); return r;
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
