using System.Collections.Generic;
using UnityEngine;

// A person: a jointed skeleton with body segments of real proportions (Dempster/Winter anthropometry) and masses, a procedural gait whose stride and
// cadence follow measured human walking and running, two-bone arm IK for holding weapons and steering wheels, and a physical ragdoll on death.
// The body colliders sit on their own layer: bullets and rays hit them, but they never shove cars or people around (scripts handle contact).
public partial class Human : MonoBehaviour
{
    public const int LAYER = 8, RAGDOLL = 9;
    public enum Part { Head, Neck, Chest, Spine, Hips, UpperArm, Forearm, Hand, Thigh, Shin, Foot }
    public float H = 1.75f, Mass = 70f;
    public bool Female, IsPlayer, IsCop, Dead, Ragdolled;
    public float Health = 100f, Armor;   // armour: soft body armour (stops handgun rounds to the torso)
    public Vector3 Velocity;             // world velocity, set by whoever moves this body
    public float SeatDrop;   // how far the floor is below the cushion he sits on (0: a car)
    public bool Grounded = true, Seated, Aiming, TwoHanded = true, HandsUp;
    public Vector3 AimPoint;
    public Transform Gun;                // a held weapon model (parented to the right hand)
    public Vector3 GunGrip = new Vector3(0, -0.02f, 0), GunFore = new Vector3(0, 0, 0.3f);   // grip and forend in gun space
    public Vehicle Wheel;                // the car whose steering wheel this person holds
    public string GunId; public float GunSightY, GunButtZ; public Transform GunMag; public Vector3 GunMagRest, GunMagMid;   // the held model: sight line, butt plate, magazine
    public float ReloadT = -1f;          // 0..1 through a reload, -1 when not reloading
    [System.NonSerialized] public System.Action<Human, float, Human> OnHurt;
    bool sat, rising, unseen; public bool Unseen { get => unseen; set { if (unseen == value) return; unseen = value; if (!value) TakeSeat(); } }   // drawn at all? (set by the car or the occlusion test); back in view, a driver is sitting already
    [System.NonSerialized] public Ped Walker; [System.NonSerialized] public bool Watched; [System.NonSerialized] public float StruckUntil, ScreamAt;   // the script that walks this body, whether the crime system listens to it, the end of the last push by a car, when it may scream again
    public static readonly List<Human> All = new List<Human>();
    // whose body part is this collider? (every shot, car and driver asks: looking it up beats searching up through the parents)
    static readonly Dictionary<Collider, Human> owners = new Dictionary<Collider, Human>();
    public static Human Of(Collider c) => owners.TryGetValue(c, out var h) ? h : null;
    public Human LastAttacker;
    public float Panic;                  // 0..1, drives running and arm flailing for NPCs

    public Transform hips, spine, chest, neck, head, shL, shR, uaL, uaR, faL, faR, hdL, hdR, thL, thR, shnL, shnR, ftL, ftR;
    readonly Dictionary<Collider, Part> parts = new Dictionary<Collider, Part>();
    readonly List<Rigidbody> bodies = new List<Rigidbody>();
    float phase, hipBob;
    float ua, fa, th, sh;   // segment lengths
    Vector3 hipRest;

    static readonly Color[] SKINS = { new Color(0.93f, 0.78f, 0.65f), new Color(0.85f, 0.67f, 0.5f), new Color(0.72f, 0.53f, 0.38f), new Color(0.55f, 0.38f, 0.26f), new Color(0.4f, 0.27f, 0.18f) };
    static readonly Color[] HAIR = { new Color(0.04f, 0.035f, 0.03f), new Color(0.08f, 0.06f, 0.05f), new Color(0.2f, 0.13f, 0.08f), new Color(0.5f, 0.5f, 0.5f) };
    static readonly Color[] TOPS = { new Color(0.9f, 0.9f, 0.88f), new Color(0.1f, 0.1f, 0.12f), new Color(0.2f, 0.3f, 0.55f), new Color(0.6f, 0.15f, 0.15f), new Color(0.3f, 0.5f, 0.35f), new Color(0.85f, 0.75f, 0.45f), new Color(0.55f, 0.55f, 0.6f), new Color(0.9f, 0.6f, 0.65f), new Color(0.35f, 0.65f, 0.8f) };
    static readonly Color[] BOTTOMS = { new Color(0.12f, 0.15f, 0.25f), new Color(0.1f, 0.1f, 0.1f), new Color(0.45f, 0.4f, 0.32f), new Color(0.3f, 0.3f, 0.32f), new Color(0.2f, 0.3f, 0.45f), new Color(0.75f, 0.7f, 0.6f) };

    public static void SetupLayers()
    {
        for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(LAYER, i, true);
        Physics.IgnoreLayerCollision(RAGDOLL, LAYER, true);
        Physics.IgnoreLayerCollision(RAGDOLL, RAGDOLL, false);
    }

    public struct Look { public bool female; public float height; public Color skin, hair, top, bottom, shoes; public bool longHair, cop, player, shorts; public Folk folk; public int set; public float build; public Hat hat; public bool pack, vest, remy; }   // folk: what kind of person (their clothes, see HumanLooks); set: which clothes of that kind, from 1 (0: any); build: width against height; vest: a police vest; remy: built on the third body (shorts and jumper)
    public static Look RandomLook()
    {
        var l = new Look();
        l.female = Random.value < 0.5f;
        // Singapore adults: men 1.71 m (SD 0.07), women 1.59 m (SD 0.06) (national health survey)
        l.height = Mathf.Clamp(Gauss(l.female ? 1.59f : 1.71f, l.female ? 0.06f : 0.07f), 1.45f, 1.95f);
        l.skin = SKINS[Random.Range(0, SKINS.Length)];
        l.hair = HAIR[Random.Range(0, HAIR.Length)];
        l.top = TOPS[Random.Range(0, TOPS.Length)];
        l.bottom = BOTTOMS[Random.Range(0, BOTTOMS.Length)];
        l.shoes = Random.value < 0.5f ? new Color(0.08f, 0.08f, 0.08f) : new Color(0.85f, 0.85f, 0.85f);
        l.longHair = l.female && Random.value < 0.7f;
        l.shorts = Random.value < 0.35f;   // tropical: plenty of shorts
        l.build = Mathf.Clamp(Gauss(1f, 0.05f), 0.92f, 1.13f); l.remy = !l.female && Random.value < 0.35f; l.folk = Random.value < 0.3f ? Folk.Office : Folk.Casual;
        return l;
    }
    static float Gauss(float m, float sd) { float u = 1f - Random.value, v = Random.value; return m + sd * Mathf.Sqrt(-2f * Mathf.Log(u)) * Mathf.Cos(2f * Mathf.PI * v); }

    public static Human Create(Transform parent, Vector3 pos, Look look, string name = "Person")
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos;
        var h = go.AddComponent<Human>(); Budget.Use();
        h.Build(look); if (look.player) h.Limp(); else h.Shape(Solid.Simple);
        All.Add(h); return h;
    }

    void OnDestroy() { BeltOff(); All.Remove(this); near.Remove(this); foreach (var c in parts.Keys) owners.Remove(c); if (plain) owners.Remove(plain); }

    Material Mat(Color c, float sm = 0.25f) => GameKit.Mat(c, sm);

    // ---------- motion-captured body (Mixamo humanoid) ----------
    public Animator anim; bool mocap;
    static RuntimeAnimatorController ctrl, ctrlF; static bool triedLoad;
    static readonly Dictionary<string, Gait> gaits = new Dictionary<string, Gait>(); Gait gait;   // one for each set of clips on each body: the same clip sets every body's feet down differently
    public bool Busy => Time.time < busyUntil;   // getting up: nobody moves this body until the clip ends
    float busyUntil, airT;

    // The measured ground speed of each locomotion clip (written by MixamoSetup next to the controller), for a 1.75 m person.
    // Rings of clips around the compass (walk forward / back / left / right, and the fastest one in each direction) give the speed
    // range the animation covers in any direction; outside it the playback rate is scaled so the feet keep pace with the ground.
    // Three sets of clips: 0 empty hands (or a pistol at the side), 1 a long gun, 2 a raised pistol.
    class Gait
    {
        public struct Ring { public float v, T, real, hl, hr; public Quaternion ql, qr; }   // at one direction: ground speed, seconds of a cycle (two steps), and for the player's body: the speed of its planted feet, how deep the left and the right sole sink and the turn that sets each foot down flat (MixamoSetup.Stance)
        public class Clip { public Vector2 v; public float T = 1f, real, hl, hr; public Quaternion ql = Quaternion.identity, qr = Quaternion.identity; }
        public class Set { public readonly List<Clip> walk = new List<Clip>(), run = new List<Clip>(), mid = new List<Clip>(), top = new List<Clip>(); public Clip idle = new Clip(); public readonly List<Clip>[] All; public Set() { All = new[] { walk, run, mid, top }; } }
        public readonly Set[] sets = { new Set(), new Set(), new Set() };
        public static Gait Load(string res)
        {
            var ta = Resources.Load<TextAsset>(res); if (ta == null) return null; var g = new Gait(); var ci = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var line in ta.text.Split('\n'))
            {   // "set ring x z seconds, left foot: height and turn (4), right foot: the same, real speed"
                var f = line.Trim().Split(' '); if (f.Length < 4 || !int.TryParse(f[0], out int k)) continue; float F(int i, float d) => i < f.Length ? float.Parse(f[i], ci) : d;
                var t = g.sets[k]; var c = new Clip { v = new Vector2(F(2, 0f), F(3, 0f)), T = F(4, 1f), hl = F(5, 0f), hr = F(10, 0f), real = F(15, 0f) }; if (f.Length > 14) { c.ql = new Quaternion(F(6, 0f), F(7, 0f), F(8, 0f), F(9, 1f)); c.qr = new Quaternion(F(11, 0f), F(12, 0f), F(13, 0f), F(14, 1f)); } if (c.real < 0.3f) c.real = c.v.magnitude; if (f[1] == "idle") { t.idle = c; continue; } (f[1] == "walk" ? t.walk : f[1] == "run" ? t.run : f[1] == "mid" ? t.mid : t.top).Add(c);
            }
            return g;
        }
        // the ring in direction d (unit): between the two clips either side of it. A ring that does not go that way has speed 0.
        public static Ring At(List<Clip> ring, Vector2 d)
        {
            float a = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, best1 = 999f, best2 = 999f; Clip p = null, q = null;
            foreach (var c in ring)
            {
                if (c.v.sqrMagnitude < 1e-4f) continue;
                float da = Mathf.DeltaAngle(a, Mathf.Atan2(c.v.x, c.v.y) * Mathf.Rad2Deg);
                if (da >= 0 && da < best1) { best1 = da; p = c; }
                if (da < 0 && -da < best2) { best2 = -da; q = c; }
            }
            if (ring.Count == 1 && Mathf.Min(best1, best2) > 25f) return default; if (p == null) { p = q; best1 = best2; } if (q == null) { q = p; best2 = best1; } if (p == null) return default;
            float u = best2 / Mathf.Max(best1 + best2, 1e-3f); return new Ring { v = Mathf.Lerp(q.v.magnitude, p.v.magnitude, u), T = Mathf.Lerp(q.T, p.T, u), real = Mathf.Lerp(q.real, p.real, u), hl = Mathf.Lerp(q.hl, p.hl, u), hr = Mathf.Lerp(q.hr, p.hr, u), ql = Quaternion.Slerp(q.ql, p.ql, u), qr = Quaternion.Slerp(q.qr, p.qr, u) };
        }
    }
    static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { ctrl = ctrlF = null; outlines.Clear(); gaits.Clear(); near.Clear(); triedLoad = false; models.Clear(); All.Clear(); owners.Clear(); }   // Domain Reload can be off: statics would keep destroyed objects from the last Play
    // hands: finger joints (thumb, index, middle, ring, little x 3), the rest pose of the wrists, and how the elbows are swung
    readonly Transform[] finL = new Transform[15], finR = new Transform[15]; Quaternion restL = Quaternion.identity, restR = Quaternion.identity;
    float modelScale = 1f, swingL, swingR; string bodyName; Renderer skin;
    static GameObject Model(string n) { if (!models.TryGetValue(n, out var g)) models[n] = g = Resources.Load<GameObject>("People/" + n); return g; }

    // the warm-up loads the four bodies in the background and hands them over
    public static readonly string[] Bodies = { "Remy", "Lewis", "Jody", "Swat" };
    public static void Preload(string n, GameObject g) { if (g) models[n] = g; }
    static readonly int aVelX = Animator.StringToHash("VelX"), aVelZ = Animator.StringToHash("VelZ"), aLand = Animator.StringToHash("Land"), aFalling = Animator.StringToHash("Falling"), aCower = Animator.StringToHash("Cower"), aSeated = Animator.StringToHash("Seated"), aAim = Animator.StringToHash("Aim"), aSet = Animator.StringToHash("Set"), aJump = Animator.StringToHash("Jump");

    bool BuildMocap(Look L)
    {
        if (!triedLoad)
        {
            triedLoad = true; ctrl = Resources.Load<RuntimeAnimatorController>("People/People"); ctrlF = Resources.Load<RuntimeAnimatorController>("People/PeopleF");
        }
        string name = L.cop && L.folk == Folk.Tactical ? "Swat" : L.player || L.remy && !L.female && !L.cop && L.folk == Folk.Casual ? "Remy" : L.female ? "Jody" : "Lewis";   // ordinary officers are ordinary people in uniform; only the tactical team wears the heavy kit
        var prefab = ctrl ? Model(name) : null;
        if (prefab == null) return false;
        H = L.height; Female = L.female; IsCop = L.cop; IsPlayer = L.player;
        Mass = 23f * H * H * (Female ? 0.93f : 1f);
        var m = Instantiate(prefab, transform, false); m.name = "body";
        anim = m.GetComponent<Animator>(); if (anim == null) anim = m.AddComponent<Animator>();
        bool fem = L.female && ctrlF != null;
        anim.runtimeAnimatorController = fem ? ctrlF : ctrl; { string gn = (fem ? "PeopleF" : "People") + "_gait" + (name == (fem ? "Jody" : "Remy") ? "" : "_" + name); if (!gaits.TryGetValue(gn, out gait)) gaits[gn] = gait = Gait.Load("People/" + gn); } anim.applyRootMotion = false; anim.cullingMode = L.player ? AnimatorCullingMode.AlwaysAnimate : L.cop ? AnimatorCullingMode.CullUpdateTransforms : AnimatorCullingMode.CullCompletely;   // off-screen people keep walking but are not posed
        Transform B(HumanBodyBones b) => anim.GetBoneTransform(b);
        // scale the model to this stature (the head joint sits at about 0.87 of standing height)
        var headB = B(HumanBodyBones.Head);
        float modelH = (headB.position.y - transform.position.y) / 0.87f;
        if (modelH > 0.5f) { modelScale = H / modelH; wide = L.player || L.cop || L.build <= 0f ? 1f : L.build; m.transform.localScale = new Vector3(modelScale * wide, modelScale, modelScale * wide); }
        bodyName = name; skin = m.GetComponentInChildren<SkinnedMeshRenderer>();
        for (int i = 0; i < 15; i++) { finL[i] = B(HumanBodyBones.LeftThumbProximal + i); finR[i] = B(HumanBodyBones.RightThumbProximal + i); }
        hips = B(HumanBodyBones.Hips); spine = B(HumanBodyBones.Spine); chest = B(HumanBodyBones.Chest) ?? spine; neck = B(HumanBodyBones.Neck) ?? chest; head = headB;
        shL = B(HumanBodyBones.LeftShoulder) ?? chest; shR = B(HumanBodyBones.RightShoulder) ?? chest;
        uaL = B(HumanBodyBones.LeftUpperArm); uaR = B(HumanBodyBones.RightUpperArm); faL = B(HumanBodyBones.LeftLowerArm); faR = B(HumanBodyBones.RightLowerArm);
        hdL = B(HumanBodyBones.LeftHand); hdR = B(HumanBodyBones.RightHand); restL = hdL.localRotation; restR = hdR.localRotation;
        thL = B(HumanBodyBones.LeftUpperLeg); thR = B(HumanBodyBones.RightUpperLeg); shnL = B(HumanBodyBones.LeftLowerLeg); shnR = B(HumanBodyBones.RightLowerLeg);
        ftL = B(HumanBodyBones.LeftFoot); ftR = B(HumanBodyBones.RightFoot);
        for (int i = 0; i < 15; i++) { flatL[i] = finL[i] ? finL[i].localRotation : Quaternion.identity; flatR[i] = finR[i] ? finR[i].localRotation : Quaternion.identity; }
        Soles();
        MapTrunk(m);
        ua = Vector3.Distance(uaR.position, faR.position); fa = Vector3.Distance(faR.position, hdR.position);
        foreach (var r in m.GetComponentsInChildren<SkinnedMeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        float s = H / 1.75f;
        // colliders between each joint and the next, sized like the body segment
        ColSeg(head, null, Part.Head, 0.081f, 0.1f * s);
        ColSeg(chest, neck, Part.Chest, 0.216f, 0.15f * s);
        ColSeg(spine, chest, Part.Spine, 0.139f, 0.13f * s);
        ColSeg(hips, spine, Part.Hips, 0.142f, 0.14f * s);
        ColSeg(uaL, faL, Part.UpperArm, 0.028f, 0.05f * s); ColSeg(uaR, faR, Part.UpperArm, 0.028f, 0.05f * s);
        ColSeg(faL, hdL, Part.Forearm, 0.022f, 0.045f * s); ColSeg(faR, hdR, Part.Forearm, 0.022f, 0.045f * s);
        ColSeg(thL, shnL, Part.Thigh, 0.1f, 0.08f * s); ColSeg(thR, shnR, Part.Thigh, 0.1f, 0.08f * s);
        ColSeg(shnL, ftL, Part.Shin, 0.061f, 0.055f * s); ColSeg(shnR, ftR, Part.Shin, 0.061f, 0.055f * s);
        Joints(true);
        SetLayer(LAYER);
        foreach (var t in m.GetComponentsInChildren<Transform>()) { restLocal[t] = t.localPosition; bind.Add((t, t.localPosition, t.localRotation)); }
        Dress(L, m);
        mocap = true;
        return true;
    }

    void ColSeg(Transform b, Transform child, Part part, float massFrac, float r)
    {
        float sc0 = Mathf.Max(b.lossyScale.x, 1e-4f);
        if (child == null) { limbs.Add(new Limb12 { b = b, part = part, mass = massFrac, ball = true, c = b.InverseTransformPoint(b.position + Vector3.up * r * 0.9f), r = r / sc0 }); return; }
        Vector3 lc = b.InverseTransformPoint(child.position); int ax = Mathf.Abs(lc.x) > Mathf.Abs(lc.y) ? (Mathf.Abs(lc.x) > Mathf.Abs(lc.z) ? 0 : 2) : (Mathf.Abs(lc.y) > Mathf.Abs(lc.z) ? 1 : 2);
        limbs.Add(new Limb12 { b = b, part = part, mass = massFrac, c = lc * 0.5f, r = r / sc0, h = lc.magnitude + r / sc0 * 2f, axis = ax });
    }

    void Build(Look L)
    {
        using var span = Hitch.Span("new person"); phaseSeed = Random.value * 50f;
        if (BuildMocap(L)) return;
        H = L.height; Female = L.female; IsCop = L.cop; IsPlayer = L.player;
        float s = H / 1.75f;
        // body mass index ~23 (typical adult): m = 23 * h^2
        Mass = 23f * H * H * (Female ? 0.93f : 1f);
        float w = Female ? 0.9f : 1f;
        // segment lengths as fractions of stature (Winter, Biomechanics and Motor Control of Human Movement)
        ua = 0.186f * H; fa = 0.146f * H; th = 0.245f * H; sh = 0.246f * H;
        float hipH = 0.53f * H, footH = 0.039f * H;
        var skin = Mat(L.skin, 0.35f); var top = Mat(L.top, 0.15f); var bot = Mat(L.bottom, 0.15f); var shoe = Mat(L.shoes, 0.4f); var hairM = Mat(L.hair, 0.3f);

        hips = Bone("hips", transform, new Vector3(0, hipH, 0));
        hipRest = hips.localPosition;
        spine = Bone("spine", hips, new Vector3(0, 0.1f * s, 0));
        chest = Bone("chest", spine, new Vector3(0, 0.17f * s, 0));
        neck = Bone("neck", chest, new Vector3(0, 0.2f * s, 0));
        head = Bone("head", neck, new Vector3(0, 0.07f * s, 0));
        float shW = (Female ? 0.17f : 0.195f) * s, hipW = (Female ? 0.1f : 0.09f) * s;
        shL = Bone("shoulderL", chest, new Vector3(-shW, 0.15f * s, 0)); shR = Bone("shoulderR", chest, new Vector3(shW, 0.15f * s, 0));
        uaL = Bone("upperarmL", shL, Vector3.zero); uaR = Bone("upperarmR", shR, Vector3.zero);
        faL = Bone("forearmL", uaL, new Vector3(0, -ua, 0)); faR = Bone("forearmR", uaR, new Vector3(0, -ua, 0));
        hdL = Bone("handL", faL, new Vector3(0, -fa, 0)); hdR = Bone("handR", faR, new Vector3(0, -fa, 0));
        thL = Bone("thighL", hips, new Vector3(-hipW, -0.04f * s, 0)); thR = Bone("thighR", hips, new Vector3(hipW, -0.04f * s, 0));
        shnL = Bone("shinL", thL, new Vector3(0, -th, 0)); shnR = Bone("shinR", thR, new Vector3(0, -th, 0));
        ftL = Bone("footL", shnL, new Vector3(0, -sh, 0)); ftR = Bone("footR", shnR, new Vector3(0, -sh, 0));
        // the legs reach the ground: adjust hip height to the actual leg chain
        hips.localPosition = new Vector3(0, th + sh + footH + 0.04f * s, 0); hipRest = hips.localPosition;

        // ---- flesh ----
        Seg(hips, Vector3.zero, new Vector3(0.34f * s * (Female ? 1.08f : 1f), 0.2f * s, 0.21f * s), bot, PrimitiveType.Sphere);
        Seg(spine, new Vector3(0, 0.09f * s, 0), new Vector3(0.3f * s * w, 0.24f * s, 0.19f * s), top, PrimitiveType.Sphere);
        Seg(chest, new Vector3(0, 0.08f * s, 0.005f), new Vector3(0.38f * s * w, 0.3f * s, 0.22f * s), top, PrimitiveType.Sphere);
        if (L.cop) Seg(chest, new Vector3(0, 0.05f * s, 0), new Vector3(0.4f * s * w, 0.3f * s, 0.25f * s), Mat(new Color(0.12f, 0.14f, 0.18f), 0.2f), PrimitiveType.Sphere);   // vest
        Seg(neck, new Vector3(0, 0.03f * s, 0), new Vector3(0.11f * s, 0.06f * s, 0.11f * s), skin, PrimitiveType.Capsule);
        Seg(head, new Vector3(0, 0.1f * s, 0.01f * s), new Vector3(0.155f * s, 0.215f * s, 0.19f * s), skin, PrimitiveType.Sphere);
        Seg(head, new Vector3(0, 0.07f * s, 0.095f * s), new Vector3(0.03f * s, 0.05f * s, 0.035f * s), skin, PrimitiveType.Sphere);   // nose
        foreach (float ex in new[] { -0.033f, 0.033f })
            Seg(head, new Vector3(ex * s, 0.11f * s, 0.087f * s), new Vector3(0.022f * s, 0.014f * s, 0.01f * s), Mat(new Color(0.05f, 0.04f, 0.03f), 0.8f), PrimitiveType.Sphere);
        Seg(head, new Vector3(0, 0.15f * s, -0.005f), new Vector3(0.165f * s, 0.15f * s, 0.2f * s), hairM, PrimitiveType.Sphere);
        if (L.longHair) Seg(head, new Vector3(0, 0.05f * s, -0.07f * s), new Vector3(0.16f * s, 0.26f * s, 0.08f * s), hairM, PrimitiveType.Sphere);
        if (L.cop) Seg(head, new Vector3(0, 0.2f * s, 0.01f), new Vector3(0.2f * s, 0.06f * s, 0.23f * s), Mat(new Color(0.1f, 0.13f, 0.22f), 0.3f), PrimitiveType.Cylinder);   // cap
        bool shortSleeve = !L.cop && L.player == false;
        Limb(uaL, ua, 0.05f * s * w, shortSleeve ? top : top); Limb(uaR, ua, 0.05f * s * w, top);
        Limb(faL, fa, 0.04f * s * w, shortSleeve ? skin : top); Limb(faR, fa, 0.04f * s * w, shortSleeve ? skin : top);
        Seg(hdL, new Vector3(0, -0.08f * s, 0), new Vector3(0.05f * s, 0.18f * s, 0.085f * s), skin, PrimitiveType.Sphere);
        Seg(hdR, new Vector3(0, -0.08f * s, 0), new Vector3(0.05f * s, 0.18f * s, 0.085f * s), skin, PrimitiveType.Sphere);
        Limb(thL, th, 0.075f * s, bot); Limb(thR, th, 0.075f * s, bot);
        Limb(shnL, sh, 0.052f * s, L.shorts ? skin : bot); Limb(shnR, sh, 0.052f * s, L.shorts ? skin : bot);
        Seg(ftL, new Vector3(0, -0.035f * s, 0.06f * s), new Vector3(0.1f * s, 0.075f * s, 0.27f * s), shoe, PrimitiveType.Cube);
        Seg(ftR, new Vector3(0, -0.035f * s, 0.06f * s), new Vector3(0.1f * s, 0.075f * s, 0.27f * s), shoe, PrimitiveType.Cube);

        // ---- colliders and (sleeping, kinematic) ragdoll bodies; masses as fractions of body mass (Dempster) ----
        Col(head, Part.Head, 0.081f, new Vector3(0, 0.1f * s, 0), 0.105f * s, 0f, 1);
        Col(chest, Part.Chest, 0.216f, new Vector3(0, 0.08f * s, 0), 0.15f * s, 0.38f * s * w, 0);
        Col(spine, Part.Spine, 0.139f, new Vector3(0, 0.09f * s, 0), 0.13f * s, 0.3f * s * w, 0);
        Col(hips, Part.Hips, 0.142f, Vector3.zero, 0.13f * s, 0.34f * s, 0);
        Col(uaL, Part.UpperArm, 0.028f, new Vector3(0, -ua / 2, 0), 0.05f * s, ua, 1); Col(uaR, Part.UpperArm, 0.028f, new Vector3(0, -ua / 2, 0), 0.05f * s, ua, 1);
        Col(faL, Part.Forearm, 0.022f, new Vector3(0, -fa / 2 - 0.04f, 0), 0.045f * s, fa + 0.08f, 1); Col(faR, Part.Forearm, 0.022f, new Vector3(0, -fa / 2 - 0.04f, 0), 0.045f * s, fa + 0.08f, 1);
        Col(thL, Part.Thigh, 0.1f, new Vector3(0, -th / 2, 0), 0.08f * s, th, 1); Col(thR, Part.Thigh, 0.1f, new Vector3(0, -th / 2, 0), 0.08f * s, th, 1);
        Col(shnL, Part.Shin, 0.061f, new Vector3(0, -sh / 2 - 0.03f, 0.02f), 0.06f * s, sh + 0.06f, 1); Col(shnR, Part.Shin, 0.061f, new Vector3(0, -sh / 2 - 0.03f, 0.02f), 0.06f * s, sh + 0.06f, 1);
        Joints(false);
        SetLayer(LAYER);
        foreach (var t in GetComponentsInChildren<Transform>()) if (t != transform && t.name != "v") { restLocal[t] = t.localPosition; bind.Add((t, t.localPosition, t.localRotation)); }
    }
    readonly Dictionary<Transform, Vector3> restLocal = new Dictionary<Transform, Vector3>();

    Transform Bone(string n, Transform p, Vector3 local) { var t = new GameObject(n).transform; t.SetParent(p, false); t.localPosition = local; return t; }
    void Seg(Transform b, Vector3 pos, Vector3 size, Material m, PrimitiveType p)
    {
        var g = new GameObject("v"); g.transform.SetParent(b, false); g.transform.localPosition = pos;
        g.transform.localScale = p == PrimitiveType.Capsule || p == PrimitiveType.Cylinder ? new Vector3(size.x, size.y * 0.5f, size.z) : size;
        g.AddComponent<MeshFilter>().sharedMesh = GameKit.Prim(p);
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
    }
    void Limb(Transform b, float len, float r, Material m)
    {
        var g = new GameObject("v"); g.transform.SetParent(b, false); g.transform.localPosition = new Vector3(0, -len / 2, 0);
        g.transform.localScale = new Vector3(r * 2f, len * 0.5f + r * 0.3f, r * 2f);
        g.AddComponent<MeshFilter>().sharedMesh = GameKit.Prim(PrimitiveType.Capsule);
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
    }
    void Col(Transform b, Part part, float massFrac, Vector3 c, float r, float len, int dir) => limbs.Add(new Limb12 { b = b, part = part, mass = massFrac, ball = part == Part.Head, c = c, r = r, h = Mathf.Max(len, r * 2f), axis = dir });
    // How far a limp body's joints go (degrees), around which axis of the person as he stands straight: bending back is the negative side. (The axes used to be those of the bones, whichever way they lay: elbows and knees
    // were held in poses they could not reach, and the dead leapt about like springs.) spread: the arms point sideways in that pose; otherwise they hang down.
    void Joints(bool spread)
    {
        Vector3 rt = Vector3.right, up = Vector3.up, fw = Vector3.forward; void J(Transform b, Transform to, Vector3 axis, Vector3 swing, float lo, float hi, float s1, float s2) => links.Add(new Link { b = b, to = to, axis = axis, swing = swing, lo = lo, hi = hi, s1 = s1, s2 = s2 });
        J(spine, hips, rt, fw, -15f, 30f, 15f, 15f); J(chest, spine, rt, fw, -15f, 30f, 15f, 15f); J(head, chest, rt, fw, -35f, 40f, 30f, 35f);
        J(uaL, chest, spread ? -rt : -up, fw, -50f, 50f, 105f, 105f); J(uaR, chest, spread ? rt : -up, fw, -50f, 50f, 105f, 105f);
        J(faL, uaL, spread ? up : -rt, fw, -140f, 3f, 4f, 4f); J(faR, uaR, spread ? -up : -rt, fw, -140f, 3f, 4f, 4f);
        J(thL, hips, rt, fw, -25f, 105f, 35f, 25f); J(thR, hips, rt, fw, -25f, 105f, 35f, 25f); J(shnL, thL, rt, fw, -140f, 3f, 4f, 4f); J(shnR, thR, rt, fw, -140f, 3f, 4f, 4f);
    }

    void SetLayer(int l) { foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = l; }

    public Part PartOf(Collider c) => parts.TryGetValue(c, out var p) ? p : Part.Chest;
    public Vector3 HeadPos => head.position + Vector3.up * 0.1f * H / 1.75f;
    public Vector3 Center => chest.position;

    // ---------- wounds ----------
    // energyJ: kinetic energy the projectile left in the body. Head and upper chest (heart, great vessels) are usually immediately incapacitating.
    public void Hit(float energyJ, Collider col, Vector3 point, Vector3 dir, Human attacker, bool handgun)
    {
        if (Dead) return;
        var part = PartOf(col);
        float dmg;
        switch (part)
        {
            case Part.Head: dmg = energyJ > 60f ? 1000f : energyJ * 0.4f; break;
            case Part.Neck: dmg = 120f; break;
            case Part.Chest: dmg = energyJ / 6f; break;
            case Part.Spine: case Part.Hips: dmg = energyJ / 7f; break;
            default: dmg = energyJ / 18f; break;
        }
        if (Arena.On) { dmg = Arena.Wound(this, part, attacker, dmg, point); if (dmg <= 0f) return; }   // (a shooting match has its own rules; a round that may do no harm is no hit)
        else if (IsPlayer && Player.I && Player.I.body == this) dmg = Player.I.gear.Stop(part, energyJ, dmg, handgun);   // helmet, vest, trousers and boots each cover their own part
        else if (Armor > 0f && (part == Part.Chest || part == Part.Spine) && handgun) { Armor = Mathf.Max(0f, Armor - energyJ / 20f); dmg *= 0.12f; }   // the vest stops it; blunt trauma remains
        LastAttacker = attacker;
        Damage(dmg, attacker);
        if (Dead && !Seated) Ragdoll(dir * Mathf.Sqrt(2f * Mathf.Max(energyJ, 1f) * 0.004f) * 3f, point, col);   // killed in a seat: slumps there   // bullet momentum is small: people fall because they collapse, not because they are thrown
        else BloodPuff(point, dir);
    }

    public void Damage(float dmg, Human attacker)
    {
        if (Dead || IsPlayer && (PerfBench.Busy || Creative.On && Creative.Unhurt)) return;   // (nobody dies in a benchmark)
        Health -= dmg;
        if (Health <= 0f) { Health = 0f; Dead = true; Panic = 0f; Effects.Blood(Center, Vector3.up); if (!Seated) Ragdoll(Vector3.zero, Center); }
        OnHurt?.Invoke(this, dmg, attacker);   // after the death check, so a killing is reported as one
    }

    void BloodPuff(Vector3 p, Vector3 dir) => Effects.Blood(p, -dir);

    // ---------- what bullets and cars can touch ----------
    // Twelve shapes, one per limb, only on people near the player, or anywhere near his line of fire; everybody else has one plain capsule, and a driver far away none at all. The twelve bodies and eleven joints of a limp
    // body are made when somebody goes down. (Every one of 60 people had all of it all the time: 750 moving bodies, the largest part of the physics.) The player keeps his.
    enum Solid { None, Simple, Full }
    class Limb12 { public Transform b; public Part part; public float mass, r, h; public bool ball; public Vector3 c; public int axis; public Collider col; }
    struct Link { public Transform b, to; public Vector3 axis, swing; public float lo, hi, s1, s2; }
    readonly List<Limb12> limbs = new List<Limb12>(); readonly List<Link> links = new List<Link>(); readonly List<CharacterJoint> ties = new List<CharacterJoint>(); readonly List<(Transform t, Vector3 p, Quaternion q)> bind = new List<(Transform, Vector3, Quaternion)>();
    Solid solid = Solid.None; CapsuleCollider plain; Rigidbody root;
    static readonly List<(Vector3 p, Quaternion q)> pose = new List<(Vector3, Quaternion)>(200);

    void Shape(Solid want)
    {
        if (want == solid) return; solid = want; if (want == Solid.None && root) { Destroy(root); root = null; }
        if (want != Solid.None && !IsPlayer && bodies.Count == 0 && !root) { root = gameObject.AddComponent<Rigidbody>(); root.isKinematic = true; root.useGravity = false; root.automaticCenterOfMass = false; root.automaticInertiaTensor = false; root.interpolation = RigidbodyInterpolation.None; }   // shapes that move need a body to belong to; one does for all
        if (want == Solid.Simple && !plain) { plain = gameObject.AddComponent<CapsuleCollider>(); plain.height = H; plain.radius = 0.24f; plain.center = Vector3.up * H * 0.5f; owners[plain] = this; }
        if (plain) plain.enabled = want == Solid.Simple;
        foreach (var l in limbs)
        {
            if (!l.col)
            {
                if (want != Solid.Full) continue;
                if (l.ball) { var sc = l.b.gameObject.AddComponent<SphereCollider>(); sc.center = l.c; sc.radius = l.r; l.col = sc; } else { var cc = l.b.gameObject.AddComponent<CapsuleCollider>(); cc.direction = l.axis; cc.center = l.c; cc.radius = l.r; cc.height = l.h; l.col = cc; }
                parts[l.col] = l.part; owners[l.col] = this;
            }
            l.col.enabled = want == Solid.Full;
        }
    }
    // the bodies and joints of a limp body. A joint takes the pose it is made in as its middle, so the body stands straight for that moment.
    void Limp()
    {
        Shape(Solid.Full); if (bodies.Count > 0) return; if (root) { DestroyImmediate(root); root = null; }
        pose.Clear(); foreach (var (t, _, _) in bind) pose.Add((t.localPosition, t.localRotation)); foreach (var (t, p, q) in bind) t.SetLocalPositionAndRotation(p, q);
        foreach (var l in limbs) { var rb = l.b.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.mass = Mass * l.mass; rb.linearDamping = 0.05f; rb.angularDamping = 1.5f; rb.maxDepenetrationVelocity = 1.5f; rb.solverIterations = 12; bodies.Add(rb); }
        foreach (var k in links)
        {
            var j = k.b.gameObject.AddComponent<CharacterJoint>(); j.connectedBody = k.to.GetComponent<Rigidbody>(); j.axis = k.b.InverseTransformDirection(transform.TransformDirection(k.axis)); j.swingAxis = k.b.InverseTransformDirection(transform.TransformDirection(k.swing));
            j.lowTwistLimit = new SoftJointLimit { limit = k.lo }; j.highTwistLimit = new SoftJointLimit { limit = k.hi }; j.swing1Limit = new SoftJointLimit { limit = k.s1 }; j.swing2Limit = new SoftJointLimit { limit = k.s2 }; j.enableProjection = true; ties.Add(j);
        }
        // neighbours that overlap in the straight pose (hips and chest, the two thighs) do not push each other away
        for (int a = 0; a < limbs.Count; a++) for (int b = a + 1; b < limbs.Count; b++) { var A = limbs[a]; var B = limbs[b]; if (Physics.ComputePenetration(A.col, A.b.position, A.b.rotation, B.col, B.b.position, B.b.rotation, out _, out _)) Physics.IgnoreCollision(A.col, B.col); }
        for (int i = 0; i < bind.Count; i++) bind[i].t.SetLocalPositionAndRotation(pose[i].p, pose[i].q);
        foreach (var rb in bodies) { rb.position = rb.transform.position; rb.rotation = rb.transform.rotation; }
    }
    void Unlimp()
    {
        foreach (var j in ties) if (j) DestroyImmediate(j); ties.Clear(); foreach (var rb in bodies) if (rb) DestroyImmediate(rb); bodies.Clear(); solid = Solid.None; Shape(Solid.Full);
    }
    // a few people a frame: who needs the exact shapes?
    static int asked; 
    public static void Shapes()
    {
        if (!Player.I || All.Count == 0) return; Vector3 at = Player.I.transform.position; bool aim = Player.I.Aiming || Player.I.body && Player.I.body.Aiming; var cam = GameKit.Cam; Vector3 eye = cam ? cam.transform.position : at, fw = cam ? cam.transform.forward : Vector3.forward;
        for (int n = Mathf.Min(aim ? 16 : 6, All.Count), made = 0; n > 0 && made < 2; n--)
        {
            asked = (asked + 1) % All.Count; var h = All[asked]; if (!h || h.IsPlayer || h.Dead || h.Ragdolled || h.bodies.Count > 0) continue;
            Vector3 p = h.transform.position, d = p - eye; bool full = (p - at).sqrMagnitude < (h.solid == Solid.Full ? 60f * 60f : 50f * 50f) || aim && Vector3.Dot(d, fw) > 0.94f * d.magnitude; var want = full ? Solid.Full : h.Seated ? Solid.None : Solid.Simple;
            if (want != h.solid) { h.Shape(want); made++; }
        }
    }

    // hand the body to physics: every segment keeps the speed it had, plus an impulse at the hit point
    public void Ragdoll(Vector3 impulse, Vector3 at, Collider hit = null)
    {
        if (Ragdolled) { ((hit ? hit.attachedRigidbody : null) ?? bodies[1]).AddForceAtPosition(impulse, at, ForceMode.Impulse); return; }
        Ragdolled = true;
        if (Gun) { Drop(Gun, Velocity); Gun = null; GunMag = null; }
        if (anim) anim.enabled = false; Limp();
        SetLayer(RAGDOLL);
        foreach (var rb in bodies)
        {
            rb.isKinematic = false; rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.linearVelocity = Velocity;
        }
        var target = hit && hit.TryGetComponent<Rigidbody>(out var own) && bodies.Contains(own) ? own : bodies[1];
        target.AddForceAtPosition(impulse, at, ForceMode.Impulse);
        enabled = false;
    }

    // a gun let go of: a rigid box of the gun's own size (a plain BoxCollider was a metre wide, so it hung in the air), on the ragdoll layer so that traffic does not stop for it
    static void Drop(Transform gun, Vector3 vel)
    {
        gun.SetParent(null, true); var b = new Bounds(); bool any = false;
        foreach (var mf in gun.GetComponentsInChildren<MeshFilter>(true))
        {
            mf.gameObject.layer = RAGDOLL; if (!mf.sharedMesh) continue;
            var m = gun.worldToLocalMatrix * mf.transform.localToWorldMatrix; var mb = mf.sharedMesh.bounds; Vector3 e = m.MultiplyVector(mb.size);
            var pb = new Bounds(m.MultiplyPoint3x4(mb.center), new Vector3(Mathf.Abs(e.x), Mathf.Abs(e.y), Mathf.Abs(e.z))); if (any) b.Encapsulate(pb); else { b = pb; any = true; }
        }
        gun.gameObject.layer = RAGDOLL; var box = gun.gameObject.AddComponent<BoxCollider>(); if (any) { box.center = b.center; box.size = Vector3.Max(b.size, Vector3.one * 0.03f); }
        var rb = gun.gameObject.AddComponent<Rigidbody>(); rb.mass = 3f; rb.linearVelocity = vel;
        Destroy(gun.gameObject, 30f);
    }

    // struck by a vehicle: the body takes the car's speed at the contact (a plastic impact), thrown up over the bonnet
    public void HitByVehicle(Vector3 carVel, Vector3 at, float carMass)
    {
        if (Dead) return;
        float v = carVel.magnitude;
        // pedestrian injury risk rises steeply with impact speed: ~10% fatal at 30 km/h, ~50% at 50 km/h, ~90% at 65 km/h (Rosen & Sander 2009)
        float kmh = v * 3.6f;
        float fatal = 1f / (1f + Mathf.Exp(-(kmh - 50f) / 7f));
        Velocity = kmh < 12f ? carVel : carVel * 0.9f + Vector3.up * v * 0.25f;   // before the damage: those it kills go limp at once, and with this speed
        Damage(kmh * 1.1f + (Random.value < fatal ? 200f : 0f), null);
        if (kmh < 12f && !Dead) return;
        if (!Dead) StartCoroutine(GetUpLater(Random.Range(3f, 5f)));
        Ragdoll(Vector3.zero, at);
    }

    System.Collections.IEnumerator GetUpLater(float t)
    {
        yield return new WaitForSeconds(t);
        while (!Dead && bodies[3].linearVelocity.sqrMagnitude > 0.3f) yield return new WaitForSeconds(0.5f);
        Recover();
    }
    // stand up again where the body came to rest
    public void Recover()
    {
        if (Dead || !Ragdolled) return;
        Vector3 p = hips.position; p.y += 1f;
        float y = Physics.Raycast(p, Vector3.down, out var hit, 5f, ~((1 << LAYER) | (1 << RAGDOLL)), QueryTriggerInteraction.Ignore) ? hit.point.y : transform.position.y;
        // lying face up or face down decides how the body gets up; it stands facing away from where its head lay (feet first) when on its back,
        // and towards where its head lay when on its front (it pushes up onto its knees)
        bool faceUp = Vector3.Dot(Vector3.Cross(uaR.position - uaL.position, head.position - hips.position), Vector3.up) > 0f;   // the chest's front normal
        Vector3 headDir = Vector3.ProjectOnPlane(head.position - hips.position, Vector3.up);
        Vector3 fw = faceUp ? -headDir : headDir; if (fw.sqrMagnitude < 0.01f) fw = transform.forward;
        foreach (var rb in bodies) { rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None; } if (!IsPlayer) Unlimp();
        transform.SetPositionAndRotation(new Vector3(p.x, y, p.z), Quaternion.LookRotation(fw));
        foreach (var kv in restLocal) { kv.Key.localPosition = kv.Value; if (!mocap) kv.Key.localRotation = Quaternion.identity; }
        SetLayer(LAYER); Ragdolled = false; Velocity = Vector3.zero; enabled = true;
        if (anim)
        {
            anim.enabled = true; anim.Rebind(); if (!IsPlayer) { anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms; rising = true; }   // the clip runs on while nobody looks, or they would glide off lying down
            if (mocap)
            {   // start where the actor begins to rise (the clips open with seconds of lying still); busy until standing
                float from = faceUp ? 0.28f : 0.15f;
                anim.speed = 1f; anim.Play(faceUp ? "GetUpBack" : "GetUpFront", 0, from); anim.Update(0f);
                busyUntil = Time.time + anim.GetCurrentAnimatorStateInfo(0).length * (0.78f - from); Velocity = Vector3.zero;
            }
        }
    }

    public void PunchAnim() { if (mocap && anim) anim.SetTrigger("Punch"); }

    // ---------- animation ----------
    // the seated pose on top of the clip: hips on the cushion, feet on the pedals, hands on the wheel
    void SeatPose(bool force)
    {
        if (Bike) { BikePose(force); return; }   // (CYCLES: HumanCycle.cs)
        var model = anim.transform;
        {   // sit the pelvis on the seat cushion (the clip's own hip height differs from the car's seat)
            Vector3 want = transform.position + transform.up * 0.1f * H / 1.75f + (Wheel != null ? transform.forward * Mathf.Clamp((1.75f - H) * 0.45f, -0.04f, 0.10f) : Vector3.zero);   // short drivers slide the seat forward
            model.position -= hips.position - want;
        }
        if (Wheel != null)
        {   // feet on the pedals / footwell floor: ~0.75 m ahead of the hip and ~0.3 m below it, knees up
            float s2 = H / 1.75f;
            Vector3 fw = transform.forward, up = transform.up, rt = transform.right;
            Ik(thR, shnR, ftR, hips.position + fw * 0.78f * s2 - up * 0.32f * s2 + rt * 0.12f * s2, hips.position + fw * 0.6f + up * 0.6f);
            Ik(thL, shnL, ftL, hips.position + fw * 0.74f * s2 - up * 0.32f * s2 - rt * 0.14f * s2, hips.position + fw * 0.6f + up * 0.6f);
            HoldWheel(force);
        }
        else if (SeatDrop > 0f)
        {   // an ordinary seat: both feet flat on the floor in front of it (the clip's own legs hung through the upper deck of a bus)
            float s2 = H / 1.75f; Vector3 fw = transform.forward, up = transform.up, rt = transform.right, floor = transform.position - up * (SeatDrop - 0.09f * s2);
            Ik(thR, shnR, ftR, floor + fw * 0.44f * s2 + rt * 0.11f * s2, hips.position + fw * 0.8f + up * 0.4f); Ik(thL, shnL, ftL, floor + fw * 0.41f * s2 - rt * 0.11f * s2, hips.position + fw * 0.8f + up * 0.4f);
        }
    }
    // sits down at once and wholly, seen or not (also somebody shot in the seat before anybody had looked at him)
    void TakeSeat()
    {
        if (!mocap || !anim || !anim.enabled || !Seated) return; var mode = anim.cullingMode; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; if (!Dead) Gear(0.02f); anim.Update(0.5f); anim.Update(0.5f);
        anim.transform.localPosition = Vector3.zero; anim.transform.localRotation = Quaternion.identity; SeatPose(true); anim.cullingMode = mode;
    }
    void LateUpdate()
    {
        ShouldersBack(); TossStep(Time.deltaTime); if (Dead) return;
        using var span = Hitch.Span("poses");
        if (mocap)
        {
            Vector3 hv = Velocity; hv.y = 0f;
            float dtA = Time.deltaTime; if (dtA <= 0f) return;
            if (!Seated) sat = false; else if (!IsPlayer) { if (!sat) { sat = true; TakeSeat(); return; } if (Unseen) return; }   // behind the dark panes of a far car, or behind a building
            if (geared != Time.frameCount) Gear(dtA);
            var model = anim.transform; Sway(model, hv, dtA);
            if (Seated) SeatPose(false);
            if (Seated) { if (Wheel == null && Gun) HoldGun(); else if (Wheel == null && EatFrom.HasValue && (IsPlayer || Posed)) Eating(dtA); else if (Wheel == null && !IsPlayer && Posed) Manner(dtA); HoldTray(); Carried(); return; }
            bool shown = !HandsUp && !(IsPlayer && Player.I && Player.I.ArtistOn); if (Gun && Gun.gameObject.activeSelf != shown) Gun.gameObject.SetActive(shown);   // (the SAR-21 has its own view: a second one used to hang in the picture beside it)
              // the police have it
            if (HandsUp)
            {   // hands raised: palms beside the head, elbows out and down
                float s3 = H / 1.75f; Vector3 up = transform.up, rt = transform.right, fw2 = transform.forward;
                Ik(uaL, faL, hdL, head.position + up * 0.22f * s3 - rt * 0.24f * s3 + fw2 * 0.04f, uaL.position - rt * 0.4f - up * 0.2f);
                Ik(uaR, faR, hdR, head.position + up * 0.22f * s3 + rt * 0.24f * s3 + fw2 * 0.04f, uaR.position + rt * 0.4f - up * 0.2f);
                return;
            }
            if (Posed) { feetCost.Begin(); Settle(dtA); Airborne(dtA); Feet(hv, dtA); Upright(hv, dtA); feetCost.End(); TurnHead(dtA); Manner(dtA); }
            if (Gun) HoldGun(); else { if (hdL.localScale.x != 1f || hdR.localScale.x != 1f) OpenHands(); PutAway(dtA, H / 1.75f); drawT = 1f; aimW = reloadW = 0f; } if (Tray || spoon) HoldTray(); Carried();
            Steps(hv);
            return;
        }
        float dt = Time.deltaTime;
        Vector3 v = Velocity; v.y = 0f;
        float spd = v.magnitude;
        float s = H / 1.75f;
        if (Seated) { SitPose(); return; }
        // gait: step length ~0.41 x stature walking, longer when running; the cycle (two steps) advances with distance covered
        bool run = spd > 2.3f;
        float stepLen = run ? Mathf.Lerp(0.65f, 1.1f, Mathf.InverseLerp(2.3f, 6f, spd)) * H : Mathf.Lerp(0.3f, 0.41f, Mathf.InverseLerp(0.3f, 1.5f, spd)) * H;
        phase = Mathf.Repeat(phase + spd * dt / (2f * stepLen), 1f);
        float a = phase * Mathf.PI * 2f;
        float k = Mathf.Clamp01(spd / 1.2f);   // blend from standing
        float swing = Mathf.Lerp(0f, run ? 38f : 22f, k), knee = run ? 95f : 55f, armSw = run ? 45f : 16f;
        float lean = run ? Mathf.Lerp(4f, 14f, Mathf.InverseLerp(2.3f, 7f, spd)) : 3f * k;
        // walking: the body vaults over a stiff leg, highest at mid-stance (twice per cycle); running: lowest at mid-stance, airborne between
        float bob = run ? -Mathf.Cos(2f * a) * 0.035f * s - 0.04f * s : Mathf.Cos(2f * a) * 0.022f * s * k - 0.01f * k;
        if (!Grounded) { bob = 0f; swing = 15f; }
        hips.localPosition = hipRest + new Vector3(Mathf.Sin(a) * 0.015f * k, bob, 0f);
        hips.localRotation = Quaternion.Euler(0, Mathf.Sin(a) * 6f * k, Mathf.Sin(2 * a) * 2f * k);
        spine.localRotation = Quaternion.Euler(lean * 0.6f, -Mathf.Sin(a) * 8f * k, 0);
        chest.localRotation = Quaternion.Euler(lean * 0.4f, -Mathf.Sin(a) * 5f * k, 0);
        neck.localRotation = Quaternion.Euler(-lean * 0.8f, 0, 0);
        head.localRotation = Quaternion.identity;
        Leg(thL, shnL, ftL, a, swing, knee, k, run);
        Leg(thR, shnR, ftR, a + Mathf.PI, swing, knee, k, run);
        // arms swing opposite to the legs; elbows flex more when running; panicking people wave their arms
        float elbow = run ? 85f : 15f + 10f * k;
        uaL.localRotation = Quaternion.Euler(-Mathf.Sin(a + Mathf.PI) * armSw * k, 0, -6f);
        uaR.localRotation = Quaternion.Euler(-Mathf.Sin(a) * armSw * k, 0, 6f);
        faL.localRotation = Quaternion.Euler(-elbow, 0, 0); faR.localRotation = Quaternion.Euler(-elbow, 0, 0);
        hdL.localRotation = Quaternion.identity; hdR.localRotation = Quaternion.identity;
        if (HandsUp) { uaL.localRotation = Quaternion.Euler(0, 0, -160f); uaR.localRotation = Quaternion.Euler(0, 0, 160f); faL.localRotation = Quaternion.Euler(-30, 0, 0); faR.localRotation = Quaternion.Euler(-30, 0, 0); }
        else if (Panic > 0.5f && run) { uaL.localRotation = Quaternion.Euler(-60 - Mathf.Sin(a * 2) * 30, 0, -40); uaR.localRotation = Quaternion.Euler(-60 + Mathf.Sin(a * 2) * 30, 0, 40); }
        if (Gun) HoldGun();
    }

    void Leg(Transform thigh, Transform shin, Transform foot, float a, float swing, float knee, float k, bool run)
    {
        // hip flexion leads, knee flexes in swing (when the leg moves forward: sin rising), foot stays roughly level
        float hip = Mathf.Sin(a) * swing;
        float swingPhase = Mathf.Max(0f, Mathf.Cos(a));                    // forward swing half of the cycle
        float kn = (swingPhase * knee + (run ? 20f : 5f) * Mathf.Max(0f, -Mathf.Cos(a))) * k;
        thigh.localRotation = Quaternion.Euler(-hip, 0, 0);
        shin.localRotation = Quaternion.Euler(kn, 0, 0);
        foot.localRotation = Quaternion.Euler(hip - kn * 0.8f + (run ? 0f : 0f), 0, 0);
    }

    void SitPose()
    {
        hips.localPosition = new Vector3(0, 0.12f, 0);
        hips.localRotation = Quaternion.Euler(-10f, 0, 0); spine.localRotation = Quaternion.identity; chest.localRotation = Quaternion.identity; neck.localRotation = Quaternion.Euler(10, 0, 0);
        thL.localRotation = Quaternion.Euler(-80f, 0, -4f); thR.localRotation = Quaternion.Euler(-80f, 0, 4f);
        shnL.localRotation = Quaternion.Euler(70f, 0, 0); shnR.localRotation = Quaternion.Euler(70f, 0, 0);
        ftL.localRotation = Quaternion.Euler(10, 0, 0); ftR.localRotation = Quaternion.Euler(10, 0, 0);
        if (Wheel != null)
        {
            Wheel.WheelHand(true, out var pl, out _); Wheel.WheelHand(false, out var pr, out _);
            Ik(uaL, faL, hdL, pl, transform.position + transform.up * H * 0.5f - transform.right * 0.6f); Ik(uaR, faR, hdR, pr, transform.position + transform.up * H * 0.5f + transform.right * 0.6f);
        }
    }

    // the right hand on the grip, the left on the forend; the gun points at the aim point (or hangs low-ready when not aiming)
    // the fitted holds of the gun in hand and of the steering wheel, looked up once (their keys are joined strings: a new one for every hand every frame)
    HandHold heldR, heldL, heldMag, wheelR, wheelL; string heldId, heldOn; bool wheelRead;
    void HoldGun()
    {
        if (mocap)
        {
            if (heldId != GunId || heldOn != HoldId) { heldId = GunId; heldOn = HoldId; heldR = HoldOf(bodyName, GunId, false); heldL = HoldOf(bodyName, heldOn, true) ?? HoldOf(bodyName, GunId, true); heldMag = HoldOf(bodyName, GunId + ".mag", true); OfficerDrills(); }
            var hr = heldR; var hl = heldL;
            if (hr != null && hl != null) { HoldFitted(hr, hl); return; }
        }
        Vector3 aim = Aiming ? (AimPoint - (chest.position + Vector3.up * 0.15f)).normalized : (TwoHanded ? (transform.forward * 0.55f + Vector3.down * 0.8f - transform.right * 0.25f) : (transform.forward * 0.35f + Vector3.down * 0.95f)).normalized;
        if (aim.sqrMagnitude < 0.01f) aim = transform.forward;
        // turn the upper body toward the aim (people aim with the trunk, not only the arms)
        Vector3 flat = aim; flat.y = 0;
        if (flat.sqrMagnitude > 0.01f)
        {
            float yaw = Vector3.SignedAngle(transform.forward, flat, Vector3.up);
            float pitch = -Mathf.Asin(Mathf.Clamp(aim.y, -1, 1)) * Mathf.Rad2Deg;
            if (mocap)
            {   // the aim clip already squares the body to the target: add only the pitch and any remaining yaw at the spine and chest
                if (Aiming) { Quaternion q = Quaternion.AngleAxis(pitch * 0.35f, transform.right) * Quaternion.AngleAxis(yaw * 0.35f, Vector3.up); spine.rotation = q * spine.rotation; chest.rotation = q * chest.rotation; }
            }
            else
            {
                spine.localRotation = Quaternion.Euler(Aiming ? pitch * 0.3f : 0f, yaw * 0.4f + (Aiming && TwoHanded ? 25f : 0f), 0);
                chest.localRotation = Quaternion.Euler(Aiming ? pitch * 0.3f : 0f, yaw * 0.4f + (Aiming && TwoHanded ? 15f : 0f), 0);
                neck.localRotation = Quaternion.Euler(Aiming ? pitch * 0.4f : 0f, Aiming && TwoHanded ? -40f : 0f, 0);
            }
        }
        float s = H / 1.75f;
        Vector3 shoulder = mocap ? uaR.position : shR.position;
        // a long gun sits in the shoulder pocket, the cheek on the stock; a pistol is held out at arm's length
        Vector3 gripPos = !Aiming
            ? (TwoHanded ? shoulder + Vector3.down * 0.42f * s + transform.forward * 0.2f * s - transform.right * 0.05f * s   // low ready: muzzle down and across the body
                         : hdR.position)                                                                                  // a pistol simply hangs in the hand at the side
            : TwoHanded ? shoulder + aim * 0.22f * s + Vector3.down * 0.04f * s - transform.right * 0.02f
                        : shoulder + aim * 0.55f * s - transform.right * 0.1f * s;
        Gun.position = gripPos; Gun.rotation = Quaternion.LookRotation(aim, Vector3.up);
        Gun.position += Gun.rotation * -GunGrip;
        Vector3 grip = Gun.TransformPoint(GunGrip), fore = Gun.TransformPoint(GunFore);
        if (!Aiming && !TwoHanded) { Gun.rotation = Quaternion.LookRotation(aim, transform.forward); Gun.position = hdR.position + hdR.rotation * Vector3.zero - Gun.rotation * GunGrip; return; }
        Ik(uaR, faR, hdR, grip, shoulder + transform.right * 0.4f + Vector3.down * 0.5f);
        Ik(uaL, faL, hdL, TwoHanded ? fore : grip, (mocap ? uaL.position : shL.position) - transform.right * 0.4f + Vector3.down * 0.5f);
    }

    // ---------- fitted holds ----------
    // Is this body posed this frame? Off-screen people keep their old pose, so turning joints again would add up frame after frame.
    bool Posed => IsPlayer || skin == null || skin.isVisible;

    void HoldWheel(bool force = false)
    {
        if (!Posed && !force) return;
        if (!wheelRead) { wheelRead = true; wheelL = GripHolds.Get(bodyName, "wheel", true); wheelR = GripHolds.Get(bodyName, "wheel", false); }
        // reach: whatever the arms lack, the driver leans forward from the hips
        for (int k = 0; k < 9; k++)
        {
            bool ok = true;
            for (int i = 0; i < 2 && ok; i++) { bool left = i == 0; Wheel.WheelHand(left, out var p, out var q); var h = left ? wheelL : wheelR; if (h != null) p += q * h.p; Transform u = left ? uaL : uaR, l = left ? faL : faR, hd = left ? hdL : hdR; ok = Vector3.Distance(u.position, p) < (Vector3.Distance(u.position, l.position) + Vector3.Distance(l.position, hd.position)) * 0.985f; }
            if (ok) break;
            Quaternion look = head.rotation; spine.rotation = Quaternion.AngleAxis(2.5f, transform.right) * spine.rotation; head.rotation = look;
        }
        for (int i = 0; i < 2; i++)
        {
            bool left = i == 0; Wheel.WheelHand(left, out var p, out var q); var h = left ? wheelL : wheelR;
            if (h == null) { Ik(left ? uaL : uaR, left ? faL : faR, left ? hdL : hdR, p, (left ? hdL : hdR).position + transform.right * (left ? -0.3f : 0.3f) + Vector3.down * 0.3f); continue; }
            Arm(left, p + q * h.p, q * h.q); Fingers(left, h, null, 0f);
        }
    }

    // wrist at 'wrist' with the hand turned to 'rot'. The elbow can swing around the shoulder-wrist line: take the swing that keeps the wrist straightest
    // with the elbow low and off the ribs; the twist the hand still needs is shared with the forearm (radius over ulna), not wrung into the wrist.
    void Arm(bool left, Vector3 wrist, Quaternion rot)
    {
        if (ownView) Stretch(left, wrist); Transform u = left ? uaL : uaR, l = left ? faL : faR, hd = left ? hdL : hdR; var fin = left ? finL : finR;
        Vector3 root = u.position; float a = Vector3.Distance(root, l.position), b = Vector3.Distance(l.position, hd.position);
        Vector3 to = wrist - root; float d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.02f, a + b - 0.002f); Vector3 dir = to.normalized, at = root + dir * d;
        float c = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f), sn = Mathf.Sqrt(1f - c * c);
        Vector3 side = transform.right * (left ? -1f : 1f), down = Vector3.ProjectOnPlane(side * 0.45f - transform.up - transform.forward * 0.15f, dir).normalized;
        if (down.sqrMagnitude < 0.01f) down = side;
        Vector3 point = rot * (fin[6] ? fin[6].localPosition.normalized : Vector3.up);   // from the wrist to the knuckles
        Vector3 belly = hips.position, trunk = chest.position - belly; float tall = trunk.magnitude; trunk /= Mathf.Max(tall, 1e-3f);
        float best = float.MaxValue, bestA = 0f, axis = (left ? -1f : 1f); Vector3 upB = transform.up, rtB = transform.right, fwB = transform.forward, waist = spine.position;
        for (int i = -11; i <= 12; i++)
        {
            float ang = i * 15f; /* all the way round: across the chest the only clear way is elbow up and forward */ Vector3 e = root + (dir * c + Quaternion.AngleAxis(ang * axis, dir) * down * sn) * a;
            float w = Vector3.Angle(at - e, point), hi = Mathf.Max(0f, Vector3.Dot(e - root, upB) + 0.08f), ribs = Mathf.Max(0f, 0.20f * H / 1.75f - Vector3.Dot(e - waist, side)) * Mathf.InverseLerp(0.18f, 0.04f, Vector3.Dot(e - waist, fwB)); /* an elbow well in front of the body has no ribs to clear */
            float cut = 0f;   // the arm must pass in front of or beside the belly and chest, never through them
            for (int k = -1; k <= 3; k++) { Vector3 q = (k < 0 ? Vector3.Lerp(root, e, 0.65f) : Vector3.Lerp(e, at, k * 0.25f)) - belly; q -= trunk * Mathf.Clamp(Vector3.Dot(q, trunk), 0f, tall); float x = Vector3.Dot(q, rtB) / 0.21f, z = Vector3.Dot(q, fwB) / 0.17f, y = Vector3.Dot(q, upB) / 0.17f; cut = Mathf.Max(cut, 1f - Mathf.Sqrt(x * x + y * y + z * z) / (H / 1.75f)); }
            float turn = Mathf.DeltaAngle(left ? swingL : swingR, ang), cost = w * w * 0.018f + ang * ang * 0.0022f + turn * turn * 0.0016f /* an elbow does not hop from one side to the other */ + hi * hi * 1800f + ribs * ribs * 4000f + cut * cut * 6000f; if (cost < best) { best = cost; bestA = ang; }
        }
        float now = left ? swingL : swingR; now = Mathf.LerpAngle(now, bestA, 1f - Mathf.Exp(-12f * Dt)); if (!left && poleW > 0f) now = Mathf.LerpAngle(now, Vector3.SignedAngle(down, Vector3.ProjectOnPlane(pole, dir), dir) * axis, poleW); if (left) swingL = now; else swingR = now;
        Vector3 elbow = root + (dir * c + Quaternion.AngleAxis(now * axis, dir) * down * sn) * a;
        u.rotation = Quaternion.FromToRotation(l.position - root, elbow - root) * u.rotation;
        l.rotation = Quaternion.FromToRotation(hd.position - l.position, at - l.position) * l.rotation;
        Vector3 ax = (at - l.position).normalized; Quaternion dq = rot * Quaternion.Inverse(l.rotation * (left ? restL : restR));
        float tw = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(dq.x * ax.x + dq.y * ax.y + dq.z * ax.z, dq.w) * Mathf.Rad2Deg);
        l.rotation = Quaternion.AngleAxis(tw * 0.6f, ax) * l.rotation;
        hd.rotation = rot; LastWrist = Vector3.Angle(ax, point); LastMiss = Vector3.Distance(hd.position, wrist); if (left) MissL = LastMiss; else MissR = LastMiss;
    }
    Vector3 pole; float poleW;   // while a long gun is drawn the elbow is led round the body
    [System.NonSerialized] public float LastWrist, LastMiss, MissL, MissR;   // debug: wrist bend of the last posed arm (deg) and how far it fell short of its hold (m)

    // close the fingers into a hold (or part-way from one hold to another), and give the hand the size it was fitted at
    void Fingers(bool left, HandHold a, HandHold b, float k, float w = 1f)
    {
        var fin = left ? finL : finR; (left ? hdL : hdR).localScale = Vector3.one * Mathf.Lerp(1f, a.s / modelScale, w);
        for (int i = 0; i < 15; i++) if (fin[i]) { var q = b == null ? a.f[i] : Quaternion.Slerp(a.f[i], b.f[i], k); fin[i].localRotation = w >= 1f ? q : Quaternion.Slerp(fin[i].localRotation, q, w); }
    }
    void OpenHands() { if (hdL) hdL.localScale = Vector3.one; if (hdR) hdR.localScale = Vector3.one; }

    // two-bone IK: place the hand at 'target', elbow pointing toward 'pole'. Bones hang along their local -Y.
    void Ik(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 pole)
    {
        // works for any rig: bone lengths and directions are measured from the joints themselves
        Vector3 root = upper.position;
        float a = Vector3.Distance(root, lower.position), b = Vector3.Distance(lower.position, hand.position);
        Vector3 to = target - root; float d = Mathf.Clamp(to.magnitude, 0.05f, a + b - 0.001f);
        Vector3 dir = to.normalized;
        float cosA = Mathf.Clamp((a * a + d * d - b * b) / (2 * a * d), -1f, 1f);
        Vector3 bend = Vector3.ProjectOnPlane(pole - root, dir).normalized;
        if (bend.sqrMagnitude < 0.01f) bend = Vector3.down;
        Vector3 elbow = root + (dir * cosA + bend * Mathf.Sqrt(1f - cosA * cosA)) * a;
        upper.rotation = Quaternion.FromToRotation(lower.position - root, elbow - root) * upper.rotation;
        Vector3 handPos = root + dir * d;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, handPos - lower.position) * lower.rotation;
        if (!mocap) hand.rotation = lower.rotation;
    }

    public void SetVisible(bool v) { foreach (var r in GetComponentsInChildren<Renderer>(true)) if (Gun == null || !r.transform.IsChildOf(Gun)) r.enabled = v; }
    public IEnumerable<Collider> Colliders => parts.Keys;
}
