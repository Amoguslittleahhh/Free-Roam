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

## Goal: 60 fps with 1% lows of 55+ everywhere, then 120 fps with frame generation (2026-12-27, branch `fps60`, HALTED by the user half way)
Judged in the built game at 2880 x 1800 (`-size 2880x1800`), not in the Editor.
Done:
- Far versions: cars beyond 34 m are one 12-19k triangle piece (`CarFar.Make()` in the Editor after changing a car -> `Cars/<car>/far.asset`, shader `FreeRoam/CarFar`; nearer cars get a triangle budget in `Vehicle.Show`); shophouse and old block beyond 85/78 m are flat pictures (`PropFar.Bake`).
- Shadows: coarse car shapes (`CarShadows.Make()`), one merged shape per city block. Hidden buildings, cars and people are not drawn (`Occlusion.cs`).
- Without vsync (dev build, 10 s each): walk 94 fps / 1% low 73, fight 93 / 73, drive 68 / 32 (was 40 / 17), stand 49 / 36 (first scene of the run: the graphics chip was still speeding up, 25 -> 17 ms).
- With vsync (release build, 20 s each): averages 57-67 fps, 1% lows only 28-39. NOT at the goal.
Second session the same day (halted by the user again):
- Even pacing: `Pace.cs`. With vertical sync every picture stays for the same number of refreshes (2 on a 120 Hz screen); a frame limit in the settings now also works with vertical sync. Averages are 59-60 fps in all scenes but driving (55-59).
- Resolution adapts to the load (0.6-1.0 of the quality level's scale, only while "render scale" is on automatic), steered by the real graphics time from a small plugin of our own (`Tools/gpu_clock`, `build.bat` -> `Assets/Plugins/x86_64/GpuClock.dll`): Unity's FrameTimingManager gives nonsense on this Intel chip. `ScalableBufferManager` was tried and shows a wrongly zoomed picture: do not use.
- MAIN FINDING: processor and graphics share about 37 W. When the processor is busy the graphics part gets 3 W and is half as fast (walk: 15 ms instead of 7 ms). An idle hidden Unity alone eats 1.3 cores, so `exe.sh`/`exed.sh` now freeze it while measuring (`_work/perf/freeze.ps1`); all earlier numbers were measured with it running and are too low.
- Best run so far, walking 22 s with vertical sync and nothing else running: 1318 of 1321 frames on time. With `-job-worker-count 4` the game uses 1.4 instead of 1.8 cores, the graphics part gets 10 W instead of 8 and the picture stays at full scale.
- Full set with Unity frozen, before the change of worker threads (16 s each, Windows Update running for the first part): 1% lows stand 30, walk 28, sprint 32, drive 27, fight 43, turn 30. Still NOT at the goal.
Next:
1. Measure all scenes with 4 and with 2 worker threads (`exe.sh name scenes 20 -size 2880x1800 -job-worker-count 4`; the run was cut off), then set the better one in the game (`JobsUtility.JobWorkerCount`, only on shared-memory chips). It is not in the game yet.
2. Less processor work (it buys graphics power): props 1.8 ms, physics, cars; perhaps slower clocks for the worker threads.
3. Late frames that remain (4 refreshes = 33 ms): find them with `long.py`; single ones of 50-75 ms are probably graphics pipelines made at first use: `GraphicsStateCollection`, and show the far versions in `Warmup.Show`.
4. Driving still draws 5-12 M triangles in shophouse / tree streets; the reflection camera adds 1-4 ms to the frames it draws in.
5. The first ~12 s of a run are slower (17 -> 11 ms standing).
6. Before merging into `master-build`: set `m_UpscalingFilter` in `PC_RPAsset.asset` back to 0 (4 was only for a test), and undo the soft-shadow test change in `Mobile_RPAsset.asset`.
7. Then frame generation, own implementation: real frames at 60, the frame between two real ones built from colour, depth and motion vectors, interface drawn on top; check against real frames. Not started.
Tools: `_work/perf/exed.sh`, `exe.sh` (runs), `ab.py`, `med.py`, `long.py` (long frames), `pace.py` (frames by refreshes, graphics time, scale), `threads.ps1` and `power.ps1` (cores, watts), `Tune.cs` (options by scene, e.g. `drive#hide=1`).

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
