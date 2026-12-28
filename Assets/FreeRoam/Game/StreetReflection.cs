using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// What car paint, glass and puddles mirror: a small cube picture of the sky and street around the camera, redrawn one side at a time by an ordinary camera.
// (Unity's own real-time reflection probes are not used: in this version they crashed the Direct3D 12 driver twice, once as a GPU hang and once while allocating.)
public class StreetReflection : MonoBehaviour
{
    static readonly Vector3[] fwd = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
    static readonly Vector3[] up = { Vector3.up, Vector3.up, Vector3.back, Vector3.forward, Vector3.up, Vector3.up };
    Material sane; Camera cam; RenderTexture face, flip, work, shown; int side, wait, size; Transform eye; Vector3 at; float nextRound;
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
        sane = new Material(Resources.Load<Shader>("Shaders/SaneCopy")); face = Make(false, 24); flip = Make(false, 0); work = Make(true, 0); shown = Make(true, 0);
        var go = new GameObject("eye"); go.transform.SetParent(transform, false); cam = go.AddComponent<Camera>(); cam.enabled = false;
        cam.fieldOfView = 90f; cam.aspect = 1f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 450f; cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true; cam.allowMSAA = false; cam.targetTexture = face;
        cam.cullingMask = ~((1 << Human.LAYER) | (1 << Human.RAGDOLL) | (1 << 1));   // no people, no rain (bright streaks next to the eye lit up the whole street)
        var a = cam.GetUniversalAdditionalCameraData(); a.renderShadows = false; a.renderPostProcessing = false; a.requiresColorOption = CameraOverrideOption.Off; a.requiresDepthOption = CameraOverrideOption.Off; a.antialiasing = AntialiasingMode.None;
    }

    int late; float usual;
    void LateUpdate()
    {
        usual = Mathf.Lerp(usual, Mathf.Min(Time.unscaledDeltaTime, 0.1f), 0.05f);
        if (cam == null || eye == null || Time.unscaledTime < nextRound || wait-- > 0) return;
        // not in a frame that has more to do than most anyway: a new car or person, or the physics catching up after a long frame (at most 4 frames later)
        if (late < 4 && (!Budget.Free || Time.unscaledDeltaTime > usual * 1.2f)) { late++; return; }
        if (late < 14 && Pace.GpuMs > Pace.FrameMs * 0.9f) { late++; return; }   // nor while the graphics card is behind already
        late = 0; wait = GraphicsTier.Integrated ? 2 : 0;
        if (side == 0) at = eye.position + Vector3.up * 1.5f;
        using (Hitch.Span("reflection"))
        {
            cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(fwd[side], up[side])); Draw();
            Graphics.Blit(face, flip, sane);   // a cube side is stored top row first; invalid points are left out
            Graphics.CopyTexture(flip, 0, 0, work, side, 0);
            if (++side < 6) return;
            side = 0; work.GenerateMips(); Graphics.CopyTexture(work, shown);   // shown only when all six sides are new
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = shown; Rounds++;
            nextRound = Time.unscaledTime + (GraphicsTier.Integrated ? 0.8f : 0.2f);
        }
    }

    // Drawn without the ambient occlusion, which would have every solid thing drawn once more beforehand.
    void Draw()
    {
        var ao = Occlusion();
        var ur = (GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset)?.scriptableRenderer as UniversalRenderer; var was = ur != null ? ur.depthPrimingMode : DepthPrimingMode.Disabled;   // (this small picture comes out coarser with the depth kept from the first pass)
        if (ao) ao.SetActive(false); if (ur != null) ur.depthPrimingMode = DepthPrimingMode.Disabled;
        bool moved = eye && (eye.position + Vector3.up * 1.5f - at).sqrMagnitude > 4f; if (moved) global::Occlusion.Reveal(true);
        try { cam.Render(); } finally { if (moved) global::Occlusion.Reveal(false); if (ao) ao.SetActive(true); if (ur != null) ur.depthPrimingMode = was; }
    }
    public static ScreenSpaceAmbientOcclusion Occlusion()
    {
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) foreach (var d in urp.rendererDataList) if (d) foreach (var f in d.rendererFeatures) if (f is ScreenSpaceAmbientOcclusion o && o.isActive) return o;
        return null;
    }

    void OnDestroy() { if (RenderSettings.customReflectionTexture == shown) RenderSettings.customReflectionTexture = null; if (sane) Destroy(sane); foreach (var t in new[] { face, flip, work, shown }) if (t) { t.Release(); Destroy(t); } }
}
