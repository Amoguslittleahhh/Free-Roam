using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.Universal;

// The scene is drawn in the format of the texture it ends up in. Frame generation collects finished pictures (8 bits a colour), so lamps, sky and sun were cut off at white before the exposure and the film curve:
// this has the scene drawn with its full range of light again; only the finished picture is 8 bits. A part of the renderer asset (PC_Renderer).
public class KeepLight : ScriptableRendererFeature
{
    public override void Create() { }
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data) { }
    public override void OnCameraPreCull(ScriptableRenderer renderer, in CameraData c)
    {
        var cam = c.camera; if (!cam || !cam.targetTexture || cam != GameKit.Cam || !cam.allowHDR || !(UniversalRenderPipeline.asset?.supportsHDR ?? false)) return;
        ref var d = ref c.cameraTargetDescriptor; if (!GraphicsFormatUtility.IsHDRFormat(d.graphicsFormat)) d.graphicsFormat = GraphicsFormat.B10G11R11_UFloatPack32;
    }
}
