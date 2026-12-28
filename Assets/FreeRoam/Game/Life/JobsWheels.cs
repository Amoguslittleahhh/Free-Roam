using UnityEngine;

// Work at the wheel: a taxi and a bus of the company (their rules live in Taxis.cs and Buses.cs, this adds goal line, bonus and reputation), and other people's cars.
public class TaxiWork : Job
{
    int rides, earned; float took;
    public override bool Begin(Player p) { if (!TaxiJob.Start()) { Hud.Toast("There is no room at the kerb here for a taxi. Try the next street", Hud.Note.Bad); return false; } rides = earned = 0; if (TaxiJob.Cab && p.car != TaxiJob.Cab) Jobs.Guide(TaxiJob.Cab.transform.position); return true; }
    public override void Tick(Player p, float dt)
    {
        if (!seated && p.car && p.car == TaxiJob.Cab) { seated = true; Jobs.Guide(null); } took += dt;
        if (TaxiJob.Rides > rides) { rides = TaxiJob.Rides; int got = TaxiJob.Earned - earned; earned = TaxiJob.Earned; Jobs.Pay(kind, 11f + Mathf.Min(8f, got * 0.4f), took < 150f ? 0.9f : 0.5f, "Company bonus"); took = 0f; }
        if (!TaxiJob.Active) Jobs.Stop(rides > 0 ? "End of the shift: " + rides + (rides == 1 ? " passenger" : " passengers") : "End of the shift", rides > 0);
    }
    bool seated;
    public override string Goal(Player p) => string.IsNullOrEmpty(TaxiJob.Status) ? null : TaxiJob.Status; public override float Progress => TaxiJob.Progress; public override void End(bool well) => TaxiJob.Stop();
}

public class BusWork : Job
{
    public override bool Begin(Player p) { if (!BusJob.Start(5 + kind.Level)) { Hud.Toast("No bus is free near you just now. Try again at a bus stop", Hud.Note.Bad); return false; } paid = false; return true; }
    bool paid = true;
    void Settle() { if (paid) return; paid = true; int d = BusJob.Earned; if (d > 0) Jobs.Pay(kind, d, d > 60 ? 0.9f : 0.5f, "Pay for the shift"); }
    public override void Tick(Player p, float dt) { if (BusJob.Active) return; Settle(); Jobs.Stop(); }
    public override string Goal(Player p) => string.IsNullOrEmpty(BusJob.Status) ? null : BusJob.Status; public override float Progress => BusJob.Progress; public override void End(bool well) { BusJob.Stop(); Settle(); }
}

// taking a car somewhere and handing it over at the kerb: the end of the car return and of the cars to order
public abstract class CarJob : Job
{
    protected Vehicle car; protected Vector3 kerb, lane; protected string where; protected bool over;
    protected void Aim(Vector3 door, string name) { WayTo.Kerb(door, out kerb, out lane, out _); where = name; }
    protected bool There(Player p) { if (!car || p.car != car || over) return false; Vector3 d = car.transform.position - kerb; d.y = 0f; return d.sqrMagnitude < 13f * 13f; }
    protected bool Standing => car && car.rb && car.rb.linearVelocity.sqrMagnitude < 0.6f;
    protected float Whole => car ? Mathf.Clamp01(car.Health / 1000f) : 0f;
    // the car disappears into the yard, he stands on the pavement
    protected void HandOver(System.Action then)
    {
        over = true; var c = car; Vector3 at = kerb + City.KeepSide(lane) * 1.6f; at.y = City.KERB + 0.05f; Hud.Fade(() => { var p = Player.I; if (p && c && p.car == c) p.MoveTo(at, Quaternion.LookRotation(-City.KeepSide(lane)).eulerAngles.y); if (c) { if (Hud.LastCar == c) Hud.LastCar = null; Object.Destroy(c.gameObject); } if (Jobs.Now == this) then(); });
    }
}

// A customer has left the car somewhere and wants it in the workshop (or the other way round).
public class ValetJob : CarJob
{
    float clock, par, pay, away, last = 1000f; bool sat; string plate, from;
    static readonly PlaceKind[] left = { PlaceKind.Hotel, PlaceKind.Mall, PlaceKind.Condo, PlaceKind.Office, PlaceKind.Hawker };
    public override bool Begin(Player p)
    {
        Vector3 me = Jobs.Me(p); Place a = null; Vector3 at = default; float yaw = 0f; for (int i = 0; i < 6 && a == null; i++) { var q = Jobs.Pick(me, 0f, 260f + i * 60f, null, left); if (q != null && Garage.Kerb(q.door, out at, out yaw)) a = q; } if (a == null) { Hud.Toast("No car to fetch near you", Hud.Note.Bad); return false; }
        var b = Jobs.Pick(a.door, 260f, 800f, a, PlaceKind.Workshop); if (b == null) return false; int lv = kind.Level; var t = lv >= 3 && Random.value < 0.4f ? Vehicle.Type.Sports : new[] { Vehicle.Type.Hatch, Vehicle.Type.Sedan, Vehicle.Type.SUV, Vehicle.Type.Van }[Random.Range(0, 4)];
        car = Vehicle.Create(Traffic.Root, t, at, yaw); car.Keep = true; car.Park(); plate = Garage.Plate(car); from = a.name; Aim(b.counter, b.name); float g = Jobs.Grid(at, kerb); par = 45f + g / 8.5f; pay = 24f + 0.045f * g + (t == Vehicle.Type.Sports ? 25f : 0f); Jobs.Guide(at); return true;
    }
    public override void Tick(Player p, float dt)
    {
        if (over) return; if (!car || car.Wrecked) { Jobs.Blame(kind, 3); int due = Mathf.Min(400, Mathf.Max(0, p.Money)); p.Money -= due; Stats.Spent += due; Jobs.Stop("The car is a wreck. Your share of the damage: $" + due); return; }
        if (p.car == car) { away = 0f; if (!sat) { sat = true; Jobs.Guide(kerb); Hud.Hint("valet", "", "Every scratch costs you part of the pay"); } if (car.Health < last - 25f) Hud.Toast("That will show. Condition " + Mathf.RoundToInt(Whole * 100f) + "%", Hud.Note.Bad); last = Mathf.Min(last, car.Health); }
        if (sat) { clock += dt; if (p.car != car) { away += dt; if (away > 150f) { Jobs.Blame(kind, 2); Crime.Report(Crime.Kind.Theft, Jobs.Me(p), p.body); Jobs.Stop("The customer has reported the car stolen"); return; } } } if (clock > par * 5f) { Jobs.Blame(kind, 2); Jobs.Stop("The customer has fetched the car"); return; }
        if (!There(p) || !Standing) return; Deliver(1f - clock / par, Whole);
    }
    void Deliver(float time, float whole) => HandOver(() => { float k = Mathf.Clamp01((whole - 0.5f) / 0.5f); Jobs.Pay(kind, pay * k * (time > 0f ? 1f + time * 0.6f : 0.75f), whole > 0.97f ? 1f : whole > 0.7f ? 0.5f : 0.1f, whole > 0.97f ? "Not a scratch" : "Condition " + Mathf.RoundToInt(whole * 100f) + "%"); Jobs.Stop(); });
    public override string Goal(Player p) => over || !car ? null : p.car != car ? sat ? "Get back into the customer's car, " + plate : "Fetch the " + car.Title + ", " + plate + ", outside " + from : There(p) ? "Stop here" : "Bring the car to " + where + ", " + Nav.Street(kerb) + ". " + (clock < par ? Jobs.Clock(par - clock) : "Late");
    public override float Progress => sat ? Mathf.Clamp01(1f - clock / par) : -1f; public override void End(bool well) { if (car && !over) car.Keep = false; }
}
