using System;
using System.Collections.Generic;
using UnityEngine;

// What the player wears, seen on his body. Soft things (vests, jackets, trousers, straps) are cut out of the surface of his own clothes and lifted off it by their thickness, so they fit and bend with him;
// hard things (helmets, plates, pouches, bags) are built to his measures and hang on the nearest bones. Every piece is made once and kept; the clothes underneath are his own, dyed.
public static class GearLook
{
    public struct Set
    {
        public string head, body, legs, feet, bag; public int outfit;
        public static Set Of(Gear g) { string W(Gear.Wear w) => g.worn.TryGetValue(w, out var a) ? a.id : null; return new Set { head = W(Gear.Wear.Head), body = W(Gear.Wear.Body), legs = W(Gear.Wear.Legs), feet = W(Gear.Wear.Feet), bag = g.bag, outfit = g.outfit }; }
        public Set With(Gear.Armour a) { var s = this; if (a == null) return s; if (a.where == Gear.Wear.Head) s.head = a.id; else if (a.where == Gear.Wear.Body) s.body = a.id; else if (a.where == Gear.Wear.Legs) s.legs = a.id; else s.feet = a.id; return s; }
    }

    // ---------- the measured body ----------
    class Part { public Vector3[] v, n; public int[] t; public float[][] w; }
    static readonly Dictionary<string, Part> parts = new Dictionary<string, Part>(); static string[] bones; static Matrix4x4[] bind; static bool read;
    static Vector3 jHips, jChest, jNeck, jSh, jKnee, jAnkle, jHip; static float jWrist; static int iChest, iHead, iSpine;
    static float chin, crown, hem, cuff, sleeve;   // the lowest point of the face, the top of the skull, the lower edge of the top, of the shorts, and how far out the sleeves reach
    static Vector3[] hairV, hairN; static Vector2[] hairUV; static int[] hairT; static float[][] hairW; static Material hairM;   // the hair with its texture, to be pressed flat under a helmet
    class Built { public Mesh mesh; public Material[] mats; }
    static readonly Dictionary<string, Built> made = new Dictionary<string, Built>(); static Material visor; static Texture2D weave;
    static Dressing mine; static int version; static Human on;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { parts.Clear(); bones = null; bind = null; read = false; foreach (var b in made.Values) if (b != null && b.mesh) UnityEngine.Object.Destroy(b.mesh); made.Clear(); visor = null; weave = null; hairV = hairN = null; hairUV = null; hairT = null; hairW = null; hairM = null; mine = null; version = -1; on = null; }

    static readonly HumanBodyBones[] wanted = { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head, HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm,
        HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes };

    static string Kind(string material) { string s = material.ToLowerInvariant(); return s.Contains("top") ? "top" : s.Contains("bottom") ? "bottom" : s.Contains("shoe") ? "shoes" : s.Contains("hair") ? "hair" : s.Contains("lash") ? null : s.Contains("body") ? "skin" : null; }

    // The model's meshes cannot be read in the built game, but a pose of them can be baked. How strongly each bone holds each point is found by moving the bones one at a time and looking how far the points follow.
    static bool Read()
    {
        if (read) return parts.Count > 0; read = true; var pf = Resources.Load<GameObject>("People/Remy"); if (!pf) return false; using var span = Hitch.Span("body measured");
        var g = UnityEngine.Object.Instantiate(pf, new Vector3(0f, -600f, 0f), Quaternion.identity); var root = g.transform; var temp = new Mesh();
        try
        {
            if (!g.TryGetComponent<Animator>(out var an) || !an.isHuman) return false; var b = new List<Transform>(); foreach (var h in wanted) { var t = an.GetBoneTransform(h); if (t && !b.Contains(t)) b.Add(t); } if (b.Count < 14) return false;
            Scale(root, an); int B = b.Count; bones = new string[B]; bind = new Matrix4x4[B]; var toRoot = Matrix4x4.Translate(-root.position); for (int i = 0; i < B; i++) { bones[i] = b[i].name; bind[i] = b[i].worldToLocalMatrix * toRoot.inverse; }   // measured in metres from the feet, at the player's height
            Vector3 J(HumanBodyBones h) { var t = an.GetBoneTransform(h); return t ? toRoot.MultiplyPoint3x4(t.position) : Vector3.zero; } int I(HumanBodyBones h) { var t = an.GetBoneTransform(h); return t ? b.IndexOf(t) : 0; }
            jHips = J(HumanBodyBones.Hips); jChest = J(HumanBodyBones.Chest); jNeck = J(HumanBodyBones.Neck); jSh = J(HumanBodyBones.RightUpperArm); jSh.x = Mathf.Abs(jSh.x); jHip = J(HumanBodyBones.RightUpperLeg); jHip.x = Mathf.Abs(jHip.x); jKnee = J(HumanBodyBones.RightLowerLeg); jKnee.x = Mathf.Abs(jKnee.x); jAnkle = J(HumanBodyBones.RightFoot); jAnkle.x = Mathf.Abs(jAnkle.x); jWrist = Mathf.Abs(J(HumanBodyBones.RightHand).x);
            iChest = I(HumanBodyBones.UpperChest); if (iChest <= 0) iChest = I(HumanBodyBones.Chest); iHead = I(HumanBodyBones.Head); iSpine = I(HumanBodyBones.Spine); an.enabled = false;
            var up = new int[B]; for (int i = 0; i < B; i++) { up[i] = -1; for (var t = b[i].parent; t && up[i] < 0; t = t.parent) up[i] = b.IndexOf(t); }   // the next bone above
            foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mats = r.sharedMaterials; bool any = false; foreach (var m in mats) any |= m && Kind(m.name) != null; if (!any || !r.sharedMesh) continue;
                r.BakeMesh(temp, true); var M = toRoot * r.transform.localToWorldMatrix; var v = temp.vertices; var n = temp.normals; var uv = temp.uv; int V = v.Length; if (V == 0) continue; var tris = new List<int[]>(); for (int s = 0; s < temp.subMeshCount; s++) tris.Add(Indices(temp, r.sharedMesh, s));
                for (int i = 0; i < V; i++) { v[i] = M.MultiplyPoint3x4(v[i]); if (i < n.Length) n[i] = M.MultiplyVector(n[i]).normalized; } if (n.Length != V) n = null;
                var w = new float[V][]; for (int i = 0; i < V; i++) w[i] = new float[B]; const float STEP = 0.1f;
                for (int k = 0; k < B; k++)
                {
                    Vector3 at = b[k].position; b[k].position = at + Vector3.up * STEP; r.BakeMesh(temp, true); var q = temp.vertices; b[k].position = at; if (q.Length != V) return false;
                    for (int i = 0; i < V; i++) { float d = Mathf.Clamp01((M.MultiplyPoint3x4(q[i]).y - v[i].y) / STEP); if (d < 0.01f) continue; w[i][k] += d; if (up[k] >= 0) w[i][up[k]] -= d; }   // a bone takes along everything that hangs on it: what its children hold is not its own
                }
                for (int i = 0; i < V; i++) { float s = 0f; for (int k = 0; k < B; k++) { if (w[i][k] < 0.01f) w[i][k] = 0f; s += w[i][k]; } if (s < 0.01f) w[i][0] = 1f; else for (int k = 0; k < B; k++) w[i][k] /= s; }
                for (int s = 0; s < tris.Count; s++) { string kind = s < mats.Length && mats[s] ? Kind(mats[s].name) : null; if (kind == null) continue; if (kind == "hair") { hairV = v; hairN = n; hairUV = uv; hairT = tris[s]; hairW = w; hairM = mats[s]; } var part = Weld(v, n, w, tris[s]); if (!parts.TryGetValue(kind, out var have) || have.v.Length < part.v.Length) parts[kind] = part; }   // (the eyes are drawn with the skin's material)
            }
            foreach (var need in new[] { "top", "bottom", "shoes", "skin" }) if (!parts.ContainsKey(need)) { parts.Clear(); return false; }
            chin = 9f; crown = 0f; var sk = parts["skin"]; for (int i = 0; i < sk.v.Length; i++) if (sk.w[i][iHead] > 0.6f) { chin = Mathf.Min(chin, sk.v[i].y); crown = Mathf.Max(crown, sk.v[i].y); }
            hem = 9f; var tp = parts["top"]; for (int i = 0; i < tp.v.Length; i++) if (Mathf.Abs(tp.v[i].x) < jSh.x) hem = Mathf.Min(hem, tp.v[i].y); Edges(); return crown > chin;
        }
        catch (Exception e) { Debug.LogException(e); parts.Clear(); return false; }
        finally { UnityEngine.Object.Destroy(temp); UnityEngine.Object.Destroy(g); }
    }
    // the model at the height the player has in the game (Human does the same: the head joint sits at 0.87 of the height)
    public static void Scale(Transform model, Animator an) { var hd = an ? an.GetBoneTransform(HumanBodyBones.Head) : null; if (!hd) return; float h = (hd.position.y - model.position.y) / 0.87f; if (h > 0.3f) model.localScale *= HEIGHT / h; }
    const float HEIGHT = 1.76f;
    // the triangles of one detail level: the finest of at most 6000 triangles
    static int[] Indices(Mesh baked, Mesh src, int s)
    {
        var all = baked.GetIndices(s); if (src.lodCount < 2) return all;
        try
        {
            int total = 0, pick = src.lodCount - 1; for (int l = src.lodCount - 1; l >= 0; l--) { int n = (int)src.GetLod(s, l).indexCount; total += n; if (n <= 18000) pick = l; } if (all.Length < total) return all;   // only one level was baked
            var r = src.GetLod(s, pick); var o = new int[r.indexCount]; Array.Copy(all, (int)r.indexStart, o, 0, o.Length); return o;
        }
        catch (Exception) { return all; }   // (a mesh that does not tell its levels: all of them, one over the other, look the same)
    }
    static void Edges() { cuff = 9f; foreach (var q in parts["bottom"].v) cuff = Mathf.Min(cuff, q.y); sleeve = 0f; foreach (var q in parts["top"].v) sleeve = Mathf.Max(sleeve, Mathf.Abs(q.x)); }
    // points that share a place become one (the texture's seams would tear a layer open), with one smooth normal
    static Part Weld(Vector3[] v, Vector3[] n, float[][] w, int[] t)
    {
        var at = new Dictionary<Vector3Int, int>(); var map = new Dictionary<int, int>(); var pv = new List<Vector3>(); var pn = new List<Vector3>(); var first = new List<Vector3>(); var pw = new List<float[]>(); var pt = new List<int>(t.Length);
        int V(int i)
        {
            if (map.TryGetValue(i, out int k)) return k; var key = Vector3Int.RoundToInt(v[i] * 5000f); if (!at.TryGetValue(key, out k)) { k = pv.Count; at[key] = k; pv.Add(v[i]); pn.Add(Vector3.zero); first.Add(n != null ? n[i] : Vector3.up); pw.Add(w[i]); } map[i] = k; return k;
        }
        for (int i = 0; i + 2 < t.Length; i += 3) { int a = V(t[i]), b = V(t[i + 1]), c = V(t[i + 2]); if (a == b || b == c || a == c) continue; pt.Add(a); pt.Add(b); pt.Add(c); var f = Vector3.Cross(pv[b] - pv[a], pv[c] - pv[a]); pn[a] += f; pn[b] += f; pn[c] += f; }
        for (int i = 0; i < pn.Count; i++) { float m = pn[i].magnitude; pn[i] = m > 1e-9f ? pn[i] / m : first[i]; }
        return new Part { v = pv.ToArray(), n = pn.ToArray(), w = pw.ToArray(), t = pt.ToArray() };
    }

    // ---------- cutting and building ----------
    class Cloth { public Material mat; public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<float[]> w = new List<float[]>(); public readonly List<int> t = new List<int>(); public Cloth(Material m) { mat = m; }
        public int Add(Vector3 p, Vector3 nn, float[] ww) { v.Add(p); n.Add(nn); uv.Add(new Vector2((p.x + p.z) * 12f, p.y * 12f)); w.Add(ww); return v.Count - 1; }
        public void Tri(int a, int b, int c) { if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), n[a]) >= 0f) { t.Add(a); t.Add(b); t.Add(c); } else { t.Add(a); t.Add(c); t.Add(b); } } }

    // the surface of s where keep > 0, lifted by thick, its edges turned in to the cloth underneath
    static void Layer(Cloth o, Part s, Func<Vector3, float> keep, Func<Vector3, Vector3, float> thick)
    {
        int V = s.v.Length; var k = new float[V]; for (int i = 0; i < V; i++) k[i] = keep(s.v[i]); var have = new Dictionary<long, int>(); int from = o.v.Count; var low = new List<Vector3>(); var tris = new List<int>();
        int Put(Vector3 p, Vector3 n, float[] w) { low.Add(p - n * 0.003f); return o.Add(p + n * thick(p, n), n, w) - from; }
        int Whole(int i) { if (have.TryGetValue(i, out int x)) return x; return have[i] = Put(s.v[i], s.n[i], s.w[i]); }
        int Cut(int a, int b)
        {
            if (a > b) (a, b) = (b, a); long key = (a + 1L) * V + b + V; if (have.TryGetValue(key, out int x)) return x; float u = Mathf.Clamp01(k[a] / (k[a] - k[b])); var w = new float[s.w[a].Length]; for (int i = 0; i < w.Length; i++) w[i] = Mathf.Lerp(s.w[a][i], s.w[b][i], u);
            return have[key] = Put(Vector3.Lerp(s.v[a], s.v[b], u), Vector3.Slerp(s.n[a], s.n[b], u).normalized, w);
        }
        var poly = new int[4];
        for (int i = 0; i < s.t.Length; i += 3)
        {
            int c = 0; for (int e = 0; e < 3; e++) { int a = s.t[i + e], b = s.t[i + (e + 1) % 3]; bool ia = k[a] > 0f, ib = k[b] > 0f; if (ia) poly[c++] = Whole(a); if (ia != ib) poly[c++] = Cut(a, b); }
            for (int e = 1; e + 1 < c; e++) if (poly[0] != poly[e] && poly[e] != poly[e + 1] && poly[0] != poly[e + 1]) { tris.Add(poly[0]); tris.Add(poly[e]); tris.Add(poly[e + 1]); }
        }
        foreach (int i in tris) o.t.Add(from + i);
        // the rim: every edge that belongs to one triangle only
        var edge = new Dictionary<long, (int a, int b, int c)>(); int n0 = low.Count + 1; for (int i = 0; i < tris.Count; i += 3) for (int e = 0; e < 3; e++) { int a = tris[i + e], b = tris[i + (e + 1) % 3], c = tris[i + (e + 2) % 3]; long key = Mathf.Min(a, b) * (long)n0 + Mathf.Max(a, b); if (!edge.Remove(key)) edge[key] = (a, b, c); }
        foreach (var (a, b, c) in edge.Values)
        {
            Vector3 pa = o.v[from + a], pb = o.v[from + b], outw = Vector3.Cross(pb - pa, o.n[from + a]); if (outw.sqrMagnitude < 1e-14f) continue; outw.Normalize(); if (Vector3.Dot(outw, o.v[from + c] - pa) > 0f) outw = -outw;
            int q0 = o.Add(pa, outw, o.w[from + a]), q1 = o.Add(pb, outw, o.w[from + b]), q2 = o.Add(low[b], outw, o.w[from + b]), q3 = o.Add(low[a], outw, o.w[from + a]); o.Tri(q0, q1, q2); o.Tri(q0, q2, q3);
        }
    }

    // something hard: it hangs where the clothes nearest to 'at' hang, or on one bone
    static void Hard(Cloth o, GameKit.MB mb, float[] w) { int from = o.v.Count; for (int i = 0; i < mb.v.Count; i++) { o.v.Add(mb.v[i]); o.n.Add(mb.n[i]); o.uv.Add(new Vector2((mb.v[i].x + mb.v[i].z) * 12f, mb.v[i].y * 12f)); o.w.Add(w); } foreach (int i in mb.t) o.t.Add(from + i); }
    static float[] Near(string part, Vector3 at) { var s = parts[part]; int best = 0; float bd = float.MaxValue; for (int i = 0; i < s.v.Length; i++) { float d = (s.v[i] - at).sqrMagnitude; if (d < bd) { bd = d; best = i; } } return s.w[best]; }
    static float[] Only(int bone) { var w = new float[bones.Length]; w[bone] = 1f; return w; }

    static void Face(GameKit.MB mb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outw)
    {
        Vector3 n = Vector3.Cross(b - a, d - a); if (n.sqrMagnitude < 1e-14f) n = Vector3.Cross(c - b, d - b); if (n.sqrMagnitude < 1e-14f) return; n.Normalize(); if (Vector3.Dot(n, outw) < 0f) { (b, d) = (d, b); n = -n; } mb.Quad(a, b, c, d, n, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
    }
    // a box with chamfered front edges: a plate, a pouch, a pad. size.z: how far it stands out along q * forward
    static void Slab(GameKit.MB mb, Vector3 c, Vector3 size, float bevel, Quaternion q)
    {
        float x = size.x * 0.5f, y = size.y * 0.5f, z = size.z * 0.5f, i = Mathf.Min(bevel, Mathf.Min(x, y) * 0.8f), m = z - Mathf.Min(bevel, size.z * 0.8f); Vector3 P(float a, float b, float d) => c + q * new Vector3(a, b, d);
        Face(mb, P(-x + i, -y + i, z), P(-x + i, y - i, z), P(x - i, y - i, z), P(x - i, -y + i, z), q * Vector3.forward);
        foreach (var (sx, sy) in new[] { (1f, 0f), (-1f, 0f), (0f, 1f), (0f, -1f) })
        {
            Vector3 a0, a1, b0, b1, c0, c1; if (sx != 0f) { a0 = P(sx * x, -y, -z); a1 = P(sx * x, y, -z); b0 = P(sx * x, -y, m); b1 = P(sx * x, y, m); c0 = P(sx * (x - i), -y + i, z); c1 = P(sx * (x - i), y - i, z); } else { a0 = P(-x, sy * y, -z); a1 = P(x, sy * y, -z); b0 = P(-x, sy * y, m); b1 = P(x, sy * y, m); c0 = P(-x + i, sy * (y - i), z); c1 = P(x - i, sy * (y - i), z); }
            Vector3 d = q * new Vector3(sx, sy, 0f); Face(mb, a0, a1, b1, b0, d); Face(mb, b0, b1, c1, c0, d + q * Vector3.forward);
        }
        Face(mb, P(-x, -y, -z), P(-x, y, -z), P(x, y, -z), P(x, -y, -z), q * Vector3.back);
    }

    // a helmet's shell: round the centre with half axes r; drop(angle from the front, radians): how far past the widest line it comes down (negative: it ends above it)
    static void Dome(GameKit.MB mb, Vector3 c, Vector3 r, Func<float, float> drop, float wall, Func<int, int, bool> hole = null, int A = 32, int R = 10)
    {
        Vector3 At(float a, float s, float cut, out Vector3 n)
        {
            float phi = s * (Mathf.PI * 0.5f + drop(a)), sa = Mathf.Sin(a), ca = Mathf.Cos(a); Vector3 rr = r - Vector3.one * cut; if (phi <= Mathf.PI * 0.5f) { var d = new Vector3(Mathf.Sin(phi) * sa, Mathf.Cos(phi), Mathf.Sin(phi) * ca); n = new Vector3(d.x / rr.x, d.y / rr.y, d.z / rr.z).normalized; return c + Vector3.Scale(d, rr); }
            n = new Vector3(sa / rr.x, 0f, ca / rr.z).normalized; float down = phi - Mathf.PI * 0.5f; return c + new Vector3(sa * rr.x, -down * r.y, ca * rr.z) * 1f;
        }
        for (int side = 0; side < 2; side++)
        {
            int from = mb.v.Count; for (int i = 0; i <= A; i++) for (int j = 0; j <= R; j++) { var p = At(i * Mathf.PI * 2f / A, j / (float)R, side == 0 ? 0f : wall, out var n); mb.v.Add(p); mb.n.Add(side == 0 ? n : -n); mb.uv.Add(new Vector2(i / (float)A, j / (float)R)); }
            for (int i = 0; i < A; i++) for (int j = 0; j < R; j++) { if (hole != null && hole(i, j)) continue; int a = from + i * (R + 1) + j; Tri(mb, a, a + 1, a + R + 2); Tri(mb, a, a + R + 2, a + R + 1); }
        }
        for (int i = 0; i < A; i++) { float a0 = i * Mathf.PI * 2f / A, a1 = (i + 1) * Mathf.PI * 2f / A; Face(mb, At(a0, 1f, 0f, out _), At(a1, 1f, 0f, out _), At(a1, 1f, wall, out _), At(a0, 1f, wall, out _), Vector3.down); }
        if (hole == null) return;   // the walls of the openings
        for (int i = 0; i < A; i++) for (int j = 0; j < R; j++)
            {
                if (!hole(i, j)) continue; Vector3 P(int a, int b, bool inn) => At(a * Mathf.PI * 2f / A, b / (float)R, inn ? wall : 0f, out _); Vector3 mid = (P(i, j, false) + P(i + 1, j + 1, false)) * 0.5f;
                void Wall(int a0, int b0, int a1, int b1) { var p = P(a0, b0, false); Face(mb, p, P(a1, b1, false), P(a1, b1, true), P(a0, b0, true), mid - (p + P(a1, b1, false)) * 0.5f); }
                if (!hole((i + A - 1) % A, j)) Wall(i, j, i, j + 1); if (!hole((i + 1) % A, j)) Wall(i + 1, j, i + 1, j + 1); if (j == 0 || !hole(i, j - 1)) Wall(i, j, i + 1, j); if (j == R - 1 || !hole(i, j + 1)) Wall(i, j + 1, i + 1, j + 1);
            }
    }
    static void Tri(GameKit.MB mb, int a, int b, int c) { var f = Vector3.Cross(mb.v[b] - mb.v[a], mb.v[c] - mb.v[a]); if (f.sqrMagnitude < 1e-16f) return; if (Vector3.Dot(f, mb.n[a] + mb.n[b] + mb.n[c]) >= 0f) { mb.t.Add(a); mb.t.Add(b); mb.t.Add(c); } else { mb.t.Add(a); mb.t.Add(c); mb.t.Add(b); } }

    // ---------- the wearer's measures ----------
    static float Front(float x0, float x1, float y0, float y1, float sign)   // how far the clothes reach forward (sign 1) or back (-1) in a window
    {
        float m = -9f; var s = parts["top"]; for (int i = 0; i < s.v.Length; i++) { var p = s.v[i]; if (p.x < x0 || p.x > x1 || p.y < y0 || p.y > y1) continue; m = Mathf.Max(m, p.z * sign); }
        return m > -9f ? m * sign : (jChest.z + 0.12f * sign);
    }
    static void Skull(float room, out Vector3 centre, out Vector3 half)
    {
        float brow = Mathf.Lerp(chin, crown, 0.60f), x = 0f, zf = -9f, zb = 9f; var s = parts["skin"]; bool In(int i) => s.v[i].y > brow - 0.02f && Mathf.Abs(s.v[i].x) < 0.14f;
        for (int i = 0; i < s.v.Length; i++) if (In(i)) { x = Mathf.Max(x, Mathf.Abs(s.v[i].x)); zf = Mathf.Max(zf, s.v[i].z); zb = Mathf.Min(zb, s.v[i].z); }
        Vector3 c = new Vector3(0f, brow, (zf + zb) * 0.5f), r = new Vector3(x + room, crown - brow + room, (zf - zb) * 0.5f + room); float k = 1f;
        for (int i = 0; i < s.v.Length; i++) if (In(i)) { Vector3 d = s.v[i] - c; if (d.y < 0f) d.y = 0f; k = Mathf.Max(k, new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).magnitude + 0.02f); }
        centre = c; half = r * Mathf.Min(k, 1.2f);
    }
    // the hair as it lies under a helmet or a cap: whatever would stand out of the shell is pressed inside it; what hangs out below stays
    static Built Pressed(string head)
    {
        string key = "hair " + head; if (made.TryGetValue(key, out var done)) return done; made[key] = null; if (!Read() || hairV == null) return null; bool low = head.StartsWith("helmet"); HeadRoom(head, out var c, out var r); var o = new Cloth(hairM); float edge = low ? c.y - 0.060f : c.y - 0.006f; Vector3 rr = r - Vector3.one * (low ? 0.016f : 0.009f);
        for (int i = 0; i < hairV.Length; i++)
        {
            Vector3 v = hairV[i], d = v - c; float free = Mathf.InverseLerp(edge, edge - 0.045f, v.y); if (low && d.z > r.z * 0.45f && d.y < 0.01f) free = 0f; if (d.y < 0f) { float q = new Vector3(d.x / rr.x, 0f, d.z / rr.z).magnitude, lim = 1f + free * 0.6f; if (q > lim) { d.x *= lim / q; d.z *= lim / q; } } else { float q = new Vector3(d.x / rr.x, d.y / rr.y, d.z / rr.z).magnitude; if (q > 1f) d *= 1f / q; }
            if (low && d.z > r.z * 0.45f && d.y < 0.012f) d.y = 0.012f;   // no fringe in the eyes under a helmet
            o.v.Add(c + d); o.n.Add(hairN != null ? hairN[i] : Vector3.up); o.uv.Add(hairUV != null && hairUV.Length == hairV.Length ? hairUV[i] : Vector2.zero); o.w.Add(hairW[i]);
        }
        o.t.AddRange(hairT); return made[key] = Join(key, new List<Cloth> { o });
    }
    static void HeadRoom(string id, out Vector3 c, out Vector3 r) { Skull(id == "cap" ? 0.014f : id == "bumpcap" ? 0.017f : id == "bikehelmet" ? 0.016f : 0.022f, out c, out r); if (!id.StartsWith("helmet")) c.y += 0.014f; }

    static Material M(string key, int hex, float smooth = 0.14f, float metal = 0f, bool cloth = true)
    {
        return GameKit.Mat(new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255), smooth, metal, cloth ? Weave : null, key: "gear " + key);
    }
    static Texture2D Weave => weave ? weave : weave = GameKit.Tex(32, 32, (x, y) => { float v = 0.90f + ((x / 2 + y / 2) % 2 == 0 ? 0.07f : -0.07f) + ((x * 7 + y * 13) % 5) * 0.012f; return new Color(v, v, v); });

    static Built Make(string id, float under, Color? dye = null)
    {
        string key = id + (int)(under * 1000f) + dye; if (made.TryGetValue(key, out var done)) return done; made[key] = null; if (!Read()) return null; var all = new List<Cloth>(); Cloth New(Material m) { var c = new Cloth(m); all.Add(c); return c; }
        Part top = parts["top"], bottom = parts["bottom"], shoes = parts["shoes"], skin = parts["skin"]; float yArm = jSh.y - 0.115f, xStrap = jSh.x - 0.035f, yWaist = Mathf.Max(hem + 0.03f, jHips.y + 0.02f), yNeck = jSh.y - 0.055f; Vector3 fwd = Vector3.forward;
        // a waistcoat: in from the arm holes, out of the neck, down to 'low'
        Func<Vector3, float> Vest(float low, float strap, float neck, float cut) => p => Mathf.Min(p.y - low, Mathf.Min(Mathf.Max(strap - Mathf.Abs(p.x), yArm - p.y), Scoop(p, neck, p.z > jNeck.z ? cut + 0.075f : 0.050f)));
        // outside a rounded neckline: 'wide' to each side of the neck, 'deep' below its root
        float Scoop(Vector3 p, float wide, float deep) { float x = p.x / wide, y = (p.y - jSh.y - 0.070f) / deep; return (Mathf.Sqrt(x * x + y * y) - 1f) * Mathf.Min(wide, deep); }
        void Shell(Material m, Part s, Func<Vector3, float> keep, float t) => Layer(New(m), s, keep, (p, n) => under + t);
        void ChinStrap(Vector3 c, Vector3 r)
        {
            Vector3 low = new Vector3(0f, chin, c.z + 0.035f), high = new Vector3(0f, c.y, c.z - 0.005f), d = (high - low).normalized, nrm = Vector3.Cross(Vector3.right, d).normalized;
            Layer(New(M("strap", 0x1B1D1E)), skin, p => Mathf.Abs(p.x) > 0.13f || p.y < chin - 0.006f ? -1f : Mathf.Min(0.009f - Mathf.Abs(Vector3.Dot(p - low, nrm)), c.y + 0.01f - p.y), (p, n) => 0.0035f);
        }
        void Bill(Cloth to, Vector3 c, Vector3 r, float y, float len)
        {   // the peak of a cap: a curved tongue in front
            var mb = new GameKit.MB(); const int U = 12, W = 4; Vector3 At(int i, int j, float h) { float u = i / (float)U * 2f - 1f, a = u * 0.88f, k = j / (float)W; return new Vector3(Mathf.Sin(a) * (r.x - 0.003f), y + 0.002f - k * 0.012f * (1f - u * u) - u * u * 0.004f * k + h, c.z + Mathf.Cos(a) * (r.z - 0.003f) + k * len * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u))); }
            for (int i = 0; i < U; i++) for (int j = 0; j < W; j++) { Face(mb, At(i, j, 0.002f), At(i + 1, j, 0.002f), At(i + 1, j + 1, 0.002f), At(i, j + 1, 0.002f), Vector3.up); Face(mb, At(i, j, -0.002f), At(i + 1, j, -0.002f), At(i + 1, j + 1, -0.002f), At(i, j + 1, -0.002f), Vector3.down); }
            for (int i = 0; i < U; i++) Face(mb, At(i, W, 0.002f), At(i + 1, W, 0.002f), At(i + 1, W, -0.002f), At(i, W, -0.002f), fwd); Hard(to, mb, Only(iHead));
        }
        void Plate(Cloth to, float y, float w, float h, float d, bool front)
        {   // rests on the clothes, leaning as the chest does
            float s = front ? 1f : -1f, z0 = Front(-w * 0.35f, w * 0.35f, y - h * 0.5f, y - h * 0.2f, s), z1 = Front(-w * 0.35f, w * 0.35f, y + h * 0.2f, y + h * 0.45f, s), lean = Mathf.Clamp(Mathf.Atan2((z0 - z1) * s, h * 0.65f) * Mathf.Rad2Deg, -14f, 14f);
            var mb = new GameKit.MB(); var c = new Vector3(0f, y, (z0 + z1) * 0.5f + s * (under + d * 0.5f - 0.012f)); Slab(mb, c, new Vector3(w, h, d + 0.040f), 0.018f, Quaternion.LookRotation(new Vector3(0f, 0f, s)) * Quaternion.Euler(-lean, 0f, 0f)); Hard(to, mb, Near("top", new Vector3(0f, y, (z0 + z1) * 0.5f)));
        }
        void Pouch(Cloth to, float x, float y, Vector3 size, float lift) { float z = Front(x - size.x * 0.4f, x + size.x * 0.4f, y - size.y * 0.5f, y + size.y * 0.5f, 1f); var mb = new GameKit.MB(); var c = new Vector3(x, y, z + under + lift + size.z * 0.5f - 0.004f); Slab(mb, c, size, 0.007f, Quaternion.Euler(0f, x * 60f, 0f)); Slab(mb, c + new Vector3(0f, size.y * 0.28f, size.z * 0.12f), new Vector3(size.x + 0.004f, size.y * 0.5f, size.z), 0.007f, Quaternion.Euler(0f, x * 60f, 0f)); Hard(to, mb, Near("top", new Vector3(x, y, z))); }
        float[] Knee(int side) => Near("bottom", new Vector3(side * jKnee.x, jKnee.y, jKnee.z + 0.05f));
        float Leg(Vector3 p, int side) => p.x * side - 0.004f;   // on this side of the middle
        void KneeCap(Cloth to, int side, float grow)
        {
            float zf = -9f, xs = 0f; int n = 0; foreach (var p in bottom.v) if (p.x * side > 0f && Mathf.Abs(p.y - jKnee.y) < 0.05f) { zf = Mathf.Max(zf, p.z); xs += p.x; n++; } if (n == 0) return; var mb = new GameKit.MB(); mb.Sphere(new Vector3(xs / n, jKnee.y, zf - 0.012f + under), new Vector3(0.056f, 0.072f, 0.034f) * grow, 16); Hard(to, mb, Knee(side));
        }

        void LongLegs(Material m, float more) => Layer(New(m), skin, p => Mathf.Abs(p.x) > 0.3f ? -1f : Mathf.Min(cuff + 0.030f - p.y, p.y - (jAnkle.y - 0.022f)), (p, n) => more + Mathf.Lerp(0.024f, 0.027f, Mathf.InverseLerp(jAnkle.y, cuff, p.y)));   // the shorts he came in, carried on down to the shoes

        switch (id)
        {
            case "bikehelmet":
            {
                HeadRoom(id, out var c, out var r); float Low(float a) => Mathf.Lerp(-0.10f, 0.10f, (1f - Mathf.Cos(a)) * 0.5f); var inner = New(M("helmet foam", 0x1A1C1E, 0.2f, cloth: false)); var mb = new GameKit.MB(); Dome(mb, c, r, Low, 0.006f); Hard(inner, mb, Only(iHead));
                var shell = New(M("helmet shell", 0xE9ECEC, 0.72f, cloth: false)); mb = new GameKit.MB(); Dome(mb, c, r + new Vector3(0.014f, 0.016f, 0.020f), Low, 0.015f, (i, j) => j >= 3 && j <= 7 && i % 4 == 1 || j >= 4 && j <= 6 && i % 4 == 3, 40, 11); Hard(shell, mb, Only(iHead)); ChinStrap(c, r); break;
            }
            case "bumpcap":
            {
                HeadRoom(id, out var c, out var r); var cl = New(M("bump cap", 0x23385F)); var mb = new GameKit.MB(); Dome(mb, c, r, a => Mathf.Lerp(0f, 0.16f, (1f - Mathf.Cos(a)) * 0.5f), 0.004f); mb.Cylinder(c + new Vector3(0f, r.y - 0.002f, 0f), c + new Vector3(0f, r.y + 0.006f, 0f), 0.010f, 0.007f, 12); Hard(cl, mb, Only(iHead)); Bill(cl, c, r, c.y, 0.055f);
                var band = New(M("bump cap band", 0xD8DBDC, 0.35f)); mb = new GameKit.MB(); for (int i = 0; i < 32; i++) { float a0 = i * Mathf.PI / 16f, a1 = (i + 1) * Mathf.PI / 16f; Vector3 P(float a, float y) => c + new Vector3(Mathf.Sin(a) * (r.x + 0.0015f), y, Mathf.Cos(a) * (r.z + 0.0015f)); Face(mb, P(a0, 0.004f), P(a1, 0.004f), P(a1, 0.016f), P(a0, 0.016f), new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0))); } Hard(band, mb, Only(iHead)); break;
            }
            case "cap":
            {
                HeadRoom(id, out var c, out var r); var col = dye ?? Color.black; var cl = New(GameKit.Mat(col, 0.12f, 0f, Weave, key: "gear cap " + col)); var mb = new GameKit.MB(); Dome(mb, c, r, a => Mathf.Lerp(0f, 0.12f, (1f - Mathf.Cos(a)) * 0.5f), 0.003f); mb.Sphere(c + new Vector3(0f, r.y + 0.001f, 0f), new Vector3(0.008f, 0.004f, 0.008f), 8); Hard(cl, mb, Only(iHead)); Bill(cl, c, r, c.y, 0.068f); break;
            }
            case "helmet3a": case "helmetvisor":
            {
                HeadRoom(id, out var c, out var r); float Low(float a) { float d = Mathf.Abs(Mathf.DeltaAngle(0f, a * Mathf.Rad2Deg)); return Mathf.SmoothStep(-0.02f, 0.52f, Mathf.InverseLerp(48f, 82f, d)) - 0.10f * Mathf.InverseLerp(140f, 175f, d); }
                var shell = New(M("ballistic shell", id == "helmet3a" ? 0x4A4F3E : 0x24282B, 0.22f)); var mb = new GameKit.MB(); Dome(mb, c, r, Low, 0.011f, null, 40, 14); Hard(shell, mb, Only(iHead));
                var dark = New(M("fittings", 0x151718, 0.35f, 0.2f, false)); mb = new GameKit.MB(); foreach (int s in new[] { -1, 1 }) { Slab(mb, c + new Vector3(s * (r.x + 0.003f), 0.004f, -0.012f), new Vector3(0.105f, 0.026f, 0.012f), 0.004f, Quaternion.Euler(0f, s * 90f, 0f)); mb.Cylinder(c + new Vector3(s * (r.x - 0.001f), -0.030f, 0.030f), c + new Vector3(s * (r.x + 0.005f), -0.030f, 0.030f), 0.009f, 0.008f, 10); }
                Slab(mb, c + new Vector3(0f, r.y * 0.42f, r.z * 0.92f), new Vector3(0.052f, 0.046f, 0.012f), 0.004f, Quaternion.Euler(-25f, 0f, 0f)); 
                if (id == "helmetvisor")
                {
                    for (int s = -1; s <= 1; s += 2) mb.Cylinder(c + new Vector3(s * (r.x + 0.004f), 0.020f, 0.028f), c + new Vector3(s * (r.x + 0.020f), 0.020f, 0.028f), 0.019f, 0.017f, 14);
                    if (!visor) { visor = GameKit.Transparent(new Color(0.62f, 0.70f, 0.74f, 0.20f), 0.96f); visor.name = "visor"; } var gl = New(visor); var vm = new GameKit.MB(); const int U = 18; float yT = 0.030f, yB = chin - c.y - 0.012f; Vector3 P(int i, bool low, float add) { float a = Mathf.Lerp(-1.30f, 1.30f, i / (float)U), k = low ? 0.97f : 1f; return c + new Vector3(Mathf.Sin(a) * (r.x + 0.013f + add) * k, low ? yB : yT, Mathf.Cos(a) * (r.z + 0.030f + add) * k + 0.004f); }
                    for (int i = 0; i < U; i++) { Vector3 o = P(i, false, 0f) - c; o.y = 0f; Face(vm, P(i, false, 0f), P(i + 1, false, 0f), P(i + 1, true, 0f), P(i, true, 0f), o); Face(vm, P(i, false, -0.003f), P(i + 1, false, -0.003f), P(i + 1, true, -0.003f), P(i, true, -0.003f), -o); Face(mb, P(i, false, 0.002f), P(i + 1, false, 0.002f), P(i + 1, false, 0.002f) + Vector3.up * 0.014f, P(i, false, 0.002f) + Vector3.up * 0.014f, o); Face(mb, P(i, true, 0.002f), P(i + 1, true, 0.002f), P(i + 1, true, 0.002f) - Vector3.up * 0.007f, P(i, true, 0.002f) - Vector3.up * 0.007f, o); }
                    Hard(gl, vm, Only(iHead));
                }
                Hard(dark, mb, Only(iHead)); ChinStrap(c, r); break;
            }
            case "vest2": Shell(M("vest navy", 0x1E2A3C), top, Vest(yWaist + 0.03f, xStrap - 0.004f, 0.075f, 0.055f), 0.011f); foreach (float y in new[] { 0.10f, 0.17f }) Layer(New(M("strap", 0x1B1D1E)), top, p => Mathf.Min(0.016f - Mathf.Abs(p.y - yWaist - y), Mathf.Min(Mathf.Abs(p.x) - 0.10f, yArm - p.y)), (p, n) => under + 0.0135f); break;
            case "vest3a":
            {
                Shell(M("vest black", 0x212426), top, Vest(yWaist + 0.01f, xStrap + 0.004f, 0.070f, 0.040f), 0.017f); foreach (float y in new[] { 0.08f, 0.16f, 0.24f }) Layer(New(M("strap", 0x34393B)), top, p => Mathf.Min(0.018f - Mathf.Abs(p.y - yWaist - y), Mathf.Min(Mathf.Abs(p.x) - 0.085f, yArm - p.y)), (p, n) => under + 0.020f);
                var c = New(M("strap", 0x34393B)); Pouch(c, 0.085f, jChest.y + 0.09f, new Vector3(0.075f, 0.095f, 0.026f), 0.016f); break;
            }
            case "carrier": case "heavy":
            {
                bool big = id == "heavy"; int cloth = big ? 0x2A2E2C : 0x8A7B5C, web = big ? 0x1D201F : 0x6F6248; float t = big ? 0.022f : 0.014f, chestY = Mathf.Lerp(yWaist, jSh.y, 0.60f); var main = M(big ? "assault" : "carrier", cloth); var trim = M(big ? "assault web" : "carrier web", web);
                Func<Vector3, float> cut = big ? Vest(yWaist - 0.005f, xStrap + 0.012f, 0.068f, 0.025f) : p => Mathf.Max(Mathf.Min(Mathf.Min(0.148f - Mathf.Abs(p.x), p.y - (yWaist + 0.055f)), yNeck - 0.045f - p.y), Mathf.Max(Mathf.Min(Mathf.Min(p.y - (yWaist + 0.07f), yWaist + 0.20f - p.y), 1f), Mathf.Min(0.026f - Mathf.Abs(Mathf.Abs(p.x) - (xStrap - 0.030f)), p.y - yArm)));
                Shell(main, top, cut, t); if (big) foreach (int s in new[] { -1, 1 }) Layer(New(main), top, p => Mathf.Min(Mathf.Min(p.x * s - (jSh.x - 0.012f), jSh.x + 0.115f - p.x * s), p.y - (jSh.y - 0.045f)), (p, n) => under + 0.018f);   // shoulder pads
                var plates = New(main); Plate(plates, chestY, big ? 0.275f : 0.250f, big ? 0.330f : 0.300f, 0.034f + t * 0.5f, true); Plate(plates, chestY + 0.012f, big ? 0.275f : 0.250f, big ? 0.340f : 0.300f, 0.032f + t * 0.5f, false);
                var bits = New(trim); float lift = 0.036f + t * 0.5f; for (int i = -1; i <= 1; i++) Pouch(bits, i * 0.080f, chestY - 0.085f, new Vector3(0.072f, 0.135f, 0.032f), lift); Pouch(bits, 0f, chestY + 0.075f, new Vector3(0.150f, 0.070f, 0.018f), lift);
                foreach (float y in new[] { 0.105f, 0.155f }) Layer(New(trim), top, p => Mathf.Min(0.012f - Mathf.Abs(p.y - yWaist - y), Mathf.Min(Mathf.Abs(p.x) - 0.120f, yArm - p.y)), (p, n) => under + t + 0.003f); break;
            }
            case "hivis":
                Shell(M("hi-vis", 0xF26A1B, 0.25f), top, Vest(yWaist - 0.01f, xStrap + 0.02f, 0.072f, 0.075f), 0.007f); foreach (float y in new[] { 0.07f, 0.17f }) Layer(New(M("reflective", 0xD9DEDC, 0.75f)), top, p => Mathf.Min(0.024f - Mathf.Abs(p.y - yWaist - y), yArm - p.y), (p, n) => under + 0.009f);
                foreach (int s in new[] { -1, 1 }) Layer(New(M("reflective", 0xD9DEDC, 0.75f)), top, p => Mathf.Min(0.022f - Mathf.Abs(p.x * s - (xStrap - 0.035f)), p.y - (yWaist + 0.19f)), (p, n) => under + 0.009f); break;
            case "jacket":
            {   // the whole top once more, open in front
                var col = dye ?? Color.grey; Layer(New(GameKit.Mat(col, 0.22f, 0f, Weave, key: "gear jacket " + col)), top, p => Mathf.Min(p.z > jChest.z ? Mathf.Abs(p.x) - Mathf.Lerp(0.030f, 0.070f, Mathf.InverseLerp(yWaist, yNeck, p.y)) : 1f, Scoop(p, 0.088f, p.z > jNeck.z ? 0.12f : 0.045f)), (p, n) => 0.009f);
                Layer(New(GameKit.Mat(col, 0.22f, 0f, Weave, key: "gear jacket " + col)), skin, p => Mathf.Abs(p.y - jSh.y) > 0.12f ? -1f : Mathf.Min(Mathf.Abs(p.x) - (sleeve - 0.030f), jWrist - 0.010f - Mathf.Abs(p.x)), (p, n) => Mathf.Lerp(0.021f, 0.010f, Mathf.InverseLerp(sleeve, jWrist, Mathf.Abs(p.x)))); break;
            }
            case "padtrousers":
                Layer(New(M("padded", 0x24272B, 0.2f)), bottom, p => hem - 0.004f - p.y, (p, n) => { float knee = 1f - Mathf.Clamp01(Mathf.Abs(p.y - jKnee.y) / 0.11f), hip = 1f - Mathf.Clamp01(Mathf.Abs(p.y - jHip.y + 0.06f) / 0.10f); return 0.006f + (n.z > 0.2f ? 0.010f * Mathf.SmoothStep(0f, 1f, knee * 2f) : 0f) + (Mathf.Abs(n.x) > 0.5f ? 0.007f * Mathf.SmoothStep(0f, 1f, hip * 2f) : 0f); });
                foreach (int s in new[] { -1, 1 }) Layer(New(M("padded trim", 0x4B5157, 0.25f)), bottom, p => Mathf.Min(Leg(p, s), Mathf.Min(0.075f - Mathf.Abs(p.y - jKnee.y), p.z - (jKnee.z + 0.030f))), (p, n) => 0.018f); LongLegs(M("padded", 0x24272B, 0.2f), 0.006f); break;
            case "trousers": { var col = dye ?? Color.grey; LongLegs(GameKit.Mat(col, 0.14f, 0f, Weave, key: "gear trousers " + col), 0f); break; }
            case "kneeguards": case "legpanels":
            {
                bool panels = id == "legpanels"; var soft = M(panels ? "leg panel" : "knee pad", panels ? 0x2A2E2C : 0x26292C); var straps = New(M("strap", 0x1B1D1E)); var cap = New(M("knee shell", panels ? 0x1A1D1C : 0x101213, 0.45f, 0f, false));
                foreach (int s in new[] { -1, 1 })
                {
                    Layer(New(soft), bottom, p => Mathf.Min(Leg(p, s), Mathf.Min(0.092f - Mathf.Abs(p.y - jKnee.y), p.z - (jKnee.z + 0.012f))), (p, n) => 0.012f); KneeCap(cap, s, 1f); foreach (float y in new[] { -0.062f, 0.062f }) Layer(straps, bottom, p => Mathf.Min(Mathf.Min(Leg(p, s), jKnee.z + 0.016f - p.z), 0.013f - Mathf.Abs(p.y - jKnee.y - y)), (p, n) => 0.0115f); if (!panels) continue;
                    float yt = Mathf.Min(hem - 0.02f, jHip.y - 0.09f), mid = (yt + jKnee.y + 0.10f) * 0.5f; Layer(New(soft), bottom, p => Mathf.Min(Leg(p, s), Mathf.Min(Mathf.Min(yt - p.y, p.y - (jKnee.y + 0.105f)), Vector3.Dot(p - new Vector3(s * jHip.x, p.y, jHip.z), new Vector3(s * 0.62f, 0f, 0.78f)) - 0.004f)), (p, n) => 0.015f);
                    foreach (float y in new[] { yt - 0.05f, jKnee.y + 0.15f }) Layer(straps, bottom, p => Mathf.Min(Leg(p, s), 0.014f - Mathf.Abs(p.y - y)), (p, n) => 0.0175f); Layer(New(soft), skin, p => Mathf.Min(Leg(p, s), Mathf.Min(Mathf.Min(jKnee.y - 0.10f - p.y, p.y - (jAnkle.y + 0.075f)), p.z - Mathf.Lerp(jAnkle.z, jKnee.z, Mathf.InverseLerp(jAnkle.y, jKnee.y, p.y)) - 0.012f)), (p, n) => 0.030f); foreach (float y in new[] { jKnee.y - 0.16f, jAnkle.y + 0.13f }) Layer(straps, skin, p => Mathf.Min(Leg(p, s), 0.012f - Mathf.Abs(p.y - y)), (p, n) => 0.0325f);
                }
                break;
            }
            case "boots": case "steeltoes":
            {
                bool safe = id == "steeltoes"; var leather = M(safe ? "nubuck" : "leather", safe ? 0xA87838 : 0x2B1F18, safe ? 0.12f : 0.42f, 0f, false); var rubber = M("boot sole", 0x17181A, 0.18f, 0f, false); float ground = 9f, toe = -9f; foreach (var p in shoes.v) { ground = Mathf.Min(ground, p.y); toe = Mathf.Max(toe, p.z); }
                Layer(New(leather), shoes, p => p.y - (ground + 0.020f), (p, n) => 0.005f); Layer(New(rubber), shoes, p => ground + 0.026f - p.y, (p, n) => n.y < -0.5f ? 0.001f : 0.009f); float shaft = jAnkle.y + (safe ? 0.085f : 0.125f); Func<Vector3, float> calf = p => Mathf.Abs(p.x) > 0.3f ? -1f : Mathf.Min(shaft - p.y, p.y - 0.060f); Layer(New(leather), skin, calf, (p, n) => 0.0285f); Layer(New(rubber), skin, p => Mathf.Abs(p.x) > 0.3f ? -1f : 0.007f - Mathf.Abs(p.y - shaft + 0.006f), (p, n) => 0.0315f);
                if (safe) Layer(New(rubber), shoes, p => Mathf.Min(p.z - (toe - 0.055f), p.y - (ground + 0.018f)), (p, n) => 0.0075f); break;
            }
            case "backpack": case "duffel": case "guitar": case "thermal":
            {
                var strap = New(M("bag strap", 0x1C1E20)); float zb = Front(-0.12f, 0.12f, yArm - 0.16f, yArm + 0.02f, -1f) - under; var w = Only(iChest);
                if (id != "duffel") foreach (int s in new[] { -1, 1 }) Layer(strap, top, p => Mathf.Min(0.021f - Mathf.Abs(p.x * s - Mathf.Lerp(xStrap + 0.012f, xStrap - 0.035f, Mathf.InverseLerp(yArm - 0.04f, jSh.y, p.y))), Mathf.Max(p.y - (yArm - 0.03f), -1f)), (p, n) => Mathf.Min(under, 0.026f) + 0.007f);
                else { Vector3 mid = new Vector3(0f, (jSh.y + yWaist) * 0.5f, 0f), nrm = new Vector3(jSh.y - yWaist, (jSh.x - 0.05f) * 1.6f, 0f).normalized; Layer(strap, top, p => Mathf.Min(0.022f - Mathf.Abs(Vector3.Dot(new Vector3(p.x, p.y, 0f) - mid, nrm)), Mathf.Min(p.y - yWaist, Mathf.Max(xStrap + 0.02f - Mathf.Abs(p.x), yArm - p.y))), (p, n) => Mathf.Min(under, 0.026f) + 0.007f); }
                var mb = new GameKit.MB(); var back = Quaternion.Euler(0f, 180f, 0f);
                if (id == "backpack")
                {
                    var c = new Vector3(0f, yArm - 0.095f, zb - 0.085f); Slab(mb, c, new Vector3(0.30f, 0.44f, 0.165f), 0.045f, back); var bag = New(M("backpack", 0x3B4A55)); Hard(bag, mb, w); mb = new GameKit.MB(); Slab(mb, c + new Vector3(0f, -0.075f, -0.095f), new Vector3(0.235f, 0.215f, 0.055f), 0.024f, back); foreach (int s in new[] { -1, 1 }) Slab(mb, c + new Vector3(s * 0.158f, -0.09f, 0.01f), new Vector3(0.105f, 0.17f, 0.045f), 0.018f, Quaternion.Euler(0f, s * 90f, 0f)); Hard(New(M("backpack pocket", 0x2D3841)), mb, w);
                    mb = new GameKit.MB(); mb.Cylinder(c + new Vector3(-0.035f, 0.235f, 0.05f), c + new Vector3(0.035f, 0.235f, 0.05f), 0.009f, 0.009f, 8); Hard(strap, mb, w);
                }
                else if (id == "thermal")
                {   // (WORK) the box of the delivery riders: 40 cm each way, silver tape round the lid, a reflecting stripe
                    var c = new Vector3(0f, yArm - 0.085f, zb - 0.165f); Slab(mb, c, new Vector3(0.40f, 0.42f, 0.32f), 0.028f, back); Hard(New(M("thermal bag", 0x0F7F74, 0.34f)), mb, w); mb = new GameKit.MB(); Slab(mb, c + new Vector3(0f, 0.222f, 0f), new Vector3(0.412f, 0.030f, 0.332f), 0.012f, back); foreach (int s in new[] { -1, 1 }) mb.Cylinder(c + new Vector3(s * 0.15f, 0.236f, -0.166f), c + new Vector3(s * 0.15f, -0.20f, -0.166f), 0.007f, 0.007f, 8); Hard(New(M("thermal trim", 0x16191B, 0.25f)), mb, w); mb = new GameKit.MB(); Slab(mb, c + new Vector3(0f, -0.075f, -0.1605f), new Vector3(0.36f, 0.040f, 0.006f), 0.002f, back); foreach (int s in new[] { -1, 1 }) Slab(mb, c + new Vector3(s * 0.2005f, -0.075f, 0f), new Vector3(0.28f, 0.040f, 0.006f), 0.002f, Quaternion.Euler(0f, 90f, 0f)); Hard(New(M("thermal stripe", 0xD9DEDF, 0.75f)), mb, w);
                }
                else if (id == "duffel")
                {
                    var c = new Vector3(0f, yWaist + 0.135f, Front(-0.12f, 0.12f, yWaist + 0.02f, yWaist + 0.25f, -1f) - under - 0.128f); var ws = Only(iSpine); mb.Cylinder(c + new Vector3(-0.255f, 0f, 0f), c + new Vector3(0.255f, 0f, 0f), 0.125f, 0.125f, 22); Hard(New(M("duffel", 0x26282A)), mb, ws); mb = new GameKit.MB(); foreach (float x in new[] { -0.11f, 0.11f }) mb.Cylinder(c + new Vector3(x - 0.018f, 0f, 0f), c + new Vector3(x + 0.018f, 0f, 0f), 0.1275f, 0.1275f, 22, false); foreach (int s in new[] { -1, 1 }) { mb.Cylinder(c + new Vector3(s * 0.255f, 0f, 0f), c + new Vector3(s * 0.262f, 0f, 0f), 0.121f, 0.112f, 22); mb.Cylinder(c + new Vector3(s * 0.268f, 0.035f, 0f), c + new Vector3(s * 0.268f, -0.035f, 0f), 0.008f, 0.008f, 8); } Hard(New(M("duffel trim", 0x7C2F26)), mb, ws);
                }
                else
                {
                    var half = new[] { (0.10f, 0f), (0.165f, 0.04f), (0.195f, 0.13f), (0.182f, 0.235f), (0.147f, 0.305f), (0.150f, 0.375f), (0.156f, 0.435f), (0.130f, 0.495f), (0.078f, 0.540f), (0.062f, 0.600f), (0.062f, 0.860f), (0.080f, 0.905f), (0.080f, 1.015f), (0.058f, 1.045f) }; var pts = new List<Vector2>(); foreach (var (x, y) in half) pts.Add(new Vector2(x, y)); for (int i = half.Length - 1; i >= 0; i--) pts.Add(new Vector2(-half[i].Item1, half[i].Item2));
                    var lie = Quaternion.Euler(0f, 0f, -7f); var foot = new Vector3(-0.045f, jHips.y - 0.06f, zb - 0.075f); void Into(Material m, List<Vector2> o, float d, float off) { var raw = new GameKit.MB(); raw.Profile(o.ToArray(), d); for (int i = 0; i < raw.v.Count; i++) { var p = raw.v[i]; var q = raw.n[i]; raw.v[i] = foot + lie * new Vector3(p.z, p.y, -p.x + off); raw.n[i] = lie * new Vector3(q.z, q.y, -q.x); } Hard(New(m), raw, w); }
                    Into(M("guitar case", 0x1E1C1B, 0.30f), pts, 0.105f, 0f); var rim = new List<Vector2>(); foreach (var p in pts) rim.Add(new Vector2(p.x * 1.025f, 0.52f + (p.y - 0.52f) * 1.006f)); Into(M("guitar trim", 0x8A6A3C, 0.35f, 0f, false), rim, 0.012f, 0f);
                    mb = new GameKit.MB(); Slab(mb, foot + lie * new Vector3(0f, 0.20f, -0.062f), new Vector3(0.20f, 0.24f, 0.024f), 0.010f, lie * back); Hard(New(M("guitar pocket", 0x2A2725, 0.25f)), mb, w);
                }
                break;
            }
            default: return null;
        }
        return made[key] = Join(id, all);
    }

    static Built Join(string name, List<Cloth> all)
    {
        var by = new List<Cloth>(); foreach (var c in all) { if (c.t.Count == 0) continue; var to = by.Find(x => x.mat == c.mat); if (to == null) { by.Add(c); continue; } int from = to.v.Count; to.v.AddRange(c.v); to.n.AddRange(c.n); to.uv.AddRange(c.uv); to.w.AddRange(c.w); foreach (int i in c.t) to.t.Add(from + i); }
        if (by.Count == 0) return null; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var w = new List<BoneWeight>(); foreach (var c in by) { v.AddRange(c.v); n.AddRange(c.n); uv.AddRange(c.uv); foreach (var f in c.w) w.Add(Four(f)); }
        var m = new Mesh { name = "gear " + name }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.boneWeights = w.ToArray(); m.bindposes = bind; m.subMeshCount = by.Count; int at = 0; for (int i = 0; i < by.Count; i++) { m.SetTriangles(by[i].t, i, false, at); at += by[i].v.Count; }
        m.RecalculateBounds(); m.RecalculateTangents(); var mats = new Material[by.Count]; for (int i = 0; i < mats.Length; i++) mats[i] = by[i].mat; return new Built { mesh = m, mats = mats };
    }
    static BoneWeight Four(float[] f)
    {
        int a = 0, b = 0, c = 0, d = 0; float wa = 0f, wb = 0f, wc = 0f, wd = 0f; for (int i = 0; i < f.Length; i++) { float x = f[i]; if (x > wa) { d = c; wd = wc; c = b; wc = wb; b = a; wb = wa; a = i; wa = x; } else if (x > wb) { d = c; wd = wc; c = b; wc = wb; b = i; wb = x; } else if (x > wc) { d = c; wd = wc; c = i; wc = x; } else if (x > wd) { d = i; wd = x; } }
        float s = Mathf.Max(1e-5f, wa + wb + wc + wd); return new BoneWeight { boneIndex0 = a, boneIndex1 = b, boneIndex2 = c, boneIndex3 = d, weight0 = wa / s, weight1 = wb / s, weight2 = wc / s, weight3 = wd / s };
    }

    // ---------- on a body ----------
    // the mean colours of the cloth as it came: a dye is what is missing from there to the wanted colour
    static readonly Color ownTop = new Color(0.300f, 0.297f, 0.300f), ownBottom = new Color(0.433f, 0.425f, 0.398f), ownShoes = new Color(0.80f, 0.81f, 0.82f);
    public class Dressing
    {
        readonly Transform root; readonly SkinnedMeshRenderer[] body; readonly Material[][] own; readonly List<Material> dyed = new List<Material>(); readonly List<GameObject> pieces = new List<GameObject>(); Renderer bagR; Transform[] rig;
        public Dressing(Transform model) { root = model; body = model.GetComponentsInChildren<SkinnedMeshRenderer>(true); own = new Material[body.Length][]; for (int i = 0; i < body.Length; i++) own[i] = body[i].sharedMaterials; }
        public bool Alive => root;
        public void Bag(bool seen) { if (bagR && bagR.forceRenderingOff == seen) bagR.forceRenderingOff = !seen; }
        public void Off() { foreach (var g in pieces) if (g) UnityEngine.Object.Destroy(g); pieces.Clear(); for (int i = 0; i < body.Length; i++) if (body[i]) { body[i].sharedMaterials = own[i]; body[i].forceRenderingOff = false; } foreach (var m in dyed) UnityEngine.Object.Destroy(m); dyed.Clear(); bagR = null; }

        public void Wear(Set s)
        {
            Off(); if (!root) return; var o = Gear.Outfits[Mathf.Clamp(s.outfit, 0, Gear.Outfits.Length - 1)]; bool runners = s.feet == "runners";
            for (int i = 0; i < body.Length; i++)
            {
                if (!body[i]) continue; var ms = body[i].sharedMaterials; bool any = false;
                for (int k = 0; k < ms.Length; k++)
                {
                    if (!ms[k]) continue; string kind = Kind(ms[k].name); Color c = kind == "top" ? o.top : kind == "bottom" ? o.bottom : kind == "shoes" ? runners ? new Color32(236, 92, 60, 255) : (Color)o.shoes : default; if (kind == "bottom" && s.legs == "padtrousers") c = new Color32(0x24, 0x27, 0x2B, 255); if (c.a <= 0f || !ms[k].HasProperty("_BaseColor")) continue; Color b = kind == "top" ? ownTop : kind == "bottom" ? ownBottom : ownShoes;
                    var m = new Material(ms[k]); m.SetColor("_BaseColor", new Color(c.r / b.r, c.g / b.g, c.b / b.b, 1f)); dyed.Add(m); ms[k] = m; any = true;
                }
                if (any) body[i].sharedMaterials = ms;
            }
            bool jacket = o.jacket.a > 0f; float under = jacket ? 0.009f : 0f;
            if (jacket) Piece("jacket", 0f, o.jacket); if (s.body != null) Piece(s.body, under); else if (o.hiVis) Piece("hivis", under);
            string head = s.head ?? (o.cap.a > 0f ? "cap" : null); if (head != null) { Piece(head, 0f, s.head == null ? o.cap : (Color?)null); var h = Pressed(head); if (h != null) { Hair(false); Hang(h, "hair"); } else if (head.StartsWith("helmet")) Hair(false); }
            if (o.trousers && s.legs != "padtrousers") Piece("trousers", 0f, o.bottom); if (s.legs != null) Piece(s.legs, 0f); if (s.feet != null && !runners) Piece(s.feet, 0f);
            if (s.bag != null) { float thick = under + (s.body == "vest2" ? 0.012f : s.body == "vest3a" ? 0.018f : s.body == "carrier" ? 0.070f : s.body == "heavy" ? 0.085f : o.hiVis ? 0.010f : 0f); bagR = Piece(s.bag, thick); }
        }
        void Hair(bool on) { foreach (var r in body) if (r && r.sharedMaterial && Kind(r.sharedMaterial.name) == "hair") r.forceRenderingOff = !on; }
        Renderer Piece(string id, float under, Color? dye = null)
        {
            Built b = null; try { b = Make(id, under, dye); } catch (Exception e) { Debug.LogException(e); } return Hang(b, id);
        }
        Renderer Hang(Built b, string id)
        {
            if (b == null || !b.mesh) return null;
            if (rig == null) { var names = new Dictionary<string, Transform>(); foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (!names.ContainsKey(t.name)) names[t.name] = t; rig = new Transform[bones.Length]; for (int i = 0; i < rig.Length; i++) rig[i] = names.TryGetValue(bones[i], out var t) ? t : names.TryGetValue(bones[0], out var h) ? h : root; }
            var go = new GameObject("gear " + id) { layer = body.Length > 0 && body[0] ? body[0].gameObject.layer : root.gameObject.layer }; go.transform.SetParent(root, false); var r = go.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = b.mesh; r.sharedMaterials = b.mats; r.bones = rig; r.rootBone = rig[0]; float ls = Mathf.Max(1e-4f, rig[0].lossyScale.x); r.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f / ls);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.enabled = body.Length == 0 || !body[0] || body[0].enabled; pieces.Add(go); return r;
        }
    }

    // keeps the player's look in step with what he wears
    public static void Tick(Player p)
    {
        if (!p.body || !p.body.anim) return; var g = p.gear;
        if (on != p.body) { on = p.body; mine = null; version = -1; }
        if (version != g.version)
        {
            bool plain = mine == null && g.outfit == 0 && g.worn.Count == 0 && g.bag == null; if (!plain && !Hud.MenuOpen && !Budget.Free) return; version = g.version; if (plain) return;
            if (!Hud.MenuOpen) Budget.Use(); mine ??= new Dressing(p.body.anim.transform); mine.Wear(Set.Of(g));
        }
        mine?.Bag(!p.body.Seated);
    }
}
