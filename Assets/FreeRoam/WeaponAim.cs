using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Aiming down sights as with a real weapon: right mouse brings the sight picture to the eye, the camera
// zooms by the optic's magnification, mouse movement slows by the same ratio, hands sway (less while holding
// breath), and the scope or red-dot picture is drawn over the screen.
// In the stand-alone viewer keys 1-8 switch weapons, and holding Q opens the weapon wheel: point the mouse at a weapon, release Q to equip it.
// In the game (Player.I != null) the player chooses the weapon (Show) and the game's own wheel sets WheelOpen: nothing here reads those keys.
[DefaultExecutionOrder(100)]   // after the player has placed the camera this frame, so the kick and the sway added here are not overwritten
public class WeaponAim : MonoBehaviour
{
    public float SensScale { get; private set; } = 1f;
    public bool WheelOpen { get; set; }
    public ArtistView Artist => artist;
    public bool Driving;   // set by PlayerController while the player sits in a car
    public float AimAmount => aimT; public bool Whole { get; private set; } Vector2 loose;
    public float Zoom { get; private set; } = 1f;
    Camera cam;
    Transform holder;
    ArtistView artist;
    WeaponSpec spec;
    int current = -1;
    public static float DebugForceAim = -1f;
    float aimT, baseFov;
    Texture2D hole, wheelTex; Overlay overlay;
    int wheelShown = -2;
    GUIStyle labelStyle;
    const float TAU = Mathf.PI * 2f;

    public void Init(Camera c)
    {
        cam = c;
        baseFov = c.fieldOfView;
        holder = new GameObject("Weapon").transform;
        holder.SetParent(c.transform, false);
        artist = gameObject.AddComponent<ArtistView>(); artist.Init(c, holder, this);
        c.nearClipPlane = 0.02f;   // never slice the held gun
        if (Player.I == null) Select(0);   // in the game nothing is loaded until the player looks through this view with a gun in hand
    }
    // in the game the player's own field-of-view setting
    float BaseFov => Player.I != null && GameSettings.Fov > 1f ? GameSettings.Fov : baseFov;
    // knocked down, dead or in a car: the camera is outside the body, so there are no arms to see
    static bool Away { get { var p = Player.I; return p != null && (p.car != null || p.body == null || p.body.Dead || p.body.Ragdolled); } }
    // a menu or shop is open, the game is over or the player is down: no key or button reaches the gun
    public static bool InputBlocked { get { var p = Player.I; return p != null && (p.Paused || Hud.MenuOpen || Game.Over || Away); } }
    void ShowGun(bool on)
    {
        if (holder.gameObject.activeSelf == on) return;
        holder.gameObject.SetActive(on);
        if (!on) { var arms = cam.transform.Find("OwnArms"); if (arms != null) arms.gameObject.SetActive(false); }   // the hands' own script sits on the gun and stops with it; it shows them again when it runs
    }
    void OnDisable() { Whole = false; ScopeGlass.Rest(); aimT = 0f; Zoom = 1f; SensScale = 1f; WheelOpen = false; if (overlay != null) overlay.enabled = false; }

    bool sweeping;
    // F9: cycles all guns, saves GripShots/gun_N.png (project folder) and reach.txt (arm reach overshoot per hand, metres)
    IEnumerator Sweep()
    {
        sweeping = true; int keep = current;
        string dir = System.IO.Path.Combine(Application.dataPath, "..", "GripShots"); System.IO.Directory.CreateDirectory(dir);
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < WeaponData.All.Length; i++)
        {
            Select(i);
            yield return new WaitForSeconds(1.8f); yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "gun_" + i + ".png"));
            sb.AppendLine("gun " + i + " " + WeaponData.All[i].id);
            yield return null; yield return null;
        }
        System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "reach.txt"), sb.ToString());
        Select(keep); sweeping = false; Debug.Log("GripShots saved: " + dir);
    }

    public void Show(int i) { if (i >= 0 && i < WeaponData.All.Length && i != current) Select(i); }
    void Select(int i)
    {
        current = i;
        spec = WeaponData.All[i];
        artist.Equip(i, spec);
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null || spec == null || cam == null) return;
        if (Driving || Away)   // in a car: gun lowered out of sight, no aiming, no zoom, no weapon wheel
        {
            aimT = 0f; Zoom = 1f; SensScale = 1f; Whole = false; ScopeGlass.Rest();
            cam.fieldOfView = BaseFov;
            ShowGun(false); ShowOverlay(false);
            return;
        }

        bool blocked = InputBlocked;
        if (Player.I == null) ViewerKeys(kb, mouse);
        bool want = !WheelOpen && !blocked && (Player.I != null ? Player.I.Sights : mouse.rightButton.isPressed) && Player.MouseHeld && artist.CanAds;
        aimT = Mathf.MoveTowards(aimT, want ? 1f : 0f, (blocked || WheelOpen ? Time.unscaledDeltaTime : Time.deltaTime) / spec.adsTime);   // a menu stops the clock and the wheel slows it: the gun still comes down behind it
        if (DebugForceAim >= 0f) aimT = DebugForceAim;   // test switch: hold the sight picture without the mouse (set from the editor console)
        float e = aimT * aimT * (3f - 2f * aimT);   // ease in and settle on the sight
        float power = spec.sight == SightType.Integral && Player.I != null && Player.I.arms.Cur != null && Player.I.arms.Cur.optic == GunSights.THREE ? 3f : spec.magnification;   // the SAR-21's other scope
        float mag = Mathf.Lerp(1f, power, e);
        Zoom = mag;
        Whole = Arena.On && spec.sight == SightType.Integral && aimT > 0.86f;   // in a shooting match the eye goes right up to the scope: only its picture is seen
        float fovMag = spec.sight == SightType.Integral && !Arena.On ? 1f : Arena.On && spec.sight == SightType.Integral ? Mathf.Lerp(1f, power, Mathf.InverseLerp(0.55f, 1f, e)) : mag;   // an integral optic magnifies only inside its own window (a second camera in ArtistView), the world around it stays 1x
        cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(BaseFov * 0.5f * Mathf.Deg2Rad) / fovMag) * Mathf.Rad2Deg;
        SensScale = 1f / mag;
        holder.localPosition = artist.Pos(e);
        holder.localRotation = artist.Rot;
        if (Whole && Player.I) { loose = Vector2.Lerp(loose, BodyView.Loose(Player.I), 1f - Mathf.Exp(-16f * Time.deltaTime)); ScopeGlass.Show(Player.I.arms.Cur, cam.fieldOfView, Mathf.InverseLerp(0.86f, 0.98f, aimT), loose); } else { loose = Vector2.zero; ScopeGlass.Rest(); }
        ShowGun(!Whole && !(spec.sight == SightType.Scope && e > 0.85f));   // looking through the scope: only the world is seen
        ShowOverlay(WheelOpen ? Player.I == null : aimT >= 0.9f && (spec.sight == SightType.Scope || spec.sight == SightType.RedDot));
    }

    // the stand-alone viewer: F9 photographs every gun, Q opens the wheel, digits pick a model
    void ViewerKeys(Keyboard kb, Mouse mouse)
    {
        if (kb.f9Key.wasPressedThisFrame && !sweeping) StartCoroutine(Sweep());
        if (kb.qKey.wasPressedThisFrame) OpenWheel();
        if (WheelOpen)
        {
            int hover = HoverIndex(mouse.position.ReadValue());
            int shown = hover >= 0 ? hover : current;
            if (shown != wheelShown) BuildWheel(shown);
            if (kb.qKey.wasReleasedThisFrame)
            {
                if (hover >= 0 && hover != current) Select(hover);
                CloseWheel();
            }
        }
        for (int i = 0; i < WeaponData.All.Length && i < 8; i++)
            if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame && current != i) Select(i);
    }

    void LateUpdate()
    {
        if (artist != null && artist.Kick > 0.001f) cam.transform.localRotation *= Quaternion.Euler(-artist.Kick, 0f, 0f);
        if (aimT <= 0f) return;
        var kb = Keyboard.current;
        bool holdingBreath = kb != null && kb.leftShiftKey.isPressed;
        float amp = spec.swayDeg * aimT * (holdingBreath ? 0.35f : 1f);
        float t = Time.time;
        float sx = (Mathf.PerlinNoise(t * 0.6f, 11.3f) - 0.5f) * 2f * amp;
        float sy = (Mathf.PerlinNoise(23.7f, t * 0.8f) - 0.5f) * 2f * amp;
        cam.transform.localRotation *= Quaternion.Euler(sy, sx, 0f);
    }

    void OpenWheel()
    {
        WheelOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseWheel()
    {
        WheelOpen = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // which slot the mouse points at, measured clockwise from the top; -1 in the dead centre
    int HoverIndex(Vector2 m)
    {
        float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f, R = Screen.height * 0.25f;
        Vector2 d = m - new Vector2(cx, cy);
        if (d.magnitude < R * 0.3f) return -1;
        float a = Mathf.Atan2(d.x, d.y);
        if (a < 0) a += TAU;
        return Mathf.FloorToInt(a / (TAU / WeaponData.All.Length) + 0.5f) % WeaponData.All.Length;
    }

    // the wheel's ring: one segment per weapon, the highlighted one orange, thin gaps between segments
    void BuildWheel(int highlight)
    {
        const int n = 256;
        int N = WeaponData.All.Length;
        if (wheelTex == null) wheelTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float c = n * 0.5f, R = c - 2f, inner = R * 0.3f;
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float dx = x + 0.5f - c, dy = y + 0.5f - c, r = Mathf.Sqrt(dx * dx + dy * dy);
            Color col = Color.clear;
            if (r <= R && r >= inner)
            {
                float a = Mathf.Atan2(dx, dy);
                if (a < 0) a += TAU;
                float seg = a / (TAU / N);
                int idx = Mathf.FloorToInt(seg + 0.5f) % N;
                bool gap = Mathf.Abs(seg - Mathf.Floor(seg) - 0.5f) < 0.025f;
                col = gap ? Color.clear : idx == highlight ? new Color(1f, 0.62f, 0.1f, 0.92f) : new Color(0.07f, 0.07f, 0.09f, 0.82f);
            }
            px[y * n + x] = col;
        }
        wheelTex.SetPixels(px);
        wheelTex.Apply();
        wheelShown = highlight;
    }

    void DrawWheel(float cx, float cy, float R)
    {
        int N = WeaponData.All.Length;
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 16 };
            labelStyle.normal.textColor = Color.white;
        }
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(cx - R, cy - R, 2 * R, 2 * R), wheelTex);
        for (int i = 0; i < N; i++)
        {
            float a = i * TAU / N;
            float px = cx + Mathf.Sin(a) * R * 0.68f, py = cy - Mathf.Cos(a) * R * 0.68f;
            GUI.Label(new Rect(px - 90, py - 14, 180, 28), WeaponData.All[i].name, labelStyle);
        }
    }

    // What has to lie over the picture: the scope mask with its reticle, the red dot, and the viewer's wheel. It is a component of its own that is switched on only while one of them shows,
    // so Unity runs no OnGUI here the rest of the time.
    class Overlay : MonoBehaviour { public WeaponAim a; void OnGUI() { if (Event.current.type == EventType.Repaint && a != null) a.DrawOverlay(); } }
    void ShowOverlay(bool on)
    {
        if (on && overlay == null) { overlay = gameObject.AddComponent<Overlay>(); overlay.a = this; overlay.useGUILayout = false; }
        if (overlay != null && overlay.enabled != on) overlay.enabled = on;
    }
    void DrawOverlay()
    {
        float W = Screen.width, H = Screen.height, cx = W * 0.5f, cy = H * 0.5f;
        var white = Texture2D.whiteTexture;
        if (WheelOpen && Player.I == null && wheelTex != null) DrawWheel(cx, cy, H * 0.25f);
        if (spec == null || aimT < 0.9f) return;   // the SAR-21's scope and reticle are 3D parts of the rifle itself (ArtistView.BuildReticle), nothing is drawn over the screen for it
        if (spec.sight == SightType.Scope)
        {
            float R = H * 0.42f;   // radius of the eyepiece
            if (hole == null) hole = MakeHole(256);
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, W, cy - R), white);
            GUI.DrawTexture(new Rect(0, cy + R, W, H - (cy + R)), white);
            GUI.DrawTexture(new Rect(0, cy - R, cx - R, 2 * R), white);
            GUI.DrawTexture(new Rect(cx + R, cy - R, W - (cx + R), 2 * R), white);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(cx - R, cy - R, 2 * R, 2 * R), hole);   // black ring around the round view
            GUI.color = new Color(0.02f, 0.02f, 0.02f, 0.95f);             // reticle
            float th = Mathf.Max(1f, H / 540f), L = R * 0.85f, g = R * 0.06f;
            GUI.DrawTexture(new Rect(cx - L, cy - th * 0.5f, L - g, th), white);
            GUI.DrawTexture(new Rect(cx + g, cy - th * 0.5f, L - g, th), white);
            GUI.DrawTexture(new Rect(cx - th * 0.5f, cy - L, th, L - g), white);
            GUI.DrawTexture(new Rect(cx - th * 0.5f, cy + g, th, L - g), white);
            float dot = th * 3f;
            for (int i = 1; i <= 4; i++)
            {
                float d = R * 0.12f * i;
                GUI.DrawTexture(new Rect(cx + d - dot * 0.5f, cy - dot * 0.5f, dot, dot), white);
                GUI.DrawTexture(new Rect(cx - d - dot * 0.5f, cy - dot * 0.5f, dot, dot), white);
                GUI.DrawTexture(new Rect(cx - dot * 0.5f, cy + d - dot * 0.5f, dot, dot), white);
                GUI.DrawTexture(new Rect(cx - dot * 0.5f, cy - d - dot * 0.5f, dot, dot), white);
            }
        }
        else if (spec.sight == SightType.RedDot)
        {
            GUI.color = new Color(1f, 0.1f, 0.05f, 0.9f);
            float d = H * 0.01f;
            GUI.DrawTexture(new Rect(cx - d * 0.5f, cy - d * 0.5f, d, d), white);
        }
        GUI.color = Color.white;
    }

    // a round window: clear inside the eyepiece, opaque black outside, with a soft edge
    static Texture2D MakeHole(int n)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        float r = n * 0.5f;
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float dx = x + 0.5f - r, dy = y + 0.5f - r;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Clamp01((d - r * 0.97f) / (r * 0.02f));
            t.SetPixel(x, y, new Color(0f, 0f, 0f, a));
        }
        t.Apply();
        return t;
    }
}
