using UnityEngine;

// What is sold where. Interiors call Open at a counter.
public static class Trade
{
    public static bool Sells(PlaceKind k) => k == PlaceKind.GunDealer || k == PlaceKind.Hospital;
    public static void Open(Place p) { if (p == null) return; if (p.kind == PlaceKind.GunDealer) Hud.I.Show(Hud.Page.Guns); else if (p.kind == PlaceKind.Hospital) Hud.I.Show(Hud.Page.Hospital); }
}
