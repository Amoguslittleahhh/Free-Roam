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

    // what each gun's sights are like: how far behind them the eye is, magnification (exactly the maker's: iron sights, red dots and the reflex sight of the P90 enlarge nothing), and for a scope the steps the wheel goes through
    struct Sight { public float mag, eye; public float[] steps; public bool dot, scope; }
    static readonly float[] ACOG = { 4f }, OWN = { 1.5f }, SHARP = { 3f }, LONG = { 3f, 6f, 9f, 12f };
    static Sight Of(Arsenal.Slot s) => s.tube ? new Sight { mag = 1f, eye = 0.30f } : s.d.model == "sar21" && s.optic is GunSights.IRON or GunSights.THREE ? new Sight { mag = s.optic == GunSights.THREE ? 3f : 1.5f, eye = 0.06f, scope = true, steps = s.optic == GunSights.THREE ? SHARP : OWN } : s.optic == GunSights.DOT ? new Sight { mag = 1f, eye = s.d.handgun ? 0.38f : s.d.model == "mp5" ? 0.21f : 0.16f, dot = true } : s.optic == GunSights.SCOPE ? new Sight { mag = 4f, eye = 0.07f, scope = true, steps = ACOG } : s.d.model switch
    {
        "glock17" => new Sight { mag = 1f, eye = 0.42f }, "r870" => new Sight { mag = 1f, eye = 0.15f }, "mp5" => new Sight { mag = 1f, eye = 0.21f }, "ak47" => new Sight { mag = 1f, eye = 0.30f }, "m16a4" => new Sight { mag = 1f, eye = 0.11f },
        "p90" => new Sight { mag = 1f, eye = 0.17f, dot = true }, "awm" => new Sight { mag = 6f, eye = 0.09f, scope = true, steps = LONG }, _ => new Sight { mag = 1f }
    };

    public static float EyeBehind(Arsenal.Slot s) => Of(s).eye;

    void OnEnable() { ads = 0f; zoom = 1f; Match(); }
    void OnDisable() { Hide(false); if (shown) { if (shown.head) shown.head.localScale = Vector3.one; shown = null; } if (shade) Destroy(shade.gameObject); if (glass != null) Ui.Show(glass, false); ScopeGlass.Rest(); scoped = false; ads = 0f; zoom = 1f; }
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
        if (!p || !p.FirstPerson || p.car || !p.body || p.body.Dead || p.body.Ragdolled) { if (shown && shown.head) shown.head.localScale = Vector3.one; Hide(false); if (glass != null) Ui.Show(glass, false); ScopeGlass.Rest(); scoped = false; ads = 0f; zoom = 1f; return; }
        Match(); float dt = Time.deltaTime; var b = p.body; var cam = p.cam; if (dt <= 0f || !cam) return;
        if (b.head.localScale.x > 0.01f) b.head.localScale = Vector3.one * 0.001f;
        if (Cycle.Mine) { Cycle.Mine.Eye(p, cam, p.Yaw, p.Pitch); if (shade) shade.position = b.head.position + Vector3.up * 0.09f; cam.fieldOfView = GameSettings.Fov; ScopeGlass.Rest(); scoped = false; zoom = 1f; ads = 0f; return; }   // (CYCLES)
        p.Eyes(out Vector3 eye, out Quaternion look); cam.transform.SetPositionAndRotation(eye, look); if (shade) shade.position = b.head.position + Vector3.up * 0.09f * b.H / 1.75f;
        var slot = p.arms.Cur; bool gun = slot != null && !slot.d.melee && b.Gun && p.arms.Info != null; var sg = gun ? Of(slot) : default; if (!gun) ads = 0f; float want = Mathf.SmoothStep(0f, 1f, ads);
        if (gun && sg.scope && (powerOf != slot.d || slot.d.model == "sar21")) { powerOf = slot.d; power = sg.mag; } float mag = Mathf.Lerp(1f, sg.scope ? Mathf.Max(1f, power) : Mathf.Max(1f, sg.mag), sg.scope ? Mathf.InverseLerp(0.55f, 1f, want) : want); zoom = mag; cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(GameSettings.Fov * 0.5f * Mathf.Deg2Rad) / mag) * Mathf.Rad2Deg;   // (a scope only enlarges when the eye gets to it)
        scoped = gun && sg.scope && ads > 0.86f; Hide(scoped); if (scoped) { kickSee = Vector2.Lerp(kickSee, Loose(p), 1f - Mathf.Exp(-16f * dt)); ScopeGlass.Show(slot, cam.fieldOfView, Mathf.InverseLerp(0.86f, 0.98f, ads), kickSee); } else { kickSee = Vector2.zero; ScopeGlass.Rest(); } bool draw = !scoped && gun && sg.dot && ads > 0.75f;
        if (draw && glass == null) { glass = new PaintEl("fill", Paint) { pickingMode = PickingMode.Ignore }; Ui.Root.Insert(0, glass); } if (glass != null) { Ui.Show(glass, draw); if (draw) glass.MarkDirtyRepaint(); }
    }
    Vector2 kickSee;
    // how far the eye has slipped from the middle of the eyepiece: a little on the move, more when the rifle jumps
    public static Vector2 Loose(Player p) { float go = p.body.Velocity.magnitude, t = Time.time; Vector2 kick = p.Jolt; return new Vector2(Mathf.Sin(t * 6.1f) * 0.016f * Mathf.Min(go, 4f) + kick.y * 0.05f, Mathf.Cos(t * 8.3f) * 0.012f * Mathf.Min(go, 4f) - kick.x * 0.10f); }

    // the sights come up or go down; asked for by the gun when it is posed (Human.OwnView), once a frame. Returns how far they are, eased
    public static float Step(Player p, float dt)
    {
        if (!On) return 0f; var v = I; if (v.stepped != Time.frameCount)
        {
            v.stepped = Time.frameCount; var b = p.body; bool up = p.Aiming && !p.arms.Reloading && b.AimWeight > 0.7f && b.GunReady && b.IceT < 0f && b.TossT < 0f && b.TubeT < 0f && b.StabT < 0f; v.ads = Mathf.MoveTowards(v.ads, up ? 1f : 0f, dt / Mathf.Max(0.12f, (p.arms.Info.adsTime + (p.arms.Cur.optic == GunSights.SCOPE ? 0.05f : 0f)) * GunAdds.Slow(p.arms.Cur)));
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

    // the dot of a reflex sight, which stands where the barrel points
    void Paint(Painter2D g, Rect r)
    {
        if (!p || !p.cam) return; Vector2 c = r.center; float px = r.height * 0.5f / Mathf.Tan(p.cam.fieldOfView * 0.5f * Mathf.Deg2Rad);   // pixels per unit of tangent
        {
            var b = p.body; if (!b || !b.Gun) return; Vector3 v = Quaternion.Inverse(p.cam.transform.rotation) * b.Gun.forward; if (v.z < 0.5f) return; Vector2 q = c + new Vector2(v.x / v.z, -v.y / v.z) * px; if ((q - c).magnitude > r.height * 0.06f) return;
            float a = Mathf.InverseLerp(0.75f, 1f, ads); float u = r.height / 1080f, moa = px * 0.0002909f; var slot = p.arms.Cur; void Hoop(float across, float w, Color k) { g.strokeColor = k; g.lineWidth = w; ScopeGlass.Loop(g, q, across * 0.5f * moa); } void Spot(float across, float least, Color k, Color glow) { float rad = Mathf.Max(across * 0.5f * moa, least * u); g.fillColor = glow; ScopeGlass.Round(g, q, rad * 2.1f); g.fillColor = k; ScopeGlass.Round(g, q, rad); }
            if (slot.optic != GunSights.DOT && slot.d.model == "p90")
            {   // circles of 180 and 20 MOA and a dot of 3.5, black, lit green from within
                Color green = new Color(0.25f, 1f, 0.42f, 0.95f * a), dark = new Color(0f, 0.05f, 0.01f, 0.55f * a); Hoop(180f, 3.4f * u, dark); Hoop(180f, 1.7f * u, green); Hoop(20f, 1.2f * u, green); Spot(3.5f, 0.9f, green, new Color(0.2f, 1f, 0.4f, 0.18f * a)); return;
            }
            Color red = new Color(1f, 0.16f, 0.08f, 0.97f * a), halo = new Color(1f, 0.08f, 0.04f, 0.30f * a); if (slot.d.handgun) { Spot(3.25f, 1.7f, red, halo); return; }   // the small sight on the pistol: a dot of 3.25 MOA
            // the holographic sight: a ring of 68 MOA with four short strokes and a dot of one
            Hoop(68f, 3.6f * u, halo); Hoop(68f, 1.6f * u, red); g.strokeColor = red; g.lineWidth = 1.6f * u; foreach (var d in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right }) { g.BeginPath(); g.MoveTo(q + d * 34f * moa); g.LineTo(q + d * (34f * moa + 4f * u)); g.Stroke(); } Spot(1f, 1.15f, red, halo); return;
        }
    }
}
