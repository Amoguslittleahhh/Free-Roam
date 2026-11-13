# SAR-21 grip feasibility (offline, no Unity)

Tool: Tools/grip_section.py slices the CAD (Assets/Resources/Guns/sar21_split.json, gun space) with a plane x = const. Section at x = +16 mm: research_notes/feas/sec_x16.png.

## Measured on the CAD (right face of the grip, x = +16 mm)
- The grip is a C-shaped band. Front face (the concave side the fingers wrap) runs from y = -15 to -85 mm: about 70 mm tall, about 80 mm along the slant.
- Band thickness front to back 25-34 mm; leans back about 29 degrees from vertical (rear outer z -72 -> -100 mm over 50 mm of height).
- Band width 32 mm (earlier notes).

## Needed by a real adult hand (from memory of ANSUR-style data, [unverified])
- Finger thickness at the middle joint about 17-19 mm. Middle + ring + little stacked on the face: about 54 mm; with the index: about 72 mm.
- Grip circumference about 2 x (32 + 28) = 120 mm, inside the normal pistol-grip range of 115-130 mm.

## Result
The geometry has room for middle, ring and little pads on the front face (54 mm needed vs about 70-80 mm available) and the palm on the back and right side. Nothing here makes the natural grip impossible, so a failing pose is a pose/solver/hand-model problem, not a gun problem. Consistent with HoldScans/20261031_182221 (rest pose, all contacts within 0.5 mm).

## Photo dataset gathered in Chrome (angles covered)
Right side: standing, kneeling, prone with sandbag, prone supported (ST Kinetics, Mothership, MINDEF, Military Factory). Front-left/right: Collin Koh photo. Nothing clear from the true left side or the rear; Chrome capture froze repeatedly, Commons search returned mostly unrelated Kevlar images.
Observed in every right-side photo: right index straight along receiver above the guard; support palm under the handguard with fingers curled up its right face.

## Not done
No full algorithmic search was built here; the engineering agent owns the solver. Left-face thumb, magazine-release finger, charging handle: still no photo.

## Photo observations added after Chrome recovered (2026-10-31)
- Reddit "What variant of the SAR 21 is this" (soldier with H02 rifle, low ready, gun seen from its left): right hand wraps the front of the thick pistol grip, fingertips visible at the grip's front-left edge inside the loop; support hand wraps the vertical foregrip on the MMS variant (variant data, not base). Confirms fingers pass through the opening and end on the left side of the grip.
- TFB "POTD: SAR-21 Service Rifle with Round Corner Firing Module" (room-clearing, seen from the right): right hand on the grip with fingers wrapped, support hand forward under the handguard with the sling in front.
- Earlier: ST Kinetics, Mothership, MINDEF, Defence Pioneer, Military Factory photos (standing, kneeling, prone, prone on sandbag), all from the right; right index along the receiver, support fingers up the right face.
- Still not found: a clear close-up of the support thumb on the left face, the magazine-release finger, the charging-handle hook.

## Forgotten Weapons video (Reference/SAR21/video, local copy under C:\Users\Tan Xuan Yu Alexus\Reference\SAR21\video), frames in GripShots/fw
Reviewed 9-tile contact sheets every 8 s over the whole 6:19 video, plus full-res frames at 265, 273, 289, 312, 344 s.
- Disassembly (0-290 s): hands hold the loop and handguard for stripping, not firing grips.
- Range (290-350 s, all from the gun's RIGHT side or from the front): right index straight along the receiver above the guard (f_289, sheet 4); support hand under the handguard with four fingers curled up the near (right) face (f_312); rear-right view while firing (f_344).
- One frame shows the left side (f_265c) but the hand is only resting flat on the receiver while he points at the magazine: not a grip.
Result: confirms the same two points (index along guard, support fingers up the right face). Still nothing on the left-face support thumb, the magazine-release finger or the charging-handle hook.

## yt-dlp downloads (Reference/SAR21/video_new, frames in GripShots/new), 2026-10-31
- Straits Times "Ready, aim, fire! (Army Open House Pt 3)" 2:30, 720p: visitors shooting SAR-21 prone on sandbags with a soldier coaching, all from the gun's right. Right hand on the grip with index on/near the trigger, support hand under the front of the handguard with the fingers on the near (right) face. Confirms support hand; nothing new on the left side.
- ST Kinetics promo "Singapore Technologies Kinetics SAR 21" 2:48, only 320x240: right hand on grip with index straight on the guard (f at ~34 s), gloved hand holding a loaded magazine near the rifle (~66 s), blurry hand near the receiver top (~90 s, could be a charging-handle pull but unreadable). Too low resolution to use.
- Straits Times "Section Automatic Weapon drill": the SAW (Ultimax-type) not the SAR-21; not used.
Net: no new evidence for the left-face support thumb, magazine-release finger or charging-handle hook.

## All local videos (contact sheets in GripShots/vid), 2026-10-31
Reviewed: AQOV... (61 s, real semi-auto SAR-21, US shooter; sheets + frames 20/24 s), Full Auto (63 s, indoor range), singapore-army-attack-shoot (333 s, sheet 1), Every Singaporean Son III Firers (1320 s, sheet 3 only), plus Forgotten Weapons and the three yt-dlp clips earlier.
Not opened in detail: ep6 (4 sheets), tell-me-more (4 sheets; earlier frames from it already in Reference/SAR21/frames), rest of the army-attack and Firers sheets, fullauto_02, autofire (render?), slowmo (our own game render, not a reference), MicrosoftTeams-video (unrelated Chinese clip).
- AQOV: best new source. Shows the gun from both sides and close POV of the support hand. Right hand fingers wrap the front of the thick grip, visible at the loop's near side; right index straight along the receiver in the firing frames; support hand wraps the handguard with the thumb on the near face and the fingers over the far face (consistent with thumb opposite the fingers; side not verified). Charging/mag-release not shown clearly.
- Full Auto: gun from the right; magazine removal with the gun inverted, left hand pulls the magazine. Same as earlier frames.
- Army attack (Singapore soldiers in the US): close-ups from the right show the right hand fingers wrapped with the index near the trigger; nothing from the left.

## Full pass over every local video (all contact sheets viewed), 2026-10-31
Sheets: GripShots/vid (aqov 2, teams 2, autofire 2, slowmo 3, fullauto 2, ep6 4, armyatk 4, tmm 4, firers 5) and GripShots/fw, GripShots/new.
Excluded: teams (unrelated clip), autofire/slowmo (our own game renders), fullauto_02 (logo/black).
Seen in real footage (all from the right/rear/front; sheets are 3-8 s apart, so these are stills, not motion):
- Right index extended forward along the guard while the other fingers wrap the thick grip: Ep6 "Series 2" prone frame, Ep6 sheet 4, Firers sheet 4 (close-up, sling), Firers sheet 2 ("Magazine of 4 rounds, load"), Army-attack sheet 2 (sandbag frame). Matches our right hand.
- Index on the trigger only while firing (Mothership, AQOV): our rest hold keeps it along the guard, correct for the drill.
- Support hand: palm under the handguard, fingers up the right face (Open House, Mothership holding-it-correctly, Army-attack sheet 2 gloved hand). Matches our left hand.
- Gloved right fist from behind (Army-attack sheet 2): fingers wrapped, knuckles at the guard, wrist near neutral.
- Charging handle: visible on top under the optic housing in many frames (Army-attack, Ep6), but no frame shows a hand on it. Magazine release: no frame shows a finger on the paddle. Left-face support thumb: only the AQOV close-up (thumb on the near face, fingers over the far face).
Verdict: the right-hand and support-hand rest holds are confirmed by about ten independent real photos/frames; thumb sides, magazine-release finger and charging-handle hook remain unobserved in all footage (labelled guesses).
