using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// A car model has up to 75 pieces of 56 materials, and each piece is a draw of its own, three times a frame, also for a car 200 m down the road. From FAR metres on a car is drawn as this plain copy of itself:
// its small pieces in three (matt, glossy, metal) that take their mean colours from a small palette; the paint, the lamps and the glass stay as they are. Its detail levels are those of the model. Made once for each model.
public static class CarLod
{
    public const float FAR = 38f;
    public class Part { public Mesh mesh; public Material[] mats; }   // a null material: the car's own copy goes there (see own)
    static readonly Dictionary<Mesh, Part> parts = new Dictionary<Mesh, Part>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { foreach (var p in parts.Values) if (p != null) Object.Destroy(p.mesh); parts.Clear(); }
    static readonly int idColor = Shader.PropertyToID("baseColorFactor"), idTex = Shader.PropertyToID("baseColorTexture"), idMetal = Shader.PropertyToID("metallicFactor"), idRough = Shader.PropertyToID("roughnessFactor"), idGlow = Shader.PropertyToID("emissiveFactor");

    // 0-2: goes into the palette piece of that kind; -1: stays a piece of its own
    static int Bin(Material m)
    {
        if (!m || m.renderQueue >= 2450 || !m.HasProperty(idColor) || !m.HasProperty(idMetal) || !m.HasProperty(idRough)) return -1;
        if (m.HasProperty(idGlow) && m.GetColor(idGlow).maxColorComponent > 0.02f) return -1;
        return m.GetFloat(idMetal) > 0.5f ? 2 : m.GetFloat(idRough) < 0.45f ? 1 : 0;
    }
    static bool TwoSided(Material m) => m.HasFloat("_Cull") && m.GetFloat("_Cull") < 0.5f;
    // a picture as 64 x 64 readable points
    static Color[] Small(Texture t)
    {
        var rt = RenderTexture.GetTemporary(64, 64, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(t, rt); var was = RenderTexture.active; RenderTexture.active = rt;
        var x = new Texture2D(64, 64, TextureFormat.RGBA32, false); x.ReadPixels(new Rect(0, 0, 64, 64), 0, 0); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); var c = x.GetPixels(); Object.Destroy(x); return c;
    }

    // own: this material is copied for every car (paint, lamps)
    public static Part Get(Mesh m, Material[] mats, System.Func<Material, bool> own)
    {
        if (!m) return null; if (parts.TryGetValue(m, out var part) && (part == null || part.mesh)) return part;
        parts[m] = null; if (!m.isReadable || m.subMeshCount < 6 || mats.Length < m.subMeshCount) return null;
        int first = 0; for (; first < m.lodCount - 1; first++) { long n = 0; for (int s = 0; s < m.subMeshCount; s++) n += m.GetLod(s, first).indexCount / 3; if (n <= 180000) break; }
        int levels = Mathf.Max(1, m.lodCount) - first;
        // which piece of the copy each piece of the car goes to
        var to = new int[m.subMeshCount]; var slot = new int[m.subMeshCount]; var outMats = new List<Material>(); var keep = new Dictionary<Material, int>(); var glass = new Dictionary<int, int>(); var twoSided = new bool[3]; var bins = new int[] { -1, -1, -1 }; var colours = new List<Color>[3]; var sum = new Vector2[3];
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var q = mats[s]; int b = q && own(q) ? -1 : Bin(q);
            if (b < 0)
            {
                if (!q) { to[s] = -1; continue; } slot[s] = -1;
                bool clear = q.renderQueue >= 2900 && !own(q) && q.HasProperty(idColor) && !(q.HasProperty(idTex) && q.GetTexture(idTex)); int tint = clear ? Mathf.RoundToInt(q.GetColor(idColor).a * 3f) : 0;   // panes that let about the same light through are one
                if (clear && glass.TryGetValue(tint, out to[s])) continue; if (keep.TryGetValue(q, out to[s])) continue;
                keep[q] = to[s] = outMats.Count; outMats.Add(q); if (clear) glass[tint] = to[s]; continue;
            }
            twoSided[b] |= TwoSided(q);
            if (bins[b] < 0) { bins[b] = outMats.Count; outMats.Add(null); colours[b] = new List<Color>(); }
            to[s] = bins[b]; slot[s] = colours[b].Count; colours[b].Add(q.GetColor(idColor)); sum[b] += new Vector2(q.GetFloat(idMetal), 1f - q.GetFloat(idRough));
        }
        if (outMats.Count > m.subMeshCount * 0.7f) return null;   // nothing to win
        var tris = new List<int>[outMats.Count, levels]; for (int i = 0; i < outMats.Count; i++) for (int l = 0; l < levels; l++) tris[i, l] = new List<int>();
        var v = new List<Vector3>(); var nr = new List<Vector3>(); var tg = new List<Vector4>(); var uv = new List<Vector2>(); var map = new Dictionary<int, int>();
        using (var all = Mesh.AcquireReadOnlyMeshData(m))
        {
            var d = all[0]; bool wide = d.indexFormat == IndexFormat.UInt32; var i4 = wide ? d.GetIndexData<int>() : default; var i2 = wide ? default : d.GetIndexData<ushort>(); int c = d.vertexCount;
            using var V = new NativeArray<Vector3>(c, Allocator.Temp); d.GetVertices(V); using var N = new NativeArray<Vector3>(c, Allocator.Temp); if (d.HasVertexAttribute(VertexAttribute.Normal)) d.GetNormals(N);
            using var T = new NativeArray<Vector4>(c, Allocator.Temp); if (d.HasVertexAttribute(VertexAttribute.Tangent)) d.GetTangents(T); using var U = new NativeArray<Vector2>(c, Allocator.Temp); if (d.HasVertexAttribute(VertexAttribute.TexCoord0)) d.GetUVs(0, U);
            for (int s = 0; s < m.subMeshCount; s++)
            {
                if (to[s] < 0) continue; var sd = m.GetSubMesh(s); if (sd.topology != MeshTopology.Triangles) continue; map.Clear();
                for (int l = 0; l < levels; l++)
                {
                    var r = m.GetLod(s, first + l); var list = tris[to[s], l];
                    for (int i = 0; i < (int)r.indexCount; i++)
                    {
                        int k = sd.indexStart + (int)r.indexStart + i, o = (wide ? i4[k] : i2[k]) + sd.baseVertex;
                        if (!map.TryGetValue(o, out int n)) { map[o] = n = v.Count; v.Add(V[o]); nr.Add(N[o]); tg.Add(T[o]); uv.Add(slot[s] < 0 ? U[o] : new Vector2((slot[s] + 0.5f) / 64f, 0.5f)); }
                        list.Add(n);
                    }
                }
                if (slot[s] >= 0 && mats[s].HasProperty(idTex) && mats[s].GetTexture(idTex) is Texture pic && pic && map.Count > 0)
                {   // the mean colour of the part of the picture this piece uses
                    var px = Small(pic); var mean = Color.clear; foreach (int o in map.Keys) mean += px[Mathf.Clamp((int)(Mathf.Repeat(U[o].y, 1f) * 64f), 0, 63) * 64 + Mathf.Clamp((int)(Mathf.Repeat(U[o].x, 1f) * 64f), 0, 63)].linear;
                    int b = System.Array.IndexOf(bins, to[s]); colours[b][slot[s]] = (colours[b][slot[s]].linear * (mean / map.Count)).gamma;
                }
            }
        }
        for (int b = 0; b < 3; b++)
        {
            if (bins[b] < 0) continue; int n = colours[b].Count; if (n > 64) return null;
            var t = new Texture2D(64, 1, TextureFormat.RGBA32, false) { name = m.name + " palette", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; for (int i = 0; i < n; i++) { var c = colours[b][i]; c.a = 1f; t.SetPixel(i, 0, c); } t.Apply(false, true);
            var q = outMats[bins[b]] = GameKit.Mat(Color.white, sum[b].y / n, sum[b].x / n, t, key: m.name + m.GetHashCode() + " far" + b); if (twoSided[b]) q.SetFloat("_Cull", 0f);
        }
        var mesh = new Mesh { name = m.name + " far", indexFormat = IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetNormals(nr); mesh.SetTangents(tg); mesh.SetUVs(0, uv); mesh.subMeshCount = outMats.Count;
        for (int i = 0; i < outMats.Count; i++) { var all = new List<int>(); for (int l = 0; l < levels; l++) all.AddRange(tris[i, l]); mesh.SetTriangles(all, i, false); }
        mesh.RecalculateBounds();
        if (levels > 1)
        {
            mesh.lodCount = levels; for (int i = 0; i < outMats.Count; i++) { uint at = 0; for (int l = 0; l < levels; l++) { uint n = (uint)tris[i, l].Count; mesh.SetLod(i, l, new MeshLodRange(at, n)); at += n; } }
            var curve = m.lodSelectionCurve; curve.lodBias -= first; mesh.lodSelectionCurve = curve;   // the same shape at the same distance as the model
        }
        mesh.UploadMeshData(true);
        return parts[m] = new Part { mesh = mesh, mats = outMats.ToArray() };
    }

    // the car's own far copy: a renderer beside each heavy one, and the switch between the two (by how tall the car stands in the picture, so a zoomed view keeps the full model longer)
    public static void Fit(GameObject car, List<(MeshRenderer full, MeshRenderer far)> pairs, List<Renderer> rest)
    {
        if (pairs.Count == 0) return;
        var near = new List<Renderer>(rest); var far = new List<Renderer>(rest); foreach (var p in pairs) { near.Add(p.full); far.Add(p.far); }
        var g = car.AddComponent<LODGroup>(); g.fadeMode = LODFadeMode.None; g.SetLODs(new[] { new LOD(0.5f, near.ToArray()), new LOD(0f, far.ToArray()) }); g.RecalculateBounds();
        float h = g.size * Mathf.Max(car.transform.lossyScale.x, 0.01f) / (2f * FAR * Mathf.Tan(30f * Mathf.Deg2Rad)) * QualitySettings.lodBias; g.SetLODs(new[] { new LOD(Mathf.Clamp(h, 0.01f, 0.95f), near.ToArray()), new LOD(0f, far.ToArray()) });
    }
}
