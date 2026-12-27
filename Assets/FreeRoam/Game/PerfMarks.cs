using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// Debug: how long the graphics card works on each stage of the main picture, in the built game, too ("walk@marks=1" in PerfBench). Writes the medians into the log when the scene ends.
public class PerfMarks : MonoBehaviour
{
    static readonly (RenderPassEvent e, string n)[] at = { (RenderPassEvent.BeforeRenderingShadows, "before shadows"), (RenderPassEvent.AfterRenderingShadows, "shadows"), (RenderPassEvent.AfterRenderingPrePasses, "depth and normals"), (RenderPassEvent.BeforeRenderingOpaques, "occlusion"), (RenderPassEvent.AfterRenderingOpaques, "solid things"), (RenderPassEvent.AfterRenderingSkybox, "sky"), (RenderPassEvent.BeforeRenderingTransparents, "copies, motion"), (RenderPassEvent.AfterRenderingTransparents, "transparent"), (RenderPassEvent.BeforeRenderingPostProcessing + 1, "motion for the frame between") };
    Camera cam; Mark[] marks; readonly System.Collections.Generic.List<float[]> rows = new System.Collections.Generic.List<float[]>();
    public static void Set(bool on) { var m = Camera.main.GetComponent<PerfMarks>(); if (on && !m) Camera.main.gameObject.AddComponent<PerfMarks>(); else if (!on && m) DestroyImmediate(m); }
    void OnEnable() { cam = GetComponent<Camera>(); marks = new Mark[at.Length]; for (int i = 0; i < at.Length; i++) marks[i] = new Mark { id = 7310 + i, renderPassEvent = at[i].e }; RenderPipelineManager.beginCameraRendering += Begin; }
    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Begin; if (rows.Count < 60) return; rows.RemoveRange(0, rows.Count / 4); var o = new System.Text.StringBuilder("stages, ms (median of " + rows.Count + "):"); float sum = 0f;
        for (int i = 0; i <= at.Length; i++) { var v = new System.Collections.Generic.List<float>(); foreach (var r in rows) if (r[i] >= 0f) v.Add(r[i]); if (v.Count == 0) continue; v.Sort(); float m = v[v.Count / 2]; sum += m; o.Append(" | ").Append(i < at.Length ? at[i].n : "rest").Append(' ').Append(m.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)); } o.Append(" | sum ").Append(sum.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)); Debug.Log(o.ToString());
    }
    void Begin(ScriptableRenderContext c, Camera x) { if (x != cam || Pace.Clock == System.IntPtr.Zero) return; var r = cam.GetUniversalAdditionalCameraData().scriptableRenderer; foreach (var m in marks) r.EnqueuePass(m); }
    void Update() { var r = new float[at.Length + 1]; float was = 0f; for (int i = 0; i < at.Length; i++) { float t = Pace.Part(i); r[i] = t < 0f ? -1f : t - was; if (t >= 0f) was = t; } r[at.Length] = Pace.GpuMs - was; rows.Add(r); }
    class Mark : ScriptableRenderPass
    {
        public int id; class Data { public int id; }
        public override void RecordRenderGraph(RenderGraph g, ContextContainer frame) { using var b = g.AddUnsafePass<Data>("mark", out var d); d.id = id; b.AllowPassCulling(false); b.SetRenderFunc((Data x, UnsafeGraphContext c) => CommandBufferHelpers.GetNativeCommandBuffer(c.cmd).IssuePluginEvent(Pace.Clock, x.id)); }
    }
}
