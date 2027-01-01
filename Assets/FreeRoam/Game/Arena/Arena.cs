using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public enum ArenaMode { Flag, Deathmatch, Snipers, MostKills }
public enum BotLevel { Auto, Easy, Medium, Hard, Pro, Adaptive, Rush }

// What is chosen before a match; remembered between sessions.
[System.Serializable] public class ArenaSetup
{
    public ArenaMode mode = ArenaMode.Deathmatch; public int map = 0, mates = 3, foes = 4, gun = 2, minutes = 8, goal = 0, respawn = 3; public int[] level = new int[16], guns = new int[16], optics = { 0, 1, 0, 1, 1, 0, 0, 0 }, under = new int[8];   // optics: what is mounted on each gun of the rack; map -1: by lot; goal 0: the usual one; level, guns: one for each bot, own side first; guns -1: the bot picks
    public bool real, nades = true, ownFire = false, film = true; public int gravity = 100, jump = 100, speed = 100, energy = 100, heat = 100, rate = 100, heal = 100, walls = 0;   // real: wounds as in the rest of the game, otherwise as in a shooting game; ownFire: one can hit one's own side; the rest in per cent of the usual: weight of everything, height of a jump, speed of the bullets, what they carry, how the barrel heats up, rounds per minute, how fast health comes back; film: the opening and the ending; walls: 0 stop bullets, 1 thin ones let them through, 2 all of them do
    public const int SIDE = 8; public int Goal => goal > 0 ? goal : mode == ArenaMode.Flag ? 3 : mode == ArenaMode.Snipers ? 20 : 40;
    public bool Counted => goal > 0 || minutes == 0;   // "most kills": the first to reach the number wins, if one was chosen or nothing else would end the match
    public ArenaSetup Copy() => JsonUtility.FromJson<ArenaSetup>(JsonUtility.ToJson(this));   // the page changes its own copy, never the match that is running
    public ArenaSetup() { for (int i = 0; i < 16; i++) { level[i] = (int)BotLevel.Medium; guns[i] = -1; } }
    const string KEY = "fr.arena";
    public static ArenaSetup Read() { try { var s = JsonUtility.FromJson<ArenaSetup>(PlayerPrefs.GetString(KEY, "")); if (s != null && s.level != null && s.level.Length == 16 && s.guns != null && s.guns.Length == 16) { s.map = Mathf.Clamp(s.map, -1, ArenaMap.All.Length - 1); s.mates = Mathf.Clamp(s.mates, 0, SIDE - 1); s.foes = Mathf.Clamp(s.foes, 1, SIDE); s.gun = Mathf.Clamp(s.gun, 0, Arena.Rack.Length - 1); if (s.optics == null || s.optics.Length != Arena.Rack.Length) s.optics = new ArenaSetup().optics; if (s.under == null || s.under.Length != Arena.Rack.Length) s.under = new int[Arena.Rack.Length]; return s; } } catch (System.Exception) { } return new ArenaSetup(); }
    public void Keep() { if (Hud.Unattended) return; PlayerPrefs.SetString(KEY, JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
}

// A shooting match beside the ordinary game: two sides, or everybody against everybody, on one of ten arenas far away from the city. The ordinary life is written down before and put back afterwards; nothing done here touches it.
// This file: entering and leaving, the rules of the four kinds of match, wounds, coming back, grenades and the player's slide. ArenaMaps: the places. ArenaBot: who plays against him. ArenaUi: what is seen.
public class Arena : MonoBehaviour
{
    public class Fighter
    {
        public string name; public Human h; public Arsenal arms; public ArenaBot bot; public int team, kills, deaths, caps, heads, gun, nades; public float diedAt = -99f, bornAt, hurtAt = -99f; public bool down; public Fighter by; public GunDef with; public bool Me => bot == null;
        public Vector3 At => h ? h.transform.position : Vector3.zero; public bool Up => h && !down && !h.Dead; public bool fired; public bool Safe => !fired && Time.time - bornAt < 2.5f;   // Safe: just come back: nobody can hurt him until he shoots or 2.5 s are over
        public Color Col => team == 0 ? Azure : Crimson;
    }
    public class Banner { public int team; public Vector3 home; public Fighter with; public Transform t; public Material cloth; public bool away; public float dropAt; public Vector3 At => t.position; }
    public class News { public Fighter who, by; public string gun; public bool head; public float at; public string text; public Color col; }

    public static readonly Color Azure = new Color(0.36f, 0.66f, 1f), Crimson = new Color(1f, 0.36f, 0.28f);
    public static readonly GunDef[] Rack = { Guns.Glock, Guns.MP5, Guns.SAR21, Guns.M16, Guns.AK, Guns.R870, Guns.AWM, Guns.P90 };
    public static bool On { get; private set; } public static bool Live { get; private set; } public static bool Ended { get; private set; } public static bool Settings, Picking;   // Picking: he has to choose his gun before he goes (back) into the match; Live: the match is running; Settings: the ordinary pause pages are open on top of it
    public static Arena I; public static ArenaSetup Set; public static ArenaMap Map; public static ArenaMode Mode => Set.mode; public static bool Solo => Set.mode == ArenaMode.MostKills;
    public static readonly List<Fighter> All = new List<Fighter>(); public static Fighter Me; public static readonly int[] Score = new int[2]; public static float Left; public static readonly Banner[] Flags = new Banner[2]; public static readonly List<News> Feed = new List<News>();
    public static float Rating, Adapt, Progress; public static string Winner; public static bool Won; static bool title, busy; static string life; static Vector3 weight = new Vector3(0f, -9.81f, 0f); static bool wasFp;
    static readonly string[] calls = { "Kestrel", "Otter", "Monsoon", "Durian", "Banyan", "Hornbill", "Pepper", "Falcon", "Copper", "Tembusu", "Viper", "Lantern", "Pandan", "Bishop", "Civet", "Harbour", "Myna", "Rambutan", "Storm", "Kopi", "Tapir", "Anchor", "Gecko", "Saga" };
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { On = Live = Ended = Settings = Picking = title = busy = false; Aim = 0; Beat = -9f; lockT = lowAt = -1f; I = null; Set = null; Map = null; All.Clear(); Me = null; Feed.Clear(); Flags[0] = Flags[1] = null; life = null; Score[0] = Score[1] = 0; noises.Clear(); slideT = -1f; Rating = Adapt = 0.35f; Winner = ""; }

    public static readonly Color Kit = new Color(0.95f, 1.8f, 3.3f);   // the dye of his own side's uniforms
    public static bool Foe(Fighter a, Fighter b) => a != b && (Solo || a.team != b.team);
    // ---------- the rules one can turn, as factors (1 outside a match) ----------
    static float K(int p) => On && Set != null ? p * 0.01f : 1f; public static float Gravity => On && Set != null ? K(Set.gravity) : 1f; public static float BulletSpeed => On && Set != null ? K(Set.speed) : 1f; public static float Energy => On && Set != null ? K(Set.energy) : 1f; public static float Heat => On && Set != null ? K(Set.heat) : 1f; public static float Rate => On && Set != null ? Mathf.Max(0.05f, K(Set.rate)) : 1f; public static int Walls => On && Set != null ? Set.walls : 0;
    // leaving the ground: the height is what was chosen, whatever things weigh (0.55 m is usual); landing hurts only when he falls further than he can jump
    public static float Leap(float v) => On && Set != null ? v * Mathf.Sqrt(K(Set.jump) * Mathf.Max(0.02f, Gravity)) : v; public static float Hard => On ? Mathf.Max(7f, Leap(3.9f) * 1.2f) : 7f;
    public static float Through = 1f;   // what is left of the round that is striking now, after the walls it went through

    public static Fighter Of(Human h) { for (int i = 0; i < All.Count; i++) if (All[i].h == h) return All[i]; return null; }
    public static string Name(ArenaMode m) => m == ArenaMode.Flag ? "Capture the flag" : m == ArenaMode.Deathmatch ? "Deathmatch" : m == ArenaMode.Snipers ? "Snipers only" : "Most kills";
    public static string Rule(ArenaMode m) => m == ArenaMode.Flag ? "Take the other side's flag and carry it to your own. Yours must be at home." : m == ArenaMode.Deathmatch ? "Two sides. The first to reach the number of kills wins." : m == ArenaMode.Snipers ? "Two sides, bolt-action rifles only." : "Everybody against everybody. The most kills when the time is up, or the first to reach the number to win.";
    public static string Name(BotLevel l) => l == BotLevel.Pro ? "Pro player" : l.ToString();
    public static string Tell(BotLevel l) => l switch { BotLevel.Auto => "Picks a level from how you did in your last matches", BotLevel.Easy => "Slow to notice you, shoots wide", BotLevel.Medium => "An ordinary player", BotLevel.Hard => "Quick, uses cover, aims well", BotLevel.Pro => "Plays like a professional: holds angles, strafes, slides, goes for the head. Each has a role of their own", BotLevel.Adaptive => "Gets better or worse during the match as you do", _ => "Runs straight at you and shoots at arm's length" };

    // ---------- in and out ----------
    public static string Hindrance() { var p = Player.I; if (!p || !p.body) return "Not ready yet"; if (Warmup.Progress < 1f) return "Still loading"; if (Hud.Open == Hud.Page.Title || Hud.Open == Hud.Page.Arena && Hud.ArenaFromTitle) return null; if (Crime.Stars > 0) return "Lose the police first"; if (Game.Over || p.body.Dead || p.body.Ragdolled || Interiors.Busy) return "Not just now"; return null; }
    public static void Begin(ArenaSetup s)
    {
        if (busy) return; if (!On) { string no = Hindrance(); if (no != null) { Hud.Toast(no, Hud.Note.Bad); Ui.SndDeny(); return; } }
        busy = true; Set = s.Copy(); Set.Keep(); bool first = !On; if (first) { title = Hud.ArenaFromTitle; Leave1(); }
        Quiet(false); On = true; Live = Ended = false; Settings = false; Free(false); ArenaFilm.Stop(); lastFell = lastHome = null; Progress = 0f; Hud.I.Show(Hud.Page.None); Hud.ArenaLoading(true); Physics.gravity = Vector3.down * 9.81f * Mathf.Max(0.01f, Gravity); if (!I) { I = new GameObject("Arena").AddComponent<Arena>(); I.transform.SetParent(Game.Root, false); } I.StopAllCoroutines(); I.StartCoroutine(I.Raise());
    }
    // out of the ordinary life: it is saved, noted, and the streets stand still
    static void Leave1()
    {
        weight = Physics.gravity; var p = Player.I; if (!title) SaveGame.Flush(); Phone.Close(); Hud.EndTalk(); Hud.Goal(null); Jobs.Stop(); if (Taxis.Busy) Taxis.Cancel(); life = SaveGame.Snap(); wasFp = p.FirstPerson; if (p.car) { if (p.car.rb) p.car.rb.linearVelocity = Vector3.zero; p.ExitCar(); } if (Rides.In != null) Rides.Leave(); if (Interiors.Inside != null) Interiors.Leave(); Crime.Clear();
        if (Traffic.Root) Traffic.Root.gameObject.SetActive(false); if (Peds.Root) Peds.Root.gameObject.SetActive(false); p.gear.worn.Clear(); p.gear.bag = null; p.gear.rig = true; p.gear.gunsHidden = false; p.gear.hunger = 1f; p.gear.Changed(); Rating = PlayerPrefs.GetFloat("fr.arena.rating", 0.35f);
    }
    public static void Exit()
    {
        if (!On || busy) return; busy = true; Quiet(false); I.StopAllCoroutines(); Live = false; Free(false); ArenaFilm.Stop(); Hud.I.Show(Hud.Page.None); Hud.ArenaLoading(false); I.Down(); var p = Player.I; if (p.body.Dead || p.body.Ragdolled) p.body.Revive(); p.body.Crouch = p.body.Lean = 0f; slideT = -1f; Stature(p); p.arms.slots.RemoveAll(q => !q.d.melee); p.arms.Select(0); p.Dress(false); All.Clear(); Me = null; Feed.Clear(); noises.Clear();
        if (Traffic.Root) Traffic.Root.gameObject.SetActive(true); if (Peds.Root) Peds.Root.gameObject.SetActive(true); On = false; Physics.gravity = weight; SaveGame.Load(life); life = null; p.SetFirstPerson(wasFp && !title); Hud.Cut(); Destroy(I.gameObject); I = null; busy = false; if (title) { SaveGame.Rest(); Hud.I.Show(Hud.Page.Title); }
    }
    void Down() { foreach (var f in All) if (!f.Me && f.h) { if (f.h.Gun) Destroy(f.h.Gun.gameObject); Destroy(f.h.gameObject); } foreach (var b in Flags) if (b != null && b.t) { foreach (var m in b.t.GetComponentsInChildren<MeshFilter>()) Destroy(m.sharedMesh); Destroy(b.cloth); Destroy(b.t.gameObject); } Flags[0] = Flags[1] = null; foreach (var g in nades) if (g.t) Destroy(g.t.gameObject); nades.Clear(); Map?.Clear(); Map = null; }

    System.Collections.IEnumerator Raise()
    {
        yield return null; yield return null; var p = Player.I; if (p.body.Dead || p.body.Ragdolled) p.body.Revive(); Down(); All.Clear(); Feed.Clear(); noises.Clear(); Score[0] = Score[1] = 0; Ended = false; Winner = ""; Adapt = Rating;
        Map = ArenaMap.All[Set.map >= 0 ? Set.map : Random.Range(0, ArenaMap.All.Length)]; p.cc.enabled = false; ScopeGlass.Prepare(); yield return Map.Build(transform, Random.Range(1, 1 << 30), k => Progress = 0.75f * k); Physics.SyncTransforms(); Progress = 0.75f; if (GraphicsTier.Integrated && !Application.isEditor && GraphicsTier.Lean == 0) { GraphicsTier.SetLean(1); yield return null; yield return null; GraphicsTier.SetLean(2); yield return null; yield return null; GraphicsTier.SetLean(0); }   /* (seen once behind the loading screen, so that nothing has to be made ready when the laptop gets hot in the middle of a fight) */ DayNight.Hours = Map.hour; yield return null;
        p.Dress(true); Me = new Fighter { name = "You", h = p.body, arms = p.arms, team = 0, gun = Set.gun }; All.Add(Me); p.body.OnHurt -= Hurt; p.body.OnHurt += Hurt; Spawn(Me); p.SetFirstPerson(true);
        int n = Set.mates + Set.foes; var names = new List<string>(calls);
        for (int i = 0; i < n; i++)
        {
            bool mate = i < Set.mates; int slot = mate ? i : ArenaSetup.SIDE + i - Set.mates; int k = Random.Range(0, names.Count); var f = new Fighter { name = names[k], team = mate ? 0 : 1 }; names.RemoveAt(k);
            var look = new Human.Look { cop = true, folk = Human.Folk.Tactical, height = Random.Range(1.72f, 1.82f), build = 1f, skin = new Color(0.72f, 0.53f, 0.38f), hair = Color.black, top = Color.black, bottom = Color.black, shoes = Color.black }; f.h = Human.Create(transform, Map.blue[0], look, f.name); f.h.IsCop = false; f.h.Side(mate && !Solo ? Kit : new Color(3.5f, 1.0f, 0.78f)); f.h.OnHurt += Hurt; f.arms = new Arsenal(f.h);
            f.bot = f.h.gameObject.AddComponent<ArenaBot>(); f.bot.Init(f, (BotLevel)Set.level[slot], Set.guns[slot], i); All.Add(f); Spawn(f); Progress = 0.75f + 0.25f * (i + 1) / n; yield return null;
        }
        if (Mode == ArenaMode.Flag) { Flags[0] = Flag(0, Map.blueFlag); Flags[1] = Flag(1, Map.redFlag); }
        yield return null; System.GC.Collect(); yield return null; /* what building it left lying about is cleared away now, behind the loading screen, not by a 45 ms stop in the middle of the match */ Left = Set.minutes * 60f; Hud.ArenaLoading(false); busy = false; Time.timeScale = 1f; FrameGen.Cut(); Free(true); while (Picking) { ArenaFilm.Wait(); yield return null; } ArenaFilm.Stop(); Arm(Me); if (Set.film) yield return ArenaFilm.Opening(); p.SetFirstPerson(true); for (int c = 3; c > 0; c--) { Hud.ArenaCall(c.ToString(), Name(Mode) + ". " + Map.name); Ui.SndMove(); yield return new WaitForSeconds(0.8f); } foreach (var f in All) { f.bornAt = Time.time; f.fired = false; } Live = true; Quiet(true); Hud.ArenaCall("Go", ""); Ui.SndOk();
    }

    // The cleaner of the memory stops everything for about 45 ms, once a minute. A match leaves hardly 4 MB a minute behind, so while it runs the cleaner rests; it works behind the loading screen, while he is down and on the page at the end. (Should the heap grow by 250 MB all the same, it is let go at once.)
    static long heap; static float sweptAt;
    static void Quiet(bool on)
    {
#if !UNITY_EDITOR
        UnityEngine.Scripting.GarbageCollector.GCMode = on ? UnityEngine.Scripting.GarbageCollector.Mode.Manual : UnityEngine.Scripting.GarbageCollector.Mode.Enabled;
#endif
        heap = System.GC.GetTotalMemory(false); sweptAt = Time.unscaledTime;
    }
    static void Sweep() { System.GC.Collect(); heap = System.GC.GetTotalMemory(false); sweptAt = Time.unscaledTime; }

    // ---------- every frame (Game.Update, in place of the city) ----------
    public static float Wait => Set.respawn + (Mode == ArenaMode.Flag ? 3 : 0);   // with a flag to fetch, whoever falls is missed a little longer
    public static void Tick(Player p)
    {
        if (Map == null) return; DayNight.Hours = Map.hour; p.gear.hunger = 1f; for (int i = 0; i < Ammo.KINDS; i++) if (Ammo.Carried(i) < 500) Ammo.Set(i, 999); foreach (var f in All) if (!f.Me && f.h && !f.down) { var s = f.arms.Cur; if (s != null && !s.d.melee) s.reserve = 999; }
        if (ArenaFilm.On) ArenaFilm.Step(p); if (Picking) Choosing(p); Grenades(Time.deltaTime); if (!Live) return; if (Time.frameCount % 64 == 0) { long more = System.GC.GetTotalMemory(false) - heap; if (more > 250L << 20 || Me != null && Me.down && Time.time - Me.diedAt > 0.4f && Time.unscaledTime - sweptAt > 30f && more > 4L << 20) Sweep(); } float dt = Time.deltaTime; if (Set.minutes > 0) Left -= dt; else Left += dt; var kb = Keyboard.current;
        foreach (var f in All)
        {
            if (!f.h) continue; if (f.down) { if (Time.time - f.diedAt > Wait && !(f.Me && Picking)) using (Hitch.Span("return")) Spawn(f); continue; }
            if (f.h.transform.position.y < Map.fall + ArenaMap.O.y || f.h.Ragdolled && !f.h.Dead) { f.h.LastAttacker = null; f.h.Damage(1000f, null); continue; }
            if (Set.heal > 0 && f.h.Health < 100f && Time.time - f.hurtAt > 5f) f.h.Health = Mathf.Min(100f, f.h.Health + 20f * K(Set.heal) * dt);
            if (f.h.Velocity.sqrMagnitude > 3f * 3f && f.h.Grounded && Time.frameCount % 20 == 0) Noise(f, 13f);
        }
        if (Me != null && Me.Up && kb != null && !Hud.MenuOpen) { if (kb.gKey.wasPressedThisFrame && Set.nades && Me.nades > 0 && tossAt < 0f && p.body.Toss()) { Me.nades--; tossAt = Time.time + (p.ArtistOn ? 0.05f : Human.TossOut); p.arms.Hold(Human.TossLen); } if (tossAt >= 0f && Time.time >= tossAt) { tossAt = -1f; Vector3 fw = p.cam.transform.forward, eye = p.transform.position; eye.y = p.body.HeadPos.y; /* over the middle of his body: the head leans forward when he aims, into a thin wall he stands at */ float ahead = Physics.SphereCast(eye, 0.06f, fw, out var near, 0.5f, 1 << 0, QueryTriggerInteraction.Ignore) ? Mathf.Max(0f, near.distance - 0.03f) : 0.5f; Throw(Me, eye + fw * ahead, fw * 15.5f + Vector3.up * 3.2f + p.body.Velocity * 0.6f); } }
        Afar(p); if (Mode == ArenaMode.Flag) Carry(); if (Set.minutes > 0 && Left <= 0f) End();
    }

    // ---------- one gun, chosen at the start and after every death, and kept until the next ----------
    static void Free(bool on)
    {   // the mouse belongs to the row of guns, the player waits
        on &= Mode != ArenaMode.Snipers && (!Hud.Unattended || DbgPick); if (Picking == on) return; Picking = on; if (!on) Hud.PickOff(); Aim = Me != null ? Me.gun : 0; PickLeft = PickAll = Live ? 9f : 16f; lockT = -1f; beatAt = 0f; if (Player.I) Player.I.Paused = on; if (!Hud.MenuOpen) { Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = on; }
    }
    public static bool DbgPick;
    static void Choosing(Player p)
    {
        if (Hud.MenuOpen) return; p.Paused = true; if (Cursor.lockState != CursorLockMode.None) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } var kb = Keyboard.current; if (kb == null) return; float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); if (lockT >= 0f) { lockT -= dt; if (lockT <= 0f) Free(false); return; }
        PickLeft -= dt; if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || PickLeft <= 0f) { Pick(Aim); return; } for (int i = 0; i < Rack.Length; i++) if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { Point(i); return; }
        if (kb.eKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) NextSight(1); else if (kb.qKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) NextSight(-1); else if (kb.fKey.wasPressedThisFrame && GunAdds.Takes(Rack[Aim].model, GunAdds.LAUNCHER)) Below((Under(Aim) + 1) % GunAdds.KINDS);
        int d = (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame ? 1 : 0) - (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame ? 1 : 0); if (d != 0) Point((Aim + d + Rack.Length) % Rack.Length);
        // the heart beats faster as the time runs out
        beatAt -= dt; if (beatAt <= 0f) { float k = Mathf.Clamp01(PickLeft / PickAll); beatAt = Mathf.Lerp(0.40f, 1.05f, k); Beat = Time.unscaledTime; var thump = Synth.Noise("heart", 0.13f, 1f, 95f); Synth.Play2D(thump, Mathf.Lerp(0.85f, 0.45f, k)); Synth.Play2D(thump, Mathf.Lerp(0.55f, 0.28f, k), 0.17f); }
    }
    // Aim: the gun he is looking at; the same key or click again, Space, or the end of the time locks it in
    public static int Aim { get; private set; } public static float PickLeft, PickAll = 1f, Beat = -9f; static float lockT = -1f, beatAt; public static bool Locked => Picking && lockT >= 0f;
    public static int Optic(int gun) { if (gun < 0 || Set == null) return 0; int o = Set.optics[gun]; return GunSights.Takes(Rack[gun].model, o) ? o : 0; }
    // another sight on the gun he is looking at
    public static void Sight(int o) { if (!Picking || Locked || !GunSights.Takes(Rack[Aim].model, o) || Optic(Aim) == o) return; Set.optics[Aim] = o; Set.Keep(); Synth.Play2D(Synth.Click(), 0.6f); }
    // what hangs below its barrel
    public static int Under(int gun) { if (gun < 0 || Set == null) return 0; int u = Set.under[gun]; return GunAdds.Takes(Rack[gun].model, u) ? u : 0; }
    public static void Below(int u) { if (!Picking || Locked || !GunAdds.Takes(Rack[Aim].model, u) || Under(Aim) == u) return; Set.under[Aim] = u; Set.Keep(); Synth.Play2D(Synth.MagIn(), 0.5f); }
    static void NextSight(int d) { for (int k = 1; k < GunSights.KINDS; k++) { int o = ((Optic(Aim) + d * k) % GunSights.KINDS + GunSights.KINDS) % GunSights.KINDS; if (GunSights.Takes(Rack[Aim].model, o)) { Sight(o); return; } } }
    public static void Point(int i) { if (!Picking || Locked) return; if (i == Aim) { Pick(i); return; } Aim = i; Synth.Play2D(Synth.MagIn(), 0.4f); }
    public static void Pick(int i) { if (!Picking || Me == null) return; Aim = Me.gun = Set.gun = i; Set.Keep(); lockT = 0.65f; Synth.Play2D(Synth.Rack(), 0.8f); Synth.Play2D(Synth.Noise("film", 0.9f, 1f, 110f), 0.9f, 0.08f); }

    // ---------- coming back ----------
    static readonly List<Vector3> pick = new List<Vector3>();
    static Vector3 Place(Fighter f)
    {
        float Near(Vector3 q) { float m = 1e9f; foreach (var o in All) if (o.Up && Foe(f, o)) m = Mathf.Min(m, (o.At - q).sqrMagnitude); return m; } bool Free(Vector3 q) { foreach (var o in All) if (o != f && o.h && !o.down && (o.At - q).sqrMagnitude < 0.9f) return false; return true; }
        if (!Solo && Map.Vast && Live && Mode != ArenaMode.Flag)
        {   // a very large arena: not the whole way from the base again, but near his own people, 25 to 60 m from the others and out of their sight
            Vector3 b = default; float bs = -1e9f; for (int i = 0; i < 40; i++) { var q = Map.points[Random.Range(0, Map.points.Count)]; float e = Mathf.Sqrt(Near(q)); if (e < 25f || !Free(q)) continue; float own = 60f; foreach (var o in All) if (o != f && o.Up && o.team == f.team) own = Mathf.Min(own, (o.At - q).magnitude); float v = -Mathf.Abs(Mathf.Min(e, 200f) - 40f) - own * 0.5f; foreach (var o in All) if (o.Up && Foe(f, o) && Sees(o.h.HeadPos, q + Vector3.up)) { v -= 50f; break; } if (v > bs) { bs = v; b = q; } } if (bs > -1e8f) return b;
        }
        if (!Solo) { var l = f.team == 0 ? Map.blue : Map.red; pick.Clear(); foreach (var q in l) if (Free(q) && Near(q) > 11f * 11f) pick.Add(q); if (!Live && pick.Count > 0) return pick[Random.Range(0, pick.Count)];
            // his base, unless somebody stands there waiting for him: then anywhere in his half that the others do not see
            bool Seen(Vector3 q) { foreach (var o in All) if (o.Up && Foe(f, o) && Sees(o.h.HeadPos, q + Vector3.up * 1.2f)) return true; return false; } pick.RemoveAll(Seen); if (pick.Count > 0) return pick[Random.Range(0, pick.Count)];
            Vector3 b = default; float bs = 0f, own = f.team == 0 ? -1f : 1f; for (int i = 0; i < 40; i++) { var q = Map.points[Random.Range(0, Map.points.Count)]; if ((q.z - ArenaMap.O.z) * own < Map.hz * 0.2f || !Free(q)) continue; float e = Mathf.Min(Mathf.Sqrt(Near(q)), 40f) * (Seen(q) ? 0.25f : 1f); if (e > bs) { bs = e; b = q; } } if (bs > 0f) return b; }
        Vector3 best = Map.blue[0]; float bd = -1f; for (int i = 0; i < 48 && Map.points.Count > 0; i++) { var q = Map.points[Random.Range(0, Map.points.Count)]; if (!Free(q)) continue; float d = Mathf.Min(Near(q), 900f) * Random.Range(0.8f, 1f); foreach (var o in All) if (o.Up && Foe(f, o) && Sees(o.h.HeadPos, q + Vector3.up)) { d *= 0.12f; break; } if (d > bd) { bd = d; best = q; } } return best;
    }
    // nothing between two points. The capsule the player walks with lies on the layer of the walls and round his own head and chest: it is looked through, or nobody could ever see him
    public static bool Sees(Vector3 a, Vector3 b) { Vector3 d = (b - a).normalized; for (int i = 0; i < 4; i++) { if (!Physics.Linecast(a, b, out var h, 1 << 0, QueryTriggerInteraction.Ignore)) return true; if (!(h.collider is CharacterController)) return false; a = h.point + d * 0.05f; if (Vector3.Dot(b - a, d) <= 0f) return true; } return false; }
    static void Spawn(Fighter f)
    {
        Vector3 at = Place(f), to = ArenaMap.O - at; to.y = 0f; float yaw = to.sqrMagnitude > 1f ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : 0f; f.down = false; f.fired = false; f.bornAt = Time.time; f.hurtAt = -99f; f.nades = 2; f.h.Revive(); f.h.LastAttacker = null;
        if (f.Me)
        {
            var p = Player.I; p.MoveTo(at + Vector3.up * 0.06f, yaw); p.Stamina = 1f; slideT = tossAt = -1f; Arm(f); p.SetFirstPerson(true);   // a match is played through his own eyes only
        }
        else { f.h.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); f.bot.Reborn(); Arm(f); }
    }
    static void Arm(Fighter f)
    {
        var a = f.arms; if (!f.Me) f.gun = f.bot.PickGun(); var d = Mode == ArenaMode.Snipers ? Guns.AWM : Rack[Mathf.Clamp(f.gun, 0, Rack.Length - 1)]; a.slots.RemoveAll(s => !s.d.melee); a.reloadEnd = 0f; if (a.slots.Count == 0) a.Give(Guns.Fists, 0);
        var got = a.Give(d, 0); got.optic = f.Me ? Optic(System.Array.IndexOf(Rack, d)) : 0; got.under = f.Me ? Under(System.Array.IndexOf(Rack, d)) : 0; if (got.under == GunAdds.LAUNCHER) { got.tubeFull = Set.nades; got.rounds40 = Set.nades ? 3 : 0; }
        foreach (var s in a.slots) if (!s.d.melee) { s.inMag = s.d.mag; s.reserve = 999; } if (f.Me) for (int i = 0; i < Ammo.KINDS; i++) Ammo.Set(i, 999); a.cur = 0; a.nextShot = 0f; a.Select(1);
    }

    // ---------- wounds ----------
    // points a round takes from the chest at close range, and the distance from which it takes less: about three to five hits, as in the shooting games one trains for
    public static (float dmg, float far) Force(string m) => m switch { "glock17" => (26f, 14f), "mp5" => (24f, 16f), "sar21" => (31f, 45f), "m16a4" => (35f, 50f), "ak47" => (36f, 35f), "r870" => (13f, 7f), "awm" => (110f, 400f), "p90" => (21f, 20f), _ => (25f, 20f) };
    static Human.Part part; static bool lastHead;
    public static float Wound(Human h, Human.Part where, Human by, float real, Vector3 at)
    {
        lastHead = false; var v = Of(h); var a = by ? Of(by) : null; if (v == null || !Live || v.Safe) return 0f; if (a != null && a != v && !Foe(a, v) && !Set.ownFire) return 0f; real *= Energy * Through; lastHead = where == Human.Part.Head; if (a == null || Set.real) return real;
        var (d, far) = Force(a.arms.Cur?.d.model); float m = Vector3.Distance(a.At, v.At); d *= Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(far, far * 3f, m)) * Energy * Through; return d * (where == Human.Part.Head ? 3.4f : where == Human.Part.Neck ? 2f : where == Human.Part.Chest ? 1f : where == Human.Part.Spine || where == Human.Part.Hips ? 0.95f : 0.72f);
    }
    static void Hurt(Human who, float dmg, Human by)
    {
        if (!On) return; using var span = Hitch.Span("hurt"); var f = Of(who); if (f == null || f.down) return; f.hurtAt = Time.time; var a = by ? Of(by) : null; if (a == f) a = null; if (a != null) f.bot?.Hit(a); if (!who.Dead) return;
        f.down = true; f.diedAt = Time.time; f.deaths++; if (Live) lastFell = f; f.by = a; f.with = blast ? null : a?.arms.Cur?.d; bool head = lastHead && a != null && !blast; lastHead = false; if (f.Me) Free(Live);
        bool own = a != null && !Foe(a, f); if (own) { a.kills--; if (Mode == ArenaMode.Deathmatch || Mode == ArenaMode.Snipers) Score[a.team] = Mathf.Max(0, Score[a.team] - 1); Say(a.name + (a.Me ? " have" : " has") + " hit one of their own side", a.Col); } else if (a != null) { a.kills++; if (head) a.heads++; if (Live) { if (Mode == ArenaMode.Deathmatch || Mode == ArenaMode.Snipers) Score[a.team]++; } if (a.Me) { if (blast) Ui.SndHit(false, true); Hud.ArenaKill(f.name, head); if (f.bot.level == BotLevel.Adaptive) Adapt = Mathf.Clamp(Adapt + 0.04f, 0f, 1f); } else if (f.Me && a.bot.level == BotLevel.Adaptive) Adapt = Mathf.Clamp(Adapt - 0.055f, 0f, 1f); }
        Feed.Add(new News { who = f, by = a, gun = blast ? "Grenade" : a != null ? a.arms.Cur?.d.name : "", head = head, at = Time.time }); if (Feed.Count > 6) Feed.RemoveAt(0); foreach (var b in Flags) if (b != null && b.with == f) Drop(b);
        if (Live && (Mode == ArenaMode.Deathmatch || Mode == ArenaMode.Snipers) && (Score[0] >= Set.Goal || Score[1] >= Set.Goal)) End();
        if (Live && Solo && a != null && Set.Counted && a.kills >= Set.Goal) End();
    }

    // ---------- the flags ----------
    static Banner Flag(int team, Vector3 at)
    {
        var t = new GameObject("flag").transform; t.SetParent(I.transform, false); t.position = at; var pole = new GameKit.MB(); pole.Cylinder(Vector3.zero, Vector3.up * 2.4f, 0.025f, 0.02f, 8); pole.Cylinder(Vector3.zero, Vector3.up * 0.06f, 0.28f, 0.24f, 16); GameKit.Render(t, "pole", pole.ToMesh("pole"), GameKit.Mat(new Color(0.72f, 0.73f, 0.75f), 0.6f, 0.5f, key: "flagpole"));
        var cloth = new GameKit.MB(); for (int i = 0; i < 8; i++) { float a = i * 0.13f, b = a + 0.13f; static float w(float x) => Mathf.Sin(x * 7f) * 0.05f * x; for (int s = 0; s < 2; s++) { Vector3 p0 = new Vector3(w(a), 1.65f, a), p1 = new Vector3(w(a), 2.35f, a), p2 = new Vector3(w(b), 2.35f, b), p3 = new Vector3(w(b), 1.65f, b); if (s == 0) cloth.Quad(p0, p1, p2, p3, Vector3.left, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else cloth.Quad(p3, p2, p1, p0, Vector3.right, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }
        Color c = team == 0 ? new Color(0.10f, 0.30f, 0.80f) : new Color(0.80f, 0.10f, 0.07f); var dye = GameKit.Glow(c * 0.85f, c * 0.22f); dye.SetFloat("_Smoothness", 0.05f); /* cloth: with a gloss it mirrored the sky and looked white */ GameKit.Render(t, "cloth", cloth.ToMesh("cloth"), dye); return new Banner { team = team, home = at, t = t, cloth = dye };
    }
    static void Drop(Banner b) { var f = b.with; b.with = null; b.dropAt = Time.time; b.t.SetParent(I.transform, true); b.t.rotation = Quaternion.identity; b.t.position = ArenaMap.Ground(f.At); Say((b.team == 0 ? "Your" : "Their") + " flag was dropped", b.team == 0 ? Azure : Crimson); }
    static void Carry()
    {
        foreach (var b in Flags)
        {
            if (b == null) continue; if (b.with != null) { var w = b.with; b.t.SetPositionAndRotation(w.At + Vector3.up * 0.15f - w.h.transform.forward * 0.32f, w.h.transform.rotation); var own = Flags[w.team]; if (own.with == null && !own.away && Flat(w.At - own.home) < 1.9f) { b.with = null; Home(b); Score[w.team]++; w.caps++; lastHome = w; Say(w.name + (w.Me ? " have" : " has") + " captured the flag", w.Col); if (w.team == 0) Ui.SndOk(); else Ui.SndDeny(); if (Score[w.team] >= Set.Goal) End(); } continue; }
            if (b.away && Time.time - b.dropAt > 25f) { Home(b); Say((b.team == 0 ? "Your" : "Their") + " flag is back home", b.team == 0 ? Azure : Crimson); continue; }
            foreach (var f in All) { if (!f.Up || Flat(f.At - b.At) > 1.5f || Mathf.Abs(f.At.y - b.At.y) > 1.6f) continue; if (f.team == b.team) { if (!b.away) continue; Home(b); Say(f.name + " brought " + (b.team == 0 ? "your" : "their") + " flag back", f.Col); } else { b.with = f; b.away = true; Say(f.name + (f.Me ? " have" : " has") + " taken " + (b.team == 0 ? "your" : "their") + " flag", f.Col); if (b.team == 0) Ui.SndDeny(); else Ui.SndOk(); } break; }
        }
    }
    static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; } static void Home(Banner b) { b.away = false; b.t.SetPositionAndRotation(b.home, Quaternion.identity); } static void Say(string s, Color c) { Feed.Add(new News { text = s, at = Time.time, col = c }); if (Feed.Count > 6) Feed.RemoveAt(0); }

    public static void End()
    {
        if (!Live) return; Live = false; Ended = true; Free(false); Winner = ""; if (Solo) { Fighter b = Me; bool tie = false; foreach (var f in All) if (f.kills > b.kills) { b = f; tie = false; } else if (f != b && f.kills == b.kills) tie = true; Won = b == Me && !tie; Winner = tie ? "A draw at the top" : b.Me ? "You had the most kills" : b.name + " had the most kills"; }
        else { Won = Score[0] > Score[1]; Winner = Score[0] == Score[1] ? "A draw" : Won ? "Your side won" : "The other side won"; }
        // how good is he? The bots he met and how it went against them; the level "Auto" is taken from this
        float s = 0f; int n = 0; foreach (var f in All) if (!f.Me && Foe(f, Me)) { s += f.bot.Skill; n++; } int fights = Me.kills + Me.deaths; if (n > 0 && fights >= 4) { float at = Mathf.Clamp01(s / n + 0.45f * (Me.kills - Me.deaths) / fights); Rating = Mathf.Lerp(Rating, at, 0.45f); if (!Hud.Unattended) { PlayerPrefs.SetFloat("fr.arena.rating", Rating); PlayerPrefs.Save(); } }
        I.StartCoroutine(I.After(Left > 0f || Set.minutes == 0));
    }
    static Fighter lastFell, lastHome;
    // whole again at a place of the film's choosing
    public static void Stand(Fighter f, Vector3 at, float yaw) { f.h.gameObject.SetActive(true); f.h.Revive(); f.down = false; if (f.Me) { var p = Player.I; f.h.SetVisible(true); p.MoveTo(at + Vector3.up * 0.05f, yaw); if (f.arms.model) f.arms.model.gameObject.SetActive(true); } else f.h.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); f.arms.Select(1); }
    System.Collections.IEnumerator After(bool decided)
    {
        if (Set.film) { bool flag = Mode == ArenaMode.Flag; yield return ArenaFilm.Ending(!decided ? null : flag ? lastHome : lastFell, !flag); if (On && Ended && !busy) { Quiet(false); Hud.ArenaOpen(Hud.ArenaView.Result); } yield break; }
        Hud.ArenaCall(Won ? "Won" : Winner.Contains("raw") ? "Draw" : "Lost", Winner); yield return new WaitForSeconds(3f); if (On && Ended && !busy) { Quiet(false); Hud.ArenaOpen(Hud.ArenaView.Result); }
    }

    // ---------- what can be heard ----------
    public struct Sound { public Fighter who; public Vector3 at; public float r, t; } public static readonly List<Sound> noises = new List<Sound>();
    public static void Noise(Fighter f, float r) { if (f == null) return; if (noises.Count > 24) noises.RemoveAt(0); noises.Add(new Sound { who = f, at = f.At, r = r, t = Time.time }); }
    public static void Shot(Human h) { var f = Of(h); if (f != null) f.fired = true; Noise(f, 70f); }

    // the war goes on beyond the walls: a far gun, a burst, now and then something large
    static float farAt; static void Afar(Player p) { if (Time.time < farAt && farAt < Time.time + 30f) return; farAt = Time.time + Random.Range(4f, 13f); float a = Random.Range(0f, 6.28f); Vector3 at = p.transform.position + new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a)) * Random.Range(330f, 620f); I.StartCoroutine(Burst(at)); }
    static System.Collections.IEnumerator Burst(Vector3 at) { if (Random.value < 0.30f) { Synth.At(Synth.Explosion(), at, 1f, Random.Range(0.7f, 0.95f), 30f, 1500f); yield break; } string cal = Random.value < 0.5f ? "762" : "556"; float gap = Random.value < 0.6f ? Random.Range(0.09f, 0.12f) : Random.Range(0.3f, 0.8f); for (int i = 0, n = Random.Range(2, 8); i < n; i++) { Synth.Shot(cal, at, 0.8f); yield return new WaitForSeconds(gap); } }

    // ---------- grenades ----------
    class Nade { public Transform t; public Rigidbody rb; public Fighter by; public float at; } static readonly List<Nade> nades = new List<Nade>(); static bool blast; static Mesh nadeMesh; static float tossAt = -1f; const float FUSE = 2.6f, REACH = 7.5f;
    public static GameObject Body(Transform parent = null) { if (!nadeMesh) { var mb = new GameKit.MB(); mb.Sphere(Vector3.zero, new Vector3(0.032f, 0.042f, 0.032f), 10); mb.Cylinder(Vector3.up * 0.036f, Vector3.up * 0.062f, 0.012f, 0.012f, 8); mb.Box(new Vector3(0.006f, 0.0f, -0.007f), new Vector3(0.04f, 0.06f, 0.007f)); nadeMesh = mb.ToMesh("grenade"); } return GameKit.Render(parent ? parent : I.transform, "grenade", nadeMesh, GameKit.Mat(new Color(0.20f, 0.25f, 0.16f), 0.35f, key: "grenade")); }
    public static void Throw(Fighter f, Vector3 from, Vector3 vel)
    {
        var g = Body(); g.transform.position = from; g.layer = Human.RAGDOLL; var c = g.AddComponent<SphereCollider>(); c.radius = 0.04f; if (f.Me) Physics.IgnoreCollision(c, Player.I.cc); c.material = new PhysicsMaterial { bounciness = 0.35f, dynamicFriction = 0.6f, staticFriction = 0.6f }; var rb = g.AddComponent<Rigidbody>(); rb.mass = 0.4f; rb.angularDamping = 2.5f; rb.linearDamping = 0.05f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.linearVelocity = vel; rb.angularVelocity = Random.insideUnitSphere * 9f; nades.Add(new Nade { t = g.transform, rb = rb, by = f, at = Time.time + FUSE }); Synth.At(Synth.Click(), from, 0.5f, 1.3f); if (!f.Me) f.h.PunchAnim(); f.fired = true;
    }
    public static bool NadeNear(Vector3 p, out Vector3 at) { foreach (var n in nades) if (n.t && (n.t.position - p).sqrMagnitude < 6.5f * 6.5f) { at = n.t.position; return true; } at = default; return false; }
    static void Grenades(float dt)
    {
        for (int i = nades.Count - 1; i >= 0; i--)
        {
            var g = nades[i]; if (Time.time < g.at) continue; nades.RemoveAt(i); if (!g.t) continue; Vector3 p = g.t.position + Vector3.up * 0.15f; Destroy(g.t.gameObject); using (Hitch.Span("blast")) { Effects.Blast(p); Synth.At(Synth.Explosion(), p, 1f, 1.15f, 8f, 500f); } Noise(g.by, 60f); if (!Live) continue; blast = true;
            foreach (var f in All.ToArray()) { if (!Live) break; if (!f.Up || f.Safe || f != g.by && !Foe(g.by, f) && !Set.ownFire) continue; Vector3 c = f.h.Center; float d = Vector3.Distance(c, p); if (d > REACH || !Sees(p, c) && !Sees(p, f.h.HeadPos)) continue; f.h.LastAttacker = g.by.h; f.h.Damage(Mathf.Lerp(130f, 15f, d / REACH), g.by.h); if (f.h.Dead && f.h.Ragdolled) f.h.Ragdoll((c - p).normalized * 90f + Vector3.up * 40f, c); } blast = false;
        }
    }

    // a 40 mm round goes off: deadly within five metres, wounds out to fifteen; walls stop its splinters
    public static void Burst40(Human by, Vector3 p)
    {
        using (Hitch.Span("blast")) { Effects.Blast(p); Synth.At(Synth.Explosion(), p, 1f, 1.3f, 8f, 500f); } var g = Of(by); if (!On || g == null) { foreach (var h in Human.All.ToArray()) { if (!h || h.Dead) continue; float d = Vector3.Distance(h.Center, p); if (d < GunAdds.REACH && Sees(p, h.Center)) { h.LastAttacker = by; h.Damage(Splinters(d), by); if (h.Dead) h.Ragdoll((h.Center - p).normalized * 90f + Vector3.up * 40f, h.Center); } } return; }
        Noise(g, 60f); if (!Live) return; blast = true; foreach (var f in All.ToArray()) { if (!Live) break; if (!f.Up || f.Safe || f != g && !Foe(g, f) && !Set.ownFire) continue; Vector3 c = f.h.Center; float d = Vector3.Distance(c, p); if (d > GunAdds.REACH || !Sees(p, c) && !Sees(p, f.h.HeadPos)) continue; f.h.LastAttacker = by; float was = f.h.Health; f.h.Damage(Splinters(d), by); if (g.Me && f != g && f.h.Health < was) Hud.HitMarker(false, f.h.Dead); if (f.h.Dead && f.h.Ragdolled) f.h.Ragdoll((c - p).normalized * 90f + Vector3.up * 40f, c); } blast = false;
    }
    static float Splinters(float d) => d <= GunAdds.KILL ? Mathf.Lerp(150f, 101f, d / GunAdds.KILL) : Mathf.Lerp(85f, 6f, (d - GunAdds.KILL) / (GunAdds.REACH - GunAdds.KILL));
    // the bayonet: whoever stands within reach of its point, straight ahead
    static readonly RaycastHit[] touch = new RaycastHit[12]; public static void Thrust(Human by)
    {
        var p = Player.I; Vector3 o = p.cam.transform.position, fw = p.cam.transform.forward; int n = Physics.SphereCastNonAlloc(o, 0.14f, fw, touch, 1.75f, ~(1 << 2), QueryTriggerInteraction.Ignore); int k = -1; for (int i = 0; i < n; i++) { var c = touch[i].collider; if (c is CharacterController || Human.Of(c) == by) continue; if (k < 0 || touch[i].distance < touch[k].distance) k = i; } if (k < 0) return;
        var h = Human.Of(touch[k].collider); if (h == null) { Synth.At(Synth.Tinkle(), touch[k].point, 0.6f, 0.7f); if (touch[k].distance > 0f) Effects.Sparks(touch[k].point, touch[k].normal); return; } if (h.Dead) return; if (On) { var a = Of(by); var f = Of(h); if (f == null || a == null || !Live || f.Safe || !Foe(a, f) && !Set.ownFire) return; a.fired = true; }
        h.LastAttacker = by; h.Damage(On && !Set.real ? 75f : 90f, by); if (h.Dead && h.Ragdolled) h.Ragdoll(fw * 70f, h.Center); Synth.At(Synth.Thud(), h.Center, 0.9f, 1.2f); Hud.HitMarker(false, h.Dead); if (!On) Crime.Report(Crime.Kind.Assault, h.transform.position, by);
    }

    // ---------- the player's legs: low on bent knees (Ctrl held), and the slide out of a sprint ----------
    static float slideT = -1f, slideAt = -9f, lowAt = -9f; static Vector3 slideV; public static bool Sliding => slideT >= 0f; const float SLIDE = 0.80f;
    // how fast he goes (m/s): running is the usual, a light gun makes him a little quicker
    public static float Pace(GunDef d, bool sights, bool sprint, Vector2 inp) { float w = d.bolt ? 0.92f : d.handgun ? 1.06f : d.cal == "9mm" || d.cal == "57" ? 1.04f : 1f; return (sights ? d.bolt ? 2.3f : 3.2f : sprint ? 6.7f : inp.y < -0.3f ? 4.1f : 4.8f) * w; }
    // Player.OnFoot: the speed he wants is changed here, and how he gets to it: at once, without gliding; in the air he can still steer. true: nothing else moves him
    public static bool Legs(Player p, Keyboard kb, bool sprint, ref Vector3 want, ref Vector3 vel, float dt)
    {
        if (!Live) want = Vector3.zero; bool low = kb.cKey.isPressed || kb.leftCtrlKey.isPressed || DbgLow; var b = p.body; bool ground = p.cc.isGrounded; Vector3 v = vel; v.y = 0f; if (low && !lowWas) lowAt = Time.time; lowWas = low;
        // C out of a run straight ahead: a slide (sideways or back he crouches). One tap is enough, and pressed just before landing it still counts
        if (slideT < 0f && Time.time - lowAt < 0.22f && ground && Vector3.Dot(v, p.transform.forward) > 3.9f && Time.time - slideAt > 0.45f && Live) { lowAt = -9f; slideT = 0f; slideV = v.normalized * Mathf.Clamp(v.magnitude + 2f, 7.6f, 8.8f); Synth.At(Synth.Noise("slide", 0.5f, 0.6f, 900f), p.transform.position, 0.5f, 1f); }
        if (slideT >= 0f) { slideT += dt; float k = slideT / SLIDE; Vector3 steer = Vector3.ProjectOnPlane(want, slideV.normalized) * 0.25f; vel = slideV * Mathf.Lerp(1f, 0.45f, k * k) + steer; if (k >= 1f || !ground && k > 0.1f || Time.time - lowAt < 0.1f && k > 0.3f || p.cc.velocity.magnitude < 1.5f && k > 0.2f) { slideT = -1f; slideAt = Time.time; } else want = vel; }
        bool roof = b.Crouch > 0.3f && Physics.SphereCast(p.transform.position + Vector3.up * 0.9f, 0.24f, Vector3.up, out _, b.H - 1.1f, 1 << 0, QueryTriggerInteraction.Ignore); float to = low || slideT >= 0f || roof ? 1f : 0f; b.Crouch = Mathf.MoveTowards(b.Crouch, to, dt / 0.15f); b.Lean = Mathf.MoveTowards(b.Lean, slideT >= 0f ? 1f : 0f, dt / 0.14f);
        Stature(p); if (slideT >= 0f) return true; if (b.Crouch > 0.5f && ground && want.magnitude > 2.5f) want = want.normalized * 2.5f;
        vel = ground ? Vector3.MoveTowards(vel, want, (want.sqrMagnitude < 0.01f ? 40f : 34f) * dt) : want.sqrMagnitude < 0.01f ? vel : Vector3.MoveTowards(vel, want.normalized * Mathf.Max(want.magnitude, v.magnitude * 0.9f), 11f * dt); return true;
    }
    static void Stature(Player p) { float h = Mathf.Lerp(p.body.H, 1.15f, p.body.Crouch); if (Mathf.Abs(p.cc.height - h) > 0.005f) { p.cc.height = h; p.cc.center = new Vector3(0f, h * 0.5f, 0f); } }   // the capsule he walks with is as tall as he holds himself
    static bool lowWas; public static bool DbgLow;
}
