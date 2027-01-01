using System.Collections.Generic;
using UnityEngine;

// Builds each gun model once (parsing its mesh file on every weapon change cost a visible hitch) and hands out copies that share the meshes.
// Parts of one material are merged (the SAR-21 came as 60 separate parts = 60 draw calls), edges flatter than 35 degrees are shaded smooth,
// and the surfaces are told apart: phosphated steel, moulded polymer, oiled wood.
public static class GunKit
{
    public class Info { public GameObject proto; public float sightX, sightY, sightZ, relief, adsTime, sway, buttZ; public Vector3 muzzle; }
    static readonly Dictionary<string, Info> cache = new Dictionary<string, Info>();
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { cache.Clear(); mats.Clear(); }

    public static Info Get(string id)
    {
        if (cache.TryGetValue(id, out var info) && info.proto) return info;
        using var span = Hitch.Span("new gun");
        var ta = Resources.Load<TextAsset>("Guns/" + id); if (ta == null) { Debug.LogError("Missing gun mesh Guns/" + id); return null; }
        var g = JsonUtility.FromJson<GunFile>(ta.text); string file = id; if (id == "sar21pr") id = "sar21";   // the SAR-21 with its rail: the same rifle
        bool mirror = id == "awm" || id == "r870";   // these models came in mirrored: the real rifle's bolt and the shotgun's port are on the right
        info = new Info { sightY = g.sightY, sightZ = g.sightZ, relief = Mathf.Max(0.09f, g.relief), adsTime = g.adsTime, sway = g.sway, buttZ = g.bmin[2] };
        var root = new GameObject("proto_" + id); root.SetActive(false); if (Game.Root) root.transform.SetParent(Game.Root, false); info.proto = root;
        var groups = new Dictionary<(string, Material), List<Vector3>>(); var pivots = new Dictionary<string, Vector3>();
        float my = 0f; int mn = 0;
        foreach (var p in g.parts)
        {
            string n = string.IsNullOrEmpty(p.n) ? "" : p.n;
            if (n == "boltknob" && id == "awm") n = "";
            var pv = !string.IsNullOrEmpty(p.n) && p.pv != null && p.pv.Length == 3 ? new Vector3(p.pv[0], p.pv[1], p.pv[2]) : Vector3.zero;
            var off = Vector3.zero; if (n == "") off = pv; else if (!pivots.ContainsKey(n)) pivots[n] = pv; else off = pv - pivots[n];
            var key = (n, Mat(new Color(p.c[0], p.c[1], p.c[2]), id, p.n));
            if (!groups.TryGetValue(key, out var l)) groups[key] = l = new List<Vector3>();
            for (int i = 0; i < p.v.Length; i += 9)
            {
                List<Vector3> tri = null; bool stay = false, join = false;
                if (id == "r870" && p.c[0] > p.c[2] * 1.5f && p.v[i + 2] > 0.03f)
                {   // the wooden fore-end is the pump: a part of its own, so it can be worked
                    pivots["pump"] = Vector3.zero; var pk = ("pump", key.Item2); if (!groups.TryGetValue(pk, out tri)) groups[pk] = tri = new List<Vector3>();
                }
                Vector3 cen = new Vector3((p.v[i] + p.v[i + 3] + p.v[i + 6]) / 3f * (mirror ? -1f : 1f), (p.v[i + 1] + p.v[i + 4] + p.v[i + 7]) / 3f, (p.v[i + 2] + p.v[i + 5] + p.v[i + 8]) / 3f) + (n == "" ? off : Vector3.one * 99f);
                bool knob = id == "awm" && cen.x > 0.006f && cen.y < 0.075f && cen.z > -0.262f && cen.z < -0.205f && p.c[1] < 0.06f && cen.x + cen.y > 0.030f, lever = file == "sar21" && Mathf.Abs(cen.x) < 0.0075f && cen.y > 0.0778f && cen.y < 0.0945f && cen.z > 0.003f && cen.z < 0.0625f
                    || id == "p90" && Mathf.Abs(cen.x) > 0.0132f && In(p, i, off.y, 0.005f, 0.0225f, off.z, 0.144f, 0.1712f);   // the cocking levers: the SAR-21's under the scope, the P90's knobs on both sides
                knob |= id == "awm" && cen.z < -0.2580f && cen.z > -0.2640f && Mathf.Abs(cen.x + 0.013f) < 0.0125f && cen.y > 0.018f && cen.y < 0.044f && p.c[1] < 0.06f;   // the end of the bolt behind the receiver
                bool gone = id == "awm" && n == "" && In(p, i, off.y, 0.004f, 0.0500f, off.z, -0.2375f, -0.2245f); if (gone) continue;   // the model's bolt handle is a wire: a real one is built in Extra
                if (knob || lever) { pivots["bolt"] = Vector3.zero; var bk = ("bolt", key.Item2); if (!groups.TryGetValue(bk, out tri)) groups[bk] = tri = new List<Vector3>(); }   // the bolt handle, the cocking lever: parts that move
                if (id == "ak47" && n != "mag" && p.c[0] < 0.03f)
                {   // only the lower half of this model's magazine was marked as one
                    float cy = (p.v[i + 1] + p.v[i + 4] + p.v[i + 7]) / 3f + off.y + (n == "" ? 0f : pivots[n].y), cz = (p.v[i + 2] + p.v[i + 5] + p.v[i + 8]) / 3f + off.z + (n == "" ? 0f : pivots[n].z);
                    if (cy < 0.046f && cz > -0.056f && cz < 0.06f) { join = true; if (!pivots.ContainsKey("mag")) foreach (var q in g.parts) if (q.n == "mag") { pivots["mag"] = q.pv != null && q.pv.Length == 3 ? new Vector3(q.pv[0], q.pv[1], q.pv[2]) : Vector3.zero; break; } var mk = ("mag", Mat(new Color(p.c[0], p.c[1], p.c[2]), id, "mag")); if (!groups.TryGetValue(mk, out tri)) groups[mk] = tri = new List<Vector3>(); }
                }
                if (id == "mp5" && n != "mag" && pivots.ContainsKey("mag") && (p.v[i + 1] + p.v[i + 4] + p.v[i + 7]) / 3f + off.y + (n == "" ? 0f : pivots[n].y) < -0.10f && (p.v[i + 2] + p.v[i + 5] + p.v[i + 8]) / 3f + off.z + (n == "" ? 0f : pivots[n].z) > 0.05f)
                { join = true; var fk = ("mag", key.Item2); if (!groups.TryGetValue(fk, out tri)) groups[fk] = tri = new List<Vector3>(); }   // a corner of the magazine's floor plate had stayed behind on the gun
                if (id == "mp5" && n == "mag" && UmpWell(p, i, off + pivots[n]) || id == "p90" && n == "mag" && P90Frame(p, i, off + pivots[n]))
                { stay = true; var gk = ("", key.Item2); if (!groups.TryGetValue(gk, out tri)) groups[gk] = tri = new List<Vector3>(); }   // the magazine well (the sight's legs) had been marked as magazine
                if (id == "m16a4" && n == "mag")
                {   // the model's magazine part came with the trigger guard and the inside of the well: only what is below the well is the magazine
                    float cy = (p.v[i + 1] + p.v[i + 4] + p.v[i + 7]) / 3f + off.y + pivots[n].y, cz = (p.v[i + 2] + p.v[i + 5] + p.v[i + 8]) / 3f + off.z + pivots[n].z;
                    if (cz < -0.095f || Rim(p, i, off + pivots[n])) { stay = true; var gk = ("", key.Item2); if (!groups.TryGetValue(gk, out tri)) groups[gk] = tri = new List<Vector3>(); }
                }
                for (int k = 0; k < 3; k++)
                {
                    int j = i + 3 * (mirror ? 2 - k : k);
                    var v = new Vector3((p.v[j] + off.x) * (mirror ? -1f : 1f), p.v[j + 1] + off.y, p.v[j + 2] + off.z); if (stay) v += pivots[n]; else if (join) v += (n == "" ? Vector3.zero : pivots[n]) - pivots["mag"];
                    if (id == "awm") v.y -= AwmGrip(v);
                    (tri ?? l).Add(v);
                    if (n != "mag" && v.z + (n == "" ? 0f : pivots[n].z) > g.bmax[2] - 0.004f) { my += v.y + (n == "" ? 0f : pivots[n].y); mn++; }
                }
            }
        }
        info.muzzle = new Vector3(0f, mn > 0 ? my / mn : 0f, g.bmax[2]);
        if (id == "sar21") SarWell(groups, pivots); else if (id == "m16a4" || id == "p90" || id == "awm") Extra(id, groups, pivots);
        foreach (var kv in groups)
        {
            Transform parent = root.transform;
            if (kv.Key.Item1 != "")
            {
                parent = root.transform.Find(kv.Key.Item1);
                if (parent == null) { parent = new GameObject(kv.Key.Item1).transform; parent.SetParent(root.transform, false); parent.localPosition = pivots[kv.Key.Item1]; }
            }
            var vs = kv.Value.ToArray(); var tr = new int[vs.Length]; for (int i = 0; i < tr.Length; i++) tr[i] = i;
            var m = new Mesh { name = id + "_" + kv.Key.Item1, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.vertices = vs; m.triangles = tr; m.normals = Smooth(vs, 35f); m.RecalculateBounds();
            var go = GameKit.Render(parent, "part", m, kv.Key.Item2); go.layer = Human.LAYER;
        }
        // these two models came without a magazine of their own; it sits inside the grip (the stock) and shows when it is changed
        if (id == "glock17") Mag(root.transform, new Vector3(0f, -0.022f, -0.060f), new Vector3(0.020f, 0.105f, 0.030f), 17f); else if (id == "awm") Mag(root.transform, new Vector3(-0.014f, -0.030f, -0.155f), new Vector3(0.018f, 0.110f, 0.082f), 0f);
        if (id == "ak47")
        {   // its model has no charging handle: a steel hook on the right of the bolt carrier
            var mb = new GameKit.MB(); mb.Box(new Vector3(-0.012f, -0.0045f, -0.0055f), new Vector3(0.012f, 0.0045f, 0.0055f), 1, 1, true, true); mb.Box(new Vector3(0.008f, -0.006f, -0.0045f), new Vector3(0.014f, 0.014f, 0.0085f), 1, 1, true, true);
            var t = new GameObject("bolt").transform; t.SetParent(root.transform, false); t.localPosition = new Vector3(0.025f, 0.086f, 0.020f); GameKit.Render(t, "part", mb.ToMesh(), Mat(new Color(0.038f, 0.038f, 0.037f), "ak47", "handle")).layer = Human.LAYER;
        }
        GunSights.Fit(id, root.transform, info);
        cache[file] = info; return info;
    }

    static bool P90Frame(GunPart p, int i, Vector3 o) { float x = Mathf.Abs((p.v[i] + p.v[i + 3] + p.v[i + 6]) / 3f + o.x), y = (p.v[i + 1] + p.v[i + 4] + p.v[i + 7]) / 3f + o.y, z = (p.v[i + 2] + p.v[i + 5] + p.v[i + 8]) / 3f + o.z; 
        bool legs = z > 0.03f && z < 0.08f; for (int k = 0; k < 3; k++) { float vx = Mathf.Abs(p.v[i + 3 * k] + o.x); legs &= vx > 0.0174f; }
        return legs || z > 0.02f && (y > 0.0595f || x > 0.0205f && y > 0.045f) || z > 0.150f || z > 0.135f && y > 0.0555f;   // the sight's legs, a sliver under the sight
    }
    // the model's grip is two fingers short of a hand: it goes on for another two centimetres
    static float AwmGrip(Vector3 v) => v.z > -0.264f || v.z < -0.40f ? 0f : 0.022f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.055f, -0.095f, v.y)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.385f, -0.310f, v.z));
    static bool In(GunPart p, int i, float oy, float y0, float y1, float oz, float z0, float z1) { for (int k = 0; k < 3; k++) { float y = p.v[i + 3 * k + 1] + oy, z = p.v[i + 3 * k + 2] + oz; if (y < y0 || y > y1 || z < z0 || z > z1) return false; } return true; }
    // the lip round the mouth of the M16's magazine well: all of a face lies above the slanting edge
    static bool Rim(GunPart p, int i, Vector3 o) { for (int k = 0; k < 3; k++) if (p.v[i + 3 * k + 1] + o.y < -0.0145f + 0.2256f * (p.v[i + 3 * k + 2] + o.z + 0.087f) - 0.001f) return false; return true; }
    // what these models lack: the part of the magazine that stands in the well and the well's inside, the crack behind the P90's trigger, the body of the AWM's bolt
    static void Extra(string id, Dictionary<(string, Material), List<Vector3>> groups, Dictionary<string, Vector3> pivots)
    {
        List<Vector3> Most(string n) { List<Vector3> m = null; foreach (var kv in groups) if (kv.Key.Item1 == n && (m == null || kv.Value.Count > m.Count)) m = kv.Value; return m; }
        var body = Most("");
        if (id == "p90") { for (int k = -1; k <= 1; k += 2) Block(body, Vector3.zero, k * 0.0126f - 0.0006f, k * 0.0126f + 0.0006f, new Vector2(0.003f, 0.174f), new Vector2(0.024f, 0.174f), new Vector2(0.024f, 0.142f), new Vector2(0.003f, 0.142f)); /* behind the knobs */ Block(body, Vector3.zero, -0.0060f, 0.0060f, new Vector2(-0.0415f, 0.0745f), new Vector2(-0.0135f, 0.0745f), new Vector2(-0.0135f, 0.0645f), new Vector2(-0.0415f, 0.0645f)); foreach (var z in new[] { new Vector2(-0.063f, -0.052f), new Vector2(0.020f, 0.052f), new Vector2(0.065f, 0.170f) }) Block(body, Vector3.zero, -0.0030f, 0.0030f, new Vector2(0.0180f, z.x), new Vector2(0.0278f, z.x), new Vector2(0.0278f, z.y), new Vector2(0.0180f, z.y)); /* the daylight between the magazine and the receiver */ return; }
        if (id == "m16a4")
        {
            Block(Most("mag"), -pivots["mag"], -0.0112f, 0.0112f, new Vector2(0.002f, 0.0010f), new Vector2(0.042f, -0.0005f), new Vector2(0.046f, -0.0700f), new Vector2(-0.003f, -0.0722f));
            for (int k = -1; k <= 1; k += 2) Block(body, Vector3.zero, k * 0.0150f - 0.0015f, k * 0.0150f + 0.0015f, new Vector2(0.0050f, 0.0060f), new Vector2(0.048f, 0.0060f), new Vector2(0.048f, -0.0790f), new Vector2(-0.0120f, -0.0790f));
            Block(body, Vector3.zero, -0.0145f, 0.0145f, new Vector2(0.0050f, 0.0060f), new Vector2(0.048f, 0.0060f), new Vector2(0.048f, 0.0032f), new Vector2(0.0050f, 0.0032f));
            Block(body, Vector3.zero, -0.0145f, 0.0145f, new Vector2(-0.0120f, -0.0790f), new Vector2(0.048f, -0.0790f), new Vector2(0.048f, -0.0755f), new Vector2(-0.0110f, -0.0755f));
            Block(body, Vector3.zero, -0.0145f, 0.0145f, new Vector2(0.0465f, 0.0060f), new Vector2(0.049f, 0.0060f), new Vector2(0.049f, -0.0790f), new Vector2(0.0465f, -0.0790f)); return;
        }
        var bolt = Most("bolt"); if (bolt == null) return; const int N = 14; Vector3 c = new Vector3(-0.013f, 0.0325f, 0f);
        void Tube(float r, float z0, float z1) { for (int i = 0; i < N; i++) { float a = i * 2f * Mathf.PI / N, b = (i + 1) * 2f * Mathf.PI / N; Vector3 A = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r, B = c + new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f) * r, z = Vector3.forward; foreach (var q in new[] { A + z * z0, B + z * z1, A + z * z1, A + z * z0, B + z * z0, B + z * z1, c + z * z0, B + z * z0, A + z * z0, c + z * z1, A + z * z1, B + z * z1 }) bolt.Add(q); } }
        Tube(0.0080f, -0.258f, -0.115f); Tube(0.0104f, -0.2375f, -0.2245f);
        // the handle: a tapered arm out to the right and down, with a ball the size of a thumb joint
        Vector3 a0 = c + new Vector3(0.004f, -0.001f, -0.231f), a1 = new Vector3(0.0345f, 0.0115f, -0.231f), dir = (a1 - a0).normalized, u1 = Vector3.forward, u2 = Vector3.Cross(dir, u1); const float R0 = 0.0050f, R1 = 0.0040f, B = 0.0092f;
        void Tri(Vector3 p, Vector3 q, Vector3 r, Vector3 mid) { if (Vector3.Dot(Vector3.Cross(q - p, r - p), (p + q + r) / 3f - mid) < 0f) (q, r) = (r, q); bolt.Add(p); bolt.Add(q); bolt.Add(r); }
        for (int i = 0; i < N; i++) { float s = i * 2f * Mathf.PI / N, t = (i + 1) * 2f * Mathf.PI / N; Vector3 S(float k) => u1 * Mathf.Cos(k) + u2 * Mathf.Sin(k); Vector3 mid = (a0 + a1) * 0.5f; Tri(a0 + S(s) * R0, a1 + S(s) * R1, a1 + S(t) * R1, mid); Tri(a0 + S(s) * R0, a1 + S(t) * R1, a0 + S(t) * R0, mid);
            for (int j = 0; j < 8; j++) { float e0 = j * Mathf.PI / 8f, e1 = (j + 1) * Mathf.PI / 8f; Vector3 Q(float k, float e) => a1 + (S(k) * Mathf.Sin(e) + dir * Mathf.Cos(e)) * B; if (j > 0) Tri(Q(s, e0), Q(t, e0), Q(s, e1), a1); if (j < 7) Tri(Q(t, e0), Q(t, e1), Q(s, e1), a1); } }
    }
    // the lip round the bottom of the UMP's magazine well
    static bool UmpWell(GunPart p, int i, Vector3 o) { bool wide = false; float y = (p.v[i + 1] + p.v[i + 4] + p.v[i + 7]) / 3f + o.y; for (int k = 0; k < 3; k++) wide |= Mathf.Abs(p.v[i + 3 * k] + o.x) > 0.0145f; return y > -0.03f && (wide || p.c[0] > 0.045f); }
    // the model's magazine and its well were torn where they met: both are cut back to clean edges, the magazine goes on up into the gun, and the well gets four proper walls
    static void SarWell(Dictionary<(string, Material), List<Vector3>> groups, Dictionary<string, Vector3> pivots)
    {
        List<Vector3> body = null, mag = null; int most = 0; Vector3 pv = pivots["mag"];
        foreach (var kv in groups) { if (kv.Key.Item1 == "mag") mag = kv.Value; else if (kv.Key.Item1 == "" && kv.Value.Count > most) { most = kv.Value.Count; body = kv.Value; } }
        foreach (var kv in groups)
        {
            if (kv.Key.Item1 != "mag" && kv.Key.Item1 != "") continue; bool m = kv.Key.Item1 == "mag"; var l = kv.Value; int o = 0;
            for (int i = 0; i + 2 < l.Count; i += 3)
            {
                Vector3 a = l[i], b = l[i + 1], c = l[i + 2], g = (a + b + c) / 3f; bool cut;
                if (m) { g += pv; cut = g.y > -0.0485f + (g.z + 0.151f) * 0.108f; } else cut = Mathf.Min(a.y, Mathf.Min(b.y, c.y)) < -0.031f && g.z > -0.25f && g.z < -0.145f;
                if (!cut) { l[o++] = a; l[o++] = b; l[o++] = c; }
            }
            l.RemoveRange(o, l.Count - o);
        }
        // each block: front low, front high, back high, back low (y, z), half width or the two sides
        Block(mag, -pv, -0.0119f, 0.0119f, new Vector2(-0.0505f, -0.1514f), new Vector2(-0.006f, -0.1604f), new Vector2(-0.006f, -0.2302f), new Vector2(-0.0577f, -0.2203f));
        Block(body, Vector3.zero, -0.0168f, -0.0128f, new Vector2(-0.032f, -0.1475f), new Vector2(-0.006f, -0.1475f), new Vector2(-0.006f, -0.2415f), new Vector2(-0.036f, -0.2415f));
        Block(body, Vector3.zero, 0.0128f, 0.0168f, new Vector2(-0.032f, -0.1475f), new Vector2(-0.006f, -0.1475f), new Vector2(-0.006f, -0.2415f), new Vector2(-0.036f, -0.2415f));
        Block(body, Vector3.zero, -0.0128f, 0.0128f, new Vector2(-0.032f, -0.1475f), new Vector2(-0.006f, -0.1475f), new Vector2(-0.006f, -0.1520f), new Vector2(-0.0322f, -0.1520f));
        Block(body, Vector3.zero, -0.0128f, 0.0128f, new Vector2(-0.0355f, -0.2290f), new Vector2(-0.006f, -0.2330f), new Vector2(-0.006f, -0.2415f), new Vector2(-0.036f, -0.2415f));
    }
    static void Block(List<Vector3> l, Vector3 off, float x0, float x1, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        var q = new Vector3[8]; var s = new[] { a, b, c, d }; Vector3 mid = Vector3.zero; for (int i = 0; i < 4; i++) { q[i] = new Vector3(x0, s[i].x, s[i].y) + off; q[i + 4] = new Vector3(x1, s[i].x, s[i].y) + off; mid += (q[i] + q[i + 4]) / 8f; }
        void F(int i, int j, int k, int m) { bool flip = Vector3.Dot(Vector3.Cross(q[j] - q[i], q[k] - q[i]), q[i] - mid) < 0f; if (flip) (j, m) = (m, j); l.Add(q[i]); l.Add(q[j]); l.Add(q[k]); l.Add(q[i]); l.Add(q[k]); l.Add(q[m]); }
        F(0, 1, 2, 3); F(4, 5, 6, 7); for (int i = 0; i < 4; i++) F(i, (i + 1) % 4, (i + 1) % 4 + 4, i + 4);
    }
    static void Mag(Transform gun, Vector3 at, Vector3 size, float rake)
    {
        var mb = new GameKit.MB(); mb.Box(-size * 0.5f, size * 0.5f, 1, 1, true, true, 0f, Matrix4x4.Rotate(Quaternion.Euler(rake, 0f, 0f))); mb.Box(new Vector3(-size.x * 0.56f, -size.y * 0.56f, -size.z * 0.54f), new Vector3(size.x * 0.56f, -size.y * 0.47f, size.z * 0.56f), 1, 1, true, true, 0f, Matrix4x4.Rotate(Quaternion.Euler(rake, 0f, 0f)));
        var t = new GameObject("mag").transform; t.SetParent(gun, false); t.localPosition = at; GameKit.Render(t, "part", mb.ToMesh(), Mat(new Color(0.038f, 0.038f, 0.037f))).layer = Human.LAYER;
    }

    public static Transform Spawn(string id, Transform parent, out Info info)
    {
        info = Get(id); if (info == null) return new GameObject(id).transform;
        var t = Object.Instantiate(info.proto, parent, false).transform; t.gameObject.SetActive(true); return t;
    }

    // corner normals for an unshared triangle list: the area-weighted mean of the faces around each point that lie within 'crease' degrees of this one
    public static Vector3[] Smooth(Vector3[] v, float crease)
    {
        int nt = v.Length / 3; var fn = new Vector3[nt]; var un = new Vector3[nt]; var at = new Dictionary<Vector3Int, List<int>>(v.Length);
        Vector3Int K(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1e4f), Mathf.RoundToInt(p.y * 1e4f), Mathf.RoundToInt(p.z * 1e4f));
        for (int i = 0; i < nt; i++)
        {
            fn[i] = Vector3.Cross(v[3 * i + 1] - v[3 * i], v[3 * i + 2] - v[3 * i]) * 1e4f; un[i] = fn[i].normalized;
            for (int k = 0; k < 3; k++) { var key = K(v[3 * i + k]); if (!at.TryGetValue(key, out var l)) at[key] = l = new List<int>(6); l.Add(i); }
        }
        float cs = Mathf.Cos(crease * Mathf.Deg2Rad); var o = new Vector3[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 u = un[i / 3], sum = Vector3.zero;
            foreach (int j in at[K(v[i])]) if (Vector3.Dot(un[j], u) >= cs) sum += fn[j];
            o[i] = sum.sqrMagnitude > 1e-12f ? sum.normalized : (u.sqrMagnitude > 0.5f ? u : Vector3.up);
        }
        return o;
    }

    // kind: 0 polymer (fine moulded grain), 1 phosphated / blued steel (satin, handling polish), 2 oiled wood (grain along the gun)
    public static Material Mat(Color c, string id = null, string part = null)
    {
        int kind; float g = c.grayscale;
        bool wood = c.r > c.b * 1.5f && c.r > 0.07f;
        if (wood) { kind = 2; c = new Color(0.29f, 0.145f, 0.065f); }
        else if (id == "p90") { kind = 0; float k = 0.040f + 0.035f * g; c = new Color(k, k, k * 1.03f); }                                    // its greys were baked shading
        else if (id == "sar21" && g > 0.28f) { kind = 1; c = new Color(0.060f, 0.062f, 0.066f); }                                              // barrel, scope tube, handguard fittings
        else if (id == "sar21") { kind = 0; c = new Color(0.040f, 0.043f, 0.041f); }   // (black, as in the brochure)
                                                                   // olive-drab polymer body
        else if (id == "awm" && c.g > 0.08f) { kind = 0; c = new Color(0.105f, 0.120f, 0.075f); }                                               // green stock sides
        else { kind = part == "slide" || part == "handle" || Mathf.Abs(g - 0.04f) < 0.004f || g > 0.08f ? 1 : 0; float k = Mathf.Clamp(g, 0.022f, 0.085f); c = new Color(k, k, k * 1.04f); }
        string key = kind + "/" + ColorUtility.ToHtmlStringRGB(c);
        if (mats.TryGetValue(key, out var m) && m) return m;
        var sh = Shader.Find("FreeRoam/Gun");
        if (sh != null) { m = new Material(sh) { name = "gun_" + key }; m.SetFloat("_Kind", kind); CityArt.Bind(m); }
        else m = new Material(GameKit.Mat(c, 0.3f));
        m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", kind == 1 ? 0.85f : 0f); m.SetFloat("_Smoothness", kind == 1 ? 0.52f : kind == 2 ? 0.42f : 0.30f); m.enableInstancing = true;
        mats[key] = m; return m;
    }
}
