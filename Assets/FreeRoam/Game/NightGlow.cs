using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// The light of every street lamp and shop window of the city, painted once into a map seen from above (two bytes per square of 1.2 m). Only the lamps next to the player are real lights; from there on the ground and the walls read this map (FRGlow in FRCommon.hlsl),
// so that a street is lit to its far end for the price of one texture read.
public static class NightGlow
{
    const int S = 1024; static readonly int idMap = Shader.PropertyToID("_FRGlowMap"), idSize = Shader.PropertyToID("_FRGlowSize");
    static Texture2D map; static Task<byte[]> job; static int lamps = -1;
    public static readonly List<Vector3> Small = new List<Vector3>(); public static readonly List<Rect> Shops = new List<Rect>();   // park lamps, and the outlines of buildings with shops around them
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { map = null; job = null; lamps = -1; Small.Clear(); Shops.Clear(); Shader.SetGlobalVector(idSize, Vector4.zero); Shader.SetGlobalTexture(idMap, Texture2D.blackTexture); }

    // real: how far the real lights reach around the eye (m)
    public static void Tick(float real)
    {
        if (job != null) { if (!job.IsCompleted) return; if (!map) map = new Texture2D(S, S, TextureFormat.RG16, false, true) { name = "night glow", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; map.LoadRawTextureData(job.Result); map.Apply(false, false); job = null; Shader.SetGlobalTexture(idMap, map); }
        float size = City.HALF * 2f + 80f; if (lamps != City.Lamps.Count && City.Lamps.Count > 0) { lamps = City.Lamps.Count; var l = City.Lamps.ToArray(); var s = Small.ToArray(); var r = Shops.ToArray(); job = Task.Run(() => Paint(l, s, r, size)); }
        Shader.SetGlobalVector(idSize, new Vector4(1f / size, real, map && City.Lamps.Count > 0 ? 1f : 0f, 0f));
    }
    static byte[] Paint(Vector3[] big, Vector3[] small, Rect[] shops, float size)
    {
        var a = new float[S * S]; var b = new float[S * S]; float px = size / S;
        void Pool(float[] to, Vector3 p, float h, float gain, float reach)
        {
            int cx = (int)((p.x / size + 0.5f) * S), cz = (int)((p.z / size + 0.5f) * S), n = (int)(reach / px) + 1;
            for (int z = Mathf.Max(0, cz - n); z <= Mathf.Min(S - 1, cz + n); z++) for (int x = Mathf.Max(0, cx - n); x <= Mathf.Min(S - 1, cx + n); x++)
            { float dx = ((x + 0.5f) / S - 0.5f) * size - p.x, dz = ((z + 0.5f) / S - 0.5f) * size - p.z, r2 = dx * dx + dz * dz, e = h * h * h / Mathf.Pow(h * h + r2, 1.5f) * Mathf.Clamp01(1.4f - Mathf.Sqrt(r2) / reach * 1.4f); to[z * S + x] += e * gain; }
        }
        foreach (var p in big) Pool(a, p, 8f, 0.62f, 26f);
        foreach (var r in shops)
        {
            int x0 = Mathf.Max(0, (int)(((r.xMin - 8f) / size + 0.5f) * S)), x1 = Mathf.Min(S - 1, (int)(((r.xMax + 8f) / size + 0.5f) * S)), z0 = Mathf.Max(0, (int)(((r.yMin - 8f) / size + 0.5f) * S)), z1 = Mathf.Min(S - 1, (int)(((r.yMax + 8f) / size + 0.5f) * S));
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { float wx = ((x + 0.5f) / S - 0.5f) * size, wz = ((z + 0.5f) / S - 0.5f) * size, dx = Mathf.Max(0f, Mathf.Max(r.xMin - wx, wx - r.xMax)), dz = Mathf.Max(0f, Mathf.Max(r.yMin - wz, wz - r.yMax)), d = Mathf.Sqrt(dx * dx + dz * dz); b[z * S + x] = Mathf.Max(b[z * S + x], Mathf.Clamp01(1f - d / 8f) * Mathf.Exp(-d / 3.2f)); }
        }
        foreach (var p in small) Pool(b, p, 4.2f, 0.8f, 13f);
        var o = new byte[S * S * 2]; for (int i = 0; i < a.Length; i++) { o[i * 2] = (byte)(Mathf.Clamp01(a[i]) * 255f); o[i * 2 + 1] = (byte)(Mathf.Clamp01(b[i]) * 255f); } return o;
    }
}
