using System.Collections.Generic;
using UnityEngine;

// The panel in every bus shelter: which buses stop here, where they go and in how many minutes the next one comes. Written for the nearest shelters only, and anew when a minute has changed.
public static class StopBoards
{
    class Board { public Transform t; public Mesh m; public string said; public int stop; } static readonly Board[] boards = new Board[3]; static float next; static readonly GameKit.MB mb = new GameKit.MB();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { for (int i = 0; i < boards.Length; i++) boards[i] = null; next = 0f; }
    public static void Tick(Player p)
    {
        if (Time.time < next || City.BusStops.Count == 0 || Buses.Routes.Count == 0) return; next = Time.time + 1f; Vector3 me = p.Where; int at = Mathf.FloorToInt(Time.time) % boards.Length;
        // the nearest three stops within forty metres
        int want = -1; float bd = 40f * 40f; for (int i = 0; i < City.BusStops.Count; i++) { bool had = false; for (int k = 0; k < boards.Length; k++) if (k != at && boards[k] != null && boards[k].stop == i) had = true; if (had) continue; float d = (City.BusStops[i].at - me).sqrMagnitude; if (d < bd) { bd = d; want = i; } }
        var b = boards[at]; if (want < 0) { if (b != null && b.t.gameObject.activeSelf) b.t.gameObject.SetActive(false); return; }
        if (b == null) { b = boards[at] = new Board { m = new Mesh { name = "stop board" } }; b.m.MarkDynamic(); b.t = GameKit.Render(Game.Root, "stop board", b.m, CityArt.Letters(false), false).transform; } if (!b.t.gameObject.activeSelf) b.t.gameObject.SetActive(true);
        var q = City.BusStops[want]; Vector3 inw = new Vector3(-q.travel.z, 0f, q.travel.x), n = -inw, right = Vector3.Cross(Vector3.up, inw), mid = q.at + inw * 0.92f - right * 2.15f + n * -0.541f + Vector3.up * 1.45f; var rows = new List<(string code, string to, string when, Color c)>(); string all = want + "|"; Transit.Stop stop = null; foreach (var l in Transit.Lines) { if (l.rail) continue; foreach (var s in l.stops) if ((s.at - q.at).sqrMagnitude < 4f) { stop = s; break; } if (stop != null) break; }
        if (stop != null) { var seen = new HashSet<string>(); foreach (var (line, to, sec) in Transit.Arrivals(stop)) { if (!seen.Add(line.code)) continue; string w = sec < 25f ? "ARR" : Mathf.Max(1, Mathf.RoundToInt(sec / 60f)) + " MIN"; rows.Add((line.code, to, w, line.color)); all += line.code + w; if (rows.Count == 4) break; } } if (all == b.said && b.stop == want) return; b.said = all; b.stop = want;
        mb.v.Clear(); mb.n.Clear(); mb.uv.Clear(); mb.t.Clear(); CityArt.Write(mb, "NEXT BUSES", CityArt.GREEN, mid + Vector3.up * 0.47f, right, n, 0.055f, 0.66f, 0.68f); for (int i = 0; i < rows.Count; i++) { float y = 0.33f - i * 0.215f; var r = rows[i]; CityArt.Write(mb, r.code, i % 2 == 0 ? CityArt.BLUE : CityArt.RED, mid + Vector3.up * y - right * 0.235f, right, n, 0.060f, 0.20f, 0.19f); CityArt.Write(mb, r.when, CityArt.BLACK, mid + Vector3.up * y + right * 0.10f, right, n, 0.060f, 0.44f, 0.44f); CityArt.Write(mb, "TO " + r.to, CityArt.WHITE, mid + Vector3.up * (y - 0.095f), right, n, 0.034f, 0.66f, 0.68f); }
        if (rows.Count == 0) { var o = Transit.Near(q.at, false); CityArt.Write(mb, "NO BUS STOPS HERE NOW", CityArt.WHITE, mid + Vector3.up * 0.15f, right, n, 0.04f, 0.66f, 0.68f); if (o != null) { CityArt.Write(mb, "TAKE BUS " + o.line.code + " FROM", CityArt.BLUE, mid, right, n, 0.045f, 0.66f, 0.68f); CityArt.Write(mb, o.name, CityArt.WHITE, mid - Vector3.up * 0.09f, right, n, 0.036f, 0.66f, 0.68f); CityArt.Write(mb, Mathf.RoundToInt(Vector3.Distance(o.at, q.at) / 10f) * 10 + " M ON FOOT", CityArt.WHITE, mid - Vector3.up * 0.16f, right, n, 0.036f, 0.66f, 0.68f); } } b.m.Clear(); b.m.SetVertices(mb.v); b.m.SetNormals(mb.Normals); b.m.SetUVs(0, mb.uv); b.m.SetTriangles(mb.t, 0); b.m.RecalculateBounds(); b.t.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    }
}
