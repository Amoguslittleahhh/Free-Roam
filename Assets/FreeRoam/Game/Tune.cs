using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Debug: single picture settings by name, to measure what each costs in the built game ("walk@ssao=0;soft=1" as a scene of PerfBench). An empty string puts the game's own choices back.
public static class Tune
{
    public static float Rain; static float keepScale;
    public static string Set(string opts)
    {
        Rain = 0f; PerfBench.Sight = 0f; keepScale = 0f; GraphicsTier.Upscaler = ""; PerfMarks.Set(false);         GraphicsTier.ApplyQuality(); var p = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (!p) return "no pipeline";
        var ao = Feature(p); if (ao) ao.SetActive(true); if (Object.FindAnyObjectByType<StreetReflection>(FindObjectsInactive.Include) is StreetReflection sr) sr.enabled = true; foreach (var v in Object.FindObjectsByType<Volume>()) v.enabled = true; p.supportsCameraOpaqueTexture = true; p.supportsHDR = true; p.supportsMainLightShadows(true);
        var cam = Camera.main; var d = cam.GetUniversalAdditionalCameraData(); d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cam.cullingMask = ~0; Occlusion.On = true;
        foreach (var r in hidden) if (r) r.enabled = true; hidden.Clear(); foreach (var r in castOff) if (r) r.shadowCastingMode = ShadowCastingMode.On; castOff.Clear(); if (props) props.enabled = true;
        if (cam.allowDynamicResolution) ScalableBufferManager.ResizeBuffers(1f, 1f);
        Pace.Hold = !PerfBench.NoSync; Pace.FreeOn = true; if (!PerfBench.Play) FrameGen.Set(false);
        foreach (var o in (opts ?? "").Split(';'))
        {
            var a = o.Split('='); if (a.Length < 2) continue; float x = float.Parse(a[1], CultureInfo.InvariantCulture); int i = Mathf.RoundToInt(x); bool on = i != 0;
            switch (a[0])
            {
                case "scale": p.renderScale = keepScale = x; break;
                case "up": GraphicsTier.Upscaler = i == 1 ? "Bilinear" : i == 3 ? "FidelityFX Super Resolution 1.0" : i == 4 ? "Spatial-Temporal Post-Processing" : i == 6 ? "FidelityFX Super Resolution 2" : ""; GraphicsTier.ApplyScale(); p.renderScale = keepScale > 0f ? keepScale : p.renderScale; break;
                case "size": FrameGen.Size = new Vector2Int(Mathf.RoundToInt(Screen.width * x), Mathf.RoundToInt(Screen.height * x)); break;
                case "ssao": if (ao) ao.SetActive(on); break;
                case "soft": p.softShadowQuality(i); break;                            // 1 low, 2 medium, 3 high
                case "map": p.mainLightShadowmapResolution = i; break;
                case "casc": p.shadowCascadeCount = i; break;
                case "sdist": p.shadowDistance = x; break;
                case "shadow": p.supportsMainLightShadows(on); break;
                case "aa": d.antialiasing = (AntialiasingMode)i; break;                // 0 none, 1 FXAA, 2 SMAA, 3 TAA
                case "refl": { var s = Object.FindAnyObjectByType<StreetReflection>(); if (s) s.enabled = on; break; }
                case "post": foreach (var v in Object.FindObjectsByType<Volume>()) v.enabled = on; break;
                case "opaque": p.supportsCameraOpaqueTexture = on; break;
                case "hdr": p.supportsHDR = on; break;
                case "prime": if (p.scriptableRenderer is UniversalRenderer u) u.depthPrimingMode = on ? DepthPrimingMode.Auto : DepthPrimingMode.Disabled; break;
                case "lod": QualitySettings.meshLodThreshold = x; break;
                case "far": cam.farClipPlane = PerfBench.Sight = x; break;
                case "hide": Pick(a[1], r => { r.enabled = false; hidden.Add(r); }); if (i == 1) { props = Object.FindAnyObjectByType<PropInstancer>(); if (props) props.enabled = false; } break;   // 1 props, 2 cars, 3 people, 4 the rest of the city
                case "cast": Pick(a[1], r => { if (r.shadowCastingMode == ShadowCastingMode.On) { r.shadowCastingMode = ShadowCastingMode.Off; castOff.Add(r); } }); break;
                case "occ": Occlusion.On = on; break;
                case "drs": cam.allowDynamicResolution = true; ScalableBufferManager.ResizeBuffers(x, x); break;   // resolution without new textures
                case "hold": Pace.Hold = on; break;
                case "crowd": Peds.Target = i; break;
                case "traffic": Traffic.Target = i; break;
                case "free": Pace.FreeOn = on; break;
                case "gen": FrameGen.Set(on); break;
                case "marks": PerfMarks.Set(on); break;
                case "probe": FrameGen.Probe(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../probe_" + PerfBench.Case.Split('@')[0] + "_")), x); break;
                case "genmode": FrameGen.Mode = i; break;
                case "hour": DayNight.Hours = x; break;
                case "rain": Rain = x; break;
                case "vs": QualitySettings.vSyncCount = i; break;
                case "queue": QualitySettings.maxQueuedFrames = i; break;
                case "aniso": QualitySettings.anisotropicFiltering = (AnisotropicFiltering)i; break;
            }
        }
        return opts;
    }
    static readonly List<Renderer> hidden = new List<Renderer>(), castOff = new List<Renderer>(); static PropInstancer props;
    static void Pick(string kind, System.Action<Renderer> f) { foreach (var r in Object.FindObjectsByType<Renderer>()) if (r.enabled && (r.GetComponentInParent<Vehicle>() ? "2" : r.GetComponentInParent<Human>() ? "3" : "4") == kind) f(r); }
    static ScreenSpaceAmbientOcclusion Feature(UniversalRenderPipelineAsset p) { foreach (var r in p.rendererDataList) if (r) foreach (var f in r.rendererFeatures) if (f is ScreenSpaceAmbientOcclusion o) return o; return null; }
    // settings the pipeline asset only shows to the Editor
    static void Field(object o, string n, object v) => typeof(UniversalRenderPipelineAsset).GetField(n, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(o, v);
    public static void softShadowQuality(this UniversalRenderPipelineAsset p, int q) => Field(p, "m_SoftShadowQuality", (SoftShadowQuality)q);
    static void supportsMainLightShadows(this UniversalRenderPipelineAsset p, bool on) => Field(p, "m_MainLightShadowsSupported", on);
}
