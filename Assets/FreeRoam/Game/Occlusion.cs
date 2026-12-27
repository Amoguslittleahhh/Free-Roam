using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

// What stands wholly behind a building is not drawn. The solid buildings are known as boxes on the ground, so around the eye each of 1024 directions keeps how high the nearer buildings reach (as a slope) and from what distance;
// a thing is hidden when in every direction it covers a nearer building reaches above its top. Everything errs on the side of drawing: buildings count a little smaller than they are, the eye a little higher.
// Buildings on pillars hide nothing (one sees through under them).
public static class Occlusion
{
    public static bool On = true; public static readonly List<Bounds> Solids = new List<Bounds>();   // filled while the city is built
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Solids.Clear(); frame = -1; On = true; Free(); if (!hooked) { hooked = true; Application.quitting += Free; } }
    static int frame = -1; static bool hooked;

    // centre and half size
    public struct Box { public float3 c, e; public Box(Bounds b) { c = b.center; e = b.extents; } }
    // what the nearer buildings cover, by direction: how steeply they reach up (top) from which distance on (far), up to M steps
    public struct Horizon
    {
        public const int COLS = 1024, M = 6; public const float RANGE = 560f, STEP = 2f * math.PI / COLS;
        public NativeArray<float> far, top; public NativeArray<int> n; public float3 eye; public bool on;
        public bool Hidden(float3 c, float3 e)
        {
            if (!on) return false; float cx = c.x - eye.x, cz = c.z - eye.z, x = math.max(0f, math.abs(cx) - e.x), z = math.max(0f, math.abs(cz) - e.z), near = math.sqrt(x * x + z * z); if (near < 12f) return false;
            float r = math.sqrt(e.x * e.x + e.z * e.z), dc = math.sqrt(cx * cx + cz * cz), up = c.y + e.y - eye.y, s = up > 0f ? up / near : up / (dc + r); if (r >= dc) return false; float mid = math.atan2(cx, cz), w = math.asin(r / dc); int lo = (int)math.floor((mid - w) / STEP), hi = (int)math.floor((mid + w) / STEP);
            for (int q = lo; q <= hi; q++)
            {
                int col = q & (COLS - 1), at = col * M, k = n[col]; bool hid = false; for (int i = k - 1; i >= 0; i--) { if (top[at + i] < s) break; if (far[at + i] < near) { hid = true; break; } }
                if (!hid) return false;
            }
            return true;
        }
    }
    public static Horizon View; static NativeArray<Box> solids; static NativeArray<int> order; const float LIFT = 1.6f;   // LIFT: the street reflection is drawn from 1.5 m above the eye

    [BurstCompile] struct LookJob : IJob
    {
        public Horizon h; [ReadOnly] public NativeArray<Box> solids; public NativeArray<int> order;
        // the distance at which direction c enters the box
        float Enter(int c, float3 lo, float3 hi)
        {
            math.sincos((c & (Horizon.COLS - 1)) * Horizon.STEP, out float dx, out float dz); float t = 0f; if (math.abs(dx) > 1e-6f) t = math.max(t, math.min((lo.x - h.eye.x) / dx, (hi.x - h.eye.x) / dx)); if (math.abs(dz) > 1e-6f) t = math.max(t, math.min((lo.z - h.eye.z) / dz, (hi.z - h.eye.z) / dz)); return t;
        }
        static float Turn(float a) { a = math.fmod(a, 2f * math.PI); return a > math.PI ? a - 2f * math.PI : a < -math.PI ? a + 2f * math.PI : a; }
        public void Execute()
        {
            const int M = Horizon.M, COLS = Horizon.COLS; const float STEP = Horizon.STEP; for (int i = 0; i < COLS; i++) h.n[i] = 0; int N = solids.Length; var key = new NativeArray<float>(N, Allocator.Temp);
            for (int i = 0; i < N; i++) { var b = solids[i]; float2 d = math.max(0f, math.abs(h.eye.xz - b.c.xz) - b.e.xz); key[i] = math.dot(d, d); }
            for (int i = 1; i < N; i++) { int o = order[i]; float k = key[o]; int j = i - 1; while (j >= 0 && key[order[j]] > k) { order[j + 1] = order[j]; j--; } order[j + 1] = o; }   // nearly sorted since the last frame
            for (int q = 0; q < N; q++)
            {
                int id = order[q]; if (key[id] > Horizon.RANGE * Horizon.RANGE) break; if (key[id] < 0.05f) continue; var b = solids[id]; float3 lo = b.c - b.e, hi = b.c + b.e; float mid = math.atan2(b.c.x - h.eye.x, b.c.z - h.eye.z), l = 0f, r = 0f;
                for (int c = 0; c < 4; c++) { float a = Turn(math.atan2(((c & 1) == 0 ? lo.x : hi.x) - h.eye.x, ((c & 2) == 0 ? lo.z : hi.z) - h.eye.z) - mid); if (a < l) l = a; if (a > r) r = a; }
                int from0 = (int)math.ceil((mid + l) / STEP + 0.01f), to = (int)math.floor((mid + r) / STEP - 0.01f); if (to <= from0) continue; float up = hi.y - h.eye.y, d0 = Enter(from0, lo, hi);
                for (int c = from0; c < to; c++)
                {
                    float d1 = Enter(c + 1, lo, hi), dMax = math.max(d0, d1), dMin = math.min(d0, d1); d0 = d1; float s = up > 0f ? up / dMax : up / math.max(dMin, 0.1f); int col = c & (COLS - 1), k = h.n[col], at = col * M;
                    if (k > 0 && h.top[at + k - 1] >= s) continue; if (k == M) k--; h.far[at + k] = dMax; h.top[at + k] = s; h.n[col] = k + 1;
                }
            }
        }
    }
    [BurstCompile] struct HiddenJob : IJob { [ReadOnly] public Horizon h; [ReadOnly] public NativeArray<Box> b; public int count; [WriteOnly] public NativeArray<bool> hidden; public void Execute() { for (int i = 0; i < count; i++) hidden[i] = h.Hidden(b[i].c, b[i].e); } }

    public static void Look(Vector3 from)
    {
        if (frame == Time.frameCount) return; frame = Time.frameCount;
        if (!View.n.IsCreated) { View.n = new NativeArray<int>(Horizon.COLS, Allocator.Persistent); View.far = new NativeArray<float>(Horizon.COLS * Horizon.M, Allocator.Persistent); View.top = new NativeArray<float>(Horizon.COLS * Horizon.M, Allocator.Persistent); }
        View.eye = from + Vector3.up * LIFT; View.on = On; eye = View.eye; if (!On) return;
        if (!solids.IsCreated || solids.Length != Solids.Count) { if (solids.IsCreated) { solids.Dispose(); order.Dispose(); } solids = new NativeArray<Box>(Solids.Count, Allocator.Persistent); order = new NativeArray<int>(Solids.Count, Allocator.Persistent); for (int i = 0; i < Solids.Count; i++) { solids[i] = new Box(Solids[i]); order[i] = i; } }
        new LookJob { h = View, solids = solids, order = order }.Run();
    }
    static Vector3 eye;
    static void Free()
    {
        if (View.n.IsCreated) { View.n.Dispose(); View.far.Dispose(); View.top.Dispose(); } View = default; if (solids.IsCreated) { solids.Dispose(); order.Dispose(); } if (blockBox.IsCreated) { blockBox.Dispose(); blockHid.Dispose(); } if (thingBox.IsCreated) { thingBox.Dispose(); thingHid.Dispose(); }
    }

    // things made of ordinary renderers: city blocks (they stay where they are), cars and people
    class Thing { public Renderer[] r; public bool off; }
    static readonly List<(Renderer r, Bounds b)> blocks = new List<(Renderer, Bounds)>(); static bool[] blockWas; static readonly Dictionary<Component, Thing> things = new Dictionary<Component, Thing>(); static int sweep;
    public static void Block(Renderer r) { blocks.Add((r, r.bounds)); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetThings() { blocks.Clear(); blockWas = null; things.Clear(); }
    public static void Apply(float shadows)
    {
        int B = blocks.Count; if (blockWas == null || blockWas.Length != B) { blockWas = new bool[B]; if (blockBox.IsCreated) { blockBox.Dispose(); blockHid.Dispose(); } blockBox = new NativeArray<Box>(B, Allocator.Persistent); blockHid = new NativeArray<bool>(B, Allocator.Persistent); for (int i = 0; i < B; i++) blockBox[i] = new Box(blocks[i].b); }
        Judge(blockBox, blockHid, B); for (int i = 0; i < B; i++) { bool now = blockHid[i]; if (now == blockWas[i]) continue; blockWas[i] = now; blocks[i].r.forceRenderingOff = now; }   // (their shadows are separate shapes, see City.MergeDistricts)
        Human.Shapes(); int V = Vehicle.All.Count, H = Human.All.Count; if (!thingBox.IsCreated || thingBox.Length < V + H) { if (thingBox.IsCreated) { thingBox.Dispose(); thingHid.Dispose(); } thingBox = new NativeArray<Box>(V + H + 64, Allocator.Persistent); thingHid = new NativeArray<bool>(V + H + 64, Allocator.Persistent); }
        for (int i = 0; i < V; i++) { var v = Vehicle.All[i]; if (v) thingBox[i] = new Box { c = v.transform.position + new Vector3(0f, 1.2f, 0f), e = new float3(2.7f, 1.4f, 2.7f) }; }
        for (int i = 0; i < H; i++) { var h = Human.All[i]; if (h) thingBox[V + i] = new Box { c = h.Ragdolled ? h.hips.position + new Vector3(0f, 0.3f, 0f) : h.transform.position + new Vector3(0f, 1.2f, 0f), e = new float3(0.96f, 1.4f, 0.96f) }; }
        Judge(thingBox, thingHid, V + H); float3 low = new float3(0f, 1.2f, 0f), at = eye; float zoom = Player.I ? Player.I.Zoom : 1f; Vector3 ahead = GameKit.Cam ? GameKit.Cam.transform.forward : Vector3.forward;   // through a sight a car is as near as it looks
        for (int i = 0; i < V; i++) { var v = Vehicle.All[i]; if (!v) continue; float d = math.distance(thingBox[i].c - low, at); if (zoom > 1.05f && math.dot((float3)ahead, thingBox[i].c - at) > 0.94f * d) d /= zoom; v.Show(d, !v.PlayerDriving && thingHid[i]); }   // (its shadow is a separate shape)
        for (int i = 0; i < H; i++) { var h = Human.All[i]; if (h && !h.IsPlayer && !h.Seated) Set(h, thingHid[V + i] && math.distancesq(thingBox[V + i].c - low, at) > (shadows + 6f) * (shadows + 6f)); }
        if (++sweep > 600) { sweep = 0; gone.Clear(); foreach (var k in things.Keys) if (!k) gone.Add(k); foreach (var k in gone) things.Remove(k); }
    }
    static readonly List<Component> gone = new List<Component>();
    // the street reflection is drawn from where the eye was a moment ago: from there other blocks can be in view
    public static void Reveal(bool on) { if (blockWas == null) return; for (int i = 0; i < blockWas.Length && i < blocks.Count; i++) if (blockWas[i] && blocks[i].r) blocks[i].r.forceRenderingOff = !on; }
    static NativeArray<Box> blockBox, thingBox; static NativeArray<bool> blockHid, thingHid;
    static void Judge(NativeArray<Box> b, NativeArray<bool> hid, int n) { if (n > 0) new HiddenJob { h = View, b = b, count = n, hidden = hid }.Run(); }
    static void Set(Component c, bool off)
    {
        if (!things.TryGetValue(c, out var t)) { if (!off) return; things[c] = t = new Thing(); }
        if (off == t.off) return; t.off = off; if (off) t.r = c.GetComponentsInChildren<Renderer>(); foreach (var r in t.r) if (r) r.forceRenderingOff = off;
    }
}
