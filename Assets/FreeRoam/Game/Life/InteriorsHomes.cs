using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// What the player's own furniture does. Whoever looks after the household fills these in; as long as one is empty the piece does something simple by itself (see Interiors.Own).
public static class HomeSpots
{
    public static Action<Player> Bed, Fridge, Wardrobe, Safe;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Bed = Fridge = Wardrobe = Safe = null; }
}

// Houses with many storeys: the corridors and flats of the housing blocks, the walk-ups and the condominiums, hotels and offices, their lobbies and lifts.
public partial class Shell
{
    // a storey, or one flat of it (unit). Slab blocks have open corridors along the front, everything else a corridor in the middle
    public static bool IsSlab(Place p) => p.kind == PlaceKind.Flats && p.groundH > p.floorH + 0.1f;   // (the void deck is higher than the homes; a walk-up has none)
    public bool Slab => IsSlab(p); bool Up => floor > 0;
    // lift doors in a wall whose near side is at z, looking to -z when unturned: frame, button, number; 'back': these are the cabin's rear doors
    void LiftDoor(float x, float z, int rot, bool back, bool real)
    {
        var k = Put(x, z, rot); Box(Steel, -0.53f, 0f, -0.03f, -0.45f, 2.18f, 0.02f, GLOSS); Box(Steel, 0.45f, 0f, -0.03f, 0.53f, 2.18f, 0.02f, GLOSS); Box(Steel, -0.45f, 2.1f, -0.03f, 0.45f, 2.18f, 0.02f, GLOSS, true); Box(Dark, -0.2f, 2.24f, -0.03f, 0.2f, 2.40f, 0f, GLOSS, true); Text(floor == 0 ? "G" : (floor + 1).ToString(), CityArt.YELLOW, 0f, 2.32f, -0.034f, 0, 0.09f, 0.3f);
        Box(Steel, 0.62f, 0.95f, -0.02f, 0.74f, 1.25f, 0f, GLOSS); Box(new Color(1f, 0.75f, 0.3f), 0.655f, 1.07f, -0.03f, 0.705f, 1.12f, -0.02f, SCREEN); Box(Grey, -0.45f, 0f, -0.02f, 0.45f, 0.006f, 0.12f, GLOSS);
        if (real) { var c = Put(0f, 0.75f, back ? 2 : 0); lift = (f.o, Mathf.RoundToInt(Yaw(f.z) / 90f), back); f = c; landing = W(0f, 0f, -0.9f); }
        else { foreach (float e in new[] { -1f, 1f }) Box(new Color(0.70f, 0.71f, 0.72f), e < 0f ? -0.45f : 0.005f, 0f, 0.03f, e < 0f ? -0.005f : 0.45f, 2.1f, 0.06f, GLOSS); Hard(-0.45f, 0f, 0.02f, 0.45f, 2.1f, 0.1f); } f = k;
    }
    // a wall along x at z with two lifts in it, the left one running
    void LiftWall(float z, float x0, float x1, float lift1, float h, Color c) { WallX(z, x0, x1, h, 0.12f, c, c, Way(lift1, 0.9f), Way(lift1 + 1.9f, 0.9f)); LiftDoor(lift1, z, 0, false, true); LiftDoor(lift1 + 1.9f, z, 0, false, false); }

    // ---------- numbers and doors ----------
    public readonly Dictionary<int, (Vector3 at, float yaw)> doors = new Dictionary<int, (Vector3, float)>();   // where one stands in front of each flat, looking away from it
    public Address At(int k) => new Address { place = p, floor = floor + 1, unit = k };
    public static int Hash(int a, int b, int c) { unchecked { uint h = (uint)(a * 73856093 ^ b * 19349663 ^ c * 83492791); h = (h ^ (h >> 13)) * 1274126177u; return (int)((h ^ (h >> 16)) & 0x7fffffff); } }
    public static bool OpenFlat(Place p, int floor, int k) => Hash(p.id, floor, k) % 6 == 0;
    bool Mine(int k) => Homes.Mine.place == p && Homes.Mine.floor == floor + 1 && Homes.Mine.unit == k;
    // the front of a flat in a corridor wall that is already there: number, mat, shoes, grille, and what can be done at it. Frame: the wall at z = 0, looking to -z, the door's middle at x = 0
    void Doorway(int k, bool drawn, Color leaf)
    {
        bool mine = Mine(k), open = !mine && OpenFlat(p, floor, k); int h = Hash(p.id, floor * 7 + 1, k); string no = At(k).Unit; if (!drawn) { Box(leaf * 0.6f, -0.53f, 0f, -0.02f, 0.53f, 2.15f, 0f); Box(leaf, -0.47f, 0f, -0.035f, 0.47f, 2.1f, -0.02f); Box(Steel, 0.36f, 0.95f, -0.08f, 0.41f, 1.08f, -0.035f, GLOSS); }
        if (!drawn || mine) Text(no, mine ? CityArt.GREEN : CityArt.WHITE, 0f, drawn ? 2.28f : 2.36f, -0.055f, 0, 0.09f, 0.9f); if (!drawn) Box(mine ? new Color(0.24f, 0.42f, 0.34f) : Any(new[] { new Color(0.36f, 0.27f, 0.20f), new Color(0.30f, 0.32f, 0.36f), new Color(0.46f, 0.20f, 0.18f) }), -0.32f, 0f, -0.62f, 0.32f, 0.015f, -0.22f);
        if (open)
        {   // the wooden door stands open behind its grille: a warm room, a sofa, a lamp
            Quad(new Color(0.62f, 0.50f, 0.36f), new Vector3(-0.47f, 0.02f, -0.045f), new Vector3(-0.47f, 2.1f, -0.045f), new Vector3(0.47f, 2.1f, -0.045f), new Vector3(0.47f, 0.02f, -0.045f), SCREEN); Box(new Color(0.40f, 0.30f, 0.22f), -0.47f, 0.02f, -0.05f, 0.47f, 0.32f, -0.046f); Box(new Color(0.34f, 0.40f, 0.42f), -0.40f, 0.30f, -0.052f, 0.12f, 0.72f, -0.047f); Box(new Color(1f, 0.90f, 0.66f), 0.22f, 1.15f, -0.052f, 0.40f, 1.38f, -0.047f, SCREEN); Box(new Color(0.80f, 0.72f, 0.58f), -0.30f, 1.25f, -0.052f, 0.06f, 1.62f, -0.047f);
        }
        if (!drawn && (open || h % 10 < 7)) { Color g = h % 3 == 0 ? White * 0.95f : h % 3 == 1 ? new Color(0.24f, 0.30f, 0.28f) : new Color(0.45f, 0.36f, 0.24f); for (int i = 0; i <= 8; i++) { float x = -0.47f + i * 0.1175f; Box(g, x - 0.008f, 0.04f, -0.10f, x + 0.008f, 2.08f, -0.085f); } foreach (float y in new[] { 0.04f, 0.9f, 1.05f, 2.04f }) Box(g, -0.48f, y, -0.105f, 0.48f, y + 0.035f, -0.08f, MATTE, true); }
        if (!drawn) for (int i = 0; i < h / 11 % 4; i++) Shoes(0.62f + i % 2 * 0.24f, -0.34f - i / 2 * 0.3f, 0); if (!drawn && h / 7 % 3 == 0) Plant(-0.78f, -0.24f, 0.9f, false);
        doors[k] = (W(0f, 0f, -0.75f), YawOf(2)); int unitNo = k; Spot(0f, -0.65f, 1.0f, () => mine ? "Go in: " + no + ", your home" : open ? "The door is open. Look in" : "Knock at " + no, q => Interiors.AtFlat(p, floor, unitNo));
    }

    // The foot of the tower and every storey of it are laid out alike (SlabPlan; x counts from the spot before the lifts): the wall of the shafts at SX, the lobby before it SZ deep, the running lift further in
    const float SX = -SlabPlan.W + SlabPlan.SHAFT - SlabPlan.DOORX, SZ = SlabPlan.LOBBY;
    void SlabLifts(float h)
    {
        float z = SlabPlan.LIFT1 - SlabPlan.ZF, w = SlabPlan.LIFTW * 0.5f + 0.01f; Hard(SX - 0.02f, -0.4f, -0.1f, -SX, 0f, SZ + 0.1f, true); Hard(SX - 0.14f, 0f, -0.1f, SX, h, z - w, true); Hard(SX - 0.14f, 0f, z + w, SX, h, SZ, true); Hard(SX - 0.14f, 2.12f, z - w, SX, h, z + w, true); Hard(SX, 0f, SZ, -SX, h, SZ + 0.14f, true);
        var a0 = Put(SX, z, 3); var c = Put(0f, 0.75f); lift = (f.o, Mathf.RoundToInt(Yaw(f.z) / 90f), false); f = c; landing = W(0f, 0f, -0.95f); f = a0;
        Box(Dark, SX - 0.34f, 0f, z - w - 0.4f, SX - 0.02f, 2.5f, z - w); Box(Dark, SX - 0.34f, 0f, z + w, SX - 0.02f, 2.5f, z + w + 0.4f); Box(Dark, SX - 0.34f, 2.1f, z - w, SX - 0.02f, 2.5f, z + w, MATTE, true); Box(Dark, SX - 0.34f, -0.12f, z - w, SX - 0.02f, -0.002f, z + w); Box(Steel, SX - 0.15f, -0.01f, z - w, SX, 0.004f, z + w, GLOSS);   // the shaft's edge behind the doors
        liftDoor = W(SX, 0f, z - SlabPlan.LIFTW * 0.5f);
    }
    public Vector3? liftDoor;   // the painted doors of that lift, which are left out while the real ones stand there (City.OpenDoor)
    IEnumerator Corridor()
    {
        if (Slab)
        {   // the lift lobby, the bridge and the open corridor of a housing block are drawn from outside already, with parapets, doors and windows: here is what carries and stops one, the light, and what can be done at the doors
            float h = p.floorH - 0.25f, xb = -SX + SlabPlan.GAP, zw = SlabPlan.ZW - SlabPlan.ZF; ceiling = h; SlabLifts(h); entry = landing.Value; entryYaw = Yaw(f.x);
            Hard(SX, 0f, -0.1f, -SX, 1.05f, 0.14f, true); Hard(-SX - 0.18f, 0f, zw, -SX, 1.05f, SZ, true); Hard(-SX, -0.4f, -0.1f, R, 0f, zw + 0.1f, true); Hard(-SX, 0f, -0.1f, R, 1.02f, 0.13f, true); Hard(-SX, 0f, zw - 0.12f, xb, 1.02f, zw + 0.02f, true); Hard(xb, 0f, zw - 0.02f, R, h, zw + 0.1f, true); Hard(R - 0.18f, 0f, 0f, R, h, zw, true);
            Light(SX, 0f, -SX, SZ, 0f, h, 5f, 1.1f, false); Light(-SX, 0f, R, zw, 0f, h, 5f, 1.2f, false); Spot(-0.55f, SZ - 0.7f, 1.0f, "Take the stairs", q => Interiors.ChooseFloor(p, floor, fl => Interiors.Go(p, fl, -1, true))); yield return null;
            for (int k = 0; k < 6; k++) { var w = Put(xb + k * SlabPlan.U + SlabPlan.DOOR0 + SlabPlan.DOORW * 0.5f, zw); Doorway(k, true, White); f = w; } if (rnd.Next(2) == 0) Person(Rnd(6f, 26f), 0.55f, rnd.Next(2) * 2, rnd.Next(2) == 0 ? Who.Elder : Who.Guest); yield break;
        }
        if (p.kind == PlaceKind.Flats)
        {   // a walk-up: a corridor behind the front rooms' windows, stairs at its end
            float h = 2.75f, z1 = a + 1.7f; Color c = new Color(0.82f, 0.80f, 0.72f); M = 0.55f; z1 = a + 1.6f; Ground(); Outline(h, c, Row(l + 2.6f, r, 1.0f, 2.2f, 1.5f, 3.2f), null, null, null); Room(l, a, r, z1, h, Lay.Tiles, new Color(0.60f, 0.52f, 0.44f), White, 4.2f); WallX(z1, l, r, h, 0.12f, c, c); yield return null; float U = (r - l) / 6f; for (int k = 0; k < 6; k++) { var w = Put(l + k * U + 0.72f, z1); Doorway(k, false, Any(new[] { Teak, new Color(0.26f, 0.38f, 0.34f), new Color(0.40f, 0.22f, 0.18f) })); f = w; }
            StairFoot(r, a + 0.8f, 1); entry = landing.Value; entryYaw = Yaw(-f.x); yield break;
        }
        // a corridor in the middle, homes on both sides, lifts at its left end
        float H = 2.75f, X0, X1, Z0, Z1; Inner(out X0, out X1, out Z0, out Z1); bool hotel = p.kind == PlaceKind.Hotel; float m = (Z0 + Z1) * 0.5f, c0 = m - 0.85f, c1 = m + 0.85f, core = X0 + CORE; Color wall = hotel ? new Color(0.74f, 0.66f, 0.54f) : new Color(0.86f, 0.84f, 0.80f), door = hotel ? new Color(0.34f, 0.20f, 0.13f) : new Color(0.42f, 0.32f, 0.24f); ceiling = H; dark = true;
        Ground(); Room(X0, c0, X1, c1, H, hotel ? Lay.Carpet : Lay.Tiles, hotel ? new Color(0.42f, 0.16f, 0.16f) : new Color(0.70f, 0.67f, 0.62f), White, 4f); WallX(c0 - 0.12f, X0, X1, H, 0.12f, wall, wall); LiftWall(c1, X0, core, X0 + 1.05f, H, wall); WallX(c1, core, X1, H, 0.12f, wall, wall); WallZ(X0 - 0.12f, c0, c1, H, 0.12f, wall, wall); WallZ(X1, c0, c1, H, 0.12f, wall, wall); yield return null;
        int n = Units; for (int k = 0; k < n; k++) { UnitSpan(k, out float a0, out float a1, out bool front); float off = hotel ? 0.68f : a1 - a0 < 3.9f ? 0.72f : 0.85f; var w = Put(front ? a1 - off : a0 + off, front ? c0 : c1, front ? 2 : 0); if (hotel) HotelDoor(k, door); else Doorway(k, false, door); f = w; if (k % 5 == 4) yield return null; }
        if (hotel) { Picture(X1 - 0.02f, 1.3f, m, 1, 0.9f, 0.7f, new Color(0.20f, 0.42f, 0.46f)); Person(Rnd(X0 + 5f, X1 - 3f), m + 0.3f, 1, Who.Cleaner); } else { Plant(X1 - 0.35f, m, 1.4f); if (rnd.Next(2) == 0) Person(Rnd(core + 1f, X1 - 2f), m, 1, Who.Guest); }
        entry = W(X0 + 1.05f, 0f, m - 0.1f); entryYaw = Yaw(f.x);
    }
    const float CORE = 3.9f;   // width of the lifts at the end of a middle corridor
    public int Units => p.kind == PlaceKind.Hotel ? 14 : Homes.PerFloor;
    // the clear space of an upper storey (some buildings are slimmer above than at the street)
    public void Inner(out float x0, out float x1, out float z0, out float z1)
    {
        float s0 = 0.27f, f0 = 0.27f, b0 = 0.27f; if (p.kind == PlaceKind.Condo) s0 = 0.98f; else if (p.kind == PlaceKind.Hotel && Up) { s0 += 1f; f0 += 1.5f; b0 += 3f; } else if (Crown) s0 = f0 = b0 = 3.8f; x0 = L + s0; x1 = R - s0; z0 = f0; z1 = D - b0;
    }
    bool Crown => p.kind == PlaceKind.Office && p.floors > 18 && floor >= 5 && R - L > 20f && D > 20f;   // a high tower stands on a broader foot of five storeys
    // where unit k lies along the corridor, and on which side
    void UnitSpan(int k, out float a0, out float a1, out bool front)
    {
        Inner(out float x0, out float x1, out _, out _); int nf = p.kind == PlaceKind.Hotel ? 8 : 3, nb = Units - nf; front = k < nf; float from = front ? x0 : x0 + CORE, U = (x1 - from) / (front ? nf : nb); int i = front ? k : k - nf; a0 = from + i * U; a1 = a0 + U;
    }
    void HotelDoor(int k, Color leaf)
    {
        string no = (floor + 1).ToString() + (k + 1).ToString("00"); int h = Hash(p.id, floor, k + 40); bool vacant = h % 5 == 0; Box(leaf * 0.6f, -0.5f, 0f, -0.02f, 0.5f, 2.13f, 0f); Box(leaf, -0.45f, 0f, -0.035f, 0.45f, 2.08f, -0.02f); Box(Gold, 0.33f, 0.98f, -0.07f, 0.39f, 1.08f, -0.035f, GLOSS); Text(no, CityArt.YELLOW, 0f, 1.62f, -0.045f, 0, 0.09f, 0.4f); Box(vacant ? new Color(0.3f, 0.9f, 0.4f) : new Color(0.9f, 0.25f, 0.2f), 0.34f, 1.14f, -0.05f, 0.38f, 1.17f, -0.035f, SCREEN); if (!vacant && h % 3 == 0) Box(Red, 0.32f, 0.72f, -0.08f, 0.40f, 0.95f, -0.074f);
        doors[k] = (W(0f, 0f, -0.7f), YawOf(2)); int q = k; Spot(0f, -0.6f, 0.95f, () => vacant ? "Room " + no + " is free. Go in" : "Knock at room " + no, _ => { if (vacant) Interiors.Go(p, floor, q); else { Synth.At(Synth.Thud(), landing ?? entry, 0.5f, 1.4f); Hud.Toast(h % 2 == 0 ? "\"Not now, please!\"" : "Nobody answers", Hud.Note.Info); } });
    }

    // ---------- lobbies ----------
    IEnumerator Lobby()
    {
        if (Slab)
        {   // the foot of the lift tower: one steps out straight into the void deck
SlabLifts(p.groundH); walkOut = true; entry = landing.Value; Light(SX, 0f, -SX, SZ, 0f, 2.6f, 9f, 1f, false); yield break;
        }
        if (p.kind == PlaceKind.Flats)
        {   // the stairwell of a walk-up: letterboxes, a notice board, somebody's bicycle
            float h = 2.75f, d = Mathf.Min(D - 0.8f, 5.2f); Color c = new Color(0.80f, 0.79f, 0.72f); float x0 = -2.2f, x1 = 3.2f; Ground(); ceiling = h; dark = true; Room(x0, 0.7f, x1, d, h, Lay.Tiles, new Color(0.56f, 0.44f, 0.38f), White, 3f); WallX(0.58f, x0, x1, h, 0.12f, c, c, Way(0f, 1.1f, 2.15f)); WallX(d, x0, x1, h, 0.12f, c, c); WallZ(x0 - 0.12f, 0.58f, d, h, 0.12f, c, c); WallZ(x1, 0.58f, d, h, 0.12f, c, c); Door(0f, 0.7f, 1.1f, 2.15f, false, new Color(0.30f, 0.38f, 0.34f)); StairFoot(2.35f, d - 0.02f, 0);
            Cabinet(x0 + 0.46f, 1.2f, 3, 1.8f, 1.4f, new Color(0.46f, 0.50f, 0.52f)); Text(p.name.ToUpperInvariant(), CityArt.GREEN, x0 + 0.02f, 2.0f, 2.1f, 1, 0.14f, 2.2f); Board(-1.0f, 1.0f, d, 0, 1.3f, 0.9f, new Color(0.62f, 0.48f, 0.32f)); Plant(x1 - 0.3f, 1.1f); Extinguisher(0.3f, d, 0); Bicycle(-1.4f, d - 0.75f, 1); yield break;
        }
        float H = Mathf.Min(p.groundH - 0.45f, 4.2f), X0, X1, Z0, Z1; Inner(out X0, out X1, out Z0, out Z1); Color wall = p.kind == PlaceKind.Hotel ? new Color(0.78f, 0.68f, 0.52f) : p.kind == PlaceKind.Office ? new Color(0.80f, 0.79f, 0.77f) : new Color(0.86f, 0.83f, 0.77f), stone = p.kind == PlaceKind.Hotel ? new Color(0.60f, 0.50f, 0.40f) : new Color(0.62f, 0.61f, 0.60f), dark2 = new Color(0.27f, 0.22f, 0.19f);
        bool office = p.kind == PlaceKind.Office; float face = LiftFace, lx = LiftX();
        Ground(); ceiling = H; float back = Mathf.Min(face, Z1); Room(X0, a, X1, back, H, Lay.Tiles, stone, White, 3.8f); bool clear = p.kind != PlaceKind.Office; float dw = p.kind == PlaceKind.Hotel ? 3.2f : 2.4f;
        // the front: glass on both sides of the door where the building has it
        var glass = new List<Gap> { Way(0f, dw, 2.65f) }; for (float x = X0 + 1.6f; x < X1 - 1.4f; x += 3.6f) if (Mathf.Abs(x) > (office ? 7.6f : dw * 0.5f + 1.6f)) glass.Add(Window(x, 2.6f, 0.35f, 3.1f)); WallX(M, X0 - 0.12f, X1 + 0.12f, H, T, wall, wall, glass.ToArray()); WallZ(X0 - 0.12f, a, back, H, 0.12f, wall, wall); WallZ(X1, a, back, H, 0.12f, wall, wall); Door(0f, a, dw, 2.65f, clear, p.kind == PlaceKind.Hotel ? Gold : Steel); yield return null;
        // the back wall with the lifts, and a panel of darker stone around them
        LiftWall(back, X0, X1, lx, H, wall); Box(dark2, lx - 0.95f, 2.5f, back - 0.03f, lx + 2.85f, H, back, GLOSS); foreach (float x in new[] { lx - 0.95f, lx + 0.8f, lx + 2.7f }) Box(dark2, x, 0f, back - 0.03f, x + 0.15f, 2.5f, back, GLOSS); Text("LIFTS", CityArt.BLACK, lx + 0.95f, 2.75f, back - 0.045f, 0, 0.2f, 2f);
        // the desk
        float rx = Mathf.Clamp(lx > 0f ? lx - 5.5f : lx + 6.6f, X0 + 2.6f, X1 - 2.6f); Counter(rx, back - 1.75f, 0, 3.6f, dark2, stone * 1.2f, true, 1.08f, 0.65f); Person(rx, back - 0.65f, 0, Who.Suit, true); Text(p.name.ToUpperInvariant(), CityArt.BLACK, rx, 2.5f, back - 0.03f, 0, 0.26f, 4.4f);
        Rug(X0 + 3f, a + 2.8f, 3.4f, 2.8f, new Color(0.30f, 0.36f, 0.40f)); Sofa(X0 + 3f, a + 3.6f, 0, 2.1f, new Color(0.46f, 0.40f, 0.34f)); Sofa(X0 + 0.95f, a + 2.4f, 3, 1.5f, new Color(0.46f, 0.40f, 0.34f)); Table(X0 + 3f, a + 2.5f, 0, 1.1f, 0.6f, 0.4f, dark2, Steel); Plant(X0 + 0.5f, a + 0.5f, 1.7f); Plant(X1 - 0.5f, a + 0.5f, 1.7f); yield return null;
        if (X1 - X0 > 20f)
        {   // columns, a long bench between plants, something to look at on the side walls
            foreach (float x in new[] { X0 + (X1 - X0) * 0.27f, X0 + (X1 - X0) * 0.73f }) foreach (float z in new[] { a + 3.2f, back - 3.4f }) { if (Mathf.Abs(x - rx) < 2.6f && z > back - 4f || Mathf.Abs(x - lx - 0.9f) < 3f) continue; Box(stone * 1.15f, x - 0.32f, 0f, z - 0.32f, x + 0.32f, H, z + 0.32f, GLOSS); Box(dark2, x - 0.35f, 0f, z - 0.35f, x + 0.35f, 0.18f, z + 0.35f, GLOSS); Hard(x - 0.32f, 0f, z - 0.32f, x + 0.32f, H, z + 0.32f, true); }
            float bx = X1 - 1.1f, bz = back - 2.6f; Bench(bx, bz, 1, 2.6f, dark2); Plant(bx, bz - 1.75f, 1.5f); Plant(bx, bz + 1.75f, 1.5f); Picture(X0, 1.3f, back - 2.8f, 3, 2.6f, 1.5f, new Color(0.18f, 0.40f, 0.52f)); if (p.kind == PlaceKind.Hotel) Picture(X1, 1.3f, bz, 1, 2.6f, 1.5f, new Color(0.62f, 0.40f, 0.18f));
            // a small coffee bar in the front corner
            float kx = X1 - 2.2f; if (office) { Counter(kx, a + 2.4f, 2, 2.8f, dark2, White); Person(kx, a + 1.2f, 2, Who.Shop, true); WallShelf(kx + 1.3f, a + 0.36f, 2, 2.6f, 1.9f, Oak, packs, 0.12f); Text("KOPI BAR", CityArt.YELLOW, kx, 2.45f, a + 0.03f, 2, 0.22f, 2.4f); Spot(kx, a + 3.1f, 1.5f, "Something to drink", _ => Trade.Open(p, "kiosk")); foreach (float x in new[] { kx - 3.6f, kx - 5.6f }) { RoundTable(x, a + 2.2f, 0.4f, 0.74f, White, Dark); Chair(x - 0.7f, a + 2.2f, 3, Oak, Dark); Chair(x + 0.7f, a + 2.2f, 1, Oak, Dark); } SitOn(kx - 4.3f, a + 2.2f, 3, Who.Suit); }
        }
        if (p.kind == PlaceKind.Hotel)
        {
            Spot(rx, back - 2.2f, 1.7f, () => "Reception: " + p.name, _ => Trade.Open(p)); Sofa(X1 - 3f, a + 3.6f, 0, 2.1f, new Color(0.40f, 0.16f, 0.16f)); Table(X1 - 3f, a + 2.5f, 0, 1.1f, 0.6f, 0.4f, dark2, Gold); SitOn(X1 - 3.4f, a + 3.75f, 0, Who.Guest); Person(X1 - 5.2f, a + 2f, 3, Who.Guest, false, false, 0f, Human.Thing.Phone); Rug(0f, (a + back) * 0.5f, 3f, back - a - 5f, new Color(0.44f, 0.15f, 0.15f)); for (int i = 0; i < 3; i++) Clock(rx - 1.2f + i * 1.2f, 2.0f, back, 0); Rod(Gold, 0f, H - 1.1f, back * 0.5f, 0f, H, back * 0.5f, 0.02f); for (int i = 0; i < 8; i++) { float q = i * Mathf.PI / 4f; Ball(new Color(1f, 0.92f, 0.74f), Mathf.Cos(q) * 0.6f, H - 1.0f, back * 0.5f + Mathf.Sin(q) * 0.6f, 0.1f, 0.12f, 0.1f, 8, SCREEN); Rod(Gold, 0f, H - 1.1f, back * 0.5f, Mathf.Cos(q) * 0.6f, H - 1.1f, back * 0.5f + Mathf.Sin(q) * 0.6f, 0.015f); }
        }
        else if (office)
        {   // turnstiles nobody checks at the moment, a board with the tenants
            for (int i = 0; i < 4; i++) { float x = lx - 1.6f + i * 1.7f; Block(Steel, x - 0.1f, 0f, back - 4.4f, x + 0.1f, 0.98f, back - 3.2f, GLOSS); if (i < 3) Box(new Color(0.3f, 0.9f, 0.5f), x - 0.03f, 0.985f, back - 4.3f, x + 0.03f, 0.99f, back - 4.1f, SCREEN); } var q = Put(X1 - 0.02f, (a + back) * 0.5f, 1); Box(Dark, -1.2f, 0.9f, -0.04f, 1.2f, 2.7f, 0f, GLOSS, true); for (int i = 0; i < 7; i++) { int fl = 1 + i * Mathf.Max(1, (p.floors - 1) / 7); if (fl < p.floors) Text((fl + 1) + "  " + Tenant(p, fl).ToUpperInvariant(), CityArt.BLACK, 0f, 2.5f - i * 0.23f, -0.045f, 0, 0.1f, 2.2f); } f = q; Person(X0 + 2.4f, a + 4.6f, 1, Who.Suit, false, false, 0f, Human.Thing.Phone); SitOn(X0 + 3.3f, a + 3.75f, 0, Who.Suit); Spot(rx, back - 2.2f, 1.5f, "Ask at the desk", _ => Hud.Talk(null, "Front desk", Tenant(p, 1) + " is on level 2, and so on upwards. The lifts are " + (lx > rx ? "to your right." : "to your left.")));
        }
        else
        {
            Cabinet(X1 - 0.47f, back - 0.6f, 1, 2.4f, 1.5f, new Color(0.40f, 0.33f, 0.27f)); Text("RESIDENTS", CityArt.BLACK, X1 - 0.02f, 1.9f, back - 1.8f, 3, 0.14f, 2f); Picture(rx, 1.35f, back, 0, 1.6f, 0.9f, new Color(0.24f, 0.44f, 0.40f)); if (rnd.Next(2) == 0) SitOn(X0 + 2.6f, a + 3.75f, 0, Who.Elder); Spot(rx, back - 2.2f, 1.5f, "Ask the concierge", _ => Hud.Talk(null, "Concierge", Homes.Mine.place == p ? "Welcome home. " + Homes.Mine.Unit + ", the lift is on your left." : "Good " + (DayNight.Hours < 12f ? "morning" : DayNight.Hours < 18f ? "afternoon" : "evening") + ". Whom are you visiting? The pool is for residents only, I am afraid."));
        }
    }
    // the lifts stand on top of each other: their place on the upper storeys decides where they are in the lobby
    float LiftX() { if (p.kind == PlaceKind.Office) return -0.95f; new Shell(p, 1, -1).Inner(out float x0, out _, out _, out _); return x0 + 1.05f; }
    float LiftFace { get { if (p.kind == PlaceKind.Office) return Mathf.Clamp(D * 0.5f, 6.5f, 13f); var up = floor == 0 ? new Shell(p, 1, -1) : this; up.Inner(out _, out _, out float z0, out float z1); return (z0 + z1) * 0.5f + 0.85f; } }
    // the lowest flight of a staircase that goes up behind a wall: one takes it by choosing a storey. At x against the wall at z, looking to -z unturned
    void StairFoot(float x, float z, int rot)
    {
        var k = Put(x, z, rot); Color c = new Color(0.58f, 0.56f, 0.52f); for (int i = 0; i < 7; i++) Box(c * (i % 2 == 0 ? 1f : 0.93f), -0.5f, 0f, -1.4f + i * 0.2f, 0.5f, (i + 1) * 0.17f, -1.2f + i * 0.2f); Hard(-0.5f, 0f, -1.25f, 0.5f, 1.2f, 0f); foreach (float e in new[] { -0.5f, 0.5f }) { Rod(Mid, e, 0.9f, -1.4f, e, 2.0f, -0.05f, 0.022f, -1f, 6); Rod(Mid, e, 0f, -1.4f, e, 0.9f, -1.4f, 0.02f, -1f, 6); } Box(Dark, -0.5f, 1.19f, -0.012f, 0.5f, 2.6f, 0f); Text("STAIRS", CityArt.GREEN, 0f, 2.35f, -0.02f, 0, 0.12f, 0.9f);
        landing = W(0f, 0f, -1.95f); Spot(0f, -1.7f, 1.3f, "Take the stairs", q => Interiors.ChooseFloor(p, floor, fl => Interiors.Go(p, fl, -1, true))); f = k;
    }
    void Bicycle(float x, float z, int rot) { var k = Put(x, z, rot); Color c = Any(packs); foreach (float q in new[] { -0.5f, 0.5f }) { for (int i = 0; i < 14; i++) { float a0 = i * Mathf.PI / 7f, a1 = (i + 1) * Mathf.PI / 7f; Rod(Dark, 0f, 0.33f + Mathf.Sin(a0) * 0.31f, q + Mathf.Cos(a0) * 0.31f, 0f, 0.33f + Mathf.Sin(a1) * 0.31f, q + Mathf.Cos(a1) * 0.31f, 0.018f, -1f, 5, MATTE, false); } } Rod(c, 0f, 0.33f, 0.5f, 0f, 0.75f, 0.22f, 0.016f, -1f, 6); Rod(c, 0f, 0.33f, 0.5f, 0f, 0.3f, 0.05f, 0.016f, -1f, 6); Rod(c, 0f, 0.3f, 0.05f, 0f, 0.85f, 0.25f, 0.016f, -1f, 6); Rod(c, 0f, 0.3f, 0.05f, 0f, 0.75f, -0.38f, 0.018f, -1f, 6); Rod(c, 0f, 0.74f, 0.22f, 0f, 0.78f, -0.38f, 0.016f, -1f, 6); Rod(c, 0f, 0.33f, -0.5f, 0f, 0.95f, -0.36f, 0.018f, -1f, 6); Rod(Dark, -0.27f, 0.98f, -0.34f, 0.27f, 0.98f, -0.34f, 0.014f, -1f, 6); Box(Dark, -0.06f, 0.85f, 0.15f, 0.06f, 0.9f, 0.4f); Hard(-0.15f, 0f, -0.8f, 0.15f, 0.95f, 0.8f); f = k; }

    // ---------- offices ----------
    static readonly string[] firmA = { "Merlion", "Straits", "Angsana", "Hornbill", "Tembusu", "Equator", "Lantern", "Kestrel", "Seraya", "Monsoon", "Orchid", "Pandan", "Banyan", "Southwind", "Raintree" }, firmB = { "Shipping", "Actuaries", "Software", "Reinsurance", "Architects", "Logistics", "Tuition Centre", "Law Chambers", "Commodities", "Dental Supplies", "Travel", "Accounting", "Air Conditioning", "Media" };
    public static string Tenant(Place p, int floor) { int h = Hash(p.id, floor, 77); return floor < 1 ? "Lobby" : firmA[h % firmA.Length].Replace("Merlion", "Harbourline") + " " + firmB[h / 97 % firmB.Length]; }
    IEnumerator OfficeFloor()
    {
        Inner(out float X0, out float X1, out float Z0, out float Z1); float h = 2.75f, zc = LiftFace; bool cut = Z1 > zc + 9.5f; if (cut) Z1 = zc + 8f;   /* the rear of a deep building belongs to another tenant */ Color c = new Color(0.86f, 0.86f, 0.84f), accent = Any(new[] { new Color(0.16f, 0.36f, 0.50f), new Color(0.50f, 0.26f, 0.18f), new Color(0.20f, 0.42f, 0.32f), new Color(0.40f, 0.26f, 0.44f) }); ceiling = h; Ground(); Room(X0, Z0, X1, Z1, h, Lay.Carpet, new Color(0.40f, 0.43f, 0.46f), White, 4.2f, 0f, 1.15f); yield return null;
        Gap[] Win(float p0, float p1) => Row(p0, p1, 0.75f, 2.45f, 2.5f, 3f); WallX(Z0 - 0.12f, X0 - 0.12f, X1 + 0.12f, h, 0.12f, c, c, Win(X0, X1)); WallX(Z1, X0 - 0.12f, X1 + 0.12f, h, 0.12f, c, c, cut ? null : Win(X0, X1)); if (cut) { Box(accent * 0.6f, X0 + 3f, 0f, Z1 - 0.02f, X0 + 4.06f, 2.15f, Z1); Text(Tenant(p, floor + 40).ToUpperInvariant(), CityArt.WHITE, X0 + 3.53f, 2.32f, Z1 - 0.03f, 0, 0.12f, 2.6f); } WallZ(X0 - 0.12f, Z0, Z1, h, 0.12f, c, c, Win(Z0, Z1)); WallZ(X1, Z0, Z1, h, 0.12f, c, c, Win(Z0, Z1)); yield return null;
        // the core: lifts in front, store rooms behind
        float cx0 = -2.6f, cx1 = 2.6f, cz1 = Mathf.Min(zc + 3.4f, Z1 - 1.4f); LiftWall(zc, cx0, cx1, -0.95f, h, accent); WallX(cz1, cx0, cx1, h, 0.12f, c, c); WallZ(cx0 - 0.12f, zc, cz1 + 0.12f, h, 0.12f, c, c); WallZ(cx1, zc, cz1 + 0.12f, h, 0.12f, c, c); string firm = Tenant(p, floor); Counter(0f, zc - 3.7f, 2, 2.4f, accent, White); Person(0f, zc - 4.75f, 2, Who.Suit, true); Text(firm.ToUpperInvariant(), CityArt.WHITE, 0f, 2.35f, zc - 5.3f, 2, 0.2f, 3.4f, 3.6f); WallX(zc - 5.42f, -1.9f, 1.9f, h, 0.1f, accent, accent);
        Spot(0f, zc - 3.1f, 1.5f, "Ask at the desk", _ => Hud.Talk(null, firm, Hash(p.id, floor, 3) % 2 == 0 ? "Do you have an appointment? Then please take a seat, somebody will come." : "The interviews are on Thursday. You may leave your papers here.")); yield return null;
        // a glass meeting room in a corner
        float mx = X0 + 4.6f, mz = Z0 + 3.8f; bool meet = X1 - X0 > 14f && zc - Z0 > 6f; if (meet) { GlassX(mz, X0, mx - 1f, 0f, h); Hard(X0, 0f, mz - 0.03f, mx - 1f, h, mz + 0.03f); GlassZ(mx, Z0, mz, 0f, h); Hard(mx - 0.03f, 0f, Z0, mx + 0.03f, h, mz); foreach (float x in new[] { X0 + 0.02f, X0 + 1.8f, mx - 1f }) Box(Dark, x - 0.02f, 0f, mz - 0.025f, x + 0.02f, h, mz + 0.025f); Box(Dark, mx - 0.02f, 0f, mz - 0.02f, mx + 0.02f, h, mz + 0.02f); Table(X0 + 2.1f, Z0 + 1.9f, 0, 2.6f, 1.1f, 0.74f, Oak, Dark); for (int i = 0; i < 3; i++) { OfficeChair(X0 + 1.2f + i * 0.9f, Z0 + 1.0f, 2); OfficeChair(X0 + 1.2f + i * 0.9f, Z0 + 2.8f, 0); } }
        // the desks, face to face in pairs of rows, clear of the lift lobby
        int made = 0, staff = 0; for (float z = Z0 + 1.6f; z < Z1 - 2.2f && made < 72; z += 3.6f) for (float x = X0 + 2f; x < X1 - 1.2f && made < 72; x += 1.62f)
        {
            if (Mathf.Abs(x) < 4.1f && z > zc - 7f && z < cz1 + 1.6f || meet && x < mx + 1.2f && z < mz + 1.4f) continue; if (Mathf.RoundToInt((x - X0 - 2f) / 1.62f) % 5 == 4) continue;   // an aisle every four desks
            Desk(x, z, 0, 1.5f); Desk(x, z + 0.74f, 2, 1.5f); Box(accent * 0.9f, x - 0.75f, 0.74f, z + 0.355f, x + 0.75f, 1.15f, z + 0.385f); OfficeChair(x, z - 0.75f, 2); OfficeChair(x, z + 1.5f, 0); made += 2; if (staff < 4 && rnd.Next(5) == 0 && Hour > 7.5f && Hour < 20f) { Person(x, z - 0.75f, 2, Who.Suit, false, true, 0.5f); staff++; } if (made % 12 == 0) yield return null;
        }
        Cabinet(X1 - 0.46f, Z1 - 0.8f, 1, 2.2f, 1.2f, Grey); Plant(X1 - 0.5f, Z0 + 0.5f, 1.6f); Plant(X0 + 0.5f, Z1 - 0.5f, 1.6f); if (Z1 - cz1 > 2.6f) { Kitchen(1.1f, cz1 + 0.12f + 0.57f, 2, 2.2f, White, true); Picture(1.9f, 1.4f, cz1 + 0.12f, 2, 0.7f, 0.6f, accent); } /* the pantry behind the lifts */ entry = W(-0.95f, 0f, zc - 1f); entryYaw = Yaw(-f.z);
    }

    // ---------- flats ----------
    public int Style => Hash(p.id, floor, unit + 9);
    IEnumerator Flat()
    {
        hasDoor = true; bool mine = Mine(unit); if (Slab)
        {
            // as the building stands: behind the lift tower and its bridge six homes side by side, their front walls along the corridor (SlabPlan)
            float U = SlabPlan.U, x0 = L + SlabPlan.TOWER + SlabPlan.GAP + unit * U, zw = SlabPlan.ZW - SlabPlan.ZF, deep = D - zw; low = -0.4f; Hard(x0 - 0.2f, -0.4f, zw - 0.3f, x0 + U + 0.2f, 0f, D + 0.2f, true); var k = Put(x0, zw); yield return null; Home(U, deep, SlabPlan.DOOR0 + SlabPlan.DOORW * 0.5f, mine); f = k; yield break;
        }
        if (p.kind == PlaceKind.Flats) { M = 0.55f; float U = (r - l) / 6f, z0 = a + 1.72f; Ground(); var k = Put(l + unit * U, z0); yield return null; Studio(U, D - 0.67f - z0, new[] { Window(U * 0.5f, U - 1.0f, 0.95f, 2.25f) }, mine); f = k; yield break; }
        Inner(out _, out _, out float Z0, out float Z1); float m = (Z0 + Z1) * 0.5f; UnitSpan(unit, out float a0, out float a1, out bool front); Ground(); float w = a1 - a0; var q = front ? Put(a1, m - 0.97f, 2) : Put(a0, m + 0.97f); float d = front ? m - 0.97f - Z0 : Z1 - m - 0.97f; yield return null;
        if (p.kind == PlaceKind.Hotel) HotelRoom(w, d); else Studio(w, d, new[] { Window(w * 0.5f, w - 1f, 0.35f, 2.45f) }, mine); f = q;
    }
    void Way0(float x, Color c)
    {   // the flat's own front door, seen from inside
        Box(c * 0.6f, x - 0.53f, 0f, 0.20f, x + 0.53f, 2.15f, 0.215f); Box(c, x - 0.47f, 0f, 0.215f, x + 0.47f, 2.1f, 0.23f); Box(Steel, x - 0.41f, 0.95f, 0.23f, x - 0.36f, 1.08f, 0.28f, GLOSS); entry = W(x, 0f, 0.95f); entryYaw = Yaw(f.z); exit = W(x, 0f, 0.55f); landing = entry;
    }
    struct Taste { public Color wall, floor, sofa, wood, kitchen, spread; public Lay lay; }
    Taste Pick() { int h = Style; return new Taste { wall = new[] { new Color(0.88f, 0.86f, 0.80f), new Color(0.82f, 0.86f, 0.84f), new Color(0.90f, 0.84f, 0.76f), new Color(0.80f, 0.83f, 0.88f) }[h % 4], floor = h / 4 % 2 == 0 ? new Color(0.62f, 0.46f, 0.31f) : new Color(0.74f, 0.71f, 0.66f), lay = h / 4 % 2 == 0 ? Lay.Planks : Lay.Tiles, sofa = new[] { new Color(0.36f, 0.42f, 0.46f), new Color(0.52f, 0.34f, 0.24f), new Color(0.34f, 0.46f, 0.36f), new Color(0.62f, 0.58f, 0.50f) }[h / 8 % 4], wood = h / 32 % 2 == 0 ? Oak : Teak, kitchen = new[] { White, new Color(0.42f, 0.54f, 0.50f), new Color(0.70f, 0.56f, 0.40f) }[h / 64 % 3], spread = Any(cloth) }; }
    // what the owner can do with his things
    void Own(float bx, float bz, float fx, float fz, float wx, float wz, float sx, float sz)
    {
        Spot(bx, bz, 1.25f, "Your bed", q => Interiors.Own(HomeSpots.Bed, q, 0)); Spot(fx, fz, 1.0f, "Your fridge", q => Interiors.Own(HomeSpots.Fridge, q, 1)); Spot(wx, wz, 1.05f, "Your wardrobe", q => Interiors.Own(HomeSpots.Wardrobe, q, 2)); Spot(sx, sz, 0.95f, "Your safe", q => Interiors.Own(HomeSpots.Safe, q, 3));
    }
    void SafeBox(float x, float z, int rot) { var k = Put(x, z, rot); Block(new Color(0.25f, 0.28f, 0.30f), -0.24f, 0f, 0f, 0.24f, 0.56f, 0.44f); Box(new Color(0.32f, 0.35f, 0.38f), -0.20f, 0.05f, -0.015f, 0.20f, 0.51f, 0f, GLOSS); Rod(Steel, 0.05f, 0.3f, -0.05f, 0.05f, 0.3f, -0.015f, 0.045f, -1f, 12, GLOSS); Box(Steel, -0.12f, 0.24f, -0.05f, -0.09f, 0.36f, -0.015f, GLOSS); f = k; }

    // Two rooms, 4.4 x 9.1 m: the living room behind the corridor window, on the left behind it the kitchen and the bath with its louvres, on the right the bedroom
    void Home(float w, float d, float door, bool mine)
    {
        var t = Pick(); const float h = 2.7f; float x0 = 0.12f, x1 = w - 0.12f, z0 = 0.14f, z1 = d - 0.16f, p1 = 3.95f, bx = 1.62f, kz = 6.45f; ceiling = h; Color c = t.wall, wet = new Color(0.82f, 0.87f, 0.86f); int h0 = Style;
        Room(x0, z0, x1, p1, h, t.lay, t.floor, White, 3f); Room(x0, p1, bx, kz, h, Lay.Tiles, new Color(0.72f, 0.70f, 0.66f), White, 2.4f); Room(x0, kz, bx, z1, h, Lay.Tiles, new Color(0.60f, 0.66f, 0.66f), White, 2.4f); Room(bx, p1, x1, z1, h, t.lay, t.floor, White, 3.6f);
        Gap front = Window(2.82f, 1.9f, 0.95f, 2.2f), rear = Window(w - 1.45f, 2.0f, 0.95f, 2.25f), louvre = Window(0.725f, 0.65f, 1.35f, 2.1f); WallX(z0 - 0.1f, 0f, w, h, 0.1f, c, c, front); WallX(z1, 0f, w, h, 0.1f, c, c, louvre, rear); WallZ(0f, z0, z1, h, 0.12f, c, c); WallZ(x1, z0, z1, h, 0.12f, c, c);
        WallX(p1, bx, x1, h, 0.1f, c, c, Way(bx + 0.63f, 0.82f)); WallZ(bx, p1, z1, h, 0.1f, wet, c); WallX(kz, x0, bx, h, 0.08f, wet, wet, Way(1.20f, 0.70f)); Box(c, x0, 2.35f, p1, bx, h, p1 + 0.1f, MATTE, true); Way0(door, mine ? new Color(0.24f, 0.42f, 0.38f) : Teak);
        // the living room: a sofa across from the television, the table by the kitchen
        Rug(2.62f, 1.55f, 1.9f, 1.7f, Color.Lerp(t.sofa, t.spread, 0.5f)); Sofa(x1 - 0.90f, 1.52f, 1, 1.9f, t.sofa); Table(2.30f, 1.55f, 1, 0.95f, 0.5f, 0.40f, t.wood, Dark); Television(x0 + 0.42f, 1.95f, 3, 1.1f); Table(x1 - 0.62f, p1 - 0.42f, 0, 1.15f, 0.70f, 0.74f, t.wood, Dark); Chair(x1 - 0.95f, p1 - 1.02f, 2, t.wood, Dark); Chair(x1 - 0.32f, p1 - 1.02f, 2, t.wood, Dark); Plant(x1 - 0.26f, z0 + 0.26f, 1.2f); Shoes(1.72f, z0 + 0.20f, 2); Fan(2.05f, 1.95f, h);
        Picture(x1, 1.45f, 1.52f, 1, 1.1f, 0.7f, Any(packs)); Picture(x1 - 0.62f, 1.35f, p1, 0, 0.8f, 0.55f, Any(packs)); Picture(x0, 1.35f, 3.35f, 3, 0.55f, 0.75f, Any(packs)); Curtains(2.82f, 2.1f, 0.85f, 2.35f, z0 + 0.02f, 2, Color.Lerp(t.spread, White, 0.45f)); Mug(x1 - 0.85f, 0.74f, p1 - 0.45f, Any(packs)); if (!Prop("ceramic_vase_01", x1 - 0.45f, 0.74f, p1 - 0.35f, 0f, 0.6f)) Mug(x1 - 0.45f, 0.74f, p1 - 0.35f, White); if (h0 % 3 == 0) Prop("boombox", x0 + 0.24f, 0f, 2.95f, 90f);
        // kitchen and bath
        Kitchen(x0 + 0.58f, p1 + 0.16f, 3, kz - p1 - 0.22f, t.kitchen, true); Toilet(x0 + 0.64f, kz + 0.62f, 3); Basin(bx - 0.62f, z1 - 0.44f, 0); Shower(x0, z1 - 0.86f, 0, 0.72f); Box(new Color(0.84f, 0.84f, 0.80f), bx - 0.05f, 1.62f, kz + 0.35f, bx, 1.66f, kz + 1.05f, GLOSS, true); for (int i = 0; i < 2; i++) Box(Any(packs), bx - 0.03f, 1.20f, kz + 0.38f + i * 0.34f, bx - 0.01f, 1.62f, kz + 0.66f + i * 0.34f);   // towels
        // the bedroom
        float bedz = z1 - 1.02f; Bed(x1 - 2.06f, bedz, 1, 1.4f, t.spread, t.wood); SideTable(x1 - 0.42f, bedz - 1.02f, 1, t.wood); Wardrobe(x1 - 0.82f, p1 + 0.1f + 0.6f, 2, 1.45f, t.wood); SafeBox(bx + 0.1f + 0.46f, 6.35f, 3); Picture(x1, 1.5f, bedz, 1, 0.9f, 0.55f, Any(packs)); Curtains(w - 1.45f, 2.2f, 0.85f, 2.4f, z1 - 0.02f, 0, t.spread); AirCon(x1 - 0.9f, 2.25f, p1 + 0.1f, 2); Rug(2.25f, 6.0f, 0.8f, 1.3f, Color.Lerp(t.spread, White, 0.3f));
        if (mine) Own(x1 - 2.35f, bedz - 0.9f, x0 + 1.0f, kz - 0.5f, x1 - 0.82f, p1 + 1.1f, bx + 1.05f, 6.35f); else { SitOn(x1 - 0.72f, 1.25f, 1, rnd.Next(2) == 0 ? Who.Elder : Who.Guest); if (rnd.Next(2) == 0) Person(x0 + 1.05f, p1 + 1.2f, 1, Who.Guest); }
    }
    // one room and a bath, for the condominiums and walk-ups: the window takes the whole far side
    void Studio(float w, float d, Gap[] back, bool mine)
    {
        var t = Pick(); const float h = 2.7f; float x0 = 0.12f, x1 = w - 0.12f, z0 = 0.2f, z1 = d - 0.02f; Color c = t.wall; ceiling = h; bool narrow = w < 3.9f, small = !narrow && d < 5.4f; Room(x0, z0, x1, z1, h, t.lay, t.floor, White, 2.8f); WallX(z0 - 0.1f, 0f, w, h, 0.1f, c, c); WallX(z1, 0f, w, h, 0.1f, c, c, back); WallZ(0f, z0, z1, h, 0.12f, c, c); WallZ(x1, z0, z1, h, 0.12f, c, c); Way0(narrow ? 0.72f : 0.85f, mine ? new Color(0.24f, 0.42f, 0.38f) : Teak);
        float bw = narrow ? 1.45f : 1.75f, b0 = x1 - bw, bd = 1.95f; WallZ(b0 - 0.08f, z0, bd, h, 0.08f, c, new Color(0.80f, 0.86f, 0.86f), Way(1.35f, 0.75f)); WallX(bd, b0 - 0.08f, x1, h, 0.08f, new Color(0.80f, 0.86f, 0.86f), c); Toilet(x1 - 0.64f, 0.52f, 1); Basin(x1 - 0.44f, 1.32f, 1); Kitchen(x0 + 0.58f, 1.55f, 3, narrow ? 1.9f : 2.15f, t.kitchen, true);
        float bedz = d - 1.15f; Bed(x1 - 2.12f, bedz, 1, narrow ? 1.0f : 1.4f, t.spread, t.wood); float wz = 2.05f; Wardrobe(x1 - (narrow ? 0.65f : 0.85f), wz + 0.6f, 2, narrow ? 1.2f : 1.6f, t.wood); if (!narrow && !small) { Sofa(x0 + 0.9f, d - 1.15f, 3, 1.5f, t.sofa); Picture(x0, 1.45f, d - 1.15f, 3, 0.8f, 0.6f, Any(packs)); } else if (narrow) Chair(x0 + 0.35f, d - 0.7f, 3, t.wood, Dark);
        if (small) SafeBox(x0 + 0.46f, d - 0.45f, 3); else SafeBox(x1 - 0.46f, d - 2.42f, 1); Picture(x1, 1.4f, bedz, 1, 0.8f, 0.5f, Any(packs)); if (mine) Own(x1 - 2.3f, bedz - 0.3f, x0 + 0.95f, 1.55f + (narrow ? 1.6f : 1.85f), x1 - 0.85f, wz + 1.0f, small ? x0 + 0.95f : x1 - 0.85f, small ? d - 0.5f : d - 2.4f); else if (!narrow && !small) SitOn(x0 + 0.72f, d - 1.0f, 3, Who.Guest); else Person(w * 0.42f, d - 2.6f, 2, Who.Guest);
    }
    void HotelRoom(float w, float d)
    {
        const float h = 2.7f; float x0 = 0.08f, x1 = w - 0.08f, z0 = 0.2f, z1 = d - 0.02f; Color c = new Color(0.84f, 0.78f, 0.68f); ceiling = h; Room(x0, z0, x1, z1, h, Lay.Carpet, new Color(0.34f, 0.36f, 0.42f), White, 2.8f); WallX(z0 - 0.1f, 0f, w, h, 0.1f, c, c); WallX(z1, 0f, w, h, 0.1f, c, c, Window(w * 0.5f, 2.2f, 0.7f, 2.5f)); WallZ(0f, z0, z1, h, 0.08f, c, c); WallZ(x1, z0, z1, h, 0.08f, c, c); Way0(0.68f, new Color(0.34f, 0.20f, 0.13f));
        float b0 = x1 - 1.6f; WallZ(b0 - 0.08f, z0, 2.4f, h, 0.08f, c, White, Way(1.5f, 0.75f)); WallX(2.4f, b0 - 0.08f, x1, h, 0.08f, White, c); Toilet(x1 - 0.64f, 0.55f, 1); Basin(x1 - 0.44f, 1.3f, 1); Shower(x1 - 0.82f, 1.56f, 0, 0.8f); Wardrobe(x0 + 0.6f, 2.35f, 3, 1.0f, Teak); Bed(x1 - 2.12f, 4.5f, 1, 1.6f, new Color(0.56f, 0.24f, 0.22f), Teak); SideTable(x1 - 0.42f, 3.42f, 1, Teak); SideTable(x1 - 0.42f, 5.58f, 1, Teak); Table(x0 + 0.3f, 5.9f, 0, 0.5f, 1.1f, 0.74f, Teak, Dark); Chair(x0 + 0.85f, 5.9f, 1, new Color(0.56f, 0.24f, 0.22f), Dark); Picture(x1, 1.4f, 4.5f, 1, 1.2f, 0.7f, new Color(0.22f, 0.44f, 0.50f));
        Spot(x1 - 2.4f, 4.5f, 1.3f, "Take this room", _ => Trade.Open(p));
    }
}
