# Free Roam — game to-do (updated 2027-01-02)

## Where things are
- `Assets/FreeRoam/Game` the game (`Arena/` the shooter, `UI/` the interface), `Assets/FreeRoam/Editor` prep and test tools, `Assets/FreeRoam/*.cs` the SAR-21 and its hands.
- `Docs/` gun figures, SAR-21 add-ons, grip research. `Reference/SAR21` manual, photos, films. `Archive/` hand scans (zips, this computer only) and stored models.
- `Tools/` scripts kept in Git. `_work/` test scripts and their output (this computer only): pictures in `_work/shots`, speed in `_work/perf`, the shooter's old scripts in `_work/arena_tools`, finished one-offs in `_work/old`.
- `Builds/FreeRoam` the game to play, `Builds/FreeRoam_previous` the version before. `_downloads/` raw downloads.

## The 17 city wishes (branch `better-city`, night of 1-2 January 2027)
The shooting match (branch `arena`) is merged in here. Each wish and what was built:
- 1 interface: printed city map in the radar and on the map page with MRT and bus lines, stations and the way to go; trip panel during a ride. 5 where a train or bus goes: trip panel with next stop, line map in the train, bus times in every shelter (`StopBoards`).
- 2, 3 MRT: one train of six cars joined by bellows that bend in curves, one can walk through (`Metro*.cs`, `CARS`, `RC`, `PLAT`), clear glass. 4 fares after the Singapore distance table, tap in and out (`Fares`, `Buses`).
- 6 looks: office towers with real curtain walls, fins, crowns and roof plant (`CityTowers`), goods in shop windows by trade, leaves, parks and plazas, light maps at night (`NightGlow`), dressed rooms (`InteriorsDress`), hawker stalls with kitchens and diners (`CityHawker`, `Stalls`).
- 7 flats: homes, corridors, lift lobbies and lifts stand where the building has them (`InteriorsHomes`). 8 food: 24 dishes, order, carry the tray, sit, eat, return the tray (`DishLook`, `Meals`).
- 15, 16 dealers: chalk owls and a mail lead there (`Clues`), a shooting lane with a scored target in the cellar (`Range`).
- 9-14 bicycles, energy drinks, creative mode, cycling map, jobs, weather: built earlier on this branch.
- Memory: `Diet` (editor, run by hand: `All`, `Bodies`, `FarCars`), `CarFar.Make`, `FarBodies` (light bodies beyond 9 and 22 m), `MemList` (`-memlist` with the benchmark lists what fills the graphics memory).
- Benchmark scenes of the city: `-perfbench walk,night,hawker,estate,park,oldtown,train,mall 14 name -size 2880x1800`.
- Old Town: six liveries and a shop name of its own for every house (`PropInstancer.Liveries`, keys "Shophouse~1".."~6", far pictures by `Tools/shophouse_colours.py`), stocked shops that fit the name (`CityArt.ShopOf`).
- Distance: blocks get two levels without faces thinner than a screen point (`City.Coarser`), far palms are crossed pictures (`PropFar.Bake("Palm", 60, 0, true)`), the sight reaches farther from high places (`GraphicsTier.Reach`).
- Never lighten the shophouses' or old blocks' meshes: their levels are chosen by number, tiles go missing.
- Measured in the built game, 2880 x 1800, vertical sync, fan reduced: city 58.3-60 fps, matches 58.3-59.2, mean 59.4; 3.7 GB of memory in the city, 4.2 GB after matches. The estate's long street view is the weakest spot: there the chip lowers its own clock.
- Installed in `Builds/FreeRoam` on 2 January 2027, pushed to `master-build`.
- Left: the crane job is only tested by hand; doors of flats fade instead of opening; sounds were never heard by ear.
- Play-throughs by a simulated player: `SimPlayer.Begin(seed, seconds, "mix")`, results in `_work/sim`.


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

## City life: the 31 wishes (branch `city-life`, started 2026-12-27)

**State on 28 Dec 2026, evening:** everything is in and has been played through in the hidden Editor without errors: lifts, own flat, corridors, 20 kinds of interior (with temples, mosque, church, fire station), MRT (stairs, gate, ride to the next station, lift down, passengers), taxi and bus as a passenger, tanks (camp, driving, firing, hostile Hunter at five stars), ambulance and fire engine, all 13 jobs, phone, tutorial steps, saving and loading, title page, map, death with bill, arrest with cell, ice pack on all 7 guns, hiding guns and bags, witnesses, SAR-21 in first person, the four edges of the map.
Found and fixed on the way: the whole picture went black for good near a tank (corners without a direction gave invalid points that spread through the street's reflection: `SaneCopy.shader`, `BusKit.Face`); near cars were drawn with broken coarse shapes (bonnet and glass missing): new near models from what can be seen, `Editor/CarNear.cs` + `Tools/car_near/simplify.py`, the full models now lie in `Assets/CarModels` (not in the game); display on dark plates; nobody took trains or waited for buses (drivers counted as people about); indoors one no longer walks up onto tables.
Test scripts in `_work/` (not in the repository): `begin.sh`, `lift.sh`, `inside.sh`, `mrt.sh` + `mrt2.sh`, `tank.sh`, `tank2.sh`, `job.sh <id>`, `jobs2.sh`, `wheels.sh`, `phone.sh`, `tut.sh`, `guns2.sh`, `rescue.sh`, `care.sh`, `lods.sh`.
Also done that evening: food bags and parcels are carried in the hands, shoppers walk about, malls are busy; generated pictures no longer show the player twice while turning (`FrameGen.compute`: hidden strips are filled from the background).
Frame rate of the new city (built game, frame generation as in play, 2880 x 1800): 118-119 on average driving by day and in rain, measured while a video played in the browser; the old game under the same load had 117-118. With more load from the video both fell to 60-80. TO DO on a quiet machine: all eight scenes once (`COOL=45 bash _work/perf/nfair.sh n1 "walk,sprint,drive,fight,turn,stand,walk@hour=22,drive@hour=22" 22 -asplayed; python _work/perf/nshown.py n1`). Night results before 28 Dec 2026 were really daytime (the test reset the clock).
The build in `Builds/FreeRoam` is this version.
Known and left: the fishing rod leans on the railing; doors of flats fade instead of opening; lamp posts and trees stop tanks; loudness of the new sounds was set by calculation, never heard.
The picture enlarger is Unity's STP; the XeSS bridge was removed (it hung the graphics driver). Never put own GPU plugins back.

The user's list: 1 better picture (with frame generation everything must look like the original object), 2 a way to get guns and bullets, 3 first person and per-gun sights, 4 movement glitches and jump height, 5 buildings one can enter, 6 hospital and bills, 7 money without killing, 8 hiding guns, 9 reasonable police, uniforms, lowering the wanted level, 10 sound, 11 no invisible walls, 12 hidden gun dealers, 13 hands through holstered guns, 14 more people and dialogue, 15 fitting interiors with lifts and flats, 16 tutorial, 17 which key takes which gun, 18 sprint, 19 food, 20 honking, 21 cars not going on green, 22 jams, 23 buses, taxis, MRT, 24 malls, 25 Singaporean tanks, 26 ice pack for every gun, 27 variety of special buildings, 28 bigger map, 29 armour pieces, 30 ammunition packs, 31 a home for everybody.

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

## Shooting match (branch `arena`, 2026-12-29)
A shooter beside the ordinary game: title page or pause page, "Shooting match". Code in `Assets/FreeRoam/Game/Arena/`: `Arena` (entering and leaving, rules, wounds, grenades, slide), `ArenaMaps` (ten arenas, 5.2 km away from the city), `ArenaBot` (sight, hearing, aim, cover, roles), `ArenaUi` (set-up, live display, boards), `HumanArena` (crouch, slide, standing up again).
- Modes: capture the flag, deathmatch, snipers only, most kills. Up to 8 against 8; level and gun of each bot. Levels: auto (from the last results), easy, medium, hard, pro player, adaptive, rush. One gun, chosen at the start and after every death.
- Rules that can be turned: length, gravity, jump height, bullet speed, kinetic energy, barrel heat, rate of fire, healing, friendly fire, bullets through walls, wounds as in a shooting game or as in real life.
- The ordinary life is saved and noted before (`SaveGame.Snap`) and put back afterwards (`SaveGame.Load`); nothing is saved while a match runs.
- Scenario tests: `ArenaSim.Begin("fixes"|"edges"|"nets"|"matrix"|"rules"|"ladder"|"soak")` in the running Editor (`Editor/ArenaSim.cs`) writes `_work/sim/arena_<what>.txt`: odd moments, every arena in every mode, rules at their ends, levels against each other, whole matches; every frame is checked for impossible states.
- 2026-12-30: Container Port, Warehouse, Quarry and Shifting Ground are three to four times as large (`ArenaMap.Vast`: one comes back near his own people, bots run the long ways). A match is played in first person only.
- 2027-01-01, the shooter polished. View: the gun is fixed to the eye (`HumanEyes.cs`), recoil is the same every time and can be learnt, crosshair = real spread, C/Ctrl slides, no ice pack. Maps: all ten many times as large, houses with stairs on every map, ruins, rubble, wrecks (`ArenaHouses.cs`, `ArenaRuins.cs`, `Ruin.shader`, `Smoke.shader`).
- Sights by the makers' own drawings and by photos through the real ones (`GunSights.cs`, `BodyView.cs`, `ScopeGlass.cs`): iron sights, holographic sight (68 MOA ring, 1 MOA dot) and P90 reflex (circles of 180 and 20 MOA, 3.5 MOA dot) enlarge nothing; combat scope 4x with a 5.5 MOA chevron; PSO 4x24; Hensoldt 4x24; AWM 3-12x50 with the P4 reticle; SAR-21 1.5x. Drop marks are worked out from each gun's own bullet (`ScopeGlass.Drop`) and follow the match's gravity and bullet speed, and so does the zero. Scatter of service rifles: M16 and SAR-21 4 MOA, AK 6 MOA. No wind in a match. The eyepiece shows a wider field than the real one (the real 7 degrees would fill only two fifths of the screen's height at a true 4x).
- `Lean` (GraphicsTier, Pace): when the graphics chip is too hot for 60 fps, soft shadows in corners, then bloom and upscaling give way first.
- Test list `feel` checks first-person view, magnification against the maker's figure and real rounds against the marks; `tour` plays every map.
- SAR-21 add-ons (grenade launcher, 3x scope, rails): research in `Docs/SAR21_ADDONS.md`, nothing built yet.
- Tests: `Arena.Begin(new ArenaSetup{...})`, `Arena.DbgPick`, `Arena.DbgLow`, `Player.DbgMove`. A clean checkout lacks the rifle and pistol animations (they are not in the repository): copy `Assets/Resources/Anims/Rifle`, `Pistol` and `JumpRun.fbx` first, or bodies with rifles stand in the ground.

## 2 January 2027, morning: frame rate, shooter check, city (halted by the user)
- **Pacing found out.** The laptop chip has 22 W for both halves (fan held back). At an even 60 its graphics half clocked itself down to about 900 of 2350 MHz and needed seconds to wake, hence the 1% lows of 29. `Pace.Free`: a picture at every refresh and three in reserve keep it awake. Matches 58 -> 110 fps on average, 1% low 29 -> about 50; city 60 -> 75 to 90. Reading clock and power: `_work/perf/both.sh`, `zes.py` (driver, read only), `shown.py` (what the screen showed). Frame generation is off on laptop chips: more real pictures than it showed together with calculated ones.
- The first five to ten seconds after loading are slow (30 to 60): loading uses up the power budget.
- `FRBad` in FRCommon.hlsl: no surface hands on an invalid colour any more (one such point became a white ball of glare).
- Shooter: rates of fire exact at any frame rate, figures in `Docs/GUN_SPECS.md`, set-up and choice pages without overlaps at 16:10, 16:9 and 21:9, mouse pictures visible (they had no size anywhere in the game).
- City: temples, garages, factories and malls with real fronts; the eye gets used to shade (`Game.Shade`); people step out of shops and walk where the player looks (`Peds.FromShop`, `aheadWas`), cars on the roads he can look along.
- NOT DONE: crowds are still thin downtown. `walk@crowd=56` costs 9 fps (89 -> 79), 80 costs 15; the targets are still 36 people and 26 cars (GraphicsTier.levels). City 1% lows are 27 to 37: the processor is now the slower half (reflection 2 ms, cars 1 to 2.5 ms, rubbish collection). One stall of 4.7 s in old town in one measurement, the game itself was idle; not explained. The city play-throughs (`_work/sims.sh`) were not run after these changes. Hotel windows and the brighter shade were not looked at again after the last change.

## To do next
- Simulated play (stopped by the user on 2026-12-28 after about 18 minutes of play, no real fault found): `SimPlayer.Begin(seed, seconds, "mix")` in the hidden Unity plays at random and checks for impossible states; `_work/sim/go.sh "3:900:mix"` runs it. Next: `_work/sim/SimPlayer2.cs` replaces `Assets/FreeRoam/Editor/SimPlayer.cs` (not compiled yet): fewer false alarms, and sweeps `rooms` (every building and storey), `walls` (every pavement and door), `fuzz` (damaged saved games).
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
