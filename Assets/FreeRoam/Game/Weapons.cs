using System.Collections.Generic;
using UnityEngine;

// Firearms with published specifications. Every round is a projectile flown through the air (gravity, G7 drag from the published BC, wind),
// with the energy it carries deciding what it does on impact: through people, through car panels, glancing off concrete at shallow angles.
public class GunDef
{
    public string name, model, cal; public float bulletKg, v0, bcG7; public int pellets = 1; public float spreadRad, rpm; public bool auto, burst, handgun, melee, tube, bolt;
    public int mag; public float reload; public float kickDeg; public Vector3 grip, fore; public int price; public float tracerEvery;
}

public static class Guns
{
    // grip / forend are in the model's own metres (models are centred on the origin, muzzle toward +z)
    public static readonly GunDef Fists = new GunDef { name = "Fists", melee = true, rpm = 120f, handgun = true };
    public static readonly GunDef Glock = new GunDef { name = "Glock 17", model = "glock17", cal = "9mm", bulletKg = 0.0080f, v0 = 360f, bcG7 = 0.072f, spreadRad = 0.0012f, rpm = 300f, handgun = true, mag = 17, reload = 1.9f, kickDeg = 2.6f, grip = new Vector3(0, -0.035f, -0.065f), fore = new Vector3(0, -0.04f, -0.05f), price = 600 };
    public static readonly GunDef MP5 = new GunDef { name = "MP5A5", model = "mp5", cal = "9mm", bulletKg = 0.0080f, v0 = 400f, bcG7 = 0.072f, spreadRad = 0.0009f, rpm = 800f, auto = true, mag = 30, reload = 2.6f, kickDeg = 0.8f, grip = new Vector3(0, -0.085f, -0.03f), fore = new Vector3(0, -0.035f, 0.17f), price = 2200 };
    public static readonly GunDef SAR21 = new GunDef { name = "SAR-21", model = "sar21", cal = "556", bulletKg = Ammo556.BulletMass, v0 = Ammo556.MuzzleVelocity, bcG7 = Ammo556.BallisticCoefficientG7, spreadRad = 0.00058f, rpm = 550f, auto = true, mag = 30, reload = 2.9f, kickDeg = 1.0f, grip = new Vector3(0, -0.075f, 0.05f), fore = new Vector3(0, -0.04f, 0.2f), price = 4500, tracerEvery = 5 };
    public static readonly GunDef M16 = new GunDef { name = "M16A4", model = "m16a4", cal = "556", bulletKg = 0.004f, v0 = 948f, bcG7 = 0.151f, spreadRad = 0.00058f, rpm = 800f, burst = true, mag = 30, reload = 2.5f, kickDeg = 1.1f, grip = new Vector3(0, -0.09f, -0.12f), fore = new Vector3(0, -0.02f, 0.2f), price = 4000, tracerEvery = 5 };
    public static readonly GunDef AK = new GunDef { name = "AK-47", model = "ak47", cal = "762", bulletKg = 0.0079f, v0 = 715f, bcG7 = 0.138f, spreadRad = 0.00087f, rpm = 600f, auto = true, mag = 30, reload = 2.6f, kickDeg = 1.6f, grip = new Vector3(0, -0.075f, -0.1f), fore = new Vector3(0, -0.01f, 0.15f), price = 3500 };
    // 00 buckshot: nine 8.4 mm lead pellets (3.5 g); a cylinder bore spreads them about 2.5 cm per metre
    public static readonly GunDef R870 = new GunDef { name = "Remington 870", model = "r870", cal = "12ga", bulletKg = 0.0035f, v0 = 404f, bcG7 = 0.025f, pellets = 9, spreadRad = 0.025f, rpm = 70f, mag = 5, tube = true, reload = 0.55f, kickDeg = 4.5f, grip = new Vector3(0, -0.045f, -0.16f), fore = new Vector3(0, -0.03f, 0.18f), price = 1800 };
    public static readonly GunDef AWM = new GunDef { name = "AWM .338", model = "awm", cal = "338", bulletKg = 0.0162f, v0 = 905f, bcG7 = 0.322f, spreadRad = 0.00015f, rpm = 40f, bolt = true, mag = 5, reload = 3.6f, kickDeg = 3.5f, grip = new Vector3(0, -0.06f, -0.2f), fore = new Vector3(0, -0.03f, 0.15f), price = 9000 };
    public static readonly GunDef P90 = new GunDef { name = "FN P90", model = "p90", cal = "57", bulletKg = 0.002f, v0 = 715f, bcG7 = 0.08f, spreadRad = 0.0007f, rpm = 900f, auto = true, mag = 50, reload = 2.8f, kickDeg = 0.6f, grip = new Vector3(0, -0.055f, 0.0f), fore = new Vector3(0, -0.05f, 0.12f), price = 3800 };
    public static readonly GunDef[] All = { Fists, Glock, MP5, SAR21, M16, AK, R870, AWM, P90 };

    public static Transform Model(GunDef d, Transform parent, out GunKit.Info info, int optic = 0, int under = 0)
    {
        info = null; if (string.IsNullOrEmpty(d.model)) { var e = new GameObject(d.name).transform; e.SetParent(parent, false); return e; }
        var t = GunKit.Spawn(GunAdds.Shape(d.model, optic), parent, out info); t.name = d.name; GunAdds.Fit(t, d.model, optic, under); return t;
    }
}

// One gun-carrying person's inventory and trigger.
public class Arsenal
{
    public class Slot
    {
        public GunDef d; public int inMag, reserve; public bool semi; public int optic, under; public bool tube, tubeFull = true; public int rounds40, range = 100;   // under: what hangs below the barrel (GunAdds); tube: the launcher is in use, not the rifle; range: what its sight is set to
          // optic: what is mounted on it (GunSights: 0 its own sights, a red dot, a 4x scope); semi: the selector of an automatic gun stands on single shots
        BarrelThermal barrel; public BarrelThermal Barrel => d.melee ? null : barrel ??= new BarrelThermal { T = Atmosphere.AirTempC };   // every gun has its own hot barrel, whoever holds it
        // the heat of one round against a 5.56 in a rifle barrel: more powder heats more, a heavier barrel less
        public double HeatShare => d.cal switch { "9mm" => d.handgun ? 0.55 : 0.30, "762" => 1.05, "338" => 1.5, "12ga" => 0.9, "57" => 0.45, _ => 1.0 };
        public string Mode => d.melee ? "" : d.auto ? semi ? "Semi-automatic" : "Automatic" : d.burst ? semi ? "Semi-automatic" : "Three-round burst" : d.bolt ? "Bolt action" : d.tube ? "Pump action" : "Semi-automatic";
    }
    public readonly List<Slot> slots = new List<Slot>();
    public int cur;
    public Human owner;
    public Transform model;
    public float nextShot, reloadEnd, burstLeft;
    public bool Reloading => Time.time < reloadEnd;
    public Slot Cur => slots.Count > 0 ? slots[Mathf.Clamp(cur, 0, slots.Count - 1)] : null;
    int shotCount; GunDef held, lastLong, lastShort;
    GunKit.Info info; public GunKit.Info Info => info; public Vector3 MuzzlePoint => model ? model.TransformPoint(info != null ? info.muzzle : Vector3.forward * 0.4f) : owner.Center; public Vector3 Sight; public float SightEye; public bool Bursting => burstLeft > 0 && burstLeft < 3 && Cur != null && Cur.d.burst && !Cur.semi && Cur.inMag > 0 && !Reloading;   // Sight, SightEye: the point he looks through (in the gun's own space) and how far behind it the eye is

    public Arsenal(Human h) { owner = h; }
    public Slot Give(GunDef d, int rounds)
    {
        foreach (var s in slots) if (s.d == d) { s.reserve += rounds; return s; }
        var n = new Slot { d = d, inMag = d.melee ? 0 : Mathf.Min(d.mag, rounds), reserve = d.melee ? 0 : Mathf.Max(0, rounds - d.mag) };
        slots.Add(n); return n;
    }
    public void Select(int i)
    {
        if (slots.Count == 0) return;
        if (reloadEnd > 0f) owner.EndReload(false);
        var old = model; bool oldLong = owner.TwoHanded, inHands = old && owner.Gun == old && Time.time > 1f && old.gameObject.activeInHierarchy && !owner.Seated;   // put away in view, or simply gone (in a car, in first person, dropped)
        cur = (i % slots.Count + slots.Count) % slots.Count; reloadEnd = 0f; owner.ReloadT = -1f; owner.GunMag = null;
        if (old && !inHands) Object.Destroy(old.gameObject);
        owner.Gun = null; model = null;
        var d = Cur.d;
        if (!d.melee)
        {
            model = Guns.Model(d, owner.transform, out info, Cur.optic, Cur.under); owner.GunUnder = Cur.under; owner.GunRail = GunAdds.Rail(Cur);
            owner.Gun = model; owner.GunGrip = d.grip; owner.GunFore = d.fore; owner.TwoHanded = !d.handgun; owner.GunId = d.model;
            if (info != null) { Sight = GunSights.Mount(model, info, d.model, Cur.optic); SightEye = BodyView.EyeBehind(Cur); burstLeft = 0; owner.GunSightY = info.sightY; owner.GunButtZ = info.buttZ; }
            owner.GunMag = model.Find("mag"); if (owner.GunMag) { owner.GunMagRest = owner.GunMag.localPosition; var mf = owner.GunMag.GetComponentInChildren<MeshFilter>(); owner.GunMagMid = owner.GunMagRest + (mf ? mf.sharedMesh.bounds.center : Vector3.zero); }
        }
        if (owner.IsPlayer)
        {
            bool Has(GunDef g) { foreach (var x in slots) if (x.d == g) return true; return false; }
            GunDef First(bool hand) { foreach (var x in slots) if (!x.d.melee && x.d.handgun == hand) return x.d; return null; }
            if (held != null && !held.melee && held != d) { if (held.handgun) lastShort = held; else lastLong = held; } held = d; if (!Has(lastLong)) lastLong = First(false); if (!Has(lastShort)) lastShort = First(true);
            owner.Carries(d, lastLong, lastShort);
        }
        float up = inHands || Time.time > 1f ? (d.melee ? 0f : d.handgun ? 0.34f : 0.52f) : 0f; owner.TakeUp(inHands ? old : null, oldLong, up);
        nextShot = Mathf.Max(nextShot, Time.time + up + (inHands ? oldLong ? 0.42f : 0.24f : 0f));
    }
    public void Hold(float seconds) => nextShot = Mathf.Max(nextShot, Time.time + seconds);   // the other hand has something else to do
    public void Reload()
    {
        var s = Cur; if (owner.TossT >= 0f || owner.TubeT >= 0f || owner.StabT >= 0f) return; if (s != null && s.tube) { LoadTube(); return; } if (s == null || s.d.melee || Reloading || s.reserve <= 0 || s.inMag >= s.d.mag) return;
        bool first = !chain; if (first) emptyStart = s.inMag == 0; reloadLen = Human.ReloadTime(s.d, s.inMag == 0, first);
        reloadEnd = Time.time + reloadLen; owner.BeginReload(s.inMag == 0, first, reloadLen);
    }
    bool chain, emptyStart; float reloadLen = 1f;
    public void Tick()
    {
        var s = Cur; if (s == null) return; if (owner.IsPlayer) Heat(s);
        if (!s.d.melee && !owner.Gun && !owner.Dead && !owner.Ragdolled) Select(cur);   // knocked down, the gun fell out of the hands (shots used to come from where it lay): pick it up again
        owner.SpareRounds = s.reserve; owner.ReloadT = Reloading ? Mathf.Clamp01(1f - (reloadEnd - Time.time) / Mathf.Max(reloadLen, 0.1f)) : -1f;
        if (reloadEnd > 0f && Time.time >= reloadEnd)
        {
            reloadEnd = 0f;
            int n = s.d.tube ? 1 : Mathf.Min(s.d.mag - s.inMag, s.reserve);   // a tube magazine is loaded one shell at a time
            s.inMag += n; s.reserve -= n;
            if (s.d.tube && s.inMag < s.d.mag && s.reserve > 0) { chain = true; Reload(); chain = false; owner.ReloadT = 0f; }
            else { bool rack = s.d.tube && emptyStart; owner.EndReload(rack); if (rack) nextShot = Mathf.Max(nextShot, Time.time + 0.6f); }   // the first shell still has to be pumped into the chamber
        }
    }

    // pull the trigger once (semi) or hold (auto). origin/dir: where the bore points. Returns true if a shot left the barrel.
    public bool Fire(Vector3 muzzle, Vector3 dir, bool held, float extraSpread, Vector3? eye = null)
    {
        var s = Cur; if (s == null) return false;
        var d = s.d;
        if (Time.time < nextShot || owner.TubeT >= 0f || owner.StabT >= 0f) return false;
        if (s.tube) { if (held) return false; return FireTube(s, muzzle, dir, eye); }
        if (d.melee) { if (held) return false; nextShot = Time.time + 60f / d.rpm; Punch(); return true; }
        if (d.tube && Reloading && s.inMag > 0) { reloadEnd = 0f; owner.EndReload(false); }   // a shotgun can be fired between shells
        if (Reloading) return false;
        if (held && (s.semi || !d.auto && !(d.burst && burstLeft > 0))) return false; if (owner.IceT >= 0f) return false;
        if (owner.IsPlayer && s.Barrel.PackOn) { s.Barrel.PackRemove(); nextShot = Time.time + 0.35f; return false; }   // the pack comes off first
        if (s.inMag <= 0) { nextShot = Time.time + 0.25f; Synth.At(Synth.Click(), muzzle, 0.5f); Reload(); return false; }
        if (d.burst && !s.semi) { if (!held) burstLeft = 3; if (burstLeft <= 0) return false; burstLeft--; }
        s.inMag--;
        // a round leaves the barrel when it is due, not when the next picture happens to be drawn: counted from picture to picture, 800 a minute came down to 720
        float due = held && Time.time - nextShot < Mathf.Min(Time.deltaTime, 0.05f) ? nextShot : Time.time;
        nextShot = due + (60f / d.rpm + (d.bolt ? 1.2f : 0f)) / Arena.Rate;   // cycling a bolt by hand takes about a second
        shotCount++;
        float hot = 0f; if (owner.IsPlayer) { double rise = BarrelThermal.Rise(s.Barrel.T, Atmosphere.AirTempC); hot = (float)(rise * BarrelThermal.GrowthMoaPerK * 0.5) * 0.000291f; s.Barrel.Shot(s.HeatShare); }   // a hot barrel opens the group (measured on a rifle, see BarrelThermal)
        for (int p = 0; p < d.pellets; p++)
        {
            Vector3 dv = dir;
            float sp = d.spreadRad + extraSpread + hot;
            Vector2 r = Random.insideUnitCircle * sp;
            dv = Quaternion.AngleAxis(r.x * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(r.y * Mathf.Rad2Deg, Vector3.Cross(dir, Vector3.up).normalized) * dv;
            bool tracer = Arena.On ? p == 0 && shotCount % 3 == 0 : d.tracerEvery > 0 && shotCount % (int)d.tracerEvery == 0;
            Projectiles.Fire(eye ?? muzzle, dv.normalized * d.v0 * Random.Range(0.99f, 1.01f), d, owner, tracer, eye.HasValue ? muzzle - eye.Value : default);
        }
        if (owner.IsPlayer) Stats.Shot();
        owner.Kick(d, s.inMag == 0, GunAdds.Kick(s));
        Effects.Muzzle(muzzle, dir, d.handgun ? 0.6f : 1f);
        Synth.At(Synth.Gunshot(d.cal), muzzle, d.cal == "9mm" ? 0.8f : 1f, Random.Range(0.95f, 1.05f), 6f, 1500f);
        Crime.Gunshot(muzzle, owner);
        if (s.inMag == 0 && s.reserve > 0) Reload();
        return true;
    }

    // ---------- hot barrels and ice packs, for every gun ----------
    float heatAt; Transform pack; Slot packOn;
    void Heat(Slot cur)
    {
        float now = Time.time, dt = now - heatAt; if (dt >= 0.1f) { heatAt = now; dt = Mathf.Min(dt, 1f); foreach (var s in slots) { var b = s.Barrel; if (b == null) continue; if (b.T > Atmosphere.AirTempC + 0.5f || b.PackOn) b.Step(dt, Atmosphere.AirTempC, Atmosphere.WindMs, owner.Velocity.magnitude); if (!b.PackOn) continue; b.PackStep(dt); if (b.PackSpent) { b.PackRemove(); if (s == cur) Hud.Toast("The ice pack has melted"); } } }
        bool on = !cur.d.melee && cur.Barrel.PackOn && model && info != null; if (on && (!pack || packOn != cur || pack.parent != model)) { if (pack) Object.Destroy(pack.gameObject); pack = IcePack.Make(model, info, cur.d); packOn = cur; } else if (!on && pack) { Object.Destroy(pack.gameObject); pack = null; }
        if (owner.IceT >= 1f) { owner.IceT = -1f; } if (icing != null && owner.IceT >= (iceOff ? 0.35f : 0.62f)) { if (iceOff) icing.PackRemove(); else icing.PackApply(); icing = null; }
        if (owner.IceT < 0f) icing = null;
    }
    // ---------- the launcher under the barrel ----------
    // B: the firing hand goes over to its trigger and back; R, or the shot before: a new round; the wheel: the range on its sight
    public void Tube() { var s = Cur; if (s == null || s.under != GunAdds.LAUNCHER || Reloading || owner.TubeT >= 0f) return; s.tube = !s.tube; nextShot = Mathf.Max(nextShot, Time.time + 0.38f); Synth.Play2D(Synth.Click(), 0.5f); if (s.tube && !s.tubeFull) LoadTube(); }
    public void TubeRange(int by) { var s = Cur; if (s == null || !s.tube) return; int r = Mathf.Clamp(s.range + by * GunAdds.STEP, GunAdds.FROM, GunAdds.TO); if (r == s.range) return; s.range = r; Synth.Play2D(Synth.Click(), 0.25f); }
    void LoadTube() { var s = Cur; if (s.tubeFull || s.rounds40 <= 0 || owner.TubeT >= 0f) return; owner.TubeT = 0f; }
    public void TubeLoaded() { var s = Cur; if (s == null || s.tubeFull || s.rounds40 <= 0) return; s.rounds40--; s.tubeFull = true; }   // (Human: the barrel is shut again)
    bool FireTube(Slot s, Vector3 muzzle, Vector3 dir, Vector3? eye)
    {
        if (!s.tubeFull) { nextShot = Time.time + 0.3f; Synth.At(Synth.Click(), muzzle, 0.5f); LoadTube(); return false; } s.tubeFull = false; nextShot = Time.time + 0.55f; Vector3 from = model ? model.TransformPoint(GunAdds.TubeMuzzle) : muzzle; if (eye.HasValue && Physics.Linecast(owner.HeadPos, from, 1 << 0, QueryTriggerInteraction.Ignore)) from = eye.Value;   /* (the muzzle stands in a wall) */
        TubeRound.Fire(from, dir, owner); owner.KickTube(GunAdds.Kick(s)); Effects.Muzzle(from, dir, 0.7f); Synth.At(Synth.Gunshot("12ga"), from, 0.75f, 0.52f, 6f, 600f); Crime.Gunshot(from, owner); return true;
    }

    BarrelThermal icing; bool iceOff;
    // wraps a frozen gel pack round the barrel, or takes it off again (key C)
    public void Ice()
    {
        var s = Cur; if (s == null || s.d.melee || Reloading || owner.IceT >= 0f || !model) return; var b = s.Barrel; if (!b.PackOn && b.PackStock <= 0 && (b.PackE <= 0.0 || b.PackSpent)) { Hud.Toast("No ice packs left. Convenience stores sell them."); return; }
        icing = b; iceOff = b.PackOn; owner.IceLen = iceOff ? 1.3f : 1.9f; owner.IceT = 0f; nextShot = Mathf.Max(nextShot, Time.time + owner.IceLen);
    }
    public void NextMode() { var s = Cur; if (s == null || !(s.d.auto || s.d.burst)) return; s.semi = !s.semi; burstLeft = 0; Synth.At(Synth.Click(), owner.Center, 0.4f); Hud.Toast(s.d.name + ": " + s.Mode.ToLowerInvariant()); }

    void Punch()
    {
        // a punch: about 10-20 J delivered to the nearest person in front within arm's reach
        owner.PunchAnim();
        var c = owner.Center; var fw = owner.transform.forward; Human h = null; float near = 0.9f;
        foreach (var o in Human.All)
        {
            if (!o || o == owner || o.Dead) continue;
            Vector3 d = o.Center - c; float m = d.magnitude; if (m > near || Vector3.Dot(d, fw) < 0.5f * m) continue;
            near = m; h = o;
        }
        if (h == null) return;
        h.LastAttacker = owner; h.Damage(12f, owner);
        if (h.Health < 25f && !h.Dead) h.Damage(100f, owner);
        if (h.Dead) h.Ragdoll(fw * 60f, h.HeadPos);
        Synth.At(Synth.Thud(), h.Center, 0.8f);
        if (!h.Watched) Crime.Report(Crime.Kind.Assault, h.transform.position, owner);   // (for everybody else Peds.Hurt has reported the blow, and as what it was)
    }
}

// A flexible gel pack round the bare barrel, held by two straps; it goes where that gun has room for it.
public static class IcePack
{
    static readonly System.Collections.Generic.Dictionary<string, (Mesh gel, Mesh straps)> made = new System.Collections.Generic.Dictionary<string, (Mesh, Mesh)>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { made.Clear(); }
    // the middle of the pack in the gun's own space: behind the muzzle, but not further out than the hand reaches from the fore-end
    public static Vector3 Place(GunKit.Info i, GunDef d) => new Vector3(0f, i.muzzle.y - (d.handgun ? 0.006f : 0f), d.handgun ? i.muzzle.z - 0.045f : Mathf.Min(i.muzzle.z - 0.075f, d.fore.z + 0.17f));
    public static Transform Make(Transform gun, GunKit.Info i, GunDef d)
    {
        if (!made.TryGetValue(d.model, out var m) || !m.gel)
        {
            float r = d.handgun ? 0.021f : d.model == "r870" ? 0.026f : d.model == "mp5" || d.model == "p90" ? 0.024f : 0.019f, half = d.handgun ? 0.028f : 0.040f; var g = new GameKit.MB(); var s = new GameKit.MB(); const int N = 6;
            for (int k = 0; k < N; k++) { float a = -half + k * 2f * half / N, b = a + 2f * half / N, bulge = 0.0035f; g.Cylinder(new Vector3(0f, 0f, a), new Vector3(0f, 0f, (a + b) * 0.5f), r, r + bulge, 14); g.Cylinder(new Vector3(0f, 0f, (a + b) * 0.5f), new Vector3(0f, 0f, b), r + bulge, r, 14); }   // quilted: the gel lies in cells
            foreach (float z in new[] { -half * 0.62f, half * 0.62f }) s.Cylinder(new Vector3(0f, 0f, z - 0.006f), new Vector3(0f, 0f, z + 0.006f), r + 0.0045f, r + 0.0045f, 14); made[d.model] = m = (g.ToMesh("ice pack"), s.ToMesh("ice straps"));
        }
        var t = new GameObject("ice pack").transform; t.SetParent(gun, false); t.localPosition = Place(i, d);
        GameKit.Render(t, "gel", m.gel, GameKit.Mat(new Color(0.62f, 0.80f, 0.88f), 0.62f, key: "icegel")).layer = Human.LAYER; GameKit.Render(t, "straps", m.straps, GameKit.Mat(new Color(0.12f, 0.13f, 0.14f), 0.25f, key: "icestrap")).layer = Human.LAYER; return t;
    }
}

public class Projectiles : MonoBehaviour
{
    class Pull { public bool hit, head; }   // one pull of the trigger: a hit with several pellets is one hit
    class P { public Vector3 pos, vel; public GunDef d; public Human owner; public float age; public LineRenderer tr; public int pens; public bool rifle, spent; public Pull pull; public float left = 1f, gone; public Vector3 off; }   // off: where its trace seems to begin, seen from where it really began (the muzzle is not in the middle of the picture); gone: metres flown;   // left: the share of its force after the walls it went through (only in a shooting match)
    static Projectiles inst;
    readonly List<P> live = new List<P>();
    readonly Stack<P> idle = new Stack<P>(); readonly Stack<LineRenderer> idleTracers = new Stack<LineRenderer>();   // rounds and tracers are used again
    static Material tracerMat; static Pull pull; static int pullFrame = -1;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { inst = null; tracerMat = null; pull = null; pullFrame = -1; BarrelThermal.Carried = 3; }   // Domain Reload can be off: statics would keep destroyed objects from the last Play
    const float SUB = 1f / 240f;

    static Projectiles I { get { if (inst == null) inst = new GameObject("Projectiles").AddComponent<Projectiles>(); return inst; } }

    public static void Fire(Vector3 pos, Vector3 vel, GunDef d, Human owner, bool tracer, Vector3 off = default)
    {
        Pull pl = null;
        if (owner != null && owner.IsPlayer) { if (pullFrame != Time.frameCount) { pullFrame = Time.frameCount; pull = new Pull(); } pl = pull; }   // everything the player fires in one frame is one pull
        if (owner != null && !owner.IsPlayer) Synth.Pass(pos, pos + vel * 0.1f, vel.magnitude, d.bcG7);   // the crack and hiss of rounds that go past the camera
        I.Launch(pos, vel * Arena.BulletSpeed, d, owner, tracer, pl); I.live[I.live.Count - 1].off = off;
    }
    void Launch(Vector3 pos, Vector3 vel, GunDef d, Human owner, bool tracer, Pull pl)
    {
        var p = idle.Count > 0 ? idle.Pop() : new P();
        p.pos = pos; p.vel = vel; p.d = d; p.owner = owner; p.age = 0f; p.pens = 0; p.spent = false; p.pull = pl; p.tr = null; p.left = 1f; p.gone = 0f; p.off = default;
        p.rifle = d.cal == "556" || d.cal == "762" || d.cal == "338" || d.cal == "57";
        if (tracer) { p.tr = Tracer(); p.tr.SetPosition(0, pos); p.tr.SetPosition(1, pos); p.tr.enabled = true; }
        live.Add(p);
    }
    LineRenderer Tracer()
    {
        while (idleTracers.Count > 0) { var t = idleTracers.Pop(); if (t) return t; }
        if (tracerMat == null) tracerMat = new Material(Shader.Find("Sprites/Default"));
        var lr = new GameObject("tracer").AddComponent<LineRenderer>(); lr.transform.SetParent(transform, false); lr.sharedMaterial = tracerMat;
        lr.startWidth = 0.025f; lr.endWidth = 0.01f; lr.startColor = new Color(1f, 0.5f, 0.2f, 1f); lr.endColor = new Color(1f, 0.3f, 0.1f, 0f); lr.positionCount = 2;
        return lr;
    }
    void Retire(int i) { var p = live[i]; live.RemoveAt(i); if (p.tr) { p.tr.enabled = false; idleTracers.Push(p.tr); } p.tr = null; p.owner = null; p.pull = null; idle.Push(p); }
    // the warm-up: the object and one tracer, shown at a hidden spot until the caller hides it again
    public static LineRenderer Warm(Vector3 at) { var t = I.Tracer(); t.SetPosition(0, at + Vector3.left); t.SetPosition(1, at + Vector3.right); t.enabled = true; return t; }
    public static void Cool(LineRenderer t) { if (!t) return; t.enabled = false; I.idleTracers.Push(t); }

    static readonly RaycastHit[] hits = new RaycastHit[16];
    void Update()
    {
        if (live.Count == 0) return;
        using var span = Hitch.Span("bullets");
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        float rho = Atmosphere.AirDensity, c = Atmosphere.SpeedOfSound; Vector3 wind = Arena.On ? Vector3.zero : Atmosphere.WindVec;   // (no wind in a match: nobody could see it, and the marks of the scopes would lie)
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var p = live[i]; bool dead = false; float t = dt;
            if (p.spent) { Retire(i); continue; }   // its tracer was drawn to the point of impact for one frame
            float bcSI = p.d.bcG7 * 703.0696f;
            while (t > 0f && !dead)
            {
                float h = Mathf.Min(SUB, t); t -= h;
                Vector3 rel = p.vel - wind; float v = rel.magnitude;
                float a = Mathf.PI / 8f * rho * v * v * Ammo556.G7Cd(v / c) / bcSI;   // G7 drag
                Vector3 nv = p.vel - rel / Mathf.Max(v, 1e-3f) * a * h + Vector3.down * 9.81f * Arena.Gravity * h;
                Vector3 np = p.pos + (p.vel + nv) * 0.5f * h;
                Vector3 seg = np - p.pos; float len = seg.magnitude;
                int n = len > 1e-5f ? Physics.RaycastNonAlloc(p.pos, seg / len, hits, len, ~0, QueryTriggerInteraction.Ignore) : 0;
                System.Array.Sort(hits, 0, n, Comparer);
                bool stopped = false; Human lastHm = null; Vehicle lastVeh = null;
                for (int k = 0; k < n && !stopped; k++)
                {
                    var hit = hits[k];
                    var hm = Human.Of(hit.collider);
                    // one hit per person and per vehicle on each piece of the path (their several colliders lie along the same line)
                    if (hm != null && hm == lastHm) continue;
                    var hv = hm == null ? Vehicle.Of(hit.collider) : null;
                    if (hv != null && hv == lastVeh) continue;
                    if (hm != null) lastHm = hm;
                    if (hv != null) lastVeh = hv;
                    if (hm != null && hm == p.owner && !hm.Dead) continue;
                    if (hit.collider is CharacterController) continue;   // the capsule the player walks with is not his body (it stopped nearly every round the police fired at him)
                    stopped = Impact(p, hit, hm, hv, ref nv);
                }
                if (stopped) { dead = true; break; }
                p.pos = np; p.vel = nv; p.age += h; p.gone += len;
                if (p.age > 4f || p.pos.y < -5f || p.vel.sqrMagnitude < 400f) dead = true;
            }
            if (p.tr) { float tail = Mathf.Min(Mathf.Min(8f, p.vel.magnitude * 0.012f), p.gone * 0.7f); p.tr.SetPosition(0, p.pos + p.off * Mathf.Max(0f, 1f - p.gone / 30f)); p.tr.SetPosition(1, p.pos - p.vel.normalized * tail + p.off * Mathf.Max(0f, 1f - (p.gone - tail) / 30f)); }   // (never longer than it has flown: its tail used to reach back through the eye)
            if (dead) { if (p.tr) p.spent = true; else Retire(i); }
        }
    }
    static readonly System.Comparison<RaycastHit> cmp = (x, y) => x.distance.CompareTo(y.distance);
    static readonly IComparer<RaycastHit> Comparer = Comparer<RaycastHit>.Create(cmp);

    // through a wall (a setting of the shooting match): thin ones take a share of the round's force according to their thickness and its calibre, "all of them" take nothing
    bool Pass(P p, RaycastHit hit, Vector3 dir, Vector3 vel)
    {
        bool all = Arena.Walls == 2; float most = all ? 14f : (p.d.cal == "338" ? 0.9f : p.d.cal == "762" ? 0.55f : p.d.cal == "556" ? 0.45f : p.d.cal == "57" ? 0.34f : p.d.cal == "9mm" ? 0.24f : 0.12f) * Mathf.Sqrt(Arena.Energy); if (p.pens > 8 || !(hit.collider is BoxCollider) || hit.collider.bounds.max.y < ArenaMap.O.y + 0.02f) return false;
        if (!hit.collider.Raycast(new Ray(hit.point + dir * (most + 0.01f), -dir), out var back, most + 0.01f)) return false; float thick = Vector3.Distance(hit.point, back.point); Effects.Dust(hit.point, hit.normal, 1f); Effects.Hole(hit.point, hit.normal, hit.collider.transform); Effects.Hole(back.point, back.normal, hit.collider.transform); int n = p.pens; float left = all ? p.left : p.left * Mathf.Lerp(0.9f, 0.4f, thick / most); if (left < 0.15f) return true;
        Launch(back.point + dir * 0.02f, all ? vel : vel * 0.85f, p.d, p.owner, false, p.pull); var q = live[live.Count - 1]; q.pens = n + 1; q.left = left; q.age = p.age; return true;
    }

    // true = the projectile stops here
    bool Impact(P p, RaycastHit hit, Human hm, Vehicle veh, ref Vector3 vel)
    {
        if (Range.Took(hit)) return true;   // paper
        float v = vel.magnitude, q0 = v / Arena.BulletSpeed, E = 0.5f * p.d.bulletKg * q0 * q0; Arena.Through = p.left;   // (a match with slower or faster bullets does not make them weaker or stronger: that has a setting of its own)
        Vector3 dir = vel / Mathf.Max(v, 1e-3f);
        if (hm != null)
        {
            // handgun and shot pellets usually stay in the body; a rifle bullet often passes through, leaving part of its energy
            bool rifle = p.rifle;
            if (!hm.Dead && p.pull != null)
            {   // the session's record: one hit per pull, a head shot if any of its rounds struck a head
                bool head = hm.PartOf(hit.collider) == Human.Part.Head;
                if (!p.pull.hit) { p.pull.hit = true; p.pull.head = head; Stats.HitPerson(head); }
                else if (head && !p.pull.head) { p.pull.head = true; Stats.Headshots++; }
            }
            float dep = rifle ? (p.d.cal == "57" ? 0.75f : 0.45f) : 0.92f;
            bool lived = !hm.Dead; float whole = hm.Health; if (!hm.Dead) hm.Hit(E * dep, hit.collider, hit.point, dir, p.owner, !rifle);
            else if (hit.rigidbody) hit.rigidbody.AddForceAtPosition(dir * p.d.bulletKg * v * dep, hit.point, ForceMode.Impulse);
            if (p.owner != null && p.owner.IsPlayer && (!Arena.On || lived && (hm.Dead || hm.Health < whole))) Hud.HitMarker(hm.PartOf(hit.collider) == Human.Part.Head, Arena.On && lived && hm.Dead);   // (in a match only what did harm: not his own side, nobody who has just come back, nobody who lies there already)
            if (!rifle || ++p.pens > 2) return true;
            vel = dir * v * Mathf.Sqrt(1f - dep);
            return false;
        }
        if (veh != null)
        {
            veh.BulletHit(E, hit.point, dir, p.owner);
            Effects.Sparks(hit.point, hit.normal);
            if (hit.rigidbody) hit.rigidbody.AddForceAtPosition(dir * p.d.bulletKg * v * 0.5f, hit.point, ForceMode.Impulse);
            // car body panels are ~0.8 mm steel: rifle rounds pass through and slow; handgun rounds often do too, at a larger loss
            if (++p.pens > 3 || E < 150f) return true;
            vel = dir * v * (E > 1000f ? 0.85f : 0.6f);
            return false;
        }
        Heli heli = null;
        if (hit.rigidbody && hit.rigidbody.TryGetComponent(out heli)) { heli.Damage(E, p.owner); Effects.Sparks(hit.point, hit.normal); return E < 1500f; }
        if (Arena.Walls > 0 && Pass(p, hit, dir, vel)) return true;
        float cosI = Vector3.Dot(-dir, hit.normal);
        // ricochet off hard surfaces at grazing incidence (under ~15 degrees from the surface), with most speed lost
        if (cosI < 0.26f && Random.value < 0.7f)
        {
            Effects.Dust(hit.point, hit.normal, 0.5f);
            Launch(hit.point + hit.normal * 0.01f, Vector3.Reflect(vel, hit.normal) * 0.55f + Random.insideUnitSphere * v * 0.05f, p.d, p.owner, false, p.pull);
            return true;
        }
        if (hit.rigidbody) hit.rigidbody.AddForceAtPosition(dir * p.d.bulletKg * v, hit.point, ForceMode.Impulse);
        Effects.Dust(hit.point, hit.normal, 1f);
        Effects.Hole(hit.point, hit.normal, hit.collider.transform);
        return true;
    }
}
