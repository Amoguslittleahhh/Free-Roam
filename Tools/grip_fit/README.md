# Third-person grip fitter (in progress, paused 2026-12-22)

Fits the real Mixamo hand meshes onto the real gun meshes offline (PyTorch, CPU), so the game only has to load finished poses. Nothing here is used by the game yet.

- `dump.cs`, `wheels.cs`: edit-mode evals (`GripShots/fx.sh` `ev`) that export hand meshes and car cockpits to `_work/grip/d/` (git-ignored, regenerate first).
- `fit.py`: hand skinning, gun distance field, optimiser (no clipping, pads and palm touching, strong index straight). `guns.py`: per-gun hold targets. `t2.py <body> <gun,gun> <iters>`: fit and render a contact sheet.
- `wheelfit.py` -> `wheels.json`: steering wheel circle and seat surfaces per car. The Porsche and Fortuner entries are bad fits; use the values below (relative to the seat point in `Vehicle.cs`):
  - Porsche930: centre (0.064, 0.343, 0.86), tilt 27, r 0.175, tube 0.012
  - Fortuner: centre (-0.026, 0.494, 0.69), tilt 22, r 0.176, tube 0.017

The scripts expect to live in `_work/grip/` and run from the project root: copy them there.

State: M16 and Glock looked good on the Remy body before the fingertip targets were added; the run with those targets got through the Glock and MP5 (its left hand still 2.2 mm in) and was cut off. Next: all 8 guns on Remy and Swat, steering wheels on all 4 bodies, then load the poses in `Human.HoldGun`.
