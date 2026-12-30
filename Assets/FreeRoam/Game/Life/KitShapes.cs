using System;
using System.Collections.Generic;
using UnityEngine;

// Shapes with soft edges for everything built with a Kit: real things are pressed, moulded, bent and cast; hardly one has the edges of a crate.
public partial class Kit
{
    int V(Vector3 p, Vector3 n) { mb.v.Add(at.MultiplyPoint3x4(p)); mb.n.Add(at.MultiplyVector(n).normalized); mb.uv.Add(Vector2.zero); return mb.v.Count - 1; }
    void Tri(int a, int b, int c) { mb.t.Add(a); mb.t.Add(b); mb.t.Add(c); }

    // a box with its edges and corners rounded off by r (24 corners like a plain box: the light runs softly round the bevels)
    public Kit Round(float x0, float y0, float z0, float x1, float y1, float z1, float r = 0.02f)
    {
        r = Mathf.Min(r, Mathf.Min((x1 - x0) * 0.49f, Mathf.Min((y1 - y0) * 0.49f, (z1 - z0) * 0.49f))); Span<int> id = stackalloc int[24]; Vector3 c = new Vector3(x0 + x1, y0 + y1, z0 + z1) * 0.5f, h = new Vector3(x1 - x0, y1 - y0, z1 - z0) * 0.5f;
        // corner k (bits: x, y, z) as it belongs to the face of axis a: full out along a, r in along the others
        for (int k = 0; k < 8; k++) for (int a = 0; a < 3; a++) { Vector3 s = new Vector3((k & 1) != 0 ? 1f : -1f, (k & 2) != 0 ? 1f : -1f, (k & 4) != 0 ? 1f : -1f), p = c, n = Vector3.zero; for (int i = 0; i < 3; i++) p[i] += s[i] * (i == a ? h[i] : h[i] - r); n[a] = s[a]; id[k * 3 + a] = V(p, n); }
        void Quad(int a, int b, int q, int d, Vector3 o) { Vector3 A = mb.v[a], B = mb.v[b], C = mb.v[q]; if (Vector3.Dot(Vector3.Cross(B - A, C - A), at.MultiplyVector(o)) < 0f) { Tri(a, q, b); Tri(a, d, q); } else { Tri(a, b, q); Tri(a, q, d); } }
        for (int a = 0; a < 3; a++)
        {
            int b = (a + 1) % 3, d = (a + 2) % 3; for (int s = 0; s < 2; s++) { int k = s << a; Vector3 o = Vector3.zero; o[a] = s == 0 ? -1f : 1f; Quad(id[k * 3 + a], id[(k | 1 << b) * 3 + a], id[(k | 1 << b | 1 << d) * 3 + a], id[(k | 1 << d) * 3 + a], o); }
            for (int s = 0; s < 4; s++) { int k = (s & 1) << b | (s >> 1) << d, e = k | 1 << a; Vector3 o = Vector3.zero; o[b] = (s & 1) == 0 ? -1f : 1f; o[d] = (s >> 1) == 0 ? -1f : 1f; Quad(id[k * 3 + b], id[e * 3 + b], id[e * 3 + d], id[k * 3 + d], o); }   // the edges along a
        }
        for (int k = 0; k < 8; k++) { int a = id[k * 3], b = id[k * 3 + 1], d = id[k * 3 + 2]; Vector3 o = new Vector3((k & 1) != 0 ? 1f : -1f, (k & 2) != 0 ? 1f : -1f, (k & 4) != 0 ? 1f : -1f); if (Vector3.Dot(Vector3.Cross(mb.v[b] - mb.v[a], mb.v[d] - mb.v[a]), at.MultiplyVector(o)) < 0f) Tri(a, d, b); else Tri(a, b, d); }
        return this;
    }

    // a bent sheet: nu x nv points, lit as one smooth surface. Seen from the side where u runs to the right and v upwards; back: from the other side
    public Kit Sheet(int nu, int nv, Func<int, int, Vector3> p, bool back = false)
    {
        var g = new Vector3[nu * nv]; for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) g[j * nu + i] = p(i, j); int s = mb.v.Count;
        for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++)
            {
                Vector3 du = g[j * nu + Mathf.Min(i + 1, nu - 1)] - g[j * nu + Mathf.Max(i - 1, 0)], dv = g[Mathf.Min(j + 1, nv - 1) * nu + i] - g[Mathf.Max(j - 1, 0) * nu + i], n = Vector3.Cross(dv, du);
                if (n.sqrMagnitude < 1e-12f) { int i1 = Mathf.Clamp(i, 1, nu - 2), j1 = Mathf.Clamp(j, 1, nv - 2); if (nu > 2 && nv > 2) n = Vector3.Cross(g[(j1 + 1) * nu + i1] - g[(j1 - 1) * nu + i1], g[j1 * nu + i1 + 1] - g[j1 * nu + i1 - 1]); } V(g[j * nu + i], back ? -n : n);
            }
        for (int j = 0; j < nv - 1; j++) for (int i = 0; i < nu - 1; i++) { int a = s + j * nu + i, b = a + nu, c = b + 1, d = a + 1; if (back) { Tri(a, c, b); Tri(a, d, c); } else { Tri(a, b, c); Tri(a, c, d); } }
        return this;
    }
    // an outline (points x, y) drawn out along z from z0 to z1, its corners softened where they bend less than about 50 degrees. The outside lies to the right of the way the points run, for somebody who sees x to the right and y up; turned: to the left
    public Kit Drawn(Vector2[] q, float z0, float z1, bool turned = false, bool closed = false, float soft = 0.64f)
    {
        int n = q.Length, segs = closed ? n : n - 1; Vector2 D(int i) => (q[(i + 1) % n] - q[i % n]).normalized; Vector2 N(Vector2 d) => turned ? new Vector2(-d.y, d.x) : new Vector2(d.y, -d.x);
        for (int i = 0; i < segs; i++)
        {
            Vector2 d = D(i), a = d, b = d; if (closed || i > 0) { var e = D((i + n - 1) % n); if (Vector2.Dot(e, d) > soft) a = (e + d).normalized; } if (closed || i < segs - 1) { var e = D((i + 1) % n); if (Vector2.Dot(e, d) > soft) b = (e + d).normalized; }
            Vector2 p0 = q[i], p1 = q[(i + 1) % n], n0 = N(a), n1 = N(b); int s = V(new Vector3(p0.x, p0.y, z0), n0); V(new Vector3(p1.x, p1.y, z0), n1); V(new Vector3(p1.x, p1.y, z1), n1); V(new Vector3(p0.x, p0.y, z1), n0);
            Vector3 o = at.MultiplyVector(N(d)); if (Vector3.Dot(Vector3.Cross(mb.v[s + 1] - mb.v[s], mb.v[s + 2] - mb.v[s]), o) < 0f) { Tri(s, s + 2, s + 1); Tri(s, s + 3, s + 2); } else { Tri(s, s + 1, s + 2); Tri(s, s + 2, s + 3); }
        }
        return this;
    }
    // a convex outline filled in, at z, seen from 'look' (+1: from +z)
    public Kit Cap(Vector2[] q, float z, float look) { int s = mb.v.Count; foreach (var p in q) V(new Vector3(p.x, p.y, z), new Vector3(0f, 0f, look)); float area = 0f; for (int i = 0; i < q.Length; i++) { var a = q[i]; var b = q[(i + 1) % q.Length]; area += a.x * b.y - b.x * a.y; } bool cw = area < 0f == look < 0f; for (int i = 1; i < q.Length - 1; i++) if (cw) Tri(s, s + i, s + i + 1); else Tri(s, s + i + 1, s + i); return this; }

    // a pipe bent through these points
    public Kit Pipe(float r, int seg, params Vector3[] p)
    {
        int n = p.Length, s = mb.v.Count; Vector3 side = Vector3.zero; for (int i = 0; i < n; i++)
        {
            Vector3 a = i > 0 ? (p[i] - p[i - 1]).normalized : Vector3.zero, b = i < n - 1 ? (p[i + 1] - p[i]).normalized : Vector3.zero, d = (a + b).normalized; if (side == Vector3.zero) side = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right); side = (side - d * Vector3.Dot(side, d)).normalized; Vector3 up = Vector3.Cross(d, side); float k = i > 0 && i < n - 1 ? 1f / Mathf.Max(0.5f, Vector3.Dot(a, d)) : 1f;
            for (int j = 0; j <= seg; j++) { float t = j * Mathf.PI * 2f / seg; Vector3 o = side * Mathf.Cos(t) + up * Mathf.Sin(t); V(p[i] + o * r * k, o); }
        }
        for (int i = 0; i < n - 1; i++) for (int j = 0; j < seg; j++) { int a = s + i * (seg + 1) + j, b = a + seg + 1; Tri(a, b + 1, b); Tri(a, a + 1, b + 1); }
        return this;
    }
    // a ring: 'axis' through its middle, radius R, thickness r
    public Kit Hoop(Vector3 c, Vector3 axis, float R, float r, int seg = 16, int round = 5)
    {
        axis = axis.normalized; Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized, w = Vector3.Cross(axis, u); int s = mb.v.Count; for (int i = 0; i <= seg; i++) { float a = i * Mathf.PI * 2f / seg; Vector3 d = u * Mathf.Cos(a) + w * Mathf.Sin(a); for (int j = 0; j <= round; j++) { float t = j * Mathf.PI * 2f / round; Vector3 o = d * Mathf.Cos(t) + axis * Mathf.Sin(t); V(c + d * R + o * r, o); } }
        for (int i = 0; i < seg; i++) for (int j = 0; j < round; j++) { int a = s + i * (round + 1) + j, b = a + round + 1; Tri(a, b, b + 1); Tri(a, b + 1, a + 1); }
        return this;
    }
    // an upright post with a rounded rectangle for its section (w along x, d along z), narrowing or widening from bottom to top
    public Kit Post(float x, float z, float w, float d, float r, float y0, float y1, float w1 = -1f, float d1 = -1f, int seg = 4)
    {
        if (w1 < 0f) w1 = w; if (d1 < 0f) d1 = d; int n = 4 * (seg + 1) + 1, s = mb.v.Count; for (int e = 0; e < 2; e++) for (int i = 0; i < n; i++) { int k = i % (n - 1), c = k / (seg + 1); float a = (c * 90f + 90f * (k % (seg + 1)) / seg) * Mathf.Deg2Rad, hw = (e == 0 ? w : w1) * 0.5f - r, hd = (e == 0 ? d : d1) * 0.5f - r; Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); V(new Vector3(x + (c == 0 || c == 3 ? hw : -hw) + o.x * r, e == 0 ? y0 : y1, z + (c < 2 ? hd : -hd) + o.z * r), o); }
        for (int i = 0; i < n - 1; i++) { int a = s + i, b = a + n; Tri(a, b, b + 1); Tri(a, b + 1, a + 1); }
        return this;
    }
    // a lump of something soft or cast
    public Kit Ball(Vector3 c, Vector3 r, int seg = 10) { mb.Sphere(Vector3.zero, r, seg); for (int i = mb.v.Count - (seg / 2 + 2) * (seg + 1); i < mb.v.Count; i++) { mb.v[i] = at.MultiplyPoint3x4(mb.v[i] + c); mb.n[i] = at.MultiplyVector(mb.n[i]).normalized; } return this; }
    public Kit At(Vector3 p, float yaw = 0f) { at = Matrix4x4.TRS(p, Quaternion.Euler(0f, yaw, 0f), Vector3.one); return this; }
    public Kit Home() { at = Matrix4x4.identity; return this; }
}
