using System.Collections.Generic;
using UnityEngine;

// The gun dealers' cellars seen from the street: the steps down in a back yard or a lane, the unmarked steel door, the lamp above it. What lies behind the door is in Life/InteriorsDealer.cs, the clues that lead there in Life/Clues.cs.
public static partial class City
{
    // Steps down to an unmarked steel door, along x: from x to x + 5.1, 1.6 m wide around z. The ground is open there.
    static Place Dealer(Site s, float x, float z, string where)
    {
        const float DEEP = 2.2f, TREAD = 0.28f, HALFW = 0.8f; const int STEPS = 12; float x1 = x + 5.1f, under = -DEEP - 0.2f; Color c = new Color(0.44f, 0.43f, 0.41f); var hole = s.Area(x, z - HALFW, x1, z + HALFW); holes.Add(hole); s.b.walls.Add(hole);
        for (int k = 0; k < STEPS; k++) s.Block(c, x + k * TREAD, under, z - HALFW, x + (k + 1) * TREAD, -DEEP * (k + 1) / STEPS, z + HALFW, Hard.Concrete); s.Block(c * 0.9f, x + STEPS * TREAD, under, z - HALFW, x1, -DEEP, z + HALFW, Hard.Concrete);
        s.Block(c, x, under, z - HALFW - 0.2f, x1 + 0.25f, 0.95f, z - HALFW, Hard.Concrete); s.Block(c, x, under, z + HALFW, x1 + 0.25f, 0.95f, z + HALFW + 0.2f, Hard.Concrete); var end = s.Block(c, x1, under, z - HALFW, x1 + 0.25f, 0.95f, z + HALFW, Hard.Concrete);
        // the door: rusty steel, a slit to look through, a lamp above it
        Color rust = new Color(0.27f, 0.25f, 0.24f); s.Pane(DARK, 3, z - 0.58f, -DEEP, z + 0.58f, -DEEP + 2.12f, x1 - 0.015f, 0.2f); s.Pane(rust, 3, z - 0.5f, -DEEP, z + 0.5f, -DEEP + 2.05f, x1 - 0.03f, 0.35f); s.Pane(DARK, 3, z - 0.17f, -DEEP + 1.55f, z + 0.17f, -DEEP + 1.64f, x1 - 0.04f, 0.2f, true); s.Box(STEEL, x1 - 0.09f, -DEEP + 0.98f, z + 0.3f, x1 - 0.03f, -DEEP + 1.1f, z + 0.42f, 0.5f, true, true); foreach (float y in new[] { 0.3f, 1f, 1.8f }) s.Box(rust * 0.7f, x1 - 0.05f, -DEEP + y, z - 0.5f, x1 - 0.03f, -DEEP + y + 0.06f, z + 0.5f, 0.3f, true, true);
        s.Box(DARK, x1 - 0.34f, 0.12f, z - 0.12f, x1, 0.2f, z + 0.12f, 0.2f, true, true); s.Glow(x1 - 0.32f, z - 0.09f, x1 - 0.14f, z + 0.09f, 0.08f);
        var p = s.Add(PlaceKind.GunDealer, Unique("The back room", s), x1 - 0.9f, z, x1 + 0.3f, z - 4f, x1 + 9.3f, z + 4f, 1, end, 2.6f, 0f, true); p.door = p.counter = s.P(x1 - 0.9f, -DEEP, z); p.outward = -s.right; p.baseY = KERB - DEEP; cellars.Add(s.Area(x1 + 0.1f, z - 4.1f, x1 + 9.4f, z + 4.1f)); foreach (float e in new[] { -1f, 1f }) cellars.Add(s.Area(x1 + 9.4f, z + e * 3.3f - 0.9f, x1 + 22.6f, z + e * 3.3f + 0.9f));   // (the shooting lane)
        p.name = "Back room, " + where; if (GunShopDoor == Vector3.zero) GunShopDoor = p.door; return p;
    }
}
