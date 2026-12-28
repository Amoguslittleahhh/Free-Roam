using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Work in one place. A shift at the stall or in the parcel hub is a small game of quick reading and the right number key; the litter round goes round the block.
public class RushGame
{
    public const int SHOWN = 4, KEYS = 5; public static bool On { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { On = false; }
    public class Ticket { public string head, text; public readonly List<int> want = new List<int>(); public float left, life; }
    public string title; public string[] keys; public float length, left; public int served, missed, wrong, streak, best; public readonly List<Ticket> line = new List<Ticket>(); public System.Func<float, Ticket> order; public bool inTurn;   // order: makes the next one (0..1: how far the shift has gone); inTurn: only the first in the line can be served
    public System.Action<Ticket> changed; public float gapFrom = 3f, gapTo = 1.5f, lifeFrom = 9f, lifeTo = 6f; float next = 0.8f; bool dirty = true;
    public void Start() { left = length; On = true; Hud.RushDraw(this); }
    public void Stop() { On = false; Hud.RushDraw(null); }
    public float Skill => served + missed + wrong == 0 ? 0f : served / (float)(served + missed + wrong);
    // false when the shift is over
    public bool Tick(float dt)
    {
        left -= dt; float t = 1f - Mathf.Clamp01(left / length); next -= dt; if (next <= 0f && line.Count < SHOWN && left > 3f) { next = Mathf.Lerp(gapFrom, gapTo, t); var o = order(t); o.life = o.left = Mathf.Lerp(lifeFrom, lifeTo, t); line.Add(o); dirty = true; }
        for (int i = line.Count - 1; i >= 0; i--) { if (inTurn && i > 0) continue; var o = line[i]; o.left -= dt; if (o.left > 0f) continue; line.RemoveAt(i); missed++; streak = 0; dirty = true; Ui.SndDeny(); }
        var kb = Keyboard.current; if (kb != null) for (int k = 0; k < keys.Length; k++) if (kb[(Key)((int)Key.Digit1 + k)].wasPressedThisFrame) Press(k);
        if (dirty) { dirty = false; Hud.RushDraw(this); } Hud.RushBars(this); return left > 0f;
    }
    void Press(int k)
    {
        dirty = true; for (int i = 0; i < line.Count; i++)
        {
            if (inTurn && i > 0) break; var o = line[i]; if (!o.want.Remove(k)) continue; if (o.want.Count > 0) { changed?.Invoke(o); Ui.SndMove(); return; } line.RemoveAt(i); served++; streak++; best = Mathf.Max(best, streak); Ui.SndOk(); return;
        }
        wrong++; streak = 0; Ui.SndDeny(); if (inTurn && line.Count > 0) { line.RemoveAt(0); }
    }
}

// two hours at a counter: he goes there, stands at it, and works; what he served is paid at the end
public abstract class ShiftJob : Job
{
    protected Place place; protected RushGame game; Interact.Spot spot; protected float again;
    protected abstract PlaceKind[] Kinds { get; } protected abstract RushGame Make(); protected abstract string Prompt { get; } protected abstract float Each { get; }   // Each: dollars for one thing done
    Vector3 At => Jobs.Counter(place);
    public override bool Begin(Player p) { place = Jobs.Nearest(Jobs.Me(p), Kinds); if (place == null) { Hud.Toast("Nobody near you needs a hand", Hud.Note.Bad); return false; } Ready(); return true; }
    void Ready() { spot = Use(At, Jobs.Reach(place), Prompt, Go); Jobs.Guide(At); }
    void Go(Player p)
    {
        if (game != null) return; if (p.gear.hunger < 0.06f) { Hud.Toast("Not on an empty stomach. Eat something first", Hud.Note.Bad); return; } Drop(spot); if (p.arms.Cur != null && !p.arms.Cur.d.melee) p.Equip(0); Phone.Close(); Hud.EndTalk(); Jobs.Guide(null); game = Make(); game.Start();
    }
    public override void Tick(Player p, float dt)
    {
        if (game == null) return; bool gone = (p.transform.position - At).sqrMagnitude > 7f * 7f || p.car || p.body.Ragdolled || Crime.Stars > 0; if (!gone && game.Tick(dt)) return; Done(p, gone);
    }
    void Done(Player p, bool gone)
    {
        var g = game; game = null; g.Stop(); if (g.served == 0) { Jobs.Stop(gone ? "You walked off. No pay" : "Nothing done, nothing paid"); return; } float k = g.Skill, bonus = !gone && k > 0.95f && g.served > 10 ? 8f : 0f; Jobs.Pay(kind, g.served * Each + bonus, gone ? 0.1f : k, g.served + " done" + (bonus > 0f ? ", no mistakes" : ""));
        if (gone) { Jobs.Stop("You left in the middle of the shift"); return; } Hud.Fade(() => { Days.Skip(2f); p.gear.hunger = Mathf.Max(0f, p.gear.hunger - 0.05f); }); if (Jobs.Now == this) Ready();
    }
    public override void Arrested(Player p) => Jobs.Stop();
    public override string Goal(Player p) => game != null ? null : (place.door - Jobs.Me(p)).sqrMagnitude < 200f ? Prompt + ", or end the job on your phone" : Prompt + " at " + place.name + ", " + Nav.Street(place.door);
    public override void End(bool well) { if (game != null) { game.Stop(); game = null; } }
}

public class StallJob : ShiftJob
{
    static readonly string[] menu = { "Chicken rice", "Laksa", "Prata", "Satay", "Fish soup", "Mee goreng", "Nasi lemak", "Briyani", "Kopi", "Teh tarik", "Lime juice", "Sugar cane" };
    protected override PlaceKind[] Kinds => new[] { PlaceKind.Hawker }; protected override string Prompt => "Start a shift at the stall"; protected override float Each => 1.15f;
    protected override RushGame Make()
    {
        var pick = new List<string>(); while (pick.Count < 5) { string s = pick.Count < 3 ? menu[Random.Range(0, 8)] : menu[Random.Range(8, 12)]; if (!pick.Contains(s)) pick.Add(s); } int lv = kind.Level; var g = new RushGame { title = place.name, keys = pick.ToArray(), length = 70f, gapFrom = 3.1f - lv * 0.12f, gapTo = 1.55f - lv * 0.07f, lifeFrom = 9.5f - lv * 0.3f, lifeTo = 7f - lv * 0.25f };
        string Text(RushGame.Ticket t) { string s = ""; foreach (int k in t.want) s += (s == "" ? "" : " + ") + pick[k]; return s; } g.changed = t => t.text = Text(t);
        g.order = at => { var t = new RushGame.Ticket { head = Jobs.Name() }; int n = Random.value < at * (0.35f + lv * 0.06f) ? 2 : 1; while (t.want.Count < n) { int k = Random.Range(0, 5); if (!t.want.Contains(k)) t.want.Add(k); } t.text = Text(t); return t; }; Hud.Hint("stall", "1+to+5", "Serve the dish with this number", "", "Whoever waits longest is served first"); return g;
    }
}

public class SortJob : ShiftJob
{
    protected override PlaceKind[] Kinds => new[] { PlaceKind.Depot, PlaceKind.Mall, PlaceKind.Outfitter }; protected override string Prompt => "Start a shift in the parcel hub"; protected override float Each => 0.7f;
    protected override RushGame Make()
    {   // the block number says which estate it is: 401 to 499 is Westmere, and so on, as on the real boards
        var est = new List<City.Area>(); foreach (var a in City.Areas) if (a.look == City.Look.Estate) est.Add(a); while (est.Count > 4) est.RemoveAt(Random.Range(0, est.Count)); est.Sort((a, b) => a.firstNo.CompareTo(b.firstNo)); var keys = new List<string>(); foreach (var a in est) keys.Add("Blk " + a.firstNo / 100 + "xx " + a.name); keys.Add("Fragile"); int lv = kind.Level, last = keys.Count - 1;
        var g = new RushGame { title = "Parcel hub, " + place.name, keys = keys.ToArray(), length = 70f, inTurn = true, gapFrom = 1.5f, gapTo = 0.9f, lifeFrom = 4.6f - lv * 0.2f, lifeTo = 3f - lv * 0.15f };
        g.order = at => { int k = Random.Range(0, last); bool soft = Random.value < 0.18f; var a = est[k]; var t = new RushGame.Ticket { head = soft ? "FRAGILE" : new[] { "Books", "Shoes", "A lamp", "Clothes", "Tea", "A toy", "Tools" }[Random.Range(0, 7)], text = "Blk " + (a.firstNo / 100 * 100 + Random.Range(1, 60)) + " #" + Random.Range(2, 16).ToString("00") + "-" + (100 + Random.Range(0, 6) * 2) }; t.want.Add(soft ? last : k); return t; }; Hud.Hint("sort", "1+to+5", "Send the first parcel down this chute", "", "Anything marked fragile goes down the last one"); return g;
    }
}

// Eight things on the pavements round about, a clock, and a bag.
public class CleanJob : Job
{
    class Bit { public Transform t; public Vector3 at; } readonly List<Bit> bits = new List<Bit>(); int total; float left, wait; Bit near; Interact.Spot spot; int found; static Mesh[] shapes;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { shapes = null; }
    public override bool Begin(Player p) => Next(p);
    bool Next(Player p)
    {
        Sweep(); Vector3 me = Jobs.Me(p); var here = City.BlockAt(me.x, me.z); int ci = here != null ? here.i : Mathf.Clamp(Mathf.FloorToInt((me.x + City.HALF) / City.P), 0, City.N - 1), cj = here != null ? here.j : Mathf.Clamp(Mathf.FloorToInt((me.z + City.HALF) / City.P), 0, City.N - 1); total = 8 + kind.Level; found = 0;
        for (int tries = 0; tries < 160 && bits.Count < total; tries++)
        {
            int i = Mathf.Clamp(ci + Random.Range(-1, 2), 0, City.N - 1), j = Mathf.Clamp(cj + Random.Range(-1, 2), 0, City.N - 1); var b = City.Blocks[i, j]; if (b.kind == City.Kind.Camp) continue; Vector3 at = City.SidewalkEdge(b, Random.Range(0, 4), Random.Range(3f, City.BLOCK - 3f), Random.Range(0.6f, 2.9f)); at.y = City.KERB; if (City.InsideBuilding(at, 0.5f) || (at - me).sqrMagnitude < 16f) continue; bool close = false; foreach (var o in bits) close |= (o.at - at).sqrMagnitude < 36f; if (close) continue; bits.Add(new Bit { at = at, t = Litter(at, Random.Range(0, 4)) });
        }
        if (bits.Count < 4) { Hud.Toast("It is clean here already. Try another street", Hud.Note.Bad); return false; } total = bits.Count; left = 34f + total * 12.5f; spot = Use(bits[0].at, 1.7f, () => "Pick it up", Take, () => near != null); Point(p); return true;
    }
    static Transform Litter(Vector3 at, int k)
    {
        shapes ??= new Mesh[4]; if (!shapes[k]) { var m = new GameKit.MB(); if (k == 0) m.Cylinder(new Vector3(-0.06f, 0.034f, 0f), new Vector3(0.06f, 0.034f, 0f), 0.033f, 0.033f, 10); else if (k == 1) m.Cylinder(new Vector3(-0.055f, 0.04f, 0f), new Vector3(0.055f, 0.04f, 0f), 0.028f, 0.04f, 10); else if (k == 2) m.Sphere(new Vector3(0f, 0.05f, 0f), new Vector3(0.13f, 0.055f, 0.10f), 7); else m.Box(new Vector3(-0.10f, 0f, -0.07f), new Vector3(0.10f, 0.05f, 0.07f)); shapes[k] = m.ToMesh("litter" + k); }
        var mat = k == 0 ? GameKit.Mat(new Color(0.72f, 0.12f, 0.10f), 0.6f, 0.6f, key: "litter0") : k == 1 ? GameKit.Mat(new Color(0.88f, 0.86f, 0.80f), 0.15f, key: "litter1") : k == 2 ? GameKit.Mat(new Color(0.90f, 0.35f, 0.20f), 0.35f, key: "litter2") : GameKit.Mat(new Color(0.62f, 0.48f, 0.30f), 0.1f, key: "litter3"); var t = GameKit.Render(Game.Root, "litter", shapes[k], mat).transform; t.SetPositionAndRotation(at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)); return t;
    }
    void Point(Player p) { Vector3 me = Jobs.Me(p); near = null; float bd = float.MaxValue; foreach (var b in bits) { float d = (b.at - me).sqrMagnitude; if (d < bd) { bd = d; near = b; } } if (near != null) { spot.at = near.at; Beacons.Show(0, near.at); } }
    float lookT;
    void Take(Player p)
    {
        Point(p); if (near == null) return; bits.Remove(near); if (near.t) Object.Destroy(near.t.gameObject); found++; Synth.Play2D(Synth.Noise("cloth", 0.30f, 1f, 1800f), 0.3f); near = null; if (bits.Count > 0) { Point(p); return; } float k = Mathf.Clamp01(left / (34f + total * 12.5f) * 2f); Jobs.Pay(kind, total * 2.6f + 14f * k, 0.5f + k * 0.5f, "The street is clean"); Beacons.Show(0, null); wait = 5f;
    }
    public override void Tick(Player p, float dt)
    {
        if (wait > 0f) { wait -= dt; if (wait <= 0f && !Next(p)) Jobs.Stop("The round is finished", true); return; } if (Time.time > lookT) { lookT = Time.time + 0.4f; Point(p); }
        left -= dt; if (left > 0f) return; if (found > 0) Jobs.Pay(kind, found * 2f, found / (float)total * 0.7f, found + " of " + total + " picked up"); Jobs.Stop("The lorry could not wait any longer");
    }
    public override string Goal(Player p) => wait > 0f ? "The next street is on its way" : "Pick up the litter: " + found + " of " + total + ". " + Jobs.Clock(left);
    public override float Progress => wait > 0f ? -1f : found / (float)Mathf.Max(1, total);
    void Sweep() { foreach (var b in bits) if (b.t) Object.Destroy(b.t.gameObject); bits.Clear(); near = null; Drop(spot); spot = null; }
    public override void End(bool well) => Sweep();
}
