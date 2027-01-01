using System.Collections.Generic;
using UnityEngine;

// How one finds the cellars that are on no map: somebody has chalked small owls on the pavements around each of them, and every beak points the way. Whoever has read three of them is let in. An unknown number says so, once.
public static class Clues
{
    class Mark { public Place to; public Vector3 at; public string way; public bool seen; } static readonly List<Mark> marks = new List<Mark>(); static Interact.Spot spot; static Mark near; static bool told, made; static float nextT, mailAt; static string kept = "";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { marks.Clear(); spot = null; near = null; told = made = false; nextT = mailAt = 0f; kept = ""; }
    public static void Init() => SaveGame.Add("owls", () => { var s = told ? "1" : "0"; foreach (var m in marks) s += m.seen ? "1" : "0"; return s; }, t => { kept = t; told = t.Length > 0 && t[0] == '1'; for (int i = 0; i < marks.Count; i++) marks[i].seen = i + 1 < t.Length && t[i + 1] == '1'; });

    static void Make()
    {
        made = true; var k = new Kit(); Color chalk = new Color(0.86f, 0.87f, 0.84f); foreach (var q in Places.All)
        {
            if (q.kind != PlaceKind.GunDealer || q.block == null) continue; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
            {
                int bi = q.block.i + i, bj = q.block.j + j; if (bi < 0 || bj < 0 || bi >= City.N || bj >= City.N) continue; var b = City.Blocks[bi, bj]; if (b == null) continue; bool e = q.door.x > (b.x0 + b.x1) * 0.5f, n = q.door.z > (b.z0 + b.z1) * 0.5f; Vector3 at = new Vector3(e ? b.x1 - 6f : b.x0 + 6f, City.KERB, n ? b.z1 - 6f : b.z0 + 6f);   // the corner of the block that is nearer to the door
                Vector3 d = q.door - at; Vector3 w = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(d.z)); marks.Add(new Mark { to = q, at = at, way = w.x > 0f ? "east" : w.x < 0f ? "west" : w.z > 0f ? "north" : "south" }); Owl(k, chalk, at, w);
            }
        }
        if (k.Count > 0) { var r = k.Emit(Game.Root, "chalk owls", null, false); r.gameObject.isStatic = true; } if (kept.Length > 0) for (int i = 0; i < marks.Count; i++) marks[i].seen = i + 1 < kept.Length && kept[i + 1] == '1';
    }
    // lines of chalk, 2 cm wide: a round body, two eyes, ears, and a beak drawn out into an arrow
    static void Owl(Kit k, Color c, Vector3 at, Vector3 way)
    {
        k.at = Matrix4x4.TRS(at + Vector3.up * 0.022f, Quaternion.LookRotation(way), Vector3.one); k.Of(c, 0.05f); void Line(float x0, float z0, float x1, float z1, float w = 0.011f) { Vector3 a = new Vector3(x0, 0f, z0), b = new Vector3(x1, 0f, z1), s = Vector3.Cross(Vector3.up, (b - a).normalized) * w; k.Face(a - s, b - s, b + s, a + s); }
        void Ring(float x, float z, float r, int n, float w = 0.011f) { for (int i = 0; i < n; i++) { float p = i * 6.2832f / n, q = (i + 1.15f) * 6.2832f / n; Line(x + Mathf.Sin(p) * r, z + Mathf.Cos(p) * r, x + Mathf.Sin(q) * r, z + Mathf.Cos(q) * r, w); } }
        Ring(0f, 0f, 0.17f, 18); Ring(-0.065f, 0.055f, 0.046f, 10, 0.008f); Ring(0.065f, 0.055f, 0.046f, 10, 0.008f); Ring(-0.065f, 0.06f, 0.012f, 6, 0.008f); Ring(0.065f, 0.06f, 0.012f, 6, 0.008f); Line(-0.15f, 0.08f, -0.17f, 0.20f); Line(-0.17f, 0.20f, -0.08f, 0.15f); Line(0.15f, 0.08f, 0.17f, 0.20f); Line(0.17f, 0.20f, 0.08f, 0.15f);
        Line(0f, 0.02f, 0f, 0.42f); Line(0f, 0.43f, -0.07f, 0.33f); Line(0f, 0.43f, 0.07f, 0.33f); for (int i = -1; i <= 1; i++) Line(i * 0.05f - 0.014f, -0.07f, i * 0.05f + 0.014f, -0.09f, 0.008f); k.at = Matrix4x4.identity;
    }
    public static void Tick(Player p)
    {
        if (!made) { if (City.Blocks == null || Time.timeSinceLevelLoad < 3f) return; Make(); } float now = Time.time; if (now < nextT) return; nextT = now + 0.3f; near = null; if (p.car || Interiors.Inside != null || Rides.In != null) return;
        if (spot == null) { spot = new Interact.Spot { radius = 1.6f, text = () => "Look at the chalk owl", use = Read }; Interact.Finder(_ => near != null ? spot : null); }
        Vector3 me = p.Where; foreach (var m in marks) if (!m.seen && !m.to.known && (m.at - me).sqrMagnitude < 2.2f) { near = m; spot.at = m.at; break; }
        if (!told && Stats.PlaySeconds > 420f && !Arena.On) { Place q = null; foreach (var m in marks) if (m.to.known) { told = true; return; } float bd = 1e9f; foreach (var m in marks) { float d = (m.to.door - me).sqrMagnitude; if (d < bd) { bd = d; q = m.to; } } if (q == null) return; told = true; Phone.Mail("No number", "Some things are not sold over a counter. Somebody chalked owls on the pavements of " + Nav.District(q.door) + ". The beak knows the way. Steps down, steel door. Do not bring friends.", null); }
    }
    static void Read(Player p)
    {
        var m = near; if (m == null) return; m.seen = true; near = null; int n = 0; foreach (var o in marks) if (o.to == m.to && o.seen) n++; Synth.Play2D(Synth.Click(), 0.3f);
        if (n < 3) { Hud.Toast("An owl in white chalk. Its beak points " + m.way + "." + (n == 2 ? " The second one: there is a system to it." : "")); return; }
        m.to.known = true; Hud.Toast("The third owl. Steps down, a steel door, off " + Nav.Street(m.to.door) + ": they will open for you now", Hud.Note.Good); SaveGame.Soon();
    }
}
