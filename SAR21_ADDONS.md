# SAR-21 add-ons: what exists, and how they can become plug and play

Research of 1 January 2027. Nothing of this is in the game yet. Sure = seen in the maker's brochure or several sources; likely = one good source; open = no source found.

## The clip-on grenade launcher is real

The maker's own brochure shows two: the **40GL** (CIS / ST Kinetics) and the American **M203**. Both hang under the normal handguard; a bracket clamps to the bare barrel in front of it. The rifle then weighs 5.3 to 5.5 kg empty. Muzzle speed 76 m/s, single shot. (sure)

| | M203 | 40GL |
|---|---|---|
| Weight | 1.4 kg | 2.05 kg with its own stock; under the barrel not published |
| Length | 305 mm (short) or 380 mm | barrel 305 mm |
| Loading | barrel slides forward | barrel swings open |
| Sight | leaf or quadrant | folding leaf, 100 to 400 m |

## Plug-and-play parts, another base rifle, or a weapon of its own

| Part | Verdict | Does not go with |
|---|---|---|
| 1.5x scope (built in), 3x scope (sharpshooter) | part | each other, rail optics |
| Top rail with red dot or 4x | part (replaces scope and carrying handle) | scope handle |
| M203, 40GL | **part** | foregrip, bipod, bayonet, built-in laser |
| Suppressor, bayonet, blank adapter | part, one at a time (a suppressor for the SAR-21 itself: open) | each other |
| M16-type magazine | part, looks only | |
| Foregrip, light, bipod on rails | needs the rail fore-end (MMS) | launcher |
| MMS, Lightweight Carbine | another base rifle (other barrel and handguard) | built-in laser |
| Light machine gun | **weapon of its own** (heavy barrel, fires from an open bolt, bipod) | |
| Next Gen SAR (2024), SAR 21A | weapon of its own | |
| Drum magazine | no evidence that it exists | |

## Free 3D models that may go into a public repository (CC BY, credit needed)

[M203 rail mounted](https://sketchfab.com/3d-models/none-782a36ecfe2e47c1bde4e7c72e02b610) by GoldbergR (first choice, 5,380 faces), [EOTech XPS2](https://sketchfab.com/3d-models/none-5c8f29d9895e48e183a085fefabf0e14), [5.56 suppressor](https://sketchfab.com/3d-models/none-f0eb0ba747d5448299ba6f82ceed169d), [bipod](https://sketchfab.com/3d-models/none-daa7dd1e247e453496974a5d252396f4) by GoldbergR, [foregrips](https://sketchfab.com/3d-models/none-88b3a5628baf43baad9c9de77d711976) by HELLBRAD. No free model of the 40GL was found: it would have to be built by hand. Paid SAR-21 models must not go into the public repository.

## To check first

- The game's SAR-21 mesh has exactly as many triangles (4,772) as "Low-Poly SAR-21" by TastyTony on Sketchfab (CC BY). If that is where it came from it must be credited in CREDITS.md.
- Some parts look mirrored left to right (windage drum, ejection side).

## How it would work in the game

One table of parts and one builder used by both views of the rifle (the first-person one and the one others see). Every part knows its slot, what it hides, what it excludes, its sight point, weight, effect on recoil, aiming time and sound, and the name of the hand hold it needs.

| Slot | Where (metres in the rifle's own space) |
|---|---|
| Top | 0, 0.083, -0.115 to 0.115 |
| Under the barrel | 0, -0.011, 0.17; clamp on the barrel at z 0.252 to 0.349 |
| Muzzle | 0, 0.0325, 0.349 |
| Magazine | as now |
| Side | 0.031 left or right, 0.015, 0.20 |

Your own hand holds for the plain rifle stay untouched: a launcher or a foregrip gets new holds beside them. Parts have to be attached after the step that measures the hand contact, or the fitted hands would move.

**Order, cheapest first:** the parts table; 3x scope; suppressor; rail with red dot and 4x; **M203 with its grenade, leaf sight and three new holds (the largest and the most worthwhile)**; rail fore-end with foregrip and bipod; the machine gun as its own weapon.

Main sources: ST Kinetics brochure (Reference/SAR21/research), [Small Arms Review](https://smallarmsreview.com/?p=1695), [weaponsystems.net](https://old.weaponsystems.net/weaponsystem/AA04%20-%20SAR-21.html), [Modern Firearms](https://modernfirearms.net/en/assault-rifles/singapore-assault-rifles/st-kinetics-sar-21-eng/), [M203](https://en.wikipedia.org/wiki/M203_grenade_launcher), [STK 40GL](https://en.wikipedia.org/wiki/STK_40_GL).
