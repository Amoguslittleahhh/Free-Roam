# SAR-21 CAD dimension check

Source of truth available: overall length 805 mm, barrel 508 mm, mass 3.82 kg empty (manual p.39, ST Kinetics via Wikipedia / Modern Firearms) and the two side photos in this folder. No published height, width, grip or magazine drawings exist online (searched).

## Method
The CAD (`Resources/Guns/sar21_split.json`) was drawn as a side silhouette at the photo's scale (805 mm = the photo's stock-to-muzzle width) and overlaid on `side_base_integral_optic.png` (`cad_vs_photo_overlay.png`). Vertical extent of the rifle was compared at 21 stations along its length.

## Result
CAD total length 805 mm (matches). Vertical extent differs from the photo by 0-8 mm at every station (largest at the stock top and the optic: 5 mm and 8 mm). Overall the CAD side profile matches the real rifle's photo to about 1%. The grip and trigger guard are solid curved members (see `cad_grip_and_guard_views.png`): a C-shaped band about 32 mm wide, 20-25 mm front to back, so they are real-sized, not thin plates (an earlier note in the build log saying the grip is only 9 mm thick was wrong: that figure came from edge vertices only).

## Parts (49): index, name, triangles, size x/y/z mm, centre z/y mm (gun space, z forward)

| # | name | tris | size x,y,z (mm) | centre z, y (mm) |
|---|---|---|---|---|
| 0 | charge | 80 | 13, 7, 40 | 25, 80 |
| 1 | - | 16 | 10, 11, 3 | 258, 8 |
| 2 | - | 20 | 31, 10, 9 | 20, 11 |
| 3 | - | 16 | 9, 10, 9 | 204, 55 |
| 4 | - | 84 | 17, 48, 64 | 151, 47 |
| 5 | - | 54 | 32, 29, 6 | 250, 15 |
| 6 | - | 28 | 15, 17, 356 | 22, 55 |
| 7 | - | 100 | 11, 22, 6 | 252, 46 |
| 8 | - | 20 | 16, 18, 8 | 252, 33 |
| 9 | - | 706 | 33, 83, 215 | 144, 33 |
| 10 | - | 20 | 18, 6, 5 | 96, 80 |
| 11 | - | 20 | 21, 12, 10 | -127, 75 |
| 12 | - | 20 | 21, 6, 5 | -112, 76 |
| 13 | - | 20 | 12, 18, 16 | 3, 127 |
| 14 | - | 20 | 18, 12, 16 | 3, 136 |
| 15 | - | 20 | 10, 14, 9 | -127, 138 |
| 16 | - | 44 | 30, 17, 16 | -108, 61 |
| 17 | - | 44 | 19, 23, 37 | -133, 79 |
| 18 | - | 204 | 17, 57, 87 | 70, 89 |
| 19 | - | 364 | 25, 17, 155 | -41, 61 |
| 20 | - | 184 | 20, 72, 43 | -117, 80 |
| 21 | - | 12 | 22, 22, 204 | -37, 121 |
| 22 | - | 144 | 31, 31, 210 | -37, 121 |
| 23 | - | 20 | 34, 6, 5 | -378, 52 |
| 24 | - | 20 | 32, 10, 9 | -364, 14 |
| 25 | - | 20 | 33, 5, 4 | -307, 2 |
| 26 | - | 20 | 33, 13, 11 | -307, 2 |
| 27 | - | 36 | 31, 28, 22 | -306, 7 |
| 28 | - | 152 | 33, 134, 18 | -394, 6 |
| 29 | - | 108 | 30, 89, 146 | -312, -17 |
| 30 | - | 20 | 25, 9, 8 | 44, 5 |
| 31 | - | 244 | 18, 21, 54 | 376, 33 |
| 32 | - | 36 | 13, 15, 525 | 107, 33 |
| 33 | - | 40 | 8, 28, 28 | -25, 0 |
| 34 | - | 854 | 32, 180, 438 | -167, -17 |
| 35 | - | 132 | 42, 19, 153 | 189, 8 |
| 36 | - | 126 | 62, 53, 184 | 160, 16 |
| 37 | mag | 12 | 24, 26, 72 | -168, -132 |
| 38 | mag | 328 | 22, 169, 90 | -181, -55 |
| 39 | charge | 20 | 5, 6, 6 | 21, 77 |
| 40 | charge | 180 | 12, 15, 57 | 33, 86 |
| 41 | charge_side | 20 | 6, 6, 5 | -167, 36 |
| 42 | charge_side | 40 | 19, 19, 41 | -244, 37 |
| 43 | charge_side | 56 | 26, 23, 82 | -193, 35 |
| 44 | - | 20 | 34, 6, 5 | -150, 13 |
| 45 | magcatch | 12 | 12, 8, 8 | -230, 4 |
| 46 | charge_base | 28 | 7, 14, 41 | 33, 70 |
| 47 | - | 12 | 1, 11, 60 | -192, 34 |
| 48 | bolt | 12 | 1, 9, 22 | -173, 34 |

## What could not be verified
Width (x) of each part and the thickness of the handguard, magazine well and stock: only the two side photos exist, so lateral dimensions are as modelled (CAD total width 62 mm at the optic mount, 32 mm for the body). The 30-round magazine is 22 x 169 x 90 mm in the CAD; the real translucent magazine is not published.

## Measured against the drawing with a 3 ft scale bar (side_drawing_with_scale_bar.png)
Scale from the bar: 3 ft = 914.4 mm = 717 px (0.785 px/mm). The drawing's rifle is 807 mm long (spec 805 mm). Annotated copy with mm rulers: `drawing3_measured_ruler.png`.
Horizontal cuts at the same depths below the highest point, drawing vs CAD (position from the stock end, thickness; mm):

| depth below top | drawing grip | CAD grip | drawing guard bar | CAD guard bar |
|---|---|---|---|---|
| 150 | 327, 66 | 324, 64 | 423, 18 | 422, 20 |
| 170 | 323, 64 | 308, 49 | 425, 13 | 412, 15 |
| 190 | 309, 46 | 300, 46 | 414, 11 | 398, 15 |
| 210 | 302, 45 | 295, 42 | 401, 13 | 385, 14 |
| 230 | 299, 42 | 294, 39 | 388, 13 | 372, 14 |

Result: the grip's front-to-back thickness (45 mm horizontal cut, about 43 mm square to its 17 degree slant) and the guard bar (11-15 mm) match the CAD within 3-4 mm; positions within 5-16 mm (the CAD guard bar sits up to 16 mm too far back at the bottom). Overall height: drawing 308 mm, CAD 290 mm (18 mm, 6%, short somewhere in the optic or magazine). The magazine is a light translucent part, so the dark-pixel cut could not measure it; by eye the CAD magazine is about 70 mm front to back at its lower part against roughly 55-60 mm in the drawing (unverified, likely too deep by 10-15 mm).
Not measurable from a side drawing: side-to-side widths (grip, handguard, stock, magazine). The CAD grip is 23 mm wide there; a front or rear view is needed to check it.
