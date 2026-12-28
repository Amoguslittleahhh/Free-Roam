# Free Roam — game to-do (updated 2026-12-23)

Original open-world city game in the style of a crime sandbox, built from code at Play (`Assets/FreeRoam/FreeRoamBootstrap.cs` → `Assets/FreeRoam/Game/Game.cs`). Goal: as real-life accurate as possible (real physics, anatomy, measurements). Where something can't be made realistic by code, use downloaded models (Sketchfab, CC-BY only, credited in `CREDITS.md`).

## State
- Nothing committed. Compiles cleanly. The Unity Editor was closed after a crash (see below): reopen it yourself.
- Third-party models: `Assets/Sketchfab/` (1.2 GB of .glb), prepared prefabs in `Assets/Resources/Cars/` (0.9 GB) and `Assets/Resources/Props/` (0.2 GB). `_downloads/mixamo/` (236 MB) is still safe to delete.
- Prep tools (menu Tools/Free Roam): `CarPrep` (cars: orient, real length, wheels split by finding tyre islands, Mesh LODs, previews), `PropPrep` (props/trees/buildings: real height, unlit→lit, triangle budget, LOD levels for instancing). Re-run one model per call; previews go to `_work/carprev`, `_work/propprev`.

## Done this session
- Fixed: Domain Reload is off in this editor, so statics survived between Plays and the game crashed at frame 2 (stale people list, destroyed materials). Every game class now resets its statics on start.
- Verified: killing a witnessed civilian gives 3 stars after the witness's call.
- Cars are now real 3D models with real specs: Honda e (electric, 113 kW), Toyota Camry 2.5 and Hyundai Accent (sedans), Toyota Prius (taxi, hybrid as e-drive), Toyota Fortuner 2.8D (SUV, 4WD), Porsche 930 Turbo (no traction control, as in 1975), Toyota Vellfire 3.5 (MPV). Police = Camry with roof light bar. Wheelbase, track and tyre radius are measured from each model (match the data sheets within ~1 %). Paint colours vary, model lamps light up (head/brake), drivers sit at each model's real wheel (Fortuner and Vellfire are right-hand drive; the others left-hand drive).
- Predictive traction control (drive force held at 85 % of the driven tyres' grip); everyday AI drivers pull away gently.
- Traffic AI fixes: aim point on the lane line (cars used to swing wide into kerbs after turns), red-light check now runs until the stop line (cars crept through on red), committed once past the line, yellow-box rule, waits for late crossers. Crashes went from ~30/min to a few small junction scrapes per 2 min; average speed 25–34 km/h.
- City: coconut palms along the streets, scanned shade trees and tropical plant beds in parks, scanned benches, litter bins and fire hydrants on the pavements, a shophouse conservation district (north-west of centre) and five-storey walk-up blocks on low-rise lots. All drawn with GPU instancing (`PropInstancer`), three detail levels by distance.
- People: Mesh LODs on the Mixamo characters; off-screen people are not posed.

## Done 2026-11-17 (evening)
- Fixed: tumbling out of a moving car threw "CharacterController.Move called on inactive controller" and Error Pause froze the game (looked like missing animations). Fixed: after an arrest the old player body stayed standing for 20 s (the "clone").
- `GraphicsTier`: integrated GPU (the user's Intel Arc 140T) → 70 % render scale + FSR upscaling, 2 shadow cascades / 70 m, fewer cars (26) and people (36), shorter prop draw distance. Real-time reflection probe following the camera (cars reflect sky/street). Contrast + vignette grade.
- City block meshes merged into 4×4-block districts: draw calls ~5,000 → ~1,360, render-submit CPU 12.5 → 2.6 ms. Editor Play at 2560×1440: ~36 fps, GPU ~18 ms; the rest is the Editor presenting its own windows (a standalone build will be faster). `PerfProbe.Report()` prints per-phase times.

- Visuals: photographed PBR materials (ambientCG CC0) for building facades (red/grey/tan brick with lit-window night emission, glass and office curtain walls), road, pavement, concrete and grass; roughness floored to real values. SSAO retuned (half resolution, low samples). Built by `TexPrep` (Tools/Free Roam/Prepare PBR materials).

## Done 2026-11-18 (human animation)
- Feet slid because clips played at the wrong speeds (old jog 2.0 m/s used at 3.2, old sprint 3.1 m/s used at 6.5 and it didn't even loop: 1.5 m pose jump, 46 cm head sway). Replaced the locomotion set with the best-scoring Mixamo clips (scored ~40 candidates on foot slip, drift, cadence, loop): Standard Walk (m) / Female Walk, Slow Run / Female Run, Fast Run, Two Cycle Sprint, Standing Walk/Run Back/Left/Right (matched set), plus fall, land, cross punch, get up (back/front), terrified.
- `MixamoSetup.Build()` now measures each clip's real ground speed (planted foot) and builds a 2D directional blend per body type (`People.controller`, `PeopleF.controller`, gaits in `*_gait.txt`). `Human` feeds body-frame velocity scaled to height and scales playback rate so the feet keep pace; aiming plays strafe/back clips. Fall/land, punch layer, get-up after knock-downs (people can't move until standing), cower when panicked and still, hands-up IK.
- Measured in play (`FootSlipProbe`, `Player.DbgMove` test hook): planted-foot slip walk ~3 %, jog ~7 %, sprint ~5 %, aim back ~7 %, strafe 5–10 % (was 37–52 % for jog/sprint).

## Done 2026-12-23 (graphics and grips)
- Hands: 48 holds fitted offline on the real meshes (`Tools/grip_fit/`, data `Resources/GripHolds.json`): 8 guns x player and police, magazines, steering wheel x 4 bodies. `Human.HoldFitted / PlaceGun / Reload / HoldWheel / Arm`: butt in the shoulder pocket, sights at eye level, elbow swung to keep the wrist straight and the arm out of the body, forearm shares the twist. Hands land on every hold with 0 mm miss; deepest skin in metal 2.8 mm. Third-person reload carries the magazine to the belt and back.
- Drivers sit on their models' real seats and hold the models' real wheels (`Spec.wheelC/wheelTilt/wheelR`); they lean or slide the seat if their arms are short.
- `GunKit`: gun meshes parsed once (was at every weapon change), merged per material, creased smooth normals, steel / polymer / wood shader. The AWM was mirrored (bolt on the left): fixed.
- Shaders in `Resources/Shaders`: Ground (asphalt with wheel tracks, oil, patches, cracks, manholes; paving; grass; concrete; worn paint; puddles and ripples), Facade, Shop (interiors behind the glass, 32 made-up shop names, shutters at night), Gun, Sky (scattering, clouds, stars, moon). `CityArt.Sky` is the same formula in C# and drives ambient, fog and sun colour.
- Root causes fixed: the Road texture had its own yellow lines (now Asphalt); real-time reflection probes were off in the quality settings, so everything always mirrored one frozen daytime sky (white grass and blue glass at night); lamp and sun colours were converted twice (orange lamps); rain never wetted the photographed roads; leaves were metallic.
- `StreetReflection` replaces Unity's reflection probe, which crashed the D3D12 driver twice in this Unity version. Do not turn `realtimeReflectionProbes` back on.
- `ModelTex` (editor): compressed 2048 px copies of the models' 4096 px uncompressed textures: graphics memory 6.7 GB -> 1.9 GB. Run once per model after CarPrep / PropPrep.
- `Hitch.Span("name")`: slow frames in the FPS bench list which part of the game took the time. `Tools/compile_check.sh` compiles all scripts without Unity. `Tools/shots.sh`: test pictures from a running (windowless) game.
- Tests ran in a windowless editor: `Unity.exe -batchmode -projectPath .` (no Hub, no window). It has no keyboard, so `Player.Update` does nothing until you add one: `InputSystem.AddDevice<Keyboard>()` and `<Mouse>()`.
- Uploads: `python Tools/slow_push.py <commits>` waits while Roblox runs, then pushes at up to 100 KB/s and backs off when ping rises.
- Fixed: first-person gloves and chest gear stayed on screen after switching back to third person; first person now shows the gun in hand.
- Open: First-person SAR-21 view keeps its own hands (strict Rule 7 gaps as before); support hand on a sprinting carry not looked at.

## Done 2026-12-23 (interface and code)
- Interface rebuilt on UI Toolkit (the old one was IMGUI). `Game/UI/`: `Ui` (panel, DIN typeface, colours, sounds), `Shapes` (vector icons, shades), `CityMap` (radar, big map, street names, route), `Pages` (title, map, record, settings, controls), `Shops` (gun store, weapons, hospital, turning 3D gun), `Wheel` (hold Q). Live display in `Game/Hud.cs`; all styles in `Resources/UI/Game.uss`. `Hud` alone sets the clock, the mouse and the sound pause.
- `GameSettings` (saved options, quality levels), `Stats` (session record). Gun pictures: `GunIcons.Shoot()` in play, `Tools/make_gun_icons.py`, `GunIcons.Import()` (not during play: a refresh there reloads the scripts).
- Keys: Q tap = next gun, hold = wheel; M map; first person X fire mode, T strike, C ice pack.
- First person: rounds go through the game's projectiles (they did no harm before), magazine and reserve are shared with third person, clashing keys separated.
- Simulation: `Warmup` prepares guns, sounds, models and shaders at start; one spawn per frame (`Budget`); pooled sounds, tracers and marks; parked cars sleep; endless police reinforcements, stuck searches, sirens of empty cars and others fixed.
- Arrest: the player stayed on the spot instead of waking at the station. Lamp posts and trunks no longer push the camera into the player's back.
- Measured (integrated Arc 140T, 2880 x 1565, windowless editor): standing 39 fps, worst frame 36 ms; driving 54 fps, two frames over 50 ms, both during test commands.
- Interface pictures without a window: `Tools/ui_shots.sh` (`uion`, `uishot name '<C#>'`). In batch mode the title page is skipped.
- Open: the shade tree's leaves are a solid lump up close (its scan); the gauge and menus are not tried with a gamepad; nothing is saved between sessions except the options.

## In progress since 2026-12-23 (movement, gun handling, reloads)
- Movement (`Game/HumanMove.cs`, `Player.Steer/Turn`): walk 1.6, jog 3.8, sprint 6.5 m/s; lean, stops, turning on the spot, feet on kerbs, run-up jump, landing dip, footsteps. Three clip sets per body: empty hands, long gun, raised pistol (Mixamo Pro Rifle and Pistol packs).
- Movement, second round (2026-12-24): the player's feet are placed by `Human.Feet` (`HumanMove.cs`): a foot on the ground stays put, the clip runs at a human cadence and its step is stretched to the speed, kerbs and stairs are cleared, standing turns are real steps. `MixamoSetup.Stance` measures per clip how Remy's feet must be levelled (columns of `People_gait.txt`; run `MixamoSetup.Controllers()` after changing a clip). Standing is its own animator state; `Human.Gear` changes states, `Settle` takes out pose jumps. Test: `MoveProbe.Run("name", "walk0,jog0,stairs0")`, then `python Tools/move_report.py name`.
- The raw rifle and pistol clips are NOT in the repository (they may not be republished). `Tools/anim_sources.txt` says which Mixamo file goes where; afterwards run `MixamoSetup.Controllers()`.
- Guns (`Game/HumanGuns.cs`): the gun lies in the mocap hands, then blends to aim, reload, draw and put away. Per-gun reload drills with times: AK rocks the magazine and racks with the right hand, M16 and UMP use the bolt catch, Glock overhand slide rack, SAR-21 top lever, P90 magazine on top, AWM bolt, R870 shell by shell. `Game/Casings.cs`: spent cases and dropped magazines.
- Hands: `Tools/grip_fit/fit6.py`, 88 holds.
- `GunKit` now separates magazines, bolts and the pump cleanly (AK, UMP, P90 and SAR-21 magazines had parts of the gun in them, or the other way round).
- Test films without a window: `Tools/film.sh` (`grips <Gun>`, `refilm <Gun> <rounds> <secs>`).
- Grip reviews: 12 strict rounds, see `Tools/grip_fit/REVIEW.md`. Drawing and putting away: the gun swings round behind and under the arm (`Human.DrawWay`, way points found by `HumanDrawSim.cs`); the rifle used last stays on the back, the pistol at the hip (`Human.Carried`).
- Movement, third round (2026-12-26): stairs taken step by step (the body follows the line of the flight when running), ramps and kerbs without knee twitches, feet also placed for the eight people nearest the camera (about 50 us each frame for all of them together).
- The "MP5A5" model is really a UMP: rename it with its figures.

- 2026-12-27: the open hand closes on the pistol when the palm touches; the rifle's spare magazine leaves the belt with the rifle; officers shoot from the muzzle, hold their fire while somebody stands in the way and do not stand in the same spot; first person and a real police fight filmed and fine. Test Editor: it used to run an EMPTY scene (no film curve, no first-person rig); `startplay` opens SampleScene now. Daylight exposure raised (shade was almost black in the real game), it opens further at dusk and dawn (`Game.Update`).

## Standalone build and frame rate (2026-12-26)
- `Assets/FreeRoam/Editor/Builder.cs`: `Builder.KeepShaders()` in Play (one small material for every shader variant that code-made materials need, in `Resources/Keep`; run it again after adding a new kind of material), then `Builder.Build()` -> `Builds/FreeRoam/FreeRoam.exe` (2 GB, about 10 minutes, not in the repository).
- Benchmark in the built game: `FreeRoam.exe -perfbench stand,walk,drive,fight 40 name -novsync [-shots]` writes `name.csv` beside the exe and quits.
- Measured in play in the built game (Arc 140T, 1920 x 1200 window, no vsync), old and new way by turns every second, 40 s each: 1% low standing 41 -> 52, walking 45 -> 57, driving 32 -> 34, police fight 44 -> 52 fps; 0.9-1.8 ms per frame saved, same picture. Repeat: `python _work/perf/oldnew.py on`, `bash _work/perf/oldnew.sh`. Absolute numbers move by 20 % with heat and with an Editor open beside it. Driving is the weakest (graphics card, 20 ms at the 95th percentile): look there next.
- In the Editor long frames come from the Editor itself (EditorLoop 3 -> 12 ms), not from the game: judge smoothness in the build.

## City life: the 31 wishes (branch `city-life`, started 2026-12-27, HALTED by the user half way)

**State on 28 Dec 2026 (branch `city-life`, not pushed):** part 2 is merged and compiles: interiors with lifts and homes, MRT trains, tanks and rescue vehicles, 14 jobs, phone, saving, tutorial, new sounds. First run done: starts without errors, 333 places. Seen inside and good: minimart, bank, hospital, police post, mall, clothes, library, hotel, condominium, City Hall, dealer cellar, workwear, gym, school, workshop, and the flats' corridor. Compiled but not yet run: rain error indoors fixed, feet on the floor for everybody who sits, darker outline on the display text, fountain rim. Next: start the hidden Unity (`_work/startunity.sh`, wait until it is up), `_work/begin.sh 45`, look at those four, then `_work/lift.sh` (lift ride and own flat), temples, MRT/tanks, jobs/phone/saving/tutorial, sounds; measure 60/120 fps with everything in; build to `Builds/FreeRoam`.
Checked in play: traffic, buses (board, ring, get off), taxi (call to fare), shops, police talk and gunfight, death and arrest, sights of 7 guns, climbing, jump 0.55 m, sprint 18 s, arms clear of holstered guns. Still open: ice pack, hiding guns (J), witness calls, SAR-21 in first person.
The picture enlarger is now Unity's STP; the XeSS bridge was removed (it hung the graphics driver).
Part 1 of the new city measured in `Builds/Next` with frame generation: walk and sprint 120.0 avg, 1 % low 120; drive 118 avg, 1 % low 50; fight and turn 118 avg, 1 % low 58.

The user's list: 1 better picture (with frame generation everything must look like the original object), 2 a way to get guns and bullets, 3 first person and per-gun sights, 4 movement glitches and jump height, 5 buildings one can enter, 6 hospital and bills, 7 money without killing, 8 hiding guns, 9 reasonable police, uniforms, lowering the wanted level, 10 sound, 11 no invisible walls, 12 hidden gun dealers, 13 hands through holstered guns, 14 more people and dialogue, 15 fitting interiors with lifts and flats, 16 tutorial, 17 which key takes which gun, 18 sprint, 19 food, 20 honking, 21 cars not going on green, 22 jams, 23 buses, taxis, MRT, 24 malls, 25 Singaporean tanks, 26 ice pack for every gun, 27 variety of special buildings, 28 bigger map, 29 armour pieces, 30 ammunition packs, 31 a home for everybody.
How the work is split: shared rules and file ownership in `_work/citylife/brief.md`, the eight tasks in `_work/citylife/lanes.js`, finished reports in `_work/citylife/report_*.md` (they list lines still needed in other files).
**The code of the new city has never been run in the game.** State of each part:
- Shops, goods, food, armour, ammunition, hospital, arrest, display (part 1): written, compiles, untested. Part 2 (jobs, phone, saving, tutorial, home): only just begun, nothing usable.
- Police, witnesses, hidden guns, people, talk (part 1): written, compiles, untested. Part 2 (sound): not done.
- Map (22 x 22 blocks, districts, special buildings, dealers, edge of the map; part 1): most is written (`City*.cs`), stopped while it was being checked offline, no report. Part 2 (interiors, lifts): not begun, `Life/Interiors.cs` is a stub: nothing can be entered yet.
- Traffic, signals, buses, taxis, road works (part 1): written, stopped in the middle of the railway (`Life/MetroBuild.cs` is switched off with `#if METRO`: the trains are missing). Part 2 (tanks, heavy vehicles): not begun.
- Picture: tested in a copy of the old city (`_work/gfx`). Intel's XeSS upscaler rebuilds the picture (`Xess.cs`, `Tools/xess`), pictures at 3/4 of a very fine screen, sharp filter, better outlines in calculated pictures. Generated against real middle pictures: walking 43 dB, driving 33-41 dB, fast turning 28-31 dB (up to 4 % of points visibly off). TO SWITCH IT ON in the real project: `bash Tools/xess/get.sh` (library not in the repository), add `ENABLE_UPSCALER_FRAMEWORK` to the scripting defines (Standalone), set both DLLs in `Assets/Plugins/x86_64` to Windows x64 only. Without that the game keeps the old upscaling. 120 fps held walking and sprinting (119 on average, 1% lows about 70); the other scenes were disturbed by compiles and must be measured again.
- First person with the player's own body (`BodyView.cs`) for every gun except the SAR-21 (which keeps its hand-made view): seen working for all seven; the new sights (`GunSights.cs`) are written but not yet looked at.
- Written, compiles, never tried: climbing over edges up to 2.2 m, higher jump, new sprint and stamina (hold or tap), arms clear of holstered guns, ice pack (C), fire selector (X), hide guns (J), protection by body part.
Next: get the whole thing to run once in the hidden Editor and fix what breaks (start with the map), then the lines the reports ask for, then the open halves above, then measure 60 / 120 fps again, then build.

## Goal: 60 fps with 1% lows of 55+ everywhere, then 120 fps with frame generation (branch `fps60`, 2026-12-27)
Judged in the built game at 2880 x 1800 with vertical sync, by what the screen itself records as shown (`_work/perf/shown.py`), not in the Editor.
State: REACHED on the user's laptop (2026-12-27 evening), eight scenes each (walk, sprint, drive, police fight, turning, standing, night, night drive in rain), judged by the screen's own record:
- 60 without frame generation (18 s each): 60.0 on average in all, 1% lows 60 in seven scenes, 57 in the fight.
- 120 with frame generation, switching by itself as in play (24 s each, over three minutes in a row): 119.7-120.0, 1% lows 93-120, no pause. The picture is then drawn at about 1000 x 630 and scaled up (at 60: about 1300-1800 wide).
- Other programs that take a lot of processor time still cost pictures: the chip has about 38 W for everything, in performance mode, too.
How it works:
- `Pace.cs`: every picture stays for the same number of refreshes, one in reserve, 4 helper threads, resolution follows the graphics time (own clock: `Tools/gpu_clock`).
- `FrameGen.cs`, `FrameGen.compute`, `FrameGenMove/Show.shader`: one turn of the loop = one real picture and two shown (a second FinishFrameRendering + PresentAfterDraw in the player loop). The middle picture comes from colour, distance and motion of both neighbours. Setting "Frame generation" (default on, needs 100 Hz or more, vertical sync, no frame limit; never in the Editor). Check against real middle pictures: `_work/perf/fg.sh`, `probe.py`.
- Built with IL2CPP (`Builder.Build()`; Unity module "Windows Build Support (IL2CPP)" installed); dev builds stay Mono.
Traps found: `GraphicsTier.Integrated` was false while the city was built, so the short detail distances never applied in the built game; `Builder.KeepShaders()` lost the "transparent" and "emission" switches (white squares for smoke): it now reports what is lost; an idle hidden Unity takes 1.3 cores and with them the graphics power: freeze or close it while measuring (`fair.sh` does, and lists what else ran).
Also part of it: people have exact hit shapes only near the player or in his line of fire (`Human.Shapes`), limp bodies are made when somebody goes down (`Limp`, with anatomical joints), `KeepLight.cs` keeps the full range of light with frame generation, stage-by-stage graphics times with `walk@marks=1` (`PerfMarks.cs`).
Next, if ever needed:
1. More room at 120 for a sharper picture: one merged depth mesh per city block, fewer draws for near cars (findings with estimates: `_work/perf/savings.json`).
2. Near tracers, muzzle flashes, rain and moving shadows carry no motion of their own: in the calculated picture they are a mix of both neighbours.
3. Merge `fps60` into `master-build`.

## To do next
1. Visual quality, next steps: roof details, better street lamps and signals (models), more shop interiors, people's clothes and skin.
2. Remaining junction scrapes (turning conflicts, ~1 per minute across 34 cars). Crash log: `Vehicle.CrashLog`.
3. More Sketchfab models: traffic signals/poles/signs (`Assets/Sketchfab/Props/TrafficAssets.glb` is downloaded but needs splitting into parts), concrete barriers/cones for road works, the office tower (`City/Office.glb`, too wide for a lot at real scale), HDB-style housing, a bus and a lorry, a police helicopter livery (`Cars/EC135.glb` is downloaded, not used yet; it says POLITIA).
4. Electric/hybrid sound for the Honda e and Prius (they still use the petrol engine sound).
5. Car details: number plates (models carry their own, e.g. the Camry's "ItsDiyor" plate), door opening, steering-wheel turning, damage deformation.
6. More pedestrian variety; police uniform closer to SPF.
7. Player in-car: driving camera, enter/exit and carjack animations.
9. Pedestrians: avoid each other, react to cars on pavements, cower when shot at.
10. Traffic: lane changes, overtaking, buses/lorries, smarter police chases.
11. Map edge check.
12. Missions/activities, saving/loading.
13. Commit when the user asks (large binaries → Git LFS per `.gitattributes`; Sketchfab GLBs and baked meshes are big).

## Test helpers
- `GripShots/fx.sh`: `recomp`, `startplay N` (starts unfocused), `ev '<C#>'`.
- Debug hooks: `Player.DbgAim/DbgFire`, `Player.DbgThrottle/DbgSteer/DbgBrake`, `Player.I.EnterCar(v)`, `Vehicle.LastCrash`, `Vehicle.CrashLog` (with each car's last 3 s of path), `Vehicle.UseModels` (false = old procedural cars), `Driver.DbgVt/DbgGap`.
- Rebuild people materials/animator: `MixamoSetup.Build()`.
- FPS counter (experimental, top-left, `FpsCounter.cs`): now / session avg / 1% low (session and last 10 s) / worst frame / frame-time graph. F3 show/hide, Shift+F3 reset; `FpsCounter.I.Report()` from eval; hands-off run: `FpsCounter.Bench(15, 60)` then read `_work/fps/bench.txt` (no Editor calls while it measures). Frames over 0.5 s count as stalls, kept out of the stats.
- 2026-12-24: strict grip review round 3 FAILED; most of its points are reworked but not filmed or reviewed (halted by the user). State and next steps: end of `Tools/grip_fit/REVIEW.md`.
