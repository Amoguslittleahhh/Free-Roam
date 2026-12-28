using System;
using static Dsp;

// How each sound is made. Guns and blows, steps, machines, weather, animals; voices are in SoundVoices.cs. No Unity calls in here (worker threads). Every recipe takes a number k: the take, so that no two shots or steps in a row are the same.
public static class Recipe
{
    public const int SR = 44100, MID = 32000, LOW = 22050, DEEP = 16000;
    static Rnd Seed(string s, int k) { int h = 5; foreach (char c in s) h = unchecked(h * 31 + c); return new Rnd(h * 131 + k * 7919 + 17); }

    // ---------- guns ----------
    // What a calibre sounds like from behind it. T: length of the muzzle blast's pressure push (more powder: longer, deeper), boom: the low thump, bright: how much of the hiss is high, action: the moving parts (0: worked by hand)
    struct Cal { public float T, boom, boomAmp, bright, hiss, crack, len, action, drive; }
    static Cal Of(string c) => c switch
    {
        "9mm" => new Cal { T = 0.0007f, boom = 185f, boomAmp = 0.42f, bright = 5200f, hiss = 60f, crack = 0f, len = 0.30f, action = 0.12f, drive = 2.2f },
        "57" => new Cal { T = 0.0006f, boom = 190f, boomAmp = 0.35f, bright = 6800f, hiss = 70f, crack = 0.5f, len = 0.28f, action = 0.10f, drive = 2.2f },
        "762" => new Cal { T = 0.0013f, boom = 104f, boomAmp = 0.46f, bright = 4700f, hiss = 38f, crack = 0.55f, len = 0.42f, action = 0.10f, drive = 3.0f },
        "12ga" => new Cal { T = 0.0021f, boom = 84f, boomAmp = 0.58f, bright = 3600f, hiss = 27f, crack = 0f, len = 0.50f, action = 0f, drive = 3.2f },
        "338" => new Cal { T = 0.0024f, boom = 72f, boomAmp = 0.60f, bright = 4600f, hiss = 24f, crack = 0.8f, len = 0.60f, action = 0f, drive = 3.4f },
        "30" => new Cal { T = 0.0032f, boom = 68f, boomAmp = 0.70f, bright = 3800f, hiss = 20f, crack = 0.7f, len = 0.70f, action = 0f, drive = 3.4f },     // the cannon of an armoured vehicle
        "120" => new Cal { T = 0.0062f, boom = 46f, boomAmp = 0.80f, bright = 3300f, hiss = 9f, crack = 0.6f, len = 1.30f, action = 0f, drive = 3.8f },   // a tank's gun
        _ => new Cal { T = 0.0010f, boom = 128f, boomAmp = 0.45f, bright = 5900f, hiss = 46f, crack = 0.7f, len = 0.38f, action = 0.12f, drive = 2.8f },   // 5.56
    };
    // close by: the crack and the blast, the hiss of the gas, the thump, the first echoes off the ground and the nearest walls, the bolt going back and forth
    public static float[] Shot(string cal, int k)
    {
        var c = Of(cal); var r = Seed("shot" + cal, k); var d = New(c.len, SR); float t0 = 0.0008f, v = r.R(0.94f, 1.06f);
        Blast(d, t0, SR, c.T * v, 1f); if (c.crack > 0f) NWave(d, t0 + 0.0002f, SR, 0.00028f, c.crack);
        Blast(d, t0 + 0.0031f * r.R(0.9f, 1.15f), SR, c.T * 1.3f, 0.42f);                              // off the ground
        var lp = new Lp(); float slow = 0f; int n0 = (int)(t0 * SR);
        for (int i = n0; i < d.Length; i++)
        {   // the gas: bright at first, duller as it slows down; a fast part and a slow part
            float t = (i - n0) / (float)SR, n = lp.Do(r.N(), Lp.K(Mix(700f, c.bright, MathF.Exp(-t * 34f)), SR)); slow += (n - slow) * 0.09f;
            d[i] += n * (1.3f * MathF.Exp(-t * c.hiss * 3.0f) + 0.62f * MathF.Exp(-t * c.hiss * 0.72f)) + slow * 1.5f * MathF.Exp(-t * c.hiss * 0.40f);
        }
        float ph = 0f; for (int i = n0; i < d.Length; i++) { float t = (i - n0) / (float)SR; ph += TAU * c.boom * v * (0.75f + 1.5f * MathF.Exp(-t * 42f)) / SR; d[i] += MathF.Sin(ph) * c.boomAmp * MathF.Exp(-t * (20f + c.boom * 0.20f)) * Smooth(t * 700f); }
        // early echoes: each one later, softer and duller
        var dry = (float[])d.Clone(); for (int e = 0; e < 8; e++) { float at = 0.011f * MathF.Pow(1.42f, e) * r.R(0.85f, 1.15f); Add(d, Run(dry, Bq.LP(5200f * MathF.Pow(0.76f, e), 0.6f, SR)), 0.30f * MathF.Pow(0.80f, e) * (r.U() < 0.5f ? -1f : 1f), (int)(at * SR)); }
        d = Dsp.Shot(d, SR, 0.92f, c.drive, 0.06f);
        if (c.action > 0f) { float b = cal == "9mm" ? 0.022f : 0.030f, f = b + (cal == "9mm" ? 0.030f : 0.040f); foreach (float at in new[] { b, f }) { Burst(d, at, SR, ref r, 3600f, 1.2f, 210f, c.action * 0.6f); Ring(d, at, SR, r.R(2300f, 2700f), 120f, c.action * 0.5f); Ring(d, at, SR, r.R(4100f, 5200f), 170f, c.action * 0.35f); } }
        return d;
    }
    // from several streets away: the high part has been lost on the way, the bang has been smeared by every wall it met. big: 0 pistols, 1 rifles, 2 heavy
    public static float[] Far(int big, int k)
    {
        var r = Seed("far" + big, k); float f = big == 0 ? 1500f : big == 1 ? 1050f : 700f; var d = New(1.7f, LOW); Blast(d, 0.002f, LOW, big == 2 ? 0.006f : 0.0036f, 1f, 1.1f); var lp = new Lp();
        for (int i = 40; i < d.Length; i++) { float t = (i - 40) / (float)LOW; d[i] += lp.Do(r.N(), Lp.K(Mix(260f, f, MathF.Exp(-t * 9f)), LOW)) * (0.9f * MathF.Exp(-t * 26f) + 0.30f * MathF.Exp(-t * 4.2f)) * Smooth(t * 400f); }
        var dry = (float[])d.Clone(); for (int e = 0; e < 7; e++) Add(d, Run(dry, Bq.LP(f * MathF.Pow(0.82f, e), 0.6f, LOW)), 0.55f * MathF.Pow(0.72f, e), (int)((0.05f + 0.11f * e * r.R(0.8f, 1.3f)) * LOW));
        d = Run(d, Bq.LP(f * 1.5f, 0.6f, LOW)); return Dsp.Shot(d, LOW, 0.85f, 1.8f, 0.4f);
    }
    // what the surroundings answer (two ears). where: 0 a street between buildings: close and dense, slapping back and forth; 1 open ground: little at first, then single echoes from far; 2 a room: short, hard
    public static float[] Tail(int where, int k)
    {
        float[] One(int ear)
        {
            var r = Seed("tail" + where + "." + ear, k); float len = where == 0 ? 2.1f : where == 1 ? 2.6f : 0.65f; var d = New(len, LOW); var lp = new Lp(); var l2 = new Lp();
            if (where == 2)
            {
                for (int i = 0; i < d.Length; i++) { float t = i / (float)LOW; d[i] = lp.Do(r.N(), Lp.K(Mix(900f, 6500f, MathF.Exp(-t * 9f)), LOW)) * MathF.Exp(-t * 11f) * Smooth(t * 300f); }
                for (int m = 0; m < 9; m++) Ring(d, r.R(0f, 0.01f), LOW, r.R(85f, 520f), r.R(9f, 16f), 0.10f); return d;
            }
            if (where == 0)
            {
                for (int i = 0; i < d.Length; i++) { float t = i / (float)LOW, n = l2.Do(lp.Do(r.N(), Lp.K(Mix(380f, 2300f, MathF.Exp(-t * 3.4f)), LOW)), 0.45f); d[i] = n * (0.95f * MathF.Exp(-t * 7f) + 0.36f * MathF.Exp(-t * 2.5f)) * Smooth(t / 0.018f); }
                var dry = new float[(int)(0.05f * LOW)]; for (int i = 0; i < dry.Length; i++) dry[i] = lp.Do(r.N(), 0.5f) * MathF.Exp(-i / (0.011f * LOW)); float at = 0.045f; for (int e = 0; e < 14 && at < len - 0.1f; e++) { Add(d, Run(dry, Bq.LP(2700f * MathF.Pow(0.86f, e), 0.7f, LOW)), 0.85f * MathF.Pow(0.80f, e), (int)(at * LOW)); at += (e % 2 == 0 ? 0.052f : 0.088f) * r.R(0.93f, 1.07f); }   // 14 m to one side, 24 m to the other
                return d;
            }
            for (int i = 0; i < d.Length; i++) { float t = i / (float)LOW; d[i] = l2.Do(lp.Do(r.N(), Lp.K(Mix(200f, 1400f, MathF.Exp(-t * 2f)), LOW)), 0.30f) * 0.5f * MathF.Exp(-t * 2.7f) * Smooth(t / 0.05f); }
            for (int e = 0; e < 7; e++) { float at = r.R(0.22f, 1.5f), g = 0.62f * MathF.Exp(-at * 1.3f); int n0 = (int)(at * LOW), n = (int)(0.32f * LOW); var q = new Lp(); var q2 = new Lp(); float kf = Lp.K(1700f * MathF.Exp(-at * 0.6f), LOW); for (int i = 0; i < n && n0 + i < d.Length; i++) { float t = i / (float)LOW; d[n0 + i] += q2.Do(q.Do(r.N(), kf), kf) * 1.7f * g * MathF.Exp(-t * 15f) * Smooth(t / 0.012f); } }
            return d;
        }
        var a = One(0); var b = One(1); float fade = 0.5f * a.Length / LOW; return Pair(Dsp.Shot(a, LOW, 0.8f, 1.6f, fade, 45f), Dsp.Shot(b, LOW, 0.8f, 1.6f, fade, 45f));
    }
    // a round going by: faster than sound it cracks like a whip, slower it only hisses past
    public static float[] Whip(int k) { var r = Seed("whip", k); var d = New(0.16f, SR); NWave(d, 0.0005f, SR, 0.00034f * r.R(0.85f, 1.2f), 1f); NWave(d, 0.0005f + r.R(0.0022f, 0.0045f), SR, 0.0005f, 0.38f); Burst(d, 0.0008f, SR, ref r, 5200f, 0.6f, 95f, 0.30f); Burst(d, 0.012f, SR, ref r, 2300f, 0.7f, 42f, 0.12f); return Dsp.Shot(d, SR, 0.85f, 1.6f, 0.05f, 200f); }
    public static float[] Whizz(int k)
    {
        var r = Seed("whizz", k); var d = New(0.24f, SR); var bp = Bq.BP(3000f, 2f, SR); float f0 = r.R(5200f, 6800f), f1 = r.R(1300f, 1900f); for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; if (i % 32 == 0) bp = bp.Tuned(Bq.BP(Mix(f0, f1, Smooth((t - 0.04f) / 0.12f)), 2.2f, SR)); d[i] = bp.Do(r.N()) * MathF.Exp(-MathF.Pow((t - 0.085f) / 0.045f, 2f)); } return Dsp.Shot(d, SR, 0.6f, 1.2f, 0.03f, 200f);
    }

    // ---------- where the bullets go ----------
    public static float[] HitStone(int k)
    {
        var r = Seed("stone", k); var d = New(0.42f, SR); Burst(d, 0.001f, SR, ref r, 2600f, 0.5f, 130f, 0.9f); Ring(d, 0.001f, SR, r.R(620f, 980f), 95f, 0.5f); Ring(d, 0.001f, SR, r.R(1500f, 2100f), 140f, 0.35f); Ring(d, 0.001f, SR, 170f, 60f, 0.45f);
        for (int i = 0; i < 22; i++) { float at = 0.03f + 0.32f * r.U() * r.U(); Burst(d, at, SR, ref r, r.R(1800f, 6500f), 2.5f, r.R(180f, 420f), 0.10f * MathF.Exp(-at * 5f)); } return Dsp.Shot(d, SR, 0.85f, 1.7f, 0.05f, 60f);   // crumbs falling
    }
    public static float[] HitMetal(int k)
    {
        var r = Seed("metal", k); var d = New(0.55f, SR); Burst(d, 0.001f, SR, ref r, 3400f, 0.5f, 220f, 0.8f); float b = r.R(330f, 520f); float[] m = { 1f, 1.71f, 2.43f, 3.62f, 5.13f, 7.4f, 9.6f }; for (int i = 0; i < m.Length; i++) Ring(d, 0.001f, SR, b * m[i] * r.R(0.96f, 1.04f), 16f + i * 9f, 0.52f / (1f + i * 0.45f), r.R(0f, 3f)); return Dsp.Shot(d, SR, 0.85f, 1.6f, 0.08f, 70f);
    }
    public static float[] HitGlass(int k)
    {
        var r = Seed("glass", k); var d = New(0.95f, SR); Burst(d, 0.001f, SR, ref r, 5200f, 0.5f, 90f, 0.8f); Burst(d, 0.001f, SR, ref r, 1500f, 0.7f, 120f, 0.4f);
        for (int i = 0; i < 70; i++) { float at = 0.004f + 0.7f * MathF.Pow(r.U(), 1.9f), a = 0.22f * MathF.Exp(-at * 3f) * r.R(0.4f, 1f); Ring(d, at, SR, r.R(2600f, 8800f), r.R(28f, 95f), a, r.R(0f, 6f)); Ring(d, at, SR, r.R(4600f, 11000f), r.R(60f, 150f), a * 0.6f); } return Dsp.Shot(d, SR, 0.75f, 1.4f, 0.15f, 200f);
    }
    public static float[] HitBody(int k) { var r = Seed("body", k); var d = New(0.24f, SR); Ring(d, 0.001f, SR, r.R(125f, 155f), 75f, 0.55f); Burst(d, 0.001f, SR, ref r, 480f, 0.6f, 60f, 0.95f); Burst(d, 0.002f, SR, ref r, 1600f, 0.7f, 100f, 0.55f); return Dsp.Shot(d, SR, 0.8f, 1.6f, 0.04f); }
    public static float[] HitEarth(int k) { var r = Seed("earth", k); var d = New(0.40f, SR); Burst(d, 0.001f, SR, ref r, 330f, 0.6f, 42f, 0.9f, 0.001f); Ring(d, 0.001f, SR, 88f, 40f, 0.5f); for (int i = 0; i < 26; i++) { float at = 0.03f + 0.3f * r.U() * r.U(); Burst(d, at, SR, ref r, r.R(900f, 3600f), 1.4f, 160f, 0.13f * MathF.Exp(-at * 5f)); } return Dsp.Shot(d, SR, 0.7f, 1.5f, 0.06f); }
    public static float[] Ricochet(int k) { var r = Seed("ricochet", k); float len = r.R(0.45f, 0.75f); var d = New(len, SR); float a = r.R(3000f, 4400f), b = r.R(900f, 1500f); Glide(d, 0.004f, len - 0.01f, SR, a, b, 0.4f, 0.35f, 0.12f, 0.6f, 0.03f, r.R(38f, 62f), 0.01f, len * 0.95f); Glide(d, 0.004f, len - 0.01f, SR, a * 1.47f, b * 1.38f, 0.12f, 0f, 0f, 0.7f, 0.02f, 71f, 0.01f, len * 0.95f); Burst(d, 0.001f, SR, ref r, 3000f, 0.6f, 200f, 0.9f); return Dsp.Shot(d, SR, 0.5f, 1f, 0.1f, 200f); }

    // ---------- big noises ----------
    public static float[] Explosion(int k)
    {
        var r = Seed("explosion", k); const int sr = MID; var d = New(4.2f, sr); Blast(d, 0.002f, sr, 0.007f, 1.1f, 1f); var lp = new Lp(); var l2 = new Lp(); float ph = 0f;
        for (int i = 64; i < d.Length; i++) { float t = (i - 64) / (float)sr; float n = lp.Do(r.N(), Lp.K(Mix(150f, 5200f, MathF.Exp(-t * 5.5f)), sr)), rum = l2.Do(n, 0.03f); d[i] += n * (1.0f * MathF.Exp(-t * 7f) + 0.32f * MathF.Exp(-t * 1.5f)) + rum * 2.4f * MathF.Exp(-t * 0.95f); ph += TAU * (34f + 52f * MathF.Exp(-t * 7f)) / sr; d[i] += MathF.Sin(ph) * 0.95f * MathF.Exp(-t * 3.2f); }
        for (int i = 0; i < 60; i++) { float at = 0.35f + 2.6f * r.U() * r.U(); float a = 0.10f * MathF.Exp(-at * 0.8f); if (r.U() < 0.5f) Ring(d, at, sr, r.R(500f, 4200f), r.R(25f, 90f), a); else Burst(d, at, sr, ref r, r.R(700f, 4000f), 1.5f, 120f, a * 1.4f); } return Dsp.Shot(d, sr, 0.95f, 3.2f, 1.2f);   // pieces coming down
    }
    // near: the air is torn open; far: a long roll
    public static float[] Thunder(int k)
    {
        bool near = k < 2; var r = Seed("thunder", k); const int sr = LOW; float len = near ? 7f : 9f; var d = New(len, sr); var lp = new Lp(); var l2 = new Lp(); var env = new float[d.Length]; int bangs = near ? 11 : 9;
        for (int b = 0; b < bangs; b++) { float at = near ? (b < 5 ? r.R(0.02f, 0.45f) : r.R(0.5f, 4.2f)) : (b == 0 ? 0.05f : r.R(0.4f, 5.8f)), a = near ? (b < 5 ? r.R(0.6f, 1f) : r.R(0.15f, 0.45f)) : r.R(0.3f, 0.9f), up = near ? 0.008f : r.R(0.12f, 0.35f), dn = near ? r.R(1.4f, 4f) : r.R(0.7f, 1.6f); int n0 = (int)(at * sr); for (int i = n0; i < env.Length; i++) { float t = (i - n0) / (float)sr; env[i] += a * Smooth(t / up) * MathF.Exp(-t * dn); } }
        for (int i = 0; i < d.Length; i++) { float t = i / (float)sr, f = near ? Mix(110f, 3400f, MathF.Exp(-t * 2.6f)) : Mix(75f, 210f, MathF.Exp(-t * 0.5f)); d[i] = l2.Do(lp.Do(r.N(), Lp.K(f, sr)), Lp.K(f * 1.6f, sr)) * env[i] * MathF.Sqrt(3400f / f); }
        return Dsp.Shot(d, sr, 0.9f, near ? 2.6f : 1.9f, 2f, 32f);
    }
    // a collision: sheet metal buckling, plastic breaking, in the big ones glass
    public static float[] Crash(int k)
    {
        bool big = k >= 2; var r = Seed("crash", k); float len = big ? 1.5f : 0.6f; var d = New(len, SR); Ring(d, 0.001f, SR, big ? 62f : 92f, big ? 13f : 26f, 0.9f); Burst(d, 0.001f, SR, ref r, 700f, 0.4f, big ? 12f : 26f, 0.9f, 0.003f); int hits = big ? 9 : 4;
        for (int h = 0; h < hits; h++) { float at = h == 0 ? 0.002f : r.R(0.01f, big ? 0.32f : 0.09f), a = h == 0 ? 0.6f : r.R(0.15f, 0.45f), b = r.R(170f, 420f); for (int m = 0; m < 9; m++) Ring(d, at, SR, b * (1f + m * r.R(0.55f, 0.95f)), r.R(13f, 45f), a * 0.42f / (1f + m * 0.3f), r.R(0f, 6f)); Burst(d, at, SR, ref r, r.R(1400f, 3600f), 0.6f, r.R(25f, 60f), a * 0.8f, 0.002f); }
        if (big) for (int i = 0; i < 80; i++) { float at = 0.03f + 1.1f * MathF.Pow(r.U(), 1.7f); Ring(d, at, SR, r.R(2600f, 9000f), r.R(35f, 110f), 0.13f * MathF.Exp(-at * 2f)); } return Dsp.Shot(d, SR, 0.9f, 2.3f, 0.2f);
    }
    public static float[] Thud(int k) { var r = Seed("thud", k); var d = New(0.26f, SR); Ring(d, 0.001f, SR, r.R(92f, 115f), 48f, 0.75f); Burst(d, 0.001f, SR, ref r, 300f, 0.6f, 40f, 0.95f, 0.002f); Burst(d, 0.001f, SR, ref r, 1000f, 0.6f, 85f, 0.42f); return Dsp.Shot(d, SR, 0.85f, 1.4f, 0.05f); }

    // a stun gun: nineteen sparks a second for a second and a half
    public static float[] Taser() { var r = Seed("taser", 0); var d = New(1.5f, SR); for (int i = 0; i < 28; i++) { float at = 0.002f + i / 19f + 0.002f * r.N(); if (at > 1.45f) break; Burst(d, at, SR, ref r, 4200f, 0.6f, 330f, r.R(0.6f, 1f), 0.0002f); Ring(d, at, SR, r.R(1700f, 2300f), 260f, 0.4f); } return Dsp.Shot(d, SR, 0.6f, 1.4f, 0.05f, 300f); }

    // ---------- hands and guns ----------
    static void Clack(float[] d, float at, ref Rnd r, float f, float amp, float decay = 130f) { Burst(d, at, SR, ref r, f * 1.7f, 0.7f, decay * 1.7f, amp * 0.8f, 0.0002f); Ring(d, at, SR, f, decay, amp * 0.6f); Ring(d, at, SR, f * 1.83f, decay * 1.3f, amp * 0.42f, 1f); Ring(d, at, SR, f * 2.71f, decay * 1.5f, amp * 0.28f, 2f); }
    static void Slide(float[] d, float at, float len, ref Rnd r, float f, float amp) { var bp = Bq.BP(f, 0.9f, SR); int n0 = (int)(at * SR), n = (int)(len * SR); for (int i = 0; i < n && n0 + i < d.Length; i++) { float t = i / (float)n; d[n0 + i] += bp.Do(r.N()) * amp * MathF.Sin(3.1416f * MathF.Min(1f, t * 1.1f)) * (0.75f + 0.25f * MathF.Sin(i * 0.021f)); } }
    public static float[] Click(int k) { var r = Seed("click", k); var d = New(0.06f, SR); Clack(d, 0.001f, ref r, r.R(2150f, 2450f), 0.8f, 230f); Burst(d, 0.012f, SR, ref r, 4800f, 1f, 420f, 0.25f); return Dsp.Shot(d, SR, 0.8f, 1.2f, 0.01f, 200f); }
    public static float[] Reload(int k) { var r = Seed("reload", k); var d = New(0.55f, SR); Clack(d, 0.004f, ref r, 1500f, 0.6f, 150f); Slide(d, 0.03f, 0.22f, ref r, 1900f, 0.18f); Clack(d, 0.30f, ref r, 760f, 0.9f, 80f); Clack(d, 0.315f, ref r, 1750f, 0.6f, 120f); return Dsp.Shot(d, SR, 0.8f, 1.5f, 0.04f, 80f); }
    // a catch and a scrape; a hollow slide ending in a knock; steel drawn back and let go
    public static float[] MagOut(int k) { var r = Seed("magout", k); var d = New(0.26f, SR); Clack(d, 0.002f, ref r, r.R(1900f, 2200f), 0.7f, 210f); Slide(d, 0.02f, 0.13f, ref r, 1500f, 0.42f); Ring(d, 0.03f, SR, 410f, 38f, 0.12f); Clack(d, 0.155f, ref r, 1200f, 0.22f, 160f); return Dsp.Shot(d, SR, 0.75f, 1.4f, 0.03f, 120f); }
    public static float[] MagIn(int k) { var r = Seed("magin", k); var d = New(0.30f, SR); Slide(d, 0.001f, 0.06f, ref r, 1250f, 0.35f); Clack(d, 0.055f, ref r, r.R(330f, 390f), 1f, 70f); Clack(d, 0.056f, ref r, r.R(1450f, 1750f), 0.6f, 130f); Clack(d, 0.083f, ref r, 2600f, 0.22f, 240f); return Dsp.Shot(d, SR, 0.8f, 1.6f, 0.04f, 90f); }
    public static float[] Rack(int k) { var r = Seed("rack", k); var d = New(0.36f, SR); Slide(d, 0.001f, 0.085f, ref r, 2300f, 0.45f); Clack(d, 0.088f, ref r, r.R(1050f, 1300f), 0.75f, 120f); Slide(d, 0.125f, 0.05f, ref r, 2700f, 0.35f); Clack(d, 0.182f, ref r, r.R(800f, 940f), 1f, 95f); Clack(d, 0.184f, ref r, 2350f, 0.6f, 150f); return Dsp.Shot(d, SR, 0.85f, 1.7f, 0.05f, 90f); }
    // a brass case on stone: it bounces, each time sooner and softer
    public static float[] Tinkle(int k) { var r = Seed("tinkle", k); var d = New(0.42f, SR); float at = 0.001f, gap = r.R(0.10f, 0.13f), a = 0.8f, b = r.R(4300f, 4900f); for (int i = 0; i < 4; i++) { Ring(d, at, SR, b, 34f, a * 0.55f); Ring(d, at, SR, b * 1.51f, 44f, a * 0.42f, 1f); Ring(d, at, SR, b * 1.93f, 60f, a * 0.25f, 2f); Burst(d, at, SR, ref r, 7000f, 1f, 500f, a * 0.3f, 0.0002f); at += gap; gap *= 0.6f; a *= 0.5f; } return Dsp.Shot(d, SR, 0.75f, 1.1f, 0.06f, 400f); }

    // ---------- steps ----------
    // heel and sole, on: 0 paving, 1 road, 2 grass, 3 tiles, 4 metal, 5 the splash of a wet one (played on top)
    public static float[] Step(int on, int k)
    {
        var r = Seed("step" + on, k); float roll = r.R(0.050f, 0.075f); var d = New(on == 4 ? 0.34f : on == 2 || on == 5 ? 0.26f : 0.20f, MID); const int sr = MID; float h = 0.001f;
        switch (on)
        {
            case 0: case 1:
            {
                bool road = on == 1; Ring(d, h, sr, r.R(125f, 165f), 110f, 0.5f); Burst(d, h, sr, ref r, 520f, 0.6f, 105f, 0.75f, 0.001f); Burst(d, h, sr, ref r, road ? 1500f : 2000f, 0.7f, 170f, road ? 0.36f : 0.55f); Burst(d, roll, sr, ref r, road ? 900f : 1200f, 0.5f, 62f, 0.30f, 0.006f);   // the heel, then the sole rolling off
                for (int i = 0; i < (road ? 12 : 7); i++) Burst(d, r.R(0.01f, 0.12f), sr, ref r, r.R(2600f, 5600f), 2f, 480f, r.R(0.04f, 0.13f)); break;   // grit
            }
            case 2: Ring(d, h, sr, 110f, 60f, 0.2f); Burst(d, h, sr, ref r, 380f, 0.6f, 60f, 0.5f, 0.004f); for (int i = 0; i < 34; i++) { float at = r.R(0f, 0.17f); Burst(d, at, sr, ref r, r.R(1800f, 7200f), 1.3f, r.R(120f, 300f), 0.16f * MathF.Exp(-at * 5f) * 1.7f, 0.002f); } break;
            case 3: Ring(d, h, sr, r.R(170f, 210f), 110f, 0.55f); Burst(d, h, sr, ref r, 2300f, 0.7f, 240f, 0.8f, 0.0002f); Ring(d, h, sr, r.R(1250f, 1500f), 130f, 0.28f); Burst(d, roll, sr, ref r, 1700f, 0.6f, 120f, 0.34f, 0.003f); break;
            case 4: { float b = r.R(210f, 260f); float[] m = { 1f, 1.62f, 2.35f, 3.4f, 4.9f, 7.1f }; for (int i = 0; i < m.Length; i++) { Ring(d, h, sr, b * m[i], 15f + 7f * i, 0.4f / (1f + 0.4f * i), i); Ring(d, roll, sr, b * m[i] * 1.01f, 20f + 8f * i, 0.17f / (1f + 0.4f * i), i); } Burst(d, h, sr, ref r, 1900f, 0.7f, 170f, 0.5f); break; }
            default: Burst(d, 0.004f, sr, ref r, 2600f, 0.5f, 42f, 0.5f, 0.012f); for (int i = 0; i < 16; i++) { float at = r.R(0f, 0.16f), f = r.R(700f, 2600f); Glide(d, at, 0.022f, sr, f, f * 1.7f, 0.18f * MathF.Exp(-at * 6f), 0f, 0f, 1f, 0f, 30f, 0.003f, 0.014f); } break;   // drops thrown up: little bubbles, each rising in pitch
        }
        return Dsp.Shot(d, sr, 0.8f, 1.4f, 0.04f, on == 5 ? 200f : 45f);
    }
    public static float[] Land(int k) { var r = Seed("land", k); const int sr = MID; var d = New(0.34f, sr); foreach (float at in new[] { 0.001f, r.R(0.018f, 0.035f) }) { Ring(d, at, sr, r.R(78f, 96f), 48f, 0.7f); Burst(d, at, sr, ref r, 380f, 0.5f, 48f, 0.95f, 0.002f); Burst(d, at, sr, ref r, 1500f, 0.6f, 110f, 0.5f); } Burst(d, 0.05f, sr, ref r, 2600f, 0.6f, 32f, 0.10f, 0.02f); return Dsp.Shot(d, sr, 0.85f, 1.8f, 0.08f); }
    public static float[] Cloth(int k) { var r = Seed("cloth", k); const int sr = MID; var d = New(0.32f, sr); for (int i = 0; i < 9; i++) { float at = r.R(0f, 0.2f); Burst(d, at, sr, ref r, r.R(900f, 3400f), 0.8f, r.R(22f, 48f), r.R(0.2f, 0.5f), r.R(0.012f, 0.04f)); } return Dsp.Shot(d, sr, 0.6f, 1.1f, 0.08f, 250f); }
    public static float[] Gulp() { var d = New(0.20f, MID); Glide(d, 0.01f, 0.07f, MID, 190f, 420f, 0.7f, 0.3f, 0.1f, 1f, 0f, 30f, 0.012f, 0.03f); Glide(d, 0.095f, 0.05f, MID, 320f, 210f, 0.35f, 0.2f, 0f, 1f, 0f, 30f, 0.01f, 0.025f); var r = Seed("gulp", 0); Burst(d, 0.005f, MID, ref r, 700f, 1f, 60f, 0.16f, 0.01f); return Dsp.Shot(d, MID, 0.7f, 1.2f, 0.03f, 90f); }
    public static float[] Bite() { var r = Seed("bite", 0); var d = New(0.14f, MID); for (int i = 0; i < 9; i++) Burst(d, r.R(0f, 0.05f), MID, ref r, r.R(1300f, 4200f), 1f, r.R(90f, 240f), r.R(0.2f, 0.6f), 0.001f); Ring(d, 0.002f, MID, 210f, 90f, 0.3f); return Dsp.Shot(d, MID, 0.65f, 1.3f, 0.03f, 110f); }

    // ---------- doors, switches, signals ----------
    public static float[] CarDoor(bool shut, int k)
    {
        var r = Seed(shut ? "doorshut" : "dooropen", k); var d = New(shut ? 0.45f : 0.38f, SR); if (shut) { Burst(d, 0.001f, SR, ref r, 420f, 0.5f, 60f, 0.30f, 0.012f); Ring(d, 0.03f, SR, r.R(82f, 98f), 42f, 0.85f); Burst(d, 0.03f, SR, ref r, 330f, 0.6f, 40f, 1.0f); Clack(d, 0.032f, ref r, 980f, 0.5f, 110f); Clack(d, 0.047f, ref r, 1650f, 0.26f, 150f); Burst(d, 0.07f, SR, ref r, 900f, 0.8f, 26f, 0.07f, 0.01f); }
        else { Clack(d, 0.002f, ref r, 1350f, 0.7f, 130f); Clack(d, 0.05f, ref r, 820f, 0.6f, 90f); Slide(d, 0.08f, 0.24f, ref r, 620f, 0.14f); Ring(d, 0.052f, SR, 150f, 40f, 0.35f); } return Dsp.Shot(d, SR, 0.8f, 1.5f, 0.06f, 40f);
    }
    // the door of a flat or a shop: the latch, the wood against its frame
    public static float[] RoomDoor(int k) { var r = Seed("roomdoor", k); var d = New(0.55f, SR); Clack(d, 0.002f, ref r, r.R(1000f, 1250f), 0.45f, 140f); Slide(d, 0.03f, 0.20f, ref r, 420f, 0.10f); Ring(d, 0.26f, SR, r.R(128f, 150f), 44f, 0.8f); Ring(d, 0.26f, SR, r.R(300f, 360f), 60f, 0.4f); Burst(d, 0.26f, SR, ref r, 520f, 0.6f, 60f, 0.8f); Clack(d, 0.285f, ref r, 1500f, 0.35f, 170f); return Dsp.Shot(d, SR, 0.75f, 1.5f, 0.05f, 60f); }
    // a lift has come: one soft bell; a telephone: two notes that tremble, twice
    public static float[] LiftBell() { var d = New(1.3f, LOW); foreach (var (hz, a) in new[] { (1318f, 0.5f), (2637f, 0.14f), (3954f, 0.07f) }) Ring(d, 0.005f, LOW, hz, 3.6f + hz / 900f, a, 0f, false, 0.003f); return Dsp.Shot(d, LOW, 0.5f, 1.1f, 0.3f, 300f); }
    public static float[] Phone() { const int sr = LOW; var d = New(1.5f, sr); for (int i = 0; i < 20; i++) { float at = 0.01f + i * 0.045f + (i >= 10 ? 0.28f : 0f), hz = i % 2 == 0 ? 988f : 1319f; Ring(d, at, sr, hz, 26f, 0.4f, 0f, false, 0.003f); Ring(d, at, sr, hz * 2f, 34f, 0.14f, 0f, false, 0.002f); } return Dsp.Shot(d, sr, 0.5f, 1.2f, 0.15f, 300f); }
    public static float[] BusDoor(int k) { var r = Seed("busdoor", k); const int sr = MID; var d = New(1.35f, sr); var hp = Bq.HP(1400f, 0.6f, sr); for (int i = 0; i < d.Length; i++) { float t = i / (float)sr; d[i] = hp.Do(r.N()) * (0.34f * Env(t, 0.55f, 0.01f, 0.35f) + 0.16f * Smooth((t - 0.95f) / 0.02f) * MathF.Exp(-Math.Max(0f, t - 0.95f) * 11f)); } var m = New(1.35f, SR); Slide(m, 0.10f, 0.72f, ref r, 480f, 0.22f); for (int i = 0; i < d.Length; i++) d[i] += m[Math.Min(m.Length - 1, (int)(i * (SR / (float)sr)))]; Ring(d, 0.88f, sr, 105f, 24f, 0.6f); Burst(d, 0.88f, sr, ref r, 900f, 0.6f, 60f, 0.45f); return Dsp.Shot(d, sr, 0.75f, 1.5f, 0.12f, 60f); }
    // air let out of the brakes of a bus or a lorry
    public static float[] Hiss(int k) { var r = Seed("hiss", k); const int sr = MID; var d = New(0.8f, sr); var bp = Bq.BP(5200f, 0.5f, sr); for (int i = 0; i < d.Length; i++) { float t = i / (float)sr; d[i] = bp.Do(r.N()) * Smooth(t / 0.006f) * (MathF.Exp(-t * 7f) + 0.2f * MathF.Exp(-t * 2.5f)); } Burst(d, 0.001f, sr, ref r, 900f, 0.8f, 90f, 0.3f); return Dsp.Shot(d, sr, 0.6f, 1.2f, 0.25f, 200f); }
    public static float[] Tick(bool tock) { var r = Seed("tick", tock ? 1 : 0); var d = New(0.05f, SR); Clack(d, 0.001f, ref r, tock ? 1250f : 1650f, 0.8f, 260f); Ring(d, 0.001f, SR, tock ? 520f : 700f, 130f, 0.4f); return Dsp.Shot(d, SR, 0.6f, 1.1f, 0.01f, 150f); }
    public static float[] Starter() { var r = Seed("starter", 0); const int sr = MID; var d = New(1.25f, sr); float ph = 0f; for (int i = 0; i < d.Length; i++) { float t = i / (float)sr, crank = Env(t, 0.62f, 0.02f, 0.08f), rock = 0.62f + 0.38f * MathF.Sin(TAU * 9.5f * t); ph += TAU * (205f + 26f * rock) / sr; d[i] = (MathF.Sin(ph) * 0.35f + MathF.Sin(2f * ph) * 0.24f + MathF.Sin(5f * ph) * 0.10f + r.N() * 0.14f) * crank * rock; } var fire = Engine(3, 1500f, 4, 1f, Tones.Four, 0.65f, sr); for (int i = 0; i < fire.Length; i++) { float t = i / (float)sr; int p = (int)(0.56f * sr) + i; if (p < d.Length) d[p] += fire[i] * 1.6f * Env(t, 0.65f, 0.05f, 0.45f); } return Dsp.Shot(d, sr, 0.8f, 1.5f, 0.1f, 45f); }
    // an electric car wakes up: two soft notes
    public static float[] Awake() { var d = New(0.9f, LOW); foreach (var (at, f) in new[] { (0.02f, 523f), (0.20f, 784f) }) { Ring(d, at, LOW, f, 5.5f, 0.5f, 0f, false, 0.03f); Ring(d, at, LOW, f * 2f, 8f, 0.14f, 0f, false, 0.02f); } return Dsp.Shot(d, LOW, 0.5f, 1f, 0.2f, 100f); }
    public static float[] Beep() { var d = New(1f, LOW); int n = (int)(0.48f * LOW); for (int i = 0; i < n; i++) { float t = i / (float)LOW, e = Env(t, 0.48f, 0.004f, 0.008f); d[i] = (MathF.Sin(TAU * 1150f * t) + 0.3f * MathF.Sin(TAU * 3450f * t)) * e * 0.45f; } return d; }   // going backwards (a loop)
    // horns: two notes together, buzzing metal. car: 0 small, 1 saloon, 2 large, 3 sports, 4 bus, 5 lorry; tap: a short press
    public static float[] Horn(int car, bool tap)
    {
        (float a, float b) = car switch { 0 => (494f, 588f), 2 => (349f, 440f), 3 => (524f, 660f), 4 => (277f, 349f), 5 => (208f, 277f), _ => (415f, 523f) }; float len = tap ? 0.24f : 1.05f; const int sr = MID; var d = New(len, sr); var r = Seed("horn", car);
        foreach (float f in new[] { a, b }) for (int h = 1; h * f < 9000f && h < 20; h++) { float hz = h * f, g = 1f / MathF.Pow(h, 0.75f) * (1f + 1.7f * MathF.Exp(-MathF.Pow((hz - (car >= 4 ? 1500f : 2500f)) / 900f, 2f))), ph = r.R(0f, 0.6f), w = TAU * hz / sr; for (int i = 0; i < d.Length; i++) { float t = i / (float)sr, bend = -0.012f * hz / sr * TAU * MathF.Exp(-t * 60f) * 0.016f * sr; d[i] += MathF.Sin(w * i + ph + bend) * g; } }
        for (int i = 0; i < d.Length; i++) d[i] *= Env(i / (float)sr, len, 0.010f, car >= 4 ? 0.10f : 0.045f); return Dsp.Shot(d, sr, 0.72f, 1.8f, 0.01f, 120f);
    }
    // sirens, all loops. 0: hi-lo, two notes taking turns; 1: yelp, quick sweeps; 2: wail, slow sweeps; 3: the fire engine's deeper hi-lo
    public static float[] Siren(int kind)
    {
        const int sr = LOW; float len = kind == 0 ? 2.2f : kind == 1 ? 1.2f : kind == 2 ? 4.4f : 2.8f; var d = New(len, sr); int n = d.Length; double sum = 0; var f = new float[n]; for (int i = 0; i < n; i++)
        {
float u = i / (float)n, half = u * 2f % 1f, turn = Smooth(half * len * 0.5f / 0.02f); bool first = u < 0.5f;
            f[i] = kind == 1 ? 660f + 860f * MathF.Pow(0.5f - 0.5f * MathF.Cos(TAU * (u * 4f % 1f)), 0.8f) : kind == 2 ? 600f + 850f * (0.5f - 0.5f * MathF.Cos(TAU * MathF.Pow(u, 0.8f))) : (kind == 3 ? 470f : 620f) * (first ? Mix(1f, 1.33f, turn) : Mix(1.33f, 1f, turn)); sum += f[i] / sr;
        }
        float fit = (float)(Math.Round(sum) / sum); float ph = 0f; for (int i = 0; i < n; i++) { ph += f[i] * fit / sr; if (ph >= 1f) ph -= 1f; d[i] = MathF.Tanh(2.6f * MathF.Sin(TAU * ph)) + 0.25f * MathF.Sin(2f * TAU * ph); }   // (a whole number of waves in the loop)
        d = Run(Run(d, Bq.HP(420f, 0.7f, sr), true), Bq.LP(3400f, 0.8f, sr), true); return Loop(d, sr, 0.42f, 0f);
    }

    // ---------- engines ----------
    // What comes out of the exhaust: a push for every cylinder that fires, twice round the crankshaft for all of them. pipe, body, mouth: where the pipes ring; sharp: seconds of a push; lope: how unequal the cylinders are; knock: the hammering of a diesel; valve: the ticking on top
    public struct Tone { public float pipe, body, mouth, sharp, lope, noise, knock, valve, bright, whistle; }
    public static class Tones
    {
        public static readonly Tone Four = new Tone { pipe = 118f, body = 310f, mouth = 820f, sharp = 0.0011f, lope = 0.10f, noise = 0.30f, valve = 0.10f, bright = 2600f };
        public static readonly Tone Six = new Tone { pipe = 96f, body = 260f, mouth = 690f, sharp = 0.0010f, lope = 0.16f, noise = 0.36f, valve = 0.14f, bright = 3400f };      // the flat six: rough, hollow, metallic
        public static readonly Tone Diesel = new Tone { pipe = 88f, body = 240f, mouth = 620f, sharp = 0.0010f, lope = 0.14f, noise = 0.26f, knock = 0.55f, valve = 0.08f, bright = 2000f, whistle = 0.02f };
        public static readonly Tone Bus = new Tone { pipe = 62f, body = 175f, mouth = 430f, sharp = 0.0017f, lope = 0.08f, noise = 0.34f, knock = 0.42f, valve = 0.05f, bright = 1500f, whistle = 0.035f };
        public static readonly Tone Tank = new Tone { pipe = 48f, body = 140f, mouth = 360f, sharp = 0.0021f, lope = 0.10f, noise = 0.55f, knock = 0.30f, valve = 0.05f, bright = 1300f, whistle = 0.06f };
    }
    // a loop of about secs at a steady speed; load: 0 rolling with the foot off, 1 full throttle
    public static float[] Engine(int k, float rpm, int cylinders, float load, Tone t, float secs, int sr = MID)
    {
        var r = Seed("engine", k * 977 + (int)rpm + (int)(load * 10f) * 31 + cylinders); int cycles = Math.Max(5, (int)MathF.Round(rpm / 120f * secs)); int n = (int)MathF.Round(cycles * 120f / rpm * sr); var push = new float[n]; var hiss = new float[n]; var hit = new float[n]; float per = n / (float)cycles / cylinders;
        var size = new float[cylinders]; var late = new float[cylinders]; for (int c = 0; c < cylinders; c++) { size[c] = 1f + t.lope * r.N() * 1.6f; late[c] = t.lope * 0.09f * r.N(); }
        float w = Mix(t.sharp * 2.1f, t.sharp, load) * sr, power = Mix(0.42f, 1f, load);
        for (int c = 0; c < cycles; c++) for (int q = 0; q < cylinders; q++)
        {
            float at = (c * cylinders + q + late[q] + 0.012f * r.N()) * per, a = size[q] * (1f + 0.10f * r.N()) * (load < 0.3f && r.U() < 0.10f ? 0.55f : 1f); int i0 = (int)MathF.Floor(at), m = (int)Math.Min(per * 2.2f, w * 9f); for (int i = 0; i < m; i++) { float x = (i + 1f - (at - i0)) / w, e = x * MathF.Exp(1f - x) * a; int p = (i0 + i + n) % n; push[p] += e; hiss[p] += e * r.N() * (0.6f + load); }
            if (t.knock > 0f) { float ka = t.knock * a * (0.75f + 0.25f * load) * r.R(0.7f, 1.2f), at2 = at / sr; Ring(hit, at2, sr, r.R(1350f, 1700f), 330f, ka * 0.5f, 0f, true); Ring(hit, at2, sr, r.R(2500f, 3300f), 520f, ka * 0.35f, 1f, true); }
            if (t.valve > 0f) { Ring(hit, (at + per * 0.45f) / sr, sr, r.R(3300f, 4600f), 700f, t.valve * r.R(0.5f, 1f) * 0.8f, 0f, true); }
        }
        float mean = 0f; foreach (var x in push) mean += x; mean /= n; for (int i = 0; i < n; i++) push[i] = (push[i] - mean) * power + hiss[i] * t.noise * power;
        // the pipes: three resonances over the direct sound, which loses its top when the throttle is shut
        var d = Run(push, Bq.LP(Mix(t.bright * 0.45f, t.bright, load), 0.6f, sr), true); for (int i = 0; i < n; i++) d[i] *= 0.55f; Add(d, Run(push, Bq.BP(t.pipe, 1.6f, sr), true), 0.55f); Add(d, Run(push, Bq.BP(t.body, 1.8f, sr), true), 1.7f); Add(d, Run(push, Bq.BP(t.mouth, 1.9f, sr), true), Mix(1.2f, 2.9f, load)); d = Run(d, Bq.HP(Math.Min(150f, rpm / 120f * cylinders * 0.9f), 0.55f, sr), true);   // (small loudspeakers play nothing below 150 Hz: an engine has to be heard in what lies above) Add(d, hit, 0.55f);
        float fire = rpm / 120f * cylinders; for (int h = 1; h <= 3; h++) { float hz = MathF.Round(fire * h * n / sr) * sr / n; for (int i = 0; i < n; i++) d[i] += MathF.Sin(TAU * hz * i / sr + h) * 0.10f * power / h; }   // the intake hums along
        if (t.whistle > 0f && load > 0.4f) { float hz = MathF.Round((5200f + rpm * 0.4f) * n / sr) * sr / n; for (int i = 0; i < n; i++) d[i] += MathF.Sin(TAU * hz * i / sr) * t.whistle; }
        d = Loop(d, sr, 0.25f, 32f); for (int i = 0; i < n; i++) d[i] = MathF.Tanh(d[i] * 1.5f) * 0.72f; return Loop(d, sr, 0.22f, 0f);
    }
    // an electric motor and its one gear: high thin notes that follow the wheels
    public static float[] Motor(int k)
    {
        const int sr = MID; int n = sr; var d = new float[n]; var r = Seed("motor", k); (int hz, float a)[] notes = k == 0 ? new[] { (310, 0.30f), (620, 0.26f), (934, 0.10f), (1240, 0.12f), (1868, 0.05f), (2480, 0.035f) } : new[] { (700, 0.24f), (1050, 0.10f), (1400, 0.20f), (2100, 0.09f), (2800, 0.06f), (4200, 0.02f) }; foreach (var (hz, a) in notes) { float p = r.R(0f, TAU); int wob = r.I(4) + 3; for (int i = 0; i < n; i++) d[i] += MathF.Sin(TAU * hz * i / sr + p + 0.25f * MathF.Sin(TAU * wob * i / n)) * a; }
        Add(d, Run(White(ref r, n), Bq.BP(k == 0 ? 500f : 1100f, 0.7f, sr), true), 0.10f); return Loop(d, sr, 0.16f);
    }
    // tyres on the road: a hollow rush around 800 Hz, a rumble under it; wet: water thrown up
    public static float[] Tyres(bool wet) { var r = Seed("tyres", wet ? 1 : 0); const int sr = MID; int n = (int)(2.6f * sr); var x = White(ref r, n); var d = Run(x, Bq.BP(wet ? 3600f : 820f, wet ? 0.45f : 0.75f, sr), true); if (!wet) { Add(d, Run(x, Bq.LP(190f, 0.8f, sr), true), 1.5f); Add(d, Run(x, Bq.HP(1900f, 0.6f, sr), true), 0.045f); } var s = Swell(ref r, n, 9, 0.8f, 1.1f); for (int i = 0; i < n; i++) d[i] *= s[i]; return Loop(d, sr, 0.2f); }
    // rubber sliding: a rough scream with three voices that wander
    public static float[] Skid(int k)
    {
        const int sr = MID; int n = (int)(1.9f * sr); var r = Seed("skid", k); var d = new float[n]; float[] f = { 690f, 1010f, 1480f, 2240f }; for (int v = 0; v < 4; v++) { var a = Swell(ref r, n, 14, -1f, 1f); var g = Swell(ref r, n, 18, 0.35f, 1f); double sum = 0; for (int i = 0; i < n; i++) sum += f[v] * (1f + 0.045f * a[i]) / sr; float fit = (float)(Math.Round(sum) / sum), ph = 0f; for (int i = 0; i < n; i++) { ph += f[v] * (1f + 0.045f * a[i]) * fit / sr; if (ph > 1f) ph -= 1f; d[i] += (MathF.Sin(TAU * ph) + 0.4f * MathF.Sin(2f * TAU * ph)) * g[i] / (1f + v * 0.5f); } }
        var x = White(ref r, n); Add(d, Run(x, Bq.BP(1150f, 0.7f, sr), true), 2.4f); for (int i = 0; i < n; i++) d[i] = MathF.Tanh(d[i] * 0.8f); return Loop(Run(d, Bq.LP(3400f, 0.6f, sr), true), sr, 0.24f, 200f);
    }
    // tracks of steel and rubber: links clacking over the wheels, a squeal here and there
    public static float[] Tracks() { const int sr = MID; int n = (int)(2.4f * sr); var r = Seed("tracks", 0); var d = Run(White(ref r, n), Bq.LP(260f, 0.7f, sr), true); for (int i = 0; i < n; i++) d[i] *= 1.4f; const int links = 34; for (int i = 0; i < links; i++) { float at = (i + 0.12f * r.N()) * 2.4f / links, a = r.R(0.25f, 0.5f); Ring(d, at, sr, r.R(380f, 560f), 55f, a, 0f, true); Ring(d, at, sr, r.R(1100f, 1900f), 90f, a * 0.5f, 1f, true); Burst(d, at, sr, ref r, 1600f, 0.8f, 120f, a * 0.5f, 0.001f, true); } for (int i = 0; i < 4; i++) { float f = r.R(1500f, 2300f); Glide(d, r.R(0f, 2.3f), r.R(0.2f, 0.45f), sr, f, f * r.R(0.93f, 1.08f), 0.05f, 0.4f, 0.2f, 1f, 0.01f, 23f, 0.08f, 0.12f, true); } return Loop(d, sr, 0.22f); }
    // a helicopter: every blade slaps the air (26 a second), the tail rotor drones, the turbine whines above it all
    public static float[] Rotor(int k)
    {
        const int sr = MID; int n = 2 * sr; var r = Seed("rotor", k); var d = new float[n]; var wash = Run(White(ref r, n), Bq.BP(420f, 0.5f, sr), true); const int blades = 52; for (int i = 0; i < n; i++) { float u = i * (float)blades / n % 1f; d[i] = wash[i] * (0.35f + 1.2f * MathF.Exp(-u * 5f)); }
        for (int b = 0; b < blades; b++) { float at = (b + 0.015f * r.N()) / blades * 2f, a = 1f + 0.14f * (b % 4 == 0 ? 1f : 0f) + 0.08f * r.N(); int n0 = (int)(at * sr); for (int i = 0; i < 0.030f * sr; i++) { float t = i / (float)sr; d[(n0 + i + n) % n] += a * 0.95f * (1f - t / 0.0042f) * MathF.Exp(-t / 0.0042f * 1.05f); } }
        foreach (var (hz, a) in new[] { (108, 0.10f), (216, 0.06f), (1180, 0.035f), (2360, 0.018f), (3710, 0.016f) }) for (int i = 0; i < n; i++) d[i] += MathF.Sin(TAU * hz * i / sr) * a; for (int i = 0; i < n; i++) d[i] = MathF.Tanh(d[i] * 1.3f); return Loop(d, sr, 0.27f, 30f);
    }
    public static float[] Wind() { const int sr = DEEP; int n = 7 * sr; var r = Seed("wind", 0); var x = White(ref r, n); var a = Run(x, Bq.LP(330f, 0.6f, sr), true); var b = Run(x, Bq.BP(900f, 1.2f, sr), true); var s = Swell(ref r, n, 9, 0.35f, 1f); var q = Swell(ref r, n, 7, 0f, 1f); for (int i = 0; i < n; i++) a[i] = a[i] * s[i] + b[i] * 0.5f * s[i] * q[i]; return Wide(Loop(a, sr, 0.2f)); }

    // ---------- the city around ----------
    // the hum of a city: thousands of engines and tyres too far away to tell apart
    public static float[] City() { const int sr = DEEP; int n = 9 * sr; var r = Seed("city", 0); var x = White(ref r, n); var d = Run(x, Bq.LP(170f, 0.6f, sr), true); Add(d, Run(x, Bq.BP(430f, 0.6f, sr), true), 0.22f); Add(d, Run(x, Bq.BP(1000f, 0.8f, sr), true), 0.05f); var s = Swell(ref r, n, 7, 0.7f, 1.1f); for (int i = 0; i < n; i++) d[i] *= s[i]; return Wide(Loop(d, sr, 0.2f, 35f)); }
    // cicadas: each a buzz of some 150 clicks a second on its own note between 4 and 7 kHz, swelling and sinking together
    public static float[] Cicadas()
    {
        const int sr = MID; int n = 6 * sr; var r = Seed("cicadas", 0); var d = new float[n]; for (int v = 0; v < 9; v++)
        {
            int f = (int)(r.R(4100f, 6700f) * 6f), p = (int)(r.R(95f, 190f) * 6f); float a = r.R(0.3f, 1f); var s = Swell(ref r, n, 5, 0.1f, 1f); float p1 = r.R(0f, TAU); double w = TAU * (double)f / n, wp = TAU * (double)p / n; double pc = 0, pp = p1; for (int i = 0; i < n; i++) { pc += w; pp += wp; if (pc > TAU) pc -= TAU; if (pp > TAU) pp -= TAU; float g = 0.5f + 0.5f * MathF.Sin((float)pp); d[i] += MathF.Sin((float)pc + 0.7f * g) * g * g * s[i] * a; }
        }
        Add(d, Run(White(ref r, n), Bq.BP(5400f, 1.2f, sr), true), 0.6f); return Wide(Loop(d, sr, 0.11f, 1500f));
    }
    // crickets at night: short trills of three to five pulses, each insect in its own time
    public static float[] Crickets()
    {
        const int sr = MID; const float len = 6f; int n = (int)(len * sr); var r = Seed("crickets", 0); var d = new float[n]; for (int v = 0; v < 9; v++) { float f = r.R(3300f, 5100f), a = r.R(0.15f, 1f), at = r.R(0f, len); int calls = 6 + r.I(8), pulses = 3 + r.I(3); float gap = r.R(0.026f, 0.036f); for (int c = 0; c < calls; c++) for (int q = 0; q < pulses; q++) Glide(d, at + c * len / calls + q * gap + 0.004f * r.N(), gap * 0.72f, sr, f * 1.015f, f * 0.985f, a * (0.6f + 0.4f * q / pulses), 0.05f, 0f, 1f, 0f, 30f, 0.006f, 0.009f, true); }
        { float f = 6100f; var s = Swell(ref r, n, 4, 0.5f, 1f); int per = (int)(52f * len); for (int i = 0; i < n; i++) { float g = 0.5f + 0.5f * MathF.Sin(TAU * per * (i / (float)n)); d[i] += MathF.Sin(TAU * f * i / sr) * g * g * 0.10f * s[i]; } } return Wide(Loop(d, sr, 0.07f, 1500f));
    }
    // birds. kind: 0-2 myna (chatter and whistles), 3-4 oriole (fluting), 5-6 sunbird (thin quick chirps), 7-8 crow
    public static float[] Bird(int kind)
    {
        var r = Seed("bird", kind); const int sr = MID; float[] d;
        if (kind < 3) { d = New(1.5f, sr); float at = 0.02f; while (at < 1.25f) { float u = r.U(), l = r.R(0.05f, 0.14f); if (u < 0.4f) { float f = r.R(2100f, 3400f); Glide(d, at, l, sr, f, f * r.R(0.7f, 1.35f), 0.7f, 0.25f, 0.1f); } else if (u < 0.75f) { float f = r.R(1700f, 2500f); int m = 2 + r.I(3); for (int q = 0; q < m; q++) { Glide(d, at, 0.045f, sr, f * 1.3f, f, 0.6f, 0.45f, 0.25f, 1f, 0.05f, 110f); at += 0.062f; } } else Glide(d, at, l * 1.6f, sr, r.R(1500f, 1900f), r.R(2600f, 3300f), 0.6f, 0.1f, 0f, 1.6f); at += l + r.R(0.03f, 0.16f); } }
        else if (kind < 5) { d = New(1.2f, sr); float b = r.R(1250f, 1500f), at = 0.02f; float[] step = kind == 3 ? new[] { 1f, 1.32f, 0.94f, 1.18f } : new[] { 1.25f, 0.95f, 1.45f }; for (int i = 0; i < step.Length; i++) { float l = r.R(0.15f, 0.30f); Glide(d, at, l, sr, b * step[i] * 0.94f, b * step[i], 0.7f, 0.12f, 0.03f, 0.5f, 0.006f, 24f, 0.03f, 0.07f); at += l * 0.93f; } }
        else if (kind < 7) { d = New(1.1f, sr); float at = 0.01f; int m = 6 + r.I(5); for (int i = 0; i < m; i++) { float f = r.R(4600f, 6400f); Glide(d, at, r.R(0.03f, 0.055f), sr, f, f * r.R(0.72f, 0.9f), 0.55f, 0.05f, 0f, 1f, 0f, 30f, 0.005f, 0.015f); at += r.R(0.07f, 0.12f); } }
        else { d = New(0.95f, sr); for (int c = 0; c < 2; c++) { int n0 = (int)(c * 0.45f * sr), m = (int)(0.34f * sr); float ph = 0f; for (int i = 0; i < m && n0 + i < d.Length; i++) { float t = i / (float)m; ph += (540f + 70f * MathF.Sin(3.14f * t) + 34f * r.N()) / sr; float saw = 2f * (ph % 1f) - 1f; d[n0 + i] += (saw * 0.6f + r.N() * 0.3f) * Env(t, 1f, 0.12f, 0.35f) * (0.7f + 0.3f * MathF.Sin(TAU * 62f * i / sr)); } } var hi = Run(d, Bq.BP(1450f, 1.1f, sr)); Add(hi, Run(d, Bq.BP(2700f, 1.4f, sr)), 0.6f); d = hi; }
        return Dsp.Shot(d, sr, 0.6f, 1f, 0.05f, kind >= 7 ? 400f : 900f);
    }
    // the koel, who wakes the whole block before six: "ko-EL", again and again, every time a little higher (the caller raises the pitch)
    public static float[] Koel() { const int sr = LOW; var d = New(0.85f, sr); Glide(d, 0.02f, 0.17f, sr, 760f, 880f, 0.45f, 0.25f, 0.08f, 1f, 0f, 30f, 0.03f, 0.05f); Glide(d, 0.20f, 0.52f, sr, 900f, 1420f, 0.9f, 0.32f, 0.12f, 0.45f, 0.004f, 14f, 0.04f, 0.16f); return Dsp.Shot(d, sr, 0.7f, 1.1f, 0.06f, 300f); }
    // a bullfrog in a wet drain at night
    public static float[] Frog(int k) { const int sr = LOW; var r = Seed("frog", k); var d = New(0.6f, sr); float f = r.R(210f, 270f), ph = 0f; int n = (int)(0.45f * sr); for (int i = 0; i < n; i++) { float t = i / (float)n; ph += f * (1f + 0.10f * t) / sr; float am = 0.55f + 0.45f * MathF.Sin(TAU * 46f * i / sr); d[i] = MathF.Tanh(3f * MathF.Sin(TAU * ph)) * am * Env(t, 1f, 0.12f, 0.3f); } d = Run(Run(d, Bq.BP(520f, 1.2f, sr)), Bq.LP(1400f, 0.7f, sr)); return Dsp.Shot(d, sr, 0.65f, 1.3f, 0.05f, 120f); }
    // rain: on the road a hiss of a million drops with single ones near by; over the head on a roof: a dull drumming
    public static float[] Rain(bool roof)
    {
        int sr = roof ? LOW : SR; float len = roof ? 5f : 4.5f; int n = (int)(len * sr); var r = Seed("rain", roof ? 1 : 0); var x = White(ref r, n); var d = Run(Run(x, Bq.HP(roof ? 180f : 750f, 0.6f, sr), true), Bq.LP(roof ? 1500f : 8800f, 0.5f, sr), true); for (int i = 0; i < n; i++) d[i] *= roof ? 0.7f : 0.42f; int drops = roof ? 900 : 1500; for (int i = 0; i < drops; i++) { float at = r.R(0f, len), a = 0.5f * MathF.Pow(r.U(), 3f); if (roof) { Ring(d, at, sr, r.R(260f, 1500f), r.R(70f, 190f), a * 1.3f, 0f, true); } else { float f = r.R(1500f, 6200f); Ring(d, at, sr, f, r.R(260f, 700f), a, 0f, true); } }
        var s = Swell(ref r, n, 5, 0.88f, 1.05f); for (int i = 0; i < n; i++) d[i] *= s[i]; return Wide(Loop(d, sr, 0.17f, 90f));
    }
    // the sea against a quay wall: slow swells, water slapping stone
    public static float[] Sea() { const int sr = LOW; const float len = 12f; int n = (int)(len * sr); var r = Seed("sea", 0); var x = White(ref r, n); var lo = Run(x, Bq.LP(420f, 0.6f, sr), true); var hi = Run(x, Bq.BP(2300f, 0.5f, sr), true); var s = Swell(ref r, n, 4, 0.15f, 1f); var q = Swell(ref r, n, 7, 0f, 1f); var d = new float[n]; for (int i = 0; i < n; i++) d[i] = lo[i] * (0.4f + 0.8f * s[i]) + hi[i] * 0.55f * s[i] * s[i] * (0.4f + 0.6f * q[i]); for (int i = 0; i < 26; i++) { float at = r.R(0f, len), a = r.R(0.05f, 0.3f); Burst(d, at, sr, ref r, r.R(350f, 1100f), 1.1f, r.R(7f, 20f), a, r.R(0.02f, 0.07f), true); float f = r.R(260f, 700f); Glide(d, at + 0.05f, 0.05f, sr, f, f * 1.6f, a * 0.4f, 0f, 0f, 1f, 0f, 30f, 0.01f, 0.03f, true); } return Wide(Loop(d, sr, 0.15f, 45f), 0.3f); }
    // cooling machines on the wall: the mains hum (50 Hz and its overtones), a fan
    public static float[] AirCon() { const int sr = DEEP; int n = 4 * sr; var r = Seed("aircon", 0); var d = Run(White(ref r, n), Bq.LP(520f, 0.6f, sr), true); for (int i = 0; i < n; i++) d[i] *= 0.6f * (1f + 0.12f * MathF.Sin(TAU * 23f * i / sr)); foreach (var (hz, a) in new[] { (100, 0.16f), (150, 0.05f), (200, 0.10f), (300, 0.06f), (400, 0.03f) }) for (int i = 0; i < n; i++) d[i] += MathF.Sin(TAU * hz * i / sr) * a; return Loop(d, sr, 0.14f, 45f); }
    // cups, plates, spoons
    public static float[] Clink(int k) { var r = Seed("clink", k); var d = New(0.5f, SR); int m = 1 + r.I(3); float at = 0.001f; for (int i = 0; i < m; i++) { float f = r.R(1900f, 3300f), a = r.R(0.4f, 0.9f); Ring(d, at, SR, f, r.R(14f, 34f), a * 0.5f); Ring(d, at, SR, f * 2.31f, 30f, a * 0.36f, 1f); Ring(d, at, SR, f * 3.9f, 55f, a * 0.2f); Burst(d, at, SR, ref r, 5000f, 1f, 400f, a * 0.25f, 0.0002f); at += r.R(0.05f, 0.16f); } return Dsp.Shot(d, SR, 0.55f, 1f, 0.1f, 500f); }
    // a wok over a big flame: a hiss that flares up, the ladle against the iron
    public static float[] Wok(int k) { var r = Seed("wok", k); const int sr = MID; var d = New(2.4f, sr); var bp = Bq.BP(4200f, 0.4f, sr); for (int i = 0; i < d.Length; i++) { float t = i / (float)sr; d[i] = bp.Do(r.N()) * 0.5f * Env(t, 2.4f, 0.12f, 1.4f) * (0.75f + 0.25f * r.U()); } for (int i = 0; i < 90; i++) Burst(d, r.R(0f, 1.7f), sr, ref r, r.R(2500f, 7000f), 2f, 600f, r.R(0.05f, 0.25f), 0.0004f); for (int i = 0; i < 3 + r.I(3); i++) { float at = r.R(0.2f, 1.8f), f = r.R(600f, 900f); Ring(d, at, sr, f, 24f, 0.3f); Ring(d, at, sr, f * 2.7f, 38f, 0.2f, 1f); Ring(d, at, sr, f * 5.1f, 60f, 0.12f); } return Dsp.Shot(d, sr, 0.5f, 1.2f, 0.5f, 200f); }
    // what comes out of the ceiling of a shopping mall: four slow chords and a few bells
    public static float[] Pad()
    {
        const int sr = LOW; const float len = 19.2f; int n = (int)(len * sr); float[] Ear(int ear)
        {
            var d = new float[n]; int[][] chords = { new[] { 48, 55, 59, 64, 67 }, new[] { 45, 52, 55, 60, 67 }, new[] { 41, 48, 52, 57, 64 }, new[] { 43, 50, 57, 59, 65 } }; float Hz(float m) => 440f * MathF.Pow(2f, (m - 69f) / 12f); void Note(float at, float hold, float hz, float a, float up, float down) { hz = MathF.Round(hz * len) / len; int m = (int)((hold + down) * sr); float w = TAU * hz / sr; for (int i = 0; i < m; i++) { float t = i / (float)sr, e = Env(t, hold + down, up, down) * a; int p = ((int)(at * sr) + i) % n; float x = w * i; d[p] += (MathF.Sin(x) + 0.28f * MathF.Sin(2f * x) + 0.09f * MathF.Sin(3f * x)) * e; } }
            for (int c = 0; c < 4; c++) for (int q = 0; q < 5; q++) { float hz = Hz(chords[c][q]); Note(c * 4.8f, 4.2f, hz * (ear == 0 ? 0.9985f : 1.0015f), 0.13f, 1.3f, 1.9f); }
            int[] bells = { 76, 79, 83, 84, 72, 79, 76, 74, 81, 79, 72, 76 }; for (int b = 0; b < bells.Length; b++) { float at = b * 1.6f + (b % 3 == 1 ? 0.4f : 0f), hz = Hz(bells[b]), pan = 0.6f + 0.4f * MathF.Sin(b * 1.7f + ear * 3.14f); for (int e = 0; e < 3; e++) { Ring(d, (at + e * 0.4f) % len, sr, hz, 2.6f, 0.11f * pan * MathF.Pow(0.45f, e), 0f, true, 0.006f); Ring(d, (at + e * 0.4f) % len, sr, hz * 4f, 9f, 0.022f * pan * MathF.Pow(0.4f, e), 0f, true, 0.003f); } }
            return Run(d, Bq.LP(2600f, 0.6f, sr), true);
        }
        var l = Ear(0); var rr = Ear(1); float g = 0.12f / Rms(l); for (int i = 0; i < n; i++) { l[i] = MathF.Tanh(l[i] * g); rr[i] = MathF.Tanh(rr[i] * g); } return Pair(l, rr);
    }
    // the railway station: three bells before an announcement; the doors: quick beeps
    public static float[] Chime() { const int sr = LOW; var d = New(2.8f, sr); foreach (var (at, f) in new[] { (0.01f, 659f), (0.42f, 523f), (0.84f, 784f) }) for (int e = 0; e < 3; e++) { float g = MathF.Pow(0.35f, e), t = at + e * 0.13f; Ring(d, t, sr, f, 3.2f, 0.5f * g, 0f, false, 0.004f); Ring(d, t, sr, f * 2f, 5f, 0.16f * g, 0f, false, 0.003f); Ring(d, t, sr, f * 3.98f, 12f, 0.08f * g); } return Dsp.Shot(d, sr, 0.6f, 1.1f, 0.6f, 150f); }
    public static float[] DoorBeeps() { const int sr = LOW; var d = New(1.9f, sr); for (int b = 0; b < 8; b++) Glide(d, 0.01f + b * 0.23f, 0.12f, sr, 2050f, 2050f, 0.5f, 0.12f, 0.1f, 1f, 0f, 30f, 0.004f, 0.008f); return Dsp.Shot(d, sr, 0.45f, 1f, 0.02f, 300f); }
    // a ship in the roads, far out
    public static float[] ShipHorn() { const int sr = DEEP; var d = New(6f, sr); foreach (float f in new[] { 92f, 117f }) for (int h = 1; h < 9; h++) for (int i = 0; i < 3.4f * sr; i++) { float t = i / (float)sr; d[i] += MathF.Sin(TAU * f * h * t) / MathF.Pow(h, 0.9f) * Env(t, 3.4f, 0.35f, 0.5f); } var dry = Run(d, Bq.LP(650f, 0.6f, sr)); d = (float[])dry.Clone(); for (int e = 1; e < 6; e++) Add(d, Run(dry, Bq.LP(520f / e, 0.6f, sr)), 0.42f * MathF.Pow(0.7f, e), (int)(e * 0.42f * sr)); return Dsp.Shot(d, sr, 0.6f, 1.3f, 1.2f, 50f); }
}
