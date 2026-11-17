using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

// Debug: average main-thread time of the big player-loop phases (read with PerfProbe.Report()).
public class PerfProbe : MonoBehaviour
{
    static PerfProbe inst;
    static readonly string[] names = { "PlayerLoop", "FixedUpdate.PhysicsFixedUpdate", "FixedUpdate.ScriptRunBehaviourFixedUpdate", "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ScriptRunBehaviourLateUpdate", "PreLateUpdate.DirectorUpdateAnimationBegin", "PreLateUpdate.DirectorUpdateAnimationEnd", "PostLateUpdate.FinishFrameRendering", "Gfx.WaitForPresentOnGfxThread", "Physics.Processing", "Physics.Simulate", "Animators.Update", "MeshSkinning.Update", "Inl_RenderCameraStack", "Gfx.WaitForRenderThread", "Gfx.WaitForGfxCommandsFromMainThread", "Gfx.PresentFrame", "PostLateUpdate.UpdateAllRenderers", "PostLateUpdate.UpdateAllSkinnedMeshes", "GUI.Repaint", "GUIUtility.ProcessEvent", "PostLateUpdate.PlayerUpdateCanvases", "PreLateUpdate.ScriptRunBehaviourLateUpdate", "PostLateUpdate.FinishFrameRendering", "TimeUpdate.WaitForLastPresentationAndUpdateTime", "Physics.SyncTransforms", "FixedUpdate.PhysicsFixedUpdate", "Update.ScriptRunDelayedTasks", "PreUpdate.AIUpdate" };
    readonly List<ProfilerRecorder> recs = new List<ProfilerRecorder>();
    readonly Dictionary<string, double> sum = new Dictionary<string, double>(); int frames;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { inst = null; }
    public static string Report()
    {
        if (inst == null) { inst = new GameObject("PerfProbe").AddComponent<PerfProbe>(); return "started"; }
        var sb = new System.Text.StringBuilder("frames " + inst.frames + "\n");
        foreach (var kv in inst.sum) sb.Append($"{kv.Key}: {kv.Value / Mathf.Max(1, inst.frames):F2} ms\n");
        inst.sum.Clear(); inst.frames = 0; return sb.ToString();
    }
    void OnEnable() { foreach (var n in names) recs.Add(ProfilerRecorder.StartNew(ProfilerCategory.Internal, n, 1)); }
    void OnDisable() { foreach (var r in recs) r.Dispose(); recs.Clear(); }
    void Update()
    {
        frames++;
        for (int i = 0; i < recs.Count; i++) { if (!recs[i].Valid) continue; sum.TryGetValue(names[i], out var v); sum[names[i]] = v + recs[i].LastValue * 1e-6; }
    }
}
