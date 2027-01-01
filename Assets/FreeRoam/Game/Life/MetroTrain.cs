using System.Collections.Generic;
using UnityEngine;

// The cars of the Loop Line: 23 m long, 2.84 m wide, driverless, six to a train and open from end to end. Built once as shared meshes (front, middle and rear car); every train is made of the same ones. In a car's own space y = 0 is the floor, which lies level with the platforms,
// z points the way it travels, and the platforms are always on its left (-x): only the doors on that side move.
public static partial class Metro
{
    public const float PITCH = 23.5f, DOORW = 0.70f, CARL = 11.38f, CARW = 1.42f, BOGIE = 7.85f;   // from car to car; half a doorway; half length and half width of a body; the bogies before and behind its middle
    public const int CARS = 6; const float WAYW = 0.80f, WAYH = 2.05f;   // half the width and the height of the way from car to car
    public static readonly float[] DoorZ = { -8.4f, -2.8f, 2.8f, 8.4f };
    static readonly float[] LedZ = { -4.3f, 4.3f }; const float SKIRT = -0.70f, BELT = 0.85f, TOPW = 1.95f, CANT = 2.15f, CEIL = 2.18f, INW = 1.30f, NOSE = 10.2f, DOORH = 2.02f;   // heights of the lower edge, the windows and the edge of the roof; ceiling; inner half width; where the nose begins; height of the doors

    // one kind of car: nose +1 at the front, -1 at the back, 0 neither
    internal class Kind { public Mesh shell, glass, inside, tubes, leafA, leafB, paneA, paneB, names, lamps, far; public Bounds room; public readonly List<(Vector3 at, float yaw)> seats = new List<(Vector3, float)>(); }
    static readonly Kind[] kinds = new Kind[3]; static Material tailLamp;

    static readonly Color Body = new Color(0.86f, 0.87f, 0.88f), Band = new Color(0.055f, 0.06f, 0.07f), Lining = new Color(0.84f, 0.84f, 0.81f), FloorC = new Color(0.30f, 0.33f, 0.36f), SeatC = new Color(0.12f, 0.42f, 0.38f), SeatR = new Color(0.78f, 0.34f, 0.10f);
    static readonly Vector2[] roofLine = { new Vector2(CARW, CANT), new Vector2(CARW - 0.03f, 2.30f), new Vector2(CARW - 0.13f, 2.46f), new Vector2(CARW - 0.34f, 2.60f), new Vector2(CARW - 0.70f, 2.69f), new Vector2(0f, 2.74f) };
    static float WidthAt(float y) { if (y <= CANT) return CARW; for (int i = 1; i < roofLine.Length; i++) if (y <= roofLine[i].y) return Mathf.Lerp(roofLine[i - 1].x, roofLine[i].x, Mathf.InverseLerp(roofLine[i - 1].y, roofLine[i].y, y)); return 0f; }

    static Kind CarOf(int nose)
    {
        ref var made = ref kinds[nose + 1]; if (made != null && made.shell) return made; var c = made = new Kind(); var k = new Kit(); var n = new Kit(); var g = new GameKit.MB(); var lit = new GameKit.MB(); var txt = new GameKit.MB();
        float z0 = nose < 0 ? -NOSE : -CARL, z1 = nose > 0 ? NOSE : CARL;   // the straight part of the body
        // a panel on the side s, from a to b along the car, seen from outside; and the same from inside
        void Out(Kit q, int s, float a, float b, float y0, float y1, float x = CARW) { if (b - a < 0.005f) return; if (s > 0) q.Face(new Vector3(x, y0, a), new Vector3(x, y1, a), new Vector3(x, y1, b), new Vector3(x, y0, b)); else q.Face(new Vector3(-x, y0, b), new Vector3(-x, y1, b), new Vector3(-x, y1, a), new Vector3(-x, y0, a)); }
        void In(int s, float a, float b, float y0, float y1, float x = INW) { if (b - a < 0.005f) return; if (s < 0) n.Face(new Vector3(-x, y0, a), new Vector3(-x, y1, a), new Vector3(-x, y1, b), new Vector3(-x, y0, b)); else n.Face(new Vector3(x, y0, b), new Vector3(x, y1, b), new Vector3(x, y1, a), new Vector3(x, y0, a)); }
        void Pane(GameKit.MB m, float x, float a, float b, float y0, float y1) { Vector3 A = new Vector3(x, y0, a), B = new Vector3(x, y1, a), C = new Vector3(x, y1, b), D = new Vector3(x, y0, b); Kit.Both(m, A, B, C, D); }
        void Up(Kit q, float x0, float a, float x1, float b, float y) => q.Face(new Vector3(x0, y, a), new Vector3(x0, y, b), new Vector3(x1, y, b), new Vector3(x1, y, a)); void Down(Kit q, float x0, float a, float x1, float b, float y) => q.Face(new Vector3(x0, y, b), new Vector3(x0, y, a), new Vector3(x1, y, a), new Vector3(x1, y, b));

        // ---------- sides ----------
        var cuts = new List<Vector2> { new Vector2(z0, DoorZ[0] - DOORW) }; for (int i = 0; i < 3; i++) cuts.Add(new Vector2(DoorZ[i] + DOORW, DoorZ[i + 1] - DOORW)); cuts.Add(new Vector2(DoorZ[3] + DOORW, z1));
        for (int s = -1; s <= 1; s += 2)
        {
            k.Of(Body, 0.62f); Out(k, s, z0, z1, SKIRT, -0.02f); Out(k, s, z0, z1, DOORH, CANT); k.Of(new Color(0.42f, 0.44f, 0.46f), 0.5f); Out(k, s, z0, z1, -0.02f, 0.02f, CARW + 0.004f);
            for (int i = 0; i < cuts.Count; i++)
            {
                float a = cuts[i].x, b = cuts[i].y, w0 = a + 0.30f, w1 = b - 0.30f; bool window = w1 - w0 > 1f; k.Of(Body, 0.62f); Out(k, s, a, b, 0.02f, BELT); k.Of(LineRed, 0.62f); Out(k, s, a, b, 0.46f, 0.60f, CARW + 0.003f);
                k.Of(Band, 0.85f); if (!window) Out(k, s, a, b, BELT, TOPW); else { Out(k, s, a, w0, BELT, TOPW); Out(k, s, w1, b, BELT, TOPW); int m = Mathf.Max(1, Mathf.RoundToInt((w1 - w0) / 1.8f)); for (int q = 0; q < m; q++) { float p0 = Mathf.Lerp(w0, w1, q / (float)m), p1 = Mathf.Lerp(w0, w1, (q + 1f) / m); if (q > 0) { Out(k, s, p0 - 0.04f, p0 + 0.04f, BELT, TOPW); In(s, p0 - 0.04f, p0 + 0.04f, BELT, TOPW, CARW - 0.03f); } Pane(g, s * (CARW - 0.012f), p0 + (q > 0 ? 0.04f : 0f), p1 - (q < m - 1 ? 0.04f : 0f), BELT, TOPW); } }
                k.Of(Body, 0.62f); Out(k, s, a, b, TOPW, DOORH);
                // the lining: below, beside and above the window, and its deep sill
                float ia = i == 0 ? z0 + (nose < 0 ? 0f : 0.10f) : a, ib = i == cuts.Count - 1 ? z1 - (nose > 0 ? 0f : 0.10f) : b; n.Of(Lining, 0.5f); In(s, ia, ib, 0f, BELT); In(s, ia, ib, TOPW, CEIL); if (!window) In(s, ia, ib, BELT, TOPW); else { In(s, ia, w0, BELT, TOPW); In(s, w1, ib, BELT, TOPW); float xa = s > 0 ? INW : -CARW + 0.02f, xb = s > 0 ? CARW - 0.02f : -INW; Up(n, xa, w0, xb, w1, BELT); Down(n, xa, w0, xb, w1, TOPW); n.Face(new Vector3(xa, BELT, w1), new Vector3(xa, TOPW, w1), new Vector3(xb, TOPW, w1), new Vector3(xb, BELT, w1)); n.Face(new Vector3(xb, BELT, w0), new Vector3(xb, TOPW, w0), new Vector3(xa, TOPW, w0), new Vector3(xa, BELT, w0)); }
                // the ends of the wall at the doorways
                n.Of(new Color(0.60f, 0.62f, 0.63f), 0.5f); if (i > 0) { float xa = s > 0 ? INW : -CARW, xb = s > 0 ? CARW : -INW; n.Face(new Vector3(xb, 0f, a), new Vector3(xb, DOORH, a), new Vector3(xa, DOORH, a), new Vector3(xa, 0f, a)); } if (i < cuts.Count - 1) { float xa = s > 0 ? INW : -CARW, xb = s > 0 ? CARW : -INW; n.Face(new Vector3(xa, 0f, b), new Vector3(xa, DOORH, b), new Vector3(xb, DOORH, b), new Vector3(xb, 0f, b)); }
            }
            foreach (float d in DoorZ) { float xa = s > 0 ? INW : -CARW + 0.02f, xb = s > 0 ? CARW - 0.02f : -INW; n.Of(Lining, 0.5f); In(s, d - DOORW, d + DOORW, DOORH, CEIL); Down(n, xa, d - DOORW, xb, d + DOORW, DOORH); n.Of(new Color(0.88f, 0.70f, 0.12f), 0.3f); Up(n, xa, d - DOORW, xb, d + DOORW, 0.003f); }
            // the roof's flank
            for (int i = 0; i < roofLine.Length - 1; i++) { Vector2 p = roofLine[i], q = roofLine[i + 1]; k.Of(i < 3 ? Body : new Color(0.62f, 0.63f, 0.64f), i < 3 ? 0.62f : 0.2f); if (s > 0) k.Face(new Vector3(p.x, p.y, z0), new Vector3(q.x, q.y, z0), new Vector3(q.x, q.y, z1), new Vector3(p.x, p.y, z1)); else k.Face(new Vector3(-p.x, p.y, z1), new Vector3(-q.x, q.y, z1), new Vector3(-q.x, q.y, z0), new Vector3(-p.x, p.y, z0)); }
        }
        // the doors: on the off side they stay shut and belong to the body
        for (int half = 0; half < 2; half++)
        {
            var kl = new Kit(); var gl = new GameKit.MB(); foreach (float d in DoorZ)
            {
                float a = half == 0 ? d - DOORW : d + 0.004f, b = half == 0 ? d - 0.004f : d + DOORW; void Leaf(Kit q, GameKit.MB m, int s)
                {
                    float xo = CARW - 0.02f, xi = CARW - 0.065f, x0 = s > 0 ? xi : -xo, x1 = s > 0 ? xo : -xi; q.Of(Body, 0.62f).Box(x0, 0.025f, a, x1, 0.80f, b); q.Box(x0, 1.88f, a, x1, DOORH - 0.005f, b); q.Box(x0, 0.80f, a, x1, 1.88f, a + 0.10f, false); q.Box(x0, 0.80f, b - 0.10f, x1, 1.88f, b, false); q.Of(LineRed, 0.62f); Out(q, s, a, b, 0.46f, 0.60f, xo + 0.003f);
                    q.Of(Kit.Rubber, 0.2f); if (half == 0) q.Box(x0 - 0.002f, 0.03f, b - 0.012f, x1 + 0.002f, DOORH - 0.01f, b + 0.003f, false); Pane(m, s * (xi + 0.02f), a + 0.10f, b - 0.10f, 0.80f, 1.88f);
                }
                Leaf(k, g, 1); Leaf(kl, gl, -1);
            }
            var lm = kl.ToMesh("metro leaf"); var pm = Kit.Plain(gl, "metro leaf glass"); if (half == 0) { c.leafA = lm; c.paneA = pm; } else { c.leafB = lm; c.paneB = pm; }
        }

        // ---------- ends ----------
        for (int e = -1; e <= 1; e += 2)
        {
            if (nose == e) { Nose(k, n, g, txt, e); continue; } float z = e * CARL, zi = e * (CARL - 0.10f); k.Of(Body, 0.62f);
            // an open end: one walks from car to car; the frame around the way through
            void Flat(Kit q, float x0, float y0, float x1, float y1, float at, int look) { if (look > 0) q.Face(new Vector3(x1, y0, at), new Vector3(x1, y1, at), new Vector3(x0, y1, at), new Vector3(x0, y0, at)); else q.Face(new Vector3(x0, y0, at), new Vector3(x0, y1, at), new Vector3(x1, y1, at), new Vector3(x1, y0, at)); }
            Flat(k, -CARW, SKIRT, -WAYW, CANT, z, e); Flat(k, WAYW, SKIRT, CARW, CANT, z, e); Flat(k, -WAYW, SKIRT, WAYW, 0f, z, e); Flat(k, -WAYW, WAYH, WAYW, CANT, z, e); for (int i = 0; i < roofLine.Length - 1; i++) { Vector2 p = roofLine[i], q = roofLine[i + 1]; if (e > 0) k.Face(new Vector3(p.x, p.y, z), new Vector3(q.x, q.y, z), new Vector3(-q.x, q.y, z), new Vector3(-p.x, p.y, z)); else k.Face(new Vector3(-p.x, p.y, z), new Vector3(-q.x, q.y, z), new Vector3(q.x, q.y, z), new Vector3(p.x, p.y, z)); }
            n.Of(Lining, 0.5f); Flat(n, -INW, 0f, -WAYW, CEIL, zi, -e); Flat(n, WAYW, 0f, INW, CEIL, zi, -e); Flat(n, -WAYW, WAYH, WAYW, CEIL, zi, -e);
            n.Of(new Color(0.60f, 0.62f, 0.63f), 0.5f); float za = Mathf.Min(z, zi) - 0.012f, zb = Mathf.Max(z, zi) + 0.012f; foreach (int s in new[] { -1, 1 }) n.Box(Mathf.Min(s * WAYW, s * (WAYW + 0.05f)), 0f, za, Mathf.Max(s * WAYW, s * (WAYW + 0.05f)), WAYH + 0.05f, zb, false); n.Box(-WAYW, WAYH, za, WAYW, WAYH + 0.05f, zb); n.Of(FloorC, 0.5f); Up(n, -WAYW, za, WAYW, zb, 0.004f);
            n.Of(Kit.Yellow, 0.4f); foreach (int s in new[] { -1, 1 }) n.Rod(new Vector3(s * (WAYW + 0.10f), 0.75f, zi - e * 0.05f), new Vector3(s * (WAYW + 0.10f), 1.65f, zi - e * 0.05f), 0.016f, 7);
        }

        // ---------- inside ----------
        float f0 = nose < 0 ? -NOSE - 0.9f : -CARL + 0.05f, f1 = nose > 0 ? NOSE + 0.9f : CARL - 0.05f; n.Of(FloorC, 0.5f); Up(n, -INW, f0, INW, f1, 0f); n.Of(new Color(0.40f, 0.43f, 0.45f), 0.35f); Up(n, -0.42f, z0 + 0.4f, 0.42f, z1 - 0.4f, 0.002f); foreach (float d in DoorZ) { Up(n, -INW, d - 0.62f, -0.42f, d + 0.62f, 0.002f); Up(n, 0.42f, d - 0.62f, INW, d + 0.62f, 0.002f); }
        n.Of(new Color(0.90f, 0.90f, 0.88f), 0.25f); Down(n, -INW, f0, INW, f1, CEIL); n.Of(new Color(0.55f, 0.57f, 0.58f), 0.4f); n.Box(-0.16f, CEIL - 0.045f, z0 + 0.3f, 0.16f, CEIL, z1 - 0.3f); foreach (float x in new[] { -0.72f, 0.72f }) for (int i = 0; i < 6; i++) { float a = Mathf.Lerp(z0 + 0.35f, z1 - 0.35f, i / 6f) + 0.06f, b = Mathf.Lerp(z0 + 0.35f, z1 - 0.35f, (i + 1) / 6f) - 0.06f; Kit.Face(lit, new Vector3(x - 0.09f, CEIL - 0.008f, b), new Vector3(x - 0.09f, CEIL - 0.008f, a), new Vector3(x + 0.09f, CEIL - 0.008f, a), new Vector3(x + 0.09f, CEIL - 0.008f, b)); }
        // benches along the windows, a glass screen and a pole at each of their ends, the seats next to the doors in the colour of reserved ones
        for (int i = 0; i < cuts.Count; i++)
        {
            float a = cuts[i].x, b = cuts[i].y; bool end = i == 0 || i == cuts.Count - 1; if (end) { if (i == 0 && nose < 0 || i > 0 && nose > 0) continue; if (i == 0) a += 0.55f; else b -= 0.55f; } float len = b - a - 0.36f; int count = Mathf.FloorToInt(len / 0.47f); if (count < 2) continue; float w = Mathf.Min(0.52f, len / count), from = (a + b) * 0.5f - count * w * 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                if (end && s > 0) continue;   // on the off side at the ends there is room for a wheelchair or a pram
                void B(float xa, float y0, float za, float xb, float y1, float zb, bool under = true) => n.Box(s > 0 ? xa : -xb, y0, za, s > 0 ? xb : -xa, y1, zb, under);
                n.Of(new Color(0.46f, 0.48f, 0.50f), 0.4f); B(0.98f, 0.0f, from + 0.04f, INW, 0.36f, from + count * w - 0.04f, false);
                for (int q = 0; q < count; q++) { float za = from + q * w; n.Of(q == 0 || q == count - 1 ? SeatR : SeatC, 0.35f); B(0.86f, 0.36f, za + 0.012f, INW - 0.02f, 0.44f, za + w - 0.012f); B(1.215f, 0.44f, za + 0.012f, INW - 0.005f, 0.86f, za + w - 0.012f, false); c.seats.Add((new Vector3(s * 1.04f, 0.45f, za + w * 0.5f), s > 0 ? -90f : 90f)); }
                foreach (float ze in new[] { from - 0.03f, from + count * w + 0.03f }) { n.Of(Kit.Steel, 0.75f).Rod(new Vector3(s * 0.84f, 0f, ze), new Vector3(s * 0.84f, CEIL, ze), 0.017f, 7, false); n.Rod(new Vector3(s * 0.84f, 0.80f, ze), new Vector3(s * INW, 0.80f, ze), 0.014f, 6, false); Vector3 A = new Vector3(s * 0.85f, 0.80f, ze), C = new Vector3(s * INW, 1.45f, ze), D = new Vector3(s * 0.85f, 1.45f, ze), E = new Vector3(s * INW, 0.80f, ze); Kit.Both(g, A, D, C, E); }
                // a rail over their heads with straps on it
                n.Of(Kit.Steel, 0.75f).Rod(new Vector3(s * 0.80f, 1.92f, from), new Vector3(s * 0.80f, 1.92f, from + count * w), 0.015f, 6); for (float zz = from + 0.35f; zz < from + count * w - 0.2f; zz += 0.62f) { n.Of(Kit.Dark, 0.3f).Box(s * 0.80f - 0.004f, 1.76f, zz - 0.014f, s * 0.80f + 0.004f, 1.93f, zz + 0.014f, false); n.Of(Kit.White, 0.5f); foreach (var (ya, za, yb, zb) in new[] { (1.76f, zz, 1.65f, zz - 0.06f), (1.65f, zz - 0.06f, 1.65f, zz + 0.06f), (1.65f, zz + 0.06f, 1.76f, zz) }) n.Rod(new Vector3(s * 0.80f, ya, za), new Vector3(s * 0.80f, yb, zb), 0.009f, 4, false); }
            }
        }
        // poles in the middle: opposite the benches, three-armed as in the real ones between the doors
        n.Of(Kit.Steel, 0.75f); foreach (float z in new[] { -5.6f, 0f, 5.6f }) n.Rod(new Vector3(0f, 0f, z), new Vector3(0f, CEIL, z), 0.019f, 8, false);
        // two boards under the ceiling with the next station (written by Metro.Tell)
        foreach (float z in LedZ) n.Of(Kit.Dark, 0.3f).Box(-0.50f, 2.035f, z - 0.03f, 0.50f, CEIL, z + 0.03f);
        // over the doors: the line with its stations
        foreach (float d in DoorZ) for (int s = -1; s <= 1; s += 2) Map(n, txt, d, s);
        // ---------- underneath ----------
        k.Of(Kit.Dark, 0.1f); Down(k, -CARW, z0, CARW, z1, SKIRT); foreach (float b in new[] { -BOGIE, BOGIE }) { k.Box(-1.02f, -0.80f, b - 1.5f, 1.02f, SKIRT + 0.02f, b + 1.5f); k.Of(new Color(0.30f, 0.27f, 0.25f), 0.5f); foreach (float ax in new[] { -1.05f, 1.05f }) for (int s = -1; s <= 1; s += 2) k.Rod(new Vector3(s * 0.80f, -0.46f, b + ax), new Vector3(s * 0.66f, -0.46f, b + ax), 0.415f, 16); k.Of(Kit.Dark, 0.1f); }
        k.Of(new Color(0.56f, 0.57f, 0.58f), 0.2f); foreach (float z in new[] { -5.2f, 5.2f }) { k.Box(-0.75f, 2.70f, z - 1.7f, 0.75f, 2.92f, z + 1.7f, false); k.Of(Kit.Dark, 0.2f).Box(-0.55f, 2.921f, z - 1.2f, 0.55f, 2.93f, z + 1.2f, false); k.Of(new Color(0.56f, 0.57f, 0.58f), 0.2f); }   // the air conditioners

        c.shell = k.ToMesh("metro car"); c.inside = n.ToMesh("metro inside"); c.glass = Kit.Plain(g, "metro glass"); c.tubes = Kit.Plain(lit, "metro lights"); c.names = Kit.Plain(txt, "metro signs");
        if (nose != 0) { var l = new GameKit.MB(); for (int s = -1; s <= 1; s += 2) { Vector3 p = NoseAt(s * 0.70f, 0.30f), q = NoseAt(s * 0.90f, 0.30f); float w = Mathf.Abs(q.x - p.x), z = (p.z + q.z) * 0.5f; Vector3 along = (q - p).normalized; var m = Matrix4x4.TRS(new Vector3((p.x + q.x) * 0.5f, 0.30f, z), Quaternion.LookRotation(Vector3.Cross(s > 0 ? -along : along, Vector3.up)), Vector3.one); if (nose < 0) m = Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f)) * m; l.Box(new Vector3(-0.13f, -0.055f, -0.03f), new Vector3(0.13f, 0.055f, 0.03f), 1f, 1f, true, true, 0f, m); } c.lamps = Kit.Plain(l, "metro lamps"); }
        c.room.SetMinMax(new Vector3(-1.02f, -0.05f, nose < 0 ? -9.75f : -PITCH * 0.5f - 0.5f), new Vector3(1.02f, 0.6f, nose > 0 ? 9.75f : PITCH * 0.5f + 0.5f));
        c.far = Far(nose); return c;
    }

    // ---------- the nose ----------
    // rounded in both directions: at every height the half width of the car, drawn out to a blunt curve that leans back above the windscreen's foot. u: -1..1 across
    static float NoseLength(float y) => y < 0.6f ? Mathf.Lerp(1.10f, 1.25f, Mathf.InverseLerp(SKIRT, 0.1f, y)) : y < 2.0f ? Mathf.Lerp(1.25f, 0.72f, Mathf.Pow((y - 0.6f) / 1.4f, 1.3f)) : Mathf.Lerp(0.72f, 0f, Mathf.Pow((y - 2.0f) / 0.74f, 1.6f));
    static Vector3 NoseAt(float u, float y) => new Vector3(u * WidthAt(y), y, NOSE + NoseLength(y) * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(u), 2.8f)), 1f / 2.2f));
    static void Nose(Kit k, Kit n, GameKit.MB g, GameKit.MB txt, int e)
    {
        float[] us = { -1f, -0.985f, -0.94f, -0.86f, -0.72f, -0.5f, -0.25f, 0f, 0.25f, 0.5f, 0.72f, 0.86f, 0.94f, 0.985f, 1f }, ys = { SKIRT, -0.35f, 0f, 0.46f, 0.60f, 0.86f, 1.10f, 1.40f, 1.70f, 1.96f, CANT, 2.30f, 2.46f, 2.60f, 2.69f, 2.74f }; Vector3 P(float u, float y) { var p = NoseAt(u, y); return e > 0 ? p : new Vector3(-p.x, p.y, -p.z); }
        for (int j = 0; j < ys.Length - 1; j++)
            for (int i = 0; i < us.Length - 1; i++)
            {   // seen from the front the next point across lies to the left
                float ua = us[i], ub = us[i + 1], ya = ys[j], yb = ys[j + 1]; Vector3 a = P(ub, ya), b = P(ub, yb), c = P(ua, yb), d = P(ua, ya); bool pane = ya > 0.8f && yb < 2.0f && Mathf.Max(Mathf.Abs(ua), Mathf.Abs(ub)) < 0.95f;
                if (pane) { Kit.Both(g, a, b, c, d); continue; } bool band = ya > 0.8f && yb < 2.2f; k.Of(ya > 0.45f && yb < 0.61f ? LineRed : band ? Band : ya > 2.5f ? new Color(0.62f, 0.63f, 0.64f) : Body, band ? 0.85f : 0.62f).Face(a, b, c, d); if (ya > 0.5f && yb < 2.5f) n.Of(Band, 0.3f).Face(d, c, b, a);
            }
        // what stands behind the glass: the locked desk of a train that drives itself
        void Bx(Kit q, float x0, float y0, float za, float x1, float y1, float zb, bool under = false) { if (e > 0) q.Box(x0, y0, za, x1, y1, zb, under); else q.Box(-x1, y0, -zb, -x0, y1, -za, under); } n.Of(new Color(0.22f, 0.24f, 0.26f), 0.35f); Bx(n, -INW, 0f, NOSE + 0.02f, INW, 0.80f, NOSE + 0.42f); Bx(n, -1.05f, 0f, NOSE + 0.42f, 1.05f, 0.74f, NOSE + 0.92f); n.Of(Kit.Yellow, 0.4f); { Vector3 a = new Vector3(-1.1f, 0.95f, e * (NOSE + 0.0f)), b = new Vector3(1.1f, 0.95f, e * (NOSE + 0.0f)); n.Rod(a, b, 0.018f, 7); }
        Vector3 at = P(0f, 2.08f); CityArt.Write(txt, "LOOP LINE", CityArt.BLACK, new Vector3(0f, 2.075f, at.z + e * 0.035f), new Vector3(-e, 0f, 0f), new Vector3(0f, 0f, e), 0.11f, 1.1f, 0.95f);
        k.Of(Kit.Dark, 0.3f); { Vector3 q = P(0f, -0.45f); Bx(k, -0.12f, -0.58f, Mathf.Abs(q.z) - 0.05f, 0.12f, -0.36f, Mathf.Abs(q.z) + 0.16f, true); }   // the coupler
    }

    // the line over a door: eight stations on a red ring laid flat, their names under them
    static void Map(Kit n, GameKit.MB txt, float d, int s)
    {
        const float Y = 2.10f; float x = s * (INW - 0.006f), W = 0.66f; Vector3 right = new Vector3(0f, 0f, s < 0 ? 1f : -1f), look = new Vector3(-s, 0f, 0f), mid = new Vector3(x, Y, d); void Strip(Color c, float a, float b, float y0, float y1, float up) { n.Of(c, 0.3f); Vector3 o = mid + look * up; n.Face(o + right * a + Vector3.up * y0, o + right * a + Vector3.up * y1, o + right * b + Vector3.up * y1, o + right * b + Vector3.up * y0); }
        Strip(Kit.White, -W, W, -0.072f, 0.072f, 0f); Strip(LineRed, -W + 0.05f, W - 0.05f, 0.022f, 0.036f, 0.002f); int N = Stations.Count; for (int i = 0; i < N; i++) { int q = s < 0 ? i : N - 1 - i; float u = Mathf.Lerp(-W + 0.10f, W - 0.10f, N > 1 ? i / (N - 1f) : 0.5f); Strip(Kit.Dark, u - 0.014f, u + 0.014f, 0.015f, 0.043f, 0.004f); Strip(Kit.White, u - 0.008f, u + 0.008f, 0.021f, 0.037f, 0.005f); CityArt.Write(txt, Stations[q].name, CityArt.WHITE, mid + look * 0.005f + right * u + Vector3.up * (i % 2 == 0 ? -0.012f : -0.043f), right, look, 0.018f, 0.31f); }
    }

    // from afar: a few boxes in the same colours
    static Mesh Far(int nose)
    {
        var k = new Kit(); float a = nose < 0 ? -NOSE - 0.6f : -CARL, b = nose > 0 ? NOSE + 0.6f : CARL; k.Of(Body, 0.62f).Box(-CARW, SKIRT, a, CARW, BELT, b); k.Of(Band, 0.85f).Box(-CARW + 0.004f, BELT, a, CARW - 0.004f, TOPW, b, false); k.Of(Body, 0.62f).Box(-CARW, TOPW, a, CARW, 2.45f, b); k.Of(new Color(0.62f, 0.63f, 0.64f), 0.2f).Box(-CARW + 0.4f, 2.45f, a, CARW - 0.4f, 2.72f, b, false);
        for (int s = -1; s <= 1; s += 2) { float x = s * (CARW + 0.004f); k.Of(LineRed, 0.62f); if (s > 0) k.Face(new Vector3(x, 0.46f, a), new Vector3(x, 0.60f, a), new Vector3(x, 0.60f, b), new Vector3(x, 0.46f, b)); else k.Face(new Vector3(x, 0.46f, b), new Vector3(x, 0.60f, b), new Vector3(x, 0.60f, a), new Vector3(x, 0.46f, a)); foreach (float d in DoorZ) { k.Of(Body, 0.62f).Box(x - 0.003f, BELT, d - DOORW, x + 0.003f, TOPW, d - DOORW + 0.12f, false); k.Box(x - 0.003f, BELT, d + DOORW - 0.12f, x + 0.003f, TOPW, d + DOORW, false); } }
        return k.ToMesh("metro car afar");
    }

    // ---------- one car standing in the world ----------
    public class Car { public Transform t, leafA, leafB; public GameObject near, far, hull, shut; public int nose; internal Kind kind; public Bounds Room; public MeshRenderer led; public string ledText; public bool isNear = true, solid; }
    static Car NewCar(Transform parent, int nose)
    {
        var kd = CarOf(nose); var c = new Car { nose = nose, kind = kd, Room = kd.room }; c.t = new GameObject("metro car").transform; c.t.SetParent(parent, false); var rb = c.t.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;   // moved by the timetable
        c.near = new GameObject("near"); c.near.transform.SetParent(c.t, false); var T = c.near.transform; if (!tailLamp) { tailLamp = GameKit.Glow(new Color(0.5f, 0.03f, 0.02f), new Color(1f, 0.05f, 0.03f) * 2.2f); tailLamp.name = "metro tail"; }
        GameKit.Render(T, "shell", kd.shell, CityArt.Paint(), true); GameKit.Render(T, "inside", kd.inside, CityArt.Paint(), false); GameKit.Render(T, "lights", kd.tubes, Kit.Light, false); GameKit.Render(T, "signs", kd.names, CityArt.Letters(true), false); GameKit.Render(T, "glass", kd.glass, Clear, false); if (kd.lamps) GameKit.Render(T, "lamps", kd.lamps, nose > 0 ? Kit.Light : tailLamp, false);
        for (int i = 0; i < 2; i++) { var l = new GameObject("doors").transform; l.SetParent(T, false); GameKit.Render(l, "leaf", i == 0 ? kd.leafA : kd.leafB, CityArt.Paint(), false); GameKit.Render(l, "pane", i == 0 ? kd.paneA : kd.paneB, Clear, false); if (i == 0) c.leafA = l; else c.leafB = l; }
        c.far = GameKit.Render(c.t, "far", kd.far, CityArt.Paint(), false); c.far.SetActive(false);
        // what one can bump into: floor, roof, walls between the doors, ends, benches; and the doors while they are shut
        c.hull = new GameObject("hull"); c.hull.transform.SetParent(c.t, false); c.shut = new GameObject("doors shut"); c.shut.transform.SetParent(c.hull.transform, false); void Box(GameObject on, float x0, float y0, float z0, float x1, float y1, float z1) { var b = on.AddComponent<BoxCollider>(); b.center = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f); b.size = new Vector3(x1 - x0, y1 - y0, z1 - z0); }
        float L = CARL, M = PITCH * 0.5f + 0.25f; Box(c.hull, -CARW, -0.40f, nose < 0 ? -L : -M, CARW, 0f, nose > 0 ? L : M); Box(c.hull, -CARW, CEIL, -L, CARW, 2.72f, L); Box(c.hull, INW, 0f, -L, CARW, CEIL, L); if (nose > 0) Box(c.hull, -INW, 0f, NOSE, INW, CEIL, L); if (nose < 0) Box(c.hull, -INW, 0f, -L, INW, CEIL, -NOSE);
        foreach (int e in new[] { -1, 1 }) if (nose != e) foreach (int q in new[] { -1, 1 }) { float xa = Mathf.Min(q * WAYW, q * INW), xb = Mathf.Max(q * WAYW, q * INW), zA = Mathf.Min(e * (L - 0.12f), e * M), zB = Mathf.Max(e * (L - 0.12f), e * M); Box(c.hull, xa, 0f, zA, xb, CEIL, zB); }   // the sides of the way through
        float at = -L; for (int i = 0; i <= DoorZ.Length; i++) { float to = i < DoorZ.Length ? DoorZ[i] - DOORW : L; Box(c.hull, -CARW, 0f, at, -INW, CEIL, to); if (i < DoorZ.Length) { Box(c.shut, -CARW, 0f, to, -INW - 0.02f, CEIL, DoorZ[i] + DOORW); at = DoorZ[i] + DOORW; } }
        for (int s = -1; s <= 1; s += 2) { float a = 0f, b = 0f; bool any = false; void Flush() { if (any) Box(c.hull, s > 0 ? 0.86f : -INW, 0f, a, s > 0 ? INW : -0.86f, 0.86f, b); any = false; } foreach (var (p, _) in kd.seats) { if (p.x * s < 0f) continue; if (any && p.z - b > 0.6f) Flush(); if (!any) { any = true; a = p.z - 0.26f; } b = p.z + 0.26f; } Flush(); }
        c.hull.SetActive(false); return c;
    }

    // ---------- the way from one car into the next ----------
    // Bellows outside, grey pleats inside, a plate to walk on. Drawn straight once; in a bend every copy is bent so that each of its ends stays on its own car
    class Joint { public Transform t; public Mesh m; public Vector3[] now; public float bent = -99f; } static Vector3[] bellows; static Mesh bellowsMesh; const float GAP = PITCH - 2f * CARL;
    static Joint NewJoint(Car front)
    {
        if (!bellowsMesh)
        {   // z: 0 at the front car .. -GAP at the next
            var k = new Kit(); const int N = 9; float Zig(int i) => i % 2 == 0 ? 0f : 0.045f; for (int i = 0; i < N; i++)
            {
                float a = -GAP * i / N, b = -GAP * (i + 1) / N; for (int o = 0; o < 2; o++)
                {
                    float p = o == 0 ? WAYW + Zig(i) : WAYW + 0.22f - Zig(i), q = o == 0 ? WAYW + Zig(i + 1) : WAYW + 0.22f - Zig(i + 1), hp = o == 0 ? WAYH + Zig(i) : WAYH + 0.20f - Zig(i), hq = o == 0 ? WAYH + Zig(i + 1) : WAYH + 0.20f - Zig(i + 1), y = o == 0 ? 0f : -0.20f; k.Of(o == 0 ? new Color(0.50f, 0.52f, 0.54f) : Kit.Rubber, 0.45f);
                    void F(Vector3 A, Vector3 B, Vector3 C, Vector3 D) { if (o == 0) k.Face(A, B, C, D); else k.Face(D, C, B, A); }
                    F(new Vector3(-p, y, a), new Vector3(-q, y, b), new Vector3(-q, hq, b), new Vector3(-p, hp, a)); F(new Vector3(q, y, b), new Vector3(p, y, a), new Vector3(p, hp, a), new Vector3(q, hq, b)); F(new Vector3(-p, hp, a), new Vector3(-q, hq, b), new Vector3(q, hq, b), new Vector3(p, hp, a));
                    if (o == 1) k.Face(new Vector3(-p, y, a), new Vector3(-q, y, b), new Vector3(q, y, b), new Vector3(p, y, a));
                }
            }
            k.Of(new Color(0.46f, 0.48f, 0.50f), 0.55f).Face(new Vector3(-WAYW - 0.05f, 0.002f, -GAP), new Vector3(-WAYW - 0.05f, 0.002f, 0f), new Vector3(WAYW + 0.05f, 0.002f, 0f), new Vector3(WAYW + 0.05f, 0.002f, -GAP)); bellowsMesh = k.ToMesh("metro bellows"); bellows = bellowsMesh.vertices;
        }
        var j = new Joint { m = Object.Instantiate(bellowsMesh), now = new Vector3[bellows.Length] }; j.m.MarkDynamic(); j.m.bounds = new Bounds(new Vector3(0f, 1f, -GAP * 0.5f), new Vector3(5f, 4f, 4f)); j.t = GameKit.Render(front.near.transform, "bellows", j.m, CityArt.Paint(), false).transform; j.t.localPosition = new Vector3(0f, 0f, -CARL); return j;
    }
    static void Bend(Joint j, Transform front, Transform next)
    {
        float a = Mathf.DeltaAngle(front.eulerAngles.y, next.eulerAngles.y); if (Mathf.Abs(a - j.bent) < 0.15f) return; j.bent = a; Vector3 end = j.t.InverseTransformPoint(next.TransformPoint(0f, 0f, CARL)); Quaternion turn = Quaternion.Inverse(front.rotation) * next.rotation;
        for (int i = 0; i < bellows.Length; i++) { Vector3 v = bellows[i]; float t = -v.z / GAP; v.z = 0f; j.now[i] = Vector3.LerpUnclamped(v, end + turn * v, t); } j.m.SetVertices(j.now);
    }
    static Material clear; static Material Clear { get { if (!clear) { clear = GameKit.Transparent(new Color(0.80f, 0.90f, 0.90f, 0.07f), 0.97f); clear.name = "clear glass"; } return clear; } }   // (the trains of the Loop Line have no tint in their windows)
    static void ShowDoors(Car c, float open) { float o = Mathf.SmoothStep(0f, 1f, open), away = -Mathf.SmoothStep(0f, 1f, open * 4f) * 0.042f; c.leafA.localPosition = new Vector3(away, 0f, -o * (DOORW - 0.05f)); c.leafB.localPosition = new Vector3(away, 0f, o * (DOORW - 0.05f)); }
}
