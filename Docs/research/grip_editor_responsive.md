# Editor stays responsive during the hold solve

## What was wrong
The first solve (no cache) ran inside one LateUpdate: 270-600 s with the Editor main window Responding=False (measured again: 100% of samples False during the old synchronous solve), which froze Win+D.

## What was done
- New `Assets/FreeRoam/OwnHandsAsync.cs`: time-sliced driver. The solver is now iterators (`RefineHold`, `SeedHold`+`evalCand`, `BuildReach`, `FinishFingers`, `SolveSupport(Core)`, `RefineRightCached`, `SolveAllCo`). Loops call `Over()` and `yield return null`; `SolveSlice()` (start of LateUpdate) steps them for at most `SliceBudgetMs` (6 ms; 120 ms while the Editor is paused, i.e. scripted Step loops).
- Same math, same order, no threads. Between slices the visible hands are posed from the fallback holds (SarHold seeds / last cache); the solver works on copies (tL, tMag, tCharge) committed at the end; its own hand state is snapshotted/restored per slice; world-space values kept across a yield are rebased with the gun's motion (sway/walking); it only advances while the rifle is at rest and not busy.
- Progress is logged every 10 s (`OwnHands: solving '<stage>' ...`), a slice over budget+12 ms is logged. Cancel: `OnDestroy`/`Init` call `AbortSolve` (disposes iterators, resets SearchGuide/obsOn/contactSurfs/curl); verified: leaving play mode cancelled a running solve ("hold solve cancelled after 1544 slices").
- The old `SolveHand` searches for left/mag/charge in `SolveAll` are skipped when Manual+RefineFingers (RefineRightCached overwrote them; they cost ~20 %). `AsyncSolve=false` runs the same steps synchronously (`RunSync`).
- Test hooks (statics survive play sessions, domain reload is off): `OwnHands.TestNoCache` (one-shot, ignores caches and writes `GripShots/fix/<TestTag>_Refined/Solved.json`), `AsyncSolve`, `SliceBudgetMs`, `PausedBudgetMs`. Defaults restored: async, no test cache.

## Verified
- Identical result: synchronous run (A3) vs time-sliced run (B), all 4 holds, every joint angle / wrist / fwd / dorsal: max difference 0 (bit-identical). The cold real-time solve that wrote the current cache is also identical to B.
- Responsiveness: cold solve, unpaused play, async 6 ms budget, ~6.8 min wall (255 s of work, 39k slices): 390 polls of Get-Process Unity over the solve, 0 not Responding. Game ran ~97 fps meanwhile. Longest slices: ~50-90 ms once or twice (atomic pieces: hand-obstacle build, one FinishFingers/HoldFails step); typical 6 ms.
- Cache: Assets/Resources/SarHoldRefined.json and SarHoldSolved.json regenerated (12:53) from current code, identical to the verified run.
- Rule scans (HoldScans/20261101_1253xx-1254xx, rest, half, full, sprint, mag, handle): Rule 1 PASS and Rule 2 PASS on all six. (Right index "not touching" is the exempt strong-hand index.) Rule 3 FAIL in the mag scan (arm 31.8 mm into chest) and Rule 5 FAIL there: arm/elbow work of the other agent, not touched by this change.
- Compiles clean (`unity recompile`), including CarController, WeaponAim.Driving, PlayerController. Play mode stopped at the end.

## Frame time at full aim (2560x1440, paused Step loop, Bench 100 frames)
rest 6.3 ms; full aim 12.0 ms with the scope camera as it was. The scope camera (second full scene render at full screen size, ARGBHalf) costs ~6 ms. Options measured: no scope shadows 11.2, no post 11.3, RT scale 0.5: 8.6 ms, scale 0.5 + no shadows/post 8.3, render every 2nd frame 9.6. Applied: `ArtistView.ScopeRtScale = 0.5f` (default; shadows and post kept so the picture looks the same apart from resolution; statics `ScopeShadows`, `ScopePost`, `ScopeEvery` exist to cut further). The earlier 30-55 ms was not reproduced in a quiet Editor (it was measured while other work shared the Editor/GPU). OwnHands.LateUpdate is ~1 ms (FixArm).

## Leftovers / notes
- Scope RT at half resolution is slightly softer; set `ArtistView.ScopeRtScale = 0.75f` if the lens looks too soft.
- `SolverVersion` was not bumped (solver logic unchanged by this work); delete both JSONs only with `OwnHands.TestNoCache` for tests.
- Left-over `*.bak` files in the project root are untracked scratch from earlier work. GripShots/fix/{A,A2,A3,B}_*.json are test outputs.
- Slow stepping: a cold solve in a scripted Step loop needs ~2300 steps at 120 ms; unpaused it needs ~7 minutes.
