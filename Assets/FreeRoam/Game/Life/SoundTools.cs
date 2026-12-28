using System;

// The tools the sounds are made with: noise, filters, struck things, soft limiting. Plain arithmetic without a single Unity call, because all of it runs on worker threads (and in the stand-alone check, _work/sound).
// Loops: everything that rings or filters runs round the loop twice and keeps the second round, so the end flows into the beginning without a seam.
public static class Dsp
{
    public const float TAU = 6.2831853f;

    // random numbers of its own: the same sound every time, whichever thread makes it
    public struct Rnd
    {
        uint s; public Rnd(int seed) { s = (uint)seed * 2654435761u ^ 0x9E3779B9u; if (s == 0) s = 1; for (int i = 0; i < 4; i++) N(); }
        public float N() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (int)s * 4.6566129e-10f; }   // -1..1
        public float U() => N() * 0.5f + 0.5f;                                                             // 0..1
        public float R(float a, float b) => a + (b - a) * U();
        public int I(int n) => Math.Min(n - 1, (int)(U() * n));
    }

    // second-order filter (Bristow-Johnson)
    public struct Bq
    {
        float b0, b1, b2, a1, a2, z1, z2;
        static Bq Of(float b0, float b1, float b2, float a0, float a1, float a2) => new Bq { b0 = b0 / a0, b1 = b1 / a0, b2 = b2 / a0, a1 = a1 / a0, a2 = a2 / a0 };
        static void W(float f, float q, int sr, out float c, out float al) { float w = TAU * Math.Min(f, sr * 0.46f) / sr; c = MathF.Cos(w); al = MathF.Sin(w) / (2f * q); }
        public static Bq LP(float f, float q, int sr) { W(f, q, sr, out float c, out float a); return Of((1f - c) * 0.5f, 1f - c, (1f - c) * 0.5f, 1f + a, -2f * c, 1f - a); }
        public static Bq HP(float f, float q, int sr) { W(f, q, sr, out float c, out float a); return Of((1f + c) * 0.5f, -1f - c, (1f + c) * 0.5f, 1f + a, -2f * c, 1f - a); }
        public static Bq BP(float f, float q, int sr) { W(f, q, sr, out float c, out float a); return Of(a, 0f, -a, 1f + a, -2f * c, 1f - a); }   // 1 at its centre
        public Bq Tuned(Bq to) { to.z1 = z1; to.z2 = z2; return to; }   // another setting, still ringing
        public float Do(float x) { x += 1e-18f; float y = b0 * x + z1; z1 = b1 * x - a1 * y + z2; z2 = b2 * x - a2 * y; return y; }
    }
    // one-pole low-pass
    public struct Lp { float y; public float Do(float x, float k) { y += (x - y) * k + 1e-20f; return y; } public static float K(float f, int sr) => 1f - MathF.Exp(-TAU * f / sr); }

    public static float[] New(float secs, int sr) => new float[Math.Max(1, (int)(secs * sr))];
    public static float Db(float db) => MathF.Pow(10f, db / 20f);
    public static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
    public static float Mix(float a, float b, float t) => a + (b - a) * t;
    public static float Smooth(float t) { t = Clamp01(t); return t * t * (3f - 2f * t); }
    // up over a, down over r at the end
    public static float Env(float t, float len, float a, float r) => Smooth(t / a) * Smooth((len - t) / r);
    static int Wrap(int i, int n) { i %= n; return i < 0 ? i + n : i; }

    // a filter over a whole sound; round: it is a loop
    public static float[] Run(float[] x, Bq f, bool round = false) { var y = new float[x.Length]; if (round) for (int i = 0; i < x.Length; i++) f.Do(x[i]); for (int i = 0; i < x.Length; i++) y[i] = f.Do(x[i]); return y; }
    public static void Add(float[] to, float[] x, float gain, int at = 0, bool round = false) { int n = to.Length; for (int i = 0; i < x.Length; i++) { int k = at + i; if (round) k = Wrap(k, n); else if (k < 0 || k >= n) continue; to[k] += x[i] * gain; } }
    public static float[] White(ref Rnd r, int n) { var d = new float[n]; for (int i = 0; i < n; i++) d[i] = r.N(); return d; }

    // something that was struck: a sine that dies away (decay: per second), turned instead of calculated
    public static void Ring(float[] d, float at, int sr, float f, float decay, float amp, float phase = 0f, bool round = false, float attack = 0f)
    {
        if (f >= sr * 0.47f) return; int n0 = (int)(at * sr), n = d.Length, len = (int)(Math.Min(6.9f / decay + attack, n / (float)sr) * sr); float w = TAU * f / sr, k = MathF.Exp(-decay / sr), re = MathF.Sin(phase) * amp, im = MathF.Cos(phase) * amp, c = MathF.Cos(w) * k, s = MathF.Sin(w) * k, up = attack > 0f ? 1f / (attack * sr) : 1f;
        for (int i = 0; i < len; i++) { int p = n0 + i; if (round) p = Wrap(p, n); else if (p < 0) p = -1; else if (p >= n) break; if (p >= 0) d[p] += attack > 0f && i * up < 1f ? re * i * up : re; float a = re * c + im * s; im = im * c - re * s; re = a; }
    }
    // a burst of noise through a band, dying away
    public static void Burst(float[] d, float at, int sr, ref Rnd r, float f, float q, float decay, float amp, float attack = 0.0004f, bool round = false)
    {
        int n0 = (int)(at * sr), n = d.Length, len = (int)(Math.Min(6.9f / decay + attack, n / (float)sr) * sr); var bp = Bq.BP(f, q, sr); float e = amp * Math.Max(0.7f, 0.69f * MathF.Sqrt(q * sr / (3.14f * f))), k = MathF.Exp(-decay / sr), up = 1f / Math.Max(1f, attack * sr);   // (as loud whatever the width of the band)
        for (int i = 0; i < len; i++) { float g = i * up, y = bp.Do(r.N()) * Math.Min(g, 1f) * e; if (g >= 1f) e *= k; int p = n0 + i; if (round) p = Wrap(p, n); else if (p < 0) continue; else if (p >= n) break; d[p] += y; }
    }
    // a whistle that glides from f0 to f1, with a second and third harmonic
    public static void Glide(float[] d, float at, float len, int sr, float f0, float f1, float amp, float h2 = 0.2f, float h3 = 0.06f, float curve = 1f, float vib = 0f, float vibHz = 30f, float attack = 0.012f, float release = 0.03f, bool round = false)
    {
        int n = (int)(len * sr), n0 = (int)(at * sr); float ph = 0f; for (int i = 0; i < n; i++)
        {
            float t = i / (float)n, f = f0 + (f1 - f0) * (curve == 1f ? t : MathF.Pow(t, curve)); f *= 1f + vib * MathF.Sin(TAU * vibHz * i / sr); ph += TAU * f / sr; if (ph > TAU) ph -= TAU; int p = n0 + i; if (round) p = Wrap(p, d.Length); else if (p < 0) continue; else if (p >= d.Length) break;
            d[p] += (MathF.Sin(ph) + h2 * MathF.Sin(2f * ph) + h3 * MathF.Sin(3f * ph)) * amp * Env(i / (float)sr, len, attack, release);
        }
    }
    // the pressure wave of a blast: a jump up, down through zero, a shallow long suction (Friedlander)
    public static void Blast(float[] d, float at, int sr, float T, float amp, float b = 1.4f) { int n0 = (int)(at * sr), n = (int)(T * 6f * sr); for (int i = 0; i < n; i++) { int p = n0 + i; if (p < 0 || p >= d.Length) continue; float t = i / (T * sr); d[p] += amp * (1f - t) * MathF.Exp(-b * t); } }
    // the bow and tail shock of something faster than sound: N
    public static void NWave(float[] d, float at, int sr, float T, float amp) { float n0 = at * sr, n = Math.Max(3f, T * sr); for (int i = 0; i <= (int)n + 1; i++) { int p = (int)n0 + i; if (p < 0 || p >= d.Length) continue; float t = i / n; d[p] += t <= 1f ? amp * (1f - 2f * t) : 0f; } }

    // ---------- finishing ----------
    static float Peak(float[] d) { float p = 1e-6f; foreach (var x in d) p = Math.Max(p, Math.Abs(x)); return p; }
    public static float Rms(float[] d) { double s = 0; foreach (var x in d) s += x * x; return (float)Math.Sqrt(s / d.Length) + 1e-9f; }
    // a single sound: no direct current, driven into a soft limiter (drive > 1: denser and louder without a higher peak), its end faded out
    public static float[] Shot(float[] d, int sr, float peak, float drive = 1f, float fade = 0.02f, float lowCut = 28f)
    {
        var hp = Bq.HP(lowCut, 0.7f, sr); for (int i = 0; i < d.Length; i++) d[i] = hp.Do(d[i]); float g = drive / Peak(d), top = MathF.Tanh(drive); int n = d.Length, f = Math.Min(n, (int)(fade * sr));
        for (int i = 0; i < n; i++) d[i] = MathF.Tanh(d[i] * g) / top * peak; for (int i = 0; i < f; i++) d[n - 1 - i] *= i / (float)f; return d;
    }
    // a loop brought to a loudness; what sticks out above 0.9 is bent back
    public static float[] Loop(float[] d, int sr, float rms, float lowCut = 28f)
    {
        if (lowCut > 0f) d = Run(d, Bq.HP(lowCut, 0.7f, sr), true); float g = rms / Rms(d); for (int i = 0; i < d.Length; i++) { float x = d[i] * g, a = Math.Abs(x); if (a > 0.6f) x = Math.Sign(x) * (0.6f + 0.35f * MathF.Tanh((a - 0.6f) / 0.35f)); d[i] = x; } return d;
    }
    // two ears from one loop: the right one hears it half a round later (for noises that have no pitch in common)
    public static float[] Wide(float[] d, float mono = 0f) { int n = d.Length, h = n / 2; var o = new float[n * 2]; for (int i = 0; i < n; i++) { float a = d[i], b = d[(i + h) % n]; o[2 * i] = a + (b - a) * mono * 0.5f; o[2 * i + 1] = b + (a - b) * mono * 0.5f; } return o; }
    public static float[] Pair(float[] l, float[] r) { var o = new float[l.Length * 2]; for (int i = 0; i < l.Length; i++) { o[2 * i] = l[i]; o[2 * i + 1] = r[i]; } return o; }
    // slow swelling between lo and hi made of whole rounds of the loop
    public static float[] Swell(ref Rnd r, int n, int maxRounds, float lo, float hi) { var p = new float[maxRounds]; for (int k = 0; k < maxRounds; k++) p[k] = r.R(0f, TAU); var d = new float[n]; float sum = 0f; for (int k = 0; k < maxRounds; k++) sum += 1f / (k + 1.5f); const int STEP = 32; float V(int i) { float s = 0f; for (int k = 0; k < maxRounds; k++) s += MathF.Sin(TAU * (k + 1) * i / n + p[k]) / (k + 1.5f); return lo + (hi - lo) * Clamp01(0.5f + 0.8f * s / sum); } for (int i = 0; i < n; i += STEP) { float a = V(i), b = V(i + STEP); for (int j = 0; j < STEP && i + j < n; j++) d[i + j] = a + (b - a) * j / STEP; } return d; }
}
