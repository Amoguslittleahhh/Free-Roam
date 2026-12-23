using System.Collections.Generic;
using UnityEngine;

// The city's own surfaces (shaders in Resources/Shaders) and the sky model shared with the sky shader. Everything falls back to plain URP Lit if a shader is missing.
public static class CityArt
{
    static Texture2D noise, signs; static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { noise = signs = null; cache.Clear(); }

    public static void Bind(Material m) { if (!noise) noise = Resources.Load<Texture2D>("Art/noise"); m.SetTexture("_NoiseTex", noise); }

    static Material New(string shader, string key)
    {
        var sh = Shader.Find("FreeRoam/" + shader); if (sh == null || !sh.isSupported) return null;
        var m = new Material(sh) { name = key, enableInstancing = true }; Bind(m); cache[key] = m; return m;
    }
    static void Copy(Material from, Material to) { foreach (var t in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap", "_EmissionMap" }) if (from.HasTexture(t) && to.HasTexture(t) && from.GetTexture(t)) to.SetTexture(t, from.GetTexture(t)); }

    // mode: 0 asphalt, 1 paving, 2 grass, 3 concrete, 4 road paint
    public static Material Ground(string set, int mode, Color tint, float tile, Material fallback)
    {
        string key = "ground" + set + mode + tint; if (cache.TryGetValue(key, out var c) && c) return c;
        var src = Resources.Load<Material>("PBR/" + set + "/" + set); if (src == null) return fallback;
        var m = New("Ground", key); if (m == null) return fallback;
        Copy(src, m); m.SetColor("_BaseColor", tint); m.SetFloat("_Mode", mode); m.SetFloat("_Tile", tile); return m;
    }
    public static Material Facade(string set, Vector2 uvScale)
    {
        string key = "facade" + set + uvScale; if (cache.TryGetValue(key, out var c) && c) return c;
        var src = Resources.Load<Material>("PBR/" + set + "/" + set); if (src == null) return null;
        var m = New("Facade", key); if (m == null) return null;
        Copy(src, m); m.SetVector("_UVScale", uvScale); m.SetFloat("_HasEmission", src.HasTexture("_EmissionMap") && src.GetTexture("_EmissionMap") ? 1f : 0f); return m;
    }
    public static Material Shop()
    {
        if (cache.TryGetValue("shop", out var c) && c) return c;
        var m = New("Shop", "shop"); if (m == null) return null;
        if (!signs) signs = Resources.Load<Texture2D>("Art/signs"); m.SetTexture("_SignTex", signs); return m;
    }

    // ---------- the sky, as in Sky.shader ----------
    static readonly Vector3 bR = new Vector3(0.0487f, 0.1134f, 0.278f); const float bM = 0.085f;
    static float Mass(float y) { y = Mathf.Max(y, 0f); return 1f / (y + 0.50572f * Mathf.Pow(Mathf.Max(96.07995f - Mathf.Acos(Mathf.Min(y, 1f)) * Mathf.Rad2Deg, 0.1f), -1.6364f)); }
    public static Color SunTransmittance(float y) { float m = Mathf.Min(Mass(y), 38f); return new Color(Mathf.Exp(-(bR.x + bM) * m), Mathf.Exp(-(bR.y + bM) * m), Mathf.Exp(-(bR.z + bM) * m)); }
    public static Color Sky(Vector3 d, Vector3 s)
    {
        float y = Mathf.Max(d.y, 0f), c = Vector3.Dot(d, s), ms = Mathf.Min(Mass(s.y), 30f), mv = Mathf.Min(Mass(y), 14f); const float g = 0.78f;
        float pR = 0.0597f * (1f + c * c), pM = 0.0796f * (1f - g * g) / Mathf.Pow(Mathf.Max(1f + g * g - 2f * g * c, 1e-3f), 1.5f), e = Mathf.Asin(Mathf.Clamp(s.y, -1f, 1f)) * Mathf.Rad2Deg;
        float dk = Mathf.Clamp01((e + 7f) / 9f), day = dk * dk * (3f - 2f * dk), tw = Mathf.Clamp01((e + 9f) / 9f) * Mathf.Clamp01((16f - e) / 16f), sq = Mathf.Sqrt(y);
        var o = Color.black;
        for (int i = 0; i < 3; i++)
        {
            float b = bR[i] + bM, T = Mathf.Exp(-b * ms * (0.42f - 0.22f * sq)), S = (bR[i] * (pR + 0.040f) + bM * (pM * 0.62f + 0.020f)) / b * (1f - Mathf.Exp(-b * mv));
            o[i] = 15f * day * T * S * (1f - 0.5f * Mathf.Exp(-y * 7f)) + tw * (i == 0 ? 0.040f : i == 1 ? 0.062f : 0.120f) * (0.45f + 0.55f * y);
        }
        return o;
    }
}
