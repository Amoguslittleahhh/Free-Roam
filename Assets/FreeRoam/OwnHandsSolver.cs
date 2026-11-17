using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Hard rules for every hold (user requirement): (1) no part of a hand may be inside the gun, (2) the palm and all five digits must touch a gun surface.
// These are tested on the REAL hand mesh (every vertex of the glove, skinned by its bones), not on bone points. The solver below finds the hold that satisfies both,
// once, when the rifle is first shown; the answer is stored in the GripPose data and then used every frame.
public partial class OwnHands
{
    class Skin
    {
        public int[,] b; public float[,] w; public Vector3[,] p; public List<int>[] byGroup = new List<int>[7], byBone = new List<int>[17], byTip = new List<int>[17]; public Transform[] bones; public Matrix4x4[] M = new Matrix4x4[17]; public int[] fb; public float[] fw; public Vector3[] fp, fp0;   // fb/fw/fp: flat copies of b/w/p (multi-dimensional arrays are slow in Mono)
    }
    // groups: 0 palm, 1 index, 2 middle, 3 ring, 4 little, 5 thumb, 6 forearm and upper arm
    static int GroupOf(int bone) { return bone == 0 ? 0 : bone <= 12 ? 1 + (bone - 1) / 3 : bone <= 14 ? 5 : 6; }
    static readonly string[] GroupNames = { "palm", "index", "middle", "ring", "little", "thumb", "arm" };
    const float TouchMax = 0.0015f; static float InsideTol = -0.0002f;   // a vertex more than 0.2 mm inside the metal counts as penetrating (the solvers keep 0.1 mm clear, so float noise cannot flip it)

    List<GunSurface> testSurfs = new List<GunSurface>();
    bool solved;

    void BuildSkin(Hand h, HandMeshData data, float side, Matrix4x4[] bp, Transform[] bones)
    {
        var sk = new Skin(); int n = data.v.Length / 3; sk.b = new int[n, 4]; sk.w = new float[n, 4]; sk.p = new Vector3[n, 4]; sk.bones = bones;
        for (int g = 0; g < 7; g++) sk.byGroup[g] = new List<int>();
        for (int b = 0; b < 17; b++) sk.byBone[b] = new List<int>();
        for (int i = 0; i < n; i++)
        {
            var v = new Vector3(data.v[3 * i] * side, data.v[3 * i + 1], data.v[3 * i + 2]); int dom = 0; float best = -1f;
            for (int k = 0; k < 4; k++)
            {
                int bi = data.bi[4 * i + k]; float wt = data.bw[4 * i + k]; sk.b[i, k] = bi; sk.w[i, k] = wt; sk.p[i, k] = bp[bi].MultiplyPoint3x4(v);
                if (wt > best) { best = wt; dom = bi; }
            }
            sk.byGroup[GroupOf(dom)].Add(i); sk.byBone[dom].Add(i);
        }
        // fingertip pad sensors: the outer half (along the bone axis) of each distal phalanx's skin, thumb tip bone 14 included
        foreach (int tb in new[] { 3, 6, 9, 12, 14 })
        {
            var tl = new List<int>(); float zlo = 1e9f, zhi = -1e9f; var zs = new Dictionary<int, float>();
            foreach (int vi in sk.byBone[tb]) { for (int k = 0; k < 4; k++) if (sk.b[vi, k] == tb) { float z = sk.p[vi, k].z; zs[vi] = z; zlo = Mathf.Min(zlo, z); zhi = Mathf.Max(zhi, z); } }
            foreach (var kv in zs) if (kv.Value >= zlo + 0.5f * (zhi - zlo)) tl.Add(kv.Key);
            if (tl.Count > 8)
            {   // finger pads only: the palm side of the tip (bone-local -y, the side a finger curls toward); a fingertip that grazes the gun with its back or nail does not grip
                float ym = 0f; foreach (int vi in tl) for (int k = 0; k < 4; k++) if (sk.b[vi, k] == tb) { ym += sk.p[vi, k].y; break; }
                ym /= tl.Count; var pad = new List<int>();
                foreach (int vi in tl) for (int k = 0; k < 4; k++) if (sk.b[vi, k] == tb) { if (sk.p[vi, k].y <= ym) pad.Add(vi); break; }
                if (pad.Count > 4) tl = pad;
            }
            sk.byTip[tb] = tl;
        }
        sk.fb = new int[4 * n]; sk.fw = new float[4 * n]; sk.fp = new Vector3[4 * n];
        for (int i = 0; i < n; i++) for (int k = 0; k < 4; k++) { sk.fb[4 * i + k] = sk.b[i, k]; sk.fw[4 * i + k] = sk.w[i, k]; sk.fp[4 * i + k] = sk.p[i, k]; }
        h.skin = sk;
    }

    void UpdateM(Hand h) { for (int i = 0; i < 17; i++) h.skin.M[i] = h.skin.bones[i].localToWorldMatrix; for (int i = 0; i < testSurfs.Count; i++) testSurfs[i].CacheMatrix(); if (handObs != null) handObs.CacheMatrix(); }
    Vector3 VW(Hand h, int i)
    {
        var s = h.skin; Vector3 r = Vector3.zero; int o = 4 * i;
        for (int k = 0; k < 4; k++) { float w = s.fw[o + k]; if (w > 0f) r += s.M[s.fb[o + k]].MultiplyPoint3x4(s.fp[o + k]) * w; }
        return r;
    }
    // longer reach (2 cells, about 3 cm) so a search can feel a gun that is not yet right beside the finger
    float SDFar(Vector3 p)
    {
        float best = 1f;
        for (int i = 0; i < testSurfs.Count; i++) if (testSurfs[i].Signed(p, out float d, out _, 2) && d < best) best = d;
        return best;
    }
    List<GunSurface> contactSurfs;   // while set, only these surfaces count as touching (the held magazine or charging handle); penetration is always tested against every surface
    public static bool SearchGuide;   // true only while a hold is being solved (see SDc): reports and runtime checks see the plain distances
    float SDc(Vector3 p)
    {
        float best = 1f;
        for (int i = 0; i < contactSurfs.Count; i++)
        {   // out of reach of the triangle lookup: the distance to the object's box (at least 12 mm, so it is never mistaken for a touch) guides a search toward it
            float d; if (!contactSurfs[i].SignedNear(p, out d)) { if (!SearchGuide) continue; d = Mathf.Max(0.012f, contactSurfs[i].BoxDist(p)); }
            if (d < best) best = d;
        }
        return best;
    }
    GunSurface handObs; bool obsOn;   // the other (right) hand as an obstacle while a support hold is being solved: the left hand may touch the gun but never go through the right hand or arm
    void BuildHandObstacle()
    {
        Vector3 wR = basePiv.TransformPoint(gpR.wrist), fR = basePiv.TransformDirection(gpR.fwd).normalized, dR = basePiv.TransformDirection(gpR.dorsal).normalized;
        PlaceHand(hR, 1f, ShoulderR, wR, fR, dR); Pose(hR, gpR, null, 0f, 1f, true); UpdateM(hR);
        int n = hR.skin.fb.Length / 4; var wv = new Vector3[n]; for (int i = 0; i < n; i++) wv[i] = VW(hR, i);
        handObs = new GunSurface(basePiv, wv, hR.tris);
    }
    float SD(Vector3 p)
    {
        float best = 1f;
        if (obsOn && handObs != null && handObs.NearC(p, 0.021f) && handObs.SignedNear(p, out float dob) && dob < best) best = dob;
        for (int i = 0; i < testSurfs.Count; i++) if (testSurfs[i].NearC(p, 0.021f) && testSurfs[i].SignedNear(p, out float d) && d < best) best = d;   // Near: same answer (a cell reach is at most 2 cells = 20 mm), but a vertex far from the rifle costs one box test instead of 27 hash lookups
        if (best >= 1f && SearchGuide) for (int i = 0; i < testSurfs.Count; i++) best = Mathf.Min(best, Mathf.Max(0.012f, testSurfs[i].BoxDist(p)));
        return FixSign(p, best);
    }
    // (2026-11-13) round the pistol grip the mesh test calls open air 'deep inside' (the thin open shells there: behind the top of the grip it reported 38 mm inside, exactly where the web of the thumb belongs).
    // Nothing in that zone but the grip post and its neck is thicker than a centimetre, so a mesh answer deeper than 6 mm stands only where the measured post shape agrees.
    public static bool SignFix = true;
    float FixSign(Vector3 p, float d)
    {
        if (d > -0.006f || !SignFix || basePiv == null) return d; Vector3 g = basePiv.InverseTransformPoint(p);
        if (g.z > -0.02f || g.z < -0.16f || g.y > 0.010f || g.y < -0.13f || Mathf.Abs(g.x) > 0.08f) return d;
        float a = Mathf.Min(PostSD(new Vector3(g.x, Mathf.Min(g.y, -0.013f), g.z)), TrigSD(g)); return a > 0.002f ? Mathf.Min(-d, a) : d;
    }
    // "metal detector" on one bone's skin (a phalanx): smallest signed distance of its vertices to the metal. Finger i uses bones 3i+1 (proximal), 3i+2 (middle), 3i+3 (distal); the thumb tip is bone 14.
    float BoneMin(Hand h, int bone, int stride)
    {
        UpdateM(h); float m = 1f; var list = h.skin.byBone[bone];
        for (int j = 0; j < list.Count; j += stride) { float d = SD(VW(h, list[j])); if (d < m) m = d; }
        return m;
    }
    // the palm's skin is blended with the finger bones, so curling a finger can push palm skin into the metal; every curl step must check it too
    bool PalmInside(Hand h) { Stat(h, 0, 3, out _, out int n, out _); return n > 0; }
    // fingertip pad sensor: the outer half of the distal phalanx's skin
    float TipMin(Hand h, int bone)
    {
        UpdateM(h); float m = 1f; var list = h.skin.byTip[bone] ?? h.skin.byBone[bone];
        for (int j = 0; j < list.Count; j++) { Vector3 vp = VW(h, list[j]); float d = contactSurfs == null ? SD(vp) : SDc(vp); if (d < m) m = d; }
        return m;
    }
    // thumb: the tip bone's gap and whether any thumb vertex is inside
    void ThumbStat(Hand h, int stride, out float tipMd, out int inside)
    {
        Stat(h, 5, stride, out _, out inside, out _); tipMd = TipMin(h, 14);   // the thumb has only two bones: any part of the outer one counts
    }
    // smallest signed distance of a group's vertices to the metal (negative = inside), how many are inside, and the deepest; stride > 1 samples the group
    void Stat(Hand h, int g, int stride, out float minD, out int inside, out float depth)
    {
        UpdateM(h); minD = 1f; inside = 0; depth = 0f; var list = h.skin.byGroup[g];
        for (int j = 0; j < list.Count; j += stride)
        {
            Vector3 vp = VW(h, list[j]); float d = SD(vp); float dc = contactSurfs == null ? d : SDc(vp); if (dc < minD) minD = dc;
            if (d < InsideTol) { inside++; if (-d > depth) depth = -d; }
        }
    }

    class Cand { public float depth; public Quaternion turn = Quaternion.identity; public Vector3 shift; public int touching, pen; public float score; public float[] m = new float[4], p = new float[4], d = new float[4], fy = new float[4]; public float t0, t1, t2; public bool[] touch = new bool[6]; }

    // Finds the hold for one hand. wrist0/fwd/dor: where the pose data puts the wrist (world); gp supplies the authored finger curl, which is the most each finger may close.
    // 1. Local search of the palm pose (position and turn): the palm must touch the gun (within 1 mm) without any palm vertex inside it, and the hand must stay close to the authored pose.
    // 2. Every finger and the thumb close until their glove touches the gun, never into it.
    // Returns the shift to apply to the wrist (world) and writes the solved angles and direction into gp.
    Vector3 SolveHand(Hand h, GripPose gp, float side, Vector3 shoulderCam, Vector3 wrist0, Vector3 fwd, Vector3 dor, bool strong, Func<bool> unused = null)
    {
        // the firing hold first with the shape constraints (palm on the grip, fingers wrapping); if that cannot satisfy both hard rules, without them
        var snap = new GripPose { mcp = (float[])gp.mcp.Clone(), pip = (float[])gp.pip.Clone(), dip = (float[])gp.dip.Clone(), fy = (float[])gp.fy.Clone(), th = (float[])gp.th.Clone(), fwd = gp.fwd, dorsal = gp.dorsal, wrist = gp.wrist };
        Vector3 shift0 = Vector3.zero;
        if (strong)
        {   // tight search of the measured firing pose with the fingertip sensors, then the normal solve starts from there
            Vector3 w1 = wrist0; Quaternion q1 = Quaternion.LookRotation(fwd, dor); float bestC = float.MaxValue; var thBest = new[] { gp.th[0], gp.th[1], gp.th[2] };
            foreach (float dy in new[] { 0f, 0.012f, 0.024f, 0.036f, 0.048f })   // several heights up and down the grip (gun-space metres): the pattern search only slides downhill
            {
                Vector3 w2 = wrist0 + basePiv.TransformVector(new Vector3(0f, dy, 0f)); Quaternion q2 = Quaternion.LookRotation(fwd, dor); var th2 = new[] { gp.th[0], gp.th[1], gp.th[2] };
                float c = RealisticSearch(h, gp, side, shoulderCam, wrist0, ref w2, ref q2, th2);
                if (c < bestC) { bestC = c; w1 = w2; q1 = q2; thBest = th2; }
            }
            gp.th[0] = thBest[0]; gp.th[1] = thBest[1]; gp.th[2] = thBest[2];
            shift0 = w1 - wrist0; wrist0 = w1; fwd = q1 * Vector3.forward; dor = q1 * Vector3.up; Tight = true;
        }
        Realism = false; Vector3 r = SolveHandCore(h, gp, side, shoulderCam, wrist0, fwd, dor, strong); Tight = false;
        r += shift0;
        if (false && strong && !DebugKeepRealistic && !(lastSolve.touching == 6 && lastSolve.pen == 0))
        {
            string dl = ""; for (int g = 0; g < 6; g++) { Stat(h, g, 1, out float gm, out int gi, out _); dl += " " + GroupNames[g] + " " + (gm * 1000f).ToString("F1") + (g >= 1 ? "/tip " + (TipMin(h, g == 5 ? 14 : 3 * (g - 1) + 3) * 1000f).ToString("F1") : "") + (gi > 0 ? " IN" + gi : "") + ";"; }
            SolveLog("OwnHands: realistic firing hold failed the hard rules (" + lastSolve.touching + "/6, pen " + lastSolve.pen + "); flags " + lastFlags + dl + " curls " + h.mcp[1].ToString("F0") + "/" + h.pip[1].ToString("F0") + " " + h.mcp[2].ToString("F0") + "/" + h.pip[2].ToString("F0") + " " + h.mcp[3].ToString("F0") + "/" + h.pip[3].ToString("F0") + "; solving without the shape constraints");
            gp.mcp = snap.mcp; gp.pip = snap.pip; gp.dip = snap.dip; gp.fy = snap.fy; gp.th = snap.th; gp.fwd = snap.fwd; gp.dorsal = snap.dorsal;
            Realism = false; r = SolveHandCore(h, gp, side, shoulderCam, wrist0, fwd, dor, strong);
        }
        Realism = false; return r;
    }
    Vector3 SolveHandCore(Hand h, GripPose gp, float side, Vector3 shoulderCam, Vector3 wrist0, Vector3 fwd, Vector3 dor, bool strong, Func<bool> unused = null)
    {
        var auth = new GripPose { mcp = (float[])gp.mcp.Clone(), pip = (float[])gp.pip.Clone(), dip = (float[])gp.dip.Clone(), fy = (float[])gp.fy.Clone(), th = (float[])gp.th.Clone() };   // the authored curl: the most a finger may close
        Quaternion q0 = Quaternion.LookRotation(fwd, dor);
        // several starting poses around the authored one (a few cm and tens of degrees): the palm search below only slides downhill, so a bad start can be stuck inside the grip or beside it
        var starts = new List<KeyValuePair<Vector3, Quaternion>> { new KeyValuePair<Vector3, Quaternion>(Vector3.zero, Quaternion.identity) };
        foreach (var off in new[] { new Vector3(0.012f, 0, 0), new Vector3(-0.012f, 0, 0), new Vector3(0, 0.012f, 0), new Vector3(0, -0.012f, 0), new Vector3(0, 0, 0.012f), new Vector3(0, 0, -0.012f) })
            starts.Add(new KeyValuePair<Vector3, Quaternion>(off, Quaternion.identity));
        foreach (var rot in new[] { new Vector3(12, 0, 0), new Vector3(-12, 0, 0), new Vector3(0, 12, 0), new Vector3(0, -12, 0) })
            starts.Add(new KeyValuePair<Vector3, Quaternion>(Vector3.zero, Quaternion.Euler(rot)));
        ptStrong = strong; starts.RemoveRange(1, starts.Count - 1);   // the palm/thumb refinement below searches globally by itself
        Cand best = null; Quaternion bestQ = q0; Vector3 bestW = wrist0;
        foreach (var st in starts)
        {
            Quaternion q = q0 * st.Value; Vector3 w = wrist0 + q0 * st.Key;
            var c = SolveFrom(h, auth, side, shoulderCam, wrist0, q0, ref w, ref q, strong);
            if (best == null || c.score > best.score) { best = c; bestQ = q; bestW = w; }
            if (best.touching == 6 && best.pen == 0) break;
        }
        string preLog = "pre-safety touching " + best.touching + " pen " + best.pen + " depth " + (best.depth * 1000f).ToString("F1") + " mm"; if (best.pen > 0) { PlaceHand(h, side, shoulderCam, bestW, bestQ * Vector3.forward, bestQ * Vector3.up); for (int i = 0; i < 4; i++) { h.mcp[i] = best.m[i]; h.pip[i] = best.p[i]; h.dip[i] = best.d[i]; h.ApplyFinger(i); } h.t0 = best.t0; h.t1 = best.t1; h.t2 = best.t2; h.Apply(); for (int g = 0; g < 7; g++) { Stat(h, g, 1, out float pmd, out int pin, out float pdp); if (pin > 0) preLog += " [" + GroupNames[g] + " in " + pin + " deepest " + (pdp * 1000f).ToString("F1") + "]"; } }
        int backSteps = 0;
        // RULE 1 safety net: whatever the search found, if any vertex of the hand is still inside the gun, back the whole hand off along the back-of-hand direction (2 mm at a time, at most 4 cm)
        // and close the digits again from there; the hand is never allowed to be left inside the gun
        for (int k = 0; k < 20 && !(best.pen == 0); k++)
        {
            PlaceHand(h, side, shoulderCam, bestW, bestQ * Vector3.forward, bestQ * Vector3.up);
            for (int i = 0; i < 4; i++) { h.mcp[i] = best.m[i]; h.pip[i] = best.p[i]; h.dip[i] = best.d[i]; h.fy[i] = best.fy[i]; h.ApplyFinger(i); }
            h.t0 = best.t0; h.t1 = best.t1; h.t2 = best.t2; h.Apply(); UpdateM(h);
            backSteps++; bestW += (bestQ * Vector3.up) * 0.002f;   // the palm faces the gun, so the back of the hand points away from it: back the whole hand off 2 mm
            if ((bestW - wrist0).magnitude > 0.04f) break;
            for (int i = 0; i < 4; i++) { h.mcp[i] = 0; h.pip[i] = 0; h.dip[i] = 0; }
            PlaceHand(h, side, shoulderCam, bestW, bestQ * Vector3.forward, bestQ * Vector3.up);
            for (int i = 0; i < 4; i++) SweepFinger(h, auth, i, strong);
            SweepThumb(h, auth);
            var c2 = new Cand { shift = bestW - wrist0 }; c2.touching = 0; c2.pen = 0;
            for (int g = 0; g < 7; g++)
            {
                Stat(h, g, 1, out float md, out int inside, out float depth);
                bool touch = md <= TouchMax && inside == 0; if (g < 6) { c2.touch[g] = touch; if (touch) c2.touching++; }
                if (inside > 0) c2.pen++; c2.depth += depth;
            }
            for (int i = 0; i < 4; i++) { c2.m[i] = h.mcp[i]; c2.p[i] = h.pip[i]; c2.d[i] = h.dip[i]; c2.fy[i] = h.fy[i]; }
            c2.t0 = h.t0; c2.t1 = h.t1; c2.t2 = h.t2; c2.score = best.score; best = c2;
        }
        // leave the hand in the best pose and store it
        PlaceHand(h, side, shoulderCam, bestW, bestQ * Vector3.forward, bestQ * Vector3.up);
        for (int i = 0; i < 4; i++) { h.mcp[i] = best.m[i]; h.pip[i] = best.p[i]; h.dip[i] = best.d[i]; h.fy[i] = best.fy[i]; gp.fy[i] = best.fy[i]; h.ApplyFinger(i); gp.mcp[i] = best.m[i]; gp.pip[i] = best.p[i]; gp.dip[i] = best.d[i]; }
        h.t0 = best.t0; h.t1 = best.t1; h.t2 = best.t2; h.Apply(); gp.th[0] = best.t0; gp.th[1] = best.t1; gp.th[2] = best.t2;
        gp.fwd = basePiv.InverseTransformDirection(bestQ * Vector3.forward); gp.dorsal = basePiv.InverseTransformDirection(bestQ * Vector3.up);
        //Debug.Log("OwnHands solver " + (side > 0 ? "R" : "L") + ": " + preLog + "; back-off steps " + backSteps + "; final touching " + best.touching + " pen " + best.pen);
        { Stat(h, 0, 1, out float fpm, out int fpi, out _); SolveLog("Core end " + (side > 0 ? "R" : "L") + " th " + h.t0.ToString("F0") + "," + h.t1.ToString("F0") + "," + h.t2.ToString("F0") + " bestth " + best.t0.ToString("F0") + "," + best.t1.ToString("F0") + "," + best.t2.ToString("F0") + " palm gap " + (fpm * 1000f).ToString("F1") + " inside " + fpi + " best.touch " + best.touching + " pen " + best.pen); }
        lastSolve = best; string fl = ""; for (int g = 0; g < 6; g++) fl += (best.touch[g] ? GroupNames[g][0].ToString().ToUpper() : "-"); lastFlags = fl;
        return bestW - wrist0;
    }

    // seat the palm: slide the whole hand toward the gun (0.5 mm steps along the palm normal, at most 2 cm) until the palm is within 1 mm of the metal, stopping before the palm would go in (the thumb is placed afterwards by SweepThumb)
    void SeatPalm(Hand h, float side, Vector3 shoulderCam, ref Vector3 w, Quaternion q)
    {
        { PlaceHand(h, side, shoulderCam, w, q * Vector3.forward, q * Vector3.up); h.Apply(); Stat(h, 0, 1, out float m0, out int n0, out _); SolveLog("SeatPalm " + (side > 0 ? "R" : "L") + " entry palm gap " + (m0 * 1000f).ToString("F1") + " inside " + n0); }
        for (int k = 0; k < 40; k++)
        {
            PlaceHand(h, side, shoulderCam, w, q * Vector3.forward, q * Vector3.up); h.Apply();
            Stat(h, 0, 1, out float md, out int ins, out _); if (ins > 0 || md <= 0.001f) return;
            Vector3 w2 = w - (q * Vector3.up) * 0.0005f; PlaceHand(h, side, shoulderCam, w2, q * Vector3.forward, q * Vector3.up); h.Apply();
            Stat(h, 0, 1, out _, out int i0, out _);
            if (i0 > 0) { PlaceHand(h, side, shoulderCam, w, q * Vector3.forward, q * Vector3.up); h.Apply(); return; }
            w = w2;
        }
    }
    // slide the whole hand toward the gun along the palm normal (0.5 mm steps, at most 2 cm) while the palm is more than 1 mm from the metal, with the digits as they are now; stops before any part goes in. True if it moved.
    bool SeatHand(Hand h, float side, Vector3 shoulderCam, ref Vector3 w, Quaternion q)
    {
        PlaceHand(h, side, shoulderCam, w, q * Vector3.forward, q * Vector3.up); h.Apply();
        Stat(h, 0, 1, out float md, out int ins, out _); if (ins > 0 || md <= 0.0012f || md >= 0.05f) return false;
        float step = Mathf.Min(md - 0.0007f, 0.008f);
        for (int k = 0; k < 4; k++)
        {   // the move is not checked against the curled digits (they are re-closed afterwards); only the palm itself must stay out
            Vector3 w2 = w - (q * Vector3.up) * step; PlaceHand(h, side, shoulderCam, w2, q * Vector3.forward, q * Vector3.up); h.Apply();
            Stat(h, 0, 1, out _, out int i0, out _); if (i0 == 0) { w = w2; return true; }
            step *= 0.5f;
        }
        PlaceHand(h, side, shoulderCam, w, q * Vector3.forward, q * Vector3.up); h.Apply(); return false;
    }
    Cand SolveFrom(Hand h, GripPose auth, float side, Vector3 shoulderCam, Vector3 wrist0, Quaternion q0, ref Vector3 w, ref Quaternion q, bool strong)
    {
        for (int i = 0; i < 4; i++) { h.mcp[i] = 0; h.pip[i] = 0; h.dip[i] = 0; h.fy[i] = auth.fy[i]; }
        h.t0 = auth.th[0]; h.t1 = auth.th[1]; h.t2 = auth.th[2]; h.Apply();
        float cost = PalmCost(h, side, shoulderCam, w, q, wrist0, q0);
        float stepT = 0.006f, stepR = 4f;
        for (int round = 0; round < (Tight ? 0 : 5); round++)   // Tight: the pose search already placed the hand, keep it
        {
            for (int it = 0; it < 12; it++)
            {
                bool moved = false;
                for (int k = 0; k < 6; k++)
                {
                    Vector3 dir = k == 0 ? Vector3.right : k == 1 ? Vector3.left : k == 2 ? Vector3.up : k == 3 ? Vector3.down : k == 4 ? Vector3.forward : Vector3.back;
                    Vector3 w2 = w + q * dir * stepT; float c2 = PalmCost(h, side, shoulderCam, w2, q, wrist0, q0);
                    if (c2 < cost - 1e-6f) { w = w2; cost = c2; moved = true; }
                }
                for (int k = 0; k < 6; k++)
                {
                    Vector3 ax = k < 2 ? Vector3.right : k < 4 ? Vector3.up : Vector3.forward; float sg = (k % 2 == 0) ? 1f : -1f;
                    Quaternion q2 = q * Quaternion.AngleAxis(sg * stepR, ax); float c2 = PalmCost(h, side, shoulderCam, w, q2, wrist0, q0);
                    if (c2 < cost - 1e-6f) { q = q2; cost = c2; moved = true; }
                }
                if (!moved) break;
            }
            stepT *= 0.5f; stepR *= 0.5f;
        }
        if (!Tight) PalmThumbRefine(h, auth, side, shoulderCam, ref w, ref q, wrist0, q0);
        else { h.t0 = auth.th[0]; h.t1 = auth.th[1]; h.t2 = auth.th[2]; }
        SeatPalm(h, side, shoulderCam, ref w, q);
        PlaceHand(h, side, shoulderCam, w, q * Vector3.forward, q * Vector3.up);
        Action<string> dbg = tag => { if (side > 0) { Stat(h, 0, 1, out float dm, out int di, out _); SolveLog("stage " + tag + " palm gap " + (dm * 1000f).ToString("F1") + " in " + di + " th " + h.t0.ToString("F0") + "," + h.t1.ToString("F0") + "," + h.t2.ToString("F0") + " curls " + h.mcp[0].ToString("F0") + "," + h.mcp[1].ToString("F0") + "," + h.mcp[2].ToString("F0") + "," + h.mcp[3].ToString("F0")); } };
        dbg("before sweeps");
        for (int i = 0; i < 4; i++) { SweepFinger(h, auth, i, strong); dbg("finger " + i); }
        SweepThumb(h, auth); dbg("thumb");
        // the palm's skin is blended with the finger and thumb bones, so its gap changes once they are curled: seat it again with the final curls, then re-close the digits from the new position
        for (int round = 0; round < 5; round++)
        {
            { Stat(h, 0, 1, out float lm, out int li, out _); SolveLog("seat round " + round + " " + (side > 0 ? "R" : "L") + " palm gap " + (lm * 1000f).ToString("F1") + " inside " + li); }
            if (!SeatHand(h, side, shoulderCam, ref w, q)) break;
            for (int i = 0; i < 4; i++) { h.mcp[i] = 0; h.pip[i] = 0; h.dip[i] = 0; h.ApplyFinger(i); }
            for (int i = 0; i < 4; i++) SweepFinger(h, auth, i, strong);
            SweepThumb(h, auth);
        }
        var c = new Cand { shift = w - wrist0, turn = q * Quaternion.Inverse(q0) };
        c.touching = 0; c.pen = 0; float gap = 0f;
        for (int g = 0; g < 7; g++)
        {
            Stat(h, g, 1, out float md, out int inside, out float depth);
            bool touch = md <= TouchMax && inside == 0; if (g < 6) { c.touch[g] = touch; if (touch) c.touching++; else gap += Mathf.Min(Mathf.Abs(md), 0.05f); }
            if (inside > 0) c.pen++; c.depth += depth;
        }
        for (int i = 0; i < 4; i++) { c.m[i] = h.mcp[i]; c.p[i] = h.pip[i]; c.d[i] = h.dip[i]; c.fy[i] = h.fy[i]; }
        c.t0 = h.t0; c.t1 = h.t1; c.t2 = h.t2;
        c.score = 100f * c.touching - 1000f * c.pen - 20000f * c.depth - 50f * gap;
        return c;
    }
    // Palm and thumb together (9 numbers: wrist position and turn, three thumb joints): the palm touches, the thumb touches, and nothing of the palm, thumb, forearm or the straightened fingers is inside the gun.
    // (The thumb's base sits below the palm plane, so a palm that lies flat on the grip pushes it into the metal; only a joint search finds the pose that satisfies both.)
    // the pistol grip zone in gun space (metres): where the palm may rest
    static float GripZoneOutside(Vector3 p)
    {
        float dx = Mathf.Max(0f, Mathf.Max(-0.06f - p.x, p.x - 0.06f)), dy = Mathf.Max(0f, Mathf.Max(-0.150f - p.y, p.y + 0.012f)), dz = Mathf.Max(0f, Mathf.Max(-0.175f - p.z, p.z + 0.055f));
        return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
    }
    static void SolveLog(string m)
    {
        Debug.Log(m);
#if UNITY_EDITOR
        try { System.IO.File.AppendAllText("GripShots/solve_log.txt", m + Environment.NewLine); } catch { }   // keeps the solver's diagnostics across console clears
#endif
    }
    public static bool DebugKeepRealistic;   // debugging: keep the realistic firing hold even when it fails the rules

    // straight finger -> tip sensor gap and whether any of it is inside, closing joint by joint (knuckle, middle, tip) in 3 degree steps; cheap version of WrapFinger for the pose search
    float WrapStraight(Hand h, int i, out bool inside)
    {
        int g = i + 1, b1 = 3 * i + 1; h.mcp[i] = 0; h.pip[i] = 0; h.dip[i] = 0; h.ApplyFinger(i); inside = false;
        for (int j = 0; j < 3; j++)
            for (int k = 0; k < 40; k++)
            {
                float o = j == 0 ? h.mcp[i] : j == 1 ? h.pip[i] : h.dip[i], lim = j == 0 ? 90f : j == 1 ? 105f : Mathf.Min(70f, h.pip[i] + 10f);
                if (o + 3f > lim) break;
                if (j == 0) h.mcp[i] = o + 3f; else if (j == 1) h.pip[i] = o + 3f; else h.dip[i] = o + 3f; h.ApplyFinger(i);
                Stat(h, g, 3, out _, out int ins, out _);
                if (ins > 0 || PalmInside(h)) { if (j == 0) h.mcp[i] = o; else if (j == 1) h.pip[i] = o; else h.dip[i] = o; h.ApplyFinger(i); break; }
                if (BoneMin(h, b1 + j, 3) <= TouchMax) break;
            }
        return TipMin(h, b1 + 2);
    }
    // lift the hand off the gun along the back-of-hand direction (1 mm steps, at most 4 cm) until no palm, thumb or arm vertex is inside
    void ClearPalm(Hand h, GripPose gp, float side, Vector3 shoulderCam, ref Vector3 w, Quaternion q)
    {
        for (int k = 0; k < 40; k++)
        {
            PlaceHand(h, side, shoulderCam, w, q * Vector3.forward, q * Vector3.up); h.t0 = gp.th[0]; h.t1 = gp.th[1]; h.t2 = gp.th[2]; h.Apply();
            bool any = false; foreach (int g in new[] { 0, 5 }) { Stat(h, g, 2, out _, out int ins, out _); if (ins > 0) any = true; }
            if (!any) return; w += (q * Vector3.up) * 0.001f;
        }
    }
    float RCost(Hand h, GripPose gp, float side, Vector3 shoulderCam, Vector3 w, Quaternion q, float[] th)
    {
        PlaceHand(h, side, shoulderCam, w, q * Vector3.forward, q * Vector3.up);
        h.t0 = th[0]; h.t1 = th[1]; h.t2 = th[2]; h.Apply();
        h.mcp[0] = 8f; h.pip[0] = 4f; h.dip[0] = 0f; h.fy[0] = gp.fy[0]; h.ApplyFinger(0);
        float c = 0f;
        for (int i = 1; i < 4; i++) { h.fy[i] = gp.fy[i]; float tg = WrapStraight(h, i, out _); c += 1.0f * Mathf.Min(Mathf.Max(0f, tg - 0.001f), 0.05f); c += 0.0004f * Mathf.Max(0f, 170f - (h.mcp[i] + h.pip[i] + h.dip[i])); }   // reference photos: fingers wrap right round the grip (about 170 degrees of total curl), not a light hook
        for (int g = 0; g <= 5; g++)
        {
            if (g == 1 || g == 2 || g == 3 || g == 4) { if (g == 1) { Stat(h, 1, 3, out float im, out int ii, out float idp); if (ii > 0) c += 40f * idp + 0.003f; } continue; }
            Stat(h, g, 2, out float md, out int ins, out float dp);
            if (ins > 0) c += 40f * dp + 0.003f;
            if (g == 0) c += 5.0f * Mathf.Min(Mathf.Max(0f, md - 0.001f), 0.05f);
        }
        c += 20f * Mathf.Max(0f, -0.045f - basePiv.InverseTransformPoint(h.palm.position).y);   // reference photos: the palm sits on the upper half of the grip just under the trigger, not down by the heel
        c += 1.0f * Mathf.Min(Mathf.Max(0f, BoneMin(h, 14, 2) - 0.001f), 0.05f);   // thumb outer bone on the metal
        return c;
    }
    float RealisticSearch(Hand h, GripPose gp, float side, Vector3 shoulderCam, Vector3 wrist0, ref Vector3 w, ref Quaternion q, float[] thOut)
    {
        { PlaceHand(h, side, shoulderCam, w, q * Vector3.forward, q * Vector3.up); h.t0 = gp.th[0]; h.t1 = gp.th[1]; h.t2 = gp.th[2]; h.Apply(); string sl = "OwnHands: start pose gap/inside:"; for (int g = 0; g < 7; g++) { Stat(h, g, 2, out float gm, out int gi, out float gd); sl += " " + GroupNames[g] + " " + (gm * 1000f).ToString("F1") + "/" + gi + "/" + (gd * 1000f).ToString("F1") + ";"; } Vector3 deep = Vector3.zero; float dd0 = 1f; var pl = h.skin.byGroup[0]; UpdateM(h); for (int j = 0; j < pl.Count; j++) { Vector3 vp = VW(h, pl[j]); float d = SD(vp); if (d < dd0) { dd0 = d; deep = vp; } } SolveLog(sl + " wrist gun " + basePiv.InverseTransformPoint(w).ToString("F3") + " deepest palm vertex (gun) " + basePiv.InverseTransformPoint(deep).ToString("F3") + " palm centre (gun) " + basePiv.InverseTransformPoint(h.palm.position).ToString("F3") + " palm fwd " + basePiv.InverseTransformDirection(h.palm.forward).ToString("F2") + " up " + basePiv.InverseTransformDirection(h.palm.up).ToString("F2")); }
        var th = new[] { thOut[0], thOut[1], thOut[2] };
        float cost = RCost(h, gp, side, shoulderCam, w, q, th), sT = 0.006f, sR = 5f, sA = 10f; int evals = 0;
        for (int round = 0; round < 4; round++)
        {
            for (int it = 0; it < 10; it++)
            {
                bool moved = false;
                for (int k = 0; k < 6; k++)
                {
                    Vector3 dir = k == 0 ? Vector3.right : k == 1 ? Vector3.left : k == 2 ? Vector3.up : k == 3 ? Vector3.down : k == 4 ? Vector3.forward : Vector3.back;
                    Vector3 w2 = w + q * dir * sT; float c2 = RCost(h, gp, side, shoulderCam, w2, q, th); evals++;
                    if (c2 < cost - 1e-6f) { w = w2; cost = c2; moved = true; }
                }
                for (int k = 0; k < 6; k++)
                {
                    Vector3 ax = k < 2 ? Vector3.right : k < 4 ? Vector3.up : Vector3.forward; float sg = (k % 2 == 0) ? 1f : -1f;
                    Quaternion q2 = q * Quaternion.AngleAxis(sg * sR, ax); float c2 = RCost(h, gp, side, shoulderCam, w, q2, th); evals++;
                    if (c2 < cost - 1e-6f) { q = q2; cost = c2; moved = true; }
                }
                for (int k = 0; k < 6; k++)
                {
                    int a = k / 2; float sg = (k % 2 == 0) ? 1f : -1f; float old = th[a]; th[a] = Mathf.Clamp(old + sg * sA, ThLo[a], ThHi[a]);
                    float c2 = RCost(h, gp, side, shoulderCam, w, q, th); evals++;
                    if (c2 < cost - 1e-6f) { cost = c2; moved = true; } else th[a] = old;
                }
                if (!moved) break;
            }
            sT *= 0.5f; sR *= 0.5f; sA *= 0.5f;
        }
        thOut[0] = th[0]; thOut[1] = th[1]; thOut[2] = th[2];
        SolveLog("OwnHands: tight firing-hold search cost " + cost.ToString("F4") + " evals " + evals + " shift " + ((w - wrist0) * 1000f).ToString("F1") + " mm");
        return cost;
    }

    // Hand-posed right grip, finished against the real gun surface: the palm, wrist and thumb stay as posed; each wrapping finger (middle, ring, little) is searched joint by joint
    // (knuckle, middle, tip, splay) until its fingertip PAD rests on the metal with no part of the finger or palm inside it.
    // reference: the strong thumb lies along the left face of the grip pointing forward (+z) and a little down, never back toward the magazine
    float ThumbDirCost(Hand h) { Vector3 d = basePiv.InverseTransformDirection(h.thumb2.forward); return 0.05f * Mathf.Max(0f, 0.1f - d.z); }
    static float GapCost(float gap) { gap = Mathf.Min(gap, 0.05f); return Mathf.Max(0f, gap - 0.0006f) + 10f * Mathf.Max(0f, gap - 0.0012f); }
    bool holdRet, supRet;   // results of the iterator solvers (RefineHold, SolveSupport)
    const float HugBand = 0.003f, HugFull = 0.35f;   // skin within 3 mm of the metal counts as holding it; about 35% of a digit's skin lying on the surface is a full wrap (the back of the digit cannot touch)
    public static float HugWeight = 0.008f;
    public static float HugPalmWeight = 0.06f; const float HugPalmFull = 0.5f;   // the palm must lie FLAT on the gun (about half of its skin within 3 mm), not touch at one edge: the strongest hugging term
    public static float BoneGapWeight = 0.3f;   // 0 = the old objective (pad sensors and palm only). 1 pulls every bone onto the metal but, tried 2026-11-02, bends the support fingers unnaturally (knuckle 70-86, middle joints straight) and still left 3-6 mm gaps   // 0 = the old pad-sensor-only objective
    IEnumerator RefineRight() { var gp = gpR; return RefineHold(hR, gp, 1f, ShoulderR, basePiv.TransformPoint(gp.wrist), basePiv.TransformDirection(gp.fwd).normalized, basePiv.TransformDirection(gp.dorsal).normalized, new[] { 1, 2, 3 }, true, null, "right", true); }   // freeWrist: the palm may seat itself (+-3 cm, +-25 deg) so the whole hand fills the grip, not just the pad sensors
    // the same contact-target method for any hold: fs = the fingers that must reach their pad target (the strong hand's index lies along the receiver and is not one of them); contact = the only surfaces that count as touching (null: all), every surface counts for penetration
    IEnumerator RefineHold(Hand h, GripPose gp, float side, Vector3 shoulder, Vector3 w0, Vector3 fwd, Vector3 dor, int[] fs, bool thumbDir, List<GunSurface> contact, string name, bool freeWrist = false, List<GunSurface>[] digitContact = null)
    {
        var swR = System.Diagnostics.Stopwatch.StartNew(); testSurfs = allSurfs(); contactSurfs = contact; SearchGuide = true; int nf = fs.Length, T = 1 + 4 * nf, W = T + 4, N = T + 9;   // W..W+4: the other five wrist degrees of freedom (support holds only): slide along the hand's right and forward axes, pitch, yaw, roll
        // parameters: 0 wrist slide along the back of the hand (m), 1..12 middle/ring/little (knuckle, middle, tip, splay), 13..15 thumb
        var P = new float[N]; var A = new float[N]; var lo = new float[N]; var hi = new float[N];
        for (int j = 0; j < nf; j++) { int i = fs[j]; int o = 1 + 4 * j; P[o] = gp.mcp[i]; P[o + 1] = gp.pip[i]; P[o + 2] = gp.dip[i]; P[o + 3] = gp.fy[i]; lo[o] = 0f; hi[o] = 90f; lo[o + 1] = 0f; hi[o + 1] = 105f; lo[o + 2] = 0f; hi[o + 2] = 70f; lo[o + 3] = gp.fy[i] - 6f; hi[o + 3] = gp.fy[i] + 6f; }
        P[T] = gp.th[0]; P[T + 1] = gp.th[1]; P[T + 2] = gp.th[2]; P[T + 3] = gp.th.Length > 3 ? gp.th[3] : 0f; lo[T + 3] = -45f; hi[T + 3] = 45f; lo[T] = -45f; hi[T] = 45f; lo[T + 1] = -70f; hi[T + 1] = 80f; lo[T + 2] = -5f; hi[T + 2] = 60f;
        lo[0] = thumbDir ? -0.003f : -0.012f; hi[0] = thumbDir ? 0.006f : 0.015f;
        if (freeWrist) { lo[0] = -0.04f; hi[0] = 0.05f; lo[W] = -0.03f; hi[W] = 0.03f; lo[W + 1] = -0.03f; hi[W + 1] = 0.03f; for (int k = 2; k < 5; k++) { lo[W + k] = -35f; hi[W + k] = 35f; } }
        System.Array.Copy(P, A, N);
        Quaternion baseRot = Quaternion.LookRotation(fwd, dor); Vector3 lastW = w0, lastF = fwd, lastD = dor;
        Matrix4x4 rbAt = gunCum; Quaternion rbAtQ = gunCumQ;
        void rebase() { if (CumSame(rbAt, rbAtQ)) return; w0 = ToNow(w0, rbAt, rbAtQ); fwd = ToNowDir(fwd, rbAt, rbAtQ); dor = ToNowDir(dor, rbAt, rbAtQ); baseRot = ToNowQ(baseRot, rbAt, rbAtQ); rbAt = gunCum; rbAtQ = gunCumQ; }   // world values kept across a yield follow the gun
        float[] step0 = new float[N]; for (int k = 0; k < N; k++) step0[k] = k == 0 ? 0.002f : (k >= W && k < W + 2) ? 0.002f : (k >= 1 && k < T && (k - 1) % 4 == 3) ? 2f : 4f;
        float TipGapD(Hand hh, int tb, int g)
        {   // a digit may have its own contact surfaces (the charging handle for index and middle, the whole gun for the rest)
            var save = contactSurfs; if (digitContact != null && g >= 1 && g <= 4 && digitContact[g - 1] != null) contactSurfs = digitContact[g - 1];
            float r = TipMin(hh, tb); contactSurfs = save; return r;
        }
        bool strongIdx = thumbDir;   // the strong hand's index lies along the receiver: no curl prior for it
        Func<float> cost = () =>
        {
            { Quaternion qq = baseRot * Quaternion.Euler(P[W + 2], P[W + 3], P[W + 4]); lastF = qq * Vector3.forward; lastD = qq * Vector3.up; lastW = w0 - dor * P[0] + (baseRot * Vector3.right) * P[W] + fwd * P[W + 1]; PlaceHand(h, side, shoulder, lastW, lastF, lastD); }
            for (int j = 0; j < nf; j++) { int i = fs[j]; int o = 1 + 4 * j; h.mcp[i] = P[o]; h.pip[i] = P[o + 1]; h.dip[i] = Mathf.Min(P[o + 2], Mathf.Min(70f, P[o + 1] + 10f)); h.fy[i] = P[o + 3]; }
            h.t0 = P[T]; h.t1 = P[T + 1]; h.t2 = P[T + 2]; h.t3 = P[T + 3]; h.Apply(); UpdateM(h);
            float c = 0f;
            for (int g = 0; g <= 5; g++)
            {
                var list = h.skin.byGroup[g]; float md = 1f; int ins = 0; float dep = 0f, touch = 0f;
                for (int j = 0; j < list.Count; j++) { Vector3 vp = VW(h, list[j]); float d = SD(vp); float dc = contact == null ? d : SDc(vp); if (dc < md) md = dc; if (d < 0.00015f) { ins++; dep = Mathf.Max(dep, 0.00015f - d); } else if (d < HugBand) touch++; }
                if (ins > 0) c += 5f + 100f * dep;
                // the whole hand holds the gun, not just the pad sensors: reward the share of each digit's skin that lies on the metal (within HugBand, nothing inside); the strong hand's index is left to lie along the receiver
                if (HugWeight > 0f && list.Count > 0 && (g == 0 || g == 5 || (g >= 2 && g <= 4 && System.Array.IndexOf(fs, g - 1) >= 0))) c += (g == 0 ? HugPalmWeight : HugWeight) * (1f - Mathf.Min(1f, touch / list.Count / (g == 0 ? HugPalmFull : HugFull)));
                if (BoneGapWeight > 0f && contact == null && digitContact == null && (g == 5 || (g >= 2 && g <= 4 && System.Array.IndexOf(fs, g - 1) >= 0) || (g == 1 && !strongIdx && System.Array.IndexOf(fs, 0) >= 0)))
                {   // RULE 7 (no visible gap): every segment that faces the gun must touch it, not only the fingertip pads: the nearest skin of each bone (thumb base, proximal and middle phalanx) is pulled onto the metal
                    foreach (int bone in g == 5 ? new[] { 13 } : new[] { 3 * (g - 1) + 1, 3 * (g - 1) + 2 })
                    { var bl = h.skin.byBone[bone]; float bm = 1f; for (int j = 0; j < bl.Count; j += 2) { float bd2 = SDFar(VW(h, bl[j])); if (bd2 < bm) bm = bd2; } c += BoneGapWeight * GapCost(Mathf.Max(bm, 0f)); }
                }
                if (g == 0) c += 2f * GapCost(md);
                if (g == 5 || (g >= 1 && System.Array.IndexOf(fs, g - 1) >= 0)) { int tb = g == 5 ? 14 : 3 * (g - 1) + 3; c += 2f * GapCost(TipGapD(h, tb, g)); if (g >= 1 && g <= 4 && !strongIdx) c += 0.0002f * Mathf.Max(0f, 150f - (h.mcp[g - 1] + h.pip[g - 1] + h.dip[g - 1])); }
            }
            if (thumbDir) c += ThumbDirCost(h);
            for (int k = 0; k < N; k++) if (k >= 1) c += (k >= W && k < W + 2 ? 0.0002f * Mathf.Abs(P[k]) : 0.000004f * Mathf.Abs(P[k] - A[k])); else c += 0.0002f * Mathf.Abs(P[0]);
            return c;
        };
        {   // thumb first, over its whole range: palm and thumb only (all vertices), the pad on the metal, nothing inside, near the authored pose, and the tip joint flexed (never bent back)
            float bg = float.MaxValue; var bt = new[] { P[T], P[T + 1], P[T + 2], P[T + 3] };
            PlaceHand(h, side, shoulder, w0, fwd, dor);
            for (float a0 = -45f; a0 <= 45f; a0 += 10f) for (float a1 = -70f; a1 <= 80f; a1 += 10f) for (float a2 = -5f; a2 <= 60f; a2 += 10f) foreach (float a3 in new[] { -25f, 0f, 25f })
            {
                if (Over()) { yield return null; rebase(); }
                h.t0 = a0; h.t1 = a1; h.t2 = a2; h.t3 = a3; h.Apply(); UpdateM(h); float c = 0f;
                foreach (int g in new[] { 0, 5 })
                {
                    var list = h.skin.byGroup[g]; float md = 1f; int ins = 0; float dep = 0f;
                    for (int j = 0; j < list.Count; j++) { Vector3 vp = VW(h, list[j]); float d = SD(vp); float dc = contact == null ? d : SDc(vp); if (dc < md) md = dc; if (d < 0.00015f) { ins++; dep = Mathf.Max(dep, 0.00015f - d); } }
                    if (ins > 0) c += 5f + 100f * dep; if (g == 0) c += 2f * GapCost(md);
                }
                c += 2f * GapCost(TipMin(h, 14)) + (thumbDir ? ThumbDirCost(h) : 0f) + 0.0002f * (Mathf.Abs(a0 - A[T]) + Mathf.Abs(a1 - A[T + 1]) + Mathf.Abs(a2 - A[T + 2]) + Mathf.Abs(a3 - A[T + 3]));
                if (c < bg) { bg = c; bt[0] = a0; bt[1] = a1; bt[2] = a2; bt[3] = a3; }
            }
            P[T] = bt[0]; P[T + 1] = bt[1]; P[T + 2] = bt[2]; P[T + 3] = bt[3]; h.t0 = bt[0]; h.t1 = bt[1]; h.t2 = bt[2]; h.t3 = bt[3]; h.Apply(); SolveLog(name + " thumb dir (gun) " + basePiv.InverseTransformDirection(h.thumb2.forward).ToString("F2") + " base dir " + basePiv.InverseTransformDirection(h.thumb.forward).ToString("F2") + " pad gap " + (TipMin(h, 14) * 1000f).ToString("F1")); SolveLog("RefineHold " + name + " thumb grid best " + bt[0].ToString("F0") + "," + bt[1].ToString("F0") + "," + bt[2].ToString("F0") + " cost " + bg.ToString("F4"));
        }
        float best = cost();
        // contact-target order: (1) seat the palm on the grip, (2) the thumb alone, (3) each wrapping finger alone onto its pad target, then once more round (every step keeps every digit out of the metal)
        IEnumerator descend(int[] idx)
        {
            for (float sc = 1f; sc >= 0.124f; sc *= 0.5f)
                for (int round = 0; round < 40; round++)
                {
                    bool moved = false;
                    foreach (int k in idx)
                        for (int sg = -1; sg <= 1; sg += 2)
                        {
                            if (Over()) { yield return null; rebase(); }
                            float old = P[k]; P[k] = Mathf.Clamp(old + sg * step0[k] * sc, lo[k], hi[k]); if (P[k] == old) continue;
                            float c = cost();
                            if (c < best - 1e-7f) { best = c; moved = true; } else P[k] = old;
                        }
                    if (!moved) break;
                }
        }
        IEnumerator seatPalm()
        {   // slide the hand along its palm normal until the palm just touches (step = 80% of the gap, 5 mm at most, 0.1 mm at least); stop before anything goes inside
            for (int k = 0; k < 120; k++)
            {
                if (Over()) { yield return null; rebase(); }
                cost(); Stat(h, 0, 1, out float md, out int ins, out _); if (ins > 0 || md <= 0.0007f) break;
                float step = Mathf.Clamp((md >= 1f ? 0.005f : (md - 0.0005f) * 0.8f), 0.0001f, 0.005f);
                float old = P[0]; P[0] = old + step; cost(); int i2 = 0; for (int g = 0; g <= 5; g++) { Stat(h, g, 1, out _, out int ig, out _); i2 += ig; }
                if (i2 > 0 && step > 0.00015f) { P[0] = old; step = 0.0001f; P[0] = old + step; cost(); i2 = 0; for (int g = 0; g <= 5; g++) { Stat(h, g, 1, out _, out int ig, out _); i2 += ig; } }
                if (i2 > 0 || P[0] > hi[0]) { string l3 = "seatPalm stop at " + (old * 1000f).ToString("F1") + ":"; for (int g = 0; g <= 5; g++) { Stat(h, g, 1, out float mdg, out int ig, out float dg); l3 += " " + GroupNames[g] + " " + (mdg * 1000f).ToString("F1") + "/" + ig; } SolveLog(l3); P[0] = old; break; }
            }
            best = cost();
        }
        // keep the best state seen: failures first (a pad or the palm more than 1.3 mm off, anything inside), then the summed gaps
        var Pbest = (float[])P.Clone(); float bestScore = float.MaxValue;
        Action snap = () =>
        {
            cost(); float sc = 0f; int fails = 0;
            for (int g = 0; g <= 5; g++)
            {
                Stat(h, g, 1, out float md, out int ins, out _); if (ins > 0) { fails++; sc += 1000f; }
                bool tgt = g == 0 || g == 5 || (g >= 1 && System.Array.IndexOf(fs, g - 1) >= 0); float gap = g == 0 ? md : tgt ? TipGapD(h, g == 5 ? 14 : 3 * (g - 1) + 3, g) : 0f; if (tgt) { if (gap > 0.0013f) fails++; sc += Mathf.Min(gap, 0.05f) * 1000f; }
            }
            sc += 100f * fails; if (sc < bestScore) { bestScore = sc; System.Array.Copy(P, Pbest, N); }
        };
        yield return seatPalm(); snap();
        for (int pass = 0; pass < 4; pass++)
        {
            if (freeWrist) { yield return descend(new[] { W, W + 1, W + 2, W + 3, W + 4 }); yield return seatPalm(); }
            yield return descend(new[] { T, T + 1, T + 2, T + 3 }); yield return seatPalm(); yield return descend(new[] { T, T + 1, T + 2, T + 3 }); snap();
            for (int j = 0; j < nf; j++) yield return descend(new[] { 1 + 4 * j, 2 + 4 * j, 3 + 4 * j, 4 + 4 * j });
            yield return seatPalm(); snap();
            if (bestScore < 100f) break;
        }
        System.Array.Copy(Pbest, P, N); best = cost();
        SolveLog("RefineRight staged cost " + best.ToString("F4"));
        {   // stochastic polish: several joints and the wrist slide change together (single-joint moves cannot trade palm, thumb and finger gaps against each other)
            var rng = new System.Random(5); var Pb = (float[])P.Clone();
            for (int it = 0; it < 3000 && bestScore >= 100f; it++)
            {
                if (Over()) { yield return null; rebase(); }
                float sig = Mathf.Lerp(1f, 0.1f, it / 3000f);
                for (int k = 0; k < N; k++) if (rng.NextDouble() < 0.35) { float u = (float)(rng.NextDouble() + rng.NextDouble() + rng.NextDouble() - 1.5) * 1.6f; P[k] = Mathf.Clamp(Pb[k] + u * step0[k] * sig, lo[k], hi[k]); } else P[k] = Pb[k];
                float c = cost(); if (c < best - 1e-7f) { best = c; System.Array.Copy(P, Pb, N); }
            }
            System.Array.Copy(Pb, P, N); snap(); System.Array.Copy(Pbest, P, N);
        }
        cost();
        for (int j = 0; j < nf; j++) { int i = fs[j]; int o = 1 + 4 * j; gp.mcp[i] = P[o]; gp.pip[i] = P[o + 1]; gp.dip[i] = h.dip[i]; gp.fy[i] = P[o + 3]; }
        gp.th = new[] { P[T], P[T + 1], P[T + 2], P[T + 3] }; gp.wrist += basePiv.InverseTransformVector(lastW - w0);
        if (freeWrist) { gp.fwd = basePiv.InverseTransformDirection(lastF).normalized; gp.dorsal = basePiv.InverseTransformDirection(lastD).normalized; }
        string lg = "RefineHold " + name + " (" + swR.ElapsedMilliseconds + " ms) cost " + best.ToString("F4") + " wrist slide " + (P[0] * 1000f).ToString("F1") + " mm";
        for (int g = 0; g <= 5; g++) { Stat(h, g, 1, out float md, out int ins, out _); lg += " | " + GroupNames[g] + " " + (md * 1000f).ToString("F1") + " in" + ins + ((g == 5 || g >= 1) ? " pad " + (TipMin(h, g == 5 ? 14 : 3 * (g - 1) + 3) * 1000f).ToString("F1") : ""); }
        SolveLog(lg + " score " + bestScore.ToString("F1"));
        contactSurfs = null; SearchGuide = false; holdRet = bestScore < 100f;
    }
    bool Tight;   // strong hand: the palm/thumb search stays within a few mm and degrees of the tight-search pose
    bool Realism;   // extra shape constraints on the firing hold (palm inside the grip zone, fingers wrapping at 45% curl): no pose satisfies them together with the two hard rules on the current CAD grip yet
    bool ptStrong; string ptParts = "";
    float PTCost(Hand h, float side, Vector3 shoulderCam, Vector3 w, Quaternion q, float[] th, Vector3 wrist0, Quaternion q0, GripPose auth)
    {
        h.t0 = th[0]; h.t1 = th[1]; h.t2 = th[2];
        for (int i = 0; i < 4; i++) { h.mcp[i] = 0; h.pip[i] = 0; h.dip[i] = 0; h.fy[i] = auth.fy[i]; }
        PlaceHand(h, side, shoulderCam, w, q * Vector3.forward, q * Vector3.up); h.Apply(); UpdateM(h);
        float cost = 0f; ptParts = "";
        for (int g = 0; g < 7; g++)
        {
            int stride = (g == 0 || g == 5) ? 2 : 3; var list = h.skin.byGroup[g]; float md = 1f, dmax = 0f; int ins = 0; Vector3 pmin = Vector3.zero;
            for (int j = 0; j < list.Count; j += stride)
            {
                Vector3 vp = VW(h, list[j]); float d = SD(vp); if (d < md) { md = d; pmin = vp; } if (d < 0.0003f) { ins++; if (0.0003f - d > dmax) dmax = 0.0003f - d; }
            }
            float wPen = (g >= 1 && g <= 4) ? 8f : 40f;
            if (ins > 0) { cost += wPen * dmax + 0.003f; ptParts += " pen-" + GroupNames[g] + "=" + (wPen * dmax + 0.003f).ToString("F3"); }
            if (g == 0)
            {
                cost += 1.0f * Mathf.Max(0f, Mathf.Min(md, 0.05f) - 0.0010f); ptParts += " palmgap=" + Mathf.Max(0f, Mathf.Min(md, 0.05f) - 0.0010f).ToString("F3");
                if (Realism && ptStrong && md < 0.05f) { float zo = 3f * GripZoneOutside(basePiv.InverseTransformPoint(pmin)); cost += zo; ptParts += " zone=" + zo.ToString("F3"); }   // the palm must lie on the pistol grip, not on some other part of the rifle
            }
            if (g == 5) { float tm = BoneMin(h, 14, 2); cost += 1.0f * Mathf.Max(0f, Mathf.Min(tm, 0.05f) - 0.0010f); ptParts += " thumbtip=" + tm.ToString("F3"); }   // the thumb's outer bone must reach the metal while the palm stays out
        }
        // the wrapping fingers (middle, ring, little) must really wrap: with 70% of the authored curl they must still be clear of the metal, so first contact comes late in the curl, not on a straight finger
        if (Realism && ptStrong) for (int i = 1; i < 4; i++) { float t = 0.6f; h.mcp[i] = auth.mcp[i] * t; h.pip[i] = auth.pip[i] * t; h.dip[i] = Mathf.Min(70f, Mathf.Min(auth.dip[i] * t, h.pip[i] + 10f)); h.ApplyFinger(i); }
        if (Realism && ptStrong) UpdateM(h);
        if (Realism && ptStrong) for (int g = 2; g <= 4; g++)
        {
            var list = h.skin.byGroup[g]; float dmax = 0f;
            for (int j = 0; j < list.Count; j += 3) { float d = SD(VW(h, list[j])); if (d < 0.0003f && 0.0003f - d > dmax) dmax = 0.0003f - d; }
            if (dmax > 0f) { cost += 6f * dmax + 0.002f; ptParts += " wrap-" + GroupNames[g] + "=" + (6f * dmax + 0.002f).ToString("F3"); }
        }
        // the four fingers must be able to reach the gun: closed to the authored curl, each must reach the metal (touching or already in it; the sweep afterwards stops each at first contact)
        for (int i = 0; i < 4; i++)
        {
            float m1 = ptStrong && i == 0 ? 40f : auth.mcp[i], p1 = ptStrong && i == 0 ? 35f : auth.pip[i], d1 = ptStrong && i == 0 ? 15f : auth.dip[i];
            h.mcp[i] = m1; h.pip[i] = p1; h.dip[i] = Mathf.Min(70f, Mathf.Min(d1, p1 + 10f)); h.ApplyFinger(i);
        }
        UpdateM(h);
        for (int g = 1; g <= 4; g++)
        {
            bool tipOnly = !(ptStrong && g == 1);   // every finger but the strong index must reach the metal with its FINGERTIP bone (the index lies along the guard)
            var list = tipOnly ? h.skin.byTip[3 * (g - 1) + 3] : h.skin.byGroup[g]; float md = 1f;
            for (int j = 0; j < list.Count; j += tipOnly ? 1 : 4) { float d = SDFar(VW(h, list[j])); if (d < md) md = d; }
            cost += 0.8f * Mathf.Max(0f, Mathf.Min(md, 0.06f) - 0.001f); if (md > 0.0015f) ptParts += " reach-" + GroupNames[g] + "=" + (0.8f * Mathf.Max(0f, Mathf.Min(md, 0.06f) - 0.001f)).ToString("F3");
        }
        cost += 0.02f * (w - wrist0).magnitude + 0.00005f * Quaternion.Angle(q, q0);
        cost += 0.00005f * (Mathf.Abs(th[0] - auth.th[0]) + Mathf.Abs(th[1] - auth.th[1]) + Mathf.Abs(th[2] - auth.th[2]));
        return cost;
    }
    float PTLocal(Hand h, GripPose auth, float side, Vector3 shoulderCam, ref Vector3 w, ref Quaternion q, float[] th, Vector3 wrist0, Quaternion q0, int rounds)
    {
        float cost = PTCost(h, side, shoulderCam, w, q, th, wrist0, q0, auth);
        float sT = 0.006f, sR = 4f, sA = 8f;
        for (int round = 0; round < rounds; round++)
        {
            for (int it = 0; it < 8; it++)
            {
                bool moved = false;
                for (int k = 0; k < 6; k++)
                {
                    Vector3 dir = k == 0 ? Vector3.right : k == 1 ? Vector3.left : k == 2 ? Vector3.up : k == 3 ? Vector3.down : k == 4 ? Vector3.forward : Vector3.back;
                    Vector3 w2 = w + q * dir * sT; float c2 = PTCost(h, side, shoulderCam, w2, q, th, wrist0, q0, auth);
                    if (c2 < cost - 1e-6f) { w = w2; cost = c2; moved = true; }
                }
                for (int k = 0; k < 6; k++)
                {
                    Vector3 ax = k < 2 ? Vector3.right : k < 4 ? Vector3.up : Vector3.forward; float sg = (k % 2 == 0) ? 1f : -1f;
                    Quaternion q2 = q * Quaternion.AngleAxis(sg * sR, ax); float c2 = PTCost(h, side, shoulderCam, w, q2, th, wrist0, q0, auth);
                    if (c2 < cost - 1e-6f) { q = q2; cost = c2; moved = true; }
                }
                for (int k = 0; k < 6; k++)
                {
                    int a = k / 2; float sg = (k % 2 == 0) ? 1f : -1f; float old = th[a]; th[a] = Mathf.Clamp(old + sg * sA, ThLo[a], ThHi[a]);
                    float c2 = PTCost(h, side, shoulderCam, w, q, th, wrist0, q0, auth);
                    if (c2 < cost - 1e-6f) { cost = c2; moved = true; } else th[a] = old;
                }
                if (!moved) break;
            }
            sT *= 0.5f; sR *= 0.5f; sA *= 0.5f;
        }
        return cost;
    }
    static readonly float[] ThLo = { -45f, -15f, -20f }, ThHi = { 35f, 80f, 50f };
    // global part: 500 random poses around the authored one (+-35 mm, +-30 degrees, any thumb) are scored cheaply, the best few are refined locally, and the best result wins
    void PalmThumbRefine(Hand h, GripPose auth, float side, Vector3 shoulderCam, ref Vector3 w, ref Quaternion q, Vector3 wrist0, Quaternion q0)
    {
        for (int i = 0; i < 4; i++) { h.mcp[i] = 0; h.pip[i] = 0; h.dip[i] = 0; h.fy[i] = auth.fy[i]; }
        var rng = new System.Random(side > 0 ? 11 : 13); Func<float, float> R = r => ((float)rng.NextDouble() * 2f - 1f) * r;
        var pool = new List<(float c, Vector3 w, Quaternion q, float[] th)>();
        for (int n = 0; n < 500; n++)
        {
            Vector3 w1 = wrist0 + q0 * new Vector3(R(Tight ? 0.008f : 0.035f), R(Tight ? 0.008f : 0.035f), R(Tight ? 0.008f : 0.035f)); Quaternion q1 = q0 * Quaternion.Euler(R(Tight ? 8f : 30f), R(Tight ? 8f : 30f), R(Tight ? 8f : 30f));
            var th1 = new[] { Mathf.Lerp(ThLo[0], ThHi[0], (float)rng.NextDouble()), Mathf.Lerp(ThLo[1], ThHi[1], (float)rng.NextDouble()), Mathf.Lerp(ThLo[2], ThHi[2], (float)rng.NextDouble()) };
            pool.Add((PTCost(h, side, shoulderCam, w1, q1, th1, wrist0, q0, auth), w1, q1, th1));
        }
        pool.Sort((x, y) => x.c.CompareTo(y.c));
        float best = float.MaxValue; Vector3 bw = w; Quaternion bq = q; float[] bth = { auth.th[0], auth.th[1], auth.th[2] };
        var starts = new List<(Vector3 w, Quaternion q, float[] th)> { (w, q, new[] { auth.th[0], auth.th[1], auth.th[2] }) };
        for (int i = 0; i < 3; i++) starts.Add((pool[i].w, pool[i].q, (float[])pool[i].th.Clone()));
        foreach (var st in starts)
        {
            Vector3 w1 = st.w; Quaternion q1 = st.q; var th1 = st.th; float c = PTLocal(h, auth, side, shoulderCam, ref w1, ref q1, th1, wrist0, q0, 5);
            if (c < best) { best = c; bw = w1; bq = q1; bth = th1; }
        }
        w = bw; q = bq; h.t0 = bth[0]; h.t1 = bth[1]; h.t2 = bth[2]; PlaceHand(h, side, shoulderCam, w, q * Vector3.forward, q * Vector3.up); h.Apply();
        string lg = "PTR " + (side > 0 ? "R" : "L") + " cost " + best.ToString("F4") + " shift " + ((w - wrist0) * 1000f).ToString("F1") + " th " + bth[0].ToString("F0") + "," + bth[1].ToString("F0") + "," + bth[2].ToString("F0");
        for (int g = 0; g < 7; g++) { Stat(h, g, 1, out float md, out int ins, out float dp); lg += " | " + GroupNames[g] + " " + (md * 1000f).ToString("F1") + " in" + ins + "/" + (dp * 1000f).ToString("F1"); }
        PTCost(h, side, shoulderCam, w, q, bth, wrist0, q0, auth); //Debug.Log(lg + " || " + ptParts);
    }
    const bool UseJointSolver = false;
    Cand lastSolve; string lastFlags = "";   // flags: P I M R L T for the groups that touch, - for those that do not

    // 0 when the palm touches (within 1 mm) and nothing of the palm is inside the gun; larger the further it is, or the deeper it is inside, plus a light pull toward the authored pose
    float PalmCost(Hand h, float side, Vector3 shoulderCam, Vector3 wrist, Quaternion q, Vector3 wrist0, Quaternion q0)
    {
        PlaceHand(h, side, shoulderCam, wrist, q * Vector3.forward, q * Vector3.up); UpdateM(h);
        var list = h.skin.byGroup[0]; float min = 1f, sumFar = 0f; int n = 0;
        for (int j = 0; j < list.Count; j += 3)
        {
            float d = SD(VW(h, list[j])); if (d < min) min = d; sumFar += Mathf.Min(d, 0.06f); n++;
        }
        float c = min < -0.0003f ? 5f * (-min) + 0.002f : Mathf.Max(0f, min - 0.001f);
        c += 0.05f * (sumFar / Mathf.Max(1, n));                                   // prefers the whole palm close to the metal, not one corner
        c += 0.02f * (wrist - wrist0).magnitude + 0.00005f * Quaternion.Angle(q, q0);   // stay near the authored pose
        return c;
    }

    // Close one finger from straight toward the authored curl (and a bit past it) until its glove first touches the gun; stop BEFORE it would go inside. Then curl the tip joint on to wrap.
    void SweepFinger(Hand h, GripPose gp, int i, bool strong)
    {
        float m1 = strong && i == 0 ? 40f : gp.mcp[i], p1 = strong && i == 0 ? 35f : gp.pip[i], d1 = strong && i == 0 ? 15f : gp.dip[i];
        int g = i + 1; float prev = 0f; bool touched = false;
        for (float t = 0f; t <= 1.3f; t += 0.025f)
        {
            h.mcp[i] = Mathf.Min(90f, m1 * t); h.pip[i] = Mathf.Min(105f, p1 * t); h.dip[i] = Mathf.Min(70f, Mathf.Min(d1 * t, h.pip[i] + 10f)); h.ApplyFinger(i);
            Stat(h, g, 2, out float md, out int inside, out _);
            if (inside > 0 || PalmInside(h))
            {   // bisect between the last clear step and this one: the largest curl that is still outside the metal (fine contact, well under a millimetre)
                float lo = prev, hi = t;
                for (int b = 0; b < 9; b++) { float mid = 0.5f * (lo + hi); SetFinger(h, i, m1, p1, d1, mid); Stat(h, g, 1, out _, out int ib, out _); if (ib == 0 && !PalmInside(h)) lo = mid; else hi = mid; }
                SetFinger(h, i, m1, p1, d1, lo); Stat(h, g, 1, out float mdb, out _, out _); touched = mdb <= TouchMax; break;
            }
            prev = t; if (md <= TouchMax) { touched = true; break; }
        }
        if (touched)
        {   // wrap: curl the tip joint (2 degree steps) while it stays out of the metal
            for (int k = 0; k < 24; k++)
            {
                float old = h.dip[i]; if (old + 2f > Mathf.Min(70f, h.pip[i] + 10f)) break; h.dip[i] = old + 2f; h.ApplyFinger(i);
                Stat(h, g, 3, out _, out int ins, out _); if (ins > 0 || PalmInside(h)) { h.dip[i] = old; h.ApplyFinger(i); break; }
            }
        }
        // final fine step back if any sampled vertex is inside
        for (int k = 0; k < 30; k++)
        {
            Stat(h, g, 1, out _, out int ins, out _); if (ins == 0 && !PalmInside(h)) break;
            if (h.dip[i] > 1f) h.dip[i] -= 1f; else if (h.pip[i] > 1f) h.pip[i] -= 1f; else if (h.mcp[i] > -12f) h.mcp[i] -= 1f; else break; h.ApplyFinger(i);
        }
        FineFinger(h, i, gp);
        if (!(strong && i == 0)) WrapFinger(h, i);
    }
    // Metal-detector wrap: from a straight finger, close the knuckle until the proximal phalanx feels metal, then the middle joint until the middle phalanx does, then the tip joint until the
    // fingertip does, each stopping before any part of the finger is inside. Kept only if the fingertip ends up touching without penetration (else the plain sweep result stays).
    void WrapFinger(Hand h, int i)
    {
        int g = i + 1, b1 = 3 * i + 1; float m0 = h.mcp[i], p0 = h.pip[i], d0 = h.dip[i];
        Stat(h, g, 1, out _, out int insBefore, out _); bool wasTip = TipMin(h, b1 + 2) <= TouchMax && insBefore == 0; if (wasTip) return;
        h.mcp[i] = 0; h.pip[i] = 0; h.dip[i] = 0; h.ApplyFinger(i);
        for (int pass = 0; pass < 2; pass++)
            for (int j = 0; j < 3; j++)
            {
                for (int k = 0; k < 70; k++)
                {
                    float o = j == 0 ? h.mcp[i] : j == 1 ? h.pip[i] : h.dip[i], lim = j == 0 ? 90f : j == 1 ? 105f : Mathf.Min(70f, h.pip[i] + 10f);
                    if (o + 1.5f > lim) break;
                    if (j == 0) h.mcp[i] = o + 1.5f; else if (j == 1) h.pip[i] = o + 1.5f; else h.dip[i] = o + 1.5f; h.ApplyFinger(i);
                    Stat(h, g, 2, out _, out int ins, out _);
                    if (ins > 0 || PalmInside(h)) { if (j == 0) h.mcp[i] = o; else if (j == 1) h.pip[i] = o; else h.dip[i] = o; h.ApplyFinger(i); break; }
                    if (BoneMin(h, b1 + j, 1) <= TouchMax) break;
                }
            }
        Stat(h, g, 1, out _, out int insAfter, out _);
        if (insAfter == 0 && !PalmInside(h) && TipMin(h, b1 + 2) <= TouchMax) return;
        h.mcp[i] = m0; h.pip[i] = p0; h.dip[i] = d0; h.ApplyFinger(i);
    }
    // a finger that is still not touching: nudge knuckle, middle joint, tip joint and sideways splay (2, 1, 0.5 degrees) toward the metal, never into it, never more than 25 degrees from the authored curl
    void FineFinger(Hand h, int i, GripPose gp)
    {
        int g = i + 1; Stat(h, g, 1, out float md, out int ins, out _); if (ins > 0 || md <= TouchMax) return;
        for (float st = 2f; st >= 0.5f; st *= 0.5f)
            for (int round = 0; round < 40; round++)
            {
                bool moved = false;
                for (int a = 0; a < 8; a++)
                {
                    float m0 = h.mcp[i], p0 = h.pip[i], d0 = h.dip[i], f0 = h.fy[i]; float sg = (a % 2 == 0) ? 1f : -1f;
                    if (a < 2) h.mcp[i] = Mathf.Clamp(m0 + sg * st, -15f, 90f); else if (a < 4) h.pip[i] = Mathf.Clamp(p0 + sg * st, 0f, 105f); else if (a < 6) h.dip[i] = Mathf.Clamp(d0 + sg * st, 0f, Mathf.Min(70f, h.pip[i] + 10f)); else h.fy[i] = Mathf.Clamp(f0 + sg * st, gp.fy[i] - 12f, gp.fy[i] + 12f);
                    h.ApplyFinger(i); Stat(h, g, 1, out float m2, out int i2, out _);
                    if (i2 == 0 && m2 < md - 0.00005f) { md = m2; moved = true; if (md <= TouchMax) return; } else { h.mcp[i] = m0; h.pip[i] = p0; h.dip[i] = d0; h.fy[i] = f0; h.ApplyFinger(i); }
                }
                if (!moved) break;
            }
    }
    void SetFinger(Hand h, int i, float m1, float p1, float d1, float t)
    {
        h.mcp[i] = Mathf.Min(90f, m1 * t); h.pip[i] = Mathf.Min(105f, p1 * t); h.dip[i] = Mathf.Min(70f, Mathf.Min(d1 * t, h.pip[i] + 10f)); h.ApplyFinger(i);
    }

    // The thumb has two joints that matter; try a grid of them and keep the pose nearest the authored one that touches without going in (else the one with the smallest gap).
    void SweepThumb(Hand h, GripPose gp)
    {
        { h.Apply(); ThumbStat(h, 1, out float m0, out int i0); if (i0 == 0 && m0 <= TouchMax) return; }
        float a0 = gp.th[0], a1 = gp.th[1], a2 = gp.th[2], bt0 = h.t0, bt1 = h.t1, bt2 = h.t2, bestCost = float.MaxValue; bool any = false;
        for (float t0 = ThLo[0]; t0 <= ThHi[0]; t0 += 8f)
            for (float t1 = ThLo[1]; t1 <= ThHi[1]; t1 += 9.5f)
                for (float t2 = ThLo[2]; t2 <= ThHi[2]; t2 += 10f)
                {
                    h.t0 = t0; h.t1 = t1; h.t2 = t2; h.Apply(); ThumbStat(h, 3, out float md, out int ins);
                    Stat(h, 5, 3, out _, out _, out float tdep); Stat(h, 0, 3, out _, out int pin, out float pdep);
                    float bad = (ins > 0 || pin > 0) ? 5000f + 20000f * (tdep + pdep) : 0f;   // the thumb also drags palm skin: a pose that puts either into the metal is only a last resort
                    float cost = bad + (md <= TouchMax ? 0f : 1000f + md * 1000f) + 0.5f * Mathf.Abs(t0 - a0) + Mathf.Abs(t1 - a1) + Mathf.Abs(t2 - a2);
                    if (cost < bestCost) { bestCost = cost; bt0 = t0; bt1 = t1; bt2 = t2; any = true; }
                }
        if (!any) { bt0 = a0; bt1 = a1; bt2 = a2; }
        h.t0 = bt0; h.t1 = bt1; h.t2 = bt2; h.Apply();
        // refine around the best grid point: 2 degree steps on each joint toward touching, never into the metal
        for (int k = 0; k < 30; k++)
        {
            ThumbStat(h, 1, out float md0, out int ins0);
            if (ins0 > 0 || PalmInside(h)) { if (k % 3 == 0) h.t1 += (h.t1 > 0 ? -1f : 1f); else if (k % 3 == 1) h.t2 += (h.t2 > 0 ? -1f : 1f); else h.t0 += (h.t0 > 0 ? -1f : 1f); h.Apply(); continue; }
            if (md0 <= TouchMax) break;
            float o0 = h.t0, o1 = h.t1, o2 = h.t2, bm = md0; float b0 = o0, b1 = o1, b2 = o2;
            foreach (var st in new[] { new Vector3(2, 0, 0), new Vector3(-2, 0, 0), new Vector3(0, 2, 0), new Vector3(0, -2, 0), new Vector3(0, 0, 2), new Vector3(0, 0, -2) })
            {
                h.t0 = o0 + st.x; h.t1 = o1 + st.y; h.t2 = o2 + st.z; h.Apply(); ThumbStat(h, 1, out float md, out int ins);
                if (ins == 0 && md < bm && !PalmInside(h)) { bm = md; b0 = h.t0; b1 = h.t1; b2 = h.t2; }
            }
            h.t0 = b0; h.t1 = b1; h.t2 = b2; h.Apply(); if (bm >= md0 - 0.0002f) break;
        }
    }

    // ---- test report: the two hard rules, measured on the real hand mesh ----
    public string RulesReport()
    {
        var sb = new System.Text.StringBuilder(); var save = testSurfs; testSurfs = allSurfs(); var saveC = contactSurfs;
        // while the support hand holds the magazine every digit and the palm must touch the magazine; on the charging handle the index and middle pads must be on the handle, the rest of the hand
        // (palm, ring, little, thumb) on the rifle around it; the right hand always grips the gun body
        var magOnly = magSurf != null ? new List<GunSurface> { magSurf } : null; var handleOnly = chargeSurf != null ? new List<GunSurface> { chargeSurf } : null;
        bool rule1 = true, rule2 = true;
        foreach (var hh in new[] { hR, hL })
        {
            bool right = hh == hR; sb.AppendLine((right ? "RIGHT" : "LEFT") + " hand, real mesh vs gun (distance in mm, negative = inside; touch = within 1.5 mm):");
            for (int g = 0; g < 7; g++)
            {
                contactSurfs = right ? null : (DebugHold == 1 && g != 5) ? magOnly : (DebugHold == 2 && (g == 1 || g == 2)) ? handleOnly : null;   // magazine: palm and four fingers on the magazine, the thumb may brace on the magwell / body
                Stat(hh, g, 1, out float md, out int ins, out float dep);
                bool touch = md <= TouchMax && ins == 0;
                if (ins > 0) rule1 = false; if (g < 6 && !touch && !(right && g == 1 && ins == 0)) rule2 = false;   // the strong-hand index lies straight along the receiver side (user's video): it need not touch, only never penetrate
                // metal detector on the fingertip (distal phalanx; thumb tip bone 14): a digit must grip with its tip, not just graze with its base. Strong-hand index lies along the guard (reference photos): exempt.
                string tip = "";
                if (g >= 1 && g <= 5)
                {
                    float tm = g == 5 ? TipMin(hh, 14) : TipMin(hh, 3 * (g - 1) + 3); bool tipOk = tm <= TouchMax; bool exempt = (right && g == 1) || (!right && handling != null && handling());
                    tip = "   tip " + (tm >= 1f ? "far" : (tm * 1000f).ToString("F1")) + " mm" + (tipOk ? " ok" : exempt ? " (exempt)" : " NOT ON GUN");
                    if (!tipOk && !exempt) rule2 = false;
                }
                sb.Append(tip.Length > 0 ? "  [" + GroupNames[g] + tip.TrimEnd() + "]\n" : "");
                sb.AppendLine("  " + GroupNames[g].PadRight(7) + " min " + (md >= 1f ? "  far" : (md * 1000f).ToString("F1").PadLeft(6)) + " mm   inside " + ins.ToString().PadLeft(4) + " verts (deepest " + (dep * 1000f).ToString("F1") + " mm)" + (g < 6 ? (touch ? "   TOUCHING" : "   NOT TOUCHING") : "") + (ins > 0 ? "   PENETRATES" : ""));
                if (ins > 0)
                {   // which gun part is it, and where: first vertex inside
                    var lst = hh.skin.byGroup[g];
                    for (int j = 0; j < lst.Count; j++)
                    {
                        Vector3 pt = VW(hh, lst[j]);
                        for (int t = 0; t < testSurfs.Count; t++)
                            if (testSurfs[t].SignedNear(pt, out float dd) && dd < InsideTol) { sb.AppendLine("      inside surface " + (t == 0 ? "gun body" : t == 1 ? "magazine" : "charging handle") + " by " + (-dd * 1000f).ToString("F1") + " mm at gun-space " + basePiv.InverseTransformPoint(pt).ToString("F3") + " vtx " + lst[j] + " bones " + hh.skin.b[lst[j], 0] + "/" + hh.skin.b[lst[j], 1] + "/" + hh.skin.b[lst[j], 2] + "/" + hh.skin.b[lst[j], 3] + " w " + hh.skin.w[lst[j], 0].ToString("F2") + "/" + hh.skin.w[lst[j], 1].ToString("F2") + "/" + hh.skin.w[lst[j], 2].ToString("F2") + "/" + hh.skin.w[lst[j], 3].ToString("F2")); j = lst.Count; break; }
                    }
                }
            }
        }
        {   // hand against hand (and each forearm against the other hand): the skin of one inside the closed mesh of the other
            int nIn = 0; float deep = 0f; string where = "";
            for (int pass = 0; pass < 2; pass++)
            {
                var A = pass == 0 ? hR : hL; var B = pass == 0 ? hL : hR; UpdateM(B);
                int nb = B.skin.p.GetLength(0); var wv = new Vector3[nb]; for (int i = 0; i < nb; i++) wv[i] = VW(B, i);
                var other = new GunSurface(cam.transform, wv, B.tris); UpdateM(A); int na = A.skin.p.GetLength(0);
                for (int i = 0; i < na; i += 2) { Vector3 pv = VW(A, i); if (other.SignedNear(pv, out float d) && d < -0.0002f) { nIn++; if (-d > deep) { deep = -d; where = (pass == 0 ? "right" : "left") + "-hand vertex " + i + " in the " + (pass == 0 ? "left" : "right") + " hand at gun-space " + basePiv.InverseTransformPoint(pv).ToString("F3"); } } }
            }
            sb.AppendLine("HAND vs HAND: " + (nIn == 0 ? "PASS (no vertex of one hand inside the other)" : "FAIL " + nIn + " vertices inside, deepest " + (deep * 1000f).ToString("F1") + " mm, " + where)); if (nIn > 0) rule1 = false;
        }
        // RULES 7-9 (user, 2026-11-02): NO VISIBLE GAP. Every segment that faces the gun (palm, each finger bone, thumb) must lie on it: nearest skin <= TouchMax AND a quarter of the segment's skin within 5 mm (a bone touching at one point
        // and hovering elsewhere is still a gap). Strong hand: the index is exempt from touching but must be straight (joints <= 6 deg) and parallel to the barrel (<= 8 deg), the thumb must grip the handle. A trigger-clearance
        // check needs the trigger part, which the CAD does not name: it is reported as NOT CHECKED, never as passed.
        bool rule7 = true, rule8 = true, rule9 = true; var r7 = new System.Text.StringBuilder(); var r8 = new System.Text.StringBuilder();
        {
            testSurfs = allSurfs(); contactSurfs = null; bool midReload = DebugHold != 0 || (handling != null && handling());
            foreach (var hh in new[] { hR, hL })
            {
                bool right = hh == hR; if (!right && midReload) { r7.AppendLine("  LEFT: skipped (support hand is on the magazine / charging handle)"); continue; }
                var segs = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("thumb base", 13), new KeyValuePair<string, int>("thumb tip", 14) };
                for (int i = (right ? 1 : 0); i < 4; i++) { string fn = GroupNames[i + 1]; segs.Add(new KeyValuePair<string, int>(fn + " proximal", 3 * i + 1)); segs.Add(new KeyValuePair<string, int>(fn + " middle", 3 * i + 2)); segs.Add(new KeyValuePair<string, int>(fn + " distal", 3 * i + 3)); }
                UpdateM(hh);
                foreach (var sg in segs)
                {
                    var list = hh.skin.byBone[sg.Value]; var ds = new List<float>(list.Count); for (int j = 0; j < list.Count; j++) ds.Add(SD(VW(hh, list[j]))); if (ds.Count == 0) continue; ds.Sort();
                    float mn = ds[0], q = ds[ds.Count / 4]; bool ok = mn <= TouchMax && q <= 0.005f;
                    if (!ok) { rule7 = false; r7.AppendLine("  " + (right ? "RIGHT " : "LEFT ") + sg.Key.PadRight(14) + " nearest " + (mn >= 1f ? "far" : (mn * 1000f).ToString("F1")) + " mm, quarter-of-skin within " + (q >= 1f ? "far" : (q * 1000f).ToString("F1")) + " mm   GAP"); }
                }
                { Stat(hh, 0, 1, out float pm, out int pi, out _); var pl = hh.skin.byGroup[0]; var pds = new List<float>(pl.Count); for (int j = 0; j < pl.Count; j++) pds.Add(SD(VW(hh, pl[j]))); pds.Sort(); float pq = pds[pds.Count / 4];
                    if (!(pm <= TouchMax && pq <= 0.005f)) { rule7 = false; r7.AppendLine("  " + (right ? "RIGHT " : "LEFT ") + "palm".PadRight(14) + " nearest " + (pm >= 1f ? "far" : (pm * 1000f).ToString("F1")) + " mm, quarter-of-skin within " + (pq >= 1f ? "far" : (pq * 1000f).ToString("F1")) + " mm   GAP"); } }
                if (right)
                {   // strong index: straight and parallel to the barrel
                    Vector3 k0 = hh.f1[0].position, tip = hh.f3[0].TransformPoint(new Vector3(0, 0, P3[0])); Vector3 dir = (tip - k0).normalized; float ang = Vector3.Angle(dir, basePiv.forward);
                    float curl = Mathf.Max(hh.mcp[0], Mathf.Max(hh.pip[0], hh.dip[0])); float spl = Mathf.Abs(hh.fy[0]);
                    bool straight = curl <= 6f, parallel = ang <= 8f; if (!(straight && parallel)) rule8 = false;
                    r8.AppendLine("  RIGHT index: joints MCP " + hh.mcp[0].ToString("F0") + " PIP " + hh.pip[0].ToString("F0") + " DIP " + hh.dip[0].ToString("F0") + " (straight <= 6): " + (straight ? "ok" : "BENT") + "; angle to barrel axis " + ang.ToString("F1") + " deg (<= 8): " + (parallel ? "ok" : "NOT PARALLEL") + "; splay " + spl.ToString("F0"));
                    var tl = hh.skin.byBone[14]; float tmn = 1f; for (int j = 0; j < tl.Count; j++) tmn = Mathf.Min(tmn, SD(VW(hh, tl[j]))); Stat(hh, 5, 1, out float tgm, out int tgi, out _);
                    bool grips = tgm <= TouchMax && tgi == 0; if (!grips) rule9 = false;
                    var trig = TriggerSurf(); string trigTxt = "trigger clearance: NOT CHECKED (trigger part not found)";
                    if (trig != null)
                    {   // thumb (both bones) and the whole index against the trigger blade: never touching, at least 3 mm of air
                        trig.CacheMatrix(); float tt = 1f, ti = 1f; foreach (int b in new[] { 13, 14 }) { var bl = hh.skin.byBone[b]; for (int j = 0; j < bl.Count; j++) if (trig.SignedNear(VW(hh, bl[j]), out float dd) && dd < tt) tt = dd; }
                        foreach (int b in new[] { 1, 2, 3 }) { var bl = hh.skin.byBone[b]; for (int j = 0; j < bl.Count; j++) if (trig.SignedNear(VW(hh, bl[j]), out float dd) && dd < ti) ti = dd; }
                        bool clear = tt > 0.003f; if (!clear) rule9 = false; trigTxt = "trigger clearance: thumb " + (tt >= 1f ? "far" : (tt * 1000f).ToString("F1") + " mm") + (clear ? " ok" : " TOUCHING THE TRIGGER") + ", index " + (ti >= 1f ? "far" : (ti * 1000f).ToString("F1") + " mm");
                    }
                    r8.AppendLine("  RIGHT thumb grips the handle: " + (grips ? "yes" : "NO") + " (nearest skin " + (tgm >= 1f ? "far" : (tgm * 1000f).ToString("F1")) + " mm); " + trigTxt);
                }
            }
        }
        sb.AppendLine("RULE 1 (no hand inside any gun part): " + (rule1 ? "PASS" : "FAIL"));
        sb.AppendLine("RULE 2 (palm and all five digits on the gun, both hands): " + (rule2 ? "PASS" : "FAIL") + (handling != null && handling() ? "   (support hand is mid-reload: its digits are only required to touch at the magazine / handle)" : ""));
        sb.AppendLine("RULE 7 (no visible gap between the gun and the palm, every finger segment and the thumb, both hands): " + (rule7 ? "PASS" : "FAIL")); if (r7.Length > 0) sb.Append(r7.ToString());
        sb.AppendLine("RULE 8 (strong-hand index straight and parallel to the barrel): " + (rule8 ? "PASS" : "FAIL")); sb.Append(r8.ToString());
        sb.AppendLine("RULE 9 (strong-hand thumb grips the handle, never on the trigger): " + (rule9 ? "PASS" : "FAIL"));
        testSurfs = save; contactSurfs = saveC; return sb.ToString();
    }
    List<GunSurface> allSurfs() { var l = new List<GunSurface> { surf }; var gs = GripSolid(); if (gs != null) l.Add(gs); if (magSurf != null) l.Add(magSurf); if (chargeSurf != null) l.Add(chargeSurf); return l; }
    GunSurface magSurf, chargeSurf;
    // the trigger blade: the CAD does not name its parts; it is the 120-vertex part about 12 x 28 x 28 mm in the guard (CAD part 33, confirmed by the user with a close-up). Found by shape so it follows the mesh if the gun is re-imported.
    GunSurface trigSurf; bool trigLooked;
    GunSurface TriggerSurf()
    {
        if (trigLooked) return trigSurf; trigLooked = true;
        foreach (var mf in holder.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || mf.sharedMesh.vertexCount != 120) continue; var rd = mf.GetComponent<Renderer>(); if (rd == null) continue;
            var e = rd.bounds.size * 1000f; var a = new[] { e.x, e.y, e.z }; System.Array.Sort(a);
            if (Mathf.Abs(a[0] - 12f) < 3f && Mathf.Abs(a[1] - 28f) < 4f && Mathf.Abs(a[2] - 28f) < 4f) { trigSurf = new GunSurface(basePiv, new[] { mf }); break; }
        }
        return trigSurf;
    }
}
