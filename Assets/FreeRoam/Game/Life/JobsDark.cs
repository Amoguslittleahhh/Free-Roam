using UnityEngine;

// Work nobody writes down. Nobody gets hurt in it either; but whoever is caught loses what he carries, and the police know the charge.
public class StealJob : CarJob
{
    Vehicle.Type want; string what; int pay; float looked, patience = 900f;
    static readonly (Vehicle.Type t, string name, int pay, int level)[] list = { (Vehicle.Type.Hatch, "a small electric hatchback", 170, 0), (Vehicle.Type.Sedan, "a saloon", 180, 0), (Vehicle.Type.Van, "a seven-seat van", 230, 0), (Vehicle.Type.SUV, "an off-roader", 260, 0), (Vehicle.Type.Sports, "an old turbo coupe", 520, 2) };
    public override bool Begin(Player p)
    {
        int i; do i = Random.Range(0, list.Length); while (list[i].level > kind.Level || Random.value < 0.3f); want = list[i].t; what = list[i].name; pay = list[i].pay; if (Garage.Mine.Count > 0 && p.car && Garage.Owns(p.car)) Hud.Toast("Not your own car, of course");
        Aim(new Vector3((City.Blocks[2, 0].x0 + City.Blocks[2, 0].x1) * 0.5f, 0f, City.Blocks[2, 0].z0), "the crane at Dockside"); Hud.Talk(null, "No name", "I need " + what + ". Whole, no dents, nobody behind you. Bring it to the crane at Dockside. Where you get it is your business."); return true;
    }
    static bool Fair(Vehicle v) => v && !v.Wrecked && !v.Rider && !Garage.Owns(v) && !(v.Keep && v.ai);
    public override void Tick(Player p, float dt)
    {
        if (over) return; patience -= dt; if (patience < 0f) { Jobs.Stop("\"Forget it. Somebody else was quicker.\""); return; }
        if (car && car.Wrecked) { car.Keep = false; car = null; Jobs.Guide(null); Hud.Toast("That one is scrap. Find another", Hud.Note.Bad); } if (Time.time > looked) { looked = Time.time + 0.4f; if (p.car && p.car != car && p.car.type == want && Fair(p.car)) { car = p.car; car.Keep = true; Jobs.Guide(kerb); Hud.Toast("That is the kind they want. To Dockside with it", Hud.Note.Good); } }
        if (!car) return; if ((car.transform.position - Jobs.Me(p)).sqrMagnitude > 250f * 250f) { car.Keep = false; car = null; Jobs.Guide(null); return; }
        if (!There(p) || !Standing) return; if (Crime.Stars > 0) { if (Time.time > warned) { warned = Time.time + 12f; Hud.Toast("\"You bring the police along? Lose them first.\"", Hud.Note.Bad); } return; } if (Whole < 0.55f) { if (Time.time > warned) { warned = Time.time + 12f; Hud.Toast("\"I said whole. Take that wreck away.\"", Hud.Note.Bad); } return; }
        Charges.Note("Theft"); Deliver(Whole);
    }
    void Deliver(float whole) => HandOver(() => { Jobs.Pay(kind, pay * Mathf.Lerp(0.5f, 1f, (whole - 0.55f) / 0.45f), whole > 0.92f ? 1f : 0.5f, whole > 0.92f ? "Good work" : "Dents, but it will do"); Jobs.Stop(); });
    float warned;
    public override void Arrested(Player p) { Jobs.Blame(kind); Jobs.Stop("The buyer has heard about it. The order is off"); }
    public override string Goal(Player p) => over ? null : !car ? "Find " + what + " and take it. Car parks are quieter than the street" : p.car != car ? "Get back into the " + car.Title : There(p) ? Crime.Stars > 0 ? "Lose the police first" : "Stop here" : "Bring it to the crane at Dockside, without dents. Condition " + Mathf.RoundToInt(Whole * 100f) + "%";
    public override void End(bool well) { if (car && !over) car.Keep = false; }
}

// From under one bench to another. Officers who come near look at whoever hurries or carries something they cannot place.
public class PackageJob : Job
{
    public override Human.Thing Carry => has ? Human.Thing.Bag : Human.Thing.None;
    Vector3 a, b; string an, bn; bool has; float clock, par, pay, watched, lookT, told; Interact.Spot spot; Transform box; bool eyes;
    static bool Bench(Vector3 from, float lo, float hi, out City.BusStop s) { s = default; int n = 0; foreach (var q in City.BusStops) { float d = Jobs.Grid(from, q.at); if (d > lo && d < hi && Random.Range(0, ++n) == 0) s = q; } return n > 0; }
    static Vector3 Under(City.BusStop s) { Vector3 v = s.at + City.KeepSide(s.travel) * 1.5f; v.y = City.KERB; return v; }
    public override bool Begin(Player p)
    {
        if (!Bench(Jobs.Me(p), 40f, 380f, out var s) || !Bench(s.at, 380f, 900f, out var t)) { Hud.Toast("\"Nothing for you today.\"", Hud.Note.Info); return false; } a = Under(s); b = Under(t); an = Nav.Street(s.at); bn = Nav.Street(t.at); float g = Jobs.Grid(a, b); par = 120f + g / 3f; pay = 75f + 0.12f * g;
        var m = new GameKit.MB(); m.Box(new Vector3(-0.15f, 0f, -0.10f), new Vector3(0.15f, 0.11f, 0.10f)); box = GameKit.Render(Game.Root, "package", m.ToMesh("package"), GameKit.Mat(new Color(0.42f, 0.30f, 0.18f), 0.1f, key: "package")).transform; box.position = a; spot = Use(a, 2.6f, "Take the package from under the bench", Take); Jobs.Guide(a); Hud.Talk(null, "No name", "Bus stop on " + an + ", under the bench. To the stop on " + bn + ". Do not open it, do not run past an officer. In a bag nobody looks twice."); return true;
    }
    void Take(Player p) { if (has) return; has = true; Drop(spot); if (box) Object.Destroy(box.gameObject); Trade.Cloth(0.4f); spot = Use(b, 2.6f, "Leave the package under the bench", Leave); Jobs.Guide(b); if (p.gear.bag == null) Hud.Toast("You carry it under your arm. A bag would hide it better", Hud.Note.Info); }
    void Leave(Player p) { if (!has) return; if (Crime.Stars > 0) { Hud.Toast("Not with the police after you", Hud.Note.Bad); return; } has = false; float left = Mathf.Clamp01(1f - clock / par); Jobs.Pay(kind, pay * (1f + left * 0.4f), 0.4f + 0.6f * left, "It was there"); Jobs.Stop(); }
    public override void Tick(Player p, float dt)
    {
        clock += has ? dt : dt * 0.3f; if (clock > par * 2f) { Jobs.Blame(kind); Jobs.Stop("\"Too late. Keep walking.\""); return; } if (!has) return;
        if (Time.time > lookT)
        {   // is an officer near who can see him? on foot only; five times a second
            lookT = Time.time + 0.2f; eyes = false; if (!p.car && Interiors.Inside == null) foreach (var h in Peds.People) { if (!h || !h.IsCop || h.Dead || h.Ragdolled) continue; Vector3 d = p.transform.position - h.transform.position; if (d.sqrMagnitude > 15f * 15f || Vector3.Dot(h.transform.forward, d.normalized) < -0.2f && d.sqrMagnitude > 9f || !Crime.CanSee(h, p.transform.position)) continue; eyes = true; break; }
        }
        float v = p.body.Velocity.magnitude, rate = (v > 4.5f ? 0.55f : v > 2.4f ? 0.28f : 0.10f) * (p.gear.bag != null ? 0.45f : 1f); watched = Mathf.Clamp01(watched + (eyes ? rate : -0.12f) * dt); if (eyes && Time.time > told) { told = Time.time + 25f; Hud.Toast("An officer is looking at you. Walk, do not run", Hud.Note.Police); }
        if (watched >= 1f && Crime.Stars == 0) { watched = 0.4f; Charges.Note("Smuggling"); Crime.Alarm(p.transform.position, 1, 0.3f); Hud.Toast("\"Stop! What have you got there?\"", Hud.Note.Police); }
    }
    public override void Arrested(Player p) { if (has) Charges.Note("Smuggling"); Jobs.Blame(kind, 2); Jobs.Stop("The package is evidence now"); }
    public override string Goal(Player p) => !has ? "Fetch the package under the bench at the bus stop, " + an : (watched > 0.05f ? "An officer watches you: " + Mathf.RoundToInt(watched * 100f) + "%. " : "") + "Bring the package to the bus stop on " + bn + ". " + Jobs.Clock(Mathf.Max(0f, par - clock));
    public override float Progress => has && watched > 0.05f ? watched : -1f; public override void End(bool well) { if (box) Object.Destroy(box.gameObject); }
}
