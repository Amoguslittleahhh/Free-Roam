using System.Collections.Generic;
using UnityEngine;

// Bringing things: hot food to a lift lobby (or up to the door), papers between offices on foot, parcels by van.

// One order after the other until he ends it. The clock starts when the food is in the bag: a tip for hot food, less pay for cold, nothing for what has been shaken to bits.
public class FoodJob : Job
{
    class Order { public Address who; public string name, dish; public float par, pay; public bool done; public Interact.Spot lobby, door; }
    public override Human.Thing Carry => bagged && Due() != null ? Human.Thing.Bag : Human.Thing.None;
    Place from; readonly List<Order> orders = new List<Order>(); bool bagged; float clock, wait, care, idle, knockAt; Interact.Spot counter; Place last;
    static readonly string[] hot = { "chicken rice", "laksa", "nasi lemak", "char kway teow", "hokkien mee", "satay", "fish soup", "mee goreng", "briyani", "carrot cake", "wanton mee" }, cold = { "a bag of groceries", "milk and bread", "bento boxes", "drinks and crisps" };
    public override bool Begin(Player p) => Next(p);
    bool Next(Player p)
    {
        Clear(); orders.Clear(); bagged = false; clock = idle = 0f; care = 1f; Vector3 me = Jobs.Me(p); from = Jobs.Pick(me, 0f, 260f, last, PlaceKind.Hawker, PlaceKind.Hawker, PlaceKind.Mall, PlaceKind.Convenience); if (from == null) { Hud.Toast("No kitchen near you has an order. Try closer to the middle of town", Hud.Note.Bad); return false; } last = from;
        int n = kind.Level >= 4 && Random.value < 0.4f ? 3 : kind.Level >= 2 && Random.value < 0.5f ? 2 : 1; float far = 330f + kind.Level * 60f; Vector3 at = from.door; float par = 0f; for (int i = 0; i < n; i++)
        {
            var q = Jobs.Pick(at, i == 0 ? 120f : 40f, i == 0 ? far : 220f, from, PlaceKind.Flats, PlaceKind.Flats, PlaceKind.Condo, PlaceKind.Office); if (q == null || orders.Exists(o => o.who.place == q)) continue; float g = Jobs.Grid(at, q.door); par += 35f + g / 3.3f; at = q.door;
            orders.Add(new Order { who = Jobs.Flat(q), name = Jobs.Name(), dish = from.kind == PlaceKind.Convenience ? cold[Random.Range(0, cold.Length)] : hot[Random.Range(0, hot.Length)], par = par, pay = 13f + 0.055f * g });
        }
        if (orders.Count == 0) { Hud.Toast("No orders just now", Hud.Note.Bad); return false; } counter = Use(Jobs.Counter(from), Jobs.Reach(from), "Collect the order: " + What(), Bag); Jobs.Guide(Jobs.Counter(from)); return true;
    }
    string What() { if (orders.Count == 1) return orders[0].dish + " for " + orders[0].name; return orders.Count + " orders"; }
    void Bag(Player p)
    {
        if (bagged) return; bagged = true; clock = 0f; Drop(counter); counter = null; Synth.Play2D(Synth.Noise("cloth", 0.30f, 1f, 1800f), 0.4f); foreach (var o in orders)
        {
            var k = o; k.lobby = Use(Jobs.Counter(k.who.place), Jobs.Reach(k.who.place), "Hand over " + k.dish + " for " + Unit(k), q => Give(q, k, false)); k.door = Use(Vector3.zero, 2.4f, () => "Ring at " + k.who.Unit + ": " + k.dish, q => Give(q, k, true), () => Jobs.Upstairs(k.who));
        }
        Lead();
    }
    static string Unit(Order o) => o.who.place.kind == PlaceKind.Office ? o.name : o.who.Unit;
    Order Due() { foreach (var o in orders) if (!o.done) return o; return null; }
    void Lead() { var o = Due(); if (o != null) Jobs.Guide(Jobs.Counter(o.who.place)); }
    void Give(Player p, Order o, bool up)
    {
        if (o.done) return; o.done = true; Drop(o.lobby); Drop(o.door); float left = 1f - clock / o.par, how = Mathf.Clamp01(left * 2.2f) * care, pay = o.pay * (left < -0.5f ? 0.35f : left < 0f ? 0.65f : 1f) * Mathf.Lerp(0.5f, 1f, care) + o.pay * 0.55f * how + (up ? 5f : 0f);
        Synth.At(Synth.Tinkle(), p.transform.position, 0.3f, 0.6f); Hud.Talk(null, o.name, care < 0.5f ? "What happened to this? Never mind. Give it here." : left < 0f ? "It is cold. But at least it is here." : up ? "All the way to the door! Thank you." : how > 0.7f ? "Still steaming. You are quick!" : "Thank you. Keep the change."); Jobs.Pay(kind, pay, left < 0f ? 0.2f : 0.3f + 0.7f * how, "Delivered"); if (Due() == null) { wait = 4f; Jobs.Guide(null); } else Lead();
    }
    public override void Tick(Player p, float dt)
    {
        if (wait > 0f) { wait -= dt; if (wait <= 0f && !Next(p)) Jobs.Stop("No more orders near you"); return; }
        if (!bagged) { idle += dt; if (idle > 420f) { Jobs.Blame(kind); Jobs.Stop("The order went to somebody else"); } return; }
        clock += dt; if (Jobs.Knocked(p, ref knockAt)) { care = Mathf.Max(0f, care - 0.3f); Hud.Toast(care > 0.5f ? "Careful with the food" : "Half of it is on the floor of the bag", Hud.Note.Bad); }
        var o = Due(); if (o == null) return; if (o.door != null && Interiors.Inside == o.who.place) o.door.at = p.transform.position; if (clock > o.par * 2.2f) { Jobs.Blame(kind); foreach (var q in orders) { Drop(q.lobby); Drop(q.door); q.done = true; } Hud.Toast(o.name + " has cancelled the order", Hud.Note.Bad); wait = 4f; Jobs.Guide(null); }
    }
    public override string Goal(Player p)
    {
        if (wait > 0f) return "Waiting for the next order"; if (!bagged) return "Collect " + What() + " at " + from.name + ", " + Nav.Street(from.door); var o = Due(); if (o == null) return null; float left = o.par - clock;
        return "Bring " + o.dish + " to " + o.who.place.name + " " + Unit(o) + ", " + Nav.Street(o.who.place.door) + ". " + (left >= 0f ? "Hot for " + Jobs.Clock(left) : "It is getting cold");
    }
    public override float Progress { get { var o = bagged && wait <= 0f ? Due() : null; return o != null ? Mathf.Clamp01(1f - clock / o.par) : -1f; } }
}

// Papers from one office to another. On foot: that is what the customer pays for.
public class RunnerJob : Job
{
    static readonly PlaceKind[] desks = { PlaceKind.Office, PlaceKind.Office, PlaceKind.Bank, PlaceKind.Hotel, PlaceKind.Library, PlaceKind.School, PlaceKind.Hospital };
    static readonly string[] papers = { "a contract", "building plans", "exam papers", "a signed offer", "X-ray pictures", "tickets", "blood samples", "a sealed bid" };
    public override Human.Thing Carry => has ? Human.Thing.Bag : Human.Thing.None;
    Place a, b; string what; bool has; float clock, par, wait, idle, pay; bool rode; Interact.Spot spot;
    public override bool Begin(Player p) => Next(p);
    bool Next(Player p)
    {
        Clear(); Vector3 me = Jobs.Me(p); a = Jobs.Pick(me, 0f, 240f, b, desks); if (a == null) { Hud.Toast("No office near you has anything to send", Hud.Note.Bad); return false; } b = Jobs.Pick(a.door, 200f, 420f + kind.Level * 50f, a, desks); if (b == null) return false; has = rode = false; clock = idle = 0f; float g = Jobs.Grid(a.door, b.door); par = 14f + g / 4.1f; pay = 14f + 0.075f * g; what = papers[Random.Range(0, papers.Length)];
        spot = Use(Jobs.Counter(a), Jobs.Reach(a), "Collect " + what + " for " + b.name, q => { if (has) return; has = true; Drop(spot); Synth.Play2D(Synth.Noise("cloth", 0.30f, 1f, 1800f), 0.4f); spot = Use(Jobs.Counter(b), Jobs.Reach(b), "Hand over " + what, Give); Jobs.Guide(Jobs.Counter(b)); Hud.Hint("runner", "Shift", "Sprint", "Ctrl", "Walk to get your breath back"); }); Jobs.Guide(Jobs.Counter(a)); return true;
    }
    void Give(Player p)
    {
        if (!has || wait > 0f) return; Drop(spot); float left = 1f - clock / par, how = Mathf.Clamp01(left * 3f); if (rode) Hud.Toast("They saw you get out of a car: half the pay", Hud.Note.Bad); Jobs.Pay(kind, (pay * (left < 0f ? 0.5f : 1f) + pay * 0.7f * how) * (rode ? 0.5f : 1f), rode || left < 0f ? 0.2f : 0.5f + how * 0.5f, left < 0f ? "Late, but there" : how > 0.6f ? "Fast as the wind" : "In time"); wait = 4f; Jobs.Guide(null);
    }
    public override void Tick(Player p, float dt)
    {
        if (wait > 0f) { wait -= dt; if (wait <= 0f && !Next(p)) Jobs.Stop("Nothing more to carry near you"); return; } if (!has) { idle += dt; if (idle > 420f) Jobs.Stop("Somebody else has taken it"); return; }
        clock += dt; if (!rode && (p.car && p.car.rb && p.car.rb.linearVelocity.sqrMagnitude > 9f || Rides.In)) { rode = true; Hud.Toast("On foot, the contract says. This will cost you", Hud.Note.Bad); } if (clock > par * 2f) { Jobs.Blame(kind); Jobs.Stop("Too late: they have sent it again with somebody else"); }
    }
    public override string Goal(Player p) => wait > 0f ? "Waiting for the next errand" : !has ? "Collect " + what + " at " + a.name + ", " + Nav.Street(a.door) : "Run to " + b.name + ", " + Nav.Street(b.door) + ". " + (clock < par ? Jobs.Clock(par - clock) : "Overdue");
    public override float Progress => has && wait <= 0f ? Mathf.Clamp01(1f - clock / par) : -1f;
}

// A van with parcels: drive up, take one out at the back, carry it to the door.
public class ParcelJob : Job
{
    public override Human.Thing Carry => hand ? Human.Thing.Parcel : Human.Thing.None;
    class Stop { public Address who; public string name; } readonly List<Stop> stops = new List<Stop>(); int at; bool hand; float clock, par, away; Vehicle van; Interact.Spot back, door; float pay; string plate;
    public override bool Begin(Player p)
    {
        Vector3 me = Jobs.Me(p); if (!Garage.Kerb(me, out var kerb, out float yaw)) { Hud.Toast("There is no room at the kerb here for the van. Try the next street", Hud.Note.Bad); return false; }
        int n = 4 + kind.Level / 2; Vector3 from = kerb; Place last = null; for (int i = 0; i < n; i++) { var q = Jobs.Pick(from, 110f, 400f, last, PlaceKind.Flats, PlaceKind.Flats, PlaceKind.Condo, PlaceKind.Office, PlaceKind.Clothes, PlaceKind.Hotel, PlaceKind.School); if (q == null || stops.Exists(s => s.who.place == q)) continue; float g = Jobs.Grid(from, q.door); par += 48f + g / 7f; pay += 9f + 0.018f * g; stops.Add(new Stop { who = Jobs.Flat(q), name = Jobs.Name() }); from = q.door; last = q; }
        if (stops.Count < 2) return false; van = Vehicle.Create(Traffic.Root, Vehicle.Type.Van, kerb, yaw, new Color(0.93f, 0.93f, 0.90f)); van.Keep = true; van.handbrake = true; van.brake = 1f; plate = Garage.Plate(van); par += 25f;
        back = Use(new Vector3(0f, 0.4f, -(van.S.L * 0.5f + 0.55f)), 1.9f, () => "Take parcel " + (at + 1) + " of " + stops.Count + ", for " + stops[Mathf.Min(at, stops.Count - 1)].name, Fetch, () => van && !hand && at < stops.Count && Near(45f) && van.rb.linearVelocity.sqrMagnitude < 1f, van.transform); Jobs.Guide(kerb); return true;
    }
    bool Near(float r) { Vector3 d = van.transform.position - stops[at].who.place.door; d.y = 0f; return d.sqrMagnitude < r * r; }
    static string To(Stop s) => s.who.place.kind == PlaceKind.Flats || s.who.place.kind == PlaceKind.Condo ? s.who.ToString() : s.who.place.name;
    void Fetch(Player p) { if (hand || at >= stops.Count) return; hand = true; Synth.Play2D(Synth.Thud(), 0.4f); var s = stops[at]; door = Use(Jobs.Counter(s.who.place), Jobs.Reach(s.who.place), "Leave the parcel for " + s.name, Leave); Jobs.Guide(Jobs.Counter(s.who.place)); }
    void Leave(Player p)
    {
        if (!hand) return; hand = false; Drop(door); at++; Synth.Play2D(Synth.Thud(), 0.5f); if (at < stops.Count) { Hud.Toast("Parcel " + at + " of " + stops.Count + " delivered", Hud.Note.Good); Jobs.Guide(Jobs.Counter(stops[at].who.place)); return; }
        float left = 1f - clock / par, whole = van ? Mathf.Clamp01((van.Health - 300f) / 650f) : 0f, how = Mathf.Clamp01(0.4f + left * 1.6f) * whole; Jobs.Pay(kind, pay * (0.55f + 0.45f * whole) * (left > 0f ? 1f + left * 0.8f : 0.8f), how, "Round finished"); Jobs.Stop("The next driver takes over the van", true);
    }
    public override void Tick(Player p, float dt)
    {
        if (!van || van.Wrecked) { Jobs.Blame(kind, 2); Jobs.Stop("The van is lost, and the parcels with it"); return; } clock += dt; if (p.car == van && hand) { hand = false; Drop(door); }   // the parcel comes along again
        float d = (van.transform.position - Jobs.Me(p)).magnitude; away = p.car != van && d > 160f ? away + dt : 0f; if (away > 90f) { Jobs.Blame(kind); Jobs.Stop("The company has fetched its van"); return; } if (clock > par * 2.5f) { Jobs.Blame(kind); Jobs.Stop("The depot has closed. The round is off"); }
        bool lead = p.car != van && !hand && !Near(45f); if (lead != leading) { leading = lead; Jobs.Guide(lead ? van.transform.position : Jobs.Counter(stops[Mathf.Min(at, stops.Count - 1)].who.place)); }
    }
    bool leading = true;
    public override string Goal(Player p)
    {
        if (at >= stops.Count || !van) return null; var s = stops[at]; string t = clock < par ? ". " + Jobs.Clock(par - clock) : ". Late"; if (hand) return "Carry the parcel to " + To(s) + t; if (p.car != van && (van.transform.position - Jobs.Me(p)).sqrMagnitude > 45f * 45f || p.car != van && !Near(45f)) return "Get in the white van, " + plate + t; if (p.car == van && !Near(45f)) return "Drive to " + To(s) + ", " + Nav.Street(s.who.place.door) + t; return p.car == van ? "Park here and get out" + t : "Take parcel " + (at + 1) + " of " + stops.Count + " out at the back of the van" + t;
    }
    public override float Progress => at / (float)Mathf.Max(1, stops.Count);
    public override void End(bool well) { if (van) van.Keep = false; }
}
