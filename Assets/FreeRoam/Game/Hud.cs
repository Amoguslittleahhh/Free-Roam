using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The screen: a rotating radar map (bottom left) with health and armour under it, clock / cash / wanted stars / weapon (top right),
// a speedometer with gear and rev counter in cars, a crosshair that opens with the real spread, hit markers, messages, the pause menu and the shop.
public class Hud : MonoBehaviour
{
    public static Hud I;
    public static bool MenuOpen => I != null && (I.paused || I.shop != Shop.None);
    Texture2D map, white, circle, arrow, star, starOff, ring;
    const float MPP = 1.5f;   // map metres per pixel
    int mapPx;
    static string toast; static float toastT, hitT; static bool hitHead;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; toast = null; toastT = hitT = 0f; hitHead = false; }   // Domain Reload can be off: statics would keep destroyed objects from the last Play
    bool paused; enum Shop { None, Guns, Hospital } Shop shop;
    GUIStyle big, mid, small, mono, shadow, center;
    Vector2 scroll;

    public static Hud Create(Transform parent) { var go = new GameObject("Hud"); go.transform.SetParent(parent, false); I = go.AddComponent<Hud>(); I.BuildMap(); FpsCounter.Create(parent); return I; }
    public static void Toast(string s) { toast = s; toastT = Time.unscaledTime + 3.5f; }
    public static void HitMarker(bool head) { hitT = Time.unscaledTime + 0.18f; hitHead = head; }

    void BuildMap()
    {
        float E = City.HALF + City.ROAD;
        mapPx = Mathf.CeilToInt(2f * E / MPP);
        var px = new Color32[mapPx * mapPx];
        Color32 water = new Color32(20, 34, 44, 255), road = new Color32(58, 62, 68, 255), walk = new Color32(96, 98, 100, 255), bld = new Color32(150, 152, 156, 255), park = new Color32(52, 96, 52, 255), lot = new Color32(70, 74, 80, 255), plaza = new Color32(120, 116, 104, 255);
        for (int y = 0; y < mapPx; y++)
            for (int x = 0; x < mapPx; x++)
            {
                float wx = -E + x * MPP, wz = -E + y * MPP;
                Color32 c = Mathf.Abs(wx) > City.HALF + City.ROAD * 0.5f || Mathf.Abs(wz) > City.HALF + City.ROAD * 0.5f ? new Color32(40, 60, 40, 255) : road;
                var b = City.BlockAt(wx, wz);
                if (b != null)
                {
                    c = b.kind == City.Kind.Park ? park : b.kind == City.Kind.Parking ? lot : b.kind == City.Kind.Plaza ? plaza : walk;
                    foreach (var bb in b.buildings) if (wx > bb.min.x && wx < bb.max.x && wz > bb.min.z && wz < bb.max.z) { byte v = (byte)Mathf.Clamp(120 + bb.size.y * 0.8f, 120, 230); c = new Color32(v, v, (byte)(v + 4), 255); }
                }
                px[y * mapPx + x] = c;
            }
        map = new Texture2D(mapPx, mapPx, TextureFormat.RGBA32, true); map.SetPixels32(px); map.Apply(); map.wrapMode = TextureWrapMode.Clamp; map.filterMode = FilterMode.Bilinear;
        white = Texture2D.whiteTexture;
        circle = GameKit.Tex(64, 64, (x, y) => { float d = new Vector2(x - 31.5f, y - 31.5f).magnitude; return new Color(1, 1, 1, Mathf.Clamp01(32f - d)); }, false);
        ring = GameKit.Tex(128, 128, (x, y) => { float d = new Vector2(x - 63.5f, y - 63.5f).magnitude; return new Color(1, 1, 1, Mathf.Clamp01(2f - Mathf.Abs(d - 61f)) * 0.9f); }, false);
        arrow = GameKit.Tex(64, 64, (x, y) => { float u = (x - 31.5f) / 32f, v = (y - 31.5f) / 32f; bool inside = v > -0.7f && v < 0.9f && Mathf.Abs(u) < (0.9f - v) * 0.55f && !(v < -0.2f && Mathf.Abs(u) < (-0.2f - v) * 0.9f); return inside ? Color.white : Color.clear; }, false);
        star = StarTex(true); starOff = StarTex(false);
    }
    static Texture2D StarTex(bool fill) => GameKit.Tex(64, 64, (x, y) =>
    {
        Vector2 p = new Vector2(x - 31.5f, y - 31.5f) / 30f; float a = Mathf.Atan2(p.y, p.x) + Mathf.PI / 2f, r = p.magnitude;
        float k = Mathf.Repeat(a, 2f * Mathf.PI / 5f) / (2f * Mathf.PI / 5f); float edge = Mathf.Lerp(1f, 0.45f, Mathf.Abs(k - 0.5f) * 2f); edge = Mathf.Lerp(0.45f, 1f, 1f - Mathf.Abs(k - 0.5f) * 2f);
        bool inside = r < edge; bool rim = r < edge && r > edge - 0.14f;
        return fill ? (inside ? Color.white : Color.clear) : (rim ? new Color(1, 1, 1, 0.6f) : Color.clear);
    }, false);

    void Styles()
    {
        if (big != null) return;
        big = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        mid = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
        small = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        mono = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight };
        center = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
    }

    void Update()
    {
        var kb = Keyboard.current; if (kb == null) return;
        if (kb.escapeKey.wasPressedThisFrame)
        {
            if (shop != Shop.None) shop = Shop.None; else paused = !paused;
            if (Player.I) Player.I.Paused = paused || shop != Shop.None;
            Time.timeScale = paused ? 0f : 1f;
            Cursor.lockState = MenuOpen ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = MenuOpen;
        }
        var p = Player.I; if (p == null || p.car != null) return;
        if (kb.bKey.wasPressedThisFrame && shop == Shop.None)
        {
            if (Vector3.Distance(p.transform.position, City.GunShopDoor) < 4f) shop = Shop.Guns;
            else if (Vector3.Distance(p.transform.position, City.HospitalDoor) < 4f) shop = Shop.Hospital;
            if (shop != Shop.None) { p.Paused = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }
    }

    void Text(Rect r, string s, GUIStyle st, Color c)
    {
        var old = GUI.color; GUI.color = new Color(0, 0, 0, 0.7f * c.a); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
        GUI.color = c; GUI.Label(r, s, st); GUI.color = old;
    }
    void Box(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }

    void OnGUI()
    {
        Styles();
        var p = Player.I; if (p == null) return;
        float W = Screen.width, H = Screen.height;

        if (!Game.Over) DrawRadar(p, 24, H - 24 - 230, 230);
        // health (green) and armour (blue) bars under the radar
        float bx = 24, by = H - 20;
        Box(new Rect(bx, by, 230, 8), new Color(0, 0, 0, 0.5f));
        Box(new Rect(bx, by, 150 * Mathf.Clamp01(p.body.Health / 100f), 8), p.body.Health < 30f && Mathf.Repeat(Time.time, 0.8f) < 0.4f ? new Color(0.9f, 0.2f, 0.2f) : new Color(0.3f, 0.75f, 0.35f));
        Box(new Rect(bx + 154, by, 76 * Mathf.Clamp01(p.body.Armor / 100f), 8), new Color(0.3f, 0.55f, 0.95f));
        if (p.Stamina < 0.99f) Box(new Rect(bx, by - 6, 230 * p.Stamina, 3), new Color(0.95f, 0.85f, 0.3f, 0.8f));

        // top right: clock, money, stars, weapon
        float rx = W - 24;
        Text(new Rect(rx - 300, 18, 300, 34), DayNight.Clock, mono, Color.white);
        Text(new Rect(rx - 300, 50, 300, 34), "$" + p.Money.ToString("N0"), mono, new Color(0.45f, 0.85f, 0.45f));
        for (int i = 0; i < 5; i++)
        {
            bool on = i < Crime.Stars;
            bool flash = on && !Crime.Seen && Mathf.Repeat(Time.time, 0.6f) < 0.3f;
            var o = GUI.color; GUI.color = on ? (flash ? new Color(1, 1, 1, 0.35f) : new Color(1f, 0.85f, 0.3f)) : new Color(1, 1, 1, 0.35f);
            GUI.DrawTexture(new Rect(rx - 36 - (4 - i) * 38, 88, 32, 32), on ? star : starOff); GUI.color = o;
        }
        var cur = p.arms.Cur;
        if (cur != null && !p.FirstPerson)
        {
            Text(new Rect(rx - 300, 126, 300, 30), cur.d.name.ToUpper(), new GUIStyle(mid) { alignment = TextAnchor.UpperRight }, new Color(1, 1, 1, 0.9f));
            if (!cur.d.melee) Text(new Rect(rx - 300, 154, 300, 34), p.arms.Reloading ? "RELOADING" : cur.inMag + " / " + cur.reserve, mono, cur.inMag == 0 ? new Color(1f, 0.4f, 0.3f) : Color.white);
        }

        if (p.car != null) Speedo(p.car, W, H);
        else if (!p.FirstPerson && !Game.Over) Crosshair(p, W, H);
        if (Time.unscaledTime < hitT) { var c = hitHead ? new Color(1f, 0.25f, 0.2f) : Color.white; float cx = W / 2, cy = H / 2; for (int i = 0; i < 4; i++) { var m = GUI.matrix; GUIUtility.RotateAroundPivot(45 + i * 90, new Vector2(cx, cy)); Box(new Rect(cx + 7, cy - 1, 9, 2), c); GUI.matrix = m; } }

        // prompts
        string prompt = null;
        if (p.car == null && !Game.Over)
        {
            if (Vector3.Distance(p.transform.position, City.GunShopDoor) < 4f) prompt = "B  Gun store";
            else if (Vector3.Distance(p.transform.position, City.HospitalDoor) < 4f) prompt = "B  Hospital: treatment";
            else foreach (var v in Vehicle.All) if (v && !v.Wrecked && Vector3.Distance(p.transform.position, v.DoorPoint) < 3f) { prompt = (v.driver ? "F  Take " : "F  Enter ") + v.S.name.ToLower(); break; }
        }
        if (prompt != null) { Box(new Rect(W / 2 - 160, H - 140, 320, 36), new Color(0, 0, 0, 0.55f)); Text(new Rect(W / 2 - 160, H - 140, 320, 36), prompt, center, Color.white); }
        if (Time.unscaledTime < toastT && toast != null) { Box(new Rect(W / 2 - 260, 26, 520, 40), new Color(0, 0, 0, 0.55f)); Text(new Rect(W / 2 - 260, 26, 520, 40), toast, center, Color.white); }
        if (DayNight.Rain01 > 0.2f && !Game.Over) Text(new Rect(rx - 300, 190, 300, 24), "Rain  " + Atmosphere.AirTempC.ToString("0") + "°C", new GUIStyle(small) { alignment = TextAnchor.UpperRight }, new Color(0.8f, 0.85f, 1f, 0.8f));
        else Text(new Rect(rx - 300, 190, 300, 24), Atmosphere.AirTempC.ToString("0") + "°C", new GUIStyle(small) { alignment = TextAnchor.UpperRight }, new Color(1f, 1f, 1f, 0.6f));

        if (Game.Over)
        {
            float k = Mathf.Clamp01((Time.unscaledTime - Game.OverAt) / 1.5f);
            Box(new Rect(0, H / 2 - 60, W, 120), new Color(0, 0, 0, 0.55f * k));
            Text(new Rect(0, H / 2 - 60, W, 120), Game.OverText, big, Game.OverText == "WASTED" ? new Color(0.85f, 0.15f, 0.12f, k) : new Color(0.9f, 0.9f, 0.95f, k));
        }
        if (paused) Pause(W, H);
        if (shop == Shop.Guns) GunShop(p, W, H);
        if (shop == Shop.Hospital) HospitalMenu(p, W, H);
        if (Cursor.lockState != CursorLockMode.Locked && !MenuOpen && !Game.Over) Text(new Rect(0, H / 2 + 40, W, 30), "Click to play", center, new Color(1, 1, 1, 0.8f));
    }

    void Crosshair(Player p, float W, float H)
    {
        var d = p.arms.Cur?.d; if (d == null) return;
        bool aim = Mouse.current != null && Mouse.current.rightButton.isPressed;
        float spread = d.melee ? 0f : (aim ? 0.004f : 0.03f) + d.spreadRad + p.body.Velocity.magnitude * 0.006f;
        // the gap in pixels that the spread covers at the screen's focal length
        float f = Screen.height * 0.5f / Mathf.Tan(Camera.main.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float gap = Mathf.Clamp(spread * f, 2f, 80f);
        float cx = W / 2, cy = H / 2; var c = new Color(1, 1, 1, aim ? 0.95f : 0.6f);
        Box(new Rect(cx - 1, cy - 1, 2, 2), c);
        if (d.melee) return;
        Box(new Rect(cx - gap - 8, cy - 1, 8, 2), c); Box(new Rect(cx + gap, cy - 1, 8, 2), c);
        Box(new Rect(cx - 1, cy - gap - 8, 2, 8), c); Box(new Rect(cx - 1, cy + gap, 2, 8), c);
    }

    void Speedo(Vehicle v, float W, float H)
    {
        float x = W - 260, y = H - 130;
        Box(new Rect(x, y, 236, 106), new Color(0, 0, 0, 0.45f));
        float kmh = Mathf.Abs(v.Kmh);
        Text(new Rect(x + 10, y + 4, 150, 60), kmh.ToString("0"), new GUIStyle(mid) { fontSize = 48 }, Color.white);
        Text(new Rect(x + 130, y + 30, 100, 30), "km/h", small, new Color(1, 1, 1, 0.7f));
        string g = v.gear < 0 ? "R" : v.rb.linearVelocity.magnitude < 0.3f && v.throttle < 0.1f ? "N" : v.gear.ToString();
        Text(new Rect(x + 180, y + 4, 50, 40), g, new GUIStyle(mid) { fontSize = 32, alignment = TextAnchor.UpperRight }, new Color(1f, 0.85f, 0.4f));
        float r = Mathf.Clamp01(v.rpm / v.S.redline);
        Box(new Rect(x + 10, y + 70, 216, 10), new Color(1, 1, 1, 0.15f));
        Box(new Rect(x + 10, y + 70, 216 * r, 10), r > 0.9f ? new Color(1f, 0.3f, 0.2f) : new Color(0.9f, 0.9f, 0.9f));
        Text(new Rect(x + 10, y + 82, 216, 20), (v.rpm).ToString("0") + " rpm   " + v.S.name + (v.Health < 400 ? "   DAMAGED" : ""), small, new Color(1, 1, 1, 0.7f));
    }

    void DrawRadar(Player p, float x, float y, float size)
    {
        var cam = Camera.main; if (cam == null) return;
        Vector3 c = p.car ? p.car.transform.position : p.transform.position;
        float yaw = cam.transform.eulerAngles.y;
        float range = p.car ? 260f + p.car.rb.linearVelocity.magnitude * 4f : 190f;   // metres across the radar
        float E = City.HALF + City.ROAD;
        Box(new Rect(x - 3, y - 3, size + 6, size + 6), new Color(0, 0, 0, 0.6f));
        GUI.BeginGroup(new Rect(x, y, size, size));
        float scale = size / range;   // pixels per metre
        var m = GUI.matrix;
        Vector2 pivot = new Vector2(size / 2, size / 2);
        GUIUtility.RotateAroundPivot(-yaw, pivot);
        // the map texture: world (-E,-E) at its bottom-left
        float mapSize = 2f * E * scale;
        float ox = pivot.x - (c.x + E) * scale, oy = pivot.y - (E - c.z) * scale;
        GUI.color = new Color(1, 1, 1, 0.95f); GUI.DrawTexture(new Rect(ox, oy, mapSize, mapSize), map); GUI.color = Color.white;
        Vector2 W2S(Vector3 w) => new Vector2(pivot.x + (w.x - c.x) * scale, pivot.y - (w.z - c.z) * scale);
        // search area while the police have lost sight
        if (Crime.Stars > 0 && !Crime.Seen) { float rr = (40f + Crime.Stars * 25f) * scale; var q = W2S(Crime.LastKnown); var o = GUI.color; GUI.color = new Color(0.4f, 0.5f, 1f, 0.5f); GUI.DrawTexture(new Rect(q.x - rr, q.y - rr, rr * 2, rr * 2), ring); GUI.color = o; }
        Blip(W2S(City.HospitalDoor), new Color(0.95f, 0.3f, 0.3f), 9);
        Blip(W2S(City.PoliceDoor), new Color(0.3f, 0.5f, 1f), 9);
        Blip(W2S(City.GunShopDoor), new Color(0.95f, 0.75f, 0.25f), 9);
        foreach (var cop in Crime.Cops) if (cop && !cop.h.Dead) Blip(W2S(cop.transform.position), Mathf.Repeat(Time.time, 0.5f) < 0.25f ? Color.red : new Color(0.3f, 0.5f, 1f), 6);
        foreach (var v in Vehicle.All) if (v && v.type == Vehicle.Type.Police && v.SirenOn) Blip(W2S(v.transform.position), Mathf.Repeat(Time.time, 0.5f) < 0.25f ? Color.red : new Color(0.3f, 0.5f, 1f), 8);
        GUI.matrix = m;
        GUI.EndGroup();
        // the player arrow (heading relative to the camera) and north marker
        var mm = GUI.matrix;
        float heading = (p.car ? p.car.transform.eulerAngles.y : p.transform.eulerAngles.y) - yaw;
        Vector2 ctr = new Vector2(x + size / 2, y + size / 2);
        GUIUtility.RotateAroundPivot(heading, ctr);
        GUI.DrawTexture(new Rect(ctr.x - 9, ctr.y - 9, 18, 18), arrow);
        GUI.matrix = mm;
        Vector2 n = ctr + (Vector2)(Quaternion.Euler(0, 0, -yaw) * new Vector3(0, -size / 2 + 10, 0));
        Text(new Rect(n.x - 10, n.y - 10, 20, 20), "N", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }, Color.white);
    }
    void Blip(Vector2 p, Color c, float r) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(p.x - r / 2, p.y - r / 2, r, r), circle); GUI.color = o; }

    void Pause(float W, float H)
    {
        Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
        GUILayout.BeginArea(new Rect(W / 2 - 260, H / 2 - 260, 520, 520));
        GUILayout.Label("PAUSED", new GUIStyle(big) { fontSize = 48 });
        GUILayout.Label("Mouse sensitivity  " + Player.Sens.ToString("0.00"), mid);
        Player.Sens = GUILayout.HorizontalSlider(Player.Sens, 0.2f, 3f);
        Player.InvertY = GUILayout.Toggle(Player.InvertY, "  Invert vertical look");
        GUILayout.Space(10);
        GUILayout.Label("WASD move · Shift sprint · Ctrl walk · Space jump/handbrake\nMouse look · LMB fire · RMB aim · R reload · Q / wheel / 1-9 weapons\nF enter/exit car · H horn · G siren (police car) · V first person (SAR-21 hands)\nB shop / hospital at the door · Esc pause", small);
        GUILayout.Space(10);
        GUILayout.Label("Time " + DayNight.Clock + "   Air " + Atmosphere.AirTempC.ToString("0.0") + " °C   Wind " + Atmosphere.WindMs.ToString("0.0") + " m/s", small);
        if (GUILayout.Button("Resume", GUILayout.Height(40))) { paused = false; Time.timeScale = 1f; Player.I.Paused = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        GUILayout.EndArea();
    }

    static readonly (GunDef d, int rounds)[] stock = { (Guns.Glock, 34), (Guns.MP5, 60), (Guns.R870, 16), (Guns.AK, 60), (Guns.M16, 60), (Guns.SAR21, 60), (Guns.P90, 100), (Guns.AWM, 15) };
    void GunShop(Player p, float W, float H)
    {
        Box(new Rect(W / 2 - 300, H / 2 - 280, 600, 560), new Color(0.05f, 0.05f, 0.06f, 0.92f));
        GUILayout.BeginArea(new Rect(W / 2 - 280, H / 2 - 270, 560, 540));
        GUILayout.Label("GUN STORE      $" + p.Money.ToString("N0"), mid);
        scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(420));
        foreach (var (d, rounds) in stock)
        {
            bool owned = p.arms.slots.Exists(sl => sl.d == d);
            int price = owned ? Mathf.CeilToInt(rounds * (d.cal == "338" ? 6f : d.cal == "12ga" ? 1.5f : 0.8f)) : d.price;
            GUILayout.BeginHorizontal();
            GUILayout.Label(d.name + (owned ? "  — ammo x" + rounds : "  (" + d.cal + ", " + d.mag + " rd)"), small, GUILayout.Width(330));
            GUI.enabled = p.Money >= price;
            if (GUILayout.Button("$" + price, GUILayout.Width(120), GUILayout.Height(28))) { p.Money -= price; p.arms.Give(d, owned ? rounds : d.mag + rounds); Synth.Play2D(Synth.Reload(), 0.5f); }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }
        GUILayout.BeginHorizontal();
        GUILayout.Label("Body armour (NIJ IIIA soft vest: stops handgun rounds)", small, GUILayout.Width(330));
        GUI.enabled = p.Money >= 900 && p.body.Armor < 100f;
        if (GUILayout.Button("$900", GUILayout.Width(120), GUILayout.Height(28))) { p.Money -= 900; p.body.Armor = 100f; }
        GUI.enabled = true; GUILayout.EndHorizontal();
        GUILayout.EndScrollView();
        if (GUILayout.Button("Leave (Esc)", GUILayout.Height(34))) { shop = Shop.None; p.Paused = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        GUILayout.EndArea();
    }
    void HospitalMenu(Player p, float W, float H)
    {
        Box(new Rect(W / 2 - 240, H / 2 - 110, 480, 220), new Color(0.05f, 0.05f, 0.06f, 0.92f));
        GUILayout.BeginArea(new Rect(W / 2 - 220, H / 2 - 100, 440, 200));
        GUILayout.Label("HOSPITAL — treatment", mid);
        int cost = Mathf.CeilToInt((100f - p.body.Health) * 8f);
        GUILayout.Label("Health " + p.body.Health.ToString("0") + "%.  Treatment costs $" + cost + ".", small);
        GUI.enabled = cost > 0 && p.Money >= cost;
        if (GUILayout.Button("Pay and be treated", GUILayout.Height(34))) { p.Money -= cost; p.body.Health = 100f; }
        GUI.enabled = true;
        if (GUILayout.Button("Leave (Esc)", GUILayout.Height(34))) { shop = Shop.None; p.Paused = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        GUILayout.EndArea();
    }
}
