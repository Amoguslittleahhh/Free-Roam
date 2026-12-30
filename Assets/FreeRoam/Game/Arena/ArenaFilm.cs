using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The match as a short film at both ends. Before it: a slow flight round the arena while he chooses his gun, a sweep across it with its name, both sides walking up with their guns, and a dive from above into his own eyes.
// After it: the last hit once more in slow motion with the camera circling, then those who won, standing side by side. Space, Enter or a click skips a film.
public static class ArenaFilm
{
    public static bool On { get; private set; } public static bool Wide => On && !waiting;   // Wide: the picture between black bars
    public static float Slow = 1f; public static bool March;                                 // Slow: how fast the world goes (Hud sets the clock); March: everybody walks straight on
    public static string Big = "", Sub = ""; public static float TitleT; public static readonly List<(Arena.Fighter f, string text)> Cards = new List<(Arena.Fighter, string)>();
    static Vector3 at, look; static float fov, t, since; static bool waiting, skip, held; static readonly List<Arena.Fighter> row = new List<Arena.Fighter>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { On = waiting = skip = held = March = false; Slow = 1f; Big = Sub = ""; Cards.Clear(); row.Clear(); homes.Clear(); }

    // Player.LateUpdate asks this first: true, and the camera has its place
    public static bool View(Camera cam) { if (!On) return false; cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at)); cam.fieldOfView = fov; return true; }
    static void Start(bool wait = false) { On = true; waiting = wait; skip = held = false; since = Time.unscaledTime; Slow = 1f; March = false; Cards.Clear(); Big = Sub = ""; var p = Player.I; if (!p) return; p.Paused = true; if (p.FirstPerson) p.SetFirstPerson(false); }
    // everything as it was: called at the end of a film and whenever a match is left or begun anew
    public static void Stop() { homes.Clear(); bool was = On; On = waiting = March = held = false; Slow = 1f; Big = Sub = ""; Cards.Clear(); if (was && Player.I) { Player.I.Paused = Arena.Picking; FrameGen.Cut(); } }
    static void Cut(float vol = 0.5f) { FrameGen.Cut(); t = 0f; Synth.Play2D(Synth.Noise("film", 0.9f, 1f, 110f), vol); }
    static void Title(string big, string sub) { Big = big; Sub = sub; TitleT = Time.unscaledTime; }
    // one step of a film: real time, which stands still while a page is open; false once it is skipped (not in its first moments: he may still be shooting or jumping when the match ends)
    static bool Go() { if (Hud.MenuOpen) return !skip; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f); if (Time.unscaledTime - since < 1.2f) return !skip; var kb = Keyboard.current; var m = Mouse.current; if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) || m != null && m.leftButton.wasPressedThisFrame) skip = true; return !skip; }
    static float S(float len) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / len));
    // not inside a wall and not behind one
    static readonly RaycastHit[] met = new RaycastHit[24];   // (the capsule he walks with is no wall)
    static void Shoot(Vector3 from, Vector3 to, float f) { Vector3 d = (from - to).normalized; float far = Vector3.Distance(from, to), near = far; int n = Physics.SphereCastNonAlloc(to, 0.18f, d, met, far, 1 << 0, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (!(met[i].collider is CharacterController)) near = Mathf.Min(near, met[i].distance); if (near < far) from = to + d * Mathf.Max(0.6f, near); at = from; look = to; fov = f; }

    // ---------- while he chooses: the arena from above, slowly turning ----------
    public static void Wait() { if (!On) { Start(true); t = Random.value * 60f; } Circle(); }
    static void Circle() { t += Time.unscaledDeltaTime; var m = Arena.Map; float a = t * 0.12f, r = Mathf.Min(m.hz, 38f); at = ArenaMap.O + new Vector3(Mathf.Cos(a) * (Mathf.Min(m.hx, 26f) + 6f), 15f, Mathf.Sin(a) * r); look = ArenaMap.O + Vector3.up * 0.5f; fov = 48f; }

    // ---------- before ----------
    public static System.Collections.IEnumerator Opening()
    {
        var m = Arena.Map; var p = Player.I; Start(); Cut(0.7f); Title(m.name.ToUpperInvariant(), Arena.Name(Arena.Mode)); float side = Random.value < 0.5f ? 1f : -1f, z = Mathf.Min(m.hz, 40f);
        while (t < 3.4f && Go()) { float k = S(3.4f); at = ArenaMap.O + Vector3.Lerp(new Vector3(side * (m.hx + 2f), 15f, -z), new Vector3(-side * m.hx * 0.35f, 7f, -z * 0.15f), k); look = ArenaMap.O + Vector3.Lerp(new Vector3(0f, 0f, 0f), new Vector3(side * 2f, 1f, z * 0.6f), k); fov = Mathf.Lerp(50f, 42f, k); yield return null; }
        if (Arena.Solo)
        {   // everybody for themselves: three faces, his own last
            Line(f => !f.Me); for (int i = 0; i < 2 && i < row.Count && !skip; i++) yield return Face(row[i], 1.5f); if (!skip) yield return Face(Arena.Me, 1.8f);
        }
        else { if (!skip) yield return Walk(0, "YOUR SIDE", side); if (!skip) yield return Walk(1, "AGAINST YOU", -side); }
        // from above into his eyes
        March = false; Scatter(); Halt(); Cut(0.35f); Title("", ""); Cards.Clear(); Vector3 eye = Eye(p), fw = p.transform.forward; Vector3 a = eye - fw * 7f + Vector3.up * 6f; if (Physics.Linecast(eye, a, out var roof, 1 << 0, QueryTriggerInteraction.Ignore)) a = eye + (a - eye).normalized * Mathf.Max(0.5f, roof.distance - 0.3f); Vector3 la = eye + fw * 4f;
        while (t < 1.15f && Go()) { float k = t / 1.15f; k = k * k * (3f - 2f * k); at = Vector3.Lerp(a, eye, k); look = Vector3.Lerp(la, eye + fw * 12f, k); fov = Mathf.Lerp(50f, GameSettings.Fov, k); yield return null; } Stop();
    }
    static Vector3 Eye(Player p) => p.transform.position + Vector3.up * p.body.H * 0.935f + p.transform.forward * 0.09f;
    static void Line(System.Predicate<Arena.Fighter> want) { row.Clear(); foreach (var f in Arena.All) if (f.h && want(f)) row.Add(f); }
    // a side walks towards the camera, which slides along in front of it, close to the ground
    static System.Collections.IEnumerator Walk(int team, string title, float side)
    {
        Line(f => f.team == team); if (row.Count == 0) yield break; Vector3 fw = Vector3.forward * (team == 0 ? 1f : -1f), rt = Vector3.Cross(Vector3.up, fw), mid = Gather(team, fw, rt); March = true; Cut(); mid = Vector3.zero; foreach (var f in row) mid += f.At; mid /= row.Count; float wide = 0f, front = -99f; foreach (var f in row) { wide = Mathf.Max(wide, Mathf.Abs(Vector3.Dot(f.At - mid, rt))); front = Mathf.Max(front, Vector3.Dot(f.At - mid, fw)); }
        Title(title, ""); Cards.Clear(); foreach (var f in row) Cards.Add((f, f.Me ? "You" : f.name + "\n" + Arena.Name(f.bot.level))); float len = 2.7f, far = Mathf.Max(3.0f, wide * 1.0f + 1.9f);
        while (t < len && Go()) { float k = S(len); Vector3 now = Vector3.zero; foreach (var f in row) now += f.At; now /= row.Count; Shoot(now + fw * (front + Mathf.Lerp(far, far * 0.8f, k)) + rt * (side * Mathf.Lerp(wide * 0.6f + 1.1f, -wide * 0.25f, k)) + Vector3.up * Mathf.Lerp(0.55f, 1.15f, k), now + fw * front * 0.4f + Vector3.up * 1.15f, 46f); yield return null; }
    }
    // shoulder to shoulder in the middle of their base, he in front, the others in a wedge behind him; where each really begins is kept
    static readonly List<(Arena.Fighter f, Vector3 at, Quaternion turn)> homes = new List<(Arena.Fighter, Vector3, Quaternion)>();
    static Vector3 Gather(int team, Vector3 fw, Vector3 rt)
    {
        var l = team == 0 ? Arena.Map.blue : Arena.Map.red; Vector3 mid = Vector3.zero; foreach (var q in l) mid += q; mid = Arena.Map.Near(mid / l.Count); if (team == 0 && row.Remove(Arena.Me)) row.Insert(0, Arena.Me);
        for (int i = 0; i < row.Count; i++) { var f = row[i]; homes.Add((f, f.At, f.h.transform.rotation)); int k = (i + 1) / 2; float s = i % 2 == 0 ? 1f : -1f; Put(f, ArenaMap.Ground(mid + rt * (s * k * 1.05f) - fw * (k * 0.62f)), Quaternion.LookRotation(fw)); } return mid;
    }
    static void Put(Arena.Fighter f, Vector3 q, Quaternion turn) { if (f.Me) Player.I.MoveTo(q + Vector3.up * 0.05f, turn.eulerAngles.y); else { f.h.transform.SetPositionAndRotation(q, turn); f.bot.Reborn(); } }
    static void Scatter() { foreach (var (f, q, turn) in homes) if (f.h) Put(f, q, turn); homes.Clear(); }
    static System.Collections.IEnumerator Face(Arena.Fighter f, float len)
    {
        Cut(); Title("", ""); Cards.Clear(); Cards.Add((f, f.Me ? "You" : f.name + "\n" + Arena.Name(f.bot.level))); float a0 = f.h.transform.eulerAngles.y + Random.Range(-35f, 35f); while (t < len && Go()) { float a = (a0 + 28f * t / len) * Mathf.Deg2Rad; Vector3 c = f.At + Vector3.up * 1.35f; Shoot(c + new Vector3(Mathf.Sin(a), 0.05f, Mathf.Cos(a)) * 2.4f, c, 42f); yield return null; }
    }
    static void Halt() { foreach (var f in Arena.All) if (f.h) f.h.Velocity = Vector3.zero; }
    // he walks with his side; the bots do it by themselves (ArenaBot)
    public static void Step(Player p) { if (!On || !p || p.body.Dead) return; Vector3 v = March && !Arena.Solo ? p.transform.forward * 1.35f : Vector3.zero; if (p.cc.enabled) p.cc.Move((v + Vector3.down * 2f) * Time.deltaTime); p.body.Velocity = v; p.body.Intent = v.magnitude; p.body.Grounded = true; p.body.Aiming = false; }

    // ---------- after ----------
    // last: who fell last, or who carried the flag home; by: who did it
    public static System.Collections.IEnumerator Ending(Arena.Fighter last, bool fell)
    {
        Start(); Vector3 c; if (last != null && last.h)
        {
            Slow = 0.22f; Cut(0.8f); Title(fell ? "LAST HIT" : "THE FLAG IS HOME", fell && last.by != null ? (last.by.Me ? "You" : last.by.name) + " got " + (last.Me ? "you" : last.name) + (last.with != null ? " with the " + last.with.name : " with a grenade") : last.Me ? "You carried it" : last.name + " carried it"); Vector3 d = fell && last.by != null ? last.At - last.by.At : last.h.transform.forward; float a0 = Mathf.Atan2(d.x, d.z) + 0.9f, len = 3.2f;
            while (t < len && Go()) { c = fell ? last.h.hips.position + Vector3.up * 0.25f : last.h.Center; float a = a0 + t * 0.42f, r = Mathf.Lerp(3.6f, 2.5f, S(len)); Shoot(c + new Vector3(Mathf.Sin(a) * r, Mathf.Lerp(0.9f, 1.5f, S(len)), Mathf.Cos(a) * r), c, 44f); yield return null; }
        }
        else { Cut(0.8f); Title("TIME", ""); t = Random.value * 60f; float till = Time.unscaledTime + 1.8f; while (Time.unscaledTime < till && Go()) { Circle(); yield return null; } }
        Slow = 1f; skip = false; since = Time.unscaledTime; yield return Winners();
    }
    // the best of those who won, and he among them if it was his side; a draw shows the best of all
    static System.Collections.IEnumerator Winners()
    {
        bool solo = Arena.Solo, draw = !solo && Arena.Score[0] == Arena.Score[1]; int team = Arena.Score[0] > Arena.Score[1] ? 0 : 1; Line(f => solo || draw || f.team == team); row.Sort((x, y) => x.caps != y.caps ? y.caps - x.caps : x.kills != y.kills ? y.kills - x.kills : x.deaths - y.deaths); if (row.Contains(Arena.Me) && row.IndexOf(Arena.Me) > 2) { row.Remove(Arena.Me); row.Insert(2, Arena.Me); } if (row.Count > 3) row.RemoveRange(3, row.Count - 3);
        var l = solo || draw || team == 0 ? Arena.Map.blue : Arena.Map.red; Vector3 mid = Vector3.zero; foreach (var q in l) mid += q; mid = ArenaMap.Ground(mid / l.Count); Vector3 fw = ArenaMap.O - mid; fw.y = 0f; fw = Vector3.forward * (fw.z >= 0f ? 1f : -1f); Vector3 rt = Vector3.Cross(Vector3.up, fw);
        Cards.Clear(); foreach (var f in Arena.All) if (f.h && !f.Me && !row.Contains(f)) f.h.gameObject.SetActive(false); bool here = row.Contains(Arena.Me); if (!here) Arena.Me.h.SetVisible(false); if (!here && Arena.Me.arms.model) Arena.Me.arms.model.gameObject.SetActive(false);
        for (int i = 0; i < row.Count; i++) { var f = row[i]; Vector3 q = ArenaMap.Ground(mid + rt * (i == 0 ? 0f : i == 1 ? -1.15f : 1.15f) - fw * (i == 0 ? 0f : 0.45f)); float yaw = Quaternion.LookRotation(fw).eulerAngles.y + (i == 1 ? 12f : i == 2 ? -12f : 0f); Arena.Stand(f, q, yaw); Cards.Add((f, (f.Me ? "You" : f.name) + "\n" + (Arena.Mode == ArenaMode.Flag && f.caps > 0 ? f.caps + (f.caps == 1 ? " flag, " : " flags, ") : "") + f.kills + (f.kills == 1 ? " kill" : " kills"))); }
        yield return null; Cut(1f); Title(draw || solo && Arena.Winner.StartsWith("A draw") ? "DRAW" : Arena.Won ? "VICTORY" : "DEFEAT", Arena.Winner); if (Arena.Won) Ui.SndOk(); float len = 5.2f;
        while (t < len && Go()) { float k = S(len), a = Mathf.Lerp(-0.42f, 0.30f, k), r = Mathf.Lerp(4.4f, 3.4f, k); Shoot(mid + (fw * Mathf.Cos(a) + rt * Mathf.Sin(a)) * r + Vector3.up * Mathf.Lerp(0.5f, 1.25f, k), mid + Vector3.up * 1.2f, 40f); yield return null; } held = true;
    }
}
