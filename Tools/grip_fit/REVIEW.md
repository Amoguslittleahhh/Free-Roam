# Strict grip review

Rule from the user: fix, review again, and do not move on until the reviewer approves.

## Round 1, 2026-12-23: FAILED
Passed: the firing-hand wrap on the AK and the Glock. Everything else failed or could not be judged.

Fixes, worst first:
1. P90: support hand sits round the barrel; move it lower and back onto the foregrip. While cocking, two fingers enter the trigger opening; only the cocking handle may be hooked.
2. UMP ("mp5") bolt catch: the thumb passes through the trigger guard; it belongs on the catch on the left of the receiver.
3. Fore-end holds (SAR-21, M16, AK, UMP, R870, AWM): still a tray. Seat the palm (heel too), press the finger pads on the far side, thumb down on the near side, wrist straighter (now 45-60 deg). R870 fingertips must stay on the pump, off the barrel. M16 tips below the top of the handguard.
4. Glock support hand: wrist bent about 60-70 deg toward the thumb; fingertips must press over the firing knuckles.
5. AWM magazine hand: four straight fingers bent square at the knuckles (looks flat).
6. AK: thumb at the rear of the magazine on the release paddle, not round the front; the racking hand must hook the charging handle.
7. R870: firing elbow down (forearm crosses the cheek), fingers closed; shell held by thumb and two fingers.
8. M16 and UMP firing fingers splayed at the front edge; P90, AWM and SAR-21 little fingers stick out.
9. Glock and P90 magazine holds; the P90's dropped magazine floats into the torso (film frame 027).
10. SAR-21 thumb during the magazine hold and the lever hand; M16 magazine hand lower, thumb up to the catch; resting trigger fingers on the frame.

Pictures the next round needs: reloads from the right (AK rack, AWM bolt), an R870 reload, brighter views of the firing hand from the left, trigger pressed in the game, police hands.

## Round 2, 2026-12-23: FAILED
Finger shape passes on every gun; most old points fixed. Blocking, worst first:
- B1 M16, UMP, Glock: the old magazine is back in the gun for one frame just before the new one appears.
- B2 UMP: a chip floats in front and the well's rim travels with the magazine. P90: a plate flies beside the magazine, a spike hangs from the sight bridge, the top of the stock is missing without the magazine.
- B3 M16: nose comes out of the right side of the stock.
- B4 Support fingers pass through the gun on the way back to the fore-end (SAR-21, M16, UMP, AWM, P90).
- B5 AK magazine sunk into the forearm, fingers through it while the hand opens.
- B6 R870 firing hand: three fingers curl in the air under the receiver, guard cuts a finger.
- B7 UMP and AWM: middle finger inside the trigger guard.
- B8 P90: support thumb through the trigger opening onto the trigger finger; skin needles; firing little finger through the grip.
- B9 New magazines and shells pop into a visibly empty hand: needs a pouch or a hidden moment.
- B10 AWM: bolt hand beside the knob; magazine moves on an open palm.
- B11 M16 firing fingers spread and off the grip (UMP milder).
- B12 SAR-21 trigger finger above the blade?
- B13 Fore-end not seated: M16 tips above the top, thumb off; R870 tips over the barrel, thumb past the pump; AWM gap at the web.
- B14 Wrists: P90 at the hip 80-90, R870 loading 60-70.
- B15 Glock: slide must be locked back when empty; hand slips while racking; support index in the guard?
Extra pictures wanted: SAR-21 trigger and Glock guard close up, AK rack and AWM bolt from right, front and above, a whole R870 reload with the pump, police reloads, every frame round the new magazine's appearance.

### After round 2 (fixes made, NOT reviewed yet)
All of B1-B15 worked on: trigger-guard rule and face contact in `fit6.py`, new holds, open hands before and after every hold (`Off`), belt with real spare magazines and shells, UMP and P90 parts sorted, eyes above the comb, Glock slide locked open, longer AWM magazine.
Pictures for round 3 are in `_work/film/` (grip_*.jpg, re_*.jpg, police re_*_cop*.jpg). Round 3 has not been run: the user halted the work.
Seen but not fixed: the shotgun's spare shells reappear 4 s after loading; the later films were taken in rain and dusk, so they are darker.

## Round 3, 2026-12-24 (player only): FAILED
Passed: AK hold, R870 firing hand, SAR-21 fore-end palm, SAR-21/M16/UMP magazine grips, bolt-catch thumbs, M16 kept magazine, Glock magazine change and rack. Finger thickness normal everywhere. Blocking, worst first:
- C1 R870 reload: left arm through the chest (3L 014-016, 038-039), elbow pinched, wrist 70-90 at the belt. Elbow 15 cm out, 10-15 down, palm to the body.
- C2 Glock: support index passes through the guard's bottom bar; fingers down 1.5 cm.
- C3 SAR-21: fingers through the right side of the handguard on the return (0R 075-077); route 6 cm left, 5 below.
- C4 M16, UMP empty reload: left hand sweeps through the magazine (0R 011-013); 8 cm left first.
- C5 M16: right wall of the magazine well leaves with the magazine, spike in front, ledge on the magazine.
- C6 P90 reload: a) firing little finger through the grip bar (0L 014-024); b) old magazine through the sight bridge post; c) support index jumps through the hand stop (0R 081-086).
- C7 SAR-21 trigger finger 2.5 cm above and 2 cm in front of the blade. C12 the same for P90 and UMP (2 cm back, 1-1.5 in).
- C8 M16: nose in the stock.
- C9 AWM: open bolt knob floats without a bolt body; the hand closes 3-4 cm off the knob.
- C10 R870 fore-end: hand 3 cm forward, tips 1.5 cm down, off the barrel.
- C11 M16, UMP firing hand: three fingers 2-2.5 cm further round.
- C13 AK magazine hand: wrist 65-80 degrees. C14 AWM magazine drops through the fingers (0R 043-045).
- C15 AWM: little finger in the air (hand up 1.5-2 cm); left wrist 40-45, elbow in under the rifle.
- C16 M16 and R870 support thumbs 1.5-2 cm off. C17 P90 skin slivers beside the trigger (crack in the model).
Minor: M16 right index should press the magazine release; index across the guard during M16/UMP reloads; AK racking thumb and small fingers hang; R870 case leaves the solid right side (port is on the left of the model); shell vanishes early.
Own finds: every face was turned about 45 degrees to the right of the target while aiming (clips), officers' stocks sank 7-12 cm into the vest.

### After round 3 (halted by the user on 2026-12-24; fixes made, NOT filmed and NOT reviewed)
In the code and data, compiled, only checked in the fitter's own pictures:
- Faces look down the barrel (`Twist`, `toward` in HumanGuns, `clipYaw` in HumanMove): seen in the game, good. C8 probably solved by this.
- Officers' pocket lies over the vest (`IsCop` in AimPose) and the loop no longer turns the chest after placing the gun: depth not measured again.
- Refitted, player: UMP, M16, AWM, P90 firing hands and trigger fingers; resting index above the guard (`rest.py`); fore-ends M16, AWM, R870; Glock and P90 support hands. Swat: the same guns.
- P90: the middle finger went through the trigger (the cause of C17); the hand is now below the guard. C6a was no fault: the bottom between the two grips is open. C7 is disputed: the SAR-21's trigger is the wide block with the hollow front, and the pad lies on it (`cut.py`, `slice.py` show it).
- Models (GunKit): M16 well and rim stay on the gun, magazine has a top; AWM bolt body and a grip 2 cm longer; crack behind the P90's trigger closed; R870 mirrored (port on the right).
- Reload paths: hands pass waypoints without stopping (`Via`, `Speed`); C3, C4 go out to the left first; P90 magazine is drawn out backwards; AWM and P90 magazines go back on the belt (C14).
Still to do: C1 (R870 arm at the belt; try other `ShellGrab` angles), C13 (AK magazine wrist), check C9's hand on the knob; Swat Glock support hand (2.7 mm deep), Swat resting index on UMP and AWM (16-27 mm off).
Next: `grips` for every gun, look, `refilm`, `cop`/`copre` (weather is now cleared by `stagef`), then round 4. Not started: first person, police in play, frame rate.

## Round 4, 2026-12-24 (player; split over reviewers)
P90 hold APPROVED; R870 and AWM holds and all three reloads FAILED. C1, C6, C9, C10, C12, C14-C17 fixed. Blocking:
- D1 AWM bolt: right wrist folded 80-90 (0B 009-022, 105-117); elbow 15-20 cm out, 5-10 back.
- D2 R870: used shells pop back on the belt during the reload. D3 the hand goes through the neighbouring shells.
- D4 P90: left wrist 75-80 while drawing/inserting the magazine, 65-75 at the belt; elbow up and out.
- D5 P90 cocking handle does not move with the hand; index straight instead of hooking.
- D6 R870 trigger finger beside the trigger. D7 shell never goes into the tube. D8 AWM support index tip over the stock's top edge, fingers fanned.
SAR-21, M16, UMP and Glock holds APPROVED; their reloads FAILED:
- E1 M16: fingers through the handguard on the return (0R 070-072): close only when the palm touches.
- E2 SAR-21: index through the scope mount's front leg (066-067) and through the scope tube when leaving (070-072). E3 its cocking lever does not move.
- E4 Glock: left fingertips out of the right of the slide (0R 065). E5 M16, UMP: wrist folded 90 on the way to the belt (0R 012-016).
- Minor: wrists 60-75 at the belt (tilt the spare magazine), M16 thumb and little finger, UMP trigger finger 0.5 cm back, Glock support thumb 1 cm off.

## Round 5, 2026-12-24
ALL EIGHT player holds APPROVED (R870, AWM, AK in this round). Reloads APPROVED: UMP, Glock, AK (empty). FAILED:
- G1 M16 empty: fingers through the handguard on the return, 0R 071-072 (12R clean). G2 SAR-21: index through the scope mount's front leg, 066-067. G3 M16 with rounds left: hand through the spare magazine after the stow, 12R 032-036 (same path on SAR-21, UMP: film them).
- G4 AWM: handle stays behind, only a rod moves; hand holds the rod; wrist 70-80. G5 R870: ring and little fingertips through the shells. G6 P90: spare magazine through the left forearm while carried.
Officer: Glock hold and reload APPROVED. SAR-21 and UMP FAILED: H1 left fingers through receiver / magazine well on the return; H2 firing thumb not round the grip; H3 trigger finger straight beside the blade; H4 SAR-21 fingers sunk in the grip; H6 UMP stock in the vest while carried; H7 wrist folded to the belt.

### After round 5 (2026-12-24, evening)
The old check (`pen`) missed real clipping; `_work/grip/true6.py` (the grip page's own measure) is the judge now. All player holds at most 0.7 mm in metal, officer hands rebuilt (thumb round the grip, trigger finger on the blade). G1-G6, H1, H6, H7 worked on: reach in the reload stance (`LeftK`, `Nearer`, `reachYaw`), palm first then fingers, AWM bolt with a real handle, belt moves outward. EXCEPTION: `Remy/sar21/L`, `/R`, `.trg/R` are the USER'S OWN and override all rules: not to be refitted, not to be failed for clipping.
Round 6 pending.

## Round 6, 2026-12-24
Holds APPROVED: M16, Glock, P90, AK (R870, AWM from round 5). Reloads APPROVED: M16 empty, UMP empty, Glock both, P90, R870, AK; officer Glock hold and reload. FAILED:
- J1/F1 SAR-21 lever, AWM bolt (P90, AK too) do not move the SECOND time the same kind of gun is taken up: `Drills()` kept the destroyed object. J2 spare magazine pops onto the belt during a reload (`refillAt`).
- J3 M16, J4 UMP with rounds left: hand through the spare after the stow (`KeptAt` further back). J5 UMP trigger finger beside the blade (player); H3 same on the officer's UMP and SAR-21.
- H6 officer's stock and SAR-21 magazine in the vest while carried (`CopOut`); long guns pass through the body when drawn (`Round`, `DrawOut`).

## Round 7, 2026-12-24
APPROVED now: UMP hold (player), officer SAR-21 and UMP hold and reload, reloads SAR-21, M16, UMP, AWM, AK, R870. J1-J5, F1, H3 fixed. FAILED: K1 Glock with rounds left, support thumb through the guard on the return (8R 082-083); K2 P90, fingertip through the receiver at the knob (0R 088); B1 officer's butt sunk 4-6 cm in the vest at the low ready; B2 stock through the right upper arm in the draw.

## Round 8, 2026-12-25
APPROVED: K1 Glock with rounds left, K2 P90, B1 officer's low ready. FAILED: B2, the stock went through the raised upper arm in the draw. After the round the draw was rebuilt (`DrawWay` in HumanGuns.cs: the gun comes down behind the right hip, passes under the armpit, up to the shoulder; the hand waits at the hip, `Forward` lets the shoulder reach, putting away is the same way back). Pictures of the officer (SAR-21, UMP) and of the player's draw look clean, but NOT yet reviewed. Also fixed, not filmed: the new gun flashed at the feet for one frame when changing guns; the see-through crack in the P90. Next: `_work/draw6.sh`, then round 9 (B2, the player's draw, putting away).

## Rounds 9-11, 2026-12-26
Round 9: Q quick gun change, S P90 crack APPROVED; the draw still cut the upper arm, the left hand rose through the gun when it was put away, the firing hand closed before the gun was there. Round 10: officer's draw APPROVED; the player's stock cut the front of the armpit, the elbow folded into the body at the pistol draw. Round 11: B2 and D (draw, officer and player) APPROVED; P: the index finger left the UMP one frame too late; N: a second long gun popped onto the back. Both changed since (hand clear before the gun turns; only one long gun is ever shown and none while one is in the hands).
How the way of the gun was found: `HumanDrawSim.cs` plays the whole draw inside one call for nine gun/body pairs and measures the gun against arms, trunk, armpit, thigh and the waiting hand; `Human.SimFit` searches the way points (`_work/sim2.sh`, about 6 minutes; the Game window stands still meanwhile). `Way0..2`, `Dir1..2`, `DrawBeat`, `PoleA`, `StowAt/Out` in HumanGuns.cs are its result: do not turn them by hand, run it again.
The rifle stays on the back and the pistol at the hip (`Human.Carried`).

## Round 12, 2026-12-26
P (putting away) and N (rifle on the back, pistol at the hip) APPROVED: nothing is open. Minor, changed afterwards but not filmed: the firing hand closed before it touched the pistol (pu 014-015); the rifle's spare magazine turned into the pistol's while the rifle was still in the hands.
