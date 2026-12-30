using UnityEngine;
using UnityEngine.UIElements;

// First person with the player's own body: the eye sits where his eyes are, the hands, the gun and its movements are the very ones seen from outside, and every gun is aimed over its own sights
// (sight line, eye relief, time to bring it up and sway come from the gun's data). The SAR-21 keeps its own hand-made view (WeaponAim / ArtistView).
[DefaultExecutionOrder(50)]   // after the body has been posed
public class BodyView : MonoBehaviour
{
    public static BodyView I; Player p; Human shown; float ads, zoom = 1f, power; Vector3 off, mid; bool has, scoped, hidden; VisualElement glass; Transform shade;
    public static bool On => I && I.enabled && I.shown;
    public static float Ads => On ? I.ads : 0f;                 // 0 hip, 1 looking over the sights
    public static float Zoom => On ? I.zoom : 1f; public static float SensScale => On ? 1f / I.zoom : 1f;
    public static bool Scoped => On && I.scoped;                // the eye is at the scope: only the world is seen
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; }
    public static void Set(Player p, bool on) { if (on && !I) { I = p.gameObject.AddComponent<BodyView>(); I.p = p; } if (I) { I.p = p; if (I.enabled != on) I.enabled = on; else if (on) I.Match(); } }

    // what each gun's sights are like: how far behind them the eye is, magnification (iron sights: how far the eye narrows down on them), and for a scope the steps the wheel goes through
    struct Sight { public float mag, eye; public float[] steps; public bool dot, scope; }
    static Sight Of(GunDef d) => d.model switch
    {
        "glock17" => new Sight { mag = 1.12f, eye = 0.42f }, "r870" => new Sight { mag = 1.15f, eye = 0.15f }, "mp5" => new Sight { mag = 1.25f, eye = 0.15f }, "ak47" => new Sight { mag = 1.30f, eye = 0.30f }, "m16a4" => new Sight { mag = 1.38f, eye = 0.11f },
        "p90" => new Sight { mag = 1.25f, eye = 0.17f, dot = true }, "awm" => new Sight { mag = 6f, eye = 0.09f, scope = true, steps = new[] { 4f, 6f, 8f, 12f } }, _ => new Sight { mag = 1f }
    };

    void OnEnable() { has = false; ads = 0f; zoom = 1f; Match(); }
    void OnDisable() { Hide(false); if (shown) { if (shown.head) shown.head.localScale = Vector3.one; shown = null; } if (shade) Destroy(shade.gameObject); if (glass != null) Ui.Show(glass, false); scoped = false; ads = 0f; zoom = 1f; }
    void Match() { if (!p || !p.body || shown == p.body) return; if (shown && shown.head) shown.head.localScale = Vector3.one; if (shade) Destroy(shade.gameObject); shown = p.body; has = false; Shade(); }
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
        if (Cycle.Mine) { Cycle.Mine.Eye(p, cam, p.Yaw, p.Pitch); if (shade) shade.position = b.head.position + Vector3.up * 0.09f; cam.fieldOfView = GameSettings.Fov; off = Vector3.zero; ads = 0f; return; }   // (CYCLES)
        Quaternion flat = Quaternion.Euler(0f, p.Yaw, 0f), look = cam.transform.rotation; float s = b.H / 1.75f;

        // the eye goes with the body's lean, not with every nod of the head
        Vector3 hd = Quaternion.Inverse(flat) * (b.head.position - p.transform.position); if (!has) mid = hd; mid = Vector3.Lerp(mid, hd, 1f - Mathf.Exp(-5f * dt)); has = true;
        Vector3 eye = cam.transform.position + flat * new Vector3(Mathf.Clamp(mid.x, -0.12f, 0.12f), 0f, Mathf.Clamp(mid.z, -0.04f, 0.30f) + 0.01f);   // (Player has put the camera 9 cm in front of the middle of the body)
        if (shade) shade.position = b.head.position + Vector3.up * 0.09f * s;

        var d = p.arms.Cur?.d; bool gun = d != null && !d.melee && b.Gun && p.arms.Info != null; var sg = gun ? Of(d) : default; float want = 0f; Vector3 to = Vector3.zero;
        if (gun)
        {
            var f = p.arms.Info; bool up = p.Aiming && !p.arms.Reloading && b.AimWeight > 0.7f && b.GunReady && b.IceT < 0f; ads = Mathf.MoveTowards(ads, up ? 1f : 0f, dt / Mathf.Max(0.12f, f.adsTime)); want = Mathf.SmoothStep(0f, 1f, ads);
            Vector3 at = b.Gun.TransformPoint(new Vector3(f.sightX, f.sightY, f.sightZ)) - b.Gun.forward * sg.eye;   // behind the rear sight, on its line
            Vector3 aimed = Quaternion.Inverse(look) * (at - eye), hip = aimed + (d.handgun ? new Vector3(-0.055f, 0.100f, -0.10f) : new Vector3(-0.085f, 0.075f, -0.03f));   // at the hip the gun lies low on the right: the eye looks past it
            to = Vector3.Lerp(Vector3.ClampMagnitude(hip, 0.30f) * b.AimWeight, aimed, want); if (power == 0f && sg.scope) power = sg.mag;
        }
        else { ads = 0f; }
        off = Vector3.Lerp(off, to, 1f - Mathf.Exp(-(ads > 0f ? Mathf.Lerp(14f, 34f, ads) : 12f) * dt));

        // breathing: the longer the gun is up the more it wanders; holding the breath (Shift) steadies it and costs air
        if (ads > 0.5f && gun)
        {
            float amp = p.arms.Info.sway * (sg.scope ? 1.5f : 1f) * want * (p.Steady ? 0.22f : 1f) * (1f + b.Velocity.magnitude * 0.5f) * (p.Stamina < 0.25f ? 1.7f : 1f), t = Time.time;
            look *= Quaternion.Euler((Mathf.PerlinNoise(23.7f, t * 0.75f) - 0.5f) * 2f * amp, (Mathf.PerlinNoise(t * 0.6f, 11.3f) - 0.5f) * 2f * amp, 0f);
        }
        cam.transform.SetPositionAndRotation(eye + look * off, look);

        float mag = Mathf.Lerp(1f, sg.scope ? Mathf.Max(1f, power) : Mathf.Max(1f, sg.mag), want); zoom = mag; cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(GameSettings.Fov * 0.5f * Mathf.Deg2Rad) / mag) * Mathf.Rad2Deg;
        scoped = gun && sg.scope && ads > 0.9f; Hide(scoped); bool draw = scoped || gun && sg.dot && ads > 0.75f;
        if (draw && glass == null) { glass = new PaintEl("fill", Paint) { pickingMode = PickingMode.Ignore }; Ui.Root.Insert(0, glass); }
        if (glass != null) { Ui.Show(glass, draw); float now = scoped ? cam.fieldOfView : 0f; if (draw && (!scoped || now != painted)) glass.MarkDirtyRepaint(); painted = draw ? now : -1f; }   // (the scope only changes with its magnification; the dot of a reflex sight moves all the time)
    }

    // the wheel changes the magnification of a scope that is being looked through
    public static bool Turn(float roll)
    {
        if (!Scoped) return false; var st = Of(I.p.arms.Cur.d).steps; if (st == null) return true; int k = 0; for (int i = 0; i < st.Length; i++) if (Mathf.Abs(st[i] - I.power) < Mathf.Abs(st[k] - I.power)) k = i;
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
            float a = Mathf.InverseLerp(0.75f, 1f, ads); g.fillColor = new Color(1f, 0.10f, 0.05f, 0.35f * a); Draw.Dot(g, q, 5.5f); g.Fill(); g.fillColor = new Color(1f, 0.16f, 0.08f, 0.95f * a); Draw.Dot(g, q, 2.6f); g.Fill(); return;
        }
        float R = r.height * 0.44f; g.fillColor = Color.black; g.BeginPath(); g.MoveTo(new Vector2(r.xMin - 2f, r.yMin - 2f)); g.LineTo(new Vector2(r.xMax + 2f, r.yMin - 2f)); g.LineTo(new Vector2(r.xMax + 2f, r.yMax + 2f)); g.LineTo(new Vector2(r.xMin - 2f, r.yMax + 2f)); g.ClosePath();
        g.MoveTo(c + new Vector2(R, 0f)); g.Arc(c, R, Angle.Degrees(0f), Angle.Degrees(360f)); g.ClosePath(); g.Fill(FillRule.OddEven);
        for (int i = 0; i < 6; i++) { g.strokeColor = new Color(0f, 0f, 0f, 0.55f - i * 0.09f); g.lineWidth = 4f; g.BeginPath(); g.Arc(c, R - 2f - i * 4f, Angle.Degrees(0f), Angle.Degrees(360f)); g.Stroke(); }
        Color ink = new Color(0.02f, 0.02f, 0.02f, 0.95f); g.strokeColor = ink; float mil = px * 0.001f; void Line(Vector2 a, Vector2 b, float w) { g.lineWidth = w; g.BeginPath(); g.MoveTo(a); g.LineTo(b); g.Stroke(); }
        for (int k = 0; k < 4; k++)
        {
            Vector2 u = k == 0 ? Vector2.right : k == 1 ? Vector2.left : k == 2 ? Vector2.up : Vector2.down, n = new Vector2(-u.y, u.x); float bold = Mathf.Min(10.5f * mil, R * 0.72f); Line(c + u * 0.35f * mil, c + u * bold, 1.6f); Line(c + u * bold, c + u * R, 5f);
            for (int m = 1; m <= 10 && m * mil < bold; m++) { float h = m % 5 == 0 ? 9f : 5f; Line(c + u * m * mil - n * h, c + u * m * mil + n * h, 1.6f); }
        }
        g.fillColor = new Color(0.85f, 0.05f, 0.03f, 1f); Draw.Dot(g, c, 1.7f); g.Fill();
    }
}
