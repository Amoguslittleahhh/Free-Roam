p='Assets/FreeRoam/OwnHandsSolver.cs'; s=open(p,encoding='utf-8').read()
a="        if (best >= 1f && SearchGuide) for (int i = 0; i < testSurfs.Count; i++) best = Mathf.Min(best, Mathf.Max(0.012f, testSurfs[i].BoxDist(p)));\n        return best;\n    }"
assert a in s
s=s.replace(a,"        if (best >= 1f && SearchGuide) for (int i = 0; i < testSurfs.Count; i++) best = Mathf.Min(best, Mathf.Max(0.012f, testSurfs[i].BoxDist(p)));\n        return FixSign(p, best);\n    }\n"
"    // (2026-11-13) round the pistol grip the mesh test calls open air 'deep inside' (the thin open shells there: behind the top of the grip it reported 38 mm inside, exactly where the web of the thumb belongs).\n"
"    // Nothing in that zone but the grip post and its neck is thicker than a centimetre, so a mesh answer deeper than 6 mm stands only where the measured post shape agrees.\n"
"    public static bool SignFix = true;\n"
"    float FixSign(Vector3 p, float d)\n    {\n        if (d > -0.006f || !SignFix || basePiv == null) return d; Vector3 g = basePiv.InverseTransformPoint(p);\n"
"        if (g.z > -0.02f || g.z < -0.16f || g.y > 0.010f || g.y < -0.13f || Mathf.Abs(g.x) > 0.08f) return d;\n"
"        float a = Mathf.Min(PostSD(new Vector3(g.x, Mathf.Min(g.y, -0.013f), g.z)), TrigSD(g)); return a > 0.002f ? Mathf.Min(-d, a) : d;\n    }")
open(p,'w',encoding='utf-8',newline='').write(s)
p='Assets/FreeRoam/OwnHandsConform.cs'; s=open(p,encoding='utf-8').read()
a="        if (confXf) n = confDI.MultiplyVector(n);\n        return best;"
assert a in s
s=s.replace(a,"        if (confXf) n = confDI.MultiplyVector(n);\n        return best < -0.006f ? FixSign(p, best) : best;")
open(p,'w',encoding='utf-8',newline='').write(s); print('patched')
