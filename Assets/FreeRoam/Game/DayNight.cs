using System.Collections.Generic;
using UnityEngine;

// Sun from real solar geometry for Singapore (1.29 N, 103.85 E, UTC+8) on today's date; one game day passes in 48 real minutes (30x).
// Light colour follows the sun's colour temperature, street lamps switch on at dusk like a photocell, windows light up at night.
// What the sky does is decided in Life/Weather.cs; here it is turned into light, haze and wet ground.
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
    Light sun; Material sky; int lampState = -1; float winWas = -1f, wetWas = -1f;
    readonly List<Light> lampPool = new List<Light>(); readonly List<(float, Vector3)> near = new List<(float, Vector3)>(); static readonly System.Comparison<(float, Vector3)> byDist = (a, b) => a.Item1.CompareTo(b.Item1);
    float lampTimer;
    Material asphalt, walk; bool ownSky;
    public static float Cloud = 0.42f;   // share of the sky under cloud
    static readonly int idSun = Shader.PropertyToID("_FRSunDir"), idMoon = Shader.PropertyToID("_FRMoonDir"), idCloud = Shader.PropertyToID("_FRCloud"), idRain = Shader.PropertyToID("_FRRain"), idWet = Shader.PropertyToID("_FRWet"), idGloom = Shader.PropertyToID("_FRGloom"), idFlash = Shader.PropertyToID("_FRFlash"), idHaze = Shader.PropertyToID("_FRHaze"), idNight = Shader.PropertyToID("_FRNight"), idWin = Shader.PropertyToID("_FRWin"), idEmission = Shader.PropertyToID("_EmissionColor"), idBase = Shader.PropertyToID("_BaseColor"), idSmooth = Shader.PropertyToID("_Smoothness");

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
        RainFall.Init(go.transform); Weather.Init();
        return d;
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
        if (!Creative.Frozen) Hours = Mathf.Repeat(Hours + dt * TimeScale / 3600f, 24f);
        SolarPosition(Hours, DayOfYear, out float el, out float az);
        SunElevation = el; Weather.Tick(dt); RainFall.Tick(dt); float gloom = Mathf.Max(Rain01, Weather.Gloom * 0.86f), haze = Weather.Haze, flash = Weather.Lightning;   // gloom: thunderclouds take the light away before the first drop falls
        // the world's +z is north, +x is east
        Vector3 toSun = Quaternion.Euler(-el, az, 0f) * Vector3.forward;
        Vector3 toMoon = Quaternion.Euler(-Mathf.Max(25f, -el), az + 180f, 0f) * Vector3.forward;
        bool day = el > -4f;
        float dayK = Mathf.Clamp01((el + 4f) / 12f);   // twilight blend from -4 to +8 degrees
        Night01 = 1f - dayK;
        // sunlight is what the air lets through at this height (it reddens near the horizon); drifting cloud dims it a little
        Color tr = CityArt.SunTransmittance(Mathf.Max(toSun.y, 0f)); float peak = Mathf.Max(tr.r, 1e-3f), overcast = Mathf.Lerp(1f, 0.10f, gloom) * (1f - 0.35f * haze) * Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(0.7f, 1f, Cloud) * (1f - gloom));
        sun.transform.rotation = Quaternion.LookRotation(day ? -toSun : -toMoon);
        sun.color = day ? new Color(1f, tr.g / peak, tr.b / peak).gamma : new Color(0.62f, 0.72f, 0.95f);
        sun.intensity = day ? 2.75f * peak * Mathf.Clamp01((el + 1f) / 3f) * overcast : 0.05f * overcast;
        sun.shadowStrength = Mathf.Lerp(1f, 0.55f, gloom); sun.shadows = sun.intensity * sun.shadowStrength > 0.01f ? LightShadows.Soft : LightShadows.None;   // (the moon behind rain clouds gives 0.006: a shadow map for that was drawn for nothing)

        // ambient light: the mean of the sky dome, whitened by the clouds in it, plus sunlight bounced off the ground; at night the glow of the city
        Vector3 sf = new Vector3(toSun.x, 0f, toSun.z).normalized, sr = new Vector3(sf.z, 0f, -sf.x);
        Color zen = CityArt.Sky(Vector3.up, toSun), side = (CityArt.Sky((sr + Vector3.up * 0.55f).normalized, toSun) + CityArt.Sky((-sf + Vector3.up * 0.45f).normalized, toSun)) * 0.5f, low = (CityArt.Sky((sr + Vector3.up * 0.10f).normalized, toSun) + CityArt.Sky((-sf + Vector3.up * 0.10f).normalized, toSun)) * 0.5f;
        Color White(Color c, float k) { float l = c.r * 0.3f + c.g * 0.55f + c.b * 0.15f; return Color.Lerp(c, new Color(l * 1.06f, l, l * 0.95f), k); }
        float cw = Mathf.Lerp(0.42f, 0.92f, Mathf.InverseLerp(0.2f, 1f, Cloud)), dim = Mathf.Lerp(1f, 0.55f, gloom);
        Color glow = new Color(0.080f, 0.069f, 0.062f) * Night01, bounce = new Color(1f, tr.g / peak, tr.b / peak) * (day ? sun.intensity * Mathf.Clamp01(toSun.y) * 0.13f : 0f);
        RenderSettings.ambientSkyColor = White(Color.Lerp(zen, side, 0.45f), cw) * dim + glow + new Color(0.016f, 0.018f, 0.026f) * Night01;
        RenderSettings.ambientEquatorColor = White(Color.Lerp(side, low, 0.5f), cw) * 0.80f * dim + glow * 1.2f + bounce * 0.6f;
        RenderSettings.ambientGroundColor = White(side, 0.8f) * 0.24f * dim + glow * 0.8f + bounce;
        RenderSettings.fogColor = Color.Lerp(White(low, Mathf.Lerp(0.25f, 0.9f, gloom)) * Mathf.Lerp(0.95f, 0.58f, gloom), White(low, 0.6f) * new Color(1.02f, 0.97f, 0.86f), haze * 0.8f * (1f - Rain01)) + new Color(0.034f, 0.026f, 0.019f) * Night01 + new Color(0.30f, 0.33f, 0.40f) * flash;
        RenderSettings.fogDensity = Mathf.Max(Mathf.Lerp(0.0013f, 0.0068f, Rain01 * (0.55f + 0.45f * Rain01)), Mathf.Lerp(0.0013f, 0.0036f, haze)) * (Arena.On ? 1.6f : 1f); if (Arena.On) RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.60f, 0.55f, 0.47f) * RenderSettings.fogColor.maxColorComponent, 0.35f);   // the air of the tropics; heavy rain closes the view after a few hundred metres, smoke after somewhat more
        GraphicsTier.Reach(RenderSettings.fogDensity);
        if (flash > 0.01f) { RenderSettings.ambientSkyColor += new Color(1.3f, 1.4f, 1.7f) * flash; RenderSettings.ambientEquatorColor += new Color(0.7f, 0.76f, 0.95f) * flash; }
        Shader.SetGlobalVector(idSun, toSun); Shader.SetGlobalVector(idMoon, toMoon); Shader.SetGlobalFloat(idCloud, Cloud); Shader.SetGlobalFloat(idRain, Rain01); Shader.SetGlobalFloat(idWet, Wetness); Shader.SetGlobalFloat(idNight, Night01); Shader.SetGlobalFloat(idGloom, Weather.Gloom); Shader.SetGlobalFloat(idFlash, flash); Shader.SetGlobalFloat(idHaze, haze);
        if (this.sky && !ownSky)
        {
            this.sky.SetFloat("_AtmosphereThickness", 1f + Rain01 * 0.6f); this.sky.SetFloat("_Exposure", Mathf.Lerp(0.12f, 1.25f, dayK) * Mathf.Lerp(1f, 0.6f, Rain01)); this.sky.SetColor("_GroundColor", RenderSettings.ambientGroundColor);
        }

        // street lamps: on below about +2 degrees (a photocell switches at roughly 35 lux), windows light up toward evening
        bool lampsOn = el < 2f || gloom > 0.84f;
        if (lampState != (lampsOn ? 1 : 0) && City.LampMat) { lampState = lampsOn ? 1 : 0; City.LampMat.SetColor(idEmission, lampsOn ? Mathf.CorrelatedColorTemperatureToRGB(4000f) * 4f : Color.black); }
        float win = Mathf.Clamp01((6f - el) / 10f);
        Shader.SetGlobalFloat(idWin, win * 1.6f);
        if (Mathf.Abs(win - winWas) > 0.002f || (win != winWas && (win == 0f || win == 1f))) { winWas = win; foreach (var m in City.WindowMats) m.SetColor(idEmission, Color.white * (win * 1.6f)); }
        City.UpdateSignals();
        lampTimer -= dt;
        if (lampTimer <= 0f) { lampTimer = 0.4f; PlaceLampLights(lampsOn); }

        Ground();
        // the air: hotter in the afternoon, cooler before dawn and in rain (ballistics and barrel cooling read it)
        Atmosphere.AirTempC = 27.5f + 4.5f * Mathf.Sin((Hours - 9f) / 24f * Mathf.PI * 2f) - Rain01 * 3f - Weather.Gloom * 1.5f;
    }

    void PlaceLampLights(bool on)
    {
        var cam = GameKit.Cam; if (cam == null) return;
        Vector3 c = cam.transform.position;
        // the nearest lamp heads get real lights; the rest only glow
        near.Clear();
        foreach (var p in City.Lamps) { float d = (p - c).sqrMagnitude; if (d < 120f * 120f) near.Add((d, p)); }
        near.Sort(byDist); NightGlow.Tick(near.Count > lampPool.Count ? Mathf.Sqrt(near[lampPool.Count - 1].Item1) + 6f : 60f);
        for (int i = 0; i < lampPool.Count; i++)
        {
            var l = lampPool[i];
            bool use = on && i < near.Count;
            l.enabled = use;
            if (use) { l.transform.position = near[i].Item2; l.intensity = 62f; }
        }
    }

    // the two stand-ins used when the photographed materials are missing; the real ground reads _FRWet
    void Ground()
    {
        if (asphalt == null) { asphalt = GameKit.Mat(Color.white, key: "asphalt"); walk = GameKit.Mat(Color.white, key: "walk"); }
        if (Mathf.Abs(Wetness - wetWas) > 0.002f || (Wetness != wetWas && (Wetness == 0f || Wetness == 1f)))
        {
            wetWas = Wetness;
            asphalt.SetFloat(idSmooth, Mathf.Lerp(0.18f, 0.82f, Wetness));
            asphalt.SetColor(idBase, Color.Lerp(Color.white, new Color(0.6f, 0.6f, 0.62f), Wetness));
            walk.SetFloat(idSmooth, Mathf.Lerp(0.12f, 0.6f, Wetness));
            walk.SetColor(idBase, Color.Lerp(Color.white, new Color(0.7f, 0.7f, 0.7f), Wetness));
        }
    }

    public static string Clock => $"{(int)Hours:00}:{(int)((Hours % 1f) * 60f):00}";
}
