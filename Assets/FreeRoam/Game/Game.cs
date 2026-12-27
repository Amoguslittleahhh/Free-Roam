using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Starts the whole game when Play is pressed and runs the slow, city-wide jobs: traffic, people, police, pickups, Wasted and Busted.
public class Game : MonoBehaviour
{
    public static Transform Root;
    public static bool Over; public static float OverAt; public static string OverText;
    static Light sunLight => RenderSettings.sun;
    ColorAdjustments grade; AudioSource cityHum;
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
        var start = City.Blocks[8, 8];
        var p = Player.Create(Root, new Vector3(start.x0 + 20f, City.KERB + 0.05f, start.z0 + 8f));
        // a car waiting at the kerb next to the player
        Vehicle.Create(Traffic.Root, Vehicle.Type.Sports, new Vector3(start.x0 + 14f, 0.05f, start.z0 - City.ROAD * 0.5f + City.LANE * 1.5f), 90f);
        inst.Setup();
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
        cityHum = Synth.Loop(gameObject, Synth.City(), 0.12f); cityHum.spatialBlend = 0f;
    }

    void Update()
    {
        if (grade != null)
        {   // the eye (and any camera) opens up as the light goes: a little in the late afternoon, when whole streets lie in the shade, more at night. (0.42 by day left every shadow almost black: it was judged in a test without the film curve)
            float y = sunLight ? -sunLight.transform.forward.y : 1f, day = y > 0.36f ? Mathf.Lerp(1.95f, 1.2f, Mathf.InverseLerp(0.36f, 0.75f, y)) : Mathf.Lerp(2.7f, 1.95f, Mathf.InverseLerp(0.05f, 0.36f, y)); grade.postExposure.value = Mathf.Lerp(day, 1.9f, Mathf.SmoothStep(0f, 1f, DayNight.Night01));
        }
        var p = Player.I; if (p == null) return;
        Vector3 pp = p.car ? p.car.transform.position : p.transform.position;
        using (Hitch.Span("traffic")) Traffic.Tick(pp); using (Hitch.Span("people")) Peds.Tick(pp); Pickups.Tick(pp);
        if (!Over) using (Hitch.Span("police")) Crime.Tick(p);
        if (!Over && p.body.Dead) { Over = true; busted = false; OverAt = Time.unscaledTime; OverText = "WASTED"; overUntil = Time.unscaledTime + 5f; Stats.TimesWasted++; Crime.Clear(); }   // (Hud slows the clock while this lasts)
        if (Over)
        {
            if (grade != null) { grade.saturation.value = Mathf.MoveTowards(grade.saturation.value, -100f, Time.unscaledDeltaTime * 80f); }
            if (Time.unscaledTime > overUntil) Respawn();
        }
        else if (grade != null) grade.saturation.value = Mathf.MoveTowards(grade.saturation.value, -15f * DayNight.Rain01, Time.deltaTime * 50f);
    }

    public static void Busted()
    {
        if (Over) return;
        var p = Player.I;
        Over = true; inst.busted = true; Stats.TimesBusted++; OverAt = Time.unscaledTime; OverText = "BUSTED"; inst.overUntil = Time.unscaledTime + 4f;
        p.body.HandsUp = true; p.Paused = true;
        Crime.Clear();
    }

    void Respawn()
    {
        var p = Player.I;
        Over = false; p.Paused = false; Hud.Cut();
        if (busted)
        {   // weapons are confiscated, a fine is paid; released at the police station
            p.Money = Mathf.Max(0, p.Money - 500);
            p.arms.slots.RemoveAll(s => !s.d.melee); p.arms.Select(0);
            p.body.HandsUp = false;
            p.Respawn(City.PoliceDoor + Vector3.up * 0.05f);
            Hud.Toast("Released from custody. Fine: $500. Weapons confiscated.");
        }
        else
        {   // hospital bill
            int bill = Mathf.Min(p.Money, 1000);
            p.Money -= bill;
            p.Respawn(City.HospitalDoor + Vector3.up * 0.05f);
            Hud.Toast("Discharged from hospital. Bill: $" + bill.ToString("N0"));
        }
        p.body.Health = 100f;
    }
}
