# Third-person grip fitter

Fits the real Mixamo hand meshes onto the real gun, magazine and steering-wheel shapes offline (PyTorch, CPU); the game only loads the finished poses
(`Assets/Resources/GripHolds.json`, read by `Game/GripHolds.cs`, applied in `Human.HoldFitted / Reload / HoldWheel`).

- `dump.cs`, `wheels.cs`: edit-mode evals (`GripShots/fx.sh` `ev`) that export hand meshes and car cockpits to `_work/grip/d/` (git-ignored, regenerate first).
- `fit.py`: skinning, distance field of the object, optimiser. `guns.py`: where each hold goes (web of the hand, index line, palm under the forend, magazine).
- `bake.py <body> <iters> <guns|all> [-f redo] [-l left hand only]`, `magbake.py <body>`, `wheelgrip.py <bodies>`, `redo.py` / `swatsar.py` (single refits): write `_work/grip/out/*.pkl` and pictures. Finished fits are kept in `fits/`.
- `export.py`: packs every fit into `GripHolds.json` and lists the deepest skin-in-metal. Now: 48 holds, worst 2.8 mm (skin pressed flat), most under 2 mm.
- `wheelfit.py`: steering-wheel circle and seat surfaces per car (values are in `Vehicle.cs` as `wheelC / wheelTilt / wheelR`, `seatZ`, `hipY`).

The scripts expect to live in `_work/grip/` and run from the project root.
Rules: no visible clipping, palm and pads on the surface, strong index straight along the receiver, never on the trigger, thumb round the grip, clear of the trigger.
