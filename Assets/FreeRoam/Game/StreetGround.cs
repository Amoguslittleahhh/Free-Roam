using System.Collections.Generic;
using UnityEngine;

// The ground between kerb and buildings: kerb stones with a channel, the green strip, the cycle path that runs round every block and over every junction, the footpath, corners that slope down to the crossings, and where cars drive in.
// Everything is one mesh per block in one material (Ground.shader, mode 6): the texture coordinates say what is laid where (kind x 16 + metres in from the kerb, metres along it). The solid ground has the same shape as the one that is drawn.
public static partial class City
{
    public enum Lay { Lot, Green, Cycle, Foot, Kerb, Channel, Corner, Drive, Bed, Deck, Setts }
    public const float DROP = 8.9f, RAMP = 1.9f;   // the kerb is lowered up to 8.9 m from each corner of a block (cycle crossing and zebra); there the pavement rises from the road over 1.9 m
    const float LOW = 0.013f, SLOPE = 0.8f;       // height of a lowered kerb above the road; length of the slope along the kerb
    static Material stripM, markM;
    static readonly List<(int side, float a, float b, Lay kind)> plots = new List<(int, float, float, Lay)>();   // stretches of the green strip of the block being built that are laid with something else

    static void StreetMaterials()
    {
        stripM = CityArt.Ground("Paving", 6, new Color(0.80f, 0.84f, 1.02f), 2.4f, walkM); markM = CityArt.Ground("Asphalt", 7, new Color(0.62f, 0.62f, 0.63f), 3f, paintW);
        Texture Of(string set) { var m = Resources.Load<Material>("PBR/" + set + "/" + set); return m ? m.GetTexture("_BaseMap") : null; }
        if (stripM.HasTexture("_GrassMap")) { stripM.SetTexture("_GrassMap", Of("Grass")); stripM.SetTexture("_RoadMap", Of("Asphalt")); } if (markM.HasTexture("_MarkTex")) { markM.SetTexture("_MarkTex", Resources.Load<Texture2D>("Art/marks")); markM.SetTexture("_RoadMap", Of("Asphalt")); }
    }

    // ---------- where things are ----------
    // metres from the nearest corner of the block along the side a point lies at, and in from its (rounded) kerb
    static void Off(Block b, float x, float z, out float along, out float d)
    {
        float a = Mathf.Min(x - b.x0, b.x1 - x), c = Mathf.Min(z - b.z0, b.z1 - z); along = Mathf.Max(a, c); d = Mathf.Min(a, c);
        if (a < CORNER_R && c < CORNER_R) { float u = CORNER_R - a, w = CORNER_R - c; d = CORNER_R - Mathf.Sqrt(u * u + w * w); }
    }
    static float Rise(float drop, float d) => Mathf.Lerp(KERB, Mathf.Lerp(LOW, KERB, Mathf.Clamp01(d / RAMP)), drop);
    static float DropAt(float along) => Mathf.Clamp01((DROP + SLOPE - along) / SLOPE);   // 1: lowered, 0: full height
    // the height of the ground one walks on at street level: road, lowered kerbs, pavement
    public static float GroundY(float x, float z)
    {
        var b = BlockAt(x, z); if (b == null) return 0f; Off(b, x, z, out float along, out float d); if (d < 0f) return 0f; if (d >= RAMP) return KERB; float drop = DropAt(along);
        if (drop < 1f && b.drives.Count > 0) { int side = SideOf(b, x, z); float s = AlongSide(b, side, new Vector3(x, 0f, z)); foreach (var g in b.drives) if (g.side == side) drop = Mathf.Max(drop, Mathf.Clamp01((Mathf.Min(s - g.from, g.to - s) + SLOPE) / SLOPE)); }
        return Rise(drop, d);
    }
    public static float GroundY(Vector3 p) => GroundY(p.x, p.z);
    public static int SideOf(Block b, float x, float z) { float s = z - b.z0, e = b.x1 - x, n = b.z1 - z, w = x - b.x0, m = Mathf.Min(Mathf.Min(s, e), Mathf.Min(n, w)); return m == s ? 0 : m == e ? 1 : m == n ? 2 : 3; }

    // ---------- the cycle path (for riders) ----------
    // A point on the cycle path round a block: side 0 south, 1 east, 2 north, 3 west; s 0..48 metres along it (counter-clockwise seen from above, as SidewalkEdge); off: metres to the block's side of the path's middle line (0.5 = the lane nearer the buildings).
    // Within 5 m of a corner the path bends round it, so s may simply run on from side to side. Keep left: riding with s growing, the left lane is off = +0.5.
    public static Vector3 CyclePoint(Block b, int side, float s, float off = 0f)
    {
        side += Mathf.FloorToInt(s / BLOCK); s = Mathf.Repeat(s, BLOCK); side &= 3; float d = (CYCLE0 + CYCLE1) * 0.5f + off; Vector3 p;
        if (s >= CORNER_R && s <= BLOCK - CORNER_R) p = Edge(b, side, s, d);
        else
        {
            int end = s < CORNER_R ? (side + 3) & 3 : side; float t = s < CORNER_R ? 0.5f + s / CORNER_R * 0.5f : (s - (BLOCK - CORNER_R)) / CORNER_R * 0.5f, a = (-90f + end * 90f + 90f * t) * Mathf.Deg2Rad, r = CORNER_R - d;   // the corner at the end of side "end"
            Vector3 c = Edge(b, end, BLOCK - CORNER_R, CORNER_R); p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
        }
        p.y = KERB; return p;
    }
    // Over the junction: the cycle crossing that leads straight on from the end (s = 48) or the beginning (s = 0) of a side to the same side of the next block. False at the edge of the city.
    public static bool CycleCross(Block b, int side, bool atEnd, out Vector3 from, out Vector3 to, out Block next, float off = 0f)
    {
        float d = (CYCLE0 + CYCLE1) * 0.5f + off; from = Edge(b, side, atEnd ? BLOCK : 0f, d); int di = side == 0 ? 1 : side == 2 ? -1 : 0, dj = side == 1 ? 1 : side == 3 ? -1 : 0; if (!atEnd) { di = -di; dj = -dj; } int i = b.i + di, j = b.j + dj;
        next = i >= 0 && j >= 0 && i < N && j < N ? Blocks[i, j] : null; to = from + new Vector3(di, 0f, dj) * ROAD; from.y = to.y = 0f; return next != null;
    }
    // is this spot on a cycle path or a cycle crossing?
    public static bool OnCyclePath(Vector3 p)
    {
        var b = BlockAt(p.x, p.z); if (b != null) { Off(b, p.x, p.z, out float along, out float d); if (d > CYCLE0 && d < CYCLE1) return true; if (along > CORNER_R || d < 0f) return false; float a = Mathf.Min(p.x - b.x0, b.x1 - p.x), c = Mathf.Min(p.z - b.z0, b.z1 - p.z); return a > CYCLE0 && a < CYCLE1 || c > CYCLE0 && c < CYCLE1; }
        float E = HALF + ROAD * 0.5f; if (Mathf.Abs(p.x) > E || Mathf.Abs(p.z) > E) return OnShorePath(p); float rx = Mathf.Abs(p.x - Road(NearestRoad(p.x))) - ROAD * 0.5f, rz = Mathf.Abs(p.z - Road(NearestRoad(p.z))) - ROAD * 0.5f; return rx > CYCLE0 && rx < CYCLE1 || rz > CYCLE0 && rz < CYCLE1;
    }

    // ---------- building it ----------
    static Mesh ringSolid;
    static void Pavement(Work o)
    {
        var b = o.b; var q = o.c[stripM]; var solid = new List<Vector3>(); var solidT = new List<int>();
        Vector2 U(Lay k, float d, float s) => new Vector2((int)k * 16f + d, s);
        // a piece with its four corners given as (along, in from the kerb): at(s, d) places them
        void Piece(System.Func<float, float, Vector3> at, Lay k, float s0, float s1, float d0, float d1, float us0, float us1, float drop0 = 0f, float drop1 = 0f)
        {
            Vector3 P(float s, float d, float drop) { var v = at(s, d); v.y = Rise(drop, d); return v; } Vector3 a = P(s0, d0, drop0), c = P(s0, d1, drop0), e = P(s1, d1, drop1), f = P(s1, d0, drop1); Vector3 n = Vector3.Cross(c - a, e - a); if (n.sqrMagnitude < 1e-9f) n = Vector3.Cross(e - a, f - a); n = n.sqrMagnitude < 1e-9f ? Vector3.up : n.normalized;
            q.Quad(a, c, e, f, n, U(k, d0, us0), U(k, d1, us0), U(k, d1, us1), U(k, d0, us1)); int i = solid.Count; solid.Add(a); solid.Add(c); solid.Add(e); solid.Add(f); solidT.Add(i); solidT.Add(i + 1); solidT.Add(i + 2); solidT.Add(i); solidT.Add(i + 2); solidT.Add(i + 3);
        }
        // the kerb: a stone 15 cm wide with a rounded edge, and the channel before it
        void Stone(System.Func<float, float, Vector3> at, float s0, float s1, float us0, float us1, float drop0, float drop1)
        {
            Vector3 V(float s, float d, float y) { var v = at(s, d); v.y = y; return v; } float h0 = Rise(drop0, 0f), h1 = Rise(drop1, 0f), top0 = Rise(drop0, 0.15f), top1 = Rise(drop1, 0.15f), e = Mathf.Min(0.035f, h0 * 0.8f), g = Mathf.Min(0.035f, h1 * 0.8f); Vector3 Outw(float s) => (at(s, 0f) - at(s, 1f)).normalized; Vector3 w0 = Outw(s0), w1 = Outw(s1), up = Vector3.up;
            void Strip(Vector3 a, Vector3 c, Vector3 f, Vector3 d, Vector3 na, Vector3 nc, Vector3 nf, Vector3 nd, float ua, float uc) { int i = q.Count; q.v.Add(a); q.v.Add(c); q.v.Add(f); q.v.Add(d); q.n.Add(na); q.n.Add(nc); q.n.Add(nf); q.n.Add(nd); q.uv.Add(U(Lay.Kerb, ua, us0)); q.uv.Add(U(Lay.Kerb, uc, us0)); q.uv.Add(U(Lay.Kerb, uc, us1)); q.uv.Add(U(Lay.Kerb, ua, us1)); q.t.Add(i); q.t.Add(i + 1); q.t.Add(i + 2); q.t.Add(i); q.t.Add(i + 2); q.t.Add(i + 3); }
            Vector3 m0 = (w0 + up).normalized, m1 = (w1 + up).normalized; Strip(V(s0, 0f, -0.02f), V(s0, 0f, h0 - e), V(s1, 0f, h1 - g), V(s1, 0f, -0.02f), w0, w0, w1, w1, 0f, 0.1f); Strip(V(s0, 0f, h0 - e), V(s0, 0.012f, h0 - e * 0.3f), V(s1, 0.012f, h1 - g * 0.3f), V(s1, 0f, h1 - g), w0, m0, m1, w1, 0.1f, 0.12f);
            Strip(V(s0, 0.012f, h0 - e * 0.3f), V(s0, 0.04f, h0), V(s1, 0.04f, h1), V(s1, 0.012f, h1 - g * 0.3f), m0, up, up, m1, 0.12f, 0.14f); Strip(V(s0, 0.04f, h0), V(s0, 0.15f, top0), V(s1, 0.15f, top1), V(s1, 0.04f, h1), up, up, up, up, 0.14f, 0.25f);
            { Vector3 a = V(s0, -0.34f, 0.005f), c = V(s0, 0.005f, 0.004f), f = V(s1, 0.005f, 0.004f), d = V(s1, -0.34f, 0.005f); q.Quad(a, c, f, d, up, U(Lay.Channel, 1f - 0.34f, us0), U(Lay.Channel, 1f, us0), U(Lay.Channel, 1f, us1), U(Lay.Channel, 1f - 0.34f, us1)); }
            { int i = solid.Count; solid.Add(V(s0, 0f, -0.1f)); solid.Add(V(s0, 0f, h0)); solid.Add(V(s1, 0f, h1)); solid.Add(V(s1, 0f, -0.1f)); solid.Add(V(s0, 0.15f, top0)); solid.Add(V(s1, 0.15f, top1)); foreach (int k in kerbTris) solidT.Add(i + k); }
        }
        var cuts = new List<float>();
        for (int side = 0; side < 4; side++)
        {
            int sd = side; Vector3 At(float s, float d) => Edge(b, sd, s, d); const float R = CORNER_R, L = BLOCK - CORNER_R; float u0 = side * BLOCK;
            // where along this side the height or the paving changes
            cuts.Clear(); cuts.Add(R); cuts.Add(L); foreach (float c in new[] { DROP, DROP + SLOPE }) { cuts.Add(c); cuts.Add(BLOCK - c); } foreach (var g in b.drives) if (g.side == side) { cuts.Add(g.from); cuts.Add(g.to); cuts.Add(g.from - SLOPE); cuts.Add(g.to + SLOPE); } foreach (var p in plots) if (p.side == side) { cuts.Add(p.a); cuts.Add(p.b); }
            cuts.Sort(); float DropOf(float s) { float v = DropAt(Mathf.Min(s, BLOCK - s)); foreach (var g in b.drives) if (g.side == sd) v = Mathf.Max(v, Mathf.Clamp01((Mathf.Min(s - g.from, g.to - s) + SLOPE) / SLOPE)); return v; }
            Lay KindOf(float s) { foreach (var g in b.drives) if (g.side == sd && s > g.from && s < g.to) return Lay.Drive; if (s < DROP + SLOPE || s > BLOCK - DROP - SLOPE) return Lay.Corner; foreach (var p in plots) if (p.side == sd && s > p.a && s < p.b) return p.kind; return Lay.Green; }
            float from = R; for (int i = 0; i < cuts.Count; i++)
            {
                float to = Mathf.Clamp(cuts[i], R, L); if (to - from < 0.01f) continue; float d0 = DropOf(from), d1 = DropOf(to); var k = KindOf((from + to) * 0.5f);
                Stone(At, from, to, u0 + from, u0 + to, d0, d1); Piece(At, k, from, to, 0.15f, RAMP, u0 + from, u0 + to, d0, d1); Piece(At, k, from, to, RAMP, GREEN_W, u0 + from, u0 + to, d0, d1); from = to;
            }
            Piece(At, Lay.Cycle, R, L, CYCLE0, FOOT0, u0 + R, u0 + L); Piece(At, Lay.Foot, R, L, FOOT0, R, u0 + R, u0 + L);
            if (side % 2 == 0) Piece(At, Lay.Foot, R, L, R, FOOT1, u0 + R, u0 + L); else Piece(At, Lay.Foot, FOOT1, BLOCK - FOOT1, R, FOOT1, u0 + FOOT1, u0 + BLOCK - FOOT1);
            // the corner at the end of this side: rings round the middle of its curve
            Vector3 mid = Edge(b, side, L, R); float a0 = -90f + side * 90f; const int SEG = 9; Vector3 Bend(float t, float d) { float a = (a0 + 90f * t) * Mathf.Deg2Rad; return mid + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (R - d); }
            for (int i = 0; i < SEG; i++)
            {
                float t0 = i / (float)SEG, t1 = (i + 1f) / SEG, w0 = u0 + L + t0 * 2f * R, w1 = u0 + L + t1 * 2f * R, len = R * Mathf.PI * 0.5f; Stone(Bend, t0, t1, u0 + L + t0 * len, u0 + L + t1 * len, 1f, 1f); Piece(Bend, Lay.Corner, t0, t1, 0.15f, RAMP, w0, w1, 1f, 1f); Piece(Bend, Lay.Corner, t0, t1, RAMP, GREEN_W, w0, w1, 1f, 1f);
                Piece(Bend, Lay.Cycle, t0, t1, CYCLE0, FOOT0, w0, w1); Piece(Bend, Lay.Foot, t0, t1, FOOT0, R, w0, w1);
            }
        }
        // the lot itself, open where steps lead down
        var lot = Rect.MinMaxRect(b.x0 + FOOT1, b.z0 + FOOT1, b.x1 - FOOT1, b.z1 - FOOT1); foreach (var r in Around(lot, holes))
        {
            Vector3 a = new Vector3(r.xMin, KERB, r.yMin), c = new Vector3(r.xMin, KERB, r.yMax), e = new Vector3(r.xMax, KERB, r.yMax), f = new Vector3(r.xMax, KERB, r.yMin); q.Quad(a, c, e, f, Vector3.up, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); int i = solid.Count; solid.Add(a); solid.Add(c); solid.Add(e); solid.Add(f); solidT.Add(i); solidT.Add(i + 1); solidT.Add(i + 2); solidT.Add(i); solidT.Add(i + 2); solidT.Add(i + 3);
        }
        // the same solid shape under every block without driveways and steps, prepared once
        bool plain = b.drives.Count == 0; foreach (var h in holes) plain &= !h.Overlaps(lot); Vector3 at0 = new Vector3(b.x0, 0f, b.z0); var go = new GameObject("pavement"); go.transform.SetParent(o.t, false); go.isStatic = true; go.transform.position = at0; var mc = go.AddComponent<MeshCollider>();
        if (plain && ringSolid) { mc.sharedMesh = ringSolid; return; } for (int i = 0; i < solid.Count; i++) solid[i] -= at0; var m = new Mesh { name = "pavement solid" }; m.SetVertices(solid); m.SetTriangles(solidT, 0); mc.sharedMesh = m; if (plain) ringSolid = m;
    }
    static readonly int[] kerbTris = { 0, 1, 2, 0, 2, 3, 1, 4, 5, 1, 5, 2 };

    // ---------- painted signs ----------
    public enum Mark { Bicycle, Straight, StraightLeft, StraightRight, Left, Right, Slow, Bus, Stop, Look, Walker, GiveWay, Arrow, Forty, Wheelchair, Full }
    // a sign on the ground, read by somebody who looks along 'ahead'; w across, l along
    static void Sign(GameKit.MB q, Mark k, Vector3 at, Vector3 ahead, float w, float l, bool path = false, bool yellow = false)
    {
        Vector3 r = new Vector3(ahead.z, 0f, -ahead.x) * w * 0.5f, f = ahead * l * 0.5f; int i = (int)k; float u = i % 4 * 0.25f, v = 0.75f - i / 4 * 0.25f, b = (path ? 2f : 0f) + (yellow ? 4f : 0f); q.Quad(at - r - f, at - r + f, at + r + f, at + r - f, Vector3.up, new Vector2(b + u, v), new Vector2(b + u, v + 0.25f), new Vector2(b + u + 0.25f, v + 0.25f), new Vector2(b + u + 0.25f, v));
    }

    // on the cycle path of a block: bicycles in both lanes, SLOW before the corners
    static void PathSigns(Work o)
    {
        var b = o.b; var q = o.c.Small(markM); const float up = 0.006f; for (int side = 0; side < 4; side++)
        {
            Vector3 ahead = Quaternion.Euler(0f, 90f, 0f) * Inward(side); void Put(Mark k, float s, float off, float w, float l) { foreach (var g in b.drives) if (g.side == side && s > g.from - 1.5f && s < g.to + 1.5f) return; Sign(q, k, Edge(b, side, s, 3.2f + off) + Vector3.up * up, off > 0f ? ahead : -ahead, w, l, true); }
            Put(Mark.Slow, 36.4f, 0.45f, 0.70f, 1.3f); Put(Mark.Slow, 11.6f, -0.45f, 0.70f, 1.3f); Put(Mark.Bicycle, 13.6f, 0.45f, 0.74f, 1.0f); Put(Mark.Arrow, 14.8f, 0.45f, 0.5f, 0.9f); Put(Mark.Bicycle, 34.4f, -0.45f, 0.74f, 1.0f); Put(Mark.Arrow, 33.2f, -0.45f, 0.5f, 0.9f);
        }
    }
    // the cycle crossings beside both zebras of a piece of road, and the arrows in its lanes
    static void CrossRoad(Chunk c, int axis, int k, int s, float rc, float a, float b, float Y)
    {
        var q = c[stripM]; void Band(float z0, float z1) { Vector2 U(float d, float along) => new Vector2(11 * 16f + d, along); const float H = ROAD * 0.5f - 0.02f; if (axis == 1) q.Quad(new Vector3(rc - H, Y, z0), new Vector3(rc - H, Y, z1), new Vector3(rc + H, Y, z1), new Vector3(rc + H, Y, z0), Vector3.up, U(0f, 0f), U(z1 - z0, 0f), U(z1 - z0, 2f * H), U(0f, 2f * H)); else q.Quad(new Vector3(z0, Y, rc - H), new Vector3(z0, Y, rc + H), new Vector3(z1, Y, rc + H), new Vector3(z1, Y, rc - H), Vector3.up, U(0f, 0f), U(0f, 2f * H), U(z1 - z0, 2f * H), U(z1 - z0, 0f)); }
        Band(a + CYCLE0, a + CYCLE1); Band(b - CYCLE1, b - CYCLE0);
        for (int e = 0; e < 2; e++)
        {
            Vector3 dir = axis == 1 ? (e == 0 ? Vector3.back : Vector3.forward) : (e == 0 ? Vector3.left : Vector3.right), side = KeepSide(dir); float z = e == 0 ? a + 15.4f : b - 15.4f; Vector3 mid = axis == 1 ? new Vector3(rc, Y, z) : new Vector3(z, Y, rc);
            int j = s + e, jd = e == 0 ? -1 : 1; bool on = j + jd >= 0 && j + jd <= N; float sg = axis == 1 ? side.x : side.z; int kl = k + (sg > 0f ? 1 : -1), kr = k - (sg > 0f ? 1 : -1); bool le = kl >= 0 && kl <= N, ri = kr >= 0 && kr <= N;
            Sign(c[markM], on ? le ? Mark.StraightLeft : Mark.Straight : le ? Mark.Left : Mark.Right, mid + side * LANE * 1.5f, dir, 2.4f, 4.6f); Sign(c[markM], on ? ri ? Mark.StraightRight : Mark.Straight : ri ? Mark.Right : Mark.Left, mid + side * LANE * 0.5f, dir, 2.4f, 4.6f);
        }
    }
    // junctions that must be kept clear: a yellow grid
    static bool BoxJunction(int i, int j) => i > 0 && j > 0 && i < N && j < N && (i * 3 + j * 5) % 4 == 0;
    static void YellowBox(Chunk c, float x, float z, float Y)
    {
        var q = c[paintY]; const float H = 6.4f, W = 0.075f; void Bar(Vector2 p, Vector2 r) { Vector2 d = (r - p).normalized * W, n = new Vector2(-d.y, d.x); if ((r - p).sqrMagnitude < 0.05f) return; Vector3 V(Vector2 t) => new Vector3(x + t.x, Y, z + t.y); q.Quad(V(p - n), V(p + n), V(r + n), V(r - n), Vector3.up, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); }
        Bar(new Vector2(-H, -H), new Vector2(-H, H)); Bar(new Vector2(-H, H), new Vector2(H, H)); Bar(new Vector2(H, H), new Vector2(H, -H)); Bar(new Vector2(H, -H), new Vector2(-H, -H));
        for (float t = -H + 2.13f; t < H * 3f; t += 2.133f) { float e = t - H; /* lines x + z = e and x - z = e */ float lo = Mathf.Max(-H, e - H), hi = Mathf.Min(H, e + H); if (hi - lo < 0.1f) continue; Bar(new Vector2(lo, e - lo), new Vector2(hi, e - hi)); Bar(new Vector2(lo, lo - e), new Vector2(hi, hi - e)); }
    }
    static bool OnShorePath(Vector3 p) => false;
}
