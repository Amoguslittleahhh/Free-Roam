using System.Collections.Generic;
using UnityEngine;

// What people look like: whose clothes they wear (office, school, building site, police ...), what they have on their heads and backs, and what they hold in their hand.
// The clothes are pictures painted offline onto the three civilian bodies and the tactical one (Resources/People/Looks, made by _work/people/bake.py from the bodies' own pictures);
// caps, belts, vests, bags, umbrellas and phones are small meshes made here from the measured outline of each body and fixed to its bones.
public partial class Human
{
    public enum Folk { Casual, Office, Student, Builder, Elderly, Cleaner, Rider, Jogger, Tourist, Officer, Tactical }
    public enum Hat { None, Cap, Sun, Helmet, Police }
    public enum Thing { None, Phone, Call, Film, Umbrella, Bag, Parcel }
    [System.NonSerialized] public Folk Role; [System.NonSerialized] public int Clothes;   // which picture: two people in the same one look alike to a witness

    // which pictures suit whom (numbers of Looks/Lewis_n and Looks/Jody_n)
    static readonly int[][] men = { new[] { 14, 15, 16, 17, 18 }, new[] { 0, 1, 2, 18 }, new[] { 3, 4 }, new[] { 5, 6 }, new[] { 7, 8 }, new[] { 9 }, new[] { 10 }, new[] { 11, 12 }, new[] { 13 } };
    static readonly int[][] women = { new[] { 12, 13, 14, 15, 16 }, new[] { 0, 1, 2, 16 }, new[] { 3, 4 }, new[] { 12 }, new[] { 5, 6 }, new[] { 7 }, new[] { 8 }, new[] { 9, 10 }, new[] { 11 } };
    static readonly Dictionary<string, ResourceRequest> looks = new Dictionary<string, ResourceRequest>(); static readonly Dictionary<string, Material> worn = new Dictionary<string, Material>(); static readonly Dictionary<string, Mesh> partMeshes = new Dictionary<string, Mesh>();
    static Dictionary<string, HandHold> officerHolds;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetLooks()
    {
        looks.Clear(); foreach (var m in worn.Values) if (m) Destroy(m); worn.Clear(); foreach (var m in partMeshes.Values) if (m) Destroy(m); partMeshes.Clear(); officerHolds = null;
    }
    // read in the background while the loading screen is up; whoever is made before his picture is there waits for it
    public static void PreloadLooks()
    {
        void Ask(string n) { if (!looks.ContainsKey(n)) looks[n] = Resources.LoadAsync<Texture2D>("People/Looks/" + n); }
        for (int i = 0; i < 2; i++) { Ask("Lewis_police" + i); Ask("Jody_police" + i); } Ask("Swat_a"); Ask("Swat_b"); Ask("Vest"); for (int i = 0; i < 19; i++) Ask("Lewis_" + i); for (int i = 0; i < 17; i++) Ask("Jody_" + i);
    }
    static Texture2D Picture(string n) { if (!looks.TryGetValue(n, out var r)) looks[n] = r = Resources.LoadAsync<Texture2D>("People/Looks/" + n); return r.asset as Texture2D; }
    // a copy of the body's own material with another picture or another tint: the same shader switches, so nothing new for the build
    static Material Redo(Material from, string picture, Color tint)
    {
        if (!from) return from; string k = from.name + "|" + picture + "|" + ColorUtility.ToHtmlStringRGB(tint * 0.25f); if (worn.TryGetValue(k, out var m) && m) return m;
        m = new Material(from) { name = from.name }; if (picture != null) { var t = Picture(picture); if (t) m.SetTexture("_BaseMap", t); } m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", picture != null && picture.Contains("police") ? 0.10f : 0.20f); worn[k] = m; return m;   // cloth, not leather
    }

    // ---------- getting dressed ----------
    float wide = 1f; readonly List<Renderer> bits = new List<Renderer>(); bool bitsOff; Renderer sidearm;
    static readonly Color[] TOPTINT = { new Color(0.85f, 0.85f, 0.83f), new Color(0.13f, 0.14f, 0.16f), new Color(0.22f, 0.34f, 0.60f), new Color(0.62f, 0.18f, 0.18f), new Color(0.32f, 0.52f, 0.38f), new Color(0.85f, 0.72f, 0.36f), new Color(0.35f, 0.62f, 0.72f) };
    void Dress(Look L, GameObject model)
    {
        Role = L.cop ? L.folk == Folk.Tactical ? Folk.Tactical : Folk.Officer : L.folk; if (L.player) return;
        int body = bodyName == "Lewis" ? 0 : bodyName == "Jody" ? 1 : bodyName == "Remy" ? 2 : 3; string pic = null; bool grey = Role == Folk.Elderly;
        if (Role == Folk.Officer) { Clothes = L.set > 0 ? (L.set - 1) % 2 : Random.Range(0, 2); pic = bodyName + "_police" + Clothes; }
        else if (body < 2) { var sets = (body == 0 ? men : women)[(int)Role < men.Length ? (int)Role : 0]; Clothes = L.set > 0 ? sets[(L.set - 1) % sets.Length] : sets[Random.Range(0, sets.Length)]; pic = bodyName + "_" + Clothes; }
        else Clothes = 100 + Random.Range(0, TOPTINT.Length);
        Color skinTint = Random.value < 0.4f ? Color.white : new Color(0.86f, 0.76f, 0.68f), shorts = Color.Lerp(new Color(0.35f, 0.38f, 0.5f), new Color(1.1f, 1f, 0.85f), Random.Range(0, 4) / 3f);
        foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                if (!ms[i]) continue; string n = ms[i].name;
                if (body == 3) ms[i] = Redo(ms[i], n.StartsWith("Ch15_body1") ? "Swat_b" : "Swat_a", Color.white);
                else if (n.Contains("air")) ms[i] = body == 0 ? Redo(ms[i], null, grey ? new Color(3.2f, 3.2f, 3.2f) : Color.white) : body == 1 ? Redo(ms[i], null, grey ? new Color(1.5f, 2.3f, 2.9f) : Role == Folk.Tourist ? Color.white : new Color(0.30f, 0.36f, 0.42f)) : Redo(ms[i], null, new Color(0.20f, 0.20f, 0.21f));   // black hair is the rule here; the pictures are brown and fair
                else if (body < 2) { if (!n.Contains("lash")) ms[i] = Redo(ms[i], pic, Color.white); }
                else if (n.StartsWith("Top")) { var c = TOPTINT[Clothes - 100]; ms[i] = Redo(ms[i], null, c * 2.2f); }
                else if (n.StartsWith("Bottom")) ms[i] = Redo(ms[i], null, shorts); else if (n.StartsWith("Body")) ms[i] = Redo(ms[i], null, skinTint);
            }
            r.sharedMaterials = ms;
        }
        if (body == 3) return;
        if (Role == Folk.Officer)
        {
            var navy = GameKit.Mat(new Color(0.085f, 0.105f, 0.19f), 0.2f, key: "copcap"); var black = GameKit.Mat(new Color(0.028f, 0.028f, 0.032f), 0.38f, key: "copkit"); var steel = GameKit.Mat(new Color(0.72f, 0.74f, 0.78f), 0.62f, 0.8f, key: "copbadge");
            Fix(head, HatMesh(Hat.Police, body), navy, true); Fix(head, BadgeMesh(body), steel, false); Fix(hips, BeltMesh(body), black, false); sidearm = Fix(hips, SidearmMesh(body), black, false); Fix(chest, MicMesh(body), black, false);
            if (L.vest) { var t = Picture("Vest"); Fix(chest, VestMesh(body), t ? GameKit.Mat(Color.white, 0.14f, 0f, t, key: "copvest") : navy, true); }
            return;
        }
        var hat = L.hat; if (Role == Folk.Builder) hat = Hat.Helmet;
        if (hat != Hat.None)
        {
            int c = Random.Range(0, 4); var m = hat == Hat.Helmet ? GameKit.Mat(c < 2 ? new Color(0.92f, 0.74f, 0.08f) : c == 2 ? new Color(0.90f, 0.90f, 0.88f) : new Color(0.12f, 0.32f, 0.68f), 0.55f, key: "helmet" + c)
                : hat == Hat.Sun ? GameKit.Mat(c < 2 ? new Color(0.78f, 0.70f, 0.52f) : new Color(0.62f, 0.60f, 0.54f), 0.08f, key: "sunhat" + c / 2) : GameKit.Mat(Role == Folk.Rider ? new Color(0.72f, 0.12f, 0.24f) : c == 0 ? new Color(0.1f, 0.1f, 0.11f) : c == 1 ? new Color(0.14f, 0.2f, 0.36f) : c == 2 ? new Color(0.82f, 0.81f, 0.78f) : new Color(0.5f, 0.13f, 0.12f), 0.12f, key: "cap" + (Role == Folk.Rider ? 9 : c));
            Fix(head, HatMesh(hat, body), m, true);
        }
        if (L.pack || Role == Folk.Rider)
        {
            int c = Random.Range(0, 4); var m = Role == Folk.Rider ? GameKit.Mat(new Color(0.72f, 0.12f, 0.24f), 0.22f, key: "riderbag") : GameKit.Mat(c == 0 ? new Color(0.08f, 0.08f, 0.09f) : c == 1 ? new Color(0.14f, 0.2f, 0.34f) : c == 2 ? new Color(0.34f, 0.36f, 0.3f) : new Color(0.46f, 0.16f, 0.16f), 0.18f, key: "pack" + c);
            Fix(chest, PackMesh(body, Role == Folk.Rider), m, true);
        }
    }
    // a part made for a person one unit tall, put on while the body still stands in its rest pose, and carried by a bone from then on
    Renderer Fix(Transform bone, Mesh mesh, Material mat, bool shadow)
    {
        var g = new GameObject("part"); g.layer = LAYER; g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        g.transform.SetPositionAndRotation(transform.position, transform.rotation); g.transform.localScale = new Vector3(H * wide, H, H * wide); g.transform.SetParent(bone, true); bits.Add(r); return r;
    }
    // small things on people far away are not drawn (asked by Peds and Crime a few people at a time)
    public void Detail(bool on) { if (bitsOff != on) return; bitsOff = !on; foreach (var r in bits) if (r) r.enabled = on; if (on && sidearm) sidearm.enabled = !Gun; }
    // the pistol in the officer's holster: gone while he has it in his hand
    public void Holstered(bool on) { if (sidearm && !bitsOff && sidearm.enabled != on) sidearm.enabled = on; }

    // Pistol and submachine gun for the officers' bodies: the holds fitted on the first body, moved to these hands and fitted again on the guns' real metal (_work/people/fitholds.py)
    static HandHold OfficerHold(string body, string what, bool left) => GripHolds.Find(officerHolds ??= GripHolds.Read("People/Looks/OfficerHolds"), body, what, left);
    static HandHold HoldOf(string body, string what, bool left) => GripHolds.Get(body, what, left) ?? OfficerHold(body, what, left);
    // the same for the holds of a reload (HumanGuns.Drills looks only among the fitted ones and would find none for these bodies)
    void OfficerDrills()
    {
        if (GunId == null || GripHolds.Get(bodyName, GunId, false) != null || heldR == null) return; drillId = GunId; refillAt = 0f; HandHold G(string k, bool l) => OfficerHold(bodyName, GunId + k, l);
        hTrig = G(".trg", false); hRack = G(".rack", true); hBolt = null; hCatch = G(".catch", true); hShell = null; hPush = G(".push", true); BeltKit();
    }

    // knocked off his feet for a while (a stun gun, a shoulder), unhurt
    public void Fall(float secs, Vector3 push) { if (Dead || Ragdolled) return; StartCoroutine(GetUpLater(secs)); Ragdoll(push, Center); }

    // ---------- meshes: everything in shares of the body's height, the person facing +z ----------
    // measured on the models: the outline of the trunk in rings, every 30 degrees from the front towards the right hand (thousandths of the height)
    static readonly float[] ringY = { 0.535f, 0.555f, 0.575f, 0.60f, 0.63f, 0.66f, 0.69f, 0.72f, 0.75f, 0.775f, 0.80f };
    static readonly short[][] ring =
    {
        new short[] { 74,76,88,86,75,59,46,59,75,86,88,76, 76,78,84,82,70,53,43,52,69,82,84,78, 76,78,82,78,66,52,41,51,66,79,83,78, 71,73,78,73,60,48,42,49,60,72,77,73, 75,75,75,74,60,47,42,48,64,74,77,75, 71,74,75,73,63,49,42,46,65,72,77,73, 65,70,76,77,72,54,45,53,73,77,75,73, 61,71,82,84,82,60,50,62,82,84,82,72, 59,72,92,96,92,71,58,71,92,96,92,75, 53,63,92,98,96,75,60,74,96,98,92,65, 42,49,86,96,96,74,60,74,96,96,86,50 },
        new short[] { 74,81,94,96,91,74,59,75,91,95,94,81, 78,83,95,94,84,67,54,66,83,93,94,84, 82,86,92,92,77,54,46,55,76,91,93,88, 87,85,90,79,62,45,35,38,62,77,90,88, 93,91,87,73,51,36,33,38,50,68,85,91, 95,96,89,66,40,26,22,28,41,64,89,93, 93,103,91,71,50,31,26,29,50,71,91,103, 103,116,101,79,65,44,36,43,66,78,100,116, 95,110,102,92,80,53,44,54,81,92,102,110, 76,87,94,92,86,56,45,56,86,92,94,87, 60,65,84,88,84,50,42,53,84,88,84,63 },
        new short[] { 75,82,104,105,99,84,77,80,92,103,104,84, 74,79,94,103,100,84,77,78,96,104,101,85, 73,80,90,99,100,81,66,76,96,99,95,82, 70,76,86,97,98,90,72,82,95,95,90,79, 68,69,77,89,95,91,75,79,89,90,85,71, 65,67,77,85,94,94,79,84,90,88,78,69, 56,69,81,91,101,95,82,90,97,89,83,69, 50,71,89,99,104,99,81,94,104,98,90,74, 49,62,87,100,106,101,79,99,106,100,89,61, 48,53,81,98,106,101,77,100,106,96,80,53, 24,36,60,96,104,97,69,93,104,96,60,39 },
    };
    static float Round(int body, float y, float deg)
    {
        var a = ring[body]; int j = 0; while (j < ringY.Length - 2 && y > ringY[j + 1]) j++; float v = Mathf.Clamp01(Mathf.InverseLerp(ringY[j], ringY[j + 1], y)), u = Mathf.Repeat(deg, 360f) / 30f; int i = (int)u % 12, k = (i + 1) % 12; u -= Mathf.Floor(u);
        return Mathf.Lerp(Mathf.Lerp(a[j * 12 + i], a[j * 12 + k], u), Mathf.Lerp(a[j * 12 + 12 + i], a[j * 12 + 12 + k], u), v) * 0.001f;
    }
    static Vector3 Dir(float deg) => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad), 0f, Mathf.Cos(deg * Mathf.Deg2Rad));
    // (centre of the skull forwards, half width, half length with the hair, height of the forehead, top of the head)
    static readonly float[][] skull = { new[] { 0.015f, 0.0505f, 0.0585f, 0.946f, 1.004f }, new[] { 0.0095f, 0.0575f, 0.0765f, 0.948f, 1.001f }, new[] { 0.0065f, 0.0665f, 0.0690f, 0.942f, 1.001f } };
    static Mesh Piece(string key, System.Action<GameKit.MB> build) { if (partMeshes.TryGetValue(key, out var m) && m) return m; var mb = new GameKit.MB(); build(mb); return partMeshes[key] = mb.ToMesh(key); }

    // a sheet between rows of points; the side it is seen from is worked out from 'outward'
    static void Sheet(GameKit.MB mb, int rows, int cols, System.Func<int, int, (Vector3 p, Vector3 n, Vector2 uv)> at, System.Func<int, int, bool> cell = null)
    {
        int s = mb.v.Count; for (int j = 0; j < rows; j++) for (int i = 0; i < cols; i++) { var (p, n, uv) = at(j, i); mb.v.Add(p); mb.n.Add(n); mb.uv.Add(uv); }
        for (int j = 0; j < rows - 1; j++) for (int i = 0; i < cols - 1; i++) { if (cell != null && !cell(j, i)) continue; int a = s + j * cols + i, b = a + 1, c = a + cols, d = c + 1; Tri(mb, a, c, d); Tri(mb, a, d, b); }
    }
    static void Tri(GameKit.MB mb, int a, int b, int c)
    {
        Vector3 f = Vector3.Cross(mb.v[b] - mb.v[a], mb.v[c] - mb.v[a]); if (f.sqrMagnitude < 1e-14f) return; bool ok = Vector3.Dot(f, mb.n[a] + mb.n[b] + mb.n[c]) >= 0f; mb.t.Add(a); mb.t.Add(ok ? b : c); mb.t.Add(ok ? c : b);
    }
    static Mesh HatMesh(Hat hat, int body) => Piece("hat" + hat + body, mb =>
    {
        var k = skull[body]; bool hard = hat == Hat.Helmet; float cz = k[0], rx = k[1] + (hard ? 0.010f : 0.002f), rz = k[2] + (hard ? 0.010f : 0.002f), y0 = k[3] - (hard ? 0.004f : 0f), y1 = k[4] + (hard ? 0.030f : hat == Hat.Sun ? 0.012f : 0.010f); const int SEG = 20, R = 8;
        Sheet(mb, R, SEG + 1, (j, i) =>
        {   // the crown: upright at the rim, round at the top; a police cap stands up a little in front
            float t = j / (R - 1f), a = i * 360f / SEG, w = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(t, 2.7f)), 0.42f), up = y0 + (y1 - y0) * t + (hat == Hat.Police ? 0.012f * t * w * Mathf.Max(0f, Mathf.Cos(a * Mathf.Deg2Rad)) : 0f); Vector3 d = Dir(a);
            return (new Vector3(d.x * rx * w, up, cz + d.z * rz * w), new Vector3(d.x / rx, Mathf.Lerp(0.1f, 40f, t * t) , d.z / rz).normalized, new Vector2(i / (float)SEG, t));
        });
        for (int side = 0; side < 2; side++)   // the brim, seen from above and from below
        {
            int sd = side; Vector3 n = sd == 0 ? Vector3.up : Vector3.down;
            Sheet(mb, 3, SEG + 1, (j, i) =>
            {
                float a = i * 360f / SEG, f = Mathf.Max(0f, Mathf.Cos(a * Mathf.Deg2Rad)), outw = hat == Hat.Sun ? 0.042f : hard ? 0.007f + 0.020f * f * f : 0.046f * Mathf.Pow(Mathf.InverseLerp(0.45f, 1f, Mathf.Cos(a * Mathf.Deg2Rad)), 0.55f); float t = j / 2f; Vector3 d = Dir(a);
                float drop = (hat == Hat.Sun ? 0.010f : 0.008f * f) * t * t; return (new Vector3(d.x * (rx + outw * t), y0 - drop - sd * 0.0012f, cz + d.z * (rz + outw * t)), n, new Vector2(i / (float)SEG, t));
            });
        }
        if (hard) for (int i = -1; i <= 1; i++) Sheet(mb, 6, 2, (j, c) => { float t = j / 5f * 2f - 1f, h = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(t), 2.4f)), 0.45f); return (new Vector3(i * 0.018f + (c - 0.5f) * 0.007f, Mathf.Lerp(y0 + 0.02f, y1 + 0.003f, h), cz + t * rz * 0.93f), new Vector3(0f, 1f, t).normalized, Vector2.zero); });
    });
    static Mesh BadgeMesh(int body) => Piece("badge" + body, mb => { var k = skull[body]; mb.Cylinder(new Vector3(0f, k[3] + 0.024f, k[0] + k[2] + 0.001f), new Vector3(0f, k[3] + 0.0235f, k[0] + k[2] + 0.0045f), 0.0085f, 0.007f, 10); });
    static readonly float[] beltY = { 0.572f, 0.545f, 0.56f };
    static void OnBelt(GameKit.MB mb, int body, float deg, float w, float up, float down, float depth, float lift = 0f) { float y = beltY[body]; Vector3 d = Dir(deg), p = d * (Round(body, y, deg) - 0.002f + lift) + Vector3.up * y; if (body == 2) p.y -= 0f; mb.Box(new Vector3(-w * 0.5f, -down, 0f), new Vector3(w * 0.5f, up, depth), 1f, 1f, true, true, 0f, Matrix4x4.TRS(p, Quaternion.LookRotation(d), Vector3.one)); }
    static Mesh BeltMesh(int body) => Piece("belt" + body, mb =>
    {   // holster at the right hip, pouches, handcuffs, torch and radio on the way round
        OnBelt(mb, body, 92f, 0.026f, 0.012f, 0.062f, 0.018f); OnBelt(mb, body, 92f, 0.020f, -0.055f, 0.082f, 0.014f);
        OnBelt(mb, body, -38f, 0.026f, 0.014f, 0.030f, 0.016f); OnBelt(mb, body, -62f, 0.022f, 0.014f, 0.028f, 0.016f); OnBelt(mb, body, 48f, 0.024f, 0.012f, 0.026f, 0.014f);
        OnBelt(mb, body, -96f, 0.028f, 0.050f, 0.034f, 0.018f); OnBelt(mb, body, -100f, 0.004f, 0.095f, -0.050f, 0.004f, 0.010f); OnBelt(mb, body, 150f, 0.016f, 0.010f, 0.085f, 0.016f); OnBelt(mb, body, -150f, 0.032f, 0.013f, 0.022f, 0.014f);
        Sheet(mb, 2, 25, (j, i) => { float a = i * 15f; Vector3 d = Dir(a); return (d * (Round(body, beltY[body], a) + 0.004f) + Vector3.up * (beltY[body] + (j - 0.5f) * 0.024f), d, Vector2.zero); });
    });
    static Mesh SidearmMesh(int body) => Piece("sidearm" + body, mb => { float y = beltY[body]; Vector3 d = Dir(92f), p = d * (Round(body, y, 92f) + 0.009f) + Vector3.up * y; var m = Matrix4x4.TRS(p, Quaternion.LookRotation(d), Vector3.one); mb.Box(new Vector3(-0.008f, 0.010f, -0.006f), new Vector3(0.014f, 0.026f, 0.007f), 1f, 1f, true, true, 0f, m); mb.Box(new Vector3(0.008f, -0.020f, -0.006f), new Vector3(0.026f, 0.022f, 0.007f), 1f, 1f, true, true, 0f, m * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 14f))); });
    static Mesh MicMesh(int body) => Piece("mic" + body, mb => { const float y = 0.772f; Vector3 d = Dir(-42f), p = d * (Round(body, y, -42f) + 0.001f) + Vector3.up * y; mb.Box(new Vector3(-0.010f, -0.016f, 0f), new Vector3(0.010f, 0.016f, 0.012f), 1f, 1f, true, true, 0f, Matrix4x4.TRS(p, Quaternion.LookRotation(d), Vector3.one)); });
    static Mesh VestMesh(int body) => Piece("vest" + body, mb =>
    {
        const int R = 9, C = 25; float Y(int j) => Mathf.Lerp(0.605f, 0.800f, j / (R - 1f)); float A(int i) => -180f + i * 360f / (C - 1);
        float Out(int j, int i) { float r = 0f; for (int k = -1; k <= 1; k++) r = Mathf.Max(r, Round(body, Mathf.Min(Y(j), 0.785f), A(i) + k * 12f)); return r * 0.965f + 0.012f; }   // stiff: it spans the hollows
        bool Cell(int j, int i) { float a = Mathf.Abs((A(i) + A(i + 1)) * 0.5f); return Y(j) < 0.715f || a < 61f || a > 119f; }   // room for the arms
        Vector3 P(int j, int i, float inw) { float a = A(i); return Dir(a) * (Out(j, i) - inw) + Vector3.up * Y(j); }
        Sheet(mb, R, C, (j, i) => (P(j, i, 0f), (Dir(A(i)) + Vector3.up * 0.05f).normalized, new Vector2(0.5f - A(i) / 360f, j / (R - 1f))), Cell);
        void Lip(int j0, int i0, int j1, int i1, Vector3 n) { var uv = new Vector2(0.03f + 0.25f, 0.5f); int s = mb.v.Count; foreach (var p in new[] { P(j0, i0, 0f), P(j1, i1, 0f), P(j1, i1, 0.016f), P(j0, i0, 0.016f) }) { mb.v.Add(p); mb.n.Add(n); mb.uv.Add(uv); } Tri(mb, s, s + 1, s + 2); Tri(mb, s, s + 2, s + 3); }
        for (int j = 0; j < R - 1; j++) for (int i = 0; i < C - 1; i++)
        {
            if (!Cell(j, i)) continue; int l = (i + C - 2) % (C - 1), r = (i + 1) % (C - 1);
            if (j == 0) Lip(0, i, 0, i + 1, Vector3.down); if (j == R - 2 || !Cell(j + 1, i)) Lip(j + 1, i, j + 1, i + 1, Vector3.up); if (!Cell(j, l)) Lip(j, i, j + 1, i, -Vector3.Cross(Vector3.up, Dir(A(i)))); if (!Cell(j, r)) Lip(j, i + 1, j + 1, i + 1, Vector3.Cross(Vector3.up, Dir(A(i + 1))));
        }
    });
    static Mesh PackMesh(int body, bool box) => Piece((box ? "box" : "pack") + body, mb =>
    {
        float back = -Round(body, 0.71f, 180f) - 0.004f; if (box) { mb.Box(new Vector3(-0.112f, 0.590f, back - 0.18f), new Vector3(0.112f, 0.805f, back), 1f, 1f, true, true); mb.Box(new Vector3(-0.115f, 0.79f, back - 0.184f), new Vector3(0.115f, 0.808f, back + 0.002f), 1f, 1f, true, true); }
        else { mb.Box(new Vector3(-0.078f, 0.615f, back - 0.062f), new Vector3(0.078f, 0.775f, back), 1f, 1f, true, true); mb.Box(new Vector3(-0.064f, 0.775f, back - 0.052f), new Vector3(0.064f, 0.795f, back), 1f, 1f, true, false); mb.Box(new Vector3(-0.060f, 0.625f, back - 0.084f), new Vector3(0.060f, 0.695f, back - 0.060f), 1f, 1f, true, true); }
        foreach (float a in new[] { -36f, 36f })   // the straps: up the chest and over the shoulder
            Sheet(mb, 9, 2, (j, c) =>
            {
                float t = j / 8f, y = Mathf.Lerp(0.66f, 0.80f, Mathf.Min(1f, t / 0.75f)), g = a + (c - 0.5f) * 12f; Vector3 d = Dir(g), p = d * (Round(body, y, g) + 0.004f) + Vector3.up * y; if (t > 0.75f) { float u = (t - 0.75f) / 0.25f; p = Vector3.Lerp(p, new Vector3(p.x, 0.79f, back), u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.032f; d = Vector3.up; }
                return (p, d, Vector2.zero);
            });
    });

    // ---------- things in the hand (metres) ----------
    static Mesh ThingMesh(Thing t) => Piece("thing" + t, mb =>
    {
        if (t == Thing.Umbrella)
        {
            const int SEG = 16; mb.Cylinder(new Vector3(0f, -0.12f, 0f), new Vector3(0f, 0.80f, 0f), 0.007f, 0.006f, 6); mb.Cylinder(new Vector3(0f, -0.16f, 0f), new Vector3(0f, -0.04f, 0f), 0.013f, 0.013f, 8);
            for (int side = 0; side < 2; side++) { int sd = side; Sheet(mb, 5, SEG + 1, (j, i) => { float r = j / 4f * 0.50f, a = i * 360f / SEG, sag = i % 2 == 0 ? 0f : 0.020f * j / 4f; Vector3 d = Dir(a); return (d * (r - sag) + Vector3.up * (0.76f - 0.62f * r * r - sd * 0.003f), (sd == 0 ? 1f : -1f) * (Vector3.up + d * 1.2f * r).normalized, new Vector2(i / (float)SEG, j / 4f)); }); }
        }
        else if (t == Thing.Parcel) { mb.Box(new Vector3(-0.17f, -0.12f, -0.12f), new Vector3(0.17f, 0.12f, 0.12f), 1f, 1f, true, true); mb.Box(new Vector3(-0.025f, -0.1206f, -0.1206f), new Vector3(0.025f, 0.1206f, 0.1206f), 1f, 1f, true, true); }
        else if (t == Thing.Bag) { mb.Box(new Vector3(-0.14f, -0.40f, -0.055f), new Vector3(0.14f, -0.09f, 0.055f), 1f, 1f, true, true); foreach (float z in new[] { -0.03f, 0.03f }) { mb.Box(new Vector3(-0.055f, -0.09f, z - 0.002f), new Vector3(-0.045f, 0f, z + 0.002f)); mb.Box(new Vector3(0.045f, -0.09f, z - 0.002f), new Vector3(0.055f, 0f, z + 0.002f)); mb.Box(new Vector3(-0.055f, -0.006f, z - 0.002f), new Vector3(0.055f, 0.002f, z + 0.002f), 1f, 1f, true, true); } }
        else mb.Box(new Vector3(-0.036f, -0.075f, -0.004f), new Vector3(0.036f, 0.075f, 0.004f), 1f, 1f, true, true);
    });
    static readonly Color[] UMBRELLAS = { new Color(0.06f, 0.06f, 0.08f), new Color(0.12f, 0.2f, 0.45f), new Color(0.6f, 0.1f, 0.12f), new Color(0.2f, 0.42f, 0.32f), new Color(0.82f, 0.66f, 0.2f), new Color(0.7f, 0.72f, 0.75f) };
    Thing thing, shown; float thingW; Transform thingT; int thingHue = -1;
    [System.NonSerialized] public float Stoop;   // degrees the back is bent (old people)
    public Thing Holding => thing;
    public void Hold(Thing t) { thing = t; }
    // whatever was in the hand is gone (knocked down, dead)
    public void LetGo() { thing = shown = Thing.None; thingW = 0f; if (thingT) Destroy(thingT.gameObject); thingT = null; }
    void ShowThing()
    {
        bool same = thing == shown || IsPhone(thing) && IsPhone(shown); if (!same && thingW <= 0f || shown == Thing.None && thing != Thing.None)
        {
            if (thingT) Destroy(thingT.gameObject); thingT = null; shown = thing; if (shown == Thing.None) return; if (thingHue < 0) thingHue = Random.Range(0, UMBRELLAS.Length);
            var m = shown == Thing.Umbrella ? GameKit.Mat(UMBRELLAS[thingHue], 0.25f, key: "umbrella" + thingHue) : shown == Thing.Parcel ? GameKit.Mat(new Color(0.62f, 0.47f, 0.30f), 0.12f, key: "parcel") : shown == Thing.Bag ? GameKit.Mat(thingHue % 2 == 0 ? new Color(0.88f, 0.88f, 0.86f) : new Color(0.80f, 0.20f, 0.18f), 0.3f, key: "shopbag" + thingHue % 2) : GameKit.Mat(new Color(0.03f, 0.035f, 0.045f), 0.85f, key: "phone");
            thingT = GameKit.Render(transform, "thing", ThingMesh(IsPhone(shown) ? Thing.Phone : shown), m, shown != Thing.Phone && shown != Thing.Call && shown != Thing.Film).transform; thingT.gameObject.layer = LAYER; same = true;
        }
        if (same) shown = thing;
    }
    // ---------- at the table, and with a tray ----------
    [System.NonSerialized] public Vector3? EatFrom; [System.NonSerialized] public float EatT; [System.NonSerialized] public Transform Tray; float eatOwn; Transform spoon;   // EatFrom: the food on the table; EatT: 0 the hand at the plate, 1 at the mouth (others than the player move by themselves); Tray: carried in both hands
    void Eating(float dt)
    {
        float s = H / 1.75f; Vector3 up = transform.up, fw = transform.forward, rt = transform.right, from = EatFrom.Value; if (!IsPlayer) { if (eatOwn == 0f) eatOwn = Random.value * 5f + 0.01f; eatOwn += dt / 2.1f; float t = Mathf.Repeat(eatOwn, 1f); bool rest = (int)eatOwn % 4 == 3; EatT = rest ? 0f : t < 0.42f ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.42f, t)) : t < 0.58f ? 1f : Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.58f, 0.88f, t)); }
        spine.rotation = Quaternion.AngleAxis(9f, rt) * spine.rotation; neck.rotation = Quaternion.AngleAxis(Mathf.Lerp(20f, 9f, EatT), rt) * neck.rotation;
        Vector3 mouth = head.position + (fw * 0.088f - up * 0.031f) * s, tip = Vector3.Lerp(from + rt * 0.02f, mouth, EatT) + up * Mathf.Sin(EatT * Mathf.PI) * 0.03f, lean = (Vector3.Lerp(fw * 0.5f - up, -fw - up * 0.15f, EatT) - rt * 0.45f).normalized, grip = tip - lean * 0.13f;   // the spoon points from the hand to the food, then to the mouth
        Ik(uaR, faR, hdR, grip + rt * Mathf.Lerp(0.05f, 0.07f, EatT) * s - fw * 0.05f * (1f - EatT) + (fw * 0.03f - up * 0.115f) * (EatT * s), uaR.position + rt * 0.32f - up * 0.5f);
        for (int i = 0; i < 2; i++) { Vector3 p = finR[6] ? Vector3.Lerp(hdR.position, finR[6].position, 0.8f) : hdR.position; Ik(uaR, faR, hdR, hdR.position + (grip - p), uaR.position + rt * 0.32f - up * 0.5f); }   // the fingers hold the spoon, not the wrist: the arm moves by what they miss
        Ik(uaL, faL, hdL, from - rt * 0.24f - fw * 0.10f - up * 0.035f, uaL.position - rt * 0.30f - up * 0.5f);
        if (!spoon) { var k = new Kit(); k.Of(new Color(0.72f, 0.73f, 0.74f), 0.75f).Round(-0.005f, -0.0015f, -0.06f, 0.005f, 0.0015f, 0.10f, 0.0014f); k.Ball(new Vector3(0f, 0f, 0.118f), new Vector3(0.017f, 0.005f, 0.024f), 10); spoon = GameKit.Render(transform, "spoon", k.ToMesh("spoon"), CityArt.Paint(), false).transform; spoon.gameObject.layer = LAYER; }
        if (!spoon.gameObject.activeSelf) spoon.gameObject.SetActive(true); Vector3 palm = finR[6] ? Vector3.Lerp(hdR.position, finR[6].position, 0.8f) : hdR.position; spoon.SetPositionAndRotation(palm, Quaternion.LookRotation((tip - palm).sqrMagnitude > 1e-5f ? tip - palm : lean, up));
    }
    void HoldTray()
    {
        if (spoon && spoon.gameObject.activeSelf && !EatFrom.HasValue) spoon.gameObject.SetActive(false); if (!Tray) return; float s = H / 1.75f; Vector3 up = transform.up, fw = transform.forward, rt = transform.right, mid = chest.position + (fw * 0.36f - up * 0.20f) * s; Tray.SetPositionAndRotation(mid, transform.rotation);
        for (int e = -1; e <= 1; e += 2) { bool R = e > 0; Ik(R ? uaR : uaL, R ? faR : faL, R ? hdR : hdL, mid + rt * (e * 0.225f) - up * 0.03f - fw * 0.05f, (R ? uaR : uaL).position + rt * (e * 0.24f) - up * 0.55f - fw * 0.05f); }
    }
    static bool IsPhone(Thing t) => t == Thing.Phone || t == Thing.Call || t == Thing.Film;
    // after the clip has posed the body: the bent back, and the arm that holds something up
    void Manner(float dt)
    {
        float s = H / 1.75f; Vector3 up = transform.up, fw = transform.forward, rt = transform.right;
        if (Stoop > 0.5f && !Seated) { spine.rotation = Quaternion.AngleAxis(Stoop * 0.55f, rt) * spine.rotation; chest.rotation = Quaternion.AngleAxis(Stoop * 0.45f, rt) * chest.rotation; neck.rotation = Quaternion.AngleAxis(-Stoop * 0.7f, rt) * neck.rotation; }
        bool free = !Gun && !HandsUp && !Busy && Panic < 0.5f; bool want = free && thing != Thing.None && (thing == shown || IsPhone(thing) && IsPhone(shown)); thingW = Mathf.MoveTowards(thingW, want ? 1f : 0f, dt / 0.45f); ShowThing();
        if (!thingT) return; bool vis = thingW > 0.02f; if (thingT.gameObject.activeSelf != vis) thingT.gameObject.SetActive(vis); if (!vis) return;
        float w = Ease(thingW);
        if (shown == Thing.Bag) { if (!wheelRead) { wheelRead = true; wheelL = GripHolds.Get(bodyName, "wheel", true); wheelR = GripHolds.Get(bodyName, "wheel", false); } if (wheelR != null) Fingers(false, wheelR, null, 0f, w); Vector3 k = finR[6] ? finR[6].position : hdR.position - up * 0.09f; thingT.SetPositionAndRotation(k - up * 0.012f, transform.rotation * Quaternion.Euler(0f, 90f, 0f)); return; }
        if (shown == Thing.Parcel)
        {   // carried in front of the belly, a hand on each side
            Vector3 mid = chest.position + (fw * 0.33f - up * 0.16f) * s; Quaternion at = transform.rotation; thingT.SetPositionAndRotation(Vector3.Lerp(mid - up * 0.35f, mid, w), at);
            for (int e = -1; e <= 1; e += 2) { bool R = e > 0; var hd = R ? hdR : hdL; Vector3 to = thingT.position + rt * (e * 0.185f) - up * 0.05f - fw * 0.05f, elbow = (R ? uaR : uaL).position + rt * (e * 0.22f) - up * 0.55f - fw * 0.05f; Ik(R ? uaR : uaL, R ? faR : faL, hd, Vector3.Lerp(hd.position, to, w), elbow); }
            return;
        }
        Vector3 goal, pole; switch (shown)
        {
            case Thing.Call: goal = head.position + (rt * 0.105f + up * 0.010f + fw * 0.030f) * s; pole = uaR.position + rt * 0.35f - up * 0.45f + fw * 0.25f; break;
            case Thing.Film: goal = head.position + (fw * 0.40f - up * 0.02f + rt * 0.05f) * s; pole = uaR.position + rt * 0.25f - up * 0.6f; break;
            case Thing.Umbrella: goal = chest.position + (rt * 0.15f + fw * 0.24f + up * 0.02f) * s; pole = uaR.position + rt * 0.15f - up * 0.6f; break;
            default: goal = chest.position + (rt * 0.05f + fw * 0.30f + up * 0.03f) * s; pole = uaR.position + rt * 0.20f - up * 0.6f; break;
        }
        Ik(uaR, faR, hdR, Vector3.Lerp(hdR.position, goal, w), pole); Vector3 palm = finR[6] ? Vector3.Lerp(hdR.position, finR[6].position, 0.75f) : hdR.position;
        if (shown == Thing.Umbrella)
        {
            if (!wheelRead) { wheelRead = true; wheelL = GripHolds.Get(bodyName, "wheel", true); wheelR = GripHolds.Get(bodyName, "wheel", false); } if (wheelR != null) Fingers(false, wheelR, null, 0f, w);
            Vector3 over = Vector3.Lerp(palm + up * 0.76f, head.position + up * 0.45f * s, 0.45f); thingT.SetPositionAndRotation(palm, Quaternion.LookRotation(fw, (over - palm).normalized)); return;   // held a little aslant, so that it is above the head
        }
        if (shown == Thing.Call) thingT.SetPositionAndRotation(head.position + (rt * 0.088f + up * 0.050f + fw * 0.030f) * s, Quaternion.LookRotation(rt, up - fw * 0.35f));
        else { Vector3 eye = head.position + up * 0.07f * s, at = palm + up * 0.045f; thingT.SetPositionAndRotation(at, Quaternion.LookRotation((at - eye).normalized, up)); }
    }
}
