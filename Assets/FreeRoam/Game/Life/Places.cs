using System.Collections.Generic;
using UnityEngine;

public enum PlaceKind { Flats, Condo, Office, Hospital, Police, GunDealer, Convenience, Hawker, Mall, Clothes, Outfitter, Station, School, FireStation, Hotel, Petrol, Workshop, Bank, Temple, Library, Gym, Camp, Depot, Cycles }

// A building one can use. The city registers them while it is built; the map, the jobs, the interiors and everybody's home look them up here.
public class Place
{
    public int id; public PlaceKind kind; public string name; public City.Block block;
    public Vector3 door, outward;       // the spot on the pavement (or in the void deck, or the back lane) in front of the door; unit vector from the building to that spot
    public Rect lot; public float baseY = City.KERB; public int floors = 1; public float floorH = GameKit.FLOOR;   // footprint on the ground (x, z), its ground floor, storeys
    public bool secret, known = true;   // secret: not on the map until the player has learnt of it (known)
    public float groundH = GameKit.FLOOR;   // height of the ground floor (the void deck of a block of flats is higher than its homes)
    public Collider solid;              // the block that keeps people out; switched off while the player is inside
    public Collider upper;              // blocks of flats: the homes above the open ground floor (solid is then the lift lobby); null elsewhere
    public bool open;                   // an open hall (hawker centre, petrol station, camp yard): nothing to go into, used where it stands
    public Vector3 counter;             // where one is served in an open hall; elsewhere the same as door
    public float LevelOf(int storey) => storey <= 1 ? baseY : baseY + groundH + (storey - 2) * floorH;   // height of a storey's floor (1 = ground)
    public bool Home => kind == PlaceKind.Flats || kind == PlaceKind.Condo;     // people live here
    public bool Tower => Home || kind == PlaceKind.Hotel;                       // a lobby, and corridors above it
    public int Crowd => kind == PlaceKind.Mall || kind == PlaceKind.Office || kind == PlaceKind.Hospital ? 11 : 7;   // people inside at a time
    public Vector3 Centre => new Vector3(lot.center.x, baseY, lot.center.y);
}

public static class Places
{
    public static readonly List<Place> All = new List<Place>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { All.Clear(); }
    public static Place Add(PlaceKind kind, string name, City.Block b, Vector3 door, Vector3 outward, Rect lot, int floors, Collider solid, bool secret = false)
    {
        var p = new Place { id = All.Count, kind = kind, name = name, block = b, door = door, counter = door, outward = outward, lot = lot, floors = floors, solid = solid, secret = secret, known = !secret }; All.Add(p); return p;
    }
    public static Place Nearest(PlaceKind kind, Vector3 to, bool knownOnly = false)
    {
        Place best = null; float bd = float.MaxValue; foreach (var p in All) { if (p.kind != kind || knownOnly && !p.known) continue; float d = (p.door - to).sqrMagnitude; if (d < bd) { bd = d; best = p; } }
        return best;
    }
    public static Place Nearest(Vector3 to, System.Func<Place, bool> fits) { Place best = null; float bd = float.MaxValue; foreach (var p in All) { if (!fits(p)) continue; float d = (p.door - to).sqrMagnitude; if (d < bd) { bd = d; best = p; } } return best; }
    public static Place Any(PlaceKind kind) { int n = 0; Place r = null; foreach (var p in All) if (p.kind == kind && Random.Range(0, ++n) == 0) r = p; return r; }
}
