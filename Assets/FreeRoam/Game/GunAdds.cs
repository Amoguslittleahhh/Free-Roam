using System.Collections.Generic;
using UnityEngine;

// What can be clipped onto the SAR-21, as its maker offers it (brochure sar21/02.12; the numbers and their sources stand in Docs/SAR21_ADDONS.md):
//   on top      the scope in the carrying handle, 1.5x or 3x; or the P-Rail version: a Mil-Std-1913 rail instead of the handle, the cocking handle low on the left, and a holographic sight or a 4x scope on the rail
//   below       the M203A1 launcher with its quadrant sight, or the bayonet
// One table, one builder: every view of the rifle (his own eyes, the others', the choice before a match) gets its parts here. A part has its shape in Resources/Guns, already in the rifle's own space.
public static class GunAdds
{
    public const int NONE = 0, LAUNCHER = 1, BAYONET = 2, KINDS = 3;
    public static bool Takes(string model, int under) => under == NONE || model == "sar21" && under < KINDS;
    public static string Name(int under) => under == LAUNCHER ? "M203 launcher" : under == BAYONET ? "Bayonet" : "Nothing below";
    public static bool Rail(Arsenal.Slot s) => s != null && s.d.model == "sar21" && (s.optic == GunSights.DOT || s.optic == GunSights.SCOPE);
    public static bool Rail(string model, int optic) => model == "sar21" && (optic == GunSights.DOT || optic == GunSights.SCOPE);
    public static string Shape(string model, int optic) => Rail(model, optic) ? "sar21pr" : model;   // the mesh the gun is built from
    // nothing that changes how the rifle is held or worked: it keeps its own hand-made view
    public static bool Plain(Arsenal.Slot s) => s.under == NONE && !Rail(s);

    // ---------- weight (kg, with a full magazine) and what follows from it ----------
    const float RIFLE = 4.0f, RAIL = 3.6f, MAG = 0.46f, TUBE = 1.5f, HOLO = 0.31f, ACOG = 0.44f, KNIFE = 0.30f; public const float ROUND = 0.23f;
    public static float Kilos(Arsenal.Slot s) => s.d.model != "sar21" ? 0f : (Rail(s) ? RAIL + (s.optic == GunSights.DOT ? HOLO : ACOG) : RIFLE) + MAG + (s.under == LAUNCHER ? TUBE + (s.tubeFull ? ROUND : 0f) : s.under == BAYONET ? KNIFE : 0f);
    static float More(Arsenal.Slot s) { float k = Kilos(s); return k > 0f ? k / (RIFLE + MAG) : 1f; }
    public static float Kick(Arsenal.Slot s) => 1f / More(s);                     // the same push on a heavier rifle: it comes back more slowly
    public static float Slow(Arsenal.Slot s) => Mathf.Sqrt(More(s));              // the same arms bring it up: the time grows with the root of the weight

    // ---------- the 40 x 46 mm round (M406 / M433: 0.23 kg, 76 m/s, 400 m at most, live after 14 to 27 m, deadly within 5 m, wounds within 15 m) ----------
    public const float V0 = 76f, DRAG = 0.3374f, KILL = 5f, REACH = 15f; public const int FROM = 50, TO = 400, STEP = 25;   // DRAG: the coefficient with which it flies just the published 400 m; the marks of the quadrant sight
    const float K = 0.5f * 1.225f * DRAG * Mathf.PI * 0.25f * 0.04f * 0.04f / ROUND;
    public static Vector3 Fly(ref Vector3 v, float h) { Vector3 n = v - v * (K * v.magnitude * h) + Vector3.down * (9.81f * Arena.Gravity * h); Vector3 d = (v + n) * (0.5f * h); v = n; return d; }
    static readonly Dictionary<(int, float, float), float> lift = new Dictionary<(int, float, float), float>();
    // how far the barrel has to point above the target (degrees): flown as the round itself flies
    public static float Elevation(int range)
    {
        var key = (range, Arena.Gravity, Arena.BulletSpeed); if (lift.TryGetValue(key, out float a)) return a;
        float Far(float deg) { Vector3 v = new Vector3(0f, Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad)) * V0 * Arena.BulletSpeed, p = Vector3.zero; for (int i = 0; i < 20000; i++) { Vector3 q = p + Fly(ref v, 1f / 120f); if (q.y < 0f) return Mathf.Lerp(p.z, q.z, p.y / Mathf.Max(p.y - q.y, 1e-6f)); p = q; } return p.z; }
        float best = 30f, most = 0f; for (float d = 30f; d <= 45f; d += 1f) { float f = Far(d); if (f > most) { most = f; best = d; } } float lo = 0f, hi = best; if (most <= range) return lift[key] = best; for (int k = 0; k < 22; k++) { a = (lo + hi) * 0.5f; if (Far(a) < range) lo = a; else hi = a; } return lift[key] = a;
    }

    // ---------- building ----------
    static readonly Dictionary<string, GameObject> made = new Dictionary<string, GameObject>(); static Material pane;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { made.Clear(); lift.Clear(); pane = null; }
    public static Transform Part(string file, Transform parent)
    {
        if (!made.TryGetValue(file, out var proto) || !proto)
        {
            var ta = Resources.Load<TextAsset>("Guns/" + file); if (!ta) { Debug.LogError("Missing part Guns/" + file); return null; } var g = JsonUtility.FromJson<GunFile>(ta.text);
            proto = new GameObject("proto_" + file); proto.SetActive(false); if (Game.Root) proto.transform.SetParent(Game.Root, false); foreach (var p in g.parts)
            {
                var to = proto.transform; if (!string.IsNullOrEmpty(p.n)) { to = proto.transform.Find(p.n); if (!to) { to = new GameObject(p.n).transform; to.SetParent(proto.transform, false); to.localPosition = new Vector3(p.pv[0], p.pv[1], p.pv[2]); } }
                int n = p.v.Length / 3; var vs = new Vector3[n]; var tr = new int[n]; for (int i = 0; i < n; i++) { vs[i] = new Vector3(p.v[3 * i], p.v[3 * i + 1], p.v[3 * i + 2]); tr[i] = i; }
                var m = new Mesh { name = file, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.vertices = vs; m.triangles = tr; m.normals = GunKit.Smooth(vs, 38f); m.RecalculateBounds(); GameKit.Render(to, "part", m, Look(p), p.n != "pane").layer = Human.LAYER;
            }
            made[file] = proto;
        }
        var t = Object.Instantiate(proto, parent, false).transform; t.name = file; t.gameObject.SetActive(true); return t;
    }
    static Material Look(GunPart p)
    {
        if (p.n == "pane") return pane ? pane : pane = GameKit.Transparent(new Color(0.45f, 0.62f, 0.72f, 0.07f), 0.95f); var c = new Color(p.c[0], p.c[1], p.c[2]); float hue = Mathf.Max(c.r, c.g) - c.b;
        return hue > 0.04f ? GameKit.Mat(c, c.r > 0.4f ? 0.62f : 0.30f, c.r > 0.4f ? 0.85f : 0f, key: "round" + ColorUtility.ToHtmlStringRGB(c)) : GunKit.Mat(c, null, c.r > 0.033f ? "slide" : null);
    }
    // puts on what the slot says; the launcher's moving parts are found by name (glbarrel, glsight, gltrig)
    public static void Fit(Transform gun, string model, int optic, int under)
    {
        if (model != "sar21" || !gun) return; if (under == LAUNCHER) Part("sar21_m203", gun); else if (under == BAYONET) Part("sar21_bayonet", gun);
    }
    public static readonly Vector3 LightAt = new Vector3(-0.0130f, 0.0083f, 0.262f);   // the window of the laser, on the left under the front of the handguard
    public static readonly Vector3 TubeSight = new Vector3(-0.0340f, 0.1235f, 0.0935f), TubePivot = new Vector3(-0.0340f, 0.0900f, 0.1000f), TubeMuzzle = new Vector3(0f, -0.0385f, 0.370f), Scope = new Vector3(0f, 0.1214f, -0.156f);
}

// A 40 mm round on its way: weight, drag and spin; it only goes off when it has flown far enough to be live
public class TubeRound : MonoBehaviour
{
    Vector3 vel; float gone, live; Human by; bool dud; float dieAt; static readonly RaycastHit[] hits = new RaycastHit[12]; public static Vector3 LastHit; public static float LastFlight; float born;
    public static void Fire(Vector3 from, Vector3 dir, Human by)
    {
        var t = GunAdds.Part("gren40shot", null); var r = t.gameObject.AddComponent<TubeRound>(); t.SetPositionAndRotation(from, Quaternion.LookRotation(dir)); r.vel = dir * GunAdds.V0 * Arena.BulletSpeed * Random.Range(0.995f, 1.005f); r.by = by; r.live = Random.Range(14f, 27f); r.born = Time.time;
    }
    void Update()
    {
        if (dud) { if (Time.time > dieAt) Destroy(gameObject); return; }
        float left = Mathf.Min(Time.deltaTime, 0.05f); while (left > 0f)
        {
            float h = Mathf.Min(left, 1f / 240f); left -= h; Vector3 p = transform.position, d = GunAdds.Fly(ref vel, h); float len = d.magnitude; if (len < 1e-5f) continue; int n = Physics.RaycastNonAlloc(p, d / len, hits, len + 0.03f, ~(1 << 2), QueryTriggerInteraction.Ignore); int k = -1;
            for (int i = 0; i < n; i++) { if (hits[i].collider is CharacterController || Human.Of(hits[i].collider) == by) continue; if (k < 0 || hits[i].distance < hits[k].distance) k = i; }
            if (k >= 0) { gone += hits[k].distance; Strike(hits[k]); return; } transform.position = p + d; gone += len;
        }
        transform.rotation = Quaternion.LookRotation(vel) * Quaternion.Euler(0f, 0f, Time.time * 360f * 62f); if (Time.time - born > 30f || transform.position.y < -50f && !Arena.On) Destroy(gameObject);   // (3,700 turns a minute)
    }
    void Strike(RaycastHit h)
    {
        LastHit = h.point; LastFlight = Time.time - born; if (gone >= live) { Destroy(gameObject); Arena.Burst40(by, h.point + h.normal * 0.12f); return; }
        // too near: it has not armed itself. It hits like a hammer and falls down
        var hm = Human.Of(h.collider); if (hm != null && !hm.Dead) { hm.LastAttacker = by; hm.Damage(45f, by); } Synth.At(Synth.Thud(), h.point, 0.7f); dud = true; dieAt = Time.time + 6f; transform.position = h.point + h.normal * 0.03f; var rb = gameObject.AddComponent<Rigidbody>(); rb.mass = GunAdds.ROUND; gameObject.layer = Human.RAGDOLL; var c = gameObject.AddComponent<CapsuleCollider>(); c.direction = 2; c.radius = 0.0196f; c.height = 0.074f; rb.linearVelocity = Vector3.Reflect(vel, h.normal) * 0.12f; rb.angularVelocity = Random.insideUnitSphere * 12f;
    }
}

// The laser in the handguard (key L): a red dot where the barrel points, set parallel to it in the factory. The beam itself cannot be seen; in sunlight the dot is lost beyond a few dozen metres
[DefaultExecutionOrder(200)] public class GunLaser : MonoBehaviour
{
    public static bool Lit; static GunLaser I; Transform dot; Renderer look; MaterialPropertyBlock tone; static readonly RaycastHit[] hits = new RaycastHit[10]; public static Vector3 Dot; public static bool Shown;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Lit = false; I = null; Shown = false; }
    public static void Press(Player p) { if (p.arms.Cur == null || p.arms.Cur.d.model != "sar21") return; Lit = !Lit; if (!I) I = new GameObject("laser").AddComponent<GunLaser>(); Synth.Play2D(Synth.Click(), 0.35f); }
    void LateUpdate() { if (Player.I) Step(Player.I); }
    void Step(Player p)
    {
        var s = p.arms.Cur; bool on = Lit && s != null && s.d.model == "sar21" && !p.body.Dead && !p.body.Ragdolled && p.car == null; Vector3 at = default, dir = default;
        if (on) { if (p.ArtistOn) { on = p.fp.Artist.LaserFrom(out at, out dir); } else if (p.body.Gun && p.body.Gun.gameObject.activeInHierarchy) { at = p.body.Gun.TransformPoint(GunAdds.LightAt); dir = p.body.Gun.forward; } else on = false; }
        RaycastHit best = default; bool hit = false; if (on) { int n = Physics.RaycastNonAlloc(at, dir, hits, 400f, ~(1 << 2), QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { if (hits[i].collider is CharacterController || Human.Of(hits[i].collider) == p.body) continue; if (!hit || hits[i].distance < best.distance) { best = hits[i]; hit = true; } } }
        float day = RenderSettings.sun && RenderSettings.sun.isActiveAndEnabled ? Mathf.Clamp01(RenderSettings.sun.intensity) : 0f, reach = Mathf.Lerp(350f, 70f, day); float a = hit ? Mathf.Clamp01(1.15f - best.distance / reach) : 0f; Shown = a > 0.01f; if (!Shown) { if (dot) dot.gameObject.SetActive(false); return; }
        if (!dot)
        {
            const int N = 64; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float r = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f, core = Mathf.Clamp01((0.34f - r) * 9f), halo = Mathf.Pow(Mathf.Clamp01(1f - r), 2.4f) * 0.45f; t.SetPixel(x, y, new Color(1f, core * 0.55f, core * 0.42f, Mathf.Clamp01(core + halo))); } t.Apply();
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(g.GetComponent<Collider>()); g.name = "laser dot"; dot = g.transform; dot.SetParent(transform, false); look = g.GetComponent<Renderer>(); look.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = t }; look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tone = new MaterialPropertyBlock();
        }
        dot.gameObject.SetActive(true); Dot = best.point; float eye = p.cam ? Vector3.Distance(p.cam.transform.position, best.point) * Mathf.Tan(p.cam.fieldOfView * 0.5f * Mathf.Deg2Rad) : 1f, size = Mathf.Max(0.016f + best.distance * 0.0008f, eye * 0.0085f); dot.SetPositionAndRotation(best.point + best.normal * 0.006f, Quaternion.LookRotation(-best.normal)); dot.localScale = Vector3.one * size;
        look.GetPropertyBlock(tone); tone.SetColor("_RendererColor", new Color(1f, 1f, 1f, a)); look.SetPropertyBlock(tone);
    }
}
