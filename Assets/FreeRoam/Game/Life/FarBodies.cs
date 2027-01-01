using System.Collections.Generic;
using UnityEngine;

// A person's whole skin is moved with the bones in every frame, at the full number of corners, however small the person is on the screen. Nobody can see the finest detail from across a street, and it is
// not even drawn there, so people a little way off wear the same body without its finest levels (made by Diet.Bodies, in People/Far). Aiming through a scope counts as standing closer.
public static class FarBodies
{
    class One { public Human h; public SkinnedMeshRenderer[] r; public Mesh[][] m; public int at; }
    static readonly Dictionary<Mesh, Mesh[]> of = new Dictionary<Mesh, Mesh[]>(); static readonly List<One> all = new List<One>(); static readonly HashSet<Human> known = new HashSet<Human>(); static int next; static bool loaded; public static bool Off;
    public static readonly float[] From = { 9f, 22f };
    public static string Status { get { int a = 0, b = 0, c = 0; foreach (var o in all) { if (o.at == 0) a++; else if (o.at == 1) b++; else c++; } return "full " + a + " lighter " + b + " lightest " + c; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { of.Clear(); all.Clear(); known.Clear(); next = 0; loaded = false; Off = false; }
    static void Load()
    {
        loaded = true; var far = new Dictionary<string, Mesh>(); foreach (var m in Resources.LoadAll<Mesh>("People/Far")) far[m.name] = m;
        foreach (var who in new[] { "Jody", "Lewis", "Remy", "Swat" }) { var g = Resources.Load<GameObject>("People/" + who); if (g) foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var m = r.sharedMesh; if (m && far.TryGetValue(who + " " + m.name + " 1", out var a) && far.TryGetValue(who + " " + m.name + " 2", out var b)) of[m] = new[] { m, a, b }; } }
    }
    public static void Tick(Player p)
    {
        if (!loaded) Load(); if (of.Count == 0) return; var cam = Camera.main; if (!cam) return; Vector3 eye = cam.transform.position; float zoom = 0.577f / Mathf.Tan(Mathf.Max(1f, cam.fieldOfView) * 0.5f * Mathf.Deg2Rad);
        if (Time.frameCount % 10 == 0) foreach (var h in Human.All) if (h && h != p.body && known.Add(h)) { var o = new One { h = h, r = h.GetComponentsInChildren<SkinnedMeshRenderer>(true) }; o.m = new Mesh[o.r.Length][]; for (int i = 0; i < o.r.Length; i++) if (o.r[i].sharedMesh) of.TryGetValue(o.r[i].sharedMesh, out o.m[i]); all.Add(o); }
        for (int k = all.Count / 8 + 1; k > 0 && all.Count > 0; k--)
        {
            next = (next + 1) % all.Count; var o = all[next]; if (!o.h) { known.Remove(o.h); all[next] = all[all.Count - 1]; all.RemoveAt(all.Count - 1); continue; }
            float d = (o.h.transform.position - eye).magnitude / Mathf.Max(0.2f, zoom); int want = Off ? 0 : d > From[1] + (o.at == 2 ? -2f : 0f) ? 2 : d > From[0] + (o.at >= 1 ? -1f : 0f) ? 1 : 0; if (want == o.at) continue; o.at = want;
            for (int i = 0; i < o.r.Length; i++) if (o.r[i] && o.m[i] != null) { var b = o.r[i].localBounds; o.r[i].sharedMesh = o.m[i][want]; o.r[i].localBounds = b; }
        }
    }
}
