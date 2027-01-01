using System.Collections.Generic;
using UnityEngine;

// The timetable of the Loop Line. A lap is worked out once from what a train can do (1 m/s2 both ways, 70 km/h, 22 km/h through the corners, 24 s at every platform); after that where a train is depends on the clock alone, so nothing can bunch up, drift or be late.
// The other direction runs the same lap backwards in time. Two trains therefore meet at the same places every time, and with four trains each way those places are the stations: a car of 23 m swings out so far in a corner of 20 m radius that two of them could not pass there.
public static partial class Metro
{
    public const float ACC = 1f, VMAX = 19.4f, VCURVE = 9f, DWELL = 24f; public const int EACH = 4;   // trains in each direction
    const float MEET = -12f;   // seconds between the two directions: both stand at the platforms when they meet
    struct Leg { public float t, s, v, a, dur; public int stop; }   // from t on: at s with speed v and acceleration a; stop: which station (0 or 1 on this side, 2: the first of the next), -1 on the way
    static readonly List<Leg> legs = new List<Leg>(); static float quarter; static readonly float[] arrive = new float[8], leave = new float[8];
    public static float Lap => quarter * 4f;

    static void Schedule()
    {
        legs.Clear(); float t = 0f, half = PITCH * (CARS - 1) * 0.5f + CARL, s0 = straight * 0.5f, s1 = Stations.Count > 1 ? Stations[1].s : s0;
        void Add(float s, float v, float a, float dur, int stop) { if (dur <= 0.0005f) return; legs.Add(new Leg { t = t, s = s, v = v, a = a, dur = dur, stop = stop }); t += dur; }
        // as fast as allowed from a to b, beginning and ending with these speeds
        void Run(float a, float b, float va, float vb) { float d = b - a, top = Mathf.Sqrt((2f * ACC * d + va * va + vb * vb) * 0.5f), rest = 0f; if (top > VMAX) { top = VMAX; rest = d - (2f * top * top - va * va - vb * vb) / (2f * ACC); } float up = (top * top - va * va) / (2f * ACC); Add(a, va, ACC, (top - va) / ACC, -1); Add(a + up, top, 0f, rest / top, -1); Add(a + up + rest, top, -ACC, (top - vb) / ACC, -1); }
        Add(s0, 0f, 0f, DWELL * 0.5f, 0); Run(s0, s1, 0f, 0f); Add(s1, 0f, 0f, DWELL, 1);
        float c0 = CornerFrom(0) - half, c1 = CornerTo(0) + half, end = side + s0; Run(s1, c0, 0f, VCURVE); Add(c0, VCURVE, 0f, (c1 - c0) / VCURVE, -1); Run(c1, end, VCURVE, 0f); Add(end, 0f, 0f, DWELL * 0.5f, 2); quarter = t;
        for (int k = 0; k < 4; k++) { arrive[k * 2] = k * quarter - DWELL * 0.5f; leave[k * 2] = k * quarter + DWELL * 0.5f; foreach (var l in legs) if (l.stop == 1) { arrive[k * 2 + 1] = k * quarter + l.t; leave[k * 2 + 1] = k * quarter + l.t + l.dur; } }
    }
    // where a train is at 'time' of its lap: metres along the line, speed (negative against s), the station it stands at (-1: on its way), how long it has stood there and how long it still will
    public static void Where(int dir, float time, out float s, out float v, out int stop, out float since, out float left)
    {
        float r = Mathf.Repeat(dir > 0 ? time : MEET - time, Lap); int k = Mathf.Min(3, (int)(r / quarter)); r -= k * quarter; int i = 0; while (i < legs.Count - 1 && r >= legs[i + 1].t) i++; var l = legs[i]; float x = Mathf.Clamp(r - l.t, 0f, l.dur);
        s = k * side + l.s + l.v * x + 0.5f * l.a * x * x; v = (l.v + l.a * x) * dir; stop = l.stop < 0 ? -1 : (k * 2 + l.stop) % 8; since = left = 0f; if (stop < 0) return; since = x + (l.stop == 0 ? DWELL * 0.5f : 0f); left = DWELL - since; if (dir < 0) (since, left) = (left, since);
    }
    // seconds until the next train of this direction opens its doors at a station (0: one stands there); 'after': the one after that
    public static float Eta(int station, int dir, out float after)
    {
        float best = 1e9f, two = 1e9f; for (int i = 0; i < EACH; i++)
        {
            float time = clock + i * Lap / EACH, r = Mathf.Repeat(dir > 0 ? time : MEET - time, Lap), w; bool here = Mathf.Repeat(r - arrive[station], Lap) < DWELL; w = here ? 0f : dir > 0 ? Mathf.Repeat(arrive[station] - r, Lap) : Mathf.Repeat(r - leave[station], Lap); if (w < best) { two = best; best = w; } else if (w < two) two = w;
        }
        after = two; return best;
    }

    // the first train that opens its doors here at least 'after' seconds from now
    public static float Eta(int station, int dir, float after) { float a = Eta(station, dir, out _), every = Lap / EACH; while (a < after) a += every; return a; }
    // from leaving a station to leaving the next one
    public static float Seconds(int station, int dir) { int n = Stations.Count, to = ((station + dir) % n + n) % n; return dir > 0 ? Mathf.Repeat(leave[to] - leave[station], Lap) : Mathf.Repeat(arrive[station] - arrive[to], Lap); }
    static float Until(Train t, int station) { float r = Mathf.Repeat(t.dir > 0 ? clock + t.phase : MEET - clock - t.phase, Lap); return t.dir > 0 ? Mathf.Repeat(arrive[station] - r, Lap) : Mathf.Repeat(r - leave[station], Lap); }

    // ---------- on the rails ----------
    // the inner track is shorter in the corners than the middle of the deck, the outer one longer: metres along a track from metres along the line, and back
    static float Beside(int track) => track == 0 ? -TRACK : TRACK;
    static float ToTrack(float s, int track) { float q = (RC + Beside(track)) / RC, one = straight + arc * q; s = Mathf.Repeat(s, side * 4f); int k = Mathf.Min(3, (int)(s / side)); float r = s - k * side; return k * one + Mathf.Min(r, straight) + Mathf.Max(0f, r - straight) * q; }
    static float ToLine(float u, int track) { float q = (RC + Beside(track)) / RC, one = straight + arc * q; u = Mathf.Repeat(u, one * 4f); int k = Mathf.Min(3, (int)(u / one)); float r = u - k * one; return k * side + Mathf.Min(r, straight) + Mathf.Max(0f, r - straight) / q; }
    // car number i (0 in front) of a train whose middle is at s: it stands on two bogies, each of them on the rails
    static void Pose(int dir, float s, int i, out Vector3 at, out Quaternion turn)
    {
        int track = dir > 0 ? 0 : 1; float u = ToTrack(s, track) + dir * ((CARS - 1) * 0.5f - i) * PITCH, x = Beside(track); Vector3 f = Line(ToLine(u + dir * BOGIE, track), x, out _), r = Line(ToLine(u - dir * BOGIE, track), x, out _); at = (f + r) * 0.5f + Vector3.up * FLOOR; turn = Quaternion.LookRotation(f - r);
    }
}
