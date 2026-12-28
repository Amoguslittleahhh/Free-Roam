using System.Collections.Generic;
using UnityEngine;

// Shared building blocks: URP materials, procedural textures (sized in real metres) and a mesh builder that welds many boxes into one mesh.
public static class GameKit
{
    static Material template;
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    public static System.Random R = new System.Random(1965);   // the year Singapore became independent: a fixed seed so the city is the same every run
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { template = null; cache.Clear(); R = new System.Random(1965); asphalt = pavement = grass = roof = curb = dirt = null; facades.Clear(); prims.Clear(); cam = null; camFrame = -1; }   // Domain Reload can be off: statics would keep destroyed objects from the last Play
    public static float Rf(float a, float b) => a + (float)R.NextDouble() * (b - a);
    public static int Ri(int a, int b) => R.Next(a, b);
    public static T Pick<T>(T[] a) => a[R.Next(a.Length)];

    // the main camera, looked up once per frame (Camera.main searches by tag every time)
    static Camera cam; static int camFrame = -1;
    public static Camera Cam { get { if (camFrame != Time.frameCount || !cam) { camFrame = Time.frameCount; cam = Camera.main; } return cam; } }

    static Material Template()
    {
        if (template == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh != null) template = new Material(sh);
            else
            {
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                template = new Material(probe.GetComponent<Renderer>().sharedMaterial);
                Object.Destroy(probe);
            }
        }
        return template;
    }

    public static Material Mat(Color c, float smooth = 0.3f, float metal = 0f, Texture2D tex = null, Texture2D emis = null, Color? emisCol = null, string key = null)
    {
        string k = key ?? (c.ToString() + smooth + metal + (tex ? tex.name + tex.GetHashCode() : "") + (emis ? emis.GetHashCode() : 0) + emisCol);
        if (cache.TryGetValue(k, out var m) && m != null) return m;
        m = new Material(Template());
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        if (tex) m.SetTexture("_BaseMap", tex);
        if (emis != null || emisCol.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (emis) m.SetTexture("_EmissionMap", emis);
            m.SetColor("_EmissionColor", emisCol ?? Color.black);
        }
        m.enableInstancing = true;
        cache[k] = m;
        return m;
    }

    // a material whose emission is changed at runtime (lamps, windows, tail lights): never shared through the cache
    public static Material Glow(Color c, Color e, Texture2D tex = null, Texture2D emis = null)
    {
        var m = new Material(Template());
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.6f);
        if (tex) m.SetTexture("_BaseMap", tex);
        m.EnableKeyword("_EMISSION");
        if (emis) m.SetTexture("_EmissionMap", emis);
        m.SetColor("_EmissionColor", e);
        return m;
    }

    public static Material Transparent(Color c, float smooth = 0.95f)
    {
        var m = new Material(Template());
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
        return m;
    }

    // ---------- procedural textures ----------
    public delegate Color Pixel(int x, int y);
    public static Texture2D Tex(int w, int h, Pixel f, bool repeat = true, bool linear = false)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true, linear);
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
        t.SetPixels32(px); t.Apply(true);
        t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8;
        return t;
    }

    static float Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 2147483647); h = (h ^ (h >> 13)) * 1274126177u; return (h ^ (h >> 16)) / 4294967295f; } }
    public static float Noise(float x, float y, int s) => Mathf.PerlinNoise(x + s * 17.13f, y + s * 7.31f);

    static Texture2D asphalt, pavement, grass, roof, curb, dirt;
    // asphalt: one texture tile is 4 m; stone aggregate speckle and faint tyre-polished wheel paths are part of the noise
    public static Texture2D Asphalt => asphalt ? asphalt : asphalt = Tex(512, 512, (x, y) =>
    {
        float n = Noise(x * 0.02f, y * 0.02f, 1) * 0.5f + Noise(x * 0.11f, y * 0.11f, 2) * 0.3f + Hash(x, y, 3) * 0.35f;
        float v = 0.20f + n * 0.12f; if (Hash(x, y, 9) > 0.985f) v += 0.12f;
        return new Color(v, v, v * 1.03f);
    });
    // concrete pavers 0.6 m with mortar joints (one tile = 2.4 m = 4 pavers)
    public static Texture2D Pavement => pavement ? pavement : pavement = Tex(512, 512, (x, y) =>
    {
        bool joint = (x % 128) < 3 || (y % 128) < 3;
        float n = Noise(x * 0.05f, y * 0.05f, 4) * 0.08f + Hash(x, y, 5) * 0.06f + Hash(x / 128, y / 128, 6) * 0.05f;
        float v = joint ? 0.42f : 0.62f + n;
        return new Color(v, v * 0.98f, v * 0.94f);
    });
    public static Texture2D Grass => grass ? grass : grass = Tex(512, 512, (x, y) =>
    {
        float n = Noise(x * 0.03f, y * 0.03f, 7) * 0.5f + Hash(x, y, 8) * 0.5f;
        return new Color(0.16f + n * 0.12f, 0.33f + n * 0.17f, 0.10f + n * 0.06f);
    });
    public static Texture2D Roof => roof ? roof : roof = Tex(256, 256, (x, y) =>
    {
        float v = 0.38f + Hash(x, y, 10) * 0.12f + Noise(x * 0.04f, y * 0.04f, 11) * 0.08f;
        return new Color(v, v, v * 0.97f);
    });
    public static Texture2D Curb => curb ? curb : curb = Tex(256, 64, (x, y) =>
    {
        float v = 0.68f + Hash(x, y, 12) * 0.08f - ((x % 128) < 2 ? 0.2f : 0f);
        return new Color(v, v, v * 0.97f);
    });
    public static Texture2D Dirt => dirt ? dirt : dirt = Tex(256, 256, (x, y) =>
    {
        float n = Noise(x * 0.05f, y * 0.05f, 13) * 0.6f + Hash(x, y, 14) * 0.4f;
        return new Color(0.36f + n * 0.12f, 0.28f + n * 0.1f, 0.2f + n * 0.07f);
    });

    // A facade texture covers 8 bays x 8 floors. Bay width and floor height are real (3.0 m and 3.2 m); the emission map lights a random
    // ~40% of the windows, so at night every building has its own pattern of lit rooms.
    public enum Facade { Glass, Brick, Housing, Stone, Shop }
    public const float BAY = 3f, FLOOR = 3.2f;
    static readonly Dictionary<int, Texture2D[]> facades = new Dictionary<int, Texture2D[]>();
    public static Texture2D[] FacadeTex(Facade f, int variant)
    {
        int key = (int)f * 16 + variant;
        if (facades.TryGetValue(key, out var t)) return t;
        const int S = 64;   // pixels per bay / floor
        Color wall, glass, frame; float winW, winH, sill;
        switch (f)
        {
            case Facade.Glass: wall = new Color(0.30f, 0.34f, 0.38f); glass = new Color(0.16f, 0.24f, 0.30f); frame = new Color(0.55f, 0.58f, 0.6f); winW = 0.97f; winH = 0.9f; sill = 0.05f; break;
            case Facade.Brick: wall = new Color(0.50f, 0.27f, 0.20f); glass = new Color(0.12f, 0.15f, 0.18f); frame = new Color(0.85f, 0.83f, 0.78f); winW = 0.5f; winH = 0.5f; sill = 0.3f; break;
            case Facade.Housing:   // public housing slab: painted concrete, window bands and coloured service ledges
                wall = new[] { new Color(0.90f, 0.88f, 0.82f), new Color(0.86f, 0.89f, 0.9f), new Color(0.92f, 0.86f, 0.76f) }[variant % 3];
                glass = new Color(0.18f, 0.22f, 0.25f); frame = new Color(0.4f, 0.45f, 0.5f); winW = 0.62f; winH = 0.42f; sill = 0.35f; break;
            case Facade.Shop: wall = new Color(0.78f, 0.74f, 0.66f); glass = new Color(0.2f, 0.25f, 0.27f); frame = new Color(0.2f, 0.2f, 0.22f); winW = 0.9f; winH = 0.7f; sill = 0.05f; break;
            default: wall = new Color(0.74f, 0.68f, 0.56f); glass = new Color(0.14f, 0.18f, 0.22f); frame = new Color(0.35f, 0.33f, 0.3f); winW = 0.55f; winH = 0.58f; sill = 0.25f; break;
        }
        var rs = new System.Random(key * 31 + 5);
        var lit = new bool[8, 8]; var warm = new float[8, 8];
        for (int i = 0; i < 8; i++) for (int j = 0; j < 8; j++) { lit[i, j] = rs.NextDouble() < 0.42; warm[i, j] = (float)rs.NextDouble(); }
        var albedo = Tex(S * 8, S * 8, (x, y) =>
        {
            int bx = x / S, fy = y / S; float u = (x % S) / (float)S, v = (y % S) / (float)S;
            float n = Hash(x, y, key) * 0.05f + Noise(x * 0.03f, y * 0.03f, key) * 0.06f;
            float u0 = (1f - winW) * 0.5f, v0 = sill;
            bool inWin = u > u0 && u < 1f - u0 && v > v0 && v < v0 + winH;
            bool inFrame = u > u0 - 0.03f && u < 1f - u0 + 0.03f && v > v0 - 0.03f && v < v0 + winH + 0.03f;
            if (f == Facade.Brick && !inFrame) { bool mortar = (y % 8) == 0 || ((x + ((y / 8) % 2) * 8) % 16) == 0; return mortar ? new Color(0.62f, 0.6f, 0.56f) : wall * (0.9f + n * 2f); }
            if (f == Facade.Housing && v < 0.12f) return new[] { new Color(0.75f, 0.35f, 0.25f), new Color(0.3f, 0.5f, 0.6f), new Color(0.5f, 0.6f, 0.35f) }[variant % 3];
            if (inWin)
            {
                bool mull = Mathf.Abs(u - 0.5f) < 0.012f || (f != Facade.Glass && Mathf.Abs(v - (v0 + winH * 0.62f)) < 0.012f);
                if (mull) return frame;
                float sky = Mathf.Lerp(0.85f, 1.25f, v);   // the sky reflects brighter toward the top of each pane
                return glass * sky + new Color(n, n, n);
            }
            if (inFrame) return frame;
            return wall + new Color(n, n, n) - (f == Facade.Glass && (u < 0.02f || v < 0.03f) ? new Color(0.1f, 0.1f, 0.1f) : Color.clear);
        });
        var emis = Tex(S * 8, S * 8, (x, y) =>
        {
            int bx = x / S, fy = y / S; float u = (x % S) / (float)S, v = (y % S) / (float)S;
            float u0 = (1f - winW) * 0.5f, v0 = sill;
            bool inWin = u > u0 + 0.02f && u < 1f - u0 - 0.02f && v > v0 + 0.02f && v < v0 + winH - 0.02f;
            if (!inWin || !lit[bx, fy]) return Color.black;
            float w = warm[bx, fy];
            Color c = w < 0.7f ? new Color(1f, 0.82f, 0.55f) : new Color(0.8f, 0.9f, 1f);   // tungsten-warm homes, some cool LED offices
            return c * Mathf.Lerp(0.55f, 1f, v);
        });
        t = new[] { albedo, emis };
        facades[key] = t;
        return t;
    }

    // ---------- mesh building ----------
    public class MB
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector3> n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> t = new List<int>();
        public int Count => v.Count;

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nor, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            n.Add(nor); n.Add(nor); n.Add(nor); n.Add(nor);
            uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        // axis-aligned box in world metres; texture coordinates are metres / tile size (so textures keep their real scale), uOff shifts facades so neighbouring buildings differ
        public void Box(Vector3 min, Vector3 max, float tileU = 1f, float tileV = 1f, bool top = true, bool bottom = false, float uOff = 0f, Matrix4x4? m = null)
        {
            var M = m ?? Matrix4x4.identity;
            Vector3 P(float x, float y, float z) => M.MultiplyPoint3x4(new Vector3(x, y, z));
            Vector3 Nn(Vector3 d) => M.MultiplyVector(d).normalized;
            float x0 = min.x, y0 = min.y, z0 = min.z, x1 = max.x, y1 = max.y, z1 = max.z;
            Vector2 U(float a, float b) => new Vector2(a / tileU + uOff, b / tileV);
            // +z face
            Quad(P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1), P(x0, y0, z1), Nn(Vector3.forward), U(-x1, y0), U(-x1, y1), U(-x0, y1), U(-x0, y0));
            // -z face
            Quad(P(x0, y0, z0), P(x0, y1, z0), P(x1, y1, z0), P(x1, y0, z0), Nn(Vector3.back), U(x0, y0), U(x0, y1), U(x1, y1), U(x1, y0));
            // +x face
            Quad(P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1), Nn(Vector3.right), U(z0, y0), U(z0, y1), U(z1, y1), U(z1, y0));
            // -x face
            Quad(P(x0, y0, z1), P(x0, y1, z1), P(x0, y1, z0), P(x0, y0, z0), Nn(Vector3.left), U(-z1, y0), U(-z1, y1), U(-z0, y1), U(-z0, y0));
            if (top) Quad(P(x0, y1, z0), P(x0, y1, z1), P(x1, y1, z1), P(x1, y1, z0), Nn(Vector3.up), U(x0, z0), U(x0, z1), U(x1, z1), U(x1, z0));
            if (bottom) Quad(P(x0, y0, z1), P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), Nn(Vector3.down), U(x0, z1), U(x0, z0), U(x1, z0), U(x1, z1));
        }

        // horizontal rectangle (road paint, grass), y up
        public void Flat(float x0, float z0, float x1, float z1, float y, float tile = 1f)
        {
            Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), Vector3.up,
                new Vector2(x0 / tile, z0 / tile), new Vector2(x0 / tile, z1 / tile), new Vector2(x1 / tile, z1 / tile), new Vector2(x1 / tile, z0 / tile));
        }

        public void Cylinder(Vector3 a, Vector3 b, float ra, float rb, int seg = 10, bool caps = true)
        {
            Vector3 ax = (b - a).normalized;
            Vector3 p = Vector3.Cross(ax, Mathf.Abs(ax.y) < 0.9f ? Vector3.up : Vector3.right).normalized, q = Vector3.Cross(ax, p);
            int start = v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float t0 = i / (float)seg * Mathf.PI * 2f;
                Vector3 d = p * Mathf.Cos(t0) + q * Mathf.Sin(t0);
                v.Add(a + d * ra); n.Add(d); uv.Add(new Vector2(i / (float)seg, 0));
                v.Add(b + d * rb); n.Add(d); uv.Add(new Vector2(i / (float)seg, 1));
            }
            for (int i = 0; i < seg; i++)
            {
                int k = start + i * 2;
                t.Add(k); t.Add(k + 3); t.Add(k + 1); t.Add(k); t.Add(k + 2); t.Add(k + 3);
            }
            if (!caps) return;
            for (int e = 0; e < 2; e++)
            {
                Vector3 c = e == 0 ? a : b; float r = e == 0 ? ra : rb; Vector3 nn = e == 0 ? -ax : ax;
                int ci = v.Count; v.Add(c); n.Add(nn); uv.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= seg; i++)
                {
                    float t0 = i / (float)seg * Mathf.PI * 2f;
                    Vector3 d = p * Mathf.Cos(t0) + q * Mathf.Sin(t0);
                    v.Add(c + d * r); n.Add(nn); uv.Add(new Vector2(0.5f + Mathf.Cos(t0) * 0.5f, 0.5f + Mathf.Sin(t0) * 0.5f));
                }
                for (int i = 0; i < seg; i++)
                {
                    if (e == 0) { t.Add(ci); t.Add(ci + 2 + i); t.Add(ci + 1 + i); }
                    else { t.Add(ci); t.Add(ci + 1 + i); t.Add(ci + 2 + i); }
                }
            }
        }

        public void Sphere(Vector3 c, Vector3 r, int seg = 10)
        {
            int start = v.Count, rings = seg / 2 + 1;
            for (int j = 0; j <= rings; j++)
            {
                float phi = Mathf.PI * j / rings;
                for (int i = 0; i <= seg; i++)
                {
                    float th = Mathf.PI * 2f * i / seg;
                    var d = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                    v.Add(c + Vector3.Scale(d, r)); n.Add(new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).normalized); uv.Add(new Vector2(i / (float)seg, j / (float)rings));
                }
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = start + j * (seg + 1) + i, b = a + seg + 1;
                    t.Add(a); t.Add(a + 1); t.Add(b); t.Add(a + 1); t.Add(b + 1); t.Add(b);
                }
        }

        // a side profile (points (z, y) around the outline, convex or not) extruded across x from -w/2..w/2, with the top edges pulled in by 'tumble'
        public void Profile(Vector2[] pts, float w, float tumble = 0f, float xOff = 0f)
        {
            int nP = pts.Length; float yMin = float.MaxValue, yMax = float.MinValue;
            foreach (var p in pts) { yMin = Mathf.Min(yMin, p.y); yMax = Mathf.Max(yMax, p.y); }
            float HalfW(float y) => w * 0.5f - tumble * Mathf.InverseLerp(yMin, yMax, y);
            float area = 0f; for (int i = 0; i < nP; i++) { var a = pts[i]; var b = pts[(i + 1) % nP]; area += a.x * b.y - b.x * a.y; }
            bool ccw = area > 0f;
            var tris = EarClip(pts, ccw);
            for (int s = -1; s <= 1; s += 2)
            {
                int start = v.Count; Vector3 nn = new Vector3(s, 0, 0);
                foreach (var p in pts) { v.Add(new Vector3(xOff + s * HalfW(p.y), p.y, p.x)); n.Add(nn); uv.Add(new Vector2(p.x, p.y)); }
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int i0 = start + tris[i], i1 = start + tris[i + 1], i2 = start + tris[i + 2];
                    if (Vector3.Dot(Vector3.Cross(v[i1] - v[i0], v[i2] - v[i0]), nn) > 0f) { t.Add(i0); t.Add(i1); t.Add(i2); }
                    else { t.Add(i0); t.Add(i2); t.Add(i1); }
                }
            }
            for (int i = 0; i < nP; i++)
            {
                var a = pts[i]; var b = pts[(i + 1) % nP];
                Vector2 d = b - a; Vector2 out2 = ccw ? new Vector2(d.y, -d.x) : new Vector2(-d.y, d.x);
                Vector3 outw = new Vector3(0f, out2.y, out2.x).normalized;
                Vector3 la = new Vector3(xOff - HalfW(a.y), a.y, a.x), ra = new Vector3(xOff + HalfW(a.y), a.y, a.x);
                Vector3 lb = new Vector3(xOff - HalfW(b.y), b.y, b.x), rb = new Vector3(xOff + HalfW(b.y), b.y, b.x);
                Vector3 nA = Vector3.Cross(rb - ra, lb - ra).normalized;
                if (Vector3.Dot(nA, outw) >= 0f) Quad(ra, rb, lb, la, outw, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                else Quad(la, lb, rb, ra, outw, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
        }

        static List<int> EarClip(Vector2[] p, bool ccw)
        {
            var idx = new List<int>(); for (int i = 0; i < p.Length; i++) idx.Add(i);
            var res = new List<int>();
            float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            bool Inside(Vector2 q, Vector2 a, Vector2 b, Vector2 c) { float d1 = Cross(a, b, q), d2 = Cross(b, c, q), d3 = Cross(c, a, q); bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0; return !(neg && pos); }
            int guard = 0;
            while (idx.Count > 3 && guard++ < 5000)
            {
                bool cut = false;
                for (int k = 0; k < idx.Count; k++)
                {
                    int i0 = idx[(k + idx.Count - 1) % idx.Count], i1 = idx[k], i2 = idx[(k + 1) % idx.Count];
                    float cr = Cross(p[i0], p[i1], p[i2]);
                    if (ccw ? cr <= 1e-7f : cr >= -1e-7f) continue;   // reflex corner
                    bool any = false;
                    foreach (int j in idx) { if (j == i0 || j == i1 || j == i2) continue; if (Inside(p[j], p[i0], p[i1], p[i2])) { any = true; break; } }
                    if (any) continue;
                    res.Add(i0); res.Add(i1); res.Add(i2); idx.RemoveAt(k); cut = true; break;
                }
                if (!cut) break;
            }
            if (idx.Count == 3) { res.Add(idx[0]); res.Add(idx[1]); res.Add(idx[2]); }
            return res;
        }

        public Mesh ToMesh(string name = "mesh")
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            if (t.Count > 0) m.RecalculateTangents();
            return m;
        }
    }

    public static GameObject Render(Transform parent, string name, Mesh mesh, Material mat, bool shadows = true, bool isStatic = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        go.isStatic = isStatic;
        return go;
    }

    public static BoxCollider Solid(Transform parent, Vector3 min, Vector3 max, string name = "solid")
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        var b = go.AddComponent<BoxCollider>();
        b.center = (min + max) * 0.5f; b.size = max - min;
        go.isStatic = true;
        return b;
    }

    // The shadow of a mesh of many materials in one draw: every solid part of it in one mesh (one more for the two-sided parts), with the same corners, normals and detail levels, so the shadow stays the same to the pixel.
    // Parts with holes in their picture (leaves, grilles) keep their own material. Null when there is nothing to win or the mesh cannot be read.
    public class Caster { public Mesh mesh; public Material[] mats; }
    static readonly Dictionary<Mesh, Caster> casters = new Dictionary<Mesh, Caster>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetCasters() { foreach (var c in casters.Values) if (c != null) Object.Destroy(c.mesh); casters.Clear(); }
    public static Caster ShadowOf(Mesh m, Material[] mats)
    {
        if (!m) return null; if (casters.TryGetValue(m, out var done) && (done == null || done.mesh)) return done;
        casters[m] = null; int parts = Mathf.Min(m.subMeshCount, mats.Length); if (parts < 2 || !m.isReadable) return null;
        var to = new int[parts]; var outMats = new List<Material>(); int drawn = 0;
        for (int s = 0; s < parts; s++)
        {
            var q = mats[s]; to[s] = -1; if (!q || q.FindPass("ShadowCaster") < 0 || !q.GetShaderPassEnabled("ShadowCaster") || m.GetSubMesh(s).topology != MeshTopology.Triangles) continue; drawn++;
            if (q.renderQueue < 2450 && !q.IsKeywordEnabled("_ALPHATEST_ON")) { float cull = q.HasFloat("_Cull") ? q.GetFloat("_Cull") : 2f; q = Mat(Color.white, key: "shadow" + cull); q.SetFloat("_Cull", cull); }
            to[s] = outMats.IndexOf(q); if (to[s] < 0) { to[s] = outMats.Count; outMats.Add(q); }
        }
        if (outMats.Count == 0 || outMats.Count >= drawn) return null;
        int levels = Mathf.Max(1, m.lodCount); var tris = new List<int>[outMats.Count, levels]; for (int i = 0; i < outMats.Count; i++) for (int l = 0; l < levels; l++) tris[i, l] = new List<int>();
        var v = new List<Vector3>(); var nr = new List<Vector3>(); var uv = new List<Vector2>(); var map = new Dictionary<int, int>();
        using (var all = Mesh.AcquireReadOnlyMeshData(m))
        {
            var d = all[0]; bool wide = d.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32; var i4 = wide ? d.GetIndexData<int>() : default; var i2 = wide ? default : d.GetIndexData<ushort>(); int c = d.vertexCount;
            using var V = new Unity.Collections.NativeArray<Vector3>(c, Unity.Collections.Allocator.Temp); d.GetVertices(V); using var N = new Unity.Collections.NativeArray<Vector3>(c, Unity.Collections.Allocator.Temp); if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)) d.GetNormals(N);
            using var U = new Unity.Collections.NativeArray<Vector2>(c, Unity.Collections.Allocator.Temp); if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)) d.GetUVs(0, U);
            for (int s = 0; s < parts; s++)
            {
                if (to[s] < 0) continue; var sd = m.GetSubMesh(s); map.Clear();
                for (int l = 0; l < levels; l++)
                {
                    var r = m.GetLod(s, l); var list = tris[to[s], l];
                    for (int i = 0; i < (int)r.indexCount; i++)
                    {
                        int k = sd.indexStart + (int)r.indexStart + i, o = (wide ? i4[k] : i2[k]) + sd.baseVertex;
                        if (!map.TryGetValue(o, out int n)) { map[o] = n = v.Count; v.Add(V[o]); nr.Add(N[o]); uv.Add(U[o]); }
                        list.Add(n);
                    }
                }
            }
        }
        var mesh = new Mesh { name = m.name + " shadow", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetNormals(nr); mesh.SetUVs(0, uv); mesh.subMeshCount = outMats.Count;
        for (int i = 0; i < outMats.Count; i++) { var all = new List<int>(); for (int l = 0; l < levels; l++) all.AddRange(tris[i, l]); mesh.SetTriangles(all, i, false); }
        if (levels > 1)
        {
            mesh.lodCount = levels; for (int i = 0; i < outMats.Count; i++) { uint at = 0; for (int l = 0; l < levels; l++) { uint n = (uint)tris[i, l].Count; mesh.SetLod(i, l, new MeshLodRange(at, n)); at += n; } }
            mesh.lodSelectionCurve = m.lodSelectionCurve;
        }
        mesh.bounds = m.bounds; mesh.UploadMeshData(true);   // (the same bounds and curve: the same detail level as the mesh itself)
        return casters[m] = new Caster { mesh = mesh, mats = outMats.ToArray() };
    }

    // one shared unit mesh per primitive, used by the procedural bodies
    static readonly Dictionary<PrimitiveType, Mesh> prims = new Dictionary<PrimitiveType, Mesh>();
    public static Mesh Prim(PrimitiveType p)
    {
        if (prims.TryGetValue(p, out var m) && m) return m;
        var g = GameObject.CreatePrimitive(p); g.SetActive(false); m = g.GetComponent<MeshFilter>().sharedMesh; Object.Destroy(g);
        prims[p] = m; return m;
    }
}
