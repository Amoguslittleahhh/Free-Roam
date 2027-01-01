using System.Collections.Generic;
using UnityEngine;

// The shooting lane in the dealers' cellars: a paper target on a rail that runs to 7, 12 or 17 metres. Every hit is counted in rings, and after a string it says how wide the group is and which way it lies, so that one learns what a gun (and the hand that holds it) really does.
public static class Range
{
    static readonly float[] far = { 7f, 12f, 17f }; const float RING = 0.025f;   // ten rings of 2.5 cm
    static Vector3 line, ahead, right; static bool set; static Place owner; static Transform target, paper; static BoxCollider box; static int pick; static float at, lastHit, run; static readonly List<Vector2> hits = new List<Vector2>(); static int points; static bool told = true; static Mesh face, hole;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { set = false; owner = null; target = paper = null; box = null; pick = 0; hits.Clear(); face = hole = null; told = true; }

    // from the room's builder: where one stands, and the way one shoots
    public static void Set(Place p, Vector3 stand, Vector3 dir) { set = true; owner = p; line = stand; ahead = dir.normalized; right = Vector3.Cross(Vector3.up, ahead); pick = 0; }
    public static bool Here => set && Interiors.Inside != null && Interiors.Inside == owner;
    public static string Text() => "Target at " + Mathf.RoundToInt(far[pick]) + " m: new paper, next distance";
    public static void Next(Player p) { pick = (pick + 1) % far.Length; Fresh(); Synth.Play2D(Synth.Click(), 0.5f); Hud.Toast("Target runs to " + Mathf.RoundToInt(far[pick]) + " m. Ten rings of 2.5 cm"); }
    static void Fresh() { hits.Clear(); points = 0; told = true; if (!target) return; for (int i = paper.childCount - 1; i >= 0; i--) Object.Destroy(paper.GetChild(i).gameObject); }

    public static void Tick()
    {
        if (!Here) { if (target) { Object.Destroy(target.gameObject); target = null; } return; } if (!target) Build();
        float want = far[pick]; at = Mathf.MoveTowards(at, want, Time.deltaTime * 6f); float sway = Mathf.Sin(Time.time * 7f) * 0.03f * Mathf.Clamp01(Mathf.Abs(want - at)); target.SetPositionAndRotation(line + ahead * at + right * sway, Quaternion.LookRotation(-ahead));
        if (!told && Time.time - lastHit > 2.6f) { told = true; if (hits.Count >= 2) Say(); }
    }
    // the string so far
    static void Say()
    {
        Vector2 mid = Vector2.zero; foreach (var h in hits) mid += h; mid /= hits.Count; float wide = 0f; for (int i = 0; i < hits.Count; i++) for (int j = i + 1; j < hits.Count; j++) wide = Mathf.Max(wide, (hits[i] - hits[j]).magnitude); string off = mid.magnitude < 0.012f ? "centred" : (Mathf.Abs(mid.y) > 0.008f ? Cm(Mathf.Abs(mid.y)) + (mid.y > 0f ? " high" : " low") : "") + (Mathf.Abs(mid.x) > 0.008f ? (Mathf.Abs(mid.y) > 0.008f ? ", " : "") + Cm(Mathf.Abs(mid.x)) + (mid.x > 0f ? " right" : " left") : "");
        float moa = wide / far[pick] * 3438f; Hud.Toast(hits.Count + " hits, " + points + " of " + hits.Count * 10 + " points. Group " + Cm(wide) + " (" + Mathf.RoundToInt(moa) + " MOA), " + off, points >= hits.Count * 8 ? Hud.Note.Good : Hud.Note.Info);
    }
    static string Cm(float m) => (m * 100f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " cm";

    // a bullet has struck something (Weapons): true when it was the paper, which stops nothing but is counted
    public static bool Took(RaycastHit h)
    {
        if (!box || h.collider != box) return false; Vector3 l = target.InverseTransformPoint(h.point); var q = new Vector2(-l.x, l.y); float r = q.magnitude; int ring = r > RING * 10f ? 0 : 10 - Mathf.Min(9, Mathf.FloorToInt(r / RING)); hits.Add(q); points += ring; lastHit = Time.time; told = false;
        if (!hole) { var k = new GameKit.MB(); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f, b = a + Mathf.PI / 4f; k.Quad(Vector3.zero, new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 0.0052f, new Vector3(Mathf.Cos(b), Mathf.Sin(b)) * 0.0052f, Vector3.zero, Vector3.forward, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); } hole = Kit.Plain(k, "paper hole"); }
        var g = GameKit.Render(paper, "hole", hole, GameKit.Mat(new Color(0.02f, 0.02f, 0.02f), 0.1f, key: "paper hole"), false).transform; g.localPosition = new Vector3(l.x, l.y, 0.0275f + 0.0002f * hits.Count); Synth.At(Synth.Click(), h.point, 0.25f, 0.6f); if (ring == 10) Hud.Toast("Ten!", Hud.Note.Good); return true;
    }

    static void Build()
    {
        target = new GameObject("target").transform; target.SetParent(Game.Root, false); paper = new GameObject("paper").transform; paper.SetParent(target, false); at = far[pick];
        if (!face)
        {   // seen from +z: paper, rings (white outside, black from the seventh ring in), the lines between them, a clip and the trolley on its rail
            var k = new Kit(); Color white = new Color(0.88f, 0.86f, 0.80f), black = new Color(0.05f, 0.05f, 0.05f); k.Of(white, 0.35f).Box(-0.28f, -0.34f, -0.002f, 0.28f, 0.34f, 0f); void Disc(Color c, float r, float z) { k.Of(c, 0.35f); const int N = 40; for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2f / N, b = (i + 1) * Mathf.PI * 2f / N; k.Face(new Vector3(0f, 0f, z), new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z), new Vector3(Mathf.Cos((a + b) * 0.5f) * r, Mathf.Sin((a + b) * 0.5f) * r, z), new Vector3(Mathf.Cos(b) * r, Mathf.Sin(b) * r, z)); } }
            for (int i = 10; i > 0; i--) { bool dark = i <= 4; float z = 0.001f + (10 - i) * 0.0024f; Disc(dark ? white * 0.8f : black, i * RING, z); Disc(dark ? black : white, i * RING - 0.0012f, z + 0.0012f); } Disc(white * 0.9f, 0.004f, 0.026f);
            k.Of(Kit.Steel, 0.6f).Box(-0.30f, 0.335f, -0.008f, 0.30f, 0.360f, 0.006f); k.Box(-0.015f, 0.36f, -0.006f, 0.015f, 0.62f, 0.006f); k.Of(Kit.Dark, 0.4f).Box(-0.07f, 0.60f, -0.05f, 0.07f, 0.67f, 0.05f); face = k.ToMesh("target");
        }
        GameKit.Render(target, "face", face, CityArt.Paint(), false); box = target.gameObject.AddComponent<BoxCollider>(); box.center = Vector3.zero; box.size = new Vector3(0.56f, 0.68f, 0.006f); Fresh();
    }
}
