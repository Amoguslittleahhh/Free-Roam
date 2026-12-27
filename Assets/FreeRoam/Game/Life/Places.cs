using System.Collections.Generic;
using UnityEngine;

public enum PlaceKind { Flats, Condo, Office, Hospital, Police, GunDealer, Convenience, Hawker, Mall, Clothes, Outfitter, Station, School, FireStation, Hotel, Petrol, Workshop, Bank, Temple, Library, Gym, Camp, Depot }

// A building one can use. The city registers them while it is built; the map, the jobs, the interiors and everybody's home look them up here.
public class Place
{
    public int id; public PlaceKind kind; public string name; public City.Block block;
    public Vector3 door, outward;       // the spot on the pavement (or in the void deck, or the back lane) in front of the door; unit vector from the building to that spot
    public Rect lot; public float baseY = City.KERB; public int floors = 1; public float floorH = GameKit.FLOOR;   // footprint on the ground (x, z), its ground floor, storeys
    public bool secret, known = true;   // secret: not on the map until the player has learnt of it (known)
    public Collider solid;              // the block that keeps people out; switched off while the player is inside
    public Vector3 Centre => new Vector3(lot.center.x, baseY, lot.center.y);
}

public static class Places
{
    public static readonly List<Place> All = new List<Place>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { All.Clear(); }
    public static Place Add(PlaceKind kind, string name, City.Block b, Vector3 door, Vector3 outward, Rect lot, int floors, Collider solid, bool secret = false)
    {
        var p = new Place { id = All.Count, kind = kind, name = name, block = b, door = door, outward = outward, lot = lot, floors = floors, solid = solid, secret = secret, known = !secret }; All.Add(p); return p;
    }
    public static Place Nearest(PlaceKind kind, Vector3 to, bool knownOnly = false)
    {
        Place best = null; float bd = float.MaxValue; foreach (var p in All) { if (p.kind != kind || knownOnly && !p.known) continue; float d = (p.door - to).sqrMagnitude; if (d < bd) { bd = d; best = p; } }
        return best;
    }
    public static Place Any(PlaceKind kind) { int n = 0; Place r = null; foreach (var p in All) if (p.kind == kind && Random.Range(0, ++n) == 0) r = p; return r; }
}
