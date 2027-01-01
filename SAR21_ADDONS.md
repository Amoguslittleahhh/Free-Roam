# SAR-21 add-ons: what is real, what is in the game

Checked again on 1 January 2027 against the maker's own brochure (ST Kinetics, "sar21/02.12", a copy lies in `Reference/SAR21/research`), the cadet manual, the 1999 factsheet of the Ministry of Defence and the US Army figures for the M203. **Confirmed** = printed by the maker, the ministry or the army. **Measured** = taken from the maker's pictures (rifle = 805 mm). **Open** = nobody has published it.

## In the game

| Part | What is confirmed | How it is built in |
|---|---|---|
| 1.5x scope | 1.5x, built in, zeroed in the factory; open sight on top for 100 m | as before; marks measured on the owner's photograph: ring from 5 % to 10 % of the window's radius, hairlines, a tiny dot; the world is seen round the dark eyepiece, as in the photograph |
| 3x scope | "3x Optical Scope option" | same housing, exactly 3x. Its marks are open: the 1.5x marks are used |
| P-Rail with holographic sight | rail to Mil-Std-1913, 3.6 kg, 805 mm; cocking handle low on the left | rail, handle and the short holographic sight where the brochure shows them (measured); 68 MOA ring, 1 MOA dot, 1x |
| P-Rail with 4x scope | the rail is the NATO standard one, so any such sight fits; the brochure shows only the holographic one | the game's 4x combat scope |
| M203 launcher | 40 mm single shot, rifle with it 5.5 kg empty | the short M203A1 (305 mm, 229 mm barrel): the length in the brochure's picture is 305 mm (measured). Quadrant sight, 50 to 400 m in steps of 25 m (army manual) |
| its round | 0.23 kg, 76 m/s, at most 400 m, live after 14 to 27 m, deadly within 5 m, wounds within 15 m | flown with gravity and the drag that gives exactly 400 m: 1.4 s to 100 m, 3.0 s to 200 m, 9 s to 400 m |
| Laser | built in, visible red or infrared, zeroed in the factory, switch under the left thumb | red dot, parallel to the barrel, lost beyond about 70 m in sunlight. Infrared is left out: there are no night-vision goggles |
| Bayonet | "Bayonet" among the optional accessories | which one is open: the M7, because the barrel is the M16's (cadet manual) and its ring fits the flash hider |

Weight works: recoil and climb fall as the rifle gets heavier, the time to raise it grows with the root of the weight.

Corrected on the way: the model had been mirrored. Ejection port and windage drum are on the right now (manual), the laser window on the left.

## Left out, and why

| Part | Reason |
|---|---|
| Suppressor | no maker's paper, photo or article shows one for this rifle |
| Drum magazine | no evidence |
| 40GL and STK 40GL | real, in the brochure, but no usable 3D model; sources call the M203A1 the usual fit |
| Modular version (MMS), Light Weight Carbine | real, but other rifles: barrel 458 or 340 mm, other handguard. A weapon of their own, not a part |
| Light machine gun | open bolt, heavy barrel: a weapon of its own |
| M16 magazine | real ("can be configured to use the M16 magazine"), changes nothing but the look |
| Blank firing attachment, bore sight, cartridge collector, cleaning kit | real, nothing to do in a match |

## Keys

B launcher and back, wheel its range, R a new round; T thrust; L laser. Chosen before a match: Q / E the sight, F what hangs below.

## Files

`Game/GunAdds.cs` (table, weights, round, laser), `Game/HumanTube.cs` (hands and movements), shapes `Resources/Guns/sar21pr, sar21_m203, sar21_holo, sar21_bayonet, gren40*.json`, holds in `GripHolds.json` (`sar21gl`, `sar21glf`, `gren40`, `sar21pr.rack`). The owner's own hands for the plain rifle were not touched. Tests: `bash _work/sim.sh adds`.

## Sources

Maker's brochure (`Reference/SAR21/research`); [factsheet of 1999](https://www.nas.gov.sg/archivesonline/data/pdfdoc/MINDEF_19990911001/MINDEF_19990911003.pdf); cadet manual (`Reference/SAR21`); [Jane's review, reprinted](https://sgforums.com/forums/1390/topics/110501/); [weaponsystems.net](https://weaponsystems.net/system/1684-ST%20Kinetics%20SAR-21); M203: [army figures](https://inetres.com/gp/military/infantry/grenade/M203.html), [rounds](https://inetres.com/gp/military/infantry/grenade/40mm_ammo.html), [sights](https://constitution.org/1-Activism/mil/wi/17th/m203.htm).
