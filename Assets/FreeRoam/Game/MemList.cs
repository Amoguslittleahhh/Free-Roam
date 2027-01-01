using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

// What the graphics memory is filled with, worked out from formats and counts, so that it also works in the finished game (-memlist writes it to the log) where Unity's own numbers are switched off.
public static class MemList
{
    static long Of(Texture t)
    {
        long b = 0; int w = t.width, h = t.height, mips = Mathf.Max(1, t.mipmapCount), d = t is Texture2DArray a ? a.depth : t is Texture3D v ? v.depth : t is Cubemap ? 6 : t is RenderTexture r0 && r0.dimension == UnityEngine.Rendering.TextureDimension.Cube ? 6 : 1; var f = t.graphicsFormat; uint bs = f == GraphicsFormat.None ? 4 : GraphicsFormatUtility.GetBlockSize(f), bw = f == GraphicsFormat.None ? 1 : GraphicsFormatUtility.GetBlockWidth(f), bh = f == GraphicsFormat.None ? 1 : GraphicsFormatUtility.GetBlockHeight(f);
        for (int i = 0; i < mips; i++) { b += (long)Mathf.CeilToInt(w / (float)bw) * Mathf.CeilToInt(h / (float)bh) * bs; w = Mathf.Max(1, w / 2); h = Mathf.Max(1, h / 2); } if (t is RenderTexture r) { b *= Mathf.Max(1, r.antiAliasing); if (r.depthStencilFormat != GraphicsFormat.None) b += (long)r.width * r.height * 4; } return b * d;
    }
    static long Of(Mesh m) { long b = 0; for (int i = 0; i < m.vertexBufferCount; i++) b += (long)m.vertexCount * m.GetVertexBufferStride(i); long n = 0; for (int s = 0; s < m.subMeshCount; s++) n += m.GetSubMesh(s).indexCount; if (m.lodCount > 1) n *= 2; return b + n * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16 ? 2 : 4); }
    public static string Text(System.Func<Object, string> path = null, int top = 40)
    {
        var s = new StringBuilder(); void Sum<T>(string n, System.Func<T, long> of) where T : Object
        {
            var l = new List<(long b, string n)>(); var g = new Dictionary<string, (long b, int n)>(); long all = 0; foreach (var o in Resources.FindObjectsOfTypeAll<T>()) { if (path != null && (path(o).StartsWith("Library") || path(o).StartsWith("Packages/com.unity.ui"))) continue; long b = of(o); all += b; string k = path != null && path(o) != "" ? System.IO.Path.GetDirectoryName(path(o)).Replace('\\', '/') : System.Text.RegularExpressions.Regex.Replace(o.name, "[0-9_ .-].*", ""); g.TryGetValue(k, out var q); g[k] = (q.b + b, q.n + 1); l.Add((b, o.name)); }
            s.Append("== " + n + " " + l.Count + ": " + all / 1048576 + " MB\n"); var p = new List<(long, string)>(); foreach (var kv in g) p.Add((kv.Value.b, kv.Key + " x" + kv.Value.n)); p.Sort((a, b) => b.Item1.CompareTo(a.Item1)); for (int i = 0; i < top && i < p.Count; i++) if (p[i].Item1 > 1 << 20) s.Append("   " + p[i].Item1 / 1048576 + " " + p[i].Item2 + "\n");
        }
        Sum<Texture>("textures", Of); Sum<Mesh>("meshes", Of); return s.ToString();
    }
}
