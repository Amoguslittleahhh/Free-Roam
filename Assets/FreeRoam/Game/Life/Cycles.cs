using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Whose the cycles are: those the player has bought (they stay where he leaves them, locked, are saved with the game and marked on the map), the shared ones in their yellow boxes, the ones chained up at racks by people who live here; the bicycle shops; the rules of the path.
public static class Cycles
{
    public class Own { public Cycle.Type type; public Color paint; public Vector3 at; public float yaw, charge = 1f; public bool folded; public Cycle c; public Cycle.Spec S => Cycle.Specs[(int)type]; public string Name => S.name.ToLowerInvariant(); }
    public static readonly List<Own> Mine = new List<Own>(); public const int MOST = 5;
    // a place to leave shared bicycles, or a rack; put up when the player comes near
    class Spot { public Place place; public bool rack, sought, ok; public Vector3 at, inw; public float yaw; public GameObject go; public readonly List<Cycle> bikes = new List<Cycle>(); public int want; public readonly List<Object> made = new List<Object>(); public float emptyT; }
    static readonly List<Spot> spots = new List<Spot>(); static readonly List<Cycle> litter = new List<Cycle>(); static Interact.Spot offer; static Cycle near; static float nearT, restT, lawT, boxT; static int lodAt;
    static Cycle hired; static float hiredAt, awayT; static int halves; static bool told, toldBox;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Mine.Clear(); spots.Clear(); litter.Clear(); offer = null; near = null; nearT = restT = lawT = boxT = 0f; lodAt = 0; hired = null; halves = 0; told = toldBox = false; roadT = pathT = walkT = 0f; warned = 0; fineT = 0f; carried = null; bagT = null; }

    // called once when the game starts, before the saved game is read
    public static void Init()
    {
        foreach (var p in Places.All) { if (p.block == null || p.secret) continue; if (p.kind == PlaceKind.Station || p.kind == PlaceKind.Mall || p.kind == PlaceKind.Library || p.kind == PlaceKind.Hawker || p.kind == PlaceKind.Hospital || p.kind == PlaceKind.Flats && p.id % 4 == 0 || p.kind == PlaceKind.Cycles) spots.Add(new Spot { place = p, want = 3 + p.id % 3 }); if (p.kind == PlaceKind.Hawker || p.kind == PlaceKind.School || p.kind == PlaceKind.Station || p.kind == PlaceKind.Flats && p.id % 3 == 1 || p.kind == PlaceKind.Condo && p.id % 2 == 0) spots.Add(new Spot { place = p, rack = true, want = 3 + p.id % 4 }); }
        spots.Add(new Spot { place = null, want = 4, at = City.PlayerStart });   // and one on the square where the game begins
        offer = new Interact.Spot { radius = 1.9f, text = Text, use = Use }; Interact.Finder(Find); SaveGame.Add("cycles", Keep, Restore);
        Cycle.Shop.Clear(); foreach (var t in Sold) { var S = Cycle.Specs[(int)t]; var k = t; Cycle.Shop.Add(new Cycle.Offer { type = t, name = S.name, note = S.note, price = S.price, cruise = S.cruise, top = S.top, buy = () => Hand(k) }); }
    }

    // ---------- E beside a cycle ----------
    static Interact.Spot Find(Player p)
    {
        if (p.car || Cycle.Mine || Interiors.Inside != null || Rides.In != null || p.body.Dead) return null; if (Time.unscaledTime >= nearT)
        { nearT = Time.unscaledTime + 0.2f; near = null; float bd = 1.9f * 1.9f; Vector3 me = p.transform.position; foreach (var c in Cycle.All) { if (!c || c.rider) continue; Vector3 d = c.transform.position - me; if (Mathf.Abs(d.y) > 1.6f) continue; d.y = 0f; float q = d.sqrMagnitude; if (q < bd) { bd = q; near = c; } } }
        if (!near || near.rider) return null; offer.at = near.transform.position; offer.at.y = p.transform.position.y; return offer;
    }
    static Own Of(Cycle c) { if (c) foreach (var o in Mine) if (o.c == c) return o; return null; }
    static string Text()
    {
        if (!near) return ""; var o = Of(near); if (near.Fallen) return "Pick up the " + near.Name.ToLowerInvariant(); if (o != null) return "Ride your " + o.Name + (near.Battery >= 0f ? ", battery " + Mathf.RoundToInt(near.Battery * 100f) + "%" : ""); if (near.S.type == Cycle.Type.Shared) return near == hired ? "Ride on, Kayuh " + near.number : "Unlock Kayuh " + near.number + ", $1 for 30 minutes"; return near.Locked ? "This one is locked" : "Take the " + near.Name.ToLowerInvariant();
    }
    static void Use(Player p) => Ride(p, near);
    static void Ride(Player p, Cycle c)
    {
        if (!c || c.rider) return; if (c.Fallen) { c.PickUp(); Synth.At(Synth.Thud(), c.transform.position, 0.3f, 1.5f); return; } if (carried != null) { Hud.Toast("Unfold and park your folding bicycle first (G)", Hud.Note.Info); return; }
        if (c.S.type == Cycle.Type.Shared && c != hired)
        {
            if (hired) { Hud.Toast("You still have Kayuh " + hired.number + ". Leave that one in a yellow box first", Hud.Note.Bad); return; } if (!Purse.Pay(100)) { Hud.Toast("The app wants $1 first", Hud.Note.Bad); return; } hired = c; hiredAt = Time.time; halves = 1; awayT = 0f; Synth.Play2D(Synth.Tinkle(), 0.35f); foreach (var s in spots) s.bikes.Remove(c);
            Hud.Toast("Unlocked. $1 for 30 minutes, another $1 after that. Give it back in a yellow box", Hud.Note.Good);
        }
        else if (c.Locked && Of(c) == null) { Synth.At(Synth.Click(), c.transform.position, 0.5f); Hud.Toast("It is locked to the rack, and it is not yours", Hud.Note.Info); return; } else if (c.Locked) Synth.At(Synth.Click(), c.transform.position + Vector3.up * 0.4f, 0.6f, 0.8f, 1f, 15f);
        litter.Remove(c); c.Board(p); near = null; nearT = 0f;
    }
    // F beside one that is nearer than any car (Player.TryEnter)
    public static bool TryRide(Player p, float carAt) { nearT = 0f; if (Find(p) == null || !near) return false; Vector3 d = near.transform.position - p.transform.position; d.y = 0f; if (d.magnitude > carAt) return false; Ride(p, near); return true; }

    // he has got off it
    public static void Left(Cycle c)
    {
        var o = Of(c); if (o != null) { c.Lock(true); o.at = c.transform.position; o.yaw = c.transform.eulerAngles.y; o.charge = c.Charge; Synth.At(Synth.Click(), c.transform.position + Vector3.up * 0.4f, 0.6f, 0.9f, 1f, 15f); if (!told) { told = true; Hud.Toast("Locked. Your " + o.Name + " waits here and is marked on the map", Hud.Note.Info); } SaveGame.Soon(); return; }
        if (c == hired) { var s = BoxAt(c.transform.position); if (s != null) Return(s); else if (!toldBox) { toldBox = true; Hud.Toast("Not a yellow box: the time goes on. The nearest one is " + NearestBox(c.transform.position), Hud.Note.Info); } return; } if (!litter.Contains(c)) litter.Add(c);
    }
    static Spot BoxAt(Vector3 p) { foreach (var s in spots) { if (s.rack || !s.ok) continue; Vector3 d = p - s.at; d.y = 0f; Vector3 al = Vector3.Cross(Vector3.up, s.inw); if (Mathf.Abs(Vector3.Dot(d, al)) < 2.4f && Mathf.Abs(Vector3.Dot(d, s.inw)) < 1.5f) return s; } return null; }
    static string NearestBox(Vector3 p) { Spot best = null; float bd = 1e9f; foreach (var s in spots) { if (s.rack) continue; if (!s.sought) Seek(s, p); if (!s.ok) continue; float d = (s.at - p).sqrMagnitude; if (d < bd) { bd = d; best = s; } } return best == null ? "at the next MRT station" : Mathf.RoundToInt(Mathf.Sqrt(bd) / 10f) * 10 + " m away" + (best.place != null ? ", by " + best.place.name : ""); }
    static void Return(Spot s)
    {
        var c = hired; hired = null; if (!c) return; c.Lock(true); if (s != null) { s.bikes.Add(c); Synth.Play2D(Synth.Tinkle(), 0.35f); int min = Mathf.Max(1, Mathf.RoundToInt((Time.time - hiredAt) / 60f)); Hud.Toast("Returned after " + min + (min == 1 ? " minute" : " minutes") + ". It cost $" + halves, Hud.Note.Good); } SaveGame.Soon();
    }
    static void Hire(Player p)
    {
        if (hired == null) { if (halves > 0 && !ReferenceEquals(hired, null)) { hired = null; halves = 0; } return; } int due = 1 + Mathf.FloorToInt((Time.time - hiredAt) / 1800f); if (due > halves) { halves = due; if (Purse.Pay(100)) Hud.Toast("Kayuh: the next 30 minutes, $1", Hud.Note.Info); else Bills.Court += 1; }
        if (Cycle.Mine == hired) { awayT = 0f; return; } if ((hired.transform.position - p.Where).sqrMagnitude < 70f * 70f && Interiors.Inside == null) return; awayT += 0.2f; if (awayT < 150f) return;   // left somewhere and forgotten: a van fetches it
        var c = hired; hired = null; litter.Add(c); c.Lock(true); Purse.PayBoth(5); Hud.Toast("Kayuh has fetched your bicycle. $5 for not using a yellow box", Hud.Note.Bad);
    }

    // ---------- the folding one ----------
    static Own carried; static GameObject bagT;
    public static bool Carrying => carried != null;
    public static void Fold(Cycle c, Player p)
    {
        var o = Of(c); if (o == null) return; o.charge = c.Charge; c.Leave(true); o.c = null; o.folded = true; Object.Destroy(c.gameObject); Pack(o, p); Synth.At(Synth.Thud(), p.transform.position, 0.3f, 1.6f); Hud.Toast("Folded. You carry it with you: by bus, by train, up the lift. G unfolds it", Hud.Note.Good);
    }
    static Mesh foldedMesh;
    static void Pack(Own o, Player p)
    {
        carried = o; var kit = CycleKit.Of(Cycle.Type.Fold); if (!foldedMesh) { var t = new Tin(); var n = kit.mid; Color k = Color.white; float w = 0.40f; Matrix4x4 M(Vector3 at, Quaternion q) => Matrix4x4.TRS(at, q, Vector3.one); t.Join(n.wheelR, M(new Vector3(-0.05f, kit.rear.y, 0f), Quaternion.identity)).Join(n.spokesR, M(new Vector3(-0.05f, kit.rear.y, 0f), Quaternion.identity)).Join(n.wheelF, M(new Vector3(0.07f, kit.front.y, 0.03f), Quaternion.identity)).Join(n.spokesF, M(new Vector3(0.07f, kit.front.y, 0.03f), Quaternion.identity)).Join(n.saddle, M(new Vector3(-0.02f, 0.62f, -0.10f), Quaternion.identity)); t.fine = 1f; t.Paint().Tube(t.Curve(5, new Vector3(-0.05f, 0.29f, -w * 0.4f), new Vector3(-0.02f, 0.44f, 0.02f), new Vector3(-0.045f, 0.52f, w * 0.55f)), 0.026f, 14); t.Tube(t.Curve(5, new Vector3(0.08f, 0.50f, w * 0.52f), new Vector3(0.03f, 0.43f, 0.12f), new Vector3(0.06f, 0.30f, -0.06f)), 0.026f, 14); t.Black().Tube(t.Curve(4, new Vector3(0.115f, 0.10f, -0.16f), new Vector3(0.115f, 0.36f, -0.05f), new Vector3(0.115f, 0.62f, 0.05f)), 0.017f, 12); t.Rubber().Rod(new Vector3(0.12f, 0.12f, -0.30f), new Vector3(0.12f, 0.08f, 0.02f), 0.015f, 12); t.Steel().Gear(new Vector3(-0.10f, 0.29f, -0.02f), 0.09f, 0.005f, 44, 0.0013f); foldedMesh = t.ToMesh("folded bicycle"); }
        if (bagT) Object.Destroy(bagT); bagT = GameKit.Render(p.transform, "folded bicycle", foldedMesh, Tin.Mat(o.paint), true); bagT.layer = Human.LAYER;
    }
    static void Carry(Player p)
    {
        if (carried == null) return; if (!bagT) Pack(carried, p); bool seen = !p.car && !p.body.Ragdolled && !p.body.Dead && !Cycle.Mine; if (bagT.activeSelf != seen) bagT.SetActive(seen); if (seen) { bagT.transform.localPosition = new Vector3(0.42f, 0.02f + 0.012f * Mathf.Abs(Mathf.Sin(Time.time * 6f)) * Mathf.Clamp01(p.body.Velocity.magnitude), 0.05f); bagT.transform.localRotation = Quaternion.Euler(0f, 0f, -6f); }
        var kb = UnityEngine.InputSystem.Keyboard.current; if (!seen || kb == null || !kb.gKey.wasPressedThisFrame || Hud.MenuOpen || Hud.Talking || Phone.Up) return; if (Interiors.Inside != null || Rides.In != null) { Hud.Toast("Outside, where there is room to ride", Hud.Note.Info); return; } Unfold(p);
    }
    static void Unfold(Player p)
    { var o = carried; carried = null; if (bagT) Object.Destroy(bagT); o.folded = false; o.at = p.transform.position + p.transform.right * 0.75f; o.yaw = p.transform.eulerAngles.y; Spawn(o); Synth.At(Synth.Click(), o.at, 0.6f, 0.7f); Hud.Hint("unfold", "E", "Ride", "G", "Fold it again while you sit on it"); }

    // ---------- shops ----------
    static readonly string[] tabs = { "Buy", "Yours", "Helmets and parts" };
    public static readonly Cycle.Type[] Sold = { Cycle.Type.Used, Cycle.Type.Kick, Cycle.Type.City, Cycle.Type.Fold, Cycle.Type.EScooter, Cycle.Type.Road, Cycle.Type.EBike, Cycle.Type.Moto };
    public static bool Helmet { get { var p = Player.I; return p && p.gear.worn.ContainsKey(Gear.Wear.Head); } }
    static int colour;
    public static void Shop(Place p, int tab = 0) { Hud.List(p.name, tab == 0 ? "Everything with two wheels. Every price includes lamp, bell and lock" : tab == 1 ? "Repairs while you wait, and what you own" : "For your head, and for the rest", () => tab == 0 ? Buyable(p) : tab == 1 ? Owned(p) : Parts()); Hud.Sections(tabs, tab, i => Shop(p, i)); }
    static List<Hud.Offer> Buyable(Place p)
    {
        var l = new List<Hud.Offer>(); if (Mine.Count >= MOST) l.Add(new Hud.Offer { name = "Five are enough", note = "Sell one first: the page Yours", icon = Ico.Info, enabled = false }); foreach (var t in Sold)
        {
            var S = Cycle.Specs[(int)t]; var c = S.paints[(colour + (int)t) % S.paints.Length]; string how = Mathf.RoundToInt(S.cruise) + " km/h" + (S.pedals && !S.motor && S.type != Cycle.Type.EBike ? ", sprint " + Mathf.RoundToInt(S.top) : S.type == Cycle.Type.Moto ? " in town, up to " + Mathf.RoundToInt(S.top) : "") + (S.range > 0f ? ", " + Mathf.RoundToInt(S.range / 1000f) + " km a charge" : "") + ", " + Mathf.RoundToInt(S.mass) + " kg"; var k = t;
            l.Add(new Hud.Offer { name = S.name, note = how + ". " + S.note, price = "$" + S.price.ToString("N0"), icon = Bike, tint = c.maxColorComponent < 0.2f ? new Color(0.32f, 0.33f, 0.36f) : Color.Lerp(c, Color.white, 0.25f), enabled = Mine.Count < MOST && Purse.Can(S.price * 100), pick = () => Buy(k, c, p) });
        }
        return l;
    }
    public static Ico Icon => Bike; static Ico Bike => Ico.Bike;
    public static Own Buy(Cycle.Type t, Color c, Place p)
    {
        var S = Cycle.Specs[(int)t]; if (Mine.Count >= MOST || !Purse.Pay(S.price * 100)) return null; colour++; var o = new Own { type = t, paint = c }; Park(p, out o.at, out o.yaw); Mine.Add(o); Spawn(o); Synth.Play2D(Synth.Tinkle(), 0.4f); Hud.Toast("It is yours. The " + o.Name + " stands outside the door", Hud.Note.Good); if (!Helmet && t != Cycle.Type.Kick) Hud.Hint("helmet", "", "On the road a helmet is the law. This shop has them, too"); SaveGame.Soon(); return o;
    }
    // one straight into his hands, wherever he is (creative mode: free, and one of his five)
    public static Own Hand(Cycle.Type t)
    {
        var p = Player.I; var S = Cycle.Specs[(int)t]; if (!p || Interiors.Inside != null || Rides.In != null) { Hud.Toast("Go out to the street first", Hud.Note.Bad); return null; } if (Mine.Count >= MOST) { var old = Mine.Find(x => x != carried && (!x.c || !x.c.rider)); if (!Creative.On || old == null) { Hud.Toast("Five are enough. Sell one at a bicycle shop first", Hud.Note.Bad); return null; } if (old.c) { Cycle.All.Remove(old.c); Object.Destroy(old.c.gameObject); } Mine.Remove(old); }
        if (!Creative.On && !Purse.Pay(S.price * 100)) return null; var o = new Own { type = t, paint = S.paints[colour++ % S.paints.Length], yaw = p.Yaw }; Vector3 fw = Quaternion.Euler(0f, p.Yaw, 0f) * Vector3.forward, rt = Quaternion.Euler(0f, p.Yaw, 0f) * Vector3.right; o.at = p.Where + rt * 1.0f; foreach (var d in new[] { rt, -rt, fw * 1.6f, -fw * 1.6f }) { Vector3 q = p.Where + d; if (Physics.CheckBox(q + Vector3.up * 0.8f, new Vector3(0.2f, 0.45f, 0.85f), Quaternion.Euler(0f, p.Yaw, 0f), 1 << 0, QueryTriggerInteraction.Ignore)) continue; o.at = q; break; } Mine.Add(o); Spawn(o); Hud.Toast("Your " + o.Name + " stands beside you. E: ride", Hud.Note.Good); return o;
    }
    static List<Hud.Offer> Owned(Place p)
    {
        var l = new List<Hud.Offer>(); if (Mine.Count == 0) l.Add(new Hud.Offer { name = "Nothing yet", note = "What you buy here is listed on this page: fetch it, charge it, sell it.", icon = Ico.Info, enabled = false }); foreach (var m in Mine)
        {
            var o = m; if (Cycle.Mine && Cycle.Mine == o.c) continue; bool here = !o.folded && (At(o) - p.door).sqrMagnitude < 25f * 25f; if (!here) l.Add(new Hud.Offer { name = "Fetch your " + o.Name, note = o.folded ? "You carry it with you" : "It stands at " + Nav.Street(At(o)) + ". The van brings it to this door", price = "$5", icon = Bike, enabled = !o.folded && Purse.Can(500), pick = () => { if (!Purse.Pay(500)) return; if (o.c) { Cycle.All.Remove(o.c); Object.Destroy(o.c.gameObject); o.c = null; } Park(p, out o.at, out o.yaw); Spawn(o); Hud.Toast("Your " + o.Name + " stands outside", Hud.Note.Good); } });
            if (o.S.range > 0f && Charge(o) < 0.97f) l.Add(new Hud.Offer { name = "Charge your " + o.Name, note = "Battery " + Mathf.RoundToInt(Charge(o) * 100f) + "%. Quick charger, a coffee while you wait", price = "$2", icon = Ico.Flame, enabled = here && Purse.Can(200), pick = () => { if (!Purse.Pay(200)) return; o.charge = 1f; if (o.c) o.c.Charge = 1f; Days.Skip(0.5f); } });
            int worth = Mathf.RoundToInt(o.S.price * 0.5f); l.Add(new Hud.Offer { name = "Sell your " + o.Name, note = here || o.folded ? "Half of what it cost" : "Bring it here first", price = "+$" + worth.ToString("N0"), icon = Ico.Cash, tint = Ui.Green, enabled = here || o.folded, pick = () => { if (o == carried) { carried = null; if (bagT) Object.Destroy(bagT); } if (o.c) { Cycle.All.Remove(o.c); Object.Destroy(o.c.gameObject); } Mine.Remove(o); Player.I.Money += worth; SaveGame.Soon(); } });
        }
        return l;
    }
    static List<Hud.Offer> Parts()
    {
        var l = new List<Hud.Offer>(); var g = Player.I.gear; foreach (var id in new[] { "bikehelmet", "kneeguards", "padtrousers" }) { var a = Gear.Make(id); if (a == null) continue; bool has = false; foreach (var w in g.worn.Values) has |= w.id == id; foreach (var w in g.spare) has |= w.id == id; l.Add(new Hud.Offer { name = a.name, note = has ? "You have one" : a.note, price = has ? null : "$" + a.price, icon = a.where == Gear.Wear.Head ? Ico.Helmet : Ico.Legs, enabled = !has && Purse.Can(a.price * 100), pick = () => { if (!Purse.Pay(a.price * 100)) return; if (!g.worn.ContainsKey(a.where)) g.worn[a.where] = a; else g.spare.Add(a); g.Changed(); } }); }
        return l;
    }
    static Vector3 At(Own o) => o.c ? o.c.transform.position : o.at; static float Charge(Own o) => o.c ? o.c.Charge : o.charge;
    // a free spot on the pavement before a door
    static void Park(Place p, out Vector3 at, out float yaw)
    {
        Vector3 al = Vector3.Cross(Vector3.up, p.outward); yaw = Quaternion.LookRotation(al).eulerAngles.y; at = p.door + p.outward * 1.2f; for (int i = 0; i < 28; i++) { Vector3 q = p.door + p.outward * (0.9f + 0.75f * (i % 4)) + al * ((i / 4 + 1) / 2 * 2.1f * ((i / 4 & 1) == 0 ? 1f : -1f)); q.y = Peds.Flat(q).y; bool free = !City.InsideBuilding(q, 0.3f) && City.BlockAt(q.x, q.z) != null; foreach (var c in Cycle.All) if (c && (c.transform.position - q).sqrMagnitude < 1.6f) free = false; if (free && !Physics.CheckBox(q + Vector3.up * 0.75f, new Vector3(0.28f, 0.45f, 0.95f), Quaternion.Euler(0f, yaw, 0f), 1 << 0, QueryTriggerInteraction.Ignore)) { at = q; return; } } at = Peds.Flat(at);
    }
    static void Spawn(Own o) { if (o.c) return; o.at.y = Mathf.Max(o.at.y, Peds.Flat(o.at).y); if (Physics.Raycast(o.at + Vector3.up * 0.7f, Vector3.down, out var h, 2.5f, 1 << 0, QueryTriggerInteraction.Ignore) && h.rigidbody == null) o.at.y = h.point.y; o.c = Cycle.Create(Traffic.Root, o.type, o.at, o.yaw, o.paint); o.c.Charge = o.charge; o.c.Lock(true); }

    // ---------- the map ----------
    static bool Hits(Player p) { if (!CycleRiders.Meet(Cycle.Mine, out float hard)) return false; if (hard > 3f) Cycle.Mine.Crash(Cycle.Mine.transform.forward * Cycle.Mine.Speed * 0.6f, Vector3.up * 0.3f, hard * 0.6f); return true; }
    public static void Marks(System.Action<Vector3, bool> add) { foreach (var o in Mine) if (!o.folded && (Cycle.Mine == null || o.c != Cycle.Mine)) add(At(o), true); if (hired && Cycle.Mine != hired) add(hired.transform.position, true); if (hired) foreach (var s in spots) if (!s.rack && s.ok) add(s.at, false); }

    // ---------- saving ----------
    static string Keep()
    {
        var s = new System.Text.StringBuilder(); s.Append(City.P.ToString(CultureInfo.InvariantCulture)); foreach (var o in Mine) { Vector3 at = At(o); s.Append('\n').Append(SaveGame.Row(o.type.ToString(), o.paint.r, o.paint.g, o.paint.b, at.x, at.y, at.z, o.c ? o.c.transform.eulerAngles.y : o.yaw, Charge(o), o.folded ? 1 : 0)); } return s.ToString();
    }
    static void Restore(string t)
    {
        foreach (var o in Mine) if (o.c) { Cycle.All.Remove(o.c); Object.Destroy(o.c.gameObject); } Mine.Clear(); carried = null; if (bagT) Object.Destroy(bagT); var lines = t.Split('\n'); float was = SaveGame.F(SaveGame.Cells(lines[0]), 0, City.P), k = was > 1f ? City.P / was : 1f; for (int i = 1; i < lines.Length && Mine.Count < MOST; i++)
        {
            var f = SaveGame.Cells(lines[i]); if (!System.Enum.TryParse<Cycle.Type>(SaveGame.S(f, 0), out var ty) || !System.Enum.IsDefined(typeof(Cycle.Type), ty) || ty == Cycle.Type.Shared) continue; var o = new Own { type = ty, paint = new Color(SaveGame.F(f, 1, 0.4f), SaveGame.F(f, 2, 0.4f), SaveGame.F(f, 3, 0.4f)), at = new Vector3(SaveGame.F(f, 4) * k, Mathf.Clamp(SaveGame.F(f, 5, 0.15f), -1f, 60f), SaveGame.F(f, 6) * k), yaw = SaveGame.F(f, 7), charge = Mathf.Clamp01(SaveGame.F(f, 8, 1f)), folded = SaveGame.I(f, 9) == 1 && ty == Cycle.Type.Fold };
            if (Mathf.Abs(o.at.x) > City.HALF + 12f || Mathf.Abs(o.at.z) > City.HALF + 12f) o.at = City.PlayerStart; if (o.folded) { if (carried != null) o.folded = false; else carried = o; } Mine.Add(o);
        }
    }

    // ---------- every frame ----------
    public static void Tick(Player p)
    {
        using var span = Hitch.Span("cycles"); Vector3 me = p.Where; float now = Time.time, dt = Time.deltaTime; Carry(p); CycleRiders.Tick(p, dt); var cam = GameKit.Cam; Vector3 eye = cam ? cam.transform.position : me;
        for (int n = Mathf.Min(6, Cycle.All.Count); n > 0; n--) { lodAt = (lodAt + 1) % Cycle.All.Count; var c = Cycle.All[lodAt]; if (!c) { Cycle.All.RemoveAt(lodAt); if (Cycle.All.Count == 0) break; lodAt %= Cycle.All.Count; continue; } float d = Vector3.Distance(c.transform.position, eye) / Mathf.Max(1f, p.Zoom); c.Show(c == Cycle.Mine ? 0f : d, d > 130f); }
        if (Cycle.Mine && !Hits(p)) Ahead(p, dt); if (now < restT) return; float step = 0.2f; restT = now + step; foreach (var c in Cycle.All) if (c && !c.rider) c.Rest(step); Hire(p); Law(p, step);
        // what he owns stands where he left it
        foreach (var o in Mine) { if (o.folded) continue; float d2 = (At(o) - me).sqrMagnitude; if (o.c) { if (o.c.rider) continue; o.at = o.c.transform.position; o.yaw = o.c.transform.eulerAngles.y; o.charge = o.c.Charge; if (d2 > 190f * 190f) { Cycle.All.Remove(o.c); Object.Destroy(o.c.gameObject); o.c = null; } else if (o.S.range > 0f && Homes.Mine.Real && (Homes.Mine.place.door - o.at).sqrMagnitude < 45f * 45f) o.c.Charge = Mathf.Min(1f, o.c.Charge + step / 240f); } else if (d2 < 160f * 160f && Budget.Free) { Spawn(o); break; } }
        for (int i = litter.Count - 1; i >= 0; i--) { var c = litter[i]; if (!c) { litter.RemoveAt(i); continue; } if (!c.rider && (c.transform.position - me).sqrMagnitude > 90f * 90f) { litter.RemoveAt(i); Cycle.All.Remove(c); Object.Destroy(c.gameObject); } }
        Boxes(me);
    }
    public static void Litter(Cycle c) { if (c && !litter.Contains(c)) litter.Add(c); }

    // the bell: whoever walks ahead steps aside
    static float rangAt = -9f; public static void Rang(Cycle c) { rangAt = Time.time; }
    static void Ahead(Player p, float dt)
    {
        var c = Cycle.Mine; if (Time.time - rangAt > 1.8f) return; Vector3 fw = c.transform.forward; foreach (var h in Peds.People) { if (!h || h.Seated || h.Dead || h.Ragdolled || !h.Walker) continue; Vector3 d = h.transform.position - c.Place; float a = Vector3.Dot(d, fw), s = Vector3.Dot(d, c.transform.right); if (a < 0.5f || a > 9f || Mathf.Abs(s) > 1f) continue; h.Walker.Shove(c.transform.right * (s >= 0f ? 1f : -1f) * 1.3f * dt); }
    }

    // ---------- the rules, kept gently ----------
    static float roadT, pathT, walkT, fineT; static int warned;
    static void Law(Player p, float dt)
    {
        var c = Cycle.Mine; if (!c || Creative.On) { roadT = pathT = walkT = 0f; return; } bool ped = City.BlockAt(c.Place.x, c.Place.z) != null, moving = c.Kmh > 6f;
        roadT = c.OnRoadway && !c.OnPath && !Helmet && moving ? roadT + dt : Mathf.Max(0f, roadT - dt * 0.5f); walkT = c.S.Device && ped && !c.OnPath && c.Kmh > 11f ? walkT + dt : Mathf.Max(0f, walkT - dt); pathT = c.S.type == Cycle.Type.EScooter && c.OnRoadway && !c.OnPath && moving || c.S.type == Cycle.Type.Moto && ped && moving ? pathT + dt : Mathf.Max(0f, pathT - dt);
        string what = roadT > 10f ? "On the road you need a helmet" : pathT > 7f ? c.S.type == Cycle.Type.Moto ? "A motorcycle belongs on the road" : "E-scooters are for cycle paths, not for the road" : walkT > 7f ? "On the footpath 10 km/h is the limit, and motors stay off it" : null; if (what == null) return; roadT = pathT = walkT = 0f;
        if (warned == 0 || !Officer(c.Place) || Time.time < fineT) { if (Time.time > lawT) { lawT = Time.time + 75f; Hud.Toast(what, Hud.Note.Info); warned++; } return; } fineT = Time.time + 240f; int fine = c.S.type == Cycle.Type.Moto ? 60 : 30; Purse.PayBoth(Mathf.Min(fine, Purse.Both)); Hud.Toast(what + ". An officer writes a ticket: $" + fine, Hud.Note.Police);
    }
    static bool Officer(Vector3 at) { foreach (var h in Peds.People) if (h && h.IsCop && !h.Dead && !h.Seated && (h.transform.position - at).sqrMagnitude < 32f * 32f) return true; return false; }

    // ---------- yellow boxes and racks ----------
    static int spotAt;
    static void Boxes(Vector3 me)
    {
        for (int n = Mathf.Min(8, spots.Count); n > 0; n--)
        {
            spotAt = (spotAt + 1) % spots.Count; var s = spots[spotAt]; Vector3 q = s.sought ? s.at : s.place != null ? s.place.door : s.at; float d2 = (q - me).sqrMagnitude; if (d2 > 125f * 125f) { if (s.go) Clear(s); continue; } if (d2 > 95f * 95f) continue; if (!s.sought) Seek(s, me); if (!s.ok) continue; if (!s.go) { if (Budget.Free) { Raise(s); Budget.Use(); } continue; } if (s.rack) continue;
            s.bikes.RemoveAll(c => !c); if (s.bikes.Count < s.want && Budget.Free && (s.emptyT < Time.time && (s.go && Time.time - boxT > 0.2f)) && (s.bikes.Count == 0 && s.emptyT == 0f || s.emptyT == 0f || d2 > 50f * 50f)) { boxT = Time.time; int slot = Slot(s); if (slot < 0) continue; Vector3 al = Vector3.Cross(Vector3.up, s.inw); var c = Cycle.Create(Traffic.Root, Cycle.Type.Shared, s.at + al * (-1.4f + slot * 0.70f) + s.inw * Random.Range(-0.04f, 0.04f), s.yaw + Random.Range(-4f, 4f) + (slot % 2) * 180f); c.Lock(true); s.bikes.Add(c); } else if (s.bikes.Count >= s.want) s.emptyT = Time.time + 60f;
        }
    }
    static int Slot(Spot s) { Vector3 al = Vector3.Cross(Vector3.up, s.inw); for (int i = 0; i < 5; i++) { Vector3 q = s.at + al * (-1.4f + i * 0.70f); bool free = true; foreach (var c in Cycle.All) if (c && (c.transform.position - q).sqrMagnitude < 0.30f * 0.30f) free = false; if (free) return i; } return -1; }
    static void Clear(Spot s) { foreach (var c in s.bikes) if (c && !c.rider && c != hired) { Cycle.All.Remove(c); Object.Destroy(c.gameObject); } s.bikes.Clear(); foreach (var o in s.made) if (o) Object.Destroy(o); s.made.Clear(); Object.Destroy(s.go); s.go = null; s.emptyT = 0f; }
    // a clear stretch of the green strip near the door: between trees, lamps and shelters
    static void Seek(Spot s, Vector3 me)
    {
        s.sought = true; Vector3 to = s.place != null ? s.place.door : s.at; var b = s.place != null ? s.place.block : City.BlockNear(to); if (b == null) return; int best = -1; float bd = 1e9f; Vector3 found = Vector3.zero; for (int side = 0; side < 4; side++) for (float x = 11f; x <= 37f; x += 0.5f)
        {
            Vector3 q = City.SidewalkEdge(b, side, x, 1.12f); float d = (q - to).sqrMagnitude + (s.rack ? 60f : 0f); if (d >= bd) continue; bool taken = false; foreach (var o in spots) if (o != s && o.ok && (o.at - q).sqrMagnitude < 5.6f * 5.6f) { taken = true; break; } if (taken) continue; Vector3 inw = side == 0 ? Vector3.forward : side == 1 ? Vector3.left : side == 2 ? Vector3.back : Vector3.right; if (Physics.CheckBox(q + Vector3.up * 0.85f, new Vector3(2.15f, 0.55f, 0.95f), Quaternion.LookRotation(inw), 1 << 0, QueryTriggerInteraction.Ignore)) continue; if (Physics.CheckBox(q + Vector3.up * 0.55f + inw * -1.6f, new Vector3(1.0f, 0.2f, 0.4f), Quaternion.LookRotation(inw), 1 << 0, QueryTriggerInteraction.Ignore)) continue; bd = d; best = side; found = q; s.inw = inw;
        }
        if (best < 0) return; best = 0; s.at = found; Vector3 i2 = City.BlockAt(found.x, found.z) is City.Block k ? Inw(k, found) : s.inw; s.inw = i2; s.yaw = Quaternion.LookRotation(i2).eulerAngles.y; s.ok = true;
    }
    static Vector3 Inw(City.Block b, Vector3 p) { float w = p.x - b.x0, e = b.x1 - p.x, o = p.z - b.z0, n = b.z1 - p.z, m = Mathf.Min(Mathf.Min(w, e), Mathf.Min(o, n)); return m == o ? Vector3.forward : m == e ? Vector3.left : m == n ? Vector3.back : Vector3.right; }
    static void Raise(Spot s)
    {
        s.go = new GameObject(s.rack ? "bicycle rack" : "yellow box"); s.go.transform.SetParent(Game.Root, false); var at = Matrix4x4.TRS(s.at, Quaternion.LookRotation(s.inw), Vector3.one); var kit = new Kit { at = at }; Color yellow = new Color(0.93f, 0.68f, 0.05f), steel = new Color(0.66f, 0.68f, 0.69f); const float Y = 0.013f;
        if (!s.rack)
        {
            var lines = new GameKit.MB(); void Flat(float x0, float z0, float x1, float z1) { Vector3 P(float x, float z) => at.MultiplyPoint3x4(new Vector3(x, Y, z)); lines.Quad(P(x0, z0), P(x0, z1), P(x1, z1), P(x1, z0), Vector3.up, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } const float W = 1.95f, D = 0.93f, T = 0.055f; Flat(-W, -D, W, -D + T * 2f); Flat(-W, D - T * 2f, W, D); Flat(-W, -D, -W + T * 2f, D); Flat(W - T * 2f, -D, W, D); void Bar(Vector2 a, Vector2 b) { Vector2 d = (b - a).normalized * 0.018f, n = new Vector2(-d.y, d.x); Vector3 P(Vector2 q) => at.MultiplyPoint3x4(new Vector3(q.x, Y, q.y)); lines.Quad(P(a - d - n), P(a - d + n), P(b + d + n), P(b + d - n), Vector3.up, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f, c = (i + 1) * Mathf.PI / 8f; Vector2 m = new Vector2(e * 0.30f, -0.48f); Bar(m + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.17f, m + new Vector2(Mathf.Cos(c), Mathf.Sin(c)) * 0.17f); } Vector2 r = new Vector2(-0.30f, -0.48f), f = new Vector2(0.30f, -0.48f), bb = new Vector2(-0.04f, -0.48f), st = new Vector2(-0.12f, -0.22f), hd = new Vector2(0.20f, -0.20f); Bar(r, bb); Bar(r, st); Bar(st, bb); Bar(st, hd); Bar(hd, bb); Bar(hd, f); Bar(st, st + new Vector2(-0.02f, 0.05f)); Bar(hd, hd + new Vector2(-0.03f, 0.08f)); Bar(st + new Vector2(-0.07f, 0.05f), st + new Vector2(0.05f, 0.05f)); Bar(hd + new Vector2(-0.03f, 0.08f), hd + new Vector2(0.06f, 0.08f));
            var pm = Kit.Plain(lines, "yellow box"); s.made.Add(pm); GameKit.Render(s.go.transform, "lines", pm, GameKit.Mat(yellow * 0.9f, 0.22f, key: "cycle box"), false);
            // the board with the code to scan
            Vector3 pole = new Vector3(-W + 0.10f, 0f, -D + 0.16f); kit.Of(steel, 0.75f).Rod(pole, pole + Vector3.up * 1.72f, 0.024f, 12); kit.Of(new Color(0.05f, 0.50f, 0.45f), 0.75f).Box(pole.x - 0.02f, 1.02f, pole.z - 0.205f, pole.x + 0.02f, 1.68f, pole.z + 0.205f); var txt = new GameKit.MB(); foreach (float e in new[] { -1f, 1f })
            {
                Vector3 n = at.MultiplyVector(new Vector3(e, 0f, 0f)), right = Vector3.Cross(Vector3.up, -n) * 1f, face = at.MultiplyPoint3x4(new Vector3(pole.x + e * 0.0225f, 0f, pole.z)); CityArt.Write(txt, "KAYUH", CityArt.YELLOW, face + Vector3.up * 1.60f, right, n, 0.066f, 0.36f, 0.36f); CityArt.Write(txt, "PARK HERE", CityArt.WHITE, face + Vector3.up * 1.085f, right, n, 0.034f, 0.36f, 0.36f); kit.at = Matrix4x4.identity; kit.Of(Color.white, 0.7f); Vector3 up = Vector3.up; void Cell(float x, float y, float w, Color k) { kit.Of(k, 0.7f); Vector3 c = face + right * x + up * (1.335f + y) + n * 0.0008f * (k.r > 0.5f ? 0f : 1f); Vector3 a = right * w * 0.5f, b2 = up * w * 0.5f; kit.Face(c - a - b2, c - a + b2, c + a + b2, c + a - b2); } Cell(0f, 0f, 0.33f, new Color(0.95f, 0.95f, 0.95f)); var g = new System.Random(412); const int N = 17; float u = 0.29f / N; for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) { bool eye1 = i < 5 && j < 5 || i < 5 && j > N - 6 || i > N - 6 && j > N - 6; int ei = i > N - 6 ? i - N + 5 : i, ej = j > N - 6 ? j - N + 5 : j; bool dark = eye1 ? ei == 0 || ei == 4 || ej == 0 || ej == 4 || ei == 2 && ej == 2 : g.NextDouble() < 0.48; if (dark) Cell((i - (N - 1) * 0.5f) * u, (j - (N - 1) * 0.5f) * u, u, new Color(0.03f, 0.03f, 0.03f)); } kit.at = at;
            }
            Kit.Emit(txt, s.go.transform, "letters", CityArt.Letters(false), s.made); GameKit.Solid(s.go.transform, Vector3.zero, Vector3.zero).enabled = false; var post = new GameObject("post"); post.transform.SetParent(s.go.transform, false); var cap = post.AddComponent<CapsuleCollider>(); cap.center = at.MultiplyPoint3x4(pole + Vector3.up * 0.86f); cap.height = 1.72f; cap.radius = 0.05f;
        }
        else
        {   // five stainless hoops, and the bicycles of people who live or eat here
            var tin = new Tin { at = at }; tin.Of(new Color(0.74f, 0.75f, 0.76f), 0.80f, 1f); var rnd = new System.Random(s.place.id * 31 + 7); for (int i = 0; i < 5; i++) { float x = -1.7f + i * 0.85f; tin.Tube(tin.Curve(6, new Vector3(x, 0f, -0.36f), new Vector3(x, 0.55f, -0.36f), new Vector3(x, 0.76f, -0.27f), new Vector3(x, 0.80f, 0f), new Vector3(x, 0.76f, 0.27f), new Vector3(x, 0.55f, 0.36f), new Vector3(x, 0f, 0.36f)), 0.024f, 12); foreach (float z in new[] { -0.36f, 0.36f }) tin.Turn(new Vector3(x, 0f, z), Vector3.up, 14, true, new Vector2(0.055f, 0f), new Vector2(0.055f, 0.007f), new Vector2(0.024f, 0.007f)); } tin.at = Matrix4x4.identity;
            var kinds = new[] { Cycle.Type.Used, Cycle.Type.City, Cycle.Type.Used, Cycle.Type.Fold, Cycle.Type.City, Cycle.Type.Road }; Color[] coats = { new Color(0.48f, 0.13f, 0.11f), new Color(0.14f, 0.22f, 0.36f), new Color(0.16f, 0.32f, 0.24f), new Color(0.62f, 0.63f, 0.62f), new Color(0.12f, 0.12f, 0.13f), new Color(0.70f, 0.42f, 0.10f), new Color(0.42f, 0.55f, 0.62f) };
            for (int i = 0; i < Mathf.Min(5, s.want); i++) { var k = kinds[rnd.Next(kinds.Length)]; bool turned = rnd.Next(2) == 0; var m = at * Matrix4x4.TRS(new Vector3(-1.7f + i * 0.85f + 0.13f * (turned ? -1f : 1f), 0f, (float)rnd.NextDouble() * 0.10f - 0.05f), Quaternion.Euler(0f, turned ? 180f : 0f, 0f), Vector3.one); CycleKit.Of(k).Stand(tin, m, coats[rnd.Next(coats.Length)], (float)rnd.NextDouble() * 50f - 25f, 4f, true); }
            var mesh = tin.ToMesh("rack"); s.made.Add(mesh); GameKit.Render(s.go.transform, "rack", mesh, Tin.Mat(Color.white), true); var solid = new GameObject("solid"); solid.transform.SetParent(s.go.transform, false); solid.transform.SetPositionAndRotation(s.at, Quaternion.LookRotation(s.inw)); var bx = solid.AddComponent<BoxCollider>(); bx.center = new Vector3(0f, 0.45f, 0f); bx.size = new Vector3(3.7f, 0.9f, 1.3f);
        }
        if (kit.Count > 0) kit.Emit(s.go.transform, "board", s.made, false);
    }
}
