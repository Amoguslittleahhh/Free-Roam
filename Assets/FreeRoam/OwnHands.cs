using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Our own hands and arms for the SAR-21 (not the artist's): the skinned hand/arm mesh from Resources/Hands, built to average adult male proportions
// (hand 19 cm, palm 10 cm, forearm 26.5 cm, upper arm 33 cm), two-bone arms solved to the shoulders, and finger poses that start from the solved hold (GripData)
// and are then pushed out of, or closed onto, the real gun surface (GunSurface) so the fingers neither poke through nor hover.
// The artist's rig only drives where the support hand goes during a reload; its meshes are hidden.
[DefaultExecutionOrder(600)]
public partial class OwnHands : MonoBehaviour
{
    const float L1 = 0.3024f, L2 = 0.3050f, HAND = 0.10f;
    // shoulder joints, camera (right eye) space. Was (+-0.20, -0.40, +0.06): 21 cm too low and 15 cm too far forward, which forced chicken-wing elbows and 80-100 degree wrists (grip_verify.md R1/R2).
    // Anthropometry: acromion 0.20 m below the eye, joint centre ~0.17 m from the body axis, ~0.09 m behind the eye; the camera is the right eye, so the body axis is 3 cm to the left of it.
    public static Vector3 ShoulderR { get { return StanceShoulder(1f); } }
    public static Vector3 ShoulderL { get { return StanceShoulder(-1f); } }   // from the stance model in OwnHandsBody.cs
    public static float RetractAt = 0.42f, RetractMax = 0.10f;   // shoulder retraction: starts when the wrist is nearer than RetractAt (m) to the shoulder, up to RetractMax
    public static float WristFree = 30f;   // largest wrist bend (degrees) of a hand that is not on a hold
    public static Vector3 ElbowPole = new Vector3(0.25f, -1f, -0.20f);   // elbow direction (x mirrored per side): down and slightly out, so the elbow is tucked under the rifle
    const float PalmClear = 0.004f;
    const float Clear = 0.009f;   // finger bone centre to the glove surface and a little skin: how close a joint may come to the metal
    public static int Opened, Closed;   // diagnostics

    class Hand
    {
        public Transform palm, thumb, thumb2, uA, fA; public Quaternion tq0, tq1; public Skin skin; public int[] tris;
        public Mesh mesh; public Vector3[] baseV, curV; public Matrix4x4[] bpx; public float[] ckey, kPrev; public int ckFrame, kStable; public ConfJob cjob; public bool conformed; public bool[] moved;   // skin conforming (OwnHandsConform.cs)
        public Transform[] f1 = new Transform[4], f2 = new Transform[4], f3 = new Transform[4];
        public float[] mcp = new float[4], pip = new float[4], dip = new float[4], fy = new float[4]; public float t0, t1, t2, t3;
        public float cup; public Vector3 thumbP0;   // palm cupping (mm): the base of the thumb rises toward the palm side, as the thenar does when a real hand closes round something wide (pose value th[4])
        public float[] armCache; public float armWorst, armPm; public int armN; public float roll, nudge, sx, autoRoll; public int fixCool, fixIter; public bool fixActive; public float fixR0, fixBestRoll, fixBestN, fixBestSx, fixBestD; public bool cached; public Vector3 ckPos, ckFwd; public float[] cm = new float[4], cp = new float[4], cd = new float[4]; public float ct0, ct1, ct2;   // the solved finger angles for the last resting pose (the contact solve only reruns when the hand moves)
        public void Apply()
        {
            for (int i = 0; i < 4; i++) ApplyFinger(i);
            thumb.localPosition = thumbP0 + new Vector3(0f, -0.001f * cup, 0f); thumb.localRotation = tq0 * Quaternion.Euler(t0, t1, t3); thumb2.localRotation = tq1 * Quaternion.Euler(t2, 0, 0);
        }
        public void ApplyFinger(int i)
        {
            f1[i].localRotation = Quaternion.Euler(mcp[i], fy[i], 0); f2[i].localRotation = Quaternion.Euler(pip[i], 0, 0); f3[i].localRotation = Quaternion.Euler(dip[i], 0, 0);
        }
    }
    [Serializable] class HandMeshData { public float[] v; public int[] t; public int[] tn; public float[] uv; public int[] bi; public float[] bw; }

    Camera cam; Transform holder, basePiv, driverL, armsRoot; GunSurface surf; Func<bool> handling; Hand hR, hL; Material mGlove; ArtistView av;
    public static bool RefineFingers = true;   // experimental pad refine of the right fingers: finds pad contact but the arm nudge in FixArm then moves the palm off the grip, so it stays off until the two are solved together
    public bool Alive { get { return hR != null && hR.palm != null && hL != null && hL.palm != null && hR.skin != null; } }
    public static bool RightDone;
    public static int RightOnly;   // 0 normal; 1 = right hold exactly as authored, 2 = only the right hold re-refined (editor tuning, keeps the cached other holds)
    public static bool Manual = true;   // the holds are authored in SarHold (hand-posed against the reference photos); no solver search
    // live pose tuning (editor): "wx,wy,wz;fx,fy,fz;dx,dy,dz;mcp x4;pip x4;dip x4;fy x4;th x3" for the right hand, gun space
    public void SetRight(string spec)
    {
        var parts = spec.Split(';'); float[] F(int i) { var t = parts[i].Split(','); var r = new float[t.Length]; for (int k = 0; k < t.Length; k++) r[k] = float.Parse(t[k], System.Globalization.CultureInfo.InvariantCulture); return r; }
        var w = F(0); var f = F(1); var d = F(2);
        gpR.wrist = new Vector3(w[0], w[1], w[2]); gpR.fwd = new Vector3(f[0], f[1], f[2]).normalized; gpR.dorsal = new Vector3(d[0], d[1], d[2]).normalized;
        gpR.mcp = F(3); gpR.pip = F(4); gpR.dip = F(5); gpR.fy = F(6); gpR.th = F(7);
    }
    GripPose gpR, gpL, gpMag, gpCharge; float hw;   // hw: 0 = on the hold, 1 = the support hand is busy with the magazine / handle
    // (2026-11-13) the knuckle (MCP) joints sit McpBack behind the finger webs, where a real hand bends: the fingers used to hinge at the webs (115 mm from the wrist crease instead of ~100),
    // which left the grip about 15 mm too wide: fingers ahead of the pistol grip's front, thumb behind its back. P1 is the knuckle-to-PIP length (web-to-PIP + McpBack).
    public static readonly float[] McpBack = { 0.010f, 0.014f, 0.013f, 0.011f }; public static float McpBand = 0.008f;
    static readonly float[] P1 = { 0.03399f + 0.010f, 0.03464f + 0.014f, 0.03249f + 0.013f, 0.02578f + 0.011f }, P2 = { 0.02547f, 0.03158f, 0.02867f, 0.02027f }, P3 = { 0.02422f, 0.02733f, 0.02367f, 0.02157f };
    static readonly float[] KC = { 1f, 1.04f, 1.08f, 1.14f };

    public bool Init(Camera camera, Transform holderT, Transform gunBase, GunSurface surface, Transform visibleWith, Func<bool> busy, ArtistView artist, int layer)
    {
        var ta = Resources.Load<TextAsset>("Hands/hand"); if (ta == null) { Debug.LogError("OwnHands: Resources/Hands/hand.json is missing"); return false; }
        AbortSolve(false); DebugHold = 0; cam = camera; holder = holderT; basePiv = gunBase; surf = surface; driverL = visibleWith; handling = busy; av = artist;
        gpR = SarHold.Firing(); gpL = SarHold.Support(); gpMag = SarHold.Mag(); gpCharge = SarHold.Charge();
        var data = JsonUtility.FromJson<HandMeshData>(ta.text);
        mGlove = new Material(CityBuilder.Mat(Color.white).shader); var tex = Resources.Load<Texture2D>("Hands/hand_diffuse");
        if (tex != null) { mGlove.SetTexture("_BaseMap", tex); mGlove.mainTexture = tex; }
        mGlove.SetColor("_BaseColor", Color.white); mGlove.color = Color.white; if (mGlove.HasProperty("_Smoothness")) mGlove.SetFloat("_Smoothness", 0.15f);
        armsRoot = new GameObject("OwnArms").transform; armsRoot.SetParent(cam.transform, false);
        hR = Make(1f, data); hL = Make(-1f, data);
        foreach (var t in armsRoot.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        return true;
    }

    static Transform N(Transform parent, Vector3 pos) { var g = new GameObject("n"); g.transform.SetParent(parent, false); g.transform.localPosition = pos; return g.transform; }

    // MODEL FIX (measured, see research_notes/grip_fix_report.md): the glove's fingers were 22-26 mm thick all the way to the tip with the skin reaching 15-21 mm on the palm side of the bone axis,
    // against about 15-19 mm (breadth) and 9-10 mm pulp depth for an adult male hand (ANSUR II: index 18.8, middle 19.7, ring 18.4, little 15.9 mm at the middle joint, 13.5-16.5 mm at the tip joint).
    // Fatter fingers cannot curl round a 24 mm magazine or a thin guard member without going through it, so the cross-section of every finger bone is scaled about its axis (breadth about the
    // bone's own centre, palm-side depth about the bone axis; dorsal side unchanged), fading in over the first 12 mm after the knuckle so the finger still joins the palm. Lengths are kept.
    static readonly float[] ThinW = { 0.85f, 0.85f, 0.86f, 0.80f }, ThinP = { 0.72f, 0.70f, 0.74f, 0.74f };
    public static float FingerShape = 1f, FingerKnuckle = 0.05f;   // 0 = the old uniform tubes
    static HandMeshData ThinFingers(HandMeshData src)
    {
        float[] xs = { 0.02633f, 0f, -0.02588f, -0.04818f }, ys = { -0.01058f, 0f, -0.00210f, -0.01058f }, zo = { 0.01267f, 0.01508f, 0.00621f, -0.00992f };
        var d = new HandMeshData { v = (float[])src.v.Clone(), t = src.t, tn = src.tn, uv = src.uv, bi = src.bi, bw = src.bw };
        int n = d.v.Length / 3; var dom = new int[n];
        for (int i = 0; i < n; i++) { float b = -1f; for (int k = 0; k < 4; k++) if (src.bw[4 * i + k] > b) { b = src.bw[4 * i + k]; dom[i] = src.bi[4 * i + k]; } }
        for (int bone = 1; bone <= 12; bone++)
        {
            int f = (bone - 1) / 3; float cx = 0f; int c = 0;
            for (int i = 0; i < n; i++) if (dom[i] == bone) { cx += d.v[3 * i]; c++; }
            if (c == 0) continue; cx /= c; float zk = 0.05f + zo[f]; float zmin = 1e9f, zmax = -1e9f; for (int i = 0; i < n; i++) if (dom[i] == bone) { zmin = Mathf.Min(zmin, d.v[3 * i + 2]); zmax = Mathf.Max(zmax, d.v[3 * i + 2]); }
            for (int i = 0; i < n; i++)
            {
                if (dom[i] != bone) continue;
                float w = Mathf.Clamp01((d.v[3 * i + 2] - zk) / 0.012f); float kx = Mathf.Lerp(1f, ThinW[f], w), kp = Mathf.Lerp(1f, ThinP[f], w);
                // human shape: each phalanx is a little slimmer than the one before (a finger tapers to its tip), with a slight swell at the two finger joints and a rounder, narrower fingertip
                float u = (d.v[3 * i + 2] - zmin) / Mathf.Max(1e-5f, zmax - zmin); int seg = (bone - 1) % 3;
                float shape = (seg == 0 ? Mathf.Lerp(1f, 0.97f, u) : seg == 1 ? Mathf.Lerp(0.97f, 0.92f, u) : Mathf.Lerp(0.92f, 0.84f, u * u));
                float swell = (seg >= 1 ? Mathf.Clamp01(1f - u / 0.22f) : 0f) + (seg <= 1 ? Mathf.Clamp01((u - 0.78f) / 0.22f) : 0f); shape *= 1f + FingerKnuckle * swell * swell * (3f - 2f * swell);
                shape = Mathf.Lerp(1f, shape, FingerShape * w); kx *= shape; kp *= shape;
                d.v[3 * i] = cx + (d.v[3 * i] - cx) * kx;
                float dy = d.v[3 * i + 1] - ys[f]; if (dy < 0f) d.v[3 * i + 1] = ys[f] + dy * kp; else d.v[3 * i + 1] = ys[f] + dy * Mathf.Lerp(1f, shape, 0.5f);
            }
        }
        return d;
    }

    // The authored thumb mesh does not sit on its bones (it hangs about 5 cm below them and tears into spikes when the thumb turns), so the two thumb bones (13 = base to knuckle, 14 = knuckle to tip)
    // get a clean tapered tube each, in bone space: the thumb always wraps exactly where its bones are. The old thumb vertices and their triangles are dropped.
    public static bool UseProceduralThumb = true, ProcThumbLeft = false;   // rolled back to the authored thumb mesh; the procedural one is kept for later
    public static float ThumbR0 = 0.0125f, ThumbR1 = 0.0098f, ThumbR2 = 0.0094f, ThumbR3 = 0.0072f, ThumbLen2 = 0.052f;
    static HandMeshData ProceduralThumb(HandMeshData src)
    {
        int n0 = src.v.Length / 3; var dom = new int[n0];
        for (int i = 0; i < n0; i++) { float b = -1f; for (int k = 0; k < 4; k++) if (src.bw[4 * i + k] > b) { b = src.bw[4 * i + k]; dom[i] = src.bi[4 * i + k]; } }
        var map = new int[n0]; int keep = 0; for (int i = 0; i < n0; i++) map[i] = (dom[i] == 13 || dom[i] == 14) ? -1 : keep++;
        // winding convention of the existing mesh: outward-facing if (b-a)x(c-a) points away from the finger axis (checked on index finger triangles)
        float outSign = 0f;
        for (int q = 0; q + 2 < src.t.Length; q += 3)
        {
            int a = src.t[q], b = src.t[q + 1], c = src.t[q + 2]; if (dom[a] != 2 || dom[b] != 2 || dom[c] != 2) continue;
            Vector3 A = new Vector3(src.v[3 * a], src.v[3 * a + 1], src.v[3 * a + 2]), B = new Vector3(src.v[3 * b], src.v[3 * b + 1], src.v[3 * b + 2]), C = new Vector3(src.v[3 * c], src.v[3 * c + 1], src.v[3 * c + 2]);
            Vector3 nrm = Vector3.Cross(B - A, C - A); Vector3 ctr = (A + B + C) / 3f; Vector3 rad = new Vector3(ctr.x - 0.02633f, ctr.y, 0f);   // index finger axis runs along z at x = +0.02633 (right-hand mesh space)
            outSign += Mathf.Sign(Vector3.Dot(nrm, rad)) * nrm.magnitude;
        }
        outSign = outSign >= 0f ? 1f : -1f;
        const int NR = 14, NA = 14; int add = 2 * NR * NA + 2; int n1 = keep + add;
        var v = new float[3 * n1]; var uv = new float[2 * n1]; var bi = new int[4 * n1]; var bw = new float[4 * n1];
        for (int i = 0; i < n0; i++) { int j = map[i]; if (j < 0) continue; System.Array.Copy(src.v, 3 * i, v, 3 * j, 3); System.Array.Copy(src.uv, 2 * i, uv, 2 * j, 2); System.Array.Copy(src.bi, 4 * i, bi, 4 * j, 4); System.Array.Copy(src.bw, 4 * i, bw, 4 * j, 4); }
        for (int j = 0; j < keep; j++) for (int k = 0; k < 4; k++) if (bi[4 * j + k] == 13 || bi[4 * j + k] == 14) bi[4 * j + k] = 0;   // the palm skin around the thumb root no longer follows the old thumb bones, which would stretch it into torn triangles when the new thumb turns
        Vector2 skin = Vector2.zero; { int c = 0; for (int i = 0; i < n0; i++) if (dom[i] == 0) { skin += new Vector2(src.uv[2 * i], src.uv[2 * i + 1]); c++; } skin /= Mathf.Max(1, c); }
        var tris = new System.Collections.Generic.List<int>();
        for (int q = 0; q + 2 < src.t.Length; q += 3) { int a = map[src.t[q]], b = map[src.t[q + 1]], c = map[src.t[q + 2]]; if (a < 0 || b < 0 || c < 0) continue; tris.Add(a); tris.Add(b); tris.Add(c); }
        var tnl = new System.Collections.Generic.List<int>();
        if (src.tn != null) for (int q = 0; q + 2 < src.tn.Length; q += 3) { int a = map[src.tn[q]], b = map[src.tn[q + 1]], c = map[src.tn[q + 2]]; if (a < 0 || b < 0 || c < 0) continue; tnl.Add(a); tnl.Add(b); tnl.Add(c); }
        // close the hole the removed thumb leaves in the palm: kept boundary edges whose vertices touched a removed vertex form loops, each loop gets a fan to its centre (weighted like its vertices)
        {
            // the mesh has duplicated vertices along texture seams, so edges are matched on welded positions, not on vertex indices
            var weld = new int[n0]; { var keyOf = new System.Collections.Generic.Dictionary<long, int>(); for (int i = 0; i < n0; i++) { long k = ((long)Mathf.RoundToInt(src.v[3 * i] * 20000f) * 73856093L) ^ ((long)Mathf.RoundToInt(src.v[3 * i + 1] * 20000f) * 19349663L) ^ ((long)Mathf.RoundToInt(src.v[3 * i + 2] * 20000f) * 83492791L); if (!keyOf.TryGetValue(k, out int w)) { w = keyOf.Count; keyOf[k] = w; } weld[i] = w; } }
            var near = new System.Collections.Generic.HashSet<int>();
            for (int q = 0; q + 2 < src.t.Length; q += 3)
            {
                int a = src.t[q], b = src.t[q + 1], c = src.t[q + 2];
                if (map[a] < 0 || map[b] < 0 || map[c] < 0) { if (map[a] >= 0) near.Add(weld[a]); if (map[b] >= 0) near.Add(weld[b]); if (map[c] >= 0) near.Add(weld[c]); }
            }
            var inv = new int[keep]; for (int i = 0; i < n0; i++) if (map[i] >= 0) inv[map[i]] = i;
            var dir = new System.Collections.Generic.HashSet<long>(); var rep = new System.Collections.Generic.Dictionary<int, int>();
            for (int q = 0; q + 2 < tris.Count; q += 3) for (int k = 0; k < 3; k++) { int a = tris[q + k], b = tris[q + (k + 1) % 3]; int wa = weld[inv[a]], wb = weld[inv[b]]; if (wa == wb) continue; dir.Add(((long)wa << 32) | (uint)wb); if (!rep.ContainsKey(wa)) rep[wa] = a; if (!rep.ContainsKey(wb)) rep[wb] = b; }
            var edges = new System.Collections.Generic.List<int[]>();   // open edges in welded ids (a, b)
            foreach (long e in dir) { int wa = (int)(e >> 32), wb = (int)(e & 0xffffffffL); if (!dir.Contains(((long)wb << 32) | (uint)wa) && near.Contains(wa) && near.Contains(wb)) edges.Add(new[] { wa, wb }); }
            {   // one clean loop: triangulate it with ear clipping on the rim vertices only (a cone to a centre point sticks out on a curved opening)
                var nxt = new System.Collections.Generic.Dictionary<int, int>(); bool ok = edges.Count >= 3;
                foreach (var e in edges) { if (nxt.ContainsKey(e[1])) ok = false; nxt[e[1]] = e[0]; }
                var loop = new System.Collections.Generic.List<int>();
                if (ok) { int st = edges[0][1], cu = st, guard = 0; do { loop.Add(cu); if (!nxt.TryGetValue(cu, out cu)) { ok = false; break; } } while (cu != st && guard++ < 5000); if (ok && loop.Count != edges.Count) ok = false; }
                if (ok)
                {
                    int m = loop.Count; var P = new Vector3[m]; for (int i = 0; i < m; i++) { int j = rep[loop[i]]; P[i] = new Vector3(v[3 * j], v[3 * j + 1], v[3 * j + 2]); }
                    Vector3 nrm = Vector3.zero; for (int i = 0; i < m; i++) { Vector3 a = P[i], b = P[(i + 1) % m]; nrm += new Vector3((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y)); }
                    nrm.Normalize(); Vector3 uu = Vector3.Cross(nrm, Mathf.Abs(nrm.y) < 0.9f ? Vector3.up : Vector3.right).normalized, vv = Vector3.Cross(nrm, uu);
                    var Q = new Vector2[m]; for (int i = 0; i < m; i++) Q[i] = new Vector2(Vector3.Dot(P[i], uu), Vector3.Dot(P[i], vv));
                    float area = 0f; for (int i = 0; i < m; i++) { Vector2 a = Q[i], b = Q[(i + 1) % m]; area += a.x * b.y - b.x * a.y; }
                    float sg = area >= 0f ? 1f : -1f; var idx = new System.Collections.Generic.List<int>(); for (int i = 0; i < m; i++) idx.Add(i);
                    int safety = 0;
                    while (idx.Count > 3 && safety++ < 10000)
                    {
                        int found = -1;
                        for (int t = 0; t < idx.Count && found < 0; t++)
                        {
                            Vector2 a = Q[idx[(t + idx.Count - 1) % idx.Count]], b = Q[idx[t]], c = Q[idx[(t + 1) % idx.Count]];
                            if (sg * ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) <= 1e-12f) continue;
                            bool inside = false;
                            for (int o = 0; o < idx.Count && !inside; o++) { int q2 = idx[o]; if (q2 == idx[(t + idx.Count - 1) % idx.Count] || q2 == idx[t] || q2 == idx[(t + 1) % idx.Count]) continue; Vector2 pt = Q[q2]; float d1 = sg * ((b.x - a.x) * (pt.y - a.y) - (b.y - a.y) * (pt.x - a.x)), d2 = sg * ((c.x - b.x) * (pt.y - b.y) - (c.y - b.y) * (pt.x - b.x)), d3 = sg * ((a.x - c.x) * (pt.y - c.y) - (a.y - c.y) * (pt.x - c.x)); if (d1 >= 0f && d2 >= 0f && d3 >= 0f) inside = true; }
                            if (!inside) found = t;
                        }
                        if (found < 0) found = 0;
                        int ia = idx[(found + idx.Count - 1) % idx.Count], ib = idx[found], ic = idx[(found + 1) % idx.Count];
                        tris.Add(rep[loop[ia]]); tris.Add(rep[loop[ib]]); tris.Add(rep[loop[ic]]); idx.RemoveAt(found);
                    }
                    if (idx.Count == 3) { tris.Add(rep[loop[idx[0]]]); tris.Add(rep[loop[idx[1]]]); tris.Add(rep[loop[idx[2]]]); }
                    edges.Clear();   // handled; the fan code below does nothing
                }
            }
            var parent = new System.Collections.Generic.Dictionary<int, int>();
            System.Func<int, int> find = null; find = x => { if (!parent.ContainsKey(x)) parent[x] = x; return parent[x] == x ? x : (parent[x] = find(parent[x])); };
            foreach (var e in edges) parent[find(e[0])] = find(e[1]);
            var comps = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<int[]>>();
            foreach (var e in edges) { int r = find(e[0]); if (!comps.ContainsKey(r)) comps[r] = new System.Collections.Generic.List<int[]>(); comps[r].Add(e); }
            var extraV = new System.Collections.Generic.List<float>(); var extraI = new System.Collections.Generic.List<int>(); var extraW = new System.Collections.Generic.List<float>(); var extraUV = new System.Collections.Generic.List<float>();
            int nextIndex = keep + add;
            foreach (var kv in comps)
            {
                var ce = kv.Value; Vector3 ctr = Vector3.zero; var seenV = new System.Collections.Generic.HashSet<int>();
                foreach (var e in ce) foreach (int w in e) if (seenV.Add(w)) { int j = rep[w]; ctr += new Vector3(v[3 * j], v[3 * j + 1], v[3 * j + 2]); }
                ctr /= seenV.Count; int first = rep[ce[0][0]];
                extraV.Add(ctr.x); extraV.Add(ctr.y); extraV.Add(ctr.z); extraUV.Add(uv[2 * first]); extraUV.Add(uv[2 * first + 1]);
                extraI.Add(0); extraI.Add(0);   // the patch centre rides the palm bone (a thumb-bone weight there flings it out as a spike)
                 extraI.Add(0); extraI.Add(0); extraW.Add(1f); extraW.Add(0f); extraW.Add(0f); extraW.Add(0f);
                int c = nextIndex++;
                foreach (var e in ce) { tris.Add(rep[e[1]]); tris.Add(rep[e[0]]); tris.Add(c); }   // reverse of the open edge, so the patch faces the same way as its neighbours
            }
            if (extraV.Count > 0)
            {
                int total = nextIndex; System.Array.Resize(ref v, 3 * total); System.Array.Resize(ref uv, 2 * total); System.Array.Resize(ref bi, 4 * total); System.Array.Resize(ref bw, 4 * total);
                int s0 = keep + add; for (int k = 0; k < extraV.Count; k++) v[3 * s0 + k] = extraV[k]; for (int k = 0; k < extraUV.Count; k++) uv[2 * s0 + k] = extraUV[k]; for (int k = 0; k < extraI.Count; k++) bi[4 * s0 + k] = extraI[k]; for (int k = 0; k < extraW.Count; k++) bw[4 * s0 + k] = extraW[k];
            }
        }
        Vector3 T0 = new Vector3(-0.01033f, -0.01913f, -0.03404f); int w0 = keep;
        for (int part = 0; part < 2; part++)
        {
            float z0 = part == 0 ? -0.004f : -0.004f, z1 = part == 0 ? 0.05668f + 0.004f : ThumbLen2;   // bone 13 runs 0..0.05668 from the base joint, bone 14 from the knuckle joint
            float ra = part == 0 ? ThumbR0 : ThumbR2, rb = part == 0 ? ThumbR1 : ThumbR3; Vector3 org = part == 0 ? T0 : T0 + new Vector3(0, 0, 0.05668f); int bone = part == 0 ? 13 : 14;
            int basei = w0 + part * NR * NA;
            for (int r = 0; r < NR; r++)
            {
                float u = r / (float)(NR - 1), z = Mathf.Lerp(z0, z1, u), rad = Mathf.Lerp(ra, rb, u);
                if (part == 0 && r < 4) { float e = (4 - r) / 4f; rad *= Mathf.Sqrt(Mathf.Max(0.05f, 1f - e * e)); }   // dome: the base end of the thumb is closed and buried in the palm
                if (part == 1 && r >= NR - 4) { float e = (r - (NR - 5)) / 4f; rad *= Mathf.Sqrt(Mathf.Max(0.0004f, 1f - e * e)); }   // the last ring closes to a point (it used to stop at 22 % of the radius, leaving a hole in the tip)   // rounded tip: last rings close like a dome
                for (int a = 0; a < NA; a++)
                {
                    float th = a * 2f * Mathf.PI / NA; int j = basei + r * NA + a;
                    // the pad (palm side, -y) is a little flatter than the nail side, thumbs are wider than deep
                    Vector3 p = org + new Vector3(Mathf.Cos(th) * rad * 1.08f, Mathf.Sin(th) * rad * (Mathf.Sin(th) < 0f ? 0.9f : 1.0f), z);
                    v[3 * j] = p.x; v[3 * j + 1] = p.y; v[3 * j + 2] = p.z; uv[2 * j] = skin.x; uv[2 * j + 1] = skin.y; float dj = part == 0 ? z - 0.05668f : z, own = Mathf.Clamp01(0.5f + (part == 0 ? -dj : dj) / 0.020f);   // within 10 mm of the knuckle the skin follows both thumb bones, so the joint bends smoothly
                    bi[4 * j] = bone; bw[4 * j] = own; bi[4 * j + 1] = part == 0 ? 14 : 13; bw[4 * j + 1] = 1f - own; bi[4 * j + 2] = bone; bw[4 * j + 2] = 0f; bi[4 * j + 3] = bone; bw[4 * j + 3] = 0f;
                }
            }
            for (int r = 0; r + 1 < NR; r++) for (int a = 0; a < NA; a++)
            {
                int a0 = basei + r * NA + a, a1 = basei + r * NA + (a + 1) % NA, b0 = basei + (r + 1) * NA + a, b1 = basei + (r + 1) * NA + (a + 1) % NA;
                // (a0,a1,b0): cross = (a1-a0)x(b0-a0) = tangent(theta) x z = radial inward for +theta (counter-clockwise seen from +z) -> orientation chosen against the mesh convention
                if (outSign > 0f) { tris.Add(a0); tris.Add(a1); tris.Add(b0); tris.Add(a1); tris.Add(b1); tris.Add(b0); }
                else { tris.Add(a0); tris.Add(b0); tris.Add(a1); tris.Add(a1); tris.Add(b0); tris.Add(b1); }
            }
            // base cap of the proximal tube (buried in the palm) is left open on purpose: it lies inside the thenar
        }
        return new HandMeshData { v = v, t = tris.ToArray(), tn = tnl.ToArray(), uv = uv, bi = bi, bw = bw };
    }

    // (2026-11-14) the thumb has one joint between its two bones, and the skin used to change bone within a few millimetres of it: wrapped round the back of the pistol grip (a 70 degree turn) it showed
    // a sharp right-angle kink. The change of bone is spread over ThumbBand either side of the joint, so the turn reads as a curve, as a real thumb's two joints make it. Only skin close to the thumb's
    // own axis is touched (the web toward the index finger keeps its weights).
    public static float ThumbBand = 0.024f, ThumbBandP = 0.042f;   /* the turn is spread further toward the base (behind the grip) than toward the tip, so the knuckle is a soft curve while the far part of the thumb stays straight */ public static Vector3 MidC = new Vector3(-0.12f, 0f, 0f)   /* was -0.15 (-0.09 brushed the handguard 4 mm on the way back): with the hold under the scope (2026-11-15) the hand stays close to the left side of the rifle, as in the footage */; public static float ChSwA = 0.2f, ChSwB = 0.4f, ChSwC = 0.6f, ChSwD = 0.85f, ChWlA = 0.28f, ChWlB = 0.8f, ChCloseA = 0.45f, ChCloseB = 0.75f, ChOpenA = 0.45f, ChOpenB = 0.7f; public static Vector3 MagIn = new Vector3(0.006f, -0.086f, 0.039f)   /* was (-18,-56,48) mm for the old low hold; with all four fingers on the magazine that way in brushed the bottom of the pistol grip */;   /* found with PathSearch: up from below and ahead of the magazine, the only straight way in that keeps the shaped hand out of the magazine and the pistol grip */ public static float ThOpenAt = 0.06f, MagInA = 0.72f, MagInB = 0.95f, MagCloseA = 0.45f, MagCloseB = 0.7f;   /* the hand is shaped before it slides in */ public static float[] ThOpenL = { 5.8f, 56.1f, 0f, -104.4f };   /* support thumb while the hand travels */ public static bool StraightThumbR = true;
    static HandMeshData ThumbSkin(HandMeshData src, float side)
    {
        if (ThumbBand <= 0f) return src; float bD = side > 0f ? ThumbBand : 0.016f, bP = side > 0f ? ThumbBandP : 0.016f;   // the support hand keeps the short band its holds were checked with (the long one moved its palm skin 0.8 mm into the magazine)
        Vector3 b0 = new Vector3(-0.01033f, -0.01913f, -0.03404f), a0 = Vector3.forward, a1 = Vector3.forward, J = b0 + a0 * 0.05668f, am = Vector3.forward;   // in the mesh the thumb lies straight along z (its bones are bound unrotated)
        var d = new HandMeshData { v = src.v, t = src.t, tn = src.tn, uv = src.uv, bi = (int[])src.bi.Clone(), bw = (float[])src.bw.Clone() };
        int n = d.v.Length / 3; var acc = new float[17];
        for (int i = 0; i < n; i++)
        {
            float share = 0f; for (int k = 0; k < 4; k++) if (d.bi[4 * i + k] == 13 || d.bi[4 * i + k] == 14) share += d.bw[4 * i + k]; if (share <= 0f) continue;
            Vector3 p = new Vector3(d.v[3 * i], d.v[3 * i + 1], d.v[3 * i + 2]) - J; float sAx = Vector3.Dot(p, am); if (sAx >= bD || sAx <= -bP) continue;
            float rad = (p - (sAx < 0f ? a0 * Vector3.Dot(p, a0) : a1 * Vector3.Dot(p, a1))).magnitude, near = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.014f, 0.022f, rad)); if (near <= 0f) continue;
            float w14 = 0f; for (int k = 0; k < 4; k++) if (d.bi[4 * i + k] == 14) w14 += d.bw[4 * i + k];
            float t = Mathf.Lerp(w14 / share, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-bP, bD, sAx)), near);
            System.Array.Clear(acc, 0, 17); for (int k = 0; k < 4; k++) { int b = d.bi[4 * i + k]; if (b != 13 && b != 14) acc[b] += d.bw[4 * i + k]; }
            acc[13] += share * (1f - t); acc[14] += share * t;
            float tot = 0f; for (int k = 0; k < 4; k++) { int bb = 0; float bw = -1f; for (int b = 0; b < 17; b++) if (acc[b] > bw) { bw = acc[b]; bb = b; } d.bi[4 * i + k] = bb; d.bw[4 * i + k] = Mathf.Max(bw, 0f); tot += Mathf.Max(bw, 0f); acc[bb] = -1f; }
            if (tot > 0f) for (int k = 0; k < 4; k++) d.bw[4 * i + k] /= tot;
        }
        return d;
    }

    // the palm skin beyond the knuckle line (the pad under the finger bases, the knuckles on the back) follows the fingers: each vertex goes to the proximal bone of its own finger column,
    // blended between neighbouring fingers across the webs and with the palm across a band round the joint line
    static HandMeshData KnuckleSkin(HandMeshData src)
    {
        float[] cx = { -0.02633f, 0f, 0.02588f, 0.04818f }, zo = { 0.01267f, 0.01508f, 0.00621f, -0.00992f };
        var d = new HandMeshData { v = src.v, t = src.t, tn = src.tn, uv = src.uv, bi = (int[])src.bi.Clone(), bw = (float[])src.bw.Clone() };
        int n = d.v.Length / 3; var acc = new float[17];
        for (int i = 0; i < n; i++)
        {
            float wp = 0f; for (int k = 0; k < 4; k++) if (d.bi[4 * i + k] == 0) wp += d.bw[4 * i + k]; if (wp <= 0f) continue;
            float x = d.v[3 * i], z = d.v[3 * i + 2]; int a; float ul;
            if (x <= cx[0]) { a = 0; ul = 0f; } else if (x >= cx[3]) { a = 2; ul = 1f; } else { a = x < cx[1] ? 0 : (x < cx[2] ? 1 : 2); ul = (x - cx[a]) / (cx[a + 1] - cx[a]); }
            float zJ = Mathf.Lerp(0.05f + zo[a] - McpBack[a], 0.05f + zo[a + 1] - McpBack[a + 1], ul);
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(zJ - McpBand, zJ + McpBand, z)); if (t <= 0f) continue;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.75f, ul));
            System.Array.Clear(acc, 0, 17); for (int k = 0; k < 4; k++) { int b = d.bi[4 * i + k]; float w = d.bw[4 * i + k]; if (b == 0) w *= 1f - t; acc[b] += w; }
            acc[1 + 3 * a] += wp * t * (1f - u); acc[1 + 3 * (a + 1)] += wp * t * u;
            float tot = 0f; for (int k = 0; k < 4; k++) { int bb = 0; float bw = -1f; for (int b = 0; b < 17; b++) if (acc[b] > bw) { bw = acc[b]; bb = b; } d.bi[4 * i + k] = bb; d.bw[4 * i + k] = Mathf.Max(bw, 0f); tot += Mathf.Max(bw, 0f); acc[bb] = -1f; }
            if (tot > 0f) for (int k = 0; k < 4; k++) d.bw[4 * i + k] /= tot;
        }
        return d;
    }

    Hand Make(float side, HandMeshData data)
    {
        data = ThinFingers(data); if (UseProceduralThumb && (side > 0f || ProcThumbLeft)) data = ProceduralThumb(data);   // right hand only
        {   // the palm is rigid: skin whose main bone is the palm follows the palm only, so the forearm (which swings with the elbow in every pose) cannot lift the palm off the grip by a millimetre or two
            int nv = data.v.Length / 3;
            for (int i = 0; i < nv; i++)
            {
                int dom = 0; float bw0 = -1f; for (int k = 0; k < 4; k++) if (data.bw[4 * i + k] > bw0) { bw0 = data.bw[4 * i + k]; dom = data.bi[4 * i + k]; }
                if (dom >= 15) continue;   // hand skin (palm, fingers, thumb) follows hand bones only: a stray arm-bone weight would drag a fingertip vertex by the whole elbow swing
                float tot = 0f; int ds = -1; for (int k = 0; k < 4; k++) { if (data.bi[4 * i + k] >= 15) { tot += data.bw[4 * i + k]; data.bw[4 * i + k] = 0f; data.bi[4 * i + k] = dom; } else if (ds < 0 && data.bi[4 * i + k] == dom && data.bw[4 * i + k] > 0f) ds = k; }
                if (tot > 0f && ds >= 0) data.bw[4 * i + ds] += tot;
            }
        }
        data = KnuckleSkin(data);
        data = ThumbSkin(data, side);
        var h = new Hand(); h.palm = N(armsRoot, Vector3.zero); h.palm.name = side > 0 ? "R_palm" : "L_palm";   // origin: the palm centre, 5 cm past the wrist crease
        var fingers = N(h.palm, new Vector3(0, 0, 0.05f));
        float[] xs = { 0.02633f, 0f, -0.02588f, -0.04818f }, ys = { -0.01058f, 0f, -0.00210f, -0.01058f }, zo = { 0.01267f, 0.01508f, 0.00621f, -0.00992f };
        for (int i = 0; i < 4; i++)
        {
            var a1 = N(fingers, new Vector3(-side * xs[i], ys[i], zo[i] - McpBack[i])); var a2 = N(a1, new Vector3(0, 0, P1[i])); var a3 = N(a2, new Vector3(0, 0, P2[i]));
            h.f1[i] = a1; h.f2[i] = a2; h.f3[i] = a3;
        }
        h.thumb = N(h.palm, new Vector3(-0.01033f * side, -0.01913f, -0.03404f)); h.thumbP0 = h.thumb.localPosition; h.thumb2 = N(h.thumb, new Vector3(0, 0, 0.05668f));
        h.tq0 = new Quaternion(0.314202f, -0.232034f * side, 0f, 0.920563f); h.tq1 = new Quaternion(0.002513f, 0.151362f * side, 0f, 0.988475f); if (side > 0f && StraightThumbR) h.tq1 = Quaternion.identity;   // firing thumb: no sideways set at its joint, so a zero bend is a truly straight thumb
        // skinned mesh: palm, 4x3 finger bones, 2 thumb bones, forearm and upper arm
        var bones = new Transform[17]; bones[0] = h.palm;
        for (int i = 0; i < 4; i++) { bones[1 + 3 * i] = h.f1[i]; bones[2 + 3 * i] = h.f2[i]; bones[3 + 3 * i] = h.f3[i]; }
        bones[13] = h.thumb; bones[14] = h.thumb2;
        h.uA = N(armsRoot, new Vector3(0, 0, -0.05f - L2 - L1)); h.fA = N(armsRoot, new Vector3(0, 0, -0.05f - L2)); bones[15] = h.uA; bones[16] = h.fA;
        int n = data.v.Length / 3; var V = new Vector3[n]; var bw = new BoneWeight[n];
        for (int i = 0; i < n; i++)
        {
            V[i] = new Vector3(data.v[3 * i] * side, data.v[3 * i + 1], data.v[3 * i + 2]);
            var w = new BoneWeight { boneIndex0 = data.bi[4 * i], boneIndex1 = data.bi[4 * i + 1], boneIndex2 = data.bi[4 * i + 2], boneIndex3 = data.bi[4 * i + 3], weight0 = data.bw[4 * i], weight1 = data.bw[4 * i + 1], weight2 = data.bw[4 * i + 2], weight3 = data.bw[4 * i + 3] };
            bw[i] = w;
        }
        var T = (int[])data.t.Clone(); var TN = data.tn != null ? (int[])data.tn.Clone() : new int[0];
        if (side < 0) { Flip(T); Flip(TN); }
        var go = new GameObject("handSkin"); go.transform.SetParent(h.palm, false);
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.vertices = V; mesh.subMeshCount = 2; mesh.SetTriangles(T, 0); mesh.SetTriangles(TN, 1); mesh.boneWeights = bw;
        if (data.uv != null && data.uv.Length == 2 * n) { var UV = new Vector2[n]; for (int i = 0; i < n; i++) UV[i] = new Vector2(data.uv[2 * i], data.uv[2 * i + 1]); mesh.uv = UV; }
        var bp = new Matrix4x4[17]; for (int i = 0; i < 17; i++) bp[i] = bones[i].worldToLocalMatrix * go.transform.localToWorldMatrix;
        mesh.bindposes = bp; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        BuildSkin(h, data, side, bp, bones); h.mesh = mesh; h.baseV = V; h.curV = (Vector3[])V.Clone(); h.bpx = bp; h.skin.fp0 = (Vector3[])h.skin.fp.Clone(); h.moved = new bool[n]; h.tris = new int[T.Length + TN.Length]; System.Array.Copy(T, h.tris, T.Length); System.Array.Copy(TN, 0, h.tris, T.Length, TN.Length);
        var smr = go.AddComponent<SkinnedMeshRenderer>(); smr.sharedMesh = mesh; smr.bones = bones; smr.rootBone = h.palm; smr.sharedMaterials = new[] { mGlove, mGlove }; smr.updateWhenOffscreen = true;
        smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; smr.receiveShadows = false;
        return h;
    }
    static void Flip(int[] T) { for (int i = 0; i + 2 < T.Length; i += 3) { int a = T[i + 1]; T[i + 1] = T[i + 2]; T[i + 2] = a; } }

    void Update() { var kb = UnityEngine.InputSystem.Keyboard.current; if (kb != null && kb.f9Key.wasPressedThisFrame) Debug.Log("HoldScan saved: " + HoldScan.Capture()); }

    // everything worth checking about the two hands on the gun, in gun space (metres): joint angles, joint positions and their distance to the metal
    public string Report()
    {
        var sb = new System.Text.StringBuilder(); sb.Append(RulesReport()); sb.AppendLine();
        foreach (var hh in new[] { hR, hL })
        {
            bool right = hh == hR; Vector3 wrist = hh.palm.position - hh.palm.forward * 0.05f;
            sb.AppendLine((right ? "RIGHT" : "LEFT") + " hand (support-hand busy weight " + hw.ToString("F2") + ")");
            sb.AppendLine("  wrist (gun space) " + basePiv.InverseTransformPoint(wrist).ToString("F4") + "  palm forward " + basePiv.InverseTransformDirection(hh.palm.forward).ToString("F3") + "  dorsal " + basePiv.InverseTransformDirection(hh.palm.up).ToString("F3"));
            sb.AppendLine("  elbow (gun space) " + basePiv.InverseTransformPoint(hh.fA.position).ToString("F4") + "  shoulder " + basePiv.InverseTransformPoint(hh.uA.position).ToString("F4") + "  reach " + Vector3.Distance(hh.uA.position, wrist).ToString("F3") + " m of max " + (L1 + L2).ToString("F3"));
            string[] names = { "index", "middle", "ring", "little" };
            for (int i = 0; i < 4; i++)
            {
                Vector3 p2 = hh.f2[i].position, p3 = hh.f3[i].position, p4 = hh.f3[i].TransformPoint(new Vector3(0, 0, P3[i])); string d = "";
                foreach (var p in new[] { p2, p3, p4 }) { surf.Signed(p, out float dd); d += (dd >= 1f ? "   far" : (dd * 1000f).ToString("F1").PadLeft(6)) + " mm"; }
                sb.AppendLine("  " + names[i].PadRight(6) + " MCP " + hh.mcp[i].ToString("F0").PadLeft(3) + " PIP " + hh.pip[i].ToString("F0").PadLeft(3) + " DIP " + hh.dip[i].ToString("F0").PadLeft(3) + " splay " + hh.fy[i].ToString("F0").PadLeft(3) + " | knuckle " + basePiv.InverseTransformPoint(hh.f1[i].position).ToString("F3") + " | PIP, DIP, tip to metal (negative = inside):" + d);
            }
            {   // axis clearance per segment (mm, min over 7 samples): a normal finger is about 8 mm in radius, so less than that means the skin is squashed flat
                string cl = "";
                for (int i = 0; i < 4; i++)
                {
                    Transform[] seg = { hh.f1[i], hh.f2[i], hh.f3[i] }; float[] ln = { P1[i], P2[i], P3[i] }; string s = "";
                    for (int k = 0; k < 3; k++) { float m = 9f; for (int q = 0; q <= 6; q++) { surf.Signed(seg[k].TransformPoint(new Vector3(0, 0, ln[k] * q / 6f)), out float dd); if (dd < m) m = dd; } s += (m * 1000f).ToString("F1") + (k < 2 ? "/" : ""); }
                    cl += " " + names[i] + " " + s;
                }
                sb.AppendLine("  axis clearance mm (prox/mid/dist):" + cl);
            }
            {   // thumb axis and tube surface clearance (mm, min over samples): negative = inside the metal
                string tc = "";
                Transform[] sg = { hh.thumb, hh.thumb2 }; float[] tl = { 0.05668f, 0.045f };
                for (int k = 0; k < 2; k++) { float m = 9f; for (int q = 0; q <= 8; q++) { surf.Signed(sg[k].TransformPoint(new Vector3(0, 0, tl[k] * q / 8f)), out float dd); if (dd < m) m = dd; } tc += (m * 1000f).ToString("F1") + (k < 1 ? "/" : ""); }
                Vector3 tp0 = basePiv.InverseTransformPoint(hh.thumb.position), tp1 = basePiv.InverseTransformPoint(hh.thumb2.position), tp2 = basePiv.InverseTransformPoint(hh.thumb2.TransformPoint(new Vector3(0, 0, 0.045f)));
                sb.AppendLine("  thumb axis clearance mm (base/tip seg): " + tc + "  base " + tp0.ToString("F3") + " knuckle " + tp1.ToString("F3") + " end " + tp2.ToString("F3"));
            }
            Vector3 tt = hh.thumb2.TransformPoint(new Vector3(0, 0, 0.03f)); surf.Signed(tt, out float dt);
            sb.AppendLine("  thumb  t0 " + hh.t0.ToString("F0") + " t1 " + hh.t1.ToString("F0") + " t2 " + hh.t2.ToString("F0") + " | tip " + basePiv.InverseTransformPoint(tt).ToString("F3") + " to metal " + (dt >= 1f ? "far" : (dt * 1000f).ToString("F1") + " mm"));
        }
        return sb.ToString();
    }

    public static double MsLate, MsFix, MsLateMax, MsFixMax; public static int NLate, NFixSearch;   // cost counters (milliseconds summed over frames), read by GripTest.Bench
    void LateUpdate() { long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); LateUpdateBody(); double dt = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; MsLate += dt; if (dt > MsLateMax) MsLateMax = dt; NLate++; }
    void LateUpdateBody()
    {
        if (hR == null) return;
        bool visible = driverL != null && driverL.gameObject.activeInHierarchy;
        if (armsRoot.gameObject.activeSelf != visible) armsRoot.gameObject.SetActive(visible);
        if (!visible) return;
        if (!solved && solveStack == null && surf != null && av.SarAtRest && aimAmountZero()) { SolveAll(); if (solveStack == null) solved = true; }
        if (solveStack != null) SolveSlice();   // time-sliced hold solve (OwnHandsAsync.cs); the visible hands are posed below from the fallback holds
        bool busy = handling != null && handling(); ArmGap = busy ? ArmGapBusy : 0.0004f;   /* while the rifle is handled (reload) the forearm keeps a few mm off the metal: resting 0.4 mm off the stock, each jolt of the rifle put it 1-4 mm inside for a frame */
        hw =Mathf.MoveTowards(hw, busy ? 1f : 0f, Time.deltaTime / 0.12f);

        // right hand: always on the pistol grip, the whole time (firing, reloading, charging)
        Vector3 wR = basePiv.TransformPoint(gpR.wrist), fR = basePiv.TransformDirection(gpR.fwd).normalized, dR = basePiv.TransformDirection(gpR.dorsal).normalized;
        PlaceHand(hR, 1f, ShoulderR, wR, fR, dR);
        Pose(hR, gpR, null, 0f, 1f, true); FixArm(hR, 1f, ShoulderR, wR, fR, dR);

        // support hand: on the handguard; during a reload it follows the rifle's own reload choreography (ArtistView): to the magazine (out, to the pouch, back in), then up to the charging handle
        float wm = busy ? av.SarWm : 0f, wb = busy ? av.SarWb : 0f; Vector3 magAnchor = holder.TransformPoint(av.SarMagHandH), chAnchor = holder.TransformPoint(av.SarChargeHandH);
        if (DebugHold == 1 && av.SarMagT != null) { wm = 1f; wb = 0f; magAnchor = av.SarMagT.position; } else if (DebugHold == 2 && av.SarChargeT != null) { wm = 0f; wb = 1f; chAnchor = av.SarChargeT.position; }
        Vector3 wrist = basePiv.TransformPoint(gpL.wrist), fwd = basePiv.TransformDirection(gpL.fwd).normalized, dor = basePiv.TransformDirection(gpL.dorsal).normalized;
        // Travel between holds (0 = handguard, 1 = the magazine / the charging handle): the hand first backs off the handguard (down and to the left, the palm is under it), then travels,
        // then slides onto the new hold from the left, and only closes its fingers once it is there. Leaving is the same in reverse. Straight blending took the hand and its closing fingers through the rifle.
        Vector3 vMid = basePiv.TransformVector(new Vector3(-0.08f, -0.03f, 0f)), vMidC = basePiv.TransformVector(MidC), vGuard = basePiv.TransformVector(new Vector3(0f, -0.05f, 0f)), vMagIn = basePiv.TransformVector(MagIn),   /* the magazine is only 5 cm behind the pistol grip: the hand comes up from below, already shaped, and slides up the magazine */ vChIn = basePiv.TransformVector(ChIn);
        if (wm > 0.001f)
        {
            float wl = Sm(wm, 0.28f, 0.8f); Vector3 anchor = magAnchor;
            wrist = Vector3.Lerp(wrist, anchor + basePiv.TransformVector(gpMag.wrist), wl) + vGuard * (Sm(wm, 0.1f, 0.28f) * (1f - wl) * (1f - wb)) + vMagIn * ((1f - Sm(wm, MagInA, MagInB)) * wl) + vMid * (4f * wl * (1f - wl) * (1f - wb));   // the middle of the way to the magazine swings wide of the pistol grip and the firing hand
            fwd = Vector3.Slerp(fwd, basePiv.TransformDirection(gpMag.fwd).normalized, wl).normalized; dor = Vector3.Slerp(dor, basePiv.TransformDirection(gpMag.dorsal).normalized, wl);
        }
        if (wb > 0.001f)
        {
            float wl = Sm(wb, ChWlA, ChWlB); Vector3 anchor = chAnchor;
            wrist = Vector3.Lerp(wrist, anchor + basePiv.TransformVector(gpCharge.wrist), wl) + vGuard * (Sm(wb, 0.1f, 0.28f) * (1f - wl) * (1f - wm)) + vChIn * ((1f - Sm(wb, 0.8f, 1f)) * wl) + vMidC * Mathf.Min(Sm(wb, ChSwA, ChSwB), 1f - Sm(wb, ChSwC, ChSwD));   /* out to the left first, then up or down, then in: with the swing only in the middle of the trip the open fingers crossed the handguard (25 mm) */   // up to the handle round the left side of the rifle, not through it
            fwd = Vector3.Slerp(fwd, basePiv.TransformDirection(gpCharge.fwd).normalized, wl).normalized; dor = Vector3.Slerp(dor, basePiv.TransformDirection(gpCharge.dorsal).normalized, wl);
        }
        {   // a free hand keeps its wrist near straight: while it travels between holds the hand turns toward the line of its own forearm instead of keeping the hold's direction in gun space (that gave 90-130 degree wrists below the view)
            float wlm = Sm(wm, 0.28f, 0.8f), wlc = Sm(wb, 0.28f, 0.8f), free = Mathf.Clamp01(Mathf.Max(4f * wlm * (1f - wlm), 4f * wlc * (1f - wlc)))   /* not at the pouch: there the hand holds a magazine, and turning the hand would push it through the magazine */;
            if (free > 0.001f && hL.fA != null)
            {
                Vector3 fore = wrist - hL.fA.position; float lim = Mathf.Lerp(90f, WristFree, Sm(free, 0f, 0.5f))   /* not on the last stretch up to the magazine: turning the shaped hand there put it 17 mm into the magazine */, ang = fore.sqrMagnitude > 1e-6f ? Vector3.Angle(fore, fwd) : 0f;
                if (ang > lim) { Quaternion q = Quaternion.AngleAxis(ang - lim, Vector3.Cross(fwd, fore).normalized); fwd = (q * fwd).normalized; dor = q * dor; }
            }
        }
        PlaceHand(hL, -1f, ShoulderL, wrist, fwd, dor);
        Pose(hL, gpL, wb > wm ? gpCharge : gpMag, Mathf.Max(Sm(wm, MagCloseA, MagCloseB), Sm(wb, ChCloseA, ChCloseB)), -1f, false);   /* magazine: the fingers finish closing as the hand arrives (the magazine is curved, a fully closed hand cannot slide up it) */   // the claw for the charging handle is formed before the hand slides onto it (there is no room to open the fingers under the sight housing)
        {   // the hand opens as it lets go and stays open while it travels (fingers hooked round the handguard, the magazine or the handle cannot be dragged off sideways)
            float open = Mathf.Max(Sm(wm, 0f, 0.25f) * (1f - Sm(wm, 0.45f, 0.7f)), Sm(wb, 0f, 0.25f) * (1f - Sm(wb, ChOpenA, ChOpenB)));   /* at the handguard the fingers uncurl in place first (they hook over its bulge), then the hand drops away; coming back is the reverse */
            if (wm > wb && wm > 0.001f && gpMag.th.Length > 3 && gpL.th.Length > 3) { float tb = Sm(wm, 0.3f, 0.6f); hL.t0 = Mathf.Lerp(gpL.th[0], gpMag.th[0], tb); hL.t1 = Mathf.Lerp(gpL.th[1], gpMag.th[1], tb); hL.t2 = Mathf.Lerp(gpL.th[2], gpMag.th[2], tb); hL.t3 = Mathf.Lerp(gpL.th[3], gpMag.th[3], tb); open *= 1f - tb; hL.Apply(); }   // the thumb turns to its place beside the magazine before the hand comes up under it (in its handguard pose it points into the magazine base)
            {   // the thumb's handguard pose lies tucked against the side of the handguard: it is only taken while the hand is seated there. As soon as the hand lets go (and until it is back) the thumb is held open, away from the metal (dragged along tucked it cut 5-17 mm into the handguard)
                float thO = Mathf.Max(Sm(wm, 0f, ThOpenAt), Sm(wb, 0f, ThOpenAt));
                if (thO > 0.001f && gpL.th.Length > 3) { float wL = (wm > wb && wm > 0.001f) ? 1f - Sm(wm, 0.3f, 0.6f) : 1f - Mathf.Max(Sm(wm, MagCloseA, MagCloseB), Sm(wb, ChCloseA, ChCloseB)), k = wL * thO; hL.t0 += k * (ThOpenL[0] - gpL.th[0]); hL.t1 += k * (ThOpenL[1] - gpL.th[1]); hL.t2 += k * (ThOpenL[2] - gpL.th[2]); hL.t3 += k * (ThOpenL[3] - gpL.th[3]); hL.Apply(); }
            }
            if (open > 0.001f) { for (int i = 0; i < 4; i++) { hL.mcp[i] = Mathf.Lerp(hL.mcp[i], 18f, open);   /* next to the magazine the fingers only half open: the firing forearm is right beside it */ hL.pip[i] = Mathf.Lerp(hL.pip[i], 22f, open); hL.dip[i] = Mathf.Lerp(hL.dip[i], 12f, open); } hL.Apply(); }   /* the travel pose of the thumb is ThOpenL (above): the old extra opening was tuned for an older thumb hold */
        }
        { float lg = busy ? av.SarLetGo : 0f; if (lg > 0.001f) { for (int i = 0; i < 4; i++) { hL.mcp[i] = Mathf.Lerp(hL.mcp[i], Mathf.Min(hL.mcp[i], 18f), lg); hL.pip[i] = Mathf.Lerp(hL.pip[i], Mathf.Min(hL.pip[i], 22f), lg); hL.dip[i] = Mathf.Lerp(hL.dip[i], Mathf.Min(hL.dip[i], 12f), lg);   /* only ever opens: a knuckle that is straighter than the open pose (little finger, 9 deg) was bent INTO the magazine, 10.6 mm */ } hL.Apply(); } }   // letting the empty magazine drop: the fingers open first
        FixArm(hL, -1f, ShoulderL, wrist, fwd, dor);
        ConformBoth();
        if (TraceOn && Time.time - traceT >= 0.1f) { traceT = Time.time; if (TraceCap != "" && TraceMin(hL).Contains(TraceCap)) { TraceCap = ""; TraceLog += "CAPTURED " + HoldScan.Capture() + " ;"; } TraceLog += Time.time.ToString("F2") + " R " + TraceMin(hR) + " L " + TraceMin(hL) + " Lroll " + hL.roll.ToString("F0") + " Lauto " + hL.autoRoll.ToString("F0") + " Lwrist " + Vector3.Angle(hL.palm.forward, (hL.palm.position - hL.palm.forward * 0.05f) - hL.fA.position).ToString("F0") + " | fixR roll " + hR.roll.ToString("F0") + " auto " + hR.autoRoll.ToString("F0") + " sx " + hR.sx.ToString("F2") + " best " + hR.fixBestD.ToString("F2") + " it " + hR.fixIter + " cool " + hR.fixCool + " act " + hR.fixActive + " ;"; }
    }
    // test hook (GripShots/fix/trace.sh): the shown skin's deepest point inside the gun per hand (mm, 0 = clear), arm separately, and the arm's depth inside the body
    public static bool TraceOn; public static string TraceLog = "", TraceCap = ""; float traceT;
    public Vector3 HandPos(int w) { var h = w == 0 ? hR : hL; return h.f1[1].position; }   /* test hook (GripShots/fix/close.sh): the middle knuckle, to aim a close-up camera */
    public string TraceBoth() { var a = UnityEngine.Object.FindAnyObjectByType<ArtistView>(); return "wm " + a.SarWm.ToString("F2") + " wb " + a.SarWb.ToString("F2") + " L " + TraceMin(hL) + " R " + TraceMin(hR); }   // test hook: both hands at the current (frozen) reload frame
    // test hook: which straight way in to the magazine (or the charging handle) keeps the shaped support hand out of the metal. Run frozen with the hand seated on that hold, skin correction off.
    // Tries n random offsets (gun space, m) inside the box lo..hi; the hand is placed at hold + offset * s for s = 0.15..1 and its deepest point inside anything is taken. Lists the best few.
    public string PathSearch(int which, int n, Vector3 lo, Vector3 hi, int seed = 1)
    {
        testSurfs = allSurfs(); var gp = which == 1 ? gpCharge : gpMag; Vector3 anchor = holder.TransformPoint(which == 1 ? av.SarChargeHandH : av.SarMagHandH);
        Vector3 w0 = anchor + basePiv.TransformVector(gp.wrist), f = basePiv.TransformDirection(gp.fwd).normalized, d = basePiv.TransformDirection(gp.dorsal).normalized;
        System.Func<Vector3, float> pen = o => { PlaceHand(hL, -1f, ShoulderL, w0 + basePiv.TransformVector(o), f, d); UpdateM(hL); float mn = 0f; for (int g = 0; g < 6; g++) { var l = hL.skin.byGroup[g]; for (int j = 0; j < l.Count; j += 3) { float sd = SD(VW(hL, l[j])); if (sd < mn) mn = sd; } } return -mn * 1000f; };
        float[] ss = { 0.15f, 0.3f, 0.45f, 0.6f, 0.8f, 1f }; var rnd = new System.Random(seed); var top = new List<KeyValuePair<float, string>>(); float p0 = pen(Vector3.zero);
        for (int i = 0; i < n; i++)
        {
            Vector3 o = new Vector3(Mathf.Lerp(lo.x, hi.x, (float)rnd.NextDouble()), Mathf.Lerp(lo.y, hi.y, (float)rnd.NextDouble()), Mathf.Lerp(lo.z, hi.z, (float)rnd.NextDouble())); if (o.magnitude < 0.045f) continue;
            float worst = 0f, far = 0f; string prof = ""; foreach (float u in ss) { float q = pen(o * u); if (q > worst) worst = q; if (u >= 0.8f && q > far) far = q; prof += " " + q.ToString("F1"); }
            float cost = worst + 3f * far + 10f * o.magnitude; top.Add(new KeyValuePair<float, string>(cost, string.Format(System.Globalization.CultureInfo.InvariantCulture, "worst {0:F1} off ({1:F3},{2:F3},{3:F3}) along{4}", worst, o.x, o.y, o.z, prof)));
            if (top.Count > 40) { top.Sort((x, y) => x.Key.CompareTo(y.Key)); top.RemoveRange(6, top.Count - 6); }
        }
        top.Sort((x, y) => x.Key.CompareTo(y.Key)); PlaceHand(hL, -1f, ShoulderL, w0, f, d); UpdateM(hL);
        var sb = new System.Text.StringBuilder("seated " + p0.ToString("F1") + "\n"); for (int i = 0; i < Mathf.Min(6, top.Count); i++) sb.Append(top[i].Value + "\n"); return sb.ToString();
    }
    string TraceMin(Hand h)
    {
        UpdateM(h); float hand = 0f, arm = 0f; int hg = -1; Vector3 hp = Vector3.zero, ap = Vector3.zero;
        for (int g = 0; g < 7; g++) { var list = h.skin.byGroup[g]; for (int j = 0; j < list.Count; j += 2) { Vector3 p = VW(h, list[j]); float d = SD(p); if (g == 6) { if (d < arm) { arm = d; ap = p; } } else if (d < hand) { hand = d; hg = g; hp = p; } } }
        System.Func<Vector3, string> where = p => { int si = -1; float b = 1f; for (int q = 0; q < testSurfs.Count; q++) if (testSurfs[q].NearC(p, 0.021f) && testSurfs[q].SignedNear(p, out float d) && d < b) { b = d; si = q; } Vector3 gp = basePiv.InverseTransformPoint(p) * 1000f; return "[s" + si + "/" + testSurfs.Count + " @" + gp.x.ToString("F0") + "," + gp.y.ToString("F0") + "," + gp.z.ToString("F0") + "]"; };
        return "hand " + (-hand * 1000f).ToString("F1") + (hg >= 0 ? "(g" + hg + ")" + where(hp) : "") + " arm " + (-arm * 1000f).ToString("F1") + (arm < 0f ? where(ap) : "") + " body " + (ArmBodyPen(h, h.palm.position) * 1000f).ToString("F1") + (h.conformed ? "" : " RAW");
    }

    // Rule 1 while the rifle moves (aiming, sprint carry, reload): the forearm and the palm edge are tested against the gun every frame and, if inside, the elbow is swung round the shoulder-wrist line
    // (the wrist stays where it is, so the grip is untouched) to the nearest angle that clears the metal.
    // The palm and fingers are rigid in gun space (only the forearm swings with the elbow), so their part of the score is cached while the hand pose, wrist and finger angles stay the same;
    // each frame only the forearm and upper arm (group 6) are tested again.
    public static int ArmStride = 4; public static float HandTol = 0f, ArmNear = 0.012f;
    float[] armKey = new float[40];
    float ArmScore(Hand h)
    {
        UpdateM(h); float worst = 0f, pm = 1f;
        Vector3 gp = basePiv.InverseTransformPoint(h.palm.position); Quaternion gq = CanonQ(Quaternion.Inverse(basePiv.rotation) * h.palm.rotation); int n = 0;
        var key = armKey; key[n++] = gp.x; key[n++] = gp.y; key[n++] = gp.z; key[n++] = gq.x; key[n++] = gq.y; key[n++] = gq.z; key[n++] = gq.w;
        for (int i = 0; i < 4; i++) { key[n++] = h.mcp[i]; key[n++] = h.pip[i]; key[n++] = h.dip[i]; key[n++] = h.fy[i]; }
        key[n++] = h.t0; key[n++] = h.t1; key[n++] = h.t2; key[n++] = h.t3;
        bool same = h.armCache != null && testSurfs.Count == h.armN;
        if (same) for (int i = 0; i < n; i++) if (Mathf.Abs(key[i] - h.armCache[i]) > (i < 3 ? 2e-5f : 2e-4f)) { same = false; break; }
        if (same) { worst = h.armWorst; pm = h.armPm; }
        else
        {
            for (int gi = 1; gi < ArmGroups.Length; gi++)
            {
                int g = ArmGroups[gi]; var list = h.skin.byGroup[g];
                for (int j = 0; j < list.Count; j += 4) { float d = SD(VW(h, list[j])); if (d < HandTol && HandTol - d > worst) worst = HandTol - d; if (g == 0 && d < pm) pm = d; }   /* (2026-11-14) the hand itself counts only when really inside: the fitted holds rest on the metal (0.02 mm), which kept the score at 0.38 for ever, so the arm was never 'clear' and a real forearm clip could not beat that floor */
            }
            if (h.armCache == null) h.armCache = new float[40]; System.Array.Copy(key, h.armCache, n); h.armWorst = worst; h.armPm = pm; h.armN = testSurfs.Count;
        }
        {   // every ArmStride-th arm vertex, and all of them wherever the arm is within ArmNear of the metal (2026-11-14: a 4 mm clip of four vertices at the stock in the reload fell between the samples)
            var list = h.skin.byGroup[6]; int cnt = list.Count;
            for (int j = 0; j < cnt; j += ArmStride)
            {
                float d = SD(VW(h, list[j])); if (d < ArmGap && ArmGap - d > worst) worst = ArmGap - d;
                if (d < ArmNear) for (int q = j + 1; q < j + ArmStride && q < cnt; q++) { float dq = SD(VW(h, list[q])); if (dq < ArmGap && ArmGap - dq > worst) worst = ArmGap - dq; }
            }
        }
        return worst * 1000f;   /* 1.2 mm: the fitted palm rests 0.5-0.8 mm off the metal, which with the old 0.6 mm kept the arm 'not clear' for ever (a search every 90 frames, the elbow swing never relaxed) */
    }
    public static float ArmGap = 0.0004f, ArmGapBusy = 0.004f;
    static readonly int[] ArmGroups = { 6 };
    void FixArm(Hand h, float side, Vector3 shoulderCam, Vector3 wrist, Vector3 fwd, Vector3 dor)
    {
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); FixArmBody(h, side, shoulderCam, wrist, fwd, dor); double dfx = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; MsFix += dfx; if (dfx > MsFixMax) MsFixMax = dfx;
    }
    public static bool FixDbg; public static string FixLog = "";
    void FixArmBody(Hand h, float side, Vector3 shoulderCam, Vector3 wrist, Vector3 fwd, Vector3 dor)
    {
        AutoElbow(h, side, shoulderCam, wrist, fwd, dor);   // elbow tuck / wrist angle (OwnHandsBody.cs)
        if (!solved || testSurfs.Count == 0) return;
        Vector3 d0 = dor.normalized;   // the back of the hand points away from the gun, so moving the wrist against it moves the palm onto the metal
        PlaceHand(h, side, shoulderCam, wrist - d0 * h.nudge, fwd, dor);
        float cur = ArmScore(h) + ArmBodyPen(h, wrist) * 1000f;   /* the swing that clears the rifle must not put the elbow in the chest */ if (cur <= 0.0006f)
        {   // clear: let go of the swing found earlier, a little each frame, for as long as the arm stays clear (it used to be kept for ever: after one reload the elbow stayed flared at 51 degrees)
            h.fixCool = 0; h.fixActive = false;
            if (h.roll != 0f || h.sx != 0f || h.nudge != 0f)
            {
                float r0 = h.roll, s0 = h.sx, n0 = h.nudge; h.roll = Mathf.MoveTowards(r0, 0f, 2f); h.sx = Mathf.MoveTowards(s0, 0f, 0.003f); h.nudge = Mathf.MoveTowards(n0, 0f, 0.0005f);
                PlaceHand(h, side, shoulderCam, wrist - d0 * h.nudge, fwd, dor);
                if (ArmScore(h) + ArmBodyPen(h, wrist) * 1000f > 0.0006f) { h.roll = r0; h.sx = s0; h.nudge = n0; PlaceHand(h, side, shoulderCam, wrist - d0 * h.nudge, fwd, dor); }
            }
            return;
        }
        if (h.fixCool > 0) { h.fixCool--; return; }
        // the elbow swing search is spread over frames (about 2.5 ms each): the whole search used to run inside one frame and cost 15-25 ms (a visible hitch); the hand keeps the best swing found so far meanwhile
        if (!h.fixActive) { if (TraceOn && side < 0f) TraceLog += "FIXL " + Time.time.ToString("F2") + " score " + ArmScore(h).ToString("F4") + " body " + (ArmBodyPen(h, wrist) * 1000f).ToString("F2") + " " + TraceMin(h) + " ;"; h.fixActive = true; h.fixIter = 0; h.fixR0 = h.roll; h.fixBestRoll = h.roll; h.fixBestN = h.nudge; h.fixBestSx = h.sx; h.fixBestD = cur; }
        long ts = System.Diagnostics.Stopwatch.GetTimestamp();
        while (h.fixIter < 96 && h.fixBestD > 0.0006f)
        {   // candidates in the old order: swing k = 0..15 (8 degrees each), both directions, three shoulder offsets
            int c = h.fixIter++; int k = c / 6, rem = c % 6; float sg = rem < 3 ? 1f : -1f; if (k == 0 && sg < 0f) continue;
            float sxc = (rem % 3) == 0 ? 0f : (rem % 3) == 1 ? 0.03f : 0.06f;
            float r = h.fixR0 + sg * 8f * k; h.roll = r; h.sx = sxc; PlaceHand(h, side, shoulderCam, wrist, fwd, dor); float d = ArmScore(h) + ArmBodyPen(h, wrist) * 1000f; if (FixDbg && side > 0f) FixLog += r + "/" + sxc + ":" + ArmScore(h).ToString("F2") + "+" + (ArmBodyPen(h, wrist) * 1000f).ToString("F2") + " ";
            if (d < h.fixBestD) { h.fixBestD = d; h.fixBestRoll = r; h.fixBestN = 0f; h.fixBestSx = sxc; }
            if ((System.Diagnostics.Stopwatch.GetTimestamp() - ts) * 1000.0 / System.Diagnostics.Stopwatch.Frequency > 2.5) break;
        }
        h.roll = h.fixBestRoll; h.nudge = h.fixBestN; h.sx = h.fixBestSx; PlaceHand(h, side, shoulderCam, wrist - d0 * h.nudge, fwd, dor);
        if (h.fixIter >= 96 || h.fixBestD <= 0.0006f) { h.fixActive = false; if (h.fixBestD > 0.0006f) h.fixCool = 90; }   // nothing better exists: do not search again every frame
    }
    WeaponAim aimCached;   // looked up once: this runs every frame until the holds are solved
    public static Vector3 ChIn = new Vector3(-0.035f, -0.012f, 0f);   /* from the left and slightly below (was from above-left, for the old hold over the scope) */   // where the hand stands off from the charging handle before sliding onto it (gun space, metres)
    static float Sm(float x, float a, float b) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
    bool aimAmountZero() { if (aimCached == null) aimCached = UnityEngine.Object.FindAnyObjectByType<WeaponAim>(); var w = aimCached; return w == null || w.AimAmount < 0.01f; }

    // Solves every hold once, when the rifle is first shown: firing grip, support hold, support hand on the magazine, support hand on the charging handle.
    [Serializable] class SolvedHold { public float[] wrist, fwd, dorsal, mcp, pip, dip, fy, th; }
    [Serializable] class SolvedFile { public int tri; public SolvedHold r, l, mag, charge; }
    static SolvedHold Pack(GripPose g) { return new SolvedHold { wrist = new[] { g.wrist.x, g.wrist.y, g.wrist.z }, fwd = new[] { g.fwd.x, g.fwd.y, g.fwd.z }, dorsal = new[] { g.dorsal.x, g.dorsal.y, g.dorsal.z }, mcp = g.mcp, pip = g.pip, dip = g.dip, fy = g.fy, th = g.th }; }
    static void Unpack(SolvedHold h, GripPose g) { g.wrist = new Vector3(h.wrist[0], h.wrist[1], h.wrist[2]); g.fwd = new Vector3(h.fwd[0], h.fwd[1], h.fwd[2]); g.dorsal = new Vector3(h.dorsal[0], h.dorsal[1], h.dorsal[2]); g.mcp = h.mcp; g.pip = h.pip; g.dip = h.dip; g.fy = h.fy; g.th = h.th; }
    // the solved holds are stored in Resources/SarHoldSolved.json (written by the editor after a solve, valid for this exact gun mesh); delete the file to solve again
    bool LoadSolved()
    {
        var ta = TestNoCache ? null : Resources.Load<TextAsset>("SarHoldSolved"); if (ta == null) return false;
        var f = JsonUtility.FromJson<SolvedFile>(ta.text); if (f == null || f.r == null || Mathf.Abs(f.tri - surf.TriCount) > 16) return false;   // (the CAD mesh count wobbles by a couple of triangles between sessions)
        Unpack(f.r, gpR); Unpack(f.l, gpL); Unpack(f.mag, gpMag); Unpack(f.charge, gpCharge); return true;
    }
    void SaveSolved()
    {
#if UNITY_EDITOR
        var f = new SolvedFile { tri = surf.TriCount, r = Pack(gpR), l = Pack(gpL), mag = Pack(gpMag), charge = Pack(gpCharge) };
        if (TestNoCache) { System.IO.File.WriteAllText("GripShots/fix/" + TestTag + "_Solved.json", JsonUtility.ToJson(f)); return; }
        System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "Resources", "SarHoldSolved.json"), JsonUtility.ToJson(f));
        UnityEditor.AssetDatabase.Refresh();
#endif
    }
    // the contact refinement of the hand-posed right grip takes about a minute, so its result is stored (Resources/SarHoldRefined.json, valid for this gun mesh and this SarHold.Firing pose); delete the file to refine again
    [Serializable] class RefinedFile { public int tri, sig; public SolvedHold r, l, mag, charge; }
    public static int DebugHold;   // test switch: 1 = hold the support hand on the magazine, 2 = on the charging handle (at rest position), 0 = normal
    static int PoseSig(GripPose g) { float s = g.wrist.x * 7f + g.wrist.y * 11f + g.wrist.z * 13f + g.fwd.x * 17f + g.fwd.y * 19f + g.dorsal.x * 23f + g.dorsal.y * 29f; foreach (var a in new[] { g.mcp, g.pip, g.dip, g.fy, g.th }) for (int i = 0; i < a.Length; i++) s += a[i] * (31 + i); return Mathf.RoundToInt(s * 100f); }
    const int SolverVersion = 26;   // bump when the contact solver changes so cached holds are solved again
    IEnumerator RefineRightCached()   // an iterator: the solver is time-sliced (OwnHandsAsync.cs), RunSync runs it to the end
    {
        int sig = PoseSig(gpR) + 7919 * SolverVersion; var ta = TestNoCache ? null : Resources.Load<TextAsset>("SarHoldRefined");
        int ro = RightOnly;
#if UNITY_EDITOR
        try { var rof = "GripShots/fix/rightonly.txt"; if (System.IO.File.Exists(rof)) ro = int.Parse(System.IO.File.ReadAllText(rof).Trim()); } catch { }   // statics are reset by a domain reload, so the editor tuning scripts leave the mode in this file
#endif
        if (ro > 0 && ta != null)   // fast grip tuning: keep the cached left / magazine / charging holds, take the right hold as authored in SarHold (1) or refine only it (2)
        {
            var fc = JsonUtility.FromJson<RefinedFile>(ta.text);
            if (fc != null && fc.l != null && fc.mag != null && fc.charge != null) { Unpack(fc.l, gpL); Unpack(fc.mag, gpMag); Unpack(fc.charge, gpCharge); if (ro >= 4 && fc.r != null) Unpack(fc.r, gpR); testSurfs = allSurfs(); if (ro == 2) { SolveStage = "right grip"; yield return RefineRight(); }
                if (ro == 7) gpMag = SarHold.Mag();   // 7 = the magazine hold exactly as authored in SarHold (no solver), saved with the others
                if (ro >= 4 && ro < 7)
                {   // 4 = solve only the magazine hold again, 5 = only the charging-handle hold, 6 = both (the other cached holds are kept)
                    var mtx = av.SarMagT; var ctx = av.SarChargeT;
                    if ((ro == 4 || ro == 6) && mtx != null && magSurf != null) { var tM = SarHold.Mag(); SolveStage = "magazine hold"; yield return SolveSupport(hL, tM, mtx, "magazine", new List<GunSurface> { magSurf }, new List<GunSurface>[] { null, null, null, null, allSurfs() }, null); gpMag = tM; }
                    if ((ro == 5 || ro == 6) && ctx != null && chargeSurf != null) { var tC = SarHold.Charge(); SolveStage = "charging handle hold"; yield return SolveSupport(hL, tC, ctx, "handle", null, new List<GunSurface>[] { new List<GunSurface> { chargeSurf }, new List<GunSurface> { chargeSurf }, null, null }, null); gpCharge = tC; }
                }
                RightDone = true;
#if UNITY_EDITOR
                if (ro >= 2) { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "Resources", "SarHoldRefined.json"), JsonUtility.ToJson(new RefinedFile { tri = surf.TriCount, sig = sig, r = Pack(gpR), l = Pack(gpL), mag = Pack(gpMag), charge = Pack(gpCharge) })); UnityEditor.AssetDatabase.Refresh(); }   // modes 2 and 3 keep the result as the real cache (3 = the right hold as authored, the left ones as edited in the file)
#endif
#if UNITY_EDITOR
                System.IO.File.WriteAllText("GripShots/fix/rf_done", "1");
#endif
                yield break; }
        }
        if (ta != null) { var f = JsonUtility.FromJson<RefinedFile>(ta.text); if (f != null && f.r != null && f.l != null && f.mag != null && f.charge != null && Mathf.Abs(f.tri - surf.TriCount) <= 16 && f.sig == sig) { Unpack(f.r, gpR); Unpack(f.l, gpL); Unpack(f.mag, gpMag); Unpack(f.charge, gpCharge); yield break; } }
        var tMag = SarHold.Mag(); var tCharge = SarHold.Charge(); GripPose tL = null;   // the holds are solved on copies and committed together at the end, the visible hands keep the fallback holds meanwhile   // the support holds are authored from the intent in SarHold and solved on the real surfaces below (not from the old search's result)
        SolveStage = "right grip"; yield return RefineRight(); bool ok = holdRet;
        var mt = av.SarMagT; var ct = av.SarChargeT;
        {   // support hand at rest on the handguard: palm under it, finger pads on its RIGHT face, thumb on its LEFT face (photos: kneeling and low-ready frames; the thumb side is an inference)
            tL = SarHold.Support(); SolveStage = "support hand";
            yield return SolveSupport(hL, tL, basePiv, "support", null, null, new[] { Vector3.right, Vector3.right, Vector3.right, Vector3.right, Vector3.left }); ok &= supRet;
        }
        if (mt != null && magSurf != null) { SolveStage = "magazine hold"; yield return SolveSupport(hL, tMag, mt, "magazine", new List<GunSurface> { magSurf }, new List<GunSurface>[] { null, null, null, null, allSurfs() }, null); ok &= supRet; }
        if (ct != null && chargeSurf != null) { SolveStage = "charging handle hold"; yield return SolveSupport(hL, tCharge, ct, "handle", null, new List<GunSurface>[] { new List<GunSurface> { chargeSurf }, new List<GunSurface> { chargeSurf }, null, null }, null); ok &= supRet; }
        testSurfs = allSurfs(); gpL = tL; gpMag = tMag; gpCharge = tCharge;   // commit
#if UNITY_EDITOR
        SolveLog("RefineHolds all contacts reached: " + ok);
        var rf = JsonUtility.ToJson(new RefinedFile { tri = surf.TriCount, sig = sig, r = Pack(gpR), l = Pack(gpL), mag = Pack(gpMag), charge = Pack(gpCharge) });
        if (TestNoCache) System.IO.File.WriteAllText("GripShots/fix/" + TestTag + "_Refined.json", rf);   // tests never touch the shared cache
        else { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "Resources", "SarHoldRefined.json"), rf);
        UnityEditor.AssetDatabase.Refresh(); }
#endif
    }
    // time-sliced solve (Manual holds + contact refinement): the same steps as the synchronous path below, minus the old SolveHand search whose results RefineRightCached replaces anyway;
    // the holds are committed (and cached to disk) only when the whole solve is done, until then the fallback holds are shown
    IEnumerator SolveAllCo()
    {
        bool cached = LoadSolved(); if (Manual) gpR = SarHold.Firing();
        var mt = av.SarMagT; if (mt != null) magSurf = MakeMagSurf(mt);
        yield return null;
        var ct = av.SarChargeT; if (ct != null) chargeSurf = new GunSurface(ct, ct.GetComponentsInChildren<MeshFilter>());
        testSurfs = allSurfs(); yield return null;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        yield return RefineRightCached();
        if (!cached) SaveSolved();
        SolveLog("OwnHands time-sliced solve done" + (cached ? " (from the cached solve)" : "") + " (" + sw.ElapsedMilliseconds + " ms wall)");
        solved = true; TestNoCache = false;   // (the test switch is one-shot: statics survive play sessions, other agents must get the real cache again)
    }
    void SolveAll()
    {
        if (AsyncSolve && Manual && RefineFingers) { StartSolve(SolveAllCo(), "starting"); return; }
        if (Manual && RefineFingers) { RunSync(SolveAllCo()); return; }   // synchronous run of the very same steps (tests): the old SolveHand search below only produced holds that RefineRightCached overwrites
        bool cached = LoadSolved(); if (Manual) gpR = SarHold.Firing();   // (LoadSolved overwrites gpR in place, so the hand-posed grip is rebuilt from SarHold)   // right hand: the hand-posed grip (SarHold.Firing); the other holds come from the cached solve
        if (cached) { var mt0 = av.SarMagT; if (mt0 != null) magSurf = MakeMagSurf(mt0); var ct0 = av.SarChargeT; if (ct0 != null) chargeSurf = new GunSurface(ct0, ct0.GetComponentsInChildren<MeshFilter>()); testSurfs = allSurfs(); if (Manual && RefineFingers) RunSync(RefineRightCached()); return; }
        var mt = av.SarMagT; if (mt != null) magSurf = MakeMagSurf(mt);
        var ct = av.SarChargeT; if (ct != null) chargeSurf = new GunSurface(ct, ct.GetComponentsInChildren<MeshFilter>());
        testSurfs = allSurfs();   // every gun part counts, including the seated magazine and the charging handle
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Vector3 sh; string lastFlagsR = "hand-posed"; var rR = new Cand();
        if (!Manual) { sh = SolveHand(hR, gpR, 1f, ShoulderR, basePiv.TransformPoint(gpR.wrist), basePiv.TransformDirection(gpR.fwd).normalized, basePiv.TransformDirection(gpR.dorsal).normalized, true); gpR.wrist += basePiv.InverseTransformVector(sh); rR = lastSolve; lastFlagsR = lastFlags; }
        sh = SolveHand(hL, gpL, -1f, ShoulderL, basePiv.TransformPoint(gpL.wrist), basePiv.TransformDirection(gpL.fwd).normalized, basePiv.TransformDirection(gpL.dorsal).normalized, false);
        gpL.wrist += basePiv.InverseTransformVector(sh); var rL = lastSolve;
        string fR = lastFlagsR, fL = lastFlags; string rep = "OwnHands solved: right " + rR.touching + "/6 [" + fR + "] pen " + rR.pen + ", left " + rL.touching + "/6 [" + fL + "] pen " + rL.pen;
        if (mt != null)
        {
            testSurfs = allSurfs();
            sh = SolveHand(hL, gpMag, -1f, ShoulderL, mt.position + basePiv.TransformVector(gpMag.wrist), basePiv.TransformDirection(gpMag.fwd).normalized, basePiv.TransformDirection(gpMag.dorsal).normalized, false);
            gpMag.wrist += basePiv.InverseTransformVector(sh); rep += ", magazine grip " + lastSolve.touching + "/6 [" + lastFlags + "] pen " + lastSolve.pen;
        }
        if (ct != null)
        {
            testSurfs = allSurfs();
            sh = SolveHand(hL, gpCharge, -1f, ShoulderL, ct.position + basePiv.TransformVector(gpCharge.wrist), basePiv.TransformDirection(gpCharge.fwd).normalized, basePiv.TransformDirection(gpCharge.dorsal).normalized, false);
            gpCharge.wrist += basePiv.InverseTransformVector(sh); rep += ", handle grip " + lastSolve.touching + "/6 [" + lastFlags + "] pen " + lastSolve.pen;
        }
        testSurfs = allSurfs(); if (Manual && RefineFingers) RunSync(RefineRightCached());   // contact-target polish of the right grip, and of the two support-hand holds starting from the solved ones
        SaveSolved(); TestNoCache = false;
        SolveLog(rep + " (" + sw.ElapsedMilliseconds + " ms)");
    }

    // the palm is a slab about 3 cm thick: if any point on its underside is inside the metal (or within 4 mm of it) the whole hand is moved out along the surface normal, so the fingers have
    // room to wrap instead of being blocked by the palm
    static readonly Vector3[] PalmPts = { new Vector3(0, -0.012f, 0), new Vector3(0.030f, -0.012f, 0.02f), new Vector3(-0.030f, -0.012f, 0.02f), new Vector3(0, -0.012f, 0.05f), new Vector3(0, -0.012f, -0.04f) };
    // The hand is only ever slid along its own palm normal (toward or away from the surface the palm faces), so it can never creep forward or back along the gun:
    // out if any point of the palm slab is inside or within 4 mm of the metal, in if the palm hovers up to 4.5 cm off it (at most 3 cm from where the hold put it).
    Vector3 PushOut(Vector3 wrist, Vector3 fwd, Vector3 dor)
    {
        if (surf == null || !surf.Near(wrist, 0.15f)) return wrist;
        var rot = Quaternion.LookRotation(fwd, dor); Vector3 start = wrist, away = dor;   // dor points away from the palm
        for (int it = 0; it < 10; it++)
        {
            Vector3 palm = wrist + fwd * 0.05f; float need = 0f;
            foreach (var lp in PalmPts)
                if (surf.Signed(palm + rot * lp, out float d, out Vector3 n) && d < PalmClear) need = Mathf.Max(need, (PalmClear - d) / Mathf.Max(0.3f, Vector3.Dot(n, away)));
            if (need > 0.0005f) { wrist += away * Mathf.Min(need, 0.02f); }
            else if (it < 6 && surf.Signed(palm + rot * PalmPts[0], out float d0, out Vector3 n0) && d0 > PalmClear + 0.0015f && d0 < 0.045f && Vector3.Dot(-n0, away) < -0.5f)
                wrist -= away * Mathf.Min(d0 - PalmClear, 0.02f);
            else break;
            if ((wrist - start).magnitude > 0.03f) { wrist = start + (wrist - start).normalized * 0.03f; break; }
        }
        return wrist;
    }

    void PlaceHand(Hand h, float side, Vector3 shoulderCam, Vector3 wrist, Vector3 fwd, Vector3 dorsal)
    {
        Vector3 S = cam.transform.TransformPoint(shoulderCam + new Vector3(side * h.sx, 0f, 0f));   // sx: the shoulder swings outward when the forearm cannot clear the rifle (FixArm)
        Vector3 dw = wrist - S;
        if (side > 0f && dw.magnitude < RetractAt) {   /* firing side only: that shoulder is the one braced behind the butt; on the support side it pushed the wrist to 58 deg on the way to the magazine */ S -= BodyForward() * (Sm(RetractAt - dw.magnitude, 0f, 0.10f) * RetractMax); dw = wrist - S; }   /* hand close to its own shoulder (the firing hand of a bullpup at full aim is only 32 cm from it): the shoulder blade draws back, as a real one does, which lets the forearm come in less steeply */
        if (dw.magnitude > L1 + L2 - 0.002f)
        {   // out of reach: the shoulder protracts forward (up to 10 cm, as a real shoulder girdle does) before the arm is fully straight
            Vector3 bf = BodyForward(); float reach = L1 + L2 - 0.002f, b = Vector3.Dot(dw, bf), c = dw.sqrMagnitude - reach * reach, disc = b * b - c;
            if (disc > 0f) { float t = Mathf.Clamp(b - Mathf.Sqrt(disc), 0f, 0.10f); S += bf * t; dw = wrist - S; }
        }
        float d = Mathf.Min(dw.magnitude, L1 + L2 - 0.002f); Vector3 wd = dw.normalized; S = wrist - wd * d;   // out of reach (sprint carry, aiming): the shoulder follows the hand, the wrist never leaves the grip (Rules 1 and 2 hold in every pose)
        float a = (L1 * L1 - L2 * L2 + d * d) / (2f * d), hh = Mathf.Sqrt(Mathf.Max(0f, L1 * L1 - a * a));
        Vector3 pole = Vector3.ProjectOnPlane(cam.transform.TransformDirection(new Vector3(ElbowPole.x * side, ElbowPole.y, ElbowPole.z)), wd).normalized;
        if (h.roll + h.autoRoll != 0f) pole = Quaternion.AngleAxis(h.roll + h.autoRoll, wd) * pole;   // elbow swung round the shoulder-wrist line to keep the forearm out of the gun (FixArm)
        Vector3 E = S + wd * a + pole * hh;
        h.palm.SetPositionAndRotation(wrist + fwd * 0.05f, Quaternion.LookRotation(fwd, dorsal));
        Vector3 pu = h.palm.up;
        h.uA.SetPositionAndRotation(S, Quaternion.LookRotation((E - S).normalized, pu)); h.fA.SetPositionAndRotation(E, Quaternion.LookRotation((wrist - E).normalized, pu));
    }

    // finger and thumb angles: the (solved) hold's own angles; while the support hand travels to the magazine / handle the fingers first open out flat and only close onto the new
    // object at the very end, so a closing hand never sweeps through the gun on the way
    static readonly float[] OpenM = { 12f, 12f, 12f, 12f }, OpenP = { 8f, 8f, 8f, 8f }, OpenD = { 4f, 4f, 4f, 4f };
    void Pose(Hand h, GripPose gp, GripPose to, float blend, float side, bool strong)
    {
        float k = Mathf.Clamp01(blend * 2f), j = Mathf.Clamp01(blend * 2f - 1f);
        for (int i = 0; i < 4; i++)
        {
            float m = gp.mcp[i], p = gp.pip[i], d = gp.dip[i], f = gp.fy[i];
            if (to != null && blend > 0f)
            {
                m = Mathf.Lerp(Mathf.Lerp(m, OpenM[i], k), to.mcp[i], j); p = Mathf.Lerp(Mathf.Lerp(p, OpenP[i], k), to.pip[i], j); d = Mathf.Lerp(Mathf.Lerp(d, OpenD[i], k), to.dip[i], j); f = Mathf.Lerp(f, to.fy[i], blend);
            }
            h.mcp[i] = Lim(m, strong && i == 0 ? -30f : -15f, 90f); h.pip[i] = Lim(p, 0f, 105f); h.dip[i] = Lim(d, 0f, 70f); h.fy[i] = f;   // the solver has already tested exactly these angles against the gun, so they are used as solved
        }
        float a0 = gp.th[0], a1 = gp.th[1], a2 = gp.th[2];
        if (to != null && blend > 0f) { a0 = Mathf.Lerp(a0, to.th[0], blend); a1 = Mathf.Lerp(a1, to.th[1], blend); a2 = Mathf.Lerp(a2, to.th[2], blend); }
        h.t0 = a0; h.t1 = a1; h.t2 = a2; float r0 = gp.th.Length > 3 ? gp.th[3] : 0f; if (to != null && blend > 0f) r0 = Mathf.Lerp(r0, to.th.Length > 3 ? to.th[3] : 0f, blend); h.t3 = r0;
        { float c0 = gp.th.Length > 4 ? gp.th[4] : 0f; if (to != null && blend > 0f) c0 = Mathf.Lerp(c0, to.th.Length > 4 ? to.th[4] : 0f, blend); h.cup = c0; }
        h.Apply();
    }

    static float Lim(float v, float lo, float hi) { return Mathf.Clamp(v, lo, hi); }

    // distance from the glove to the metal: all = PIP joint, middle of the middle bone, DIP joint, middle of the tip bone and the tip; pad = only the last two (where a finger should touch)
    float Dist(Hand h, int i, bool pad = false)
    {
        Vector3 p2 = h.f2[i].position, p3 = h.f3[i].position, p4 = h.f3[i].TransformPoint(new Vector3(0, 0, P3[i])); float min = 1f;
        for (int k = pad ? 3 : 0; k < 5; k++)
        {
            Vector3 p = k == 0 ? p2 : k == 1 ? (p2 + p3) * 0.5f : k == 2 ? p3 : k == 3 ? (p3 + p4) * 0.5f : p4;
            if (surf.Signed(p, out float d) && d < min) min = d;
        }
        return min;
    }

    // Contact: first back out of the metal (open the fingertip joint, then the middle joint, then the knuckle); then, for a wrapping finger, curl until the finger PAD touches the surface,
    // closing the middle and tip joints together and, if the middle joint is already against the metal, the tip joint alone, so the finger wraps round the grip instead of stopping at the first touch.
    void Refine(Hand h, int i, bool wrap)
    {
        float[] a0 = { h.mcp[i], h.pip[i], h.dip[i] };
        for (int it = 0; it < 140; it++)
        {
            float d = Dist(h, i);
            if (d < Clear - 0.0005f)
            {   // a finger may be opened at most 25 degrees (15 at the knuckle) from the grip it was authored with: past that it stays as it is and the glove just touches (a straightened finger is no longer a grip)
                if (h.dip[i] > 2f && h.dip[i] > a0[2] - 25f) h.dip[i] -= 2f;
                else if (h.pip[i] > 2f && h.pip[i] > a0[1] - 25f) { h.pip[i] -= 2f; h.dip[i] = Mathf.Min(h.dip[i], h.pip[i] + 10f); }
                else if (h.mcp[i] > -12f && h.mcp[i] > a0[0] - 15f) h.mcp[i] -= 2f;
                else break;
                h.ApplyFinger(i); Opened++; continue;
            }
            if (!wrap) break;
            float dPad = Dist(h, i, true);
            if (dPad > Clear + 0.06f || dPad <= Clear + 0.0015f) break;
            float p0 = h.pip[i], q0 = h.dip[i];
            if (h.pip[i] < 100f) { h.pip[i] += 2f; h.dip[i] = Mathf.Min(70f, Mathf.Min(h.dip[i] + 1.4f, h.pip[i] + 10f)); h.ApplyFinger(i); if (Dist(h, i) < Clear - 0.0005f) { h.pip[i] = p0; h.dip[i] = q0; h.ApplyFinger(i); } else { Closed++; continue; } }
            if (h.dip[i] < Mathf.Min(70f, h.pip[i] + 10f) - 2f) { h.dip[i] += 3f; h.ApplyFinger(i); if (Dist(h, i) < Clear - 0.0005f) { h.dip[i] = q0; h.ApplyFinger(i); break; } Closed++; continue; }
            break;
        }
    }
}
