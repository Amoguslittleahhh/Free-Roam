using System.Collections.Generic;
using UnityEngine;

// Everybody lives somewhere: a flat with a block, a floor and a unit number, chosen from the blocks of flats that stand in the city. The player's own is drawn at random at the first start and kept in the saved game.
public struct Address
{
    public Place place; public int floor, unit; public bool Real => place != null;
    public string Unit => "#" + floor.ToString("00") + "-" + (100 + unit * 2);
    public override string ToString() => place == null ? "no fixed address" : place.name + " " + Unit;
}
public static class Homes
{
    public static Address Mine;          // the player's
    static readonly List<Place> blocks = new List<Place>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Mine = default; blocks.Clear(); }
    public const int PerFloor = 6;       // flats on a floor
    static void Look() { if (blocks.Count == 0) foreach (var p in Places.All) if ((p.kind == PlaceKind.Flats || p.kind == PlaceKind.Condo) && !p.secret) blocks.Add(p); }

    public static void Init()
    {
        Give();
        SaveGame.Add("home", () => Mine.Real ? Mine.place.name + "|" + Mine.floor + "|" + Mine.unit : "", t =>
        {   // by name: the numbers of the places can change with a new version of the city
            var f = (t ?? "").Split('|'); if (f.Length < 3 || !int.TryParse(f[1], out int fl) || !int.TryParse(f[2], out int un)) return; Look(); foreach (var p in blocks) if (p.name == f[0]) { Mine = new Address { place = p, floor = Mathf.Clamp(fl, 2, Mathf.Max(2, p.floors)), unit = Mathf.Clamp(un, 0, PerFloor - 1) }; return; }
        });
    }
    // a home for the player if he has none: a block of flats within reach of where he starts, any floor, any door
    public static void Give()
    {
        if (Mine.Real) return; Look(); var r = new System.Random(System.Environment.TickCount); var flats = new List<Place>(); foreach (var p in blocks) if (p.kind == PlaceKind.Flats && (p.door - City.PlayerStart).sqrMagnitude < 420f * 420f) flats.Add(p); if (flats.Count == 0) { Mine = Random(r); return; }
        var b = flats[r.Next(flats.Count)]; Mine = new Address { place = b, floor = r.Next(2, Mathf.Max(3, b.floors + 1)), unit = r.Next(PerFloor) };
    }
    // most people one meets live nearby
    public static Address Random(System.Random r, Vector3? near = null)
    {
        Look(); if (blocks.Count == 0) return default;
        var b = blocks[r.Next(blocks.Count)]; if (near.HasValue) for (int i = 0; i < 5; i++) { var c = blocks[r.Next(blocks.Count)]; if ((c.door - near.Value).sqrMagnitude < (b.door - near.Value).sqrMagnitude) b = c; }
        return new Address { place = b, floor = r.Next(2, Mathf.Max(3, b.floors + 1)), unit = r.Next(PerFloor) };
    }
}
