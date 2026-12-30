using System.Collections.Generic;
using UnityEngine;

// The hawker centres: a big two-tier roof on columns, open on all sides, a row of stalls along the back and tables in front of it. What stands in the stalls and is seen from near by is in Life/HawkerHall.cs.
public static partial class City
{
    // ---------- food ----------
    static readonly string[] dishes = { "CHICKEN RICE", "LAKSA", "SATAY", "ROTI PRATA", "FISH SOUP", "KOPI & TEH", "CARROT CAKE", "NASI LEMAK", "WANTON MEE", "ROJAK", "BRIYANI", "SUGAR CANE", "CHAR KWAY TEOW", "ICE KACHANG", "POPIAH" };
    // a hawker centre: a big two-tier roof on columns, open on all sides, tables in front of a row of stalls
    static Place Hawker(Site s, string name)
    {
        float w = s.w * 0.5f, d = s.d; name = Unique(name, s); Color tiles = new[] { new Color(0.56f, 0.22f, 0.16f), new Color(0.15f, 0.36f, 0.40f), new Color(0.24f, 0.40f, 0.24f) }[(s.b.i + s.b.j) % 3]; const float E = 4.4f; float zs = d - 4.2f;
        s.Flat(new Color(0.55f, 0.50f, 0.44f), -w, 0f, w, d, 0.014f, 0.3f); s.Pitched(tiles, WHITE, -w, 0.6f, w, d - 0.6f, E, 2.4f, 0.6f); s.Box(tiles, -w * 0.72f, E + 1.7f, d * 0.5f - 2.2f, w * 0.72f, E + 2.7f, d * 0.5f + 2.2f); s.Pitched(tiles, WHITE, -w * 0.72f, d * 0.5f - 2.2f, w * 0.72f, d * 0.5f + 2.2f, E + 2.7f, 1.2f, 0.7f);
        foreach (float z in new[] { 0.9f, zs - 1.6f }) for (int k = 0; k < 7; k++) { float x = -w + 0.6f + k * (2f * w - 1.2f) / 6f; s.Block(WHITE, x - 0.2f, 0f, z - 0.2f, x + 0.2f, E, z + 0.2f, Hard.Concrete); }
        s.Box(WHITE, -w, E - 0.35f, 0.55f, w, E, 0.85f, 0f, true); s.Write(name.ToUpperInvariant(), CityArt.RED, 0, 0f, E - 0.1f, -0.10f, 0.78f, 2f * w - 6f);   // in front of the eaves
        // the stalls: counter, menu board, lit name
        var solid = s.Solid(-w + 0.6f, 0f, zs, w - 0.6f, 3.1f, d - 0.8f, Hard.Concrete); s.Box(PALE, -w + 0.6f, 0f, zs, w - 0.6f, 3.1f, d - 0.8f); int n = Mathf.FloorToInt((2f * w - 1.2f) / 3.15f); float p = (2f * w - 1.2f) / n; int first = s.b.i * 3 + s.b.j;
        for (int k = 0; k < n; k++)
        {
            float x = -w + 0.6f + k * p; s.Pane(DARK, 0, x + 0.12f, 1f, x + p - 0.12f, 2.35f, zs - 0.02f, 0.3f); s.Pane(cloths[(k + first) % 6] * 0.9f, 0, x + 0.12f, 0.05f, x + p - 0.12f, 0.92f, zs - 0.03f, 0.3f); s.Box(STEEL, x + 0.05f, 0.92f, zs - 0.3f, x + p - 0.05f, 1f, zs, 0.6f, true); s.Pane(new Color(0.55f, 0.36f, 0.16f), 0, x + 0.3f, 1.08f, x + p * 0.55f, 1.5f, zs - 0.025f, 0.6f, true); s.Pane(new Color(0.76f, 0.62f, 0.42f), 0, x + 0.2f, 1.62f, x + p - 0.2f, 1.72f, zs - 0.025f, 0.2f, true);
            s.Write(dishes[(k + first) % dishes.Length], k % 3 == 0 ? CityArt.RED : k % 3 == 1 ? CityArt.YELLOW : CityArt.GREEN, 0, x + p * 0.5f, 2.72f, zs - 0.05f, 0.34f, p - 0.25f, true, p - 0.16f);
        }
        for (int r = 0; r < 2; r++) for (int k = 0; k < 6; k++) { float x = -w + 2.9f + k * (2f * w - 5.8f) / 5f; if (Mathf.Abs(x) < 1.4f) continue; TableSet(s, x, 2.9f + r * Mathf.Max(2.6f, (zs - 6.6f))); }
        for (int k = 0; k < 4; k++) s.Glow(-w + 3f + k * (2f * w - 6f) / 3f - 1.2f, d * 0.4f, -w + 3f + k * (2f * w - 6f) / 3f + 1.2f, d * 0.4f + 0.25f, E - 0.4f);
        s.Mass(-w, 0f, w, d, E + 2f, false); var place = s.Add(PlaceKind.Hawker, name, 0f, 1.6f, -w, 0f, w, d, 1, solid, E); place.open = true; place.counter = s.P(p * (n % 2 == 1 ? 0f : 0.5f), 0f, zs - 1f); return place;
    }
}
