using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

// Twice the pictures: the game draws a real one at half the rate of the screen, and between every two real ones a picture of the moment in the middle is worked out from both
// (their colours, how far everything was and how it moved). One turn of the game loop = one game step, one real picture, two pictures shown: first the one in the middle, then the real one.
// The interface is drawn on top of both, never warped. Costs one half of a real frame of delay.
public class FrameGen : MonoBehaviour
{
    public static FrameGen I;
    public static bool On => I && I.enabled;
    // at rest: everything stays ready, but only the real pictures are drawn and shown, each for twice as long. (Switching off and on again costs a tenth of a second.)
    public static bool Doubling => On && !I.rest;
    public static bool Rest { get => On && I.rest; set { if (!On || I.rest == value) return; I.rest = value; I.shown = 0; if (value) I.Unhook(); else I.Hook(); Pace.Apply(); } }
    bool rest;
    // the view jumps (another person view, a new start): nothing to work out between these two pictures
    public static void Cut() { GraphicsTier.Cut(); if (I && I.shown > 2) I.shown = 2; }
    public static bool Second => On && I.second;   // now drawing the second of the two pictures
    public static int Mode = 1;                 // debug: 0 = show the older real picture in place of the calculated one, 2 = paint what had to be guessed
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; Mode = 1; Span = 1; Probing = false; }

    public static void Set(bool on) { if (on && !I && GameKit.Cam) I = GameKit.Cam.gameObject.AddComponent<FrameGen>(); if (I && I.enabled != on) I.enabled = on; }
    public static Vector2Int Size;              // debug: of the picture; zero = Share of the screen
    // the pictures have the screen's own size (2880 x 1800 costs 9-12 of the 16 ms, with STP rebuilding them from half the points each way); on still finer screens they stay at 1800 lines and are enlarged with a sharp filter
    static float Share(int height) => GraphicsTier.Integrated ? Mathf.Min(1f, 1800f / height) : 1f;

    Camera main, front; const int RING = 4; readonly RenderTexture[] color = new RenderTexture[RING], move = new RenderTexture[RING]; readonly RTHandle[] handle = new RTHandle[RING], moveH = new RTHandle[RING]; readonly Matrix4x4[] vp = new Matrix4x4[RING], world = new Matrix4x4[RING]; readonly Vector4[] lens = new Vector4[RING];
    RenderTexture way, fieldA, fieldB, ahead; RTHandle wayH; Material showing; ComputeShader make; Material moves; CommandBuffer cmd; int turn; bool second; long shown;
    PlayerLoopSystem before; bool hooked; ScriptableRenderPass pass, look; public static int Span = 1;   // debug: 2 = the middle of the last three pictures, to be compared with the real one in the middle

    void OnEnable()
    {
        I = this; rest = false;
        quiet = Application.GetStackTraceLogType(LogType.Warning); Application.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);   // Unity remarks on the second picture of every frame; finding out where that comes from costs more than the remark
        main = GetComponent<Camera>(); var g = new GameObject("screen"); g.transform.SetParent(transform, false); front = g.AddComponent<Camera>(); front.cullingMask = 0; front.clearFlags = CameraClearFlags.Nothing; front.depth = main.depth + 50; front.allowHDR = false; front.allowMSAA = false; front.useOcclusionCulling = false; front.farClipPlane = 1f;
        var d = front.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false; d.antialiasing = AntialiasingMode.None; d.requiresColorOption = d.requiresDepthOption = CameraOverrideOption.Off;
        pass = new Show(this); look = new Look(this); make = Resources.Load<ComputeShader>("Shaders/FrameGen"); moves = new Material(Shader.Find("FreeRoam/FrameGenMove")); showing = new Material(Shader.Find("FreeRoam/FrameGenShow")); cmd = new CommandBuffer { name = "frame between" }; RenderPipelineManager.beginCameraRendering += Begin; RenderPipelineManager.endCameraRendering += End; shown = 0; Hook(); Pace.Apply();
    }
    StackTraceLogType quiet;
    void OnDisable()
    {
        Application.SetStackTraceLogType(LogType.Warning, quiet);
        Unhook(); RenderPipelineManager.beginCameraRendering -= Begin; RenderPipelineManager.endCameraRendering -= End; if (main) { main.targetTexture = null; main.enabled = true; } if (front) Destroy(front.gameObject);
        Free(); if (moves) Destroy(moves); if (showing) Destroy(showing); cmd?.Dispose(); cmd = null; Pace.Apply();
    }

    // ---- the loop: a second round of drawing and showing after the first ----
    struct Between { } struct After { }
    void Hook()
    {
        before = PlayerLoop.GetCurrentPlayerLoop(); var loop = before; loop.subSystemList = (PlayerLoopSystem[])before.subSystemList.Clone();
        for (int i = 0; i < loop.subSystemList.Length; i++)
        {
            if (loop.subSystemList[i].type != typeof(PostLateUpdate)) continue; var l = new List<PlayerLoopSystem>(loop.subSystemList[i].subSystemList); int draw = l.FindIndex(x => x.type == typeof(PostLateUpdate.FinishFrameRendering)), show = l.FindIndex(x => x.type == typeof(PostLateUpdate.PresentAfterDraw)); if (draw < 0 || show < 0) return;
            l.InsertRange(show + 1, new[] { new PlayerLoopSystem { type = typeof(Between), updateDelegate = Middle }, l[draw], l[show], new PlayerLoopSystem { type = typeof(After), updateDelegate = Done } }); loop.subSystemList[i].subSystemList = l.ToArray(); hooked = true;
        }
        if (hooked) PlayerLoop.SetPlayerLoop(loop);
    }
    void Unhook() { Wake(); if (hooked) PlayerLoop.SetPlayerLoop(before); hooked = false; second = false; }
    // every other camera (the sight, the gun shop's) has been drawn already: only the screen is drawn again
    Camera[] others = new Camera[8]; int asleep;
    void Middle() { second = true; if (others.Length < Camera.allCamerasCount) others = new Camera[Camera.allCamerasCount + 4]; asleep = Camera.GetAllCameras(others); for (int i = 0; i < asleep; i++) if (others[i] == front) others[i] = null; else others[i].enabled = false; }
    void Done() { Wake(); second = false; shown++; }
    void Wake() { for (int i = 0; i < asleep; i++) if (others[i]) others[i].enabled = true; asleep = 0; }

    void LateUpdate()
    {
        float q = Share(Screen.height); int w = Size.x > 0 ? Size.x : Mathf.RoundToInt(Screen.width * q), h = Size.y > 0 ? Size.y : Mathf.RoundToInt(Screen.height * q); turn = (turn + 1) % RING; if (!color[0] || color[0].width != w || color[0].height != h) Alloc(w, h);
        main.targetTexture = color[turn];
    }
    static RenderTexture Make(string n, int w, int h, GraphicsFormat f, bool write) { var t = new RenderTexture(w, h, 0, f) { name = n, enableRandomWrite = write, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; t.Create(); return t; }
    void Alloc(int w, int h)
    {
        Free(); int div = 2; while ((w + div - 1) / div * ((h + div - 1) / div) > 2097151) div++; int fw = (w + div - 1) / div, fh = (h + div - 1) / div;   // (the fields number their points with 21 bits)
        for (int i = 0; i < RING; i++) { color[i] = new RenderTexture(w, h, GraphicsFormat.B8G8R8A8_SRGB, GraphicsFormat.D16_UNorm) { name = "picture " + i, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; color[i].Create(); handle[i] = RTHandles.Alloc(color[i]); move[i] = Make("motion " + i, fw, fh, GraphicsFormat.R16G16B16A16_SFloat, false); moveH[i] = RTHandles.Alloc(move[i]); }
        way = Make("ways", fw, fh, GraphicsFormat.R16G16B16A16_SFloat, true); wayH = RTHandles.Alloc(way); fieldA = Make("field A", fw, fh, GraphicsFormat.R32_UInt, true); fieldB = Make("field B", fw, fh, GraphicsFormat.R32_UInt, true); ahead = Make("ahead", fw, fh, GraphicsFormat.R16G16_SFloat, true); shown = 0;
    }
    void Free()
    {
        for (int i = 0; i < RING; i++) { handle[i]?.Release(); moveH[i]?.Release(); handle[i] = moveH[i] = null; Drop(ref color[i]); Drop(ref move[i]); }
        wayH?.Release(); wayH = null; Drop(ref way); Drop(ref fieldA); Drop(ref fieldB); Drop(ref ahead);
        static void Drop(ref RenderTexture t) { if (t) { t.Release(); Destroy(t); } t = null; }
    }

    // the picture between the last two real ones, right after the newer one is finished
    void Between2(ScriptableRenderContext c)
    {
        int a = (turn + RING - Span) % RING, before = (a + RING - 1) % RING; if (shown < 3) return;
        int fw = fieldA.width, fh = fieldA.height; cmd.Clear();
        cmd.SetComputeVectorParam(make, "F", new Vector4(fw, fh, 1f / fw, 1f / fh)); cmd.SetComputeFloatParam(make, "Span", Span);
        cmd.SetComputeMatrixParam(make, "WorldA", world[a]); cmd.SetComputeMatrixParam(make, "ViewProjB", vp[turn]); cmd.SetComputeMatrixParam(make, "ViewProjBefore", vp[before]); cmd.SetComputeVectorParam(make, "LensA", lens[a]);
        int k = 0; void Run(int x, int y) => cmd.DispatchCompute(make, k, (x + 7) / 8, (y + 7) / 8, 1);
        cmd.SetComputeTextureParam(make, k, "FieldA", fieldA); cmd.SetComputeTextureParam(make, k, "FieldB", fieldB); Run(fw, fh);
        k = 1; cmd.SetComputeTextureParam(make, k, "MoveB", move[turn]); cmd.SetComputeTextureParam(make, k, "FieldB", fieldB); Run(fw, fh);
        k = 2; cmd.SetComputeTextureParam(make, k, "MoveA", move[a]); cmd.SetComputeTextureParam(make, k, "FieldA", fieldA); cmd.SetComputeTextureParam(make, k, "Ahead", ahead); Run(fw, fh);
        k = 3; cmd.SetComputeTextureParam(make, k, "MoveA", move[a]); cmd.SetComputeTextureParam(make, k, "MoveB", move[turn]);
        cmd.SetComputeTextureParam(make, k, "FieldInA", fieldA); cmd.SetComputeTextureParam(make, k, "FieldInB", fieldB); cmd.SetComputeTextureParam(make, k, "AheadIn", ahead); cmd.SetComputeTextureParam(make, k, "Out", way); Run(fw, fh);
        Graphics.ExecuteCommandBuffer(cmd);
    }

    ScreenSpaceAmbientOcclusion ao; float scale; UniversalRenderPipelineAsset pipe;
    void Begin(ScriptableRenderContext c, Camera cam)
    {
        if (cam == main)
        {
            vp[turn] = cam.projectionMatrix * cam.worldToCameraMatrix; world[turn] = cam.cameraToWorldMatrix; lens[turn] = new Vector4(1f / cam.projectionMatrix.m00, 1f / cam.projectionMatrix.m11); if (cam.GetUniversalAdditionalCameraData().scriptableRenderer is ScriptableRenderer sr && !rest) sr.EnqueuePass(look); return;
        }
        if (cam != front) return; pipe = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (!pipe) return;
        #if !ENABLE_UPSCALER_FRAMEWORK
        scale = pipe.renderScale; pipe.renderScale = 1f;
#endif
        ao = StreetReflection.Occlusion(); if (ao) ao.SetActive(false);   // the pictures are finished: nothing to scale or shade here
        front.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
    }
    void End(ScriptableRenderContext c, Camera cam) { if (cam == main && Mode > 0 && !rest) Between2(c); if (cam == main) Pace.Mark(c); if (cam != front || !pipe) return; if (scale > 0f) pipe.renderScale = scale; if (ao) ao.SetActive(true); ao = null; }

    static readonly int genA = Shader.PropertyToID("_GenA"), genB = Shader.PropertyToID("_GenB"), genWay = Shader.PropertyToID("_GenWay"), paint = Shader.PropertyToID("_GenPaint");
    class Show : ScriptableRenderPass
    {
        readonly FrameGen f; public Show(FrameGen f) { this.f = f; renderPassEvent = RenderPassEvent.AfterRenderingTransparents; requiresIntermediateTexture = false; }
        class Data { public TextureHandle a, b, way; public Material mat; }
        public override void RecordRenderGraph(RenderGraph g, ContextContainer frame)
        {
            var res = frame.Get<UniversalResourceData>(); var now = f.handle[f.turn]; var old = f.handle[(f.turn + RING - 1) % RING]; if (now == null || old == null) return;
            using var b = g.AddRasterRenderPass<Data>("show", out var data); bool real = f.rest || f.second || f.shown < 4 || Mode == 0; data.a = g.ImportTexture(f.rest || f.second || f.shown < 4 ? now : old); b.UseTexture(data.a); b.SetRenderAttachment(res.activeColorTexture, 0); b.AllowPassCulling(false);
            if (real) { data.mat = f.showing; b.AllowGlobalStateModification(true); b.SetRenderFunc((Data d, RasterGraphContext x) => { x.cmd.SetGlobalTexture(genA, d.a); Blitter.BlitTexture(x.cmd, d.a, new Vector4(1, 1, 0, 0), d.mat, 1); }); return; }
            data.b = g.ImportTexture(now); data.way = g.ImportTexture(f.wayH); b.UseTexture(data.b); b.UseTexture(data.way); data.mat = f.showing; b.AllowGlobalStateModification(true);
            b.SetRenderFunc((Data d, RasterGraphContext x) => { d.mat.SetFloat(paint, Mode); x.cmd.SetGlobalTexture(genA, d.a); x.cmd.SetGlobalTexture(genB, d.b); x.cmd.SetGlobalTexture(genWay, d.way); Blitter.BlitTexture(x.cmd, d.a, new Vector4(1, 1, 0, 0), d.mat, 0); });
        }
    }

    // motion and distance, kept for this picture and the next
    class Look : ScriptableRenderPass
    {
        readonly FrameGen f; static readonly int moveIn = Shader.PropertyToID("_MoveIn"), depthIn = Shader.PropertyToID("_DepthIn"), size = Shader.PropertyToID("_InSize");
        public Look(FrameGen f) { this.f = f; renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing; ConfigureInput(ScriptableRenderPassInput.Motion | ScriptableRenderPassInput.Depth); }
        class Data { public TextureHandle move, depth; public Vector4 size; public Material mat; }
        public override void RecordRenderGraph(RenderGraph g, ContextContainer frame)
        {
            var res = frame.Get<UniversalResourceData>(); if (!res.motionVectorColor.IsValid() || !res.cameraDepthTexture.IsValid() || f.moveH[f.turn] == null) return; var d = res.motionVectorColor.GetDescriptor(g);
            using var b = g.AddRasterRenderPass<Data>("motion for the frame between", out var data); data.move = res.motionVectorColor; data.depth = res.cameraDepthTexture; data.size = new Vector4(d.width, d.height); data.mat = f.moves;
            b.UseTexture(data.move); b.UseTexture(data.depth); b.SetRenderAttachment(g.ImportTexture(f.moveH[f.turn]), 0, AccessFlags.WriteAll); b.AllowPassCulling(false); b.AllowGlobalStateModification(true);
            b.SetRenderFunc((Data x, RasterGraphContext c) => { x.mat.SetVector(size, x.size); c.cmd.SetGlobalTexture(moveIn, x.move); c.cmd.SetGlobalTexture(depthIn, x.depth); Blitter.BlitTexture(c.cmd, x.move, new Vector4(1, 1, 0, 0), x.mat, 0); });
        }
    }

    // debug: the calculated middle picture beside the real one. The game runs at half steps; A, the real middle, B and the calculated middle are saved
    public static bool Probing;   // no rest while pictures are compared: resting, the motion of old frames would be used with new colours
    public static async void Probe(string to, float at)
    {
        Probing = true; Rest = false; Span = 2; Time.captureDeltaTime = 1f / 120f; float t = 0f; int k = 0; while (I && k < 4)
        {
            await Awaitable.EndOfFrameAsync(); if (!I) break; t += 1f / 120f; if (t < at * (k + 1)) continue; k++; int n = I.turn; Save(I.color[(n + RING - 2) % RING], to + k + "_a"); Save(I.color[(n + RING - 1) % RING], to + k + "_real"); Save(I.color[n], to + k + "_b"); Shader.SetGlobalTexture(genA, I.color[(n + RING - 2) % RING]); Shader.SetGlobalTexture(genB, I.color[n]); Shader.SetGlobalTexture(genWay, I.way); I.showing.SetFloat(paint, Mode); Save(I.color[n], to + k + "_made", I.showing); Raw(I.move[n], to + k + "_moveb"); Raw(I.move[(n + RING - 2) % RING], to + k + "_movea"); Raw(I.ahead, to + k + "_ahead");
        }
        Span = 1; Time.captureDeltaTime = 0f; Probing = false;
    }
    static void Raw(RenderTexture t, string to) { var o = RenderTexture.active; RenderTexture.active = t; var x = new Texture2D(t.width, t.height, TextureFormat.RGBAFloat, false, true); x.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); RenderTexture.active = o; System.IO.File.WriteAllBytes(to + ".f32", x.GetRawTextureData()); Destroy(x); }
    static void Save(RenderTexture t, string to, Material by = null)
    {
        var o = RenderTexture.active; var s = RenderTexture.GetTemporary(t.width, t.height, 0, GraphicsFormat.B8G8R8A8_SRGB); if (by) { RenderTexture.active = s; Shader.SetGlobalVector("_BlitScaleBias", new Vector4(1, 1, 0, 0)); by.SetPass(0); Graphics.DrawProceduralNow(MeshTopology.Triangles, 3); } else Graphics.Blit(t, s); RenderTexture.active = s; var x = new Texture2D(t.width, t.height, TextureFormat.RGB24, false); x.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); RenderTexture.active = o; RenderTexture.ReleaseTemporary(s);
        System.IO.File.WriteAllBytes(to + ".png", x.EncodeToPNG()); Destroy(x);
    }
}
