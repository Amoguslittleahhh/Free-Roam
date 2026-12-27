using System.Collections.Generic;
using UnityEngine;

// Debug: the same views drawn the old way, the new way and the old way again, with the game standing still
[DefaultExecutionOrder(32000)]
public class PerfShots : MonoBehaviour
{
    public static PerfShots I; public static bool Busy => I; public static bool Freeze = true;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; Freeze = true; }
    string id; List<(string n, Vector3 p, Vector3 r)> views; System.Action<bool> set; int view = -1, step, rounds, from; float until; StreetReflection sr;
    public static string Run(string tag, string views, System.Action<bool> set, int rounds)
    {
        if (I) return "busy"; I = new GameObject("PerfShots").AddComponent<PerfShots>(); I.id = tag; I.set = set; I.rounds = rounds; I.sr = FindAnyObjectByType<StreetReflection>(); I.views = new List<(string, Vector3, Vector3)>();
        foreach (var v in views.Split(' ')) { var a = System.Array.ConvertAll(v.Substring(v.IndexOf(':') + 1).Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)); I.views.Add((v.Substring(0, v.IndexOf(':')), new Vector3(a[0], a[1], a[2]), new Vector3(a[3], a[4], 0f))); }
        Player.I.enabled = false; Hud.I.enabled = false; if (Freeze) Time.timeScale = 0f; I.Next(); return "running";
    }
    void Next()
    {
        if (++view >= views.Count) { set(false); Destroy(gameObject); I = null; return; }
        var c = Camera.main; c.transform.SetPositionAndRotation(views[view].p, Quaternion.Euler(views[view].r)); c.fieldOfView = 60f; step = 0; Go(true, rounds + 1);
    }
    void Go(bool old, int r) { set(old); from = sr ? sr.Rounds + r : 0; until = Time.unscaledTime + 0.25f; }
    void LateUpdate()
    {
        if (view < 0 || Time.unscaledTime < until || sr && sr.Rounds < from) return;
        var c = Camera.main; int w = 2016, h = 1095; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); c.targetTexture = rt; c.Render(); Save(rt, "s_" + id + "_" + views[view].n + "_" + "onp"[step], 0, null); c.targetTexture = null; rt.Release(); Destroy(rt);
        if (rounds > 0 && RenderSettings.customReflectionTexture is RenderTexture q)
        {
            var o = new RenderTexture(q.width, q.width, 0, q.format); var b = new RenderTexture(q.width * 6, q.width, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var one = new RenderTexture(q.width, q.width, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            for (int i = 0; i < 6; i++) { Graphics.CopyTexture(q, i, 0, o, 0, 0); Graphics.Blit(o, one); Graphics.CopyTexture(one, 0, 0, 0, 0, q.width, q.width, b, 0, 0, i * q.width, 0); }
            Save(b, "c_" + id + "_" + views[view].n + "_" + "onp"[step], 0, null); foreach (var t in new[] { o, b, one }) { t.Release(); Destroy(t); }
        }
        if (++step == 3) Next(); else Go(step == 2, rounds);
    }
    static void Save(RenderTexture rt, string n, int z, object _)
    {
        RenderTexture.active = rt; var x = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); x.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); x.Apply(); RenderTexture.active = null;
        System.IO.File.WriteAllBytes("_work/perf/pic/" + n + ".png", x.EncodeToPNG()); Destroy(x);
    }
}
