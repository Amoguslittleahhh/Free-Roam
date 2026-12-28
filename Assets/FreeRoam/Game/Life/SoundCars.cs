using System.Collections.Generic;
using UnityEngine;

// The voice of a vehicle: what kind of engine it has, and (read from the vehicle, or written by whoever moves it) how fast that turns, how hard it works, how fast the wheels roll and whether they slide. A component without a sound of its own:
// a few sets of loudspeakers go to the vehicles one would hear best, so that forty cars cost no more than four. The vehicle the player drives has all of it: five loops of the engine mixed by speed and load, tyres, water, sliding.
//   EngineVoice.Attach(vehicle)            for anything that is a Vehicle
//   gameObject.AddComponent<EngineVoice>() with kind and call set, and Rpm, Load, Speed, Slip, On, Calling, Backing written every frame: for anything else
public class EngineVoice : MonoBehaviour
{
    public enum Kind { Four, Six, Diesel, Bus, Tank, Electric, Hybrid } public enum Call { None, Police, Ambulance, Fire }
    public Kind kind; public Call call; [System.NonSerialized] public Vehicle v;
    [System.NonSerialized] public float Rpm = 800f, Load, Speed, Slip, Top = 6500f; [System.NonSerialized] public bool On, Calling, Backing;   // Top: the highest speed of the engine (electric motors); Load, 0..1: the foot on the pedal; Slip: from 2 on the tyres scream; Calling: the siren sounds
    float was; bool halted = true;
    static readonly List<EngineVoice> all = new List<EngineVoice>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { all.Clear(); rigs = null; mine = null; sirens = null; beep = null; pickT = 0f; look = 0; blinkWas = false; }

    public static EngineVoice Attach(Vehicle v)
    {
        var e = v.gameObject.AddComponent<EngineVoice>(); e.v = v; var s = v.S; e.Top = Mathf.Max(1000f, s.redline); e.kind = s.ev ? s.model == "Prius" ? Kind.Hybrid : Kind.Electric : s.mass > 20000f ? Kind.Tank : s.L > 8f || s.mass > 6500f ? Kind.Bus : s.redline < 5000f ? Kind.Diesel : v.type == Vehicle.Type.Sports || s.Tpeak > 340f ? Kind.Six : Kind.Four; e.call = v.type == Vehicle.Type.Police ? Call.Police : Call.None; return e;
    }
    void OnEnable() { all.Add(this); } void OnDisable() { all.Remove(this); }
    void Read(float dt)
    {
        if (v)
        {
            bool manned = v.driver != null || v.PlayerDriving || v.Rider; On = manned && !v.Wrecked; float gas = v.gear < 0 && v.PlayerDriving ? v.brake : v.throttle; Load = Mathf.MoveTowards(Load, On ? Mathf.Clamp01(gas) : 0f, dt * 6f); Rpm = Mathf.Max(v.rpm, v.S.ev ? 0f : 550f); Speed = v.Velocity.magnitude; Slip = v.MaxSlip; Calling = v.SirenOn && v.Siren && !v.Wrecked; Backing = On && Speed > 0.15f && (v.Kinematic ? v.Reverse : v.gear < 0) && (v.S.L > 8f || v.type == Vehicle.Type.Van || v.S.mass > 5500f);
        }
        if (kind == Kind.Bus || kind == Kind.Tank) { if (Speed > 2.5f) halted = false; else if (!halted && Speed < 0.25f && was >= 0.25f) { halted = true; if (kind == Kind.Bus) Synth.Play(Sounds.hiss, transform.position + Vector3.up * 0.5f, 0.35f, Random.Range(0.9f, 1.1f), 4f, 60f); } } was = Speed;   // a bus has come to a halt: the air goes out of its brakes
    }
    Sounds.Set Loops => kind == Kind.Six ? Sounds.Six : kind == Kind.Diesel ? Sounds.Diesel : kind == Kind.Bus ? Sounds.Bus : kind == Kind.Tank ? Sounds.Tank : Sounds.Four;
    float Loud => kind switch { Kind.Six => 0.62f, Kind.Diesel => 0.55f, Kind.Bus => 0.72f, Kind.Tank => 1f, Kind.Electric => 0.34f, Kind.Hybrid => 0.34f, _ => 0.44f };
    float Reach => kind == Kind.Tank ? 11f : kind == Kind.Bus ? 5.5f : 3.2f;

    // ---------- loudspeakers ----------
    static AudioSource Source(GameObject g, Sound s, float min, float max, int priority = 120) { var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.loop = true; a.volume = 0f; a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Logarithmic; a.minDistance = min; a.maxDistance = max; a.velocityUpdateMode = AudioVelocityUpdateMode.Dynamic; a.priority = priority; if (s != null) a.clip = Synth.Clip(s); return a; }
    // a loop nobody can hear does not run
    static void Set(AudioSource a, float vol) { if (vol > 0.002f) { if (!a.isPlaying) { a.volume = vol; if (a.clip) { a.timeSamples = Random.Range(0, a.clip.samples); a.Play(); } } else if (Mathf.Abs(a.volume - vol) > 0.002f) a.volume = vol; } else if (a.isPlaying) a.Stop(); }
    static void Pitch(AudioSource a, float p) { p = Mathf.Clamp(p, 0.35f, 2.6f); if (Mathf.Abs(a.pitch - p) > 0.002f) a.pitch = p; }

    // for one of the others: engine, tyres, sliding
    class Rig
    {
        public GameObject go; public Transform t; public AudioSource engine, tyres, skid; public AudioLowPassFilter lp; public EngineVoice of; public float fade, wall, walled; public Sound playing; public bool leaving;
        public Rig(Transform parent, int i) { go = new GameObject("car " + i); t = go.transform; t.SetParent(parent, false); engine = Source(go, null, 3f, 150f); tyres = Source(go, Sounds.tyres, 3f, 130f, 140); skid = Source(go, Sounds.skid, 4f, 160f, 110); lp = go.AddComponent<AudioLowPassFilter>(); lp.enabled = false; go.SetActive(false); }
        public void Tune(float dt)
        {
            if (!of) { fade = 0f; Free(); return; } t.position = of.transform.position + Vector3.up * 0.6f; fade = Mathf.MoveTowards(fade, leaving ? 0f : 1f, dt * 3.5f); if (leaving && fade <= 0f) { Free(); return; }
            // which of the loops: electric cars have their own; the others the low one or the middle one
            var s = of.kind == Kind.Electric || of.kind == Kind.Hybrid ? Sounds.motorLow : of.Loops.load[of.Rpm > (playing == of.Loops.load[1] ? 1.45f : 1.75f) * of.Loops.loadRpm[0] ? 1 : 0]; if (s != playing) { playing = s; engine.Stop(); engine.clip = Synth.Clip(s); fade = Mathf.Min(fade, 0.35f); engine.minDistance = of.Reach; }
            walled = Mathf.MoveTowards(walled, wall, dt * 2.5f); float g = fade * (1f - 0.55f * walled); bool dull = walled > 0.04f; if (lp.enabled != dull) lp.enabled = dull; if (dull) lp.cutoffFrequency = Mathf.Lerp(9000f, 1100f, walled);
            if (s == Sounds.motorLow) { float u = Mathf.Clamp01(of.Speed / 28f); Pitch(engine, Mathf.Lerp(0.45f, 1.9f, u)); Set(engine, of.On ? g * of.Loud * Mathf.InverseLerp(0.3f, 5f, of.Speed) * (0.35f + 0.4f * of.Load) : 0f); }
            else { Pitch(engine, of.Rpm / (s == of.Loops.load[1] ? of.Loops.loadRpm[1] : of.Loops.loadRpm[0])); Set(engine, of.On ? g * of.Loud * (0.42f + 0.58f * of.Load) : 0f); }
            Roll(of, tyres, null, g * 0.8f); Set(skid, g * Mathf.Clamp01((of.Slip - 2f) / 6f) * 0.5f);
        }
        void Free() { of = null; leaving = false; playing = null; walled = wall = 0f; if (go.activeSelf) go.SetActive(false); }
        public void Give(EngineVoice e) { go.SetActive(false); of = e; leaving = false; fade = 0f; playing = null; t.position = e.transform.position; engine.Stop(); engine.clip = null; tyres.Stop(); tyres.clip = Synth.Clip(e.kind == Kind.Tank ? Sounds.tracks : Sounds.tyres); go.SetActive(true); }   // switched off while it jumps to another car
    }
    // the rush of the tyres grows quickly with speed; on a wet road there is water in it
    static void Roll(EngineVoice e, AudioSource dry, AudioSource wet, float g) { float u = e.Speed / 14f, k = Mathf.Clamp(Mathf.Pow(u, 1.5f) * 0.34f, 0f, 0.75f) * (e.kind == Kind.Tank ? 1.3f : e.kind == Kind.Bus ? 1.4f : 1f), w = DayNight.Wetness; if (k < 0.004f) k = 0f; Pitch(dry, 0.72f + 0.28f * Mathf.Min(u, 2.5f)); if (wet) { Set(dry, g * k * (1f - 0.35f * w)); Pitch(wet, 0.85f + 0.15f * Mathf.Min(u, 2.5f)); Set(wet, g * k * w); } else Set(dry, g * k * (1f + 0.3f * w)); }

    // for the player's own: everything
    class Mine
    {
        public GameObject go; public EngineVoice of; readonly AudioSource[] load = new AudioSource[3], coast = new AudioSource[2]; readonly AudioSource motorLow, motorHigh, tyres, wet, skid, tracks; float rpm = 900f, foot, held, cut; public float fade;
        public Mine(Transform parent)
        {
            go = new GameObject("own car"); go.transform.SetParent(parent, false); for (int i = 0; i < 3; i++) load[i] = Source(go, null, 7f, 200f, 60); for (int i = 0; i < 2; i++) coast[i] = Source(go, null, 7f, 200f, 60); motorLow = Source(go, Sounds.motorLow, 7f, 200f, 60); motorHigh = Source(go, Sounds.motorHigh, 7f, 200f, 60); tyres = Source(go, Sounds.tyres, 7f, 200f, 80); wet = Source(go, Sounds.wetTyres, 7f, 200f, 90); skid = Source(go, Sounds.skid, 7f, 200f, 50); tracks = Source(go, Sounds.tracks, 9f, 200f, 80); foreach (var a in go.GetComponents<AudioSource>()) { a.dopplerLevel = 0f; a.spatialBlend = 0.8f; } go.SetActive(false);
        }
        public void Give(EngineVoice e) { go.SetActive(false); of = e; if (!e) return; var s = e.Loops; for (int i = 0; i < 3; i++) { load[i].Stop(); load[i].clip = Synth.Clip(s.load[i]); } for (int i = 0; i < 2; i++) { coast[i].Stop(); coast[i].clip = Synth.Clip(s.coast[i]); } rpm = e.Rpm; foot = 0f; fade = 0f; held = 0f; go.SetActive(true); }
        public void Tune(float dt)
        {
            var e = of; go.transform.position = e.transform.position + Vector3.up * 0.7f; float g = fade = Mathf.MoveTowards(fade, 1f, dt * (e.On && e.v && !e.v.Rider ? 1.1f : 3f)); bool electric = e.kind == Kind.Electric || e.kind == Kind.Hybrid;   // (it fades in behind the starter)
            float gas = e.Load; if (gas > 0.6f) held += dt; else { if (held > 1.1f && gas < 0.2f && e.kind == Kind.Six && rpm > 3000f) Synth.Play(Sounds.hiss, e.transform.position, 0.16f, 1.35f, 5f, 60f, e.transform); if (gas < 0.2f) held = 0f; }   // the turbocharger lets off its air
            if (e.v && !electric && rpm > e.Top - 140f && gas > 0.5f) { cut += dt * 13f; if (cut % 1f < 0.45f) gas = 0f; } foot = Mathf.MoveTowards(foot, gas, dt * 9f);   // the rev limiter stutters
            if (!electric)
            {
                rpm = Mathf.Lerp(rpm, e.Rpm, 1f - Mathf.Exp(-16f * dt)); var s = e.Loops; float on = Mathf.Sqrt(Mathf.Lerp(0.10f, 1f, foot)), off = Mathf.Sqrt(1f - foot), rev = Mathf.InverseLerp(700f, e.Top, rpm), vol = e.On ? g * e.Loud * Mathf.Lerp(0.55f, 1f, Mathf.Max(foot * 0.8f, rev)) * 0.95f : 0f; Band(load, s.loadRpm, vol * on); Band(coast, s.coastRpm, vol * off * 0.8f); Set(motorLow, 0f); Set(motorHigh, 0f);
            }
            else
            {   // the hybrid's petrol engine helps when much is asked of it, at a speed of its own
                float u = Mathf.Clamp01(e.Rpm / e.Top), x = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.6f, u)), vol = e.On ? g * e.Loud * Mathf.InverseLerp(0.004f, 0.06f, u) * (0.4f + 0.6f * foot) : 0f; Pitch(motorLow, Mathf.Lerp(0.4f, 2.5f, u * 1.4f)); Pitch(motorHigh, Mathf.Lerp(0.45f, 1.8f, u)); Set(motorLow, vol * Mathf.Sqrt(1f - x)); Set(motorHigh, vol * Mathf.Sqrt(x) * 0.8f);
                float help = e.kind == Kind.Hybrid && e.On ? Mathf.InverseLerp(0.3f, 0.8f, foot) * Mathf.InverseLerp(1.5f, 6f, e.Speed) : 0f; rpm = Mathf.Lerp(rpm, 1300f + 2300f * foot, 1f - Mathf.Exp(-2.5f * dt)); Band(load, e.Loops.loadRpm, g * 0.30f * help); Set(coast[0], 0f); Set(coast[1], 0f);
            }
            if (e.kind == Kind.Tank) { float u = e.Speed / 10f; Pitch(tracks, 0.4f + 0.75f * u); Set(tracks, g * Mathf.Clamp01(u * 1.4f) * 0.7f); } else Set(tracks, 0f); Roll(e, tyres, wet, g); Set(skid, g * Mathf.Clamp01((e.Slip - 2f) / 6f) * 0.55f); Pitch(skid, Mathf.Lerp(0.9f, 1.12f, Mathf.Clamp01(e.Speed / 25f)));
        }
        // of the loops made at certain speeds the two nearest, each played a little faster or slower to fit
        void Band(AudioSource[] a, float[] at, float vol) { int n = at.Length; for (int i = 0; i < n; i++) { float w = 1f; if (i > 0 && rpm < at[i]) w = Fade(rpm, at[i - 1], at[i]); else if (i < n - 1 && rpm > at[i]) w = 1f - Fade(rpm, at[i], at[i + 1]); float v = vol * Mathf.Sqrt(Mathf.Clamp01(w)); Set(a[i], v); if (v > 0.002f) Pitch(a[i], rpm / at[i]); } }
        static float Fade(float r, float lo, float hi) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.8f, Mathf.InverseLerp(Mathf.Log(lo), Mathf.Log(hi), Mathf.Log(Mathf.Max(r, 1f)))));
    }
    // a siren: two notes in turn on the open road, quick yelps when it closes in on somebody or stands in a crossing
    class Wailer
    {
        public GameObject go; public AudioSource a, b; public AudioLowPassFilter lp; public EngineVoice of; float mix, turnT, wall, level; bool fast;
        public Wailer(Transform parent) { go = new GameObject("siren"); go.transform.SetParent(parent, false); a = Source(go, Sounds.hiLo, 13f, 900f, 45); b = Source(go, Sounds.yelp, 13f, 900f, 45); lp = go.AddComponent<AudioLowPassFilter>(); lp.enabled = false; go.SetActive(false); }
        public void Give(EngineVoice e) { go.SetActive(false); of = e; if (!e) return; a.Stop(); b.Stop(); a.clip = Synth.Clip(e.call == Call.Fire ? Sounds.fireSiren : e.call == Call.Ambulance ? Sounds.wail : Sounds.hiLo); a.pitch = b.pitch = Random.Range(0.97f, 1.03f); mix = level = 0f; fast = false; turnT = Time.time + Random.Range(4f, 9f); go.transform.position = e.transform.position; go.SetActive(true); }
        public void Tune(float dt, bool ray)
        {
            if (!of || !of.Calling) { if (go.activeSelf) go.SetActive(false); of = null; return; } go.transform.position = of.transform.position + Vector3.up * 1.4f; float d = Vector3.Distance(Synth.Ear, go.transform.position); if (Time.time > turnT) { turnT = Time.time + Random.Range(4f, 9f); fast = !fast && (d < 130f || Random.value < 0.3f); }
            mix = Mathf.MoveTowards(mix, fast ? 1f : 0f, dt * 8f); if (ray) wall = Synth.Hidden(go.transform.position, 3f) ? 1f : 0f; float g = (wall > 0.5f ? 0.55f : 1f) * 0.42f; level = Mathf.MoveTowards(level, g, dt * 0.8f); Set(a, level * (1f - mix)); Set(b, level * mix); float cut = Mathf.Min(Synth.Clear(d), wall > 0.5f ? 1700f : 22000f); bool dull = cut < 14000f; if (lp.enabled != dull) lp.enabled = dull; if (dull) lp.cutoffFrequency = Mathf.Lerp(Mathf.Min(lp.cutoffFrequency, 14000f), Mathf.Max(500f, cut), 1f - Mathf.Exp(-5f * dt));
        }
    }

    // ---------- every frame (SoundScape) ----------
    const int RIGS = 4; static Rig[] rigs; static Mine mine; static Wailer[] sirens; static AudioSource beep; static float pickT; static int look; static bool blinkWas; static readonly EngineVoice[] best = new EngineVoice[RIGS]; static readonly float[] score = new float[RIGS];
    public static void Tick(Player p, float dt)
    {
        if (rigs == null)
        {
            var root = new GameObject("Vehicle sounds").transform; root.SetParent(Game.Root, false); rigs = new Rig[RIGS]; for (int i = 0; i < RIGS; i++) rigs[i] = new Rig(root, i); mine = new Mine(root); sirens = new[] { new Wailer(root), new Wailer(root) }; var g = new GameObject("reversing"); g.transform.SetParent(root, false); beep = Source(g, Sounds.beep, 4f, 80f);
        }
        EngineVoice own = null; for (int i = all.Count - 1; i >= 0; i--) { var e = all[i]; if (!e) { all.RemoveAt(i); continue; } e.Read(dt); if (p.car && e.v == p.car) own = e; }
        if (mine.of != own || !own && mine.go.activeSelf) mine.Give(own); if (own) { mine.Tune(dt); Indicator(own); }
        if (Time.time > pickT || pickT > Time.time + 1f) { pickT = Time.time + 0.2f; Pick(own); }
        look = (look + 1) % (RIGS + 2); for (int i = 0; i < RIGS; i++) { var r = rigs[i]; if (r.of || r.go.activeSelf) { if (look == i && r.of) r.wall = Synth.Hidden(r.t.position, 3f) ? 1f : 0f; r.Tune(dt); } } for (int i = 0; i < 2; i++) sirens[i].Tune(dt, look == RIGS + i);
    }
    // who is heard best? The loudspeakers go to them; whoever has one keeps it unless another is clearly louder
    static void Pick(EngineVoice own)
    {
        for (int i = 0; i < RIGS; i++) { best[i] = null; score[i] = 0f; } Vector3 ear = Synth.Ear; EngineVoice s0 = null, s1 = null, back = null; float d0 = 1e9f, d1 = 1e9f, db = 45f * 45f;
        foreach (var e in all)
        {
            float d2 = (e.transform.position - ear).sqrMagnitude; if (e.Calling && d2 < 800f * 800f) { float q = Has(e) ? d2 * 0.7f : d2; if (q < d0) { s1 = s0; d1 = d0; s0 = e; d0 = q; } else if (q < d1) { s1 = e; d1 = q; } } if (e.Backing && d2 < db) { db = d2; back = e; }
            if (e == own || d2 > 140f * 140f || !e.On && e.Speed < 2f && e.Slip < 2f) continue; float w = e.Loud * e.Reach * (0.5f + e.Speed * 0.08f + e.Load * 0.3f) / (d2 + 30f); foreach (var r in rigs) if (r.of == e && !r.leaving) w *= 1.5f; for (int i = 0; i < RIGS; i++) if (w > score[i]) { for (int j = RIGS - 1; j > i; j--) { score[j] = score[j - 1]; best[j] = best[j - 1]; } score[i] = w; best[i] = e; break; }
        }
        foreach (var r in rigs) if (r.of) { bool keep = false; for (int i = 0; i < RIGS; i++) if (best[i] == r.of) { keep = true; best[i] = null; } r.leaving = !keep; }
        for (int i = 0; i < RIGS; i++) if (best[i]) foreach (var r in rigs) if (!r.of) { r.Give(best[i]); break; }
        bool Has(EngineVoice e) => sirens[0].of == e || sirens[1].of == e; foreach (var w in sirens) if (w.of && w.of != s0 && w.of != s1) w.Give(null); if (s0 && !Has(s0)) Hand(s0); if (s1 && !Has(s1)) Hand(s1); void Hand(EngineVoice e) { if (!sirens[0].of) sirens[0].Give(e); else if (!sirens[1].of) sirens[1].Give(e); }
        if (back) { beep.transform.position = back.transform.position; if (!beep.isPlaying) { beep.volume = 0.16f; beep.Play(); } } else if (beep.isPlaying) beep.Stop();
    }
    // the relay behind the dashboard, in time with the lamps (Traffic.Blinkers)
    static void Indicator(EngineVoice e)
    {
        var v = e.v; bool any = v && (v.Hazard || v.Stalled || v.ai && v.ai.enabled && v.ai.Blink != 0); if (!any) { blinkWas = false; return; } bool on = Mathf.Repeat(Time.time, 0.72f) < 0.38f; if (on == blinkWas) return; blinkWas = on; Synth.Play2D(on ? Sounds.tick : Sounds.tock, 0.10f);
    }
}
