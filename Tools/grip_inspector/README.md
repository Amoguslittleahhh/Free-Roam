# Grip inspector (read this before judging or building any grip)

Single source of truth for looking at the SAR-21 hand grip. No limits: any angle, any layer, nothing clamped or hidden. Joint limits and rules are shown as information/warnings only.

Data: every `HoldScan` capture writes `HoldScans/<time>/scan.obj + scan.mtl + report.txt` (camera space, metres, x mirrored). Materials: `artist_right` = rifle (every part), `hand_right` = right hand + arm (orange), `hand_left` = left hand + arm (blue).

## Agents: command line (`inspect.py`)
Always use `python -I Tools/grip_inspector/inspect.py ...` from the project root.

| Want | Command |
|---|---|
| all 7 views | `inspect.py HoldScans/<t> --view all --out GripShots/insp/a` |
| one hand close-up, see through the gun | `inspect.py HoldScans/<t> --view right --focus rh --xray --half 0.12 --out ...` (`--focus lh` for the left hand) |
| custom angle | `--yaw 60 --pitch 15` (degrees) |
| only some layers | `--layers rh,lh` (gun, rh, lh) |
| section | `--clipy -0.25` |
| before / after | `inspect.py HoldScans/<new> --vs HoldScans/<old> --view right --out ...` |
| joint / contact / rule tables | `inspect.py HoldScans/<t> --report` |
| match a photo | `inspect.py HoldScans/<t> --camera cam.json --photo frame.jpg --alpha 0.5 --out ...` (writes `_overlay`, `_photo`, `_render` for blinking) |

Look at the PNGs with the Read tool. `Tools/scan_view.py`, `Tools/grip_section.py` and `Tools/gun_side.py` still work.

## User: interactive page (`viewer.html`)
Bake scans in: `python -I Tools/grip_inspector/build_viewer.py HoldScans/<a> HoldScans/<b> --out Tools/grip_inspector/viewer.html`, then publish `viewer.html` as an artifact (current one: https://claude.ai/artifact/PkqS48yWc2W6QFDftqnVbm; agents do not use it). Features: orbit/pan/zoom, preset views, focus on either hand, layer toggles, rifle opacity (x-ray), wireframe/flat, scan tabs for before/after, coloured joint and contact report. You can also drop a `scan.obj` + `report.txt` onto the page.

## Rules while building
- The fit follows the real photos first. `FingerLimits.cs` human ranges are a soft bias only; anything outside human range is flagged, never silently clamped.
- Hard rules stay hard: no hand or arm clipping through the gun or body; palm and fingers rest on the gun (strong-hand index may lie along the guard).
- Unseen details (left face, magazine catch, charging hook) are labelled guesses.
