using System.Collections.Generic;
using UnityEngine;

// Debug: both hands' current skinned vertices and bone positions in gun space (metres), for the grip inspector (called through `unity command eval`).
public partial class OwnHands
{
    public string DumpHandsGun(string path)
    {
        var sb = new System.Text.StringBuilder(); int vb = 1;
        foreach (var kv in new[] { new KeyValuePair<string, Hand>("rh", hR), new KeyValuePair<string, Hand>("lh", hL) })
        {
            var h = kv.Value; if (h == null || h.skin == null) continue; UpdateM(h);
            sb.Append("o ").Append(kv.Key).Append('\n'); int n = h.skin.fw.Length / 4;
            for (int i = 0; i < n; i++) { var p = basePiv.InverseTransformPoint(VW(h, i)); sb.Append("v ").Append(p.x.ToString("F5")).Append(' ').Append(p.y.ToString("F5")).Append(' ').Append(p.z.ToString("F5")).Append('\n'); }
            for (int t = 0; t + 2 < h.tris.Length; t += 3) sb.Append("f ").Append(vb + h.tris[t]).Append(' ').Append(vb + h.tris[t + 1]).Append(' ').Append(vb + h.tris[t + 2]).Append('\n');
            vb += n;
            for (int b = 0; b < h.skin.bones.Length; b++) { var p = basePiv.InverseTransformPoint(h.skin.bones[b].position); sb.Append("# bone ").Append(kv.Key).Append(' ').Append(b).Append(' ').Append(p.x.ToString("F4")).Append(' ').Append(p.y.ToString("F4")).Append(' ').Append(p.z.ToString("F4")).Append('\n'); }
        }
        System.IO.File.WriteAllText(path, sb.ToString()); return "ok " + vb;
    }
    // debug: vertices of a hand that are inside the gun by more than 0.2 mm, with the conform lookup's view of them
    public string WhoInside(bool right)
    {
        var h = right ? hR : hL; UpdateM(h); var sb = new System.Text.StringBuilder(); testSurfs = allSurfs(); int n = h.skin.fw.Length / 4;
        var found = new System.Collections.Generic.List<(float d, int i)>();
        for (int i = 0; i < n; i++)
        {
            Vector3 w = VW(h, i); float d = 1f; for (int t = 0; t < testSurfs.Count; t++) if (testSurfs[t].NearC(w, 0.06f) && testSurfs[t].Signed(w, out float dd, out _, 2) && dd < d) d = dd;
            if (d < -0.0002f) found.Add((d, i));
        }
        found.Sort((x, y) => x.d.CompareTo(y.d));
        for (int c = 0; c < found.Count && c < 10; c++)
        {
            int i = found[c].i; int g = -1; for (int k = 0; k < 7; k++) if (h.skin.byGroup[k].Contains(i)) g = k; Vector3 w = VW(h, i); Vector3 gp = basePiv.InverseTransformPoint(w);
            sb.Append("v").Append(i).Append(" g").Append(g).Append(" d ").Append((found[c].d * 1000f).ToString("F1")).Append(" gunpos ").Append(gp.ToString("F3")).Append(" bones ");
            for (int k = 0; k < 4; k++) if (h.skin.fw[4 * i + k] > 0f) sb.Append(h.skin.fb[4 * i + k]).Append(":").Append(h.skin.fw[4 * i + k].ToString("F2")).Append(" ");
            sb.Append("| ");
        }
        sb.Append(" total inside ").Append(found.Count);
        return sb.ToString();
    }
    // debug: one vertex of a hand, conformed and not, with the other hand's distance at both places
    public string Probe(bool right, int i)
    {
        var h = right ? hR : hL; UpdateM(h); var sk = h.skin; int o = 4 * i; Vector3 w0 = Vector3.zero;
        for (int k = 0; k < 4; k++) { float wt = sk.fw[o + k]; if (wt > 0f) w0 += sk.M[sk.fb[o + k]].MultiplyPoint3x4(sk.fp0[o + k]) * wt; }
        Vector3 w1 = VW(h, i); int g = -1; for (int k = 0; k < 7; k++) if (sk.byGroup[k].Contains(i)) g = k;
        float d0 = 1f, d1 = 1f; if (handObs != null) { handObs.SignedNear(w0, out d0); handObs.SignedNear(w1, out d1); }
        return "v" + i + " group " + g + " moved " + h.moved[i] + " gun-space orig " + basePiv.InverseTransformPoint(w0).ToString("F4") + " now " + basePiv.InverseTransformPoint(w1).ToString("F4") + " handObs d orig " + (d0 * 1000f).ToString("F1") + " now " + (d1 * 1000f).ToString("F1") + " ConformSD orig " + (ConformSD(w0, out _) * 1000f).ToString("F1");
    }
    // debug: for each gun surface, the deepest vertex of a hand group (Signed, reach 2) with its position
    public string DeepestPerSurface(bool right, int group)
    {
        var h = right ? hR : hL; UpdateM(h); testSurfs = allSurfs(); var sb = new System.Text.StringBuilder();
        for (int t = 0; t < testSurfs.Count; t++)
        {
            var sf = testSurfs[t]; sf.CacheMatrix(); float worst = 1f; int wi = -1; Vector3 wp = Vector3.zero;
            foreach (int i in h.skin.byGroup[group]) { Vector3 w = VW(h, i); if (sf.NearC(w, 0.05f) && sf.Signed(w, out float d, out _, 2) && d < worst) { worst = d; wi = i; wp = w; } }
            string nm = sf == magSurf ? "mag" : sf == chargeSurf ? "charge" : t == 0 ? "body" : "part" + t;
            if (wi >= 0 && worst < 0.0002f) sb.Append(nm).Append(" v").Append(wi).Append(" d ").Append((worst * 1000f).ToString("F1")).Append(" at ").Append(basePiv.InverseTransformPoint(wp).ToString("F3")).Append(" | ");
        }
        return sb.ToString();
    }
    // debug: the 4 nearest vertices of a hand to a gun-space point, with group and moved flag
    public string NearestTo(bool right, Vector3 gunPos)
    {
        var h = right ? hR : hL; UpdateM(h); Vector3 q = basePiv.TransformPoint(gunPos); int n = h.skin.fw.Length / 4; var best = new List<KeyValuePair<float, int>>();
        for (int i = 0; i < n; i++) best.Add(new KeyValuePair<float, int>((VW(h, i) - q).sqrMagnitude, i));
        best.Sort((a, b) => a.Key.CompareTo(b.Key)); var sb = new System.Text.StringBuilder();
        for (int k = 0; k < 4; k++) { int i = best[k].Value; int g = -1; for (int j = 0; j < 7; j++) if (h.skin.byGroup[j].Contains(i)) g = j; sb.Append("v").Append(i).Append(" g").Append(g).Append(" d ").Append((Mathf.Sqrt(best[k].Key) * 1000f).ToString("F1")).Append("mm moved ").Append(h.moved[i]).Append(" | "); }
        return sb.ToString();
    }
    // The magazine surface for contact. (A closed box of the same size was tried: with it the firing hand's heel and thumb base sit inside the CAD magazine volume, which the real hand
    // cannot be, so the shell is used as it is.)
    static GunSurface MakeMagSurf(Transform mt) { return new GunSurface(mt, mt.GetComponentsInChildren<MeshFilter>(), true); }
}
