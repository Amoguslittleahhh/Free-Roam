using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

// What the hand-work jobs share: a panel at the lower edge (what is asked, the steps, a gauge that wants to stand in the green, the keys), the pay slip, the keys themselves, and round-edged shapes for the things one works with.
public class JobPanel
{
    static VisualElement box, tokens, keys, gaugeRow, slip; static Label title, right, line, sub, gaugeName; static PaintEl gauge; static float v, lo, hi, slipTill; static bool open; static readonly List<Label> tokenL = new List<Label>(); static string keysWas = "", tokensWas = "";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { box = tokens = keys = gaugeRow = slip = null; title = right = line = sub = gaugeName = null; gauge = null; open = false; slipTill = 0f; tokenL.Clear(); keysWas = tokensWas = ""; }
    static void Build()
    {
        if (box != null || Ui.Root == null) return; box = Ui.Plate(null, "job-panel"); var s = box.style; s.position = Position.Absolute; s.left = 480f; s.right = 480f; s.bottom = 64f; s.paddingLeft = s.paddingRight = 26f; s.paddingTop = 16f; s.paddingBottom = 16f;
        var head = Ui.Box(box, "row between"); title = Ui.Label(head, "", "talk-name"); title.style.fontSize = 20f; title.style.color = Ui.Amber; right = Ui.Label(head, "", "disp"); right.style.fontSize = 24f; line = Ui.Label(box, "", "wrap"); line.style.fontSize = 26f; line.style.marginTop = 6f; line.style.color = Ui.Text; sub = Ui.Label(box, "", "wrap"); sub.style.fontSize = 19f; sub.style.color = Ui.Dim; sub.style.marginTop = 2f;
        tokens = Ui.Box(box, ""); tokens.style.flexDirection = FlexDirection.Row; tokens.style.flexWrap = Wrap.Wrap; tokens.style.marginTop = 10f; gaugeRow = Ui.Box(box, ""); gaugeRow.style.flexDirection = FlexDirection.Row; gaugeRow.style.alignItems = Align.Center; gaugeRow.style.marginTop = 12f; gaugeName = Ui.Label(gaugeRow, "", ""); gaugeName.style.fontSize = 19f; gaugeName.style.color = Ui.Dim; gaugeName.style.width = 190f; gauge = new PaintEl("", Paint); gauge.style.height = 26f; gauge.style.flexGrow = 1f; gaugeRow.Add(gauge);
        keys = Ui.Box(box, ""); keys.style.flexDirection = FlexDirection.Row; keys.style.flexWrap = Wrap.Wrap; keys.style.marginTop = 14f; Ui.Root.Insert(Mathf.Min(1, Ui.Root.childCount), box); Ui.Show(box, false);
    }
    static void Paint(Painter2D p, Rect r)
    {
        p.fillColor = Ui.A(Ui.Text, 0.14f); Draw.Rect(p, 0f, 6f, r.width, 14f); p.Fill(); if (hi > lo) { p.fillColor = Ui.A(Ui.Green, 0.55f); Draw.Rect(p, r.width * lo, 6f, r.width * (hi - lo), 14f); p.Fill(); } bool good = v >= lo && v <= hi; if (hi <= lo) { p.fillColor = Ui.Amber; Draw.Rect(p, 0f, 6f, r.width * Mathf.Clamp01(v), 14f); p.Fill(); return; }
        p.fillColor = good ? Ui.Green : v > hi ? Ui.Red : Ui.Amber; Draw.Rect(p, r.width * Mathf.Clamp01(v) - 4f, 0f, 8f, 26f); p.Fill();
    }
    public static void Open(string name) { Build(); if (box == null) return; open = true; title.Set(name); Head(""); Say("", ""); Steps(null); Gauge(-1f); Keys(); }
    public static void Close() { open = false; if (box != null) Ui.Show(box, false); }
    public static void Head(string s) { right?.Set(s ?? ""); }
    public static void Say(string s, string small = null) { if (box == null) return; line.Set(s ?? ""); Ui.Show(line, !string.IsNullOrEmpty(s)); if (small != null) { sub.Set(small); Ui.Show(sub, small != ""); } }
    // steps of the piece of work: 0 still to do, 1 now, 2 done, 3 wrong
    public static void Steps(IList<(string text, int state)> l)
    {
        if (box == null) return; int n = l == null ? 0 : l.Count; string was = ""; if (l != null) foreach (var q in l) was += q.text + q.state + "|"; if (was == tokensWas) return; tokensWas = was; Ui.Show(tokens, n > 0); while (tokenL.Count < n) { var t = Ui.Label(tokens, "", "disp"); var s = t.style; s.fontSize = 22f; s.paddingLeft = s.paddingRight = 14f; s.paddingTop = 5f; s.paddingBottom = 6f; s.marginRight = 8f; s.marginBottom = 6f; s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = 8f; tokenL.Add(t); }
        for (int i = 0; i < tokenL.Count; i++) { Ui.Show(tokenL[i], i < n); if (i >= n) continue; var (text, st) = l[i]; tokenL[i].Set(text); var c = st == 1 ? Ui.Amber : st == 2 ? Ui.A(Ui.Green, 0.85f) : st == 3 ? Ui.Red : Ui.Plate3; tokenL[i].style.backgroundColor = c; tokenL[i].style.color = st == 0 ? Ui.Text : Ui.Ink; }
    }
    // value 0..1 and the stretch that is right; below zero: no gauge; lo = hi: a plain bar
    public static void Gauge(float value, float from = 0f, float to = 0f, string name = null) { if (box == null) return; Ui.Show(gaugeRow, value >= 0f); if (value < 0f) return; if (name != null) gaugeName.Set(name); if (Mathf.Abs(value - v) + Mathf.Abs(from - lo) + Mathf.Abs(to - hi) < 0.002f) return; v = value; lo = from; hi = to; gauge.MarkDirtyRepaint(); }
    public static void Keys(params string[] keysAndTexts) { if (box == null) return; string was = string.Join("|", keysAndTexts); if (was == keysWas) return; keysWas = was; keys.Clear(); for (int i = 0; i + 1 < keysAndTexts.Length; i += 2) { var k = Ui.Key(keys, keysAndTexts[i], keysAndTexts[i + 1]); k.style.marginRight = 24f; k.style.marginBottom = 4f; } Ui.Show(keys, keysAndTexts.Length > 0); }

    // ---------- the pay slip ----------
    public static void Slip(Jobs.Kind k, string note, List<(string what, float d)> rows, int sum, float how)
    {
        if (Ui.Root == null) return; slip?.RemoveFromHierarchy(); slip = Ui.Plate(null, "job-slip"); var s = slip.style; s.position = Position.Absolute; s.right = 40f; s.top = 330f; s.width = 380f; s.paddingLeft = s.paddingRight = 24f; s.paddingTop = 18f; s.paddingBottom = 18f; s.backgroundColor = Ui.Paper; Label L(VisualElement p, string t, float size, Color c, string cls = "") { var l = Ui.Label(p, t, cls); l.style.fontSize = size; l.style.color = c; l.style.whiteSpace = WhiteSpace.Normal; return l; }
        L(slip, "Pay slip", 28f, Ui.PaperInk, "disp"); L(slip, k.firm + ", " + k.name.ToLowerInvariant() + ". Day " + Days.Day + ", " + DayNight.Clock, 17f, Ui.A(Ui.PaperInk, 0.65f)); var rule = Ui.Box(slip, ""); rule.style.height = 2f; rule.style.backgroundColor = Ui.PaperInk; rule.style.marginTop = 8f; rule.style.marginBottom = 8f;
        foreach (var (w, d) in rows) { if (Mathf.Abs(d) < 0.005f) continue; var r = Ui.Box(slip, "row between"); L(r, w, 19f, Ui.PaperInk).style.flexShrink = 1f; L(r, (d < 0f ? "-$" : "$") + Mathf.Abs(d).ToString("0.00"), 19f, d < 0f ? new Color(0.72f, 0.12f, 0.08f) : Ui.PaperInk, "disp"); }
        rule = Ui.Box(slip, ""); rule.style.height = 1f; rule.style.backgroundColor = Ui.PaperInk; rule.style.marginTop = 8f; rule.style.marginBottom = 6f; var t2 = Ui.Box(slip, "row between"); L(t2, "Paid out", 24f, Ui.PaperInk, "disp"); L(t2, "$" + sum.ToString("N0"), 28f, new Color(0.03f, 0.42f, 0.22f), "disp"); if (!string.IsNullOrEmpty(note)) L(slip, note, 18f, Ui.PaperInk).style.marginTop = 6f;
        L(slip, k.Next > 0 ? "Level " + k.Level + ", " + (k.Next == 1 ? "one good job" : k.Next + " points") + " to the next" : "Level " + k.Level + ", as high as it goes", 17f, Ui.A(Ui.PaperInk, 0.65f)).style.marginTop = 6f; Ui.Root.Insert(Mathf.Min(1, Ui.Root.childCount), slip); slipTill = Time.unscaledTime + 9f; Ui.SndCard();
    }
    public static bool Slipping => slip != null;
    public static void Tick() { bool show = Hud.Open == Hud.Page.None && !Game.Over; if (box != null) Ui.Show(box, open && show); if (slip != null) { Ui.Show(slip, show && !Phone.Up); if (Time.unscaledTime > slipTill) { slip.RemoveFromHierarchy(); slip = null; } } }
}

// The keys of a job whose hands are busy. A test has no fingers: it writes into Dbg and Hold.
public static class JobKeys
{
    public static readonly HashSet<Key> Dbg = new HashSet<Key>(), Hold = new HashSet<Key>(); [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Dbg.Clear(); Hold.Clear(); }
    public static bool Down(Key k) { if (Dbg.Remove(k)) return true; var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }
    public static bool Held(Key k) { if (Hold.Contains(k)) return true; var kb = Keyboard.current; return kb != null && kb[k].isPressed; }
    public static float Axis(Key minus, Key plus) => (Held(plus) ? 1f : 0f) - (Held(minus) ? 1f : 0f);
    public static int Digit(int n) { for (int i = 0; i < n; i++) if (Down((Key)((int)Key.Digit1 + i))) return i; return -1; }
}

// Shapes with rounded edges, and quick ways to put coloured parts together.
public static class Shape
{
    // a box whose edges and corners are rounded with radius r
    public static void Rounded(GameKit.MB m, Vector3 c, Vector3 size, float r, Quaternion? turn = null, int n = 3)
    {
        Quaternion q = turn ?? Quaternion.identity; Vector3 h = size * 0.5f; r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.999f); int cols = 4 * (n + 1), rows = 2 * (n + 1), k0 = m.v.Count;
        for (int j = 0; j < rows; j++) { bool up = j <= n; float phi = (up ? j : j - 1) * Mathf.PI * 0.5f / n; for (int i = 0; i <= cols; i++) { int ii = i % cols, quad = ii / (n + 1); float th = (quad + (ii % (n + 1)) / (float)n) * Mathf.PI * 0.5f; Vector3 d = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th)); Vector3 s = new Vector3(quad == 0 || quad == 3 ? 1f : -1f, up ? 1f : -1f, quad < 2 ? 1f : -1f); m.v.Add(c + q * (Vector3.Scale(s, h - Vector3.one * r) + d * r)); m.n.Add(q * d); m.uv.Add(new Vector2(i / (float)cols, j / (float)rows)); } }
        for (int j = 0; j < rows - 1; j++) for (int i = 0; i < cols; i++) { int a = k0 + j * (cols + 1) + i, b = a + cols + 1; m.t.Add(a); m.t.Add(a + 1); m.t.Add(b); m.t.Add(a + 1); m.t.Add(b + 1); m.t.Add(b); }
        // the flat lids: the top row and the bottom row are rings, closed with two triangles over their corners
        void Lid(int row, bool up) { int b0 = k0 + row * (cols + 1); int A(int quad) => b0 + quad * (n + 1); int k = m.v.Count; Vector3 nn = q * (up ? Vector3.up : Vector3.down); for (int i = 0; i < 4; i++) { m.v.Add(m.v[A(i)]); m.n.Add(nn); m.uv.Add(Vector2.zero); } int[] t = up ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }; foreach (int x in t) m.t.Add(k + x); } Lid(0, true); Lid(rows - 1, false);
    }
    public static Transform Part(Transform parent, string name, Color c, float smooth, float metal, Action<GameKit.MB> build, bool shadow = true) { var m = new GameKit.MB(); build(m); var g = GameKit.Render(parent, name, m.ToMesh(name), GameKit.Mat(c, smooth, metal, key: "job " + ColorUtility.ToHtmlStringRGB(c) + smooth.ToString("0.00") + metal.ToString("0.00")), shadow); return g.transform; }
    public static Transform Root(string name, Vector3 at, float yaw) { var t = new GameObject(name).transform; t.SetParent(Game.Root, false); t.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); return t; }
    public static void Tube(GameKit.MB m, Vector3 a, Vector3 b, float r, int seg = 10) => m.Cylinder(a, b, r, r, seg);
    // a soft-edged blot, used for mud, smears, wet earth
    static Texture2D blot; static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>(); [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { blot = null; mats.Clear(); smear = null; quad = null; }
    static Texture2D Blot => blot ? blot : blot = GameKit.Tex(96, 96, (x, y) => { float d = Vector2.Distance(new Vector2(x, y), new Vector2(47.5f, 47.5f)) / 47.5f, a = Mathf.Atan2(y - 47.5f, x - 47.5f), edge = 0.66f + 0.13f * Mathf.Sin(a * 3f + 0.7f) + 0.09f * Mathf.Sin(a * 7f + 2f), n = GameKit.Noise(x * 0.11f, y * 0.11f, 3); return new Color(1f, 1f, 1f, Mathf.Clamp01((edge - d) * 4f) * (0.55f + 0.45f * n)); }, false);
    static Texture2D smear; static Texture2D Smear => smear ? smear : smear = GameKit.Tex(128, 128, (x, y) => { float n = GameKit.Noise(x * 0.05f, y * 0.018f, 5), m = GameKit.Noise(x * 0.19f, y * 0.06f, 9), e = Mathf.Clamp01(Mathf.Min(Mathf.Min(x, 127 - x), Mathf.Min(y, 127 - y)) / 9f); return new Color(1f, 1f, 1f, e * Mathf.Clamp01(0.25f + 0.75f * n + 0.35f * (m - 0.5f))); }, false);
    public static Material Stain(Color c, float smooth, bool streaks = false) { string k = c.ToString() + smooth + streaks; if (mats.TryGetValue(k, out var m) && m) return m; m = GameKit.Transparent(c, smooth); m.SetTexture("_BaseMap", streaks ? Smear : Blot); m.name = "stain"; return mats[k] = m; }
    static Mesh quad; public static Mesh Quad { get { if (!quad) { var m = new GameKit.MB(); m.Quad(new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), Vector3.back, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); quad = m.ToMesh("stain"); } return quad; } }
    // looks along 'normal' away from the surface it lies on
    public static Transform Decal(Transform parent, Vector3 at, Vector3 normal, Vector2 size, Material m) { var t = GameKit.Render(parent, "stain", Quad, m, false).transform; t.SetPositionAndRotation(at + normal * 0.008f, Quaternion.LookRotation(-normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up)); t.localScale = new Vector3(size.x, size.y, 1f); return t; }
}
