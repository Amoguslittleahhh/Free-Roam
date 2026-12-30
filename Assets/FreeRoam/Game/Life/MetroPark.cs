using System.Collections.Generic;
using UnityEngine;

// Where the railway touches the ground plan of the city: which stretches of kerb belong to a station, which blocks lie under the curves of the viaduct, and the park that is laid out there.
public static partial class Metro
{
    public const int CROSS_A = 8, CROSS_B = 14;   // the stations stand above the junctions with these roads, on each side of the loop
    // does a station stand along this side of the block (0 south, 1 east, 2 north, 3 west)? Its stairs, lift, lamps and bicycle racks take up the green strip there
    public static bool Keeps(City.Block b, int side)
    {
        int road = side == 0 ? b.j : side == 1 ? b.i + 1 : side == 2 ? b.j + 1 : b.i, along = side % 2 == 0 ? b.i : b.j; return (road == City.METRO_A || road == City.METRO_B) && (along == CROSS_A || along == CROSS_A - 1 || along == CROSS_B || along == CROSS_B - 1);
    }
    // the four blocks inside the corners of the loop: the curve crosses them 10 m up
    public static bool Corner(int i, int j) => (i == City.METRO_A || i == City.METRO_B - 1) && (j == City.METRO_A || j == City.METRO_B - 1);
    // is there a deck above this place, or within 'pad' metres of one?
    public static bool Under(float x, float z, float pad = 0f)
    {
        float h = (City.Road(City.METRO_B) - City.Road(City.METRO_A)) * 0.5f, ax = Mathf.Abs(x), az = Mathf.Abs(z), k = h - RC; if (ax > k && az > k) return Mathf.Abs(Mathf.Sqrt((ax - k) * (ax - k) + (az - k) * (az - k)) - RC) < HALFW + 0.8f + pad;
        return Mathf.Abs(Mathf.Max(ax, az) - h) < HALFW + pad;
    }
    // where the columns stand that carry the curve across a corner block: metres from the junction at the outside of the corner, along both roads
    public static readonly float[] Across = { 36.5f, 53.5f };   // degrees along the curve
}

public static partial class City
{
    // A park connector under the viaduct: grass that gets by with little light, a red path for bicycles and a grey one for walkers that follow the curve, benches at the columns, a corner to train in, and shade trees where the sky is open.
    static bool Viaduct(Work o)
    {
        var b = o.b; if (!Metro.Corner(b.i, b.j)) return false; b.kind = Kind.Park; var s = Ground(o, 0); float w = s.w * 0.5f, d = s.d; s.Ground(grassM, -w, 0f, w, d);
        // c: the centre of the curve; everything below is given as (degrees along it, metres from the centre)
        float su = b.i == METRO_A ? 1f : -1f, sv = b.j == METRO_A ? 1f : -1f, R = Metro.RC; Vector2 J = new Vector2(Road(b.i == METRO_A ? METRO_A : METRO_B), Road(b.j == METRO_A ? METRO_A : METRO_B)), c = J + new Vector2(su, sv) * R; Rect lot = s.rect;
        Vector2 At(float deg, float r) { float a = deg * Mathf.Deg2Rad; return c - new Vector2(su * Mathf.Sin(a), sv * Mathf.Cos(a)) * r; } bool In(Vector2 p, float pad) => p.x > lot.xMin + pad && p.x < lot.xMax - pad && p.y > lot.yMin + pad && p.y < lot.yMax - pad;
        void Band(GameKit.MB q, Vector2? uv, float r0, float r1, float y, float tile)
        {   // a strip along the curve, clipped to the lot by leaving out what sticks out
            const float STEP = 1.25f; for (float a = 14f; a < 76f; a += STEP)
            {
                Vector2 p = At(a, r0), e = At(a, r1), f = At(a + STEP, r1), g = At(a + STEP, r0); if (!In(p, -7.4f) || !In(e, -7.4f) || !In(f, -7.4f) || !In(g, -7.4f)) continue; if (!In(p, -3.2f) && !In(f, -3.2f)) continue; Vector3 V(Vector2 v) => new Vector3(v.x, KERB + y, v.y); Vector2 T(Vector2 v) => uv ?? v / tile;
                if ((e.x - p.x) * (g.y - p.y) - (e.y - p.y) * (g.x - p.x) > 0f) q.Quad(V(p), V(g), V(f), V(e), Vector3.up, T(p), T(g), T(f), T(e)); else q.Quad(V(p), V(e), V(f), V(g), Vector3.up, T(p), T(e), T(f), T(g));
            }
        }
        var paint = o.c[paintM]; Color red = new Color(0.50f, 0.20f, 0.15f); Band(o.c[walkM], null, R - 1.6f, R + 0.6f, 0.030f, 2.4f); Band(paint, CityArt.Code(red, 0.06f), R + 0.75f, R + 2.75f, 0.030f, 1f); foreach (float r in new[] { R + 0.68f, R + 2.80f }) Band(paint, CityArt.Code(PAINT, 0.1f), r - 0.05f, r + 0.05f, 0.032f, 1f);
        // on open ground: trees, planting; under the deck: ferns in rows, benches
        for (int k = 0; k < 9; k++) { var p = At(28f + k * 4.3f, R - (k % 2 == 0 ? 11.5f : 17f)); if (In(p, 1.8f)) Tree(o, new Vector3(p.x, KERB, p.y), 1.15f + 0.2f * (k % 3)); } for (int k = 0; k < 7; k++) { var p = At(26f + k * 6.2f, R + 12.5f + (k % 2) * 3.4f); if (In(p, 1.8f)) Tree(o, new Vector3(p.x, KERB, p.y), 1.1f + 0.15f * (k % 3)); }
        for (int k = 0; k < 12; k++) { float a = 27f + k * 3.3f, r = k % 2 == 0 ? R - 5.2f : R + 5.6f; var p = At(a, r); if (In(p, 0.8f)) City.Place(o.t, "Plants", new Vector3(p.x, KERB, p.y), k * 67f, 0.75f + 0.1f * (k % 3), 0.02f); }
        foreach (float a in new[] { 41f, 45f, 49f }) { var p = At(a, R - 3.1f); if (In(p, 1f)) Bench(o, new Vector3(p.x, KERB, p.y), Mathf.Atan2(p.x - c.x, p.y - c.y) * Mathf.Rad2Deg); }
        // an exercise corner: chin-up bars, a bench for sit-ups and stepping posts on a rubber floor
        { var p = At(45f, R - 16f); if (In(p, 4.2f)) { Vector3 g = new Vector3(p.x, KERB, p.y); void Bx(Color k, float x0, float y0, float z0, float x1, float y1, float z1, float gl) { var q = o.c.Small(paintM); int n = q.uv.Count; q.Box(g + new Vector3(x0, y0, z0), g + new Vector3(x1, y1, z1), 1f, 1f, true, true); var u = CityArt.Code(k, gl); for (int i = n; i < q.uv.Count; i++) q.uv[i] = u; } void Rod(Color k, Vector3 u, Vector3 v, float r) { var q = o.c.Small(paintM); int n = q.uv.Count; q.Cylinder(g + u, g + v, r, r, 8); var t = CityArt.Code(k, 0.55f); for (int i = n; i < q.uv.Count; i++) q.uv[i] = t; }
                Color mat = new Color(0.36f, 0.16f, 0.13f), bar = new Color(0.16f, 0.38f, 0.60f); Bx(mat, -3.8f, 0.024f, -3.2f, 3.8f, 0.045f, 3.2f, 0.05f); for (int i = 0; i < 4; i++) { float x = -3f + i * 1.3f; Rod(bar, new Vector3(x, 0f, 1.8f), new Vector3(x, 2.5f - i * 0.25f, 1.8f), 0.045f); o.Post(g + new Vector3(x, 0f, 1.8f), 0.06f, 2.3f); if (i < 3) Rod(STEEL, new Vector3(x, 2.4f - i * 0.25f, 1.8f), new Vector3(x + 1.3f, 2.4f - i * 0.25f, 1.8f), 0.02f); }
                Bx(new Color(0.12f, 0.12f, 0.13f), 1.6f, 0.40f, -1.9f, 2.05f, 0.47f, -0.2f, 0.3f); foreach (float z in new[] { -1.7f, -0.4f }) Rod(bar, new Vector3(1.83f, 0f, z), new Vector3(1.83f, 0.40f, z), 0.035f); o.Box(g + new Vector3(1.6f, 0f, -1.9f), g + new Vector3(2.05f, 0.47f, -0.2f), Hard.Scenery); for (int i = 0; i < 5; i++) { Vector3 q = new Vector3(-3f + i * 0.75f, 0f, -1.6f + (i % 2) * 0.5f); Rod(new Color(0.75f, 0.55f, 0.12f), q, q + Vector3.up * (0.25f + 0.08f * i), 0.13f); o.Post(g + q, 0.13f, 0.25f + 0.08f * i); } } }
        return true;
    }
}
