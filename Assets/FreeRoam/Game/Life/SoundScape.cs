using System.Collections.Generic;
using UnityEngine;

// What one hears all the time without listening: the traffic (as loud as there are cars), cicadas and birds in the parks, crickets and frogs at night, the koel before dawn, rain on the road and on the roof overhead, the sea at the quay,
// the hum of the cooling machines, people talking, a hawker centre, a mall. Each is a loop that swells and fades with the place and the hour; the single calls and clinks between them come from somewhere, never twice from the same spot.
// It also knows where the listener stands (a street between walls, a park, a room), which the shots ask for their echo; it plays the steps, and what the player's own body does.
[DefaultExecutionOrder(200)]
public class SoundScape : MonoBehaviour
{
    static SoundScape I; public static float Canyon { get; private set; }      // 0 open ground .. 1 between buildings
    public static bool Indoors { get; private set; } public static bool Roofed { get; private set; }   // in a building; something overhead (a void deck, a bus shelter, the railway)
    public static float Outside { get; private set; } = 1f;                    // how much of the world outside comes in
    static float duck;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; Canyon = 0f; Indoors = Roofed = false; Outside = 1f; duck = 0f; stepSide = 0; }

    // called once when the game is set up (Game); returns the hum of the city, which is the first of the layers
    public static AudioSource Init(GameObject game)
    {
        var go = new GameObject("Sound of the city"); go.transform.SetParent(game.transform, false); I = go.AddComponent<SoundScape>(); I.Make(); return I.bed.s;
    }

    // ---------- layers ----------
    class Layer
    {
        public Sound sound; public float want, vol, speed = 0.4f; public bool outside, place; public AudioSource s; public AudioLowPassFilter lp; bool on; float set = -1f;   // outside: muffled and faint in a room; place: it comes from a spot in the world
        public void Tick(float dt, float gain)
        {
            vol = Mathf.MoveTowards(vol, want, dt * speed * Mathf.Max(0.15f, Mathf.Abs(want - vol) + 0.1f)); float v = vol * gain; bool play = v > 0.0015f; if (play != on) { on = play; if (play) { if (!s.clip) { s.clip = Synth.Clip(sound); s.timeSamples = Random.Range(0, s.clip.samples); } s.volume = set = v; s.Play(); } else s.Pause(); }
            if (on && Mathf.Abs(v - set) > 0.002f) s.volume = set = v; if (outside && on) { bool dull = Outside < 0.95f; if (dull && !lp) lp = s.gameObject.AddComponent<AudioLowPassFilter>(); if (lp) { if (lp.enabled != dull) lp.enabled = dull; if (dull) lp.cutoffFrequency = Mathf.Lerp(450f, 9000f, Outside * Outside); } }
        }
    }
    readonly List<Layer> layers = new List<Layer>(); Layer bed, cicadas, crickets, rain, roof, sea, wind, aircon, murmur, hawker, pad;
    Layer Add(Sound s, bool outside, bool place = false, float speed = 0.4f)
    {
        var g = new GameObject(s.name); g.transform.SetParent(transform, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.loop = true; a.volume = 0f; a.spatialBlend = place ? 1f : 0f; a.dopplerLevel = 0f; a.reverbZoneMix = 0f; a.priority = 150; a.rolloffMode = AudioRolloffMode.Logarithmic; if (place) { a.minDistance = 7f; a.maxDistance = 90f; a.spread = 120f; }
        var l = new Layer { sound = s, outside = outside, place = place, s = a, speed = speed }; layers.Add(l); return l;
    }
    AudioReverbZone room; bool ready;
    void Make()
    {
        bed = Add(Sounds.city, true); cicadas = Add(Sounds.cicadas, true, false, 0.25f); crickets = Add(Sounds.crickets, true, false, 0.25f); rain = Add(Sounds.rain, true, false, 0.9f); roof = Add(Sounds.roofRain, false, false, 0.9f); sea = Add(Sounds.sea, true); wind = Add(Sounds.wind, false, false, 0.9f); aircon = Add(Sounds.aircon, false); murmur = Add(Sounds.murmur, false); hawker = Add(Sounds.hawker, true, true); pad = Add(Sounds.pad, false, true, 0.25f);
        pad.s.minDistance = 5f; pad.s.maxDistance = 40f; var z = new GameObject("room"); z.transform.SetParent(transform, false); room = z.AddComponent<AudioReverbZone>(); room.minDistance = 40f; room.maxDistance = 50f; room.enabled = false;
    }
    public static void Duck(float k) { duck = Mathf.Max(duck, Mathf.Clamp01(k)); }   // after a loud bang the ear needs a moment to hear the quiet things again

    void LateUpdate()
    {
        if (!ready)
        {   // not before the loading is done: nothing here is worth waiting for a clip
            if (!Warmup.Done) { Prepare(); return; } ready = true; if (DayNight.I) { var old = DayNight.I.GetComponentInChildren<AudioSource>(); if (old) old.Stop(); }   // (the weather's own rain: it knows no roofs)
            var ears = FindAnyObjectByType<AudioListener>(); if (ears && !ears.TryGetComponent<SoundLimiter>(out _)) ears.gameObject.AddComponent<SoundLimiter>();
        }
        float dt = Time.deltaTime; if (dt <= 0f) return; var p = Player.I; if (!p) return; duck = Mathf.MoveTowards(duck, 0f, dt * 0.9f); Feel(p); Synth.Follow(); EngineVoice.Tick(p, dt);
        float quiet = 1f - 0.7f * Mathf.SmoothStep(0f, 1f, duck); foreach (var l in layers) l.Tick(dt, l.outside ? quiet * Mathf.Lerp(0.30f, 1f, Outside) : quiet); Calls(p); Body(p, dt); Others(p, dt);
    }

    // while the loading screen is up: have these methods compiled a few a frame (the first look at the streets paid for all of them at once)
    static void Prepare()
    {
#if !ENABLE_IL2CPP
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
        if (methods == null) { methods = new List<System.RuntimeMethodHandle>(); var types = new List<System.Type> { typeof(SoundScape), typeof(EngineVoice), typeof(Voices), typeof(SoundLimiter), typeof(Exposure), typeof(Talk) }; for (int i = 0; i < types.Count; i++) types.AddRange(types[i].GetNestedTypes(F)); foreach (var t in types) if (!t.ContainsGenericParameters && !t.IsInterface) foreach (var m in t.GetMethods(F)) if (!m.IsAbstract && !m.ContainsGenericParameters) methods.Add(m.MethodHandle); }
        for (int n = 4; n > 0 && methods.Count > 0; n--) { var h = methods[methods.Count - 1]; methods.RemoveAt(methods.Count - 1); try { h.GetFunctionPointer(); } catch (System.Exception) { } }
#endif
    }
#if !ENABLE_IL2CPP
    static List<System.RuntimeMethodHandle> methods; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetMethods() { methods = null; }
#endif

    // ---------- where the listener is ----------
    readonly float[] wall = new float[8]; int ray, turn; float lookT, green, cars, sea01, near01, inside01; int people; Place food, mall; float placeT;
    void Feel(Player p)
    {
        // one look a frame: eight directions round, then up
        Vector3 e = Synth.Ear; ray = (ray + 1) % 9; if (ray == 8) { Roofed = Physics.Raycast(e, Vector3.up, 30f, 1 << 0, QueryTriggerInteraction.Ignore); float hits = 0f; foreach (var w in wall) hits += w < 36f ? 1f - w / 90f : 0f; Canyon = Mathf.InverseLerp(1.2f, 4.2f, hits); }
        else { float a = ray * Mathf.PI / 4f + 0.2f; wall[ray] = Physics.Raycast(e + Vector3.up * (Roofed || Indoors ? 0.3f : 2.2f), new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), out var hit, 60f, 1 << 0, QueryTriggerInteraction.Ignore) ? hit.distance : 60f; }
        bool was = Indoors; Indoors = Interiors.Inside != null; Outside = Mathf.MoveTowards(Outside, Indoors ? 0f : 1f, Time.deltaTime * 1.6f); if (Indoors != was) { room.enabled = Indoors; if (Indoors) room.reverbPreset = Interiors.Inside.kind switch { PlaceKind.Mall => AudioReverbPreset.Auditorium, PlaceKind.Station => AudioReverbPreset.Auditorium, PlaceKind.School => AudioReverbPreset.Hallway, PlaceKind.Hospital => AudioReverbPreset.Hallway, PlaceKind.FireStation => AudioReverbPreset.Hallway, PlaceKind.Temple => AudioReverbPreset.Stoneroom, PlaceKind.GunDealer => AudioReverbPreset.Stoneroom, _ => AudioReverbPreset.Room }; }
        if (Indoors) room.transform.position = e; if (Time.time < lookT && Time.time > lookT - 1f) return; lookT = Time.time + 0.12f; turn = (turn + 1) % 3;
        if (turn == 0) Green(e); else if (turn == 1) { Traffic(e); People(e); } else { Around(e); Mix(p, e); }
    }
    // trees near by: a park a few steps away counts most, then what the district is planted with
    void Green(Vector3 e)
    {
        green = 0.12f; if (City.Blocks == null) return; int ci = Mathf.FloorToInt((e.x + City.HALF) / City.P), cj = Mathf.FloorToInt((e.z + City.HALF) / City.P);
        for (int i = ci - 1; i <= ci + 1; i++) for (int j = cj - 1; j <= cj + 1; j++)
        {
            if (i < 0 || j < 0 || i >= City.N || j >= City.N) { green = Mathf.Max(green, 0.3f); continue; } var b = City.Blocks[i, j]; if (b == null) continue; float x = Mathf.Max(b.x0 - e.x, e.x - b.x1, 0f), z = Mathf.Max(b.z0 - e.z, e.z - b.z1, 0f), d = Mathf.Sqrt(x * x + z * z);
            if (b.kind == City.Kind.Park) green = Mathf.Max(green, Mathf.Clamp01(1.1f - d / 40f)); else if (b.area != null && d < 1f) green = Mathf.Max(green, b.area.look switch { City.Look.Hills => 0.8f, City.Look.Terraces => 0.45f, City.Look.Estate => 0.38f, City.Look.Condo => 0.42f, City.Look.Waterfront => 0.35f, _ => 0.12f });
        }
    }
    // the cars one could hear, each by its speed, its size and its distance
    void Traffic(Vector3 e) { float s = 0f; foreach (var m in global::Traffic.Movers()) { if (!m.v) continue; float d2 = (m.p - e).sqrMagnitude; if (d2 > 160f * 160f) continue; s += Mathf.Min(m.speed / 11f, 2f) * (m.v.S.mass > 7000f ? 2.4f : 1f) / (1f + d2 / 900f); } cars = 1f - Mathf.Exp(-s * 0.4f); }
    void People(Vector3 e) { int n = 0; foreach (var h in Human.All) if (h && !h.Dead && !h.IsPlayer && (!h.Seated || h.Walker) && h.Panic < 0.3f && (h.transform.position - e).sqrMagnitude < 15f * 15f) n++; people = n; }
    void Around(Vector3 e)
    {
        if (Time.time > placeT || placeT > Time.time + 3f) { placeT = Time.time + 1.1f; food = Places.Nearest(PlaceKind.Hawker, e); mall = Places.Nearest(PlaceKind.Mall, e); }
        float E = City.HALF + City.ROAD * 0.5f, d = Mathf.Max(0f, Mathf.Min(e.z + E, E - e.x)); sea01 = 1f / (1f + d * d / 420f); if (sea01 < 0.03f) sea01 = 0f;   // the sea lies in the south and in the east
        near01 = City.InsideBuilding(e, 3f) ? 1f : City.InsideBuilding(e, 8f) ? 0.5f : 0f; inside01 = Indoors ? 1f : 0f;
    }
    void Mix(Player p, Vector3 e)
    {
        float hr = DayNight.Hours, day = Mathf.InverseLerp(4f, 22f, DayNight.SunElevation), night = DayNight.Night01, wet = DayNight.Rain01, busy = hr < 5f ? 0.25f : hr < 7f ? 0.6f : hr < 23f ? 1f : 0.5f, speed = p.car ? p.car.Velocity.magnitude : 0f, still = Mathf.InverseLerp(26f, 8f, speed);   // driving fast one hears nothing of the birds
        bed.want = 0.05f + 0.09f * busy + 0.30f * cars; cicadas.want = 0.42f * green * green * day * (1f - wet) * still; crickets.want = 0.55f * green * night * (1f - 0.75f * wet) * still; sea.want = 0.55f * sea01 * still;
        rain.want = wet * (Roofed && !Indoors ? 0.38f : 0.62f); roof.want = wet * (p.car ? 0.45f : Indoors ? 0.20f : Roofed ? 0.55f : 0f);
        float fall = p.body && !p.body.Grounded && !p.car ? Mathf.InverseLerp(5f, 16f, -bodyVy) : 0f; wind.want = Mathf.Clamp01(Mathf.InverseLerp(14f, 70f, e.y) * 0.30f + Atmosphere.WindMs * 0.010f + Mathf.InverseLerp(17f, 48f, speed) * 0.55f + fall * 0.5f) * (Indoors ? 0.1f : 1f); wind.s.pitch = Mathf.Lerp(wind.s.pitch, 1f + 0.35f * Mathf.InverseLerp(17f, 48f, speed) + 0.3f * fall, 0.3f);
        aircon.want = Mathf.Max(inside01 * 0.16f, near01 * (0.10f - 0.04f * night) * still); var k = Indoors ? Interiors.Inside.kind : PlaceKind.Depot; bool shops = Indoors && k == PlaceKind.Mall; bool open = hr > 6f && hr < 23.5f;
        murmur.want = Mathf.Clamp01((people - 2.5f) / 14f) * 0.42f * still + (shops && open ? 0.12f : 0f);
        hawker.want = 0f; if (food != null && open) { float d = (food.counter - e).magnitude; if (d < 75f) { hawker.s.transform.position = food.counter + Vector3.up * 1.5f; hawker.want = hr > 11f && hr < 14f || hr > 17.5f && hr < 21f ? 0.85f : 0.5f; } }
        pad.want = 0f; if (mall != null && open) { bool here = Indoors && Interiors.Inside == mall; if (here || (mall.door - e).sqrMagnitude < 30f * 30f && !Indoors) { pad.s.transform.position = here ? e + Vector3.up * 3f : mall.door - mall.outward * 2f + Vector3.up * 2f; pad.want = here ? 0.42f : 0.16f; } }
    }

    // ---------- single calls ----------
    float birdT, frogT, clinkT, wokT, shipT = 90f, koelT = 20f; int koels; Vector3 koelAt; float koelPitch;
    Vector3 Somewhere(float near, float far, float up) { float a = Random.value * 6.283f, d = Random.Range(near, far); return Synth.Ear + new Vector3(Mathf.Cos(a) * d, up, Mathf.Sin(a) * d); }
    void Calls(Player p)
    {
        float now = Time.time, hr = DayNight.Hours; bool dry = DayNight.Rain01 < 0.25f, slow = !p.car || p.car.Velocity.sqrMagnitude < 144f; if (birdT > now + 60f) birdT = 0f;
        if (now > birdT)
        {
            bool dawn = hr > 5.8f && hr < 8.5f, dusk = hr > 17.3f && hr < 19.2f; birdT = now + Random.Range(1.5f, 6.5f) * (dawn || dusk ? 0.6f : 1.3f) / Mathf.Max(0.25f, green);
            if (DayNight.SunElevation > 0f && dry && slow && !Indoors && duck < 0.05f) { float r = Random.value; Sound s = green < 0.3f ? r < 0.7f ? Sounds.myna : Sounds.crow : r < 0.42f ? Sounds.myna : r < 0.66f ? Sounds.oriole : r < 0.9f ? Sounds.sunbird : Sounds.crow; Synth.Play(s, Somewhere(9f, 38f, Random.Range(4f, 11f)), s == Sounds.crow ? 0.34f : Random.Range(0.18f, 0.32f), Random.Range(0.92f, 1.1f), 6f, 120f); }
        }
        if (now > koelT)
        {   // before sunrise and at dusk: from one tree, seven or eight calls, each higher than the last
            if (koels > 0) { koels--; Synth.Play(Sounds.koel, koelAt, 0.42f, koelPitch, 13f, 220f); koelPitch *= 1.045f; koelT = now + Random.Range(1.35f, 1.6f); if (koels == 0) koelT = now + Random.Range(35f, 110f); }
            else { bool time = hr > 4.8f && hr < 7.4f || hr > 17.9f && hr < 19.4f; if (time && dry && green > 0.3f && !Indoors) { koels = Random.Range(5, 9); koelPitch = Random.Range(0.86f, 0.95f); koelAt = Somewhere(26f, 60f, 9f); } else koelT = now + 6f; }
        }
        if (now > frogT) { frogT = now + Random.Range(0.6f, 3.5f); if (DayNight.Night01 > 0.6f && DayNight.Wetness > 0.35f && green > 0.35f && slow && !Indoors) Synth.Play(Sounds.frog, Somewhere(8f, 26f, -1f), Random.Range(0.12f, 0.25f), Random.Range(0.85f, 1.15f), 5f, 80f); else frogT = now + 4f; }
        if (now > clinkT) { clinkT = now + Random.Range(0.25f, 1.3f); if (hawker.want > 0f && (food.counter - Synth.Ear).sqrMagnitude < 26f * 26f) Synth.Play(Sounds.clink, Table(), Random.Range(0.08f, 0.20f), Random.Range(0.85f, 1.2f), 3f, 40f); else clinkT = now + 2f; }
        if (now > wokT) { wokT = now + Random.Range(5f, 14f); if (hawker.want > 0f && (food.counter - Synth.Ear).sqrMagnitude < 40f * 40f) Synth.Play(Sounds.wok, food.counter + Vector3.up, 0.30f, Random.Range(0.93f, 1.07f), 4f, 60f); }
        if (now > shipT) { shipT = now + Random.Range(200f, 460f); if (sea01 > 0.12f && !Indoors) { float E = City.HALF + 260f; Synth.Play(Sounds.shipHorn, new Vector3(Mathf.Clamp(Synth.Ear.x, -E, E) + Random.Range(-80f, 80f), 12f, -E), 0.8f, Random.Range(0.92f, 1.05f), 130f, 1500f); } else shipT = now + 25f; }
    }
    Vector3 Table() { var q = Random.insideUnitCircle * 8f; return food.counter + new Vector3(q.x, 0.9f, q.y); }

    // ---------- steps ----------
    static int stepSide;
    public static bool Grass(Vector3 p)
    {
        var b = City.BlockAt(p.x, p.z); if (b == null) { float E = City.HALF + City.ROAD * 0.5f; return p.x < -E || p.z > E; }   // (the banks in the west and the north)
        if (b.kind != City.Kind.Park || p.y > City.KERB + 0.4f) return false; float x = Mathf.Min(p.x - b.x0, b.x1 - p.x), z = Mathf.Min(p.z - b.z0, b.z1 - p.z); if (Mathf.Min(x, z) < City.WALK) return false; float cx = Mathf.Abs(p.x - (b.x0 + b.x1) * 0.5f), cz = Mathf.Abs(p.z - (b.z0 + b.z1) * 0.5f); return cx > 1.2f && cz > 1.2f;   // the pavement round it and the two paths through it are firm
    }
    static Sound Under(Vector3 p, out bool wet)
    {
        wet = false; if (Interiors.Inside != null) return Sounds.stepTile; bool open = DayNight.Wetness > 0.35f; float floor = City.BlockAt(p.x, p.z) != null ? City.KERB : 0f;
        if (p.y > floor + 0.45f) { wet = open && !Roofed; if (Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var hit, 0.8f, 1 << 0, QueryTriggerInteraction.Ignore) && (Vehicle.Of(hit.collider) || hit.collider.name.StartsWith("metal"))) return Sounds.stepMetal; return Sounds.stepStone; }   // on the bonnet of a car; builders can call a steel floor "metal..."
        wet = open && !Roofed; if (Grass(p)) return Sounds.stepGrass; return City.OnRoad(p.x, p.z) ? Sounds.stepRoad : Sounds.stepStone;
    }
    // one foot put down at p. vol 0.05 a slow walk .. 0.3 a sprint
    public static void Step(Vector3 p, float vol, float pitch = 1f, float minDist = 1.5f)
    {
        var s = Under(p, out bool wet); stepSide ^= 1; float v = vol * (s == Sounds.stepGrass ? 0.8f : s == Sounds.stepMetal ? 1.1f : 1.25f) * (stepSide == 0 ? 1f : 0.93f); Synth.Play(s, p, v, pitch, minDist, 45f); if (wet && s != Sounds.stepMetal) Synth.Play(Sounds.splash, p, v * 0.55f * DayNight.Wetness, pitch, minDist, 40f);
    }
    // the steps of those who walk closest to the listener (the player and the officers have their own, from their feet)
    readonly Human[] walkers = new Human[3]; readonly float[] walked = new float[3]; int walkerAt; float walkerT;
    void Others(Player p, float dt)
    {
        if (Time.time > walkerT || walkerT > Time.time + 2f)
        {
            walkerT = Time.time + 0.2f; walkerAt = (walkerAt + 1) % 3; var old = walkers[walkerAt]; Human best = null; float bd = 11f * 11f; foreach (var h in Peds.People) { if (!h || h.Dead || h.Seated || h.IsCop || !h.Walker || h == walkers[(walkerAt + 1) % 3] || h == walkers[(walkerAt + 2) % 3]) continue; float d = (h.transform.position - Synth.Ear).sqrMagnitude * (h == old ? 0.7f : 1f); if (d < bd) { bd = d; best = h; } } if (best != old) { walkers[walkerAt] = best; walked[walkerAt] = 0f; }
        }
        for (int i = 0; i < 3; i++) { var h = walkers[i]; if (!h || h.Ragdolled || h.Dead) continue; float v = h.Velocity.magnitude; if (v < 0.4f) continue; walked[i] += v * dt; float len = Mathf.Lerp(0.62f, 1.25f, Mathf.InverseLerp(1f, 5f, v)); if (walked[i] < len) continue; walked[i] = 0f; Step(h.transform.position, Mathf.Lerp(0.05f, 0.20f, v / 5f), Random.Range(0.88f, 1.12f) * (h.Female ? 1.08f : 1f)); }
    }

    // ---------- the player's own body ----------
    float bodyY, bodyVy, airT, health = -1f, breathT, painT, rustle; bool out_, wasCar, wasRider, opened; Vehicle seat;
    void Body(Player p, float dt)
    {
        var b = p.body; if (!b) return; float now = Time.time, y = p.transform.position.y, v = b.Velocity.magnitude;
        // in and out of cars: the door, the starter
        if (p.Entering && !opened) { opened = true; Synth.Play(Sounds.doorOpen, p.transform.position + Vector3.up, 0.5f); } else if (!p.Entering) opened = false;
        bool inCar = p.car; if (inCar != wasCar)
        {
            var c = inCar ? p.car : seat; if (c && c.S.mass > 20000f) { Synth.Play(Sounds.metal, c.transform.position + Vector3.up * 2f, 0.6f, 0.45f, 5f, 80f, c.transform); if (inCar) Synth.Play(Sounds.starter, c.transform.position + Vector3.up, 0.6f, 0.55f, 9f, 120f, c.transform, -1, 0.5f); }   // a hatch, and a very large engine
            else if (c && c.S.L < 8f) { if (inCar && !c.Rider) { Synth.Play(Sounds.doorShut, c.transform.position + Vector3.up, 0.6f, 1f, 4f, 60f, c.transform); if (!c.Wrecked) Synth.Play(c.S.ev ? Sounds.awake : Sounds.starter, c.transform.position + Vector3.up * 0.6f, c.S.ev ? 0.22f : 0.42f, c.S.mass > 2000f ? 0.88f : 1f, 4f, 60f, c.transform, -1, 0.28f); } else if (!inCar && !wasRider) { Synth.Play(Sounds.doorOpen, c.transform.position + Vector3.up, 0.45f, 1f, 4f, 60f); Synth.Play(Sounds.doorShut, c.transform.position + Vector3.up, 0.55f, 1f, 4f, 60f, null, -1, 0.45f); } }   // (taxis and buses have their own doors)
            wasCar = inCar; airT = 0f;
        }
        seat = p.car; wasRider = p.car && p.car.Rider;
        // landing after a jump or a drop; clothes when running
        float vy = (y - bodyY) / dt; bodyY = y; if (Mathf.Abs(vy) > 60f || inCar) { vy = 0f; airT = 0f; }   // (put somewhere else)
        if (!inCar && !b.Ragdolled && !b.Grounded) { airT += dt; bodyVy = Mathf.Min(vy, bodyVy * 0.9f + vy * 0.1f); }
        else { if (airT > 0.22f && bodyVy < -1.6f && !inCar && !b.Ragdolled) { float k = Mathf.InverseLerp(1.5f, 9f, -bodyVy); Synth.Play(Sounds.land, p.transform.position, Mathf.Lerp(0.16f, 0.75f, k), Mathf.Lerp(1.1f, 0.9f, k)); Step(p.transform.position, 0.16f + 0.2f * k); if (k > 0.55f && !b.Dead) Voices.Say(b, Voices.Mood.Pain, 0.35f); } airT = 0f; bodyVy = 0f; }
        rustle += !inCar && v > 2.6f ? v * dt : 0f; if (rustle > 3.1f) { rustle = 0f; Synth.Play(Sounds.cloth, b.Center, Mathf.Lerp(0.025f, 0.07f, v / 6.5f), Random.Range(0.85f, 1.15f)); }
        // hurt, out of breath
        if (health >= 0f && b.Health < health - 3f && now > painT && !b.Dead) { painT = now + 0.9f; Voices.Say(b, Voices.Mood.Pain, Mathf.Lerp(0.30f, 0.55f, (health - b.Health) / 40f)); } health = b.Health;
        if (now > breathT) { float tired = b.Dead || inCar ? 0f : Mathf.InverseLerp(0.55f, 0.08f, p.Stamina); if (tired > 0f) { out_ = !out_; Synth.Play(out_ ? Sounds.breathOut : Sounds.breathIn, b.HeadPos, (out_ ? 0.24f : 0.15f) * Mathf.Lerp(0.3f, 1f, tired), Mathf.Lerp(0.95f, 1.15f, tired)); breathT = now + Mathf.Lerp(0.95f, 0.52f, tired); } else breathT = now + 0.3f; }
    }
}

// The last thing before the loudspeaker: when a shot, an engine and a siren come together the sum would be cut off flat; here it is turned down for a moment instead, and comes back within a fifth of a second.
public class SoundLimiter : MonoBehaviour
{
    const float TOP = 0.82f; float gain = 1f, back = 0.0001f; void OnEnable() { back = 1f - Mathf.Exp(-1f / (0.11f * AudioSettings.outputSampleRate)); }
    void OnAudioFilterRead(float[] d, int channels)
    {
        float g = gain; for (int i = 0; i + channels <= d.Length; i += channels) { float peak = 0f; for (int c = 0; c < channels; c++) { float a = d[i + c]; if (a < 0f) a = -a; if (a > peak) peak = a; } g += (1f - g) * back; if (peak * g > TOP) g = TOP / peak; for (int c = 0; c < channels; c++) d[i + c] *= g; } gain = g > 0f ? g : 1f;
    }
}
