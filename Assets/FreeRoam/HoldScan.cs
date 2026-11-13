using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// A 3D scan of the player in game, for debugging a hold: every visible part of the gun, arms, hands and body, in the pose of this frame, written as a Wavefront OBJ
// (one object per part, coloured by what it is) plus a text report with the joint angles and finger-to-metal distances. Press F9 in play mode, or call HoldScan.Capture().
// Files go to HoldScans/<time>/ next to Assets. Coordinates are metres in the player camera's space (x right, y up, z forward), written mirrored in x for OBJ's right-handed axes.
public static class HoldScan
{
    public static string Capture(string folder = null)
    {
        var cam = Camera.main; if (cam == null) return "no camera";
        string dir = folder ?? System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "HoldScans", System.DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(dir);
        var parts = new List<Renderer>(cam.GetComponentsInChildren<Renderer>(false));
        foreach (var r in Object.FindObjectsByType<Renderer>())
            if (!parts.Contains(r) && (r.name.StartsWith("sar_") || r.transform.root.name.ToLowerInvariant().StartsWith("waist"))) parts.Add(r);
        Matrix4x4 toCam = cam.transform.worldToLocalMatrix;
        var obj = new StringBuilder("mtllib scan.mtl\n"); var mtl = new StringBuilder(); var made = new HashSet<string>(); int vbase = 1, nParts = 0, nTris = 0;
        foreach (var r in parts)
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r is LineRenderer || r is ParticleSystemRenderer || r is TrailRenderer) continue;
            Mesh m; Matrix4x4 l2w;
            if (r is SkinnedMeshRenderer smr)
            {
                if (smr.sharedMesh == null) continue;
                m = new Mesh(); smr.BakeMesh(m, true); l2w = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
            }
            else
            {
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                m = mf.sharedMesh; l2w = r.transform.localToWorldMatrix;
            }
            string cat = Category(r), name = PathOf(r.transform, cam.transform);
            if (made.Add(cat)) { var c = Colour(cat); mtl.Append("newmtl ").Append(cat).Append("\nKd ").Append(c.r.ToString("F3")).Append(' ').Append(c.g.ToString("F3")).Append(' ').Append(c.b.ToString("F3")).Append("\nd 1\n\n"); }
            obj.Append("o ").Append(name.Replace(' ', '_')).Append('\n').Append("usemtl ").Append(cat).Append('\n');
            var v = m.vertices;
            foreach (var p in v) { Vector3 q = toCam.MultiplyPoint3x4(l2w.MultiplyPoint3x4(p)); obj.Append("v ").Append((-q.x).ToString("F5")).Append(' ').Append(q.y.ToString("F5")).Append(' ').Append(q.z.ToString("F5")).Append('\n'); }
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s);
                for (int i = 0; i + 2 < t.Length; i += 3) { obj.Append("f ").Append(vbase + t[i]).Append(' ').Append(vbase + t[i + 2]).Append(' ').Append(vbase + t[i + 1]).Append('\n'); nTris++; }   // winding flipped with the mirrored x
            }
            vbase += v.Length; nParts++;
            if (r is SkinnedMeshRenderer) Object.Destroy(m);
        }
        File.WriteAllText(System.IO.Path.Combine(dir, "scan.obj"), obj.ToString()); File.WriteAllText(System.IO.Path.Combine(dir, "scan.mtl"), mtl.ToString());
        var rep = new StringBuilder();
        rep.AppendLine("HoldScan " + System.DateTime.Now + "  parts " + nParts + "  triangles " + nTris + "  (OBJ in camera space, metres, x mirrored)");
        OwnHands oh = null; foreach (var o in Object.FindObjectsByType<OwnHands>(FindObjectsInactive.Include)) if (o.Alive) oh = o;
        if (oh != null) { rep.Append(oh.ArmBodyReport()); rep.AppendLine(); rep.Append(oh.Report()); } else rep.AppendLine("(OwnHands not active: no finger report)");
        File.WriteAllText(System.IO.Path.Combine(dir, "report.txt"), rep.ToString());
        return dir;
    }

    static string PathOf(Transform t, Transform stop) { var sb = new StringBuilder(t.name); for (var p = t.parent; p != null && p != stop; p = p.parent) sb.Insert(0, p.name + "/"); return sb.ToString(); }
    static string Category(Renderer r)
    {
        string path = PathOf(r.transform, null).ToLowerInvariant();
        if (path.Contains("ownarms")) return path.Contains("r_palm") ? "hand_right" : path.Contains("l_palm") ? "hand_left" : "arms";
        if (path.Contains("artist_")) return path.Contains("l_") ? "artist_left" : "artist_right";
        if (path.Contains("waist") || path.Contains("body")) return "body";
        if (path.Contains("casing")) return "casing";
        return "gun";
    }
    static Color Colour(string cat)
    {
        switch (cat)
        {
            case "hand_right": return new Color(0.95f, 0.55f, 0.15f);
            case "hand_left": return new Color(0.2f, 0.55f, 0.95f);
            case "arms": return new Color(0.6f, 0.6f, 0.2f);
            case "body": return new Color(0.25f, 0.55f, 0.3f);
            case "casing": return new Color(0.8f, 0.7f, 0.2f);
            default: return new Color(0.55f, 0.55f, 0.6f);
        }
    }
}
