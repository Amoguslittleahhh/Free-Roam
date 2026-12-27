using System.Collections.Generic;
using UnityEngine;

// What stands wholly behind a building is not drawn. The solid buildings are known as boxes on the ground, so around the eye each of 1024 directions keeps how high the nearer buildings reach (as a slope) and from what distance;
// a thing is hidden when in every direction it covers a nearer building reaches above its top. Everything errs on the side of drawing: buildings count a little smaller than they are, the eye a little higher.
// Buildings on pillars hide nothing (one sees through under them).
public static class Occlusion
{
    public static bool On = true; public static readonly List<Bounds> Solids = new List<Bounds>();   // filled while the city is built
    const int COLS = 1024, M = 6; const float RANGE = 560f, LIFT = 1.6f, STEP = 2f * Mathf.PI / COLS;   // LIFT: the street reflection is drawn from 1.5 m above the eye
    static readonly float[] far = new float[COLS * M], top = new float[COLS * M]; static readonly int[] n = new int[COLS]; static float[] sin, cos; static int[] order; static float[] key; static Vector3 eye; static int frame = -1;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Solids.Clear(); order = null; frame = -1; On = true; }

    public static void Look(Vector3 from)
    {
        if (frame == Time.frameCount) return; frame = Time.frameCount; eye = from + Vector3.up * LIFT; System.Array.Clear(n, 0, COLS); if (!On) return;
        if (sin == null) { sin = new float[COLS + 1]; cos = new float[COLS + 1]; for (int i = 0; i <= COLS; i++) { sin[i] = Mathf.Sin(i * STEP); cos[i] = Mathf.Cos(i * STEP); } }
        int N = Solids.Count; if (order == null || order.Length != N) { order = new int[N]; key = new float[N]; for (int i = 0; i < N; i++) order[i] = i; }
        for (int i = 0; i < N; i++) { var b = Solids[i]; float x = Mathf.Max(0f, Mathf.Abs(eye.x - b.center.x) - b.extents.x), z = Mathf.Max(0f, Mathf.Abs(eye.z - b.center.z) - b.extents.z); key[i] = x * x + z * z; }
        for (int i = 1; i < N; i++) { int o = order[i]; float k = key[o]; int j = i - 1; while (j >= 0 && key[order[j]] > k) { order[j + 1] = order[j]; j--; } order[j + 1] = o; }   // nearly sorted since the last frame
        for (int q = 0; q < N; q++)
        {
            int id = order[q]; if (key[id] > RANGE * RANGE) break; if (key[id] < 0.05f) continue; var b = Solids[id]; Vector3 lo = b.min, hi = b.max; float cx = b.center.x - eye.x, cz = b.center.z - eye.z, mid = Mathf.Atan2(cx, cz), l = 0f, r = 0f;
            for (int c = 0; c < 4; c++) { float a = Mathf.DeltaAngle(mid * Mathf.Rad2Deg, Mathf.Atan2(((c & 1) == 0 ? lo.x : hi.x) - eye.x, ((c & 2) == 0 ? lo.z : hi.z) - eye.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad; if (a < l) l = a; if (a > r) r = a; }
            int from0 = Mathf.CeilToInt((mid + l) / STEP + 0.01f), to = Mathf.FloorToInt((mid + r) / STEP - 0.01f); if (to <= from0) continue; float up = hi.y - eye.y, d0 = Enter(from0, lo, hi);
            for (int c = from0; c < to; c++)
            {
                float d1 = Enter(c + 1, lo, hi), dMax = Mathf.Max(d0, d1), dMin = Mathf.Min(d0, d1); d0 = d1; float s = up > 0f ? up / dMax : up / Mathf.Max(dMin, 0.1f); int col = c & (COLS - 1), k = n[col], at = col * M;
                if (k > 0 && top[at + k - 1] >= s) continue; if (k == M) k--; far[at + k] = dMax; top[at + k] = s; n[col] = k + 1;
            }
        }
    }
    // the distance at which direction c enters the box
    static float Enter(int c, Vector3 lo, Vector3 hi)
    {
        c &= COLS - 1; float dx = sin[c], dz = cos[c], t = 0f; if (Mathf.Abs(dx) > 1e-6f) t = Mathf.Max(t, Mathf.Min((lo.x - eye.x) / dx, (hi.x - eye.x) / dx)); if (Mathf.Abs(dz) > 1e-6f) t = Mathf.Max(t, Mathf.Min((lo.z - eye.z) / dz, (hi.z - eye.z) / dz)); return t;
    }
    public static bool Hidden(Bounds b)
    {
        if (!On) return false; float ex = b.extents.x, ez = b.extents.z, cx = b.center.x - eye.x, cz = b.center.z - eye.z, x = Mathf.Max(0f, Mathf.Abs(cx) - ex), z = Mathf.Max(0f, Mathf.Abs(cz) - ez), near = Mathf.Sqrt(x * x + z * z); if (near < 12f) return false;
        float r = Mathf.Sqrt(ex * ex + ez * ez), dc = Mathf.Sqrt(cx * cx + cz * cz), up = b.max.y - eye.y, s = up > 0f ? up / near : up / (dc + r); if (r >= dc) return false; float mid = Mathf.Atan2(cx, cz), w = Mathf.Asin(r / dc); int lo = Mathf.FloorToInt((mid - w) / STEP), hi = Mathf.FloorToInt((mid + w) / STEP);
        for (int c = lo; c <= hi; c++)
        {
            int col = c & (COLS - 1), at = col * M, k = n[col]; bool hid = false; for (int i = k - 1; i >= 0; i--) { if (top[at + i] < s) break; if (far[at + i] < near) { hid = true; break; } }
            if (!hid) return false;
        }
        return true;
    }

    // things made of ordinary renderers: city blocks (they stay where they are), cars and people
    class Thing { public Renderer[] r; public bool off; }
    static readonly List<(Renderer r, Bounds b)> blocks = new List<(Renderer, Bounds)>(); static byte[] blockWas; static readonly Dictionary<Component, Thing> things = new Dictionary<Component, Thing>(); static int sweep;
    public static void Block(Renderer r) { blocks.Add((r, r.bounds)); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetThings() { blocks.Clear(); blockWas = null; things.Clear(); }
    // falls: can the shadow of what stands in this box fall on something in view?
    public static void Apply(float shadows, System.Func<Bounds, bool> falls)
    {
        if (blockWas == null || blockWas.Length != blocks.Count) blockWas = new byte[blocks.Count];
        for (int i = 0; i < blocks.Count; i++)
        {   // 0 drawn, 1 only its shadow, 2 not at all
            var (r, b) = blocks[i]; byte now = Hidden(b) ? falls(b) ? (byte)1 : (byte)2 : (byte)0; if (now == blockWas[i]) continue; blockWas[i] = now;
            r.forceRenderingOff = now == 2; if (now != 2) r.shadowCastingMode = now == 1 ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
        }
        foreach (var v in Vehicle.All) if (v && !v.PlayerDriving) Set(v, v.transform.position, 3f, shadows);
        foreach (var h in Human.All) if (h && !h.IsPlayer) Set(h, h.transform.position, 1.2f, shadows);
        if (++sweep > 600) { sweep = 0; gone.Clear(); foreach (var k in things.Keys) if (!k) gone.Add(k); foreach (var k in gone) things.Remove(k); }
    }
    static readonly List<Component> gone = new List<Component>();
    static void Set(Component c, Vector3 p, float size, float shadows)
    {
        bool off = (p - eye).sqrMagnitude > (shadows + 6f) * (shadows + 6f) && Hidden(new Bounds(p + Vector3.up * 1.2f, new Vector3(size * 1.6f, 2.8f, size * 1.6f))); if (!things.TryGetValue(c, out var t)) { if (!off) return; things[c] = t = new Thing(); }
        if (off == t.off) return; t.off = off; if (off) t.r = c.GetComponentsInChildren<Renderer>(); foreach (var r in t.r) if (r) r.forceRenderingOff = off;
    }
}
