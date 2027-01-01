using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Picks render settings for the machine. Integrated GPUs (Intel Arc/Iris/UHD, AMD Radeon 7xxM/8xxM) share system memory
// (~120 GB/s against 400+ on a dedicated card), so pixels are the expensive part: render fewer of them and upscale with FSR,
// keep shadows to two cascades, and show a little less traffic. StreetReflection follows the camera so car paint,
// glass and wet roads reflect the actual sky and street (refreshed one face at a time, a few times a second).
public class GraphicsTier : MonoBehaviour
{
    // worked out at the first question: the city is built before Apply() runs, and in the built game the detail distances of houses and trees were chosen for a card of its own
    public static bool Integrated => integrated ??= Look(); static bool? integrated;
    static bool Look()
    {
        string n = SystemInfo.graphicsDeviceName.ToLowerInvariant();
        // integrated: Intel Iris/UHD/Arc Graphics (laptop Arc 130T/140T/140V), AMD Radeon xxxM / "Radeon Graphics"; not dedicated Arc A/B cards (A770, B580)
        bool dedicatedArc = System.Text.RegularExpressions.Regex.IsMatch(n, @"arc\(tm\) [ab]\d{3}") || System.Text.RegularExpressions.Regex.IsMatch(n, @"arc [ab]\d{3}");
        return !dedicatedArc && (n.Contains("intel") || n.Contains("iris") || n.Contains("uhd") || (n.Contains("radeon") && (n.Contains("graphics") || n.Contains("780m") || n.Contains("880m") || n.Contains("890m"))));
    }
    static RenderPipelineAsset prevQuality; static bool changedPipeline;

    public static void Apply()
    {
        // work on a copy of the pipeline asset, so these per-machine choices never get saved into the project or a build
        var src = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        UniversalRenderPipelineAsset urp = null;
        if (src != null)
        {
            prevQuality = QualitySettings.renderPipeline; changedPipeline = true;
            urp = Object.Instantiate(src); urp.name = src.name + " (runtime)";
            QualitySettings.renderPipeline = urp;
        }
        pipe = urp;
        var cam = Camera.main;
        if (cam)
        {
            var d = cam.GetUniversalAdditionalCameraData();
            d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam.gameObject.AddComponent<GraphicsTier>(); Pace.Create(cam.gameObject); StreetReflection.Create(cam.transform);
        }
    }

    // (scale, shadow distance, cascades, coarser-mesh threshold, far plane, cars, people) of Low, Medium, High, Ultra
    static readonly (float scale, float shadow, int cascades, float lod, float far, int cars, int people)[] levels =
        { (0.58f, 45f, 1, 8f, 700f, 18, 26), (0.70f, 70f, 2, 6f, 900f, 26, 36), (0.85f, 95f, 3, 5f, 1200f, 30, 42), (1f, 120f, 4, 4f, 1500f, 34, 46) };
    static UniversalRenderPipelineAsset pipe;

    // the quality level of the settings page (Auto: Medium on an integrated GPU, Ultra on a dedicated one)
    public static void ApplyQuality()
    {
        int q = GameSettings.Graphics == GameSettings.Quality.Auto ? (Integrated ? 1 : 3) : (int)GameSettings.Graphics - 1; var l = levels[q];
        float scale = GameSettings.RenderScale > 0 ? GameSettings.RenderScale / 100f : l.scale;
        if (pipe != null)
        {
            wanted = scale; ApplyScale(); pipe.fsrOverrideSharpness = true; pipe.fsrSharpness = 0.85f;
            pipe.shadowDistance = Lean > 0 ? Mathf.Min(42f, l.shadow) : l.shadow; pipe.shadowCascadeCount = Lean > 0 ? 1 : l.cascades; pipe.mainLightShadowmapResolution = 2048; pipe.msaaSampleCount = 1;
            // the ambient occlusion has every solid thing drawn once for its depth beforehand: with that depth kept, the costly ground and facade shaders run only for what is really seen (same picture, about 1.5 ms less on the Arc 140T)
            if (pipe.scriptableRenderer is UniversalRenderer ur) ur.depthPrimingMode = DepthPrimingMode.Auto;
        }
        QualitySettings.meshLodThreshold = l.lod; Traffic.Target = l.cars; Peds.Target = l.people;
        var cam = Camera.main; if (cam) { cam.farClipPlane = l.far; cam.GetUniversalAdditionalCameraData().antialiasingQuality = q < 2 ? AntialiasingQuality.Low : AntialiasingQuality.High; }
    }

    // the laptop is hot and its graphics part slowed down: what is missed least is left out. 1: the shading in the corners and the shadows far off; 2: the picture is also enlarged by the quick method (more points, but none remembered from earlier frames), which
    // saves 3 ms of 16 when the chip runs at half speed; 3: a tenth fewer points each way, only while frames are really being missed. Pace decides when
    public static int Lean { get; private set; } static UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion resting; public static void SetLean(int on)
    {
        if (on == Lean) return; bool was2 = Lean > 1, was3 = Lean > 2; Lean = on; if (on > 0) { if (!resting) { resting = StreetReflection.Occlusion(); if (resting) resting.SetActive(false); } } else if (resting) { resting.SetActive(true); resting = null; } if (pipe != null) { var l = levels[Level]; pipe.shadowDistance = on > 0 ? Mathf.Min(42f, l.shadow) : l.shadow; pipe.shadowCascadeCount = on > 0 ? 1 : l.cascades; } if (was2 == on > 1 && was3 != on > 2) { ApplyScale(); Cut(); } if (was2 != on > 1) { ApplyScale(); Cut(); foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>()) if (v.profile && v.profile.TryGet<UnityEngine.Rendering.Universal.Bloom>(out var b)) b.active = on < 2; }
    }
    // How far the camera looks. From a roof, a lift or a helicopter the whole city lies open, and towers must not be cut off in mid-air before the haze has taken them; between the houses the level's own limit is enough, as
    // everything beyond is hidden. In heavy rain and smoke nothing is drawn that the air hides anyway (98 % of it, at 2 / density).
    public static void Reach(float density)
    {
        var cam = GameKit.Cam; if (!cam || cam.farClipPlane < 100f || PerfBench.Sight > 0f) return; float want = Mathf.Lerp(Mathf.Max(levels[Level].far, 1300f), 1750f, Mathf.InverseLerp(9f, 40f, cam.transform.position.y)); want = Mathf.Clamp(Mathf.Min(want, 2f / Mathf.Max(density, 1e-4f)), 200f, 1750f);
        if (Mathf.Abs(want - cam.farClipPlane) > 40f) cam.farClipPlane = Mathf.Round(want / 50f) * 50f;
    }
    static int Level => GameSettings.Graphics == GameSettings.Quality.Auto ? (Integrated ? 1 : 3) : (int)GameSettings.Graphics - 1;

    static float wanted = 1f;
    // Which upscaler rebuilds the picture: "" = Unity's STP, which looks at several frames, each shifted by a part of a point, and so gives far more detail from few points than one that only sharpens a stretched frame (FSR 1: 24.6 dB
    // against a full-size picture at 35 % of the points, STP 31.4, FSR 2 30.1). Intel's XeSS was tried through a bridge of our own and hung the graphics driver (2026-12-28): do not bring it back.
    public static string Upscaler = "";
    public static void ApplyScale()
    {
        if (pipe == null) return; float s = wanted * Pace.Factor; if (Lean > 1) s = Mathf.Max(s, Lean > 2 ? 0.47f : 0.52f); pipe.renderScale = s;
        string u = Upscaler != "" ? Upscaler : Lean > 1 ? "FidelityFX Super Resolution 1.0" : "Spatial-Temporal Post-Processing"; if (pipe.upscalerName != u) { pipe.upscalerName = u; Cut(); }
        if (!hooked) { hooked = true; RenderPipelineManager.beginCameraRendering += Begin; RenderPipelineManager.endCameraRendering += End; }
    }
    // the view jumps: what earlier frames saw is worthless
    public static void Cut() { var c = Camera.main; if (c) c.GetUniversalAdditionalCameraData().resetHistory = true; }
    // only the player's own view is drawn small and rebuilt; the sight, the gun on show and the last step to the screen are drawn at their full size
    static bool hooked; static float kept; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { if (hooked) { RenderPipelineManager.beginCameraRendering -= Begin; RenderPipelineManager.endCameraRendering -= End; } hooked = false; kept = 0f; pipe = null; Upscaler = ""; }
    static void Begin(ScriptableRenderContext c, Camera cam) { if (cam != GameKit.Cam && pipe && kept == 0f && pipe.renderScale != 1f) { kept = pipe.renderScale; pipe.renderScale = 1f; } }
    static void End(ScriptableRenderContext c, Camera cam) { if (kept > 0f && pipe) pipe.renderScale = kept; kept = 0f; }

    void OnDestroy() { SetLean(0); if (changedPipeline) { QualitySettings.renderPipeline = prevQuality; changedPipeline = false; } }   // back to the project's own asset when play ends
}
