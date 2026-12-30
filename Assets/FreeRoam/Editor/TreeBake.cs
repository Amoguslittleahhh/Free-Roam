using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Grows the trees and plants of the streets and saves them as props (Resources/Props/<name>), drawn by PropInstancer.
// A tree grows as a real one does towards the light: points of light are scattered through the shape of its crown, every twig grows towards those nearest to it, and what a branch carries decides how thick it is.
// Leaves are cards from one picture (Art/leaves.png, made by _work/streets/leaves.py). Four levels: near, middle, far, and three crossed pictures.  Tools > Free Roam > Grow trees, or TreeBake.All()
public static class TreeBake
{
    class Kind
    {
        public string name, bark = "fine"; public int seed; public Color barkTint = Color.white, leafTint = Color.white; public float fork, trunk, lean, step = 0.55f; public System.Func<System.Random, Vector3?> light; public int lights = 700; public Vector3 mid, reach;   // light: a random point of the crown (null: try again); mid, reach: middle and size of the crown
        public int[] leaves; public float card = 1.5f, flat = 0.4f, droop = 0f, perTwig = 2.4f, tip = 0.016f, thick = 2.35f, up = 0.12f, flare = 0.9f, gloss = 0.3f; public bool rosette; public int ferns, crownCell = -1; public float crownCard;
    }
    static float F(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    static Vector3 InBall(System.Random r) { for (; ; ) { var v = new Vector3(F(r, -1f, 1f), F(r, -1f, 1f), F(r, -1f, 1f)); if (v.sqrMagnitude <= 1f) return v; } }

    // The street side of a tree is +z. A crown may reach far over the road, but not into the houses 6.4 m behind it, and over the road it begins above the buses.
    static Kind Rain(string name, int seed, float back, float front, float side, float top) => new Kind
    {
        name = name, seed = seed, bark = "rough", barkTint = new Color(0.60f, 0.55f, 0.50f), leafTint = new Color(1.00f, 1.02f, 0.86f), fork = 3.1f, trunk = 0.36f, lean = 0.25f, lights = 950, mid = new Vector3(0f, top - 3.2f, (front - back) * 0.5f), reach = new Vector3(side, 3.4f, (front + back) * 0.5f),
        light = r => { var v = InBall(r); float q = Mathf.Sqrt(v.x * v.x + v.z * v.z); if (q < 0.18f && r.NextDouble() < 0.7) return null; float hi = top - 3.4f * q * q - F(r, 0f, 0.4f), lo = top - 2.3f - 1.7f * q * q; float y = Mathf.Lerp(lo, hi, Mathf.Pow((float)r.NextDouble(), 0.6f)); return new Vector3(v.x * side, Mathf.Max(y, 5.3f), v.z > 0f ? v.z * front : v.z * back); },
        leaves = new[] { 0, 0, 0, 1 }, card = 1.75f, flat = 0.82f, perTwig = 2.3f, ferns = 7, up = 0.05f, gloss = 0.15f
    };
    static readonly Kind[] Kinds =
    {
        Rain("RainA", 11, 5.2f, 9.6f, 8.2f, 11.6f), Rain("RainB", 29, 5.0f, 9.0f, 7.4f, 12.4f), Rain("RainC", 47, 9.0f, 9.0f, 9.0f, 13.0f),
        new Kind { name = "AngsanaA", seed = 5, barkTint = new Color(0.72f, 0.66f, 0.56f), leafTint = new Color(1.02f, 1.05f, 0.9f), fork = 3.0f, trunk = 0.27f, lean = 0.2f, lights = 820, mid = new Vector3(0f, 8.2f, 0.5f), reach = new Vector3(5.4f, 4.6f, 5.4f),
            light = r => { var v = InBall(r); if (v.magnitude < 0.35f) return null; var p = new Vector3(v.x * 5.2f, 8.0f + v.y * 4.4f, 0.5f + v.z * 5.2f); return p.y < 4.7f && p.z > 0.6f || p.y < 3.9f ? null : p; }, leaves = new[] { 2, 2, 2, 3 }, card = 1.55f, flat = 0.30f, droop = 0.7f, perTwig = 2.5f, up = 0.10f },
        new Kind { name = "AngsanaB", seed = 71, barkTint = new Color(0.70f, 0.66f, 0.58f), leafTint = new Color(0.96f, 1.0f, 0.88f), fork = 2.7f, trunk = 0.24f, lean = 0.35f, lights = 700, mid = new Vector3(0.3f, 7.4f, 0.4f), reach = new Vector3(4.6f, 4.2f, 4.8f),
            light = r => { var v = InBall(r); if (v.magnitude < 0.3f) return null; var p = new Vector3(0.3f + v.x * 4.6f, 7.4f + v.y * 4.0f, 0.4f + v.z * 4.7f); return p.y < 4.7f && p.z > 0.6f || p.y < 3.7f ? null : p; }, leaves = new[] { 2 }, card = 1.5f, flat = 0.30f, droop = 0.8f, perTwig = 2.5f, up = 0.10f },
        new Kind { name = "Flame", seed = 23, bark = "rough", barkTint = new Color(0.66f, 0.62f, 0.58f), fork = 2.6f, trunk = 0.24f, lean = 0.2f, lights = 760, mid = new Vector3(0f, 7.2f, 0.4f), reach = new Vector3(4.8f, 3.4f, 5.0f),
            light = r => { var v = InBall(r); if (v.y < -0.35f || v.magnitude < 0.35f) return null; var p = new Vector3(v.x * 4.8f, 6.6f + v.y * 3.4f, 0.4f + v.z * 4.9f); return p.y < 4.6f && p.z > 0.6f ? null : p; }, leaves = new[] { 6 }, card = 1.5f, flat = 0.55f, perTwig = 2.3f, crownCell = 7, crownCard = 0.95f, gloss = 0.18f },
        new Kind { name = "SeaApple", seed = 37, bark = "rough", barkTint = new Color(0.72f, 0.58f, 0.48f), fork = 2.4f, trunk = 0.23f, lean = 0.1f, lights = 900, mid = new Vector3(0f, 6.9f, 0.1f), reach = new Vector3(3.3f, 4.6f, 3.3f),
            light = r => { var v = InBall(r); if (v.magnitude < 0.35f) return null; float t = v.y * 0.5f + 0.5f, k = Mathf.Lerp(1.08f, 0.62f, t); var p = new Vector3(v.x * 3.1f * k, 6.9f + v.y * 4.3f, 0.1f + v.z * 3.1f * k); return p.y < 4.4f && p.z > 0.8f || p.y < 2.9f ? null : p; }, leaves = new[] { 4, 4, 5 }, card = 1.2f, flat = 0.25f, perTwig = 3.0f, up = 0.2f, gloss = 0.7f },
        new Kind { name = "Frangipani", seed = 3, barkTint = new Color(0.86f, 0.84f, 0.80f), fork = 0.9f, trunk = 0.15f, lean = 0.3f, step = 0.38f, lights = 130, mid = new Vector3(0f, 3.0f, 0f), reach = new Vector3(2.3f, 1.8f, 2.3f), light = r => { var v = InBall(r); if (v.y < -0.3f || v.magnitude < 0.55f) return null; return new Vector3(v.x * 2.2f, 2.5f + v.y * 1.9f, v.z * 2.2f); }, leaves = new[] { 8, 9, 9 }, card = 0.85f, flat = 1f, perTwig = 1.7f, tip = 0.03f, thick = 2.6f, rosette = true, flare = 0.4f, gloss = 0.4f },
    };

    // ---------- meshes with a colour per corner: r sways, g rhythm, b light that reaches it, a tint ----------
    class Mb
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<Color32> c = new List<Color32>(); public readonly List<int> t = new List<int>();
        public void Add(Vector3 p, Vector3 nn, Vector2 u, Color k) { v.Add(p); n.Add(nn); uv.Add(u); c.Add(k); }
        public Mesh Mesh(string name) { var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); m.RecalculateTangents(); m.UploadMeshData(false); return m; }
    }
    static Vector2 Cell(int k, float x, float y) => new Vector2((k % 4 + Mathf.Lerp(0.006f, 0.994f, x)) * 0.25f, 1f - (k / 4 + Mathf.Lerp(0.994f, 0.006f, y)) * 0.25f);
    static readonly float[] footY = { 0.32f, 0.32f, 0.40f, 0.40f, 0.42f, 0.42f, 0.33f, 0.02f, 0.5f, 0.5f, 0.02f, 0.45f, 0.01f, 0.02f, 0f, 0.02f };
    // a card with leaves: its stalk at p, growing along 'to', facing 'face'; bend: how far its edges hang; bits: pieces each way
    static void Card(Mb m, int cell, Vector3 p, Vector3 to, Vector3 face, float size, float bend, int bits, System.Func<Vector3, Vector3, Vector3> normal, System.Func<Vector3, float> light, float sway, float rhythm, float tint)
    {
        Vector3 y = to.normalized, x = Vector3.Cross(face, y).normalized; if (x.sqrMagnitude < 0.1f) x = Vector3.Cross(Vector3.up, y).normalized; face = Vector3.Cross(y, x).normalized; int b = m.v.Count; float fy = footY[cell];
        for (int j = 0; j <= bits; j++) for (int i = 0; i <= bits; i++) { float u = i / (float)bits, w = j / (float)bits, a = u - 0.5f, h = w - fy; Vector3 q = p + x * a * size + y * h * size - Vector3.up * bend * size * (a * a * 2f + h * h * 0.8f); m.Add(q, normal(q, face), Cell(cell, u, w), new Color(Mathf.Clamp01(sway * (0.6f + 0.5f * Mathf.Abs(h))), rhythm, light(q), tint)); }
        for (int j = 0; j < bits; j++) for (int i = 0; i < bits; i++) { int k = b + j * (bits + 1) + i; m.t.Add(k); m.t.Add(k + bits + 1); m.t.Add(k + bits + 2); m.t.Add(k); m.t.Add(k + bits + 2); m.t.Add(k + 1); }
    }

    // ---------- growing ----------
    class Node { public Vector3 p; public int up = -1; public float r; public readonly List<int> kids = new List<int>(); }
    static List<Node> Grow(Kind k, System.Random r)
    {
        var nodes = new List<Node>(); float bendA = F(r, 0f, 6.28f), s = k.step; Vector3 p = Vector3.zero, lean = new Vector3(Mathf.Cos(bendA), 0f, Mathf.Sin(bendA) * 0.5f) * k.lean; nodes.Add(new Node { p = p });
        for (float y = s * 0.5f; y < k.fork; y += s * 0.5f) { float t = y / k.fork; nodes.Add(new Node { p = new Vector3(lean.x * Mathf.Sin(t * 2.4f) * 0.7f + lean.x * t * 0.4f, y, lean.z * t + 0.10f * k.lean * Mathf.Sin(t * 5f)), up = nodes.Count - 1 }); nodes[nodes.Count - 2].kids.Add(nodes.Count - 1); }
        var sun = new List<Vector3>(); for (int g = 0; sun.Count < k.lights && g < 100000; g++) { var q = k.light(r); if (q.HasValue) sun.Add(q.Value); }
        float near = s * 1.45f; int top = nodes.Count - 1;
        for (int turn = 0; turn < 90 && sun.Count > 0; turn++)
        {
            var pull = new Dictionary<int, Vector3>(); var hits = new Dictionary<int, int>(); foreach (var q in sun) { int best = -1; float bd = turn < 14 ? 1e9f : 5.5f * 5.5f; for (int i = top; i < nodes.Count; i++) { float d = (nodes[i].p - q).sqrMagnitude; if (d < bd) { bd = d; best = i; } } if (best < 0) continue; pull.TryGetValue(best, out var a); pull[best] = a + (q - nodes[best].p).normalized; hits.TryGetValue(best, out int c); hits[best] = c + 1; }
            int grown = 0; foreach (var kv in pull)
            {
                var o = nodes[kv.Key]; if (o.kids.Count > 3) continue; Vector3 was = o.up >= 0 ? (o.p - nodes[o.up].p).normalized : Vector3.up, d = (kv.Value / hits[kv.Key] + was * 0.45f + Vector3.up * k.up + InBall(r) * 0.28f).normalized, q = o.p + d * s; bool twice = false; foreach (int c in o.kids) twice |= (nodes[c].p - q).sqrMagnitude < s * s * 0.12f; if (twice) continue;
                nodes.Add(new Node { p = q, up = kv.Key }); o.kids.Add(nodes.Count - 1); grown++;
            }
            sun.RemoveAll(q => { for (int i = nodes.Count - 1; i >= Mathf.Max(top, nodes.Count - grown); i--) if ((nodes[i].p - q).sqrMagnitude < near * near) return true; return false; }); if (grown == 0) break;
        }
        // what a branch carries makes it thick; then the kinks are smoothed out
        for (int i = nodes.Count - 1; i >= 0; i--) { float a = 0f; foreach (int c in nodes[i].kids) a += Mathf.Pow(nodes[c].r, k.thick); nodes[i].r = Mathf.Max(k.tip, Mathf.Pow(a, 1f / k.thick)); }
        float f = k.trunk / nodes[top].r; for (int i = 0; i < nodes.Count; i++) { var o = nodes[i]; float w = Mathf.InverseLerp(k.tip, nodes[top].r, o.r); if (i > top) o.r = Mathf.Lerp(o.r, o.r * f, Mathf.Sqrt(w)); else o.r = k.trunk * Mathf.Lerp(1.12f, 1f, i / (float)Mathf.Max(1, top)); }
        for (int pass = 0; pass < 3; pass++) for (int i = 1; i < nodes.Count; i++) { var o = nodes[i]; if (o.kids.Count == 0 || i <= top) continue; int main = o.kids[0]; foreach (int c in o.kids) if (nodes[c].r > nodes[main].r) main = c; o.p = Vector3.Lerp(o.p, (nodes[o.up].p + nodes[main].p) * 0.5f, 0.45f); }
        return nodes;
    }
    // the wood: a tube along every branch, its thickest child going on
    static void Wood(Mb m, List<Node> nodes, Kind k, float least, int most, float seam)
    {
        var start = new Stack<(int from, int at)>(); start.Push((-1, 0)); while (start.Count > 0)
        {
            var (from, at) = start.Pop(); var line = new List<Vector3>(); var rad = new List<float>(); if (from >= 0) { line.Add(nodes[from].p); rad.Add(Mathf.Min(nodes[from].r * 0.8f, nodes[at].r * 1.25f)); }
            for (int i = at; i >= 0;) { var o = nodes[i]; if (o.r < least) break; line.Add(o.p); rad.Add(o.kids.Count == 0 ? o.r * 0.5f : o.r); int main = -1; foreach (int c in o.kids) if (main < 0 || nodes[c].r > nodes[main].r) main = c; foreach (int c in o.kids) if (c != main && nodes[c].r >= least) start.Push((i, c)); i = main; }
            if (line.Count < 2) continue; int sides = Mathf.Clamp(Mathf.RoundToInt(rad[0] / k.trunk * most), 3, most); bool foot = from < 0; Vector3 x = Vector3.Cross(line[1] - line[0], Vector3.forward).normalized; if (x.sqrMagnitude < 0.1f) x = Vector3.right; float v = 0f, ph = (at * 37 % 100) / 100f; float turns = Mathf.Max(1f, Mathf.Round(rad[0] * 6.28f / 0.9f));
            if (foot && most > 6) { line.Insert(1, Vector3.Lerp(line[0], line[1], 0.35f)); rad.Insert(1, rad[0]); }
            for (int j = 0; j < line.Count; j++)
            {
                Vector3 d = (j == 0 ? line[1] - line[0] : j == line.Count - 1 ? line[j] - line[j - 1] : line[j + 1] - line[j - 1]).normalized; x = (x - d * Vector3.Dot(x, d)).normalized; Vector3 z = Vector3.Cross(d, x); if (j > 0) v += (line[j] - line[j - 1]).magnitude; float y = line[j].y, sway = Mathf.Clamp01(0.25f - rad[j] * 2f) * 0.8f; int b = m.v.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides, R = rad[j]; if (foot) { float e = Mathf.Exp(-y / 0.38f) * k.flare; R *= 1f + e * (0.75f + 0.45f * Mathf.Sin(a * 5f + 1f) * (most > 6 ? 1f : 0f)); } Vector3 nn = x * Mathf.Cos(a) + z * Mathf.Sin(a); Vector3 q = line[j] + nn * R; if (foot && j == 0) q.y = -0.12f;
                    m.Add(q, nn, new Vector2(2f + i * turns / sides, v / 1.1f), new Color(sway, ph, Mathf.Clamp01(0.55f + y * 0.1f), 0.5f));
                }
                if (j == 0) continue; int p = b - sides - 1; for (int i = 0; i < sides; i++) { m.t.Add(p + i); m.t.Add(b + i); m.t.Add(b + i + 1); m.t.Add(p + i); m.t.Add(b + i + 1); m.t.Add(p + i + 1); }
            }
        }
    }
    static Mesh[] Tree(Kind k)
    {
        var r = new System.Random(k.seed); var nodes = Grow(k, r); Vector3 mid = k.mid, reach = k.reach; float Depth(Vector3 q) => new Vector3((q.x - mid.x) / reach.x, (q.y - mid.y) / reach.y, (q.z - mid.z) / reach.z).magnitude;
        Vector3 Nor(Vector3 q, Vector3 face) { Vector3 o = new Vector3((q.x - mid.x) / reach.x / reach.x, (q.y - mid.y + reach.y * 0.35f) / reach.y / reach.y, (q.z - mid.z) / reach.z / reach.z).normalized; if (Vector3.Dot(face, o) < 0f) face = -face; return (o * 0.78f + face * 0.34f + Vector3.up * 0.18f).normalized; }
        float Light(Vector3 q) { float d = Depth(q), up = Mathf.InverseLerp(-1f, 0.8f, (q.y - mid.y) / reach.y); return Mathf.Clamp01(Mathf.Lerp(0.30f, 1f, Mathf.SmoothStep(0f, 1f, (d - 0.30f) / 0.62f)) * Mathf.Lerp(0.62f, 1f, up)); }
        // where leaves sit: at the ends, and along the last thin twigs
        var twigs = new List<(Vector3 p, Vector3 d)>(); for (int i = 1; i < nodes.Count; i++) { var o = nodes[i]; if (o.up < 0) continue; Vector3 d = (o.p - nodes[o.up].p).normalized; if (o.kids.Count == 0) twigs.Add((o.p, d)); else if (!k.rosette && o.r < k.tip * 2.3f && o.kids.Count == 1) twigs.Add((o.p, (d + InBall(r) * 0.9f).normalized)); }
        var cards = new List<(int cell, Vector3 p, Vector3 to, Vector3 face, float size, float ph, float tint, bool main)>();
        foreach (var (p, d) in twigs)
        {
            int n = Mathf.Max(1, Mathf.FloorToInt(k.perTwig + (float)r.NextDouble())); float ph = (float)r.NextDouble(), tone = F(r, 0.2f, 0.8f); for (int i = 0; i < n; i++)
            {
                Vector3 to = (d * 0.8f + InBall(r) * 0.75f - Vector3.up * k.droop * F(r, 0.3f, 1f)).normalized, face = (Vector3.up * k.flat + InBall(r) * (1.05f - k.flat * 0.7f)).normalized; if (k.rosette) { face = i == 0 ? (d + Vector3.up * 0.3f).normalized : (d + InBall(r) * 0.8f).normalized; to = Vector3.Cross(face, InBall(r)).normalized; }
                cards.Add((k.leaves[r.Next(k.leaves.Length)], p + (k.rosette ? d * 0.03f * i : InBall(r) * 0.12f), to, face, k.card * F(r, 0.78f, 1.18f), ph, Mathf.Clamp01(tone + F(r, -0.2f, 0.2f)), i == 0));
            }
            if (k.crownCell >= 0 && d.y > -0.2f && p.y > mid.y && Depth(p) > 0.68f && r.NextDouble() < 0.55) for (int i = 0; i < 2; i++) cards.Add((k.crownCell, p + Vector3.up * 0.25f, (Vector3.up + InBall(r) * 0.25f).normalized, new Vector3(Mathf.Cos(i * 1.57f + ph * 3f), 0f, Mathf.Sin(i * 1.57f + ph * 3f)), k.crownCard * F(r, 0.8f, 1.15f), ph, 0.5f, i == 0));
        }
        var outp = new Mesh[3]; for (int L = 0; L < 3; L++)
        {
            var m = new Mb(); Wood(m, nodes, k, L == 0 ? k.tip * 1.05f : L == 1 ? 0.035f : 0.075f, L == 0 ? 12 : L == 1 ? 7 : 5, 0f); var pick = new System.Random(k.seed + L); float keep = L == 0 ? 1f : L == 1 ? 0.46f : 0.145f, grow = L == 0 ? 1f : L == 1 ? 1.38f : 2.15f; if (k.rosette) { keep = L == 0 ? 1f : L == 1 ? 0.7f : 0.45f; grow = L == 0 ? 1f : L == 1 ? 1.12f : 1.35f; }
            foreach (var c in cards) { if (pick.NextDouble() > keep * (c.main ? 1.15f : 0.9f)) continue; float g = c.cell == k.crownCell ? 1f + (grow - 1f) * 0.45f : grow; Card(m, c.cell, c.p, c.to, c.face, c.size * g, k.rosette ? 0.16f : 0.14f + k.droop * 0.12f, L == 0 ? 2 : 1, Nor, Light, 1f, c.ph, c.tint); }
            // bird's nest ferns in the forks
            if (L < 2) { var fr = new System.Random(k.seed + 5); int left = k.ferns; for (int i = 4; i < nodes.Count && left > 0; i++) { var o = nodes[i]; if (o.r < 0.09f || o.p.y < k.fork * 0.75f || fr.NextDouble() > (o.kids.Count > 1 ? 0.5 : 0.12)) continue; left--; Fern(m, o.p + Vector3.up * o.r * 0.7f, F(fr, 0.55f, 0.95f), L == 0 ? 13 : 7, fr); } }
            outp[L] = m.Mesh(k.name + "_" + L);
        }
        return outp;
    }
    static void Fern(Mb m, Vector3 p, float size, int blades, System.Random r)
    { for (int i = 0; i < blades; i++) { float a = i * 6.283f / blades + F(r, -0.2f, 0.2f), e = F(r, 0.35f, 1.1f); Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), to = (o * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e)).normalized, face = Vector3.Cross(Vector3.Cross(to, Vector3.up), to).normalized; Card(m, 12, p, to, face, size * F(r, 0.8f, 1.1f), 0.42f, 2, (q, f) => (Vector3.up * 0.8f + o * 0.5f).normalized, q => Mathf.Lerp(0.45f, 1f, (q - p).magnitude / size), 0.35f, a / 7f, F(r, 0.4f, 0.8f)); } }

    // ---------- shrubs, hedges, grass ----------
    static Mesh[] Bush(string name, int seed, int cell, float w, float h, int n, float card, float upright, float sway = 0.5f, float len = 0f)
    {
        var outp = new Mesh[3]; for (int L = 0; L < 3; L++)
        {
            var r = new System.Random(seed); var m = new Mb(); int c = L == 0 ? n : L == 1 ? Mathf.CeilToInt(n * 0.45f) : Mathf.CeilToInt(n * 0.2f); float g = L == 0 ? 1f : L == 1 ? 1.3f : 1.7f; Vector3 mid = Vector3.up * h * 0.35f;
            for (int i = 0; i < c; i++) { float a = F(r, 0f, 6.28f), q = Mathf.Sqrt((float)r.NextDouble()); Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), p = o * q * w * 0.5f; if (len > 0f) p = new Vector3(F(r, -len * 0.5f, len * 0.5f), 0f, F(r, -w * 0.5f, w * 0.5f)); p.y = upright > 0.8f ? 0f : F(r, 0f, h * 0.55f); Vector3 to = (Vector3.up * upright + o * (1f - upright) + InBall(r) * 0.2f).normalized, face = new Vector3(Mathf.Cos(a + 1.2f), 0.25f, Mathf.Sin(a + 1.2f)); if (upright < 0.8f) face = (o + InBall(r) * 0.6f + Vector3.up * 0.5f).normalized; Card(m, cell, p, to, face, card * g * F(r, 0.8f, 1.15f), 0.10f, L == 0 ? 2 : 1, (x, f) => ((x - mid).normalized * 0.7f + Vector3.up * 0.5f).normalized, x => Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(x.y / h * 1.1f)), sway, F(r, 0f, 1f), F(r, 0.2f, 0.8f)); }
            outp[L] = m.Mesh(name + "_" + L);
        }
        return outp;
    }
    // a clipped hedge 2 m long (along x), standing on its own twigs: a dark core and leaves on every face
    static Mesh[] Hedge(string name, int seed, float w, float h)
    {
        const float len = 2f; var outp = new Mesh[3]; for (int L = 0; L < 3; L++)
        {
            var r = new System.Random(seed); var m = new Mb(); float g = L == 0 ? 1f : L == 1 ? 1.35f : 2f; int n = L == 0 ? 120 : L == 1 ? 52 : 22;
            for (int i = 0; i < n; i++)
            {
                float a = (float)r.NextDouble() * (h * 2f + w); Vector3 p, o; float x = F(r, -len * 0.5f, len * 0.5f); if (a < w) { p = new Vector3(x, h - 0.05f, a - w * 0.5f); o = Vector3.up; } else { float y = (a - w) % h; bool s = a - w > h; p = new Vector3(x, y, s ? w * 0.5f - 0.04f : -w * 0.5f + 0.04f); o = s ? Vector3.forward : Vector3.back; }
                Vector3 to = (Vector3.up * 0.9f + o * 0.35f + InBall(r) * 0.5f).normalized, face = (o + InBall(r) * 0.45f).normalized; if (o.y > 0.5f) { to = (new Vector3(F(r, -1f, 1f), 0.5f, F(r, -1f, 1f))).normalized; } p -= to * 0.12f; Card(m, 10, p, to, face, 0.42f * g * F(r, 0.8f, 1.2f), 0.02f, 1, (q, f) => (o * 0.8f + f * 0.25f + Vector3.up * 0.25f).normalized, q => Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(q.y / h)), 0.12f, F(r, 0f, 1f), F(r, 0.25f, 0.75f));
            }
            // the core: twigs in the dark
            float cw = w * 0.5f - 0.07f, ch = h - 0.09f; void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nn) { int k = m.v.Count; foreach (var q in new[] { a, b, c, d }) m.Add(q, nn, Cell(10, 0.5f + q.x * 0.2f, 0.30f + (q.y / h) * 0.2f), new Color(0f, 0f, 0.22f, 0.3f)); m.t.Add(k); m.t.Add(k + 1); m.t.Add(k + 2); m.t.Add(k); m.t.Add(k + 2); m.t.Add(k + 3); } float e = len * 0.5f;
            Q(new Vector3(-e, 0f, -cw), new Vector3(-e, ch, -cw), new Vector3(e, ch, -cw), new Vector3(e, 0f, -cw), Vector3.back); Q(new Vector3(e, 0f, cw), new Vector3(e, ch, cw), new Vector3(-e, ch, cw), new Vector3(-e, 0f, cw), Vector3.forward); Q(new Vector3(-e, ch, -cw), new Vector3(-e, ch, cw), new Vector3(e, ch, cw), new Vector3(e, ch, -cw), Vector3.up);
            outp[L] = m.Mesh(name + "_" + L);
        }
        return outp;
    }

    // ---------- saving ----------
    static Material Mat(string dir, string name, string bark, Color leaf, Color barkTint, float gloss, float sway)
    {
        string p = dir + "/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); var sh = Shader.Find("FreeRoam/Foliage"); if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); } m.shader = sh; m.enableInstancing = true; m.SetTexture("_NoiseTex", Resources.Load<Texture2D>("Art/noise"));
        m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Art/leaves")); m.SetTexture("_BarkMap", Resources.Load<Texture2D>("Art/bark/" + bark)); m.SetTexture("_BarkBump", Resources.Load<Texture2D>("Art/bark/" + bark + "_n")); m.SetColor("_BaseColor", leaf); m.SetColor("_BarkColor", barkTint); m.SetFloat("_Gloss", gloss); m.SetFloat("_Sway", sway); m.SetFloat("_Cutoff", 0.38f); EditorUtility.SetDirty(m); return m;
    }
    static Mesh Keep(string dir, Mesh m) { string p = dir + "/" + m.name + ".asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (old) { EditorUtility.CopySerialized(m, old); return old; } AssetDatabase.CreateAsset(m, p); return m; }
    static void Save(string name, Mesh[] lods, Material mat, float[] dist, float draw, Mesh far, Material farMat, float farFrom)
    {
        string dir = "Assets/Resources/Props/" + name; for (int i = 0; i < lods.Length; i++) lods[i] = Keep(dir, lods[i]); if (far) far = Keep(dir, far);
        var root = new GameObject(name); root.AddComponent<MeshFilter>().sharedMesh = lods[0]; root.AddComponent<MeshRenderer>().sharedMaterial = mat; var pl = root.AddComponent<PropLods>(); var b = lods[0].bounds; pl.lods = lods; pl.forceLod = new[] { -1, -1, -1 }; pl.lodDistance = dist; pl.drawDistance = draw; pl.radius = b.extents.magnitude; pl.materials = new[] { mat }; pl.farMesh = far; pl.farMaterial = farMat; pl.farFrom = farFrom;
        PrefabUtility.SaveAsPrefabAsset(root, dir + "/" + name + ".prefab"); Object.DestroyImmediate(root);
    }
    // the far picture: the tree from the front, the side and above, on three crossed cards
    static (Mesh, Material) Far(string dir, string name, Mesh full, Material mat)
    {
        const int S = 512; Bounds b = full.bounds; float w = Mathf.Max(b.size.x, b.size.z) * 0.5f * 1.02f, h = b.size.y * 0.5f * 1.02f; Vector3 c = b.center; string pic = dir + "/" + name + "_far.png"; var rt = new RenderTexture(S * 2, S * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 }; int pass = mat.FindPass("Flat");
        var cb = new CommandBuffer(); cb.SetRenderTarget(rt); cb.ClearRenderTarget(true, true, Color.clear); void Shot(int x, int y, Vector3 dir2, Vector3 up, float ww, float hh, float dd)
        { var view = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(c - dir2 * (dd + 1f), Quaternion.LookRotation(dir2, up), Vector3.one).inverse; cb.SetViewport(new Rect(x * S, y * S, S, S)); cb.SetViewProjectionMatrices(view, Matrix4x4.Ortho(-ww, ww, -hh, hh, 0.1f, dd * 2f + 2f)); cb.DrawMesh(full, Matrix4x4.identity, mat, 0, pass); }
        Shot(0, 0, Vector3.forward, Vector3.up, w, h, w); Shot(1, 0, Vector3.left, Vector3.up, w, h, w); Shot(0, 1, Vector3.down, Vector3.forward, w, w, h); Graphics.ExecuteCommandBuffer(cb); cb.Release();
        RenderTexture.active = rt; var t = new Texture2D(S * 2, S * 2, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, S * 2, S * 2), 0, 0); RenderTexture.active = null; rt.Release();
        // colour carried outwards under the holes, so that small copies of the picture get no dark rims
        var px = t.GetPixels32(); int W = S * 2; for (int k = 0; k < 10; k++) { var q = (Color32[])px.Clone(); for (int y = 1; y < W - 1; y++) for (int x = 1; x < W - 1; x++) { int i = y * W + x; if (q[i].a != 0) continue; int rr = 0, gg = 0, bb = 0, n = 0; foreach (int o in new[] { 1, -1, W, -W }) { var z = q[i + o]; if (z.a == 0) continue; rr += z.r; gg += z.g; bb += z.b; n++; } if (n > 0) px[i] = new Color32((byte)(rr / n), (byte)(gg / n), (byte)(bb / n), 1); } }
        t.SetPixels32(px); File.WriteAllBytes(pic, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(pic); Import(pic, 1024);
        string fp = dir + "/" + name + "_far.mat"; var fm = AssetDatabase.LoadAssetAtPath<Material>(fp); if (!fm) { fm = new Material(mat); AssetDatabase.CreateAsset(fm, fp); } fm.CopyPropertiesFromMaterial(mat); fm.shader = mat.shader; fm.enableInstancing = true; fm.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(pic)); fm.SetColor("_BaseColor", Color.white); fm.SetFloat("_Sway", 0f); fm.SetFloat("_Cutoff", 0.36f); fm.SetFloat("_Gloss", 0f); EditorUtility.SetDirty(fm);
        var m = new Mb(); void Quad(Vector3 x, Vector3 y, Vector2 u0) { const int N = 3; int k = m.v.Count; for (int j = 0; j <= N; j++) for (int i = 0; i <= N; i++) { float a = i / (float)N, d = j / (float)N; Vector3 q = c + x * (a * 2f - 1f) + y * (d * 2f - 1f); Vector3 nn = ((q - c).normalized * 0.85f + Vector3.up * 0.55f).normalized; m.Add(q, nn, u0 + new Vector2(Mathf.Lerp(0.004f, 0.496f, a), Mathf.Lerp(0.004f, 0.496f, d)), new Color(0f, 0f, Mathf.Lerp(0.62f, 1f, d), 0.5f)); } for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { int o = k + j * (N + 1) + i; m.t.Add(o); m.t.Add(o + N + 1); m.t.Add(o + N + 2); m.t.Add(o); m.t.Add(o + N + 2); m.t.Add(o + 1); } }
        Quad(Vector3.right * w, Vector3.up * h, Vector2.zero); Quad(Vector3.forward * w, Vector3.up * h, new Vector2(0.5f, 0f)); { int at = m.v.Count; Quad(Vector3.right * w, Vector3.forward * w, new Vector2(0f, 0.5f)); for (int i = at; i < m.v.Count; i++) { m.v[i] += Vector3.up * h * 0.25f; m.n[i] = Vector3.up; m.c[i] = new Color(0f, 0f, 1f, 0.5f); } }
        return (m.Mesh(name + "_far"), fm);
    }
    static void Import(string p, int size, bool normal = false)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(p); if (!ti) return; ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.maxTextureSize = size; ti.mipmapEnabled = true; ti.anisoLevel = 4; if (!normal && p.EndsWith(".png")) { ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = false; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.4f; ti.mipmapFilter = TextureImporterMipFilter.KaiserFilter; ti.wrapMode = TextureWrapMode.Clamp; } ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
    }

    public static string Pictures() { Import("Assets/Resources/Art/leaves.png", 2048); foreach (var b in new[] { "rough", "fine" }) { Import("Assets/Resources/Art/bark/" + b + ".jpg", 1024); Import("Assets/Resources/Art/bark/" + b + "_n.jpg", 1024, true); } return "ok"; }
    [MenuItem("Tools/Free Roam/Grow trees")] public static void All() { Pictures(); foreach (var k in Kinds) One(k.name); Small(); AssetDatabase.SaveAssets(); }
    public static string One(string name)
    {
        var k = System.Array.Find(Kinds, x => x.name == name); string dir = "Assets/Resources/Props/" + name; Directory.CreateDirectory(dir); AssetDatabase.Refresh(); var lods = Tree(k); var mat = Mat(dir, name, k.bark, k.leafTint, k.barkTint, k.gloss, 1f); var (far, fm) = Far(dir, name, lods[0], mat); string s = name + ":"; foreach (var m in lods) s += " " + m.triangles.Length / 3; s += " size " + lods[0].bounds.size;
        Save(name, lods, mat, new[] { 22f, 52f }, name == "Frangipani" ? 220f : 460f, far, fm, 105f); return s;
    }
    public static string Small()
    {
        string s = ""; void Do(string name, Mesh[] l, float gloss, float draw) { string dir = "Assets/Resources/Props/" + name; Directory.CreateDirectory(dir); AssetDatabase.Refresh(); Save(name, l, Mat(dir, name, "fine", Color.white, Color.white, gloss, 1f), new[] { 12f, 30f }, draw, null, null, 0f); s += name + " " + l[0].triangles.Length / 3 + " " + l[0].bounds.size + "; "; }
        Do("Hedge", Hedge("Hedge", 4, 0.75f, 0.85f), 0.3f, 190f); Do("Ixora", Bush("Ixora", 8, 15, 0.8f, 0.75f, 26, 0.72f, 0.55f), 0.35f, 130f); Do("Heliconia", Bush("Heliconia", 9, 13, 0.7f, 1.5f, 11, 1.55f, 0.92f), 0.4f, 150f); Do("Bougainvillea", Bush("Bougainvillea", 12, 11, 0.9f, 0.7f, 26, 0.85f, 0.35f, 0.7f, 1.4f), 0.2f, 170f);
        { var l = new Mesh[3]; for (int L = 0; L < 3; L++) { var m = new Mb(); Fern(m, Vector3.zero, 0.95f, L == 0 ? 17 : L == 1 ? 10 : 6, new System.Random(6)); l[L] = m.Mesh("NestFern_" + L); } Do("NestFern", l, 0.4f, 110f); }
        return s;
    }
}
