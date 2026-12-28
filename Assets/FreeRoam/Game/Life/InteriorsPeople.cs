using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Who is inside: keepers behind their counters, a few customers, patients, officers. At most seven at a time (eleven in the largest), those nearest to the player; they go when the rooms go. Hurting them is a crime like any other, and whoever sees a gun puts up his hands or crouches, and somebody presses the alarm.
// Also here: finding the way between walls and furniture.
public static partial class Interiors
{
    static int CROWD => Inside?.Crowd ?? 7; static void ResetPeople() { armedT = 0f; shotsSeen = 0; } static float armedT; static int shotsSeen; static bool pressed;
    static Human.Look LookOf(Shell.Who w)
    {
        if (w == Shell.Who.Officer) return Crime.CopLook(false); var l = Human.RandomLook(); l.folk = w switch { Shell.Who.Suit => Human.Folk.Office, Shell.Who.Elder => Human.Folk.Elderly, Shell.Who.Student => Human.Folk.Student, Shell.Who.Worker => Human.Folk.Builder, Shell.Who.Cleaner => Human.Folk.Cleaner, Shell.Who.Sport => Human.Folk.Jogger, _ => Human.Folk.Casual };
        l.hat = Human.Hat.None; l.pack = l.vest = false; if (w == Shell.Who.Worker) l.female = false; if (l.folk != Human.Folk.Casual) l.remy = false; if (w == Shell.Who.Student) l.height = Mathf.Min(l.height, 1.72f); return l;
    }
    sealed partial class Rooms
    {
        class Member { public Shell.Post post; public Human h; public float afraid, rest, pace; public bool held; public List<Vector3> way; } readonly List<Member> staff = new List<Member>(); float peopleT;
        void Enlist() { armedT = 0f; pressed = false; shotsSeen = Stats.Shots; peopleT = 0f; }
        void Dismiss() { foreach (var m in staff) if (m.h) { Peds.Drop(m.h); } staff.Clear(); }
        float Far(Shell.Post q, Vector3 at) { Vector3 d = q.at - at; float up = Mathf.Abs(d.y) > 2f ? 400f : 0f; return d.x * d.x + d.z * d.z + up - (q.keeper ? 60f : 0f); }
        void People(Player p)
        {
            Vector3 at = p.transform.position; float now = Time.time; if (now >= peopleT)
            {
                peopleT = now + 0.15f; staff.RemoveAll(m => !m.h); Shell.Post want = null; float bd = float.MaxValue; foreach (var q in s.posts) { bool taken = false; foreach (var m in staff) taken |= m.post == q; if (taken) continue; float d = Far(q, at); if (d < bd) { bd = d; want = q; } }
                if (want != null && staff.Count < CROWD) { if (Budget.Free) Hire(want); }
                else if (want != null)
                {   // all are busy elsewhere: the one furthest away, on another storey, changes places if nobody sees it
                    Member far = null; float fd = bd + 260f; foreach (var m in staff) { if (m.h.Dead || m.h.Ragdolled) continue; float d = Far(m.post, at); if (d > fd) { fd = d; far = m; } } if (far != null && Mathf.Abs(far.h.transform.position.y - at.y) > 2f && !Seen(far.h)) { staff.Remove(far); Peds.Drop(far.h); }
                }
                Fear(p, now);
            }
            float dt = Time.deltaTime; foreach (var m in staff)
            {
                var h = m.h; if (!h || h.Dead || h.Ragdolled || h.Busy) continue; h.Velocity = Vector3.zero; bool afraid = now < m.afraid; if (h.HandsUp && !afraid) h.HandsUp = false; if (!afraid) h.Panic = Mathf.MoveTowards(h.Panic, 0f, dt); if (h.Seated || Strolls(m, at, now, dt)) continue;
                Vector3 to = at - h.transform.position; float dy = Mathf.Abs(to.y); to.y = 0f; float d2 = to.sqrMagnitude; bool turn = dy < 1.5f && d2 > 0.04f && (m.post.keeper ? d2 < 4.5f * 4.5f : d2 < 1.8f * 1.8f); float yaw = turn ? Shell.Yaw(to) : m.post.yaw; if (turn && m.post.keeper) yaw = m.post.yaw + Mathf.Clamp(Mathf.DeltaAngle(m.post.yaw, yaw), -70f, 70f); h.transform.rotation = Quaternion.Slerp(h.transform.rotation, Quaternion.Euler(0f, yaw, 0f), dt * 4f);
            }
        }
        static bool Seen(Human h) { var c = GameKit.Cam; if (!c) return false; Vector3 v = c.WorldToViewportPoint(h.Center); return v.z > 0f && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f; }
        void Hire(Shell.Post q)
        {
            var h = Human.Create(go.transform, q.at, LookOf(q.who), "Indoors"); h.transform.SetPositionAndRotation(q.at, Quaternion.Euler(0f, q.yaw, 0f)); if (q.sit) { h.SeatDrop = 0.45f; h.Seated = true; } if (q.holds != Human.Thing.None) h.Hold(q.holds); if (q.who == Shell.Who.Elder && !q.sit) h.Stoop = Random.Range(5f, 13f); Peds.Watch(h); staff.Add(new Member { post = q, h = h });
        }
        // Customers do not stand still: now and then one goes on to another shelf, looks at it, and goes on again. (One new way a frame at most, and only on the player's storey.)
        static int wayAt;
        bool Strolls(Member m, Vector3 me, float now, float dt)
        {
            var h = m.h; if (m.post.keeper || h.IsCop || now < m.afraid) { m.way = null; m.pace = 0f; return false; } Vector3 at = h.transform.position; if (m.way == null)
            {
                if (m.rest == 0f) m.rest = now + Random.Range(2f, 14f); if (now < m.rest || Mathf.Abs(me.y - at.y) > 1.4f || (me - at).sqrMagnitude < 2.2f * 2.2f || wayAt == Time.frameCount) return false; wayAt = Time.frameCount; m.rest = now + Random.Range(5f, 18f); m.way = Way(m, at); m.pace = 0f; if (m.way == null) return false;
            }
            Vector3 d = m.way[0] - at; d.y = 0f; float left = d.magnitude; Vector3 he = me - at; he.y = 0f; bool block = he.sqrMagnitude < 1f && Vector3.Dot(he, d) > 0f; m.pace = Mathf.MoveTowards(m.pace, block ? 0f : 1.05f, 2.4f * dt);
            if (left <= Mathf.Max(0.04f, m.pace * dt)) { m.way.RemoveAt(0); if (m.way.Count == 0) { m.way = null; m.pace = 0f; m.post.yaw = Shelf(at, h.transform.eulerAngles.y); } return true; }
            Vector3 v = d / left * m.pace; h.transform.position = at + v * dt; h.Velocity = v; h.transform.rotation = Quaternion.Slerp(h.transform.rotation, Quaternion.LookRotation(d), dt * 7f); return true;
        }
        List<Vector3> Way(Member m, Vector3 from)
        {
            for (int k = 0; k < 6; k++)
            {
                Vector2 o = Random.insideUnitCircle.normalized * Random.Range(2.5f, 8f); Vector3 to = from + new Vector3(o.x, 0f, o.y); if (!Grid(to.y)) return null; int c = CellAt(to); if (c < 0 || shut[c] || !City.InsideBuilding(to)) continue; to = Middle(c, from.y); bool bad = false; foreach (var q in s.posts) bad |= q.keeper && (q.at - to).sqrMagnitude < 1.7f * 1.7f; foreach (var n in staff) bad |= n != m && n.h && (n.h.transform.position - to).sqrMagnitude < 1.1f; if (bad) continue;
                goalCell = -1; var way = new List<Vector3>(); Vector3 at = from; float len = 0f; for (int i = 0; i < 12; i++) { if (!Path(at, to, out var next, true)) break; next.y = from.y; len += (next - at).magnitude; way.Add(next); at = next; if ((at - to).sqrMagnitude < 0.02f) { if (len < 16f) { goalCell = -1; return way; } break; } }
                goalCell = -1;
            }
            return null;
        }
        // the way to face: towards whatever stands nearest
        static float Shelf(Vector3 at, float yaw) { int c = CellAt(at); if (c < 0) return yaw; int x = c % gw, z = c / gw; for (int r = 1; r < 5; r++) for (int k = 0; k < 4; k++) { int i = x + (k == 0 ? r : k == 1 ? -r : 0), j = z + (k == 2 ? r : k == 3 ? -r : 0); if (i >= 0 && j >= 0 && i < gw && j < gh && shut[j * gw + i]) return k == 0 ? 90f : k == 1 ? 270f : k == 2 ? 0f : 180f; } return yaw; }
        // what a gun does to a quiet room
        void Fear(Player p, float now)
        {
            bool shots = Stats.Shots != shotsSeen; shotsSeen = Stats.Shots; bool gun = Exposure.Now >= Exposure.State.Handgun && Exposure.InHand; Vector3 at = p.transform.position; bool any = false;
            foreach (var m in staff)
            {
                var h = m.h; if (!h || h.Dead || h.Ragdolled) continue; Vector3 d = at - h.transform.position; float r = d.magnitude; if (Mathf.Abs(d.y) < 2f && r < 6f && now >= m.afraid) h.LookAt = p.body.HeadPos; else if (now >= m.afraid) h.LookAt = null; if (h.IsCop || this.p.kind == PlaceKind.GunDealer) continue;
                if (shots && r < 30f || gun && r < 13f && Mathf.Abs(d.y) < 2f && Crime.CanSee(h, at)) { any = true; if (now >= m.afraid && h.ScreamAt < now && Random.value < 0.35f) { h.ScreamAt = now + 6f; Synth.At(Synth.Scream(), h.HeadPos, 0.45f, h.Female ? 1.15f : 0.8f, 2f, 40f); } m.afraid = now + (shots ? 14f : 5f); h.LookAt = p.body.HeadPos; if (m.post.keeper) h.HandsUp = true; else h.Panic = 1f; }
            }
            if (!any) return; if (armedT == 0f) { armedT = now; if (!shots) Hud.Toast("\"Please! Take what you want!\"", Hud.Note.Bad); } bool shop = !this.p.Home; if (!pressed && shop && (shots || now - armedT > 3f)) { pressed = true; Crime.Alarm(DoorOf(this.p), shots ? 3 : 2, shots ? 3f : 6f); Hud.Toast("Somebody has pressed the alarm", Hud.Note.Police); }
        }
    }

    // ---------- finding the way indoors ----------
    const float CELL = 0.3f; static Rooms gridOf; static int gridStorey = -99, gw, gh, goalCell = -1; static float gx, gz, goalT; static bool[] shut; static int[] dist, queue;
    static void ResetPaths() { gridOf = null; gridStorey = -99; goalCell = -1; goalT = 0f; shut = null; dist = queue = null; }
    static int CellAt(Vector3 w) { int i = Mathf.FloorToInt((w.x - gx) / CELL), j = Mathf.FloorToInt((w.z - gz) / CELL); return i < 0 || j < 0 || i >= gw || j >= gh ? -1 : j * gw + i; }
    static Vector3 Middle(int c, float y) => new Vector3(gx + (c % gw + 0.5f) * CELL, y, gz + (c / gw + 0.5f) * CELL);
    static bool Grid(float y)
    {
        var r = cur; if (r == null || !r.done || r.s == null) return false; var s = r.s; float F = Mathf.Max(2f, r.p.floorH); int st = Mathf.Max(0, Mathf.RoundToInt((y - s.Y) / F)); if (gridOf == r && gridStorey == st) return true; gridOf = r; gridStorey = st; goalCell = -1; Rect lot = r.p.lot; gx = lot.xMin - 2f; gz = lot.yMin - 2f; gw = Mathf.CeilToInt((lot.width + 4f) / CELL); gh = Mathf.CeilToInt((lot.height + 4f) / CELL); int n = gw * gh; if (shut == null || shut.Length < n) { shut = new bool[n]; dist = new int[n]; queue = new int[n]; } Array.Clear(shut, 0, shut.Length);
        float lo = s.Y + st * F + (r.p.kind == PlaceKind.GunDealer ? -0.6f : 0f), y0 = lo + 0.38f, y1 = lo + 1.6f; const float pad = 0.2f; foreach (var q in s.solids)
        {
            if (q.door || q.hi.y < y0 || q.lo.y > y1) continue; int i0 = Mathf.Max(0, Mathf.CeilToInt((q.lo.x - pad - gx) / CELL - 0.5f)), i1 = Mathf.Min(gw - 1, Mathf.FloorToInt((q.hi.x + pad - gx) / CELL - 0.5f)), j0 = Mathf.Max(0, Mathf.CeilToInt((q.lo.z - pad - gz) / CELL - 0.5f)), j1 = Mathf.Min(gh - 1, Mathf.FloorToInt((q.hi.z + pad - gz) / CELL - 0.5f)); for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) shut[j * gw + i] = true;
        }
        return true;
    }
    static bool Clear(Vector3 a, Vector3 b) { Vector3 d = b - a; d.y = 0f; float m = d.magnitude; int n = Mathf.CeilToInt(m / (CELL * 0.5f)); for (int i = 1; i < n; i++) { int c = CellAt(a + d * (i / (float)n)); if (c < 0 || shut[c]) return false; } return true; }
    static int Near(int c) { if (c < 0) return -1; if (!shut[c]) return c; int x = c % gw, z = c / gw; for (int r = 1; r < 5; r++) for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i++) { if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) != r) continue; int a = x + i, b = z + j; if (a < 0 || b < 0 || a >= gw || b >= gh) continue; if (!shut[b * gw + a]) return b * gw + a; } return -1; }
    // near: only for a way of a few metres; the distances then reach no further than to where he stands, and are of no use to anybody else (set goalCell = -1 afterwards).
    // The way from one spot to another on the storey the player is on: 'next' is the point to walk straight to. False when there is none (another storey, or nobody is inside): then next = to.
    public static bool Path(Vector3 from, Vector3 to, out Vector3 next, bool near = false)
    {
        next = to; if (cur == null || Mathf.Abs(from.y - to.y) > 1.6f || !Grid(to.y)) return false; if (Clear(from, to)) return true; int g = Near(CellAt(to)), a = Near(CellAt(from)); if (g < 0 || a < 0) return false;
        if (g != goalCell && (goalCell < 0 || Time.time > goalT || Time.time < goalT - 1f))
        {   // how far every spot is from the goal: worked out at most five times a second, for everybody who asks
            goalCell = g; goalT = Time.time + 0.2f; for (int i = 0; i < gw * gh; i++) dist[i] = int.MaxValue; int head = 0, tail = 0; queue[tail++] = g; dist[g] = 0; while (head < tail) { int c = queue[head++], x = c % gw, z = c / gw, d = dist[c] + 1; if (near && (c == a || d > 81)) break; void Try(int q) { if (shut[q] || dist[q] <= d) return; dist[q] = d; queue[tail++] = q; } if (x > 0) Try(c - 1); if (x < gw - 1) Try(c + 1); if (z > 0) Try(c - gw); if (z < gh - 1) Try(c + gw); }
        }
        if (dist[a] == int.MaxValue) return false; int at = a, good = a; for (int k = 0; k < 60 && dist[at] > 0; k++)
        {
            int x = at % gw, z = at / gw, b = at; if (x > 0 && dist[at - 1] < dist[b]) b = at - 1; if (x < gw - 1 && dist[at + 1] < dist[b]) b = at + 1; if (z > 0 && dist[at - gw] < dist[b]) b = at - gw; if (z < gh - 1 && dist[at + gw] < dist[b]) b = at + gw; if (b == at) break; at = b; if (Clear(from, Middle(at, from.y))) good = at; else if (k > 6) break;
        }
        next = Middle(good, from.y); return true;
    }
}
