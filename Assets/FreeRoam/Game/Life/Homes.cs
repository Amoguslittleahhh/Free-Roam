using System.Collections.Generic;
using UnityEngine;

// Everybody lives somewhere: a flat with a block, a floor and a unit number, chosen from the blocks of flats that stand in the city.
public struct Address
{
    public Place place; public int floor, unit; public bool Real => place != null;
    public override string ToString() => place == null ? "no fixed address" : place.name + " #" + floor.ToString("00") + "-" + (100 + unit * 2);
}
public static class Homes
{
    public static Address Mine;          // the player's
    static readonly List<Place> blocks = new List<Place>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Mine = default; blocks.Clear(); }
    public const int PerFloor = 6;       // flats on a floor
    public static Address Random(System.Random r, Vector3? near = null)
    {
        if (blocks.Count == 0) foreach (var p in Places.All) if (p.kind == PlaceKind.Flats || p.kind == PlaceKind.Condo) blocks.Add(p); if (blocks.Count == 0) return default;
        var b = blocks[r.Next(blocks.Count)]; if (near.HasValue) for (int i = 0; i < 5; i++) { var c = blocks[r.Next(blocks.Count)]; if ((c.door - near.Value).sqrMagnitude < (b.door - near.Value).sqrMagnitude) b = c; }   // most people one meets live nearby
        return new Address { place = b, floor = r.Next(2, Mathf.Max(3, b.floors + 1)), unit = r.Next(PerFloor) };
    }
}
