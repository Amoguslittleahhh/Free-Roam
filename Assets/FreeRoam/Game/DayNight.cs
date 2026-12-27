using System.Collections.Generic;
using UnityEngine;

// Sun from real solar geometry for Singapore (1.29 N, 103.85 E, UTC+8) on today's date; one game day passes in 48 real minutes (30x).
// Light colour follows the sun's colour temperature, street lamps switch on at dusk like a photocell, windows light up at night.
// Weather: tropical showers that wet the roads (shinier asphalt, less tyre grip) and cool the air.
public class DayNight : MonoBehaviour
{
    public static DayNight I;
    public static float Hours = 9.5f;          // local clock time
    public const float TimeScale = 30f;
    public static float SunElevation;          // degrees
    public static float Night01;               // 0 day .. 1 full night
    public static float Rain01, Wetness;       // rain intensity now, how wet the ground is
    public static int DayOfYear = 321;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; Cloud = 0.42f; Hours = 9.5f; Rain01 = Wetness = 0f; }   // Domain Reload can be off: statics would keep destroyed objects from the last Play
    const float LAT = 1.29f, LON = 103.85f, TZ = 8f;
    Light sun; Material sky; ParticleSystem rain; Material rainMat; AudioSource rainAudio; int lampState = -1; float winWas = -1f, wetWas = -1f;
    readonly List<Light> lampPool = new List<Light>(); readonly List<(float, Vector3)> near = new List<(float, Vector3)>(); static readonly System.Comparison<(float, Vector3)> byDist = (a, b) => a.Item1.CompareTo(b.Item1);
    float lampTimer, rainTarget, rainTimer = 120f, flashT;
    Material asphalt, walk; bool ownSky, rainMatSet;
    public static float Cloud = 0.42f;   // share of the sky under cloud
    static readonly int idSun = Shader.PropertyToID("_FRSunDir"), idMoon = Shader.PropertyToID("_FRMoonDir"), idCloud = Shader.PropertyToID("_FRCloud"), idRain = Shader.PropertyToID("_FRRain"), idWet = Shader.PropertyToID("_FRWet"), idNight = Shader.PropertyToID("_FRNight"), idWin = Shader.PropertyToID("_FRWin"), idEmission = Shader.PropertyToID("_EmissionColor"), idBase = Shader.PropertyToID("_BaseColor"), idSmooth = Shader.PropertyToID("_Smoothness");

    public static DayNight Create(Transform parent)
    {
        var go = new GameObject("DayNight"); go.transform.SetParent(parent, false);
        var d = go.AddComponent<DayNight>(); I = d;
        DayOfYear = System.DateTime.Now.DayOfYear;
        d.sun = RenderSettings.sun;
        if (d.sun == null) foreach (var l in FindObjectsByType<Light>()) if (l.type == LightType.Directional) { d.sun = l; break; }
        if (d.sun == null) { d.sun = new GameObject("Sun").AddComponent<Light>(); d.sun.type = LightType.Directional; }
        d.sun.shadows = LightShadows.Soft; d.sun.shadowStrength = 0.9f;
        RenderSettings.sun = d.sun;
        var fs = Shader.Find("FreeRoam/Sky"); var sh = Shader.Find("Skybox/Procedural");
        if (fs != null && fs.isSupported) { d.sky = new Material(fs); CityArt.Bind(d.sky); d.ownSky = true; RenderSettings.skybox = d.sky; }
        else if (sh != null) { d.sky = new Material(sh); RenderSettings.skybox = d.sky; d.sky.SetFloat("_SunSize", 0.035f); d.sky.SetFloat("_SunSizeConvergence", 6f); }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
        for (int i = 0; i < 14; i++)
        {
            var l = new GameObject("lamp_light").AddComponent<Light>(); l.transform.SetParent(go.transform, false);
            l.type = LightType.Spot; l.spotAngle = 125f; l.innerSpotAngle = 60f; l.range = 22f; l.intensity = 0f;
            l.color = Mathf.CorrelatedColorTemperatureToRGB(4500f).gamma;   // the function returns linear light, Light.color is sRGB: unconverted, the lamps shone deep orange
            l.shadows = LightShadows.None; l.transform.rotation = Quaternion.Euler(90, 0, 0); l.enabled = false;
            d.lampPool.Add(l);
        }
        d.MakeRain();
        return d;
    }

    void MakeRain()
    {
        var go = new GameObject("rain"); go.transform.SetParent(transform, false);
        go.layer = 1;   // TransparentFX: left out of the reflection probe
        rain = go.AddComponent<ParticleSystem>(); rainMatSet = false;
        var main = rain.main; main.loop = true; main.startLifetime = 1.2f; main.startSpeed = 0f; main.startSize3D = true;
        main.startSizeX = 0.0045f; main.startSizeY = 0.4f; main.startSizeZ = 0.0045f; main.maxParticles = 6000; main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new Color(0.75f, 0.8f, 0.85f, 0.35f); main.gravityModifier = 0f;
        // raindrops of 2 mm fall at their terminal speed, about 6.5 m/s (Gunn & Kinzer, 1949)
        var vel = rain.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0.8f); vel.y = new ParticleSystem.MinMaxCurve(-6.5f); vel.z = new ParticleSystem.MinMaxCurve(0.3f);
        var shape = rain.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(40f, 1f, 40f); shape.position = new Vector3(0, 8f, 0);
        var em = rain.emission; em.rateOverTime = 0f;
        var r = rain.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1f; r.maxParticleSize = 0.12f;
        r.sharedMaterial = rainMat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default"));
        r.sharedMaterial.SetColor("_BaseColor", new Color(0.8f, 0.85f, 0.9f, 0.35f));
        r.sharedMaterial.SetFloat("_Surface", 1f); r.sharedMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); r.sharedMaterial.renderQueue = 3000;
        r.sharedMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); r.sharedMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); r.sharedMaterial.SetInt("_ZWrite", 0);
        rainAudio = go.AddComponent<AudioSource>(); rainAudio.clip = Synth.Noise("rain", 4f, 0.25f, 3000f); rainAudio.loop = true; rainAudio.volume = 0f; rainAudio.spatialBlend = 0f; rainAudio.Play();
    }

    // Solar position: NOAA approximations (declination, equation of time, hour angle). Returns elevation and azimuth (from north, clockwise) in degrees.
    public static void SolarPosition(float hours, int doy, out float elev, out float azim)
    {
        float g = 2f * Mathf.PI / 365f * (doy - 1 + (hours - 12f) / 24f);
        float eqt = 229.18f * (0.000075f + 0.001868f * Mathf.Cos(g) - 0.032077f * Mathf.Sin(g) - 0.014615f * Mathf.Cos(2 * g) - 0.040849f * Mathf.Sin(2 * g));
        float decl = 0.006918f - 0.399912f * Mathf.Cos(g) + 0.070257f * Mathf.Sin(g) - 0.006758f * Mathf.Cos(2 * g) + 0.000907f * Mathf.Sin(2 * g) - 0.002697f * Mathf.Cos(3 * g) + 0.00148f * Mathf.Sin(3 * g);
        float tst = hours * 60f + eqt + 4f * LON - 60f * TZ;   // true solar time, minutes
        float ha = (tst / 4f - 180f) * Mathf.Deg2Rad;
        float lat = LAT * Mathf.Deg2Rad;
        float cosZ = Mathf.Sin(lat) * Mathf.Sin(decl) + Mathf.Cos(lat) * Mathf.Cos(decl) * Mathf.Cos(ha);
        float zen = Mathf.Acos(Mathf.Clamp(cosZ, -1f, 1f));
        elev = 90f - zen * Mathf.Rad2Deg;
        float az = Mathf.Atan2(Mathf.Sin(ha), Mathf.Cos(ha) * Mathf.Sin(lat) - Mathf.Tan(decl) * Mathf.Cos(lat)) * Mathf.Rad2Deg + 180f;
        azim = Mathf.Repeat(az, 360f);
    }

    void Update()
    {
        using var span = Hitch.Span("sky");
        float dt = Time.deltaTime;
        Hours = Mathf.Repeat(Hours + dt * TimeScale / 3600f, 24f);
        SolarPosition(Hours, DayOfYear, out float el, out float az);
        SunElevation = el;
        // the world's +z is north, +x is east
        Vector3 toSun = Quaternion.Euler(-el, az, 0f) * Vector3.forward;
        Vector3 toMoon = Quaternion.Euler(-Mathf.Max(25f, -el), az + 180f, 0f) * Vector3.forward;
        bool day = el > -4f;
        float dayK = Mathf.Clamp01((el + 4f) / 12f);   // twilight blend from -4 to +8 degrees
        Night01 = 1f - dayK;
        Cloud = Mathf.Lerp(0.34f + 0.16f * Mathf.Sin(Hours * 0.9f + DayOfYear), 1f, Rain01);
        // sunlight is what the air lets through at this height (it reddens near the horizon); drifting cloud dims it a little
        Color tr = CityArt.SunTransmittance(Mathf.Max(toSun.y, 0f)); float peak = Mathf.Max(tr.r, 1e-3f), overcast = Mathf.Lerp(1f, 0.12f, Rain01);
        sun.transform.rotation = Quaternion.LookRotation(day ? -toSun : -toMoon);
        sun.color = day ? new Color(1f, tr.g / peak, tr.b / peak).gamma : new Color(0.62f, 0.72f, 0.95f);
        sun.intensity = day ? 2.75f * peak * Mathf.Clamp01((el + 1f) / 3f) * overcast : 0.05f * overcast;
        sun.shadowStrength = Mathf.Lerp(1f, 0.55f, Rain01); sun.shadows = sun.intensity * sun.shadowStrength > 0.01f ? LightShadows.Soft : LightShadows.None;   // (the moon behind rain clouds gives 0.006: a shadow map for that was drawn for nothing)

        // ambient light: the mean of the sky dome, whitened by the clouds in it, plus sunlight bounced off the ground; at night the glow of the city
        Vector3 sf = new Vector3(toSun.x, 0f, toSun.z).normalized, sr = new Vector3(sf.z, 0f, -sf.x);
        Color zen = CityArt.Sky(Vector3.up, toSun), side = (CityArt.Sky((sr + Vector3.up * 0.55f).normalized, toSun) + CityArt.Sky((-sf + Vector3.up * 0.45f).normalized, toSun)) * 0.5f, low = (CityArt.Sky((sr + Vector3.up * 0.10f).normalized, toSun) + CityArt.Sky((-sf + Vector3.up * 0.10f).normalized, toSun)) * 0.5f;
        Color White(Color c, float k) { float l = c.r * 0.3f + c.g * 0.55f + c.b * 0.15f; return Color.Lerp(c, new Color(l * 1.06f, l, l * 0.95f), k); }
        float cw = Mathf.Lerp(0.42f, 0.92f, Mathf.InverseLerp(0.2f, 1f, Cloud)), dim = Mathf.Lerp(1f, 0.62f, Rain01);
        Color glow = new Color(0.030f, 0.026f, 0.024f) * Night01, bounce = new Color(1f, tr.g / peak, tr.b / peak) * (day ? sun.intensity * Mathf.Clamp01(toSun.y) * 0.13f : 0f);
        RenderSettings.ambientSkyColor = White(Color.Lerp(zen, side, 0.45f), cw) * dim + glow + new Color(0.006f, 0.008f, 0.014f) * Night01;
        RenderSettings.ambientEquatorColor = White(Color.Lerp(side, low, 0.5f), cw) * 0.80f * dim + glow * 1.2f + bounce * 0.6f;
        RenderSettings.ambientGroundColor = White(side, 0.8f) * 0.24f * dim + glow * 0.8f + bounce;
        RenderSettings.fogColor = White(low, Mathf.Lerp(0.25f, 0.9f, Rain01)) * Mathf.Lerp(0.95f, 0.62f, Rain01) + new Color(0.034f, 0.026f, 0.019f) * Night01;
        RenderSettings.fogDensity = Mathf.Lerp(0.0013f, 0.0042f, Rain01);   // tropical haze, thicker in rain
        Shader.SetGlobalVector(idSun, toSun); Shader.SetGlobalVector(idMoon, toMoon); Shader.SetGlobalFloat(idCloud, Cloud); Shader.SetGlobalFloat(idRain, Rain01); Shader.SetGlobalFloat(idWet, Wetness); Shader.SetGlobalFloat(idNight, Night01);
        if (this.sky && !ownSky)
        {
            this.sky.SetFloat("_AtmosphereThickness", 1f + Rain01 * 0.6f); this.sky.SetFloat("_Exposure", Mathf.Lerp(0.12f, 1.25f, dayK) * Mathf.Lerp(1f, 0.6f, Rain01)); this.sky.SetColor("_GroundColor", RenderSettings.ambientGroundColor);
        }

        // street lamps: on below about +2 degrees (a photocell switches at roughly 35 lux), windows light up toward evening
        bool lampsOn = el < 2f || Rain01 > 0.8f;
        if (lampState != (lampsOn ? 1 : 0) && City.LampMat) { lampState = lampsOn ? 1 : 0; City.LampMat.SetColor(idEmission, lampsOn ? Mathf.CorrelatedColorTemperatureToRGB(4000f) * 4f : Color.black); }
        float win = Mathf.Clamp01((6f - el) / 10f);
        Shader.SetGlobalFloat(idWin, win * 1.6f);
        if (Mathf.Abs(win - winWas) > 0.002f || (win != winWas && (win == 0f || win == 1f))) { winWas = win; foreach (var m in City.WindowMats) m.SetColor(idEmission, Color.white * (win * 1.6f)); }
        City.UpdateSignals();
        lampTimer -= dt;
        if (lampTimer <= 0f) { lampTimer = 0.4f; PlaceLampLights(lampsOn); }

        Weather(dt);
        // the air: hotter in the afternoon, cooler before dawn and in rain (ballistics and barrel cooling read it)
        Atmosphere.AirTempC = 27.5f + 4.5f * Mathf.Sin((Hours - 9f) / 24f * Mathf.PI * 2f) - Rain01 * 3f;
    }

    void PlaceLampLights(bool on)
    {
        var cam = GameKit.Cam; if (cam == null) return;
        Vector3 c = cam.transform.position;
        // the nearest lamp heads get real lights; the rest only glow
        near.Clear();
        foreach (var p in City.Lamps) { float d = (p - c).sqrMagnitude; if (d < 120f * 120f) near.Add((d, p)); }
        near.Sort(byDist);
        for (int i = 0; i < lampPool.Count; i++)
        {
            var l = lampPool[i];
            bool use = on && i < near.Count;
            l.enabled = use;
            if (use) { l.transform.position = near[i].Item2; l.intensity = 20f; }
        }
    }

    void Weather(float dt)
    {
        rainTimer -= dt * TimeScale / 60f;   // in game minutes
        if (rainTimer <= 0f)
        {
            bool showers = rainTarget <= 0.01f && Random.value < 0.35f;   // Singapore: rain on about 4 days in 10, mostly short heavy showers
            rainTarget = showers ? Random.Range(0.5f, 1f) : 0f;
            rainTimer = showers ? Random.Range(20f, 70f) : Random.Range(60f, 240f);
        }
        Rain01 = Mathf.MoveTowards(Rain01, rainTarget, dt * 0.05f);
        Wetness = Mathf.MoveTowards(Wetness, Rain01 > 0.1f ? 1f : 0f, dt * (Rain01 > 0.1f ? 0.03f : 0.004f * (1f + Mathf.Max(0f, SunElevation) / 20f)));
        var cam = GameKit.Cam;
        if (cam) rain.transform.position = cam.transform.position + cam.transform.forward * 8f;
        var em = rain.emission; em.rateOverTime = Rain01 * 5000f;
        rainAudio.volume = Rain01 * 0.5f;
        if (Rain01 > 0.01f || !rainMatSet) { float g = Mathf.Lerp(0.62f, 0.10f, Night01); rainMatSet = true; rainMat.SetColor(idBase, new Color(g, g * 1.04f, g * 1.10f, 0.30f)); }   // unlit streaks: they carry the light of the sky
        if (asphalt == null) { asphalt = GameKit.Mat(Color.white, key: "asphalt"); walk = GameKit.Mat(Color.white, key: "walk"); }
        // (these two are only the stand-ins used when the photographed materials are missing; the real ground reads _FRWet)
        if (Mathf.Abs(Wetness - wetWas) > 0.002f || (Wetness != wetWas && (Wetness == 0f || Wetness == 1f)))
        {
            wetWas = Wetness;
            asphalt.SetFloat(idSmooth, Mathf.Lerp(0.18f, 0.82f, Wetness));
            asphalt.SetColor(idBase, Color.Lerp(Color.white, new Color(0.6f, 0.6f, 0.62f), Wetness));
            walk.SetFloat(idSmooth, Mathf.Lerp(0.12f, 0.6f, Wetness));
            walk.SetColor(idBase, Color.Lerp(Color.white, new Color(0.7f, 0.7f, 0.7f), Wetness));
        }
        // lightning in heavy rain: a flash, then thunder after the light's head start (sound covers ~343 m per second)
        if (Rain01 > 0.75f && Random.value < dt * 0.03f) { flashT = 0.15f; float dist = Random.Range(500f, 4000f); Synth.Play2D(Synth.Thunder(), Mathf.Clamp01(1500f / dist), dist / Atmosphere.SpeedOfSound); }
        if (flashT > 0f) { flashT -= dt; RenderSettings.ambientSkyColor += Color.white * 2f * flashT / 0.15f; }
    }

    public static string Clock => $"{(int)Hours:00}:{(int)((Hours % 1f) * 60f):00}";
}
