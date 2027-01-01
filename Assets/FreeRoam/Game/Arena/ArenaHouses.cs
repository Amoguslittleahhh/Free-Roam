using System.Collections.Generic;
using UnityEngine;

// The builder's kit for large arenas: houses one can walk into, climb by their stairs and shoot out of, blocks on pillars, things to hide behind strewn over what is left free, and a town on the horizon.
public partial class ArenaMap
{
    // ---------- what is taken ----------
    readonly List<Rect> taken = new List<Rect>(); bool quiet;   // quiet: what is put up now is not drawn on the little map piece by piece
    // a piece of ground (and the one opposite, turned by half a circle) where nothing else may be put
    void Take(float x0, float z0, float x1, float z1) { taken.Add(Rect.MinMaxRect(x0, z0, x1, z1)); taken.Add(Rect.MinMaxRect(-x1, -z1, -x0, -z0)); }
    bool Spare(float x, float z, float r) { foreach (var t in taken) if (x + r > t.xMin && x - r < t.xMax && z + r > t.yMin && z - r < t.yMax) return false; return Mathf.Abs(x) < hx - r && Mathf.Abs(z) < hz - r; }

    // ---------- a house ----------
    public const float STOREY = 3.05f; const float SKIN = 0.24f, RUN = 5.0f, FLIGHT = 1.45f;
    static readonly Color Glass = C(0.10f, 0.13f, 0.16f);
    // s: 1 or -1, the side it stands on (the other one is the same house turned round); cx, cz: its middle; w, d: 9 m by 7 m at least; y0: the ground it stands on; stilts: nothing but pillars on the ground floor.
    // The stairs climb along its back (+z), one flight above the other, out onto the roof. gates: doors besides the usual three, by side (0 front, 1 back, 2 left, 3 right), storey (the one above the last: a gap in the roof's edge) and place along that side
    void House(float s, float cx, float cz, float w, float d, int floors, Color k, Color trim, float y0 = 0f, bool stilts = false, params (int side, int floor, float at)[] gates)
    {
        // the weather and the war have taken the colour out of it; some are bare brick. hurt: how badly this one was hit
        bool bare0 = Coin(0.22f); float hurt = R(0.05f, 0.30f); k = Color.Lerp(k, C(0.66f, 0.63f, 0.58f), 0.38f) * R(0.84f, 0.98f); trim = Color.Lerp(trim, C(0.50f, 0.48f, 0.45f), 0.45f) * 0.9f; Skin outer = bare0 ? Skin.Brick : Skin.Plaster; var gaps = new List<(Vector3 p, bool side, float y)>();
        float X(float l) => s * (cx + l); float Z(float l) => s * (cz + l); void B(Color c, float x0, float a, float z0, float x1, float b, float z1, float g = 0f) => Box(c, X(x0), a, Z(z0), X(x1), b, Z(z1), g); void Skinned(Skin q, System.Action draw) => In(q, draw);
        void P(Color c, float x0, float a, float z0, float x1, float b, float z1, float g = 0f) => Draw(c, new Vector3(Mathf.Min(X(x0), X(x1)), a, Mathf.Min(Z(z0), Z(z1))), new Vector3(Mathf.Max(X(x0), X(x1)), b, Mathf.Max(Z(z0), Z(z1))), g);
        float W = w * 0.5f, D = d * 0.5f, st0 = -W + SKIN + 1.3f, st1 = st0 + RUN, h0 = st0 + 0.75f, h1 = st1 + 0.05f, strip = D - SKIN - FLIGHT; Color inner = Color.Lerp(k, Pale, 0.55f) * 0.92f, floor = Color.Lerp(Kerb, trim, 0.15f); quiet = true;
        if (y0 == 0f) { taken.Add(Rect.MinMaxRect(Mathf.Min(X(-W), X(W)) - 1.6f, Mathf.Min(Z(-D), Z(D)) - 1.6f, Mathf.Max(X(-W), X(W)) + 1.6f, Mathf.Max(Z(-D), Z(D)) + 1.6f)); if (!stilts) { void Out(float x0, float z0, float x1, float z1) => plan2.Add(Rect.MinMaxRect(Mathf.Min(X(x0), X(x1)), Mathf.Min(Z(z0), Z(z1)), Mathf.Max(X(x0), X(x1)), Mathf.Max(Z(z0), Z(z1)))); Out(-W, -D, W, -D + 0.5f); Out(-W, D - 0.5f, W, D); Out(-W, -D, -W + 0.5f, D); Out(W - 0.5f, -D, W, D); } }
        // a piece of wall on one side, from a to b along it
        void Wall1(Color c, int side, float a, float b, float lo, float hi, float proud = 0f, bool solid = true)
        {
            if (b - a < 0.02f) return; float x0, z0, x1, z1; if (side < 2) { x0 = a; x1 = b; z0 = side == 0 ? -D - proud : D - SKIN; z1 = side == 0 ? -D + SKIN : D + proud; } else { z0 = a; z1 = b; x0 = side == 2 ? -W - proud : W - SKIN; x1 = side == 2 ? -W + SKIN : W + proud; } Skinned(solid && c != trim ? outer : Skin.Concrete, () => { if (solid) B(c, x0, lo, z0, x1, hi, z1); else P(c, x0, lo, z0, x1, hi, z1); });
        }
        // where a shell went through: the edge of the hole is torn, bricks hang in it, what fell out lies below
        void Breach(int side, float at, float half, float y, int f)
        {
            for (int i = 0; i < 26; i++) { float t = i / 25f, u, v; if (t < 0.36f) { u = -half; v = Mathf.Lerp(0f, 2.1f, t / 0.36f); } else if (t < 0.64f) { u = Mathf.Lerp(-half, half, (t - 0.36f) / 0.28f); v = 2.15f; } else { u = half; v = Mathf.Lerp(2.1f, 0f, (t - 0.64f) / 0.36f); } float into = R(0f, 0.34f); u -= Mathf.Sign(u) * (Mathf.Abs(u) >= half - 0.01f ? into * 0.6f : 0f); if (v > 2.1f) v -= into * 0.7f; Vector3 c = Along(side, at + u, -SKIN * R(0.2f, 0.8f)) + Vector3.up * (y + v); float yaw = side < 2 ? 0f : 90f; Skinned(Skin.Brick, () => { var m = Matrix4x4.TRS(c, Quaternion.Euler(R(-14f, 14f), yaw + R(-10f, 10f), R(-14f, 14f)), Vector3.one); float l = R(0.10f, 0.24f); Draw(Clay, new Vector3(-l, -R(0.05f, 0.13f), -SKIN * 0.42f), new Vector3(l, R(0.05f, 0.11f), SKIN * 0.42f), 0f, m); }); }
            Vector3 g = Along(side, at + R(-0.3f, 0.3f), 1.1f); if (y0 == 0f) Heap(g.x, g.z, R(2f, 3f), R(1.7f, 2.4f), R(0.35f, 0.7f), false); Vector3 inside = Along(side, at, -1.2f); for (int i = 0; i < 9; i++) { float r = R(0.05f, 0.16f); Skinned(Coin() ? Skin.Brick : Skin.Concrete, () => Lump(Coin() ? Clay : Pale, inside + new Vector3(R(-1f, 1f), y + r * 0.5f, R(-1f, 1f)), new Vector3(r * 1.3f, r * 0.7f, r))); }
        }
        // a point on one side of the house, 'out' metres in front of it
        Vector3 Along(int side, float at, float out1) { float x = side < 2 ? at : side == 2 ? -W - out1 : W + out1, z = side < 2 ? side == 0 ? -D - out1 : D + out1 : at; return new Vector3(X(x), 0f, Z(z)); }
        var holes = new List<(float at, float half, bool door)>(); var blown = new HashSet<float>(); for (int f = 0; f <= floors; f++)
        {
            float y = y0 + f * STOREY; bool roof = f == floors, bare = stilts && f == 0;
            for (int side = 0; side < 4; side++)
            {
                float half = side < 2 ? W : D - SKIN; holes.Clear(); foreach (var g in gates) if (g.side == side && g.floor == f) holes.Add((g.at, roof || g.floor > 0 ? 1.5f : 0.8f, true)); if (f == 0 && !bare) { if (side == 0) { if (w > 17f) { holes.Add((-w * 0.28f, 0.8f, true)); holes.Add((w * 0.28f, 0.8f, true)); } else holes.Add((w * 0.12f, 0.8f, true)); } else if (side > 1) holes.Add((-d * 0.18f, 0.75f, true)); }
                if (roof)
                {   // the edge of the roof, chest high for who kneels
                    holes.Sort((a, b) => a.at.CompareTo(b.at)); float q = -half; void Edge(float u0, float u1) { for (float p = u0; p < u1 - 0.02f;) { float e = Mathf.Min(u1, p + R(1.1f, 2.6f)); if (u1 - e < 0.5f) e = u1; bool hit = Coin(hurt * 0.7f); float top = hit ? R(0.25f, 0.6f) : 0.92f; Wall1(k * 0.96f, side, p, e, y, y + top); if (!hit) Wall1(trim, side, p, e, y + 0.92f, y + 0.99f, 0.05f, false); else { float m = (p + e) * 0.5f; Vector3 c = Along(side, m, 0f); for (int b = 0; b < 4; b++) Skinned(Skin.Concrete, () => Lump(Pale * R(0.7f, 1f), c + new Vector3(R(-0.5f, 0.5f), y + R(0.02f, top), R(-0.5f, 0.5f)), Vector3.one * R(0.05f, 0.13f))); } p = e; } } foreach (var h in holes) { Edge(q, h.at - h.half); q = h.at + h.half; } Edge(q, half); continue;
                }
                if (bare) { int n = Mathf.Max(1, Mathf.RoundToInt(half * 2f / 4.6f)); if (side < 2) for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(-W + 0.35f, W - 0.35f, i / (float)n), z = side == 0 ? -D + 0.45f : D - 0.35f; if (side == 1 && x < st1 + 0.9f) continue; Skinned(Skin.Concrete, () => B(i % 3 == 0 ? trim : Pale, x - 0.28f, y, z - 0.35f, x + 0.28f, y + STOREY - 0.2f, z + 0.35f)); } if (side == 1) Wall1(k, 1, -W, st1 + 0.5f, y, y + STOREY - 0.2f); Wall1(trim, side, -half, half, y + STOREY - 0.55f, y + STOREY - 0.2f, 0f, false); continue; }
                int bays = Mathf.Max(1, Mathf.FloorToInt((half * 2f - 0.8f) / 3f)); for (int i = 0; i < bays; i++) { float at = (i + 0.5f - bays * 0.5f) * 3f; if (holes.Exists(h => Mathf.Abs(h.at - at) < h.half + 1.1f)) continue; bool shell = side != 1 && Coin(hurt * 0.55f); holes.Add((at, shell ? R(1.0f, 1.3f) : 0.72f, shell)); if (shell) blown.Add(side * 1000f + f * 100f + at); } holes.Sort((a, b) => a.at.CompareTo(b.at));
                // one lintel over everything, sills between the doors, piers between the openings
                Wall1(k, side, -half, half, y + 2.15f, y + STOREY - 0.2f); float c0 = -half, sill = -half; foreach (var h in holes)
                {
                    Wall1(k, side, c0, h.at - h.half, y + 0.95f, y + 2.15f); c0 = h.at + h.half; if (h.door) { Wall1(f == 0 ? k * 0.9f : k, side, sill, h.at - h.half, y, y + 0.95f); sill = c0; if (blown.Contains(side * 1000f + f * 100f + h.at)) { Breach(side, h.at, h.half, y, f); continue; } foreach (float e in new[] { -1f, 1f }) Wall1(trim, side, h.at + e * h.half - 0.05f, h.at + e * h.half + 0.05f, y, y + 2.2f, 0.05f, false); Wall1(trim, side, h.at - h.half - 0.05f, h.at + h.half + 0.05f, y + 2.13f, y + 2.24f, 0.07f, false); }
                    else { Wall1(trim, side, h.at - h.half - 0.08f, h.at + h.half + 0.08f, y + 0.90f, y + 0.97f, 0.09f, false); Wall1(trim, side, h.at - h.half - 0.05f, h.at + h.half + 0.05f, y + 2.14f, y + 2.20f, 0.05f, false); }
                }
                Wall1(k, side, c0, half, y + 0.95f, y + 2.15f); Wall1(f == 0 ? k * 0.9f : k, side, sill, half, y, y + 0.95f);
            }
            if (roof) break; float up = y + STOREY;
            // the ceiling, which is the next floor, open above the stairs
            B(floor, -W, up - 0.2f, -D, W, up, strip); B(floor, -W, up - 0.2f, strip, h0, up, D); B(floor, h1, up - 0.2f, strip, W, up, D); foreach (float e in new[] { -1f, 1f }) { P(trim, -W - 0.06f, up - 0.22f, e > 0f ? D : -D - 0.06f, W + 0.06f, up + 0.02f, e > 0f ? D + 0.06f : -D); P(trim, e > 0f ? W : -W - 0.06f, up - 0.22f, -D, e > 0f ? W + 0.06f : -W, up + 0.02f, D); }
            // a flight of stairs: a slope to walk on, steps to look at
            float zc = strip + FLIGHT * 0.5f; Vector3 a0 = new Vector3(X(st0), y, Z(zc)), b0 = new Vector3(X(st1), up, Z(zc)), dir = b0 - a0; Quaternion tilt = Quaternion.LookRotation(dir.normalized); Hard(new Vector3(-FLIGHT * 0.5f, -0.2f, -dir.magnitude * 0.5f - 0.08f), new Vector3(FLIGHT * 0.5f, 0f, dir.magnitude * 0.5f + 0.08f), tilt, (a0 + b0) * 0.5f);
            const int N = 17; for (int i = 0; i < N; i++) { float x0 = st0 + RUN * i / N, top = y + STOREY * (i + 0.72f) / N; P(floor * 1.06f, x0, top - 0.26f, strip + 0.02f, x0 + RUN / N + 0.02f, top, D - SKIN); }
            // rails round the opening
            void Bar(float x0, float z0, float x1, float z1) { Rail(X(x0), Z(z0), X(x1), Z(z1), up); var lo = new Vector3(Mathf.Min(X(x0), X(x1)) - 0.03f, up, Mathf.Min(Z(z0), Z(z1)) - 0.03f); var hi = new Vector3(Mathf.Max(X(x0), X(x1)) + 0.03f, up + 1.02f, Mathf.Max(Z(z0), Z(z1)) + 0.03f); Hard(lo, hi); }
            Bar(h0, strip - 0.02f, h1 - 0.1f, strip - 0.02f); if (f == floors - 1) Bar(h0 - 0.03f, strip, h0 - 0.03f, D - SKIN);
            if (bare) continue;
            // rooms: a wall or two across, which end before the passage along the stairs; something in them to get behind
            float room = -W + 8.3f; if (w > 11.5f) Skinned(Skin.Plaster, () => { B(inner, room, y, -D + SKIN, room + 0.14f, up - 0.2f, strip - 1.5f); if (w > 19f) { float r2 = Mathf.Lerp(room, W, 0.52f); B(inner, r2, y, -D + SKIN + 1.5f, r2 + 0.14f, up - 0.2f, strip - 1.5f); } });
            Furnish(-W + SKIN, room, -D + SKIN, strip - 1.5f, y); if (w > 11.5f) Furnish(room + 0.14f, W - SKIN, -D + SKIN, strip - 1.5f, y); void Furnish(float xa, float xb, float za, float zb, float fl)
            {   // what people left behind: along the walls, and something in the middle to get behind
                float yaw0 = s > 0f ? 0f : 180f; void Put(string key, float x, float z, float yaw, float sx, float sz, float h, float scale = 1f) { Thing(key, X(x), fl, Z(z), yaw0 + yaw + R(-6f, 6f), scale); if (h > 0f) Hard(new Vector3(Mathf.Min(X(x - sx), X(x + sx)), fl, Mathf.Min(Z(z - sz), Z(z + sz))), new Vector3(Mathf.Max(X(x - sx), X(x + sx)), fl + h, Mathf.Max(Z(z - sz), Z(z + sz)))); }
                float xm = (xa + xb) * 0.5f, zm = (za + zb) * 0.5f; if (xb - xa < 2.6f || zb - za < 2.2f) return; switch (rnd.Next(7)) { case 0: Put("dining_table", xm, zm, 0f, 1.05f, 0.62f, 0.86f); Put("WoodenChair_01", xm + 1.5f, zm + 0.2f, 70f, 0.2f, 0.2f, 0f, 0.45f); break; case 1: Put("sofa_02", xm, zm, 0f, 0.85f, 0.36f, 0.68f); break; case 2: Put("drawer_cabinet", xb - 0.34f, zm, -90f, 0.22f, 0.52f, 1.8f); Put("WoodenTable_03", xm - 0.3f, zm + 0.5f, 15f, 0.6f, 0.26f, 0.8f); break; case 3: Put("old_bed_frame", xm, zm, 90f, 0.95f, 0.42f, 0.5f); break; case 4: Crate(X(xm), Z(zm), R(0.85f, 1.05f), fl); break; case 5: Put("wooden_bookshelf_worn", xb - 0.36f, zm, -90f, 0.26f, 0.64f, 2f); Put("trashbag", xm, zm + 0.6f, 40f, 0.2f, 0.2f, 0f); break; default: Put("steel_frame_shelves_03", xb - 0.44f, zm, 90f, 0.34f, 1.1f, 2.2f); break; }
                for (int q = 0; q < 7; q++) { float r = R(0.03f, 0.10f); Skinned(Coin() ? Skin.Brick : Skin.Concrete, () => Lump(Coin() ? Clay : Pale * 0.9f, new Vector3(X(R(xa + 0.3f, xb - 0.3f)), fl + r * 0.4f, Z(R(za + 0.3f, zb - 0.3f))), new Vector3(r * 1.3f, r * 0.6f, r))); } if (Coin(0.3f)) Thing("cardboard_box_01", X(R(xa + 0.5f, xb - 0.5f)), fl, Z(R(za + 0.5f, zb - 0.5f)), R(0f, 360f));
            }
        }
        // on the roof: the plant, a tank
        float ry = y0 + floors * STOREY; if (w > 10f) { float x = W - 2.2f, z = -D + 2.4f; foreach (float e in new[] { -0.5f, 0.5f }) Thing(Coin() ? "aircon_unit_rusted" : "aircon_unit", X(x + e), ry, Z(z), s > 0f ? 0f : 180f, 1.25f); Hard(new Vector3(Mathf.Min(X(x - 1f), X(x + 1f)), ry, Z(z) - 0.25f), new Vector3(Mathf.Max(X(x - 1f), X(x + 1f)), ry + 1.15f, Z(z) + 0.25f)); if (w > 15f) { Rod(Pale, new Vector3(X(0.5f), ry, Z(-D + 2.6f)), new Vector3(X(0.5f), ry + 1.9f, Z(-D + 2.6f)), 0.95f, 0.2f, 16); Hard(new Vector3(X(0.5f) - 0.8f, ry, Z(-D + 2.6f) - 0.8f), new Vector3(X(0.5f) + 0.8f, ry + 1.9f, Z(-D + 2.6f) + 0.8f)); } }
        quiet = false;
    }
    // the same house on both sides, from a list: middle, size, storeys
    void Houses(Color[] walls, Color trim, params (float x, float z, float w, float d, int f)[] l) { for (int i = 0; i < l.Length; i++) { var q = l[i]; Color k = walls[i % walls.Length]; int seed = rnd.Next(); Both(s => { rnd = new System.Random(seed); House(s, q.x, q.z, q.w, q.d, q.f, k, trim); }); } }

    // ---------- what lies about ----------
    // n things on free ground, mirrored; kinds: c crates, b barrier, s sandbags, d drums, w low wall, W high wall, k container, K two of them, o an open one, e bank of earth, t truck, r rock, p flower bed, f fork lift, h hedge
    void Strew(int n, string kinds, Color wall, float apart = 3.4f, float z0 = 1.5f)
    {
        for (int i = 0, tries = 0; i < n && tries < n * 14; tries++)
        {
            char c = kinds[rnd.Next(kinds.Length)]; float r = c is 'k' or 'K' or 'o' ? 4.4f : c is 'e' ? 6.5f : c is 't' ? 5.6f : c is 'p' ? 3.4f : apart, x = R(-hx + 3f, hx - 3f), z = R(z0 + r, hz - 3f); if (!Spare(x, z, r)) continue; i++; Take(x - r, z - r, x + r, z + r); bool along = Coin(); int seed = rnd.Next(); Color tin = tins[rnd.Next(tins.Length)];
            Both(s =>
            {
                rnd = new System.Random(seed); float X = s * x, Z = s * z; switch (c)
                {
                    case 'c': Crate(X, Z, 1.35f); Crate(X + s * 1.4f, Z + s * 0.1f, 1.2f); if (Coin()) Crate(X, Z, 1f, 1.35f); break;
                    case 'b': Barrier(X, Z, along); if (Coin()) { if (along) Barrier(X + s * 2.75f, Z, true); else Barrier(X, Z + s * 2.75f, false); } break;
                    case 's': Bags(X, Z, along, 3f); break;
                    case 'd': Drum(X, Z, tin); Drum(X + s * 0.65f, Z + s * 0.3f, Coin() ? tin : Steel); Drum(X + s * 0.2f, Z - s * 0.6f, tin); break;
                    case 'w': if (along) WallTo(wall, X - 2f, Z, X + 2f, Z, 1.25f, 0.3f); else WallTo(wall, X, Z - 2f, X, Z + 2f, 1.25f, 0.3f); break;
                    case 'W': if (along) WallTo(wall, X - 2.4f, Z, X + 2.4f, Z, 2.7f, 0.34f); else WallTo(wall, X, Z - 2.4f, X, Z + 2.4f, 2.7f, 0.34f); break;
                    case 'k': Container(X, Z, along, tin); break; case 'K': Container(X, Z, along, tin); Container(X, Z, along, tins[rnd.Next(tins.Length)], 2.6f); break; case 'o': Container(X, Z, along, tin, 0f, true); break;
                    case 'e': Bank(this, wall, X, Z, R(9f, 12f), R(1.3f, 1.8f)); break; case 't': Truck(this, X, Z, Coin() ? s : -s, Coin() ? Yellow : Orange); break; case 'r': Rock(this, wall, X, Z, R(1.2f, 2.8f), R(1.1f, 2.8f)); break;
                    case 'p': BareTree(X, Z, 0f, R(0.9f, 1.3f)); Bushes(X, Z, 3, 1.6f); break; case 'P': Box(Kerb, X - 2.4f, 0f, Z - 1f, X + 2.4f, 0.55f, Z + 1f); Draw(Green, new Vector3(X - 2.25f, 0.55f, Z - 0.85f), new Vector3(X + 2.25f, 1.05f, Z + 0.85f)); Rod(Wood * 0.7f, new Vector3(X, 0.5f, Z), new Vector3(X, 3.4f, Z), 0.13f, 0f, 8); for (int q = 0; q < 5; q++) { float g = R(0.8f, 1.5f); Draw(Green * R(0.8f, 1.15f), new Vector3(X + R(-0.9f, 0.5f) - g * 0.5f, 3f + q * 0.35f, Z + R(-0.9f, 0.5f) - g * 0.5f), new Vector3(X + R(-0.3f, 0.9f) + g * 0.5f, 3.9f + q * 0.35f, Z + R(-0.3f, 0.9f) + g * 0.5f)); } Hard(new Vector3(X - 0.14f, 0.5f, Z - 0.14f), new Vector3(X + 0.14f, 3.4f, Z + 0.14f)); break;
                    case 'f': Lift(this, X, Z, s); break; default: Heap(X, Z, R(3f, 4.6f), R(2.4f, 3.6f), R(0.9f, 1.4f)); break;
                }
            });
        }
    }
    // small things between the large ones: craters, stones, tyres, refuse, weeds, a burnt-out car here and there
    void Litter()
    {
        War(0, hx > 60f ? 3 : 2); float area = hx * hz / 1000f; for (int i = 0; i < area * 1.6f; i++) { float x = R(-hx + 3f, hx - 3f), z = R(-hz + 8f, hz - 8f), r = R(0.9f, 2.4f); if (Spare(x, z, r * 0.9f)) Crater(x, z, r); } string[] bits = { "old_tyre", "trashbag", "cardboard_box_01", "plastic_crate_01", "trash_can", "small_lpg_tank", "hand_truck", "utility_box_02" };
        for (int i = 0; i < area * 9f; i++) { float x = R(-hx + 2f, hx - 2f), z = R(-hz + 2f, hz - 2f); if (!Spare(x, z, 0.5f)) continue; int c = rnd.Next(10); if (c < 5) Bushes(x, z, 1, 0.3f); else if (c < 7) { for (int q = 0; q < 6; q++) { float r = R(0.04f, 0.15f); bool b = Coin(); In(b ? Skin.Brick : Skin.Concrete, () => Lump(b ? Clay : Pale * 0.85f, new Vector3(x + R(-0.9f, 0.9f), r * 0.35f, z + R(-0.9f, 0.9f)), new Vector3(r * 1.3f, r * 0.7f, r))); } } else { string k = bits[rnd.Next(bits.Length)]; if (k == "old_tyre") Thing(k, new Vector3(x, 0.09f, z), Quaternion.Euler(90f, R(0f, 360f), 0f)); else Thing(k, x, 0f, z, R(0f, 360f)); } }
    }
    // a town beyond the walls, only to look at
    void Skyline(float from, float to, float low = 8f, float high = 42f, float foot = 0f)
    {
        In(Skin.Earth, () => Draw(C(0.50f, 0.45f, 0.37f), new Vector3(-hx - to - 260f, foot - 0.4f, -hz - to - 260f), new Vector3(hx + to + 260f, foot - 0.06f, hz + to + 260f), 0f, null, false)); int n = 30; for (int i = 0; i < n; i++)
        {
            float an = (i + R(0f, 0.6f)) / n * Mathf.PI * 2f, r = R(from, to), h = R(low, high), w = R(8f, 15f); var at = new Vector3(Mathf.Cos(an) * (r + hx), 0f, Mathf.Sin(an) * (r + hz)); Color k = C(0.56f, 0.53f, 0.49f) * R(0.72f, 1.05f); bool brick = Coin(0.3f); In(brick ? Skin.Brick : Skin.Plaster, () =>
            {   // walls with real openings, each a dark hole; towards one corner it has come down in steps
                for (int q = 0; q < 4; q++) { float a = (q % 2 - 0.5f) * w, b = (q / 2 - 0.5f) * w, top = Mathf.Max(6f, h * (q == 0 ? 1f : R(0.45f, 1f))); Draw(k, at + new Vector3(a - w * 0.5f, foot, b - w * 0.5f), at + new Vector3(a + w * 0.5f, top, b + w * 0.5f)); for (int e = 0; e < 3; e++) Lump(k, at + new Vector3(a + R(-0.5f, 0.5f) * w, top, b + R(-0.5f, 0.5f) * w), new Vector3(R(0.6f, 2.2f), R(0.4f, 1.6f), R(0.6f, 2.2f))); for (float y = foot + 2f; y < top - 2.4f; y += 3.3f) for (float o = -w * 0.5f + 1.2f; o < w * 0.5f - 1.4f; o += 2.9f) { if (Coin(0.12f)) continue; In(Skin.Concrete, () => { Color hole = C(0.055f, 0.052f, 0.05f); if (Mathf.Abs(at.x) > Mathf.Abs(at.z) * hx / hz) { float fx = a + (at.x > 0f ? -w * 0.5f - 0.05f : w * 0.5f - 0.05f); float e1 = at.x > 0f ? fx - 0.02f : fx + 0.12f; Vector3 a0 = at + new Vector3(e1, y, b + o), up1 = Vector3.up * 1.5f, al = Vector3.forward * 1.35f; if (at.x > 0f) Face(hole, a0 + al, a0 + al + up1, a0 + up1, a0); else Face(hole, a0, a0 + up1, a0 + al + up1, a0 + al); } else { float fz = b + (at.z > 0f ? -w * 0.5f - 0.05f : w * 0.5f - 0.05f); float e1 = at.z > 0f ? fz - 0.02f : fz + 0.12f; Vector3 a0 = at + new Vector3(a + o, y, e1), up1 = Vector3.up * 1.5f, al = Vector3.right * 1.35f; if (at.z > 0f) Face(hole, a0, a0 + up1, a0 + al + up1, a0 + al); else Face(hole, a0 + al, a0 + al + up1, a0 + up1, a0); } }); } }
            });
        } War(5, 0);
    }
}
