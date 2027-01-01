using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Crimes become known the way they do in life: officers who see or hear one act at once; anybody else who saw it takes out a phone, and the call takes a while (it can be talked out of them, see Talk).
// The wanted level (1-5 stars) rises only on such evidence and sets how many officers come and how they are armed. It falls star by star while nobody sees the player: sooner away from the search area, in other
// clothes, in another car, or behind a door nobody saw close; it can also be paid off, talked down, slept off, or ended with raised hands (H).
public static class Crime
{
    public enum Kind { Gunshot, Assault, AssaultCop, Kill, KillCop, Carjack, RunOver, CarCrash, Vandalism, Explosion, ThreatenCop, GunSeen, Theft }
    public static int Stars; public static float Heat;
    public static Vector3 LastKnown; public static float LastSeen = -999f; public static bool Seen;
    public static readonly List<Cop> Cops = new List<Cop>();
    public static Transform Root;

    // somebody telling the police what they saw. starts: when the phone is at the ear; ends: when the police know
    public class Call { public Human who; public int level; public Vector3 where; public string what; public float starts, ends; public int outfit; public Vehicle car; public float talkT; public bool speaking, held; public Transform mark; public Transform bar; public float Left => Mathf.Max(0f, ends - Time.time); public float Done01 => Mathf.Clamp01((Time.time - starts) / Mathf.Max(0.1f, ends - starts)); }
    static readonly List<Call> calls = new List<Call>(); public static IReadOnlyList<Call> Calls => calls;

    static readonly List<Driver> units = new List<Driver>(); static Heli heli;
    class Crew { public Vehicle v; public int n; public bool tactical; public float side = -1f; } static readonly List<Crew> crews = new List<Crew>();   // officers still to get out of a car
    static readonly List<Vehicle> left = new List<Vehicle>(), blocks = new List<Vehicle>();
    static float sightT, respondT, dispatchT, reinforceT, arrestT, notice, lost, raisedAt, violentAt = -999f, blockT, vanT, insideT, armyT, handsT, callT; static int toSend, reinforced, seenOutfit, had; static Vehicle seenCar; static bool changed, insideKnown; static Place wasInside; static int fine; static float fineAt = -999f, heatAt = -99f, heliT, panicAt = -99f; static int heatOf, toldAt = -1; static bool heliUp; static Kind toldOf; static Vector3 toldWhere;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics()
    {   // Domain Reload can be off: statics would keep destroyed objects from the last Play
        Stars = 0; Heat = 0f; LastSeen = -999f; Seen = false; calls.Clear(); Cops.Clear(); units.Clear(); heli = null; crews.Clear(); left.Clear(); blocks.Clear(); LastKnown = Vector3.zero; Root = null; Heli.Forget(); Cop.Forget();
        sightT = respondT = dispatchT = reinforceT = arrestT = notice = lost = raisedAt = blockT = vanT = insideT = armyT = handsT = callT = alarmAt = liftT = 0f; violentAt = -999f; toSend = reinforced = seenOutfit = had = 0; seenCar = null; changed = insideKnown = false; wasInside = null; fine = 0; fineAt = -999f; heatAt = panicAt = -99f; heliT = 0f; heatOf = 0; toldAt = -1; heliUp = false; Surrendering = false; Army = null; Indoors = null; phoneMesh = null; barMesh = null; desk = null; plan.Clear();
    }

    public static void Init(Transform parent) { Root = new GameObject("Police").transform; Root.SetParent(parent, false); Interact.Finder(Desk); }

    // ---------- numbers ----------
    static readonly int[] CARS = { 0, 1, 2, 3, 3, 4 }, CAP = { 0, 2, 4, 6, 9, 12 }, MORE = { 0, 1, 2, 4, 6, 9 }, SHOOTERS = { 0, 1, 2, 3, 4, 5 };   // cars that come at once; officers near the player at most; cars sent afterwards at most; how many fire at the same time
    static readonly float[] EVADE = { 1f, 18f, 25f, 32f, 42f, 55f }, FINE = { 0f, 200f, 600f, 1500f, 4000f, 9000f };
    static float Evade => EVADE[Mathf.Clamp(Stars, 0, 5)];
    public static int Shooters => SHOOTERS[Mathf.Clamp(Stars, 0, 5)];
    public static float SearchRadius => 40f + Stars * 25f;
    // for the display: 1 when they have just lost sight of the player, falling to 0 when the next star goes out; 0 while seen or not wanted
    public static float SearchLeft01 => Stars == 0 || Seen ? 0f : 1f - Mathf.Clamp01(lost / Evade);
    public static bool Surrendering { get; private set; }
    // may officers shoot? At two stars only when he has just shot, aimed at them or driven at people; from three stars on he counts as dangerous. Never at raised hands.
    public static bool Lethal => !Surrendering && (Stars >= 3 || Stars == 2 && Time.time - violentAt < 25f);
    public static System.Action<Vector3> Army;            // for the armoured vehicle at five stars: called once, a minute into it (TRANSPORT)
    public static System.Func<Place, int, Vector3?> Indoors;   // where officers come out on a storey of a building (the lift or the stairs), or null (WORLD)

    static int Level(Kind k) => k switch
    {
        Kind.CarCrash => 0, Kind.Gunshot => 2, Kind.ThreatenCop => 2, Kind.AssaultCop => 2, Kind.RunOver => 2, Kind.Kill => 3, Kind.Explosion => 3, Kind.KillCop => 4, _ => 1
    };
    static string What(Kind k) => k switch
    {
        Kind.Gunshot => "somebody is shooting", Kind.Assault => "somebody is being beaten up", Kind.Kill => "somebody has been killed", Kind.KillCop => "an officer is down", Kind.AssaultCop => "somebody attacked an officer", Kind.Carjack => "a car has been stolen",
        Kind.RunOver => "a car hit somebody and did not stop", Kind.Vandalism => "somebody is smashing up a car", Kind.Explosion => "there was an explosion", Kind.ThreatenCop => "somebody is aiming a gun at the police", Kind.GunSeen => "there is a person with a gun", Kind.Theft => "there has been a theft", _ => "there has been an accident"
    };

    // ---------- what happened, and who knows ----------
    public static void Gunshot(Vector3 at, Human shooter)
    {
        if (Arena.On) { Arena.Shot(shooter); return; } if (shooter && shooter.IsPlayer && Range.Here) return;   // (what the lane under the yard is for)
        // a gunshot is ~150-165 dB at the muzzle: plainly audible a few hundred metres away
        if (Time.time - panicAt > 0.2f || Time.time < panicAt) { panicAt = Time.time; Peds.Panic(at, Interiors.Inside != null ? 40f : 120f, 18f); }   // (an automatic does not frighten everybody anew with each round)
        if (shooter == null) return; if (!shooter.IsPlayer) return;
        violentAt = Time.time; Surrendering = false; Vector3 to = shooter.AimPoint - at; float m = to.magnitude; if (m > 1f) foreach (var c in Cops) if (c && !c.h.Dead) { Vector3 d = c.h.Center - at; float t = Vector3.Dot(d, to / m); if (t > 0f && t < 120f && (d - to / m * t).sqrMagnitude < 2.2f * 2.2f) c.UnderFire(); }   // rounds passing close keep heads down
        Report(Kind.Gunshot, at, shooter);
    }

    public static void Report(Kind k, Vector3 at, Human perp)
    {
        if (perp == null || !perp.IsPlayer || Arena.On || Game.Over || Creative.On) return; if (toldAt == Time.frameCount && toldOf == k && (toldWhere - at).sqrMagnitude < 4f) return; toldAt = Time.frameCount; toldOf = k; toldWhere = at;   // (a blow is reported by the fist and by the one who got it)
        int lvl = Level(k); if (lvl == 0) return; Charges.Note(k);
        if (lvl >= 2) { violentAt = Time.time; Surrendering = false; perp.HandsUp = false; }
        bool heard = k == Kind.Gunshot || k == Kind.Explosion; float now = Time.time, far = Interiors.Inside != null ? 0.28f : 1f;
        // police: sight within 60 m (30 m at night), or hearing gunfire within 250 m (through the walls of a house: 70). An officer who is attacked knows it anyway.
        if (k == Kind.AssaultCop || k == Kind.KillCop || k == Kind.ThreatenCop) { Raise(lvl, at, true); return; }
        float sight = (DayNight.Night01 > 0.5f ? 30f : 60f) * Weather.Sight;
        foreach (var h in Peds.People)
        {
            if (h == null || !h.IsCop || h.Dead || h.Ragdolled) continue; float d = Vector3.Distance(h.transform.position, at);
            if (heard && d < 250f * far || d < sight && CanSee(h, at)) { Raise(lvl, at, true); return; }
        }
        // everybody else: up to two of those who saw it phone it in. People close to it run first and call when they feel safe.
        int asked = 0; var p = Player.I;
        for (int n = Peds.People.Count, i0 = n > 0 ? Random.Range(0, n) : 0, i = 0; i < n && asked < 2; i++)
        {
            var h = Peds.People[(i0 + i) % n]; if (h == null || h.Dead || h.IsPlayer || h.IsCop) continue; float d = Vector3.Distance(h.transform.position, at); if (!(heard && d < 150f * far || d < 40f && CanSee(h, at))) continue;
            Call c = CallOf(h); if (c != null) { if (lvl > c.level) { c.level = lvl; c.what = What(k); } c.where = at; asked++; continue; }   // one call per witness, about the worst they saw
            if (calls.Count >= 4) return; var w = h.Walker ? h.Walker.who : null; if (lvl < 3 && w != null && Random.value > w.civic) continue;   // not everybody gets involved over a small thing
            Begin(h, lvl, at, What(k), h.Panic > 0.5f || heard ? Random.Range(5f, 10f) : Random.Range(2f, 4.5f)); asked++;
        }
    }
    // somebody decides to phone the police (also from Exposure: a gun seen)
    public static void Begin(Human h, int level, Vector3 where, string what, float after)
    {
        if (!h || h.Dead || calls.Count >= 4 || CallOf(h) != null || Creative.On) return; var p = Player.I; float s = Time.time + after;
        calls.Add(new Call { who = h, level = level, where = where, what = what, starts = s, ends = s + Random.Range(9f, 16f), outfit = p ? p.gear.outfit : 0, car = p ? p.car : null });
    }
    public static Call CallOf(Human h) { foreach (var c in calls) if (c.who == h) return c; return null; }
    // the witness puts the phone away (talked round, paid, led away)
    public static bool StopCall(Human h) { for (int i = calls.Count - 1; i >= 0; i--) if (calls[i].who == h) { Drop(i); return true; } return false; }
    // the call waits while the witness listens to the player
    public static void HoldCall(Human h, bool on) { var c = CallOf(h); if (c != null) c.held = on; }
    static void Drop(int i) { var c = calls[i]; calls.RemoveAt(i); if (c.mark) Object.Destroy(c.mark.gameObject); if (c.who && !c.who.Dead && c.who.Walker) c.who.Walker.EndCall(); }

    // a shopkeeper's alarm button: no phone to talk away, the police know in a few seconds
    static float alarmAt; static Vector3 alarmPos; static int alarmLevel; public static void Alarm(Vector3 at, int level, float delay) { if (alarmAt > 0f || Creative.On) return; alarmAt = Time.time + delay; alarmPos = at; alarmLevel = level; }
    static void Phones()
    {
        float now = Time.time, dt = Time.deltaTime; if (alarmAt > 0f && now > alarmAt) { alarmAt = 0f; Raise(alarmLevel, alarmPos, false); Hud.Toast("The alarm has reached the police", Hud.Note.Police); }
        for (int i = calls.Count - 1; i >= 0; i--)
        {
            var c = calls[i]; if (c.who && c.who.Dead) { Drop(i); continue; }   // a dead witness makes no call; one who is only out of reach (gone round the corner, in at a door) makes it all the same: driving off quickly used to undo it
            if (c.who && (c.held || c.who.Ragdolled)) { c.starts += dt; c.ends += dt; Mark(c); continue; }
            if (!c.speaking && now >= c.starts) { c.speaking = true; if (c.who && c.who.Walker) c.who.Walker.PhonePolice(); if (now - callT > 25f) { callT = now; Hud.Toast("Somebody is calling the police", Hud.Note.Police); } if (c.who && Vector3.Distance(c.who.transform.position, LastPlayer) < 9f) Peds.Say(c.who, "Hello, police? " + char.ToUpper(c.what[0]) + c.what.Substring(1) + "."); }
            Mark(c); if (c.speaking && c.who && now > c.talkT) { c.talkT = now + Random.Range(1.6f, 3.2f); Voices.Say(c.who, Random.value < 0.2f ? Voices.Mood.Ask : Voices.Mood.Talk, 0.42f); }
            if (now >= c.ends)
            {
                bool first = Stars == 0; seenOutfit = c.outfit; seenCar = c.car; Raise(c.level, c.where, false); if (first && Stars > 0) Hud.Toast("The police know: " + c.what, Hud.Note.Police); Drop(i);
            }
        }
    }
    static Vector3 LastPlayer => Player.I ? Player.I.car ? Player.I.car.transform.position : Player.I.transform.position : Vector3.zero;

    // a small phone over the caller's head, and under it how far the call has got
    static Mesh phoneMesh, barMesh;
    static void Mark(Call c)
    {
        var cam = GameKit.Cam; bool on = c.speaking && cam && c.who && (c.who.transform.position - cam.transform.position).sqrMagnitude < 60f * 60f; if (!on) { if (c.mark && c.mark.gameObject.activeSelf) c.mark.gameObject.SetActive(false); return; }
        if (!c.mark)
        {
            if (!phoneMesh)
            {
                var mb = new GameKit.MB(); void B(float x0, float y0, float x1, float y1, float z) => mb.Box(new Vector3(x0, y0, -z), new Vector3(x1, y1, z), 1f, 1f, true, true);
                B(-0.055f, -0.10f, -0.040f, 0.10f, 0.012f); B(0.040f, -0.10f, 0.055f, 0.10f, 0.012f); B(-0.055f, 0.085f, 0.055f, 0.10f, 0.012f); B(-0.055f, -0.10f, 0.055f, -0.070f, 0.012f);   // a phone
                foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 2; k++) for (int j = -2; j <= 2; j++) { float a = j * 17f * Mathf.Deg2Rad, r = 0.075f + k * 0.032f; mb.Box(new Vector3(-0.005f, -0.013f - k * 0.004f, -0.008f), new Vector3(0.005f, 0.013f + k * 0.004f, 0.008f), 1f, 1f, true, true, 0f, Matrix4x4.TRS(new Vector3(s * (0.018f + Mathf.Cos(a) * r), Mathf.Sin(a) * r, 0f), Quaternion.Euler(0f, 0f, s * j * 17f), Vector3.one)); }   // it rings
                phoneMesh = mb.ToMesh("call mark"); mb = new GameKit.MB(); mb.Box(new Vector3(0f, -0.012f, -0.006f), new Vector3(1f, 0.012f, 0.006f), 1f, 1f, true, true); barMesh = mb.ToMesh("call bar");
            }
            var amber = GameKit.Mat(new Color(1f, 0.62f, 0.10f), 0.2f, 0f, null, null, new Color(1f, 0.45f, 0.04f) * 1.6f, "callmark"); var dark = GameKit.Mat(new Color(0.05f, 0.05f, 0.06f), 0.2f, key: "callback");
            c.mark = new GameObject("call").transform; c.mark.SetParent(Root, false); GameKit.Render(c.mark, "phone", phoneMesh, amber, false); var back = GameKit.Render(c.mark, "track", barMesh, dark, false).transform; back.localPosition = new Vector3(-0.11f, -0.15f, 0.004f); back.localScale = new Vector3(0.22f, 1.25f, 0.6f); c.bar = GameKit.Render(c.mark, "bar", barMesh, amber, false).transform; c.bar.localPosition = new Vector3(-0.11f, -0.15f, -0.004f);
        }
        if (!c.mark.gameObject.activeSelf) c.mark.gameObject.SetActive(true); Vector3 at = c.who.HeadPos + Vector3.up * 0.42f, to = at - cam.transform.position; float d = to.magnitude;
        c.mark.SetPositionAndRotation(at + Vector3.up * d * 0.008f, Quaternion.LookRotation(to / Mathf.Max(d, 0.01f))); c.mark.localScale = Vector3.one * Mathf.Clamp(d * 0.085f, 0.8f, 3.4f); c.bar.localScale = new Vector3(0.22f * Mathf.Max(0.02f, c.Done01), 1f, 1f);
    }

    static void Raise(int lvl, Vector3 at, bool seen)
    {
        if (Creative.On) return;
        int before = Stars; float now = Time.time; bool more = Stars >= lvl && lvl >= 3 && now - raisedAt > 6f;
        Stars = Mathf.Clamp(Mathf.Max(Stars, lvl) + (more ? 1 : 0), 0, 5); if (now - heatAt > 1.5f || now < heatAt || lvl > heatOf) { heatAt = now; heatOf = lvl; Heat = Mathf.Min(Heat + lvl, 60f); } LastKnown = at;   // (every round of a magazine used to add to the fine)
        if (seen) { LastSeen = now; lost = 0f; Look(); }
        if (Stars > before)
        {
            raisedAt = now; Hud.Toast(Stars == 1 ? "The police are looking for you" : "Wanted level " + Stars, Hud.Note.Police); 
        }
        if (before == 0) { LastSeen = respondT = now; sightT = 0f; lost = 0f; Surrendering = false; Hud.Hint("wanted", "H", "Raise your hands and be arrested unhurt"); }
        Enlist(at); Stats.Stars(Stars);
    }
    // officers already in the street close by join in
    static void Enlist(Vector3 at)
    {
        for (int i = Peds.People.Count - 1; i >= 0; i--) { var h = Peds.People[i]; if (h && h.IsCop && !h.Dead && !h.Seated && h.Walker && (h.transform.position - at).sqrMagnitude < 90f * 90f && Near(at, 120f) < CAP[Stars] + 1) MakeCop(h); }
    }
    static int Near(Vector3 at, float r) { int n = 0; foreach (var c in Cops) if (c && !c.h.Dead && !c.Out && (c.transform.position - at).sqrMagnitude < r * r) n++; return n; }
    // an officer or a witness knows what he looks like now
    static void Look() { var p = Player.I; if (!p) return; seenOutfit = p.gear.outfit; seenCar = p.car; changed = false; }
    // other clothes, or another car than the one they are looking for
    public static bool Disguised { get { var p = Player.I; return p && Stars > 0 && (p.gear.outfit != seenOutfit || p.car && p.car != seenCar); } }

    public static bool CanSee(Human h, Vector3 p)
    {
        Vector3 eye = h.HeadPos; Vector3 d = p + Vector3.up * 1.2f - eye;
        float m = d.magnitude; if (m > 120f) return false;
        return m < 0.6f || !Physics.Raycast(eye, d / m, m - 0.6f, 1 << 0, QueryTriggerInteraction.Ignore) && !ShellFire.Smoked(eye, p);
    }

    // ---------- ways out ----------
    public static void Drop(int stars, string why)
    {
        if (Stars == 0 || stars <= 0) return; Stars = Mathf.Max(0, Stars - stars); Heat = Mathf.Max(0f, Heat - stars * 2f); lost = 0f; toSend = 0; if (!string.IsNullOrEmpty(why)) Hud.Toast(why, Hud.Note.Good); if (Stars == 0) Clear(); else { LastSeen = Time.time; Thin(); }
    }
    // what an arrest or a settled case costs at this moment; just after an arrest: what that one costs
    public static int FineFor() => Stars == 0 ? Time.time - fineAt < 30f ? fine : 0 : Round((FINE[Stars] + Heat * 25f) * (Surrendering ? 0.6f : 1f));
    static int Round(float x) => Mathf.RoundToInt(x / 10f) * 10;
    public static int PayOffPrice(int stars) => Round(Mathf.Min(stars, Stars) * (380f + Heat * 15f));
    // settle one or two stars with money, at a police post or through a lawyer. False: not possible, or too little money.
    public static bool PayOff(int stars, string how = "The case is settled. No further questions.")
    {
        var p = Player.I; stars = Mathf.Min(stars, Stars); int cost = PayOffPrice(stars); if (!p || stars <= 0 || Stars > 2) return false; if (p.Money < cost) { Hud.Toast("That costs $" + cost.ToString("N0"), Hud.Note.Bad); return false; }
        p.Money -= cost; Stats.Spent += cost; Drop(stars, how); return true;
    }
    public static int BribePrice => Stars == 0 ? 0 : 900 * Stars;
    // the contact on the phone: makes a file disappear. Takes the money; a star for each $900, two at most. Not at five stars: too many people are watching.
    public static bool Bribe(int cost)
    {
        var p = Player.I; if (!p || Stars == 0 || Stars >= 5 || cost < 900 || p.Money < cost) return false; p.Money -= cost; Stats.Spent += cost; Drop(Mathf.Min(2, cost / 900), "Your contact made a file disappear"); return true;
    }
    // a night at home: whoever is not being watched wakes up to a colder trail
    public static void Slept(float hours) { if (Stars > 0 && !Seen) Drop(Mathf.CeilToInt(hours / 2f), "The search has gone cold overnight"); }

    static Interact.Spot desk; static Place deskAt; static float deskT;
    static Interact.Spot Desk(Player p)
    {
        if (Time.unscaledTime > deskT) { deskT = Time.unscaledTime + 0.5f; deskAt = null; foreach (var q in Places.All) if (q.kind == PlaceKind.Police && (q.door - p.transform.position).sqrMagnitude < 16f) deskAt = q; if (deskAt == null && Places.All.Count == 0 && (City.PoliceDoor - p.transform.position).sqrMagnitude < 9f) deskAt = new Place { door = City.PoliceDoor }; }
        if (deskAt == null || Stars < 1 || Stars > 2) return null;
        desk ??= new Interact.Spot { radius = 3f, text = () => "Turn up with a lawyer and pay $" + PayOffPrice(Stars).ToString("N0"), use = _ => PayOff(Stars) };
        desk.at = deskAt.door; return desk;
    }

    public static void Clear()
    {
        Stars = 0; Heat = 0f; Seen = false; Surrendering = false; toSend = 0; insideKnown = false; alarmAt = 0f; heliUp = false; for (int i = calls.Count - 1; i >= 0; i--) Drop(i); crews.Clear(); plan.Clear();
        var p = Player.I; if (p && p.body && !Game.Over) p.body.HandsUp = false;
        foreach (var u in units) if (u) u.StandDown();
        foreach (var v in left) if (v && !v.PlayerDriving) v.SirenOn = v.Siren = false;   // the cars left at the scene wailed on for ever
        foreach (var v in blocks) if (v && !v.PlayerDriving) v.SirenOn = v.Siren = false;
        units.Clear(); left.Clear(); blocks.Clear();
        for (int i = Cops.Count - 1; i >= 0; i--) if (Cops[i]) Cops[i].StandDown();   // back on the beat, or away
        if (heli) heli.Leave();
    }
    // fewer stars: the officers who are too many go
    static void Thin() { int n = 0; for (int i = Cops.Count - 1; i >= 0; i--) { var c = Cops[i]; if (c && !c.h.Dead && !c.Out && ++n > CAP[Stars]) c.StandDown(); } if (Stars < 4 && heli) heli.Leave(); }

    // ---------- every frame ----------
    public static void Tick(Player p)
    {
        float now = Time.time; Phones(); Hands(p); Crews();
        if (Stars > had)
        {   // more cars set out
            toSend = Mathf.Clamp(toSend + CARS[Stars] - CARS[had], 1, 6); reinforced = 0; reinforceT = now + Random.Range(25f, 40f); dispatchT = had == 0 ? now + Random.Range(4f, 9f) : Mathf.Min(dispatchT, now + 1.5f); armyT = 0f;
        }
        had = Stars; if (Stars == 0) { Cleanup(p); return; }
        Vector3 pp = p.Where; bool still = now - LastSeen < 0.4f && LastSeen > 0f;   // (tests hold the search open by writing LastSeen)
        // inside a building: they know where he is only if somebody saw him go in
        var ins = Interiors.Inside; if (ins != wasInside) { if (ins != null) { insideKnown = now - LastSeen < 3f; insideT = now; if (insideKnown) LastKnown = ins.door; else if (Stars > 0) Hud.Toast("Nobody saw you go in", Hud.Note.Good); } else insideKnown = false; wasInside = ins; }

        // is he seen by any officer (on foot, in a car or in the helicopter)? looked at ten times a second
        if (now >= sightT)
        {
            sightT = now + 0.1f; bool other = Disguised && Exposure.Now < Exposure.State.Handgun; float sight = (DayNight.Night01 > 0.5f ? 45f : 90f) * (other ? 0.2f : 1f) * Weather.Sight, sight2 = ins != null ? 14f * 14f : sight * sight; bool eye = false;
            foreach (var c in Cops) if (c && !c.h.Dead && !c.h.Ragdolled && !c.Out && (c.h.transform.position - pp).sqrMagnitude < sight2 && (ins == null || Mathf.Abs(c.transform.position.y - pp.y) < 2f) && CanSee(c.h, pp)) { eye = true; break; }
            if (!eye && ins == null) foreach (var u in units) if (u && u.person && !u.person.Dead && (u.transform.position - pp).sqrMagnitude < sight2 * 0.64f && CanSee(u.person, pp)) { eye = true; break; }
            if (!eye && ins == null && !other && heli && heli.Sees(pp)) eye = true;
            notice = eye ? notice + 0.1f : Mathf.Max(0f, notice - 0.05f); Seen = eye && (!other || notice > 1.5f);   // somebody in other clothes has to be looked at twice
            if (Seen) { LastSeen = respondT = now; LastKnown = pp; Look(); if (ins != null) insideKnown = true; }
        }
        if (Seen || still) lost = 0f;
        else
        {
            if (!changed && Disguised) { changed = true; lost += (Evade - lost) * 0.5f; Hud.Toast(p.car && p.car != seenCar ? "They are still looking for another car" : "They are looking for somebody in other clothes", Hud.Note.Good); }
            // the search clock only runs once officers have reached the area; until then they are still responding (but not for ever: when nobody gets there in time the clock runs anyway)
            bool onScene = now - respondT > 20f + Stars * 10f; if (!onScene) foreach (var u in units) if (u && (u.transform.position - LastKnown).sqrMagnitude < 120f * 120f) { onScene = true; break; } if (!onScene) onScene = Near(LastKnown, 120f) > 0 || heli;
            float rate = !onScene ? 0f : ins != null ? insideKnown ? Indoors == null ? 0.5f : 0.15f : 2.5f : (new Vector2(pp.x - LastKnown.x, pp.z - LastKnown.z)).magnitude > SearchRadius ? 2f : Disguised ? 1.5f : 1f;
            lost += Time.deltaTime * rate;
            if (lost > Evade)
            {   // one star at a time
                lost = 0f; Stars--; Heat = Mathf.Max(0f, Heat - 2f); if (Stars == 0) { Stats.Evasions++; Hud.Toast("You lost the police", Hud.Note.Good); Clear(); return; }
                Hud.Toast("The search is winding down: wanted level " + Stars, Hud.Note.Good); toSend = 0; Thin();
            }
        }
        Dispatch(p, pp, now); Arrest(p, now); Cleanup(p);
    }

    static void Dispatch(Player p, Vector3 pp, float now)
    {
        for (int i = units.Count - 1; i >= 0; i--)
        {
            var u = units[i]; if (u && u.v && (u.person && u.person.Dead || u.v.Wrecked)) left.Add(u.v);   // its siren, too, stops when the search ends
            if (u == null || !u.enabled && !u.Waiting || u.person == null && !u.Waiting || u.person != null && u.person.Dead || u.v == null || u.v.Wrecked) units.RemoveAt(i);
        }
        int alive = Near(pp, 130f); foreach (var c in crews) alive += c.n; int coming = 0; foreach (var u in units) coming += u.v.type == Vehicle.Type.Van ? 4 : 2;
        // after the first cars: another every 20-40 s while they need it, and not without end
        if (toSend == 0 && now > reinforceT) { reinforceT = now + Random.Range(20f, 40f); if (alive + coming < CAP[Stars] * 0.7f && reinforced < MORE[Stars] && now - LastSeen < 20f) { toSend = 1; reinforced++; } }
        if (toSend > 0 && now >= dispatchT && Budget.Free)
        {
            if (alive + coming >= CAP[Stars]) toSend = 0;
            else
            {
                bool van = Stars >= 4 && now > vanT && coming + alive + 4 <= CAP[Stars] + 1; var v = Traffic.SpawnOnRoad(pp, 110f, 240f, van ? Vehicle.Type.Van : Vehicle.Type.Police, true, out var drv);
                if (v && drv) { toSend--; dispatchT = now + Random.Range(3f, 6f); if (van) vanT = now + 75f; drv.Chasing = true; drv.Cruise = Stars == 1 ? 16f : 21f; drv.Target = LastKnown; units.Add(drv); v.SirenOn = v.Siren = true; } else dispatchT = now + 0.3f;
            }
        }
        // cars go to where he is, or was last seen, and the crews get out there
        bool known = Seen; Vector3 goal = known ? pp : LastKnown; bool stopped = p.car == null || p.car.rb.linearVelocity.sqrMagnitude < 9f;
        for (int i = units.Count - 1; i >= 0; i--)
        {
            var u = units[i]; u.Target = goal; float d2 = (u.transform.position - goal).sqrMagnitude; float r = p.car == null ? 31f : known ? 22f : 26f;
            if (d2 < r * r && (stopped || !known) && u.v.rb.linearVelocity.sqrMagnitude < 16f && u.person) { units.RemoveAt(i); Deploy(u); break; }   // one car per frame
        }
        Roadblock(p, now);
        if (heliUp && heli == null) { heliUp = false; if (Stars >= 4) heliT = now + 90f; }   // shot down: the next one has a long way
        if (Stars >= 4 && heli == null && Budget.Free && now - raisedAt > 8f && now > heliT) { heli = Heli.Create(Root, pp + new Vector3(300f, 120f, 300f)); heliUp = true; } else if (Stars >= 4 && heli != null) heli.Resume();   // a helicopter that was leaving turns back
        if (Stars >= 5) { armyT += Time.deltaTime; if (armyT > 60f && armyT < 1e6f) { armyT = 1e7f; Army?.Invoke(LastKnown); } }
    }

    // the officers leave the car: the driver at once, the others a frame or more later (two people and two guns at once made a long frame)
    static void Deploy(Driver u)
    {
        var v = u.v; var d = u.person; bool van = v.type == Vehicle.Type.Van;
        u.enabled = false; Object.Destroy(u); v.throttle = 0f; v.Park(); v.SirenOn = true; v.Siren = false;   // the lights stay on, the noise stops
        if (van) crews.Add(new Crew { v = v, n = 4, tactical = true });   // (the driver of the tactical van stays at the wheel)
        else
        {
            v.driver = null; d.Seated = false; d.Wheel = null; d.transform.SetParent(Root, true); d.transform.SetPositionAndRotation(Peds.Flat(v.DoorPoint), Quaternion.Euler(0f, v.transform.eulerAngles.y, 0f)); MakeCop(d);
            crews.Add(new Crew { v = v, n = 1, side = -Mathf.Sign(v.transform.InverseTransformPoint(v.DoorPoint).x) });
        }
        left.Add(v);
    }
    static void Crews()
    {
        if (crews.Count == 0 || !Budget.Free) return; var c = crews[0]; if (!c.v || c.n <= 0) { crews.RemoveAt(0); return; } c.n--;
        var at = c.tactical ? new Vector3((c.n % 2 == 0 ? -0.5f : 0.5f), 0f, -(c.v.S.L * 0.5f + 0.8f + c.n / 2 * 0.7f)) : new Vector3(c.side * (c.v.S.W * 0.5f + 0.6f), 0f, 0f);
        var h = Human.Create(Root, Peds.Flat(c.v.transform.TransformPoint(at)), CopLook(c.tactical), c.tactical ? "Tactical officer" : "Officer"); h.transform.rotation = Quaternion.Euler(0f, c.v.transform.eulerAngles.y, 0f); Peds.Watch(h); MakeCop(h);
    }
    public static Human.Look CopLook(bool tactical)
    {
        var l = Human.RandomLook(); l.cop = true; l.folk = tactical ? Human.Folk.Tactical : Human.Folk.Officer; l.vest = !tactical && Stars >= 3; if (tactical) l.female = false; l.height = Mathf.Clamp(l.height, l.female ? 1.58f : 1.66f, 1.88f); return l;
    }
    static void MakeCop(Human h)
    {
        bool tac = h.Role == Human.Folk.Tactical; if (h.Walker) { h.Walker.enabled = false; Object.Destroy(h.Walker); h.Walker = null; }
        h.Hold(Human.Thing.None); h.LookAt = null; h.Panic = 0f; h.Armor = tac ? 90f : Stars >= 3 ? 50f : 0f; if (!h.TryGetComponent<Cop>(out var c) || c.Out) { c = h.gameObject.AddComponent<Cop>(); Cops.Add(c); }   // (one who was sent home in this very frame still carries his old orders)
       
        c.Init(tac ? Random.value < 0.5f ? Cop.Rifle : Cop.Smg : Stars >= 3 && Random.value < 0.3f ? Cop.Smg : Cop.Pistol, tac);
    }

    // two cars across the road he is driving along, a gap left at one side
    struct Post { public Vector3 at; public float yaw; public int crewOf; } static readonly List<Post> plan = new List<Post>();
    static void Roadblock(Player p, float now)
    {
        if (plan.Count > 0)
        {
            if (!Budget.Free) return; var q = plan[0]; plan.RemoveAt(0); if ((q.at - (p.Where)).sqrMagnitude < 45f * 45f) { plan.Clear(); return; }   // too late: he is there already
            if (q.crewOf < 0) { foreach (var o in Vehicle.All) if (o && (o.transform.position - q.at).sqrMagnitude < 5f * 5f) return; var v = Vehicle.Create(Traffic.Root, Vehicle.Type.Police, q.at + Vector3.up * 0.05f, q.yaw); v.Park(); v.SirenOn = true; blocks.Add(v); }
            else { var h = Human.Create(Root, Peds.Flat(q.at), CopLook(false), "Officer"); h.transform.rotation = Quaternion.Euler(0f, q.yaw, 0f); Peds.Watch(h); MakeCop(h); }
            return;
        }
        for (int i = blocks.Count - 1; i >= 0; i--) if (!blocks[i]) blocks.RemoveAt(i);
        if (Stars < 3 || !p.car || !Seen || now < blockT || p.car.rb.linearVelocity.sqrMagnitude < 11f * 11f) return; blockT = now + 4f;
        Vector3 pos = p.car.transform.position, vel = p.car.rb.linearVelocity; bool alongX = Mathf.Abs(vel.x) > Mathf.Abs(vel.z); Vector3 dir = alongX ? new Vector3(Mathf.Sign(vel.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(vel.z)); if (Vector3.Dot(vel.normalized, dir) < 0.94f || !City.OnRoad(pos.x, pos.z)) return;
        float line = City.Road(City.NearestRoad(alongX ? pos.z : pos.x)), a = (alongX ? pos.x : pos.z) + 150f * (alongX ? dir.x : dir.z), mid = City.BlockMin(Mathf.Clamp(Mathf.FloorToInt((a + City.HALF - City.ROAD * 0.5f) / City.P), 0, City.N - 1)) + City.BLOCK * 0.5f; if (Mathf.Abs(a) > City.HALF - 20f) return;   // half-way between two junctions
        Vector3 c = alongX ? new Vector3(mid, 0f, line) : new Vector3(line, 0f, mid), side = new Vector3(-dir.z, 0f, dir.x); float dist = Vector3.Distance(c, pos); if (dist < 100f || dist > 230f || Traffic.InView(c, dist, 140f)) return;
        blockT = now + 55f; float yaw = Quaternion.LookRotation(side).eulerAngles.y, gap = Random.value < 0.5f ? 1f : -1f;
        plan.Add(new Post { at = c - side * gap * 4.2f, yaw = yaw + 12f, crewOf = -1 }); plan.Add(new Post { at = c + side * gap * 0.9f, yaw = yaw - 10f, crewOf = -1 }); int room = CAP[Stars] - Near(pos, 200f);
        for (int i = 0; i < 2 && i < room; i++) plan.Add(new Post { at = c + dir * 2.6f - side * gap * (i == 0 ? 4.6f : 0.6f), yaw = Quaternion.LookRotation(-dir).eulerAngles.y, crewOf = i });
    }

    // ---------- giving up, being taken ----------
    static void Hands(Player p)
    {
        if (Hud.MenuOpen) return; var kb = Keyboard.current; bool can = Stars > 0 && !p.car && !p.body.Dead && !p.body.Ragdolled && !Game.Over;
        if (can && kb != null && kb.hKey.wasPressedThisFrame) Surrender(!Surrendering);
        if (!Surrendering) return; if (Time.time > handsT && (!can || p.Raised || p.body.Velocity.sqrMagnitude > 1.4f * 1.4f)) Surrender(false);   // running off again
    }
    public static void Surrender(bool on)
    {
        var p = Player.I; if (!p || on == Surrendering) return; Surrendering = on && Stars > 0; p.body.HandsUp = Surrendering; handsT = Time.time + 0.7f; if (Surrendering) { violentAt = -999f; Hud.Toast("Hands up. Stand still until they reach you."); } else if (Stars > 0) violentAt = Mathf.Max(violentAt, Time.time - 15f);
    }
    static void Arrest(Player p, float now)
    {
        bool near = false; foreach (var c in Cops) if (c && !c.h.Dead && !c.h.Ragdolled && !c.Out && (c.h.transform.position - p.transform.position).sqrMagnitude < 1.9f * 1.9f) { near = true; break; }
        bool calm = p.car == null && !p.Raised && (p.body.Ragdolled || p.body.Velocity.sqrMagnitude < 0.7f * 0.7f);
        if (near && calm && !p.body.Dead && !Cop.Speaking && (Stars <= 2 || Surrendering || p.body.Ragdolled && Stars == 3)) { arrestT += Time.deltaTime; if (arrestT > (Surrendering ? 1.2f : 2.2f)) { arrestT = 0f; fine = FineFor(); fineAt = now; Hud.EndTalk(); Game.Busted(); } }
        else arrestT = Mathf.Max(0f, arrestT - Time.deltaTime);
    }

    // where officer number i of those outside waits when he is known to be inside
    public static bool Siege(out Place place, out bool enter) { place = insideKnown ? Interiors.Inside : null; enter = place != null && Time.time - insideT > 14f && Near(place.door, 25f) >= 2; return place != null; }
    public static int Floor => Interiors.Floor; static float liftT;
    // a pair of officers comes up to his storey now and then
    public static bool LiftTurn() { if (Time.time < liftT) return false; liftT = Time.time + 4f; return true; }

    static int cleanAt;
    static void Cleanup(Player p)
    {
        for (int i = Cops.Count - 1; i >= 0; i--)
        {
            var c = Cops[i]; if (c == null) { Cops.RemoveAt(i); continue; }
            float d2 = (c.transform.position - p.transform.position).sqrMagnitude; if (c.h.Dead && c.DiedAt == 0f) c.DiedAt = Time.time; if (i == cleanAt % Cops.Count) c.h.Detail(d2 < 55f * 55f);
            if (d2 > 220f * 220f || c.h.Dead && (d2 > 80f * 80f || Time.time - c.DiedAt > 90f) || c.Out && d2 > 60f * 60f && !Traffic.InView(c.transform.position, Mathf.Sqrt(d2), 110f)) { Peds.Forget(c.h); Object.Destroy(c.gameObject); Cops.RemoveAt(i); return; }   // one per frame; a body stays 90 s, as everyone's does
        }
        cleanAt++;
    }
}

// An officer on foot. He talks before he touches, touches before he shoots: at one star he walks up and speaks, runs after whoever runs and uses the stun gun only at arm's length; at two the pistol is out but
// fires only at somebody who shoots, aims or drives at people; from three on he fights the way people do who want to go home tonight: from behind cars and corners, two or three shots at a time, missing more than he hits,
// ducking when rounds pass close, falling back when hurt while a colleague covers him.
public class Cop : MonoBehaviour
{
    // The rounds fly like the real ones but do a third of the harm: the player has one health bar, not one life
    static GunDef Soft(GunDef d, float k) => new GunDef { name = d.name, model = d.model, cal = d.cal, bulletKg = d.bulletKg * k, v0 = d.v0, bcG7 = d.bcG7, pellets = d.pellets, spreadRad = d.spreadRad, rpm = d.rpm, auto = d.auto, burst = d.burst, handgun = d.handgun, tube = d.tube, bolt = d.bolt, mag = d.mag, reload = d.reload, kickDeg = d.kickDeg, grip = d.grip, fore = d.fore, price = d.price, tracerEvery = d.tracerEvery };
    public static readonly GunDef Pistol = Soft(Guns.Glock, 0.32f), Smg = Soft(Guns.MP5, 0.24f), Rifle = Soft(Guns.SAR21, 0.22f);
    static float tokenT, sayT, talkT, tasedAt, askT; static readonly List<Cop> firing = new List<Cop>(); static int asked;
    public static bool Speaking => Time.time < talkT && Hud.Talking;   // an officer is waiting for an answer
    public static void Forget() { tokenT = sayT = talkT = askT = 0f; tasedAt = -99f; firing.Clear(); asked = 0; }

    public Human h; Arsenal arms; GunDef gun; bool tactical, see, retreat, inside; [System.NonSerialized] public float DiedAt; public bool Out { get; private set; }   // Out: no longer part of the hunt
    float readyAt, nextShot, lookAt, side, seenFor, supp, coverT, peekT, helpUntil, chaseT, dragT, searchT, breath = 1f, stuckT; bool peek; int burst; Vector3? cover, corner; Vector3 search, going; Vehicle block; float blockT;
    public void Init(GunDef g, bool tac)
    {
        h = GetComponent<Human>(); tactical = tac; gun = g; Out = false; if (arms == null) { arms = new Arsenal(h); arms.Give(Guns.Fists, 0); arms.Give(g, g.mag * 5); arms.Select(0); }
        readyAt = Time.time + Random.Range(0.8f, 1.5f); side = Random.value < 0.5f ? -1f : 1f; search = Vector3.zero; retreat = false; enabled = true;
    }
    public void UnderFire() { supp = Mathf.Max(supp, Time.time + Random.Range(1.2f, 2.6f)); }
    void Draw(bool on) { int want = on ? 1 : 0; if (arms.cur != want && arms.slots.Count > 1) { arms.Select(want); if (on) readyAt = Mathf.Max(readyAt, Time.time + 0.9f); } h.Holstered(h.Gun == null || gun != Pistol); }
    public void StandDown()
    {
        Out = true; h.Aiming = false; firing.Remove(this); if (h.Dead) return; if (indoors != null) Outside();   // (nobody is left behind in rooms that are taken down)
        if (tactical || h.Ragdolled) return;
        arms.Select(0); h.Holstered(true); Crime.Cops.Remove(this); if (h.Gun) { Destroy(h.Gun.gameObject); h.Gun = null; } Destroy(this); enabled = false; Peds.Beat(h);   // an ordinary officer walks his beat again
    }
    static void Say(Human h, string line) { if (Time.time < sayT) return; sayT = Time.time + 5f; Peds.Say(h, line); }

    void Update()
    {
        if (h.Dead) { h.Holstered(false); firing.Remove(this); enabled = false; return; }
        if (h.Ragdolled) return; if (h.Busy) { h.Velocity = going = Vector3.zero; return; }   // still getting up
        var p = Player.I; if (p == null) return; float dt = Time.deltaTime, now = Time.time; if (dt <= 0f) return; arms.Tick();
        Vector3 pp = p.Where, to = pp - transform.position; float dy = to.y; to.y = 0f; float d = to.magnitude; Vector3 dir = d > 0.01f ? to / d : transform.forward;
        if (Out || Crime.Stars == 0 || p.body.Dead) { if (arms.cur != 0) Draw(false); h.Aiming = false; h.LookAt = null; Move(d < 60f ? -dir : Vector3.zero, 1.4f, dt); if (h.Dead) enabled = false; return; }

        if (now >= lookAt) { lookAt = now + Random.Range(0.10f, 0.16f); see = d < 110f && Mathf.Abs(dy) < 12f && (!Crime.Disguised || Crime.Seen) && Crime.CanSee(h, pp); seenFor = see ? seenFor + 0.13f : Mathf.Max(0f, seenFor - 0.3f); }
        bool lethal = Crime.Lethal; if (p.Raised && see && d < 30f && !Crime.Surrendering && Vector3.Angle(p.body.AimPoint - p.body.Center, h.Center - p.body.Center) < 12f) { if (!lethal) Crime.Report(Crime.Kind.ThreatenCop, pp, p.body); }   // he points a gun at the police
        Draw(Crime.Stars >= 2 || tactical); h.LookAt = see ? p.body.HeadPos : null; if (indoors != null && Interiors.Inside != indoors) Outside();

        if (Crime.Siege(out var place, out bool enter) && Surround(place, enter, p, dt)) return;
        if (!retreat && h.Health < 40f && lethal && !tactical) { retreat = true; Help(); Say(h, "I'm hit! Falling back!"); }
        if (retreat) { h.Aiming = false; cover = null; if (d < 45f) Move(Steps.Dir(transform.position, transform.position - dir * 20f), 3.4f, dt); else { Move(Vector3.zero, 0f, dt); h.Health = Mathf.Min(60f, h.Health + dt * 2f); if (h.Health >= 60f) retreat = false; } return; }
        if (!lethal) Persuade(p, pp, dir, d, dt, now); else Fight(p, pp, dir, d, dt, now);
    }

    // ---------- words, hands, the stun gun ----------
    void Persuade(Player p, Vector3 pp, Vector3 dir, float d, float dt, float now)
    {
        firing.Remove(this); float speed = p.body.Velocity.magnitude; bool cover2 = Crime.Stars >= 2 && see && d < 16f && !Crime.Surrendering; h.Aiming = cover2 && h.Gun; h.AimPoint = p.body.Center;
        if (!see) { Search(dt); return; }
        if (d < 25f && Crime.Seen) Say(h, Crime.Surrendering ? "Stay where you are. Keep your hands up." : p.car ? "Police! Stop the car!" : speed > 3f ? Random.value < 0.5f ? "Stop, police!" : "Police! Don't run!" : Crime.Stars >= 2 ? "Police! Let me see your hands!" : "Police. A word, please.");
        if (p.car)
        {   // walk up to the car; one who only sits there is asked out, then helped out
            bool halted = Mathf.Abs(p.car.Kmh) < 5f; Vector3 door = p.car.DoorPoint; float dd = Vector3.Distance(transform.position, door); dragT = halted && dd < 2.2f ? dragT + dt : 0f; if (dragT > 2.5f) { dragT = 0f; h.Aiming = false; p.ExitCar(); }
            Vector3 g = halted ? door - transform.position : dir; g.y = 0f; Move(halted ? dd > 0.8f ? Steps.Dir(transform.position, door) : Vector3.zero : d > 9f ? Steps.Dir(transform.position, pp) : Vector3.zero, halted ? 2.4f : 4.6f, dt, dir); return;
        }
        // running after somebody costs breath: the chase is fast at first, then it is not
        bool runs = speed > 2.4f; breath = Mathf.Clamp01(breath + dt * (runs && d > 3f ? -1f / 22f : 1f / 14f)); float pace = d > 12f ? 5.3f : d > 4f ? runs ? 5.3f : 3f : runs ? 5.0f : 1.7f; pace = Mathf.Min(pace, Mathf.Lerp(3.4f, 5.3f, Mathf.InverseLerp(0f, 0.35f, breath)));
        chaseT = runs && d < 14f ? chaseT + dt : 0f;
        if (runs && !Crime.Surrendering && d < 3.6f && chaseT > 1.8f && now - tasedAt > 9f && Mathf.Abs(pp.y - transform.position.y) < 1.2f)
        {   // the stun gun, or in the last metre the shoulder
            tasedAt = now; Say(h, "Taser!"); Effects.Sparks(p.body.Center, -dir, false); Synth.Play(Sounds.taser, p.body.Center, 0.5f, 1f, 3f, 60f, p.transform); if (Random.value < (d < 1.8f ? 0.9f : 0.65f)) p.body.Fall(2.6f, dir * (d < 1.8f ? 60f : 15f));
        }
        if (Crime.Stars == 1 && !Crime.Surrendering && d < 2.6f && speed < 1f && !Hud.Talking && now > askT && !p.body.Ragdolled && !p.Raised) Ask(p);
        int rank = 0; foreach (var o in Crime.Cops) if (o && o != this && !o.h.Dead && (o.transform.position - pp).sqrMagnitude < d * d) rank++; float keep = rank == 0 ? Speaking ? 1.6f : 1.1f : 2.4f + 0.6f * Mathf.Min(rank, 4);   /* one deals with him, the others stand by */ Move(d > keep ? Steps.Dir(transform.position, pp) : Vector3.zero, pace, dt, d < 3f ? dir : null);
    }
    void Ask(Player p)
    {
        Talk.Leave(); talkT = Time.time + 14f; askT = Time.time + 45f; asked++;   // one talk, one answer: asked again at once he could be talked round without end
        int price = Crime.PayOffPrice(1); bool armed = Exposure.Now >= Exposure.State.Handgun;
        string line = armed ? "You can't walk around with that. Put your hands where I can see them." : asked % 3 == 0 ? "We had a call about you. What happened here?" : asked % 3 == 1 ? "Good " + (DayNight.Hours < 12f ? "morning" : DayNight.Hours < 18f ? "afternoon" : "evening") + ". Somebody says you caused trouble. Your side of it?" : "Hold on. You fit a description we were given.";
        Hud.Talk(transform, "Officer", line, ("Raise your hands", () => { talkT = 0f; Crime.Surrender(true); }), ("Explain yourself", () => { talkT = 0f; Explain(armed); }), ("Pay the fine on the spot, $" + price.ToString("N0"), () => { talkT = 0f; if (!armed) { if (!Crime.PayOff(1, "Fined and let go")) Peds.Say(h, "Then you come with me."); } else Peds.Say(h, "Not with a gun on you. Hands up."); }), ("Walk away", () => { talkT = 0f; }));
    }
    void Explain(bool armed)
    {
        float chance = 0.62f - Crime.Heat * 0.12f - (armed ? 0.5f : 0f); if (Random.value < chance) { Peds.Say(h, "All right. I'll put it down as a misunderstanding. Don't let me see you again today."); Crime.Drop(1, "Let go with a warning"); } else Peds.Say(h, armed ? "Explain it at the station." : "That's not what we heard. You're coming with us.");
    }

    // ---------- the fight ----------
    void Help() { Cop best = null; float bd = 30f * 30f; foreach (var c in Crime.Cops) if (c && c != this && !c.h.Dead && !c.Out && !c.retreat) { float q = (c.transform.position - transform.position).sqrMagnitude; if (q < bd) { bd = q; best = c; } } if (best) best.helpUntil = Time.time + 8f; }
    static void Tokens(Vector3 pp)
    {   // only a few fire at the same time: those who see him, the nearest first
        if (Time.time < tokenT) return; tokenT = Time.time + 0.6f; firing.Clear(); int n = Crime.Shooters;
        for (int k = 0; k < n; k++) { Cop best = null; float bd = float.MaxValue; foreach (var c in Crime.Cops) if (c && !c.h.Dead && !c.h.Ragdolled && !c.Out && !c.retreat && c.see && !firing.Contains(c)) { float q = (c.transform.position - pp).sqrMagnitude * (Time.time < c.helpUntil ? 0.2f : 1f); if (q < bd) { bd = q; best = c; } } if (best == null) break; firing.Add(best); }
    }
    void Fight(Player p, Vector3 pp, Vector3 dir, float d, float dt, float now)
    {
        Tokens(pp); float range = gun.handgun ? 18f : tactical ? 34f : 26f; bool ducks = now < supp; var cur = arms.Cur;
        if (!see && !cover.HasValue || d > range) { h.Aiming = see && d < range * 1.4f; h.AimPoint = p.body.Center; cover = null; if (see || Crime.Seen) Move(Steps.Dir(transform.position, see ? pp : Crime.LastKnown), d > range ? 4.6f : 2.6f, dt, h.Aiming ? dir : null); else Search(dt); readyAt = Mathf.Max(readyAt, now + Random.Range(0.5f, 1.0f)); return; }
        if (now > coverT) { coverT = now + Random.Range(4f, 7f); FindCover(pp, d); }
        // behind something: out for a few seconds to look and shoot, back for a few; in the open: a few steps to the side, never towards him
        bool empty = cur.inMag == 0 && !cur.d.melee; if (empty) { if (cur.reserve < cur.d.mag) cur.reserve = cur.d.mag * 2; if (!arms.Reloading) { arms.Reload(); if (Random.value < 0.4f) Say(h, "Reloading!"); } }
        if (now > peekT) { peek = !peek; peekT = now + (peek ? Random.Range(2.2f, 4.2f) : Random.Range(1.2f, 2.8f)); if (Random.value < 0.35f) side = -side; }
        bool hide = ducks || empty || arms.Reloading || !peek; Vector3? stand = cover.HasValue ? hide || !corner.HasValue ? cover : corner : null; float gd = 0f; Vector3 go = Vector3.zero;
        if (stand.HasValue) { go = stand.Value - transform.position; go.y = 0f; gd = go.magnitude; }
        bool far = gd > 3f; h.Aiming = !far && !arms.Reloading && h.Gun && see; h.AimPoint = p.car ? pp + Vector3.up * 0.9f : p.body.Center;
        if (stand.HasValue) Move(gd > 0.25f ? far ? Steps.Dir(transform.position, stand.Value) : go / gd : Vector3.zero, far ? 4.8f : 1.8f, dt, far ? null : dir);
        else Move((Vector3.Cross(Vector3.up, dir) * side * (hide ? 1f : 0.35f) + (d < 7f ? -dir : Vector3.zero)).normalized, ducks ? 2.6f : d < 7f ? 1.8f : 0.9f, dt, dir);
        if (!see || hide && !(cover.HasValue && !corner.HasValue && !ducks) || arms.Reloading || empty || !h.Gun || now < readyAt || now < nextShot || !firing.Contains(this) || far || h.AimWeight < 0.85f) return;

        Vector3 muzzle = arms.MuzzlePoint; if (!Clear(ref muzzle, h.AimPoint) || Blocked(muzzle, h.AimPoint)) { nextShot = now + 0.2f; side = Mathf.Sign(side); peekT = Mathf.Min(peekT, now + 0.3f); return; }   // somebody stands in the way: no shot
        // how likely this shot is to hit: police hit rates in gunfights are 20-30 %, less at a distance, at somebody who moves, in the dark and right after bringing the gun up
        float speed = p.car ? p.car.rb.linearVelocity.magnitude : p.body.Velocity.magnitude, hit = (tactical ? 0.40f : 0.30f) * Mathf.Lerp(1.15f, 0.40f, d / range) * (speed > 4f ? 0.42f : speed > 1.5f ? 0.68f : 1f) * Mathf.Lerp(0.35f, 1f, seenFor / 3f) * (p.car ? 0.7f : 1f) * Mathf.Lerp(1f, 0.75f, DayNight.Night01) * (now < helpUntil ? 0.7f : 1f);
        Vector3 aim = h.AimPoint, right = Vector3.Cross(Vector3.up, dir); if (Random.value < hit) aim += Random.insideUnitSphere * 0.10f; else aim += right * (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.55f, 1.3f) + Vector3.up * Random.Range(-0.35f, 0.75f);
        if (arms.Fire(muzzle, (aim - muzzle).normalized, false, 0.002f)) { if (gun.auto && ++burst < 3) nextShot = now + 0.14f; else { burst = 0; nextShot = now + (gun.auto ? Random.Range(0.9f, 1.8f) : Random.Range(0.7f, 1.5f)) * (now < helpUntil ? 0.6f : 1f); } }
    }
    // cover: the far side of a car, or a wall beside a corner. Close by, not next to him, and nobody else's.
    void FindCover(Vector3 pp, float d)
    {
        Vector3 me = transform.position; float best = 15f; cover = corner = null; bool Taken(Vector3 q) { foreach (var o in Crime.Cops) if (o && o != this && !o.h.Dead && o.cover.HasValue && (o.cover.Value - q).sqrMagnitude < 1.3f * 1.3f) return true; return false; }
        void Try(Vector3 q, Vector3? c) { float a = Vector3.Distance(me, q), b = Vector3.Distance(q, pp); if (b < 6f || b > 36f || City.InsideBuilding(q, 0.3f)) return; float s = a + Mathf.Max(0f, 9f - b); if (s < best && !Taken(q)) { best = s; cover = q; corner = c; } }
        foreach (var v in Vehicle.All)
        {
            if (!v || v.Burning || v.rb.linearVelocity.sqrMagnitude > 1f || v.PlayerDriving || (v.transform.position - me).sqrMagnitude > 16f * 16f) continue; Vector3 a = v.transform.position - pp; a.y = 0f; a.Normalize(); Vector3 l = v.transform.InverseTransformDirection(a);
            float reach = Mathf.Min(Mathf.Abs(l.x) > 0.01f ? (v.S.W * 0.5f + 0.5f) / Mathf.Abs(l.x) : 99f, Mathf.Abs(l.z) > 0.01f ? (v.S.L * 0.5f + 0.5f) / Mathf.Abs(l.z) : 99f); Vector3 q = v.transform.position + a * reach; q.y = me.y; Try(q, null);
        }
        var blk = City.BlockAt(me.x, me.z); if (blk == null) return;
        foreach (var b in blk.buildings)
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? b.min.x : b.max.x, z = i < 2 ? b.min.z : b.max.z, ox = i % 2 == 0 ? -1f : 1f, oz = i < 2 ? -1f : 1f; if ((new Vector2(x - me.x, z - me.z)).sqrMagnitude > 15f * 15f) continue; var edge = new Vector3(x + ox * 0.55f, me.y, z + oz * 0.55f);
                for (int k = 0; k < 2; k++) { var q = k == 0 ? new Vector3(x - ox * 0.7f, me.y, z + oz * 0.55f) : new Vector3(x + ox * 0.55f, me.y, z - oz * 0.7f); Vector3 a = pp - q; if (b.IntersectRay(new Ray(q + Vector3.up, a.normalized), out float at) && at < a.magnitude) Try(q, edge); }
            }
    }
    // no wall and no car between the muzzle and him? Behind a car he brings the gun up over the roof
    bool Clear(ref Vector3 from, Vector3 to)
    {
        for (int k = 0; ; k++) { Vector3 d = to - from; float m = d.magnitude; if (m < 1f || !Physics.Raycast(from, d / m, out var hit, m - 0.6f, 1 << 0, QueryTriggerInteraction.Ignore)) return true; var v = Vehicle.Of(hit.collider); if (v && Player.I && v == Player.I.car) return true; if (k > 0) return false; from.y = Mathf.Max(from.y, h.HeadPos.y + 0.05f); }
    }
    // a colleague or a passer-by in the line of fire
    bool Blocked(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from; float m = d.magnitude; if (m < 0.5f) return false; d /= m;
        foreach (var o in Human.All) { if (!o || o == h || o.IsPlayer || o.Dead || o.Seated) continue; Vector3 c = o.Center - from; float t = Vector3.Dot(c, d); if (t < 0.3f || t > m + 6f) continue; Vector3 off = c - d * t; if (off.x * off.x + off.z * off.z < 0.55f * 0.55f && Mathf.Abs(off.y) < 0.95f) return true; }   // also behind him: most rounds miss
        return false;
    }

    // ---------- looking for him, waiting for him ----------
    void Search(float dt)
    {
        h.Aiming = false; float now = Time.time; Vector3 at = transform.position; Vector3 lk = Crime.LastKnown; bool there = (new Vector2(at.x - lk.x, at.z - lk.z)).sqrMagnitude < 9f;
        if (search == Vector3.zero || there && now > searchT || (new Vector2(at.x - search.x, at.z - search.z)).sqrMagnitude < 4f && now > searchT) { if (search == Vector3.zero && !there) search = lk; else { searchT = now + Random.Range(1f, 4f); var q = City.SidewalkPoint(lk, 4f, Mathf.Min(60f, Crime.SearchRadius * 0.7f), out var b, out _); search = b != null ? q : lk; } stuckT = now + 14f; }
        if (now > stuckT) search = Vector3.zero; if (now < searchT && !there) { Move(Vector3.zero, 0f, dt); return; }
        Move((new Vector2(at.x - search.x, at.z - search.z)).sqrMagnitude > 1f && search != Vector3.zero ? Steps.Dir(at, search) : Vector3.zero, there || (at - lk).sqrMagnitude < 40f * 40f ? 2.2f : 4.4f, dt);
    }
    bool Surround(Place q, bool enter, Player p, float dt)
    {
        int n = Crime.Cops.IndexOf(this), floor = Crime.Floor;
        if (inside || enter && n < Mathf.Min(4, 1 + Crime.Stars))
        {
            Vector3 me = transform.position; bool level = Mathf.Abs(me.y - p.transform.position.y) < 1.5f;
            if (inside && level) return false;   // in the same room: the ordinary behaviour takes over (Move lets him walk indoors)
            if (floor == 0 || q.floors <= 1) { Vector3 g = q.door - me; g.y = 0f; if (g.magnitude > 1.2f) { h.Aiming = false; Move(Steps.Dir(me, q.door), 3.2f, dt); return true; } inside = true; indoors = q; transform.position = q.door - q.outward * 0.9f + Vector3.up * (q.baseY - q.door.y); return true; }
            var up = Crime.Indoors?.Invoke(q, floor); if (up.HasValue && (q.door - me).sqrMagnitude < 25f && Crime.LiftTurn()) { inside = true; indoors = q; transform.position = up.Value + new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f)); return true; }
        }
        // a half circle in front of the door
        Vector3 right = Vector3.Cross(Vector3.up, q.outward); Vector3 post = q.door + q.outward * (3.5f + n % 2 * 2f) + right * ((n % 7 - 3) * 1.8f); Vector3 to = post - transform.position; to.y = 0f; bool here = to.magnitude < 0.6f; h.Aiming = here && h.Gun && Crime.Stars >= 2; h.AimPoint = q.door - q.outward + Vector3.up * 1.2f; h.LookAt = q.door + Vector3.up * 1.5f;
        if (here) Say(h, "Police! Come out with your hands up!"); Move(here ? Vector3.zero : to.magnitude > 4f ? Steps.Dir(transform.position, post) : to.normalized, to.magnitude > 6f ? 4.4f : 2f, dt, here ? -q.outward : null); return true;
    }
    Place indoors;
    // the player has left the house and its rooms are gone: whoever was in there comes out at the door
    void Outside() { var q = indoors; indoors = null; inside = false; going = Vector3.zero; search = Vector3.zero; transform.position = Peds.Flat(q.door + q.outward * Random.Range(1f, 2.6f) + Vector3.Cross(Vector3.up, q.outward) * Random.Range(-1.6f, 1.6f)); }

    void Move(Vector3 dir, float speed, float dt, Vector3? face = null)
    {
        if (indoors != null && dir.sqrMagnitude > 0.01f && Player.I && Vector3.Dot(dir, Player.I.transform.position - transform.position) > 0f && Interiors.Path(transform.position, Player.I.transform.position, out var way)) { way -= transform.position; way.y = 0f; if (way.sqrMagnitude > 0.01f) dir = way.normalized; }   // round the shelves and through the doors
        going = Vector3.MoveTowards(going, dir * speed, 8f * dt); Vector3 np = transform.position + going * dt;   // a body needs a moment to start and to stop
        foreach (var o in Crime.Cops) if (o && o != this && !o.h.Dead) { Vector3 away = transform.position - o.transform.position; away.y = 0f; float m = away.magnitude; if (m < 1.1f) np += (m > 0.05f ? away / m : transform.right) * Mathf.Min(1.1f - m, 0.8f * dt); }   // two officers do not stand in the same spot
        if (indoors != null && !indoors.lot.Contains(new Vector2(transform.position.x, transform.position.z)) && (transform.position - indoors.door).sqrMagnitude > 9f) { indoors = null; inside = false; }
        if (indoors != null)
        {   // indoors: real walls, felt with a ray; the floor is his storey's
            if (dir.sqrMagnitude > 0.01f && Physics.Raycast(transform.position + Vector3.up * 0.9f, going.normalized, 0.45f, 1 << 0, QueryTriggerInteraction.Ignore)) { Vector3 alt = Quaternion.Euler(0f, 90f * side, 0f) * dir; np = transform.position + (Physics.Raycast(transform.position + Vector3.up * 0.9f, alt, 0.45f, 1 << 0, QueryTriggerInteraction.Ignore) ? Vector3.zero : alt * speed * dt); if (Random.value < dt) side = -side; }
            np.y = Physics.Raycast(np + Vector3.up * 0.8f, Vector3.down, out var fl, 2.5f, 1 << 0, QueryTriggerInteraction.Ignore) ? Mathf.MoveTowards(transform.position.y, fl.point.y, 4f * dt) : transform.position.y;
        }
        else { Steps.Free(ref np, transform.position, dir, speed, dt, ref side); if (Time.time > blockT) { blockT = Time.time + 0.25f; block = Steps.CarAt(np, 0.35f); } if (block) Steps.Push(block, ref np, 0.32f); np.y = City.BlockAt(np.x, np.z) != null ? City.KERB : 0f; }
        h.Velocity = Vector3.ClampMagnitude((np - transform.position) / Mathf.Max(dt, 1e-4f), 7f);
        transform.position = np;
        Vector3 f = face ?? dir; f.y = 0f;
        if (f.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(f), dt * 8f);
    }
}

// A police helicopter: flies by its own accelerations (tilting into them as a real rotorcraft must, pitch = atan(a / g)),
// orbits the suspect at ~60 m, lights them with a searchlight at night, and a marksman fires from the door at five stars.
public class Heli : MonoBehaviour
{
    static Mesh[] parts; Rigidbody rb; bool crashed, ours;   // the airframe's meshes are built once (each helicopter used to leave its own behind); ours: shot down by the player
    public static void Forget() { parts = null; }
    static Mesh Part(int i, System.Action<GameKit.MB> build) { parts ??= new Mesh[7]; if (parts[i]) return parts[i]; var mb = new GameKit.MB(); build(mb); return parts[i] = mb.ToMesh("heli" + i); }
    // the warm-up builds the airframe's meshes; Part keeps them
    public static void Warm() { Fuselage(); Tail(); Skids(); Canopy(); Blades(); TailBlades(); }
    static Mesh Fuselage() => Part(0, mb => mb.Sphere(new Vector3(0, 0, 0.6f), new Vector3(1.1f, 1.0f, 2.2f), 14));
    static Mesh Tail() => Part(1, tb => { tb.Cylinder(new Vector3(0, 0.2f, -1.2f), new Vector3(0, 0.45f, -6.5f), 0.35f, 0.15f, 10); tb.Box(new Vector3(-0.05f, 0.3f, -6.8f), new Vector3(0.05f, 1.6f, -6.0f)); });
    static Mesh Skids() => Part(2, sk => { foreach (float x in new[] { -0.9f, 0.9f }) sk.Box(new Vector3(x - 0.05f, -1.25f, -1f), new Vector3(x + 0.05f, -1.15f, 2f)); });
    static Mesh Canopy() => Part(3, gl => gl.Sphere(new Vector3(0, 0.25f, 1.8f), new Vector3(0.95f, 0.75f, 1.0f), 12));
    static Mesh Blades() => Part(4, bl => { for (int i = 0; i < 4; i++) bl.Box(new Vector3(-0.15f, 0, 0.3f), new Vector3(0.15f, 0.04f, 5.2f), 1, 1, true, true, 0f, Matrix4x4.Rotate(Quaternion.Euler(0, i * 90f, 0))); });
    static Mesh TailBlades() => Part(5, tb => tb.Box(new Vector3(0, -0.6f, -0.05f), new Vector3(0.03f, 0.6f, 0.05f)));
    Vector3 vel; float orbit, nextShot, hp = 2500f; bool leaving, falling; Transform rotor, tailRotor; Light spot; AudioSource snd; AudioLowPassFilter air; float hearT; Arsenal arms; Human gunner;
    public static Heli Create(Transform parent, Vector3 p)
    {
        var go = new GameObject("PoliceHeli"); go.transform.SetParent(parent, false); go.transform.position = p;
        var h = go.AddComponent<Heli>(); h.Build(); return h;
    }
    void Build()
    {
        var body = GameKit.Mat(new Color(0.12f, 0.15f, 0.3f), 0.6f, 0.3f, key: "heli");
        var white = GameKit.Mat(new Color(0.9f, 0.9f, 0.92f), 0.6f, key: "heliW");
        GameKit.Render(transform, "fuselage", Fuselage(), body); GameKit.Render(transform, "tail", Tail(), white); GameKit.Render(transform, "skids", Skids(), GameKit.Mat(new Color(0.2f, 0.2f, 0.2f), 0.4f, key: "skid"));
        GameKit.Render(transform, "canopy", Canopy(), GameKit.Mat(new Color(0.05f, 0.08f, 0.1f), 0.95f, 0.3f, key: "carglass"));
        rotor = new GameObject("rotor").transform; rotor.SetParent(transform, false); rotor.localPosition = new Vector3(0, 1.3f, 0.4f);
        GameKit.Render(rotor, "blades", Blades(), GameKit.Mat(new Color(0.1f, 0.1f, 0.1f), 0.3f, key: "blade"));
        tailRotor = new GameObject("tailrotor").transform; tailRotor.SetParent(transform, false); tailRotor.localPosition = new Vector3(0.2f, 1.0f, -6.5f);
        GameKit.Render(tailRotor, "tblades", TailBlades(), GameKit.Mat(new Color(0.1f, 0.1f, 0.1f), 0.3f, key: "blade"));
        var col = gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0, 0, 0.5f); col.size = new Vector3(2f, 2.2f, 4.5f);
        rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;   // moved by this script (a moving collider without a body is a fixed one to the physics engine, rebuilt every frame)
        spot = new GameObject("searchlight").AddComponent<Light>(); spot.transform.SetParent(transform, false); spot.transform.localPosition = new Vector3(0, -1.2f, 1.6f);
        spot.type = LightType.Spot; spot.spotAngle = 12f; spot.range = 220f; spot.intensity = 0f; spot.color = Mathf.CorrelatedColorTemperatureToRGB(6000f).gamma; spot.shadows = LightShadows.Hard;
        snd = Synth.Loop(gameObject, Synth.Rotor(), 0f, 25f, 1200f); snd.priority = 40; air = gameObject.AddComponent<AudioLowPassFilter>(); air.cutoffFrequency = 900f;
        orbit = Random.Range(0f, 6.28f);
    }
    float cutTo = 900f, volTo = 0.6f, accel;
    // the marksman climbs in a frame or more after the helicopter was built
    void Crew()
    {
        var look = Crime.CopLook(true);
        gunner = Human.Create(transform, transform.TransformPoint(1.2f, -0.6f, 0.8f), look, "Marksman"); gunner.Seated = true; gunner.IsCop = true; gunner.transform.localRotation = Quaternion.Euler(0, 90, 0);
        arms = new Arsenal(gunner); arms.Give(Cop.Rifle, 300); arms.Select(0);
        Peds.Watch(gunner);
    }
    public void Leave() { leaving = true; }
    public void Resume() { leaving = false; }
    public bool Sees(Vector3 p) => !falling && Vector3.Distance(transform.position, p) < 250f && Free(transform.position + Vector3.down * 2f, p + Vector3.up); static bool Free(Vector3 a, Vector3 b) { Vector3 d = b - a; float m = d.magnitude; return m < 1f || !Physics.Raycast(a, d / m, m - 0.95f, 1 << 0); }   // (stops short of him: the capsule he walks with lies on the same layer as the walls, and hid him from the helicopter)

    public void Damage(float e, Human attacker = null)
    {
        hp -= e * 0.1f;
        if (hp <= 0f && !falling)
        {
            falling = true; ours = attacker != null && attacker.IsPlayer;
            rb.isKinematic = false; rb.useGravity = true; rb.mass = 2500f; rb.linearVelocity = vel; rb.angularVelocity = new Vector3(0, 3f, 0.5f);
            if (attacker != null && attacker.IsPlayer) Crime.Report(Crime.Kind.KillCop, transform.position, attacker);   // only the player's own fire makes it the player's crime
        }
    }
    void OnCollisionEnter(Collision c) { if (falling && !crashed) { crashed = true; Effects.Explosion(transform.position); Synth.At(Synth.Explosion(), transform.position, 1f, 0.8f, 20f, 2000f); if (gunner && !gunner.Dead) { gunner.Damage(500f, null); if (ours) Stats.Kill(true); } Destroy(gameObject, 0.1f); } }

    void Update()
    {
        float dt = Time.deltaTime;
        rotor.Rotate(0, 2400f * dt, 0, Space.Self);     // ~400 rpm main rotor
        tailRotor.Rotate(2400f * 4.5f * dt, 0, 0, Space.Self);
        // far away only the slap of the blades comes through; behind a building even less. It strains when it accelerates, and howls when it falls
        if (Time.time > hearT) { hearT = Time.time + 0.25f; bool wall = Synth.Hidden(transform.position, 4f); cutTo = Mathf.Max(420f, Mathf.Min(wall ? 1500f : 22000f, Synth.Clear(Vector3.Distance(Synth.Ear, transform.position) * 0.8f))); volTo = wall ? 0.5f : 0.75f; }
        air.cutoffFrequency = Mathf.Lerp(air.cutoffFrequency, cutTo, 1f - Mathf.Exp(-3f * dt)); snd.volume = Mathf.MoveTowards(snd.volume, volTo, dt * 0.6f); snd.pitch = Mathf.MoveTowards(snd.pitch, falling ? 1.35f : 1f + 0.04f * Mathf.Clamp01(accel / 4.5f), dt * 0.3f);
        if (falling) return;
        if (arms == null) { if (!Budget.Free) return; Crew(); }
        var p = Player.I; if (p == null) return;
        Vector3 tgt = p.Where; bool lostHim = Crime.Stars > 0 && !Crime.Seen; if (lostHim) tgt = Crime.LastKnown + new Vector3(Mathf.Sin(Time.time * 0.21f), 0f, Mathf.Cos(Time.time * 0.13f)) * Crime.SearchRadius * 0.6f;   // it searches where he was last seen (it used to follow him over the roofs whether it saw him or not)
        orbit += dt * 0.15f;
        Vector3 want = leaving ? transform.position + (transform.position - tgt).normalized * 100f + Vector3.up * 30f : tgt + new Vector3(Mathf.Cos(orbit) * 70f, 65f, Mathf.Sin(orbit) * 70f);
        if (leaving && Vector3.Distance(transform.position, tgt) > 600f) { Destroy(gameObject); return; }
        // a simple flight controller: accelerate toward a point with ~4 m/s^2 at most, top speed ~60 m/s
        Vector3 desiredV = Vector3.ClampMagnitude((want - transform.position) * 0.6f, 55f);
        Vector3 acc = Vector3.ClampMagnitude((desiredV - vel) * 1.2f, 4.5f);
        vel += acc * dt; transform.position += vel * dt; accel = acc.magnitude;
        Vector3 look = tgt - transform.position; look.y = 0;
        Quaternion yaw = look.sqrMagnitude > 1f ? Quaternion.LookRotation(look) : transform.rotation;
        Vector3 la = Quaternion.Inverse(yaw) * acc;
        transform.rotation = Quaternion.Slerp(transform.rotation, yaw * Quaternion.Euler(Mathf.Atan2(la.z, 9.81f) * Mathf.Rad2Deg, 0, -Mathf.Atan2(la.x, 9.81f) * Mathf.Rad2Deg), dt * 2f);
        spot.intensity = DayNight.Night01 > 0.3f ? 60f : 0f;
        spot.transform.rotation = Quaternion.LookRotation(tgt - spot.transform.position);
        arms.Tick();
        if (Crime.Stars >= 5 && Crime.Lethal && !leaving && !lostHim && Sees(tgt) && Time.time > nextShot && gunner && !gunner.Dead)
        {
            nextShot = Time.time + Random.Range(2.2f, 4.5f);   // from a swaying door at 80 m: few shots, fewer hits
            Vector3 m = gunner.Center + transform.right * 0.6f;
            Vector3 aim = (p.car ? tgt + Vector3.up : p.body.Center) - m;
            gunner.AimPoint = m + aim; arms.Fire(m, aim.normalized, false, p.body.Velocity.sqrMagnitude > 4f || p.car ? 0.016f : 0.009f);
        }
    }
}
