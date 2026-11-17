using System.Collections.Generic;
using UnityEngine;

// Every sound is synthesised at start-up (no audio files): engines, tyres, gunshots, sirens, horns, footsteps, rain, thunder, impacts.
// Sources are 3D with logarithmic roll-off and Doppler, and distant events are delayed by the speed of sound.
public static class Synth
{
    const int SR = 44100;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    static System.Random rng = new System.Random(5);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { cache.Clear(); rng = new System.Random(5); }   // Domain Reload can be off: statics would keep destroyed objects from the last Play
    static float Rn() => (float)rng.NextDouble() * 2f - 1f;

    static AudioClip Make(string name, float secs, System.Func<int, float, float> f)
    {
        if (cache.TryGetValue(name, out var c)) return c;
        int n = Mathf.Max(1, (int)(secs * SR)); var d = new float[n];
        for (int i = 0; i < n; i++) d[i] = f(i, i / (float)SR);
        float peak = 0.0001f; foreach (var x in d) peak = Mathf.Max(peak, Mathf.Abs(x));
        for (int i = 0; i < n; i++) d[i] /= peak;
        c = AudioClip.Create(name, n, 1, SR, false); c.SetData(d, 0);
        cache[name] = c; return c;
    }

    // one-pole low-pass filtered noise (loopable when its ends are cross-faded)
    public static AudioClip Noise(string name, float secs, float gain, float cutoff)
    {
        float a = Mathf.Exp(-2f * Mathf.PI * cutoff / SR), y = 0f;
        var raw = new float[(int)(secs * SR)];
        for (int i = 0; i < raw.Length; i++) { y = a * y + (1 - a) * Rn(); raw[i] = y; }
        int fade = SR / 10;
        return Make(name, secs, (i, t) => { float v = raw[i]; if (i < fade) v = Mathf.Lerp(raw[raw.Length - fade + i], v, i / (float)fade); return v * gain; });
    }

    // a gunshot: the supersonic crack and muzzle blast are a sharp broadband impulse with a fast decay, then a low "boom" and street reverb tail
    public static AudioClip Gunshot(string cal)
    {
        float boom = cal == "9mm" ? 140f : cal == "12ga" ? 90f : cal == "338" ? 70f : 110f, crack = cal == "9mm" ? 0.6f : 1f, tail = cal == "338" ? 1.4f : 0.9f;
        float lp = 0f;
        return Make("shot_" + cal, tail, (i, t) =>
        {
            float n = Rn(); lp += (n - lp) * 0.35f;
            float imp = (n * crack * Mathf.Exp(-t * 90f)) + lp * Mathf.Exp(-t * 25f) * 1.2f;
            float low = Mathf.Sin(2 * Mathf.PI * boom * t * (1f - t * 0.5f)) * Mathf.Exp(-t * 18f) * 0.9f;
            float rev = lp * 0.25f * Mathf.Exp(-t * 4f) * (1f + 0.5f * Mathf.Sin(t * 40f));
            return imp + low + rev;
        });
    }
    public static AudioClip Thunder() { float lp = 0f, lp2 = 0f; return Make("thunder", 5f, (i, t) => { lp += (Rn() - lp) * 0.02f; lp2 += (lp - lp2) * 0.05f; return lp2 * (Mathf.Exp(-t * 0.8f) * (1f + Mathf.Sin(t * 7f) * 0.5f)) * Mathf.Clamp01(t * 6f); }); }
    public static AudioClip Explosion() { float lp = 0f; return Make("explosion", 3f, (i, t) => { lp += (Rn() - lp) * Mathf.Lerp(0.6f, 0.03f, Mathf.Clamp01(t * 2f)); return lp * Mathf.Exp(-t * 1.6f) + Mathf.Sin(2 * Mathf.PI * 45f * t) * Mathf.Exp(-t * 3f); }); }
    public static AudioClip Crash() { float lp = 0f; return Make("crash", 0.8f, (i, t) => { lp += (Rn() - lp) * 0.3f; float ring = Mathf.Sin(2 * Mathf.PI * 820f * t) * 0.3f + Mathf.Sin(2 * Mathf.PI * 1430f * t) * 0.2f; return (lp + ring * Rn() * 0.5f) * Mathf.Exp(-t * 7f) + Mathf.Sin(2 * Mathf.PI * 70f * t) * Mathf.Exp(-t * 12f); }); }
    public static AudioClip Thud() => Make("thud", 0.25f, (i, t) => Mathf.Sin(2 * Mathf.PI * 95f * t) * Mathf.Exp(-t * 25f) + Rn() * 0.2f * Mathf.Exp(-t * 40f));
    public static AudioClip Step() { float lp = 0f; return Make("step", 0.12f, (i, t) => { lp += (Rn() - lp) * 0.25f; return lp * Mathf.Exp(-t * 45f); }); }
    public static AudioClip Click() => Make("click", 0.05f, (i, t) => Rn() * Mathf.Exp(-t * 200f) + Mathf.Sin(2 * Mathf.PI * 2400f * t) * Mathf.Exp(-t * 150f));
    public static AudioClip Reload() => Make("reload", 0.5f, (i, t) => { float a = t < 0.05f ? Mathf.Exp(-t * 120f) : t > 0.3f ? Mathf.Exp(-(t - 0.3f) * 90f) : 0f; return Rn() * a + Mathf.Sin(2 * Mathf.PI * 1800f * t) * a * 0.5f; });
    // car horn: two tones a major third apart (about 400 and 500 Hz), rich in harmonics
    public static AudioClip Horn() => Make("horn", 1f, (i, t) => { float s = 0f; for (int h = 1; h < 6; h++) s += (Mathf.Sin(2 * Mathf.PI * 410f * h * t) + Mathf.Sin(2 * Mathf.PI * 512f * h * t)) / h; return s; });
    // siren: a wail sweeping 650-1500 Hz over 4 s (loop)
    public static AudioClip Siren() { float ph = 0f; return Make("siren", 4f, (i, t) => { float f = 650f + 850f * (0.5f - 0.5f * Mathf.Cos(2 * Mathf.PI * t / 4f)); ph += 2 * Mathf.PI * f / SR; float s = Mathf.Sin(ph); return Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.5f); }); }
    // engine: firing pulses of a four-cylinder (2 per crankshaft revolution) at a base of 30 Hz; pitch is raised with rpm at runtime
    public static AudioClip Engine() { float lp = 0f; return Make("engine", 1f, (i, t) => { float f = 30f; float ph = t * f; float pulse = Mathf.Exp(-(ph % 1f) * 6f); lp += (Rn() - lp) * 0.1f; return pulse * 0.8f + Mathf.Sin(2 * Mathf.PI * f * 0.5f * t) * 0.4f + Mathf.Sin(2 * Mathf.PI * f * 2f * t) * 0.15f + lp * 0.25f; }); }
    // an electric drive's whine: the inverter/gear tone (~700 Hz at the clip's pitch 1) with harmonics, plus a little tyre hiss
    public static AudioClip Motor() { float lp = 0f; return Make("motor", 1f, (i, t) => { lp += (Rn() - lp) * 0.05f; return Mathf.Sin(2 * Mathf.PI * 700f * t) * 0.35f + Mathf.Sin(2 * Mathf.PI * 1400f * t) * 0.12f + Mathf.Sin(2 * Mathf.PI * 2100f * t) * 0.05f + lp * 0.3f; }); }
    public static AudioClip Skid() => Noise("skid", 2f, 1f, 2500f);
    public static AudioClip Wind() => Noise("wind", 3f, 1f, 400f);
    public static AudioClip City() => Noise("city", 6f, 1f, 220f);
    public static AudioClip Rotor() => Make("rotor", 1f, (i, t) => { float ph = (t * 22f) % 1f; return Mathf.Exp(-ph * 9f) * Rn() * 0.8f + Mathf.Sin(2 * Mathf.PI * 22f * t) * 0.5f; });
    public static AudioClip Scream() { float ph = 0f; return Make("scream", 1.1f, (i, t) => { float f = 700f + 180f * Mathf.Sin(t * 30f) - t * 120f; ph += 2 * Mathf.PI * f / SR; float env = Mathf.Clamp01(t * 12f) * Mathf.Clamp01((1.1f - t) * 4f); return (Mathf.Sin(ph) + 0.4f * Mathf.Sin(2 * ph) + 0.2f * Rn()) * env; }); }

    static Transform pool;
    // a 3D one-shot at a point; 'delay' lets the caller model the travel time of sound
    public static void At(AudioClip clip, Vector3 p, float vol = 1f, float pitch = 1f, float minDist = 2f, float maxDist = 400f)
    {
        var lis = Camera.main;
        float delay = lis ? Vector3.Distance(lis.transform.position, p) / Atmosphere.SpeedOfSound : 0f;
        var go = new GameObject("sfx"); go.transform.position = p;
        var s = go.AddComponent<AudioSource>(); s.clip = clip; s.volume = vol; s.pitch = pitch; s.spatialBlend = 1f;
        s.rolloffMode = AudioRolloffMode.Logarithmic; s.minDistance = minDist; s.maxDistance = maxDist; s.dopplerLevel = 1f;
        s.PlayDelayed(delay);
        Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + delay + 0.1f);
    }
    public static void Play2D(AudioClip clip, float vol = 1f, float delay = 0f)
    {
        var go = new GameObject("sfx2d"); var s = go.AddComponent<AudioSource>(); s.clip = clip; s.volume = vol; s.spatialBlend = 0f; s.PlayDelayed(delay);
        Object.Destroy(go, clip.length + delay + 0.1f);
    }
    public static AudioSource Loop(GameObject on, AudioClip clip, float vol, float minDist = 3f, float maxDist = 150f)
    {
        var s = on.AddComponent<AudioSource>(); s.clip = clip; s.loop = true; s.volume = vol; s.spatialBlend = 1f;
        s.rolloffMode = AudioRolloffMode.Logarithmic; s.minDistance = minDist; s.maxDistance = maxDist; s.dopplerLevel = 1f;
        s.time = Random.Range(0f, clip.length * 0.9f); s.Play();
        return s;
    }
}
