# Free Roam — game to-do (updated 2026-11-17)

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

## To do next
1. Visual quality, next steps: HDRI sky, wet-road reflections in rain, shopfront ground floors (still procedural), roof details, decals (oil stains, cracks, manholes), better street lamps and signals (models). GPU budget on the Arc 140T: ~19-26 ms now.
2. Try Direct3D11 instead of Direct3D12 on Intel (often faster in the Editor); make a standalone build to measure real fps.
2. Remaining junction scrapes (turning conflicts, ~1 per minute across 34 cars). Crash log: `Vehicle.CrashLog`.
3. More Sketchfab models: traffic signals/poles/signs (`Assets/Sketchfab/Props/TrafficAssets.glb` is downloaded but needs splitting into parts), concrete barriers/cones for road works, the office tower (`City/Office.glb`, too wide for a lot at real scale), HDB-style housing, a bus and a lorry, a police helicopter livery (`Cars/EC135.glb` is downloaded, not used yet; it says POLITIA).
4. Electric/hybrid sound for the Honda e and Prius (they still use the petrol engine sound).
5. Car details: number plates (models carry their own, e.g. the Camry's "ItsDiyor" plate), door opening, steering-wheel turning, damage deformation.
6. More pedestrian variety; police uniform closer to SPF.
7. Player in-car: driving camera, enter/exit and carjack animations.
8. Gun hold polish in third person.
9. Pedestrians: avoid each other, react to cars on pavements, cower when shot at.
10. Traffic: lane changes, overtaking, buses/lorries, smarter police chases.
11. Map edge check.
12. Missions/activities, saving/loading.
13. Commit when the user asks (large binaries → Git LFS per `.gitattributes`; Sketchfab GLBs and baked meshes are big).

## Test helpers
- `GripShots/fx.sh`: `recomp`, `startplay N` (starts unfocused), `ev '<C#>'`.
- Debug hooks: `Player.DbgAim/DbgFire`, `Player.DbgThrottle/DbgSteer/DbgBrake`, `Player.I.EnterCar(v)`, `Vehicle.LastCrash`, `Vehicle.CrashLog` (with each car's last 3 s of path), `Vehicle.UseModels` (false = old procedural cars), `Driver.DbgVt/DbgGap`.
- Rebuild people materials/animator: `MixamoSetup.Build()`.
