using System.Collections.Generic;
using UnityEngine;

// What stands where: the districts of the city and the place of every building one can use. The grid has 22 x 22 blocks, counted from the south-west corner.
public static partial class City
{
    public enum Look { Towers, Civic, Shophouses, Market, Harbour, Waterfront, Estate, Condo, Port, Workshops, Terraces, Business, Hills }
    // the paint of a housing estate: walls, the bands of its corridors, a second accent, front doors, and the colour of its number boards (a row of the letters picture)
    public class Paint { public Color wall, band, trim, door; public int row; }
    public class Area
    {
        public string name; public Look look; public int i0, j0, i1, j1, firstNo; public Paint paint; public int built;   // built: blocks of flats numbered so far
        public Vector3 Centre => new Vector3((BlockMin(i0) + BlockMin(i1) + BLOCK) * 0.5f, 0f, (BlockMin(j0) + BlockMin(j1) + BLOCK) * 0.5f);
        public bool Has(int i, int j) => i >= i0 && i <= i1 && j >= j0 && j <= j1;
    }
    static Color C(float r, float g, float b) => new Color(r, g, b);
    static Paint Coat(Color wall, Color band, Color trim, Color door, int row) => new Paint { wall = wall, band = band, trim = trim, door = door, row = row };
    public static readonly Area[] Areas =
    {
        new Area { name = "Dockside", look = Look.Port, i0 = 0, j0 = 0, i1 = 5, j1 = 4 },
        new Area { name = "Marina Front", look = Look.Waterfront, i0 = 6, j0 = 0, i1 = 14, j1 = 1 },
        new Area { name = "Harbour Gate", look = Look.Harbour, i0 = 6, j0 = 2, i1 = 14, j1 = 4 },
        new Area { name = "East Strand", look = Look.Condo, i0 = 15, j0 = 0, i1 = 21, j1 = 4 },
        new Area { name = "Foundry", look = Look.Workshops, i0 = 0, j0 = 5, i1 = 4, j1 = 8 },
        new Area { name = "Westmere", look = Look.Estate, i0 = 0, j0 = 9, i1 = 4, j1 = 14, firstNo = 401, paint = Coat(C(0.90f, 0.87f, 0.78f), C(0.70f, 0.30f, 0.20f), C(0.87f, 0.55f, 0.26f), C(0.42f, 0.20f, 0.14f), CityArt.ORANGE) },
        new Area { name = "Tanglewood", look = Look.Hills, i0 = 0, j0 = 15, i1 = 4, j1 = 21 },
        new Area { name = "Civic District", look = Look.Civic, i0 = 5, j0 = 5, i1 = 14, j1 = 6 },
        new Area { name = "Market Quarter", look = Look.Market, i0 = 5, j0 = 7, i1 = 8, j1 = 11 },
        new Area { name = "Old Town", look = Look.Shophouses, i0 = 5, j0 = 12, i1 = 8, j1 = 16 },
        new Area { name = "Downtown", look = Look.Towers, i0 = 9, j0 = 7, i1 = 14, j1 = 12 },
        new Area { name = "Highfield", look = Look.Estate, i0 = 9, j0 = 13, i1 = 14, j1 = 16, firstNo = 201, paint = Coat(C(0.90f, 0.91f, 0.90f), C(0.17f, 0.36f, 0.60f), C(0.47f, 0.66f, 0.80f), C(0.20f, 0.26f, 0.36f), CityArt.BLUE) },
        new Area { name = "Rivergate", look = Look.Business, i0 = 15, j0 = 5, i1 = 16, j1 = 16 },
        new Area { name = "Eastwater", look = Look.Estate, i0 = 17, j0 = 5, i1 = 21, j1 = 10, firstNo = 101, paint = Coat(C(0.88f, 0.89f, 0.82f), C(0.13f, 0.44f, 0.36f), C(0.60f, 0.73f, 0.38f), C(0.36f, 0.24f, 0.16f), CityArt.GREEN) },
        new Area { name = "Pearl Bay", look = Look.Condo, i0 = 17, j0 = 11, i1 = 21, j1 = 16 },
        new Area { name = "Northgate", look = Look.Estate, i0 = 5, j0 = 17, i1 = 11, j1 = 21, firstNo = 601, paint = Coat(C(0.92f, 0.89f, 0.84f), C(0.55f, 0.15f, 0.20f), C(0.86f, 0.58f, 0.52f), C(0.32f, 0.16f, 0.14f), CityArt.RED) },
        new Area { name = "The Terraces", look = Look.Terraces, i0 = 12, j0 = 17, i1 = 16, j1 = 21, firstNo = 21 },
        new Area { name = "Airport View", look = Look.Estate, i0 = 17, j0 = 17, i1 = 21, j1 = 21, firstNo = 801, paint = Coat(C(0.91f, 0.90f, 0.85f), C(0.37f, 0.26f, 0.48f), C(0.90f, 0.72f, 0.28f), C(0.26f, 0.22f, 0.30f), CityArt.PURPLE) },
    };
    public static Area AreaOf(int i, int j) { foreach (var a in Areas) if (a.Has(i, j)) return a; return Areas[0]; }
    // the district at a point; a road belongs to the block north-east of it, land beyond the last road to the nearest block
    public static Area AreaAt(Vector3 p) => AreaOf(Mathf.Clamp(Mathf.FloorToInt((p.x + HALF) / P), 0, N - 1), Mathf.Clamp(Mathf.FloorToInt((p.z + HALF) / P), 0, N - 1));
    static void ResetPlan() { foreach (var a in Areas) a.built = 0; used.Clear(); shopNo = 0; }

    // no two places have the same name: a second one gets its street, too
    static readonly HashSet<string> used = new HashSet<string>();
    static string StreetOf(Site s) { int side = s.side; var b = s.b; return Nav.Road(side == 0 ? b.j : side == 1 ? b.i + 1 : side == 2 ? b.j + 1 : b.i, side % 2 == 1); }
    static string Unique(string name, Site s) { if (used.Add(name)) return name; string n = name + ", " + StreetOf(s); for (int k = 2; !used.Add(n); k++) n = name + " " + k; return n; }

    static Site Ground(Work o, int face) => new Site(o, Rect.MinMaxRect(o.b.x0 + WALK, o.b.z0 + WALK, o.b.x1 - WALK, o.b.z1 - WALK), face);

    static void Fill(Work o)
    {
        var b = o.b; int face = (b.i * 3 + b.j * 5 + b.i * b.j) & 3; if (Fixed(o)) return; var s = Ground(o, face); float r = GameKit.Rf(0f, 1f);
        switch (b.area.look)
        {
            case Look.Towers: if (r < 0.10f) Plaza(s); else Lots(s, r < 0.70f ? 1 : 2, 0.75f, 16, 44); break;
            case Look.Civic: if (r < 0.25f) Park(s); else if (r < 0.40f) Plaza(s); else Lots(s, r < 0.7f ? 1 : 2, 0.15f, 5, 11); break;
            case Look.Shophouses: OldTown(s); break;
            case Look.Market: if (r < 0.10f) CarPark(s); else Lots(s, r < 0.45f ? 2 : 4, 0f, 3, 9); break;
            case Look.Harbour: if (r < 0.10f) Park(s); else if (r < 0.18f) CarPark(s); else Lots(s, r < 0.6f ? 2 : 4, 0.45f, 5, 18); break;
            case Look.Waterfront: Promenade(s); break;
            case Look.Estate: Estate(s); break;
            case Look.Condo: if (r < 0.14f) Park(s); else Condo(s); break;
            case Look.Port: if (r < 0.30f) Containers(s); else if (r < 0.42f) Tanks(s); else Warehouses(s); break;
            case Look.Workshops: if (r < 0.15f) CarPark(s); else Factories(s); break;
            case Look.Terraces: if (r < 0.12f) Park(s); else TerraceBlock(s); break;
            case Look.Business: if (r < 0.12f) Plaza(s); else Lots(s, r < 0.5f ? 1 : 2, 0.55f, 7, 20); break;
            default: Forest(s); break;
        }
    }

    // ---------- the buildings one can use, block by block ----------
    static bool Fixed(Work o)
    {
        if (Viaduct(o)) return true;   // (TRANSIT: a park under the curves of the railway, Life/MetroPark.cs)
        Site S(int face) => Ground(o, face); const float H = 16.5f; var b = o.b;
        // half of a block: 0 the part at the street, 1 the part behind it (which looks at the street behind)
        Site Half(Site s, int k, float at = 15.5f) => k == 0 ? s.Part(-H, 0f, H, at) : s.Part(-H, at + 2f, H, 33f, 2);
        switch ((b.i, b.j))
        {
            // Downtown
            case (N / 2, N / 2): Plaza(S(0)); return true;
            case (13, 10): HospitalDoor = Hospital(S(3), "Central General Hospital", 9).door; return true;
            case (9, 12): PoliceDoor = PoliceHeadquarters(S(0)).door; return true;
            case (10, 9): Mall(S(1), "Meridian Galleria", 6, 0); return true;
            case (13, 8): Hotel(S(0), "Hotel Frangipani", 19, new Color(0.80f, 0.74f, 0.62f)); return true;
            case (12, 12): Bank(Half(S(0), 0), "Keris Bank"); Shops(Half(S(0), 1), 6, (PlaceKind.Convenience, "Night Owl 24"), (PlaceKind.Clothes, "Orchid & Loom")); return true;
            case (10, 11): Shops(Half(S(0), 0), 14, (PlaceKind.Convenience, "Corner 24"), (PlaceKind.Cycles, "Spoke & Crank"), (PlaceKind.Gym, "Iron House Gym")); Offices(Half(S(0), 1), "Tembusu House", 22); return true;
            case (11, 8): Offices(S(2), "One Hornbill Place", 44); return true;
            case (12, 11): Offices(S(1), "Straits Exchange", 38); return true;
            case (9, 9): Offices(S(0), "Kingfisher Tower", 31); return true;
            case (14, 7): Petrol(S(0)); return true;
            // Civic District
            case (6, 5): Library(S(2), "Central Library"); return true;
            case (8, 5): CityHall(S(2)); return true;
            case (9, 5): Park(S(0)); return true;
            case (10, 6): School(S(0), "Civic Secondary School", new Color(0.86f, 0.80f, 0.68f), new Color(0.52f, 0.14f, 0.16f)); return true;
            case (12, 5): Church(S(1)); return true;
            case (13, 6): Bank(Half(S(0), 0), "Island Savings Bank"); Shops(Half(S(0), 1), 5, (PlaceKind.Convenience, "Parliament Mart")); return true;
            case (7, 6): FireStation(S(3), "Civic District Fire Station"); return true;
            // Market Quarter
            case (6, 8): Hawker(Half(S(0), 0), "Market Street Food Centre"); Shops(Half(S(0), 1), 4, (PlaceKind.Clothes, "Kain & Co"), (PlaceKind.Convenience, "Sunrise Minimart")); return true;
            case (7, 10): Shops(Half(S(1), 0), 5, (PlaceKind.Gym, "Kettle & Rope Gym"), (PlaceKind.Outfitter, "Trailhead Outdoor")); Shops(Half(S(1), 1), 4, (PlaceKind.Clothes, "Batik Lane"), (PlaceKind.Cycles, "Two Wheels Lim")); return true;
            case (5, 9): Temple(S(3), "Temple of the Long Bridge"); return true;
            case (8, 7): CarShop(S(0), "Quarter Mile Motors"); return true;
            case (6, 11): Mosque(S(0), "Masjid Seri Angsana"); return true;
            // Old Town
            case (6, 14): Temple(S(0), "Temple of Quiet Rain"); return true;
            case (8, 15): Gopuram(S(3), "Sri Vetri Temple"); return true;
            case (7, 13): Hawker(Half(S(2), 0), "Old Town Hawker Centre"); ShophouseRow(S(2).Part(-H, 20.6f, H, 33f, 2)); return true;
            case (5, 15): OldTown(S(0), true); return true;                                             // the first gun dealer: a door in the back lane
            // Harbour Gate and Marina Front
            case (12, 3): Mall(S(2), "Harbour Walk", 5, 1); return true;
            case (9, 1): Hotel(S(0), "The Quayside Hotel", 15, new Color(0.88f, 0.87f, 0.83f)); return true;
            case (7, 3): Hawker(Half(S(0), 0), "Satay Pier"); Shops(Half(S(0), 1), 6, (PlaceKind.Convenience, "Harbour Mart"), (PlaceKind.Outfitter, "Rampart Outfitters")); return true;
            case (10, 4): Bank(Half(S(2), 0), "Straits Merchant Bank"); Shops(Half(S(2), 1), 8, (PlaceKind.Clothes, "Kebaya House"), (PlaceKind.Cycles, "Quayside Cycles")); return true;
            case (14, 3): Petrol(S(1)); return true;
            // Dockside
            case (4, 3): BusDepot(S(1), "Dockside Bus Depot"); return true;
            case (2, 3): Factories(S(0), true); return true;                                            // the second dealer: behind an industrial unit
            case (5, 4): Shops(Half(S(1), 0), 3, (PlaceKind.Outfitter, "Safe Hands Workwear")); Warehouse(Half(S(1), 1), 1); return true;
            case (5, 1): Petrol(S(2)); return true;
            case (0, 0): case (2, 0): Quay(S(0)); return true;
            // Foundry
            case (1, 6): CarShop(S(0), "Foundry Auto Works"); return true;
            case (3, 7): CarShop(S(1), "Tan Brothers Garage"); return true;
            case (4, 5): CarShop(S(2), "Hornbill Tyre & Brake"); return true;
            case (2, 7): Factories(S(0), true); return true;                                            // the third
            // East Strand
            case (16, 4): Petrol(S(2)); return true;
            case (20, 3): School(S(2), "East Strand Primary School", new Color(0.90f, 0.88f, 0.80f), new Color(0.12f, 0.42f, 0.46f)); return true;
            case (18, 2): Shops(Half(S(0), 0), 3, (PlaceKind.Convenience, "Strand Mart"), (PlaceKind.Gym, "Seaview Gym")); Condo(Half(S(0), 1)); return true;
            // Westmere
            case (2, 11): PolicePost(o, "Westmere Neighbourhood Police Post"); return true;
            case (1, 13): Estate(S(0), Half(S(0), 1)); Hawker(Half(S(0), 1), "Westmere Hawker Centre"); return true;
            case (3, 10): School(S(1), "Westmere Secondary School", new Color(0.88f, 0.84f, 0.74f), new Color(0.70f, 0.32f, 0.18f)); return true;
            case (3, 13): Estate(S(3), Half(S(3), 1)); Shops(Half(S(3), 1), 3, (PlaceKind.Convenience, "Ah Huat Minimart"), (PlaceKind.Cycles, "Heng Heng Bicycle")); return true;
            case (0, 12): Mosque(S(1), "Masjid Kampong Merbau"); return true;
            // Tanglewood
            case (1, 19): Camp(S(1), true); return true;
            case (2, 19): Camp(S(3), false); return true;
            // Highfield
            case (12, 15): Estate(S(2), Half(S(2), 1)); Hawker(Half(S(2), 1), "Highfield Hawker Centre"); return true;
            case (10, 14): School(S(0), "Highfield Primary School", new Color(0.88f, 0.90f, 0.92f), new Color(0.16f, 0.36f, 0.60f)); return true;
            case (13, 14): Library(S(3), "Highfield Library"); return true;
            case (11, 13): Estate(S(0), Half(S(0), 1)); Shops(Half(S(0), 1), 3, (PlaceKind.Convenience, "Highfield Mart"), (PlaceKind.Clothes, "Thimble & Thread")); return true;
            // Rivergate
            case (15, 9): Petrol(S(3)); return true;
            case (16, 7): Offices(S(1), "Rivergate Business Centre", 16); return true;
            case (15, 12): Shops(Half(S(3), 0), 7, (PlaceKind.Gym, "Riverside Fitness"), (PlaceKind.Convenience, "Rivergate Mart")); Offices(Half(S(3), 1), "Bulbul Court", 11); return true;
            // Eastwater
            case (18, 8): Mall(S(3), "Eastwater Mall", 5, 2); return true;
            case (20, 7): Hospital(S(1), "Eastwater Hospital", 7); return true;
            case (19, 5): PolicePost(o, "Eastwater Neighbourhood Police Post"); return true;
            case (20, 9): Estate(S(0), Half(S(0), 1)); Hawker(Half(S(0), 1), "Eastwater Food Village"); return true;
            case (17, 10): FireStation(S(3), "Eastwater Fire Station"); return true;
            case (19, 9): Estate(S(1), Half(S(1), 1)); Shops(Half(S(1), 1), 3, (PlaceKind.Convenience, "Pandan Mart"), (PlaceKind.Cycles, "Pandan Cycle")); return true;
            // Pearl Bay
            case (18, 14): Church(S(3)); return true;
            case (19, 12): Shops(Half(S(0), 0), 3, (PlaceKind.Convenience, "Pearl Mart"), (PlaceKind.Clothes, "Sarong Street")); Condo(Half(S(0), 1)); return true;
            case (17, 13): Hotel(S(3), "Pearl Bay Hotel", 12, new Color(0.84f, 0.80f, 0.78f)); return true;
            // Northgate
            case (8, 18): Mall(S(0), "Northgate Hub", 5, 3); return true;
            case (6, 19): Hospital(S(0), "Northgate Hospital", 6); return true;
            case (10, 19): PolicePost(o, "Northgate Neighbourhood Police Post"); return true;
            case (9, 20): Estate(S(0), Half(S(0), 1)); Hawker(Half(S(0), 1), "Northgate Hawker Centre"); return true;
            case (7, 21): School(S(0), "Northgate Secondary School", new Color(0.90f, 0.86f, 0.80f), new Color(0.55f, 0.15f, 0.20f)); return true;
            case (6, 17): Estate(S(2), Half(S(2), 1)); Shops(Half(S(2), 1), 3, (PlaceKind.Convenience, "Koel Minimart"), (PlaceKind.Cycles, "Swee Huat Bicycle")); return true;
            case (11, 21): CarShop(S(0), "Northgate Motor Service"); return true;
            // The Terraces
            case (14, 19): Temple(S(1), "Hall of Five Winds"); return true;
            case (13, 18): Shops(Half(S(0), 0), 3, (PlaceKind.Convenience, "Terrace Provisions"), (PlaceKind.Clothes, "Second Stitch")); Terrace(Half(S(0), 1)); return true;
            case (15, 21): Petrol(S(0)); return true;
            // Airport View
            case (19, 19): PolicePost(o, "Airport View Neighbourhood Police Post"); return true;
            case (18, 20): Estate(S(0), Half(S(0), 1)); Hawker(Half(S(0), 1), "Airport View Food Centre"); return true;
            case (21, 18): FireStation(S(3), "Airport View Fire Station"); return true;
            case (18, 18): Estate(S(1), Half(S(1), 1)); Shops(Half(S(1), 1), 3, (PlaceKind.Convenience, "Runway 24"), (PlaceKind.Outfitter, "Peak & Paddle")); return true;
            case (20, 20): Library(S(0), "Airport View Library"); return true;
            default: return false;
        }
    }
}
