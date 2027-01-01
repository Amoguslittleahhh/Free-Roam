using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

// The insides of buildings. A storey's rooms are put up in their real place, at the storey's true height, when the player comes to the door or rides up in the lift, and taken away when he has gone; only one storey exists at a time.
// The outer walls of the city are drawn from outside only, so through the windows one sees the real street. While he is inside, the building's solid block is switched off and the rooms' own walls take over.
// This file: going in and out, building in small steps, light, what is done with things. InteriorsShell: the builder's tools; InteriorsThings: furniture; InteriorsHomes, -Public, -Shops: what is where; InteriorsPeople: who is there; Lifts: the lifts.
public static partial class Interiors
{
    public static Place Inside { get; private set; }   // the building the player is in; null = outdoors
    public static int Floor { get; internal set; }     // storey, 0 = ground
    public static int Unit { get; private set; } = -1; // the flat or hotel room on that storey, -1 = in the corridor or an ordinary room
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics()
    {
        Inside = null; Floor = 0; Unit = -1; cur = coming = null; fromUnit = -1; leftovers = -1; held.Clear(); inDoor = null; doorAt = null; doorT = lookT = lightT = 0f; mats = null; inks = null; lamps = null; rain = null; farWas = 0f; hold = -1; matteE = -1f; Train = null; Electronics = null; Shell.ResetInks(); ResetPeople(); ResetPaths(); Lifts.Reset();
    }

    // ---------- where one can go in ----------
    public static Vector3 DoorOf(Place p)
    {   // the camp is an open yard with a gate; what one enters there are its barracks
        if (p.kind != PlaceKind.Camp) return p.door; Vector3 o = p.outward; Vector2 c = p.lot.center; return new Vector3(c.x + o.x * (p.lot.width * 0.5f + 1.1f), p.baseY, c.y + o.z * (p.lot.height * 0.5f + 1.1f));
    }
    public static bool CanEnter(Place p) => p != null && p.block != null && p.kind != PlaceKind.Station && p.kind != PlaceKind.Hawker && (!p.open || p.kind == PlaceKind.Camp) && p.lot.width > 2f && p.lot.height > 2f && p.id < Places.All.Count && Places.All[p.id] == p;
    // called once when the game starts
    public static void Init()
    {
        inDoor = new Interact.Spot { radius = 2.4f, inCar = true, text = DoorText, use = UseDoor }; Interact.Finder(FindDoor);
        Care.Bed = WardBed; Care.Cell = Cell; Crime.Indoors = (p, floor) => cur == null || !cur.done || cur.p != p || Floor != floor || Lifts.Riding ? null : p.kind == PlaceKind.Mall ? cur.s.origin + cur.s.inw * 20.4f + Vector3.up * floor * p.floorH : cur.s.landing;
    }
    static Interact.Spot inDoor; static Place doorAt; static float doorT;
    static Interact.Spot FindDoor(Player p)
    {
        if (cur != null || coming != null || Inside != null || p.body.Dead) return null; Vector3 at = p.Where;
        if (Time.unscaledTime >= doorT)
        {
            doorT = Time.unscaledTime + 0.25f; doorAt = null; float bd = p.car ? 11f * 11f : 3.2f * 3.2f; for (int i = 0; i < Places.All.Count; i++) { var q = Places.All[i]; if (p.car && q.kind != PlaceKind.Workshop && q.kind != PlaceKind.Petrol) continue; float d = ((q.kind == PlaceKind.Camp ? DoorOf(q) : p.car ? q.counter : q.door) - at).sqrMagnitude; if (d < bd && CanEnter(q)) { bd = d; doorAt = q; } }
        }
        if (doorAt == null || p.car && Mathf.Abs(p.car.Kmh) > 6f) return null; inDoor.at = p.car ? doorAt.counter : DoorOf(doorAt); inDoor.radius = p.car ? 11f : 2.4f; return inDoor;
    }
    static bool SlabBlock(Place p) => Shell.IsSlab(p);
    static string DoorText()
    {
        var q = doorAt; if (q == null) return ""; var p = Player.I; if (p && p.car) return "Service at " + q.name; if (q.secret && !q.known) return "Knock at the steel door"; bool home = Homes.Mine.place == q; return SlabBlock(q) ? "Take the lift, " + q.name + (home ? " (your block)" : "") : "Enter " + q.name + (home ? " (your block)" : "");
    }
    static void UseDoor(Player p)
    {
        var q = doorAt; if (q == null || Busy) return; if (p.car) { Trade.Open(q); return; }
        if (q.secret && !q.known) { Synth.Play2D(Synth.Thud(), 0.6f); Hud.Toast("Nobody opens. Ask around first: somebody has to send you.", Hud.Note.Info); return; }
        if (SlabBlock(q)) { ChooseFloor(q, 0, fl => Lifts.From(q, fl)); return; } Enter(q);
    }
    public static bool Busy => coming != null || Lifts.Moving || Hud.Fading;

    // ---------- going from room to room ----------
    static Rooms cur, coming; static int fromUnit = -1, hold = -1; static float comingT;
    public static void Enter(Place p, int floor = 0) => Go(p, floor);
    // fades out, puts up that storey (or flat) and fades in there. stairs: on foot, one hears it
    public static void Go(Place p, int floor, int unit = -1, bool stairs = false)
    {
        if (Busy || !CanEnter(p)) return; floor = Mathf.Clamp(floor, 0, Mathf.Max(0, p.floors - 1)); fromUnit = cur != null && cur.p == p && cur.floor == floor ? cur.unit : -1; coming = new Rooms(p, floor, unit); comingT = Time.unscaledTime;
        if (stairs) for (int i = 0; i < 5; i++) Synth.Play2D(Synth.Step(), 0.5f, i * 0.17f); else DoorSound(); if (p.kind == PlaceKind.GunDealer) p.known = true; Hud.Fade(Arrive, stairs ? 0.9f : 0.6f);
    }
    static void DoorSound() => Synth.Play2D(Sounds.roomDoor, 0.55f);
    static void Arrive()
    {
        var r = coming; coming = null; if (r == null) return; var p = Player.I; if (!p || p.car || p.body.Dead || p.body.Ragdolled || Game.Over) { r.Drop(); return; }
        r.Finish(); Open(r); if (fromUnit >= 0 && r.s.doors.TryGetValue(fromUnit, out var d)) p.MoveTo(d.at + Vector3.up * 0.03f, d.yaw); else p.MoveTo(r.s.entry + Vector3.up * 0.03f, r.s.entryYaw); fromUnit = -1; Physics.SyncTransforms();
    }
    // the rooms r become the ones he is in
    static void Open(Rooms r)
    {
        if (cur != null) cur.Close(); Unhold(); cur = r; Inside = r.p; Floor = r.floor; Unit = r.unit; r.Open(); City.OpenDoor(r.s.liftDoor.HasValue ? r.s.liftDoor.Value - Vector3.up * Shell.LIFT : (Vector3?)null); View(r.s.dark); lookT = 0f;
    }
    // out into the street, by the door
    static void Out(Player p)
    {
        if (cur == null || Busy) return; if (cur.unit >= 0) { Go(cur.p, cur.floor); return; } DoorSound(); var q = cur.p; Hud.Fade(() => { var me = Player.I; if (!me || Inside != q || me.body.Dead || Game.Over) return; me.MoveTo(DoorOf(q) + Vector3.up * 0.05f, Shell.Yaw(q.outward)); Leave(); }, 0.35f);
    }
    // the rooms are taken away at once, wherever the player is (he is moved by whoever calls this)
    public static void Leave()
    {
        if (hold == Time.frameCount) return;   // (he has just been put to bed here: see WardBed)
        if (coming != null) { coming.Drop(); coming = null; } if (cur != null) cur.Close(); cur = null; Unhold(); Inside = null; Floor = 0; Unit = -1; City.OpenDoor(null); Lifts.Gone(); View(false); Lamps(false); Rainy(true);
    }
    // for the lift: the storey it leaves is taken away, the building stays the one he is in
    internal static void Dismiss() { if (cur != null) { cur.HandOver(held); cur.Close(); } cur = null; Unit = -1; }
    // the solid blocks around the shaft stay switched off until he has arrived
    static readonly List<Collider> held = new List<Collider>(); internal static void Hold(Collider c) { if (c && c.enabled) { c.enabled = false; held.Add(c); } } static void Unhold() { foreach (var c in held) if (c) c.enabled = true; held.Clear(); }
    internal static void Ride(Place p, int floor) { if (coming != null) coming.Drop(); coming = new Rooms(p, floor, -1); comingT = float.MaxValue; Inside = p; Floor = floor; }
    internal static Shell Ready() { if (coming == null || !coming.done) return null; var r = coming; coming = null; Open(r); return r.s; }
    internal static bool Coming => coming != null;

    // where a patient wakes up, where an arrested player is let out: the rooms are there the moment this returns
    public static (Vector3 at, float yaw)? WardBed(Place p) => Wake(p, s => s.bed.HasValue ? (s.bed.Value, s.bedYaw) : ((Vector3, float)?)null);
    public static (Vector3 at, float yaw)? Cell(Place p) => Wake(p, s => s.cell.HasValue ? (s.cell.Value, s.cellYaw) : ((Vector3, float)?)null);
    static (Vector3 at, float yaw)? Wake(Place p, Func<Shell, (Vector3, float)?> where)
    {
        if (!CanEnter(p)) return null; var r = new Rooms(p, 0, -1); r.Finish(); var at = where(r.s); if (!at.HasValue) { r.Drop(); return null; } if (coming != null) { coming.Drop(); coming = null; } Lifts.Gone(); Open(r); hold = Time.frameCount; return (at.Value.Item1 + Vector3.up * 0.03f, at.Value.Item2);
    }

    // ---------- the flats ----------
    // the player's address: the way straight to his own corridor
    public static bool AtHome => Homes.Mine.Real && Inside == Homes.Mine.place && Floor == Homes.Mine.floor - 1 && Unit == Homes.Mine.unit;
    static readonly string[] answers = { "Yes? ... No, I'm not buying anything.", "Wrong door, I think. Try the next one.", "Shh, the baby has just fallen asleep.", "Is it about the lift again?", "Ah, you're from the block committee? No? Then good day.", "Who? Nobody of that name here.", "Leave it by the door, thank you!", "We already have insurance.", "My mother is asleep. Come back tomorrow." };
    internal static void AtFlat(Place p, int floor, int k)
    {
        var a = new Address { place = p, floor = floor + 1, unit = k }; if (Homes.Mine.place == p && Homes.Mine.floor == floor + 1 && Homes.Mine.unit == k)
        {
            if (Household.Locked) { Synth.Play2D(Synth.Click(), 0.5f); Hud.Toast("The lock has been changed. The landlord wants $" + Household.Owed.ToString("N0"), Hud.Note.Bad); return; } Household.Visits++; Go(p, floor, k); return;
        }
        if (Shell.OpenFlat(p, floor, k)) { Go(p, floor, k); return; }
        for (int i = 0; i < 3; i++) Synth.Play2D(Synth.Thud(), 0.45f, i * 0.22f); bool night = DayNight.Hours > 22.5f || DayNight.Hours < 6.5f; int h = Shell.Hash(p.id * 31 + k, floor, Mathf.FloorToInt(DayNight.Hours / 3f) + Days.Day * 8);
        if (h % 100 < (night ? 35 : 45)) Hud.Toast(night ? "Everybody is asleep, or pretends to be" : "Nobody is at home", Hud.Note.Info); else Hud.Talk(null, a.Unit, night ? "Do you know what time it is?!" : answers[h / 100 % answers.Length]);
    }
    // a list of the storeys of a building; 'at': the one he is on
    public static void ChooseFloor(Place p, int at, Action<int> go) => Hud.List(p.name, "Which storey?", () =>
    {
        var o = new List<Hud.Offer>(); void Row(int f, string name, string note, Ico icon, Color? tint = null) => o.Add(new Hud.Offer { name = name, note = note, icon = icon, tint = tint, price = f == at ? "Here" : f == 0 ? "G" : (f + 1).ToString(), enabled = f != at, close = true, pick = () => go(f) });
        bool flats = p.Home, mine = Homes.Mine.Real && Homes.Mine.place == p; if (mine) Row(Homes.Mine.floor - 1, "Home", Homes.Mine.Unit + ", your flat", Ico.Home, Ui.Green); if (at != 0) Row(0, "Ground floor", "Out to the street", Ico.Arrow);
        for (int f = 1; f < p.floors; f++) { string n = (f + 1).ToString("00"); Row(f, "Level " + (f + 1), flats ? "#" + n + "-100 to #" + n + "-" + (100 + (Homes.PerFloor - 1) * 2) : p.kind == PlaceKind.Hotel ? "Rooms " + (f + 1) + "01 to " + (f + 1) + "14" : Shell.Tenant(p, f), flats ? Ico.Key : p.kind == PlaceKind.Hotel ? Ico.Bed : Ico.Work); }
        return o;
    });

    // ---------- what is done with things ----------
    static int leftovers = -1;
    // the furniture at home, if nobody has taken it over (HomeSpots)
    internal static void Own(Action<Player> by, Player q, int what)
    {
        if (by != null) { by(q); return; } switch (what)
        {
            case 0: Trade.Sleep(Days.Until(7f), 100f, 0f); break;
            case 1: Hud.List("Fridge", "What is there is yours", () => { var o = new List<Hud.Offer>(); bool had = leftovers == Days.Day; o.Add(new Hud.Offer { name = "Cold water", note = Food.Of("water")?.Effect, icon = Ico.Cup, pick = () => q.gear.Consume(Food.Of("water")) }); o.Add(new Hud.Offer { name = "Rice from yesterday", note = had ? "Eaten. There will be more tomorrow." : Food.Of("caifan")?.Effect, icon = Ico.Food, enabled = !had, pick = () => { leftovers = Days.Day; q.gear.Consume(Food.Of("caifan")); } }); return o; }); break;
            case 2: Hud.Counter("Wardrobe", null, _ => Trade.OutfitWares(false), 0, "Other clothes: witnesses describe somebody else"); break;
            default: Trade.OpenSafe(); break;
        }
    }
    public static Action<Player, string> Train;      // "run" or "lift", half an hour of it: for whoever keeps count of his fitness
    public static Action<Player> Electronics;        // the electronics counter in the malls
    internal static void Workout(Player q, string what)
    {
        if (Busy) return; if (q.Stamina < 0.35f) { Hud.Toast("Get your breath back first", Hud.Note.Info); return; } if (q.gear.hunger < 0.12f) { Hud.Toast("Not on an empty stomach", Hud.Note.Info); return; }
        Hud.Fade(() => { var me = Player.I; if (!me || me.body.Dead) return; Days.Skip(0.5f); me.Stamina = 0.05f; me.gear.hunger = Mathf.Max(0.05f, me.gear.hunger - 0.10f); if (Train != null) Train(me, what); else Hud.Toast(what == "run" ? "Five kilometres in half an hour. Your legs know it" : "Four sets. Tomorrow the stairs will hurt", Hud.Note.Good); }, 1f);
    }
    internal static void Read(Player q)
    { if (Busy) return; Hud.Fade(() => { var me = Player.I; if (!me || me.body.Dead) return; Days.Skip(1f); me.Stamina = 1f; string[] facts = { "One hour later you know a great deal about harbour cranes", "The old tram line ran exactly where the bus lanes are now", "You read that a hawker's stall can stay in a family for four generations", "You have read the same page five times, but it was very quiet", "The rain trees along the avenue are older than any building on it" }; Hud.Toast(facts[Random.Range(0, facts.Length)], Hud.Note.Info); }, 1f); }
    internal static void Offer(string done)
    { if (done == null) { if (Player.I) Player.I.Stamina = 1f; Hud.Toast("It is cool and quiet here. You breathe out", Hud.Note.Info); return; } if (!Purse.Pay(100)) { Hud.Toast("That takes $1", Hud.Note.Bad); return; } Synth.Play2D(Synth.Tinkle(), 0.3f); Hud.Toast(done, Hud.Note.Info); }
    internal static void Gadgets(Player q) { if (Electronics != null) Electronics(q); else Hud.Talk(null, "Shop assistant", "The new phones arrive next week. The old ones are the same, only cheaper, and sold out."); }
    internal static string DeskText() => Crime.Stars == 1 || Crime.Stars == 2 ? "Turn yourself in with a lawyer and pay $" + Crime.PayOffPrice(Crime.Stars).ToString("N0") : "Ask at the counter";
    internal static void Desk()
    { if (Crime.Stars == 1 || Crime.Stars == 2) { Crime.PayOff(Crime.Stars); return; } Hud.Talk(null, "Duty officer", Crime.Stars > 2 ? "Hands where I can see them!" : DayNight.Hours < 12f ? "Good morning. Lost something, or found something?" : "If it is about the neighbour's karaoke: we know, we know."); }

    // ---------- every frame ----------
    static float lookT;
    public static void Tick(Player p)
    {
        if (coming != null) { coming.Step(cur == null && !Lifts.Riding ? 4f : 2.5f); if (coming != null && Time.unscaledTime - comingT > 3f) Arrive(); }
        Lifts.Tick(p); if (cur == null) { if (Inside != null) Light(p); return; }
        if (!cur.done) return; cur.Tick(p); Light(p); if (Lifts.Moving || Hud.Fading || p.car) return; var s = cur.s; Vector3 at = p.body.Ragdolled && p.body.hips ? p.body.hips.position : p.transform.position, d = at - s.origin; float x = Vector3.Dot(d, s.right), z = Vector3.Dot(d, s.inw);
        if (cur.p.kind == PlaceKind.Mall) Floor = Mathf.Clamp(Mathf.RoundToInt((at.y - s.Y) / cur.p.floorH), 0, 3);
        // over a parapet, out of the foot of the lift, or anywhere else outside: he is in the street again
        bool tower = SlabBlock(cur.p) && Mathf.Abs(x) < 2.8f; if (x < s.L - 0.5f || x > s.R + 0.5f || z > s.D + 0.5f || z < (tower ? s.walkOut ? -0.95f : -1.6f : -0.6f)) { if (!Game.Over && !p.body.Dead || s.walkOut) Leave(); return; }
        if (at.y < s.Y + s.low - 2.5f && !p.body.Dead) p.MoveTo(s.entry + Vector3.up * 0.05f, s.entryYaw);   // through the floor: back to the door
    }

    // ---------- light ----------
    static Material[] mats; static Texture2D inks; static Light[] lamps; static readonly Shell.Lamp[] lit = new Shell.Lamp[3]; static readonly float[] bright = new float[3]; static readonly Shell.Lamp[] best = new Shell.Lamp[3]; static float matteE = -1f, level, lightT; static ParticleSystemRenderer rain; static float farWas;
    static int idE; static readonly Vector3[] six = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }; static readonly Color[] sixC = new Color[6]; static readonly Color warm = new Color(1f, 0.965f, 0.90f);
    static readonly Material[] loose = new Material[Shell.LAYERS]; static Color32[] inkPx;
    static Material Indoor(string name, float smooth, float mode, float bake)
    {
        var sh = Shader.Find("FreeRoam/Indoor"); if (sh == null || !sh.isSupported) return new Material(GameKit.Mat(Color.white, smooth, 0f, inks)) { name = name }; var m = new Material(sh) { name = name, enableInstancing = true };
        CityArt.Bind(m); m.SetTexture("_InkTex", inks); m.SetTexture("_PrintTex", Resources.Load<Texture2D>("Art/goods")); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Mode", mode); m.SetFloat("_Bake", bake); m.SetColor(idE, Color.black); return m;
    }
    static void Mats()
    {
        if (mats != null && mats[0]) return; idE = Shader.PropertyToID("_EmissionColor"); inks = new Texture2D(Shell.INKS, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "indoor colours" }; inkPx = new Color32[Shell.INKS];
        var letters = Resources.Load<Texture2D>("Art/letters"); var sh = Shader.Find("FreeRoam/IndoorShade"); mats = new[] { Indoor("indoors matte", 0.10f, 0f, 1f), Indoor("indoors gloss", 0.62f, 0f, 1f), GameKit.Glow(Color.white, Color.black), GameKit.Glow(Color.white, Color.black, letters, letters), GameKit.Transparent(new Color(0.62f, 0.74f, 0.76f, 0.10f), 0.92f), Indoor("indoors screen", 0.4f, 0f, 1f), Indoor("indoors prints", 0.35f, 1f, 1f), sh ? new Material(sh) : GameKit.Transparent(Color.clear) };
        mats[2].name = "indoors lamp"; mats[3].name = "indoors letters"; mats[3].SetFloat("_Smoothness", 0.2f); mats[4].name = "indoors glass"; mats[7].name = "indoors shade"; matteE = -1f; Shell.NewInk = true;
        loose[0] = Indoor("loose matte", 0.12f, 0f, 0f); loose[1] = Indoor("loose gloss", 0.70f, 0f, 0f); loose[2] = GameKit.Glow(Color.white, new Color(1f, 0.94f, 0.80f) * 2f); loose[3] = GameKit.Mat(Color.white, 0.25f, 0f, letters, key: "loose letters"); loose[4] = GameKit.Transparent(new Color(0.80f, 0.90f, 0.92f, 0.16f), 0.95f); loose[5] = Indoor("loose screen", 0.4f, 0f, 1f); loose[5].SetColor(idE, Color.white * 0.8f); loose[6] = Indoor("loose prints", 0.40f, 1f, 0f); loose[7] = mats[7];
    }
    // the materials of single things that do not carry a room's light (food, targets, what somebody holds)
    public static Material Loose(int layer) { Ink(); return loose[layer]; }
    // the colours used so far go into a small picture; their alpha says what they are made of
    static void Ink()
    {
        Mats(); if (!Shell.NewInk) return; Shell.NewInk = false; for (int i = 0; i < Shell.Inks.Count; i++) inkPx[i] = Shell.Inks[i]; inks.SetPixels32(inkPx); inks.Apply(false);
    }
    internal static Material[] Skins() { Ink(); return mats; } internal static void LightNow() => lightT = 0f;
    public static float Bright = 1.15f;   // how light the rooms look, whatever the time of day: 1 = like a well-lit shop
    // The rooms carry their own light (worked out in Shell.Shade). It is made as strong as the camera's exposure asks for, less what falls in from the sky, so that a room looks the same at noon and at midnight; three real lamps near the player light people and guns.
    static void Light(Player p)
    {
        float now = Time.unscaledTime; if (now >= lightT || matteE < 0f)
        {
            lightT = now + 0.2f; Mats(); float ev = 1.6f; var st = VolumeManager.instance.stack; if (st != null) { var g = st.GetComponent<ColorAdjustments>(); if (g != null && g.active && g.postExposure.value > 0.1f) ev = g.postExposure.value; } float full = Bright / Mathf.Pow(2f, ev);
            RenderSettings.ambientProbe.Evaluate(six, sixC); float sky = 0f; foreach (var c in sixC) sky += (c.r * 0.3f + c.g * 0.55f + c.b * 0.15f) / 6f; level = full; float e = Mathf.Max(full * 0.35f, full - Mathf.Max(0f, sky) * 0.8f);
            if (Mathf.Abs(e - matteE) > matteE * 0.01f || matteE < 0f) { matteE = e; mats[0].SetColor(idE, warm * e); mats[1].SetColor(idE, warm * e); mats[6].SetColor(idE, warm * e); mats[2].SetColor(idE, warm * full * 1.7f); mats[3].SetColor(idE, Color.white * e * 0.75f); mats[5].SetColor(idE, Color.white * full * 1.25f); }
        }
        if (Lifts.Riding || cur == null) { Lamps(false); return; } Lamps(true); Rainy(false); if (now >= lookT) { lookT = now + 0.25f; Nearest(p.transform.position + Vector3.up * 1.4f, cur.s); }
        float dt = Time.unscaledDeltaTime; for (int i = 0; i < 3; i++)
        {
            bool keep = lit[i] != null && Array.IndexOf(best, lit[i]) >= 0; bright[i] = Mathf.MoveTowards(bright[i], keep ? 1f : 0f, dt * 4f); if (!keep && bright[i] <= 0f) { lit[i] = null; foreach (var b in best) if (b != null && Array.IndexOf(lit, b) < 0) { lit[i] = b; break; } if (lit[i] != null) lamps[i].transform.position = lit[i].at + Vector3.down * 0.5f; }
            lamps[i].enabled = lit[i] != null && bright[i] > 0.01f; if (lit[i] != null) lamps[i].intensity = level * 2.4f * bright[i] * Mathf.Min(lit[i].power, 2.2f);
        }
    }
    static void Nearest(Vector3 at, Shell s)
    {
        float b0 = float.MaxValue, b1 = b0, b2 = b0; best[0] = best[1] = best[2] = null; foreach (var l in s.lamps)
        {
            Vector3 d = l.at - at; d.y *= 2.2f; float m = d.sqrMagnitude; if (m > 13f * 13f) continue; if (at.x < l.room.xMin - 0.4f || at.x > l.room.xMax + 0.4f || at.z < l.room.yMin - 0.4f || at.z > l.room.yMax + 0.4f) m += 40f;   // lamps of the next room come last
            if (m < b0) { b2 = b1; best[2] = best[1]; b1 = b0; best[1] = best[0]; b0 = m; best[0] = l; } else if (m < b1) { b2 = b1; best[2] = best[1]; b1 = m; best[1] = l; } else if (m < b2) { b2 = m; best[2] = l; }
        }
    }
    static void Lamps(bool on)
    {
        if (lamps == null || !lamps[0]) { if (!on) return; lamps = new Light[3]; for (int i = 0; i < 3; i++) { var l = new GameObject("room light").AddComponent<Light>(); l.transform.SetParent(Game.Root, false); l.type = LightType.Point; l.range = 8.5f; l.shadows = LightShadows.None; l.color = new Color(1f, 0.95f, 0.87f); l.enabled = false; lamps[i] = l; lit[i] = null; bright[i] = 0f; } }
        if (on) return; for (int i = 0; i < 3; i++) { lamps[i].enabled = false; lit[i] = null; bright[i] = 0f; }
    }
    // it does not rain in the living room; one hears it on the roof
    static void Rainy(bool outside)
    {
        if (!rain) { var d = DayNight.I; var t = d ? d.transform.Find("rain") : null; if (!t) return; rain = t.GetComponent<ParticleSystemRenderer>(); }
        if (rain && rain.enabled != outside) rain.enabled = outside;
    }
    // rooms without windows: nothing of the city needs to be drawn
    const float BLIND = 62f;
    static void View(bool blind)
    { var c = GameKit.Cam; if (!c) return; if (blind) { if (c.farClipPlane != BLIND) farWas = c.farClipPlane; c.farClipPlane = BLIND; } else if (farWas > 0f) { if (c.farClipPlane == BLIND) c.farClipPlane = farWas; farWas = 0f; } }

    // ---------- one storey, or one flat ----------
    sealed partial class Rooms
    {
        public readonly Place p; public readonly int floor, unit; public readonly Shell s; public GameObject go; public bool done; readonly IEnumerator work; readonly List<Interact.Spot> spots = new List<Interact.Spot>(); readonly List<Collider> off = new List<Collider>(); readonly List<Mesh> meshes = new List<Mesh>(); bool open;
        public Rooms(Place place, int storey, int flat) { Shell.Hour = DayNight.Hours; p = place; floor = storey; unit = flat; s = new Shell(place, storey, flat); work = Work(); }
        static readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
        // goes on building for so many milliseconds
        public void Step(float ms) { if (done) return; using var span = Hitch.Span("rooms"); watch.Restart(); while (!done && watch.Elapsed.TotalMilliseconds < ms) if (!work.MoveNext()) done = true; }
        public void Finish() { while (!done) if (!work.MoveNext()) done = true; }

        IEnumerator Work()
        {
            var plan = s.Plan(); while (true) { bool more; Shell.Bare(); try { more = plan.MoveNext(); } catch (Exception e) { Debug.LogException(e); break; } if (!more) break; yield return null; }
            Shell.Bare(); var last = s.Dress(); while (true) { bool more; try { more = last.MoveNext(); } catch (Exception e) { Debug.LogException(e); break; } if (!more) break; yield return null; }
            Shell.Bare(); if (s.solids.Count == 0) s.Ground(); s.Shades(); s.Lid(); go = new GameObject("rooms " + p.name + " " + floor); go.SetActive(false); go.transform.SetParent(Game.Root, false); Ink(); yield return null;
            for (int i = 0; i < Shell.LAYERS; i++)
            {
                if (s.mb[i].Count == 0) continue; var m = City.ToMesh(s.mb[i], "rooms " + i, false); meshes.Add(m); var r = GameKit.Render(go.transform, "layer " + i, m, mats[i], false).GetComponent<MeshRenderer>(); r.lightProbeUsage = LightProbeUsage.Off; s.mb[i] = null; yield return null;
            }
            int placed = 0; foreach (var q in s.props) { var pf = Shell.Stock(q.name); if (!pf) continue; var o = UnityEngine.Object.Instantiate(pf, q.at, Quaternion.Euler(0f, q.yaw, 0f), go.transform); o.transform.localScale = pf.transform.localScale * q.scale; foreach (var c in o.GetComponentsInChildren<Collider>()) c.enabled = false; if (++placed % 6 == 0) yield return null; }   // the finer things: plants, cups, lamps
            var wall = new GameObject("room walls"); wall.transform.SetParent(go.transform, false); wall.AddComponent<BulletSurface>().material = Ammo556.Mat.Brick; var thing = new GameObject("room things"); thing.transform.SetParent(go.transform, false); var wood = thing.AddComponent<BulletSurface>(); wood.material = Ammo556.Mat.Pine; wood.thickness = 0.05f; var door = new GameObject("room door") { layer = 2 }; door.transform.SetParent(go.transform, false);
            int n = 0; foreach (var q in s.solids) { var c = (q.door ? door : q.wall ? wall : thing).AddComponent<BoxCollider>(); c.center = (q.lo + q.hi) * 0.5f; c.size = Vector3.Max(q.hi - q.lo, Vector3.one * 0.01f); if (++n % 60 == 0) yield return null; }
            foreach (var st in s.stairs) { Moving(st); yield return null; }
        }

        public void Open()
        {
            if (open) return; open = true; go.SetActive(true); foreach (var u in s.uses) spots.Add(Interact.Add(u.at, u.r, u.text, u.use, u.when)); if (s.hasDoor) spots.Add(Interact.Add(s.exit, 1.35f, unit >= 0 ? "Go out" : "Leave " + p.name, Out)); Off(p.solid); Off(p.upper);
            // whatever else of the outer building stands in these rooms
            Rect r = p.lot; Vector3 c = new Vector3(r.center.x, s.Y + s.ceiling * 0.5f, r.center.y), e = new Vector3(r.width * 0.5f - 0.08f, s.ceiling * 0.5f - 0.12f, r.height * 0.5f - 0.08f); Sweep(c, e); if (SlabBlock(p)) Sweep(s.origin - s.inw * 0.6f + Vector3.up * s.ceiling * 0.5f, new Vector3(1f, s.ceiling * 0.5f - 0.12f, 1f)); if (s.hasDoor && unit < 0) Sweep((DoorOf(p) + s.exit) * 0.5f + Vector3.up * 1.2f, new Vector3(0.4f, 0.7f, 0.4f)); Physics.SyncTransforms(); Enlist(); if (s.lift.HasValue) Lifts.Stand(s); else Lifts.Gone();
        }
        static readonly Collider[] found = new Collider[256];
        void Sweep(Vector3 mid, Vector3 half) { int n = Physics.OverlapBoxNonAlloc(mid, half, found, Quaternion.identity, 1 << 0, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var c = found[i]; if (c is BoxCollider && (c.name == "building" || c.name == "solid")) Off(c); } }
        public void HandOver(List<Collider> to) { to.AddRange(off); off.Clear(); }
        void Off(Collider c) { if (c && c.enabled) { c.enabled = false; off.Add(c); } }
        public void Close() { foreach (var c in off) if (c) c.enabled = true; off.Clear(); foreach (var q in spots) Interact.Remove(q); spots.Clear(); open = false; Drop(); }
        // taken away without a trace
        public void Drop() { done = true; Dismiss(); foreach (var m in meshes) if (m) UnityEngine.Object.Destroy(m); meshes.Clear(); if (go) UnityEngine.Object.Destroy(go); go = null; }

        // ---------- moving staircases ----------
        class Belt { public Shell.Stair st; public Transform steps, last; public Vector3 base0, slope; public float at; } readonly List<Belt> belts = new List<Belt>(); const int STEPS = 20;
        void Moving(Shell.Stair st)
        {
            float dz = st.run / STEPS, dy = st.rise / STEPS; var q = Quaternion.LookRotation(st.dir); var many = City.ToMesh(Shell.Steps(-1, STEPS - 1, dz, dy, st.half), "steps", false); var one = City.ToMesh(Shell.Steps(STEPS - 1, STEPS, dz, dy, st.half), "last step", false); meshes.Add(many); meshes.Add(one);
            var b = new Belt { st = st, slope = st.dir * dz + Vector3.up * dy, base0 = st.foot, steps = GameKit.Render(go.transform, "steps", many, mats[1], false).transform, last = GameKit.Render(go.transform, "last step", one, mats[1], false).transform }; b.steps.SetPositionAndRotation(st.foot, q); b.last.SetPositionAndRotation(st.foot, q); belts.Add(b);
            var ramp = new GameObject("room stairs"); ramp.transform.SetParent(go.transform, false); Vector3 up = st.dir * st.run + Vector3.up * st.rise; ramp.transform.SetPositionAndRotation(st.foot, Quaternion.LookRotation(up)); var c = ramp.AddComponent<BoxCollider>(); c.center = new Vector3(0f, -0.15f, up.magnitude * 0.5f); c.size = new Vector3(st.half * 2f, 0.3f, up.magnitude); foreach (float e in new[] { -1f, 1f }) { var g = ramp.AddComponent<BoxCollider>(); g.center = new Vector3(e * (st.half + 0.06f), 0.4f, up.magnitude * 0.5f); g.size = new Vector3(0.1f, 1.1f, up.magnitude); } ramp.AddComponent<BulletSurface>().material = Ammo556.Mat.MildSteel;
        }
        const float SPEED = 0.5f;   // m/s along the slope, as they really run
        void Belts(Player p)
        {
            float dt = Time.deltaTime; if (dt <= 0f || belts.Count == 0) return; Vector3 at = p.transform.position; bool stands = !p.car && p.cc.enabled && !p.body.Ragdolled && !p.body.Dead; foreach (var b in belts)
            {
                var st = b.st; b.at = Mathf.Repeat(b.at + (st.up ? 1f : -1f) * SPEED * dt / b.slope.magnitude, 1f); b.steps.position = b.base0 + b.slope * b.at; Vector3 l = b.base0 + b.slope * b.at; l.y = Mathf.Min(l.y, b.base0.y + st.rise / STEPS * 0.45f); b.last.position = l;   // the last step sinks under the landing
                if (!stands) continue; Vector3 d = at - st.foot; float t = Vector3.Dot(d, st.dir), side = Mathf.Abs(Vector3.Dot(d, new Vector3(st.dir.z, 0f, -st.dir.x))), line = Mathf.Clamp01(t / st.run) * st.rise; if (side > st.half + 0.05f || t < -0.25f || t > st.run + 0.25f || d.y < line - 0.35f || d.y > line + 0.35f) continue; stands = false;
                Vector3 go = b.slope.normalized * (st.up ? SPEED : -SPEED) * dt; p.cc.Move(go + Vector3.down * 0.02f);   // (pressed onto the step, or he would count as falling)
            }
        }
        public void Tick(Player p) { Belts(p); People(p); }
    }
}
