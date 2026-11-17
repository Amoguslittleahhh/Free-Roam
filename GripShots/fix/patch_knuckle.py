# one-off patch (2026-11-13): moves the finger MCP joints from the finger webs back to the anatomical knuckle line and lets the distal palm skin fold with the fingers
p = 'Assets/FreeRoam/OwnHands.cs'; s = open(p, encoding='utf-8').read()
assert 'KnuckleSkin' not in s
a = "static readonly float[] P1 = { 0.03399f, 0.03464f, 0.03249f, 0.02578f },"
assert a in s
s = s.replace(a, """// (2026-11-13) the knuckle (MCP) joints sit McpBack behind the finger webs, where a real hand bends: the fingers used to hinge at the webs (115 mm from the wrist crease instead of ~100),
    // which left the grip about 15 mm too wide: fingers ahead of the pistol grip's front, thumb behind its back. P1 is the knuckle-to-PIP length (web-to-PIP + McpBack).
    public static readonly float[] McpBack = { 0.010f, 0.014f, 0.013f, 0.011f }; public static float McpBand = 0.008f;
    static readonly float[] P1 = { 0.03399f + 0.010f, 0.03464f + 0.014f, 0.03249f + 0.013f, 0.02578f + 0.011f },""")
a = "var a1 = N(fingers, new Vector3(-side * xs[i], ys[i], zo[i])); var a2 = N(a1, new Vector3(0, 0, P1[i]));"
assert a in s
s = s.replace(a, "var a1 = N(fingers, new Vector3(-side * xs[i], ys[i], zo[i] - McpBack[i])); var a2 = N(a1, new Vector3(0, 0, P1[i]));")
a = "        var h = new Hand(); h.palm = N(armsRoot, Vector3.zero);"
assert a in s
s = s.replace(a, "        data = KnuckleSkin(data);\n" + a)
a = "    Hand Make(float side, HandMeshData data)\n"
assert a in s
s = s.replace(a, """    // the palm skin beyond the knuckle line (the pad under the finger bases, the knuckles on the back) follows the fingers: each vertex goes to the proximal bone of its own finger column,
    // blended between neighbouring fingers across the webs and with the palm across a band round the joint line
    static HandMeshData KnuckleSkin(HandMeshData src)
    {
        float[] cx = { -0.02633f, 0f, 0.02588f, 0.04818f }, zo = { 0.01267f, 0.01508f, 0.00621f, -0.00992f };
        var d = new HandMeshData { v = src.v, t = src.t, tn = src.tn, uv = src.uv, bi = (int[])src.bi.Clone(), bw = (float[])src.bw.Clone() };
        int n = d.v.Length / 3; var acc = new float[17];
        for (int i = 0; i < n; i++)
        {
            float wp = 0f; for (int k = 0; k < 4; k++) if (d.bi[4 * i + k] == 0) wp += d.bw[4 * i + k]; if (wp <= 0f) continue;
            float x = d.v[3 * i], z = d.v[3 * i + 2]; int a; float ul;
            if (x <= cx[0]) { a = 0; ul = 0f; } else if (x >= cx[3]) { a = 2; ul = 1f; } else { a = x < cx[1] ? 0 : (x < cx[2] ? 1 : 2); ul = (x - cx[a]) / (cx[a + 1] - cx[a]); }
            float zJ = Mathf.Lerp(0.05f + zo[a] - McpBack[a], 0.05f + zo[a + 1] - McpBack[a + 1], ul);
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(zJ - McpBand, zJ + McpBand, z)); if (t <= 0f) continue;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.75f, ul));
            System.Array.Clear(acc, 0, 17); for (int k = 0; k < 4; k++) { int b = d.bi[4 * i + k]; float w = d.bw[4 * i + k]; if (b == 0) w *= 1f - t; acc[b] += w; }
            acc[1 + 3 * a] += wp * t * (1f - u); acc[1 + 3 * (a + 1)] += wp * t * u;
            float tot = 0f; for (int k = 0; k < 4; k++) { int bb = 0; float bw = -1f; for (int b = 0; b < 17; b++) if (acc[b] > bw) { bw = acc[b]; bb = b; } d.bi[4 * i + k] = bb; d.bw[4 * i + k] = Mathf.Max(bw, 0f); tot += Mathf.Max(bw, 0f); acc[bb] = -1f; }
            if (tot > 0f) for (int k = 0; k < 4; k++) d.bw[4 * i + k] /= tot;
        }
        return d;
    }

""" + a)
open(p, 'w', encoding='utf-8', newline='').write(s)
print('patched')
