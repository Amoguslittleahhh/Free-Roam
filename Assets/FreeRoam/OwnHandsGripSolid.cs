using System.Collections.Generic;
using UnityEngine;

// The SAR-21 pistol grip in the CAD is a thin hollow frame, so a finger resting inside its opening counts as touching it and nothing makes the fingers wrap the outside. This builds an invisible, closed, solid
// copy of the grip (a stack of chamfered rectangles, in gun space, 1 mm inside the real outline) that is used only as one more surface for the fit, the conform step and the rules. It is never drawn.
public partial class OwnHands
{
    public static bool UseGripSolid = false;   // off: pose not yet re-solved against it
    GunSurface gripSolid;
    // station: y, zBack, zFront (mm, gun space); half width 15 mm
    static readonly float[][] GripSt = { new[] { -12f, -87f, -41f }, new[] { -30f, -96f, -48f }, new[] { -45f, -100f, -56f }, new[] { -60f, -105f, -64f }, new[] { -75f, -108f, -69f }, new[] { -90f, -107f, -71f }, new[] { -108f, -94f, -71f } };

    GunSurface GripSolid()
    {
        if (!UseGripSolid || basePiv == null) return null;
        if (gripSolid != null) return gripSolid;
        const float hw = 0.015f, ch = 0.006f; var V = new List<Vector3>(); var T = new List<int>(); int ns = GripSt.Length;
        foreach (var s in GripSt)
        {
            float y = s[0] * 0.001f, z0 = s[1] * 0.001f, z1 = s[2] * 0.001f;
            // octagon in the x-z plane, counter-clockwise seen from +y
            V.Add(basePiv.TransformPoint(new Vector3(-hw + ch, y, z0))); V.Add(basePiv.TransformPoint(new Vector3(hw - ch, y, z0)));
            V.Add(basePiv.TransformPoint(new Vector3(hw, y, z0 + ch))); V.Add(basePiv.TransformPoint(new Vector3(hw, y, z1 - ch)));
            V.Add(basePiv.TransformPoint(new Vector3(hw - ch, y, z1))); V.Add(basePiv.TransformPoint(new Vector3(-hw + ch, y, z1)));
            V.Add(basePiv.TransformPoint(new Vector3(-hw, y, z1 - ch))); V.Add(basePiv.TransformPoint(new Vector3(-hw, y, z0 + ch)));
        }
        for (int k = 0; k + 1 < ns; k++) for (int i = 0; i < 8; i++)
        { int a = k * 8 + i, b = k * 8 + (i + 1) % 8, c = (k + 1) * 8 + i, d = (k + 1) * 8 + (i + 1) % 8; T.Add(a); T.Add(c); T.Add(b); T.Add(b); T.Add(c); T.Add(d); }
        for (int i = 1; i < 7; i++) { T.Add(0); T.Add(i + 1); T.Add(i); }                                   // top cap
        int o = (ns - 1) * 8; for (int i = 1; i < 7; i++) { T.Add(o); T.Add(o + i); T.Add(o + i + 1); }   // bottom cap
        // make the winding outward: a closed mesh must have a positive signed volume in the gun's own (left-handed) space
        double vol = 0; for (int t = 0; t < T.Count; t += 3) { Vector3 a = basePiv.InverseTransformPoint(V[T[t]]), b = basePiv.InverseTransformPoint(V[T[t + 1]]), c = basePiv.InverseTransformPoint(V[T[t + 2]]); vol += Vector3.Dot(a, Vector3.Cross(b, c)); }
        if (vol < 0) for (int t = 0; t < T.Count; t += 3) { int tmp = T[t + 1]; T[t + 1] = T[t + 2]; T[t + 2] = tmp; }
        Debug.Log("[GripSolid] signed volume (before orientation fix) " + vol);
        gripSolid = new GunSurface(basePiv, V.ToArray(), T.ToArray()); gripSolid.CacheMatrix();
        return gripSolid;
    }
}
