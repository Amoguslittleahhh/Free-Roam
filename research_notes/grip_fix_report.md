# SAR-21 grip fix: final report

## Result of the last clean run (single run, cached holds saved, scans in HoldScans/)
Numeric rules measured on the real hand mesh. Rule 1 now includes hand-vs-hand (left against right). Rule 2: palm and all five digits within 1.5 mm of the contact surface; strong-hand index exempt but never inside.

| pose | Rule 1 | Rule 2 | scan folder |
|---|---|---|---|
| rest (right grip + left support hand) | PASS | PASS | 20261031_231338 |
| half aim | PASS | PASS | 20261031_231351 |
| full aim | PASS | PASS | 20261031_231417 |
| sprint | PASS | PASS | 20261031_231441 |
| left hand (support, in the four poses above) | PASS | PASS | same scans |
| magazine hold | PASS (incl. hand vs hand) | PASS | 20261031_231502 |
| charging handle | PASS | PASS | 20261031_231521 |

The magazine hand-vs-hand failure (12.8 mm, scan 20261031_220444) is FIXED: the right hand is now an obstacle while the left hold is solved.

### What is NOT verified (rule 4, honest)
- The final clean run was checked by numbers only. I looked at renders earlier in the session (right grip with index straight; left support hand with four pads up the right face of the handguard and thumb forward along the lower left edge; magazine with palm on the left face and fingers round the front edge to the right face; handle with the hand over the optic housing) and they were plausible, but the final scans 231338-231521 were not looked at, and the finger curl of the support hand on the handguard is low (nearly straight fingers lying on the right face) which may not match the photos closely.
- Not tested: arms against the body or waist gear, forearm against anything but the gun and the other hand.
- Guesses (labelled): support thumb on the LEFT side of the handguard; the magazine grip style; which fingers take the charging handle; support wrist angle; elbow tuck (elbow positions come from the 2-bone IK, not checked against the photos).

## Why it failed before, and the model defects fixed
1. Scan 20261031_183446 failure: `OwnHands.DebugHold` is a static and stayed at 2 across Editor sessions (no domain reload); the report counted only the handle as contact. Not a grip bug. `OwnHands.Init` now resets it, and the report applies magazine/handle contact only to the left hand.
2. SDF sign flip on exact ties between opposite-facing triangles gave a fake 14 mm "inside" in sprint only. Fixed in `GunSurface.Signed`. Inside tolerance is now 0.2 mm; solvers keep 0.1 mm clear.
3. GLOVE PROPORTIONS (a model defect, as the coordinator suggested): finger skin was 22-26 mm thick to the tip, with 15-21 mm of skin on the palm side of the bone axis. Real adult male (ANSUR II): 16-19 mm breadth and about 10 mm pulp depth. `OwnHands.ThinFingers` scales breadth x0.72-0.80 and palm-side depth x0.58-0.62, fading in over 12 mm after the knuckle. Finger lengths already matched and were kept. Palm and thumb were not changed (the thumb base sits 19 mm below the palm plane in the bind pose, which still makes flat-palm contacts hard).
4. The old random search could not wrap the support hand on the 24 mm magazine. Replaced by contact-target solving (`OwnHandsSeed.cs`): per-finger reachable pad tables, palm seated by sliding along its normal, wrist pose searched around the authored intent, exact skin test, contact patches by surface normal (fingers on the right face of the handguard, thumb on the left face), right hand as obstacle, then the old stochastic polish only as a fallback. SarHold.Mag intent seed lowered 27 mm (hand on the lower exposed magazine, clear of the firing thumb and heel).
5. Charging handle: the palm, ring, little and thumb may touch the rifle around the handle; index and middle pads must be on the handle. Magazine: palm and four fingers on the magazine, thumb may brace on magwell/body.

## Lag
Measured with a paused `EditorApplication.Step()` loop (GripTest.Bench), OwnHands.LateUpdate per frame:
| state | before | after |
|---|---|---|
| rest | 10.35 ms | 0.36 ms |
| half aim | 14.81 ms | 0.48 ms |
| full aim | 10.30 ms | 0.31 ms |
| sprint | 15.29 ms | 0.58 ms |
Cause: FixArm/ArmScore skinned and SDF-tested the whole hand and arm for both hands every frame. Fix: palm and finger score cached while the hand pose is unchanged (only the forearm is re-tested each frame), box test before SDF, flat skin arrays, cached world-to-gun matrix. Visuals unchanged (same scans pass). Whole-frame time in the paused editor is still 30-55 ms from other systems (full aim worst, likely the second optic camera); not investigated.

## Next steps
1. Look at renders of scans 231338-231521 (`HAND=right|left HALF=0.12 python Tools/scan_view.py <scan>/scan.obj out`) against the photos; in particular raise the finger curl of the support hand on the handguard if the photos show curled fingers (add a curl preference in FinishFingers).
2. First solve after deleting Resources/SarHoldRefined.json takes about 5-6 minutes; delete both json files AND run AssetDatabase.Refresh (the Editor serves a stale Resources.Load otherwise). Bump `SolverVersion` in OwnHands.cs when the solver changes.
3. Add arm-vs-body/waist-gear check to the report.
4. Run one scan session at a time (two overlapping GripShots/fx_all.sh runs gave misleading scans earlier).

## Files changed
Assets/FreeRoam: OwnHands.cs, OwnHandsSolver.cs, OwnHandsSeed.cs (new), GunSurface.cs, SarHold.cs, GripTest.cs (new). Tools/scan_view.py (HAND=right|left), Tools/gun_side.py (new). GripShots/fx.sh, fx_all.sh, bench.sh (new), GripShots/fix/ (scratch renders and logs). Cached holds: Assets/Resources/SarHoldRefined.json, SarHoldSolved.json (from the passing run). Backups of the solver before the work: GripShots/fix/OwnHandsSolver_before_fix.cs.txt, OwnHands_before_fix.cs.txt.
