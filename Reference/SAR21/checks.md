# SAR-21 reference checks (from the two downloaded videos)

Sources (local, personal reference only): "Tell Me More: SAR 21" (mothership, 490 s) and "Singapore Army Attack & Shoot Training" (USA Military Channel compilation, 333 s). Frames in `frames/`.

## What the frames show (observed, not measured to the millimetre)
| Time | Source | Observation | Use |
|---|---|---|---|
| 74-122 s | Army clip | Close-ups of real firing: right hand on the pistol grip, fingers wrapped round the grip below the trigger guard, index finger straight along the side of the guard / trigger, wrist roughly in line with the forearm (G-Shock visible on the wrist), thumb round the grip; support hand extended on the forward handguard, fingers curled on the near side | firing-hand pose, support-hand position |
| 186-198 s | Tell Me More | "Loaded magazine check": one-leg kneel, rifle across the chest muzzle left/up, right hand on the grip, left hand takes the translucent magazine out at the rear and looks at the rounds | magazine is at the rear, removed toward the body with the support hand |
| 266-278 s | Tell Me More | IA drill "Slap, pull, observe, release": instructor shows it on a rifle held sideways: right hand stays on the grip, left hand slaps the magazine, then reaches to the charging handle at the front of the optic housing on top, pulls it back, looks into the chamber, releases | reload/IA hand path: magazine at rear, then charging handle on top front |
| 270-286 s | Tell Me More | Kneeling firing position with the rifle shouldered, support hand cradled under the handguard | stance |

## Open measurements still to do
- Hand position along the handguard as a fraction of its length (firing frames: roughly 1.5 hand-widths in front of the trigger guard).
- Reload phase timings: no full magazine change was filmed; only the check and the IA drill. Need a clip of a magazine change.

## Added: "Shooting the SAR 21 Full Auto" (63 s, TTAG range, right-handed shooter seen from his right side) and Forgotten Weapons "Shooting the Singapore Technologies SAR-21" (379 s)
The videos were saved by yt-dlp to `C:\Users\Tan Xuan Yu Alexus\Reference\SAR21\video\` (the folder the terminal was in), not the project folder.

| Time | Source | Observation | Use |
|---|---|---|---|
| 0-12 s | Full Auto | Loading at the bench, one deliberate action: rifle held low with muzzle downrange and butt against the belly; right hand stays on the pistol grip; left forearm goes across and under the torso to the magazine at the rear (left elbow tucked, wrist visible with watch), then the rifle is brought up and the left hand moves to the top front for the charging handle | **real reload hand path**: support hand handguard -> across/under the body to the rear magazine -> up and over to the charging handle on top |
| 12-45 s | Full Auto | Shouldered full-auto fire, 30 rounds: right hand firmly on the grip, support hand forward on the handguard, elbows tucked, rifle pulled into the shoulder; casings ejecting to the right | stance, recoil, ejection |
| 48-63 s | Full Auto | Unloading/clearing: rifle held vertical or at the chest, right hand on the grip, left hand pulling the magazine out at the rear, then charging handle checks, rifle shown muzzle up | magazine removal toward the body |
| 0-110 s | Forgotten Weapons | Host handles the rifle on a shelf: pistol grip, trigger guard loop, rear magazine well and stock close-ups; field strip | controls, geometry; no reload or grip tutorial |
| 330-379 s | Forgotten Weapons | Range intro, host holds rifle at the low ready, muzzle up | carry pose |

Timings: the loading and unloading in the Full Auto clip are slow and instructional (about 10 s to load, 8 s to clear), not a speed reload, so they are an upper bound only.

## Added: MINDEF "Every Singaporean Son III Ep 3: Firers, watch your front!" (22 min, already in Downloads)
| Time | Observation | Use |
|---|---|---|
| ~352-448 s | Recruits prone at the simulator with SAR-21 trainers, rifle rested on a sandbag at the front; instructor cues heard in the captions: "Flush flush", "Rifle to your body", "It will push you back", "Close your chicken wings" (elbows in), "Your finger is always on the trigger guard", "Magazine of 4 rounds, load", "Watch and shoot" | prone stance, elbows tucked, rifle pulled into the shoulder, trigger finger kept on the guard until firing |
| ~408 s | Close-up of the right hand on the pistol grip: fingers wrapped, index finger straight on the side of the guard, watch on the wrist | firing hand, matches the other videos |
| later | Day shoot: prone and kneeling at the range, loading drills, unload and clear | stance only; no fast magazine change |

Search found no other SAR-21 reload clip on YouTube; the remaining hits are Tavor videos (different rifle) except "NS 55: Evolution of our Rifles" (2:57), "SAR21 SHOOT" (20 s) and MINDEF "Ep 3: Strip" (6:43), which are low value for the grip and reload.

## Build log: firing hand (2026-10-29)
The CAD grip is a thin slanted member (centre z -0.104, right face x +0.016) with the guard's front bar about 2.2 cm ahead (z -0.077). The old GripData hold put the palm centre at z -0.09, so the knuckle line was 5 cm in front of the grip and the fingers could not wrap. New hold (`SarHold.Firing`): palm centre (0.032, -0.056, -0.130), index straight along the guard, other three fingers wrapped through the gap, thumb round the rear. Scan result: no finger more than 8 mm inside, wrapped fingers curled round the grip; thumb tip 18 mm off the metal (not touching yet).

## Correction (2026-10-29)
The earlier build-log statement that the CAD grip is only 9 mm thick was wrong. A silhouette overlay on the real photo and renders of the grip and guard show a solid C-shaped band about 32 mm wide and 20-25 mm deep, matching the photo within ~8 mm everywhere (see cad_dimensions.md). The remaining Rule 2 failures are therefore not caused by a too-thin grip.
