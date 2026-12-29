using System.Collections.Generic;
using UnityEngine;

// Cars the player has paid for. They are his: they stay where he leaves them (and should one vanish all the same, it is put back as soon as he comes near), they have a number plate and a boot.
public static class Garage
{
    public class Car { public Vehicle v; public Vehicle.Type type; public Color paint; public string plate, name; public Vector3 at; public float yaw, health = 1000f; public readonly Store boot = new Store(); }
    public static readonly List<Car> Mine = new List<Car>(); static readonly Dictionary<Vehicle, string> plates = new Dictionary<Vehicle, string>(); static readonly Dictionary<Vehicle, Store> boots = new Dictionary<Vehicle, Store>(); static float next;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Mine.Clear(); plates.Clear(); boots.Clear(); next = 0f; }

    public static Car Of(Vehicle v) { if (v) foreach (var c in Mine) if (c.v == v) return c; return null; }
    public static bool Owns(Vehicle v) => Of(v) != null;
    // the boot he may use: of a car of his, or of the one he drove last
    public static Store Boot(Vehicle v) { if (!v) return null; var c = Of(v); if (c != null) return c.boot; if (!boots.TryGetValue(v, out var s)) { if (boots.Count > 12) { var gone = new List<Vehicle>(); foreach (var k in boots.Keys) if (!k) gone.Add(k); foreach (var k in gone) boots.Remove(k); } boots[v] = s = new Store(); } return s; }
    public static string Plate(Vehicle v) { if (!v) return ""; var c = Of(v); if (c != null) return c.plate; if (!plates.TryGetValue(v, out var s)) plates[v] = s = NewPlate(); return s; }
    static string NewPlate() { const string L = "ABCDEGHJKLMPRSTUXYZ"; char C() => L[Random.Range(0, L.Length)]; return "S" + C() + C() + " " + Random.Range(1000, 9999) + " " + C(); }

    // the car he has with him: he sits in it, or it is his or his last one and stands near
    public static Vehicle Near(Player p, Vector3 at, float within)
    {
        bool No(Vehicle v) => v.tank || v.type == Vehicle.Type.Bus || v.type == Vehicle.Type.BusTall; if (p.car) return No(p.car) ? null : p.car; Vehicle best = null; float bd = within * within; void Try(Vehicle v) { if (!v || v.Wrecked || No(v)) return; float d = (v.transform.position - at).sqrMagnitude; if (d < bd) { bd = d; best = v; } }
        foreach (var c in Mine) Try(c.v); if (!best) Try(Hud.LastCar); return best;
    }

    // a free place at the kerb of the road that passes near 'to', facing the way the lane runs
    public static bool Kerb(Vector3 to, out Vector3 at, out float yaw)
    {
        at = to; yaw = 0f; float rx = City.Road(City.NearestRoad(to.x)), rz = City.Road(City.NearestRoad(to.z)); bool ns = Mathf.Abs(to.x - rx) < Mathf.Abs(to.z - rz); float side = Mathf.Sign(ns ? to.x - rx : to.z - rz), off = side * (City.ROAD * 0.5f - 1.25f);
        Vector3 dir = ns ? Vector3.forward : Vector3.right; if (Vector3.Dot(City.KeepSide(dir), ns ? Vector3.right * side : Vector3.forward * side) < 0f) dir = -dir; yaw = Quaternion.LookRotation(dir).eulerAngles.y;
        for (int i = 0; i < 24; i++)
        {
            float s = (i + 1) / 2 * 6f * ((i & 1) == 0 ? 1f : -1f); var p = ns ? new Vector3(rx + off, 0.05f, to.z + s) : new Vector3(to.x + s, 0.05f, rz + off); if (City.InIntersection(p.x, p.z) || City.InIntersection(p.x + dir.x * 7f, p.z + dir.z * 7f) || City.InIntersection(p.x - dir.x * 7f, p.z - dir.z * 7f)) continue;
            if (Free(p, yaw)) { at = p; return true; }
        }
        return false;
    }
    static bool Free(Vector3 p, float yaw) { foreach (var v in Vehicle.All) if (v && (v.transform.position - p).sqrMagnitude < 6.5f * 6.5f) return false; return !Physics.CheckBox(p + Vector3.up * 1.1f, new Vector3(0.95f, 0.7f, 2.3f), Quaternion.Euler(0f, yaw, 0f), 1 << 0, QueryTriggerInteraction.Ignore); }

    public static Car Buy(Vehicle.Type t, Color paint, string name, Vector3 near)
    {
        if (!Kerb(near, out var at, out float yaw)) return null; var v = Vehicle.Create(Traffic.Root, t, at, yaw, paint); v.Keep = true; v.Park(); var c = new Car { v = v, type = t, paint = paint, plate = NewPlate(), name = name, at = at, yaw = yaw }; Mine.Add(c); Hud.LastCar = v; return c;
    }
    public static void Respray(Vehicle v, Color c)
    {
        if (!v) return; v.paint = c; var o = Of(v); if (o != null) { o.paint = c; o.plate = NewPlate(); } else plates[v] = NewPlate(); string body = v.model ? v.model.paintMaterial : null;
        foreach (var r in v.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.name == "paint") { r.sharedMaterial = GameKit.Mat(c, 0.82f, 0.45f, key: "paint" + c); continue; }
            foreach (var m in r.sharedMaterials) { if (!m) continue; if (r.name == "far" && m.HasProperty("_Paint")) m.SetColor("_Paint", c); else if (body != null && m.name.StartsWith(body) && m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", c); }   // each car has its own copies of its paint
        }
    }
    public static int RepairPrice(Vehicle v) => !v || v.Wrecked || v.Health > 985f ? 0 : Mathf.Max(40, Mathf.RoundToInt((1000f - v.Health) * 0.9f));
    public static void Repair(Vehicle v) { if (v && !v.Wrecked) { v.Health = 1000f; v.Burning = false; } }

    // for the saved game: the cars with what lies in their boots. They are put back on the street as soon as he comes near (Tick)
    public static string Keep()
    {
        var s = new System.Text.StringBuilder(); foreach (var c in Mine) { Vector3 at = c.v ? c.v.transform.position : c.at; s.Append(SaveGame.Row((int)c.type, c.name, c.plate, c.paint.r, c.paint.g, c.paint.b, at.x, at.z, c.v ? c.v.transform.eulerAngles.y : c.yaw, c.v ? c.v.Health : c.health, City.P)).Append('\n').Append(SaveGame.Slots(c.boot.guns, i => c.boot.ammo[i], 0)).Append("\n\n"); } return s.ToString();
    }
    public static void Restore(string t)
    {
        foreach (var c in Mine) if (c.v) Object.Destroy(c.v.gameObject); Mine.Clear();
        foreach (var part in t.Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries))
        {
            int cut = part.IndexOf('\n'); var f = SaveGame.Cells(cut < 0 ? part : part.Substring(0, cut)); int ty = SaveGame.I(f, 0, -1); if (ty < 0 || !System.Enum.IsDefined(typeof(Vehicle.Type), ty) || Mine.Count >= 4) continue;
            // (cell 10: how far apart the blocks were when it was saved)
            var c = new Car { type = (Vehicle.Type)ty, name = SaveGame.S(f, 1), plate = SaveGame.S(f, 2), paint = new Color(SaveGame.F(f, 3, 0.5f), SaveGame.F(f, 4, 0.5f), SaveGame.F(f, 5, 0.5f)), at = new Vector3(SaveGame.F(f, 6) * City.P / Mathf.Max(1f, SaveGame.F(f, 10, 54f)), 0.05f, SaveGame.F(f, 7) * City.P / Mathf.Max(1f, SaveGame.F(f, 10, 54f))), yaw = SaveGame.F(f, 8), health = Mathf.Clamp(SaveGame.F(f, 9, 1000f), 50f, 1000f) }; if (cut >= 0) SaveGame.SetSlots(part.Substring(cut + 1), c.boot.guns, c.boot.ammo); Mine.Add(c);
        }
    }

    public static void Tick(Player p)
    {
        if (Time.time < next) return; next = Time.time + 0.5f; Vector3 me = p.Where;
        for (int i = Mine.Count - 1; i >= 0; i--)
        {
            var c = Mine[i];
            if (c.v) { if (c.v.Wrecked) { Hud.Toast("Your " + c.name + " is a write-off", Hud.Note.Bad); c.v.Keep = false; Mine.RemoveAt(i); continue; } c.at = c.v.transform.position; c.yaw = c.v.transform.eulerAngles.y; c.health = c.v.Health; continue; }
            if (!Budget.Free || (c.at - me).sqrMagnitude > 120f * 120f) continue; Vector3 at = c.at; float yaw = c.yaw; at.y = Mathf.Max(0.05f, at.y); if (!Free(at, yaw) && !Kerb(at, out at, out yaw)) continue;
            c.v = Vehicle.Create(Traffic.Root, c.type, at + Vector3.up * 0.05f, yaw, c.paint); c.v.Keep = true; c.v.Health = c.health; c.v.Park(); if (!Hud.LastCar) Hud.LastCar = c.v;
        }
    }
}
