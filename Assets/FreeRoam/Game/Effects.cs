using System.Collections.Generic;
using UnityEngine;

// Particle effects built in code: muzzle flash, blood, concrete dust, sparks, bullet holes, smoke, fire and explosions.
public static class Effects
{
    static ParticleSystem blood, dust, sparks, smoke, fire, flash, debris, puff, flare;
    static Material particleMat;
    const int HOLES = 300; static readonly GameObject[] holes = new GameObject[HOLES]; static int nextHole;   // the oldest hole is moved to the newest hit
    static Material holeMat;
    static Light flashLight; static float flashUntil;
    static Transform root;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { blood = dust = sparks = smoke = fire = flash = debris = puff = flare = null; puffs = null; particleMat = holeMat = addMat = null; System.Array.Clear(holes, 0, HOLES); nextHole = 0; flashLight = null; flashUntil = 0f; root = null; }   // Domain Reload can be off: statics would keep destroyed objects from the last Play

    static Material PMat()
    {
        if (particleMat) return particleMat;
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        particleMat = new Material(sh);
        // a soft round sprite
        var tex = GameKit.Tex(64, 64, (x, y) => { float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 32f; float a = Mathf.Clamp01(1f - d); a *= a; return new Color(1, 1, 1, a); }, false);
        particleMat.SetTexture("_BaseMap", tex); particleMat.mainTexture = tex;
        particleMat.SetFloat("_Surface", 1f); particleMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        particleMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); particleMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); particleMat.SetInt("_ZWrite", 0);
        particleMat.renderQueue = 3000;
        return particleMat;
    }

    static ParticleSystem Sys(string n, float life, float size, float grav, bool additive = false, int max = 2000)
    {
        if (root == null) root = new GameObject("Effects").transform;
        var go = new GameObject(n); go.transform.SetParent(root, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.loop = false; m.playOnAwake = false; m.startLifetime = life; m.startSize = size; m.gravityModifier = grav; m.maxParticles = max; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startSpeed = 0f;
        var em = ps.emission; em.enabled = false;
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = additive ? Additive() : PMat();
        var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); col.color = g;
        ps.Play();
        return ps;
    }
    static Material addMat;
    static Material Additive() { if (addMat) return addMat; addMat = new Material(PMat()); addMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One); return addMat; }

    static void Ensure()
    {
        if (blood) return;
        blood = Sys("blood", 0.6f, 0.05f, 1f);
        dust = Sys("dust", 1.2f, 0.12f, 0.15f);
        var sz = dust.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.4f, 1, 2.5f));
        sparks = Sys("sparks", 0.35f, 0.025f, 1f, true);
        smoke = Sys("smoke", 4f, 1.2f, -0.05f, false, 4000);
        var s2 = smoke.sizeOverLifetime; s2.enabled = true; s2.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 3f));
        fire = Sys("fire", 0.7f, 0.9f, -0.4f, true, 3000);
        flash = Sys("flash", 0.05f, 0.25f, 0f, true);
        debris = Sys("debris", 2f, 0.08f, 1f);
        puff = Cloudy(Sys("puff", 2f, 1f, -0.02f, false, 600), false); flare = Cloudy(Sys("flare", 0.3f, 1f, 0f, true, 200), true);
        flashLight = new GameObject("muzzleLight").AddComponent<Light>(); flashLight.type = LightType.Point; flashLight.range = 8f; flashLight.color = new Color(1f, 0.75f, 0.4f); flashLight.intensity = 0f; flashLight.enabled = false; flashLight.transform.SetParent(root, false);
    }

    // the warm-up shows one of each at a hidden spot, so the first shot of the game builds nothing
    public static void Warm(Vector3 p)
    {
        Muzzle(p, Vector3.back, 1f); Blood(p, Vector3.back); Dust(p, Vector3.back, 1f); Sparks(p, Vector3.back); Smoke(p, Vector3.zero, 1f, Color.grey); Fire(p, 1f); Hole(p, Vector3.back, null);
    }

    static void Emit(ParticleSystem ps, Vector3 p, Vector3 v, float size, Color c, float life, int n = 1, float spread = 0f)
    {
        var e = new ParticleSystem.EmitParams { position = p, startSize = size, startColor = c, startLifetime = life, applyShapeToPosition = false };
        for (int i = 0; i < n; i++) { e.velocity = v + Random.insideUnitSphere * spread; ps.Emit(e, 1); }
    }

    public static void Muzzle(Vector3 p, Vector3 dir, float k)
    {
        Ensure();
        Emit(flash, p + dir * 0.05f, dir * 2f, 0.18f * k, new Color(1f, 0.8f, 0.45f), 0.04f, 3, 1.5f);
        Emit(smoke, p, dir * 1.5f, 0.15f * k, new Color(0.8f, 0.8f, 0.8f, 0.25f), 1.2f, 2, 0.3f);
        flashLight.transform.position = p; flashLight.intensity = 3f * k; flashLight.enabled = true; flashUntil = Time.time + 0.03f;
    }
    public static void Tick() { if (flashLight && flashLight.enabled && Time.time > flashUntil) { flashLight.intensity = 0f; flashLight.enabled = false; } }

    // what is hit is heard, too (Synth.Impact)
    public static void Blood(Vector3 p, Vector3 n) { Ensure(); Synth.Impact(Synth.On.Body, p); Emit(blood, p, n * 1.5f, 0.04f, new Color(0.35f, 0.02f, 0.02f), 0.6f, 12, 1.4f); }
    public static void Dust(Vector3 p, Vector3 n, float k) { Ensure(); Synth.Impact(k < 0.75f && Random.value < 0.6f ? Synth.On.Ricochet : Synth.Ground(p, n), p); Emit(dust, p + n * 0.02f, n * 1.2f, 0.12f * k, new Color(0.62f, 0.6f, 0.56f, 0.7f), 1.0f, 6, 0.8f); Emit(debris, p, n * 2.5f, 0.02f, new Color(0.5f, 0.5f, 0.48f), 1f, 4, 2f); }
    public static void Sparks(Vector3 p, Vector3 n, bool sound = true)
    {
        Ensure(); var v = sound ? Synth.VehicleAt(p, 7f) : null; if (sound) Synth.Impact(v && v.S.L < 8f && v.S.mass < 5000f && v.transform.InverseTransformPoint(p).y > v.S.H * 0.68f ? Synth.On.Glass : Synth.On.Metal, p);   // above the belt line of a car: its windows
        Emit(sparks, p, n * 3f, 0.02f, new Color(1f, 0.8f, 0.4f), 0.3f, 10, 4f);
    }
    public static void Smoke(Vector3 p, Vector3 v, float k, Color c) { Ensure(); Emit(smoke, p, v + Vector3.up * 1.2f, 0.6f * k, c, 3f, 1, 0.4f); }
    public static void Fire(Vector3 p, float k) { Ensure(); Emit(fire, p, Vector3.up * 2f, 0.7f * k, new Color(1f, 0.55f, 0.15f), 0.6f, 1, 0.6f); }
    // billowing instead of round: a ragged picture, turned differently every time, that shoots out, is braked by the air and grows
    static ParticleSystem Cloudy(ParticleSystem ps, bool glow)
    {
        var r = ps.GetComponent<ParticleSystemRenderer>(); var m = new Material(glow ? Additive() : PMat()); var t = GameKit.Tex(128, 128, (x, y) =>
        {
            float u = (x - 63.5f) / 64f, v = (y - 63.5f) / 64f, d = Mathf.Sqrt(u * u + v * v), n = 0f, a = 0.5f, f = 2.3f; for (int k = 0; k < 4; k++) { n += a * Mathf.PerlinNoise(u * f + 7.3f * k + 20f, v * f + 3.1f * k + 20f); a *= 0.5f; f *= 2.1f; } float c = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 0.30f, d + (0.5f - n) * 1.1f)); float lit = Mathf.Clamp01(0.62f + v * 0.25f + (n - 0.45f) * 0.9f); return new Color(lit, lit, lit, c * Mathf.Clamp01((1f - d) * 5f));
        }, false); m.SetTexture("_BaseMap", t); m.mainTexture = t; r.sharedMaterial = m; r.maxParticleSize = 3f;
        var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f, 0f, 5f), new Keyframe(0.18f, 0.9f), new Keyframe(1f, 1.55f))); var l = ps.limitVelocityOverLifetime; l.enabled = true; l.limit = 0.5f; l.dampen = glow ? 0.10f : 0.14f; var q = ps.rotationOverLifetime; q.enabled = true; q.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f); return ps;
    }
    static Material puffs; public static Material Puffs { get { if (!puffs) { Ensure(); puffs = puff.GetComponent<ParticleSystemRenderer>().sharedMaterial; var sh = Shader.Find("FreeRoam/Smoke"); if (sh && sh.isSupported) { var t = puffs.GetTexture("_BaseMap"); puffs = new Material(sh) { name = "smoke", renderQueue = 3000 }; puffs.SetTexture("_BaseMap", t); } } return puffs; } }
    static void Billow(ParticleSystem ps, Vector3 p, Vector3 v, float size, Color c, float life) => ps.Emit(new ParticleSystem.EmitParams { position = p, velocity = v, startSize = size, startColor = c, startLifetime = life, rotation = Random.Range(0f, 360f), applyShapeToPosition = false }, 1);
    // a hand grenade: a flash, a burst of dust close to the ground that is gone in two seconds, splinters
    public static void Blast(Vector3 p)
    {
        Ensure(); Emit(flash, p + Vector3.up * 0.3f, Vector3.zero, 5f, new Color(1f, 0.82f, 0.55f), 0.07f, 2); for (int i = 0; i < 9; i++) { Vector3 d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); Billow(flare, p + d * 0.3f, d * Random.Range(4f, 9f), Random.Range(1.2f, 2.2f), new Color(1f, Random.Range(0.45f, 0.65f), 0.22f, 0.9f), Random.Range(0.14f, 0.28f)); }
        for (int i = 0; i < 26; i++) { Vector3 d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * (i < 9 ? 1.5f : 0.35f); float g = Random.Range(0.50f, 0.72f); Billow(puff, p + d * 0.35f, d * Random.Range(4f, 11f), Random.Range(1.3f, 2.3f), new Color(g, g * 0.95f, g * 0.87f, Random.Range(0.55f, 0.8f)), Random.Range(0.9f, 2.0f)); }
        Emit(debris, p, Vector3.up * 5f, 0.05f, new Color(0.16f, 0.15f, 0.14f), 1.4f, 46, 9f); Emit(sparks, p, Vector3.up * 2f, 0.05f, new Color(1f, 0.75f, 0.35f), 0.4f, 24, 14f);
        var l = new GameObject("blast").AddComponent<Light>(); l.transform.position = p + Vector3.up; l.type = LightType.Point; l.range = 22f; l.intensity = 14f; l.color = new Color(1f, 0.65f, 0.35f); Object.Destroy(l.gameObject, 0.09f);
    }
    public static void Explosion(Vector3 p)
    {
        Ensure();
        Emit(fire, p, Vector3.up * 3f, 2.5f, new Color(1f, 0.6f, 0.2f), 0.9f, 40, 7f);
        Emit(smoke, p, Vector3.up * 3f, 2.5f, new Color(0.15f, 0.15f, 0.15f, 0.8f), 5f, 30, 4f);
        Emit(debris, p, Vector3.up * 6f, 0.12f, new Color(0.2f, 0.2f, 0.2f), 3f, 40, 10f);
        var l = new GameObject("blast").AddComponent<Light>(); l.transform.position = p + Vector3.up; l.type = LightType.Point; l.range = 40f; l.intensity = 20f; l.color = new Color(1f, 0.6f, 0.3f);
        Object.Destroy(l.gameObject, 0.25f);
    }

    public static void Hole(Vector3 p, Vector3 n, Transform parent)
    {
        Ensure();
        if (holeMat == null) holeMat = GameKit.Mat(new Color(0.05f, 0.05f, 0.05f), 0.1f, key: "hole");
        var g = holes[nextHole];
        if (!g)
        {   // the first time round, or it went with the car it was in
            holes[nextHole] = g = new GameObject("hole"); g.AddComponent<MeshFilter>().sharedMesh = GameKit.Prim(PrimitiveType.Quad);
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = holeMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        nextHole = (nextHole + 1) % HOLES;
        var t = g.transform; t.SetParent(root, false); t.SetPositionAndRotation(p + n * 0.004f, Quaternion.LookRotation(-n)); t.localScale = Vector3.one * Random.Range(0.025f, 0.04f);
        if (parent && !parent.gameObject.isStatic) t.SetParent(parent, true);
    }
}
