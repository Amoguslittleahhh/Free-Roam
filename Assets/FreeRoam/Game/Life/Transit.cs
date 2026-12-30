using System;
using System.Collections.Generic;
using UnityEngine;

// Public transport as one thing: its lines with their stops, what comes next where, the ride the player is on, and the quickest way from anywhere to anywhere. The phone, the map, the boards at the stops and the display ask here; trains and buses themselves live in Metro and Buses.
public static class Transit
{
    public class Stop { public string name, code; public Vector3 at; public Line line; public int index; public float s; internal Buses.Halt halt; }   // at: on the pavement; index: its place in line.stops; s: metres along the line
    public class Line { public string code, name; public Color color; public bool rail, loop = true; public readonly List<Stop> stops = new List<Stop>(); public float length; internal Buses.Route route; public string Title => rail ? name : "Bus " + code; }   // stops: in the order in which they are served (the railway runs the other way round, too)
    public class Journey { public Line line; public string towards; public int next; public readonly List<Stop> ahead = new List<Stop>(); public float secondsToNext; public bool atStop; public int fareCents; public bool ringing; }   // next: index in line.stops; ahead: the stops to come, the next one first; fareCents: what it costs to get off there
    public class Leg { public bool walk; public Line line; public string towards; public Stop on, off; public int stops; public float seconds, wait, metres; public int cents; public Vector3 from, to; public string Text => walk ? "Walk " + Mins(seconds) + (off != null ? " to " + off.name : "") : line.Title + " for " + stops + (stops == 1 ? " stop" : " stops") + " towards " + towards; }   // seconds: the ride or the walk itself; wait: before it
    static readonly List<Line> lines = new List<Line>(); static int busesSeen = -1; static Journey trip; static float tripT; static int aheadOf = -1;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { lines.Clear(); busesSeen = -1; trip = null; tripT = 0f; aheadOf = -1; }
    public const float WALKS = 1.5f;   // m/s, with the waiting at crossings

    // the railway first, then the buses (they plan their routes when play begins)
    public static List<Line> Lines
    {
        get
        {
            if (busesSeen == Buses.Routes.Count && (lines.Count > 0 || Metro.Stations.Count == 0)) return lines; busesSeen = Buses.Routes.Count; lines.Clear();
            if (Metro.Stations.Count > 0)
            {
                var l = new Line { code = Metro.CODE, name = Metro.LINE, color = Metro.LineColor, rail = true, length = Metro.Length }; foreach (var st in Metro.Stations) { Vector3 at = st.at; at.y = City.KERB; l.stops.Add(new Stop { name = st.name, code = st.code, at = at, line = l, index = l.stops.Count, s = st.s }); } lines.Add(l);
            }
            foreach (var r in Buses.Routes) { var l = new Line { code = r.number, name = r.Name, color = r.paint, length = r.Length, route = r }; foreach (var h in r.halts) l.stops.Add(new Stop { name = h.stop.name, code = h.code, at = h.stop.at, line = l, index = l.stops.Count, s = h.s, halt = h }); lines.Add(l); }
            return lines;
        }
    }
    public static Line Rail { get { foreach (var l in Lines) if (l.rail) return l; return null; } }
    public static Stop Of(Metro.Station st) { var l = Rail; return l != null && st != null && st.id < l.stops.Count ? l.stops[st.id] : null; }
    public static Stop Of(Buses.Halt h) { foreach (var l in Lines) if (l.route != null) foreach (var s in l.stops) if (s.halt == h) return s; return null; }
    // the nearest stop to a place (rail: only stations, or only bus stops)
    public static Stop Near(Vector3 p, bool? rail = null, float within = 1e9f) { Stop b = null; float bd = within * within; foreach (var l in Lines) { if (rail.HasValue && l.rail != rail.Value) continue; foreach (var s in l.stops) { float x = s.at.x - p.x, z = s.at.z - p.z, d = x * x + z * z; if (d < bd) { bd = d; b = s; } } } return b; }
    public static string Mins(float s) => Mathf.Max(1, Mathf.RoundToInt(s / 60f)) + " min";
    public static string In(float s) => s < 25f ? "Arriving" : Mins(s);

    // what comes at a stop, the next first
    public static List<(Line line, string towards, float seconds)> Arrivals(Stop s)
    {
        var o = new List<(Line, string, float)>(); if (s == null) return o;
        if (s.line.rail) for (int dir = 1; dir >= -1; dir -= 2) { float a = Metro.Eta(s.index, dir, out float b); string to = Metro.Towards(s.index, dir); o.Add((s.line, to, a)); o.Add((s.line, to, b)); }
        else foreach (var l in Lines) if (!l.rail) foreach (var q in l.stops) if (q == s || (q.at - s.at).sqrMagnitude < 4f) { float a = Buses.Eta(q.halt, 0f), b = Buses.Eta(q.halt, a + 20f); string to = l.route.To(q.s); o.Add((l, to, a)); o.Add((l, to, b)); }
        o.Sort((x, y) => x.Item3.CompareTo(y.Item3)); return o;
    }

    // ---------- the ride the player is on ----------
    public static Journey Trip
    {
        get
        {
            bool train = Metro.Riding; var bus = Buses.Aboard; if (!train && bus == null) { trip = null; return null; }
            if (trip != null && Time.unscaledTime < tripT && trip.line.rail == train) return trip; tripT = Time.unscaledTime + 0.25f;
            var line = train ? Rail : null; if (!train) foreach (var l in Lines) if (l.route == bus.r) line = l; if (line == null || line.stops.Count == 0) return null; if (trip == null || trip.line != line) { trip = new Journey { line = line }; aheadOf = -1; }
            int dir = 1; if (train) { dir = Metro.Ride(out trip.next, out trip.atStop, out trip.secondsToNext); trip.towards = Metro.Towards(trip.next, dir, true); trip.fareCents = Fares.For(Metro.RidTo(trip.next)); trip.ringing = true; }
            else { trip.next = Buses.Ride(out trip.atStop, out trip.secondsToNext, out trip.ringing); trip.towards = bus.r.To(line.stops[trip.next].s); trip.fareCents = Fares.For(Buses.RidTo(trip.next), false); }
            int key = trip.next * 4 + dir + 1; if (key != aheadOf) { aheadOf = key; trip.ahead.Clear(); int n = line.stops.Count; for (int i = 0; i < n; i++) trip.ahead.Add(line.stops[((trip.next + dir * i) % n + n) % n]); }
            return trip;
        }
    }

    // ---------- from anywhere to anywhere ----------
    // The quickest way with the trains and buses that really come (every one of them keeps to its timetable), walking included. One leg that says "walk" when nothing is quicker. Works out some 150 places once per call: for a page that is opened, not for every frame.
    struct Way { public Line line; public int dir; }
    public static List<Leg> Plan(Vector3 from, Vector3 to)
    {
        var ls = Lines; var stops = new List<Stop>(); foreach (var l in ls) stops.AddRange(l.stops); var ways = new List<(Stop s, int dir)>(); foreach (var s in stops) { ways.Add((s, 1)); if (s.line.rail) ways.Add((s, -1)); }
        // places: 0 where he is, 1 where he wants to be, 2.. standing at a stop, then sitting in what leaves it in one of its directions
        int S = stops.Count, W = ways.Count, N = 2 + S + W; var cost = new float[N]; var prev = new int[N]; var done = new bool[N]; for (int i = 0; i < N; i++) { cost[i] = 1e9f; prev[i] = -1; } cost[0] = 0f; var first = new Dictionary<Stop, int>(); for (int i = 0; i < S; i++) first[stops[i]] = i; var seat = new Dictionary<(Stop, int), int>(); for (int i = 0; i < W; i++) seat[ways[i]] = i;
        void Try(int a, int b, float c) { if (c < cost[b] - 0.01f) { cost[b] = c; prev[b] = a; } }
        while (true)
        {
            int u = -1; float best = 1e9f; for (int i = 0; i < N; i++) if (!done[i] && cost[i] < best) { best = cost[i]; u = i; } if (u < 0 || u == 1) break; done[u] = true; float t = cost[u];
            if (u == 0) { Try(0, 1, Foot(from, to)); for (int i = 0; i < S; i++) Try(0, 2 + i, Foot(from, stops[i].at) + Climb(stops[i])); }
            else if (u < 2 + S)
            {
                var s = stops[u - 2]; Try(u, 1, t + Foot(s.at, to) + Climb(s)); for (int i = 0; i < S; i++) if (i != u - 2) { float d = Jobs.Grid(s.at, stops[i].at); if (d < 420f) Try(u, 2 + i, t + d / WALKS + Climb(s) + Climb(stops[i])); }
                for (int dir = 1; dir >= (s.line.rail ? -1 : 1); dir -= 2) Try(u, 2 + S + seat[(s, dir)], t + Wait(s, dir, t) + 20f);   // (20 s: nobody changes for nothing)
            }
            else { var (s, dir) = ways[u - 2 - S]; int n = s.line.stops.Count; if (n < 2) continue; var q = s.line.stops[((s.index + dir) % n + n) % n]; float c = t + Run(s, q, dir); Try(u, 2 + S + seat[(q, dir)], c); Try(u, 2 + first[q], c + 4f); }
        }
        // backwards along the way, then forwards into legs
        var path = new List<int>(); for (int i = 1; i >= 0; i = prev[i]) { path.Add(i); if (i == 0) break; } path.Reverse(); var legs = new List<Leg>(); Vector3 at = from; Stop stand = null; Leg ride = null; float now = 0f;
        for (int k = 1; k < path.Count; k++)
        {
            int u = path[k], p = path[k - 1]; bool seated = u >= 2 + S;
            if (seated)
            {
                var (s, dir) = ways[u - 2 - S]; if (p < 2 + S) { ride = new Leg { line = s.line, on = s, towards = Toward(s, dir), wait = cost[u] - cost[p] - 20f, from = s.at }; legs.Add(ride); now = cost[u]; }
                else if (ride != null) { var o = ways[p - 2 - S].s; ride.stops++; ride.metres += Metres(o, s, dir); ride.off = s; ride.to = s.at; ride.seconds = cost[u] - now; }
                continue;
            }
            Vector3 there = u == 1 ? to : stops[u - 2].at; if (p >= 2 + S && u != 1) { var (o, dir) = ways[p - 2 - S]; var s = stops[u - 2]; if (ride != null) { ride.stops++; ride.metres += Metres(o, s, dir); ride.off = s; ride.to = s.at; ride.seconds = cost[u] - now; } ride = null; at = there; stand = s; continue; }
            legs.Add(new Leg { walk = true, from = at, to = there, on = stand, off = u == 1 ? null : stops[u - 2], metres = Jobs.Grid(at, there), seconds = cost[u] - cost[p] }); at = there; stand = u == 1 ? null : stops[u - 2];
        }
        // what it costs: one journey with one fare, however often he changes
        float all = 0f; int paid = 0; string last = null; foreach (var l in legs) { if (l.walk) continue; if (l.line.code == last) { all = 0f; paid = 0; } last = l.line.code; all += l.metres; int c = Fares.Card(all); l.cents = Mathf.Max(0, c - paid); paid = Mathf.Max(paid, c); }
        return legs;
    }
    static float Foot(Vector3 a, Vector3 b) => Jobs.Grid(a, b) / WALKS;
    static float Climb(Stop s) => s.line.rail ? 35f : 0f;   // stairs and gates
    static float Metres(Stop a, Stop b, int dir) => Mathf.Repeat((b.s - a.s) * dir, a.line.length);
    static float Run(Stop a, Stop b, int dir) => a.line.rail ? Metro.Seconds(a.index, dir) : Metres(a, b, dir) / Buses.PACE;
    static float Wait(Stop s, int dir, float after) => (s.line.rail ? Metro.Eta(s.index, dir, after) : Buses.Eta(s.halt, after)) - after;
    static string Toward(Stop s, int dir) => s.line.rail ? Metro.Towards(s.index, dir) : s.line.route.To(s.s);
    public static float Seconds(List<Leg> way) { float t = 0f; foreach (var l in way) t += l.seconds + l.wait; return t; }
    public static int Cents(List<Leg> way) { int c = 0; foreach (var l in way) c += l.cents; return c; }
    // in one line: "Walk 3 min, bus 57 for 4 stops towards Pearl Bay, walk 1 min, $1.40"
    public static string Say(List<Leg> way)
    {
        string s = ""; foreach (var l in way) { if (l.walk && l.seconds < 25f && way.Count > 1) continue; string q = l.walk ? "walk " + Mins(l.seconds) : (l.line.rail ? l.line.name : "bus " + l.line.code) + " for " + l.stops + (l.stops == 1 ? " stop" : " stops") + " towards " + l.towards; s += s == "" ? char.ToUpperInvariant(q[0]) + q.Substring(1) : ", " + q; } int c = Cents(way); return c > 0 ? s + ", " + Purse.S(c) : s;
    }

    // ---------- pages one can open where no better one is at hand ----------
    public static void Show(Stop s)
    {
        if (s == null) return; Hud.List(s.line.rail ? s.code + "  " + s.name + " MRT station" : s.code + "  " + s.name, s.line.rail ? s.line.name + ". Fares from " + Purse.S(Fares.Base) + " by distance. Card " + Purse.S(Fares.Balance) : "Bus stop. Fares from " + Purse.S(Fares.Base) + " by distance. Card " + Purse.S(Fares.Balance), () =>
        {
            var l = new List<Hud.Offer>(); var seen = new HashSet<string>(); foreach (var (line, towards, sec) in Arrivals(s))
            {
                if (!seen.Add(line.code + towards)) continue; float two = 0f; foreach (var o in Arrivals(s)) if (o.line == line && o.towards == towards && o.seconds > sec + 1f) { two = o.seconds; break; } int dir = !line.rail || towards == Metro.Towards(s.index, 1) ? 1 : -1, n = line.stops.Count, at = s.index; if (!line.rail) foreach (var q in line.stops) if ((q.at - s.at).sqrMagnitude < 4f) at = q.index;
                string via = ""; for (int i = 1; i < n && i <= (line.rail ? n - 1 : 7); i++) via += (i > 1 ? ", " : "") + line.stops[((at + dir * i) % n + n) % n].name; l.Add(new Hud.Offer { name = line.rail ? "Platform " + (dir > 0 ? "A" : "B") + " towards " + towards : "Bus " + line.code + " towards " + towards, note = "Stops: " + via, price = In(sec) + (two > 0f ? ", " + Mins(two) : ""), icon = line.rail ? Ico.Train : Ico.Bus, tint = Color.Lerp(line.color, Color.white, 0.35f), close = true });
            }
            return l;
        });
    }
}
