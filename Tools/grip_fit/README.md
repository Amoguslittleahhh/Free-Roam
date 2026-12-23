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

## Second generation (2026-12-23)
- `fit2.py` / `fit3.py <body> <guns or gun.station,..> <iters> <threads> [x = 7 starts]`: adds the arm behind the hand (`shoulders.txt`, measured in the game), fingers lying side by side, the firing finger on the trigger, and every place the hands go in a reload (`.mag .rack .bolt .catch .shell`). Writes `_work/grip/out2/`.
- `fit4.py <body> <guns> <iters> <threads> [x shift,cap tag]`: support hands only; the forend lies on the finger roots and the fingertips stay below its top edge. Writes `_work/grip/out4/`; copy the chosen one over the pkl in `out2/`.
- `pick.py`: keeps the better of `out2/` and `keep/` per hand and names the skin that is still deeper than 2 mm. `export2.py`: packs `out2/` into `GripHolds.json`.

## Third generation (2026-12-23, after the strict review) - in use
- `fit6.py <Remy|Swat> <R|L|L2|S> <guns or gun.station,..> <iters> <threads>`: R firing hand and trigger finger, L fore-end hands, L2 Glock and P90 support hands, S reload stations (`.mag .rack .bolt .catch .shell .push`). Writes `_work/grip/out6/`; the finished fits are in `fits6/`. Needs `fit2.py`, `fit3.py`, `trig6.py`, `shoulders.txt`, `r870_new3.pkl` beside it.
  The elbow swings as in `Human.Arm`, the wrist has sideways limits, fingers may not splay more than 14 degrees, and a police hold starts from the player's finished one (`COLD=1` switches that off: it was needed for the AK fore-end).
- `SHM` in `fit6.py`: the left shoulder as the gun sees it half-way through a magazine's travel. Measure it again (`_work/shr.sh` style film) when the reload stance changes.
- `mont.py <sheet> <names..>`: sheet of fit pictures. `export6.py`: packs everything into `GripHolds.json`.
- Checks in the running game (`Tools/film.sh`): `grips` (ten close pictures), `refilm` (a reload as a strip), `wrists` (bend of both wrists over a reload), `inbody` (how deep the gun is in the trunk and arms).
