using System.Collections.Generic;
using UnityEngine;

// The traffic signals: every junction has a clock of its own and reacts to who is coming, as Singapore's do. Cars (and buses, and the player's) announce themselves on their way,
// people at the kerb press the button. A side nobody uses gets no green; with nobody about at all everything rests on red and the first to come gets green before he has to brake.
// (One fixed plan for the whole city, 24 s each way, gave 17-19 km/h with a car stopping at every second junction, whatever the offsets: with 54 m between junctions no offset suits both directions.
// This one gives 24-28 km/h and no wait over 20-30 s: _work/traffic/sim.py.)
public static class Signals
{
    public const float AMBER = 3f, ALLRED = 1.5f, LEAST = 4f, MOST = 18f, WALK = 12f, STEPOFF = 3.5f;   // LEAST: shortest green; MOST: longest while somebody waits; WALK: shortest green beside a crossing with people on it (12 + 3 + 1.5 s: enough for 17 m at 1.3 m/s after stepping off in the first 3.5 s)
    struct Junction { public byte axis; public City.Sig mode; public bool walk, callX, callZ; public float t, etaX, etaZ, tillX, tillZ; }   // axis: 0 = traffic along x has (or had) the green; mode Red: nobody has. call: somebody wants to cross the road that runs along x or z. eta: seconds until the next car is at its stop line, believed until "till"
    const int M = City.N + 1; static Junction[] all; static float clock; static bool dirty; static Vector3 shownAt;
    static Mesh lit; static MeshRenderer litR; static readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); static readonly List<Vector2> uv = new List<Vector2>(); static int quads;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { all = null; clock = 0f; dirty = true; lit = null; litR = null; v.Clear(); n.Clear(); uv.Clear(); quads = 0; shownAt = Vector3.zero; }

    static Junction[] All
    {
        get
        {
            if (all != null) return all; all = new Junction[M * M];
            for (int i = 0; i < all.Length; i++) { all[i].axis = (byte)((i / M + i % M) & 1); all[i].mode = City.Sig.Red; all[i].t = (i * 7 % 13) * 0.5f; }
            return all;
        }
    }
    static int At(Vector3 p) => City.NearestRoad(p.x) * M + City.NearestRoad(p.z);

    // ---------- what the others ask ----------
    public static City.Sig State(int axis, Vector3 junction) { ref var j = ref All[At(junction)]; return j.axis == axis ? j.mode : City.Sig.Red; }
    // how long this side has had its green (-1: it has none)
    public static float GreenFor(int axis, Vector3 junction) { ref var j = ref All[At(junction)]; return j.axis == axis && j.mode == City.Sig.Green ? j.t : -1f; }
    // seconds until this side's light can change (a guess: it depends on who comes)
    public static float TimeLeft(int axis, Vector3 junction)
    {
        ref var j = ref All[At(junction)]; float least = j.walk ? WALK : LEAST;
        if (j.axis == axis && j.mode == City.Sig.Green) return Mathf.Max(0f, least - j.t); if (j.axis == axis && j.mode == City.Sig.Amber) return AMBER - j.t;
        return j.mode == City.Sig.Green ? Mathf.Max(0f, least - j.t) + AMBER + ALLRED : j.mode == City.Sig.Amber ? AMBER - j.t + ALLRED : Mathf.Max(0f, ALLRED - j.t);
    }
    // a vehicle will be at its stop line in 'eta' seconds
    public static void Coming(int axis, Vector3 junction, float eta)
    {
        ref var j = ref All[At(junction)]; float till = Time.time + 0.5f;
        if (axis == 0) { if (Time.time > j.tillX || eta < j.etaX) j.etaX = eta; j.tillX = till; } else { if (Time.time > j.tillZ || eta < j.etaZ) j.etaZ = eta; j.tillZ = till; }
    }
    // may somebody at p step off to cross the road that runs along 'roadAxis'? Asking presses the button.
    public static bool Cross(int roadAxis, Vector3 p)
    {
        ref var j = ref All[At(p)]; if (j.axis != roadAxis && j.mode == City.Sig.Green && j.walk && j.t < STEPOFF) return true;
        if (roadAxis == 0) j.callX = true; else j.callZ = true; return false;
    }

    // ---------- the clocks ----------
    // called every frame by City.UpdateSignals
    public static void Tick()
    {
        if (City.Blocks == null) return; clock += Time.deltaTime;
        if (clock >= 0.2f)
        {
            float dt = clock, now = Time.time; clock = 0f; var a = All; var p = Player.I;
            if (p && p.car && p.car.PlayerDriving) Announce(p.car);
            for (int i = 0; i < a.Length; i++)
            {
                ref var j = ref a[i]; j.t += dt; float ex = now < j.tillX ? j.etaX : 99f, ez = now < j.tillZ ? j.etaZ : 99f; if (now >= j.tillX) j.etaX = 99f; if (now >= j.tillZ) j.etaZ = 99f; bool x = j.axis == 0; float mine = x ? ex : ez, other = x ? ez : ex;
                if (j.mode == City.Sig.Green)
                {
                    bool overMine = x ? j.callX : j.callZ, overOther = x ? j.callZ : j.callX, need = overMine || other < 8f; if (j.t < (j.walk ? WALK : LEAST)) continue;   // overMine: somebody wants to cross the road that has the green
                    if (need ? mine >= 2.6f || j.t > MOST : mine > 8f && j.t > 6f) { j.mode = City.Sig.Amber; j.t = 0f; dirty = true; }
                    else if (overOther && !need) { j.walk = true; j.t = 0f; if (x) j.callZ = false; else j.callX = false; dirty = true; }   // nobody minds: the green man shows again
                }
                else if (j.mode == City.Sig.Amber) { if (j.t >= AMBER) { j.mode = City.Sig.Red; j.t = 0f; dirty = true; } }
                else if (j.t >= ALLRED)
                {   // the side that has waited comes first; a call to cross a road needs that road's cars held, so it is the other side's green
                    bool forX = j.callZ || ex < 9f, forZ = j.callX || ez < 9f; if (!forX && !forZ) continue; bool toX = x ? !forZ : forX;
                    j.axis = (byte)(toX ? 0 : 1); j.mode = City.Sig.Green; j.t = 0f; j.walk = toX ? j.callZ : j.callX; if (toX) j.callZ = false; else j.callX = false; dirty = true;
                }
                if (j.walk && j.mode == City.Sig.Green && j.t >= STEPOFF && j.t - dt < STEPOFF) dirty = true;
            }
        }
        Show();
    }
    // the player does not talk to the signals: a loop in the road notices him
    static void Announce(Vehicle c)
    {
        Vector3 p = c.transform.position, f = c.transform.forward; if (p.y > 3f || !City.OnRoad(p.x, p.z)) return; int axis = Mathf.Abs(f.x) > Mathf.Abs(f.z) ? 0 : 1; float s = axis == 0 ? Mathf.Sign(f.x) : Mathf.Sign(f.z), a = axis == 0 ? p.x : p.z, sp = Mathf.Max(6f, c.rb.linearVelocity.magnitude);
        float next = City.Road(Mathf.Clamp(s > 0f ? Mathf.CeilToInt((a + 10f + City.HALF) / City.P) : Mathf.FloorToInt((a - 10f + City.HALF) / City.P), 0, City.N)), d = (next - a) * s - c.S.L * 0.5f - Driver.STOP; Vector3 J = axis == 0 ? new Vector3(next, 0f, City.Road(City.NearestRoad(p.z))) : new Vector3(City.Road(City.NearestRoad(p.x)), 0f, next);
        if (d > -4f) Coming(axis, J, Mathf.Max(0f, d) / sp); if (sp > 7f) Coming(axis, J + (axis == 0 ? Vector3.right : Vector3.forward) * s * City.P, (d + City.P) / sp);
    }

    // ---------- the lamps ----------
    // The city's lamps are dark lenses; those that are lit near the player are one small mesh in front of them, made again when a light changes (one draw for all of them).
    static void Quad(Vector3 pole, float y, Vector3 face, float z, float s, int colour)
    {
        Vector3 right = Vector3.Cross(Vector3.up, face), c = pole + Vector3.up * y + face * z, a = right * s, b = Vector3.up * s; v.Add(c + a - b); v.Add(c + a + b); v.Add(c - a + b); v.Add(c - a - b); for (int i = 0; i < 4; i++) { n.Add(face); uv.Add(new Vector2((colour + 0.5f) / 4f, 0.5f)); }
    }
    static void Show()
    {
        var cam = GameKit.Cam; if (!cam) return; Vector3 eye = cam.transform.position; if (!dirty && (eye - shownAt).sqrMagnitude < 18f * 18f) return; dirty = false; shownAt = eye;
        if (!lit)
        {
            var tx = new Texture2D(4, 1, TextureFormat.RGBA32, false, true) { name = "signal lights", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tx.SetPixels(new[] { new Color(1f, 0.008f, 0.004f), new Color(1f, 0.30f, 0.004f), new Color(0.002f, 0.36f, 0.10f), new Color(0.002f, 0.36f, 0.06f) }); tx.Apply(false);   // pure and not too bright: the film curve turns a glaring red into white
            lit = new Mesh { name = "signals lit" }; lit.MarkDynamic(); var m = GameKit.Glow(Color.black, Color.white * 2.4f, null, tx); m.name = "signals lit"; var g = GameKit.Render(Game.Root, "signals lit", lit, m, false); litR = g.GetComponent<MeshRenderer>(); litR.receiveShadows = false; quads = 0;
        }
        v.Clear(); n.Clear(); uv.Clear(); const float FAR = 250f, NEAR = 85f; int i0 = City.NearestRoad(eye.x - FAR), i1 = City.NearestRoad(eye.x + FAR), k0 = City.NearestRoad(eye.z - FAR), k1 = City.NearestRoad(eye.z + FAR);
        for (int i = i0; i <= i1; i++)
            for (int k = k0; k <= k1; k++)
            {
                float jx = City.Road(i), jz = City.Road(k), d2 = (jx - eye.x) * (jx - eye.x) + (jz - eye.z) * (jz - eye.z); if (d2 > FAR * FAR) continue; ref var j = ref All[i * M + k];
                int cx = j.axis == 0 ? (int)j.mode : 2, cz = j.axis == 1 ? (int)j.mode : 2; bool men = d2 < NEAR * NEAR, manX = Crossing(ref j, 0), manZ = Crossing(ref j, 1);   // Sig: 0 green, 1 amber, 2 red
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {   // the pole on the block's corner that lies on the (sx, sz) side of the junction; as City.Signals puts it: 2.3 m in from both kerbs, heads 2.6 m up, the green men at 2.0
                        if (i == 0 && sx < 0 || i == City.N && sx > 0 || k == 0 && sz < 0 || k == City.N && sz > 0) continue; var p = new Vector3(jx + sx * (City.ROAD * 0.5f + 2.3f), City.KERB, jz + sz * (City.ROAD * 0.5f + 2.3f)); Vector3 toX = new Vector3(sx, 0f, 0f), toZ = new Vector3(0f, 0f, sz);
                        // (seen from the block the corner lies at its -sx, -sz end: heads face away from the junction's middle along their own road, the men along the crossing)
                        Quad(p, 2.6f + 0.18f + 0.3f * cz, toZ, 0.312f, 0.1f, 2 - cz); Quad(p, 2.6f + 0.18f + 0.3f * cx, toX, 0.312f, 0.1f, 2 - cx);
                        if (men) { if (manZ) Quad(p, 2.15f, -toX, 0.212f, 0.1f, 3); if (manX) Quad(p, 2.15f, -toZ, 0.212f, 0.1f, 3); }
                    }
            }
        int q = v.Count / 4; lit.Clear(); lit.SetVertices(v); lit.SetNormals(n); lit.SetUVs(0, uv); if (q > quads || tris == null || tris.Length < q * 6) Tris(q); lit.SetIndices(tris, 0, q * 6, MeshTopology.Triangles, 0, false); lit.bounds = new Bounds(eye, Vector3.one * FAR * 2.2f); quads = q; litR.enabled = q > 0;
    }
    static bool Crossing(ref Junction j, int roadAxis) => j.axis != roadAxis && j.mode == City.Sig.Green && j.walk && j.t < STEPOFF + 2f;
    static ushort[] tris; static void Tris(int q) { tris = new ushort[Mathf.Max(q, 1400) * 6]; for (int i = 0; i < tris.Length / 6; i++) { int a = i * 4, t = i * 6; tris[t] = (ushort)a; tris[t + 1] = (ushort)(a + 1); tris[t + 2] = (ushort)(a + 2); tris[t + 3] = (ushort)a; tris[t + 4] = (ushort)(a + 2); tris[t + 5] = (ushort)(a + 3); } }
}
