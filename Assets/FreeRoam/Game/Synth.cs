using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

// Plays the sounds of the game. There are no audio files: every sound is calculated (Life/SoundRecipes, SoundVoices; the list of all of them is Life/SoundList). The samples are made on worker threads as soon as Play starts; only the clip itself
// is made on the main thread, a few a frame while the loading screen is up (Warmup: BuildOne, Count).
// A sound in the world arrives when it would (343 m in a second), loses its high notes on the way, is muffled by a wall in between, and a shot is answered by the street it was fired in.
// Use: Synth.Play(Sounds.crash, where, volume), Synth.Shot / Whip / Impact / Honk for what has a will of its own, Voices.Say for people, EngineVoice for vehicles, SoundScape for everything round about.
// The older way, Synth.At(Synth.Step(), where), goes on working: the clip only says what is meant, the take and the ground under the shoe are chosen here.
public static class Synth
{
    // ---------- making them ----------
    static AudioClip[] clips; static float[][] data; static int[] state; static int built;   // by take (Sound.first + take); state: 0 waiting, 1 being made, 2 ready
    static readonly Dictionary<AudioClip, Sound> of = new Dictionary<AudioClip, Sound>(); static readonly Dictionary<string, AudioClip> plain = new Dictionary<string, AudioClip>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics()
    {   // Domain Reload can be off: statics would keep destroyed objects from the last Play
        clips = null; data = null; state = null; built = 0; of.Clear(); plain.Clear(); voices.Clear(); tails.Clear(); root = null; tailAt = hitAt = -9f; tailP = Vector3.zero; tailNext = 0; earAt = -1; foreach (var s in Sounds.All) s.last = -1;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Prepare()
    {
        if (data != null) return; int n = Sounds.Takes; clips = new AudioClip[n]; var d = data = new float[n][]; var st = state = new int[n]; int[] next = { 0 }; var list = new (Sound s, int k)[n]; foreach (var s in Sounds.All) for (int k = 0; k < s.takes; k++) list[s.first + k] = (s, k);
        void Work() { for (int i; (i = Interlocked.Increment(ref next[0]) - 1) < n;) if (Interlocked.CompareExchange(ref st[i], 1, 0) == 0) { d[i] = Render(list[i].s, list[i].k); Volatile.Write(ref st[i], 2); } }
        for (int w = Mathf.Clamp(SystemInfo.processorCount / 2, 1, 6); w > 0; w--) Task.Run(Work);   // half the processor: the models are being read at the same time
    }
    static float[] Render(Sound s, int k) { try { return s.make(k); } catch (System.Exception e) { Debug.LogException(e); return new float[s.channels * 64]; } }   // (a broken recipe is silence, not a loading screen that never ends)
    public static int Count => Sounds.Takes;
    // one clip on the main thread, those that are ready first; false when all are made
    public static bool BuildOne()
    {
        if (data == null) Prepare(); if (built >= clips.Length) return false; int first = -1; for (int i = 0; i < clips.Length; i++) { if (clips[i]) continue; if (first < 0) first = i; if (Volatile.Read(ref state[i]) == 2) { first = i; break; } } if (first < 0) { built = clips.Length; return false; }
        foreach (var s in Sounds.All) if (first < s.first + s.takes) { Clip(s, first - s.first); return true; } return false;
    }
    public static AudioClip Clip(Sound s, int take)
    {
        if (data == null) Prepare(); int i = s.first + take; var c = clips[i]; if (c) return c; using var span = Hitch.Span("new sound");
        if (Interlocked.CompareExchange(ref state[i], 1, 0) == 0) data[i] = Render(s, take); else for (var w = new SpinWait(); Volatile.Read(ref state[i]) != 2;) w.SpinOnce();   // not begun: made here; begun: waited for
        Volatile.Write(ref state[i], 2); var d = data[i] ?? Render(s, take); data[i] = null; c = AudioClip.Create(s.name, d.Length / s.channels, s.channels, s.sr, false); c.SetData(d, 0); clips[i] = c; of[c] = s; built++; return c;
    }
    public static AudioClip Clip(Sound s) => Clip(s, s.Pick());

    // ---------- by name, as they have always been asked for ----------
    static Sound Gun(string cal) => cal switch { "9mm" => Sounds.shot9, "762" => Sounds.shot762, "12ga" => Sounds.shot12, "338" => Sounds.shot338, "57" => Sounds.shot57, "30" => Sounds.shot30, "120" => Sounds.shot120, _ => Sounds.shot556 };
    public static AudioClip Gunshot(string cal) => Clip(Gun(cal));
    public static AudioClip Thunder() => Clip(Sounds.thunderFar); public static AudioClip Explosion() => Clip(Sounds.explosion); public static AudioClip Crash() => Clip(Sounds.crash); public static AudioClip Thud() => Clip(Sounds.thud); public static AudioClip Step() => Clip(Sounds.stepStone, 0);
    public static AudioClip Click() => Clip(Sounds.click); public static AudioClip Reload() => Clip(Sounds.reload); public static AudioClip MagOut() => Clip(Sounds.magOut); public static AudioClip MagIn() => Clip(Sounds.magIn); public static AudioClip Rack() => Clip(Sounds.rack); public static AudioClip Tinkle() => Clip(Sounds.tinkle);
    public static AudioClip Horn() => Clip(Sounds.hornLong, 1); public static AudioClip Siren() => Clip(Sounds.hiLo); public static AudioClip Engine() => Clip(Sounds.engineLow); public static AudioClip Motor() => Clip(Sounds.motorLow); public static AudioClip Skid() => Clip(Sounds.skid); public static AudioClip Wind() => Clip(Sounds.wind); public static AudioClip City() => Clip(Sounds.city);
    public static AudioClip Rotor() => Clip(Sounds.rotor); public static AudioClip Scream() => Clip(Sounds.scream[0]);
    // a sound of the list by its name; a name that is not in it: noise below 'cutoff', a loop without a seam
    public static AudioClip Noise(string name, float secs, float gain, float cutoff)
    {
        if (Sounds.Named(name) is Sound s) return Clip(s); if (plain.TryGetValue(name, out var c) && c) return c; int sr = Sounds.All[0].sr; var r = new Dsp.Rnd(name.GetHashCode()); var d = Dsp.Loop(Dsp.Run(Dsp.White(ref r, Mathf.Max(64, (int)(secs * sr))), Dsp.Bq.LP(cutoff, 0.7f, sr), true), sr, 0.2f * gain); c = AudioClip.Create(name, d.Length, 1, sr, false); c.SetData(d, 0); return plain[name] = c;
    }

    // ---------- the voices ----------
    // Single sounds take turns on a few sources. When all are busy the faintest gives way, if it is fainter than the new one.
    class Voice { public GameObject go; public Transform t, with; public AudioSource s; public AudioLowPassFilter lp; public double from, until; public float loud; public Vector3 off; }
    const int VOICES = 14, TAILS = 3; static readonly List<Voice> voices = new List<Voice>(), tails = new List<Voice>(); static Transform root;
    static Voice New(string name) { if (!root) root = new GameObject("Sounds").transform; var v = new Voice { go = new GameObject(name) }; v.t = v.go.transform; v.t.SetParent(root, false); v.go.SetActive(false); v.s = v.go.AddComponent<AudioSource>(); v.s.playOnAwake = false; v.s.rolloffMode = AudioRolloffMode.Logarithmic; v.lp = v.go.AddComponent<AudioLowPassFilter>(); v.lp.enabled = false; return v; }
    static Voice Take(float loud)
    {
        double now = AudioSettings.dspTime; Voice weak = null; float least = loud; for (int i = voices.Count - 1; i >= 0; i--)
        {
            var x = voices[i]; if (!x.go) { voices.RemoveAt(i); continue; } if (now >= x.until) return x; float left = x.loud * Mathf.Clamp01((float)((x.until - now) / (x.until - x.from))); if (left < least) { least = left; weak = x; }
        }
        if (voices.Count >= VOICES) return weak; var v = New("sfx"); voices.Add(v); return v;
    }
    static Vector3 ear; static int earAt = -1; public static Vector3 Ear { get { if (earAt != Time.frameCount) { earAt = Time.frameCount; var c = GameKit.Cam; if (c) ear = c.transform.position; } return ear; } }
    // is there a wall between the ear and this spot? (skip: metres before it that do not count, so that a thing does not hide itself)
    public static bool Hidden(Vector3 p, float skip = 0.7f) { Vector3 d = p - Ear; float m = d.magnitude; return m > skip + 2f && Physics.Raycast(ear, d / m, m - skip, 1 << 0, QueryTriggerInteraction.Ignore); }
    // how high a note still gets through this much air
    public static float Clear(float metres) => 22000f * Mathf.Exp(-metres / 150f);

    static Voice Emit(AudioClip clip, Vector3 p, float vol, float pitch, float minDist, float maxDist, float blend = 1f, float wait = 0f, float cut = 0f, Transform with = null, int priority = 128)
    {
        if (!clip || vol <= 0.0005f) return null; float d = blend > 0f ? Vector3.Distance(Ear, p) : 0f, near = Mathf.Lerp(1f, d > minDist ? minDist / d : 1f, blend), loud = vol * near; if (loud < 0.004f) return null;   // nobody would hear it
        var v = Take(loud); if (v == null) return null; Start(v, clip, p, vol, pitch, minDist, maxDist, blend, wait + (blend > 0f ? d / Atmosphere.SpeedOfSound : 0f), cut > 0f ? Mathf.Min(cut, Clear(d)) : Clear(d), with, priority); v.loud = loud; return v;
    }
    static void Start(Voice v, AudioClip clip, Vector3 p, float vol, float pitch, float minDist, float maxDist, float blend, float wait, float cut, Transform with, int priority)
    {
        v.go.SetActive(false); v.t.position = p; v.with = with; if (with) v.off = with.InverseTransformPoint(p); var s = v.s; s.clip = clip; s.volume = vol; s.pitch = pitch; s.spatialBlend = blend; s.minDistance = minDist; s.maxDistance = maxDist; s.dopplerLevel = with || blend < 1f ? 0f : 1f; s.priority = priority; bool dull = cut < 14000f; if (v.lp.enabled != dull) v.lp.enabled = dull; if (dull) v.lp.cutoffFrequency = Mathf.Max(300f, cut);
        v.go.SetActive(true);   // switched off while it moves, or the jump would be heard as Doppler shift
        v.from = AudioSettings.dspTime; v.until = v.from + clip.length / Mathf.Max(0.1f, pitch) + wait + 0.05; if (wait > 0.001f) s.PlayDelayed(wait); else s.Play();
    }
    // sounds that belong to something that moves go with it (SoundScape calls this once a frame)
    public static void Follow() { foreach (var v in voices) if (v.with && v.t) v.t.position = v.with.TransformPoint(v.off); }

    // ---------- playing them ----------
    public static void Play(Sound s, Vector3 p, float vol = 1f, float pitch = 1f, float minDist = 2f, float maxDist = 400f, Transform with = null, int take = -1, float wait = 0f)
    {
        float d = Vector3.Distance(Ear, p); if (vol * Mathf.Min(1f, minDist / Mathf.Max(d, 0.01f)) < 0.006f) return; bool wall = d > 5f && Hidden(p); Emit(Clip(s, take < 0 ? s.Pick() : take), p, wall ? vol * 0.6f : vol, pitch, minDist, maxDist, 1f, wait, wall ? 1500f : 0f, with);
    }
    public static void Play2D(Sound s, float vol = 1f, float pitch = 1f, float wait = 0f, int take = -1) => Emit(Clip(s, take < 0 ? s.Pick() : take), Vector3.zero, vol, pitch, 1f, 10f, 0f, wait);
    // a sound at a point, by its clip. What the clip stands for decides the rest: a shot, a step, a horn, a door are played as such
    public static void At(AudioClip clip, Vector3 p, float vol = 1f, float pitch = 1f, float minDist = 2f, float maxDist = 400f)
    {
        if (!clip) return; if (!of.TryGetValue(clip, out var s)) { Emit(clip, p, vol, pitch, minDist, maxDist); return; }
        if (s.gun) { Shot(s, clip, p, vol, pitch); return; }
        if (s == Sounds.stepStone) { SoundScape.Step(p, vol, pitch, minDist); return; }
        if (s == Sounds.hornLong) { bool tap = pitch > 1.4f; Honk(VehicleAt(p), p, tap, vol, tap ? pitch / 1.6f : pitch); return; }   // (a short press used to be the long horn played fast, at 1.6)
        if (s == Sounds.rack && pitch < 0.6f) { Play(Sounds.busDoor, p, vol, 1f, 4f, 60f); return; }                                     // (the door of a bus was a gun's bolt played slowly)
        if (s == Sounds.thud && Mathf.Abs(pitch - 1.3f) < 0.01f) { Play(Sounds.doorShut, p, vol, Random.Range(0.95f, 1.05f), 3f, 80f); return; }   // (the door of a taxi: a quick thud)
        if (s == Sounds.tinkle && Mathf.Abs(pitch - 0.30f) < 0.005f) { Play(Sounds.doorBeeps, p, vol * 0.5f, 1f, 3f, 40f); return; }                // (the doors of a train about to close: a tinkle played very slowly)
        if (s == Sounds.crash && vol > 0.45f) { Play(Sounds.bigCrash, p, vol, pitch, 6f, 500f); return; }
        if (s == Sounds.explosion) { Boom(clip, p, vol, pitch); return; }
        bool wall = (p - Ear).sqrMagnitude > 49f && vol * minDist > 0.3f && Hidden(p); Emit(clip, p, wall ? vol * 0.6f : vol, pitch, minDist, maxDist, 1f, 0f, wall ? 1500f : 0f);
    }
    public static void Play2D(AudioClip clip, float vol = 1f, float delay = 0f)
    {
        if (!clip) return; if (of.TryGetValue(clip, out var s) && s == Sounds.thunderFar && delay * Atmosphere.SpeedOfSound < 1400f) { clip = Clip(Sounds.thunderNear); vol *= 0.8f; }   // lightning close by tears, far away it rolls
        if (s == Sounds.thunderFar || s == Sounds.thunderNear) vol *= Mathf.Lerp(0.35f, 1f, SoundScape.Outside); Emit(clip, Vector3.zero, vol, 1f, 1f, 10f, 0f, delay);
    }
    public static AudioSource Loop(GameObject on, AudioClip clip, float vol, float minDist = 3f, float maxDist = 150f)
    {
        var s = on.AddComponent<AudioSource>(); s.clip = clip; s.loop = true; s.volume = vol; s.spatialBlend = 1f;
        s.rolloffMode = AudioRolloffMode.Logarithmic; s.minDistance = minDist; s.maxDistance = maxDist; s.dopplerLevel = 1f; s.velocityUpdateMode = AudioVelocityUpdateMode.Dynamic;   // (left to itself, a source on a physics body is looked after in every physics step)
        s.time = Random.Range(0f, clip.length * 0.9f); s.Play();
        return s;
    }

    // ---------- shots ----------
    // What one hears of a shot: near by the shot itself, from a few streets away only the dull part of it, in between both; and the answer of the walls round the listener.
    static float tailAt = -9f, hitAt = -9f; static Vector3 tailP; static int tailNext;
    public static void Shot(string cal, Vector3 p, float vol = 1f) { var s = Gun(cal); Shot(s, Clip(s), p, vol, Random.Range(0.96f, 1.04f)); }
    static void Shot(Sound s, AudioClip clip, Vector3 p, float vol, float pitch)
    {
        float d = Vector3.Distance(Ear, p); bool wall = d > 7f && Hidden(p, 1f); float far = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(40f, 220f, d)); if (wall) far = Mathf.Max(far, 0.6f); int big = s == Sounds.shot9 || s == Sounds.shot57 ? 0 : s == Sounds.shot556 || s == Sounds.shot762 ? 1 : 2; bool cannon = s == Sounds.shot30 || s == Sounds.shot120;
        if (far < 0.95f) Emit(clip, p, vol * (1f - far), pitch, cannon ? 22f : 7f, 1500f, 1f, 0f, wall ? 1800f : 0f, null, 20); if (far > 0.05f) Emit(Clip(big == 0 ? Sounds.farSmall : big == 1 ? Sounds.farRifle : Sounds.farBig), p, vol * far * 0.9f, cannon ? pitch * 0.8f : pitch, big == 0 ? 28f : cannon ? 110f : 42f, 2500f, 1f, 0f, wall ? 1100f : 0f, null, 40);
        Tail(p, d, vol * (big == 0 ? 0.40f : big == 1 ? 0.52f : 0.66f), big == 0 ? 1.12f : big == 1 ? 1f : cannon ? 0.68f : 0.84f); if (d < 14f) SoundScape.Duck(vol * (1f - d / 20f));
    }
    // the echo: at most four in a second (between the shots of an automatic they run into each other anyway)
    static void Tail(Vector3 p, float d, float vol, float pitch)
    {
        float now = Time.time; if (d > 170f || now - tailAt < 0.26f && now >= tailAt && (tailP - p).sqrMagnitude < 900f) return; tailAt = now; tailP = p; var s = SoundScape.Indoors ? Sounds.room : SoundScape.Canyon > 0.4f ? Sounds.street : Sounds.open; if (s == Sounds.open) vol *= 0.75f;
        while (tails.Count < TAILS) tails.Add(New("echo")); tailNext = (tailNext + 1) % TAILS; var v = tails[tailNext]; if (!v.go) tails[tailNext] = v = New("echo"); bool own = d < 7f; Start(v, Clip(s), p, vol, pitch * Random.Range(0.96f, 1.04f), 22f, 900f, own ? 0.25f : 0.85f, d / Atmosphere.SpeedOfSound + 0.012f, Clear(d * 1.5f), null, 60);
    }
    static void Boom(AudioClip clip, Vector3 p, float vol, float pitch)
    {
        float d = Vector3.Distance(Ear, p); bool wall = Hidden(p, 2f); Emit(clip, p, vol, pitch * Random.Range(0.92f, 1.05f), 22f, 2500f, 1f, 0f, wall ? 1300f : 0f, null, 10); if (d > 60f) Emit(Clip(Sounds.farBig), p, vol * 0.8f, 0.6f, 60f, 2500f, 1f, 0f, 0f, null, 30); Tail(p, Mathf.Min(d, 165f), vol * 0.8f, 0.62f); if (d < 60f) SoundScape.Duck(1f - d / 80f);
    }
    // a round that passes close to the ear: fired at 'from' towards 'to', never called for the player's own. v0 and bc: its speed at the muzzle and how well it keeps it (GunDef)
    public static void Pass(Vector3 from, Vector3 to, float v0, float bc)
    {
        Vector3 dir = to - from; float m = dir.magnitude; if (m < 1f) return; dir /= m; float t = Vector3.Dot(Ear - from, dir); if (t < 9f || t > 320f) return; Vector3 at = from + dir * t; float miss = Vector3.Distance(at, ear); if (miss > 6f || Physics.Raycast(from, dir, t - 0.5f, 1 << 0, QueryTriggerInteraction.Ignore)) return;
        float v = v0 * Mathf.Exp(-t * 0.00012f / Mathf.Max(bc, 0.02f)), c = Atmosphere.SpeedOfSound; float when = t / Mathf.Max(100f, (v + v0) * 0.5f), vol = Mathf.Clamp01(1.3f - miss * 0.16f); at += Random.insideUnitSphere * 0.3f;
        if (v > c * 1.03f) Emit(Clip(Sounds.whip), at, vol * 0.62f, Random.Range(0.92f, 1.1f), 2.2f, 60f, 0.9f, when, 0f, null, 30); else Emit(Clip(Sounds.whizz), at, vol * 0.32f, Random.Range(0.9f, 1.15f), 1.6f, 40f, 0.9f, when, 0f, null, 50);
    }

    // ---------- what is hit ----------
    public enum On { Stone, Metal, Glass, Body, Earth, Ricochet }
    public static void Impact(On on, Vector3 p, float vol = 1f)
    {
        float now = Time.time; if (now - hitAt < 0.018f && now >= hitAt) return; hitAt = now;   // (nine pellets are one noise)
        var s = on == On.Metal ? Sounds.metal : on == On.Glass ? Sounds.glass : on == On.Body ? Sounds.flesh : on == On.Earth ? Sounds.earth : on == On.Ricochet ? Sounds.ricochet : Sounds.stone; Play(s, p, vol * (on == On.Ricochet ? 0.32f : on == On.Body ? 0.55f : on == On.Glass ? 0.6f : 0.5f), Random.Range(0.88f, 1.14f), 3.5f, 160f);
    }
    // a bullet struck something that does not move: what is it made of here?
    public static On Ground(Vector3 p, Vector3 n)
    {
        var steel = VehicleAt(p, 5f); if (steel && steel.S.mass > 20000f) return On.Metal;   // armour
        if (n.y > 0.7f) { if (Interiors.Inside != null) return On.Stone; return SoundScape.Grass(p) ? On.Earth : On.Stone; } var b = global::City.BlockAt(p.x, p.z); if (b?.area != null && Interiors.Inside == null && p.y > 1f && Mathf.Abs(n.y) < 0.2f && (b.area.look == global::City.Look.Towers || b.area.look == global::City.Look.Business) && b.kind == global::City.Kind.Buildings && Random.value < 0.6f) return On.Glass; return On.Stone;   // the towers down town are glass from top to bottom
    }

    // ---------- vehicles ----------
    public static Vehicle VehicleAt(Vector3 p, float r = 4f) { Vehicle best = null; float bd = r * r; foreach (var v in Vehicle.All) { if (!v) continue; float d = (v.transform.position - p).sqrMagnitude; if (d < bd) { bd = d; best = v; } } return best; }
    // a horn: each size of car has its own two notes. tap: a short press
    public static void Honk(Vehicle v, Vector3 p, bool tap, float vol = 0.7f, float pitch = 1f)
    {
        int k = !v ? 1 : v.type switch { Vehicle.Type.Hatch => 0, Vehicle.Type.SUV => 2, Vehicle.Type.Van => 2, Vehicle.Type.Sports => 3, Vehicle.Type.Bus => 4, Vehicle.Type.BusTall => 4, _ => v.S.mass > 7000f ? 5 : 1 }; bool wall = Hidden(p, 3f); Emit(Clip(tap ? Sounds.hornTap : Sounds.hornLong, k), p, vol * (wall ? 0.45f : 0.75f), pitch, k >= 4 ? 11f : 8f, 400f, 1f, 0f, wall ? 1600f : 0f, v ? v.transform : null, 90);
    }
    public static void Honk(Vehicle v, bool tap, float vol = 0.7f) { if (v) Honk(v, v.transform.position + Vector3.up * 0.8f, tap, vol); }
}
