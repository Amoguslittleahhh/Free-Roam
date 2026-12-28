using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Everything the game would otherwise do for the first time in the middle of play, done while the loading screen is up: the models of the cars and people,
// the gun meshes, the sounds, the effects, compiling the code of rare moments (a chase, an explosion), and drawing one of each thing to a small hidden
// picture so the graphics driver has its meshes, textures and shaders ready. Then the streets are filled, one car or person a frame.
// Started by the game:  StartCoroutine(Warmup.Run());   Progress runs from 0 to 1, Done is true at the end (also when a step failed).
public static class Warmup
{
    public static float Progress { get; private set; }
    public static bool Done { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Progress = 0f; Done = false; }

    public static IEnumerator Run(float msPerFrame = 12f)
    {
        if (Done) yield break;
        // after a long frame the physics catches up at 100 steps a second: at most 5 at once (the default of 33 turned one long frame into two), the rest of the lost time is let go
        Time.maximumDeltaTime = 0.05f;
        try
        {
            // models, read in the background
            var cars = new List<string>(Vehicle.Models.Keys); var loads = new List<(ResourceRequest r, string n, bool car)>();
            foreach (var n in Human.Bodies) loads.Add((Resources.LoadAsync<GameObject>("People/" + n), n, false));
            foreach (var n in cars) loads.Add((Resources.LoadAsync<GameObject>("Cars/" + n + "/" + n), n, true));
            for (int i = 0; i < loads.Count; i++)
            {
                var l = loads[i]; while (!l.r.isDone) { Progress = 0.40f * (i + l.r.progress) / loads.Count; yield return null; }
                var g = l.r.asset as GameObject; Try(() => { if (l.car) Vehicle.Preload(l.n, g); else Human.Preload(l.n, g); });
            }
            Progress = 0.40f;

            // guns, sounds, small meshes and the code itself: as much per frame as fits the budget
            var steps = new List<System.Action>();
            foreach (var d in Guns.All) if (!string.IsNullOrEmpty(d.model)) { string id = d.model; steps.Add(() => GunKit.Get(id)); }
            steps.Add(() => GripHolds.Get("Remy", "wheel", true)); steps.Add(Heli.Warm);
            foreach (PrimitiveType t in new[] { PrimitiveType.Quad, PrimitiveType.Cube, PrimitiveType.Sphere, PrimitiveType.Capsule, PrimitiveType.Cylinder }) { var p = t; steps.Add(() => GameKit.Prim(p)); }
            for (int i = 0; i < Synth.Count; i++) steps.Add(() => Synth.BuildOne());
            Compile(steps);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < steps.Count; i++)
            {
                Try(steps[i]);
                if (clock.Elapsed.TotalMilliseconds > msPerFrame) { Progress = 0.40f + 0.25f * i / steps.Count; yield return null; clock.Restart(); }
            }
            Progress = 0.65f;

            // one of each thing drawn once, far below the city
            for (var s = Show(cars); s.MoveNext();) yield return s.Current;
            for (var s = Officer(); s.MoveNext();) yield return s.Current;
            Progress = 0.80f;

            // the streets: one car or person a frame, for at most a few seconds
            Traffic.Rush = true; float until = Time.realtimeSinceStartup + 6f, from = Progress; int quiet = 0, had = -1;
            while (Time.realtimeSinceStartup < until && quiet < 30 && !(Traffic.Full && Peds.Full))
            {
                int have = Vehicle.All.Count + Human.All.Count; quiet = have == had ? quiet + 1 : 0; had = have;
                Progress = Mathf.Min(0.99f, from + 0.19f * have / Mathf.Max(1f, Traffic.Target * 2f + Peds.Target + 12f)); yield return null;
            }
            System.GC.Collect();   // the rubbish of loading, now rather than in the first chase
        }
        finally { Traffic.Rush = false; Progress = 1f; Done = true; }
    }

    // An officer takes each gun in hand once, out of sight: his body and the outline of every stock are measured the first time they are needed (12 ms each, in the middle of the first chase).
    static IEnumerator Officer()
    {
        Human h = null; Arsenal a = null; var at = new Vector3(0f, -300f, 40f);
        try
        {
            Try(() => { var look = Human.RandomLook(); look.cop = true; look.female = false; h = Human.Create(null, at, look, "Warm-up officer"); h.Aiming = true; h.AimPoint = at + Vector3.forward * 20f + Vector3.up * 1.4f; a = new Arsenal(h); });
            yield return null; if (!h) yield break;
            Try(() => { var look = Human.RandomLook(); look.cop = true; look.female = false; look.folk = Human.Folk.Tactical; var t = Human.Create(null, at + Vector3.right * 2f, look, "Warm-up tactical"); t.Aiming = true; t.AimPoint = h.AimPoint; new Arsenal(t).Give(Guns.MP5, 30); Object.Destroy(t.gameObject, 0.5f); }); yield return null;   // the heavy body is measured now, not in the first chase
            foreach (var d in Guns.All)
            {
                if (d.melee || string.IsNullOrEmpty(d.model)) continue;
                Try(() => { a.Give(d, d.mag); a.Select(a.slots.Count - 1); }); yield return null; yield return null;
            }
        }
        finally { if (h) Object.Destroy(h.gameObject); }
    }

    static void Try(System.Action a) { try { a(); } catch (System.Exception e) { Debug.LogException(e); } }

    // Have the methods of the game compiled now. The runtime compiles each one the first time it is called, so the first shot or crash paid for a dozen at once.
    static void Compile(List<System.Action> steps)
    {
#if !ENABLE_IL2CPP
        var types = new List<System.Type> { typeof(Arsenal), typeof(Projectiles), typeof(Effects), typeof(Synth), typeof(Crime), typeof(Cop), typeof(Heli), typeof(Human), typeof(Vehicle), typeof(Driver), typeof(Traffic), typeof(Ped), typeof(Peds), typeof(Pickups), typeof(DeadTimer), typeof(GunKit), typeof(GripHolds), typeof(City), typeof(Player), typeof(Game), typeof(Stats), typeof(SoundScape), typeof(EngineVoice), typeof(Voices), typeof(SoundLimiter), typeof(Exposure), typeof(Talk) };
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
        for (int i = 0; i < types.Count; i++) types.AddRange(types[i].GetNestedTypes(F));   // closures and small helper classes too
        foreach (var t in types)
        {
            if (t.ContainsGenericParameters || t.IsInterface) continue;
            foreach (var m in t.GetMethods(F))
            {
                if (m.IsAbstract || m.ContainsGenericParameters) continue; var h = m.MethodHandle;
                steps.Add(() => { try { h.GetFunctionPointer(); } catch (System.Exception) { } });   // asking for its address is what makes the runtime compile it
            }
        }
#endif
    }

    // Draws each car, person, gun and effect once with a camera of its own into a small picture nobody sees, one a frame.
    static IEnumerator Show(List<string> cars)
    {
        var main = GameKit.Cam; if (!main) yield break;
        var at = new Vector3(0f, -300f, 0f); var stage = new GameObject("Warm-up stage").transform; stage.position = at;
        var rt = new RenderTexture(256, 144, 24, RenderTextureFormat.DefaultHDR);
        var cam = new GameObject("eye").AddComponent<Camera>(); cam.enabled = false; cam.transform.SetParent(stage, false); cam.transform.localPosition = new Vector3(0f, 1.2f, -6f);
        cam.fieldOfView = 60f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 40f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.allowHDR = main.allowHDR; cam.allowMSAA = main.allowMSAA; cam.targetTexture = rt;
        var data = cam.GetUniversalAdditionalCameraData(); data.renderShadows = true; data.renderPostProcessing = false;
        LineRenderer tracer = null;
        try
        {
            int n = cars.Count + Human.Bodies.Length + 2;
            for (int i = 0; i < n; i++)
            {
                GameObject g = null; int k = i;
                Try(() =>
                {
                    if (k < cars.Count + Human.Bodies.Length)
                    {
                        var pf = Resources.Load<GameObject>(k < cars.Count ? "Cars/" + cars[k] + "/" + cars[k] : "People/" + Human.Bodies[k - cars.Count]);
                        if (pf) g = Object.Instantiate(pf, stage, false);
                    }
                    else if (k == n - 2)
                    {   // all the guns side by side
                        g = new GameObject("guns"); g.transform.SetParent(stage, false); float x = -2.1f;
                        foreach (var d in Guns.All) if (!string.IsNullOrEmpty(d.model)) { var t = GunKit.Spawn(d.model, g.transform, out _); t.localPosition = new Vector3(x, 1.2f, -3f); t.localRotation = Quaternion.Euler(0f, 70f, 0f); x += 0.6f; }
                    }
                    else { Effects.Warm(at + Vector3.up); tracer = Projectiles.Warm(at + Vector3.up * 1.5f); }
                });
                if (k == n - 1) yield return null;   // particles are drawn from the frame after they appear
                Try(() => { using (Hitch.Span("warm-up")) cam.Render(); });
                Progress = 0.65f + 0.15f * (i + 1) / n;
                yield return null;
                if (g) Object.Destroy(g);
            }
        }
        finally { Projectiles.Cool(tracer); cam.targetTexture = null; if (rt) { rt.Release(); Object.Destroy(rt); } if (stage) Object.Destroy(stage.gameObject); }
    }
}

// At most one new car or person per frame: whoever wants to make one looks whether this frame is still Free, and tries again next frame if not.
public static class Budget
{
    static int frame = -1;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { frame = -1; }
    public static bool Free => frame != Time.frameCount;
    public static void Use() => frame = Time.frameCount;
}
