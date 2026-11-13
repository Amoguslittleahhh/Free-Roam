# SAR-21 grip anatomy: how a real person holds it, and how the current scan differs

Gun space: +z muzzle, +x right, +y up. "Pad" = the finger-tip pulp (palmar side of the distal phalanx), never the nail or the back of the finger.

Sources actually looked at, with what each can and cannot show:
- `Reference/SAR21/frames/user_video/*` (sheet_44_52, t22, t46, t14, sheet_26_36, grip_closeups, contact): a right-handed shooter on a range. Best evidence, but almost all of it is from the gun's RIGHT side. His rifle is the semi-clone with a yellow-taped bottom bar. The left side of the right hand is never visible.
- `frames/army_firing_hand_closeups_t74-122s.png` (SAF soldiers, right side): index straight, other fingers wrapped, support hand on the handguard.
- `frames/tellmemore_IA_slap_pull_t266-278s.png` (SAF IA drill): rifle held sideways, instructor's left hand with a watch reaching over to the top of the rifle.
- `frames/fullauto_loading_t0-12s.png`: left forearm goes across and under the body to the rear magazine.
- `photos/fw_pistol_grip_closeup_CIMG7542.jpg` (grip shape), `photos/commons_grip_hand_SAR21LW.jpg` (strong hand with the index finger straight on a display rifle), `photos/fw_hand_on_receiver_topdown_CIMG7503.jpg` (thumb on one side and finger on top of the receiver, rear view).
- Manual p.43: safety button is in FRONT of the trigger and is reached with the index finger. The magazine catch is at the bottom and to the rear of the magazine housing. p.39: the charging handle is ambidextrous and up inside the optic housing on the standard model. It moves down to the left side on the P-rail and MMS models, and back to the top on the carbine.
- Web search found nothing useful (only aftermarket-grip patents). There is no SAF or SAR-21 grip doctrine text online beyond the cues already in `Reference/SAR21/checks.md` ("your finger is always on the trigger guard"). Everything below comes from photos.
- Renders made: `GripShots/research/rh_{right,left,behind,top,three_quarter}.png` (scan 20261031_162139, centred on the right hand, half-extent 0.14 m).

## 0. Real geometry that decides everything
The SAR-21 "loop grip" is NOT one hole that you put your whole hand through. It is two members joined at the bottom:
1. The pistol grip is the thick rear member, directly behind the trigger. In `fw_pistol_grip_closeup` it has a swelling back-strap at the rear and a finger groove or notch on its FRONT face. In the CAD it is the C-shaped band, centre z -0.104, right face at x +0.016, about 32 mm wide in x and 20-25 mm front to back, convex at the back and concave at the front.
2. The trigger guard or "front bar" is a thin slanted tube ahead of the trigger. It runs from the receiver down and rearward to a thick bottom bar, which curls back and up into the grip. In the CAD its front bar is at z about -0.077, only about 27 mm ahead of the grip centre. The yellow tape on the user's rifle is on that bottom bar.
3. The trigger sits in the opening between them. The safety button is on the receiver just in front of and above the trigger.

So the gap between the grip's front face and the front bar is about 25-30 mm. That is room for the PADS of three curled fingers, not for fingers pointing forward through a hole.

## 1. Firing grip, right (strong) hand
Photo evidence: sheet_44_52 (all four right-side panels), t22, t46, the army closeups, commons_grip_hand.

Checklist (what to build to):
- [ ] Palm / web of the hand: the web (thumb-index fork) sits high on the back-strap, against the rear-top of the grip just under the receiver. The heel of the palm presses on the convex rear of the grip band (behind x=+0.016 centre, z about -0.115 to -0.125). The palm is on the grip's right and rear faces, not floating at the knuckle line. The user's photos show the hand fully behind the trigger.
- [ ] Index: straight, lying along the right side of the receiver or lower handguard FORWARD of the trigger, above the guard bar. In t46 and commons_grip_hand the index is a straight line pointing along +z, tip clearly forward of the trigger, side of the finger resting on the receiver side or near the safety button. It is exempt from touching. It must NOT be curled through the guard and must not hang below the receiver. Its pad faces inward (-x) or down-inward, not up.
- [ ] Middle, ring, little: wrapped around the FRONT of the grip. The metacarpal knuckles sit on the right-rear face of the grip. The proximal phalanges run across the grip's front concavity, from right to left. The pads land on the front/left edge of the grip band, inside the 25-30 mm opening, with the tips pointing roughly back toward the palm or down along the left face, not forward at the front bar. The pads must be pressed into the grip surface, not hanging in the opening.
  - The ring finger is the lowest of the three that is clearly on the grip. The little finger is lowest of all, near the bottom of the grip where it meets the bottom bar (in sheet_44_52 panels 3-4 the pinky tip is right next to the yellow tape).
  - Stacking from top to bottom along the grip: middle at the finger groove, just under the trigger level; ring about one finger-width (18 mm) lower; little another one finger-width lower. Splay about 0 to 5 degrees with the fingers touching each other.
  - Approximate joint curls (typical hand around a pistol grip, estimated from the photos): MCP 55-75, PIP 85-100, DIP 35-55 (degrees). The photos show tight, fully curled fingers.
- [ ] Thumb: on the LEFT side of the grip, wrapped round the back and over, pointing forward (+z) and slightly down, with the pad pressed on the left face of the grip or the lower-left of the receiver behind the safety. It can overlap the top of the middle finger. It must NOT be pointing up in the air, and it must not be on the right side. UNCERTAIN: the photos only show the right side, so the thumb pad location (left grip face versus left receiver side just above the grip) is a reasonable assumption. In `commons_grip_hand` and the army closeups no thumb appears on the right face, so it is on the left or behind the grip.
- [ ] Wrist: neutral to slightly ulnar-deviated, with the knuckle line almost vertical. In the side photos the back of the hand and forearm form an almost straight line sloping DOWN and back toward the elbow (roughly 15 to 30 degrees below the grip axis), with the elbow tucked in against the ribs (a "chicken wing" tucked in, per the MINDEF cues). The wrist does not bend up or down sharply.
- [ ] Forearm direction: in gun space, from the wrist at about (+0.04..+0.07, -0.01, -0.13) toward the elbow roughly -z, slightly -y and slightly -x (toward the body centreline). The scan has the elbow at (+0.31, -0.20, -0.14), which is 31 cm out to the right. Real shooters in the photos have the elbow roughly 8-15 cm right of the grip and about 15-20 cm below it.

## 2. Support (left) hand on the handguard
Photo evidence: t46, army closeups, fullauto frames, contact.png rows 1-3, `commons_grip_hand_SAR21LW.jpg` (hand with fingers visible at the right).
- [ ] Palm: under and slightly LEFT of the rounded handguard front. The handguard of the standard model is a thick rounded box, so the palm cradles the lower curve (the base of the palm is against the bottom face or the lower-left corner of the handguard). Do not put the palm on air below it.
- [ ] Fingers: all four wrap up the RIGHT face of the handguard from below, curled. The knuckles sit along the lower right edge. The pads land on the right face, with the tips pointing up and slightly back, about halfway up the face, or on the slot ridges. In t46 you can see four fingertips along the near (right) face, tips up. The index is the most forward finger and the little finger is closest to the trigger guard. Each finger curl is MCP 40-60, PIP 60-80, DIP 20-40 (estimated).
- [ ] Position along the handguard: in the firing photos the hand is about 1.5 hand-widths ahead of the guard front bar, near the front of the handguard where the box is rounded (z roughly +0.10..+0.20 in gun space, which is close to what the scan has).
- [ ] Thumb: on the LEFT face of the handguard, lying along it pointing forward (+z) and slightly up, with the thumb pad flat against the metal/plastic. UNCERTAIN: the photos show the right face only. Real shooters also use a high thumb-over-top grip, but the soldiers in the SAF clips use the thumb on the left face. Assume the left-face placement. Never have the thumb sticking out in the air, away from the handguard, pointing sideways.
- [ ] Forearm: from the wrist at the lower-left of the handguard back toward the elbow, which is tucked below the gun and in toward the centreline, about 15-20 cm below the gun axis. The left forearm is nearly parallel to the gun in side view, sloping down toward the elbow.

## 3. Support hand on the magazine (reload / unload)
The magazine is BEHIND the grip (bullpup). Magazine centre z about -0.18, y -0.05..-0.13, and 22 mm wide. The catch is at the bottom rear of the housing (manual p.43).
Evidence: fullauto_loading, fullauto_unloading, tellmemore_loaded_mag_check, grip_closeups panels 2-3, t14. The right hand stays on the grip.
- [ ] Hand path: the left forearm crosses under the body to the rear of the gun, with the wrist of the left hand under the magazine well and the elbow tucked in, then the hand comes up to the magazine from below and behind.
- [ ] Grasp on the magazine: a whole-hand grip around the magazine body below the housing. The thumb is on one flat side (the gun's left side), the four finger pads press the other flat side (the right side), the palm against the BACK edge. The fingers pass around the front edge or lie flat on the right face, with the pads on the magazine surface and not on the air in front of it.
- [ ] Release: the catch is at the bottom rear of the housing, reached by the thumb or the index/middle finger of the same hand as the hand closes around the magazine. Pull the magazine down and back toward the body.
- [ ] Slap (IA drill): the left palm heel hits the magazine base from below, with the fingers pointing forward along the bottom of the magazine and the thumb on the left side. The hand then moves to the charging handle.
- Uncertain: no photo shows a full magazine change end-to-end, so the catch finger (thumb versus index) is an assumption. In `grip_closeups` panel 3 the left hand is below the mag on its right side, with the fingers pointing right.

## 4. Support hand on the charging handle (slap, pull, release)
Evidence: tellmemore_IA_slap_pull (the instructor's left hand, with a watch, reaches over the top from the right), fullauto_loading, t22 (left hand up high, palm toward the receiver, fingers pointing up at the optic housing), sheet_26_36 bottom row. The standard model: the charging handle is on top, inside the optic carrying handle at the front of the optic housing. On the P-rail/MMS variant: on the left side near the rear. The CAD has a part named `charge` (top, z about +0.025..+0.035, y about +0.08) and `charge_side` (left side, rear) so check which the variant uses.
- [ ] Right hand: stays on the firing grip with the index straight. It does NOT leave the gun.
- [ ] Left hand reaches over or across the top of the receiver with the palm facing DOWN or toward the gun and the wrist cocked slightly ulnar.
- [ ] Pads: the index and middle finger pads hook BEHIND the charging handle tab (on the face that points toward the muzzle), pulling rearward along -z. The thumb braces on the opposite side of the housing, on the left side. The ring and little fingers curl against the housing or the carrying handle side and do not float.
- [ ] Pull: the left hand goes straight back along -z (about 10-12 cm of travel), and the head turns to look into the chamber. Release: the fingers open and let the handle go forward.
- Uncertain: nothing shows the exact finger pads on the handle at high resolution. The assumption is a two-finger hook (index and middle) with the thumb braced on the housing.

## 5. How the CURRENT scan (HoldScans/20261031_162139) differs from real life
Right hand firing grip (see the renders `rh_left.png`, `rh_behind.png`, `rh_right.png`, `rh_three_quarter.png`):
1. Middle/ring/little fingers pass in FRONT of the grip band into the opening and point forward (-x to the left, +z), so their tips and distal phalanges hang in the opening toward the front bar instead of wrapping the front of the grip and pressing the pads on its front/left face. The report shows only the tips touching at 0.7 mm. The middle finger's PIP/DIP are 18/9 mm off the metal, and the ring is 21/10 mm off. In `rh_left.png` the three tips point toward the slanted bar. FIX: curl them harder (MCP about 65, PIP about 95), pull the knuckles back against the grip's right-rear face, and let the pads end on the grip's front or left surface.
2. The MCP angles (33/37/41) are too open. That pushes the knuckles forward and makes the fingers stick out. Real MCP is about 55-75.
3. Palm: only 1.8 mm from the gun and not clearly touching. The scan's palm points forward (-0.02, -0.12, 0.99) with the back of the hand facing +x. It sits in front of the back-strap and not on it.
4. Thumb: tip at (+0.025, -0.053, -0.067), 9.6 mm off the metal, and it penetrates the gun body by 0.7 mm at (-0.016, -0.042, -0.092). In `rh_left.png` the thumb tip points DOWN into the C-opening of the grip band. Real: along the left face, pointing forward.
5. Wrist/forearm: the wrist is at (+0.066, -0.010, -0.151), with the elbow at (+0.31, -0.20, -0.14). That is a big sideways swing to the right, so the forearm is a heavily bent "elbow out" posture, and the wrist is cocked sharply in `rh_behind.png`. Real: elbow tucked.
6. Index is straight (MCP/PIP/DIP 0/0/0) as it should be, but the tip is 17 mm from the metal. It should lie ALONG the receiver side (side of the finger on the gun), above the guard bar.
7. Rule 1 FAIL in the report is the thumb penetration of 0.7 mm.

Left (support) hand on the handguard:
1. Per the report, palm 0.7 mm, index 0.0, middle -0.5 (inside), ring 1.5, little 1.2, thumb 0.3 mm: the distal contacts are fine, but PIP/DIP are far off: PIP of the index is 17 mm from the metal, middle 31 mm, ring 36 mm, little 29-31 mm. So only the fingertip pads touch and the fingers are a flat "hook". Real photos show the fingers curled with the middle phalanges also near the surface.
2. Thumb: t0 = -45, t1 = -6, t2 = +20 degrees, tip 15.1 mm from the metal. The thumb sticks out in the air instead of lying on the left face pointing forward.
3. Wrist (-0.011, -0.069, +0.108), palm forward direction (0.62, 0.51, 0.60), back of the hand pointing right and down. The knuckles are at x = +0.04..+0.06 on the right side of the gun, which is plausible (the fingers do wrap the right face), but check the palm sits under the handguard and not off to the side.
4. The elbow is at (-0.20, -0.24, -0.06): 20 cm left of the gun axis and 24 cm below it. Real: elbow tucked to about 10-15 cm and further back.

Magazine / charging handle: the scan does not cover these states, so these are the specs to build to.

## 6. Cross-check list before declaring any of the grips done
- [ ] Render the scan from the right, left, behind and top in all four states and look at the finger pad side (not just the numbers).
- [ ] Every wrapped finger's DIP bends in towards the palm, and the pad (not the nail) faces the surface.
- [ ] No fingertip is in an opening with nothing behind it. Count the pad contact area on the grip's front face.
- [ ] Thumb is never pointing out into the air in any state.
- [ ] Right index is straight along the receiver and above the guard.
- [ ] Elbows are tucked in. Both forearms point back toward the body, and no wrist is bent more than about 30 degrees from neutral.
- [ ] Left-side photos of the grip and thumb are missing from our references. If possible add one so that the thumb and finger-tip placement can be verified.

## 7. Where I am unsure (assumptions I would build on)
- Right thumb pad on the left face of the grip (not visible in any photo).
- Pads of the 3 wrapped fingers on the grip's front/left edge (photos show the right side only).
- Support-hand thumb on the left face of the handguard, pointing forward.
- Magazine release finger (thumb versus index): not shown.
- Charging-handle finger layout: from low-resolution frames only.
- CAD dimensions: lateral dimensions (grip width, handguard thickness) were not verifiable, per `cad_dimensions.md`.
