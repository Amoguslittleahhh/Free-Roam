using System;
using static Dsp;

// Voices without words. A throat and a mouth, calculated: vocal cords that open and close at the pitch of the voice, four resonances that move from vowel to vowel, breath and consonants made of noise (after Klatt, 1980). What comes out is
// the sound of somebody saying something, not what they say. Pure arithmetic: runs on worker threads.
public static class Throat
{
    public const int SR = 32000;
    // one syllable. from, to: the vowel at its start and end; c: what it begins with (m n hum, t k burst, s hiss, l glide, h breath, space nothing); f: pitch against the voice's own; a: loudness
    public struct Syl { public char from, to, c; public float len, f, f2, a; public Syl(char c, char from, char to, float len, float f, float f2, float a = 1f) { this.c = c; this.from = from; this.to = to; this.len = len; this.f = f; this.f2 = f2; this.a = a; } }
    static (float a, float b, float c) Mouth(char v) => v switch { 'a' => (760f, 1180f, 2500f), 'A' => (930f, 1420f, 2700f), 'e' => (530f, 1840f, 2520f), 'i' => (300f, 2250f, 3000f), 'o' => (520f, 880f, 2450f), 'u' => (330f, 800f, 2250f), 'm' => (250f, 1050f, 2150f), _ => (510f, 1450f, 2450f) };
    struct Res { float a, b, c, y1, y2; public void Set(float f, float bw, int sr) { c = -MathF.Exp(-TAU * bw / sr); b = 2f * MathF.Exp(-TAU * 0.5f * bw / sr) * MathF.Cos(TAU * Math.Min(f, sr * 0.45f) / sr); a = 1f - b - c; } public float Do(float x) { float y = a * x + b * y1 + c * y2 + 1e-20f; y2 = y1; y1 = y; return y; } }

    // f0: pitch of the voice in Hz; size: 1 a man's throat, 1.17 a woman's; breath: how much air leaks; rough: how unevenly the cords beat (a shout, a scream)
    public static float[] Say(ref Rnd r, Syl[] s, float f0, float size, float breath, float rough, int sr = SR)
    {
        float len = 0.10f; foreach (var q in s) len += q.len; int n = (int)(len * sr); var d = new float[n]; var R1 = new Res(); var R2 = new Res(); var R3 = new Res(); var R4 = new Res(); var fr = Bq.BP(5200f, 0.8f, sr); var bu = Bq.BP(2300f, 0.8f, sr); R4.Set(3500f * size, 260f, sr);
        float ph = 0f, flow = 0f, amp = 0f, air = 0f, hiss = 0f, burst = 0f, jit = 1f, beat = 1f, pitch = f0, m1 = 500f, m2 = 1500f, m3 = 2500f; int at = 0; double start = 0.02; const int STEP = 64;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr; if (i % STEP == 0)
            {
                while (at < s.Length - 1 && t > start + s[at].len) { start += s[at].len; at++; }
                var q = s[at]; float u = Clamp01((float)((t - start) / q.len)), into = (float)(t - start); var a = Mouth(q.from); var b = Mouth(q.to); float mix = Smooth((u - 0.15f) / 0.7f), g1 = Mix(a.a, b.a, mix), g2 = Mix(a.b, b.b, mix), g3 = Mix(a.c, b.c, mix); bool hum = (q.c == 'm' || q.c == 'n') && into < 0.055f; if (hum) { g1 = 260f; g2 = q.c == 'm' ? 1000f : 1600f; g3 = 2250f; } if (q.c == 'l' && into < 0.04f) { g1 = 360f; g2 = 1150f; }
                float k = i == 0 ? 1f : 0.16f; m1 += (g1 * size - m1) * k; m2 += (g2 * size - m2) * k; m3 += (g3 * size - m3) * k; bool shut = q.from == 'm' && q.to == 'm'; R1.Set(m1, 70f + rough * 60f, sr); R2.Set(m2, shut || hum ? 320f : 95f, sr); R3.Set(m3, 150f, sr);
                float vo = t < start ? 0f : q.a * (at > 0 && q.c == ' ' ? 1f : Smooth(into / 0.022f)) * (at < s.Length - 1 && s[at + 1].c == ' ' ? 1f : Smooth((float)(start + q.len - t) / (at == s.Length - 1 ? 0.09f : 0.03f))) * (hum || shut ? 0.55f : 1f), stop = q.c == 't' || q.c == 'k' ? 0.032f : q.c == 's' ? 0.075f : q.c == 'h' ? 0.05f : 0f; if (into < stop) vo *= q.c == 'h' ? 0.35f : 0f;
                amp += (vo - amp) * 0.45f; air = (breath + (q.c == 'h' && into < 0.07f ? 0.5f : 0f)) * q.a * (vo > 0.02f || q.c == 'h' ? 1f : 0f); hiss = q.c == 's' && into < 0.08f && into >= 0f ? 0.35f * MathF.Sin(3.14f * Clamp01(into / 0.08f)) : 0f; burst = (q.c == 't' || q.c == 'k') && into >= 0.012f && into < 0.030f ? 0.7f : 0f;
                pitch = f0 * Mix(q.f, q.f2, Smooth(u));
            }
            float p0 = ph; ph += pitch * jit / sr; if (ph >= 1f) { ph -= 1f; jit = 1f + (0.012f + rough * 0.05f) * r.N(); beat = 1f + (0.05f + rough * 0.45f) * r.N(); }
            float g = ph < 0.42f ? 0.5f - 0.5f * MathF.Cos(3.1416f * ph / 0.42f) : ph < 0.60f ? MathF.Cos(1.5708f * (ph - 0.42f) / 0.18f) : 0f, src = (g - flow) * sr / Math.Max(60f, pitch) * 0.16f * beat; flow = g;   // the flow through the cords, and how fast it changes
            float noise = r.N(), x = src * amp + noise * air * (0.12f + 0.25f * g) * (0.3f + amp); x = R4.Do(R3.Do(R2.Do(R1.Do(x)))); d[i] = x + fr.Do(noise) * hiss + bu.Do(noise) * burst;
        }
        return d;
    }

    static Rnd Seed(int what, int k, bool f) => new Rnd(9001 + what * 101 + k * 13 + (f ? 7 : 0)); static float F0(bool f) => f ? 205f : 116f; static float Size(bool f) => f ? 1.17f : 1f; static readonly char[] vowels = { 'a', 'e', 'i', 'o', 'u', '@', 'a', '@', 'e' }, starts = { 'm', 'n', 't', 'k', 's', 'l', 'h', ' ', 't', 'k', 'l', 'n' };
    // something said, some syllables long: the pitch wanders and sinks to the end; a question goes up
    static Syl[] Phrase(ref Rnd r, int count, bool asks, float lift = 1f) { var s = new Syl[count]; float was = 1f; for (int i = 0; i < count; i++) { float sink = 1.12f - 0.24f * i / count, f = sink * r.R(0.90f, 1.18f) * lift; bool last = i == count - 1; if (last && asks) f = 1.30f * lift; else if (last) f = 0.82f * lift; char a = vowels[r.I(vowels.Length)], b = r.U() < 0.35f ? vowels[r.I(vowels.Length)] : a; s[i] = new Syl(starts[r.I(starts.Length)], a, b, last ? r.R(0.17f, 0.25f) : r.R(0.095f, 0.17f), was, f, r.R(0.65f, 1f)); was = f; } return s; }

    public static float[] Talk(int k, bool f) { var r = Seed(1, k, f); int count = 2 + k / 2 * 3; return Shot(Say(ref r, Phrase(ref r, count, k % 2 == 1), F0(f), Size(f), 0.06f, 0.05f), SR, 0.62f, 1.6f, 0.03f, 80f); }   // k 0..5: short, middling, long; the odd ones are questions
    public static float[] Hm(int k, bool f) { var r = Seed(2, k, f); var s = k == 0 ? new[] { new Syl(' ', 'm', 'm', 0.30f, 1.08f, 0.86f) } : k == 1 ? new[] { new Syl(' ', 'm', 'm', 0.34f, 0.92f, 1.32f) } : new[] { new Syl(' ', 'm', 'm', 0.13f, 1.0f, 1.12f), new Syl('h', 'm', 'm', 0.24f, 1.22f, 0.95f) }; return Shot(Say(ref r, s, F0(f), Size(f), 0.05f, 0.03f), SR, 0.6f, 1.5f, 0.04f, 80f); }
    public static float[] Surprise(int k, bool f) { var r = Seed(3, k, f); var s = k == 0 ? new[] { new Syl('h', 'o', 'o', 0.30f, 1.75f, 1.25f) } : k == 1 ? new[] { new Syl(' ', 'e', 'e', 0.24f, 1.20f, 1.85f) } : new[] { new Syl(' ', 'a', 'a', 0.13f, 1.4f, 1.6f), new Syl('l', 'a', 'o', 0.32f, 1.75f, 1.1f) }; return Shot(Say(ref r, s, F0(f), Size(f), 0.10f, 0.10f), SR, 0.72f, 1.8f, 0.04f, 90f); }
    public static float[] Gasp(bool f) { var r = Seed(4, 0, f); var d = Say(ref r, new[] { new Syl('h', '@', 'a', 0.30f, 1f, 1f, 1f) }, 1f, Size(f), 2.6f, 0f); return Shot(d, SR, 0.5f, 1.2f, 0.08f, 250f); }
    public static float[] Scream(int k, bool f)
    {
        var r = Seed(5, k, f); float b = f ? 3.2f : 3.4f; var s = k == 0 ? new[] { new Syl(' ', 'a', 'A', 0.22f, b * 0.80f, b * 1.25f), new Syl(' ', 'A', 'A', 0.62f, b * 1.25f, b * 0.98f) } : k == 1 ? new[] { new Syl('h', 'A', 'A', 0.34f, b * 0.95f, b * 1.10f), new Syl('h', 'A', 'e', 0.40f, b * 1.12f, b * 0.80f) } : new[] { new Syl(' ', 'A', 'a', 0.52f, b * 1.05f, b * 0.72f) };
        return Shot(Say(ref r, s, F0(f) * (f ? 1.12f : 1f), Size(f) * 1.06f, 0.35f, 0.42f), SR, 0.80f, 2.4f, 0.08f, 200f);
    }
    public static float[] Angry(int k, bool f) { var r = Seed(6, k, f); var s = k == 0 ? new[] { new Syl(' ', 'o', 'i', 0.36f, 1.65f, 1.15f) } : k == 1 ? new[] { new Syl('h', 'e', 'i', 0.30f, 1.70f, 1.30f) } : new[] { new Syl('t', 'a', 'a', 0.13f, 1.5f, 1.6f), new Syl('k', 'e', 'a', 0.14f, 1.7f, 1.5f), new Syl('n', 'a', 'a', 0.26f, 1.65f, 1.0f) }; return Shot(Say(ref r, s, F0(f), Size(f), 0.12f, 0.30f), SR, 0.78f, 2.3f, 0.04f, 90f); }
    public static float[] Pain(int k, bool f) { var r = Seed(7, k, f); var s = k == 0 ? new[] { new Syl(' ', 'a', '@', 0.26f, 1.75f, 1.0f) } : k == 1 ? new[] { new Syl(' ', '@', 'm', 0.24f, 1.25f, 0.85f) } : new[] { new Syl('h', 'a', 'u', 0.36f, 1.9f, 1.1f) }; return Shot(Say(ref r, s, F0(f), Size(f), 0.22f, 0.34f), SR, 0.74f, 2.1f, 0.05f, 90f); }
    public static float[] Laugh(bool f) { var r = Seed(8, 0, f); var s = new Syl[5]; for (int i = 0; i < 5; i++) s[i] = new Syl('h', 'a', '@', 0.15f + 0.01f * i, 1.55f - 0.12f * i, 1.35f - 0.11f * i, 1f - 0.13f * i); return Shot(Say(ref r, s, F0(f), Size(f), 0.22f, 0.08f), SR, 0.6f, 1.6f, 0.06f, 90f); }
    // out of breath: out through the mouth, in again
    public static float[] Breath(bool outward) { var r = Seed(9, outward ? 1 : 0, false); int n = (int)(0.62f * SR); var d = new float[n]; var a = Bq.BP(outward ? 900f : 1500f, 0.9f, SR); var b = Bq.BP(outward ? 2300f : 3300f, 1.1f, SR); for (int i = 0; i < n; i++) { float t = i / (float)SR, w = r.N(); d[i] = (a.Do(w) + 0.45f * b.Do(w)) * Env(t, 0.62f, outward ? 0.06f : 0.2f, outward ? 0.4f : 0.16f); } return Shot(d, SR, 0.4f, 1f, 0.05f, 250f); }

    // many people talking at once, none of them to be understood. eating: a hawker centre, with cups and bowls and the ladle in the wok
    public static float[] Murmur(bool eating)
    {
        const int sr = Recipe.LOW; const float len = 9f; int n = (int)(len * sr); var r = new Rnd(eating ? 4411 : 4412); var d = new float[n]; int people = eating ? 15 : 9;
        for (int p = 0; p < people; p++)
        {
            bool f = p % 2 == 0; float f0 = F0(f) * r.R(0.85f, 1.18f), size = Size(f) * r.R(0.95f, 1.05f), gain = 0.25f + 0.75f * r.U() * r.U(), at = r.R(0f, 2f), end = at + len - 0.7f; var one = new float[n];
            while (at < end) { int count = 3 + r.I(8); var w = Say(ref r, Phrase(ref r, count, r.U() < 0.25f, r.R(0.95f, 1.15f)), f0, size, 0.06f, 0.06f, sr); if (at + w.Length / (float)sr > end + 0.6f) break; Add(one, w, 1f / Rms(w) * 0.1f, (int)(at * sr), true); at += w.Length / (float)sr + r.R(0.15f, 1.3f); }
            Add(d, Run(one, Bq.LP(r.R(1100f, 2600f), 0.6f, sr), true), gain);
        }
        var wet = (float[])d.Clone(); foreach (var (at, g) in new[] { (0.031f, 0.5f), (0.053f, 0.42f), (0.089f, 0.34f), (0.137f, 0.25f) }) Add(d, wet, g, (int)(at * sr), true);   // the hall
        if (eating) for (int i = 0; i < 42; i++) { float at = r.R(0f, len), a = 0.05f + 0.16f * r.U() * r.U(), f = r.R(1700f, 3600f); Ring(d, at, sr, f, r.R(18f, 45f), a, 0f, true); Ring(d, at, sr, f * 2.3f, 55f, a * 0.6f, 0f, true); }
        d = Loop(d, sr, 0.14f, 110f); return eating ? d : Wide(d);
    }
}
