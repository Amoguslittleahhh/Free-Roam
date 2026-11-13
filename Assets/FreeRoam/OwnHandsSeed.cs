using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Contact-target seeding of a support-hand hold (magazine, charging handle). The hold is found from the real surfaces of the gun, not typed in:
//  1. every finger's reachable PAD positions are tabulated once (forward kinematics of the 3-joint chain over knuckle x middle x tip angles, tip coupled to the middle joint),
//  2. for a candidate wrist pose the palm is slid along its own normal onto the surface (palm gap ~0.5 mm), then each finger independently picks, among the reachable poses, the one whose pad
//     touches the contact surface (pad facing the surface, no joint centre closer than a finger radius) and which hugs the surface most (a wrap, not a hook),
//  3. the wrist pose (slide along the hand's right / forward axis, pitch, yaw, roll) is searched around the authored intent; the search scores the palm gap and the four fingers,
// RefineHold (exact skin test, SDF) then polishes the result. Everything is in gun space so it survives a different gun mesh.
public partial class OwnHands
{
    class Reach { public Vector3[] skin, palmSkin; public float m, p, d, t3; public Vector3 pad, padN, pip, mid1, dip, mid2, tip; }

    List<Reach>[] reachRet; float evalRes; bool seedRet;   // results of the iterators below
    IEnumerator BuildReach(Hand h)
    {
        var res = new List<Reach>[5]; float[] sm = (float[])h.mcp.Clone(), sp = (float[])h.pip.Clone(), sd = (float[])h.dip.Clone();
        for (int i = 0; i < 4; i++)
        {
            int tb = 3 * i + 3; var tl = h.skin.byTip[tb]; Vector3 c = Vector3.zero; int n = 0;
            foreach (int vi in tl) for (int k = 0; k < 4; k++) if (h.skin.b[vi, k] == tb) { c += h.skin.p[vi, k]; n++; break; }
            c /= Mathf.Max(1, n); res[i] = new List<Reach>(); var bone = h.skin.bones[tb];
            for (float m = 0f; m <= 90f; m += 5f)
                for (float p = 0f; p <= 105f; p += 5f)
                    foreach (float dk in new[] { 0.5f, 0.67f, 0.85f })
                    {
                        if (Over()) yield return null;
                        float d = Mathf.Min(70f, Mathf.Min(p + 10f, p * dk)); h.mcp[i] = m; h.pip[i] = p; h.dip[i] = d; h.ApplyFinger(i);
                        var r = new Reach { m = m, p = p, d = d };
                        r.pip = h.palm.InverseTransformPoint(h.f2[i].position); r.dip = h.palm.InverseTransformPoint(h.f3[i].position); r.tip = h.palm.InverseTransformPoint(h.f3[i].TransformPoint(new Vector3(0, 0, P3[i])));
                        r.mid1 = (r.pip + r.dip) * 0.5f; r.mid2 = (r.dip + r.tip) * 0.5f;
                        r.pad = h.palm.InverseTransformPoint(bone.TransformPoint(c)); r.padN = h.palm.InverseTransformDirection(bone.TransformDirection(Vector3.down)).normalized;
                        UpdateM(h); { var gl = h.skin.byGroup[i + 1]; int ns = 0; r.skin = new Vector3[(gl.Count + 4) / 5]; for (int j = 0; j < gl.Count; j += 5) r.skin[ns++] = h.palm.InverseTransformPoint(VW(h, gl[j])); }
                        res[i].Add(r);
                    }
            h.mcp[i] = sm[i]; h.pip[i] = sp[i]; h.dip[i] = sd[i]; h.ApplyFinger(i);
        }
        {   // thumb (index 4): three joints of the base bone plus roll, tip bone 14 for the pad
            float s0 = h.t0, s1 = h.t1, s2 = h.t2, s3 = h.t3; var tl = h.skin.byTip[14]; Vector3 c = Vector3.zero; int n = 0;
            foreach (int vi in tl) for (int k = 0; k < 4; k++) if (h.skin.b[vi, k] == 14) { c += h.skin.p[vi, k]; n++; break; }
            c /= Mathf.Max(1, n); res[4] = new List<Reach>(); var bone = h.skin.bones[14];
            for (float a0 = -45f; a0 <= 45f; a0 += 15f) for (float a1 = -70f; a1 <= 80f; a1 += 15f) for (float a2 = -5f; a2 <= 60f; a2 += 15f) foreach (float a3 in new[] { -25f, 0f, 25f })
            {
                if (Over()) yield return null;
                h.t0 = a0; h.t1 = a1; h.t2 = a2; h.t3 = a3; h.Apply();
                var r = new Reach { m = a0, p = a1, d = a2, t3 = a3 };
                r.pip = h.palm.InverseTransformPoint(h.thumb2.position); r.mid1 = (h.palm.InverseTransformPoint(h.thumb.position) + r.pip) * 0.5f;
                r.dip = h.palm.InverseTransformPoint(h.thumb2.TransformPoint(new Vector3(0, 0, 0.02f))); r.mid2 = h.palm.InverseTransformPoint(h.thumb2.TransformPoint(new Vector3(0, 0, 0.035f))); r.tip = h.palm.InverseTransformPoint(h.thumb2.TransformPoint(new Vector3(0, 0, 0.05f)));
                r.pad = h.palm.InverseTransformPoint(bone.TransformPoint(c)); r.padN = h.palm.InverseTransformDirection(bone.TransformDirection(Vector3.down)).normalized;
                UpdateM(h); { var gl = h.skin.byGroup[5]; int ns = 0; r.skin = new Vector3[(gl.Count + 3) / 4]; for (int j = 0; j < gl.Count; j += 4) r.skin[ns++] = h.palm.InverseTransformPoint(VW(h, gl[j])); var pl = h.skin.byGroup[0]; r.palmSkin = new Vector3[(pl.Count + 3) / 4]; ns = 0; for (int j = 0; j < pl.Count; j += 4) r.palmSkin[ns++] = h.palm.InverseTransformPoint(VW(h, pl[j])); }
                res[4].Add(r);
            }
            h.t0 = s0; h.t1 = s1; h.t2 = s2; h.t3 = s3; h.Apply();
        }
        reachRet = res;
    }

    float SDlist(Vector3 p, List<GunSurface> L, out Vector3 n)
    {
        float best = 1f; n = Vector3.up;
        for (int i = 0; i < L.Count; i++) if (L[i].SignedNear(p, out float d, out Vector3 nn) && d < best) { best = d; n = nn; }
        return best;
    }

    // Seeds gp (wrist offset, fwd, dorsal, finger angles) so the palm lies on and the four fingers' pads touch the contact surfaces. w0/fwd/dor: the authored intent in world space.
    IEnumerator SeedHold(Hand h, GripPose gp, float side, Vector3 w0, Vector3 fwd, Vector3 dor, List<GunSurface> contact, List<GunSurface>[] digitContact, string name, Vector3[] want = null)
    {   // want: per digit (index, middle, ring, little, thumb) the direction (gun space) the touched surface must face (a contact PATCH such as 'the right face of the handguard'); zero = any
        var sw = System.Diagnostics.Stopwatch.StartNew(); testSurfs = allSurfs(); UpdateM(h);
        PlaceHand(h, side, ShoulderL, w0, fwd, dor); for (int i = 0; i < 4; i++) h.fy[i] = gp.fy[i];
        yield return BuildReach(h); var reach = reachRet; lastReach = reach;
        // palm points in palm space (fingers open): where the palm skin is
        for (int i = 0; i < 4; i++) { h.mcp[i] = 0; h.pip[i] = 0; h.dip[i] = 0; } h.Apply(); UpdateM(h);
        var palmL = new List<Vector3>(); { var lst = h.skin.byGroup[0]; for (int j = 0; j < lst.Count; j += 4) palmL.Add(h.palm.InverseTransformPoint(VW(h, lst[j]))); }
        Quaternion baseRot = Quaternion.LookRotation(fwd, dor); Vector3 right = baseRot * Vector3.right;
        int[] chosen = new int[5]; var bestChoice = new int[5]; float bestTotal = float.MaxValue; Vector3 bestW = w0; Quaternion bestQ = baseRot; string bestInfo = ""; Matrix4x4 bestAt = gunCum; Quaternion bestAtQ = gunCumQ;   // (bestW / bestQ are world values: bestAt says when)
        Matrix4x4 rbAt = gunCum; Quaternion rbAtQ = gunCumQ;
        void rebase() { if (CumSame(rbAt, rbAtQ)) return; w0 = ToNow(w0, rbAt, rbAtQ); fwd = ToNowDir(fwd, rbAt, rbAtQ); dor = ToNowDir(dor, rbAt, rbAtQ); baseRot = ToNowQ(baseRot, rbAt, rbAtQ); right = ToNowDir(right, rbAt, rbAtQ); rbAt = gunCum; rbAtQ = gunCumQ; }

        IEnumerator evalCand(float[] x)
        {   // x: dr, df (m), pitch, yaw, roll (deg)
            rebase();
            Quaternion q = baseRot * Quaternion.Euler(x[2], x[3], x[4]); Vector3 dq = q * Vector3.up, fq = q * Vector3.forward;
            Vector3 wB = w0 + right * x[0] + fwd * x[1];
            Matrix4x4 eAt = gunCum; Quaternion eAtQ = gunCumQ; Vector3 palmPos = default(Vector3), wFinal = default(Vector3);
            void erb() { if (CumSame(eAt, eAtQ)) return; wB = ToNow(wB, eAt, eAtQ); q = ToNowQ(q, eAt, eAtQ); dq = ToNowDir(dq, eAt, eAtQ); fq = ToNowDir(fq, eAt, eAtQ); palmPos = ToNow(palmPos, eAt, eAtQ); wFinal = ToNow(wFinal, eAt, eAtQ); eAt = gunCum; eAtQ = gunCumQ; }   // world values kept across a yield follow the gun
            // seat the palm on the surface by sliding along its normal
            Func<float, float> minAll = s =>
            {
                Vector3 pc = wB - dq * s + fq * 0.05f; float m = 1f; for (int j = 0; j < palmL.Count; j++) { float d = SD(pc + q * palmL[j]); if (d < m) m = d; } return m;
            };
            float sSeat = -0.03f; bool ok = true; float prevS = -0.03f;
            if (minAll(-0.03f) < 0.0007f) { ok = false; }
            else
            {
                bool hit = false;
                for (float s = -0.028f; s <= 0.05f; s += 0.002f) { if (Over()) { yield return null; erb(); } if (minAll(s) < 0.0007f) { hit = true; float lo = prevS, hi = s; for (int b = 0; b < 8; b++) { float mid = 0.5f * (lo + hi); if (minAll(mid) >= 0.0005f) lo = mid; else hi = mid; } sSeat = lo; break; } prevS = s; }
                if (!hit) { ok = false; sSeat = 0.05f; }
            }
            palmPos = wB - dq * sSeat + fq * 0.05f; wFinal = wB - dq * sSeat;
            float gapC = 1f; int cov = 0; { float m = 1f; for (int j = 0; j < palmL.Count; j++) { Vector3 pp = palmPos + q * palmL[j]; float d; if (contact == null) d = SD(pp); else d = SDlist(pp, contact, out _); if (d < m) m = d; if (d < 0.003f) cov++; } gapC = m; }
            float cost = (ok ? 0f : 0.5f) + 20f * Mathf.Max(0f, Mathf.Min(gapC, 0.05f) - 0.0008f) + 0.3f * (Mathf.Abs(x[0]) + Mathf.Abs(x[1])) + 0.0003f * (Mathf.Abs(x[2]) + Mathf.Abs(x[3]) + Mathf.Abs(x[4]));
            if (curlM != null && palmL.Count > 0) cost += 0.8f * (1f - Mathf.Min(1f, (float)cov / palmL.Count / 0.5f));   // support hand: the palm must lie FLAT on the guard (half of its skin within 3 mm), not rest on one edge: the root of the gap (user, 2026-11-02)
            string info = "seat " + (sSeat * 1000f).ToString("F1") + " gap " + (gapC * 1000f).ToString("F1");
            for (int i = 0; i < 5; i++)
            {
                int cFar = 0, cIn = 0, cSkin = 0, cPalm = 0, cFace = 0, cOk = 0, cObs = 0;
                var L = digitContact != null && i < digitContact.Length && digitContact[i] != null ? digitContact[i] : contact; float bestW2 = float.MaxValue, nearest = 1f; int bi = -1;
                for (int e = 0; e < reach[i].Count; e++)
                {
                    if ((e & 7) == 0 && Over()) { yield return null; erb(); }
                    var r = reach[i][e]; Vector3 pw = palmPos + q * r.pad; Vector3 nn; float dp = L == null ? SD(pw) : SDlist(pw, L, out nn);
                    if (dp < -0.0003f) { cIn++; continue; }
                    if (dp > 0.0030f) { cFar++; if (dp < nearest) nearest = dp; continue; }
                    // joint centres must clear the metal by about a finger radius
                    float s1 = SD(palmPos + q * r.pip), s2 = SD(palmPos + q * r.mid1), s3 = SD(palmPos + q * r.dip), s4 = SD(palmPos + q * r.mid2);
                    { bool bad = false; for (int k = 0; k < r.skin.Length; k++) if (SD(palmPos + q * r.skin[k]) < 0.0001f) { bad = true; break; } if (bad) { cSkin++; bool wasOn = obsOn; obsOn = false; bool still = false; for (int k = 0; k < r.skin.Length; k++) if (SD(palmPos + q * r.skin[k]) < 0.0001f) { still = true; break; } obsOn = wasOn; if (!still) cObs++; continue; } if (r.palmSkin != null) { for (int k = 0; k < r.palmSkin.Length; k++) if (SD(palmPos + q * r.palmSkin[k]) < -0.0008f) { bad = true; break; } /* thumb may press the palm skin up to 0.8 mm; the exact pass re-seats the palm */ if (bad) { cPalm++; continue; } } }   // the glove skin itself (sampled) may not be inside the metal
                    // the pad must face the surface it touches
                    Vector3 sn = Vector3.up; if (L == null) { foreach (var gs in testSurfs) if (gs.SignedNear(pw, out float dd, out Vector3 n2) && dd <= dp + 1e-4f) sn = n2; } else SDlist(pw, L, out sn);
                    if (Vector3.Dot(q * r.padN, sn) > -0.2f) { cFace++; continue; }
                    if (want != null && want[i].sqrMagnitude > 0.1f && Vector3.Dot(sn, basePiv.TransformDirection(want[i]).normalized) < 0.4f) { cFace++; continue; }
                    cOk++;
                    float wrap = Mathf.Min(s1, 0.04f) + Mathf.Min(s2, 0.04f) + Mathf.Min(s3, 0.04f) + Mathf.Min(s4, 0.04f);
                    if (i == 4) wrap = 0.005f * (Mathf.Abs(r.m - gp.th[0]) + Mathf.Abs(r.p - gp.th[1]) + Mathf.Abs(r.d - gp.th[2]));   // thumb: the entry nearest the authored thumb
                    else if (curlM != null) wrap = 0.1f * wrap + 0.001f * CurlDev(i, r.m, r.p, r.d);   // support hand on the handguard: the natural curl first, hugging the surface only as a tie-break
                    if (wrap < bestW2) { bestW2 = wrap; bi = e; }
                }
                if (bi >= 0) { cost += bestW2 * (curlM != null && i < 4 ? 2f : 0.2f); chosen[i] = bi; info += " | " + (i == 4 ? "thumb" : GroupNames[i + 1]) + " ok"; }
                else { cost += (i == 4 ? 0.15f : 0.06f) + 2f * Mathf.Min(nearest, 0.1f); chosen[i] = -1; info += " | " + (i == 4 ? "thumb" : GroupNames[i + 1]) + " NO(" + (nearest * 1000f).ToString("F0") + " far" + cFar + " in" + cIn + " skin" + cSkin + "(by other hand " + cObs + ") palm" + cPalm + " face" + cFace + ")"; }
            }
            if (cost < bestTotal) { bestTotal = cost; bestW = wFinal; bestQ = q; bestAt = eAt; bestAtQ = eAtQ; Array.Copy(chosen, bestChoice, 5); bestInfo = info; }
            evalRes = cost;
        }

        var rng = new System.Random(side > 0 ? 3 : 7); float[] lo = { -0.04f, -0.04f, -30f, -30f, -30f }, hi = { 0.04f, 0.04f, 30f, 30f, 30f };
        var pool = new List<(float c, float[] x)>(); yield return evalCand(new float[5]); pool.Add((evalRes, new float[5]));
        for (int n = 0; n < 700; n++) { var x = new float[5]; for (int k = 0; k < 5; k++) x[k] = Mathf.Lerp(lo[k], hi[k], (float)rng.NextDouble()); yield return evalCand(x); pool.Add((evalRes, x)); }
        pool.Sort((a, b) => a.c.CompareTo(b.c));
        for (int s0 = 0; s0 < 6; s0++)
        {
            var x = (float[])pool[s0].x.Clone(); float cx = pool[s0].c; float[] st = { 0.008f, 0.008f, 6f, 6f, 6f };
            for (int round = 0; round < 4; round++)
            {
                for (int it = 0; it < 6; it++)
                {
                    bool moved = false;
                    for (int k = 0; k < 5; k++) for (int sg = -1; sg <= 1; sg += 2)
                    {
                        float old = x[k]; x[k] = Mathf.Clamp(old + sg * st[k], lo[k], hi[k]); if (x[k] == old) continue;
                        yield return evalCand(x); float c2 = evalRes; if (c2 < cx - 1e-6f) { cx = c2; moved = true; } else x[k] = old;
                    }
                    if (!moved) break;
                }
                for (int k = 0; k < 5; k++) st[k] *= 0.5f;
            }
        }
        // write the best candidate back
        rebase(); Quaternion qb = ToNowQ(bestQ, bestAt, bestAtQ); var wl = ToNow(bestW, bestAt, bestAtQ);
        for (int i = 0; i < 4; i++) if (bestChoice[i] >= 0) { var r = reach[i][bestChoice[i]]; gp.mcp[i] = r.m; gp.pip[i] = r.p; gp.dip[i] = r.d; }
        if (bestChoice[4] >= 0) { var r = reach[4][bestChoice[4]]; gp.th = new[] { r.m, r.p, r.d, r.t3 }; }
        gp.wrist += basePiv.InverseTransformVector(wl - w0); gp.fwd = basePiv.InverseTransformDirection(qb * Vector3.forward).normalized; gp.dorsal = basePiv.InverseTransformDirection(qb * Vector3.up).normalized;
        bool all = true; for (int i = 0; i < 5; i++) if (bestChoice[i] < 0) all = false;
        SolveLog("SeedHold " + name + " (" + sw.ElapsedMilliseconds + " ms) cost " + bestTotal.ToString("F4") + " all pads reachable: " + all + " | " + bestInfo + " | wrist shift (mm) " + ((wl - w0) * 1000f).ToString("F1"));
        seedRet = all;
    }

    List<Reach>[] lastReach;

    // Support hand on the handguard: preferred natural wrap (degrees) of index..little, progressive curl toward the little finger (real grasp of a ~55 mm member: MCP 45-60, PIP 55-80, DIP 25-35;
    // research_notes/sar21_grip_anatomy.md section 2 and the army / M09 photos). null = no preference (magazine, handle).
    float[] curlM, curlP, curlD;
    float CurlDev(int i, float m, float p, float d) { return Mathf.Abs(p - curlP[i]) + 0.6f * Mathf.Abs(m - curlM[i]) + 0.4f * Mathf.Abs(d - curlD[i]); }

    // pad gap of digit g (0 palm, 1..4 fingers, 5 thumb) against that digit's own contact surfaces
    float DigitGap(Hand h, int g, List<GunSurface> contact, List<GunSurface>[] dc)
    {
        var save = contactSurfs; contactSurfs = (g >= 1 && dc != null && g - 1 < dc.Length && dc[g - 1] != null) ? dc[g - 1] : contact;
        float r; if (g == 0) { Stat(h, 0, 1, out r, out _, out _); } else r = TipMin(h, g == 5 ? 14 : 3 * (g - 1) + 3);
        contactSurfs = save; return r;
    }
    int InsideCount(Hand h, int g) { var save = contactSurfs; var tol = InsideTol; InsideTol = 0.0001f; contactSurfs = null; Stat(h, g, 1, out _, out int ins, out _); contactSurfs = save; InsideTol = tol; return ins; }   // strict while solving: 0.1 mm clear

    // Exact check of a hold on the real skin: returns the number of failing groups (anything inside, palm or pad more than 1.3 mm off the contact surface)
    int HoldFails(Hand h, List<GunSurface> contact, List<GunSurface>[] dc, string name, bool log)
    {
        int fails = 0; string l = "HoldCheck " + name + ":";
        for (int g = 0; g <= 5; g++)
        {
            int ins = InsideCount(h, g); float gap = DigitGap(h, g, contact, dc); bool bad = ins > 0 || gap > 0.0013f; if (bad) fails++;
            l += " " + GroupNames[g] + " " + (gap >= 1f ? "far" : (gap * 1000f).ToString("F1")) + (ins > 0 ? "/IN" + ins : "") + (bad ? " FAIL;" : ";");
        }
        if (log) SolveLog(l); return fails;
    }

    // Finishes a seeded hold on the true skin: each finger and the thumb are searched on a fine grid around the seed (whole range when the seed found nothing) for the pose whose pad touches
    // (within 1.3 mm) with no vertex of the finger inside the metal and the finger hugging the surface the most.
    IEnumerator FinishFingers(Hand h, GripPose gp, float side, Vector3 w0, Vector3 fwd, Vector3 dor, List<GunSurface> contact, List<GunSurface>[] dc, string name)
    {
        testSurfs = allSurfs(); Vector3 wP = basePiv.TransformPoint(gp.wrist) - basePiv.TransformPoint(gp.wrist) + w0;
        PlaceHand(h, side, ShoulderL, w0, fwd, dor);
        for (int i = 0; i < 4; i++) { h.mcp[i] = gp.mcp[i]; h.pip[i] = gp.pip[i]; h.dip[i] = gp.dip[i]; h.fy[i] = gp.fy[i]; h.ApplyFinger(i); }
        h.t0 = gp.th[0]; h.t1 = gp.th[1]; h.t2 = gp.th[2]; h.t3 = gp.th.Length > 3 ? gp.th[3] : 0f; h.Apply(); UpdateM(h);
        for (int i = 0; i < 4; i++)
        {
            int g = i + 1; float m0 = gp.mcp[i], p0 = gp.pip[i]; float bestScore = float.MaxValue; float bm = m0, bp = p0, bd = gp.dip[i]; bool found = false;
            for (int pass = 0; pass < 2 && !found; pass++)
            {
                float rm = pass == 0 ? 8f : 100f, rp = pass == 0 ? 8f : 110f, st = pass == 0 ? 1f : 3f;
                for (float m = Mathf.Max(0f, m0 - rm); m <= Mathf.Min(90f, m0 + rm); m += st)
                    for (float p = Mathf.Max(0f, p0 - rp); p <= Mathf.Min(105f, p0 + rp); p += st)
                        foreach (float dk in new[] { 0.45f, 0.55f, 0.65f, 0.75f, 0.85f, 0.95f })
                        {
                            if (Over()) yield return null;
                            float d = Mathf.Min(70f, Mathf.Min(p + 10f, p * dk)); h.mcp[i] = m; h.pip[i] = p; h.dip[i] = d; h.ApplyFinger(i); UpdateM(h);
                            float gap = DigitGap(h, g, contact, dc); if (gap > 0.0013f || gap < 0.0001f) continue;
                            if (InsideCount(h, g) > 0) continue;
                            float wrap = Mathf.Min(BoneMin(h, 3 * i + 1, 3), 0.03f) + Mathf.Min(BoneMin(h, 3 * i + 2, 2), 0.03f) + 0.5f * Mathf.Abs(gap - 0.0005f);
                            if (curlM != null) wrap = 1f * wrap + 0.00008f * CurlDev(i, m, p, d);   // support hand on the handguard: natural curl preferred over hugging
                            if (wrap < bestScore) { bestScore = wrap; bm = m; bp = p; bd = d; found = true; }
                        }
            }
            h.mcp[i] = bm; h.pip[i] = bp; h.dip[i] = bd; h.ApplyFinger(i); gp.mcp[i] = bm; gp.pip[i] = bp; gp.dip[i] = bd;
        }
        {   // thumb: fine grid around the seed, the pose nearest the seed that touches with its pad and has nothing inside
            float a0 = gp.th[0], a1 = gp.th[1], a2 = gp.th[2], a3 = gp.th.Length > 3 ? gp.th[3] : 0f; float bestC = float.MaxValue; var bt = new[] { a0, a1, a2, a3 };
            for (int pass = 0; pass < 2; pass++)
            {
                float st = pass == 0 ? 3f : 6f, rng = pass == 0 ? 15f : 45f;
                for (float t0 = a0 - rng; t0 <= a0 + rng; t0 += st) for (float t1 = a1 - rng; t1 <= a1 + rng; t1 += st) for (float t2 = Mathf.Max(-5f, a2 - rng); t2 <= a2 + rng; t2 += st) foreach (float t3 in new[] { a3 - 15f, a3, a3 + 15f })
                {
                    if (Over()) yield return null;
                    h.t0 = t0; h.t1 = t1; h.t2 = t2; h.t3 = t3; h.Apply(); UpdateM(h);
                    float gap = DigitGap(h, 5, contact, dc); if (gap > 0.0013f || gap < 0.0001f) continue;
                    if (InsideCount(h, 5) > 0 || InsideCount(h, 0) > 0) continue;
                    float c = Mathf.Abs(t0 - a0) + Mathf.Abs(t1 - a1) + Mathf.Abs(t2 - a2) + 0.5f * Mathf.Abs(t3 - a3);
                    if (curlM != null) c += 2f * Mathf.Max(0f, 15f - t2);   // support thumb: a relaxed thumb has its tip joint slightly flexed (not hyperextended / dead straight); a GUESS, no photo shows the left side
                    if (c < bestC) { bestC = c; bt = new[] { t0, t1, t2, t3 }; }
                }
                if (bestC < float.MaxValue) break;
            }
            h.t0 = bt[0]; h.t1 = bt[1]; h.t2 = bt[2]; h.t3 = bt[3]; h.Apply(); gp.th = (float[])bt.Clone();
        }
        UpdateM(h);
    }

    static GripPose CopyPose(GripPose g) { return new GripPose { wrist = g.wrist, fwd = g.fwd, dorsal = g.dorsal, mcp = (float[])g.mcp.Clone(), pip = (float[])g.pip.Clone(), dip = (float[])g.dip.Clone(), fy = (float[])g.fy.Clone(), th = (float[])g.th.Clone() }; }
    static void CopyInto(GripPose from, GripPose to) { to.wrist = from.wrist; to.fwd = from.fwd; to.dorsal = from.dorsal; to.mcp = (float[])from.mcp.Clone(); to.pip = (float[])from.pip.Clone(); to.dip = (float[])from.dip.Clone(); to.fy = (float[])from.fy.Clone(); to.th = (float[])from.th.Clone(); }

    // A support-hand hold from contact targets: seed (wrist pose + pads from the reachable-pose tables), then up to four rounds of exact finger / thumb fitting and re-seating the palm, then the
    // exact check. Only when that still fails is the stochastic polish (RefineHold) tried, and it is kept only if it fails less. anchor: the object the hand is authored relative to (world).
    IEnumerator SolveSupport(Hand h, GripPose gp, Transform anchor, string name, List<GunSurface> contact, List<GunSurface>[] dc, Vector3[] want)
    {
        BuildHandObstacle(); obsOn = true;
        if (name == "support") { curlM = new[] { 58f, 62f, 66f, 66f }; curlP = new[] { 50f, 56f, 60f, 62f }; curlD = new[] { 26f, 30f, 32f, 32f }; }   // tight wrap with the pads flat on the guard, read by eye from the user's close-up of the support fingers round the handguard (Reference/SAR21/photos/user_support_ref_2)
        try { yield return SolveSupportCore(h, gp, anchor, name, contact, dc, want); } finally { obsOn = false; curlM = curlP = curlD = null; }
    }
    IEnumerator SolveSupportCore(Hand h, GripPose gp, Transform anchor, string name, List<GunSurface> contact, List<GunSurface>[] dc, Vector3[] want)
    {
        Vector3 W0() { return anchor.position + basePiv.TransformVector(gp.wrist); }
        Vector3 F() { return basePiv.TransformDirection(gp.fwd).normalized; }
        Vector3 D() { return basePiv.TransformDirection(gp.dorsal).normalized; }
        SolveStage = name + ": seed"; yield return SeedHold(h, gp, -1f, W0(), F(), D(), contact, dc, name, want);
        int fails = 99; GripPose best = null; int bestFails = 99;
        for (int it = 0; it < 7; it++)
        {
            SolveStage = name + ": fingers, round " + it; yield return FinishFingers(h, gp, -1f, W0(), F(), D(), contact, dc, name);
            float g0 = DigitGap(h, 0, contact, dc); int ins = InsideCount(h, 0);
            fails = HoldFails(h, contact, dc, name + " round " + it, true); if (fails == 0) { supRet = true; yield break; }
            if (fails < bestFails) { bestFails = fails; best = CopyPose(gp); }
            if (ins == 0 && g0 > 0.0009f && g0 < 0.02f) gp.wrist -= basePiv.InverseTransformVector(D() * Mathf.Min(g0 - 0.0004f, 0.003f));
            else gp.wrist += basePiv.InverseTransformVector(D() * 0.0002f * (it + 1));   // palm fine but a finger is within 0.1 mm of the metal: back the hand off a little so the fingers are fitted again with room
        }
        if (best != null) { CopyInto(best, gp); fails = bestFails; }
        var snap = CopyPose(gp);
        SolveStage = name + ": polish"; yield return RefineHold(h, gp, -1f, ShoulderL, W0(), F(), D(), new[] { 0, 1, 2, 3 }, false, contact, name, true, dc);
        testSurfs = allSurfs(); PlaceHand(h, -1f, ShoulderL, W0(), F(), D()); h.Apply(); UpdateM(h);
        int f2 = HoldFails(h, contact, dc, name + " after polish", true);
        if (f2 > fails) { CopyInto(snap, gp); PlaceHand(h, -1f, ShoulderL, W0(), F(), D()); for (int i = 0; i < 4; i++) { h.mcp[i] = gp.mcp[i]; h.pip[i] = gp.pip[i]; h.dip[i] = gp.dip[i]; h.ApplyFinger(i); } h.t0 = gp.th[0]; h.t1 = gp.th[1]; h.t2 = gp.th[2]; h.t3 = gp.th.Length > 3 ? gp.th[3] : 0f; h.Apply(); UpdateM(h); f2 = fails; }
        supRet = f2 == 0;
    }
}
