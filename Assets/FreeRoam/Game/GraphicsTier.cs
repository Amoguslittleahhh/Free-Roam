using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Picks render settings for the machine. Integrated GPUs (Intel Arc/Iris/UHD, AMD Radeon 7xxM/8xxM) share system memory
// (~120 GB/s against 400+ on a dedicated card), so pixels are the expensive part: render fewer of them and upscale with FSR,
// keep shadows to two cascades, and show a little less traffic. A real-time reflection probe follows the camera so car paint,
// glass and wet roads reflect the actual sky and street (refreshed one face at a time, a few times a second).
public class GraphicsTier : MonoBehaviour
{
    public static bool Integrated;
    static RenderPipelineAsset prevQuality; static bool changedPipeline;
    ReflectionProbe probe; float nextProbe;

    public static void Apply()
    {
        string n = SystemInfo.graphicsDeviceName.ToLowerInvariant();
        // integrated: Intel Iris/UHD/Arc Graphics (laptop Arc 130T/140T/140V), AMD Radeon xxxM / "Radeon Graphics"; not dedicated Arc A/B cards (A770, B580)
        bool dedicatedArc = System.Text.RegularExpressions.Regex.IsMatch(n, @"arc\(tm\) [ab]\d{3}") || System.Text.RegularExpressions.Regex.IsMatch(n, @"arc [ab]\d{3}");
        Integrated = !dedicatedArc && (n.Contains("intel") || n.Contains("iris") || n.Contains("uhd") || (n.Contains("radeon") && (n.Contains("graphics") || n.Contains("780m") || n.Contains("880m") || n.Contains("890m"))));
        // work on a copy of the pipeline asset, so these per-machine choices never get saved into the project or a build
        var src = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        UniversalRenderPipelineAsset urp = null;
        if (src != null)
        {
            prevQuality = QualitySettings.renderPipeline; changedPipeline = true;
            urp = Object.Instantiate(src); urp.name = src.name + " (runtime)";
            QualitySettings.renderPipeline = urp;
        }
        if (urp != null)
        {
            urp.renderScale = Integrated ? 0.7f : 1f;
            urp.upscalingFilter = Integrated ? UpscalingFilterSelection.FSR : UpscalingFilterSelection.Auto;
            urp.fsrOverrideSharpness = true; urp.fsrSharpness = 0.85f;
            urp.shadowDistance = Integrated ? 70f : 120f;
            urp.shadowCascadeCount = Integrated ? 2 : 4;
            urp.mainLightShadowmapResolution = 2048;
            urp.msaaSampleCount = 1;
        }
        QualitySettings.meshLodThreshold = Integrated ? 6f : 4f;
        if (Integrated) { Traffic.Target = 26; Peds.Target = 36; }
        var cam = Camera.main;
        if (cam)
        {
            var d = cam.GetUniversalAdditionalCameraData();
            d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = Integrated ? AntialiasingQuality.Low : AntialiasingQuality.High;
            cam.farClipPlane = Integrated ? 900f : 1500f;
            cam.gameObject.AddComponent<GraphicsTier>();
        }
    }

    void Start()
    {
        var go = new GameObject("ReflectionProbe"); go.transform.SetParent(transform, false);
        probe = go.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
        probe.resolution = Integrated ? 128 : 256; probe.size = new Vector3(2000f, 600f, 2000f); probe.boxProjection = false;
        probe.hdr = true; probe.clearFlags = ReflectionProbeClearFlags.Skybox; probe.farClipPlane = 400f; probe.shadowDistance = 0f;
        probe.importance = 1; probe.intensity = 1f;
    }

    void OnDestroy() { if (changedPipeline) { QualitySettings.renderPipeline = prevQuality; changedPipeline = false; } }   // back to the project's own asset when play ends

    void LateUpdate()
    {
        if (probe == null) return;
        probe.transform.position = transform.position + Vector3.up * 1.5f;
        if (Time.unscaledTime > nextProbe) { nextProbe = Time.unscaledTime + (Integrated ? 0.6f : 0.25f); probe.RenderProbe(); }
    }
}
