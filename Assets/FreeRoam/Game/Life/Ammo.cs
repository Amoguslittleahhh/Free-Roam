using System.Collections.Generic;
using UnityEngine;

// Ammunition by calibre: one stock for all guns that fire the same round. What the pockets hold is limited; the rest lies in the safe at home or in the boot of the player's car.
// The guns' own numbers (Arsenal.Slot.reserve) follow this stock and it follows them: Sync, once a frame, takes over whatever a reload took out or a gift put in.
public static class Ammo
{
    public class Pack { public string name; public int rounds, price; }
    public class Cal { public string id, name; public int pocket; public Pack[] packs; }
    static Pack P(string n, int r, int price) => new Pack { name = n, rounds = r, price = price };
    public static readonly Cal[] All =
    {
        new Cal { id = "9mm",  name = "9 x 19 mm",           pocket = 150, packs = new[] { P("Box", 50, 45),  P("Medium pack", 200, 160), P("Case", 500, 360) } },
        new Cal { id = "12ga", name = "12 gauge",            pocket = 40,  packs = new[] { P("Box", 25, 45),  P("Medium pack", 100, 160), P("Case", 250, 360) } },
        new Cal { id = "556",  name = "5.56 x 45 mm",        pocket = 120, packs = new[] { P("Box", 30, 36),  P("Bandolier", 120, 130),   P("Steel can", 480, 460) } },
        new Cal { id = "762",  name = "7.62 x 39 mm",        pocket = 120, packs = new[] { P("Box", 30, 33),  P("Medium pack", 120, 120), P("Steel can", 480, 420) } },
        new Cal { id = "57",   name = "5.7 x 28 mm",         pocket = 150, packs = new[] { P("Box", 50, 70),  P("Medium pack", 200, 250), P("Case", 500, 560) } },
        new Cal { id = "338",  name = ".338 Lapua Magnum",   pocket = 20,  packs = new[] { P("Box", 5, 40),   P("Medium pack", 20, 150),  P("Case", 60, 400) } },
    };
    public const int KINDS = 6;
    static readonly int[] carried = new int[KINDS]; static readonly Dictionary<Arsenal.Slot, int> seen = new Dictionary<Arsenal.Slot, int>(); static Arsenal of;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { System.Array.Clear(carried, 0, KINDS); seen.Clear(); of = null; }

    public static int Index(string cal) { for (int i = 0; i < KINDS; i++) if (All[i].id == cal) return i; return -1; }
    public static int Carried(int i) { if (i < 0) return 0; Sync(of); return carried[i]; }
    public static int Carried(string cal) => Carried(Index(cal));
    // pockets, times what the belt rig and the bag add
    public static int Limit(int i) => i < 0 ? 0 : Mathf.RoundToInt(All[i].pocket * (Player.I ? Player.I.gear.AmmoRoom : 1f));
    public static int Room(int i) => i < 0 ? 0 : Mathf.Max(0, Limit(i) - carried[i]);
    public static bool Any { get { foreach (int n in carried) if (n > 0) return true; return false; } }

    // puts as many into the pockets as go in; returns how many did
    public static int Add(int i, int n) { if (i < 0 || n <= 0) return 0; Sync(of); int k = Mathf.Min(n, Room(i)); carried[i] += k; Push(); return k; }
    public static int Take(int i, int n) { if (i < 0 || n <= 0) return 0; Sync(of); int k = Mathf.Min(n, carried[i]); carried[i] -= k; Push(); return k; }
    public static void Empty() { System.Array.Clear(carried, 0, KINDS); Push(); }   // confiscated
    public static void Set(int i, int n) { if (i < 0) return; Sync(of); carried[i] = Mathf.Max(0, n); Push(); }

    public static void Sync(Arsenal a)
    {
        if (a == null) return;
        if (of != a)
        {   // the first arsenal brings its rounds along; a later one is the same person in a new body: his stock is known already
            bool first = of == null; of = a; seen.Clear(); if (!first) { Push(); return; }
        }
        for (int k = 0; k < a.slots.Count; k++)
        {
            var s = a.slots[k]; if (s.d.melee) continue; int i = Index(s.d.cal); if (i < 0) continue; seen.TryGetValue(s, out int was);
            if (s.reserve != was) { carried[i] = Mathf.Max(0, carried[i] + s.reserve - was); seen[s] = s.reserve; }
        }
        Push();
    }
    static void Push()
    {
        if (of == null) return;
        for (int k = 0; k < of.slots.Count; k++) { var s = of.slots[k]; if (s.d.melee) continue; int i = Index(s.d.cal); if (i >= 0) { s.reserve = carried[i]; seen[s] = carried[i]; } }
    }
}

// Somewhere to keep things: the safe at home, the boot of a car.
public class Store
{
    public readonly int[] ammo = new int[Ammo.KINDS]; public readonly List<Arsenal.Slot> guns = new List<Arsenal.Slot>(); public int cash;
    public bool Empty { get { if (guns.Count > 0 || cash > 0) return false; foreach (int n in ammo) if (n > 0) return false; return true; } }
    public static Store Safe = new Store();   // at home: nobody takes anything out of it, whatever happens to the player
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Safe = new Store(); }
}
