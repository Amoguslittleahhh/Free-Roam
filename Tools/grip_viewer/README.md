# Grip editor

A page to turn a gun with Remy's fitted hands on it, bend every finger, move the hand, lay a photo over it, pin notes and copy the result for the game.

| File | What it is |
| --- | --- |
| `index.html` | The page. Plain JavaScript, no build step; three.js r128 comes from cdnjs, the Barlow font from Google Fonts. |
| `grips.json` | One record per line: the two hand rigs, then each gun with its holds. Written by `export.py`. |
| `export.py` | Reads `_work/grip/out6` and the gun models and writes `grips.json`. |
| `apply.py` | Puts the text from "Copy changes" back into `_work/grip/out6`. |
| `check.js` | Compares the page's hands with the fits and its touch map with an exact one. |

Run everything from the project folder.

```
python -m http.server 8791 --bind 127.0.0.1 --directory Tools/grip_viewer     then open http://localhost:8791
python Tools/grip_viewer/apply.py --dry changes.json                          see what would change
python Tools/grip_viewer/apply.py changes.json                                write it (or paste on standard input)
python _work/grip/export6.py                                                  holds into Assets/Resources/GripHolds.json
python Tools/grip_viewer/export.py                                            bring the page up to date
python Tools/grip_viewer/export.py --ref ref.json; node Tools/grip_viewer/check.js ref.json -v
```

`apply.py` first copies every file it will write to `_work/grip/keep_edits/<time>/`. It works out `fing`, `ang`, `sp`, `cmc`, `v`, `R`, `pos`, `J`, `sd`, `pen`, `npen` and `gaps` again; `wrist`, `dev`, `swing` and `loss` keep their old values.

## Good to know

- The starting angles come from `fing`, not from `ang`/`sp`: those are out of date for the trigger finger.
- "Aiming" and "Finger off the trigger" are one firing hand with two index fingers. Changing anything else in one changes both.
- Spread, thumb swing and twist have the opposite sign in the files for the right hand; the page shows both hands alike.
- The touch map measures the hand's points and the middles of its edges (about 2,700 for each hand). Inside is decided by 18 rays; depth is the way to the nearest surface that is not buried in another part. That gives larger depths than the fitter's own `pen`, which also counts surfaces inside the gun.
- Magazine holds are shown with the magazine in the gun, as they are fitted. The Glock's magazine and the shell are shown alone.
- The page also has the parts the game adds: the AK's charging handle, and plain boxes for the AWM and Glock magazines.
- Edits and pins are kept in the browser (localStorage). The photo is not kept.
