using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

// The weather of a town one degree north of the equator, and what it does to everybody in it.
// Each day has its plan (the same one for the forecast and for the sky): a hot morning, clouds piling up after noon, a thunderstorm on every other afternoon with half an hour of wind and grumbling before the first drops,
// a passing shower at any time, now and then a squall from the strait before sunrise, some days of haze. One hour of the game is two minutes. DayNight draws the light and the drops, this file decides.
public static class Weather
{
    public enum Kind { Sunny, Hazy, Overcast, Shower, Storm }
    public class Spell { public Kind kind; public float from, len, power; public bool squall; public float To => from + len; }   // from: hours since the game's first midnight

    // ---------- what everybody may ask ----------
    public static Kind Now => Rain > 0.62f || Gloom > 0.8f && Rain > 0.3f ? Kind.Storm : Rain > 0.08f ? Kind.Shower : Gloom > 0.3f || DayNight.Cloud > 0.66f ? Kind.Overcast : Haze > 0.4f ? Kind.Hazy : Kind.Sunny;
    public static float Wet => DayNight.Wetness;                      // 0..1 how wet the road is
    public static float Rain => DayNight.Rain01;                      // 0..1
    public static float Gloom { get; private set; }                   // 0..1 how dark the clouds are, half an hour before the rain already
    public static float Haze { get; private set; }                    // 0..1 smoke from over the sea
    public static float Flood { get; private set; }                   // 0..1 how much water stands where the drains cannot take it
    public static Vector3 Wind => Atmosphere.WindVec;                 // m/s
    public static float Grip => Mathf.Lerp(1f, 0.6f, Wet);            // 1 dry .. 0.6 soaked
    public static float Lightning { get; private set; }               // 0..1 the flash of this moment
    public static float Heat { get; private set; }                    // 0..1 the sun of midday on somebody who stands in it
    public static float Pace => 1f - 0.18f * Wet - 0.17f * Rain;      // how fast others drive, compared with a dry day
    public static float Sight => 1f - 0.5f * Mathf.InverseLerp(0.3f, 1f, Rain) - 0.12f * Haze;   // how far one sees, compared with a clear day
    public static float Surge => Rain > 0.55f ? 1.6f : Rain > 0.15f ? 1.3f : 1f;                  // what taxis and riders cost more
    public static float Orders => Rain > 0.55f ? 1.7f : Rain > 0.15f ? 1.35f : 1f;                // how many more order their food instead of fetching it
    public static bool Thunder => Rain > 0.7f && Gloom > 0.7f;
    public static bool LightsOn => Rain > 0.25f || Gloom > 0.62f;     // drivers switch on their lights
    public static string Name => Thunder ? "Thunderstorm" : Rain > 0.62f ? "Heavy rain" : Rain > 0.3f ? "Rain" : Rain > 0.08f ? "Light rain" : Gloom > 0.5f ? "Storm clouds" : Now == Kind.Overcast ? "Cloudy" : Now == Kind.Hazy ? "Hazy" : DayNight.Night01 > 0.6f ? "Clear night" : Heat01 > 0.75f ? "Hot and sunny" : "Sunny";
    public static Ico Icon => Rain > 0.08f ? Ico.Rain : Now == Kind.Overcast || Now == Kind.Hazy ? Ico.Cloud : DayNight.Night01 > 0.6f ? Ico.Moon : Ico.Sun;
    static float Heat01 => Mathf.InverseLerp(29.6f, 32f, Atmosphere.AirTempC) * Mathf.InverseLerp(22f, 48f, DayNight.SunElevation) * (1f - 0.8f * Gloom) * (1f - 0.35f * DayNight.Cloud);
    public static string Tip { get; private set; } = "";              // one short line what it does now, "" if nothing
    public static bool Sheltered { get; private set; }                // the player has a roof over his head
    public static bool Shaded { get; private set; }
    public static float Soak { get; private set; }                    // 0..1 how wet the player is

    // ---------- the plan ----------
    static readonly Dictionary<int, List<Spell>> plans = new Dictionary<int, List<Spell>>(); static int seed = 1; static Kind? forced; static float lastT = -1f, thunderT, strikeT, slowT, tipT, warnT = -99f, noise; static bool warned; static Spell told;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics()
    {
        plans.Clear(); seed = 1; forced = null; lastT = -1f; thunderT = strikeT = slowT = tipT = noise = 0f; warnT = -99f; warned = false; told = null; Gloom = Haze = Flood = Lightning = Heat = Soak = 0f; Tip = ""; Sheltered = Shaded = false; Umbrella = Open = false; bolt = null; flashes = 0; flashT = 0f; ponds.Clear(); pondMat = null; pondMesh = null; pondT = stamWas = 0f; stamWas = -1f; crashes.Clear();
        Atmosphere.WindMs = 1f; hinted = false; riskT = 0f; slipT = 0f;
    }
    public static void Init()
    {
        SaveGame.Add("weather", () => SaveGame.Row(seed, Umbrella ? 1 : 0, Soak), t => { var f = SaveGame.Cells(t); seed = SaveGame.I(f, 0, 1); Umbrella = SaveGame.I(f, 1) == 1; Soak = Mathf.Clamp01(SaveGame.F(f, 2)); Open = false; plans.Clear(); lastT = -1f; });
        if (!Hud.Unattended) seed = Random.Range(1, 100000);
    }
    static List<Spell> Plan(int day)
    {
        if (plans.TryGetValue(day, out var l)) return l; if (plans.Count > 12) plans.Clear(); plans[day] = l = new List<Spell>(); var r = new System.Random(seed * 7919 + day * 104729); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); float d = day * 24f; void Put(Kind k, float from, float len, float power, bool squall = false) => l.Add(new Spell { kind = k, from = d + from, len = len, power = power, squall = squall });
        if (day <= 1) { Put(Kind.Shower, 13.6f, 0.5f, 0.55f); Put(Kind.Storm, 17.2f, 1.1f, 0.95f); return l; }   // the first day shows what there is: a shower after lunch, the storm of the late afternoon
        if (F(0f, 1f) < 0.10f) { Put(Kind.Hazy, 0f, 24f, F(0.6f, 1f)); if (F(0f, 1f) < 0.3f) Put(Kind.Shower, F(14f, 18f), F(0.3f, 0.6f), F(0.3f, 0.5f)); return l; }
        if (F(0f, 1f) < 0.14f) Put(Kind.Storm, F(4.5f, 7.5f), F(0.8f, 1.5f), F(0.85f, 1f), true);
        float q = F(0f, 1f); if (q < 0.50f) Put(Kind.Storm, F(13f, 17.6f), F(0.7f, 1.7f), F(0.8f, 1f)); else if (q < 0.68f) Put(Kind.Overcast, F(9f, 13f), F(3f, 8f), F(0.35f, 0.6f));
        if (F(0f, 1f) < 0.42f) { float at = F(8.5f, 22.5f); if (!l.Exists(s => Mathf.Abs(s.from - d - at) < 2.4f)) Put(Kind.Shower, at, F(0.3f, 0.9f), F(0.3f, 0.62f)); }
        return l;
    }
    // what the sky wants at this hour
    static void Want(float t, out float rain, out float gloom, out float wind, out float haze, out float cloud)
    {
        rain = gloom = haze = 0f; wind = 1.1f + 1.4f * Mathf.PerlinNoise(t * 1.7f, 3.3f); cloud = 0.30f + 0.26f * Mathf.PerlinNoise(t * 0.45f, 7.1f + seed % 97); float hour = Mathf.Repeat(t, 24f); if (hour > 11f && hour < 17f) cloud += 0.10f;
        int day = Mathf.FloorToInt(t / 24f); for (int k = day - 1; k <= day + 1; k++) foreach (var s in Plan(k))
        {
            float a = t - s.from, e = t - s.To; switch (s.kind)
            {
                case Kind.Hazy: if (a > 0f && e < 0f) { haze = Mathf.Max(haze, s.power * Mathf.Clamp01(Mathf.Min(a, -e) / 2f)); cloud = Mathf.Lerp(cloud, 0.24f, haze); wind = Mathf.Min(wind, 1.2f); } break;
                case Kind.Overcast: { float k1 = Mathf.Clamp01((a + 0.7f) / 0.7f) * Mathf.Clamp01(1f - e / 0.9f); gloom = Mathf.Max(gloom, 0.42f * s.power * k1); cloud = Mathf.Max(cloud, Mathf.Lerp(cloud, 0.92f, k1)); break; }
                case Kind.Shower: { float k1 = Mathf.Clamp01((a + 0.45f) / 0.45f) * Mathf.Clamp01(1f - e / 0.45f); gloom = Mathf.Max(gloom, (0.25f + 0.45f * s.power) * k1); cloud = Mathf.Max(cloud, Mathf.Lerp(cloud, 0.86f, k1)); if (a > 0f && e < 0.12f) rain = Mathf.Max(rain, s.power * Mathf.Clamp01(a / 0.08f) * Mathf.Clamp01(1f - e / 0.12f) * (0.72f + 0.28f * Mathf.PerlinNoise(t * 9f, 1.7f))); wind += 2.2f * k1; break; }
                case Kind.Storm:
                {   // the clouds pile up for an hour; the wind freshens, drops for a moment and comes back as a gust with the first heavy drops; at the end it drizzles on
                    float k1 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((a + 1.0f) / 0.9f)) * Mathf.Clamp01(1f - (e - 0.25f) / 0.9f); gloom = Mathf.Max(gloom, k1); cloud = Mathf.Max(cloud, Mathf.Lerp(cloud, 1f, k1)); float hard = Mathf.Clamp01(a / 0.05f) * Mathf.Clamp01(1f - e / 0.15f), tail = a > 0f && e < 0.5f ? 0.20f * Mathf.Clamp01((0.5f - e) / 0.3f) : 0f; rain = Mathf.Max(rain, Mathf.Max(a > 0f ? s.power * hard * (0.84f + 0.16f * Mathf.PerlinNoise(t * 11f, 5.5f)) : 0f, tail));
                    float gust = a > -0.13f && e < 0f ? Mathf.Clamp01((a + 0.13f) / 0.05f) * Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(a / Mathf.Max(0.3f, s.len))) : a > -0.7f && a < -0.2f ? 0.35f * Mathf.InverseLerp(-0.7f, -0.25f, a) : 0f; wind += (s.squall ? 17f : 10f) * gust; break;
                }
            }
        }
        cloud = Mathf.Clamp01(cloud);
    }
    // for the creative mode and for tests: this weather from now on; null: as planned
    public static void Set(Kind? k) { forced = k; } public static Kind? Forced => forced;
    static void Order(Kind k, out float rain, out float gloom, out float wind, out float haze, out float cloud)
    {
        rain = k == Kind.Storm ? 1f : k == Kind.Shower ? 0.45f : 0f; gloom = k == Kind.Storm ? 1f : k == Kind.Shower ? 0.5f : k == Kind.Overcast ? 0.35f : 0f; wind = k == Kind.Storm ? 11f : k == Kind.Shower ? 4f : 1.6f; haze = k == Kind.Hazy ? 1f : 0f; cloud = k == Kind.Sunny ? 0.32f : k == Kind.Hazy ? 0.24f : k == Kind.Overcast ? 0.95f : 1f;
    }

    // ---------- every frame, called by DayNight before it sets the light ----------
    public static void Tick(float dt)
    {
        if (Arena.On) { DayNight.Rain01 = Gloom = Haze = Flood = Lightning = 0f; DayNight.Cloud = 0.42f; DayNight.Wetness = Mathf.MoveTowards(DayNight.Wetness, 0f, dt * 0.05f); lastT = -1f; return; }   // a match is played in dry weather
        float t = Days.Now; if (PerfBench.Running || Tune.Rain > 0f) { float w = Tune.Rain; DayNight.Rain01 = Mathf.MoveTowards(DayNight.Rain01, w, dt * 0.1f); DayNight.Cloud = Mathf.Lerp(0.42f, 1f, DayNight.Rain01); Gloom = DayNight.Rain01; Wetting(dt); return; }   // measured is the weather that was ordered
        float rain, gloom, wind, haze, cloud; if (forced.HasValue) Order(forced.Value, out rain, out gloom, out wind, out haze, out cloud); else Want(t, out rain, out gloom, out wind, out haze, out cloud);
        if (lastT < 0f || Mathf.Abs(t - lastT) > 0.3f)
        {   // the clock was turned (a night's sleep, a ride): the sky is what it is at that hour, and the road as wet as the last hours have made it
            if (!forced.HasValue) { float w = 0f, f = 0f; for (float q = t - 4f; q < t; q += 0.1f) { Want(q, out float r1, out _, out _, out _, out _); w = Mathf.Clamp01(r1 > 0.1f ? w + 0.4f : w - 0.07f); f = Mathf.Clamp01(f + (r1 > 0.55f ? 0.14f : -0.07f)); } DayNight.Wetness = w; Flood = f; }
            DayNight.Rain01 = rain; Gloom = gloom; Haze = haze; DayNight.Cloud = cloud; Atmosphere.WindMs = wind;
        }
        lastT = t; DayNight.Rain01 = Mathf.MoveTowards(DayNight.Rain01, rain, dt * 0.10f); Gloom = Mathf.MoveTowards(Gloom, gloom, dt * 0.05f); Haze = Mathf.MoveTowards(Haze, haze, dt * 0.04f); DayNight.Cloud = Mathf.MoveTowards(DayNight.Cloud, cloud, dt * 0.05f);
        noise += dt; float gusty = 1f + (wind > 5f ? 0.45f : 0.25f) * (Mathf.PerlinNoise(noise * 0.45f, 9.1f) * 2f - 1f); Atmosphere.WindMs = Mathf.MoveTowards(Atmosphere.WindMs, wind * gusty, dt * 4f); Wetting(dt); Flash(dt, t); Warn(t);
    }
    static void Wetting(float dt)
    {
        float r = DayNight.Rain01; DayNight.Wetness = Mathf.MoveTowards(DayNight.Wetness, r > 0.06f ? 1f : 0f, dt * (r > 0.06f ? 0.010f + 0.030f * r : 0.0035f * (1f + Mathf.Max(0f, DayNight.SunElevation) / 22f + Atmosphere.WindMs * 0.05f)));   // wet within half a minute, dry again after one to two hours of the game: sooner in the sun
        Flood = Mathf.Clamp01(Flood + dt * (r > 0.55f ? 0.013f * r : -0.0055f));
    }
    // half an hour ahead the weather service sends a warning
    static void Warn(float t)
    {
        if (forced.HasValue || SaveGame.Quiet || !SaveGame.Playing) return; foreach (var s in Plan(Mathf.FloorToInt(t / 24f))) if (s.kind == Kind.Storm && s != told && t > s.from - 0.6f && t < s.from) { told = s; Phone.Mail("Weather service", s.squall ? "A squall line comes in from the strait. Strong wind and heavy rain within the half hour. Stay under a roof while there is lightning." : "Heavy thundery showers expected over the city within the half hour, " + Mathf.RoundToInt(s.len * 60f / 5f) * 5 + " minutes long. Drains may overflow. Stay out of open fields.", null); }
    }

    // ---------- the forecast ----------
    public struct Outlook { public string when, text; public Kind kind; public Ico icon; }
    public static List<Outlook> Forecast(int day)
    {
        var l = new List<Outlook>(); var parts = new[] { ("Night", 0f, 6f), ("Morning", 6f, 12f), ("Afternoon", 12f, 18f), ("Evening", 18f, 24f) }; foreach (var (n, a, b) in parts)
        {
            Kind k = Kind.Sunny; Spell at = null; foreach (var s in Plan(day)) { float f = s.from - day * 24f, e = f + s.len; if (e < a || f >= b) continue; if (s.kind > k) { k = s.kind; at = s; } }
            string text = k switch { Kind.Storm => (at.squall ? "Squall with strong wind, about " : "Thundery showers, about ") + Hour(at.from), Kind.Shower => "Passing shower, about " + Hour(at.from), Kind.Overcast => "Cloudy", Kind.Hazy => "Hazy", _ => a == 0f ? "Fair" : a == 12f ? "Hot, sunny intervals" : "Fair" }; l.Add(new Outlook { when = n, text = text, kind = k, icon = k >= Kind.Shower ? Ico.Rain : k == Kind.Sunny ? a == 0f || a == 18f ? Ico.Moon : Ico.Sun : Ico.Cloud });
        }
        return l;
    }
    static string Hour(float t) => ((int)Mathf.Repeat(Mathf.Round(t), 24f)).ToString("00") + ":00";
    // hours until it rains (0: it does; -1: not within a day), and until it stops
    public static float NextRain { get { if (Rain > 0.08f) return 0f; float t = Days.Now, best = -1f; for (int d = 0; d < 2; d++) foreach (var s in Plan(Mathf.FloorToInt(t / 24f) + d)) if (s.kind >= Kind.Shower && s.from > t && (best < 0f || s.from - t < best)) best = s.from - t; return best <= 24f ? best : -1f; } }
    public static float RainLeft { get { float t = Days.Now, m = 0f; foreach (var s in Plan(Mathf.FloorToInt(t / 24f))) if (s.kind >= Kind.Shower && t > s.from - 0.1f && t < s.To + 0.5f) m = Mathf.Max(m, s.To + (s.kind == Kind.Storm ? 0.4f : 0.1f) - t); return m; } }

    // ---------- lightning ----------
    static float flashT; static int flashes; static LineRenderer[] bolt; static float boltT; static readonly List<(float at, Vector3 p, float power)> crashes = new List<(float, Vector3, float)>();
    static void Flash(float dt, float t)
    {
        float now = Time.time; for (int i = crashes.Count - 1; i >= 0; i--) if (now > crashes[i].at || crashes[i].at > now + 60f) { crashes.RemoveAt(i); }
        // sheet lightning far off, before the rain and all through it; the thunder follows after the light's head start (343 m a second)
        if (thunderT > now + 90f) thunderT = 0f; if (Gloom > 0.55f && now > thunderT && (Rain > 0.55f || Rain < 0.1f && NextStorm(t)))
        { bool far = Rain < 0.1f; thunderT = now + (far ? Random.Range(9f, 20f) : Random.Range(7f, 22f)); float dist = far ? Random.Range(3500f, 7000f) : Random.Range(700f, 4500f); flashT = 0.32f; flashes = Random.Range(1, 4); power = far ? 0.25f : Mathf.Lerp(0.95f, 0.4f, dist / 4500f); Synth.Play2D(Synth.Thunder(), Mathf.Clamp01(far ? 0.22f : 1300f / dist) * (Interiors.Inside != null ? 0.45f : 1f), dist / Atmosphere.SpeedOfSound); }
        if (flashT > 0f) { flashT -= dt; float k = flashT / 0.32f; Lightning = Mathf.Clamp01(power * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(k * Mathf.PI * flashes)))) * Mathf.Clamp01(flashT / 0.06f); } else Lightning = 0f;
        if (strikeT > now + 90f || strikeT == 0f) strikeT = now + Random.Range(14f, 30f); if (Thunder && now > strikeT) { strikeT = now + Random.Range(24f, 55f); Strike(null); }
        if (boltT > 0f) { boltT -= dt; float w = Mathf.Clamp01(boltT / 0.25f) * (0.6f + 0.4f * Mathf.Sin(now * 90f)); foreach (var b in bolt) if (b) { b.enabled = boltT > 0f; b.widthMultiplier = w * boltW; } }
    }
    static float power, boltW = 1f;
    static bool NextStorm(float t) { if (forced.HasValue) return forced == Kind.Storm; foreach (var s in Plan(Mathf.FloorToInt(t / 24f))) if (s.kind == Kind.Storm && t > s.from - 0.75f && t < s.To) return true; return false; }
    // it hits what stands highest round about; somebody alone in an open field is the highest thing there
    public static void Strike(Vector3? target)
    {
        var cam = GameKit.Cam; if (!cam) return; Vector3 me = cam.transform.position, at = default; float top = -1f; if (target.HasValue) at = target.Value; else for (int i = 0; i < 7; i++) { float a = Random.value * 6.283f, d = Random.Range(70f, 320f); Vector3 q = me + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d); if (Physics.Raycast(new Vector3(q.x, 260f, q.z), Vector3.down, out var hit, 300f, 1 << 0, QueryTriggerInteraction.Ignore) && hit.point.y > top) { top = hit.point.y; at = hit.point; } }
        if (top < 0f && !target.HasValue) return; if (bolt == null) { bolt = new LineRenderer[3]; var m = GameKit.Glow(Color.black, new Color(0.72f, 0.80f, 1f) * 9f); for (int i = 0; i < 3; i++) { var l = new GameObject("lightning").AddComponent<LineRenderer>(); l.transform.SetParent(Game.Root, false); l.sharedMaterial = m; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false; l.numCornerVertices = 0; bolt[i] = l; } }
        float dist = Vector3.Distance(me, at); Vector3 sky = at + new Vector3(Random.Range(-70f, 70f), 420f, Random.Range(-70f, 70f)); boltW = Mathf.Clamp(dist * 0.006f, 0.12f, 1.8f); var pts = Jag(sky, at, 26, 15f); Lay(bolt[0], pts, 1f); for (int i = 1; i < 3; i++) { int from = Random.Range(6, 17); Vector3 s = pts[from], e = s + new Vector3(Random.Range(-90f, 90f), -Random.Range(60f, 130f), Random.Range(-90f, 90f)); Lay(bolt[i], Jag(s, e, 10, 9f), 0.45f); } boltT = 0.30f; flashT = 0.32f; flashes = 2; power = 1f; strikes++;
        Synth.Play2D(Synth.Thunder(), Mathf.Clamp01(260f / Mathf.Max(60f, dist)) * (Interiors.Inside != null ? 0.5f : 1f), dist / Atmosphere.SpeedOfSound); if (dist < 220f) { Synth.At(Synth.Explosion(), at, 0.8f, 1.5f, 25f, 700f); Effects.Sparks(at, Vector3.up, false); for (int i = 0; i < 4; i++) Effects.Smoke(at + Random.insideUnitSphere * 0.6f, Vector3.up, 1.2f, new Color(0.45f, 0.45f, 0.47f, 0.6f)); }
        if (dist < 60f) Peds.Panic(at, 32f, 7f);
    }
    public static int strikes;
    static Vector3[] Jag(Vector3 a, Vector3 b, int n, float wild) { var p = new Vector3[n + 1]; Vector3 off = Vector3.zero; for (int i = 0; i <= n; i++) { float t = i / (float)n; off = off * 0.75f + new Vector3(Random.Range(-1f, 1f), Random.Range(-0.3f, 0.3f), Random.Range(-1f, 1f)) * wild; p[i] = Vector3.Lerp(a, b, t) + off * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 0.98f + 0.02f)); } p[n] = b; return p; }
    static void Lay(LineRenderer l, Vector3[] p, float w) { l.positionCount = p.Length; l.SetPositions(p); l.startWidth = w; l.endWidth = w * 0.35f; l.enabled = true; }

    // ---------- water on the road ----------
    // Some stretches of road lie a little low. After ten minutes of heavy rain water stands there: a dark sheet along the kerb.
    static readonly List<(Transform t, int key)> ponds = new List<(Transform, int)>(); static Material pondMat; static Mesh pondMesh; static float pondT;
    static int Low(bool alongX, int road, int cell, bool side) { unchecked { uint h = (uint)(road * 73856093 ^ cell * 19349663 ^ (alongX ? 83492791 : 0) ^ (side ? 2971215 : 0)); h = (h ^ (h >> 13)) * 1274126177u; return (int)((h ^ (h >> 16)) & 0x7fffffff); } }
    // the middle of the pond in this stretch, and its half length; false: it is not a low one
    static bool PondOf(bool alongX, int road, int cell, bool side, out Vector3 mid, out float half) { int h = Low(alongX, road, cell, side); mid = default; half = 0f; if (h % 7 != 0 || cell < 0 || cell >= City.N || road < 0 || road > City.N) return false; half = 4f + h / 7 % 5; float along = City.BlockMin(cell) + 14f + h / 91 % 21, across = City.Road(road) + (side ? 1f : -1f) * (City.ROAD * 0.5f - 2.0f); mid = alongX ? new Vector3(along, 0f, across) : new Vector3(across, 0f, along); return true; }
    // how deep one stands in water here: 0 dry .. 1 to the hubs
    public static float PondAt(Vector3 p)
    {
        if (Flood < 0.15f || p.y > 1.2f) return 0f; float best = 0f; for (int ax = 0; ax < 2; ax++) { bool x = ax == 0; float across = x ? p.z : p.x, along = x ? p.x : p.z; int road = City.NearestRoad(across); float off = across - City.Road(road); if (Mathf.Abs(off) > City.ROAD * 0.5f + 0.1f) continue; int cell = Mathf.FloorToInt((along + City.HALF) / City.P); if (!PondOf(x, road, cell, off > 0f, out var m, out float half)) continue; float k = Mathf.Pow((x ? p.x - m.x : p.z - m.z) / (half * Mathf.Lerp(0.6f, 1.15f, Flood)), 2f) + Mathf.Pow((x ? p.z - m.z : p.x - m.x) / (2.2f * Mathf.Lerp(0.6f, 1f, Flood)), 2f); if (k < 1f) best = Mathf.Max(best, Mathf.Clamp01((1f - k) * 2f) * Mathf.InverseLerp(0.15f, 0.7f, Flood)); }
        return best;
    }
    public static float GripAt(Vector3 p) { float g = Grip, w = PondAt(p); return w > 0f ? Mathf.Lerp(g, 0.42f, w) : g; }
    // others drive with care: slower in the rain, at a walk through standing water
    public static float PaceAt(Vector3 p) => Pace * (Flood > 0.3f && PondAt(p) > 0.15f ? 0.45f : 1f);
    static void Ponds(Vector3 me)
    {
        if (Time.time < pondT && pondT < Time.time + 5f) return; pondT = Time.time + 0.6f; if (Flood < 0.12f) { foreach (var q in ponds) if (q.t && q.t.gameObject.activeSelf) q.t.gameObject.SetActive(false); return; }
        if (!pondMesh)
        {   // an uneven sheet, thin towards the rim
            var m = new GameKit.MB(); const int N = 22; Vector3 P(int i, float r) { float a = i % N * Mathf.PI * 2f / N, w = 1f + 0.10f * Mathf.Sin(a * 3f + 1f) + 0.07f * Mathf.Sin(a * 5f + 2.2f); return new Vector3(Mathf.Cos(a) * r * w, 0f, Mathf.Sin(a) * r * w); } for (int i = 0; i < N; i++) { int k = m.v.Count; m.v.Add(Vector3.zero); m.v.Add(P(i, 1f)); m.v.Add(P(i + 1, 1f)); for (int j = 0; j < 3; j++) { m.n.Add(Vector3.up); m.uv.Add(Vector2.zero); } m.t.Add(k); m.t.Add(k + 2); m.t.Add(k + 1); } pondMesh = m.ToMesh("standing water"); pondMat = GameKit.Transparent(new Color(0.075f, 0.085f, 0.09f, 0.62f), 0.96f); pondMat.name = "standing water"; pondMat.renderQueue = 2990;
        }
        int used = 0; for (int ax = 0; ax < 2; ax++) for (int dr = -1; dr <= 1; dr++) for (int dc = -2; dc <= 2; dc++) for (int s = 0; s < 2; s++)
        {
            bool x = ax == 0; int road = City.NearestRoad(x ? me.z : me.x) + dr, cell = Mathf.FloorToInt(((x ? me.x : me.z) + City.HALF) / City.P) + dc; if (used >= 10 || !PondOf(x, road, cell, s == 1, out var mid, out float half)) continue;
            while (ponds.Count <= used) { var g = GameKit.Render(Game.Root, "standing water", pondMesh, pondMat, false); ponds.Add((g.transform, 0)); } var t = ponds[used].t; used++; if (!t) continue; float f = Mathf.InverseLerp(0.12f, 0.8f, Flood); t.gameObject.SetActive(true); t.position = mid + Vector3.up * (0.012f + 0.010f * f); float L = half * Mathf.Lerp(0.35f, 1.15f, f), W = 2.2f * Mathf.Lerp(0.4f, 1f, f); t.localScale = x ? new Vector3(L, 1f, W) : new Vector3(W, 1f, L);
        }
        for (int i = used; i < ponds.Count; i++) if (ponds[i].t && ponds[i].t.gameObject.activeSelf) ponds[i].t.gameObject.SetActive(false);
    }

    // ---------- the player in it ----------
    public static bool Umbrella;                                      // he owns one
    public static bool Open;                                          // he wants it up (key U)
    public const int UMBRELLA = 990, PONCHO = 26;                     // the umbrella in cents, the raincoat in dollars
    public static bool Coat { get { var p = Player.I; return p && Gear.Outfits[Mathf.Clamp(p.gear.outfit, 0, Gear.Outfits.Length - 1)].name == "Raincoat"; } }
    public static bool BagSafe { get { var p = Player.I; return p && p.gear.bag == "thermal"; } }   // the insulated delivery bag keeps food hot, ice cold and both dry
    public static bool Under(Vector3 head) => Physics.Raycast(head + Vector3.up * 0.3f, Vector3.up, 90f, 1 << 0, QueryTriggerInteraction.Ignore);
    // what he holds when his job leaves him a hand (Jobs.Tick asks)
    public static Human.Thing Hand(Player p) => Open && Umbrella && !p.car && Rides.In == null && Interiors.Inside == null && (Rain > 0.05f && !Sheltered || Heat01 > 0.4f && !Sheltered) ? Human.Thing.Umbrella : Human.Thing.None;
    static float riskT, stamWas = -1f, slipT; static bool hinted; public static float DbgSoak { set => Soak = value; }

    public static void Tick(Player p, float dt)
    {
        if (!p || dt <= 0f || p.body.Dead) { stamWas = -1f; return; } Vector3 at = p.Where; Ponds(at); var kb = Keyboard.current; bool foot = !p.car && Rides.In == null, inside = Interiors.Inside != null;
        if (kb != null && kb.uKey.wasPressedThisFrame && foot && !Hud.MenuOpen && !Hud.Talking) { if (!Umbrella) Hud.Toast("You have no umbrella. Convenience stores sell them", Hud.Note.Info); else { Open = !Open; Trade.Cloth(0.5f); Hud.Toast(Open ? Rain > 0.05f || Heat01 > 0.4f ? "Umbrella up" : "You will put it up when it rains" : "Umbrella folded", Hud.Note.Info); } }
        if (Time.time > slowT || slowT > Time.time + 2f)
        {
            slowT = Time.time + 0.2f; Sheltered = inside || Rides.In != null || p.car && !Bike(p) || Under(p.body.HeadPos); Vector3 sun = RenderSettings.sun ? -RenderSettings.sun.transform.forward : Vector3.up; Shaded = Sheltered || DayNight.SunElevation < 5f || Physics.Raycast(p.body.HeadPos + sun * 0.4f, sun, 160f, 1 << 0, QueryTriggerInteraction.Ignore) || p.body.Holding == Human.Thing.Umbrella;
            Heat = Shaded || p.car && !Bike(p) ? 0f : Heat01;
        }
        bool dry = Sheltered || p.body.Holding == Human.Thing.Umbrella && Atmosphere.WindMs < 12f, coat = Coat; float into = dry ? 0f : Rain * (coat ? 0.10f : 1f); if (Creative.On) into = 0f;
        Soak = Mathf.Clamp01(Soak + dt * (into > 0.04f ? into / 28f : -(inside ? 1f / 70f : 1f / 160f) * (1f + 2f * Heat))); if (coat && into > 0f) Soak = Mathf.Min(Soak, 0.25f);
        // a gust takes the umbrella
        if (Open && p.body.Holding == Human.Thing.Umbrella && Atmosphere.WindMs > 13.5f && Random.value < dt * 0.35f) { Open = false; Trade.Cloth(0.8f); Hud.Toast("The gust has turned your umbrella inside out. Wait for it to pass", Hud.Note.Bad); }
        // wet clothes and heat cost breath: the bar comes back more slowly, sprinting in the sun empties it sooner; heat makes hungry (and thirsty)
        if (stamWas >= 0f && !Boost.On && !Creative.On) { float d = p.Stamina - stamWas; if (d > 0f && d < 0.2f) p.Stamina = Mathf.Clamp01(p.Stamina - d * (0.45f * Soak + 0.25f * Heat)); else if (d < 0f && d > -0.2f) p.Stamina = Mathf.Clamp01(p.Stamina + d * 0.25f * Heat); if (Heat > 0f) p.gear.hunger = Mathf.Clamp01(p.gear.hunger - dt / 2400f * 0.35f * Heat); } stamWas = p.Stamina;
        // water on the road: it brakes, and it splashes
        if (p.car && p.car.rb && Flood > 0.15f) { float w = PondAt(at), v = p.car.rb.linearVelocity.magnitude; if (w > 0.1f && v > 2f) { p.car.rb.AddForce(-p.car.rb.linearVelocity * p.car.rb.mass * 0.28f * w * dt, ForceMode.Impulse); RainFall.Spray(p.car, w * Mathf.InverseLerp(2f, 14f, v)); if (Time.time > slipT || slipT > Time.time + 3f) { slipT = Time.time + 0.5f; Synth.Play(Sounds.splash, at, Mathf.InverseLerp(2f, 16f, v) * 0.9f, 0.6f, 4f, 90f); } } }
        // alone in the open while it thunders
        bool bare = foot && !Sheltered && Exposed(at); if (Thunder && bare && !Creative.On) { riskT += dt; if (riskT > 9f && Time.time - warnT > 40f) { warnT = Time.time; Hud.Toast("Lightning is close, and you are the tallest thing here. Get under a roof", Hud.Note.Bad); } if (riskT > 24f && Random.value < dt / 45f) { riskT = 4f; Hit(p); } } else riskT = Mathf.Max(0f, riskT - dt * 2f);
        if (Rain > 0.2f && !Sheltered && foot && Umbrella && !Open && !hinted) { hinted = true; Hud.Hint("umbrella", "U", "Put up your umbrella"); }
        if (Time.time > tipT || tipT > Time.time + 3f) { tipT = Time.time + 0.4f; Tip = Say(p, at, foot, inside); }
    }
    static bool Bike(Player p) => p.car && p.car.S != null && p.car.S.W < 1.05f;   // (whatever has no roof)
    // parks, fields, the beach and the quays: nothing high within fifteen metres
    static bool Exposed(Vector3 at) { var b = City.BlockAt(at.x, at.z); bool open = b == null ? !City.OnRoad(at.x, at.z) : b.kind == City.Kind.Park || b.kind == City.Kind.Yard || b.kind == City.Kind.Plaza; return open; }
    static void Hit(Player p)
    {   // it strikes a few metres off; the current in the ground throws him down
        Vector3 at = p.transform.position + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized * Random.Range(2.5f, 5f); Strike(at + Vector3.up * 0.1f); p.body.Damage(38f, null); if (!p.body.Dead) { p.body.Ragdoll((p.transform.position - at).normalized * 160f + Vector3.up * 60f, p.body.Center); Hud.Toast("Struck by the ground current of a lightning bolt", Hud.Note.Bad); p.StartCoroutine(Rise(p)); }
    }
    static System.Collections.IEnumerator Rise(Player p) { yield return new WaitForSeconds(3.5f); if (p && p.body && p.body.Ragdolled && !p.body.Dead) p.body.Recover(); }
    static string Say(Player p, Vector3 at, bool foot, bool inside)
    {
        if (inside) return ""; bool open = foot && !Sheltered; if (Thunder && open && Exposed(at)) return "Lightning: leave the open field"; if (p.car && Flood > 0.3f && (PondAt(at + p.car.transform.forward * 22f) > 0.1f || PondAt(at) > 0.1f)) return "Water on the road: slow down"; if (Rain > 0.55f && p.car) return "Heavy rain: brake early, you see less"; if (Wet > 0.45f && p.car) return "Wet road: brakes need more room"; if (Rain > 0.08f && open && p.body.Holding != Human.Thing.Umbrella && !Coat) return Umbrella ? "You are getting wet: U puts up the umbrella" : "You are getting wet: your breath comes back slowly";
        if (Rain < 0.08f && Gloom > 0.5f && NextStorm(Days.Now)) return "A storm is coming: look for a roof"; if (Soak > 0.35f && foot) return "Wet through: your breath comes back slowly"; if (Heat > 0.5f) return "Midday heat: walk in the shade, drink something"; if (Haze > 0.6f) return "Haze: you see less far"; return "";
    }

    // ---------- others in it ----------
    // somebody without an umbrella looks for a roof: the hawker centre, the mall, the station, the void deck of the next block (Ped.Think asks)
    static readonly PlaceKind[] roofs = { PlaceKind.Hawker, PlaceKind.Mall, PlaceKind.Station, PlaceKind.Convenience, PlaceKind.Flats };
    public static Place Refuge(Vector3 at) { Place best = null; float bd = 190f * 190f; foreach (var q in Places.All) { if (q.secret || Array.IndexOf(roofs, q.kind) < 0) continue; float d = (q.door - at).sqrMagnitude * (q.kind == PlaceKind.Hawker ? 0.45f : q.kind == PlaceKind.Flats ? 1.6f : 1f); if (d < bd) { bd = d; best = q; } } return best; }
    public static bool Seeks(Person who) => Rain > 0.35f && !(who != null && who.umbrella);
}

// The drops one sees: streaks round the camera that fall to whatever lies under them, a roof, a deck, the road, and nothing at all under a roof; and the little rings where they land.
// The height of the ground is felt for with a few rays a frame and remembered in squares of one metre.
public static class RainFall
{
    const int G = 64; static readonly float[] high = new float[G * G], when = new float[G * G]; static readonly int[] cx = new int[G * G], cz = new int[G * G]; static ParticleSystem drops, rings; static Material dropMat, ringMat; static float due, ringDue; static int rays; static Texture2D ringTex;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { drops = rings = null; dropMat = ringMat = null; due = ringDue = 0f; ringTex = null; for (int i = 0; i < when.Length; i++) when[i] = -99f; }

    static ParticleSystem Make(Transform parent, string name, int most, ParticleSystemRenderMode mode, Material m)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.layer = 1;   // TransparentFX: left out of the reflection
        var s = go.AddComponent<ParticleSystem>(); var main = s.main; main.loop = true; main.maxParticles = most; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startSpeed = 0f; main.gravityModifier = 0f; main.playOnAwake = true; var em = s.emission; em.enabled = false; var sh = s.shape; sh.enabled = false; var r = s.GetComponent<ParticleSystemRenderer>(); r.renderMode = mode; r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return s;
    }
    static Material Clear(Color c, Texture2D t)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default")); m.SetFloat("_Surface", 1f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0); m.SetColor("_BaseColor", c); if (t) m.SetTexture("_BaseMap", t); return m;
    }
    public static void Init(Transform parent)
    {
        dropMat = Clear(new Color(0.8f, 0.85f, 0.9f, 0.35f), null); drops = Make(parent, "rain", 7000, ParticleSystemRenderMode.Stretch, dropMat); var main = drops.main; main.startSize3D = true; var r = drops.GetComponent<ParticleSystemRenderer>(); r.velocityScale = 0.05f; r.lengthScale = 1f; r.maxParticleSize = 0.12f;
        ringTex = GameKit.Tex(32, 32, (x, y) => { float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f; return new Color(1f, 1f, 1f, Mathf.Clamp01(1f - Mathf.Abs(d - 0.78f) / 0.17f) * 0.9f + Mathf.Clamp01(1f - d / 0.22f) * 0.8f); }, false); ringMat = Clear(new Color(0.8f, 0.85f, 0.9f, 0.4f), ringTex); rings = Make(parent, "rain rings", 900, ParticleSystemRenderMode.HorizontalBillboard, ringMat); var size = rings.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.25f, 1f, 1f)); var col = rings.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }); col.color = g;
    }
    // the height of the first thing under the open sky here; NaN: not known yet
    static float Floor(float x, float z)
    {
        int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(z), k = (i & G - 1) * G + (j & G - 1); bool same = cx[k] == i && cz[k] == j && when[k] > 0f && when[k] <= Time.time; if (same && Time.time - when[k] < 12f || rays <= 0) return same ? high[k] : float.NaN; rays--;
        float h = Physics.Raycast(new Vector3(i + 0.5f, 240f, j + 0.5f), Vector3.down, out var hit, 260f, 1 << 0, QueryTriggerInteraction.Ignore) ? hit.point.y : City.BlockAt(x, z) != null ? City.KERB : 0f; cx[k] = i; cz[k] = j; when[k] = Time.time; return high[k] = h;
    }
    public static void Tick(float dt)
    {
        var cam = GameKit.Cam; float rain = DayNight.Rain01; if (!drops || !cam || rain < 0.01f || Interiors.Inside != null && !Lookout(cam.transform.position)) return; rays = 26;
        float g = Mathf.Lerp(0.62f, 0.10f, DayNight.Night01) * (1f + 2f * Weather.Lightning); dropMat.SetColor("_BaseColor", new Color(g, g * 1.04f, g * 1.10f, 0.30f)); ringMat.SetColor("_BaseColor", new Color(g * 1.25f, g * 1.3f, g * 1.36f, 0.42f));   // unlit: they carry the light of the sky
        Vector3 c = cam.transform.position, f = cam.transform.forward; f.y = 0f; Vector3 mid = c + f * 9f, wind = Weather.Wind * 0.75f, vel = Vector3.zero; if (Player.I && Player.I.car) vel = Player.I.car.Velocity * 0.45f; mid += vel; float fall = Mathf.Lerp(5.5f, 8.5f, rain); var e = new ParticleSystem.EmitParams(); var cabin = Rides.In;
        due += Mathf.Min(dt, 0.05f) * rain * 5200f; int n = Mathf.Min(260, (int)due); due -= (int)due; Vector3 v = new Vector3(wind.x, -fall, wind.z); e.velocity = v; e.startSize3D = new Vector3(0.0046f, Mathf.Lerp(0.26f, 0.44f, rain), 0.0046f); e.startColor = new Color32(255, 255, 255, 255);
        for (int i = 0; i < n; i++)
        {
            float x = mid.x + Random.Range(-19f, 19f), z = mid.z + Random.Range(-19f, 19f), y0 = c.y + Random.Range(5f, 9f), h = Floor(x, z); if (float.IsNaN(h)) continue; float life = (y0 - Mathf.Max(h, c.y - 14f)) / fall; if (life < 0.04f) continue; if (cabin) { Vector3 q = cabin.InverseTransformPoint(new Vector3(x, c.y, z)), o = cabin.InverseTransformPoint(c); if (Mathf.Abs(q.x) < 1.75f && Mathf.Abs(q.z - o.z) < 16f) continue; }
            e.position = new Vector3(x - wind.x * life, y0, z - wind.z * life); e.startLifetime = life; drops.Emit(e, 1);
        }
        ringDue += Mathf.Min(dt, 0.05f) * rain * 1700f; n = Mathf.Min(70, (int)ringDue); ringDue -= (int)ringDue; e = new ParticleSystem.EmitParams(); e.startColor = new Color32(255, 255, 255, 255); for (int i = 0; i < n; i++) { float a = Random.value * 6.283f, d = Mathf.Sqrt(Random.value) * 13f, x = c.x + f.x * 5f + Mathf.Cos(a) * d, z = c.z + f.z * 5f + Mathf.Sin(a) * d, h = Floor(x, z); if (float.IsNaN(h) || h > c.y + 0.5f || h < c.y - 9f) continue; e.position = new Vector3(x, h + 0.02f, z); e.startLifetime = Random.Range(0.12f, 0.24f); e.startSize = Random.Range(0.05f, 0.12f); rings.Emit(e, 1); }
    }
    static bool Lookout(Vector3 c) => Interiors.Inside.baseY + 40f < c.y - 400f;   // (indoors nothing falls; outside the windows it is too far to see drops)
    // a hose: a jet from the hand to where it is aimed, and what splashes back
    public static void Jet(Vector3 from, Vector3 to, int n)
    {
        if (!drops) return; var e = new ParticleSystem.EmitParams(); e.startSize3D = new Vector3(0.012f, 0.10f, 0.012f); e.startColor = new Color32(255, 255, 255, 235); Vector3 d = to - from; float life = Mathf.Max(0.05f, d.magnitude / 9f); for (int i = 0; i < n; i++) { e.position = from + d * (0.2f * Random.value) + Random.insideUnitSphere * 0.015f; e.velocity = d / life + Random.insideUnitSphere * 0.6f; e.startLifetime = life * 0.85f; drops.Emit(e, 1); e.position = to - d.normalized * 0.06f; e.velocity = (-d.normalized + Random.insideUnitSphere * 1.1f) * 1.4f; e.startLifetime = 0.16f; drops.Emit(e, 1); }
    }
    // a car goes through standing water: two fans of it from the front wheels
    public static void Spray(Vehicle v, float k)
    {
        if (!drops || k < 0.05f) return; var e = new ParticleSystem.EmitParams(); e.startSize3D = new Vector3(0.022f, 0.10f, 0.022f); e.startColor = new Color32(255, 255, 255, 230); for (int i = 0; i < 6; i++) { float s = i % 2 == 0 ? 1f : -1f; e.position = v.transform.TransformPoint(new Vector3(s * v.S.W * 0.46f, 0.12f, v.S.wheelbase * 0.5f + Random.Range(-0.3f, 0.3f))); e.velocity = v.transform.TransformDirection(new Vector3(s * Random.Range(1.5f, 5f), Random.Range(1f, 3.6f), Random.Range(-2f, 1f)) * (0.5f + k)) + v.Velocity * 0.45f; e.startLifetime = Random.Range(0.18f, 0.45f); drops.Emit(e, 1); }
    }
}
