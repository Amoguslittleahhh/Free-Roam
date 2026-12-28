using UnityEngine;

// People's voices: a mood, a sex, and a pitch of their own that stays the same as long as they live. No words are heard, only the tune of them; the words stand on the screen.
public static class Voices
{
    public enum Mood { Talk, Ask, Hm, Surprise, Gasp, Scared, Angry, Pain, Laugh }
    static float screamAt = -9f, painAt = -9f; static Human talking; static float talkTill;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { screamAt = painAt = -9f; talking = null; talkTill = 0f; }
    static float Pitch(Human h) { int k = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(h); float u = ((k * 48271) >> 8 & 1023) / 1023f; return Mathf.Lerp(0.88f, 1.13f, u) * (h.Role == Human.Folk.Elderly ? 0.93f : h.Role == Human.Folk.Student ? 1.07f : 1f) * Random.Range(0.98f, 1.02f); }

    public static void Say(Human h, Mood m, float vol = 0.5f)
    {
        if (!h || !h.head) return; float now = Time.time; int g = h.Female ? 1 : 0;
        if (m == Mood.Scared) { if (now - screamAt < 0.35f && now >= screamAt) return; screamAt = now; vol *= 0.62f; }   // (a crowd that runs is not one shriek of fifty)
        if (m == Mood.Pain) { if (now - painAt < 0.12f && now >= painAt) return; painAt = now; }
        var s = m switch { Mood.Hm => Sounds.hm, Mood.Surprise => Sounds.surprise, Mood.Gasp => Sounds.gasp, Mood.Scared => Sounds.scream, Mood.Angry => Sounds.angry, Mood.Pain => Sounds.pain, Mood.Laugh => Sounds.laugh, _ => Sounds.talk }; bool loud = m == Mood.Scared || m == Mood.Angry;
        int take = m == Mood.Talk ? Random.Range(0, 3) * 2 : m == Mood.Ask ? Random.Range(0, 3) * 2 + 1 : -1; Synth.Play(s[g], h.HeadPos, vol, Pitch(h), loud ? 5f : 2.6f, loud ? 120f : 50f, h.transform, take);
    }
    // somebody says this line: as long as the line is, in the mood it is written in
    public static void Line(Human h, string line, float vol = 0.42f)
    {
        if (!h || !h.head || string.IsNullOrEmpty(line)) return; if (talking == h && Time.time < talkTill - 0.25f) return; int n = line.Length; bool shout = line[n - 1] == '!', asks = line[n - 1] == '?'; int g = h.Female ? 1 : 0; float pitch = Pitch(h), lead = 0f; Vector3 at = h.HeadPos;
        if (shout && h.IsCop) { Say(h, Mood.Angry, vol * 1.5f); lead = 0.45f; }
        else if (line.StartsWith("Hm") || line.StartsWith("...")) { Say(h, Mood.Hm, vol); lead = 0.45f; }
        else if (line.StartsWith("Wah") || line.StartsWith("Aiyo") || line.StartsWith("Oh,") || line.StartsWith("Eh") || line.StartsWith("Oi")) { Say(h, shout ? Mood.Angry : Mood.Surprise, vol); lead = 0.42f; }
        float len = 0f; for (int part = 0; part < 2; part++) { int left = n - (part == 0 ? 0 : 46); if (left <= 0 || lead > 0f && n < 14) break; int size = left < 14 ? 0 : left < 34 ? 1 : 2; bool last = left <= 46 || part == 1; Synth.Play(Sounds.talk[g], at, vol, pitch, 2.6f, 50f, h.transform, size * 2 + (last && asks ? 1 : 0), lead + len); len += size == 0 ? 0.5f : size == 1 ? 0.85f : 1.4f; }
        talking = h; talkTill = Time.time + lead + len;
    }
}
