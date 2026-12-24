using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// What car paint, glass and puddles mirror: a small cube picture of the sky and street around the camera, redrawn one side at a time by an ordinary camera.
// (Unity's own real-time reflection probes are not used: in this version they crashed the Direct3D 12 driver twice, once as a GPU hang and once while allocating.)
public class StreetReflection : MonoBehaviour
{
    static readonly Vector3[] fwd = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
    static readonly Vector3[] up = { Vector3.up, Vector3.up, Vector3.back, Vector3.forward, Vector3.up, Vector3.up };
    Camera cam; RenderTexture face, flip, work, shown; int side, wait, size; Transform eye; Vector3 at; float nextRound;
    public int Rounds;

    public static StreetReflection Create(Transform eye)
    {
        var go = new GameObject("StreetReflection"); if (Game.Root) go.transform.SetParent(Game.Root, false);
        var s = go.AddComponent<StreetReflection>(); s.eye = eye; s.size = GraphicsTier.Integrated ? 128 : 256; return s;
    }

    RenderTexture Make(bool cube, int depth)
    {
        var d = new RenderTextureDescriptor(size, size, RenderTextureFormat.DefaultHDR, depth) { dimension = cube ? TextureDimension.Cube : TextureDimension.Tex2D, useMipMap = cube, autoGenerateMips = false, msaaSamples = 1 };
        var t = new RenderTexture(d) { name = cube ? "street cube" : "street side", filterMode = FilterMode.Trilinear }; t.Create(); return t;
    }

    void Start()
    {
        face = Make(false, 24); flip = Make(false, 0); work = Make(true, 0); shown = Make(true, 0);
        var go = new GameObject("eye"); go.transform.SetParent(transform, false); cam = go.AddComponent<Camera>(); cam.enabled = false;
        cam.fieldOfView = 90f; cam.aspect = 1f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 450f; cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true; cam.allowMSAA = false; cam.targetTexture = face;
        cam.cullingMask = ~((1 << Human.LAYER) | (1 << Human.RAGDOLL) | (1 << 1));   // no people, no rain (bright streaks next to the eye lit up the whole street)
        var a = cam.GetUniversalAdditionalCameraData(); a.renderShadows = false; a.renderPostProcessing = false; a.requiresColorOption = CameraOverrideOption.Off; a.requiresDepthOption = CameraOverrideOption.Off; a.antialiasing = AntialiasingMode.None;
    }

    void LateUpdate()
    {
        if (cam == null || eye == null || Time.unscaledTime < nextRound || wait-- > 0) return;
        wait = GraphicsTier.Integrated ? 2 : 0;
        if (side == 0) at = eye.position + Vector3.up * 1.5f;
        using (Hitch.Span("reflection"))
        {
            cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(fwd[side], up[side])); Draw();
            Graphics.Blit(face, flip, new Vector2(1f, -1f), new Vector2(0f, 1f));   // a cube side is stored top row first
            Graphics.CopyTexture(flip, 0, 0, work, side, 0);
            if (++side < 6) return;
            side = 0; work.GenerateMips(); Graphics.CopyTexture(work, shown);   // shown only when all six sides are new
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = shown; Rounds++;
            nextRound = Time.unscaledTime + (GraphicsTier.Integrated ? 0.8f : 0.2f);
        }
    }

    public static int Dbg = 15; public static double DbgMs; public static int DbgN;
    void Draw()
    {
        bool ao = (Dbg & 1) != 0, lod = (Dbg & 2) != 0, pr = (Dbg & 4) != 0; ssao = null;
        if (ao && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) foreach (var d in urp.rendererDataList) if (d) foreach (var f in d.rendererFeatures) if (f is ScreenSpaceAmbientOcclusion && f.isActive) ssao = f;
        float was = QualitySettings.meshLodThreshold; if (ssao) ssao.SetActive(false); if (lod) QualitySettings.meshLodThreshold = was * 6f;
        if (pr) { cam.cullingMask &= ~(1 << PropInstancer.LAYER); PropInstancer.For(cam, 130f); } else cam.cullingMask |= 1 << PropInstancer.LAYER;
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); try { cam.Render(); } finally { DbgMs += (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; DbgN++; if (ssao) ssao.SetActive(true); if (lod) QualitySettings.meshLodThreshold = was; }
    }
    ScriptableRendererFeature ssao;

    void OnDestroy() { if (RenderSettings.customReflectionTexture == shown) RenderSettings.customReflectionTexture = null; foreach (var t in new[] { face, flip, work, shown }) if (t) { t.Release(); Destroy(t); } }
}
