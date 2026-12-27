using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// Intel's XeSS: the city is drawn small and shifted by a part of a point in every frame, and the full picture is rebuilt from what several frames have seen. Native half: Tools/xess.
// Where the library or the graphics interface is missing nothing here is used, and Unity's own upscaler of the same kind (STP) takes its place.
public static class Xess
{
    public const string Name = "XeSS";
    public static bool Ready { get; private set; }              // can it be used on this machine?
    public static bool Works => Ready && State >= 0;
    public static Camera For; public static bool Mine = true;   // the one camera whose picture is rebuilt (the sight and the gun shop's camera are drawn as they are); is that one being drawn now?
    public static float Exposure = 1f; static int reset = 2; public static void Cut() => reset = 2;   // the view jumps: what earlier frames saw is worthless
    public static int Quality = 100;                             // 100: takes any size from the third of the picture up
#if ENABLE_UPSCALER_FRAMEWORK && (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
    [DllImport("XessBridge")] static extern int Xess_Ready(); [DllImport("XessBridge")] static extern IntPtr Xess_Texture(); [DllImport("XessBridge")] static extern IntPtr Xess_Run(); [DllImport("XessBridge")] static extern int Xess_State(); [DllImport("XessBridge")] static extern int Xess_Done(); [DllImport("XessBridge")] static extern int Xess_Version(); [DllImport("XessBridge")] static extern int Xess_Message(IntPtr to, int max);
    public static int State => Ready ? Xess_State() : -999; public static int Done => Ready ? Xess_Done() : 0;
    public static string Report() { if (!Ready) return "no XeSS"; var p = Marshal.AllocHGlobal(1024); Xess_Message(p, 1024); string s = Marshal.PtrToStringAnsi(p); Marshal.FreeHGlobal(p); return "XeSS " + Xess_Version() + ", state " + State + ", pictures " + Done + (s.Length > 0 ? ", says: " + s : ""); }

    [StructLayout(LayoutKind.Sequential)] struct Args { public int w, h, outW, outH, quality, flags; public float jx, jy, exposure, mx, my; public int reset; }
    static IntPtr ring, texture, run; static int at; const int SLOTS = 8;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        For = null; Mine = true; reset = 2; Ready = false; if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D12) return;
        try { Ready = Xess_Ready() == 1; } catch (Exception e) { Debug.Log("XeSS is not there: " + e.Message); } if (!Ready) return;
        texture = Xess_Texture(); run = Xess_Run(); if (ring == IntPtr.Zero) ring = Marshal.AllocHGlobal(Marshal.SizeOf<Args>() * SLOTS); UpscalerRegistry.Register<Upscaler>(Name);
    }
    class Context : IUpscalerContext { public Vector2Int createdForDisplayResolution { get; set; } public int lastUsedFrame { get; set; } public bool IsValidForOptions(UpscalerOptions o) => true; public void Cleanup(CommandBuffer cmd) { } }   // (the history lives in the native half)

    class Upscaler : AbstractUpscaler
    {
        public override string name => Name; public override bool isTemporal => true; public override bool supportsSharpening => false;
        public override IUpscalerContext CreateContext(UpscalerOptions options, Vector2Int size) => new Context { createdForDisplayResolution = size };
        public override void CalculateJitter(int frame, float ratio, out Vector2 jitter, out bool scaling)
        {
            scaling = false; if (!Mine) { jitter = Vector2.zero; return; } int n = Mathf.Clamp(Mathf.CeilToInt(8f * ratio * ratio), 8, 128), k = frame % n + 1; jitter = new Vector2(HaltonSequence.Get(k, 2) - 0.5f, HaltonSequence.Get(k, 3) - 0.5f);
        }
        public override float CalculateMipBias(Vector2Int from, Vector2Int to) => Mine ? Mathf.Log((float)from.x / to.x, 2f) : 0f;
        class Data { public TextureHandle color, depth, move, to; public IntPtr args; }
        public override void RecordRenderGraph(RenderGraph g, ContextContainer frame)
        {
            var io = frame.Get<UpscalingIO>(); if (!Mine) return;   // drawn at its full size already
            var d = io.cameraColor.GetDescriptor(g); d.width = io.postUpscaleResolution.x; d.height = io.postUpscaleResolution.y; d.msaaSamples = MSAASamples.None; d.useMipMap = d.autoGenerateMips = d.useDynamicScale = false; d.enableRandomWrite = true; d.clearBuffer = false; d.discardBuffer = false; d.filterMode = FilterMode.Bilinear; d.name = "rebuilt picture"; var to = g.CreateTexture(d);
            float sx = io.motionVectorTextureSize.x, sy = io.motionVectorTextureSize.y, sign = io.motionVectorDirection == UpscalingIO.MotionVectorDirection.PreviousFrameToCurrentFrame ? -1f : 1f; int size = Marshal.SizeOf<Args>();
            var a = new Args { w = io.preUpscaleResolution.x, h = io.preUpscaleResolution.y, outW = io.postUpscaleResolution.x, outH = io.postUpscaleResolution.y, quality = Quality, flags = io.invertedDepth ? 2 : 0, jx = io.subpixelJitter.x, jy = io.subpixelJitter.y, exposure = Exposure, mx = sign * sx, my = sign * sy, reset = io.resetHistory || reset > 0 ? 1 : 0 }; if (reset > 0) reset--;
            at = (at + 1) % SLOTS; var slot = ring + at * size; Marshal.StructureToPtr(a, slot, false);
            using var b = g.AddUnsafePass<Data>("XeSS", out var data); data.color = io.cameraColor; data.depth = io.cameraDepth; data.move = io.motionVectorColor; data.to = to; data.args = slot;
            b.UseTexture(data.color); b.UseTexture(data.depth); b.UseTexture(data.move); b.UseTexture(to, AccessFlags.WriteAll); b.AllowPassCulling(false);
            b.SetRenderFunc(static (Data x, UnsafeGraphContext c) =>
            {
                var cmd = CommandBufferHelpers.GetNativeCommandBuffer(c.cmd); void Give(uint k, TextureHandle t) => cmd.IssuePluginCustomBlit(texture, k, t, BuiltinRenderTextureType.None, 0, 0);
                Give(0, x.color); Give(1, x.depth); Give(2, x.move); Give(3, x.to); cmd.IssuePluginEventAndData(run, 7401, x.args);
            });
            io.cameraColor = to;
        }
    }
#else
    public static int State => -999; public static int Done => 0; public static string Report() => "no XeSS";
#endif
}
