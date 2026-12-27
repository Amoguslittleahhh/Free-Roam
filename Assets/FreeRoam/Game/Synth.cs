using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Every sound is synthesised (no audio files): engines, tyres, gunshots, sirens, horns, footsteps, rain, thunder, impacts.
// The samples are computed on worker threads as soon as Play starts (6 s of noise on the main thread was a long frame); only the clip is made on the main thread.
// Sources are 3D with logarithmic roll-off and Doppler, and distant events are delayed by the speed of sound.
public static class Synth
{
    const int SR = 44100;
    delegate float Wave(int i, float t);
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>(), shots = new Dictionary<string, AudioClip>();
    static readonly Dictionary<string, Task<float[]>> jobs = new Dictionary<string, Task<float[]>>();   // samples on their way from a worker thread
    static bool queueing; static int built;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { cache.Clear(); shots.Clear(); jobs.Clear(); voices.Clear(); root = null; queueing = false; built = 0; }   // Domain Reload can be off: statics would keep destroyed objects from the last Play

    // every sound of the game, for the warm-up
    static readonly System.Func<AudioClip>[] all =
    {
        Engine, Motor, Skid, City, () => Noise("rain", 4f, 0.25f, 3000f), Step, Click, Reload, MagOut, MagIn, Rack, Tinkle, Thud, Horn, Crash, Scream, Siren, Rotor, Explosion, Thunder, Wind,
        () => Gunshot("9mm"), () => Gunshot("556"), () => Gunshot("762"), () => Gunshot("12ga"), () => Gunshot("338"), () => Gunshot("57"),
    };
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Prepare() { queueing = true; try { foreach (var f in all) f(); } finally { queueing = false; } }
    public static int Count => all.Length;
    public static bool BuildOne() { if (built >= all.Length) return false; all[built++](); return true; }   // one clip on the main thread; false when all are made

    static float Rn(System.Random r) => (float)r.NextDouble() * 2f - 1f;

    // 'wave' gets its own random numbers and returns the function that gives sample i (time t): it may run on any thread, so nothing in it may touch Unity objects
    static AudioClip Make(string name, float secs, System.Func<System.Random, Wave> wave)
    {
        if (cache.TryGetValue(name, out var c) && c) return c;
        bool started = jobs.TryGetValue(name, out var job);
        if (queueing) { if (!started) jobs[name] = Task.Run(() => Render(name, secs, wave)); return null; }
        using var span = Hitch.Span("new sound");
        var d = started ? job.Result : Render(name, secs, wave); jobs.Remove(name);
        c = AudioClip.Create(name, d.Length, 1, SR, false); c.SetData(d, 0);
        cache[name] = c; return c;
    }
    static float[] Render(string name, float secs, System.Func<System.Random, Wave> wave)
    {
        int seed = 5; foreach (char ch in name) seed = unchecked(seed * 31 + ch);   // the same sound every time, whichever thread makes it
        var f = wave(new System.Random(seed)); int n = Mathf.Max(1, (int)(secs * SR)); var d = new float[n];
        for (int i = 0; i < n; i++) d[i] = f(i, i / (float)SR);
        float peak = 0.0001f; foreach (var x in d) peak = Mathf.Max(peak, Mathf.Abs(x));
        for (int i = 0; i < n; i++) d[i] /= peak;
        return d;
    }

    // one-pole low-pass filtered noise (loopable when its ends are cross-faded)
    public static AudioClip Noise(string name, float secs, float gain, float cutoff) => Make(name, secs, r =>
    {
        float a = Mathf.Exp(-2f * Mathf.PI * cutoff / SR), y = 0f;
        var raw = new float[Mathf.Max(1, (int)(secs * SR))];
        for (int i = 0; i < raw.Length; i++) { y = a * y + (1 - a) * Rn(r); raw[i] = y; }
        int fade = Mathf.Min(SR / 10, raw.Length);
        return (i, t) => { float v = raw[i]; if (i < fade) v = Mathf.Lerp(raw[raw.Length - fade + i], v, i / (float)fade); return v * gain; };
    });

    // a gunshot: the supersonic crack and muzzle blast are a sharp broadband impulse with a fast decay, then a low "boom" and street reverb tail
    public static AudioClip Gunshot(string cal)
    {
        if (shots.TryGetValue(cal, out var ready) && ready) return ready;
        float boom = cal == "9mm" ? 140f : cal == "12ga" ? 90f : cal == "338" ? 70f : 110f, crack = cal == "9mm" ? 0.6f : 1f, tail = cal == "338" ? 1.4f : 0.9f;
        var c = Make("shot_" + cal, tail, r =>
        {
            float lp = 0f;
            return (i, t) =>
            {
                float n = Rn(r); lp += (n - lp) * 0.35f;
                float imp = (n * crack * Mathf.Exp(-t * 90f)) + lp * Mathf.Exp(-t * 25f) * 1.2f;
                float low = Mathf.Sin(2 * Mathf.PI * boom * t * (1f - t * 0.5f)) * Mathf.Exp(-t * 18f) * 0.9f;
                float rev = lp * 0.25f * Mathf.Exp(-t * 4f) * (1f + 0.5f * Mathf.Sin(t * 40f));
                return imp + low + rev;
            };
        });
        if (c) shots[cal] = c; return c;
    }
    public static AudioClip Thunder() => Make("thunder", 5f, r => { float lp = 0f, lp2 = 0f; return (i, t) => { lp += (Rn(r) - lp) * 0.02f; lp2 += (lp - lp2) * 0.05f; return lp2 * (Mathf.Exp(-t * 0.8f) * (1f + Mathf.Sin(t * 7f) * 0.5f)) * Mathf.Clamp01(t * 6f); }; });
    public static AudioClip Explosion() => Make("explosion", 3f, r => { float lp = 0f; return (i, t) => { lp += (Rn(r) - lp) * Mathf.Lerp(0.6f, 0.03f, Mathf.Clamp01(t * 2f)); return lp * Mathf.Exp(-t * 1.6f) + Mathf.Sin(2 * Mathf.PI * 45f * t) * Mathf.Exp(-t * 3f); }; });
    public static AudioClip Crash() => Make("crash", 0.8f, r => { float lp = 0f; return (i, t) => { lp += (Rn(r) - lp) * 0.3f; float ring = Mathf.Sin(2 * Mathf.PI * 820f * t) * 0.3f + Mathf.Sin(2 * Mathf.PI * 1430f * t) * 0.2f; return (lp + ring * Rn(r) * 0.5f) * Mathf.Exp(-t * 7f) + Mathf.Sin(2 * Mathf.PI * 70f * t) * Mathf.Exp(-t * 12f); }; });
    public static AudioClip Thud() => Make("thud", 0.25f, r => (i, t) => Mathf.Sin(2 * Mathf.PI * 95f * t) * Mathf.Exp(-t * 25f) + Rn(r) * 0.2f * Mathf.Exp(-t * 40f));
    public static AudioClip Step() => Make("step", 0.12f, r => { float lp = 0f; return (i, t) => { lp += (Rn(r) - lp) * 0.25f; return lp * Mathf.Exp(-t * 45f); }; });
    public static AudioClip Click() => Make("click", 0.05f, r => (i, t) => Rn(r) * Mathf.Exp(-t * 200f) + Mathf.Sin(2 * Mathf.PI * 2400f * t) * Mathf.Exp(-t * 150f));
    public static AudioClip Reload() => Make("reload", 0.5f, r => (i, t) => { float a = t < 0.05f ? Mathf.Exp(-t * 120f) : t > 0.3f ? Mathf.Exp(-(t - 0.3f) * 90f) : 0f; return Rn(r) * a + Mathf.Sin(2 * Mathf.PI * 1800f * t) * a * 0.5f; });
    // gun handling: a catch and a scrape, a hollow slide ending in a knock, steel drawn back and let go, a case on the pavement
    public static AudioClip MagOut() => Make("magout", 0.22f, r => { float lp = 0f; return (i, t) => { lp += (Rn(r) - lp) * 0.35f; return (Rn(r) * 0.8f + Mathf.Sin(2 * Mathf.PI * 2100f * t)) * Mathf.Exp(-t * 260f) + lp * 0.5f * Mathf.Exp(-Mathf.Pow((t - 0.07f) / 0.04f, 2f)); }; });
    public static AudioClip MagIn() => Make("magin", 0.26f, r => { float lp = 0f; return (i, t) => { lp += (Rn(r) - lp) * 0.3f; float k = t - 0.05f, a = k > 0f ? Mathf.Exp(-k * 95f) : 0f; return lp * 0.35f * Mathf.Clamp01(t * 30f) * (k < 0f ? 1f : 0f) + a * (Rn(r) * 0.7f + Mathf.Sin(2 * Mathf.PI * 320f * k) * 0.9f + Mathf.Sin(2 * Mathf.PI * 1650f * k) * 0.35f); }; });
    public static AudioClip Rack() => Make("rack", 0.34f, r => { float lp = 0f; return (i, t) => { lp += (Rn(r) - lp) * 0.5f; float K(float at, float d) { float x = t - at; return x > 0f ? Mathf.Exp(-x * d) : 0f; } return lp * 0.45f * Mathf.Exp(-Mathf.Pow((t - 0.05f) / 0.035f, 2f)) + K(0.09f, 150f) * (Rn(r) * 0.6f + Mathf.Sin(2 * Mathf.PI * 1250f * t) * 0.5f) + K(0.19f, 110f) * (Rn(r) + Mathf.Sin(2 * Mathf.PI * 880f * t) * 0.8f + Mathf.Sin(2 * Mathf.PI * 2350f * t) * 0.4f); }; });
    public static AudioClip Tinkle() => Make("tinkle", 0.30f, r => (i, t) => (Mathf.Sin(2 * Mathf.PI * 4650f * t) + 0.7f * Mathf.Sin(2 * Mathf.PI * 6900f * t) + 0.4f * Mathf.Sin(2 * Mathf.PI * 8800f * t)) * (Mathf.Exp(-t * 28f) + (t > 0.11f ? 0.5f * Mathf.Exp(-(t - 0.11f) * 34f) : 0f)));
    // car horn: two tones a major third apart (about 400 and 500 Hz), rich in harmonics
    public static AudioClip Horn() => Make("horn", 1f, r => (i, t) => { float s = 0f; for (int h = 1; h < 6; h++) s += (Mathf.Sin(2 * Mathf.PI * 410f * h * t) + Mathf.Sin(2 * Mathf.PI * 512f * h * t)) / h; return s; });
    // siren: a wail sweeping 650-1500 Hz over 4 s (loop)
    public static AudioClip Siren() => Make("siren", 4f, r => { float ph = 0f; return (i, t) => { float f = 650f + 850f * (0.5f - 0.5f * Mathf.Cos(2 * Mathf.PI * t / 4f)); ph += 2 * Mathf.PI * f / SR; float s = Mathf.Sin(ph); return Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.5f); }; });
    // engine: firing pulses of a four-cylinder (2 per crankshaft revolution) at a base of 30 Hz; pitch is raised with rpm at runtime
    public static AudioClip Engine() => Make("engine", 1f, r => { float lp = 0f; return (i, t) => { float f = 30f; float ph = t * f; float pulse = Mathf.Exp(-(ph % 1f) * 6f); lp += (Rn(r) - lp) * 0.1f; return pulse * 0.8f + Mathf.Sin(2 * Mathf.PI * f * 0.5f * t) * 0.4f + Mathf.Sin(2 * Mathf.PI * f * 2f * t) * 0.15f + lp * 0.25f; }; });
    // an electric drive's whine: the inverter/gear tone (~700 Hz at the clip's pitch 1) with harmonics, plus a little tyre hiss
    public static AudioClip Motor() => Make("motor", 1f, r => { float lp = 0f; return (i, t) => { lp += (Rn(r) - lp) * 0.05f; return Mathf.Sin(2 * Mathf.PI * 700f * t) * 0.35f + Mathf.Sin(2 * Mathf.PI * 1400f * t) * 0.12f + Mathf.Sin(2 * Mathf.PI * 2100f * t) * 0.05f + lp * 0.3f; }; });
    public static AudioClip Skid() => Noise("skid", 2f, 1f, 2500f);
    public static AudioClip Wind() => Noise("wind", 3f, 1f, 400f);
    public static AudioClip City() => Noise("city", 6f, 1f, 220f);
    public static AudioClip Rotor() => Make("rotor", 1f, r => (i, t) => { float ph = (t * 22f) % 1f; return Mathf.Exp(-ph * 9f) * Rn(r) * 0.8f + Mathf.Sin(2 * Mathf.PI * 22f * t) * 0.5f; });
    public static AudioClip Scream() => Make("scream", 1.1f, r => { float ph = 0f; return (i, t) => { float f = 700f + 180f * Mathf.Sin(t * 30f) - t * 120f; ph += 2 * Mathf.PI * f / SR; float env = Mathf.Clamp01(t * 12f) * Mathf.Clamp01((1.1f - t) * 4f); return (Mathf.Sin(ph) + 0.4f * Mathf.Sin(2 * ph) + 0.2f * Rn(r)) * env; }; });

    // One-shot sounds take turns on a fixed set of sources (each used to make and destroy its own object, which in a gunfight meant hundreds a second).
    class Voice { public GameObject go; public AudioSource s; public double until; }
    static readonly List<Voice> voices = new List<Voice>(); static Transform root; const int VOICES = 48;
    static AudioSource Take(AudioClip clip, Vector3 p, float secs)
    {
        double now = AudioSettings.dspTime; Voice v = null, soonest = null;
        for (int i = voices.Count - 1; i >= 0; i--)
        {
            var x = voices[i]; if (!x.go) { voices.RemoveAt(i); continue; }
            if (now >= x.until) { v = x; break; }
            if (soonest == null || x.until < soonest.until) soonest = x;
        }
        if (v == null && voices.Count >= VOICES) v = soonest;   // all busy: the one that is nearly over gives way
        if (v == null)
        {
            if (!root) root = new GameObject("Sounds").transform;
            v = new Voice { go = new GameObject("sfx") }; v.go.transform.SetParent(root, false); v.go.SetActive(false);
            v.s = v.go.AddComponent<AudioSource>(); v.s.playOnAwake = false; v.s.rolloffMode = AudioRolloffMode.Logarithmic; voices.Add(v);
        }
        v.go.SetActive(false); v.go.transform.position = p; v.s.clip = clip; v.go.SetActive(true);   // switched off while it moves, or the jump would be heard as Doppler shift
        v.until = now + secs; return v.s;
    }
    // a 3D one-shot at a point, delayed by the travel time of sound
    public static void At(AudioClip clip, Vector3 p, float vol = 1f, float pitch = 1f, float minDist = 2f, float maxDist = 400f)
    {
        if (!clip) return;
        var lis = GameKit.Cam;
        float delay = lis ? Vector3.Distance(lis.transform.position, p) / Atmosphere.SpeedOfSound : 0f;
        var s = Take(clip, p, clip.length / Mathf.Max(0.1f, pitch) + delay + 0.1f); s.volume = vol; s.pitch = pitch; s.spatialBlend = 1f;
        s.minDistance = minDist; s.maxDistance = maxDist; s.dopplerLevel = 1f;
        s.PlayDelayed(delay);
    }
    public static void Play2D(AudioClip clip, float vol = 1f, float delay = 0f)
    {
        if (!clip) return;
        var s = Take(clip, Vector3.zero, clip.length + delay + 0.1f); s.volume = vol; s.pitch = 1f; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.PlayDelayed(delay);
    }
    public static AudioSource Loop(GameObject on, AudioClip clip, float vol, float minDist = 3f, float maxDist = 150f)
    {
        var s = on.AddComponent<AudioSource>(); s.clip = clip; s.loop = true; s.volume = vol; s.spatialBlend = 1f;
        s.rolloffMode = AudioRolloffMode.Logarithmic; s.minDistance = minDist; s.maxDistance = maxDist; s.dopplerLevel = 1f; s.velocityUpdateMode = AudioVelocityUpdateMode.Dynamic;   // (left to itself, a source on a physics body is looked after in every physics step)
        s.time = Random.Range(0f, clip.length * 0.9f); s.Play();
        return s;
    }
}
