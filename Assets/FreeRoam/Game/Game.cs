using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Starts the whole game when Play is pressed and runs the slow, city-wide jobs: traffic, people, police, pickups, Wasted and Busted.
public class Game : MonoBehaviour
{
    public static Transform Root;
    public static bool Over; public static float OverAt; public static string OverText;
    static Light sunLight => RenderSettings.sun;
    ColorAdjustments grade;
    float overUntil; bool busted; public static bool WasBusted => inst && inst.busted;
    static Game inst;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Root = null; Over = false; OverAt = 0f; OverText = null; inst = null; }   // Domain Reload can be off: statics would keep destroyed objects from the last Play

    public static void Boot()
    {
        // physics at 100 Hz: tyre and suspension forces are stiff, a 10 ms step keeps them stable
        Time.fixedDeltaTime = 0.01f;
        Physics.defaultSolverIterations = 10;
        QualitySettings.meshLodThreshold = 4f;   // the scanned/modelled cars carry up to 2M triangles: switch to their coarser Mesh LODs sooner (no visible change at normal distances)
        Human.SetupLayers();
        var root = new GameObject("FreeRoam"); Root = root.transform;
        inst = root.AddComponent<Game>();
        City.Build(Root);
        DayNight.Create(Root);
        Traffic.Init(Root); Peds.Init(Root); Crime.Init(Root);
        var start = City.Start;   // the plaza in the middle of town
        var p = Player.Create(Root, new Vector3(start.x0 + 20f, City.KERB + 0.05f, start.z0 + 8f));
        p.Money = 400;   // a newcomer's savings: enough for a used pistol or a week of chicken rice, not both
        // a car waiting at the kerb next to the player
        Vehicle.Create(Traffic.Root, Vehicle.Type.Sports, new Vector3(start.x0 + 14f, 0.05f, start.z0 - City.ROAD * 0.5f + City.LANE * 1.5f), 90f);
        inst.Setup(); Trade.Init(); Household.Init(); Cycles.Init(); Jobs.Init(); Fares.Init(); Clues.Init(); Phone.Init(); Tutorial.Init(); SaveGame.Init();   // (MONEY; the saved game last: it sets down where he is after everything else has been read)
        Interiors.Init();   // (WORLD: doors, lifts, where one wakes up)
        Creative.Init();   // (WORK: before the title page looks for a saved game)
        Hud.Create(Root);   // last: it applies the saved settings to everything above
        inst.StartCoroutine(Warmup.Run());
    }

    void Setup()
    {
        var vol = FindAnyObjectByType<Volume>();
        if (vol != null)
        {
            var prof = vol.profile;   // an instance copy: the project's profile asset is not modified
            if (!prof.TryGet(out grade)) grade = prof.Add<ColorAdjustments>(true);
            grade.saturation.overrideState = true; grade.postExposure.overrideState = true;
            if (!prof.TryGet<Bloom>(out var bloom)) bloom = prof.Add<Bloom>(true);
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.32f; bloom.threshold.overrideState = true; bloom.threshold.value = 1.25f; bloom.scatter.overrideState = true; bloom.scatter.value = 0.62f;
            if (!prof.TryGet<Tonemapping>(out var tm)) tm = prof.Add<Tonemapping>(true);
            tm.mode.overrideState = true; tm.mode.value = TonemappingMode.ACES;
            // a photographic grade: the film curve (ACES) brings contrast enough, a soft lens vignette
            grade.contrast.overrideState = true; grade.contrast.value = -5f;
            if (!prof.TryGet<Vignette>(out var vg)) vg = prof.Add<Vignette>(true);
            vg.intensity.overrideState = true; vg.intensity.value = 0.22f; vg.smoothness.overrideState = true; vg.smoothness.value = 0.45f;
        }
        var cam = Camera.main;
        if (cam) { var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = true; }
        GraphicsTier.Apply();
        SoundScape.Init(gameObject);   // (PEOPLE: everything one hears round about, Life/SoundScape)
    }

    // The eye gets used to the shade: under a viaduct, in a void deck or a five-foot way the picture opens up by up to two thirds of a stop, and the street outside grows bright, as it does when one really stands there. One ray a frame, in turn to eight pieces of the sky.
    int ray; readonly bool[] shut = new bool[8]; float shade; static readonly Vector3[] up8 = Up8(); static Vector3[] Up8() { var a = new Vector3[8]; a[0] = Vector3.up; a[1] = new Vector3(0.12f, 1f, -0.1f).normalized; for (int i = 2; i < 8; i++) { float q = i * 60f * Mathf.Deg2Rad; a[i] = new Vector3(Mathf.Cos(q), 1.25f, Mathf.Sin(q)).normalized; } return a; }
    float Shade()
    {
        var cam = GameKit.Cam; if (!cam || Arena.On || Interiors.Inside != null || Player.I && Player.I.car) { shade = Mathf.MoveTowards(shade, 0f, Time.deltaTime * 1.5f); return shade; }
        ray = (ray + 1) & 7; shut[ray] = Physics.Raycast(cam.transform.position, up8[ray], 28f, 1 << 0, QueryTriggerInteraction.Ignore); int n = 0; foreach (bool b in shut) if (b) n++; float want = 0.68f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.5f, 7.5f, n));
        return shade = Mathf.Lerp(shade, want, 1f - Mathf.Exp(-Time.deltaTime * (want > shade ? 1.3f : 2.2f)));   // into the dark slowly, out of it faster
    }
    void Update()
    {
        if (grade != null)
        {   // the eye (and any camera) opens up as the light goes: a little in the late afternoon, when whole streets lie in the shade, more at night. (0.42 by day left every shadow almost black: it was judged in a test without the film curve)
            float y = sunLight ? -sunLight.transform.forward.y : 1f, day = y > 0.36f ? Mathf.Lerp(1.95f, 1.2f, Mathf.InverseLerp(0.36f, 0.75f, y)) : Mathf.Lerp(2.7f, 1.95f, Mathf.InverseLerp(0.05f, 0.36f, y)); grade.postExposure.value = Mathf.Lerp(day, 1.9f, Mathf.SmoothStep(0f, 1f, DayNight.Night01)) + Shade() * (1f - DayNight.Night01);
        }
        var p = Player.I; if (p == null) return;
        if (Arena.On) { using (Hitch.Span("match")) Arena.Tick(p); return; }   // a shooting match far away: the city waits
        Vector3 pp = p.Where;
        using (Hitch.Span("traffic")) Traffic.Tick(pp); using (Hitch.Span("people")) Peds.Tick(pp); Pickups.Tick(pp); City.Tick(p);   // (WORLD)
        using (Hitch.Span("people")) Exposure.Tick(p);   // (PEOPLE: who can see his guns)
        using (Hitch.Span("traffic")) { Buses.Tick(p); Taxis.Tick(p); Metro.Tick(p); Tanks.Tick(p); Rescue.Tick(p); }
        if (!Over) using (Hitch.Span("police")) Crime.Tick(p);
        using (Hitch.Span("life")) { Days.Tick(); p.gear.Tick(p); Weather.Tick(p, Time.deltaTime); Creative.Tick(p); GearLook.Tick(p); Bills.Tick(p); Charges.Tick(); Garage.Tick(p); Cycles.Tick(p); Meals.Tick(p); Range.Tick(); Clues.Tick(p); Stalls.Tick(p); FarBodies.Tick(p); StopBoards.Tick(p); Interiors.Tick(p); Jobs.Tick(p); Phone.Tick(p); Tutorial.Tick(p); SaveGame.Tick(); }
        if (!Over && p.body.Dead) { Over = true; busted = false; OverAt = Time.unscaledTime; OverText = "WASTED"; overUntil = Time.unscaledTime + 5f; Stats.TimesWasted++; Care.Died(p); Crime.Clear(); }   // (Hud slows the clock while this lasts)
        if (Over)
        {
            if (grade != null) { grade.saturation.value = Mathf.MoveTowards(grade.saturation.value, -100f, Time.unscaledDeltaTime * 80f); }
            if (Time.unscaledTime > overUntil) Respawn();
        }
        else if (grade != null) grade.saturation.value = Mathf.MoveTowards(grade.saturation.value, -15f * DayNight.Rain01, Time.deltaTime * 50f);
    }

    public static void Busted()
    { if (PerfBench.Busy) return;   /* (a measurement is not cut short) */
        if (Over) return;
        var p = Player.I;
        Over = true; inst.busted = true; Stats.TimesBusted++; OverAt = Time.unscaledTime; OverText = "BUSTED"; inst.overUntil = Time.unscaledTime + 4f;
        Care.Arrested(p); p.body.HandsUp = true; p.Paused = true;
        Crime.Clear();
    }

    // awake again: in the hospital with a bill, or at the police station with a list of charges (Life/Care.cs)
    void Respawn()
    {
        var p = Player.I; Over = false; p.Paused = false; Hud.Cut();
        if (busted) Care.Book(p); else Care.Wake(p); busted = false;
    }
}
