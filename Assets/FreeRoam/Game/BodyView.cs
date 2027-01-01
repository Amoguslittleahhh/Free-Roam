using UnityEngine;
using UnityEngine.UIElements;

// First person with the player's own body: the eye sits where his eyes are, the hands, the gun and its movements are the very ones seen from outside, and every gun is aimed over its own sights
// (sight line, eye relief, time to bring it up and sway come from the gun's data). The SAR-21 keeps its own hand-made view (WeaponAim / ArtistView).
[DefaultExecutionOrder(50)]   // after the body has been posed
public class BodyView : MonoBehaviour
{
    public static BodyView I; Player p; Human shown; float ads, zoom = 1f, power; GunDef powerOf; int stepped = -1; bool scoped, hidden; VisualElement glass; Transform shade;
    public static bool On => I && I.enabled && I.shown;
    public static float Ads => On ? I.ads : 0f;                 // 0 hip, 1 looking over the sights
    public static float Zoom => On ? I.zoom : 1f; public static float SensScale => On ? 1f / I.zoom : 1f;
    public static bool Scoped => On && I.scoped;                // the eye is at the scope: only the world is seen
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; }
    public static void Set(Player p, bool on) { if (on && !I) { I = p.gameObject.AddComponent<BodyView>(); I.p = p; } if (I) { I.p = p; if (I.enabled != on) I.enabled = on; else if (on) I.Match(); } }

    // what each gun's sights are like: how far behind them the eye is, magnification (iron sights: how far the eye narrows down on them), and for a scope the steps the wheel goes through
    struct Sight { public float mag, eye; public float[] steps; public bool dot, scope, post; }
    static readonly float[] ACOG = { 4f }, LONG = { 4f, 6f, 8f, 12f };
    static Sight Of(Arsenal.Slot s) => s.optic == GunSights.DOT ? new Sight { mag = 1.20f, eye = s.d.handgun ? 0.38f : s.d.model == "mp5" ? 0.21f : 0.16f, dot = true } : s.optic == GunSights.SCOPE ? new Sight { mag = 4f, eye = 0.07f, scope = true, post = true, steps = ACOG } : s.d.model switch
    {
        "glock17" => new Sight { mag = 1.12f, eye = 0.42f }, "r870" => new Sight { mag = 1.15f, eye = 0.15f }, "mp5" => new Sight { mag = 1.25f, eye = 0.21f }, "ak47" => new Sight { mag = 1.30f, eye = 0.30f }, "m16a4" => new Sight { mag = 1.38f, eye = 0.11f },
        "p90" => new Sight { mag = 1.25f, eye = 0.17f, dot = true }, "awm" => new Sight { mag = 6f, eye = 0.09f, scope = true, steps = LONG }, _ => new Sight { mag = 1f }
    };

    public static float EyeBehind(Arsenal.Slot s) => Of(s).eye;

    void OnEnable() { ads = 0f; zoom = 1f; Match(); }
    void OnDisable() { Hide(false); if (shown) { if (shown.head) shown.head.localScale = Vector3.one; shown = null; } if (shade) Destroy(shade.gameObject); if (glass != null) Ui.Show(glass, false); scoped = false; ads = 0f; zoom = 1f; }
    void Match() { if (!p || !p.body || shown == p.body) return; if (shown && shown.head) shown.head.localScale = Vector3.one; if (shade) Destroy(shade.gameObject); shown = p.body; Shade(); }
    // his head is taken out of the picture (the eye is inside it), but it still throws its shadow
    void Shade()
    {
        var mb = new GameKit.MB(); mb.Sphere(Vector3.zero, new Vector3(0.085f, 0.125f, 0.10f), 8); var g = GameKit.Render(shown.neck, "head's shadow", mb.ToMesh("head shadow"), GameKit.Mat(Color.black, key: "headshadow")); shade = g.transform;
        var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; shade.localScale = Vector3.one / Mathf.Max(1e-4f, shown.neck.lossyScale.x); g.layer = Human.LAYER;
    }
    void Hide(bool on) { if (hidden == on || !shown) return; hidden = on; shown.SetVisible(!on); if (shown.Gun) foreach (var r in shown.Gun.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = on; }

    void LateUpdate()
    {
        if (!p || !p.FirstPerson || p.car || !p.body || p.body.Dead || p.body.Ragdolled) { if (shown && shown.head) shown.head.localScale = Vector3.one; Hide(false); if (glass != null) Ui.Show(glass, false); scoped = false; ads = 0f; zoom = 1f; return; }
        Match(); float dt = Time.deltaTime; var b = p.body; var cam = p.cam; if (dt <= 0f || !cam) return;
        if (b.head.localScale.x > 0.01f) b.head.localScale = Vector3.one * 0.001f;
        p.Eyes(out Vector3 eye, out Quaternion look); cam.transform.SetPositionAndRotation(eye, look); if (shade) shade.position = b.head.position + Vector3.up * 0.09f * b.H / 1.75f;
        var slot = p.arms.Cur; bool gun = slot != null && !slot.d.melee && b.Gun && p.arms.Info != null; var sg = gun ? Of(slot) : default; if (!gun) ads = 0f; float want = Mathf.SmoothStep(0f, 1f, ads);
        if (gun && sg.scope && powerOf != slot.d) { powerOf = slot.d; power = sg.mag; } float mag = Mathf.Lerp(1f, sg.scope ? Mathf.Max(1f, power) : Mathf.Max(1f, sg.mag), sg.scope ? Mathf.InverseLerp(0.55f, 1f, want) : want); zoom = mag; cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(GameSettings.Fov * 0.5f * Mathf.Deg2Rad) / mag) * Mathf.Rad2Deg;   // (a scope only enlarges when the eye gets to it)
        scoped = gun && sg.scope && ads > 0.9f; Hide(scoped); bool draw = scoped || gun && sg.dot && ads > 0.75f;
        if (draw && glass == null) { glass = new PaintEl("fill", Paint) { pickingMode = PickingMode.Ignore }; Ui.Root.Insert(0, glass); }
        if (glass != null) { Ui.Show(glass, draw); float now = scoped ? cam.fieldOfView : 0f; if (draw && (!scoped || now != painted)) glass.MarkDirtyRepaint(); painted = draw ? now : -1f; }   // (the scope only changes with its magnification; the dot of a reflex sight moves all the time)
    }

    // the sights come up or go down; asked for by the gun when it is posed (Human.OwnView), once a frame. Returns how far they are, eased
    public static float Step(Player p, float dt)
    {
        if (!On) return 0f; var v = I; if (v.stepped != Time.frameCount)
        {
            v.stepped = Time.frameCount; var b = p.body; bool up = p.Aiming && !p.arms.Reloading && b.AimWeight > 0.7f && b.GunReady && b.IceT < 0f; v.ads = Mathf.MoveTowards(v.ads, up ? 1f : 0f, dt / Mathf.Max(0.12f, p.arms.Info.adsTime + (p.arms.Cur.optic == GunSights.SCOPE ? 0.05f : 0f)));
        }
        return Mathf.SmoothStep(0f, 1f, v.ads);
    }
    // breathing: the longer the gun is up the more it wanders; holding the breath (Shift) steadies it and costs air. (In a shooting match the sights stand still.)
    public static Quaternion Sway(Player p)
    {
        if (Arena.On || Ads < 0.5f || p.arms.Info == null) return Quaternion.identity; float amp = p.arms.Info.sway * (Of(p.arms.Cur).scope ? 1.5f : 1f) * Ads * (p.Steady ? 0.22f : 1f) * (1f + p.body.Velocity.magnitude * 0.5f) * (p.Stamina < 0.25f ? 1.7f : 1f), t = Time.time; return Quaternion.Euler((Mathf.PerlinNoise(23.7f, t * 0.75f) - 0.5f) * 2f * amp, (Mathf.PerlinNoise(t * 0.6f, 11.3f) - 0.5f) * 2f * amp, 0f);
    }

    // the wheel changes the magnification of a scope that is being looked through
    public static bool Turn(float roll)
    {
        if (!Scoped) return false; var st = Of(I.p.arms.Cur).steps; if (st == null) return true; int k = 0; for (int i = 0; i < st.Length; i++) if (Mathf.Abs(st[i] - I.power) < Mathf.Abs(st[k] - I.power)) k = i;
        k = Mathf.Clamp(k + (roll > 0f ? 1 : -1), 0, st.Length - 1); if (st[k] != I.power) { I.power = st[k]; Synth.Play2D(Synth.Click(), 0.25f); } return true;
    }

    float painted = -1f;
    // what lies between the eye and the world: the tube and reticle of a scope (marks one thousandth apart, at their true size for this magnification), or the dot of a reflex sight, which stands where the barrel points
    void Paint(Painter2D g, Rect r)
    {
        if (!p || !p.cam) return; Vector2 c = r.center; float px = r.height * 0.5f / Mathf.Tan(p.cam.fieldOfView * 0.5f * Mathf.Deg2Rad);   // pixels per unit of tangent
        if (!scoped)
        {
            var b = p.body; if (!b || !b.Gun) return; Vector3 v = Quaternion.Inverse(p.cam.transform.rotation) * b.Gun.forward; if (v.z < 0.5f) return; Vector2 q = c + new Vector2(v.x / v.z, -v.y / v.z) * px; if ((q - c).magnitude > r.height * 0.06f) return;
            float a = Mathf.InverseLerp(0.75f, 1f, ads); g.fillColor = new Color(1f, 0.10f, 0.05f, 0.35f * a); Draw.Dot(g, q, 7f); g.Fill(); g.fillColor = new Color(1f, 0.16f, 0.08f, 0.95f * a); Draw.Dot(g, q, 3.4f); g.Fill(); return;
        }
        float R = r.height * 0.46f; g.fillColor = Color.black; g.BeginPath(); g.MoveTo(new Vector2(r.xMin - 2f, r.yMin - 2f)); g.LineTo(new Vector2(r.xMax + 2f, r.yMin - 2f)); g.LineTo(new Vector2(r.xMax + 2f, r.yMax + 2f)); g.LineTo(new Vector2(r.xMin - 2f, r.yMax + 2f)); g.ClosePath();
        g.MoveTo(c + new Vector2(R, 0f)); g.Arc(c, R, Angle.Degrees(0f), Angle.Degrees(360f)); g.ClosePath(); g.Fill(FillRule.OddEven);
        for (int i = 0; i < 6; i++) { g.strokeColor = new Color(0f, 0f, 0f, 0.55f - i * 0.09f); g.lineWidth = 4f; g.BeginPath(); g.Arc(c, R - 2f - i * 4f, Angle.Degrees(0f), Angle.Degrees(360f)); g.Stroke(); }
        if (p.arms.Cur != null && Of(p.arms.Cur).post)
        {   // the short scope: an illuminated chevron, its tip is where the round goes, and a thin line down with marks for 200, 300 and 400 m
            float q = px * 0.001f; g.strokeColor = new Color(0.02f, 0.02f, 0.02f, 0.9f); void L(Vector2 a, Vector2 b, float w) { g.lineWidth = w; g.BeginPath(); g.MoveTo(a); g.LineTo(b); g.Stroke(); } L(c + Vector2.left * R, c + Vector2.left * 14f * q, 2.2f); L(c + Vector2.right * 14f * q, c + Vector2.right * R, 2.2f); L(c + Vector2.up * 5f * q, c + Vector2.up * R, 2.2f); for (int k = 1; k <= 3; k++) { float y = (5f + k * 4f) * q, w = (5f - k) * q; L(c + new Vector2(-w, y), c + new Vector2(w, y), 2f); }
            for (int k = 0; k < 2; k++) { g.strokeColor = k == 0 ? new Color(0.35f, 0f, 0f, 0.55f) : new Color(1f, 0.20f, 0.10f, 1f); g.lineWidth = k == 0 ? 6f : 3f; g.lineJoin = LineJoin.Miter; g.BeginPath(); g.MoveTo(c + new Vector2(-3.2f, 4.2f) * q); g.LineTo(c); g.LineTo(c + new Vector2(3.2f, 4.2f) * q); g.Stroke(); } return;
        }
        Color ink = new Color(0.02f, 0.02f, 0.02f, 0.95f); g.strokeColor = ink; float mil = px * 0.001f; void Line(Vector2 a, Vector2 b, float w) { g.lineWidth = w; g.BeginPath(); g.MoveTo(a); g.LineTo(b); g.Stroke(); }
        for (int k = 0; k < 4; k++)
        {
            Vector2 u = k == 0 ? Vector2.right : k == 1 ? Vector2.left : k == 2 ? Vector2.up : Vector2.down, n = new Vector2(-u.y, u.x); float bold = Mathf.Min(10.5f * mil, R * 0.72f); Line(c + u * 0.35f * mil, c + u * bold, 1.6f); Line(c + u * bold, c + u * R, 5f);
            for (int m = 1; m <= 10 && m * mil < bold; m++) { float h = m % 5 == 0 ? 9f : 5f; Line(c + u * m * mil - n * h, c + u * m * mil + n * h, 1.6f); }
        }
        g.fillColor = new Color(0.85f, 0.05f, 0.03f, 1f); Draw.Dot(g, c, 1.7f); g.Fill();
    }
}
